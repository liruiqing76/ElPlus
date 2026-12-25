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
/// 支持触发方式、受控 <see cref="IsOpen"/>、箭头随翻转更新、<see cref="Width"/>、<see cref="Effect"/>、
/// <see cref="ShowAfter"/> / <see cref="HideAfter"/>、<see cref="Offset"/>、<see cref="Enterable"/>，
/// 浮层统一走 <see cref="OverlayManager"/>。
/// </para>
/// </summary>
public class ElPopover : ContentControl
{
    /// <summary>浮层表面根边框部件名（属于 <c>ElPopoverSurface</c> 样式模板）。</summary>
    public const string PartSurface = "PART_Surface";

    /// <summary>标题文本部件名（属于 <c>ElPopoverSurface</c> 样式模板）。</summary>
    public const string PartTitle = "PART_Title";

    /// <summary>正文内容呈现器部件名（<c>ElPopoverSurface</c> 与默认模板中同名）。</summary>
    public const string PartContent = "PART_Content";

    /// <summary>箭头图形部件名（属于 <c>ElPopoverSurface</c> 样式模板）。</summary>
    public const string PartArrow = "PART_Arrow";

    /// <summary>浮层根元素部件名（属于默认模板）。</summary>
    public const string PartRoot = "PART_Root";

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
        new FrameworkPropertyMetadata(OverlayPlacement.Bottom, OnOverlayOptionChanged));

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
        new FrameworkPropertyMetadata(true, OnOverlayOptionChanged));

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

    /// <summary>
    /// 弹出框宽度（DIP），对应 Element Plus 的 <c>width</c>；默认 <see cref="double.NaN"/> 表示不设固定宽度（由最小宽度令牌与内容决定）。
    /// 有意隐藏 <see cref="FrameworkElement.WidthProperty"/>：该值只作用于浮层表面，不改变触发元素自身宽度。
    /// </summary>
    public static new readonly DependencyProperty WidthProperty = DependencyProperty.Register(
        nameof(Width),
        typeof(double),
        typeof(ElPopover),
        new FrameworkPropertyMetadata(double.NaN, OnWidthChanged));

    /// <summary>
    /// 浮层外观主题，默认 <see cref="ElPopupEffect.Light"/>。
    /// 有意隐藏 <see cref="UIElement.EffectProperty"/>（位图效果）：弹出框不支持在自身挂位图效果，需要阴影请套外层容器。
    /// </summary>
    public static new readonly DependencyProperty EffectProperty = DependencyProperty.Register(
        nameof(Effect),
        typeof(ElPopupEffect),
        typeof(ElPopover),
        new FrameworkPropertyMetadata(ElPopupEffect.Light));

    /// <summary>悬停触发后延迟显示的毫秒数，默认 0（立即显示）。</summary>
    public static readonly DependencyProperty ShowAfterProperty = DependencyProperty.Register(
        nameof(ShowAfter),
        typeof(double),
        typeof(ElPopover),
        new FrameworkPropertyMetadata(0d));

    /// <summary>移出后延迟隐藏的毫秒数，默认 200；小于等于 0 立即隐藏。</summary>
    public static readonly DependencyProperty HideAfterProperty = DependencyProperty.Register(
        nameof(HideAfter),
        typeof(double),
        typeof(ElPopover),
        new FrameworkPropertyMetadata(200d));

    /// <summary>浮层与触发元素之间的间距（DIP）；默认 <see cref="double.NaN"/> 表示使用令牌 <c>ElPopoverOffset</c>（10）。</summary>
    public static readonly DependencyProperty OffsetProperty = DependencyProperty.Register(
        nameof(Offset),
        typeof(double),
        typeof(ElPopover),
        new FrameworkPropertyMetadata(double.NaN, OnOverlayOptionChanged));

    /// <summary>鼠标是否可以移入弹出框并保持显示，默认 true；设为 false 时气泡不响应鼠标命中，移出触发元素即隐藏。</summary>
    public static readonly DependencyProperty EnterableProperty = DependencyProperty.Register(
        nameof(Enterable),
        typeof(bool),
        typeof(ElPopover),
        new FrameworkPropertyMetadata(true, OnEnterableChanged));

    /// <summary>浮层附加类名，默认 null；WPF 无 CSS 类，等价写入浮层表面 <see cref="FrameworkElement.Tag"/>。</summary>
    public static readonly DependencyProperty PopperClassProperty = DependencyProperty.Register(
        nameof(PopperClass),
        typeof(string),
        typeof(ElPopover),
        new FrameworkPropertyMetadata(null, OnPopperClassChanged));

    /// <summary>保留 Element Plus <c>teleported</c> API，默认 true；WPF 端浮层始终挂载到窗口 AdornerLayer。</summary>
    public static readonly DependencyProperty TeleportedProperty = DependencyProperty.Register(
        nameof(Teleported),
        typeof(bool),
        typeof(ElPopover),
        new FrameworkPropertyMetadata(true));

    /// <summary>保留 Element Plus <c>persistent</c> API，默认 true；WPF 端浮层关闭即释放表面内容。</summary>
    public static readonly DependencyProperty PersistentProperty = DependencyProperty.Register(
        nameof(Persistent),
        typeof(bool),
        typeof(ElPopover),
        new FrameworkPropertyMetadata(true));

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

    /// <summary>浮层完成打开后触发。</summary>
    public event EventHandler? Opened;

    /// <summary>浮层关闭后触发。</summary>
    public event EventHandler? Closed;

    /// <summary>弹出框宽度（DIP）；NaN 表示不设固定宽度。有意隐藏 <see cref="FrameworkElement.Width"/>，只作用于浮层表面。</summary>
    public new double Width
    {
        get => (double)GetValue(WidthProperty);
        set => SetValue(WidthProperty, value);
    }

    /// <summary>浮层外观主题，默认 <see cref="ElPopupEffect.Light"/>；有意隐藏 <see cref="UIElement.Effect"/>（位图效果）。</summary>
    public new ElPopupEffect Effect
    {
        get => (ElPopupEffect)GetValue(EffectProperty);
        set => SetValue(EffectProperty, value);
    }

    /// <summary>悬停延迟显示毫秒数，默认 0。</summary>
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

    /// <summary>浮层与触发元素之间的间距（DIP）；NaN 表示使用令牌 <c>ElPopoverOffset</c>（10）。</summary>
    public double Offset
    {
        get => (double)GetValue(OffsetProperty);
        set => SetValue(OffsetProperty, value);
    }

    /// <summary>鼠标是否可以移入弹出框并保持显示，默认 true。</summary>
    public bool Enterable
    {
        get => (bool)GetValue(EnterableProperty);
        set => SetValue(EnterableProperty, value);
    }

    /// <summary>当前打开的浮层句柄（未打开时为 null）。</summary>
    public OverlayHandle? Handle => _handle;

    /// <summary>构造函数：订阅触发事件与生命周期。</summary>
    public ElPopover()
    {
        MouseEnter += OnTriggerMouseEnter;
        MouseLeave += OnTriggerMouseLeave;
        MouseLeftButtonUp += OnTriggerMouseLeftButtonUp;
        PreviewMouseLeftButtonUp += OnPreviewTriggerMouseLeftButtonUp;
        GotKeyboardFocus += OnTriggerGotKeyboardFocus;
        LostKeyboardFocus += OnTriggerLostKeyboardFocus;
        ContextMenuOpening += OnTriggerContextMenuOpening;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private static void OnTitleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElPopover)d).UpdateTitleVisibility();

    private static void OnOverlayOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElPopover)d).RefreshOverlay();

    private static void OnDisabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var popover = (ElPopover)d;
        if ((bool)e.NewValue)
        {
            popover.CancelTimer();
            popover.ClosePopup();
        }
    }

    private static void OnPopperClassChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var popover = (ElPopover)d;
        if (popover._surface is not null)
        {
            popover._surface.Tag = popover.PopperClass;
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

    private static void OnWidthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElPopover)d).UpdateSurfaceWidth();

    private static void OnEnterableChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var popover = (ElPopover)d;
        if (popover._surface is not null)
        {
            popover._surface.SetCurrentValue(IsHitTestVisibleProperty, (bool)e.NewValue);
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
        if (Trigger != ElOverlayTrigger.Hover || Disabled || (Enterable && _pointerOverPopup))
        {
            return;
        }

        ScheduleHide();
    }

    private bool _clickHandledInPreview;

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

        if (!IsLoaded || Window.GetWindow(this) is not { IsLoaded: true })
        {
            return;
        }

        var surface = new ContentControl
        {
            DataContext = this,
            IsHitTestVisible = Enterable,
            Tag = PopperClass,
        };
        if (TryFindResource(SurfaceStyleKey) is Style style)
        {
            surface.Style = style;
        }

        surface.ApplyTemplate();
        _surface = surface;
        UpdateSurfaceWidth();
        UpdateTitleVisibility();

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

    /// <summary>浮层表面样式资源键；派生控件（如 <see cref="ElPopconfirm"/>）可覆盖以提供自定义浮层模板。</summary>
    protected virtual string SurfaceStyleKey => "ElPopoverSurface";

    /// <summary>关闭当前浮层（不改变受控属性以外的状态，由浮层关闭回调统一收尾）。</summary>
    protected void ClosePopup()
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
        return double.IsNaN(offset) || offset < 0 ? ReadToken("ElPopoverOffset", 10d) : offset;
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

    private void UpdateSurfaceWidth()
    {
        if (_surface is null)
        {
            return;
        }

        _surface.Width = Width > 0 ? Width : double.NaN;
    }

    private void UpdateTitleVisibility()
    {
        if (_surface is { } surface && surface.Template is { } template && template.FindName(PartTitle, surface) is TextBlock title)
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
