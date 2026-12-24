namespace ElPlus;

/// <summary>
/// 日期选择器扩展模式（对应 Element Plus 中 <c>type</c> 的 dates / week / monthrange / years）。
/// <see cref="Inherit"/> 表示使用 <see cref="ElDatePicker.Type"/> 的原有取值。
/// </summary>
public enum ElDatePickerMode
{
    /// <summary>沿用 <see cref="ElDatePicker.Type"/> 指定的类型。</summary>
    Inherit,

    /// <summary>多日期选择（dates）。</summary>
    Dates,

    /// <summary>周选择（week）。</summary>
    Week,

    /// <summary>月份范围选择（monthrange）。</summary>
    MonthRange,

    /// <summary>多年份选择（years）。</summary>
    Years,
}

/// <summary>日历视图级别。</summary>
public enum ElCalendarView
{
    /// <summary>月视图（6×7 日期网格）。</summary>
    Month,

    /// <summary>年视图（12 个月）。</summary>
    Year,

    /// <summary>十年视图（10 个年份）。</summary>
    Decade,
}

/// <summary>
/// 级联选择器字段映射（对应 Element Plus <c>props</c>）。
/// 配合 <see cref="ElCascader.ItemsSource"/> 把普通数据对象转换为级联节点。
/// </summary>
public sealed class ElCascaderProps
{
    /// <summary>节点值字段名，默认 <c>Value</c>。</summary>
    public string Value { get; set; } = "Value";

    /// <summary>节点标签字段名，默认 <c>Label</c>。</summary>
    public string Label { get; set; } = "Label";

    /// <summary>子节点集合字段名，默认 <c>Children</c>。</summary>
    public string Children { get; set; } = "Children";

    /// <summary>禁用字段名，默认 <c>Disabled</c>。</summary>
    public string Disabled { get; set; } = "Disabled";

    /// <summary>是否叶子字段名，默认 <c>IsLeaf</c>。</summary>
    public string Leaf { get; set; } = "IsLeaf";

    /// <summary>业务数据字段名；为空时使用数据对象本身，默认 null。</summary>
    public string? Data { get; set; }
}

/// <summary>级联选择器展开触发方式。</summary>
public enum ElCascaderExpandTrigger
{
    /// <summary>点击节点展开，默认。</summary>
    Click,

    /// <summary>鼠标悬停节点展开。</summary>
    Hover,
}

/// <summary>
/// 树形选择器字段映射（对应 Element Plus <c>props</c>）。
/// 配合 <see cref="ElTreeSelect.ItemsSource"/> 把普通数据对象转换为 <see cref="ElTreeNode"/>。
/// </summary>
public sealed class ElTreeSelectProps
{
    /// <summary>显示文本字段名，默认 <c>Label</c>。</summary>
    public string Label { get; set; } = "Label";

    /// <summary>节点值字段名，默认 <c>Value</c>。</summary>
    public string Value { get; set; } = "Value";

    /// <summary>子节点集合字段名，默认 <c>Children</c>。</summary>
    public string Children { get; set; } = "Children";

    /// <summary>禁用字段名，默认 <c>IsDisabled</c>。</summary>
    public string Disabled { get; set; } = "IsDisabled";

    /// <summary>叶子字段名，默认 <c>IsLeaf</c>。</summary>
    public string Leaf { get; set; } = "IsLeaf";

    /// <summary>业务数据字段名；为空时使用数据对象本身，默认 null。</summary>
    public string? Data { get; set; }
}

/// <summary>上传列表展示类型，对应 Element Plus <c>list-type</c>。</summary>
public enum ElUploadListType
{
    /// <summary>文本列表，默认。</summary>
    Text,

    /// <summary>图片列表（横向排列并显示缩略图）。</summary>
    Picture,

    /// <summary>图片卡片列表（横向排列并显示缩略图）。</summary>
    PictureCard,
}

/// <summary>穿梭框右侧（目标）条目的排序方式，对应 Element Plus <c>target-order</c>。</summary>
public enum ElTransferTargetOrder
{
    /// <summary>按源数据顺序，默认。</summary>
    Original,

    /// <summary>按移入顺序追加到末尾。</summary>
    Push,

    /// <summary>按移入顺序插入到最前。</summary>
    Unshift,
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
