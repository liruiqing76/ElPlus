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

    private void RebuildView(bool resetScroll)
    {
        _spanCache.Clear();
        _treeMeta.Clear();
        var oldSignature = _filterSignature;
        var rows = new List<object?>();
        var sortColumn = Columns.FirstOrDefault(c => c.SortOrder != ElTableSortOrder.None);
        if (!AutoSort)
        {
            sortColumn = null;
        }

        if (ItemsSource is not null)
        {
            if (IsTreeEnabled)
            {
                ApplyTreeExpandDefaults(ItemsSource);
                _treeFilter = null;
                if (HasActiveFilters)
                {
                    _treeFilter = new HashSet<object>();
                    foreach (var item in ItemsSource)
                    {
                        if (item is not null)
                        {
                            BuildTreeFilter(item);
                        }
                    }
                }

                FlattenTreeRows(ItemsSource, 0, rows, sortColumn);
                _treeFilter = null;
            }
            else
            {
                var list = ItemsSource.Cast<object?>().ToList();
                if (HasActiveFilters)
                {
                    list = list.Where(PassesFilters).ToList();
                }

                if (sortColumn is not null)
                {
                    var order = sortColumn.SortOrder;
                    list = list
                        .OrderBy(x => x, Comparer<object?>.Create((a, b) => CompareRows(a, b, sortColumn, order)))
                        .ToList();
                }

                rows.AddRange(list);
            }
        }

        _view.Clear();
        _view.AddRange(rows);
        ApplyDefaultExpandState();
        ResolveCurrentRowFromKey();

        if (resetScroll)
        {
            if (!ReserveSelection)
            {
                _selected.Clear();
            }

            _horizontalOffset = 0d;
            _rowsPanel?.ResetForNewItems();
            SyncSelectedItemsFromInternal();
        }

        _filterSignature = ComputeFilterSignature();
        if (!string.Equals(oldSignature, _filterSignature, StringComparison.Ordinal))
        {
            FilterChanged?.Invoke(this, EventArgs.Empty);
        }

        UpdateSummary();
        UpdateEmptyState();
    }

    private bool IsTreeEnabled => TreeProps is not null || !string.IsNullOrEmpty(RowKey);

    private object? GetRowKey(object? item)
    {
        if (item is null)
        {
            return null;
        }

        if (!string.IsNullOrEmpty(RowKey))
        {
            return ElTableLayout.GetCellValue(item, RowKey) ?? item;
        }

        return item;
    }

    private HashSet<object>? _treeFilter;

    private bool BuildTreeFilter(object item)
    {
        var self = PassesFilters(item);
        var anyChild = false;
        foreach (var child in GetTreeChildren(item))
        {
            if (BuildTreeFilter(child))
            {
                anyChild = true;
            }
        }

        var include = self || anyChild;
        if (include)
        {
            _treeFilter?.Add(item);
        }

        return include;
    }

    private void FlattenTreeRows(IEnumerable source, int depth, List<object?> rows, ElTableColumn? sortColumn = null)
    {
        var items = source.Cast<object?>().Where(x => x is not null).ToList();
        if (sortColumn is not null)
        {
            var order = sortColumn.SortOrder;
            items = items
                .OrderBy(x => x, Comparer<object?>.Create((a, b) => CompareRows(a, b, sortColumn, order)))
                .ToList();
        }

        foreach (var item in items)
        {
            if (item is null || (_treeFilter is not null && !_treeFilter.Contains(item)))
            {
                continue;
            }

            var children = GetTreeChildren(item);
            var props = TreeProps ?? new ElTableTreeProps();
            var declaredHasChildren = ElTableLayout.GetCellValue(item, props.HasChildrenPath) is bool flag && flag;
            var hasChildren = children.Count > 0 || declaredHasChildren;
            _treeMeta[item] = (depth, hasChildren);
            rows.Add(item);
            if (hasChildren && _expandedTreeKeys.Contains(GetRowKey(item)!))
            {
                FlattenTreeRows(children, depth + 1, rows, sortColumn);
            }
        }
    }

    private List<object> GetTreeChildren(object item)
    {
        var props = TreeProps ?? new ElTableTreeProps();
        var children = new List<object>();
        var raw = ElTableLayout.GetCellValue(item, props.ChildrenPath) as IEnumerable;
        if (raw is null || raw is string)
        {
            return children;
        }

        foreach (var child in raw)
        {
            if (child is not null)
            {
                children.Add(child);
            }
        }

        return children;
    }

    private bool HasActiveFilters => Columns.Any(c => c.IsVisible && c.FilteredValue is { Count: > 0 });

    private bool PassesFilters(object? item)
    {
        foreach (var column in Columns)
        {
            if (!column.IsVisible || column.FilteredValue is not { Count: > 0 } filters)
            {
                continue;
            }

            var cellValue = ElTableLayout.GetCellValue(item, column.BindingPath);
            var matched = false;
            foreach (var filter in filters)
            {
                var hit = column.FilterMethod is not null
                    ? column.FilterMethod(cellValue, filter)
                    : Equals(cellValue, filter);
                if (hit)
                {
                    matched = true;
                    break;
                }
            }

            if (!matched)
            {
                return false;
            }
        }

        return true;
    }

    private string ComputeFilterSignature()
    {
        var parts = new List<string>();
        for (var i = 0; i < Columns.Count; i++)
        {
            var column = Columns[i];
            if (!column.IsVisible || column.FilteredValue is not { Count: > 0 } filters)
            {
                continue;
            }

            foreach (var filter in filters)
            {
                parts.Add($"{i}:{Convert.ToString(filter, CultureInfo.InvariantCulture)}");
            }
        }

        return string.Join("|", parts);
    }

    private int CompareRows(object? left, object? right, ElTableColumn column, ElTableSortOrder order)
    {
        if (column.SortMethod is not null)
        {
            var custom = column.SortMethod(left, right);
            return order == ElTableSortOrder.Descending ? -custom : custom;
        }

        if (!string.IsNullOrEmpty(column.SortBy))
        {
            var a = ElTableLayout.GetCellValue(left, column.SortBy);
            var b = ElTableLayout.GetCellValue(right, column.SortBy);
            if (ReferenceEquals(a, b))
            {
                return 0;
            }

            if (a is null)
            {
                return 1;
            }

            if (b is null)
            {
                return -1;
            }

            var cmp = CompareValues(a, b);
            return order == ElTableSortOrder.Descending ? -cmp : cmp;
        }

        return ElTableLayout.CompareRows(left, right, column, order);
    }

    private static int CompareValues(object a, object b)
    {
        if (a is IComparable comparable && a.GetType() == b.GetType())
        {
            return comparable.CompareTo(b);
        }

        if (TryToDouble(a, out var da) && TryToDouble(b, out var db))
        {
            return da.CompareTo(db);
        }

        return string.Compare(a.ToString(), b.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryToDouble(object value, out double number)
    {
        switch (value)
        {
            case byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal:
                number = Convert.ToDouble(value, CultureInfo.InvariantCulture);
                return true;
            default:
                number = 0d;
                return false;
        }
    }

    internal void ToggleTreeRow(int rowIndex)
    {
        var item = GetViewItem(rowIndex);
        if (item is null)
        {
            return;
        }

        var key = GetRowKey(item);
        if (key is null)
        {
            return;
        }

        var expand = !_expandedTreeKeys.Contains(key);
        SetTreeRowExpanded(item, expand);
        if (expand && Lazy && Load is not null && GetTreeChildren(item).Count == 0)
        {
            _ = LoadTreeChildrenAsync(item);
        }
    }

    private async Task LoadTreeChildrenAsync(object item)
    {
        if (Load is null)
        {
            return;
        }

        try
        {
            await Load(item);
        }
        finally
        {
            RebuildView(resetScroll: false);
            RefreshLayout();
        }
    }

    /// <summary>设置树形数据节点的展开状态并刷新视图。</summary>
    /// <param name="item">树形行数据。</param>
    /// <param name="expanded">true 展开，false 收起。</param>
    public void SetTreeRowExpanded(object item, bool expanded)
    {
        ArgumentNullException.ThrowIfNull(item);
        var key = GetRowKey(item);
        if (key is null)
        {
            return;
        }

        var changed = expanded ? _expandedTreeKeys.Add(key) : _expandedTreeKeys.Remove(key);
        if (changed)
        {
            RebuildView(resetScroll: false);
            RefreshLayout();
            ExpandChanged?.Invoke(this, new ElTableRowEventArgs(item, _view.IndexOf(item)));
        }
    }

    internal void ToggleExpandRow(int rowIndex)
    {
        var item = GetViewItem(rowIndex);
        if (item is null)
        {
            return;
        }

        SetRowExpanded(item, !_expandedRows.Contains(item));
    }

    /// <summary>设置指定行是否展开（展开内容由 <see cref="ElTableColumn.ExpandTemplate"/> 或 <see cref="ElTableColumn.CellTemplate"/> 渲染）。</summary>
    /// <param name="item">行数据。</param>
    /// <param name="expanded">true 展开，false 收起。</param>
    public void SetRowExpanded(object item, bool expanded)
    {
        ArgumentNullException.ThrowIfNull(item);
        var changed = expanded ? _expandedRows.Add(item) : _expandedRows.Remove(item);
        if (changed)
        {
            _rowsPanel?.Refresh();
            ExpandChanged?.Invoke(this, new ElTableRowEventArgs(item, _view.IndexOf(item)));
        }
    }

    private void HandleItemsSourceChanged(DependencyPropertyChangedEventArgs e)
    {
        RebuildView(resetScroll: true);
        RefreshLayout();
    }

    private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElTable)d).HandleItemsSourceChanged(e);

    private static void OnLayoutOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var table = (ElTable)d;
        table.RefreshLayout();
    }

    private static void OnAutoSortChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var table = (ElTable)d;
        table.RebuildView(resetScroll: false);
        table.RefreshLayout();
    }

    private static void OnLoadingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElTable)d).UpdateEmptyState();

    private static void OnSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var table = (ElTable)d;
        table.RebuildHeaderCells();
        table._rowsPanel?.Refresh();
    }

    private static void OnSelectedItemsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var table = (ElTable)d;
        if (table._syncingSelection)
        {
            return;
        }

        table._selected.Clear();
        if (e.NewValue is IList list)
        {
            foreach (var item in list)
            {
                if (item is not null)
                {
                    table._selected.Add(item);
                }
            }
        }

        table._rowsPanel?.Refresh();
        table.UpdateHeaderSelectionState();
    }

    private static void OnVisualOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var table = (ElTable)d;
        table.RebuildView(resetScroll: false);
        table.RefreshLayout();
    }

    private static void OnSummaryOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var table = (ElTable)d;
        table.UpdateSummary();
    }

    private CornerRadius ReadCornerRadiusTokenSafe(string key, CornerRadius fallback) =>
        TryFindResource(key) is CornerRadius value ? value : fallback;

    private void OnColumnsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        RebuildColumnSubscriptions();
        RefreshLayout();
        ApplyDefaultSort();
    }

    private void OnChildColumnsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        RebuildColumnSubscriptions();
        RefreshLayout();
        ApplyDefaultSort();
    }

    private void RebuildColumnSubscriptions()
    {
        foreach (var column in _observedColumns)
        {
            column.Changed -= OnColumnChanged;
            column.Children.CollectionChanged -= OnChildColumnsChanged;
        }

        _observedColumns.Clear();
        Visit(Columns);

        void Visit(IEnumerable<ElTableColumn> columns)
        {
            foreach (var column in columns)
            {
                if (!_observedColumns.Add(column))
                {
                    continue;
                }

                column.Changed += OnColumnChanged;
                column.Children.CollectionChanged += OnChildColumnsChanged;
                Visit(column.Children);
            }
        }
    }

    private void ApplyDefaultSort()
    {
        if (_defaultSortApplied || DefaultSort is not { } option || string.IsNullOrWhiteSpace(option.Prop))
        {
            return;
        }

        var column = Columns.FirstOrDefault(c =>
            string.Equals(c.BindingPath, option.Prop, StringComparison.Ordinal)
            || string.Equals(c.SortBy, option.Prop, StringComparison.Ordinal)
            || string.Equals(c.Header, option.Prop, StringComparison.Ordinal));
        if (column is null)
        {
            return;
        }

        _defaultSortApplied = true;
        Sort(option.Prop, option.Order);
    }

    private void ApplyTreeExpandDefaults(IEnumerable source)
    {
        var keys = ExpandRowKeys?.Cast<object?>().ToList();
        foreach (var item in source)
        {
            if (item is null)
            {
                continue;
            }

            var key = GetRowKey(item);
            var children = GetTreeChildren(item);
            var props = TreeProps ?? new ElTableTreeProps();
            var declaredHasChildren = ElTableLayout.GetCellValue(item, props.HasChildrenPath) is bool flag && flag;
            var hasChildren = children.Count > 0 || declaredHasChildren;
            if (key is not null && hasChildren)
            {
                if (DefaultExpandAll || (keys is not null && keys.Any(candidate => Equals(candidate, key))))
                {
                    _expandedTreeKeys.Add(key);
                }
            }

            if (children.Count > 0)
            {
                ApplyTreeExpandDefaults(children);
            }
        }
    }

    private void ApplyDefaultExpandState()
    {
        if (DefaultExpandAll)
        {
            var hasExpandColumn = Columns.Any(c => c.Type == ElTableColumnType.Expand);
            foreach (var item in _view)
            {
                if (item is null)
                {
                    continue;
                }

                if (hasExpandColumn)
                {
                    _expandedRows.Add(item);
                }

                if (IsTreeEnabled && _treeMeta.TryGetValue(item, out var meta) && meta.HasChildren)
                {
                    var key = GetRowKey(item);
                    if (key is not null)
                    {
                        _expandedTreeKeys.Add(key);
                    }
                }
            }
        }

        if (ExpandRowKeys is not null)
        {
            var keys = ExpandRowKeys.Cast<object?>().ToList();
            if (keys.Count > 0)
            {
                foreach (var item in _view)
                {
                    if (item is null)
                    {
                        continue;
                    }

                    var key = GetRowKey(item);
                    if (key is not null && keys.Any(candidate => Equals(candidate, key)))
                    {
                        _expandedRows.Add(item);
                        if (IsTreeEnabled)
                        {
                            _expandedTreeKeys.Add(key);
                        }
                    }
                }
            }
        }
    }

    private void ResolveCurrentRowFromKey()
    {
        if (_syncingCurrent)
        {
            return;
        }

        object? target = null;
        if (CurrentRowKey is not null)
        {
            target = _view.FirstOrDefault(item => item is not null && Equals(GetRowKey(item), CurrentRowKey));
        }

        if (!ReferenceEquals(_currentRow, target))
        {
            _currentRow = target;
            SetValue(CurrentRowPropertyKey, target);
            _rowsPanel?.Refresh();
        }
    }

    private void SetCurrentRowCore(object? item, bool updateKey)
    {
        if (ReferenceEquals(_currentRow, item))
        {
            return;
        }

        _currentRow = item;
        SetValue(CurrentRowPropertyKey, item);
        if (updateKey)
        {
            _syncingCurrent = true;
            try
            {
                SetCurrentValue(CurrentRowKeyProperty, item is null ? null : GetRowKey(item));
            }
            finally
            {
                _syncingCurrent = false;
            }
        }

        _rowsPanel?.Refresh();
        var index = item is null ? -1 : _view.IndexOf(item);
        CurrentChanged?.Invoke(this, new ElTableRowEventArgs(item, index));
    }

    private static void OnCurrentRowKeyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var table = (ElTable)d;
        if (table._syncingCurrent)
        {
            return;
        }

        object? target = null;
        if (e.NewValue is not null)
        {
            target = table._view.FirstOrDefault(item => item is not null && Equals(table.GetRowKey(item), e.NewValue));
        }

        table.SetCurrentRowCore(target, updateKey: false);
    }

    private static void OnDefaultSortChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var table = (ElTable)d;
        table._defaultSortApplied = false;
        table.ApplyDefaultSort();
    }

    private static void OnExpandOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var table = (ElTable)d;
        table.RebuildView(resetScroll: false);
        table.RefreshLayout();
    }

    private static void OnHeaderVisibilityChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var table = (ElTable)d;
        if (table._headerBorder is not null)
        {
            table._headerBorder.Visibility = table.ShowHeader ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private void OnColumnChanged(object? sender, EventArgs e)
    {
        if (_suppressingSort || _suppressColumnNotifications)
        {
            return;
        }

        RebuildView(resetScroll: false);
        var column = sender as ElTableColumn;
        if (column is not null && column.SortOrder != ElTableSortOrder.None)
        {
            _suppressingSort = true;
            try
            {
                foreach (var other in Columns)
                {
                    if (!ReferenceEquals(other, column) && other.SortOrder != ElTableSortOrder.None)
                    {
                        other.SortOrder = ElTableSortOrder.None;
                    }
                }
            }
            finally
            {
                _suppressingSort = false;
            }
        }

        RefreshLayout();
        if (column is not null)
        {
            SyncSortFromColumns();
        }
    }

    private void SyncSortFromColumns()
    {
        var column = Columns.FirstOrDefault(c => c.SortOrder != ElTableSortOrder.None);
        var order = column?.SortOrder ?? ElTableSortOrder.None;
        var changed = !ReferenceEquals(SortColumn, column) || SortOrder != order;
        if (changed)
        {
            SetValue(SortColumnPropertyKey, column);
            SetValue(SortOrderPropertyKey, order);
            if (AutoSort)
            {
                RebuildView(resetScroll: false);
                _rowsPanel?.Refresh();
                UpdateEmptyState();
            }

            UpdateSortIndicators();
            if (column is not null)
            {
                SortChanged?.Invoke(this, new ElTableSortEventArgs(column, order));
            }
        }
        else
        {
            UpdateSortIndicators();
        }
    }
}
