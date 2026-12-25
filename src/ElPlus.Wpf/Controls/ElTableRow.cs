using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// 表格行容器（由 <see cref="ElTable"/> 内部生成，通常不需要直接使用）。
/// 模板包含主内容层与左右固定列层：主内容层随横向滚动平移，固定列层保持贴边并裁剪。
/// </summary>
[TemplatePart(Name = PartMain, Type = typeof(Canvas))]
[TemplatePart(Name = PartFixedLeft, Type = typeof(Canvas))]
[TemplatePart(Name = PartFixedRight, Type = typeof(Canvas))]
public class ElTableRow : Control
{
    /// <summary>主内容层部件名。</summary>
    public const string PartMain = "PART_Main";

    /// <summary>左侧固定列层部件名。</summary>
    public const string PartFixedLeft = "PART_FixedLeft";

    /// <summary>右侧固定列层部件名。</summary>
    public const string PartFixedRight = "PART_FixedRight";

    /// <summary>是否被选中，默认 false。</summary>
    public static readonly DependencyProperty IsSelectedProperty = DependencyProperty.Register(
        nameof(IsSelected), typeof(bool), typeof(ElTableRow), new FrameworkPropertyMetadata(false));

    /// <summary>是否为表头行，默认 false。</summary>
    public static readonly DependencyProperty IsHeaderProperty = DependencyProperty.Register(
        nameof(IsHeader), typeof(bool), typeof(ElTableRow), new FrameworkPropertyMetadata(false));

    /// <summary>是否为偶数行（用于斑马纹），默认 false。</summary>
    public static readonly DependencyProperty IsEvenProperty = DependencyProperty.Register(
        nameof(IsEven), typeof(bool), typeof(ElTableRow), new FrameworkPropertyMetadata(false));

    /// <summary>横向滚动偏移（DIP），默认 0；变化时平移主内容层。</summary>
    public static readonly DependencyProperty OffsetXProperty = DependencyProperty.Register(
        nameof(OffsetX), typeof(double), typeof(ElTableRow),
        new FrameworkPropertyMetadata(0d, OnOffsetXChanged));

    /// <summary>是否为合计行，默认 false。</summary>
    public static readonly DependencyProperty IsSummaryProperty = DependencyProperty.Register(
        nameof(IsSummary), typeof(bool), typeof(ElTableRow), new FrameworkPropertyMetadata(false));

    /// <summary>是否为当前行（对应 highlight-current-row / current-row），默认 false。</summary>
    public static readonly DependencyProperty IsCurrentProperty = DependencyProperty.Register(
        nameof(IsCurrent), typeof(bool), typeof(ElTableRow), new FrameworkPropertyMetadata(false));

    /// <summary>行附加类名（由 <see cref="ElTable.RowClassName"/> 计算），默认 null。</summary>
    public static readonly DependencyProperty RowClassNameProperty = DependencyProperty.Register(
        nameof(RowClassName), typeof(string), typeof(ElTableRow), new FrameworkPropertyMetadata(null));

    /// <summary>树形数据层级深度，默认 0。</summary>
    public static readonly DependencyProperty DepthProperty = DependencyProperty.Register(
        nameof(Depth), typeof(int), typeof(ElTableRow), new FrameworkPropertyMetadata(0));

    /// <summary>树形数据是否拥有子节点，默认 false。</summary>
    public static readonly DependencyProperty HasChildrenProperty = DependencyProperty.Register(
        nameof(HasChildren), typeof(bool), typeof(ElTableRow), new FrameworkPropertyMetadata(false));

    /// <summary>树形数据当前是否展开，默认 false。</summary>
    public static readonly DependencyProperty IsTreeExpandedProperty = DependencyProperty.Register(
        nameof(IsTreeExpanded), typeof(bool), typeof(ElTableRow), new FrameworkPropertyMetadata(false));

    /// <summary>展开行当前是否展开，默认 false。</summary>
    public static readonly DependencyProperty IsExpandedProperty = DependencyProperty.Register(
        nameof(IsExpanded), typeof(bool), typeof(ElTableRow), new FrameworkPropertyMetadata(false));

    private TranslateTransform? _mainTransform;
    private bool _layersReady;
    private bool _suppressRowClick;

    static ElTableRow()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElTableRow), new FrameworkPropertyMetadata(typeof(ElTableRow)));
    }

    internal ElTable? OwnerTable { get; set; }

    internal int RowIndex { get; set; }

    internal Canvas? MainCanvas { get; private set; }

    internal Canvas? FixedLeftCanvas { get; private set; }

    internal Canvas? FixedRightCanvas { get; private set; }

    /// <summary>是否被选中，默认 false。</summary>
    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    /// <summary>是否为表头行，默认 false。</summary>
    public bool IsHeader
    {
        get => (bool)GetValue(IsHeaderProperty);
        set => SetValue(IsHeaderProperty, value);
    }

    /// <summary>是否为偶数行（用于斑马纹），默认 false。</summary>
    public bool IsEven
    {
        get => (bool)GetValue(IsEvenProperty);
        set => SetValue(IsEvenProperty, value);
    }

    /// <summary>横向滚动偏移（DIP），默认 0。</summary>
    public double OffsetX
    {
        get => (double)GetValue(OffsetXProperty);
        set => SetValue(OffsetXProperty, value);
    }

    /// <summary>是否为合计行，默认 false。</summary>
    public bool IsSummary
    {
        get => (bool)GetValue(IsSummaryProperty);
        set => SetValue(IsSummaryProperty, value);
    }

    /// <summary>是否为当前行，默认 false。</summary>
    public bool IsCurrent
    {
        get => (bool)GetValue(IsCurrentProperty);
        set => SetValue(IsCurrentProperty, value);
    }

    /// <summary>行附加类名，默认 null。</summary>
    public string? RowClassName
    {
        get => (string?)GetValue(RowClassNameProperty);
        set => SetValue(RowClassNameProperty, value);
    }

    /// <summary>树形数据层级深度，默认 0。</summary>
    public int Depth
    {
        get => (int)GetValue(DepthProperty);
        set => SetValue(DepthProperty, value);
    }

    /// <summary>树形数据是否拥有子节点，默认 false。</summary>
    public bool HasChildren
    {
        get => (bool)GetValue(HasChildrenProperty);
        set => SetValue(HasChildrenProperty, value);
    }

    /// <summary>树形数据当前是否展开，默认 false。</summary>
    public bool IsTreeExpanded
    {
        get => (bool)GetValue(IsTreeExpandedProperty);
        set => SetValue(IsTreeExpandedProperty, value);
    }

    /// <summary>展开行当前是否展开，默认 false。</summary>
    public bool IsExpanded
    {
        get => (bool)GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        MainCanvas = GetTemplateChild(PartMain) as Canvas;
        FixedLeftCanvas = GetTemplateChild(PartFixedLeft) as Canvas;
        FixedRightCanvas = GetTemplateChild(PartFixedRight) as Canvas;
        if (MainCanvas is not null)
        {
            _mainTransform = new TranslateTransform(-OffsetX, 0d);
            MainCanvas.RenderTransform = _mainTransform;
        }

        _layersReady = MainCanvas is not null;
        if (_layersReady && OwnerTable is not null)
        {
            OwnerTable.OnRowTemplateApplied(this);
        }
    }

    /// <summary>设置主内容层宽度、固定列层宽度与可见性（由 <see cref="ElTable"/> 调用）。</summary>
    internal void ApplyLayers(double totalWidth, double fixedLeftWidth, double fixedRightWidth, bool showShadow)
    {
        if (!_layersReady)
        {
            return;
        }

        MainCanvas!.Width = Math.Max(0d, totalWidth);
        FixedLeftCanvas!.Width = Math.Max(0d, fixedLeftWidth);
        FixedRightCanvas!.Width = Math.Max(0d, fixedRightWidth);
        FixedLeftCanvas.Visibility = fixedLeftWidth > 0d ? Visibility.Visible : Visibility.Collapsed;
        FixedRightCanvas.Visibility = fixedRightWidth > 0d ? Visibility.Visible : Visibility.Collapsed;

        if (showShadow)
        {
            if (FixedLeftCanvas.Visibility == Visibility.Visible)
            {
                FixedLeftCanvas.SetResourceReference(EffectProperty, "ElTableFixedShadow");
            }

            if (FixedRightCanvas.Visibility == Visibility.Visible)
            {
                FixedRightCanvas.SetResourceReference(EffectProperty, "ElTableFixedShadow");
            }
        }
        else
        {
            FixedLeftCanvas.ClearValue(EffectProperty);
            FixedRightCanvas.ClearValue(EffectProperty);
        }
    }

    /// <inheritdoc />
    public ElTableRow()
    {
        AddHandler(Mouse.PreviewMouseDownEvent, new MouseButtonEventHandler(OnRowPreviewMouseDown), true);
        MouseDoubleClick += OnRowMouseDoubleClick;
    }

    private void OnRowMouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.Handled || IsSummary || OwnerTable is null)
        {
            return;
        }

        var column = FindCellColumn(e.OriginalSource as DependencyObject);
        if (IsHeader)
        {
            return;
        }

        OwnerTable.RaiseCellDoubleClick(RowIndex, column);
        OwnerTable.RaiseRowDoubleClick(RowIndex);
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnMouseRightButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseRightButtonUp(e);
        if (e.Handled || IsSummary || OwnerTable is null)
        {
            return;
        }

        var column = FindCellColumn(e.OriginalSource as DependencyObject);
        if (IsHeader)
        {
            OwnerTable.RaiseHeaderContextMenu(column);
        }
        else
        {
            OwnerTable.RaiseCellContextMenu(RowIndex, column);
            OwnerTable.RaiseRowContextMenu(RowIndex);
        }

        e.Handled = true;
    }

    private ElTableColumn? FindCellColumn(DependencyObject? source)
    {
        while (source is not null && !ReferenceEquals(source, this))
        {
            if (source is System.Windows.Controls.Border { Tag: ElTableColumn column })
            {
                return column;
            }

            source = VisualTreeHelper.GetParent(source);
        }

        return null;
    }

    /// <inheritdoc />
    protected override void OnPreviewMouseDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseDown(e);
        if (e.ChangedButton == MouseButton.Left)
        {
            OnRowPreviewMouseDown(this, e);
        }
    }

    /// <inheritdoc />
    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonDown(e);
        if (_suppressRowClick)
        {
            return;
        }

        OnRowPreviewMouseDown(this, e);
    }

    private void OnRowPreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.Handled || IsHeader || OwnerTable is null)
        {
            return;
        }

        var source = e.OriginalSource as DependencyObject;
        while (source is not null && !ReferenceEquals(source, this))
        {
            if (source is FrameworkElement element)
            {
                if (element.Name == "RowExpandIcon")
                {
                    OwnerTable.ToggleExpandRow(RowIndex);
                    _suppressRowClick = true;
                    e.Handled = true;
                    return;
                }

                if (element.Name == "TreeExpandIcon")
                {
                    OwnerTable.ToggleTreeRow(RowIndex);
                    _suppressRowClick = true;
                    e.Handled = true;
                    return;
                }
            }

            source = VisualTreeHelper.GetParent(source);
        }
    }

    /// <inheritdoc />
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (_suppressRowClick)
        {
            _suppressRowClick = false;
            return;
        }

        if (e.Handled || OwnerTable is null)
        {
            return;
        }

        if (IsHeader)
        {
            OwnerTable.RaiseHeaderClick(FindCellColumn(e.OriginalSource as DependencyObject));
            return;
        }

        if (IsSummary)
        {
            return;
        }

        // 点击复选框、展开 / 树图标等交互控件时不触发行点击
        var source = e.OriginalSource as DependencyObject;
        while (source is not null && !ReferenceEquals(source, this))
        {
            if (source is System.Windows.Controls.Primitives.ButtonBase)
            {
                return;
            }

            if (source is FrameworkElement element &&
                (element.Name == "RowExpandIcon" || element.Name == "TreeExpandIcon"))
            {
                return;
            }

            source = VisualTreeHelper.GetParent(source);
        }

        OwnerTable.RaiseCellClick(RowIndex, FindCellColumn(e.OriginalSource as DependencyObject));
        OwnerTable.RaiseRowClick(RowIndex);
    }

    private static void OnOffsetXChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var row = (ElTableRow)d;
        if (row._mainTransform is not null)
        {
            row._mainTransform.X = -(double)e.NewValue;
        }
    }
}
