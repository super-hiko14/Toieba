using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Toieba.Ui;

public sealed record Way(string Typed, string[] Keys, string Does, bool First);

/// <summary>画面に出す言葉。</summary>
public sealed class Words(ISettingsHost h)
{
    string L(string ja, string en) => h.Japanese ? ja : en;
    public string Title => L(h.AppName + "の設定", h.AppName + " settings");
    public string General => L("一般", "General");
    public string Search => L("検索の候補", "Search results");
    public string Typing => L("打ち方", "How to type");
    public string About => L("このアプリ", "About");
    public string Hotkey => L("呼び出しキー", "Hotkey");
    public string PressKeys => L("新しいキーを押す (Esc でやめる)", "Press the new keys (Esc to cancel)");
    public string AutoStart => L("パソコンの起動時に開始", "Start when I log in");
    public string Look => L("見た目と言語", "Appearance and language");
    public string Shown => L("候補に出すもの", "Show in results");
    public string Apps => L("アプリ", "Apps");
    public string SysSettings => h.System switch { System3.Windows => L("Windows の設定", "Windows settings"), System3.Mac => L("Mac の設定", "Mac settings"), _ => L("Linux の設定", "System settings") };
    public string Folders => L("フォルダ", "Folders");
    public string Files => L("ファイル", "Files");
    public string Web => L("ウェブで検索", "Web search");
    public string Count => L("候補の数", "Number of results");
    public string MinChars => L("何文字目から出すか", "Start after this many letters");
    public string Prefix => L("ファイルだけを探す合図", "Prefix for files only");
    public string ResetUsage => L("よく開くものの記録を消す", "Forget what I open often");
    public string ResetHidden => L("出さないようにした候補を戻す", "Show hidden results again");
    public string Notify => L("新しいバージョンを知らせる", "Notify me about new versions");
    public string DownloadPage => L("ダウンロードページ", "Download page");
    public string WebVersion => L("ブラウザ版", "Web version");
    public string SettingsFile => L("設定ファイル", "Settings file");

    public string ChangeKey => L("キーを変える", "Change");
    public string Cancel => L("やめる", "Cancel");
    public string StartUpdate => L("起動と更新", "Startup and updates");
    public string More => L("そのほか", "More");
    public string Space => L("+ 空白", "+ space");
    public string Usage => L("よく開くものの記録", "What I open often");
    public string Clear => L("消す", "Forget");
    public string Hidden => L("出さないようにした候補", "Hidden results");
    public string Restore => L("戻す", "Show again");
}

/// <summary>設定画面の中身。値は本体 (<see cref="ISettingsHost"/>) が持ち、ここは見せる形にするだけ。</summary>
public sealed class SettingsModel : INotifyPropertyChanged
{
    readonly ISettingsHost h;
    public SettingsModel(ISettingsHost host) { h = host; T = new Words(host); }
    public Words T { get; }
    public event PropertyChangedEventHandler? PropertyChanged;
    void Changed([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new(name));
    /// <summary>本体の側で値が変わったとき、全部読み直す。</summary>
    public void Refresh() => Changed("");
    string L(string ja, string en) => h.Japanese ? ja : en;

    // ===================== 呼び出しキー =====================
    bool capturing;
    string problem = "";
    public bool Capturing { get => capturing; set { if (capturing == value) return; capturing = value; Changed(); Changed(nameof(KeyReads)); Changed(nameof(KeyButton)); } }
    string Shown => h.ActiveHotkey ?? h.Hotkey;
    public IReadOnlyList<string> Keys => [.. Shown.Split('+').Select(k => KeyNames.Label(k.Trim(), h.System))];
    public string KeyReads => T.Hotkey + " " + (Capturing ? T.PressKeys : string.Join(" + ", Keys));
    public string KeyButton => Capturing ? T.Cancel : T.ChangeKey;
    public bool CanResetKey => !string.Equals(h.Hotkey, h.DefaultHotkey, StringComparison.OrdinalIgnoreCase);
    public string ResetKeyText => L("既定に戻す", "Reset");
    string Names(string hotkey) => string.Join(h.System == System3.Mac ? " " : "+", hotkey.Split('+').Select(k => KeyNames.Label(k, h.System)));
    public string KeyProblem
    {
        get => problem.Length > 0 ? problem
            : h.ActiveHotkey == null ? L($"{Names(h.Hotkey)} は、ほかのアプリが使っています", $"{Names(h.Hotkey)} is used by another app")
            : !string.Equals(h.ActiveHotkey, h.Hotkey, StringComparison.OrdinalIgnoreCase) ? L($"{Names(h.Hotkey)} はほかのアプリが使っているので、代わりのキーです", $"{Names(h.Hotkey)} is used by another app, so this key is used instead")
            : "";
        set { problem = value; Changed(); }
    }
    public void NeedsModifier() => KeyProblem = h.System == System3.Mac ? L("⌘、⌥、⌃ のどれかと組み合わせてください", "Include ⌘, ⌥ or ⌃") : L("Ctrl か Alt と組み合わせてください", "Include Ctrl or Alt");
    public async Task SetKeyAsync(string hotkey)
    {
        bool ok = await h.TrySetHotkeyAsync(hotkey);
        problem = ok ? "" : L($"{Names(hotkey)} は、ほかのアプリが使っています", $"{Names(hotkey)} is used by another app");
        foreach (var n in new[] { nameof(Keys), nameof(KeyReads), nameof(CanResetKey), nameof(KeyProblem) }) Changed(n);
    }

    public bool AutoStart { get => h.AutoStart; set { h.AutoStart = value; Changed(); } }

    // ===================== 検索 =====================
    public bool Apps { get => h.SearchApps; set { h.SearchApps = value; Changed(); } }
    public bool Settings { get => h.SearchSettings; set { h.SearchSettings = value; Changed(); } }
    public bool Folders { get => h.SearchFolders; set { h.SearchFolders = value; Changed(); } }
    public bool Files { get => h.SearchFiles; set { h.SearchFiles = value; Changed(); } }
    public bool Web { get => h.SearchWeb; set { h.SearchWeb = value; Changed(); } }
    void Count(bool on, int n) { if (on && h.SearchCount != n) { h.SearchCount = n; Changed(nameof(Count3)); Changed(nameof(Count5)); Changed(nameof(Count8)); } }
    void Min(bool on, int n) { if (on && h.SearchMinChars != n) { h.SearchMinChars = n; Changed(nameof(Min1)); Changed(nameof(Min2)); Changed(nameof(Min3)); } }
    public bool Count3 { get => h.SearchCount == 3; set => Count(value, 3); }
    public bool Count5 { get => h.SearchCount == 5; set => Count(value, 5); }
    public bool Count8 { get => h.SearchCount == 8; set => Count(value, 8); }
    public bool Min1 { get => h.SearchMinChars == 1; set => Min(value, 1); }
    public bool Min2 { get => h.SearchMinChars == 2; set => Min(value, 2); }
    public bool Min3 { get => h.SearchMinChars == 3; set => Min(value, 3); }
    /// <summary>空白なしの短い言葉だけ。空にしたら f に戻す。</summary>
    public string Prefix
    {
        get => h.FilePrefix;
        set
        {
            var p = new string([.. value.Where(c => !char.IsWhiteSpace(c) && !char.IsControl(c)).Take(12)]);
            p = p.Length > 0 ? p : "f";
            if (p != h.FilePrefix) h.FilePrefix = p;
            Changed(); Changed(nameof(Ways));
        }
    }
    public bool HasUsage => h.HasUsage;
    public void ResetUsage() { h.ResetUsage(); Changed(nameof(HasUsage)); }
    public bool HasHidden => h.HiddenCount > 0;
    public string HiddenText => h.HiddenCount > 0 ? L(h.HiddenCount + " 件", h.HiddenCount.ToString()) : "";
    public void ResetHidden() { h.ResetHidden(); Changed(nameof(HasHidden)); Changed(nameof(HiddenText)); }

    // ===================== 打ち方 =====================
    public IReadOnlyList<Way> Ways
    {
        get
        {
            // Linux の書類フォルダは、言葉によって名前が違う ("ドキュメント" など)
            var docs = h.System == System3.Linux ? Path.GetFileName(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)) : "";
            var folder = h.System == System3.Windows ? @"path=C:\Users" : "path=~/" + (docs is { Length: > 0 } && docs != Environment.UserName ? docs : "Documents");
            bool mac = h.System == System3.Mac;
            (string, string)[] w =
            [
                (h.System switch { System3.Mac => L("メモ", "notes"), System3.Linux => "firefox", _ => L("メモ帳", "notepad") }, L("アプリや設定を開く", "Open an app or a setting")),
                (h.FilePrefix + L(" 請求書", " invoice"), L("ファイルだけを探す", "Search files only")),
                (folder + L(" 請求書", " invoice"), L("そのフォルダの中だけを探す", "Search inside that folder only")),
                (folder, L("フォルダの中身を見る。→ で中へ進む", "See what is in a folder. → goes in")),
                (mac ? "⌘+Enter" : "Ctrl+Enter", L("候補をフォルダで表示", "Show the result in its folder")),
                (mac ? "⌃+⌫" : "Ctrl+Delete", L("その候補を次から出さない", "Stop showing that result")),
            ];
            return [.. w.Select((x, i) => i < 4 ? new Way(x.Item1, [], x.Item2, i == 0) : new Way("", x.Item1.Split('+'), x.Item2, false))];
        }
    }

    // ===================== このアプリ =====================
    UpdateInfo? found;
    string state = "";
    bool busy;
    public string AppName => h.AppName;
    public bool HasUpdate => found != null;
    public bool Busy { get => busy; private set { busy = value; Changed(); } }
    public string VersionText => L("バージョン ", "Version ") + h.Version;
    public string StateText => state;
    public string News => found?.Notes ?? "";
    public string UpdateButton => HasUpdate ? L("更新する", "Update") : L("更新を確認", "Check for updates");
    public bool CheckUpdates { get => h.CheckUpdates; set { h.CheckUpdates = value; Changed(); } }

    void State(string s) { state = s; foreach (var n in new[] { nameof(StateText), nameof(HasUpdate), nameof(News), nameof(UpdateButton) }) Changed(n); }
    public void SetFound(UpdateInfo info) { found = info; State(L($"v{info.Version} があります", $"v{info.Version} is available")); }

    public async Task UpdateAsync()
    {
        if (Busy) return;
        Busy = true;
        try
        {
            if (found is { } info)
            {
                State(L("ダウンロードしています…", "Downloading…"));
                var error = await h.InstallUpdateAsync(info);
                if (error != null) State(L("更新できませんでした: ", "Could not update: ") + error);
                else State("");
                return;
            }
            State(L("確認しています…", "Checking…"));
            try
            {
                if (await h.CheckUpdateAsync() is { } f) SetFound(f);
                else State(L("最新です", "Up to date"));
            }
            catch (Exception) { State(L("確認できませんでした", "Could not check")); }
        }
        finally { Busy = false; }
    }
}

/// <summary>設定ファイルに書いてあるキーの名前を、キーボードに書いてある字にする。</summary>
public static class KeyNames
{
    static readonly Dictionary<string, string> Names = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Oemcomma"] = ",", ["OemPeriod"] = ".", ["OemMinus"] = "-", ["Oemplus"] = ";", ["OemQuestion"] = "/", ["OemSemicolon"] = ":", ["Oemtilde"] = "@",
        ["OemOpenBrackets"] = "[", ["OemCloseBrackets"] = "]", ["Oem6"] = "]", ["OemPipe"] = "\\", ["Oem5"] = "\\", ["OemQuotes"] = "^", ["Oem7"] = "^", ["OemBackslash"] = "\\",
        ["Comma"] = ",", ["Period"] = ".", ["Minus"] = "-", ["Equal"] = "=", ["Slash"] = "/", ["Semicolon"] = ";", ["Quote"] = "'", ["BracketLeft"] = "[", ["BracketRight"] = "]", ["Backslash"] = "\\", ["Backquote"] = "`", ["IntlYen"] = "¥", ["IntlRo"] = "_", ["Convert"] = "変換", ["NonConvert"] = "無変換", ["Lang1"] = "かな", ["Lang2"] = "英数", ["Escape"] = "Esc",
        ["Return"] = "Enter", ["Back"] = "Backspace", ["Next"] = "PageDown", ["Prior"] = "PageUp", ["Capital"] = "CapsLock",
        ["ArrowUp"] = "↑", ["ArrowDown"] = "↓", ["ArrowLeft"] = "←", ["ArrowRight"] = "→", ["Up"] = "↑", ["Down"] = "↓", ["Left"] = "←", ["Right"] = "→",
    };

    public static string Label(string key, System3 os)
    {
        switch (key.ToLowerInvariant())
        {
            case "alt": return os == System3.Mac ? "⌥" : "Alt";
            case "ctrl" or "control": return os == System3.Mac ? "⌃" : "Ctrl";
            case "shift": return os == System3.Mac ? "⇧" : "Shift";
            case "win" or "windows" or "super" or "meta" or "cmd": return os == System3.Mac ? "⌘" : os == System3.Windows ? "Win" : "Super";
        }
        if (Names.TryGetValue(key, out var n)) return n;
        if (key.Length == 2 && key[0] is 'D' && char.IsDigit(key[1])) return key[1..];
        if (key.StartsWith("Key", StringComparison.Ordinal) && key.Length == 4) return key[3..];
        if (key.StartsWith("Digit", StringComparison.Ordinal)) return key[5..];
        if (key.StartsWith("NumPad", StringComparison.OrdinalIgnoreCase)) return "Num " + key[6..];
        return key;
    }
}
