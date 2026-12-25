using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace ElPlus;

/// <summary>分栏方向，对应 Element Plus <c>el-splitter</c> 的 <c>layout</c>。</summary>
public enum ElSplitterOrientation
{
    /// <summary>左右分栏（默认）。</summary>
    Horizontal,

    /// <summary>上下分栏。</summary>
    Vertical,
}

/// <summary>
/// 可拖拽分栏面板，对应 Element Plus 的 <c>el-splitter</c>（2.10+）。
/// 用法：<c>&lt;el:ElSplitter&gt;&lt;el:ElSplitter.First&gt;左侧&lt;/el:ElSplitter.First&gt;&lt;el:ElSplitter.Second&gt;右侧&lt;/el:ElSplitter.Second&gt;&lt;/el:ElSplitter&gt;</c>。
/// <para>
/// 通过 <see cref="Ratio"/>（0~1，双向绑定默认开启）控制两栏占比，拖动中间分隔条实时更新；
/// <see cref="MinFirst"/> / <see cref="MinSecond"/> 限制两栏最小像素尺寸；<see cref="Orientation"/> 切换左右 / 上下。
/// </para>
/// </summary>
[TemplatePart(Name = PartGrid, Type = typeof(Grid))]
[TemplatePart(Name = PartDivider, Type = typeof(Thumb))]
public class ElSplitter : Control
{
    /// <summary>内部布局网格部件名。</summary>
    public const string PartGrid = "PART_Grid";

    /// <summary>分隔条部件名。</summary>
    public const string PartDivider = "PART_Divider";

    /// <summary>第一栏内容，默认 null。</summary>
    public static readonly DependencyProperty FirstProperty = DependencyProperty.Register(
        nameof(First),
        typeof(object),
        typeof(ElSplitter),
        new FrameworkPropertyMetadata(null));

    /// <summary>第二栏内容，默认 null。</summary>
    public static readonly DependencyProperty SecondProperty = DependencyProperty.Register(
        nameof(Second),
        typeof(object),
        typeof(ElSplitter),
        new FrameworkPropertyMetadata(null));

    /// <summary>分栏方向，默认 <see cref="ElSplitterOrientation.Horizontal"/>。</summary>
    public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
        nameof(Orientation),
        typeof(ElSplitterOrientation),
        typeof(ElSplitter),
        new FrameworkPropertyMetadata(ElSplitterOrientation.Horizontal, OnLayoutOptionChanged));

    /// <summary>第一栏占比（0~1，双向绑定默认开启），默认 0.5。</summary>
    public static readonly DependencyProperty RatioProperty = DependencyProperty.Register(
        nameof(Ratio),
        typeof(double),
        typeof(ElSplitter),
        new FrameworkPropertyMetadata(0.5d, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnLayoutOptionChanged, CoerceRatio));

    /// <summary>第一栏最小尺寸（DIP），默认 0。</summary>
    public static readonly DependencyProperty MinFirstProperty = DependencyProperty.Register(
        nameof(MinFirst),
        typeof(double),
        typeof(ElSplitter),
        new FrameworkPropertyMetadata(0d));

    /// <summary>第二栏最小尺寸（DIP），默认 0。</summary>
    public static readonly DependencyProperty MinSecondProperty = DependencyProperty.Register(
        nameof(MinSecond),
        typeof(double),
        typeof(ElSplitter),
        new FrameworkPropertyMetadata(0d));

    private Grid? _grid;
    private Thumb? _divider;

    static ElSplitter()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElSplitter), new FrameworkPropertyMetadata(typeof(ElSplitter)));
    }

    /// <summary>第一栏内容，默认 null。</summary>
    public object? First
    {
        get => GetValue(FirstProperty);
        set => SetValue(FirstProperty, value);
    }

    /// <summary>第二栏内容，默认 null。</summary>
    public object? Second
    {
        get => GetValue(SecondProperty);
        set => SetValue(SecondProperty, value);
    }

    /// <summary>分栏方向，默认 <see cref="ElSplitterOrientation.Horizontal"/>。</summary>
    public ElSplitterOrientation Orientation
    {
        get => (ElSplitterOrientation)GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    /// <summary>第一栏占比（0~1，双向绑定默认开启），默认 0.5。</summary>
    public double Ratio
    {
        get => (double)GetValue(RatioProperty);
        set => SetValue(RatioProperty, value);
    }

    /// <summary>第一栏最小尺寸（DIP），默认 0。</summary>
    public double MinFirst
    {
        get => (double)GetValue(MinFirstProperty);
        set => SetValue(MinFirstProperty, value);
    }

    /// <summary>第二栏最小尺寸（DIP），默认 0。</summary>
    public double MinSecond
    {
        get => (double)GetValue(MinSecondProperty);
        set => SetValue(MinSecondProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_divider is not null)
        {
            _divider.DragDelta -= OnDividerDragDelta;
        }

        base.OnApplyTemplate();
        _grid = GetTemplateChild(PartGrid) as Grid;
        _divider = GetTemplateChild(PartDivider) as Thumb;
        if (_divider is not null)
        {
            _divider.DragDelta += OnDividerDragDelta;
        }

        ApplyLayout();
    }

    private static object CoerceRatio(DependencyObject d, object baseValue)
    {
        var value = (double)baseValue;
        if (double.IsNaN(value))
        {
            return 0.5d;
        }

        return Math.Clamp(value, 0d, 1d);
    }

    private static void OnLayoutOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElSplitter)d).ApplyLayout();

    private void ApplyLayout()
    {
        if (_grid is null || _grid.ColumnDefinitions.Count < 3 || _grid.RowDefinitions.Count < 3)
        {
            return;
        }

        var ratio = Math.Clamp(Ratio, 0d, 1d);
        var first = new GridLength(ratio, GridUnitType.Star);
        var second = new GridLength(1d - ratio, GridUnitType.Star);
        if (Orientation == ElSplitterOrientation.Horizontal)
        {
            _grid.ColumnDefinitions[0].Width = first;
            _grid.ColumnDefinitions[1].Width = GridLength.Auto;
            _grid.ColumnDefinitions[2].Width = second;
            _grid.RowDefinitions[0].Height = new GridLength(1d, GridUnitType.Star);
            _grid.RowDefinitions[1].Height = GridLength.Auto;
            _grid.RowDefinitions[2].Height = GridLength.Auto;
        }
        else
        {
            _grid.RowDefinitions[0].Height = first;
            _grid.RowDefinitions[1].Height = GridLength.Auto;
            _grid.RowDefinitions[2].Height = second;
            _grid.ColumnDefinitions[0].Width = new GridLength(1d, GridUnitType.Star);
            _grid.ColumnDefinitions[1].Width = GridLength.Auto;
            _grid.ColumnDefinitions[2].Width = GridLength.Auto;
        }
    }

    private void OnDividerDragDelta(object sender, DragDeltaEventArgs e)
    {
        if (_grid is null)
        {
            return;
        }

        var horizontal = Orientation == ElSplitterOrientation.Horizontal;
        var total = horizontal ? _grid.ActualWidth : _grid.ActualHeight;
        var divider = horizontal ? _divider?.ActualWidth ?? 0d : _divider?.ActualHeight ?? 0d;
        var available = total - divider;
        if (available <= 0d)
        {
            return;
        }

        var delta = horizontal ? e.HorizontalChange : e.VerticalChange;
        var minRatio = Math.Clamp(Math.Max(0d, MinFirst) / available, 0d, 1d);
        var maxRatio = Math.Clamp(1d - Math.Max(0d, MinSecond) / available, 0d, 1d);
        if (minRatio > maxRatio)
        {
            minRatio = maxRatio = (minRatio + maxRatio) / 2d;
        }

        var next = Math.Clamp(Ratio + delta / available, minRatio, maxRatio);
        SetCurrentValue(RatioProperty, next);
    }
}
