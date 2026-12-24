using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ElPlus.Icons;

namespace ElPlus;

/// <summary>结果图标类型，对应 Element Plus <c>el-result</c> 的 <c>icon</c>。</summary>
public enum ElResultIcon
{
    /// <summary>成功（对勾）。</summary>
    Success,

    /// <summary>警告（叹号三角）。</summary>
    Warning,

    /// <summary>信息（默认）。</summary>
    Info,

    /// <summary>错误（叉）。</summary>
    Error,
}

/// <summary>
/// Element Plus 风格结果页。用法：<c>&lt;el:ElResult Icon="Success" Title="提交成功" SubTitle="订单已创建"&gt;&lt;el:ElButton Content="返回" /&gt;&lt;/el:ElResult&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>icon</c> / <c>title</c> / <c>sub-title</c> / 默认插槽：
/// <see cref="Icon"/> 决定大图标与语义色（Success / Warning / Info / Error），
/// <see cref="Title"/> / <see cref="SubTitle"/> 为空时对应行收起，<see cref="ContentControl.Content"/> 是底部操作区。
/// </para>
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(Border))]
[TemplatePart(Name = PartIcon, Type = typeof(ElIcon))]
[TemplatePart(Name = PartTitle, Type = typeof(TextBlock))]
[TemplatePart(Name = PartSubTitle, Type = typeof(TextBlock))]
[TemplatePart(Name = PartExtra, Type = typeof(Border))]
[TemplatePart(Name = PartContent, Type = typeof(ContentPresenter))]
public class ElResult : ContentControl
{
    /// <summary>模板根元素部件名（Padding 承载 Border）。</summary>
    public const string PartRoot = "PART_Root";

    /// <summary>模板大图标部件名。</summary>
    public const string PartIcon = "PART_Icon";

    /// <summary>模板标题部件名。</summary>
    public const string PartTitle = "PART_Title";

    /// <summary>模板副标题部件名。</summary>
    public const string PartSubTitle = "PART_SubTitle";

    /// <summary>模板底部操作区部件名。</summary>
    public const string PartExtra = "PART_Extra";

    /// <summary>模板底部操作区内容部件名。</summary>
    public const string PartContent = "PART_Content";

    static ElResult()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElResult), new FrameworkPropertyMetadata(typeof(ElResult)));
    }

    /// <summary>结果图标类型，默认 <see cref="ElResultIcon.Info"/>。</summary>
    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon),
        typeof(ElResultIcon),
        typeof(ElResult),
        new FrameworkPropertyMetadata(ElResultIcon.Info, OnIconChanged));

    /// <summary>自定义大图标几何数据，默认 null（使用 <see cref="Icon"/> 对应的内置图标）。</summary>
    public static readonly DependencyProperty CustomIconProperty = DependencyProperty.Register(
        nameof(CustomIcon),
        typeof(Geometry),
        typeof(ElResult),
        new FrameworkPropertyMetadata(null, OnIconChanged));

    /// <summary>标题文字，默认 null（收起）。</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title),
        typeof(string),
        typeof(ElResult),
        new FrameworkPropertyMetadata(null));

    /// <summary>副标题文字，默认 null（收起）。</summary>
    public static readonly DependencyProperty SubTitleProperty = DependencyProperty.Register(
        nameof(SubTitle),
        typeof(string),
        typeof(ElResult),
        new FrameworkPropertyMetadata(null));

    /// <summary>结果图标类型，默认 <see cref="ElResultIcon.Info"/>。</summary>
    public ElResultIcon Icon
    {
        get => (ElResultIcon)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>标题文字，默认 null。</summary>
    public string? Title
    {
        get => (string?)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>副标题文字，默认 null。</summary>
    public string? SubTitle
    {
        get => (string?)GetValue(SubTitleProperty);
        set => SetValue(SubTitleProperty, value);
    }

    /// <summary>自定义大图标几何数据，默认 null（使用 <see cref="Icon"/> 对应的内置图标）。</summary>
    public Geometry? CustomIcon
    {
        get => (Geometry?)GetValue(CustomIconProperty);
        set => SetValue(CustomIconProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateIcon();
    }

    private static void OnIconChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElResult)d).UpdateIcon();

    private void UpdateIcon()
    {
        if (GetTemplateChild(PartIcon) is not ElIcon icon)
        {
            return;
        }

        icon.Data = CustomIcon ?? Icon switch
        {
            ElResultIcon.Success => ElIcons.CircleCheckFilled,
            ElResultIcon.Warning => ElIcons.WarningFilled,
            ElResultIcon.Error => ElIcons.CircleCloseFilled,
            _ => ElIcons.InfoFilled,
        };
    }
}
