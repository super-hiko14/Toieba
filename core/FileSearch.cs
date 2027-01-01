namespace Toieba;

/// <summary>
/// ファイル検索。パソコンが持っている索引 (Windows Search、Mac の Spotlight) に問い合わせる。
/// 索引が使えないときは、ユーザーのフォルダを浅く見て回る。
/// </summary>
static partial class FileSearch
{
    static DateTime indexRetryAt = DateTime.MinValue;   // 索引が使えなかったら、しばらくは見て回るほうを使い、あとでまた試す
    static (DateTime At, List<(string Path, bool Dir, DateTime Modified)> List)? scanned;

    // ふだん開かない種類のファイル (プログラムの部品・キャッシュなど)
    static readonly HashSet<string> SkipExt = new(StringComparer.OrdinalIgnoreCase)
    {
        ".dll", ".sys", ".pdb", ".lib", ".obj", ".o", ".a", ".mui", ".cat", ".manifest", ".cache", ".tmp", ".dat", ".bin", ".pak",
        ".ser", ".class", ".pyc", ".pyd", ".so", ".dylib", ".winmd", ".xbf", ".pri", ".ldb", ".lock", ".etl", ".blf", ".regtrans-ms", ".log1", ".log2",
        ".eot", ".woff", ".woff2", ".map", ".mcfunction", ".mcmeta",
    };
    static readonly char Sep = Path.DirectorySeparatorChar;
    static readonly string[] SkipDirs = [.. new[] { "node_modules", ".git", "site-packages", "__pycache__", ".vs", "obj", "bin/Debug", "bin/Release", ".cache", "Cache" }.Select(d => Sep + d.Replace('/', Sep) + Sep)];

    /// <summary>
    /// 打つたびの検索に出してよい、ふだんさわる場所のものか。
    /// ドライブから 7 段まで (C:\Users\名前\Downloads\a\b\ファイル) で、キャッシュの中ではなく、拡張子のあるファイルかフォルダ。
    /// </summary>
    static bool Everyday(string path, bool dir)
    {
        var parts = path.Split(Sep, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length > 7) return false;
        if (parts.Take(parts.Length - 1).Any(p => p.Contains("cache", StringComparison.OrdinalIgnoreCase))) return false;
        return dir || Path.GetExtension(path).Length > 1;
    }

    /// <summary>strict: 打つたびの検索。名前の頭や単語の頭で一致したものだけにする。</summary>
    public static async Task<List<Found>> FindAsync(string q, int max, bool strict, CancellationToken ct)
    {
        var words = q.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                     .Select(w => w.Replace("\"", ""))
                     .Where(w => w.Length > 0).Take(5).ToArray();
        if (words.Length == 0) return [];
        var rows = await Task.Run(() => DateTime.UtcNow < indexRetryAt ? Scan(words, ct) : Query(words, ct) ?? Scan(words, ct), ct);
        var nq = Search.Norm(string.Join(' ', words));
        return rows
            .Where(r => r.Dir || !SkipExt.Contains(Path.GetExtension(r.Path)))
            .Where(r => !IsAppItself(r.Path))   // アプリとして出るので
            .Where(r => !SkipDirs.Any(d => r.Path.Contains(d, StringComparison.OrdinalIgnoreCase)))
            .Where(r => !strict || Everyday(r.Path, r.Dir))
            .Select(r =>
            {
                var name = Path.GetFileName(r.Path.TrimEnd(Sep));
                int s = Search.Score(Search.Norm(name), nq);
                if (s == 0) s = 300;   // 単語ごとには一致している
                s += r.Modified > DateTime.Now.AddDays(-7) ? 60 : r.Modified > DateTime.Now.AddDays(-60) ? 25 : 0;   // 最近さわったもの
                if (strict && Search.Score(Search.Norm(name), nq) < 700) s = 0;   // 打つたびの検索では、名前の頭が一致したものだけ
                return (r, name, s);
            })
            .Where(x => x.s > 0)
            .OrderByDescending(x => x.s).ThenByDescending(x => x.r.Modified)
            .DistinctBy(x => strict ? x.name.ToLowerInvariant() : x.r.Path)   // 同じ名前のファイルは、新しいものひとつだけ
            .Take(max)
            .Select(x => new Found(x.r.Dir ? "folder" : "file", x.name, Path.GetDirectoryName(x.r.Path) ?? x.r.Path, x.r.Path, x.r.Path, x.r.Path,
                                   ShellIcons.KeyForFile(x.r.Path, x.r.Dir), x.s - 200))
            .ToList();
    }

    /// <summary>そのフォルダの中だけを索引に聞く (「path=」用)。索引にない場所や、使えないときは空。</summary>
    public static List<PathSearch.Hit> Within(string dir, string text, CancellationToken ct)
    {
        if (DateTime.UtcNow < indexRetryAt) return [];
        var list = new List<PathSearch.Hit>();
        // 索引には打ったとおりの言葉で聞く (かな・カナをそろえた言葉では、カナの名前に当たらない)
        var words = PathSearch.Words(text);
        var raw = text.Replace("\"", "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Take(8).ToArray();
        foreach (var r in Query(raw, ct, dir.TrimEnd(Sep)) ?? [])
        {
            ct.ThrowIfCancellationRequested();
            // 索引は少し古いことがあるので、いまもあるか、隠しファイルでないかを確かめる
            try { if ((File.GetAttributes(r.Path) & FileAttributes.Hidden) != 0) continue; } catch (Exception) { continue; }
            var name = Path.GetFileName(r.Path.TrimEnd(Sep));
            int depth = r.Path.Count(c => c == Sep) - dir.TrimEnd(Sep).Count(c => c == Sep) - 1;
            if (!PathSearch.Matches(name, words)) continue;
            list.Add(new PathSearch.Hit(r.Path, r.Dir, r.Modified, PathSearch.Rank(name, words, r.Modified, depth, PathSearch.IsMinor(dir, r.Path), r.Dir), depth));
        }
        return list;
    }

    /// <summary>インデックスが使えないときの代わり。よく使うフォルダを 4 階層まで見て、数分は覚えておく。</summary>
    static List<(string Path, bool Dir, DateTime Modified)> Scan(string[] words, CancellationToken ct)
    {
        if (scanned is not { } s || DateTime.UtcNow - s.At > TimeSpan.FromMinutes(5))
        {
            var all = new List<(string, bool, DateTime)>();
            var opts = new EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = 4, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.Hidden | FileAttributes.System };
            foreach (var root in Roots().Where(Directory.Exists))
            {
                try
                {
                    foreach (var e in new DirectoryInfo(root).EnumerateFileSystemInfos("*", opts))
                    {
                        ct.ThrowIfCancellationRequested();
                        if (e.Name is "node_modules" or ".git" || SkipDirs.Any(e.FullName.Contains)) continue;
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
