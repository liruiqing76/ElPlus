using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using ElPlus.Icons;

namespace ElPlus;

/// <summary>提示类型（配色与图标），对应 Element Plus <c>el-alert</c> 的 <c>type</c>。</summary>
public enum ElAlertType
{
    /// <summary>成功。</summary>
    Success,

    /// <summary>警告。</summary>
    Warning,

    /// <summary>信息（默认）。</summary>
    Info,

    /// <summary>错误。</summary>
    Error,
}

/// <summary>提示主题效果，对应 Element Plus <c>el-alert</c> 的 <c>effect</c>。</summary>
public enum ElAlertEffect
{
    /// <summary>浅色底 + 彩字（默认）。</summary>
    Light,

    /// <summary>彩底 + 白字。</summary>
    Dark,
}

/// <summary>
/// Element Plus 风格提示条。用法：<c>&lt;el:ElAlert Content="保存成功" Type="Success" ShowIcon="True" /&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>title</c> / <c>description</c> / <c>type</c> / <c>effect</c> / <c>closable</c> /
/// <c>close-text</c> / <c>show-icon</c> / <c>center</c>：<see cref="ContentControl.Content"/> 是标题，<see cref="Description"/> 是辅助说明。
/// 点击关闭按钮时触发冒泡的 <see cref="Close"/> 事件并把自身折叠（与 Element Plus 一致）；
/// 需要保留提示条可订阅事件后自行把 <c>Visibility</c> 设回 Visible。
/// </para>
/// <para>
/// 注意：为与 Element Plus 属性同名，本类用 <c>new</c> 隐藏了基类 <see cref="UIElement.Effect"/>（位图效果），
/// 这里的 <see cref="Effect"/> 是提示主题效果（Light / Dark）。
/// </para>
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(Border))]
[TemplatePart(Name = PartContent, Type = typeof(ContentPresenter))]
[TemplatePart(Name = PartDescription, Type = typeof(TextBlock))]
[TemplatePart(Name = PartClose, Type = typeof(Button))]
public class ElAlert : ContentControl
{
    /// <summary>模板根元素部件名（提示条底色 Border）。</summary>
    public const string PartRoot = "PART_Root";

    /// <summary>模板标题部件名。</summary>
    public const string PartContent = "PART_Content";

    /// <summary>模板说明文字部件名。</summary>
    public const string PartDescription = "PART_Description";

    /// <summary>模板关闭按钮部件名。</summary>
    public const string PartClose = "PART_Close";

    /// <summary>模板类型图标部件名。</summary>
    public const string PartIcon = "PART_Icon";

    private ButtonBase? _closeButton;

    static ElAlert()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElAlert), new FrameworkPropertyMetadata(typeof(ElAlert)));
    }

    /// <summary>提示类型（配色与图标），默认 <see cref="ElAlertType.Info"/>。</summary>
    public static readonly DependencyProperty TypeProperty = DependencyProperty.Register(
        nameof(Type),
        typeof(ElAlertType),
        typeof(ElAlert),
        new FrameworkPropertyMetadata(ElAlertType.Info, OnIconChanged));

    /// <summary>自定义类型图标几何数据，默认 null（使用 <see cref="Type"/> 对应的内置图标）。</summary>
    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon),
        typeof(Geometry),
        typeof(ElAlert),
        new FrameworkPropertyMetadata(null, OnIconChanged));

    /// <summary>主题效果，默认 <see cref="ElAlertEffect.Light"/>。</summary>
    public static readonly new DependencyProperty EffectProperty = DependencyProperty.Register(
        nameof(Effect),
        typeof(ElAlertEffect),
        typeof(ElAlert),
        new FrameworkPropertyMetadata(ElAlertEffect.Light));

    /// <summary>辅助说明文字，默认 null（不显示）。</summary>
    public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(
        nameof(Description),
        typeof(string),
        typeof(ElAlert),
        new FrameworkPropertyMetadata(null));

    /// <summary>是否显示关闭按钮，默认 false。</summary>
    public static readonly DependencyProperty ClosableProperty = DependencyProperty.Register(
        nameof(Closable),
        typeof(bool),
        typeof(ElAlert),
        new FrameworkPropertyMetadata(false));

    /// <summary>关闭按钮文字，默认 null（显示关闭图标）；非空时以文字替代图标。</summary>
    public static readonly DependencyProperty CloseTextProperty = DependencyProperty.Register(
        nameof(CloseText),
        typeof(string),
        typeof(ElAlert),
        new FrameworkPropertyMetadata(null));

    /// <summary>是否显示类型图标，默认 false（与 Element Plus 一致）。</summary>
    public static readonly DependencyProperty ShowIconProperty = DependencyProperty.Register(
        nameof(ShowIcon),
        typeof(bool),
        typeof(ElAlert),
        new FrameworkPropertyMetadata(false));

    /// <summary>标题与说明是否水平居中，默认 false。</summary>
    public static readonly DependencyProperty CenterProperty = DependencyProperty.Register(
        nameof(Center),
        typeof(bool),
        typeof(ElAlert),
        new FrameworkPropertyMetadata(false));

    /// <summary>关闭按钮被点击时触发的冒泡路由事件。</summary>
    public static readonly RoutedEvent CloseEvent = EventManager.RegisterRoutedEvent(
        nameof(Close), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(ElAlert));

    /// <summary>提示类型（配色与图标），默认 <see cref="ElAlertType.Info"/>。</summary>
    public ElAlertType Type
    {
        get => (ElAlertType)GetValue(TypeProperty);
        set => SetValue(TypeProperty, value);
    }

    /// <summary>主题效果（Light / Dark）；有意隐藏基类的位图 <c>Effect</c>。</summary>
    public new ElAlertEffect Effect
    {
        get => (ElAlertEffect)GetValue(EffectProperty);
        set => SetValue(EffectProperty, value);
    }

    /// <summary>辅助说明文字，默认 null。</summary>
    public string? Description
    {
        get => (string?)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    /// <summary>是否显示关闭按钮，默认 false。</summary>
    public bool Closable
    {
        get => (bool)GetValue(ClosableProperty);
        set => SetValue(ClosableProperty, value);
    }

    /// <summary>自定义类型图标几何数据，默认 null（使用 <see cref="Type"/> 对应的内置图标）。</summary>
    public Geometry? Icon
    {
        get => (Geometry?)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>关闭按钮文字，默认 null（显示关闭图标）；非空时以文字替代图标。</summary>
    public string? CloseText
    {
        get => (string?)GetValue(CloseTextProperty);
        set => SetValue(CloseTextProperty, value);
    }

    /// <summary>是否显示类型图标，默认 false。</summary>
    public bool ShowIcon
    {
        get => (bool)GetValue(ShowIconProperty);
        set => SetValue(ShowIconProperty, value);
    }

    /// <summary>标题与说明是否水平居中，默认 false。</summary>
    public bool Center
    {
        get => (bool)GetValue(CenterProperty);
        set => SetValue(CenterProperty, value);
    }

    /// <summary>关闭按钮被点击时触发（冒泡）；随后控件自身折叠为 Collapsed。</summary>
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

        _closeButton = GetTemplateChild(PartClose) as ButtonBase;
        if (_closeButton is not null)
        {
            _closeButton.Click += OnCloseButtonClick;
            System.Windows.Automation.AutomationProperties.SetName(_closeButton, ElLocale.For(this).CloseAlertText);
        }

        UpdateIcon();
    }

    private static void OnIconChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElAlert)d).UpdateIcon();

    private void UpdateIcon()
    {
        if (GetTemplateChild(PartIcon) is not ElIcon icon)
        {
            return;
        }

        icon.Data = Icon ?? Type switch
        {
            ElAlertType.Success => ElIcons.SuccessFilled,
            ElAlertType.Warning => ElIcons.WarningFilled,
            ElAlertType.Error => ElIcons.CircleCloseFilled,
            _ => ElIcons.InfoFilled,
        };
    }

    private void OnCloseButtonClick(object sender, RoutedEventArgs e)
    {
        RaiseEvent(new RoutedEventArgs(CloseEvent, this));
        Visibility = Visibility.Collapsed;
    }
}
