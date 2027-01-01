using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Toieba;

static partial class Updater
{
    /// <summary>version.json の中の、このパソコン向けの名前。</summary>
    static string Kind => (OperatingSystem.IsMacOS() ? "mac-" : "linux-") + (RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? "arm64" : "x64");

    /// <summary>新しい版を落として、いまのアプリと入れ替え、開き直す。自分で入れ替えられない入れ方なら、ダウンロードページを開く。失敗したら理由を返す。</summary>
    public static async Task<string?> InstallAsync(Info info)
    {
        try
        {
            if (Place() is not { } place) { Desk.Current.Open(Product.DownloadPage); return Product.Japanese ? "ダウンロードページから入れてください" : "please install it from the download page"; }
            var bytes = await DownloadAsync(info);
            // 入れ替えは「となりに新しいものを用意して、名前を付けかえる」。途中で止まっても、いまのものは残る
            var temp = place + ".new"; var old = place + ".old";
            foreach (var d in new[] { temp, old }) if (Directory.Exists(d)) Directory.Delete(d, true);
            Directory.CreateDirectory(temp);
            var pack = Path.Combine(temp, "pack");
            await File.WriteAllBytesAsync(pack, bytes);
            await RunAsync(OperatingSystem.IsMacOS() ? "ditto" : "tar", OperatingSystem.IsMacOS() ? ["-x", "-k", pack, temp] : ["-xzf", pack, "-C", temp]);
            File.Delete(pack);
            var fresh = Directory.GetDirectories(temp) is [var one] ? one : throw new InvalidDataException("unexpected package");
            if (!File.Exists(Path.Combine(fresh, Path.GetRelativePath(place, Environment.ProcessPath!)))) throw new InvalidDataException("unexpected package");
            Directory.Move(place, old);
            try { Directory.Move(fresh, place); } catch (Exception) { Directory.Move(old, place); throw; }
            Directory.Delete(temp, true);
            try { Directory.Delete(old, true); } catch (Exception) { }
            // いまのアプリが終わるのを待ってから、新しいほうを開く
            var start = OperatingSystem.IsMacOS() ? "open \"$1\"" : "exec \"$1/toieba-app\" --show";
            Process.Start(new ProcessStartInfo("/bin/sh", ["-c", $"while kill -0 {Environment.ProcessId} 2>/dev/null; do sleep 0.2; done; {start}", "sh", place]) { UseShellExecute = false })?.Dispose();
            return null;
        }
        catch (Exception e) { return e.Message; }
    }

    /// <summary>入れ替えるフォルダ (Mac は ….app、Linux は展開したフォルダ)。書きこめない場所や、deb・rpm で入れたものなら null。</summary>
    static string? Place()
    {
        var dir = Path.GetDirectoryName(Environment.ProcessPath);
        if (OperatingSystem.IsMacOS())
            while (dir != null && !dir.EndsWith(".app")) dir = Path.GetDirectoryName(dir);
        else if (dir != null && (dir.StartsWith("/usr/") || dir.StartsWith("/opt/") || !File.Exists(Path.Combine(dir, "install.sh")))) return null;
        if (dir == null || Path.GetDirectoryName(dir) is not { } parent) return null;
        try { var probe = Path.Combine(parent, ".toieba-" + Environment.ProcessId); File.WriteAllText(probe, ""); File.Delete(probe); return dir; }
        catch (Exception) { return null; }
    }

    static async Task RunAsync(string file, string[] args)
    {
        using var p = Process.Start(file, args);
        await p.WaitForExitAsync();
        if (p.ExitCode != 0) throw new IOException(file + " " + p.ExitCode);
    }
}
