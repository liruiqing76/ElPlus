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

    private TranslateTransform? _mainTransform;
    private bool _layersReady;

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
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (e.Handled || IsHeader || OwnerTable is null)
        {
            return;
        }

        // 点击复选框等交互控件时不触发行点击
        var source = e.OriginalSource as DependencyObject;
        while (source is not null && !ReferenceEquals(source, this))
        {
            if (source is System.Windows.Controls.Primitives.ButtonBase)
            {
                return;
            }

            source = VisualTreeHelper.GetParent(source);
        }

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
