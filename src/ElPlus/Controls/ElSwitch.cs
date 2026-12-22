using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace ElPlus;

/// <summary>
/// Element Plus 风格开关。用法：<c>&lt;el:ElSwitch IsChecked="{Binding Enabled}" ActiveText="开" InactiveText="关" /&gt;</c>。
/// <para>
/// 继承 <see cref="ToggleButton"/>：<c>IsChecked</c> 即开关状态（双向绑定默认开启），支持键盘 Space 切换；
/// 对应 Element Plus 的 <c>active-text</c> / <c>inactive-text</c> / <c>disabled</c> / <c>size</c>。
/// 颜色切换全部由模板触发器消费令牌完成，不在 C# 中处理。
/// </para>
/// </summary>
public class ElSwitch : ToggleButton, IElFormControl
{
    private bool _initialCaptured;
    private bool? _initialChecked;

    static ElSwitch()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElSwitch), new FrameworkPropertyMetadata(typeof(ElSwitch)));
        ToggleButton.IsCheckedProperty.OverrideMetadata(
            typeof(ElSwitch),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnCheckedChanged));
    }

    /// <summary>打开时的文字，默认 null。</summary>
    public static readonly DependencyProperty ActiveTextProperty = DependencyProperty.Register(
        nameof(ActiveText),
        typeof(string),
        typeof(ElSwitch),
        new FrameworkPropertyMetadata(null));

    /// <summary>关闭时的文字，默认 null。</summary>
    public static readonly DependencyProperty InactiveTextProperty = DependencyProperty.Register(
        nameof(InactiveText),
        typeof(string),
        typeof(ElSwitch),
        new FrameworkPropertyMetadata(null));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElSwitch));

    /// <summary>初始化开关并记录初始状态。</summary>
    public ElSwitch()
    {
        Loaded += OnLoaded;
    }

    /// <summary>打开时的文字，默认 null。</summary>
    public string? ActiveText
    {
        get => (string?)GetValue(ActiveTextProperty);
        set => SetValue(ActiveTextProperty, value);
    }

    /// <summary>关闭时的文字，默认 null。</summary>
    public string? InactiveText
    {
        get => (string?)GetValue(InactiveTextProperty);
        set => SetValue(InactiveTextProperty, value);
    }

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域。</summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <inheritdoc />
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        if (!IsKeyboardFocusWithin)
        {
            ElValidate.RaiseValidateRequested(this, ElFormTrigger.Blur);
        }
    }

    /// <inheritdoc />
    object? IElFormControl.GetFormValue() => IsChecked == true;

    /// <inheritdoc />
    void IElFormControl.ResetFormValue()
    {
        if (!_initialCaptured)
        {
            _initialChecked = IsChecked;
            _initialCaptured = true;
        }

        IsChecked = _initialChecked;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (!_initialCaptured)
        {
            _initialChecked = IsChecked;
            _initialCaptured = true;
        }
    }

    private static void OnCheckedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ElValidate.RaiseValidateRequested((ElSwitch)d, ElFormTrigger.Change);
}
