using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using ElPlus.Icons;

namespace ElPlus;

/// <summary>抽屉展开方向，对应 Element Plus <c>el-drawer</c> 的 <c>direction</c>。</summary>
public enum ElDrawerDirection
{
    /// <summary>从左侧展开。</summary>
    Left,

    /// <summary>从右侧展开（默认）。</summary>
    Right,

    /// <summary>从顶部展开。</summary>
    Top,

    /// <summary>从底部展开。</summary>
    Bottom,
}

/// <summary>
/// Element Plus 风格抽屉。用法：<c>&lt;el:ElDrawer IsOpen="{Binding Visible}" Title="详情"&gt;内容&lt;/el:ElDrawer&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>el-drawer</c>：<see cref="IsOpen"/> 对应 <c>v-model</c>，<see cref="Direction"/> 对应 <c>direction</c>，
/// <see cref="Size"/> 对应 <c>size</c>（DIP）；支持模态遮罩、点遮罩 / Esc 关闭、异步 <see cref="BeforeClose"/> 与嵌套；
/// 支持 <see cref="WithHeader"/>、<see cref="DestroyOnClose"/>、<see cref="AppendToBody"/>、<see cref="LockScroll"/>、
/// <see cref="OpenDelay"/> / <see cref="CloseDelay"/>、<see cref="Resizable"/>、<see cref="Footer"/> 与类名映射属性。
/// 通过 <see cref="OverlayManager"/> 的视口贴边定位显示，不创建新窗口。
/// </para>
/// </summary>
public class ElDrawer : ContentControl
{
    /// <summary>浮层表面根边框部件名（属于 <c>ElDrawerSurface</c> 样式模板）。</summary>
    public const string PartSurface = "PART_Surface";

    /// <summary>标题栏容器部件名（属于 <c>ElDrawerSurface</c> 样式模板）。</summary>
    public const string PartHeader = "PART_Header";

    /// <summary>标题文本部件名（属于 <c>ElDrawerSurface</c> 样式模板）。</summary>
    public const string PartTitle = "PART_Title";

    /// <summary>自定义标题区内容呈现器部件名（属于 <c>ElDrawerSurface</c> 样式模板）。</summary>
    public const string PartHeaderContent = "PART_HeaderContent";

    /// <summary>关闭按钮部件名（属于 <c>ElDrawerSurface</c> 样式模板）。</summary>
    public const string PartClose = "PART_Close";

    /// <summary>正文内容呈现器部件名（属于 <c>ElDrawerSurface</c> 样式模板）。</summary>
    public const string PartContent = "PART_Content";

    /// <summary>底部区内容呈现器部件名（属于 <c>ElDrawerSurface</c> 样式模板）。</summary>
    public const string PartFooter = "PART_Footer";

    /// <summary>可拖拽调整宽度的边缘部件名（属于 <c>ElDrawerSurface</c> 样式模板）。</summary>
    public const string PartResizer = "PART_Resizer";

    /// <summary>浮层根元素部件名（属于 <c>ElDrawerSurface</c> 样式模板）。</summary>
    public const string PartRoot = "PART_Root";

    private OverlayHandle? _handle;
    private ContentControl? _surface;
    private ContentControl? _cachedSurface;
    private ButtonBase? _closeButton;
    private FrameworkElement? _header;
    private FrameworkElement? _resizer;
    private Window? _ownerWindow;
    private Window? _wheelWindow;
    private IInputElement? _resizeRoot;
    private Point _resizeStart;
    private double _resizeStartSize;
    private bool _resizing;
    private bool _suppressIsOpen;
    private bool _wheelAttached;
    private DispatcherTimer? _openTimer;
    private DispatcherTimer? _closeTimer;

    static ElDrawer()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElDrawer), new FrameworkPropertyMetadata(typeof(ElDrawer)));
    }

    /// <summary>是否打开（双向绑定），默认 false。</summary>
    public static readonly DependencyProperty IsOpenProperty = DependencyProperty.Register(
        nameof(IsOpen),
        typeof(bool),
        typeof(ElDrawer),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsOpenChanged));

    /// <summary>标题文本，默认 null（不显示标题文字，仍保留关闭按钮）。</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title),
        typeof(string),
        typeof(ElDrawer),
        new FrameworkPropertyMetadata(null, OnTitleChanged));

    /// <summary>展开方向，默认 <see cref="ElDrawerDirection.Right"/>。</summary>
    public static readonly DependencyProperty DirectionProperty = DependencyProperty.Register(
        nameof(Direction),
        typeof(ElDrawerDirection),
        typeof(ElDrawer),
        new FrameworkPropertyMetadata(ElDrawerDirection.Right, OnDirectionChanged));

    /// <summary>抽屉尺寸（DIP）：Left / Right 为宽度，Top / Bottom 为高度；默认 NaN 表示使用令牌 <c>ElDrawerDefaultSize</c>（420）。</summary>
    public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(
        nameof(Size),
        typeof(double),
        typeof(ElDrawer),
        new FrameworkPropertyMetadata(double.NaN, OnSizeChanged));

    /// <summary>点击遮罩是否关闭，默认 true。</summary>
    public static readonly DependencyProperty CloseOnClickModalProperty = DependencyProperty.Register(
        nameof(CloseOnClickModal),
        typeof(bool),
        typeof(ElDrawer),
        new FrameworkPropertyMetadata(true, OnOverlayOptionChanged));

    /// <summary>按 Esc 是否关闭，默认 true。</summary>
    public static readonly DependencyProperty CloseOnPressEscapeProperty = DependencyProperty.Register(
        nameof(CloseOnPressEscape),
        typeof(bool),
        typeof(ElDrawer),
        new FrameworkPropertyMetadata(true, OnOverlayOptionChanged));

    /// <summary>自定义标题内容（等价 Element Plus header 插槽），默认 null。</summary>
    public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(
        nameof(Header), typeof(object), typeof(ElDrawer),
        new FrameworkPropertyMetadata(null, OnSurfaceOptionChanged));

    /// <summary>自定义标题内容模板，默认 null。</summary>
    public static readonly DependencyProperty HeaderTemplateProperty = DependencyProperty.Register(
        nameof(HeaderTemplate), typeof(DataTemplate), typeof(ElDrawer),
        new FrameworkPropertyMetadata(null, OnSurfaceOptionChanged));

    /// <summary>是否显示右上角关闭按钮，默认 true。</summary>
    public static readonly DependencyProperty ShowCloseProperty = DependencyProperty.Register(
        nameof(ShowClose),
        typeof(bool),
        typeof(ElDrawer),
        new FrameworkPropertyMetadata(true, OnSurfaceOptionChanged));

    /// <summary>是否使用模态遮罩，默认 true。</summary>
    public static readonly DependencyProperty ModalProperty = DependencyProperty.Register(
        nameof(Modal),
        typeof(bool),
        typeof(ElDrawer),
        new FrameworkPropertyMetadata(true, OnOverlayOptionChanged));

    /// <summary>关闭前询问的异步回调（返回 true 才关闭），默认 null。</summary>
    public static readonly DependencyProperty BeforeCloseProperty = DependencyProperty.Register(
        nameof(BeforeClose),
        typeof(Func<Task<bool>>),
        typeof(ElDrawer),
        new FrameworkPropertyMetadata(null, OnOverlayOptionChanged));

    /// <summary>是否显示标题栏（含标题与关闭按钮），默认 true；为 false 时隐藏整个头部。</summary>
    public static readonly DependencyProperty WithHeaderProperty = DependencyProperty.Register(
        nameof(WithHeader),
        typeof(bool),
        typeof(ElDrawer),
        new FrameworkPropertyMetadata(true, OnSurfaceOptionChanged));

    /// <summary>关闭时是否销毁表面（重新创建）；默认 false 表示复用表面实例。</summary>
    public static readonly DependencyProperty DestroyOnCloseProperty = DependencyProperty.Register(
        nameof(DestroyOnClose),
        typeof(bool),
        typeof(ElDrawer),
        new FrameworkPropertyMetadata(false, OnDestroyOnCloseChanged));

    /// <summary>是否把浮层挂到窗口内容根（等价于 Element Plus 的 <c>append-to-body</c>），默认 false。</summary>
    public static readonly DependencyProperty AppendToBodyProperty = DependencyProperty.Register(
        nameof(AppendToBody),
        typeof(bool),
        typeof(ElDrawer),
        new FrameworkPropertyMetadata(false));

    /// <summary>打开时是否锁定背景滚动（屏蔽抽屉外的鼠标滚轮），默认 true。</summary>
    public static readonly DependencyProperty LockScrollProperty = DependencyProperty.Register(
        nameof(LockScroll),
        typeof(bool),
        typeof(ElDrawer),
        new FrameworkPropertyMetadata(true, OnLockScrollChanged));

    /// <summary>打开前延迟的毫秒数，默认 0（立即打开）。</summary>
    public static readonly DependencyProperty OpenDelayProperty = DependencyProperty.Register(
        nameof(OpenDelay),
        typeof(double),
        typeof(ElDrawer),
        new FrameworkPropertyMetadata(0d));

    /// <summary>关闭前延迟的毫秒数，默认 0（立即关闭）。</summary>
    public static readonly DependencyProperty CloseDelayProperty = DependencyProperty.Register(
        nameof(CloseDelay),
        typeof(double),
        typeof(ElDrawer),
        new FrameworkPropertyMetadata(0d));

    /// <summary>是否允许拖动贴边手柄调整抽屉尺寸，默认 false。</summary>
    public static readonly DependencyProperty ResizableProperty = DependencyProperty.Register(
        nameof(Resizable),
        typeof(bool),
        typeof(ElDrawer),
        new FrameworkPropertyMetadata(false, OnSurfaceOptionChanged));

    /// <summary>页脚内容（字符串或 UIElement），默认 null（不显示页脚区）。</summary>
    public static readonly DependencyProperty FooterProperty = DependencyProperty.Register(
        nameof(Footer),
        typeof(object),
        typeof(ElDrawer),
        new FrameworkPropertyMetadata(null, OnSurfaceOptionChanged));

    /// <summary>右上角关闭按钮图标几何（通常来自 <see cref="ElIcons"/>），默认 <see cref="ElIcons.Close"/>。</summary>
    public static readonly DependencyProperty CloseIconProperty = DependencyProperty.Register(
        nameof(CloseIcon),
        typeof(Geometry),
        typeof(ElDrawer),
        new FrameworkPropertyMetadata(ElIcons.Close));

    /// <summary>模态遮罩 / 表面附加类名，默认 null；WPF 无 CSS 类，等价写入表面 <see cref="FrameworkElement.Tag"/>。</summary>
    public static readonly DependencyProperty ModalClassProperty = DependencyProperty.Register(
        nameof(ModalClass),
        typeof(string),
        typeof(ElDrawer),
        new FrameworkPropertyMetadata(null, OnSurfaceOptionChanged));

    /// <summary>标题栏附加类名，默认 null；等价写入标题栏 <see cref="FrameworkElement.Tag"/>。</summary>
    public static readonly DependencyProperty HeaderClassProperty = DependencyProperty.Register(
        nameof(HeaderClass),
        typeof(string),
        typeof(ElDrawer),
        new FrameworkPropertyMetadata(null, OnSurfaceOptionChanged));

    /// <summary>正文区附加类名，默认 null；等价写入正文承载元素 <see cref="FrameworkElement.Tag"/>。</summary>
    public static readonly DependencyProperty BodyClassProperty = DependencyProperty.Register(
        nameof(BodyClass),
        typeof(string),
        typeof(ElDrawer),
        new FrameworkPropertyMetadata(null, OnSurfaceOptionChanged));

    /// <summary>页脚区附加类名，默认 null；等价写入页脚承载元素 <see cref="FrameworkElement.Tag"/>。</summary>
    public static readonly DependencyProperty FooterClassProperty = DependencyProperty.Register(
        nameof(FooterClass),
        typeof(string),
        typeof(ElDrawer),
        new FrameworkPropertyMetadata(null, OnSurfaceOptionChanged));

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

    /// <summary>展开方向，默认 <see cref="ElDrawerDirection.Right"/>。</summary>
    public ElDrawerDirection Direction
    {
        get => (ElDrawerDirection)GetValue(DirectionProperty);
        set => SetValue(DirectionProperty, value);
    }

    /// <summary>抽屉尺寸（DIP）；NaN 表示使用令牌 <c>ElDrawerDefaultSize</c>。</summary>
    public double Size
    {
        get => (double)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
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

    /// <summary>是否显示标题栏（含标题与关闭按钮），默认 true。</summary>
    public bool WithHeader
    {
        get => (bool)GetValue(WithHeaderProperty);
        set => SetValue(WithHeaderProperty, value);
    }

    /// <summary>关闭时是否销毁表面（下次打开重新创建），默认 false。</summary>
    public bool DestroyOnClose
    {
        get => (bool)GetValue(DestroyOnCloseProperty);
        set => SetValue(DestroyOnCloseProperty, value);
    }

    /// <summary>是否把浮层挂到窗口内容根，默认 false。</summary>
    public bool AppendToBody
    {
        get => (bool)GetValue(AppendToBodyProperty);
        set => SetValue(AppendToBodyProperty, value);
    }

    /// <summary>打开时是否锁定背景滚动，默认 true。</summary>
    public bool LockScroll
    {
        get => (bool)GetValue(LockScrollProperty);
        set => SetValue(LockScrollProperty, value);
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

    /// <summary>是否允许拖动贴边手柄调整抽屉尺寸，默认 false。</summary>
    public bool Resizable
    {
        get => (bool)GetValue(ResizableProperty);
        set => SetValue(ResizableProperty, value);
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

    /// <summary>抽屉完成打开后触发。</summary>
    public event EventHandler? Opened;

    /// <summary>抽屉关闭后触发。</summary>
    public event EventHandler? Closed;

    /// <summary>当前打开的浮层句柄（未打开时为 null）。</summary>
    public OverlayHandle? Handle => _handle;

    /// <summary>构造函数：订阅生命周期。</summary>
    public ElDrawer()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>
    /// 请求关闭抽屉：先执行 <see cref="BeforeClose"/>，允许关闭才真正关闭（<see cref="CloseDelay"/> 大于 0 时延迟关闭）。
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

    /// <summary>按当前方向与增量调整抽屉尺寸（主要供拖动手柄使用，也可在代码中直接调用）。</summary>
    /// <param name="deltaX">水平方向鼠标位移（DIP）。</param>
    /// <param name="deltaY">垂直方向鼠标位移（DIP）。</param>
    internal void ResizeBy(double deltaX, double deltaY)
    {
        var start = CurrentSize();
        SetCurrentValue(SizeProperty, Math.Max(1d, ComputeResizeSize(Direction, start, deltaX, deltaY)));
    }

    /// <summary>按方向把「起始尺寸 + 鼠标位移」换算为新的抽屉尺寸（DIP）。</summary>
    internal static double ComputeResizeSize(ElDrawerDirection direction, double startSize, double deltaX, double deltaY) => direction switch
    {
        ElDrawerDirection.Left => startSize + deltaX,
        ElDrawerDirection.Top => startSize + deltaY,
        ElDrawerDirection.Bottom => startSize - deltaY,
        _ => startSize - deltaX,
    };

    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var drawer = (ElDrawer)d;
        if (drawer._suppressIsOpen)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            drawer.ScheduleOpen();
        }
        else
        {
            drawer.ScheduleClose();
        }
    }

    private static void OnTitleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElDrawer)d).UpdateParts();

    private static void OnDirectionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var drawer = (ElDrawer)d;
        if (drawer._handle is not null)
        {
            drawer.Reopen();
        }
    }

    private static void OnSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var drawer = (ElDrawer)d;
        if (drawer._surface is not null)
        {
            drawer.UpdateSurfaceSize();
        }
    }

    private static void OnSurfaceOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElDrawer)d).UpdateParts();

    private static void OnLockScrollChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElDrawer)d).UpdateLockScroll(((ElDrawer)d)._ownerWindow);

    private static void OnDestroyOnCloseChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var drawer = (ElDrawer)d;
        if (drawer.DestroyOnClose && drawer._cachedSurface is not null)
        {
            DestroySurface(drawer._cachedSurface);
            drawer._cachedSurface = null;
        }
    }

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

    private void OpenCore()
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

        var options = new OverlayOptions
        {
            Placement = MapPlacement(Direction),
            Offset = 0,
            Padding = 0,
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

        OverlayHandle handle;
        try
        {
            // AppendToBody 仅在模态时以窗口内容根为锚点；非模态以抽屉自身为锚点，
            // 否则 OverlayLayer 会把窗口内任意点击都视为「点在目标上」而无法触发点击外部关闭。
            handle = AppendToBody && Modal
                ? OverlayManager.ShowForWindow(window, surface, options)
                : OverlayManager.Show(this, surface, options);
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
        UpdateSurfaceSize();
        UpdateParts();
        UpdateLockScroll(window);

        Dispatcher.BeginInvoke(
            DispatcherPriority.Loaded,
            new Action(() =>
            {
                if (_handle is not null)
                {
                    Opened?.Invoke(this, EventArgs.Empty);
                }
            }));
    }

    private void Reopen()
    {
        if (_handle is null)
        {
            return;
        }

        var handle = _handle;
        _handle = null;
        handle.Closed -= OnOverlayClosed;
        handle.Close();
        CleanupSurface();
        OpenCore();
    }

    private void CloseCore()
    {
        if (_handle is { } handle)
        {
            handle.Close();
        }
    }

    private static void OnOverlayOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElDrawer)d).RefreshOverlayOptions();

    private void RefreshOverlayOptions()
    {
        if (_handle is not { } handle)
        {
            return;
        }

        var options = handle.Options;
        options.Modal = Modal;
        options.DismissOnClickOutside = CloseOnClickModal;
        options.DismissOnEscape = CloseOnPressEscape;
        options.BeforeClose = BuildBeforeClose();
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

    private ContentControl AcquireSurface()
    {
        if (!DestroyOnClose && _cachedSurface is not null)
        {
            var cached = _cachedSurface;
            _cachedSurface = null;
            return cached;
        }

        if (_cachedSurface is not null)
        {
            DestroySurface(_cachedSurface);
            _cachedSurface = null;
        }

        var surface = new ContentControl { DataContext = this };
        if (TryFindResource("ElDrawerSurface") is Style style)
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
        // 断开与 ElDrawer 的绑定，释放 Content / Footer 对子元素的引用，下次打开重新挂载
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

        if (_resizer is not null)
        {
            _resizer.MouseLeftButtonDown -= OnResizerMouseLeftButtonDown;
            _resizer.MouseMove -= OnResizerMouseMove;
            _resizer.MouseLeftButtonUp -= OnResizerMouseLeftButtonUp;
            _resizer.ReleaseMouseCapture();
            _resizer = null;
        }

        _header = null;
        _resizing = false;
        _resizeRoot = null;
        if (_surface is not null)
        {
            CacheSurface(_surface);
        }

        _surface = null;
    }

    private void OnSurfaceLoaded(object sender, RoutedEventArgs e)
    {
        UpdateSurfaceSize();
        UpdateParts();
    }

    private void UpdateSurfaceSize()
    {
        if (_surface is null)
        {
            return;
        }

        var size = CurrentSize();

        if (Direction is ElDrawerDirection.Left or ElDrawerDirection.Right)
        {
            _surface.Width = size;
            _surface.Height = double.NaN;
        }
        else
        {
            _surface.Width = double.NaN;
            _surface.Height = size;
        }
    }

    private double CurrentSize()
    {
        var size = Size;
        return double.IsNaN(size) || size <= 0 ? ReadToken("ElDrawerDefaultSize", 420d) : size;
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
            System.Windows.Automation.AutomationProperties.SetName(close, ElLocale.For(this).CloseDrawerText);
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
        }

        if (_header is not null)
        {
            _header.Visibility = WithHeader ? Visibility.Visible : Visibility.Collapsed;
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

        UpdateResizer(surface, template);
        surface.Tag = ModalClass;
    }

    private void UpdateResizer(ContentControl surface, ControlTemplate template)
    {
        if (_resizer is null && template.FindName(PartResizer, surface) is FrameworkElement resizer)
        {
            _resizer = resizer;
            resizer.MouseLeftButtonDown += OnResizerMouseLeftButtonDown;
            resizer.MouseMove += OnResizerMouseMove;
            resizer.MouseLeftButtonUp += OnResizerMouseLeftButtonUp;
        }

        if (_resizer is null)
        {
            return;
        }

        _resizer.Visibility = Resizable ? Visibility.Visible : Visibility.Collapsed;
        if (!Resizable)
        {
            return;
        }

        var thickness = ReadToken("ElSpacingSm", 8d);
        if (Direction is ElDrawerDirection.Left or ElDrawerDirection.Right)
        {
            _resizer.Width = thickness;
            _resizer.Height = double.NaN;
            _resizer.VerticalAlignment = VerticalAlignment.Stretch;
            _resizer.HorizontalAlignment = Direction == ElDrawerDirection.Right ? HorizontalAlignment.Left : HorizontalAlignment.Right;
            _resizer.Cursor = Cursors.SizeWE;
        }
        else
        {
            _resizer.Width = double.NaN;
            _resizer.Height = thickness;
            _resizer.HorizontalAlignment = HorizontalAlignment.Stretch;
            _resizer.VerticalAlignment = Direction == ElDrawerDirection.Top ? VerticalAlignment.Bottom : VerticalAlignment.Top;
            _resizer.Cursor = Cursors.SizeNS;
        }
    }

    private void OnResizerMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (!Resizable || _surface is null || _resizer is null)
        {
            return;
        }

        _resizing = true;
        _resizeStartSize = CurrentSize();
        _resizeRoot = Window.GetWindow(this) as IInputElement ?? _surface;
        _resizeStart = e.GetPosition(_resizeRoot);
        _resizer.CaptureMouse();
        e.Handled = true;
    }

    private void OnResizerMouseMove(object sender, MouseEventArgs e)
    {
        if (!_resizing || _resizeRoot is null || e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }

        var current = e.GetPosition(_resizeRoot);
        var newSize = ComputeResizeSize(Direction, _resizeStartSize, current.X - _resizeStart.X, current.Y - _resizeStart.Y);
        SetCurrentValue(SizeProperty, Math.Max(1d, newSize));
    }

    private void OnResizerMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_resizing)
        {
            return;
        }

        _resizing = false;
        _resizer?.ReleaseMouseCapture();
    }

    private async void OnCloseButtonClick(object sender, RoutedEventArgs e)
    {
        await CloseAsync();
    }

    private static OverlayPlacement MapPlacement(ElDrawerDirection direction) => direction switch
    {
        ElDrawerDirection.Left => OverlayPlacement.ViewportLeftEdge,
        ElDrawerDirection.Top => OverlayPlacement.ViewportTopEdge,
        ElDrawerDirection.Bottom => OverlayPlacement.ViewportBottomEdge,
        _ => OverlayPlacement.ViewportRightEdge,
    };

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
