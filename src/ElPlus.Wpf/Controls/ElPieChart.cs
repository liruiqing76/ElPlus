using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ElPlus;

/// <summary>饼图扇区数据。</summary>
public class ElPieSlice
{
    /// <summary>初始化空扇区（用于 XAML / 数据绑定）。</summary>
    public ElPieSlice()
    {
    }

    /// <summary>初始化扇区。</summary>
    /// <param name="name">扇区名（图例显示）。</param>
    /// <param name="value">数值（占比按全体扇区数值总和计算）。</param>
    public ElPieSlice(string name, double value)
    {
        Name = name;
        Value = value;
    }

    /// <summary>扇区名，图例与百分比提示显示。</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>数值，必须非负；全体扇区总和为 0 时不渲染扇区。</summary>
    public double Value { get; set; }

    /// <summary>扇区覆盖画刷；null（默认）走主题主色派生色板。</summary>
    public Brush? Color { get; set; }
}

/// <summary>饼图 / 环形图布局结果（内部复用：渲染、命中测试与测试）。</summary>
internal readonly record struct ElPieLayout(Point Center, double Radius, double InnerRadius, double Total);

/// <summary>
/// 饼图 / 环形图：扇区颜色由当前主题主色派生，<see cref="InnerRatio"/> 大于 0 时渲染为环形。
/// <para>用法：在 <see cref="Slices"/> 中添加 <see cref="ElPieSlice"/>，修改后调用 <see cref="UIElement.InvalidateVisual"/>。</para>
/// </summary>
public class ElPieChart : Control
{
    private int _hoverIndex = -1;

    static ElPieChart()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElPieChart), new FrameworkPropertyMetadata(typeof(ElPieChart)));
    }

    /// <summary>初始化饼图，并监听扇区集合变化与主题切换。</summary>
    public ElPieChart()
    {
        Slices = new ObservableCollection<ElPieSlice>();
        Slices.CollectionChanged += OnSlicesChanged;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>扇区数据集合；增删会自动重绘（修改扇区属性后请调用 <see cref="UIElement.InvalidateVisual"/>）。</summary>
    public ObservableCollection<ElPieSlice> Slices { get; }

    /// <summary>图表标题；null（默认）不显示标题区。</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title),
        typeof(string),
        typeof(ElPieChart),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>是否显示图例，默认 true。</summary>
    public static readonly DependencyProperty ShowLegendProperty = DependencyProperty.Register(
        nameof(ShowLegend),
        typeof(bool),
        typeof(ElPieChart),
        new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>内半径占比（0–0.9）：0（默认）为实心饼，0.6 左右为常见环形。</summary>
    public static readonly DependencyProperty InnerRatioProperty = DependencyProperty.Register(
        nameof(InnerRatio),
        typeof(double),
        typeof(ElPieChart),
        new FrameworkPropertyMetadata(
            0d,
            FrameworkPropertyMetadataOptions.AffectsRender,
            null,
            (d, value) => Math.Clamp((double)value, 0d, 0.9d)));

    /// <summary>是否在扇区上显示百分比，默认 true。</summary>
    public static readonly DependencyProperty ShowPercentProperty = DependencyProperty.Register(
        nameof(ShowPercent),
        typeof(bool),
        typeof(ElPieChart),
        new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>鼠标悬停时是否高亮扇区并显示数值提示，默认 true。</summary>
    public static readonly DependencyProperty ShowTooltipProperty = DependencyProperty.Register(
        nameof(ShowTooltip),
        typeof(bool),
        typeof(ElPieChart),
        new FrameworkPropertyMetadata(true, OnShowTooltipChanged));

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

    /// <summary>内半径占比（0–0.9，超出会被钳制）。</summary>
    public double InnerRatio
    {
        get => (double)GetValue(InnerRatioProperty);
        set => SetValue(InnerRatioProperty, value);
    }

    /// <summary>是否显示扇区百分比。</summary>
    public bool ShowPercent
    {
        get => (bool)GetValue(ShowPercentProperty);
        set => SetValue(ShowPercentProperty, value);
    }

    /// <summary>是否显示悬停提示。</summary>
    public bool ShowTooltip
    {
        get => (bool)GetValue(ShowTooltipProperty);
        set => SetValue(ShowTooltipProperty, value);
    }

    /// <summary>当前悬停的扇区索引；-1 表示无悬停（只读，随鼠标移动更新）。</summary>
    public int HoverIndex => _hoverIndex;

    /// <summary>计算当前布局下的圆心、半径与总量（渲染与命中测试共用）。</summary>
    internal ElPieLayout ComputeLayout()
    {
        var content = GetContentBounds();
        var top = content.Top;
        if (!string.IsNullOrEmpty(Title))
        {
            top += ElChartPaint.TokenDouble(this, "ElChartTitleHeight", 24d);
        }

        var legendHeight = ShowLegend && Slices.Count > 0 ? ElChartPaint.TokenDouble(this, "ElChartLegendHeight", 22d) : 0d;
        var areaHeight = Math.Max(10d, content.Bottom - legendHeight - top);
        var diameter = Math.Min(content.Width, areaHeight);
        var center = new Point(content.Left + content.Width / 2d, top + areaHeight / 2d);
        var gap = ElChartPaint.TokenDouble(this, "ElChartPieGap", 2d);
        var radius = Math.Max(0d, diameter / 2d - gap);
        var total = Slices.Sum(s => Math.Max(0d, s.Value));
        return new ElPieLayout(center, radius, radius * InnerRatio, total);
    }

    /// <summary>鼠标命中测试：按距离与角度定位扇区索引，环外或实心饼圆心外返回 -1。</summary>
    internal int HitTestSliceIndex(Point point)
    {
        var layout = ComputeLayout();
        if (layout.Total <= 0d || layout.Radius <= 0d)
        {
            return -1;
        }

        var dx = point.X - layout.Center.X;
        var dy = point.Y - layout.Center.Y;
        var distance = Math.Sqrt(dx * dx + dy * dy);
        if (distance > layout.Radius || distance < layout.InnerRadius)
        {
            return -1;
        }

        // 与渲染起始角（-90°）一致的极角换算
        var angle = Math.Atan2(dy, dx) * 180d / Math.PI;
        var normalized = (angle + 90d + 360d) % 360d;
        var accumulated = 0d;
        for (var i = 0; i < Slices.Count; i++)
        {
            if (Slices[i].Value <= 0d)
            {
                continue;
            }

            var sweep = Slices[i].Value / layout.Total * 360d;
            if (normalized >= accumulated && normalized < accumulated + sweep)
            {
                return i;
            }

            accumulated += sweep;
        }

        return -1;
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

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!ShowTooltip)
        {
            return;
        }

        var index = HitTestSliceIndex(e.GetPosition(this));
        if (index != _hoverIndex)
        {
            _hoverIndex = index;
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
        var chart = (ElPieChart)d;
        if (!(bool)e.NewValue)
        {
            chart._hoverIndex = -1;
        }

        chart.InvalidateVisual();
    }

    private void OnSlicesChanged(object? sender, NotifyCollectionChangedEventArgs e) => InvalidateVisual();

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

        var layout = ComputeLayout();
        if (layout.Total > 0d && layout.Radius > 2d)
        {
            DrawSlices(dc, layout);
            if (_hoverIndex >= 0 && _hoverIndex < Slices.Count && ShowTooltip)
            {
                DrawTooltip(dc, content, layout, _hoverIndex);
            }
        }

        if (ShowLegend && Slices.Count > 0)
        {
            var legendHeight = ElChartPaint.TokenDouble(this, "ElChartLegendHeight", 22d);
            var legendRect = new Rect(content.Left, content.Bottom - legendHeight, content.Width, legendHeight);
            var entries = Slices
                .Select((slice, index) => (slice.Name, ElChartPaint.SeriesBrush(this, index, slice.Color)))
                .ToList();
            ElChartPaint.DrawLegend(this, dc, legendRect, entries, circleMarker: true);
        }
    }

    private void DrawSlices(DrawingContext dc, ElPieLayout layout)
    {
        var startAngle = -90d;
        var innerRatio = InnerRatio;
        var showPercent = ShowPercent;
        var percentFontSize = ElChartPaint.TokenDouble(this, "ElChartPiePercentFontSize", 12d);
        var percentMinSweep = ElChartPaint.TokenDouble(this, "ElChartPiePercentMinSweep", 18d);
        var percentWidth = ElChartPaint.TokenDouble(this, "ElChartPiePercentWidth", 48d);
        var percentHeight = ElChartPaint.TokenDouble(this, "ElChartPiePercentHeight", 16d);
        var percentRatio = ElChartPaint.TokenDouble(this, "ElChartPiePercentRadiusRatio", 0.65d);
        var hoverOffset = ElChartPaint.TokenDouble(this, "ElChartPieHoverOffset", 5d);
        var whiteBrush = ElChartPaint.Brush(this, "ElBrushWhite");

        for (var i = 0; i < Slices.Count; i++)
        {
            var slice = Slices[i];
            if (slice.Value <= 0d)
            {
                continue;
            }

            var sweep = slice.Value / layout.Total * 360d;
            var brush = ElChartPaint.SeriesBrush(this, i, slice.Color);
            var center = layout.Center;

            // 悬停实心饼扇区沿角平分线向外偏移
            if (i == _hoverIndex && innerRatio <= 0d)
            {
                var midAngle = startAngle + sweep / 2d;
                var radians = midAngle * Math.PI / 180d;
                center = new Point(center.X + Math.Cos(radians) * hoverOffset, center.Y + Math.Sin(radians) * hoverOffset);
            }

            if (innerRatio > 0d)
            {
                dc.DrawGeometry(brush, null, BuildRingSector(center, layout.Radius, layout.InnerRadius, startAngle, sweep));
            }
            else if (sweep >= 359.99d)
            {
                dc.DrawEllipse(brush, null, center, layout.Radius, layout.Radius);
            }
            else
            {
                dc.DrawGeometry(brush, null, BuildPieSector(center, layout.Radius, startAngle, sweep));
            }

            if (showPercent && sweep >= percentMinSweep)
            {
                var midAngle = startAngle + sweep / 2d;
                var midRadius = layout.Radius * (innerRatio > 0d ? (innerRatio + 1d) / 2d : percentRatio);
                var point = PointOnCircle(center, midRadius, midAngle);
                var percentText = (slice.Value / layout.Total * 100d).ToString("0.#", CultureInfo.CurrentCulture) + "%";
                var text = ElChartPaint.CreateText(this, percentText, percentFontSize, whiteBrush, FontWeights.Normal);
                var box = new Rect(point.X - percentWidth / 2d, point.Y - percentHeight / 2d, percentWidth, percentHeight);
                ElChartPaint.DrawText(dc, text, box, TextAlignment.Center);
            }

            startAngle += sweep;
        }
    }

    private void DrawTooltip(DrawingContext dc, Rect content, ElPieLayout layout, int index)
    {
        var slice = Slices[index];
        var percent = slice.Value / layout.Total * 100d;
        var message = $"{slice.Name}：{slice.Value.ToString("0.#", CultureInfo.CurrentCulture)}（{percent.ToString("0.#", CultureInfo.CurrentCulture)}%）";
        var fontSize = ElChartPaint.TokenDouble(this, "ElChartTooltipFontSize", 13d);
        var textBrush = ElChartPaint.Brush(this, "ElBrushTextRegular");
        var padding = ElChartPaint.TokenThickness(this, "ElChartTooltipPadding", new Thickness(8, 5, 8, 5));
        var offset = ElChartPaint.TokenDouble(this, "ElChartTooltipOffset", 10d);
        var text = ElChartPaint.CreateText(this, message, fontSize, textBrush, FontWeights.Normal);
        var width = (text?.WidthIncludingTrailingWhitespace ?? 0d) + padding.Left + padding.Right;
        var height = (text?.Height ?? 0d) + padding.Top + padding.Bottom;
        var x = Math.Clamp(layout.Center.X + offset, content.Left, Math.Max(content.Left, content.Right - width));
        var y = Math.Clamp(layout.Center.Y - height - offset, content.Top, Math.Max(content.Top, content.Bottom - height));
        var box = new Rect(x, y, width, height);
        ElChartPaint.DrawTooltipBox(this, dc, box);
        var textBox = new Rect(x + padding.Left, y + padding.Top, Math.Max(0d, width - padding.Left - padding.Right), Math.Max(0d, height - padding.Top - padding.Bottom));
        ElChartPaint.DrawText(dc, text, textBox, TextAlignment.Left);
    }

    private static Point PointOnCircle(Point center, double radius, double angleDegrees)
    {
        var radians = angleDegrees * Math.PI / 180d;
        return new Point(center.X + Math.Cos(radians) * radius, center.Y + Math.Sin(radians) * radius);
    }

    private static Geometry BuildPieSector(Point center, double radius, double startAngle, double sweep)
    {
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            var startPoint = PointOnCircle(center, radius, startAngle);
            var endPoint = PointOnCircle(center, radius, startAngle + sweep);
            context.BeginFigure(center, true, true);
            context.LineTo(startPoint, true, false);
            context.ArcTo(endPoint, new Size(radius, radius), 0d, sweep > 180d, SweepDirection.Clockwise, true, false);
        }

        geometry.Freeze();
        return geometry;
    }

    private static Geometry BuildRingSector(Point center, double radius, double innerRadius, double startAngle, double sweep)
    {
        var geometry = new StreamGeometry();
        if (sweep >= 359.99d)
        {
            geometry.FillRule = FillRule.EvenOdd;
            using (var context = geometry.Open())
            {
                AddFullCircle(context, center, radius, SweepDirection.Clockwise);
                AddFullCircle(context, center, innerRadius, SweepDirection.Counterclockwise);
            }

            geometry.Freeze();
            return geometry;
        }

        using (var context = geometry.Open())
        {
            var outerStart = PointOnCircle(center, radius, startAngle);
            var outerEnd = PointOnCircle(center, radius, startAngle + sweep);
            var innerEnd = PointOnCircle(center, innerRadius, startAngle + sweep);
            var innerStart = PointOnCircle(center, innerRadius, startAngle);
            context.BeginFigure(outerStart, true, true);
            context.ArcTo(outerEnd, new Size(radius, radius), 0d, sweep > 180d, SweepDirection.Clockwise, true, false);
            context.LineTo(innerEnd, true, false);
            context.ArcTo(innerStart, new Size(innerRadius, innerRadius), 0d, sweep > 180d, SweepDirection.Counterclockwise, true, false);
        }

        geometry.Freeze();
        return geometry;
    }

    private static void AddFullCircle(StreamGeometryContext context, Point center, double radius, SweepDirection direction)
    {
        var right = new Point(center.X + radius, center.Y);
        var left = new Point(center.X - radius, center.Y);
        context.BeginFigure(right, true, true);
        context.ArcTo(left, new Size(radius, radius), 0d, true, direction, true, false);
        context.ArcTo(right, new Size(radius, radius), 0d, true, direction, true, false);
    }
}
