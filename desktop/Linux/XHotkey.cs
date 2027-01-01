using System.Runtime.InteropServices;
using Avalonia.Threading;

namespace Toieba.Linux;

/// <summary>呼び出しキー (X11)。自分用のつなぎ口を別に開いて、うしろのスレッドで待つ。</summary>
sealed unsafe partial class XHotkey : IHotkey
{
    const string X = "libX11.so.6";
    [LibraryImport(X)] private static partial nint XOpenDisplay(nint name);
    [LibraryImport(X)] private static partial nint XDefaultRootWindow(nint d);
    [LibraryImport(X)] private static partial int XGrabKey(nint d, int code, uint mods, nint win, int owner, int pointer, int keyboard);
    [LibraryImport(X)] private static partial int XUngrabKey(nint d, int code, uint mods, nint win);
    [LibraryImport(X)] private static partial int XSync(nint d, int discard);
    [LibraryImport(X)] private static partial int XPending(nint d);
    [LibraryImport(X)] private static partial int XNextEvent(nint d, byte* e);
    [LibraryImport(X)] private static partial int XConnectionNumber(nint d);
    [LibraryImport(X)] private static partial nint XSetErrorHandler(nint h);
    [LibraryImport(X)] private static partial int XCloseDisplay(nint d);
    [LibraryImport("libc.so.6")] private static partial int poll(long* fds, nuint n, int timeout);

    public event Action? Pressed;
    readonly nint display = XOpenDisplay(0);
    readonly Lock gate = new();
    (int Code, uint Mods)? grabbed;
    volatile bool closed;
    static volatile bool failed;

    // CapsLock (2) と NumLock (16) がついていても効くように、その組み合わせも全部もらう
    static readonly uint[] Locks = [0, 2, 16, 18];

    public XHotkey()
    {
        if (display != 0) new Thread(Wait) { IsBackground = true, Name = "Toieba hotkey" }.Start();
    }

    public Task<string?> RegisterAsync(string hotkey)
    {
        if (display == 0 || KeyCodes.Read(hotkey) is not { } k) return Task.FromResult<string?>(null);
        uint mods = (k.Mods.HasFlag(KeyCodes.Mods.Shift) ? 1u : 0) | (k.Mods.HasFlag(KeyCodes.Mods.Ctrl) ? 4u : 0) | (k.Mods.HasFlag(KeyCodes.Mods.Alt) ? 8u : 0) | (k.Mods.HasFlag(KeyCodes.Mods.Meta) ? 64u : 0);
        Unregister();
        lock (gate)
        {
            // ほかのアプリが使っているキーだと、X はあとからエラーを知らせてくる。その間だけ自分で受ける
            XSync(display, 0);
            failed = false;
            var old = XSetErrorHandler((nint)(delegate* unmanaged<nint, nint, int>)&OnError);
            foreach (var l in Locks) XGrabKey(display, k.Code, mods | l, XDefaultRootWindow(display), 1, 1, 1);
            XSync(display, 0);
            XSetErrorHandler(old);
            grabbed = (k.Code, mods);
        }
        if (failed) { Unregister(); return Task.FromResult<string?>(null); }
        return Task.FromResult<string?>(hotkey);
    }
    [UnmanagedCallersOnly] static int OnError(nint d, nint e) { failed = true; return 0; }
    [UnmanagedCallersOnly] static int Ignore(nint d, nint e) => 0;

    public void Unregister()
    {
        lock (gate)
        {
            if (display == 0 || grabbed is not { } g) return;
            var old = XSetErrorHandler((nint)(delegate* unmanaged<nint, nint, int>)&Ignore);
            foreach (var l in Locks) XUngrabKey(display, g.Code, g.Mods | l, XDefaultRootWindow(display));
            XSync(display, 0);
            XSetErrorHandler(old);
            grabbed = null;
        }
    }

    void Wait()
    {
        var e = stackalloc byte[192];
        long fd = (uint)XConnectionNumber(display) | 1L << 32;   // { fd, events = POLLIN }
        while (!closed)
        {
            long f = fd;
            poll(&f, 1, 500);
            while (!closed)
            {
                lock (gate)
                {
                    if (XPending(display) == 0) break;
                    XNextEvent(display, e);
                }
                if (*(int*)e == 2) Dispatcher.UIThread.Post(() => Pressed?.Invoke());   // KeyPress
            }
        }
    }

    public void Dispose() { Unregister(); closed = true; }
}
