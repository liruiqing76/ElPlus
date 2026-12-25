using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// Element Plus 风格菜单。用法：
/// <c>&lt;el:ElMenu Mode="Vertical" SelectedName="home"&gt;&lt;el:ElMenuItem Name="home" Title="首页" /&gt;&lt;el:ElSubMenu Title="系统"&gt;…&lt;/el:ElSubMenu&gt;&lt;/el:ElMenu&gt;</c>。
/// <para>
/// 对应 Element Plus <c>el-menu</c>：垂直 / 水平模式（<see cref="Mode"/>）、折叠（<see cref="Collapse"/>）、
/// 子菜单内联展开或浮层弹出（水平与折叠模式经 <see cref="OverlayManager"/> 弹出）、
/// 受控 / 非受控选中项（<see cref="SelectedName"/>）与手风琴（<see cref="UniqueOpened"/>）。
/// </para>
/// </summary>
public class ElMenu : ItemsControl
{
    /// <summary>溢出折叠按钮部件名。</summary>
    public const string PartOverflowButton = "PART_OverflowButton";

    private static readonly DependencyPropertyKey ItemHeightPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ItemHeight), typeof(double), typeof(ElMenu), new FrameworkPropertyMetadata(44d));

    private static readonly DependencyPropertyKey ItemPaddingPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ItemPadding), typeof(Thickness), typeof(ElMenu), new FrameworkPropertyMetadata(new Thickness(16, 0, 16, 0)));

    private readonly List<PopupEntry> _popups = new();
    private readonly HashSet<ElSubMenu> _observedSubMenus = new();
    private OverlayHandle? _overflowHandle;
    private bool _syncingSelection;
    private Button? _overflowButton;
    private List<object> _overflowItems = new();
    private bool _ellipsisUpdating;
    private double _lastEllipsisWidth = double.NaN;
    private bool _loadedApplied;

    private sealed class PopupEntry
    {
        public PopupEntry(ElSubMenu subMenu, OverlayHandle handle)
        {
            SubMenu = subMenu;
            Handle = handle;
        }

        public ElSubMenu SubMenu { get; }

        public OverlayHandle Handle { get; }
    }

    static ElMenu()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElMenu), new FrameworkPropertyMetadata(typeof(ElMenu)));
    }

    /// <summary>初始化菜单并监听加载与布局事件（应用默认展开项、水平省略布局）。</summary>
    public ElMenu()
    {
        UpdateMetrics();
        Unloaded += (_, _) => CloseAllPopups();
        Loaded += (_, _) =>
        {
            _loadedApplied = true;
            ApplyDefaultOpeneds();
            ApplySelectedName();
            UpdateEllipsis();
        };
        LayoutUpdated += (_, _) =>
        {
            if (!Ellipsis || _ellipsisUpdating)
            {
                return;
            }

            var width = ActualWidth;
            if (double.IsNaN(width) || Math.Abs(width - _lastEllipsisWidth) < 0.5d)
            {
                return;
            }

            _lastEllipsisWidth = width;
            UpdateEllipsis();
        };
    }

    /// <summary>菜单模式，默认 <see cref="ElMenuMode.Vertical"/>。</summary>
    public static readonly DependencyProperty ModeProperty = DependencyProperty.Register(
        nameof(Mode), typeof(ElMenuMode), typeof(ElMenu),
        new FrameworkPropertyMetadata(ElMenuMode.Vertical, OnEllipsisOptionChanged));

    /// <summary>是否折叠（仅垂直模式有效，折叠后子菜单以浮层弹出），默认 false。</summary>
    public static readonly DependencyProperty CollapseProperty = DependencyProperty.Register(
        nameof(Collapse), typeof(bool), typeof(ElMenu), new FrameworkPropertyMetadata(false));

    /// <summary>当前选中菜单项名称（双向绑定默认开启），默认 null。</summary>
    public static readonly DependencyProperty SelectedNameProperty = DependencyProperty.Register(
        nameof(SelectedName), typeof(string), typeof(ElMenu),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedNameChanged));

    /// <summary>是否手风琴模式（同级只展开一个子菜单），默认 false。</summary>
    public static readonly DependencyProperty UniqueOpenedProperty = DependencyProperty.Register(
        nameof(UniqueOpened), typeof(bool), typeof(ElMenu), new FrameworkPropertyMetadata(false));

    /// <summary>默认展开的子菜单名称集合，默认 null。</summary>
    public static readonly DependencyProperty DefaultOpenedsProperty = DependencyProperty.Register(
        nameof(DefaultOpeneds), typeof(IEnumerable<string>), typeof(ElMenu),
        new FrameworkPropertyMetadata(null, OnDefaultOpenedsChanged));

    /// <summary>水平模式下是否将超出宽度的菜单折叠到更多菜单，默认 false。</summary>
    public static readonly DependencyProperty EllipsisProperty = DependencyProperty.Register(
        nameof(Ellipsis), typeof(bool), typeof(ElMenu),
        new FrameworkPropertyMetadata(false, OnEllipsisOptionChanged));

    /// <summary>子菜单浮层点击外部是否关闭，默认 true。</summary>
    public static readonly DependencyProperty CloseOnClickOutsideProperty = DependencyProperty.Register(
        nameof(CloseOnClickOutside), typeof(bool), typeof(ElMenu), new FrameworkPropertyMetadata(true));

    /// <summary>子菜单浮层相对触发元素的偏移（DIP），默认 0。</summary>
    public static readonly DependencyProperty PopperOffsetProperty = DependencyProperty.Register(
        nameof(PopperOffset), typeof(double), typeof(ElMenu), new FrameworkPropertyMetadata(0d));

    /// <summary>是否启用折叠过渡动画，默认 true（WPF 端当前无过渡动画，用于开关透传 / 兼容）。</summary>
    public static readonly DependencyProperty CollapseTransitionProperty = DependencyProperty.Register(
        nameof(CollapseTransition), typeof(bool), typeof(ElMenu), new FrameworkPropertyMetadata(true));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElMenu), OnSizeChanged);

    /// <summary>菜单项高度（只读，按尺寸档位换算），默认 44。</summary>
    public static readonly DependencyProperty ItemHeightProperty = ItemHeightPropertyKey.DependencyProperty;

    /// <summary>菜单项内边距（只读，按尺寸档位换算）。</summary>
    public static readonly DependencyProperty ItemPaddingProperty = ItemPaddingPropertyKey.DependencyProperty;

    /// <summary>菜单项高度继承附加属性，默认 0（由 <see cref="ElMenu"/> 运行时按尺寸档位写入并沿可视树继承，浮层内节点模板同样可读取）。</summary>
    public static readonly DependencyProperty MenuItemHeightProperty = DependencyProperty.RegisterAttached(
        "MenuItemHeight", typeof(double), typeof(ElMenu),
        new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>菜单项内边距继承附加属性，默认空 <see cref="Thickness"/>（由 <see cref="ElMenu"/> 运行时写入并沿可视树继承，浮层内节点模板同样可读取）。</summary>
    public static readonly DependencyProperty MenuItemPaddingProperty = DependencyProperty.RegisterAttached(
        "MenuItemPadding", typeof(Thickness), typeof(ElMenu),
        new FrameworkPropertyMetadata(default(Thickness), FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>菜单模式，默认 <see cref="ElMenuMode.Vertical"/>。</summary>
    public ElMenuMode Mode
    {
        get => (ElMenuMode)GetValue(ModeProperty);
        set => SetValue(ModeProperty, value);
    }

    /// <summary>是否折叠，默认 false。</summary>
    public bool Collapse
    {
        get => (bool)GetValue(CollapseProperty);
        set => SetValue(CollapseProperty, value);
    }

    /// <summary>当前选中菜单项名称，默认 null。</summary>
    public string? SelectedName
    {
        get => (string?)GetValue(SelectedNameProperty);
        set => SetValue(SelectedNameProperty, value);
    }

    /// <summary>是否手风琴模式，默认 false。</summary>
    public bool UniqueOpened
    {
        get => (bool)GetValue(UniqueOpenedProperty);
        set => SetValue(UniqueOpenedProperty, value);
    }

    /// <summary>默认展开的子菜单名称集合，默认 null。</summary>
    public IEnumerable<string>? DefaultOpeneds
    {
        get => (IEnumerable<string>?)GetValue(DefaultOpenedsProperty);
        set => SetValue(DefaultOpenedsProperty, value);
    }

    /// <summary>水平模式下是否将超出宽度的菜单折叠到更多菜单，默认 false。</summary>
    public bool Ellipsis
    {
        get => (bool)GetValue(EllipsisProperty);
        set => SetValue(EllipsisProperty, value);
    }

    /// <summary>子菜单浮层点击外部是否关闭，默认 true。</summary>
    public bool CloseOnClickOutside
    {
        get => (bool)GetValue(CloseOnClickOutsideProperty);
        set => SetValue(CloseOnClickOutsideProperty, value);
    }

    /// <summary>子菜单浮层相对触发元素的偏移（DIP），默认 0。</summary>
    public double PopperOffset
    {
        get => (double)GetValue(PopperOffsetProperty);
        set => SetValue(PopperOffsetProperty, value);
    }

    /// <summary>是否启用折叠过渡动画，默认 true。</summary>
    public bool CollapseTransition
    {
        get => (bool)GetValue(CollapseTransitionProperty);
        set => SetValue(CollapseTransitionProperty, value);
    }

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域。</summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <summary>菜单项高度（只读）。</summary>
    public double ItemHeight => (double)GetValue(ItemHeightProperty);

    /// <summary>菜单项内边距（只读）。</summary>
    public Thickness ItemPadding => (Thickness)GetValue(ItemPaddingProperty);

    /// <summary>读取元素继承到的菜单项高度（供节点模板使用）。</summary>
    /// <param name="element">目标元素。</param>
    /// <returns>菜单项高度；未在菜单体系内时返回默认 0。</returns>
    public static double GetMenuItemHeight(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(MenuItemHeightProperty);
    }

    /// <summary>设置元素的菜单项高度继承附加属性。</summary>
    /// <param name="element">目标元素。</param>
    /// <param name="value">菜单项高度。</param>
    public static void SetMenuItemHeight(DependencyObject element, double value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(MenuItemHeightProperty, value);
    }

    /// <summary>读取元素继承到的菜单项内边距（供节点模板使用）。</summary>
    /// <param name="element">目标元素。</param>
    /// <returns>菜单项内边距；未在菜单体系内时返回空 <see cref="Thickness"/>。</returns>
    public static Thickness GetMenuItemPadding(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (Thickness)element.GetValue(MenuItemPaddingProperty);
    }

    /// <summary>设置元素的菜单项内边距继承附加属性。</summary>
    /// <param name="element">目标元素。</param>
    /// <param name="value">菜单项内边距。</param>
    public static void SetMenuItemPadding(DependencyObject element, Thickness value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(MenuItemPaddingProperty, value);
    }

    /// <summary>选中菜单项变化时触发。</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>选中的菜单项配置了 <see cref="ElMenuItem.Route"/> 时触发，供宿主执行导航。</summary>
    public event EventHandler<ElMenuItem>? RouteSelected;

    /// <inheritdoc />
    protected override System.Windows.Automation.Peers.AutomationPeer OnCreateAutomationPeer() =>
        new ElMenuAutomationPeer(this);

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_overflowButton is not null)
        {
            _overflowButton.Click -= OnOverflowButtonClick;
        }

        base.OnApplyTemplate();
        _overflowButton = GetTemplateChild(PartOverflowButton) as Button;
        if (_overflowButton is not null)
        {
            _overflowButton.Click += OnOverflowButtonClick;
        }

        UpdateMetrics();
        UpdateEllipsis();
        ApplySelectedName();
    }

    /// <inheritdoc />
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        ObserveSubMenus(Items);
        if (_loadedApplied)
        {
            ApplyDefaultOpeneds();
        }

        ApplySelectedName();
    }

    private void ObserveSubMenus(System.Collections.IEnumerable items)
    {
        foreach (var entry in items)
        {
            if (entry is not ElSubMenu subMenu)
            {
                continue;
            }

            if (_observedSubMenus.Add(subMenu))
            {
                subMenu.Children.CollectionChanged += OnSubMenuChildrenChanged;
            }

            ObserveSubMenus(subMenu.Children);
        }
    }

    private void OnSubMenuChildrenChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        ObserveSubMenus(Items);
        if (_loadedApplied)
        {
            ApplyDefaultOpeneds();
        }

        ApplySelectedName();
    }

    /// <summary>按路由地址选中匹配的菜单项。</summary>
    /// <param name="route">路由地址。</param>
    /// <returns>是否找到并选中。</returns>
    public bool SelectByRoute(string? route)
    {
        if (string.IsNullOrEmpty(route))
        {
            return false;
        }

        var item = FindItemByRoute(Items, route);
        if (item is null)
        {
            return false;
        }

        SelectItem(item);
        return true;
    }

    private static ElMenuItem? FindItemByRoute(System.Collections.IEnumerable items, string route)
    {
        foreach (var entry in items)
        {
            if (entry is ElMenuItem item && string.Equals(item.Route, route, StringComparison.Ordinal))
            {
                return item;
            }

            if (entry is ElSubMenu subMenu)
            {
                var found = FindItemByRoute(subMenu.Children, route);
                if (found is not null)
                {
                    return found;
                }
            }
        }

        return null;
    }

    /// <summary>选中指定菜单项（禁用项会被忽略）。</summary>
    /// <param name="item">目标菜单项。</param>
    public void SelectItem(ElMenuItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.IsDisabled)
        {
            return;
        }

        SelectItemCore(item, syncSelectedName: true);
    }

    private void SelectItemCore(ElMenuItem item, bool syncSelectedName)
    {
        ClearSelection(Items);
        item.IsSelected = true;
        if (syncSelectedName)
        {
            _syncingSelection = true;
            try
            {
                SetCurrentValue(SelectedNameProperty, item.Name);
            }
            finally
            {
                _syncingSelection = false;
            }
        }

        SelectionChanged?.Invoke(this, EventArgs.Empty);
        if (!string.IsNullOrEmpty(item.Route))
        {
            RouteSelected?.Invoke(this, item);
        }
    }

    private void ApplyDefaultOpeneds()
    {
        var opened = DefaultOpeneds?.Where(n => !string.IsNullOrEmpty(n)).ToHashSet(StringComparer.Ordinal);
        if (opened is null || opened.Count == 0)
        {
            return;
        }

        ApplyDefaultOpenedsCore(Items, opened);
    }

    private static void ApplyDefaultOpenedsCore(System.Collections.IEnumerable items, HashSet<string> opened)
    {
        foreach (var entry in items)
        {
            if (entry is not ElSubMenu subMenu)
            {
                continue;
            }

            if (subMenu.Name is not null && opened.Contains(subMenu.Name))
            {
                subMenu.IsExpanded = true;
            }

            ApplyDefaultOpenedsCore(subMenu.Children, opened);
        }
    }

    private void OnOverflowButtonClick(object sender, RoutedEventArgs e)
    {
        if (_overflowItems.Count == 0)
        {
            return;
        }

        CloseOverflow();
        if (_overflowButton is null)
        {
            return;
        }

        var list = new ItemsControl
        {
            ItemsSource = _overflowItems.ToList(),
            ItemTemplate = ItemTemplate,
            Focusable = false,
        };
        HookPopupList(list, owner: null);
        _overflowHandle = ShowPopupSurface(_overflowButton, list, OverlayPlacement.BottomStart);
    }

    private void HookPopupList(ItemsControl list, ElSubMenu? owner)
    {
        list.PreviewMouseLeftButtonDown += (_, e) =>
        {
            var node = e.OriginalSource as DependencyObject;
            while (node is not null)
            {
                if (node is FrameworkElement element && element.Name == "MenuRow")
                {
                    if (element.DataContext is ElMenuItem item && !item.IsDisabled)
                    {
                        SelectItem(item);
                        CloseAllPopups();
                        CloseOverflow();
                        e.Handled = true;
                    }
                    else if (element.DataContext is ElSubMenu nested && !nested.IsDisabled)
                    {
                        CloseOverflow();
                        OpenPopupCore(nested, element, owner);
                        e.Handled = true;
                    }

                    return;
                }

                node = VisualTreeHelper.GetParent(node);
            }
        };
    }

    private OverlayHandle ShowPopupSurface(FrameworkElement anchor, FrameworkElement content, OverlayPlacement placement)
    {
        if (Window.GetWindow(anchor) is null)
        {
            anchor = this;
        }

        // 浮层不在 ElMenu 可视树内，显式写入继承附加属性，保证节点模板取到当前菜单项高度 / 内边距
        SetMenuItemHeight(content, ItemHeight);
        SetMenuItemPadding(content, ItemPadding);
        var surface = new Border
        {
            Child = content,
            MinWidth = ReadDoubleToken("ElMenuPopupMinWidth", 180d),
            Padding = ReadThicknessToken("ElMenuPopupPadding", new Thickness(4)),
            BorderThickness = ReadThicknessToken("ElMenuPopupBorderWidth", new Thickness(1)),
            CornerRadius = ReadCornerRadiusToken("ElMenuPopupRadius", new CornerRadius(4)),
        };
        SetMenuItemHeight(surface, ItemHeight);
        SetMenuItemPadding(surface, ItemPadding);
        surface.SetResourceReference(Border.BackgroundProperty, "ElBrushBgBase");
        surface.SetResourceReference(Border.BorderBrushProperty, "ElBrushBorderLight");

        var options = new OverlayOptions
        {
            Placement = placement,
            Offset = PopperOffset,
            Padding = 0,
            Modal = false,
            DismissOnClickOutside = CloseOnClickOutside,
            DismissOnEscape = true,
        };
        return OverlayManager.Show(anchor, surface, options);
    }

    private void UpdateEllipsis()
    {
        if (_overflowButton is null)
        {
            return;
        }

        if (!Ellipsis || Mode != ElMenuMode.Horizontal)
        {
            RestoreOverflowContainers();
            _overflowItems = new List<object>();
            _overflowButton.Visibility = Visibility.Collapsed;
            _lastEllipsisWidth = double.NaN;
            return;
        }

        if (_ellipsisUpdating)
        {
            return;
        }

        _ellipsisUpdating = true;
        try
        {
            var available = ActualWidth;
            if (double.IsNaN(available) || available <= 0d)
            {
                return;
            }

            RestoreOverflowContainers();
            var overflowWidth = _overflowButton.ActualWidth > 0d ? _overflowButton.ActualWidth : ItemHeight;
            var items = Items.Cast<object>().ToList();
            var hidden = new List<object>();
            var used = 0d;
            for (var i = 0; i < items.Count; i++)
            {
                var container = ItemContainerGenerator.ContainerFromIndex(i) as FrameworkElement;
                if (container is null)
                {
                    continue;
                }

                container.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                var width = container.DesiredSize.Width;
                if (used + width > available - overflowWidth + 0.5d)
                {
                    hidden.Add(items[i]);
                }
                else
                {
                    used += width;
                }
            }

            for (var i = 0; i < items.Count; i++)
            {
                if (!hidden.Contains(items[i]))
                {
                    continue;
                }

                if (ItemContainerGenerator.ContainerFromIndex(i) is UIElement container)
                {
                    container.Visibility = Visibility.Collapsed;
                }
            }

            _overflowItems = hidden;
            _overflowButton.Visibility = hidden.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        finally
        {
            _ellipsisUpdating = false;
        }
    }

    private void RestoreOverflowContainers()
    {
        for (var i = 0; i < Items.Count; i++)
        {
            if (ItemContainerGenerator.ContainerFromIndex(i) is UIElement container && container.Visibility != Visibility.Visible)
            {
                container.Visibility = Visibility.Visible;
            }
        }
    }

    private static void OnDefaultOpenedsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElMenu)d).ApplyDefaultOpeneds();

    private static void OnEllipsisOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElMenu)d).UpdateEllipsis();

    private static void ClearSelection(System.Collections.IEnumerable items)
    {
        foreach (var entry in items)
        {
            if (entry is ElMenuItem menuItem)
            {
                menuItem.IsSelected = false;
            }
            else if (entry is ElSubMenu subMenu)
            {
                ClearSelection(subMenu.Children);
            }
        }
    }

    /// <summary>在整棵树中按名称查找菜单项（深度优先）。</summary>
    /// <param name="name">菜单项名称。</param>
    public ElMenuItem? FindItem(string? name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return null;
        }

        return FindItemCore(Items, name);
    }

    private static ElMenuItem? FindItemCore(System.Collections.IEnumerable items, string name)
    {
        foreach (var entry in items)
        {
            if (entry is ElMenuItem item && string.Equals(item.Name, name, StringComparison.Ordinal))
            {
                return item;
            }

            if (entry is ElSubMenu subMenu)
            {
                var found = FindItemCore(subMenu.Children, name);
                if (found is not null)
                {
                    return found;
                }
            }
        }

        return null;
    }

    /// <summary>切换子菜单的内联展开状态（手风琴模式下会折叠同级其它子菜单）。</summary>
    /// <param name="subMenu">目标子菜单。</param>
    public void ToggleSubMenu(ElSubMenu subMenu)
    {
        ArgumentNullException.ThrowIfNull(subMenu);
        if (subMenu.IsDisabled)
        {
            return;
        }

        var opening = !subMenu.IsExpanded;
        if (opening && UniqueOpened)
        {
            CollapseSiblings(Items, subMenu);
        }

        subMenu.IsExpanded = opening;
    }

    /// <inheritdoc />
    private bool _previewDownHandled;

    /// <inheritdoc />
    protected override void OnPreviewMouseDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseDown(e);
        if (e.ChangedButton != MouseButton.Left)
        {
            return;
        }

        _previewDownHandled = true;
        HandleMenuPointerDown(e);
    }

    /// <inheritdoc />
    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonDown(e);
        if (_previewDownHandled)
        {
            _previewDownHandled = false;
            return;
        }

        HandleMenuPointerDown(e);
    }

    private void HandleMenuPointerDown(MouseButtonEventArgs e)
    {
        if (e.Handled)
        {
            return;
        }

        var node = e.OriginalSource as DependencyObject;
        while (node is not null)
        {
            if (node is FrameworkElement element && element.Name == "MenuRow")
            {
                switch (element.DataContext)
                {
                    case ElMenuItem item:
                        if (!item.IsDisabled)
                        {
                            SelectItem(item);
                            e.Handled = true;
                        }

                        return;
                    case ElSubMenu subMenu:
                        if (!subMenu.IsDisabled)
                        {
                            HandleSubMenuClick(subMenu, element);
                            e.Handled = true;
                        }

                        return;
                }
            }

            node = VisualTreeHelper.GetParent(node);
        }
    }

    private void HandleSubMenuClick(ElSubMenu subMenu, FrameworkElement anchor)
    {
        if (Mode == ElMenuMode.Horizontal || Collapse)
        {
            OpenPopup(subMenu, anchor);
            return;
        }

        ToggleSubMenu(subMenu);
    }

    private static void CollapseSiblings(System.Collections.IEnumerable items, ElSubMenu target)
    {
        foreach (var entry in items)
        {
            if (entry is ElSubMenu subMenu && !ReferenceEquals(subMenu, target))
            {
                subMenu.IsExpanded = false;
            }
        }
    }

    internal void OpenPopup(ElSubMenu subMenu, FrameworkElement anchor) => OpenPopupCore(subMenu, anchor, owner: null);

    private void OpenPopupCore(ElSubMenu subMenu, FrameworkElement anchor, ElSubMenu? owner)
    {
        // 再次点击已打开的子菜单：关闭它及其所有后代弹层
        var existingIndex = _popups.FindIndex(entry => ReferenceEquals(entry.SubMenu, subMenu));
        if (existingIndex >= 0)
        {
            ClosePopupsFrom(existingIndex);
            return;
        }

        if (owner is not null)
        {
            var ownerIndex = _popups.FindIndex(entry => ReferenceEquals(entry.SubMenu, owner));
            if (ownerIndex >= 0)
            {
                ClosePopupsFrom(ownerIndex + 1);
            }
            else
            {
                CloseAllPopups();
            }
        }
        else
        {
            CloseAllPopups();
        }

        var list = new ItemsControl
        {
            ItemsSource = subMenu.Children,
            ItemTemplate = ItemTemplate,
            Focusable = false,
        };
        HookPopupList(list, subMenu);

        var placement = owner is not null || Mode != ElMenuMode.Horizontal
            ? OverlayPlacement.RightStart
            : OverlayPlacement.BottomStart;
        var handle = ShowPopupSurface(anchor, list, placement);
        var entry = new PopupEntry(subMenu, handle);
        _popups.Add(entry);
        handle.Closed += (_, _) => _popups.Remove(entry);
    }

    private void ClosePopupsFrom(int index)
    {
        if (index < 0 || index >= _popups.Count)
        {
            return;
        }

        var entries = _popups.Skip(index).ToList();
        for (var i = entries.Count - 1; i >= 0; i--)
        {
            entries[i].Handle.Close();
        }

        _popups.Clear();
    }

    private void CloseAllPopups()
    {
        var entries = _popups.ToList();
        for (var i = entries.Count - 1; i >= 0; i--)
        {
            entries[i].Handle.Close();
        }

        _popups.Clear();
    }

    private void CloseOverflow()
    {
        _overflowHandle?.Close();
        _overflowHandle = null;
    }

    private void ApplySelectedName()
    {
        if (_syncingSelection || string.IsNullOrEmpty(SelectedName))
        {
            return;
        }

        var item = FindItem(SelectedName);
        if (item is not null && !item.IsDisabled && !item.IsSelected)
        {
            SelectItemCore(item, syncSelectedName: false);
        }
    }

    private void UpdateMetrics()
    {
        var size = ElSizeScope.GetEffectiveSize(this);
        var heightKey = size switch
        {
            ElSize.Small => "ElMenuItemHeightSmall",
            ElSize.Large => "ElMenuItemHeightLarge",
            _ => "ElMenuItemHeightDefault",
        };
        var paddingKey = size switch
        {
            ElSize.Small => "ElMenuItemPaddingSmall",
            ElSize.Large => "ElMenuItemPaddingLarge",
            _ => "ElMenuItemPaddingDefault",
        };
        var height = ReadDoubleToken(heightKey, 44d);
        var padding = ReadThicknessToken(paddingKey, new Thickness(16, 0, 16, 0));
        SetValue(ItemHeightPropertyKey, height);
        SetValue(ItemPaddingPropertyKey, padding);
        SetMenuItemHeight(this, height);
        SetMenuItemPadding(this, padding);
    }

    private double ReadDoubleToken(string key, double fallback) =>
        TryFindResource(key) is double value ? value : fallback;

    private Thickness ReadThicknessToken(string key, Thickness fallback) =>
        TryFindResource(key) is Thickness value ? value : fallback;

    private CornerRadius ReadCornerRadiusToken(string key, CornerRadius fallback) =>
        TryFindResource(key) is CornerRadius value ? value : fallback;

    private static void OnSelectedNameChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var menu = (ElMenu)d;
        if (menu._syncingSelection)
        {
            return;
        }

        var item = menu.FindItem(e.NewValue as string);
        if (item is not null)
        {
            menu.SelectItemCore(item, syncSelectedName: false);
        }
    }

    private static void OnSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElMenu)d).UpdateMetrics();
}
