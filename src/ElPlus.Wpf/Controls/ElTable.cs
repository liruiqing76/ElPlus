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
public partial class ElTable : Control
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
