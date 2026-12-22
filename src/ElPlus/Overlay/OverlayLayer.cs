using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ElPlus;

/// <summary>
/// 每个窗口一个的浮层宿主：维护浮层栈、遮罩、跟随定位、外部点击 / Esc 关闭。
/// </summary>
internal sealed class OverlayLayer
{
    private const double Padding = 4;

    private readonly Window _window;
    private readonly FrameworkElement _root;
    private readonly AdornerLayer _adornerLayer;
    private readonly List<OverlayEntry> _entries = new();
    private readonly ScrollChangedEventHandler _scrollHandler;
    private OverlayAdorner? _adorner;
    private bool _attached;
    private bool _repositioning;

    public OverlayLayer(Window window)
    {
        _window = window;
        _root = window.Content as FrameworkElement
                ?? throw new InvalidOperationException("窗口缺少可视内容根元素，无法承载浮层。");
        _adornerLayer = AdornerLayer.GetAdornerLayer(_root)
                        ?? throw new InvalidOperationException("窗口可视树缺少 AdornerDecorator，无法承载浮层。");
        _scrollHandler = OnScrollChanged;
    }

    public int Count => _entries.Count;

    public OverlayHandle Add(FrameworkElement target, FrameworkElement content, OverlayOptions options)
    {
        if (content.Parent is not null || VisualTreeHelper.GetParent(content) is not null)
        {
            throw new InvalidOperationException("浮层内容已属于其他父级；请使用工厂重载 Show(target, () => ...)，每次显示创建新实例。");
        }

        Attach();
        var entry = new OverlayEntry(target, content, options.Clone()) { IsOpen = true };
        entry.Handle = new OverlayHandle(entry, this);

        if (entry.Options.Modal)
        {
            entry.Mask = new Rectangle
            {
                Fill = entry.Options.MaskBrush ?? ResolveBrush("ElBrushOverlay"),
                Focusable = false,
                IsHitTestVisible = true,
            };
            _adorner!.MaskCanvas.Children.Add(entry.Mask);
        }

        _entries.Add(entry);
        _adorner!.PopupPanel.Children.Add(content);
        Reposition(entry);
        return entry.Handle;
    }

    public void CloseEntry(OverlayEntry entry)
    {
        if (!entry.IsOpen)
        {
            return;
        }

        entry.IsOpen = false;
        _entries.Remove(entry);
        if (_adorner is not null)
        {
            _adorner.PopupPanel.Children.Remove(entry.Content);
            if (entry.Mask is not null)
            {
                _adorner.MaskCanvas.Children.Remove(entry.Mask);
            }
        }

        if (_entries.Count == 0)
        {
            Detach();
        }

        entry.Handle?.RaiseClosed();
    }

    public void CloseAll()
    {
        foreach (var entry in _entries.ToArray())
        {
            CloseEntry(entry);
        }
    }

    private void Attach()
    {
        if (_attached)
        {
            return;
        }

        _adorner = new OverlayAdorner(_root, Padding);
        _adornerLayer.Add(_adorner);
        _window.LayoutUpdated += OnLayoutUpdated;
        _window.AddHandler(ScrollViewer.ScrollChangedEvent, _scrollHandler);
        _window.PreviewMouseDown += OnPreviewMouseDown;
        _window.PreviewKeyDown += OnPreviewKeyDown;
        _window.Closed += OnWindowClosed;
        _attached = true;
    }

    private void Detach()
    {
        if (!_attached)
        {
            return;
        }

        _window.LayoutUpdated -= OnLayoutUpdated;
        _window.RemoveHandler(ScrollViewer.ScrollChangedEvent, _scrollHandler);
        _window.PreviewMouseDown -= OnPreviewMouseDown;
        _window.PreviewKeyDown -= OnPreviewKeyDown;
        _window.Closed -= OnWindowClosed;
        if (_adorner is not null)
        {
            _adornerLayer.Remove(_adorner);
            _adorner = null;
        }

        _attached = false;
    }

    private void OnWindowClosed(object? sender, EventArgs e) => CloseAll();

    private void OnLayoutUpdated(object? sender, EventArgs e) => RepositionAll();

    private void OnScrollChanged(object sender, ScrollChangedEventArgs e) => RepositionAll();

    private void RepositionAll()
    {
        if (_repositioning || _entries.Count == 0)
        {
            return;
        }

        _repositioning = true;
        try
        {
            foreach (var entry in _entries.ToArray())
            {
                if (entry.IsOpen)
                {
                    Reposition(entry);
                }
            }
        }
        finally
        {
            _repositioning = false;
        }
    }

    private void Reposition(OverlayEntry entry)
    {
        var adorner = _adorner;
        if (!entry.IsOpen || adorner is null)
        {
            return;
        }

        if (!entry.Target.IsLoaded || !_root.IsLoaded)
        {
            CloseEntry(entry);
            return;
        }

        var viewport = new Rect(0, 0, _root.ActualWidth, _root.ActualHeight);
        if (viewport.Width <= 0 || viewport.Height <= 0)
        {
            return;
        }

        Rect anchor;
        try
        {
            anchor = entry.Target.TransformToAncestor(_root)
                .TransformBounds(new Rect(0, 0, entry.Target.ActualWidth, entry.Target.ActualHeight));
        }
        catch (InvalidOperationException)
        {
            // 目标已不在当前窗口的可视树中
            CloseEntry(entry);
            return;
        }

        var maxWidth = Math.Max(0, viewport.Width - 2 * Padding);
        var maxHeight = Math.Max(0, viewport.Height - 2 * Padding);
        var matchWidth = entry.Options.MatchTargetWidth && anchor.Width > 0;
        var measuredWidth = matchWidth ? Math.Min(anchor.Width, maxWidth) : maxWidth;
        var measureWidth = matchWidth ? measuredWidth : double.NaN;
        if (!entry.HasMeasured
            || entry.LastMeasureWidth != measureWidth
            || entry.LastMeasureHeight != maxHeight
            || !entry.Content.IsMeasureValid)
        {
            entry.Content.SetValue(OverlayLayerPanel.MeasureWidthProperty, measureWidth);
            entry.Content.Measure(new Size(measuredWidth, maxHeight));
            entry.HasMeasured = true;
            entry.LastMeasureWidth = measureWidth;
            entry.LastMeasureHeight = maxHeight;
        }
        var size = new Size(
            matchWidth ? Math.Min(anchor.Width, maxWidth) : Math.Min(entry.Content.DesiredSize.Width, maxWidth),
            Math.Min(entry.Content.DesiredSize.Height, maxHeight));
        var rect = OverlayPlacementCalculator.Place(
            anchor, size, viewport, entry.Options.Placement, entry.Options.Offset, entry.Options.Flip, Padding);

        if (entry.Mask is not null)
        {
            Canvas.SetLeft(entry.Mask, 0);
            Canvas.SetTop(entry.Mask, 0);
            entry.Mask.Width = viewport.Width;
            entry.Mask.Height = viewport.Height;
        }

        if (entry.LastRect == rect && entry.LastSize == size)
        {
            return;
        }

        entry.LastRect = rect;
        entry.LastSize = size;
        OverlayAdorner.SetSlotRect(entry.Content, rect);
        adorner.PopupPanel.InvalidateArrange();
    }

    private void OnPreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (_entries.Count == 0)
        {
            return;
        }

        var source = e.OriginalSource as DependencyObject;
        for (var i = _entries.Count - 1; i >= 0; i--)
        {
            if (i >= _entries.Count)
            {
                continue;
            }

            var entry = _entries[i];
            var options = entry.Options;

            // 点在浮层内容上：保留当前及以下全部层级
            if (IsInside(source, entry.Content))
            {
                break;
            }

            // 点在触发目标上：不视为外部点击（开关切换由调用方决定）
            if (IsInside(source, entry.Target))
            {
                break;
            }

            var isModal = entry.Mask is not null;
            if (entry.Mask is { } mask && IsInside(source, mask))
            {
                if (options.DismissOnClickOutside)
                {
                    CloseEntry(entry);
                }

                e.Handled = true;
                break;
            }

            if (!options.DismissOnClickOutside)
            {
                if (isModal)
                {
                    // 遮罩本身会挡住下层点击，这里只需停止继续向外判定
                    break;
                }

                continue;
            }

            CloseEntry(entry);
            if (isModal)
            {
                e.Handled = true;
                break;
            }
        }
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape || _entries.Count == 0)
        {
            return;
        }

        for (var i = _entries.Count - 1; i >= 0; i--)
        {
            var entry = _entries[i];
            if (!entry.Options.DismissOnEscape)
            {
                continue;
            }

            CloseEntry(entry);
            e.Handled = true;
            break;
        }
    }

    private static bool IsInside(DependencyObject? source, DependencyObject root)
    {
        var current = source;
        while (current is not null)
        {
            if (ReferenceEquals(current, root))
            {
                return true;
            }

            current = current is Visual or System.Windows.Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(current)
                : LogicalTreeHelper.GetParent(current);
        }

        return false;
    }

    private Brush ResolveBrush(string key)
    {
        return _window.TryFindResource(key) as Brush
               ?? Application.Current?.TryFindResource(key) as Brush
               ?? FallbackMask;
    }

    private static readonly Brush FallbackMask = CreateFallbackMask();

    private static Brush CreateFallbackMask()
    {
        var brush = new SolidColorBrush(Color.FromArgb(0x80, 0, 0, 0));
        brush.Freeze();
        return brush;
    }
}
