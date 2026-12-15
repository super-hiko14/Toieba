using System.Data.OleDb;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace Toieba;

/// <summary>検索で見つかったひとつ。Target は開くときに使う (ページには渡さない)。</summary>
sealed record Found(string Kind, string Name, string Sub, string Target, string? Reveal, string? IconSource, string? IconKey, int Score);

/// <summary>
/// アプリ版だけの機能: アプリ・Windows の設定・フォルダ・ファイルを探して開く。
/// ページ (Web 版) は「何を探したいか」を送ってくるだけで、開くものの実体 (パスなど) はこちらだけが持つ。
/// ページが勝手なパスやコマンドを開かせることはできない。
/// </summary>
sealed class Search : IDisposable
{
    readonly bool ja;
    readonly StaWorker sta = new();
    List<Entry> apps = [];
    DateTime appsLoadedAt = DateTime.MinValue;
    Task? loading;
    readonly Dictionary<string, int> usage;
    static string UsagePath => Path.Combine(Path.GetDirectoryName(AppSettings.ConfigPath)!, "usage.json");

    // 起動に使うもの (名前で探す)。Keys は別名・英語名など
    sealed record Entry(string Kind, string Name, string Sub, string Target, string? Reveal, string? IconSource, string[] Keys);

    public Search(bool ja)
    {
        this.ja = ja;
        usage = LoadUsage();
    }

    // ===================== アプリの一覧 =====================
    /// <summary>スタートメニューのアプリ一覧 (ストアのアプリも含む) を読み直す。数分に 1 回で十分。</summary>
    public Task RefreshAppsAsync(bool force = false)
    {
        if (loading is { IsCompleted: false }) return loading;
        if (!force && DateTime.UtcNow - appsLoadedAt < TimeSpan.FromMinutes(3)) return Task.CompletedTask;
        appsLoadedAt = DateTime.UtcNow;
        return loading = sta.Run(LoadApps).ContinueWith(t => { if (t.IsCompletedSuccessfully) apps = t.Result; }, TaskScheduler.Default);
    }

    /// <summary>shell:AppsFolder (スタートの「すべてのアプリ」と同じ中身)。</summary>
    static List<Entry> LoadApps()
    {
        var list = new List<Entry>();
        var type = Type.GetTypeFromProgID("Shell.Application");
        if (type == null) return list;
        dynamic shell = Activator.CreateInstance(type)!;
        try
        {
            dynamic? folder = shell.NameSpace("shell:AppsFolder");
            if (folder == null) return list;
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (dynamic item in folder.Items())
            {
                string name = item.Name ?? "", id = item.Path ?? "";
                if (name.Length == 0 || id.Length == 0 || !seen.Add(id)) continue;
                // アンインストーラーや説明書はアプリとして出さない
                if (IsNoise(name, id)) continue;
                var target = "shell:AppsFolder\\" + id;
                list.Add(new Entry("app", name, "", target, null, target, AppKeys(id)));
            }
        }
        finally { Marshal.FinalReleaseComObject(shell); }
        return list;
    }

    static bool IsNoise(string name, string id)
    {
        var n = name.ToLowerInvariant();
        if (n.Contains("uninstall") || n.Contains("アンインストール")) return true;
        var ext = Path.GetExtension(id).ToLowerInvariant();
        return ext is ".chm" or ".txt" or ".pdf" or ".html" or ".htm" or ".rtf" or ".url";
    }

    /// <summary>
    /// 日本語の Windows でも "notepad" や "calc" で見つかるように、中身の名前も検索の鍵にする。
    /// 例: {GUID}\notepad.exe → notepad / Microsoft.WindowsCalculator_8wekyb3d8bbwe!App → windowscalculator
    /// </summary>
    static string[] AppKeys(string id)
    {
        var keys = new List<string>();
        var file = Path.GetFileNameWithoutExtension(id.Split('\\', '/').Last());
        if (id.Contains('!'))
        {
            var pkg = id[..id.IndexOf('!')];
            if (pkg.Contains('_')) pkg = pkg[..pkg.IndexOf('_')];
            keys.Add(pkg.Contains('.') ? pkg[(pkg.LastIndexOf('.') + 1)..] : pkg);
        }
        else if (file.Length > 1 && !file.StartsWith('{')) keys.Add(file);
        if (Known.TryGetValue(keys.FirstOrDefault()?.ToLowerInvariant() ?? "", out var more)) keys.AddRange(more);
        return [.. keys];
    }

    // 中身の名前とよく呼ばれる名前が違うもの
    static readonly Dictionary<string, string[]> Known = new()
    {
        ["windowscalculator"] = ["calc", "calculator", "電卓", "でんたく"],
        ["notepad"] = ["メモ帳", "めもちょう"],
        ["mspaint"] = ["paint", "ペイント"],
        ["paint"] = ["mspaint", "ペイント"],
        ["cmd"] = ["command prompt", "コマンドプロンプト"],
        ["powershell"] = ["pwsh"],
        ["windowsterminal"] = ["terminal", "wt", "ターミナル"],
        ["taskmgr"] = ["task manager", "タスクマネージャー"],
        ["control"] = ["control panel", "コントロールパネル"],
        ["immersivecontrolpanel"] = ["settings", "設定", "せってい"],
        ["screensketch"] = ["snipping tool", "screenshot", "スクショ", "スクリーンショット"],
    };

    // ===================== Windows の設定・場所・操作 =====================
    List<Entry>? builtins;
    List<Entry> Builtins => builtins ??= MakeBuiltins();

    List<Entry> MakeBuiltins()
    {
        string T(string j, string e) => ja ? j : e;
        const string settingsIcon = "shell:AppsFolder\\windows.immersivecontrolpanel_cw5n1h2txyewy!microsoft.windows.immersivecontrolpanel";
        var list = new List<Entry>();
        void Setting(string uri, string jaName, string enName, params string[] keys) =>
            list.Add(new Entry("setting", T(jaName, enName), T("Windows の設定", "Windows Settings"), "ms-settings:" + uri, null, settingsIcon, [jaName, enName, .. keys]));
        void Place(string target, string jaName, string enName, params string[] keys) =>
            list.Add(new Entry("folder", T(jaName, enName), Directory.Exists(target) ? target : T("フォルダ", "Folder"), target, null, target, [jaName, enName, .. keys]));

        Setting("network-wifi", "Wi-Fi", "Wi-Fi", "wifi", "無線", "ネットワーク", "network");
        Setting("bluetooth", "Bluetooth とデバイス", "Bluetooth & devices", "bluetooth", "ブルートゥース", "デバイス");
        Setting("display", "ディスプレイ", "Display", "画面", "解像度", "明るさ", "monitor", "resolution", "brightness");
        Setting("sound", "サウンド", "Sound", "音", "音量", "スピーカー", "マイク", "volume", "audio");
        Setting("personalization-background", "背景", "Background", "壁紙", "wallpaper");
        Setting("colors", "色 (ダークモード)", "Colors (dark mode)", "ダークモード", "dark mode", "テーマ");
        Setting("notifications", "通知", "Notifications");
        Setting("powersleep", "電源とスリープ", "Power & sleep", "電源", "スリープ", "バッテリー", "power", "battery");
        Setting("storagesense", "ストレージ", "Storage", "容量", "ディスク", "disk");
        Setting("appsfeatures", "インストールされているアプリ", "Installed apps", "アンインストール", "uninstall", "アプリと機能", "apps");
        Setting("defaultapps", "既定のアプリ", "Default apps", "default");
        Setting("startupapps", "スタートアップ", "Startup apps", "startup", "自動起動");
        Setting("mousetouchpad", "マウス", "Mouse", "mouse", "タッチパッド", "touchpad");
        Setting("typing", "入力 (キーボード)", "Typing", "キーボード", "keyboard");
        Setting("dateandtime", "日付と時刻", "Date & time", "時計", "時刻", "clock", "time");
        Setting("regionlanguage", "言語と地域", "Language & region", "言語", "language", "日本語", "region");
        Setting("windowsupdate", "Windows Update", "Windows Update", "update", "アップデート", "更新");
        Setting("privacy", "プライバシー", "Privacy");
        Setting("about", "バージョン情報 (PC の仕様)", "About this PC", "pc名", "スペック", "spec", "about");
        Setting("printers", "プリンター", "Printers", "printer", "印刷");
        Setting("network-vpn", "VPN", "VPN", "vpn");
        Setting("nightlight", "夜間モード", "Night light", "ナイトライト", "ブルーライト", "night light");

        Place("shell:Downloads", "ダウンロード", "Downloads", "downloads", "だうんろーど");
        Place(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "ドキュメント", "Documents", "documents", "書類");
        Place(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "デスクトップ", "Desktop", "desktop");
        Place(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "ピクチャ", "Pictures", "pictures", "画像", "写真");
        Place(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "ビデオ", "Videos", "videos", "動画");
        Place(Environment.GetFolderPath(Environment.SpecialFolder.MyMusic), "ミュージック", "Music", "music", "音楽");
        Place(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "ホーム (ユーザー フォルダ)", "Home folder", "home", "ホーム", "ユーザー");
        Place("shell:MyComputerFolder", "PC (ドライブ)", "This PC", "pc", "my computer", "マイコンピュータ", "ドライブ", "drive");
        Place("shell:RecycleBinFolder", "ごみ箱", "Recycle Bin", "recycle bin", "trash", "ゴミ箱", "gomibako");

        list.Add(new Entry("system", T("PC をロック", "Lock this PC"), T("Windows + L と同じ", "Same as Windows + L"), "toieba:lock", null, null,
                           ["lock", "ロック", "ろっく", "画面ロック"]));
        return list;
    }

    // ===================== 探す =====================
    /// <summary>files: 0 = ファイルは探さない / 1 = 少しだけ / 2 = ファイルだけを多めに。</summary>
    public async Task<List<Found>> FindAsync(string query, int files, CancellationToken ct)
    {
        var q = query.Trim();
        var outList = new List<Found>();
        if (q.Length == 0) return outList;

        // C:\Users\… や %APPDATA% のようなパス
        var paths = PathMatches(q);
        outList.AddRange(paths);
        if (paths.Count > 0 && files < 2) return outList;

        if (files < 2)
        {
            _ = RefreshAppsAsync();
            var nq = Norm(q);
            var named = apps.Concat(Builtins)
                .Select(e => (e, s: Match(e, nq)))
                .Where(x => x.s > 0)
                .Select(x => (x.e, s: x.s + Boost(x.e.Kind + ":" + x.e.Target)))
                .OrderByDescending(x => x.s).ThenBy(x => x.e.Name.Length)
                .Take(6)
                .Select(x => new Found(x.e.Kind, x.e.Name, x.e.Sub, x.e.Target, x.e.Reveal, x.e.IconSource, x.e.IconSource, x.s));
            outList.AddRange(named);
        }

        if (files > 0 && Norm(q).Length >= 2)
        {
            try { outList.AddRange(await FileSearch.FindAsync(q, files == 2 ? 12 : 4, ct)); }
            catch (OperationCanceledException) { throw; }
            catch (Exception) { }
        }
        return outList;
    }

    /// <summary>名前の一致の強さ。0 なら一致していない。</summary>
    static int Match(Entry e, string nq)
    {
        int best = Score(Norm(e.Name), nq);
        foreach (var k in e.Keys) best = Math.Max(best, Score(Norm(k), nq) - 40);   // 別名は名前そのものより少し弱く
        return best;
    }

    public static int Score(string name, string q)
    {
        if (q.Length == 0 || name.Length == 0) return 0;
        if (name == q) return 1000;
        if (name.StartsWith(q, StringComparison.Ordinal)) return 800 - Math.Min(100, name.Length - q.Length);
        int i = name.IndexOf(q, StringComparison.Ordinal);
        if (i > 0 && !char.IsLetterOrDigit(name[i - 1])) return 650;   // 単語の頭 ("visual studio code" の "studio")
        // 単語の頭文字 ("vsc" → visual studio code)
        var initials = new string(name.Split([' ', '-', '_', '.', '(', ')'], StringSplitOptions.RemoveEmptyEntries).Select(w => w[0]).ToArray());
        if (q.Length >= 2 && initials.StartsWith(q, StringComparison.Ordinal)) return 600;
        return i > 0 && q.Length >= 2 ? 450 : 0;
    }

    /// <summary>全角半角・大文字小文字・カタカナひらがなの違いを無視するための正規化。</summary>
    public static string Norm(string s)
    {
        s = s.Normalize(NormalizationForm.FormKC).ToLowerInvariant().Trim();
        var sb = new StringBuilder(s.Length);
        foreach (var c in s)
            sb.Append(c is >= 'ァ' and <= 'ヶ' ? (char)(c - 0x60) : c);
        return sb.ToString();
    }

    // ===================== パス =====================
    List<Found> PathMatches(string q)
    {
        var list = new List<Found>();
        var raw = q.Trim().Trim('"');
        if (!(raw.Length >= 2 && (raw[1] == ':' || raw.StartsWith(@"\\") || raw.StartsWith('%') || raw.StartsWith('~')))) return list;
        string p;
        try
        {
            p = Environment.ExpandEnvironmentVariables(raw);
            if (p.StartsWith('~')) p = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + p[1..];
            p = p.Replace('/', '\\');
            if (p.Length == 2 && p[1] == ':') p += "\\";
            if (!Path.IsPathFullyQualified(p)) return list;
        }
        catch (Exception) { return list; }

        try
        {
            if (Directory.Exists(p) || File.Exists(p))
            {
                list.Add(FoundPath(Path.GetFullPath(p), 2000));
                if (!p.EndsWith('\\')) return list;
            }
            // 途中まで打ったパスは、続きの候補を出す (C:\Us → C:\Users)
            var dir = p.EndsWith('\\') ? p : Path.GetDirectoryName(p);
            var leaf = p.EndsWith('\\') ? "" : Path.GetFileName(p);
            if (dir == null || !Directory.Exists(dir)) return list;
            var opts = new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = FileAttributes.Hidden | FileAttributes.System };
            foreach (var e in new DirectoryInfo(dir).EnumerateFileSystemInfos(leaf + "*", opts).OrderBy(e => e is FileInfo).ThenBy(e => e.Name).Take(8))
                list.Add(FoundPath(e.FullName, 1500));
        }
        catch (Exception) { }
        return list;
    }

    static Found FoundPath(string path, int score)
    {
        bool dir = Directory.Exists(path);
        var name = Path.GetFileName(path.TrimEnd('\\'));
        if (name.Length == 0) name = path;
        return new Found(dir ? "folder" : "file", name, path, path, path, path, ShellIcons.KeyForFile(path, dir), score);
    }

    // ===================== 開く =====================
    /// <summary>開く。reveal ならエクスプローラーでその場所を見せる。失敗したら理由を返す。</summary>
    public string? Open(Found f, bool reveal)
    {
        try
        {
            if (reveal && f.Reveal != null && (File.Exists(f.Reveal) || Directory.Exists(f.Reveal)))
                Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{f.Reveal}\"") { UseShellExecute = true });
            else if (f.Target == "toieba:lock")
                LockWorkStation();
            else
            {
                var dir = f.Kind == "file" ? Path.GetDirectoryName(f.Target) : null;
                Process.Start(new ProcessStartInfo(f.Target) { UseShellExecute = true, WorkingDirectory = dir ?? "" });
            }
            Used(f.Kind + ":" + f.Target);
            return null;
        }
        catch (Exception e) { return e.Message; }
    }

    /// <summary>アイコン (STA のスレッドで作る)。</summary>
    public Task<string?[]> IconsAsync(IReadOnlyList<Found> list) =>
        sta.Run(() => list.Select(f => f.IconSource == null ? null : ShellIcons.Get(f.IconSource, f.IconKey)).ToArray());

    [DllImport("user32.dll")]
    static extern bool LockWorkStation();

    // ===================== よく使うものを上に =====================
    int Boost(string key) => usage.TryGetValue(key, out var n) ? Math.Min(n, 20) * 12 : 0;

    void Used(string key)
    {
        usage[key] = usage.TryGetValue(key, out var n) ? n + 1 : 1;
        if (usage.Count > 500)   // 増えすぎたら少ないものから捨てる
            foreach (var k in usage.OrderBy(x => x.Value).Take(100).Select(x => x.Key).ToList()) usage.Remove(k);
        try { File.WriteAllText(UsagePath, JsonSerializer.Serialize(usage)); } catch (Exception) { }
    }

    static Dictionary<string, int> LoadUsage()
    {
        try { if (File.Exists(UsagePath)) return JsonSerializer.Deserialize<Dictionary<string, int>>(File.ReadAllText(UsagePath)) ?? []; }
        catch (Exception) { }
        return [];
    }

    public void Dispose() => sta.Dispose();
}

/// <summary>
/// ファイル検索。Windows Search のインデックス (エクスプローラーの検索と同じもの) に問い合わせる。
/// インデックスが使えない PC では、ユーザーのフォルダを浅く見て回る。
/// </summary>
static class FileSearch
{
    const string Conn = "Provider=Search.CollatorDSO;Extended Properties='Application=Windows';";
    static bool indexBroken;
    static (DateTime At, List<(string Path, bool Dir, DateTime Modified)> List)? scanned;

    public static async Task<List<Found>> FindAsync(string q, int max, CancellationToken ct)
    {
        var words = q.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                     .Select(w => new string(w.Where(c => c is not ('%' or '_' or '[' or ']' or '\'' or '"')).ToArray()))
                     .Where(w => w.Length > 0).Take(5).ToArray();
        if (words.Length == 0) return [];
        var rows = await Task.Run(() => indexBroken ? Scan(words, ct) : Query(words, ct) ?? Scan(words, ct), ct);
        var nq = Search.Norm(string.Join(' ', words));
        return rows
            .Select(r =>
            {
                var name = Path.GetFileName(r.Path.TrimEnd('\\'));
                int s = Search.Score(Search.Norm(name), nq);
                if (s == 0) s = 300;   // 単語ごとには一致している
                s += r.Modified > DateTime.Now.AddDays(-7) ? 60 : r.Modified > DateTime.Now.AddDays(-60) ? 25 : 0;   // 最近さわったもの
                return (r, name, s);
            })
            .OrderByDescending(x => x.s).ThenByDescending(x => x.r.Modified)
            .Take(max)
            .Select(x => new Found(x.r.Dir ? "folder" : "file", x.name, Path.GetDirectoryName(x.r.Path) ?? x.r.Path, x.r.Path, x.r.Path, x.r.Path,
                                   ShellIcons.KeyForFile(x.r.Path, x.r.Dir), x.s - 200))
            .ToList();
    }

    static List<(string Path, bool Dir, DateTime Modified)>? Query(string[] words, CancellationToken ct)
    {
        try
        {
            var where = string.Join(" AND ", words.Select(w => $"System.FileName LIKE '%{w}%'"));
            // ItemPathDisplay は「C:\ユーザー\…」のような表示用の名前になるので、本当のパスは ItemUrl (file:C:/Users/…) から取る
            var sql = "SELECT TOP 60 System.ItemUrl, System.ItemType, System.DateModified FROM SystemIndex " +
                      $"WHERE SCOPE='file:' AND {where} AND System.ItemUrl NOT LIKE '%/AppData/%' ORDER BY System.DateModified DESC";
            using var conn = new OleDbConnection(Conn);
            conn.Open();
            using var cmd = new OleDbCommand(sql, conn) { CommandTimeout = 4 };
            using var r = cmd.ExecuteReader();
            var list = new List<(string, bool, DateTime)>();
            while (r != null && r.Read())
            {
                ct.ThrowIfCancellationRequested();
                if (r.GetValue(0) is not string url || !url.StartsWith("file:", StringComparison.OrdinalIgnoreCase)) continue;
                var path = url[5..].Replace('/', '\\');
                bool dir = r.GetValue(1) is string t && t.Equals("Directory", StringComparison.OrdinalIgnoreCase);
                var mod = r.GetValue(2) is DateTime d ? d.ToLocalTime() : DateTime.MinValue;
                list.Add((path, dir, mod));
            }
            return list;
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception)
        {
            indexBroken = true;   // Windows Search が止まっている PC。以後は見て回るほうだけ使う
            return null;
        }
    }

    /// <summary>インデックスが使えないときの代わり。よく使うフォルダを 4 階層まで見て、数分は覚えておく。</summary>
    static List<(string Path, bool Dir, DateTime Modified)> Scan(string[] words, CancellationToken ct)
    {
        if (scanned is not { } s || DateTime.UtcNow - s.At > TimeSpan.FromMinutes(5))
        {
            var all = new List<(string, bool, DateTime)>();
            var opts = new EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = 4, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.Hidden | FileAttributes.System };
            var roots = new[]
            {
                Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.MyPictures,
                Environment.SpecialFolder.MyVideos, Environment.SpecialFolder.MyMusic,
            }.Select(Environment.GetFolderPath).Append(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"));
            foreach (var root in roots.Where(Directory.Exists))
            {
                try
                {
                    foreach (var e in new DirectoryInfo(root).EnumerateFileSystemInfos("*", opts))
                    {
                        ct.ThrowIfCancellationRequested();
                        if (e.Name is "node_modules" or ".git" || e.FullName.Contains("\\node_modules\\") || e.FullName.Contains("\\.git\\")) continue;
                        all.Add((e.FullName, e is DirectoryInfo, e.LastWriteTime));
                        if (all.Count > 40000) break;
                    }
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception) { }
            }
            scanned = s = (DateTime.UtcNow, all);
        }
        var nw = words.Select(Search.Norm).ToArray();
        return s.List.Where(x => { var n = Search.Norm(Path.GetFileName(x.Path)); return nw.All(n.Contains); })
                     .OrderByDescending(x => x.Modified).Take(60).ToList();
    }
}
