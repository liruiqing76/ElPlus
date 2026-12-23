using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace ElPlus;

/// <summary>
/// Element Plus 风格弹出框。用法：<c>&lt;el:ElPopover Title="标题" Body="内容"&gt;&lt;el:ElButton Content="点我" /&gt;&lt;/el:ElPopover&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>el-popover</c>：<see cref="ContentControl.Content"/> 是触发元素（默认插槽），
/// <see cref="Title"/> 与 <see cref="Body"/> 分别对应 <c>title</c> 与 <c>content</c>（因 WPF <c>Content</c> 已表示子元素而改名）；
/// 支持触发方式、受控 <see cref="IsOpen"/>、箭头随翻转更新，浮层统一走 <see cref="OverlayManager"/>。
/// </para>
/// </summary>
public class ElPopover : ContentControl
{
    private OverlayHandle? _handle;
    private ContentControl? _surface;
    private DispatcherTimer? _timer;
    private bool _suppressIsOpen;
    private bool _pointerOverPopup;

    static ElPopover()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElPopover), new FrameworkPropertyMetadata(typeof(ElPopover)));
    }

    /// <summary>弹出框标题，默认 null（不显示标题区）。</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title),
        typeof(string),
        typeof(ElPopover),
        new FrameworkPropertyMetadata(null, OnTitleChanged));

    /// <summary>弹出框正文（字符串或 UIElement），对应 Element Plus 的 <c>content</c>，默认 null。</summary>
    public static readonly DependencyProperty BodyProperty = DependencyProperty.Register(
        nameof(Body),
        typeof(object),
        typeof(ElPopover),
        new FrameworkPropertyMetadata(null));

    /// <summary>首选方位，默认 <see cref="OverlayPlacement.Bottom"/>。</summary>
    public static readonly DependencyProperty PlacementProperty = DependencyProperty.Register(
        nameof(Placement),
        typeof(OverlayPlacement),
        typeof(ElPopover),
        new FrameworkPropertyMetadata(OverlayPlacement.Bottom, OnPlacementChanged));

    /// <summary>触发方式，默认 <see cref="ElOverlayTrigger.Click"/>。</summary>
    public static readonly DependencyProperty TriggerProperty = DependencyProperty.Register(
        nameof(Trigger),
        typeof(ElOverlayTrigger),
        typeof(ElPopover),
        new FrameworkPropertyMetadata(ElOverlayTrigger.Click));

    /// <summary>是否显示箭头（随翻转方向更新），默认 true。</summary>
    public static readonly DependencyProperty ShowArrowProperty = DependencyProperty.Register(
        nameof(ShowArrow),
        typeof(bool),
        typeof(ElPopover),
        new FrameworkPropertyMetadata(true));

    /// <summary>是否禁用弹出（禁用时不响应触发，已打开的会关闭），默认 false。</summary>
    public static readonly DependencyProperty DisabledProperty = DependencyProperty.Register(
        nameof(Disabled),
        typeof(bool),
        typeof(ElPopover),
        new FrameworkPropertyMetadata(false, OnDisabledChanged));

    /// <summary>是否显示（双向绑定）；可受控设置，也可由触发方式自动切换，默认 false。</summary>
    public static readonly DependencyProperty IsOpenProperty = DependencyProperty.Register(
        nameof(IsOpen),
        typeof(bool),
        typeof(ElPopover),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsOpenChanged));

    /// <summary>弹出框标题，默认 null。</summary>
    public string? Title
    {
        get => (string?)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>弹出框正文（字符串或 UIElement），默认 null。</summary>
    public object? Body
    {
        get => GetValue(BodyProperty);
        set => SetValue(BodyProperty, value);
    }

    /// <summary>首选方位，默认 <see cref="OverlayPlacement.Bottom"/>。</summary>
    public OverlayPlacement Placement
    {
        get => (OverlayPlacement)GetValue(PlacementProperty);
        set => SetValue(PlacementProperty, value);
    }

    /// <summary>触发方式，默认 <see cref="ElOverlayTrigger.Click"/>。</summary>
    public ElOverlayTrigger Trigger
    {
        get => (ElOverlayTrigger)GetValue(TriggerProperty);
        set => SetValue(TriggerProperty, value);
    }

    /// <summary>是否显示箭头，默认 true。</summary>
    public bool ShowArrow
    {
        get => (bool)GetValue(ShowArrowProperty);
        set => SetValue(ShowArrowProperty, value);
    }

    /// <summary>是否禁用弹出，默认 false。</summary>
    public bool Disabled
    {
        get => (bool)GetValue(DisabledProperty);
        set => SetValue(DisabledProperty, value);
    }

    /// <summary>是否显示（双向绑定），默认 false。</summary>
    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <summary>当前打开的浮层句柄（未打开时为 null）。</summary>
    public OverlayHandle? Handle => _handle;

    /// <summary>构造函数：订阅触发事件与生命周期。</summary>
    public ElPopover()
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

    private static void OnTitleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElPopover)d).UpdateTitleVisibility();

    private static void OnPlacementChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElPopover)d).ApplyArrow();

    private static void OnDisabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var popover = (ElPopover)d;
        if ((bool)e.NewValue)
        {
            popover.CancelTimer();
            popover.ClosePopup();
        }
    }

    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var popover = (ElPopover)d;
        if (popover._suppressIsOpen)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            popover.OpenNow();
        }
        else
        {
            popover.ClosePopup();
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

        var surface = new ContentControl
        {
            DataContext = this,
        };
        if (TryFindResource("ElPopoverSurface") is Style style)
        {
            surface.Style = style;
        }

        surface.ApplyTemplate();
        _surface = surface;
        UpdateTitleVisibility();

        var options = new OverlayOptions
        {
            Placement = Placement,
            Offset = ReadToken("ElPopoverOffset", 10d),
            Flip = true,
            ShowArrow = ShowArrow,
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
            _surface = null;
            return;
        }

        _handle = handle;
        handle.Closed += OnOverlayClosed;
        handle.PlacementChanged += OnPlacementChanged;
        surface.Loaded += OnSurfaceLoaded;
        surface.MouseEnter += OnSurfaceMouseEnter;
        surface.MouseLeave += OnSurfaceMouseLeave;
        ApplyArrow();
        SetIsOpenSilently(true);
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
            handle.PlacementChanged -= OnPlacementChanged;
        }

        _handle = null;
        _pointerOverPopup = false;
        CleanupSurface();
        SetIsOpenSilently(false);
    }

    private void CleanupSurface()
    {
        if (_surface is not null)
        {
            _surface.Loaded -= OnSurfaceLoaded;
            _surface.MouseEnter -= OnSurfaceMouseEnter;
            _surface.MouseLeave -= OnSurfaceMouseLeave;
            _surface.DataContext = null;
            _surface = null;
        }
    }

    private void OnSurfaceLoaded(object sender, RoutedEventArgs e) => ApplyArrow();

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

    private void OnPlacementChanged(object? sender, EventArgs e) => ApplyArrow();

    private void ApplyArrow()
    {
        if (_surface is not null && _handle is not null)
        {
            OverlayArrowAttachment.Apply(_surface, ShowArrow, _handle.ResolvedPlacement, _handle.ArrowOffset);
        }
    }

    private void UpdateTitleVisibility()
    {
        if (_surface?.Template is { } template && template.FindName("PART_Title", _surface) is TextBlock title)
        {
            title.Visibility = string.IsNullOrEmpty(Title) ? Visibility.Collapsed : Visibility.Visible;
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
