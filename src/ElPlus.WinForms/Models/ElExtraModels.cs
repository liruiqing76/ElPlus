namespace ElPlus.WinForms;

/// <summary>日历视图级别。</summary>
public enum ElCalendarView
{
    /// <summary>月视图（6×7 日期网格）。</summary>
    Month,

    /// <summary>年视图（12 个月）。</summary>
    Year,

    /// <summary>十年视图（12 个年份）。</summary>
    Decade,
}

/// <summary>颜色选择器输出格式，对应 Element Plus <c>color-format</c>。</summary>
public enum ElColorFormat
{
    /// <summary>十六进制（#RRGGBB / #AARRGGBB），默认。</summary>
    Hex,

    /// <summary>rgb(r, g, b) / rgba(r, g, b, a)。</summary>
    Rgb,

    /// <summary>hsl(h, s%, l%) / hsla(h, s%, l%, a)。</summary>
    Hsl,
}

/// <summary>分页器页码项模型（由 <see cref="ElPagination"/> 生成，对齐 WPF ElPagerItem）。</summary>
public sealed class ElPagerItem
{
    /// <summary>页码（“更多”占位项为 0）。</summary>
    public int PageNumber { get; init; }

    /// <summary>显示文本（页码或省略号）。</summary>
    public string Text { get; init; } = string.Empty;

    /// <summary>是否为省略号占位项。</summary>
    public bool IsMore { get; init; }

    /// <summary>是否为当前页。</summary>
    public bool IsCurrent { get; init; }
}

/// <summary>锚点导航条目，用于 <see cref="ElAnchor"/> 的条目列表。</summary>
public sealed class ElAnchorItem
{
    /// <summary>初始化锚点条目。</summary>
    public ElAnchorItem()
    {
    }

    /// <summary>初始化锚点条目。</summary>
    /// <param name="text">显示文本。</param>
    /// <param name="key">唯一标识；为空时回退到显示文本。</param>
    public ElAnchorItem(string text, string? key = null)
    {
        Text = text;
        Key = key;
    }

    /// <summary>显示文本，默认空字符串。</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>唯一标识；为 null 或空白时使用 <see cref="Text"/>。</summary>
    public string? Key { get; set; }

    /// <summary>附加数据（如目标控件或滚动位置），默认 null。</summary>
    public object? Value { get; set; }

    /// <summary>实际标识：<see cref="Key"/> 为空时回退到 <see cref="Text"/>。</summary>
    public string EffectiveKey => string.IsNullOrWhiteSpace(Key) ? Text : Key!;

    /// <summary>返回显示文本。</summary>
    public override string ToString() => Text;
}
