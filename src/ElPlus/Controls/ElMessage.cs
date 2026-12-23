using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;

namespace ElPlus;

/// <summary>
/// 全局轻提示服务，对应 Element Plus 的 <c>ElMessage</c>。用法：<c>ElMessage.Success("保存成功")</c>。
/// <para>
/// 同一窗口内消息按调用顺序垂直堆叠在顶部居中（每个窗口一个宿主面板，经 <see cref="OverlayManager"/> 的视口定位显示），
/// 支持自动关闭（<see cref="ElMessageOptions.Duration"/>）、手动关闭与 <see cref="CloseAll"/>。
/// </para>
/// </summary>
public static class ElMessage
{
    private static readonly Dictionary<Window, MessageHost> Hosts = new();

    /// <summary>显示一条全局消息。</summary>
    /// <param name="options">消息配置；为 null 抛出 <see cref="ArgumentNullException"/>。</param>
    /// <returns>可用于手动关闭的消息句柄。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> 为 null。</exception>
    /// <exception cref="InvalidOperationException">找不到已加载的宿主窗口。</exception>
    public static ElMessageHandle Show(ElMessageOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var window = OverlayServiceHelper.ResolveOwner(options.Owner);
        if (!Hosts.TryGetValue(window, out var host) || host.IsClosed)
        {
            host = new MessageHost(window);
            Hosts[window] = host;
        }

        return host.Add(options);
    }

    /// <summary>显示一条全局消息（简写）。</summary>
    /// <param name="text">消息文本。</param>
    /// <param name="type">消息类型，默认 <see cref="ElMessageType.Info"/>。</param>
    /// <param name="duration">自动关闭毫秒数，默认 3000；小于等于 0 不自动关闭。</param>
    public static ElMessageHandle Show(string text, ElMessageType type = ElMessageType.Info, double duration = 3000) =>
        Show(new ElMessageOptions { Text = text, Type = type, Duration = duration });

    /// <summary>显示成功消息。</summary>
    public static ElMessageHandle Success(string text, double duration = 3000) =>
        Show(text, ElMessageType.Success, duration);

    /// <summary>显示警告消息。</summary>
    public static ElMessageHandle Warning(string text, double duration = 3000) =>
        Show(text, ElMessageType.Warning, duration);

    /// <summary>显示信息消息。</summary>
    public static ElMessageHandle Info(string text, double duration = 3000) =>
        Show(text, ElMessageType.Info, duration);

    /// <summary>显示错误消息。</summary>
    public static ElMessageHandle Error(string text, double duration = 3000) =>
        Show(text, ElMessageType.Error, duration);

    /// <summary>关闭指定窗口上的全部消息；<paramref name="window"/> 为 null 时关闭所有窗口的消息。</summary>
    /// <param name="window">目标窗口；null 表示全部窗口。</param>
    public static void CloseAll(Window? window = null)
    {
        if (window is not null)
        {
            if (Hosts.TryGetValue(window, out var host))
            {
                host.CloseAll();
            }

            return;
        }

        foreach (var host in Hosts.Values.ToArray())
        {
            host.CloseAll();
        }
    }

    private sealed class MessageHost
    {
        private readonly Window _window;
        private readonly StackPanel _panel = new();
        private readonly List<MessageEntry> _entries = new();
        private OverlayHandle? _overlay;

        public MessageHost(Window window)
        {
            _window = window;
            _panel.Orientation = Orientation.Vertical;
            _panel.HorizontalAlignment = HorizontalAlignment.Center;
            var options = new OverlayOptions
            {
                Placement = OverlayPlacement.ViewportTop,
                Offset = OverlayServiceHelper.ReadToken("ElMessageOffset", 16d),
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

        public ElMessageHandle Add(ElMessageOptions options)
        {
            var model = new MessageModel
            {
                Text = options.Text,
                Type = options.Type,
                ShowClose = options.ShowClose,
            };

            var item = new ContentControl
            {
                DataContext = model,
                Focusable = false,
                IsTabStop = false,
            };
            if (OverlayServiceHelper.ResolveStyle("ElMessageItem") is { } style)
            {
                item.Style = style;
            }

            item.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnItemClick));

            MessageEntry? entry = null;
            var handle = new ElMessageHandle(options.Text, _ =>
            {
                if (entry is not null)
                {
                    CloseEntry(entry);
                }
            });
            entry = new MessageEntry(item, handle);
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
            if (sender is ContentControl item)
            {
                var entry = _entries.FirstOrDefault(candidate => ReferenceEquals(candidate.Item, item));
                if (entry is not null)
                {
                    CloseEntry(entry);
                }
            }
        }

        private void CloseEntry(MessageEntry entry)
        {
            if (entry.Closed)
            {
                return;
            }

            entry.Closed = true;
            entry.Timer?.Stop();
            entry.Timer = null;
            entry.Item.RemoveHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnItemClick));
            _panel.Children.Remove(entry.Item);
            _entries.Remove(entry);
            entry.Handle.MarkClosed();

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
            if (Hosts.TryGetValue(_window, out var current) && ReferenceEquals(current, this))
            {
                Hosts.Remove(_window);
            }
        }

        private void OnOverlayClosed(object? sender, EventArgs e)
        {
            _overlay = null;
            _window.Closed -= OnWindowClosed;
            if (Hosts.TryGetValue(_window, out var current) && ReferenceEquals(current, this))
            {
                Hosts.Remove(_window);
            }

            foreach (var entry in _entries.ToArray())
            {
                entry.Timer?.Stop();
                entry.Timer = null;
                entry.Closed = true;
                entry.Handle.MarkClosed();
            }

            _entries.Clear();
            _panel.Children.Clear();
        }

        private void OnWindowClosed(object? sender, EventArgs e)
        {
            _window.Closed -= OnWindowClosed;
            CloseHost();
        }
    }

    private sealed class MessageEntry
    {
        public MessageEntry(ContentControl item, ElMessageHandle handle)
        {
            Item = item;
            Handle = handle;
        }

        public ContentControl Item { get; }

        public ElMessageHandle Handle { get; }

        public DispatcherTimer? Timer { get; set; }

        public bool Closed { get; set; }
    }

    private sealed class MessageModel
    {
        public string Text { get; init; } = string.Empty;

        public ElMessageType Type { get; init; }

        public bool ShowClose { get; init; }
    }
}
