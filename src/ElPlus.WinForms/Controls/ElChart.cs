using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace ElPlus.WinForms;

/// <summary>图表系列类型。</summary>
public enum ElChartSeriesKind
{
    /// <summary>柱状系列。</summary>
    Bar,

    /// <summary>折线系列（带数据点圆标记）。</summary>
    Line,

    /// <summary>面积系列（折线下方半透明填充）。</summary>
    Area,

    /// <summary>散点系列（仅数据点，不连线）。</summary>
    Scatter,
}

/// <summary>
/// 图表数据系列：一个名称 + 一组数值 + 可选覆盖色（未指定时按系列序号取主题派生色板）。
/// </summary>
public class ElChartSeries
{
    /// <summary>初始化数据系列。</summary>
    /// <param name="name">系列名（图例显示）。</param>
    /// <param name="values">与 <see cref="ElChart.Categories"/> 一一对应的数值。</param>
    public ElChartSeries(string? name, IReadOnlyList<double> values)
    {
        Name = name;
        Values = values;
    }

    /// <summary>系列名，图例与提示显示；null 表示匿名系列。</summary>
    public string? Name { get; set; }

    /// <summary>数值序列，长度应与类目数一致，不足的类目按 0 处理。</summary>
    public IReadOnlyList<double> Values { get; set; }

    /// <summary>系列类型，默认柱状。</summary>
    [DefaultValue(ElChartSeriesKind.Bar)]
    public ElChartSeriesKind Kind { get; set; } = ElChartSeriesKind.Bar;

    /// <summary>折线平滑（仅 Line / Area 系列），默认 false。</summary>
    [DefaultValue(false)]
    public bool Smooth { get; set; }

    /// <summary>系列覆盖色；null（默认）走主题派生色板。</summary>
    [Browsable(false)]
    [DefaultValue(null)]
    public Color? Color { get; set; }
}

/// <summary>图表系列集合：增删改时通知宿主重绘。</summary>
public class ElChartSeriesCollection : Collection<ElChartSeries>
{
    private readonly ElChart? _owner;

    /// <summary>初始化集合（内部绑定宿主控件）。</summary>
    public ElChartSeriesCollection(ElChart? owner) => _owner = owner;

    /// <inheritdoc />
    protected override void ClearItems()
    {
        base.ClearItems();
        _owner?.Invalidate();
    }

    /// <inheritdoc />
    protected override void InsertItem(int index, ElChartSeries item)
    {
        base.InsertItem(index, item);
        _owner?.Invalidate();
    }

    /// <inheritdoc />
    protected override void RemoveItem(int index)
    {
        base.RemoveItem(index);
        _owner?.Invalidate();
    }

    /// <inheritdoc />
    protected override void SetItem(int index, ElChartSeries item)
    {
        base.SetItem(index, item);
        _owner?.Invalidate();
    }
}

/// <summary>
/// WinForms 原生自绘直角坐标系图表，对应 Element Plus 生态常用柱状图 / 折线图能力（P4 超集扩围）。
/// 多系列可混排柱状与折线；坐标轴 / 网格 / 文本取主题中性色，系列色走主题主色派生色板，深浅主题切换即时重绘。
/// </summary>
public class ElChart : ElControlBase
{
    private const float TitleHeightDip = 24f;
    private const float LegendHeightDip = 22f;
    private const float AxisLabelHeightDip = 20f;
    private const float YAxisLabelWidthDip = 40f;
    private const float BarGroupGapDip = 8f;
    private const float BarInnerGapRatio = 0.25f;
    private const float PointRadiusDip = 2.5f;
    private const float ScatterRadiusDip = 3.5f;

    private IReadOnlyList<string> _categories = Array.Empty<string>();
    private string? _title;
    private bool _showLegend = true;
    private bool _showGrid = true;
    private double? _yAxisMin;
    private double? _yAxisMax;
    private bool _stacked;
    private bool _showTooltip = true;
    private int _hoverIndex = -1;
    private int _tooltipY;
    private ElChartSeriesCollection _series;

    // 拾取上下文：最近一次渲染的绘图区与量程，供鼠标命中测试使用
    private RectangleF _pickPlot;
    private double _pickAxisMin;
    private double _pickAxisMax;

    /// <summary>初始化图表。默认尺寸 360×240 DIP。</summary>
    public ElChart()
    {
        TabStop = false;
        Size = new Size(ScaleDip(360), ScaleDip(240));
        _series = new ElChartSeriesCollection(this);
        DoubleBuffered = true;
    }

    /// <summary>X 轴类目文本（与各系列 <see cref="ElChartSeries.Values"/> 一一对应）。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<string> Categories
    {
        get => _categories;
        set
        {
            _categories = value ?? Array.Empty<string>();
            Invalidate();
        }
    }

    /// <summary>数据系列集合；对集合的增删改会自动重绘（修改系列属性后请调用 Invalidate 方法重绘）。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public ElChartSeriesCollection Series
    {
        get => _series;
        set
        {
            _series = value ?? new ElChartSeriesCollection(this);
            Invalidate();
        }
    }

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

    /// <summary>是否显示图例（存在多个具名系列时才有意义），默认 true。</summary>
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

    /// <summary>是否显示水平网格线，默认 true。</summary>
    [DefaultValue(true)]
    public bool ShowGrid
    {
        get => _showGrid;
        set
        {
            _showGrid = value;
            Invalidate();
        }
    }

    /// <summary>Y 轴下界；null（默认）自动按数据取整。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double? YAxisMin
    {
        get => _yAxisMin;
        set
        {
            _yAxisMin = value;
            Invalidate();
        }
    }

    /// <summary>Y 轴上界；null（默认）自动按数据取整。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double? YAxisMax
    {
        get => _yAxisMax;
        set
        {
            _yAxisMax = value;
            Invalidate();
        }
    }

    /// <summary>柱状系列是否堆叠（同一类目的柱子纵向累加），默认 false。</summary>
    [DefaultValue(false)]
    public bool Stacked
    {
        get => _stacked;
        set
        {
            _stacked = value;
            Invalidate();
        }
    }

    /// <summary>鼠标悬停在绘图区时是否显示数值提示并高亮对应类目，默认 true。</summary>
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

    /// <summary>当前悬停的类目索引；-1 表示无悬停（只读，随鼠标移动更新）。</summary>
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
            var titleRect = new RectangleF(bounds.X, top, bounds.Width, ScaleF(TitleHeightDip));
            ElPainter.DrawText(g, _title!, Rectangle.Round(titleRect), titleFont, theme.Color("TextPrimary"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            top += ScaleF(TitleHeightDip);
        }

        var legendCount = _showLegend ? _series.Count(s => !string.IsNullOrEmpty(s.Name)) : 0;
        var legendHeight = legendCount > 1 ? ScaleF(LegendHeightDip) : 0f;
        var plotTop = top + legendHeight;
        var labelHeight = ScaleF(AxisLabelHeightDip);
        var plotRect = new RectangleF(
            bounds.X + ScaleF(YAxisLabelWidthDip),
            plotTop,
            Math.Max(10f, bounds.Width - ScaleF(YAxisLabelWidthDip) - ScaleF(4f)),
            Math.Max(10f, bounds.Bottom - labelHeight - plotTop));

        var (axisMin, axisMax) = ComputeAxisRange();
        _pickPlot = plotRect;
        _pickAxisMin = axisMin;
        _pickAxisMax = axisMax;
        DrawGrid(g, theme, plotRect, axisMin, axisMax);
        DrawCategories(g, theme, plotRect, _hoverIndex);
        DrawSeries(g, theme, plotRect, axisMin, axisMax);
        DrawYAxisLabels(g, theme, plotRect, axisMin, axisMax);
        if (legendHeight > 0f)
        {
            DrawLegend(g, theme, new RectangleF(bounds.X, top, bounds.Width, legendHeight));
        }

        if (_hoverIndex >= 0)
        {
            DrawHoverMarker(g, theme, plotRect, index: _hoverIndex);
            if (_showTooltip)
            {
                DrawTooltip(g, theme, bounds, plotRect, index: _hoverIndex);
            }
        }
    }

    private (double Min, double Max) ComputeAxisRange()
    {
        double dataMax = 0d, dataMin = 0d;
        foreach (var s in _series)
        {
            foreach (var v in s.Values)
            {
                dataMax = Math.Max(dataMax, v);
                dataMin = Math.Min(dataMin, v);
            }
        }

        if (_stacked)
        {
            dataMax = 0d;
            var count = _categories.Count;
            for (var i = 0; i < count; i++)
            {
                double sum = 0d;
                foreach (var s in _series)
                {
                    if (s.Kind == ElChartSeriesKind.Bar && i < s.Values.Count)
                    {
                        sum += s.Values[i];
                    }
                }

                dataMax = Math.Max(dataMax, sum);
            }
        }

        var min = _yAxisMin ?? Math.Min(0d, dataMin);
        var max = _yAxisMax ?? dataMax;
        if (max <= min)
        {
            max = min + 1d;
        }

        return (min, max);
    }

    private double[] ComputeTicks(double min, double max)
    {
        const int targetTicks = 5;
        var span = max - min;
        var step = Math.Pow(10, Math.Floor(Math.Log10(span / targetTicks)));
        foreach (var factor in new[] { 1d, 2d, 5d, 10d })
        {
            if (span / (step * factor) <= targetTicks)
            {
                step *= factor;
                break;
            }
        }

        var start = Math.Floor(min / step) * step;
        var ticks = new List<double>();
        for (var v = start; v <= max + step * 0.001; v += step)
        {
            ticks.Add(Math.Round(v, 10));
        }

        return ticks.ToArray();
    }

    private void DrawGrid(Graphics g, ElWinTheme theme, RectangleF plot, double axisMin, double axisMax)
    {
        var ticks = ComputeTicks(axisMin, axisMax);
        var axisColor = theme.Color("Border");
        var gridColor = theme.Color("Fill");
        using var axisPen = new Pen(axisColor);
        using var gridPen = new Pen(gridColor);
        g.DrawLine(axisPen, plot.Left, plot.Bottom, plot.Right, plot.Bottom);
        g.DrawLine(axisPen, plot.Left, plot.Top, plot.Left, plot.Bottom);
        if (!_showGrid)
        {
            return;
        }

        foreach (var tick in ticks)
        {
            var y = plot.Bottom - (float)((tick - axisMin) / (axisMax - axisMin) * plot.Height);
            if (y < plot.Top - 0.5f || y > plot.Bottom + 0.5f)
            {
                continue;
            }

            g.DrawLine(gridPen, plot.Left, y, plot.Right, y);
        }
    }

    private void DrawYAxisLabels(Graphics g, ElWinTheme theme, RectangleF plot, double axisMin, double axisMax)
    {
        var font = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        var textColor = theme.Color("TextSecondary");
        foreach (var tick in ComputeTicks(axisMin, axisMax))
        {
            var y = plot.Bottom - (float)((tick - axisMin) / (axisMax - axisMin) * plot.Height);
            if (y < plot.Top - 0.5f || y > plot.Bottom + 0.5f)
            {
                continue;
            }

            var text = Math.Abs(tick) >= 10000 ? (tick / 10000d).ToString("0.#") + "w" : tick.ToString("0.#");
            var rect = new RectangleF(plot.Left - ScaleF(YAxisLabelWidthDip), y - ScaleF(8f), ScaleF(YAxisLabelWidthDip - 6f), ScaleF(16f));
            ElPainter.DrawText(g, text, Rectangle.Round(rect), font, textColor,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    private void DrawCategories(Graphics g, ElWinTheme theme, RectangleF plot, int highlightIndex)
    {
        if (_categories.Count == 0)
        {
            return;
        }

        var font = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        var slot = plot.Width / _categories.Count;
        for (var i = 0; i < _categories.Count; i++)
        {
            var rect = new RectangleF(plot.Left + i * slot, plot.Bottom + ScaleF(2f), slot, ScaleF(AxisLabelHeightDip - 2f));
            var style = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
            if (i == highlightIndex)
            {
                var highlightFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Bold, DpiScale);
                ElPainter.DrawText(g, _categories[i], Rectangle.Round(rect), highlightFont, theme.Color("TextPrimary"), style);
            }
            else
            {
                ElPainter.DrawText(g, _categories[i], Rectangle.Round(rect), font, theme.Color("TextSecondary"), style);
            }
        }
    }

    /// <summary>鼠标命中测试：按 X 定位类目索引，位置在绘图区外返回 -1（internal 供同程序集测试与交互复用）。</summary>
    internal int HitTestCategoryIndex(int mouseX, int mouseY)
    {
        var count = _categories.Count;
        if (count == 0 || _pickPlot.Width <= 0f || mouseX < _pickPlot.Left || mouseX > _pickPlot.Right || mouseY < _pickPlot.Top || mouseY > _pickPlot.Bottom)
        {
            return -1;
        }

        var index = (int)((mouseX - _pickPlot.Left) / (_pickPlot.Width / count));
        return index >= 0 && index < count ? index : -1;
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        UpdateHover(HitTestCategoryIndex(e.X, e.Y), e.Y);
    }

    /// <summary>更新悬停类目与提示 Y 坐标（鼠标移动与测试共用同一入口）。</summary>
    internal void UpdateHover(int index, int mouseY)
    {
        if (index != _hoverIndex)
        {
            _hoverIndex = index;
            Invalidate();
        }

        _tooltipY = mouseY;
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

    private void DrawHoverMarker(Graphics g, ElWinTheme theme, RectangleF plot, int index)
    {
        // 悬停类目纵向虚线参考线
        var count = Math.Max(1, _categories.Count);
        var slot = plot.Width / count;
        var x = plot.Left + slot * (index + 0.5f);
        using var guidePen = new Pen(theme.Color("Border")) { DashStyle = DashStyle.Dash };
        g.DrawLine(guidePen, x, plot.Top, x, plot.Bottom);
    }

    private void DrawTooltip(Graphics g, ElWinTheme theme, RectangleF bounds, RectangleF plot, int index)
    {
        var category = index < _categories.Count ? _categories[index] : string.Empty;
        var lines = new List<(string Text, Color Marker, bool HasMarker)>();
        if (category.Length > 0)
        {
            lines.Add((category, Color.Empty, false));
        }

        foreach (var series in _series)
        {
            var value = index < series.Values.Count ? series.Values[index] : 0d;
            lines.Add(($"{series.Name ?? ElWinLocale.Current.ChartSeriesText}：{value.ToString("0.#")}", series.Color ?? SeriesColor(theme, _series.IndexOf(series)), true));
        }

        var font = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
        var marker = ScaleF(8f);
        var rowHeight = ScaleF(18f);
        float width = 0f;
        foreach (var line in lines)
        {
            width = Math.Max(width, TextRenderer.MeasureText(line.Text, font).Width + (line.HasMarker ? marker + ScaleF(6f) : 0f));
        }

        width += ScaleF(16f);
        var height = lines.Count * rowHeight + ScaleF(8f);
        var count = Math.Max(1, _categories.Count);
        var anchorX = plot.Left + plot.Width / count * (index + 0.5f);
        var x = anchorX + ScaleF(10f);
        if (x + width > bounds.Right)
        {
            x = anchorX - ScaleF(10f) - width;
        }

        var y = ElMath.Clamp((float)_tooltipY, bounds.Top, Math.Max(bounds.Top, bounds.Bottom - height));
        var rect = new RectangleF(x, y, width, height);
        ElPainter.FillRounded(g, rect, ScaleF(4f), theme.Color("BgOverlay"));
        ElPainter.DrawRounded(g, rect, ScaleF(4f), theme.Color("Border"), 1f);

        var ty = y + ScaleF(4f);
        foreach (var line in lines)
        {
            var textX = x + ScaleF(8f);
            if (line.HasMarker)
            {
                using var markerBrush = new SolidBrush(line.Marker);
                g.FillRectangle(markerBrush, textX, ty + (rowHeight - marker) / 2f, marker, marker);
                textX += marker + ScaleF(6f);
            }

            var textRect = new RectangleF(textX, ty, width - (textX - x) - ScaleF(8f), rowHeight);
            ElPainter.DrawText(g, line.Text, Rectangle.Round(textRect), font, theme.Color("TextRegular"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            ty += rowHeight;
        }
    }

    private Color SeriesColor(ElWinTheme theme, int index)
    {
        var baseColor = theme.Color("Primary");
        return index == 0 ? baseColor : ChartPalette.Derive(baseColor, index);
    }

    private void DrawSeries(Graphics g, ElWinTheme theme, RectangleF plot, double axisMin, double axisMax)
    {
        var count = Math.Max(1, _categories.Count);
        var slot = plot.Width / count;
        var areas = _series.Where(s => s.Kind == ElChartSeriesKind.Area).ToList();
        var bars = _series.Where(s => s.Kind == ElChartSeriesKind.Bar).ToList();
        var lines = _series.Where(s => s.Kind == ElChartSeriesKind.Line).ToList();
        var scatters = _series.Where(s => s.Kind == ElChartSeriesKind.Scatter).ToList();

        foreach (var series in areas)
        {
            DrawAreaSeries(g, theme, plot, series, slot, axisMin, axisMax);
        }

        var barIndex = 0;
        foreach (var series in bars)
        {
            DrawBarSeries(g, theme, plot, series, barIndex++, bars.Count, slot, axisMin, axisMax);
        }

        foreach (var series in lines)
        {
            DrawLineSeries(g, theme, plot, series, slot, axisMin, axisMax);
        }

        foreach (var series in scatters)
        {
            DrawScatterSeries(g, theme, plot, series, slot, axisMin, axisMax);
        }
    }

    private void DrawBarSeries(Graphics g, ElWinTheme theme, RectangleF plot, ElChartSeries series, int barIndex, int barCount, float slot, double axisMin, double axisMax)
    {
        var color = series.Color ?? SeriesColor(theme, _series.IndexOf(series));
        using var brush = new SolidBrush(color);
        var zeroY = plot.Bottom - (float)((0d - axisMin) / (axisMax - axisMin) * plot.Height);
        zeroY = ElMath.Clamp(zeroY, plot.Top, plot.Bottom);
        var count = Math.Max(1, _categories.Count);

        if (_stacked)
        {
            // 堆叠：同一类目之下先累计此前柱状系列的值，再画本系列的增量段
            var barWidth = slot * (1f - BarInnerGapRatio * 2f);
            var selfIndex = _series.IndexOf(series);
            for (var i = 0; i < count; i++)
            {
                double sum = 0d;
                for (var s = 0; s < selfIndex; s++)
                {
                    if (_series[s].Kind == ElChartSeriesKind.Bar && i < _series[s].Values.Count)
                    {
                        sum += _series[s].Values[i];
                    }
                }

                var value = i < series.Values.Count ? series.Values[i] : 0d;
                var y1 = plot.Bottom - (float)((sum - axisMin) / (axisMax - axisMin) * plot.Height);
                var y2 = plot.Bottom - (float)((sum + value - axisMin) / (axisMax - axisMin) * plot.Height);
                var rect = new RectangleF(
                    plot.Left + i * slot + (slot - barWidth) / 2f,
                    Math.Min(y1, y2),
                    barWidth,
                    Math.Abs(y1 - y2));
                if (rect.Height > 0.5f)
                {
                    ElPainter.FillRounded(g, rect, Math.Min(2f, rect.Width / 2f), color);
                }
            }

            return;
        }

        var groupWidth = slot * (1f - BarInnerGapRatio * 2f) - (barCount - 1) * ScaleF(2f);
        var width = Math.Max(2f, groupWidth / barCount);
        var groupOffset = (slot - (width * barCount + (barCount - 1) * ScaleF(2f))) / 2f;
        for (var i = 0; i < count; i++)
        {
            var value = i < series.Values.Count ? series.Values[i] : 0d;
            var y = plot.Bottom - (float)((value - axisMin) / (axisMax - axisMin) * plot.Height);
            y = ElMath.Clamp(y, plot.Top, plot.Bottom);
            var x = plot.Left + i * slot + groupOffset + barIndex * (width + ScaleF(2f));
            var top = Math.Min(y, zeroY);
            var rect = new RectangleF(x, top, width, Math.Abs(zeroY - y));
            if (rect.Height > 0.5f)
            {
                ElPainter.FillRounded(g, rect, Math.Min(2f, width / 2f), color);
            }
        }
    }

    private List<PointF> ComputeSeriesPoints(RectangleF plot, ElChartSeries series, float slot, double axisMin, double axisMax)
    {
        var count = Math.Max(1, _categories.Count);
        var points = new List<PointF>();
        for (var i = 0; i < count; i++)
        {
            var value = i < series.Values.Count ? series.Values[i] : 0d;
            var x = plot.Left + slot * (i + 0.5f);
            var y = plot.Bottom - (float)((value - axisMin) / (axisMax - axisMin) * plot.Height);
            points.Add(new PointF(x, ElMath.Clamp(y, plot.Top, plot.Bottom)));
        }

        return points;
    }

    private void DrawAreaSeries(Graphics g, ElWinTheme theme, RectangleF plot, ElChartSeries series, float slot, double axisMin, double axisMax)
    {
        var color = series.Color ?? SeriesColor(theme, _series.IndexOf(series));
        var points = ComputeSeriesPoints(plot, series, slot, axisMin, axisMax);
        if (points.Count < 2)
        {
            return;
        }

        var polygon = new List<PointF>(points) { new(points[^1].X, plot.Bottom), new(points[0].X, plot.Bottom) };
        using (var fillBrush = new SolidBrush(ElPainter.WithAlpha(color, 60)))
        {
            g.FillPolygon(fillBrush, polygon.ToArray());
        }

        using var linePen = new Pen(color, ScaleF(2f)) { LineJoin = LineJoin.Round };
        if (series.Smooth && points.Count > 2)
        {
            using var path = new GraphicsPath();
            path.AddCurve(points.ToArray(), 0.5f);
            g.DrawPath(linePen, path);
        }
        else
        {
            g.DrawLines(linePen, points.ToArray());
        }

        var radius = ScaleF(PointRadiusDip);
        using var pointBrush = new SolidBrush(color);
        foreach (var p in points)
        {
            g.FillEllipse(pointBrush, p.X - radius, p.Y - radius, radius * 2f, radius * 2f);
        }
    }

    private void DrawScatterSeries(Graphics g, ElWinTheme theme, RectangleF plot, ElChartSeries series, float slot, double axisMin, double axisMax)
    {
        var color = series.Color ?? SeriesColor(theme, _series.IndexOf(series));
        var radius = ScaleF(ScatterRadiusDip);
        using var brush = new SolidBrush(color);
        foreach (var p in ComputeSeriesPoints(plot, series, slot, axisMin, axisMax))
        {
            g.FillEllipse(brush, p.X - radius, p.Y - radius, radius * 2f, radius * 2f);
        }
    }

    private void DrawLineSeries(Graphics g, ElWinTheme theme, RectangleF plot, ElChartSeries series, float slot, double axisMin, double axisMax)
    {
        var color = series.Color ?? SeriesColor(theme, _series.IndexOf(series));
        var points = ComputeSeriesPoints(plot, series, slot, axisMin, axisMax);
        if (points.Count == 0)
        {
            return;
        }

        using var pen = new Pen(color, ScaleF(2f)) { LineJoin = LineJoin.Round };
        if (series.Smooth && points.Count > 2)
        {
            using var path = new GraphicsPath();
            path.AddCurve(points.ToArray(), 0.5f);
            g.DrawPath(pen, path);
        }
        else
        {
            g.DrawLines(pen, points.ToArray());
        }

        var radius = ScaleF(PointRadiusDip);
        using var pointBrush = new SolidBrush(color);
        foreach (var p in points)
        {
            g.FillEllipse(pointBrush, p.X - radius, p.Y - radius, radius * 2f, radius * 2f);
        }
    }

    private void DrawLegend(Graphics g, ElWinTheme theme, RectangleF rect)
    {
        var named = _series.Where(s => !string.IsNullOrEmpty(s.Name)).ToList();
        if (named.Count == 0)
        {
            return;
        }

        var font = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
        var textColor = theme.Color("TextRegular");
        var marker = ScaleF(8f);
        var gap = ScaleF(12f);
        // 图例整体水平居中
        var widths = named.Select(s => marker + gap + TextRenderer.MeasureText(s.Name, font).Width).ToList();
        var total = widths.Sum() + gap * (named.Count - 1);
        var x = rect.X + Math.Max(0f, (rect.Width - total) / 2f);
        var y = rect.Y + (rect.Height - marker) / 2f;
        for (var i = 0; i < named.Count; i++)
        {
            var color = named[i].Color ?? SeriesColor(theme, _series.IndexOf(named[i]));
            using var brush = new SolidBrush(color);
            g.FillRectangle(brush, x, y, marker, marker);
            var textRect = new RectangleF(x + marker + gap * 0.4f, rect.Y, widths[i] - marker - gap * 0.4f, rect.Height);
            ElPainter.DrawText(g, named[i].Name!, Rectangle.Round(textRect), font, textColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            x += widths[i] + gap;
        }
    }
}
