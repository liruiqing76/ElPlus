using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 版 AI Agent 人工审批卡片：展示待执行操作的工具名、说明、参数预览与风险等级，
/// 并通过“允许本次 / 始终允许 / 拒绝”按钮让用户作出决定。
/// <para>
/// 控件只维护 <see cref="Decision"/> 并触发 <see cref="Decided"/>；风险等级与决策结果到文案 / 语义色的映射
/// 由 <see cref="GetRiskVisual"/> / <see cref="GetDecisionVisual"/> 完成，禁用状态下不响应点击。
/// </para>
/// </summary>
public class ElApprovalCard : ElControlBase
{
    private const float PadXDip = 14f;
    private const float PadYDip = 12f;
    private const float BorderWidthDip = 1f;
    private const float RadiusDip = 4f;
    private const float BadgeHeightDip = 22f;
    private const float BadgePadXDip = 8f;
    private const float TitleGapDip = 6f;
    private const float ToolGapDip = 6f;
    private const float ToolLabelGapDip = 6f;
    private const float DescriptionGapDip = 6f;
    private const float ArgumentsGapDip = 8f;
    private const float ArgumentsPadXDip = 8f;
    private const float ArgumentsPadYDip = 6f;
    private const float ActionsMarginTopDip = 10f;
    private const float ButtonHeightDip = 28f;
    private const float ButtonPadXDip = 12f;
    private const float ButtonGapDip = 8f;
    private const float ResultPadXDip = 10f;
    private const float ResultPadYDip = 6f;

    private enum ActionButton
    {
        None,
        Approve,
        Always,
        Reject,
    }

    private string _title = string.Empty;
    private string? _toolName;
    private string? _description;
    private string? _arguments;
    private ElApprovalRiskLevel _riskLevel = ElApprovalRiskLevel.Medium;
    private ElApprovalDecision _decision = ElApprovalDecision.Pending;
    private string _approveText = string.Empty;
    private string _alwaysText = string.Empty;
    private string _rejectText = string.Empty;
    private bool _allowAlways = true;
    private ActionButton _hoverButton = ActionButton.None;
    private ActionButton _pressedButton = ActionButton.None;
    private bool _updatingHeight;

    /// <summary>初始化人工审批卡片。</summary>
    public ElApprovalCard()
    {
        AccessibleRole = AccessibleRole.Grouping;
        TabStop = false;
        Size = new Size(420, 180);
        UpdatePreferredHeight();
    }

    /// <summary>审批标题，默认取 <see cref="ElWinLocale"/> 文案（中文为“操作确认”）。</summary>
    [DefaultValue("")]
    public string Title
    {
        get => _title.Length > 0 ? _title : ElWinLocale.Current.Get("el.ai.approval.title");
        set
        {
            var next = value ?? string.Empty;
            if (_title == next)
            {
                return;
            }

            _title = next;
            RefreshState();
        }
    }

    /// <summary>工具标识；null 或空白表示不展示。</summary>
    [DefaultValue(null)]
    public string? ToolName
    {
        get => _toolName;
        set => SetOptionalText(ref _toolName, value);
    }

    /// <summary>操作说明；null 或空白表示不展示。</summary>
    [DefaultValue(null)]
    public string? Description
    {
        get => _description;
        set => SetOptionalText(ref _description, value);
    }

    /// <summary>参数 / 命令预览；null 或空白表示不展示。</summary>
    [DefaultValue(null)]
    public string? Arguments
    {
        get => _arguments;
        set => SetOptionalText(ref _arguments, value);
    }

    /// <summary>风险等级，默认 <see cref="ElApprovalRiskLevel.Medium"/>。</summary>
    [DefaultValue(ElApprovalRiskLevel.Medium)]
    public ElApprovalRiskLevel RiskLevel
    {
        get => _riskLevel;
        set
        {
            if (_riskLevel == value)
            {
                return;
            }

            _riskLevel = value;
            Invalidate();
        }
    }

    /// <summary>当前决策结果，默认 <see cref="ElApprovalDecision.Pending"/>。</summary>
    [DefaultValue(ElApprovalDecision.Pending)]
    public ElApprovalDecision Decision
    {
        get => _decision;
        set
        {
            if (_decision == value)
            {
                return;
            }

            _decision = value;
            _hoverButton = ActionButton.None;
            _pressedButton = ActionButton.None;
            Cursor = Cursors.Default;
            RefreshState();
        }
    }

    /// <summary>“允许本次”按钮文案，默认取 <see cref="ElWinLocale"/> 文案（中文为“允许本次”）。</summary>
    [DefaultValue("")]
    public string ApproveText
    {
        get => _approveText.Length > 0 ? _approveText : ElWinLocale.Current.Get("el.ai.approval.approve");
        set => SetButtonText(ref _approveText, value);
    }

    /// <summary>“始终允许”按钮文案，默认取 <see cref="ElWinLocale"/> 文案（中文为“始终允许”）。</summary>
    [DefaultValue("")]
    public string AlwaysText
    {
        get => _alwaysText.Length > 0 ? _alwaysText : ElWinLocale.Current.Get("el.ai.approval.always");
        set => SetButtonText(ref _alwaysText, value);
    }

    /// <summary>“拒绝”按钮文案，默认取 <see cref="ElWinLocale"/> 文案（中文为“拒绝”）。</summary>
    [DefaultValue("")]
    public string RejectText
    {
        get => _rejectText.Length > 0 ? _rejectText : ElWinLocale.Current.Get("el.ai.approval.reject");
        set => SetButtonText(ref _rejectText, value);
    }

    /// <summary>是否显示“始终允许”按钮，默认 true。</summary>
    [DefaultValue(true)]
    public bool AllowAlways
    {
        get => _allowAlways;
        set
        {
            if (_allowAlways == value)
            {
                return;
            }

            _allowAlways = value;
            if (!value && _hoverButton == ActionButton.Always)
            {
                _hoverButton = ActionButton.None;
                Cursor = Cursors.Default;
            }

            Invalidate();
        }
    }

    /// <summary>是否仍处于等待决定状态（只读）；等价于 <see cref="Decision"/> 为 <see cref="ElApprovalDecision.Pending"/>。</summary>
    [Browsable(false)]
    public bool IsPending => _decision == ElApprovalDecision.Pending;

    /// <summary>用户作出审批决定后触发，携带新的决定。</summary>
    public event EventHandler<ElApprovalDecidedEventArgs>? Decided;

    /// <summary>允许本次操作；仅在等待决定状态生效并返回 true，否则返回 false 且不触发事件。</summary>
    public bool Approve() => Decide(ElApprovalDecision.Approved);

    /// <summary>始终允许同类操作；仅在等待决定状态生效并返回 true，否则返回 false 且不触发事件。</summary>
    public bool ApproveAlways() => Decide(ElApprovalDecision.ApprovedAlways);

    /// <summary>拒绝本次操作；仅在等待决定状态生效并返回 true，否则返回 false 且不触发事件。</summary>
    public bool Reject() => Decide(ElApprovalDecision.Rejected);

    /// <summary>取风险等级对应的徽标文案、背景色与前景色。</summary>
    internal static (string Label, Color Background, Color Foreground) GetRiskVisual(ElWinTheme theme, ElApprovalRiskLevel risk) => risk switch
    {
        ElApprovalRiskLevel.Low => (ElWinLocale.Current.Get("el.ai.risk.low"), theme.Color("SuccessLight9"), theme.Color("Success")),
        ElApprovalRiskLevel.High => (ElWinLocale.Current.Get("el.ai.risk.high"), theme.Color("DangerLight9"), theme.Color("Danger")),
        _ => (ElWinLocale.Current.Get("el.ai.risk.medium"), theme.Color("WarningLight9"), theme.Color("Warning")),
    };

    /// <summary>取决策结果对应的结果条文案、背景色与前景色；等待决定时返回空文案。</summary>
    internal static (string Label, Color Background, Color Foreground) GetDecisionVisual(ElWinTheme theme, ElApprovalDecision decision) => decision switch
    {
        ElApprovalDecision.Approved => (ElWinLocale.Current.Get("el.ai.decision.approved"), theme.Color("SuccessLight9"), theme.Color("Success")),
        ElApprovalDecision.ApprovedAlways => (ElWinLocale.Current.Get("el.ai.decision.approvedAlways"), theme.Color("SuccessLight9"), theme.Color("Success")),
        ElApprovalDecision.Rejected => (ElWinLocale.Current.Get("el.ai.decision.rejected"), theme.Color("DangerLight9"), theme.Color("Danger")),
        _ => (string.Empty, theme.Color("BgBase"), theme.Color("TextSecondary")),
    };

    /// <summary>取“允许本次”按钮的点击区域（控件坐标）。</summary>
    internal RectangleF GetApproveBounds() => BuildLayouts(Theme).ApproveRect;

    /// <summary>取“始终允许”按钮的点击区域（控件坐标）。</summary>
    internal RectangleF GetAlwaysBounds() => BuildLayouts(Theme).AlwaysRect;

    /// <summary>取“拒绝”按钮的点击区域（控件坐标）。</summary>
    internal RectangleF GetRejectBounds() => BuildLayouts(Theme).RejectRect;

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        UpdatePreferredHeight();
    }

    /// <inheritdoc />
    protected override void OnControlSizeChanged()
    {
        UpdatePreferredHeight();
    }

    /// <inheritdoc />
    protected override void OnThemeChanged()
    {
        base.OnThemeChanged();
        UpdatePreferredHeight();
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnLocaleChanged()
    {
        base.OnLocaleChanged();
        UpdatePreferredHeight();
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (!_updatingHeight)
        {
            UpdatePreferredHeight();
        }
    }

    /// <inheritdoc />
    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        _hoverButton = ActionButton.None;
        _pressedButton = ActionButton.None;
        Cursor = Cursors.Default;
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var hit = Enabled && IsPending ? HitTestButton(e.Location) : ActionButton.None;
        if (hit != _hoverButton)
        {
            _hoverButton = hit;
            Cursor = hit == ActionButton.None ? Cursors.Default : Cursors.Hand;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverButton != ActionButton.None || _pressedButton != ActionButton.None)
        {
            _hoverButton = ActionButton.None;
            _pressedButton = ActionButton.None;
            Cursor = Cursors.Default;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (!Enabled || e.Button != MouseButtons.Left || !IsPending)
        {
            return;
        }

        _pressedButton = HitTestButton(e.Location);
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        var pressed = _pressedButton;
        _pressedButton = ActionButton.None;
        base.OnMouseUp(e);
        if (pressed != ActionButton.None && Enabled && e.Button == MouseButtons.Left && HitTestButton(e.Location) == pressed)
        {
            switch (pressed)
            {
                case ActionButton.Approve:
                    Approve();
                    break;
                case ActionButton.Always:
                    ApproveAlways();
                    break;
                case ActionButton.Reject:
                    Reject();
                    break;
            }
        }

        Invalidate();
    }

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var radius = ScaleF(RadiusDip);
        var cardRect = new RectangleF(bounds.X, bounds.Y, Math.Max(1f, bounds.Width), Math.Max(1f, bounds.Height));
        ElPainter.FillRounded(g, cardRect, radius, Enabled ? theme.Color("BgBase") : theme.Color("DisabledBg"));
        ElPainter.DrawRounded(
            g,
            cardRect,
            radius,
            Enabled ? theme.Color("BorderLight") : theme.Color("DisabledBorder"),
            ScaleF(BorderWidthDip));

        var titleFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Bold, DpiScale);
        var bodyFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
        var smallFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        var monoFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale, true);
        var layout = BuildLayouts(theme, titleFont, bodyFont, smallFont, monoFont);

        var textPrimary = Enabled ? theme.Color("TextPrimary") : theme.Color("DisabledText");
        var textRegular = Enabled ? theme.Color("TextRegular") : theme.Color("DisabledText");
        var textSecondary = Enabled ? theme.Color("TextSecondary") : theme.Color("DisabledText");
        var textPlaceholder = Enabled ? theme.Color("TextPlaceholder") : theme.Color("DisabledText");

        ElPainter.DrawText(
            g,
            Title,
            Rectangle.Round(layout.TitleRect),
            titleFont,
            textPrimary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        var risk = GetRiskVisual(theme, RiskLevel);
        ElPainter.FillRounded(g, layout.BadgeRect, radius, Enabled ? risk.Background : theme.Color("DisabledBg"));
        ElPainter.DrawText(
            g,
            risk.Label,
            Rectangle.Round(layout.BadgeRect),
            smallFont,
            Enabled ? risk.Foreground : theme.Color("DisabledText"),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

        if (layout.ToolRect.Height > 0f && !string.IsNullOrEmpty(ToolName))
        {
            ElPainter.DrawText(
                g,
                ElWinLocale.Current.Get("el.common.tool"),
                Rectangle.Round(layout.ToolLabelRect),
                smallFont,
                textPlaceholder,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            ElPainter.DrawText(
                g,
                ToolName,
                Rectangle.Round(layout.ToolRect),
                smallFont,
                textSecondary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        if (layout.DescriptionRect.Height > 0f && !string.IsNullOrEmpty(Description))
        {
            ElPainter.DrawText(
                g,
                Description,
                Rectangle.Round(layout.DescriptionRect),
                bodyFont,
                textRegular,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        }

        if (layout.ArgumentsBoxRect.Height > 0f && !string.IsNullOrEmpty(Arguments))
        {
            ElPainter.FillRounded(g, layout.ArgumentsBoxRect, radius, Enabled ? theme.Color("FillLight") : theme.Color("DisabledBg"));
            ElPainter.DrawText(
                g,
                Arguments,
                Rectangle.Round(layout.ArgumentsTextRect),
                monoFont,
                textRegular,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        }

        if (IsPending)
        {
            var canHover = Enabled && IsPending;
            DrawButton(g, theme, layout.RejectRect, RejectText, ActionButton.Reject, smallFont, canHover);
            if (AllowAlways)
            {
                DrawButton(g, theme, layout.AlwaysRect, AlwaysText, ActionButton.Always, smallFont, canHover);
            }

            DrawButton(g, theme, layout.ApproveRect, ApproveText, ActionButton.Approve, smallFont, canHover);
        }
        else if (layout.ResultRect.Height > 0f)
        {
            var result = GetDecisionVisual(theme, Decision);
            ElPainter.FillRounded(g, layout.ResultRect, radius, Enabled ? result.Background : theme.Color("DisabledBg"));
            ElPainter.DrawText(
                g,
                result.Label,
                Rectangle.Round(layout.ResultTextRect),
                smallFont,
                Enabled ? result.Foreground : theme.Color("DisabledText"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }
    }

    private void DrawButton(
        Graphics g,
        ElWinTheme theme,
        RectangleF rect,
        string label,
        ActionButton button,
        Font font,
        bool canHover)
    {
        if (rect.Width <= 0f || rect.Height <= 0f)
        {
            return;
        }

        var hovered = canHover && _hoverButton == button;
        var pressed = canHover && _pressedButton == button;
        Color background;
        Color border;
        Color foreground;
        if (!Enabled)
        {
            background = theme.Color("DisabledBg");
            border = theme.Color("DisabledBorder");
            foreground = theme.Color("DisabledText");
        }
        else
        {
            switch (button)
            {
                case ActionButton.Approve:
                    background = pressed ? theme.Color("PrimaryDark2") : hovered ? theme.Color("PrimaryLight3") : theme.Color("Primary");
                    border = background;
                    foreground = theme.Color("White");
                    break;
                case ActionButton.Always:
                    background = pressed ? theme.Color("PrimaryLight5") : hovered ? theme.Color("PrimaryLight7") : theme.Color("PrimaryLight9");
                    border = theme.Color("PrimaryLight5");
                    foreground = theme.Color("Primary");
                    break;
                default:
                    background = pressed ? theme.Color("DangerLight5") : hovered ? theme.Color("DangerLight3") : theme.Color("DangerLight9");
                    border = theme.Color("DangerLight5");
                    foreground = theme.Color("Danger");
                    break;
            }
        }

        var radius = ScaleF(RadiusDip);
        ElPainter.FillRounded(g, rect, radius, background);
        ElPainter.DrawRounded(g, rect, radius, border, ScaleF(BorderWidthDip));
        ElPainter.DrawText(
            g,
            label,
            Rectangle.Round(rect),
            font,
            foreground,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
    }

    private ActionButton HitTestButton(Point location)
    {
        var layout = BuildLayouts(Theme);
        if (layout.ApproveRect.Contains(location))
        {
            return ActionButton.Approve;
        }

        if (AllowAlways && layout.AlwaysRect.Contains(location))
        {
            return ActionButton.Always;
        }

        if (layout.RejectRect.Contains(location))
        {
            return ActionButton.Reject;
        }

        return ActionButton.None;
    }

    private ApprovalLayout BuildLayouts(ElWinTheme theme)
    {
        var titleFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Bold, DpiScale);
        var bodyFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
        var smallFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        var monoFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale, true);
        return BuildLayouts(theme, titleFont, bodyFont, smallFont, monoFont);
    }

    private ApprovalLayout BuildLayouts(ElWinTheme theme, Font titleFont, Font bodyFont, Font smallFont, Font monoFont)
    {
        var padX = ScaleF(PadXDip);
        var padY = ScaleF(PadYDip);
        var width = Math.Max(1f, Width);
        var left = padX;
        var right = Math.Max(left + 1f, width - padX);
        var contentWidth = Math.Max(1f, right - left);
        var y = padY;

        var risk = GetRiskVisual(theme, RiskLevel);
        var badgeHeight = ScaleF(BadgeHeightDip);
        var badgeWidth = Math.Max(1f, TextRenderer.MeasureText(risk.Label, smallFont).Width) + ScaleF(BadgePadXDip) * 2f;
        var headerHeight = Math.Max(titleFont.Height, badgeHeight);
        var badgeRect = new RectangleF(right - badgeWidth, y + (headerHeight - badgeHeight) / 2f, badgeWidth, badgeHeight);
        var titleRect = new RectangleF(left, y, Math.Max(0f, badgeRect.Left - ScaleF(TitleGapDip) - left), headerHeight);
        y += headerHeight;

        var toolLabelRect = RectangleF.Empty;
        var toolRect = RectangleF.Empty;
        if (!string.IsNullOrEmpty(ToolName))
        {
            y += ScaleF(ToolGapDip);
            var labelWidth = Math.Max(1f, TextRenderer.MeasureText(ElWinLocale.Current.Get("el.common.tool"), smallFont).Width);
            var height = (float)smallFont.Height;
            toolLabelRect = new RectangleF(left, y, labelWidth, height);
            toolRect = new RectangleF(toolLabelRect.Right + ScaleF(ToolLabelGapDip), y, Math.Max(0f, right - toolLabelRect.Right - ScaleF(ToolLabelGapDip)), height);
            y += height;
        }

        var descriptionRect = RectangleF.Empty;
        if (!string.IsNullOrEmpty(Description))
        {
            y += ScaleF(DescriptionGapDip);
            var measured = TextRenderer.MeasureText(
                Description,
                bodyFont,
                new Size(Math.Max(1, (int)Math.Ceiling(contentWidth)), int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            var height = Math.Max(bodyFont.Height, measured.Height);
            descriptionRect = new RectangleF(left, y, contentWidth, height);
            y += height;
        }

        var argumentsBoxRect = RectangleF.Empty;
        var argumentsTextRect = RectangleF.Empty;
        if (!string.IsNullOrEmpty(Arguments))
        {
            y += ScaleF(ArgumentsGapDip);
            var innerPadX = ScaleF(ArgumentsPadXDip);
            var innerPadY = ScaleF(ArgumentsPadYDip);
            var innerWidth = Math.Max(1f, contentWidth - innerPadX * 2f);
            var measured = TextRenderer.MeasureText(
                Arguments,
                monoFont,
                new Size(Math.Max(1, (int)Math.Ceiling(innerWidth)), int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            var textHeight = Math.Max(monoFont.Height, measured.Height);
            var boxHeight = textHeight + innerPadY * 2f;
            argumentsBoxRect = new RectangleF(left, y, contentWidth, boxHeight);
            argumentsTextRect = new RectangleF(left + innerPadX, y + innerPadY, innerWidth, textHeight);
            y += boxHeight;
        }

        y += ScaleF(ActionsMarginTopDip);
        var approveRect = RectangleF.Empty;
        var alwaysRect = RectangleF.Empty;
        var rejectRect = RectangleF.Empty;
        var resultRect = RectangleF.Empty;
        var resultTextRect = RectangleF.Empty;
        if (IsPending)
        {
            var buttonHeight = ScaleF(ButtonHeightDip);
            var buttonPadX = ScaleF(ButtonPadXDip);
            var gap = ScaleF(ButtonGapDip);
            var approveWidth = MeasureButtonWidth(ApproveText, smallFont, buttonPadX);
            var rejectWidth = MeasureButtonWidth(RejectText, smallFont, buttonPadX);
            var alwaysWidth = AllowAlways ? MeasureButtonWidth(AlwaysText, smallFont, buttonPadX) : 0f;

            approveRect = new RectangleF(right - approveWidth, y, approveWidth, buttonHeight);
            var cursor = approveRect.Left;
            if (AllowAlways)
            {
                alwaysRect = new RectangleF(cursor - gap - alwaysWidth, y, alwaysWidth, buttonHeight);
                cursor = alwaysRect.Left;
            }

            rejectRect = new RectangleF(cursor - gap - rejectWidth, y, rejectWidth, buttonHeight);
            y += buttonHeight;
        }
        else
        {
            var resultHeight = smallFont.Height + ScaleF(ResultPadYDip) * 2f;
            resultRect = new RectangleF(left, y, contentWidth, resultHeight);
            var inset = ScaleF(ResultPadXDip);
            resultTextRect = new RectangleF(left + inset, y, Math.Max(0f, contentWidth - inset * 2f), resultHeight);
            y += resultHeight;
        }

        return new ApprovalLayout(
            titleRect,
            badgeRect,
            toolLabelRect,
            toolRect,
            descriptionRect,
            argumentsBoxRect,
            argumentsTextRect,
            rejectRect,
            alwaysRect,
            approveRect,
            resultRect,
            resultTextRect,
            Math.Max(ScaleF(60f), y + padY));
    }

    private static float MeasureButtonWidth(string text, Font font, float padX) =>
        Math.Max(1f, TextRenderer.MeasureText(text ?? string.Empty, font).Width) + padX * 2f;

    private void UpdatePreferredHeight()
    {
        if (_updatingHeight || IsDisposed || Width <= 0)
        {
            return;
        }

        var target = Math.Max(1, (int)Math.Round(BuildLayouts(Theme).TotalHeight));
        if (Height == target)
        {
            return;
        }

        _updatingHeight = true;
        try
        {
            Height = target;
        }
        finally
        {
            _updatingHeight = false;
        }
    }

    private void RefreshState()
    {
        UpdatePreferredHeight();
        Invalidate();
    }

    private bool Decide(ElApprovalDecision decision)
    {
        if (_decision != ElApprovalDecision.Pending)
        {
            return false;
        }

        _decision = decision;
        _hoverButton = ActionButton.None;
        _pressedButton = ActionButton.None;
        Cursor = Cursors.Default;
        RefreshState();
        Decided?.Invoke(this, new ElApprovalDecidedEventArgs(decision));
        return true;
    }

    private void SetOptionalText(ref string? field, string? value)
    {
        var next = string.IsNullOrWhiteSpace(value) ? null : value;
        if (field == next)
        {
            return;
        }

        field = next;
        RefreshState();
    }

    private void SetButtonText(ref string field, string? value)
    {
        var next = string.IsNullOrWhiteSpace(value) ? string.Empty : value!;
        if (field == next)
        {
            return;
        }

        field = next;
        RefreshState();
    }

    private sealed class ApprovalLayout
    {
        public ApprovalLayout(
            RectangleF titleRect,
            RectangleF badgeRect,
            RectangleF toolLabelRect,
            RectangleF toolRect,
            RectangleF descriptionRect,
            RectangleF argumentsBoxRect,
            RectangleF argumentsTextRect,
            RectangleF rejectRect,
            RectangleF alwaysRect,
            RectangleF approveRect,
            RectangleF resultRect,
            RectangleF resultTextRect,
            float totalHeight)
        {
            TitleRect = titleRect;
            BadgeRect = badgeRect;
            ToolLabelRect = toolLabelRect;
            ToolRect = toolRect;
            DescriptionRect = descriptionRect;
            ArgumentsBoxRect = argumentsBoxRect;
            ArgumentsTextRect = argumentsTextRect;
            RejectRect = rejectRect;
            AlwaysRect = alwaysRect;
            ApproveRect = approveRect;
            ResultRect = resultRect;
            ResultTextRect = resultTextRect;
            TotalHeight = totalHeight;
        }

        public RectangleF TitleRect { get; }

        public RectangleF BadgeRect { get; }

        public RectangleF ToolLabelRect { get; }

        public RectangleF ToolRect { get; }

        public RectangleF DescriptionRect { get; }

        public RectangleF ArgumentsBoxRect { get; }

        public RectangleF ArgumentsTextRect { get; }

        public RectangleF RejectRect { get; }

        public RectangleF AlwaysRect { get; }

        public RectangleF ApproveRect { get; }

        public RectangleF ResultRect { get; }

        public RectangleF ResultTextRect { get; }

        public float TotalHeight { get; }
    }
}
