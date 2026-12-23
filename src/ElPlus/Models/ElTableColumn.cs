using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>表格列固定方向，对应 Element Plus <c>el-table-column</c> 的 <c>fixed</c>。</summary>
public enum ElTableColumnFixed
{
    /// <summary>不固定，随内容横向滚动（默认）。</summary>
    None,

    /// <summary>固定在左侧。</summary>
    Left,

    /// <summary>固定在右侧。</summary>
    Right,
}

/// <summary>表格列排序状态，对应 Element Plus <c>el-table-column</c> 的 <c>sortable</c> / <c>sort-order</c>。</summary>
public enum ElTableSortOrder
{
    /// <summary>未排序（默认）。</summary>
    None,

    /// <summary>升序。</summary>
    Ascending,

    /// <summary>降序。</summary>
    Descending,
}

/// <summary>
/// 表格列定义模型（纯数据对象，由 <see cref="ElTable"/> 模板渲染）。
/// 用法：<c>&lt;el:ElTable.Columns&gt;&lt;el:ElTableColumn Header="姓名" BindingPath="Name" Width="160" /&gt;&lt;/el:ElTable.Columns&gt;</c>。
/// </summary>
public class ElTableColumn : DependencyObject
{
    /// <summary>列头文本，默认 null（回退为 <see cref="BindingPath"/>）。</summary>
    public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(
        nameof(Header), typeof(string), typeof(ElTableColumn), new FrameworkPropertyMetadata(null));

    /// <summary>单元格取值绑定路径（支持点分嵌套属性，如 <c>Dept.Name</c>），默认 null。</summary>
    public static readonly DependencyProperty BindingPathProperty = DependencyProperty.Register(
        nameof(BindingPath), typeof(string), typeof(ElTableColumn), new FrameworkPropertyMetadata(null));

    /// <summary>固定列宽（DIP）；<see cref="double.NaN"/> 表示自适应分配，默认 <see cref="double.NaN"/>。</summary>
    public static readonly DependencyProperty WidthProperty = DependencyProperty.Register(
        nameof(Width), typeof(double), typeof(ElTableColumn), new FrameworkPropertyMetadata(double.NaN));

    /// <summary>最小列宽（DIP），默认 80。</summary>
    public static readonly DependencyProperty MinWidthProperty = DependencyProperty.Register(
        nameof(MinWidth), typeof(double), typeof(ElTableColumn), new FrameworkPropertyMetadata(80d));

    /// <summary>最大列宽（DIP），默认 <see cref="double.PositiveInfinity"/>。</summary>
    public static readonly DependencyProperty MaxWidthProperty = DependencyProperty.Register(
        nameof(MaxWidth), typeof(double), typeof(ElTableColumn), new FrameworkPropertyMetadata(double.PositiveInfinity));

    /// <summary>单元格内容水平对齐，默认 <see cref="HorizontalAlignment.Left"/>。</summary>
    public static readonly DependencyProperty AlignmentProperty = DependencyProperty.Register(
        nameof(Alignment), typeof(HorizontalAlignment), typeof(ElTableColumn), new FrameworkPropertyMetadata(HorizontalAlignment.Left));

    /// <summary>是否可排序，默认 false。</summary>
    public static readonly DependencyProperty SortableProperty = DependencyProperty.Register(
        nameof(Sortable), typeof(bool), typeof(ElTableColumn), new FrameworkPropertyMetadata(false));

    /// <summary>当前排序状态，默认 <see cref="ElTableSortOrder.None"/>。</summary>
    public static readonly DependencyProperty SortOrderProperty = DependencyProperty.Register(
        nameof(SortOrder), typeof(ElTableSortOrder), typeof(ElTableColumn), new FrameworkPropertyMetadata(ElTableSortOrder.None));

    /// <summary>列固定方向，默认 <see cref="ElTableColumnFixed.None"/>。</summary>
    public static readonly DependencyProperty FixedProperty = DependencyProperty.Register(
        nameof(Fixed), typeof(ElTableColumnFixed), typeof(ElTableColumn), new FrameworkPropertyMetadata(ElTableColumnFixed.None));

    /// <summary>自定义单元格模板（DataContext 为行数据），默认 null（按 <see cref="BindingPath"/> 显示文本）。</summary>
    public static readonly DependencyProperty CellTemplateProperty = DependencyProperty.Register(
        nameof(CellTemplate), typeof(DataTemplate), typeof(ElTableColumn), new FrameworkPropertyMetadata(null));

    /// <summary>自定义列头模板（DataContext 为当前列），默认 null（显示 <see cref="Header"/> 文本）。</summary>
    public static readonly DependencyProperty HeaderTemplateProperty = DependencyProperty.Register(
        nameof(HeaderTemplate), typeof(DataTemplate), typeof(ElTableColumn), new FrameworkPropertyMetadata(null));

    /// <summary>是否显示该列，默认 true。</summary>
    public static readonly DependencyProperty IsVisibleProperty = DependencyProperty.Register(
        nameof(IsVisible), typeof(bool), typeof(ElTableColumn), new FrameworkPropertyMetadata(true));

    /// <summary>列定义任意属性变化时触发，供 <see cref="ElTable"/> 重新布局。</summary>
    public event EventHandler? Changed;

    /// <summary>列头文本，默认 null（回退为 <see cref="BindingPath"/>）。</summary>
    public string? Header
    {
        get => (string?)GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    /// <summary>单元格取值绑定路径，默认 null。</summary>
    public string? BindingPath
    {
        get => (string?)GetValue(BindingPathProperty);
        set => SetValue(BindingPathProperty, value);
    }

    /// <summary>固定列宽（DIP）；<see cref="double.NaN"/> 表示自适应，默认 <see cref="double.NaN"/>。</summary>
    public double Width
    {
        get => (double)GetValue(WidthProperty);
        set => SetValue(WidthProperty, value);
    }

    /// <summary>最小列宽（DIP），默认 80。</summary>
    public double MinWidth
    {
        get => (double)GetValue(MinWidthProperty);
        set => SetValue(MinWidthProperty, value);
    }

    /// <summary>最大列宽（DIP），默认 <see cref="double.PositiveInfinity"/>。</summary>
    public double MaxWidth
    {
        get => (double)GetValue(MaxWidthProperty);
        set => SetValue(MaxWidthProperty, value);
    }

    /// <summary>单元格内容水平对齐，默认 <see cref="HorizontalAlignment.Left"/>。</summary>
    public HorizontalAlignment Alignment
    {
        get => (HorizontalAlignment)GetValue(AlignmentProperty);
        set => SetValue(AlignmentProperty, value);
    }

    /// <summary>是否可排序，默认 false。</summary>
    public bool Sortable
    {
        get => (bool)GetValue(SortableProperty);
        set => SetValue(SortableProperty, value);
    }

    /// <summary>当前排序状态，默认 <see cref="ElTableSortOrder.None"/>。</summary>
    public ElTableSortOrder SortOrder
    {
        get => (ElTableSortOrder)GetValue(SortOrderProperty);
        set => SetValue(SortOrderProperty, value);
    }

    /// <summary>列固定方向，默认 <see cref="ElTableColumnFixed.None"/>。</summary>
    public ElTableColumnFixed Fixed
    {
        get => (ElTableColumnFixed)GetValue(FixedProperty);
        set => SetValue(FixedProperty, value);
    }

    /// <summary>自定义单元格模板，默认 null。</summary>
    public DataTemplate? CellTemplate
    {
        get => (DataTemplate?)GetValue(CellTemplateProperty);
        set => SetValue(CellTemplateProperty, value);
    }

    /// <summary>自定义列头模板，默认 null。</summary>
    public DataTemplate? HeaderTemplate
    {
        get => (DataTemplate?)GetValue(HeaderTemplateProperty);
        set => SetValue(HeaderTemplateProperty, value);
    }

    /// <summary>是否显示该列，默认 true。</summary>
    public bool IsVisible
    {
        get => (bool)GetValue(IsVisibleProperty);
        set => SetValue(IsVisibleProperty, value);
    }

    /// <summary>列头显示文本（<see cref="Header"/> 为空时回退为 <see cref="BindingPath"/>）。</summary>
    public string EffectiveHeader => Header ?? BindingPath ?? string.Empty;

    /// <inheritdoc />
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
