using System.Runtime.InteropServices;

namespace Toieba.Linux;

/// <summary>GTK 3 と WebKitGTK のうち、使うところだけ。</summary>
static unsafe partial class Gtk
{
    const string GTK = "libgtk-3.so.0", GDK = "libgdk-3.so.0", WK = "libwebkit2gtk-4.1.so.0", GO = "libgobject-2.0.so.0", GL = "libglib-2.0.so.0", GIO = "libgio-2.0.so.0", JS = "libjavascriptcoregtk-4.1.so.0", PB = "libgdk_pixbuf-2.0.so.0", C = "libc.so.6";
    const StringMarshalling U8 = StringMarshalling.Utf8;

    [LibraryImport(C, StringMarshalling = U8)] public static partial int setenv(string k, string v, int over);
    [LibraryImport(GTK)] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool gtk_init_check(nint a, nint b);
    [LibraryImport(GTK)] public static partial nint gtk_window_new(int type);
    [LibraryImport(GTK)] public static partial void gtk_window_set_decorated(nint w, [MarshalAs(UnmanagedType.Bool)] bool v);
    [LibraryImport(GTK)] public static partial void gtk_window_set_keep_above(nint w, [MarshalAs(UnmanagedType.Bool)] bool v);
    [LibraryImport(GTK)] public static partial void gtk_window_set_skip_taskbar_hint(nint w, [MarshalAs(UnmanagedType.Bool)] bool v);
    [LibraryImport(GTK)] public static partial void gtk_window_set_skip_pager_hint(nint w, [MarshalAs(UnmanagedType.Bool)] bool v);
    [LibraryImport(GTK)] public static partial void gtk_window_set_type_hint(nint w, int hint);
    [LibraryImport(GTK, StringMarshalling = U8)] public static partial void gtk_window_set_title(nint w, string t);
    [LibraryImport(GTK, StringMarshalling = U8)] public static partial void gtk_window_set_icon_name(nint w, string t);
    [LibraryImport(GTK)] public static partial void gtk_window_move(nint w, int x, int y);
    [LibraryImport(GTK)] public static partial void gtk_window_resize(nint w, int x, int y);
    [LibraryImport(GTK)] public static partial void gtk_window_stick(nint w);
    [LibraryImport(GTK)] public static partial void gtk_window_present_with_time(nint w, uint time);
    [LibraryImport(GTK)] public static partial void gtk_container_add(nint w, nint c);
    [LibraryImport(GTK)] public static partial void gtk_widget_show_all(nint w);
    [LibraryImport(GTK)] public static partial void gtk_widget_realize(nint w);
    [LibraryImport(GTK)] public static partial void gtk_widget_hide(nint w);
    [LibraryImport(GTK)] public static partial void gtk_widget_destroy(nint w);
    [LibraryImport(GTK)] public static partial void gtk_widget_grab_focus(nint w);
    [LibraryImport(GTK)] public static partial void gtk_widget_set_visual(nint w, nint visual);
    [LibraryImport(GTK)] public static partial void gtk_widget_set_app_paintable(nint w, [MarshalAs(UnmanagedType.Bool)] bool v);
    [LibraryImport(GTK)] public static partial void gtk_widget_set_size_request(nint w, int x, int y);
    [LibraryImport(GTK)] public static partial nint gtk_widget_get_screen(nint w);
    [LibraryImport(GTK)] public static partial nint gtk_widget_get_window(nint w);
    [LibraryImport(GTK)] public static partial nint gtk_clipboard_get(nint atom);
    [LibraryImport(GTK, StringMarshalling = U8)] public static partial void gtk_clipboard_set_text(nint c, string t, int len);
    [LibraryImport(GTK)] public static partial void gtk_clipboard_store(nint c);
    [LibraryImport(GTK)] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool gtk_clipboard_set_with_data(nint c, TargetEntry* t, uint n, nint get, nint clear, nint data);
    [LibraryImport(GTK, StringMarshalling = U8)] public static partial void gtk_selection_data_set(nint sel, nint type, int format, byte* data, int len);
    [LibraryImport(GTK)] public static partial nint gtk_icon_theme_get_default();
    [LibraryImport(GTK, StringMarshalling = U8)] public static partial nint gtk_icon_theme_lookup_icon(nint t, string name, int size, int flags);
    [LibraryImport(GTK)] public static partial nint gtk_icon_theme_lookup_by_gicon(nint t, nint icon, int size, int flags);
    [LibraryImport(GTK)] public static partial nint gtk_icon_info_load_icon(nint info, nint error);

    [LibraryImport(GDK)] public static partial nint gdk_display_get_default();
    [LibraryImport(GDK)] public static partial nint gdk_display_get_default_seat(nint d);
    [LibraryImport(GDK)] public static partial nint gdk_seat_get_pointer(nint s);
    [LibraryImport(GDK)] public static partial void gdk_device_get_position(nint dev, out nint screen, out int x, out int y);
    [LibraryImport(GDK)] public static partial nint gdk_display_get_monitor_at_point(nint d, int x, int y);
    [LibraryImport(GDK)] public static partial void gdk_monitor_get_workarea(nint m, out Rect r);
    [LibraryImport(GDK)] public static partial nint gdk_screen_get_rgba_visual(nint s);
    [LibraryImport(GDK)] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool gdk_screen_is_composited(nint s);
    [LibraryImport(GDK)] public static partial uint gdk_x11_get_server_time(nint w);
    [LibraryImport(GDK, StringMarshalling = U8)] public static partial nint gdk_atom_intern(string name, [MarshalAs(UnmanagedType.Bool)] bool only);

    [LibraryImport(WK)] public static partial nint webkit_user_content_manager_new();
    [LibraryImport(WK, StringMarshalling = U8)] public static partial nint webkit_user_script_new(string s, int frames, int time, nint allow, nint block);
    [LibraryImport(WK)] public static partial void webkit_user_content_manager_add_script(nint m, nint s);
    [LibraryImport(WK, StringMarshalling = U8)] public static partial nint webkit_user_style_sheet_new(string s, int frames, int level, nint allow, nint block);
    [LibraryImport(WK)] public static partial void webkit_user_content_manager_add_style_sheet(nint m, nint s);
    [LibraryImport(WK, StringMarshalling = U8)] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool webkit_user_content_manager_register_script_message_handler(nint m, string name);
    [LibraryImport(WK, EntryPoint = "webkit_website_data_manager_new", StringMarshalling = U8)] public static partial nint webkit_website_data_manager_new_for_dirs(string p1, string v1, string p2, string v2, nint end);
    [LibraryImport(WK)] public static partial nint webkit_web_view_get_settings(nint v);
    [LibraryImport(WK)] public static partial void webkit_settings_set_enable_developer_extras(nint s, [MarshalAs(UnmanagedType.Bool)] bool v);
    [LibraryImport(WK, StringMarshalling = U8)] public static partial void webkit_web_view_load_uri(nint v, string u);
    [LibraryImport(WK, StringMarshalling = U8)] public static partial void webkit_web_view_load_html(nint v, string html, string? baseUri);
    [LibraryImport(WK)] public static partial nint webkit_web_view_get_uri(nint v);
    [LibraryImport(WK)] public static partial void webkit_web_view_set_background_color(nint v, Rgba* c);
    [LibraryImport(WK, StringMarshalling = U8)] public static partial void webkit_web_view_evaluate_javascript(nint v, string s, nint len, string? world, string? src, nint cancel, nint cb, nint data);
    [LibraryImport(WK)] public static partial nint webkit_javascript_result_get_js_value(nint r);
    [LibraryImport(WK)] public static partial nint webkit_navigation_policy_decision_get_navigation_action(nint d);
    [LibraryImport(WK)] public static partial nint webkit_navigation_action_get_request(nint a);
    [LibraryImport(WK)] public static partial nint webkit_uri_request_get_uri(nint r);
    [LibraryImport(WK)] public static partial void webkit_policy_decision_ignore(nint d);
    [LibraryImport(WK)] public static partial void webkit_website_data_manager_clear(nint m, uint types, long span, nint cancel, nint cb, nint data);
    [LibraryImport(WK)] public static partial nint webkit_web_view_get_website_data_manager(nint v);
    [LibraryImport(JS)] public static partial nint jsc_value_to_string(nint v);

    [LibraryImport(GO, StringMarshalling = U8)] public static partial ulong g_signal_connect_data(nint o, string s, nint cb, nint d, nint n, int f);
    [LibraryImport(GO)] public static partial void g_object_unref(nint o);
    [LibraryImport(GL)] public static partial void g_free(nint p);
    [LibraryImport(GIO, StringMarshalling = U8)] public static partial nint g_desktop_app_info_new_from_filename(string f);
    [LibraryImport(GIO)] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool g_app_info_should_show(nint a);
    [LibraryImport(GIO)] public static partial nint g_app_info_get_display_name(nint a);
    [LibraryImport(GIO)] public static partial nint g_app_info_get_name(nint a);
    [LibraryImport(GIO)] public static partial nint g_app_info_get_executable(nint a);
    [LibraryImport(GIO)] public static partial nint g_app_info_get_icon(nint a);
    [LibraryImport(GIO)] public static partial nint g_desktop_app_info_get_generic_name(nint a);
    [LibraryImport(GIO)] public static partial nint g_desktop_app_info_get_keywords(nint a);
    [LibraryImport(GIO)] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool g_app_info_launch(nint a, nint files, nint ctx, out nint error);
    [LibraryImport(GIO, StringMarshalling = U8)] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool g_app_info_launch_default_for_uri(string uri, nint ctx, out nint error);
    [LibraryImport(GIO, StringMarshalling = U8)] public static partial nint g_content_type_guess(string name, nint data, nuint len, nint uncertain);
    [LibraryImport(GIO)] public static partial nint g_content_type_get_icon(nint type);
    [LibraryImport(PB, StringMarshalling = U8)] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool gdk_pixbuf_save_to_bufferv(nint pb, out nint buf, out nuint size, string type, nint keys, nint vals, nint error);

    [StructLayout(LayoutKind.Sequential)] public struct Rect { public int X, Y, W, H; }
    [StructLayout(LayoutKind.Sequential)] public struct Rgba { public double R, G, B, A; }
    [StructLayout(LayoutKind.Sequential)] public struct TargetEntry { public nint Target; public uint Flags, Info; }
    [StructLayout(LayoutKind.Sequential)] struct GError { public uint Domain; public int Code; public nint Message; }

    public static string? Str(nint p) => p == 0 ? null : Marshal.PtrToStringUTF8(p);
    public static string Error(nint e) => e == 0 ? "?" : Str(((GError*)e)->Message) ?? "?";
    /// <summary>画面のスレッドで動かす (GTK の部品は、そこでしかさわれない)。</summary>
    public static Task<T> OnUi<T>(Func<T> f) => Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(f, Avalonia.Threading.DispatcherPriority.Background).GetTask();
    // ===================== cairo =====================
    [DllImport("libcairo.so.2")] public static extern void cairo_save(nint cr);
    [DllImport("libcairo.so.2")] public static extern void cairo_restore(nint cr);
    [DllImport("libcairo.so.2")] public static extern void cairo_new_sub_path(nint cr);
    [DllImport("libcairo.so.2")] public static extern void cairo_close_path(nint cr);
    [DllImport("libcairo.so.2")] public static extern void cairo_fill(nint cr);
    [DllImport("libcairo.so.2")] public static extern void cairo_stroke(nint cr);
    [DllImport("libcairo.so.2")] public static extern void cairo_arc(nint cr, double x, double y, double r, double a, double b);
    [DllImport("libcairo.so.2")] public static extern void cairo_rectangle(nint cr, double x, double y, double w, double h);
    [DllImport("libcairo.so.2")] public static extern void cairo_set_fill_rule(nint cr, int rule);
    [DllImport("libcairo.so.2")] public static extern void cairo_set_operator(nint cr, int op);
    [DllImport("libcairo.so.2")] public static extern void cairo_set_line_width(nint cr, double w);
    [DllImport("libcairo.so.2")] public static extern void cairo_set_source_rgba(nint cr, double r, double g, double b, double a);
    [DllImport("libgtk-3.so.0")] public static extern int gtk_widget_get_allocated_width(nint w);
    [DllImport("libgtk-3.so.0")] public static extern int gtk_widget_get_allocated_height(nint w);
}
