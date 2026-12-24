using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>
/// Element Plus 风格时间线。用法：
/// <c>&lt;el:ElTimeline&gt;&lt;el:ElTimelineItem Timestamp="2026-03-01" Type="Success"&gt;发布 v0.5&lt;/el:ElTimelineItem&gt;…&lt;/el:ElTimeline&gt;</c>。
/// <para>
/// 对应 Element Plus <c>el-timeline</c>：节点类型（Primary / Success / Warning / Danger / Info）、镂空节点、
/// 时间戳与自定义内容、倒序（<see cref="Reverse"/>）、居中交替（<see cref="Center"/>）、隐藏时间戳（<see cref="HideTimestamp"/>）
/// 与自定义节点模板（<see cref="NodeTemplate"/> / <see cref="ElTimelineItem.NodeTemplate"/>）；最后一项的连接线自动隐藏。
/// </para>
/// </summary>
public class ElTimeline : ItemsControl
{
    /// <summary>是否倒序显示（由父级同步到条目），默认 false。</summary>
    public static readonly DependencyProperty ReverseProperty = DependencyProperty.Register(
        nameof(Reverse), typeof(bool), typeof(ElTimeline),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure, OnLayoutOptionChanged));

    /// <summary>是否将节点居中并左右交替显示时间戳与内容，默认 false。</summary>
    public static readonly DependencyProperty CenterProperty = DependencyProperty.Register(
        nameof(Center), typeof(bool), typeof(ElTimeline),
        new FrameworkPropertyMetadata(false, OnLayoutOptionChanged));

    /// <summary>是否隐藏时间戳列，默认 false。</summary>
    public static readonly DependencyProperty HideTimestampProperty = DependencyProperty.Register(
        nameof(HideTimestamp), typeof(bool), typeof(ElTimeline), new FrameworkPropertyMetadata(false));

    /// <summary>自定义节点模板（DataContext 为 <see cref="ElTimelineItem"/>），默认 null（使用内置圆点）。</summary>
    public static readonly DependencyProperty NodeTemplateProperty = DependencyProperty.Register(
        nameof(NodeTemplate), typeof(DataTemplate), typeof(ElTimeline),
        new FrameworkPropertyMetadata(null, OnLayoutOptionChanged));

    static ElTimeline()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElTimeline), new FrameworkPropertyMetadata(typeof(ElTimeline)));
    }

    /// <summary>初始化时间线并监听加载事件以同步末项标记。</summary>
    public ElTimeline()
    {
        Loaded += (_, _) => SyncItems();
    }

    /// <summary>是否倒序显示，默认 false。</summary>
    public bool Reverse
    {
        get => (bool)GetValue(ReverseProperty);
        set => SetValue(ReverseProperty, value);
    }

    /// <summary>是否将节点居中并左右交替，默认 false。</summary>
    public bool Center
    {
        get => (bool)GetValue(CenterProperty);
        set => SetValue(CenterProperty, value);
    }

    /// <summary>是否隐藏时间戳，默认 false。</summary>
    public bool HideTimestamp
    {
        get => (bool)GetValue(HideTimestampProperty);
        set => SetValue(HideTimestampProperty, value);
    }

    /// <summary>自定义节点模板，默认 null。</summary>
    public DataTemplate? NodeTemplate
    {
        get => (DataTemplate?)GetValue(NodeTemplateProperty);
        set => SetValue(NodeTemplateProperty, value);
    }

    /// <inheritdoc />
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        SyncItems();
    }

    private void SyncItems()
    {
        var items = Items.OfType<ElTimelineItem>().ToList();
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            item.NodeTemplateChanged -= OnItemNodeTemplateChanged;
            item.NodeTemplateChanged += OnItemNodeTemplateChanged;
            var visualIndex = Reverse ? items.Count - 1 - i : i;
            item.Index = visualIndex;
            item.IsLast = visualIndex == items.Count - 1;
            item.IsAlternate = Center && (visualIndex & 1) == 1;
            var template = item.NodeTemplate ?? NodeTemplate;
            item.EffectiveNodeTemplate = template;
            item.HasNodeTemplate = template is not null;
        }
    }

    private void OnItemNodeTemplateChanged(object? sender, EventArgs e) => SyncItems();

    private static void OnLayoutOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var timeline = (ElTimeline)d;
        timeline.SyncItems();
        timeline.InvalidateMeasure();
    }
}
