namespace Toieba;

/// <summary>入力欄の窓。中身はページで、Mac は WKWebView、Linux は WebKitGTK で出す。</summary>
interface IBox
{
    bool Visible { get; }
    /// <summary>いまマウスがある画面に、この高さで出す。</summary>
    void Show(double height);
    void Hide();
    void SetHeight(double height);
    void SetLook(string back, string line, bool dark);
    void Navigate(Uri url);
    void LoadHtml(string html);
    /// <summary>保存してある古いページを捨てる (ブックマークなどの中身は残す)。</summary>
    Task ClearCacheAsync();
    /// <summary>ページへ送る (JSON)。</summary>
    void Post(string json);
    void Close();

    /// <summary>ページから届いた連絡 (JSON)。トイエバのページからのものだけ。</summary>
    event Action<string>? Message;
    event Action? Loaded;
    /// <summary>つながらなかった。</summary>
    event Action? Failed;
    /// <summary>ほかの窓をさわった。</summary>
    event Action? LostFocus;
}

/// <summary>どこからでも呼び出すキー。</summary>
interface IHotkey : IDisposable
{
    event Action? Pressed;
    /// <summary>登録できたら、実際に使えるキー。だめなら null。</summary>
    Task<string?> RegisterAsync(string hotkey);
    void Unregister();
}

/// <summary>パソコンごとにやり方の違うこと。</summary>
interface IDesk
{
    IBox NewBox(Uri page);
    IHotkey NewHotkey();
    bool CopyText(string text, bool secret);
    /// <summary>通知を出す。押されたら clicked。</summary>
    void Notify(string title, string text, bool sound, Action? clicked);
    bool AutoStart { get; set; }
    void Open(string target);
}
