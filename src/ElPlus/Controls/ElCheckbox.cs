using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ElPlus;

/// <summary>
/// Element Plus 风格复选框。用法：<c>&lt;el:ElCheckbox Value="read" Content="阅读" /&gt;</c>。
/// <para>
/// 继承 <see cref="CheckBox"/>（保留 <c>IsChecked</c> / <c>Content</c> / 键盘 Space 切换），
/// 增加 <see cref="Value"/> 供 <see cref="ElCheckboxGroup"/> 收集选中值、<see cref="IsIndeterminate"/> 显示半选态；
/// 尺寸走 <see cref="Size"/> 三档，禁用沿用 <see cref="UIElement.IsEnabled"/>。
/// </para>
/// </summary>
public class ElCheckbox : CheckBox, IElFormControl
{
    private bool _initialCaptured;
    private bool? _initialChecked;

    static ElCheckbox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElCheckbox), new FrameworkPropertyMetadata(typeof(ElCheckbox)));
    }

    /// <summary>复选框的值（供 <see cref="ElCheckboxGroup.SelectedValues"/> 收集），默认 null；为 null 时回退到 <see cref="ContentControl.Content"/>。</summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(object),
        typeof(ElCheckbox),
        new FrameworkPropertyMetadata(null));

    /// <summary>是否显示半选态（横线图标），默认 false。</summary>
    public static readonly DependencyProperty IsIndeterminateProperty = DependencyProperty.Register(
        nameof(IsIndeterminate),
        typeof(bool),
        typeof(ElCheckbox),
        new FrameworkPropertyMetadata(false));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElCheckbox));

    internal bool SuppressValidation { get; set; }

    internal object? EffectiveValue => Value ?? Content;

    /// <summary>初始化复选框并订阅加载事件以记录初始选中状态。</summary>
    public ElCheckbox()
    {
        Loaded += OnLoaded;
    }

    /// <summary>复选框的值，默认 null。</summary>
    public object? Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>是否显示半选态，默认 false。</summary>
    public bool IsIndeterminate
    {
        get => (bool)GetValue(IsIndeterminateProperty);
        set => SetValue(IsIndeterminateProperty, value);
    }

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域。</summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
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
    protected override void OnUnchecked(RoutedEventArgs e)
    {
        base.OnUnchecked(e);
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
