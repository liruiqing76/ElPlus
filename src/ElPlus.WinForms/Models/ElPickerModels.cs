namespace ElPlus.WinForms;

/// <summary>
/// 日期选择器扩展模式，对应 Element Plus <c>el-date-picker</c> 的 <c>type="dates" / "week" / "monthrange" / "years"</c>。
/// <see cref="Inherit"/> 表示沿用 <see cref="ElDatePicker.PickerType"/> 的常规语义。
/// </summary>
public enum ElDatePickerMode
{
    /// <summary>继承 <see cref="ElDatePicker.PickerType"/>（日 / 月 / 年），默认值。</summary>
    Inherit,

    /// <summary>多选日期（type="dates"）。</summary>
    Dates,

    /// <summary>周选择（type="week"）。</summary>
    Week,

    /// <summary>月份范围（type="monthrange"）。</summary>
    MonthRange,

    /// <summary>多选年份（type="years"）。</summary>
    Years,
}

/// <summary>
/// 日期选择器快捷选项，对应 Element Plus <c>el-date-picker</c> 的 <c>shortcuts</c>。
/// <see cref="Resolver"/> 接收当前「今天」（来自 <see cref="ElClock.Today"/>），返回起始日期与可选结束日期。
/// </summary>
public sealed class ElDateShortcut
{
    /// <summary>初始化快捷选项。</summary>
    public ElDateShortcut()
    {
    }

    /// <summary>初始化快捷选项。</summary>
    /// <param name="label">显示文本。</param>
    /// <param name="resolver">根据今天解析起止日期。</param>
    public ElDateShortcut(string label, Func<DateTime, (DateTime Start, DateTime? End)> resolver)
    {
        Label = label ?? string.Empty;
        Resolver = resolver;
    }

    /// <summary>快捷项显示文本，默认空字符串。</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>解析快捷项对应的日期或日期范围；参数为当前「今天」，默认 null。</summary>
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

    /// <summary>返回显示文本。</summary>
    public override string ToString() => Label;
}

/// <summary>
/// 级联选择器展开触发方式，对应 Element Plus <c>el-cascader</c> 的 <c>expand-trigger</c>。
/// </summary>
public enum ElCascaderExpandTrigger
{
    /// <summary>点击展开下一列，默认值。</summary>
    Click,

    /// <summary>悬停展开下一列。</summary>
    Hover,
}

/// <summary>
/// 级联选择器字段映射，对应 Element Plus <c>el-cascader</c> 的 <c>props</c>。
/// WinForms 侧以属性名（反射）读取自定义选项对象；本模型保留 Element Plus 的字段名以便与 WPF / Web 配置互通。
/// </summary>
public sealed class ElCascaderProps
{
    /// <summary>值字段名，默认 <c>"Value"</c>。</summary>
    public string Value { get; set; } = "Value";

    /// <summary>显示文本字段名，默认 <c>"Label"</c>。</summary>
    public string Label { get; set; } = "Label";

    /// <summary>子节点字段名，默认 <c>"Children"</c>。</summary>
    public string Children { get; set; } = "Children";

    /// <summary>禁用字段名，默认 <c>"Disabled"</c>。</summary>
    public string Disabled { get; set; } = "Disabled";

    /// <summary>叶子字段名，默认 <c>"IsLeaf"</c>。</summary>
    public string Leaf { get; set; } = "IsLeaf";

    /// <summary>业务数据字段名，默认 null（不读取）。</summary>
    public string? Data { get; set; }
}
