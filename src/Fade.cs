using System.Diagnostics;

namespace Toieba;

/// <summary>
/// 窓の濃さをなめらかに変える。画面の書き換えに合わせて別のスレッドで進めるので、
/// その間も入力欄はふつうに打てる (窓は最初から前面にあり、薄く見えているだけ)。
/// </summary>
sealed class Fade(Form window)
{
    readonly object gate = new();
    int run;   // いま動いているものの番号。新しく始めるか止めると変わり、前のものはそこで終わる

    /// <summary>この濃さにして待つ (0 = 見えない)。窓を出す前に呼ぶ。</summary>
    public void Hold(byte alpha) { lock (gate) { run++; Native.SetAlpha(window.Handle, alpha); } }

    /// <summary>ふつうの窓に戻す。透かせる印も外すので、動いていないときの窓は 1.3.0 と同じもの。</summary>
    public void Stop() { lock (gate) run++; Native.ClearAlpha(window.Handle); }

    /// <summary>from から to へ。終わったら UI のスレッドで done を呼ぶ (途中で止められたら呼ばない)。</summary>
    public void Start(byte from, byte to, int ms, Action done)
    {
        Hold(from);
        int me = run;
        var hwnd = window.Handle;
        new Thread(() =>
        {
            var clock = Stopwatch.StartNew();
            for (double t = 0; t < 1;)
            {
                double before = clock.Elapsed.TotalMilliseconds;
                Native.WaitFrame();
                if (clock.Elapsed.TotalMilliseconds - before < 2) Thread.Sleep(5);   // 待てない環境で空回りしないように
                t = Math.Min(1, clock.Elapsed.TotalMilliseconds / ms);
                double eased = 1 - (1 - t) * (1 - t);
                lock (gate)
                {
                    if (me != run) return;
                    Native.SetAlpha(hwnd, (byte)Math.Round(from + (to - from) * eased));
                }
            }
            try { window.BeginInvoke(() => { if (me == run) done(); }); } catch (InvalidOperationException) { }   // もう閉じた窓
        }) { IsBackground = true }.Start();
    }
}

/// <summary>
/// 窓が消えるときの残像。本物の窓は前と同じようにすぐ隠して、フォーカスをすぐ元のアプリへ返し (コピーしてすぐ貼れるように)、
/// 同じ場所に置いた「写し」だけを薄くして消す。写しは押せず、フォーカスも取らない。
/// </summary>
sealed class Ghost : Form
{
    static Ghost? current;
    readonly Bitmap picture;
    readonly Color border;
    readonly bool dark;
    readonly Fade fade;

    Ghost(Rectangle at, Bitmap picture, Color border, bool dark)
    {
        (this.picture, this.border, this.dark) = (picture, border, dark);
        fade = new Fade(this);
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        Enabled = false;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Opaque, true);
        Bounds = at;
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= Native.WS_EX_TOOLWINDOW | Native.WS_EX_TOPMOST | Native.WS_EX_NOACTIVATE | Native.WS_EX_TRANSPARENT;
            cp.ClassStyle |= Native.CS_DROPSHADOW;
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Native.RoundCorners(Handle);
        Native.SetFrame(Handle, border, dark);
    }

    protected override void OnPaint(PaintEventArgs e) => e.Graphics.DrawImageUnscaled(picture, 0, 0);

    /// <summary>窓を隠す直前に呼ぶ。写せなければ何も出さない (窓はふつうに消える)。</summary>
    public static void FadeAway(Rectangle at, Color border, bool dark, int ms)
    {
        Clear();
        Bitmap? shot = null;
        try
        {
            shot = new Bitmap(at.Width, at.Height, System.Drawing.Imaging.PixelFormat.Format32bppRgb);
            using (var g = Graphics.FromImage(shot)) g.CopyFromScreen(at.Location, Point.Empty, at.Size);
            var ghost = current = new Ghost(at, shot, border, dark);
            shot = null;
            ghost.fade.Hold(255);   // 透かせる窓にしてから出し、写しを描き終えてから薄くする
            ghost.Show();
            ghost.Bounds = at;
            ghost.Update();
            Native.WaitFrame();   // 写しが画面に出てから本物を隠す (待たないと、枠線だけのコマがはさまることがある)
            ghost.fade.Start(255, 0, ms, () => { if (current == ghost) Clear(); });
        }
        catch (Exception) { shot?.Dispose(); Clear(); }
    }

    /// <summary>残っていればすぐ消す (また呼び出されたとき)。</summary>
    public static void Clear() { var g = current; current = null; g?.Dispose(); }

    protected override void Dispose(bool disposing)
    {
        if (disposing) picture.Dispose();
        base.Dispose(disposing);
    }
}
