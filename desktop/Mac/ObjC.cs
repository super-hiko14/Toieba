using System.Collections.Concurrent;
using System.Runtime.InteropServices;

namespace Toieba.Mac;

[StructLayout(LayoutKind.Sequential)] struct NSPoint { public double X, Y; }
[StructLayout(LayoutKind.Sequential)] struct NSRect { public double X, Y, W, H; public NSRect(double x, double y, double w, double h) => (X, Y, W, H) = (x, y, w, h); }

/// <summary>Mac の部品 (AppKit・WebKit) は Objective-C なので、そこへ話しかけるための最小限。</summary>
static unsafe class ObjC
{
    const string Lib = "/usr/lib/libobjc.A.dylib";
    [DllImport(Lib)] static extern nint objc_getClass([MarshalAs(UnmanagedType.LPUTF8Str)] string name);
    [DllImport(Lib)] static extern nint sel_registerName([MarshalAs(UnmanagedType.LPUTF8Str)] string name);
    [DllImport(Lib)] static extern nint objc_allocateClassPair(nint super, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, nint extra);
    [DllImport(Lib)] static extern void objc_registerClassPair(nint c);
    [DllImport(Lib)] static extern byte class_addMethod(nint c, nint sel, nint imp, [MarshalAs(UnmanagedType.LPUTF8Str)] string types);
    [DllImport(Lib)] public static extern nint objc_autoreleasePoolPush();
    [DllImport(Lib)] public static extern void objc_autoreleasePoolPop(nint p);

    static readonly nint send = NativeLibrary.GetExport(NativeLibrary.Load(Lib), "objc_msgSend");
    // 32 バイトの四角を返すとき、Intel の Mac だけ入口が違う
    static readonly nint sendRect = NativeLibrary.GetExport(NativeLibrary.Load(Lib), RuntimeInformation.ProcessArchitecture == Architecture.X64 ? "objc_msgSend_stret" : "objc_msgSend");

    static readonly ConcurrentDictionary<string, nint> classes = new(), sels = new();
    public static nint Class(string n) => classes.GetOrAdd(n, objc_getClass);
    public static nint Sel(string n) => sels.GetOrAdd(n, sel_registerName);

    public static void Framework(string name) => NativeLibrary.TryLoad($"/System/Library/Frameworks/{name}.framework/{name}", out _);

    public static nint Send(nint o, string s) => ((delegate* unmanaged<nint, nint, nint>)send)(o, Sel(s));
    public static nint Send(nint o, string s, nint a) => ((delegate* unmanaged<nint, nint, nint, nint>)send)(o, Sel(s), a);
    public static nint Send(nint o, string s, nint a, nint b) => ((delegate* unmanaged<nint, nint, nint, nint, nint>)send)(o, Sel(s), a, b);
    public static nint Send(nint o, string s, nint a, nint b, nint c) => ((delegate* unmanaged<nint, nint, nint, nint, nint, nint>)send)(o, Sel(s), a, b, c);
    public static nint Send(nint o, string s, double a) => ((delegate* unmanaged<nint, nint, double, nint>)send)(o, Sel(s), a);
    public static nint Send(nint o, string s, NSRect r) => ((delegate* unmanaged<nint, nint, NSRect, nint>)send)(o, Sel(s), r);
    public static nint Send(nint o, string s, NSRect r, nint a) => ((delegate* unmanaged<nint, nint, NSRect, nint, nint>)send)(o, Sel(s), r, a);
    public static nint Send(nint o, string s, NSRect r, nint a, nint b, nint c) => ((delegate* unmanaged<nint, nint, NSRect, nint, nint, nint, nint>)send)(o, Sel(s), r, a, b, c);
    public static nint Send(nint o, string s, NSRect a, NSRect b, nint c, double d) => ((delegate* unmanaged<nint, nint, NSRect, NSRect, nint, double, nint>)send)(o, Sel(s), a, b, c, d);
    public static nint Send(nint o, string s, double r, double g, double b, double a) => ((delegate* unmanaged<nint, nint, double, double, double, double, nint>)send)(o, Sel(s), r, g, b, a);
    public static nint Send(nint o, string s, nint url, nint policy, double timeout) => ((delegate* unmanaged<nint, nint, nint, nint, double, nint>)send)(o, Sel(s), url, policy, timeout);
    public static bool Bool(nint o, string s) => ((delegate* unmanaged<nint, nint, byte>)send)(o, Sel(s)) != 0;
    public static bool Bool(nint o, string s, nint a) => ((delegate* unmanaged<nint, nint, nint, byte>)send)(o, Sel(s), a) != 0;
    public static bool Bool(nint o, string s, nint a, nint b) => ((delegate* unmanaged<nint, nint, nint, nint, byte>)send)(o, Sel(s), a, b) != 0;
    public static bool Bool(nint o, string s, nint a, nint b, nint c) => ((delegate* unmanaged<nint, nint, nint, nint, nint, byte>)send)(o, Sel(s), a, b, c) != 0;
    public static NSPoint Point(nint o, string s) => ((delegate* unmanaged<nint, nint, NSPoint>)send)(o, Sel(s));
    public static NSRect Rect(nint o, string s) => ((delegate* unmanaged<nint, nint, NSRect>)sendRect)(o, Sel(s));
    public static nint New(string cls) => Send(Send(Class(cls), "alloc"), "init");
    public static bool Can(nint o, string s) => Bool(o, "respondsToSelector:", Sel(s));

    /// <summary>自動で片づく NSString。</summary>
    public static nint Str(string s) { fixed (char* p = s) return Send(Send(Send(Class("NSString"), "alloc"), "initWithCharacters:length:", (nint)p, s.Length), "autorelease"); }
    public static string? Str(nint s) => s == 0 ? null : Marshal.PtrToStringUTF8(Send(s, "UTF8String"));
    public static nint Url(string s) => Send(Class("NSURL"), "URLWithString:", Str(s));

    /// <summary>親クラスのやり方を呼ぶ。</summary>
    [StructLayout(LayoutKind.Sequential)] struct Super { public nint Me, Class; }
    [DllImport(Lib, EntryPoint = "objc_msgSendSuper")] static extern byte SendSuper(Super* s, nint sel, nint a);
    public static byte ToSuper(nint me, string parent, string s, nint a) { var x = new Super { Me = me, Class = Class(parent) }; return SendSuper(&x, Sel(s), a); }

    /// <summary>新しいクラスを作る。</summary>
    public static nint Define(string name, string parent, params (string Sel, nint Imp, string Types)[] methods)
    {
        var c = objc_allocateClassPair(Class(parent), name, 0);
        foreach (var m in methods) class_addMethod(c, Sel(m.Sel), m.Imp, m.Types);
        objc_registerClassPair(c);
        return c;
    }

    /// <summary>裏のスレッドで Mac の部品を使うとき、あとで片づくようにする。</summary>
    public static T Pool<T>(Func<T> f) { var p = objc_autoreleasePoolPush(); try { return f(); } finally { objc_autoreleasePoolPop(p); } }

    // ===================== ブロック (あとで呼んでもらう関数) =====================
    [StructLayout(LayoutKind.Sequential)] struct Block { public nint Isa; public int Flags, Reserved; public nint Invoke, Descriptor; }
    static readonly ConcurrentDictionary<nint, nint> blocks = new();
    /// <summary>何も抱えないブロック。関数 1 つにつき 1 つだけ作って、ずっと使う。</summary>
    public static nint MakeBlock(nint invoke) => blocks.GetOrAdd(invoke, static f =>
    {
        var d = (nint*)NativeMemory.Alloc(2, (nuint)sizeof(nint)); d[0] = 0; d[1] = sizeof(Block);
        var b = (Block*)NativeMemory.Alloc((nuint)sizeof(Block));
        *b = new() { Isa = NativeLibrary.GetExport(NativeLibrary.Load("/usr/lib/libSystem.B.dylib"), "_NSConcreteGlobalBlock"), Flags = 1 << 28, Invoke = f, Descriptor = (nint)d };
        return (nint)b;
    });
    public static void Call(nint block, nint arg) => ((delegate* unmanaged<nint, nint, void>)((Block*)block)->Invoke)(block, arg);
    public static void Call(nint block) => ((delegate* unmanaged<nint, void>)((Block*)block)->Invoke)(block);
}
