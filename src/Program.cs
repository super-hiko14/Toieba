namespace Toieba;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        // 開発用: セットアップと設定の画面を PNG に書き出すだけ (Toieba.exe --snapshot <フォルダ>)
        int snap = Array.IndexOf(args, "--snapshot");
        if (snap >= 0 && snap + 1 < args.Length) { Snapshot.Save(args[snap + 1]); return; }

        // アンインストール (Windows の「アプリ」から呼ばれる)
        if (args.Contains("--uninstall")) { Installer.Uninstall(args.Contains("--quiet")); return; }
        // 画面を出さずにインストール (スクリプト用): Toieba.exe --install [--autostart] [--launch]
        if (args.Contains("--install"))
        {
            bool moving = Installer.IsOldProduct();
            var error = Installer.Install(args.Contains("--autostart"), true, force: false);
            if (error != null) { Console.Error.WriteLine(error); Environment.ExitCode = 1; return; }
            if (args.Contains("--launch")) Installer.Launch(Installer.InstalledExe, moving ? "--moved" : "--welcome");
            return;
        }

        // ダウンロードしたままの場所から開いたら、まずセットアップ画面を出す
        if (Installer.ShouldOfferSetup(args))
        {
            using var setup = new SetupForm();
            Application.Run(setup);
            if (setup.Result != SetupResult.Portable) return;   // インストールした (新しい場所で起動済み) / やめた
            args = [.. args, "--welcome"];
        }

        // 二重起動したら、すでに動いているほうを前に出して終わる
        using var mutex = new Mutex(true, Installer.MutexName, out bool first);
        using var showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, Installer.ShowEventName);
        using var quitEvent = new EventWaitHandle(false, EventResetMode.AutoReset, Installer.QuitEventName);
        if (!first) { showEvent.Set(); return; }

        using var form = new LauncherForm(AppSettings.Load(args));
        var waitShow = ThreadPool.RegisterWaitForSingleObject(showEvent, (_, _) =>
        {
            try { form.BeginInvoke(form.ShowLauncher); } catch (Exception) { }
        }, null, Timeout.Infinite, false);
        // セットアップ (更新) やアンインストールから「終わって」と言われたら終わる
        var waitQuit = ThreadPool.RegisterWaitForSingleObject(quitEvent, (_, _) =>
        {
            try { form.BeginInvoke(form.ExitApp); } catch (Exception) { }
        }, null, Timeout.Infinite, true);

        _ = form.StartAsync();
        if (args.Contains("--settings")) form.OpenSettings();   // 起動してすぐ設定画面を開く (確かめる用)
        Application.Run();   // ウィンドウは隠れたまま常駐する (終了はトレイから)
        waitShow.Unregister(null);
        waitQuit.Unregister(null);
    }
}
