using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace ElPlus;

/// <summary>
/// Element Plus 风格描述列表。用法：
/// <c>&lt;el:ElDescriptions Column="3" Border="True"&gt;&lt;el:ElDescriptionsItem Label="姓名"&gt;张三&lt;/el:ElDescriptionsItem&gt;…&lt;/el:ElDescriptions&gt;</c>。
/// <para>
/// 对应 Element Plus <c>el-descriptions</c>：按 <see cref="Column"/> 自动分行，条目可跨列（<see cref="ElDescriptionsItem.Span"/>），
/// 支持水平 / 垂直方向（<see cref="Direction"/>）与带边框表格样式（<see cref="Border"/>）。
/// </para>
/// </summary>
public class ElDescriptions : ItemsControl
{
    /// <summary>每行显示的列数（至少 1），默认 3。</summary>
    public static readonly DependencyProperty ColumnProperty = DependencyProperty.Register(
        nameof(Column), typeof(int), typeof(ElDescriptions),
        new FrameworkPropertyMetadata(3, OnLayoutPropertyChanged));

    /// <summary>排列方向，默认 <see cref="ElDescriptionsDirection.Horizontal"/>。</summary>
    public static readonly DependencyProperty DirectionProperty = DependencyProperty.Register(
        nameof(Direction), typeof(ElDescriptionsDirection), typeof(ElDescriptions),
        new FrameworkPropertyMetadata(ElDescriptionsDirection.Horizontal, OnLayoutPropertyChanged));

    /// <summary>是否显示边框（表格样式），默认 false。</summary>
    public static readonly DependencyProperty BorderProperty = DependencyProperty.Register(
        nameof(Border), typeof(bool), typeof(ElDescriptions), new FrameworkPropertyMetadata(false));

    /// <summary>描述列表标题（文本或自定义对象），默认 null。</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(object), typeof(ElDescriptions),
        new FrameworkPropertyMetadata(null, OnHeaderChanged));

    /// <summary>标题栏右侧操作区（文本或自定义对象），默认 null。</summary>
    public static readonly DependencyProperty ExtraProperty = DependencyProperty.Register(
        nameof(Extra), typeof(object), typeof(ElDescriptions),
        new FrameworkPropertyMetadata(null, OnHeaderChanged));

    private static readonly DependencyPropertyKey HasHeaderPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasHeader), typeof(bool), typeof(ElDescriptions), new FrameworkPropertyMetadata(false));

    /// <summary>是否设置了标题或操作区（只读），默认 false。</summary>
    public static readonly DependencyProperty HasHeaderProperty = HasHeaderPropertyKey.DependencyProperty;

    /// <summary>是否在标签后显示冒号，默认 true。</summary>
    public static readonly DependencyProperty ColonProperty = DependencyProperty.Register(
        nameof(Colon), typeof(bool), typeof(ElDescriptions), new FrameworkPropertyMetadata(true));

    /// <summary>标签水平对齐，默认 <see cref="HorizontalAlignment.Left"/>。</summary>
    public static readonly DependencyProperty LabelAlignProperty = DependencyProperty.Register(
        nameof(LabelAlign), typeof(HorizontalAlignment), typeof(ElDescriptions),
        new FrameworkPropertyMetadata(HorizontalAlignment.Left));

    /// <summary>内容水平对齐，默认 <see cref="HorizontalAlignment.Left"/>。</summary>
    public static readonly DependencyProperty AlignProperty = DependencyProperty.Register(
        nameof(Align), typeof(HorizontalAlignment), typeof(ElDescriptions),
        new FrameworkPropertyMetadata(HorizontalAlignment.Left));

    /// <summary>根元素附加类名（WPF 无 CSS 类，模板根 Border 的 Tag 绑定该值，供宿主样式选择器 / 测试使用），默认 null。</summary>
    public static readonly DependencyProperty ClassNameProperty = DependencyProperty.Register(
        nameof(ClassName), typeof(string), typeof(ElDescriptions), new FrameworkPropertyMetadata(null));

    /// <summary>标签类名（模板中标签 Border 的 Tag 绑定该值），默认 null。</summary>
    public static readonly DependencyProperty LabelClassNameProperty = DependencyProperty.Register(
        nameof(LabelClassName), typeof(string), typeof(ElDescriptions), new FrameworkPropertyMetadata(null));

    /// <summary>内容类名（模板中内容 ContentPresenter 的 Tag 绑定该值），默认 null。</summary>
    public static readonly DependencyProperty ContentClassNameProperty = DependencyProperty.Register(
        nameof(ContentClassName), typeof(string), typeof(ElDescriptions), new FrameworkPropertyMetadata(null));

    /// <summary>自定义标签模板（DataContext 为 <see cref="ElDescriptionsItem.Label"/>），默认 null。</summary>
    public static readonly DependencyProperty LabelTemplateProperty = DependencyProperty.Register(
        nameof(LabelTemplate), typeof(DataTemplate), typeof(ElDescriptions), new FrameworkPropertyMetadata(null));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElDescriptions));

    static ElDescriptions()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElDescriptions), new FrameworkPropertyMetadata(typeof(ElDescriptions)));
    }

    /// <summary>初始化描述列表并使用自定义网格面板布局。</summary>
    public ElDescriptions()
    {
        ItemsPanel = new ItemsPanelTemplate(new FrameworkElementFactory(typeof(ElDescriptionsPanel)));
    }

    /// <summary>每行显示的列数（至少 1），默认 3。</summary>
    public int Column
    {
        get => (int)GetValue(ColumnProperty);
        set => SetValue(ColumnProperty, value);
    }

    /// <summary>排列方向，默认 <see cref="ElDescriptionsDirection.Horizontal"/>。</summary>
    public ElDescriptionsDirection Direction
    {
        get => (ElDescriptionsDirection)GetValue(DirectionProperty);
        set => SetValue(DirectionProperty, value);
    }

    /// <summary>是否显示边框，默认 false。</summary>
    public bool Border
    {
        get => (bool)GetValue(BorderProperty);
        set => SetValue(BorderProperty, value);
    }

    /// <summary>描述列表标题，默认 null。</summary>
    public object? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>标题栏右侧操作区，默认 null。</summary>
    public object? Extra
    {
        get => GetValue(ExtraProperty);
        set => SetValue(ExtraProperty, value);
    }

    /// <summary>是否设置了标题或操作区（只读）。</summary>
    public bool HasHeader => (bool)GetValue(HasHeaderProperty);

    /// <summary>是否在标签后显示冒号，默认 true。</summary>
    public bool Colon
    {
        get => (bool)GetValue(ColonProperty);
        set => SetValue(ColonProperty, value);
    }

    /// <summary>标签水平对齐，默认 <see cref="HorizontalAlignment.Left"/>。</summary>
    public HorizontalAlignment LabelAlign
    {
        get => (HorizontalAlignment)GetValue(LabelAlignProperty);
        set => SetValue(LabelAlignProperty, value);
    }

    /// <summary>内容水平对齐，默认 <see cref="HorizontalAlignment.Left"/>。</summary>
    public HorizontalAlignment Align
    {
        get => (HorizontalAlignment)GetValue(AlignProperty);
        set => SetValue(AlignProperty, value);
    }

    /// <summary>根元素类名（绑定到模板根 Border 的 Tag），默认 null。</summary>
    public string? ClassName
    {
        get => (string?)GetValue(ClassNameProperty);
        set => SetValue(ClassNameProperty, value);
    }

    /// <summary>标签类名（绑定到模板标签 Border 的 Tag），默认 null。</summary>
    public string? LabelClassName
    {
        get => (string?)GetValue(LabelClassNameProperty);
        set => SetValue(LabelClassNameProperty, value);
    }

    /// <summary>内容类名（绑定到模板内容 ContentPresenter 的 Tag），默认 null。</summary>
    public string? ContentClassName
    {
        get => (string?)GetValue(ContentClassNameProperty);
        set => SetValue(ContentClassNameProperty, value);
    }

    /// <summary>自定义标签模板，默认 null。</summary>
    public DataTemplate? LabelTemplate
    {
        get => (DataTemplate?)GetValue(LabelTemplateProperty);
        set => SetValue(LabelTemplateProperty, value);
    }

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域。</summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <inheritdoc />
    private readonly HashSet<ElDescriptionsItem> _observedItems = new();

    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        if (e.OldItems is not null)
        {
            foreach (ElDescriptionsItem item in e.OldItems)
            {
                if (_observedItems.Remove(item))
                {
                    item.LayoutChanged -= OnItemLayoutChanged;
                }
            }
        }

        foreach (var item in Items.OfType<ElDescriptionsItem>())
        {
            if (_observedItems.Add(item))
            {
                item.LayoutChanged += OnItemLayoutChanged;
            }
        }

        InvalidatePanel();
    }

    private void OnItemLayoutChanged(object? sender, EventArgs e) => InvalidatePanel();

    private static void OnLayoutPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElDescriptions)d).InvalidatePanel();

    private static void OnHeaderChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var descriptions = (ElDescriptions)d;
        descriptions.SetValue(HasHeaderPropertyKey, descriptions.Title is not null || descriptions.Extra is not null);
    }

    private void InvalidatePanel()
    {
        InvalidateMeasure();
        FindPanel(this)?.InvalidateMeasure();
    }

    private static ElDescriptionsPanel? FindPanel(DependencyObject root)
    {
        var count = System.Windows.Media.VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(root, i);
            if (child is ElDescriptionsPanel panel)
            {
                return panel;
            }

            var nested = FindPanel(child);
            if (nested is not null)
            {
                return nested;
            }
        }

        return null;
    }
}

/// <summary>描述列表网格面板：按 <see cref="ElDescriptions.Column"/> 与条目 <see cref="ElDescriptionsItem.Span"/> 分行排布。</summary>
internal sealed class ElDescriptionsPanel : Panel
{
    private readonly List<(UIElement Child, int Column, int Span, int Row)> _placements = new();
    private readonly List<double> _rowHeights = new();
    private double _columnWidth;

    protected override Size MeasureOverride(Size availableSize)
    {
        var owner = ItemsControl.GetItemsOwner(this) as ElDescriptions;
        var columns = Math.Max(1, owner?.Column ?? 3);
        var width = double.IsInfinity(availableSize.Width) ? 0d : Math.Max(0d, availableSize.Width);
        _columnWidth = width > 0d ? width / columns : 0d;
        _placements.Clear();
        _rowHeights.Clear();

        var row = 0;
        var used = 0;
        var rowMax = 0d;
        for (var i = 0; i < InternalChildren.Count; i++)
        {
            var child = InternalChildren[i];
            var span = 1;
            if (child is FrameworkElement { DataContext: ElDescriptionsItem item })
            {
                span = Math.Clamp(item.Span, 1, columns);
            }

            if (used > 0 && used + span > columns)
            {
                _rowHeights.Add(rowMax);
                row++;
                used = 0;
                rowMax = 0d;
            }

            var childWidth = _columnWidth > 0d ? _columnWidth * span : double.PositiveInfinity;
            child.Measure(new Size(childWidth, double.PositiveInfinity));
            rowMax = Math.Max(rowMax, child.DesiredSize.Height);
            _placements.Add((child, used, span, row));
            used += span;
        }

        if (_placements.Count > 0)
        {
            _rowHeights.Add(rowMax);
        }

        var totalHeight = 0d;
        foreach (var height in _rowHeights)
        {
            totalHeight += height;
        }

        return new Size(width > 0d ? width : 0d, totalHeight);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var width = double.IsInfinity(finalSize.Width) ? 0d : Math.Max(0d, finalSize.Width);
        var columnWidth = _columnWidth > 0d ? _columnWidth : width;
        var rowOffsets = new double[_rowHeights.Count];
        var y = 0d;
        for (var i = 0; i < _rowHeights.Count; i++)
        {
            rowOffsets[i] = y;
            y += _rowHeights[i];
        }

        foreach (var placement in _placements)
        {
            var rowHeight = placement.Row < _rowHeights.Count ? _rowHeights[placement.Row] : placement.Child.DesiredSize.Height;
            var top = placement.Row < rowOffsets.Length ? rowOffsets[placement.Row] : y;
            placement.Child.Arrange(new Rect(placement.Column * columnWidth, top, columnWidth * placement.Span, rowHeight));
        }

        return finalSize;
    }
}
