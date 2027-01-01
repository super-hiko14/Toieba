using System.Runtime.InteropServices;
using System.Text;

namespace Toieba;

/// <summary>「path=」のうち、Windows だけのところ。C:\ や \\サーバー の読み方、ドライブ。</summary>
static partial class PathSearch
{
    const StringComparison Case = StringComparison.OrdinalIgnoreCase;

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

    static readonly string Windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
    static bool IsMinorDir(string path, string name) => MinorDirs.Contains(name) || (Windows.Length > 0 && path.Equals(Windows, StringComparison.OrdinalIgnoreCase));
    /// <summary>中を見て回らない、ひとまとまりのフォルダ (Mac のアプリなど)。Windows にはない。</summary>
    static bool IsPackage(string path) => false;

    static bool IsNetwork(string root)
    {
        if (root.StartsWith(@"\\")) return true;
        try { return new DriveInfo(root).DriveType == DriveType.Network; } catch (Exception) { return false; }
    }

    static IEnumerable<(string Name, string Path, string Keys)> Drives() => Environment.GetLogicalDrives().Select(d => (d, d, d));

    static string Downloads()
    {
        var id = new Guid("374DE290-123F-4565-9164-39C4925E467B");
        if (SHGetKnownFolderPath(ref id, 0, IntPtr.Zero, out var p) != 0) return "";
        try { return Marshal.PtrToStringUni(p) ?? ""; } finally { Marshal.FreeCoTaskMem(p); }
    }

    [DllImport("shell32.dll")]
    static extern int SHGetKnownFolderPath(ref Guid id, uint flags, IntPtr token, out IntPtr path);
}
