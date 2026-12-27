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
public sealed partial class ElTable : ElControlBase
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
    private string _emptyText = string.Empty;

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
        AccessibleRole = AccessibleRole.Table;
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
            NotifyAccessibilitySelectionChanged(value);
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

    /// <summary>空数据提示文本，默认取 <see cref="ElWinLocale"/> 对应文案（中文为“暂无数据”）。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string EmptyText
    {
        get => _emptyText.Length > 0 ? _emptyText : ElWinLocale.Current.EmptyText;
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
        NotifyAccessibilitySelectionChanged(-1);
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
        NotifyAccessibilitySelectionChanged(-1);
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
        NotifyAccessibilityStateChanged();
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
            NotifyAccessibilitySelectionChanged(-1);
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
        NotifyAccessibilitySelectionChanged(index);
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
        NotifyAccessibilitySelectionChanged(index);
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
        if (changed)
        {
            ExpandChanged?.Invoke(this, new ElTableRowEventArgs(IndexOfViewItem(item), item));
            NotifyAccessibilityStateChanged();
        }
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

    /// <summary>当前纵向滚动偏移（供测试与内部诊断）。</summary>
    internal int VerticalScrollOffset => _scrollOffset;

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

}
