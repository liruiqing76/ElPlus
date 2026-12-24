using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>徽标类型（配色），对应 Element Plus <c>el-badge</c> 的 <c>type</c>。</summary>
public enum ElBadgeType
{
    /// <summary>主色。</summary>
    Primary,

    /// <summary>成功色。</summary>
    Success,

    /// <summary>警告色。</summary>
    Warning,

    /// <summary>危险色（默认，红色）。</summary>
    Danger,

    /// <summary>信息色。</summary>
    Info,
}

/// <summary>
/// Element Plus 风格徽标。用法：<c>&lt;el:ElBadge Value="12"&gt;&lt;el:ElButton Content="消息" /&gt;&lt;/el:ElBadge&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>value</c> / <c>max</c> / <c>is-dot</c> / <c>hidden</c> / <c>type</c> / <c>show-zero</c>：
/// <c>Content</c> 是被标记的内容，数字徽标叠在内容右上角；没有内容时徽标居中独立显示。
/// <see cref="Value"/> 为数字且大于 <see cref="Max"/> 时显示 <c>{Max}+</c>；<see cref="ShowZero"/> 为 false 时 0 值隐藏。
/// 显示文案与显隐由 C# 计算到只读属性 <see cref="DisplayValue"/> / <see cref="IsBadgeVisible"/>，外观全部走模板与样式触发器。
/// <see cref="Offset"/> 对应 Element Plus 的 <c>offset</c>（相对默认位置的像素偏移，默认 (0, 0)）。
/// </para>
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(Grid))]
[TemplatePart(Name = PartBadge, Type = typeof(Border))]
[TemplatePart(Name = PartValue, Type = typeof(TextBlock))]
public class ElBadge : ContentControl
{
    /// <summary>模板根元素部件名（Grid，同时承载内容与徽标）。</summary>
    public const string PartRoot = "PART_Root";

    /// <summary>模板徽标部件名（圆角底）。</summary>
    public const string PartBadge = "PART_Badge";

    /// <summary>模板徽标文字部件名。</summary>
    public const string PartValue = "PART_Value";

    private static readonly DependencyPropertyKey DisplayValuePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(DisplayValue),
        typeof(string),
        typeof(ElBadge),
        new FrameworkPropertyMetadata(string.Empty));

    private static readonly DependencyPropertyKey IsBadgeVisiblePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsBadgeVisible),
        typeof(bool),
        typeof(ElBadge),
        new FrameworkPropertyMetadata(false));

    /// <summary>徽标显示文案（只读，由 <see cref="Value"/> / <see cref="Max"/> / <see cref="ShowZero"/> 推导）。</summary>
    public static readonly DependencyProperty DisplayValueProperty = DisplayValuePropertyKey.DependencyProperty;

    /// <summary>徽标是否显示（只读，由 <see cref="Hidden"/> / <see cref="IsDot"/> / <see cref="Value"/> 推导）。</summary>
    public static readonly DependencyProperty IsBadgeVisibleProperty = IsBadgeVisiblePropertyKey.DependencyProperty;

    static ElBadge()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElBadge), new FrameworkPropertyMetadata(typeof(ElBadge)));
    }

    /// <summary>徽标值（数字或文本），默认 null（不显示，除非 <see cref="IsDot"/> 为 true）。</summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(object),
        typeof(ElBadge),
        new FrameworkPropertyMetadata(null, OnDisplayChanged));

    /// <summary>数字上限，超过时显示 <c>{Max}+</c>，默认 99。</summary>
    public static readonly DependencyProperty MaxProperty = DependencyProperty.Register(
        nameof(Max),
        typeof(int),
        typeof(ElBadge),
        new FrameworkPropertyMetadata(99, OnDisplayChanged));

    /// <summary>值为 0 时是否显示，默认 true。</summary>
    public static readonly DependencyProperty ShowZeroProperty = DependencyProperty.Register(
        nameof(ShowZero),
        typeof(bool),
        typeof(ElBadge),
        new FrameworkPropertyMetadata(true, OnDisplayChanged));

    /// <summary>是否整体隐藏，默认 false。</summary>
    public static readonly DependencyProperty HiddenProperty = DependencyProperty.Register(
        nameof(Hidden),
        typeof(bool),
        typeof(ElBadge),
        new FrameworkPropertyMetadata(false, OnDisplayChanged));

    /// <summary>是否显示为小红点（不显示文字），默认 false。</summary>
    public static readonly DependencyProperty IsDotProperty = DependencyProperty.Register(
        nameof(IsDot),
        typeof(bool),
        typeof(ElBadge),
        new FrameworkPropertyMetadata(false, OnDisplayChanged));

    /// <summary>徽标类型（配色），默认 <see cref="ElBadgeType.Danger"/>。</summary>
    public static readonly DependencyProperty TypeProperty = DependencyProperty.Register(
        nameof(Type),
        typeof(ElBadgeType),
        typeof(ElBadge),
        new FrameworkPropertyMetadata(ElBadgeType.Danger));

    /// <summary>徽标相对默认位置的偏移（X / Y，像素），默认 (0, 0)。</summary>
    public static readonly DependencyProperty OffsetProperty = DependencyProperty.Register(
        nameof(Offset),
        typeof(Point),
        typeof(ElBadge),
        new FrameworkPropertyMetadata(new Point(0, 0)));

    /// <summary>徽标值（数字或文本），默认 null。</summary>
    public object? Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>数字上限，默认 99。</summary>
    public int Max
    {
        get => (int)GetValue(MaxProperty);
        set => SetValue(MaxProperty, value);
    }

    /// <summary>值为 0 时是否显示，默认 true。</summary>
    public bool ShowZero
    {
        get => (bool)GetValue(ShowZeroProperty);
        set => SetValue(ShowZeroProperty, value);
    }

    /// <summary>是否整体隐藏，默认 false。</summary>
    public bool Hidden
    {
        get => (bool)GetValue(HiddenProperty);
        set => SetValue(HiddenProperty, value);
    }

    /// <summary>是否显示为小红点，默认 false。</summary>
    public bool IsDot
    {
        get => (bool)GetValue(IsDotProperty);
        set => SetValue(IsDotProperty, value);
    }

    /// <summary>徽标类型（配色），默认 <see cref="ElBadgeType.Danger"/>。</summary>
    public ElBadgeType Type
    {
        get => (ElBadgeType)GetValue(TypeProperty);
        set => SetValue(TypeProperty, value);
    }

    /// <summary>徽标相对默认位置的偏移（X / Y，像素），默认 (0, 0)。</summary>
    public Point Offset
    {
        get => (Point)GetValue(OffsetProperty);
        set => SetValue(OffsetProperty, value);
    }

    /// <summary>徽标显示文案（只读）。</summary>
    public string DisplayValue => (string)GetValue(DisplayValueProperty);

    /// <summary>徽标是否显示（只读）。</summary>
    public bool IsBadgeVisible => (bool)GetValue(IsBadgeVisibleProperty);

    private static void OnDisplayChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElBadge)d).UpdateDisplay();

    private void UpdateDisplay()
    {
        var text = string.Empty;
        var hasValue = false;
        if (Value is not null)
        {
            if (TryGetNumber(Value, out var number))
            {
                if (number == 0 && !ShowZero)
                {
                    hasValue = false;
                }
                else if (number > Max)
                {
                    text = $"{Max}+";
                    hasValue = true;
                }
                else
                {
                    text = number == Math.Floor(number)
                        ? ((long)number).ToString(CultureInfo.InvariantCulture)
                        : number.ToString("0.##", CultureInfo.InvariantCulture);
                    hasValue = true;
                }
            }
            else
            {
                text = Value.ToString() ?? string.Empty;
                hasValue = text.Length > 0;
            }
        }

        SetValue(DisplayValuePropertyKey, text);
        SetValue(IsBadgeVisiblePropertyKey, !Hidden && (IsDot || hasValue));
    }

    private static bool TryGetNumber(object value, out double number)
    {
        number = 0;
        if (value is string text)
        {
            // XAML 里写 Value="105" 时依赖属性（object）拿到的是字符串；按数字解析才能享受 Max / ShowZero 语义
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number);
        }

        if (value is IConvertible)
        {
            try
            {
                number = Convert.ToDouble(value, CultureInfo.InvariantCulture);
                return true;
            }
            catch (Exception ex) when (ex is FormatException or InvalidCastException or OverflowException)
            {
                return false;
            }
        }

        return false;
    }
}
