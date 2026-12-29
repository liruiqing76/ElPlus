using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>
/// AI Agent 人工审批卡片：展示待执行操作的工具名、说明、参数预览与风险等级，并让用户做出允许本次 / 始终允许 / 拒绝的决定。
/// <para>
/// 控件只负责维护 <see cref="Decision"/> 状态并触发 <see cref="Decided"/> 事件，不直接执行任何操作；
/// 风险等级与决策结果到文案 / 语义色的映射由模板触发器完成。
/// </para>
/// </summary>
[TemplatePart(Name = PartBorder, Type = typeof(Border))]
[TemplatePart(Name = PartApproveButton, Type = typeof(Button))]
[TemplatePart(Name = PartAlwaysButton, Type = typeof(Button))]
[TemplatePart(Name = PartRejectButton, Type = typeof(Button))]
public class ElApprovalCard : Control
{
    /// <summary>模板外框部件名。</summary>
    public const string PartBorder = "PART_Border";

    /// <summary>“允许本次”按钮部件名。</summary>
    public const string PartApproveButton = "PART_ApproveButton";

    /// <summary>“始终允许”按钮部件名。</summary>
    public const string PartAlwaysButton = "PART_AlwaysButton";

    /// <summary>“拒绝”按钮部件名。</summary>
    public const string PartRejectButton = "PART_RejectButton";

    private Button? _approveButton;
    private Button? _alwaysButton;
    private Button? _rejectButton;

    static ElApprovalCard()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElApprovalCard), new FrameworkPropertyMetadata(typeof(ElApprovalCard)));
    }

    /// <summary>审批标题，默认“操作确认”。</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title),
        typeof(string),
        typeof(ElApprovalCard),
        new FrameworkPropertyMetadata("操作确认"));

    /// <summary>工具标识（如终端 / 写文件），null 或空白表示不展示。</summary>
    public static readonly DependencyProperty ToolNameProperty = DependencyProperty.Register(
        nameof(ToolName),
        typeof(string),
        typeof(ElApprovalCard),
        new FrameworkPropertyMetadata(null, OnOptionalTextChanged));

    /// <summary>操作说明，null 或空白表示不展示。</summary>
    public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(
        nameof(Description),
        typeof(string),
        typeof(ElApprovalCard),
        new FrameworkPropertyMetadata(null, OnOptionalTextChanged));

    /// <summary>参数 / 命令预览，null 或空白表示不展示。</summary>
    public static readonly DependencyProperty ArgumentsProperty = DependencyProperty.Register(
        nameof(Arguments),
        typeof(string),
        typeof(ElApprovalCard),
        new FrameworkPropertyMetadata(null, OnOptionalTextChanged));

    /// <summary>风险等级，默认 <see cref="ElApprovalRiskLevel.Medium"/>；决定风险徽标的文案与语义色。</summary>
    public static readonly DependencyProperty RiskLevelProperty = DependencyProperty.Register(
        nameof(RiskLevel),
        typeof(ElApprovalRiskLevel),
        typeof(ElApprovalCard),
        new FrameworkPropertyMetadata(ElApprovalRiskLevel.Medium));

    /// <summary>当前决策结果，默认 <see cref="ElApprovalDecision.Pending"/>。</summary>
    public static readonly DependencyProperty DecisionProperty = DependencyProperty.Register(
        nameof(Decision),
        typeof(ElApprovalDecision),
        typeof(ElApprovalCard),
        new FrameworkPropertyMetadata(ElApprovalDecision.Pending));

    /// <summary>“允许本次”按钮文案，默认“允许本次”。</summary>
    public static readonly DependencyProperty ApproveTextProperty = DependencyProperty.Register(
        nameof(ApproveText),
        typeof(string),
        typeof(ElApprovalCard),
        new FrameworkPropertyMetadata("允许本次"));

    /// <summary>“始终允许”按钮文案，默认“始终允许”。</summary>
    public static readonly DependencyProperty AlwaysTextProperty = DependencyProperty.Register(
        nameof(AlwaysText),
        typeof(string),
        typeof(ElApprovalCard),
        new FrameworkPropertyMetadata("始终允许"));

    /// <summary>“拒绝”按钮文案，默认“拒绝”。</summary>
    public static readonly DependencyProperty RejectTextProperty = DependencyProperty.Register(
        nameof(RejectText),
        typeof(string),
        typeof(ElApprovalCard),
        new FrameworkPropertyMetadata("拒绝"));

    /// <summary>是否显示“始终允许”按钮，默认 true；为 false 时隐藏该按钮。</summary>
    public static readonly DependencyProperty AllowAlwaysProperty = DependencyProperty.Register(
        nameof(AllowAlways),
        typeof(bool),
        typeof(ElApprovalCard),
        new FrameworkPropertyMetadata(true));

    /// <summary>审批标题。</summary>
    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>工具标识；未设置或空白时为 null。</summary>
    public string? ToolName
    {
        get => (string?)GetValue(ToolNameProperty);
        set => SetValue(ToolNameProperty, value);
    }

    /// <summary>操作说明；未设置或空白时为 null。</summary>
    public string? Description
    {
        get => (string?)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    /// <summary>参数 / 命令预览；未设置或空白时为 null。</summary>
    public string? Arguments
    {
        get => (string?)GetValue(ArgumentsProperty);
        set => SetValue(ArgumentsProperty, value);
    }

    /// <summary>风险等级。</summary>
    public ElApprovalRiskLevel RiskLevel
    {
        get => (ElApprovalRiskLevel)GetValue(RiskLevelProperty);
        set => SetValue(RiskLevelProperty, value);
    }

    /// <summary>当前决策结果。</summary>
    public ElApprovalDecision Decision
    {
        get => (ElApprovalDecision)GetValue(DecisionProperty);
        set => SetValue(DecisionProperty, value);
    }

    /// <summary>“允许本次”按钮文案。</summary>
    public string ApproveText
    {
        get => (string)GetValue(ApproveTextProperty);
        set => SetValue(ApproveTextProperty, value);
    }

    /// <summary>“始终允许”按钮文案。</summary>
    public string AlwaysText
    {
        get => (string)GetValue(AlwaysTextProperty);
        set => SetValue(AlwaysTextProperty, value);
    }

    /// <summary>“拒绝”按钮文案。</summary>
    public string RejectText
    {
        get => (string)GetValue(RejectTextProperty);
        set => SetValue(RejectTextProperty, value);
    }

    /// <summary>是否显示“始终允许”按钮。</summary>
    public bool AllowAlways
    {
        get => (bool)GetValue(AllowAlwaysProperty);
        set => SetValue(AllowAlwaysProperty, value);
    }

    /// <summary>是否仍处于等待决定状态（只读）；等价于 <see cref="Decision"/> 为 <see cref="ElApprovalDecision.Pending"/>。</summary>
    public bool IsPending => Decision == ElApprovalDecision.Pending;

    /// <summary>用户作出审批决定（允许本次 / 始终允许 / 拒绝）后触发，携带新的决定。</summary>
    public event EventHandler<ElApprovalDecidedEventArgs>? Decided;

    /// <summary>允许本次操作。</summary>
    /// <returns>当前处于等待决定状态并已记录决定返回 true；已决策时返回 false 且不触发 <see cref="Decided"/>。</returns>
    public bool Approve() => Decide(ElApprovalDecision.Approved);

    /// <summary>始终允许同类操作。</summary>
    /// <returns>当前处于等待决定状态并已记录决定返回 true；已决策时返回 false 且不触发 <see cref="Decided"/>。</returns>
    public bool ApproveAlways() => Decide(ElApprovalDecision.ApprovedAlways);

    /// <summary>拒绝本次操作。</summary>
    /// <returns>当前处于等待决定状态并已记录决定返回 true；已决策时返回 false 且不触发 <see cref="Decided"/>。</returns>
    public bool Reject() => Decide(ElApprovalDecision.Rejected);

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_approveButton is not null)
        {
            _approveButton.Click -= OnApproveClick;
        }

        if (_alwaysButton is not null)
        {
            _alwaysButton.Click -= OnAlwaysClick;
        }

        if (_rejectButton is not null)
        {
            _rejectButton.Click -= OnRejectClick;
        }

        base.OnApplyTemplate();
        _ = GetTemplateChild(PartBorder);
        _approveButton = GetTemplateChild(PartApproveButton) as Button;
        _alwaysButton = GetTemplateChild(PartAlwaysButton) as Button;
        _rejectButton = GetTemplateChild(PartRejectButton) as Button;

        if (_approveButton is not null)
        {
            _approveButton.Click += OnApproveClick;
        }

        if (_alwaysButton is not null)
        {
            _alwaysButton.Click += OnAlwaysClick;
        }

        if (_rejectButton is not null)
        {
            _rejectButton.Click += OnRejectClick;
        }
    }

    private static void OnOptionalTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is string text && string.IsNullOrWhiteSpace(text))
        {
            ((ElApprovalCard)d).SetCurrentValue(e.Property, null);
        }
    }

    private bool Decide(ElApprovalDecision decision)
    {
        if (Decision != ElApprovalDecision.Pending)
        {
            return false;
        }

        SetCurrentValue(DecisionProperty, decision);
        Decided?.Invoke(this, new ElApprovalDecidedEventArgs(decision));
        return true;
    }

    private void OnApproveClick(object sender, RoutedEventArgs e)
    {
        if (Approve())
        {
            e.Handled = true;
        }
    }

    private void OnAlwaysClick(object sender, RoutedEventArgs e)
    {
        if (ApproveAlways())
        {
            e.Handled = true;
        }
    }

    private void OnRejectClick(object sender, RoutedEventArgs e)
    {
        if (Reject())
        {
            e.Handled = true;
        }
    }
}
