using System.Diagnostics;
using System.Runtime.InteropServices;
using Toieba.Mac;
using static Toieba.Mac.ObjC;

namespace Toieba;

/// <summary>検索のうち、Mac だけのところ。</summary>
sealed partial class Search
{
    const string Prefs = "/System/Applications/System Settings.app";

    /// <summary>アプリのフォルダにあるもの。名前は Finder と同じ (日本語の Mac なら「計算機」)。</summary>
    static List<Entry> LoadAppsMac() => Pool(() =>
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var found = new List<string> { "/System/Library/CoreServices/Finder.app" };
        foreach (var dir in new[] { "/Applications", "/System/Applications", home + "/Applications" })
            foreach (var d in Folders(dir))
                if (d.EndsWith(".app")) found.Add(d);
                else found.AddRange(Folders(d).Where(x => x.EndsWith(".app")));   // ユーティリティなど、1 段だけ中も見る
        const string safari = "/System/Cryptexes/App/System/Applications/Safari.app";
        if (!found.Contains("/Applications/Safari.app") && Directory.Exists(safari)) found.Add(safari);

        var files = Send(Class("NSFileManager"), "defaultManager");
        var list = new List<Entry>();
        foreach (var path in found.Distinct())
        {
            var file = Path.GetFileNameWithoutExtension(path);
            var name = ObjC.Str(Send(files, "displayNameAtPath:", ObjC.Str(path))) ?? file;
            if (name.EndsWith(".app")) name = name[..^4];
            if (IsNoise(name) || file == "トイエバapp" || file == "Toieba app") continue;
            list.Add(new Entry("app", name, "", path, path, path, [.. new[] { file }.Where(k => k != name)]));
        }
        return list;
    });
    static string[] Folders(string dir) { try { return Directory.Exists(dir) ? [.. Directory.GetDirectories(dir).Order()] : []; } catch (Exception) { return []; } }

    List<Entry> MakeBuiltinsMac()
    {
        var list = new List<Entry>();
        void Setting(string id, string jaName, string enName, params string[] keys) =>
            list.Add(new Entry("setting", T(jaName, enName), T("Mac の設定", "System Settings"), "x-apple.systempreferences:com.apple." + id, null, Prefs, [jaName, enName, .. keys]));
        Setting("wifi-settings-extension", "Wi-Fi", "Wi-Fi", "wifi", "無線");
        Setting("BluetoothSettings", "Bluetooth", "Bluetooth", "ブルートゥース");
        Setting("Network-Settings.extension", "ネットワーク", "Network", "VPN", "ファイアウォール");
        Setting("Displays-Settings.extension", "ディスプレイ", "Displays", "画面", "解像度", "monitor", "resolution", "明るさ");
        Setting("Sound-Settings.extension", "サウンド", "Sound", "音", "音量", "スピーカー", "マイク", "volume", "audio");
        Setting("Wallpaper-Settings.extension", "壁紙", "Wallpaper", "背景", "background");
        Setting("Appearance-Settings.extension", "外観 (ダークモード)", "Appearance (dark mode)", "ダークモード", "dark mode", "テーマ", "theme");
        Setting("Desktop-Settings.extension", "デスクトップと Dock", "Desktop & Dock", "dock", "ドック");
        Setting("Notifications-Settings.extension", "通知", "Notifications");
        Setting("Battery-Settings.extension", "バッテリー", "Battery", "電源", "power", "スリープ", "sleep");
        Setting("Keyboard-Settings.extension", "キーボード", "Keyboard", "入力", "入力ソース", "ショートカット", "shortcut");
        Setting("Trackpad-Settings.extension", "トラックパッド", "Trackpad");
        Setting("Mouse-Settings.extension", "マウス", "Mouse");
        Setting("Print-Scan-Settings.extension", "プリンタとスキャナ", "Printers & Scanners", "プリンター", "printer", "印刷");
        Setting("Localization-Settings.extension", "言語と地域", "Language & Region", "language", "日本語");
        Setting("Date-Time-Settings.extension", "日付と時刻", "Date & Time", "時計", "clock", "time");
        Setting("LoginItems-Settings.extension", "ログイン項目", "Login Items", "スタートアップ", "startup", "起動時");
        Setting("settings.PrivacySecurity.extension", "プライバシーとセキュリティ", "Privacy & Security", "privacy", "security", "許可");
        Setting("settings.Storage", "ストレージ", "Storage", "容量", "空き容量", "disk");
        Setting("Accessibility-Settings.extension", "アクセシビリティ", "Accessibility");
        Setting("Software-Update-Settings.extension", "ソフトウェアアップデート", "Software Update", "更新", "アップデート", "update");
        Setting("SystemProfiler.AboutExtension", "この Mac について", "About This Mac", "スペック", "バージョン", "about", "version");
        var trash = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".Trash");
        Places(list, "ゴミ箱", "Trash", trash, "image:NSTrashFull");
        list.Add(new Entry("system", T("画面をロック", "Lock the screen"), "", "toieba:lock", null, null, ["lock", "ロック", "ろっく", "画面ロック"]));
        return list;
    }

    static string? OpenMac(Found f, bool reveal)
    {
        if (f.Target == "toieba:lock") { Lock(); return null; }
        string[] args = reveal && f.Reveal != null ? ["-R", f.Reveal] : [f.Target];
        using var p = Process.Start(new ProcessStartInfo("/usr/bin/open", args) { RedirectStandardError = true })!;
        // たいていすぐ終わる。開くアプリがないときなどは、ここで理由がわかる
        if (!p.WaitForExit(1500) || p.ExitCode == 0) return null;
        return p.StandardError.ReadToEnd().Trim() is { Length: > 0 } e ? e : "open " + p.ExitCode;
    }

    static unsafe void Lock()
    {
        if (NativeLibrary.TryLoad("/System/Library/PrivateFrameworks/login.framework/Versions/Current/login", out var lib) && NativeLibrary.TryGetExport(lib, "SACLockScreenImmediate", out var f)) ((delegate* unmanaged<int>)f)();
        else Process.Start("/usr/bin/pmset", ["displaysleepnow"])?.Dispose();
    }

    /// <summary>Finder と同じアイコンを PNG にする。</summary>
    static unsafe string? IconMac(string source, int size) => Pool(() =>
    {
        var image = source.StartsWith("image:") ? Send(Class("NSImage"), "imageNamed:", ObjC.Str(source[6..]))
            : Send(Send(Class("NSWorkspace"), "sharedWorkspace"), "iconForFile:", ObjC.Str(source));
        if (image == 0) return null;
        var rep = ((delegate* unmanaged<nint, nint, nint, nint, nint, nint, nint, byte, byte, nint, nint, nint, nint>)NativeLibrary.GetExport(NativeLibrary.Load("/usr/lib/libobjc.A.dylib"), "objc_msgSend"))(
            Send(Class("NSBitmapImageRep"), "alloc"), Sel("initWithBitmapDataPlanes:pixelsWide:pixelsHigh:bitsPerSample:samplesPerPixel:hasAlpha:isPlanar:colorSpaceName:bytesPerRow:bitsPerPixel:"),
            0, size, size, 8, 4, 1, 0, ObjC.Str("NSCalibratedRGBColorSpace"), 0, 0);
        if (rep == 0) return null;
        Send(rep, "autorelease");
        var g = Class("NSGraphicsContext");
        Send(g, "saveGraphicsState");
        var context = Send(g, "graphicsContextWithBitmapImageRep:", rep);
        Send(g, "setCurrentContext:", context);
        Send(context, "setImageInterpolation:", 3);   // きれいに縮める
        Send(image, "drawInRect:fromRect:operation:fraction:", new NSRect(0, 0, size, size), default(NSRect), 2, 1.0);
        Send(g, "restoreGraphicsState");
        var png = Send(rep, "representationUsingType:properties:", 4, Send(Class("NSDictionary"), "dictionary"));
        if (png == 0) return null;
        return "data:image/png;base64," + Convert.ToBase64String(new ReadOnlySpan<byte>((void*)Send(png, "bytes"), (int)Send(png, "length")));
    });
}

static partial class FileSearch
{
    static bool? indexed;

    /// <summary>Spotlight に聞く。Spotlight を切っている Mac では null (自分で見て回る)。</summary>
    static List<(string Path, bool Dir, DateTime Modified)>? QueryMac(string[] words, CancellationToken ct, string? within)
    {
        var list = new List<(string, bool, DateTime)>();
        // 名前にすべての言葉が入っているもの。cd = 大文字小文字・濁点などの書き方の違いを気にしない
        var query = string.Join(" && ", words.Select(w => $"kMDItemFSName == \"*{string.Concat(w.Select(c => c is '"' or '\\' or '*' ? "\\" + c : c.ToString()))}*\"cd"));
        try
        {
            using var p = Process.Start(new ProcessStartInfo("/usr/bin/mdfind", ["-0", "-onlyin", within ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), query]) { RedirectStandardOutput = true, RedirectStandardError = true })!;
            using var stop = ct.Register(() => { try { p.Kill(); } catch (Exception) { } });
            using var late = new Timer(_ => { try { p.Kill(); } catch (Exception) { } }, null, 3000, Timeout.Infinite);
            var text = new System.Text.StringBuilder();
            var buf = new char[8192];
            for (int n, count = 0; count < 400 && (n = p.StandardOutput.Read(buf)) > 0;) { text.Append(buf, 0, n); count += buf.AsSpan(0, n).Count('\0'); }
            try { p.Kill(); } catch (Exception) { }
            ct.ThrowIfCancellationRequested();
            foreach (var path in text.ToString().Split('\0', StringSplitOptions.RemoveEmptyEntries).SkipLast(text.Length > 0 && text[^1] != '\0' ? 1 : 0))
            {
                if (path.Contains("/Library/") && within == null) continue;
                try { var a = File.GetAttributes(path); list.Add((path, (a & FileAttributes.Directory) != 0, File.GetLastWriteTime(path))); } catch (Exception) { }
            }
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception) { indexRetryAt = DateTime.UtcNow.AddMinutes(10); return null; }
        if (list.Count == 0 && !Indexed()) { indexRetryAt = DateTime.UtcNow.AddMinutes(10); indexed = null; return null; }
        return list;
    }

    static bool Indexed()
    {
        if (indexed is { } known) return known;
        try
        {
            using var p = Process.Start(new ProcessStartInfo("/usr/bin/mdutil", ["-s", "/System/Volumes/Data"]) { RedirectStandardOutput = true, RedirectStandardError = true })!;
            var text = p.StandardOutput.ReadToEnd();
            p.WaitForExit(2000);
            return (indexed = text.Contains("Indexing enabled")).Value;
        }
        catch (Exception) { return true; }
    }
}
