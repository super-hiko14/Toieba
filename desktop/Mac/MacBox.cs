using System.Runtime.InteropServices;
using Avalonia.Threading;
using static Toieba.Mac.ObjC;

namespace Toieba.Mac;

/// <summary>入力欄の窓 (Mac)。Spotlight と同じ、手前のアプリを切りかえずに出る窓に、WKWebView でページを出す。</summary>
sealed unsafe class MacBox : IBox
{
    const double Width = 680, Radius = 14;
    static MacBox me = null!;   // 窓は 1 つだけ。Mac からの呼び出しは static で受ける
    readonly nint win, view, layer, store;
    readonly Uri page;
    double height = 64;
    NSRect area = new(0, 0, 1280, 800);
    bool cacheTried;

    public bool Visible { get; private set; }
    public event Action<string>? Message;
    public event Action? Loaded, Failed, LostFocus;

    public MacBox(Uri page)
    {
        me = this;
        this.page = page;
        Framework("WebKit");
        var panel = Define("ToiebaPanel", "NSPanel",
            ("canBecomeKeyWindow", (nint)(delegate* unmanaged<nint, nint, byte>)&Yes, "B@:"),
            ("performKeyEquivalent:", (nint)(delegate* unmanaged<nint, nint, nint, byte>)&OnKey, "B@:@"),
            ("cancelOperation:", (nint)(delegate* unmanaged<nint, nint, nint, void>)&Nothing, "v@:@"));
        var helper = Send(Send(Define("ToiebaPage", "NSObject",
            ("windowDidResignKey:", (nint)(delegate* unmanaged<nint, nint, nint, void>)&OnBlur, "v@:@"),
            ("userContentController:didReceiveScriptMessage:", (nint)(delegate* unmanaged<nint, nint, nint, nint, void>)&OnMessage, "v@:@@"),
            ("webView:decidePolicyForNavigationAction:decisionHandler:", (nint)(delegate* unmanaged<nint, nint, nint, nint, nint, void>)&OnPolicy, "v@:@@@?"),
            ("webView:didFinishNavigation:", (nint)(delegate* unmanaged<nint, nint, nint, nint, void>)&OnLoad, "v@:@@"),
            ("webView:didFailProvisionalNavigation:withError:", (nint)(delegate* unmanaged<nint, nint, nint, nint, nint, void>)&OnFail, "v@:@@@"),
            ("webViewWebContentProcessDidTerminate:", (nint)(delegate* unmanaged<nint, nint, nint, void>)&OnCrash, "v@:@"),
            ("webView:createWebViewWithConfiguration:forNavigationAction:windowFeatures:", (nint)(delegate* unmanaged<nint, nint, nint, nint, nint, nint, nint>)&OnNew, "@@:@@@@")
        ), "alloc"), "init");

        var start = new NSRect(0, 0, Width, height);
        win = Send(Send(panel, "alloc"), "initWithContentRect:styleMask:backing:defer:", start, 1 << 7, 2, 0);   // NonactivatingPanel
        Send(win, "setReleasedWhenClosed:", 0);
        Send(win, "setTitle:", Str(Product.Name));
        Send(win, "setLevel:", 8);                                   // ModalPanel: ふつうの窓より手前
        Send(win, "setCollectionBehavior:", 1 | 1 << 6 | 1 << 8);    // どの操作スペースでも、全画面のアプリの上でも出る
        Send(win, "setHidesOnDeactivate:", 0);
        Send(win, "setOpaque:", 0);
        Send(win, "setBackgroundColor:", Send(Class("NSColor"), "clearColor"));
        Send(win, "setHasShadow:", 1);
        Send(win, "setAnimationBehavior:", 2);                       // None: すぐ出て、すぐ消える
        Send(win, "setDelegate:", helper);

        var content = Send(win, "contentView");
        Send(content, "setWantsLayer:", 1);
        layer = Send(content, "layer");
        Send(layer, "setCornerRadius:", Radius);
        Send(layer, "setMasksToBounds:", 1);
        Send(layer, "setBorderWidth:", 1.0);

        var conf = New("WKWebViewConfiguration");
        store = Send(conf, "websiteDataStore");
        var user = Send(conf, "userContentController");
        // ページから見ると Windows 版 (WebView2) と同じ話し方になるように、橋を置く
        Send(user, "addUserScript:", Send(Send(Class("WKUserScript"), "alloc"), "initWithSource:injectionTime:forMainFrameOnly:",
            Str(Bridge.Script("window.webkit.messageHandlers.toieba.postMessage(JSON.stringify(m))")), 0, 1));
        Send(user, "addScriptMessageHandler:name:", helper, Str("toieba"));
        view = Send(Send(Class("WKWebView"), "alloc"), "initWithFrame:configuration:", start, conf);
        Send(view, "setAutoresizingMask:", 2 | 16);
        Send(view, "setValue:forKey:", Send(Class("NSNumber"), "numberWithBool:", 0), Str("drawsBackground"));   // 読み込みの前に白く光らないように
        Send(view, "setNavigationDelegate:", helper);
        Send(view, "setUIDelegate:", helper);
        if (Program.Settings.DevTools && Can(view, "setInspectable:")) Send(view, "setInspectable:", 1);
        Send(content, "addSubview:", view);
        // ページが読み込まれて色を知らせてくるまで。Mac の明るさに合わせておく
        bool dark = Avalonia.Application.Current?.ActualThemeVariant == Avalonia.Styling.ThemeVariant.Dark;
        SetLook(dark ? "#21201D" : "#FBFAF7", dark ? "#3A3832" : "#E4DED4", dark);
    }

    // ===================== 出し入れ =====================
    public void Show(double h)
    {
        height = h;
        // いまマウスがある画面の、メニューバーと Dock をのぞいたところ
        var mouse = Point(Class("NSEvent"), "mouseLocation");
        var screens = Send(Class("NSScreen"), "screens");
        for (nint i = 0, n = Send(screens, "count"); i < n; i++)
        {
            var s = Send(screens, "objectAtIndex:", i);
            var f = Rect(s, "frame");
            if (i > 0 && (mouse.X < f.X || mouse.X > f.X + f.W || mouse.Y < f.Y || mouse.Y > f.Y + f.H)) continue;
            area = Rect(s, "visibleFrame");
        }
        Place();
        Visible = true;
        Send(win, "makeKeyAndOrderFront:", 0);
        Send(win, "makeFirstResponder:", view);
    }

    void Place()
    {
        double w = Math.Min(Width, area.W - 32), h = Math.Clamp(Math.Ceiling(height), 64, Math.Max(64, area.H * .74));
        // Mac の座標は下から上へ。上のふちの高さを決めて、下へ伸ばす
        Send(win, "setFrame:display:", new NSRect(Math.Round(area.X + (area.W - w) / 2), Math.Round(area.Y + area.H * .8 - h), w, h), 1);
        Send(win, "invalidateShadow");
    }

    public void Hide() { Visible = false; Send(win, "orderOut:", 0); }
    public void SetHeight(double h) { height = h; if (Visible) Place(); }
    public void SetLook(string back, string line, bool dark)
    {
        static nint Color(string hex)
        {
            var c = Avalonia.Media.Color.Parse(hex);
            return Send(Send(Class("NSColor"), "colorWithSRGBRed:green:blue:alpha:", c.R / 255.0, c.G / 255.0, c.B / 255.0, 1), "CGColor");
        }
        Send(layer, "setBackgroundColor:", Color(back));
        Send(layer, "setBorderColor:", Color(line));
    }

    string last = "";
    public void Navigate(Uri url) { cacheTried = false; Load(last = url.AbsoluteUri, 0); }
    void Load(string url, int policy) => Send(view, "loadRequest:", Send(Class("NSURLRequest"), "requestWithURL:cachePolicy:timeoutInterval:", Url(url), policy, 20.0));
    public void LoadHtml(string html) => Send(view, "loadHTMLString:baseURL:", Str(html), 0);
    public void Post(string json) => Send(view, "evaluateJavaScript:completionHandler:", Str(Bridge.Call(json)), 0);
    public void Close() { Visible = false; Send(win, "orderOut:", 0); }

    TaskCompletionSource? cleared;
    public Task ClearCacheAsync()
    {
        cleared = new();
        // 保存してあるページだけ。ブックマークなど (LocalStorage) は消さない
        var kinds = New("NSMutableSet");
        foreach (var k in new[] { "WKWebsiteDataTypeDiskCache", "WKWebsiteDataTypeMemoryCache", "WKWebsiteDataTypeFetchCache", "WKWebsiteDataTypeServiceWorkerRegistrations" }) Send(kinds, "addObject:", Str(k));
        Send(store, "removeDataOfTypes:modifiedSince:completionHandler:", Send(kinds, "autorelease"), Send(Class("NSDate"), "distantPast"), MakeBlock((nint)(delegate* unmanaged<nint, void>)&OnCleared));
        return Task.WhenAny(cleared.Task, Task.Delay(3000));
    }

    // ===================== Mac からの呼び出し =====================
    static bool Ours(string? uri) => Uri.TryCreate(uri, UriKind.Absolute, out var u) && u.Scheme == me.page.Scheme && u.Authority == me.page.Authority;
    static string? Address(nint url) => url == 0 ? null : ObjC.Str(Send(url, "absoluteString"));

    [UnmanagedCallersOnly] static byte Yes(nint o, nint s) => 1;
    [UnmanagedCallersOnly] static void Nothing(nint o, nint s, nint a) { }
    [UnmanagedCallersOnly] static void OnCleared(nint b) => me.cleared?.TrySetResult();

    /// <summary>メニューのないアプリでは ⌘C や ⌘V が効かないので、ここで渡す。</summary>
    [UnmanagedCallersOnly]
    static byte OnKey(nint o, nint s, nint e)
    {
        long mods = Send(e, "modifierFlags") & (1 << 17 | 1 << 18 | 1 << 19 | 1 << 20);   // Shift, Control, Option, Command
        var key = ObjC.Str(Send(e, "charactersIgnoringModifiers"))?.ToLowerInvariant();
        var action = (mods, key) switch
        {
            (1 << 20, "c") => "copy:", (1 << 20, "x") => "cut:", (1 << 20, "v") => "paste:", (1 << 20, "a") => "selectAll:", (1 << 20, "z") => "undo:", (1 << 20 | 1 << 17, "z") => "redo:", _ => null,
        };
        if (action != null && Bool(Send(Class("NSApplication"), "sharedApplication"), "sendAction:to:from:", Sel(action), 0, o)) return 1;
        return ToSuper(o, "NSPanel", "performKeyEquivalent:", e);
    }
    [UnmanagedCallersOnly] static void OnBlur(nint o, nint s, nint n) { if (me.Visible) Dispatcher.UIThread.Post(() => me.LostFocus?.Invoke()); }
    [UnmanagedCallersOnly] static void OnMessage(nint o, nint s, nint c, nint m)
    {
        // トイエバのページ以外からの連絡は受け付けない
        if (!Bool(Send(m, "frameInfo"), "isMainFrame") || !Ours(Address(Send(me.view, "URL")))) return;
        if (ObjC.Str(Send(m, "body")) is { } text) me.Message?.Invoke(text);
    }
    [UnmanagedCallersOnly] static void OnPolicy(nint o, nint s, nint v, nint action, nint decide)
    {
        var uri = Address(Send(Send(action, "request"), "URL"));
        // このアプリの中で開くのはトイエバのページだけ。ほかのリンクは普段のブラウザへ
        bool outside = uri != null && uri.StartsWith("http", StringComparison.OrdinalIgnoreCase) && !Ours(uri);
        Call(decide, outside ? 0 : 1);
        if (outside) Desk.Current.Open(uri!);
    }
    [UnmanagedCallersOnly] static nint OnNew(nint o, nint s, nint v, nint conf, nint action, nint features)
    {
        if (Address(Send(Send(action, "request"), "URL")) is { } uri && uri.StartsWith("http", StringComparison.OrdinalIgnoreCase)) Desk.Current.Open(uri);
        return 0;
    }
    [UnmanagedCallersOnly] static void OnLoad(nint o, nint s, nint v, nint n) { if (Ours(Address(Send(v, "URL")))) me.Loaded?.Invoke(); }
    [UnmanagedCallersOnly] static void OnFail(nint o, nint s, nint v, nint n, nint error)
    {
        if (Send(error, "code") is -999 or 102) return;   // 途中でやめただけ
        Dispatcher.UIThread.Post(() =>
        {
            // つながらない。前に読んだページが残っていれば、それを出す
            if (!me.cacheTried) { me.cacheTried = true; me.Load(me.last, 2); }
            else me.Failed?.Invoke();
        });
    }
    [UnmanagedCallersOnly] static void OnCrash(nint o, nint s, nint v) => Send(v, "reload");
}
