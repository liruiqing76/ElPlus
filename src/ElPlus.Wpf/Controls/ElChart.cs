using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ElPlus;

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
/// 图表数据系列：一个名称 + 一组数值 + 可选覆盖画刷（未指定时按系列序号取主题派生色板）。
/// </summary>
public class ElChartSeries
{
    /// <summary>初始化空系列（用于 XAML / 数据绑定）。</summary>
    public ElChartSeries()
    {
    }

    /// <summary>初始化数据系列。</summary>
    /// <param name="name">系列名（图例显示）。</param>
    /// <param name="values">与 <see cref="ElChart.Categories"/> 一一对应的数值。</param>
    public ElChartSeries(string? name, IEnumerable<double> values)
    {
        Name = name;
        Values = values?.ToArray() ?? Array.Empty<double>();
    }

    /// <summary>系列名，图例与提示显示；null 表示匿名系列。</summary>
    public string? Name { get; set; }

    /// <summary>数值序列，长度应与类目数一致，不足的类目按 0 处理。</summary>
    public IReadOnlyList<double> Values { get; set; } = Array.Empty<double>();

    /// <summary>系列类型，默认 <see cref="ElChartSeriesKind.Bar"/>。</summary>
    public ElChartSeriesKind Kind { get; set; } = ElChartSeriesKind.Bar;

    /// <summary>折线平滑（仅 Line / Area 系列），默认 false。</summary>
    public bool Smooth { get; set; }

    /// <summary>系列覆盖画刷；null（默认）走主题主色派生色板。</summary>
    public Brush? Color { get; set; }
}

/// <summary>
/// 直角坐标系图表：柱状 / 折线 / 面积 / 散点可混排，支持堆叠、图例、悬停提示。
/// <para>
/// 用法：<c>&lt;el:ElChart Categories="{Binding Categories}"&gt;</c> 并通过 <see cref="Series"/> 添加系列，
/// 或直接设置 <see cref="Categories"/> 与 <see cref="Series"/>。系列色默认由当前主题主色派生，
/// 深浅主题切换时控件会随令牌自动重绘。
/// </para>
/// </summary>
public class ElChart : Control
{
    private int _hoverIndex = -1;
    private double _tooltipY;

    static ElChart()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElChart), new FrameworkPropertyMetadata(typeof(ElChart)));
    }

    /// <summary>初始化图表，并监听系列集合变化与主题切换。</summary>
    public ElChart()
    {
        Series = new ObservableCollection<ElChartSeries>();
        Series.CollectionChanged += OnSeriesChanged;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>数据系列集合；增删会自动重绘（修改系列属性后请调用 <see cref="UIElement.InvalidateVisual"/>）。</summary>
    public ObservableCollection<ElChartSeries> Series { get; }

    /// <summary>X 轴类目文本（与各系列 <see cref="ElChartSeries.Values"/> 一一对应），默认空集合。</summary>
    public static readonly DependencyProperty CategoriesProperty = DependencyProperty.Register(
        nameof(Categories),
        typeof(IReadOnlyList<string>),
        typeof(ElChart),
        new FrameworkPropertyMetadata(Array.Empty<string>(), FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>图表标题；null（默认）不显示标题区。</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title),
        typeof(string),
        typeof(ElChart),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>是否显示图例（存在多个具名系列时才有意义），默认 true。</summary>
    public static readonly DependencyProperty ShowLegendProperty = DependencyProperty.Register(
        nameof(ShowLegend),
        typeof(bool),
        typeof(ElChart),
        new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>是否显示水平网格线，默认 true。</summary>
    public static readonly DependencyProperty ShowGridProperty = DependencyProperty.Register(
        nameof(ShowGrid),
        typeof(bool),
        typeof(ElChart),
        new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Y 轴下界；null（默认）自动按数据取整。</summary>
    public static readonly DependencyProperty YAxisMinProperty = DependencyProperty.Register(
        nameof(YAxisMin),
        typeof(double?),
        typeof(ElChart),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Y 轴上界；null（默认）自动按数据取整。</summary>
    public static readonly DependencyProperty YAxisMaxProperty = DependencyProperty.Register(
        nameof(YAxisMax),
        typeof(double?),
        typeof(ElChart),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>柱状系列是否堆叠（同一类目的柱子纵向累加），默认 false。</summary>
    public static readonly DependencyProperty StackedProperty = DependencyProperty.Register(
        nameof(Stacked),
        typeof(bool),
        typeof(ElChart),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>鼠标悬停在绘图区时是否显示数值提示并高亮对应类目，默认 true。</summary>
    public static readonly DependencyProperty ShowTooltipProperty = DependencyProperty.Register(
        nameof(ShowTooltip),
        typeof(bool),
        typeof(ElChart),
        new FrameworkPropertyMetadata(true, OnShowTooltipChanged));

    /// <summary>X 轴类目文本。</summary>
    public IReadOnlyList<string> Categories
    {
        get => (IReadOnlyList<string>?)GetValue(CategoriesProperty) ?? Array.Empty<string>();
        set => SetValue(CategoriesProperty, value ?? Array.Empty<string>());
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

    /// <summary>是否显示水平网格线。</summary>
    public bool ShowGrid
    {
        get => (bool)GetValue(ShowGridProperty);
        set => SetValue(ShowGridProperty, value);
    }

    /// <summary>Y 轴下界。</summary>
    public double? YAxisMin
    {
        get => (double?)GetValue(YAxisMinProperty);
        set => SetValue(YAxisMinProperty, value);
    }

    /// <summary>Y 轴上界。</summary>
    public double? YAxisMax
    {
        get => (double?)GetValue(YAxisMaxProperty);
        set => SetValue(YAxisMaxProperty, value);
    }

    /// <summary>柱状系列是否堆叠。</summary>
    public bool Stacked
    {
        get => (bool)GetValue(StackedProperty);
        set => SetValue(StackedProperty, value);
    }

    /// <summary>是否显示悬停提示。</summary>
    public bool ShowTooltip
    {
        get => (bool)GetValue(ShowTooltipProperty);
        set => SetValue(ShowTooltipProperty, value);
    }

    /// <summary>当前悬停的类目索引；-1 表示无悬停（只读，随鼠标移动更新）。</summary>
    public int HoverIndex => _hoverIndex;

    /// <summary>鼠标命中测试：按 X 定位类目索引，位置在绘图区外返回 -1。</summary>
    internal int HitTestCategoryIndex(Point point)
    {
        if (Categories.Count == 0 || ActualWidth <= 0d || ActualHeight <= 0d)
        {
            return -1;
        }

        var plot = ComputePlotRect(GetContentBounds());
        if (plot.Width <= 0d || plot.Height <= 0d || !plot.Contains(point))
        {
            return -1;
        }

        var index = (int)((point.X - plot.Left) / (plot.Width / Categories.Count));
        return index >= 0 && index < Categories.Count ? index : -1;
    }

    /// <summary>当前布局下的绘图区（供测试与命中测试复用）。</summary>
    internal Rect ComputePlotBounds() => ComputePlotRect(GetContentBounds());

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

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!ShowTooltip)
        {
            return;
        }

        var point = e.GetPosition(this);
        var index = HitTestCategoryIndex(point);
        var changed = index != _hoverIndex;
        _hoverIndex = index;
        if (index >= 0)
        {
            _tooltipY = point.Y;
            InvalidateVisual();
        }
        else if (changed)
        {
            InvalidateVisual();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverIndex != -1)
        {
            _hoverIndex = -1;
            InvalidateVisual();
        }
    }

    private static void OnShowTooltipChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var chart = (ElChart)d;
        if (!(bool)e.NewValue)
        {
            chart._hoverIndex = -1;
        }

        chart.InvalidateVisual();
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

    private Rect ComputePlotRect(Rect content)
    {
        var top = content.Top;
        if (!string.IsNullOrEmpty(Title))
        {
            top += ElChartPaint.TokenDouble(this, "ElChartTitleHeight", 24d);
        }

        if (ShowLegend && Series.Count(s => !string.IsNullOrEmpty(s.Name)) > 1)
        {
            top += ElChartPaint.TokenDouble(this, "ElChartLegendHeight", 22d);
        }

        var yAxisWidth = ElChartPaint.TokenDouble(this, "ElChartYAxisLabelWidth", 40d);
        var plotGap = ElChartPaint.TokenDouble(this, "ElChartPlotGap", 4d);
        var labelHeight = ElChartPaint.TokenDouble(this, "ElChartAxisLabelHeight", 20d);
        var width = Math.Max(10d, content.Width - yAxisWidth - plotGap);
        var height = Math.Max(10d, content.Bottom - labelHeight - top);
        return new Rect(content.Left + yAxisWidth, top, width, height);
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
            ElChartPaint.DrawText(dc, title, new Rect(content.Left, top, content.Width, titleHeight), TextAlignment.Left);
            top += titleHeight;
        }

        var named = Series.Where(s => !string.IsNullOrEmpty(s.Name)).ToList();
        var legendHeight = ShowLegend && named.Count > 1 ? ElChartPaint.TokenDouble(this, "ElChartLegendHeight", 22d) : 0d;
        var legendRect = new Rect(content.Left, top, content.Width, legendHeight);
        top += legendHeight;

        var yAxisWidth = ElChartPaint.TokenDouble(this, "ElChartYAxisLabelWidth", 40d);
        var plotGap = ElChartPaint.TokenDouble(this, "ElChartPlotGap", 4d);
        var labelHeight = ElChartPaint.TokenDouble(this, "ElChartAxisLabelHeight", 20d);
        var plot = new Rect(
            content.Left + yAxisWidth,
            top,
            Math.Max(10d, content.Width - yAxisWidth - plotGap),
            Math.Max(10d, content.Bottom - labelHeight - top));

        var (axisMin, axisMax) = ComputeAxisRange();
        DrawGrid(dc, plot, axisMin, axisMax);
        DrawCategories(dc, plot, labelHeight);
        DrawSeries(dc, plot, axisMin, axisMax);
        DrawYAxisLabels(dc, plot, labelHeight, axisMin, axisMax);

        if (legendHeight > 0d)
        {
            var entries = named
                .Select(s => (s.Name!, ElChartPaint.SeriesBrush(this, Series.IndexOf(s), s.Color)))
                .ToList();
            ElChartPaint.DrawLegend(this, dc, legendRect, entries, circleMarker: false);
        }

        if (_hoverIndex >= 0 && _hoverIndex < Categories.Count)
        {
            DrawHoverMarker(dc, plot, _hoverIndex);
            if (ShowTooltip)
            {
                DrawTooltip(dc, content, plot, _hoverIndex);
            }
        }
    }

    private (double Min, double Max) ComputeAxisRange()
    {
        double dataMax = 0d, dataMin = 0d;
        foreach (var series in Series)
        {
            foreach (var value in series.Values)
            {
                dataMax = Math.Max(dataMax, value);
                dataMin = Math.Min(dataMin, value);
            }
        }

        if (Stacked)
        {
            dataMax = 0d;
            var count = Categories.Count;
            for (var i = 0; i < count; i++)
            {
                double sum = 0d;
                foreach (var series in Series)
                {
                    if (series.Kind == ElChartSeriesKind.Bar && i < series.Values.Count)
                    {
                        sum += series.Values[i];
                    }
                }

                dataMax = Math.Max(dataMax, sum);
            }
        }

        var min = YAxisMin ?? Math.Min(0d, dataMin);
        var max = YAxisMax ?? dataMax;
        if (max <= min)
        {
            max = min + 1d;
        }

        return (min, max);
    }

    private static double[] ComputeTicks(double min, double max)
    {
        const int targetTicks = 5;
        var span = max - min;
        var step = Math.Pow(10d, Math.Floor(Math.Log10(span / targetTicks)));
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
        for (var value = start; value <= max + step * 0.001d; value += step)
        {
            ticks.Add(Math.Round(value, 10));
        }

        return ticks.ToArray();
    }

    private static string FormatAxisValue(double tick) =>
        Math.Abs(tick) >= 10000d
            ? (tick / 10000d).ToString("0.#", CultureInfo.CurrentCulture) + "w"
            : tick.ToString("0.#", CultureInfo.CurrentCulture);

    private void DrawGrid(DrawingContext dc, Rect plot, double axisMin, double axisMax)
    {
        var axisBrush = ElChartPaint.Brush(this, "ElBrushBorder");
        var gridBrush = ElChartPaint.Brush(this, "ElBrushFill");
        var axisStroke = ElChartPaint.TokenDouble(this, "ElChartAxisStroke", 1d);
        var gridStroke = ElChartPaint.TokenDouble(this, "ElChartGridStroke", 1d);
        var axisPen = ElChartPaint.GetPen(this, axisBrush, axisStroke);
        var gridPen = ElChartPaint.GetPen(this, gridBrush, gridStroke);
        if (axisPen != null)
        {
            dc.DrawLine(axisPen, new Point(plot.Left, plot.Bottom), new Point(plot.Right, plot.Bottom));
            dc.DrawLine(axisPen, new Point(plot.Left, plot.Top), new Point(plot.Left, plot.Bottom));
        }

        if (!ShowGrid || gridPen == null)
        {
            return;
        }

        foreach (var tick in ComputeTicks(axisMin, axisMax))
        {
            var y = plot.Bottom - (tick - axisMin) / (axisMax - axisMin) * plot.Height;
            if (y < plot.Top - 0.5d || y > plot.Bottom + 0.5d)
            {
                continue;
            }

            dc.DrawLine(gridPen, new Point(plot.Left, y), new Point(plot.Right, y));
        }
    }

    private void DrawYAxisLabels(DrawingContext dc, Rect plot, double labelHeight, double axisMin, double axisMax)
    {
        var fontSize = ElChartPaint.TokenDouble(this, "ElChartLabelFontSize", 12d);
        var textBrush = ElChartPaint.Brush(this, "ElBrushTextSecondary");
        var yAxisWidth = ElChartPaint.TokenDouble(this, "ElChartYAxisLabelWidth", 40d);
        var gap = ElChartPaint.TokenDouble(this, "ElChartYAxisLabelGap", 4d);
        foreach (var tick in ComputeTicks(axisMin, axisMax))
        {
            var y = plot.Bottom - (tick - axisMin) / (axisMax - axisMin) * plot.Height;
            if (y < plot.Top - 0.5d || y > plot.Bottom + 0.5d)
            {
                continue;
            }

            var text = ElChartPaint.CreateText(this, FormatAxisValue(tick), fontSize, textBrush, FontWeights.Normal);
            var rect = new Rect(plot.Left - yAxisWidth, y - labelHeight / 2d, Math.Max(0d, yAxisWidth - gap), labelHeight);
            ElChartPaint.DrawText(dc, text, rect, TextAlignment.Right);
        }
    }

    private void DrawCategories(DrawingContext dc, Rect plot, double labelHeight)
    {
        if (Categories.Count == 0)
        {
            return;
        }

        var fontSize = ElChartPaint.TokenDouble(this, "ElChartLabelFontSize", 12d);
        var regularBrush = ElChartPaint.Brush(this, "ElBrushTextSecondary");
        var highlightBrush = Foreground ?? ElChartPaint.Brush(this, "ElBrushTextPrimary");
        var slot = plot.Width / Categories.Count;
        for (var i = 0; i < Categories.Count; i++)
        {
            var hovered = i == _hoverIndex;
            var text = ElChartPaint.CreateText(
                this,
                Categories[i],
                fontSize,
                hovered ? highlightBrush : regularBrush,
                hovered ? FontWeights.SemiBold : FontWeights.Normal);
            var rect = new Rect(plot.Left + i * slot, plot.Bottom, slot, labelHeight);
            ElChartPaint.DrawText(dc, text, rect, TextAlignment.Center);
        }
    }

    private void DrawSeries(DrawingContext dc, Rect plot, double axisMin, double axisMax)
    {
        var slot = plot.Width / Math.Max(1, Categories.Count);
        var areas = Series.Where(s => s.Kind == ElChartSeriesKind.Area).ToList();
        var bars = Series.Where(s => s.Kind == ElChartSeriesKind.Bar).ToList();
        var lines = Series.Where(s => s.Kind == ElChartSeriesKind.Line).ToList();
        var scatters = Series.Where(s => s.Kind == ElChartSeriesKind.Scatter).ToList();

        foreach (var series in areas)
        {
            DrawAreaSeries(dc, plot, series, slot, axisMin, axisMax);
        }

        var barIndex = 0;
        foreach (var series in bars)
        {
            DrawBarSeries(dc, plot, series, barIndex++, bars.Count, slot, axisMin, axisMax);
        }

        foreach (var series in lines)
        {
            DrawLineSeries(dc, plot, series, slot, axisMin, axisMax);
        }

        foreach (var series in scatters)
        {
            DrawScatterSeries(dc, plot, series, slot, axisMin, axisMax);
        }
    }

    private void DrawBarSeries(
        DrawingContext dc,
        Rect plot,
        ElChartSeries series,
        int barIndex,
        int barCount,
        double slot,
        double axisMin,
        double axisMax)
    {
        var color = ElChartPaint.SeriesBrush(this, Series.IndexOf(series), series.Color);
        var zeroY = plot.Bottom - (0d - axisMin) / (axisMax - axisMin) * plot.Height;
        zeroY = Math.Clamp(zeroY, plot.Top, plot.Bottom);
        var count = Math.Max(1, Categories.Count);
        var gapRatio = ElChartPaint.TokenDouble(this, "ElChartBarInnerGapRatio", 0.25d);
        var spacing = ElChartPaint.TokenDouble(this, "ElChartBarSpacing", 2d);
        var corner = ElChartPaint.TokenCornerRadius(this, "ElChartBarRadius", new CornerRadius(2d)).TopLeft;

        if (Stacked)
        {
            var barWidth = slot * (1d - gapRatio * 2d);
            var selfIndex = Series.IndexOf(series);
            for (var i = 0; i < count; i++)
            {
                double sum = 0d;
                for (var s = 0; s < selfIndex; s++)
                {
                    if (Series[s].Kind == ElChartSeriesKind.Bar && i < Series[s].Values.Count)
                    {
                        sum += Series[s].Values[i];
                    }
                }

                var value = i < series.Values.Count ? series.Values[i] : 0d;
                var y1 = plot.Bottom - (sum - axisMin) / (axisMax - axisMin) * plot.Height;
                var y2 = plot.Bottom - (sum + value - axisMin) / (axisMax - axisMin) * plot.Height;
                var rect = new Rect(
                    plot.Left + i * slot + (slot - barWidth) / 2d,
                    Math.Min(y1, y2),
                    barWidth,
                    Math.Abs(y1 - y2));
                if (rect.Height > 0.5d)
                {
                    var r = Math.Min(corner, Math.Min(rect.Width, rect.Height) / 2d);
                    dc.DrawRoundedRectangle(color, null, rect, r, r);
                }
            }

            return;
        }

        var groupWidth = slot * (1d - gapRatio * 2d) - (barCount - 1) * spacing;
        var width = Math.Max(2d, groupWidth / barCount);
        var groupOffset = (slot - (width * barCount + (barCount - 1) * spacing)) / 2d;
        for (var i = 0; i < count; i++)
        {
            var value = i < series.Values.Count ? series.Values[i] : 0d;
            var y = plot.Bottom - (value - axisMin) / (axisMax - axisMin) * plot.Height;
            y = Math.Clamp(y, plot.Top, plot.Bottom);
            var x = plot.Left + i * slot + groupOffset + barIndex * (width + spacing);
            var top = Math.Min(y, zeroY);
            var rect = new Rect(x, top, width, Math.Abs(zeroY - y));
            if (rect.Height > 0.5d)
            {
                var r = Math.Min(corner, Math.Min(rect.Width, rect.Height) / 2d);
                dc.DrawRoundedRectangle(color, null, rect, r, r);
            }
        }
    }

    private List<Point> ComputeSeriesPoints(Rect plot, ElChartSeries series, double slot, double axisMin, double axisMax)
    {
        var count = Math.Max(1, Categories.Count);
        var points = new List<Point>(count);
        for (var i = 0; i < count; i++)
        {
            var value = i < series.Values.Count ? series.Values[i] : 0d;
            var x = plot.Left + slot * (i + 0.5d);
            var y = plot.Bottom - (value - axisMin) / (axisMax - axisMin) * plot.Height;
            points.Add(new Point(x, Math.Clamp(y, plot.Top, plot.Bottom)));
        }

        return points;
    }

    private void DrawAreaSeries(DrawingContext dc, Rect plot, ElChartSeries series, double slot, double axisMin, double axisMax)
    {
        var color = ElChartPaint.SeriesBrush(this, Series.IndexOf(series), series.Color);
        var points = ComputeSeriesPoints(plot, series, slot, axisMin, axisMax);
        if (points.Count < 2)
        {
            return;
        }

        var areaGeometry = ElChartPaint.BuildLineGeometry(points, series.Smooth, area: true, baseline: plot.Bottom);
        var opacity = ElChartPaint.TokenDouble(this, "ElChartAreaOpacity", 0.24d);
        dc.PushOpacity(opacity);
        dc.DrawGeometry(color, null, areaGeometry);
        dc.Pop();

        var lineGeometry = ElChartPaint.BuildLineGeometry(points, series.Smooth, area: false, baseline: plot.Bottom);
        var stroke = ElChartPaint.TokenDouble(this, "ElChartLineStroke", 2d);
        dc.DrawGeometry(null, ElChartPaint.GetPen(this, color, stroke), lineGeometry);
        DrawPoints(dc, points, color, ElChartPaint.TokenDouble(this, "ElChartPointRadius", 2.5d));
    }

    private void DrawLineSeries(DrawingContext dc, Rect plot, ElChartSeries series, double slot, double axisMin, double axisMax)
    {
        var color = ElChartPaint.SeriesBrush(this, Series.IndexOf(series), series.Color);
        var points = ComputeSeriesPoints(plot, series, slot, axisMin, axisMax);
        if (points.Count == 0)
        {
            return;
        }

        var geometry = ElChartPaint.BuildLineGeometry(points, series.Smooth, area: false, baseline: plot.Bottom);
        var stroke = ElChartPaint.TokenDouble(this, "ElChartLineStroke", 2d);
        dc.DrawGeometry(null, ElChartPaint.GetPen(this, color, stroke), geometry);
        DrawPoints(dc, points, color, ElChartPaint.TokenDouble(this, "ElChartPointRadius", 2.5d));
    }

    private void DrawScatterSeries(DrawingContext dc, Rect plot, ElChartSeries series, double slot, double axisMin, double axisMax)
    {
        var color = ElChartPaint.SeriesBrush(this, Series.IndexOf(series), series.Color);
        var radius = ElChartPaint.TokenDouble(this, "ElChartScatterRadius", 3.5d);
        DrawPoints(dc, ComputeSeriesPoints(plot, series, slot, axisMin, axisMax), color, radius);
    }

    private static void DrawPoints(DrawingContext dc, IReadOnlyList<Point> points, Brush brush, double radius)
    {
        foreach (var point in points)
        {
            dc.DrawEllipse(brush, null, point, radius, radius);
        }
    }

    private void DrawHoverMarker(DrawingContext dc, Rect plot, int index)
    {
        var count = Math.Max(1, Categories.Count);
        var slot = plot.Width / count;
        var x = plot.Left + slot * (index + 0.5d);
        var axisBrush = ElChartPaint.Brush(this, "ElBrushBorder");
        var stroke = ElChartPaint.TokenDouble(this, "ElChartAxisStroke", 1d);
        if (axisBrush == null || stroke <= 0d)
        {
            return;
        }

        var pen = ElChartPaint.GetPen(this, axisBrush, stroke, DashStyles.Dash);
        if (pen == null)
        {
            return;
        }

        dc.DrawLine(pen, new Point(x, plot.Top), new Point(x, plot.Bottom));
    }

    private void DrawTooltip(DrawingContext dc, Rect content, Rect plot, int index)
    {
        var category = index < Categories.Count ? Categories[index] : string.Empty;
        var lines = new List<(string Text, Brush? Marker, bool HasMarker)>();
        if (category.Length > 0)
        {
            lines.Add((category, null, false));
        }

        var seriesLabel = ElLocale.For(this).Get("el.chart.series");
        for (var i = 0; i < Series.Count; i++)
        {
            var series = Series[i];
            var value = index < series.Values.Count ? series.Values[index] : 0d;
            var brush = ElChartPaint.SeriesBrush(this, i, series.Color);
            lines.Add(($"{series.Name ?? seriesLabel}：{value.ToString("0.#", CultureInfo.CurrentCulture)}", brush, true));
        }

        var fontSize = ElChartPaint.TokenDouble(this, "ElChartTooltipFontSize", 13d);
        var rowHeight = ElChartPaint.TokenDouble(this, "ElChartTooltipRowHeight", 18d);
        var marker = ElChartPaint.TokenDouble(this, "ElChartTooltipMarkerSize", 8d);
        var markerGap = ElChartPaint.TokenDouble(this, "ElChartTooltipMarkerGap", 6d);
        var offset = ElChartPaint.TokenDouble(this, "ElChartTooltipOffset", 10d);
        var padding = ElChartPaint.TokenThickness(this, "ElChartTooltipPadding", new Thickness(8, 5, 8, 5));
        var textBrush = ElChartPaint.Brush(this, "ElBrushTextRegular");
        var texts = new FormattedText?[lines.Count];
        var textWidth = 0d;
        for (var i = 0; i < lines.Count; i++)
        {
            texts[i] = ElChartPaint.CreateText(this, lines[i].Text, fontSize, textBrush, FontWeights.Normal);
            var lineWidth = (texts[i]?.WidthIncludingTrailingWhitespace ?? 0d) + (lines[i].HasMarker ? marker + markerGap : 0d);
            textWidth = Math.Max(textWidth, lineWidth);
        }

        var width = textWidth + padding.Left + padding.Right;
        var height = lines.Count * rowHeight + padding.Top + padding.Bottom;
        var count = Math.Max(1, Categories.Count);
        var anchorX = plot.Left + plot.Width / count * (index + 0.5d);
        var x = anchorX + offset;
        if (x + width > content.Right)
        {
            x = anchorX - offset - width;
        }

        x = Math.Clamp(x, content.Left, Math.Max(content.Left, content.Right - width));
        var y = Math.Clamp(_tooltipY, content.Top, Math.Max(content.Top, content.Bottom - height));
        var box = new Rect(x, y, width, height);
        ElChartPaint.DrawTooltipBox(this, dc, box);

        var ty = y + padding.Top;
        for (var i = 0; i < lines.Count; i++)
        {
            var textX = x + padding.Left;
            if (lines[i].HasMarker && lines[i].Marker != null)
            {
                dc.DrawRectangle(lines[i].Marker, null, new Rect(textX, ty + (rowHeight - marker) / 2d, marker, marker));
                textX += marker + markerGap;
            }

            var textBox = new Rect(textX, ty, Math.Max(0d, x + width - padding.Right - textX), rowHeight);
            ElChartPaint.DrawText(dc, texts[i], textBox, TextAlignment.Left);
            ty += rowHeight;
        }
    }
}
