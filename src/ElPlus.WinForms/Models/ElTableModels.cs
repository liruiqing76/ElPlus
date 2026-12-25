using System.Collections.Generic;

namespace ElPlus.WinForms;

/// <summary>表格行排序方向，对应 Element Plus <c>ascending</c> / <c>descending</c>。</summary>
public enum ElTableSortOrder
{
    /// <summary>不排序。</summary>
    None,

    /// <summary>升序。</summary>
    Ascending,

    /// <summary>降序。</summary>
    Descending,
}

/// <summary>表格默认排序配置，对应 Element Plus <c>default-sort</c>。</summary>
public sealed class ElTableSortOption
{
    /// <summary>初始化默认排序配置。</summary>
    public ElTableSortOption()
    {
    }

    /// <summary>初始化默认排序配置。</summary>
    /// <param name="prop">排序属性名。</param>
    /// <param name="order">排序方向，默认升序。</param>
    public ElTableSortOption(string? prop, ElTableSortOrder order = ElTableSortOrder.Ascending)
    {
        Prop = prop;
        Order = order;
    }

    /// <summary>排序属性名，默认 null。</summary>
    public string? Prop { get; set; }

    /// <summary>排序方向，默认升序。</summary>
    public ElTableSortOrder Order { get; set; } = ElTableSortOrder.Ascending;
}

/// <summary>树形表格配置，对应 Element Plus <c>tree-props</c>。</summary>
public sealed class ElTableTreeProps
{
    /// <summary>子节点集合的属性名，默认 <c>Children</c>。</summary>
    public string ChildrenPath { get; set; } = "Children";

    /// <summary>是否存在子节点的属性名，默认 <c>HasChildren</c>。</summary>
    public string HasChildrenPath { get; set; } = "HasChildren";
}

/// <summary>单元格合并信息，对应 Element Plus <c>span-method</c> 的返回值。</summary>
public readonly struct ElTableSpan
{
    private ElTableSpan(int rowSpan, int columnSpan)
    {
        RowSpan = rowSpan;
        ColumnSpan = columnSpan;
    }

    /// <summary>行跨度。</summary>
    public int RowSpan { get; }

    /// <summary>列跨度。</summary>
    public int ColumnSpan { get; }

    /// <summary>正常单元格（1 行 1 列）。</summary>
    public static ElTableSpan Default => new(1, 1);

    /// <summary>不绘制该单元格（0 行 0 列）。</summary>
    public static ElTableSpan Empty => new(0, 0);

    /// <summary>创建指定跨度的合并信息。</summary>
    /// <param name="rowSpan">行跨度。</param>
    /// <param name="columnSpan">列跨度。</param>
    public static ElTableSpan Create(int rowSpan, int columnSpan) => new(rowSpan, columnSpan);
}

/// <summary>合并单元格回调上下文。</summary>
public sealed class ElTableCellContext
{
    /// <summary>初始化上下文。</summary>
    public ElTableCellContext(object? row, int rowIndex, int columnIndex, ElTableColumn? column)
    {
        Row = row;
        RowIndex = rowIndex;
        ColumnIndex = columnIndex;
        Column = column;
    }

    /// <summary>行数据对象。</summary>
    public object? Row { get; }

    /// <summary>当前显示行索引。</summary>
    public int RowIndex { get; }

    /// <summary>当前显示列索引。</summary>
    public int ColumnIndex { get; }

    /// <summary>列定义。</summary>
    public ElTableColumn? Column { get; }
}

/// <summary>表尾汇总回调上下文。</summary>
public sealed class ElTableSummaryContext
{
    /// <summary>初始化上下文。</summary>
    public ElTableSummaryContext(IReadOnlyList<ElTableColumn> columns, IReadOnlyList<object?> data)
    {
        Columns = columns;
        Data = data;
    }

    /// <summary>可见列集合。</summary>
    public IReadOnlyList<ElTableColumn> Columns { get; }

    /// <summary>当前展示行数据集合。</summary>
    public IReadOnlyList<object?> Data { get; }
}

/// <summary><see cref="ElTable.Select"/> 与 <see cref="ElTable.SelectAllChanged"/> 事件参数。</summary>
public sealed class ElTableSelectionEventArgs : EventArgs
{
    /// <summary>初始化选择事件参数。</summary>
    public ElTableSelectionEventArgs(object? row, int rowIndex, bool isSelected, bool isAllSelected = false)
    {
        Row = row;
        RowIndex = rowIndex;
        IsSelected = isSelected;
        IsAllSelected = isAllSelected;
    }

    /// <summary>目标行数据；全选事件为 null。</summary>
    public object? Row { get; }

    /// <summary>目标行索引；全选事件为 -1。</summary>
    public int RowIndex { get; }

    /// <summary>是否选中。</summary>
    public bool IsSelected { get; }

    /// <summary>是否全选操作。</summary>
    public bool IsAllSelected { get; }
}

/// <summary><see cref="ElTable.RowDrop"/> 事件参数。</summary>
public sealed class ElTableRowDropEventArgs : EventArgs
{
    /// <summary>初始化行拖放事件参数。</summary>
    public ElTableRowDropEventArgs(int sourceIndex, int targetIndex)
    {
        SourceIndex = sourceIndex;
        TargetIndex = targetIndex;
    }

    /// <summary>源行显示索引。</summary>
    public int SourceIndex { get; }

    /// <summary>目标行显示索引。</summary>
    public int TargetIndex { get; }
}
