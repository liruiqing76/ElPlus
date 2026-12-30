using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace ElPlus.WinForms;

/// <summary>饼图扇区数据。</summary>
public class ElPieSlice
{
    /// <summary>初始化扇区。</summary>
    /// <param name="name">扇区名（图例显示）。</param>
    /// <param name="value">数值（占比按全体扇区数值总和计算）。</param>
    public ElPieSlice(string name, double value)
    {
        Name = name;
        Value = value;
    }

    /// <summary>扇区名，图例与百分比标签显示。</summary>
    public string Name { get; set; }

    /// <summary>数值，必须非负；全体扇区总和为 0 时不渲染扇区。</summary>
    public double Value { get; set; }

    /// <summary>扇区覆盖色；null（默认）走主题派生色板。</summary>
    [Browsable(false)]
    [DefaultValue(null)]
    public Color? Color { get; set; }
}

/// <summary>
/// WinForms 原生自绘饼图 / 环形图（P4 超集扩围）。
/// 扇区颜色走主题主色派生色板，深浅主题切换即时重绘；<see cref="InnerRatio"/> 大于 0 时渲染为环形。
/// </summary>
public class ElPieChart : ElControlBase
{
    private const float TitleHeightDip = 24f;
    private const float LegendHeightDip = 22f;
    private const float LegendMarkerDip = 8f;

    private readonly List<ElPieSlice> _slices = new();
    private bool _showTooltip = true;
    private int _hoverIndex = -1;
    private string? _title;

    // 拾取上下文：最近一次渲染的扇区几何
    private PointF _pickCenter;
    private float _pickRadius;
    private float _pickInnerRadius;
    private double _pickTotal;
    private bool _showLegend = true;
    private float _innerRatio;
    private bool _showPercent = true;

    /// <summary>初始化饼图。默认尺寸 260×220 DIP。</summary>
    public ElPieChart()
    {
        TabStop = false;
        Size = new Size(ScaleDip(260), ScaleDip(220));
        DoubleBuffered = true;
    }

    /// <summary>扇区数据列表；修改内容后请调用 Invalidate 方法重绘。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public List<ElPieSlice> Slices => _slices;

    /// <summary>图表标题；null（默认）不显示标题区。</summary>
    [DefaultValue(null)]
    public string? Title
    {
        get => _title;
        set
        {
            _title = value;
            Invalidate();
        }
    }

    /// <summary>是否显示图例，默认 true。</summary>
    [DefaultValue(true)]
    public bool ShowLegend
    {
        get => _showLegend;
        set
        {
            _showLegend = value;
            Invalidate();
        }
    }

    /// <summary>内半径占比（0–0.9）：0（默认）为实心饼，0.6 左右为常见环形。</summary>
    [DefaultValue(0f)]
    public float InnerRatio
    {
        get => _innerRatio;
        set
        {
            _innerRatio = ElMath.Clamp(value, 0f, 0.9f);
            Invalidate();
        }
    }

    /// <summary>是否在扇区上显示百分比，默认 true。</summary>
    [DefaultValue(true)]
    public bool ShowPercent
    {
        get => _showPercent;
        set
        {
            _showPercent = value;
            Invalidate();
        }
    }

    /// <summary>鼠标悬停时是否高亮扇区并显示数值提示，默认 true。</summary>
    [DefaultValue(true)]
    public bool ShowTooltip
    {
        get => _showTooltip;
        set
        {
            _showTooltip = value;
            if (!_showTooltip)
            {
                _hoverIndex = -1;
            }

            Invalidate();
        }
    }

    /// <summary>当前悬停的扇区索引；-1 表示无悬停（只读，随鼠标移动更新）。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int HoverIndex => _hoverIndex;

    /// <inheritdoc />
    protected override void OnThemeChanged() => base.OnThemeChanged();

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var top = bounds.Y;
        if (!string.IsNullOrEmpty(_title))
        {
            var titleFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeLarge), FontStyle.Bold, DpiScale);
            ElPainter.DrawText(g, _title!, new Rectangle((int)bounds.X, (int)top, (int)bounds.Width, (int)ScaleF(TitleHeightDip)),
                titleFont, theme.Color("TextPrimary"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            top += ScaleF(TitleHeightDip);
        }

        var legendHeight = _showLegend && _slices.Count > 0 ? ScaleF(LegendHeightDip) : 0f;
        var areaTop = top;
        var areaHeight = Math.Max(10f, bounds.Bottom - legendHeight - top);
        var diameter = Math.Min(bounds.Width, areaHeight);
        var cx = bounds.X + bounds.Width / 2f;
        var cy = areaTop + areaHeight / 2f;
        var radius = diameter / 2f - ScaleF(2f);

        var total = _slices.Sum(s => Math.Max(0d, s.Value));
        _pickCenter = new PointF(cx, cy);
        _pickRadius = radius;
        _pickInnerRadius = radius * _innerRatio;
        _pickTotal = total;
        if (total > 0d && radius > 2f)
        {
            var rect = new RectangleF(cx - radius, cy - radius, radius * 2f, radius * 2f);
            var startAngle = -90f;
            for (var i = 0; i < _slices.Count; i++)
            {
                var slice = _slices[i];
                if (slice.Value <= 0d)
                {
                    continue;
                }

                var sweep = (float)(slice.Value / total * 360.0);
                var color = slice.Color ?? ChartPalette.Derive(theme.Color("Primary"), i);
                // 悬停扇区沿角平分线向外偏移
                var sliceRect = rect;
                if (i == _hoverIndex && _innerRatio == 0f)
                {
                    var midAngle = (startAngle + sweep / 2f) * ElMathF.PI / 180f;
                    var offset = ScaleF(5f);
                    sliceRect = new RectangleF(rect.X + ElMathF.Cos(midAngle) * offset, rect.Y + ElMathF.Sin(midAngle) * offset, rect.Width, rect.Height);
                }

                if (_innerRatio > 0f)
                {
                    using var pen = new Pen(color, radius * (1f - _innerRatio));
                    g.DrawArc(pen, sliceRect, startAngle, Math.Min(sweep, 359.9f));
                }
                else
                {
                    using var brush = new SolidBrush(color);
#if NETFRAMEWORK
                    g.FillPie(brush, Rectangle.Round(sliceRect), startAngle, sweep);
#else
                    g.FillPie(brush, sliceRect, startAngle, sweep);
#endif
                }

                if (_showPercent && sweep >= 18f)
                {
                    var font = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
                    var midAngle = (startAngle + sweep / 2f) * ElMathF.PI / 180f;
                    var midRadius = radius * (_innerRatio > 0f ? (_innerRatio + 1f) / 2f : 0.65f);
                    var px = cx + ElMathF.Cos(midAngle) * midRadius;
                    var py = cy + ElMathF.Sin(midAngle) * midRadius;
                    var text = (slice.Value / total * 100d).ToString("0.#") + "%";
                    ElPainter.DrawText(g, text, new Rectangle((int)(px - ScaleF(24)), (int)(py - ScaleF(8)), (int)ScaleF(48), (int)ScaleF(16)),
                        font, theme.Color("White"),
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
                }

                startAngle += sweep;
            }
        }

        if (_hoverIndex >= 0 && _hoverIndex < _slices.Count && total > 0d && _showTooltip)
        {
            DrawTooltip(g, theme, bounds, _hoverIndex, total);
        }

        if (legendHeight > 0f)
        {
            DrawLegend(g, theme, new RectangleF(bounds.X, bounds.Bottom - legendHeight, bounds.Width, legendHeight));
        }
    }

    private void DrawTooltip(Graphics g, ElWinTheme theme, RectangleF bounds, int index, double total)
    {
        var slice = _slices[index];
        var text = $"{slice.Name}：{slice.Value.ToString("0.#")}（{(slice.Value / total * 100d).ToString("0.#")}%）";
        var font = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
        var size = TextRenderer.MeasureText(text, font);
        var width = size.Width + ScaleF(16f);
        var height = size.Height + ScaleF(10f);
        var x = ElMath.Clamp(_pickCenter.X + ScaleF(14f), bounds.Left, Math.Max(bounds.Left, bounds.Right - width));
        var y = ElMath.Clamp(_pickCenter.Y - height - ScaleF(8f), bounds.Top, Math.Max(bounds.Top, bounds.Bottom - height));
        var rect = new RectangleF(x, y, width, height);
        ElPainter.FillRounded(g, rect, ScaleF(4f), theme.Color("BgOverlay"));
        ElPainter.DrawRounded(g, rect, ScaleF(4f), theme.Color("Border"), 1f);
        ElPainter.DrawText(g, text, Rectangle.Round(new RectangleF(x + ScaleF(8f), y + ScaleF(5f), width - ScaleF(16f), height - ScaleF(10f))),
            font, theme.Color("TextRegular"),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }

    /// <summary>鼠标命中测试：按距离与角度定位扇区索引，环外或实心饼圆心外返回 -1（internal 供同程序集测试与交互复用）。</summary>
    internal int HitTestSliceIndex(int mouseX, int mouseY)
    {
        if (_pickTotal <= 0d || _pickRadius <= 0f)
        {
            return -1;
        }

        var dx = mouseX - _pickCenter.X;
        var dy = mouseY - _pickCenter.Y;
        var distance = ElMathF.Sqrt(dx * dx + dy * dy);
        if (distance > _pickRadius || distance < _pickInnerRadius)
        {
            return -1;
        }

        // 与渲染起始角（-90°）一致的极角换算
        var angle = ElMathF.Atan2(dy, dx) * 180f / ElMathF.PI;
        var normalized = (angle + 90f + 360f) % 360f;
        var accumulated = 0f;
        for (var i = 0; i < _slices.Count; i++)
        {
            if (_slices[i].Value <= 0d)
            {
                continue;
            }

            var sweep = (float)(_slices[i].Value / _pickTotal * 360.0);
            if (normalized >= accumulated && normalized < accumulated + sweep)
            {
                return i;
            }

            accumulated += sweep;
        }

        return -1;
    }

    /// <summary>渲染缓存的圆心（供测试定位扇区命中）。</summary>
    internal PointF PickCenter => _pickCenter;

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        UpdateHover(HitTestSliceIndex(e.X, e.Y));
    }

    /// <summary>更新悬停扇区（鼠标移动与测试共用同一入口）。</summary>
    internal void UpdateHover(int index)
    {
        if (index != _hoverIndex)
        {
            _hoverIndex = index;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverIndex != -1)
        {
            _hoverIndex = -1;
            Invalidate();
        }
    }

    private void DrawLegend(Graphics g, ElWinTheme theme, RectangleF rect)
    {
        var font = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
        var textColor = theme.Color("TextRegular");
        var marker = ScaleF(LegendMarkerDip);
        var gap = ScaleF(10f);
        var entries = new List<(string Text, Color Color, float Width)>();
        for (var i = 0; i < _slices.Count; i++)
        {
            var text = _slices[i].Name;
            var width = marker + gap + TextRenderer.MeasureText(text, font).Width;
            entries.Add((text, _slices[i].Color ?? ChartPalette.Derive(theme.Color("Primary"), i), width));
        }

        var totalWidth = entries.Sum(e => e.Width) + gap * Math.Max(0, entries.Count - 1);
        var x = rect.X + Math.Max(0f, (rect.Width - totalWidth) / 2f);
        var y = rect.Y + (rect.Height - marker) / 2f;
        foreach (var entry in entries)
        {
            using var brush = new SolidBrush(entry.Color);
            g.FillEllipse(brush, x, y, marker, marker);
            var textRect = new RectangleF(x + marker + gap * 0.4f, rect.Y, entry.Width - marker - gap * 0.4f, rect.Height);
            ElPainter.DrawText(g, entry.Text, Rectangle.Round(textRect), font, textColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            x += entry.Width + gap;
        }
    }
}
