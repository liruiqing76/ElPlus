using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using ElPlus.Icons;
using Path = System.Windows.Shapes.Path;

namespace ElPlus;

/// <summary>
/// Element Plus 风格日期选择器。用法：
/// <c>&lt;el:ElDatePicker Type="Date" Value="{Binding Date}" /&gt;</c>，
/// 范围类型使用 <see cref="Value"/> + <see cref="EndValue"/>。
/// <para>
/// 对应 Element Plus 的 <c>type</c>（date / datetime / daterange / datetimerange / month / year）、
/// <c>disabled-date</c>、<c>shortcuts</c>、<c>clearable</c>、<c>editable</c>、<c>format</c>；
/// 面板由可复用的 <see cref="ElDatePanel"/> 状态机驱动（日 / 月 / 十年视图、范围选择、禁用日期），
/// 统一经 <see cref="OverlayManager"/> 显示；支持纯键盘操作与手工输入（非法文本回退到上一个有效值）。
/// 「今天」统一来自可注入的 <see cref="ElClock"/>，不在控件内直接读取系统时间。
/// </para>
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(Border))]
[TemplatePart(Name = PartTextBox, Type = typeof(TextBox))]
[TemplatePart(Name = PartClear, Type = typeof(Button))]
public partial class ElDatePicker : Control, IElFormControl
{
    /// <summary>模板根元素部件名。</summary>
    public const string PartRoot = "PART_Root";

    /// <summary>日期输入框部件名。</summary>
    public const string PartTextBox = "PART_TextBox";

    /// <summary>清除按钮部件名。</summary>
    public const string PartClear = "PART_Clear";

    private static readonly DependencyPropertyKey ValueTextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ValueText),
        typeof(string),
        typeof(ElDatePicker),
        new FrameworkPropertyMetadata(string.Empty));

    private static readonly DependencyPropertyKey HasSelectionPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasSelection),
        typeof(bool),
        typeof(ElDatePicker),
        new FrameworkPropertyMetadata(false));

    private static readonly DependencyPropertyKey EffectivePlaceholderPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(EffectivePlaceholder),
        typeof(string),
        typeof(ElDatePicker),
        new FrameworkPropertyMetadata(string.Empty));

    private readonly ElDatePanel _panel = new();
    private ElDatePanel? _secondaryPanel;
    private ListBox? _secondaryList;
    private Button? _secondaryPrev;
    private Button? _secondaryNext;
    private Button? _secondaryYear;
    private Button? _secondaryMonth;
    private UniformGrid? _secondaryWeekHeader;
    private Border? _root;
    private TextBox? _textBox;
    private Button? _clearButton;
    private OverlayHandle? _handle;
    private Border? _surface;
    private Button? _prevButton;
    private Button? _nextButton;
    private Button? _yearButton;
    private Button? _monthButton;
    private UniformGrid? _weekHeader;
    private ListBox? _cellList;
    private Button? _todayButton;
    private Button? _confirmButton;
    private StackPanel? _timePanel;
    private TextBox[]? _startTimeBoxes;
    private TextBox[]? _endTimeBoxes;
    private DateTime _activeDate;
    private bool _suppressDropDownChange;
    private bool _syncingFromPanel;
    private bool _initialCaptured;
    private DateTime? _initialValue;
    private DateTime? _initialEndValue;

    static ElDatePicker()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElDatePicker), new FrameworkPropertyMetadata(typeof(ElDatePicker)));
    }

    /// <summary>初始化日期选择器并监听加载 / 卸载事件。</summary>
    public ElDatePicker()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        SelectedDates.CollectionChanged += OnSelectedDatesChanged;
    }

    /// <summary>快捷选项集合；面板打开时在左侧渲染为可点击列表。</summary>
    public ObservableCollection<ElDateShortcut> Shortcuts { get; } = new();

    /// <summary>多选模式（<see cref="ElDatePickerMode.Dates"/> / <see cref="ElDatePickerMode.Years"/>）下已选日期集合。</summary>
    public ObservableCollection<DateTime> SelectedDates { get; } = new();

    /// <summary>扩展选择模式（dates / week / monthrange / years），默认 <see cref="ElDatePickerMode.Inherit"/>（使用 <see cref="Type"/>）。</summary>
    public static readonly DependencyProperty ModeProperty = DependencyProperty.Register(
        nameof(Mode),
        typeof(ElDatePickerMode),
        typeof(ElDatePicker),
        new FrameworkPropertyMetadata(ElDatePickerMode.Inherit, OnModeChanged));

    /// <summary>日期选择时默认填充的时间部分（开始值），默认 null。</summary>
    public static readonly DependencyProperty DefaultTimeProperty = DependencyProperty.Register(
        nameof(DefaultTime),
        typeof(TimeSpan?),
        typeof(ElDatePicker),
        new FrameworkPropertyMetadata(null));

    /// <summary>范围选择时结束日期默认填充的时间部分；null 时复用 <see cref="DefaultTime"/>，默认 null。</summary>
    public static readonly DependencyProperty EndDefaultTimeProperty = DependencyProperty.Register(
        nameof(EndDefaultTime),
        typeof(TimeSpan?),
        typeof(ElDatePicker),
        new FrameworkPropertyMetadata(null));

    /// <summary>范围类型下左右两个面板是否可独立翻页，默认 false。</summary>
    public static readonly DependencyProperty UnlinkPanelsProperty = DependencyProperty.Register(
        nameof(UnlinkPanels),
        typeof(bool),
        typeof(ElDatePicker),
        new FrameworkPropertyMetadata(false, OnUnlinkPanelsChanged));

    /// <summary>范围文本分隔符，默认 <c>" - "</c>。</summary>
    public static readonly DependencyProperty RangeSeparatorProperty = DependencyProperty.Register(
        nameof(RangeSeparator),
        typeof(string),
        typeof(ElDatePicker),
        new FrameworkPropertyMetadata(ElDateEngine.RangeSeparator, OnFormatChanged));

    /// <summary>自定义单元格模板（数据上下文为 <see cref="ElDateCell"/>），默认 null。</summary>
    public static readonly DependencyProperty CellTemplateProperty = DependencyProperty.Register(
        nameof(CellTemplate),
        typeof(DataTemplate),
        typeof(ElDatePicker),
        new FrameworkPropertyMetadata(null, OnCellTemplateChanged));

    /// <summary>选择器类型，默认 <see cref="ElDatePickerType.Date"/>。</summary>
    public static readonly DependencyProperty TypeProperty = DependencyProperty.Register(
        nameof(Type),
        typeof(ElDatePickerType),
        typeof(ElDatePicker),
        new FrameworkPropertyMetadata(ElDatePickerType.Date, OnTypeChanged));

    /// <summary>选中日期（单选值或范围起点，双向绑定默认开启），默认 null。</summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(DateTime?),
        typeof(ElDatePicker),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValueChanged));

    /// <summary>范围选择的结束日期（仅范围类型使用，双向绑定默认开启），默认 null。</summary>
    public static readonly DependencyProperty EndValueProperty = DependencyProperty.Register(
        nameof(EndValue),
        typeof(DateTime?),
        typeof(ElDatePicker),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValueChanged));

    /// <summary>占位提示文本，默认 null。</summary>
    public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.Register(
        nameof(Placeholder),
        typeof(string),
        typeof(ElDatePicker),
        new FrameworkPropertyMetadata(null));

    /// <summary>日期显示 / 解析格式；null（默认）按类型使用默认格式（yyyy-MM-dd / yyyy-MM-dd HH:mm:ss / yyyy-MM / yyyy）。</summary>
    public static readonly DependencyProperty FormatProperty = DependencyProperty.Register(
        nameof(Format),
        typeof(string),
        typeof(ElDatePicker),
        new FrameworkPropertyMetadata(null, OnFormatChanged));

    /// <summary>范围模式下开始输入框的占位提示文本，默认 null（回退到 <see cref="Placeholder"/>）。</summary>
    public static readonly DependencyProperty StartPlaceholderProperty = DependencyProperty.Register(
        nameof(StartPlaceholder),
        typeof(string),
        typeof(ElDatePicker),
        new FrameworkPropertyMetadata(null, OnFormatChanged));

    /// <summary>范围模式下结束输入框的占位提示文本，默认 null（回退到 <see cref="Placeholder"/>）。</summary>
    public static readonly DependencyProperty EndPlaceholderProperty = DependencyProperty.Register(
        nameof(EndPlaceholder),
        typeof(string),
        typeof(ElDatePicker),
        new FrameworkPropertyMetadata(null, OnFormatChanged));

    /// <summary>
    /// 绑定值格式化 / 解析格式；由于 WPF 端 <see cref="Value"/> 为 <see cref="DateTime"/>，
    /// 在 <see cref="Format"/> 未设置时作为 <see cref="ValueText"/> 的输出与手工输入解析格式，默认 null。
    /// </summary>
    public static readonly DependencyProperty ValueFormatProperty = DependencyProperty.Register(
        nameof(ValueFormat),
        typeof(string),
        typeof(ElDatePicker),
        new FrameworkPropertyMetadata(null, OnFormatChanged));

    /// <summary>日期单元格附加类名回调（参数为单元格日期，返回类名；写入 <see cref="ElDateCell.ClassName"/>），默认 null。</summary>
    public static readonly DependencyProperty CellClassNameProperty = DependencyProperty.Register(
        nameof(CellClassName),
        typeof(Func<DateTime, string>),
        typeof(ElDatePicker),
        new FrameworkPropertyMetadata(null, OnOptionChanged));

    /// <summary>下拉面板附加类名，默认 null；WPF 无 CSS 类，等价写入面板表面 <see cref="FrameworkElement.Tag"/>。</summary>
    public static readonly DependencyProperty PopperClassProperty = DependencyProperty.Register(
        nameof(PopperClass),
        typeof(string),
        typeof(ElDatePicker),
        new FrameworkPropertyMetadata(null, OnPopperClassChanged));

    /// <summary>禁用日期判定；返回 true 的日期不可选择，默认 null。</summary>
    public static readonly DependencyProperty DisabledDateProperty = DependencyProperty.Register(
        nameof(DisabledDate),
        typeof(Func<DateTime, bool>),
        typeof(ElDatePicker),
        new FrameworkPropertyMetadata(null, OnOptionChanged));

    /// <summary>一周起始日，默认周一（与 Element Plus 一致）。</summary>
    public static readonly DependencyProperty FirstDayOfWeekProperty = DependencyProperty.Register(
        nameof(FirstDayOfWeek),
        typeof(DayOfWeek),
        typeof(ElDatePicker),
        new FrameworkPropertyMetadata(DayOfWeek.Monday, OnOptionChanged));

    /// <summary>是否允许手工输入，默认 true；false 时输入框只读、只能通过面板选择。</summary>
    public static readonly DependencyProperty EditableProperty = DependencyProperty.Register(
        nameof(Editable),
        typeof(bool),
        typeof(ElDatePicker),
        new FrameworkPropertyMetadata(true));

    /// <summary>是否可清空，默认 false。</summary>
    public static readonly DependencyProperty ClearableProperty = DependencyProperty.Register(
        nameof(Clearable),
        typeof(bool),
        typeof(ElDatePicker),
        new FrameworkPropertyMetadata(false));

    /// <summary>下拉面板是否打开（双向绑定默认开启），默认 false。</summary>
    public static readonly DependencyProperty IsDropDownOpenProperty = DependencyProperty.Register(
        nameof(IsDropDownOpen),
        typeof(bool),
        typeof(ElDatePicker),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnDropDownOpenChanged));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElDatePicker));

    /// <summary>当前显示的文本（只读），未选中时为空字符串。</summary>
    public static readonly DependencyProperty ValueTextProperty = ValueTextPropertyKey.DependencyProperty;

    /// <summary>当前是否存在选中值（只读）。</summary>
    public static readonly DependencyProperty HasSelectionProperty = HasSelectionPropertyKey.DependencyProperty;

    /// <summary>当前生效的占位文本（范围模式下由开始 / 结束占位文本与分隔符组合，只读）。</summary>
    public static readonly DependencyProperty EffectivePlaceholderProperty = EffectivePlaceholderPropertyKey.DependencyProperty;

    /// <summary>选择器类型，默认 <see cref="ElDatePickerType.Date"/>。</summary>
    public ElDatePickerType Type
    {
        get => (ElDatePickerType)GetValue(TypeProperty);
        set => SetValue(TypeProperty, value);
    }

    /// <summary>选中日期（单选值或范围起点），默认 null。</summary>
    public DateTime? Value
    {
        get => (DateTime?)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>范围结束日期，默认 null。</summary>
    public DateTime? EndValue
    {
        get => (DateTime?)GetValue(EndValueProperty);
        set => SetValue(EndValueProperty, value);
    }

    /// <summary>占位提示文本，默认 null。</summary>
    public string? Placeholder
    {
        get => (string?)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    /// <summary>日期显示 / 解析格式，默认 null（按类型取默认格式）。</summary>
    public string? Format
    {
        get => (string?)GetValue(FormatProperty);
        set => SetValue(FormatProperty, value);
    }

    /// <summary>范围模式下开始输入框的占位提示文本，默认 null。</summary>
    public string? StartPlaceholder
    {
        get => (string?)GetValue(StartPlaceholderProperty);
        set => SetValue(StartPlaceholderProperty, value);
    }

    /// <summary>范围模式下结束输入框的占位提示文本，默认 null。</summary>
    public string? EndPlaceholder
    {
        get => (string?)GetValue(EndPlaceholderProperty);
        set => SetValue(EndPlaceholderProperty, value);
    }

    /// <summary>绑定值格式化 / 解析格式，默认 null（<see cref="Format"/> 未设置时作为显示与解析格式）。</summary>
    public string? ValueFormat
    {
        get => (string?)GetValue(ValueFormatProperty);
        set => SetValue(ValueFormatProperty, value);
    }

    /// <summary>日期单元格附加类名回调，默认 null。</summary>
    public Func<DateTime, string>? CellClassName
    {
        get => (Func<DateTime, string>?)GetValue(CellClassNameProperty);
        set => SetValue(CellClassNameProperty, value);
    }

    /// <summary>下拉面板附加类名，默认 null。</summary>
    public string? PopperClass
    {
        get => (string?)GetValue(PopperClassProperty);
        set => SetValue(PopperClassProperty, value);
    }

    /// <summary>当前生效的占位文本（只读）。</summary>
    public string EffectivePlaceholder => (string?)GetValue(EffectivePlaceholderProperty) ?? string.Empty;

    private string? EffectiveFormat => !string.IsNullOrEmpty(Format) ? Format : ValueFormat;

    /// <summary>禁用日期判定，默认 null。</summary>
    public Func<DateTime, bool>? DisabledDate
    {
        get => (Func<DateTime, bool>?)GetValue(DisabledDateProperty);
        set => SetValue(DisabledDateProperty, value);
    }

    /// <summary>一周起始日，默认周一。</summary>
    public DayOfWeek FirstDayOfWeek
    {
        get => (DayOfWeek)GetValue(FirstDayOfWeekProperty);
        set => SetValue(FirstDayOfWeekProperty, value);
    }

    /// <summary>扩展选择模式，默认 <see cref="ElDatePickerMode.Inherit"/>。</summary>
    public ElDatePickerMode Mode
    {
        get => (ElDatePickerMode)GetValue(ModeProperty);
        set => SetValue(ModeProperty, value);
    }

    /// <summary>日期选择时默认填充的时间部分（开始值），默认 null。</summary>
    public TimeSpan? DefaultTime
    {
        get => (TimeSpan?)GetValue(DefaultTimeProperty);
        set => SetValue(DefaultTimeProperty, value);
    }

    /// <summary>范围选择时结束日期默认填充的时间部分，默认 null。</summary>
    public TimeSpan? EndDefaultTime
    {
        get => (TimeSpan?)GetValue(EndDefaultTimeProperty);
        set => SetValue(EndDefaultTimeProperty, value);
    }

    /// <summary>范围类型下左右两个面板是否可独立翻页，默认 false。</summary>
    public bool UnlinkPanels
    {
        get => (bool)GetValue(UnlinkPanelsProperty);
        set => SetValue(UnlinkPanelsProperty, value);
    }

    /// <summary>范围文本分隔符，默认 <c>" - "</c>。</summary>
    public string RangeSeparator
    {
        get => (string?)GetValue(RangeSeparatorProperty) ?? ElDateEngine.RangeSeparator;
        set => SetValue(RangeSeparatorProperty, value);
    }

    /// <summary>自定义单元格模板，默认 null。</summary>
    public DataTemplate? CellTemplate
    {
        get => (DataTemplate?)GetValue(CellTemplateProperty);
        set => SetValue(CellTemplateProperty, value);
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
    public string ValueText => (string?)GetValue(ValueTextProperty) ?? string.Empty;

    /// <summary>当前是否存在选中值（只读）。</summary>
    public bool HasSelection => (bool)GetValue(HasSelectionProperty);

    /// <summary>是否为范围类型（只读）。</summary>
    public bool IsRange => ElDateEngine.IsRange(Type) || Mode == ElDatePickerMode.MonthRange;

    private bool IsDatesMode => Mode == ElDatePickerMode.Dates;

    private bool IsWeekMode => Mode == ElDatePickerMode.Week;

    private bool IsMonthRangeMode => Mode == ElDatePickerMode.MonthRange;

    private bool IsYearsMode => Mode == ElDatePickerMode.Years;

    private bool IsMultipleMode => IsDatesMode || IsYearsMode;

    private bool UsesExtendedPanel => IsMultipleMode || IsWeekMode || IsMonthRangeMode;

    private string Separator => string.IsNullOrEmpty(RangeSeparator) ? ElDateEngine.RangeSeparator : RangeSeparator;

    /// <summary>选中值发生变化时触发。</summary>
    public event EventHandler? ValueChanged;

    /// <inheritdoc />
    protected override System.Windows.Automation.Peers.AutomationPeer OnCreateAutomationPeer() =>
        new ElDatePickerAutomationPeer(this);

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
                }

                if (IsDropDownOpen)
                {
                    IsDropDownOpen = false;
                }
                else if (!Editable)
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
    object? IElFormControl.GetFormValue()
    {
        if (IsMultipleMode)
        {
            return SelectedDates.ToArray();
        }

        if (IsWeekMode)
        {
            return Value;
        }

        if (!IsRange)
        {
            return Value;
        }

        if (Value is null)
        {
            return null;
        }

        return new DateTime?[] { Value, EndValue };
    }

    /// <inheritdoc />
    void IElFormControl.ResetFormValue()
    {
        CaptureInitial();
        Value = _initialValue;
        EndValue = _initialEndValue;
    }

    /// <summary>清除选中值（单选清空 <see cref="Value"/>，范围同时清空 <see cref="EndValue"/>）并触发校验变化。</summary>
    public void ClearSelection()
    {
        if (IsMultipleMode && SelectedDates.Count > 0)
        {
            SelectedDates.Clear();
        }

        SetCurrentValue(ValueProperty, null);
        if (IsRange || IsWeekMode)
        {
            SetCurrentValue(EndValueProperty, null);
        }

        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
        FocusInput();
    }

}
