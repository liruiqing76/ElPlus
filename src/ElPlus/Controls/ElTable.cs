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
[TemplatePart(Name = PartRoot, Type = typeof(Border))]
[TemplatePart(Name = PartHeaderHost, Type = typeof(ContentPresenter))]
[TemplatePart(Name = PartScrollViewer, Type = typeof(ScrollViewer))]
[TemplatePart(Name = PartEmpty, Type = typeof(Border))]
[TemplatePart(Name = PartLoading, Type = typeof(Border))]
public class ElTable : Control
{
    /// <summary>模板根元素部件名。</summary>
    public const string PartRoot = "PART_Root";

    /// <summary>表头宿主部件名。</summary>
    public const string PartHeaderHost = "PART_HeaderHost";

    /// <summary>表格主体滚动区部件名。</summary>
    public const string PartScrollViewer = "PART_ScrollViewer";

    /// <summary>空态层部件名。</summary>
    public const string PartEmpty = "PART_Empty";

    /// <summary>加载态层部件名。</summary>
    public const string PartLoading = "PART_Loading";

    private static readonly DependencyPropertyKey SortColumnPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(SortColumn), typeof(ElTableColumn), typeof(ElTable), new FrameworkPropertyMetadata(null));

    private static readonly DependencyPropertyKey SortOrderPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(SortOrder), typeof(ElTableSortOrder), typeof(ElTable), new FrameworkPropertyMetadata(ElTableSortOrder.None));

    private readonly HashSet<object?> _selected = new();
    private readonly List<object?> _view = new();
    private readonly List<(ElTableColumn Column, Path Up, Path Down)> _sortIndicators = new();
    private ElTableLayoutResult _layout = new();
    private Border? _root;
    private Border? _emptyBorder;
    private Border? _loadingBorder;
    private ScrollViewer? _scrollViewer;
    private ElTableRow? _headerRow;
    private ElTableRowsPanel? _rowsPanel;
    private ElCheckbox? _headerCheckBox;
    private double _horizontalOffset;
    private double _lastViewportWidth = double.NaN;
    private bool _syncingSelection;
    private bool _suppressCheck;
    private bool _suppressingSort;

    static ElTable()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElTable), new FrameworkPropertyMetadata(typeof(ElTable)));
    }

    /// <summary>初始化表格并监听列集合变化。</summary>
    public ElTable()
    {
        Columns = new ObservableCollection<ElTableColumn>();
        Columns.CollectionChanged += OnColumnsChanged;
        Loaded += (_, _) => RefreshLayout();
    }

    /// <summary>列定义集合。</summary>
    public ObservableCollection<ElTableColumn> Columns { get; }

    /// <summary>表格数据源，默认 null。</summary>
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
        nameof(ItemsSource), typeof(IEnumerable), typeof(ElTable),
        new FrameworkPropertyMetadata(null, OnItemsSourceChanged));

    /// <summary>是否显示内置选择列（固定在左侧），默认 false。</summary>
    public static readonly DependencyProperty ShowSelectionProperty = DependencyProperty.Register(
        nameof(ShowSelection), typeof(bool), typeof(ElTable),
        new FrameworkPropertyMetadata(false, OnLayoutOptionChanged));

    /// <summary>是否在本地自动排序；为 false 时仅触发 <see cref="SortChanged"/>（受控模式），默认 true。</summary>
    public static readonly DependencyProperty AutoSortProperty = DependencyProperty.Register(
        nameof(AutoSort), typeof(bool), typeof(ElTable),
        new FrameworkPropertyMetadata(true, OnAutoSortChanged));

    /// <summary>是否处于加载态，默认 false。</summary>
    public static readonly DependencyProperty IsLoadingProperty = DependencyProperty.Register(
        nameof(IsLoading), typeof(bool), typeof(ElTable),
        new FrameworkPropertyMetadata(false, OnLoadingChanged));

    /// <summary>空数据时显示的文本，默认“暂无数据”。</summary>
    public static readonly DependencyProperty EmptyTextProperty = DependencyProperty.Register(
        nameof(EmptyText), typeof(string), typeof(ElTable), new FrameworkPropertyMetadata("暂无数据"));

    /// <summary>是否启用斑马纹，默认 false。</summary>
    public static readonly DependencyProperty StripeProperty = DependencyProperty.Register(
        nameof(Stripe), typeof(bool), typeof(ElTable), new FrameworkPropertyMetadata(false));

    /// <summary>当前选中行的集合（双向绑定默认开启），默认 null 视为空集合。</summary>
    public static readonly DependencyProperty SelectedItemsProperty = DependencyProperty.Register(
        nameof(SelectedItems), typeof(IList), typeof(ElTable),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedItemsChanged));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElTable), OnSizeChanged);

    /// <summary>当前排序列（只读），默认 null。</summary>
    public static readonly DependencyProperty SortColumnProperty = SortColumnPropertyKey.DependencyProperty;

    /// <summary>当前排序方向（只读），默认 <see cref="ElTableSortOrder.None"/>。</summary>
    public static readonly DependencyProperty SortOrderProperty = SortOrderPropertyKey.DependencyProperty;

    /// <summary>表格数据源，默认 null。</summary>
    public IEnumerable? ItemsSource
    {
        get => (IEnumerable?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    /// <summary>是否显示内置选择列，默认 false。</summary>
    public bool ShowSelection
    {
        get => (bool)GetValue(ShowSelectionProperty);
        set => SetValue(ShowSelectionProperty, value);
    }

    /// <summary>是否本地自动排序，默认 true。</summary>
    public bool AutoSort
    {
        get => (bool)GetValue(AutoSortProperty);
        set => SetValue(AutoSortProperty, value);
    }

    /// <summary>是否处于加载态，默认 false。</summary>
    public bool IsLoading
    {
        get => (bool)GetValue(IsLoadingProperty);
        set => SetValue(IsLoadingProperty, value);
    }

    /// <summary>空数据时显示的文本，默认“暂无数据”。</summary>
    public string EmptyText
    {
        get => (string?)GetValue(EmptyTextProperty) ?? "暂无数据";
        set => SetValue(EmptyTextProperty, value);
    }

    /// <summary>是否启用斑马纹，默认 false。</summary>
    public bool Stripe
    {
        get => (bool)GetValue(StripeProperty);
        set => SetValue(StripeProperty, value);
    }

    /// <summary>当前选中行的集合，默认 null。</summary>
    public IList? SelectedItems
    {
        get => (IList?)GetValue(SelectedItemsProperty);
        set => SetValue(SelectedItemsProperty, value);
    }

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域。</summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <summary>当前排序列（只读）。</summary>
    public ElTableColumn? SortColumn => (ElTableColumn?)GetValue(SortColumnProperty);

    /// <summary>当前排序方向（只读）。</summary>
    public ElTableSortOrder SortOrder => (ElTableSortOrder)GetValue(SortOrderProperty);

    /// <summary>当前视图行数（排序 / 数据源变化后的可见行数量）。</summary>
    public int RowCount => _view.Count;

    /// <summary>排序状态变化时触发。</summary>
    public event EventHandler<ElTableSortEventArgs>? SortChanged;

    /// <summary>选中行变化时触发。</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>点击行时触发。</summary>
    public event EventHandler<ElTableRowEventArgs>? RowClick;

    internal double RowHeight => ReadDoubleToken(RowHeightTokenKey(), 40d);

    internal double TotalTableWidth => _layout.TotalWidth;

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_scrollViewer is not null)
        {
            _scrollViewer.ScrollChanged -= OnScrollChanged;
        }

        base.OnApplyTemplate();

        _root = GetTemplateChild(PartRoot) as Border;
        _emptyBorder = GetTemplateChild(PartEmpty) as Border;
        _loadingBorder = GetTemplateChild(PartLoading) as Border;
        _scrollViewer = GetTemplateChild(PartScrollViewer) as ScrollViewer;

        var headerHost = GetTemplateChild(PartHeaderHost) as ContentPresenter;
        if (headerHost is not null)
        {
            _headerRow = CreateRow();
            _headerRow.IsHeader = true;
            _headerRow.OwnerTable = this;
            headerHost.Content = _headerRow;
        }

        if (_scrollViewer is not null)
        {
            _rowsPanel = new ElTableRowsPanel(this);
            _scrollViewer.Content = _rowsPanel;
            _scrollViewer.ScrollChanged += OnScrollChanged;
            _lastViewportWidth = double.NaN;
        }

        RebuildView(resetScroll: true);
        RefreshLayout();
    }

    /// <summary>按当前排序状态重建视图（供数据源变化、排序变化调用）。</summary>
    internal object? GetViewItem(int index) => index >= 0 && index < _view.Count ? _view[index] : null;

    internal void OnRowTemplateApplied(ElTableRow row)
    {
        if (row.IsHeader)
        {
            if (ReferenceEquals(row, _headerRow))
            {
                BuildHeaderCells(row);
            }

            return;
        }

        PrepareRow(row, row.RowIndex);
    }

    internal void PrepareRow(ElTableRow row, int index)
    {
        row.OwnerTable = this;
        row.RowIndex = index;
        row.IsHeader = false;
        var item = GetViewItem(index);
        row.IsSelected = item is not null && _selected.Contains(item);
        row.IsEven = Stripe && (index & 1) == 1;
        row.Height = RowHeight;
        row.FontSize = CurrentFontSize();
        if (row.MainCanvas is null)
        {
            return;
        }

        BuildBodyCells(row, item);
        row.OffsetX = _horizontalOffset;
        ApplyRowLayers(row);
    }

    internal void ApplyRowLayers(ElTableRow row)
    {
        var showShadow = _horizontalOffset > 0d && (_layout.FixedLeftWidth > 0d || _layout.FixedRightWidth > 0d);
        row.ApplyLayers(_layout.TotalWidth, _layout.FixedLeftWidth, _layout.FixedRightWidth, showShadow);
    }

    internal void OnHorizontalOffsetChanged(double offset)
    {
        _horizontalOffset = offset;
        if (_headerRow is not null)
        {
            _headerRow.OffsetX = offset;
            ApplyRowLayers(_headerRow);
        }

        _rowsPanel?.ApplyHorizontalOffset(offset);
    }

    internal void RaiseRowClick(int rowIndex)
    {
        if (rowIndex >= 0 && rowIndex < _view.Count)
        {
            RowClick?.Invoke(this, new ElTableRowEventArgs(_view[rowIndex], rowIndex));
        }
    }

    private ElTableRow CreateRow()
    {
        var row = new ElTableRow();
        if (TryFindResource(typeof(ElTableRow)) is Style style)
        {
            row.Style = style;
        }

        row.ApplyTemplate();
        return row;
    }

    private void BuildBodyCells(ElTableRow row, object? item)
    {
        var main = row.MainCanvas!;
        var left = row.FixedLeftCanvas!;
        var right = row.FixedRightCanvas!;
        main.Children.Clear();
        left.Children.Clear();
        right.Children.Clear();

        var height = RowHeight;
        var padding = CellPadding();
        var borderThickness = ReadThicknessToken("ElTableCellBorderThickness", new Thickness(0, 0, 1, 0));
        foreach (var layout in _layout.Columns)
        {
            var cell = new Border
            {
                Width = layout.Width,
                Height = height,
                Padding = layout.IsSelection ? new Thickness(0) : padding,
                BorderThickness = borderThickness,
                Background = null,
            };
            cell.SetResourceReference(Border.BorderBrushProperty, "ElBrushBorderLighter");

            if (layout.IsSelection)
            {
                var check = new ElCheckbox
                {
                    IsChecked = item is not null && _selected.Contains(item),
                    Size = ElSize.Small,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Focusable = false,
                };
                check.Checked += (_, _) =>
                {
                    if (!_suppressCheck && item is not null)
                    {
                        SetRowSelected(item, true);
                    }
                };
                check.Unchecked += (_, _) =>
                {
                    if (!_suppressCheck && item is not null)
                    {
                        SetRowSelected(item, false);
                    }
                };
                cell.Child = check;
            }
            else if (layout.Column is { } column)
            {
                if (column.CellTemplate is not null)
                {
                    cell.Child = new ContentPresenter
                    {
                        Content = item,
                        ContentTemplate = column.CellTemplate,
                        HorizontalAlignment = column.Alignment,
                        VerticalAlignment = VerticalAlignment.Center,
                    };
                }
                else
                {
                    var value = ElTableLayout.GetCellValue(item, column.BindingPath);
                    var text = new TextBlock
                    {
                        Text = value is null ? string.Empty : Convert.ToString(value, CultureInfo.CurrentCulture) ?? string.Empty,
                        VerticalAlignment = VerticalAlignment.Center,
                        TextTrimming = TextTrimming.CharacterEllipsis,
                        TextAlignment = ToTextAlignment(column.Alignment),
                    };
                    text.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextRegular");
                    cell.Child = text;
                }
            }

            Canvas.SetTop(cell, 0d);
            switch (layout.Fixed)
            {
                case ElTableColumnFixed.Left:
                    Canvas.SetLeft(cell, layout.FixedOffset);
                    left.Children.Add(cell);
                    break;
                case ElTableColumnFixed.Right:
                    Canvas.SetLeft(cell, layout.FixedOffset);
                    right.Children.Add(cell);
                    break;
                default:
                    Canvas.SetLeft(cell, layout.Left);
                    main.Children.Add(cell);
                    break;
            }
        }
    }

    private void BuildHeaderCells(ElTableRow row)
    {
        if (row.MainCanvas is null)
        {
            return;
        }

        row.OwnerTable = this;
        row.IsHeader = true;
        row.Height = ReadDoubleToken("ElTableHeaderHeight", 40d);
        row.FontSize = CurrentFontSize();
        _sortIndicators.Clear();
        _headerCheckBox = null;
        var main = row.MainCanvas;
        var left = row.FixedLeftCanvas!;
        var right = row.FixedRightCanvas!;
        main.Children.Clear();
        left.Children.Clear();
        right.Children.Clear();

        var height = row.Height;
        var padding = CellPadding();
        var borderThickness = ReadThicknessToken("ElTableCellBorderThickness", new Thickness(0, 0, 1, 0));
        var sortIconSize = ReadDoubleToken("ElTableSortIconSize", 10d);
        var sortIconGap = ReadThicknessToken("ElTableSortIconGap", new Thickness(4, 0, 0, 0));
        foreach (var layout in _layout.Columns)
        {
            var cell = new Border
            {
                Width = layout.Width,
                Height = height,
                Padding = layout.IsSelection ? new Thickness(0) : padding,
                BorderThickness = borderThickness,
                Background = null,
            };
            cell.SetResourceReference(Border.BorderBrushProperty, "ElBrushBorderLighter");

            if (layout.IsSelection)
            {
                var check = new ElCheckbox
                {
                    Size = ElSize.Small,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Focusable = false,
                };
                check.Checked += OnHeaderCheckChanged;
                check.Unchecked += OnHeaderCheckChanged;
                _headerCheckBox = check;
                cell.Child = check;
            }
            else if (layout.Column is { } column)
            {
                if (column.HeaderTemplate is not null)
                {
                    cell.Child = new ContentPresenter
                    {
                        Content = column,
                        ContentTemplate = column.HeaderTemplate,
                        HorizontalAlignment = column.Alignment,
                        VerticalAlignment = VerticalAlignment.Center,
                    };
                }
                else
                {
                    var panel = new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        HorizontalAlignment = column.Alignment,
                        VerticalAlignment = VerticalAlignment.Center,
                    };
                    var text = new TextBlock
                    {
                        Text = column.EffectiveHeader,
                        VerticalAlignment = VerticalAlignment.Center,
                    };
                    text.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextSecondary");
                    text.SetResourceReference(TextBlock.FontWeightProperty, "ElTableHeaderFontWeight");
                    panel.Children.Add(text);

                    if (column.Sortable)
                    {
                        var arrows = new StackPanel
                        {
                            Orientation = Orientation.Vertical,
                            Margin = sortIconGap,
                            VerticalAlignment = VerticalAlignment.Center,
                        };
                        var up = new Path
                        {
                            Data = ElIcons.CaretTop,
                            Stretch = Stretch.Uniform,
                            Width = sortIconSize,
                            Height = sortIconSize,
                        };
                        var down = new Path
                        {
                            Data = ElIcons.CaretBottom,
                            Stretch = Stretch.Uniform,
                            Width = sortIconSize,
                            Height = sortIconSize,
                        };
                        up.SetResourceReference(Shape.FillProperty, "ElBrushTextPlaceholder");
                        down.SetResourceReference(Shape.FillProperty, "ElBrushTextPlaceholder");
                        arrows.Children.Add(up);
                        arrows.Children.Add(down);
                        panel.Children.Add(arrows);
                        _sortIndicators.Add((column, up, down));
                    }

                    cell.Child = panel;
                    if (column.Sortable)
                    {
                        cell.Cursor = Cursors.Hand;
                        cell.MouseLeftButtonDown += (_, e) => OnHeaderClick(column, e);
                    }
                }
            }

            Canvas.SetTop(cell, 0d);
            switch (layout.Fixed)
            {
                case ElTableColumnFixed.Left:
                    Canvas.SetLeft(cell, layout.FixedOffset);
                    left.Children.Add(cell);
                    break;
                case ElTableColumnFixed.Right:
                    Canvas.SetLeft(cell, layout.FixedOffset);
                    right.Children.Add(cell);
                    break;
                default:
                    Canvas.SetLeft(cell, layout.Left);
                    main.Children.Add(cell);
                    break;
            }
        }

        row.OffsetX = _horizontalOffset;
        ApplyRowLayers(row);
        UpdateSortIndicators();
        UpdateHeaderSelectionState();
    }

    private void OnHeaderClick(ElTableColumn column, MouseButtonEventArgs e)
    {
        if (!column.Sortable)
        {
            return;
        }

        var next = column.SortOrder switch
        {
            ElTableSortOrder.None => ElTableSortOrder.Ascending,
            ElTableSortOrder.Ascending => ElTableSortOrder.Descending,
            _ => ElTableSortOrder.None,
        };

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

        column.SortOrder = next;
        e.Handled = true;
    }

    private void OnHeaderCheckChanged(object sender, RoutedEventArgs e)
    {
        if (_suppressCheck || _headerCheckBox is null)
        {
            return;
        }

        SelectAll(_headerCheckBox.IsChecked == true);
    }

    private void UpdateSortIndicators()
    {
        foreach (var (column, up, down) in _sortIndicators)
        {
            up.SetResourceReference(
                Shape.FillProperty,
                column.SortOrder == ElTableSortOrder.Ascending ? "ElBrushPrimary" : "ElBrushTextPlaceholder");
            down.SetResourceReference(
                Shape.FillProperty,
                column.SortOrder == ElTableSortOrder.Descending ? "ElBrushPrimary" : "ElBrushTextPlaceholder");
        }
    }

    private void UpdateHeaderSelectionState()
    {
        if (_headerCheckBox is null)
        {
            return;
        }

        var total = _view.Count;
        var selectedCount = 0;
        foreach (var item in _view)
        {
            if (item is not null && _selected.Contains(item))
            {
                selectedCount++;
            }
        }

        _suppressCheck = true;
        try
        {
            _headerCheckBox.IsChecked = total > 0 && selectedCount == total;
            _headerCheckBox.IsIndeterminate = selectedCount > 0 && selectedCount < total;
        }
        finally
        {
            _suppressCheck = false;
        }
    }

    private void OnScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (Math.Abs(e.ViewportWidth - _lastViewportWidth) > 0.5d)
        {
            _lastViewportWidth = e.ViewportWidth;
            RefreshLayout();
        }
    }

    private void RefreshLayout()
    {
        var width = _scrollViewer is not null && _scrollViewer.ViewportWidth > 0d ? _scrollViewer.ViewportWidth : ActualWidth;
        if (double.IsNaN(width) || width <= 0d)
        {
            width = 0d;
        }

        _layout = ElTableLayout.Compute(
            Columns,
            width,
            ShowSelection,
            ReadDoubleToken("ElTableSelectionColumnWidth", 48d));

        if (_headerRow is not null)
        {
            BuildHeaderCells(_headerRow);
        }

        _rowsPanel?.Refresh();
        UpdateEmptyState();
    }

    private void RebuildView(bool resetScroll)
    {
        _view.Clear();
        if (ItemsSource is not null)
        {
            foreach (var item in ItemsSource)
            {
                _view.Add(item);
            }
        }

        var sortColumn = Columns.FirstOrDefault(c => c.SortOrder != ElTableSortOrder.None);
        if (AutoSort && sortColumn is not null)
        {
            var order = sortColumn.SortOrder;
            var sorted = _view
                .OrderBy(x => x, Comparer<object?>.Create((a, b) => ElTableLayout.CompareRows(a, b, sortColumn, order)))
                .ToList();
            _view.Clear();
            _view.AddRange(sorted);
        }

        if (resetScroll)
        {
            _selected.Clear();
            _horizontalOffset = 0d;
            _rowsPanel?.ResetForNewItems();
            SyncSelectedItemsFromInternal();
        }

        UpdateEmptyState();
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
        if (table._headerRow is not null)
        {
            table.BuildHeaderCells(table._headerRow);
        }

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

    private void OnColumnsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems is not null)
        {
            foreach (ElTableColumn column in e.OldItems)
            {
                column.Changed -= OnColumnChanged;
            }
        }

        if (e.NewItems is not null)
        {
            foreach (ElTableColumn column in e.NewItems)
            {
                column.Changed += OnColumnChanged;
            }
        }

        RefreshLayout();
    }

    private void OnColumnChanged(object? sender, EventArgs e)
    {
        if (_suppressingSort)
        {
            return;
        }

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

    /// <summary>选中全部行或取消全部行（受控于 <see cref="SelectedItems"/>）。</summary>
    /// <param name="selected">true 全选，false 取消全选。</param>
    public void SelectAll(bool selected)
    {
        _selected.Clear();
        if (selected)
        {
            foreach (var item in _view)
            {
                if (item is not null)
                {
                    _selected.Add(item);
                }
            }
        }

        NotifySelectionChanged();
    }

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

            SetCurrentValue(SelectedItemsProperty, list);
        }
        finally
        {
            _syncingSelection = false;
        }
    }

    private void UpdateEmptyState()
    {
        if (_emptyBorder is not null)
        {
            _emptyBorder.Visibility = !IsLoading && _view.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        if (_loadingBorder is not null)
        {
            _loadingBorder.Visibility = IsLoading ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private double CurrentFontSize()
    {
        var size = ElSizeScope.GetEffectiveSize(this);
        var key = size switch
        {
            ElSize.Small => "ElTableFontSizeSmall",
            ElSize.Large => "ElTableFontSizeLarge",
            _ => "ElTableFontSizeDefault",
        };
        return ReadDoubleToken(key, 14d);
    }

    private Thickness CellPadding()
    {
        var size = ElSizeScope.GetEffectiveSize(this);
        var key = size switch
        {
            ElSize.Small => "ElTableCellPaddingSmall",
            ElSize.Large => "ElTableCellPaddingLarge",
            _ => "ElTableCellPaddingDefault",
        };
        return ReadThicknessToken(key, new Thickness(10, 0, 10, 0));
    }

    private string RowHeightTokenKey()
    {
        var size = ElSizeScope.GetEffectiveSize(this);
        return size switch
        {
            ElSize.Small => "ElTableRowHeightSmall",
            ElSize.Large => "ElTableRowHeightLarge",
            _ => "ElTableRowHeightDefault",
        };
    }

    private double ReadDoubleToken(string key, double fallback) =>
        TryFindResource(key) is double value ? value : fallback;

    private Thickness ReadThicknessToken(string key, Thickness fallback) =>
        TryFindResource(key) is Thickness value ? value : fallback;

    private static TextAlignment ToTextAlignment(HorizontalAlignment alignment) => alignment switch
    {
        HorizontalAlignment.Center => TextAlignment.Center,
        HorizontalAlignment.Right => TextAlignment.Right,
        _ => TextAlignment.Left,
    };
}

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
        var rowHeight = _table.RowHeight;
        var count = _table.RowCount;
        var extentWidth = _table.TotalTableWidth;
        var viewportWidth = double.IsInfinity(availableSize.Width) ? extentWidth : availableSize.Width;
        var viewportHeight = double.IsInfinity(availableSize.Height) ? count * rowHeight : availableSize.Height;
        _viewport = new Size(Math.Max(0d, viewportWidth), Math.Max(0d, viewportHeight));
        _extent = new Size(Math.Max(0d, extentWidth), Math.Max(0d, count * rowHeight));
        CoerceOffsets();

        var first = 0;
        var last = -1;
        if (count > 0 && rowHeight > 0d)
        {
            first = Math.Clamp((int)Math.Floor(_verticalOffset / rowHeight), 0, count - 1);
            var visibleCount = Math.Max(1, (int)Math.Ceiling(_viewport.Height / rowHeight) + 1);
            last = Math.Min(count - 1, first + visibleCount - 1);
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
        foreach (var row in _realized.Values)
        {
            row.Measure(new Size(rowWidth, rowHeight));
        }

        ScrollOwner?.InvalidateScrollInfo();
        return _viewport;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var rowHeight = _table.RowHeight;
        var rowWidth = Math.Max(_extent.Width, _viewport.Width);
        foreach (var pair in _realized)
        {
            var y = pair.Key * rowHeight - _verticalOffset;
            pair.Value.Arrange(new Rect(0d, y, rowWidth, rowHeight));
        }

        return finalSize;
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

