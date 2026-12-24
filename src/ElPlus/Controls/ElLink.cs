using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ElPlus;

/// <summary>链接类型，对应 Element Plus <c>el-link</c> 的 <c>type</c>。</summary>
public enum ElLinkType
{
    /// <summary>默认链接：常规文字色，悬停转主色。</summary>
    Default,

    /// <summary>主要链接：主色。</summary>
    Primary,

    /// <summary>成功链接：成功色。</summary>
    Success,

    /// <summary>警告链接：警告色。</summary>
    Warning,

    /// <summary>危险链接：危险色。</summary>
    Danger,

    /// <summary>信息链接：信息色。</summary>
    Info,
}

/// <summary>下划线显示时机，对应 Element Plus <c>el-link</c> 的 <c>underline</c>。</summary>
public enum ElLinkUnderline
{
    /// <summary>始终显示下划线。</summary>
    Always,

    /// <summary>悬停时显示下划线，默认。</summary>
    Hover,

    /// <summary>从不显示下划线。</summary>
    Never,
}

/// <summary>
/// Element Plus 风格文字链接。用法：<c>&lt;el:ElLink Type="Primary" Click="OnOpen"&gt;查看详情&lt;/el:ElLink&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>type</c> / <c>underline</c> / <c>icon</c> / <c>href</c> / <c>target</c> / <c>size</c>；
/// 禁用沿用 WPF 的 <see cref="UIElement.IsEnabled"/>（对应 Element Plus 的 <c>disabled</c>）。
/// 点击沿用 <see cref="Button"/> 的 <c>Click</c> / <c>Command</c>；若设置了 <see cref="Href"/>，点击后还会冒泡
/// <see cref="RequestNavigate"/>，由宿主决定如何打开（库内不调用浏览器 / 进程 API）。
/// 尺寸走 <see cref="Size"/> 或祖先的 <see cref="ElSizeScope.SizeProperty"/>，三档字号 12 / 14 / 16。
/// </para>
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(Grid))]
[TemplatePart(Name = PartContent, Type = typeof(ContentPresenter))]
[TemplatePart(Name = PartUnderline, Type = typeof(Border))]
public class ElLink : Button
{
    /// <summary>模板根元素部件名（Grid，承载图标、文字与下划线）。</summary>
    public const string PartRoot = "PART_Root";

    /// <summary>模板内容承载部件名。</summary>
    public const string PartContent = "PART_Content";

    /// <summary>模板下划线部件名（细线，贴内容底边，按 <see cref="Underline"/> / 悬停 / 禁用切换可见性）。</summary>
    public const string PartUnderline = "PART_Underline";

    /// <summary>链接类型，默认 <see cref="ElLinkType.Default"/>。</summary>
    public static readonly DependencyProperty TypeProperty = DependencyProperty.Register(
        nameof(Type),
        typeof(ElLinkType),
        typeof(ElLink),
        new FrameworkPropertyMetadata(ElLinkType.Default));

    /// <summary>下划线显示时机，默认 <see cref="ElLinkUnderline.Hover"/>。</summary>
    public static readonly DependencyProperty UnderlineProperty = DependencyProperty.Register(
        nameof(Underline),
        typeof(ElLinkUnderline),
        typeof(ElLink),
        new FrameworkPropertyMetadata(ElLinkUnderline.Hover));

    /// <summary>文字前的图标几何数据（取自 <see cref="Icons.ElIcons"/>），默认 null（不显示图标）。</summary>
    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon),
        typeof(Geometry),
        typeof(ElLink),
        new FrameworkPropertyMetadata(null));

    /// <summary>链接地址（可选），默认 null；点击时若不为空则触发 <see cref="RequestNavigate"/>，不会自动打开。</summary>
    public static readonly DependencyProperty HrefProperty = DependencyProperty.Register(
        nameof(Href),
        typeof(string),
        typeof(ElLink),
        new FrameworkPropertyMetadata(null));

    /// <summary>链接打开目标（如 <c>_blank</c>），默认 null；仅随 <see cref="RequestNavigate"/> 交给宿主处理。</summary>
    public static readonly DependencyProperty TargetProperty = DependencyProperty.Register(
        nameof(Target),
        typeof(string),
        typeof(ElLink),
        new FrameworkPropertyMetadata(null));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElLink));

    /// <summary>点击且 <see cref="Href"/> 非空时触发的路由事件（冒泡）；地址从发送者的 <see cref="Href"/> 读取。</summary>
    public static readonly RoutedEvent RequestNavigateEvent = EventManager.RegisterRoutedEvent(
        nameof(RequestNavigate), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(ElLink));

    static ElLink()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElLink), new FrameworkPropertyMetadata(typeof(ElLink)));
    }

    /// <summary>链接类型，默认 <see cref="ElLinkType.Default"/>。</summary>
    public ElLinkType Type
    {
        get => (ElLinkType)GetValue(TypeProperty);
        set => SetValue(TypeProperty, value);
    }

    /// <summary>下划线显示时机，默认 <see cref="ElLinkUnderline.Hover"/>。</summary>
    public ElLinkUnderline Underline
    {
        get => (ElLinkUnderline)GetValue(UnderlineProperty);
        set => SetValue(UnderlineProperty, value);
    }

    /// <summary>文字前的图标几何数据，默认 null。</summary>
    public Geometry? Icon
    {
        get => (Geometry?)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>
    /// 链接地址（可选），默认 null。控件不负责打开地址：点击时触发 <see cref="RequestNavigate"/>，
    /// 由宿主决定用浏览器或应用内导航处理；禁用时不触发。
    /// </summary>
    public string? Href
    {
        get => (string?)GetValue(HrefProperty);
        set => SetValue(HrefProperty, value);
    }

    /// <summary>
    /// 链接打开目标（如 <c>_blank</c>），默认 null。控件不自行打开地址，
    /// 由宿主在 <see cref="RequestNavigate"/> 中读取本属性决定导航方式。
    /// </summary>
    public string? Target
    {
        get => (string?)GetValue(TargetProperty);
        set => SetValue(TargetProperty, value);
    }

    /// <summary>
    /// 控件尺寸，对应 Element Plus 的 size；未设置（null）时继承 <see cref="ElSizeScope"/> 作用域，
    /// 最终回退到 <see cref="ElSize.Default"/>（全局默认见 <see cref="ElConfig.DefaultSize"/>）。
    /// </summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <summary>点击且 <see cref="Href"/> 非空时触发；地址从发送者的 <see cref="Href"/> 属性读取。</summary>
    public event RoutedEventHandler RequestNavigate
    {
        add => AddHandler(RequestNavigateEvent, value);
        remove => RemoveHandler(RequestNavigateEvent, value);
    }

    /// <inheritdoc />
    protected override void OnClick()
    {
        if (!IsEnabled)
        {
            return;
        }

        base.OnClick();

        if (!string.IsNullOrWhiteSpace(Href))
        {
            RaiseEvent(new RoutedEventArgs(RequestNavigateEvent, this));
        }
    }
}
