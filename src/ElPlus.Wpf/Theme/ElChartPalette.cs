using System.Windows.Media;

namespace ElPlus;

/// <summary>图表系列色板：从主题主色派生区分度稳定的系列画刷（纯计算，无硬编码颜色字面量）。</summary>
internal static class ElChartPalette
{
    /// <summary>把颜色包装为冻结的单色画刷。</summary>
    public static Brush Solid(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    /// <summary>按序号从主色派生系列色：序号 0 返回主色本身，其后按色相环步进并微调明度。</summary>
    public static Brush Derive(Color primary, int index)
    {
        if (index <= 0)
        {
            return Solid(primary);
        }

        var (h, s, l) = RgbToHsl(primary.R / 255f, primary.G / 255f, primary.B / 255f);
        var hue = (h + index * 137.5f) % 360f;
        var light = l + (index % 2 == 0 ? 0.04f * (index / 2) : -0.04f * ((index + 1) / 2));
        light = Math.Clamp(light, 0.25f, 0.75f);
        return Solid(HslToRgb(hue, s, light));
    }

    private static (float H, float S, float L) RgbToHsl(float r, float g, float b)
    {
        var max = Math.Max(r, Math.Max(g, b));
        var min = Math.Min(r, Math.Min(g, b));
        var l = (max + min) / 2f;
        if (Math.Abs(max - min) < 0.0001f)
        {
            return (0f, 0f, l);
        }

        var d = max - min;
        var s = l > 0.5f ? d / (2f - max - min) : d / (max + min);
        float h;
        if (max == r)
        {
            h = (g - b) / d + (g < b ? 6f : 0f);
        }
        else if (max == g)
        {
            h = (b - r) / d + 2f;
        }
        else
        {
            h = (r - g) / d + 4f;
        }

        return (h * 60f, s, l);
    }

    private static Color HslToRgb(float h, float s, float l)
    {
        var c = (1f - Math.Abs(2f * l - 1f)) * s;
        var x = c * (1f - Math.Abs(h / 60f % 2f - 1f));
        var m = l - c / 2f;
        var (r, g, b) = ((int)(h / 60f) % 6) switch
        {
            0 => (c, x, 0f),
            1 => (x, c, 0f),
            2 => (0f, c, x),
            3 => (0f, x, c),
            4 => (x, 0f, c),
            _ => (c, 0f, x),
        };
        return Color.FromArgb(
            255,
            (byte)Math.Round((r + m) * 255f),
            (byte)Math.Round((g + m) * 255f),
            (byte)Math.Round((b + m) * 255f));
    }
}
