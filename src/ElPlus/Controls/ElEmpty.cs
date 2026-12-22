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
[TemplatePart(Name = PartIllustration, Type = typeof(Border))]
[TemplatePart(Name = PartCustomImage, Type = typeof(Image))]
[TemplatePart(Name = PartDescription, Type = typeof(TextBlock))]
[TemplatePart(Name = PartExtra, Type = typeof(Border))]
[TemplatePart(Name = PartContent, Type = typeof(ContentPresenter))]
public class ElEmpty : ContentControl
{
    /// <summary>模板根元素部件名（Padding 承载 Border）。</summary>
    public const string PartRoot = "PART_Root";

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

    /// <summary>说明文字，默认「暂无数据」。</summary>
    public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(
        nameof(Description),
        typeof(string),
        typeof(ElEmpty),
        new FrameworkPropertyMetadata("暂无数据"));

    /// <summary>自定义空状态图片，默认 null（使用内置矢量图形）。</summary>
    public static readonly DependencyProperty ImageProperty = DependencyProperty.Register(
        nameof(Image),
        typeof(ImageSource),
        typeof(ElEmpty),
        new FrameworkPropertyMetadata(null, OnImageChanged));

    /// <summary>说明文字，默认「暂无数据」。</summary>
    public string? Description
    {
        get => (string?)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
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
        UpdateImageState();
    }

    private static void OnImageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElEmpty)d).UpdateImageState();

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
