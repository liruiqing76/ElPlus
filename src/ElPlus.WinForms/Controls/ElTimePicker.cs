using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Text;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 时间选择器，对应 Element Plus 的 <c>el-time-picker</c>。
/// 浮层经 <see cref="ElWinOverlayManager"/> 统一创建，以时 / 分 / 秒滚动列选择时间，并支持「此刻 / 确定」。
/// </summary>
public class ElTimePicker : ElControlBase, IElWinFormControl
{
    private const string RangeSeparator = " - ";

    private readonly StringBuilder _input = new();
    private TimeSpan? _value;
    private TimeSpan? _endValue;
    private string _placeholder = string.Empty;
    private string? _startPlaceholder;
    private string? _endPlaceholder;
    private string? _format;
    private string? _valueFormat;
    private bool _clearable = true;
    private bool _editable = true;
    private bool _isRange;
    private bool _arrowControl;
    private bool _invalid;
    private Func<int, bool>? _disabledHours;
    private Func<int, bool>? _disabledMinutes;
    private Func<int, bool>? _disabledSeconds;
    private Func<TimeSpan, bool>? _disabledTime;
    private TimePanel? _panel;
    private bool _popupOpen;
    private RectangleF _clearRect;
    private bool _initialCaptured;
    private TimeSpan? _initialValue;
    private TimeSpan? _initialEndValue;

    /// <summary>初始化时间选择器。</summary>
    public ElTimePicker()
    {
        Size = new Size(180, 32);
        AccessibleRole = AccessibleRole.ComboBox;
    }

    /// <summary>当前时间值；null 表示未选择，默认 null。写入时钳制到 00:00:00 - 23:59:59。</summary>
    [DefaultValue(null)]
    public TimeSpan? Value
    {
        get => _value;
        set => SetValueCore(value, _endValue);
    }

    /// <summary>范围选择时的结束时间；非范围模式下始终为 null，默认 null。</summary>
    [DefaultValue(null)]
    public TimeSpan? EndValue
    {
        get => _endValue;
        set => SetValueCore(_value, value);
    }

    /// <summary>
    /// 是否范围选择（Element Plus <c>is-range</c>），默认 false。
    /// 为 true 时浮层同时呈现起始 / 结束两列时间选择器。
    /// </summary>
    [DefaultValue(false)]
    public bool IsRange
    {
        get => _isRange;
        set
        {
            if (_isRange == value)
            {
                return;
            }

            _isRange = value;
            if (!value)
            {
                SetValueCore(_value, null);
            }

            Invalidate();
        }
    }

    /// <summary>占位文本，默认取 <see cref="ElWinLocale"/> 对应文案（中文为“请选择时间”）。</summary>
    [DefaultValue("")]
    public string Placeholder
    {
        get => _placeholder.Length > 0 ? _placeholder : ElWinLocale.Current.TimePlaceholderText;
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

    /// <summary>当前生效的占位文本（范围选择时由起止占位拼接），只读。</summary>
    [Browsable(false)]
    public string EffectivePlaceholder
    {
        get
        {
            if (!_isRange || (_startPlaceholder is null && _endPlaceholder is null))
            {
                return Placeholder;
            }

            return (_startPlaceholder ?? Placeholder) + RangeSeparator + (_endPlaceholder ?? Placeholder);
        }
    }

    /// <summary>自定义显示格式（支持 HH / H / mm / m / ss / s 占位）；null 时使用 <see cref="ValueFormat"/>，再回落到 HH:mm:ss。</summary>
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
    /// 是否允许手工输入时间文本，默认 true。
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
    /// 是否用上下箭头控制时间（Element Plus <c>arrow-control</c>），默认 false。
    /// 为 true 且浮层打开时，↑ / ↓ 调整当前列取值，← / → 切换时 / 分 / 秒列。
    /// </summary>
    [DefaultValue(false)]
    public bool ArrowControl
    {
        get => _arrowControl;
        set
        {
            _arrowControl = value;
            Invalidate();
        }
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

    /// <summary>小时禁用判定（参数 0–23）；返回 true 的小时不可选，默认 null 表示全部可选。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<int, bool>? DisabledHours
    {
        get => _disabledHours;
        set
        {
            _disabledHours = value;
            ApplyDisabledRules();
        }
    }

    /// <summary>分钟禁用判定（参数 0–59）；返回 true 的分钟不可选，默认 null 表示全部可选。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<int, bool>? DisabledMinutes
    {
        get => _disabledMinutes;
        set
        {
            _disabledMinutes = value;
            ApplyDisabledRules();
        }
    }

    /// <summary>秒禁用判定（参数 0–59）；返回 true 的秒不可选，默认 null 表示全部可选。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<int, bool>? DisabledSeconds
    {
        get => _disabledSeconds;
        set
        {
            _disabledSeconds = value;
            ApplyDisabledRules();
        }
    }

    /// <summary>整段时间禁用判定；返回 true 的时间不可选，默认 null 表示全部可选。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<TimeSpan, bool>? DisabledTime
    {
        get => _disabledTime;
        set
        {
            _disabledTime = value;
            ApplyDisabledRules();
        }
    }

    /// <summary>当前生效的格式：<see cref="Format"/> 优先，其次 <see cref="ValueFormat"/>，都未设置时为 HH:mm:ss。</summary>
    [Browsable(false)]
    public string EffectiveFormat
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(_format))
            {
                return _format!;
            }

            return string.IsNullOrWhiteSpace(_valueFormat) ? ElTimeEngine.DefaultFormat : _valueFormat!;
        }
    }

    /// <summary>是否显示秒列（由当前格式是否包含秒占位决定），只读。</summary>
    [Browsable(false)]
    public bool ShowSeconds => EffectiveFormat.IndexOf("s", StringComparison.Ordinal) >= 0 || EffectiveFormat.IndexOf("S", StringComparison.Ordinal) >= 0;

    /// <summary>按当前格式格式化后的时间文本（空值时为空字符串），只读。</summary>
    [Browsable(false)]
    public string FormattedValue
    {
        get
        {
            if (_value is null)
            {
                return string.Empty;
            }

            var start = ElTimeEngine.Format(_value.Value, EffectiveFormat);
            return _isRange && _endValue is not null
                ? start + RangeSeparator + ElTimeEngine.Format(_endValue.Value, EffectiveFormat)
                : start;
        }
    }

    /// <summary>当前显示文本（与 <see cref="FormattedValue"/> 同义），只读。</summary>
    [Browsable(false)]
    public string DisplayText => FormattedValue;

    /// <summary>当前是否存在选中值（范围选择要求起止均已选择），只读。</summary>
    [Browsable(false)]
    public bool HasSelection => _value is not null && (!_isRange || _endValue is not null);

    /// <summary>时间浮层当前是否打开；赋值等价于调用 <see cref="OpenPanel"/> / <see cref="ClosePanel"/>，默认 false。</summary>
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

    /// <summary>值变化时触发。</summary>
    public event EventHandler? ValueChanged;

    /// <summary>清空当前值（含结束时间）。</summary>
    public void Clear()
    {
        ClearSelection();
    }

    /// <summary>清空当前选择（Element Plus <c>clear</c>），含结束时间。</summary>
    public void ClearSelection()
    {
        _input.Clear();
        if (_value is null && _endValue is null)
        {
            return;
        }

        SetValueCore(null, null);
    }

    /// <summary>打开时间浮层。</summary>
    public void OpenPanel()
    {
        if (_popupOpen || !Enabled || !IsHandleCreated || FindForm() is null)
        {
            return;
        }

        var panel = new TimePanel(Theme, DpiScale, _value ?? TimeSpan.Zero, ShowSeconds, _isRange, _endValue);
        panel.TimeSelected += OnPanelTimeSelected;
        panel.RangeSelected += OnPanelRangeSelected;
        ApplyDisabledRules(panel);
        _panel = panel;
        _popupOpen = true;
        Invalidate();
        ElWinOverlayManager.ShowPopover(this, panel, null, OverlayPlacement.BottomStart, OnPanelClosed);
    }

    /// <summary>关闭时间浮层（若当前由本控件打开）。</summary>
    public void ClosePanel()
    {
        if (_popupOpen)
        {
            ElWinOverlayManager.HidePopover();
        }
    }

    /// <summary>切换时间浮层打开 / 关闭。</summary>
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

    /// <summary>尝试解析时间文本并写入 <see cref="Value"/>（范围模式同时写入 <see cref="EndValue"/>）。</summary>
    /// <param name="text">时间文本，如 09:30 或 09:30:15；范围模式使用“ - ”分隔起止。</param>
    /// <returns>解析成功返回 true；失败不修改当前值。</returns>
    public bool TrySetText(string? text)
    {
        if (_isRange)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            var parts = text!.Split(new[] { " - " }, StringSplitOptions.None);
            if (parts.Length != 2
                || !ElTimeEngine.TryParse(parts[0], out var start)
                || !ElTimeEngine.TryParse(parts[1], out var end))
            {
                return false;
            }

            SetValueCore(start, end);
            return true;
        }

        if (!ElTimeEngine.TryParse(text, out var parsed))
        {
            return false;
        }

        SetValueCore(parsed, _endValue);
        return true;
    }

    object? IElWinFormControl.GetFormValue()
    {
        CaptureInitial();
        return _value;
    }

    void IElWinFormControl.ResetFormValue()
    {
        CaptureInitial();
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

        if (_arrowControl && _popupOpen && _panel is not null)
        {
            if (HandleArrowKey(e))
            {
                e.Handled = true;
                return;
            }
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
        var text = _input.Length > 0 ? _input.ToString() : FormattedValue;

        using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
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
            using var clearFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeMedium), FontStyle.Regular, DpiScale);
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

        DrawClockIcon(g, theme, bounds, disabled);
        if (Focused && ShowFocusCues && Enabled)
        {
            ElPainter.DrawFocusRing(g, RectangleF.Inflate(bounds, -1, -1), Math.Max(0, radius - 1), theme.Color("PrimaryLight5"), ScaleF(1.5f));
        }
    }

    private void DrawClockIcon(Graphics g, ElWinTheme theme, RectangleF bounds, bool disabled)
    {
        var size = ScaleF(14);
        var rect = new RectangleF(bounds.Right - ScaleDip(24), bounds.Y + (bounds.Height - size) / 2f, size, size);
        var color = disabled ? theme.Color("DisabledText") : theme.Color("TextSecondary");
        using var pen = new Pen(color, 1f);
        g.DrawEllipse(pen, rect);
        var center = new PointF(rect.X + size / 2f, rect.Y + size / 2f);
        g.DrawLine(pen, center.X, center.Y, center.X, rect.Y + size * 0.28f);
        g.DrawLine(pen, center.X, center.Y, rect.X + size * 0.7f, center.Y);
    }

    private bool HandleArrowKey(KeyEventArgs e)
    {
        var panel = _panel!;
        var selector = panel.ActiveSelector;
        var column = panel.ActiveColumn;
        switch (e.KeyCode)
        {
            case Keys.Up:
            case Keys.Down:
                var delta = e.KeyCode == Keys.Up ? -1 : 1;
                var next = selector.GetPart(column) + delta;
                var max = column == 0 ? 23 : 59;
                if (next < 0 || next > max)
                {
                    return false;
                }

                if (selector.IsDisabled(column, next))
                {
                    return false;
                }

                selector.SetPart(column, next);
                panel.RefreshSelection();
                return true;

            case Keys.Left:
            case Keys.Right:
                var columns = selector.ColumnCount;
                var step = e.KeyCode == Keys.Left ? -1 : 1;
                var target = column + step;
                if (target < 0 || target >= columns)
                {
                    return false;
                }

                panel.SetActiveColumn(target);
                return true;

            default:
                return false;
        }
    }

    private void ApplyDisabledRules()
    {
        if (_panel is not null)
        {
            ApplyDisabledRules(_panel);
            _panel.Invalidate();
        }
    }

    private void ApplyDisabledRules(TimePanel panel)
    {
        panel.DisabledHours = _disabledHours;
        panel.DisabledMinutes = _disabledMinutes;
        panel.DisabledSeconds = _disabledSeconds;
        panel.DisabledTime = _disabledTime;
    }

    private void OnPanelTimeSelected(TimeSpan value)
    {
        SetValueCore(value, _isRange ? value : _endValue);
        ElWinOverlayManager.HidePopover();
    }

    private void OnPanelRangeSelected(TimeSpan start, TimeSpan end)
    {
        SetValueCore(start, end);
        ElWinOverlayManager.HidePopover();
    }

    private void OnPanelClosed()
    {
        if (_panel is not null)
        {
            _panel.TimeSelected -= OnPanelTimeSelected;
            _panel.RangeSelected -= OnPanelRangeSelected;
            _panel.Dispose();
            _panel = null;
        }

        _popupOpen = false;
        if (!IsDisposed)
        {
            Focus();
            Invalidate();
        }
    }

    private void SetValueCore(TimeSpan? value, TimeSpan? endValue)
    {
        var normalized = value is null ? (TimeSpan?)null : TimeSelector.Normalize(value.Value);
        var normalizedEnd = _isRange && endValue is not null ? TimeSelector.Normalize(endValue.Value) : (TimeSpan?)null;
        if (Nullable.Equals(normalized, _value) && Nullable.Equals(normalizedEnd, _endValue))
        {
            return;
        }

        _value = normalized;
        _endValue = normalizedEnd;
        if (_panel is not null)
        {
            if (_value is not null)
            {
                _panel.SetTime(_value.Value);
            }

            if (_isRange && _endValue is not null)
            {
                _panel.SetEndTime(_endValue.Value);
            }
        }

        Invalidate();
        ValueChanged?.Invoke(this, EventArgs.Empty);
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
            Keys.OemSemicolon => ':',
            Keys.Space => ' ',
            Keys.OemMinus or Keys.Subtract => '-',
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

/// <summary>时间浮层内容：时 / 分 / 秒三列 + 「此刻 / 确定」底部操作；范围模式下并排呈现起止两组列。</summary>
internal sealed class TimePanel : Control
{
    private const int FooterDip = 36;
    private const int GapDip = 12;

    private readonly ElWinTheme _theme;
    private readonly float _scale;
    private readonly TimeSelector _selector;
    private readonly TimeSelector? _endSelector;
    private readonly bool _range;
    private bool _editingEnd;
    private int _activeColumn;

    public TimePanel(ElWinTheme theme, float scale, TimeSpan initial, bool showSeconds, bool range = false, TimeSpan? endInitial = null)
    {
        _theme = theme;
        _scale = scale <= 0 ? 1f : scale;
        _range = range;
        _selector = new TimeSelector(_scale, showSeconds) { Value = TimeSelector.Normalize(initial) };
        if (range)
        {
            _endSelector = new TimeSelector(_scale, showSeconds) { Value = TimeSelector.Normalize(endInitial ?? initial) };
        }

        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw,
            true);
        BackColor = theme.Color("BgOverlay");
        TabStop = true;
    }

    /// <summary>内部时间选择器（供测试读取列状态）。</summary>
    public TimeSelector Selector => _selector;

    /// <summary>当前正在编辑的选择器（范围模式下为起点或终点）。</summary>
    public TimeSelector ActiveSelector => _editingEnd && _endSelector is not null ? _endSelector : _selector;

    /// <summary>当前正在编辑的列索引（0 时 / 1 分 / 2 秒）。</summary>
    public int ActiveColumn => _activeColumn;

    /// <summary>起始时间。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public TimeSpan Value
    {
        get => _selector.Value;
        set => _selector.Value = TimeSelector.Normalize(value);
    }

    /// <summary>结束时间（非范围模式下等于 <see cref="Value"/>）。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public TimeSpan EndValue
    {
        get => _endSelector?.Value ?? _selector.Value;
        set
        {
            if (_endSelector is not null)
            {
                _endSelector.Value = TimeSelector.Normalize(value);
            }
        }
    }

    /// <summary>整段时间禁用判定，同时作用于起止两个选择器，默认 null。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<TimeSpan, bool>? DisabledTime
    {
        get => _selector.DisabledTime;
        set
        {
            _selector.DisabledTime = value;
            if (_endSelector is not null)
            {
                _endSelector.DisabledTime = value;
            }
        }
    }

    /// <summary>小时禁用判定，同时作用于起止两个选择器，默认 null。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<int, bool>? DisabledHours
    {
        get => _selector.DisabledHours;
        set
        {
            _selector.DisabledHours = value;
            if (_endSelector is not null)
            {
                _endSelector.DisabledHours = value;
            }
        }
    }

    /// <summary>分钟禁用判定，同时作用于起止两个选择器，默认 null。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<int, bool>? DisabledMinutes
    {
        get => _selector.DisabledMinutes;
        set
        {
            _selector.DisabledMinutes = value;
            if (_endSelector is not null)
            {
                _endSelector.DisabledMinutes = value;
            }
        }
    }

    /// <summary>秒禁用判定，同时作用于起止两个选择器，默认 null。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<int, bool>? DisabledSeconds
    {
        get => _selector.DisabledSeconds;
        set
        {
            _selector.DisabledSeconds = value;
            if (_endSelector is not null)
            {
                _endSelector.DisabledSeconds = value;
            }
        }
    }

    /// <summary>用户点击「确定」时触发（单选模式）。</summary>
    public event Action<TimeSpan>? TimeSelected;

    /// <summary>用户点击「确定」时触发（范围模式，参数为起始与结束时间）。</summary>
    public event Action<TimeSpan, TimeSpan>? RangeSelected;

    public override Size GetPreferredSize(Size proposedSize)
    {
        var size = _selector.PreferredSize;
        var width = _range ? size.Width * 2 + Px(GapDip) : size.Width;
        return new Size(width, size.Height + Px(FooterDip));
    }

    /// <summary>设置起始时间并重绘。</summary>
    public void SetTime(TimeSpan value)
    {
        _selector.Value = TimeSelector.Normalize(value);
        Invalidate();
    }

    /// <summary>设置结束时间并重绘（非范围模式无效果）。</summary>
    public void SetEndTime(TimeSpan value)
    {
        if (_endSelector is null)
        {
            return;
        }

        _endSelector.Value = TimeSelector.Normalize(value);
        Invalidate();
    }

    /// <summary>切换当前编辑的列（供箭头控制使用）。</summary>
    public void SetActiveColumn(int column)
    {
        _activeColumn = ElMath.Clamp(column, 0, ActiveSelector.ColumnCount - 1);
        Invalidate();
    }

    /// <summary>在箭头调整后同步控件状态。</summary>
    public void RefreshSelection() => Invalidate();

    /// <summary>点击「此刻」：把时间设为当前系统时间（按注入时钟）。</summary>
    public void ClickNow()
    {
        ActiveSelector.Value = TimeSelector.Normalize(ElClock.Now.TimeOfDay);
        Invalidate();
    }

    /// <summary>确认当前时间并触发 <see cref="TimeSelected"/> 或 <see cref="RangeSelected"/>。</summary>
    public void Confirm()
    {
        if (_range && _endSelector is not null)
        {
            RangeSelected?.Invoke(_selector.Value, _endSelector.Value);
            return;
        }

        TimeSelected?.Invoke(_selector.Value);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.Clear(_theme.Color("BgOverlay"));

        _selector.Render(g, StartArea(), _theme, _editingEnd ? null : (float?)_activeColumn);
        if (_endSelector is not null)
        {
            _endSelector.Render(g, EndArea(), _theme, _editingEnd ? _activeColumn : null);
        }

        var footerTop = Height - PxF(FooterDip);
        using var line = new Pen(_theme.Color("BorderLight"), 1f);
        g.DrawLine(line, PxF(8), footerTop, Width - PxF(8), footerTop);

        var buttonW = PxF(48);
        var buttonH = PxF(26);
        var gap = PxF(4);
        ConfirmRect = new RectangleF(Width - PxF(8) - buttonW, footerTop + PxF(5), buttonW, buttonH);
        NowRect = new RectangleF(ConfirmRect.X - gap - buttonW, ConfirmRect.Y, buttonW, buttonH);

        using var font = _theme.CreateFont((float)_theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, _scale);
        ElPainter.DrawText(
            g,
            ElWinLocale.Current.NowText,
            Rectangle.Round(NowRect),
            font,
            _theme.Color("TextSecondary"),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        ElPainter.DrawText(
            g,
            ElWinLocale.Current.ConfirmText,
            Rectangle.Round(ConfirmRect),
            font,
            _theme.Color("Primary"),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        if (!ConfirmRect.IsEmpty && ConfirmRect.Contains(e.Location))
        {
            Confirm();
            return;
        }

        if (!NowRect.IsEmpty && NowRect.Contains(e.Location))
        {
            ClickNow();
            return;
        }

        if (_selector.HandleClick(e.Location, StartArea(), out _))
        {
            _editingEnd = false;
            _activeColumn = (int)((e.Location.X - StartArea().X) / (StartArea().Width / _selector.ColumnCount));
            Invalidate();
            return;
        }

        if (_endSelector is not null && _endSelector.HandleClick(e.Location, EndArea(), out _))
        {
            _editingEnd = true;
            var area = EndArea();
            _activeColumn = ElMath.Clamp((int)((e.Location.X - area.X) / (area.Width / _endSelector.ColumnCount)), 0, _endSelector.ColumnCount - 1);
            Invalidate();
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (_selector.HandleWheel(e.Location, StartArea(), e.Delta))
        {
            _editingEnd = false;
            Invalidate();
            return;
        }

        if (_endSelector is not null && _endSelector.HandleWheel(e.Location, EndArea(), e.Delta))
        {
            _editingEnd = true;
            Invalidate();
        }
    }

    /// <summary>点击某一列某一行的测试辅助：按给定列值设置时间。</summary>
    public void SelectColumn(int column, int value)
    {
        _selector.SetPart(column, value);
        Invalidate();
    }

    private RectangleF ConfirmRect { get; set; }

    private RectangleF NowRect { get; set; }

    private RectangleF StartArea()
    {
        var size = _selector.PreferredSize;
        return new RectangleF(0, 0, size.Width, Math.Max(1, size.Height));
    }

    private RectangleF EndArea()
    {
        var size = _selector.PreferredSize;
        var start = StartArea();
        return new RectangleF(start.Right + PxF(GapDip), 0, size.Width, Math.Max(1, size.Height));
    }

    private int Px(float dip) => Math.Max(1, (int)Math.Round(dip * _scale));

    private float PxF(float dip) => dip * _scale;
}
