namespace ElPlus;

/// <summary>表格行点击事件参数。</summary>
public sealed class ElTableRowEventArgs : EventArgs
{
    /// <summary>初始化行事件参数。</summary>
    /// <param name="row">行数据对象。</param>
    /// <param name="rowIndex">行在视图中的索引（从 0 开始）。</param>
    public ElTableRowEventArgs(object? row, int rowIndex)
    {
        Row = row;
        RowIndex = rowIndex;
    }

    /// <summary>行数据对象。</summary>
    public object? Row { get; }

    /// <summary>行在视图中的索引（从 0 开始）。</summary>
    public int RowIndex { get; }
}

/// <summary>表格排序变化事件参数。</summary>
public sealed class ElTableSortEventArgs : EventArgs
{
    /// <summary>初始化排序事件参数。</summary>
    /// <param name="column">排序列。</param>
    /// <param name="order">新的排序方向。</param>
    public ElTableSortEventArgs(ElTableColumn column, ElTableSortOrder order)
    {
        Column = column;
        Order = order;
    }

    /// <summary>排序列。</summary>
    public ElTableColumn Column { get; }

    /// <summary>新的排序方向。</summary>
    public ElTableSortOrder Order { get; }
}
