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

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域。</summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <inheritdoc />
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        InvalidatePanel();
    }

    private static void OnLayoutPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElDescriptions)d).InvalidatePanel();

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
        var y = 0d;
        foreach (var placement in _placements)
        {
            var rowHeight = placement.Row < _rowHeights.Count ? _rowHeights[placement.Row] : placement.Child.DesiredSize.Height;
            placement.Child.Arrange(new Rect(placement.Column * columnWidth, y, columnWidth * placement.Span, rowHeight));
        }

        for (var i = 0; i < _rowHeights.Count; i++)
        {
            y += _rowHeights[i];
        }

        return finalSize;
    }
}
