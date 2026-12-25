// 撮影用: 英語の Windows の上で、日本語の Windows と同じ言葉を出させる
using System.Globalization;
internal class StartupHook { public static void Initialize() { var ja = new CultureInfo("ja-JP"); CultureInfo.DefaultThreadCurrentUICulture = ja; CultureInfo.CurrentUICulture = ja; } }
