using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// Element Plus 风格时间选择器。用法：<c>&lt;el:ElTimePicker Value="{Binding Time}" Format="HH:mm:ss" /&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>el-time-picker</c>：支持手工输入（HH:mm 或 HH:mm:ss，Enter 提交、非法文本回退）、
/// 时 / 分 / 秒三列下拉面板（统一经 <see cref="OverlayManager"/> 显示）、清空与「此刻 / 确定」快捷操作。
/// 纯键盘可完成输入：Tab 聚焦输入框 → 输入时间 → Enter 提交；或按 Down 打开面板用方向键选择。
/// </para>
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(Border))]
[TemplatePart(Name = PartTextBox, Type = typeof(TextBox))]
[TemplatePart(Name = PartClear, Type = typeof(Button))]
public class ElTimePicker : Control, IElFormControl
{
    /// <summary>模板根元素部件名。</summary>
    public const string PartRoot = "PART_Root";

    /// <summary>时间输入框部件名。</summary>
    public const string PartTextBox = "PART_TextBox";

    /// <summary>清除按钮部件名。</summary>
    public const string PartClear = "PART_Clear";

    /// <summary>范围选择开始占位文本部件名。</summary>
    public const string PartStartPlaceholder = "PART_StartPlaceholder";

    /// <summary>范围选择结束占位文本部件名。</summary>
    public const string PartEndPlaceholder = "PART_EndPlaceholder";

    private static readonly DependencyPropertyKey DisplayTextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(DisplayText),
        typeof(string),
        typeof(ElTimePicker),
        new FrameworkPropertyMetadata(string.Empty));

    private static readonly DependencyPropertyKey HasSelectionPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasSelection),
        typeof(bool),
        typeof(ElTimePicker),
        new FrameworkPropertyMetadata(false));

    private Border? _root;
    private TextBox? _textBox;
    private Button? _clearButton;
    private TextBlock? _startPlaceholder;
    private TextBlock? _endPlaceholder;
    private OverlayHandle? _handle;
    private Border? _surface;
    private readonly List<ListBox> _columns = new();
    private bool _syncingColumns;
    private bool _suppressDropDownChange;
    private bool _initialCaptured;
    private TimeSpan? _initialValue;
    private TimeSpan? _initialEndValue;

    static ElTimePicker()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElTimePicker), new FrameworkPropertyMetadata(typeof(ElTimePicker)));
    }

    /// <summary>初始化时间选择器并监听加载 / 卸载事件。</summary>
    public ElTimePicker()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>选中时间（双向绑定默认开启），默认 null。</summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(TimeSpan?),
        typeof(ElTimePicker),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValueChanged));

    /// <summary>时间显示 / 解析格式，默认 <c>HH:mm:ss</c>。</summary>
    public static readonly DependencyProperty FormatProperty = DependencyProperty.Register(
        nameof(Format),
        typeof(string),
        typeof(ElTimePicker),
        new FrameworkPropertyMetadata(ElTimeEngine.DefaultFormat, OnFormatChanged));

    /// <summary>占位提示文本，默认 null。</summary>
    public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.Register(
        nameof(Placeholder),
        typeof(string),
        typeof(ElTimePicker),
        new FrameworkPropertyMetadata(null));

    /// <summary>是否允许手工输入，默认 true；false 时输入框只读、只能通过面板选择。</summary>
    public static readonly DependencyProperty EditableProperty = DependencyProperty.Register(
        nameof(Editable),
        typeof(bool),
        typeof(ElTimePicker),
        new FrameworkPropertyMetadata(true));

    /// <summary>是否可清空，默认 false。</summary>
    public static readonly DependencyProperty ClearableProperty = DependencyProperty.Register(
        nameof(Clearable),
        typeof(bool),
        typeof(ElTimePicker),
        new FrameworkPropertyMetadata(false));

    /// <summary>下拉面板是否打开（双向绑定默认开启），默认 false。</summary>
    public static readonly DependencyProperty IsDropDownOpenProperty = DependencyProperty.Register(
        nameof(IsDropDownOpen),
        typeof(bool),
        typeof(ElTimePicker),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnDropDownOpenChanged));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElTimePicker));

    /// <summary>是否为时间范围选择（开始时间 + 结束时间），默认 false。</summary>
    public static readonly DependencyProperty IsRangeProperty = DependencyProperty.Register(
        nameof(IsRange),
        typeof(bool),
        typeof(ElTimePicker),
        new FrameworkPropertyMetadata(false, OnOptionChanged));

    /// <summary>范围选择的结束时间（仅 <see cref="IsRange"/> 为 true 时使用，双向绑定默认开启），默认 null。</summary>
    public static readonly DependencyProperty EndValueProperty = DependencyProperty.Register(
        nameof(EndValue),
        typeof(TimeSpan?),
        typeof(ElTimePicker),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValueChanged));

    /// <summary>范围模式下开始输入框的占位文本，默认 null（回退到 <see cref="Placeholder"/>）。</summary>
    public static readonly DependencyProperty StartPlaceholderProperty = DependencyProperty.Register(
        nameof(StartPlaceholder),
        typeof(string),
        typeof(ElTimePicker),
        new FrameworkPropertyMetadata(null, OnFormatChanged));

    /// <summary>范围模式下结束输入框的占位文本，默认 null。</summary>
    public static readonly DependencyProperty EndPlaceholderProperty = DependencyProperty.Register(
        nameof(EndPlaceholder),
        typeof(string),
        typeof(ElTimePicker),
        new FrameworkPropertyMetadata(null, OnFormatChanged));

    /// <summary>是否显示上下箭头微调控件，默认 false。</summary>
    public static readonly DependencyProperty ArrowControlProperty = DependencyProperty.Register(
        nameof(ArrowControl),
        typeof(bool),
        typeof(ElTimePicker),
        new FrameworkPropertyMetadata(false, OnOptionChanged));

    /// <summary>绑定值的格式化字符串；设置后 <see cref="FormattedValue"/> 按它输出，默认 null。</summary>
    public static readonly DependencyProperty ValueFormatProperty = DependencyProperty.Register(
        nameof(ValueFormat),
        typeof(string),
        typeof(ElTimePicker),
        new FrameworkPropertyMetadata(null, OnValueChanged));

    /// <summary>下拉面板附加类名，默认 null；WPF 无 CSS 类，等价写入面板表面 <see cref="FrameworkElement.Tag"/>。</summary>
    public static readonly DependencyProperty PopperClassProperty = DependencyProperty.Register(
        nameof(PopperClass),
        typeof(string),
        typeof(ElTimePicker),
        new FrameworkPropertyMetadata(null, OnPopperClassChanged));

    /// <summary>整段时间的禁用判定；返回 true 的时间不可选择，默认 null。</summary>
    public static readonly DependencyProperty DisabledTimeProperty = DependencyProperty.Register(
        nameof(DisabledTime),
        typeof(Func<TimeSpan, bool>),
        typeof(ElTimePicker),
        new FrameworkPropertyMetadata(null, OnOptionChanged));

    /// <summary>小时禁用判定（参数为 0–23），默认 null。</summary>
    public static readonly DependencyProperty DisabledHoursProperty = DependencyProperty.Register(
        nameof(DisabledHours),
        typeof(Func<int, bool>),
        typeof(ElTimePicker),
        new FrameworkPropertyMetadata(null, OnOptionChanged));

    /// <summary>分钟禁用判定（参数为 0–59），默认 null。</summary>
    public static readonly DependencyProperty DisabledMinutesProperty = DependencyProperty.Register(
        nameof(DisabledMinutes),
        typeof(Func<int, bool>),
        typeof(ElTimePicker),
        new FrameworkPropertyMetadata(null, OnOptionChanged));

    /// <summary>秒禁用判定（参数为 0–59），默认 null。</summary>
    public static readonly DependencyProperty DisabledSecondsProperty = DependencyProperty.Register(
        nameof(DisabledSeconds),
        typeof(Func<int, bool>),
        typeof(ElTimePicker),
        new FrameworkPropertyMetadata(null, OnOptionChanged));

    private static readonly DependencyPropertyKey FormattedValuePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(FormattedValue),
        typeof(string),
        typeof(ElTimePicker),
        new FrameworkPropertyMetadata(string.Empty));

    /// <summary>按 <see cref="ValueFormat"/>（未设置时按 <see cref="Format"/>）格式化后的值文本（只读）。</summary>
    public static readonly DependencyProperty FormattedValueProperty = FormattedValuePropertyKey.DependencyProperty;

    /// <summary>当前显示文本（只读），未选中时为空字符串。</summary>
    public static readonly DependencyProperty DisplayTextProperty = DisplayTextPropertyKey.DependencyProperty;

    /// <summary>当前是否存在选中值（只读）。</summary>
    public static readonly DependencyProperty HasSelectionProperty = HasSelectionPropertyKey.DependencyProperty;

    /// <summary>选中时间，默认 null。</summary>
    public TimeSpan? Value
    {
        get => (TimeSpan?)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>时间显示 / 解析格式，默认 <c>HH:mm:ss</c>。</summary>
    public string Format
    {
        get => (string?)GetValue(FormatProperty) ?? ElTimeEngine.DefaultFormat;
        set => SetValue(FormatProperty, value);
    }

    /// <summary>占位提示文本，默认 null。</summary>
    public string? Placeholder
    {
        get => (string?)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    /// <summary>是否允许手工输入，默认 true。</summary>
    public bool Editable
    {
        get => (bool)GetValue(EditableProperty);
        set => SetValue(EditableProperty, value);
    }

    /// <summary>是否可清空，默认 false。</summary>
    public bool Clearable
    {
        get => (bool)GetValue(ClearableProperty);
        set => SetValue(ClearableProperty, value);
    }

    /// <summary>下拉面板是否打开，默认 false。</summary>
    public bool IsDropDownOpen
    {
        get => (bool)GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域。</summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <summary>当前显示文本（只读）。</summary>
    public string DisplayText => (string?)GetValue(DisplayTextProperty) ?? string.Empty;

    /// <summary>当前是否存在选中值（只读）。</summary>
    public bool HasSelection => (bool)GetValue(HasSelectionProperty);

    /// <summary>是否为时间范围选择，默认 false。</summary>
    public bool IsRange
    {
        get => (bool)GetValue(IsRangeProperty);
        set => SetValue(IsRangeProperty, value);
    }

    /// <summary>范围选择的结束时间，默认 null。</summary>
    public TimeSpan? EndValue
    {
        get => (TimeSpan?)GetValue(EndValueProperty);
        set => SetValue(EndValueProperty, value);
    }

    /// <summary>范围模式下开始输入框的占位文本，默认 null。</summary>
    public string? StartPlaceholder
    {
        get => (string?)GetValue(StartPlaceholderProperty);
        set => SetValue(StartPlaceholderProperty, value);
    }

    /// <summary>范围模式下结束输入框的占位文本，默认 null。</summary>
    public string? EndPlaceholder
    {
        get => (string?)GetValue(EndPlaceholderProperty);
        set => SetValue(EndPlaceholderProperty, value);
    }

    /// <summary>是否显示上下箭头微调控件，默认 false。</summary>
    public bool ArrowControl
    {
        get => (bool)GetValue(ArrowControlProperty);
        set => SetValue(ArrowControlProperty, value);
    }

    /// <summary>绑定值的格式化字符串，默认 null。</summary>
    public string? ValueFormat
    {
        get => (string?)GetValue(ValueFormatProperty);
        set => SetValue(ValueFormatProperty, value);
    }

    /// <summary>下拉面板附加类名，默认 null。</summary>
    public string? PopperClass
    {
        get => (string?)GetValue(PopperClassProperty);
        set => SetValue(PopperClassProperty, value);
    }

    /// <summary>整段时间的禁用判定，默认 null。</summary>
    public Func<TimeSpan, bool>? DisabledTime
    {
        get => (Func<TimeSpan, bool>?)GetValue(DisabledTimeProperty);
        set => SetValue(DisabledTimeProperty, value);
    }

    /// <summary>小时禁用判定，默认 null。</summary>
    public Func<int, bool>? DisabledHours
    {
        get => (Func<int, bool>?)GetValue(DisabledHoursProperty);
        set => SetValue(DisabledHoursProperty, value);
    }

    /// <summary>分钟禁用判定，默认 null。</summary>
    public Func<int, bool>? DisabledMinutes
    {
        get => (Func<int, bool>?)GetValue(DisabledMinutesProperty);
        set => SetValue(DisabledMinutesProperty, value);
    }

    /// <summary>秒禁用判定，默认 null。</summary>
    public Func<int, bool>? DisabledSeconds
    {
        get => (Func<int, bool>?)GetValue(DisabledSecondsProperty);
        set => SetValue(DisabledSecondsProperty, value);
    }

    /// <summary>按 <see cref="ValueFormat"/>（未设置时按 <see cref="Format"/>）格式化的值文本（只读）。</summary>
    public string FormattedValue => (string?)GetValue(FormattedValueProperty) ?? string.Empty;

    /// <summary>选中值发生变化时触发。</summary>
    public event EventHandler? ValueChanged;

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_root is not null)
        {
            _root.PreviewMouseLeftButtonDown -= OnRootPreviewMouseLeftButtonDown;
        }

        if (_textBox is not null)
        {
            _textBox.PreviewMouseLeftButtonDown -= OnTextBoxPreviewMouseLeftButtonDown;
            _textBox.LostKeyboardFocus -= OnTextBoxLostKeyboardFocus;
        }

        if (_clearButton is not null)
        {
            _clearButton.Click -= OnClearClick;
        }

        base.OnApplyTemplate();

        _root = GetTemplateChild(PartRoot) as Border;
        _textBox = GetTemplateChild(PartTextBox) as TextBox;
        _clearButton = GetTemplateChild(PartClear) as Button;
        _startPlaceholder = GetTemplateChild(PartStartPlaceholder) as TextBlock;
        _endPlaceholder = GetTemplateChild(PartEndPlaceholder) as TextBlock;

        if (_root is not null)
        {
            _root.PreviewMouseLeftButtonDown += OnRootPreviewMouseLeftButtonDown;
        }

        if (_textBox is not null)
        {
            _textBox.PreviewMouseLeftButtonDown += OnTextBoxPreviewMouseLeftButtonDown;
            _textBox.LostKeyboardFocus += OnTextBoxLostKeyboardFocus;
        }

        if (_clearButton is not null)
        {
            _clearButton.Click += OnClearClick;
        }

        UpdateSelectionVisuals();
    }

    /// <inheritdoc />
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.Handled || !IsEnabled)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.Down:
                if (!IsDropDownOpen)
                {
                    IsDropDownOpen = true;
                    e.Handled = true;
                }

                break;
            case Key.Enter:
                if (Editable)
                {
                    CommitText();
                    if (IsDropDownOpen)
                    {
                        IsDropDownOpen = false;
                    }
                }
                else if (!IsDropDownOpen)
                {
                    IsDropDownOpen = true;
                }

                e.Handled = true;
                break;
            case Key.Escape:
                if (IsDropDownOpen)
                {
                    IsDropDownOpen = false;
                    e.Handled = true;
                }
                else if (Editable)
                {
                    RestoreText();
                    e.Handled = true;
                }

                break;
            case Key.Space:
                if (!Editable && !IsDropDownOpen)
                {
                    IsDropDownOpen = true;
                    e.Handled = true;
                }

                break;
        }
    }

    /// <inheritdoc />
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        if (!IsKeyboardFocusWithin && !IsDropDownOpen)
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
            _initialEndValue = EndValue;
            _initialCaptured = true;
        }

        Value = _initialValue;
        EndValue = _initialEndValue;
    }

    /// <summary>清除选中时间并触发校验变化。</summary>
    public void ClearSelection()
    {
        SetCurrentValue(ValueProperty, null);
        if (IsRange)
        {
            SetCurrentValue(EndValueProperty, null);
        }

        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
        FocusInput();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (!_initialCaptured)
        {
            _initialValue = Value;
            _initialEndValue = EndValue;
            _initialCaptured = true;
        }

        UpdateSelectionVisuals();
        if (IsDropDownOpen && _handle is null)
        {
            OpenDropDownInternal();
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (IsDropDownOpen)
        {
            _suppressDropDownChange = true;
            SetCurrentValue(IsDropDownOpenProperty, false);
            _suppressDropDownChange = false;
        }

        CloseDropDownInternal();
    }

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (ElTimePicker)d;
        picker.UpdateSelectionVisuals();
        picker.SyncColumns();
        picker.ValueChanged?.Invoke(picker, EventArgs.Empty);
    }

    private static void OnPopperClassChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (ElTimePicker)d;
        if (picker._surface is not null)
        {
            picker._surface.Tag = picker.PopperClass;
        }
    }

    private static void OnFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElTimePicker)d).UpdateSelectionVisuals();

    private static void OnOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (ElTimePicker)d;
        picker.UpdateSelectionVisuals();
        if (picker.IsDropDownOpen && picker._handle is not null)
        {
            picker.CloseDropDownInternal();
            picker.OpenDropDownInternal();
        }
    }

    private static void OnDropDownOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (ElTimePicker)d;
        if (picker._suppressDropDownChange)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            picker.OpenDropDownInternal();
        }
        else
        {
            picker.CloseDropDownInternal();
        }
    }

    private void UpdateSelectionVisuals()
    {
        var value = Value;
        var text = value is null ? string.Empty : ElTimeEngine.Format(value.Value, Format);
        if (IsRange)
        {
            var endText = EndValue is null ? string.Empty : ElTimeEngine.Format(EndValue.Value, Format);
            text = value is null && EndValue is null ? string.Empty : text + " - " + endText;
        }

        if (!string.Equals(DisplayText, text, StringComparison.Ordinal))
        {
            SetValue(DisplayTextPropertyKey, text);
        }

        var formatted = value is null ? string.Empty : ElTimeEngine.Format(value.Value, ValueFormat ?? Format);
        if (IsRange && EndValue is not null)
        {
            formatted = (value is null ? string.Empty : ElTimeEngine.Format(value.Value, ValueFormat ?? Format))
                + " - " + ElTimeEngine.Format(EndValue.Value, ValueFormat ?? Format);
        }

        if (!string.Equals(FormattedValue, formatted, StringComparison.Ordinal))
        {
            SetValue(FormattedValuePropertyKey, formatted);
        }

        var has = value is not null || (IsRange && EndValue is not null);
        if (!Equals(HasSelection, has))
        {
            SetValue(HasSelectionPropertyKey, has);
        }

        if (_textBox is not null && !string.Equals(_textBox.Text, text, StringComparison.Ordinal))
        {
            _textBox.Text = text;
        }

        if (_startPlaceholder is not null)
        {
            _startPlaceholder.Text = StartPlaceholder ?? Placeholder;
        }

        if (_endPlaceholder is not null)
        {
            _endPlaceholder.Text = EndPlaceholder ?? string.Empty;
        }
    }

    private void RestoreText() => UpdateSelectionVisuals();

    private void CommitText()
    {
        if (_textBox is null)
        {
            return;
        }

        var raw = _textBox.Text;
        if (string.IsNullOrWhiteSpace(raw))
        {
            if (Value is not null || EndValue is not null)
            {
                SetCurrentValue(ValueProperty, null);
                if (IsRange)
                {
                    SetCurrentValue(EndValueProperty, null);
                }

                ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
            }

            return;
        }

        if (IsRange)
        {
            if (!TryParseRangeText(raw, out var startParsed, out var endParsed)
                || IsTimeDisabled(startParsed)
                || IsTimeDisabled(endParsed))
            {
                RestoreText();
                return;
            }

            if (endParsed < startParsed)
            {
                (startParsed, endParsed) = (endParsed, startParsed);
            }

            var changed = false;
            if (Value != startParsed)
            {
                SetCurrentValue(ValueProperty, startParsed);
                changed = true;
            }

            if (EndValue != endParsed)
            {
                SetCurrentValue(EndValueProperty, endParsed);
                changed = true;
            }

            if (changed)
            {
                ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
            }
            else
            {
                UpdateSelectionVisuals();
            }

            return;
        }

        if (ElTimeEngine.TryParse(raw, out var parsed))
        {
            if (IsTimeDisabled(parsed))
            {
                RestoreText();
                return;
            }

            if (Value != parsed)
            {
                SetCurrentValue(ValueProperty, parsed);
                ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
            }
            else
            {
                UpdateSelectionVisuals();
            }
        }
        else
        {
            RestoreText();
        }
    }

    private bool TryParseRangeText(string raw, out TimeSpan start, out TimeSpan end)
    {
        start = default;
        end = default;
        var separator = raw.Contains(" - ", StringComparison.Ordinal) ? " - " : "-";
        var parts = raw.Split(separator, StringSplitOptions.TrimEntries);
        if (parts.Length == 1)
        {
            if (!ElTimeEngine.TryParse(parts[0], out var single))
            {
                return false;
            }

            start = single;
            end = single;
            return true;
        }

        if (parts.Length != 2)
        {
            return false;
        }

        var startText = parts[0];
        var endText = parts[1];
        var hasStart = ElTimeEngine.TryParse(startText, out var parsedStart);
        var hasEnd = ElTimeEngine.TryParse(endText, out var parsedEnd);
        if (hasStart && hasEnd)
        {
            start = parsedStart;
            end = parsedEnd;
            return true;
        }

        if (hasStart && string.IsNullOrWhiteSpace(endText))
        {
            start = parsedStart;
            end = parsedStart;
            return true;
        }

        if (hasEnd && string.IsNullOrWhiteSpace(startText))
        {
            start = parsedEnd;
            end = parsedEnd;
            return true;
        }

        return false;
    }

    private bool IsTimeDisabled(TimeSpan time)
    {
        if (time < TimeSpan.Zero || time >= TimeSpan.FromDays(1))
        {
            return true;
        }

        return DisabledHours?.Invoke(time.Hours) == true
            || DisabledMinutes?.Invoke(time.Minutes) == true
            || DisabledSeconds?.Invoke(time.Seconds) == true
            || DisabledTime?.Invoke(time) == true;
    }

    private void OnRootPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (!IsEnabled)
        {
            return;
        }

        var source = e.OriginalSource as DependencyObject;
        if (_clearButton is not null && (ReferenceEquals(source, _clearButton) || IsDescendant(source, _clearButton)))
        {
            return;
        }

        if (Editable && _textBox is not null && (ReferenceEquals(source, _textBox) || IsDescendant(source, _textBox)))
        {
            if (!IsDropDownOpen)
            {
                IsDropDownOpen = true;
            }

            return;
        }

        if (Editable && _textBox is not null)
        {
            _textBox.Focus();
            IsDropDownOpen = true;
            return;
        }

        Focus();
        IsDropDownOpen = !IsDropDownOpen;
        e.Handled = true;
    }

    private void OnTextBoxPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (!IsEnabled || !Editable)
        {
            return;
        }

        if (!IsDropDownOpen)
        {
            IsDropDownOpen = true;
        }
    }

    private void OnTextBoxLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (!IsKeyboardFocusWithin && !IsDropDownOpen && Editable)
        {
            CommitText();
        }
    }

    private void OnClearClick(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        ClearSelection();
    }

    private void FocusInput()
    {
        if (!IsLoaded)
        {
            return;
        }

        if (Editable && _textBox is not null)
        {
            _textBox.Focus();
        }
        else
        {
            Focus();
        }
    }

    private void OpenDropDownInternal()
    {
        if (_handle is not null || !IsLoaded)
        {
            return;
        }

        _surface = ElDropDown.CreateSurface(this, "ElTimePickerDropdownSurface");
        _surface.Tag = PopperClass;
        var root = new StackPanel();
        var columns = new StackPanel { Orientation = Orientation.Horizontal };
        _columns.Clear();
        AddColumns(columns, isEnd: false);
        if (IsRange)
        {
            AddColumns(columns, isEnd: true);
        }

        root.Children.Add(columns);

        var footer = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        if (TryFindResource("ElTimePickerFooterButtonStyle") is Style footerButtonStyle)
        {
            var locale = ElLocale.For(this);
            var nowButton = new Button { Content = locale.NowText, Style = footerButtonStyle };
            nowButton.Click += OnNowClick;
            var confirmButton = new Button { Content = locale.ConfirmText, Style = footerButtonStyle, Margin = new Thickness(6, 0, 0, 0) };
            confirmButton.Click += OnConfirmClick;
            footer.Children.Add(nowButton);
            footer.Children.Add(confirmButton);
        }

        footer.SetResourceReference(FrameworkElement.MarginProperty, "ElTimePickerFooterPadding");
        root.Children.Add(footer);

        _surface.Child = root;
        _surface.Loaded += OnSurfaceLoaded;
        SyncColumns();

        var offset = ElDropDown.ReadDouble(this, "ElTimePickerDropdownOffset", 4d);
        _handle = ElDropDown.Show(this, _surface, offset);
        _handle.Closed += OnOverlayClosed;

        if (_surface.IsLoaded)
        {
            FocusDropDown();
        }
    }

    private enum TimePart
    {
        Hour,
        Minute,
        Second,
    }

    private void AddColumns(StackPanel host, bool isEnd)
    {
        foreach (var part in new[] { TimePart.Hour, TimePart.Minute, TimePart.Second })
        {
            var values = BuildColumnValues(part, isEnd);
            var listBox = CreateColumn(values, part, isEnd);
            _columns.Add(listBox);
            if (ArrowControl)
            {
                var columnHost = new StackPanel();
                if (TryFindResource("ElTimePickerFooterButtonStyle") is Style arrowStyle)
                {
                    var up = new Button { Content = "▲", Style = arrowStyle };
                    up.Click += (_, _) => StepColumn(listBox, -1);
                    var down = new Button { Content = "▼", Style = arrowStyle };
                    down.Click += (_, _) => StepColumn(listBox, 1);
                    columnHost.Children.Add(up);
                    columnHost.Children.Add(listBox);
                    columnHost.Children.Add(down);
                }
                else
                {
                    columnHost.Children.Add(listBox);
                }

                host.Children.Add(columnHost);
            }
            else
            {
                host.Children.Add(listBox);
            }
        }
    }

    private void StepColumn(ListBox listBox, int delta)
    {
        if (listBox.ItemsSource is not IList<ElSelectOption> options || options.Count == 0)
        {
            return;
        }

        var index = listBox.SelectedIndex < 0 ? 0 : listBox.SelectedIndex;
        var next = Math.Clamp(index + delta, 0, options.Count - 1);
        listBox.SelectedItem = options[next];
        listBox.ScrollIntoView(options[next]);
    }

    private List<int> BuildColumnValues(TimePart part, bool isEnd)
    {
        var max = part == TimePart.Hour ? 24 : 60;
        var baseTime = isEnd ? (EndValue ?? Value ?? TimeSpan.Zero) : (Value ?? TimeSpan.Zero);
        var result = new List<int>();
        for (var value = 0; value < max; value++)
        {
            var disabled = part switch
            {
                TimePart.Hour => DisabledHours?.Invoke(value) == true,
                TimePart.Minute => DisabledMinutes?.Invoke(value) == true,
                _ => DisabledSeconds?.Invoke(value) == true,
            };
            if (!disabled && DisabledTime is not null)
            {
                var candidate = new TimeSpan(
                    part == TimePart.Hour ? value : baseTime.Hours,
                    part == TimePart.Minute ? value : baseTime.Minutes,
                    part == TimePart.Second ? value : baseTime.Seconds);
                disabled = DisabledTime(candidate);
            }

            if (!disabled)
            {
                result.Add(value);
            }
        }

        return result;
    }

    private ListBox CreateColumn(IEnumerable<int> values, TimePart part, bool isEnd)
    {
        var listBox = new ListBox
        {
            Tag = (part, isEnd),
        };
        if (TryFindResource("ElTimePickerColumnStyle") is Style columnStyle)
        {
            listBox.Style = columnStyle;
        }

        if (TryFindResource("ElTimePickerItemStyle") is Style itemStyle)
        {
            listBox.ItemContainerStyle = itemStyle;
        }

        if (TryFindResource("ElTimePickerItemTemplate") is DataTemplate template)
        {
            listBox.ItemTemplate = template;
        }

        listBox.ItemsSource = values.Select(v => new ElSelectOption
        {
            Label = v.ToString("00"),
            Value = v,
        }).ToList();
        listBox.SelectionChanged += OnColumnSelectionChanged;
        listBox.PreviewKeyDown += OnColumnPreviewKeyDown;
        return listBox;
    }

    private void OnSurfaceLoaded(object sender, RoutedEventArgs e) => FocusDropDown();

    private void FocusDropDown() => _columns.FirstOrDefault()?.Focus();

    private void OnColumnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.Enter)
        {
            IsDropDownOpen = false;
            e.Handled = true;
        }
        else if (e.Key is Key.Escape)
        {
            IsDropDownOpen = false;
            e.Handled = true;
        }
    }

    private void OnColumnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_syncingColumns || sender is not ListBox listBox)
        {
            return;
        }

        UpdateColumnFlags();
        if (listBox.Tag is not ValueTuple<TimePart, bool> info)
        {
            return;
        }

        var value = ReadColumn(listBox);
        var currentStart = Value ?? (IsRange ? EndValue : null) ?? TimeSpan.Zero;
        var currentEnd = EndValue ?? (IsRange ? Value : null) ?? TimeSpan.Zero;
        if (info.Item2)
        {
            currentEnd = SetPart(currentEnd, info.Item1, value);
            if (Value is null)
            {
                currentStart = currentEnd;
            }
            else if (currentEnd < currentStart)
            {
                currentStart = currentEnd;
            }
        }
        else
        {
            currentStart = SetPart(currentStart, info.Item1, value);
            if (EndValue is null)
            {
                currentEnd = currentStart;
            }
            else if (currentEnd < currentStart)
            {
                currentEnd = currentStart;
            }
        }

        if (IsRange)
        {
            if (IsTimeDisabled(currentStart) || IsTimeDisabled(currentEnd))
            {
                SyncColumns();
                return;
            }

            if (Value != currentStart || EndValue != currentEnd)
            {
                SetCurrentValue(ValueProperty, currentStart);
                SetCurrentValue(EndValueProperty, currentEnd);
                ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
            }
            else
            {
                SyncColumns();
            }

            return;
        }

        if (IsTimeDisabled(currentStart))
        {
            SyncColumns();
            return;
        }

        if (Value != currentStart)
        {
            SetCurrentValue(ValueProperty, currentStart);
            ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
        }
    }

    private static TimeSpan SetPart(TimeSpan time, TimePart part, int value) => part switch
    {
        TimePart.Hour => new TimeSpan(value, time.Minutes, time.Seconds),
        TimePart.Minute => new TimeSpan(time.Hours, value, time.Seconds),
        _ => new TimeSpan(time.Hours, time.Minutes, value),
    };

    private static int ReadColumn(ListBox? listBox) =>
        listBox?.SelectedItem is ElSelectOption { Value: int value } ? value : 0;

    private void SyncColumns()
    {
        if (_columns.Count == 0)
        {
            return;
        }

        var start = Value ?? TimeSpan.Zero;
        var end = EndValue ?? start;
        _syncingColumns = true;
        try
        {
            foreach (var listBox in _columns)
            {
                if (listBox.Tag is not ValueTuple<TimePart, bool> info)
                {
                    continue;
                }

                var time = info.Item2 ? end : start;
                var value = info.Item1 switch
                {
                    TimePart.Hour => time.Hours,
                    TimePart.Minute => time.Minutes,
                    _ => time.Seconds,
                };
                SelectColumn(listBox, value);
            }
        }
        finally
        {
            _syncingColumns = false;
        }
    }

    private static void SelectColumn(ListBox listBox, int value)
    {
        if (listBox.ItemsSource is not IEnumerable<ElSelectOption> options)
        {
            return;
        }

        ElSelectOption? target = null;
        foreach (var option in options)
        {
            var selected = Equals(option.Value, value);
            option.IsSelected = selected;
            if (selected)
            {
                target = option;
            }
        }

        if (target is null)
        {
            return;
        }

        listBox.SelectedItem = target;
        listBox.ScrollIntoView(target);
    }

    private void UpdateColumnFlags()
    {
        foreach (var listBox in _columns)
        {
            if (listBox.ItemsSource is not IEnumerable<ElSelectOption> options)
            {
                continue;
            }

            var selected = listBox.SelectedItem;
            foreach (var option in options)
            {
                option.IsSelected = ReferenceEquals(option, selected);
            }
        }
    }

    private void OnNowClick(object sender, RoutedEventArgs e)
    {
        var now = ElClock.Now;
        var current = new TimeSpan(now.Hour, now.Minute, now.Second);
        if (IsTimeDisabled(current))
        {
            return;
        }

        SetCurrentValue(ValueProperty, current);
        if (IsRange)
        {
            SetCurrentValue(EndValueProperty, current);
        }

        SyncColumns();
        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
    }

    private void OnConfirmClick(object sender, RoutedEventArgs e) => IsDropDownOpen = false;

    private void CloseDropDownInternal()
    {
        var handle = _handle;
        _handle = null;
        if (handle is not null)
        {
            handle.Closed -= OnOverlayClosed;
            handle.Close();
        }

        CleanupAfterClose();
    }

    private void OnOverlayClosed(object? sender, EventArgs e)
    {
        _handle = null;
        if (IsDropDownOpen)
        {
            _suppressDropDownChange = true;
            try
            {
                SetCurrentValue(IsDropDownOpenProperty, false);
            }
            finally
            {
                _suppressDropDownChange = false;
            }
        }

        CleanupAfterClose();
    }

    private void CleanupAfterClose()
    {
        foreach (var listBox in _columns)
        {
            listBox.SelectionChanged -= OnColumnSelectionChanged;
            listBox.PreviewKeyDown -= OnColumnPreviewKeyDown;
        }

        _columns.Clear();
        if (_surface is not null)
        {
            _surface.Loaded -= OnSurfaceLoaded;
        }

        _surface = null;
        FocusInput();
    }

    private static bool IsDescendant(DependencyObject? node, DependencyObject ancestor)
    {
        while (node is not null)
        {
            if (ReferenceEquals(node, ancestor))
            {
                return true;
            }

            node = VisualTreeHelper.GetParent(node);
        }

        return false;
    }
}
