using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace ElPlus;

/// <summary>
/// 全局通知服务，对应 Element Plus 的 <c>ElNotification</c>。用法：<c>ElNotification.Success("保存成功", "数据已写入")</c>。
/// <para>
/// 按 <see cref="ElNotificationOptions.Position"/> 在窗口四角之一堆叠显示，每个「窗口 × 位置」一个宿主面板，
/// 经 <see cref="OverlayManager"/> 的视口定位显示；支持标题、类型图标、自动关闭、手动关闭与 <see cref="CloseAll"/>。
/// </para>
/// </summary>
public static class ElNotification
{
    /// <summary>关闭按钮部件名。</summary>
    public const string PartClose = "PART_Close";

    private static readonly Dictionary<HostKey, NotificationHost> Hosts = new();

    /// <summary>显示一条通知。</summary>
    /// <param name="options">通知配置；为 null 抛出 <see cref="ArgumentNullException"/>。</param>
    /// <returns>可用于手动关闭的通知句柄。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> 为 null。</exception>
    /// <exception cref="InvalidOperationException">找不到已加载的宿主窗口。</exception>
    public static ElNotificationHandle Show(ElNotificationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var window = OverlayServiceHelper.ResolveOwner(options.Owner);
        var key = new HostKey(window, options.Position);
        if (!Hosts.TryGetValue(key, out var host) || host.IsClosed)
        {
            var offset = options.Offset ?? OverlayServiceHelper.ReadToken("ElNotificationOffset", 16d);
            host = new NotificationHost(window, options.Position, offset);
            Hosts[key] = host;
        }

        return host.Add(options);
    }

    /// <summary>显示一条通知（简写）。</summary>
    /// <param name="message">正文。</param>
    /// <param name="type">类型，默认 <see cref="ElMessageType.Info"/>。</param>
    /// <param name="duration">自动关闭毫秒数，默认 4500；小于等于 0 不自动关闭。</param>
    public static ElNotificationHandle Show(string message, ElMessageType type = ElMessageType.Info, double duration = 4500) =>
        Show(new ElNotificationOptions { Message = message, Type = type, Duration = duration });

    /// <summary>显示成功通知。</summary>
    public static ElNotificationHandle Success(string? title, string message, double duration = 4500) =>
        Show(new ElNotificationOptions { Title = title, Message = message, Type = ElMessageType.Success, Duration = duration });

    /// <summary>显示警告通知。</summary>
    public static ElNotificationHandle Warning(string? title, string message, double duration = 4500) =>
        Show(new ElNotificationOptions { Title = title, Message = message, Type = ElMessageType.Warning, Duration = duration });

    /// <summary>显示信息通知。</summary>
    public static ElNotificationHandle Info(string? title, string message, double duration = 4500) =>
        Show(new ElNotificationOptions { Title = title, Message = message, Type = ElMessageType.Info, Duration = duration });

    /// <summary>显示错误通知。</summary>
    public static ElNotificationHandle Error(string? title, string message, double duration = 4500) =>
        Show(new ElNotificationOptions { Title = title, Message = message, Type = ElMessageType.Error, Duration = duration });

    /// <summary>关闭指定窗口上的全部通知；<paramref name="window"/> 为 null 时关闭所有窗口的通知。</summary>
    /// <param name="window">目标窗口；null 表示全部窗口。</param>
    public static void CloseAll(Window? window = null)
    {
        foreach (var pair in Hosts.ToArray())
        {
            if (window is null || ReferenceEquals(pair.Key.Window, window))
            {
                pair.Value.CloseAll();
            }
        }
    }

    private readonly record struct HostKey(Window Window, ElNotificationPosition Position);

    private sealed class NotificationHost
    {
        private readonly Window _window;
        private readonly ElNotificationPosition _position;
        private readonly StackPanel _panel = new();
        private readonly List<NotificationEntry> _entries = new();
        private readonly RoutedEventHandler _itemClickHandler;
        private readonly MouseButtonEventHandler _itemMouseUpHandler;
        private OverlayHandle? _overlay;

        public NotificationHost(Window window, ElNotificationPosition position, double offset)
        {
            _window = window;
            _position = position;
            _itemClickHandler = OnItemClick;
            _itemMouseUpHandler = OnItemMouseUp;
            _panel.Orientation = Orientation.Vertical;
            _panel.HorizontalAlignment = position is ElNotificationPosition.TopLeft or ElNotificationPosition.BottomLeft
                ? HorizontalAlignment.Left
                : HorizontalAlignment.Right;

            var options = new OverlayOptions
            {
                Placement = MapPlacement(position),
                Offset = offset,
                Padding = 4,
                Flip = false,
                ShowArrow = false,
                DismissOnClickOutside = false,
                DismissOnEscape = false,
            };
            _overlay = OverlayManager.ShowForWindow(window, _panel, options);
            _overlay.Closed += OnOverlayClosed;
            window.Closed += OnWindowClosed;
        }

        public bool IsClosed => _overlay is null;

        public ElNotificationHandle Add(ElNotificationOptions options)
        {
            var title = string.IsNullOrWhiteSpace(options.Title) ? null : options.Title;
            var model = new NotificationModel
            {
                Title = title,
                Message = options.Message,
                Type = options.Type,
                ShowClose = options.ShowClose,
                CustomIcon = options.Icon,
            };

            var item = new ContentControl
            {
                DataContext = model,
                Focusable = false,
                IsTabStop = false,
                Tag = options.CustomClass,
            };
            if (OverlayServiceHelper.ResolveStyle("ElNotificationItem") is { } style)
            {
                item.Style = style;
            }

            item.AddHandler(ButtonBase.ClickEvent, _itemClickHandler);
            item.AddHandler(UIElement.PreviewMouseLeftButtonUpEvent, _itemMouseUpHandler);

            NotificationEntry? entry = null;
            var handle = new ElNotificationHandle(title, options.Message, _ =>
            {
                if (entry is not null)
                {
                    CloseEntry(entry);
                }
            });
            entry = new NotificationEntry(item, handle, options.OnClose);
            entry.OnClick = options.OnClick;
            _entries.Add(entry);
            _panel.Children.Add(item);

            if (options.Duration > 0)
            {
                var timer = new DispatcherTimer(DispatcherPriority.Normal, _window.Dispatcher)
                {
                    Interval = TimeSpan.FromMilliseconds(options.Duration),
                };
                timer.Tick += (_, _) =>
                {
                    timer.Stop();
                    CloseEntry(entry);
                };
                entry.Timer = timer;
                timer.Start();
            }

            return handle;
        }

        public void CloseAll()
        {
            foreach (var entry in _entries.ToArray())
            {
                CloseEntry(entry);
            }
        }

        private void OnItemClick(object sender, RoutedEventArgs e)
        {
            if (sender is not ContentControl item)
            {
                return;
            }

            var entry = _entries.FirstOrDefault(candidate => ReferenceEquals(candidate.Item, item));
            if (entry is null)
            {
                return;
            }

            var source = e.OriginalSource as DependencyObject;
            if (entry.OnClick is not null && !IsCloseButtonSource(source, item) && !IsButtonSource(source, item))
            {
                entry.OnClick(entry.Handle);
            }

            CloseEntry(entry);
        }

        private void OnItemMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (sender is not ContentControl item)
            {
                return;
            }

            var entry = _entries.FirstOrDefault(candidate => ReferenceEquals(candidate.Item, item));
            var source = e.OriginalSource as DependencyObject;
            if (entry?.OnClick is null || IsCloseButtonSource(source, item) || IsButtonSource(source, item))
            {
                return;
            }

            entry.OnClick(entry.Handle);
        }

        private static bool IsButtonSource(DependencyObject? source, DependencyObject stopAt)
        {
            while (source is not null && !ReferenceEquals(source, stopAt))
            {
                if (source is ButtonBase)
                {
                    return true;
                }

                source = source is Visual or System.Windows.Media.Media3D.Visual3D
                    ? VisualTreeHelper.GetParent(source)
                    : LogicalTreeHelper.GetParent(source);
            }

            return false;
        }

        private static bool IsCloseButtonSource(DependencyObject? source, DependencyObject stopAt)
        {
            while (source is not null && !ReferenceEquals(source, stopAt))
            {
                if (source is Button { Name: PartClose })
                {
                    return true;
                }

                source = VisualTreeHelper.GetParent(source);
            }

            return false;
        }

        private void CloseEntry(NotificationEntry entry)
        {
            if (entry.Closed)
            {
                return;
            }

            entry.Closed = true;
            entry.Timer?.Stop();
            entry.Timer = null;
            entry.Item.RemoveHandler(ButtonBase.ClickEvent, _itemClickHandler);
            entry.Item.RemoveHandler(UIElement.PreviewMouseLeftButtonUpEvent, _itemMouseUpHandler);
            _panel.Children.Remove(entry.Item);
            _entries.Remove(entry);
            entry.Handle.MarkClosed();
            entry.OnClose?.Invoke(entry.Handle);

            if (_entries.Count == 0)
            {
                CloseHost();
            }
        }

        private void CloseHost()
        {
            if (_overlay is { } overlay)
            {
                _overlay = null;
                overlay.Closed -= OnOverlayClosed;
                overlay.Close();
            }

            _window.Closed -= OnWindowClosed;
            var key = new HostKey(_window, _position);
            if (Hosts.TryGetValue(key, out var current) && ReferenceEquals(current, this))
            {
                Hosts.Remove(key);
            }
        }

        private void OnOverlayClosed(object? sender, EventArgs e)
        {
            _overlay = null;
            _window.Closed -= OnWindowClosed;
            var key = new HostKey(_window, _position);
            if (Hosts.TryGetValue(key, out var current) && ReferenceEquals(current, this))
            {
                Hosts.Remove(key);
            }

            foreach (var entry in _entries.ToArray())
            {
                entry.Timer?.Stop();
                entry.Timer = null;
                entry.Closed = true;
                entry.Handle.MarkClosed();
                entry.OnClose?.Invoke(entry.Handle);
            }

            _entries.Clear();
            _panel.Children.Clear();
        }

        private void OnWindowClosed(object? sender, EventArgs e)
        {
            _window.Closed -= OnWindowClosed;
            CloseHost();
        }

        private static OverlayPlacement MapPlacement(ElNotificationPosition position) => position switch
        {
            ElNotificationPosition.TopLeft => OverlayPlacement.ViewportTopStart,
            ElNotificationPosition.BottomRight => OverlayPlacement.ViewportBottomEnd,
            ElNotificationPosition.BottomLeft => OverlayPlacement.ViewportBottomStart,
            _ => OverlayPlacement.ViewportTopEnd,
        };
    }

    private sealed class NotificationEntry
    {
        public NotificationEntry(ContentControl item, ElNotificationHandle handle, Action<ElNotificationHandle>? onClose)
        {
            Item = item;
            Handle = handle;
            OnClose = onClose;
        }

        public ContentControl Item { get; }

        public ElNotificationHandle Handle { get; }

        public Action<ElNotificationHandle>? OnClose { get; }

        public Action<ElNotificationHandle>? OnClick { get; set; }

        public DispatcherTimer? Timer { get; set; }

        public bool Closed { get; set; }
    }

    private sealed class NotificationModel
    {
        public string? Title { get; init; }

        public string Message { get; init; } = string.Empty;

        public ElMessageType Type { get; init; }

        public bool ShowClose { get; init; }

        public Geometry? CustomIcon { get; init; }

        public bool HasCustomIcon => CustomIcon is not null;
    }
}
