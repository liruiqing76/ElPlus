using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// Element Plus 风格标签页。用法：
/// <c>&lt;el:ElTabs SelectedName="a"&gt;&lt;el:ElTabPane Name="a" Header="用户"&gt;内容&lt;/el:ElTabPane&gt;…&lt;/el:ElTabs&gt;</c>。
/// <para>
/// 对应 Element Plus <c>el-tabs</c>：受控 / 非受控激活项（<see cref="SelectedName"/>）、禁用面板、
/// 默认与卡片风格（<see cref="Type"/>）、四个标签位置（<see cref="TabPosition"/>）与三档尺寸。
/// </para>
/// </summary>
[ContentProperty(nameof(Items))]
[TemplatePart(Name = PartHeaders, Type = typeof(ItemsControl))]
[TemplatePart(Name = PartContent, Type = typeof(ContentPresenter))]
[TemplatePart(Name = PartAddButton, Type = typeof(Button))]
public class ElTabs : Control
{
    /// <summary>标签头列表部件名。</summary>
    public const string PartHeaders = "PART_Headers";

    /// <summary>内容区部件名。</summary>
    public const string PartContent = "PART_Content";

    /// <summary>新增标签按钮部件名。</summary>
    public const string PartAddButton = "PART_AddButton";

    private static readonly DependencyPropertyKey ItemHeightPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ItemHeight), typeof(double), typeof(ElTabs), new FrameworkPropertyMetadata(40d));

    private static readonly DependencyPropertyKey ItemPaddingPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ItemPadding), typeof(Thickness), typeof(ElTabs), new FrameworkPropertyMetadata(new Thickness(16, 0, 16, 0)));

    private static readonly DependencyPropertyKey SelectedPanePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(SelectedPane), typeof(ElTabPane), typeof(ElTabs), new FrameworkPropertyMetadata(null));

    private static readonly DependencyPropertyKey CanAddPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(CanAdd), typeof(bool), typeof(ElTabs), new FrameworkPropertyMetadata(false));

    private static readonly DependencyPropertyKey CanClosePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(CanClose), typeof(bool), typeof(ElTabs), new FrameworkPropertyMetadata(false));

    private ItemsControl? _headers;
    private ContentPresenter? _content;
    private Button? _addButton;
    private ElTabPane? _observedPane;
    private bool _syncingSelection;

    static ElTabs()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElTabs), new FrameworkPropertyMetadata(typeof(ElTabs)));
    }

    /// <summary>初始化标签页并监听面板集合变化。</summary>
    public ElTabs()
    {
        Items = new ObservableCollection<ElTabPane>();
        Items.CollectionChanged += OnItemsChanged;
        Loaded += (_, _) => EnsureSelection();
        Unloaded += (_, _) => ObservePane(null);
    }

    /// <summary>标签面板集合。</summary>
    public ObservableCollection<ElTabPane> Items { get; }

    /// <summary>当前激活面板名称（双向绑定默认开启），默认 null。</summary>
    public static readonly DependencyProperty SelectedNameProperty = DependencyProperty.Register(
        nameof(SelectedName), typeof(string), typeof(ElTabs),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedNameChanged));

    /// <summary>标签页风格，默认 <see cref="ElTabsType.Default"/>。</summary>
    public static readonly DependencyProperty TypeProperty = DependencyProperty.Register(
        nameof(Type), typeof(ElTabsType), typeof(ElTabs), new FrameworkPropertyMetadata(ElTabsType.Default));

    /// <summary>标签位置，默认 <see cref="ElTabsPosition.Top"/>。</summary>
    public static readonly DependencyProperty TabPositionProperty = DependencyProperty.Register(
        nameof(TabPosition), typeof(ElTabsPosition), typeof(ElTabs), new FrameworkPropertyMetadata(ElTabsPosition.Top));

    /// <summary>是否可关闭标签（显示关闭按钮），默认 false。</summary>
    public static readonly DependencyProperty ClosableProperty = DependencyProperty.Register(
        nameof(Closable), typeof(bool), typeof(ElTabs),
        new FrameworkPropertyMetadata(false, OnClosableOptionChanged));

    /// <summary>是否可编辑（同时启用关闭与新增），默认 false。</summary>
    public static readonly DependencyProperty EditableProperty = DependencyProperty.Register(
        nameof(Editable), typeof(bool), typeof(ElTabs),
        new FrameworkPropertyMetadata(false, OnClosableOptionChanged));

    /// <summary>是否显示新增标签按钮，默认 false。</summary>
    public static readonly DependencyProperty AddableProperty = DependencyProperty.Register(
        nameof(Addable), typeof(bool), typeof(ElTabs),
        new FrameworkPropertyMetadata(false, OnClosableOptionChanged));

    /// <summary>标签头是否均匀拉伸占满可用宽度，默认 false。</summary>
    public static readonly DependencyProperty StretchProperty = DependencyProperty.Register(
        nameof(Stretch), typeof(bool), typeof(ElTabs), new FrameworkPropertyMetadata(false));

    /// <summary>切换标签前的拦截委托（新面板、当前面板），返回 false 取消切换；默认 null。</summary>
    public static readonly DependencyProperty BeforeLeaveProperty = DependencyProperty.Register(
        nameof(BeforeLeave), typeof(Func<ElTabPane, ElTabPane, bool>), typeof(ElTabs),
        new FrameworkPropertyMetadata(null));

    /// <summary>是否延迟渲染未访问过的面板内容（未访问面板的 <see cref="ElTabPane.HasLoaded"/> 保持 false），默认 false。</summary>
    public static readonly DependencyProperty LazyProperty = DependencyProperty.Register(
        nameof(Lazy), typeof(bool), typeof(ElTabs),
        new FrameworkPropertyMetadata(false, OnLazyChanged));

    /// <summary>标签标题模板（DataContext 为 <see cref="ElTabPane.Header"/>），默认 null。</summary>
    public static readonly DependencyProperty LabelTemplateProperty = DependencyProperty.Register(
        nameof(LabelTemplate), typeof(DataTemplate), typeof(ElTabs), new FrameworkPropertyMetadata(null));

    /// <summary>当前是否可新增标签（只读），默认 false。</summary>
    public static readonly DependencyProperty CanAddProperty = CanAddPropertyKey.DependencyProperty;

    /// <summary>当前是否可关闭标签（只读），默认 false。</summary>
    public static readonly DependencyProperty CanCloseProperty = CanClosePropertyKey.DependencyProperty;

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElTabs), OnSizeChanged);

    /// <summary>标签项高度（只读，按尺寸档位换算），默认 40。</summary>
    public static readonly DependencyProperty ItemHeightProperty = ItemHeightPropertyKey.DependencyProperty;

    /// <summary>标签项内边距（只读，按尺寸档位换算）。</summary>
    public static readonly DependencyProperty ItemPaddingProperty = ItemPaddingPropertyKey.DependencyProperty;

    /// <summary>当前激活面板（只读），默认 null。</summary>
    public static readonly DependencyProperty SelectedPaneProperty = SelectedPanePropertyKey.DependencyProperty;

    /// <summary>当前激活面板名称，默认 null。</summary>
    public string? SelectedName
    {
        get => (string?)GetValue(SelectedNameProperty);
        set => SetValue(SelectedNameProperty, value);
    }

    /// <summary>标签页风格，默认 <see cref="ElTabsType.Default"/>。</summary>
    public ElTabsType Type
    {
        get => (ElTabsType)GetValue(TypeProperty);
        set => SetValue(TypeProperty, value);
    }

    /// <summary>标签位置，默认 <see cref="ElTabsPosition.Top"/>。</summary>
    public ElTabsPosition TabPosition
    {
        get => (ElTabsPosition)GetValue(TabPositionProperty);
        set => SetValue(TabPositionProperty, value);
    }

    /// <summary>是否可关闭标签，默认 false。</summary>
    public bool Closable
    {
        get => (bool)GetValue(ClosableProperty);
        set => SetValue(ClosableProperty, value);
    }

    /// <summary>是否可编辑（关闭 + 新增），默认 false。</summary>
    public bool Editable
    {
        get => (bool)GetValue(EditableProperty);
        set => SetValue(EditableProperty, value);
    }

    /// <summary>是否显示新增按钮，默认 false。</summary>
    public bool Addable
    {
        get => (bool)GetValue(AddableProperty);
        set => SetValue(AddableProperty, value);
    }

    /// <summary>标签头是否均匀拉伸，默认 false。</summary>
    public bool Stretch
    {
        get => (bool)GetValue(StretchProperty);
        set => SetValue(StretchProperty, value);
    }

    /// <summary>切换标签前的拦截委托，默认 null。</summary>
    public Func<ElTabPane, ElTabPane, bool>? BeforeLeave
    {
        get => (Func<ElTabPane, ElTabPane, bool>?)GetValue(BeforeLeaveProperty);
        set => SetValue(BeforeLeaveProperty, value);
    }

    /// <summary>是否延迟渲染未访问过的面板内容，默认 false。</summary>
    public bool Lazy
    {
        get => (bool)GetValue(LazyProperty);
        set => SetValue(LazyProperty, value);
    }

    /// <summary>标签标题模板，默认 null。</summary>
    public DataTemplate? LabelTemplate
    {
        get => (DataTemplate?)GetValue(LabelTemplateProperty);
        set => SetValue(LabelTemplateProperty, value);
    }

    /// <summary>当前是否可新增标签（只读）。</summary>
    public bool CanAdd => (bool)GetValue(CanAddProperty);

    /// <summary>当前是否可关闭标签（只读）。</summary>
    public bool CanClose => (bool)GetValue(CanCloseProperty);

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域。</summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <summary>标签项高度（只读）。</summary>
    public double ItemHeight => (double)GetValue(ItemHeightProperty);

    /// <summary>标签项内边距（只读）。</summary>
    public Thickness ItemPadding => (Thickness)GetValue(ItemPaddingProperty);

    /// <summary>当前激活面板（只读）。</summary>
    public ElTabPane? SelectedPane => (ElTabPane?)GetValue(SelectedPaneProperty);

    /// <summary>激活面板变化时触发。</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>激活面板切换时触发（包含切换前后的面板名称，被 <see cref="BeforeLeave"/> 取消时不触发）。</summary>
    public event EventHandler<ElTabChangeEventArgs>? TabChange;

    /// <summary>点击标签头时触发。</summary>
    public event EventHandler<ElTabPane>? TabClick;

    /// <summary>关闭标签后触发。</summary>
    public event EventHandler<ElTabPane>? TabRemove;

    /// <summary>新增标签后触发。</summary>
    public event EventHandler<ElTabPane>? TabAdd;

    /// <inheritdoc />
    protected override System.Windows.Automation.Peers.AutomationPeer OnCreateAutomationPeer() =>
        new ElTabsAutomationPeer(this);

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_headers is not null)
        {
            _headers.PreviewMouseLeftButtonDown -= OnHeadersMouseDown;
        }

        if (_addButton is not null)
        {
            _addButton.Click -= OnAddButtonClick;
        }

        base.OnApplyTemplate();

        _headers = GetTemplateChild(PartHeaders) as ItemsControl;
        _content = GetTemplateChild(PartContent) as ContentPresenter;
        _addButton = GetTemplateChild(PartAddButton) as Button;
        if (_headers is not null)
        {
            _headers.ItemsSource = Items;
            _headers.PreviewMouseLeftButtonDown += OnHeadersMouseDown;
        }

        if (_addButton is not null)
        {
            _addButton.Click += OnAddButtonClick;
        }

        UpdateItemHeight();
        EnsureSelection();
        UpdateContent();
    }

    /// <summary>激活指定面板（禁用面板会被忽略，<see cref="BeforeLeave"/> 返回 false 时取消）。</summary>
    /// <param name="pane">目标面板。</param>
    public void SelectPane(ElTabPane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        if (pane.IsDisabled || !Items.Contains(pane))
        {
            return;
        }

        SelectPaneCore(pane, syncSelectedName: true);
    }

    /// <summary>新增一个标签面板（使用自动生成的唯一名称并选中），返回新建的面板。</summary>
    /// <returns>新建的面板。</returns>
    public ElTabPane AddPane()
    {
        var index = Items.Count + 1;
        var name = $"tab-{index}";
        while (Items.Any(p => string.Equals(p.Name, name, StringComparison.Ordinal)))
        {
            index++;
            name = $"tab-{index}";
        }

        var pane = new ElTabPane { Name = name, Header = ElLocale.For(this).TabsNewTab };
        Items.Add(pane);
        SelectPane(pane);
        TabAdd?.Invoke(this, pane);
        return pane;
    }

    /// <summary>关闭并移除指定面板（自动切换到剩余可用面板）。</summary>
    /// <param name="pane">目标面板。</param>
    /// <returns>是否移除成功。</returns>
    public bool ClosePane(ElTabPane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        if (!Items.Contains(pane))
        {
            return false;
        }

        Items.Remove(pane);
        TabRemove?.Invoke(this, pane);
        return true;
    }

    private bool SelectPaneCore(ElTabPane pane, bool syncSelectedName)
    {
        var previous = SelectedPane;
        if (ReferenceEquals(previous, pane))
        {
            pane.HasLoaded = true;
            UpdateContent();
            return true;
        }

        if (previous is not null && BeforeLeave is not null && !BeforeLeave(pane, previous))
        {
            return false;
        }

        foreach (var item in Items)
        {
            item.IsSelected = ReferenceEquals(item, pane);
        }

        pane.HasLoaded = true;
        SetValue(SelectedPanePropertyKey, pane);
        if (syncSelectedName)
        {
            _syncingSelection = true;
            try
            {
                SetCurrentValue(SelectedNameProperty, pane.Name);
            }
            finally
            {
                _syncingSelection = false;
            }
        }

        UpdateContent();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
        TabChange?.Invoke(this, new ElTabChangeEventArgs(previous?.Name, pane.Name));
        return true;
    }

    private void EnsureSelection()
    {
        if (SelectedPane is not null && Items.Contains(SelectedPane))
        {
            UpdateContent();
            return;
        }

        var named = string.IsNullOrEmpty(SelectedName)
            ? null
            : Items.FirstOrDefault(p => !p.IsDisabled && string.Equals(p.Name, SelectedName, StringComparison.Ordinal));
        if (named is null
            && !string.IsNullOrEmpty(SelectedName)
            && !IsLoaded
            && !Items.Any(p => string.Equals(p.Name, SelectedName, StringComparison.Ordinal)))
        {
            // 初始 SelectedName 可能先于面板节点设置，等待后续节点加入后再匹配
            UpdateContent();
            return;
        }

        var target = named ?? Items.FirstOrDefault(p => !p.IsDisabled);
        if (target is not null)
        {
            SelectPaneCore(target, syncSelectedName: true);
        }
        else
        {
            UpdateContent();
        }
    }

    private void UpdateContent()
    {
        var pane = SelectedPane;
        ObservePane(pane);
        if (!Lazy)
        {
            foreach (var item in Items)
            {
                item.HasLoaded = true;
            }
        }

        if (_content is not null)
        {
            _content.Content = pane is null || (Lazy && !pane.HasLoaded) ? null : pane.Content;
        }
    }

    private void ObservePane(ElTabPane? pane)
    {
        if (ReferenceEquals(_observedPane, pane))
        {
            return;
        }

        if (_observedPane is not null)
        {
            _observedPane.ContentChanged -= OnSelectedPaneContentChanged;
        }

        _observedPane = pane;
        if (_observedPane is not null)
        {
            _observedPane.ContentChanged += OnSelectedPaneContentChanged;
        }
    }

    private void OnSelectedPaneContentChanged(object? sender, EventArgs e) => UpdateContent();

    private void SyncSelectedNameToSelection()
    {
        if (_syncingSelection)
        {
            return;
        }

        _syncingSelection = true;
        try
        {
            SetCurrentValue(SelectedNameProperty, SelectedPane?.Name);
        }
        finally
        {
            _syncingSelection = false;
        }
    }

    private void UpdateItemHeight()
    {
        var size = ElSizeScope.GetEffectiveSize(this);
        var key = size switch
        {
            ElSize.Small => "ElTabsItemHeightSmall",
            ElSize.Large => "ElTabsItemHeightLarge",
            _ => "ElTabsItemHeightDefault",
        };
        var paddingKey = size switch
        {
            ElSize.Small => "ElTabsItemPaddingSmall",
            ElSize.Large => "ElTabsItemPaddingLarge",
            _ => "ElTabsItemPaddingDefault",
        };
        SetValue(ItemHeightPropertyKey, TryFindResource(key) is double value ? value : 40d);
        SetValue(ItemPaddingPropertyKey, TryFindResource(paddingKey) is Thickness padding ? padding : new Thickness(16, 0, 16, 0));
    }

    private void OnAddButtonClick(object sender, RoutedEventArgs e) => AddPane();

    private void OnHeadersMouseDown(object sender, MouseButtonEventArgs e)
    {
        var node = e.OriginalSource as DependencyObject;
        while (node is not null)
        {
            if (node is FrameworkElement element)
            {
                if (element.Name == "TabClose")
                {
                    if (element.DataContext is ElTabPane closePane)
                    {
                        ClosePane(closePane);
                        e.Handled = true;
                    }

                    return;
                }

                if (element.Name == "TabHeader")
                {
                    if (element.DataContext is ElTabPane pane && !pane.IsDisabled)
                    {
                        TabClick?.Invoke(this, pane);
                        SelectPane(pane);
                        e.Handled = true;
                    }

                    return;
                }

                if (element is ContentPresenter && element.DataContext is ElTabPane)
                {
                    return;
                }
            }

            node = VisualTreeHelper.GetParent(node);
        }
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        EnsureSelection();
    }

    private static void OnSelectedNameChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var tabs = (ElTabs)d;
        if (tabs._syncingSelection)
        {
            return;
        }

        var name = e.NewValue as string;
        var pane = string.IsNullOrEmpty(name)
            ? null
            : tabs.Items.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.Ordinal));
        if (pane is null)
        {
            return;
        }

        if (pane.IsDisabled)
        {
            tabs.SyncSelectedNameToSelection();
            return;
        }

        if (!tabs.SelectPaneCore(pane, syncSelectedName: false) && tabs.SelectedPane is not null)
        {
            tabs.SyncSelectedNameToSelection();
        }
    }

    private static void OnLazyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElTabs)d).UpdateContent();

    private static void OnSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElTabs)d).UpdateItemHeight();

    private static void OnClosableOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var tabs = (ElTabs)d;
        tabs.SetValue(CanAddPropertyKey, tabs.Addable || tabs.Editable);
        tabs.SetValue(CanClosePropertyKey, tabs.Closable || tabs.Editable);
    }
}
