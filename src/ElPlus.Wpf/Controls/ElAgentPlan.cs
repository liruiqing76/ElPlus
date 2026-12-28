using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// AI Agent 任务计划：展示标题、摘要与步骤列表（状态、耗时、依赖、说明），并支持重新执行失败或跳过的步骤。
/// <para>
/// 每个步骤由 <see cref="ElAgentStep"/> 描述；模板中的“重新执行”按钮与 <see cref="Retry"/> 共用同一套逻辑：
/// 将步骤置为执行中并触发 <see cref="StepRetryRequested"/>，由宿主重新调度该步骤。
/// </para>
/// </summary>
[TemplatePart(Name = PartBorder, Type = typeof(Border))]
[TemplatePart(Name = PartItems, Type = typeof(ItemsControl))]
public class ElAgentPlan : Control
{
    /// <summary>模板外框部件名。</summary>
    public const string PartBorder = "PART_Border";

    /// <summary>模板步骤列表部件名。</summary>
    public const string PartItems = "PART_Items";

    private readonly RoutedEventHandler _buttonClickHandler;

    static ElAgentPlan()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElAgentPlan), new FrameworkPropertyMetadata(typeof(ElAgentPlan)));
    }

    /// <summary>初始化 Agent 任务计划控件。</summary>
    public ElAgentPlan()
    {
        _buttonClickHandler = OnButtonClick;
        AddHandler(ButtonBase.ClickEvent, _buttonClickHandler);
    }

    /// <summary>计划标题，默认“任务计划”。</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title),
        typeof(string),
        typeof(ElAgentPlan),
        new FrameworkPropertyMetadata("任务计划"));

    /// <summary>计划摘要（如“共 4 步 · 2 步已完成”）；null 或空白表示不展示。</summary>
    public static readonly DependencyProperty SummaryProperty = DependencyProperty.Register(
        nameof(Summary),
        typeof(string),
        typeof(ElAgentPlan),
        new FrameworkPropertyMetadata(string.Empty));

    /// <summary>计划步骤集合（按顺序展示）。</summary>
    public ObservableCollection<ElAgentStep> Items { get; } = new();

    /// <summary>计划标题。</summary>
    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>计划摘要；未设置时为空字符串。</summary>
    public string Summary
    {
        get => (string)GetValue(SummaryProperty);
        set => SetValue(SummaryProperty, value);
    }

    /// <summary>通过 <see cref="Retry"/> 请求重新执行某步骤时触发。</summary>
    public event EventHandler<ElAgentStepEventArgs>? StepRetryRequested;

    /// <summary>请求重新执行指定步骤。</summary>
    /// <param name="step">要重新执行的步骤，必须属于 <see cref="Items"/> 且处于失败或跳过状态。</param>
    /// <returns>步骤已置为执行中并触发事件返回 true；步骤不在集合中或当前不允许重新执行返回 false。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="step"/> 为 null 时抛出。</exception>
    public bool Retry(ElAgentStep step)
    {
        if (step is null)
        {
            throw new ArgumentNullException(nameof(step));
        }

        if (!Items.Contains(step) || !step.IsRetryEnabled)
        {
            return false;
        }

        step.Status = ElAgentStepStatus.Running;
        StepRetryRequested?.Invoke(this, new ElAgentStepEventArgs(step));
        return true;
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _ = GetTemplateChild(PartBorder);
        _ = GetTemplateChild(PartItems);
    }

    private void OnButtonClick(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is not DependencyObject source)
        {
            return;
        }

        var button = FindVisualParent<Button>(source);
        if (button?.DataContext is ElAgentStep step &&
            string.Equals(button.Tag as string, "retry", StringComparison.Ordinal))
        {
            Retry(step);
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
