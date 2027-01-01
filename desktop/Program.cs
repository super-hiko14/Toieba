using System.Net.Sockets;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Simple;
using Avalonia.Threading;

namespace Toieba;

static class Program
{
    internal static AppSettings Settings = null!;
    internal static string[] Args = [];

    [STAThread]
    static int Main(string[] args)
    {
        Args = args;
        if (args.Contains("--version")) { Console.WriteLine(Product.VersionLabel); return 0; }
        // 二重起動したら、すでに動いているほうに頼んで終わる (--toggle は、パソコンの側でキーを割り当てるとき用)
        var ask = args.FirstOrDefault(a => a is "--quit" or "--toggle" or "--settings" or "--show" or "--background") ?? "--show";
        if (Single.Ask(ask)) return 0;
        if (ask == "--quit") return 0;
        // 手で開いたときは入力欄を出す。パソコンの起動時に開いたとき (--background) は、アイコンだけ
        Settings = AppSettings.Load(args.Contains("--background") || args.Contains("--settings") ? args : [.. args, "--show"]);
        Desk.Prepare();
        var app = AppBuilder.Configure<DeskApp>().UsePlatformDetect()
            .With(new X11PlatformOptions { UseGLibMainLoop = true, WmClass = "toieba-app" })
            .With(new MacOSPlatformOptions { ShowInDock = false, DisableDefaultApplicationMenuItems = true });
        return app.StartWithClassicDesktopLifetime(args, ShutdownMode.OnExplicitShutdown);
    }
}

sealed class DeskApp : Application
{
    Launcher? launcher;

    public override void Initialize()
    {
        Name = Product.Name;
        Styles.Add(new SimpleTheme());
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var life = (IClassicDesktopStyleApplicationLifetime)ApplicationLifetime!;
        launcher = new Launcher(Program.Settings, Desk.Current, () => life.Shutdown());
        Single.Listen(what => Dispatcher.UIThread.Post(() =>
        {
            switch (what)
            {
                case "--quit": launcher.Exit(); break;
                case "--toggle": launcher.Toggle(); break;
                case "--settings": launcher.OpenSettings(); break;
                case "--background": break;
                default: launcher.Show(); break;
            }
        }));
        // Mac で、もう開いているアプリをもう一度開いたとき (Finder や Launchpad から)
        if (this.TryGetFeature<IActivatableLifetime>() is { } again) again.Activated += (_, e) => { if (e.Kind == ActivationKind.Reopen) launcher.Show(); };
        _ = launcher.StartAsync();
        if (Program.Args.Contains("--settings")) launcher.OpenSettings();
        base.OnFrameworkInitializationCompleted();
    }
}

/// <summary>いま動いている OS の <see cref="IDesk"/>。</summary>
static class Desk
{
    public static IDesk Current { get; } = OperatingSystem.IsMacOS() ? new Mac.MacDesk() : new Linux.LinuxDesk();
    /// <summary>画面の部品を使いはじめる前にすること。</summary>
    public static void Prepare() { if (OperatingSystem.IsLinux()) Linux.LinuxDesk.Prepare(); else if (OperatingSystem.IsMacOS()) Mac.MacDesk.Prepare(); }
}

/// <summary>同時に 1 つだけ動かす。あとから開いた分は、先に動いているほうへ頼みごとを渡す。</summary>
static class Single
{
    static string Address => OperatingSystem.IsLinux() && Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR") is { Length: > 0 } run
        ? Path.Combine(run, "toieba-app.sock") : Path.Combine(AppSettings.DataDir, "app.sock");
    static Socket New() => new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);

    public static bool Ask(string what)
    {
        try
        {
            using var s = New();
            s.Connect(new UnixDomainSocketEndPoint(Address));
            s.Send(Encoding.UTF8.GetBytes(what));
            return true;
        }
        catch (SocketException) { return false; }
    }

    public static void Listen(Action<string> asked)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Address)!);
            File.Delete(Address);   // 前に急に終わったときの残り (ここに来た時点で、だれも聞いていない)
            var s = New();
            s.Bind(new UnixDomainSocketEndPoint(Address));
            File.SetUnixFileMode(Address, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            s.Listen(4);
            new Thread(() =>
            {
                var buf = new byte[64];
                while (true)
                {
                    try { using var c = s.Accept(); c.ReceiveTimeout = 2000; asked(Encoding.UTF8.GetString(buf, 0, c.Receive(buf))); }
                    catch (SocketException) { }
                }
            }) { IsBackground = true, Name = "Toieba single" }.Start();
        }
        catch (Exception) { /* 使えない環境では、二重起動を見分けないだけ */ }
    }

    public static void Close() { try { File.Delete(Address); } catch (Exception) { } }
}
