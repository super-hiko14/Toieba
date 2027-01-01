using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;

namespace Toieba.Ui;

/// <summary>設定の窓の、見た目によらないところ。色合わせ、画面に収める、呼び出しキーの受け取り。</summary>
public abstract class SettingsBase : Window
{
    protected ISettingsHost Host = null!;
    protected SettingsModel Model = null!;

    protected override Type StyleKeyOverride => typeof(Window);

    /// <summary>InitializeComponent の前に呼ぶ。</summary>
    protected void Use(ISettingsHost host)
    {
        Host = host;
        DataContext = Model = new SettingsModel(host);
    }

    /// <summary>InitializeComponent の後に呼ぶ。</summary>
    protected void Ready(Control body)
    {
        ApplyLook();
        ActualThemeVariantChanged += (_, _) => ApplyAccent();
        // 入力中のキーは、どの部品よりも先にここで受け取る
        AddHandler(KeyDownEvent, OnKey, RoutingStrategies.Tunnel);
        AddHandler(KeyUpEvent, (_, e) => { if (Model.Capturing) Held(e.KeyModifiers); }, RoutingStrategies.Tunnel);
        Deactivated += (_, _) => EndCapture();
        Closed += (_, _) => EndCapture();
        // Mac では窓の帯も同じ色にそろえる (丸い 3 つのボタンはそのまま)。中身は帯の分だけ下げる
        if (OperatingSystem.IsMacOS())
        {
            ExtendClientAreaToDecorationsHint = true;
            body.Margin = new Thickness(0, 26, 0, 0);
        }
        Opened += (_, _) => Fit();
        SizeChanged += (_, _) => Fit();
        ScalingChanged += (_, _) => Fit();
    }

    // ===================== 色 =====================
    /// <summary>ページの設定 (ダーク・テーマカラー) が変わったら呼ぶ。</summary>
    public void ApplyLook()
    {
        RequestedThemeVariant = Host.Dark switch { true => ThemeVariant.Dark, false => ThemeVariant.Light, null => ThemeVariant.Default };
        ApplyAccent();
    }

    void ApplyAccent()
    {
        bool dark = ActualThemeVariant == ThemeVariant.Dark;
        var accent = Color.TryParse(Host.Accent, out var c) ? c : Color.Parse("#95af9d");
        Color ink = Color.Parse(dark ? "#ECE9E2" : "#2E2C28"), card = Color.Parse(dark ? "#21201D" : "#FBFAF7");
        // どれもページ (style.css と app.js の applySettings) と同じ割合
        Resources["Accent"] = new SolidColorBrush(accent);
        Resources["AccentInk"] = new SolidColorBrush(Shades.Mix(accent, ink, dark ? .82 : .58));
        Resources["AccentSoft"] = new SolidColorBrush(Plain(accent, card, dark ? .20 : .17));
        Resources["OnAccent"] = new SolidColorBrush(Color.Parse(Luminance(accent) > .3 ? "#2E2C28" : "#FFFFFF"));
        foreach (var r in new[] { 5, 8, 11, 12, 16, 18 }) Resources["R" + r] = new CornerRadius(r * Host.Round);
        Art.SetAccent(Host.Accent);
        LookChanged?.Invoke(this, EventArgs.Empty);
    }
    static Color Plain(Color a, Color b, double t) => Color.FromRgb((byte)Math.Round(a.R * t + b.R * (1 - t)), (byte)Math.Round(a.G * t + b.G * (1 - t)), (byte)Math.Round(a.B * t + b.B * (1 - t)));
    static double Luminance(Color c)
    {
        static double F(byte v) => v / 255.0 is var x && x <= .03928 ? x / 12.92 : Math.Pow((x + .055) / 1.055, 2.4);
        return .2126 * F(c.R) + .7152 * F(c.G) + .0722 * F(c.B);
    }

    /// <summary>明るさか色が変わった。窓の帯の色を合わせるのは本体がする。</summary>
    public event EventHandler? LookChanged;

    // ===================== 大きさ =====================
    /// <summary>小さい画面や拡大率の高い画面では、画面に収まる大きさで止めて中をスクロールさせる。下にはみ出したら上へずらす。</summary>
    void Fit()
    {
        if (Screens.ScreenFromWindow(this) is not { } screen) return;
        double scale = RenderScaling, frame = (FrameSize?.Height ?? ClientSize.Height) - ClientSize.Height;
        var area = screen.WorkingArea;
        MaxHeight = area.Height / scale - frame - 8;
        int over = Position.Y + (int)Math.Ceiling((ClientSize.Height + frame) * scale) - area.Bottom;
        if (over > 0) Position = Position.WithY(Math.Max(area.Y, Position.Y - over));
    }

    // ===================== 呼び出しキー =====================
    /// <summary>キーを決めたあとに、選んでおくもの。</summary>
    protected virtual Control? KeyHome => null;
    /// <summary>聞いている間に、押さえているキーが変わった。</summary>
    protected virtual void Held(KeyModifiers m) { }

    protected void OnKeyRow(object? s, RoutedEventArgs e) { if (Model.Capturing) EndCapture(); else StartCapture(); }
    protected async void OnResetKey(object? s, RoutedEventArgs e) { KeyHome?.Focus(); await SetAsync(Host.DefaultHotkey); }

    void StartCapture()
    {
        Model.KeyProblem = "";
        Host.SuspendHotkey();
        Model.Capturing = true;
        Held(KeyModifiers.None);
    }

    void EndCapture()
    {
        if (Model is not { Capturing: true }) return;
        Model.Capturing = false;
        Model.KeyProblem = "";
        Host.ResumeHotkey();
    }

    void OnKey(object? s, KeyEventArgs e)
    {
        if (!Model.Capturing)
        {
            if (e.Key == Key.Escape) { e.Handled = true; Close(); }
            return;
        }
        e.Handled = true;
        var m = e.KeyModifiers;
        if (e.Key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin or Key.None or Key.CapsLock)
        {
            Held(m | e.Key switch
            {
                Key.LeftCtrl or Key.RightCtrl => KeyModifiers.Control, Key.LeftAlt or Key.RightAlt => KeyModifiers.Alt,
                Key.LeftShift or Key.RightShift => KeyModifiers.Shift, Key.LWin or Key.RWin => KeyModifiers.Meta, _ => KeyModifiers.None,
            });
            return;
        }
        bool ctrl = m.HasFlag(KeyModifiers.Control), alt = m.HasFlag(KeyModifiers.Alt), meta = m.HasFlag(KeyModifiers.Meta), shift = m.HasFlag(KeyModifiers.Shift);
        if (!ctrl && !alt && !meta)
        {
            if (e.Key == Key.Escape) EndCapture(); else Model.NeedsModifier();
            return;
        }
        Take(new KeyCombo(ctrl, alt, shift, meta, e.Key, e.PhysicalKey));
    }

    public bool Capturing => Model.Capturing;

    /// <summary>押されたキーに決める。Windows の Alt+Space のように、窓より先に OS が受け取るキーは本体がここへ渡す。</summary>
    public void Take(KeyCombo combo)
    {
        var key = Host.Describe(combo);
        if (key == null) { Model.NeedsModifier(); return; }
        _ = SetAsync(key);
    }

    async Task SetAsync(string key)
    {
        Model.Capturing = false;
        Model.KeyProblem = "";
        await Model.SetKeyAsync(key);
        Host.ResumeHotkey();   // 使えないキーだったら、前のキーに戻す
    }

    // ===================== そのほか =====================
    public virtual void SetFound(UpdateInfo info) => Model.SetFound(info);
    public void Refresh() => Model.Refresh();
    protected void OnResetUsage(object? s, RoutedEventArgs e) => Model.ResetUsage();
    protected void OnResetHidden(object? s, RoutedEventArgs e) => Model.ResetHidden();
    protected void OnOpen(object? s, RoutedEventArgs e) { if ((s as Control)?.Tag is string t) Host.Open(Enum.Parse<Place>(t)); }
    protected async void OnUpdate(object? s, RoutedEventArgs e) => await Model.UpdateAsync();
    protected void OnPrefixDone(object? s, RoutedEventArgs e) => TakePrefix((TextBox)s!);
    protected void OnPrefixKey(object? s, KeyEventArgs e) { if (e.Key == Key.Enter && s is TextBox t) { e.Handled = true; TakePrefix(t); t.SelectAll(); } }
    void TakePrefix(TextBox t) { Model.Prefix = t.Text ?? ""; t.Text = Model.Prefix; }
}
