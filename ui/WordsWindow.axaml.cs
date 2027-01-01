using Avalonia.Controls;

namespace Toieba.Ui;

/// <summary>設定が文章になっている窓。囲まれた言葉を押すと、そこが変わる。</summary>
public partial class WordsWindow : SettingsBase
{
    public WordsWindow() => InitializeComponent();
    public WordsWindow(ISettingsHost host) { Use(host); InitializeComponent(); Ready(Body); }
    protected override Control? KeyHome => KeyRow;
}
