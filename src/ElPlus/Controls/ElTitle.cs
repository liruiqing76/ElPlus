using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>标题级别，对应 Element Plus <c>el-title</c> 的 <c>level</c>（h1 ~ h6）。</summary>
public enum ElTitleLevel
{
    /// <summary>一级标题，20px。</summary>
    H1,

    /// <summary>二级标题，18px。</summary>
    H2,

    /// <summary>三级标题，16px。</summary>
    H3,

    /// <summary>四级标题，14px。</summary>
    H4,

    /// <summary>五级标题，13px。</summary>
    H5,

    /// <summary>六级标题，12px。</summary>
    H6,
}

/// <summary>
/// Element Plus 风格标题。用法：<c>&lt;el:ElTitle Level="H2"&gt;标题&lt;/el:ElTitle&gt;</c>。
/// <para>
/// 继承自 <see cref="TextBlock"/>；六档级别由隐式样式触发器映射到 <c>ElTitleFontSize1..6</c> 令牌
/// （20 / 18 / 16 / 14 / 13 / 12），字重与文字色取 <c>ElTitleFontWeight</c> 与 <c>ElBrushTextPrimary</c>。
/// </para>
/// </summary>
public class ElTitle : TextBlock
{
    /// <summary>标题级别，默认 <see cref="ElTitleLevel.H1"/>。</summary>
    public static readonly DependencyProperty LevelProperty = DependencyProperty.Register(
        nameof(Level),
        typeof(ElTitleLevel),
        typeof(ElTitle),
        new FrameworkPropertyMetadata(ElTitleLevel.H1));

    /// <summary>标题级别，默认 <see cref="ElTitleLevel.H1"/>。</summary>
    public ElTitleLevel Level
    {
        get => (ElTitleLevel)GetValue(LevelProperty);
        set => SetValue(LevelProperty, value);
    }
}
