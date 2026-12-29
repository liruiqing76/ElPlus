using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// 工业小件共用的自绘辅助：令牌解析、圆头画笔、仪表圆弧与闪电几何。
/// </summary>
internal static class ElIndustrialPaint
{
    /// <summary>按资源键解析语义画刷；资源尚未装载时回落到当前主题调色板。</summary>
    public static Brush? Brush(FrameworkElement host, string key) => ElChartPaint.Brush(host, key);

    /// <summary>构造冻结的画笔；画刷为空或线宽非正时返回 null。</summary>
    public static Pen? Pen(Brush? brush, double thickness, bool round = false)
    {
        if (brush == null || thickness <= 0d)
        {
            return null;
        }

        var pen = new Pen(brush, thickness);
        if (round)
        {
            pen.StartLineCap = PenLineCap.Round;
            pen.EndLineCap = PenLineCap.Round;
        }

        if (pen.CanFreeze)
        {
            pen.Freeze();
        }

        return pen;
    }

    /// <summary>把任意数值钳制到 [min, max]；NaN / 非有限值取 fallback。</summary>
    public static double ClampFinite(double value, double min, double max, double fallback)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            return fallback;
        }

        return Math.Max(min, Math.Min(max, value));
    }

    /// <summary>
    /// 构造圆弧几何：角度以屏幕坐标计（0° 向右、90° 向下），正 sweep 顺时针。
    /// 仪表盘用 180° 起始、180° 扫过得到顶部半圆。
    /// </summary>
    public static Geometry BuildArc(Point center, double radius, double startAngleDegrees, double sweepDegrees)
    {
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            var start = PointOnCircle(center, radius, startAngleDegrees);
            var end = PointOnCircle(center, radius, startAngleDegrees + sweepDegrees);
            context.BeginFigure(start, false, false);
            context.ArcTo(
                end,
                new Size(radius, radius),
                0d,
                Math.Abs(sweepDegrees) > 180d,
                sweepDegrees >= 0d ? SweepDirection.Clockwise : SweepDirection.Counterclockwise,
                true,
                false);
        }

        geometry.Freeze();
        return geometry;
    }

    /// <summary>构造充电闪电折线多边形。</summary>
    public static Geometry BuildLightning(Point center, double size)
    {
        var points = new[]
        {
            new Point(center.X + size * 0.2d, center.Y - size * 1.4d),
            new Point(center.X - size * 0.6d, center.Y + size * 0.2d),
            new Point(center.X - size * 0.05d, center.Y + size * 0.2d),
            new Point(center.X - size * 0.2d, center.Y + size * 1.4d),
            new Point(center.X + size * 0.6d, center.Y - size * 0.2d),
            new Point(center.X + size * 0.05d, center.Y - size * 0.2d),
        };
        return ElChartPaint.BuildPolygonGeometry(points);
    }

    private static Point PointOnCircle(Point center, double radius, double angleDegrees)
    {
        var radians = angleDegrees * Math.PI / 180d;
        return new Point(center.X + Math.Cos(radians) * radius, center.Y + Math.Sin(radians) * radius);
    }
}

/// <summary>
/// 电池电量指示（工业小件）：圆角电池体 + 正极凸头 + 电量填充。
/// <para>
/// 填充色随阈值变化：充足走主色、低于 <see cref="WarnThreshold"/> 走警告色、低于其一半走危险色；
/// <see cref="Charging"/> 为 true 时走成功色并叠加闪电标记。全部外观引用主题令牌，随深浅主题自动重绘。
/// </para>
/// </summary>
public class ElBattery : Control
{
    /// <summary>电量百分比，范围 0–100，默认 0；赋值自动钳制，NaN 视为 0。</summary>
    public static readonly DependencyProperty LevelProperty = DependencyProperty.Register(
        nameof(Level),
        typeof(double),
        typeof(ElBattery),
        new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceLevel));

    /// <summary>警告阈值（百分比），范围 1–100，默认 20；低于该值显示警告色，低于其一半显示危险色。</summary>
    public static readonly DependencyProperty WarnThresholdProperty = DependencyProperty.Register(
        nameof(WarnThreshold),
        typeof(double),
        typeof(ElBattery),
        new FrameworkPropertyMetadata(20d, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceWarnThreshold));

    /// <summary>是否充电中，默认 false；充电时电量填充走成功色并显示闪电标记。</summary>
    public static readonly DependencyProperty ChargingProperty = DependencyProperty.Register(
        nameof(Charging),
        typeof(bool),
        typeof(ElBattery),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    static ElBattery()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElBattery), new FrameworkPropertyMetadata(typeof(ElBattery)));
    }

    /// <summary>初始化电池控件，并在装载 / 卸载时订阅 / 退订主题变更。</summary>
    public ElBattery()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>电量百分比，范围 0–100，默认 0；赋值自动钳制。</summary>
    public double Level
    {
        get => (double)GetValue(LevelProperty);
        set => SetValue(LevelProperty, value);
    }

    /// <summary>警告阈值（百分比），范围 1–100，默认 20。</summary>
    public double WarnThreshold
    {
        get => (double)GetValue(WarnThresholdProperty);
        set => SetValue(WarnThresholdProperty, value);
    }

    /// <summary>是否充电中，默认 false。</summary>
    public bool Charging
    {
        get => (bool)GetValue(ChargingProperty);
        set => SetValue(ChargingProperty, value);
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        var width = ActualWidth;
        var height = ActualHeight;
        if (width <= 0d || height <= 0d)
        {
            return;
        }

        var stroke = ElChartPaint.TokenDouble(this, "ElBatteryBorderThickness", 1.5d);
        var capWidth = ElChartPaint.TokenDouble(this, "ElBatteryCapWidth", 4d);
        var capGap = ElChartPaint.TokenDouble(this, "ElBatteryCapGap", 2d);
        var radius = ElChartPaint.TokenDouble(this, "ElBatteryRadius", 3d);
        var padding = ElChartPaint.TokenDouble(this, "ElBatteryPadding", 2d);
        var border = ElIndustrialPaint.Brush(this, "ElBrushBorder");
        var inset = stroke / 2d;
        var bodyWidth = Math.Max(0d, width - stroke - capWidth - capGap);
        var bodyHeight = Math.Max(0d, height - stroke);
        if (bodyWidth <= 0d || bodyHeight <= 0d)
        {
            return;
        }

        var body = new Rect(inset, inset, bodyWidth, bodyHeight);
        var corner = Math.Min(radius, Math.Min(body.Width, body.Height) / 2d);
        var borderPen = ElIndustrialPaint.Pen(border, stroke);
        drawingContext.DrawRoundedRectangle(null, borderPen, body, corner, corner);

        // 正极凸头：高度为电池体一半，垂直居中
        var capHeight = bodyHeight * 0.5d;
        var capLeft = body.Right + capGap;
        var cap = new Rect(capLeft, (height - capHeight) / 2d, Math.Max(0d, width - inset - capLeft), capHeight);
        if (border != null && cap.Width > 0d && cap.Height > 0d)
        {
            var capCorner = Math.Min(radius / 2d, Math.Min(cap.Width, cap.Height) / 2d);
            drawingContext.DrawRoundedRectangle(border, null, cap, capCorner, capCorner);
        }

        // 电量填充
        var fillHeight = Math.Max(0d, body.Height - padding * 2d);
        var fillWidth = Math.Max(0d, (body.Width - padding * 2d) * (Level / 100d));
        if (fillWidth > 0.5d && fillHeight > 0d)
        {
            Brush? fillBrush;
            if (Charging)
            {
                fillBrush = ElIndustrialPaint.Brush(this, "ElBrushSuccess");
            }
            else if (Level <= WarnThreshold / 2d)
            {
                fillBrush = ElIndustrialPaint.Brush(this, "ElBrushDanger");
            }
            else if (Level <= WarnThreshold)
            {
                fillBrush = ElIndustrialPaint.Brush(this, "ElBrushWarning");
            }
            else
            {
                fillBrush = ElIndustrialPaint.Brush(this, "ElBrushPrimary");
            }

            var fillRect = new Rect(body.X + padding, body.Y + padding, fillWidth, fillHeight);
            var fillCorner = Math.Max(0d, radius - stroke);
            fillCorner = Math.Min(fillCorner, Math.Min(fillRect.Width, fillRect.Height) / 2d);
            drawingContext.DrawRoundedRectangle(fillBrush, null, fillRect, fillCorner, fillCorner);
        }

        // 充电闪电标记
        if (Charging)
        {
            var center = new Point(body.X + body.Width / 2d, body.Y + body.Height / 2d);
            var size = Math.Min(body.Width, body.Height) * 0.22d;
            var bolt = ElIndustrialPaint.BuildLightning(center, size);
            drawingContext.DrawGeometry(ElIndustrialPaint.Brush(this, "ElBrushWarning"), null, bolt);
        }
    }

    private static object CoerceLevel(DependencyObject d, object baseValue) =>
        ElIndustrialPaint.ClampFinite((double)baseValue, 0d, 100d, 0d);

    private static object CoerceWarnThreshold(DependencyObject d, object baseValue) =>
        ElIndustrialPaint.ClampFinite((double)baseValue, 1d, 100d, 20d);

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ElTheme.Changed -= OnThemeChanged;
        ElTheme.Changed += OnThemeChanged;
        InvalidateVisual();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e) => ElTheme.Changed -= OnThemeChanged;

    private void OnThemeChanged(object? sender, EventArgs e) => InvalidateVisual();
}

/// <summary>
/// 信号强度指示（工业小件）：五根自左向右递进的圆角竖条，低于 <see cref="Level"/> 的档位点亮。
/// </summary>
public class ElSignal : Control
{
    /// <summary>信号档位，范围 0–5（0 全灭 / 5 全亮），默认 5；赋值自动钳制。</summary>
    public static readonly DependencyProperty LevelProperty = DependencyProperty.Register(
        nameof(Level),
        typeof(int),
        typeof(ElSignal),
        new FrameworkPropertyMetadata(5, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceLevel));

    static ElSignal()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElSignal), new FrameworkPropertyMetadata(typeof(ElSignal)));
    }

    /// <summary>初始化信号控件，并在装载 / 卸载时订阅 / 退订主题变更。</summary>
    public ElSignal()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>信号档位，范围 0–5，默认 5；赋值自动钳制。</summary>
    public int Level
    {
        get => (int)GetValue(LevelProperty);
        set => SetValue(LevelProperty, value);
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        var width = ActualWidth;
        var height = ActualHeight;
        if (width <= 0d || height <= 0d)
        {
            return;
        }

        const int bars = 5;
        var barWidth = ElChartPaint.TokenDouble(this, "ElSignalBarWidth", 7d);
        var gap = ElChartPaint.TokenDouble(this, "ElSignalBarGap", 3.5d);
        var radius = ElChartPaint.TokenDouble(this, "ElSignalBarRadius", 1.5d);
        var on = ElIndustrialPaint.Brush(this, "ElBrushPrimary");
        var off = ElIndustrialPaint.Brush(this, "ElBrushFill");
        var total = bars * barWidth + (bars - 1) * gap;
        var x = Math.Max(0d, (width - total) / 2d);
        for (var i = 0; i < bars; i++)
        {
            var barHeight = height * (i + 1) / bars;
            var rect = new Rect(x + i * (barWidth + gap), height - barHeight, barWidth, barHeight);
            var corner = Math.Min(radius, Math.Min(rect.Width, rect.Height) / 2d);
            drawingContext.DrawRoundedRectangle(i < Level ? on : off, null, rect, corner, corner);
        }
    }

    private static object CoerceLevel(DependencyObject d, object baseValue) =>
        Math.Max(0, Math.Min(5, (int)baseValue));

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ElTheme.Changed -= OnThemeChanged;
        ElTheme.Changed += OnThemeChanged;
        InvalidateVisual();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e) => ElTheme.Changed -= OnThemeChanged;

    private void OnThemeChanged(object? sender, EventArgs e) => InvalidateVisual();
}

/// <summary>
/// LED 指示灯 + 状态文本（工业小件）：圆点灯亮灭 + 右侧单行文本。
/// <para>
/// 灯色默认走语义色（点亮为成功色、熄灭为中性填充），可用 <see cref="LedColor"/> 覆盖；
/// 点亮时在圆点外加一圈同色半透明光晕。
/// </para>
/// </summary>
public class ElLedLabel : Control
{
    /// <summary>LED 是否点亮，默认 true。</summary>
    public static readonly DependencyProperty OnProperty = DependencyProperty.Register(
        nameof(On),
        typeof(bool),
        typeof(ElLedLabel),
        new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>标签文本，默认空字符串；null 会被规范化为空字符串。</summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text),
        typeof(string),
        typeof(ElLedLabel),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceText));

    /// <summary>灯色覆盖；null（默认）时点亮走成功色、熄灭走中性填充。</summary>
    public static readonly DependencyProperty LedColorProperty = DependencyProperty.Register(
        nameof(LedColor),
        typeof(Color?),
        typeof(ElLedLabel),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    static ElLedLabel()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElLedLabel), new FrameworkPropertyMetadata(typeof(ElLedLabel)));
    }

    /// <summary>初始化 LED 标签，并在装载 / 卸载时订阅 / 退订主题变更。</summary>
    public ElLedLabel()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>LED 是否点亮，默认 true。</summary>
    public bool On
    {
        get => (bool)GetValue(OnProperty);
        set => SetValue(OnProperty, value);
    }

    /// <summary>标签文本，默认空字符串。</summary>
    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>灯色覆盖；null（默认）时点亮走成功色、熄灭走中性填充。</summary>
    public Color? LedColor
    {
        get => (Color?)GetValue(LedColorProperty);
        set => SetValue(LedColorProperty, value);
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        var width = ActualWidth;
        var height = ActualHeight;
        if (width <= 0d || height <= 0d)
        {
            return;
        }

        var diameter = Math.Min(ElChartPaint.TokenDouble(this, "ElLedLabelDotSize", 10d), height);
        var haloWidth = ElChartPaint.TokenDouble(this, "ElLedLabelHaloWidth", 2d);
        var haloInset = ElChartPaint.TokenDouble(this, "ElLedLabelHaloInset", 2d);
        var haloOpacity = ElChartPaint.TokenDouble(this, "ElLedLabelHaloOpacity", 0.28d);
        var gap = ElChartPaint.TokenDouble(this, "ElLedLabelDotTextGap", 6d);
        var haloExtent = On ? haloInset + haloWidth / 2d : 0d;
        var center = new Point(haloExtent + diameter / 2d, height / 2d);
        var dotBrush = LedColor is { } color
            ? ElChartPalette.Solid(color)
            : ElIndustrialPaint.Brush(this, On ? "ElBrushSuccess" : "ElBrushFill");
        if (dotBrush != null)
        {
            drawingContext.DrawEllipse(dotBrush, null, center, diameter / 2d, diameter / 2d);
        }

        if (On && dotBrush != null)
        {
            var haloPen = ElIndustrialPaint.Pen(dotBrush, haloWidth);
            if (haloPen != null)
            {
                drawingContext.PushOpacity(Math.Max(0d, Math.Min(1d, haloOpacity)));
                drawingContext.DrawEllipse(null, haloPen, center, diameter / 2d + haloInset, diameter / 2d + haloInset);
                drawingContext.Pop();
            }
        }

        if (!string.IsNullOrEmpty(Text))
        {
            var fontSize = ElChartPaint.TokenDouble(this, "ElLedLabelFontSize", 12d);
            var text = ElChartPaint.CreateText(this, Text, fontSize, ElIndustrialPaint.Brush(this, "ElBrushTextRegular"), FontWeights.Normal);
            var textLeft = haloExtent + diameter + gap;
            var box = new Rect(textLeft, 0d, Math.Max(0d, width - textLeft), height);
            ElChartPaint.DrawText(drawingContext, text, box, TextAlignment.Left);
        }
    }

    private static object CoerceText(DependencyObject d, object baseValue) => baseValue as string ?? string.Empty;

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ElTheme.Changed -= OnThemeChanged;
        ElTheme.Changed += OnThemeChanged;
        InvalidateVisual();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e) => ElTheme.Changed -= OnThemeChanged;

    private void OnThemeChanged(object? sender, EventArgs e) => InvalidateVisual();
}

/// <summary>
/// 半圆仪表盘（工业小件）：顶部 180° 弧轨 + 高亮弧 + 指针 + 数值 / 标题文本。
/// <para>
/// 当前值 <see cref="Value"/> 钳制在 0–<see cref="Max"/>；启用 <see cref="WarnValue"/> 且当前值达到阈值时
/// 高亮弧、指针与轴心走警告色。全部外观引用主题令牌，随深浅主题自动重绘。
/// </para>
/// </summary>
public class ElGauge : Control
{
    /// <summary>当前值，范围 0–<see cref="Max"/>，默认 0；赋值自动钳制，NaN 视为 0。</summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(double),
        typeof(ElGauge),
        new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsRender, null, CoerceValue));

    /// <summary>量程上限，必须大于 0，默认 100；小于 1 取 1，NaN / 无穷取 100。</summary>
    public static readonly DependencyProperty MaxProperty = DependencyProperty.Register(
        nameof(Max),
        typeof(double),
        typeof(ElGauge),
        new FrameworkPropertyMetadata(100d, FrameworkPropertyMetadataOptions.AffectsRender, OnMaxChanged, CoerceMax));

    /// <summary>警告阈值；null（默认）不启用告警色，达到或超过后弧与指针走警告色。</summary>
    public static readonly DependencyProperty WarnValueProperty = DependencyProperty.Register(
        nameof(WarnValue),
        typeof(double?),
        typeof(ElGauge),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>仪表标题（显示在数值下方）；null（默认）不显示。</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title),
        typeof(string),
        typeof(ElGauge),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>数值单位（显示在数值后，以空格分隔）；null（默认）不显示。</summary>
    public static readonly DependencyProperty UnitProperty = DependencyProperty.Register(
        nameof(Unit),
        typeof(string),
        typeof(ElGauge),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    static ElGauge()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElGauge), new FrameworkPropertyMetadata(typeof(ElGauge)));
    }

    /// <summary>初始化仪表盘，并在装载 / 卸载时订阅 / 退订主题变更。</summary>
    public ElGauge()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>当前值，范围 0–<see cref="Max"/>，默认 0。</summary>
    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>量程上限，默认 100；赋值小于 1 时取 1，并同步重新钳制 <see cref="Value"/>。</summary>
    public double Max
    {
        get => (double)GetValue(MaxProperty);
        set => SetValue(MaxProperty, value);
    }

    /// <summary>警告阈值；null（默认）不启用告警色。</summary>
    public double? WarnValue
    {
        get => (double?)GetValue(WarnValueProperty);
        set => SetValue(WarnValueProperty, value);
    }

    /// <summary>仪表标题；null（默认）不显示。</summary>
    public string? Title
    {
        get => (string?)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>数值单位；null（默认）不显示。</summary>
    public string? Unit
    {
        get => (string?)GetValue(UnitProperty);
        set => SetValue(UnitProperty, value);
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        var width = ActualWidth;
        var height = ActualHeight;
        if (width <= 0d || height <= 0d)
        {
            return;
        }

        var strokeWidth = ElChartPaint.TokenDouble(this, "ElGaugeStrokeWidth", 7d);
        var arcInset = ElChartPaint.TokenDouble(this, "ElGaugeArcInset", 10d);
        var arcTop = ElChartPaint.TokenDouble(this, "ElGaugeArcTop", 4d);
        var valueOffset = ElChartPaint.TokenDouble(this, "ElGaugeValueOffset", 6d);
        var valueHeight = ElChartPaint.TokenDouble(this, "ElGaugeValueHeight", 22d);
        var titleHeight = ElChartPaint.TokenDouble(this, "ElGaugeTitleHeight", 16d);
        var max = Max;
        var ratio = max > 0d ? Math.Max(0d, Math.Min(1d, Value / max)) : 0d;
        var warn = WarnValue is { } warnValue && Value >= warnValue;
        var arcBrush = ElIndustrialPaint.Brush(this, warn ? "ElBrushWarning" : "ElBrushPrimary");
        var trackBrush = ElIndustrialPaint.Brush(this, "ElBrushFill");

        var radius = Math.Min(
            (width - arcInset * 2d - strokeWidth) / 2d,
            height - arcTop - strokeWidth / 2d - valueOffset - valueHeight - titleHeight);
        if (radius <= 0d)
        {
            return;
        }

        var center = new Point(width / 2d, arcTop + strokeWidth / 2d + radius);
        var trackPen = ElIndustrialPaint.Pen(trackBrush, strokeWidth, round: true);
        if (trackPen != null)
        {
            drawingContext.DrawGeometry(null, trackPen, ElIndustrialPaint.BuildArc(center, radius, 180d, 180d));
        }

        var sweep = 180d * ratio;
        var valuePen = ElIndustrialPaint.Pen(arcBrush, strokeWidth, round: true);
        if (valuePen != null && sweep > 0.1d)
        {
            drawingContext.DrawGeometry(null, valuePen, ElIndustrialPaint.BuildArc(center, radius, 180d, Math.Min(sweep, 179.9d)));
        }

        // 指针与轴心
        var needleLength = Math.Max(0d, radius - ElChartPaint.TokenDouble(this, "ElGaugeNeedleInset", 9d));
        var angle = (180d + sweep) * Math.PI / 180d;
        var tip = new Point(center.X + Math.Cos(angle) * needleLength, center.Y + Math.Sin(angle) * needleLength);
        var needlePen = ElIndustrialPaint.Pen(arcBrush, ElChartPaint.TokenDouble(this, "ElGaugeNeedleWidth", 2d), round: true);
        if (needlePen != null)
        {
            drawingContext.DrawLine(needlePen, center, tip);
        }

        var hubRadius = ElChartPaint.TokenDouble(this, "ElGaugeHubRadius", 4d);
        if (arcBrush != null)
        {
            drawingContext.DrawEllipse(arcBrush, null, center, hubRadius, hubRadius);
        }

        // 数值与标题
        var valueFontSize = ElChartPaint.TokenDouble(this, "ElGaugeValueFontSize", 16d);
        var valueWeight = ElChartPaint.TokenFontWeight(this, "ElGaugeValueFontWeight", FontWeights.Bold);
        var valueText = Value.ToString("0.#", CultureInfo.CurrentCulture) + (Unit is null ? string.Empty : " " + Unit);
        var valueFormatted = ElChartPaint.CreateText(this, valueText, valueFontSize, ElIndustrialPaint.Brush(this, "ElBrushTextPrimary"), valueWeight);
        var valueBox = new Rect(0d, center.Y + valueOffset, width, valueHeight);
        ElChartPaint.DrawText(drawingContext, valueFormatted, valueBox, TextAlignment.Center);
        if (!string.IsNullOrEmpty(Title))
        {
            var titleFontSize = ElChartPaint.TokenDouble(this, "ElGaugeTitleFontSize", 12d);
            var titleFormatted = ElChartPaint.CreateText(this, Title, titleFontSize, ElIndustrialPaint.Brush(this, "ElBrushTextSecondary"), FontWeights.Normal);
            ElChartPaint.DrawText(drawingContext, titleFormatted, new Rect(0d, valueBox.Bottom, width, titleHeight), TextAlignment.Center);
        }
    }

    private static object CoerceValue(DependencyObject d, object baseValue)
    {
        var max = (double)d.GetValue(MaxProperty);
        return ElIndustrialPaint.ClampFinite((double)baseValue, 0d, max, 0d);
    }

    private static object CoerceMax(DependencyObject d, object baseValue)
    {
        var value = (double)baseValue;
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            return 100d;
        }

        return Math.Max(1d, value);
    }

    private static void OnMaxChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => d.CoerceValue(ValueProperty);

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ElTheme.Changed -= OnThemeChanged;
        ElTheme.Changed += OnThemeChanged;
        InvalidateVisual();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e) => ElTheme.Changed -= OnThemeChanged;

    private void OnThemeChanged(object? sender, EventArgs e) => InvalidateVisual();
}
