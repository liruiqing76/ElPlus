using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace ElPlus;

/// <summary>浮层外观主题（Tooltip / Popover 共用），对应 Element Plus 的 <c>effect</c>。</summary>
public enum ElPopupEffect
{
    /// <summary>深色底浅色字（Tooltip 默认）。</summary>
    Dark,

    /// <summary>浅色底深色字（Popover 默认）。</summary>
    Light,
}

/// <summary>
/// Element Plus 风格文字提示。用法：<c>&lt;el:ElTooltip Tip="更多说明"&gt;&lt;el:ElButton Content="悬停" /&gt;&lt;/el:ElTooltip&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>el-tooltip</c>：<see cref="ContentControl.Content"/> 是触发元素（默认插槽），
/// <see cref="Tip"/> 对应 <c>content</c>（因 WPF <c>Content</c> 已表示子元素而改名）；支持 12 方位、延迟、受控 <see cref="IsOpen"/>、
/// <see cref="Disabled"/>、<see cref="ShowArrow"/>、<see cref="Effect"/>、<see cref="Offset"/>、<see cref="Enterable"/>、
/// <see cref="RawContent"/>、<see cref="TriggerKeys"/> 与四种触发方式；浮层统一走 <see cref="OverlayManager"/>，箭头方向随翻转更新。
/// </para>
/// </summary>
public class ElTooltip : ContentControl
{
    private static readonly Key[] DefaultTriggerKeys = [Key.Enter, Key.Space];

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
        new FrameworkPropertyMetadata(OverlayPlacement.Bottom, OnOverlayOptionChanged));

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
        new FrameworkPropertyMetadata(true, OnOverlayOptionChanged));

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

    /// <summary>
    /// 浮层外观主题，默认 <see cref="ElPopupEffect.Dark"/>（与 Element Plus 一致）。
    /// 有意隐藏 <see cref="UIElement.EffectProperty"/>（位图效果）：提示气泡不支持在自身挂位图效果，需要阴影请套外层容器。
    /// </summary>
    public static new readonly DependencyProperty EffectProperty = DependencyProperty.Register(
        nameof(Effect),
        typeof(ElPopupEffect),
        typeof(ElTooltip),
        new FrameworkPropertyMetadata(ElPopupEffect.Dark));

    /// <summary>浮层与触发元素之间的间距（DIP）；默认 <see cref="double.NaN"/> 表示使用令牌 <c>ElTooltipOffset</c>（10）。</summary>
    public static readonly DependencyProperty OffsetProperty = DependencyProperty.Register(
        nameof(Offset),
        typeof(double),
        typeof(ElTooltip),
        new FrameworkPropertyMetadata(double.NaN, OnOverlayOptionChanged));

    /// <summary>鼠标是否可以移入提示气泡并保持显示，默认 true；设为 false 时气泡不响应鼠标命中，移出触发元素即隐藏。</summary>
    public static readonly DependencyProperty EnterableProperty = DependencyProperty.Register(
        nameof(Enterable),
        typeof(bool),
        typeof(ElTooltip),
        new FrameworkPropertyMetadata(true, OnEnterableChanged));

    /// <summary>
    /// 是否按原始内容呈现，默认 false。对应 Element Plus 的 <c>raw-content</c>（HTML 字符串）；
    /// WPF 无 HTML 渲染，等价行为是：为 true 时不再套用提示气泡的小字号与深色前景，按普通正文原样显示。
    /// </summary>
    public static readonly DependencyProperty RawContentProperty = DependencyProperty.Register(
        nameof(RawContent),
        typeof(bool),
        typeof(ElTooltip),
        new FrameworkPropertyMetadata(false));

    /// <summary>
    /// 点击触发方式下可用于切换显示的按键集合（对应 Element Plus 的 <c>trigger-keys</c>）；默认 null 等价于 Enter 与 Space。
    /// </summary>
    public static readonly DependencyProperty TriggerKeysProperty = DependencyProperty.Register(
        nameof(TriggerKeys),
        typeof(IList<Key>),
        typeof(ElTooltip),
        new FrameworkPropertyMetadata(null));

    /// <summary>浮层附加类名，默认 null；WPF 无 CSS 类，等价写入浮层表面 <see cref="FrameworkElement.Tag"/>。</summary>
    public static readonly DependencyProperty PopperClassProperty = DependencyProperty.Register(
        nameof(PopperClass),
        typeof(string),
        typeof(ElTooltip),
        new FrameworkPropertyMetadata(null, OnPopperClassChanged));

    /// <summary>保留 Element Plus <c>teleported</c> API，默认 true；WPF 端浮层始终挂载到窗口 AdornerLayer。</summary>
    public static readonly DependencyProperty TeleportedProperty = DependencyProperty.Register(
        nameof(Teleported),
        typeof(bool),
        typeof(ElTooltip),
        new FrameworkPropertyMetadata(true));

    /// <summary>保留 Element Plus <c>persistent</c> API，默认 true；WPF 端浮层关闭即释放表面内容。</summary>
    public static readonly DependencyProperty PersistentProperty = DependencyProperty.Register(
        nameof(Persistent),
        typeof(bool),
        typeof(ElTooltip),
        new FrameworkPropertyMetadata(true));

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

    /// <summary>浮层附加类名，默认 null。</summary>
    public string? PopperClass
    {
        get => (string?)GetValue(PopperClassProperty);
        set => SetValue(PopperClassProperty, value);
    }

    /// <summary>保留 Element Plus <c>teleported</c> API，默认 true。</summary>
    public bool Teleported
    {
        get => (bool)GetValue(TeleportedProperty);
        set => SetValue(TeleportedProperty, value);
    }

    /// <summary>保留 Element Plus <c>persistent</c> API，默认 true。</summary>
    public bool Persistent
    {
        get => (bool)GetValue(PersistentProperty);
        set => SetValue(PersistentProperty, value);
    }

    /// <summary>提示完成打开（浮层已显示）后触发。</summary>
    public event EventHandler? Opened;

    /// <summary>提示关闭后触发。</summary>
    public event EventHandler? Closed;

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

    /// <summary>浮层外观主题，默认 <see cref="ElPopupEffect.Dark"/>；有意隐藏 <see cref="UIElement.Effect"/>（位图效果）。</summary>
    public new ElPopupEffect Effect
    {
        get => (ElPopupEffect)GetValue(EffectProperty);
        set => SetValue(EffectProperty, value);
    }

    /// <summary>浮层与触发元素之间的间距（DIP）；NaN 表示使用令牌 <c>ElTooltipOffset</c>（10）。</summary>
    public double Offset
    {
        get => (double)GetValue(OffsetProperty);
        set => SetValue(OffsetProperty, value);
    }

    /// <summary>鼠标是否可以移入提示气泡并保持显示，默认 true。</summary>
    public bool Enterable
    {
        get => (bool)GetValue(EnterableProperty);
        set => SetValue(EnterableProperty, value);
    }

    /// <summary>是否按原始内容呈现（不套用气泡的小字号与深色前景），默认 false。</summary>
    public bool RawContent
    {
        get => (bool)GetValue(RawContentProperty);
        set => SetValue(RawContentProperty, value);
    }

    /// <summary>点击触发方式下可用于切换显示的按键集合；null 等价于 Enter 与 Space。</summary>
    public IList<Key>? TriggerKeys
    {
        get => (IList<Key>?)GetValue(TriggerKeysProperty);
        set => SetValue(TriggerKeysProperty, value);
    }

    /// <summary>当前打开的浮层句柄（未打开时为 null）。</summary>
    public OverlayHandle? Handle => _handle;

    /// <summary>构造函数：订阅触发事件与生命周期。</summary>
    public ElTooltip()
    {
        MouseEnter += OnTriggerMouseEnter;
        MouseLeave += OnTriggerMouseLeave;
        MouseLeftButtonUp += OnTriggerMouseLeftButtonUp;
        PreviewMouseLeftButtonUp += OnPreviewTriggerMouseLeftButtonUp;
        KeyDown += OnTriggerKeyDown;
        PreviewKeyDown += OnPreviewTriggerKeyDown;
        GotKeyboardFocus += OnTriggerGotKeyboardFocus;
        LostKeyboardFocus += OnTriggerLostKeyboardFocus;
        ContextMenuOpening += OnTriggerContextMenuOpening;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private static void OnOverlayOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElTooltip)d).RefreshOverlay();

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

    private static void OnPopperClassChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var tooltip = (ElTooltip)d;
        if (tooltip._surface is not null)
        {
            tooltip._surface.Tag = tooltip.PopperClass;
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

    private static void OnEnterableChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var tooltip = (ElTooltip)d;
        if (tooltip._surface is not null)
        {
            tooltip._surface.SetCurrentValue(IsHitTestVisibleProperty, (bool)e.NewValue);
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

        if (Enterable && _pointerOverPopup)
        {
            return;
        }

        ScheduleHide();
    }

    private bool _clickHandledInPreview;
    private bool _keyHandledInPreview;

    private void OnPreviewTriggerMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (Trigger != ElOverlayTrigger.Click || Disabled)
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

        if (Trigger != ElOverlayTrigger.Click || Disabled)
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

    private void OnPreviewTriggerKeyDown(object sender, KeyEventArgs e)
    {
        if (Trigger != ElOverlayTrigger.Click || Disabled)
        {
            return;
        }

        IList<Key> keys = TriggerKeys ?? DefaultTriggerKeys;
        if (!keys.Contains(e.Key))
        {
            return;
        }

        _keyHandledInPreview = true;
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

    private void OnTriggerKeyDown(object sender, KeyEventArgs e)
    {
        if (_keyHandledInPreview)
        {
            _keyHandledInPreview = false;
            return;
        }

        if (Trigger != ElOverlayTrigger.Click || Disabled)
        {
            return;
        }

        IList<Key> keys = TriggerKeys ?? DefaultTriggerKeys;
        if (!keys.Contains(e.Key))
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

        e.Handled = true;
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
            DataContext = this,
            IsHitTestVisible = Enterable,
            Tag = PopperClass,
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
            Offset = ResolveOffset(),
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
            surface.DataContext = null;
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
        Opened?.Invoke(this, EventArgs.Empty);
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
        Closed?.Invoke(this, EventArgs.Empty);
    }

    private void CleanupSurface()
    {
        if (_surface is not null)
        {
            _surface.Loaded -= OnSurfaceLoaded;
            _surface.MouseEnter -= OnSurfaceMouseEnter;
            _surface.MouseLeave -= OnSurfaceMouseLeave;
            _surface.Content = null;
            _surface.DataContext = null;
            _surface = null;
        }
    }

    private void OnSurfaceLoaded(object sender, RoutedEventArgs e) => ApplyArrow();

    private void OnSurfaceMouseEnter(object sender, MouseEventArgs e)
    {
        if (!Enterable)
        {
            return;
        }

        _pointerOverPopup = true;
        CancelTimer();
    }

    private void OnSurfaceMouseLeave(object sender, MouseEventArgs e)
    {
        _pointerOverPopup = false;
        if (Enterable && Trigger == ElOverlayTrigger.Hover && !Disabled)
        {
            ScheduleHide();
        }
    }

    private void OnPlacementChanged(object? sender, EventArgs e) => ApplyArrow();

    private double ResolveOffset()
    {
        var offset = Offset;
        return double.IsNaN(offset) || offset < 0 ? ReadToken("ElTooltipOffset", 10d) : offset;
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
        options.ShowArrow = ShowArrow;
        _surface.InvalidateMeasure();
        _surface.InvalidateArrange();
        ApplyArrow();
    }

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
