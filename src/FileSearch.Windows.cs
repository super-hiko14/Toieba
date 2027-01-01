using System.Data.OleDb;

namespace Toieba;

/// <summary>ファイル検索のうち、Windows Search の索引に聞くところ。</summary>
static partial class FileSearch
{
    const string Conn = "Provider=Search.CollatorDSO;Extended Properties='Application=Windows';";

    /// <summary>LIKE の中で特別な意味を持つ文字を [ ] で囲んで、ただの文字にする。my_file や 100% も、そのまま探せる。</summary>
    static string LikeWord(string w) => string.Concat(w.Select(c => c is '%' or '_' or '[' ? $"[{c}]" : c == '\'' ? "''" : c.ToString()));

    /// <summary>* と ? は「何でも」。それ以外は、どこかに入っていればよい。</summary>
    static string LikePattern(string w) => w.AsSpan().ContainsAny('*', '?') ? LikeWord(w).Replace('*', '%').Replace('?', '_') : $"%{LikeWord(w)}%";

    /// <summary>within: このフォルダの中だけ (null ならどこでも)。</summary>
    static List<(string Path, bool Dir, DateTime Modified)>? Query(string[] words, CancellationToken ct, string? within = null)
    {
        try
        {
            var where = string.Join(" AND ", words.Select(w => $"System.FileName LIKE '{(within == null ? $"%{LikeWord(w)}%" : LikePattern(w))}'"));
            var scope = within == null ? "file:" : "file:" + within.Replace('\\', '/').Replace("'", "''");
            // ItemPathDisplay は「C:\ユーザー\…」のような表示用の名前になるので、本当のパスは ItemUrl (file:C:/Users/…) から取る
            var sql = "SELECT TOP 150 System.ItemUrl, System.ItemType, System.DateModified FROM SystemIndex " +
                      $"WHERE SCOPE='{scope}' AND {where} {(within == null ? "AND System.ItemUrl NOT LIKE '%/AppData/%' " : "")}ORDER BY System.DateModified DESC";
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
            if (within == null) indexRetryAt = DateTime.UtcNow.AddMinutes(10);   // Windows Search が止まっている、または忙しくて間に合わなかった
            return null;
        }
    }

    static bool IsAppItself(string path) => path.Contains("\\Start Menu\\", StringComparison.OrdinalIgnoreCase);

    /// <summary>索引が使えないときに見て回る場所。</summary>
    static IEnumerable<string> Roots() => new[]
    {
        Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.MyPictures,
        Environment.SpecialFolder.MyVideos, Environment.SpecialFolder.MyMusic,
    }.Select(Environment.GetFolderPath).Append(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"));
}
