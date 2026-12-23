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
    private static readonly DependencyPropertyKey ItemHeightPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ItemHeight), typeof(double), typeof(ElMenu), new FrameworkPropertyMetadata(44d));

    private static readonly DependencyPropertyKey ItemPaddingPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ItemPadding), typeof(Thickness), typeof(ElMenu), new FrameworkPropertyMetadata(new Thickness(16, 0, 16, 0)));

    private OverlayHandle? _popupHandle;
    private bool _syncingSelection;

    static ElMenu()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElMenu), new FrameworkPropertyMetadata(typeof(ElMenu)));
    }

    /// <summary>初始化菜单。</summary>
    public ElMenu()
    {
    }

    /// <summary>菜单模式，默认 <see cref="ElMenuMode.Vertical"/>。</summary>
    public static readonly DependencyProperty ModeProperty = DependencyProperty.Register(
        nameof(Mode), typeof(ElMenuMode), typeof(ElMenu), new FrameworkPropertyMetadata(ElMenuMode.Vertical));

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

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElMenu), OnSizeChanged);

    /// <summary>菜单项高度（只读，按尺寸档位换算），默认 44。</summary>
    public static readonly DependencyProperty ItemHeightProperty = ItemHeightPropertyKey.DependencyProperty;

    /// <summary>菜单项内边距（只读，按尺寸档位换算）。</summary>
    public static readonly DependencyProperty ItemPaddingProperty = ItemPaddingPropertyKey.DependencyProperty;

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

    /// <summary>选中菜单项变化时触发。</summary>
    public event EventHandler? SelectionChanged;

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateMetrics();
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
    }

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
    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonDown(e);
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

    internal void OpenPopup(ElSubMenu subMenu, FrameworkElement anchor)
    {
        _popupHandle?.Close();
        _popupHandle = null;

        var list = new ItemsControl
        {
            ItemsSource = subMenu.Children,
            Focusable = false,
        };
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
                        _popupHandle?.Close();
                        _popupHandle = null;
                        e.Handled = true;
                    }
                    else if (element.DataContext is ElSubMenu nested && !nested.IsDisabled)
                    {
                        OpenPopup(nested, element);
                        e.Handled = true;
                    }

                    return;
                }

                node = VisualTreeHelper.GetParent(node);
            }
        };

        var surface = new Border
        {
            Child = list,
            MinWidth = ReadDoubleToken("ElMenuPopupMinWidth", 180d),
            Padding = ReadThicknessToken("ElMenuPopupPadding", new Thickness(4)),
            BorderThickness = ReadThicknessToken("ElMenuPopupBorderWidth", new Thickness(1)),
            CornerRadius = ReadCornerRadiusToken("ElMenuPopupRadius", new CornerRadius(4)),
        };
        surface.SetResourceReference(Border.BackgroundProperty, "ElBrushBgBase");
        surface.SetResourceReference(Border.BorderBrushProperty, "ElBrushBorderLight");

        var options = new OverlayOptions
        {
            Placement = Mode == ElMenuMode.Horizontal ? OverlayPlacement.BottomStart : OverlayPlacement.RightStart,
            Offset = 0,
            Padding = 0,
            Modal = false,
            DismissOnClickOutside = true,
            DismissOnEscape = true,
        };
        _popupHandle = OverlayManager.Show(anchor, surface, options);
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
        SetValue(ItemHeightPropertyKey, ReadDoubleToken(heightKey, 44d));
        SetValue(ItemPaddingPropertyKey, ReadThicknessToken(paddingKey, new Thickness(16, 0, 16, 0)));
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
