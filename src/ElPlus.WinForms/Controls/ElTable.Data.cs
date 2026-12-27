using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ElPlus.WinForms;

public partial class ElTable
{
    private int RowHeight => (int)Math.Round(Theme.Scalar(ElTokenKeys.ControlHeightDefault, 38) + 8);

    private void SetScroll(int top, int left)
    {
        RebuildViewIfNeeded();
        var maxTop = Math.Max(0, _view.Count * RowHeight - ClientSize.Height + HeaderHeight + (ShowSummary ? RowHeight : 0));
        var maxLeft = Math.Max(0, ComputeColumnWidths().Sum(w => (int)w) - ClientSize.Width + ScrollBarSize);
        var newTop = Math.Max(0, Math.Min(top, maxTop));
        var newLeft = Math.Max(0, Math.Min(left, maxLeft));
        if (newTop == _scrollOffset && newLeft == _horizontalOffset) return;
        _scrollOffset = newTop;
        _horizontalOffset = newLeft;
        ScrollChanged?.Invoke(this, EventArgs.Empty);
        Invalidate();
    }

    private void InvalidateView()
    {
        _viewDirty = true;
        Invalidate();
        NotifyAccessibilityStateChanged();
    }

    private void SyncColumnOrder()
    {
        if (!_orderDirty && _columnOrder.Count == Columns.Count &&
            _columnOrder.Where((c, i) => !ReferenceEquals(c, Columns[i])).Count() == 0)
        {
            return;
        }
        var old = _columnOrder.ToList();
        _columnOrder.Clear();
        foreach (var column in Columns) _columnOrder.Add(column);
        if (old.Count == _columnOrder.Count)
        {
            for (var i = 0; i < old.Count; i++)
            {
                var idx = _columnOrder.IndexOf(old[i]);
                if (idx < 0) continue;
                _columnOrder.RemoveAt(idx);
                _columnOrder.Insert(i, old[i]);
            }
        }
        _orderDirty = false;
    }

    private IEnumerable<object?> EnumerateSource()
    {
        var source = _itemsSource ?? (IEnumerable)_items;
        foreach (var item in source) yield return item;
    }

    private void ApplyDefaultExpand()
    {
        if (_defaultExpandApplied || !_defaultExpandAll) return;
        foreach (var item in EnumerateSource())
        {
            if (item is null) continue;
            _expandedKeys.Add(ItemKey(item));
            foreach (var child in GetChildren(item))
            {
                if (child is not null) _expandedKeys.Add(ItemKey(child));
            }
        }
        _defaultExpandApplied = true;
    }

    private void RebuildViewIfNeeded()
    {
        if (!_viewDirty) return;
        _viewDirty = false;
        SyncColumnOrder();
        ApplyDefaultExpand();
        _view.Clear();
        _treeDepth.Clear();
        _treeHasChildren.Clear();

        var signature = FilterSignature();
        if (_filterInitialized && signature != _lastFilterSignature) FilterChanged?.Invoke(this, EventArgs.Empty);
        _filterInitialized = true;
        _lastFilterSignature = signature;

        var source = EnumerateSource().Where(item => item is not null && MatchesFilters(item)).ToList();

        if (_treeProps is null)
        {
            if (_sortOrder != ElTableSortOrder.None && _autoSort && (_sortColumnIndex >= 0 || !string.IsNullOrEmpty(_sortPropertyName)))
            {
                SortList(source, _sortPropertyName ?? string.Empty, _sortOrder);
            }
            _view.AddRange(source);
        }
        else
        {
            var childSet = new HashSet<object>(ReferenceEqualityComparer.Instance);
            foreach (var item in source)
            {
                foreach (var child in GetChildren(item!))
                {
                    if (child is not null) childSet.Add(child);
                }
            }
            var roots = source.Where(item => !childSet.Contains(item!)).ToList();
            if (_sortOrder != ElTableSortOrder.None && _autoSort && (_sortColumnIndex >= 0 || !string.IsNullOrEmpty(_sortPropertyName)))
            {
                SortList(roots, _sortPropertyName ?? string.Empty, _sortOrder);
            }
            foreach (var root in roots) AppendTreeRow(root!, 0);
        }

        if (!_reserveSelection)
        {
            _selected.RemoveWhere(item => !_view.Contains(item));
        }

        if (_selectedIndex >= _view.Count) _selectedIndex = _view.Count > 0 ? _view.Count - 1 : -1;
        if (_selectedIndex < -1) _selectedIndex = -1;
        if (_selectedIndex >= 0) _currentRow = _view[_selectedIndex];
        else if (_currentRow is not null && !_view.Contains(_currentRow)) _currentRow = null;
        _currentRowKey = _currentRow is null ? null : GetRowKey(_currentRow);
        ClampScroll();
        SyncContentControls();
    }

    private void AppendTreeRow(object item, int depth)
    {
        if (!MatchesFilters(item)) return;
        _treeDepth[item] = depth;
        _view.Add(item);
        var children = GetChildren(item);
        _treeHasChildren[item] = children.Count > 0 || IsLazyHasChildren(item);
        if (!_expandedKeys.Contains(ItemKey(item)) || children.Count == 0) return;
        if (_sortOrder != ElTableSortOrder.None && _autoSort && (_sortColumnIndex >= 0 || !string.IsNullOrEmpty(_sortPropertyName)))
        {
            SortList(children, _sortPropertyName ?? string.Empty, _sortOrder);
        }
        foreach (var child in children)
        {
            if (child is not null) AppendTreeRow(child, depth + 1);
        }
    }

    private void SortList(List<object?> list, string property, ElTableSortOrder order)
    {
        var column = _sortColumnIndex >= 0 && _sortColumnIndex < Columns.Count
            ? Columns[_sortColumnIndex]
            : Columns.FirstOrDefault(c => string.Equals(c.PropertyName, property, StringComparison.Ordinal));
        list.Sort((a, b) =>
        {
            var va = column?.SortSelector is not null ? column.SortSelector(a!) : ResolvePath(a, property);
            var vb = column?.SortSelector is not null ? column.SortSelector(b!) : ResolvePath(b, property);
            var cmp = CompareValues(va, vb);
            return order == ElTableSortOrder.Descending ? -cmp : cmp;
        });
    }

    private string FilterSignature() => string.Join("|", Enumerable.Select(Columns, c =>
        $"{c.Header}:{c.PropertyName}:{(c.FilterPredicate is null ? "" : "P")}:{(c.FilteredValue is null ? "" : string.Join(",", c.FilteredValue.Cast<object?>()))}"));

    private bool MatchesFilters(object? item)
    {
        if (item is null) return false;
        foreach (var column in Columns)
        {
            if (column.FilterPredicate is not null && !column.FilterPredicate(item)) return false;
            if (column.FilteredValue is null) continue;
            var value = ResolvePath(item, column.PropertyName);
            var text = GetCellValue(item, column);
            var allowed = false;
            foreach (var candidate in column.FilteredValue)
            {
                if (Equals(candidate, value) || Equals(candidate?.ToString(), text) ||
                    Equals(candidate?.ToString(), value?.ToString()))
                {
                    allowed = true;
                    break;
                }
            }
            if (!allowed) return false;
        }
        return true;
    }

    internal static object? ResolvePath(object? item, string? path) =>
        ElMemberPathResolver.ResolvePath(item, path, ignoreCase: true, allowFields: true);

    private string? GetCellValue(object? item, ElTableColumn column)
    {
        if (item is null) return null;
        var raw = column.TextSelector is not null ? column.TextSelector(item) : FormatCell(ResolvePath(item, column.PropertyName));
        return column.Formatter is not null ? column.Formatter(raw) : raw;
    }

    private static string? FormatCell(object? value) => value switch
    {
        null => string.Empty,
        IFormattable formattable => formattable.ToString(null, System.Globalization.CultureInfo.CurrentCulture),
        _ => value.ToString(),
    };

    private static int CompareValues(object? left, object? right)
    {
        if (left is null && right is null) return 0;
        if (left is null) return -1;
        if (right is null) return 1;
        if (left is IComparable comparable && left.GetType() == right.GetType())
            return comparable.CompareTo(right);
        return string.Compare(FormatCell(left), FormatCell(right), StringComparison.Ordinal);
    }

    private object ItemKey(object item) => GetRowKey(item) ?? item;

    private object? GetRowKey(object item) => string.IsNullOrEmpty(_rowKey) ? null : ResolvePath(item, _rowKey);

    private List<object?> GetChildren(object item)
    {
        if (_treeProps is null || item is null) return new List<object?>();
        var node = ResolvePath(item, _treeProps.ChildrenPath);
        var result = new List<object?>();
        if (node is IEnumerable enumerable && node is not string)
        {
            foreach (var child in enumerable) result.Add(child);
        }
        return result;
    }

    private bool IsLazyHasChildren(object item)
    {
        if (_treeProps is null || !_lazy || item is null) return false;
        var flag = ResolvePath(item, _treeProps.HasChildrenPath);
        return flag is true;
    }

    private bool IsSelectable(object item, int index) => _selectable?.Invoke(item, index) ?? true;

    private int IndexOfViewItem(object? item)
    {
        for (var i = 0; i < _view.Count; i++)
        {
            if (Equals(_view[i], item)) return i;
        }
        return -1;
    }

    private void SyncSelectedItemsOverride()
    {
        if (_selectedItemsOverride is null || _syncingSelectedItems) return;
        _syncingSelectedItems = true;
        try
        {
            _selectedItemsOverride.Clear();
            foreach (var item in _selected) _selectedItemsOverride.Add(item);
        }
        finally { _syncingSelectedItems = false; }
    }

    private void SyncContentControls()
    {
        RebuildViewIfNeeded();
        var emptyControl = _emptyContent as Control;
        var appendControl = _appendContent as Control;
        for (var i = Controls.Count - 1; i >= 0; i--)
        {
            var child = Controls[i];
            if (!ReferenceEquals(child, emptyControl) && !ReferenceEquals(child, appendControl))
                Controls.RemoveAt(i);
        }
        var bodyTop = _showHeader ? HeaderHeight : 0;
        var bodyHeight = Math.Max(0, ClientSize.Height - bodyTop - (_showSummary ? RowHeight : 0));

        if (emptyControl is not null)
        {
            if (emptyControl.Parent != this) Controls.Add(emptyControl);
            emptyControl.Visible = !_isLoading && _view.Count == 0;
            emptyControl.Bounds = new Rectangle(0, bodyTop, Math.Max(0, ClientSize.Width - ScrollBarSize), bodyHeight);
        }
        if (appendControl is not null)
        {
            if (appendControl.Parent != this) Controls.Add(appendControl);
            appendControl.Visible = true;
            var height = Math.Min(appendControl.Height > 0 ? appendControl.Height : RowHeight, bodyHeight);
            appendControl.Bounds = new Rectangle(0, Math.Max(bodyTop, bodyTop + bodyHeight - height),
                Math.Max(0, ClientSize.Width - ScrollBarSize), height);
        }
    }

    private void ClampScroll()
    {
        var maxTop = Math.Max(0, _view.Count * RowHeight - ClientSize.Height + HeaderHeight + (_showSummary ? RowHeight : 0));
        if (_scrollOffset > maxTop) _scrollOffset = maxTop;
        var maxLeft = Math.Max(0, ComputeColumnWidths().Sum(w => (int)w) - ClientSize.Width + ScrollBarSize);
        if (_horizontalOffset > maxLeft) _horizontalOffset = maxLeft;
    }

    private List<float> ComputeColumnWidths()
    {
        SyncColumnOrder();
        var widths = new List<float>();
        var visible = _columnOrder.Where(c => c.IsVisible).ToList();
        var available = Math.Max(0, ClientSize.Width - (_showSelection ? 36 : 0) - ScrollBarSize);
        var fixedTotal = 0f;
        var flexible = 0;
        for (var i = 0; i < visible.Count; i++)
        {
            var col = visible[i];
            if (_columnWidths.TryGetValue(i, out var custom) && custom > 0)
            {
                widths.Add(custom);
                fixedTotal += custom;
            }
            else if (col.Width > 0)
            {
                widths.Add(col.Width);
                fixedTotal += col.Width;
            }
            else
            {
                widths.Add(0);
                flexible++;
            }
        }
        if (flexible > 0)
        {
            var each = Math.Max(24f, (available - fixedTotal) / flexible);
            for (var i = 0; i < widths.Count; i++)
            {
                if (widths[i] == 0) widths[i] = each;
            }
        }
        return widths;
    }

    private static TextFormatFlags ResolveTextFlags(ElTableColumnAlign align) => align switch
    {
        ElTableColumnAlign.Center => TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding,
        ElTableColumnAlign.Right => TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding,
        _ => TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding,
    };

    /// <inheritdoc />
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        ClampScroll();
        SyncContentControls();
    }

}
