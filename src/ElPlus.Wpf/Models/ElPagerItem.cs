namespace ElPlus;

/// <summary>分页器页码项模型（由 <see cref="ElPagination"/> 生成，供模板绑定）。</summary>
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
