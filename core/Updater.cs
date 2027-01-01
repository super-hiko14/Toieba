using System.Security.Cryptography;
using System.Text.Json;

namespace Toieba;

/// <summary>
/// 新しいバージョンの確認。中身 (Web 版) は毎回最新を読むので、ここで気にするのはアプリ本体の更新だけ。
/// ダウンロードページに置いた version.json を見て、新しければ知らせる。
/// </summary>
static partial class Updater
{
    /// <summary>試すときだけ、環境変数で別の場所にできる。</summary>
    static string VersionUrl => Environment.GetEnvironmentVariable("TOIEBA_VERSION_URL") ?? Product.DownloadPage + "version.json";

    public sealed record Info(Version Version, Uri Download, string Notes, string Sha256);

    static HttpClient NewClient(int seconds)
    {
        var http = new HttpClient { Timeout = TimeSpan.FromSeconds(seconds) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("Toieba/" + Product.VersionText);
        return http;
    }

    /// <summary>新しいバージョンがあればその情報、なければ null。確認できなければ例外。</summary>
    public static async Task<Info?> CheckAsync()
    {
        using var http = NewClient(10);
        return Read(await http.GetStringAsync(VersionUrl + "?t=" + DateTime.UtcNow.Ticks), Kind, Product.Version);
    }

    /// <summary>裏で確認するとき用。確認できなければ、だまって null。</summary>
    public static async Task<Info?> PeekAsync() { try { return await CheckAsync(); } catch (Exception) { return null; } }

    /// <summary>{ "version": "1.0.0", "notes": "…", "files": { "windows": { "url": "…", "sha256": "…" }, "mac-arm64": … } }</summary>
    internal static Info? Read(string json, string kind, Version now)
    {
        using var doc = JsonDocument.Parse(json);
        var r = doc.RootElement;
        if (!Version.TryParse(r.GetProperty("version").GetString(), out var v) || v <= now) return null;
        // この種類のパソコン向けがまだ置かれていなければ、知らせない
        if (!r.GetProperty("files").TryGetProperty(kind, out var f)) return null;
        var url = new Uri(new Uri(Product.DownloadPage), f.GetProperty("url").GetString());
        if (url.Scheme != "https" && !url.IsLoopback) return null;
        return new Info(v, url, r.TryGetProperty("notes", out var n) ? n.GetString() ?? "" : "", f.TryGetProperty("sha256", out var h) ? h.GetString() ?? "" : "");
    }

    /// <summary>落として、version.json の指紋 (SHA-256) と同じか確かめる。途中で壊れたり入れ替わったりしていたら例外。</summary>
    static async Task<byte[]> DownloadAsync(Info info)
    {
        using var http = NewClient(600);
        var bytes = await http.GetByteArrayAsync(info.Download);
        if (info.Sha256.Length > 0 && !Convert.ToHexString(SHA256.HashData(bytes)).Equals(info.Sha256.Trim(), StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("the downloaded file does not match its checksum");
        return bytes;
    }
}
