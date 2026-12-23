using System.Runtime.InteropServices;

namespace Toieba;

/// <summary>Win32 の呼び出し (グローバルホットキー、角丸、モニターの拡大率)。</summary>
static class Native
{
    public const int WM_HOTKEY = 0x0312;
    public const int WS_EX_TOOLWINDOW = 0x00000080;
    public const int CS_DROPSHADOW = 0x00020000;
    public const uint MOD_ALT = 0x1, MOD_CONTROL = 0x2, MOD_SHIFT = 0x4, MOD_WIN = 0x8, MOD_NOREPEAT = 0x4000;

    const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20, DWMWA_WINDOW_CORNER_PREFERENCE = 33, DWMWA_BORDER_COLOR = 34, DWMWA_CAPTION_COLOR = 35, DWMWA_TEXT_COLOR = 36;
    const int DWMWCP_ROUND = 2;

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    [DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr hWnd, IntPtr processId);

    [DllImport("kernel32.dll")]
    static extern uint GetCurrentThreadId();

    [DllImport("user32.dll")]
    static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool attach);

    [DllImport("user32.dll")]
    static extern bool BringWindowToTop(IntPtr hWnd);

    /// <summary>
    /// 呼び出したウィンドウに確実にキー入力が入るよう、前面に出す。
    /// (トレイや二重起動から開いたときは SetForegroundWindow だけだと断られることがある)
    /// </summary>
    public static void BringToFront(IntPtr hwnd)
    {
        if (SetForegroundWindow(hwnd) && GetForegroundWindow() == hwnd) return;
        uint me = GetCurrentThreadId(), other = GetWindowThreadProcessId(GetForegroundWindow(), IntPtr.Zero);
        if (other == 0 || other == me) return;
        AttachThreadInput(me, other, true);
        BringWindowToTop(hwnd);
        SetForegroundWindow(hwnd);
        AttachThreadInput(me, other, false);
    }

    /// <summary>
    /// クリップボードに文字を入れる。secret (パスワードなど) のときは、クリップボード履歴 (Win+V) と
    /// ほかの PC との同期に残さないよう印をつける。入れられなければ false。
    /// </summary>
    public static bool CopyText(string text, bool secret)
    {
        try
        {
            Clipboard.SetDataObject(TextData(text, secret), true, 10, 50);   // ほかのアプリが使っている間は少し待って試し直す
            return true;
        }
        catch (Exception) { return false; }
    }

    internal static DataObject TextData(string text, bool secret)
    {
        var data = new DataObject();
        data.SetText(text, TextDataFormat.UnicodeText);
        if (secret)
            foreach (var mark in new[] { "ExcludeClipboardContentFromMonitorProcessing", "CanIncludeInClipboardHistory", "CanUploadToCloudClipboard" })
                data.SetData(mark, false, new MemoryStream([0, 0, 0, 0]));   // 0 = 残さない・送らない
        return data;
    }

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    [DllImport("user32.dll")]
    static extern IntPtr MonitorFromPoint(Point pt, uint flags);

    [DllImport("shcore.dll")]
    static extern int GetDpiForMonitor(IntPtr monitor, int dpiType, out uint dpiX, out uint dpiY);

    /// <summary>Windows 11 の角丸にする (10 では何も起きない)。</summary>
    public static void RoundCorners(IntPtr hwnd)
    {
        int v = DWMWCP_ROUND;
        DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref v, sizeof(int));
    }

    /// <summary>枠線の色と、ダーク用の影にするかどうか。</summary>
    public static void SetFrame(IntPtr hwnd, Color border, bool dark)
    {
        int colorRef = border.R | (border.G << 8) | (border.B << 16);
        DwmSetWindowAttribute(hwnd, DWMWA_BORDER_COLOR, ref colorRef, sizeof(int));
        int d = dark ? 1 : 0;
        DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref d, sizeof(int));
    }

    /// <summary>タイトルバーの地の色と文字の色 (Windows 11。10 では何も起きない)。</summary>
    public static void SetCaption(IntPtr hwnd, Color caption, Color text)
    {
        int c = caption.R | (caption.G << 8) | (caption.B << 16), t = text.R | (text.G << 8) | (text.B << 16);
        DwmSetWindowAttribute(hwnd, DWMWA_CAPTION_COLOR, ref c, sizeof(int));
        DwmSetWindowAttribute(hwnd, DWMWA_TEXT_COLOR, ref t, sizeof(int));
    }

    /// <summary>その画面の拡大率 (100% = 1.0)。</summary>
    public static float ScaleOf(Screen screen)
    {
        try
        {
            var center = new Point(screen.Bounds.Left + screen.Bounds.Width / 2, screen.Bounds.Top + screen.Bounds.Height / 2);
            if (GetDpiForMonitor(MonitorFromPoint(center, 2), 0, out uint dpi, out _) == 0 && dpi > 0) return dpi / 96f;
        }
        catch (Exception) { }
        return 1f;
    }
}
