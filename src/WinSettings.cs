using System.Diagnostics;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Themes.Simple;
using Avalonia.Win32.Input;
using Toieba.Ui;

namespace Toieba;

/// <summary>
/// 設定画面 (ui フォルダ) と、この本体のあいだをつなぐ。
/// 画面は 3 つの OS で同じものを使い、Windows でしかできないこと (キーの登録・レジストリなど) はここが受け持つ。
/// </summary>
sealed class WinSettings(LauncherForm launcher, AppSettings cfg) : ISettingsHost
{
    sealed class App : Avalonia.Application { public override void Initialize() => Styles.Add(new SimpleTheme()); }
    static bool started;

    /// <summary>画面の部品は、はじめて設定を開いたときに用意する (ふだんの起動とメモリに響かないように)。</summary>
    static void Start()
    {
        if (started) return;
        started = true;
        AppBuilder.Configure<App>().With(new Win32PlatformOptions { RenderingMode = [Win32RenderingMode.Software] }).UseWin32().UseSkia().UseHarfBuzz().SetupWithoutStarting();
    }

    public static SettingsBase Create(LauncherForm launcher, AppSettings cfg)
    {
        Start();
        var host = new WinSettings(launcher, cfg);
        SettingsBase w = Environment.GetEnvironmentVariable("TOIEBA_PLAN") == "2" ? new WordsWindow(host) : new DeskWindow(host);   // 見比べる間だけ
        var keys = new KeyFilter(w);
        global::System.Windows.Forms.Application.AddMessageFilter(keys);
        w.Closed += (_, _) => global::System.Windows.Forms.Application.RemoveMessageFilter(keys);
        w.Opened += (_, _) => { Caption(w); if (Handle(w) is var h && h != 0) Native.BringToFront(h); };
        w.LookChanged += (_, _) => Caption(w);
        // Alt+Space は、ふつう窓のメニューを出すキー。キーを聞いている間は、メニューを出さずに受け取る
        Win32Properties.AddWndProcHookCallback(w, (nint _, uint msg, nint wp, nint _, ref bool handled) =>
        {
            const uint SysKeyDown = 0x104, SysChar = 0x106, SysCommand = 0x112;
            if (msg == SysKeyDown && wp == (nint)Keys.Space && w.Capturing)
            {
                handled = swallow = true;
                var m = global::System.Windows.Forms.Control.ModifierKeys;
                w.Take(new KeyCombo(m.HasFlag(Keys.Control), true, m.HasFlag(Keys.Shift), false, Avalonia.Input.Key.Space, Avalonia.Input.PhysicalKey.Space));
            }
            else if (swallow && ((msg == SysChar && wp == ' ') || (msg == SysCommand && (wp & 0xFFF0) == 0xF100))) { handled = true; if (msg == SysChar) swallow = false; }
            return 0;
        });
        return w;
    }
    static bool swallow;

    /// <summary>
    /// WinForms の繰り返し処理は、自分の部品ではない窓への Enter・Esc・Tab・矢印を、昔ながらのダイアログのキーとして食べてしまう。
    /// 設定画面へのキーは、その前にそのまま渡す。
    /// </summary>
    sealed class KeyFilter(SettingsBase w) : IMessageFilter
    {
        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg is < 0x100 or > 0x109 || m.HWnd == 0 || m.HWnd != Handle(w)) return false;
            var msg = new MSG { Hwnd = m.HWnd, Message = (uint)m.Msg, WParam = m.WParam, LParam = m.LParam };
            TranslateMessage(ref msg);
            DispatchMessageW(ref msg);
            return true;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct MSG { public nint Hwnd; public uint Message; public nint WParam, LParam; public uint Time; public int X, Y; }
        [DllImport("user32.dll")] static extern bool TranslateMessage(ref MSG m);
        [DllImport("user32.dll")] static extern nint DispatchMessageW(ref MSG m);
    }

    static nint Handle(SettingsBase w) => w.TryGetPlatformHandle()?.Handle ?? 0;

    /// <summary>窓の帯を、中の地の色にそろえる (Windows 11)。</summary>
    static void Caption(SettingsBase w)
    {
        if (Handle(w) is not (not 0 and var h)) return;
        bool dark = w.ActualThemeVariant == Avalonia.Styling.ThemeVariant.Dark;
        var ground = (w.Background as Avalonia.Media.ISolidColorBrush)?.Color ?? default;
        var back = Color.FromArgb(ground.R, ground.G, ground.B);
        Native.SetFrame(h, dark ? Color.FromArgb(0x35, 0x33, 0x2E) : Color.FromArgb(0xD8, 0xD3, 0xC8), dark);
        Native.SetCaption(h, back, dark ? Color.FromArgb(0xA3, 0x9E, 0x93) : Color.FromArgb(0x5A, 0x57, 0x4F));
    }

    public System3 System => System3.Windows;
    public bool Japanese { get; } = global::System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ja";
    public string AppName => Installer.AppName;
    public string Version => Installer.VersionText;
    public bool? Dark => launcher.PageDark;
    public string Accent => launcher.PageAccent;

    // ---- 呼び出しキー
    public string Hotkey => cfg.Hotkey;
    public string? ActiveHotkey => launcher.ActiveHotkey;
    public string DefaultHotkey => "Alt+Space";
    public bool TrySetHotkey(string hotkey) => launcher.TrySetHotkey(hotkey);
    public void SuspendHotkey() => launcher.SuspendHotkey();
    public void ResumeHotkey() => launcher.ResumeHotkey();
    public string? Describe(KeyCombo k)
    {
        if (!k.Ctrl && !k.Alt) return null;
        var key = (Keys)KeyInterop.VirtualKeyFromKey(k.Key);
        if (key == Keys.None) return null;
        var parts = new List<string>();
        if (k.Ctrl) parts.Add("Ctrl");
        if (k.Alt) parts.Add("Alt");
        if (k.Shift) parts.Add("Shift");
        parts.Add(key.ToString());
        return string.Join('+', parts);
    }

    // ---- 検索
    void Tell() => launcher.SearchSettingsChanged();
    public bool SearchApps { get => cfg.SearchApps; set { cfg.SearchApps = value; Tell(); } }
    public bool SearchSettings { get => cfg.SearchSettings; set { cfg.SearchSettings = value; Tell(); } }
    public bool SearchFolders { get => cfg.SearchFolders; set { cfg.SearchFolders = value; Tell(); } }
    public bool SearchFiles { get => cfg.SearchFilesWhileTyping; set { cfg.SearchFilesWhileTyping = value; Tell(); } }
    public bool SearchWeb { get => cfg.SearchWeb; set { cfg.SearchWeb = value; Tell(); } }
    public int SearchCount { get => cfg.SearchCount <= 3 ? 3 : cfg.SearchCount >= 8 ? 8 : 5; set { cfg.SearchCount = value; Tell(); } }
    public int SearchMinChars { get => Math.Clamp(cfg.SearchMinChars, 1, 3); set { cfg.SearchMinChars = value; Tell(); } }
    public string FilePrefix { get => cfg.FilePrefix; set { cfg.FilePrefix = value; Tell(); } }
    public int HiddenCount => launcher.HiddenCount;
    public void ResetHidden() => launcher.ResetHidden();
    public bool HasUsage => launcher.HasSearchUsage;
    public void ResetUsage() => launcher.ResetSearchUsage();

    // ---- 起動と更新
    public bool AutoStart { get => Installer.IsAutoStart(); set => Installer.SetAutoStart(value); }
    public bool CheckUpdates { get => cfg.CheckUpdates; set { cfg.CheckUpdates = value; cfg.Save(); } }
    public static UpdateInfo ToUi(Updater.Info i) => new(i.Version.ToString(3), i.Notes, i);
    public async Task<UpdateInfo?> CheckUpdateAsync() => await Updater.CheckAsync() is { } i ? ToUi(i) : null;
    public Task<string?> InstallUpdateAsync(UpdateInfo info) => Updater.DownloadAndRunAsync((Updater.Info)info.Tag!);

    public void Open(Place place)
    {
        switch (place)
        {
            case Place.Look: launcher.ShowPageSettings(); break;
            case Place.DownloadPage: Start(Installer.DownloadPage); break;
            case Place.WebVersion: Start(cfg.Url); break;
            case Place.SettingsFile: cfg.Save(); Start("notepad.exe", "\"" + AppSettings.ConfigPath + "\""); break;
        }
    }

    static void Start(string file, string args = "")
    {
        try { Process.Start(new ProcessStartInfo(file, args) { UseShellExecute = true }); } catch (Exception) { }
    }
}
