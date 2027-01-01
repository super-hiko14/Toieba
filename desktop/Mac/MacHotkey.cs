using System.Runtime.InteropServices;
using Avalonia.Threading;

namespace Toieba.Mac;

/// <summary>どこからでも呼び出すキー (Mac)。アクセシビリティの許可はいらないやり方。</summary>
sealed unsafe class MacHotkey : IHotkey
{
    const string Carbon = "/System/Library/Frameworks/Carbon.framework/Carbon";
    [StructLayout(LayoutKind.Sequential)] struct Kind { public uint Class, Event; }
    [StructLayout(LayoutKind.Sequential)] struct Id { public uint Signature, Number; }
    [DllImport(Carbon)] static extern nint GetApplicationEventTarget();
    [DllImport(Carbon)] static extern int InstallEventHandler(nint target, nint handler, nuint count, Kind* kinds, nint data, nint* made);
    [DllImport(Carbon)] static extern int RegisterEventHotKey(uint key, uint mods, Id id, nint target, uint options, out nint made);
    [DllImport(Carbon)] static extern int UnregisterEventHotKey(nint key);

    static MacHotkey? me;
    nint key;
    public event Action? Pressed;

    public MacHotkey()
    {
        me = this;
        var kind = new Kind { Class = 0x6B657962, Event = 5 };   // 'keyb', kEventHotKeyPressed
        InstallEventHandler(GetApplicationEventTarget(), (nint)(delegate* unmanaged<nint, nint, nint, int>)&OnKey, 1, &kind, 0, null);
    }

    public Task<string?> RegisterAsync(string hotkey)
    {
        Unregister();
        if (KeyCodes.Read(hotkey) is not { } k) return Task.FromResult<string?>(null);
        uint mods = (k.Mods.HasFlag(KeyCodes.Mods.Meta) ? 256u : 0) | (k.Mods.HasFlag(KeyCodes.Mods.Shift) ? 512u : 0) | (k.Mods.HasFlag(KeyCodes.Mods.Alt) ? 2048u : 0) | (k.Mods.HasFlag(KeyCodes.Mods.Ctrl) ? 4096u : 0);
        return Task.FromResult(RegisterEventHotKey((uint)k.Code, mods, new Id { Signature = 0x746F6965, Number = 1 }, GetApplicationEventTarget(), 0, out key) == 0 ? hotkey : null);
    }

    public void Unregister() { if (key != 0) UnregisterEventHotKey(key); key = 0; }
    public void Dispose() => Unregister();

    [UnmanagedCallersOnly] static int OnKey(nint next, nint e, nint data) { Dispatcher.UIThread.Post(() => me?.Pressed?.Invoke()); return 0; }
}
