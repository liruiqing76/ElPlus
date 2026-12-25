using System.Windows.Media;

namespace ElPlus;

/// <summary>颜色选择器预设色块。</summary>
public sealed class ElColorOption
{
    /// <summary>规范化后的十六进制颜色文本（<c>#RRGGBB</c> 或 <c>#AARRGGBB</c>）。</summary>
    public string Value { get; init; } = "#000000";

    /// <summary>用于色块背景的纯色画刷。</summary>
    public Brush Brush { get; init; } = Brushes.Transparent;

    /// <summary>是否为当前选中颜色。</summary>
    public bool IsSelected { get; init; }
}

/// <summary>
/// 颜色文本解析与转换工具（颜色选择器使用）。支持 <c>#RGB</c>、<c>#RRGGBB</c>、<c>#AARRGGBB</c>（ARGB）。
/// 这里的颜色来自用户数据，不是主题令牌。
/// </summary>
public static class ElColorUtil
{
    /// <summary>默认预设色板（20 色，与 Element Plus 颜色选择器常用预设一致）。</summary>
    public static IReadOnlyList<string> DefaultPresets { get; } = new[]
    {
        "#FF4500", "#FF8C00", "#FFD700", "#90EE90", "#00CED1",
        "#1E90FF", "#C71585", "#FF69B4", "#00FF00", "#0000FF",
        "#409EFF", "#67C23A", "#E6A23C", "#F56C6C", "#909399",
        "#303133", "#606266", "#DCDFE6", "#EBEEF5", "#F2F6FC",
    };

    /// <summary>尝试解析并规范化颜色文本。</summary>
    /// <param name="text">输入文本（可带或不带 <c>#</c>）。</param>
    /// <param name="allowAlpha">是否允许 8 位 ARGB 文本。</param>
    /// <param name="normalized">规范化后的文本（大写、带 <c>#</c>）。</param>
    public static bool TryNormalize(string? text, bool allowAlpha, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var hex = text!.Trim();
        if (hex.StartsWith('#'))
        {
            hex = hex[1..];
        }

        if (hex.Length == 3 && hex.All(Uri.IsHexDigit))
        {
            hex = string.Concat(hex.Select(c => new string(c, 2)));
        }

        if (hex.Length == 6 && hex.All(Uri.IsHexDigit))
        {
            normalized = "#" + hex.ToUpperInvariant();
            return true;
        }

        if (hex.Length == 8 && hex.All(Uri.IsHexDigit))
        {
            if (!allowAlpha && !hex.StartsWith("FF", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            normalized = "#" + hex.ToUpperInvariant();
            return true;
        }

        return false;
    }

    /// <summary>尝试把颜色文本解析为 <see cref="Color"/>；失败返回 false。</summary>
    /// <param name="text">颜色文本。</param>
    /// <param name="color">解析结果。</param>
    public static bool TryParse(string? text, out Color color)
    {
        color = Colors.Transparent;
        if (!TryNormalize(text, true, out var normalized))
        {
            return false;
        }

        var hex = normalized[1..];
        byte a = 255;
        int offset;
        if (hex.Length == 6)
        {
            offset = 0;
        }
        else
        {
            a = byte.Parse(hex[..2], System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture);
            offset = 2;
        }

        var r = byte.Parse(hex.Substring(offset, 2), System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture);
        var g = byte.Parse(hex.Substring(offset + 2, 2), System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture);
        var b = byte.Parse(hex.Substring(offset + 4, 2), System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture);
        color = Color.FromArgb(a, r, g, b);
        return true;
    }

    /// <summary>把颜色文本转换为画刷；无法解析时返回透明画刷。</summary>
    /// <param name="text">颜色文本。</param>
    public static Brush ToBrush(string? text) => TryParse(text, out var color) ? new SolidColorBrush(color) : Brushes.Transparent;

    /// <summary>规范化颜色文本；无法解析时原样返回（null 返回空字符串）。</summary>
    /// <param name="text">颜色文本。</param>
    public static string Normalize(string? text) => TryNormalize(text, true, out var normalized) ? normalized : text ?? string.Empty;
}
