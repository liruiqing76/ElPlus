using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using ElPlus.Icons;

namespace ElPlus;

/// <summary>
/// Element Plus 风格公告条（notice bar）。用法：<c>&lt;el:ElNoticeBar Text="系统将于 22:00 维护" Type="Warning" Closable="True" /&gt;</c>。
/// <para>
/// 与 <see cref="ElAlert"/> 的区别：公告条是单行顶部 / 行内通告，固定单行高度（三档 24 / 32 / 40），
/// 支持 <see cref="ShowIcon"/>、<see cref="Closable"/> 与类型语义色；点击关闭按钮触发冒泡的 <see cref="Close"/> 事件并把自身折叠，
/// 与 <see cref="ElAlert"/> 保持一致。颜色全部由 XAML 样式触发器按 <see cref="ElAlertType"/> 映射到语义令牌。
/// </para>
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(Border))]
[TemplatePart(Name = PartIcon, Type = typeof(ElIcon))]
[TemplatePart(Name = PartText, Type = typeof(TextBlock))]
[TemplatePart(Name = PartClose, Type = typeof(Button))]
public class ElNoticeBar : Control
{
    /// <summary>模板根元素部件名（负责背景、边框、圆角与内边距）。</summary>
    public const string PartRoot = "PART_Root";

    /// <summary>模板类型图标部件名。</summary>
    public const string PartIcon = "PART_Icon";

    /// <summary>模板公告文本部件名。</summary>
    public const string PartText = "PART_Text";

    /// <summary>模板关闭按钮部件名。</summary>
    public const string PartClose = "PART_Close";

    private ButtonBase? _closeButton;

    /// <summary>公告文本，默认 null。</summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text),
        typeof(string),
        typeof(ElNoticeBar),
        new FrameworkPropertyMetadata(null));

    /// <summary>公告类型（配色与图标），默认 <see cref="ElAlertType.Info"/>。</summary>
    public static readonly DependencyProperty TypeProperty = DependencyProperty.Register(
        nameof(Type),
        typeof(ElAlertType),
        typeof(ElNoticeBar),
        new FrameworkPropertyMetadata(ElAlertType.Info, OnIconChanged));

    /// <summary>是否显示类型图标，默认 true。</summary>
    public static readonly DependencyProperty ShowIconProperty = DependencyProperty.Register(
        nameof(ShowIcon),
        typeof(bool),
        typeof(ElNoticeBar),
        new FrameworkPropertyMetadata(true));

    /// <summary>是否显示关闭按钮，默认 false。</summary>
    public static readonly DependencyProperty ClosableProperty = DependencyProperty.Register(
        nameof(Closable),
        typeof(bool),
        typeof(ElNoticeBar),
        new FrameworkPropertyMetadata(false));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElNoticeBar));

    /// <summary>关闭按钮被点击时触发的冒泡路由事件；随后控件自身折叠为 Collapsed。</summary>
    public static readonly RoutedEvent CloseEvent = EventManager.RegisterRoutedEvent(
        nameof(Close), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(ElNoticeBar));

    static ElNoticeBar()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElNoticeBar), new FrameworkPropertyMetadata(typeof(ElNoticeBar)));
    }

    /// <summary>公告文本，默认 null。</summary>
    public string? Text
    {
        get => (string?)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>公告类型（配色与图标），默认 <see cref="ElAlertType.Info"/>。</summary>
    public ElAlertType Type
    {
        get => (ElAlertType)GetValue(TypeProperty);
        set => SetValue(TypeProperty, value);
    }

    /// <summary>是否显示类型图标，默认 true。</summary>
    public bool ShowIcon
    {
        get => (bool)GetValue(ShowIconProperty);
        set => SetValue(ShowIconProperty, value);
    }

    /// <summary>是否显示关闭按钮，默认 false。</summary>
    public bool Closable
    {
        get => (bool)GetValue(ClosableProperty);
        set => SetValue(ClosableProperty, value);
    }

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public ElSize? Size
    {
        get => (ElSize?)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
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
        ((ElNoticeBar)d).UpdateIcon();

    private void UpdateIcon()
    {
        if (GetTemplateChild(PartIcon) is not ElIcon icon)
        {
            return;
        }

        icon.Data = Type switch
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
