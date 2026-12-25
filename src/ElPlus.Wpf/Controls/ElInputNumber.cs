using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ElPlus.Icons;

namespace ElPlus;

/// <summary>数字输入框加减按钮位置，对应 Element Plus <c>el-input-number</c> 的 <c>controls-position</c>。</summary>
public enum ElInputNumberControlsPosition
{
    /// <summary>左右两侧各一个按钮（默认）。</summary>
    Default,

    /// <summary>按钮叠放在右侧。</summary>
    Right,
}

/// <summary>
/// Element Plus 风格数字输入框。用法：<c>&lt;el:ElInputNumber Value="{Binding Count}" Min="0" Max="10" /&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>model-value</c> / <c>min</c> / <c>max</c> / <c>step</c> / <c>step-strictly</c> /
/// <c>precision</c> / <c>controls-position</c> / <c>placeholder</c> / <c>readonly</c> / <c>size</c>；
/// 支持键盘 Up / Down 步进、Enter 或失焦提交手工输入，非法输入自动还原。
/// </para>
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(Border))]
[TemplatePart(Name = PartTextBox, Type = typeof(TextBox))]
[TemplatePart(Name = PartPlaceholder, Type = typeof(TextBlock))]
[TemplatePart(Name = PartIncrease, Type = typeof(Button))]
[TemplatePart(Name = PartDecrease, Type = typeof(Button))]
public class ElInputNumber : Control, IElFormControl
{
    /// <summary>模板根元素部件名。</summary>
    public const string PartRoot = "PART_Root";

    /// <summary>数值输入框部件名。</summary>
    public const string PartTextBox = "PART_TextBox";

    /// <summary>占位提示文本部件名（无文本时显示 <see cref="Placeholder"/>）。</summary>
    public const string PartPlaceholder = "PART_Placeholder";

    /// <summary>增加按钮部件名。</summary>
    public const string PartIncrease = "PART_Increase";

    /// <summary>减少按钮部件名。</summary>
    public const string PartDecrease = "PART_Decrease";

    private static readonly DependencyPropertyKey HasTextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasText),
        typeof(bool),
        typeof(ElInputNumber),
        new FrameworkPropertyMetadata(false));

    private TextBox? _textBox;
    private Button? _increaseButton;
    private Button? _decreaseButton;
    private double? _initialValue;
    private bool _initialCaptured;
    private bool _normalizing;

    static ElInputNumber()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElInputNumber), new FrameworkPropertyMetadata(typeof(ElInputNumber)));
    }

    /// <summary>初始化数字输入框，捕获初始值。</summary>
    public ElInputNumber()
    {
        Loaded += OnLoaded;
    }

    /// <summary>当前数值（双向绑定默认开启），默认 null（空）。</summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(double?),
        typeof(ElInputNumber),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValueChanged));

    /// <summary>最小值，默认 <see cref="double.NegativeInfinity"/>（不限制）。</summary>
    public static readonly DependencyProperty MinProperty = DependencyProperty.Register(
        nameof(Min),
        typeof(double),
        typeof(ElInputNumber),
        new FrameworkPropertyMetadata(double.NegativeInfinity, OnRangeChanged));

    /// <summary>最大值，默认 <see cref="double.PositiveInfinity"/>（不限制）。</summary>
    public static readonly DependencyProperty MaxProperty = DependencyProperty.Register(
        nameof(Max),
        typeof(double),
        typeof(ElInputNumber),
        new FrameworkPropertyMetadata(double.PositiveInfinity, OnRangeChanged));

    /// <summary>步进值，默认 1（必须大于 0）。</summary>
    public static readonly DependencyProperty StepProperty = DependencyProperty.Register(
        nameof(Step),
        typeof(double),
        typeof(ElInputNumber),
        new FrameworkPropertyMetadata(1d), IsValidStep);

    /// <summary>是否严格按步进值取整（只能取 Min + n × Step），默认 false。</summary>
    public static readonly DependencyProperty StepStrictlyProperty = DependencyProperty.Register(
        nameof(StepStrictly),
        typeof(bool),
        typeof(ElInputNumber),
        new FrameworkPropertyMetadata(false, OnRangeChanged));

    /// <summary>小数位数，默认 -1 表示不强制（按原值显示）。</summary>
    public static readonly DependencyProperty PrecisionProperty = DependencyProperty.Register(
        nameof(Precision),
        typeof(int),
        typeof(ElInputNumber),
        new FrameworkPropertyMetadata(-1, OnRangeChanged), IsValidPrecision);

    /// <summary>是否显示加减按钮，默认 true。</summary>
    public static readonly DependencyProperty ControlsProperty = DependencyProperty.Register(
        nameof(Controls),
        typeof(bool),
        typeof(ElInputNumber),
        new FrameworkPropertyMetadata(true));

    /// <summary>清空输入时回填的数值，默认 null（清空后 Value 为 null）。</summary>
    public static readonly DependencyProperty ValueOnClearProperty = DependencyProperty.Register(
        nameof(ValueOnClear),
        typeof(double?),
        typeof(ElInputNumber),
        new FrameworkPropertyMetadata(null));

    /// <summary>输入框展示文本格式化委托（接收当前数值，返回展示文本），默认 null。</summary>
    public static readonly DependencyProperty FormatterProperty = DependencyProperty.Register(
        nameof(Formatter),
        typeof(Func<double?, string>),
        typeof(ElInputNumber),
        new FrameworkPropertyMetadata(null, OnFormatterChanged));

    /// <summary>输入文本解析委托（接收用户输入文本，返回数值；返回 null 或 NaN 时还原），默认 null。</summary>
    public static readonly DependencyProperty ParserProperty = DependencyProperty.Register(
        nameof(Parser),
        typeof(Func<string, double?>),
        typeof(ElInputNumber),
        new FrameworkPropertyMetadata(null));

    /// <summary>加减按钮位置，默认 <see cref="ElInputNumberControlsPosition.Default"/>。</summary>
    public static readonly DependencyProperty ControlsPositionProperty = DependencyProperty.Register(
        nameof(ControlsPosition),
        typeof(ElInputNumberControlsPosition),
        typeof(ElInputNumber),
        new FrameworkPropertyMetadata(ElInputNumberControlsPosition.Default));

    /// <summary>占位提示文本，默认 null。</summary>
    public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.Register(
        nameof(Placeholder),
        typeof(string),
        typeof(ElInputNumber),
        new FrameworkPropertyMetadata(null));

    /// <summary>增加按钮图标几何（通常来自 <see cref="ElIcons"/>）；默认 <see cref="ElIcons.CaretTop"/>。</summary>
    public static readonly DependencyProperty IncreaseIconProperty = DependencyProperty.Register(
        nameof(IncreaseIcon),
        typeof(Geometry),
        typeof(ElInputNumber),
        new FrameworkPropertyMetadata(ElIcons.CaretTop));

    /// <summary>减少按钮图标几何（通常来自 <see cref="ElIcons"/>）；默认 <see cref="ElIcons.CaretBottom"/>。</summary>
    public static readonly DependencyProperty DecreaseIconProperty = DependencyProperty.Register(
        nameof(DecreaseIcon),
        typeof(Geometry),
        typeof(ElInputNumber),
        new FrameworkPropertyMetadata(ElIcons.CaretBottom));

    /// <summary>是否只读，默认 false。</summary>
    public static readonly DependencyProperty ReadonlyProperty = DependencyProperty.Register(
        nameof(Readonly),
        typeof(bool),
        typeof(ElInputNumber),
        new FrameworkPropertyMetadata(false));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElInputNumber));

    /// <summary>当前输入框文本是否非空（只读），默认 false；为 false 时模板显示 <see cref="Placeholder"/>。</summary>
    public static readonly DependencyProperty HasTextProperty = HasTextPropertyKey.DependencyProperty;

    /// <summary>当前数值，默认 null。</summary>
    public double? Value
    {
        get => (double?)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>最小值，默认 <see cref="double.NegativeInfinity"/>。</summary>
    public double Min
    {
        get => (double)GetValue(MinProperty);
        set => SetValue(MinProperty, value);
    }

    /// <summary>最大值，默认 <see cref="double.PositiveInfinity"/>。</summary>
    public double Max
    {
        get => (double)GetValue(MaxProperty);
        set => SetValue(MaxProperty, value);
    }

    /// <summary>步进值，默认 1。</summary>
    public double Step
    {
        get => (double)GetValue(StepProperty);
        set => SetValue(StepProperty, value);
    }

    /// <summary>是否严格按步进值取整，默认 false。</summary>
    public bool StepStrictly
    {
        get => (bool)GetValue(StepStrictlyProperty);
        set => SetValue(StepStrictlyProperty, value);
    }

    /// <summary>小数位数，默认 -1 表示不强制。</summary>
    public int Precision
    {
        get => (int)GetValue(PrecisionProperty);
        set => SetValue(PrecisionProperty, value);
    }

    /// <summary>是否显示加减按钮，默认 true。</summary>
    public bool Controls
    {
        get => (bool)GetValue(ControlsProperty);
        set => SetValue(ControlsProperty, value);
    }

    /// <summary>清空输入时回填的数值，默认 null（清空后 Value 为 null）。</summary>
    public double? ValueOnClear
    {
        get => (double?)GetValue(ValueOnClearProperty);
        set => SetValue(ValueOnClearProperty, value);
    }

    /// <summary>展示文本格式化委托，默认 null。</summary>
    public Func<double?, string>? Formatter
    {
        get => (Func<double?, string>?)GetValue(FormatterProperty);
        set => SetValue(FormatterProperty, value);
    }

    /// <summary>输入文本解析委托，默认 null。</summary>
    public Func<string, double?>? Parser
    {
        get => (Func<string, double?>?)GetValue(ParserProperty);
        set => SetValue(ParserProperty, value);
    }

    /// <summary>加减按钮位置，默认左侧减少 / 右侧增加。</summary>
    public ElInputNumberControlsPosition ControlsPosition
    {
        get => (ElInputNumberControlsPosition)GetValue(ControlsPositionProperty);
        set => SetValue(ControlsPositionProperty, value);
    }

    /// <summary>占位提示文本，默认 null。</summary>
    public string? Placeholder
    {
        get => (string?)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    /// <summary>增加按钮图标几何，默认 <see cref="ElIcons.CaretTop"/>。</summary>
    public Geometry? IncreaseIcon
    {
        get => (Geometry?)GetValue(IncreaseIconProperty);
        set => SetValue(IncreaseIconProperty, value);
    }

    /// <summary>减少按钮图标几何，默认 <see cref="ElIcons.CaretBottom"/>。</summary>
    public Geometry? DecreaseIcon
    {
        get => (Geometry?)GetValue(DecreaseIconProperty);
        set => SetValue(DecreaseIconProperty, value);
    }

    /// <summary>是否只读，默认 false。</summary>
    public bool Readonly
    {
        get => (bool)GetValue(ReadonlyProperty);
        set => SetValue(ReadonlyProperty, value);
    }

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域。</summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <summary>当前输入框文本是否非空（只读）；为 false 时显示占位提示。</summary>
    public bool HasText => (bool)GetValue(HasTextProperty);

    /// <summary>数值变化时触发。</summary>
    public event EventHandler? ValueChanged;

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        DetachParts();

        base.OnApplyTemplate();

        _textBox = GetTemplateChild(PartTextBox) as TextBox;
        _increaseButton = GetTemplateChild(PartIncrease) as Button;
        _decreaseButton = GetTemplateChild(PartDecrease) as Button;

        if (_textBox is not null)
        {
            _textBox.LostKeyboardFocus += OnTextBoxLostKeyboardFocus;
            _textBox.PreviewKeyDown += OnTextBoxKeyDown;
            _textBox.TextChanged += OnTextBoxTextChanged;
        }

        if (_increaseButton is not null)
        {
            _increaseButton.Click += OnIncreaseClick;
        }

        if (_decreaseButton is not null)
        {
            _decreaseButton.Click += OnDecreaseClick;
        }

        SyncTextFromValue();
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
    object? IElFormControl.GetFormValue() => Value;

    /// <inheritdoc />
    void IElFormControl.ResetFormValue()
    {
        if (!_initialCaptured)
        {
            _initialValue = Value;
            _initialCaptured = true;
        }

        Value = _initialValue;
    }

    /// <summary>按步进值增加一个步长。</summary>
    public void Increase() => StepBy(Step, true);

    /// <summary>按步进值减少一个步长。</summary>
    public void Decrease() => StepBy(-Step, true);

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (!_initialCaptured)
        {
            _initialValue = Value;
            _initialCaptured = true;
        }
    }

    private void DetachParts()
    {
        if (_textBox is not null)
        {
            _textBox.LostKeyboardFocus -= OnTextBoxLostKeyboardFocus;
            _textBox.PreviewKeyDown -= OnTextBoxKeyDown;
            _textBox.TextChanged -= OnTextBoxTextChanged;
        }

        if (_increaseButton is not null)
        {
            _increaseButton.Click -= OnIncreaseClick;
        }

        if (_decreaseButton is not null)
        {
            _decreaseButton.Click -= OnDecreaseClick;
        }
    }

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var input = (ElInputNumber)d;
        if (!input._normalizing && input.Value is { } value)
        {
            var normalized = input.Normalize(value);
            if (!normalized.Equals(value))
            {
                input._normalizing = true;
                try
                {
                    input.SetCurrentValue(ValueProperty, normalized);
                }
                finally
                {
                    input._normalizing = false;
                }

                return;
            }
        }

        input.SyncTextFromValue();
        input.ValueChanged?.Invoke(input, EventArgs.Empty);
    }

    private static void OnRangeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var input = (ElInputNumber)d;
        if (input._normalizing)
        {
            return;
        }

        if (input.Value is { } value)
        {
            var normalized = input.Normalize(value);
            if (!Equals(normalized, input.Value))
            {
                input.Value = normalized;
            }
        }
    }

    private static bool IsValidStep(object value) => value is double step && step > 0 && !double.IsInfinity(step) && !double.IsNaN(step);

    private static bool IsValidPrecision(object value) => value is int precision && precision >= -1 && precision <= 15;

    private static void OnFormatterChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElInputNumber)d).SyncTextFromValue();

    private void OnTextBoxLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        CommitText();
    }

    private void OnTextBoxTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_textBox is not null)
        {
            UpdateHasText(_textBox.Text);
        }
    }

    private void OnTextBoxKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Enter:
                CommitText();
                e.Handled = true;
                break;
            case Key.Up:
                StepBy(Step, true);
                e.Handled = true;
                break;
            case Key.Down:
                StepBy(-Step, true);
                e.Handled = true;
                break;
        }
    }

    private void OnIncreaseClick(object sender, RoutedEventArgs e) => StepBy(Step, true);

    private void OnDecreaseClick(object sender, RoutedEventArgs e) => StepBy(-Step, true);

    private void CommitText()
    {
        if (_textBox is null)
        {
            return;
        }

        var text = _textBox.Text.Trim();
        if (text.Length == 0)
        {
            var fallback = ValueOnClear;
            if (!Equals(Value, fallback))
            {
                SetValueFromUser(fallback);
            }

            return;
        }

        double parsed;
        if (Parser is not null)
        {
            var custom = Parser(text);
            if (custom is null || double.IsNaN(custom.Value))
            {
                SyncTextFromValue();
                return;
            }

            parsed = custom.Value;
        }
        else if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed)
                 && !double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out parsed))
        {
            SyncTextFromValue();
            return;
        }

        var normalized = Normalize(parsed);
        if (!Equals(normalized, Value))
        {
            SetValueFromUser(normalized);
        }
        else
        {
            SyncTextFromValue();
            ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
        }
    }

    private void StepBy(double delta, bool fromUser)
    {
        if (Readonly || !IsEnabled)
        {
            return;
        }

        var current = Value ?? 0d;
        var next = Normalize(current + delta);
        if (!Equals(next, Value))
        {
            if (fromUser)
            {
                SetValueFromUser(next);
            }
            else
            {
                Value = next;
            }
        }
        else
        {
            SyncTextFromValue();
        }
    }

    private void SetValueFromUser(double? value)
    {
        Value = value;
        SyncTextFromValue();
        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
    }

    private double Normalize(double value)
    {
        if (double.IsNaN(value))
        {
            return value;
        }

        if (StepStrictly && Step > 0)
        {
            var origin = double.IsInfinity(Min) ? 0d : Min;
            value = origin + Math.Round((value - origin) / Step, MidpointRounding.AwayFromZero) * Step;
        }

        if (value < Min)
        {
            value = Min;
        }

        if (value > Max)
        {
            value = Max;
        }

        if (Precision >= 0)
        {
            value = Math.Round(value, Precision, MidpointRounding.AwayFromZero);
        }

        return value;
    }

    private void SyncTextFromValue()
    {
        var text = FormatValue(Value);
        if (_textBox is not null)
        {
            _textBox.Text = text;
        }

        UpdateHasText(text);
    }

    private void UpdateHasText(string? text)
    {
        var hasText = !string.IsNullOrEmpty(text);
        if (!Equals(HasText, hasText))
        {
            SetValue(HasTextPropertyKey, hasText);
        }
    }

    private string FormatValue(double? value)
    {
        if (Formatter is not null)
        {
            return Formatter(value) ?? string.Empty;
        }

        if (value is null)
        {
            return string.Empty;
        }

        return Precision >= 0
            ? value.Value.ToString($"F{Precision}", CultureInfo.InvariantCulture)
            : value.Value.ToString("G", CultureInfo.InvariantCulture);
    }
}
