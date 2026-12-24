namespace ElPlus;

/// <summary>表格列类型，对应 Element Plus <c>el-table-column</c> 的 <c>type</c>。</summary>
public enum ElTableColumnType
{
    /// <summary>普通数据列（默认）。</summary>
    Default,

    /// <summary>选择列（渲染复选框）。</summary>
    Selection,

    /// <summary>展开列（渲染展开 / 收起按钮）。</summary>
    Expand,

    /// <summary>索引列（渲染从 1 开始的行号）。</summary>
    Index,
}

/// <summary>树形表格字段映射，对应 Element Plus <c>el-table</c> 的 <c>tree-props</c>。</summary>
public sealed class ElTableTreeProps
{
    /// <summary>子节点集合字段名，默认 “Children”。</summary>
    public string ChildrenPath { get; set; } = "Children";

    /// <summary>是否拥有子节点的字段名；为空时按 <see cref="ChildrenPath"/> 是否有元素判断，默认 “HasChildren”。</summary>
    public string HasChildrenPath { get; set; } = "HasChildren";
}

/// <summary>单元格合并策略的返回值（行列跨度），对应 Element Plus <c>span-method</c> 返回对象。</summary>
public readonly struct ElTableSpan
{
    /// <summary>初始化合并跨度。</summary>
    /// <param name="rowSpan">跨行数；0 表示不渲染该单元格。</param>
    /// <param name="columnSpan">跨列数；0 表示不渲染该单元格。</param>
    public ElTableSpan(int rowSpan, int columnSpan)
    {
        RowSpan = rowSpan;
        ColumnSpan = columnSpan;
    }

    /// <summary>纵向跨度（跨行数）；0 表示不渲染该单元格。</summary>
    public int RowSpan { get; }

    /// <summary>横向跨度（跨列数）；0 表示不渲染该单元格。</summary>
    public int ColumnSpan { get; }

    /// <summary>默认跨度（1 行 1 列）。</summary>
    public static ElTableSpan Default => new(1, 1);

    /// <summary>不渲染该单元格。</summary>
    public static ElTableSpan Empty => new(0, 0);
}

/// <summary>单元格合并策略的入参。</summary>
public sealed class ElTableCellContext
{
    /// <summary>初始化单元格合并入参。</summary>
    /// <param name="row">行数据。</param>
    /// <param name="rowIndex">行索引。</param>
    /// <param name="columnIndex">列索引（可见列从左到右，从 0 开始）。</param>
    /// <param name="column">列定义；选择列 / 展开列时为 null。</param>
    public ElTableCellContext(object? row, int rowIndex, int columnIndex, ElTableColumn? column)
    {
        Row = row;
        RowIndex = rowIndex;
        ColumnIndex = columnIndex;
        Column = column;
    }

    /// <summary>行数据。</summary>
    public object? Row { get; }

    /// <summary>行索引。</summary>
    public int RowIndex { get; }

    /// <summary>列索引。</summary>
    public int ColumnIndex { get; }

    /// <summary>列定义。</summary>
    public ElTableColumn? Column { get; }
}

/// <summary>合计行方法的入参。</summary>
public sealed class ElTableSummaryContext
{
    /// <summary>初始化合计行入参。</summary>
    /// <param name="columns">可见数据列（从左到右）。</param>
    /// <param name="data">当前视图行数据（已应用筛选 / 排序）。</param>
    public ElTableSummaryContext(IReadOnlyList<ElTableColumn> columns, IReadOnlyList<object?> data)
    {
        Columns = columns;
        Data = data;
    }

    /// <summary>可见数据列。</summary>
    public IReadOnlyList<ElTableColumn> Columns { get; }

    /// <summary>当前视图行数据。</summary>
    public IReadOnlyList<object?> Data { get; }
}
