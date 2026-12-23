using System.Diagnostics;
using System.Text.Json;

namespace Toieba;

/// <summary>
/// 新しいバージョンの確認。中身 (Web 版) は毎回最新を読むので、ここで気にするのは exe 本体の更新だけ。
/// ダウンロードページに置いた version.json を見て、新しければ知らせる。
/// </summary>
static class Updater
{
    public const string VersionUrl = Installer.DownloadPage + "version.json";

    public sealed record Info(Version Version, Uri Download, string Notes, string Sha256);

    static HttpClient NewClient()
    {
        var http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("Toieba/" + Installer.VersionText);
        return http;
    }

    /// <summary>新しいバージョンがあればその情報、なければ (または確認できなければ) null。</summary>
    public static async Task<Info?> CheckAsync()
    {
        try
        {
            using var http = NewClient();
            http.Timeout = TimeSpan.FromSeconds(10);
            var json = await http.GetStringAsync(VersionUrl + "?t=" + DateTime.UtcNow.Ticks);
            using var doc = JsonDocument.Parse(json);
            var r = doc.RootElement;
            if (!Version.TryParse(r.GetProperty("version").GetString(), out var v) || v <= Installer.CurrentVersion) return null;
            var url = new Uri(new Uri(VersionUrl), r.GetProperty("url").GetString());
            if (url.Scheme != "https") return null;
            var notes = r.TryGetProperty("notes", out var n) ? n.GetString() ?? "" : "";
            var sha = r.TryGetProperty("sha256", out var h) ? h.GetString() ?? "" : "";
            return new Info(v, url, notes, sha);
        }
        catch (Exception) { return null; }
    }

    /// <summary>新しい exe を一時フォルダに落として開く (開くと更新用のセットアップ画面が出る)。失敗したら理由を返す。</summary>
    public static async Task<string?> DownloadAndRunAsync(Info info)
    {
        try
        {
            using var http = NewClient();
            var bytes = await http.GetByteArrayAsync(info.Download);
            if (bytes.Length < 64 * 1024 || bytes[0] != 'M' || bytes[1] != 'Z') return "the downloaded file is not a valid program";
            // version.json に指紋 (SHA-256) が書いてあれば、途中で壊れたり入れ替わったりしていないか確かめてから開く
            if (info.Sha256.Length > 0 && !Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)).Equals(info.Sha256.Trim(), StringComparison.OrdinalIgnoreCase))
                return "the downloaded file does not match its checksum";
            var path = Path.Combine(Path.GetTempPath(), $"Toieba-{info.Version.ToString(3)}.exe");
            await File.WriteAllBytesAsync(path, bytes);
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            return null;
        }
        catch (Exception e) { return e.Message; }
    }
}
