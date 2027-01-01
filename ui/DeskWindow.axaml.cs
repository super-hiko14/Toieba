using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace Toieba.Ui;

/// <summary>画面に出す見本の 1 行。</summary>
public sealed record Hit(string Art, string Name, string Where, bool Picked);

/// <summary>小さなパソコンの形をした設定の窓。キーを押すと、上の画面がそのとおりに変わる。</summary>
public partial class DeskWindow : SettingsBase
{
    int example;   // 見せている打ち方 (0 = ふつうの検索)
    KeyModifiers held;

    public DeskWindow() => InitializeComponent();
    public DeskWindow(ISettingsHost host)
    {
        Use(host);
        InitializeComponent();
        Board.Os = host.System;
        Board.Japanese = host.Japanese;
        Ready(Body);
        Model.PropertyChanged += (_, e) =>
        {
            // 変えたことがすぐ画面で見えるように、ふつうの検索に戻す
            if (e.PropertyName is nameof(SettingsModel.Apps) or nameof(SettingsModel.Settings) or nameof(SettingsModel.Folders) or nameof(SettingsModel.Files) or nameof(SettingsModel.Web)
                or nameof(SettingsModel.Count8) or nameof(SettingsModel.Min3)) example = 0;
            Show();
        };
        Show();
    }
    protected override Control? KeyHome => KeyRow;
    protected override void Held(KeyModifiers m) { held = m; Show(); }
    protected override void Colors(Color accent, Color ink, Color card, bool dark)
    {
        void Set(string key, double amount, Color with) => Resources[key] = new SolidColorBrush(Shades.Mix(accent, with, amount));
        Set("Body", dark ? .2 : .42, card);          // 本体
        Set("BodyEdge", dark ? .42 : .82, dark ? card : ink);
        Set("CapEdge", dark ? .12 : .6, dark ? Color.Parse("#0E0D0C") : ink);   // キーの厚み
        Set("Cap", dark ? .14 : .08, dark ? Color.Parse("#34322D") : Color.Parse("#FFFFFF"));
        Set("LitCap", dark ? .9 : .78, dark ? ink : Color.Parse("#2E2C28"));
        Set("LitEdge", dark ? .55 : .5, Color.Parse(dark ? "#171614" : "#2E2C28"));
        Set("OnCap", dark ? .34 : .3, card);
        Set("Lamp", dark ? 1 : .95, ink);
        Resources["LitInk"] = new SolidColorBrush(Color.Parse(dark ? "#171614" : "#FFFFFF"));
    }

    void OnExample(object? s, RoutedEventArgs e) { example = (example + 1) % Model.Ways.Count; Show(); }

    void OnPrefixFocus(object? s, RoutedEventArgs e) { example = 1; Show(); }

    /// <summary>上の画面とキーボードを、いまの設定に合わせる。</summary>
    void Show()
    {
        var m = Model;
        bool ja = Host.Japanese, win = Host.System == System3.Windows;
        var word = ja ? "カメラ" : "cam";
        var way = m.Ways[example];
        string home = win ? @"C:\Users" : "~/Documents";
        Hit F(string art, string name, string where) => new(art, name, where, false);
        Hit[] all =
        [
            F("app", ja ? "カメラ" : "Camera", m.T.Apps), F("gear", ja ? "カメラの設定" : "Camera settings", m.T.SysSettings),
            F("folder", ja ? "カメラロール" : "Camera Roll", m.T.Folders), F("file", ja ? "カメラの説明書.pdf" : "Camera manual.pdf", m.T.Files),
            F("gear", ja ? "カメラを使えるアプリ" : "Camera privacy", m.T.SysSettings), F("folder", ja ? "カメラの箱" : "Camera shop", m.T.Folders),
            F("file", ja ? "カメラ 保証書.jpg" : "Camera warranty.jpg", m.T.Files), F("app", ja ? "カメラの道具箱" : "Camera tools", m.T.Apps),
            F("file", ja ? "カメラ 比べた表.xlsx" : "Camera compare.xlsx", m.T.Files), F("folder", ja ? "カメラ 2026" : "Camera 2026", m.T.Folders), F("gear", ja ? "カメラの明るさ" : "Camera brightness", m.T.SysSettings),
        ];
        bool On(Hit x) => x.Art switch { "app" => m.Apps, "gear" => m.Settings, "folder" => m.Folders, _ => m.Files };
        int count = m.Count3 ? 3 : m.Count8 ? 8 : 5, min = m.Min1 ? 1 : m.Min2 ? 2 : 3;
        IEnumerable<Hit> hits = example switch
        {
            1 => all.Where(x => x.Art == "file"),
            2 => all.Where(x => x.Art is "file" or "folder"),
            3 => new[] { ja ? "ダウンロード" : "Downloads", ja ? "ピクチャ" : "Pictures", ja ? "ビデオ" : "Videos", ja ? "書類" : "Papers" }.Select(x => F("folder", x, m.T.Folders)),
            _ => all.Where(On),
        };
        var list = hits.Take(count).ToList();
        if (example is 0 or 4 or 5 && m.Web) list.Add(F("globe", ja ? "「" + word[..(example == 0 ? min : 3)] + "」をウェブで検索" : "Search the web for “" + word[..(example == 0 ? min : 3)] + "”", ""));
        if (list.Count > 0) list[0] = list[0] with { Picked = true };
        Hits.ItemsSource = list;
        Typed.Text = example switch { 0 => word[..min], 1 => Host.FilePrefix + " " + word, 2 => "path=" + home + " " + word, 3 => "path=" + home, _ => word };
        Does.Text = example == 0 ? "" : way.Does;
        var held3 = new List<string>();
        void Mod(KeyModifiers k, string name) { if (held.HasFlag(k)) held3.Add(KeyNames.Label(name, Host.System)); }
        Mod(KeyModifiers.Control, "ctrl"); Mod(KeyModifiers.Alt, "alt"); Mod(KeyModifiers.Shift, "shift"); Mod(KeyModifiers.Meta, "meta");
        Board.Lit = m.Capturing ? held3 : example >= 4 ? way.Keys : m.Keys;
    }
}
