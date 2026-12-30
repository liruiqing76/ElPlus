using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 版 AI 多 Agent / 子任务协作树：按层级缩进展示每个 Agent 节点的状态点、状态标签、标题、耗时与说明。
/// <para>
/// 展开 / 收起由 <see cref="ElAgentNode.IsExpanded"/> 双向驱动：折叠时隐藏子树、展开时恢复；
/// 支持点击行切换展开状态，以及键盘 Up / Down / Left / Right / Space / Enter 操作。
/// </para>
/// </summary>
public class ElAgentTree : ElControlBase
{
    private const float PadXDip = 14f;
    private const float PadYDip = 12f;
    private const float BorderWidthDip = 1f;
    private const float RadiusDip = 4f;
    private const float HeaderMarginDip = 8f;
    private const float SummaryGapDip = 8f;
    private const float IndentDip = 20f;
    private const float RowPadDip = 4f;
    private const float ExpanderSizeDip = 18f;
    private const float ExpanderGapDip = 4f;
    private const float ArrowSizeDip = 10f;
    private const float DotSizeDip = 8f;
    private const float DotBorderWidthDip = 1.5f;
    private const float DotGapDip = 8f;
    private const float StatusGapDip = 8f;
    private const float DurationGapDip = 8f;
    private const float DetailMarginDip = 2f;
    private const float EmptyMarginDip = 8f;
    private const float MinHeightDip = 60f;

    private readonly ObservableCollection<ElAgentNode> _items = new();
    private readonly HashSet<ElAgentNode> _subscribed = new();
    private readonly List<RowEntry> _rows = new();
    private string _title = string.Empty;
    private string? _summary;
    private string _emptyText = string.Empty;
    private int _activeIndex;
    private int _hoverRowIndex = -1;
    private int _pressedRowIndex = -1;
    private bool _updatingHeight;

    /// <summary>初始化协作树控件。</summary>
    public ElAgentTree()
    {
        AccessibleRole = AccessibleRole.Outline;
        TabStop = true;
        Size = new Size(440, 200);
        _items.CollectionChanged += OnItemsChanged;
    }

    /// <summary>协作树标题，默认“Agent 协作树”。</summary>
    [DefaultValue("")]
    public string Title
    {
        get => _title.Length > 0 ? _title : ElWinLocale.Current.Get("el.ai.tree.title");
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

    /// <summary>协作树摘要；null 或空白表示不展示。</summary>
    [DefaultValue(null)]
    public string? Summary
    {
        get => _summary;
        set
        {
            var next = string.IsNullOrWhiteSpace(value) ? null : value;
            if (_summary == next)
            {
                return;
            }

            _summary = next;
            Invalidate();
        }
    }

    /// <summary>无节点时的空态文案，默认“暂无 Agent 节点”。</summary>
    [DefaultValue("")]
    public string EmptyText
    {
        get => _emptyText.Length > 0 ? _emptyText : ElWinLocale.Current.Get("el.ai.tree.empty");
        set
        {
            var next = value ?? string.Empty;
            if (_emptyText == next)
            {
                return;
            }

            _emptyText = next;
            Invalidate();
        }
    }

    /// <summary>顶层 Agent 节点集合（按顺序展示）。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ObservableCollection<ElAgentNode> Items => _items;

    /// <summary>当前键盘活动行索引（供测试与诊断使用）。</summary>
    internal int ActiveRowIndex => _activeIndex;

    /// <summary>当前可见行数量（供测试与诊断使用）。</summary>
    internal int VisibleRowCount => _rows.Count;

    /// <summary>取指定可见行的点击区域（控件坐标）；索引越界时返回空矩形。</summary>
    internal RectangleF GetRowBounds(int index)
    {
        if (index < 0 || index >= _rows.Count)
        {
            return RectangleF.Empty;
        }

        var layout = BuildLayouts(Theme);
        return index < layout.Rows.Count ? layout.Rows[index].Bounds : RectangleF.Empty;
    }

    /// <summary>取指定可见行对应的节点；索引越界时返回 null。</summary>
    internal ElAgentNode? GetVisibleNode(int index) =>
        index >= 0 && index < _rows.Count ? _rows[index].Node : null;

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
        _hoverRowIndex = -1;
        _pressedRowIndex = -1;
        Cursor = Cursors.Default;
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var index = Enabled ? HitTestRow(e.Location) : -1;
        var node = index >= 0 && index < _rows.Count ? _rows[index].Node : null;
        var nextCursor = node is not null && node.HasChildren ? Cursors.Hand : Cursors.Default;
        if (Cursor != nextCursor)
        {
            Cursor = nextCursor;
        }

        if (_hoverRowIndex != index)
        {
            _hoverRowIndex = index;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverRowIndex != -1 || _pressedRowIndex != -1)
        {
            _hoverRowIndex = -1;
            _pressedRowIndex = -1;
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
            _pressedRowIndex = -1;
            return;
        }

        var index = HitTestRow(e.Location);
        _pressedRowIndex = index;
        if (index >= 0)
        {
            _activeIndex = index;
        }

        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        var pressed = _pressedRowIndex;
        _pressedRowIndex = -1;
        base.OnMouseUp(e);
        if (pressed < 0 || !Enabled || e.Button != MouseButtons.Left)
        {
            Invalidate();
            return;
        }

        var hit = HitTestRow(e.Location);
        if (hit == pressed && pressed < _rows.Count)
        {
            var node = _rows[pressed].Node;
            _activeIndex = pressed;
            if (node.HasChildren)
            {
                node.IsExpanded = !node.IsExpanded;
            }
        }

        Invalidate();
    }

    /// <inheritdoc />
    protected override bool IsInputKey(Keys keyData)
    {
        var key = keyData & Keys.KeyCode;
        if (key is Keys.Up or Keys.Down or Keys.Left or Keys.Right or Keys.Space or Keys.Enter)
        {
            return true;
        }

        return base.IsInputKey(keyData);
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (_rows.Count == 0)
        {
            base.OnKeyDown(e);
            return;
        }

        var index = ElMath.Clamp(_activeIndex, 0, _rows.Count - 1);
        var entry = _rows[index];
        var node = entry.Node;
        switch (e.KeyCode)
        {
            case Keys.Up:
                _activeIndex = Math.Max(0, index - 1);
                Invalidate();
                e.Handled = true;
                return;
            case Keys.Down:
                _activeIndex = Math.Min(_rows.Count - 1, index + 1);
                Invalidate();
                e.Handled = true;
                return;
            case Keys.Left:
                if (node.HasChildren && node.IsExpanded)
                {
                    node.IsExpanded = false;
                }
                else
                {
                    var parent = FindParentIndex(index);
                    if (parent >= 0)
                    {
                        _activeIndex = parent;
                    }
                }

                Invalidate();
                e.Handled = true;
                return;
            case Keys.Right:
                if (node.HasChildren && !node.IsExpanded)
                {
                    node.IsExpanded = true;
                }
                else if (node.HasChildren && node.IsExpanded && index + 1 < _rows.Count && _rows[index + 1].Depth > entry.Depth)
                {
                    _activeIndex = index + 1;
                }

                Invalidate();
                e.Handled = true;
                return;
            case Keys.Space:
            case Keys.Enter:
                if (node.HasChildren)
                {
                    node.IsExpanded = !node.IsExpanded;
                }

                Invalidate();
                e.Handled = true;
                return;
        }

        base.OnKeyDown(e);
    }

/// <summary>已订阅属性变更的节点数量（用于测试与诊断）。</summary>
    internal int SubscribedModelCount => _subscribed.Count;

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
            Enabled ? theme.Color("BorderLighter") : theme.Color("DisabledBorder"),
            ScaleF(BorderWidthDip));

        var titleFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Bold, DpiScale);
        var nodeTitleFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Bold, DpiScale);
        var smallFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        var layout = BuildLayouts(theme, titleFont, nodeTitleFont, smallFont);

        ElPainter.DrawText(
            g,
            Title,
            Rectangle.Round(layout.TitleRect),
            titleFont,
            Enabled ? theme.Color("TextPrimary") : theme.Color("DisabledText"),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        if (!string.IsNullOrEmpty(Summary) && layout.SummaryRect.Width > 0f)
        {
            ElPainter.DrawText(
                g,
                Summary,
                Rectangle.Round(layout.SummaryRect),
                smallFont,
                Enabled ? theme.Color("TextSecondary") : theme.Color("DisabledText"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        if (layout.Rows.Count == 0)
        {
            ElPainter.DrawText(
                g,
                EmptyText,
                Rectangle.Round(layout.EmptyRect),
                smallFont,
                theme.Color("TextPlaceholder"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            return;
        }

        var hasFocus = Focused && Enabled;
        for (var i = 0; i < layout.Rows.Count; i++)
        {
            var row = layout.Rows[i];
            var node = row.Entry.Node;
            var highlighted = Enabled && ((hasFocus && i == _activeIndex) || i == _hoverRowIndex);
            if (highlighted)
            {
                var radiusRow = ScaleF(RadiusDip);
                ElPainter.FillRounded(g, row.HighlightRect, radiusRow, theme.Color("FillLight"));
            }

            var expanderColor = Enabled ? theme.Color("TextSecondary") : theme.Color("DisabledText");
            if (node.HasChildren)
            {
                DrawChevron(g, row.ExpanderRect, node.IsExpanded, expanderColor);
            }

            var status = ElAgentPlan.GetStatusVisual(theme, node.Status);
            var statusColor = Enabled ? status.Color : theme.Color("DisabledText");
            if (status.Outlined)
            {
                using var dotPen = new Pen(statusColor, Math.Max(1f, ScaleF(DotBorderWidthDip)));
                g.DrawEllipse(dotPen, row.DotRect);
            }
            else
            {
                using var dotBrush = new SolidBrush(statusColor);
                g.FillEllipse(dotBrush, row.DotRect);
            }

            ElPainter.DrawText(
                g,
                node.Title,
                Rectangle.Round(row.TitleRect),
                nodeTitleFont,
                Enabled ? theme.Color("TextPrimary") : theme.Color("DisabledText"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            ElPainter.DrawText(
                g,
                status.Label,
                Rectangle.Round(row.StatusRect),
                smallFont,
                statusColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            if (row.DurationRect.Width > 0f && !string.IsNullOrEmpty(node.DurationText))
            {
                ElPainter.DrawText(
                    g,
                    node.DurationText,
                    Rectangle.Round(row.DurationRect),
                    smallFont,
                    Enabled ? theme.Color("TextPlaceholder") : theme.Color("DisabledText"),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }

            if (row.DetailRect.Height > 0f && !string.IsNullOrEmpty(node.Detail))
            {
                ElPainter.DrawText(
                    g,
                    node.Detail,
                    Rectangle.Round(row.DetailRect),
                    smallFont,
                    Enabled ? theme.Color("TextSecondary") : theme.Color("DisabledText"),
                    TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            }
        }
    }

    private void DrawChevron(Graphics g, RectangleF expanderRect, bool expanded, Color color)
    {
        var arrowSize = ScaleF(ArrowSizeDip);
        var arrowRect = new RectangleF(
            expanderRect.X + (expanderRect.Width - arrowSize) / 2f,
            expanderRect.Y + (expanderRect.Height - arrowSize) / 2f,
            arrowSize,
            arrowSize);
        var w = arrowRect.Width;
        var h = arrowRect.Height;
        PointF[] points;
        if (expanded)
        {
            points = new[]
            {
                new PointF(arrowRect.X + w * 0.18f, arrowRect.Y + h * 0.34f),
                new PointF(arrowRect.X + w * 0.5f, arrowRect.Y + h * 0.68f),
                new PointF(arrowRect.X + w * 0.82f, arrowRect.Y + h * 0.34f),
            };
        }
        else
        {
            points = new[]
            {
                new PointF(arrowRect.X + w * 0.34f, arrowRect.Y + h * 0.18f),
                new PointF(arrowRect.X + w * 0.68f, arrowRect.Y + h * 0.5f),
                new PointF(arrowRect.X + w * 0.34f, arrowRect.Y + h * 0.82f),
            };
        }

        using var pen = new Pen(color, Math.Max(1f, ScaleF(1.5f)))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round,
        };
        g.DrawLines(pen, points);
    }

    private int HitTestRow(Point location)
    {
        var layout = BuildLayouts(Theme);
        for (var i = layout.Rows.Count - 1; i >= 0; i--)
        {
            if (layout.Rows[i].Bounds.Contains(location))
            {
                return i;
            }
        }

        return -1;
    }

    private int FindParentIndex(int index)
    {
        if (index < 0 || index >= _rows.Count)
        {
            return -1;
        }

        var depth = _rows[index].Depth;
        for (var i = index - 1; i >= 0; i--)
        {
            if (_rows[i].Depth < depth)
            {
                return i;
            }
        }

        return -1;
    }

    private TreeLayout BuildLayouts(ElWinTheme theme)
    {
        var titleFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Bold, DpiScale);
        var nodeTitleFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Bold, DpiScale);
        var smallFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        return BuildLayouts(theme, titleFont, nodeTitleFont, smallFont);
    }

    private TreeLayout BuildLayouts(ElWinTheme theme, Font titleFont, Font nodeTitleFont, Font smallFont)
    {
        var padX = ScaleF(PadXDip);
        var padY = ScaleF(PadYDip);
        var width = Math.Max(1f, Width);
        var left = padX;
        var right = Math.Max(left + 1f, width - padX);
        var contentWidth = Math.Max(1f, right - left);
        var y = padY;

        var headerHeight = Math.Max(titleFont.Height, smallFont.Height);
        var titleWidth = Math.Min(contentWidth, Math.Max(1f, TextRenderer.MeasureText(Title ?? string.Empty, titleFont).Width));
        var titleRect = new RectangleF(left, y, titleWidth, headerHeight);
        var summaryLeft = left + titleWidth + ScaleF(SummaryGapDip);
        var summaryRect = !string.IsNullOrEmpty(Summary) && summaryLeft < right
            ? new RectangleF(summaryLeft, y, Math.Max(0f, right - summaryLeft), headerHeight)
            : RectangleF.Empty;
        y += headerHeight + ScaleF(HeaderMarginDip);

        var rows = new List<RowLayout>();
        if (_rows.Count == 0)
        {
            var emptyHeight = smallFont.Height + ScaleF(EmptyMarginDip) * 2f;
            var emptyRect = new RectangleF(left, y, contentWidth, emptyHeight);
            y += emptyHeight;
            return new TreeLayout(titleRect, summaryRect, emptyRect, rows, Math.Max(ScaleF(MinHeightDip), y + padY));
        }

        var indent = ScaleF(IndentDip);
        var rowPad = ScaleF(RowPadDip);
        var expanderSize = ScaleF(ExpanderSizeDip);
        var expanderGap = ScaleF(ExpanderGapDip);
        var dotSize = ScaleF(DotSizeDip);
        var dotGap = ScaleF(DotGapDip);
        var statusGap = ScaleF(StatusGapDip);
        var durationGap = ScaleF(DurationGapDip);
        var detailMargin = ScaleF(DetailMarginDip);

        foreach (var entry in _rows)
        {
            var node = entry.Node;
            var rowTop = y;
            var rowLeft = left + entry.Depth * indent;
            var contentX = rowLeft + rowPad;
            var contentY = rowTop + rowPad;
            var lineHeight = Math.Max(expanderSize, (float)nodeTitleFont.Height);

            var expanderRect = new RectangleF(contentX, contentY + (lineHeight - expanderSize) / 2f, expanderSize, expanderSize);
            var dotRect = new RectangleF(
                expanderRect.Right + expanderGap,
                contentY + (lineHeight - dotSize) / 2f,
                dotSize,
                dotSize);
            var titleX = dotRect.Right + dotGap;

            var status = ElAgentPlan.GetStatusVisual(theme, node.Status);
            var statusWidth = Math.Max(1f, TextRenderer.MeasureText(status.Label, smallFont).Width);
            var statusRect = new RectangleF(right - rowPad - statusWidth, contentY, statusWidth, lineHeight);
            var durationWidth = string.IsNullOrEmpty(node.DurationText)
                ? 0f
                : Math.Max(1f, TextRenderer.MeasureText(node.DurationText, smallFont).Width);
            var durationRect = durationWidth > 0f
                ? new RectangleF(statusRect.Left - durationGap - durationWidth, contentY, durationWidth, lineHeight)
                : RectangleF.Empty;
            var titleRight = (durationWidth > 0f ? durationRect.Left : statusRect.Left) - statusGap;
            var titleRectNode = new RectangleF(titleX, contentY, Math.Max(0f, titleRight - titleX), lineHeight);

            var detailRect = RectangleF.Empty;
            var detailHeight = 0f;
            if (!string.IsNullOrEmpty(node.Detail))
            {
                var detailWidth = Math.Max(1f, right - rowPad - titleX);
                var measured = TextRenderer.MeasureText(
                    node.Detail,
                    smallFont,
                    new Size(Math.Max(1, (int)Math.Ceiling(detailWidth)), int.MaxValue),
                    TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                detailHeight = Math.Max(smallFont.Height, measured.Height);
                detailRect = new RectangleF(titleX, contentY + lineHeight + detailMargin, detailWidth, detailHeight);
            }

            var rowHeight = rowPad + lineHeight + (detailHeight > 0f ? detailMargin + detailHeight : 0f) + rowPad;
            var rowBounds = new RectangleF(left, rowTop, contentWidth, rowHeight);
            var highlightRect = new RectangleF(rowLeft, rowTop, Math.Max(1f, right - rowLeft), rowHeight);
            rows.Add(new RowLayout(
                entry,
                rowBounds,
                highlightRect,
                expanderRect,
                dotRect,
                titleRectNode,
                statusRect,
                durationRect,
                detailRect));
            y += rowHeight;
        }

        return new TreeLayout(titleRect, summaryRect, RectangleF.Empty, rows, Math.Max(ScaleF(MinHeightDip), y + padY));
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

    private void RefreshState()
    {
        UpdatePreferredHeight();
        Invalidate();
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        Resubscribe();
        RefreshState();
    }

    private void OnChildrenChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        Resubscribe();
        RefreshState();
    }

    private void OnNodePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        RebuildRows();
        RefreshState();
    }

    private void Resubscribe()
    {
        foreach (var node in _subscribed)
        {
            node.PropertyChanged -= OnNodePropertyChanged;
            node.Children.CollectionChanged -= OnChildrenChanged;
        }

        _subscribed.Clear();
        foreach (var node in _items)
        {
            SubscribeRecursive(node);
        }

        RebuildRows();
    }

    private void SubscribeRecursive(ElAgentNode node)
    {
        if (!_subscribed.Add(node))
        {
            return;
        }

        node.PropertyChanged += OnNodePropertyChanged;
        node.Children.CollectionChanged += OnChildrenChanged;
        foreach (var child in node.Children)
        {
            SubscribeRecursive(child);
        }
    }

    private void RebuildRows()
    {
        _rows.Clear();
        foreach (var node in _items)
        {
            CollectRows(node, 0);
        }

        _activeIndex = _rows.Count == 0 ? 0 : ElMath.Clamp(_activeIndex, 0, _rows.Count - 1);
        if (_rows.Count == 0)
        {
            _hoverRowIndex = -1;
            _pressedRowIndex = -1;
        }
    }

    private void CollectRows(ElAgentNode node, int depth)
    {
        _rows.Add(new RowEntry(node, depth));
        if (!node.IsExpanded)
        {
            return;
        }

        foreach (var child in node.Children)
        {
            CollectRows(child, depth + 1);
        }
    }

    private sealed class RowEntry
    {
        public RowEntry(ElAgentNode node, int depth)
        {
            Node = node;
            Depth = depth;
        }

        public ElAgentNode Node { get; }

        public int Depth { get; }
    }

    private sealed class RowLayout
    {
        public RowLayout(
            RowEntry entry,
            RectangleF bounds,
            RectangleF highlightRect,
            RectangleF expanderRect,
            RectangleF dotRect,
            RectangleF titleRect,
            RectangleF statusRect,
            RectangleF durationRect,
            RectangleF detailRect)
        {
            Entry = entry;
            Bounds = bounds;
            HighlightRect = highlightRect;
            ExpanderRect = expanderRect;
            DotRect = dotRect;
            TitleRect = titleRect;
            StatusRect = statusRect;
            DurationRect = durationRect;
            DetailRect = detailRect;
        }

        public RowEntry Entry { get; }

        public RectangleF Bounds { get; }

        public RectangleF HighlightRect { get; }

        public RectangleF ExpanderRect { get; }

        public RectangleF DotRect { get; }

        public RectangleF TitleRect { get; }

        public RectangleF StatusRect { get; }

        public RectangleF DurationRect { get; }

        public RectangleF DetailRect { get; }
    }

    private sealed class TreeLayout
    {
        public TreeLayout(RectangleF titleRect, RectangleF summaryRect, RectangleF emptyRect, List<RowLayout> rows, float totalHeight)
        {
            TitleRect = titleRect;
            SummaryRect = summaryRect;
            EmptyRect = emptyRect;
            Rows = rows;
            TotalHeight = totalHeight;
        }

        public RectangleF TitleRect { get; }

        public RectangleF SummaryRect { get; }

        public RectangleF EmptyRect { get; }

        public List<RowLayout> Rows { get; }

        public float TotalHeight { get; }
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _items.CollectionChanged -= OnItemsChanged;
            foreach (var node in _subscribed)
            {
                node.PropertyChanged -= OnNodePropertyChanged;
                node.Children.CollectionChanged -= OnChildrenChanged;
            }

            _subscribed.Clear();
        }

        base.Dispose(disposing);
    }

}
