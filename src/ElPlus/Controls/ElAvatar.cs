using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ElPlus;

/// <summary>头像形状，对应 Element Plus <c>el-avatar</c> 的 <c>shape</c>。</summary>
public enum ElAvatarShape
{
    /// <summary>圆形（默认）。</summary>
    Circle,

    /// <summary>方形（小圆角）。</summary>
    Square,
}

/// <summary>
/// Element Plus 风格头像。用法：<c>&lt;el:ElAvatar&gt;张&lt;/el:ElAvatar&gt;</c>、
/// <c>&lt;el:ElAvatar Icon="{x:Static icons:ElIcons.UserFilled}" /&gt;</c> 或 <c>&lt;el:ElAvatar Source="{Binding Photo}" /&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>shape</c> / <c>src</c> / <c>icon</c> / <c>size</c>（三档 24 / 40 / 56，元素尺寸与字号同步切换）。
/// <c>Content</c> 是文字或自定义内容；<see cref="Source"/> 以 <see cref="ImageBrush"/> 形式铺在圆角底上（UniformToFill 裁切），
/// 自然跟随圆角 / 圆形轮廓；<see cref="Icon"/> 是矢量图标（取 <c>ElIcons</c>）。
/// </para>
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(Border))]
[TemplatePart(Name = PartImage, Type = typeof(Border))]
[TemplatePart(Name = PartContent, Type = typeof(ContentPresenter))]
public class ElAvatar : ContentControl
{
    /// <summary>模板根元素部件名（圆角底 Border）。</summary>
    public const string PartRoot = "PART_Root";

    /// <summary>模板图片层部件名（以 ImageBrush 作为 Background 的 Border）。</summary>
    public const string PartImage = "PART_Image";

    /// <summary>模板内容部件名。</summary>
    public const string PartContent = "PART_Content";

    static ElAvatar()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElAvatar), new FrameworkPropertyMetadata(typeof(ElAvatar)));
    }

    /// <summary>头像形状，默认 <see cref="ElAvatarShape.Circle"/>。</summary>
    public static readonly DependencyProperty ShapeProperty = DependencyProperty.Register(
        nameof(Shape),
        typeof(ElAvatarShape),
        typeof(ElAvatar),
        new FrameworkPropertyMetadata(ElAvatarShape.Circle));

    /// <summary>头像图片源，默认 null（不显示图片）。</summary>
    public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
        nameof(Source),
        typeof(ImageSource),
        typeof(ElAvatar),
        new FrameworkPropertyMetadata(null));

    /// <summary>头像图标几何数据（取自 <see cref="Icons.ElIcons"/>），默认 null。</summary>
    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon),
        typeof(Geometry),
        typeof(ElAvatar),
        new FrameworkPropertyMetadata(null));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElAvatar));

    /// <summary>头像形状，默认 <see cref="ElAvatarShape.Circle"/>。</summary>
    public ElAvatarShape Shape
    {
        get => (ElAvatarShape)GetValue(ShapeProperty);
        set => SetValue(ShapeProperty, value);
    }

    /// <summary>头像图片源，默认 null；铺满圆角轮廓并按 UniformToFill 裁切。</summary>
    public ImageSource? Source
    {
        get => (ImageSource?)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    /// <summary>头像图标几何数据，默认 null。</summary>
    public Geometry? Icon
    {
        get => (Geometry?)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>
    /// 控件尺寸，对应 Element Plus 的 size；未设置（null）时继承 <see cref="ElSizeScope"/> 作用域，
    /// 最终回退到 <see cref="ElSize.Default"/>。
    /// </summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }
}
