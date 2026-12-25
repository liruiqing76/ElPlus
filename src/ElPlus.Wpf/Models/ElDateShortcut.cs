namespace ElPlus;

/// <summary>
/// 日期选择器快捷选项，对应 Element Plus 的 <c>shortcuts</c>。
/// <see cref="Resolver"/> 接收当前「今天」（来自 <see cref="ElClock.Today"/>），返回起始日期与可选结束日期。
/// </summary>
public sealed class ElDateShortcut
{
    /// <summary>快捷项显示文本。</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>解析快捷项对应的日期或日期范围；参数为当前「今天」。</summary>
    public Func<DateTime, (DateTime Start, DateTime? End)>? Resolver { get; set; }

    /// <summary>创建一个单选快捷项。</summary>
    /// <param name="label">显示文本。</param>
    /// <param name="select">根据今天计算目标日期。</param>
    public static ElDateShortcut Create(string label, Func<DateTime, DateTime> select) =>
        new() { Label = label, Resolver = today => (select(today), null) };

    /// <summary>创建一个范围快捷项。</summary>
    /// <param name="label">显示文本。</param>
    /// <param name="select">根据今天计算起止日期。</param>
    public static ElDateShortcut CreateRange(string label, Func<DateTime, (DateTime Start, DateTime End)> select) =>
        new() { Label = label, Resolver = today => { var (start, end) = select(today); return (start, end); } };
}
