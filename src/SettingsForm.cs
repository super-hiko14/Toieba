using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace Toieba;

/// <summary>
/// アプリの設定 (トレイの「設定」から開く)。呼び出しキー・検索の候補・起動・更新の確認。
/// 見た目は settings.html (埋め込み) を WebView2 で描き、値と操作はここが持つ。
/// テーマや言語はページ側の設定 (歯車) が持つので、ここにはない。
/// </summary>
sealed class SettingsForm : Form
{
    const int PageWidth = 560, ScrollBarWidth = 10;   // スクロールバーの幅は settings.html と同じ
    static readonly Color Card = Color.FromArgb(0xFB, 0xFA, 0xF7), Sub = Color.FromArgb(0x71, 0x6C, 0x62);

    readonly LauncherForm launcher;
    readonly AppSettings cfg;
    readonly bool ja = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ja";
    string T(string japanese, string english) => ja ? japanese : english;

    readonly WebView2 web;
    readonly TaskCompletionSource<bool> ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    /// <summary>ページを描き終えたら true (WebView2 が使えなければ false)。</summary>
    public Task<bool> Ready => ready.Task;

    Updater.Info? found;
    bool capturing, updateBusy, usageCleared;
    string keyNote = "", keyTone = "", updateNote = "", updateBtn;
    int pageHeight = 600;

    public SettingsForm(LauncherForm launcher, AppSettings cfg)
    {
        this.launcher = launcher;
        this.cfg = cfg;
        updateBtn = T("更新を確認", "Check for updates");

        Text = T("トイエバの設定", "Toieba Settings");
        Font = new Font("Yu Gothic UI", 9.75f);
        AutoScaleMode = AutoScaleMode.None;   // 大きさはページの高さと画面の拡大率から決める
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Card;
        Icon = launcher.Icon;
        Opacity = 0;   // ページを描き終えるまでは見せない (白や途中の形が一瞬見えないように)
        ApplySize();

        web = new WebView2 { Dock = DockStyle.Fill, DefaultBackgroundColor = Card };
        Controls.Add(web);
        ShowKeyState();
    }

    int Px(int css) => (int)Math.Round(css * DeviceDpi / 96.0);
    void ApplySize()
    {
        // 小さい画面や拡大率の高い画面では、画面に収まる高さで止めて中をスクロールさせる (下の「閉じる」に届かなくならないように)
        var wa = (IsHandleCreated ? Screen.FromHandle(Handle) : Screen.FromPoint(Cursor.Position)).WorkingArea;
        int frame = Height - ClientSize.Height;
        int max = wa.Height - frame - Px(16);
        bool scroll = Px(pageHeight) > max;
        var size = new Size(Px(PageWidth) + (scroll ? Px(ScrollBarWidth) : 0), Math.Min(Px(pageHeight), max));
        if (ClientSize != size) ClientSize = size;
        // まだ見せていないうちは真ん中に置き直す (高さはページを描いてから決まるので)
        if (IsHandleCreated && (Opacity == 0 || Bottom > wa.Bottom || Top < wa.Top)) Top = Math.Max(wa.Top, wa.Top + (wa.Height - Height) / 2);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Native.SetFrame(Handle, Color.FromArgb(0xE6, 0xE2, 0xD9), dark: false);
        Native.SetCaption(Handle, Card, Sub);
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        ApplySize();
    }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        // 何かでページが出てこなくても、少し待ったら窓は見せる
        var reveal = new System.Windows.Forms.Timer { Interval = 2500 };
        reveal.Tick += (_, _) => { reveal.Dispose(); Opacity = 1; };
        reveal.Start();
        try
        {
            var env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(AppSettings.DataDir, "WebView2"));
            await web.EnsureCoreWebView2Async(env);
        }
        catch (Exception ex)
        {
            ready.TrySetResult(false);
            Opacity = 1;
            MessageBox.Show(this, T("設定画面を開けませんでした。\n", "Could not open the settings.\n") + ex.Message, "トイエバ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Close();
            return;
        }
        if (IsDisposed) return;
        var core = web.CoreWebView2;
        var s = core.Settings;
        s.AreDefaultContextMenusEnabled = cfg.DevTools;
        s.AreDevToolsEnabled = cfg.DevTools;
        s.AreBrowserAcceleratorKeysEnabled = false;
        s.IsStatusBarEnabled = false;
        s.IsZoomControlEnabled = false;
        s.IsPinchZoomEnabled = false;
        s.IsSwipeNavigationEnabled = false;
        s.IsPasswordAutosaveEnabled = false;
        s.IsGeneralAutofillEnabled = false;
        core.NewWindowRequested += (_, e) => e.Handled = true;
        core.NavigationStarting += (_, e) =>
        {
            // この窓に出すのは埋め込みの設定ページだけ
            if (e.Uri.StartsWith("http", StringComparison.OrdinalIgnoreCase)) e.Cancel = true;
        };
        core.WebMessageReceived += OnMessage;
        core.NavigateToString(PageHtml());
    }

    string PageHtml()
    {
        using var stream = typeof(SettingsForm).Assembly.GetManifestResourceStream("Toieba.settings.html")!;
        using var reader = new StreamReader(stream);
        var init = JsonSerializer.Serialize(new { ja, state = State() }).Replace("</", "<\\/");
        return reader.ReadToEnd().Replace("/*INIT*/null", init);
    }

    object State() => new
    {
        hotkey = launcher.ActiveHotkey ?? cfg.Hotkey, capturing, keyNote, keyTone,
        apps = cfg.SearchApps, settings = cfg.SearchSettings, folders = cfg.SearchFolders, files = cfg.SearchFilesWhileTyping, web = cfg.SearchWeb,
        count = Math.Clamp(cfg.SearchCount, 3, 8), minChars = Math.Clamp(cfg.SearchMinChars, 1, 3), prefix = cfg.FilePrefix, hiddenCount = launcher.HiddenCount,
        auto = Installer.IsAutoStart(), checkUpdates = cfg.CheckUpdates, version = Installer.VersionText,
        updateNote, updateBtn, updateBusy, usageCleared,
    };

    void Push()
    {
        if (web.CoreWebView2 != null && !IsDisposed) web.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(State()));
    }

    async void OnMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        JsonNode? m;
        try { m = JsonNode.Parse(e.WebMessageAsJson); } catch (JsonException) { return; }
        bool On(string name) => m?[name]?.GetValue<bool>() ?? false;
        switch (m?["type"]?.GetValue<string>())
        {
            case "ready":
                ready.TrySetResult(true);
                Opacity = 1;
                break;
            case "size":
                pageHeight = Math.Clamp(m["h"]?.GetValue<int>() ?? pageHeight, 200, 1200);
                ApplySize();
                break;
            case "capture":
                if (On("on")) StartCapture(); else EndCapture();
                break;
            case "plainKey":
                SetKeyNote(T("Ctrl か Alt を組み合わせてください (例: Ctrl+Space)", "Include Ctrl or Alt (e.g. Ctrl+Space)"), "bad");
                break;
            case "combo":
                Combo(On("ctrl"), On("alt"), On("shift"), (Keys)(m["vk"]?.GetValue<int>() ?? 0));
                break;
            case "resetKey":
                EndCapture();
                SetKey("Alt+Space");
                break;
            case "toggle":
                bool v = On("value");
                switch (m["name"]?.GetValue<string>())
                {
                    case "apps": cfg.SearchApps = v; break;
                    case "settings": cfg.SearchSettings = v; break;
                    case "folders": cfg.SearchFolders = v; break;
                    case "files": cfg.SearchFilesWhileTyping = v; break;
                    case "web": cfg.SearchWeb = v; break;
                    default: return;
                }
                launcher.SearchSettingsChanged();
                break;
            case "count":
                cfg.SearchCount = Math.Clamp(m["value"]?.GetValue<int>() ?? 5, 3, 8);
                launcher.SearchSettingsChanged();
                break;
            case "minChars":
                cfg.SearchMinChars = Math.Clamp(m["value"]?.GetValue<int>() ?? 1, 1, 3);
                launcher.SearchSettingsChanged();
                break;
            case "prefix":
                // 空白なしの短い言葉だけ。空にしたら「f」に戻す
                var p = new string((m["value"]?.GetValue<string>() ?? "").Where(c => !char.IsWhiteSpace(c) && !char.IsControl(c)).Take(12).ToArray());
                cfg.FilePrefix = p.Length > 0 ? p : "f";
                launcher.SearchSettingsChanged();
                Push();
                break;
            case "resetHidden":
                launcher.ResetHidden();
                Push();
                break;
            case "resetUsage":
                launcher.ResetSearchUsage();
                usageCleared = true;
                Push();
                break;
            case "auto":
                Installer.SetAutoStart(On("value"));
                Push();
                break;
            case "checkUpdates":
                cfg.CheckUpdates = On("value");
                cfg.Save();
                break;
            case "update":
                await OnUpdateClick();
                break;
            case "open":
                switch (m["what"]?.GetValue<string>())
                {
                    case "download": Open(Installer.DownloadPage); break;
                    case "web": Open(cfg.Url); break;
                    case "file":
                        cfg.Save();
                        try { Process.Start(new ProcessStartInfo("notepad.exe", "\"" + AppSettings.ConfigPath + "\"") { UseShellExecute = true }); } catch (Exception) { }
                        break;
                }
                break;
            case "close":
                Close();
                break;
        }
    }

    static void Open(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch (Exception) { }
    }

    // ===================== 呼び出しキー =====================
    // 入力中は登録中のキーを一時的に外す (外さないと押したキーが届かない)
    void StartCapture()
    {
        if (capturing) return;
        capturing = true;
        launcher.SuspendHotkey();
        SetKeyNote(T("新しい組み合わせを押してください (Esc でやめる)", "Press the new key combination (Esc to cancel)"), "");
    }

    void EndCapture()
    {
        if (!capturing) return;
        capturing = false;
        launcher.ResumeHotkey();
        ShowKeyState();
        Push();
    }

    // Ctrl / Alt を含む押し方は、ページより先にここへ来る (Alt+Space の窓メニューなどに取られないように)
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (capturing)
        {
            var key = keyData & Keys.KeyCode;
            if (key is Keys.ControlKey or Keys.ShiftKey or Keys.Menu or Keys.LWin or Keys.RWin) return base.ProcessCmdKey(ref msg, keyData);
            if ((keyData & (Keys.Control | Keys.Alt)) != 0)
            {
                Combo(keyData.HasFlag(Keys.Control), keyData.HasFlag(Keys.Alt), keyData.HasFlag(Keys.Shift), key);
                return true;
            }
            if (keyData == Keys.Escape) { EndCapture(); return true; }
        }
        else if (keyData == Keys.Escape) { Close(); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    void Combo(bool ctrl, bool alt, bool shift, Keys key)
    {
        if (!capturing || key == Keys.None || key is Keys.ControlKey or Keys.ShiftKey or Keys.Menu or Keys.LWin or Keys.RWin) return;
        var parts = new List<string>();
        if (ctrl) parts.Add("Ctrl");
        if (alt) parts.Add("Alt");
        if (shift) parts.Add("Shift");
        parts.Add(key.ToString());
        EndCapture();
        SetKey(string.Join("+", parts));
    }

    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        EndCapture();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        if (capturing) { capturing = false; launcher.ResumeHotkey(); }
        base.OnFormClosed(e);
    }

    void SetKeyNote(string text, string tone)
    {
        keyNote = text;
        keyTone = tone;
        Push();
    }

    void ShowKeyState()
    {
        if (launcher.ActiveHotkey == null)
        { keyNote = T("このキーはほかのアプリが使っています。別の組み合わせにしてください。", "This key is used by another app. Choose another combination."); keyTone = "bad"; }
        else if (!string.Equals(launcher.ActiveHotkey, cfg.Hotkey, StringComparison.OrdinalIgnoreCase))
        { keyNote = T($"{cfg.Hotkey} はほかのアプリが使っているため、代わりに {launcher.ActiveHotkey} を使っています。", $"{cfg.Hotkey} is taken, so {launcher.ActiveHotkey} is used instead."); keyTone = "warn"; }
        else
        { keyNote = T("キーの絵か「キーを変える」を押して、新しい組み合わせを押すと変えられます。", "Click the keys or \"Change key\", then press a new combination."); keyTone = ""; }
    }

    void SetKey(string hotkey)
    {
        if (!launcher.TrySetHotkey(hotkey))
        {
            ShowKeyState();
            SetKeyNote(T($"{hotkey} はほかのアプリが使っていて登録できませんでした。", $"Could not use {hotkey} (another app is using it)."), "bad");
            return;
        }
        SetKeyNote(T($"{hotkey} で呼び出せるようにしました。", $"Toieba now opens with {hotkey}."), "good");
    }

    // ===================== 更新 =====================
    async Task OnUpdateClick()
    {
        updateBusy = true;
        if (found != null)
        {
            updateNote = T("ダウンロードしています…", "Downloading…");
            Push();
            var error = await Updater.DownloadAndRunAsync(found);
            updateNote = error == null ? T("セットアップ画面の「更新する」を押してください。", "Press \"Update\" in the setup window.")
                                       : T("ダウンロードできませんでした: ", "Download failed: ") + error;
            updateBusy = false;
            Push();
            return;
        }
        updateNote = T("確認しています…", "Checking…");
        Push();
        found = await Updater.CheckAsync();
        if (found == null) updateNote = T("最新のバージョンです。", "You're up to date.");
        else ShowFound(found);
        updateBusy = false;
        Push();
    }

    void ShowFound(Updater.Info info)
    {
        updateNote = T($"新しいバージョン v{info.Version.ToString(3)} があります。", $"Version {info.Version.ToString(3)} is available.") + (info.Notes.Length > 0 ? "\n" + info.Notes : "");
        updateBtn = T("今すぐ更新", "Update now");
    }

    public void SetFound(Updater.Info info)
    {
        found = info;
        ShowFound(info);
        Push();
    }

    /// <summary>開発用 (--snapshot): ページの見た目を PNG にする。</summary>
    public async Task SavePreviewAsync(string path)
    {
        using var file = File.Create(path);
        await web.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, file);
    }
}
