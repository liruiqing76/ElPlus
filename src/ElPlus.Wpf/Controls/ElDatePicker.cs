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
public class ElDatePicker : Control, IElFormControl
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

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        CaptureInitial();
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

    private void CaptureInitial()
    {
        if (_initialCaptured)
        {
            return;
        }

        _initialValue = Value;
        _initialEndValue = EndValue;
        _initialCaptured = true;
    }

    private static void OnTypeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (ElDatePicker)d;
        picker._panel.Type = picker.IsMonthRangeMode ? ElDatePickerType.DateRange : picker.Type;
        picker.UpdateSelectionVisuals();
        if (picker._cellList is not null)
        {
            picker._panel.View = picker.ResolvePanelView();
            picker.RebuildPanel();
        }
    }

    private static void OnModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (ElDatePicker)d;
        picker.UpdateSelectionVisuals();
        if (picker.IsDropDownOpen && picker._handle is not null)
        {
            picker.CloseDropDownInternal();
            picker.OpenDropDownInternal();
            return;
        }

        if (picker._cellList is not null)
        {
            picker._panel.View = picker.ResolvePanelView();
            picker.RebuildPanel();
        }
    }

    private static void OnUnlinkPanelsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (ElDatePicker)d;
        if (picker.IsDropDownOpen && picker._handle is not null)
        {
            picker.CloseDropDownInternal();
            picker.OpenDropDownInternal();
        }
    }

    private static void OnCellTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (ElDatePicker)d;
        if (picker._cellList is not null)
        {
            picker.RebuildPanel();
        }
    }

    private void OnSelectedDatesChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        if (_suppressCollectionChange)
        {
            return;
        }

        UpdateSelectionVisuals();
        if (_cellList is not null)
        {
            RebuildPanel();
        }

        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
        ValueChanged?.Invoke(this, EventArgs.Empty);
    }

    private ElDatePanelView ResolvePanelView()
    {
        if (IsMonthRangeMode)
        {
            return ElDatePanelView.Month;
        }

        if (IsYearsMode)
        {
            return ElDatePanelView.Year;
        }

        if (IsDatesMode || IsWeekMode)
        {
            return ElDatePanelView.Date;
        }

        return Type switch
        {
            ElDatePickerType.Month => ElDatePanelView.Month,
            ElDatePickerType.Year => ElDatePanelView.Year,
            _ => ElDatePanelView.Date,
        };
    }

    private void ConfigurePanel(ElDatePanel panel)
    {
        panel.Type = IsMonthRangeMode ? ElDatePickerType.DateRange : Type;
        panel.Today = ElClock.Today;
        panel.DisabledDate = DisabledDate;
        panel.FirstDayOfWeek = FirstDayOfWeek;
        panel.SetSelection(Value, IsRange || IsWeekMode ? EndValue : null);
        panel.View = ResolvePanelView();
    }

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (ElDatePicker)d;
        picker.UpdateSelectionVisuals();
        if (!picker._syncingFromPanel)
        {
            picker._panel.SetSelection(picker.Value, picker.EndValue);
            if (picker._cellList is not null)
            {
                picker._activeDate = picker.Value?.Date ?? ElClock.Today;
                picker.RebuildPanel();
            }
        }

        picker.ValueChanged?.Invoke(picker, EventArgs.Empty);
    }

    private static void OnFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElDatePicker)d).UpdateSelectionVisuals();

    private static void OnPopperClassChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (ElDatePicker)d;
        if (picker._surface is not null)
        {
            picker._surface.Tag = picker.PopperClass;
        }
    }

    private static void OnOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (ElDatePicker)d;
        picker._panel.DisabledDate = picker.DisabledDate;
        picker._panel.FirstDayOfWeek = picker.FirstDayOfWeek;
        if (picker._secondaryPanel is not null)
        {
            picker._secondaryPanel.DisabledDate = picker.DisabledDate;
            picker._secondaryPanel.FirstDayOfWeek = picker.FirstDayOfWeek;
        }

        if (picker._cellList is not null)
        {
            picker.RebuildPanel();
        }
    }

    private static void OnDropDownOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (ElDatePicker)d;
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
        UpdateEffectivePlaceholder();
        var text = BuildValueText();
        if (!string.Equals(ValueText, text, StringComparison.Ordinal))
        {
            SetValue(ValueTextPropertyKey, text);
        }

        var has = Value is not null || (IsMultipleMode && SelectedDates.Count > 0);
        if (!Equals(HasSelection, has))
        {
            SetValue(HasSelectionPropertyKey, has);
        }

        if (_textBox is not null && !string.Equals(_textBox.Text, text, StringComparison.Ordinal))
        {
            _textBox.Text = text;
        }
    }

    private void UpdateEffectivePlaceholder()
    {
        string text;
        if (!IsRange)
        {
            text = Placeholder ?? string.Empty;
        }
        else if (StartPlaceholder is null && EndPlaceholder is null)
        {
            text = Placeholder ?? string.Empty;
        }
        else
        {
            text = (StartPlaceholder ?? Placeholder ?? string.Empty)
                   + Separator
                   + (EndPlaceholder ?? Placeholder ?? string.Empty);
        }

        if (!string.Equals(EffectivePlaceholder, text, StringComparison.Ordinal))
        {
            SetValue(EffectivePlaceholderPropertyKey, text);
        }
    }

    private string BuildValueText()
    {
        var format = EffectiveFormat;
        if (IsMultipleMode)
        {
            return string.Join(Separator, SelectedDates.OrderBy(d => d).Select(FormatMultipleItem));
        }

        if (Value is null)
        {
            return string.Empty;
        }

        if (IsWeekMode)
        {
            if (!string.IsNullOrWhiteSpace(format))
            {
                return Value.Value.ToString(format, CultureInfo.InvariantCulture);
            }

            var week = ISOWeek.GetWeekOfYear(Value.Value);
            var isoYear = ISOWeek.GetYear(Value.Value);
            return ElLocale.For(this).DateWeek(isoYear, week);
        }

        if (IsMonthRangeMode)
        {
            var startText = ElDateEngine.Format(Value.Value, ElDatePickerType.Month, format);
            return EndValue is null ? startText : startText + Separator + ElDateEngine.Format(EndValue.Value, ElDatePickerType.Month, format);
        }

        if (IsRange)
        {
            var start = ElDateEngine.Format(Value.Value, Type, format);
            return EndValue is null ? start : start + Separator + ElDateEngine.Format(EndValue.Value, Type, format);
        }

        return ElDateEngine.Format(Value.Value, Type, format);
    }

    private string FormatMultipleItem(DateTime value) =>
        IsYearsMode
            ? value.Year.ToString(CultureInfo.InvariantCulture)
            : value.ToString(EffectiveFormat ?? "yyyy-MM-dd", CultureInfo.InvariantCulture);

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

        if (IsMultipleMode)
        {
            var parts = raw.Split(new[] { Separator, ",", "，" }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var parsedDates = new List<DateTime>();
            foreach (var part in parts)
            {
                if (IsYearsMode)
                {
                    if (!int.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture, out var year) || year is < 1 or > 9999)
                    {
                        RestoreText();
                        return;
                    }

                    parsedDates.Add(new DateTime(year, 1, 1));
                }
                else if (ElDateEngine.TryParse(part, ElDatePickerType.Date, EffectiveFormat, out var date))
                {
                    parsedDates.Add(date.Date);
                }
                else
                {
                    RestoreText();
                    return;
                }
            }

            _suppressCollectionChange = true;
            try
            {
                SelectedDates.Clear();
                foreach (var date in parsedDates.Distinct().OrderBy(d => d))
                {
                    SelectedDates.Add(date);
                }
            }
            finally
            {
                _suppressCollectionChange = false;
            }

            SetCurrentValue(ValueProperty, parsedDates.Count > 0 ? parsedDates.Min() : null);
            UpdateSelectionVisuals();
            ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
            return;
        }

        if (IsWeekMode)
        {
            if (ElDateEngine.TryParse(raw, ElDatePickerType.Date, EffectiveFormat, out var weekDate))
            {
                SelectWeek(weekDate, close: false);
            }
            else
            {
                RestoreText();
            }

            return;
        }

        if (IsMonthRangeMode)
        {
            var split = raw.Contains(Separator, StringComparison.Ordinal) ? Separator : "-";
            var monthParts = raw.Split(split, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (monthParts.Length == 2
                && ElDateEngine.TryParse(monthParts[0], ElDatePickerType.Month, EffectiveFormat, out var startMonth)
                && ElDateEngine.TryParse(monthParts[1], ElDatePickerType.Month, EffectiveFormat, out var endMonth))
            {
                var (s, e) = ElDateEngine.NormalizeRange(startMonth, endMonth);
                ApplyValue(s, e, close: false);
            }
            else
            {
                RestoreText();
            }

            return;
        }

        if (IsRange)
        {
            if (TryParseRangeWithSeparator(raw, out var start, out var end))
            {
                ApplyValue(start, end, close: false);
            }
            else
            {
                RestoreText();
            }

            return;
        }

        if (ElDateEngine.TryParse(raw, Type, EffectiveFormat, out var parsed))
        {
            ApplyValue(parsed, null, close: false);
        }
        else
        {
            RestoreText();
        }
    }

    private bool TryParseRangeWithSeparator(string raw, out DateTime start, out DateTime end)
    {
        var separator = string.IsNullOrEmpty(RangeSeparator) ? ElDateEngine.RangeSeparator : RangeSeparator;
        if (!string.Equals(separator, ElDateEngine.RangeSeparator, StringComparison.Ordinal))
        {
            var parts = raw.Split(separator, StringSplitOptions.TrimEntries);
            if (parts.Length == 2
                && ElDateEngine.TryParse(parts[0], Type, EffectiveFormat, out start)
                && ElDateEngine.TryParse(parts[1], Type, EffectiveFormat, out end))
            {
                (start, end) = ElDateEngine.NormalizeRange(start, end);
                return true;
            }

            start = default;
            end = default;
            return false;
        }

        return ElDateEngine.TryParseRange(raw, Type, EffectiveFormat, out start, out end);
    }

    private bool _suppressCollectionChange;

    private void ApplyValue(DateTime? value, DateTime? endValue, bool close)
    {
        _syncingFromPanel = true;
        try
        {
            if (Value != value)
            {
                SetCurrentValue(ValueProperty, value);
            }

            if ((IsRange || IsWeekMode) && EndValue != endValue)
            {
                SetCurrentValue(EndValueProperty, endValue);
            }
            else if (!IsRange && !IsWeekMode && EndValue is not null)
            {
                SetCurrentValue(EndValueProperty, null);
            }
        }
        finally
        {
            _syncingFromPanel = false;
        }

        _panel.SetSelection(Value, EndValue);
        _secondaryPanel?.SetSelection(Value, EndValue);
        UpdateSelectionVisuals();
        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
        if (close)
        {
            IsDropDownOpen = false;
        }
        else if (_cellList is not null)
        {
            _activeDate = Value?.Date ?? _activeDate;
            RebuildPanel();
        }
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

        var today = ElClock.Today;
        ConfigurePanel(_panel);
        if (Value is null && EndValue is null)
        {
            _panel.ViewDate = today;
        }

        _activeDate = Value?.Date ?? today;

        _surface = ElDropDown.CreateSurface(this, "ElDatePickerDropdownSurface");
        _surface.Tag = PopperClass;
        var root = new Grid();
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var column = 0;
        if (Shortcuts.Count > 0)
        {
            var shortcutsPanel = CreateShortcutsPanel();
            Grid.SetColumn(shortcutsPanel, column++);
            root.Children.Add(shortcutsPanel);
        }

        var main = new StackPanel();
        main.Children.Add(CreateHeader());
        _weekHeader = CreateWeekHeader();
        main.Children.Add(_weekHeader);

        var useDual = UnlinkPanels && (IsRange || IsWeekMode) && ResolvePanelView() != ElDatePanelView.Year;
        if (useDual)
        {
            var panelsHost = new StackPanel { Orientation = Orientation.Horizontal };
            _cellList = CreateCellList();
            panelsHost.Children.Add(_cellList);
            _secondaryPanel = new ElDatePanel();
            ConfigurePanel(_secondaryPanel);
            _secondaryPanel.Type = IsMonthRangeMode ? ElDatePickerType.DateRange : Type;
            _secondaryPanel.View = ResolvePanelView();
            _secondaryPanel.ViewDate = IsMonthRangeMode
                ? _panel.ViewDate.AddYears(1)
                : _panel.ViewDate.AddMonths(1);
            _secondaryList = CreateCellList(isSecondary: true);
            panelsHost.Children.Add(CreateSecondaryColumn());
            main.Children.Add(panelsHost);
        }
        else
        {
            _cellList = CreateCellList();
            main.Children.Add(_cellList);
        }

        _timePanel = CreateTimePanel();
        main.Children.Add(_timePanel);
        main.Children.Add(CreateFooter());
        Grid.SetColumn(main, column);
        root.Children.Add(main);

        _surface.Child = root;
        _surface.Loaded += OnSurfaceLoaded;

        RebuildPanel();

        var offset = ElDropDown.ReadDouble(this, "ElDatePickerDropdownOffset", 4d);
        _handle = ElDropDown.Show(this, _surface, offset, matchTargetWidth: false);
        _handle.Closed += OnOverlayClosed;

        if (_surface.IsLoaded)
        {
            FocusPanel();
        }
    }

    private Border CreateShortcutsPanel()
    {
        var panel = new Border();
        if (TryFindResource("ElDatePickerShortcutPanelStyle") is Style panelStyle)
        {
            panel.Style = panelStyle;
        }

        var stack = new StackPanel();
        foreach (var shortcut in Shortcuts)
        {
            var button = new Button { Content = shortcut.Label, Tag = shortcut };
            if (TryFindResource("ElDatePickerShortcutButtonStyle") is Style buttonStyle)
            {
                button.Style = buttonStyle;
            }

            button.Click += OnShortcutClick;
            stack.Children.Add(button);
        }

        panel.Child = stack;
        return panel;
    }

    private Grid CreateHeader()
    {
        var header = new Grid();
        header.SetResourceReference(FrameworkElement.HeightProperty, "ElDatePickerHeaderHeight");
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        _prevButton = new Button { Content = CreateIcon(ElIcons.ArrowLeft, "ElBrushTextRegular") };
        if (TryFindResource("ElDatePickerNavButtonStyle") is Style navStyle)
        {
            _prevButton.Style = navStyle;
        }

        _prevButton.Click += OnPrevClick;
        Grid.SetColumn(_prevButton, 0);
        header.Children.Add(_prevButton);

        var center = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _yearButton = new Button();
        if (TryFindResource("ElDatePickerHeaderButtonStyle") is Style headerStyle)
        {
            _yearButton.Style = headerStyle;
        }

        _yearButton.Click += OnYearClick;
        _monthButton = new Button();
        if (TryFindResource("ElDatePickerHeaderButtonStyle") is Style headerStyle2)
        {
            _monthButton.Style = headerStyle2;
        }

        _monthButton.Click += OnMonthClick;
        _monthButton.SetResourceReference(FrameworkElement.MarginProperty, "ElDatePickerHeaderGap");
        center.Children.Add(_yearButton);
        center.Children.Add(_monthButton);
        Grid.SetColumn(center, 1);
        header.Children.Add(center);

        _nextButton = new Button { Content = CreateIcon(ElIcons.ArrowRight, "ElBrushTextRegular") };
        if (TryFindResource("ElDatePickerNavButtonStyle") is Style navStyle2)
        {
            _nextButton.Style = navStyle2;
        }

        _nextButton.Click += OnNextClick;
        Grid.SetColumn(_nextButton, 2);
        header.Children.Add(_nextButton);
        return header;
    }

    private UniformGrid CreateWeekHeader()
    {
        var grid = new UniformGrid { Columns = 7, Rows = 1 };
        grid.SetResourceReference(FrameworkElement.HeightProperty, "ElDatePickerWeekHeight");
        var labels = ElLocale.For(this).WeekDayNames;
        for (var i = 0; i < 7; i++)
        {
            var text = new TextBlock
            {
                Text = labels[((int)FirstDayOfWeek + i) % 7],
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            };
            text.SetResourceReference(TextBlock.FontSizeProperty, "ElDatePickerWeekFontSize");
            text.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextSecondary");
            grid.Children.Add(text);
        }

        return grid;
    }

    private ListBox CreateCellList(bool isSecondary = false)
    {
        var listBox = new ListBox();
        if (TryFindResource("ElDatePickerCellListStyle") is Style listStyle)
        {
            listBox.Style = listStyle;
        }

        if (TryFindResource("ElDatePickerCellItemStyle") is Style itemStyle)
        {
            listBox.ItemContainerStyle = itemStyle;
        }

        var template = CellTemplate ?? TryFindResource("ElDatePickerCellTemplate") as DataTemplate;
        if (template is not null)
        {
            listBox.ItemTemplate = template;
        }

        if (isSecondary)
        {
            listBox.PreviewMouseLeftButtonUp += OnSecondaryCellMouseLeftButtonUp;
        }
        else
        {
            listBox.PreviewMouseLeftButtonUp += OnCellMouseLeftButtonUp;
            listBox.PreviewKeyDown += OnCellPreviewKeyDown;
        }

        listBox.SetResourceReference(
            FrameworkElement.WidthProperty,
            IsRange && !UnlinkPanels ? "ElDatePickerPanelWidthRange" : "ElDatePickerPanelWidth");
        return listBox;
    }

    private StackPanel CreateSecondaryColumn()
    {
        var column = new StackPanel();
        var header = new Grid();
        header.SetResourceReference(FrameworkElement.HeightProperty, "ElDatePickerHeaderHeight");
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        _secondaryPrev = new Button { Content = CreateIcon(ElIcons.ArrowLeft, "ElBrushTextRegular") };
        if (TryFindResource("ElDatePickerNavButtonStyle") is Style navStyle)
        {
            _secondaryPrev.Style = navStyle;
        }

        _secondaryPrev.Click += OnSecondaryPrevClick;
        Grid.SetColumn(_secondaryPrev, 0);
        header.Children.Add(_secondaryPrev);

        var center = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _secondaryYear = new Button();
        if (TryFindResource("ElDatePickerHeaderButtonStyle") is Style headerStyle)
        {
            _secondaryYear.Style = headerStyle;
        }

        _secondaryYear.Click += OnSecondaryYearClick;
        _secondaryMonth = new Button();
        if (TryFindResource("ElDatePickerHeaderButtonStyle") is Style headerStyle2)
        {
            _secondaryMonth.Style = headerStyle2;
        }

        _secondaryMonth.SetResourceReference(FrameworkElement.MarginProperty, "ElDatePickerHeaderGap");
        center.Children.Add(_secondaryYear);
        center.Children.Add(_secondaryMonth);
        Grid.SetColumn(center, 1);
        header.Children.Add(center);

        _secondaryNext = new Button { Content = CreateIcon(ElIcons.ArrowRight, "ElBrushTextRegular") };
        if (TryFindResource("ElDatePickerNavButtonStyle") is Style navStyle2)
        {
            _secondaryNext.Style = navStyle2;
        }

        _secondaryNext.Click += OnSecondaryNextClick;
        Grid.SetColumn(_secondaryNext, 2);
        header.Children.Add(_secondaryNext);

        column.Children.Add(header);
        _secondaryWeekHeader = CreateWeekHeader();
        column.Children.Add(_secondaryWeekHeader);
        if (_secondaryList is not null)
        {
            column.Children.Add(_secondaryList);
        }

        return column;
    }

    private void OnSecondaryPrevClick(object sender, RoutedEventArgs e)
    {
        if (_secondaryPanel is null)
        {
            return;
        }

        _secondaryPanel.Navigate(-1);
        RebuildPanel();
    }

    private void OnSecondaryNextClick(object sender, RoutedEventArgs e)
    {
        if (_secondaryPanel is null)
        {
            return;
        }

        _secondaryPanel.Navigate(1);
        RebuildPanel();
    }

    private void OnSecondaryYearClick(object sender, RoutedEventArgs e)
    {
        if (_secondaryPanel is null || _secondaryPanel.View != ElDatePanelView.Date)
        {
            return;
        }

        _secondaryPanel.View = ElDatePanelView.Year;
        RebuildPanel();
    }

    private void OnSecondaryCellMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        var cell = FindCell(e.OriginalSource as DependencyObject);
        if (cell is not null)
        {
            SelectCell(cell, _secondaryPanel);
            e.Handled = true;
        }
    }

    private StackPanel CreateTimePanel()
    {
        var panel = new StackPanel();
        panel.SetResourceReference(FrameworkElement.MarginProperty, "ElDatePickerTimeSectionMargin");
        var locale = ElLocale.For(this);
        _startTimeBoxes = CreateTimeRow(panel, IsRange ? locale.DateStartLabel : locale.DateTimeLabel, isEnd: false);
        if (IsRange)
        {
            _endTimeBoxes = CreateTimeRow(panel, locale.DateEndLabel, isEnd: true);
        }

        return panel;
    }

    private TextBox[] CreateTimeRow(StackPanel parent, string label, bool isEnd)
    {
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
        };
        row.SetResourceReference(FrameworkElement.MarginProperty, "ElDatePickerTimeRowMargin");
        var labelBlock = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center };
        labelBlock.SetResourceReference(TextBlock.FontSizeProperty, "ElDatePickerFooterFontSize");
        labelBlock.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextSecondary");
        labelBlock.SetResourceReference(FrameworkElement.MarginProperty, "ElDatePickerTimeLabelMargin");
        row.Children.Add(labelBlock);

        var boxes = new TextBox[3];
        for (var i = 0; i < 3; i++)
        {
            var box = new TextBox
            {
                MaxLength = 2,
                TextAlignment = TextAlignment.Center,
                Tag = new TimeBoxTag(isEnd, i),
            };
            if (TryFindResource("ElDatePickerTimeInputStyle") is Style style)
            {
                box.Style = style;
            }

            if (i > 0)
            {
                box.SetResourceReference(FrameworkElement.MarginProperty, "ElDatePickerTimeInputGap");
            }

            box.PreviewKeyDown += OnTimeBoxPreviewKeyDown;
            box.LostKeyboardFocus += OnTimeBoxLostFocus;
            row.Children.Add(box);
            boxes[i] = box;
        }

        parent.Children.Add(row);
        return boxes;
    }

    private StackPanel CreateFooter()
    {
        var footer = new Grid();
        footer.SetResourceReference(FrameworkElement.MarginProperty, "ElDatePickerFooterPadding");
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        _todayButton = new Button { Content = ElLocale.For(this).TodayText };
        if (TryFindResource("ElDatePickerFooterButtonStyle") is Style footerStyle)
        {
            _todayButton.Style = footerStyle;
        }

        _todayButton.Click += OnTodayClick;
        Grid.SetColumn(_todayButton, 0);
        footer.Children.Add(_todayButton);

        _confirmButton = new Button { Content = ElLocale.For(this).ConfirmText };
        if (TryFindResource("ElDatePickerFooterButtonStyle") is Style footerStyle2)
        {
            _confirmButton.Style = footerStyle2;
        }

        _confirmButton.Click += OnConfirmClick;
        Grid.SetColumn(_confirmButton, 2);
        footer.Children.Add(_confirmButton);

        var host = new StackPanel();
        host.Children.Add(footer);
        return host;
    }

    private Path CreateIcon(Geometry geometry, string fillToken)
    {
        var path = new Path
        {
            Data = geometry,
            Stretch = Stretch.Uniform,
        };
        path.SetResourceReference(FrameworkElement.WidthProperty, "ElDatePickerIconSize");
        path.SetResourceReference(FrameworkElement.HeightProperty, "ElDatePickerIconSize");
        path.SetResourceReference(Shape.FillProperty, fillToken);
        return path;
    }

    private void RebuildPanel()
    {
        if (_cellList is null)
        {
            return;
        }

        if (_yearButton is not null)
        {
            _yearButton.Content = _panel.YearText;
        }

        if (_monthButton is not null)
        {
            _monthButton.Content = _panel.MonthText;
            _monthButton.Visibility = _panel.View == ElDatePanelView.Date ? Visibility.Visible : Visibility.Collapsed;
        }

        if (_weekHeader is not null)
        {
            _weekHeader.Visibility = _panel.View == ElDatePanelView.Date ? Visibility.Visible : Visibility.Collapsed;
        }

        var columns = _panel.View switch
        {
            ElDatePanelView.Month => 3,
            ElDatePanelView.Year => 5,
            _ => 7,
        };
        var factory = new FrameworkElementFactory(typeof(UniformGrid));
        factory.SetValue(UniformGrid.ColumnsProperty, columns);
        _cellList.ItemsPanel = new ItemsPanelTemplate(factory);

        var cells = BuildCellsFor(_panel);
        _cellList.ItemsSource = cells;
        _cellList.ItemTemplate = CellTemplate ?? TryFindResource("ElDatePickerCellTemplate") as DataTemplate;
        var active = cells.FirstOrDefault(c => c.Date.Date == _activeDate.Date && c.View == _panel.View)
                     ?? cells.FirstOrDefault(c => c.IsCurrent)
                     ?? cells.FirstOrDefault();
        if (active is not null)
        {
            _activeDate = active.Date;
            _cellList.SelectedItem = active;
            _cellList.ScrollIntoView(active);
        }

        RebuildSecondaryPanel();

        if (_timePanel is not null)
        {
            _timePanel.Visibility = _panel.HasTime ? Visibility.Visible : Visibility.Collapsed;
        }

        if (_confirmButton is not null)
        {
            _confirmButton.Visibility = _panel.HasTime ? Visibility.Visible : Visibility.Collapsed;
        }

        SyncTimeBoxes();
    }

    private void RebuildSecondaryPanel()
    {
        if (_secondaryPanel is null || _secondaryList is null)
        {
            return;
        }

        if (_secondaryYear is not null)
        {
            _secondaryYear.Content = _secondaryPanel.YearText;
        }

        if (_secondaryMonth is not null)
        {
            _secondaryMonth.Content = _secondaryPanel.MonthText;
            _secondaryMonth.Visibility = _secondaryPanel.View == ElDatePanelView.Date ? Visibility.Visible : Visibility.Collapsed;
        }

        if (_secondaryWeekHeader is not null)
        {
            _secondaryWeekHeader.Visibility = _secondaryPanel.View == ElDatePanelView.Date ? Visibility.Visible : Visibility.Collapsed;
        }

        var columns = _secondaryPanel.View switch
        {
            ElDatePanelView.Month => 3,
            ElDatePanelView.Year => 5,
            _ => 7,
        };
        var factory = new FrameworkElementFactory(typeof(UniformGrid));
        factory.SetValue(UniformGrid.ColumnsProperty, columns);
        _secondaryList.ItemsPanel = new ItemsPanelTemplate(factory);
        _secondaryList.ItemTemplate = CellTemplate ?? TryFindResource("ElDatePickerCellTemplate") as DataTemplate;
        _secondaryList.ItemsSource = BuildCellsFor(_secondaryPanel);
    }

    private IReadOnlyList<ElDateCell> BuildCellsFor(ElDatePanel panel)
    {
        var cells = panel.BuildCells();
        if (!UsesExtendedPanel)
        {
            return cells;
        }

        var result = new List<ElDateCell>(cells.Count);
        foreach (var cell in cells)
        {
            var isSelected = cell.IsSelected;
            var isStart = cell.IsRangeStart;
            var isEnd = cell.IsRangeEnd;
            var isInRange = cell.IsInRange;
            if (IsDatesMode)
            {
                isSelected = SelectedDates.Any(d => d.Date == cell.Date.Date);
            }
            else if (IsYearsMode)
            {
                isSelected = SelectedDates.Any(d => d.Year == cell.Date.Year);
            }
            else if (IsWeekMode)
            {
                if (Value is not null && EndValue is not null)
                {
                    var start = Value.Value.Date;
                    var end = EndValue.Value.Date;
                    isStart = cell.Date.Date == start;
                    isEnd = cell.Date.Date == end;
                    isInRange = cell.Date.Date > start && cell.Date.Date < end;
                    isSelected = isStart || isEnd;
                }
                else
                {
                    isSelected = Value is not null && cell.Date.Date == Value.Value.Date;
                    isInRange = false;
                    isStart = false;
                    isEnd = false;
                }
            }
            else if (IsMonthRangeMode)
            {
                var date = cell.Date;
                var start = Value is null ? (DateTime?)null : ElDateEngine.StartOfMonth(Value.Value);
                var end = EndValue is null ? (DateTime?)null : ElDateEngine.StartOfMonth(EndValue.Value);
                if (start is not null && end is not null && end < start)
                {
                    (start, end) = (end, start);
                }

                isStart = start is not null && date == start;
                isEnd = end is not null && date == end;
                isSelected = isStart || isEnd || (start is not null && end is null && date == start);
                isInRange = start is not null && end is not null && date > start && date < end;
            }

            result.Add(new ElDateCell
            {
                Date = cell.Date,
                Label = cell.Label,
                View = cell.View,
                IsCurrent = cell.IsCurrent,
                IsToday = cell.IsToday,
                IsSelected = isSelected,
                IsInRange = isInRange,
                IsRangeStart = isStart,
                IsRangeEnd = isEnd,
                IsDisabled = cell.IsDisabled,
                ClassName = CellClassName?.Invoke(cell.Date) ?? string.Empty,
            });
        }

        return result;
    }

    private void SyncTimeBoxes()
    {
        var start = _panel.SelectedStart ?? _panel.SelectedEnd ?? ElClock.Today;
        var end = _panel.SelectedEnd ?? start;
        WriteTimeBoxes(_startTimeBoxes, start.TimeOfDay);
        WriteTimeBoxes(_endTimeBoxes, end.TimeOfDay);
    }

    private static void WriteTimeBoxes(TextBox[]? boxes, TimeSpan time)
    {
        if (boxes is null)
        {
            return;
        }

        boxes[0].Text = time.Hours.ToString("00", CultureInfo.InvariantCulture);
        boxes[1].Text = time.Minutes.ToString("00", CultureInfo.InvariantCulture);
        boxes[2].Text = time.Seconds.ToString("00", CultureInfo.InvariantCulture);
    }

    private void OnSurfaceLoaded(object sender, RoutedEventArgs e) => FocusPanel();

    private void FocusPanel() => _cellList?.Focus();

    private void OnPrevClick(object sender, RoutedEventArgs e)
    {
        _panel.Navigate(-1);
        _activeDate = _panel.View switch
        {
            ElDatePanelView.Year => new DateTime(ElDateEngine.StartOfDecade(_panel.ViewDate.Year), 1, 1),
            ElDatePanelView.Month => new DateTime(_panel.ViewDate.Year, 1, 1),
            _ => ElDateEngine.StartOfMonth(_panel.ViewDate),
        };
        RebuildPanel();
    }

    private void OnNextClick(object sender, RoutedEventArgs e)
    {
        _panel.Navigate(1);
        _activeDate = _panel.View switch
        {
            ElDatePanelView.Year => new DateTime(ElDateEngine.StartOfDecade(_panel.ViewDate.Year), 1, 1),
            ElDatePanelView.Month => new DateTime(_panel.ViewDate.Year, 1, 1),
            _ => ElDateEngine.StartOfMonth(_panel.ViewDate),
        };
        RebuildPanel();
    }

    private void OnYearClick(object sender, RoutedEventArgs e)
    {
        if (IsYearsMode || IsMonthRangeMode)
        {
            return;
        }

        if (_panel.View == ElDatePanelView.Date)
        {
            _panel.View = ElDatePanelView.Year;
            _activeDate = new DateTime(ElDateEngine.StartOfDecade(_panel.ViewDate.Year), 1, 1);
            RebuildPanel();
        }
        else if (_panel.View == ElDatePanelView.Month)
        {
            _panel.View = ElDatePanelView.Year;
            _activeDate = new DateTime(ElDateEngine.StartOfDecade(_panel.ViewDate.Year), 1, 1);
            RebuildPanel();
        }
    }

    private void OnMonthClick(object sender, RoutedEventArgs e)
    {
        if (_panel.View == ElDatePanelView.Date)
        {
            _panel.View = ElDatePanelView.Month;
            _activeDate = new DateTime(_panel.ViewDate.Year, 1, 1);
            RebuildPanel();
        }
    }

    private void OnTodayClick(object sender, RoutedEventArgs e)
    {
        var today = ElClock.Today;
        _panel.GoToToday();
        _activeDate = today;
        if (IsMultipleMode)
        {
            _panel.ViewDate = today;
            RebuildPanel();
            return;
        }

        if (!IsRange && !IsWeekMode && !IsMonthRangeMode && Type is ElDatePickerType.Date or ElDatePickerType.DateTime && !ElDateEngine.IsDisabled(today, DisabledDate))
        {
            var time = GetDefaultTime(isEnd: false, fallback: _panel.HasTime && Value is not null ? Value.Value.TimeOfDay : TimeSpan.Zero);
            ApplyValue(today + time, null, close: true);
            return;
        }

        _panel.View = ResolvePanelView();
        RebuildPanel();
    }

    private void OnConfirmClick(object sender, RoutedEventArgs e)
    {
        if (IsMultipleMode)
        {
            IsDropDownOpen = false;
            return;
        }

        CommitTimeBoxes(isEnd: false);
        CommitTimeBoxes(isEnd: true);
        if (IsWeekMode)
        {
            if (Value is not null)
            {
                IsDropDownOpen = false;
            }

            return;
        }

        if (IsMonthRangeMode)
        {
            IsDropDownOpen = false;
            return;
        }

        if (_panel.SelectedStart is not null)
        {
            ApplyValue(_panel.SelectedStart, IsRange ? _panel.SelectedEnd : null, close: true);
        }
        else
        {
            IsDropDownOpen = false;
        }
    }

    private void OnShortcutClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: ElDateShortcut shortcut } || shortcut.Resolver is null)
        {
            return;
        }

        var (start, end) = shortcut.Resolver(ElClock.Today);
        if (IsRange)
        {
            ApplyValue(start, end ?? start, close: true);
        }
        else
        {
            ApplyValue(start, null, close: true);
        }
    }

    private void OnCellMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        var cell = FindCell(e.OriginalSource as DependencyObject);
        if (cell is not null)
        {
            SelectCell(cell);
            e.Handled = true;
        }
    }

    private void OnCellPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (_panel.View == ElDatePanelView.Date)
        {
            var delta = e.Key switch
            {
                Key.Left => -1,
                Key.Right => 1,
                Key.Up => -7,
                Key.Down => 7,
                _ => 0,
            };
            if (delta != 0)
            {
                MoveActive(_activeDate.AddDays(delta));
                e.Handled = true;
                return;
            }

            if (e.Key == Key.PageUp)
            {
                MoveActive(_activeDate.AddMonths(-1));
                e.Handled = true;
                return;
            }

            if (e.Key == Key.PageDown)
            {
                MoveActive(_activeDate.AddMonths(1));
                e.Handled = true;
                return;
            }
        }
        else if (_panel.View == ElDatePanelView.Month)
        {
            var delta = e.Key switch
            {
                Key.Left => -1,
                Key.Right => 1,
                Key.Up => -3,
                Key.Down => 3,
                _ => 0,
            };
            if (delta != 0)
            {
                MoveActive(_activeDate.AddMonths(delta));
                e.Handled = true;
                return;
            }
        }
        else
        {
            var delta = e.Key switch
            {
                Key.Left => -1,
                Key.Right => 1,
                Key.Up => -5,
                Key.Down => 5,
                _ => 0,
            };
            if (delta != 0)
            {
                MoveActive(_activeDate.AddYears(delta));
                e.Handled = true;
                return;
            }
        }

        switch (e.Key)
        {
            case Key.Enter:
            case Key.Space:
                if (_cellList?.SelectedItem is ElDateCell cell)
                {
                    SelectCell(cell);
                }
                else
                {
                    SelectCellDate(_activeDate);
                }

                e.Handled = true;
                break;
            case Key.Escape:
                IsDropDownOpen = false;
                e.Handled = true;
                break;
            case Key.Home:
                MoveActive(ElClock.Today);
                e.Handled = true;
                break;
        }
    }

    private void MoveActive(DateTime date)
    {
        if (_panel.View == ElDatePanelView.Date)
        {
            if (date.Year != _panel.ViewDate.Year || date.Month != _panel.ViewDate.Month)
            {
                _panel.ViewDate = date;
            }
        }
        else if (_panel.View == ElDatePanelView.Month)
        {
            if (date.Year != _panel.ViewDate.Year)
            {
                _panel.ViewDate = date;
            }
        }
        else
        {
            if (ElDateEngine.StartOfDecade(date.Year) != ElDateEngine.StartOfDecade(_panel.ViewDate.Year))
            {
                _panel.ViewDate = date;
            }
        }

        _activeDate = date;
        RebuildPanel();
    }

    private void SelectCell(ElDateCell cell) => SelectCell(cell, null);

    private void SelectCell(ElDateCell cell, ElDatePanel? sourcePanel)
    {
        if (cell.IsDisabled)
        {
            return;
        }

        if (sourcePanel is not null && !ReferenceEquals(sourcePanel, _panel))
        {
            SelectCellFromSecondary(cell, sourcePanel);
            return;
        }

        SelectCellDate(cell.Date);
    }

    private void SelectCellFromSecondary(ElDateCell cell, ElDatePanel panel)
    {
        _panel.ViewDate = panel.ViewDate;
        SelectCellDate(cell.Date);
    }

    private void SelectCellDate(DateTime date)
    {
        if (ElDateEngine.IsDisabled(date, DisabledDate))
        {
            return;
        }

        if (IsDatesMode)
        {
            ToggleMultipleDate(date.Date);
            return;
        }

        if (IsYearsMode)
        {
            ToggleMultipleDate(new DateTime(date.Year, 1, 1));
            return;
        }

        if (IsWeekMode)
        {
            SelectWeek(date, close: true);
            return;
        }

        if (IsMonthRangeMode)
        {
            SelectMonthRange(date);
            return;
        }

        if (_panel.View == ElDatePanelView.Date)
        {
            _panel.ViewDate = date;
        }

        var completed = _panel.Select(date);
        _activeDate = date;
        if (!completed)
        {
            if (_panel.IsRange && _panel.SelectedStart is not null && _panel.SelectedEnd is null && _panel.HasTime)
            {
                _panel.ApplyStartTime(GetDefaultTime(isEnd: false, fallback: TimeSpan.Zero));
            }

            // 视图下钻或范围选择等待终点：刷新高亮并保持面板打开
            UpdateSelectionVisuals();
            RebuildPanel();
            return;
        }

        var value = _panel.SelectedStart;
        var end = IsRange ? _panel.SelectedEnd : null;
        if (_panel.HasTime)
        {
            if (value is not null)
            {
                value = value.Value.Date + GetDefaultTime(isEnd: false, fallback: value.Value.TimeOfDay);
            }

            if (end is not null)
            {
                end = end.Value.Date + GetDefaultTime(isEnd: true, fallback: end.Value.TimeOfDay);
            }
        }

        var shouldClose = !_panel.HasTime;
        ApplyValue(value, end, close: shouldClose);
        if (!shouldClose)
        {
            RebuildPanel();
        }
    }

    private TimeSpan GetDefaultTime(bool isEnd, TimeSpan fallback)
    {
        var configured = isEnd ? EndDefaultTime ?? DefaultTime : DefaultTime;
        return configured ?? fallback;
    }

    private void ToggleMultipleDate(DateTime date)
    {
        _suppressCollectionChange = true;
        try
        {
            var existing = SelectedDates.FirstOrDefault(d => IsYearsMode ? d.Year == date.Year : d.Date == date.Date);
            if (existing != default(DateTime) || SelectedDates.Any(d => IsYearsMode ? d.Year == date.Year : d.Date == date.Date))
            {
                SelectedDates.Remove(existing);
            }
            else
            {
                SelectedDates.Add(date);
            }
        }
        finally
        {
            _suppressCollectionChange = false;
        }

        var first = SelectedDates.Count > 0 ? SelectedDates.Min() : (DateTime?)null;
        if (Value != first)
        {
            _syncingFromPanel = true;
            try
            {
                SetCurrentValue(ValueProperty, first);
            }
            finally
            {
                _syncingFromPanel = false;
            }
        }
        else
        {
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }

        UpdateSelectionVisuals();
        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
        RebuildPanel();
    }

    private static DateTime StartOfWeek(DateTime date, DayOfWeek firstDayOfWeek) =>
        date.Date.AddDays(-(((int)date.DayOfWeek - (int)firstDayOfWeek + 7) % 7));

    private void SelectWeek(DateTime date, bool close)
    {
        var start = StartOfWeek(date, FirstDayOfWeek);
        var end = start.AddDays(6);
        if (_panel.HasTime)
        {
            start += GetDefaultTime(isEnd: false, fallback: TimeSpan.Zero);
            end += GetDefaultTime(isEnd: true, fallback: TimeSpan.Zero);
        }

        ApplyValue(start, end, close: close);
        if (!close)
        {
            RebuildPanel();
        }
    }

    private void SelectMonthRange(DateTime date)
    {
        var month = ElDateEngine.StartOfMonth(date);
        if (Value is null || EndValue is not null)
        {
            ApplyValue(month, null, close: false);
            return;
        }

        var (start, end) = ElDateEngine.NormalizeRange(Value.Value, month);
        ApplyValue(start, end, close: true);
    }

    private void OnTimeBoxPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (sender is not TextBox { Tag: TimeBoxTag tag } box)
        {
            return;
        }

        if (e.Key is Key.Up or Key.Down)
        {
            var delta = e.Key == Key.Up ? 1 : -1;
            var max = tag.Index == 0 ? 23 : 59;
            var current = int.TryParse(box.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0;
            var next = Math.Clamp(current + delta, 0, max);
            box.Text = next.ToString("00", CultureInfo.InvariantCulture);
            CommitTimeBoxes(tag.IsEnd);
            e.Handled = true;
        }
        else if (e.Key == Key.Enter)
        {
            CommitTimeBoxes(tag.IsEnd);
            if (_panel.SelectedStart is not null)
            {
                ApplyValue(_panel.SelectedStart, IsRange ? _panel.SelectedEnd : null, close: true);
            }
            else
            {
                IsDropDownOpen = false;
            }

            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            IsDropDownOpen = false;
            e.Handled = true;
        }
    }

    private void OnTimeBoxLostFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (sender is TextBox { Tag: TimeBoxTag tag })
        {
            CommitTimeBoxes(tag.IsEnd);
        }
    }

    private void CommitTimeBoxes(bool isEnd)
    {
        var boxes = isEnd ? _endTimeBoxes : _startTimeBoxes;
        if (boxes is null)
        {
            return;
        }

        if (_panel.SelectedStart is null && _panel.SelectedEnd is null)
        {
            SyncTimeBoxes();
            return;
        }

        if (!TryReadTimeBoxes(boxes, out var time))
        {
            SyncTimeBoxes();
            return;
        }

        if (isEnd)
        {
            _panel.SetEndTime(time);
        }
        else
        {
            _panel.SetStartTime(time);
        }

        if (_panel.IsRange && _panel.SelectedEnd is not null && _panel.SelectedEnd.Value < _panel.SelectedStart)
        {
            SyncTimeBoxes();
            return;
        }

        _syncingFromPanel = true;
        try
        {
            if (Value != _panel.SelectedStart)
            {
                SetCurrentValue(ValueProperty, _panel.SelectedStart);
            }

            if (IsRange && EndValue != _panel.SelectedEnd)
            {
                SetCurrentValue(EndValueProperty, _panel.SelectedEnd);
            }
        }
        finally
        {
            _syncingFromPanel = false;
        }

        UpdateSelectionVisuals();
        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
    }

    private static bool TryReadTimeBoxes(TextBox[] boxes, out TimeSpan time)
    {
        time = default;
        if (!TryReadPart(boxes[0].Text, 23, out var hour) ||
            !TryReadPart(boxes[1].Text, 59, out var minute) ||
            !TryReadPart(boxes[2].Text, 59, out var second))
        {
            return false;
        }

        time = new TimeSpan(hour, minute, second);
        return true;
    }

    private static bool TryReadPart(string text, int max, out int value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text) || !int.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
        {
            return false;
        }

        return value >= 0 && value <= max;
    }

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
        if (_cellList is not null)
        {
            _cellList.PreviewMouseLeftButtonUp -= OnCellMouseLeftButtonUp;
            _cellList.PreviewKeyDown -= OnCellPreviewKeyDown;
        }

        if (_secondaryList is not null)
        {
            _secondaryList.PreviewMouseLeftButtonUp -= OnSecondaryCellMouseLeftButtonUp;
        }

        if (_secondaryPrev is not null)
        {
            _secondaryPrev.Click -= OnSecondaryPrevClick;
        }

        if (_secondaryNext is not null)
        {
            _secondaryNext.Click -= OnSecondaryNextClick;
        }

        if (_secondaryYear is not null)
        {
            _secondaryYear.Click -= OnSecondaryYearClick;
        }

        if (_prevButton is not null)
        {
            _prevButton.Click -= OnPrevClick;
        }

        if (_nextButton is not null)
        {
            _nextButton.Click -= OnNextClick;
        }

        if (_yearButton is not null)
        {
            _yearButton.Click -= OnYearClick;
        }

        if (_monthButton is not null)
        {
            _monthButton.Click -= OnMonthClick;
        }

        if (_todayButton is not null)
        {
            _todayButton.Click -= OnTodayClick;
        }

        if (_confirmButton is not null)
        {
            _confirmButton.Click -= OnConfirmClick;
        }

        if (_timePanel is not null)
        {
            foreach (var boxes in new[] { _startTimeBoxes, _endTimeBoxes })
            {
                if (boxes is null)
                {
                    continue;
                }

                foreach (var box in boxes)
                {
                    box.PreviewKeyDown -= OnTimeBoxPreviewKeyDown;
                    box.LostKeyboardFocus -= OnTimeBoxLostFocus;
                }
            }
        }

        if (_surface is not null)
        {
            _surface.Loaded -= OnSurfaceLoaded;
        }

        _surface = null;
        _cellList = null;
        _secondaryList = null;
        _secondaryPanel = null;
        _secondaryPrev = null;
        _secondaryNext = null;
        _secondaryYear = null;
        _secondaryMonth = null;
        _secondaryWeekHeader = null;
        _weekHeader = null;
        _timePanel = null;
        _startTimeBoxes = null;
        _endTimeBoxes = null;
        _prevButton = null;
        _nextButton = null;
        _yearButton = null;
        _monthButton = null;
        _todayButton = null;
        _confirmButton = null;
        FocusInput();
    }

    private static ElDateCell? FindCell(DependencyObject? node)
    {
        while (node is not null)
        {
            if (node is ListBoxItem { DataContext: ElDateCell cell })
            {
                return cell;
            }

            node = VisualTreeHelper.GetParent(node);
        }

        return null;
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

    private readonly record struct TimeBoxTag(bool IsEnd, int Index);
}
