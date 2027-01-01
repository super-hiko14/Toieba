using Avalonia.Controls;
using Avalonia.Media;

namespace Toieba.Ui;

/// <summary>トイエバapp の設定画面。Windows・Mac・Linux で同じ画面を使う。</summary>
public partial class SettingsWindow : SettingsBase
{
    public SettingsWindow() => InitializeComponent();   // XAML の道具用
    public SettingsWindow(ISettingsHost host) { Use(host); InitializeComponent(); Ready(Body); }

    protected override Control? KeyHome => ChangeKey;

    protected override void Colors(Color accent, Color ink, Color card, bool dark)
    {
        void Set(string key, double amount, Color with) => Resources[key] = new SolidColorBrush(Shades.Mix(accent, with, amount));
        Color black = Color.Parse("#171614"), deep = Color.Parse("#2E2C28"), white = Color.Parse("#FFFFFF");
        Set("Body", dark ? .2 : .42, card);                                   // 上の帯
        Set("CapEdge", dark ? .14 : .6, dark ? Color.Parse("#625E54") : ink); // キーの厚み
        Resources["OffInk"] = new SolidColorBrush(Color.Parse(dark ? "#8F897C" : "#A8A398"));
        Set("Cap", dark ? .14 : .05, dark ? Color.Parse("#34322D") : white);
        Set("LitCap", dark ? .9 : .78, dark ? ink : deep);
        Set("LitEdge", dark ? .55 : .5, dark ? black : deep);
        Resources["LitInk"] = new SolidColorBrush(dark ? black : white);
    }
}
