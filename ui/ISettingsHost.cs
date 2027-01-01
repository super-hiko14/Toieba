namespace Toieba.Ui;

public enum System3 { Windows, Mac, Linux }

/// <summary>見つかった新しいバージョン。</summary>
public sealed record UpdateInfo(string Version, string Notes, object? Tag = null);

/// <summary>押されたキーの組み合わせ。</summary>
public sealed record KeyCombo(bool Ctrl, bool Alt, bool Shift, bool Meta, Avalonia.Input.Key Key, Avalonia.Input.PhysicalKey Physical);

public enum Place { Look, DownloadPage, WebVersion, SettingsFile }

/// <summary>
/// 設定画面が本体に頼むこと。画面 (この ui フォルダ) は値を見せて押されたことを伝えるだけで、
/// 保存・キーの登録・更新などは、どれも本体がする。
/// </summary>
public interface ISettingsHost
{
    System3 System { get; }
    bool Japanese { get; }
    string AppName { get; }
    string Version { get; }
    /// <summary>ページの見た目に合わせる。null なら、パソコンの明るさに合わせる。</summary>
    bool? Dark { get; }
    /// <summary>ページのテーマカラー (#rrggbb)。</summary>
    string Accent { get; }
    /// <summary>ページの「角の形」(まるい = 1、ひかえめ = 0.45、四角 = 0.15)。</summary>
    double Round { get; }

    /// <summary>設定してあるキー ("Alt+Space") と、実際に使えているキー (ほかのアプリに取られていたら違うキーか null)。</summary>
    string Hotkey { get; }
    string? ActiveHotkey { get; }
    string DefaultHotkey { get; }
    /// <summary>組み合わせを登録する。使えなければ false で、前のキーのまま。</summary>
    Task<bool> TrySetHotkeyAsync(string hotkey);
    /// <summary>押されたキーを、設定ファイルに書く形にする。使えないキーなら null。</summary>
    string? Describe(KeyCombo combo);
    /// <summary>キーを聞いている間は、登録してあるキーを外しておく。</summary>
    void SuspendHotkey();
    void ResumeHotkey();

    bool SearchApps { get; set; }
    bool SearchSettings { get; set; }
    bool SearchFolders { get; set; }
    bool SearchFiles { get; set; }
    bool SearchWeb { get; set; }
    int SearchCount { get; set; }
    int SearchMinChars { get; set; }
    string FilePrefix { get; set; }

    int HiddenCount { get; }
    void ResetHidden();
    bool HasUsage { get; }
    void ResetUsage();

    bool AutoStart { get; set; }
    bool CheckUpdates { get; set; }

    /// <summary>新しいものがなければ null、確認できなければ例外。</summary>
    Task<UpdateInfo?> CheckUpdateAsync();
    /// <summary>新しい版を入れる。うまくいかなければ理由を返す。</summary>
    Task<string?> InstallUpdateAsync(UpdateInfo info);

    void Open(Place place);
}
