using System.Diagnostics;
using Microsoft.Win32;

namespace Toieba;

/// <summary>
/// インストーラーを別に作らず、この exe 自身が「自分をインストールする」。
///   インストール先: %LOCALAPPDATA%\Programs\Toieba\Toieba.exe (管理者権限いらない・ユーザーごと)
///   スタートメニューにショートカット、Windows の「アプリ」にアンインストールの項目を作る。
/// </summary>
static class Installer
{
    public const string MutexName = "Toieba.SingleInstance", ShowEventName = "Toieba.Show", QuitEventName = "Toieba.Quit";

    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", RunName = "Toieba";
    const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Toieba";

    public static string InstallDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Toieba");
    public static string InstalledExe => Path.Combine(InstallDir, "Toieba.exe");
    static string ShortcutPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Product.Name + ".lnk");
    /// <summary>ほかの名前で作ったかもしれないショートカット: 「トイエバ for Windows」(1.4 まで) のときのものと、別の言語の Windows だったときのもの。</summary>
    static IEnumerable<string> OtherShortcuts => new[] { "トイエバ", "トイエバapp", "Toieba app" }.Where(n => n != Product.Name).Select(n => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), n + ".lnk"));

    public static string CurrentExe => Environment.ProcessPath ?? Application.ExecutablePath;
    public static bool IsRunningInstalled => SamePath(CurrentExe, InstalledExe);
    public static bool IsInstalled => File.Exists(InstalledExe);

    static bool SamePath(string a, string b) =>
        string.Equals(Path.GetFullPath(a).TrimEnd('\\'), Path.GetFullPath(b).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);

    /// <summary>セットアップ画面を出すか。インストール先から開いたとき・開発用の引数があるとき・「このまま使う」を選んだ場所なら出さない。</summary>
    public static bool ShouldOfferSetup(string[] args)
    {
        if (IsRunningInstalled || args.Any(a => a.StartsWith("--"))) return false;
        var portable = AppSettings.LoadFile().PortablePath;
        return portable == null || !SamePath(portable, CurrentExe);
    }

    public static Version? InstalledVersion()
    {
        try { return IsInstalled && Version.TryParse(FileVersionInfo.GetVersionInfo(InstalledExe).FileVersion, out var v) ? v : null; }
        catch (Exception) { return null; }
    }

    /// <summary>名前が変わる前の「トイエバ for Windows」が入っているか。番号は 1.4 まで進んでいたが、いまのトイエバapp より古い。</summary>
    public static bool IsOldProduct()
    {
        // 「トイエバapp」は Toieba.csproj の <Product>
        try { return IsInstalled && FileVersionInfo.GetVersionInfo(InstalledExe).ProductName != "トイエバapp"; }
        catch (Exception) { return false; }
    }

    // ===================== 起動時に開始 =====================
    public static bool IsAutoStart()
    {
        try { using var k = Registry.CurrentUser.OpenSubKey(RunKey); return k?.GetValue(RunName) is string; }
        catch (Exception) { return false; }
    }

    public static void SetAutoStart(bool on, string? exe = null)
    {
        try
        {
            using var k = Registry.CurrentUser.CreateSubKey(RunKey);
            if (on) k.SetValue(RunName, "\"" + (exe ?? CurrentExe) + "\"");
            else k.DeleteValue(RunName, false);
        }
        catch (Exception) { }
    }

    // ===================== インストール =====================
    static bool IsRunning()
    {
        if (!Mutex.TryOpenExisting(MutexName, out var m)) return false;
        m.Dispose();
        return true;
    }

    /// <summary>
    /// 動いているトイエバに終わってもらう (上書き・削除できるように)。
    /// force のときは、「終わって」の合図を知らない古い版 (1.0) を強制終了する。
    /// </summary>
    public static void StopRunning(bool force = true)
    {
        try
        {
            if (!IsRunning()) return;
            if (EventWaitHandle.TryOpenExisting(QuitEventName, out var quit))
            {
                using (quit) quit.Set();
                // 最大 10 秒待つ。終わる側は保存を書き切るために WebView2 のプロセスが終わるのを最大 5 秒待つので、それより長く
                for (int i = 0; i < 100 && IsRunning(); i++) Thread.Sleep(100);
            }
            if (!force || !IsRunning()) return;
            int self = Environment.ProcessId;
            foreach (var p in Process.GetProcessesByName("Toieba"))
            {
                using (p)
                {
                    if (p.Id == self) continue;
                    try { p.Kill(); p.WaitForExit(3000); } catch (Exception) { }
                }
            }
        }
        catch (Exception) { }
    }

    /// <summary>この exe をインストール先にコピーして、ショートカットなどを作る。失敗したら理由を返す。</summary>
    public static string? Install(bool autoStart, bool startMenu, bool force = true)
    {
        try
        {
            StopRunning(force);
            Directory.CreateDirectory(InstallDir);
            Exception? last = null;
            for (int i = 0; i < 10; i++)   // 終わりきる前だと上書きできないので、少し待ちながら何度か試す
            {
                try { File.Copy(CurrentExe, InstalledExe, true); last = null; break; }
                catch (IOException e) { last = e; Thread.Sleep(300); }
            }
            if (last != null) throw last;

            if (startMenu) CreateShortcut(ShortcutPath, InstalledExe);
            else if (File.Exists(ShortcutPath)) File.Delete(ShortcutPath);
            foreach (var other in OtherShortcuts) File.Delete(other);   // なければ何もしない
            SetAutoStart(autoStart, InstalledExe);
            WriteUninstallEntry();
            RefreshPins();

            // 「このまま使う」で覚えていた場所は、もういらない
            var s = AppSettings.LoadFile();
            if (s.PortablePath != null) { s.PortablePath = null; s.Save(); }
            return null;
        }
        catch (Exception e) { return e.Message; }
    }

    [System.Runtime.InteropServices.DllImport("shell32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    static extern void SHChangeNotify(int what, uint flags, string? a, nint b);

    /// <summary>
    /// Windows は「exe の場所 + 何番目の絵か」でアイコンを覚えているので、同じ場所に新しい exe を置いても、前の絵が残る。
    /// 番目ではなく絵の番号 (-32512 = exe のアイコン) で指すと、新しく読んでくれる。
    /// </summary>
    static string IconOf(string exe) => exe + ",-32512";

    /// <summary>タスクバーにピン留めしてあるトイエバの絵を、新しくする。</summary>
    static void RefreshPins()
    {
        const int UpdateItem = 0x2000, AssocChanged = 0x08000000; const uint PathW = 5;
        try
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar");
            foreach (var lnk in OtherShortcuts.Append(ShortcutPath).Select(p => Path.Combine(dir, Path.GetFileName(p))).Where(File.Exists))
            {
                EditShortcut(lnk, sc => sc.IconLocation = IconOf(InstalledExe));
                SHChangeNotify(UpdateItem, PathW, lnk, 0);
            }
        }
        catch (Exception) { }   // 絵が古いままでも、動きは変わらない
        SHChangeNotify(AssocChanged, 0, null, 0);
    }

    static void WriteUninstallEntry()
    {
        using var k = Registry.CurrentUser.CreateSubKey(UninstallKey);
        k.SetValue("DisplayName", Product.Name);
        k.SetValue("DisplayVersion", Product.VersionText);
        k.SetValue("Publisher", Product.Publisher);
        k.SetValue("DisplayIcon", InstalledExe + ",0");
        k.SetValue("InstallLocation", InstallDir);
        k.SetValue("UninstallString", "\"" + InstalledExe + "\" --uninstall");
        k.SetValue("URLInfoAbout", Product.DownloadPage);
        k.SetValue("HelpLink", Product.DownloadPage);
        k.SetValue("NoModify", 1, RegistryValueKind.DWord);
        k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        k.SetValue("EstimatedSize", (int)Math.Max(1, new FileInfo(InstalledExe).Length / 1024), RegistryValueKind.DWord);
        k.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
    }

    static void CreateShortcut(string lnk, string target) => EditShortcut(lnk, sc =>
    {
        sc.TargetPath = target;
        sc.WorkingDirectory = Path.GetDirectoryName(target);
        sc.IconLocation = IconOf(target);
        try { sc.Description = Product.Japanese ? "打てば返る万能ボックス" : "Type it, get it"; } catch (Exception) { }
    });

    static void EditShortcut(string lnk, Action<dynamic> edit)
    {
        // WScript.Shell は Windows に最初から入っている COM。ショートカット作りに使う
        var type = Type.GetTypeFromProgID("WScript.Shell") ?? throw new InvalidOperationException("WScript.Shell");
        dynamic shell = Activator.CreateInstance(type)!;
        try
        {
            // この仕組みは、Windows の文字の設定が日本語でないと、日本語の名前では保存できない。英字の名前で作ってから付けかえる
            var temp = Path.Combine(Path.GetDirectoryName(lnk)!, "toieba-" + Environment.ProcessId + ".lnk");
            if (File.Exists(lnk)) File.Copy(lnk, temp, true);
            dynamic sc = shell.CreateShortcut(temp);
            edit(sc);
            sc.Save();
            File.Move(temp, lnk, true);
        }
        finally { System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell); }
    }

    public static void Launch(string exe, string args = "")
    {
        try { Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(exe) }); }
        catch (Exception) { }
    }

    // ===================== アンインストール =====================
    public static void Uninstall(bool quiet = false)
    {
        bool ja = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ja";
        string T(string j, string e) => ja ? j : e;
        if (quiet) { RemoveEverything(false, quiet); return; }

        var removeData = new TaskDialogVerificationCheckBox(T("設定と ToDo・ブックマークなどのデータも削除する", "Also delete settings and data (ToDo, bookmarks, ...)"));
        var yes = new TaskDialogButton(T("アンインストール", "Uninstall"));
        var page = new TaskDialogPage
        {
            Caption = Product.Name,
            Heading = T($"{Product.Name}をアンインストールしますか?", $"Uninstall {Product.Name}?"),
            Text = T($"このパソコンから{Product.Name}を削除します。", $"{Product.Name} will be removed from this PC."),
            Icon = TaskDialogIcon.Warning,
            Verification = removeData,
            Buttons = { yes, TaskDialogButton.Cancel },
            DefaultButton = TaskDialogButton.Cancel,
        };
        if (TaskDialog.ShowDialog(page) != yes) return;
        RemoveEverything(removeData.Checked, false);
    }

    static void RemoveEverything(bool removeData, bool quiet)
    {
        bool ja = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ja";
        string T(string j, string e) => ja ? j : e;
        StopRunning();
        foreach (var lnk in OtherShortcuts.Append(ShortcutPath)) try { if (File.Exists(lnk)) File.Delete(lnk); } catch (Exception) { }
        // 起動時の登録は、インストール先を指しているときだけ消す (別の場所の exe を登録していたらそのまま)
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(RunKey, true);
            if (k?.GetValue(RunName) is string v && v.Contains(InstallDir, StringComparison.OrdinalIgnoreCase)) k.DeleteValue(RunName, false);
        }
        catch (Exception) { }
        try { Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false); } catch (Exception) { }

        var dirs = new List<string> { InstallDir };
        if (removeData) dirs.AddRange([AppSettings.DataDir, Path.GetDirectoryName(AppSettings.ConfigPath)!]);
        if (!quiet) TaskDialog.ShowDialog(new TaskDialogPage
        {
            Caption = Product.Name,
            Heading = T("アンインストールしました", $"{Product.Name} was uninstalled"),
            Text = T("使ってくれてありがとうございました。", "Thanks for using Toieba."),
            Icon = TaskDialogIcon.Information,
            Buttons = { TaskDialogButton.OK },
        });

        // 動いている自分自身は消せないので、終わったあとに cmd に消してもらう
        var rm = string.Join(" & ", dirs.Distinct().Select(d => $"rmdir /s /q \"{d}\""));
        try
        {
            Process.Start(new ProcessStartInfo("cmd.exe", $"/c ping 127.0.0.1 -n 3 > nul & {rm}")
            { CreateNoWindow = true, UseShellExecute = false, WindowStyle = ProcessWindowStyle.Hidden, WorkingDirectory = Path.GetTempPath() });
        }
        catch (Exception) { }
    }
}
