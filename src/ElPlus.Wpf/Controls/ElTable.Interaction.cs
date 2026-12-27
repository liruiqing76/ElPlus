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

/// <summary>
/// Element Plus 风格表格。用法：
/// <c>&lt;el:ElTable ItemsSource="{Binding Rows}" ShowSelection="True"&gt;&lt;el:ElTable.Columns&gt;…&lt;/el:ElTable.Columns&gt;&lt;/el:ElTable&gt;</c>。
/// <para>
/// 对应 Element Plus <c>el-table</c> 的核心能力：列定义（<see cref="ElTableColumn"/>，支持固定宽度 / 自适应 / 最小宽度 /
/// 对齐 / 自定义单元格与表头模板 / 固定列）、本地或受控排序（<see cref="AutoSort"/> + <see cref="SortChanged"/>）、
/// 行选择（<see cref="ShowSelection"/> + <see cref="SelectedItems"/>）、行点击事件、空态与加载态。
/// 行容器按可视区域虚拟化并回收；固定列由每行的独立固定层渲染，横向滚动时与主内容层同步平移且不错位。
/// </para>
/// </summary>
public partial class ElTable : Control
{

    private void OnTablePreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        _rowDragSourceIndex = -1;
        _rowDragTargetIndex = -1;
        _rowDragActive = false;
        if (!RowDragEnabled)
        {
            return;
        }

        var source = e.OriginalSource as DependencyObject;
        while (source is not null && source is not ElTableRow)
        {
            source = VisualTreeHelper.GetParent(source);
        }

        if (source is ElTableRow row && !row.IsHeader && !row.IsSummary)
        {
            _rowDragSourceIndex = row.RowIndex;
            _rowDragStart = e.GetPosition(this);
        }
    }

    private void OnTableMouseMove(object sender, MouseEventArgs e)
    {
        if (_dragColumn is not null && ColumnDragEnabled)
        {
            if (e.LeftButton != MouseButtonState.Pressed)
            {
                _dragColumn = null;
                _dragColumnTarget = null;
                return;
            }

            var position = e.GetPosition(this);
            if (Math.Abs(position.X - _dragColumnStartX) > 4d)
            {
                _dragColumnTarget = FindColumnAt(position.X + _horizontalOffset);
            }
        }

        if (_rowDragSourceIndex >= 0 && RowDragEnabled)
        {
            if (e.LeftButton != MouseButtonState.Pressed)
            {
                _rowDragSourceIndex = -1;
                _rowDragTargetIndex = -1;
                _rowDragActive = false;
                return;
            }

            var position = e.GetPosition(this);
            if (!_rowDragActive && Math.Abs(position.Y - _rowDragStart.Y) > 4d)
            {
                _rowDragActive = true;
            }

            if (_rowDragActive)
            {
                var target = FindRowIndexAt(position);
                if (target >= 0)
                {
                    _rowDragTargetIndex = target;
                }
            }
        }

        if (_resizingColumn is null)
        {
            return;
        }

        if (e.LeftButton != MouseButtonState.Pressed)
        {
            EndColumnResize();
            return;
        }

        var minWidth = double.IsNaN(_resizingColumn.MinWidth) ? ElTableLayout.DefaultMinWidth : Math.Max(0d, _resizingColumn.MinWidth);
        var maxWidth = double.IsNaN(_resizingColumn.MaxWidth) || double.IsInfinity(_resizingColumn.MaxWidth)
            ? double.PositiveInfinity
            : Math.Max(minWidth, _resizingColumn.MaxWidth);
        var width = _resizeStartWidth + (e.GetPosition(this).X - _resizeStartX);
        width = Math.Clamp(width, minWidth, maxWidth);
        if (Math.Abs(width - _resizingColumn.Width) > 0.01d)
        {
            _resizingColumn.Width = width;
        }
    }

    private void OnTableMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_rowDragSourceIndex >= 0)
        {
            var sourceIndex = _rowDragSourceIndex;
            var targetIndex = _rowDragTargetIndex;
            var active = _rowDragActive;
            _rowDragSourceIndex = -1;
            _rowDragTargetIndex = -1;
            _rowDragActive = false;
            if (active && targetIndex >= 0 && targetIndex != sourceIndex && targetIndex < _view.Count)
            {
                RowDrop?.Invoke(this, new ElTableRowDropEventArgs(sourceIndex, targetIndex));
                if (ItemsSource is System.Collections.IList list && !list.IsReadOnly && !list.IsFixedSize
                    && sourceIndex < list.Count && targetIndex < list.Count)
                {
                    var item = list[sourceIndex];
                    list.RemoveAt(sourceIndex);
                    var insertAt = sourceIndex < targetIndex ? targetIndex : targetIndex;
                    list.Insert(Math.Min(insertAt, list.Count), item);
                    RebuildView(resetScroll: false);
                    RefreshLayout();
                }
            }

            return;
        }

        if (_dragColumn is not null)
        {
            var source = _dragColumn;
            var target = _dragColumnTarget;
            _dragColumn = null;
            _dragColumnTarget = null;
            if (target is not null && !ReferenceEquals(source, target) && MoveColumn(source, target))
            {
                e.Handled = true;
            }

            if (IsMouseCaptured)
            {
                ReleaseMouseCapture();
            }
        }

        if (_resizingColumn is not null)
        {
            EndColumnResize();
            e.Handled = true;
        }
    }

    private ElTableColumn? FindColumnAt(double contentX)
    {
        foreach (var layout in _layout.Columns)
        {
            if (layout.Column is not null && contentX >= layout.Left && contentX <= layout.Left + layout.Width)
            {
                return layout.Column;
            }
        }

        return null;
    }

    private int FindRowIndexAt(Point point)
    {
        var hit = InputHitTest(point) as DependencyObject;
        while (hit is not null && hit is not ElTableRow)
        {
            hit = VisualTreeHelper.GetParent(hit);
        }

        return hit is ElTableRow { IsHeader: false, IsSummary: false } row ? row.RowIndex : -1;
    }

    private bool MoveColumn(ElTableColumn source, ElTableColumn target)
    {
        return MoveIn(Columns);

        bool MoveIn(IEnumerable<ElTableColumn> collection)
        {
            if (collection is System.Collections.IList list)
            {
                var sourceIndex = list.IndexOf(source);
                var targetIndex = list.IndexOf(target);
                if (sourceIndex >= 0 && targetIndex >= 0)
                {
                    list.RemoveAt(sourceIndex);
                    var insertAt = sourceIndex < targetIndex ? targetIndex : targetIndex;
                    list.Insert(Math.Min(insertAt, list.Count), source);
                    return true;
                }
            }

            foreach (var column in collection)
            {
                if (column.Children.Count > 0 && MoveIn(column.Children))
                {
                    return true;
                }
            }

            return false;
        }
    }

    private void EndColumnResize()
    {
        if (_resizingColumn is not null && IsMouseCaptured)
        {
            ReleaseMouseCapture();
        }

        _resizingColumn = null;
    }

    private void OnScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (Math.Abs(e.ViewportWidth - _lastViewportWidth) > 0.5d)
        {
            _lastViewportWidth = e.ViewportWidth;
            RefreshLayout();
        }

        ScrollChanged?.Invoke(this, EventArgs.Empty);
    }

    private void RefreshLayout()
    {
        var width = _scrollViewer is not null && _scrollViewer.ViewportWidth > 0d ? _scrollViewer.ViewportWidth : ActualWidth;
        if (double.IsNaN(width) || width <= 0d)
        {
            width = 0d;
        }

        var selectionWidth = ReadDoubleToken("ElTableSelectionColumnWidth", 48d);
        var changedWidths = new List<(ElTableColumn Column, double Width)>();
        _suppressColumnNotifications = true;
        try
        {
            foreach (var column in Columns)
            {
                if ((column.Type == ElTableColumnType.Expand || column.Type == ElTableColumnType.Selection)
                    && (double.IsNaN(column.Width) || column.Width <= 0d))
                {
                    changedWidths.Add((column, column.Width));
                    column.Width = selectionWidth;
                }
            }

            _layout = ElTableLayout.Compute(Columns, width, ShowSelection, selectionWidth);
        }
        finally
        {
            foreach (var (column, original) in changedWidths)
            {
                column.Width = original;
            }

            _suppressColumnNotifications = false;
        }

        _spanCache.Clear();
        RebuildHeaderCells();
        _rowsPanel?.Refresh();
        UpdateSummary();
        UpdateEmptyState();
    }
}
