using System.Text.Json;

namespace Toieba;

/// <summary>ページから「これを探して」「これを開いて」と言われたときの受け答え。3 つの OS で同じ。</summary>
sealed class Finder(Search search, AppSettings cfg, Action<object> post)
{
    // ページに渡した検索結果の番号 → 実体。ページには番号しか渡さないので、ページが勝手なものを開かせることはできない
    readonly Dictionary<string, Found> found = new();
    int foundSeq;
    CancellationTokenSource? cts;
    bool searchingPath;

    /// <summary>ページからの連絡を読む。ものを開いて、入力欄をしまうときは true。</summary>
    public bool Handle(string type, JsonElement m)
    {
        switch (type)
        {
            case "search" when m.TryGetProperty("path", out var ip) && ip.ValueKind == JsonValueKind.True:
                _ = FindInPathAsync(m.GetProperty("q").GetString() ?? "", m.GetProperty("seq").GetInt32());
                break;
            case "search":
                _ = FindAsync(m.GetProperty("q").GetString() ?? "", m.GetProperty("seq").GetInt32(),
                              m.TryGetProperty("files", out var fl) && fl.ValueKind == JsonValueKind.Number ? fl.GetInt32() : 0);
                break;
            case "hideFound":
                // この候補を次から出さない (設定画面で戻せる)
                if (m.GetProperty("id").GetString() is string hid && found.TryGetValue(hid, out var hf))
                {
                    var key = hf.Kind + ":" + hf.Target;
                    if (!cfg.SearchHidden.Contains(key, StringComparer.OrdinalIgnoreCase)) { cfg.SearchHidden.Add(key); cfg.Save(); }
                }
                break;
            case "launch":
                if (m.GetProperty("id").GetString() is string id && found.TryGetValue(id, out var f))
                {
                    bool reveal = m.TryGetProperty("reveal", out var rv) && rv.ValueKind == JsonValueKind.True;
                    var error = search.Open(f, reveal);
                    if (error == null) return true;
                    post(new { type = "launchFailed", name = f.Name, error });
                }
                break;
        }
        return false;
    }

    /// <summary>大きいフォルダを探している途中ならやめる (入力欄をしまったとき。次に出したとき、ページがまた聞いてくる)。</summary>
    public void Pause() { if (searchingPath) cts?.Cancel(); }

    async Task FindAsync(string q, int seq, int files)
    {
        var mine = Begin(false);
        files = Math.Clamp(files, 0, 2);
        if (files == 1 && !cfg.SearchFilesWhileTyping) files = 0;   // ふだんは「f 」のときだけファイルを探す
        try
        {
            // アプリや設定はすぐ返す。ファイルも探すときは、打ち終わるのを少し待ってから、もう一度ぜんぶを返す
            if (files < 2) await SendAsync(await search.FindAsync(q, 0, mine.Token), seq, mine);
            if (files == 0) return;
            await Task.Delay(150, mine.Token);
            await SendAsync(await search.FindAsync(q, files, mine.Token), seq, mine);
        }
        catch (OperationCanceledException) { }
        catch (Exception) { if (!mine.IsCancellationRequested) post(new { type = "found", seq, items = Array.Empty<object>() }); }
    }

    /// <summary>「path=」: 場所を決めて探す。</summary>
    async Task FindInPathAsync(string q, int seq)
    {
        var mine = Begin(true);
        try { await search.FindInPathAsync(q, r => SendAsync(r.Items, seq, mine, r.State, r.Hit), mine.Token); }
        catch (OperationCanceledException) { }
        catch (Exception) { if (!mine.IsCancellationRequested) post(new { type = "found", seq, items = Array.Empty<object>(), state = "done" }); }
    }

    CancellationTokenSource Begin(bool path)
    {
        cts?.Cancel();
        searchingPath = path;
        return cts = new CancellationTokenSource();
    }

    // state と hit は「path=」のときだけ (古いページは見ない)
    async Task SendAsync(List<Found> list, int seq, CancellationTokenSource mine, string? state = null, string? hit = null)
    {
        var icons = await search.IconsAsync(list);
        if (mine.IsCancellationRequested) return;
        if (found.Count > 400) found.Clear();
        var items = list.Select((f, i) =>
        {
            var id = (++foundSeq).ToString();
            found[id] = f;
            return new { id, kind = f.Kind, name = f.Name, sub = f.Sub, icon = icons[i], reveal = f.Reveal != null, fill = f.Fill };
        }).ToArray();
        post(new { type = "found", seq, items, state, hit });
    }
}
