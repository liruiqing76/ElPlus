using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace ElPlus;

/// <summary>
/// Element Plus 风格对话框。用法：<c>&lt;el:ElDialog IsOpen="{Binding Visible}" Title="提示"&gt;内容&lt;/el:ElDialog&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>el-dialog</c>：<see cref="IsOpen"/> 对应 <c>v-model</c>，<see cref="Title"/> 对应 <c>title</c>，
/// 内容即默认插槽；支持 <see cref="Fullscreen"/>、<see cref="CloseOnClickModal"/>、<see cref="CloseOnPressEscape"/>、
/// <see cref="ShowClose"/>、<see cref="Draggable"/>（拖拽标题栏移动）与异步 <see cref="BeforeClose"/>。
/// 对话框通过 <see cref="OverlayManager"/> 以模态视口居中方式显示，不创建新窗口；内容宽度用 <see cref="DialogWidth"/>
/// （避免隐藏 <see cref="FrameworkElement.Width"/>）。
/// </para>
/// </summary>
public class ElDialog : ContentControl
{
    private OverlayHandle? _handle;
    private ContentControl? _surface;
    private ButtonBase? _closeButton;
    private FrameworkElement? _header;
    private Window? _ownerWindow;
    private TranslateTransform? _dragTransform;
    private Point _dragStart;
    private double _dragOriginX;
    private double _dragOriginY;
    private bool _dragging;
    private bool _suppressIsOpen;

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
        new FrameworkPropertyMetadata(true));

    /// <summary>按 Esc 是否关闭，默认 true。</summary>
    public static readonly DependencyProperty CloseOnPressEscapeProperty = DependencyProperty.Register(
        nameof(CloseOnPressEscape),
        typeof(bool),
        typeof(ElDialog),
        new FrameworkPropertyMetadata(true));

    /// <summary>是否显示右上角关闭按钮，默认 true。</summary>
    public static readonly DependencyProperty ShowCloseProperty = DependencyProperty.Register(
        nameof(ShowClose),
        typeof(bool),
        typeof(ElDialog),
        new FrameworkPropertyMetadata(true, OnSurfaceOptionChanged));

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
        new FrameworkPropertyMetadata(true));

    /// <summary>关闭前询问的异步回调（返回 true 才关闭），默认 null；点击遮罩 / 按 Esc / 关闭按钮都会先询问。</summary>
    public static readonly DependencyProperty BeforeCloseProperty = DependencyProperty.Register(
        nameof(BeforeClose),
        typeof(Func<Task<bool>>),
        typeof(ElDialog),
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

    /// <summary>对话框完成打开（已进入可视树并完成首次布局）后触发。</summary>
    public event EventHandler? Opened;

    /// <summary>对话框关闭后触发。</summary>
    public event EventHandler? Closed;

    /// <summary>当前打开的浮层句柄（未打开时为 null）。</summary>
    public OverlayHandle? Handle => _handle;

    /// <summary>构造函数：订阅生命周期。</summary>
    public ElDialog()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>
    /// 请求关闭对话框：先执行 <see cref="BeforeClose"/>，允许关闭才真正关闭。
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
        var dialog = (ElDialog)d;
        if (dialog._suppressIsOpen)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            dialog.OpenNow();
        }
        else
        {
            dialog.CloseNow();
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
        }
    }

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
        if (TryFindResource("ElDialogSurface") is Style style)
        {
            surface.Style = style;
        }

        surface.ApplyTemplate();
        _surface = surface;
        _ownerWindow = window;

        var options = new OverlayOptions
        {
            Placement = OverlayPlacement.ViewportCenter,
            Offset = 0,
            Padding = Fullscreen ? 0 : 4,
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
        window.SizeChanged += OnWindowSizeChanged;
        surface.Loaded += OnSurfaceLoaded;
        UpdateSurfaceSize(window);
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
        if (_ownerWindow is not null)
        {
            _ownerWindow.SizeChanged -= OnWindowSizeChanged;
            _ownerWindow = null;
        }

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

        if (_header is null && template.FindName("PART_Header", surface) is FrameworkElement header)
        {
            _header = header;
            header.MouseLeftButtonDown += OnHeaderMouseLeftButtonDown;
            header.MouseMove += OnHeaderMouseMove;
            header.MouseLeftButtonUp += OnHeaderMouseLeftButtonUp;
        }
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
        _dragTransform.X = _dragOriginX + (current.X - _dragStart.X);
        _dragTransform.Y = _dragOriginY + (current.Y - _dragStart.Y);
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
