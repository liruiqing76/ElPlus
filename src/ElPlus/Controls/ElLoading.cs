using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ElPlus.Icons;

namespace ElPlus;

/// <summary>
/// 加载遮罩服务，对应 Element Plus 的 <c>ElLoading</c>（服务式 <c>ElLoading.service</c> 与指令式 <c>v-loading</c>）。
/// <para>
/// 两种用法：
/// <list type="bullet">
///   <item><description>服务式：<c>var handle = ElLoading.Show(window, "加载中…"); handle.Close();</c>（遮罩覆盖整个窗口，可用 <see cref="ElLoadingOptions"/> 指定背景 / 类名 / 自定义旋转图标 / 滚动锁定）；</description></item>
///   <item><description>附加属性：<c>el:ElLoading.IsLoading="True"</c>（遮罩只覆盖目标元素并阻断其点击，配合 <c>el:ElLoading.Text</c> / <c>Background</c> / <c>CustomClass</c> / <c>Spinner</c> / <c>LockScroll</c>）。</description></item>
/// </list>
/// 全部经 <see cref="OverlayManager"/> 显示，不创建新窗口；默认遮罩使用 <c>ElBrushBgOverlay</c> 令牌，跟随当前主题。
/// </para>
/// </summary>
public static class ElLoading
{
    private static readonly Dictionary<Window, ServiceLoadingState> WindowLoadings = new();
    private static readonly ConditionalWeakTable<FrameworkElement, AttachedLoading> Attached = new();

    /// <summary>附加属性：目标元素是否显示加载遮罩，默认 false。</summary>
    public static readonly DependencyProperty IsLoadingProperty = DependencyProperty.RegisterAttached(
        "IsLoading",
        typeof(bool),
        typeof(ElLoading),
        new FrameworkPropertyMetadata(false, OnIsLoadingChanged));

    /// <summary>附加属性：加载遮罩的提示文字，默认 null（只显示旋转图标）。</summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.RegisterAttached(
        "Text",
        typeof(string),
        typeof(ElLoading),
        new FrameworkPropertyMetadata(null, OnTextChanged));

    /// <summary>附加属性：加载遮罩背景画刷，默认 null（使用令牌 <c>ElBrushBgOverlay</c>）；修改后会重新挂载遮罩以生效。</summary>
    public static readonly DependencyProperty BackgroundProperty = DependencyProperty.RegisterAttached(
        "Background",
        typeof(Brush),
        typeof(ElLoading),
        new FrameworkPropertyMetadata(null, OnBackgroundChanged));

    /// <summary>附加属性：加载遮罩附加类名（写入遮罩表面 <see cref="FrameworkElement.Tag"/>），默认 null。</summary>
    public static readonly DependencyProperty CustomClassProperty = DependencyProperty.RegisterAttached(
        "CustomClass",
        typeof(string),
        typeof(ElLoading),
        new FrameworkPropertyMetadata(null, OnCustomClassChanged));

    /// <summary>附加属性：自定义旋转图标几何（通常来自 <see cref="ElPlus.Icons.ElIcons"/>），默认 null 使用内置加载图标。</summary>
    public static readonly DependencyProperty SpinnerProperty = DependencyProperty.RegisterAttached(
        "Spinner",
        typeof(Geometry),
        typeof(ElLoading),
        new FrameworkPropertyMetadata(null, OnSpinnerChanged));

    /// <summary>附加属性：加载期间是否锁定目标所在的滚动容器（屏蔽该容器内的鼠标滚轮），默认 true；找不到滚动容器时不锁定窗口。</summary>
    public static readonly DependencyProperty LockScrollProperty = DependencyProperty.RegisterAttached(
        "LockScroll",
        typeof(bool),
        typeof(ElLoading),
        new FrameworkPropertyMetadata(true, OnLockScrollChanged));

    /// <summary>读取附加的加载状态。</summary>
    public static bool GetIsLoading(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(IsLoadingProperty);
    }

    /// <summary>设置附加的加载状态。</summary>
    public static void SetIsLoading(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(IsLoadingProperty, value);
    }

    /// <summary>读取附加的加载文字。</summary>
    public static string? GetText(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (string?)element.GetValue(TextProperty);
    }

    /// <summary>设置附加的加载文字。</summary>
    public static void SetText(DependencyObject element, string? value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(TextProperty, value);
    }

    /// <summary>读取附加的加载遮罩背景画刷。</summary>
    public static Brush? GetBackground(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (Brush?)element.GetValue(BackgroundProperty);
    }

    /// <summary>设置附加的加载遮罩背景画刷；null 表示使用令牌 <c>ElBrushBgOverlay</c>。</summary>
    public static void SetBackground(DependencyObject element, Brush? value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(BackgroundProperty, value);
    }

    /// <summary>读取附加的加载遮罩类名。</summary>
    public static string? GetCustomClass(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (string?)element.GetValue(CustomClassProperty);
    }

    /// <summary>设置附加的加载遮罩类名。</summary>
    public static void SetCustomClass(DependencyObject element, string? value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(CustomClassProperty, value);
    }

    /// <summary>读取附加的自定义旋转图标几何。</summary>
    public static Geometry? GetSpinner(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (Geometry?)element.GetValue(SpinnerProperty);
    }

    /// <summary>设置附加的自定义旋转图标几何；null 表示使用内置加载图标。</summary>
    public static void SetSpinner(DependencyObject element, Geometry? value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(SpinnerProperty, value);
    }

    /// <summary>读取附加的滚动锁定开关。</summary>
    public static bool GetLockScroll(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(LockScrollProperty);
    }

    /// <summary>设置附加的滚动锁定开关，默认 true。</summary>
    public static void SetLockScroll(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(LockScrollProperty, value);
    }

    /// <summary>
    /// 在指定窗口上显示全窗口加载遮罩（同一窗口同时只保留一个，重复调用返回现有句柄并更新文字 / 样式 / 背景 / 滚动锁定等参数）。
    /// </summary>
    /// <param name="owner">目标窗口；null 时取当前活动窗口 / 主窗口。</param>
    /// <param name="text">提示文字；null 时回退到 <paramref name="options"/> 的 <see cref="ElLoadingOptions.Text"/>，仍为 null 则只显示旋转图标。</param>
    /// <param name="options">加载遮罩配置；null 使用默认值；重复调用时用新配置覆盖现有遮罩参数。</param>
    /// <returns>加载遮罩句柄，调用 <see cref="ElLoadingHandle.Close"/> 关闭。</returns>
    /// <exception cref="InvalidOperationException">找不到已加载的宿主窗口。</exception>
    public static ElLoadingHandle Show(Window? owner = null, string? text = null, ElLoadingOptions? options = null)
    {
        var window = OverlayServiceHelper.ResolveOwner(owner);
        if (WindowLoadings.TryGetValue(window, out var existing) && existing.Handle.IsOpen)
        {
            existing.Update(text, options);
            return existing.Handle;
        }

        var state = new ServiceLoadingState(window);
        state.Open(text, options);
        WindowLoadings[window] = state;
        return state.Handle;
    }

    /// <summary>按配置对象显示全窗口加载遮罩（宿主窗口取 <see cref="ElLoadingOptions.Owner"/>）。</summary>
    /// <param name="options">加载遮罩配置；为 null 抛出 <see cref="ArgumentNullException"/>。</param>
    /// <returns>加载遮罩句柄。</returns>
    public static ElLoadingHandle Show(ElLoadingOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return Show(options.Owner, options.Text, options);
    }

    /// <summary>关闭指定窗口上的加载遮罩；<paramref name="owner"/> 为 null 时关闭所有窗口的加载遮罩。</summary>
    /// <param name="owner">目标窗口；null 表示全部窗口。</param>
    public static void Hide(Window? owner = null)
    {
        if (owner is not null)
        {
            if (WindowLoadings.TryGetValue(owner, out var handle))
            {
                handle.Close();
            }

            return;
        }

        foreach (var handle in WindowLoadings.Values.ToArray())
        {
            handle.Close();
        }
    }

    private static void OnIsLoadingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element)
        {
            throw new InvalidOperationException("ElLoading.IsLoading 只能附加到 FrameworkElement 上。");
        }

        if ((bool)e.NewValue)
        {
            Attach(element);
        }
        else
        {
            Detach(element);
        }
    }

    private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FrameworkElement element && Attached.TryGetValue(element, out var record))
        {
            record.Model.Text = NormalizeText(e.NewValue as string);
        }
    }

    private static void OnBackgroundChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FrameworkElement element && Attached.TryGetValue(element, out var record) && record.Overlay.IsOpen)
        {
            Detach(element);
            Attach(element);
        }
    }

    private static void OnCustomClassChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FrameworkElement element && Attached.TryGetValue(element, out var record) && record.Surface is FrameworkElement surface)
        {
            surface.Tag = e.NewValue as string;
        }
    }

    private static void OnSpinnerChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FrameworkElement element && Attached.TryGetValue(element, out var record))
        {
            record.Model.SpinnerGeometry = e.NewValue as Geometry ?? ElIcons.Loading;
        }
    }

    private static void OnLockScrollChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element || !Attached.TryGetValue(element, out var record) || !record.Overlay.IsOpen)
        {
            return;
        }

        record.UpdateLockScroll((bool)e.NewValue, element);
    }

    private static void OnLockScrollWheel(object sender, MouseWheelEventArgs e)
    {
        e.Handled = true;
    }

    private static void Attach(FrameworkElement element)
    {
        if (Attached.TryGetValue(element, out var existing) && existing.Overlay.IsOpen)
        {
            existing.Model.Text = NormalizeText(GetText(element));
            return;
        }

        if (!element.IsLoaded || Window.GetWindow(element) is not { IsLoaded: true })
        {
            RoutedEventHandler? loaded = null;
            loaded = (_, _) =>
            {
                element.Loaded -= loaded;
                if (GetIsLoading(element))
                {
                    Attach(element);
                }
            };
            element.Loaded += loaded;
            return;
        }

        var model = new LoadingModel
        {
            Text = NormalizeText(GetText(element)),
            SpinnerGeometry = GetSpinner(element) ?? ElIcons.Loading,
        };
        var surface = CreateSurface(model, GetCustomClass(element));
        var options = new OverlayOptions
        {
            Placement = OverlayPlacement.ViewportCenter,
            Offset = 0,
            Padding = 0,
            Flip = false,
            ShowArrow = false,
            Modal = true,
            CoverTarget = true,
            MaskBrush = GetBackground(element) ?? OverlayServiceHelper.ResolveBrush("ElBrushBgOverlay"),
            DismissOnClickOutside = false,
            DismissOnEscape = false,
        };

        var overlay = OverlayManager.Show(element, surface, options);
        RoutedEventHandler? unloaded = null;
        var record = new AttachedLoading(overlay, model, surface);
        record.UpdateLockScroll(GetLockScroll(element), element);

        unloaded = (_, _) =>
        {
            Detach(element);
            element.SetCurrentValue(IsLoadingProperty, false);
        };
        record.UnloadedHandler = unloaded;
        Attached.AddOrUpdate(element, record);
        element.Unloaded += unloaded;
        overlay.Closed += (_, _) =>
        {
            record.DetachWheel();
            if (Attached.TryGetValue(element, out var current) && ReferenceEquals(current, record))
            {
                element.Unloaded -= unloaded;
                Attached.Remove(element);
                if (GetIsLoading(element))
                {
                    element.SetCurrentValue(IsLoadingProperty, false);
                }
            }
        };
    }

    private static void Detach(FrameworkElement element)
    {
        if (!Attached.TryGetValue(element, out var record))
        {
            return;
        }

        record.DetachWheel();
        if (record.UnloadedHandler is not null)
        {
            element.Unloaded -= record.UnloadedHandler;
        }

        Attached.Remove(element);
        if (record.Overlay.IsOpen)
        {
            record.Overlay.Close();
        }
    }

    private static ContentControl CreateSurface(LoadingModel model, string? customClass)
    {
        var surface = new ContentControl
        {
            DataContext = model,
            Focusable = false,
            IsTabStop = false,
            Tag = customClass,
        };
        if (OverlayServiceHelper.ResolveStyle("ElLoadingSurface") is { } style)
        {
            surface.Style = style;
        }

        return surface;
    }

    private static string? NormalizeText(string? text) => string.IsNullOrWhiteSpace(text) ? null : text;

    private static UIElement? FindScrollContainer(FrameworkElement element)
    {
        DependencyObject? current = element;
        while (current is not null)
        {
            if (current is ScrollViewer viewer)
            {
                return viewer;
            }

            current = current is Visual ? VisualTreeHelper.GetParent(current) : LogicalTreeHelper.GetParent(current);
        }

        return null;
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

    private sealed class AttachedLoading
    {
        public AttachedLoading(OverlayHandle overlay, LoadingModel model, FrameworkElement surface)
        {
            Overlay = overlay;
            Model = model;
            Surface = surface;
        }

        public OverlayHandle Overlay { get; }

        public LoadingModel Model { get; }

        public FrameworkElement Surface { get; }

        public UIElement? LockTarget { get; private set; }

        private Window? WheelWindow { get; set; }

        public RoutedEventHandler? UnloadedHandler { get; set; }

        public void UpdateLockScroll(bool lockScroll, FrameworkElement element)
        {
            if (!lockScroll)
            {
                DetachWheel();
                return;
            }

            var target = FindScrollContainer(element);
            if (target is null)
            {
                DetachWheel();
                return;
            }

            if (ReferenceEquals(LockTarget, target) && WheelWindow is not null)
            {
                return;
            }

            DetachWheel();
            if (Window.GetWindow(element) is not { } window)
            {
                return;
            }

            LockTarget = target;
            WheelWindow = window;
            window.PreviewMouseWheel += OnWheelOnWindow;
        }

        public void DetachWheel()
        {
            if (WheelWindow is not null)
            {
                WheelWindow.PreviewMouseWheel -= OnWheelOnWindow;
                WheelWindow = null;
            }

            LockTarget = null;
        }

        private void OnWheelOnWindow(object sender, MouseWheelEventArgs e)
        {
            // 只在滚轮事件来自目标滚动容器内部时拦截，其它滚动容器不受影响
            var source = e.OriginalSource as DependencyObject ?? e.Source as DependencyObject;
            if (LockTarget is not null && source is not null && IsInside(source, LockTarget))
            {
                e.Handled = true;
            }
        }
    }

    private sealed class ServiceLoadingState
    {
        private readonly Window _window;
        private readonly LoadingModel _model = new();
        private ContentControl? _surface;
        private OverlayHandle? _overlay;
        private Brush? _maskBrush;
        private bool _lockScroll = true;
        private bool _wheelAttached;

        public ServiceLoadingState(Window window)
        {
            _window = window;
            Handle = new ElLoadingHandle(_ => Close());
        }

        public ElLoadingHandle Handle { get; }

        public void Open(string? text, ElLoadingOptions? options)
        {
            _model.Text = NormalizeText(text ?? options?.Text);
            _model.SpinnerGeometry = options?.Spinner ?? ElIcons.Loading;
            _surface = CreateSurface(_model, options?.CustomClass);
            _lockScroll = options?.LockScroll ?? true;
            _maskBrush = ResolveMaskBrush(options);
            SyncWheel();
            ShowOverlay();
        }

        public void Update(string? text, ElLoadingOptions? options)
        {
            _model.Text = NormalizeText(text ?? options?.Text);
            _model.SpinnerGeometry = options?.Spinner ?? ElIcons.Loading;
            if (_surface is not null)
            {
                _surface.Tag = options?.CustomClass;
            }

            _lockScroll = options?.LockScroll ?? true;
            SyncWheel();
            var brush = ResolveMaskBrush(options);
            if (!ReferenceEquals(brush, _maskBrush))
            {
                _maskBrush = brush;
                ShowOverlay();
            }
        }

        public void Close()
        {
            if (!Handle.IsOpen)
            {
                return;
            }

            if (_overlay is { } overlay)
            {
                overlay.Closed -= OnOverlayClosed;
                _overlay = null;
                overlay.Close();
            }

            DetachWheel();
            RemoveFromRegistry();
            Handle.MarkClosed();
        }

        private static Brush? ResolveMaskBrush(ElLoadingOptions? options) =>
            options?.Background ?? OverlayServiceHelper.ResolveBrush("ElBrushBgOverlay");

        private void ShowOverlay()
        {
            if (_surface is null)
            {
                return;
            }

            if (_overlay is { } old)
            {
                old.Closed -= OnOverlayClosed;
                _overlay = null;
                old.Close();
            }

            var overlayOptions = new OverlayOptions
            {
                Placement = OverlayPlacement.ViewportCenter,
                Offset = 0,
                Padding = 0,
                Flip = false,
                ShowArrow = false,
                Modal = true,
                MaskBrush = _maskBrush,
                DismissOnClickOutside = false,
                DismissOnEscape = false,
            };

            var shown = OverlayManager.ShowForWindow(_window, _surface, overlayOptions);
            _overlay = shown;
            shown.Closed += OnOverlayClosed;
        }

        private void OnOverlayClosed(object? sender, EventArgs e)
        {
            if (sender is OverlayHandle overlay)
            {
                overlay.Closed -= OnOverlayClosed;
            }

            _overlay = null;
            DetachWheel();
            RemoveFromRegistry();
            Handle.MarkClosed();
        }

        private void SyncWheel()
        {
            if (_lockScroll)
            {
                if (!_wheelAttached)
                {
                    _window.PreviewMouseWheel += OnLockScrollWheel;
                    _wheelAttached = true;
                }
            }
            else
            {
                DetachWheel();
            }
        }

        private void DetachWheel()
        {
            if (_wheelAttached)
            {
                _window.PreviewMouseWheel -= OnLockScrollWheel;
                _wheelAttached = false;
            }
        }

        private void RemoveFromRegistry()
        {
            if (WindowLoadings.TryGetValue(_window, out var current) && ReferenceEquals(current, this))
            {
                WindowLoadings.Remove(_window);
            }
        }
    }

    private sealed class LoadingModel : INotifyPropertyChanged
    {
        private string? _text;
        private Geometry? _spinnerGeometry = ElIcons.Loading;

        public string? Text
        {
            get => _text;
            set
            {
                if (_text == value)
                {
                    return;
                }

                _text = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Text)));
            }
        }

        public Geometry? SpinnerGeometry
        {
            get => _spinnerGeometry;
            set
            {
                if (ReferenceEquals(_spinnerGeometry, value))
                {
                    return;
                }

                _spinnerGeometry = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SpinnerGeometry)));
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
    }
}
