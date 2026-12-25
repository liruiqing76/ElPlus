using System.Globalization;
using System.Text;

namespace ElPlus;

/// <summary>时间格式化与解析的纯函数工具（不依赖 WPF，不读取系统时间）。</summary>
public static class ElTimeEngine
{
    /// <summary>时间默认格式。</summary>
    public const string DefaultFormat = "HH:mm:ss";

    /// <summary>按格式输出时间文本；支持 HH / H / mm / m / ss / s 占位符。</summary>
    /// <param name="value">时间值。</param>
    /// <param name="format">格式字符串；null 或空使用 <see cref="DefaultFormat"/>。</param>
    public static string Format(TimeSpan value, string? format)
    {
        var effective = string.IsNullOrWhiteSpace(format) ? DefaultFormat : format!;
        var hours = (int)value.TotalHours;
        var minutes = value.Minutes;
        var seconds = value.Seconds;
        var builder = new StringBuilder(effective.Length + 4);
        for (var i = 0; i < effective.Length; i++)
        {
            var c = effective[i];
            var next = i + 1 < effective.Length ? effective[i + 1] : '\0';
            if (c == 'H' && next == 'H')
            {
                builder.Append(hours.ToString("00", CultureInfo.InvariantCulture));
                i++;
            }
            else if (c == 'H')
            {
                builder.Append(hours.ToString(CultureInfo.InvariantCulture));
            }
            else if (c == 'm' && next == 'm')
            {
                builder.Append(minutes.ToString("00", CultureInfo.InvariantCulture));
                i++;
            }
            else if (c == 'm')
            {
                builder.Append(minutes.ToString(CultureInfo.InvariantCulture));
            }
            else if (c == 's' && next == 's')
            {
                builder.Append(seconds.ToString("00", CultureInfo.InvariantCulture));
                i++;
            }
            else if (c == 's')
            {
                builder.Append(seconds.ToString(CultureInfo.InvariantCulture));
            }
            else
            {
                builder.Append(c);
            }
        }

        return builder.ToString();
    }

    /// <summary>尝试解析时间文本，支持 <c>H:mm</c>、<c>HH:mm</c>、<c>H:mm:ss</c>、<c>HH:mm:ss</c>。</summary>
    /// <param name="text">输入文本。</param>
    /// <param name="value">解析成功时的时间。</param>
    public static bool TryParse(string? text, out TimeSpan value)
    {
        value = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var parts = text!.Trim().Split(':');
        if (parts.Length is < 2 or > 3)
        {
            return false;
        }

        if (!TryPart(parts[0], 0, 23, out var hours) ||
            !TryPart(parts[1], 0, 59, out var minutes))
        {
            return false;
        }

        var seconds = 0;
        if (parts.Length == 3 && !TryPart(parts[2], 0, 59, out seconds))
        {
            return false;
        }

        value = new TimeSpan(hours, minutes, seconds);
        return true;
    }

    private static bool TryPart(string text, int min, int max, out int value)
    {
        value = 0;
        if (text.Length is < 1 or > 2 || !int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value))
        {
            return false;
        }

        return value >= min && value <= max;
    }
}
