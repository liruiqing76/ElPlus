using System.ComponentModel;
using System.Drawing;
using System.Globalization;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 统计数值展示，对应 Element Plus 的 <c>el-statistic</c>。
/// 支持标题、数值格式化（小数位、千分位、日期格式）与前后缀文本。
/// </summary>
public class ElStatistic : ElControlBase
{
    private object? _value;
    private string? _title;
    private int? _precision;
    private string? _groupSeparator = ",";
    private string? _prefix;
    private string? _suffix;
    private string? _format;
    private Func<object?, string>? _formatter;

    /// <summary>初始化统计数值控件。</summary>
    public ElStatistic()
    {
        Size = new Size(220, 72);
        AccessibleRole = AccessibleRole.StaticText;
    }

    /// <summary>原始数值；支持数值、字符串、日期等，默认 null。</summary>
    [DefaultValue(null)]
    public object? Value
    {
        get => _value;
        set
        {
            _value = value;
            Invalidate();
        }
    }

    /// <summary>标题文本；null 或空字符串时不绘制标题，默认 null。</summary>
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

    /// <summary>小数位数；null 表示保留原始精度，默认 null。</summary>
    [DefaultValue(null)]
    public int? Precision
    {
        get => _precision;
        set
        {
            _precision = value;
            Invalidate();
        }
    }

    /// <summary>千分位分隔符，默认“,”；空字符串或 null 表示不使用分隔符。</summary>
    [DefaultValue(",")]
    public string? GroupSeparator
    {
        get => _groupSeparator;
        set
        {
            _groupSeparator = value;
            Invalidate();
        }
    }

    /// <summary>数值前缀文本，默认 null。</summary>
    [DefaultValue(null)]
    public string? Prefix
    {
        get => _prefix;
        set
        {
            _prefix = value;
            Invalidate();
        }
    }

    /// <summary>数值后缀文本，默认 null。</summary>
    [DefaultValue(null)]
    public string? Suffix
    {
        get => _suffix;
        set
        {
            _suffix = value;
            Invalidate();
        }
    }

    /// <summary>是否设置了非空前缀（只读，空字符串与 null 均视为未设置），对齐 WPF ElStatistic.HasPrefix。</summary>
    [Browsable(false)]
    public bool HasPrefix => !string.IsNullOrEmpty(_prefix);

    /// <summary>是否设置了非空后缀（只读，空字符串与 null 均视为未设置），对齐 WPF ElStatistic.HasSuffix。</summary>
    [Browsable(false)]
    public bool HasSuffix => !string.IsNullOrEmpty(_suffix);

    /// <summary>日期值的格式化字符串；null 使用 yyyy-MM-dd HH:mm:ss，默认 null。</summary>
    [DefaultValue(null)]
    public string? Format
    {
        get => _format;
        set
        {
            _format = value;
            Invalidate();
        }
    }

    /// <summary>自定义格式化回调；设置后优先于内置格式化，默认 null。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<object?, string>? Formatter
    {
        get => _formatter;
        set
        {
            _formatter = value;
            Invalidate();
        }
    }

    /// <summary>格式化后的数值文本（只读）。</summary>
    [Browsable(false)]
    public string FormattedValue => Formatter is not null
        ? Formatter(Value) ?? string.Empty
        : FormatValue(Value, Precision, GroupSeparator, Format);

    /// <summary>按规则格式化统计值。</summary>
    /// <param name="value">原始值；null 返回空字符串。</param>
    /// <param name="precision">小数位数；null 保留原始精度。</param>
    /// <param name="groupSeparator">千分位分隔符；空字符串或 null 不使用分隔符。</param>
    /// <param name="format">日期格式化字符串；null 使用 yyyy-MM-dd HH:mm:ss。</param>
    public static string FormatValue(object? value, int? precision, string? groupSeparator, string? format = null)
    {
        switch (value)
        {
            case null:
                return string.Empty;
            case string text:
                return text;
            case DateTime dateTime:
                return dateTime.ToString(string.IsNullOrWhiteSpace(format) ? "yyyy-MM-dd HH:mm:ss" : format, CultureInfo.InvariantCulture);
            case DateTimeOffset dateTimeOffset:
                return dateTimeOffset.ToString(string.IsNullOrWhiteSpace(format) ? "yyyy-MM-dd HH:mm:ss" : format, CultureInfo.InvariantCulture);
        }

        if (!IsNumeric(value))
        {
            return Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
        }

        decimal number;
        try
        {
            number = Convert.ToDecimal(value, CultureInfo.InvariantCulture);
        }
        catch (OverflowException)
        {
            return Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
        }

        string formatted;
        if (precision is { } digits)
        {
            var clamped = Math.Clamp(digits, 0, 20);
            number = Math.Round(number, clamped, MidpointRounding.AwayFromZero);
            formatted = number.ToString("N" + clamped.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
        }
        else
        {
            formatted = number.ToString("#,##0.############################", CultureInfo.InvariantCulture);
        }

        return string.IsNullOrEmpty(groupSeparator)
            ? formatted.Replace(",", string.Empty, StringComparison.Ordinal)
            : formatted.Replace(",", groupSeparator, StringComparison.Ordinal);
    }

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var disabled = !Enabled;
        var titleHeight = ScaleF(20);
        var y = bounds.Y;
        if (!string.IsNullOrEmpty(Title))
        {
            using var titleFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
            ElPainter.DrawText(
                g,
                Title,
                Rectangle.Round(new RectangleF(bounds.X, y, bounds.Width, titleHeight)),
                titleFont,
                disabled ? theme.Color("DisabledText") : theme.Color("TextSecondary"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            y += titleHeight + ScaleF(4);
        }

        var valueHeight = Math.Max(ScaleF(28), bounds.Bottom - y);
        using var valueFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraLarge), FontStyle.Bold, DpiScale);
        using var affixFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        var valueColor = disabled ? theme.Color("DisabledText") : theme.Color("TextPrimary");
        var affixColor = disabled ? theme.Color("DisabledText") : theme.Color("TextRegular");
        var x = bounds.X;

        if (!string.IsNullOrEmpty(Prefix))
        {
            var prefixWidth = ElPainter.MeasureText(Prefix, affixFont).Width + ScaleF(2);
            ElPainter.DrawText(
                g,
                Prefix,
                Rectangle.Round(new RectangleF(x, y, prefixWidth, valueHeight)),
                affixFont,
                affixColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            x += prefixWidth + ScaleF(2);
        }

        var text = FormattedValue;
        var textWidth = ElPainter.MeasureText(text, valueFont).Width;
        ElPainter.DrawText(
            g,
            text,
            Rectangle.Round(new RectangleF(x, y, Math.Max(0, bounds.Right - x), valueHeight)),
            valueFont,
            valueColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        x += Math.Min(textWidth, Math.Max(0, bounds.Right - x));

        if (!string.IsNullOrEmpty(Suffix))
        {
            var suffixWidth = Math.Max(0, bounds.Right - x);
            ElPainter.DrawText(
                g,
                Suffix,
                Rectangle.Round(new RectangleF(x + ScaleF(2), y, suffixWidth, valueHeight)),
                affixFont,
                affixColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }

    private static bool IsNumeric(object value) =>
        value is byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal;
}
