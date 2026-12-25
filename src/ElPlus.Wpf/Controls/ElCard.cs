using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>卡片阴影策略，对应 Element Plus <c>el-card</c> 的 <c>shadow</c>。</summary>
public enum ElCardShadow
{
    /// <summary>始终显示阴影（默认）。</summary>
    Always,

    /// <summary>悬停时才显示阴影。</summary>
    Hover,

    /// <summary>从不显示阴影。</summary>
    Never,
}

/// <summary>
/// Element Plus 风格卡片。用法：<c>&lt;el:ElCard Header="卡片标题"&gt;内容&lt;/el:ElCard&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>header</c> / <c>shadow</c> / <c>body-style</c>：
/// <see cref="Header"/> 为卡片头部（可为任意对象，配合 <see cref="HeaderTemplate"/> 可做富内容），为 null 时头部整段收起；
/// <c>Content</c> 为卡片主体。阴影画在独立的底层 Border 上，不栅格化正文文字。
/// </para>
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(Grid))]
[TemplatePart(Name = PartShadow, Type = typeof(Border))]
[TemplatePart(Name = PartSurface, Type = typeof(Border))]
[TemplatePart(Name = PartHeader, Type = typeof(Border))]
[TemplatePart(Name = PartBody, Type = typeof(ContentPresenter))]
public class ElCard : ContentControl
{
    /// <summary>模板根元素部件名（Grid，叠放阴影层与表面层）。</summary>
    public const string PartRoot = "PART_Root";

    /// <summary>模板阴影层部件名（只负责绘制投影，不含正文，避免文字被 Effect 栅格化）。</summary>
    public const string PartShadow = "PART_Shadow";

    /// <summary>模板卡片表面部件名（圆角 + 边框）。</summary>
    public const string PartSurface = "PART_Surface";

    /// <summary>模板头部部件名（Border，含底部分隔线与内边距）。</summary>
    public const string PartHeader = "PART_Header";

    /// <summary>模板主体部件名。</summary>
    public const string PartBody = "PART_Body";

    static ElCard()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElCard), new FrameworkPropertyMetadata(typeof(ElCard)));
    }

    /// <summary>卡片头部内容，默认 null（不显示头部）。</summary>
    public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(
        nameof(Header),
        typeof(object),
        typeof(ElCard),
        new FrameworkPropertyMetadata(null));

    /// <summary>卡片头部的数据模板，默认 null。</summary>
    public static readonly DependencyProperty HeaderTemplateProperty = DependencyProperty.Register(
        nameof(HeaderTemplate),
        typeof(DataTemplate),
        typeof(ElCard),
        new FrameworkPropertyMetadata(null));

    /// <summary>阴影策略，默认 <see cref="ElCardShadow.Always"/>。</summary>
    public static readonly DependencyProperty ShadowProperty = DependencyProperty.Register(
        nameof(Shadow),
        typeof(ElCardShadow),
        typeof(ElCard),
        new FrameworkPropertyMetadata(ElCardShadow.Always));

    /// <summary>卡片头部内容，默认 null。</summary>
    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    /// <summary>卡片头部的数据模板，默认 null。</summary>
    public DataTemplate? HeaderTemplate
    {
        get => (DataTemplate?)GetValue(HeaderTemplateProperty);
        set => SetValue(HeaderTemplateProperty, value);
    }

    /// <summary>阴影策略，默认 <see cref="ElCardShadow.Always"/>。</summary>
    public ElCardShadow Shadow
    {
        get => (ElCardShadow)GetValue(ShadowProperty);
        set => SetValue(ShadowProperty, value);
    }
}
