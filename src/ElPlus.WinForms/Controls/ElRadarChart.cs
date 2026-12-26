using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace ElPlus.WinForms;

/// <summary>雷达图数据系列：一个名称 + 各维度的数值（按 <see cref="ElRadarChart.Max"/> 归一化）。</summary>
public class ElRadarSeries
{
    /// <summary>初始化雷达系列。</summary>
    /// <param name="name">系列名（图例显示）。</param>
    /// <param name="values">与 <see cref="ElRadarChart.Indicators"/> 一一对应的数值。</param>
    public ElRadarSeries(string? name, IReadOnlyList<double> values)
    {
        Name = name;
        Values = values;
    }

    /// <summary>系列名，图例显示；null 表示匿名系列。</summary>
    public string? Name { get; set; }

    /// <summary>各维度数值，长度应与指标数一致，超出 0–<see cref="ElRadarChart.Max"/> 的值渲染时钳制。</summary>
    public IReadOnlyList<double> Values { get; set; }

    /// <summary>系列覆盖色；null（默认）走主题派生色板。</summary>
    [Browsable(false)]
    [DefaultValue(null)]
    public Color? Color { get; set; }
}

/// <summary>
/// WinForms 原生自绘雷达图（P4 超集扩围滚动项）：N 维指标轴 + 多系列填充多边形。
/// 网格环与维度文本取主题中性色，系列色走主题主色派生色板，深浅主题切换即时重绘。
/// </summary>
public class ElRadarChart : ElControlBase
{
    private const float TitleHeightDip = 24f;
    private const float LegendHeightDip = 22f;
    private const float LabelReserveDip = 26f;
    private const int RingCount = 4;

    private IReadOnlyList<string> _indicators = Array.Empty<string>();
    private readonly List<ElRadarSeries> _series = new();
    private string? _title;
    private bool _showLegend = true;
    private double _max = 100d;

    /// <summary>初始化雷达图。默认尺寸 320×280 DIP。</summary>
    public ElRadarChart()
    {
        TabStop = false;
        Size = new Size(ScaleDip(320), ScaleDip(280));
        DoubleBuffered = true;
    }

    /// <summary>维度指标名（按顺序均匀分布在圆周上）；修改后请调用 Invalidate 方法重绘。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<string> Indicators
    {
        get => _indicators;
        set
        {
            _indicators = value ?? Array.Empty<string>();
            Invalidate();
        }
    }

    /// <summary>数据系列列表；修改内容后请调用 Invalidate 方法重绘。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public List<ElRadarSeries> Series => _series;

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

    /// <summary>各维度量程上限（必须大于 0），默认 100。</summary>
    [DefaultValue(100d)]
    public double Max
    {
        get => _max;
        set
        {
            _max = Math.Max(1d, value);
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

        var legendHeight = _showLegend && _series.Count > 0 ? ScaleF(LegendHeightDip) : 0f;
        var center = new PointF(bounds.X + bounds.Width / 2f, top + (bounds.Bottom - legendHeight - top) / 2f);
        var radius = Math.Min(bounds.Width, bounds.Bottom - legendHeight - top) / 2f - ScaleF(LabelReserveDip);
        if (_indicators.Count < 3 || radius < 8f)
        {
            return;
        }

        var axisColor = theme.Color("Border");
        var gridColor = theme.Color("Fill");
        var textColor = theme.Color("TextSecondary");
        var count = _indicators.Count;

        // 网格环（同心多边形）与轴线
        using var gridPen = new Pen(gridColor);
        using var axisPen = new Pen(axisColor);
        for (var ring = 1; ring <= RingCount; ring++)
        {
            var r = radius * ring / RingCount;
            var points = PolygonPoints(center, r, count);
            g.DrawPolygon(gridPen, points);
        }

        for (var i = 0; i < count; i++)
        {
            var vertex = VertexPoint(center, radius, count, i);
            g.DrawLine(axisPen, center.X, center.Y, vertex.X, vertex.Y);
        }

        // 维度文本
        using (var labelFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale))
        {
            for (var i = 0; i < count; i++)
            {
                var labelCenter = VertexPoint(center, radius + ScaleF(12f), count, i);
                var rect = new RectangleF(labelCenter.X - ScaleF(50f), labelCenter.Y - ScaleF(9f), ScaleF(100f), ScaleF(18f));
                ElPainter.DrawText(g, _indicators[i], Rectangle.Round(rect), labelFont, textColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }
        }

        // 系列多边形（先填充后描边，后画的在上层）
        for (var s = 0; s < _series.Count; s++)
        {
            var series = _series[s];
            var color = series.Color ?? ChartPalette.Derive(theme.Color("Primary"), s);
            var points = new List<PointF>();
            for (var i = 0; i < count; i++)
            {
                var value = i < series.Values.Count ? series.Values[i] : 0d;
                var r = radius * (float)(ElMath.Clamp(value, 0d, _max) / _max);
                points.Add(VertexPoint(center, r, count, i));
            }

            using (var fillBrush = new SolidBrush(ElPainter.WithAlpha(color, 55)))
            {
                g.FillPolygon(fillBrush, points.ToArray());
            }

            using var linePen = new Pen(color, ScaleF(2f)) { LineJoin = LineJoin.Round };
            points.Add(points[0]);
            g.DrawLines(linePen, points.ToArray());
        }

        if (legendHeight > 0f)
        {
            DrawLegend(g, theme, new RectangleF(bounds.X, bounds.Bottom - legendHeight, bounds.Width, legendHeight));
        }
    }

    private static PointF[] PolygonPoints(PointF center, float radius, int count)
    {
        var points = new PointF[count];
        for (var i = 0; i < count; i++)
        {
            points[i] = VertexPoint(center, radius, count, i);
        }

        return points;
    }

    private static PointF VertexPoint(PointF center, float radius, int count, int index)
    {
        // 从正上方开始顺时针分布
        var angle = -ElMathF.PI / 2f + 2f * ElMathF.PI * index / count;
        return new PointF(center.X + ElMathF.Cos(angle) * radius, center.Y + ElMathF.Sin(angle) * radius);
    }

    private void DrawLegend(Graphics g, ElWinTheme theme, RectangleF rect)
    {
        var named = _series.Where(s => !string.IsNullOrEmpty(s.Name)).ToList();
        if (named.Count == 0)
        {
            return;
        }

        using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
        var textColor = theme.Color("TextRegular");
        var marker = ScaleF(8f);
        var gap = ScaleF(12f);
        var widths = named.Select(s => marker + gap + TextRenderer.MeasureText(s.Name, font).Width).ToList();
        var total = widths.Sum() + gap * (named.Count - 1);
        var x = rect.X + Math.Max(0f, (rect.Width - total) / 2f);
        var y = rect.Y + (rect.Height - marker) / 2f;
        for (var i = 0; i < named.Count; i++)
        {
            var color = named[i].Color ?? ChartPalette.Derive(theme.Color("Primary"), _series.IndexOf(named[i]));
            using var brush = new SolidBrush(color);
            g.FillRectangle(brush, x, y, marker, marker);
            var textRect = new RectangleF(x + marker + gap * 0.4f, rect.Y, widths[i] - marker - gap * 0.4f, rect.Height);
            ElPainter.DrawText(g, named[i].Name!, Rectangle.Round(textRect), font, textColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            x += widths[i] + gap;
        }
    }
}
