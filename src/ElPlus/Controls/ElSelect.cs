using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using ElPlus.Icons;

namespace ElPlus;

/// <summary>
/// Element Plus 风格选择器。用法：
/// <c>&lt;el:ElSelect SelectedValue="{Binding City}"&gt;&lt;el:ElSelectOption Label="北京" Value="bj" /&gt;&lt;/el:ElSelect&gt;</c>，
/// 或使用 <c>ItemsSource</c> + <c>DisplayMemberPath</c> / <c>ValueMemberPath</c>。
/// <para>
/// 对应 Element Plus 的 <c>v-model</c>（单选 <see cref="SelectedValue"/> / 多选 <see cref="SelectedValues"/>）、
/// <c>multiple</c>、<c>filterable</c>、<c>remote</c> + <c>remote-method</c>、分组（选项 <c>Group</c>）、
/// <c>clearable</c>、<c>disabled</c>、自定义选项模板 <see cref="OptionTemplate"/>。
/// 下拉面板统一经 <see cref="OverlayManager"/> 显示：宽度匹配目标、自动上下翻转、点击外部 / Esc 关闭、
/// 键盘 Up / Down / Enter / Esc 操作，关闭后焦点回到选择器。
/// </para>
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(Border))]
[TemplatePart(Name = PartFilter, Type = typeof(TextBox))]
[TemplatePart(Name = PartClear, Type = typeof(Button))]
public class ElSelect : Control, IElFormControl
{
    /// <summary>模板根元素部件名。</summary>
    public const string PartRoot = "PART_Root";

    /// <summary>可搜索模式的筛选文本框部件名。</summary>
    public const string PartFilter = "PART_Filter";

    /// <summary>清除按钮部件名。</summary>
    public const string PartClear = "PART_Clear";

    private static readonly DependencyPropertyKey DisplayTextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(DisplayText),
        typeof(string),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(string.Empty));

    private static readonly DependencyPropertyKey SelectedLabelsPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(SelectedLabels),
        typeof(IReadOnlyList<string>),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(Array.Empty<string>()));

    private static readonly DependencyPropertyKey HasSelectionPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasSelection),
        typeof(bool),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(false));

    private static readonly DependencyPropertyKey HasFilterTextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasFilterText),
        typeof(bool),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(false));

    private static readonly DependencyPropertyKey VisibleLabelsPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(VisibleLabels),
        typeof(IReadOnlyList<string>),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(Array.Empty<string>()));

    private static readonly DependencyPropertyKey CollapsedTagsTextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(CollapsedTagsText),
        typeof(string),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(string.Empty));

    private static readonly DependencyPropertyKey HasCollapsedTagsPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasCollapsedTags),
        typeof(bool),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(false));

    private static readonly DependencyPropertyKey CollapsedTagsVisibilityPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(CollapsedTagsVisibility),
        typeof(Visibility),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(Visibility.Collapsed));

    private readonly List<ElSelectOption> _entries = new();
    private readonly List<ElSelectOption> _allOptions = new();
    private Border? _root;
    private TextBox? _filterBox;
    private Button? _clearButton;
    private OverlayHandle? _handle;
    private ListBox? _listBox;
    private Border? _dropdown;
    private IList<object?>? _remoteItems;
    private int _remoteVersion;
    private bool _suppressDropDownChange;
    private bool _syncingFilterText;
    private bool _initialCaptured;
    private object? _initialValue;
    private IList? _initialValues;
    private INotifyCollectionChanged? _itemsSourceObservable;

    static ElSelect()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElSelect), new FrameworkPropertyMetadata(typeof(ElSelect)));
    }

    /// <summary>初始化选择器并监听加载 / 卸载事件。</summary>
    public ElSelect()
    {
        Options.CollectionChanged += OnOptionsChanged;
        AddHandler(ElTag.CloseEvent, new RoutedEventHandler(OnTagClose));
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>直接写在 XAML 中的选项集合；与 <see cref="ItemsSource"/> 同时设置时优先使用 <see cref="ItemsSource"/>。</summary>
    public ObservableCollection<ElSelectOption> Options { get; } = new();

    /// <summary>选项数据源（普通对象或 <see cref="ElSelectOption"/>），默认 null。</summary>
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
        nameof(ItemsSource),
        typeof(IEnumerable),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(null, OnItemsSourceChanged));

    /// <summary>从数据源对象读取显示文本的属性路径，默认 null（使用对象的 <c>ToString()</c>）。</summary>
    public static readonly DependencyProperty DisplayMemberPathProperty = DependencyProperty.Register(
        nameof(DisplayMemberPath),
        typeof(string),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(null, OnItemsSourceChanged));

    /// <summary>从数据源对象读取值的属性路径，默认 null（使用对象本身作为值）。</summary>
    public static readonly DependencyProperty ValueMemberPathProperty = DependencyProperty.Register(
        nameof(ValueMemberPath),
        typeof(string),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(null, OnItemsSourceChanged));

    /// <summary>单选时的选中值（双向绑定默认开启），默认 null。</summary>
    public static readonly DependencyProperty SelectedValueProperty = DependencyProperty.Register(
        nameof(SelectedValue),
        typeof(object),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedValueChanged));

    /// <summary>多选时的选中值集合（双向绑定默认开启），默认 null 视为空集合。</summary>
    public static readonly DependencyProperty SelectedValuesProperty = DependencyProperty.Register(
        nameof(SelectedValues),
        typeof(IList),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedValuesChanged));

    /// <summary>是否多选，默认 false。</summary>
    public static readonly DependencyProperty MultipleProperty = DependencyProperty.Register(
        nameof(Multiple),
        typeof(bool),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(false, OnVisualOptionChanged));

    /// <summary>是否可搜索筛选，默认 false。</summary>
    public static readonly DependencyProperty FilterableProperty = DependencyProperty.Register(
        nameof(Filterable),
        typeof(bool),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(false, OnVisualOptionChanged));

    /// <summary>是否远程搜索（配合 <see cref="RemoteMethod"/> 与 <see cref="Filterable"/>），默认 false。</summary>
    public static readonly DependencyProperty RemoteProperty = DependencyProperty.Register(
        nameof(Remote),
        typeof(bool),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(false));

    /// <summary>是否可清空（有选中值时显示清除按钮），默认 false。</summary>
    public static readonly DependencyProperty ClearableProperty = DependencyProperty.Register(
        nameof(Clearable),
        typeof(bool),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(false));

    /// <summary>选择器左侧前缀图标几何（通常来自 <see cref="ElIcons"/>）；null 表示不显示，默认 null。</summary>
    public static readonly DependencyProperty PrefixIconProperty = DependencyProperty.Register(
        nameof(PrefixIcon),
        typeof(Geometry),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(null));

    /// <summary>选择器右侧后缀图标几何（通常来自 <see cref="ElIcons"/>）；默认 <see cref="ElIcons.ArrowDown"/>。</summary>
    public static readonly DependencyProperty SuffixIconProperty = DependencyProperty.Register(
        nameof(SuffixIcon),
        typeof(Geometry),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(ElIcons.ArrowDown));

    /// <summary>清除按钮图标几何（通常来自 <see cref="ElIcons"/>）；默认 <see cref="ElIcons.CircleClose"/>。</summary>
    public static readonly DependencyProperty ClearIconProperty = DependencyProperty.Register(
        nameof(ClearIcon),
        typeof(Geometry),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(ElIcons.CircleClose));

    /// <summary>占位提示文本，默认 null。</summary>
    public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.Register(
        nameof(Placeholder),
        typeof(string),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(null));

    /// <summary>自定义选项模板，DataContext 为 <see cref="ElSelectOption"/>；默认 null 使用内置模板。</summary>
    public static readonly DependencyProperty OptionTemplateProperty = DependencyProperty.Register(
        nameof(OptionTemplate),
        typeof(DataTemplate),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(null));

    /// <summary>无匹配选项时显示的文本，默认“无数据”。</summary>
    public static readonly DependencyProperty EmptyTextProperty = DependencyProperty.Register(
        nameof(EmptyText),
        typeof(string),
        typeof(ElSelect),
        new FrameworkPropertyMetadata("无数据"));

    /// <summary>下拉面板是否打开（双向绑定默认开启），默认 false。</summary>
    public static readonly DependencyProperty IsDropDownOpenProperty = DependencyProperty.Register(
        nameof(IsDropDownOpen),
        typeof(bool),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnDropDownOpenChanged));

    /// <summary>筛选文本（<see cref="Filterable"/> 为 true 时生效），默认空字符串。</summary>
    public static readonly DependencyProperty FilterTextProperty = DependencyProperty.Register(
        nameof(FilterText),
        typeof(string),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(string.Empty, OnFilterTextChanged));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElSelect));

    /// <summary>多选时最多可选择的项数，0 表示不限制，默认 0。</summary>
    public static readonly DependencyProperty MultipleLimitProperty = DependencyProperty.Register(
        nameof(MultipleLimit),
        typeof(int),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(0), IsValidCount);

    /// <summary>多选时是否折叠多余标签（最多显示 <see cref="MaxCollapseTags"/> 个并显示 +N），默认 false。</summary>
    public static readonly DependencyProperty CollapseTagsProperty = DependencyProperty.Register(
        nameof(CollapseTags),
        typeof(bool),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(false, OnSelectionVisualOptionChanged));

    /// <summary>折叠标签时最多显示的标签数量（仅在 <see cref="CollapseTags"/> 为 true 时生效），默认 1，必须大于等于 1。</summary>
    public static readonly DependencyProperty MaxCollapseTagsProperty = DependencyProperty.Register(
        nameof(MaxCollapseTags),
        typeof(int),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(1, OnSelectionVisualOptionChanged), IsValidMaxCollapseTags);

    /// <summary>是否允许由筛选文本创建新选项，默认 false。</summary>
    public static readonly DependencyProperty AllowCreateProperty = DependencyProperty.Register(
        nameof(AllowCreate),
        typeof(bool),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(false, OnEntriesOptionChanged));

    /// <summary>下拉打开时是否默认高亮第一个可选项，默认 false。</summary>
    public static readonly DependencyProperty DefaultFirstOptionProperty = DependencyProperty.Register(
        nameof(DefaultFirstOption),
        typeof(bool),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(false));

    /// <summary>多选选择后是否保留筛选关键字，默认 true。</summary>
    public static readonly DependencyProperty ReserveKeywordProperty = DependencyProperty.Register(
        nameof(ReserveKeyword),
        typeof(bool),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(true));

    /// <summary>自定义筛选回调（参数为查询文本与选项，返回是否保留），默认 null 使用标签包含匹配。</summary>
    public static readonly DependencyProperty FilterMethodProperty = DependencyProperty.Register(
        nameof(FilterMethod),
        typeof(Func<string, ElSelectOption, bool>),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(null, OnEntriesOptionChanged));

    /// <summary>对象值比较使用的属性路径，默认 null（按对象引用 / <c>Equals</c> 比较）。</summary>
    public static readonly DependencyProperty ValueKeyProperty = DependencyProperty.Register(
        nameof(ValueKey),
        typeof(string),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(null, OnSelectionVisualOptionChanged));

    /// <summary>下拉面板是否处于加载态，默认 false。</summary>
    public static readonly DependencyProperty LoadingProperty = DependencyProperty.Register(
        nameof(Loading),
        typeof(bool),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(false, OnEntriesOptionChanged));

    /// <summary>加载态显示的文本，默认“加载中”。</summary>
    public static readonly DependencyProperty LoadingTextProperty = DependencyProperty.Register(
        nameof(LoadingText),
        typeof(string),
        typeof(ElSelect),
        new FrameworkPropertyMetadata("加载中", OnEntriesOptionChanged));

    /// <summary>筛选无匹配时显示的文本，默认“无数据”。</summary>
    public static readonly DependencyProperty NoMatchTextProperty = DependencyProperty.Register(
        nameof(NoMatchText),
        typeof(string),
        typeof(ElSelect),
        new FrameworkPropertyMetadata("无数据", OnEntriesOptionChanged));

    /// <summary>下拉面板宽度是否严格等于选择器宽度，默认 false（至少等于选择器宽度）。</summary>
    public static readonly DependencyProperty FitInputWidthProperty = DependencyProperty.Register(
        nameof(FitInputWidth),
        typeof(bool),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(false));

    /// <summary>多选标签类型，默认 <see cref="ElTagType.Primary"/>。</summary>
    public static readonly DependencyProperty TagTypeProperty = DependencyProperty.Register(
        nameof(TagType),
        typeof(ElTagType),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(ElTagType.Primary));

    /// <summary>保留 Element Plus <c>teleported</c> API；WPF 浮层统一由 <see cref="OverlayManager"/> 挂在窗口 AdornerLayer，默认 true。</summary>
    public static readonly DependencyProperty TeleportedProperty = DependencyProperty.Register(
        nameof(Teleported),
        typeof(bool),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(true));

    /// <summary>是否保留下拉面板状态（关闭时不清空筛选与重同步），默认 false。</summary>
    public static readonly DependencyProperty PersistentProperty = DependencyProperty.Register(
        nameof(Persistent),
        typeof(bool),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(false));

    /// <summary>获得焦点时是否自动展开下拉面板（可搜索模式），默认 false。</summary>
    public static readonly DependencyProperty AutomaticDropdownProperty = DependencyProperty.Register(
        nameof(AutomaticDropdown),
        typeof(bool),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(false));

    /// <summary>单选时显示的文本（只读），未选中时为空字符串。</summary>
    public static readonly DependencyProperty DisplayTextProperty = DisplayTextPropertyKey.DependencyProperty;

    /// <summary>多选时各选中项的显示文本（只读）。</summary>
    public static readonly DependencyProperty SelectedLabelsProperty = SelectedLabelsPropertyKey.DependencyProperty;

    /// <summary>当前是否存在选中值（只读）。</summary>
    public static readonly DependencyProperty HasSelectionProperty = HasSelectionPropertyKey.DependencyProperty;

    /// <summary>当前筛选文本是否非空（只读）。</summary>
    public static readonly DependencyProperty HasFilterTextProperty = HasFilterTextPropertyKey.DependencyProperty;

    /// <summary>多选时实际展示的标签文本（折叠模式下只含首个标签，只读）。</summary>
    public static readonly DependencyProperty VisibleLabelsProperty = VisibleLabelsPropertyKey.DependencyProperty;

    /// <summary>折叠标签时额外数量的文本（如“+2”），只读。</summary>
    public static readonly DependencyProperty CollapsedTagsTextProperty = CollapsedTagsTextPropertyKey.DependencyProperty;

    /// <summary>是否存在被折叠的多选标签（只读）。</summary>
    public static readonly DependencyProperty HasCollapsedTagsProperty = HasCollapsedTagsPropertyKey.DependencyProperty;

    /// <summary>折叠标签提示的可见性（只读）。</summary>
    public static readonly DependencyProperty CollapsedTagsVisibilityProperty = CollapsedTagsVisibilityPropertyKey.DependencyProperty;

    /// <summary>远程搜索回调：输入筛选文本后调用，返回新的选项集合；<see cref="Remote"/> 为 true 时生效。</summary>
    public Func<string, Task<IEnumerable?>>? RemoteMethod { get; set; }

    /// <summary>选项数据源，默认 null。</summary>
    public IEnumerable? ItemsSource
    {
        get => (IEnumerable?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    /// <summary>显示文本属性路径，默认 null。</summary>
    public string? DisplayMemberPath
    {
        get => (string?)GetValue(DisplayMemberPathProperty);
        set => SetValue(DisplayMemberPathProperty, value);
    }

    /// <summary>值属性路径，默认 null。</summary>
    public string? ValueMemberPath
    {
        get => (string?)GetValue(ValueMemberPathProperty);
        set => SetValue(ValueMemberPathProperty, value);
    }

    /// <summary>单选选中值，默认 null。</summary>
    public object? SelectedValue
    {
        get => GetValue(SelectedValueProperty);
        set => SetValue(SelectedValueProperty, value);
    }

    /// <summary>多选选中值集合，默认 null。</summary>
    public IList? SelectedValues
    {
        get => (IList?)GetValue(SelectedValuesProperty);
        set => SetValue(SelectedValuesProperty, value);
    }

    /// <summary>是否多选，默认 false。</summary>
    public bool Multiple
    {
        get => (bool)GetValue(MultipleProperty);
        set => SetValue(MultipleProperty, value);
    }

    /// <summary>是否可搜索筛选，默认 false。</summary>
    public bool Filterable
    {
        get => (bool)GetValue(FilterableProperty);
        set => SetValue(FilterableProperty, value);
    }

    /// <summary>是否远程搜索，默认 false。</summary>
    public bool Remote
    {
        get => (bool)GetValue(RemoteProperty);
        set => SetValue(RemoteProperty, value);
    }

    /// <summary>是否可清空，默认 false。</summary>
    public bool Clearable
    {
        get => (bool)GetValue(ClearableProperty);
        set => SetValue(ClearableProperty, value);
    }

    /// <summary>选择器左侧前缀图标几何，默认 null（不显示）。</summary>
    public Geometry? PrefixIcon
    {
        get => (Geometry?)GetValue(PrefixIconProperty);
        set => SetValue(PrefixIconProperty, value);
    }

    /// <summary>选择器右侧后缀图标几何，默认 <see cref="ElIcons.ArrowDown"/>。</summary>
    public Geometry? SuffixIcon
    {
        get => (Geometry?)GetValue(SuffixIconProperty);
        set => SetValue(SuffixIconProperty, value);
    }

    /// <summary>清除按钮图标几何，默认 <see cref="ElIcons.CircleClose"/>。</summary>
    public Geometry? ClearIcon
    {
        get => (Geometry?)GetValue(ClearIconProperty);
        set => SetValue(ClearIconProperty, value);
    }

    /// <summary>占位提示文本，默认 null。</summary>
    public string? Placeholder
    {
        get => (string?)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    /// <summary>自定义选项模板，默认 null。</summary>
    public DataTemplate? OptionTemplate
    {
        get => (DataTemplate?)GetValue(OptionTemplateProperty);
        set => SetValue(OptionTemplateProperty, value);
    }

    /// <summary>无选项时显示的文本，默认“无数据”。</summary>
    public string EmptyText
    {
        get => ElLocale.ReadDefaultText(this, EmptyTextProperty, "el.common.noData");
        set => SetValue(EmptyTextProperty, value);
    }

    /// <summary>下拉面板是否打开，默认 false。</summary>
    public bool IsDropDownOpen
    {
        get => (bool)GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

    /// <summary>筛选文本，默认空字符串。</summary>
    public string FilterText
    {
        get => (string?)GetValue(FilterTextProperty) ?? string.Empty;
        set => SetValue(FilterTextProperty, value);
    }

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域。</summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <summary>单选显示文本（只读）。</summary>
    public string DisplayText => (string?)GetValue(DisplayTextProperty) ?? string.Empty;

    /// <summary>多选各选中项显示文本（只读）。</summary>
    public IReadOnlyList<string> SelectedLabels => (IReadOnlyList<string>?)GetValue(SelectedLabelsProperty) ?? Array.Empty<string>();

    /// <summary>是否存在选中值（只读）。</summary>
    public bool HasSelection => (bool)GetValue(HasSelectionProperty);

    /// <summary>筛选文本是否非空（只读）。</summary>
    public bool HasFilterText => (bool)GetValue(HasFilterTextProperty);

    /// <summary>多选时最多可选择的项数，0 表示不限制，默认 0。</summary>
    public int MultipleLimit
    {
        get => (int)GetValue(MultipleLimitProperty);
        set => SetValue(MultipleLimitProperty, value);
    }

    /// <summary>多选时是否折叠多余标签，默认 false。</summary>
    public bool CollapseTags
    {
        get => (bool)GetValue(CollapseTagsProperty);
        set => SetValue(CollapseTagsProperty, value);
    }

    /// <summary>折叠标签时最多显示的标签数量，默认 1（必须大于等于 1）。</summary>
    public int MaxCollapseTags
    {
        get => (int)GetValue(MaxCollapseTagsProperty);
        set => SetValue(MaxCollapseTagsProperty, value);
    }

    /// <summary>是否允许由筛选文本创建新选项，默认 false。</summary>
    public bool AllowCreate
    {
        get => (bool)GetValue(AllowCreateProperty);
        set => SetValue(AllowCreateProperty, value);
    }

    /// <summary>下拉打开时是否默认高亮第一个可选项，默认 false。</summary>
    public bool DefaultFirstOption
    {
        get => (bool)GetValue(DefaultFirstOptionProperty);
        set => SetValue(DefaultFirstOptionProperty, value);
    }

    /// <summary>多选选择后是否保留筛选关键字，默认 true。</summary>
    public bool ReserveKeyword
    {
        get => (bool)GetValue(ReserveKeywordProperty);
        set => SetValue(ReserveKeywordProperty, value);
    }

    /// <summary>自定义筛选回调，默认 null。</summary>
    public Func<string, ElSelectOption, bool>? FilterMethod
    {
        get => (Func<string, ElSelectOption, bool>?)GetValue(FilterMethodProperty);
        set => SetValue(FilterMethodProperty, value);
    }

    /// <summary>对象值比较使用的属性路径，默认 null。</summary>
    public string? ValueKey
    {
        get => (string?)GetValue(ValueKeyProperty);
        set => SetValue(ValueKeyProperty, value);
    }

    /// <summary>下拉面板是否处于加载态，默认 false。</summary>
    public bool Loading
    {
        get => (bool)GetValue(LoadingProperty);
        set => SetValue(LoadingProperty, value);
    }

    /// <summary>加载态显示的文本，默认“加载中”。</summary>
    public string LoadingText
    {
        get => ElLocale.ReadDefaultText(this, LoadingTextProperty, "el.common.loading");
        set => SetValue(LoadingTextProperty, value);
    }

    /// <summary>筛选无匹配时显示的文本，默认“无数据”。</summary>
    public string NoMatchText
    {
        get => ElLocale.ReadDefaultText(this, NoMatchTextProperty, "el.common.noData");
        set => SetValue(NoMatchTextProperty, value);
    }

    /// <summary>下拉面板宽度是否严格等于选择器宽度，默认 false。</summary>
    public bool FitInputWidth
    {
        get => (bool)GetValue(FitInputWidthProperty);
        set => SetValue(FitInputWidthProperty, value);
    }

    /// <summary>多选标签类型，默认 <see cref="ElTagType.Primary"/>。</summary>
    public ElTagType TagType
    {
        get => (ElTagType)GetValue(TagTypeProperty);
        set => SetValue(TagTypeProperty, value);
    }

    /// <summary>保留 Element Plus <c>teleported</c> API，默认 true。</summary>
    public bool Teleported
    {
        get => (bool)GetValue(TeleportedProperty);
        set => SetValue(TeleportedProperty, value);
    }

    /// <summary>是否保留下拉面板状态，默认 false。</summary>
    public bool Persistent
    {
        get => (bool)GetValue(PersistentProperty);
        set => SetValue(PersistentProperty, value);
    }

    /// <summary>获得焦点时是否自动展开下拉面板（可搜索模式），默认 false。</summary>
    public bool AutomaticDropdown
    {
        get => (bool)GetValue(AutomaticDropdownProperty);
        set => SetValue(AutomaticDropdownProperty, value);
    }

    /// <summary>多选时实际展示的标签文本（只读）。</summary>
    public IReadOnlyList<string> VisibleLabels => (IReadOnlyList<string>?)GetValue(VisibleLabelsProperty) ?? Array.Empty<string>();

    /// <summary>折叠标签时额外数量的文本（只读）。</summary>
    public string CollapsedTagsText => (string?)GetValue(CollapsedTagsTextProperty) ?? string.Empty;

    /// <summary>是否存在被折叠的多选标签（只读）。</summary>
    public bool HasCollapsedTags => (bool)GetValue(HasCollapsedTagsProperty);

    /// <summary>折叠标签提示的可见性（只读）。</summary>
    public Visibility CollapsedTagsVisibility => (Visibility)GetValue(CollapsedTagsVisibilityProperty);

    /// <summary>选中值发生变化时触发。</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>点击清除按钮（或调用 <see cref="ClearSelection"/>）清空选中值时触发。</summary>
    public event EventHandler? Clear;

    /// <summary>多选模式下点击标签关闭按钮移除某个选中项时触发，事件参数携带被移除的值与标签文本。</summary>
    public event EventHandler<RemoveTagEventArgs>? RemoveTag;

    /// <summary>下拉面板打开 / 关闭状态变化时触发，事件参数 <see cref="VisibleChangeEventArgs.Visible"/> 表示当前是否打开。</summary>
    public event EventHandler<VisibleChangeEventArgs>? VisibleChange;

    /// <inheritdoc />
    protected override System.Windows.Automation.Peers.AutomationPeer OnCreateAutomationPeer() =>
        new ElSelectAutomationPeer(this);

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_root is not null)
        {
            _root.MouseLeftButtonDown -= OnRootMouseLeftButtonDown;
        }

        if (_filterBox is not null)
        {
            _filterBox.TextChanged -= OnFilterBoxTextChanged;
        }

        if (_clearButton is not null)
        {
            _clearButton.Click -= OnClearClick;
        }

        base.OnApplyTemplate();

        ElLocale.ApplyDefaultText(this, EmptyTextProperty, "el.common.noData");
        ElLocale.ApplyDefaultText(this, LoadingTextProperty, "el.common.loading");
        ElLocale.ApplyDefaultText(this, NoMatchTextProperty, "el.common.noData");

        _root = GetTemplateChild(PartRoot) as Border;
        _filterBox = GetTemplateChild(PartFilter) as TextBox;
        _clearButton = GetTemplateChild(PartClear) as Button;

        if (_root is not null)
        {
            _root.MouseLeftButtonDown += OnRootMouseLeftButtonDown;
        }

        if (_filterBox is not null)
        {
            _filterBox.TextChanged += OnFilterBoxTextChanged;
            SyncFilterBox();
        }

        if (_clearButton is not null)
        {
            _clearButton.Click += OnClearClick;
        }

        UpdateSelectionVisuals();
    }

    /// <inheritdoc />
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.Handled || !IsEnabled)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.Down:
                if (!IsDropDownOpen)
                {
                    IsDropDownOpen = true;
                }
                else
                {
                    MoveHighlight(1);
                }

                e.Handled = true;
                break;
            case Key.Up:
                if (!IsDropDownOpen)
                {
                    IsDropDownOpen = true;
                }
                else
                {
                    MoveHighlight(-1);
                }

                e.Handled = true;
                break;
            case Key.Enter:
                if (IsDropDownOpen)
                {
                    CommitHighlighted();
                }
                else
                {
                    IsDropDownOpen = true;
                }

                e.Handled = true;
                break;
            case Key.Escape:
                if (IsDropDownOpen)
                {
                    IsDropDownOpen = false;
                    e.Handled = true;
                }

                break;
            case Key.Space:
                if (!Filterable && !IsDropDownOpen)
                {
                    IsDropDownOpen = true;
                    e.Handled = true;
                }

                break;
        }
    }

    /// <inheritdoc />
    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnGotKeyboardFocus(e);
        if (AutomaticDropdown && Filterable && IsEnabled && IsLoaded && !IsDropDownOpen)
        {
            IsDropDownOpen = true;
        }
    }

    /// <inheritdoc />
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        if (!IsDropDownOpen && !IsKeyboardFocusWithin)
        {
            ElValidate.RaiseValidateRequested(this, ElFormTrigger.Blur);
        }
    }

    /// <inheritdoc />
    object? IElFormControl.GetFormValue() => Multiple ? SelectedValues : SelectedValue;

    /// <inheritdoc />
    void IElFormControl.ResetFormValue()
    {
        if (!_initialCaptured)
        {
            _initialValue = SelectedValue;
            _initialValues = CloneList(SelectedValues);
            _initialCaptured = true;
        }

        SelectedValue = _initialValue;
        SelectedValues = CloneList(_initialValues);
        FilterText = string.Empty;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (!_initialCaptured)
        {
            _initialValue = SelectedValue;
            _initialValues = CloneList(SelectedValues);
            _initialCaptured = true;
        }

        AttachItemsSourceCollection();
        RebuildEntries();
        UpdateSelectionVisuals();

        if (IsDropDownOpen && _handle is null)
        {
            OpenDropDownInternal();
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        DetachItemsSourceCollection();
        if (IsDropDownOpen)
        {
            _suppressDropDownChange = true;
            SetCurrentValue(IsDropDownOpenProperty, false);
            _suppressDropDownChange = false;
        }

        CloseDropDownInternal();
    }

    private void OnOptionsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (!IsLoaded)
        {
            return;
        }

        RebuildEntries();
        UpdateSelectionVisuals();
    }

    private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var select = (ElSelect)d;
        select.AttachItemsSourceCollection();
        if (select.IsLoaded)
        {
            select.RebuildEntries();
            select.UpdateSelectionVisuals();
        }
    }

    private void AttachItemsSourceCollection()
    {
        if (ReferenceEquals(_itemsSourceObservable, ItemsSource))
        {
            return;
        }

        DetachItemsSourceCollection();
        if (ItemsSource is INotifyCollectionChanged observable)
        {
            _itemsSourceObservable = observable;
            observable.CollectionChanged += OnItemsSourceCollectionChanged;
        }
    }

    private void DetachItemsSourceCollection()
    {
        if (_itemsSourceObservable is not null)
        {
            _itemsSourceObservable.CollectionChanged -= OnItemsSourceCollectionChanged;
            _itemsSourceObservable = null;
        }
    }

    private void OnItemsSourceCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (!IsLoaded)
        {
            return;
        }

        RebuildEntries();
        UpdateSelectionVisuals();
    }

    private static void OnVisualOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var select = (ElSelect)d;
        select.UpdateSelectionVisuals();
    }

    private static void OnSelectionVisualOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var select = (ElSelect)d;
        select.UpdateSelectionVisuals();
    }

    private static void OnEntriesOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var select = (ElSelect)d;
        if (!select.IsLoaded)
        {
            return;
        }

        select.RebuildEntries();
        select.UpdateSelectionVisuals();
    }

    private static bool IsValidCount(object value) => value is int count && count >= 0;

    private static bool IsValidMaxCollapseTags(object value) => value is int count && count >= 1;

    private static void OnSelectedValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var select = (ElSelect)d;
        select.UpdateSelectionVisuals();
        select.SelectionChanged?.Invoke(select, EventArgs.Empty);
    }

    private static void OnSelectedValuesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var select = (ElSelect)d;
        select.UpdateSelectionVisuals();
        select.SelectionChanged?.Invoke(select, EventArgs.Empty);
    }

    private static void OnDropDownOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var select = (ElSelect)d;
        if (select._suppressDropDownChange)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            select.OpenDropDownInternal();
        }
        else
        {
            select.CloseDropDownInternal();
        }

        select.VisibleChange?.Invoke(select, new VisibleChangeEventArgs((bool)e.NewValue));
    }

    private static void OnFilterTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var select = (ElSelect)d;
        var text = select.FilterText;
        var hasText = text.Length > 0;
        if (!Equals(select.HasFilterText, hasText))
        {
            select.SetValue(HasFilterTextPropertyKey, hasText);
        }

        select.SyncFilterBox();
        if (!select.Filterable)
        {
            return;
        }

        if (select.Remote && select.RemoteMethod is not null && text.Length > 0)
        {
            select.RunRemoteSearch(text);
            return;
        }

        if (select.Remote && text.Length == 0)
        {
            select._remoteItems = null;
        }

        select.RebuildEntries();
    }

    private void OpenDropDownInternal()
    {
        if (_handle is not null || !IsLoaded)
        {
            return;
        }

        RebuildEntries();

        _dropdown = new Border();
        if (TryFindResource("ElSelectDropdownSurface") is Style surfaceStyle)
        {
            _dropdown.Style = surfaceStyle;
        }

        _listBox = new ListBox();
        if (TryFindResource("ElSelectPanel") is Style panelStyle)
        {
            _listBox.Style = panelStyle;
        }

        if (OptionTemplate is not null)
        {
            _listBox.ItemTemplate = OptionTemplate;
        }
        else if (TryFindResource("ElSelectOptionTemplate") is DataTemplate template)
        {
            _listBox.ItemTemplate = template;
        }

        _listBox.ItemsSource = _entries;
        _listBox.PreviewKeyDown += OnListBoxPreviewKeyDown;
        _listBox.PreviewMouseLeftButtonUp += OnListBoxPreviewMouseLeftButtonUp;
        _listBox.SelectionChanged += OnListBoxSelectionChanged;
        _dropdown.Child = _listBox;
        _dropdown.Loaded += OnDropdownLoaded;

        var offset = TryFindResource("ElSelectDropdownOffset") is double value ? value : 4d;
        var options = new OverlayOptions
        {
            Placement = OverlayPlacement.BottomStart,
            Offset = offset,
            Flip = true,
            DismissOnClickOutside = true,
            DismissOnEscape = true,
            MatchTargetWidth = FitInputWidth,
        };

        if (!FitInputWidth && ActualWidth > 0)
        {
            _dropdown.MinWidth = ActualWidth;
        }

        _handle = OverlayManager.Show(this, _dropdown, options);
        _handle.Closed += OnOverlayClosed;

        HighlightInitial();
        if (_dropdown.IsLoaded)
        {
            FocusDropDown();
        }
    }

    private void CloseDropDownInternal()
    {
        var handle = _handle;
        _handle = null;
        if (handle is not null)
        {
            handle.Closed -= OnOverlayClosed;
            handle.Close();
        }

        CleanupAfterClose();
    }

    private void OnOverlayClosed(object? sender, EventArgs e)
    {
        _handle = null;
        var wasOpen = IsDropDownOpen;
        if (wasOpen)
        {
            _suppressDropDownChange = true;
            try
            {
                SetCurrentValue(IsDropDownOpenProperty, false);
            }
            finally
            {
                _suppressDropDownChange = false;
            }
        }

        CleanupAfterClose();
        if (wasOpen)
        {
            VisibleChange?.Invoke(this, new VisibleChangeEventArgs(false));
        }
    }

    private void CleanupAfterClose()
    {
        if (_listBox is not null)
        {
            _listBox.PreviewKeyDown -= OnListBoxPreviewKeyDown;
            _listBox.PreviewMouseLeftButtonUp -= OnListBoxPreviewMouseLeftButtonUp;
            _listBox.SelectionChanged -= OnListBoxSelectionChanged;
        }

        if (_dropdown is not null)
        {
            _dropdown.Loaded -= OnDropdownLoaded;
        }

        _listBox = null;
        _dropdown = null;

        if (Filterable && !Persistent)
        {
            _remoteItems = null;
            _remoteVersion++;
            if (FilterText.Length > 0)
            {
                FilterText = string.Empty;
            }
            else
            {
                RebuildEntries();
            }
        }

        FocusSelect();
    }

    private void OnDropdownLoaded(object sender, RoutedEventArgs e)
    {
        if (_listBox is not null && _listBox.SelectedItem is not null)
        {
            _listBox.ScrollIntoView(_listBox.SelectedItem);
        }

        FocusDropDown();
    }

    private void FocusDropDown()
    {
        if (Filterable && _filterBox is not null)
        {
            _filterBox.Focus();
            return;
        }

        _listBox?.Focus();
    }

    private void FocusSelect()
    {
        if (!IsLoaded)
        {
            return;
        }

        if (Filterable && _filterBox is not null)
        {
            _filterBox.Focus();
            return;
        }

        Focus();
    }

    private void OnRootMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (!IsEnabled)
        {
            return;
        }

        var source = e.OriginalSource as DependencyObject;
        var insideFilter = _filterBox is not null && (ReferenceEquals(source, _filterBox) || IsDescendant(source, _filterBox));
        if (insideFilter)
        {
            if (!IsDropDownOpen)
            {
                IsDropDownOpen = true;
            }

            _filterBox!.Focus();
            return;
        }

        if (Filterable && _filterBox is not null)
        {
            _filterBox.Focus();
        }
        else
        {
            Focus();
        }

        IsDropDownOpen = !IsDropDownOpen;
        e.Handled = true;
    }

    private static bool IsDescendant(DependencyObject? node, DependencyObject ancestor)
    {
        while (node is not null)
        {
            if (ReferenceEquals(node, ancestor))
            {
                return true;
            }

            node = VisualTreeHelper.GetParent(node);
        }

        return false;
    }

    private void OnClearClick(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        ClearSelection();
    }

    /// <summary>清除当前选中值（单选置 null，多选置空集合），并触发校验变化。</summary>
    public void ClearSelection()
    {
        if (Multiple)
        {
            SetCurrentValue(SelectedValuesProperty, new List<object?>());
        }
        else
        {
            SetCurrentValue(SelectedValueProperty, null);
        }

        Clear?.Invoke(this, EventArgs.Empty);
        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
        FocusSelect();
    }

    private void OnTagClose(object sender, RoutedEventArgs e)
    {
        var tag = e.OriginalSource as ElTag ?? e.Source as ElTag;
        if (!Multiple || tag is null)
        {
            return;
        }

        var label = tag.Content as string ?? tag.DataContext as string;
        var values = SelectedValues;
        if (string.IsNullOrEmpty(label) || values is null)
        {
            return;
        }

        var list = new List<object?>();
        object? removed = null;
        var found = false;
        foreach (var item in values)
        {
            var itemLabel = FindLabel(item) ?? item?.ToString() ?? string.Empty;
            if (!found && string.Equals(itemLabel, label, StringComparison.Ordinal))
            {
                removed = item;
                found = true;
                continue;
            }

            list.Add(item);
        }

        if (!found)
        {
            return;
        }

        e.Handled = true;
        SetCurrentValue(SelectedValuesProperty, list);
        RemoveTag?.Invoke(this, new RemoveTagEventArgs(removed, label!));
        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
    }

    private void OnFilterBoxTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_syncingFilterText || _filterBox is null)
        {
            return;
        }

        SetCurrentValue(FilterTextProperty, _filterBox.Text);
        if (Filterable && _filterBox.Text.Length > 0 && !IsDropDownOpen)
        {
            IsDropDownOpen = true;
        }
    }

    private void SyncFilterBox()
    {
        if (_filterBox is null)
        {
            return;
        }

        _syncingFilterText = true;
        try
        {
            var text = FilterText;
            if (!string.Equals(_filterBox.Text, text, StringComparison.Ordinal))
            {
                _filterBox.Text = text;
            }
        }
        finally
        {
            _syncingFilterText = false;
        }
    }

    private async void RunRemoteSearch(string text)
    {
        var version = ++_remoteVersion;
        try
        {
            var result = await RemoteMethod!(text);
            if (version != _remoteVersion)
            {
                return;
            }

            _remoteItems = new List<object?>();
            if (result is not null)
            {
                foreach (var item in result)
                {
                    _remoteItems.Add(item);
                }
            }

            RebuildEntries();
            if (IsDropDownOpen && _listBox is not null)
            {
                _listBox.ItemsSource = _entries;
                HighlightInitial();
            }
        }
        catch (Exception)
        {
            if (version == _remoteVersion)
            {
                _remoteItems = new List<object?>();
                RebuildEntries();
            }
        }
    }

    private void RebuildEntries()
    {
        _entries.Clear();
        _allOptions.Clear();

        IEnumerable source;
        if (Remote && _remoteItems is not null && FilterText.Length > 0)
        {
            source = _remoteItems;
        }
        else if (ItemsSource is not null)
        {
            source = ItemsSource;
        }
        else
        {
            source = Options;
        }

        var options = new List<ElSelectOption>();
        foreach (var item in source)
        {
            if (item is null)
            {
                continue;
            }

            options.Add(ToOption(item));
        }

        var filter = FilterText.Trim();
        if (!Remote && filter.Length > 0)
        {
            if (AllowCreate && !options.Any(o => string.Equals(o.Label, filter, StringComparison.OrdinalIgnoreCase)))
            {
                options.Insert(0, new ElSelectOption { Label = filter, Value = filter });
            }

            if (FilterMethod is not null)
            {
                // 自定义过滤与 AllowCreate 组合：新创建的选项同样经过 FilterMethod 判定，由业务决定是否保留。
                options = options.Where(o => FilterMethod(filter, o)).ToList();
            }
            else
            {
                options = options.Where(o => (o.Label ?? string.Empty).Contains(filter, StringComparison.OrdinalIgnoreCase)).ToList();
            }
        }

        _allOptions.AddRange(options);

        if (Loading)
        {
            _entries.Add(new ElSelectOption { Label = LoadingText, IsPlaceholder = true, Disabled = true });
            UpdateEntriesSelection();
            if (_listBox is not null)
            {
                _listBox.ItemsSource = null;
                _listBox.ItemsSource = _entries;
                HighlightInitial();
            }

            return;
        }

        var hasGroups = options.Any(o => !string.IsNullOrEmpty(o.Group));
        if (hasGroups)
        {
            var groupOrder = new List<string>();
            foreach (var option in options)
            {
                var group = option.Group ?? string.Empty;
                if (!groupOrder.Contains(group, StringComparer.Ordinal))
                {
                    groupOrder.Add(group);
                }
            }

            foreach (var group in groupOrder)
            {
                if (group.Length > 0)
                {
                    _entries.Add(new ElSelectOption { Label = group, Group = group, IsGroupHeader = true });
                }

                _entries.AddRange(options.Where(o => string.Equals(o.Group ?? string.Empty, group, StringComparison.Ordinal)));
            }
        }
        else
        {
            _entries.AddRange(options);
        }

        if (_entries.Count == 0)
        {
            var emptyLabel = FilterText.Length > 0 && !string.IsNullOrEmpty(NoMatchText) ? NoMatchText : EmptyText;
            _entries.Add(new ElSelectOption { Label = emptyLabel, IsPlaceholder = true, Disabled = true });
        }

        UpdateEntriesSelection();

        if (_listBox is not null)
        {
            _listBox.ItemsSource = null;
            _listBox.ItemsSource = _entries;
            HighlightInitial();
        }
    }

    private ElSelectOption ToOption(object item)
    {
        if (item is ElSelectOption option)
        {
            if (string.IsNullOrEmpty(option.Label))
            {
                option.Label = option.Value?.ToString() ?? string.Empty;
            }

            return option;
        }

        object? label = !string.IsNullOrEmpty(DisplayMemberPath)
            ? ResolveMember(item, DisplayMemberPath)
            : item.ToString();
        object? value = !string.IsNullOrEmpty(ValueMemberPath)
            ? ResolveMember(item, ValueMemberPath)
            : item;

        if (ReferenceEquals(label, ElFormValueHelper.NotFound))
        {
            label = item.ToString();
        }

        if (ReferenceEquals(value, ElFormValueHelper.NotFound))
        {
            value = item;
        }

        return new ElSelectOption
        {
            Label = Convert.ToString(label, CultureInfo.InvariantCulture) ?? string.Empty,
            Value = value,
        };
    }

    private static object? ResolveMember(object item, string path)
    {
        var resolved = ElFormValueHelper.ResolvePath(item, path);
        return resolved;
    }

    private void UpdateEntriesSelection()
    {
        foreach (var entry in _entries)
        {
            if (entry.IsGroupHeader || entry.IsPlaceholder)
            {
                entry.IsSelected = false;
                continue;
            }

            entry.IsSelected = IsValueSelected(entry.Value ?? entry.Label);
        }
    }

    private void UpdateSelectionVisuals()
    {
        UpdateEntriesSelection();

        var labels = new List<string>();
        var hasSelection = false;
        var display = string.Empty;

        if (Multiple)
        {
            var values = SelectedValues;
            if (values is not null)
            {
                foreach (var value in values)
                {
                    labels.Add(FindLabel(value) ?? value?.ToString() ?? string.Empty);
                }
            }

            hasSelection = labels.Count > 0;
        }
        else
        {
            var value = SelectedValue;
            if (!ElFormValueHelper.IsEmpty(value))
            {
                hasSelection = true;
                display = FindLabel(value) ?? value?.ToString() ?? string.Empty;
            }
        }

        if (!string.Equals(DisplayText, display, StringComparison.Ordinal))
        {
            SetValue(DisplayTextPropertyKey, display);
        }

        if (!LabelsEqual(SelectedLabels, labels))
        {
            SetValue(SelectedLabelsPropertyKey, labels);
        }

        IReadOnlyList<string> visibleLabels = labels;
        var collapsedText = string.Empty;
        var hasCollapsed = false;
        var maxVisibleTags = Math.Max(1, MaxCollapseTags);
        if (Multiple && CollapseTags && labels.Count > maxVisibleTags)
        {
            visibleLabels = labels.Take(maxVisibleTags).ToList();
            collapsedText = $"+{labels.Count - maxVisibleTags}";
            hasCollapsed = true;
        }

        if (!LabelsEqual(VisibleLabels, new List<string>(visibleLabels)))
        {
            SetValue(VisibleLabelsPropertyKey, visibleLabels);
        }

        if (!string.Equals(CollapsedTagsText, collapsedText, StringComparison.Ordinal))
        {
            SetValue(CollapsedTagsTextPropertyKey, collapsedText);
        }

        if (!Equals(HasCollapsedTags, hasCollapsed))
        {
            SetValue(HasCollapsedTagsPropertyKey, hasCollapsed);
        }

        var collapsedVisibility = hasCollapsed ? Visibility.Visible : Visibility.Collapsed;
        if (!Equals(CollapsedTagsVisibility, collapsedVisibility))
        {
            SetValue(CollapsedTagsVisibilityPropertyKey, collapsedVisibility);
        }

        if (!Equals(HasSelection, hasSelection))
        {
            SetValue(HasSelectionPropertyKey, hasSelection);
        }
    }

    private string? FindLabel(object? value)
    {
        foreach (var option in _allOptions)
        {
            if (ValuesEqual(option.Value ?? option.Label, value))
            {
                return option.Label;
            }
        }

        foreach (var option in Options)
        {
            if (ValuesEqual(option.Value ?? option.Label, value))
            {
                return option.Label;
            }
        }

        return null;
    }

    private bool ValuesEqual(object? left, object? right)
    {
        if (Equals(left, right))
        {
            return true;
        }

        if (string.IsNullOrEmpty(ValueKey) || left is null || right is null)
        {
            return false;
        }

        var leftValue = ElFormValueHelper.ResolvePath(left, ValueKey!);
        var rightValue = ElFormValueHelper.ResolvePath(right, ValueKey!);
        if (ReferenceEquals(leftValue, ElFormValueHelper.NotFound) || ReferenceEquals(rightValue, ElFormValueHelper.NotFound))
        {
            return false;
        }

        return Equals(leftValue, rightValue);
    }

    private static bool LabelsEqual(IReadOnlyList<string> a, List<string> b)
    {
        if (a.Count != b.Count)
        {
            return false;
        }

        for (var i = 0; i < a.Count; i++)
        {
            if (!string.Equals(a[i], b[i], StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    private bool IsValueSelected(object? value)
    {
        if (Multiple)
        {
            var values = SelectedValues;
            if (values is null)
            {
                return false;
            }

            foreach (var item in values)
            {
                if (ValuesEqual(item, value))
                {
                    return true;
                }
            }

            return false;
        }

        return SelectedValue is not null && ValuesEqual(SelectedValue, value);
    }

    private void HighlightInitial()
    {
        if (_listBox is null)
        {
            return;
        }

        ElSelectOption? target = null;
        if (DefaultFirstOption)
        {
            target = _entries.FirstOrDefault(IsSelectable);
        }
        else if (Multiple)
        {
            target = _entries.FirstOrDefault(e => !e.IsGroupHeader && !e.IsPlaceholder && e.IsSelected);
        }
        else if (SelectedValue is not null)
        {
            target = _entries.FirstOrDefault(e => !e.IsGroupHeader && !e.IsPlaceholder && ValuesEqual(e.Value ?? e.Label, SelectedValue));
        }

        _listBox.SelectedItem = target;
    }

    private void MoveHighlight(int delta)
    {
        if (_listBox is null || _entries.Count == 0)
        {
            return;
        }

        var currentIndex = _listBox.SelectedItem is ElSelectOption current
            ? _entries.IndexOf(current)
            : (delta > 0 ? -1 : _entries.Count);
        var index = currentIndex;
        for (var step = 0; step < _entries.Count; step++)
        {
            index += delta;
            if (index < 0 || index >= _entries.Count)
            {
                return;
            }

            if (IsSelectable(_entries[index]))
            {
                _listBox.SelectedItem = _entries[index];
                _listBox.ScrollIntoView(_entries[index]);
                return;
            }
        }
    }

    private void CommitHighlighted()
    {
        if (_listBox?.SelectedItem is ElSelectOption option && IsSelectable(option))
        {
            SelectEntry(option);
        }
    }

    private void OnListBoxPreviewKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Enter:
            case Key.Space:
                CommitHighlighted();
                e.Handled = true;
                break;
            case Key.Escape:
                IsDropDownOpen = false;
                e.Handled = true;
                break;
            case Key.Down:
                MoveHighlight(1);
                e.Handled = true;
                break;
            case Key.Up:
                MoveHighlight(-1);
                e.Handled = true;
                break;
            case Key.Home:
                _listBox!.SelectedItem = null;
                MoveHighlight(1);
                e.Handled = true;
                break;
            case Key.End:
                _listBox!.SelectedItem = null;
                MoveHighlight(-1);
                e.Handled = true;
                break;
        }
    }

    private void OnListBoxSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_listBox?.SelectedItem is ElSelectOption option && !IsSelectable(option))
        {
            // 分组标题 / 占位 / 禁用项不可成为当前项：直接清空选择，避免误提交
            _listBox.SelectedItem = null;
        }
    }

    private void OnListBoxPreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        var source = e.OriginalSource as DependencyObject;
        var container = FindAncestor<ListBoxItem>(source);
        if (container?.DataContext is ElSelectOption option && IsSelectable(option))
        {
            SelectEntry(option);
            e.Handled = true;
        }
    }

    private void SelectEntry(ElSelectOption option)
    {
        var value = option.Value ?? option.Label;
        if (Multiple)
        {
            var list = new List<object?>();
            if (SelectedValues is not null)
            {
                foreach (var item in SelectedValues)
                {
                    list.Add(item);
                }
            }

            var existing = list.FindIndex(v => ValuesEqual(v, value));
            if (existing >= 0)
            {
                list.RemoveAt(existing);
            }
            else
            {
                if (MultipleLimit > 0 && list.Count >= MultipleLimit)
                {
                    return;
                }

                list.Add(value);
            }

            SetCurrentValue(SelectedValuesProperty, list);
            if (!ReserveKeyword && Filterable && FilterText.Length > 0)
            {
                SetCurrentValue(FilterTextProperty, string.Empty);
            }
            else
            {
                UpdateEntriesSelection();
            }
        }
        else
        {
            SetCurrentValue(SelectedValueProperty, value);
            UpdateEntriesSelection();
            IsDropDownOpen = false;
        }

        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
    }

    private static bool IsSelectable(ElSelectOption option) =>
        !option.IsGroupHeader && !option.IsPlaceholder && !option.Disabled;

    private static T? FindAncestor<T>(DependencyObject? node) where T : DependencyObject
    {
        while (node is not null)
        {
            if (node is T match)
            {
                return match;
            }

            node = VisualTreeHelper.GetParent(node);
        }

        return null;
    }

    private static IList? CloneList(IList? source)
    {
        if (source is null)
        {
            return null;
        }

        var list = new List<object?>();
        foreach (var item in source)
        {
            list.Add(item);
        }

        return list;
    }

    /// <summary>选择器移除多选标签的事件参数。</summary>
    public sealed class RemoveTagEventArgs : EventArgs
    {
        /// <summary>初始化事件参数。</summary>
        /// <param name="value">被移除的选中值。</param>
        /// <param name="label">被移除标签的显示文本。</param>
        public RemoveTagEventArgs(object? value, string label)
        {
            Value = value;
            Label = label;
        }

        /// <summary>被移除的选中值。</summary>
        public object? Value { get; }

        /// <summary>被移除标签的显示文本。</summary>
        public string Label { get; }
    }

    /// <summary>选择器下拉面板可见性变化的事件参数。</summary>
    public sealed class VisibleChangeEventArgs : EventArgs
    {
        /// <summary>初始化事件参数。</summary>
        /// <param name="visible">下拉面板当前是否打开。</param>
        public VisibleChangeEventArgs(bool visible)
        {
            Visible = visible;
        }

        /// <summary>下拉面板当前是否打开（true 为打开，false 为关闭）。</summary>
        public bool Visible { get; }
    }
}
