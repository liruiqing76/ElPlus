using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;

namespace ElPlus;

/// <summary>
/// 主题化右键菜单服务（WPF）。用法：
/// <c>&lt;Border el:ElContextMenu.ItemsSource="{Binding MenuItems}" el:ElContextMenu.Command="{Binding MenuCommand}" /&gt;</c>。
/// <para>
/// 菜单项复用 <see cref="ElDropdownItem"/>（Text / Icon / Disabled / Divided / Command / Tag）；
/// 菜单面板经 <see cref="OverlayManager"/> 显示，不创建原生窗口。点击项执行命令并关闭；点击外部 / Esc 关闭。
/// </para>
/// </summary>
public static class ElContextMenu
{
    /// <summary>附加属性：右键菜单项集合（元素类型通常为 <see cref="ElDropdownItem"/>）。</summary>
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.RegisterAttached(
        "ItemsSource",
        typeof(IEnumerable),
        typeof(ElContextMenu),
        new PropertyMetadata(null, OnMenuPropertyChanged));

    /// <summary>附加属性：点击菜单项时执行的命令；参数默认取 <see cref="ElDropdownItem.Command"/>（为空时为项本身）。</summary>
    public static readonly DependencyProperty CommandProperty = DependencyProperty.RegisterAttached(
        "Command",
        typeof(ICommand),
        typeof(ElContextMenu),
        new PropertyMetadata(null));

    /// <summary>附加属性：命令参数；设置后优先作为命令参数传入（可绑定当前行数据项）。</summary>
    public static readonly DependencyProperty CommandParameterProperty = DependencyProperty.RegisterAttached(
        "CommandParameter",
        typeof(object),
        typeof(ElContextMenu),
        new PropertyMetadata(null));

    /// <summary>附加属性：菜单项模板（DataContext 为菜单项），默认使用 ElDropdownItemTemplate。</summary>
    public static readonly DependencyProperty ItemTemplateProperty = DependencyProperty.RegisterAttached(
        "ItemTemplate",
        typeof(DataTemplate),
        typeof(ElContextMenu),
        new PropertyMetadata(null));

    /// <summary>附加属性：菜单首选方位，默认 <see cref="OverlayPlacement.BottomStart"/>（相对鼠标锚点）。</summary>
    public static readonly DependencyProperty PlacementProperty = DependencyProperty.RegisterAttached(
        "Placement",
        typeof(OverlayPlacement),
        typeof(ElContextMenu),
        new PropertyMetadata(OverlayPlacement.BottomStart));

    /// <summary>附加属性：菜单最大高度（DIP）；NaN 表示使用 ElDropdownMenuMaxHeight 令牌。</summary>
    public static readonly DependencyProperty MaxHeightProperty = DependencyProperty.RegisterAttached(
        "MaxHeight",
        typeof(double),
        typeof(ElContextMenu),
        new PropertyMetadata(double.NaN));

    /// <summary>读取菜单项集合。</summary>
    public static IEnumerable? GetItemsSource(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (IEnumerable?)element.GetValue(ItemsSourceProperty);
    }

    /// <summary>设置菜单项集合。</summary>
    public static void SetItemsSource(DependencyObject element, IEnumerable? value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ItemsSourceProperty, value);
    }

    /// <summary>读取点击命令。</summary>
    public static ICommand? GetCommand(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (ICommand?)element.GetValue(CommandProperty);
    }

    /// <summary>设置点击命令。</summary>
    public static void SetCommand(DependencyObject element, ICommand? value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(CommandProperty, value);
    }

    /// <summary>读取命令参数。</summary>
    public static object? GetCommandParameter(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return element.GetValue(CommandParameterProperty);
    }

    /// <summary>设置命令参数。</summary>
    public static void SetCommandParameter(DependencyObject element, object? value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(CommandParameterProperty, value);
    }

    /// <summary>读取菜单项模板。</summary>
    public static DataTemplate? GetItemTemplate(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (DataTemplate?)element.GetValue(ItemTemplateProperty);
    }

    /// <summary>设置菜单项模板。</summary>
    public static void SetItemTemplate(DependencyObject element, DataTemplate? value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ItemTemplateProperty, value);
    }

    /// <summary>读取首选方位。</summary>
    public static OverlayPlacement GetPlacement(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (OverlayPlacement)element.GetValue(PlacementProperty);
    }

    /// <summary>设置首选方位。</summary>
    public static void SetPlacement(DependencyObject element, OverlayPlacement value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(PlacementProperty, value);
    }

    /// <summary>读取菜单最大高度。</summary>
    public static double GetMaxHeight(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(MaxHeightProperty);
    }

    /// <summary>设置菜单最大高度。</summary>
    public static void SetMaxHeight(DependencyObject element, double value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(MaxHeightProperty, value);
    }

    /// <summary>
    /// 在指定目标处显示菜单（代码调用）。菜单显示在 <paramref name="anchorPoint"/>（相对目标元素坐标）处。
    /// </summary>
    public static OverlayHandle? Show(FrameworkElement target, IEnumerable items, Point anchorPoint, ICommand? command = null, DataTemplate? itemTemplate = null)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(items);
        return ShowCore(target, items, anchorPoint, command, null, itemTemplate, OverlayPlacement.BottomStart, double.NaN);
    }

    private static void OnMenuPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element)
        {
            return;
        }

        element.ContextMenuOpening -= OnContextMenuOpening;
        if (GetItemsSource(element) is not null)
        {
            element.ContextMenuOpening += OnContextMenuOpening;
        }
    }

    private static void OnContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        if (sender is not FrameworkElement element)
        {
            return;
        }

        var items = GetItemsSource(element);
        if (items is null)
        {
            return;
        }

        e.Handled = true;
        var window = Window.GetWindow(element);
        if (window?.Content is not FrameworkElement root)
        {
            return;
        }

        Point point;
        if (e.CursorLeft < 0 && e.CursorTop < 0)
        {
            // 键盘触发（Shift+F10 / Apps）：定位到元素左下附近
            point = element.TranslatePoint(new Point(0, element.ActualHeight), root);
        }
        else
        {
            point = Mouse.GetPosition(root);
        }

        var command = GetCommand(element);
        var commandParameter = GetCommandParameter(element);
        var template = GetItemTemplate(element);
        var placement = GetPlacement(element);
        var maxHeight = GetMaxHeight(element);
        ShowCore(element, items, point, command, commandParameter, template, placement, maxHeight);
    }

    private static OverlayHandle? ShowCore(
        FrameworkElement target,
        IEnumerable items,
        Point anchorPoint,
        ICommand? command,
        object? commandParameter,
        DataTemplate? itemTemplate,
        OverlayPlacement placement,
        double maxHeight)
    {
        var window = Window.GetWindow(target);
        if (window?.Content is not FrameworkElement root)
        {
            return null;
        }

        var surface = new Border();
        if (TryFindResource(root, "ElDropdownSurface") is Style surfaceStyle)
        {
            surface.Style = surfaceStyle;
        }

        var listBox = new ListBox();
        if (TryFindResource(root, "ElDropdownMenu") is Style menuStyle)
        {
            listBox.Style = menuStyle;
        }

        listBox.MaxHeight = ResolveMaxHeight(root, maxHeight);
        listBox.ItemsSource = items;
        listBox.ItemTemplate = itemTemplate ?? TryFindResource(root, "ElDropdownItemTemplate") as DataTemplate;
        surface.Child = listBox;

        var options = new OverlayOptions
        {
            Placement = placement,
            Offset = 0,
            Flip = true,
            ShowArrow = false,
            DismissOnClickOutside = true,
            DismissOnEscape = true,
            AnchorRect = new Rect(anchorPoint.X, anchorPoint.Y, 0, 0),
        };

        OverlayHandle handle;
        try
        {
            handle = OverlayManager.Show(target, surface, options);
        }
        catch (InvalidOperationException)
        {
            return null;
        }

        MouseButtonEventHandler? mouseUpHandler = null;
        KeyEventHandler? keyDownHandler = null;

        void Cleanup()
        {
            if (mouseUpHandler is not null)
            {
                listBox.RemoveHandler(UIElement.MouseUpEvent, mouseUpHandler);
            }

            if (keyDownHandler is not null)
            {
                listBox.PreviewKeyDown -= keyDownHandler;
            }

            listBox.ItemsSource = null;
            surface.Child = null;
        }

        void CloseAndExecute(object? item)
        {
            if (item is ElDropdownItem dropdownItem)
            {
                if (dropdownItem.Disabled)
                {
                    return;
                }

                handle.Close();
                var parameter = new ElContextMenuClickArgs(dropdownItem, commandParameter);
                if (command?.CanExecute(parameter) == true)
                {
                    command.Execute(parameter);
                }
            }
            else
            {
                handle.Close();
                var parameter = new ElContextMenuClickArgs(item, commandParameter);
                if (command?.CanExecute(parameter) == true)
                {
                    command.Execute(parameter);
                }
            }
        }

        mouseUpHandler = (_, e) =>
        {
            if (e.ChangedButton != MouseButton.Left)
            {
                return;
            }

            var container = ItemsControl.ContainerFromElement(listBox, e.OriginalSource as DependencyObject) as ListBoxItem;
            if (container?.DataContext is null)
            {
                return;
            }

            CloseAndExecute(container.DataContext);
            e.Handled = true;
        };

        keyDownHandler = (_, e) =>
        {
            if (e.Key is Key.Enter or Key.Space && listBox.SelectedItem is not null)
            {
                CloseAndExecute(listBox.SelectedItem);
                e.Handled = true;
            }
        };

        listBox.AddHandler(UIElement.MouseUpEvent, mouseUpHandler, false);
        listBox.PreviewKeyDown += keyDownHandler;
        handle.Closed += (_, _) => Cleanup();

        ScheduleInitialFocus(listBox);
        return handle;
    }

    private static double ResolveMaxHeight(FrameworkElement root, double maxHeight)
    {
        if (!double.IsNaN(maxHeight) && maxHeight > 0)
        {
            return maxHeight;
        }

        return TryFindResource(root, "ElDropdownMenuMaxHeight") is double token and > 0 ? token : 280d;
    }

    private static void ScheduleInitialFocus(ListBox listBox)
    {
        listBox.Dispatcher.BeginInvoke(
            DispatcherPriority.Input,
            new Action(() =>
            {
                if (!listBox.IsLoaded)
                {
                    return;
                }

                SelectFirstEnabled(listBox);
                Keyboard.Focus(listBox);
            }));
    }

    private static void SelectFirstEnabled(ListBox listBox)
    {
        for (var i = 0; i < listBox.Items.Count; i++)
        {
            if (listBox.Items[i] is ElDropdownItem { Disabled: true })
            {
                continue;
            }

            listBox.SelectedIndex = i;
            return;
        }
    }

    private static object? TryFindResource(FrameworkElement element, object key)
    {
        if (element.TryFindResource(key) is { } found)
        {
            return found;
        }

        return Application.Current?.TryFindResource(key);
    }
}
