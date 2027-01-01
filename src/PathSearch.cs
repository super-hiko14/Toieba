using System.Collections.Concurrent;
using System.IO.Enumeration;
using System.Runtime.InteropServices;
using System.Text;

namespace Toieba;

/// <summary>
/// 「path=C:\フォルダ 言葉」の答え。State は画面の下に出すひとことを決める:
/// home = 場所をまだ打っていない / typing = 打っている途中 / list = フォルダの中身 / busy = まだ探している / done = 終わり /
/// more = 多すぎて途中まで / missing = そのフォルダがない / offline = つながらない / denied = 開く権限がない
/// </summary>
sealed record PathReply(List<Found> Items, string State, string Hit = "");

/// <summary>
/// 場所を決めて、その中 (下の階層も全部) のファイルとフォルダを名前で探す。
/// ディスクを読むのは全部うしろのスレッド。打ち直したら (ct)、読んでいる途中でもすぐやめる。
/// </summary>
static class PathSearch
{
    const int Max = 12;
    /// <summary>とても大きいフォルダでも、ここまでで切り上げる。</summary>
    internal static TimeSpan Limit = TimeSpan.FromSeconds(60);

    // ===================== 打った文字を読む =====================
    /// <summary>
    /// Parent はいちばん後ろの \ まで、Leaf はその後ろ。言葉に \ は入らないので、区切りの空白は必ず Leaf の中にある。
    /// Words が null でなければ、引用符で場所がはっきり区切られている。
    /// </summary>
    internal sealed record Typed(string Parent, string Leaf, string? Words);

    /// <summary>場所の形になっていなければ null。全角の ￥ や ： 、/ 、%APPDATA% 、~ 、引用符も読む。</summary>
    internal static Typed? Read(string text, Func<string, string>? expand = null, string? home = null)
    {
        var s = text.Trim();
        string? words = null;
        if (s.StartsWith('"') || s.StartsWith('“') || s.StartsWith('”'))
        {
            int end = s.IndexOfAny(['"', '“', '”'], 1);
            if (end > 0) { words = s[(end + 1)..].Trim(); s = s[1..end]; }
            else s = s[1..];
        }
        s = s.Replace("\"", "").Replace('￥', '\\').Replace('¥', '\\').Replace('/', '\\').Trim();
        if (s.Length >= 2 && s[1] is ':' or '：') s = s[..1].Normalize(NormalizationForm.FormKC) + ":" + s[2..];
        if (s.StartsWith('%')) s = (expand ?? Environment.ExpandEnvironmentVariables)(s);
        if (s == "~" || s.StartsWith("~\\") || s.StartsWith("~ ")) s = (home ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)) + (s.Length > 1 && s[1] == ' ' ? "\\" : "") + s[1..];

        if (s.StartsWith(@"\\"))
        {
            // \\サーバー\共有\ まで打ち終わらないうちは、よその PC を探しにいかない
            int a = s.IndexOf('\\', 2), b = a < 0 ? -1 : s.IndexOf('\\', a + 1);
            if (a <= 2 || b <= a + 1) return new Typed("", s, words);
        }
        else
        {
            if (s.Length < 2 || s[1] != ':' || !char.IsAsciiLetter(s[0])) return null;
            if (s.Length == 2 || s[2] != '\\') s = s[..2] + "\\" + s[2..];   // C: や「C: 言葉」
        }
        int cut = s.LastIndexOf('\\') + 1;
        return new Typed(s[..cut], s[cut..], words);
    }

    /// <summary>
    /// どこまでがフォルダで、どこからが探す言葉か。空白の入ったフォルダ名があるので、本当にあるいちばん長いものをフォルダとみなす。
    /// あるフォルダにならなければ null (名前の途中まで打っているか、打ちまちがい)。
    /// </summary>
    internal static (string Dir, string Words)? Split(Typed t, Func<string, bool> exists)
    {
        if (t.Words != null) return exists(t.Parent + t.Leaf) ? (t.Parent + t.Leaf, t.Words) : null;
        var leaf = t.Leaf.TrimEnd();
        for (int i = leaf.Length; i >= 0; i--)
        {
            if (i < leaf.Length && !char.IsWhiteSpace(leaf[i])) continue;
            var head = leaf[..i];
            if (head.Length > 0 && char.IsWhiteSpace(head[^1])) continue;
            if (head.Length == 0 && leaf.Length > 0 && !char.IsWhiteSpace(leaf[0])) break;
            // 「.」「..」は Windows が「ここ」「ひとつ上」と読んでしまう
            if (head.Length > 0 && head.All(c => c == '.')) continue;
            if (head.Length == 0 || exists(t.Parent + head)) return (t.Parent + head, leaf[i..].Trim());
        }
        return null;
    }

    // ===================== 探す =====================
    public static async Task FindAsync(string text, bool ja, Func<PathReply, Task> send, CancellationToken ct)
    {
        var typed = Read(text);
        if (typed == null) { await send(new PathReply(await Back(() => Home(text, ja), ct), "home", text.Trim())); return; }
        if (typed.Parent.Length == 0) { await send(new PathReply([], "typing")); return; }

        var root = Path.GetPathRoot(typed.Parent) ?? typed.Parent;
        bool net = IsNetwork(root);
        if (net && !await Reachable(root, ct)) { await send(new PathReply([], "offline")); return; }

        var (items, state, hit, deep) = await Back(() => Look(typed, net, ct), ct);
        if (deep is not { } d) { await send(new PathReply(items, state, hit)); return; }
        await Deep(d.Dir, d.Words, items, net, send, ct);
    }

    /// <summary>うしろのスレッドで動かす。返事が来なくても (つながらない場所など)、打ち直したらすぐ離れる。</summary>
    static Task<T> Back<T>(Func<T> f, CancellationToken ct) =>
        Task.Factory.StartNew(f, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default).WaitAsync(ct);

    /// <summary>まず 1 階層だけ見る。言葉があるとき (と、続きの候補がひとつもないとき) は、下の階層まで探す場所を返す。</summary>
    static (List<Found> Items, string State, string Hit, (string Dir, string Words)? Deep) Look(Typed t, bool net, CancellationToken ct)
    {
        if (!Directory.Exists(t.Parent)) return ([], "missing", "", null);
        var split = Split(t, Directory.Exists);
        var items = new List<Found>();
        var whole = t.Words == null ? t.Leaf.TrimEnd() : t.Leaf;

        if (split is { } s)
        {
            // 「C:\My」も「C:\My Documents」もあるときのために、続きの名前のフォルダも出す
            var next = whole.Length == 0 || t.Words is { Length: > 0 } ? [] : Children(t.Parent, ct).Where(h => h.Dir && Search.Norm(h.Name).StartsWith(Search.Norm(whole), StringComparison.Ordinal) && !Same(h.Path, Path.GetFullPath(s.Dir))).OrderBy(h => h.Name).Take(4).ToList();
            if (s.Words.Length > 0) return ([.. next.Select(h => ToFound(h, net, 1500))], "busy", s.Words, (Path.GetFullPath(s.Dir), s.Words));

            // 言葉なし: そのフォルダと、中身の新しい順
            List<Hit> kids;
            try { kids = Children(s.Dir, ct, strict: true); }
            catch (UnauthorizedAccessException) { return ([ToFound(new Hit(Full(Path.GetFullPath(s.Dir)), true, default, 0, 0), net, 2000)], "denied", "", null); }
            var files = kids.Where(h => !h.Dir).OrderByDescending(h => h.Modified).ToList();
            var dirs = kids.Where(h => h.Dir).OrderByDescending(h => h.Modified).ToList();
            int room = Max - 1 - next.Count, nd = Math.Min(dirs.Count, Math.Max(room / 2, room - files.Count));
            items.Add(ToFound(new Hit(Full(Path.GetFullPath(s.Dir)), true, default, 0, 0), net, 2000));
            items.AddRange(next.Concat(files.Take(room - nd)).Concat(dirs.Take(nd)).Select(h => ToFound(h, net, 1500)));
            return (items, "list", "", null);
        }

        // フォルダ名 (かファイル名) の途中まで打っている: 続きの候補
        var words = Words(whole);
        if (words.Length == 0) return ([], "missing", "", null);
        var nq = Search.Norm(whole);
        items.AddRange(Children(t.Parent, ct)
            .Select(h => (h, s: Search.Norm(h.Name) is var n && n == nq ? 3 : n.StartsWith(nq, StringComparison.Ordinal) ? 2 : t.Words == null && Matches(h.Name, words) ? 1 : 0))
            .Where(x => x.s > 0).OrderByDescending(x => x.s).ThenByDescending(x => x.h.Dir).ThenBy(x => x.h.Name, StringComparer.CurrentCultureIgnoreCase)
            .Take(Max).Select(x => ToFound(x.h, net, 1500)));
        if (items.Count > 0) return (items, "done", whole, null);
        // 「C:\書類\請求書」のように、\ のあとに言葉を打ったとき
        return t.Words == null ? ([], "busy", whole, (Path.GetFullPath(t.Parent), whole)) : ([], "missing", "", null);
    }

    static async Task Deep(string dir, string text, List<Found> first, bool net, Func<PathReply, Task> send, CancellationToken ct)
    {
        await Task.Delay(120, ct);   // 打ち終わるのを少し待つ
        var words = Words(text);
        if (words.Length == 0) { await send(new PathReply(first, "done")); return; }
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var crawl = new Crawl(dir, words, Limit);
        var run = Task.Factory.StartNew(() => crawl.Run(stop.Token), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        Task<List<Hit>>? index = null;
        var began = Environment.TickCount64;
        string? shown = null;
        try
        {
            // 見つかった分から順に出す。何度も並びが変わると選びにくいので、だんだん間をあける
            for (int wait = 250; ; wait = Math.Min(wait * 2, 3000))
            {
                bool end = await Task.WhenAny(run, Task.Delay(wait, ct)) == run;
                ct.ThrowIfCancellationRequested();
                bool stuck = !end && Environment.TickCount64 - began > Limit.TotalMilliseconds + 3000;   // ディスクやネットワークから返事がない
                // すぐ終わらない大きいフォルダでは、Windows Search の索引にも聞く (索引にない場所もあるので、両方見る)
                if (!end && !net) index ??= Task.Run(() => FileSearch.Within(dir, text, ct), ct);
                var hits = crawl.Top(Max * 2);
                if (index is { IsCompletedSuccessfully: true }) hits = [.. hits.Concat(index.Result).OrderByDescending(h => h.Score).ThenByDescending(h => h.Modified)];
                var items = first.Concat(hits.Select(h => ToFound(h, net, h.Score, parent: true))).DistinctBy(f => f.Target, StringComparer.OrdinalIgnoreCase).Take(Max).ToList();
                var state = stuck || (end && crawl.Cut) ? "more" : !end ? "busy" : crawl.Denied ? "denied" : "done";
                var now = state + "|" + string.Join('|', items.Select(f => f.Target));
                if (now != shown) { shown = now; await send(new PathReply(items, state, text)); }
                if (end || stuck) return;
            }
        }
        finally { stop.Cancel(); }
    }

    // ===================== 1 階層を読む =====================
    internal sealed record Hit(string Path, bool Dir, DateTime Modified, int Score, int Depth)
    {
        public string Name => System.IO.Path.GetFileName(Path.TrimEnd('\\', '/')) is { Length: > 0 } n ? n : Path;
    }

    static readonly EnumerationOptions Flat = new() { IgnoreInaccessible = true, AttributesToSkip = FileAttributes.Hidden };
    static readonly EnumerationOptions FlatStrict = new() { IgnoreInaccessible = false, AttributesToSkip = FileAttributes.Hidden };

    static List<Hit> Children(string dir, CancellationToken ct, bool strict = false)
    {
        var list = new List<Hit>();
        var until = Environment.TickCount64 + 3000;   // 何十万個も入ったフォルダでも待たせない
        try
        {
            foreach (var h in new FileSystemEnumerable<Hit>(dir, static (ref FileSystemEntry e) => new Hit(e.ToFullPath(), e.IsDirectory, e.LastWriteTimeUtc.LocalDateTime, 0, 0), strict ? FlatStrict : Flat))
            {
                ct.ThrowIfCancellationRequested();
                list.Add(h);
                if ((list.Count & 255) == 0 && Environment.TickCount64 > until) break;
            }
        }
        catch (IOException) { }
        return list;
    }

    // ===================== 名前が合うか =====================
    internal static string[] Words(string text) =>
        text.Replace("\"", "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select(Search.Norm).Where(w => w.Length > 0).Take(8).ToArray();

    /// <summary>言葉が全部入っているか (順番はどちらでも)。* と ? は「何でも」として使える (*.pdf)。</summary>
    internal static bool Matches(string name, string[] words)
    {
        var n = Search.Norm(name);
        foreach (var w in words)
            if (w.AsSpan().ContainsAny('*', '?') ? !FileSystemName.MatchesSimpleExpression(w, n, false) : !n.Contains(w, StringComparison.Ordinal)) return false;
        return true;
    }

    internal static int Rank(string name, string[] words, DateTime modified, int depth, bool minor, bool dir)
    {
        int s = Search.Score(Search.Norm(name), string.Join(' ', words).Replace("*", "").Replace("?", "").Trim());
        if (s == 0) s = 300;
        s += modified > DateTime.Now.AddDays(-7) ? 60 : modified > DateTime.Now.AddDays(-60) ? 25 : 0;   // 最近さわったもの
        return s - Math.Min(depth, 10) * 3 - (minor ? 400 : 0) - (dir ? 5 : 0);
    }

    // プログラムの部品が大量に入っているフォルダ。最後に見て、下のほうに出す (C:\Windows も、C:\ から探したときは後回し)
    static readonly HashSet<string> MinorDirs = new(StringComparer.OrdinalIgnoreCase) { "node_modules", ".git", "site-packages", "__pycache__", ".vs", "obj", ".cache", "Cache" };
    static readonly string Windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
    static bool IsMinorDir(string path, string name) => MinorDirs.Contains(name) || (Windows.Length > 0 && path.Equals(Windows, StringComparison.OrdinalIgnoreCase));
    /// <summary>root より下に、後回しにするフォルダがはさまっているか。</summary>
    internal static bool IsMinor(string root, string path)
    {
        for (var d = Path.GetDirectoryName(path); d != null && d.Length > root.TrimEnd('\\', '/').Length; d = Path.GetDirectoryName(d))
            if (IsMinorDir(d, Path.GetFileName(d))) return true;
        return false;
    }

    // ===================== 下の階層まで見て回る =====================
    /// <summary>浅いところから順に見て回る。見つかった分は、途中でも <see cref="Top"/> で取れる。</summary>
    internal sealed class Crawl(string root, string[] words, TimeSpan limit)
    {
        readonly List<Hit> best = [];
        readonly Lock gate = new();
        public bool Cut { get; private set; }
        public bool Denied { get; private set; }
        int seen;
        public int Seen => seen;

        public List<Hit> Top(int n) { lock (gate) return [.. Sorted().Take(n)]; }
        IEnumerable<Hit> Sorted() => best.OrderByDescending(h => h.Score).ThenByDescending(h => h.Modified);

        // 待ちの列 (main を全部見てから later)。busy は、いまフォルダを読んでいる人数 (busyMain はそのうち main の分)
        readonly Queue<(string Dir, int Depth, bool Minor)> main = new(), later = new();
        readonly object line = new();
        int busy, busyMain;
        volatile bool over;

        /// <summary>ディスクの返事を待つ時間がほとんどなので、4 人で手分けして見て回る。</summary>
        public void Run(CancellationToken ct)
        {
            main.Enqueue((root, 0, false));
            var until = Environment.TickCount64 + (long)limit.TotalMilliseconds;
            using var wake = ct.Register(() => { over = true; lock (line) Monitor.PulseAll(line); });
            var helpers = Enumerable.Range(0, 3).Select(_ => new Thread(() => Work(until)) { IsBackground = true, Name = "Toieba path" }).ToList();
            helpers.ForEach(t => t.Start());
            Work(until);
            helpers.ForEach(t => t.Join());
        }

        void Work(long until)
        {
            while (true)
            {
                (string Dir, int Depth, bool Minor) at;
                lock (line)
                {
                    // だれかが main の分を読んでいる間は、main が増えるかもしれないので later には進まない
                    while (!over && main.Count == 0 && (busyMain > 0 || (later.Count == 0 && busy > 0))) Monitor.Wait(line);
                    if (over || !(main.TryDequeue(out at) || later.TryDequeue(out at))) { Monitor.PulseAll(line); return; }
                    busy++; if (!at.Minor) busyMain++;
                }
                var next = new List<(string Dir, int Depth, bool Minor)>();
                try { Read(at, next, until); }
                catch (UnauthorizedAccessException) { Denied |= at.Depth == 0; }
                catch (Exception) { }   // 見ている間に消えたフォルダなど
                lock (line)
                {
                    foreach (var n in next) (n.Minor ? later : main).Enqueue(n);
                    busy--; if (!at.Minor) busyMain--;
                    if (!over && Environment.TickCount64 > until && main.Count + later.Count > 0) Cut = over = true;
                    Monitor.PulseAll(line);
                }
            }
        }

        void Read((string Dir, int Depth, bool Minor) at, List<(string Dir, int Depth, bool Minor)> next, long until)
        {
            var all = new FileSystemEnumerable<(string Path, bool Dir, bool Link, DateTime Modified)>(at.Dir,
                static (ref FileSystemEntry e) => (e.ToFullPath(), e.IsDirectory, (e.Attributes & FileAttributes.ReparsePoint) != 0, e.LastWriteTimeUtc.LocalDateTime),
                at.Depth == 0 ? FlatStrict : Flat);
            foreach (var e in all)
            {
                if (over) return;
                if ((Interlocked.Increment(ref seen) & 127) == 0 && Environment.TickCount64 > until) { Cut = over = true; return; }
                var name = Path.GetFileName(e.Path);
                if (Matches(name, words)) Add(new Hit(e.Path, e.Dir, e.Modified, Rank(name, words, e.Modified, at.Depth, at.Minor, e.Dir), at.Depth));
                // ほかの場所へのリンクはたどらない (同じ所をぐるぐる回らないように)。OneDrive のフォルダも印は同じなので、リンク先があるかで見分ける
                if (!e.Dir || (e.Link && IsLink(e.Path))) continue;
                next.Add((e.Path, at.Depth + 1, at.Minor || IsMinorDir(e.Path, name)));
            }
        }

        static bool IsLink(string path) { try { return new DirectoryInfo(path).LinkTarget != null; } catch (Exception) { return true; } }

        void Add(Hit h)
        {
            lock (gate)
            {
                best.Add(h);
                if (best.Count < 1000) return;
                var keep = Sorted().Take(100).ToList();
                best.Clear(); best.AddRange(keep);
            }
        }
    }

    // ===================== つながるか =====================
    static readonly ConcurrentDictionary<string, (Task<bool> Task, long At)> probes = new(StringComparer.OrdinalIgnoreCase);

    static bool IsNetwork(string root)
    {
        if (root.StartsWith(@"\\")) return true;
        try { return new DriveInfo(root).DriveType == DriveType.Network; } catch (Exception) { return false; }
    }

    /// <summary>ネットワークの場所は、つながらないと返事に何十秒もかかる。聞くのは場所ごとにひとつだけにして、4 秒で見切る。</summary>
    static async Task<bool> Reachable(string root, CancellationToken ct)
    {
        var now = Environment.TickCount64;
        var p = probes.AddOrUpdate(root, _ => (Probe(root), now), (_, old) => !old.Task.IsCompleted || now - old.At < 5000 ? old : (Probe(root), now));
        try { return await p.Task.WaitAsync(TimeSpan.FromSeconds(4), ct); }
        catch (TimeoutException) { return false; }
    }
    static Task<bool> Probe(string root) => Task.Factory.StartNew(() => Directory.Exists(root), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);

    // ===================== 場所をまだ打っていないとき =====================
    /// <summary>「path=」だけのときは、始める場所を並べる。「path=ダウン」のように打つと、その中から絞る。</summary>
    static List<Found> Home(string text, bool ja)
    {
        var list = new List<(string Name, string Path, string Keys)>();
        void Place(string path, string j, string e) { if (path.Length > 0) list.Add((ja ? j : e, path, j + " " + e)); }
        Place(Downloads(), "ダウンロード", "Downloads");
        Place(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "デスクトップ", "Desktop");
        Place(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "ドキュメント", "Documents");
        Place(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "ピクチャ", "Pictures");
        Place(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "ビデオ", "Videos");
        Place(Environment.GetFolderPath(Environment.SpecialFolder.MyMusic), "ミュージック", "Music");
        Place(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "ホーム", "Home");
        foreach (var d in Environment.GetLogicalDrives()) list.Add((d, d, d));
        var nq = Search.Norm(text);
        return [.. list.Where(x => nq.Length == 0 || Search.Norm(x.Keys).Split(' ').Any(k => k.StartsWith(nq, StringComparison.Ordinal))).Take(Max)
            .Select(x => new Found("folder", x.Name, x.Path, x.Path, x.Path, IsNetwork(Path.GetPathRoot(x.Path) ?? x.Path) ? null : x.Path, x.Path, 1000, Slash(x.Path)))];
    }

    static string Downloads()
    {
        var id = new Guid("374DE290-123F-4565-9164-39C4925E467B");
        if (SHGetKnownFolderPath(ref id, 0, IntPtr.Zero, out var p) != 0) return "";
        try { return Marshal.PtrToStringUni(p) ?? ""; } finally { Marshal.FreeCoTaskMem(p); }
    }

    [DllImport("shell32.dll")]
    static extern int SHGetKnownFolderPath(ref Guid id, uint flags, IntPtr token, out IntPtr path);

    // ===================== 候補の形にする =====================
    static string Slash(string dir) => dir.EndsWith('\\') ? dir : dir + "\\";
    static bool Same(string a, string b) => string.Equals(a.TrimEnd('\\'), b.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
    static string Full(string dir) => dir.Length > 3 ? dir.TrimEnd('\\') : dir;

    /// <summary>ネットワークの場所のアイコンは取りにいかない (返事が遅いと、ほかの候補のアイコンまで待たせてしまう)。</summary>
    static Found ToFound(Hit h, bool net, int score, bool parent = false) =>
        new(h.Dir ? "folder" : "file", h.Name, parent ? Path.GetDirectoryName(h.Path) ?? h.Path : h.Path, h.Path, h.Path,
            net ? null : h.Path, net ? null : ShellIcons.KeyForFile(h.Path, h.Dir), score, h.Dir ? Slash(h.Path) : null);
}
