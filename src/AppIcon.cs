namespace Toieba;

/// <summary>
/// トイエバのアイコン (toieba.ico) を、使う場所の大きさで取り出す。
/// Icon.ExtractAssociatedIcon は 32x32 の 1 枚しか返さず、トレイなどで縮めてぼやけるので使わない。
/// ico には 16x16 用に描いた絵も入っているので、大きさを指定すればその絵がそのまま出る。
/// </summary>
static class AppIcon
{
    static Stream Open() =>
        typeof(AppIcon).Assembly.GetManifestResourceStream("Toieba.toieba.ico")
        ?? throw new InvalidOperationException("toieba.ico is not embedded");

    /// <summary>すべての大きさを持ったアイコン (ウィンドウ用: タイトルバーと Alt+Tab で合う大きさが使われる)</summary>
    public static Icon All()
    {
        using var s = Open();
        return new Icon(s);
    }

    /// <summary>指定した大きさにいちばん近い絵のアイコン</summary>
    public static Icon Sized(Size size)
    {
        using var s = Open();
        return new Icon(s, size);
    }
}
