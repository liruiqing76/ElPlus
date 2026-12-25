using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using ElPlus.Icons;

namespace ElPlus;

/// <summary>
/// Element Plus 风格对话框。用法：<c>&lt;el:ElDialog IsOpen="{Binding Visible}" Title="提示"&gt;内容&lt;/el:ElDialog&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>el-dialog</c>：<see cref="IsOpen"/> 对应 <c>v-model</c>，<see cref="Title"/> 对应 <c>title</c>，
/// 内容即默认插槽；支持 <see cref="Fullscreen"/>、<see cref="CloseOnClickModal"/>、<see cref="CloseOnPressEscape"/>、
/// <see cref="ShowClose"/>、<see cref="Draggable"/>（拖拽标题栏移动）、异步 <see cref="BeforeClose"/>、
/// <see cref="Top"/> / <see cref="AlignCenter"/>、<see cref="DestroyOnClose"/>、<see cref="OpenDelay"/> / <see cref="CloseDelay"/>、
/// <see cref="LockScroll"/>、<see cref="Overflow"/>、<see cref="Footer"/> 与类名映射属性。
/// 对话框通过 <see cref="OverlayManager"/> 以模态视口定位显示，不创建新窗口；内容宽度用 <see cref="DialogWidth"/>
/// （避免隐藏 <see cref="FrameworkElement.Width"/>）。
/// </para>
/// </summary>
public class ElDialog : ContentControl
{
    /// <summary>浮层表面根边框部件名（属于 <c>ElDialogSurface</c> 样式模板）。</summary>
    public const string PartSurface = "PART_Surface";

    /// <summary>标题栏容器部件名（属于 <c>ElDialogSurface</c> 样式模板）。</summary>
    public const string PartHeader = "PART_Header";

    /// <summary>标题文本部件名（属于 <c>ElDialogSurface</c> 样式模板）。</summary>
    public const string PartTitle = "PART_Title";

    /// <summary>自定义标题区内容呈现器部件名（属于 <c>ElDialogSurface</c> 样式模板）。</summary>
    public const string PartHeaderContent = "PART_HeaderContent";

    /// <summary>关闭按钮部件名（属于 <c>ElDialogSurface</c> 样式模板）。</summary>
    public const string PartClose = "PART_Close";

    /// <summary>正文滚动区部件名（属于 <c>ElDialogSurface</c> 样式模板）。</summary>
    public const string PartBodyScroll = "PART_BodyScroll";

    /// <summary>正文内容呈现器部件名（属于 <c>ElDialogSurface</c> 样式模板）。</summary>
    public const string PartContent = "PART_Content";

    /// <summary>底部区内容呈现器部件名（属于 <c>ElDialogSurface</c> 样式模板）。</summary>
    public const string PartFooter = "PART_Footer";

    /// <summary>浮层根元素部件名（属于 <c>ElDialogSurface</c> 样式模板）。</summary>
    public const string PartRoot = "PART_Root";

    private OverlayHandle? _handle;
    private ContentControl? _surface;
    private ContentControl? _cachedSurface;
    private ButtonBase? _closeButton;
    private FrameworkElement? _header;
    private Window? _ownerWindow;
    private Window? _wheelWindow;
    private TranslateTransform? _dragTransform;
    private Point _dragStart;
    private double _dragOriginX;
    private double _dragOriginY;
    private double _dragBaseLeft;
    private double _dragBaseTop;
    private bool _dragging;
    private bool _suppressIsOpen;
    private bool _wheelAttached;
    private DispatcherTimer? _openTimer;
    private DispatcherTimer? _closeTimer;

    static ElDialog()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElDialog), new FrameworkPropertyMetadata(typeof(ElDialog)));
    }

    /// <summary>是否打开（双向绑定），默认 false。</summary>
    public static readonly DependencyProperty IsOpenProperty = DependencyProperty.Register(
        nameof(IsOpen),
        typeof(bool),
        typeof(ElDialog),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsOpenChanged));

    /// <summary>标题文本，默认 null（不显示标题文字，仍保留关闭按钮）。</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title),
        typeof(string),
        typeof(ElDialog),
        new FrameworkPropertyMetadata(null, OnTitleChanged));

    /// <summary>对话框宽度（DIP）；默认 NaN 表示使用令牌 <c>ElDialogDefaultWidth</c>（520）。</summary>
    public static readonly DependencyProperty DialogWidthProperty = DependencyProperty.Register(
        nameof(DialogWidth),
        typeof(double),
        typeof(ElDialog),
        new FrameworkPropertyMetadata(double.NaN, OnSurfaceOptionChanged));

    /// <summary>是否全屏显示，默认 false。</summary>
    public static readonly DependencyProperty FullscreenProperty = DependencyProperty.Register(
        nameof(Fullscreen),
        typeof(bool),
        typeof(ElDialog),
        new FrameworkPropertyMetadata(false, OnSurfaceOptionChanged));

    /// <summary>点击遮罩是否关闭，默认 true。</summary>
    public static readonly DependencyProperty CloseOnClickModalProperty = DependencyProperty.Register(
        nameof(CloseOnClickModal),
        typeof(bool),
        typeof(ElDialog),
        new FrameworkPropertyMetadata(true, OnOverlayOptionChanged));

    /// <summary>按 Esc 是否关闭，默认 true。</summary>
    public static readonly DependencyProperty CloseOnPressEscapeProperty = DependencyProperty.Register(
        nameof(CloseOnPressEscape),
        typeof(bool),
        typeof(ElDialog),
        new FrameworkPropertyMetadata(true, OnOverlayOptionChanged));

    /// <summary>是否显示右上角关闭按钮，默认 true。</summary>
    public static readonly DependencyProperty ShowCloseProperty = DependencyProperty.Register(
        nameof(ShowClose),
        typeof(bool),
        typeof(ElDialog),
        new FrameworkPropertyMetadata(true, OnSurfaceOptionChanged));

    /// <summary>自定义标题内容（等价 Element Plus header 插槽），默认 null。</summary>
    public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(
        nameof(Header), typeof(object), typeof(ElDialog),
        new FrameworkPropertyMetadata(null, OnSurfaceOptionChanged));

    /// <summary>自定义标题内容模板，默认 null。</summary>
    public static readonly DependencyProperty HeaderTemplateProperty = DependencyProperty.Register(
        nameof(HeaderTemplate), typeof(DataTemplate), typeof(ElDialog),
        new FrameworkPropertyMetadata(null, OnSurfaceOptionChanged));

    /// <summary>是否允许拖拽标题栏移动对话框，默认 false。</summary>
    public static readonly DependencyProperty DraggableProperty = DependencyProperty.Register(
        nameof(Draggable),
        typeof(bool),
        typeof(ElDialog),
        new FrameworkPropertyMetadata(false, OnSurfaceOptionChanged));

    /// <summary>是否使用模态遮罩（阻断下层交互），默认 true。</summary>
    public static readonly DependencyProperty ModalProperty = DependencyProperty.Register(
        nameof(Modal),
        typeof(bool),
        typeof(ElDialog),
        new FrameworkPropertyMetadata(true, OnModalChanged));

    /// <summary>关闭前询问的异步回调（返回 true 才关闭），默认 null；点击遮罩 / 按 Esc / 关闭按钮都会先询问。</summary>
    public static readonly DependencyProperty BeforeCloseProperty = DependencyProperty.Register(
        nameof(BeforeClose),
        typeof(Func<Task<bool>>),
        typeof(ElDialog),
        new FrameworkPropertyMetadata(null, OnOverlayOptionChanged));

    /// <summary>
    /// 对话框距视口顶部的距离（DIP），对应 Element Plus 的 <c>top</c>；默认 <see cref="double.NaN"/> 表示视口高度的 15%（与 Element Plus 默认 15vh 对齐）。
    /// <see cref="AlignCenter"/> 为 true 或 <see cref="Fullscreen"/> 为 true 时忽略此项。
    /// </summary>
    public static readonly DependencyProperty TopProperty = DependencyProperty.Register(
        nameof(Top),
        typeof(double),
        typeof(ElDialog),
        new FrameworkPropertyMetadata(double.NaN, OnOverlayOptionChanged));

    /// <summary>是否在视口中垂直居中显示，默认 false（对应 Element Plus 的 <c>align-center</c>）。</summary>
    public static readonly DependencyProperty AlignCenterProperty = DependencyProperty.Register(
        nameof(AlignCenter),
        typeof(bool),
        typeof(ElDialog),
        new FrameworkPropertyMetadata(false, OnOverlayOptionChanged));

    /// <summary>关闭时是否销毁表面（重新创建）；默认 false 表示复用表面实例。</summary>
    public static readonly DependencyProperty DestroyOnCloseProperty = DependencyProperty.Register(
        nameof(DestroyOnClose),
        typeof(bool),
        typeof(ElDialog),
        new FrameworkPropertyMetadata(false, OnDestroyOnCloseChanged));

    /// <summary>打开前延迟的毫秒数，默认 0（立即打开）。</summary>
    public static readonly DependencyProperty OpenDelayProperty = DependencyProperty.Register(
        nameof(OpenDelay),
        typeof(double),
        typeof(ElDialog),
        new FrameworkPropertyMetadata(0d));

    /// <summary>关闭前延迟的毫秒数，默认 0（立即关闭）。</summary>
    public static readonly DependencyProperty CloseDelayProperty = DependencyProperty.Register(
        nameof(CloseDelay),
        typeof(double),
        typeof(ElDialog),
        new FrameworkPropertyMetadata(0d));

    /// <summary>打开时是否锁定背景滚动（屏蔽对话框外的鼠标滚轮），默认 true（对应 Element Plus 的 <c>lock-scroll</c>）。</summary>
    public static readonly DependencyProperty LockScrollProperty = DependencyProperty.Register(
        nameof(LockScroll),
        typeof(bool),
        typeof(ElDialog),
        new FrameworkPropertyMetadata(true, OnLockScrollChanged));

    /// <summary>模态遮罩 / 表面附加类名，默认 null；WPF 无 CSS 类，等价写入表面 <see cref="FrameworkElement.Tag"/>。</summary>
    public static readonly DependencyProperty ModalClassProperty = DependencyProperty.Register(
        nameof(ModalClass),
        typeof(string),
        typeof(ElDialog),
        new FrameworkPropertyMetadata(null, OnSurfaceOptionChanged));

    /// <summary>标题栏附加类名，默认 null；等价写入标题栏 <see cref="FrameworkElement.Tag"/>。</summary>
    public static readonly DependencyProperty HeaderClassProperty = DependencyProperty.Register(
        nameof(HeaderClass),
        typeof(string),
        typeof(ElDialog),
        new FrameworkPropertyMetadata(null, OnSurfaceOptionChanged));

    /// <summary>正文区附加类名，默认 null；等价写入正文承载元素 <see cref="FrameworkElement.Tag"/>。</summary>
    public static readonly DependencyProperty BodyClassProperty = DependencyProperty.Register(
        nameof(BodyClass),
        typeof(string),
        typeof(ElDialog),
        new FrameworkPropertyMetadata(null, OnSurfaceOptionChanged));

    /// <summary>页脚区附加类名，默认 null；等价写入页脚承载元素 <see cref="FrameworkElement.Tag"/>。</summary>
    public static readonly DependencyProperty FooterClassProperty = DependencyProperty.Register(
        nameof(FooterClass),
        typeof(string),
        typeof(ElDialog),
        new FrameworkPropertyMetadata(null, OnSurfaceOptionChanged));

    /// <summary>正文超出可视高度时是否启用内部滚动，默认 false（对应 Element Plus 的 <c>overflow</c>）。</summary>
    public static readonly DependencyProperty OverflowProperty = DependencyProperty.Register(
        nameof(Overflow),
        typeof(bool),
        typeof(ElDialog),
        new FrameworkPropertyMetadata(false, OnSurfaceOptionChanged));

    /// <summary>页脚内容（字符串或 UIElement），默认 null（不显示页脚区）。</summary>
    public static readonly DependencyProperty FooterProperty = DependencyProperty.Register(
        nameof(Footer),
        typeof(object),
        typeof(ElDialog),
        new FrameworkPropertyMetadata(null, OnSurfaceOptionChanged));

    /// <summary>右上角关闭按钮图标几何（通常来自 <see cref="ElIcons"/>），默认 <see cref="ElIcons.Close"/>。</summary>
    public static readonly DependencyProperty CloseIconProperty = DependencyProperty.Register(
        nameof(CloseIcon),
        typeof(Geometry),
        typeof(ElDialog),
        new FrameworkPropertyMetadata(ElIcons.Close));

    /// <summary>是否打开（双向绑定），默认 false。</summary>
    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <summary>标题文本，默认 null。</summary>
    public string? Title
    {
        get => (string?)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>对话框宽度（DIP）；NaN 表示使用令牌 <c>ElDialogDefaultWidth</c>。</summary>
    public double DialogWidth
    {
        get => (double)GetValue(DialogWidthProperty);
        set => SetValue(DialogWidthProperty, value);
    }

    /// <summary>是否全屏显示，默认 false。</summary>
    public bool Fullscreen
    {
        get => (bool)GetValue(FullscreenProperty);
        set => SetValue(FullscreenProperty, value);
    }

    /// <summary>点击遮罩是否关闭，默认 true。</summary>
    public bool CloseOnClickModal
    {
        get => (bool)GetValue(CloseOnClickModalProperty);
        set => SetValue(CloseOnClickModalProperty, value);
    }

    /// <summary>按 Esc 是否关闭，默认 true。</summary>
    public bool CloseOnPressEscape
    {
        get => (bool)GetValue(CloseOnPressEscapeProperty);
        set => SetValue(CloseOnPressEscapeProperty, value);
    }

    /// <summary>是否显示右上角关闭按钮，默认 true。</summary>
    public bool ShowClose
    {
        get => (bool)GetValue(ShowCloseProperty);
        set => SetValue(ShowCloseProperty, value);
    }

    /// <summary>是否允许拖拽标题栏移动对话框，默认 false。</summary>
    public bool Draggable
    {
        get => (bool)GetValue(DraggableProperty);
        set => SetValue(DraggableProperty, value);
    }

    /// <summary>自定义标题内容，默认 null。</summary>
    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    /// <summary>自定义标题内容模板，默认 null。</summary>
    public DataTemplate? HeaderTemplate
    {
        get => (DataTemplate?)GetValue(HeaderTemplateProperty);
        set => SetValue(HeaderTemplateProperty, value);
    }

    /// <summary>是否使用模态遮罩，默认 true。</summary>
    public bool Modal
    {
        get => (bool)GetValue(ModalProperty);
        set => SetValue(ModalProperty, value);
    }

    /// <summary>关闭前询问的异步回调，默认 null。</summary>
    public Func<Task<bool>>? BeforeClose
    {
        get => (Func<Task<bool>>?)GetValue(BeforeCloseProperty);
        set => SetValue(BeforeCloseProperty, value);
    }

    /// <summary>对话框距视口顶部的距离（DIP）；NaN 表示视口高度的 15%。</summary>
    public double Top
    {
        get => (double)GetValue(TopProperty);
        set => SetValue(TopProperty, value);
    }

    /// <summary>是否在视口中垂直居中显示，默认 false。</summary>
    public bool AlignCenter
    {
        get => (bool)GetValue(AlignCenterProperty);
        set => SetValue(AlignCenterProperty, value);
    }

    /// <summary>关闭时是否销毁表面（下次打开重新创建），默认 false。</summary>
    public bool DestroyOnClose
    {
        get => (bool)GetValue(DestroyOnCloseProperty);
        set => SetValue(DestroyOnCloseProperty, value);
    }

    /// <summary>打开前延迟的毫秒数，默认 0。</summary>
    public double OpenDelay
    {
        get => (double)GetValue(OpenDelayProperty);
        set => SetValue(OpenDelayProperty, value);
    }

    /// <summary>关闭前延迟的毫秒数，默认 0。</summary>
    public double CloseDelay
    {
        get => (double)GetValue(CloseDelayProperty);
        set => SetValue(CloseDelayProperty, value);
    }

    /// <summary>打开时是否锁定背景滚动，默认 true。</summary>
    public bool LockScroll
    {
        get => (bool)GetValue(LockScrollProperty);
        set => SetValue(LockScrollProperty, value);
    }

    /// <summary>模态遮罩 / 表面附加类名，默认 null。</summary>
    public string? ModalClass
    {
        get => (string?)GetValue(ModalClassProperty);
        set => SetValue(ModalClassProperty, value);
    }

    /// <summary>标题栏附加类名，默认 null。</summary>
    public string? HeaderClass
    {
        get => (string?)GetValue(HeaderClassProperty);
        set => SetValue(HeaderClassProperty, value);
    }

    /// <summary>正文区附加类名，默认 null。</summary>
    public string? BodyClass
    {
        get => (string?)GetValue(BodyClassProperty);
        set => SetValue(BodyClassProperty, value);
    }

    /// <summary>页脚区附加类名，默认 null。</summary>
    public string? FooterClass
    {
        get => (string?)GetValue(FooterClassProperty);
        set => SetValue(FooterClassProperty, value);
    }

    /// <summary>正文超出可视高度时是否启用内部滚动，默认 false。</summary>
    public bool Overflow
    {
        get => (bool)GetValue(OverflowProperty);
        set => SetValue(OverflowProperty, value);
    }

    /// <summary>页脚内容（字符串或 UIElement），默认 null。</summary>
    public object? Footer
    {
        get => GetValue(FooterProperty);
        set => SetValue(FooterProperty, value);
    }

    /// <summary>右上角关闭按钮图标几何，默认 <see cref="ElIcons.Close"/>。</summary>
    public Geometry? CloseIcon
    {
        get => (Geometry?)GetValue(CloseIconProperty);
        set => SetValue(CloseIconProperty, value);
    }

    /// <summary>对话框完成打开（已进入可视树并完成首次布局）后触发。</summary>
    public event EventHandler? Opened;

    /// <summary>对话框关闭后触发。</summary>
    public event EventHandler? Closed;

    /// <summary>当前打开的浮层句柄（未打开时为 null）。</summary>
    public OverlayHandle? Handle => _handle;

    /// <inheritdoc />
    protected override System.Windows.Automation.Peers.AutomationPeer OnCreateAutomationPeer() =>
        new ElDialogAutomationPeer(this);

    /// <summary>构造函数：订阅生命周期。</summary>
    public ElDialog()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>
    /// 请求关闭对话框：先执行 <see cref="BeforeClose"/>，允许关闭才真正关闭（<see cref="CloseDelay"/> 大于 0 时延迟关闭）。
    /// </summary>
    /// <returns>true 表示已关闭；false 表示被 <see cref="BeforeClose"/> 拒绝。</returns>
    public async Task<bool> CloseAsync()
    {
        if (_handle is null)
        {
            CancelTimers();
            SetIsOpenSilently(false);
            return true;
        }

        if (BeforeClose is { } callback)
        {
            bool allow;
            try
            {
                allow = await callback();
            }
            catch (Exception)
            {
                allow = false;
            }

            if (!allow)
            {
                return false;
            }
        }

        if (CloseDelay > 0)
        {
            await DelayAsync(CloseDelay);
        }

        if (_handle is { } handle)
        {
            handle.Close();
            return true;
        }

        return true;
    }

    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dialog = (ElDialog)d;
        if (dialog._suppressIsOpen)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            dialog.ScheduleOpen();
        }
        else
        {
            dialog.ScheduleClose();
        }
    }

    private static void OnTitleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElDialog)d).UpdateParts();

    private static void OnSurfaceOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dialog = (ElDialog)d;
        dialog.UpdateParts();
        if (dialog._surface is not null && dialog._ownerWindow is not null)
        {
            dialog.UpdateSurfaceSize(dialog._ownerWindow);
            dialog.RefreshOverlayOptions();
        }
    }

    private static void OnOverlayOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElDialog)d).RefreshOverlayOptions();

    private static void OnModalChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dialog = (ElDialog)d;
        if (dialog._handle is not null)
        {
            dialog.ReopenOverlay();
        }
    }

    private static void OnDestroyOnCloseChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dialog = (ElDialog)d;
        if (dialog.DestroyOnClose && dialog._cachedSurface is not null)
        {
            DestroySurface(dialog._cachedSurface);
            dialog._cachedSurface = null;
        }
    }

    private static void OnLockScrollChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElDialog)d).UpdateLockScroll(((ElDialog)d)._ownerWindow);

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (IsOpen && _handle is null && _openTimer is null)
        {
            ScheduleOpen();
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        CancelTimers();
        CloseCore();
        UpdateLockScroll(null);
    }

    private void ScheduleOpen()
    {
        CancelTimers();
        if (_handle is not null)
        {
            return;
        }

        if (OpenDelay > 0)
        {
            _openTimer = CreateTimer(OpenDelay, () =>
            {
                _openTimer = null;
                if (IsOpen)
                {
                    OpenCore();
                }
            });
        }
        else
        {
            OpenCore();
        }
    }

    private void RefreshOverlayOptions()
    {
        if (_handle is not { } handle || _surface is null || _ownerWindow is not { } window)
        {
            return;
        }

        var fresh = BuildOptions(window);
        var options = handle.Options;
        options.Placement = fresh.Placement;
        options.Offset = fresh.Offset;
        options.Padding = fresh.Padding;
        options.Flip = fresh.Flip;
        options.ShowArrow = fresh.ShowArrow;
        options.DismissOnClickOutside = fresh.DismissOnClickOutside;
        options.DismissOnEscape = fresh.DismissOnEscape;
        options.BeforeClose = fresh.BeforeClose;
        _surface.InvalidateMeasure();
        _surface.InvalidateArrange();
    }

    private void ReopenOverlay()
    {
        if (_handle is not { } handle || _ownerWindow is null)
        {
            return;
        }

        _handle = null;
        handle.Closed -= OnOverlayClosed;
        _ownerWindow.SizeChanged -= OnWindowSizeChanged;
        handle.Close();
        CleanupSurface();
        OpenCore(raiseOpened: false);
    }

    private void ScheduleClose()
    {
        CancelTimers();
        if (CloseDelay > 0)
        {
            _closeTimer = CreateTimer(CloseDelay, () =>
            {
                _closeTimer = null;
                CloseCore();
            });
        }
        else
        {
            CloseCore();
        }
    }

    private void OpenCore(bool raiseOpened = true)
    {
        if (_handle is not null)
        {
            return;
        }

        if (!IsLoaded || Window.GetWindow(this) is not { IsLoaded: true } window)
        {
            return;
        }

        var surface = AcquireSurface();
        surface.ApplyTemplate();
        _surface = surface;
        _ownerWindow = window;
        surface.Loaded += OnSurfaceLoaded;

        var options = BuildOptions(window);

        OverlayHandle handle;
        try
        {
            handle = OverlayManager.Show(this, surface, options);
        }
        catch (InvalidOperationException)
        {
            surface.Loaded -= OnSurfaceLoaded;
            _surface = null;
            _ownerWindow = null;
            CacheSurface(surface);
            return;
        }

        _handle = handle;
        handle.Closed += OnOverlayClosed;
        window.SizeChanged += OnWindowSizeChanged;
        UpdateSurfaceSize(window);
        UpdateParts();
        UpdateLockScroll(window);

        Dispatcher.BeginInvoke(
            DispatcherPriority.Loaded,
            new Action(() =>
            {
                if (raiseOpened && _handle is not null)
                {
                    Opened?.Invoke(this, EventArgs.Empty);
                }
            }));
    }

    private OverlayOptions BuildOptions(Window window)
    {
        var fullscreen = Fullscreen;
        var centered = fullscreen || AlignCenter;
        var placement = centered ? OverlayPlacement.ViewportCenter : OverlayPlacement.ViewportTop;
        var offset = 0d;
        if (!centered)
        {
            offset = Top;
            if (double.IsNaN(offset) || offset < 0)
            {
                var rootHeight = (window.Content as FrameworkElement)?.ActualHeight ?? 0d;
                offset = rootHeight * 0.15;
            }
        }

        return new OverlayOptions
        {
            Placement = placement,
            Offset = offset,
            Padding = fullscreen ? 0 : 4,
            Flip = false,
            ShowArrow = false,
            Modal = Modal,
            DismissOnClickOutside = CloseOnClickModal,
            DismissOnEscape = CloseOnPressEscape,
            FocusTrap = true,
            RestoreFocus = true,
            OpeningDuration = ReadToken("ElOverlayEnterDuration", 160d),
            BeforeClose = BuildBeforeClose(),
        };
    }

    private Func<Task<bool>>? BuildBeforeClose()
    {
        if (BeforeClose is null && CloseDelay <= 0)
        {
            return null;
        }

        return async () =>
        {
            if (BeforeClose is { } callback)
            {
                bool allow;
                try
                {
                    allow = await callback();
                }
                catch (Exception)
                {
                    allow = false;
                }

                if (!allow)
                {
                    return false;
                }
            }

            if (CloseDelay > 0)
            {
                await DelayAsync(CloseDelay);
            }

            return true;
        };
    }

    private void CloseCore()
    {
        if (_handle is { } handle)
        {
            handle.Close();
        }
    }

    private ContentControl AcquireSurface()
    {
        if (!DestroyOnClose && _cachedSurface is not null)
        {
            var cached = _cachedSurface;
            _cachedSurface = null;
            cached.RenderTransform = null;
            return cached;
        }

        if (_cachedSurface is not null)
        {
            DestroySurface(_cachedSurface);
            _cachedSurface = null;
        }

        var surface = new ContentControl { DataContext = this };
        if (TryFindResource("ElDialogSurface") is Style style)
        {
            surface.Style = style;
        }

        return surface;
    }

    private void CacheSurface(ContentControl surface)
    {
        if (DestroyOnClose)
        {
            DestroySurface(surface);
            _cachedSurface = null;
            return;
        }

        _cachedSurface = surface;
    }

    private static void DestroySurface(ContentControl surface)
    {
        // 断开与 ElDialog 的绑定，释放 Content / Footer 对子元素的引用，下次打开重新挂载
        surface.DataContext = null;
        surface.Content = null;
    }

    private void OnOverlayClosed(object? sender, EventArgs e)
    {
        if (sender is OverlayHandle handle)
        {
            handle.Closed -= OnOverlayClosed;
        }

        _handle = null;
        if (_ownerWindow is not null)
        {
            _ownerWindow.SizeChanged -= OnWindowSizeChanged;
        }

        UpdateLockScroll(null);
        _ownerWindow = null;
        CleanupSurface();
        SetIsOpenSilently(false);
        Closed?.Invoke(this, EventArgs.Empty);
    }

    private void CleanupSurface()
    {
        if (_surface is not null)
        {
            _surface.Loaded -= OnSurfaceLoaded;
        }

        if (_closeButton is not null)
        {
            _closeButton.Click -= OnCloseButtonClick;
            _closeButton = null;
        }

        if (_header is not null)
        {
            _header.MouseLeftButtonDown -= OnHeaderMouseLeftButtonDown;
            _header.MouseMove -= OnHeaderMouseMove;
            _header.MouseLeftButtonUp -= OnHeaderMouseLeftButtonUp;
            _header = null;
        }

        _dragging = false;
        _dragTransform = null;
        if (_surface is not null)
        {
            _surface.RenderTransform = null;
            CacheSurface(_surface);
        }

        _surface = null;
    }

    private void OnSurfaceLoaded(object sender, RoutedEventArgs e)
    {
        UpdateSurfaceSize(_ownerWindow);
        UpdateParts();
    }

    private void OnWindowSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (_surface is not null)
        {
            UpdateSurfaceSize(_ownerWindow);
        }
    }

    private void UpdateSurfaceSize(Window? window)
    {
        if (_surface is null || window is null)
        {
            return;
        }

        if (Fullscreen && window.Content is FrameworkElement root)
        {
            _surface.Width = root.ActualWidth;
            _surface.Height = root.ActualHeight;
            return;
        }

        _surface.Height = double.NaN;
        var width = DialogWidth;
        if (double.IsNaN(width) || width <= 0)
        {
            width = ReadToken("ElDialogDefaultWidth", 520d);
        }

        _surface.Width = width;
    }

    private void UpdateParts()
    {
        var surface = _surface;
        if (surface?.Template is not { } template)
        {
            return;
        }

        if (_closeButton is null && template.FindName(PartClose, surface) is ButtonBase close)
        {
            _closeButton = close;
            close.Click += OnCloseButtonClick;
            System.Windows.Automation.AutomationProperties.SetName(close, ElLocale.For(this).CloseDialogText);
        }

        if (_closeButton is not null)
        {
            _closeButton.Visibility = ShowClose ? Visibility.Visible : Visibility.Collapsed;
        }

        var hasHeader = Header is not null;
        if (template.FindName(PartTitle, surface) is TextBlock title)
        {
            title.Text = Title ?? string.Empty;
            title.Visibility = hasHeader || string.IsNullOrEmpty(Title) ? Visibility.Collapsed : Visibility.Visible;
        }

        if (template.FindName(PartHeaderContent, surface) is ContentPresenter headerContent)
        {
            headerContent.Content = hasHeader ? Header : null;
            headerContent.ContentTemplate = HeaderTemplate;
            headerContent.Visibility = hasHeader ? Visibility.Visible : Visibility.Collapsed;
        }

        if (_header is null && template.FindName(PartHeader, surface) is FrameworkElement header)
        {
            _header = header;
            header.MouseLeftButtonDown += OnHeaderMouseLeftButtonDown;
            header.MouseMove += OnHeaderMouseMove;
            header.MouseLeftButtonUp += OnHeaderMouseLeftButtonUp;
        }

        if (_header is not null)
        {
            _header.Tag = HeaderClass;
        }

        if (template.FindName(PartContent, surface) is FrameworkElement body)
        {
            body.Tag = BodyClass;
        }

        if (template.FindName(PartFooter, surface) is ContentPresenter footer)
        {
            footer.Tag = FooterClass;
            footer.Visibility = Footer is null ? Visibility.Collapsed : Visibility.Visible;
        }

        if (template.FindName(PartBodyScroll, surface) is ScrollViewer scroll)
        {
            scroll.VerticalScrollBarVisibility = Overflow ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;
        }

        surface.Tag = ModalClass;
    }

    private async void OnCloseButtonClick(object sender, RoutedEventArgs e)
    {
        await CloseAsync();
    }

    private void OnHeaderMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (!Draggable || _surface is null || _header is null)
        {
            return;
        }

        _dragging = true;
        _dragStart = e.GetPosition(_surface);
        _dragTransform = _surface.RenderTransform as TranslateTransform ?? new TranslateTransform();
        _surface.RenderTransform = _dragTransform;
        _dragOriginX = _dragTransform.X;
        _dragOriginY = _dragTransform.Y;
        if (_ownerWindow?.Content is FrameworkElement root)
        {
            var position = _surface.TranslatePoint(new Point(0, 0), root);
            _dragBaseLeft = position.X - _dragOriginX;
            _dragBaseTop = position.Y - _dragOriginY;
        }
        else
        {
            _dragBaseLeft = double.NaN;
            _dragBaseTop = double.NaN;
        }

        _header.CaptureMouse();
        e.Handled = true;
    }

    private void OnHeaderMouseMove(object sender, MouseEventArgs e)
    {
        if (!_dragging || _surface is null || _dragTransform is null || e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }

        var current = e.GetPosition(_surface);
        var nextX = _dragOriginX + (current.X - _dragStart.X);
        var nextY = _dragOriginY + (current.Y - _dragStart.Y);
        if (_ownerWindow?.Content is FrameworkElement root && !double.IsNaN(_dragBaseLeft) && !double.IsNaN(_dragBaseTop))
        {
            var minX = -_dragBaseLeft;
            var maxX = Math.Max(minX, root.ActualWidth - _surface.ActualWidth - _dragBaseLeft);
            var minY = -_dragBaseTop;
            var maxY = Math.Max(minY, root.ActualHeight - _surface.ActualHeight - _dragBaseTop);
            nextX = Math.Clamp(nextX, minX, maxX);
            nextY = Math.Clamp(nextY, minY, maxY);
        }

        _dragTransform.X = nextX;
        _dragTransform.Y = nextY;
    }

    private void OnHeaderMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_dragging)
        {
            return;
        }

        _dragging = false;
        _header?.ReleaseMouseCapture();
    }

    private void UpdateLockScroll(Window? window)
    {
        if (LockScroll && window is not null)
        {
            if (!_wheelAttached)
            {
                window.PreviewMouseWheel += OnPreviewMouseWheel;
                _wheelWindow = window;
                _wheelAttached = true;
            }
        }
        else if (_wheelAttached)
        {
            if (_wheelWindow is not null)
            {
                _wheelWindow.PreviewMouseWheel -= OnPreviewMouseWheel;
            }

            _wheelWindow = null;
            _wheelAttached = false;
        }
    }

    private void OnPreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (_surface is not null && e.OriginalSource is DependencyObject source && IsInside(source, _surface))
        {
            return;
        }

        e.Handled = true;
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
            action();
        };
        timer.Start();
        return timer;
    }

    private void CancelTimers()
    {
        _openTimer?.Stop();
        _openTimer = null;
        _closeTimer?.Stop();
        _closeTimer = null;
    }

    private Task<bool> DelayAsync(double milliseconds)
    {
        if (milliseconds <= 0)
        {
            return Task.FromResult(true);
        }

        var tcs = new TaskCompletionSource<bool>();
        var timer = new DispatcherTimer(DispatcherPriority.Normal, Dispatcher)
        {
            Interval = TimeSpan.FromMilliseconds(milliseconds),
        };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            tcs.TrySetResult(true);
        };
        timer.Start();
        return tcs.Task;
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
