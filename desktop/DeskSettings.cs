using Avalonia.Input;
using Toieba.Ui;

namespace Toieba;

/// <summary>設定画面 (ui フォルダ) と、Mac・Linux の本体のあいだをつなぐ。</summary>
sealed class DeskSettings(Launcher launcher) : ISettingsHost
{
    readonly AppSettings cfg = launcher.Settings;
    void Tell() => launcher.SearchSettingsChanged();

    public System3 System => Launcher.Kind;
    public bool Japanese => Product.Japanese;
    public string AppName => Product.Name;
    public string Version => Product.VersionLabel;
    public bool? Dark => launcher.PageDark;
    public string Accent => launcher.PageAccent;
    public double Round => launcher.PageRound;

    public string Hotkey => cfg.Hotkey;
    public string? ActiveHotkey => launcher.ActiveHotkey;
    public string DefaultHotkey => "Alt+Space";
    public Task<bool> TrySetHotkeyAsync(string hotkey) => launcher.TrySetHotkeyAsync(hotkey);
    public void SuspendHotkey() => launcher.SuspendHotkey();
    public void ResumeHotkey() => launcher.ResumeHotkey();
    public string? Describe(KeyCombo k) => KeyCodes.Write(k);

    public bool SearchApps { get => cfg.SearchApps; set { cfg.SearchApps = value; Tell(); } }
    public bool SearchSettings { get => cfg.SearchSettings; set { cfg.SearchSettings = value; Tell(); } }
    public bool SearchFolders { get => cfg.SearchFolders; set { cfg.SearchFolders = value; Tell(); } }
    public bool SearchFiles { get => cfg.SearchFilesWhileTyping; set { cfg.SearchFilesWhileTyping = value; Tell(); } }
    public bool SearchWeb { get => cfg.SearchWeb; set { cfg.SearchWeb = value; Tell(); } }
    public int SearchCount { get => cfg.SearchCount <= 3 ? 3 : cfg.SearchCount >= 8 ? 8 : 5; set { cfg.SearchCount = value; Tell(); } }
    public int SearchMinChars { get => Math.Clamp(cfg.SearchMinChars, 1, 3); set { cfg.SearchMinChars = value; Tell(); } }
    public string FilePrefix { get => cfg.FilePrefix; set { cfg.FilePrefix = value; Tell(); } }
    public int HiddenCount => cfg.SearchHidden.Count;
    public void ResetHidden() { cfg.SearchHidden.Clear(); cfg.Save(); }
    public bool HasUsage => launcher.HasUsage;
    public void ResetUsage() => launcher.ResetUsage();
    public bool AutoStart { get => launcher.System.AutoStart; set => launcher.System.AutoStart = value; }
    public bool CheckUpdates { get => cfg.CheckUpdates; set { cfg.CheckUpdates = value; cfg.Save(); } }

    public static UpdateInfo ToUi(Updater.Info i) => new(i.Version.ToString(3), i.Notes, i);
    public async Task<UpdateInfo?> CheckUpdateAsync() => await Updater.CheckAsync() is { } i ? ToUi(i) : null;
    public async Task<string?> InstallUpdateAsync(UpdateInfo info)
    {
        var error = await Updater.InstallAsync((Updater.Info)info.Tag!);
        if (error == null) launcher.Exit();   // 新しい版が代わりに開く
        return error;
    }

    public void Open(Place place)
    {
        switch (place)
        {
            case Place.Look: launcher.ShowPageSettings(); break;
            case Place.DownloadPage: launcher.System.Open(Product.DownloadPage); break;
            case Place.WebVersion: launcher.System.Open(cfg.Url); break;
            case Place.SettingsFile: cfg.Save(); launcher.System.Open(AppSettings.ConfigPath); break;
        }
    }
}

/// <summary>
/// 設定ファイルに書くキーの名前と、Mac・Linux のキーの番号。キーは「どこにあるキーか」で覚えるので、配列 (日本語・英語) が違っても同じ場所のキーになる。
/// </summary>
static class KeyCodes
{
    [Flags] public enum Mods { None = 0, Ctrl = 1, Alt = 2, Shift = 4, Meta = 8 }

    public static string? Write(KeyCombo k)
    {
        if (!k.Ctrl && !k.Alt && !k.Meta || !Table.ContainsKey(k.Physical.ToString())) return null;
        var p = new List<string>();
        if (k.Ctrl) p.Add("Ctrl");
        if (k.Alt) p.Add("Alt");
        if (k.Shift) p.Add("Shift");
        if (k.Meta) p.Add(OperatingSystem.IsMacOS() ? "Cmd" : "Super");
        p.Add(k.Physical.ToString());
        return string.Join('+', p);
    }

    /// <summary>"Alt+Space" を、組み合わせのキーと番号にする。番号は Mac は仮想キー、Linux は X のキーコード。</summary>
    public static (Mods Mods, int Code)? Read(string hotkey)
    {
        var mods = Mods.None; int? code = null;
        foreach (var raw in hotkey.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            switch (raw.ToLowerInvariant())
            {
                case "ctrl" or "control": mods |= Mods.Ctrl; break;
                case "alt" or "option": mods |= Mods.Alt; break;
                case "shift": mods |= Mods.Shift; break;
                case "cmd" or "super" or "meta" or "win": mods |= Mods.Meta; break;
                default:
                    if (code != null || !Table.TryGetValue(raw, out var c)) return null;
                    code = OperatingSystem.IsMacOS() ? c.Mac : c.Linux + 8;
                    if (c.Mac < 0 && OperatingSystem.IsMacOS()) return null;
                    break;
            }
        return code is { } k && (mods & ~Mods.Shift) != 0 ? (mods, k) : null;
    }

    // 名前 (Avalonia の PhysicalKey) → Mac の kVK_… / Linux の KEY_…
    static readonly Dictionary<string, (int Mac, int Linux)> Table = Build();
    static Dictionary<string, (int, int)> Build()
    {
        var t = new Dictionary<string, (int, int)>(StringComparer.OrdinalIgnoreCase)
        {
            ["Space"] = (49, 57), ["Enter"] = (36, 28), ["Tab"] = (48, 15), ["Backspace"] = (51, 14), ["Delete"] = (117, 111), ["Escape"] = (53, 1),
            ["Home"] = (115, 102), ["End"] = (119, 107), ["PageUp"] = (116, 104), ["PageDown"] = (121, 109), ["Insert"] = (-1, 110),
            ["ArrowUp"] = (126, 103), ["ArrowDown"] = (125, 108), ["ArrowLeft"] = (123, 105), ["ArrowRight"] = (124, 106),
            ["Minus"] = (27, 12), ["Equal"] = (24, 13), ["BracketLeft"] = (33, 26), ["BracketRight"] = (30, 27), ["Backslash"] = (42, 43), ["Semicolon"] = (41, 39), ["Quote"] = (39, 40),
            ["Backquote"] = (50, 41), ["Comma"] = (43, 51), ["Period"] = (47, 52), ["Slash"] = (44, 53), ["IntlYen"] = (93, 124), ["IntlRo"] = (94, 89),
            ["Lang1"] = (104, 122), ["Lang2"] = (102, 123), ["Convert"] = (-1, 92), ["NonConvert"] = (-1, 94),
        };
        int[] mac = [0, 11, 8, 2, 14, 3, 5, 4, 34, 38, 40, 37, 46, 45, 31, 35, 12, 15, 1, 17, 32, 9, 13, 7, 16, 6];
        int[] lin = [30, 48, 46, 32, 18, 33, 34, 35, 23, 36, 37, 38, 50, 49, 24, 25, 16, 19, 31, 20, 22, 47, 17, 45, 21, 44];
        for (int i = 0; i < 26; i++) t[((char)('A' + i)).ToString()] = (mac[i], lin[i]);
        int[] digit = [29, 18, 19, 20, 21, 23, 22, 26, 28, 25];
        for (int i = 0; i < 10; i++) t["Digit" + i] = (digit[i], i == 0 ? 11 : i + 1);
        int[] pad = [82, 83, 84, 85, 86, 87, 88, 89, 91, 92], padL = [82, 79, 80, 81, 75, 76, 77, 71, 72, 73];
        for (int i = 0; i < 10; i++) t["NumPad" + i] = (pad[i], padL[i]);
        int[] fn = [122, 120, 99, 118, 96, 97, 98, 100, 101, 109, 103, 111];
        for (int i = 0; i < 12; i++) t["F" + (i + 1)] = (fn[i], i < 10 ? 59 + i : 77 + i);
        return t;
    }
}
