using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Text;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 日期选择器，对应 Element Plus 的 <c>el-date-picker</c>。
/// 日历浮层经 <see cref="ElWinOverlayManager"/> 统一创建，支持月份翻页、视图下钻、禁用日期、
/// 日期 / 日期时间 / 范围 / 月份 / 年份选择，以及扩展模式（多选日期、周、月份范围、多选年份）。
/// </summary>
public partial class ElDatePicker : ElControlBase, IElWinFormControl
{
    private readonly List<DateTime> _selectedDates = new();
    private readonly List<ElDateShortcut> _shortcuts = new();
    private readonly StringBuilder _input = new();
    private DateTime? _value;
    private DateTime? _endValue;
    private string _placeholder = string.Empty;
    private string? _startPlaceholder;
    private string? _endPlaceholder;
    private string? _format;
    private string? _valueFormat;
    private ElDatePickerType _pickerType = ElDatePickerType.Date;
    private ElDatePickerMode _mode = ElDatePickerMode.Inherit;
    private DayOfWeek _firstDayOfWeek = DayOfWeek.Monday;
    private bool _clearable = true;
    private bool _editable = true;
    private bool _unlinkPanels;
    private bool _invalid;
    private string _rangeSeparator = ElDateEngine.RangeSeparator;
    private TimeSpan? _defaultTime;
    private TimeSpan? _endDefaultTime;
    private Func<DateTime, bool>? _disabledDate;
    private DatePanel? _panel;
    private bool _popupOpen;
    private RectangleF _clearRect;
    private bool _initialCaptured;
    private DateTime? _initialValue;
    private DateTime? _initialEndValue;
    private List<DateTime> _initialDates = new();

    /// <summary>初始化日期选择器。</summary>
    public ElDatePicker()
    {
        Size = new Size(220, 32);
        AccessibleRole = AccessibleRole.ComboBox;
    }

    /// <summary>当前日期值（范围选择时为起始日期）；null 表示未选择，默认 null。</summary>
    [DefaultValue(null)]
    public DateTime? Value
    {
        get => _value;
        set => SetValueCore(value, _endValue);
    }

    /// <summary>
    /// 选择器类型，默认 <see cref="ElDatePickerType.Date"/>。
    /// 与 <see cref="Type"/> 是同一个值的两个入口（保留既有命名，新增 Element Plus 命名）。
    /// </summary>
    [DefaultValue(ElDatePickerType.Date)]
    public ElDatePickerType PickerType
    {
        get => _pickerType;
        set
        {
            if (_pickerType == value)
            {
                return;
            }

            _pickerType = value;
            SetValueCore(Normalize(_value), Normalize(_endValue));
            NotifyAccessibilityValueChanged();
        }
    }

    /// <summary>选择器类型（Element Plus <c>type</c>），默认 <see cref="ElDatePickerType.Date"/>；与 <see cref="PickerType"/> 同义。</summary>
    [DefaultValue(ElDatePickerType.Date)]
    public ElDatePickerType Type
    {
        get => PickerType;
        set => PickerType = value;
    }

    /// <summary>范围选择时的结束日期；非范围类型下始终为 null，默认 null。</summary>
    [DefaultValue(null)]
    public DateTime? EndValue
    {
        get => _endValue;
        set => SetValueCore(_value, value);
    }

    /// <summary>
    /// 扩展选择模式，默认 <see cref="ElDatePickerMode.Inherit"/>（沿用 <see cref="Type"/>）。
    /// 设置为 <see cref="ElDatePickerMode.Dates"/> / <see cref="ElDatePickerMode.Years"/> 时切换为多选，
    /// 设置为 <see cref="ElDatePickerMode.MonthRange"/> 时切换为月份范围。
    /// </summary>
    [DefaultValue(ElDatePickerMode.Inherit)]
    public ElDatePickerMode Mode
    {
        get => _mode;
        set
        {
            if (_mode == value)
            {
                return;
            }

            _mode = value;
            if (!IsMultipleMode)
            {
                _selectedDates.Clear();
            }

            Invalidate();
            NotifyAccessibilityValueChanged();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>是否为范围选择（类型为日期 / 日期时间范围，或模式为月份范围），只读。</summary>
    [Browsable(false)]
    public bool IsRange => ElDateEngine.IsRange(_pickerType) || _mode == ElDatePickerMode.MonthRange;

    /// <summary>是否为多选模式（<see cref="ElDatePickerMode.Dates"/> 或 <see cref="ElDatePickerMode.Years"/>），只读。</summary>
    [Browsable(false)]
    public bool IsMultipleMode => _mode is ElDatePickerMode.Dates or ElDatePickerMode.Years;

    /// <summary>多选模式下已选日期集合（多选日期为具体日期，多选年份为当年 1 月 1 日）；非多选模式下为空。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IList<DateTime> SelectedDates => _selectedDates;

    /// <summary>快捷选项集合；非空时在日历浮层左侧渲染为一列可点击项。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IList<ElDateShortcut> Shortcuts => _shortcuts;

    /// <summary>占位文本，默认取 <see cref="ElWinLocale"/> 对应文案（中文为“请选择日期”）。</summary>
    [DefaultValue("")]
    public string Placeholder
    {
        get => _placeholder.Length > 0 ? _placeholder : ElWinLocale.Current.DatePlaceholderText;
        set
        {
            _placeholder = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>范围选择时的起始占位文本；null 时回落到 <see cref="Placeholder"/>，默认 null。</summary>
    [DefaultValue(null)]
    public string? StartPlaceholder
    {
        get => _startPlaceholder;
        set
        {
            _startPlaceholder = value;
            Invalidate();
        }
    }

    /// <summary>范围选择时的结束占位文本；null 时回落到 <see cref="Placeholder"/>，默认 null。</summary>
    [DefaultValue(null)]
    public string? EndPlaceholder
    {
        get => _endPlaceholder;
        set
        {
            _endPlaceholder = value;
            Invalidate();
        }
    }

    /// <summary>当前生效的占位文本（范围选择时由起止占位与分隔符拼接），只读。</summary>
    [Browsable(false)]
    public string EffectivePlaceholder
    {
        get
        {
            if (!IsRange)
            {
                return Placeholder;
            }

            if (_startPlaceholder is null && _endPlaceholder is null)
            {
                return Placeholder;
            }

            return (_startPlaceholder ?? Placeholder) + RangeSeparator + (_endPlaceholder ?? Placeholder);
        }
    }

    /// <summary>范围选择的显示分隔符，默认 <see cref="ElDateEngine.RangeSeparator"/>（“ - ”）。</summary>
    [DefaultValue(" - ")]
    public string RangeSeparator
    {
        get => string.IsNullOrEmpty(_rangeSeparator) ? ElDateEngine.RangeSeparator : _rangeSeparator;
        set
        {
            _rangeSeparator = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>自定义显示格式；null 使用类型默认格式。</summary>
    [DefaultValue(null)]
    public string? Format
    {
        get => _format;
        set
        {
            _format = value;
            Invalidate();
        }
    }

    /// <summary>
    /// 值的格式；<see cref="Format"/> 未设置时同时用作显示与手工输入解析格式，默认 null。
    /// </summary>
    [DefaultValue(null)]
    public string? ValueFormat
    {
        get => _valueFormat;
        set
        {
            _valueFormat = value;
            Invalidate();
        }
    }

    /// <summary>一周起始日，默认 <see cref="DayOfWeek.Monday"/>。</summary>
    [DefaultValue(DayOfWeek.Monday)]
    public DayOfWeek FirstDayOfWeek
    {
        get => _firstDayOfWeek;
        set
        {
            _firstDayOfWeek = value;
            Invalidate();
        }
    }

    /// <summary>是否可清除，默认 true。</summary>
    [DefaultValue(true)]
    public bool Clearable
    {
        get => _clearable;
        set
        {
            _clearable = value;
            Invalidate();
        }
    }

    /// <summary>
    /// 是否允许手工输入日期文本，默认 true。
    /// WinForms 侧无内联文本框，为 true 时控件获得焦点后可直接键入文本，回车解析生效、Esc 放弃。
    /// </summary>
    [DefaultValue(true)]
    public bool Editable
    {
        get => _editable;
        set
        {
            _editable = value;
            _input.Clear();
            Invalidate();
        }
    }

    /// <summary>
    /// 范围选择时起止面板是否独立翻页，默认 false。
    /// WinForms 侧浮层只渲染一个日历面板，该值仅影响起始 / 结束两段的选择推进方式，不改变布局。
    /// </summary>
    [DefaultValue(false)]
    public bool UnlinkPanels
    {
        get => _unlinkPanels;
        set
        {
            _unlinkPanels = value;
            Invalidate();
        }
    }

    /// <summary>日期时间类型下，选择日期时填充的时间部分；null 表示保持 00:00:00，默认 null。</summary>
    [DefaultValue(null)]
    public TimeSpan? DefaultTime
    {
        get => _defaultTime;
        set => _defaultTime = value;
    }

    /// <summary>日期时间范围类型下，选择结束日期时填充的时间部分；null 时复用 <see cref="DefaultTime"/>，默认 null。</summary>
    [DefaultValue(null)]
    public TimeSpan? EndDefaultTime
    {
        get => _endDefaultTime;
        set => _endDefaultTime = value;
    }

    /// <summary>是否显示校验错误边框，默认 false。</summary>
    [DefaultValue(false)]
    public bool IsInvalid
    {
        get => _invalid;
        set
        {
            _invalid = value;
            Invalidate();
        }
    }

    /// <summary>禁用日期判定；返回 true 的日期不可选择，默认 null 表示全部可选。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<DateTime, bool>? DisabledDate
    {
        get => _disabledDate;
        set
        {
            _disabledDate = value;
            Invalidate();
        }
    }

    /// <summary>日历浮层当前是否打开；赋值等价于调用 <see cref="OpenPanel"/> / <see cref="ClosePanel"/>，默认 false。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsDropDownOpen
    {
        get => _popupOpen;
        set
        {
            if (value)
            {
                OpenPanel();
            }
            else
            {
                ClosePanel();
            }
        }
    }

    /// <summary>当前生效的显示格式：<see cref="Format"/> 优先，其次 <see cref="ValueFormat"/>，都未设置时用类型默认格式。</summary>
    [Browsable(false)]
    public string EffectiveFormat
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(_format))
            {
                return _format!;
            }

            return string.IsNullOrWhiteSpace(_valueFormat) ? ElDateEngine.GetDefaultFormat(_pickerType) : _valueFormat!;
        }
    }

    /// <summary>当前显示文本（与 <see cref="DisplayText"/> 同义），只读。</summary>
    [Browsable(false)]
    public string ValueText
    {
        get
        {
            if (IsMultipleMode)
            {
                return string.Join(
                    RangeSeparator,
                    _selectedDates.OrderBy(item => item).Select(FormatMultipleItem));
            }

            if (_value is null)
            {
                return string.Empty;
            }

            if (_mode == ElDatePickerMode.Week)
            {
                return string.IsNullOrWhiteSpace(EffectiveFormat)
                    ? FormatWeek(_value.Value)
                    : _value.Value.ToString(EffectiveFormat, CultureInfo.InvariantCulture);
            }

            if (_mode == ElDatePickerMode.MonthRange)
            {
                var start = ElDateEngine.Format(_value.Value, ElDatePickerType.Month, EffectiveFormat);
                return _endValue is null ? start : start + RangeSeparator + ElDateEngine.Format(_endValue.Value, ElDatePickerType.Month, EffectiveFormat);
            }

            if (IsRange)
            {
                return ElDateEngine.FormatRange(_value.Value, _endValue, _pickerType, EffectiveFormat);
            }

            return ElDateEngine.Format(_value.Value, _pickerType, EffectiveFormat);
        }
    }

    /// <summary>当前显示文本（空值时为空字符串），只读。</summary>
    [Browsable(false)]
    public string DisplayText => ValueText;

    /// <summary>当前是否存在选中值（含多选集合），只读。</summary>
    [Browsable(false)]
    public bool HasSelection => _value is not null || _selectedDates.Count > 0;

    /// <summary>值变化时触发。</summary>
    public event EventHandler? ValueChanged;

    /// <summary>清空当前值（含结束日期与多选集合）。</summary>
    public void Clear()
    {
        ClearSelection();
    }

    /// <summary>清空当前选择（Element Plus <c>clear</c>），含结束日期与多选集合。</summary>
    public void ClearSelection()
    {
        _input.Clear();
        if (_value is null && _endValue is null && _selectedDates.Count == 0)
        {
            return;
        }

        _selectedDates.Clear();
        SetValueCore(null, null);
        NotifyAccessibilityValueChanged();
    }

    /// <summary>打开日历浮层。</summary>
    public void OpenPanel()
    {
        if (_popupOpen || !Enabled || !IsHandleCreated || FindForm() is null)
        {
            return;
        }

        var panelType = _mode == ElDatePickerMode.MonthRange ? ElDatePickerType.Month : _pickerType;
        var panel = new DatePanel(Theme, DpiScale, panelType, _value, _firstDayOfWeek, _disabledDate, true, _endValue, IsMultipleMode);
        panel.DateSelected += OnPanelDateSelected;
        panel.RangeSelected += OnPanelRangeSelected;
        panel.MultiSelectionChanged += OnPanelMultiSelectionChanged;
        panel.ClearRequested += OnPanelClearRequested;
        foreach (var shortcut in _shortcuts)
        {
            panel.Shortcuts.Add(shortcut);
        }

        if (IsMultipleMode)
        {
            panel.SetMultiSelection(_selectedDates);
        }

        _panel = panel;
        _popupOpen = true;
        Invalidate();
        NotifyAccessibilityStateChanged();
        ElWinOverlayManager.ShowPopover(this, panel, null, OverlayPlacement.BottomStart, OnPanelClosed);
    }

    /// <summary>关闭日历浮层（若当前由本控件打开）。</summary>
    public void ClosePanel()
    {
        if (_popupOpen)
        {
            ElWinOverlayManager.HidePopover();
        }
    }

    /// <summary>切换日历浮层打开 / 关闭。</summary>
    public void TogglePanel()
    {
        if (_popupOpen)
        {
            ClosePanel();
        }
        else
        {
            OpenPanel();
        }
    }

    /// <summary>尝试把文本按当前格式解析并写入 <see cref="Value"/>（范围类型同时写入 <see cref="EndValue"/>）。</summary>
    /// <param name="text">日期文本；范围类型使用 <see cref="RangeSeparator"/> 分隔起止。</param>
    /// <returns>解析并应用成功返回 true；失败不修改当前值。</returns>
    public bool TrySetText(string? text)
    {
        var format = EffectiveFormat;
        if (IsMultipleMode)
        {
            return false;
        }

        if (IsRange && _mode != ElDatePickerMode.MonthRange)
        {
            if (!ElDateEngine.TryParseRange(text, _pickerType, format, out var start, out var end))
            {
                return false;
            }

            SetValueCore(start, end);
            return true;
        }

        var type = _mode == ElDatePickerMode.MonthRange ? ElDatePickerType.Month : _pickerType;
        if (!ElDateEngine.TryParse(text, type, format, out var parsed))
        {
            return false;
        }

        if (_mode == ElDatePickerMode.MonthRange && _value is not null && _endValue is null)
        {
            var (start, end) = ElDateEngine.NormalizeRange(_value.Value, parsed);
            SetValueCore(start, end);
            return true;
        }

        SetValueCore(parsed, null);
        return true;
    }

    object? IElWinFormControl.GetFormValue()
    {
        CaptureInitial();
        return IsMultipleMode ? _selectedDates.ToArray() : _value;
    }

    void IElWinFormControl.ResetFormValue()
    {
        CaptureInitial();
        _selectedDates.Clear();
        _selectedDates.AddRange(_initialDates);
        SetValueCore(_initialValue, _initialEndValue);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        CaptureInitial();
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        if (!Enabled)
        {
            ClosePanel();
        }

        base.OnEnabledChanged(e);
        NotifyAccessibilityStateChanged();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!Enabled || e.Button != MouseButtons.Left)
        {
            return;
        }

        if (_clearable && HasSelection && !_clearRect.IsEmpty && _clearRect.Contains(e.Location))
        {
            ClearSelection();
            return;
        }

        TogglePanel();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!Enabled)
        {
            return;
        }

        if (e.KeyCode == Keys.Escape)
        {
            if (_input.Length > 0)
            {
                _input.Clear();
                Invalidate();
                e.Handled = true;
                return;
            }

            if (_popupOpen)
            {
                ClosePanel();
                e.Handled = true;
                return;
            }
        }

        if (e.KeyCode == Keys.Down && e.Alt)
        {
            TogglePanel();
            e.Handled = true;
            return;
        }

        // 面板打开时把导航键分派给面板；Enter 在手输缓冲非空时留给文本提交。
        if (_popupOpen && _panel is not null)
        {
            var key = e.KeyCode;
            var isPanelKey = key is Keys.Left or Keys.Right or Keys.Up or Keys.Down
                or Keys.PageUp or Keys.PageDown or Keys.Home or Keys.Space
                || (key == Keys.Enter && _input.Length == 0);
            if (isPanelKey && _panel.HandleKey(key))
            {
                e.Handled = true;
                return;
            }
        }

        if (!_editable)
        {
            return;
        }

        if (e.KeyCode == Keys.Back && _input.Length > 0)
        {
            _input.Length--;
            Invalidate();
            e.Handled = true;
            return;
        }

        if (e.KeyCode == Keys.Enter && _input.Length > 0)
        {
            TrySetText(_input.ToString());
            _input.Clear();
            Invalidate();
            e.Handled = true;
            return;
        }

        var character = KeyToChar(e.KeyCode);
        if (character != '\0')
        {
            _input.Append(character);
            Invalidate();
            e.Handled = true;
        }
    }

    protected override bool IsInputKey(Keys keyData) =>
        (_popupOpen && keyData is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Enter or Keys.Space
            or Keys.PageUp or Keys.PageDown or Keys.Home)
        || keyData == Keys.Enter
        || base.IsInputKey(keyData);

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
        var disabled = !Enabled;
        var focused = Focused || _popupOpen;
        var background = disabled ? theme.Color("DisabledBg") : theme.Color("BgBase");
        var borderColor = disabled
            ? theme.Color("DisabledBorder")
            : IsInvalid
                ? theme.Color("Danger")
                : focused ? theme.Color("Primary") : IsHover ? theme.Color("BorderLight") : theme.Color("Border");
        ElPainter.FillRounded(g, bounds, radius, background);
        ElPainter.DrawRounded(g, bounds, radius, borderColor, focused ? ScaleF(1.5f) : 1f);

        var padding = theme.InputPadding(EffectiveSize);
        var left = bounds.X + ScaleDip((float)padding.Left);
        var iconWidth = ScaleDip(26);
        var showClear = Clearable && HasSelection && !disabled && (IsHover || focused);
        var clearWidth = showClear ? ScaleDip(20) : 0;
        var textRight = bounds.Right - iconWidth - clearWidth;
        var text = _input.Length > 0 ? _input.ToString() : ValueText;

        var font = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        var textRect = new Rectangle((int)left, (int)bounds.Y, Math.Max(0, (int)(textRight - left)), (int)bounds.Height);
        if (text.Length > 0)
        {
            ElPainter.DrawText(
                g,
                text,
                textRect,
                font,
                disabled ? theme.Color("DisabledText") : theme.Color("TextRegular"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
        else
        {
            ElPainter.DrawText(
                g,
                EffectivePlaceholder,
                textRect,
                font,
                theme.Color("TextPlaceholder"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }

        if (showClear)
        {
            _clearRect = new RectangleF(bounds.Right - iconWidth - ScaleDip(18), bounds.Y + (bounds.Height - ScaleDip(18)) / 2f, ScaleDip(18), ScaleDip(18));
            var clearFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeMedium), FontStyle.Regular, DpiScale);
            ElPainter.DrawText(
                g,
                "×",
                Rectangle.Round(_clearRect),
                clearFont,
                theme.Color("TextPlaceholder"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
        else
        {
            _clearRect = RectangleF.Empty;
        }

        DrawCalendarIcon(g, theme, bounds, disabled);
        if (Focused && ShowFocusCues && Enabled)
        {
            ElPainter.DrawFocusRing(g, RectangleF.Inflate(bounds, -1, -1), Math.Max(0, radius - 1), theme.Color("PrimaryLight5"), ScaleF(1.5f));
        }
    }

    private void DrawCalendarIcon(Graphics g, ElWinTheme theme, RectangleF bounds, bool disabled)
    {
        var size = ScaleF(14);
        var rect = new RectangleF(bounds.Right - ScaleDip(24), bounds.Y + (bounds.Height - size) / 2f, size, size);
        var color = disabled ? theme.Color("DisabledText") : theme.Color("TextSecondary");
        ElPainter.DrawRounded(g, rect, ScaleF(2), color, 1f);
        using var pen = new Pen(color, 1f);
        var lineY = rect.Y + size * 0.36f;
        g.DrawLine(pen, rect.Left + 1, lineY, rect.Right - 1, lineY);
        g.DrawLine(pen, rect.Left + size * 0.3f, rect.Y, rect.Left + size * 0.3f, rect.Y + size * 0.22f);
        g.DrawLine(pen, rect.Right - size * 0.3f, rect.Y, rect.Right - size * 0.3f, rect.Y + size * 0.22f);
        var dot = Math.Max(1f, ScaleF(1.6f));
        var center = new PointF(rect.X + size * 0.5f, rect.Y + size * 0.66f);
        using var dotBrush = new SolidBrush(color);
        g.FillEllipse(dotBrush, center.X - dot, center.Y - dot, dot * 2, dot * 2);
    }

    private void OnPanelDateSelected(DateTime date)
    {
        if (_mode == ElDatePickerMode.MonthRange)
        {
            var month = new DateTime(date.Year, date.Month, 1);
            if (_value is null || _endValue is not null)
            {
                SetValueCore(month, null);
                _panel?.SetRange(month, null);
                return;
            }

            var (start, end) = ElDateEngine.NormalizeRange(_value.Value, month);
            SetValueCore(start, end);
            ElWinOverlayManager.HidePopover();
            return;
        }

        SetValueCore(ApplyDefaultTime(date, false), _endValue);
        if (!IsRange || !_unlinkPanels)
        {
            ElWinOverlayManager.HidePopover();
        }
    }

    private void OnPanelRangeSelected(DateTime start, DateTime end)
    {
        SetValueCore(ApplyDefaultTime(start, false), ApplyDefaultTime(end, true));
        ElWinOverlayManager.HidePopover();
    }

    private void OnPanelMultiSelectionChanged(IReadOnlyList<DateTime> dates)
    {
        _selectedDates.Clear();
        _selectedDates.AddRange(dates.Select(NormalizeMultiple).OrderBy(item => item));
        _value = _selectedDates.Count > 0 ? _selectedDates[0] : null;
        _endValue = null;
        Invalidate();
        NotifyAccessibilityValueChanged();
        ValueChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnPanelClearRequested()
    {
        ClearSelection();
        ElWinOverlayManager.HidePopover();
    }

    private void OnPanelClosed()
    {
        if (_panel is not null)
        {
            _panel.DateSelected -= OnPanelDateSelected;
            _panel.RangeSelected -= OnPanelRangeSelected;
            _panel.MultiSelectionChanged -= OnPanelMultiSelectionChanged;
            _panel.ClearRequested -= OnPanelClearRequested;
            _panel.Dispose();
            _panel = null;
        }

        _popupOpen = false;
        NotifyAccessibilityStateChanged();
        if (!IsDisposed)
        {
            Focus();
            Invalidate();
        }
    }

    private void SetValueCore(DateTime? value, DateTime? endValue)
    {
        var normalized = Normalize(value);
        var normalizedEnd = IsRange ? Normalize(endValue) : null;
        if (Nullable.Equals(normalized, _value) && Nullable.Equals(normalizedEnd, _endValue))
        {
            return;
        }

        _value = normalized;
        _endValue = normalizedEnd;
        if (_panel is not null)
        {
            if (IsRange)
            {
                _panel.SetRange(_value, _endValue);
            }
            else
            {
                _panel.SetSelected(_value);
            }
        }

        Invalidate();
        NotifyAccessibilityValueChanged();
        ValueChanged?.Invoke(this, EventArgs.Empty);
    }

    private DateTime? Normalize(DateTime? value)
    {
        if (value is null)
        {
            return null;
        }

        if (IsMultipleMode)
        {
            return NormalizeMultiple(value.Value);
        }

        if (_mode == ElDatePickerMode.MonthRange)
        {
            return new DateTime(value.Value.Year, value.Value.Month, 1);
        }

        var date = value.Value;
        return _pickerType switch
        {
            ElDatePickerType.Month => new DateTime(date.Year, date.Month, 1),
            ElDatePickerType.Year => new DateTime(date.Year, 1, 1),
            ElDatePickerType.DateTime or ElDatePickerType.DateTimeRange => date,
            _ => date.Date,
        };
    }

    private DateTime NormalizeMultiple(DateTime value) =>
        _mode == ElDatePickerMode.Years ? new DateTime(value.Year, 1, 1) : value.Date;

    private DateTime ApplyDefaultTime(DateTime date, bool isEnd)
    {
        if (!ElDateEngine.HasTime(_pickerType))
        {
            return date.Date;
        }

        var time = isEnd ? _endDefaultTime ?? _defaultTime : _defaultTime;
        return date.Date + (time ?? TimeSpan.Zero);
    }

    private string FormatMultipleItem(DateTime value) =>
        ElDateEngine.Format(value, _mode == ElDatePickerMode.Years ? ElDatePickerType.Year : ElDatePickerType.Date, EffectiveFormat);

    private static string FormatWeek(DateTime value)
    {
        var week = ISOWeek.GetWeekOfYear(value);
        var year = ISOWeek.GetYear(value);
        return ElWinLocale.Current.DateWeekText(year, week);
    }

    private static char KeyToChar(Keys key)
    {
        if (key is >= Keys.D0 and <= Keys.D9)
        {
            return (char)('0' + (key - Keys.D0));
        }

        if (key is >= Keys.NumPad0 and <= Keys.NumPad9)
        {
            return (char)('0' + (key - Keys.NumPad0));
        }

        return key switch
        {
            Keys.OemMinus or Keys.Subtract => '-',
            Keys.OemPeriod or Keys.Decimal => '.',
            Keys.Space => ' ',
            Keys.OemSemicolon => ':',
            _ => '\0',
        };
    }

    private void CaptureInitial()
    {
        if (_initialCaptured)
        {
            return;
        }

        _initialCaptured = true;
        _initialValue = _value;
        _initialEndValue = _endValue;
        _initialDates = _selectedDates.ToList();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && _popupOpen)
        {
            ClosePanel();
        }

        base.Dispose(disposing);
    }
}
