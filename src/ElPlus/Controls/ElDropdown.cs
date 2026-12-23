using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace ElPlus;

/// <summary>
/// Element Plus 风格下拉菜单。用法：<c>&lt;el:ElDropdown ItemsSource="{Binding Actions}"&gt;&lt;el:ElButton Content="更多" /&gt;&lt;/el:ElDropdown&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>el-dropdown</c>：<see cref="ContentControl.Content"/> 是触发元素（默认插槽），
/// 菜单项由 <see cref="ItemsSource"/>（<see cref="ElDropdownItem"/> 集合）提供，支持禁用项、分割线、触发方式、
/// 受控 <see cref="IsOpen"/> 与 <see cref="Command"/> 事件；面板统一经 <see cref="OverlayManager"/> 显示。
/// </para>
/// </summary>
public class ElDropdown : ContentControl
{
    private OverlayHandle? _handle;
    private Border? _surface;
    private ListBox? _listBox;
    private MouseButtonEventHandler? _listMouseUpHandler;
    private DispatcherTimer? _timer;
    private bool _suppressIsOpen;
    private bool _pointerOverPopup;

    static ElDropdown()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElDropdown), new FrameworkPropertyMetadata(typeof(ElDropdown)));
    }

    /// <summary>菜单项集合（元素类型为 <see cref="ElDropdownItem"/>），默认 null。</summary>
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
        nameof(ItemsSource),
        typeof(IEnumerable),
        typeof(ElDropdown),
        new FrameworkPropertyMetadata(null, OnItemsSourceChanged));

    /// <summary>自定义菜单项模板（DataContext 为 <see cref="ElDropdownItem"/>），默认 null 使用内置模板。</summary>
    public static readonly DependencyProperty ItemTemplateProperty = DependencyProperty.Register(
        nameof(ItemTemplate),
        typeof(DataTemplate),
        typeof(ElDropdown),
        new FrameworkPropertyMetadata(null, OnItemTemplateChanged));

    /// <summary>首选方位，默认 <see cref="OverlayPlacement.BottomStart"/>。</summary>
    public static readonly DependencyProperty PlacementProperty = DependencyProperty.Register(
        nameof(Placement),
        typeof(OverlayPlacement),
        typeof(ElDropdown),
        new FrameworkPropertyMetadata(OverlayPlacement.BottomStart));

    /// <summary>触发方式，默认 <see cref="ElOverlayTrigger.Hover"/>。</summary>
    public static readonly DependencyProperty TriggerProperty = DependencyProperty.Register(
        nameof(Trigger),
        typeof(ElOverlayTrigger),
        typeof(ElDropdown),
        new FrameworkPropertyMetadata(ElOverlayTrigger.Hover));

    /// <summary>是否禁用下拉（禁用时不响应触发，已打开的会关闭），默认 false。</summary>
    public static readonly DependencyProperty DisabledProperty = DependencyProperty.Register(
        nameof(Disabled),
        typeof(bool),
        typeof(ElDropdown),
        new FrameworkPropertyMetadata(false, OnDisabledChanged));

    /// <summary>是否展开（双向绑定）；可受控设置，也可由触发方式自动切换，默认 false。</summary>
    public static readonly DependencyProperty IsOpenProperty = DependencyProperty.Register(
        nameof(IsOpen),
        typeof(bool),
        typeof(ElDropdown),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsOpenChanged));

    /// <summary>菜单项集合（元素类型为 <see cref="ElDropdownItem"/>），默认 null。</summary>
    public IEnumerable? ItemsSource
    {
        get => (IEnumerable?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    /// <summary>自定义菜单项模板，默认 null。</summary>
    public DataTemplate? ItemTemplate
    {
        get => (DataTemplate?)GetValue(ItemTemplateProperty);
        set => SetValue(ItemTemplateProperty, value);
    }

    /// <summary>首选方位，默认 <see cref="OverlayPlacement.BottomStart"/>。</summary>
    public OverlayPlacement Placement
    {
        get => (OverlayPlacement)GetValue(PlacementProperty);
        set => SetValue(PlacementProperty, value);
    }

    /// <summary>触发方式，默认 <see cref="ElOverlayTrigger.Hover"/>。</summary>
    public ElOverlayTrigger Trigger
    {
        get => (ElOverlayTrigger)GetValue(TriggerProperty);
        set => SetValue(TriggerProperty, value);
    }

    /// <summary>是否禁用下拉，默认 false。</summary>
    public bool Disabled
    {
        get => (bool)GetValue(DisabledProperty);
        set => SetValue(DisabledProperty, value);
    }

    /// <summary>是否展开（双向绑定），默认 false。</summary>
    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <summary>点击某个菜单项时触发，参数包含菜单项与命令标识。</summary>
    public event EventHandler<ElDropdownCommandEventArgs>? Command;

    /// <summary>当前打开的浮层句柄（未打开时为 null）。</summary>
    public OverlayHandle? Handle => _handle;

    /// <summary>构造函数：订阅触发事件与生命周期。</summary>
    public ElDropdown()
    {
        MouseEnter += OnTriggerMouseEnter;
        MouseLeave += OnTriggerMouseLeave;
        MouseLeftButtonUp += OnTriggerMouseLeftButtonUp;
        GotKeyboardFocus += OnTriggerGotKeyboardFocus;
        LostKeyboardFocus += OnTriggerLostKeyboardFocus;
        ContextMenuOpening += OnTriggerContextMenuOpening;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dropdown = (ElDropdown)d;
        if (dropdown._listBox is not null)
        {
            dropdown._listBox.ItemsSource = e.NewValue as IEnumerable;
        }
    }

    private static void OnItemTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dropdown = (ElDropdown)d;
        if (dropdown._listBox is not null)
        {
            dropdown._listBox.ItemTemplate = e.NewValue as DataTemplate ?? dropdown.TryFindResource("ElDropdownItemTemplate") as DataTemplate;
        }
    }

    private static void OnDisabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dropdown = (ElDropdown)d;
        if ((bool)e.NewValue)
        {
            dropdown.CancelTimer();
            dropdown.ClosePopup();
        }
    }

    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dropdown = (ElDropdown)d;
        if (dropdown._suppressIsOpen)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            dropdown.OpenNow();
        }
        else
        {
            dropdown.ClosePopup();
        }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (IsOpen && !Disabled)
        {
            OpenNow();
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        CancelTimer();
        ClosePopup();
    }

    private void OnTriggerMouseEnter(object sender, MouseEventArgs e)
    {
        if (Trigger != ElOverlayTrigger.Hover || Disabled)
        {
            return;
        }

        CancelTimer();
        OpenNow();
    }

    private void OnTriggerMouseLeave(object sender, MouseEventArgs e)
    {
        if (Trigger != ElOverlayTrigger.Hover || Disabled || _pointerOverPopup)
        {
            return;
        }

        CancelTimer();
        _timer = CreateTimer(150, ClosePopup);
    }

    private void OnTriggerMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (Trigger != ElOverlayTrigger.Click || Disabled)
        {
            return;
        }

        CancelTimer();
        if (_handle is not null)
        {
            ClosePopup();
        }
        else
        {
            OpenNow();
        }
    }

    private void OnTriggerGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (Trigger == ElOverlayTrigger.Focus && !Disabled)
        {
            OpenNow();
        }
    }

    private void OnTriggerLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (Trigger == ElOverlayTrigger.Focus && !Disabled)
        {
            ClosePopup();
        }
    }

    private void OnTriggerContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        if (Trigger != ElOverlayTrigger.ContextMenu || Disabled)
        {
            return;
        }

        e.Handled = true;
        OpenNow();
    }

    private DispatcherTimer CreateTimer(double milliseconds, Action action)
    {
        var timer = new DispatcherTimer(DispatcherPriority.Normal, Dispatcher)
        {
            Interval = TimeSpan.FromMilliseconds(milliseconds),
        };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            if (ReferenceEquals(_timer, timer))
            {
                _timer = null;
            }

            action();
        };
        timer.Start();
        return timer;
    }

    private void CancelTimer()
    {
        _timer?.Stop();
        _timer = null;
    }

    private void OpenNow()
    {
        if (_handle is not null || Disabled)
        {
            SetIsOpenSilently(true);
            return;
        }

        if (!IsLoaded || Window.GetWindow(this) is not { IsLoaded: true })
        {
            return;
        }

        var surface = new Border();
        if (TryFindResource("ElDropdownSurface") is Style surfaceStyle)
        {
            surface.Style = surfaceStyle;
        }

        var listBox = new ListBox();
        if (TryFindResource("ElDropdownMenu") is Style menuStyle)
        {
            listBox.Style = menuStyle;
        }

        listBox.ItemsSource = ItemsSource;
        listBox.ItemTemplate = ItemTemplate ?? TryFindResource("ElDropdownItemTemplate") as DataTemplate;
        _listMouseUpHandler = OnListMouseUp;
        listBox.AddHandler(UIElement.MouseUpEvent, _listMouseUpHandler, false);
        listBox.PreviewKeyDown += OnListPreviewKeyDown;
        surface.Child = listBox;
        _surface = surface;
        _listBox = listBox;

        var options = new OverlayOptions
        {
            Placement = Placement,
            Offset = ReadToken("ElDropdownOffset", 6d),
            Flip = true,
            ShowArrow = false,
            DismissOnClickOutside = true,
            DismissOnEscape = true,
        };

        OverlayHandle handle;
        try
        {
            handle = OverlayManager.Show(this, surface, options);
        }
        catch (InvalidOperationException)
        {
            CleanupSurface();
            return;
        }

        _handle = handle;
        handle.Closed += OnOverlayClosed;
        surface.MouseEnter += OnSurfaceMouseEnter;
        surface.MouseLeave += OnSurfaceMouseLeave;
        SetIsOpenSilently(true);
        ScheduleInitialFocus(listBox);
    }

    private void ScheduleInitialFocus(ListBox listBox)
    {
        Dispatcher.BeginInvoke(
            DispatcherPriority.Input,
            new Action(() =>
            {
                if (_handle is null || !listBox.IsLoaded)
                {
                    return;
                }

                SelectFirstEnabled(listBox);
                Keyboard.Focus(listBox);
            }));
    }

    private static void SelectFirstEnabled(ListBox listBox)
    {
        if (listBox.Items.Count == 0)
        {
            return;
        }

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

    private void OnListMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (_listBox is null || e.ChangedButton != MouseButton.Left)
        {
            return;
        }

        var container = ItemsControl.ContainerFromElement(_listBox, e.OriginalSource as DependencyObject) as ListBoxItem;
        if (container?.DataContext is ElDropdownItem item && !item.Disabled)
        {
            TriggerItem(item);
            e.Handled = true;
        }
    }

    private void OnListPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.Enter or Key.Space && _listBox?.SelectedItem is ElDropdownItem item && !item.Disabled)
        {
            TriggerItem(item);
            e.Handled = true;
        }
    }

    private void TriggerItem(ElDropdownItem item)
    {
        ClosePopup();
        Command?.Invoke(this, new ElDropdownCommandEventArgs(item));
    }

    private void ClosePopup()
    {
        CancelTimer();
        if (_handle is { } handle)
        {
            handle.Close();
        }
    }

    private void OnOverlayClosed(object? sender, EventArgs e)
    {
        if (sender is OverlayHandle handle)
        {
            handle.Closed -= OnOverlayClosed;
        }

        _handle = null;
        _pointerOverPopup = false;
        CleanupSurface();
        SetIsOpenSilently(false);
    }

    private void CleanupSurface()
    {
        if (_listBox is not null)
        {
            if (_listMouseUpHandler is not null)
            {
                _listBox.RemoveHandler(UIElement.MouseUpEvent, _listMouseUpHandler);
                _listMouseUpHandler = null;
            }

            _listBox.PreviewKeyDown -= OnListPreviewKeyDown;
            _listBox.ItemsSource = null;
            _listBox = null;
        }

        if (_surface is not null)
        {
            _surface.MouseEnter -= OnSurfaceMouseEnter;
            _surface.MouseLeave -= OnSurfaceMouseLeave;
            _surface.Child = null;
            _surface = null;
        }
    }

    private void OnSurfaceMouseEnter(object sender, MouseEventArgs e)
    {
        _pointerOverPopup = true;
        CancelTimer();
    }

    private void OnSurfaceMouseLeave(object sender, MouseEventArgs e)
    {
        _pointerOverPopup = false;
        if (Trigger == ElOverlayTrigger.Hover && !Disabled)
        {
            _timer = CreateTimer(150, ClosePopup);
        }
    }

    private void SetIsOpenSilently(bool value)
    {
        if (IsOpen == value)
        {
            return;
        }

        _suppressIsOpen = true;
        try
        {
            SetCurrentValue(IsOpenProperty, value);
        }
        finally
        {
            _suppressIsOpen = false;
        }
    }

    private double ReadToken(string key, double fallback) =>
        TryFindResource(key) is double value ? value : fallback;
}
