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

/// <summary>Element Plus 风格表格，GDI+ 自绘，支持排序、筛选、树形、合并单元格、汇总与选择。</summary>
public sealed class ElTable : ElControlBase
{
    private const int ScrollBarSize = 10;
    private const int HeaderHeight = 40;

    private readonly ObservableCollection<object> _items = new();
    private readonly Dictionary<int, float> _columnWidths = new();
    private readonly List<ElTableColumn> _columnOrder = new();
    private readonly HashSet<object> _selected = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<object> _expandedRows = new();
    private readonly HashSet<object> _expandedKeys = new();
    private readonly Dictionary<object, int> _treeDepth = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<object, bool> _treeHasChildren = new(ReferenceEqualityComparer.Instance);
    private readonly List<object?> _view = new();

    private IEnumerable? _itemsSource;
    private IList? _selectedItemsOverride;
    private object? _emptyContent;
    private object? _appendContent;
    private object? _currentRow;
    private object? _currentRowKey;
    private IEnumerable? _expandRowKeys;
    private ElTableSortOption? _defaultSort;
    private ElTableTreeProps? _treeProps;
    private Func<object?, int, bool>? _selectable;
    private Func<object, Task>? _load;
    private Func<ElTableCellContext, ElTableSpan>? _spanMethod;
    private Func<ElTableSummaryContext, IReadOnlyList<object?>>? _summaryMethod;
    private string? _sortPropertyName;
    private ElTableSortOrder _sortOrder = ElTableSortOrder.None;
    private string? _lastFilterSignature;
    private bool _filterInitialized;
    private bool _defaultExpandApplied;
    private bool _viewDirty = true;
    private bool _orderDirty = true;
    private bool _syncingSelectedItems;
    private bool _syncingSelectedIndex;

    private int _selectedIndex = -1;
    private int _scrollOffset;
    private int _horizontalOffset;
    private int _hoverRow = -1;
    private int _hoverHeaderColumn = -1;
    private int _sortColumnIndex = -1;
    private bool _sortAscending = true;
    private bool _stripe;
    private bool _border;
    private bool _showHeader = true;
    private bool _autoSort = true;
    private bool _isLoading;
    private bool _showSelection;
    private bool _reserveSelection;
    private bool _highlightCurrentRow;
    private bool _showOverflowTooltip;
    private bool _showSummary;
    private bool _columnDragEnabled;
    private bool _rowDragEnabled;
    private bool _defaultExpandAll;
    private bool _lazy;
    private string? _rowKey;
    private string _emptyText = "暂无数据";

    private ElTableColumn? _dragColumn;
    private int _dragColumnIndex = -1;
    private int _dragColumnTarget = -1;
    private int _dragStartX;
    private int _dragRowIndex = -1;
    private int _dragRowTarget = -1;
    private int _dragStartY;
    private bool _dragRowActive;

    /// <summary>初始化表格。</summary>
    public ElTable()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        _items.CollectionChanged += (_, _) => InvalidateView();
        Columns.CollectionChanged += (_, e) =>
        {
            if (e.OldItems is not null)
            {
                foreach (ElTableColumn old in e.OldItems) old.OnChanged = null;
            }
            if (e.NewItems is not null)
            {
                foreach (ElTableColumn added in e.NewItems) added.OnChanged = InvalidateView;
            }
            _orderDirty = true;
            InvalidateView();
        };
        foreach (var column in Columns) column.OnChanged = InvalidateView;
    }

    /// <summary>传统行集合；当 <see cref="ItemsSource"/> 为 null 时作为数据源。</summary>
    public ObservableCollection<object> Items => _items;

    /// <summary>外部数据源，默认 null；设置后优先于 <see cref="Items"/>。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IEnumerable? ItemsSource
    {
        get => _itemsSource;
        set
        {
            if (ReferenceEquals(_itemsSource, value)) return;
            _itemsSource = value;
            InvalidateView();
        }
    }

    /// <summary>列定义集合。</summary>
    public ObservableCollection<ElTableColumn> Columns { get; } = new();

    /// <summary>当前选中行显示索引，默认 -1。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            RebuildViewIfNeeded();
            if (value < -1 || value >= _view.Count) return;
            if (_selectedIndex == value) return;
            _selectedIndex = value;
            _currentRow = value >= 0 ? _view[value] : null;
            _currentRowKey = _currentRow is null ? null : GetRowKey(_currentRow);
            if (!_syncingSelectedIndex) SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }
    }

    /// <summary>当前选中行数据对象，默认 null。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? SelectedItem
    {
        get
        {
            RebuildViewIfNeeded();
            return _selectedIndex >= 0 && _selectedIndex < _view.Count ? _view[_selectedIndex] : null;
        }
    }

    /// <summary>是否显示斑马纹，默认 false。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Stripe
    {
        get => _stripe;
        set { if (_stripe == value) return; _stripe = value; Invalidate(); }
    }

    /// <summary>是否显示边框，默认 false。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Border
    {
        get => _border;
        set { if (_border == value) return; _border = value; Invalidate(); }
    }

    /// <summary>是否显示表头，默认 true。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ShowHeader
    {
        get => _showHeader;
        set { if (_showHeader == value) return; _showHeader = value; InvalidateView(); }
    }

    /// <summary>空数据提示文本，默认“暂无数据”。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string EmptyText
    {
        get => _emptyText;
        set { _emptyText = value ?? string.Empty; Invalidate(); }
    }

    /// <summary>空数据自定义内容（字符串或 <see cref="Control"/>），默认 null。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? EmptyContent
    {
        get => _emptyContent;
        set { _emptyContent = value; SyncContentControls(); Invalidate(); }
    }

    /// <summary>表格尾部追加内容（字符串或 <see cref="Control"/>），默认 null。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? AppendContent
    {
        get => _appendContent;
        set { _appendContent = value; SyncContentControls(); Invalidate(); }
    }

    /// <summary>是否允许本地自动排序，默认 true。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool AutoSort
    {
        get => _autoSort;
        set { if (_autoSort == value) return; RebuildViewIfNeeded(); _autoSort = value; }
    }

    /// <summary>是否处于加载中状态，默认 false。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsLoading
    {
        get => _isLoading;
        set { if (_isLoading == value) return; _isLoading = value; SyncContentControls(); Invalidate(); }
    }

    /// <summary>是否显示行选择复选框列，默认 false。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ShowSelection
    {
        get => _showSelection;
        set { if (_showSelection == value) return; _showSelection = value; Invalidate(); }
    }

    /// <summary>筛选后是否保留已隐藏行的选中状态，默认 false。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ReserveSelection
    {
        get => _reserveSelection;
        set { if (_reserveSelection == value) return; _reserveSelection = value; InvalidateView(); }
    }

    /// <summary>是否高亮当前行，默认 false。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool HighlightCurrentRow
    {
        get => _highlightCurrentRow;
        set { if (_highlightCurrentRow == value) return; _highlightCurrentRow = value; Invalidate(); }
    }

    /// <summary>单元格内容溢出时是否显示悬浮提示，默认 false。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ShowOverflowTooltip
    {
        get => _showOverflowTooltip;
        set
        {
            if (_showOverflowTooltip == value) return;
            _showOverflowTooltip = value;
            if (!value) ElWinOverlayManager.HideTooltip();
        }
    }

    /// <summary>是否显示表尾汇总行，默认 false。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ShowSummary
    {
        get => _showSummary;
        set { if (_showSummary == value) return; _showSummary = value; Invalidate(); }
    }

    /// <summary>是否允许拖拽表头调整列顺序，默认 false。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ColumnDragEnabled
    {
        get => _columnDragEnabled;
        set { _columnDragEnabled = value; }
    }

    /// <summary>是否允许拖拽行调整顺序，默认 false。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool RowDragEnabled
    {
        get => _rowDragEnabled;
        set { _rowDragEnabled = value; }
    }

    /// <summary>是否默认展开全部树形节点，默认 false。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool DefaultExpandAll
    {
        get => _defaultExpandAll;
        set
        {
            if (_defaultExpandAll == value) return;
            _defaultExpandAll = value;
            if (value) _defaultExpandApplied = false;
            InvalidateView();
        }
    }

    /// <summary>是否启用懒加载子节点，默认 false。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Lazy
    {
        get => _lazy;
        set { _lazy = value; }
    }

    /// <summary>用于读取行唯一键的属性名，默认 null。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? RowKey
    {
        get => _rowKey;
        set { _rowKey = value; Invalidate(); }
    }

    /// <summary>树形子节点配置，默认 null。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ElTableTreeProps? TreeProps
    {
        get => _treeProps;
        set { _treeProps = value; InvalidateView(); }
    }

    /// <summary>初始默认排序配置，默认 null。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ElTableSortOption? DefaultSort
    {
        get => _defaultSort;
        set
        {
            if (ReferenceEquals(_defaultSort, value)) return;
            _defaultSort = value;
            if (value is not null && !string.IsNullOrEmpty(value.Prop))
            {
                Sort(value.Prop!, value.Order);
            }
        }
    }

    /// <summary>决定某行是否可选中的谓词，默认 null（全部可选）。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<object?, int, bool>? Selectable
    {
        get => _selectable;
        set { _selectable = value; }
    }

    /// <summary>树形节点懒加载委托，默认 null。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<object, Task>? Load
    {
        get => _load;
        set { _load = value; }
    }

    /// <summary>单元格合并计算回调，默认 null。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<ElTableCellContext, ElTableSpan>? SpanMethod
    {
        get => _spanMethod;
        set { _spanMethod = value; Invalidate(); }
    }

    /// <summary>表尾汇总计算回调，默认 null。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<ElTableSummaryContext, IReadOnlyList<object?>>? SummaryMethod
    {
        get => _summaryMethod;
        set { _summaryMethod = value; Invalidate(); }
    }

    /// <summary>外部绑定的选中行集合，默认 null。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IList? SelectedItems
    {
        get => _selectedItemsOverride;
        set
        {
            _selectedItemsOverride = value;
            if (value is null) return;
            _syncingSelectedItems = true;
            try
            {
                _selected.Clear();
                foreach (var item in value.Cast<object?>())
                {
                    if (item is not null) _selected.Add(item);
                }
            }
            finally { _syncingSelectedItems = false; }
            Invalidate();
        }
    }

    /// <summary>当前行数据对象，默认 null。</summary>
    public object? CurrentRow => _currentRow;

    /// <summary>当前行键值；赋值时按 <see cref="RowKey"/> 查找并设置当前行。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? CurrentRowKey
    {
        get => _currentRowKey;
        set
        {
            if (value is null)
            {
                SetCurrentRow(null);
                return;
            }
            RebuildViewIfNeeded();
            foreach (var item in _view)
            {
                if (item is not null && Equals(GetRowKey(item), value))
                {
                    SetCurrentRow(item);
                    return;
                }
            }
        }
    }

    /// <summary>初始展开的行键集合，默认 null。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IEnumerable? ExpandRowKeys
    {
        get => _expandRowKeys;
        set
        {
            _expandRowKeys = value;
            if (value is not null)
            {
                foreach (var key in value) _expandedKeys.Add(key);
            }
            InvalidateView();
        }
    }

    /// <summary>当前排序方向，默认 <see cref="ElTableSortOrder.None"/>。</summary>
    public ElTableSortOrder SortOrder => _sortOrder;

    /// <summary>当前排序列，默认 null。</summary>
    public ElTableColumn? SortColumn => _sortColumnIndex >= 0 && _sortColumnIndex < Columns.Count
        ? Columns[_sortColumnIndex]
        : null;

    /// <summary>当前排序是否升序。</summary>
    public bool SortAscending => _sortAscending;

    /// <summary>当前显示行数（含树形展开行），默认 0。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int RowCount
    {
        get { RebuildViewIfNeeded(); return _view.Count; }
    }

    /// <summary>当前垂直滚动偏移（像素），默认 0。</summary>
    public int ScrollTop => _scrollOffset;

    /// <summary>当前水平滚动偏移（像素），默认 0。</summary>
    public int ScrollLeft => _horizontalOffset;

    /// <summary>选中行变化事件（兼容旧 API）。</summary>
    public event EventHandler? SelectedIndexChanged;

    /// <summary>行单击事件。</summary>
    public event EventHandler<ElTableRowEventArgs>? RowClick;

    /// <summary>单元格单击事件。</summary>
    public event EventHandler<ElTableCellEventArgs>? CellClick;

    /// <summary>排序变化事件。</summary>
    public event EventHandler<ElTableSortEventArgs>? SortChanged;

    /// <summary>当前行变化事件。</summary>
    public event EventHandler<ElTableRowEventArgs>? CurrentChanged;

    /// <summary>行或树节点展开状态变化事件。</summary>
    public event EventHandler<ElTableRowEventArgs>? ExpandChanged;

    /// <summary>列筛选变化事件。</summary>
    public event EventHandler? FilterChanged;

    /// <summary>单元格双击事件。</summary>
    public event EventHandler<ElTableCellEventArgs>? CellDoubleClick;

    /// <summary>单元格右键事件。</summary>
    public event EventHandler<ElTableCellEventArgs>? CellContextMenu;

    /// <summary>表头单击事件。</summary>
    public event EventHandler<ElTableCellEventArgs>? HeaderClick;

    /// <summary>表头右键事件。</summary>
    public event EventHandler<ElTableCellEventArgs>? HeaderContextMenu;

    /// <summary>行双击事件。</summary>
    public event EventHandler<ElTableRowEventArgs>? RowDoubleClick;

    /// <summary>行右键事件。</summary>
    public event EventHandler<ElTableRowEventArgs>? RowContextMenu;

    /// <summary>行拖放事件。</summary>
    public event EventHandler<ElTableRowDropEventArgs>? RowDrop;

    /// <summary>单行选择状态变化事件。</summary>
#pragma warning disable CS0108 // 与 Control.Select 同名，按 Element Plus 语义暴露选择事件
    public event EventHandler<ElTableSelectionEventArgs>? Select;
#pragma warning restore CS0108

    /// <summary>全选状态变化事件。</summary>
    public event EventHandler<ElTableSelectionEventArgs>? SelectAllChanged;

    /// <summary>选择集合变化事件。</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>滚动位置变化事件。</summary>
    public event EventHandler? ScrollChanged;

    /// <summary>按列索引排序。</summary>
    /// <param name="columnIndex">列在 <see cref="Columns"/> 中的索引。</param>
    /// <param name="ascending">是否升序，默认 true。</param>
    public void SortBy(int columnIndex, bool ascending = true)
    {
        if (columnIndex < 0 || columnIndex >= Columns.Count) return;
        var column = Columns[columnIndex];
        _sortColumnIndex = columnIndex;
        _sortPropertyName = column.SortSelector is null ? column.PropertyName : null;
        _sortOrder = ascending ? ElTableSortOrder.Ascending : ElTableSortOrder.Descending;
        _sortAscending = ascending;
        for (var i = 0; i < Columns.Count; i++)
        {
            Columns[i].SortOrder = i == columnIndex ? _sortOrder : ElTableSortOrder.None;
        }
        if (_autoSort) InvalidateView();
        SortChanged?.Invoke(this, new ElTableSortEventArgs(column, ascending));
    }

    /// <summary>按属性名排序，对应 Element Plus <c>sort</c> 方法。</summary>
    /// <param name="propertyName">排序属性名。</param>
    /// <param name="order">排序方向，默认升序。</param>
    public void Sort(string propertyName, ElTableSortOrder order = ElTableSortOrder.Ascending)
    {
        if (string.IsNullOrEmpty(propertyName)) return;
        var index = -1;
        for (var i = 0; i < Columns.Count; i++)
        {
            var column = Columns[i];
            if (string.Equals(column.PropertyName, propertyName, StringComparison.Ordinal) ||
                string.Equals(column.Header, propertyName, StringComparison.Ordinal))
            {
                index = i;
                break;
            }
        }
        _sortPropertyName = propertyName;
        _sortOrder = order;
        _sortColumnIndex = index;
        _sortAscending = order != ElTableSortOrder.Descending;
        for (var i = 0; i < Columns.Count; i++)
        {
            Columns[i].SortOrder = i == index ? order : ElTableSortOrder.None;
        }
        if (order == ElTableSortOrder.None) _sortPropertyName = null;
        if (_autoSort && order != ElTableSortOrder.None) InvalidateView();
        SortChanged?.Invoke(this, new ElTableSortEventArgs(index >= 0 ? Columns[index] : null, _sortAscending));
    }

    /// <summary>清除排序。</summary>
    public void ClearSort()
    {
        _sortColumnIndex = -1;
        _sortPropertyName = null;
        _sortOrder = ElTableSortOrder.None;
        foreach (var column in Columns) column.SortOrder = ElTableSortOrder.None;
        InvalidateView();
        SortChanged?.Invoke(this, new ElTableSortEventArgs(null, false));
    }

    /// <summary>清除所有列筛选条件。</summary>
    public void ClearFilter()
    {
        foreach (var column in Columns)
        {
            column.FilteredValue = null;
            column.FilterPredicate = null;
        }
        InvalidateView();
    }

    /// <summary>清除所有选中行。</summary>
    public void ClearSelection()
    {
        if (_selected.Count == 0) return;
        _selected.Clear();
        SyncSelectedItemsOverride();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
        SelectAllChanged?.Invoke(this, new ElTableSelectionEventArgs(null, -1, false, true));
        Invalidate();
    }

    /// <summary>全选或取消全选所有可选行。</summary>
    /// <param name="selected">是否选中。</param>
    public void SelectAll(bool selected)
    {
        RebuildViewIfNeeded();
        var changed = false;
        for (var i = 0; i < _view.Count; i++)
        {
            var item = _view[i];
            if (item is null || !IsSelectable(item, i)) continue;
            if (selected) changed |= _selected.Add(item);
            else changed |= _selected.Remove(item);
        }
        if (!changed) return;
        SyncSelectedItemsOverride();
        SelectAllChanged?.Invoke(this, new ElTableSelectionEventArgs(null, -1, selected, true));
        SelectionChanged?.Invoke(this, EventArgs.Empty);
        Invalidate();
    }

    /// <summary>切换全选状态。</summary>
    public void ToggleAllSelection()
    {
        RebuildViewIfNeeded();
        var selectable = 0;
        var selectedCount = 0;
        for (var i = 0; i < _view.Count; i++)
        {
            var item = _view[i];
            if (item is null || !IsSelectable(item, i)) continue;
            selectable++;
            if (_selected.Contains(item)) selectedCount++;
        }
        SelectAll(selectable == 0 || selectedCount < selectable);
    }

    /// <summary>获取选中行数据（含跨筛选保留的行）。</summary>
    public IReadOnlyList<object?> GetSelectionRows()
    {
        RebuildViewIfNeeded();
        var result = new List<object?>();
        foreach (var item in _view)
        {
            if (item is not null && _selected.Contains(item)) result.Add(item);
        }
        if (_reserveSelection)
        {
            foreach (var item in _selected)
            {
                if (!_view.Contains(item)) result.Add(item);
            }
        }
        return result;
    }

    /// <summary>获取可见列（按当前列顺序，排除隐藏列）。</summary>
    public IReadOnlyList<ElTableColumn> GetVisibleColumns()
    {
        SyncColumnOrder();
        return _columnOrder.Where(c => c.IsVisible).ToList();
    }

    /// <summary>设置列是否可见。</summary>
    /// <param name="column">目标列。</param>
    /// <param name="visible">是否可见。</param>
    public void SetColumnVisible(ElTableColumn column, bool visible)
    {
        if (column is null || column.IsVisible == visible) return;
        column.IsVisible = visible;
        Invalidate();
    }

    /// <summary>设置当前行；仅在数据视图中的行生效，传 null 清除当前行。</summary>
    /// <param name="item">目标行数据。</param>
    public void SetCurrentRow(object? item)
    {
        RebuildViewIfNeeded();
        if (item is null)
        {
            _currentRow = null;
            _currentRowKey = null;
            _selectedIndex = -1;
            CurrentChanged?.Invoke(this, new ElTableRowEventArgs(-1, null));
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
            return;
        }
        var index = IndexOfViewItem(item);
        if (index < 0) return;
        _currentRow = item;
        _currentRowKey = GetRowKey(item);
        _syncingSelectedIndex = true;
        try { SelectedIndex = index; }
        finally { _syncingSelectedIndex = false; }
        CurrentChanged?.Invoke(this, new ElTableRowEventArgs(index, item));
        Invalidate();
    }

    /// <summary>设置指定行的选中状态。</summary>
    /// <param name="item">目标行数据。</param>
    /// <param name="selected">是否选中。</param>
    public void SetRowSelected(object? item, bool selected)
    {
        if (item is null) return;
        RebuildViewIfNeeded();
        var index = IndexOfViewItem(item);
        if (index < 0) return;
        var changed = selected ? _selected.Add(item) : _selected.Remove(item);
        if (!changed) return;
        SyncSelectedItemsOverride();
        Select?.Invoke(this, new ElTableSelectionEventArgs(item, index, selected));
        SelectionChanged?.Invoke(this, EventArgs.Empty);
        Invalidate();
    }

    /// <summary>切换行选中状态。</summary>
    /// <param name="item">目标行数据。</param>
    /// <param name="selected">显式目标状态；null 表示切换。</param>
    public void ToggleRowSelection(object? item, bool? selected = null)
    {
        if (item is null) return;
        SetRowSelected(item, selected ?? !_selected.Contains(item));
    }

    /// <summary>设置普通行的展开状态。</summary>
    /// <param name="item">目标行数据。</param>
    /// <param name="expanded">是否展开。</param>
    public void SetRowExpanded(object item, bool expanded)
    {
        if (item is null) return;
        var key = ItemKey(item);
        var changed = expanded ? _expandedRows.Add(key) : _expandedRows.Remove(key);
        if (changed) ExpandChanged?.Invoke(this, new ElTableRowEventArgs(IndexOfViewItem(item), item));
        Invalidate();
    }

    /// <summary>设置树形行的展开状态。</summary>
    /// <param name="item">目标行数据。</param>
    /// <param name="expanded">是否展开。</param>
    public void SetTreeRowExpanded(object item, bool expanded)
    {
        if (item is null) return;
        var key = ItemKey(item);
        var changed = expanded ? _expandedKeys.Add(key) : _expandedKeys.Remove(key);
        if (changed)
        {
            if (_lazy && expanded && _load is not null &&
                (GetChildren(item) is not { Count: > 0 }))
            {
                _ = _load(item);
            }
            ExpandChanged?.Invoke(this, new ElTableRowEventArgs(IndexOfViewItem(item), item));
            InvalidateView();
        }
    }

    /// <summary>切换行展开状态；树形模式委派给 <see cref="SetTreeRowExpanded"/>。</summary>
    /// <param name="item">目标行数据。</param>
    /// <param name="expanded">显式目标状态；null 表示切换。</param>
    public void ToggleRowExpansion(object item, bool? expanded = null)
    {
        if (item is null) return;
        if (_treeProps is not null)
        {
            var isExpanded = _expandedKeys.Contains(ItemKey(item));
            SetTreeRowExpanded(item, expanded ?? !isExpanded);
        }
        else
        {
            var isExpanded = _expandedRows.Contains(ItemKey(item));
            SetRowExpanded(item, expanded ?? !isExpanded);
        }
    }

    /// <summary>滚动至指定显示行。</summary>
    /// <param name="rowIndex">行显示索引。</param>
    public void ScrollTo(int rowIndex)
    {
        RebuildViewIfNeeded();
        if (rowIndex < 0 || rowIndex >= _view.Count) return;
        SetScroll(rowIndex * RowHeight, _horizontalOffset);
    }

    /// <summary>滚动至指定行数据。</summary>
    /// <param name="item">目标行数据。</param>
    public void ScrollTo(object item)
    {
        RebuildViewIfNeeded();
        var index = IndexOfViewItem(item);
        if (index >= 0) ScrollTo(index);
    }

    /// <summary>设置垂直滚动偏移。</summary>
    /// <param name="top">垂直偏移像素。</param>
    public void SetScrollTop(int top) => SetScroll(top, _horizontalOffset);

    /// <summary>设置水平滚动偏移。</summary>
    /// <param name="left">水平偏移像素。</param>
    public void SetScrollLeft(int left) => SetScroll(_scrollOffset, left);

    /// <summary>重新计算列宽与布局。</summary>
    public void DoLayout()
    {
        _columnWidths.Clear();
        SyncColumnOrder();
        Invalidate();
    }

    /// <summary>按指定行索引与列获取显示文本。</summary>
    /// <param name="rowIndex">显示行索引。</param>
    /// <param name="column">目标列。</param>
    public string? GetCellText(int rowIndex, ElTableColumn column)
    {
        RebuildViewIfNeeded();
        if (rowIndex < 0 || rowIndex >= _view.Count || column is null) return null;
        return GetCellValue(_view[rowIndex], column);
    }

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
            if (_sortOrder != ElTableSortOrder.None && _autoSort && !string.IsNullOrEmpty(_sortPropertyName))
            {
                SortList(source, _sortPropertyName!, _sortOrder);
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
            if (_sortOrder != ElTableSortOrder.None && _autoSort && !string.IsNullOrEmpty(_sortPropertyName))
            {
                SortList(roots, _sortPropertyName!, _sortOrder);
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
        if (_sortOrder != ElTableSortOrder.None && _autoSort && !string.IsNullOrEmpty(_sortPropertyName))
        {
            SortList(children, _sortPropertyName!, _sortOrder);
        }
        foreach (var child in children)
        {
            if (child is not null) AppendTreeRow(child, depth + 1);
        }
    }

    private void SortList(List<object?> list, string property, ElTableSortOrder order)
    {
        var column = Columns.FirstOrDefault(c => string.Equals(c.PropertyName, property, StringComparison.Ordinal));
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

    internal static object? ResolvePath(object? item, string? path)
    {
        if (item is null || string.IsNullOrEmpty(path)) return item;
        object? current = item;
        foreach (var segment in path.Split('.'))
        {
            if (current is null) return null;
            current = current.GetType()
                .GetProperty(segment, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase)
                ?.GetValue(current)
                ?? current.GetType()
                    .GetField(segment, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase)
                    ?.GetValue(current);
        }
        return current;
    }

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

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        RebuildViewIfNeeded();
        var dpi = DpiScale;
        var h = ScaleF(HeaderHeight);
        var rowH = ScaleF(RowHeight);
        var selW = _showSelection ? ScaleF(36) : 0f;
        var bar = ScaleF(ScrollBarSize);
        var contentWidth = Math.Max(0, bounds.Width - bar);
        var bodyTop = _showHeader ? bounds.Top + h : bounds.Top;
        var bodyBottom = bounds.Bottom - (_showSummary ? rowH : 0);
        var bodyHeight = Math.Max(0, bodyBottom - bodyTop);
        var widths = Enumerable.Select(ComputeColumnWidths(), w => ScaleF(w)).ToList();
        var totalWidth = widths.Sum();
        var offsetX = ScaleF(_horizontalOffset);

        using var bgBrush = new SolidBrush(theme.Color("BgBase"));
        g.FillRectangle(bgBrush, Rectangle.Round(bounds));

        if (_border)
        {
            using var outerBorderPen = new Pen(theme.Color("BorderLight"), 1f);
            g.DrawRectangle(outerBorderPen, Rectangle.Round(new RectangleF(bounds.Left + 0.5f, bounds.Top + 0.5f, bounds.Width - 1, bounds.Height - 1)));
        }

        using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase, 14), FontStyle.Regular, dpi);
        using var headFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase, 14), FontStyle.Bold, dpi);
        using var textBrush = new SolidBrush(theme.Color("TextPrimary"));
        using var headBrush = new SolidBrush(theme.Color("TextRegular"));
        using var borderPen = new Pen(theme.Color("BorderLight"), 1f);
        using var gridPen = new Pen(theme.Color("Border"), 1f);
        using var headBrushFill = new SolidBrush(theme.Color("FillLight"));
        using var hoverBrush = new SolidBrush(theme.Color("FillLight"));
        using var selectedBrush = new SolidBrush(theme.Color("PrimaryLight9"));
        using var stripeBrush = new SolidBrush(theme.Color("FillLight"));
        using var placeholderBrush = new SolidBrush(theme.Color("TextPlaceholder"));

        if (totalWidth > contentWidth + offsetX) offsetX = Math.Max(0, totalWidth - contentWidth);

        var visibleColumns = GetVisibleColumns();
        var colRects = new List<RectangleF>();
        var x = bounds.Left + selW - offsetX;
        foreach (var width in widths)
        {
            colRects.Add(new RectangleF(x, bounds.Top, width, _showHeader ? h : bodyHeight));
            x += width;
        }

        if (_showHeader)
        {
            g.FillRectangle(headBrushFill, new RectangleF(bounds.Left, bounds.Top, bounds.Width, h));
            if (selW > 0)
            {
                var selRect = new RectangleF(bounds.Left, bounds.Top, selW, h);
                g.FillRectangle(headBrushFill, selRect);
                g.DrawRectangle(borderPen, Rectangle.Round(selRect));
                DrawCheckBox(g, selRect, _view.Count > 0 && _view.All(v => v is not null && _selected.Contains(v)), theme, dpi);
            }
            for (var c = 0; c < colRects.Count; c++)
            {
                var rect = colRects[c];
                if (rect.Right < bounds.Left || rect.Left > bounds.Right) continue;
                var column = visibleColumns[c];
                g.DrawRectangle(borderPen, Rectangle.Round(rect));
                var label = column.Header ?? string.Empty;
                if (_sortColumnIndex >= 0 && ReferenceEquals(Columns[_sortColumnIndex], column) && _sortOrder != ElTableSortOrder.None)
                {
                    label += _sortOrder == ElTableSortOrder.Ascending ? " ↑" : " ↓";
                }
                var sortFlags = ResolveTextFlags(column.Align);
                ElPainter.DrawText(g, label, Rectangle.Round(rect), headFont, headBrush.Color, sortFlags);
                if (c == _hoverHeaderColumn && _columnDragEnabled)
                {
                    ElPainter.FillRounded(g, new RectangleF(rect.Left, rect.Top, ScaleF(3), rect.Height),
                        ScaleF(1), theme.Color("Primary"));
                }
            }
            g.DrawLine(gridPen, bounds.Left, bounds.Top + h, bounds.Right, bounds.Top + h);
        }

        var clip = new RectangleF(bounds.Left, bodyTop, contentWidth, bodyHeight);
        g.SetClip(Rectangle.Round(clip));
        try
        {
            var first = Math.Max(0, _scrollOffset / RowHeight);
            var last = Math.Min(_view.Count - 1, (int)Math.Ceiling((float)(_scrollOffset + bodyHeight) / RowHeight) + 1);
            var spanSkip = new HashSet<(int Row, int Col)>();
            for (var r = first; r <= last && r < _view.Count; r++)
            {
                var item = _view[r];
                var ry = bodyTop + ScaleF(r * RowHeight - _scrollOffset);
                var rowRect = new RectangleF(bounds.Left, ry, totalWidth + selW, rowH);
                var isCurrent = HighlightCurrentRow && item is not null && Equals(item, _currentRow);
                var isSelected = item is not null && _selected.Contains(item);
                if (isSelected || isCurrent) g.FillRectangle(selectedBrush, rowRect);
                else if (Stripe && r % 2 == 1) g.FillRectangle(stripeBrush, rowRect);
                else if (r == _hoverRow) g.FillRectangle(hoverBrush, rowRect);

                if (selW > 0)
                {
                    var cell = new RectangleF(bounds.Left, ry, selW, rowH);
                    g.DrawRectangle(gridPen, Rectangle.Round(cell));
                    DrawCheckBox(g, cell, isSelected, theme, dpi);
                }

                for (var c = 0; c < colRects.Count; c++)
                {
                    if (spanSkip.Contains((r, c))) continue;
                    var rect = new RectangleF(colRects[c].Left, ry, colRects[c].Width, rowH);
                    var column = visibleColumns[c];
                    var rowSpan = 1;
                    var colSpan = 1;
                    if (_spanMethod is not null)
                    {
                        var span = _spanMethod(new ElTableCellContext(item, r, c, column));
                        if (span.RowSpan == 0 || span.ColumnSpan == 0) continue;
                        rowSpan = Math.Max(1, span.RowSpan);
                        colSpan = Math.Max(1, Math.Min(span.ColumnSpan, colRects.Count - c));
                        for (var sr = r; sr < Math.Min(_view.Count, r + rowSpan); sr++)
                            for (var sc = c; sc < c + colSpan; sc++)
                                if (sr != r || sc != c) spanSkip.Add((sr, sc));
                        rect.Width = colRects.Skip(c).Take(colSpan).Sum(w => w.Width);
                        rect.Height = ScaleF(RowHeight * rowSpan);
                    }
                    g.DrawRectangle(gridPen, Rectangle.Round(rect));
                    var text = GetCellValue(item, column);
                    if (_treeDepth.TryGetValue(item!, out var depth) && depth > 0)
                    {
                        var indent = ScaleF(14 * depth);
                        rect.X += indent;
                        rect.Width -= indent;
                    }
                    var flags = ResolveTextFlags(column.Align);
                    ElPainter.DrawText(g, text, Rectangle.Round(rect), font, textBrush.Color, flags);
                }
                g.DrawLine(gridPen, bounds.Left, ry + rowH, bounds.Right, ry + rowH);
            }

            if (_view.Count == 0 && _emptyContent is not string)
            {
                var label = _isLoading ? "加载中..." : _emptyText;
                ElPainter.DrawText(g, label, Rectangle.Round(new RectangleF(bounds.Left, bodyTop, contentWidth, bodyHeight)),
                    font, placeholderBrush.Color, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
            if (_emptyContent is string emptyText)
            {
                ElPainter.DrawText(g, emptyText, Rectangle.Round(new RectangleF(bounds.Left, bodyTop, contentWidth, bodyHeight)),
                    font, placeholderBrush.Color, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
            if (_appendContent is string appendText)
            {
                ElPainter.DrawText(g, appendText, Rectangle.Round(new RectangleF(bounds.Left, bodyBottom - rowH, contentWidth, rowH)),
                    font, placeholderBrush.Color, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }
        finally { g.ResetClip(); }

        if (_showSummary)
        {
            var summaryY = bodyBottom;
            using var summaryBrush = new SolidBrush(theme.Color("FillLight"));
            g.FillRectangle(summaryBrush, new RectangleF(bounds.Left, summaryY, bounds.Width, rowH));
            g.DrawLine(gridPen, bounds.Left, summaryY, bounds.Right, summaryY);
            var summaryValues = _summaryMethod?.Invoke(new ElTableSummaryContext(visibleColumns, _view));
            if (summaryValues is not null)
            {
                for (var c = 0; c < colRects.Count && c < summaryValues.Count; c++)
                {
                    var rect = new RectangleF(colRects[c].Left, summaryY, colRects[c].Width, rowH);
                    ElPainter.DrawText(g, FormatCell(summaryValues[c]), Rectangle.Round(rect), font, textBrush.Color,
                        ResolveTextFlags(visibleColumns[c].Align));
                }
            }
        }

        if (_view.Count * RowHeight > bodyHeight)
        {
            var trackH = Math.Max(20f, bodyHeight - ScaleF(24));
            var thumbH = Math.Max(16f, trackH * bodyHeight / (_view.Count * RowHeight));
            var ratio = _scrollOffset / (float)Math.Max(1, _view.Count * RowHeight - bodyHeight);
            var thumbY = bodyTop + ratio * (trackH - thumbH);
            var sb = new RectangleF(bounds.Right - bar, bodyTop, bar, bodyHeight);
            using var trackBrush = new SolidBrush(theme.Color("FillLight"));
            g.FillRectangle(trackBrush, sb);
            using var thumbBrush = new SolidBrush(theme.Color("Border"));
            ElPainter.FillRounded(g, new RectangleF(sb.Left + ScaleF(2), thumbY, sb.Width - ScaleF(4), thumbH), ScaleF(4), thumbBrush.Color);
        }
    }

    private static void DrawCheckBox(Graphics g, RectangleF cell, bool selected, ElWinTheme theme, float dpi)
    {
        var size = ScaleF(14, dpi);
        var box = new RectangleF(cell.Left + (cell.Width - size) / 2, cell.Top + (cell.Height - size) / 2, size, size);
        using var pen = new Pen(theme.Color(selected ? "Primary" : "Border"), 1.5f);
        using var fill = new SolidBrush(theme.Color(selected ? "Primary" : "BgBase"));
        g.FillRectangle(fill, Rectangle.Round(box));
        g.DrawRectangle(pen, Rectangle.Round(box));
        if (selected)
        {
            using var tick = new Pen(theme.Color("BgBase"), 1.8f);
            g.DrawLines(tick, new[]
            {
                new PointF(box.Left + size * 0.22f, box.Top + size * 0.52f),
                new PointF(box.Left + size * 0.43f, box.Top + size * 0.74f),
                new PointF(box.Left + size * 0.78f, box.Top + size * 0.28f),
            });
        }
    }

    private static float ScaleF(float dip, float dpi) => dip * dpi / 96f;

    private (int Row, int Col, RectangleF Rect) HitTest(int x, int y)
    {
        RebuildViewIfNeeded();
        var widths = ComputeColumnWidths();
        var column = GetVisibleColumns();
        var selW = _showSelection ? 36 : 0;
        var headerH = _showHeader ? HeaderHeight : 0;
        var offsetX = _horizontalOffset;
        var totalWidth = widths.Sum(w => (int)w);
        if (totalWidth + selW - offsetX < ClientSize.Width - ScrollBarSize)
            offsetX = Math.Max(0, totalWidth + selW - ClientSize.Width + ScrollBarSize);

        var px = x + offsetX - selW;
        var col = -1;
        var cx = 0;
        for (var i = 0; i < widths.Count; i++)
        {
            if (px >= cx && px < cx + widths[i]) { col = i; break; }
            cx += (int)widths[i];
        }
        var row = y >= headerH ? (y - headerH + _scrollOffset) / RowHeight : -1;
        if (row >= _view.Count) row = -1;
        var rect = col >= 0
            ? new RectangleF(selW + cx - offsetX, headerH, widths[col], y < headerH ? headerH : RowHeight)
            : RectangleF.Empty;
        return (row, col, rect);
    }

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        RebuildViewIfNeeded();
        var hit = HitTest(e.X, e.Y);
        var headerH = _showHeader ? HeaderHeight : 0;

        if (e.Button == MouseButtons.Left && e.Clicks == 2)
        {
            if (hit.Row < 0 && hit.Col >= 0 && e.Y < headerH)
            {
                var col = GetVisibleColumns()[hit.Col];
                CellDoubleClick?.Invoke(this, new ElTableCellEventArgs(-1, Columns.IndexOf(col), col, null, col.Header));
            }
            else if (hit.Row >= 0)
            {
                var item = _view[hit.Row];
                if (hit.Col >= 0)
                {
                    var col = GetVisibleColumns()[hit.Col];
                    CellDoubleClick?.Invoke(this, new ElTableCellEventArgs(hit.Row, Columns.IndexOf(col), col, item, GetCellValue(item, col)));
                }
                RowDoubleClick?.Invoke(this, new ElTableRowEventArgs(hit.Row, item));
            }
            return;
        }

        if (e.Button != MouseButtons.Left) return;

        if (e.Y < headerH)
        {
            _dragStartX = e.X;
            if (hit.Col >= 0)
            {
                _dragColumnIndex = hit.Col;
                _dragColumn = GetVisibleColumns()[hit.Col];
                _dragColumnTarget = hit.Col;
            }
            return;
        }

        if (_showSelection && e.X < 36)
        {
            if (hit.Row >= 0) ToggleRowSelection(_view[hit.Row]);
            return;
        }

        if (hit.Row >= 0)
        {
            SelectedIndex = hit.Row;
            SetCurrentRow(_view[hit.Row]);
            RowClick?.Invoke(this, new ElTableRowEventArgs(hit.Row, _view[hit.Row]));
            if (hit.Col >= 0)
            {
                var col = GetVisibleColumns()[hit.Col];
                CellClick?.Invoke(this, new ElTableCellEventArgs(hit.Row, Columns.IndexOf(col), col, _view[hit.Row], GetCellValue(_view[hit.Row], col)));
            }
            if (_treeProps is not null && _treeDepth.TryGetValue(_view[hit.Row]!, out var depth))
            {
                if (e.X >= 36 + depth * 14 && e.X < 36 + (depth + 1) * 14)
                {
                    ToggleRowExpansion(_view[hit.Row]!);
                    return;
                }
            }
            if (_rowDragEnabled)
            {
                _dragRowIndex = hit.Row;
                _dragRowTarget = hit.Row;
                _dragStartY = e.Y;
                _dragRowActive = false;
            }
        }
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var hit = HitTest(e.X, e.Y);
        var headerH = _showHeader ? HeaderHeight : 0;
        var newHoverRow = e.Y < headerH ? -1 : hit.Row;
        var newHoverHeader = e.Y < headerH ? hit.Col : -1;
        if (newHoverRow != _hoverRow || newHoverHeader != _hoverHeaderColumn)
        {
            _hoverRow = newHoverRow;
            _hoverHeaderColumn = newHoverHeader;
            Invalidate();
        }

        if (_columnDragEnabled && _dragColumn is not null)
        {
            var widths = ComputeColumnWidths();
            var selW = _showSelection ? 36 : 0;
            var pos = e.X + _horizontalOffset - selW;
            var acc = 0;
            var target = 0;
            for (var i = 0; i < widths.Count; i++)
            {
                if (pos >= acc + widths[i] / 2) target = i + 1;
                acc += (int)widths[i];
            }
            _dragColumnTarget = Math.Min(GetVisibleColumns().Count - 1, Math.Max(0, target));
        }

        if (_rowDragEnabled && _dragRowIndex >= 0 && Math.Abs(e.Y - _dragStartY) > 4)
        {
            _dragRowActive = true;
            _dragRowTarget = Math.Max(0, Math.Min(_view.Count - 1, (e.Y - headerH + _scrollOffset) / RowHeight));
        }

        if (_showOverflowTooltip && e.Y >= headerH && hit.Row >= 0 && hit.Col >= 0)
        {
            var col = GetVisibleColumns()[hit.Col];
            var text = GetCellValue(_view[hit.Row], col);
            using var font = Theme.CreateFont((float)Theme.Scalar(ElTokenKeys.FontSizeBase, 14), FontStyle.Regular, DpiScale);
            if (!string.IsNullOrEmpty(text) && ElPainter.MeasureText(text, font).Width > hit.Rect.Width)
                ElWinOverlayManager.ShowTooltip(this, text!);
            else
                ElWinOverlayManager.HideTooltip();
        }
        else if (_showOverflowTooltip)
        {
            ElWinOverlayManager.HideTooltip();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        var hit = HitTest(e.X, e.Y);
        var headerH = _showHeader ? HeaderHeight : 0;

        if (e.Button == MouseButtons.Right)
        {
            if (e.Y < headerH)
            {
                if (hit.Col >= 0)
                {
                    var col = GetVisibleColumns()[hit.Col];
                    HeaderContextMenu?.Invoke(this, new ElTableCellEventArgs(-1, Columns.IndexOf(col), col, null, col.Header));
                }
            }
            else if (hit.Row >= 0)
            {
                var item = _view[hit.Row];
                if (hit.Col >= 0)
                {
                    var col = GetVisibleColumns()[hit.Col];
                    CellContextMenu?.Invoke(this, new ElTableCellEventArgs(hit.Row, Columns.IndexOf(col), col, item, GetCellValue(item, col)));
                }
                RowContextMenu?.Invoke(this, new ElTableRowEventArgs(hit.Row, item));
            }
            _dragColumn = null;
            _dragRowIndex = -1;
            return;
        }

        if (e.Button != MouseButtons.Left) return;

        if (_dragColumn is null && e.Y < headerH && hit.Col >= 0)
        {
            var column = GetVisibleColumns()[hit.Col];
            var index = Columns.IndexOf(column);
            HeaderClick?.Invoke(this, new ElTableCellEventArgs(-1, index, column, null, column.Header));
            if (column.Sortable) SortBy(index, !(_sortColumnIndex == index && _sortAscending));
            return;
        }

        if (_dragColumn is null && !_dragRowActive && e.Y >= headerH && hit.Row >= 0 && SelectedIndex != hit.Row)
        {
            SelectedIndex = hit.Row;
            RowClick?.Invoke(this, new ElTableRowEventArgs(hit.Row, _view[hit.Row]));
            if (hit.Col >= 0)
            {
                var col = GetVisibleColumns()[hit.Col];
                CellClick?.Invoke(this, new ElTableCellEventArgs(hit.Row, Columns.IndexOf(col), col, _view[hit.Row], GetCellValue(_view[hit.Row], col)));
            }
        }

        if (_dragColumn is not null)
        {
            var moved = _dragColumnIndex != _dragColumnTarget;
            if (moved)
            {
                SyncColumnOrder();
                var from = _columnOrder.IndexOf(_dragColumn);
                if (from >= 0)
                {
                    var to = Math.Max(0, Math.Min(_columnOrder.Count - 1, _dragColumnTarget));
                    _columnOrder.RemoveAt(from);
                    _columnOrder.Insert(to, _dragColumn);
                    _orderDirty = false;
                    Invalidate();
                }
            }
            if (!moved && e.Y < headerH)
            {
                var index = Columns.IndexOf(_dragColumn);
                HeaderClick?.Invoke(this, new ElTableCellEventArgs(-1, index, _dragColumn, null, _dragColumn.Header));
                if (_dragColumn.Sortable) SortBy(index, !(_sortColumnIndex == index && _sortAscending));
            }
            _dragColumn = null;
            _dragColumnIndex = -1;
            _dragColumnTarget = -1;
            return;
        }

        if (_dragRowActive && _dragRowIndex >= 0 && _dragRowTarget >= 0 && _dragRowIndex != _dragRowTarget)
        {
            var sourceIndex = _dragRowIndex;
            var targetIndex = _dragRowTarget;
            RowDrop?.Invoke(this, new ElTableRowDropEventArgs(sourceIndex, targetIndex));
            var list = (_itemsSource as IList) ?? _items;
            if (sourceIndex >= 0 && sourceIndex < list.Count && targetIndex >= 0 && targetIndex < list.Count)
            {
                var item = list[sourceIndex];
                list.RemoveAt(sourceIndex);
                list.Insert(targetIndex, item);
                InvalidateView();
            }
        }
        _dragRowIndex = -1;
        _dragRowActive = false;
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoverRow = -1;
        _hoverHeaderColumn = -1;
        _dragColumn = null;
        _dragRowIndex = -1;
        _dragRowActive = false;
        if (_showOverflowTooltip) ElWinOverlayManager.HideTooltip();
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        SetScroll(_scrollOffset - (e.Delta > 0 ? RowHeight : -RowHeight), _horizontalOffset);
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Down) SelectedIndex = Math.Min(_view.Count - 1, _selectedIndex + 1);
        else if (e.KeyCode == Keys.Up) SelectedIndex = Math.Max(0, _selectedIndex - 1);
        else if (e.KeyCode == Keys.Space && _selectedIndex >= 0) ToggleRowSelection(_view[_selectedIndex]);
    }
}
