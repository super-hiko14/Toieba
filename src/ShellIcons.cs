using System.Collections.Concurrent;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Toieba;

/// <summary>
/// アプリやファイルのアイコンを、エクスプローラーと同じ見た目で PNG (data URL) にする。
/// シェルの COM を使うので、STA のスレッド (<see cref="StaWorker"/>) から呼ぶ。
/// </summary>
static class ShellIcons
{
    const int Size = 32;
    const int SIIGBF_BIGGERSIZEOK = 0x1, SIIGBF_ICONONLY = 0x4;

    static readonly ConcurrentDictionary<string, string?> cache = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>パスや shell:AppsFolder\… のアイコン。取れなければ null。cacheKey が同じものは 2 回目から使い回す。</summary>
    public static string? Get(string parsingName, string? cacheKey = null)
    {
        var key = cacheKey ?? parsingName;
        if (cache.TryGetValue(key, out var hit)) return hit;
        string? url = null;
        try { url = Load(parsingName); } catch (Exception) { }
        if (cache.Count > 2000) cache.Clear();
        cache[key] = url;
        return url;
    }

    /// <summary>ファイルのアイコンは種類 (拡張子) ごとに同じなので、使い回せるものはそうする。</summary>
    public static string KeyForFile(string path, bool isDir)
    {
        if (isDir) return path;
        var ext = Path.GetExtension(path).ToLowerInvariant();
        return ext is "" or ".exe" or ".lnk" or ".ico" or ".url" or ".appref-ms" or ".msc" or ".cpl" ? path : "ext:" + ext;
    }

    static string? Load(string parsingName)
    {
        var iid = typeof(IShellItemImageFactory).GUID;
        if (SHCreateItemFromParsingName(parsingName, IntPtr.Zero, ref iid, out var factory) != 0 || factory == null) return null;
        try
        {
            if (factory.GetImage(new SIZE { cx = Size, cy = Size }, SIIGBF_ICONONLY | SIIGBF_BIGGERSIZEOK, out var hbm) != 0 || hbm == IntPtr.Zero) return null;
            try
            {
                using var bmp = ToBitmap(hbm);
                if (bmp == null) return null;
                using var ms = new MemoryStream();
                bmp.Save(ms, ImageFormat.Png);
                return "data:image/png;base64," + Convert.ToBase64String(ms.ToArray());
            }
            finally { DeleteObject(hbm); }
        }
        finally { Marshal.ReleaseComObject(factory); }
    }

    /// <summary>
    /// HBITMAP を透明度つきのまま Bitmap にする (Image.FromHbitmap は透明度を捨ててしまう)。
    /// シェルがくれるのは 32bit の DIB セクション。行は下から上の順に並んでいる。
    /// </summary>
    static Bitmap? ToBitmap(IntPtr hbm)
    {
        if (GetObject(hbm, Marshal.SizeOf<BITMAP>(), out var bm) == 0 || bm.bmBits == IntPtr.Zero || bm.bmBitsPixel != 32) return null;
        int w = bm.bmWidth, h = bm.bmHeight, stride = bm.bmWidthBytes;
        var px = new byte[stride * h];
        Marshal.Copy(bm.bmBits, px, 0, px.Length);

        // 透明度がまったく入っていない (全部 0) 古い形式のアイコンは、不透明として扱う
        bool anyAlpha = false;
        for (int i = 3; i < px.Length; i += 4) if (px[i] != 0) { anyAlpha = true; break; }

        var bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
        var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
        try
        {
            var row = new byte[w * 4];
            for (int y = 0; y < h; y++)
            {
                Buffer.BlockCopy(px, (h - 1 - y) * stride, row, 0, row.Length);   // 下から上 → 上から下
                if (!anyAlpha) for (int i = 3; i < row.Length; i += 4) row[i] = 255;
                Marshal.Copy(row, 0, data.Scan0 + y * data.Stride, row.Length);
            }
        }
        finally { bmp.UnlockBits(data); }
        return bmp;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct SIZE { public int cx, cy; }

    [StructLayout(LayoutKind.Sequential)]
    struct BITMAP
    {
        public int bmType, bmWidth, bmHeight, bmWidthBytes;
        public ushort bmPlanes, bmBitsPixel;
        public IntPtr bmBits;
    }

    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItemImageFactory
    {
        [PreserveSig] int GetImage(SIZE size, int flags, out IntPtr phbm);
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    static extern int SHCreateItemFromParsingName(string path, IntPtr pbc, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory? ppv);

    [DllImport("gdi32.dll")]
    static extern int GetObject(IntPtr h, int size, out BITMAP bm);

    [DllImport("gdi32.dll")]
    static extern bool DeleteObject(IntPtr h);
}

/// <summary>シェルの COM はこのスレッド (STA) でまとめて呼ぶ。画面のスレッドを止めないため。</summary>
sealed class StaWorker : IDisposable
{
    readonly BlockingCollection<Action> queue = new();

    public StaWorker()
    {
        var t = new Thread(() => { foreach (var a in queue.GetConsumingEnumerable()) { try { a(); } catch (Exception) { } } })
        { IsBackground = true, Name = "Toieba shell" };
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
    }

    public Task<T> Run<T>(Func<T> f)
    {
        var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            queue.Add(() =>
            {
                try { tcs.SetResult(f()); }
                catch (Exception e) { tcs.SetException(e); }
            });
        }
        catch (InvalidOperationException e) { tcs.SetException(e); }   // 終了処理のあと
        return tcs.Task;
    }

    public void Dispose() => queue.CompleteAdding();
}
