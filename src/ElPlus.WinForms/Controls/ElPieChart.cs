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
    private string? _title;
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

    /// <summary>扇区数据列表；修改内容后请调用 <see cref="Invalidate()"/>。</summary>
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
            _innerRatio = Math.Clamp(value, 0f, 0.9f);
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

    /// <inheritdoc />
    protected override void OnThemeChanged() => base.OnThemeChanged();

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var top = bounds.Y;
        if (!string.IsNullOrEmpty(_title))
        {
            using var titleFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeLarge), FontStyle.Bold, DpiScale);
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
                if (_innerRatio > 0f)
                {
                    using var pen = new Pen(color, radius * (1f - _innerRatio));
                    g.DrawArc(pen, rect, startAngle, Math.Min(sweep, 359.9f));
                }
                else
                {
                    using var brush = new SolidBrush(color);
                    g.FillPie(brush, rect, startAngle, sweep);
                }

                if (_showPercent && sweep >= 18f)
                {
                    using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
                    var midAngle = (startAngle + sweep / 2f) * MathF.PI / 180f;
                    var midRadius = radius * (_innerRatio > 0f ? (_innerRatio + 1f) / 2f : 0.65f);
                    var px = cx + MathF.Cos(midAngle) * midRadius;
                    var py = cy + MathF.Sin(midAngle) * midRadius;
                    var text = (slice.Value / total * 100d).ToString("0.#") + "%";
                    ElPainter.DrawText(g, text, new Rectangle((int)(px - ScaleF(24)), (int)(py - ScaleF(8)), (int)ScaleF(48), (int)ScaleF(16)),
                        font, theme.Color("White"),
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
                }

                startAngle += sweep;
            }
        }

        if (legendHeight > 0f)
        {
            DrawLegend(g, theme, new RectangleF(bounds.X, bounds.Bottom - legendHeight, bounds.Width, legendHeight));
        }
    }

    private void DrawLegend(Graphics g, ElWinTheme theme, RectangleF rect)
    {
        using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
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
