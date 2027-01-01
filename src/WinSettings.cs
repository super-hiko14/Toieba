using System.Diagnostics;
using Avalonia;
using Avalonia.Themes.Simple;
using Avalonia.Win32.Input;
using Toieba.Ui;

namespace Toieba;

/// <summary>
/// 設定画面 (ui フォルダの SettingsWindow) と、この本体のあいだをつなぐ。
/// 画面は 3 つの OS で同じものを使い、Windows でしかできないこと (キーの登録・レジストリなど) はここが受け持つ。
/// </summary>
sealed class WinSettings(LauncherForm launcher, AppSettings cfg) : ISettingsHost
{
    sealed class App : Avalonia.Application { public override void Initialize() => Styles.Add(new SimpleTheme()); }
    static bool started;

    /// <summary>画面の部品は、はじめて設定を開いたときに用意する (ふだんの起動とメモリに響かないように)。</summary>
    public static void Start()
    {
        if (started) return;
        started = true;
        AppBuilder.Configure<App>().With(new Win32PlatformOptions { RenderingMode = [Win32RenderingMode.Software] }).UseWin32().UseSkia().UseHarfBuzz().SetupWithoutStarting();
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
