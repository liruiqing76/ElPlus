using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 版 Agent 任务计划卡片：标题、摘要与步骤列表（状态点、标题、状态 / 耗时、详细说明、依赖与重新执行）。
/// <para>
/// 步骤状态映射到主题语义色；仅失败 / 跳过的步骤可重试，点击“重新执行”或调用 <see cref="Retry"/> 会把步骤状态置为执行中并触发
/// <see cref="StepRetryRequested"/>。模型属性变化通过 <see cref="INotifyPropertyChanged"/> 实时重算布局，宽度变化自动调整高度。
/// </para>
/// </summary>
public class ElAgentPlan : ElControlBase
{
    private const float CardPaddingXDip = 14f;
    private const float CardPaddingYDip = 12f;
    private const float BorderWidthDip = 1f;
    private const float SummaryGapDip = 8f;
    private const float ItemsMarginDip = 10f;
    private const float StepGapDip = 10f;
    private const float DotSizeDip = 8f;
    private const float DotBorderWidthDip = 1.5f;
    private const float DotGapDip = 8f;
    private const float DotTopDip = 5f;
    private const float StatusGapDip = 8f;
    private const float DurationGapDip = 6f;
    private const float DetailGapDip = 2f;
    private const float RetryHeightDip = 26f;
    private const float RetryPaddingXDip = 10f;
    private const float RetryGapDip = 10f;
    private const float RetryRadiusDip = 4f;
    private const float RetryBorderWidthDip = 1f;
    private readonly ObservableCollection<ElAgentStep> _items = new();
    private readonly HashSet<ElAgentStep> _subscribed = new();
    private string _title = string.Empty;
    private string _summary = string.Empty;
    private ElAgentStep? _hoverRetryStep;
    private ElAgentStep? _pressedRetryStep;
    private bool _updatingHeight;

    /// <summary>初始化任务计划卡片。</summary>
    public ElAgentPlan()
    {
        AccessibleRole = AccessibleRole.Grouping;
        TabStop = false;
        Size = new Size(460, 120);
        _items.CollectionChanged += OnItemsChanged;
        UpdatePreferredHeight();
    }

    /// <summary>卡片标题，默认取 <see cref="ElWinLocale"/> 文案（中文为“任务计划”）。</summary>
    [DefaultValue("")]
    public string Title
    {
        get => _title.Length > 0 ? _title : ElWinLocale.Current.Get("el.ai.plan.title");
        set
        {
            var next = value ?? string.Empty;
            if (_title == next)
            {
                return;
            }

            _title = next;
            UpdatePreferredHeight();
            Invalidate();
        }
    }

    /// <summary>标题右侧的摘要文本；null 或空表示不展示。</summary>
    [DefaultValue("")]
    public string Summary
    {
        get => _summary;
        set
        {
            var next = value ?? string.Empty;
            if (_summary == next)
            {
                return;
            }

            _summary = next;
            UpdatePreferredHeight();
            Invalidate();
        }
    }

    /// <summary>任务步骤集合（按顺序展示）。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ObservableCollection<ElAgentStep> Items => _items;

    /// <summary>步骤被请求重新执行时触发；事件参数提供对应步骤。</summary>
    public event EventHandler<ElAgentStepEventArgs>? StepRetryRequested;

    /// <summary>
    /// 请求重新执行指定步骤：仅当步骤属于 <see cref="Items"/> 且状态为失败或跳过时生效，
    /// 将步骤状态置为执行中并触发 <see cref="StepRetryRequested"/>。
    /// </summary>
    /// <param name="step">要重试的步骤。</param>
    /// <returns>已受理并触发事件返回 true；步骤不在集合中或当前状态不允许重试返回 false。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="step"/> 为 null 时抛出。</exception>
    public bool Retry(ElAgentStep step)
    {
        ElGuard.ThrowIfNull(step);
        if (!_items.Contains(step) || !step.IsRetryEnabled)
        {
            return false;
        }

        step.Status = ElAgentStepStatus.Running;
        StepRetryRequested?.Invoke(this, new ElAgentStepEventArgs(step));
        return true;
    }

    /// <summary>取指定索引步骤“重新执行”按钮的点击区域（控件坐标），用于测试与诊断；索引越界时返回空矩形。</summary>
    internal RectangleF GetRetryBounds(int index)
    {
        if (index < 0 || index >= _items.Count)
        {
            return RectangleF.Empty;
        }

        var layouts = BuildLayouts(Theme);
        return index < layouts.Steps.Count ? layouts.Steps[index].RetryRect : RectangleF.Empty;
    }

    /// <summary>取步骤状态对应的标签、语义色与是否空心状态点。</summary>
    internal static (string Label, Color Color, bool Outlined) GetStatusVisual(ElWinTheme theme, ElAgentStepStatus status) => status switch
    {
        ElAgentStepStatus.Running => (ElWinLocale.Current.Get("el.ai.step.running"), theme.Color("Primary"), false),
        ElAgentStepStatus.Success => (ElWinLocale.Current.Get("el.ai.step.success"), theme.Color("Success"), false),
        ElAgentStepStatus.Error => (ElWinLocale.Current.Get("el.ai.step.error"), theme.Color("Danger"), false),
        ElAgentStepStatus.Skipped => (ElWinLocale.Current.Get("el.ai.step.skipped"), theme.Color("Info"), false),
        _ => (ElWinLocale.Current.Get("el.ai.step.pending"), theme.Color("TextPlaceholder"), true),
    };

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
        _hoverRetryStep = null;
        _pressedRetryStep = null;
        Cursor = Cursors.Default;
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var step = Enabled ? HitRetry(e.Location) : null;
        if (!ReferenceEquals(step, _hoverRetryStep))
        {
            _hoverRetryStep = step;
            Cursor = step is not null && step.IsRetryEnabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverRetryStep is not null || _pressedRetryStep is not null)
        {
            _hoverRetryStep = null;
            _pressedRetryStep = null;
            Cursor = Cursors.Default;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (!Enabled || e.Button != MouseButtons.Left)
        {
            return;
        }

        var step = HitRetry(e.Location);
        _pressedRetryStep = step is not null && step.IsRetryEnabled ? step : null;
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        var pressed = _pressedRetryStep;
        _pressedRetryStep = null;
        base.OnMouseUp(e);
        if (pressed is not null && Enabled && e.Button == MouseButtons.Left && ReferenceEquals(HitRetry(e.Location), pressed))
        {
            Retry(pressed);
        }

        Invalidate();
    }

/// <summary>已订阅属性变更的步骤数量（用于测试与诊断）。</summary>
    internal int SubscribedModelCount => _subscribed.Count;

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
        var cardRect = new RectangleF(bounds.X, bounds.Y, Math.Max(1f, bounds.Width), Math.Max(1f, bounds.Height));
        ElPainter.FillRounded(g, cardRect, radius, Enabled ? theme.Color("BgBase") : theme.Color("DisabledBg"));
        ElPainter.DrawRounded(
            g,
            cardRect,
            radius,
            Enabled ? theme.Color("BorderLighter") : theme.Color("DisabledBorder"),
            ScaleF(BorderWidthDip));

        var titleFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Bold, DpiScale);
        var stepTitleFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Bold, DpiScale);
        var smallFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        var layout = BuildLayouts(theme, titleFont, stepTitleFont, smallFont);

        ElPainter.DrawText(
            g,
            Title,
            Rectangle.Round(layout.TitleRect),
            titleFont,
            Enabled ? theme.Color("TextPrimary") : theme.Color("DisabledText"),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        if (!string.IsNullOrEmpty(Summary))
        {
            ElPainter.DrawText(
                g,
                Summary,
                Rectangle.Round(layout.SummaryRect),
                smallFont,
                Enabled ? theme.Color("TextSecondary") : theme.Color("DisabledText"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        if (layout.Steps.Count == 0)
        {
            ElPainter.DrawText(
                g,
                ElWinLocale.Current.Get("el.ai.plan.empty"),
                Rectangle.Round(layout.EmptyRect),
                smallFont,
                theme.Color("TextPlaceholder"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            return;
        }

        var dotBorder = ScaleF(DotBorderWidthDip);
        var retryRadius = ScaleF(RetryRadiusDip);
        foreach (var stepLayout in layout.Steps)
        {
            var step = stepLayout.Step;
            var (statusLabel, statusColor, outlined) = GetStatusVisual(theme, step.Status);
            var dotColor = Enabled ? statusColor : theme.Color("DisabledText");
            if (outlined)
            {
                using var pen = new Pen(dotColor, Math.Max(1f, dotBorder));
                g.DrawEllipse(pen, stepLayout.DotRect);
            }
            else
            {
                using var brush = new SolidBrush(dotColor);
                g.FillEllipse(brush, stepLayout.DotRect);
            }

            ElPainter.DrawText(
                g,
                step.Title,
                Rectangle.Round(stepLayout.TitleRect),
                stepTitleFont,
                Enabled ? theme.Color("TextPrimary") : theme.Color("DisabledText"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            ElPainter.DrawText(
                g,
                statusLabel,
                Rectangle.Round(stepLayout.StatusRect),
                smallFont,
                Enabled ? statusColor : theme.Color("DisabledText"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            if (stepLayout.DurationRect.Width > 0f && !string.IsNullOrEmpty(step.DurationText))
            {
                ElPainter.DrawText(
                    g,
                    step.DurationText,
                    Rectangle.Round(stepLayout.DurationRect),
                    smallFont,
                    Enabled ? theme.Color("TextPlaceholder") : theme.Color("DisabledText"),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }

            if (stepLayout.DetailRect.Height > 0f && !string.IsNullOrEmpty(step.Detail))
            {
                ElPainter.DrawText(
                    g,
                    step.Detail,
                    Rectangle.Round(stepLayout.DetailRect),
                    smallFont,
                    Enabled ? theme.Color("TextSecondary") : theme.Color("DisabledText"),
                    TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            }

            if (stepLayout.DependsRect.Height > 0f && !string.IsNullOrEmpty(step.DependsOn))
            {
                var dependsText = ElWinLocale.Current.Format("el.common.dependency", step.DependsOn);
                ElPainter.DrawText(
                    g,
                    dependsText,
                    Rectangle.Round(stepLayout.DependsRect),
                    smallFont,
                    Enabled ? theme.Color("TextPlaceholder") : theme.Color("DisabledText"),
                    TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }

            var retryEnabled = Enabled && step.IsRetryEnabled;
            var hovered = retryEnabled && ReferenceEquals(step, _hoverRetryStep);
            var pressed = retryEnabled && ReferenceEquals(step, _pressedRetryStep);
            var buttonFill = !retryEnabled
                ? theme.Color("DisabledBg")
                : pressed ? theme.Color("Fill") : hovered ? theme.Color("FillLight") : theme.Color("BgBase");
            var buttonBorder = !retryEnabled
                ? theme.Color("DisabledBorder")
                : hovered || pressed ? theme.Color("Border") : theme.Color("BorderLight");
            var buttonText = retryEnabled ? theme.Color("TextRegular") : theme.Color("DisabledText");
            ElPainter.FillRounded(g, stepLayout.RetryRect, retryRadius, buttonFill);
            ElPainter.DrawRounded(g, stepLayout.RetryRect, retryRadius, buttonBorder, ScaleF(RetryBorderWidthDip));
            ElPainter.DrawText(
                g,
                ElWinLocale.Current.Get("el.ai.plan.retry"),
                Rectangle.Round(stepLayout.RetryRect),
                smallFont,
                buttonText,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }
    }

    private ElAgentStep? HitRetry(Point location)
    {
        var layouts = BuildLayouts(Theme);
        for (var i = layouts.Steps.Count - 1; i >= 0; i--)
        {
            if (layouts.Steps[i].RetryRect.Contains(location))
            {
                return layouts.Steps[i].Step;
            }
        }

        return null;
    }

    private PlanLayout BuildLayouts(ElWinTheme theme)
    {
        var titleFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Bold, DpiScale);
        var stepTitleFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Bold, DpiScale);
        var smallFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        return BuildLayouts(theme, titleFont, stepTitleFont, smallFont);
    }

    private PlanLayout BuildLayouts(ElWinTheme theme, Font titleFont, Font stepTitleFont, Font smallFont)
    {
        var padX = ScaleF(CardPaddingXDip);
        var padY = ScaleF(CardPaddingYDip);
        var width = Math.Max(1f, Width);
        var left = padX;
        var right = Math.Max(left + 1f, width - padX);
        var contentWidth = Math.Max(1f, right - left);
        var y = padY;

        var headerHeight = Math.Max(titleFont.Height, smallFont.Height);
        var summaryWidth = string.IsNullOrEmpty(Summary)
            ? 0f
            : Math.Max(1f, TextRenderer.MeasureText(Summary, smallFont).Width);
        var summaryLeft = right - summaryWidth;
        var summaryRect = summaryWidth > 0f
            ? new RectangleF(summaryLeft, y, summaryWidth, headerHeight)
            : RectangleF.Empty;
        var headerTitleWidth = summaryWidth > 0f
            ? Math.Max(0f, summaryLeft - ScaleF(SummaryGapDip) - left)
            : contentWidth;
        var headerTitleRect = new RectangleF(left, y, headerTitleWidth, headerHeight);
        y += headerHeight + ScaleF(ItemsMarginDip);

        var steps = new List<StepLayout>();
        if (_items.Count == 0)
        {
            var emptyRect = new RectangleF(left, y, contentWidth, smallFont.Height);
            y += smallFont.Height;
            return new PlanLayout(headerTitleRect, summaryRect, emptyRect, steps, Math.Max(ScaleF(60f), y + padY));
        }

        var dotSize = ScaleF(DotSizeDip);
        var dotGap = ScaleF(DotGapDip);
        var dotTop = ScaleF(DotTopDip);
        var statusGap = ScaleF(StatusGapDip);
        var durationGap = ScaleF(DurationGapDip);
        var detailGap = ScaleF(DetailGapDip);
        var retryGap = ScaleF(RetryGapDip);
        var retryPadX = ScaleF(RetryPaddingXDip);
        var retryHeight = ScaleF(RetryHeightDip);
        var retryWidth = Math.Max(1f, TextRenderer.MeasureText(ElWinLocale.Current.Get("el.ai.plan.retry"), smallFont).Width) + retryPadX * 2f;

        foreach (var step in _items)
        {
            var (statusLabel, _, _) = GetStatusVisual(theme, step.Status);
            var dotRect = new RectangleF(left, y + dotTop, dotSize, dotSize);
            var contentLeft = dotRect.Right + dotGap;
            var retryRect = new RectangleF(right - retryWidth, y, retryWidth, retryHeight);
            var contentRight = Math.Max(contentLeft + 1f, retryRect.Left - retryGap);
            var columnWidth = Math.Max(1f, contentRight - contentLeft);

            var statusWidth = Math.Max(1f, TextRenderer.MeasureText(statusLabel, smallFont).Width);
            var durationWidth = string.IsNullOrEmpty(step.DurationText)
                ? 0f
                : Math.Max(1f, TextRenderer.MeasureText(step.DurationText, smallFont).Width) + durationGap;
            var metaWidth = statusWidth + durationWidth;
            var statusLeft = Math.Max(contentLeft, contentRight - metaWidth);
            var statusRect = new RectangleF(statusLeft, y, Math.Max(0f, contentRight - statusLeft), stepTitleFont.Height);
            var durationRect = durationWidth > 0f
                ? new RectangleF(statusLeft + statusWidth + durationGap, y, durationWidth - durationGap, stepTitleFont.Height)
                : RectangleF.Empty;
            var titleAvail = Math.Max(0f, statusLeft - statusGap - contentLeft);
            var titleRect = new RectangleF(contentLeft, y, titleAvail, stepTitleFont.Height);

            var contentHeight = (float)stepTitleFont.Height;
            var detailY = y + stepTitleFont.Height;
            var detailRect = RectangleF.Empty;
            if (!string.IsNullOrEmpty(step.Detail))
            {
                detailY += detailGap;
                var measured = TextRenderer.MeasureText(
                    step.Detail,
                    smallFont,
                    new Size(Math.Max(1, (int)Math.Ceiling(columnWidth)), int.MaxValue),
                    TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                var detailHeight = Math.Max(smallFont.Height, measured.Height);
                detailRect = new RectangleF(contentLeft, detailY, columnWidth, detailHeight);
                detailY += detailHeight;
                contentHeight = detailY - y;
            }

            var dependsRect = RectangleF.Empty;
            if (!string.IsNullOrEmpty(step.DependsOn))
            {
                detailY += detailGap;
                dependsRect = new RectangleF(contentLeft, detailY, columnWidth, smallFont.Height);
                detailY += smallFont.Height;
                contentHeight = detailY - y;
            }

            var stepHeight = Math.Max(retryHeight, Math.Max(contentHeight, dotTop + dotSize));
            steps.Add(new StepLayout(
                step,
                dotRect,
                titleRect,
                statusRect,
                durationRect,
                detailRect,
                dependsRect,
                new RectangleF(retryRect.X, retryRect.Y, retryRect.Width, retryHeight),
                stepHeight));
            y += stepHeight + ScaleF(StepGapDip);
        }

        var totalHeight = Math.Max(ScaleF(60f), y - ScaleF(StepGapDip) + padY);
        return new PlanLayout(headerTitleRect, summaryRect, RectangleF.Empty, steps, totalHeight);
    }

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

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        foreach (var removed in _subscribed.Where(item => !_items.Contains(item)).ToList())
        {
            removed.PropertyChanged -= OnStepPropertyChanged;
            _subscribed.Remove(removed);
        }

        foreach (var item in _items)
        {
            if (_subscribed.Add(item))
            {
                item.PropertyChanged += OnStepPropertyChanged;
            }
        }

        if (_hoverRetryStep is not null && !_items.Contains(_hoverRetryStep))
        {
            _hoverRetryStep = null;
        }

        if (_pressedRetryStep is not null && !_items.Contains(_pressedRetryStep))
        {
            _pressedRetryStep = null;
        }

        UpdatePreferredHeight();
        Invalidate();
    }

    private void OnStepPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        UpdatePreferredHeight();
        Invalidate();
    }

    private sealed class StepLayout
    {
        public StepLayout(
            ElAgentStep step,
            RectangleF dotRect,
            RectangleF titleRect,
            RectangleF statusRect,
            RectangleF durationRect,
            RectangleF detailRect,
            RectangleF dependsRect,
            RectangleF retryRect,
            float rowHeight)
        {
            Step = step;
            DotRect = dotRect;
            TitleRect = titleRect;
            StatusRect = statusRect;
            DurationRect = durationRect;
            DetailRect = detailRect;
            DependsRect = dependsRect;
            RetryRect = retryRect;
            RowHeight = rowHeight;
        }

        public ElAgentStep Step { get; }

        public RectangleF DotRect { get; }

        public RectangleF TitleRect { get; }

        public RectangleF StatusRect { get; }

        public RectangleF DurationRect { get; }

        public RectangleF DetailRect { get; }

        public RectangleF DependsRect { get; }

        public RectangleF RetryRect { get; }

        public float RowHeight { get; }
    }

    private sealed class PlanLayout
    {
        public PlanLayout(
            RectangleF titleRect,
            RectangleF summaryRect,
            RectangleF emptyRect,
            List<StepLayout> steps,
            float totalHeight)
        {
            TitleRect = titleRect;
            SummaryRect = summaryRect;
            EmptyRect = emptyRect;
            Steps = steps;
            TotalHeight = totalHeight;
        }

        public RectangleF TitleRect { get; }

        public RectangleF SummaryRect { get; }

        public RectangleF EmptyRect { get; }

        public List<StepLayout> Steps { get; }

        public float TotalHeight { get; }
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _items.CollectionChanged -= OnItemsChanged;
            foreach (var item in _subscribed)
            {
                item.PropertyChanged -= OnStepPropertyChanged;
            }

            _subscribed.Clear();
        }

        base.Dispose(disposing);
    }

}
