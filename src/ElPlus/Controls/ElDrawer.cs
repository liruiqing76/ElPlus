using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;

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
/// <see cref="Size"/> 对应 <c>size</c>（DIP）；支持模态遮罩、点遮罩 / Esc 关闭、异步 <see cref="BeforeClose"/> 与嵌套。
/// 通过 <see cref="OverlayManager"/> 的视口贴边定位显示，不创建新窗口。
/// </para>
/// </summary>
public class ElDrawer : ContentControl
{
    private OverlayHandle? _handle;
    private ContentControl? _surface;
    private ButtonBase? _closeButton;
    private Window? _ownerWindow;
    private bool _suppressIsOpen;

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
        new FrameworkPropertyMetadata(true));

    /// <summary>按 Esc 是否关闭，默认 true。</summary>
    public static readonly DependencyProperty CloseOnPressEscapeProperty = DependencyProperty.Register(
        nameof(CloseOnPressEscape),
        typeof(bool),
        typeof(ElDrawer),
        new FrameworkPropertyMetadata(true));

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
        new FrameworkPropertyMetadata(true));

    /// <summary>关闭前询问的异步回调（返回 true 才关闭），默认 null。</summary>
    public static readonly DependencyProperty BeforeCloseProperty = DependencyProperty.Register(
        nameof(BeforeClose),
        typeof(Func<Task<bool>>),
        typeof(ElDrawer),
        new FrameworkPropertyMetadata(null));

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
    /// 请求关闭抽屉：先执行 <see cref="BeforeClose"/>，允许关闭才真正关闭。
    /// </summary>
    /// <returns>true 表示已关闭；false 表示被 <see cref="BeforeClose"/> 拒绝。</returns>
    public async Task<bool> CloseAsync()
    {
        if (_handle is null)
        {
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

        if (_handle is { } handle)
        {
            handle.Close();
            return true;
        }

        return true;
    }

    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var drawer = (ElDrawer)d;
        if (drawer._suppressIsOpen)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            drawer.OpenNow();
        }
        else
        {
            drawer.CloseNow();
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

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (IsOpen && _handle is null)
        {
            OpenNow();
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        CloseNow();
    }

    private void OpenNow()
    {
        if (_handle is not null)
        {
            return;
        }

        if (!IsLoaded || Window.GetWindow(this) is not { IsLoaded: true } window)
        {
            return;
        }

        var surface = new ContentControl { DataContext = this };
        if (TryFindResource("ElDrawerSurface") is Style style)
        {
            surface.Style = style;
        }

        surface.ApplyTemplate();
        _surface = surface;
        _ownerWindow = window;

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
            BeforeClose = BuildBeforeClose(),
        };

        OverlayHandle handle;
        try
        {
            handle = OverlayManager.Show(this, surface, options);
        }
        catch (InvalidOperationException)
        {
            _surface = null;
            _ownerWindow = null;
            return;
        }

        _handle = handle;
        handle.Closed += OnOverlayClosed;
        surface.Loaded += OnSurfaceLoaded;
        UpdateSurfaceSize();
        UpdateParts();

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
        OpenNow();
    }

    private void CloseNow()
    {
        if (_handle is { } handle)
        {
            handle.Close();
        }
    }

    private Func<Task<bool>>? BuildBeforeClose()
    {
        if (BeforeClose is null)
        {
            return null;
        }

        return () => BeforeClose is { } callback ? callback() : Task.FromResult(true);
    }

    private void OnOverlayClosed(object? sender, EventArgs e)
    {
        if (sender is OverlayHandle handle)
        {
            handle.Closed -= OnOverlayClosed;
        }

        _handle = null;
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

        var size = Size;
        if (double.IsNaN(size) || size <= 0)
        {
            size = ReadToken("ElDrawerDefaultSize", 420d);
        }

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

    private void UpdateParts()
    {
        var surface = _surface;
        if (surface?.Template is not { } template)
        {
            return;
        }

        if (_closeButton is null && template.FindName("PART_Close", surface) is ButtonBase close)
        {
            _closeButton = close;
            close.Click += OnCloseButtonClick;
        }

        if (_closeButton is not null)
        {
            _closeButton.Visibility = ShowClose ? Visibility.Visible : Visibility.Collapsed;
        }

        if (template.FindName("PART_Title", surface) is TextBlock title)
        {
            title.Text = Title ?? string.Empty;
            title.Visibility = string.IsNullOrEmpty(Title) ? Visibility.Collapsed : Visibility.Visible;
        }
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
