namespace Toieba;

enum SetupResult { Cancel, Installed, Portable }

/// <summary>ダウンロードした exe を開いたときに出る、インストール (更新) の画面。</summary>
sealed class SetupForm : Form
{
    public SetupResult Result { get; private set; } = SetupResult.Cancel;

    readonly bool ja = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ja";
    string T(string japanese, string english) => ja ? japanese : english;

    readonly CheckBox autoStart, startMenu;
    readonly Button installBtn;

    public SetupForm()
    {
        var installed = Installer.InstalledVersion();
        // 名前が変わる前の版は、番号が大きくても「更新する」(前の版の設定画面が「セットアップ画面の「更新する」を押して」と案内する)
        bool old = Installer.IsOldProduct(), update = installed != null, again = update && !old && installed! >= Product.Version;

        Text = Product.Name + T(" セットアップ", " Setup");
        Font = new Font("Yu Gothic UI", 9.75f);
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        BackColor = Color.White;
        Icon = AppIcon.All();

        var col = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, Margin = Padding.Empty, Padding = new Padding(22, 20, 22, 16) };

        // 頭: アイコンと名前
        var head = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Margin = new Padding(0, 0, 0, 12) };
        var pic = new PictureBox
        {
            Image = AppIcon.Sized(new Size(48, 48)).ToBitmap(), SizeMode = PictureBoxSizeMode.Zoom,
            Size = new Size(48, 48), Margin = new Padding(0, 0, 14, 0),
        };
        var names = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, Margin = Padding.Empty, Anchor = AnchorStyles.Left };
        names.Controls.Add(new Label { Text = Product.Name, AutoSize = true, Font = new Font("Yu Gothic UI Semibold", 16f), Margin = Padding.Empty });
        names.Controls.Add(new Label
        {
            Text = T("打てば返る万能ボックス", "Type it, get it") + $"  ·  v{Product.VersionText}",
            AutoSize = true, ForeColor = Color.DimGray, Margin = new Padding(2, 0, 0, 0),
        });
        head.Controls.Add(pic, 0, 0);
        head.Controls.Add(names, 1, 0);
        col.Controls.Add(head);

        col.Controls.Add(new Label
        {
            Text = T("どの画面からでも Alt+Space で呼び出せる入力欄です。\n計算・単位変換・日付・色・パスワード・ToDo・タイマー、\nアプリやファイルを開くのも、ひとつの入力欄で。",
                     "A box you can summon anywhere with Alt+Space.\nMath, units, dates, colors, passwords, ToDo, timers,\nand opening apps and files, in one input."),
            AutoSize = true, MaximumSize = new Size(420, 0), Margin = new Padding(0, 0, 0, 12),
        });

        if (installed != null)
            col.Controls.Add(new Label
            {
                Text = old
                    ? T($"「トイエバ for Windows」(v{installed.ToString(3)}) は、名前が「トイエバapp」に変わりました。番号は 1.0.0 から数え直したので小さく見えますが、こちらが新しい版です。設定やデータはそのまま残ります。",
                        $"Toieba for Windows (v{installed.ToString(3)}) is now called Toieba app. Version numbers start again from 1.0.0, so this is the newer one. Your settings and data are kept.")
                    : again
                    ? (installed > Product.Version
                        ? T($"このパソコンにはもっと新しい v{installed.ToString(3)} が入っています。入れ直すと v{Product.VersionText} に戻ります。", $"A newer version (v{installed.ToString(3)}) is installed. Reinstalling goes back to v{Product.VersionText}.")
                        : T($"このパソコンにはすでに v{installed.ToString(3)} が入っています。設定やデータを残したまま入れ直せます。", $"v{installed.ToString(3)} is already installed. You can reinstall it and keep your settings and data."))
                    : T($"入っている v{installed.ToString(3)} を v{Product.VersionText} に更新します。設定やデータはそのまま残ります。",
                        $"v{installed.ToString(3)} will be updated to v{Product.VersionText}. Your settings and data are kept."),
                AutoSize = true, MaximumSize = new Size(420, 0), ForeColor = Color.FromArgb(0x2B, 0x5D, 0x8C), Margin = new Padding(0, 0, 0, 10),
            });

        autoStart = new CheckBox
        {
            Text = T("Windows の起動時に開始する", "Start with Windows"), AutoSize = true,
            Checked = !update || Installer.IsAutoStart(), Margin = new Padding(0, 2, 0, 2),
        };
        startMenu = new CheckBox { Text = T("スタートメニューに追加する", "Add to the Start menu"), AutoSize = true, Checked = true, Margin = new Padding(0, 2, 0, 10) };
        col.Controls.Add(autoStart);
        col.Controls.Add(startMenu);

        col.Controls.Add(new Label
        {
            Text = T("インストール先: ", "Install to: ") + Installer.InstallDir + T("\n管理者権限はいりません。あとから Windows の「設定 › アプリ」でアンインストールできます。",
                                                                                   "\nNo admin rights needed. Uninstall anytime from Settings › Apps."),
            AutoSize = true, MaximumSize = new Size(420, 0), ForeColor = Color.DimGray, Font = new Font(Font.FontFamily, 8.5f), Margin = new Padding(0, 0, 0, 16),
        });

        // 下: ボタン
        var bottom = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Anchor = AnchorStyles.Left | AnchorStyles.Right, Margin = Padding.Empty };
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var portable = new LinkLabel { Text = T("インストールせずに使う", "Use without installing"), AutoSize = true, Anchor = AnchorStyles.Left, Margin = Padding.Empty };
        portable.LinkClicked += (_, _) => UsePortable();
        var buttons = new FlowLayoutPanel { AutoSize = true, Margin = Padding.Empty, WrapContents = false };
        installBtn = new Button { Text = again ? T("入れ直す", "Reinstall") : update ? T("更新する", "Update") : T("インストール", "Install"), AutoSize = true, MinimumSize = new Size(110, 32), Margin = new Padding(8, 0, 0, 0) };
        var cancel = new Button { Text = T("キャンセル", "Cancel"), AutoSize = true, MinimumSize = new Size(90, 32), DialogResult = DialogResult.Cancel, Margin = new Padding(8, 0, 0, 0) };
        installBtn.Click += (_, _) => DoInstall();
        buttons.Controls.Add(installBtn);
        buttons.Controls.Add(cancel);
        bottom.Controls.Add(portable, 0, 0);
        bottom.Controls.Add(buttons, 1, 0);
        col.Controls.Add(bottom);

        Controls.Add(col);
        AcceptButton = installBtn;
        CancelButton = cancel;
    }

    void DoInstall()
    {
        installBtn.Enabled = false;
        UseWaitCursor = true;
        bool moving = Installer.IsOldProduct();
        var error = Installer.Install(autoStart.Checked, startMenu.Checked);
        UseWaitCursor = false;
        if (error != null)
        {
            installBtn.Enabled = true;
            MessageBox.Show(this, T("インストールできませんでした。\n", "Installation failed.\n") + error, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        Installer.Launch(Installer.InstalledExe, moving ? "--moved" : "--welcome");
        Result = SetupResult.Installed;
        Close();
    }

    void UsePortable()
    {
        var s = AppSettings.LoadFile();
        s.PortablePath = Installer.CurrentExe;
        s.Save();
        Result = SetupResult.Portable;
        Close();
    }
}
