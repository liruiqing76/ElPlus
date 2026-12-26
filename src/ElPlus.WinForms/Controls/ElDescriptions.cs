using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 原生自绘描述列表，对应 Element Plus 的 <c>el-descriptions</c>。
/// 支持列数、跨列（<see cref="ElDescriptionsItem.Span"/>）、带边框表格风格与自动高度。
/// </summary>
public class ElDescriptions : ElControlBase
{
    private int _column = 3;
    private bool _border;
    private bool _reflowing;

    /// <summary>初始化描述列表。</summary>
    public ElDescriptions()
    {
        TabStop = false;
        Size = new Size(640, 120);
        AccessibleRole = AccessibleRole.List;
        Items.CollectionChanged += OnItemsChanged;
    }

    /// <summary>描述条目集合。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ObservableCollection<ElDescriptionsItem> Items { get; } = new();

    /// <summary>每行显示的列数，默认 3；最小为 1。</summary>
    [DefaultValue(3)]
    public int Column
    {
        get => _column;
        set
        {
            _column = Math.Max(1, value);
            Reflow();
            Invalidate();
        }
    }

    /// <summary>是否显示表格边框与标签底色，默认 false。</summary>
    [DefaultValue(false)]
    public bool Border
    {
        get => _border;
        set
        {
            _border = value;
            Invalidate();
        }
    }

    /// <summary>带边框模式下标签列宽度（DIP），默认 100。</summary>
    [DefaultValue(100)]
    public int LabelWidth { get; set; } = 100;

    private string? _title;
    private string? _extra;
    private bool _colon = true;
    private ElDescriptionsDirection _direction = ElDescriptionsDirection.Horizontal;
    private ElContentAlignment _align = ElContentAlignment.Left;
    private ElContentAlignment _labelAlign = ElContentAlignment.Left;

    /// <summary>描述列表标题，默认 null。</summary>
    [DefaultValue(null)]
    public string? Title
    {
        get => _title;
        set
        {
            if (string.Equals(_title, value, StringComparison.Ordinal))
            {
                return;
            }

            _title = value;
            Reflow();
            Invalidate();
        }
    }

    /// <summary>标题栏右侧操作区文字，默认 null。</summary>
    [DefaultValue(null)]
    public string? Extra
    {
        get => _extra;
        set
        {
            if (string.Equals(_extra, value, StringComparison.Ordinal))
            {
                return;
            }

            _extra = value;
            Invalidate();
        }
    }

    /// <summary>
    /// 是否设置了标题或操作区（只读）；为 true 时内容整体下移一个标题栏高度。
    /// </summary>
    [Browsable(false)]
    public bool HasHeader => !string.IsNullOrEmpty(_title) || !string.IsNullOrEmpty(_extra);

    /// <summary>是否在标签后显示冒号，默认 true。</summary>
    [DefaultValue(true)]
    public bool Colon
    {
        get => _colon;
        set
        {
            if (_colon == value)
            {
                return;
            }

            _colon = value;
            Invalidate();
        }
    }

    /// <summary>
    /// 排列方向，默认 <see cref="ElDescriptionsDirection.Horizontal"/>（标签在左）；
    /// Vertical 为标签在上、值在下（仅无边框模式下有区别）。
    /// </summary>
    [DefaultValue(ElDescriptionsDirection.Horizontal)]
    public ElDescriptionsDirection Direction
    {
        get => _direction;
        set
        {
            if (_direction == value)
            {
                return;
            }

            _direction = value;
            Reflow();
            Invalidate();
        }
    }

    /// <summary>内容水平对齐，默认 <see cref="ElContentAlignment.Left"/>。</summary>
    [DefaultValue(ElContentAlignment.Left)]
    public ElContentAlignment Align
    {
        get => _align;
        set
        {
            if (_align == value)
            {
                return;
            }

            _align = value;
            Invalidate();
        }
    }

    /// <summary>标签水平对齐，默认 <see cref="ElContentAlignment.Left"/>。</summary>
    [DefaultValue(ElContentAlignment.Left)]
    public ElContentAlignment LabelAlign
    {
        get => _labelAlign;
        set
        {
            if (_labelAlign == value)
            {
                return;
            }

            _labelAlign = value;
            Invalidate();
        }
    }

    /// <summary>把 <see cref="ElContentAlignment"/> 转成绘制用的水平对齐标志。</summary>
    private static TextFormatFlags ToFlags(ElContentAlignment alignment) => alignment switch
    {
        ElContentAlignment.Center => TextFormatFlags.HorizontalCenter,
        ElContentAlignment.Right => TextFormatFlags.Right,
        _ => TextFormatFlags.Left,
    };

    /// <summary>
    /// 按 <see cref="Colon"/> 补全标签文本；与 WPF 模板一致，分隔符为半角 <c>":"</c>，
    /// 且 <see cref="ElDescriptionsDirection.Vertical"/> 方向下不显示冒号。
    /// </summary>
    private string ResolveLabel(ElDescriptionsItem item) =>
        _colon && _direction == ElDescriptionsDirection.Horizontal && !string.IsNullOrEmpty(item.Label)
            ? item.Label + ":"
            : item.Label;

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
        if (Items.Count == 0)
        {
            return;
        }

        var scale = DpiScale;
        var rows = BuildRows();
        var headerHeight = HasHeader ? ScaleF(32f) : 0f;
        var rowHeight = ScaleF(Border ? 40f : 52f);
        var cellWidth = bounds.Width / Column;
        using var labelFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, scale);
        using var valueFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, scale);
        var pad = ScaleF(10f);
        var alignFlags = ToFlags(Align);
        var labelAlignFlags = ToFlags(LabelAlign);

        if (HasHeader)
        {
            using var headerFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Bold, scale);
            if (!string.IsNullOrEmpty(_title))
            {
                ElPainter.DrawText(
                    g,
                    _title,
                    Rectangle.Round(new RectangleF(bounds.X, bounds.Y, Math.Max(0, bounds.Width - (string.IsNullOrEmpty(_extra) ? 0 : ScaleF(120f))), headerHeight)),
                    headerFont,
                    theme.Color("TextPrimary"),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }

            if (!string.IsNullOrEmpty(_extra))
            {
                ElPainter.DrawText(
                    g,
                    _extra,
                    Rectangle.Round(new RectangleF(bounds.X, bounds.Y, bounds.Width, headerHeight)),
                    valueFont,
                    theme.Color("TextSecondary"),
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }
        }

        for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            var top = bounds.Y + headerHeight + rowIndex * rowHeight;
            var col = 0;
            foreach (var item in rows[rowIndex])
            {
                var span = ElMath.Clamp(item.Span, 1, Column - col);
                var rect = new RectangleF(bounds.X + col * cellWidth, top, cellWidth * span, rowHeight);
                col += span;
                var label = ResolveLabel(item);
                if (Border)
                {
                    var labelWidth = Math.Min(ScaleF(LabelWidth), Math.Max(ScaleF(40f), rect.Width / 2f));
                    var labelRect = new RectangleF(rect.X, rect.Y, labelWidth, rect.Height);
                    ElPainter.FillRounded(g, labelRect, 0, theme.Color("FillLight"));
                    ElPainter.DrawRounded(g, rect, 0, theme.Color("BorderLight"), 1f);
                    ElPainter.DrawRounded(g, labelRect, 0, theme.Color("BorderLight"), 1f);
                    ElPainter.DrawText(
                        g,
                        label,
                        Rectangle.Round(new RectangleF(labelRect.X + pad, labelRect.Y, Math.Max(0, labelRect.Width - pad * 2), labelRect.Height)),
                        labelFont,
                        theme.Color("TextSecondary"),
                        labelAlignFlags | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
                    ElPainter.DrawText(
                        g,
                        item.Value ?? string.Empty,
                        Rectangle.Round(new RectangleF(labelRect.Right + pad, rect.Y, Math.Max(0, rect.Right - labelRect.Right - pad * 2), rect.Height)),
                        valueFont,
                        theme.Color("TextRegular"),
                        alignFlags | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
                }
                else if (Direction == ElDescriptionsDirection.Vertical)
                {
                    ElPainter.DrawText(
                        g,
                        label,
                        Rectangle.Round(new RectangleF(rect.X + pad, rect.Y + ScaleF(6f), Math.Max(0, rect.Width - pad * 2), ScaleF(18f))),
                        labelFont,
                        theme.Color("TextSecondary"),
                        labelAlignFlags | TextFormatFlags.Top | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
                    ElPainter.DrawText(
                        g,
                        item.Value ?? string.Empty,
                        Rectangle.Round(new RectangleF(rect.X + pad, rect.Y + ScaleF(26f), Math.Max(0, rect.Width - pad * 2), ScaleF(22f))),
                        valueFont,
                        theme.Color("TextRegular"),
                        alignFlags | TextFormatFlags.Top | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
                }
                else
                {
                    // 水平无边框：标签与值同一行，标签按 LabelWidth 占位。
                    var inlineLabelWidth = Math.Min(ScaleF(LabelWidth), Math.Max(ScaleF(40f), rect.Width / 2f));
                    ElPainter.DrawText(
                        g,
                        label,
                        Rectangle.Round(new RectangleF(rect.X + pad, rect.Y, Math.Max(0, inlineLabelWidth - pad), rect.Height)),
                        labelFont,
                        theme.Color("TextSecondary"),
                        labelAlignFlags | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
                    ElPainter.DrawText(
                        g,
                        item.Value ?? string.Empty,
                        Rectangle.Round(new RectangleF(rect.X + inlineLabelWidth, rect.Y, Math.Max(0, rect.Width - inlineLabelWidth - pad), rect.Height)),
                        valueFont,
                        theme.Color("TextRegular"),
                        alignFlags | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
                }
            }
        }
    }

    private List<List<ElDescriptionsItem>> BuildRows()
    {
        var rows = new List<List<ElDescriptionsItem>>();
        var current = new List<ElDescriptionsItem>();
        var used = 0;
        foreach (var item in Items)
        {
            var span = ElMath.Clamp(item.Span, 1, Column);
            if (used > 0 && used + span > Column)
            {
                rows.Add(current);
                current = new List<ElDescriptionsItem>();
                used = 0;
            }

            current.Add(item);
            used += span;
            if (used >= Column)
            {
                rows.Add(current);
                current = new List<ElDescriptionsItem>();
                used = 0;
            }
        }

        if (current.Count > 0)
        {
            rows.Add(current);
        }

        return rows;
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

        var rows = Math.Max(1, BuildRows().Count);
        var rowHeight = ScaleF(Border ? 40f : 52f);
        var headerHeight = HasHeader ? ScaleF(32f) : 0f;
        var target = (int)Math.Ceiling(rows * rowHeight + headerHeight);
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
