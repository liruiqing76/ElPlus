using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>
/// Element Plus 风格段落。用法：<c>&lt;el:ElParagraph&gt;一段文字&lt;/el:ElParagraph&gt;</c>。
/// <para>
/// 继承自 <see cref="TextBlock"/>，默认自动换行；支持 <see cref="Size"/> 三档字号（13 / 14 / 18）
/// 与 <see cref="Truncated"/> 单行省略。文字色默认 <c>ElBrushTextRegular</c>，可用 <c>Foreground</c> 覆盖。
/// </para>
/// </summary>
public class ElParagraph : TextBlock
{
    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElParagraph));

    /// <summary>是否单行省略（超出宽度显示 … 且不换行），默认 false。</summary>
    public static readonly DependencyProperty TruncatedProperty = DependencyProperty.Register(
        nameof(Truncated),
        typeof(bool),
        typeof(ElParagraph),
        new FrameworkPropertyMetadata(false));

    /// <summary>
    /// 控件尺寸，对应 Element Plus 的 size；未设置（null）时继承 <see cref="ElSizeScope"/> 作用域，
    /// 最终回退到 <see cref="ElSize.Default"/>。
    /// </summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <summary>是否单行省略，默认 false。</summary>
    public bool Truncated
    {
        get => (bool)GetValue(TruncatedProperty);
        set => SetValue(TruncatedProperty, value);
    }
}
