using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>骨架屏占位项形态，对应 Element Plus <c>el-skeleton-item</c> 的 <c>variant</c>。</summary>
public enum ElSkeletonVariant
{
    /// <summary>段落行：宽 100%、高 16（默认）。</summary>
    P,

    /// <summary>文本行：宽 100%、高 13（font-size-small）。</summary>
    Text,

    /// <summary>一级标题占位：宽 100%、高 20。</summary>
    H1,

    /// <summary>三级标题占位：宽 100%、高 18。</summary>
    H3,

    /// <summary>五级标题占位：宽 100%、高 16。</summary>
    H5,

    /// <summary>说明文字占位：宽 100%、高 12。</summary>
    Caption,

    /// <summary>按钮占位：64 × 40。</summary>
    Button,

    /// <summary>图片占位：尺寸由外部指定，中心显示图片图标。</summary>
    Image,

    /// <summary>圆形占位：40 × 40 正圆。</summary>
    Circle,

    /// <summary>矩形占位：同 <see cref="P"/>，高度可自行指定。</summary>
    Rect,
}

/// <summary>
/// 骨架屏占位项。用法：<c>&lt;el:ElSkeletonItem Variant="Circle" /&gt;</c> 或
/// <c>&lt;el:ElSkeletonItem Variant="Image" Width="200" Height="120" /&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>el-skeleton-item</c>：<see cref="Variant"/> 决定默认宽高与圆角；
/// 背景取 <c>ElBrushFill</c>（相当于 <c>--el-skeleton-color</c>）。
/// 放进 <see cref="ElSkeleton.SkeletonContent"/> 并在外层开启 <c>Animated</c> 即可获得脉动动画。
/// </para>
/// </summary>
public class ElSkeletonItem : Control
{
    static ElSkeletonItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElSkeletonItem), new FrameworkPropertyMetadata(typeof(ElSkeletonItem)));
    }

    /// <summary>占位形态，默认 <see cref="ElSkeletonVariant.P"/>。</summary>
    public static readonly DependencyProperty VariantProperty = DependencyProperty.Register(
        nameof(Variant),
        typeof(ElSkeletonVariant),
        typeof(ElSkeletonItem),
        new FrameworkPropertyMetadata(ElSkeletonVariant.P, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>占位形态，默认 <see cref="ElSkeletonVariant.P"/>。</summary>
    public ElSkeletonVariant Variant
    {
        get => (ElSkeletonVariant)GetValue(VariantProperty);
        set => SetValue(VariantProperty, value);
    }
}
