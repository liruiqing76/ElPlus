using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>通知中心条目。</summary>
public sealed class ElNotificationItem
{
    /// <summary>标题。</summary>
    public string Title { get; set; } = string.Empty;
    /// <summary>内容。</summary>
    public string? Message { get; set; }
    /// <summary>时间文本。</summary>
    public string? Time { get; set; }
    /// <summary>是否已读。</summary>
    public bool IsRead { get; set; }
}

/// <summary>
/// 通知中心：持久化消息列表（区别于瞬时 ElNotification）。
/// </summary>
public class ElNotificationCenter : Control
{
    static ElNotificationCenter()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElNotificationCenter), new FrameworkPropertyMetadata(typeof(ElNotificationCenter)));
    }

    /// <summary>消息列表。</summary>
    public static readonly DependencyProperty ItemsProperty = DependencyProperty.Register(
        nameof(Items), typeof(ObservableCollection<ElNotificationItem>), typeof(ElNotificationCenter),
        new FrameworkPropertyMetadata(null));

    /// <summary>标题；默认取 <see cref="ElLocale"/> 文案（中文为“通知中心”）。</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(ElNotificationCenter),
        new FrameworkPropertyMetadata("通知中心"));

    /// <summary>空状态文本；默认取 <see cref="ElLocale"/> 文案（中文为“暂无通知”）。</summary>
    public static readonly DependencyProperty EmptyTextProperty = DependencyProperty.Register(
        nameof(EmptyText), typeof(string), typeof(ElNotificationCenter),
        new FrameworkPropertyMetadata("暂无通知"));

    /// <summary>消息列表。</summary>
    public ObservableCollection<ElNotificationItem> Items { get => (ObservableCollection<ElNotificationItem>)GetValue(ItemsProperty); set => SetValue(ItemsProperty, value); }
    /// <summary>标题，默认取 <see cref="ElLocale"/> 文案（中文为“通知中心”）。</summary>
    public string Title
    {
        get => ElLocale.ReadDefaultText(this, TitleProperty, "el.notification.title");
        set => SetValue(TitleProperty, value);
    }
    /// <summary>空状态文本，默认取 <see cref="ElLocale"/> 文案（中文为“暂无通知”）。</summary>
    public string EmptyText
    {
        get => ElLocale.ReadDefaultText(this, EmptyTextProperty, "el.notification.empty");
        set => SetValue(EmptyTextProperty, value);
    }

    /// <summary>创建默认空列表。</summary>
    public ElNotificationCenter()
    {
        SetCurrentValue(ItemsProperty, new ObservableCollection<ElNotificationItem>());
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        ElLocale.ApplyDefaultText(this, TitleProperty, "el.notification.title");
        ElLocale.ApplyDefaultText(this, EmptyTextProperty, "el.notification.empty");
    }

    /// <summary>添加通知。</summary>
    public void Add(ElNotificationItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        Items.Insert(0, item);
    }

    /// <summary>全部标记为已读。</summary>
    public void MarkAllRead()
    {
        foreach (var i in Items) i.IsRead = true;
    }

    /// <summary>清空。</summary>
    public void Clear() => Items.Clear();
}
