namespace ElPlus;

/// <summary>日期面板的视图级别。</summary>
public enum ElDatePanelView
{
    /// <summary>日网格（6 行 × 7 列）。</summary>
    Date,

    /// <summary>月网格（12 个月）。</summary>
    Month,

    /// <summary>年网格（十年）。</summary>
    Year,
}

/// <summary>日期面板中的一个单元格（日 / 月 / 年），由 <see cref="ElDateEngine"/> 生成并绑定到面板模板。</summary>
public sealed class ElDateCell
{
    /// <summary>单元格对应的日期（月单元格为当月 1 日，年单元格为当年 1 月 1 日）。</summary>
    public DateTime Date { get; init; }

    /// <summary>显示文本（日 / “n 月” / 年份）。</summary>
    public string Label { get; init; } = string.Empty;

    /// <summary>所属视图级别。</summary>
    public ElDatePanelView View { get; init; }

    /// <summary>是否属于当前展示的月份 / 年份 / 十年（日期网格中前后月补位为 false）。</summary>
    public bool IsCurrent { get; init; } = true;

    /// <summary>是否为今天（由注入时钟计算）。</summary>
    public bool IsToday { get; init; }

    /// <summary>是否为当前选中值（单选）或范围端点（范围选择）。</summary>
    public bool IsSelected { get; init; }

    /// <summary>是否位于范围内部（不含两个端点）。</summary>
    public bool IsInRange { get; init; }

    /// <summary>是否为范围起点。</summary>
    public bool IsRangeStart { get; init; }

    /// <summary>是否为范围终点。</summary>
    public bool IsRangeEnd { get; init; }

    /// <summary>是否被禁用（由 DisabledDate 判定）。</summary>
    public bool IsDisabled { get; init; }

    /// <summary>单元格附加类名（由 <c>CellClassName</c> / <c>DateCellClassName</c> 回调计算），默认空字符串。</summary>
    public string ClassName { get; init; } = string.Empty;
}
