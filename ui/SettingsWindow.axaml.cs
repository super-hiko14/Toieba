using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;

namespace Toieba.Ui;

/// <summary>トイエバapp の設定画面。Windows・Mac・Linux で同じ画面を使う。</summary>
public partial class SettingsWindow : Window
{
    public static readonly IValueConverter Is = new FuncValueConverter<int, object?, bool>((v, p) => p is string s && int.Parse(s) == v);

    readonly ISettingsHost host = null!;
    readonly SettingsModel model = null!;

    public SettingsWindow() => InitializeComponent();   // XAML の道具用

    public SettingsWindow(ISettingsHost host)
    {
        this.host = host;
        model = new SettingsModel(host);
        DataContext = model;
        InitializeComponent();
        ApplyLook();
        ActualThemeVariantChanged += (_, _) => ApplyAccent();
        // 入力中のキーは、どの部品よりも先にここで受け取る
        AddHandler(KeyDownEvent, OnKey, RoutingStrategies.Tunnel);
        Deactivated += (_, _) => EndCapture();
        Closed += (_, _) => EndCapture();
    }

    /// <summary>ページの設定 (ダーク・テーマカラー) が変わったら呼ぶ。</summary>
    public void ApplyLook()
    {
        RequestedThemeVariant = host.Dark switch { true => ThemeVariant.Dark, false => ThemeVariant.Light, null => ThemeVariant.Default };
        ApplyAccent();
    }

    void ApplyAccent()
    {
        bool dark = ActualThemeVariant == ThemeVariant.Dark;
        var accent = Color.TryParse(host.Accent, out var c) ? c : Color.Parse("#95af9d");
        Color ink = Color.Parse(dark ? "#ECE9E2" : "#2E2C28"), card = Color.Parse(dark ? "#21201D" : "#FDFCFA");
        Resources["Accent"] = new SolidColorBrush(accent);
        Resources["On"] = new SolidColorBrush(Shades.Mix(accent, ink, dark ? .9 : .8));
        Resources["AccentInk"] = new SolidColorBrush(Shades.Mix(accent, ink, dark ? .82 : .58));   // ページの --accent-ink と同じ割合
        Resources["Tile"] = new SolidColorBrush(Shades.Mix(accent, card, dark ? .2 : .26));
        Resources["AccentSoft"] = new SolidColorBrush(Shades.Mix(accent, card, dark ? .3 : .28));
        Art.SetAccent(host.Accent);
    }

    public void SetFound(UpdateInfo info) { model.SetFound(info); ShowTab(3); }
    public void ShowTab(int i) => Tabs.SelectedIndex = i;
    public void Refresh() => model.Refresh();

    // ===================== 呼び出しキー =====================
    void OnKeyRow(object? s, RoutedEventArgs e) { if (model.Capturing) EndCapture(); else StartCapture(); }
    void OnResetKey(object? s, RoutedEventArgs e) { EndCapture(); model.SetKey(host.DefaultHotkey); KeyRow.Focus(); }

    void StartCapture()
    {
        model.KeyProblem = "";
        host.SuspendHotkey();
        model.Capturing = true;
    }

    void EndCapture()
    {
        if (model is not { Capturing: true }) return;
        model.Capturing = false;
        model.KeyProblem = "";
        host.ResumeHotkey();
    }

    void OnKey(object? s, KeyEventArgs e)
    {
        if (!model.Capturing)
        {
            if (e.Key == Key.Escape) { e.Handled = true; Close(); }
            return;
        }
        e.Handled = true;
        if (e.Key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin or Key.None or Key.CapsLock) return;
        var m = e.KeyModifiers;
        bool ctrl = m.HasFlag(KeyModifiers.Control), alt = m.HasFlag(KeyModifiers.Alt), meta = m.HasFlag(KeyModifiers.Meta), shift = m.HasFlag(KeyModifiers.Shift);
        if (!ctrl && !alt && !meta)
        {
            if (e.Key == Key.Escape) EndCapture(); else model.NeedsModifier();
            return;
        }
        var key = host.Describe(new KeyCombo(ctrl, alt, shift, meta, e.Key, e.PhysicalKey));
        if (key == null) { model.NeedsModifier(); return; }
        EndCapture();
        model.SetKey(key);
    }

    // ===================== そのほか =====================
    void OnPrefixDone(object? s, RoutedEventArgs e) => Take();
    void OnPrefixKey(object? s, KeyEventArgs e) { if (e.Key == Key.Enter) { e.Handled = true; Take(); Prefix.SelectAll(); } }
    void Take() { model.Prefix = Prefix.Text ?? ""; Prefix.Text = model.Prefix; }

    void OnResetUsage(object? s, RoutedEventArgs e) => model.ResetUsage();
    void OnResetHidden(object? s, RoutedEventArgs e) => model.ResetHidden();
    void OnOpen(object? s, RoutedEventArgs e) { if ((s as Control)?.Tag is string t) host.Open(Enum.Parse<Place>(t)); }
    async void OnUpdate(object? s, RoutedEventArgs e) => await model.UpdateAsync();
}
