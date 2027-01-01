using System.Diagnostics;

namespace Toieba;

static partial class Updater
{
    const string Kind = "windows";

    /// <summary>新しい exe を一時フォルダに落として開く (開くと更新用のセットアップ画面が出る)。失敗したら理由を返す。</summary>
    public static async Task<string?> DownloadAndRunAsync(Info info)
    {
        try
        {
            var bytes = await DownloadAsync(info);
            if (bytes.Length < 64 * 1024 || bytes[0] != 'M' || bytes[1] != 'Z') return "the downloaded file is not a valid program";
            var path = Path.Combine(Path.GetTempPath(), $"Toieba-{info.Version.ToString(3)}.exe");
            await File.WriteAllBytesAsync(path, bytes);
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            return null;
        }
        catch (Exception e) { return e.Message; }
    }
}
