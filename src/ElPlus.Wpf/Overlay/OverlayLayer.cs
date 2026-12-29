using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace ElPlus;

/// <summary>
/// 每个窗口一个的浮层宿主：维护浮层栈、遮罩、跟随定位、外部点击 / Esc 关闭、焦点陷阱与关闭动画。
/// </summary>
internal sealed class OverlayLayer
{
    private readonly Window _window;
    private readonly FrameworkElement _root;
    private readonly AdornerLayer _adornerLayer;
    private readonly List<OverlayEntry> _entries = new();
    private readonly ScrollChangedEventHandler _scrollHandler;
    private OverlayAdorner? _adorner;
    private bool _attached;
    private bool _repositioning;
    private bool _windowClosed;

    public OverlayLayer(Window window)
    {
        _window = window;
        _root = window.Content as FrameworkElement
                ?? throw new InvalidOperationException("窗口缺少可视内容根元素，无法承载浮层。");
        _adornerLayer = AdornerLayer.GetAdornerLayer(_root)
                        ?? throw new InvalidOperationException("窗口可视树缺少 AdornerDecorator，无法承载浮层。");
        _scrollHandler = OnScrollChanged;
    }

    /// <summary>当前处于打开状态的浮层数量（不含关闭动画进行中的）。</summary>
    public int Count => _entries.Count(entry => entry.IsOpen);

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

        if (entry.Options.OpeningDuration > 0 && !_windowClosed)
        {
            content.BeginAnimation(UIElement.OpacityProperty, null);
            content.Opacity = 1;
            var enter = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(entry.Options.OpeningDuration))
            {
                FillBehavior = FillBehavior.Stop,
            };
            content.BeginAnimation(UIElement.OpacityProperty, enter);
        }

        if (IsFocusTrap(entry))
        {
            entry.PreviousFocus = Keyboard.FocusedElement;
            ScheduleFocusFirst(entry);
        }

        return entry.Handle;
    }

    public void CloseEntry(OverlayEntry entry)
    {
        if (!entry.IsOpen)
        {
            return;
        }

        entry.IsOpen = false;
        var duration = entry.Options.ClosingDuration;
        if (duration > 0 && !_windowClosed && entry.Content.IsLoaded)
        {
            entry.Content.BeginAnimation(UIElement.OpacityProperty, null);
            var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(duration))
            {
                FillBehavior = FillBehavior.HoldEnd,
            };
            entry.Content.BeginAnimation(UIElement.OpacityProperty, fade);

            var timer = new DispatcherTimer(DispatcherPriority.Normal, _window.Dispatcher)
            {
                Interval = TimeSpan.FromMilliseconds(duration),
            };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                FinishClose(entry);
            };
            entry.CloseTimer = timer;
            timer.Start();
            return;
        }

        FinishClose(entry);
    }

    public void CloseAll()
    {
        foreach (var entry in _entries.ToArray())
        {
            FinishClose(entry);
        }
    }

    private void FinishClose(OverlayEntry entry)
    {
        if (entry.Finished)
        {
            return;
        }

        entry.Finished = true;
        entry.IsOpen = false;
        entry.CloseTimer?.Stop();
        entry.CloseTimer = null;
        _entries.Remove(entry);
        if (_adorner is not null)
        {
            _adorner.PopupPanel.Children.Remove(entry.Content);
            if (entry.Mask is not null)
            {
                _adorner.MaskCanvas.Children.Remove(entry.Mask);
            }
        }

        entry.Content.BeginAnimation(UIElement.OpacityProperty, null);

        if (_entries.Count == 0)
        {
            Detach();
        }

        RestoreFocus(entry);
        entry.Handle?.RaiseClosed();
    }

    private void Attach()
    {
        if (_attached)
        {
            return;
        }

        _adorner = new OverlayAdorner(_root);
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

    private void OnWindowClosed(object? sender, EventArgs e)
    {
        _windowClosed = true;
        CloseAll();
    }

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
            FinishClose(entry);
            return;
        }

        var viewport = new Rect(0, 0, _root.ActualWidth, _root.ActualHeight);
        if (viewport.Width <= 0 || viewport.Height <= 0)
        {
            return;
        }

        Rect anchor;
        if (entry.Options.AnchorRect is { } anchorRect)
        {
            anchor = anchorRect;
        }
        else
        {
            try
            {
                anchor = entry.Target.TransformToAncestor(_root)
                    .TransformBounds(new Rect(0, 0, entry.Target.ActualWidth, entry.Target.ActualHeight));
            }
            catch (InvalidOperationException)
            {
                // 目标已不在当前窗口的可视树中
                FinishClose(entry);
                return;
            }
        }

        var options = entry.Options;
        var padding = Math.Max(0, options.Padding);
        var maxWidth = Math.Max(0, viewport.Width - 2 * padding);
        var maxHeight = Math.Max(0, viewport.Height - 2 * padding);

        Rect rect;
        Size size;
        if (options.CoverTarget)
        {
            var cover = new Rect(
                Math.Clamp(anchor.X, viewport.Left, viewport.Right),
                Math.Clamp(anchor.Y, viewport.Top, viewport.Bottom),
                Math.Min(anchor.Width, viewport.Width),
                Math.Min(anchor.Height, viewport.Height));
            var measureWidth = cover.Width;
            var sameWidth = SameMeasure(entry.LastMeasureWidth, measureWidth);
            var sameHeight = SameMeasure(entry.LastMeasureHeight, cover.Height);
            if (!entry.HasMeasured || !sameWidth || !sameHeight || !entry.Content.IsMeasureValid)
            {
                if (!sameWidth)
                {
                    entry.Content.SetValue(OverlayLayerPanel.MeasureWidthProperty, measureWidth);
                }

                entry.Content.Measure(new Size(measureWidth, cover.Height));
                entry.HasMeasured = true;
                entry.LastMeasureWidth = measureWidth;
                entry.LastMeasureHeight = cover.Height;
            }

            rect = cover;
            size = cover.Size;
        }
        else
        {
            var matchWidth = options.MatchTargetWidth && anchor.Width > 0;
            var measuredWidth = matchWidth ? Math.Min(anchor.Width, maxWidth) : maxWidth;
            var measureWidth = matchWidth ? measuredWidth : double.NaN;
            var sameWidth = SameMeasure(entry.LastMeasureWidth, measureWidth);
            var sameHeight = SameMeasure(entry.LastMeasureHeight, maxHeight);
            if (!entry.HasMeasured || !sameWidth || !sameHeight || !entry.Content.IsMeasureValid)
            {
                if (!sameWidth)
                {
                    entry.Content.SetValue(OverlayLayerPanel.MeasureWidthProperty, measureWidth);
                }

                entry.Content.Measure(new Size(measuredWidth, maxHeight));
                entry.HasMeasured = true;
                entry.LastMeasureWidth = measureWidth;
                entry.LastMeasureHeight = maxHeight;
            }

            size = new Size(
                matchWidth ? Math.Min(anchor.Width, maxWidth) : Math.Min(entry.Content.DesiredSize.Width, maxWidth),
                Math.Min(entry.Content.DesiredSize.Height, maxHeight));
            rect = OverlayPlacementCalculator.Place(
                anchor, size, viewport, options.Placement, options.Offset, options.Flip, padding);
        }

        UpdateResolvedPlacement(entry, anchor, rect);

        if (entry.Mask is not null)
        {
            if (options.CoverTarget)
            {
                Canvas.SetLeft(entry.Mask, rect.X);
                Canvas.SetTop(entry.Mask, rect.Y);
                entry.Mask.Width = rect.Width;
                entry.Mask.Height = rect.Height;
            }
            else
            {
                Canvas.SetLeft(entry.Mask, 0);
                Canvas.SetTop(entry.Mask, 0);
                entry.Mask.Width = viewport.Width;
                entry.Mask.Height = viewport.Height;
            }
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

    private static bool SameMeasure(double a, double b) =>
        (double.IsNaN(a) && double.IsNaN(b)) || Math.Abs(a - b) <= 0.01;

    private static void UpdateResolvedPlacement(OverlayEntry entry, Rect anchor, Rect rect)
    {
        var options = entry.Options;
        var placement = options.Placement;
        var isAnchorRelative = placement < OverlayPlacement.ViewportCenter && !options.CoverTarget;
        var resolved = isAnchorRelative
            ? OverlayPlacementCalculator.ResolvePlacement(anchor, rect)
            : placement;
        var arrowOffset = options.ShowArrow && isAnchorRelative
            ? OverlayPlacementCalculator.ComputeArrowOffset(anchor, rect, resolved, 12)
            : 0;

        entry.Handle?.UpdatePlacement(resolved, arrowOffset);
        entry.Content.SetValue(OverlayManager.ResolvedPlacementProperty, resolved);
        entry.Content.SetValue(OverlayManager.ArrowOffsetProperty, arrowOffset);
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
            if (!entry.IsOpen)
            {
                continue;
            }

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
                    RequestClose(entry);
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

            RequestClose(entry);
            if (isModal)
            {
                e.Handled = true;
                break;
            }
        }
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (_entries.Count == 0)
        {
            return;
        }

        if (e.Key == Key.Escape)
        {
            for (var i = _entries.Count - 1; i >= 0; i--)
            {
                var entry = _entries[i];
                if (!entry.IsOpen || !entry.Options.DismissOnEscape)
                {
                    continue;
                }

                RequestClose(entry);
                e.Handled = true;
                break;
            }

            return;
        }

        if (e.Key == Key.Tab)
        {
            HandleTabKey(e);
        }
    }

    private void HandleTabKey(KeyEventArgs e)
    {
        OverlayEntry? target = null;
        for (var i = _entries.Count - 1; i >= 0; i--)
        {
            var entry = _entries[i];
            if (entry.IsOpen && IsFocusTrap(entry))
            {
                target = entry;
                break;
            }
        }

        if (target is null)
        {
            return;
        }

        var focusables = CollectFocusable(target.Content);
        if (focusables.Count == 0)
        {
            if (target.Content.Focusable)
            {
                Keyboard.Focus(target.Content);
                e.Handled = true;
            }

            return;
        }

        var current = Keyboard.FocusedElement as DependencyObject;
        var index = current is null ? -1 : focusables.FindIndex(item => ReferenceEquals(item, current) || IsInside(current, item));
        var forward = (Keyboard.Modifiers & ModifierKeys.Shift) == 0;
        var next = index < 0
            ? (forward ? 0 : focusables.Count - 1)
            : (index + (forward ? 1 : -1) + focusables.Count) % focusables.Count;
        Keyboard.Focus(focusables[next]);
        e.Handled = true;
    }

    private void ScheduleFocusFirst(OverlayEntry entry)
    {
        _window.Dispatcher.BeginInvoke(
            DispatcherPriority.Input,
            new Action(() =>
            {
                if (!entry.IsOpen || !entry.Content.IsLoaded)
                {
                    return;
                }

                FocusFirst(entry);
            }));
    }

    private static void FocusFirst(OverlayEntry entry)
    {
        var focusables = CollectFocusable(entry.Content);
        if (focusables.Count > 0)
        {
            Keyboard.Focus(focusables[0]);
            entry.FocusEntered = true;
        }
        else if (entry.Content.Focusable)
        {
            Keyboard.Focus(entry.Content);
            entry.FocusEntered = true;
        }
    }

    private static List<UIElement> CollectFocusable(DependencyObject root)
    {
        var result = new List<UIElement>();
        Collect(root, result);
        return result;
    }

    private static void Collect(DependencyObject node, List<UIElement> result)
    {
        if (node is UIElement element
            && element.Focusable
            && element.IsVisible
            && element.IsEnabled
            && KeyboardNavigation.GetIsTabStop(element) != false)
        {
            result.Add(element);
        }

        var count = VisualTreeHelper.GetChildrenCount(node);
        for (var i = 0; i < count; i++)
        {
            Collect(VisualTreeHelper.GetChild(node, i), result);
        }
    }

    private static void RestoreFocus(OverlayEntry entry)
    {
        var shouldRestore = entry.Options.RestoreFocus || IsFocusTrap(entry);
        if (!shouldRestore)
        {
            return;
        }

        if (entry.PreviousFocus is FrameworkElement { IsLoaded: true, IsVisible: true, IsEnabled: true } previous)
        {
            Keyboard.Focus(previous);
        }
    }

    private static bool IsFocusTrap(OverlayEntry entry) => entry.Options.FocusTrap || entry.Options.Modal;

    /// <summary>外部点击 / Esc 触发的关闭：存在 BeforeClose 时先询问，返回 true 才关闭。</summary>
    private async void RequestClose(OverlayEntry entry)
    {
        if (!entry.IsOpen || entry.ClosingPending)
        {
            return;
        }

        var guard = entry.Options.BeforeClose;
        if (guard is null)
        {
            CloseEntry(entry);
            return;
        }

        entry.ClosingPending = true;
        bool allow;
        try
        {
            allow = await guard();
        }
        catch (Exception)
        {
            // before-close 回调异常时不关闭浮层，避免把调用方异常吞成关闭动作
            allow = false;
        }
        finally
        {
            entry.ClosingPending = false;
        }

        if (allow && entry.IsOpen)
        {
            CloseEntry(entry);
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
        // 资源缺失时从默认调色板的语义令牌数据派生遮罩色（不写字面量颜色）
        var palette = ElPalette.Create(ElPalette.DefaultPrimary, ElThemeMode.Light);
        var brush = new SolidColorBrush(palette["Overlay"]);
        brush.Freeze();
        return brush;
    }
}
