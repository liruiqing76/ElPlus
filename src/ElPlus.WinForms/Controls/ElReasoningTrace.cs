using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 版 AI 推理 / 执行轨迹：自绘可折叠头部与步骤列表。
/// <para>
/// 点击头部或按 Space / Enter 切换 <see cref="IsExpanded"/>；步骤状态映射到主题语义色；
/// 控件随展开状态与步骤内容自动调整高度，步骤属性变化通过 <see cref="INotifyPropertyChanged"/> 实时刷新。
/// </para>
/// </summary>
public class ElReasoningTrace : ElControlBase
{
    private const float OuterPaddingDip = 4f;
    private const float HeaderHeightDip = 32f;
    private const float BodyIndentDip = 18f;
    private const float BodyRightDip = 8f;
    private const float BodyBottomDip = 8f;
    private const float StepBottomGapDip = 10f;
    private const float StepDotDip = 8f;
    private const float StepDotGapDip = 8f;
    private const float StepDotTopDip = 5f;
    private const float DetailGapDip = 3f;
    private const float MetaGapDip = 8f;
    private const float RunningDotDip = 7f;
    private const float RunningDotMarginDip = 8f;

    private readonly ObservableCollection<ElReasoningStep> _items = new();
    private readonly HashSet<ElReasoningStep> _subscribedSteps = new();
    private string _title = string.Empty;
    private string _summary = string.Empty;
    private bool _isExpanded;
    private bool _isRunning;
    private bool _hoverHeader;
    private bool _updatingHeight;

    /// <summary>初始化推理轨迹控件。</summary>
    public ElReasoningTrace()
    {
        AccessibleRole = AccessibleRole.Grouping;
        TabStop = true;
        Size = new Size(460, 40);
        _items.CollectionChanged += OnItemsChanged;
        UpdatePreferredHeight();
    }

    /// <summary>推理 / 执行步骤集合（按顺序展示）。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ObservableCollection<ElReasoningStep> Items => _items;

    /// <summary>头部标题，默认取 <see cref="ElWinLocale"/> 文案（中文为“思考过程”）。</summary>
    [DefaultValue("")]
    public string Title
    {
        get => _title.Length > 0 ? _title : ElWinLocale.Current.Get("el.ai.trace.title");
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

    /// <summary>头部摘要（如“共 3 步 · 1.8 秒”），默认空字符串（不显示）。</summary>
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
            Invalidate();
        }
    }

    /// <summary>是否展开步骤列表，默认 false。</summary>
    [DefaultValue(false)]
    public bool IsExpanded
    {
        get => _isExpanded;
        set
        {
            if (_isExpanded == value)
            {
                return;
            }

            _isExpanded = value;
            UpdatePreferredHeight();
            Invalidate();
            ExpandedChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>是否正在执行，默认 false；为 true 时头部显示主色运行指示点。</summary>
    [DefaultValue(false)]
    public bool IsRunning
    {
        get => _isRunning;
        set
        {
            if (_isRunning == value)
            {
                return;
            }

            _isRunning = value;
            Invalidate();
        }
    }

    /// <summary>展开状态变化时触发。</summary>
    public event EventHandler? ExpandedChanged;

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
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var overHeader = Enabled && GetHeaderRect(Theme).Contains(e.Location);
        if (overHeader != _hoverHeader)
        {
            _hoverHeader = overHeader;
            Cursor = overHeader ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverHeader)
        {
            _hoverHeader = false;
            Cursor = Cursors.Default;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (Enabled && e.Button == MouseButtons.Left && GetHeaderRect(Theme).Contains(e.Location))
        {
            IsExpanded = !IsExpanded;
        }
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (Enabled && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter))
        {
            IsExpanded = !IsExpanded;
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
    }

    /// <inheritdoc />
    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        if (!Enabled)
        {
            _hoverHeader = false;
            Cursor = Cursors.Default;
        }

        Invalidate();
    }

/// <summary>已订阅属性变更的步骤数量（用于测试与诊断）。</summary>
    internal int SubscribedModelCount => _subscribedSteps.Count;

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
        var background = Enabled ? theme.Color("BgBase") : theme.Color("DisabledBg");
        var borderColor = !Enabled
            ? theme.Color("DisabledBorder")
            : Focused ? theme.Color("Primary") : theme.Color("BorderLighter");
        ElPainter.FillRounded(g, bounds, radius, background);
        ElPainter.DrawRounded(g, bounds, radius, borderColor, Focused ? ScaleF(1.5f) : ScaleF(1f));

        var outerPad = ScaleF(OuterPaddingDip);
        var headerRect = GetHeaderRect(theme);
        if (_hoverHeader && Enabled)
        {
            ElPainter.FillRounded(g, headerRect, radius, theme.Color("FillLight"));
        }

        var headerCenterY = headerRect.Y + headerRect.Height / 2f;
        var arrowSize = ScaleF(10f);
        var arrowCenterX = outerPad + ScaleF(6f) + arrowSize / 2f;
        using (var arrowBrush = new SolidBrush(theme.Color("TextSecondary")))
        {
            var points = _isExpanded
                ? new[]
                {
                    new PointF(arrowCenterX - arrowSize / 2f, headerCenterY - arrowSize / 4f),
                    new PointF(arrowCenterX + arrowSize / 2f, headerCenterY - arrowSize / 4f),
                    new PointF(arrowCenterX, headerCenterY + arrowSize / 2f),
                }
                : new[]
                {
                    new PointF(arrowCenterX - arrowSize / 4f, headerCenterY - arrowSize / 2f),
                    new PointF(arrowCenterX - arrowSize / 4f, headerCenterY + arrowSize / 2f),
                    new PointF(arrowCenterX + arrowSize / 2f, headerCenterY),
                };
            g.FillPolygon(arrowBrush, points);
        }

        var titleFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Bold, DpiScale);
        var summaryFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        var titleX = arrowCenterX + arrowSize / 2f + ScaleF(6f);
        var runningReserve = _isRunning ? ScaleF(RunningDotDip + RunningDotMarginDip * 2f) : 0f;
        var headerTextRight = headerRect.Right - ScaleF(10f) - runningReserve;
        var titleWidth = Math.Max(0, TextRenderer.MeasureText(_title, titleFont).Width);
        var titleRect = new RectangleF(titleX, headerRect.Y, Math.Min(titleWidth + ScaleF(2f), Math.Max(0, headerTextRight - titleX)), headerRect.Height);
        ElPainter.DrawText(
            g,
            _title,
            Rectangle.Round(titleRect),
            titleFont,
            Enabled ? theme.Color("TextPrimary") : theme.Color("DisabledText"),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        if (!string.IsNullOrEmpty(_summary))
        {
            var summaryX = titleX + titleWidth + ScaleF(10f);
            if (summaryX < headerTextRight)
            {
                var summaryRect = new RectangleF(summaryX, headerRect.Y, headerTextRight - summaryX, headerRect.Height);
                ElPainter.DrawText(
                    g,
                    _summary,
                    Rectangle.Round(summaryRect),
                    summaryFont,
                    theme.Color("TextSecondary"),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        if (_isRunning)
        {
            var dot = ScaleF(RunningDotDip);
            var dotRect = new RectangleF(headerRect.Right - ScaleF(8f) - dot, headerCenterY - dot / 2f, dot, dot);
            using var runningBrush = new SolidBrush(theme.Color("Primary"));
            g.FillEllipse(runningBrush, dotRect);
        }

        if (!_isExpanded)
        {
            return;
        }

        var bodyLeft = outerPad + ScaleF(BodyIndentDip);
        var contentLeft = bodyLeft + ScaleF(StepDotDip + StepDotGapDip);
        var contentRight = bounds.Right - outerPad - ScaleF(BodyRightDip);
        var contentWidth = Math.Max(1f, contentRight - contentLeft);
        var y = outerPad + ScaleF(HeaderHeightDip);
        var titleStepFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
        var detailFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        var metaFont = detailFont;

        foreach (var step in _items)
        {
            var layout = BuildStepLayout(theme, step, contentWidth);
            DrawStep(g, theme, step, layout, bodyLeft, contentLeft, y, contentWidth, titleStepFont, detailFont, metaFont);
            y += layout.Height;
        }
    }

    private void DrawStep(
        Graphics g,
        ElWinTheme theme,
        ElReasoningStep step,
        StepLayout layout,
        float bodyLeft,
        float contentLeft,
        float y,
        float contentWidth,
        Font titleFont,
        Font detailFont,
        Font metaFont)
    {
        var dot = ScaleF(StepDotDip);
        var dotRect = new RectangleF(bodyLeft, y + ScaleF(StepDotTopDip), dot, dot);
        if (layout.OutlinedDot)
        {
            using var dotBrush = new SolidBrush(theme.Color("BgBase"));
            g.FillEllipse(dotBrush, dotRect);
            using var dotPen = new Pen(layout.StatusColor, ScaleF(1f));
            g.DrawEllipse(dotPen, dotRect);
        }
        else
        {
            using var dotBrush = new SolidBrush(layout.StatusColor);
            g.FillEllipse(dotBrush, dotRect);
        }

        ElPainter.DrawText(
            g,
            step.Title,
            Rectangle.Round(new RectangleF(contentLeft, y, layout.TitleWidth, layout.RowHeight)),
            titleFont,
            theme.Color("TextPrimary"),
            TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        ElPainter.DrawText(
            g,
            layout.Meta,
            Rectangle.Round(new RectangleF(contentLeft + contentWidth - layout.MetaWidth, y, layout.MetaWidth, layout.RowHeight)),
            metaFont,
            layout.StatusColor,
            TextFormatFlags.Right | TextFormatFlags.Top | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

        if (!string.IsNullOrEmpty(step.Detail))
        {
            ElPainter.DrawText(
                g,
                step.Detail,
                Rectangle.Round(new RectangleF(contentLeft, y + layout.RowHeight + ScaleF(DetailGapDip), contentWidth, layout.DetailHeight)),
                detailFont,
                theme.Color("TextSecondary"),
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        }
    }

    private StepLayout BuildStepLayout(ElWinTheme theme, ElReasoningStep step, float contentWidth)
    {
        var titleFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
        var detailFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        var (label, statusColor, outlined) = GetStatusVisual(theme, step.Status);
        var meta = string.IsNullOrEmpty(step.DurationText) ? label : $"{label} · {step.DurationText}";
        var metaWidth = Math.Max(1f, TextRenderer.MeasureText(meta, detailFont).Width);
        var titleWidth = Math.Max(1f, contentWidth - metaWidth - ScaleF(MetaGapDip));
        var titleText = step.Title ?? string.Empty;
        var titleHeight = string.IsNullOrEmpty(titleText)
            ? 0
            : TextRenderer.MeasureText(titleText, titleFont, new Size((int)Math.Ceiling(titleWidth), int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height;
        var rowHeight = Math.Max(titleHeight, detailFont.Height);
        var detailText = step.Detail ?? string.Empty;
        var detailHeight = string.IsNullOrEmpty(detailText)
            ? 0
            : TextRenderer.MeasureText(detailText, detailFont, new Size((int)Math.Ceiling(contentWidth), int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height;
        var height = rowHeight + (string.IsNullOrEmpty(detailText) ? 0 : ScaleF(DetailGapDip) + detailHeight) + ScaleF(StepBottomGapDip);
        return new StepLayout(titleWidth, metaWidth, rowHeight, detailHeight, height, meta, statusColor, outlined);
    }

    internal static (string Label, Color Color, bool Outlined) GetStatusVisual(ElWinTheme theme, ElReasoningStepStatus status) => status switch
    {
        ElReasoningStepStatus.Running => (ElWinLocale.Current.Get("el.ai.trace.running"), theme.Color("Primary"), false),
        ElReasoningStepStatus.Success => (ElWinLocale.Current.Get("el.ai.step.success"), theme.Color("Success"), false),
        ElReasoningStepStatus.Error => (ElWinLocale.Current.Get("el.ai.step.error"), theme.Color("Danger"), false),
        ElReasoningStepStatus.Skipped => (ElWinLocale.Current.Get("el.ai.step.skipped"), theme.Color("Info"), false),
        _ => (ElWinLocale.Current.Get("el.ai.trace.pending"), theme.Color("TextPlaceholder"), true),
    };

    private RectangleF GetHeaderRect(ElWinTheme theme)
    {
        var outerPad = ScaleF(OuterPaddingDip);
        return new RectangleF(outerPad, outerPad, Math.Max(0, Width - outerPad * 2f), ScaleF(HeaderHeightDip));
    }

    private void UpdatePreferredHeight()
    {
        if (_updatingHeight || IsDisposed || Width <= 0)
        {
            return;
        }

        var theme = Theme;
        var outerPad = ScaleF(OuterPaddingDip);
        var height = outerPad * 2f + ScaleF(HeaderHeightDip);
        if (_isExpanded)
        {
            var bodyLeft = outerPad + ScaleF(BodyIndentDip);
            var contentLeft = bodyLeft + ScaleF(StepDotDip + StepDotGapDip);
            var contentRight = Width - outerPad - ScaleF(BodyRightDip);
            var contentWidth = Math.Max(1f, contentRight - contentLeft);
            var bodyHeight = ScaleF(BodyBottomDip);
            foreach (var step in _items)
            {
                bodyHeight += BuildStepLayout(theme, step, contentWidth).Height;
            }

            height += bodyHeight;
        }

        var target = Math.Max(1, (int)Math.Round(height));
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
        foreach (var removed in _subscribedSteps.Where(item => !_items.Contains(item)).ToList())
        {
            removed.PropertyChanged -= OnItemPropertyChanged;
            _subscribedSteps.Remove(removed);
        }

        foreach (var item in _items)
        {
            if (_subscribedSteps.Add(item))
            {
                item.PropertyChanged += OnItemPropertyChanged;
            }
        }

        UpdatePreferredHeight();
        Invalidate();
    }

    private void OnItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        UpdatePreferredHeight();
        Invalidate();
    }

    private sealed class StepLayout
    {
        public StepLayout(float titleWidth, float metaWidth, float rowHeight, float detailHeight, float height, string meta, Color statusColor, bool outlinedDot)
        {
            TitleWidth = titleWidth;
            MetaWidth = metaWidth;
            RowHeight = rowHeight;
            DetailHeight = detailHeight;
            Height = height;
            Meta = meta;
            StatusColor = statusColor;
            OutlinedDot = outlinedDot;
        }

        public float TitleWidth { get; }

        public float MetaWidth { get; }

        public float RowHeight { get; }

        public float DetailHeight { get; }

        public float Height { get; }

        public string Meta { get; }

        public Color StatusColor { get; }

        public bool OutlinedDot { get; }
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _items.CollectionChanged -= OnItemsChanged;
            foreach (var item in _subscribedSteps)
            {
                item.PropertyChanged -= OnItemPropertyChanged;
            }

            _subscribedSteps.Clear();
        }

        base.Dispose(disposing);
    }

}
