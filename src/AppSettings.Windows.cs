namespace Toieba;

sealed partial class AppSettings
{
    /// <summary>"Ctrl+Alt+Space" のような書き方を RegisterHotKey の引数にする。</summary>
    public static bool TryParseHotkey(string hotkey, out uint modifiers, out uint key)
    {
        modifiers = 0; key = 0;
        foreach (var raw in hotkey.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            switch (raw.ToLowerInvariant())
            {
                case "alt": modifiers |= Native.MOD_ALT; break;
                case "ctrl": case "control": modifiers |= Native.MOD_CONTROL; break;
                case "shift": modifiers |= Native.MOD_SHIFT; break;
                case "win": case "windows": modifiers |= Native.MOD_WIN; break;
                default:
                    if (key != 0 || !Enum.TryParse<Keys>(raw, true, out var k)) return false;
                    key = (uint)(k & Keys.KeyCode);
                    break;
            }
        }
        return key != 0 && modifiers != 0;
    }
}
