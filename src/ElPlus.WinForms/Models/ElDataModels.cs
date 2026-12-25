namespace ElPlus.WinForms;

/// <summary>步骤状态，对应 Element Plus <c>el-step</c>。</summary>
public enum ElStepStatus
{
    /// <summary>等待中。</summary>
    Wait,

    /// <summary>进行中。</summary>
    Process,

    /// <summary>已完成（默认）。</summary>
    Finish,

    /// <summary>错误。</summary>
    Error,

    /// <summary>成功。</summary>
    Success,
}

/// <summary>步骤条排列方向，对应 Element Plus <c>el-steps</c> 的 <c>direction</c>。</summary>
public enum ElStepsDirection
{
    /// <summary>水平排列（默认）。</summary>
    Horizontal,

    /// <summary>垂直排列。</summary>
    Vertical,
}

/// <summary>时间线节点类型（决定圆点颜色）。</summary>
public enum ElTimelineItemType
{
    /// <summary>默认主色。</summary>
    Primary,

    /// <summary>成功色。</summary>
    Success,

    /// <summary>警告色。</summary>
    Warning,

    /// <summary>危险色。</summary>
    Danger,

    /// <summary>信息色。</summary>
    Info,
}

/// <summary>表格列对齐方式。</summary>
public enum ElTableColumnAlign
{
    /// <summary>左对齐（默认）。</summary>
    Left,

    /// <summary>居中。</summary>
    Center,

    /// <summary>右对齐。</summary>
    Right,
}

/// <summary>步骤条目模型，用于 <see cref="ElSteps.Items"/>。</summary>
public sealed class ElStep
{
    /// <summary>初始化步骤条目。</summary>
    public ElStep()
    {
    }

    /// <summary>初始化步骤条目。</summary>
    /// <param name="title">标题。</param>
    /// <param name="description">描述。</param>
    public ElStep(string title, string? description = null)
    {
        Title = title;
        Description = description;
    }

    /// <summary>标题，默认空字符串。</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>描述文本，默认 null。</summary>
    public string? Description { get; set; }

    /// <summary>覆盖状态；为 null 时由 <see cref="ElSteps.Active"/> 推导，默认 null。</summary>
    public ElStepStatus? Status { get; set; }
}

/// <summary>时间线条目模型，用于 <see cref="ElTimeline.Items"/>。</summary>
public sealed class ElTimelineItem
{
    /// <summary>初始化时间线条目。</summary>
    public ElTimelineItem()
    {
    }

    /// <summary>初始化时间线条目。</summary>
    /// <param name="content">内容文本。</param>
    /// <param name="timestamp">时间戳文本。</param>
    public ElTimelineItem(string content, string? timestamp = null)
    {
        Content = content;
        Timestamp = timestamp;
    }

    /// <summary>内容文本，默认空字符串。</summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>时间戳文本，默认 null。</summary>
    public string? Timestamp { get; set; }

    /// <summary>节点类型（圆点颜色），默认 <see cref="ElTimelineItemType.Primary"/>。</summary>
    public ElTimelineItemType Type { get; set; } = ElTimelineItemType.Primary;

    /// <summary>是否空心圆点，默认 false。</summary>
    public bool Hollow { get; set; }
}

/// <summary>描述列表条目模型，用于 <see cref="ElDescriptions.Items"/>。</summary>
public sealed class ElDescriptionsItem
{
    /// <summary>初始化描述条目。</summary>
    public ElDescriptionsItem()
    {
    }

    /// <summary>初始化描述条目。</summary>
    /// <param name="label">标签。</param>
    /// <param name="value">内容文本。</param>
    /// <param name="span">跨列数（最小为 1）。</param>
    public ElDescriptionsItem(string label, string? value = null, int span = 1)
    {
        Label = label;
        Value = value;
        Span = span;
    }

    /// <summary>标签文本，默认空字符串。</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>内容文本，默认 null。</summary>
    public string? Value { get; set; }

    /// <summary>跨列数（最小为 1），默认 1。</summary>
    public int Span { get; set; } = 1;
}

/// <summary>树节点模型，用于 <see cref="ElTree.Nodes"/>。</summary>
public sealed class ElTreeNode
{
    /// <summary>初始化树节点。</summary>
    public ElTreeNode()
    {
    }

    /// <summary>初始化树节点。</summary>
    /// <param name="text">节点文本。</param>
    public ElTreeNode(string text)
    {
        Text = text;
    }

    /// <summary>节点显示文本，默认空字符串。</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>节点标签，<see cref="Text"/> 的别名（对齐 Element Plus <c>label</c>），默认空字符串。</summary>
    public string Label
    {
        get => Text;
        set => Text = value ?? string.Empty;
    }

    /// <summary>节点值，默认 null；为 null 时回退到 <see cref="Text"/>。</summary>
    public object? Value { get; set; }

    /// <summary>子节点集合。</summary>
    public List<ElTreeNode> Children { get; } = new();

    /// <summary>是否展开，默认 false。</summary>
    public bool IsExpanded { get; set; }

    /// <summary>是否为当前选中节点，默认 false。</summary>
    public bool IsSelected { get; set; }

    /// <summary>是否正在加载子节点（懒加载中），默认 false。</summary>
    public bool IsLoading { get; set; }

    /// <summary>是否被勾选（<see cref="ElTree.Checkable"/> 为 true 时生效），默认 false。</summary>
    public bool IsChecked { get; set; }

    /// <summary>是否为半选（部分子节点被勾选），默认 false。</summary>
    public bool IsIndeterminate { get; set; }

    /// <summary>是否禁用选择，默认 false。</summary>
    public bool Disabled { get; set; }

    /// <summary>是否禁用选择，<see cref="Disabled"/> 的别名（对齐 Element Plus <c>disabled</c>），默认 false。</summary>
    public bool IsDisabled
    {
        get => Disabled;
        set => Disabled = value;
    }

    /// <summary>绑定的业务数据对象（<see cref="ElTree.LoadData"/> 装入时保留原始项），默认 null。</summary>
    public object? Data { get; set; }

    /// <summary>节点层级深度，由树在重建可见列表时写入，根节点为 0，默认 0。</summary>
    public int Depth { get; set; }

    private bool? _isLeaf;

    /// <summary>
    /// 是否叶子节点，默认 null（由 <see cref="Children"/> 推断）。
    /// 显式设为 false 表示「有子节点但尚未加载」，用于懒加载场景（对齐 Element Plus <c>isLeaf</c>）。
    /// </summary>
    public bool? IsLeaf
    {
        get => _isLeaf;
        set => _isLeaf = value;
    }

    /// <summary>是否可能有子节点：已有子节点，或显式声明 <see cref="IsLeaf"/> 为 false。</summary>
    public bool HasChildren => Children.Count > 0 || IsLeaf == false;

    /// <summary>节点实际值：<see cref="Value"/> 为 null 时回退到 <see cref="Text"/>。</summary>
    public object EffectiveValue => Value ?? Text;

    /// <summary>返回节点文本。</summary>
    public override string ToString() => Text;
}

/// <summary>表格列定义，用于 <see cref="ElTable.Columns"/>。</summary>
public sealed class ElTableColumn
{
    /// <summary>初始化列。</summary>
    public ElTableColumn()
    {
    }

    /// <summary>初始化列。</summary>
    /// <param name="header">表头文本。</param>
    /// <param name="propertyName">按反射读取的行属性 / 字段名。</param>
    /// <param name="width">列宽（DIP）；小于等于 0 表示参与自适应填充。</param>
    public ElTableColumn(string header, string? propertyName = null, int width = 0)
    {
        Header = header;
        PropertyName = propertyName;
        Width = width;
    }

    /// <summary>表头文本，默认空字符串。</summary>
    public string Header { get; set; } = string.Empty;

    /// <summary>绑定属性 / 字段名（支持点路径，如 <c>User.Name</c>），默认 null。</summary>
    public string? PropertyName { get; set; }

    /// <summary>自定义单元格文本取值器；设置后优先于 <see cref="PropertyName"/>，默认 null。</summary>
    public Func<object, string?>? TextSelector { get; set; }

    /// <summary>自定义排序取值器；未设置时使用 <see cref="PropertyName"/> 解析结果，默认 null。</summary>
    public Func<object, object?>? SortSelector { get; set; }

    /// <summary>列宽（DIP）；小于等于 0 表示参与自适应剩余宽度，默认 0。</summary>
    public int Width { get; set; }

    /// <summary>单元格对齐方式，默认左对齐。</summary>
    public ElTableColumnAlign Align { get; set; } = ElTableColumnAlign.Left;

    /// <summary>是否可排序，默认 false。</summary>
    public bool Sortable { get; set; }

    /// <summary>格式化单元格文本；设置后作用于最终显示文本，默认 null。</summary>
    public Func<string?, string?>? Formatter { get; set; }

    /// <summary>是否显示该列，默认 true。</summary>
    public bool IsVisible
    {
        get => _isVisible;
        set { if (_isVisible == value) return; _isVisible = value; OnChanged?.Invoke(); }
    }

    private bool _isVisible = true;

    /// <summary>当前排序列的排序方向，默认 <see cref="ElTableSortOrder.None"/>。</summary>
    public ElTableSortOrder SortOrder { get; set; } = ElTableSortOrder.None;

    /// <summary>列筛选允许的值集合；非 null 时仅显示匹配行，默认 null。</summary>
    public System.Collections.IList? FilteredValue
    {
        get => _filteredValue;
        set { if (ReferenceEquals(_filteredValue, value)) return; _filteredValue = value; OnChanged?.Invoke(); }
    }

    private System.Collections.IList? _filteredValue;

    /// <summary>自定义列筛选谓词；设置后优先于 <see cref="FilteredValue"/>，默认 null。</summary>
    public Func<object?, bool>? FilterPredicate
    {
        get => _filterPredicate;
        set { if (ReferenceEquals(_filterPredicate, value)) return; _filterPredicate = value; OnChanged?.Invoke(); }
    }

    private Func<object?, bool>? _filterPredicate;

    internal Action? OnChanged { get; set; }
}

/// <summary><see cref="ElTable.CellClick"/> 事件参数。</summary>
public sealed class ElTableCellEventArgs : EventArgs
{
    /// <summary>初始化事件参数。</summary>
    public ElTableCellEventArgs(int rowIndex, int columnIndex, ElTableColumn column, object? item, string? value)
    {
        RowIndex = rowIndex;
        ColumnIndex = columnIndex;
        Column = column;
        Item = item;
        Value = value;
    }

    /// <summary>行索引（按原始数据顺序）。</summary>
    public int RowIndex { get; }

    /// <summary>列索引。</summary>
    public int ColumnIndex { get; }

    /// <summary>列定义。</summary>
    public ElTableColumn Column { get; }

    /// <summary>行数据对象。</summary>
    public object? Item { get; }

    /// <summary>格式化后的单元格文本。</summary>
    public string? Value { get; }
}

/// <summary><see cref="ElTable.RowClick"/> 事件参数。</summary>
public sealed class ElTableRowEventArgs : EventArgs
{
    /// <summary>初始化事件参数。</summary>
    public ElTableRowEventArgs(int rowIndex, object? item)
    {
        RowIndex = rowIndex;
        Item = item;
    }

    /// <summary>行索引（按当前显示顺序）。</summary>
    public int RowIndex { get; }

    /// <summary>行数据对象。</summary>
    public object? Item { get; }
}

/// <summary><see cref="ElTable.SortChanged"/> 事件参数。</summary>
public sealed class ElTableSortEventArgs : EventArgs
{
    /// <summary>初始化事件参数。</summary>
    public ElTableSortEventArgs(ElTableColumn? column, bool ascending)
    {
        Column = column;
        Ascending = ascending;
    }

    /// <summary>触发排序的列。</summary>
    public ElTableColumn? Column { get; }

    /// <summary>是否升序。</summary>
    public bool Ascending { get; }

    /// <summary>排序方向。</summary>
    public ElTableSortOrder Order => Column is null
        ? ElTableSortOrder.None
        : Ascending ? ElTableSortOrder.Ascending : ElTableSortOrder.Descending;
}

/// <summary><see cref="ElTree.NodeSelected"/> 事件参数。</summary>
public sealed class ElTreeNodeEventArgs : EventArgs
{
    /// <summary>初始化事件参数。</summary>
    public ElTreeNodeEventArgs(ElTreeNode node)
    {
        Node = node;
    }

    /// <summary>节点对象。</summary>
    public ElTreeNode Node { get; }
}

/// <summary>分页每页条数变化事件参数。</summary>
public sealed class ElPaginationSizeEventArgs : EventArgs
{
    /// <summary>初始化事件参数。</summary>
    public ElPaginationSizeEventArgs(int pageSize, int currentPage)
    {
        PageSize = pageSize;
        CurrentPage = currentPage;
    }

    /// <summary>新的每页条数。</summary>
    public int PageSize { get; }

    /// <summary>调整后的当前页。</summary>
    public int CurrentPage { get; }
}
