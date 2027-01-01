using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Simple;
using Toieba.Ui;

AppBuilder.Configure<PreviewApp>().UsePlatformDetect().StartWithClassicDesktopLifetime(args);

sealed class PreviewApp : Application
{
    public override void Initialize() => Styles.Add(new SimpleTheme());
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime d) return;
        var a = d.Args ?? [];
        var w = new SettingsWindow(new Sample(a));
        if (a.Contains("found")) w.SetFound(new UpdateInfo("1.1.0", "タイマーを止めたり、続きから動かしたりできるようになりました。"));
        d.MainWindow = w;
        base.OnFrameworkInitializationCompleted();
    }
}

/// <summary>見本の値。何も保存しない。</summary>
sealed class Sample(string[] a) : ISettingsHost
{
    string? Arg(string k) => a.FirstOrDefault(x => x.StartsWith(k + "="))?[(k.Length + 1)..];
    public System3 System => Arg("os") switch { "mac" => System3.Mac, "linux" => System3.Linux, "windows" => System3.Windows, _ => OperatingSystem.IsWindows() ? System3.Windows : OperatingSystem.IsMacOS() ? System3.Mac : System3.Linux };
    public bool Japanese => !a.Contains("en");
    public string AppName => Japanese ? "トイエバapp" : "Toieba app";
    public string Version => "1.0.0";
    public bool? Dark => a.Contains("dark") ? true : a.Contains("light") ? false : null;
    public string Accent => Arg("accent") ?? "#95af9d";
    public double Round => double.Parse(Arg("round") ?? "1", global::System.Globalization.CultureInfo.InvariantCulture);
    public string Hotkey { get; set; } = a.FirstOrDefault(x => x.StartsWith("key="))?[4..] ?? "Alt+Space";
    public string? ActiveHotkey => a.Contains("taken") ? "Alt+Shift+Space" : Hotkey;
    public string DefaultHotkey => "Alt+Space";
    public Task<bool> TrySetHotkeyAsync(string k) { Console.WriteLine("key " + k); if (!k.EndsWith("+Q")) Hotkey = k; return Task.FromResult(Hotkey == k); }
    public string? Describe(KeyCombo k) => string.Join("+", new[] { k.Ctrl ? "Ctrl" : "", k.Alt ? "Alt" : "", k.Shift ? "Shift" : "", k.Meta ? "Super" : "", k.Key.ToString() }.Where(x => x.Length > 0));
    public void SuspendHotkey() => Console.WriteLine("suspend");
    public void ResumeHotkey() => Console.WriteLine("resume");
    bool apps = true, set = true, fol = true, fil, web = true, auto = true, chk = true; int count = 5, min = 1, hidden = 2; string pre = "f"; bool usage = true;
    static T Log<T>(string n, T v) { Console.WriteLine(n + " " + v); return v; }
    public bool SearchApps { get => apps; set => apps = Log("apps", value); }
    public bool SearchSettings { get => set; set => set = Log("settings", value); }
    public bool SearchFolders { get => fol; set => fol = Log("folders", value); }
    public bool SearchFiles { get => fil; set => fil = Log("files", value); }
    public bool SearchWeb { get => web; set => web = Log("web", value); }
    public int SearchCount { get => count; set => count = Log("count", value); }
    public int SearchMinChars { get => min; set => min = Log("min", value); }
    public string FilePrefix { get => pre; set => pre = Log("prefix", value); }
    public int HiddenCount => hidden;
    public void ResetHidden() => hidden = Log("hidden", 0);
    public bool HasUsage => usage;
    public void ResetUsage() => usage = Log("usage", false);
    public bool AutoStart { get => auto; set => auto = Log("auto", value); }
    public bool CheckUpdates { get => chk; set => chk = Log("check", value); }
    public async Task<UpdateInfo?> CheckUpdateAsync() { Log("update", "check"); await Task.Delay(300); return null; }
    public async Task<string?> InstallUpdateAsync(UpdateInfo i) { Log("update", "install"); await Task.Delay(300); return null; }
    public void Open(Place p) => Log("open", p);
}
