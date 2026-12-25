using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace ElPlus;

/// <summary>
/// 全局轻提示服务，对应 Element Plus 的 <c>ElMessage</c>。用法：<c>ElMessage.Success("保存成功")</c>。
/// <para>
/// 同一窗口内消息按调用顺序垂直堆叠在顶部居中（每个窗口一个宿主面板，经 <see cref="OverlayManager"/> 的视口定位显示），
/// 支持自动关闭（<see cref="ElMessageOptions.Duration"/>）、手动关闭、<see cref="ElMessageOptions.Grouping"/> 合并、
/// <see cref="ElMessageOptions.Offset"/>、<see cref="ElMessageOptions.Plain"/>、自定义图标与 <see cref="ElMessageOptions.OnClose"/>，
/// 以及 <see cref="CloseAll"/>。
/// </para>
/// </summary>
public static class ElMessage
{
    /// <summary>关闭按钮部件名。</summary>
    public const string PartClose = "PART_Close";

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
            var offset = options.Offset ?? OverlayServiceHelper.ReadToken("ElMessageOffset", 16d);
            host = new MessageHost(window, offset);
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
        private readonly RoutedEventHandler _itemClickHandler;
        private readonly MouseButtonEventHandler _itemMouseUpHandler;
        private OverlayHandle? _overlay;

        public MessageHost(Window window, double offset)
        {
            _window = window;
            _itemClickHandler = OnItemClick;
            _itemMouseUpHandler = OnItemMouseUp;
            _panel.Orientation = Orientation.Vertical;
            _panel.HorizontalAlignment = HorizontalAlignment.Center;
            var options = new OverlayOptions
            {
                Placement = OverlayPlacement.ViewportTop,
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

        public ElMessageHandle Add(ElMessageOptions options)
        {
            if (options.Grouping)
            {
                var existing = _entries.FirstOrDefault(entry =>
                    entry.Grouping
                    && string.Equals(entry.Text, options.Text, StringComparison.Ordinal)
                    && entry.Type == options.Type);
                if (existing is not null)
                {
                    existing.Model.Count++;
                    RestartTimer(existing, options.Duration);
                    var groupedHandle = new ElMessageHandle(options.Text, _ => CloseEntry(existing));
                    existing.Handles.Add(new HandleBinding(groupedHandle, options.OnClose));
                    return groupedHandle;
                }
            }

            var model = new MessageModel
            {
                Text = options.Text,
                Type = options.Type,
                ShowClose = options.ShowClose,
                Plain = options.Plain,
                CustomIcon = options.Icon,
            };

            var item = new ContentControl
            {
                DataContext = model,
                Focusable = false,
                IsTabStop = false,
                Tag = options.CustomClass,
            };
            if (OverlayServiceHelper.ResolveStyle("ElMessageItem") is { } style)
            {
                item.Style = style;
            }

            item.AddHandler(ButtonBase.ClickEvent, _itemClickHandler);
            item.AddHandler(UIElement.PreviewMouseLeftButtonUpEvent, _itemMouseUpHandler);

            var entry = new MessageEntry(item, model, options);
            var handle = new ElMessageHandle(options.Text, _ => CloseEntry(entry));
            entry.OnClick = options.OnClick;
            entry.Handles.Add(new HandleBinding(handle, options.OnClose));
            _entries.Add(entry);
            _panel.Children.Add(item);
            RestartTimer(entry, options.Duration);
            return handle;
        }

        public void CloseAll()
        {
            foreach (var entry in _entries.ToArray())
            {
                CloseEntry(entry);
            }
        }

        private void RestartTimer(MessageEntry entry, double duration)
        {
            entry.Timer?.Stop();
            entry.Timer = null;
            if (duration <= 0)
            {
                return;
            }

            var timer = new DispatcherTimer(DispatcherPriority.Normal, _window.Dispatcher)
            {
                Interval = TimeSpan.FromMilliseconds(duration),
            };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                CloseEntry(entry);
            };
            entry.Timer = timer;
            timer.Start();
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
                entry.OnClick(entry.Handles[0].Handle);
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

            entry.OnClick(entry.Handles[0].Handle);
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

        private void CloseEntry(MessageEntry entry)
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
            CloseHandles(entry);

            if (_entries.Count == 0)
            {
                CloseHost();
            }
        }

        private static void CloseHandles(MessageEntry entry)
        {
            foreach (var binding in entry.Handles)
            {
                binding.Handle.MarkClosed();
                binding.OnClose?.Invoke(binding.Handle);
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
                CloseHandles(entry);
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
        public MessageEntry(ContentControl item, MessageModel model, ElMessageOptions options)
        {
            Item = item;
            Model = model;
            Grouping = options.Grouping;
            Text = options.Text;
            Type = options.Type;
        }

        public ContentControl Item { get; }

        public MessageModel Model { get; }

        public bool Grouping { get; }

        public string Text { get; }

        public ElMessageType Type { get; }

        public Action<ElMessageHandle>? OnClick { get; set; }

        public List<HandleBinding> Handles { get; } = new();

        public DispatcherTimer? Timer { get; set; }

        public bool Closed { get; set; }
    }

    private sealed class HandleBinding
    {
        public HandleBinding(ElMessageHandle handle, Action<ElMessageHandle>? onClose)
        {
            Handle = handle;
            OnClose = onClose;
        }

        public ElMessageHandle Handle { get; }

        public Action<ElMessageHandle>? OnClose { get; }
    }

    private sealed class MessageModel : INotifyPropertyChanged
    {
        private int _count = 1;

        public string Text { get; init; } = string.Empty;

        public ElMessageType Type { get; init; }

        public bool ShowClose { get; init; }

        public bool Plain { get; init; }

        public Geometry? CustomIcon { get; init; }

        public bool HasCustomIcon => CustomIcon is not null;

        public int Count
        {
            get => _count;
            set
            {
                if (_count == value)
                {
                    return;
                }

                _count = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Count)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CountText)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasCount)));
            }
        }

        public string CountText => Count > 1 ? $"×{Count}" : string.Empty;

        public bool HasCount => Count > 1;

        public event PropertyChangedEventHandler? PropertyChanged;
    }
}
