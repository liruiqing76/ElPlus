using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>
/// Element Plus 风格统计数值。用法：<c>&lt;el:ElStatistic Title="用户数" Value="123456" Precision="0" GroupSeparator="," /&gt;</c>。
/// <para>
/// 对应 Element Plus <c>el-statistic</c>：支持标题、前缀、后缀、精度、千分位分隔符与日期格式（<see cref="Format"/>）；
/// 数值格式化规则由纯函数 <see cref="FormatValue"/> 提供，便于测试。
/// </para>
/// </summary>
public class ElStatistic : Control
{
    /// <summary>统计数值（数值 / 字符串 / DateTime），默认 null。</summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(object), typeof(ElStatistic),
        new FrameworkPropertyMetadata(null, OnFormatInputChanged));

    /// <summary>标题文本，默认 null。</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(ElStatistic), new FrameworkPropertyMetadata(null));

    /// <summary>数值小数位数；null 表示保留原始精度，默认 null。</summary>
    public static readonly DependencyProperty PrecisionProperty = DependencyProperty.Register(
        nameof(Precision), typeof(int?), typeof(ElStatistic),
        new FrameworkPropertyMetadata(null, OnFormatInputChanged));

    /// <summary>千分位分隔符，默认 “,”；空字符串或 null 表示不使用分隔符。</summary>
    public static readonly DependencyProperty GroupSeparatorProperty = DependencyProperty.Register(
        nameof(GroupSeparator), typeof(string), typeof(ElStatistic),
        new FrameworkPropertyMetadata(",", OnFormatInputChanged));

    /// <summary>数值前缀，默认 null。</summary>
    public static readonly DependencyProperty PrefixProperty = DependencyProperty.Register(
        nameof(Prefix), typeof(string), typeof(ElStatistic), new FrameworkPropertyMetadata(null));

    /// <summary>数值后缀，默认 null。</summary>
    public static readonly DependencyProperty SuffixProperty = DependencyProperty.Register(
        nameof(Suffix), typeof(string), typeof(ElStatistic), new FrameworkPropertyMetadata(null));

    /// <summary>DateTime 值的格式化字符串，默认 null（使用 <c>yyyy-MM-dd HH:mm:ss</c>）。</summary>
    public static readonly DependencyProperty FormatProperty = DependencyProperty.Register(
        nameof(Format), typeof(string), typeof(ElStatistic),
        new FrameworkPropertyMetadata(null, OnFormatInputChanged));

    private static readonly DependencyPropertyKey FormattedValuePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(FormattedValue), typeof(string), typeof(ElStatistic), new FrameworkPropertyMetadata(string.Empty));

    /// <summary>格式化后的数值文本（只读）。</summary>
    public static readonly DependencyProperty FormattedValueProperty = FormattedValuePropertyKey.DependencyProperty;

    static ElStatistic()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElStatistic), new FrameworkPropertyMetadata(typeof(ElStatistic)));
    }

    /// <summary>统计数值，默认 null。</summary>
    public object? Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>标题文本，默认 null。</summary>
    public string? Title
    {
        get => (string?)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>数值小数位数；null 表示保留原始精度，默认 null。</summary>
    public int? Precision
    {
        get => (int?)GetValue(PrecisionProperty);
        set => SetValue(PrecisionProperty, value);
    }

    /// <summary>千分位分隔符，默认 “,”。</summary>
    public string? GroupSeparator
    {
        get => (string?)GetValue(GroupSeparatorProperty);
        set => SetValue(GroupSeparatorProperty, value);
    }

    /// <summary>数值前缀，默认 null。</summary>
    public string? Prefix
    {
        get => (string?)GetValue(PrefixProperty);
        set => SetValue(PrefixProperty, value);
    }

    /// <summary>数值后缀，默认 null。</summary>
    public string? Suffix
    {
        get => (string?)GetValue(SuffixProperty);
        set => SetValue(SuffixProperty, value);
    }

    /// <summary>DateTime 值的格式化字符串，默认 null。</summary>
    public string? Format
    {
        get => (string?)GetValue(FormatProperty);
        set => SetValue(FormatProperty, value);
    }

    /// <summary>格式化后的数值文本（只读）。</summary>
    public string FormattedValue => (string?)GetValue(FormattedValueProperty) ?? string.Empty;

    /// <summary>
    /// 格式化统计数值（纯函数）。
    /// 数值按 <paramref name="precision"/> 四舍五入并使用 <paramref name="groupSeparator"/> 分组；
    /// <see cref="DateTime"/> 按 <paramref name="format"/> 格式化；字符串原样返回；null 返回空字符串。
    /// </summary>
    /// <param name="value">原始值。</param>
    /// <param name="precision">小数位数；null 表示保留原始精度。</param>
    /// <param name="groupSeparator">千分位分隔符；空或 null 表示不使用分隔符。</param>
    /// <param name="format">日期格式字符串；null 使用默认格式。</param>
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

    private static bool IsNumeric(object value) =>
        value is byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal;

    private static void OnFormatInputChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var statistic = (ElStatistic)d;
        statistic.SetValue(
            FormattedValuePropertyKey,
            FormatValue(statistic.Value, statistic.Precision, statistic.GroupSeparator, statistic.Format));
    }
}
