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
[TemplatePart(Name = PartTitle, Type = typeof(TextBlock))]
[TemplatePart(Name = PartValue, Type = typeof(TextBlock))]
[TemplatePart(Name = PartPrefix, Type = typeof(TextBlock))]
[TemplatePart(Name = PartSuffix, Type = typeof(TextBlock))]
public class ElStatistic : Control
{
    /// <summary>标题部件名。</summary>
    public const string PartTitle = "PART_Title";

    /// <summary>数值文本部件名。</summary>
    public const string PartValue = "PART_Value";

    /// <summary>前缀文本部件名。</summary>
    public const string PartPrefix = "PART_Prefix";

    /// <summary>后缀文本部件名。</summary>
    public const string PartSuffix = "PART_Suffix";

    private TextBlock? _valueText;

    /// <summary>统计数值（数值 / 字符串 / DateTime），默认 null。</summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(object), typeof(ElStatistic),
        new FrameworkPropertyMetadata(null, OnFormatInputChanged));

    /// <summary>数值格式化委托（入参为 <see cref="Value"/>，返回最终文本），默认 null（使用内置 <see cref="FormatValue"/>）。</summary>
    public static readonly DependencyProperty FormatterProperty = DependencyProperty.Register(
        nameof(Formatter), typeof(Func<object?, string>), typeof(ElStatistic),
        new FrameworkPropertyMetadata(null, OnFormatInputChanged));

    /// <summary>数值文本样式，默认 null（使用内置值样式）。</summary>
    public static readonly DependencyProperty ValueStyleProperty = DependencyProperty.Register(
        nameof(ValueStyle), typeof(Style), typeof(ElStatistic),
        new FrameworkPropertyMetadata(null, OnValueStyleChanged));

    /// <summary>前缀模板（DataContext 为 <see cref="Prefix"/>），默认 null。</summary>
    public static readonly DependencyProperty PrefixTemplateProperty = DependencyProperty.Register(
        nameof(PrefixTemplate), typeof(DataTemplate), typeof(ElStatistic),
        new FrameworkPropertyMetadata(null, OnTemplateChanged));

    /// <summary>后缀模板（DataContext 为 <see cref="Suffix"/>），默认 null。</summary>
    public static readonly DependencyProperty SuffixTemplateProperty = DependencyProperty.Register(
        nameof(SuffixTemplate), typeof(DataTemplate), typeof(ElStatistic),
        new FrameworkPropertyMetadata(null, OnTemplateChanged));

    private static readonly DependencyPropertyKey HasPrefixTemplatePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasPrefixTemplate), typeof(bool), typeof(ElStatistic), new FrameworkPropertyMetadata(false));

    private static readonly DependencyPropertyKey HasSuffixTemplatePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasSuffixTemplate), typeof(bool), typeof(ElStatistic), new FrameworkPropertyMetadata(false));

    private static readonly DependencyPropertyKey HasPrefixPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasPrefix), typeof(bool), typeof(ElStatistic), new FrameworkPropertyMetadata(false));

    private static readonly DependencyPropertyKey HasSuffixPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasSuffix), typeof(bool), typeof(ElStatistic), new FrameworkPropertyMetadata(false));

    /// <summary>是否设置了前缀模板（只读），默认 false。</summary>
    public static readonly DependencyProperty HasPrefixTemplateProperty = HasPrefixTemplatePropertyKey.DependencyProperty;

    /// <summary>是否设置了后缀模板（只读），默认 false。</summary>
    public static readonly DependencyProperty HasSuffixTemplateProperty = HasSuffixTemplatePropertyKey.DependencyProperty;

    /// <summary>是否设置了非空前缀（只读，空字符串与 null 均视为未设置），默认 false。</summary>
    public static readonly DependencyProperty HasPrefixProperty = HasPrefixPropertyKey.DependencyProperty;

    /// <summary>是否设置了非空后缀（只读，空字符串与 null 均视为未设置），默认 false。</summary>
    public static readonly DependencyProperty HasSuffixProperty = HasSuffixPropertyKey.DependencyProperty;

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

    /// <summary>数值前缀，默认 null；null 或空字符串时不占用布局（见 <see cref="HasPrefix"/>）。</summary>
    public static readonly DependencyProperty PrefixProperty = DependencyProperty.Register(
        nameof(Prefix), typeof(string), typeof(ElStatistic),
        new FrameworkPropertyMetadata(null, OnAffixChanged));

    /// <summary>数值后缀，默认 null；null 或空字符串时不占用布局（见 <see cref="HasSuffix"/>）。</summary>
    public static readonly DependencyProperty SuffixProperty = DependencyProperty.Register(
        nameof(Suffix), typeof(string), typeof(ElStatistic),
        new FrameworkPropertyMetadata(null, OnAffixChanged));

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

    /// <summary>数值格式化委托，默认 null。</summary>
    public Func<object?, string>? Formatter
    {
        get => (Func<object?, string>?)GetValue(FormatterProperty);
        set => SetValue(FormatterProperty, value);
    }

    /// <summary>数值文本样式，默认 null。</summary>
    public Style? ValueStyle
    {
        get => (Style?)GetValue(ValueStyleProperty);
        set => SetValue(ValueStyleProperty, value);
    }

    /// <summary>前缀模板，默认 null。</summary>
    public DataTemplate? PrefixTemplate
    {
        get => (DataTemplate?)GetValue(PrefixTemplateProperty);
        set => SetValue(PrefixTemplateProperty, value);
    }

    /// <summary>后缀模板，默认 null。</summary>
    public DataTemplate? SuffixTemplate
    {
        get => (DataTemplate?)GetValue(SuffixTemplateProperty);
        set => SetValue(SuffixTemplateProperty, value);
    }

    /// <summary>是否设置了前缀模板（只读）。</summary>
    public bool HasPrefixTemplate => (bool)GetValue(HasPrefixTemplateProperty);

    /// <summary>是否设置了后缀模板（只读）。</summary>
    public bool HasSuffixTemplate => (bool)GetValue(HasSuffixTemplateProperty);

    /// <summary>是否设置了非空前缀（只读，空字符串与 null 均视为未设置）。</summary>
    public bool HasPrefix => (bool)GetValue(HasPrefixProperty);

    /// <summary>是否设置了非空后缀（只读，空字符串与 null 均视为未设置）。</summary>
    public bool HasSuffix => (bool)GetValue(HasSuffixProperty);

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _valueText = GetTemplateChild(PartValue) as TextBlock;
        ApplyValueStyle();
    }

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

    private void ApplyValueStyle()
    {
        if (_valueText is null)
        {
            return;
        }

        if (ValueStyle is not null)
        {
            _valueText.Style = ValueStyle;
        }
        else
        {
            _valueText.SetResourceReference(FrameworkElement.StyleProperty, "ElStatisticValueStyle");
        }
    }

    private static void OnFormatInputChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var statistic = (ElStatistic)d;
        string text;
        try
        {
            text = statistic.Formatter is not null
                ? statistic.Formatter(statistic.Value) ?? string.Empty
                : FormatValue(statistic.Value, statistic.Precision, statistic.GroupSeparator, statistic.Format);
        }
        catch (Exception)
        {
            // Formatter 或格式串抛错时退化为内置默认格式，避免在属性变更回调中向外抛异常
            try
            {
                text = FormatValue(statistic.Value, statistic.Precision, statistic.GroupSeparator, null);
            }
            catch (Exception)
            {
                text = string.Empty;
            }
        }

        statistic.SetValue(FormattedValuePropertyKey, text);
    }

    private static void OnAffixChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var statistic = (ElStatistic)d;
        statistic.SetValue(HasPrefixPropertyKey, !string.IsNullOrEmpty(statistic.Prefix));
        statistic.SetValue(HasSuffixPropertyKey, !string.IsNullOrEmpty(statistic.Suffix));
    }

    private static void OnValueStyleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElStatistic)d).ApplyValueStyle();

    private static void OnTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var statistic = (ElStatistic)d;
        statistic.SetValue(HasPrefixTemplatePropertyKey, statistic.PrefixTemplate is not null);
        statistic.SetValue(HasSuffixTemplatePropertyKey, statistic.SuffixTemplate is not null);
    }
}
