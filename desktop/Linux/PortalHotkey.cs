using System.Text.RegularExpressions;
using Avalonia.Threading;

namespace Toieba.Linux;

/// <summary>
/// 呼び出しキー (Wayland)。アプリが勝手にキーを取ることはできないので、パソコンの側 (GNOME 48 以上、KDE など) に頼む。
/// はじめての組み合わせのときは、パソコンが「このキーを使っていいか」を本人に聞く画面を出す。
/// 頼める相手がいないときは使えない (設定アプリのショートカットに「toieba-app --toggle」を割り当てればよい)。
/// </summary>
sealed class PortalHotkey : IHotkey
{
    const string Name = "org.freedesktop.portal.Desktop", Root = "/org/freedesktop/portal/desktop", Keys = "org.freedesktop.portal.GlobalShortcuts";
    public event Action? Pressed;
    string? session;
    int count;
    bool registered;

    public PortalHotkey() => Bus.Listen(Keys, "Activated", Root, s =>
    {
        if (session != null && s.Contains("'" + session + "'") && s.Contains("'open'")) Dispatcher.UIThread.Post(() => Pressed?.Invoke());
    });

    public async Task<string?> RegisterAsync(string hotkey)
    {
        if (Trigger(hotkey) is not { } trigger) return null;
        if (!registered)
        {
            registered = true;
            // どのアプリかを名乗る (新しい仕組み。古いパソコンでは失敗するが、なくても動く)
            await Bus.CallAsync(Name, Root, "org.freedesktop.host.portal.Registry", "Register", "('toieba-app', @a{sv} {})");
        }
        Unregister();
        var made = await Ask("CreateSession", t => $"({{'handle_token': <'{t}'>, 'session_handle_token': <'{t}'>}},)", 10);
        if (made == null || Regex.Match(made, @"'session_handle': <(?:objectpath )?'([^']+)'>") is not { Success: true } m) return null;
        var mine = session = m.Groups[1].Value;
        var bound = await Ask("BindShortcuts", t => $"(objectpath '{mine}', [('open', {{'description': <{Bus.Q(Product.Japanese ? "入力欄を出す" : "Open Toieba")}>, 'preferred_trigger': <'{trigger}'>}})], '', {{'handle_token': <'{t}'>}})", 300);
        if (bound == null || !bound.Contains("'open'")) { if (session == mine) Unregister(); return null; }
        return hotkey;
    }

    /// <summary>頼んで、返事 (Response の知らせ) を待つ。断られたら null。</summary>
    async Task<string?> Ask(string method, Func<string, string> args, int seconds)
    {
        var token = "toieba" + Environment.ProcessId + "_" + ++count;
        var path = Root + "/request/" + Bus.Me.TrimStart(':').Replace('.', '_') + "/" + token;
        var got = new TaskCompletionSource<string?>();
        var stop = Bus.Listen("org.freedesktop.portal.Request", "Response", path, s => got.TrySetResult(s.StartsWith("(uint32 0,") ? s : null));
        try
        {
            if (await Bus.CallAsync(Name, Root, Keys, method, args(token)) == null) return null;
            return await Task.WhenAny(got.Task, Task.Delay(seconds * 1000)) == got.Task ? got.Task.Result : null;
        }
        finally { stop(); }
    }

    /// <summary>"Alt+Space" を、XDG のショートカットの書き方 ("ALT+space") にする。</summary>
    internal static string? Trigger(string hotkey)
    {
        if (KeyCodes.Read(hotkey) == null) return null;
        return string.Join('+', hotkey.Split('+').Select(k => k.Trim().ToLowerInvariant() switch
        {
            "ctrl" or "control" => "CTRL", "alt" => "ALT", "shift" => "SHIFT", "super" or "meta" or "win" or "cmd" => "LOGO",
            "space" => "space", "enter" => "Return", "tab" => "Tab", "backspace" => "BackSpace", "delete" => "Delete", "escape" => "Escape", "insert" => "Insert", "home" => "Home", "end" => "End",
            "pageup" => "Prior", "pagedown" => "Next", "arrowup" => "Up", "arrowdown" => "Down", "arrowleft" => "Left", "arrowright" => "Right",
            "minus" => "minus", "equal" => "equal", "bracketleft" => "bracketleft", "bracketright" => "bracketright", "backslash" => "backslash", "semicolon" => "semicolon", "quote" => "apostrophe",
            "backquote" => "grave", "comma" => "comma", "period" => "period", "slash" => "slash", "convert" => "Henkan_Mode", "nonconvert" => "Muhenkan",
            var x when x.StartsWith("digit") => x[5..], var x when x.StartsWith("numpad") => "KP_" + x[6..], var x when x.Length == 1 => x, var x => x.ToUpperInvariant(),
        }));
    }

    public void Unregister()
    {
        if (session == null) return;
        _ = Bus.CallAsync(Name, session, "org.freedesktop.portal.Session", "Close", "()");
        session = null;
    }
    public void Dispose() => Unregister();
}
