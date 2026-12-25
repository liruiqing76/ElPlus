using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// Element Plus 风格分页器。用法：<c>&lt;el:ElPagination Total="200" PageSize="10" CurrentPage="{Binding Page}" /&gt;</c>。
/// <para>
/// 对应 Element Plus <c>el-pagination</c>：支持 <see cref="Layout"/> 组合（total / sizes / prev / pager / next / jumper）、
/// 页码折叠（<see cref="PagerCount"/>）、单页隐藏（<see cref="HideOnSinglePage"/>）、禁用与三档尺寸。
/// </para>
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(Border))]
[TemplatePart(Name = PartPrev, Type = typeof(Button))]
[TemplatePart(Name = PartNext, Type = typeof(Button))]
[TemplatePart(Name = PartPager, Type = typeof(ItemsControl))]
[TemplatePart(Name = PartTotal, Type = typeof(TextBlock))]
[TemplatePart(Name = PartJumperHost, Type = typeof(FrameworkElement))]
[TemplatePart(Name = PartJumperBox, Type = typeof(TextBox))]
[TemplatePart(Name = PartSizes, Type = typeof(ElSelect))]
public class ElPagination : Control
{
    /// <summary>模板根元素部件名。</summary>
    public const string PartRoot = "PART_Root";

    /// <summary>上一页按钮部件名。</summary>
    public const string PartPrev = "PART_Prev";

    /// <summary>下一页按钮部件名。</summary>
    public const string PartNext = "PART_Next";

    /// <summary>页码列表部件名。</summary>
    public const string PartPager = "PART_Pager";

    /// <summary>总数文本部件名。</summary>
    public const string PartTotal = "PART_Total";

    /// <summary>跳转输入区域部件名。</summary>
    public const string PartJumperHost = "PART_JumperHost";

    /// <summary>跳转输入框部件名。</summary>
    public const string PartJumperBox = "PART_JumperBox";

    /// <summary>跳转区前置文本（「前往」）部件名。</summary>
    public const string PartJumperPre = "PART_JumperPre";

    /// <summary>跳转区后置文本（「页」）部件名。</summary>
    public const string PartJumperPost = "PART_JumperPost";

    /// <summary>每页条数选择器部件名。</summary>
    public const string PartSizes = "PART_Sizes";

    private static readonly int[] DefaultPageSizes = { 10, 20, 50, 100 };

    private static readonly DependencyPropertyKey PageCountPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(PageCount), typeof(int), typeof(ElPagination), new FrameworkPropertyMetadata(1));

    private static readonly DependencyPropertyKey PagerItemsPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(PagerItems), typeof(IReadOnlyList<ElPagerItem>), typeof(ElPagination),
        new FrameworkPropertyMetadata(Array.Empty<ElPagerItem>()));

    private static readonly DependencyPropertyKey ButtonHeightPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ButtonHeight), typeof(double), typeof(ElPagination), new FrameworkPropertyMetadata(28d));

    private static readonly DependencyPropertyKey HasPrevTextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasPrevText), typeof(bool), typeof(ElPagination), new FrameworkPropertyMetadata(false));

    private static readonly DependencyPropertyKey HasNextTextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasNextText), typeof(bool), typeof(ElPagination), new FrameworkPropertyMetadata(false));

    private Border? _root;
    private Button? _prevButton;
    private Button? _nextButton;
    private ItemsControl? _pager;
    private TextBlock? _totalText;
    private TextBlock? _jumperPre;
    private TextBlock? _jumperPost;
    private FrameworkElement? _jumperHost;
    private TextBox? _jumperBox;
    private ElSelect? _sizes;
    private bool _updating;
    private bool _suppressSizesEvent;
    private List<int>? _normalizedSizes;

    static ElPagination()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElPagination), new FrameworkPropertyMetadata(typeof(ElPagination)));
    }

    /// <summary>初始化分页器并监听启用状态变化以同步子部件禁用态。</summary>
    public ElPagination()
    {
        IsEnabledChanged += (_, _) => UpdatePageState(raiseEvent: false);
    }

    /// <summary>总条数，默认 0。</summary>
    public static readonly DependencyProperty TotalProperty = DependencyProperty.Register(
        nameof(Total), typeof(int), typeof(ElPagination),
        new FrameworkPropertyMetadata(0, OnPagingOptionChanged));

    /// <summary>每页条数（双向绑定默认开启），默认 10。</summary>
    public static readonly DependencyProperty PageSizeProperty = DependencyProperty.Register(
        nameof(PageSize), typeof(int), typeof(ElPagination),
        new FrameworkPropertyMetadata(10, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnPageSizeChanged));

    /// <summary>当前页码（双向绑定默认开启，从 1 开始），默认 1。</summary>
    public static readonly DependencyProperty CurrentPageProperty = DependencyProperty.Register(
        nameof(CurrentPage), typeof(int), typeof(ElPagination),
        new FrameworkPropertyMetadata(1, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnCurrentPageChanged));

    /// <summary>页码按钮数量（5–21 的奇数），默认 7。</summary>
    public static readonly DependencyProperty PagerCountProperty = DependencyProperty.Register(
        nameof(PagerCount), typeof(int), typeof(ElPagination),
        new FrameworkPropertyMetadata(7, OnPagingOptionChanged));

    /// <summary>显示布局，逗号分隔（total / sizes / prev / pager / next / jumper），默认 “prev, pager, next”。</summary>
    public static readonly DependencyProperty LayoutProperty = DependencyProperty.Register(
        nameof(Layout), typeof(string), typeof(ElPagination),
        new FrameworkPropertyMetadata("prev, pager, next", OnLayoutChanged));

    /// <summary>只有一页时是否隐藏整个分页器，默认 false。</summary>
    public static readonly DependencyProperty HideOnSinglePageProperty = DependencyProperty.Register(
        nameof(HideOnSinglePage), typeof(bool), typeof(ElPagination),
        new FrameworkPropertyMetadata(false, OnPagingOptionChanged));

    /// <summary>是否禁用，默认 false。</summary>
    public static readonly DependencyProperty DisabledProperty = DependencyProperty.Register(
        nameof(Disabled), typeof(bool), typeof(ElPagination),
        new FrameworkPropertyMetadata(false, OnPagingOptionChanged));

    /// <summary>每页条数选项，默认 null（使用 10 / 20 / 50 / 100）。</summary>
    public static readonly DependencyProperty PageSizesProperty = DependencyProperty.Register(
        nameof(PageSizes), typeof(IEnumerable<int>), typeof(ElPagination),
        new FrameworkPropertyMetadata(null, OnPagingOptionChanged));

    /// <summary>
    /// 是否为页码按钮显示背景色，默认 false。有意用 <c>new</c> 隐藏基类 <see cref="Control.Background"/>（Brush）：
    /// 对齐 Element Plus 的布尔 <c>background</c> 语义；本控件模板不使用基类 Background（模板内底色为透明，
    /// 页码背景由本属性经数据模板触发器切换），如需设置外框底色请在外层包裹 Border 后设置 Background。
    /// </summary>
    public new static readonly DependencyProperty BackgroundProperty = DependencyProperty.Register(
        nameof(Background), typeof(bool), typeof(ElPagination), new FrameworkPropertyMetadata(false));

    /// <summary>上一页按钮文本；null 表示显示箭头图标，默认 null。</summary>
    public static readonly DependencyProperty PrevTextProperty = DependencyProperty.Register(
        nameof(PrevText), typeof(string), typeof(ElPagination),
        new FrameworkPropertyMetadata(null, OnNavTextChanged));

    /// <summary>下一页按钮文本；null 表示显示箭头图标，默认 null。</summary>
    public static readonly DependencyProperty NextTextProperty = DependencyProperty.Register(
        nameof(NextText), typeof(string), typeof(ElPagination),
        new FrameworkPropertyMetadata(null, OnNavTextChanged));

    /// <summary>每页条数下拉是否传送到浮层根部（已下发给内部 <see cref="ElSelect.Teleported"/>），默认 true。</summary>
    public static readonly DependencyProperty TeleportedProperty = DependencyProperty.Register(
        nameof(Teleported), typeof(bool), typeof(ElPagination),
        new FrameworkPropertyMetadata(true, OnSizesOptionChanged));

    /// <summary>每页条数下拉浮层的附加类名（透传到内部 <see cref="ElSelect"/> 的 Tag 供宿主选择器使用），默认 null。</summary>
    public static readonly DependencyProperty PopperClassProperty = DependencyProperty.Register(
        nameof(PopperClass), typeof(string), typeof(ElPagination),
        new FrameworkPropertyMetadata(null, OnSizesOptionChanged));

    /// <summary>是否显示上一页文本（只读），默认 false。</summary>
    public static readonly DependencyProperty HasPrevTextProperty = HasPrevTextPropertyKey.DependencyProperty;

    /// <summary>是否显示下一页文本（只读），默认 false。</summary>
    public static readonly DependencyProperty HasNextTextProperty = HasNextTextPropertyKey.DependencyProperty;

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElPagination), OnSizeChanged);

    /// <summary>总页数（只读）。</summary>
    public static readonly DependencyProperty PageCountProperty = PageCountPropertyKey.DependencyProperty;

    /// <summary>页码项集合（只读）。</summary>
    public static readonly DependencyProperty PagerItemsProperty = PagerItemsPropertyKey.DependencyProperty;

    /// <summary>按钮高度（只读，按尺寸档位换算）。</summary>
    public static readonly DependencyProperty ButtonHeightProperty = ButtonHeightPropertyKey.DependencyProperty;

    /// <summary>总条数，默认 0。</summary>
    public int Total
    {
        get => (int)GetValue(TotalProperty);
        set => SetValue(TotalProperty, value);
    }

    /// <summary>每页条数，默认 10。</summary>
    public int PageSize
    {
        get => (int)GetValue(PageSizeProperty);
        set => SetValue(PageSizeProperty, value);
    }

    /// <summary>当前页码（从 1 开始），默认 1。</summary>
    public int CurrentPage
    {
        get => (int)GetValue(CurrentPageProperty);
        set => SetValue(CurrentPageProperty, value);
    }

    /// <summary>页码按钮数量（5–21 的奇数），默认 7。</summary>
    public int PagerCount
    {
        get => (int)GetValue(PagerCountProperty);
        set => SetValue(PagerCountProperty, value);
    }

    /// <summary>显示布局，默认 “prev, pager, next”。</summary>
    public string Layout
    {
        get => (string?)GetValue(LayoutProperty) ?? "prev, pager, next";
        set => SetValue(LayoutProperty, value);
    }

    /// <summary>只有一页时是否隐藏，默认 false。</summary>
    public bool HideOnSinglePage
    {
        get => (bool)GetValue(HideOnSinglePageProperty);
        set => SetValue(HideOnSinglePageProperty, value);
    }

    /// <summary>是否禁用，默认 false。</summary>
    public bool Disabled
    {
        get => (bool)GetValue(DisabledProperty);
        set => SetValue(DisabledProperty, value);
    }

    /// <summary>每页条数选项，默认 null。</summary>
    public IEnumerable<int>? PageSizes
    {
        get => (IEnumerable<int>?)GetValue(PageSizesProperty);
        set => SetValue(PageSizesProperty, value);
    }

    /// <summary>
    /// 是否为页码按钮显示背景色，默认 false。有意用 <c>new</c> 隐藏基类 <see cref="Control.Background"/>（Brush）；
    /// 模板不引用基类 Background，需要外框底色请包裹 Border。
    /// </summary>
    public new bool Background
    {
        get => (bool)GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    /// <summary>上一页按钮文本，默认 null。</summary>
    public string? PrevText
    {
        get => (string?)GetValue(PrevTextProperty);
        set => SetValue(PrevTextProperty, value);
    }

    /// <summary>下一页按钮文本，默认 null。</summary>
    public string? NextText
    {
        get => (string?)GetValue(NextTextProperty);
        set => SetValue(NextTextProperty, value);
    }

    /// <summary>每页条数下拉是否传送到浮层根部，默认 true。</summary>
    public bool Teleported
    {
        get => (bool)GetValue(TeleportedProperty);
        set => SetValue(TeleportedProperty, value);
    }

    /// <summary>每页条数下拉浮层的附加类名，默认 null。</summary>
    public string? PopperClass
    {
        get => (string?)GetValue(PopperClassProperty);
        set => SetValue(PopperClassProperty, value);
    }

    /// <summary>是否显示上一页文本（只读）。</summary>
    public bool HasPrevText => (bool)GetValue(HasPrevTextProperty);

    /// <summary>是否显示下一页文本（只读）。</summary>
    public bool HasNextText => (bool)GetValue(HasNextTextProperty);

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域。</summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <summary>总页数（只读）。</summary>
    public int PageCount => (int)GetValue(PageCountProperty);

    /// <summary>页码项集合（只读）。</summary>
    public IReadOnlyList<ElPagerItem> PagerItems =>
        (IReadOnlyList<ElPagerItem>?)GetValue(PagerItemsProperty) ?? Array.Empty<ElPagerItem>();

    /// <summary>按钮高度（只读，按尺寸档位换算）。</summary>
    public double ButtonHeight => (double)GetValue(ButtonHeightProperty);

    /// <summary>当前页变化时触发，参数为新页码。</summary>
    public event EventHandler<int>? CurrentChanged;

    /// <summary>每页条数变化时触发，参数为新的每页条数。</summary>
    public event EventHandler<int>? PageSizeChanged;

    /// <inheritdoc />
    protected override System.Windows.Automation.Peers.AutomationPeer OnCreateAutomationPeer() =>
        new ElPaginationAutomationPeer(this);

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_prevButton is not null)
        {
            _prevButton.Click -= OnPrevClick;
        }

        if (_nextButton is not null)
        {
            _nextButton.Click -= OnNextClick;
        }

        if (_pager is not null)
        {
            _pager.PreviewMouseLeftButtonUp -= OnPagerClick;
        }

        if (_jumperBox is not null)
        {
            _jumperBox.KeyDown -= OnJumperKeyDown;
        }

        if (_sizes is not null)
        {
            _sizes.SelectionChanged -= OnSizesSelectionChanged;
        }

        base.OnApplyTemplate();

        _root = GetTemplateChild(PartRoot) as Border;
        _prevButton = GetTemplateChild(PartPrev) as Button;
        _nextButton = GetTemplateChild(PartNext) as Button;
        _pager = GetTemplateChild(PartPager) as ItemsControl;
        _totalText = GetTemplateChild(PartTotal) as TextBlock;
        _jumperPre = GetTemplateChild(PartJumperPre) as TextBlock;
        _jumperPost = GetTemplateChild(PartJumperPost) as TextBlock;
        _jumperHost = GetTemplateChild(PartJumperHost) as FrameworkElement;
        _jumperBox = GetTemplateChild(PartJumperBox) as TextBox;
        _sizes = GetTemplateChild(PartSizes) as ElSelect;
        var locale = ElLocale.For(this);
        if (_jumperPre is not null)
        {
            _jumperPre.Text = locale.PaginationGoto;
        }

        if (_jumperPost is not null)
        {
            _jumperPost.Text = locale.PaginationPage;
        }

        if (_prevButton is not null)
        {
            _prevButton.Click += OnPrevClick;
        }

        if (_nextButton is not null)
        {
            _nextButton.Click += OnNextClick;
        }

        if (_pager is not null)
        {
            _pager.PreviewMouseLeftButtonUp += OnPagerClick;
        }

        if (_jumperBox is not null)
        {
            _jumperBox.KeyDown += OnJumperKeyDown;
        }

        if (_sizes is not null)
        {
            _sizes.SelectionChanged += OnSizesSelectionChanged;
        }

        UpdateButtonHeight();
        UpdateLayoutVisibility();
        UpdatePageState(raiseEvent: false);
    }

    /// <summary>跳到指定页（超出范围会被夹取到 1..PageCount）。</summary>
    /// <param name="page">目标页码。</param>
    public void GoTo(int page)
    {
        var target = Math.Clamp(page, 1, Math.Max(1, PageCount));
        if (target == CurrentPage)
        {
            return;
        }

        CurrentPage = target;
    }

    /// <summary>跳到下一页。</summary>
    public void Next() => GoTo(CurrentPage + 1);

    /// <summary>跳到上一页。</summary>
    public void Prev() => GoTo(CurrentPage - 1);

    /// <summary>
    /// 计算页码项（纯函数）：页数不超过 <paramref name="pagerCount"/> 时全部显示；
    /// 否则在靠近首尾时显示连续页码 + 省略号，在中间时显示首尾 + 居中的窗口页码与两侧省略号。
    /// </summary>
    /// <param name="pageCount">总页数。</param>
    /// <param name="currentPage">当前页码。</param>
    /// <param name="pagerCount">页码槽位数量（会被规范为 5–21 的奇数）。</param>
    public static IReadOnlyList<ElPagerItem> BuildPagerItems(int pageCount, int currentPage, int pagerCount)
    {
        var count = Math.Max(1, pageCount);
        var current = Math.Clamp(currentPage, 1, count);
        var slots = NormalizePagerCount(pagerCount);
        var items = new List<ElPagerItem>();
        if (count <= slots)
        {
            for (var i = 1; i <= count; i++)
            {
                items.Add(CreatePageItem(i, current));
            }

            return items;
        }

        var innerCount = slots - 4;
        var halfInner = innerCount / 2;
        var nearStart = current <= (slots - 2) - halfInner;
        var nearEnd = current >= count - (slots - 3) + halfInner;

        if (nearStart)
        {
            for (var i = 1; i <= slots - 2; i++)
            {
                items.Add(CreatePageItem(i, current));
            }

            items.Add(CreateMoreItem());
            items.Add(CreatePageItem(count, current));
        }
        else if (nearEnd)
        {
            items.Add(CreatePageItem(1, current));
            items.Add(CreateMoreItem());
            for (var i = count - (slots - 2) + 1; i <= count; i++)
            {
                items.Add(CreatePageItem(i, current));
            }
        }
        else
        {
            items.Add(CreatePageItem(1, current));
            items.Add(CreateMoreItem());
            var start = current - halfInner;
            for (var i = start; i < start + innerCount; i++)
            {
                items.Add(CreatePageItem(i, current));
            }

            items.Add(CreateMoreItem());
            items.Add(CreatePageItem(count, current));
        }

        return items;
    }

    private static int NormalizePagerCount(int pagerCount)
    {
        var value = Math.Clamp(pagerCount, 5, 21);
        if (value % 2 == 0)
        {
            value = Math.Min(21, value + 1);
        }

        return value;
    }

    private static ElPagerItem CreatePageItem(int page, int current) => new()
    {
        PageNumber = page,
        Text = page.ToString(System.Globalization.CultureInfo.InvariantCulture),
        IsCurrent = page == current,
    };

    private static ElPagerItem CreateMoreItem() => new()
    {
        PageNumber = 0,
        Text = "…",
        IsMore = true,
    };

    private static void OnPagingOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElPagination)d).UpdatePageState(raiseEvent: false);

    private static void OnLayoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var pagination = (ElPagination)d;
        pagination.UpdateLayoutVisibility();
        pagination.UpdatePageState(raiseEvent: false);
    }

    private static void OnPageSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var pagination = (ElPagination)d;
        if (pagination.PageSize < 1)
        {
            pagination._updating = true;
            try
            {
                pagination.SetCurrentValue(PageSizeProperty, 1);
            }
            finally
            {
                pagination._updating = false;
            }
        }

        pagination.UpdatePageState(raiseEvent: false);
        if (!pagination._updating)
        {
            pagination.PageSizeChanged?.Invoke(pagination, pagination.PageSize);
        }
    }

    private static void OnCurrentPageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var pagination = (ElPagination)d;
        if (pagination._updating)
        {
            pagination.UpdatePageState(raiseEvent: false);
            return;
        }

        var requested = (int)e.NewValue;
        var clamped = Math.Clamp(requested, 1, Math.Max(1, pagination.PageCount));
        if (clamped != requested)
        {
            pagination._updating = true;
            try
            {
                pagination.SetCurrentValue(CurrentPageProperty, clamped);
            }
            finally
            {
                pagination._updating = false;
            }
        }

        pagination.UpdatePageState(raiseEvent: true);
    }

    private static void OnSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElPagination)d).UpdateButtonHeight();

    private static void OnNavTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var pagination = (ElPagination)d;
        pagination.SetValue(HasPrevTextPropertyKey, !string.IsNullOrEmpty(pagination.PrevText));
        pagination.SetValue(HasNextTextPropertyKey, !string.IsNullOrEmpty(pagination.NextText));
    }

    private void UpdateButtonHeight()
    {
        var size = ElSizeScope.GetEffectiveSize(this);
        var key = size switch
        {
            ElSize.Small => "ElPaginationButtonHeightSmall",
            ElSize.Large => "ElPaginationButtonHeightLarge",
            _ => "ElPaginationButtonHeightDefault",
        };
        var value = TryFindResource(key) is double height ? height : 28d;
        SetValue(ButtonHeightPropertyKey, value);
    }

    private void UpdateLayoutVisibility()
    {
        var tokens = new HashSet<string>(
            Layout.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
            StringComparer.OrdinalIgnoreCase);
        if (_prevButton is not null)
        {
            _prevButton.Visibility = tokens.Contains("prev") ? Visibility.Visible : Visibility.Collapsed;
        }

        if (_pager is not null)
        {
            _pager.Visibility = tokens.Contains("pager") ? Visibility.Visible : Visibility.Collapsed;
        }

        if (_nextButton is not null)
        {
            _nextButton.Visibility = tokens.Contains("next") ? Visibility.Visible : Visibility.Collapsed;
        }

        if (_totalText is not null)
        {
            _totalText.Visibility = tokens.Contains("total") ? Visibility.Visible : Visibility.Collapsed;
        }

        if (_jumperHost is not null)
        {
            _jumperHost.Visibility = tokens.Contains("jumper") ? Visibility.Visible : Visibility.Collapsed;
        }

        if (_sizes is not null)
        {
            _sizes.Visibility = tokens.Contains("sizes") ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private void UpdatePageState(bool raiseEvent)
    {
        var pageSize = Math.Max(1, PageSize);
        var total = Math.Max(0, Total);
        var pageCount = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        SetValue(PageCountPropertyKey, pageCount);

        if (CurrentPage < 1 || CurrentPage > pageCount)
        {
            _updating = true;
            try
            {
                SetCurrentValue(CurrentPageProperty, Math.Clamp(CurrentPage, 1, pageCount));
            }
            finally
            {
                _updating = false;
            }
        }

        var current = Math.Clamp(CurrentPage, 1, pageCount);
        SetValue(PagerItemsPropertyKey, BuildPagerItems(pageCount, current, PagerCount));

        if (_totalText is not null)
        {
            _totalText.Text = ElLocale.For(this).PaginationTotal(total);
        }

        if (_jumperBox is not null && !_jumperBox.IsKeyboardFocused)
        {
            _jumperBox.Text = current.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        if (_prevButton is not null)
        {
            _prevButton.IsEnabled = IsEnabled && !Disabled && current > 1;
        }

        if (_nextButton is not null)
        {
            _nextButton.IsEnabled = IsEnabled && !Disabled && current < pageCount;
        }

        if (_pager is not null)
        {
            _pager.IsEnabled = IsEnabled && !Disabled;
        }

        if (_sizes is not null)
        {
            _sizes.IsEnabled = IsEnabled && !Disabled;
        }

        if (_jumperHost is not null)
        {
            _jumperHost.IsEnabled = IsEnabled && !Disabled;
        }

        if (_jumperBox is not null)
        {
            _jumperBox.IsEnabled = IsEnabled && !Disabled;
        }

        if (_root is not null)
        {
            _root.Visibility = HideOnSinglePage && pageCount <= 1 ? Visibility.Collapsed : Visibility.Visible;
        }

        SyncSizesSelection(pageSize);

        if (raiseEvent)
        {
            CurrentChanged?.Invoke(this, current);
        }
    }

    private void SyncSizesSelection(int pageSize)
    {
        if (_sizes is null)
        {
            return;
        }

        var options = (PageSizes ?? DefaultPageSizes).ToList();
        if (_normalizedSizes is null || !_normalizedSizes.SequenceEqual(options))
        {
            _normalizedSizes = options;
            _sizes.ItemsSource = options;
        }

        _suppressSizesEvent = true;
        try
        {
            if (_sizes.Teleported != Teleported)
            {
                _sizes.Teleported = Teleported;
            }

            if (!Equals(_sizes.Tag, PopperClass))
            {
                _sizes.Tag = PopperClass;
            }

            if (!Equals(_sizes.SelectedValue, pageSize))
            {
                _sizes.SelectedValue = pageSize;
            }
        }
        finally
        {
            _suppressSizesEvent = false;
        }
    }

    private static void OnSizesOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElPagination)d).UpdatePageState(raiseEvent: false);

    private void OnSizesSelectionChanged(object? sender, EventArgs e)
    {
        if (_suppressSizesEvent || _sizes?.SelectedValue is not int value || value == PageSize)
        {
            return;
        }

        PageSize = value;
    }

    private void OnPrevClick(object sender, RoutedEventArgs e) => Prev();

    private void OnNextClick(object sender, RoutedEventArgs e) => Next();

    private void OnPagerClick(object sender, MouseButtonEventArgs e)
    {
        if (Disabled || e.Handled)
        {
            return;
        }

        var node = e.OriginalSource as DependencyObject;
        while (node is not null)
        {
            if (node is FrameworkElement { DataContext: ElPagerItem item })
            {
                if (!item.IsMore && item.PageNumber > 0)
                {
                    GoTo(item.PageNumber);
                }

                e.Handled = true;
                return;
            }

            node = VisualTreeHelper.GetParent(node);
        }
    }

    private void OnJumperKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || _jumperBox is null || Disabled)
        {
            return;
        }

        if (int.TryParse(_jumperBox.Text.Trim(), out var page))
        {
            GoTo(page);
        }

        _jumperBox.Text = CurrentPage.ToString(System.Globalization.CultureInfo.InvariantCulture);
        e.Handled = true;
    }
}
