using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>
/// Element Plus 风格键盘按键（keycap）。用法：<c>&lt;el:ElKbd Text="Ctrl" /&gt;</c>。
/// <para>
/// 对应用户习惯的快捷键展示：键帽通过 <c>PART_Root</c> 的边框与底部加厚描边模拟按键厚度，
/// 字体使用等宽字体令牌；尺寸走 <see cref="Size"/> 或祖先的 <see cref="ElSizeScope.SizeProperty"/>，三档高度 18 / 22 / 26。
/// </para>
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(Border))]
[TemplatePart(Name = PartText, Type = typeof(TextBlock))]
public class ElKbd : Control
{
    /// <summary>模板根元素部件名（负责键帽背景、边框与圆角）。</summary>
    public const string PartRoot = "PART_Root";

    /// <summary>模板按键文字部件名。</summary>
    public const string PartText = "PART_Text";

    /// <summary>按键文本，默认空字符串。</summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text),
        typeof(string),
        typeof(ElKbd),
        new FrameworkPropertyMetadata(string.Empty));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElKbd));

    static ElKbd()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElKbd), new FrameworkPropertyMetadata(typeof(ElKbd)));
    }

    /// <summary>按键文本，默认空字符串。</summary>
    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public ElSize? Size
    {
        get => (ElSize?)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _ = GetTemplateChild(PartRoot);
        _ = GetTemplateChild(PartText);
    }
}
