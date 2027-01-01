using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Toieba.Ui;

/// <summary>キーボードの絵。<see cref="Lit"/> のキーが光って沈む。</summary>
public sealed class Keyboard : Control
{
    static StyledProperty<IBrush?> B(string n) => AvaloniaProperty.Register<Keyboard, IBrush?>(n);
    public static readonly StyledProperty<IBrush?> FaceProperty = B(nameof(Face)), EdgeProperty = B(nameof(Edge)), InkProperty = B(nameof(Ink)), LitFaceProperty = B(nameof(LitFace)), LitEdgeProperty = B(nameof(LitEdge)), LitInkProperty = B(nameof(LitInk));
    public static readonly StyledProperty<IReadOnlyList<string>> LitProperty = AvaloniaProperty.Register<Keyboard, IReadOnlyList<string>>(nameof(Lit), []);
    public IBrush? Face { get => GetValue(FaceProperty); set => SetValue(FaceProperty, value); }
    public IBrush? Edge { get => GetValue(EdgeProperty); set => SetValue(EdgeProperty, value); }
    public IBrush? Ink { get => GetValue(InkProperty); set => SetValue(InkProperty, value); }
    public IBrush? LitFace { get => GetValue(LitFaceProperty); set => SetValue(LitFaceProperty, value); }
    public IBrush? LitEdge { get => GetValue(LitEdgeProperty); set => SetValue(LitEdgeProperty, value); }
    public IBrush? LitInk { get => GetValue(LitInkProperty); set => SetValue(LitInkProperty, value); }
    public IReadOnlyList<string> Lit { get => GetValue(LitProperty); set => SetValue(LitProperty, value); }
    public System3 Os { get; set; }
    public bool Japanese { get; set; } = true;

    static Keyboard() => AffectsRender<Keyboard>(FaceProperty, EdgeProperty, InkProperty, LitFaceProperty, LitEdgeProperty, LitInkProperty, LitProperty);

    const double U = 34, H = 29, Gap = 4;
    protected override Size MeasureOverride(Size _) => new(15 * U - Gap, 6 * H - Gap + 1);

    IEnumerable<(string Key, double Width)[]> Rows()
    {
        string[] mods = Os switch { System3.Mac => ["⌃", "⌥", "⌘"], System3.Windows => ["Ctrl", "Win", "Alt"], _ => ["Ctrl", "Super", "Alt"] };
        static (string, double)[] Of(string letters) => [.. letters.Split(' ').Select(x => (x, 1.0))];
        yield return [("Esc", 1), .. Enumerable.Range(1, 12).Select(i => ("F" + i, 1.0)), ("Delete", 2)];
        yield return Japanese ? [("半/全", 1), .. Of("1 2 3 4 5 6 7 8 9 0 - ^ \\"), ("Backspace", 1)] : [.. Of("` 1 2 3 4 5 6 7 8 9 0 - ="), ("Backspace", 2)];
        yield return [("Tab", 1.5), .. Of(Japanese ? "Q W E R T Y U I O P @ [" : "Q W E R T Y U I O P [ ]"), (Japanese ? "Enter" : "\\", 1.5)];
        yield return Japanese ? [("英数", 1.75), .. Of("A S D F G H J K L ; : ]"), ("", 1.25)] : [("Caps", 1.75), .. Of("A S D F G H J K L ; '"), ("Enter", 2.25)];
        yield return [(Os == System3.Mac ? "⇧" : "Shift", 2), .. Of("Z X C V B N M , . /"), (Japanese ? "_" : "⇧ ", 1), ("↑", 1), (" ", 1)];
        yield return [(mods[0], 1.25), (mods[1], 1.25), (mods[2], 1.25), ("Space", 6), (mods[2] + " ", 1.25), (mods[0] + " ", 1), ("←", 1), ("↓", 1), ("→", 1)];
    }

    public override void Render(DrawingContext g)
    {
        g.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
        var type = new Typeface(GetValue(TextBlock.FontFamilyProperty), FontStyle.Normal, FontWeight.Medium);
        double y = 0;
        Rect? enterTop = null;
        foreach (var row in Rows())
        {
            double x = 0;
            foreach (var (key, w) in row)
            {
                var r = new Rect(x, y, Math.Round(w * U) - Gap, H - Gap);
                x += Math.Round(w * U);
                // 日本語のキーボードの Enter は、2 段にまたがる
                if (key == "Enter" && Japanese) { enterTop = r; continue; }
                if (key == "" && enterTop is { } top)
                {
                    bool on = Lit.Contains("Enter");
                    double d = on ? 2 : 0;
                    var tall = new Rect(r.X, top.Y, r.Width, r.Bottom - top.Y);
                    PixelBox.Notched(g, (on ? LitEdge : Edge)!, tall.WithY(tall.Y + d).WithHeight(tall.Height - d));
                    PixelBox.Notched(g, (on ? LitEdge : Edge)!, top.WithY(top.Y + d).WithHeight(top.Height - d));
                    PixelBox.Notched(g, (on ? LitFace : Face)!, new Rect(tall.X, tall.Y + d, tall.Width, tall.Height - 3));
                    PixelBox.Notched(g, (on ? LitFace : Face)!, new Rect(top.X, top.Y + d, top.Width, top.Height - 3));
                    Write(g, type, "Enter", new Rect(top.X, top.Y + d, top.Width, top.Height - 3), on);
                    continue;
                }
                bool lit = Lit.Contains(key);
                double down = lit ? 2 : 0;
                PixelBox.Notched(g, (lit ? LitEdge : Edge)!, r.WithY(r.Y + down).WithHeight(r.Height - down));
                var face = new Rect(r.X, r.Y + down, r.Width, r.Height - 3 - (lit ? 1 : 0));
                PixelBox.Notched(g, (lit ? LitFace : Face)!, face);
                Write(g, type, key switch { "Delete" => "Delete", "Backspace" => Japanese ? "BS" : "Backspace", "Space" => lit ? "Space" : "", _ => key.Trim() }, face, lit);
            }
            y += H;
        }
    }

    void Write(DrawingContext g, Typeface type, string s, Rect r, bool lit)
    {
        if (s.Length == 0) return;
        var t = new FormattedText(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, type, s.Length > 2 && r.Width < 34 ? 9.5 : s.Length > 1 ? 10.5 : 12, lit ? LitInk : Ink);
        g.DrawText(t, new Point(Math.Round(r.X + (r.Width - t.Width) / 2), Math.Round(r.Y + (r.Height - t.Height) / 2)));
    }
}
