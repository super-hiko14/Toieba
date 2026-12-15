namespace Toieba;

/// <summary>開発用。セットアップ画面と設定画面を画面の外で開いて PNG にする (インストールや登録は何もしない)。</summary>
static class Snapshot
{
    public static void Save(string dir)
    {
        Directory.CreateDirectory(dir);
        Shoot(new SetupForm(), Path.Combine(dir, "setup.png"));
        using var launcher = new LauncherForm(AppSettings.LoadFile(), headless: true);
        ShootSettings(new SettingsForm(launcher, AppSettings.LoadFile()), Path.Combine(dir, "settings.png"));
    }

    // 設定画面は WebView2 で描くので、ページを描き終えるのを待って、その中身を写す
    static void ShootSettings(SettingsForm f, string path)
    {
        using (f)
        {
            f.StartPosition = FormStartPosition.Manual;
            f.Location = new Point(-20000, -20000);
            f.ShowInTaskbar = false;
            f.Show();
            Wait(f.Ready, 15000);
            if (f.Ready.IsCompleted && f.Ready.Result) Wait(f.SavePreviewAsync(path), 10000);
            f.Close();
        }
    }

    static void Wait(Task task, int ms)
    {
        var until = Environment.TickCount64 + ms;
        while (!task.IsCompleted && Environment.TickCount64 < until) { Application.DoEvents(); Thread.Sleep(10); }
    }

    static void Shoot(Form f, string path)
    {
        using (f)
        {
            f.StartPosition = FormStartPosition.Manual;
            f.Location = new Point(-20000, -20000);
            f.ShowInTaskbar = false;
            f.Show();
            Application.DoEvents();
            using var bmp = new Bitmap(f.Width, f.Height);
            f.DrawToBitmap(bmp, new Rectangle(Point.Empty, f.Size));
            bmp.Save(path);
            f.Close();
        }
    }
}
