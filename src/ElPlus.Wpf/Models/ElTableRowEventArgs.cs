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

/// <summary>表格行选中事件参数（select / select-all）。</summary>
public sealed class ElTableSelectionEventArgs : EventArgs
{
    /// <summary>初始化行选中事件参数。</summary>
    /// <param name="row">行数据对象；全选事件时为 null。</param>
    /// <param name="rowIndex">行在视图中的索引；全选事件时为 -1。</param>
    /// <param name="isSelected">是否选中。</param>
    /// <param name="isAllSelected">是否为全选 / 取消全选事件。</param>
    public ElTableSelectionEventArgs(object? row, int rowIndex, bool isSelected, bool isAllSelected = false)
    {
        Row = row;
        RowIndex = rowIndex;
        IsSelected = isSelected;
        IsAllSelected = isAllSelected;
    }

    /// <summary>行数据对象；全选事件时为 null。</summary>
    public object? Row { get; }

    /// <summary>行在视图中的索引；全选事件时为 -1。</summary>
    public int RowIndex { get; }

    /// <summary>是否选中。</summary>
    public bool IsSelected { get; }

    /// <summary>是否为全选 / 取消全选事件。</summary>
    public bool IsAllSelected { get; }
}

/// <summary>表格单元格事件参数（cell-click / header-click 等）。</summary>
public sealed class ElTableCellEventArgs : EventArgs
{
    /// <summary>初始化单元格事件参数。</summary>
    /// <param name="row">行数据对象；表头事件时为 null。</param>
    /// <param name="rowIndex">行在视图中的索引；表头事件时为 -1。</param>
    /// <param name="column">列定义；非数据列时为 null。</param>
    /// <param name="columnIndex">列在 <see cref="ElTable.Columns"/> 中的索引；找不到时为 -1。</param>
    public ElTableCellEventArgs(object? row, int rowIndex, ElTableColumn? column, int columnIndex)
    {
        Row = row;
        RowIndex = rowIndex;
        Column = column;
        ColumnIndex = columnIndex;
    }

    /// <summary>行数据对象；表头事件时为 null。</summary>
    public object? Row { get; }

    /// <summary>行在视图中的索引；表头事件时为 -1。</summary>
    public int RowIndex { get; }

    /// <summary>列定义；非数据列时为 null。</summary>
    public ElTableColumn? Column { get; }

    /// <summary>列在 <see cref="ElTable.Columns"/> 中的索引；找不到时为 -1。</summary>
    public int ColumnIndex { get; }
}

/// <summary>默认排序配置（对应 Element Plus <c>default-sort</c>）。</summary>
public sealed class ElTableSortOption
{
    /// <summary>列绑定路径、排序路径或表头文本。</summary>
    public string? Prop { get; set; }

    /// <summary>排序方向，默认 <see cref="ElTableSortOrder.Ascending"/>。</summary>
    public ElTableSortOrder Order { get; set; } = ElTableSortOrder.Ascending;
}

/// <summary>行拖拽排序事件参数（row-drop）。</summary>
public sealed class ElTableRowDropEventArgs : EventArgs
{
    /// <summary>初始化行拖拽事件参数。</summary>
    /// <param name="sourceIndex">拖拽源行索引。</param>
    /// <param name="targetIndex">放置目标行索引。</param>
    public ElTableRowDropEventArgs(int sourceIndex, int targetIndex)
    {
        SourceIndex = sourceIndex;
        TargetIndex = targetIndex;
    }

    /// <summary>拖拽源行索引。</summary>
    public int SourceIndex { get; }

    /// <summary>放置目标行索引。</summary>
    public int TargetIndex { get; }
}

/// <summary>表格排序变化事件参数。</summary>
public sealed class ElTableSortEventArgs : EventArgs
{
    /// <summary>初始化排序事件参数。</summary>
    /// <param name="column">排序列。</param>
    /// <param name="order">新的排序方向。</param>
    public ElTableSortEventArgs(ElTableColumn? column, ElTableSortOrder order)
    {
        Column = column;
        Order = order;
    }

    /// <summary>排序列；清除排序时为 null。</summary>
    public ElTableColumn? Column { get; }

    /// <summary>新的排序方向。</summary>
    public ElTableSortOrder Order { get; }
}
