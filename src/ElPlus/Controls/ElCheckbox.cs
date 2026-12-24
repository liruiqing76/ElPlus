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
[TemplatePart(Name = PartBorder, Type = typeof(Border))]
public class ElCheckbox : CheckBox, IElFormControl
{
    /// <summary>带边框模式的外层边框部件名。</summary>
    public const string PartBorder = "PART_Border";

    private bool _initialCaptured;
    private bool? _initialChecked;
    private object? _initialCheckedValue;
    private bool _syncing;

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

    /// <summary>是否显示外层边框（边框样式复选框），默认 false。</summary>
    public static readonly DependencyProperty BorderProperty = DependencyProperty.Register(
        nameof(Border),
        typeof(bool),
        typeof(ElCheckbox),
        new FrameworkPropertyMetadata(false));

    /// <summary>选中时对应的值，默认 true。</summary>
    public static readonly DependencyProperty TrueValueProperty = DependencyProperty.Register(
        nameof(TrueValue),
        typeof(object),
        typeof(ElCheckbox),
        new FrameworkPropertyMetadata(true, OnValueMappingChanged));

    /// <summary>未选中时对应的值，默认 false。</summary>
    public static readonly DependencyProperty FalseValueProperty = DependencyProperty.Register(
        nameof(FalseValue),
        typeof(object),
        typeof(ElCheckbox),
        new FrameworkPropertyMetadata(false, OnValueMappingChanged));

    /// <summary>由 <see cref="TrueValue"/> / <see cref="FalseValue"/> 映射出的选中值（双向绑定默认开启），默认 false。</summary>
    public static readonly DependencyProperty CheckedValueProperty = DependencyProperty.Register(
        nameof(CheckedValue),
        typeof(object),
        typeof(ElCheckbox),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnCheckedValueChanged));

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

    /// <summary>是否显示外层边框，默认 false。</summary>
    public bool Border
    {
        get => (bool)GetValue(BorderProperty);
        set => SetValue(BorderProperty, value);
    }

    /// <summary>选中时对应的值，默认 true。</summary>
    public object? TrueValue
    {
        get => GetValue(TrueValueProperty);
        set => SetValue(TrueValueProperty, value);
    }

    /// <summary>未选中时对应的值，默认 false。</summary>
    public object? FalseValue
    {
        get => GetValue(FalseValueProperty);
        set => SetValue(FalseValueProperty, value);
    }

    /// <summary>由 <see cref="TrueValue"/> / <see cref="FalseValue"/> 映射出的选中值，默认 false。</summary>
    public object? CheckedValue
    {
        get => GetValue(CheckedValueProperty);
        set => SetValue(CheckedValueProperty, value);
    }

    /// <inheritdoc />
    protected override void OnChecked(RoutedEventArgs e)
    {
        base.OnChecked(e);
        SyncCheckedValueFromState();
        if (!SuppressValidation && !_syncing)
        {
            ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
        }
    }

    /// <inheritdoc />
    protected override void OnUnchecked(RoutedEventArgs e)
    {
        base.OnUnchecked(e);
        SyncCheckedValueFromState();
        if (!SuppressValidation && !_syncing)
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
    object? IElFormControl.GetFormValue() => IsChecked == true ? TrueValue : FalseValue;

    /// <inheritdoc />
    void IElFormControl.ResetFormValue()
    {
        if (!_initialCaptured)
        {
            _initialChecked = IsChecked;
            _initialCheckedValue = CheckedValue;
            _initialCaptured = true;
        }

        _syncing = true;
        SuppressValidation = true;
        try
        {
            IsChecked = _initialChecked;
            CheckedValue = _initialCheckedValue;
        }
        finally
        {
            SuppressValidation = false;
            _syncing = false;
        }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (!_initialCaptured)
        {
            _initialChecked = IsChecked;
            _initialCheckedValue = CheckedValue;
            _initialCaptured = true;
        }
    }

    private void SyncCheckedValueFromState()
    {
        if (_syncing)
        {
            return;
        }

        _syncing = true;
        try
        {
            var value = IsChecked == true ? TrueValue : FalseValue;
            if (!Equals(CheckedValue, value))
            {
                SetCurrentValue(CheckedValueProperty, value);
            }
        }
        finally
        {
            _syncing = false;
        }
    }

    private static void OnValueMappingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElCheckbox)d).SyncCheckedValueFromState();

    private static void OnCheckedValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var checkbox = (ElCheckbox)d;
        if (checkbox._syncing)
        {
            return;
        }

        var target = Equals(checkbox.CheckedValue, checkbox.TrueValue);
        if (checkbox.IsChecked == target)
        {
            return;
        }

        checkbox._syncing = true;
        checkbox.SuppressValidation = true;
        try
        {
            checkbox.SetCurrentValue(IsCheckedProperty, target);
        }
        finally
        {
            checkbox.SuppressValidation = false;
            checkbox._syncing = false;
        }
    }
}
