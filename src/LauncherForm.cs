using System.Diagnostics;
using System.Media;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Win32;

namespace Toieba;

/// <summary>
/// 画面中央に出る入力欄だけのウィンドウ。中身は Web 版のページ (…/toieba/?app=1) をそのまま表示しているだけで、
/// 計算などのロジックは一切持たない。Web を更新すればこのアプリの中身も変わる。
/// ここが受け持つのは: 呼び出しキー、ウィンドウの出し入れと高さ合わせ、クリップボード、タイマーの通知、トレイ、
/// それとアプリ版だけの「アプリ・ファイルを探して開く」(<see cref="Search"/>)。
/// </summary>
sealed class LauncherForm : Form
{
    const int WidthDip = 680, MinHeightDip = 64, HotkeyId = 1;

    readonly AppSettings cfg;
    readonly Uri baseUri;
    readonly WebView2 web = new() { Dock = DockStyle.Fill };
    readonly NotifyIcon tray = new();
    readonly System.Windows.Forms.Timer timerTick = new() { Interval = 500 };
    readonly System.Windows.Forms.Timer retryTick = new() { Interval = 15000 };
    readonly System.Windows.Forms.Timer reloadTick = new() { Interval = 6 * 60 * 60 * 1000 };
    readonly System.Windows.Forms.Timer updateTick = new() { Interval = 15000 };   // 最初は起動 15 秒後、そのあとは 1 日ごと
    readonly Dictionary<string, (string Label, long EndAt)> timers = new();
    readonly HashSet<string> fired = new();
    readonly bool ja = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ja";

    double contentCss = MinHeightDip;   // ページが知らせてきた中身の高さ (CSS px)
    // 設定のキーがほかのアプリ (PowerToys など) に取られていたときに順に試すキー
    static readonly string[] FallbackHotkeys = ["Alt+Shift+Space", "Ctrl+Shift+Space", "Win+Alt+Space"];
    string? activeHotkey;               // 実際に登録できた呼び出しキー (どれも取れなければ null)
    bool hotkeySuspended;               // 設定画面でキーを入力している間は外しておく
    public string? ActiveHotkey => activeHotkey;
    Action? balloonAction;              // 通知をクリックしたときにすること (なければ入力欄を出す)
    Ui.SettingsWindow? settings;
    public bool? PageDark { get; private set; }   // ページがまだ知らせてこないうちは null
    public string PageAccent { get; private set; } = "#95af9d";
    Version? notifiedVersion;
    ToolStripMenuItem? openItem;
    bool exiting, pageOk, pageReady;
    long hiddenAtTick, shownAtTick;
    readonly Fade fade;
    bool pageMotion = true, dark = true;   // ページの設定「アニメーション」と、いまダークか (theme の連絡で届く)
    Color border = Color.FromArgb(0x35, 0x33, 0x2E);
    int staleRetries;                   // 古いページを掴んだときに読み直した回数
    readonly System.Windows.Forms.Timer readyWatch = new() { Interval = 6000 };

    string T(string japanese, string english) => ja ? japanese : english;

    readonly Search search;
    // ページに渡した検索結果の番号 → 実体。ページには番号しか渡さないので、ページが勝手なものを開かせることはできない
    readonly Dictionary<string, Found> found = new();
    int foundSeq;
    CancellationTokenSource? searchCts;

    public LauncherForm(AppSettings settings)
    {
        fade = new Fade(this);
        cfg = settings;
        search = new Search(ja, cfg);
        baseUri = new Uri(cfg.Url);
        Text = "トイエバ";
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Color.FromArgb(0x21, 0x20, 0x1D);
        Icon = AppIcon.All();
        Controls.Add(web);
        Place(Screen.PrimaryScreen!);

        tray.Icon = AppIcon.Sized(SystemInformation.SmallIconSize);   // 16x16 (100% のとき) は専用に描いた絵
        tray.Text = "トイエバ";
        tray.ContextMenuStrip = BuildMenu();
        tray.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left && Environment.TickCount64 - hiddenAtTick > 250) ShowLauncher(); };
        tray.BalloonTipClicked += (_, _) => { var a = balloonAction ?? ShowLauncher; balloonAction = null; a(); };
        tray.BalloonTipClosed += (_, _) => balloonAction = null;
        tray.Visible = true;

        timerTick.Tick += (_, _) => CheckTimers();
        timerTick.Start();
        retryTick.Tick += (_, _) => { retryTick.Stop(); Navigate(); };
        // 読み込めたのにページから「準備できた」の連絡が来ない = キャッシュに残った古い版を開いている。
        // キャッシュを捨てて読み直す (Web を更新した直後に起きる)
        readyWatch.Tick += async (_, _) =>
        {
            readyWatch.Stop();
            if (pageReady || staleRetries >= 5) return;
            staleRetries++;
            await FreshReloadAsync();
        };
        reloadTick.Tick += (_, _) => { if (!Visible && pageOk) Navigate(); };   // 開きっぱなしでも Web の更新を拾う
        reloadTick.Start();
        updateTick.Tick += async (_, _) => { updateTick.Interval = 24 * 60 * 60 * 1000; await CheckUpdateAsync(); };
        updateTick.Start();
        _ = search.RefreshAppsAsync(true);   // アプリの一覧は先に読んでおく
    }

    // タスクバーにも Alt+Tab にも出さない。影つき
    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= Native.WS_EX_TOOLWINDOW;
            cp.ClassStyle |= Native.CS_DROPSHADOW;
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Native.RoundCorners(Handle);
        Native.SetFrame(Handle, Color.FromArgb(0x35, 0x33, 0x2E), true);
        RegisterPreferred();
    }

    // ===================== 呼び出しキー =====================
    static bool Register(IntPtr hwnd, string hk) =>
        AppSettings.TryParseHotkey(hk, out uint mods, out uint key) && Native.RegisterHotKey(hwnd, HotkeyId, mods | Native.MOD_NOREPEAT, key);

    /// <summary>設定のキー、だめならよく空いているキーを順に試す。</summary>
    void RegisterPreferred()
    {
        Native.UnregisterHotKey(Handle, HotkeyId);
        activeHotkey = null;
        foreach (var hk in new[] { cfg.Hotkey }.Concat(FallbackHotkeys))
            if (Register(Handle, hk)) { activeHotkey = hk; break; }
        HotkeyChanged();
    }

    void HotkeyChanged()
    {
        if (openItem != null) openItem.Text = T("開く", "Open") + (activeHotkey != null ? $"  ({activeHotkey})" : "");
        tray.Text = "トイエバ" + (activeHotkey != null ? $" ({activeHotkey})" : "");
        if (pageReady) PostHello();
    }

    // features: このアプリができること。ページはこれを見て、アプリ版だけの機能を出す
    void PostHello() => Post(new
    {
        type = "hello", hotkey = activeHotkey ?? T("トレイアイコン", "The tray icon"), version = Installer.VersionText, features = new[] { "launch", "path" },
        launch = new { web = cfg.SearchWeb, filePrefix = cfg.FilePrefix, hide = true },
    });

    /// <summary>設定画面で検索の設定を変えたら、ページにも伝える。</summary>
    public void SearchSettingsChanged() { cfg.Save(); if (pageReady) PostHello(); }

    public bool HasSearchUsage => search.HasUsage;
    public void ResetSearchUsage() => search.ResetUsage();

    /// <summary>Ctrl+Delete で「出さない」にした候補の数と、それを全部戻す (設定画面から)。</summary>
    public int HiddenCount => cfg.SearchHidden.Count;
    public void ResetHidden() { cfg.SearchHidden.Clear(); cfg.Save(); }

    public void SuspendHotkey()
    {
        if (hotkeySuspended) return;
        Native.UnregisterHotKey(Handle, HotkeyId);
        hotkeySuspended = true;
    }

    public void ResumeHotkey()
    {
        if (!hotkeySuspended) return;
        hotkeySuspended = false;
        RegisterPreferred();
    }

    /// <summary>設定画面から呼び出しキーを変える。登録できなければ false (前のキーのまま)。</summary>
    public bool TrySetHotkey(string hotkey)
    {
        Native.UnregisterHotKey(Handle, HotkeyId);
        if (Register(Handle, hotkey))
        {
            hotkeySuspended = false;
            cfg.Hotkey = hotkey;
            cfg.Save();
            activeHotkey = hotkey;
            HotkeyChanged();
            return true;
        }
        if (!hotkeySuspended) RegisterPreferred();
        return false;
    }

    /// <summary>起動時に 1 回。ウィンドウは隠したままページを読み込んでおく (呼び出したら即出せるように)。</summary>
    public async Task StartAsync()
    {
        _ = Handle;
        _ = web.Handle;
        try
        {
            var env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(AppSettings.DataDir, "WebView2"));
            await web.EnsureCoreWebView2Async(env);
        }
        catch (Exception ex)
        {
            MessageBox.Show(T("WebView2 ランタイムを起動できませんでした。\n", "Could not start the WebView2 runtime.\n") + ex.Message, "トイエバ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            ExitApp();
            return;
        }
        var core = web.CoreWebView2;
        var s = core.Settings;
        s.AreDefaultContextMenusEnabled = cfg.DevTools;
        s.AreDevToolsEnabled = cfg.DevTools;
        s.AreBrowserAcceleratorKeysEnabled = cfg.DevTools;
        s.IsStatusBarEnabled = false;
        s.IsZoomControlEnabled = false;
        s.IsPinchZoomEnabled = false;
        s.IsSwipeNavigationEnabled = false;
        s.IsPasswordAutosaveEnabled = false;
        s.IsGeneralAutofillEnabled = false;
        web.DefaultBackgroundColor = BackColor;

        core.WebMessageReceived += OnWebMessage;
        core.NavigationStarting += (_, e) =>
        {
            // このアプリの中で開くのはトイエバのページだけ。ほかのリンクは普段のブラウザへ
            if (!Uri.TryCreate(e.Uri, UriKind.Absolute, out var u) || (u.Scheme != "http" && u.Scheme != "https") || SameOrigin(u)) return;
            e.Cancel = true;
            OpenExternal(u);
        };
        core.NewWindowRequested += (_, e) =>
        {
            e.Handled = true;
            if (Uri.TryCreate(e.Uri, UriKind.Absolute, out var u) && (u.Scheme == "http" || u.Scheme == "https")) OpenExternal(u);
        };
        core.NavigationCompleted += (_, e) =>
        {
            if (e.IsSuccess)
            {
                pageOk = pageOk || SameOrigin(new Uri(web.Source.ToString()));
                if (!pageReady) { readyWatch.Stop(); readyWatch.Start(); }
                return;
            }
            if (e.WebErrorStatus == CoreWebView2WebErrorStatus.OperationCanceled) return;
            // つながらない (初回からオフラインなど)。案内を出して、しばらくしたら読み直す
            pageOk = false;
            core.NavigateToString(OfflineHtml());
            retryTick.Start();
        };

        if (cfg.Welcome)
            Balloon(T($"トイエバを開始しました。{activeHotkey ?? "トレイのアイコン"} でいつでも呼び出せます。設定や終了はトレイのアイコンから。",
                      $"Toieba is running. Summon it anytime with {activeHotkey ?? "the tray icon"}. Settings and Quit are in the tray icon."), ToolTipIcon.Info);
        else if (activeHotkey == null)
            tray.ShowBalloonTip(8000, "トイエバ",
                T($"{cfg.Hotkey} を登録できませんでした (ほかのアプリが使用中)。トレイのアイコンから開けます。キーはトレイの「設定」で変えられます。",
                  $"Could not register {cfg.Hotkey} (another app is using it). Open Toieba from the tray icon, or change the key in Settings."),
                ToolTipIcon.Warning);
        else if (!string.Equals(activeHotkey, cfg.Hotkey, StringComparison.OrdinalIgnoreCase))
            tray.ShowBalloonTip(8000, "トイエバ",
                T($"{cfg.Hotkey} はほかのアプリが使っているので、{activeHotkey} で呼び出せるようにしました。",
                  $"{cfg.Hotkey} is used by another app, so Toieba opens with {activeHotkey} instead."),
                ToolTipIcon.Info);

        Navigate();
        if (cfg.ShowOnStart) ShowLauncher();
    }

    // ページに「アプリの中だよ」と伝える印をつける
    string AppUrl => new UriBuilder(baseUri) { Query = (baseUri.Query.Length > 1 ? baseUri.Query.TrimStart('?') + "&" : "") + "app=1" }.Uri.ToString();
    void Navigate() { pageReady = false; web.CoreWebView2?.Navigate(AppUrl); }

    /// <summary>保存してある古い版を捨てて、Web から読み直す。</summary>
    async Task FreshReloadAsync()
    {
        var core = web.CoreWebView2;
        if (core == null) return;
        try { await core.Profile.ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.DiskCache | CoreWebView2BrowsingDataKinds.CacheStorage); }
        catch (Exception) { }
        Navigate();
    }
    bool SameOrigin(Uri u) => u.Scheme == baseUri.Scheme && u.Host == baseUri.Host && u.Port == baseUri.Port;

    string OfflineHtml() =>
        "<!doctype html><meta charset=utf-8><body style=\"margin:0;height:100vh;display:flex;align-items:center;padding:0 24px;" +
        "font:15px 'Yu Gothic UI',system-ui,sans-serif;background:" + ColorTranslator.ToHtml(BackColor) + ";color:" + (BackColor.GetBrightness() > 0.5f ? "#716C62" : "#A39E93") + "\">" +
        T("トイエバに接続できません。ネットワークを確認してください (自動で再試行します)", "Can't reach Toieba. Check your connection (retrying automatically)") + "</body>";

    static void OpenExternal(Uri u)
    {
        try { Process.Start(new ProcessStartInfo(u.ToString()) { UseShellExecute = true }); } catch (Exception) { }
    }

    // ===================== ページからの連絡 =====================
    void OnWebMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        // トイエバのページ以外からの連絡は受け付けない
        if (!Uri.TryCreate(e.Source, UriKind.Absolute, out var src) || !SameOrigin(src)) return;
        try
        {
            using var doc = JsonDocument.Parse(e.WebMessageAsJson);
            var m = doc.RootElement;
            if (m.ValueKind != JsonValueKind.Object || !m.TryGetProperty("type", out var type)) return;
            switch (type.GetString())
            {
                case "ready":
                    pageOk = true; pageReady = true; staleRetries = 0; readyWatch.Stop();
                    PostHello();
                    if (Visible) Post(new { type = "shown" });
                    else WarmUp();
                    break;
                case "size":
                    contentCss = Math.Max(MinHeightDip, m.GetProperty("height").GetDouble());
                    if (Visible) ApplyHeight(Screen.FromControl(this));
                    break;
                case "hide":
                    HideLauncher();
                    break;
                case "copy":
                    var text = m.GetProperty("text").GetString();
                    bool secret = m.TryGetProperty("secret", out var sc) && sc.ValueKind == JsonValueKind.True;
                    if (!string.IsNullOrEmpty(text) && !Native.CopyText(text, secret)) Post(new { type = "copyFailed" });
                    break;
                case "theme":
                    var bg = ParseColor(m.GetProperty("bg").GetString(), BackColor);
                    BackColor = bg;
                    web.DefaultBackgroundColor = bg;
                    border = ParseColor(m.GetProperty("border").GetString(), bg);
                    dark = m.GetProperty("dark").GetBoolean();
                    pageMotion = !m.TryGetProperty("motion", out var mo) || mo.ValueKind != JsonValueKind.False;   // 古いページは送ってこない
                    Native.SetFrame(Handle, border, dark);
                    PageDark = dark;
                    if (m.TryGetProperty("accent", out var ac) && ac.GetString() is { Length: 7 } hex && hex[0] == '#') PageAccent = hex;
                    settings?.ApplyLook();
                    break;
                case "timers":
                    timers.Clear();
                    foreach (var t in m.GetProperty("timers").EnumerateArray())
                        timers[t.GetProperty("id").GetString() ?? ""] = (t.GetProperty("label").GetString() ?? "", t.GetProperty("endAt").GetInt64());
                    break;
                case "quit":
                    ExitApp();
                    break;
                case "appSettings":
                    HideLauncher();
                    OpenSettings();
                    break;
                case "search" when m.TryGetProperty("path", out var ip) && ip.ValueKind == JsonValueKind.True:
                    _ = FindInPathAsync(m.GetProperty("q").GetString() ?? "", m.GetProperty("seq").GetInt32());
                    break;
                case "search":
                    _ = FindAsync(m.GetProperty("q").GetString() ?? "", m.GetProperty("seq").GetInt32(),
                                  m.TryGetProperty("files", out var fl) && fl.ValueKind == JsonValueKind.Number ? fl.GetInt32() : 0);
                    break;
                case "hideFound":
                    // この候補を次から出さない (設定画面で戻せる)
                    if (m.GetProperty("id").GetString() is string hid && found.TryGetValue(hid, out var hf))
                    {
                        var key = hf.Kind + ":" + hf.Target;
                        if (!cfg.SearchHidden.Contains(key, StringComparer.OrdinalIgnoreCase)) { cfg.SearchHidden.Add(key); cfg.Save(); }
                    }
                    break;
                case "launch":
                    if (m.GetProperty("id").GetString() is string id && found.TryGetValue(id, out var f))
                    {
                        bool reveal = m.TryGetProperty("reveal", out var rv) && rv.ValueKind == JsonValueKind.True;
                        var error = search.Open(f, reveal);
                        if (error == null) HideLauncher();
                        else Post(new { type = "launchFailed", name = f.Name, error });
                    }
                    break;
            }
        }
        catch (Exception) { /* 形のおかしい連絡は無視 */ }
    }

    // ===================== アプリ・ファイルを探す =====================
    async Task FindAsync(string q, int seq, int files)
    {
        var cts = NewSearch(false);
        files = Math.Clamp(files, 0, 2);
        if (files == 1 && !cfg.SearchFilesWhileTyping) files = 0;   // ふだんは「f 」のときだけファイルを探す
        try
        {
            // アプリや設定はすぐ返す。ファイルも探すときは、打ち終わるのを少し待ってから、もう一度ぜんぶを返す
            if (files < 2) await SendFound(await search.FindAsync(q, 0, cts.Token), seq, cts);
            if (files == 0) return;
            await Task.Delay(150, cts.Token);
            await SendFound(await search.FindAsync(q, files, cts.Token), seq, cts);
        }
        catch (OperationCanceledException) { }
        catch (Exception) { if (!cts.IsCancellationRequested) Post(new { type = "found", seq, items = Array.Empty<object>() }); }
    }

    /// <summary>「path=」: 場所を決めて探す。</summary>
    async Task FindInPathAsync(string q, int seq)
    {
        var cts = NewSearch(true);
        try { await search.FindInPathAsync(q, r => SendFound(r.Items, seq, cts, r.State, r.Hit), cts.Token); }
        catch (OperationCanceledException) { }
        catch (Exception) { if (!cts.IsCancellationRequested) Post(new { type = "found", seq, items = Array.Empty<object>(), state = "done" }); }
    }

    bool searchingPath;
    CancellationTokenSource NewSearch(bool path)
    {
        searchCts?.Cancel();
        searchingPath = path;
        return searchCts = new CancellationTokenSource();
    }

    // state と hit は「path=」のときだけ (古いページは見ない)
    async Task SendFound(List<Found> list, int seq, CancellationTokenSource cts, string? state = null, string? hit = null)
    {
        var icons = await search.IconsAsync(list);
        if (cts.IsCancellationRequested) return;
        if (found.Count > 400) found.Clear();
        var items = list.Select((f, i) =>
        {
            var id = (++foundSeq).ToString();
            found[id] = f;
            return new { id, kind = f.Kind, name = f.Name, sub = f.Sub, icon = icons[i], reveal = f.Reveal != null, fill = f.Fill };
        }).ToArray();
        Post(new { type = "found", seq, items, state, hit });
    }

    void Post(object message)
    {
        try { web.CoreWebView2?.PostWebMessageAsJson(JsonSerializer.Serialize(message)); } catch (Exception) { }
    }

    static Color ParseColor(string? hex, Color fallback)
    {
        try { return hex is { Length: 7 } && hex[0] == '#' ? ColorTranslator.FromHtml(hex) : fallback; }
        catch (Exception) { return fallback; }
    }

    // ===================== 出し入れ =====================
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == Native.WM_HOTKEY && m.WParam == HotkeyId) { Toggle(); return; }
        base.WndProc(ref m);
    }

    void Toggle() { if (Visible) HideLauncher(); else ShowLauncher(); }

    public void ShowLauncher()
    {
        var screen = Screen.FromPoint(Cursor.Position);   // いまマウスがある画面に出す
        shownAtTick = Environment.TickCount64;
        bool appear = !Visible && Motion;
        Ghost.Clear();
        if (appear) fade.Hold(0);
        Place(screen);
        Show();
        Place(screen);                                    // 拡大率の違う画面へ移ったときのずれを直す
        Native.BringToFront(Handle);
        Activate();
        web.Focus();
        if (appear) fade.Start(0, 255, FadeInMs, fade.Stop);   // 窓はもう前面にあって打てる。見た目だけがあとから追いつく
        Post(new { type = "shown" });
        _ = search.RefreshAppsAsync();   // 新しく入れたアプリも見つかるように (数分に 1 回だけ)
    }

    void HideLauncher()
    {
        if (!Visible) return;
        if (searchingPath) searchCts?.Cancel();   // 大きいフォルダを探している途中なら、しまったらやめる (次に出したとき、ページがまた聞いてくる)
        hiddenAtTick = Environment.TickCount64;
        // 出しかけですぐ引っこめたときは、残像もなし (まだはっきり見えていない)
        if (Motion && hiddenAtTick - shownAtTick > FadeInMs) Ghost.FadeAway(Bounds, border, dark, FadeOutMs);
        Hide();
        fade.Stop();
    }

    // 窓が出る・消えるときの動き。ページの「アニメーション」がオフ、Windows の「アニメーション効果」がオフ、
    // リモートデスクトップ (画面の転送が追いつかない) のときは、すぐ出してすぐ消す
    const int FadeInMs = 130, FadeOutMs = 100;
    bool warmed;

    // 起動して最初の 1 回だけ動きが遅れないように、隠れている間に一度ずつ空回しして、部品を読み込んでおく
    void WarmUp()
    {
        if (warmed) return;
        warmed = true;
        fade.Start(0, 255, 1, fade.Stop);
        Ghost.FadeAway(new Rectangle(-32000, -32000, 1, 1), border, dark, 1);
    }

    bool Motion => pageMotion && Native.AnimationsOn() && !SystemInformation.TerminalServerSession;

    void Place(Screen screen)
    {
        float scale = Native.ScaleOf(screen);
        var wa = screen.WorkingArea;
        int w = Math.Min((int)Math.Round(WidthDip * scale), wa.Width - 32);
        Bounds = new Rectangle(wa.Left + (wa.Width - w) / 2, wa.Top + (int)(wa.Height * 0.2), w, HeightFor(screen, scale));
    }

    void ApplyHeight(Screen screen) => Height = HeightFor(screen, Native.ScaleOf(screen));

    int HeightFor(Screen screen, float scale) =>
        (int)Math.Clamp(Math.Ceiling(contentCss * scale), MinHeightDip * scale, screen.WorkingArea.Height * 0.74);

    // ほかのウィンドウをさわったら引っこむ
    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        if (cfg.Stay) return;
        // 出した直後は、前面に出る途中でフォーカスが一瞬よそへ行くことがある。そこで引っこめず、取り直す
        if (Environment.TickCount64 - shownAtTick < 400)
        {
            BeginInvoke(() => { if (Visible) { Native.BringToFront(Handle); Activate(); web.Focus(); } });
            return;
        }
        HideLauncher();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!exiting && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; HideLauncher(); return; }
        base.OnFormClosing(e);
    }

    // ===================== タイマーの通知 =====================
    // ページは隠れている間は動きが止まりがちなので、時間の見張りはこちらでやる
    void CheckTimers()
    {
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        foreach (var (id, t) in timers)
        {
            if (t.EndAt > now || !fired.Add(id + ":" + t.EndAt)) continue;
            if (now - t.EndAt > 60000) continue;   // アプリを閉じている間に終わったものは鳴らさない
            SystemSounds.Exclamation.Play();
            tray.ShowBalloonTip(10000, T("⏰ 時間です", "⏰ Time's up"), t.Label, ToolTipIcon.None);
        }
    }

    // ===================== トレイ =====================
    ContextMenuStrip BuildMenu()
    {
        var menu = new ContextMenuStrip();
        openItem = new ToolStripMenuItem(T("開く", "Open"), null, (_, _) => ShowLauncher());
        openItem.Font = new Font(openItem.Font, FontStyle.Bold);
        menu.Items.Add(openItem);
        menu.Items.Add(T("設定…", "Settings…"), null, (_, _) => OpenSettings());
        menu.Items.Add(T("再読み込み (最新版を取り直す)", "Reload (fetch the latest)"), null, async (_, _) => { staleRetries = 0; await FreshReloadAsync(); });
        menu.Items.Add(T("ブラウザ版を開く", "Open the web version"), null, (_, _) => OpenExternal(baseUri));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(T("終了", "Quit"), null, (_, _) => ExitApp());
        return menu;
    }

    public void OpenSettings() => OpenSettings(null);
    void OpenSettings(Updater.Info? found)
    {
        if (settings == null)
        {
            WinSettings.Start();
            settings = new Ui.SettingsWindow(new WinSettings(this, cfg));
            settings.Closed += (_, _) => settings = null;
            settings.Opened += (s, _) =>
            {
                if ((s as Ui.SettingsWindow)?.TryGetPlatformHandle()?.Handle is { } h) Native.BringToFront(h);
            };
            settings.Show();
        }
        if (found != null) settings.SetFound(WinSettings.ToUi(found));
        settings.Activate();
    }

    /// <summary>入力欄を出して、ページの設定 (見た目・言語など) を開く。</summary>
    public void ShowPageSettings() { ShowLauncher(); Post(new { type = "openSettings" }); }

    void Balloon(string text, ToolTipIcon icon, Action? onClick = null, int ms = 8000)
    {
        balloonAction = onClick;
        tray.ShowBalloonTip(ms, "トイエバ", text, icon);
    }

    // ===================== 更新の確認 =====================
    async Task CheckUpdateAsync()
    {
        if (!cfg.CheckUpdates) return;
        var info = await Updater.CheckAsync();
        if (info == null || info.Version == notifiedVersion) return;
        notifiedVersion = info.Version;
        Balloon(T($"新しいバージョン v{info.Version.ToString(3)} があります。クリックで更新できます。", $"Version {info.Version.ToString(3)} is available. Click to update."),
                ToolTipIcon.Info, () => OpenSettings(info), 12000);
    }

    public async void ExitApp()
    {
        if (exiting) return;
        exiting = true;
        if (IsHandleCreated) Native.UnregisterHotKey(Handle, HotkeyId);
        tray.Visible = false;
        Hide();
        await CloseWebViewsAsync();
        Application.Exit();
    }

    /// <summary>
    /// WebView2 を閉じて、ブラウザのプロセスが終わるまで待つ (最大 5 秒)。
    /// WebView2 はページの保存 (localStorage) を少し遅らせてまとめて書くので、待たずに終えると
    /// 直前の変更 (消したブックマークなど) が書かれないまま消え、次に開いたとき元に戻ってしまう。
    /// </summary>
    async Task CloseWebViewsAsync()
    {
        var env = web.CoreWebView2?.Environment;
        var exited = new TaskCompletionSource();
        if (env != null) env.BrowserProcessExited += (_, _) => exited.TrySetResult();
        try { settings?.Close(); } catch (Exception) { }
        try { web.Dispose(); } catch (Exception) { }
        if (env != null) await Task.WhenAny(exited.Task, Task.Delay(5000));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { updateTick.Dispose(); tray.Dispose(); timerTick.Dispose(); retryTick.Dispose(); readyWatch.Dispose(); reloadTick.Dispose(); search.Dispose(); web.Dispose(); }
        base.Dispose(disposing);
    }
}
