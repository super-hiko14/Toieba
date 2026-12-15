using System.Diagnostics;

namespace Toieba;

/// <summary>
/// アプリの設定 (トレイの「設定」から開く)。呼び出しキー・起動時に開始・更新の確認だけ。
/// 見た目や言語はページ側の設定 (歯車) が持つので、ここにはない。
/// </summary>
sealed class SettingsForm : Form
{
    readonly LauncherForm launcher;
    readonly AppSettings cfg;
    readonly bool ja = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ja";
    string T(string japanese, string english) => ja ? japanese : english;

    readonly TextBox keyBox;
    readonly Label keyStatus, updateStatus;
    readonly Button updateBtn;
    Updater.Info? found;

    public SettingsForm(LauncherForm launcher, AppSettings cfg)
    {
        this.launcher = launcher;
        this.cfg = cfg;

        Text = T("トイエバの設定", "Toieba Settings");
        Font = new Font("Yu Gothic UI", 9.75f);
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        BackColor = Color.White;
        Icon = launcher.Icon;
        KeyPreview = true;

        var col = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, Margin = Padding.Empty, Padding = new Padding(20, 16, 20, 14) };
        Label Heading(string text) => new() { Text = text, AutoSize = true, Font = new Font("Yu Gothic UI Semibold", 10.5f), Margin = new Padding(0, 10, 0, 6) };
        Label Note(string text) => new() { Text = text, AutoSize = true, MaximumSize = new Size(400, 0), ForeColor = Color.DimGray, Margin = new Padding(0, 2, 0, 0) };

        // ---- 呼び出しキー ----
        col.Controls.Add(Heading(T("呼び出しキー", "Hotkey")));
        var keyRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
        keyBox = new TextBox
        {
            ReadOnly = true, Width = 220, TextAlign = HorizontalAlignment.Center, BackColor = Color.FromArgb(0xF4, 0xF4, 0xF2),
            Text = launcher.ActiveHotkey ?? cfg.Hotkey, Cursor = Cursors.Hand, Margin = new Padding(0, 0, 8, 0), ShortcutsEnabled = false,
        };
        // 入力中は登録中のキーを一時的に外す (外さないと押したキーがここに届かない)
        keyBox.Enter += (_, _) => { launcher.SuspendHotkey(); keyStatus!.Text = T("新しい組み合わせを押してください (Esc でやめる)", "Press the new key combination (Esc to cancel)"); keyStatus.ForeColor = Color.DimGray; };
        keyBox.Leave += (_, _) => { launcher.ResumeHotkey(); ShowKeyState(); };
        keyBox.KeyDown += OnKeyCapture;
        keyBox.PreviewKeyDown += (_, e) => e.IsInputKey = true;   // Tab や矢印もここで受け取る
        var reset = new Button { Text = T("既定に戻す", "Reset"), AutoSize = true, Margin = Padding.Empty };
        reset.Click += (_, _) => { SetKey("Alt+Space"); };
        keyRow.Controls.Add(keyBox);
        keyRow.Controls.Add(reset);
        col.Controls.Add(keyRow);
        keyStatus = Note("");
        col.Controls.Add(keyStatus);

        // ---- 起動 ----
        col.Controls.Add(Heading(T("起動", "Startup")));
        var auto = new CheckBox { Text = T("Windows の起動時に開始する", "Start with Windows"), AutoSize = true, Checked = Installer.IsAutoStart(), Margin = new Padding(0, 0, 0, 2) };
        auto.CheckedChanged += (_, _) => Installer.SetAutoStart(auto.Checked);
        col.Controls.Add(auto);

        // ---- 検索の候補 ----
        col.Controls.Add(Heading(T("検索の候補", "Search results")));
        col.Controls.Add(Note(T("入力欄に打ったとき、答えといっしょに出す候補です。", "What to list alongside the answer as you type.")));
        var picks = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Margin = new Padding(0, 6, 0, 0) };
        CheckBox Pick(string text, bool value, Action<bool> set)
        {
            var c = new CheckBox { Text = text, AutoSize = true, Checked = value, Margin = new Padding(0, 0, 24, 4) };
            c.CheckedChanged += (_, _) => { set(c.Checked); launcher.SearchSettingsChanged(); };
            return c;
        }
        picks.Controls.Add(Pick(T("アプリ", "Apps"), cfg.SearchApps, v => cfg.SearchApps = v));
        picks.Controls.Add(Pick(T("Windows の設定・フォルダ", "Windows settings & folders"), cfg.SearchPlaces, v => cfg.SearchPlaces = v));
        picks.Controls.Add(Pick(T("ファイル", "Files"), cfg.SearchFiles, v => cfg.SearchFiles = v));
        picks.Controls.Add(Pick(T("ウェブで検索", "Web search"), cfg.SearchWeb, v => cfg.SearchWeb = v));
        col.Controls.Add(picks);
        col.Controls.Add(Note(T("ファイルを外しても、「f 」で始めればいつでもファイルだけを探せます。",
                                "Even with Files off, start with \"f \" to search files only.")));
        var resetUsage = new LinkLabel { Text = T("よく開くものの記録を消す", "Forget what I open often"), AutoSize = true, Margin = new Padding(0, 6, 0, 0) };
        resetUsage.LinkClicked += (_, _) =>
        {
            launcher.ResetSearchUsage();
            resetUsage.Text = T("消しました (よく開くものを上に出す並びが最初からになります)", "Cleared. The usual order starts over.");
            resetUsage.Enabled = false;
        };
        col.Controls.Add(resetUsage);

        // ---- 更新 ----
        col.Controls.Add(Heading(T("バージョン", "Version")));
        var verRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
        verRow.Controls.Add(new Label { Text = "v" + Installer.VersionText, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 12, 0) });
        updateBtn = new Button { Text = T("更新を確認", "Check for updates"), AutoSize = true, Margin = Padding.Empty };
        updateBtn.Click += async (_, _) => await OnUpdateClick();
        verRow.Controls.Add(updateBtn);
        col.Controls.Add(verRow);
        updateStatus = Note("");
        col.Controls.Add(updateStatus);
        var check = new CheckBox { Text = T("新しいバージョンが出たら知らせる", "Notify me about new versions"), AutoSize = true, Checked = cfg.CheckUpdates, Margin = new Padding(0, 6, 0, 0) };
        check.CheckedChanged += (_, _) => { cfg.CheckUpdates = check.Checked; cfg.Save(); };
        col.Controls.Add(check);

        // ---- そのほか ----
        col.Controls.Add(Heading(T("そのほか", "More")));
        col.Controls.Add(Note(T("テーマ・言語・テーマカラーは、トイエバの入力欄の歯車 (または「設定」と入力) から変えられます。",
                                "Theme, language and accent color are in Toieba's own settings (the gear, or type \"settings\").")));
        var links = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 8, 0, 0) };
        LinkLabel Link(string text, Action go)
        {
            var l = new LinkLabel { Text = text, AutoSize = true, Margin = new Padding(0, 0, 14, 0) };
            l.LinkClicked += (_, _) => go();
            return l;
        }
        links.Controls.Add(Link(T("ダウンロードページ", "Download page"), () => Open(Installer.DownloadPage)));
        links.Controls.Add(Link(T("ブラウザ版", "Web version"), () => Open(cfg.Url)));
        links.Controls.Add(Link(T("設定ファイル", "Settings file"), () =>
        {
            cfg.Save();
            try { Process.Start(new ProcessStartInfo("notepad.exe", "\"" + AppSettings.ConfigPath + "\"") { UseShellExecute = true }); } catch (Exception) { }
        }));
        col.Controls.Add(links);

        var close = new Button { Text = T("閉じる", "Close"), AutoSize = true, MinimumSize = new Size(90, 30), Anchor = AnchorStyles.Right, Margin = new Padding(0, 16, 0, 0), DialogResult = DialogResult.Cancel };
        close.Click += (_, _) => Close();
        col.Controls.Add(close);
        CancelButton = close;

        Controls.Add(col);
        ShowKeyState();
        ActiveControl = close;   // 最初からキーの欄にフォーカスすると、すぐ入力待ちになってしまう
    }

    static void Open(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch (Exception) { }
    }

    void ShowKeyState()
    {
        keyBox.Text = launcher.ActiveHotkey ?? cfg.Hotkey;
        if (launcher.ActiveHotkey == null)
        { keyStatus.Text = T("このキーはほかのアプリが使っています。別の組み合わせにしてください。", "This key is used by another app. Choose another combination."); keyStatus.ForeColor = Color.Firebrick; }
        else if (!string.Equals(launcher.ActiveHotkey, cfg.Hotkey, StringComparison.OrdinalIgnoreCase))
        { keyStatus.Text = T($"{cfg.Hotkey} はほかのアプリが使っているため、代わりに {launcher.ActiveHotkey} を使っています。", $"{cfg.Hotkey} is taken, so {launcher.ActiveHotkey} is used instead."); keyStatus.ForeColor = Color.DarkGoldenrod; }
        else
        { keyStatus.Text = T("ボックスをクリックして、新しい組み合わせを押すと変えられます。", "Click the box and press a new combination to change it."); keyStatus.ForeColor = Color.DimGray; }
    }

    void OnKeyCapture(object? sender, KeyEventArgs e)
    {
        e.SuppressKeyPress = true;
        e.Handled = true;
        var key = e.KeyCode;
        if (key == Keys.Escape && e.Modifiers == Keys.None) { ActiveControl = null; return; }
        if (key is Keys.ControlKey or Keys.ShiftKey or Keys.Menu or Keys.LWin or Keys.RWin) return;   // 修飾キーだけはまだ
        if (e.Modifiers == Keys.None || e.Modifiers == Keys.Shift)
        {
            keyStatus.Text = T("Ctrl か Alt を組み合わせてください (例: Ctrl+Space)", "Include Ctrl or Alt (e.g. Ctrl+Space)");
            keyStatus.ForeColor = Color.Firebrick;
            return;
        }
        var parts = new List<string>();
        if (e.Control) parts.Add("Ctrl");
        if (e.Alt) parts.Add("Alt");
        if (e.Shift) parts.Add("Shift");
        parts.Add(key.ToString());
        SetKey(string.Join("+", parts));
        ActiveControl = null;
    }

    void SetKey(string hotkey)
    {
        if (!launcher.TrySetHotkey(hotkey))
        {
            ShowKeyState();
            keyStatus.Text = T($"{hotkey} はほかのアプリが使っていて登録できませんでした。", $"Could not use {hotkey} (another app is using it).");
            keyStatus.ForeColor = Color.Firebrick;
            return;
        }
        ShowKeyState();
        keyStatus.Text = T($"{hotkey} で呼び出せるようにしました。", $"Toieba now opens with {hotkey}.");
        keyStatus.ForeColor = Color.SeaGreen;
    }

    async Task OnUpdateClick()
    {
        updateBtn.Enabled = false;
        if (found != null)
        {
            updateStatus.Text = T("ダウンロードしています…", "Downloading…");
            var error = await Updater.DownloadAndRunAsync(found);
            updateStatus.Text = error == null ? T("セットアップ画面の「更新する」を押してください。", "Press \"Update\" in the setup window.")
                                              : T("ダウンロードできませんでした: ", "Download failed: ") + error;
            updateBtn.Enabled = true;
            return;
        }
        updateStatus.Text = T("確認しています…", "Checking…");
        found = await Updater.CheckAsync();
        if (found == null) updateStatus.Text = T("最新のバージョンです。", "You're up to date.");
        else
        {
            updateStatus.Text = T($"新しいバージョン v{found.Version.ToString(3)} があります。", $"Version {found.Version.ToString(3)} is available.") +
                                (found.Notes.Length > 0 ? "\n" + found.Notes : "");
            updateBtn.Text = T("今すぐ更新", "Update now");
        }
        updateBtn.Enabled = true;
    }

    public void SetFound(Updater.Info info)
    {
        found = info;
        updateStatus.Text = T($"新しいバージョン v{info.Version.ToString(3)} があります。", $"Version {info.Version.ToString(3)} is available.") + (info.Notes.Length > 0 ? "\n" + info.Notes : "");
        updateBtn.Text = T("今すぐ更新", "Update now");
    }
}
