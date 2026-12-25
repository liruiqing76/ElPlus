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
[TemplatePart(Name = PartSummaryHost, Type = typeof(ContentPresenter))]
public class ElTable : Control
{
    /// <summary>合计行宿主部件名。</summary>
    public const string PartSummaryHost = "PART_SummaryHost";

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

    /// <summary>表头下边框部件名。</summary>
    public const string PartHeaderBorder = "PART_HeaderBorder";

    /// <summary>加载态文字部件名。</summary>
    public const string PartLoadingText = "PART_LoadingText";

    /// <summary>自定义空态内容部件名。</summary>
    public const string PartEmptyView = "PART_EmptyView";

    /// <summary>空态文字内容呈现器部件名。</summary>
    public const string PartEmptyContent = "PART_EmptyContent";

    /// <summary>表尾附加内容呈现器部件名。</summary>
    public const string PartAppendHost = "PART_AppendHost";

    private static readonly DependencyPropertyKey SortColumnPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(SortColumn), typeof(ElTableColumn), typeof(ElTable), new FrameworkPropertyMetadata(null));

    private static readonly DependencyPropertyKey SortOrderPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(SortOrder), typeof(ElTableSortOrder), typeof(ElTable), new FrameworkPropertyMetadata(ElTableSortOrder.None));

    private static readonly DependencyPropertyKey CurrentRowPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(CurrentRow), typeof(object), typeof(ElTable), new FrameworkPropertyMetadata(null));

    private readonly HashSet<object?> _selected = new();
    private readonly List<object?> _view = new();
    private readonly List<(ElTableColumn Column, Path Up, Path Down)> _sortIndicators = new();
    private ElTableLayoutResult _layout = new();
    private System.Windows.Controls.Border? _root;
    private System.Windows.Controls.Border? _emptyBorder;
    private System.Windows.Controls.Border? _loadingBorder;
    private ScrollViewer? _scrollViewer;
    private System.Windows.Controls.Border? _headerBorder;
    private ElTableRow? _headerRow;
    private StackPanel? _headerPanel;
    private readonly List<ElTableRow> _headerRows = new();
    private readonly Dictionary<ElTableRow, int> _headerLevels = new();
    private readonly HashSet<ElTableColumn> _observedColumns = new();
    private ContentPresenter? _emptyContentHost;
    private ContentPresenter? _appendHost;
    private FrameworkElement? _emptyView;
    private OverlayHandle? _filterHandle;
    private ElTableColumn? _dragColumn;
    private double _dragColumnStartX;
    private ElTableColumn? _dragColumnTarget;
    private int _rowDragSourceIndex = -1;
    private int _rowDragTargetIndex = -1;
    private Point _rowDragStart;
    private bool _rowDragActive;
    private ElTableRowsPanel? _rowsPanel;
    private ElCheckbox? _headerCheckBox;
    private double _horizontalOffset;
    private double _lastViewportWidth = double.NaN;
    private readonly HashSet<object?> _expandedRows = new();
    private readonly HashSet<object?> _expandedTreeKeys = new();
    private readonly Dictionary<object, (int Depth, bool HasChildren)> _treeMeta = new();
    private readonly Dictionary<(int Row, int Column), ElTableSpan> _spanCache = new();
    private ContentPresenter? _summaryHost;
    private ElTableRow? _summaryRow;
    private string _filterSignature = string.Empty;
    private ElTableColumn? _resizingColumn;
    private double _resizeStartX;
    private double _resizeStartWidth;
    private bool _suppressColumnNotifications;
    private bool _syncingSelection;
    private bool _suppressCheck;
    private bool _suppressingSort;
    private object? _currentRow;
    private bool _syncingCurrent;
    private bool _defaultSortApplied;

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
        MouseMove += OnTableMouseMove;
        MouseLeftButtonUp += OnTableMouseLeftButtonUp;
        PreviewMouseLeftButtonDown += OnTablePreviewMouseDown;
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

    /// <summary>自定义空数据内容（字符串或 UIElement）；非 null 时替代默认空态视图，默认 null。</summary>
    public static readonly DependencyProperty EmptyContentProperty = DependencyProperty.Register(
        nameof(EmptyContent), typeof(object), typeof(ElTable),
        new FrameworkPropertyMetadata(null, OnEmptyOrAppendChanged));

    /// <summary>表格底部追加内容（字符串或 UIElement，等价 Element Plus append 插槽），默认 null。</summary>
    public static readonly DependencyProperty AppendContentProperty = DependencyProperty.Register(
        nameof(AppendContent), typeof(object), typeof(ElTable),
        new FrameworkPropertyMetadata(null, OnEmptyOrAppendChanged));

    /// <summary>是否启用斑马纹，默认 false。</summary>
    public static readonly DependencyProperty StripeProperty = DependencyProperty.Register(
        nameof(Stripe), typeof(bool), typeof(ElTable), new FrameworkPropertyMetadata(false));

    /// <summary>当前选中行的集合（双向绑定默认开启），默认 null 视为空集合。</summary>
    public static readonly DependencyProperty SelectedItemsProperty = DependencyProperty.Register(
        nameof(SelectedItems), typeof(IList), typeof(ElTable),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedItemsChanged));

    /// <summary>是否显示纵向单元格边框（列边框）与格线，默认 false。</summary>
    public static readonly DependencyProperty BorderProperty = DependencyProperty.Register(
        nameof(Border), typeof(bool), typeof(ElTable),
        new FrameworkPropertyMetadata(false, OnVisualOptionChanged));

    /// <summary>行键属性路径（用于树形数据展开 / 行展开定位），默认 null。</summary>
    public static readonly DependencyProperty RowKeyProperty = DependencyProperty.Register(
        nameof(RowKey), typeof(string), typeof(ElTable),
        new FrameworkPropertyMetadata(null, OnVisualOptionChanged));

    /// <summary>树形数据字段映射；与 <see cref="RowKey"/> 任一非空即启用树形数据，默认 null。</summary>
    public static readonly DependencyProperty TreePropsProperty = DependencyProperty.Register(
        nameof(TreeProps), typeof(ElTableTreeProps), typeof(ElTable),
        new FrameworkPropertyMetadata(null, OnVisualOptionChanged));

    /// <summary>行是否可勾选判定委托（行数据、行索引），返回 false 时选择列禁用；默认 null（全部可选）。</summary>
    public static readonly DependencyProperty SelectableProperty = DependencyProperty.Register(
        nameof(Selectable), typeof(Func<object?, int, bool>), typeof(ElTable),
        new FrameworkPropertyMetadata(null, OnVisualOptionChanged));

    /// <summary>数据源变化时是否保留已选行（包含不在当前视图中的行），默认 false。</summary>
    public static readonly DependencyProperty ReserveSelectionProperty = DependencyProperty.Register(
        nameof(ReserveSelection), typeof(bool), typeof(ElTable), new FrameworkPropertyMetadata(false));

    /// <summary>单元格文本超出时是否悬停显示完整内容，默认 false（列级 <see cref="ElTableColumn.ShowOverflowTooltip"/> 可覆盖开启）。</summary>
    public static readonly DependencyProperty ShowOverflowTooltipProperty = DependencyProperty.Register(
        nameof(ShowOverflowTooltip), typeof(bool), typeof(ElTable),
        new FrameworkPropertyMetadata(false, OnVisualOptionChanged));

    /// <summary>行附加类名委托（行数据、行索引），返回语义类名（如 success / warning / danger / info / primary）；默认 null。</summary>
    public static readonly DependencyProperty RowClassNameProperty = DependencyProperty.Register(
        nameof(RowClassName), typeof(Func<object?, int, string>), typeof(ElTable),
        new FrameworkPropertyMetadata(null, OnVisualOptionChanged));

    /// <summary>单元格附加类名委托（行数据、列、行索引），返回语义类名；默认 null。</summary>
    public static readonly DependencyProperty CellClassNameProperty = DependencyProperty.Register(
        nameof(CellClassName), typeof(Func<object?, ElTableColumn, int, string>), typeof(ElTable),
        new FrameworkPropertyMetadata(null, OnVisualOptionChanged));

    /// <summary>行样式（覆盖默认行样式），默认 null。</summary>
    public static readonly DependencyProperty RowStyleProperty = DependencyProperty.Register(
        nameof(RowStyle), typeof(Style), typeof(ElTable),
        new FrameworkPropertyMetadata(null, OnVisualOptionChanged));

    /// <summary>表头单元格样式，默认 null。</summary>
    public static readonly DependencyProperty HeaderCellStyleProperty = DependencyProperty.Register(
        nameof(HeaderCellStyle), typeof(Style), typeof(ElTable),
        new FrameworkPropertyMetadata(null, OnVisualOptionChanged));

    /// <summary>是否显示合计行，默认 false。</summary>
    public static readonly DependencyProperty ShowSummaryProperty = DependencyProperty.Register(
        nameof(ShowSummary), typeof(bool), typeof(ElTable),
        new FrameworkPropertyMetadata(false, OnSummaryOptionChanged));

    /// <summary>合计行计算委托（入参为可见数据列与当前视图数据，返回每列合计文本），默认 null。</summary>
    public static readonly DependencyProperty SummaryMethodProperty = DependencyProperty.Register(
        nameof(SummaryMethod), typeof(Func<ElTableSummaryContext, IReadOnlyList<object?>>), typeof(ElTable),
        new FrameworkPropertyMetadata(null, OnSummaryOptionChanged));

    /// <summary>单元格合并策略委托；返回 0 表示不渲染该单元格，默认 null。</summary>
    public static readonly DependencyProperty SpanMethodProperty = DependencyProperty.Register(
        nameof(SpanMethod), typeof(Func<ElTableCellContext, ElTableSpan>), typeof(ElTable),
        new FrameworkPropertyMetadata(null, OnVisualOptionChanged));

    /// <summary>是否高亮当前行，默认 false。</summary>
    public static readonly DependencyProperty HighlightCurrentRowProperty = DependencyProperty.Register(
        nameof(HighlightCurrentRow), typeof(bool), typeof(ElTable),
        new FrameworkPropertyMetadata(false, OnVisualOptionChanged));

    /// <summary>当前行的行键（需配合 <see cref="RowKey"/>），双向绑定默认开启，默认 null。</summary>
    public static readonly DependencyProperty CurrentRowKeyProperty = DependencyProperty.Register(
        nameof(CurrentRowKey), typeof(object), typeof(ElTable),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnCurrentRowKeyChanged));

    /// <summary>默认排序配置（对应 Element Plus <c>default-sort</c>），默认 null。</summary>
    public static readonly DependencyProperty DefaultSortProperty = DependencyProperty.Register(
        nameof(DefaultSort), typeof(ElTableSortOption), typeof(ElTable),
        new FrameworkPropertyMetadata(null, OnDefaultSortChanged));

    /// <summary>是否默认展开全部行（展开行与树形表格均生效），默认 false。</summary>
    public static readonly DependencyProperty DefaultExpandAllProperty = DependencyProperty.Register(
        nameof(DefaultExpandAll), typeof(bool), typeof(ElTable),
        new FrameworkPropertyMetadata(false, OnExpandOptionChanged));

    /// <summary>默认展开行的键集合（需配合 <see cref="RowKey"/>），默认 null。</summary>
    public static readonly DependencyProperty ExpandRowKeysProperty = DependencyProperty.Register(
        nameof(ExpandRowKeys), typeof(IEnumerable), typeof(ElTable),
        new FrameworkPropertyMetadata(null, OnExpandOptionChanged));

    /// <summary>是否显示表头，默认 true。</summary>
    public static readonly DependencyProperty ShowHeaderProperty = DependencyProperty.Register(
        nameof(ShowHeader), typeof(bool), typeof(ElTable),
        new FrameworkPropertyMetadata(true, OnHeaderVisibilityChanged));

    /// <summary>树形数据是否启用懒加载（展开无子节点行时调用 <see cref="Load"/>），默认 false。</summary>
    public static readonly DependencyProperty LazyProperty = DependencyProperty.Register(
        nameof(Lazy), typeof(bool), typeof(ElTable), new FrameworkPropertyMetadata(false));

    /// <summary>树形懒加载委托：参数为当前行数据，完成后请把子节点写入行数据的子节点集合，默认 null。</summary>
    public static readonly DependencyProperty LoadProperty = DependencyProperty.Register(
        nameof(Load), typeof(Func<object, Task>), typeof(ElTable), new FrameworkPropertyMetadata(null));

    /// <summary>是否允许拖动表头调整列顺序，默认 false。</summary>
    public static readonly DependencyProperty ColumnDragEnabledProperty = DependencyProperty.Register(
        nameof(ColumnDragEnabled), typeof(bool), typeof(ElTable), new FrameworkPropertyMetadata(false));

    /// <summary>是否允许拖动数据行调整顺序（触发 <see cref="RowDrop"/>，可写 IList 数据源时自动重排），默认 false。</summary>
    public static readonly DependencyProperty RowDragEnabledProperty = DependencyProperty.Register(
        nameof(RowDragEnabled), typeof(bool), typeof(ElTable), new FrameworkPropertyMetadata(false));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElTable), OnSizeChanged);

    /// <summary>当前排序列（只读），默认 null。</summary>
    public static readonly DependencyProperty SortColumnProperty = SortColumnPropertyKey.DependencyProperty;

    /// <summary>当前排序方向（只读），默认 <see cref="ElTableSortOrder.None"/>。</summary>
    public static readonly DependencyProperty SortOrderProperty = SortOrderPropertyKey.DependencyProperty;

    /// <summary>当前行数据（只读），默认 null。</summary>
    public static readonly DependencyProperty CurrentRowProperty = CurrentRowPropertyKey.DependencyProperty;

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
        get => ElLocale.ReadDefaultText(this, EmptyTextProperty, "el.common.empty");
        set => SetValue(EmptyTextProperty, value);
    }

    /// <summary>自定义空数据内容，默认 null。</summary>
    public object? EmptyContent
    {
        get => GetValue(EmptyContentProperty);
        set => SetValue(EmptyContentProperty, value);
    }

    /// <summary>表格底部追加内容，默认 null。</summary>
    public object? AppendContent
    {
        get => GetValue(AppendContentProperty);
        set => SetValue(AppendContentProperty, value);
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

    /// <summary>是否显示纵向单元格边框，默认 false。</summary>
    public bool Border
    {
        get => (bool)GetValue(BorderProperty);
        set => SetValue(BorderProperty, value);
    }

    /// <summary>行键属性路径，默认 null。</summary>
    public string? RowKey
    {
        get => (string?)GetValue(RowKeyProperty);
        set => SetValue(RowKeyProperty, value);
    }

    /// <summary>树形数据字段映射，默认 null。</summary>
    public ElTableTreeProps? TreeProps
    {
        get => (ElTableTreeProps?)GetValue(TreePropsProperty);
        set => SetValue(TreePropsProperty, value);
    }

    /// <summary>行是否可勾选判定委托，默认 null。</summary>
    public Func<object?, int, bool>? Selectable
    {
        get => (Func<object?, int, bool>?)GetValue(SelectableProperty);
        set => SetValue(SelectableProperty, value);
    }

    /// <summary>数据源变化时是否保留已选行，默认 false。</summary>
    public bool ReserveSelection
    {
        get => (bool)GetValue(ReserveSelectionProperty);
        set => SetValue(ReserveSelectionProperty, value);
    }

    /// <summary>单元格文本超出时是否悬停显示完整内容，默认 false。</summary>
    public bool ShowOverflowTooltip
    {
        get => (bool)GetValue(ShowOverflowTooltipProperty);
        set => SetValue(ShowOverflowTooltipProperty, value);
    }

    /// <summary>行附加类名委托，默认 null。</summary>
    public Func<object?, int, string>? RowClassName
    {
        get => (Func<object?, int, string>?)GetValue(RowClassNameProperty);
        set => SetValue(RowClassNameProperty, value);
    }

    /// <summary>单元格附加类名委托，默认 null。</summary>
    public Func<object?, ElTableColumn, int, string>? CellClassName
    {
        get => (Func<object?, ElTableColumn, int, string>?)GetValue(CellClassNameProperty);
        set => SetValue(CellClassNameProperty, value);
    }

    /// <summary>行样式，默认 null。</summary>
    public Style? RowStyle
    {
        get => (Style?)GetValue(RowStyleProperty);
        set => SetValue(RowStyleProperty, value);
    }

    /// <summary>表头单元格样式，默认 null。</summary>
    public Style? HeaderCellStyle
    {
        get => (Style?)GetValue(HeaderCellStyleProperty);
        set => SetValue(HeaderCellStyleProperty, value);
    }

    /// <summary>是否显示合计行，默认 false。</summary>
    public bool ShowSummary
    {
        get => (bool)GetValue(ShowSummaryProperty);
        set => SetValue(ShowSummaryProperty, value);
    }

    /// <summary>合计行计算委托，默认 null。</summary>
    public Func<ElTableSummaryContext, IReadOnlyList<object?>>? SummaryMethod
    {
        get => (Func<ElTableSummaryContext, IReadOnlyList<object?>>?)GetValue(SummaryMethodProperty);
        set => SetValue(SummaryMethodProperty, value);
    }

    /// <summary>单元格合并策略委托，默认 null。</summary>
    public Func<ElTableCellContext, ElTableSpan>? SpanMethod
    {
        get => (Func<ElTableCellContext, ElTableSpan>?)GetValue(SpanMethodProperty);
        set => SetValue(SpanMethodProperty, value);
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

    /// <summary>是否高亮当前行，默认 false。</summary>
    public bool HighlightCurrentRow
    {
        get => (bool)GetValue(HighlightCurrentRowProperty);
        set => SetValue(HighlightCurrentRowProperty, value);
    }

    /// <summary>当前行的行键，默认 null。</summary>
    public object? CurrentRowKey
    {
        get => GetValue(CurrentRowKeyProperty);
        set => SetValue(CurrentRowKeyProperty, value);
    }

    /// <summary>当前行数据（只读），默认 null。</summary>
    public object? CurrentRow => GetValue(CurrentRowProperty);

    /// <summary>默认排序配置，默认 null。</summary>
    public ElTableSortOption? DefaultSort
    {
        get => (ElTableSortOption?)GetValue(DefaultSortProperty);
        set => SetValue(DefaultSortProperty, value);
    }

    /// <summary>是否默认展开全部行，默认 false。</summary>
    public bool DefaultExpandAll
    {
        get => (bool)GetValue(DefaultExpandAllProperty);
        set => SetValue(DefaultExpandAllProperty, value);
    }

    /// <summary>默认展开行的键集合，默认 null。</summary>
    public IEnumerable? ExpandRowKeys
    {
        get => (IEnumerable?)GetValue(ExpandRowKeysProperty);
        set => SetValue(ExpandRowKeysProperty, value);
    }

    /// <summary>是否显示表头，默认 true。</summary>
    public bool ShowHeader
    {
        get => (bool)GetValue(ShowHeaderProperty);
        set => SetValue(ShowHeaderProperty, value);
    }

    /// <summary>树形数据是否启用懒加载，默认 false。</summary>
    public bool Lazy
    {
        get => (bool)GetValue(LazyProperty);
        set => SetValue(LazyProperty, value);
    }

    /// <summary>树形懒加载委托，默认 null。</summary>
    public Func<object, Task>? Load
    {
        get => (Func<object, Task>?)GetValue(LoadProperty);
        set => SetValue(LoadProperty, value);
    }

    /// <summary>是否允许拖动表头调整列顺序，默认 false。</summary>
    public bool ColumnDragEnabled
    {
        get => (bool)GetValue(ColumnDragEnabledProperty);
        set => SetValue(ColumnDragEnabledProperty, value);
    }

    /// <summary>是否允许拖动数据行调整顺序，默认 false。</summary>
    public bool RowDragEnabled
    {
        get => (bool)GetValue(RowDragEnabledProperty);
        set => SetValue(RowDragEnabledProperty, value);
    }

    /// <summary>当前视图行数（排序 / 数据源变化后的可见行数量）。</summary>
    public int RowCount => _view.Count;

    /// <summary>排序状态变化时触发。</summary>
    public event EventHandler<ElTableSortEventArgs>? SortChanged;

    /// <summary>选中行变化时触发。</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>点击行时触发。</summary>
    public event EventHandler<ElTableRowEventArgs>? RowClick;

    /// <summary>列筛选条件发生变化并重新计算视图时触发。</summary>
    public event EventHandler? FilterChanged;

    /// <summary>当前行变化时触发；清空当前行时 <see cref="ElTableRowEventArgs.Row"/> 为 null。</summary>
    public event EventHandler<ElTableRowEventArgs>? CurrentChanged;

    /// <summary>单行选中状态变化时触发（点击行复选框或调用 <see cref="SetRowSelected"/>）。</summary>
    public event EventHandler<ElTableSelectionEventArgs>? Select;

    /// <summary>全选 / 取消全选时触发（对应 Element Plus <c>select-all</c> 事件；因与 <see cref="SelectAll"/> 方法重名改为本名称）。</summary>
    public event EventHandler<ElTableSelectionEventArgs>? SelectAllChanged;

    /// <summary>单元格单击时触发。</summary>
    public event EventHandler<ElTableCellEventArgs>? CellClick;

    /// <summary>单元格双击时触发。</summary>
    public event EventHandler<ElTableCellEventArgs>? CellDoubleClick;

    /// <summary>单元格右键时触发。</summary>
    public event EventHandler<ElTableCellEventArgs>? CellContextMenu;

    /// <summary>行双击时触发。</summary>
    public event EventHandler<ElTableRowEventArgs>? RowDoubleClick;

    /// <summary>行右键时触发。</summary>
    public event EventHandler<ElTableRowEventArgs>? RowContextMenu;

    /// <summary>表头单元格单击时触发。</summary>
    public event EventHandler<ElTableCellEventArgs>? HeaderClick;

    /// <summary>表头单元格右键时触发。</summary>
    public event EventHandler<ElTableCellEventArgs>? HeaderContextMenu;

    /// <summary>行展开 / 折叠状态变化时触发（展开行与树形行均触发）。</summary>
    public event EventHandler<ElTableRowEventArgs>? ExpandChanged;

    /// <summary>表格滚动位置变化时触发。</summary>
    public event EventHandler? ScrollChanged;

    /// <summary>数据行拖拽放置时触发（<see cref="RowDragEnabled"/> 为 true 时）。</summary>
    public event EventHandler<ElTableRowDropEventArgs>? RowDrop;

    internal double RowHeight => ReadDoubleToken(RowHeightTokenKey(), 40d);

    internal double ExpandedRowHeight => ReadDoubleToken("ElTableExpandedRowHeight", 120d);

    internal double TotalTableWidth => _layout.TotalWidth;

    /// <summary>获取指定视图行的实际高度（展开行会追加展开区域高度）。</summary>
    /// <param name="index">视图行索引。</param>
    internal double GetRowHeight(int index)
    {
        var item = GetViewItem(index);
        return item is not null && _expandedRows.Contains(item) ? RowHeight + ExpandedRowHeight : RowHeight;
    }

    /// <inheritdoc />
    protected override System.Windows.Automation.Peers.AutomationPeer OnCreateAutomationPeer() =>
        new ElTableAutomationPeer(this);

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_scrollViewer is not null)
        {
            _scrollViewer.ScrollChanged -= OnScrollChanged;
        }

        base.OnApplyTemplate();

        ElLocale.ApplyDefaultText(this, EmptyTextProperty, "el.common.empty");
        _root = GetTemplateChild(PartRoot) as System.Windows.Controls.Border;
        _headerBorder = GetTemplateChild(PartHeaderBorder) as System.Windows.Controls.Border;
        if (_headerBorder is not null)
        {
            _headerBorder.Visibility = ShowHeader ? Visibility.Visible : Visibility.Collapsed;
        }

        _emptyBorder = GetTemplateChild(PartEmpty) as System.Windows.Controls.Border;
        _loadingBorder = GetTemplateChild(PartLoading) as System.Windows.Controls.Border;
        if (GetTemplateChild(PartLoadingText) is System.Windows.Controls.TextBlock loadingText)
        {
            loadingText.Text = ElLocale.For(this).LoadingEllipsisText;
        }
        _scrollViewer = GetTemplateChild(PartScrollViewer) as ScrollViewer;

        _emptyView = GetTemplateChild(PartEmptyView) as FrameworkElement;
        _emptyContentHost = GetTemplateChild(PartEmptyContent) as ContentPresenter;
        _appendHost = GetTemplateChild(PartAppendHost) as ContentPresenter;
        UpdateEmptyState();
        UpdateAppendContent();

        var headerHost = GetTemplateChild(PartHeaderHost) as ContentPresenter;
        if (headerHost is not null)
        {
            _headerPanel = new StackPanel { Orientation = Orientation.Vertical };
            headerHost.Content = _headerPanel;
            EnsureHeaderRows();
        }

        _summaryHost = GetTemplateChild(PartSummaryHost) as ContentPresenter;
        if (_summaryHost is not null)
        {
            _summaryRow = CreateRow();
            _summaryRow.IsSummary = true;
            _summaryRow.OwnerTable = this;
            _summaryHost.Content = _summaryRow;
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

    /// <summary>读取指定单元格的显示文本（供 UI 自动化网格模式读取）。</summary>
    /// <param name="rowIndex">视图行索引。</param>
    /// <param name="columnIndex">可见数据列索引；小于 0 时返回整行文本。</param>
    internal string? GetCellText(int rowIndex, int columnIndex)
    {
        var item = GetViewItem(rowIndex);
        if (item is null)
        {
            return null;
        }

        if (columnIndex < 0)
        {
            return item.ToString();
        }

        var columns = Columns.Where(c => c.IsVisible).ToList();
        if (columnIndex >= columns.Count)
        {
            return null;
        }

        return ElTableLayout.GetCellValue(item, columns[columnIndex].BindingPath)?.ToString() ?? string.Empty;
    }

    /// <summary>当前选中且在视图中的行索引（供 UI 自动化选择模式读取）。</summary>
    internal IReadOnlyList<int> GetSelectedViewRowIndices()
    {
        var indices = new List<int>();
        for (var i = 0; i < _view.Count; i++)
        {
            if (_view[i] is not null && _selected.Contains(_view[i]))
            {
                indices.Add(i);
            }
        }

        return indices;
    }

    internal void OnRowTemplateApplied(ElTableRow row)
    {
        if (row.IsHeader)
        {
            if (_headerLevels.TryGetValue(row, out var level))
            {
                BuildHeaderCells(row, level, _headerRows.Count);
            }

            return;
        }

        if (row.IsSummary)
        {
            UpdateSummary();
            return;
        }

        PrepareRow(row, row.RowIndex);
    }

    internal void PrepareRow(ElTableRow row, int index)
    {
        row.OwnerTable = this;
        row.RowIndex = index;
        row.IsHeader = false;
        row.IsSummary = false;
        var item = GetViewItem(index);
        row.IsSelected = item is not null && _selected.Contains(item);
        row.IsCurrent = item is not null && ReferenceEquals(item, _currentRow);
        row.IsEven = Stripe && (index & 1) == 1;
        row.RowClassName = RowClassName?.Invoke(item, index);
        ApplyRowStyle(row);
        ApplyRowClassBackground(row, row.RowClassName);
        row.Height = GetRowHeight(index);
        row.FontSize = CurrentFontSize();
        if (item is not null && IsTreeEnabled && _treeMeta.TryGetValue(item, out var meta))
        {
            row.Depth = meta.Depth;
            row.HasChildren = meta.HasChildren;
            row.IsTreeExpanded = _expandedTreeKeys.Contains(GetRowKey(item));
        }
        else
        {
            row.Depth = 0;
            row.HasChildren = false;
            row.IsTreeExpanded = false;
        }

        row.IsExpanded = item is not null && _expandedRows.Contains(item);
        if (row.MainCanvas is null)
        {
            return;
        }

        BuildBodyCells(row, item, index);
        if (row.IsExpanded && item is not null)
        {
            AppendExpandedContent(row, item);
        }

        row.OffsetX = _horizontalOffset;
        ApplyRowLayers(row);
    }

    private void ApplyRowStyle(ElTableRow row)
    {
        var style = ResolveRowStyle();
        if (style is not null && !ReferenceEquals(row.Style, style))
        {
            row.Style = style;
        }
    }

    private object? _mergedRowStyleSource;
    private Style? _mergedRowStyleBase;
    private Style? _mergedRowStyle;

    private Style? ResolveRowStyle()
    {
        var defaultStyle = TryFindResource(typeof(ElTableRow)) as Style;
        var custom = RowStyle;
        if (custom is null)
        {
            return defaultStyle;
        }

        if (defaultStyle is null || ReferenceEquals(custom, defaultStyle) || IsStyleBasedOn(custom, defaultStyle))
        {
            return custom;
        }

        if (ReferenceEquals(_mergedRowStyleSource, custom)
            && ReferenceEquals(_mergedRowStyleBase, defaultStyle)
            && _mergedRowStyle is not null)
        {
            return _mergedRowStyle;
        }

        // 以默认样式为基类合并自定义 RowStyle 的 Setter / Trigger，避免覆盖默认状态触发器
        var merged = new Style(typeof(ElTableRow), defaultStyle);
        CopyStyleInto(custom, merged);
        merged.Seal();
        _mergedRowStyleSource = custom;
        _mergedRowStyleBase = defaultStyle;
        _mergedRowStyle = merged;
        return merged;
    }

    private static bool IsStyleBasedOn(Style style, Style baseStyle)
    {
        for (var current = style.BasedOn; current is not null; current = current.BasedOn)
        {
            if (ReferenceEquals(current, baseStyle))
            {
                return true;
            }
        }

        return false;
    }

    private static void CopyStyleInto(Style source, Style target)
    {
        var chain = new List<Style>();
        for (var current = source; current is not null; current = current.BasedOn)
        {
            chain.Add(current);
        }

        for (var i = chain.Count - 1; i >= 0; i--)
        {
            var style = chain[i];
            foreach (var setterBase in style.Setters)
            {
                if (setterBase is Setter setter && setter.Property is not null)
                {
                    target.Setters.Add(new Setter(setter.Property, setter.Value));
                }
            }

            foreach (var triggerBase in style.Triggers)
            {
                var clone = CloneTrigger(triggerBase);
                if (clone is not null)
                {
                    target.Triggers.Add(clone);
                }
            }
        }
    }

    private static TriggerBase? CloneTrigger(TriggerBase triggerBase)
    {
        switch (triggerBase)
        {
            case Trigger trigger:
            {
                var clone = new Trigger { Property = trigger.Property, Value = trigger.Value, SourceName = trigger.SourceName };
                CopySetters(trigger.Setters, clone.Setters);
                return clone;
            }
            case MultiTrigger multi:
            {
                var clone = new MultiTrigger();
                foreach (var condition in multi.Conditions)
                {
                    if (condition.Property is not null)
                    {
                        clone.Conditions.Add(new Condition(condition.Property, condition.Value) { SourceName = condition.SourceName });
                    }
                    else if (condition.Binding is not null)
                    {
                        clone.Conditions.Add(new Condition(condition.Binding, condition.Value) { SourceName = condition.SourceName });
                    }
                }

                CopySetters(multi.Setters, clone.Setters);
                return clone;
            }
            case DataTrigger dataTrigger:
            {
                var clone = new DataTrigger { Binding = dataTrigger.Binding, Value = dataTrigger.Value };
                CopySetters(dataTrigger.Setters, clone.Setters);
                return clone;
            }
            case MultiDataTrigger multiData:
            {
                var clone = new MultiDataTrigger();
                foreach (var condition in multiData.Conditions)
                {
                    if (condition.Binding is not null)
                    {
                        clone.Conditions.Add(new Condition(condition.Binding, condition.Value) { SourceName = condition.SourceName });
                    }
                }

                CopySetters(multiData.Setters, clone.Setters);
                return clone;
            }
            default:
                return null;
        }
    }

    private static void CopySetters(SetterBaseCollection source, SetterBaseCollection target)
    {
        foreach (var setterBase in source)
        {
            if (setterBase is Setter setter && setter.Property is not null)
            {
                target.Add(new Setter(setter.Property, setter.Value));
            }
        }
    }

    internal void ApplyRowLayers(ElTableRow row)
    {
        var showShadow = _horizontalOffset > 0d && (_layout.FixedLeftWidth > 0d || _layout.FixedRightWidth > 0d);
        row.ApplyLayers(_layout.TotalWidth, _layout.FixedLeftWidth, _layout.FixedRightWidth, showShadow);
    }

    internal void OnHorizontalOffsetChanged(double offset)
    {
        _horizontalOffset = offset;
        foreach (var headerRow in _headerRows)
        {
            headerRow.OffsetX = offset;
            ApplyRowLayers(headerRow);
        }

        if (_summaryRow is not null)
        {
            _summaryRow.OffsetX = offset;
            ApplyRowLayers(_summaryRow);
        }

        _rowsPanel?.ApplyHorizontalOffset(offset);
    }

    internal void RaiseRowClick(int rowIndex)
    {
        if (rowIndex >= 0 && rowIndex < _view.Count)
        {
            SetCurrentRowCore(_view[rowIndex], updateKey: true);
            RowClick?.Invoke(this, new ElTableRowEventArgs(_view[rowIndex], rowIndex));
        }
    }

    internal void RaiseCellClick(int rowIndex, ElTableColumn? column)
    {
        if (rowIndex >= 0 && rowIndex < _view.Count)
        {
            CellClick?.Invoke(this, new ElTableCellEventArgs(_view[rowIndex], rowIndex, column, GetColumnIndex(column)));
        }
    }

    internal void RaiseCellDoubleClick(int rowIndex, ElTableColumn? column)
    {
        if (rowIndex >= 0 && rowIndex < _view.Count)
        {
            CellDoubleClick?.Invoke(this, new ElTableCellEventArgs(_view[rowIndex], rowIndex, column, GetColumnIndex(column)));
        }
    }

    internal void RaiseCellContextMenu(int rowIndex, ElTableColumn? column)
    {
        if (rowIndex >= 0 && rowIndex < _view.Count)
        {
            CellContextMenu?.Invoke(this, new ElTableCellEventArgs(_view[rowIndex], rowIndex, column, GetColumnIndex(column)));
        }
    }

    internal void RaiseRowDoubleClick(int rowIndex)
    {
        if (rowIndex >= 0 && rowIndex < _view.Count)
        {
            RowDoubleClick?.Invoke(this, new ElTableRowEventArgs(_view[rowIndex], rowIndex));
        }
    }

    internal void RaiseRowContextMenu(int rowIndex)
    {
        if (rowIndex >= 0 && rowIndex < _view.Count)
        {
            RowContextMenu?.Invoke(this, new ElTableRowEventArgs(_view[rowIndex], rowIndex));
        }
    }

    internal void RaiseHeaderClick(ElTableColumn? column) =>
        HeaderClick?.Invoke(this, new ElTableCellEventArgs(null, -1, column, GetColumnIndex(column)));

    internal void RaiseHeaderContextMenu(ElTableColumn? column) =>
        HeaderContextMenu?.Invoke(this, new ElTableCellEventArgs(null, -1, column, GetColumnIndex(column)));

    private int GetColumnIndex(ElTableColumn? column) => column is null ? -1 : Columns.IndexOf(column);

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

    private void BuildBodyCells(ElTableRow row, object? item, int rowIndex)
    {
        var main = row.MainCanvas!;
        var left = row.FixedLeftCanvas!;
        var right = row.FixedRightCanvas!;
        main.Children.Clear();
        left.Children.Clear();
        right.Children.Clear();

        var height = RowHeight;
        var padding = CellPadding();
        var borderThickness = Border ? ReadThicknessToken("ElTableCellBorderThickness", new Thickness(0, 0, 1, 0)) : new Thickness(0);
        var layouts = _layout.Columns;
        var skipped = new HashSet<int>();
        var firstDataCell = true;
        for (var li = 0; li < layouts.Count; li++)
        {
            if (skipped.Contains(li))
            {
                continue;
            }

            var layout = layouts[li];
            if (IsCoveredByRowSpan(rowIndex, li, item))
            {
                continue;
            }

            var span = GetSpan(rowIndex, li, item, layout.Column);
            if (span.RowSpan <= 0 || span.ColumnSpan <= 0)
            {
                continue;
            }

            var cellWidth = layout.Width;
            if (span.ColumnSpan > 1)
            {
                cellWidth = 0d;
                var end = Math.Min(layouts.Count, li + span.ColumnSpan);
                for (var k = li; k < end; k++)
                {
                    cellWidth += layouts[k].Width;
                    if (k > li)
                    {
                        skipped.Add(k);
                    }
                }
            }

            var cell = new System.Windows.Controls.Border
            {
                Width = cellWidth,
                Height = height * Math.Max(1, span.RowSpan),
                Padding = layout.IsSelection ? new Thickness(0) : padding,
                BorderThickness = borderThickness,
                Background = null,
            };
            cell.SetResourceReference(System.Windows.Controls.Border.BorderBrushProperty, "ElBrushBorderLighter");

            var column = layout.Column;
            cell.Tag = column;
            var isSelectionCell = layout.IsSelection || column?.Type == ElTableColumnType.Selection;
            if (isSelectionCell)
            {
                var selectable = IsRowSelectable(item, rowIndex);
                var check = new ElCheckbox
                {
                    IsChecked = item is not null && _selected.Contains(item),
                    IsEnabled = selectable,
                    Size = ElSize.Small,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Focusable = false,
                };
                check.Checked += (_, _) =>
                {
                    if (!_suppressCheck && item is not null && IsRowSelectable(item, rowIndex))
                    {
                        SetRowSelected(item, true);
                    }
                };
                check.Unchecked += (_, _) =>
                {
                    if (!_suppressCheck && item is not null && IsRowSelectable(item, rowIndex))
                    {
                        SetRowSelected(item, false);
                    }
                };
                cell.Child = check;
                cell.Padding = new Thickness(0);
            }
            else if (column is { Type: ElTableColumnType.Expand })
            {
                var expandIcon = new Path
                {
                    Name = "RowExpandIcon",
                    Data = row.IsExpanded ? ElIcons.ArrowDown : ElIcons.ArrowRight,
                    Width = ReadDoubleToken("ElTableSortIconSize", 10d),
                    Height = ReadDoubleToken("ElTableSortIconSize", 10d),
                    Stretch = Stretch.Uniform,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Cursor = Cursors.Hand,
                };
                expandIcon.SetResourceReference(Shape.FillProperty, "ElBrushTextPlaceholder");
                cell.Child = expandIcon;
                cell.Padding = new Thickness(0);
            }
            else if (column is { Type: ElTableColumnType.Index })
            {
                var indexText = new TextBlock
                {
                    Text = (rowIndex + column.Index).ToString(CultureInfo.CurrentCulture),
                    VerticalAlignment = VerticalAlignment.Center,
                    TextAlignment = ToTextAlignment(column.Alignment),
                };
                indexText.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextRegular");
                cell.Child = indexText;
            }
            else if (column is not null)
            {
                FrameworkElement content = BuildCellContent(column, item);
                if (IsTreeEnabled && firstDataCell)
                {
                    firstDataCell = false;
                    content = WrapTreeCell(content, row);
                }

                cell.Child = content;
                if (CellClassName is not null)
                {
                    var className = CellClassName(item, column, rowIndex);
                    var brush = ResolveClassBrush(className);
                    if (brush is not null)
                    {
                        cell.Background = brush;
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
                    Canvas.SetLeft(cell, _layout.FixedRightWidth - layout.FixedOffset - layout.Width);
                    right.Children.Add(cell);
                    break;
                default:
                    Canvas.SetLeft(cell, layout.Left);
                    main.Children.Add(cell);
                    break;
            }
        }
    }

    private FrameworkElement BuildCellContent(ElTableColumn column, object? item)
    {
        if (column.CellTemplate is not null)
        {
            return new ContentPresenter
            {
                Content = item,
                ContentTemplate = column.CellTemplate,
                HorizontalAlignment = column.Alignment,
                VerticalAlignment = VerticalAlignment.Center,
            };
        }

        var value = ElTableLayout.GetCellValue(item, column.BindingPath);
        var textValue = value is null ? string.Empty : Convert.ToString(value, CultureInfo.CurrentCulture) ?? string.Empty;
        var text = new TextBlock
        {
            Text = textValue,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            TextAlignment = ToTextAlignment(column.Alignment),
        };
        text.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextRegular");
        if ((ShowOverflowTooltip || column.ShowOverflowTooltip) && textValue.Length > 0)
        {
            AttachOverflowTip(text, textValue);
        }

        return text;
    }

    private FrameworkElement WrapTreeCell(FrameworkElement content, ElTableRow row)
    {
        var indent = TryFindResource("ElTreeIndent") is double value ? value : 16d;
        var iconSize = ReadDoubleToken("ElTableSortIconSize", 10d);
        var grid = new Grid
        {
            Margin = new Thickness(row.Depth * indent, 0d, 0d, 0d),
            VerticalAlignment = VerticalAlignment.Center,
        };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1d, GridUnitType.Star) });

        if (row.HasChildren)
        {
            var toggle = new Path
            {
                Name = "TreeExpandIcon",
                Data = row.IsTreeExpanded ? ElIcons.ArrowDown : ElIcons.ArrowRight,
                Width = iconSize,
                Height = iconSize,
                Stretch = Stretch.Uniform,
                Margin = ReadThicknessToken("ElTableSortIconGap", new Thickness(4, 0, 0, 0)),
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.Hand,
            };
            toggle.SetResourceReference(Shape.FillProperty, "ElBrushTextPlaceholder");
            Grid.SetColumn(toggle, 0);
            grid.Children.Add(toggle);
        }
        else
        {
            var placeholder = new System.Windows.Controls.Border { Width = iconSize, Height = iconSize };
            Grid.SetColumn(placeholder, 0);
            grid.Children.Add(placeholder);
        }

        Grid.SetColumn(content, 1);
        if (content is FrameworkElement element)
        {
            element.VerticalAlignment = VerticalAlignment.Center;
        }

        grid.Children.Add(content);
        return grid;
    }

    private void AttachOverflowTip(TextBlock text, string content)
    {
        OverlayHandle? handle = null;
        text.MouseEnter += (_, _) =>
        {
            if (handle is not null || !IsTextTrimmed(text, content))
            {
                return;
            }

            var tipText = new TextBlock { Text = content };
            tipText.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextRegular");
            tipText.FontSize = ReadDoubleToken("ElTooltipFontSize", 12d);
            var surface = new System.Windows.Controls.Border
            {
                Child = tipText,
                Padding = ReadThicknessToken("ElTooltipPadding", new Thickness(8, 6, 8, 6)),
                BorderThickness = ReadThicknessToken("ElTableRowBorderThickness", new Thickness(1)),
                CornerRadius = ReadCornerRadiusTokenSafe("ElTooltipRadius", new CornerRadius(4)),
            };
            surface.SetResourceReference(System.Windows.Controls.Border.BackgroundProperty, "ElBrushBgBase");
            surface.SetResourceReference(System.Windows.Controls.Border.BorderBrushProperty, "ElBrushBorderLight");
            handle = OverlayManager.Show(text, surface, new OverlayOptions
            {
                Placement = OverlayPlacement.Top,
                Offset = ReadDoubleToken("ElTooltipOffset", 10d),
                Padding = 0,
                Modal = false,
                DismissOnClickOutside = false,
                DismissOnEscape = true,
            });
        };
        text.MouseLeave += (_, _) =>
        {
            handle?.Close();
            handle = null;
        };
    }

    private static bool IsTextTrimmed(TextBlock text, string content)
    {
        if (text.ActualWidth <= 0d || string.IsNullOrEmpty(content))
        {
            return false;
        }

        try
        {
            var typeface = new Typeface(text.FontFamily, text.FontStyle, text.FontWeight, text.FontStretch);
            var formatted = new FormattedText(
                content,
                CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                typeface,
                text.FontSize,
                text.Foreground,
                VisualTreeHelper.GetDpi(text).PixelsPerDip);
            return formatted.Width > text.ActualWidth + 0.5d;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private void AppendExpandedContent(ElTableRow row, object item)
    {
        if (row.MainCanvas is null)
        {
            return;
        }

        var expandColumn = Columns.FirstOrDefault(c => c.Type == ElTableColumnType.Expand);
        var template = expandColumn?.ExpandTemplate ?? expandColumn?.CellTemplate;
        var width = Math.Max(_layout.TotalWidth, _lastViewportWidth > 0d ? _lastViewportWidth : ActualWidth);
        var presenter = new ContentPresenter
        {
            Content = item,
            ContentTemplate = template,
            Width = width,
            Height = ExpandedRowHeight,
        };
        Canvas.SetTop(presenter, RowHeight);
        Canvas.SetLeft(presenter, 0d);
        row.MainCanvas.Children.Add(presenter);
    }

    private ElTableSpan GetSpan(int rowIndex, int columnIndex, object? item, ElTableColumn? column)
    {
        if (SpanMethod is null)
        {
            return ElTableSpan.Default;
        }

        var key = (rowIndex, columnIndex);
        if (_spanCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var span = SpanMethod(new ElTableCellContext(item, rowIndex, columnIndex, column));
        if (span.RowSpan < 0)
        {
            span = new ElTableSpan(1, span.ColumnSpan);
        }

        if (span.ColumnSpan < 0)
        {
            span = new ElTableSpan(span.RowSpan, 1);
        }

        _spanCache[key] = span;
        return span;
    }

    private bool IsCoveredByRowSpan(int rowIndex, int columnIndex, object? item)
    {
        if (SpanMethod is null || rowIndex <= 0)
        {
            return false;
        }

        var layouts = _layout.Columns;
        if (columnIndex < 0 || columnIndex >= layouts.Count)
        {
            return false;
        }

        var column = layouts[columnIndex].Column;
        for (var k = rowIndex - 1; k >= 0 && k >= rowIndex - 100; k--)
        {
            var span = GetSpan(k, columnIndex, GetViewItem(k), column);
            if (span.RowSpan > rowIndex - k && span.ColumnSpan != 0)
            {
                return true;
            }
        }

        return false;
    }

    private bool IsRowSelectable(object? item, int rowIndex) =>
        item is not null && (Selectable is null || Selectable(item, rowIndex));

    private static string ToPascal(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return char.ToUpperInvariant(value[0]) + value.Substring(1);
    }

    private Brush? ResolveClassBrush(string? className)
    {
        if (string.IsNullOrWhiteSpace(className))
        {
            return null;
        }

        foreach (var part in className.Split(new[] { ' ', '\t', ',' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var name = string.Equals(part, "error", StringComparison.OrdinalIgnoreCase) ? "danger" : part;
            if (TryFindResource("ElBrush" + ToPascal(name) + "Light9") is Brush brush)
            {
                return brush;
            }

            if (TryFindResource("ElBrush" + ToPascal(name)) is Brush solid)
            {
                return solid;
            }
        }

        return null;
    }

    private void ApplyRowClassBackground(ElTableRow row, string? className)
    {
        var brush = ResolveClassBrush(className);
        if (brush is not null)
        {
            row.Background = brush;
        }
        else
        {
            row.ClearValue(BackgroundProperty);
        }
    }

    private void EnsureHeaderRows()
    {
        if (_headerPanel is null)
        {
            return;
        }

        var levels = GetHeaderLevels();
        while (_headerRows.Count < levels)
        {
            var created = CreateRow();
            created.IsHeader = true;
            created.OwnerTable = this;
            var index = _headerRows.Count;
            _headerRows.Add(created);
            _headerLevels[created] = index;
            _headerPanel.Children.Add(created);
        }

        while (_headerRows.Count > levels)
        {
            var last = _headerRows[^1];
            _headerRows.RemoveAt(_headerRows.Count - 1);
            _headerLevels.Remove(last);
            _headerPanel.Children.Remove(last);
        }

        for (var i = 0; i < _headerRows.Count; i++)
        {
            _headerRows[i].OwnerTable = this;
            _headerRows[i].IsHeader = true;
            _headerLevels[_headerRows[i]] = i;
        }

        _headerRow = _headerRows[0];
    }

    private int GetHeaderLevels()
    {
        var levels = 1;
        Visit(Columns, 0);
        return levels;

        void Visit(IEnumerable<ElTableColumn> columns, int depth)
        {
            foreach (var column in columns)
            {
                if (!column.IsVisible)
                {
                    continue;
                }

                if (column.Children.Count > 0)
                {
                    Visit(column.Children, depth + 1);
                }
                else
                {
                    levels = Math.Max(levels, depth + 1);
                }
            }
        }
    }

    private Dictionary<ElTableColumn, List<ElTableColumn>> BuildLeafChains()
    {
        var map = new Dictionary<ElTableColumn, List<ElTableColumn>>();
        Visit(Columns, new List<ElTableColumn>());
        return map;

        void Visit(IEnumerable<ElTableColumn> columns, List<ElTableColumn> chain)
        {
            foreach (var column in columns)
            {
                if (!column.IsVisible)
                {
                    continue;
                }

                if (column.Children.Count > 0)
                {
                    var next = new List<ElTableColumn>(chain) { column };
                    Visit(column.Children, next);
                }
                else
                {
                    map[column] = chain;
                }
            }
        }
    }

    private void RebuildHeaderCells()
    {
        EnsureHeaderRows();
        _sortIndicators.Clear();
        _headerCheckBox = null;
        for (var i = 0; i < _headerRows.Count; i++)
        {
            BuildHeaderCells(_headerRows[i], i, _headerRows.Count);
        }

        UpdateSortIndicators();
        UpdateHeaderSelectionState();
    }

    private void BuildHeaderCells(ElTableRow row, int level, int totalLevels)
    {
        if (row.MainCanvas is null)
        {
            return;
        }

        row.OwnerTable = this;
        row.IsHeader = true;
        row.Height = ReadDoubleToken("ElTableHeaderHeight", 40d);
        row.FontSize = CurrentFontSize();
        var main = row.MainCanvas;
        var left = row.FixedLeftCanvas!;
        var right = row.FixedRightCanvas!;
        main.Children.Clear();
        left.Children.Clear();
        right.Children.Clear();

        var height = row.Height;
        var padding = CellPadding();
        var borderThickness = Border ? ReadThicknessToken("ElTableCellBorderThickness", new Thickness(0, 0, 1, 0)) : new Thickness(0);
        var sortIconSize = ReadDoubleToken("ElTableSortIconSize", 10d);
        var sortIconGap = ReadThicknessToken("ElTableSortIconGap", new Thickness(4, 0, 0, 0));
        var bottomLevel = Math.Max(0, totalLevels - 1);
        if (level < bottomLevel)
        {
            BuildGroupHeaderCells(row, level, height, padding, borderThickness);
            row.OffsetX = _horizontalOffset;
            ApplyRowLayers(row);
            return;
        }

        foreach (var layout in _layout.Columns)
        {
            var cell = new System.Windows.Controls.Border
            {
                Width = layout.Width,
                Height = height,
                Padding = layout.IsSelection ? new Thickness(0) : padding,
                BorderThickness = borderThickness,
                Background = null,
            };
            cell.SetResourceReference(System.Windows.Controls.Border.BorderBrushProperty, "ElBrushBorderLighter");
            if (HeaderCellStyle is not null)
            {
                cell.Style = HeaderCellStyle;
            }

            var column = layout.Column;
            cell.Tag = column;
            var isSelectionCell = layout.IsSelection || column?.Type == ElTableColumnType.Selection;
            if (isSelectionCell)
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
                cell.Padding = new Thickness(0);
            }
            else if (column is { Type: ElTableColumnType.Expand })
            {
                if (!string.IsNullOrEmpty(column.Header))
                {
                    cell.Child = new TextBlock
                    {
                        Text = column.Header,
                        VerticalAlignment = VerticalAlignment.Center,
                        HorizontalAlignment = column.EffectiveHeaderAlignment,
                        TextAlignment = ToTextAlignment(column.EffectiveHeaderAlignment),
                    };
                }
            }
            else if (column is not null)
            {
                var headerAlignment = column.EffectiveHeaderAlignment;
                if (column.HeaderTemplate is not null)
                {
                    cell.Child = new ContentPresenter
                    {
                        Content = column,
                        ContentTemplate = column.HeaderTemplate,
                        HorizontalAlignment = headerAlignment,
                        VerticalAlignment = VerticalAlignment.Center,
                    };
                }
                else
                {
                    var panel = new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        HorizontalAlignment = headerAlignment,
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

                    if (column.Filters is not null)
                    {
                        var filterIcon = new Path
                        {
                            Data = ElIcons.Filter,
                            Stretch = Stretch.Uniform,
                            Width = sortIconSize,
                            Height = sortIconSize,
                            Margin = sortIconGap,
                            Cursor = Cursors.Hand,
                            VerticalAlignment = VerticalAlignment.Center,
                        };
                        filterIcon.SetResourceReference(
                            Shape.FillProperty,
                            column.FilteredValue is { Count: > 0 } ? "ElBrushPrimary" : "ElBrushTextPlaceholder");
                        filterIcon.MouseLeftButtonDown += (_, e) =>
                        {
                            OpenFilterPopup(column, filterIcon);
                            e.Handled = true;
                        };
                        panel.Children.Add(filterIcon);
                    }

                    cell.Child = panel;
                }

                if (column.Sortable || column.Resizable)
                {
                    cell.Cursor = column.Sortable ? Cursors.Hand : Cursors.SizeWE;
                    var capturedColumn = column;
                    var capturedLayout = layout;
                    var capturedCell = cell;
                    cell.MouseLeftButtonDown += (_, e) => OnHeaderMouseDown(capturedColumn, capturedLayout, capturedCell, e);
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
                    Canvas.SetLeft(cell, _layout.FixedRightWidth - layout.FixedOffset - layout.Width);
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
    }

    private void BuildGroupHeaderCells(ElTableRow row, int level, double height, Thickness padding, Thickness borderThickness)
    {
        var chains = BuildLeafChains();
        var rendered = new HashSet<ElTableColumn>();
        for (var i = 0; i < _layout.Columns.Count; i++)
        {
            var layout = _layout.Columns[i];
            if (layout.Column is null || !chains.TryGetValue(layout.Column, out var chain) || level >= chain.Count)
            {
                continue;
            }

            var group = chain[level];
            if (!rendered.Add(group))
            {
                continue;
            }

            var width = layout.Width;
            for (var j = i + 1; j < _layout.Columns.Count; j++)
            {
                var next = _layout.Columns[j];
                if (next.Column is null
                    || !chains.TryGetValue(next.Column, out var nextChain)
                    || level >= nextChain.Count
                    || !ReferenceEquals(nextChain[level], group))
                {
                    break;
                }

                width += next.Width;
            }

            var cell = new System.Windows.Controls.Border
            {
                Width = width,
                Height = height,
                Padding = padding,
                BorderThickness = borderThickness,
                Background = null,
                Tag = group,
            };
            cell.SetResourceReference(System.Windows.Controls.Border.BorderBrushProperty, "ElBrushBorderLighter");
            if (HeaderCellStyle is not null)
            {
                cell.Style = HeaderCellStyle;
            }

            if (group.HeaderTemplate is not null)
            {
                cell.Child = new ContentPresenter
                {
                    Content = group,
                    ContentTemplate = group.HeaderTemplate,
                    HorizontalAlignment = group.EffectiveHeaderAlignment,
                    VerticalAlignment = VerticalAlignment.Center,
                };
            }
            else
            {
                var text = new TextBlock
                {
                    Text = group.EffectiveHeader,
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = group.EffectiveHeaderAlignment,
                    TextAlignment = ToTextAlignment(group.EffectiveHeaderAlignment),
                };
                text.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextSecondary");
                text.SetResourceReference(TextBlock.FontWeightProperty, "ElTableHeaderFontWeight");
                cell.Child = text;
            }

            Canvas.SetTop(cell, 0d);
            switch (layout.Fixed)
            {
                case ElTableColumnFixed.Left:
                    Canvas.SetLeft(cell, layout.Left);
                    row.FixedLeftCanvas!.Children.Add(cell);
                    break;
                case ElTableColumnFixed.Right:
                    Canvas.SetLeft(cell, layout.Left + _layout.FixedRightWidth - _layout.TotalWidth);
                    row.FixedRightCanvas!.Children.Add(cell);
                    break;
                default:
                    Canvas.SetLeft(cell, layout.Left);
                    row.MainCanvas!.Children.Add(cell);
                    break;
            }
        }
    }

    private void OpenFilterPopup(ElTableColumn column, FrameworkElement anchor)
    {
        _filterHandle?.Close();
        var values = new List<object?>();
        if (column.Filters is not null)
        {
            foreach (var value in column.Filters)
            {
                values.Add(value);
            }
        }

        var current = new List<object?>();
        if (column.FilteredValue is not null)
        {
            foreach (var value in column.FilteredValue)
            {
                current.Add(value);
            }
        }

        var checks = new List<ElCheckbox>();
        var list = new StackPanel { Orientation = Orientation.Vertical };
        foreach (var value in values)
        {
            var selected = column.FilteredValue is null || current.Any(candidate => Equals(candidate, value));
            var check = new ElCheckbox
            {
                Content = value?.ToString() ?? string.Empty,
                IsChecked = selected,
                Tag = value,
                Size = ElSize.Small,
            };
            checks.Add(check);
            list.Children.Add(check);
        }

        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = ReadThicknessToken("ElTableFilterActionsGap", new Thickness(0, 8, 0, 0)),
        };
        var locale = ElLocale.For(this);
        var reset = new ElButton { Content = locale.TableFilterReset, Size = ElSize.Small };
        var confirm = new ElButton { Content = locale.TableFilterConfirm, Size = ElSize.Small };
        reset.Click += (_, _) =>
        {
            column.FilteredValue = null;
            _filterHandle?.Close();
            _filterHandle = null;
        };
        confirm.Click += (_, _) =>
        {
            var selected = new List<object?>();
            foreach (var check in checks)
            {
                if (check.IsChecked == true)
                {
                    selected.Add(check.Tag);
                }
            }

            column.FilteredValue = selected.Count == values.Count ? null : selected;
            _filterHandle?.Close();
            _filterHandle = null;
        };
        actions.Children.Add(reset);
        actions.Children.Add(confirm);
        list.Children.Add(actions);

        var panel = new Border
        {
            Child = list,
            Padding = ReadThicknessToken("ElTableFilterPadding", new Thickness(12)),
            MinWidth = ReadDoubleToken("ElTableFilterMinWidth", 160d),
        };
        panel.SetResourceReference(System.Windows.Controls.Border.BackgroundProperty, "ElBrushBgOverlay");
        var surface = ElDropDown.CreateSurface(this);
        surface.Child = panel;
        surface.Tag = "ElTableFilterPopup";
        _filterHandle = OverlayManager.Show(anchor, surface, new OverlayOptions
        {
            Placement = OverlayPlacement.BottomStart,
            Offset = ReadDoubleToken("ElTableFilterOffset", 4d),
        });
    }

    private void OnHeaderMouseDown(ElTableColumn column, ElTableColumnLayout layout, System.Windows.Controls.Border cell, MouseButtonEventArgs e)
    {
        if (column.Resizable && cell.IsMouseOver && e.GetPosition(cell).X >= layout.Width - 6d)
        {
            _resizingColumn = column;
            _resizeStartX = e.GetPosition(this).X;
            _resizeStartWidth = layout.Width;
            CaptureMouse();
            e.Handled = true;
            return;
        }

        if (ColumnDragEnabled && column.Children.Count == 0)
        {
            _dragColumn = column;
            _dragColumnStartX = e.GetPosition(this).X;
            _dragColumnTarget = null;
            CaptureMouse();
        }

        if (column.Sortable)
        {
            OnHeaderClick(column, e);
        }
    }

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

        var total = 0;
        var selectedCount = 0;
        for (var i = 0; i < _view.Count; i++)
        {
            if (!IsRowSelectable(_view[i], i))
            {
                continue;
            }

            total++;
            if (_view[i] is not null && _selected.Contains(_view[i]))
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

    private void UpdateSummary()
    {
        if (_summaryHost is null || _summaryRow is null)
        {
            return;
        }

        var show = ShowSummary;
        _summaryHost.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        if (!show)
        {
            return;
        }

        var dataColumns = new List<ElTableColumn>();
        foreach (var layout in _layout.Columns)
        {
            if (layout.Column is { Type: ElTableColumnType.Default } column)
            {
                dataColumns.Add(column);
            }
        }

        var data = new List<object?>(_view);
        var values = SummaryMethod is not null
            ? SummaryMethod(new ElTableSummaryContext(dataColumns, data)) ?? Array.Empty<object?>()
            : BuildDefaultSummary(dataColumns, data);
        BuildSummaryCells(_summaryRow, values);
    }

    private static IReadOnlyList<object?> BuildDefaultSummary(IReadOnlyList<ElTableColumn> columns, IReadOnlyList<object?> data)
    {
        var values = new object?[columns.Count];
        for (var columnIndex = 0; columnIndex < columns.Count; columnIndex++)
        {
            var bindingPath = columns[columnIndex].BindingPath;
            var sum = 0m;
            var hasNumeric = false;
            foreach (var item in data)
            {
                if (item is null)
                {
                    continue;
                }

                var cell = ElTableLayout.GetCellValue(item, bindingPath);
                if (!TryConvertToDecimal(cell, out var number))
                {
                    continue;
                }

                sum += number;
                hasNumeric = true;
            }

            values[columnIndex] = hasNumeric
                ? Convert.ToString(decimal.Truncate(sum) == sum ? decimal.Truncate(sum) : sum, CultureInfo.CurrentCulture)
                : string.Empty;
        }

        return values;
    }

    private static bool TryConvertToDecimal(object? value, out decimal result)
    {
        result = 0m;
        if (value is null)
        {
            return false;
        }

        switch (value)
        {
            case byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal:
                try
                {
                    result = Convert.ToDecimal(value, CultureInfo.InvariantCulture);
                    return true;
                }
                catch (OverflowException)
                {
                    return false;
                }
                catch (InvalidCastException)
                {
                    return false;
                }
            default:
                return false;
        }
    }

    private void BuildSummaryCells(ElTableRow row, IReadOnlyList<object?> values)
    {
        if (row.MainCanvas is null)
        {
            return;
        }

        row.OwnerTable = this;
        row.IsSummary = true;
        row.Height = RowHeight;
        row.FontSize = CurrentFontSize();
        ApplyRowStyle(row);
        var main = row.MainCanvas;
        var left = row.FixedLeftCanvas!;
        var right = row.FixedRightCanvas!;
        main.Children.Clear();
        left.Children.Clear();
        right.Children.Clear();

        var borderThickness = Border ? ReadThicknessToken("ElTableCellBorderThickness", new Thickness(0, 0, 1, 0)) : new Thickness(0);
        var padding = CellPadding();
        var valueIndex = 0;
        foreach (var layout in _layout.Columns)
        {
            var cell = new System.Windows.Controls.Border
            {
                Width = layout.Width,
                Height = RowHeight,
                Padding = layout.IsSelection ? new Thickness(0) : padding,
                BorderThickness = borderThickness,
                Background = null,
            };
            cell.SetResourceReference(System.Windows.Controls.Border.BorderBrushProperty, "ElBrushBorderLighter");
            if (layout.Column is { Type: ElTableColumnType.Default } column)
            {
                var value = valueIndex < values.Count ? values[valueIndex] : null;
                valueIndex++;
                var text = new TextBlock
                {
                    Text = value is null ? string.Empty : Convert.ToString(value, CultureInfo.CurrentCulture) ?? string.Empty,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    TextAlignment = ToTextAlignment(column.Alignment),
                };
                text.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextRegular");
                text.SetResourceReference(TextBlock.FontWeightProperty, "ElTableHeaderFontWeight");
                cell.Child = text;
            }

            Canvas.SetTop(cell, 0d);
            switch (layout.Fixed)
            {
                case ElTableColumnFixed.Left:
                    Canvas.SetLeft(cell, layout.FixedOffset);
                    left.Children.Add(cell);
                    break;
                case ElTableColumnFixed.Right:
                    Canvas.SetLeft(cell, _layout.FixedRightWidth - layout.FixedOffset - layout.Width);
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
    }

    private void UpdateEmptyState()
    {
        if (_emptyBorder is not null)
        {
            _emptyBorder.Visibility = !IsLoading && _view.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        var hasCustomEmpty = EmptyContent is not null;
        if (_emptyView is not null)
        {
            _emptyView.Visibility = hasCustomEmpty ? Visibility.Collapsed : Visibility.Visible;
        }

        if (_emptyContentHost is not null)
        {
            _emptyContentHost.Content = EmptyContent;
            _emptyContentHost.Visibility = hasCustomEmpty ? Visibility.Visible : Visibility.Collapsed;
        }

        if (_loadingBorder is not null)
        {
            _loadingBorder.Visibility = IsLoading ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private void UpdateAppendContent()
    {
        if (_appendHost is null)
        {
            return;
        }

        _appendHost.Content = AppendContent;
        _appendHost.Visibility = AppendContent is null ? Visibility.Collapsed : Visibility.Visible;
    }

    private static void OnEmptyOrAppendChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var table = (ElTable)d;
        table.UpdateEmptyState();
        table.UpdateAppendContent();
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
