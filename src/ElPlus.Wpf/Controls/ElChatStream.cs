using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;

namespace ElPlus;

/// <summary>
/// AI 流式对话消息列表：用户气泡靠右走主色，助手气泡靠左走中性色，支持流式光标、失败重试与滚动跟随。
/// <para>
/// 消息由 <see cref="ElChatStreamMessage"/> 描述，正文 / 流式状态 / 失败状态变化通过 <see cref="INotifyPropertyChanged"/> 驱动刷新；
/// <see cref="AutoFollow"/> 为 true 时新消息与流式增量会自动滚动到底部；点击失败消息的重试按钮触发 <see cref="RetryRequested"/>。
/// </para>
/// </summary>
[TemplatePart(Name = PartBorder, Type = typeof(Border))]
[TemplatePart(Name = PartScrollViewer, Type = typeof(ScrollViewer))]
[TemplatePart(Name = PartMessages, Type = typeof(ItemsControl))]
public class ElChatStream : Control
{
    /// <summary>模板外框部件名。</summary>
    public const string PartBorder = "PART_Border";

    /// <summary>模板滚动容器部件名。</summary>
    public const string PartScrollViewer = "PART_ScrollViewer";

    /// <summary>模板消息列表部件名。</summary>
    public const string PartMessages = "PART_Messages";

    /// <summary>是否自动跟随到最新消息，默认 true。</summary>
    public static readonly DependencyProperty AutoFollowProperty = DependencyProperty.Register(
        nameof(AutoFollow),
        typeof(bool),
        typeof(ElChatStream),
        new FrameworkPropertyMetadata(true, OnAutoFollowChanged));

    private readonly HashSet<ElChatStreamMessage> _subscribed = new();
    private ScrollViewer? _scrollViewer;
    private ItemsControl? _messages;
    private readonly RoutedEventHandler _buttonClickHandler;

    static ElChatStream()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElChatStream), new FrameworkPropertyMetadata(typeof(ElChatStream)));
    }

    /// <summary>初始化流式对话消息列表。</summary>
    public ElChatStream()
    {
        _buttonClickHandler = OnButtonClick;
        Messages.CollectionChanged += OnMessagesChanged;
        AddHandler(ButtonBase.ClickEvent, _buttonClickHandler);
    }

    /// <summary>消息集合（按展示顺序）。</summary>
    public ObservableCollection<ElChatStreamMessage> Messages { get; } = new();

    /// <summary>是否自动跟随到最新消息，默认 true。</summary>
    public bool AutoFollow
    {
        get => (bool)GetValue(AutoFollowProperty);
        set => SetValue(AutoFollowProperty, value);
    }

    /// <summary>用户点击失败消息的重试按钮时触发。</summary>
    public event EventHandler<ElChatRetryEventArgs>? RetryRequested;

    /// <summary>立即滚动到消息列表底部（模板未装载时不做任何事）。</summary>
    public void ScrollToEnd()
    {
        _scrollViewer?.ScrollToEnd();
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _ = GetTemplateChild(PartBorder);
        _scrollViewer = GetTemplateChild(PartScrollViewer) as ScrollViewer;
        _messages = GetTemplateChild(PartMessages) as ItemsControl;
    }

    private static void OnAutoFollowChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var stream = (ElChatStream)d;
        if ((bool)e.NewValue)
        {
            stream.ScheduleScrollToEnd();
        }
    }

    private void OnMessagesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        foreach (var removed in _subscribed.Where(item => !Messages.Contains(item)).ToList())
        {
            removed.PropertyChanged -= OnMessagePropertyChanged;
            _subscribed.Remove(removed);
        }

        foreach (var item in Messages)
        {
            if (_subscribed.Add(item))
            {
                item.PropertyChanged += OnMessagePropertyChanged;
            }
        }

        if (AutoFollow)
        {
            ScheduleScrollToEnd();
        }
    }

    private void OnMessagePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (AutoFollow)
        {
            ScheduleScrollToEnd();
        }
    }

    private void ScheduleScrollToEnd()
    {
        if (Dispatcher is null || Dispatcher.HasShutdownStarted)
        {
            return;
        }

        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
        {
            if (AutoFollow)
            {
                ScrollToEnd();
            }
        }));
    }

    private void OnButtonClick(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is not DependencyObject source)
        {
            return;
        }

        var button = FindVisualParent<Button>(source);
        if (button is not null
            && string.Equals(button.Tag as string, "retry", StringComparison.Ordinal)
            && button.DataContext is ElChatStreamMessage message)
        {
            RetryRequested?.Invoke(this, new ElChatRetryEventArgs(message));
            e.Handled = true;
        }
    }

    private static T? FindVisualParent<T>(DependencyObject node) where T : DependencyObject
    {
        for (var current = node; current is not null; current = VisualTreeHelper.GetParent(current))
        {
            if (current is T match)
            {
                return match;
            }
        }

        return null;
    }
}
