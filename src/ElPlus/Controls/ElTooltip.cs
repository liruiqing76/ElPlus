using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace ElPlus;

/// <summary>
/// Element Plus 风格文字提示。用法：<c>&lt;el:ElTooltip Tip="更多说明"&gt;&lt;el:ElButton Content="悬停" /&gt;&lt;/el:ElTooltip&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>el-tooltip</c>：<see cref="ContentControl.Content"/> 是触发元素（默认插槽），
/// <see cref="Tip"/> 对应 <c>content</c>（因 WPF <c>Content</c> 已表示子元素而改名）；支持 12 方位、延迟、受控 <see cref="IsOpen"/>、
/// <see cref="Disabled"/>、<see cref="ShowArrow"/> 与四种触发方式；浮层统一走 <see cref="OverlayManager"/>，箭头方向随翻转更新。
/// </para>
/// </summary>
public class ElTooltip : ContentControl
{
    private OverlayHandle? _handle;
    private ContentControl? _surface;
    private DispatcherTimer? _timer;
    private bool _suppressIsOpen;
    private bool _pointerOverPopup;

    static ElTooltip()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElTooltip), new FrameworkPropertyMetadata(typeof(ElTooltip)));
    }

    /// <summary>提示内容（字符串或 UIElement），对应 Element Plus 的 <c>content</c>；默认 null（不显示）。</summary>
    public static readonly DependencyProperty TipProperty = DependencyProperty.Register(
        nameof(Tip),
        typeof(object),
        typeof(ElTooltip),
        new FrameworkPropertyMetadata(null, OnTipChanged));

    /// <summary>首选方位，默认 <see cref="OverlayPlacement.Bottom"/>。</summary>
    public static readonly DependencyProperty PlacementProperty = DependencyProperty.Register(
        nameof(Placement),
        typeof(OverlayPlacement),
        typeof(ElTooltip),
        new FrameworkPropertyMetadata(OverlayPlacement.Bottom));

    /// <summary>触发方式，默认 <see cref="ElOverlayTrigger.Hover"/>。</summary>
    public static readonly DependencyProperty TriggerProperty = DependencyProperty.Register(
        nameof(Trigger),
        typeof(ElOverlayTrigger),
        typeof(ElTooltip),
        new FrameworkPropertyMetadata(ElOverlayTrigger.Hover));

    /// <summary>是否显示箭头（随翻转方向更新），默认 true。</summary>
    public static readonly DependencyProperty ShowArrowProperty = DependencyProperty.Register(
        nameof(ShowArrow),
        typeof(bool),
        typeof(ElTooltip),
        new FrameworkPropertyMetadata(true));

    /// <summary>是否禁用提示（禁用时不响应触发，已打开的会关闭），默认 false。</summary>
    public static readonly DependencyProperty DisabledProperty = DependencyProperty.Register(
        nameof(Disabled),
        typeof(bool),
        typeof(ElTooltip),
        new FrameworkPropertyMetadata(false, OnDisabledChanged));

    /// <summary>是否显示提示（双向绑定）；可受控设置，也可由触发方式自动切换，默认 false。</summary>
    public static readonly DependencyProperty IsOpenProperty = DependencyProperty.Register(
        nameof(IsOpen),
        typeof(bool),
        typeof(ElTooltip),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsOpenChanged));

    /// <summary>悬停触发后延迟显示的毫秒数，默认 100；小于等于 0 立即显示。</summary>
    public static readonly DependencyProperty ShowAfterProperty = DependencyProperty.Register(
        nameof(ShowAfter),
        typeof(double),
        typeof(ElTooltip),
        new FrameworkPropertyMetadata(100d));

    /// <summary>移出后延迟隐藏的毫秒数，默认 200；小于等于 0 立即隐藏。</summary>
    public static readonly DependencyProperty HideAfterProperty = DependencyProperty.Register(
        nameof(HideAfter),
        typeof(double),
        typeof(ElTooltip),
        new FrameworkPropertyMetadata(200d));

    /// <summary>提示内容（字符串或 UIElement），对应 Element Plus 的 <c>content</c>，默认 null。</summary>
    public object? Tip
    {
        get => GetValue(TipProperty);
        set => SetValue(TipProperty, value);
    }

    /// <summary>首选方位，默认 <see cref="OverlayPlacement.Bottom"/>。</summary>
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

    /// <summary>是否显示箭头，默认 true。</summary>
    public bool ShowArrow
    {
        get => (bool)GetValue(ShowArrowProperty);
        set => SetValue(ShowArrowProperty, value);
    }

    /// <summary>是否禁用提示，默认 false。</summary>
    public bool Disabled
    {
        get => (bool)GetValue(DisabledProperty);
        set => SetValue(DisabledProperty, value);
    }

    /// <summary>是否显示提示（双向绑定），默认 false。</summary>
    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <summary>悬停延迟显示毫秒数，默认 100。</summary>
    public double ShowAfter
    {
        get => (double)GetValue(ShowAfterProperty);
        set => SetValue(ShowAfterProperty, value);
    }

    /// <summary>移出延迟隐藏毫秒数，默认 200。</summary>
    public double HideAfter
    {
        get => (double)GetValue(HideAfterProperty);
        set => SetValue(HideAfterProperty, value);
    }

    /// <summary>当前打开的浮层句柄（未打开时为 null）。</summary>
    public OverlayHandle? Handle => _handle;

    /// <summary>构造函数：订阅触发事件与生命周期。</summary>
    public ElTooltip()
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

    /// <inheritdoc />
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == PlacementProperty && _handle is not null)
        {
            ApplyArrow();
        }
    }

    private static void OnTipChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var tooltip = (ElTooltip)d;
        if (tooltip._surface is not null)
        {
            tooltip._surface.Content = e.NewValue;
        }
    }

    private static void OnDisabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var tooltip = (ElTooltip)d;
        if ((bool)e.NewValue)
        {
            tooltip.CancelTimer();
            tooltip.ClosePopup();
        }
    }

    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var tooltip = (ElTooltip)d;
        if (tooltip._suppressIsOpen)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            tooltip.OpenNow();
        }
        else
        {
            tooltip.ClosePopup();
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
        if (ShowAfter > 0)
        {
            _timer = CreateTimer(ShowAfter, () => OpenNow());
        }
        else
        {
            OpenNow();
        }
    }

    private void OnTriggerMouseLeave(object sender, MouseEventArgs e)
    {
        if (Trigger != ElOverlayTrigger.Hover || Disabled)
        {
            return;
        }

        if (_pointerOverPopup)
        {
            return;
        }

        ScheduleHide();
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

    private void ScheduleHide()
    {
        CancelTimer();
        if (HideAfter > 0)
        {
            _timer = CreateTimer(HideAfter, ClosePopup);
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

        if (!IsLoaded || Window.GetWindow(this) is not { IsLoaded: true } || Tip is null)
        {
            return;
        }

        var surface = new ContentControl
        {
            Focusable = false,
            IsTabStop = false,
        };
        if (TryFindResource("ElTooltipSurface") is Style style)
        {
            surface.Style = style;
        }

        surface.Content = Tip;
        surface.ApplyTemplate();
        _surface = surface;

        var options = new OverlayOptions
        {
            Placement = Placement,
            Offset = ReadToken("ElTooltipOffset", 10d),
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
            surface.Content = null;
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
            _surface.Content = null;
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
            ScheduleHide();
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
