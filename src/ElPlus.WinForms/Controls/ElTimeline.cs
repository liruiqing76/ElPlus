using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 原生自绘时间线，对应 Element Plus 的 <c>el-timeline</c>。
/// 由 <see cref="ElTimelineItem"/> 组成，支持节点类型、空心圆点、时间戳与自动高度。
/// </summary>
public class ElTimeline : ElControlBase
{
    private bool _reflowing;

    /// <summary>初始化时间线。</summary>
    public ElTimeline()
    {
        TabStop = false;
        Size = new Size(420, 120);
        AccessibleRole = AccessibleRole.List;
        Items.CollectionChanged += OnItemsChanged;
    }

    /// <summary>条目集合；增删后自动重新测量高度。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ObservableCollection<ElTimelineItem> Items { get; } = new();

    private bool _center;
    private bool _hideTimestamp;
    private bool _reverse;

    /// <summary>
    /// 是否将节点居中并左右交替，默认 false；为 true 时节点线移到控件中线，
    /// 条目内容在左右两侧交替排布（对应 Element Plus 的 <c>center</c>）。
    /// </summary>
    [DefaultValue(false)]
    public bool Center
    {
        get => _center;
        set
        {
            if (_center == value)
            {
                return;
            }

            _center = value;
            Reflow();
            Invalidate();
        }
    }

    /// <summary>是否隐藏时间戳，默认 false。</summary>
    [DefaultValue(false)]
    public bool HideTimestamp
    {
        get => _hideTimestamp;
        set
        {
            if (_hideTimestamp == value)
            {
                return;
            }

            _hideTimestamp = value;
            Reflow();
            Invalidate();
        }
    }

    /// <summary>是否倒序显示条目，默认 false。</summary>
    [DefaultValue(false)]
    public bool Reverse
    {
        get => _reverse;
        set
        {
            if (_reverse == value)
            {
                return;
            }

            _reverse = value;
            Invalidate();
        }
    }

    /// <summary>按 <see cref="Reverse"/> 得到实际绘制顺序。</summary>
    private IEnumerable<ElTimelineItem> OrderedItems()
    {
        if (!_reverse)
        {
            return Items;
        }

        var list = new List<ElTimelineItem>(Items);
        list.Reverse();
        return list;
    }

    /// <summary>判断某个条目是否要显示时间戳。</summary>
    private bool ShouldShowTimestamp(ElTimelineItem item) =>
        !_hideTimestamp && !string.IsNullOrEmpty(item.Timestamp);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Reflow();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (IsHandleCreated && !_reflowing)
        {
            Reflow();
        }
    }

    protected override void OnThemeChanged()
    {
        Reflow();
        base.OnThemeChanged();
    }

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var scale = DpiScale;
        var padX = ScaleF(6f);
        var dotColumn = ScaleF(22f);
        var dotSize = ScaleF(10f);
        var ordered = OrderedItems().ToList();

        // Center 时节点线移到中线，条目左右交替；否则节点线靠左。
        var lineX = _center
            ? bounds.X + bounds.Width / 2f
            : bounds.X + padX + dotColumn / 2f;
        var sideWidth = _center
            ? Math.Max(1f, bounds.Width / 2f - dotColumn)
            : Math.Max(0f, bounds.Width - (padX + dotColumn + ScaleF(10f)) - padX);
        var contentLeft = _center ? bounds.X + padX : bounds.X + padX + dotColumn + ScaleF(10f);

        using var contentFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, scale);
        using var timeFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, scale);
        using var linePen = new Pen(theme.Color("BorderLight"), Math.Max(1f, ScaleF(2f)));
        var y = bounds.Y + ScaleF(4f);

        var layouts = new List<(ElTimelineItem Item, float Top, float Height, float ContentHeight, bool RightSide)>();
        for (var i = 0; i < ordered.Count; i++)
        {
            var item = ordered[i];
            var measureWidth = (int)Math.Max(1f, sideWidth);
            var contentHeight = string.IsNullOrEmpty(item.Content)
                ? ScaleF(22f)
                : TextRenderer.MeasureText(
                    item.Content,
                    contentFont,
                    new Size(measureWidth, int.MaxValue),
                    TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl).Height;
            var height = contentHeight + (ShouldShowTimestamp(item) ? ScaleF(20f) : 0) + ScaleF(14f);
            layouts.Add((item, y, height, contentHeight, _center && i % 2 == 1));
            y += height;
        }

        if (layouts.Count > 1)
        {
            var firstDotCenter = layouts[0].Top + ScaleF(11f);
            var lastTop = layouts[^1].Top;
            g.DrawLine(linePen, lineX, firstDotCenter, lineX, lastTop + layouts[^1].Height - ScaleF(8f));
        }

        foreach (var (item, top, _, contentHeight, rightSide) in layouts)
        {
            var token = item.Type.ToString();
            var dotRect = new RectangleF(lineX - dotSize / 2f, top + ScaleF(6f), dotSize, dotSize);
            if (item.Hollow)
            {
                using var brush = new SolidBrush(theme.Color("BgBase"));
                g.FillEllipse(brush, dotRect);
                using var pen = new Pen(theme.Color(token), Math.Max(1f, ScaleF(2f)));
                g.DrawEllipse(pen, dotRect);
            }
            else
            {
                using var brush = new SolidBrush(theme.Color(token));
                g.FillEllipse(brush, dotRect);
            }

            var textLeft = rightSide
                ? lineX + dotColumn / 2f + ScaleF(10f)
                : contentLeft;
            var textWidth = (int)Math.Max(1f, sideWidth);

            ElPainter.DrawText(
                g,
                item.Content,
                new Rectangle((int)textLeft, (int)top, textWidth, (int)Math.Ceiling(contentHeight)),
                contentFont,
                theme.Color("TextRegular"),
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);

            if (ShouldShowTimestamp(item))
            {
                var timeTop = top + contentHeight + ScaleF(2f);
                ElPainter.DrawText(
                    g,
                    item.Timestamp,
                    new Rectangle((int)textLeft, (int)timeTop, textWidth, (int)ScaleF(18f)),
                    timeFont,
                    theme.Color("TextSecondary"),
                    TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }
        }
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        Reflow();
        Invalidate();
    }

    private void Reflow()
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        var theme = Theme;
        var scale = DpiScale;
        var contentWidth = _center
            ? Math.Max(1, (Width - ScaleDip(22)) / 2)
            : Math.Max(1, Width - ScaleDip(38));
        float height = ScaleF(8f);
        using var contentFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, scale);
        foreach (var item in OrderedItems())
        {
            var contentHeight = string.IsNullOrEmpty(item.Content)
                ? ScaleF(22f)
                : TextRenderer.MeasureText(
                    item.Content,
                    contentFont,
                    new Size(contentWidth, int.MaxValue),
                    TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl).Height;
            height += contentHeight + (ShouldShowTimestamp(item) ? ScaleF(20f) : 0) + ScaleF(14f);
        }

        var target = (int)Math.Ceiling(height);
        if (Height != target)
        {
            _reflowing = true;
            try
            {
                Height = target;
            }
            finally
            {
                _reflowing = false;
            }
        }
    }
}
