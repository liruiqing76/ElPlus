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

    /// <summary>选中全部行或取消全部行（受控于 <see cref="SelectedItems"/>）。</summary>
    /// <param name="selected">true 全选，false 取消全选。</param>
    public void SelectAll(bool selected)
    {
        _selected.Clear();
        if (selected)
        {
            for (var i = 0; i < _view.Count; i++)
            {
                var item = _view[i];
                if (IsRowSelectable(item, i))
                {
                    _selected.Add(item);
                }
            }
        }

        NotifySelectionChanged();
        SelectAllChanged?.Invoke(this, new ElTableSelectionEventArgs(null, -1, selected, isAllSelected: true));
    }

    /// <summary>获取当前选中行列表（按视图顺序，保留选中时追加不在视图中的行）。</summary>
    /// <returns>选中行数据集合。</returns>
    public IReadOnlyList<object?> GetSelectionRows()
    {
        var list = new List<object?>();
        foreach (var item in _view)
        {
            if (item is not null && _selected.Contains(item))
            {
                list.Add(item);
            }
        }

        if (ReserveSelection)
        {
            foreach (var item in _selected)
            {
                if (item is not null && !_view.Contains(item))
                {
                    list.Add(item);
                }
            }
        }

        return list;
    }

    /// <summary>设置当前行（传入 null 表示清空）；仅当行在当前视图中时生效。</summary>
    /// <param name="item">行数据对象。</param>
    public void SetCurrentRow(object? item)
    {
        if (item is not null && !_view.Contains(item))
        {
            return;
        }

        SetCurrentRowCore(item, updateKey: true);
    }

    /// <summary>重新计算布局（等价 Element Plus <c>doLayout</c>）。</summary>
    public void DoLayout() => RefreshLayout();

    /// <summary>设置列是否可见（等价于修改 <see cref="ElTableColumn.IsVisible"/>）。</summary>
    /// <param name="column">列定义。</param>
    /// <param name="visible">true 显示，false 隐藏。</param>
    public void SetColumnVisible(ElTableColumn column, bool visible)
    {
        ArgumentNullException.ThrowIfNull(column);
        column.IsVisible = visible;
    }

    /// <summary>获取当前可见的叶子列（分组表头会展开为子列）。</summary>
    /// <returns>可见叶子列集合。</returns>
    public IReadOnlyList<ElTableColumn> GetVisibleColumns()
    {
        var list = new List<ElTableColumn>();
        Visit(Columns);
        return list;

        void Visit(IEnumerable<ElTableColumn> columns)
        {
            foreach (var column in columns)
            {
                if (!column.IsVisible)
                {
                    continue;
                }

                if (column.Children.Count > 0)
                {
                    Visit(column.Children);
                }
                else
                {
                    list.Add(column);
                }
            }
        }
    }

    /// <summary>滚动到指定视图行。</summary>
    /// <param name="rowIndex">视图行索引（从 0 开始）。</param>
    public void ScrollTo(int rowIndex)
    {
        if (_rowsPanel is null || _view.Count == 0)
        {
            return;
        }

        var index = Math.Clamp(rowIndex, 0, _view.Count - 1);
        var top = 0d;
        for (var i = 0; i < index; i++)
        {
            top += GetRowHeight(i);
        }

        _rowsPanel.SetVerticalOffset(top);
    }

    /// <summary>滚动到指定行数据所在行。</summary>
    /// <param name="item">行数据对象。</param>
    public void ScrollTo(object item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var index = _view.IndexOf(item);
        if (index >= 0)
        {
            ScrollTo(index);
        }
    }

    /// <summary>设置纵向滚动偏移（DIP）。</summary>
    /// <param name="offset">目标偏移。</param>
    public void SetScrollTop(double offset) => _rowsPanel?.SetVerticalOffset(offset);

    /// <summary>设置横向滚动偏移（DIP）。</summary>
    /// <param name="offset">目标偏移。</param>
    public void SetScrollLeft(double offset) => _rowsPanel?.SetHorizontalOffset(offset);

    /// <summary>清除所有选中行。</summary>
    public void ClearSelection()
    {
        if (_selected.Count == 0)
        {
            return;
        }

        _selected.Clear();
        NotifySelectionChanged();
    }

    /// <summary>设置某一行的选中状态。</summary>
    /// <param name="item">行数据对象。</param>
    /// <param name="selected">true 选中，false 取消。</param>
    public void SetRowSelected(object item, bool selected)
    {
        ArgumentNullException.ThrowIfNull(item);
        var changed = selected ? _selected.Add(item) : _selected.Remove(item);
        if (changed)
        {
            NotifySelectionChanged();
            Select?.Invoke(this, new ElTableSelectionEventArgs(item, _view.IndexOf(item), selected));
        }
    }

    /// <summary>切换某一行的选中状态；不传 <paramref name="selected"/> 时取反。</summary>
    /// <param name="item">行数据对象。</param>
    /// <param name="selected">显式指定选中状态；null 表示切换。</param>
    public void ToggleRowSelection(object item, bool? selected = null)
    {
        ArgumentNullException.ThrowIfNull(item);
        SetRowSelected(item, selected ?? !_selected.Contains(item));
    }

    /// <summary>切换全部可选中行的选中状态。</summary>
    public void ToggleAllSelection()
    {
        var selectable = 0;
        var selectedCount = 0;
        for (var i = 0; i < _view.Count; i++)
        {
            var item = _view[i];
            if (!IsRowSelectable(item, i))
            {
                continue;
            }

            selectable++;
            if (item is not null && _selected.Contains(item))
            {
                selectedCount++;
            }
        }

        SelectAll(selectable == 0 || selectedCount < selectable);
    }

    /// <summary>切换某一行的展开状态；不传 <paramref name="expanded"/> 时取反。</summary>
    /// <param name="item">行数据对象。</param>
    /// <param name="expanded">显式指定展开状态；null 表示切换。</param>
    public void ToggleRowExpansion(object item, bool? expanded = null)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (IsTreeEnabled)
        {
            var key = GetRowKey(item);
            if (key is null)
            {
                return;
            }

            SetTreeRowExpanded(item, expanded ?? !_expandedTreeKeys.Contains(key));
            return;
        }

        SetRowExpanded(item, expanded ?? !_expandedRows.Contains(item));
    }

    /// <summary>按列属性或标签设置排序，并触发排序视图刷新与 <see cref="SortChanged"/>。</summary>
    /// <param name="propertyName">列的 <see cref="ElTableColumn.BindingPath"/>、<see cref="ElTableColumn.SortBy"/> 或 <see cref="ElTableColumn.Header"/>。</param>
    /// <param name="order">排序方向；默认升序。</param>
    public void Sort(string propertyName, ElTableSortOrder order = ElTableSortOrder.Ascending)
    {
        ArgumentNullException.ThrowIfNull(propertyName);
        var column = Columns.FirstOrDefault(c =>
            string.Equals(c.BindingPath, propertyName, StringComparison.Ordinal)
            || string.Equals(c.SortBy, propertyName, StringComparison.Ordinal)
            || string.Equals(c.Header, propertyName, StringComparison.Ordinal));
        if (column is null)
        {
            return;
        }

        _suppressingSort = true;
        try
        {
            foreach (var other in Columns)
            {
                if (!ReferenceEquals(other, column))
                {
                    other.SortOrder = ElTableSortOrder.None;
                }
            }
        }
        finally
        {
            _suppressingSort = false;
        }

        column.SortOrder = order;
    }

    /// <summary>清除所有列的排序状态并刷新视图。</summary>
    public void ClearSort()
    {
        var hadSort = Columns.Any(c => c.SortOrder != ElTableSortOrder.None);
        _suppressingSort = true;
        try
        {
            foreach (var column in Columns)
            {
                column.SortOrder = ElTableSortOrder.None;
            }
        }
        finally
        {
            _suppressingSort = false;
        }

        if (hadSort)
        {
            SetValue(SortColumnPropertyKey, null!);
            SetValue(SortOrderPropertyKey, ElTableSortOrder.None);
            RebuildView(resetScroll: false);
            _rowsPanel?.Refresh();
            UpdateEmptyState();
            UpdateSortIndicators();
            SortChanged?.Invoke(this, new ElTableSortEventArgs(null, ElTableSortOrder.None));
        }
    }

    /// <summary>清除所有列的筛选条件并刷新视图。</summary>
    public void ClearFilter()
    {
        foreach (var column in Columns)
        {
            if (column.FilteredValue is { Count: > 0 })
            {
                column.FilteredValue = null;
            }
        }
    }

    private void NotifySelectionChanged()
    {
        SyncSelectedItemsFromInternal();
        _rowsPanel?.Refresh();
        UpdateHeaderSelectionState();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private void SyncSelectedItemsFromInternal()
    {
        _syncingSelection = true;
        try
        {
            var list = new List<object?>();
            foreach (var item in _view)
            {
                if (item is not null && _selected.Contains(item))
                {
                    list.Add(item);
                }
            }

            if (ReserveSelection)
            {
                foreach (var item in _selected)
                {
                    if (item is not null && !_view.Contains(item))
                    {
                        list.Add(item);
                    }
                }
            }

            SetCurrentValue(SelectedItemsProperty, list);
        }
        finally
        {
            _syncingSelection = false;
        }
    }
}
