using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>
/// 加载遮罩服务，对应 Element Plus 的 <c>ElLoading</c>（服务式 <c>ElLoading.service</c> 与指令式 <c>v-loading</c>）。
/// <para>
/// 两种用法：
/// <list type="bullet">
///   <item><description>服务式：<c>var handle = ElLoading.Show(window, "加载中…"); handle.Close();</c>（遮罩覆盖整个窗口）；</description></item>
///   <item><description>附加属性：<c>el:ElLoading.IsLoading="True"</c>（遮罩只覆盖目标元素并阻断其点击，配合 <c>el:ElLoading.Text</c>）。</description></item>
/// </list>
/// 全部经 <see cref="OverlayManager"/> 显示，不创建新窗口；遮罩使用 <c>ElBrushBgOverlay</c> 令牌，跟随当前主题。
/// </para>
/// </summary>
public static class ElLoading
{
    private static readonly Dictionary<Window, ElLoadingHandle> WindowLoadings = new();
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

    /// <summary>
    /// 在指定窗口上显示全窗口加载遮罩（同一窗口同时只保留一个，重复调用返回现有句柄）。
    /// </summary>
    /// <param name="owner">目标窗口；null 时取当前活动窗口 / 主窗口。</param>
    /// <param name="text">提示文字；null 只显示旋转图标。</param>
    /// <returns>加载遮罩句柄，调用 <see cref="ElLoadingHandle.Close"/> 关闭。</returns>
    /// <exception cref="InvalidOperationException">找不到已加载的宿主窗口。</exception>
    public static ElLoadingHandle Show(Window? owner = null, string? text = null)
    {
        var window = OverlayServiceHelper.ResolveOwner(owner);
        if (WindowLoadings.TryGetValue(window, out var existing) && existing.IsOpen)
        {
            return existing;
        }

        var model = new LoadingModel { Text = NormalizeText(text) };
        var surface = CreateSurface(model);
        var options = new OverlayOptions
        {
            Placement = OverlayPlacement.ViewportCenter,
            Offset = 0,
            Padding = 0,
            Flip = false,
            ShowArrow = false,
            Modal = true,
            MaskBrush = OverlayServiceHelper.ResolveBrush("ElBrushBgOverlay"),
            DismissOnClickOutside = false,
            DismissOnEscape = false,
        };

        OverlayHandle? overlay = null;
        ElLoadingHandle? handle = null;

        void OnClosed(object? sender, EventArgs e)
        {
            if (overlay is { } current)
            {
                current.Closed -= OnClosed;
                overlay = null;
            }

            if (WindowLoadings.TryGetValue(window, out var currentHandle) && ReferenceEquals(currentHandle, handle))
            {
                WindowLoadings.Remove(window);
            }

            handle?.MarkClosed();
        }

        handle = new ElLoadingHandle(_ =>
        {
            if (overlay is { } current)
            {
                current.Closed -= OnClosed;
                overlay = null;
                current.Close();
            }

            if (WindowLoadings.TryGetValue(window, out var currentHandle) && ReferenceEquals(currentHandle, handle))
            {
                WindowLoadings.Remove(window);
            }

            handle?.MarkClosed();
        });

        overlay = OverlayManager.ShowForWindow(window, surface, options);
        overlay.Closed += OnClosed;
        WindowLoadings[window] = handle;
        return handle;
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

        var model = new LoadingModel { Text = NormalizeText(GetText(element)) };
        var surface = CreateSurface(model);
        var options = new OverlayOptions
        {
            Placement = OverlayPlacement.ViewportCenter,
            Offset = 0,
            Padding = 0,
            Flip = false,
            ShowArrow = false,
            Modal = true,
            CoverTarget = true,
            MaskBrush = OverlayServiceHelper.ResolveBrush("ElBrushBgOverlay"),
            DismissOnClickOutside = false,
            DismissOnEscape = false,
        };

        var overlay = OverlayManager.Show(element, surface, options);
        RoutedEventHandler? unloaded = null;
        var record = new AttachedLoading(overlay, model, surface);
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

    private static ContentControl CreateSurface(LoadingModel model)
    {
        var surface = new ContentControl
        {
            DataContext = model,
            Focusable = false,
            IsTabStop = false,
        };
        if (OverlayServiceHelper.ResolveStyle("ElLoadingSurface") is { } style)
        {
            surface.Style = style;
        }

        return surface;
    }

    private static string? NormalizeText(string? text) => string.IsNullOrWhiteSpace(text) ? null : text;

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

        public RoutedEventHandler? UnloadedHandler { get; set; }
    }

    private sealed class LoadingModel : INotifyPropertyChanged
    {
        private string? _text;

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

        public event PropertyChangedEventHandler? PropertyChanged;
    }
}
