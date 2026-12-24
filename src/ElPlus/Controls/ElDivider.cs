using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>分割线方向，对应 Element Plus <c>el-divider</c> 的 <c>direction</c>。</summary>
public enum ElDividerDirection
{
    /// <summary>水平分割线（默认），可承载文字。</summary>
    Horizontal,

    /// <summary>垂直分割线，只画线不显示文字。</summary>
    Vertical,
}

/// <summary>分割线线型，对应 Element Plus <c>el-divider</c> 的 <c>border-style</c>。</summary>
public enum ElDividerBorderStyle
{
    /// <summary>实线（默认）。</summary>
    Solid,

    /// <summary>虚线。</summary>
    Dashed,

    /// <summary>点线。</summary>
    Dotted,
}

/// <summary>分割线文字位置，对应 Element Plus <c>el-divider</c> 的 <c>content-position</c>。</summary>
public enum ElDividerContentPosition
{
    /// <summary>文字靠左。</summary>
    Left,

    /// <summary>文字居中（默认）。</summary>
    Center,

    /// <summary>文字靠右。</summary>
    Right,
}

/// <summary>
/// Element Plus 风格分割线。用法：<c>&lt;el:ElDivider /&gt;</c> 或
/// <c>&lt;el:ElDivider ContentPosition="Left"&gt;标题&lt;/el:ElDivider&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>direction</c> / <c>content-position</c> / <c>border-style</c>；<see cref="ContentControl.Content"/> 是线中间的文字。
/// 线色取 <c>BorderBrush</c>（默认 <c>ElBrushBorderLight</c>），文字遮罩底色取 <c>Background</c>
/// （默认 <c>ElBrushBgBase</c>，与页面底色一致时文字两侧的分割线会被自然断开）。
/// </para>
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(Grid))]
[TemplatePart(Name = PartLine, Type = typeof(System.Windows.Shapes.Rectangle))]
[TemplatePart(Name = PartContentMask, Type = typeof(Border))]
[TemplatePart(Name = PartContent, Type = typeof(ContentPresenter))]
public class ElDivider : ContentControl
{
    /// <summary>模板根元素部件名（Grid）。</summary>
    public const string PartRoot = "PART_Root";

    /// <summary>模板分割线部件名（细条 Rectangle，横向时 1px 高、纵向时 1px 宽）。</summary>
    public const string PartLine = "PART_Line";

    /// <summary>模板文字遮罩部件名（带页面底色的 Border，盖住其后的分割线）。</summary>
    public const string PartContentMask = "PART_ContentMask";

    /// <summary>模板文字部件名。</summary>
    public const string PartContent = "PART_Content";

    static ElDivider()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElDivider), new FrameworkPropertyMetadata(typeof(ElDivider)));
    }

    /// <summary>分割线方向，默认 <see cref="ElDividerDirection.Horizontal"/>。</summary>
    public static readonly DependencyProperty DirectionProperty = DependencyProperty.Register(
        nameof(Direction),
        typeof(ElDividerDirection),
        typeof(ElDivider),
        new FrameworkPropertyMetadata(ElDividerDirection.Horizontal));

    /// <summary>分割线线型，默认 <see cref="ElDividerBorderStyle.Solid"/>。</summary>
    public static readonly DependencyProperty BorderStyleProperty = DependencyProperty.Register(
        nameof(BorderStyle),
        typeof(ElDividerBorderStyle),
        typeof(ElDivider),
        new FrameworkPropertyMetadata(ElDividerBorderStyle.Solid));

    /// <summary>文字位置，默认 <see cref="ElDividerContentPosition.Center"/>。</summary>
    public static readonly DependencyProperty ContentPositionProperty = DependencyProperty.Register(
        nameof(ContentPosition),
        typeof(ElDividerContentPosition),
        typeof(ElDivider),
        new FrameworkPropertyMetadata(ElDividerContentPosition.Center));

    /// <summary>分割线方向，默认 <see cref="ElDividerDirection.Horizontal"/>。</summary>
    public ElDividerDirection Direction
    {
        get => (ElDividerDirection)GetValue(DirectionProperty);
        set => SetValue(DirectionProperty, value);
    }

    /// <summary>分割线线型，默认 <see cref="ElDividerBorderStyle.Solid"/>。</summary>
    public ElDividerBorderStyle BorderStyle
    {
        get => (ElDividerBorderStyle)GetValue(BorderStyleProperty);
        set => SetValue(BorderStyleProperty, value);
    }

    /// <summary>文字位置，默认 <see cref="ElDividerContentPosition.Center"/>。</summary>
    public ElDividerContentPosition ContentPosition
    {
        get => (ElDividerContentPosition)GetValue(ContentPositionProperty);
        set => SetValue(ContentPositionProperty, value);
    }
}
