using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 版 AI 代码 / 文本变更审核视图：自绘差异块（新增 / 删除行高亮）与逐块接受 / 拒绝按钮。
/// <para>
/// 每个块由 <see cref="ElDiffBlock"/> 描述；点击模板自绘按钮或调用 <see cref="Accept"/> / <see cref="Reject"/> 改变决定并触发
/// <see cref="DecisionChanged"/>；差异块与行集合变化通过 <see cref="INotifyPropertyChanged"/> 实时重算高度与重绘。
/// </para>
/// </summary>
public class ElDiffView : ElControlBase
{
    private const float OuterPaddingDip = 4f;
    private const float BlockGapDip = 8f;
    private const float HeaderPaddingXDip = 10f;
    private const float HeaderPaddingYDip = 8f;
    private const float TitleGapDip = 8f;
    private const float LinePaddingXDip = 10f;
    private const float LinePaddingYDip = 4f;
    private const float PrefixWidthDip = 16f;
    private const float PrefixGapDip = 6f;
    private const float FooterPaddingXDip = 10f;
    private const float FooterPaddingYDip = 8f;
    private const float ActionHeightDip = 26f;
    private const float ActionPaddingXDip = 12f;
    private const float ActionMinWidthDip = 56f;
    private const float ActionGapDip = 8f;

    private readonly ObservableCollection<ElDiffBlock> _blocks = new();
    private readonly HashSet<ElDiffBlock> _subscribed = new();
    private ElDiffBlock? _hoverBlock;
    private bool _hoverAccept;
    private ElDiffBlock? _pressedBlock;
    private bool _pressedAccept;
    private bool _updatingHeight;

    /// <summary>初始化代码 / 文本变更审核视图。</summary>
    public ElDiffView()
    {
        AccessibleRole = AccessibleRole.Grouping;
        TabStop = false;
        Size = new Size(460, 44);
        _blocks.CollectionChanged += OnBlocksChanged;
        UpdatePreferredHeight();
    }

    /// <summary>差异块集合（按顺序展示）。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ObservableCollection<ElDiffBlock> Blocks => _blocks;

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

    /// <summary>取指定差异块“接受”按钮命中区域（控件坐标）；块不在集合中时返回空矩形（供测试与诊断使用）。</summary>
    internal RectangleF GetAcceptBounds(ElDiffBlock block)
    {
        var layout = BuildLayouts(Theme).FirstOrDefault(item => ReferenceEquals(item.Block, block));
        return layout?.AcceptRect ?? RectangleF.Empty;
    }

    /// <summary>取指定差异块“拒绝”按钮命中区域（控件坐标）；块不在集合中时返回空矩形（供测试与诊断使用）。</summary>
    internal RectangleF GetRejectBounds(ElDiffBlock block)
    {
        var layout = BuildLayouts(Theme).FirstOrDefault(item => ReferenceEquals(item.Block, block));
        return layout?.RejectRect ?? RectangleF.Empty;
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
    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        _hoverBlock = null;
        _pressedBlock = null;
        Cursor = Cursors.Default;
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var hit = Enabled ? HitButton(e.Location) : null;
        if (hit is null)
        {
            if (_hoverBlock is not null)
            {
                _hoverBlock = null;
                Cursor = Cursors.Default;
                Invalidate();
            }

            return;
        }

        var (block, accept) = hit.Value;
        if (!ReferenceEquals(block, _hoverBlock) || accept != _hoverAccept)
        {
            _hoverBlock = block;
            _hoverAccept = accept;
            Cursor = Cursors.Hand;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverBlock is not null || _pressedBlock is not null)
        {
            _hoverBlock = null;
            _pressedBlock = null;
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

        var hit = HitButton(e.Location);
        if (hit is not null)
        {
            _pressedBlock = hit.Value.Block;
            _pressedAccept = hit.Value.Accept;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        var pressedBlock = _pressedBlock;
        var pressedAccept = _pressedAccept;
        _pressedBlock = null;
        base.OnMouseUp(e);
        if (pressedBlock is null || !Enabled || e.Button != MouseButtons.Left)
        {
            Invalidate();
            return;
        }

        var hit = HitButton(e.Location);
        if (hit is not null && ReferenceEquals(hit.Value.Block, pressedBlock) && hit.Value.Accept == pressedAccept)
        {
            if (pressedAccept)
            {
                Accept(pressedBlock);
            }
            else
            {
                Reject(pressedBlock);
            }
        }

        Invalidate();
    }

/// <summary>已订阅属性变更的差异块数量（用于测试与诊断）。</summary>
    internal int SubscribedModelCount => _subscribed.Count;

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (_blocks.Count == 0)
        {
            var emptyFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
            ElPainter.DrawText(
                g,
                ElWinLocale.Current.Get("el.ai.diff.empty"),
                Rectangle.Round(bounds),
                emptyFont,
                theme.Color("TextPlaceholder"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            return;
        }

        var layouts = BuildLayouts(theme);
        var titleFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Bold, DpiScale);
        var smallFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        var monoFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale, mono: true);
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
        var prefixWidth = ScaleF(PrefixWidthDip);
        var prefixGap = ScaleF(PrefixGapDip);
        var linePadX = ScaleF(LinePaddingXDip);

        foreach (var layout in layouts)
        {
            var block = layout.Block;
            var cardFill = Enabled ? theme.Color("BgBase") : theme.Color("DisabledBg");
            var cardBorder = !Enabled
                ? theme.Color("DisabledBorder")
                : block.Decision == ElDiffDecision.Accepted
                    ? theme.Color("Success")
                    : block.Decision == ElDiffDecision.Rejected
                        ? theme.Color("Danger")
                        : theme.Color("BorderLight");
            ElPainter.FillRounded(g, layout.CardRect, radius, cardFill);
            ElPainter.DrawRounded(g, layout.CardRect, radius, cardBorder, ScaleF(1f));
            ElPainter.FillRounded(g, layout.HeaderRect, radius, theme.Color("FillLight"));

            ElPainter.DrawText(
                g,
                layout.TitleText,
                Rectangle.Round(layout.TitleRect),
                titleFont,
                Enabled ? theme.Color("TextPrimary") : theme.Color("DisabledText"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            ElPainter.DrawText(
                g,
                layout.SummaryText,
                Rectangle.Round(layout.SummaryRect),
                monoFont,
                theme.Color("TextSecondary"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            ElPainter.DrawText(
                g,
                layout.DecisionText,
                Rectangle.Round(layout.DecisionRect),
                smallFont,
                layout.DecisionColor,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            foreach (var line in layout.Lines)
            {
                if (line.Kind == ElDiffLineKind.Added)
                {
                    using var brush = new SolidBrush(theme.Color("SuccessLight9"));
                    g.FillRectangle(brush, line.Rect);
                }
                else if (line.Kind == ElDiffLineKind.Removed)
                {
                    using var brush = new SolidBrush(theme.Color("DangerLight9"));
                    g.FillRectangle(brush, line.Rect);
                }

                var prefix = line.Kind == ElDiffLineKind.Added ? "+" : line.Kind == ElDiffLineKind.Removed ? "-" : " ";
                var prefixColor = line.Kind == ElDiffLineKind.Added
                    ? theme.Color("Success")
                    : line.Kind == ElDiffLineKind.Removed ? theme.Color("Danger") : theme.Color("TextSecondary");
                ElPainter.DrawText(
                    g,
                    prefix,
                    Rectangle.Round(new RectangleF(line.Rect.X + linePadX, line.Rect.Y, prefixWidth, line.Rect.Height)),
                    monoFont,
                    prefixColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
                ElPainter.DrawText(
                    g,
                    line.Text,
                    Rectangle.Round(new RectangleF(
                        line.Rect.X + linePadX + prefixWidth + prefixGap,
                        line.Rect.Y,
                        Math.Max(0f, line.Rect.Width - linePadX * 2f - prefixWidth - prefixGap),
                        line.Rect.Height)),
                    monoFont,
                    Enabled ? theme.Color("TextRegular") : theme.Color("DisabledText"),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }

            DrawActionButton(g, theme, layout.AcceptRect, ElWinLocale.Current.Get("el.ai.diff.accept"), true, block, radius, smallFont);
            DrawActionButton(g, theme, layout.RejectRect, ElWinLocale.Current.Get("el.ai.diff.reject"), false, block, radius, smallFont);
        }
    }

    private void DrawActionButton(
        Graphics g,
        ElWinTheme theme,
        RectangleF rect,
        string text,
        bool accept,
        ElDiffBlock block,
        float radius,
        Font font)
    {
        var disabled = !Enabled
            || (accept && block.Decision == ElDiffDecision.Accepted)
            || (!accept && block.Decision == ElDiffDecision.Rejected);
        var hovered = !disabled && ReferenceEquals(block, _hoverBlock) && _hoverAccept == accept;
        var pressed = !disabled && ReferenceEquals(block, _pressedBlock) && _pressedAccept == accept;
        Color fill;
        Color border;
        Color foreground;
        if (disabled)
        {
            fill = theme.Color("DisabledBg");
            border = theme.Color("DisabledBorder");
            foreground = theme.Color("DisabledText");
        }
        else if (accept)
        {
            fill = pressed ? theme.Color("PrimaryDark2") : hovered ? theme.Color("PrimaryLight3") : theme.Color("Primary");
            border = fill;
            foreground = theme.Color("White");
        }
        else
        {
            fill = pressed ? theme.Color("DangerLight7") : hovered ? theme.Color("DangerLight9") : theme.Color("BgBase");
            border = theme.Color("Danger");
            foreground = theme.Color("Danger");
        }

        ElPainter.FillRounded(g, rect, radius, fill);
        ElPainter.DrawRounded(g, rect, radius, border, ScaleF(1f));
        ElPainter.DrawText(
            g,
            text,
            Rectangle.Round(rect),
            font,
            foreground,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
    }

    private bool SetDecision(ElDiffBlock? block, ElDiffDecision decision)
    {
        if (block is null)
        {
            throw new ArgumentNullException(nameof(block));
        }

        if (!_blocks.Contains(block) || block.Decision == decision)
        {
            return false;
        }

        block.Decision = decision;
        DecisionChanged?.Invoke(this, new ElDiffDecisionEventArgs(block, decision));
        return true;
    }

    private (ElDiffBlock Block, bool Accept)? HitButton(Point location)
    {
        var layouts = BuildLayouts(Theme);
        for (var i = layouts.Count - 1; i >= 0; i--)
        {
            var layout = layouts[i];
            var acceptDisabled = layout.Block.Decision == ElDiffDecision.Accepted;
            var rejectDisabled = layout.Block.Decision == ElDiffDecision.Rejected;
            if (!acceptDisabled && layout.AcceptRect.Contains(location))
            {
                return (layout.Block, true);
            }

            if (!rejectDisabled && layout.RejectRect.Contains(location))
            {
                return (layout.Block, false);
            }
        }

        return null;
    }

    private List<BlockLayout> BuildLayouts(ElWinTheme theme)
    {
        var layouts = new List<BlockLayout>();
        var outerPad = ScaleF(OuterPaddingDip);
        var width = Math.Max(1, Width);
        var cardWidth = Math.Max(1f, width - outerPad * 2f);
        var titleFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Bold, DpiScale);
        var smallFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        var monoFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale, mono: true);
        var headerPadX = ScaleF(HeaderPaddingXDip);
        var headerPadY = ScaleF(HeaderPaddingYDip);
        var lineHeight = monoFont.Height + ScaleF(LinePaddingYDip * 2f);
        var buttonHeight = ScaleF(ActionHeightDip);
        var actionFont = smallFont;
        var acceptTextWidth = TextRenderer.MeasureText(ElWinLocale.Current.Get("el.ai.diff.accept"), actionFont).Width;
        var rejectTextWidth = TextRenderer.MeasureText(ElWinLocale.Current.Get("el.ai.diff.reject"), actionFont).Width;
        var actionPadX = ScaleF(ActionPaddingXDip);
        var acceptWidth = Math.Max(ScaleF(ActionMinWidthDip), acceptTextWidth + actionPadX * 2f);
        var rejectWidth = Math.Max(ScaleF(ActionMinWidthDip), rejectTextWidth + actionPadX * 2f);
        var actionGap = ScaleF(ActionGapDip);
        var footerPadX = ScaleF(FooterPaddingXDip);
        var footerPadY = ScaleF(FooterPaddingYDip);
        var y = outerPad;

        foreach (var block in _blocks)
        {
            var headerHeight = Math.Max(titleFont.Height, smallFont.Height) + headerPadY * 2f;
            var headerRect = new RectangleF(outerPad, y, cardWidth, headerHeight);
            var titleRect = new RectangleF(outerPad + headerPadX, y, 0f, headerHeight);
            var (decisionLabel, decisionColor) = GetDecisionVisual(theme, block.Decision);
            var decisionWidth = Math.Max(1f, TextRenderer.MeasureText(decisionLabel, smallFont).Width);
            var decisionRect = new RectangleF(outerPad + cardWidth - headerPadX - decisionWidth, y, decisionWidth, headerHeight);
            var titleNatural = Math.Max(0f, TextRenderer.MeasureText(block.Title ?? string.Empty, titleFont).Width);
            var titleMax = Math.Max(0f, decisionRect.X - ScaleF(TitleGapDip) - (outerPad + headerPadX));
            var titleWidth = Math.Min(Math.Max(ScaleF(40f), titleNatural + ScaleF(2f)), titleMax);
            titleRect.Width = titleWidth;
            var summaryRect = new RectangleF(
                titleRect.Right + ScaleF(TitleGapDip),
                y,
                Math.Max(0f, decisionRect.X - ScaleF(TitleGapDip) - (titleRect.Right + ScaleF(TitleGapDip))),
                headerHeight);

            var lineY = y + headerHeight;
            var lines = new List<LineLayout>();
            foreach (var line in block.Lines)
            {
                var rect = new RectangleF(outerPad, lineY, cardWidth, lineHeight);
                lines.Add(new LineLayout(line.Kind, line.Text, rect));
                lineY += lineHeight;
            }

            var footerY = lineY;
            var footerHeight = buttonHeight + footerPadY * 2f;
            var buttonY = footerY + footerPadY;
            var rejectRect = new RectangleF(outerPad + cardWidth - footerPadX - rejectWidth, buttonY, rejectWidth, buttonHeight);
            var acceptRect = new RectangleF(rejectRect.X - actionGap - acceptWidth, buttonY, acceptWidth, buttonHeight);
            var cardHeight = headerHeight + lines.Count * lineHeight + footerHeight;
            layouts.Add(new BlockLayout(
                block,
                new RectangleF(outerPad, y, cardWidth, cardHeight),
                headerRect,
                block.Title ?? string.Empty,
                titleRect,
                block.Summary,
                summaryRect,
                decisionLabel,
                decisionColor,
                decisionRect,
                lines,
                acceptRect,
                rejectRect));
            y += cardHeight + ScaleF(BlockGapDip);
        }

        return layouts;
    }

    internal static (string Label, Color Color) GetDecisionVisual(ElWinTheme theme, ElDiffDecision decision) => decision switch
    {
        ElDiffDecision.Accepted => (ElWinLocale.Current.Get("el.ai.diff.accepted"), theme.Color("Success")),
        ElDiffDecision.Rejected => (ElWinLocale.Current.Get("el.ai.diff.rejected"), theme.Color("Danger")),
        _ => (ElWinLocale.Current.Get("el.ai.diff.pending"), theme.Color("TextSecondary")),
    };

    private void UpdatePreferredHeight()
    {
        if (_updatingHeight || IsDisposed || Width <= 0)
        {
            return;
        }

        var outerPad = ScaleF(OuterPaddingDip);
        var height = ScaleF(44f);
        if (_blocks.Count > 0)
        {
            var layouts = BuildLayouts(Theme);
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

    private void OnBlocksChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        foreach (var removed in _subscribed.Where(item => !_blocks.Contains(item)).ToList())
        {
            removed.PropertyChanged -= OnBlockPropertyChanged;
            _subscribed.Remove(removed);
        }

        foreach (var item in _blocks)
        {
            if (_subscribed.Add(item))
            {
                item.PropertyChanged += OnBlockPropertyChanged;
            }
        }

        UpdatePreferredHeight();
        Invalidate();
    }

    private void OnBlockPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        UpdatePreferredHeight();
        Invalidate();
    }

    private sealed class BlockLayout
    {
        public BlockLayout(
            ElDiffBlock block,
            RectangleF cardRect,
            RectangleF headerRect,
            string titleText,
            RectangleF titleRect,
            string summaryText,
            RectangleF summaryRect,
            string decisionText,
            Color decisionColor,
            RectangleF decisionRect,
            List<LineLayout> lines,
            RectangleF acceptRect,
            RectangleF rejectRect)
        {
            Block = block;
            CardRect = cardRect;
            HeaderRect = headerRect;
            TitleText = titleText;
            TitleRect = titleRect;
            SummaryText = summaryText;
            SummaryRect = summaryRect;
            DecisionText = decisionText;
            DecisionColor = decisionColor;
            DecisionRect = decisionRect;
            Lines = lines;
            AcceptRect = acceptRect;
            RejectRect = rejectRect;
        }

        public ElDiffBlock Block { get; }

        public RectangleF CardRect { get; }

        public RectangleF HeaderRect { get; }

        public string TitleText { get; }

        public RectangleF TitleRect { get; }

        public string SummaryText { get; }

        public RectangleF SummaryRect { get; }

        public string DecisionText { get; }

        public Color DecisionColor { get; }

        public RectangleF DecisionRect { get; }

        public List<LineLayout> Lines { get; }

        public RectangleF AcceptRect { get; }

        public RectangleF RejectRect { get; }
    }

    private sealed class LineLayout
    {
        public LineLayout(ElDiffLineKind kind, string text, RectangleF rect)
        {
            Kind = kind;
            Text = text;
            Rect = rect;
        }

        public ElDiffLineKind Kind { get; }

        public string Text { get; }

        public RectangleF Rect { get; }
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _blocks.CollectionChanged -= OnBlocksChanged;
            foreach (var item in _subscribed)
            {
                item.PropertyChanged -= OnBlockPropertyChanged;
            }

            _subscribed.Clear();
        }

        base.Dispose(disposing);
    }

}
