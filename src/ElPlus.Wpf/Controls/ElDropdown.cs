using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace ElPlus;

/// <summary>
/// Element Plus 风格下拉菜单。用法：<c>&lt;el:ElDropdown ItemsSource="{Binding Actions}"&gt;&lt;el:ElButton Content="更多" /&gt;&lt;/el:ElDropdown&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>el-dropdown</c>：<see cref="ContentControl.Content"/> 是触发元素（默认插槽），
/// 菜单项由 <see cref="ItemsSource"/>（<see cref="ElDropdownItem"/> 集合）提供，支持禁用项、分割线、触发方式、
/// 受控 <see cref="IsOpen"/> 与 <see cref="Command"/> 事件；<see cref="SplitButton"/> 时额外显示右侧展开按钮并暴露
/// <see cref="MainButtonClick"/>；面板统一经 <see cref="OverlayManager"/> 显示。
/// </para>
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(Border))]
[TemplatePart(Name = PartContent, Type = typeof(ContentPresenter))]
[TemplatePart(Name = PartSplitButton, Type = typeof(ButtonBase))]
public class ElDropdown : ContentControl
{
    /// <summary>模板根元素部件名。</summary>
    public const string PartRoot = "PART_Root";

    /// <summary>默认触发内容承载部件名。</summary>
    public const string PartContent = "PART_Content";

    /// <summary>SplitButton 模式下右侧展开按钮部件名。</summary>
    public const string PartSplitButton = "PART_SplitButton";

    private OverlayHandle? _handle;
    private Border? _surface;
    private ListBox? _listBox;
    private ButtonBase? _splitButton;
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
        new FrameworkPropertyMetadata(OverlayPlacement.BottomStart, OnOverlayOptionChanged));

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

    /// <summary>是否把触发区拆成「主按钮 + 展开按钮」，默认 false；为 true 时模板显示 <c>PART_SplitButton</c>。</summary>
    public static readonly DependencyProperty SplitButtonProperty = DependencyProperty.Register(
        nameof(SplitButton),
        typeof(bool),
        typeof(ElDropdown),
        new FrameworkPropertyMetadata(false, OnSplitButtonChanged));

    /// <summary>点击菜单项后是否关闭菜单，默认 true。</summary>
    public static readonly DependencyProperty HideOnClickProperty = DependencyProperty.Register(
        nameof(HideOnClick),
        typeof(bool),
        typeof(ElDropdown),
        new FrameworkPropertyMetadata(true));

    /// <summary>
    /// 菜单面板最大高度（DIP）；默认 <see cref="double.NaN"/> 表示使用令牌 <c>ElDropdownMenuMaxHeight</c>（280）。
    /// 有意隐藏 <see cref="FrameworkElement.MaxHeightProperty"/>：该值只作用于下拉菜单面板，不限制触发元素高度。
    /// </summary>
    public static new readonly DependencyProperty MaxHeightProperty = DependencyProperty.Register(
        nameof(MaxHeight),
        typeof(double),
        typeof(ElDropdown),
        new FrameworkPropertyMetadata(double.NaN, OnMaxHeightChanged));

    /// <summary>SplitButton 主按钮 / 展开按钮的类型，默认 <see cref="ElButtonType.Default"/>。</summary>
    public static readonly DependencyProperty TypeProperty = DependencyProperty.Register(
        nameof(Type),
        typeof(ElButtonType),
        typeof(ElDropdown),
        new FrameworkPropertyMetadata(ElButtonType.Default));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null；作用于 SplitButton 的按钮。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElDropdown));

    /// <summary>悬停触发后延迟展开的毫秒数，默认 150；小于等于 0 立即展开。</summary>
    public static readonly DependencyProperty ShowTimeoutProperty = DependencyProperty.Register(
        nameof(ShowTimeout),
        typeof(double),
        typeof(ElDropdown),
        new FrameworkPropertyMetadata(150d));

    /// <summary>移出后延迟收起的毫秒数，默认 150；小于等于 0 立即收起。</summary>
    public static readonly DependencyProperty HideTimeoutProperty = DependencyProperty.Register(
        nameof(HideTimeout),
        typeof(double),
        typeof(ElDropdown),
        new FrameworkPropertyMetadata(150d));

    /// <summary>菜单面板与触发元素的间距（DIP），对应 Element Plus 的 <c>popper-offset</c>；默认 <see cref="double.NaN"/> 表示使用令牌 <c>ElDropdownOffset</c>（6）。</summary>
    public static readonly DependencyProperty PopperOffsetProperty = DependencyProperty.Register(
        nameof(PopperOffset),
        typeof(double),
        typeof(ElDropdown),
        new FrameworkPropertyMetadata(double.NaN, OnOverlayOptionChanged));

    /// <summary>
    /// 菜单面板的附加类名，对应 Element Plus 的 <c>popper-class</c>；WPF 无 CSS 类，等价写入面板 <see cref="FrameworkElement.Tag"/> 供样式 / 测试识别。
    /// </summary>
    public static readonly DependencyProperty PopperClassProperty = DependencyProperty.Register(
        nameof(PopperClass),
        typeof(string),
        typeof(ElDropdown),
        new FrameworkPropertyMetadata(null, OnPopperClassChanged));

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

    /// <summary>是否把触发区拆成「主按钮 + 展开按钮」，默认 false。</summary>
    public bool SplitButton
    {
        get => (bool)GetValue(SplitButtonProperty);
        set => SetValue(SplitButtonProperty, value);
    }

    /// <summary>点击菜单项后是否关闭菜单，默认 true。</summary>
    public bool HideOnClick
    {
        get => (bool)GetValue(HideOnClickProperty);
        set => SetValue(HideOnClickProperty, value);
    }

    /// <summary>菜单面板最大高度（DIP）；NaN 表示使用令牌 <c>ElDropdownMenuMaxHeight</c>（280）。有意隐藏 <see cref="FrameworkElement.MaxHeight"/>。</summary>
    public new double MaxHeight
    {
        get => (double)GetValue(MaxHeightProperty);
        set => SetValue(MaxHeightProperty, value);
    }

    /// <summary>SplitButton 按钮类型，默认 <see cref="ElButtonType.Default"/>。</summary>
    public ElButtonType Type
    {
        get => (ElButtonType)GetValue(TypeProperty);
        set => SetValue(TypeProperty, value);
    }

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public ElSize? Size
    {
        get => (ElSize?)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <summary>悬停延迟展开毫秒数，默认 150。</summary>
    public double ShowTimeout
    {
        get => (double)GetValue(ShowTimeoutProperty);
        set => SetValue(ShowTimeoutProperty, value);
    }

    /// <summary>移出延迟收起毫秒数，默认 150。</summary>
    public double HideTimeout
    {
        get => (double)GetValue(HideTimeoutProperty);
        set => SetValue(HideTimeoutProperty, value);
    }

    /// <summary>菜单面板与触发元素的间距（DIP）；NaN 表示使用令牌 <c>ElDropdownOffset</c>（6）。</summary>
    public double PopperOffset
    {
        get => (double)GetValue(PopperOffsetProperty);
        set => SetValue(PopperOffsetProperty, value);
    }

    /// <summary>菜单面板的附加类名（写入面板 Tag），默认 null。</summary>
    public string? PopperClass
    {
        get => (string?)GetValue(PopperClassProperty);
        set => SetValue(PopperClassProperty, value);
    }

    /// <summary>点击某个菜单项时触发，参数包含菜单项与命令标识。</summary>
    public event EventHandler<ElDropdownCommandEventArgs>? Command;

    /// <summary>SplitButton 模式下点击主按钮区域时触发（同时收起菜单）。</summary>
    public event EventHandler? MainButtonClick;

    /// <summary>下拉菜单完成打开后触发。</summary>
    public event EventHandler? Opened;

    /// <summary>下拉菜单关闭后触发。</summary>
    public event EventHandler? Closed;

    /// <summary>当前打开的浮层句柄（未打开时为 null）。</summary>
    public OverlayHandle? Handle => _handle;

    /// <summary>构造函数：订阅触发事件与生命周期。</summary>
    public ElDropdown()
    {
        MouseEnter += OnTriggerMouseEnter;
        MouseLeave += OnTriggerMouseLeave;
        MouseLeftButtonUp += OnTriggerMouseLeftButtonUp;
        PreviewMouseLeftButtonUp += OnPreviewMouseLeftButtonUp;
        PreviewMouseLeftButtonUp += OnPreviewTriggerMouseLeftButtonUp;
        GotKeyboardFocus += OnTriggerGotKeyboardFocus;
        LostKeyboardFocus += OnTriggerLostKeyboardFocus;
        ContextMenuOpening += OnTriggerContextMenuOpening;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        if (_splitButton is not null)
        {
            _splitButton.Click -= OnSplitButtonClick;
            _splitButton = null;
        }

        _splitButton = GetTemplateChild(PartSplitButton) as ButtonBase;
        if (_splitButton is not null)
        {
            _splitButton.Click += OnSplitButtonClick;
            _splitButton.IsEnabled = !Disabled;
            _splitButton.Visibility = SplitButton ? Visibility.Visible : Visibility.Collapsed;
        }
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
        if (dropdown._splitButton is not null)
        {
            dropdown._splitButton.IsEnabled = !dropdown.Disabled;
        }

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

    private static void OnSplitButtonChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dropdown = (ElDropdown)d;
        if (dropdown._splitButton is not null)
        {
            dropdown._splitButton.Visibility = (bool)e.NewValue ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private static void OnMaxHeightChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dropdown = (ElDropdown)d;
        if (dropdown._listBox is not null)
        {
            dropdown._listBox.MaxHeight = dropdown.ResolveMaxHeight();
        }
    }

    private static void OnPopperClassChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dropdown = (ElDropdown)d;
        if (dropdown._surface is not null)
        {
            dropdown._surface.Tag = e.NewValue as string;
        }
    }

    private static void OnOverlayOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElDropdown)d).RefreshOverlay();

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
        if (ShowTimeout > 0)
        {
            _timer = CreateTimer(ShowTimeout, () => OpenNow());
        }
        else
        {
            OpenNow();
        }
    }

    private void OnTriggerMouseLeave(object sender, MouseEventArgs e)
    {
        if (Trigger != ElOverlayTrigger.Hover || Disabled || _pointerOverPopup)
        {
            return;
        }

        ScheduleHide();
    }

    private bool _clickHandledInPreview;

    private void OnPreviewTriggerMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (Trigger != ElOverlayTrigger.Click || Disabled || SplitButton)
        {
            return;
        }

        _clickHandledInPreview = true;
        ToggleByClick();
    }

    private void OnTriggerMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_clickHandledInPreview)
        {
            _clickHandledInPreview = false;
            return;
        }

        if (Trigger != ElOverlayTrigger.Click || Disabled || SplitButton)
        {
            return;
        }

        ToggleByClick();
    }

    private void ToggleByClick()
    {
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

    private void OnPreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!SplitButton || Disabled)
        {
            return;
        }

        if (_splitButton is not null && e.OriginalSource is DependencyObject source && IsInside(source, _splitButton))
        {
            return;
        }

        CancelTimer();
        MainButtonClick?.Invoke(this, EventArgs.Empty);
        if (_handle is not null)
        {
            ClosePopup();
        }

        e.Handled = true;
    }

    private void OnSplitButtonClick(object sender, RoutedEventArgs e)
    {
        if (Disabled)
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

    private void ScheduleHide()
    {
        CancelTimer();
        if (HideTimeout > 0)
        {
            _timer = CreateTimer(HideTimeout, ClosePopup);
        }
        else
        {
            ClosePopup();
        }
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

        var surface = new Border
        {
            Tag = PopperClass,
        };
        if (TryFindResource("ElDropdownSurface") is Style surfaceStyle)
        {
            surface.Style = surfaceStyle;
        }

        var listBox = new ListBox
        {
            MaxHeight = ResolveMaxHeight(),
        };
        if (TryFindResource("ElDropdownMenu") is Style menuStyle)
        {
            listBox.Style = menuStyle;
        }

        listBox.ItemsSource = ItemsSource;
        listBox.ItemTemplate = ItemTemplate ?? TryFindResource("ElDropdownItemTemplate") as DataTemplate;
        MouseButtonEventHandler mouseUpHandler = OnListMouseUp;
        _listMouseUpHandler = mouseUpHandler;
        listBox.AddHandler(UIElement.MouseUpEvent, mouseUpHandler, false);
        listBox.PreviewKeyDown += OnListPreviewKeyDown;
        surface.Child = listBox;
        _surface = surface;
        _listBox = listBox;

        var options = new OverlayOptions
        {
            Placement = Placement,
            Offset = ResolveOffset(),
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
        Opened?.Invoke(this, EventArgs.Empty);
        ScheduleInitialFocus(listBox);
    }

    private double ResolveMaxHeight()
    {
        var maxHeight = MaxHeight;
        return double.IsNaN(maxHeight) || maxHeight <= 0 ? ReadToken("ElDropdownMenuMaxHeight", 280d) : maxHeight;
    }

    private double ResolveOffset()
    {
        var offset = PopperOffset;
        return double.IsNaN(offset) || offset < 0 ? ReadToken("ElDropdownOffset", 6d) : offset;
    }

    private void RefreshOverlay()
    {
        if (_handle is not { } handle || _surface is null)
        {
            return;
        }

        var options = handle.Options;
        options.Placement = Placement;
        options.Offset = ResolveOffset();
        _surface.InvalidateMeasure();
        _surface.InvalidateArrange();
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
        if (HideOnClick)
        {
            ClosePopup();
        }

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
        Closed?.Invoke(this, EventArgs.Empty);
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
            ScheduleHide();
        }
    }

    private static bool IsInside(DependencyObject source, DependencyObject ancestor)
    {
        var current = source;
        while (current is not null)
        {
            if (ReferenceEquals(current, ancestor))
            {
                return true;
            }

            current = current is Visual or System.Windows.Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(current)
                : LogicalTreeHelper.GetParent(current);
        }

        return false;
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
