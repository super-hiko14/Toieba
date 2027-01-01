using System.Collections.Concurrent;

namespace Toieba;

/// <summary>検索のうち、Mac と Linux で同じところ。</summary>
sealed partial class Search
{
    static bool Mac => OperatingSystem.IsMacOS();
    string T(string j, string e) => ja ? j : e;
    public void Dispose() { }

    static Task<List<Entry>> LoadAppsAsync() => Task.Run(() => Mac ? LoadAppsMac() : LoadAppsLinux());
    List<Entry> MakeBuiltins() => Mac ? MakeBuiltinsMac() : MakeBuiltinsLinux();

    static bool IsNoise(string name)
    {
        var n = name.ToLowerInvariant();
        return n.Contains("uninstall") || n.Contains("アンインストール") || n.Contains("readme") || n.Contains("release notes");
    }

    /// <summary>よく使うフォルダ。どちらの OS にもあるもの。</summary>
    void Places(List<Entry> list, string trashJa, string trashEn, string trash, string? trashIcon)
    {
        void Place(string target, string jaName, string enName, params string[] keys)
        {
            if (target.Length > 0 && Directory.Exists(target)) list.Add(new Entry("folder", T(jaName, enName), target, target, null, target, [jaName, enName, .. keys]));
        }
        static string Of(Environment.SpecialFolder f) => Environment.GetFolderPath(f);
        Place(PathSearch.Downloads(), "ダウンロード", "Downloads", "だうんろーど");
        Place(Of(Environment.SpecialFolder.MyDocuments), Mac ? "書類" : "ドキュメント", "Documents", "ドキュメント", "書類");
        Place(Of(Environment.SpecialFolder.DesktopDirectory), "デスクトップ", "Desktop");
        Place(Of(Environment.SpecialFolder.MyPictures), "ピクチャ", "Pictures", "画像", "写真");
        Place(Of(Environment.SpecialFolder.MyVideos), Mac ? "ムービー" : "ビデオ", Mac ? "Movies" : "Videos", "ビデオ", "動画", "videos");
        Place(Of(Environment.SpecialFolder.MyMusic), "ミュージック", "Music", "音楽");
        Place(Of(Environment.SpecialFolder.UserProfile), "ホーム", "Home", "home", "ユーザー");
        list.Add(new Entry("folder", T(trashJa, trashEn), "", trash, null, trashIcon, [trashJa, trashEn, "ごみ箱", "ゴミ箱", "trash", "gomibako"]));
    }

    // ===================== パス =====================
    static bool LooksLikePath(string q) => q.Trim().Trim('"') is var s && (s.StartsWith('/') || s == "~" || s.StartsWith("~/"));

    /// <summary>打ったパスを、本当の場所にする。パスでなければ null。</summary>
    static string? FullPath(string q)
    {
        var p = q.Trim().Trim('"');
        if (p.StartsWith('~')) p = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + p[1..];
        return p.StartsWith('/') ? p : null;
    }

    // ===================== 開く =====================
    /// <summary>開く。reveal ならファイルの管理画面でその場所を見せる。失敗したら理由を返す。</summary>
    public string? Open(Found f, bool reveal)
    {
        try
        {
            if (f.Target.StartsWith('/') && !File.Exists(f.Target) && !Directory.Exists(f.Target)) return T("見つかりません", "not found");
            var error = Mac ? OpenMac(f, reveal) : OpenLinux(f, reveal);
            if (error == null) Used(f.Kind + ":" + f.Target);
            return error;
        }
        catch (Exception e) { return e.Message; }
    }

    // ===================== アイコン =====================
    static readonly ConcurrentDictionary<string, string?> icons = new();
    public async Task<string?[]> IconsAsync(IReadOnlyList<Found> list)
    {
        var r = new string?[list.Count];
        for (int i = 0; i < r.Length; i++)
        {
            if (list[i].IconSource is not { } source) continue;
            int size = list[i].Kind == "app" ? 128 : 32;
            var key = size + ":" + (list[i].IconKey ?? source);
            if (!icons.TryGetValue(key, out r[i]))
            {
                if (icons.Count > 2000) icons.Clear();
                try { icons[key] = r[i] = await (Mac ? Task.Run(() => IconMac(source, size)) : Linux.Gtk.OnUi(() => IconLinux(source, size))); } catch (Exception) { }
            }
        }
        return r;
    }
}

/// <summary>ファイルのアイコンは種類 (拡張子) ごとに同じなので、使い回せるものはそうする。</summary>
static class ShellIcons
{
    public static string KeyForFile(string path, bool isDir)
    {
        if (isDir) return OperatingSystem.IsLinux() ? "folder" : path;
        var ext = Path.GetExtension(path).ToLowerInvariant();
        return ext.Length == 0 ? path : "ext:" + ext;
    }
}

/// <summary>「path=」のうち、Mac と Linux のところ。/ や ~ の読み方、つないだディスク。</summary>
static partial class PathSearch
{
    static StringComparison Case => OperatingSystem.IsMacOS() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
    static bool IsMinorDir(string path, string name) => MinorDirs.Contains(name) || path is "/System" or "/proc" or "/sys" or "/dev" or "/run" or "/private" or "/usr" or "/opt" or "/var" or "/Library" || (OperatingSystem.IsMacOS() && name == "Library");
    /// <summary>中を見て回らない、ひとまとまりのフォルダ (Mac のアプリや写真ライブラリ)。</summary>
    static bool IsPackage(string path) => OperatingSystem.IsMacOS()
        ? Path.GetExtension(path).ToLowerInvariant() is ".app" or ".framework" or ".bundle" or ".photoslibrary" or ".musiclibrary" or ".tvlibrary" or ".fcpbundle" or ".xcodeproj" or ".playground" or ".lproj"
        : path is "/proc" or "/sys" or "/dev";
    static bool IsNetwork(string root) => false;

    /// <summary>場所の形になっていなければ null。全角の ／ や ～ 、引用符も読む。</summary>
    internal static Typed? Read(string text, Func<string, string>? expand = null, string? home = null)
    {
        var s = text.Trim();
        string? words = null;
        if (s.StartsWith('"') || s.StartsWith('“') || s.StartsWith('”') || s.StartsWith('\''))
        {
            int end = s.IndexOfAny(['"', '“', '”', '\''], 1);
            if (end > 0) { words = s[(end + 1)..].Trim(); s = s[1..end]; }
            else s = s[1..];
        }
        s = s.Replace("\"", "").Replace('／', '/').Replace("\\ ", " ").Trim();
        if (s.StartsWith('～') || s.StartsWith('〜')) s = "~" + s[1..];
        if (s == "~" || s.StartsWith("~/") || s.StartsWith("~ ")) s = (home ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)) + "/" + s[1..].TrimStart('/', ' ').Insert(0, s.Length > 1 && s[1] == ' ' ? " " : "");
        if (!s.StartsWith('/')) return null;
        int cut = s.LastIndexOf('/') + 1;
        return new Typed(s[..cut], s[cut..], words);
    }

    static IEnumerable<(string Name, string Path, string Keys)> Drives()
    {
        var user = Environment.UserName;
        string[] roots = OperatingSystem.IsMacOS() ? ["/Volumes"] : ["/media/" + user, "/run/media/" + user, "/mnt"];
        foreach (var r in roots.Where(Directory.Exists))
        {
            string[] dirs;
            try { dirs = Directory.GetDirectories(r); } catch (Exception) { continue; }
            foreach (var d in dirs.Order()) yield return (Path.GetFileName(d), d, Path.GetFileName(d));
        }
        yield return ("/", "/", "/");
    }

    internal static string Downloads()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        try
        {
            // 日本語の Linux では ~/ダウンロード になっていることがある
            var file = Path.Combine(Environment.GetEnvironmentVariable("XDG_CONFIG_HOME") is { Length: > 0 } c ? c : Path.Combine(home, ".config"), "user-dirs.dirs");
            if (OperatingSystem.IsLinux() && File.Exists(file) && File.ReadLines(file).FirstOrDefault(l => l.StartsWith("XDG_DOWNLOAD_DIR=")) is { } line)
                return line[17..].Trim('"').Replace("$HOME", home).TrimEnd('/');
        }
        catch (Exception) { }
        return Path.Combine(home, "Downloads");
    }
}

static partial class FileSearch
{
    static bool IsAppItself(string path) => OperatingSystem.IsMacOS() ? path.EndsWith(".app") || path.Contains(".app/") : path.EndsWith(".desktop");
    static IEnumerable<string> Roots() => [Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)];

    /// <summary>Mac は Spotlight に聞く。Linux はどこにでもある索引がないので、ホームを見て回るほうを使う (null)。</summary>
    static List<(string Path, bool Dir, DateTime Modified)>? Query(string[] words, CancellationToken ct, string? within = null) =>
        OperatingSystem.IsMacOS() ? QueryMac(words, ct, within) : null;
}
