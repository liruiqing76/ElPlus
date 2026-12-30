using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 版 AI 工具调用卡片列表：每张卡片展示工具名、摘要、运行状态、耗时与可折叠的入参 / 结果。
/// <para>
/// 点击卡片头部切换 <see cref="ElToolCall.IsExpanded"/> 并自动调整控件高度；状态（待调用 / 调用中 / 成功 / 失败）映射到主题语义色；
/// 模型属性变化通过 <see cref="INotifyPropertyChanged"/> 实时重算布局并重绘。
/// </para>
/// </summary>
public class ElToolCallCard : ElControlBase
{
    private const float OuterPaddingDip = 4f;
    private const float CardGapDip = 8f;
    private const float HeaderPaddingXDip = 8f;
    private const float HeaderPaddingYDip = 6f;
    private const float MinHeaderHeightDip = 32f;
    private const float ArrowSizeDip = 10f;
    private const float ArrowGapDip = 6f;
    private const float SummaryGapDip = 8f;
    private const float MetaGapDip = 8f;
    private const float BodyPaddingXDip = 10f;
    private const float BodyBottomDip = 10f;
    private const float SectionGapDip = 8f;
    private const float LabelGapDip = 4f;
    private const float CodePaddingXDip = 8f;
    private const float CodePaddingYDip = 6f;

    private readonly ObservableCollection<ElToolCall> _items = new();
    private readonly HashSet<ElToolCall> _subscribed = new();
    private ElToolCall? _hoverCall;
    private bool _updatingHeight;

    /// <summary>初始化工具调用卡片控件。</summary>
    public ElToolCallCard()
    {
        AccessibleRole = AccessibleRole.Grouping;
        TabStop = false;
        Size = new Size(460, 44);
        _items.CollectionChanged += OnItemsChanged;
        UpdatePreferredHeight();
    }

    /// <summary>工具调用卡片集合（按顺序展示）。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ObservableCollection<ElToolCall> Items => _items;

    /// <summary>取指定索引卡片头部的点击区域（控件坐标），用于测试与诊断；索引越界时返回空矩形。</summary>
    internal RectangleF GetHeaderBounds(int index)
    {
        if (index < 0 || index >= _items.Count)
        {
            return RectangleF.Empty;
        }

        var layouts = BuildLayouts(Theme);
        return index < layouts.Count ? layouts[index].HeaderRect : RectangleF.Empty;
    }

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
        var call = Enabled ? HitHeader(e.Location) : null;
        if (!ReferenceEquals(call, _hoverCall))
        {
            _hoverCall = call;
            Cursor = call is not null ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverCall is not null)
        {
            _hoverCall = null;
            Cursor = Cursors.Default;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!Enabled || e.Button != MouseButtons.Left)
        {
            return;
        }

        var call = HitHeader(e.Location);
        if (call is not null)
        {
            call.IsExpanded = !call.IsExpanded;
        }
    }

    /// <inheritdoc />
    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        if (!Enabled)
        {
            _hoverCall = null;
            Cursor = Cursors.Default;
        }

        Invalidate();
    }

/// <summary>已订阅属性变更的工具调用数量（用于测试与诊断）。</summary>
    internal int SubscribedModelCount => _subscribed.Count;

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (_items.Count == 0)
        {
            var emptyFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
            ElPainter.DrawText(
                g,
                ElWinLocale.Current.Get("el.ai.tool.empty"),
                Rectangle.Round(bounds),
                emptyFont,
                theme.Color("TextPlaceholder"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            return;
        }

        var layouts = BuildLayouts(theme);
        var nameFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Bold, DpiScale);
        var smallFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        var codeFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale, mono: true);
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));

        foreach (var layout in layouts)
        {
            var cardFill = Enabled ? theme.Color("BgBase") : theme.Color("DisabledBg");
            var cardBorder = Enabled ? theme.Color("BorderLight") : theme.Color("DisabledBorder");
            ElPainter.FillRounded(g, layout.CardRect, radius, cardFill);
            ElPainter.DrawRounded(g, layout.CardRect, radius, cardBorder, ScaleF(1f));

            if (Enabled && ReferenceEquals(layout.Call, _hoverCall))
            {
                ElPainter.FillRounded(g, layout.HeaderRect, radius, theme.Color("FillLight"));
            }

            using (var arrowBrush = new SolidBrush(theme.Color("TextSecondary")))
            {
                var half = layout.ArrowSize / 2f;
                var cx = layout.ArrowCenter.X;
                var cy = layout.ArrowCenter.Y;
                var points = layout.Call.IsExpanded
                    ? new[]
                    {
                        new PointF(cx - half, cy - half / 2f),
                        new PointF(cx + half, cy - half / 2f),
                        new PointF(cx, cy + half / 2f),
                    }
                    : new[]
                    {
                        new PointF(cx - half / 2f, cy - half),
                        new PointF(cx - half / 2f, cy + half),
                        new PointF(cx + half / 2f, cy),
                    };
                g.FillPolygon(arrowBrush, points);
            }

            ElPainter.DrawText(
                g,
                layout.NameText,
                Rectangle.Round(layout.NameRect),
                nameFont,
                Enabled ? theme.Color("TextPrimary") : theme.Color("DisabledText"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            if (!string.IsNullOrEmpty(layout.SummaryText))
            {
                ElPainter.DrawText(
                    g,
                    layout.SummaryText,
                    Rectangle.Round(layout.SummaryRect),
                    smallFont,
                    theme.Color("TextSecondary"),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }

            ElPainter.DrawText(
                g,
                layout.MetaText,
                Rectangle.Round(layout.MetaRect),
                smallFont,
                layout.MetaColor,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            if (!layout.Call.IsExpanded)
            {
                continue;
            }

            foreach (var section in layout.Sections)
            {
                ElPainter.DrawText(
                    g,
                    section.Label,
                    Rectangle.Round(section.LabelRect),
                    smallFont,
                    theme.Color("TextSecondary"),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                ElPainter.FillRounded(g, section.CodeRect, radius, theme.Color("FillLight"));
                ElPainter.DrawText(
                    g,
                    section.Text,
                    Rectangle.Round(section.TextRect),
                    codeFont,
                    theme.Color("TextRegular"),
                    TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            }
        }
    }

    internal static (string Label, Color Color) GetStatusVisual(ElWinTheme theme, ElToolCallStatus status) => status switch
    {
        ElToolCallStatus.Running => (ElWinLocale.Current.Get("el.ai.tool.running"), theme.Color("Primary")),
        ElToolCallStatus.Success => (ElWinLocale.Current.Get("el.ai.tool.success"), theme.Color("Success")),
        ElToolCallStatus.Error => (ElWinLocale.Current.Get("el.ai.step.error"), theme.Color("Danger")),
        _ => (ElWinLocale.Current.Get("el.ai.tool.pending"), theme.Color("TextPlaceholder")),
    };

    private List<ToolCallLayout> BuildLayouts(ElWinTheme theme)
    {
        var layouts = new List<ToolCallLayout>();
        var outerPad = ScaleF(OuterPaddingDip);
        var width = Math.Max(1, Width);
        var cardWidth = Math.Max(1f, width - outerPad * 2f);
        var nameFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Bold, DpiScale);
        var smallFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        var codeFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale, mono: true);
        var headerPadX = ScaleF(HeaderPaddingXDip);
        var arrowSize = ScaleF(ArrowSizeDip);
        var arrowGap = ScaleF(ArrowGapDip);
        var y = outerPad;

        foreach (var call in _items)
        {
            var (label, statusColor) = GetStatusVisual(theme, call.Status);
            var meta = string.IsNullOrEmpty(call.DurationText) ? label : $"{label} · {call.DurationText}";
            var metaWidth = Math.Max(1f, TextRenderer.MeasureText(meta, smallFont).Width);
            var headerHeight = Math.Max(ScaleF(MinHeaderHeightDip), Math.Max(nameFont.Height, smallFont.Height) + ScaleF(HeaderPaddingYDip * 2f));
            var headerRect = new RectangleF(outerPad, y, cardWidth, headerHeight);
            var arrowCenter = new PointF(outerPad + headerPadX + arrowSize / 2f, y + headerHeight / 2f);
            var contentLeft = outerPad + headerPadX + arrowSize + arrowGap;
            var metaLeft = outerPad + cardWidth - headerPadX - metaWidth;
            var metaRect = new RectangleF(metaLeft, y, metaWidth, headerHeight);
            var nameAvail = Math.Max(0f, metaLeft - ScaleF(MetaGapDip) - contentLeft);
            var nameNatural = Math.Max(0f, TextRenderer.MeasureText(call.Name ?? string.Empty, nameFont).Width);
            var nameWidth = Math.Min(Math.Max(ScaleF(40f), nameNatural + ScaleF(2f)), nameAvail);
            var nameRect = new RectangleF(contentLeft, y, nameWidth, headerHeight);
            var summaryLeft = contentLeft + nameWidth + ScaleF(SummaryGapDip);
            var summaryRect = new RectangleF(summaryLeft, y, Math.Max(0f, metaLeft - ScaleF(MetaGapDip) - summaryLeft), headerHeight);

            var height = headerHeight;
            var sections = new List<SectionLayout>();
            if (call.IsExpanded)
            {
                var bodyLeft = outerPad + ScaleF(BodyPaddingXDip);
                var bodyRight = outerPad + cardWidth - ScaleF(BodyPaddingXDip);
                var bodyWidth = Math.Max(1f, bodyRight - bodyLeft);
                var bodyY = y + headerHeight;
                AddSection(sections, ElWinLocale.Current.Get("el.common.arguments"), call.Arguments, bodyLeft, bodyWidth, ref bodyY, smallFont, codeFont, theme);
                AddSection(sections, ElWinLocale.Current.Get("el.common.result"), call.Result, bodyLeft, bodyWidth, ref bodyY, smallFont, codeFont, theme);
                height = bodyY + ScaleF(BodyBottomDip) - y;
            }

            layouts.Add(new ToolCallLayout(
                call,
                new RectangleF(outerPad, y, cardWidth, height),
                headerRect,
                nameRect,
                summaryRect,
                metaRect,
                meta,
                statusColor,
                arrowCenter,
                arrowSize,
                sections));
            y += height + ScaleF(CardGapDip);
        }

        return layouts;
    }

    private void AddSection(
        List<SectionLayout> sections,
        string label,
        string? text,
        float left,
        float width,
        ref float y,
        Font smallFont,
        Font codeFont,
        ElWinTheme theme)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        if (sections.Count > 0)
        {
            y += ScaleF(SectionGapDip);
        }

        var labelHeight = smallFont.Height;
        var labelRect = new RectangleF(left, y, width, labelHeight);
        y += labelHeight + ScaleF(LabelGapDip);
        var codePadX = ScaleF(CodePaddingXDip);
        var codePadY = ScaleF(CodePaddingYDip);
        var innerWidth = Math.Max(1f, width - codePadX * 2f);
        var measure = TextRenderer.MeasureText(
            text!,
            codeFont,
            new Size((int)Math.Ceiling(innerWidth), int.MaxValue),
            TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        var textHeight = Math.Max(codeFont.Height, measure.Height);
        var codeRect = new RectangleF(left, y, width, textHeight + codePadY * 2f);
        var textRect = new RectangleF(left + codePadX, y + codePadY, innerWidth, textHeight);
        sections.Add(new SectionLayout(label, text!, labelRect, codeRect, textRect));
        y += codeRect.Height;
        _ = theme;
    }

    private ElToolCall? HitHeader(Point location)
    {
        var layouts = BuildLayouts(Theme);
        for (var i = layouts.Count - 1; i >= 0; i--)
        {
            if (layouts[i].HeaderRect.Contains(location))
            {
                return layouts[i].Call;
            }
        }

        return null;
    }

    private void UpdatePreferredHeight()
    {
        if (_updatingHeight || IsDisposed || Width <= 0)
        {
            return;
        }

        var theme = Theme;
        var outerPad = ScaleF(OuterPaddingDip);
        var height = ScaleF(44f);
        if (_items.Count > 0)
        {
            var layouts = BuildLayouts(theme);
            height = layouts.Count == 0 ? ScaleF(44f) : layouts[layouts.Count - 1].CardRect.Bottom + outerPad;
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
        foreach (var removed in _subscribed.Where(item => !_items.Contains(item)).ToList())
        {
            removed.PropertyChanged -= OnItemPropertyChanged;
            _subscribed.Remove(removed);
        }

        foreach (var item in _items)
        {
            if (_subscribed.Add(item))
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

    private sealed class ToolCallLayout
    {
        public ToolCallLayout(
            ElToolCall call,
            RectangleF cardRect,
            RectangleF headerRect,
            RectangleF nameRect,
            RectangleF summaryRect,
            RectangleF metaRect,
            string metaText,
            Color metaColor,
            PointF arrowCenter,
            float arrowSize,
            List<SectionLayout> sections)
        {
            Call = call;
            CardRect = cardRect;
            HeaderRect = headerRect;
            NameRect = nameRect;
            SummaryRect = summaryRect;
            MetaRect = metaRect;
            MetaText = metaText;
            MetaColor = metaColor;
            ArrowCenter = arrowCenter;
            ArrowSize = arrowSize;
            Sections = sections;
        }

        public ElToolCall Call { get; }

        public RectangleF CardRect { get; }

        public RectangleF HeaderRect { get; }

        public RectangleF NameRect { get; }

        public RectangleF SummaryRect { get; }

        public RectangleF MetaRect { get; }

        public string MetaText { get; }

        public Color MetaColor { get; }

        public PointF ArrowCenter { get; }

        public float ArrowSize { get; }

        public List<SectionLayout> Sections { get; }

        public string NameText => Call.Name;

        public string SummaryText => Call.Summary;
    }

    private sealed class SectionLayout
    {
        public SectionLayout(string label, string text, RectangleF labelRect, RectangleF codeRect, RectangleF textRect)
        {
            Label = label;
            Text = text;
            LabelRect = labelRect;
            CodeRect = codeRect;
            TextRect = textRect;
        }

        public string Label { get; }

        public string Text { get; }

        public RectangleF LabelRect { get; }

        public RectangleF CodeRect { get; }

        public RectangleF TextRect { get; }
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _items.CollectionChanged -= OnItemsChanged;
            foreach (var item in _subscribed)
            {
                item.PropertyChanged -= OnItemPropertyChanged;
            }

            _subscribed.Clear();
        }

        base.Dispose(disposing);
    }

}
