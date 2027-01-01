using System.Text.Encodings.Web;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Platform;
using Avalonia.Threading;
using Toieba.Ui;

namespace Toieba;

/// <summary>
/// 画面の上のほうに出る入力欄と、メニューバー (トレイ) のアイコン。中身は Web 版のページ (…/toieba/?app=1) をそのまま出すだけで、
/// 計算などのロジックは一切持たない。Windows 版の LauncherForm と同じ役目で、ページとの話し方も同じ。
/// </summary>
sealed class Launcher
{
    const double MinHeight = 64;
    readonly AppSettings cfg;
    readonly IDesk desk;
    readonly Action quit;
    readonly IBox box;
    readonly IHotkey hotkey;
    readonly Search search;
    readonly Finder finder;
    readonly Uri page;
    readonly bool ja = Product.Japanese;
    string T(string j, string e) => ja ? j : e;

    double height = MinHeight;
    bool pageReady, pageOk, exiting, suspended, changing;
    int staleRetries;
    long hiddenAt;
    string? active;
    Version? notified;
    SettingsWindow? settings;
    readonly DispatcherTimer tick = new() { Interval = TimeSpan.FromMilliseconds(500) }, retry = new() { Interval = TimeSpan.FromSeconds(15) },
        watch = new() { Interval = TimeSpan.FromSeconds(6) }, reload = new() { Interval = TimeSpan.FromHours(6) }, update = new() { Interval = TimeSpan.FromSeconds(15) };
    readonly Dictionary<string, (string Label, long EndAt)> timers = new();
    readonly HashSet<string> fired = new();
    TrayIcon? tray;
    NativeMenuItem? openItem;

    // 設定のキーがほかのアプリに取られていたときに順に試すキー
    static readonly string[] Fallback = ["Alt+Shift+Space", "Ctrl+Shift+Space"];

    public AppSettings Settings => cfg;
    public IDesk System => desk;
    public string? ActiveHotkey => active;
    public bool? PageDark { get; private set; }
    public string PageAccent { get; private set; } = "#95af9d";
    public double PageRound { get; private set; } = 1;

    public Launcher(AppSettings cfg, IDesk desk, Action quit)
    {
        (this.cfg, this.desk, this.quit) = (cfg, desk, quit);
        page = new Uri(cfg.Url);
        search = new Search(ja, cfg);
        finder = new Finder(search, cfg, Post);
        box = desk.NewBox(page);
        box.Message += OnMessage;
        box.Loaded += () => { if (!pageReady) { watch.Stop(); watch.Start(); } };
        box.Failed += () => { pageOk = false; box.LoadHtml(OfflineHtml()); retry.Start(); };   // つながらない。案内を出して、しばらくしたら読み直す
        box.LostFocus += () => { if (!cfg.Stay) Hide(); };
        hotkey = desk.NewHotkey();
        hotkey.Pressed += Toggle;

        tick.Tick += (_, _) => CheckTimers(); tick.Start();
        retry.Tick += (_, _) => { retry.Stop(); Navigate(); };
        // 読み込めたのにページから「準備できた」の連絡が来ない = 保存してある古い版を開いている。捨てて読み直す
        watch.Tick += async (_, _) => { watch.Stop(); if (pageReady || staleRetries >= 5) return; staleRetries++; await FreshAsync(); };
        reload.Tick += (_, _) => { if (!box.Visible && pageOk) Navigate(); }; reload.Start();   // 開きっぱなしでも Web の更新を拾う
        update.Tick += async (_, _) => { update.Interval = TimeSpan.FromDays(1); await CheckUpdateAsync(); }; update.Start();
        _ = search.RefreshAppsAsync(true);
    }

    public async Task StartAsync()
    {
        MakeTray();
        Navigate();
        if (cfg.ShowOnStart) Show();
        await RegisterAsync();
        if (cfg.FirstRun)
        {
            desk.Notify(Product.Name, T($"{Reads(active) ?? "アイコン"} でいつでも呼び出せます。", $"Summon it anytime with {Reads(active) ?? "the icon"}. ") +
                (OperatingSystem.IsMacOS() ? T("設定や終了はメニューバーのアイコンから。", "Settings and Quit are in the menu bar icon.") : T("設定は、歯車を押すか「設定」と打つと開きます。", "Click the gear or type \"settings\" to open Settings.")), false, Show);
            if (!cfg.ShowOnStart) Show();
        }
        else if (active == null)
            desk.Notify(Product.Name, T($"{Reads(cfg.Hotkey)} を使えませんでした (ほかのアプリが使用中)。設定で変えられます。", $"Could not use {Reads(cfg.Hotkey)} (another app is using it). You can change it in Settings."), false, OpenSettings);
    }

    /// <summary>キーの組み合わせを、キーボードに書いてある字で。</summary>
    string? Reads(string? key) => key == null ? null : string.Join(OperatingSystem.IsMacOS() ? " " : "+", key.Split('+').Select(k => KeyNames.Label(k, Kind)));
    public static System3 Kind => OperatingSystem.IsMacOS() ? System3.Mac : System3.Linux;

    // ===================== 呼び出しキー =====================
    async Task RegisterAsync()
    {
        hotkey.Unregister();
        active = null;
        foreach (var k in new[] { cfg.Hotkey }.Concat(Fallback).Distinct())
            if (await hotkey.RegisterAsync(k) is { } got) { active = got; break; }
        HotkeyChanged();
    }

    void HotkeyChanged()
    {
        if (openItem != null) openItem.Header = T("開く", "Open") + (active != null ? "  (" + Reads(active) + ")" : "");
        if (tray != null) tray.ToolTipText = Product.Name + (active != null ? " (" + Reads(active) + ")" : "");
        if (pageReady) PostHello();
        settings?.Refresh();
    }

    public void SuspendHotkey() { if (!suspended) { hotkey.Unregister(); suspended = true; } }
    public async void ResumeHotkey() { if (suspended && !changing) { suspended = false; await RegisterAsync(); } }

    /// <summary>設定画面から呼び出しキーを変える。登録できなければ false (前のキーのまま)。</summary>
    public async Task<bool> TrySetHotkeyAsync(string key)
    {
        changing = true;
        try
        {
            hotkey.Unregister();
            if (await hotkey.RegisterAsync(key) is not { } got) { await RegisterAsync(); return false; }
            suspended = false;
            cfg.Hotkey = key; cfg.Save();
            active = got;
            HotkeyChanged();
            return true;
        }
        finally { changing = false; }
    }

    // ===================== ページ =====================
    Uri AppUrl => new UriBuilder(page) { Query = (page.Query.Length > 1 ? page.Query.TrimStart('?') + "&" : "") + "app=1" }.Uri;
    void Navigate() { pageReady = false; box.Navigate(AppUrl); }
    async Task FreshAsync() { await box.ClearCacheAsync(); Navigate(); }

    string OfflineHtml()
    {
        bool dark = PageDark ?? Avalonia.Application.Current?.ActualThemeVariant == Avalonia.Styling.ThemeVariant.Dark;
        return "<!doctype html><meta charset=utf-8><body style=\"margin:0;height:100vh;display:flex;align-items:center;padding:0 24px;box-sizing:border-box;font:15px system-ui,sans-serif;background:" +
            (dark ? "#21201D;color:#A39E93" : "#FBFAF7;color:#716C62") + "\">" + T("トイエバに接続できません。ネットワークを確認してください (自動で再試行します)", "Can't reach Toieba. Check your connection (retrying automatically)") + "</body>";
    }

    static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.Default };
    void Post(object message) => box.Post(JsonSerializer.Serialize(message, Json));

    // features: このアプリができること。ページはこれを見て、アプリ版だけの機能を出す。os は、キーの書き方を合わせるため
    void PostHello() => Post(new
    {
        type = "hello", hotkey = Reads(active) ?? T("アイコン", "The icon"), version = Product.VersionText, os = OperatingSystem.IsMacOS() ? "mac" : "linux", features = new[] { "launch", "path" },
        launch = new { web = cfg.SearchWeb, filePrefix = cfg.FilePrefix, hide = true },
    });
    public void SearchSettingsChanged() { cfg.Save(); if (pageReady) PostHello(); }
    public bool HasUsage => search.HasUsage;
    public void ResetUsage() => search.ResetUsage();

    void OnMessage(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var m = doc.RootElement;
            if (m.ValueKind != JsonValueKind.Object || !m.TryGetProperty("type", out var type)) return;
            switch (type.GetString())
            {
                case "ready":
                    pageOk = pageReady = true; staleRetries = 0; watch.Stop();
                    PostHello();
                    if (box.Visible) Post(new { type = "shown" });
                    break;
                case "size":
                    height = Math.Max(MinHeight, m.GetProperty("height").GetDouble());
                    box.SetHeight(height);
                    break;
                case "hide": Hide(); break;
                case "copy":
                    bool secret = m.TryGetProperty("secret", out var sc) && sc.ValueKind == JsonValueKind.True;
                    if (m.GetProperty("text").GetString() is { Length: > 0 } text && !desk.CopyText(text, secret)) Post(new { type = "copyFailed" });
                    break;
                case "theme":
                    PageDark = m.GetProperty("dark").GetBoolean();
                    if (m.GetProperty("bg").GetString() is { Length: 7 } bg && m.GetProperty("border").GetString() is { Length: 7 } line) box.SetLook(bg, line, PageDark == true);
                    if (m.TryGetProperty("accent", out var ac) && ac.GetString() is { Length: 7 } hex && hex[0] == '#') PageAccent = hex;
                    if (m.TryGetProperty("round", out var ro) && ro.TryGetDouble(out var rad)) PageRound = Math.Clamp(rad, 0, 1);
                    settings?.ApplyLook();
                    break;
                case "timers":
                    timers.Clear();
                    foreach (var t in m.GetProperty("timers").EnumerateArray())
                        timers[t.GetProperty("id").GetString() ?? ""] = (t.GetProperty("label").GetString() ?? "", t.GetProperty("endAt").GetInt64());
                    break;
                case "quit": Exit(); break;
                case "appSettings": Hide(); OpenSettings(); break;
                case "search" or "hideFound" or "launch":
                    if (finder.Handle(type.GetString()!, m)) Hide();
                    break;
            }
        }
        catch (Exception) { /* 形のおかしい連絡は無視 */ }
    }

    // ===================== 出し入れ =====================
    public void Toggle()
    {
        if (box.Visible) Hide();
        else if (Environment.TickCount64 - hiddenAt > 250) Show();
    }

    public void Show()
    {
        box.Show(height);
        Post(new { type = "shown" });
        _ = search.RefreshAppsAsync();   // 新しく入れたアプリも見つかるように (数分に 1 回だけ)
    }

    void Hide()
    {
        if (!box.Visible) return;
        finder.Pause();
        hiddenAt = Environment.TickCount64;
        box.Hide();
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
            desk.Notify(T("⏰ 時間です", "⏰ Time's up"), t.Label, true, Show);
        }
    }

    // ===================== メニュー =====================
    void MakeTray()
    {
        NativeMenuItem Item(string text, Action act) { var i = new NativeMenuItem(text); i.Click += (_, _) => act(); return i; }
        openItem = Item(T("開く", "Open"), Show);
        var menu = new NativeMenu
        {
            openItem, Item(T("設定…", "Settings…"), OpenSettings), Item(T("再読み込み (最新版を取り直す)", "Reload (fetch the latest)"), async () => { staleRetries = 0; await FreshAsync(); }),
            Item(T("ブラウザ版を開く", "Open the web version"), () => desk.Open(page.ToString())), new NativeMenuItemSeparator(), Item(T("終了", "Quit"), Exit),
        };
        // Mac のメニューバーは、明るさに合わせて色が変わる 1 色の絵にするきまり
        bool mac = OperatingSystem.IsMacOS();
        tray = new TrayIcon { Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://Toieba.Ui/Assets/" + (mac ? "menubar.png" : "icon.png")))), Menu = menu, ToolTipText = Product.Name, IsVisible = true };
        if (mac) MacOSProperties.SetIsTemplateIcon(tray, true);
        tray.Clicked += (_, _) => Toggle();
        TrayIcon.SetIcons(Avalonia.Application.Current!, [tray]);
    }

    public void OpenSettings() => OpenSettings(null);
    void OpenSettings(Updater.Info? found)
    {
        if (settings == null)
        {
            settings = new SettingsWindow(new DeskSettings(this));
            settings.Closed += (_, _) => settings = null;
            settings.Show();
        }
        if (found != null) settings.SetFound(DeskSettings.ToUi(found));
        settings.Activate();
    }

    /// <summary>入力欄を出して、ページの設定 (見た目・言語など) を開く。</summary>
    public void ShowPageSettings() { Show(); Post(new { type = "openSettings" }); }

    async Task CheckUpdateAsync()
    {
        if (!cfg.CheckUpdates || await Updater.PeekAsync() is not { } info || info.Version == notified) return;
        notified = info.Version;
        desk.Notify(Product.Name, T($"新しいバージョン v{info.Version.ToString(3)} があります。押すと更新できます。", $"Version {info.Version.ToString(3)} is available. Click to update."), false, () => OpenSettings(info));
    }

    public void Exit()
    {
        if (exiting) return;
        exiting = true;
        hotkey.Dispose();
        box.Close();
        settings?.Close();
        if (tray != null) tray.IsVisible = false;
        Single.Close();
        quit();
    }
}
