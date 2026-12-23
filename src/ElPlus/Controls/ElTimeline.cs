using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>
/// Element Plus 风格时间线。用法：
/// <c>&lt;el:ElTimeline&gt;&lt;el:ElTimelineItem Timestamp="2026-03-01" Type="Success"&gt;发布 v0.5&lt;/el:ElTimelineItem&gt;…&lt;/el:ElTimeline&gt;</c>。
/// <para>
/// 对应 Element Plus <c>el-timeline</c>：节点类型（Primary / Success / Warning / Danger / Info）、镂空节点、
/// 时间戳与自定义内容；最后一项的连接线自动隐藏。
/// </para>
/// </summary>
public class ElTimeline : ItemsControl
{
    static ElTimeline()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElTimeline), new FrameworkPropertyMetadata(typeof(ElTimeline)));
    }

    /// <summary>初始化时间线并监听加载事件以同步末项标记。</summary>
    public ElTimeline()
    {
        Loaded += (_, _) => UpdateIsLast();
    }

    /// <inheritdoc />
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        UpdateIsLast();
    }

    private void UpdateIsLast()
    {
        var items = Items.OfType<ElTimelineItem>().ToList();
        for (var i = 0; i < items.Count; i++)
        {
            items[i].IsLast = i == items.Count - 1;
        }
    }
}
