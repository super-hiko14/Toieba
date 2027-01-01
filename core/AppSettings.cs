using System.Text.Json;
using System.Text.Json.Serialization;

namespace Toieba;

/// <summary>
/// settings.json の中身 (Windows は %APPDATA%\Toieba、Mac は ~/Library/Application Support/Toieba、Linux は ~/.config/Toieba)。見た目や言語の設定は Web 側 (ページの設定) が持つので、
/// ここにあるのは「どのページを開くか」と「どのキーで呼び出すか」だけ。
/// </summary>
sealed partial class AppSettings
{
    public string Url { get; set; } = "https://super-hiko14.com/monooki/toieba/";
    public string Hotkey { get; set; } = "Alt+Space";
    /// <summary>新しいバージョンが出たらトレイで知らせる。</summary>
    public bool CheckUpdates { get; set; } = true;
    // ---- 検索の候補に出すもの (アプリ版だけの機能) ----
    /// <summary>アプリ。</summary>
    public bool SearchApps { get; set; } = true;
    /// <summary>パソコンの設定ページとロック。</summary>
    public bool SearchSettings { get; set; } = true;
    /// <summary>よく使うフォルダ (ダウンロード・ごみ箱など)。</summary>
    public bool SearchFolders { get; set; } = true;
    /// <summary>前の版の「Windows の設定・フォルダ」(ひとつのスイッチ)。読むだけで、<see cref="Migrate"/> で上の 2 つに移して消す。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public bool? SearchPlaces { get; set; }
    /// <summary>打っている途中にもファイルを探す。ふだんは出さず、「f 」で始めたときだけ探す。</summary>
    public bool SearchFilesWhileTyping { get; set; }
    /// <summary>候補のいちばん下の「ウェブで検索」。</summary>
    public bool SearchWeb { get; set; } = true;
    /// <summary>アプリや設定の候補をいくつまで出すか (3 / 5 / 8)。</summary>
    public int SearchCount { get; set; } = 5;
    /// <summary>何文字打ったら候補を出し始めるか (1〜3)。</summary>
    public int SearchMinChars { get; set; } = 1;
    /// <summary>これで始めるとファイルだけを探す (「f 」「ファイル 」はいつでも使える)。</summary>
    public string FilePrefix { get; set; } = "f";
    /// <summary>候補で Ctrl+Delete を押して「出さない」にしたもの (種類:場所)。</summary>
    public List<string> SearchHidden { get; set; } = [];
    /// <summary>「インストールせずに使う」を選んだ exe の場所 (ここから開いたときはセットアップ画面を出さない)。</summary>
    public string? PortablePath { get; set; }

    /// <summary>はじめて開いた (設定ファイルがまだなかった)。</summary>
    [JsonIgnore] public bool FirstRun { get; private set; }
    [JsonIgnore] public bool ShowOnStart { get; private set; }
    [JsonIgnore] public bool DevTools { get; private set; }
    [JsonIgnore] public bool Stay { get; private set; }
    [JsonIgnore] public bool Welcome { get; private set; }
    /// <summary>「トイエバ for Windows」(1.4 まで) から入れ替わって、はじめて開いた。</summary>
    [JsonIgnore] public bool Moved { get; private set; }
    /// <summary>--url / --hotkey で一時的に変えたか (そのときは設定ファイルに書き戻さない)。</summary>
    [JsonIgnore] public bool Overridden { get; private set; }

    /// <summary>まだフォルダがなくても、あるはずの場所を返す (Linux ではないことがある)。</summary>
    static string Folder(Environment.SpecialFolder f) => Environment.GetFolderPath(f, Environment.SpecialFolderOption.DoNotVerify);
    static string ConfigDir => Path.Combine(Folder(Environment.SpecialFolder.ApplicationData), "Toieba");
    public static string ConfigPath => Path.Combine(ConfigDir, "settings.json");
    public static string DataDir => Path.Combine(Folder(Environment.SpecialFolder.LocalApplicationData), "Toieba");

    static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase, PropertyNameCaseInsensitive = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,   // "Alt+Space" をそのまま書く
    };

    public static AppSettings Load(string[] args)
    {
        var s = new AppSettings();
        try
        {
            if (File.Exists(ConfigPath)) s = (JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(ConfigPath), Json) ?? s).Migrate();
            else { s.FirstRun = true; Directory.CreateDirectory(ConfigDir); File.WriteAllText(ConfigPath, JsonSerializer.Serialize(s, Json)); }
        }
        catch (Exception) { /* 読めなければ既定値で動かす */ }

        // 開発用の引数: --url http://localhost:8765/monooki/toieba/ --show --stay --devtools
        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--url" when i + 1 < args.Length: s.Url = args[++i]; s.Overridden = true; break;
                case "--hotkey" when i + 1 < args.Length: s.Hotkey = args[++i]; s.Overridden = true; break;
                case "--show": s.ShowOnStart = true; break;
                case "--stay": s.Stay = true; break;
                case "--devtools": s.DevTools = true; break;
                case "--welcome": s.Welcome = true; s.ShowOnStart = true; break;
                case "--moved": s.Moved = true; s.ShowOnStart = true; break;
            }
        }
        if (!Uri.TryCreate(s.Url, UriKind.Absolute, out var u) || (u.Scheme != "https" && u.Scheme != "http")) s.Url = new AppSettings().Url;
        return s;
    }

    /// <summary>いまの中身を settings.json に書く。</summary>
    public void Save()
    {
        if (Overridden) return;
        try
        {
            Directory.CreateDirectory(ConfigDir);
            File.WriteAllText(ConfigPath, JsonSerializer.Serialize(this, Json));
        }
        catch (Exception) { }
    }

    /// <summary>設定ファイルだけ読む (引数は見ない)。セットアップ画面から使う。</summary>
    public static AppSettings LoadFile()
    {
        try { if (File.Exists(ConfigPath)) return (JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(ConfigPath), Json) ?? new()).Migrate(); }
        catch (Exception) { }
        return new();
    }

    /// <summary>前の版の設定を今の形にする。「Windows の設定・フォルダ」をオフにしていたら、分けた 2 つともオフにする。</summary>
    AppSettings Migrate()
    {
        if (SearchPlaces == false) { SearchSettings = false; SearchFolders = false; }
        SearchPlaces = null;   // 次に保存するときは書かない
        return this;
    }
}
