using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ElPlus;

/// <summary>标签类型，对应 Element Plus <c>el-tag</c> 的 <c>type</c>。</summary>
public enum ElTagType
{
    /// <summary>主要标签：主色。</summary>
    Primary,

    /// <summary>成功标签：成功色。</summary>
    Success,

    /// <summary>信息标签：信息色。</summary>
    Info,

    /// <summary>警告标签：警告色。</summary>
    Warning,

    /// <summary>危险标签：危险色。</summary>
    Danger,
}

/// <summary>标签主题（配色方案），对应 Element Plus <c>el-tag</c> 的 <c>effect</c>。</summary>
public enum ElTagEffect
{
    /// <summary>浅底彩字（light-9 底 / light-8 边框 / 类型色文字），默认。</summary>
    Light,

    /// <summary>实心彩底白字。</summary>
    Dark,

    /// <summary>白底彩字彩边（plain）。</summary>
    Plain,
}

/// <summary>
/// Element Plus 风格标签。用法：<c>&lt;el:ElTag Type="Success"&gt;已完成&lt;/el:ElTag&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>type</c> / <c>effect</c> / <c>closable</c> / <c>round</c> / <c>hit</c> / <c>size</c>；
/// 关闭按钮只在 <see cref="Closable"/> 为 true 时出现，点击触发 <see cref="Close"/>（不会自动隐藏，由使用方移除，与 Element Plus 一致）。
/// 尺寸走 <see cref="Size"/> 或祖先的 <see cref="ElSizeScope.SizeProperty"/>，三档高度 20 / 24 / 32。
/// 注：Element Plus 的 <c>color</c> 与 <c>disable-transitions</c> 暂未提供（WPF 模板无过渡动画）。
/// </para>
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(Border))]
[TemplatePart(Name = PartContent, Type = typeof(ContentPresenter))]
[TemplatePart(Name = PartClose, Type = typeof(Button))]
public class ElTag : ContentControl
{
    /// <summary>模板根元素部件名（负责背景、边框、圆角与内边距）。</summary>
    public const string PartRoot = "PART_Root";

    /// <summary>模板内容承载部件名。</summary>
    public const string PartContent = "PART_Content";

    /// <summary>模板关闭按钮部件名（仅 <see cref="Closable"/> 为 true 时显示）。</summary>
    public const string PartClose = "PART_Close";

    /// <summary>标签类型，默认 <see cref="ElTagType.Primary"/>。</summary>
    public static readonly DependencyProperty TypeProperty = DependencyProperty.Register(
        nameof(Type),
        typeof(ElTagType),
        typeof(ElTag),
        new FrameworkPropertyMetadata(ElTagType.Primary));

    /// <summary>
    /// 标签配色方案，默认 <see cref="ElTagEffect.Light"/>。
    /// 有意隐藏 <see cref="UIElement.EffectProperty"/>（位图效果）：标签不支持在自身挂位图效果，需要阴影请套外层容器。
    /// </summary>
    public static new readonly DependencyProperty EffectProperty = DependencyProperty.Register(
        nameof(Effect),
        typeof(ElTagEffect),
        typeof(ElTag),
        new FrameworkPropertyMetadata(ElTagEffect.Light));

    /// <summary>是否显示关闭按钮，默认 false。</summary>
    public static readonly DependencyProperty ClosableProperty = DependencyProperty.Register(
        nameof(Closable),
        typeof(bool),
        typeof(ElTag),
        new FrameworkPropertyMetadata(false));

    /// <summary>是否为胶囊圆角，默认 false。</summary>
    public static readonly DependencyProperty RoundProperty = DependencyProperty.Register(
        nameof(Round),
        typeof(bool),
        typeof(ElTag),
        new FrameworkPropertyMetadata(false));

    /// <summary>是否高亮边框（边框取类型色），默认 false。</summary>
    public static readonly DependencyProperty HitProperty = DependencyProperty.Register(
        nameof(Hit),
        typeof(bool),
        typeof(ElTag),
        new FrameworkPropertyMetadata(false));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElTag));

    /// <summary>鼠标左键点击标签时触发的路由事件（冒泡）；点击关闭按钮不触发。</summary>
    public static readonly RoutedEvent ClickEvent = EventManager.RegisterRoutedEvent(
        nameof(Click), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(ElTag));

    /// <summary>点击关闭按钮时触发的路由事件（冒泡）；事件触发后标签不会自动隐藏。</summary>
    public static readonly RoutedEvent CloseEvent = EventManager.RegisterRoutedEvent(
        nameof(Close), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(ElTag));

    private Button? _closeButton;

    static ElTag()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElTag), new FrameworkPropertyMetadata(typeof(ElTag)));
    }

    /// <summary>标签类型，默认 <see cref="ElTagType.Primary"/>。</summary>
    public ElTagType Type
    {
        get => (ElTagType)GetValue(TypeProperty);
        set => SetValue(TypeProperty, value);
    }

    /// <summary>
    /// 标签配色方案，默认 <see cref="ElTagEffect.Light"/>。对应 Element Plus 的 <c>effect</c>；
    /// 有意隐藏 <see cref="UIElement.Effect"/>（位图效果）。
    /// </summary>
    public new ElTagEffect Effect
    {
        get => (ElTagEffect)GetValue(EffectProperty);
        set => SetValue(EffectProperty, value);
    }

    /// <summary>是否显示关闭按钮，默认 false。</summary>
    public bool Closable
    {
        get => (bool)GetValue(ClosableProperty);
        set => SetValue(ClosableProperty, value);
    }

    /// <summary>是否为胶囊圆角，默认 false。</summary>
    public bool Round
    {
        get => (bool)GetValue(RoundProperty);
        set => SetValue(RoundProperty, value);
    }

    /// <summary>是否高亮边框（边框取类型色），默认 false。</summary>
    public bool Hit
    {
        get => (bool)GetValue(HitProperty);
        set => SetValue(HitProperty, value);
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

    /// <summary>鼠标左键点击标签时触发（点击关闭按钮不触发）。</summary>
    public event RoutedEventHandler Click
    {
        add => AddHandler(ClickEvent, value);
        remove => RemoveHandler(ClickEvent, value);
    }

    /// <summary>点击关闭按钮时触发；标签不会自动隐藏，由使用方在处理器中移除。</summary>
    public event RoutedEventHandler Close
    {
        add => AddHandler(CloseEvent, value);
        remove => RemoveHandler(CloseEvent, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_closeButton is not null)
        {
            _closeButton.Click -= OnCloseButtonClick;
        }

        base.OnApplyTemplate();

        _closeButton = GetTemplateChild(PartClose) as Button;
        if (_closeButton is not null)
        {
            _closeButton.Click += OnCloseButtonClick;
            System.Windows.Automation.AutomationProperties.SetName(_closeButton, ElLocale.For(this).RemoveTagText);
        }
    }

    /// <inheritdoc />
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);

        if (e.Handled || !IsEnabled)
        {
            return;
        }

        RaiseEvent(new RoutedEventArgs(ClickEvent, this));
    }

    private void OnCloseButtonClick(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        RaiseEvent(new RoutedEventArgs(CloseEvent, this));
    }
}
