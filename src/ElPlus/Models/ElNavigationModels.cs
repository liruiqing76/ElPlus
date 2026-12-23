using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;

namespace ElPlus;

/// <summary>标签页风格，对应 Element Plus <c>el-tabs</c> 的 <c>type</c>。</summary>
public enum ElTabsType
{
    /// <summary>默认下划线风格（默认）。</summary>
    Default,

    /// <summary>卡片风格。</summary>
    Card,
}

/// <summary>标签页位置，对应 Element Plus <c>el-tabs</c> 的 <c>tab-position</c>。</summary>
public enum ElTabsPosition
{
    /// <summary>顶部（默认）。</summary>
    Top,

    /// <summary>右侧。</summary>
    Right,

    /// <summary>底部。</summary>
    Bottom,

    /// <summary>左侧。</summary>
    Left,
}

/// <summary>标签页面板模型，对应 Element Plus <c>el-tab-pane</c>。</summary>
[ContentProperty(nameof(Content))]
public class ElTabPane : DependencyObject
{
    /// <summary>面板标识名，默认 null。</summary>
    public static readonly DependencyProperty NameProperty = DependencyProperty.Register(
        nameof(Name), typeof(string), typeof(ElTabPane), new FrameworkPropertyMetadata(null));

    /// <summary>标签标题（文本或自定义对象），默认 null。</summary>
    public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(
        nameof(Header), typeof(object), typeof(ElTabPane), new FrameworkPropertyMetadata(null));

    /// <summary>面板内容，默认 null。</summary>
    public static readonly DependencyProperty ContentProperty = DependencyProperty.Register(
        nameof(Content), typeof(object), typeof(ElTabPane), new FrameworkPropertyMetadata(null));

    /// <summary>是否禁用，默认 false。</summary>
    public static readonly DependencyProperty IsDisabledProperty = DependencyProperty.Register(
        nameof(IsDisabled), typeof(bool), typeof(ElTabPane), new FrameworkPropertyMetadata(false));

    /// <summary>是否为当前激活面板（由 <see cref="ElTabs"/> 维护），默认 false。</summary>
    public static readonly DependencyProperty IsSelectedProperty = DependencyProperty.Register(
        nameof(IsSelected), typeof(bool), typeof(ElTabPane), new FrameworkPropertyMetadata(false));

    /// <summary>面板标识名，默认 null。</summary>
    public string? Name
    {
        get => (string?)GetValue(NameProperty);
        set => SetValue(NameProperty, value);
    }

    /// <summary>标签标题，默认 null。</summary>
    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    /// <summary>面板内容，默认 null。</summary>
    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    /// <summary>是否禁用，默认 false。</summary>
    public bool IsDisabled
    {
        get => (bool)GetValue(IsDisabledProperty);
        set => SetValue(IsDisabledProperty, value);
    }

    /// <summary>是否为当前激活面板，默认 false。</summary>
    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }
}

/// <summary>面包屑条目模型，对应 Element Plus <c>el-breadcrumb-item</c>。</summary>
[ContentProperty(nameof(Content))]
public class ElBreadcrumbItem : DependencyObject
{
    /// <summary>条目内容（文本或自定义对象），默认 null。</summary>
    public static readonly DependencyProperty ContentProperty = DependencyProperty.Register(
        nameof(Content), typeof(object), typeof(ElBreadcrumbItem), new FrameworkPropertyMetadata(null));

    /// <summary>跳转目标（仅作业务数据透传，点击时由 <see cref="ElBreadcrumb.ItemClick"/> 提供），默认 null。</summary>
    public static readonly DependencyProperty ToProperty = DependencyProperty.Register(
        nameof(To), typeof(string), typeof(ElBreadcrumbItem), new FrameworkPropertyMetadata(null));

    /// <summary>条目自定义分隔符，默认 null（使用父级 <see cref="ElBreadcrumb.Separator"/>）。</summary>
    public static readonly DependencyProperty SeparatorProperty = DependencyProperty.Register(
        nameof(Separator), typeof(string), typeof(ElBreadcrumbItem), new FrameworkPropertyMetadata(null));

    /// <summary>实际显示的分隔符（由 <see cref="ElBreadcrumb"/> 同步），默认 “/”。</summary>
    public static readonly DependencyProperty EffectiveSeparatorProperty = DependencyProperty.Register(
        nameof(EffectiveSeparator), typeof(string), typeof(ElBreadcrumbItem), new FrameworkPropertyMetadata("/"));

    /// <summary>是否为最后一项（由 <see cref="ElBreadcrumb"/> 维护），默认 false。</summary>
    public static readonly DependencyProperty IsLastProperty = DependencyProperty.Register(
        nameof(IsLast), typeof(bool), typeof(ElBreadcrumbItem), new FrameworkPropertyMetadata(false));

    /// <summary>条目内容，默认 null。</summary>
    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    /// <summary>跳转目标，默认 null。</summary>
    public string? To
    {
        get => (string?)GetValue(ToProperty);
        set => SetValue(ToProperty, value);
    }

    /// <summary>条目自定义分隔符，默认 null。</summary>
    public string? Separator
    {
        get => (string?)GetValue(SeparatorProperty);
        set => SetValue(SeparatorProperty, value);
    }

    /// <summary>实际显示的分隔符，默认 “/”。</summary>
    public string EffectiveSeparator
    {
        get => (string?)GetValue(EffectiveSeparatorProperty) ?? "/";
        set => SetValue(EffectiveSeparatorProperty, value);
    }

    /// <summary>是否为最后一项，默认 false。</summary>
    public bool IsLast
    {
        get => (bool)GetValue(IsLastProperty);
        set => SetValue(IsLastProperty, value);
    }
}

/// <summary>步骤状态，对应 Element Plus <c>el-step</c> 的 <c>status</c>。</summary>
public enum ElStepStatus
{
    /// <summary>等待中。</summary>
    Wait,

    /// <summary>进行中。</summary>
    Process,

    /// <summary>已完成。</summary>
    Finish,

    /// <summary>出错。</summary>
    Error,

    /// <summary>成功。</summary>
    Success,
}

/// <summary>步骤条方向，对应 Element Plus <c>el-steps</c> 的 <c>direction</c>。</summary>
public enum ElStepsDirection
{
    /// <summary>水平（默认）。</summary>
    Horizontal,

    /// <summary>垂直。</summary>
    Vertical,
}

/// <summary>步骤条目模型，对应 Element Plus <c>el-step</c>。</summary>
public class ElStep : DependencyObject
{
    /// <summary>标题，默认 null。</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(ElStep), new FrameworkPropertyMetadata(null));

    /// <summary>描述文本，默认 null。</summary>
    public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(
        nameof(Description), typeof(string), typeof(ElStep), new FrameworkPropertyMetadata(null));

    /// <summary>当前状态（由 <see cref="ElSteps"/> 按 Active 计算），默认 <see cref="ElStepStatus.Wait"/>。</summary>
    public static readonly DependencyProperty StatusProperty = DependencyProperty.Register(
        nameof(Status), typeof(ElStepStatus), typeof(ElStep), new FrameworkPropertyMetadata(ElStepStatus.Wait));

    /// <summary>自定义图标几何，默认 null（显示序号）。</summary>
    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon), typeof(Geometry), typeof(ElStep), new FrameworkPropertyMetadata(null));

    /// <summary>序号（从 0 开始，由 <see cref="ElSteps"/> 维护），默认 0。</summary>
    public static readonly DependencyProperty IndexProperty = DependencyProperty.Register(
        nameof(Index), typeof(int), typeof(ElStep), new FrameworkPropertyMetadata(0));

    /// <summary>显示序号（从 1 开始，由 <see cref="ElSteps"/> 维护），默认 1。</summary>
    public static readonly DependencyProperty NumberProperty = DependencyProperty.Register(
        nameof(Number), typeof(int), typeof(ElStep), new FrameworkPropertyMetadata(1));

    /// <summary>是否为第一项（由 <see cref="ElSteps"/> 维护），默认 false。</summary>
    public static readonly DependencyProperty IsFirstProperty = DependencyProperty.Register(
        nameof(IsFirst), typeof(bool), typeof(ElStep), new FrameworkPropertyMetadata(false));

    /// <summary>是否为最后一项（由 <see cref="ElSteps"/> 维护），默认 false。</summary>
    public static readonly DependencyProperty IsLastProperty = DependencyProperty.Register(
        nameof(IsLast), typeof(bool), typeof(ElStep), new FrameworkPropertyMetadata(false));

    /// <summary>标题，默认 null。</summary>
    public string? Title
    {
        get => (string?)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>描述文本，默认 null。</summary>
    public string? Description
    {
        get => (string?)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    /// <summary>当前状态，默认 <see cref="ElStepStatus.Wait"/>。</summary>
    public ElStepStatus Status
    {
        get => (ElStepStatus)GetValue(StatusProperty);
        set => SetValue(StatusProperty, value);
    }

    /// <summary>自定义图标几何，默认 null。</summary>
    public Geometry? Icon
    {
        get => (Geometry?)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>序号（从 0 开始），默认 0。</summary>
    public int Index
    {
        get => (int)GetValue(IndexProperty);
        set => SetValue(IndexProperty, value);
    }

    /// <summary>显示序号（从 1 开始，由 <see cref="ElSteps"/> 维护），默认 1。</summary>
    public int Number
    {
        get => (int)GetValue(NumberProperty);
        set => SetValue(NumberProperty, value);
    }

    /// <summary>是否为第一项，默认 false。</summary>
    public bool IsFirst
    {
        get => (bool)GetValue(IsFirstProperty);
        set => SetValue(IsFirstProperty, value);
    }

    /// <summary>是否为最后一项，默认 false。</summary>
    public bool IsLast
    {
        get => (bool)GetValue(IsLastProperty);
        set => SetValue(IsLastProperty, value);
    }
}

/// <summary>菜单模式，对应 Element Plus <c>el-menu</c> 的 <c>mode</c>。</summary>
public enum ElMenuMode
{
    /// <summary>垂直（默认）。</summary>
    Vertical,

    /// <summary>水平。</summary>
    Horizontal,
}

/// <summary>菜单项模型，对应 Element Plus <c>el-menu-item</c>。</summary>
[ContentProperty(nameof(Title))]
public class ElMenuItem : DependencyObject
{
    /// <summary>菜单项标识，默认 null。</summary>
    public static readonly DependencyProperty NameProperty = DependencyProperty.Register(
        nameof(Name), typeof(string), typeof(ElMenuItem), new FrameworkPropertyMetadata(null));

    /// <summary>标题文本，默认 null。</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(ElMenuItem), new FrameworkPropertyMetadata(null));

    /// <summary>图标几何，默认 null。</summary>
    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon), typeof(Geometry), typeof(ElMenuItem), new FrameworkPropertyMetadata(null));

    /// <summary>是否禁用，默认 false。</summary>
    public static readonly DependencyProperty IsDisabledProperty = DependencyProperty.Register(
        nameof(IsDisabled), typeof(bool), typeof(ElMenuItem), new FrameworkPropertyMetadata(false));

    /// <summary>是否选中（由 <see cref="ElMenu"/> 维护），默认 false。</summary>
    public static readonly DependencyProperty IsSelectedProperty = DependencyProperty.Register(
        nameof(IsSelected), typeof(bool), typeof(ElMenuItem), new FrameworkPropertyMetadata(false));

    /// <summary>菜单项标识，默认 null。</summary>
    public string? Name
    {
        get => (string?)GetValue(NameProperty);
        set => SetValue(NameProperty, value);
    }

    /// <summary>标题文本，默认 null。</summary>
    public string? Title
    {
        get => (string?)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>图标几何，默认 null。</summary>
    public Geometry? Icon
    {
        get => (Geometry?)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>是否禁用，默认 false。</summary>
    public bool IsDisabled
    {
        get => (bool)GetValue(IsDisabledProperty);
        set => SetValue(IsDisabledProperty, value);
    }

    /// <summary>是否选中，默认 false。</summary>
    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }
}

/// <summary>子菜单模型，对应 Element Plus <c>el-sub-menu</c>。</summary>
[ContentProperty(nameof(Children))]
public class ElSubMenu : DependencyObject
{
    /// <summary>子菜单标识，默认 null。</summary>
    public static readonly DependencyProperty NameProperty = DependencyProperty.Register(
        nameof(Name), typeof(string), typeof(ElSubMenu), new FrameworkPropertyMetadata(null));

    /// <summary>标题文本，默认 null。</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(ElSubMenu), new FrameworkPropertyMetadata(null));

    /// <summary>图标几何，默认 null。</summary>
    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon), typeof(Geometry), typeof(ElSubMenu), new FrameworkPropertyMetadata(null));

    /// <summary>是否禁用，默认 false。</summary>
    public static readonly DependencyProperty IsDisabledProperty = DependencyProperty.Register(
        nameof(IsDisabled), typeof(bool), typeof(ElSubMenu), new FrameworkPropertyMetadata(false));

    /// <summary>是否展开（内联子菜单），默认 false。</summary>
    public static readonly DependencyProperty IsExpandedProperty = DependencyProperty.Register(
        nameof(IsExpanded), typeof(bool), typeof(ElSubMenu), new FrameworkPropertyMetadata(false));

    /// <summary>初始化子菜单并创建子项集合。</summary>
    public ElSubMenu()
    {
        Children = new ObservableCollection<object>();
    }

    /// <summary>子菜单项集合（<see cref="ElMenuItem"/> 或嵌套 <see cref="ElSubMenu"/>）。</summary>
    public ObservableCollection<object> Children { get; }

    /// <summary>子菜单标识，默认 null。</summary>
    public string? Name
    {
        get => (string?)GetValue(NameProperty);
        set => SetValue(NameProperty, value);
    }

    /// <summary>标题文本，默认 null。</summary>
    public string? Title
    {
        get => (string?)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>图标几何，默认 null。</summary>
    public Geometry? Icon
    {
        get => (Geometry?)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>是否禁用，默认 false。</summary>
    public bool IsDisabled
    {
        get => (bool)GetValue(IsDisabledProperty);
        set => SetValue(IsDisabledProperty, value);
    }

    /// <summary>是否展开，默认 false。</summary>
    public bool IsExpanded
    {
        get => (bool)GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
    }
}

/// <summary>轮播图条目模型，对应 Element Plus <c>el-carousel-item</c>。</summary>
[ContentProperty(nameof(Content))]
public class ElCarouselItem : DependencyObject
{
    /// <summary>条目内容，默认 null。</summary>
    public static readonly DependencyProperty ContentProperty = DependencyProperty.Register(
        nameof(Content), typeof(object), typeof(ElCarouselItem), new FrameworkPropertyMetadata(null));

    /// <summary>是否为当前激活项（由 <see cref="ElCarousel"/> 维护），默认 false。</summary>
    public static readonly DependencyProperty IsActiveProperty = DependencyProperty.Register(
        nameof(IsActive), typeof(bool), typeof(ElCarouselItem), new FrameworkPropertyMetadata(false));

    /// <summary>条目内容，默认 null。</summary>
    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    /// <summary>是否为当前激活项，默认 false。</summary>
    public bool IsActive
    {
        get => (bool)GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }
}
