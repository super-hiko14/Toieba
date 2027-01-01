using Avalonia.Controls;

namespace Toieba.Ui;

/// <summary>トイエバapp の設定画面。Windows・Mac・Linux で同じ画面を使う。</summary>
public partial class SettingsWindow : SettingsBase
{
    public SettingsWindow() => InitializeComponent();   // XAML の道具用
    public SettingsWindow(ISettingsHost host) { Use(host); InitializeComponent(); Ready(Body); }

    protected override Control? KeyHome => ChangeKey;
}
