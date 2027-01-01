using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Toieba.Ui;

/// <summary>角が 1 段欠けた、ドット絵の箱。下に厚みを持たせると、押せるキーに見える。</summary>
public sealed class PixelBox : Decorator
{
    public static readonly StyledProperty<IBrush?> FillProperty = AvaloniaProperty.Register<PixelBox, IBrush?>(nameof(Fill));
    public static readonly StyledProperty<IBrush?> EdgeProperty = AvaloniaProperty.Register<PixelBox, IBrush?>(nameof(Edge));
    public static readonly StyledProperty<double> DepthProperty = AvaloniaProperty.Register<PixelBox, double>(nameof(Depth));
    public static readonly StyledProperty<double> SunkProperty = AvaloniaProperty.Register<PixelBox, double>(nameof(Sunk));
    /// <summary>面の色。</summary>
    public IBrush? Fill { get => GetValue(FillProperty); set => SetValue(FillProperty, value); }
    /// <summary>ふちと厚みの色。</summary>
    public IBrush? Edge { get => GetValue(EdgeProperty); set => SetValue(EdgeProperty, value); }
    /// <summary>下の厚み。</summary>
    public double Depth { get => GetValue(DepthProperty); set => SetValue(DepthProperty, value); }
    /// <summary>押されて沈んでいる分。</summary>
    public double Sunk { get => GetValue(SunkProperty); set => SetValue(SunkProperty, value); }
    const double U = 2;   // 1 ドット

    static PixelBox()
    {
        AffectsRender<PixelBox>(FillProperty, EdgeProperty, DepthProperty, SunkProperty);
        AffectsArrange<PixelBox>(DepthProperty, SunkProperty);
        AffectsMeasure<PixelBox>(DepthProperty);
    }

    Thickness In => new(U, U, U, U + Depth);
    protected override Size MeasureOverride(Size s) { Child?.Measure(s.Deflate(In + Padding)); return (Child?.DesiredSize ?? default).Inflate(In + Padding); }
    protected override Size ArrangeOverride(Size s) { Child?.Arrange(new Rect(s).Deflate(In + Padding).Translate(new Vector(0, Sunk))); return s; }

    public static void Notched(DrawingContext g, IBrush b, Rect r)
    {
        g.FillRectangle(b, new Rect(r.X + U, r.Y, r.Width - U * 2, r.Height));
        g.FillRectangle(b, new Rect(r.X, r.Y + U, U, r.Height - U * 2));
        g.FillRectangle(b, new Rect(r.Right - U, r.Y + U, U, r.Height - U * 2));
    }

    public override void Render(DrawingContext g)
    {
        var all = new Rect(0, Sunk, Bounds.Width, Bounds.Height - Sunk);
        if (Edge is { } e) Notched(g, e, all);
        if (Fill is { } f) Notched(g, f, new Rect(U, U + Sunk, Bounds.Width - U * 2, Bounds.Height - U * 2 - Depth));
    }
}
