using System.Windows;
using System.Windows.Markup;

namespace ElPlus;

/// <summary>时间线节点类型，对应 Element Plus <c>el-timeline-item</c> 的 <c>type</c>。</summary>
public enum ElTimelineItemType
{
    /// <summary>主要（默认）。</summary>
    Primary,

    /// <summary>成功。</summary>
    Success,

    /// <summary>警告。</summary>
    Warning,

    /// <summary>危险。</summary>
    Danger,

    /// <summary>信息。</summary>
    Info,
}

/// <summary>时间线条目模型，对应 Element Plus <c>el-timeline-item</c>。</summary>
[ContentProperty(nameof(Content))]
public class ElTimelineItem : DependencyObject
{
    /// <summary>时间戳文本，默认 null。</summary>
    public static readonly DependencyProperty TimestampProperty = DependencyProperty.Register(
        nameof(Timestamp), typeof(string), typeof(ElTimelineItem), new FrameworkPropertyMetadata(null));

    /// <summary>节点类型，默认 <see cref="ElTimelineItemType.Primary"/>。</summary>
    public static readonly DependencyProperty TypeProperty = DependencyProperty.Register(
        nameof(Type), typeof(ElTimelineItemType), typeof(ElTimelineItem), new FrameworkPropertyMetadata(ElTimelineItemType.Primary));

    /// <summary>是否镂空节点，默认 false。</summary>
    public static readonly DependencyProperty HollowProperty = DependencyProperty.Register(
        nameof(Hollow), typeof(bool), typeof(ElTimelineItem), new FrameworkPropertyMetadata(false));

    /// <summary>内容，默认 null。</summary>
    public static readonly DependencyProperty ContentProperty = DependencyProperty.Register(
        nameof(Content), typeof(object), typeof(ElTimelineItem), new FrameworkPropertyMetadata(null));

    /// <summary>是否为最后一项（由 <see cref="ElTimeline"/> 维护），默认 false。</summary>
    public static readonly DependencyProperty IsLastProperty = DependencyProperty.Register(
        nameof(IsLast), typeof(bool), typeof(ElTimelineItem), new FrameworkPropertyMetadata(false));

    /// <summary>条目在显示序列中的索引（由 <see cref="ElTimeline"/> 维护，从 0 开始），默认 0。</summary>
    public static readonly DependencyProperty IndexProperty = DependencyProperty.Register(
        nameof(Index), typeof(int), typeof(ElTimelineItem), new FrameworkPropertyMetadata(0));

    /// <summary>居中模式下是否位于右侧列（由 <see cref="ElTimeline"/> 维护），默认 false。</summary>
    public static readonly DependencyProperty IsAlternateProperty = DependencyProperty.Register(
        nameof(IsAlternate), typeof(bool), typeof(ElTimelineItem), new FrameworkPropertyMetadata(false));

    /// <summary>条目级自定义节点模板，默认 null（回退到父级 <see cref="ElTimeline.NodeTemplate"/>）。</summary>
    public static readonly DependencyProperty NodeTemplateProperty = DependencyProperty.Register(
        nameof(NodeTemplate), typeof(DataTemplate), typeof(ElTimelineItem), new FrameworkPropertyMetadata(null, OnNodeTemplateChanged));

    /// <summary>条目级节点模板变化时触发。</summary>
    public event EventHandler? NodeTemplateChanged;

    private static void OnNodeTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElTimelineItem)d).NodeTemplateChanged?.Invoke(d, EventArgs.Empty);

    /// <summary>实际生效的节点模板（由 <see cref="ElTimeline"/> 同步），默认 null。</summary>
    public static readonly DependencyProperty EffectiveNodeTemplateProperty = DependencyProperty.Register(
        nameof(EffectiveNodeTemplate), typeof(DataTemplate), typeof(ElTimelineItem), new FrameworkPropertyMetadata(null));

    /// <summary>是否设置了自定义节点模板（由 <see cref="ElTimeline"/> 同步），默认 false。</summary>
    public static readonly DependencyProperty HasNodeTemplateProperty = DependencyProperty.Register(
        nameof(HasNodeTemplate), typeof(bool), typeof(ElTimelineItem), new FrameworkPropertyMetadata(false));

    /// <summary>时间戳文本，默认 null。</summary>
    public string? Timestamp
    {
        get => (string?)GetValue(TimestampProperty);
        set => SetValue(TimestampProperty, value);
    }

    /// <summary>节点类型，默认 <see cref="ElTimelineItemType.Primary"/>。</summary>
    public ElTimelineItemType Type
    {
        get => (ElTimelineItemType)GetValue(TypeProperty);
        set => SetValue(TypeProperty, value);
    }

    /// <summary>是否镂空节点，默认 false。</summary>
    public bool Hollow
    {
        get => (bool)GetValue(HollowProperty);
        set => SetValue(HollowProperty, value);
    }

    /// <summary>内容，默认 null。</summary>
    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    /// <summary>是否为最后一项，默认 false。</summary>
    public bool IsLast
    {
        get => (bool)GetValue(IsLastProperty);
        set => SetValue(IsLastProperty, value);
    }

    /// <summary>条目在显示序列中的索引（从 0 开始），默认 0。</summary>
    public int Index
    {
        get => (int)GetValue(IndexProperty);
        set => SetValue(IndexProperty, value);
    }

    /// <summary>居中模式下是否位于右侧列，默认 false。</summary>
    public bool IsAlternate
    {
        get => (bool)GetValue(IsAlternateProperty);
        set => SetValue(IsAlternateProperty, value);
    }

    /// <summary>条目级自定义节点模板，默认 null。</summary>
    public DataTemplate? NodeTemplate
    {
        get => (DataTemplate?)GetValue(NodeTemplateProperty);
        set => SetValue(NodeTemplateProperty, value);
    }

    /// <summary>实际生效的节点模板，默认 null。</summary>
    public DataTemplate? EffectiveNodeTemplate
    {
        get => (DataTemplate?)GetValue(EffectiveNodeTemplateProperty);
        set => SetValue(EffectiveNodeTemplateProperty, value);
    }

    /// <summary>是否设置了自定义节点模板，默认 false。</summary>
    public bool HasNodeTemplate
    {
        get => (bool)GetValue(HasNodeTemplateProperty);
        set => SetValue(HasNodeTemplateProperty, value);
    }
}
