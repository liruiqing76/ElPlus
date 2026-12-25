using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace ElPlus;

/// <summary>
/// Element Plus 风格单选框。用法：<c>&lt;el:ElRadio Value="1"&gt;选项一&lt;/el:ElRadio&gt;</c>。
/// <para>
/// 继承 <see cref="RadioButton"/>（保留 <c>IsChecked</c> / <c>Content</c> / 键盘 Space 切换），
/// 增加 <see cref="Value"/> 供 <see cref="ElRadioGroup"/> 绑定选中值；尺寸走 <see cref="Size"/> 三档。
/// 禁用沿用 <see cref="UIElement.IsEnabled"/>。
/// </para>
/// </summary>
[TemplatePart(Name = PartBorder, Type = typeof(Border))]
public class ElRadio : RadioButton, IElFormControl
{
    /// <summary>带边框模式的外层边框部件名。</summary>
    public const string PartBorder = "PART_Border";

    private bool _initialCaptured;
    private bool? _initialChecked;

    static ElRadio()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElRadio), new FrameworkPropertyMetadata(typeof(ElRadio)));
    }

    /// <summary>单选框的值（供 <see cref="ElRadioGroup.SelectedValue"/> 匹配），默认 null；为 null 时回退到 <see cref="ContentControl.Content"/>。</summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(object),
        typeof(ElRadio),
        new FrameworkPropertyMetadata(null));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElRadio));

    /// <summary>是否显示外层边框（边框样式单选框），默认 false。</summary>
    public static readonly DependencyProperty BorderProperty = DependencyProperty.Register(
        nameof(Border),
        typeof(bool),
        typeof(ElRadio),
        new FrameworkPropertyMetadata(false));

    internal bool SuppressValidation { get; set; }

    internal object? EffectiveValue => Value ?? Content;

    /// <summary>单选框的值，默认 null。</summary>
    public object? Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域。</summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <summary>是否显示外层边框，默认 false。</summary>
    public bool Border
    {
        get => (bool)GetValue(BorderProperty);
        set => SetValue(BorderProperty, value);
    }

    /// <summary>初始化单选框并订阅加载事件以记录初始选中状态。</summary>
    public ElRadio()
    {
        Loaded += OnLoaded;
    }

    /// <inheritdoc />
    protected override void OnChecked(RoutedEventArgs e)
    {
        base.OnChecked(e);
        if (!SuppressValidation)
        {
            ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
        }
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
    object? IElFormControl.GetFormValue() => IsChecked == true ? EffectiveValue : null;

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
}
