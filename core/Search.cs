using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Toieba;

/// <summary>検索で見つかったひとつ。Target は開くときに使う (ページには渡さない)。Fill は「path=」のとき、→ で入力欄に入れる続きの場所。</summary>
sealed record Found(string Kind, string Name, string Sub, string Target, string? Reveal, string? IconSource, string? IconKey, int Score, string? Fill = null);

/// <summary>
/// アプリ版だけの機能: アプリ・パソコンの設定・フォルダ・ファイルを探して開く。
/// 探し方と並べ方はどのパソコンでも同じ。アプリの一覧・設定ページ・開き方は、パソコンごとのファイルにある。
/// ページ (Web 版) は「何を探したいか」を送ってくるだけで、開くものの実体 (パスなど) はこちらだけが持つ。
/// ページが勝手なパスやコマンドを開かせることはできない。
/// </summary>
sealed partial class Search : IDisposable
{
    readonly bool ja;
    readonly AppSettings cfg;
    List<Entry> apps = [];
    DateTime appsLoadedAt = DateTime.MinValue;
    Task? loading;
    readonly Dictionary<string, int> usage;
    static string UsagePath => Path.Combine(Path.GetDirectoryName(AppSettings.ConfigPath)!, "usage.json");

    // 起動に使うもの (名前で探す)。Keys は別名・英語名など
    sealed record Entry(string Kind, string Name, string Sub, string Target, string? Reveal, string? IconSource, string[] Keys, bool Minor = false);

    public Search(bool ja, AppSettings cfg)
    {
        this.ja = ja;
        this.cfg = cfg;
        usage = LoadUsage();
    }

    // ===================== アプリの一覧 =====================
    /// <summary>アプリの一覧を読み直す。数分に 1 回で十分。</summary>
    public Task RefreshAppsAsync(bool force = false)
    {
        if (loading is { IsCompleted: false }) return loading;
        if (!force && DateTime.UtcNow - appsLoadedAt < TimeSpan.FromMinutes(3)) return Task.CompletedTask;
        appsLoadedAt = DateTime.UtcNow;
        return loading = LoadAppsAsync().ContinueWith(t => { if (t.IsCompletedSuccessfully) apps = t.Result; }, TaskScheduler.Default);
    }

    List<Entry>? builtins;
    List<Entry> Builtins => builtins ??= MakeBuiltins();

    // ===================== 探す =====================
    /// <summary>files: 0 = ファイルは探さない / 1 = 少しだけ / 2 = ファイルだけを多めに。</summary>
    public async Task<List<Found>> FindAsync(string query, int files, CancellationToken ct)
    {
        var q = query.Trim();
        var outList = new List<Found>();
        if (q.Length == 0) return outList;

        // C:\Users\… や %APPDATA% のようなパス
        // (つながらない \\サーバー や外したドライブは返事に何秒もかかるので、画面のスレッドでは調べない)
        var paths = LooksLikePath(q) ? await Task.Run(() => PathMatches(q), ct).WaitAsync(ct) : [];
        outList.AddRange(paths);
        if (paths.Count > 0 && files < 2) return outList;

        // 決めた文字数より短いうちは出さない (「f 」で始めたときは別)
        var hidden = cfg.SearchHidden.ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (files < 2 && Norm(q).Length < Math.Clamp(cfg.SearchMinChars, 1, 3)) return outList;

        if (files < 2)
        {
            var refresh = RefreshAppsAsync();
            // 起動した直後で、まだ一覧を読んでいる途中なら、読み終わるのを少し待つ (空の一覧で答えないように)
            if (apps.Count == 0 && !refresh.IsCompleted) await Task.WhenAny(refresh, Task.Delay(3000, ct));
            var nq = Norm(q);
            // 出す数は設定で決める (3 / 5 / 8)。ただし 1 文字のうちは 3 件まで
            int count = Math.Clamp(cfg.SearchCount, 3, 8);
            int take = nq.Length <= 1 ? Math.Min(3, count) : count;
            // 設定で外したものは探さない
            var pool = (cfg.SearchApps ? apps : []).Concat(Builtins.Where(e => e.Kind == "folder" ? cfg.SearchFolders : cfg.SearchSettings))
                .Where(e => !hidden.Contains(e.Kind + ":" + e.Target));
            var named = pool
                .Select(e => (e, s: Match(e, nq)))
                .Where(x => x.s > 0)
                .Select(x => (x.e, s: x.s + Boost(x.e.Kind + ":" + x.e.Target)))
                .OrderByDescending(x => x.s).ThenBy(x => x.e.Name.Length)
                .DistinctBy(x => Norm(x.e.Name))   // 同じ名前のアプリ (入れ方の違う同じアプリなど) はひとつだけ
                .Take(take)
                .Select(x => new Found(x.e.Kind, x.e.Name, x.e.Sub, x.e.Target, x.e.Reveal, x.e.IconSource, x.e.IconSource, x.s));
            outList.AddRange(named);
        }
        // 名前がぴったり合うアプリなどがあれば、打つたびのファイル検索はしない (notepad → メモ帳 だけでいい)
        if (files == 1 && (outList.Any(f => f.Score >= 900) || !cfg.SearchFilesWhileTyping)) files = 0;

        // 打つたびのファイル検索は 3 文字から (日本語などは 2 文字から)。「f 」を付けたときは 1 文字から
        var nf = Norm(q);
        if (files == 2 || (files == 1 && (nf.Length >= 3 || (nf.Length == 2 && nf.Any(c => c > 0x2E80)))))
        {
            try { outList.AddRange((await FileSearch.FindAsync(q, files == 2 ? 12 : 4, strict: files == 1, ct)).Where(f => !hidden.Contains(f.Kind + ":" + f.Target))); }
            catch (OperationCanceledException) { throw; }
            catch (Exception) { }
        }
        return outList;
    }

    /// <summary>「path=C:\フォルダ 言葉」。大きいフォルダでは、見つかった分から何度かに分けて送る。</summary>
    public Task FindInPathAsync(string text, Func<PathReply, Task> send, CancellationToken ct)
    {
        var hidden = cfg.SearchHidden.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return PathSearch.FindAsync(text, ja, r => send(r with { Items = [.. r.Items.Where(f => !hidden.Contains(f.Kind + ":" + f.Target))] }), ct);
    }

    /// <summary>名前の一致の強さ。0 なら一致していない。</summary>
    static int Match(Entry e, string nq)
    {
        int best = Score(Norm(e.Name), nq);
        // 別名 (英語名・中身の名前など) は、ぴったりなら 2 文字から、頭の一致なら 3 文字から。名前そのものより少し弱く
        if (nq.Length >= 2)
            foreach (var k in e.Keys)
            {
                var nk = Norm(k);
                if (nk == nq) best = Math.Max(best, 960);
                else if (nq.Length >= 3 && nk.StartsWith(nq, StringComparison.Ordinal)) best = Math.Max(best, 740 - Math.Min(100, nk.Length - nq.Length));
            }
        if (best == 0 && nq.Length >= 3) best = LooseScore(Norm(e.Name), nq);
        if (e.Minor) best = nq.Length < 3 || best < 590 ? 0 : best >= 950 ? best : best - 80;
        return best;
    }

    static readonly char[] Breaks = [' ', '-', '_', '.', '(', ')', '\u30FB'];

    /// <summary>
    /// ふつうの一致で見つからなかったときの、ゆるい一致。
    /// 単語ごとの頭 ("vs code" "chrome google") と、空白の有無の違い ("タスクマネージャー" → "タスク マネージャー")。
    /// </summary>
    static int LooseScore(string name, string q)
    {
        static string Tight(string s) => string.Concat(s.Split(Breaks, StringSplitOptions.RemoveEmptyEntries));
        string tn = Tight(name), tq = Tight(q);
        if (tq.Length >= 3 && tn.StartsWith(tq, StringComparison.Ordinal)) return 700 - Math.Min(100, tn.Length - tq.Length);

        var words = name.Split(Breaks, StringSplitOptions.RemoveEmptyEntries);
        var parts = q.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2) return 0;
        var initials = new string(words.Select(w => w[0]).ToArray());
        return parts.All(p => words.Any(w => w.StartsWith(p, StringComparison.Ordinal)) || (p.Length >= 2 && initials.StartsWith(p, StringComparison.Ordinal))) ? 560 : 0;
    }

    public static int Score(string name, string q)
    {
        if (q.Length == 0 || name.Length == 0) return 0;
        if (name == q) return 1000;
        if (name.StartsWith(q, StringComparison.Ordinal)) return 800 - Math.Min(100, name.Length - q.Length);
        if (q.Length == 1) return 0;   // 1 文字は名前の頭だけ (途中の「あ」には一致させない)
        int i = name.IndexOf(q, StringComparison.Ordinal);
        if (i > 0 && !char.IsLetterOrDigit(name[i - 1])) return 650;   // 単語の頭 ("visual studio code" の "studio")
        // 単語の頭文字 ("vsc" → visual studio code)
        var initials = new string(name.Split([' ', '-', '_', '.', '(', ')'], StringSplitOptions.RemoveEmptyEntries).Select(w => w[0]).ToArray());
        if (q.Length >= 2 && initials.StartsWith(q, StringComparison.Ordinal)) return 600;
        return i > 0 && q.Length >= 3 ? 450 : 0;   // 単語の途中は 3 文字から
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
    static List<Found> PathMatches(string q)
    {
        var list = new List<Found>();
        if (FullPath(q) is not { } p) return list;
        try
        {
            if (Directory.Exists(p) || File.Exists(p))
            {
                list.Add(FoundPath(Path.GetFullPath(p), 2000));
                if (!p.EndsWith(Path.DirectorySeparatorChar)) return list;
            }
            // 途中まで打ったパスは、続きの候補を出す (C:\Us → C:\Users)
            var dir = p.EndsWith(Path.DirectorySeparatorChar) ? p : Path.GetDirectoryName(p);
            var leaf = p.EndsWith(Path.DirectorySeparatorChar) ? "" : Path.GetFileName(p);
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
        var name = Path.GetFileName(path.TrimEnd(Path.DirectorySeparatorChar));
        if (name.Length == 0) name = path;
        return new Found(dir ? "folder" : "file", name, path, path, path, path, ShellIcons.KeyForFile(path, dir), score);
    }

    // ===================== よく使うものを上に =====================
    int Boost(string key) => usage.TryGetValue(key, out var n) ? Math.Min(n, 20) * 12 : 0;

    void Used(string key)
    {
        usage[key] = usage.TryGetValue(key, out var n) ? n + 1 : 1;
        if (usage.Count > 500)   // 増えすぎたら少ないものから捨てる
            foreach (var k in usage.OrderBy(x => x.Value).Take(100).Select(x => x.Key).ToList()) usage.Remove(k);
        try { File.WriteAllText(UsagePath, JsonSerializer.Serialize(usage)); } catch (Exception) { }
    }

    public bool HasUsage => usage.Count > 0;

    /// <summary>「よく開くものを上に」の記録を消す (設定画面から)。</summary>
    public void ResetUsage()
    {
        usage.Clear();
        try { File.Delete(UsagePath); } catch (Exception) { }
    }

    static Dictionary<string, int> LoadUsage()
    {
        try { if (File.Exists(UsagePath)) return JsonSerializer.Deserialize<Dictionary<string, int>>(File.ReadAllText(UsagePath)) ?? []; }
        catch (Exception) { }
        return [];
    }

}
