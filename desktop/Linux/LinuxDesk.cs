using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Avalonia.Threading;
using static Toieba.Linux.Gtk;

namespace Toieba.Linux;

/// <summary>Linux でのやり方。</summary>
sealed unsafe class LinuxDesk : IDesk
{
    public static bool Wayland => Environment.GetEnvironmentVariable("WAYLAND_DISPLAY") is { Length: > 0 } || Environment.GetEnvironmentVariable("XDG_SESSION_TYPE") == "wayland";

    public static void Prepare()
    {
        if (!NativeLibrary.TryLoad("libwebkit2gtk-4.1.so.0", out _)) { Missing(); Environment.Exit(1); }
        // Wayland では、アプリが自分の窓の場所を決められない。X11 のしくみ (XWayland) で出して、いつも画面の上のほうに出るようにする
        if (Environment.GetEnvironmentVariable("DISPLAY") is { Length: > 0 }) setenv("GDK_BACKEND", "x11", 1);
        gtk_init_check(0, 0);
    }

    /// <summary>ページを出す部品がない。入れ方を知らせる (展開して使う形のときだけ起きる。deb と rpm なら一緒に入る)。</summary>
    static void Missing()
    {
        var text = (Product.Japanese ? "WebKitGTK 4.1 が見つかりません。先に入れてください。" : "WebKitGTK 4.1 was not found. Please install it first.") +
            "\n\nUbuntu / Debian / Mint: sudo apt install libwebkit2gtk-4.1-0\nFedora: sudo dnf install webkit2gtk4.1\nArch: sudo pacman -S webkit2gtk-4.1";
        Console.Error.WriteLine(text);
        foreach (var (file, args) in new (string, string[])[] { ("zenity", ["--error", "--no-markup", "--title", Product.Name, "--text", text]), ("kdialog", ["--title", Product.Name, "--error", text]), ("notify-send", [Product.Name, text]) })
            try { Process.Start(file, args).Dispose(); return; } catch (Exception) { }
    }

    public IBox NewBox(Uri page) => new GtkBox(page);
    public IHotkey NewHotkey() => Wayland ? new PortalHotkey() : new XHotkey();

    // ===================== コピー =====================
    static byte[] secretText = [];
    public bool CopyText(string text, bool secret)
    {
        var c = gtk_clipboard_get(gdk_atom_intern("CLIPBOARD", false));
        if (c == 0) return false;
        if (!secret) { gtk_clipboard_set_text(c, text, -1); gtk_clipboard_store(c); return true; }
        // パスワードなどは、クリップボードの履歴に残さないでもらう印をつける (KDE の Klipper など)
        secretText = Encoding.UTF8.GetBytes(text);
        var t = stackalloc TargetEntry[3];
        fixed (byte* a = "UTF8_STRING"u8, b = "text/plain;charset=utf-8"u8, h = "x-kde-passwordManagerHint"u8)
        {
            t[0] = new() { Target = (nint)a }; t[1] = new() { Target = (nint)b }; t[2] = new() { Target = (nint)h, Info = 1 };
            return gtk_clipboard_set_with_data(c, t, 3, (nint)(delegate* unmanaged<nint, nint, uint, nint, void>)&Give, (nint)(delegate* unmanaged<nint, nint, void>)&Gone, 0);
        }
    }
    [DllImport("libgtk-3.so.0")] static extern nint gtk_selection_data_get_target(nint sel);
    [UnmanagedCallersOnly] static void Give(nint clip, nint sel, uint info, nint d)
    {
        var data = info == 1 ? "secret"u8.ToArray() : secretText;
        fixed (byte* p = data) gtk_selection_data_set(sel, gtk_selection_data_get_target(sel), 8, p, data.Length);
    }
    [UnmanagedCallersOnly] static void Gone(nint clip, nint d) => secretText = [];

    // ===================== 知らせる =====================
    public void Notify(string title, string text, bool sound, Action? clicked) => _ = Bus.NotifyAsync(title, text, sound, clicked);

    // ===================== 起動時に開始 =====================
    static string AutoFile => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.DoNotVerify), "autostart", "toieba-app.desktop");
    static string Exe => Environment.GetEnvironmentVariable("APPIMAGE") is { Length: > 0 } a ? a : Environment.ProcessPath ?? "toieba-app";
    public bool AutoStart
    {
        get => File.Exists(AutoFile);
        set
        {
            try
            {
                if (!value) { File.Delete(AutoFile); return; }
                Directory.CreateDirectory(Path.GetDirectoryName(AutoFile)!);
                File.WriteAllText(AutoFile, $"[Desktop Entry]\nType=Application\nName=Toieba app\nName[ja]=トイエバapp\nExec=\"{Exe.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("$", "\\$").Replace("`", "\\`").Replace("%", "%%")}\" --background\nIcon=toieba-app\nX-GNOME-Autostart-enabled=true\n");
            }
            catch (Exception) { }
        }
    }

    public void Open(string target)
    {
        var uri = target.Contains("://") ? target : new Uri(target).AbsoluteUri;
        if (!g_app_info_launch_default_for_uri(uri, 0, out _)) try { Process.Start("xdg-open", [target])?.Dispose(); } catch (Exception) { }
    }
}
