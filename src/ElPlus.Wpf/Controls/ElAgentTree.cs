using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>
/// AI 多 Agent / 子任务协作树：按层级展示每个 Agent 节点的状态、标题、耗时与说明，并支持展开 / 收起子节点。
/// <para>
/// 节点由 <see cref="ElAgentNode"/> 描述，展开状态与 <see cref="ElAgentNode.IsExpanded"/> 双向绑定；
/// 状态到文案与语义色的映射由数据模板触发器完成，C# 只维护集合与模型。
/// </para>
/// </summary>
[TemplatePart(Name = PartBorder, Type = typeof(Border))]
[TemplatePart(Name = PartTree, Type = typeof(TreeView))]
public class ElAgentTree : Control
{
    /// <summary>模板外框部件名。</summary>
    public const string PartBorder = "PART_Border";

    /// <summary>模板树视图部件名。</summary>
    public const string PartTree = "PART_Tree";

    static ElAgentTree()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElAgentTree), new FrameworkPropertyMetadata(typeof(ElAgentTree)));
    }

    /// <summary>协作树标题，默认“Agent 协作树”。</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title),
        typeof(string),
        typeof(ElAgentTree),
        new FrameworkPropertyMetadata("Agent 协作树"));

    /// <summary>协作树摘要（如“共 5 个节点 · 3 个已完成”）；null 或空白表示不展示。</summary>
    public static readonly DependencyProperty SummaryProperty = DependencyProperty.Register(
        nameof(Summary),
        typeof(string),
        typeof(ElAgentTree),
        new FrameworkPropertyMetadata(null, OnOptionalTextChanged));

    /// <summary>无节点时的空态文案，默认“暂无 Agent 节点”。</summary>
    public static readonly DependencyProperty EmptyTextProperty = DependencyProperty.Register(
        nameof(EmptyText),
        typeof(string),
        typeof(ElAgentTree),
        new FrameworkPropertyMetadata("暂无 Agent 节点"));

    /// <summary>顶层 Agent 节点集合（按顺序展示）。</summary>
    public ObservableCollection<ElAgentNode> Items { get; } = new();

    /// <summary>协作树标题。</summary>
    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>协作树摘要；未设置或空白时为 null。</summary>
    public string? Summary
    {
        get => (string?)GetValue(SummaryProperty);
        set => SetValue(SummaryProperty, value);
    }

    /// <summary>无节点时的空态文案。</summary>
    public string EmptyText
    {
        get => (string)GetValue(EmptyTextProperty);
        set => SetValue(EmptyTextProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _ = GetTemplateChild(PartBorder);
        _ = GetTemplateChild(PartTree);
    }

    private static void OnOptionalTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is string text && string.IsNullOrWhiteSpace(text))
        {
            ((ElAgentTree)d).SetCurrentValue(e.Property, null);
        }
    }
}
