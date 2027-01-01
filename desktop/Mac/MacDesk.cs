using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security;
using Avalonia.Threading;
using static Toieba.Mac.ObjC;

namespace Toieba.Mac;

/// <summary>Mac でのやり方。</summary>
sealed unsafe class MacDesk : IDesk
{
    const string Id = "com.super-hiko14.toieba-app";

    /// <summary>画面の言葉は、Mac の「優先する言語」に合わせる (.NET は Finder から開いたとき、これを見てくれない)。</summary>
    public static void Prepare()
    {
        Framework("AppKit");
        var langs = Send(Class("NSLocale"), "preferredLanguages");
        if (Send(langs, "count") == 0 || ObjC.Str(Send(langs, "objectAtIndex:", 0)) is not { } first) return;
        try { CultureInfo.CurrentUICulture = CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo(first.StartsWith("ja") ? "ja" : "en"); } catch (CultureNotFoundException) { }
    }

    public IBox NewBox(Uri page) => new MacBox(page);
    public IHotkey NewHotkey() => new MacHotkey();

    // ===================== コピー =====================
    public bool CopyText(string text, bool secret)
    {
        var p = Send(Class("NSPasteboard"), "generalPasteboard");
        Send(p, "clearContents");
        bool ok = Bool(p, "setString:forType:", ObjC.Str(text), ObjC.Str("public.utf8-plain-text"));
        // パスワードなどは、クリップボードの履歴のアプリに残さないでもらう印をつける
        if (secret) Bool(p, "setString:forType:", ObjC.Str(""), ObjC.Str("org.nspasteboard.ConcealedType"));
        return ok;
    }

    // ===================== 知らせる =====================
    readonly record struct Note(string Title, string Text, bool Sound);
    static readonly Queue<Note> waiting = new();
    static readonly Dictionary<string, Action?> actions = new();
    static int number;
    static nint center;
    static bool? allowed;

    public void Notify(string title, string text, bool sound, Action? clicked)
    {
        var note = new Note(title, text, sound);
        // 通知センターは、….app として開いたときだけ使える
        if (Send(Send(Class("NSBundle"), "mainBundle"), "bundleIdentifier") == 0) { Simple(note); return; }
        if (center == 0)
        {
            Framework("UserNotifications");
            center = Send(Class("UNUserNotificationCenter"), "currentNotificationCenter");
            Send(center, "setDelegate:", Send(Send(Define("ToiebaNotes", "NSObject",
                ("userNotificationCenter:willPresentNotification:withCompletionHandler:", (nint)(delegate* unmanaged<nint, nint, nint, nint, nint, void>)&OnShow, "v@:@@@?"),
                ("userNotificationCenter:didReceiveNotificationResponse:withCompletionHandler:", (nint)(delegate* unmanaged<nint, nint, nint, nint, nint, void>)&OnClick, "v@:@@@?")), "alloc"), "init"));
        }
        actions["toieba-" + (number + waiting.Count + 1)] = clicked;
        waiting.Enqueue(note);
        // 許可は 1 度だけ聞かれる。そのあとは、いつも前の答えが返ってくる
        Send(center, "requestAuthorizationWithOptions:completionHandler:", 2 | 4, MakeBlock((nint)(delegate* unmanaged<nint, byte, nint, void>)&OnAllowed));
    }

    [UnmanagedCallersOnly] static void OnAllowed(nint block, byte yes, nint error) => Dispatcher.UIThread.Post(() =>
    {
        allowed = yes != 0;
        while (waiting.TryDequeue(out var n))
        {
            number++;
            if (allowed == false) { Simple(n); continue; }
            var c = Send(New("UNMutableNotificationContent"), "autorelease");
            Send(c, "setTitle:", ObjC.Str(n.Title));
            Send(c, "setBody:", ObjC.Str(n.Text));
            if (n.Sound) Send(c, "setSound:", Send(Class("UNNotificationSound"), "defaultSound"));
            Send(center, "addNotificationRequest:withCompletionHandler:", Send(Class("UNNotificationRequest"), "requestWithIdentifier:content:trigger:", ObjC.Str("toieba-" + number), c, 0), 0);
        }
    });
    [UnmanagedCallersOnly] static void OnShow(nint o, nint s, nint c, nint note, nint done) => Call(done, 1 << 1 | 1 << 3 | 1 << 4);   // 音、一覧、バナー
    [UnmanagedCallersOnly] static void OnClick(nint o, nint s, nint c, nint response, nint done)
    {
        var id = ObjC.Str(Send(Send(Send(response, "notification"), "request"), "identifier"));
        Call(done);
        Dispatcher.UIThread.Post(() => { if (id != null && actions.Remove(id, out var a)) a?.Invoke(); });
    }

    /// <summary>このアプリからの通知が使えないとき。Mac に最初から入っているスクリプトの仕組みで出す (押しても何も開かない)。</summary>
    static void Simple(Note n)
    {
        if (n.Sound) Send(Send(Class("NSSound"), "soundNamed:", ObjC.Str("Glass")), "play");
        try { Process.Start("/usr/bin/osascript", ["-e", "on run a", "-e", "display notification (item 2 of a) with title (item 1 of a)", "-e", "end run", n.Title, n.Text])?.Dispose(); } catch (Exception) { }
    }

    // ===================== 起動時に開始 =====================
    static string AgentFile => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library/LaunchAgents", Id + ".plist");
    public bool AutoStart
    {
        get => File.Exists(AgentFile);
        set
        {
            try
            {
                if (!value) { File.Delete(AgentFile); return; }
                // ダウンロードしたまま開いていると、毎回ちがう仮の場所から動く。そこを覚えても次は開けない
                if (Environment.ProcessPath is not { } exe || exe.Contains("/AppTranslocation/")) return;
                Directory.CreateDirectory(Path.GetDirectoryName(AgentFile)!);
                File.WriteAllText(AgentFile, $"""
                    <?xml version="1.0" encoding="UTF-8"?>
                    <!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
                    <plist version="1.0"><dict>
                      <key>Label</key><string>{Id}</string>
                      <key>ProgramArguments</key><array><string>{SecurityElement.Escape(exe)}</string><string>--background</string></array>
                      <key>AssociatedBundleIdentifiers</key><string>{Id}</string>
                      <key>RunAtLoad</key><true/>
                      <key>ProcessType</key><string>Interactive</string>
                    </dict></plist>

                    """);
            }
            catch (Exception) { }
        }
    }

    public void Open(string target) => Process.Start("/usr/bin/open", [target])?.Dispose();
}
