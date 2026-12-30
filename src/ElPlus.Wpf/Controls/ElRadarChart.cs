using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ElPlus;

/// <summary>雷达图数据系列：一个名称 + 各维度的数值（按 <see cref="ElRadarChart.Max"/> 归一化）。</summary>
public class ElRadarSeries
{
    /// <summary>初始化空系列（用于 XAML / 数据绑定）。</summary>
    public ElRadarSeries()
    {
    }

    /// <summary>初始化雷达系列。</summary>
    /// <param name="name">系列名（图例显示）。</param>
    /// <param name="values">与 <see cref="ElRadarChart.Indicators"/> 一一对应的数值。</param>
    public ElRadarSeries(string? name, IEnumerable<double> values)
    {
        Name = name;
        Values = values?.ToArray() ?? Array.Empty<double>();
    }

    /// <summary>系列名，图例显示；null 表示匿名系列。</summary>
    public string? Name { get; set; }

    /// <summary>各维度数值，长度应与指标数一致，超出 0–<see cref="ElRadarChart.Max"/> 的值渲染时钳制。</summary>
    public IReadOnlyList<double> Values { get; set; } = Array.Empty<double>();

    /// <summary>系列覆盖画刷；null（默认）走主题主色派生色板。</summary>
    public Brush? Color { get; set; }
}

/// <summary>
/// 雷达图：N 维指标轴 + 多系列填充多边形。网格与维度文本取主题中性色，系列色由主题主色派生。
/// <para>用法：设置 <see cref="Indicators"/> 并在 <see cref="Series"/> 中添加系列；修改后调用 <see cref="UIElement.InvalidateVisual"/>。</para>
/// </summary>
public class ElRadarChart : Control
{
    static ElRadarChart()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElRadarChart), new FrameworkPropertyMetadata(typeof(ElRadarChart)));
    }

    /// <summary>初始化雷达图，并监听系列集合变化与主题切换。</summary>
    public ElRadarChart()
    {
        Series = new ObservableCollection<ElRadarSeries>();
        Series.CollectionChanged += OnSeriesChanged;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>数据系列集合；增删会自动重绘（修改系列属性后请调用 <see cref="UIElement.InvalidateVisual"/>）。</summary>
    public ObservableCollection<ElRadarSeries> Series { get; }

    /// <summary>维度指标名（按顺序均匀分布在圆周上），默认空集合。</summary>
    public static readonly DependencyProperty IndicatorsProperty = DependencyProperty.Register(
        nameof(Indicators),
        typeof(IReadOnlyList<string>),
        typeof(ElRadarChart),
        new FrameworkPropertyMetadata(Array.Empty<string>(), FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>图表标题；null（默认）不显示标题区。</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title),
        typeof(string),
        typeof(ElRadarChart),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>是否显示图例，默认 true。</summary>
    public static readonly DependencyProperty ShowLegendProperty = DependencyProperty.Register(
        nameof(ShowLegend),
        typeof(bool),
        typeof(ElRadarChart),
        new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>各维度量程上限（必须大于 0），默认 100。</summary>
    public static readonly DependencyProperty MaxProperty = DependencyProperty.Register(
        nameof(Max),
        typeof(double),
        typeof(ElRadarChart),
        new FrameworkPropertyMetadata(
            100d,
            FrameworkPropertyMetadataOptions.AffectsRender,
            null,
            (d, value) => Math.Max(1d, (double)value)));

    /// <summary>维度指标名。</summary>
    public IReadOnlyList<string> Indicators
    {
        get => (IReadOnlyList<string>?)GetValue(IndicatorsProperty) ?? Array.Empty<string>();
        set => SetValue(IndicatorsProperty, value ?? Array.Empty<string>());
    }

    /// <summary>图表标题。</summary>
    public string? Title
    {
        get => (string?)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>是否显示图例。</summary>
    public bool ShowLegend
    {
        get => (bool)GetValue(ShowLegendProperty);
        set => SetValue(ShowLegendProperty, value);
    }

    /// <summary>各维度量程上限（最小 1，小于 1 的值会被钳制）。</summary>
    public double Max
    {
        get => (double)GetValue(MaxProperty);
        set => SetValue(MaxProperty, value);
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        var bounds = new Rect(0d, 0d, ActualWidth, ActualHeight);
        if (bounds.Width <= 0d || bounds.Height <= 0d)
        {
            return;
        }

        ElChartPaint.DrawSurface(this, drawingContext, bounds);
        var content = GetContentBounds();
        if (content.Width <= 0d || content.Height <= 0d)
        {
            return;
        }

        DrawChart(drawingContext, content);
    }

    private void OnSeriesChanged(object? sender, NotifyCollectionChangedEventArgs e) => InvalidateVisual();

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ElTheme.Changed -= OnThemeChanged;
        ElTheme.Changed += OnThemeChanged;
        InvalidateVisual();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e) => ElTheme.Changed -= OnThemeChanged;

    private void OnThemeChanged(object? sender, EventArgs e)
    {
        ElChartPaint.InvalidateCache(this);
        InvalidateVisual();
    }

    private Rect GetContentBounds()
    {
        var bounds = new Rect(0d, 0d, ActualWidth, ActualHeight);
        var padding = ElChartPaint.TokenThickness(this, "ElChartPadding", new Thickness(8));
        return ElChartPaint.Deflate(bounds, padding);
    }

    private void DrawChart(DrawingContext dc, Rect content)
    {
        var top = content.Top;
        if (!string.IsNullOrEmpty(Title))
        {
            var titleHeight = ElChartPaint.TokenDouble(this, "ElChartTitleHeight", 24d);
            var titleFontSize = ElChartPaint.TokenDouble(this, "ElChartTitleFontSize", 18d);
            var titleWeight = ElChartPaint.TokenFontWeight(this, "ElChartTitleFontWeight", FontWeights.SemiBold);
            var title = ElChartPaint.CreateText(this, Title, titleFontSize, Foreground, titleWeight);
            ElChartPaint.DrawText(dc, title, new Rect(content.Left, top, content.Width, titleHeight), TextAlignment.Center);
            top += titleHeight;
        }

        var legendHeight = ShowLegend && Series.Count > 0 ? ElChartPaint.TokenDouble(this, "ElChartLegendHeight", 22d) : 0d;
        var areaTop = top;
        var areaHeight = content.Bottom - legendHeight - areaTop;
        var labelReserve = ElChartPaint.TokenDouble(this, "ElChartRadarLabelReserve", 26d);
        var radius = Math.Min(content.Width, areaHeight) / 2d - labelReserve;
        if (Indicators.Count < 3 || radius < 8d)
        {
            return;
        }

        var count = Indicators.Count;
        var center = new Point(content.Left + content.Width / 2d, areaTop + areaHeight / 2d);
        var gridBrush = ElChartPaint.Brush(this, "ElBrushFill");
        var axisBrush = ElChartPaint.Brush(this, "ElBrushBorder");
        var textBrush = ElChartPaint.Brush(this, "ElBrushTextSecondary");
        var gridStroke = ElChartPaint.TokenDouble(this, "ElChartGridStroke", 1d);
        var axisStroke = ElChartPaint.TokenDouble(this, "ElChartAxisStroke", 1d);
        var gridPen = ElChartPaint.GetPen(this, gridBrush, gridStroke);
        var axisPen = ElChartPaint.GetPen(this, axisBrush, axisStroke);

        // 网格环（同心多边形）与轴线
        var ringCount = Math.Max(1, (int)Math.Round(ElChartPaint.TokenDouble(this, "ElChartRadarRingCount", 4d)));
        for (var ring = 1; ring <= ringCount; ring++)
        {
            if (gridPen == null)
            {
                break;
            }

            var ringRadius = radius * ring / ringCount;
            var points = PolygonPoints(center, ringRadius, count);
            dc.DrawGeometry(null, gridPen, ElChartPaint.BuildPolygonGeometry(points));
        }

        if (axisPen != null)
        {
            for (var i = 0; i < count; i++)
            {
                dc.DrawLine(axisPen, center, VertexPoint(center, radius, count, i));
            }
        }

        // 维度文本
        var labelFontSize = ElChartPaint.TokenDouble(this, "ElChartLabelFontSize", 12d);
        var labelOffset = ElChartPaint.TokenDouble(this, "ElChartRadarLabelOffset", 12d);
        var labelWidth = ElChartPaint.TokenDouble(this, "ElChartRadarLabelWidth", 100d);
        var labelHeight = ElChartPaint.TokenDouble(this, "ElChartRadarLabelHeight", 18d);
        for (var i = 0; i < count; i++)
        {
            var labelCenter = VertexPoint(center, radius + labelOffset, count, i);
            var text = ElChartPaint.CreateText(this, Indicators[i], labelFontSize, textBrush, FontWeights.Normal);
            var rect = new Rect(
                labelCenter.X - labelWidth / 2d,
                labelCenter.Y - labelHeight / 2d,
                labelWidth,
                labelHeight);
            ElChartPaint.DrawText(dc, text, rect, TextAlignment.Center);
        }

        // 系列多边形（先填充后描边，后画的在上层）
        var fillOpacity = ElChartPaint.TokenDouble(this, "ElChartRadarFillOpacity", 0.22d);
        var stroke = ElChartPaint.TokenDouble(this, "ElChartRadarStroke", 2d);
        var max = Max;
        for (var s = 0; s < Series.Count; s++)
        {
            var series = Series[s];
            var color = ElChartPaint.SeriesBrush(this, s, series.Color);
            var points = new List<Point>(count);
            for (var i = 0; i < count; i++)
            {
                var value = i < series.Values.Count ? series.Values[i] : 0d;
                var valueRadius = radius * (float)(Math.Clamp(value, 0d, max) / max);
                points.Add(VertexPoint(center, valueRadius, count, i));
            }

            var geometry = ElChartPaint.BuildPolygonGeometry(points);
            dc.PushOpacity(fillOpacity);
            dc.DrawGeometry(color, null, geometry);
            dc.Pop();
            if (stroke > 0d)
            {
                dc.DrawGeometry(null, ElChartPaint.GetPen(this, color, stroke), geometry);
            }
        }

        if (legendHeight > 0d)
        {
            var legendRect = new Rect(content.Left, content.Bottom - legendHeight, content.Width, legendHeight);
            var entries = new List<(string Text, Brush Brush)>();
            for (var s = 0; s < Series.Count; s++)
            {
                if (!string.IsNullOrEmpty(Series[s].Name))
                {
                    entries.Add((Series[s].Name!, ElChartPaint.SeriesBrush(this, s, Series[s].Color)));
                }
            }

            ElChartPaint.DrawLegend(this, dc, legendRect, entries, circleMarker: false);
        }
    }

    private static Point[] PolygonPoints(Point center, double radius, int count)
    {
        var points = new Point[count];
        for (var i = 0; i < count; i++)
        {
            points[i] = VertexPoint(center, radius, count, i);
        }

        return points;
    }

    private static Point VertexPoint(Point center, double radius, int count, int index)
    {
        // 从正上方开始顺时针分布
        var angle = -Math.PI / 2d + 2d * Math.PI * index / count;
        return new Point(center.X + Math.Cos(angle) * radius, center.Y + Math.Sin(angle) * radius);
    }
}
