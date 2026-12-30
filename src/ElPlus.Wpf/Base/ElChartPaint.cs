using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ElPlus;

/// <summary>图表控件共用的绘制辅助：令牌解析、文本布局、曲线几何与图例。</summary>
internal static class ElChartPaint
{
    private sealed class RenderCache
    {
        public Dictionary<string, object?> Tokens { get; } = new(StringComparer.Ordinal);
        public Dictionary<string, Brush?> Brushes { get; } = new(StringComparer.Ordinal);
        public Dictionary<PenKey, Pen> Pens { get; } = new();
        public Dictionary<TextKey, FormattedText> Texts { get; } = new();
        public FontFamily? FontFamily { get; set; }
    }

    private readonly record struct PenKey(Brush Brush, double Thickness, DashStyle? DashStyle);

    private readonly record struct TextKey(string Text, double FontSize, FontWeight Weight, Brush Brush, double Dpi);

    private static readonly ConditionalWeakTable<FrameworkElement, RenderCache> Caches = new();

    /// <summary>主题 / 资源变化后清空该控件的渲染缓存（画刷 / 画笔 / 令牌 / 文本布局）。</summary>
    public static void InvalidateCache(FrameworkElement host) => Caches.Remove(host);

    private static RenderCache Cache(FrameworkElement host) =>
        Caches.GetValue(host, static _ => new RenderCache());

    /// <summary>按资源键解析语义画刷；资源尚未装载时回落到当前主题调色板（结果按控件缓存）。</summary>
    public static Brush? Brush(FrameworkElement host, string resourceKey)
    {
        var cache = Cache(host);
        if (cache.Brushes.TryGetValue(resourceKey, out var cached))
        {
            return cached;
        }

        Brush? result = null;
        if (host.TryFindResource(resourceKey) is Brush brush)
        {
            result = brush;
        }
        else if (resourceKey.StartsWith("ElBrush", StringComparison.Ordinal))
        {
            var token = resourceKey["ElBrush".Length..];
            if (ElTheme.Palette.Colors.TryGetValue(token, out var color))
            {
                result = ElChartPalette.Solid(color);
            }
        }

        if (result != null)
        {
            cache.Brushes[resourceKey] = result;
        }

        return result;
    }

    /// <summary>取系列色：显式覆盖色优先，否则按序号从当前主题主色派生（结果按控件缓存）。</summary>
    public static Brush SeriesBrush(FrameworkElement host, int index, Brush? overrideBrush)
    {
        if (overrideBrush != null)
        {
            return overrideBrush;
        }

        var key = "series:" + index.ToString(CultureInfo.InvariantCulture);
        var cache = Cache(host);
        if (cache.Brushes.TryGetValue(key, out var cached) && cached != null)
        {
            return cached;
        }

        var primary = host.TryFindResource("ElColorPrimary") is Color color ? color : ElTheme.Palette["Primary"];
        var result = ElChartPalette.Derive(primary, index);
        cache.Brushes[key] = result;
        return result;
    }

    /// <summary>创建 / 复用画笔（冻结后缓存，避免 OnRender 每帧分配）。</summary>
    public static Pen? GetPen(FrameworkElement host, Brush? brush, double thickness, DashStyle? dashStyle = null)
    {
        if (brush == null || thickness <= 0d)
        {
            return null;
        }

        var cache = Cache(host);
        var key = new PenKey(brush, thickness, dashStyle);
        if (cache.Pens.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var pen = new Pen(brush, thickness);
        if (dashStyle != null)
        {
            pen.DashStyle = dashStyle;
        }

        if (pen.CanFreeze)
        {
            pen.Freeze();
        }

        cache.Pens[key] = pen;
        return pen;
    }

    /// <summary>读取数值令牌：优先资源字典（支持运行时覆盖），否则回落到组件默认定义（结果按控件缓存）。</summary>
    public static double TokenDouble(FrameworkElement host, string key, double fallback = 0d)
    {
        var cacheKey = "D:" + key;
        var cache = Cache(host);
        if (cache.Tokens.TryGetValue(cacheKey, out var cached) && cached is double cachedValue)
        {
            return cachedValue;
        }

        var result = host.TryFindResource(key) is double value
            ? value
            : ResolveDefault(key) is double token ? token : fallback;
        cache.Tokens[cacheKey] = result;
        return result;
    }

    /// <summary>读取 Thickness 令牌。</summary>
    public static Thickness TokenThickness(FrameworkElement host, string key, Thickness fallback = default)
    {
        var cacheKey = "T:" + key;
        var cache = Cache(host);
        if (cache.Tokens.TryGetValue(cacheKey, out var cached) && cached is Thickness cachedValue)
        {
            return cachedValue;
        }

        var result = host.TryFindResource(key) is Thickness value
            ? value
            : ResolveDefault(key) is Thickness token ? token : fallback;
        cache.Tokens[cacheKey] = result;
        return result;
    }

    /// <summary>读取 CornerRadius 令牌。</summary>
    public static CornerRadius TokenCornerRadius(FrameworkElement host, string key, CornerRadius fallback = default)
    {
        var cacheKey = "C:" + key;
        var cache = Cache(host);
        if (cache.Tokens.TryGetValue(cacheKey, out var cached) && cached is CornerRadius cachedValue)
        {
            return cachedValue;
        }

        var result = host.TryFindResource(key) is CornerRadius value
            ? value
            : ResolveDefault(key) is CornerRadius token ? token : fallback;
        cache.Tokens[cacheKey] = result;
        return result;
    }

    /// <summary>读取 FontWeight 令牌。</summary>
    public static FontWeight TokenFontWeight(FrameworkElement host, string key, FontWeight fallback)
    {
        var cacheKey = "W:" + key;
        var cache = Cache(host);
        if (cache.Tokens.TryGetValue(cacheKey, out var cached) && cached is FontWeight cachedValue)
        {
            return cachedValue;
        }

        var result = host.TryFindResource(key) is FontWeight value
            ? value
            : ResolveDefault(key) is FontWeight token ? token : fallback;
        cache.Tokens[cacheKey] = result;
        return result;
    }

    /// <summary>取字体族令牌（ElFontFamily）。</summary>
    public static FontFamily FontFamily(FrameworkElement host)
    {
        var cache = Cache(host);
        return cache.FontFamily ??= host.TryFindResource("ElFontFamily") as FontFamily ?? SystemFonts.MessageFontFamily;
    }

    /// <summary>创建 / 复用单行带省略号的 FormattedText；空文本返回 null。</summary>
    public static FormattedText? CreateText(FrameworkElement host, string? text, double fontSize, Brush? brush, FontWeight weight)
    {
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        var foreground = brush
            ?? Brush(host, "ElBrushTextPrimary")
            ?? ElChartPalette.Solid(ElTheme.Palette["TextPrimary"]);
        var dpi = VisualTreeHelper.GetDpi(host).PixelsPerDip;
        var key = new TextKey(text, fontSize, weight, foreground, dpi);
        var cache = Cache(host);
        if (cache.Texts.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var typeface = new Typeface(FontFamily(host), FontStyles.Normal, weight, FontStretches.Normal);
        var formatted = new FormattedText(
            text,
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            typeface,
            fontSize,
            foreground,
            dpi)
        {
            Trimming = TextTrimming.CharacterEllipsis,
            MaxLineCount = 1,
        };
        if (cache.Texts.Count > 128)
        {
            cache.Texts.Clear();
        }

        cache.Texts[key] = formatted;
        return formatted;
    }

    /// <summary>测量单行文本宽度。</summary>
    public static double MeasureText(FrameworkElement host, string? text, double fontSize, FontWeight weight)
    {
        if (string.IsNullOrEmpty(text))
        {
            return 0d;
        }

        var formatted = CreateText(host, text, fontSize, null, weight);
        return formatted?.WidthIncludingTrailingWhitespace ?? 0d;
    }

    /// <summary>在矩形内按水平对齐绘制单行文本（垂直居中，超宽省略）。</summary>
    public static void DrawText(DrawingContext dc, FormattedText? text, Rect box, TextAlignment alignment)
    {
        if (text == null || box.Width <= 0d || box.Height <= 0d)
        {
            return;
        }

        var previousMaxWidth = text.MaxTextWidth;
        var previousAlignment = text.TextAlignment;
        text.MaxTextWidth = box.Width;
        text.TextAlignment = alignment;
        var y = box.Top + Math.Max(0d, (box.Height - text.Height) / 2d);
        dc.DrawText(text, new Point(box.Left, y));
        text.MaxTextWidth = previousMaxWidth;
        text.TextAlignment = previousAlignment;
    }

    /// <summary>绘制图表背景与边框（圆角取 ElChartRadius 令牌）。</summary>
    public static void DrawSurface(Control control, DrawingContext dc, Rect bounds)
    {
        var radius = TokenCornerRadius(control, "ElChartRadius", new CornerRadius(0)).TopLeft;
        var thickness = control.BorderThickness;
        var stroke = Math.Max(thickness.Left, Math.Max(thickness.Top, Math.Max(thickness.Right, thickness.Bottom)));
        var pen = GetPen(control, control.BorderBrush, stroke);

        var inset = stroke / 2d;
        var box = new Rect(
            inset,
            inset,
            Math.Max(0d, bounds.Width - stroke),
            Math.Max(0d, bounds.Height - stroke));
        var corner = Math.Min(radius, Math.Min(box.Width, box.Height) / 2d);
        dc.DrawRoundedRectangle(control.Background, pen, box, corner, corner);
    }

    /// <summary>绘制圆角提示框。</summary>
    public static void DrawTooltipBox(FrameworkElement host, DrawingContext dc, Rect box)
    {
        var background = Brush(host, "ElBrushBgOverlay") ?? Brush(host, "ElBrushBgBase");
        var border = Brush(host, "ElBrushBorder");
        var radius = TokenCornerRadius(host, "ElChartTooltipRadius", new CornerRadius(4)).TopLeft;
        var borderThickness = TokenThickness(host, "ElChartTooltipBorderWidth", new Thickness(1)).Left;
        var pen = GetPen(host, border, borderThickness);

        var corner = Math.Min(radius, Math.Min(box.Width, box.Height) / 2d);
        dc.DrawRoundedRectangle(background, pen, box, corner, corner);
    }

    /// <summary>
    /// 构造折线 / 面积几何：非平滑时逐点连线，平滑时按 Catmull-Rom 近似三次贝塞尔。
    /// 面积模式会在底部基线闭合。
    /// </summary>
    public static Geometry BuildLineGeometry(IReadOnlyList<Point> points, bool smooth, bool area, double baseline)
    {
        var geometry = new StreamGeometry();
        if (points.Count > 0)
        {
            using (var context = geometry.Open())
            {
                context.BeginFigure(points[0], area, area);
                if (smooth && points.Count > 2)
                {
                    for (var i = 0; i < points.Count - 1; i++)
                    {
                        var p0 = i == 0 ? points[0] : points[i - 1];
                        var p1 = points[i];
                        var p2 = points[i + 1];
                        var p3 = i + 2 < points.Count ? points[i + 2] : points[^1];
                        var c1 = new Point(p1.X + (p2.X - p0.X) / 6d, p1.Y + (p2.Y - p0.Y) / 6d);
                        var c2 = new Point(p2.X - (p3.X - p1.X) / 6d, p2.Y - (p3.Y - p1.Y) / 6d);
                        context.BezierTo(c1, c2, p2, true, true);
                    }
                }
                else
                {
                    for (var i = 1; i < points.Count; i++)
                    {
                        context.LineTo(points[i], true, false);
                    }
                }

                if (area)
                {
                    var last = points[^1];
                    context.LineTo(new Point(last.X, baseline), true, false);
                    context.LineTo(new Point(points[0].X, baseline), true, false);
                }
            }
        }

        geometry.Freeze();
        return geometry;
    }

    /// <summary>绘制内接多边形几何（雷达网格 / 数据多边形）。</summary>
    public static Geometry BuildPolygonGeometry(IReadOnlyList<Point> points)
    {
        var geometry = new StreamGeometry();
        if (points.Count >= 3)
        {
            using (var context = geometry.Open())
            {
                context.BeginFigure(points[0], true, true);
                for (var i = 1; i < points.Count; i++)
                {
                    context.LineTo(points[i], true, false);
                }
            }
        }

        geometry.Freeze();
        return geometry;
    }

    /// <summary>水平居中绘制图例（方块或圆点标记 + 文本）。</summary>
    public static void DrawLegend(
        FrameworkElement host,
        DrawingContext dc,
        Rect rect,
        IReadOnlyList<(string Text, Brush Brush)> entries,
        bool circleMarker)
    {
        if (entries.Count == 0 || rect.Width <= 0d || rect.Height <= 0d)
        {
            return;
        }

        var fontSize = TokenDouble(host, "ElChartLegendFontSize", 13d);
        var marker = TokenDouble(host, "ElChartLegendMarkerSize", 8d);
        var gap = TokenDouble(host, "ElChartLegendGap", 12d);
        var markerTextGap = TokenDouble(host, "ElChartLegendMarkerTextGap", 4d);
        var textBrush = Brush(host, "ElBrushTextRegular");
        var texts = new FormattedText?[entries.Count];
        var widths = new double[entries.Count];
        var total = 0d;
        for (var i = 0; i < entries.Count; i++)
        {
            texts[i] = CreateText(host, entries[i].Text, fontSize, textBrush, FontWeights.Normal);
            widths[i] = marker + markerTextGap + (texts[i]?.WidthIncludingTrailingWhitespace ?? 0d);
            total += widths[i];
            if (i > 0)
            {
                total += gap;
            }
        }

        var x = rect.Left + Math.Max(0d, (rect.Width - total) / 2d);
        var centerY = rect.Top + rect.Height / 2d;
        for (var i = 0; i < entries.Count; i++)
        {
            var brush = entries[i].Brush;
            if (circleMarker)
            {
                dc.DrawEllipse(brush, null, new Point(x + marker / 2d, centerY), marker / 2d, marker / 2d);
            }
            else
            {
                dc.DrawRectangle(brush, null, new Rect(x, centerY - marker / 2d, marker, marker));
            }

            var textBox = new Rect(x + marker + markerTextGap, rect.Top, Math.Max(0d, widths[i] - marker - markerTextGap), rect.Height);
            DrawText(dc, texts[i], textBox, TextAlignment.Left);
            x += widths[i] + gap;
        }
    }

    /// <summary>向内收缩矩形（用于内容内边距）。</summary>
    public static Rect Deflate(Rect bounds, Thickness padding)
    {
        var width = Math.Max(0d, bounds.Width - padding.Left - padding.Right);
        var height = Math.Max(0d, bounds.Height - padding.Top - padding.Bottom);
        return new Rect(bounds.Left + padding.Left, bounds.Top + padding.Top, width, height);
    }

    private static object? ResolveDefault(string key)
    {
        var current = key;
        for (var depth = 0; depth < 16; depth++)
        {
            if (ElComponentTokens.Defaults.TryGetValue(current, out var value))
            {
                if (value is ElTokenRef reference)
                {
                    current = reference.Key;
                    continue;
                }

                return value;
            }

            if (ElThemeEngine.Baseline.TryGetValue(current, out var primitive))
            {
                return primitive;
            }

            return null;
        }

        return null;
    }
}
