using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// Element Plus 风格空状态。用法：<c>&lt;el:ElEmpty Description="暂无数据" /&gt;</c>，
/// 底部操作区放在 <see cref="ContentControl.Content"/>：<c>&lt;el:ElEmpty&gt;&lt;el:ElButton Content="新建" /&gt;&lt;/el:ElEmpty&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>description</c> / <c>image</c> / <c>image-size</c> / 默认插槽：
/// <see cref="Description"/> 默认「暂无数据」；<see cref="Image"/> 指定自定义图片，为空时显示内置矢量空状态图形
/// （圆底 + Box 图标，全部走令牌并跟随主题）；底部插槽在无内容时整段收起。尺寸由 <c>ElEmpty*</c> 令牌控制。
/// </para>
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(Border))]
[TemplatePart(Name = PartImageHost, Type = typeof(FrameworkElement))]
[TemplatePart(Name = PartIllustration, Type = typeof(Border))]
[TemplatePart(Name = PartCustomImage, Type = typeof(Image))]
[TemplatePart(Name = PartDescription, Type = typeof(TextBlock))]
[TemplatePart(Name = PartExtra, Type = typeof(Border))]
[TemplatePart(Name = PartContent, Type = typeof(ContentPresenter))]
public class ElEmpty : ContentControl
{
    /// <summary>模板根元素部件名（Padding 承载 Border）。</summary>
    public const string PartRoot = "PART_Root";

    /// <summary>模板图片宿主部件名（承载内置插画或自定义图片，受 <see cref="ImageSize"/> 控制）。</summary>
    public const string PartImageHost = "PART_ImageHost";

    /// <summary>模板内置插画部件名（自定义图片为空时显示）。</summary>
    public const string PartIllustration = "PART_Illustration";

    /// <summary>模板自定义图片部件名（<see cref="Image"/> 非空时显示）。</summary>
    public const string PartCustomImage = "PART_CustomImage";

    /// <summary>模板说明文字部件名。</summary>
    public const string PartDescription = "PART_Description";

    /// <summary>模板底部操作区部件名。</summary>
    public const string PartExtra = "PART_Extra";

    /// <summary>模板底部操作区内容部件名。</summary>
    public const string PartContent = "PART_Content";

    static ElEmpty()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElEmpty), new FrameworkPropertyMetadata(typeof(ElEmpty)));
    }

    /// <summary>空状态图片尺寸（宽高，像素），默认 <see cref="double.NaN"/>（使用 <c>ElEmptyImageSize</c> 令牌）。</summary>
    public static readonly DependencyProperty ImageSizeProperty = DependencyProperty.Register(
        nameof(ImageSize),
        typeof(double),
        typeof(ElEmpty),
        new FrameworkPropertyMetadata(double.NaN, OnImageSizeChanged));

    /// <summary>说明文字，默认「暂无数据」。</summary>
    public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(
        nameof(Description),
        typeof(string),
        typeof(ElEmpty),
        new FrameworkPropertyMetadata("暂无数据"));

    /// <summary>自定义图片的拉伸方式，默认 <see cref="Stretch.Uniform"/>（对应 Element Plus 的 <c>image-style</c> 等价控制）。</summary>
    public static readonly DependencyProperty ImageStretchProperty = DependencyProperty.Register(
        nameof(ImageStretch),
        typeof(Stretch),
        typeof(ElEmpty),
        new FrameworkPropertyMetadata(Stretch.Uniform));

    /// <summary>自定义空状态图片，默认 null（使用内置矢量图形）。</summary>
    public static readonly DependencyProperty ImageProperty = DependencyProperty.Register(
        nameof(Image),
        typeof(ImageSource),
        typeof(ElEmpty),
        new FrameworkPropertyMetadata(null, OnImageChanged));

    /// <summary>空状态图片尺寸（宽高，像素），默认 <see cref="double.NaN"/>（使用 <c>ElEmptyImageSize</c> 令牌）。</summary>
    public double ImageSize
    {
        get => (double)GetValue(ImageSizeProperty);
        set => SetValue(ImageSizeProperty, value);
    }

    /// <summary>说明文字，默认「暂无数据」。</summary>
    public string? Description
    {
        get => (string?)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    /// <summary>自定义图片的拉伸方式，默认 <see cref="Stretch.Uniform"/>。</summary>
    public Stretch ImageStretch
    {
        get => (Stretch)GetValue(ImageStretchProperty);
        set => SetValue(ImageStretchProperty, value);
    }

    /// <summary>自定义空状态图片，默认 null。</summary>
    public ImageSource? Image
    {
        get => (ImageSource?)GetValue(ImageProperty);
        set => SetValue(ImageProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        ElLocale.ApplyDefaultText(this, DescriptionProperty, "el.common.empty");
        UpdateImageState();
        UpdateImageSize();
    }

    private static void OnImageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElEmpty)d).UpdateImageState();

    private static void OnImageSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElEmpty)d).UpdateImageSize();

    private void UpdateImageSize()
    {
        if (GetTemplateChild(PartImageHost) is not FrameworkElement host)
        {
            return;
        }

        var size = ImageSize;
        if (double.IsNaN(size) && TryFindResource("ElEmptyImageSize") is double token)
        {
            size = token;
        }

        if (double.IsNaN(size))
        {
            host.ClearValue(WidthProperty);
            host.ClearValue(HeightProperty);
            return;
        }

        host.Width = size;
        host.Height = size;
    }

    private void UpdateImageState()
    {
        if (GetTemplateChild(PartIllustration) is not FrameworkElement illustration ||
            GetTemplateChild(PartCustomImage) is not FrameworkElement customImage)
        {
            return;
        }

        var hasImage = Image is not null;
        illustration.Visibility = hasImage ? Visibility.Collapsed : Visibility.Visible;
        customImage.Visibility = hasImage ? Visibility.Visible : Visibility.Collapsed;
    }
}
