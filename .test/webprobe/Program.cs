using Avalonia; using Avalonia.Controls; using Avalonia.Controls.ApplicationLifetimes; using Avalonia.Themes.Simple;
AppBuilder.Configure<A>().UsePlatformDetect().StartWithClassicDesktopLifetime(args);
class A : Application {
  public override void Initialize() => Styles.Add(new SimpleTheme());
  public override void OnFrameworkInitializationCompleted() {
    if (ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime d) return;
    var w = new Window { Width = 680, Height = 64, Topmost = true, ShowInTaskbar = false, WindowDecorations = WindowDecorations.None, Title = "probe", WindowStartupLocation = WindowStartupLocation.CenterScreen };
    try {
      var v = new NativeWebView();
      v.WebMessageReceived += (_, e) => { Console.WriteLine("msg " + e.Body); if (e.Body is { } b && b.Contains("\"size\"")) { var h = System.Text.Json.JsonDocument.Parse(b).RootElement.GetProperty("height").GetDouble(); w.Height = h; } };
      v.NavigationCompleted += (_, e) => Console.WriteLine("nav " + e.IsSuccess);
      v.AdapterCreated += (_, _) => Console.WriteLine("adapter ok");
      w.Content = v; v.Source = new Uri(d.Args![0]);
    } catch (Exception e) { Console.WriteLine(e); }
    d.MainWindow = w; base.OnFrameworkInitializationCompleted();
  }
}
