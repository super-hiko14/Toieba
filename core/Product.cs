using System.Globalization;

namespace Toieba;

/// <summary>アプリの名前・バージョン・ページ。3 つの OS で同じ。</summary>
static class Product
{
    public static bool Japanese { get; } = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ja";
    /// <summary>画面に出すアプリの名前。</summary>
    public static string Name => Japanese ? "トイエバapp" : "Toieba app";
    public const string Publisher = "Super Hiko14";
    public const string DownloadPage = "https://super-hiko14.com/monooki/toieba-app/";
    public static Version Version => typeof(Product).Assembly.GetName().Version ?? new Version(1, 0);
    public static string VersionText => Version.ToString(3);
    /// <summary>画面に出すバージョン。Mac 版と Linux 版は、まだ Beta。</summary>
    public static string VersionLabel => VersionText + (OperatingSystem.IsWindows() ? "" : " Beta");
}
