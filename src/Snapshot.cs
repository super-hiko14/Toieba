namespace Toieba;

/// <summary>開発用。セットアップ画面を画面の外で開いて PNG にする (インストールや登録は何もしない)。</summary>
static class Snapshot
{
    public static void Save(string dir)
    {
        Directory.CreateDirectory(dir);
        Shoot(new SetupForm(), Path.Combine(dir, "setup.png"));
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
