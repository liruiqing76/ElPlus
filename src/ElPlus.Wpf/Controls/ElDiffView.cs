using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// AI 代码 / 文本变更审核视图：按块展示差异行（新增 / 删除 / 上下文高亮），并支持逐块接受或拒绝。
/// <para>
/// 每个块由 <see cref="ElDiffBlock"/> 描述；模板中的接受 / 拒绝按钮与 <see cref="Accept"/> / <see cref="Reject"/> 共用同一套逻辑，
/// 决定变化时更新 <see cref="ElDiffBlock.Decision"/> 并触发 <see cref="DecisionChanged"/>。
/// </para>
/// </summary>
[TemplatePart(Name = PartBorder, Type = typeof(Border))]
[TemplatePart(Name = PartBlocks, Type = typeof(ItemsControl))]
public class ElDiffView : Control
{
    /// <summary>模板外框部件名。</summary>
    public const string PartBorder = "PART_Border";

    /// <summary>模板差异块列表部件名。</summary>
    public const string PartBlocks = "PART_Blocks";

    private readonly RoutedEventHandler _buttonClickHandler;

    static ElDiffView()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElDiffView), new FrameworkPropertyMetadata(typeof(ElDiffView)));
    }

    /// <summary>初始化代码 / 文本变更审核视图。</summary>
    public ElDiffView()
    {
        _buttonClickHandler = OnButtonClick;
        AddHandler(ButtonBase.ClickEvent, _buttonClickHandler);
    }

    /// <summary>差异块集合（按顺序展示）。</summary>
    public ObservableCollection<ElDiffBlock> Blocks { get; } = new();

    /// <summary>通过 <see cref="Accept"/> 或 <see cref="Reject"/> 改变某块决定时触发。</summary>
    public event EventHandler<ElDiffDecisionEventArgs>? DecisionChanged;

    /// <summary>接受指定差异块。</summary>
    /// <param name="block">要接受的差异块，必须属于 <see cref="Blocks"/>。</param>
    /// <returns>决定发生变化返回 true；块不在集合中或已是目标决定返回 false。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="block"/> 为 null 时抛出。</exception>
    public bool Accept(ElDiffBlock block) => SetDecision(block, ElDiffDecision.Accepted);

    /// <summary>拒绝指定差异块。</summary>
    /// <param name="block">要拒绝的差异块，必须属于 <see cref="Blocks"/>。</param>
    /// <returns>决定发生变化返回 true；块不在集合中或已是目标决定返回 false。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="block"/> 为 null 时抛出。</exception>
    public bool Reject(ElDiffBlock block) => SetDecision(block, ElDiffDecision.Rejected);

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _ = GetTemplateChild(PartBorder);
        _ = GetTemplateChild(PartBlocks);
    }

    private bool SetDecision(ElDiffBlock? block, ElDiffDecision decision)
    {
        if (block is null)
        {
            throw new ArgumentNullException(nameof(block));
        }

        if (!Blocks.Contains(block) || block.Decision == decision)
        {
            return false;
        }

        block.Decision = decision;
        DecisionChanged?.Invoke(this, new ElDiffDecisionEventArgs(block, decision));
        return true;
    }

    private void OnButtonClick(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is not DependencyObject source)
        {
            return;
        }

        var button = FindVisualParent<Button>(source);
        if (button?.DataContext is not ElDiffBlock block)
        {
            return;
        }

        if (string.Equals(button.Tag as string, "accept", StringComparison.Ordinal))
        {
            Accept(block);
            e.Handled = true;
        }
        else if (string.Equals(button.Tag as string, "reject", StringComparison.Ordinal))
        {
            Reject(block);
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
