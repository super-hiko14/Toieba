using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using static Toieba.Linux.Gtk;

namespace Toieba.Linux;

/// <summary>D-Bus。通知、ファイルの場所を見せる、Wayland の呼び出しキーに使う。値は GVariant の文字の形で渡す。</summary>
static partial class Bus
{
    const string GIO = "libgio-2.0.so.0", GL = "libglib-2.0.so.0";
    [LibraryImport(GIO)] private static partial nint g_bus_get_sync(int type, nint cancel, nint error);
    [LibraryImport(GIO)] private static partial nint g_dbus_connection_get_unique_name(nint c);
    [LibraryImport(GIO, StringMarshalling = StringMarshalling.Utf8)] private static partial void g_dbus_connection_call(nint c, string name, string path, string iface, string method, nint args, nint type, int flags, int timeout, nint cancel, nint cb, nint data);
    [LibraryImport(GIO)] private static partial nint g_dbus_connection_call_finish(nint c, nint res, out nint error);
    [LibraryImport(GIO, StringMarshalling = StringMarshalling.Utf8)] private static partial uint g_dbus_connection_signal_subscribe(nint c, string? sender, string? iface, string? member, string? path, string? arg0, int flags, nint cb, nint data, nint free);
    [LibraryImport(GIO)] private static partial void g_dbus_connection_signal_unsubscribe(nint c, uint id);
    [LibraryImport(GL, StringMarshalling = StringMarshalling.Utf8)] private static partial nint g_variant_parse(nint type, string text, nint limit, nint end, out nint error);
    [LibraryImport(GL)] private static partial nint g_variant_print(nint v, int annotate);
    [LibraryImport(GL)] private static partial void g_variant_unref(nint v);
    [LibraryImport(GL)] private static partial void g_error_free(nint e);

    static readonly nint bus = g_bus_get_sync(2, 0, 0);   // SESSION
    /// <summary>自分の名前 (":1.42")。</summary>
    public static string Me => Str(bus == 0 ? 0 : g_dbus_connection_get_unique_name(bus)) ?? "";

    /// <summary>文字を、GVariant の文字の形で書く。</summary>
    public static string Q(string s)
    {
        var b = new StringBuilder("'");
        foreach (var c in s) b.Append(c switch { '\'' => "\\'", '\\' => "\\\\", '\n' => "\\n", '\r' => "", '\t' => "\\t", '\0' => "", _ => c.ToString() });
        return b.Append('\'').ToString();
    }

    static readonly Dictionary<nint, TaskCompletionSource<string?>> calls = new();
    static nint next;

    /// <summary>画面のスレッドから呼ぶ。返事も文字の形。だめなら null。</summary>
    public static unsafe Task<string?> CallAsync(string name, string path, string iface, string method, string args)
    {
        if (bus == 0) return Task.FromResult<string?>(null);
        var v = g_variant_parse(0, args, 0, 0, out var error);
        if (v == 0) { Trace.WriteLine(Error(error)); g_error_free(error); return Task.FromResult<string?>(null); }
        var done = new TaskCompletionSource<string?>();
        calls[++next] = done;
        g_dbus_connection_call(bus, name, path, iface, method, v, 0, 0, 120000, 0, (nint)(delegate* unmanaged<nint, nint, nint, void>)&OnReply, next);
        return done.Task;
    }
    [UnmanagedCallersOnly] static void OnReply(nint c, nint res, nint id)
    {
        var v = g_dbus_connection_call_finish(c, res, out var error);
        string? text = null;
        if (v != 0) { var p = g_variant_print(v, 1); text = Str(p); g_free(p); g_variant_unref(v); }
        else if (error != 0) { Trace.WriteLine(Error(error)); g_error_free(error); }
        if (calls.Remove(id, out var done)) done.TrySetResult(text);
    }

    static readonly Dictionary<nint, Action<string>> heard = new();
    /// <summary>お知らせ (signal) を受け取る。やめるときは返した手続きを呼ぶ。</summary>
    public static unsafe Action Listen(string? iface, string member, string? path, Action<string> act)
    {
        if (bus == 0) return () => { };
        var id = ++next;
        heard[id] = act;
        var sub = g_dbus_connection_signal_subscribe(bus, null, iface, member, path, null, 0, (nint)(delegate* unmanaged<nint, nint, nint, nint, nint, nint, nint, void>)&OnSignal, id, 0);
        return () => { heard.Remove(id); g_dbus_connection_signal_unsubscribe(bus, sub); };
    }
    [UnmanagedCallersOnly] static void OnSignal(nint c, nint sender, nint path, nint iface, nint member, nint args, nint id)
    {
        if (!heard.TryGetValue(id, out var act)) return;
        var p = g_variant_print(args, 1); var text = Str(p) ?? ""; g_free(p);
        act(text);
    }

    // ===================== 通知 =====================
    const string Notes = "org.freedesktop.Notifications", NotesPath = "/org/freedesktop/Notifications";
    static readonly Dictionary<uint, Action> clicks = new();
    static bool listening;

    public static async Task NotifyAsync(string title, string text, bool sound, Action? clicked)
    {
        if (!listening)
        {
            listening = true;
            Listen(Notes, "ActionInvoked", NotesPath, s => { if (First(s) is { } id && clicks.Remove(id, out var a)) a(); });
            Listen(Notes, "NotificationClosed", NotesPath, s => { if (First(s) is { } id) clicks.Remove(id); });
        }
        var hints = "{'desktop-entry': <'toieba-app'>" + (sound ? ", 'sound-name': <'alarm-clock-elapsed'>, 'urgency': <byte 2>" : "") + "}";
        var body = text.Replace("&", "&amp;").Replace("<", "&lt;");
        var r = await CallAsync(Notes, NotesPath, Notes, "Notify",
            $"({Q(Product.Name)}, uint32 0, 'toieba-app', {Q(title)}, {Q(body)}, {(clicked == null ? "@as []" : $"['default', {Q(Product.Japanese ? "開く" : "Open")}]")}, {hints}, {(sound ? 0 : 10000)})");
        if (r != null && First(r) is { } n && clicked != null) clicks[n] = clicked;
        if (sound) try { Process.Start(new ProcessStartInfo("canberra-gtk-play", ["-i", "alarm-clock-elapsed"]) { RedirectStandardError = true })?.Dispose(); } catch (Exception) { }
    }
    static uint? First(string s) => Regex.Match(s, @"uint32 (\d+)") is { Success: true } m ? uint.Parse(m.Groups[1].Value) : null;

    /// <summary>ファイルの管理画面で、その場所を見せる。できなければ、入っているフォルダを開く。</summary>
    public static async void Reveal(string path)
    {
        var r = await CallAsync("org.freedesktop.FileManager1", "/org/freedesktop/FileManager1", "org.freedesktop.FileManager1", "ShowItems", $"([{Q(new Uri(path).AbsoluteUri)}], '')");
        if (r == null) Desk.Current.Open(Path.GetDirectoryName(path) ?? path);
    }
}
