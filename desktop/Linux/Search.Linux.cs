using System.Diagnostics;
using System.Runtime.InteropServices;
using static Toieba.Linux.Gtk;

namespace Toieba;

/// <summary>検索のうち、Linux だけのところ。</summary>
sealed partial class Search
{
    /// <summary>メニューに出るアプリ (*.desktop)。自分用のフォルダにあるものを先に見る。</summary>
    static List<Entry> LoadAppsLinux()
    {
        var dirs = new List<string> { Environment.GetEnvironmentVariable("XDG_DATA_HOME") is { Length: > 0 } h ? h : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local/share") };
        dirs.AddRange((Environment.GetEnvironmentVariable("XDG_DATA_DIRS") is { Length: > 0 } d ? d : "/usr/local/share:/usr/share").Split(':', StringSplitOptions.RemoveEmptyEntries));
        dirs.AddRange(["/var/lib/flatpak/exports/share", Path.Combine(dirs[0], "flatpak/exports/share"), "/var/lib/snapd/desktop"]);
        var list = new List<Entry>();
        var seen = new HashSet<string>();
        foreach (var dir in dirs.Distinct().Select(x => Path.Combine(x, "applications")).Where(Directory.Exists))
            foreach (var file in Directory.EnumerateFiles(dir, "*.desktop", new EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = 2, IgnoreInaccessible = true }).Order())
            {
                if (!seen.Add(Path.GetRelativePath(dir, file))) continue;
                var a = g_desktop_app_info_new_from_filename(file);
                if (a == 0) continue;
                try
                {
                    if (!g_app_info_should_show(a)) continue;
                    var name = Str(g_app_info_get_display_name(a)) ?? "";
                    var id = Path.GetFileNameWithoutExtension(file);
                    if (name.Length == 0 || IsNoise(name) || id == "toieba-app") continue;
                    var keys = new List<string> { Str(g_app_info_get_name(a)) ?? "", Str(g_desktop_app_info_get_generic_name(a)) ?? "", Path.GetFileName(Str(g_app_info_get_executable(a)) ?? ""), id[(id.LastIndexOf('.') + 1)..] };
                    var words = g_desktop_app_info_get_keywords(a);
                    for (int i = 0; words != 0 && Marshal.ReadIntPtr(words, i * 8) is var w && w != 0; i++) keys.Add(Str(w) ?? "");
                    keys.AddRange(EnglishName(file));
                    keys.RemoveAll(k => k.Length < 2 || k is "env" or "sh" or "bash" or "python3" or "flatpak" or "snap");
                    list.Add(new Entry("app", name, "", file, null, file, [.. keys.Distinct(StringComparer.OrdinalIgnoreCase)]));
                }
                finally { g_object_unref(a); }
            }
        return list;
    }

    /// <summary>日本語で使っていても "files" や "calculator" で見つかるように、もとの名前も鍵にする。</summary>
    static IEnumerable<string> EnglishName(string file)
    {
        try { return [.. File.ReadLines(file).Where(l => l.StartsWith("Name=") || l.StartsWith("GenericName=")).Take(2).Select(l => l[(l.IndexOf('=') + 1)..].Trim())]; }
        catch (Exception) { return []; }
    }

    List<Entry> MakeBuiltinsLinux()
    {
        var list = new List<Entry>();
        var desktop = (Environment.GetEnvironmentVariable("XDG_CURRENT_DESKTOP") ?? "").ToUpperInvariant();
        bool kde = desktop.Contains("KDE"), gnome = desktop.Contains("GNOME") || desktop.Contains("UNITY");
        void Setting(string g, string k, string jaName, string enName, params string[] keys)
        {
            if (kde ? k.Length > 0 : gnome && g.Length > 0)
                list.Add(new Entry("setting", T(jaName, enName), T("Linux の設定", "System settings"), "toieba:setting:" + (kde ? k : g), null, kde ? "icon:preferences-system" : "icon:org.gnome.Settings,preferences-system", [jaName, enName, .. keys]));
        }
        Setting("wifi", "kcm_networkmanagement", "Wi-Fi", "Wi-Fi", "wifi", "無線", "ネットワーク", "network");
        Setting("bluetooth", "kcm_bluetooth", "Bluetooth", "Bluetooth", "ブルートゥース");
        Setting("display", "kcm_kscreen", "ディスプレイ", "Displays", "画面", "解像度", "monitor", "resolution");
        Setting("sound", "kcm_pulseaudio", "サウンド", "Sound", "音", "音量", "スピーカー", "マイク", "volume", "audio");
        Setting("background", "kcm_wallpaper", "背景", "Background", "壁紙", "wallpaper");
        Setting("appearance", "kcm_lookandfeel", "外観 (ダークモード)", "Appearance (dark mode)", "ダークモード", "dark mode", "テーマ", "theme");
        Setting("notifications", "kcm_notifications", "通知", "Notifications");
        Setting("power", "kcm_powerdevilprofilesconfig", "電源", "Power", "スリープ", "バッテリー", "battery", "sleep");
        Setting("applications", "kcm_componentchooser", "既定のアプリ", "Default apps", "アプリ", "default", "apps");
        Setting("mouse", "kcm_mouse", "マウスとタッチパッド", "Mouse & touchpad", "mouse", "タッチパッド", "touchpad");
        Setting("keyboard", "kcm_keyboard", "キーボード", "Keyboard", "入力", "ショートカット", "shortcut");
        Setting("printers", "kcm_printer_manager", "プリンター", "Printers", "printer", "印刷");
        Setting("region", "kcm_regionandlang", "地域と言語", "Region & language", "言語", "language", "日本語");
        Setting("datetime", "kcm_clock", "日付と時刻", "Date & time", "時計", "clock", "time");
        Setting("info-overview", "kcm_about-distro", "このシステムについて", "About", "スペック", "バージョン", "about", "version");
        Places(list, "ごみ箱", "Trash", "trash:///", "icon:user-trash");
        list.Add(new Entry("system", T("画面をロック", "Lock the screen"), "", "toieba:lock", null, null, ["lock", "ロック", "ろっく", "画面ロック"]));
        return list;
    }

    static string? OpenLinux(Found f, bool reveal)
    {
        if (reveal && f.Reveal != null) { Linux.Bus.Reveal(f.Reveal); return null; }
        if (f.Target == "toieba:lock") { Process.Start("loginctl", ["lock-session"])?.Dispose(); return null; }
        if (f.Target.StartsWith("toieba:setting:"))
        {
            var id = f.Target["toieba:setting:".Length..];
            Process.Start(id.StartsWith("kcm_") ? "systemsettings" : "gnome-control-center", [id])?.Dispose();
            return null;
        }
        nint error;
        if (f.Kind == "app")
        {
            var a = g_desktop_app_info_new_from_filename(f.Target);
            if (a == 0) return "not found";
            try { return g_app_info_launch(a, 0, 0, out error) ? null : Error(error); } finally { g_object_unref(a); }
        }
        var uri = f.Target.Contains("://") ? f.Target : new Uri(f.Target).AbsoluteUri;
        return g_app_info_launch_default_for_uri(uri, 0, out error) ? null : Error(error);
    }

    /// <summary>使っているテーマのアイコンを PNG にする。</summary>
    static unsafe string? IconLinux(string source, int size)
    {
        var theme = gtk_icon_theme_get_default();
        nint info = 0;
        if (source.StartsWith("icon:"))
            foreach (var n in source[5..].Split(',')) { info = gtk_icon_theme_lookup_icon(theme, n, size, 0); if (info != 0) break; }
        else if (source.EndsWith(".desktop"))
        {
            var a = g_desktop_app_info_new_from_filename(source);
            if (a != 0) { var i = g_app_info_get_icon(a); if (i != 0) info = gtk_icon_theme_lookup_by_gicon(theme, i, size, 16); g_object_unref(a); }   // 16 = FORCE_SIZE
        }
        else if (Directory.Exists(source)) info = gtk_icon_theme_lookup_icon(theme, "folder", size, 0);
        else
        {
            var type = g_content_type_guess(source, 0, 0, 0);
            var icon = g_content_type_get_icon(type);
            info = gtk_icon_theme_lookup_by_gicon(theme, icon, size, 0);
            g_object_unref(icon); g_free(type);
        }
        if (info == 0) return null;
        var pb = gtk_icon_info_load_icon(info, 0);
        g_object_unref(info);
        if (pb == 0) return null;
        try
        {
            if (!gdk_pixbuf_save_to_bufferv(pb, out var buf, out var len, "png", 0, 0, 0)) return null;
            var url = "data:image/png;base64," + Convert.ToBase64String(new ReadOnlySpan<byte>((void*)buf, (int)len));
            g_free(buf);
            return url;
        }
        finally { g_object_unref(pb); }
    }
}
