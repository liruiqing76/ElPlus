using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ElPlus;

/// <summary>按钮类型，对应 Element Plus <c>el-button</c> 的 <c>type</c>。</summary>
public enum ElButtonType
{
    /// <summary>默认按钮：白底描边。</summary>
    Default,

    /// <summary>主要按钮：主色。</summary>
    Primary,

    /// <summary>成功按钮：成功色。</summary>
    Success,

    /// <summary>警告按钮：警告色。</summary>
    Warning,

    /// <summary>信息按钮：信息色。</summary>
    Info,

    /// <summary>危险按钮：危险色。</summary>
    Danger,
}

/// <summary>
/// Element Plus 风格按钮。用法：<c>&lt;el:ElButton Type="Primary"&gt;确定&lt;/el:ElButton&gt;</c>。
/// <para>
/// 禁用沿用 WPF 的 <see cref="UIElement.IsEnabled"/>（对应 Element Plus 的 <c>disabled</c>）；
/// 尺寸用 <see cref="ElButton.Size"/> 或祖先的 <see cref="ElSizeScope.SizeProperty"/> 在三档间切换；
/// 默认样式在 <c>Themes/Controls/ElButton.xaml</c>，视觉全部由令牌驱动。
/// </para>
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(Border))]
[TemplatePart(Name = PartContent, Type = typeof(ContentPresenter))]
public class ElButton : Button
{
    /// <summary>模板根元素部件名（负责背景、边框与圆角）。</summary>
    public const string PartRoot = "PART_Root";

    /// <summary>模板内容承载部件名。</summary>
    public const string PartContent = "PART_Content";

    /// <summary>按钮类型，默认 <see cref="ElButtonType.Default"/>。</summary>
    public static readonly DependencyProperty TypeProperty = DependencyProperty.Register(
        nameof(Type),
        typeof(ElButtonType),
        typeof(ElButton),
        new FrameworkPropertyMetadata(ElButtonType.Default));

    /// <summary>朴素按钮，默认 false；与 <see cref="Type"/> 组合成浅底彩字样式。</summary>
    public static readonly DependencyProperty PlainProperty = DependencyProperty.Register(
        nameof(Plain),
        typeof(bool),
        typeof(ElButton),
        new FrameworkPropertyMetadata(false));

    /// <summary>圆角按钮（胶囊形），默认 false。</summary>
    public static readonly DependencyProperty RoundProperty = DependencyProperty.Register(
        nameof(Round),
        typeof(bool),
        typeof(ElButton),
        new FrameworkPropertyMetadata(false));

    /// <summary>圆形按钮（宽高相等，通常只放图标），默认 false。</summary>
    public static readonly DependencyProperty CircleProperty = DependencyProperty.Register(
        nameof(Circle),
        typeof(bool),
        typeof(ElButton),
        new FrameworkPropertyMetadata(false));

    /// <summary>加载中：显示旋转的加载图标并吞掉点击（不触发 Click / Command），默认 false。</summary>
    public static readonly DependencyProperty LoadingProperty = DependencyProperty.Register(
        nameof(Loading),
        typeof(bool),
        typeof(ElButton),
        new FrameworkPropertyMetadata(false));

    /// <summary>文字前的图标几何数据（取自 <see cref="Icons.ElIcons"/>），默认 null（不显示图标）。</summary>
    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon),
        typeof(Geometry),
        typeof(ElButton),
        new FrameworkPropertyMetadata(null));

    /// <summary>文字按钮（无底色与边框，悬停浅底），默认 false。</summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text),
        typeof(bool),
        typeof(ElButton),
        new FrameworkPropertyMetadata(false));

    /// <summary>两个汉字按钮文案自动插入空格，默认 true（与 Element Plus 一致）。</summary>
    public static readonly DependencyProperty AutoInsertSpaceProperty = DependencyProperty.Register(
        nameof(AutoInsertSpace),
        typeof(bool),
        typeof(ElButton),
        new FrameworkPropertyMetadata(true, OnDisplayContentChanged));

    private static readonly DependencyPropertyKey DisplayContentPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(DisplayContent),
        typeof(object),
        typeof(ElButton),
        new FrameworkPropertyMetadata(null));

    /// <summary>只读：实际展示给 ContentPresenter 的内容（受 <see cref="AutoInsertSpace"/> 影响）。</summary>
    public static readonly DependencyProperty DisplayContentProperty = DisplayContentPropertyKey.DependencyProperty;

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElButton));

    static ElButton()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElButton), new FrameworkPropertyMetadata(typeof(ElButton)));
        ContentProperty.OverrideMetadata(typeof(ElButton), new FrameworkPropertyMetadata(null, OnContentChanged));
    }

    /// <summary>按钮类型，默认 <see cref="ElButtonType.Default"/>。</summary>
    public ElButtonType Type
    {
        get => (ElButtonType)GetValue(TypeProperty);
        set => SetValue(TypeProperty, value);
    }

    /// <summary>朴素按钮，默认 false。</summary>
    public bool Plain
    {
        get => (bool)GetValue(PlainProperty);
        set => SetValue(PlainProperty, value);
    }

    /// <summary>圆角按钮（胶囊形），默认 false。</summary>
    public bool Round
    {
        get => (bool)GetValue(RoundProperty);
        set => SetValue(RoundProperty, value);
    }

    /// <summary>圆形按钮，默认 false。</summary>
    public bool Circle
    {
        get => (bool)GetValue(CircleProperty);
        set => SetValue(CircleProperty, value);
    }

    /// <summary>加载中；为 true 时显示加载图标且不触发点击，默认 false。</summary>
    public bool Loading
    {
        get => (bool)GetValue(LoadingProperty);
        set => SetValue(LoadingProperty, value);
    }

    /// <summary>文字前的图标几何数据，默认 null。</summary>
    public Geometry? Icon
    {
        get => (Geometry?)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>文字按钮（无底色与边框，悬停浅底），默认 false。</summary>
    public bool Text
    {
        get => (bool)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>两个汉字按钮文案自动插入空格，默认 true。</summary>
    public bool AutoInsertSpace
    {
        get => (bool)GetValue(AutoInsertSpaceProperty);
        set => SetValue(AutoInsertSpaceProperty, value);
    }

    /// <summary>只读：实际展示内容（<see cref="AutoInsertSpace"/> 生效后的结果）。</summary>
    public object? DisplayContent => GetValue(DisplayContentProperty);

    /// <summary>
    /// 控件尺寸，对应 Element Plus 的 size；未设置（null）时继承 <see cref="ElSizeScope"/> 作用域，
    /// 最终回退到 <see cref="ElSize.Default"/>（全局默认见 <see cref="ElConfig.DefaultSize"/>）。
    /// </summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    private static void OnContentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElButton)d).UpdateDisplayContent();

    private static void OnDisplayContentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElButton)d).UpdateDisplayContent();

    private void UpdateDisplayContent()
    {
        var content = Content;
        if (AutoInsertSpace && content is string s && s.Length == 2 && IsCjk(s[0]) && IsCjk(s[1]))
        {
            content = $"{s[0]} {s[1]}";
        }

        SetValue(DisplayContentPropertyKey, content);
    }

    private static bool IsCjk(char c) => c >= 0x4E00 && c <= 0x9FFF;

    /// <summary>加载中时吞掉点击：不触发 <c>Click</c> 事件，也不执行 <c>Command</c>。</summary>
    protected override void OnClick()
    {
        if (Loading)
        {
            return;
        }

        base.OnClick();
    }
}
