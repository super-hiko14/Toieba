using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace Toieba.Ui;

/// <summary>入力欄で使っているのと同じドット絵 (ページの art.js から書き出した art.txt)。テーマカラーで色が変わる。</summary>
public sealed class Art : Control
{
    public static readonly StyledProperty<string> NameOfArtProperty = AvaloniaProperty.Register<Art, string>(nameof(NameOfArt), "");
    public string NameOfArt { get => GetValue(NameOfArtProperty); set => SetValue(NameOfArtProperty, value); }

    /// <summary>何倍で見せるか (1 = 32×24)。</summary>
    public static readonly StyledProperty<double> ZoomedProperty = AvaloniaProperty.Register<Art, double>(nameof(Zoomed), 1);
    public double Zoomed { get => GetValue(ZoomedProperty); set => SetValue(ZoomedProperty, value); }
    /// <summary>色を抜いて、形だけにする (使わないもの)。</summary>
    public static readonly StyledProperty<bool> FadedProperty = AvaloniaProperty.Register<Art, bool>(nameof(Faded));
    public bool Faded { get => GetValue(FadedProperty); set => SetValue(FadedProperty, value); }

    const int W = 32, H = 24, Zoom = 8;
    static readonly Lazy<Dictionary<string, string>> Lines = new(() =>
    {
        using var r = new StreamReader(AssetLoader.Open(new Uri("avares://Toieba.Ui/Assets/art.txt")));
        return r.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => l.Split('|')).ToDictionary(a => a[0], a => a[1]);
    });
    static readonly Dictionary<string, WriteableBitmap> Cache = [];
    static Dictionary<string, Color> inks = Shades.Of("#95af9d");
    static string accent = "#95af9d";

    public static void SetAccent(string hex)
    {
        if (hex == accent) return;
        accent = hex;
        inks = Shades.Of(hex);
        Cache.Clear();
    }

    static Art() { AffectsRender<Art>(NameOfArtProperty, FadedProperty); AffectsMeasure<Art>(ZoomedProperty); }
    protected override Size MeasureOverride(Size availableSize) => new(W * Zoomed, H * Zoomed);

    public override void Render(DrawingContext g)
    {
        if (Get(NameOfArt, Faded) is not { } bmp) return;
        // 1 ドットを画面の点にそろえる。1.5 倍などのきりの悪い大きさでは、大きく描いたものをなめらかに縮める
        double s = (TopLevel.GetTopLevel(this)?.RenderScaling ?? 1) * Zoomed;
        var mode = Math.Abs(s - Math.Round(s)) < .01 ? BitmapInterpolationMode.None : BitmapInterpolationMode.HighQuality;
        using (g.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = mode }))
            g.DrawImage(bmp, new Rect(0, 0, W * Zoom, H * Zoom), new Rect(0, 0, W * Zoomed, H * Zoomed));
    }

    static unsafe WriteableBitmap? Get(string name, bool faded)
    {
        if (Cache.TryGetValue(name + faded, out var hit)) return hit;
        if (!Lines.Value.TryGetValue(name, out var line)) return null;
        var px = new uint[W * H];
        foreach (var r in line.Split(';'))
        {
            var a = r.Split(',');
            var c = a[0][0] == '#' ? Color.Parse(a[0]) : inks[a[0]];
            if (faded)   // 明るさの差だけを残した、うすい灰色
            {
                byte v = (byte)(150 + (c.R * 3 + c.G * 6 + c.B) / 10 * 60 / 255);
                c = Color.FromRgb(v, (byte)(v - 3), (byte)(v - 9));
            }
            int x = int.Parse(a[1]), y = int.Parse(a[2]), w = int.Parse(a[3]), h = int.Parse(a[4]);
            for (int j = y; j < Math.Min(y + h, H); j++)
                for (int i = x; i < Math.Min(x + w, W); i++) px[j * W + i] = c.ToUInt32();
        }
        var bmp = new WriteableBitmap(new PixelSize(W * Zoom, H * Zoom), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);
        using (var f = bmp.Lock())
            for (int y = 0; y < H * Zoom; y++)
            {
                var row = (uint*)((byte*)f.Address + y * f.RowBytes);
                for (int x = 0; x < W * Zoom; x++) row[x] = px[y / Zoom * W + x / Zoom];
            }
        return Cache[name + faded] = bmp;
    }
}

/// <summary>テーマカラーから、絵の影や明るい面の色を作る (ページの art.js の shades と同じ計算)。</summary>
public static class Shades
{
    static readonly Dictionary<string, string> Base = new()
    {
        ["g"] = "#95af9d", ["gd"] = "#728b7b", ["gl"] = "#bccfc2", ["k"] = "#38443c", ["q"] = "#cf8166", ["qd"] = "#a9624b", ["ql"] = "#e3a58f",
        ["s"] = "#dcb865", ["t"] = "#cf8166", ["td"] = "#a9624b", ["tl"] = "#e3a58f",
    };

    static double Lin(double v) => (v /= 255) <= .04045 ? v / 12.92 : Math.Pow((v + .055) / 1.055, 2.4);
    static double Gam(double v) => v <= .0031308 ? v * 12.92 : 1.055 * Math.Pow(v, 1 / 2.4) - .055;

    public static (double L, double A, double B) ToLab(Color c)
    {
        double r = Lin(c.R), g = Lin(c.G), b = Lin(c.B);
        double l = Math.Cbrt(.4122214708 * r + .5363325363 * g + .0514459929 * b), m = Math.Cbrt(.2119034982 * r + .6806995451 * g + .1073969566 * b), s = Math.Cbrt(.0883024619 * r + .2817188376 * g + .6299787005 * b);
        return (.2104542553 * l + .793617785 * m - .0040720468 * s, 1.9779984951 * l - 2.428592205 * m + .4505937099 * s, .0259040371 * l + .7827717662 * m - .808675766 * s);
    }

    public static Color FromLab(double L, double a, double b)
    {
        for (int i = 0; ; i++, a *= .94, b *= .94)
        {
            double l = Math.Pow(L + .3963377774 * a + .2158037573 * b, 3), m = Math.Pow(L - .1055613458 * a - .0638541728 * b, 3), s = Math.Pow(L - .0894841775 * a - 1.291485548 * b, 3);
            double[] c = [4.0767416621 * l - 3.3077115913 * m + .2309699292 * s, -1.2684380046 * l + 2.6097574011 * m - .3413193965 * s, -.0041960863 * l - .7034186147 * m + 1.707614701 * s];
            if (i <= 80 && !c.All(v => v > -.002 && v < 1.002)) continue;
            byte To(double v) => (byte)Math.Round(Math.Clamp(Gam(Math.Max(0, v)), 0, 1) * 255);
            return Color.FromRgb(To(c[0]), To(c[1]), To(c[2]));
        }
    }

    static double Gap(Color x, Color y)
    {
        var (a, b) = (ToLab(x), ToLab(y));
        return Math.Sqrt(Math.Pow(a.L - b.L, 2) + Math.Pow(a.A - b.A, 2) + Math.Pow(a.B - b.B, 2));
    }

    public static Dictionary<string, Color> Of(string hex)
    {
        var o = Base.ToDictionary(p => p.Key, p => Color.Parse(p.Value));
        if (!Color.TryParse(hex, out var c) || c == o["g"]) return o;
        var (l, a, b) = ToLab(c);
        double L = Math.Clamp(l, .54, .82), len = Math.Sqrt(a * a + b * b), n = Math.Min(1, .03 / (len == 0 ? 1 : len));
        var green = (o["g"], o["gd"], o["gl"]);
        o["g"] = L == l ? c : FromLab(L, a, b);
        o["gd"] = FromLab(L - .117, a * .95, b * .95);
        o["gl"] = FromLab(L + .107 * (L > .729 ? (.93 - L) / .201 : 1), a * .7, b * .7);
        o["k"] = FromLab(Math.Min(.373, L - .237), a * n, b * n);
        var q = ToLab(o["q"]);
        double turn = Math.Abs(Math.Atan2(a * q.B - b * q.A, a * q.A + b * q.B)) * 57.3;
        if (Gap(o["g"], o["q"]) < .09 || (len > .06 && turn < 40)) (o["q"], o["qd"], o["ql"]) = green;
        if (Gap(o["g"], o["s"]) < .09) o["s"] = Color.Parse("#fbfaf7");
        (o["t"], o["td"], o["tl"]) = (o["g"], o["gd"], o["gl"]);
        return o;
    }

    /// <summary>2 つの色を OKLab で混ぜる (CSS の color-mix と同じ)。</summary>
    public static Color Mix(Color x, Color y, double share)
    {
        var (a, b) = (ToLab(x), ToLab(y));
        return FromLab(a.L * share + b.L * (1 - share), a.A * share + b.A * (1 - share), a.B * share + b.B * (1 - share));
    }
}
