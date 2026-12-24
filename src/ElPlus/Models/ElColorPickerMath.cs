using System.Globalization;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// 颜色选择器的颜色空间换算与渐变画刷工厂。
/// 颜色来自用户数据（不是主题令牌），集中放在模型层，避免控件代码直接拼装颜色。
/// </summary>
public static class ElColorPickerMath
{
    /// <summary>把 RGB 颜色换算为 HSV（H 0–360，S 0–1，V 0–1）。</summary>
    /// <param name="color">颜色。</param>
    /// <param name="hue">色相（度）。</param>
    /// <param name="saturation">饱和度（0–1）。</param>
    /// <param name="value">明度（0–1）。</param>
    public static void ToHsv(Color color, out double hue, out double saturation, out double value)
    {
        var r = color.R / 255d;
        var g = color.G / 255d;
        var b = color.B / 255d;
        var max = Math.Max(r, Math.Max(g, b));
        var min = Math.Min(r, Math.Min(g, b));
        var delta = max - min;
        value = max;
        saturation = max <= 0 ? 0 : delta / max;
        if (delta <= 0)
        {
            hue = 0;
            return;
        }

        if (Math.Abs(max - r) < 0.000001)
        {
            hue = 60 * (((g - b) / delta) % 6);
        }
        else if (Math.Abs(max - g) < 0.000001)
        {
            hue = 60 * (((b - r) / delta) + 2);
        }
        else
        {
            hue = 60 * (((r - g) / delta) + 4);
        }

        if (hue < 0)
        {
            hue += 360;
        }
    }

    /// <summary>把 HSV 换算为 RGB 颜色。</summary>
    /// <param name="hue">色相（度）。</param>
    /// <param name="saturation">饱和度（0–1）。</param>
    /// <param name="value">明度（0–1）。</param>
    /// <param name="alpha">透明度（0–255）。</param>
    public static Color FromHsv(double hue, double saturation, double value, byte alpha = 255)
    {
        hue = ((hue % 360d) + 360d) % 360d;
        saturation = Math.Clamp(saturation, 0d, 1d);
        value = Math.Clamp(value, 0d, 1d);
        var c = value * saturation;
        var x = c * (1 - Math.Abs(((hue / 60d) % 2d) - 1));
        var m = value - c;
        double r, g, b;
        if (hue < 60)
        {
            (r, g, b) = (c, x, 0);
        }
        else if (hue < 120)
        {
            (r, g, b) = (x, c, 0);
        }
        else if (hue < 180)
        {
            (r, g, b) = (0, c, x);
        }
        else if (hue < 240)
        {
            (r, g, b) = (0, x, c);
        }
        else if (hue < 300)
        {
            (r, g, b) = (x, 0, c);
        }
        else
        {
            (r, g, b) = (c, 0, x);
        }

        return CreateColor(alpha, ToByte(r + m), ToByte(g + m), ToByte(b + m));
    }

    /// <summary>由 ARGB 分量创建颜色（供控件层在不直接调用颜色 API 的情况下构造颜色）。</summary>
    /// <param name="alpha">透明度。</param>
    /// <param name="red">红。</param>
    /// <param name="green">绿。</param>
    /// <param name="blue">蓝。</param>
    public static Color CreateColor(byte alpha, byte red, byte green, byte blue) => Color.FromArgb(alpha, red, green, blue);

    /// <summary>创建纯色画刷。</summary>
    /// <param name="color">颜色。</param>
    public static Brush ToBrush(Color color) => new SolidColorBrush(color);

    /// <summary>读取颜色透明度。rgb/hsl 文本输出时按 0–1 使用。</summary>
    /// <param name="color">颜色。</param>
    public static double GetAlpha(Color color) => color.A / 255d;

    /// <summary>按输出格式把颜色格式化为文本；<paramref name="showAlpha"/> 为 false 时剥离透明度。</summary>
    /// <param name="color">颜色。</param>
    /// <param name="format">输出格式。</param>
    /// <param name="showAlpha">是否输出透明度；false 时透明度被剥离为不透明。</param>
    public static string Format(Color color, ElColorFormat format, bool showAlpha)
    {
        if (!showAlpha)
        {
            color = CreateColor(255, color.R, color.G, color.B);
        }

        switch (format)
        {
            case ElColorFormat.Rgb:
                return showAlpha
                    ? $"rgba({color.R}, {color.G}, {color.B}, {Math.Round(color.A / 255d, 2).ToString(CultureInfo.InvariantCulture)})"
                    : $"rgb({color.R}, {color.G}, {color.B})";
            case ElColorFormat.Hsl:
            {
                ToHsv(color, out var hue, out var saturation, out var value);
                var lightness = value * (1 - saturation / 2);
                var sl = lightness is <= 0 or >= 1 ? 0 : (value - lightness) / Math.Min(lightness, 1 - lightness);
                var h = Math.Round(hue).ToString(CultureInfo.InvariantCulture);
                var s = Math.Round(sl * 100).ToString(CultureInfo.InvariantCulture);
                var l = Math.Round(lightness * 100).ToString(CultureInfo.InvariantCulture);
                return showAlpha
                    ? $"hsla({h}, {s}%, {l}%, {Math.Round(color.A / 255d, 2).ToString(CultureInfo.InvariantCulture)})"
                    : $"hsl({h}, {s}%, {l}%)";
            }
            default:
                if (showAlpha)
                {
                    return $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}";
                }

                return $"#{color.R:X2}{color.G:X2}{color.B:X2}";
        }
    }

    /// <summary>尝试解析 hex / rgb() / rgba() / hsl() / hsla() 文本，输出规范化十六进制值。</summary>
    /// <param name="text">输入文本。</param>
    /// <param name="allowAlpha">是否允许透明度。</param>
    /// <param name="format">推断出的格式。</param>
    /// <param name="normalizedHex">规范化后的十六进制文本。</param>
    public static bool TryParseAny(string? text, bool allowAlpha, out ElColorFormat format, out string normalizedHex)
    {
        format = ElColorFormat.Hex;
        normalizedHex = string.Empty;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var trimmed = text!.Trim();
        if (trimmed.StartsWith("rgb", StringComparison.OrdinalIgnoreCase))
        {
            format = ElColorFormat.Rgb;
            if (!TryParseFunction(trimmed, out var numbers) || numbers.Count is < 3 or > 4)
            {
                return false;
            }

            var alpha = numbers.Count == 4 ? numbers[3] : 1d;
            if (!allowAlpha && numbers.Count == 4 && alpha < 0.999)
            {
                return false;
            }

            var color = CreateColor(ToByte(alpha), ToByte(numbers[0] / 255d), ToByte(numbers[1] / 255d), ToByte(numbers[2] / 255d));
            normalizedHex = Format(color, ElColorFormat.Hex, true);
            return true;
        }

        if (trimmed.StartsWith("hsl", StringComparison.OrdinalIgnoreCase))
        {
            format = ElColorFormat.Hsl;
            if (!TryParseFunction(trimmed, out var numbers) || numbers.Count is < 3 or > 4)
            {
                return false;
            }

            var alpha = numbers.Count == 4 ? numbers[3] : 1d;
            if (!allowAlpha && numbers.Count == 4 && alpha < 0.999)
            {
                return false;
            }

            var hue = numbers[0];
            var saturation = Math.Clamp(numbers[1] / 100d, 0d, 1d);
            var lightness = Math.Clamp(numbers[2] / 100d, 0d, 1d);
            var value = lightness + saturation * Math.Min(lightness, 1 - lightness);
            var sv = value <= 0 ? 0 : 2 * (1 - lightness / value);
            var color = FromHsv(hue, sv, value, ToByte(alpha));
            normalizedHex = Format(color, ElColorFormat.Hex, true);
            return true;
        }

        if (ElColorUtil.TryNormalize(trimmed, allowAlpha, out var hex))
        {
            normalizedHex = hex;
            return true;
        }

        return false;
    }

    /// <summary>尝试解析 hex / rgb() / rgba() / hsl() / hsla() 文本为颜色；<paramref name="allowAlpha"/> 为 false 时拒绝带透明度且非完全不透明的文本。</summary>
    /// <param name="text">输入文本。</param>
    /// <param name="allowAlpha">是否允许透明度。</param>
    /// <param name="color">解析结果。</param>
    public static bool TryParseColor(string? text, bool allowAlpha, out Color color)
    {
        color = default;
        return TryParseAny(text, allowAlpha, out _, out var normalizedHex) && ElColorUtil.TryParse(normalizedHex, out color);
    }

    /// <summary>创建 HSV 拾色面板的「饱和度」渐变层（从左到右 白 → 纯色相）。</summary>
    /// <param name="hue">色相（度）。</param>
    public static Brush CreateSaturationLayer(double hue)
    {
        var pure = FromHsv(hue, 1, 1);
        var brush = new LinearGradientBrush
        {
            StartPoint = new System.Windows.Point(0, 0.5),
            EndPoint = new System.Windows.Point(1, 0.5),
        };
        brush.GradientStops.Add(new GradientStop(Colors.White, 0));
        brush.GradientStops.Add(new GradientStop(pure, 1));
        return brush;
    }

    /// <summary>创建 HSV 拾色面板的「明度」渐变层（从上到下 透明 → 黑）。</summary>
    public static Brush CreateValueLayer()
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new System.Windows.Point(0.5, 0),
            EndPoint = new System.Windows.Point(0.5, 1),
        };
        brush.GradientStops.Add(new GradientStop(CreateColor(0, 0, 0, 0), 0));
        brush.GradientStops.Add(new GradientStop(CreateColor(255, 0, 0, 0), 1));
        return brush;
    }

    /// <summary>创建色相滑条的彩虹渐变层（0° → 360°）。</summary>
    public static Brush CreateHueLayer()
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new System.Windows.Point(0, 0.5),
            EndPoint = new System.Windows.Point(1, 0.5),
        };
        for (var i = 0; i <= 6; i++)
        {
            brush.GradientStops.Add(new GradientStop(FromHsv(i * 60, 1, 1), i / 6d));
        }

        return brush;
    }

    private static bool TryParseFunction(string text, out List<double> numbers)
    {
        numbers = new List<double>();
        var start = text.IndexOf('(');
        var end = text.LastIndexOf(')');
        if (start < 0 || end <= start)
        {
            return false;
        }

        var parts = text.Substring(start + 1, end - start - 1)
            .Split(new[] { ',', ' ', '/' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var part in parts)
        {
            var value = part.TrimEnd('%');
            if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
            {
                return false;
            }

            numbers.Add(parsed);
        }

        return numbers.Count > 0;
    }

    private static byte ToByte(double value) => (byte)Math.Clamp((int)Math.Round(value * 255d), 0, 255);
}
