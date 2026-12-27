using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using ElPlus.Icons;

namespace ElPlus;

/// <summary>表格虚拟化行面板：只创建可视区域内的 <see cref="ElTableRow"/>，滚动时回收复用。</summary>
internal sealed class ElTableRowsPanel : Panel, IScrollInfo
{
    private readonly ElTable _table;
    private readonly Dictionary<int, ElTableRow> _realized = new();
    private readonly Stack<ElTableRow> _pool = new();
    private int _firstIndex = -1;
    private int _lastIndex = -1;
    private double _verticalOffset;
    private double _horizontalOffset;
    private Size _extent;
    private Size _viewport;

    public ElTableRowsPanel(ElTable table)
    {
        _table = table;
        ClipToBounds = true;
    }

    public bool CanVerticallyScroll { get; set; }

    public bool CanHorizontallyScroll { get; set; }

    public double ExtentWidth => _extent.Width;

    public double ExtentHeight => _extent.Height;

    public double ViewportWidth => _viewport.Width;

    public double ViewportHeight => _viewport.Height;

    public double HorizontalOffset => _horizontalOffset;

    public double VerticalOffset => _verticalOffset;

    public ScrollViewer? ScrollOwner { get; set; }

    /// <summary>当前已实例化的行数（测试用于断言虚拟化回收）。</summary>
    internal int RealizedCount => _realized.Count;

    /// <summary>数据源变化时清空已实例化的行并回到顶部。</summary>
    public void ResetForNewItems()
    {
        Children.Clear();

        foreach (var row in _realized.Values)
        {
            _pool.Push(row);
        }

        _realized.Clear();
        _firstIndex = -1;
        _lastIndex = -1;
        _verticalOffset = 0d;
        _horizontalOffset = 0d;
        _table.OnHorizontalOffsetChanged(0d);
        InvalidateMeasure();
        ScrollOwner?.InvalidateScrollInfo();
    }

    /// <summary>列布局 / 尺寸变化时重建已实例化行的单元格。</summary>
    public void Refresh()
    {
        CoerceOffsets();
        foreach (var pair in _realized)
        {
            _table.PrepareRow(pair.Value, pair.Key);
        }

        InvalidateMeasure();
        ScrollOwner?.InvalidateScrollInfo();
    }

    /// <summary>横向滚动时同步所有已实例化行的偏移。</summary>
    public void ApplyHorizontalOffset(double offset)
    {
        foreach (var row in _realized.Values)
        {
            row.OffsetX = offset;
            _table.ApplyRowLayers(row);
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var count = _table.RowCount;
        var extentWidth = _table.TotalTableWidth;
        var totalHeight = 0d;
        for (var i = 0; i < count; i++)
        {
            totalHeight += _table.GetRowHeight(i);
        }

        var viewportWidth = double.IsInfinity(availableSize.Width) ? extentWidth : availableSize.Width;
        var viewportHeight = double.IsInfinity(availableSize.Height) ? totalHeight : availableSize.Height;
        _viewport = new Size(Math.Max(0d, viewportWidth), Math.Max(0d, viewportHeight));
        _extent = new Size(Math.Max(0d, extentWidth), Math.Max(0d, totalHeight));
        CoerceOffsets();

        var first = -1;
        var last = -1;
        if (count > 0)
        {
            var top = 0d;
            var bottom = _verticalOffset + _viewport.Height;
            for (var i = 0; i < count; i++)
            {
                var height = _table.GetRowHeight(i);
                if (top + height > _verticalOffset && top < bottom)
                {
                    if (first < 0)
                    {
                        first = i;
                    }

                    last = i;
                }

                top += height;
            }

            if (first < 0)
            {
                first = 0;
                last = 0;
            }
        }
        else
        {
            first = 0;
        }

        foreach (var index in _realized.Keys.Where(k => k < first || k > last).ToList())
        {
            var row = _realized[index];
            _realized.Remove(index);
            row.Visibility = Visibility.Collapsed;
            _pool.Push(row);
        }

        for (var i = first; i <= last; i++)
        {
            if (_realized.ContainsKey(i))
            {
                continue;
            }

            var row = _pool.Count > 0 ? _pool.Pop() : new ElTableRow();
            if (row.Style is null && _table.TryFindResource(typeof(ElTableRow)) is Style style)
            {
                row.Style = style;
            }

            if (row.MainCanvas is null)
            {
                row.ApplyTemplate();
            }

            row.Visibility = Visibility.Visible;
            _realized[i] = row;
            _table.PrepareRow(row, i);
        }

        if (first != _firstIndex || last != _lastIndex || Children.Count != _realized.Count)
        {
            Children.Clear();

            for (var i = first; i <= last; i++)
            {
                Children.Add(_realized[i]);
            }

            _firstIndex = first;
            _lastIndex = last;
        }

        var rowWidth = Math.Max(_extent.Width, _viewport.Width);
        foreach (var pair in _realized)
        {
            pair.Value.Measure(new Size(rowWidth, _table.GetRowHeight(pair.Key)));
        }

        ScrollOwner?.InvalidateScrollInfo();
        return _viewport;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var rowWidth = Math.Max(_extent.Width, _viewport.Width);
        foreach (var pair in _realized)
        {
            var height = _table.GetRowHeight(pair.Key);
            var y = RowTop(pair.Key) - _verticalOffset;
            pair.Value.Arrange(new Rect(0d, y, rowWidth, height));
        }

        return finalSize;
    }

    private double RowTop(int index)
    {
        var top = 0d;
        for (var i = 0; i < index; i++)
        {
            top += _table.GetRowHeight(i);
        }

        return top;
    }

    public void LineUp() => SetVerticalOffset(_verticalOffset - _table.RowHeight);

    public void LineDown() => SetVerticalOffset(_verticalOffset + _table.RowHeight);

    public void LineLeft() => SetHorizontalOffset(_horizontalOffset - 32d);

    public void LineRight() => SetHorizontalOffset(_horizontalOffset + 32d);

    public void PageUp() => SetVerticalOffset(_verticalOffset - _viewport.Height);

    public void PageDown() => SetVerticalOffset(_verticalOffset + _viewport.Height);

    public void PageLeft() => SetHorizontalOffset(_horizontalOffset - _viewport.Width);

    public void PageRight() => SetHorizontalOffset(_horizontalOffset + _viewport.Width);

    public void MouseWheelUp() => LineUp();

    public void MouseWheelDown() => LineDown();

    public void MouseWheelLeft() => LineLeft();

    public void MouseWheelRight() => LineRight();

    public Rect MakeVisible(Visual visual, Rect rectangle) => rectangle;

    public void SetVerticalOffset(double offset)
    {
        var max = Math.Max(0d, _extent.Height - _viewport.Height);
        var value = Math.Clamp(offset, 0d, max);
        if (Math.Abs(value - _verticalOffset) < 0.01d)
        {
            return;
        }

        _verticalOffset = value;
        InvalidateMeasure();
        ScrollOwner?.InvalidateScrollInfo();
    }

    public void SetHorizontalOffset(double offset)
    {
        var max = Math.Max(0d, _extent.Width - _viewport.Width);
        var value = Math.Clamp(offset, 0d, max);
        if (Math.Abs(value - _horizontalOffset) < 0.01d)
        {
            return;
        }

        _horizontalOffset = value;
        _table.OnHorizontalOffsetChanged(value);
        InvalidateArrange();
        ScrollOwner?.InvalidateScrollInfo();
    }

    private void CoerceOffsets()
    {
        _verticalOffset = Math.Clamp(_verticalOffset, 0d, Math.Max(0d, _extent.Height - _viewport.Height));
        _horizontalOffset = Math.Clamp(_horizontalOffset, 0d, Math.Max(0d, _extent.Width - _viewport.Width));
    }
}
