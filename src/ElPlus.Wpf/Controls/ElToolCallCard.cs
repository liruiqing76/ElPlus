using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>
/// AI 工具调用卡片列表：每个 <see cref="ElToolCall"/> 展示工具名、摘要、运行状态、耗时与可折叠的入参 / 结果。
/// <para>
/// 卡片头部点击（或键盘操作）双向切换 <see cref="ElToolCall.IsExpanded"/>；
/// 状态（待调用 / 调用中 / 成功 / 失败）到语义色与标签的映射由模板触发器完成，C# 只维护集合与模型。
/// </para>
/// </summary>
[TemplatePart(Name = PartBorder, Type = typeof(Border))]
[TemplatePart(Name = PartItems, Type = typeof(ItemsControl))]
public class ElToolCallCard : Control
{
    /// <summary>模板外框部件名。</summary>
    public const string PartBorder = "PART_Border";

    /// <summary>模板卡片列表部件名。</summary>
    public const string PartItems = "PART_Items";

    static ElToolCallCard()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElToolCallCard), new FrameworkPropertyMetadata(typeof(ElToolCallCard)));
    }

    /// <summary>工具调用卡片集合（按顺序展示）。</summary>
    public ObservableCollection<ElToolCall> Items { get; } = new();

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _ = GetTemplateChild(PartBorder);
        _ = GetTemplateChild(PartItems);
    }
}
