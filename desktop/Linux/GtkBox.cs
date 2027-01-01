using System.Runtime.InteropServices;
using Avalonia.Threading;
using static Toieba.Linux.Gtk;

namespace Toieba.Linux;

/// <summary>入力欄の窓 (Linux)。枠のない GTK の窓に、WebKitGTK でページを出す。</summary>
sealed unsafe class GtkBox : IBox
{
    const int Width = 680;
    static GtkBox me = null!;   // 窓は 1 つだけ。GTK からの呼び出しは static で受ける
    readonly nint win, view;
    readonly Uri page;
    readonly bool clear;        // 角を丸く抜けるか (画面を合成する仕組みが動いているとき)
    long shownAt;
    double height = 64;

    public bool Visible { get; private set; }
    public event Action<string>? Message;
    public event Action? Loaded, Failed, LostFocus;

    public GtkBox(Uri page)
    {
        me = this;
        this.page = page;
        win = gtk_window_new(0);
        gtk_window_set_title(win, Product.Name);
        gtk_window_set_icon_name(win, "toieba-app");
        gtk_window_set_decorated(win, false);
        gtk_window_set_keep_above(win, true);
        gtk_window_set_skip_taskbar_hint(win, true);
        gtk_window_set_skip_pager_hint(win, true);
        gtk_window_set_type_hint(win, 5);   // UTILITY
        gtk_window_stick(win);              // どの作業スペースでも出る
        var screen = gtk_widget_get_screen(win);
        if (gdk_screen_is_composited(screen) && gdk_screen_get_rgba_visual(screen) is var visual && visual != 0)
        {
            clear = true;
            gtk_widget_set_visual(win, visual);
            gtk_widget_set_app_paintable(win, true);
        }

        var content = webkit_user_content_manager_new();
        // ページから見ると Windows 版 (WebView2) と同じ話し方になるように、橋を置く
        webkit_user_content_manager_add_script(content, webkit_user_script_new(Bridge.Script("window.webkit.messageHandlers.toieba.postMessage(JSON.stringify(m))"), 1, 0, 0, 0));
        if (clear)
            webkit_user_content_manager_add_style_sheet(content, webkit_user_style_sheet_new(
                "html.app{background:linear-gradient(transparent,transparent)!important;border-radius:14px;overflow:hidden}html.app body{border-radius:14px;box-shadow:none}", 1, 0, 0, 0));
        webkit_user_content_manager_register_script_message_handler(content, "toieba");
        g_signal_connect_data(content, "script-message-received::toieba", (nint)(delegate* unmanaged<nint, nint, nint, void>)&OnMessage, 0, 0, 0);

        var data = Path.Combine(AppSettings.DataDir, "WebKit");
        view = NewView(content, data);
        webkit_settings_set_enable_developer_extras(webkit_web_view_get_settings(view), Program.Settings.DevTools);
        // ページが読み込まれて色を知らせてくるまで。デスクトップの明るさに合わせておく
        bool dark = Avalonia.Application.Current?.ActualThemeVariant == Avalonia.Styling.ThemeVariant.Dark;
        SetLook(dark ? "#21201D" : "#FBFAF7", dark ? "#3A3832" : "#E4DED4", dark);
        g_signal_connect_data(view, "decide-policy", (nint)(delegate* unmanaged<nint, nint, int, nint, int>)&OnPolicy, 0, 0, 0);
        g_signal_connect_data(view, "load-changed", (nint)(delegate* unmanaged<nint, int, nint, void>)&OnLoad, 0, 0, 0);
        g_signal_connect_data(view, "load-failed", (nint)(delegate* unmanaged<nint, int, nint, nint, nint, int>)&OnFail, 0, 0, 0);
        if (!Program.Settings.DevTools) g_signal_connect_data(view, "context-menu", (nint)(delegate* unmanaged<nint, nint, nint, nint, nint, int>)&OnContext, 0, 0, 0);
        g_signal_connect_data(win, "focus-out-event", (nint)(delegate* unmanaged<nint, nint, nint, int>)&OnBlur, 0, 0, 0);
        g_signal_connect_data(win, "delete-event", (nint)(delegate* unmanaged<nint, nint, nint, int>)&OnDelete, 0, 0, 0);
        if (clear) g_signal_connect_data(view, "draw", (nint)(delegate* unmanaged<nint, nint, nint, int>)&OnDraw, 0, 0, 1);   // 1 = ページを描いたあとで
        gtk_container_add(win, view);
        gtk_widget_set_size_request(view, 1, 1);   // ページの大きさに窓が引っぱられないように
        gtk_widget_realize(win);

        // ページの「自動」が、デスクトップの明るさに合うように (GNOME などの暗い設定は、GTK 3 にはそのままでは届かない)
        if (Avalonia.Application.Current?.PlatformSettings is { } desktop)
        {
            void Follow(Avalonia.Platform.PlatformThemeVariant v) => g_object_set(gtk_settings_get_default(), "gtk-application-prefer-dark-theme", v == Avalonia.Platform.PlatformThemeVariant.Dark ? 1 : 0, 0);
            if (desktop.GetColorValues().ThemeVariant == Avalonia.Platform.PlatformThemeVariant.Dark) Follow(Avalonia.Platform.PlatformThemeVariant.Dark);
            desktop.ColorValuesChanged += (_, c) => Follow(c.ThemeVariant);
        }
    }

    [DllImport("libgtk-3.so.0")] static extern nint gtk_settings_get_default();
    [DllImport("libgobject-2.0.so.0")] static extern void g_object_set(nint o, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, int value, nint end);

    [DllImport("libgobject-2.0.so.0")] static extern nint g_object_new(nuint type, [MarshalAs(UnmanagedType.LPUTF8Str)] string p1, nint v1, [MarshalAs(UnmanagedType.LPUTF8Str)] string p2, nint v2, nint end);
    [DllImport("libwebkit2gtk-4.1.so.0")] static extern nuint webkit_web_view_get_type();
    [DllImport("libwebkit2gtk-4.1.so.0")] static extern nint webkit_web_context_new_with_website_data_manager(nint m);

    /// <summary>ブックマークや設定を残す場所を決めて、ページの部品を作る。</summary>
    static nint NewView(nint content, string data)
    {
        Directory.CreateDirectory(data);
        var manager = Gtk.webkit_website_data_manager_new_for_dirs("base-data-directory", data, "base-cache-directory", Path.Combine(data, "cache"), 0);
        return g_object_new(webkit_web_view_get_type(), "user-content-manager", content, "web-context", webkit_web_context_new_with_website_data_manager(manager), 0);
    }

    // ===================== 出し入れ =====================
    public void Show(double h)
    {
        height = h;
        gdk_device_get_position(gdk_seat_get_pointer(gdk_display_get_default_seat(gdk_display_get_default())), out _, out int x, out int y);
        gdk_monitor_get_workarea(gdk_display_get_monitor_at_point(gdk_display_get_default(), x, y), out area);
        int w = Math.Min(Width, area.W - 32);
        gtk_window_resize(win, w, Tall(h));
        gtk_window_move(win, area.X + (area.W - w) / 2, area.Y + (int)(area.H * .2));
        shownAt = Environment.TickCount64;
        Visible = true;
        gtk_widget_show_all(win);
        gtk_window_move(win, area.X + (area.W - w) / 2, area.Y + (int)(area.H * .2));
        // 窓の管理役が「勝手に前に出た」とみなさないように、いまの時刻をつけて前に出す
        gtk_window_present_with_time(win, gdk_x11_get_server_time(gtk_widget_get_window(win)));
        gtk_widget_grab_focus(view);
    }
    Gtk.Rect area = new() { W = 1280, H = 800 };
    int Tall(double h) => (int)Math.Clamp(Math.Ceiling(h), 64, Math.Max(64, area.H * .74));

    public void Hide() { Visible = false; gtk_widget_hide(win); }
    public void SetHeight(double h) { height = h; if (Visible) gtk_window_resize(win, Math.Min(Width, area.W - 32), Tall(h)); }
    public void SetLook(string back, string line, bool dark) { edge = Avalonia.Media.Color.Parse(line); SetBack(back); }
    Avalonia.Media.Color edge = Avalonia.Media.Color.Parse("#3A3832");
    void SetBack(string hex)
    {
        var c = Avalonia.Media.Color.Parse(hex);
        var r = clear ? default : new Rgba { R = c.R / 255.0, G = c.G / 255.0, B = c.B / 255.0, A = 1 };
        webkit_web_view_set_background_color(view, &r);
    }

    public void Navigate(Uri url) => webkit_web_view_load_uri(view, url.AbsoluteUri);
    public void LoadHtml(string html) => webkit_web_view_load_html(view, html, null);
    public void Post(string json) => webkit_web_view_evaluate_javascript(view, Bridge.Call(json), -1, null, null, 0, 0, 0);
    public void Close() => gtk_widget_destroy(win);

    TaskCompletionSource? cleared;
    public Task ClearCacheAsync()
    {
        cleared = new();
        // MEMORY_CACHE | DISK_CACHE | DOM_CACHE | SERVICE_WORKER_REGISTRATIONS。ブックマークなど (LOCAL_STORAGE) は消さない
        webkit_website_data_manager_clear(webkit_web_view_get_website_data_manager(view), 1 | 2 | 1 << 12 | 1 << 13, 0, 0, (nint)(delegate* unmanaged<nint, nint, nint, void>)&OnCleared, 0);
        return Task.WhenAny(cleared.Task, Task.Delay(3000));
    }

    // ===================== GTK からの呼び出し =====================
    static bool Ours(string? uri) => Uri.TryCreate(uri, UriKind.Absolute, out var u) && u.Scheme == me.page.Scheme && u.Authority == me.page.Authority;

    [UnmanagedCallersOnly] static void OnCleared(nint a, nint b, nint c) => me.cleared?.TrySetResult();
    [UnmanagedCallersOnly] static void OnMessage(nint m, nint result, nint d)
    {
        if (!Ours(Str(webkit_web_view_get_uri(me.view)))) return;   // トイエバのページ以外からの連絡は受け付けない
        var p = jsc_value_to_string(webkit_javascript_result_get_js_value(result));
        var s = Str(p); g_free(p);
        if (s != null) me.Message?.Invoke(s);
    }
    [UnmanagedCallersOnly] static int OnPolicy(nint v, nint decision, int type, nint d)
    {
        if (type > 1) return 0;   // 0 = 移動、1 = 新しい窓
        var uri = Str(webkit_uri_request_get_uri(webkit_navigation_action_get_request(webkit_navigation_policy_decision_get_navigation_action(decision))));
        // このアプリの中で開くのはトイエバのページだけ。ほかのリンクは普段のブラウザへ
        if (type == 0 && (Ours(uri) || uri == null || !uri.StartsWith("http", StringComparison.OrdinalIgnoreCase))) return 0;
        webkit_policy_decision_ignore(decision);
        if (uri != null && uri.StartsWith("http", StringComparison.OrdinalIgnoreCase)) Desk.Current.Open(uri);
        return 1;
    }
    [UnmanagedCallersOnly] static void OnLoad(nint v, int e, nint d) { if (e == 3 && Ours(Str(webkit_web_view_get_uri(v)))) me.Loaded?.Invoke(); }
    [UnmanagedCallersOnly] static int OnFail(nint v, int e, nint uri, nint error, nint d)
    {
        if (!Ours(Str(uri))) return 0;
        Dispatcher.UIThread.Post(() => me.Failed?.Invoke());
        return 1;
    }
    /// <summary>窓の高さが変わった直後は、ページの角の外に前の絵が残ることがある。四すみを必ず抜いて、ふちの線を引く。</summary>
    [UnmanagedCallersOnly] static int OnDraw(nint w, nint cr, nint d)
    {
        const double r = 14, half = Math.PI / 2;
        double W = gtk_widget_get_allocated_width(w), H = gtk_widget_get_allocated_height(w);
        void Round(double inset)
        {
            double q = r - inset;
            cairo_new_sub_path(cr);
            cairo_arc(cr, W - r, r, q, -half, 0); cairo_arc(cr, W - r, H - r, q, 0, half);
            cairo_arc(cr, r, H - r, q, half, 2 * half); cairo_arc(cr, r, r, q, 2 * half, 3 * half);
            cairo_close_path(cr);
        }
        cairo_save(cr);
        cairo_rectangle(cr, 0, 0, W, H); Round(0);
        cairo_set_fill_rule(cr, 1);   // EVEN_ODD: 角の外だけ
        cairo_set_operator(cr, 0);    // CLEAR
        cairo_fill(cr);
        cairo_restore(cr);
        cairo_save(cr);
        Round(.5);
        cairo_set_source_rgba(cr, me.edge.R / 255.0, me.edge.G / 255.0, me.edge.B / 255.0, 1);
        cairo_set_line_width(cr, 1);
        cairo_stroke(cr);
        cairo_restore(cr);
        return 0;
    }
    [UnmanagedCallersOnly] static int OnContext(nint v, nint menu, nint e, nint hit, nint d) => 1;
    [UnmanagedCallersOnly] static int OnDelete(nint w, nint e, nint d) { me.LostFocus?.Invoke(); return 1; }
    [UnmanagedCallersOnly] static int OnBlur(nint w, nint e, nint d)
    {
        // 出した直後は、前に出る途中でフォーカスが一瞬よそへ行くことがある。そこで引っこめない
        if (me.Visible && Environment.TickCount64 - me.shownAt > 400) Dispatcher.UIThread.Post(() => me.LostFocus?.Invoke());
        return 0;
    }
}
