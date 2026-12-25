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

    /// <summary>标签图标几何，默认 null。</summary>
    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon), typeof(Geometry), typeof(ElTabPane), new FrameworkPropertyMetadata(null));

    /// <summary>该面板是否可关闭（父级 Closable 为 true 时生效），默认 true。</summary>
    public static readonly DependencyProperty IsClosableProperty = DependencyProperty.Register(
        nameof(IsClosable), typeof(bool), typeof(ElTabPane), new FrameworkPropertyMetadata(true));

    /// <summary>面板内容是否已经首次展示（Lazy 模式下用于判断延迟加载），默认 false；由 <see cref="ElTabs"/> 维护。</summary>
    public static readonly DependencyProperty HasLoadedProperty = DependencyProperty.Register(
        nameof(HasLoaded), typeof(bool), typeof(ElTabPane), new FrameworkPropertyMetadata(false));

    /// <summary>面板内容，默认 null。</summary>
    public static readonly DependencyProperty ContentProperty = DependencyProperty.Register(
        nameof(Content), typeof(object), typeof(ElTabPane),
        new FrameworkPropertyMetadata(null, OnContentChanged));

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

    /// <summary>标签图标几何，默认 null。</summary>
    public Geometry? Icon
    {
        get => (Geometry?)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>该面板是否可关闭，默认 true。</summary>
    public bool IsClosable
    {
        get => (bool)GetValue(IsClosableProperty);
        set => SetValue(IsClosableProperty, value);
    }

    /// <summary>面板内容是否已经首次展示，默认 false。</summary>
    public bool HasLoaded
    {
        get => (bool)GetValue(HasLoadedProperty);
        set => SetValue(HasLoadedProperty, value);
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

    /// <summary>内容变更时触发，供 <see cref="ElTabs"/> 实时刷新当前展示内容。</summary>
    internal event EventHandler? ContentChanged;

    private static void OnContentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElTabPane)d).ContentChanged?.Invoke(d, EventArgs.Empty);
}

/// <summary>标签页切换事件参数。</summary>
public sealed class ElTabChangeEventArgs : EventArgs
{
    /// <summary>初始化切换事件参数。</summary>
    /// <param name="oldName">切换前的面板名称。</param>
    /// <param name="newName">切换后的面板名称。</param>
    public ElTabChangeEventArgs(string? oldName, string? newName)
    {
        OldName = oldName;
        NewName = newName;
    }

    /// <summary>切换前的面板名称。</summary>
    public string? OldName { get; }

    /// <summary>切换后的面板名称。</summary>
    public string? NewName { get; }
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
        nameof(Separator), typeof(string), typeof(ElBreadcrumbItem),
        new FrameworkPropertyMetadata(null, OnSeparatorOptionChanged));

    /// <summary>条目自定义分隔符图标，默认 null（使用父级 <see cref="ElBreadcrumb.SeparatorIcon"/>）。</summary>
    public static readonly DependencyProperty SeparatorIconProperty = DependencyProperty.Register(
        nameof(SeparatorIcon), typeof(Geometry), typeof(ElBreadcrumbItem),
        new FrameworkPropertyMetadata(null, OnSeparatorOptionChanged));

    /// <summary>条目自定义分隔符模板（DataContext 为当前条目），默认 null（使用父级模板）。</summary>
    public static readonly DependencyProperty SeparatorTemplateProperty = DependencyProperty.Register(
        nameof(SeparatorTemplate), typeof(DataTemplate), typeof(ElBreadcrumbItem),
        new FrameworkPropertyMetadata(null, OnSeparatorOptionChanged));

    /// <summary>实际显示的分隔符（由 <see cref="ElBreadcrumb"/> 同步），默认 “/”。</summary>
    public static readonly DependencyProperty EffectiveSeparatorProperty = DependencyProperty.Register(
        nameof(EffectiveSeparator), typeof(string), typeof(ElBreadcrumbItem), new FrameworkPropertyMetadata("/"));

    /// <summary>实际显示的分隔符图标（由 <see cref="ElBreadcrumb"/> 同步），默认 null。</summary>
    public static readonly DependencyProperty EffectiveSeparatorIconProperty = DependencyProperty.Register(
        nameof(EffectiveSeparatorIcon), typeof(Geometry), typeof(ElBreadcrumbItem), new FrameworkPropertyMetadata(null));

    /// <summary>实际显示的分隔符模板（由 <see cref="ElBreadcrumb"/> 同步），默认 null。</summary>
    public static readonly DependencyProperty EffectiveSeparatorTemplateProperty = DependencyProperty.Register(
        nameof(EffectiveSeparatorTemplate), typeof(DataTemplate), typeof(ElBreadcrumbItem), new FrameworkPropertyMetadata(null));

    /// <summary>是否设置了自定义分隔符图标（由 <see cref="ElBreadcrumb"/> 同步），默认 false。</summary>
    public static readonly DependencyProperty HasSeparatorIconProperty = DependencyProperty.Register(
        nameof(HasSeparatorIcon), typeof(bool), typeof(ElBreadcrumbItem), new FrameworkPropertyMetadata(false));

    /// <summary>是否设置了自定义分隔符模板（由 <see cref="ElBreadcrumb"/> 同步），默认 false。</summary>
    public static readonly DependencyProperty HasSeparatorTemplateProperty = DependencyProperty.Register(
        nameof(HasSeparatorTemplate), typeof(bool), typeof(ElBreadcrumbItem), new FrameworkPropertyMetadata(false));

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

    /// <summary>条目自定义分隔符图标，默认 null。</summary>
    public Geometry? SeparatorIcon
    {
        get => (Geometry?)GetValue(SeparatorIconProperty);
        set => SetValue(SeparatorIconProperty, value);
    }

    /// <summary>条目自定义分隔符模板，默认 null。</summary>
    public DataTemplate? SeparatorTemplate
    {
        get => (DataTemplate?)GetValue(SeparatorTemplateProperty);
        set => SetValue(SeparatorTemplateProperty, value);
    }

    /// <summary>实际显示的分隔符，默认 “/”。</summary>
    public string EffectiveSeparator
    {
        get => (string?)GetValue(EffectiveSeparatorProperty) ?? "/";
        set => SetValue(EffectiveSeparatorProperty, value);
    }

    /// <summary>实际显示的分隔符图标，默认 null。</summary>
    public Geometry? EffectiveSeparatorIcon
    {
        get => (Geometry?)GetValue(EffectiveSeparatorIconProperty);
        set => SetValue(EffectiveSeparatorIconProperty, value);
    }

    /// <summary>实际显示的分隔符模板，默认 null。</summary>
    public DataTemplate? EffectiveSeparatorTemplate
    {
        get => (DataTemplate?)GetValue(EffectiveSeparatorTemplateProperty);
        set => SetValue(EffectiveSeparatorTemplateProperty, value);
    }

    /// <summary>是否设置了自定义分隔符图标，默认 false。</summary>
    public bool HasSeparatorIcon
    {
        get => (bool)GetValue(HasSeparatorIconProperty);
        set => SetValue(HasSeparatorIconProperty, value);
    }

    /// <summary>是否设置了自定义分隔符模板，默认 false。</summary>
    public bool HasSeparatorTemplate
    {
        get => (bool)GetValue(HasSeparatorTemplateProperty);
        set => SetValue(HasSeparatorTemplateProperty, value);
    }

    /// <summary>是否为最后一项，默认 false。</summary>
    public bool IsLast
    {
        get => (bool)GetValue(IsLastProperty);
        set => SetValue(IsLastProperty, value);
    }

    /// <summary>分隔符相关属性变化时触发，供 <see cref="ElBreadcrumb"/> 重新同步生效分隔符。</summary>
    internal event EventHandler? OptionChanged;

    private static void OnSeparatorOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElBreadcrumbItem)d).OptionChanged?.Invoke(d, EventArgs.Empty);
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

    /// <summary>当前状态，默认 <see cref="ElStepStatus.Wait"/>；显式设置后不再由 <see cref="ElSteps.Active"/> 覆盖，未显式设置时按 Active 推导。</summary>
    public static readonly DependencyProperty StatusProperty = DependencyProperty.Register(
        nameof(Status), typeof(ElStepStatus), typeof(ElStep),
        new FrameworkPropertyMetadata(ElStepStatus.Wait, OnStatusChanged));

    /// <summary>自定义图标几何，默认 null（显示序号）。</summary>
    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon), typeof(Geometry), typeof(ElStep),
        new FrameworkPropertyMetadata(null, (d, _) => ((ElStep)d).HasIcon = ((ElStep)d).Icon is not null));

    /// <summary>是否设置了自定义图标几何，默认 false。</summary>
    public static readonly DependencyProperty HasIconProperty = DependencyProperty.Register(
        nameof(HasIcon), typeof(bool), typeof(ElStep), new FrameworkPropertyMetadata(false));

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

    /// <summary>标题自定义模板（DataContext 为当前步骤），默认 null。</summary>
    public static readonly DependencyProperty TitleTemplateProperty = DependencyProperty.Register(
        nameof(TitleTemplate), typeof(DataTemplate), typeof(ElStep),
        new FrameworkPropertyMetadata(null, OnTemplateOptionChanged));

    /// <summary>描述自定义模板（DataContext 为当前步骤），默认 null。</summary>
    public static readonly DependencyProperty DescriptionTemplateProperty = DependencyProperty.Register(
        nameof(DescriptionTemplate), typeof(DataTemplate), typeof(ElStep),
        new FrameworkPropertyMetadata(null, OnTemplateOptionChanged));

    /// <summary>条目级自定义图标模板（DataContext 为当前步骤），默认 null。</summary>
    public static readonly DependencyProperty IconTemplateProperty = DependencyProperty.Register(
        nameof(IconTemplate), typeof(DataTemplate), typeof(ElStep),
        new FrameworkPropertyMetadata(null));

    /// <summary>实际生效的状态图标模板（由 <see cref="ElSteps"/> 按状态同步），默认 null。</summary>
    public static readonly DependencyProperty StatusIconTemplateProperty = DependencyProperty.Register(
        nameof(StatusIconTemplate), typeof(DataTemplate), typeof(ElStep), new FrameworkPropertyMetadata(null));

    /// <summary>是否设置了标题模板，默认 false。</summary>
    public static readonly DependencyProperty HasTitleTemplateProperty = DependencyProperty.Register(
        nameof(HasTitleTemplate), typeof(bool), typeof(ElStep), new FrameworkPropertyMetadata(false));

    /// <summary>是否设置了描述模板，默认 false。</summary>
    public static readonly DependencyProperty HasDescriptionTemplateProperty = DependencyProperty.Register(
        nameof(HasDescriptionTemplate), typeof(bool), typeof(ElStep), new FrameworkPropertyMetadata(false));

    /// <summary>是否使用自定义图标模板，默认 false。</summary>
    public static readonly DependencyProperty HasCustomIconProperty = DependencyProperty.Register(
        nameof(HasCustomIcon), typeof(bool), typeof(ElStep), new FrameworkPropertyMetadata(false));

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

    /// <summary>当前状态，默认 <see cref="ElStepStatus.Wait"/>；显式设置后不会被 <see cref="ElSteps.Active"/> 覆盖。</summary>
    public ElStepStatus Status
    {
        get => (ElStepStatus)GetValue(StatusProperty);
        set => SetValue(StatusProperty, value);
    }

    /// <summary>是否由使用方显式设置了 <see cref="Status"/>（显式设置后 <see cref="ElSteps"/> 不再按 Active 覆盖）。</summary>
    internal bool IsStatusExplicit { get; private set; }

    private bool _applyingDerivedStatus;

    /// <summary>由 <see cref="ElSteps"/> 按 Active 推导状态，不标记为显式设置。</summary>
    /// <param name="status">推导出的状态。</param>
    internal void ApplyDerivedStatus(ElStepStatus status)
    {
        _applyingDerivedStatus = true;
        try
        {
            Status = status;
        }
        finally
        {
            _applyingDerivedStatus = false;
        }
    }

    private static void OnStatusChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var step = (ElStep)d;
        if (!step._applyingDerivedStatus)
        {
            step.IsStatusExplicit = true;
        }
    }

    /// <summary>自定义图标几何，默认 null。</summary>
    public Geometry? Icon
    {
        get => (Geometry?)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>是否设置了自定义图标几何，默认 false。</summary>
    public bool HasIcon
    {
        get => (bool)GetValue(HasIconProperty);
        set => SetValue(HasIconProperty, value);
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

    /// <summary>标题自定义模板，默认 null。</summary>
    public DataTemplate? TitleTemplate
    {
        get => (DataTemplate?)GetValue(TitleTemplateProperty);
        set => SetValue(TitleTemplateProperty, value);
    }

    /// <summary>描述自定义模板，默认 null。</summary>
    public DataTemplate? DescriptionTemplate
    {
        get => (DataTemplate?)GetValue(DescriptionTemplateProperty);
        set => SetValue(DescriptionTemplateProperty, value);
    }

    /// <summary>条目级自定义图标模板，默认 null。</summary>
    public DataTemplate? IconTemplate
    {
        get => (DataTemplate?)GetValue(IconTemplateProperty);
        set => SetValue(IconTemplateProperty, value);
    }

    /// <summary>实际生效的状态图标模板，默认 null。</summary>
    public DataTemplate? StatusIconTemplate
    {
        get => (DataTemplate?)GetValue(StatusIconTemplateProperty);
        set => SetValue(StatusIconTemplateProperty, value);
    }

    /// <summary>是否设置了标题模板，默认 false。</summary>
    public bool HasTitleTemplate
    {
        get => (bool)GetValue(HasTitleTemplateProperty);
        set => SetValue(HasTitleTemplateProperty, value);
    }

    /// <summary>是否设置了描述模板，默认 false。</summary>
    public bool HasDescriptionTemplate
    {
        get => (bool)GetValue(HasDescriptionTemplateProperty);
        set => SetValue(HasDescriptionTemplateProperty, value);
    }

    /// <summary>是否使用自定义图标模板，默认 false。</summary>
    public bool HasCustomIcon
    {
        get => (bool)GetValue(HasCustomIconProperty);
        set => SetValue(HasCustomIconProperty, value);
    }

    private static void OnTemplateOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var step = (ElStep)d;
        step.HasTitleTemplate = step.TitleTemplate is not null;
        step.HasDescriptionTemplate = step.DescriptionTemplate is not null;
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

    /// <summary>路由地址（路由集成用，选中时通过 <see cref="ElMenu.RouteSelected"/> 通知宿主导航），默认 null。</summary>
    public static readonly DependencyProperty RouteProperty = DependencyProperty.Register(
        nameof(Route), typeof(string), typeof(ElMenuItem), new FrameworkPropertyMetadata(null));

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

    /// <summary>路由地址，默认 null。</summary>
    public string? Route
    {
        get => (string?)GetValue(RouteProperty);
        set => SetValue(RouteProperty, value);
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

    /// <summary>条目名称（供 <c>SetActiveItem(name)</c> 定位），默认 null。</summary>
    public static readonly DependencyProperty NameProperty = DependencyProperty.Register(
        nameof(Name), typeof(string), typeof(ElCarouselItem), new FrameworkPropertyMetadata(null));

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

    /// <summary>条目名称，默认 null。</summary>
    public string? Name
    {
        get => (string?)GetValue(NameProperty);
        set => SetValue(NameProperty, value);
    }
}
