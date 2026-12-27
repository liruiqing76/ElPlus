using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 固定步长时间选择器，对应 Element Plus 的 <c>el-time-select</c>。
/// 按 <see cref="Start"/> / <see cref="End"/> / <see cref="Step"/> 生成候选时间列表，
/// 浮层经 <see cref="ElWinOverlayManager"/> 创建并支持滚轮滚动与点击选择。
/// </summary>
public class ElTimeSelect : ElControlBase, IElWinFormControl
{
    private TimeSpan? _value;
    private TimeSpan _start = new(9, 0, 0);
    private TimeSpan _end = new(18, 0, 0);
    private TimeSpan _step = new(0, 30, 0);
    private string _format = "HH:mm";
    private string _placeholder = string.Empty;
    private bool _clearable = true;
    private bool _invalid;
    private bool _editable = true;
    private string? _minTime;
    private string? _maxTime;
    private string? _valueFormat;
    private TimeSelectPanel? _panel;
    private bool _popupOpen;
    private RectangleF _clearRect;
    private bool _initialCaptured;
    private TimeSpan? _initialValue;

    /// <summary>初始化时间选择器。</summary>
    public ElTimeSelect()
    {
        Size = new Size(200, 32);
        AccessibleRole = AccessibleRole.ComboBox;
    }

    /// <summary>当前选中的时间；null 表示未选择，默认 null。写入时钳制到 00:00:00–23:59:59。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public TimeSpan? Value
    {
        get => _value;
        set
        {
            var normalized = value is null ? (TimeSpan?)null : TimeSelector.Normalize(value.Value);
            if (Nullable.Equals(normalized, _value))
            {
                return;
            }

            _value = normalized;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>起始时间，默认 09:00:00。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public TimeSpan Start
    {
        get => _start;
        set
        {
            _start = TimeSelector.Normalize(value);
            Invalidate();
        }
    }

    /// <summary>结束时间，默认 18:00:00。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public TimeSpan End
    {
        get => _end;
        set
        {
            _end = TimeSelector.Normalize(value);
            Invalidate();
        }
    }

    /// <summary>步进间隔，默认 30 分钟；小于等于 0 时 <see cref="BuildOptions"/> 返回空列表。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public TimeSpan Step
    {
        get => _step;
        set
        {
            _step = value;
            Invalidate();
        }
    }

    /// <summary>时间显示格式，默认“HH:mm”。</summary>
    [DefaultValue("HH:mm")]
    public string Format
    {
        get => _format;
        set
        {
            _format = string.IsNullOrWhiteSpace(value) ? "HH:mm" : value;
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

    /// <summary>可选时间下限（含），格式 HH:mm 或 HH:mm:ss；null 表示不限制，默认 null。</summary>
    [DefaultValue(null)]
    public string? MinTime
    {
        get => _minTime;
        set
        {
            _minTime = string.IsNullOrWhiteSpace(value) ? null : value;
            Invalidate();
        }
    }

    /// <summary>可选时间上限（含），格式 HH:mm 或 HH:mm:ss；null 表示不限制，默认 null。</summary>
    [DefaultValue(null)]
    public string? MaxTime
    {
        get => _maxTime;
        set
        {
            _maxTime = string.IsNullOrWhiteSpace(value) ? null : value;
            Invalidate();
        }
    }

    /// <summary>是否允许手工编辑，默认 true；WinForms 端选择器不支持直接键入，保留 API 用于对齐 Element Plus。</summary>
    [DefaultValue(true)]
    public bool Editable
    {
        get => _editable;
        set
        {
            _editable = value;
            Invalidate();
        }
    }

    /// <summary>绑定值格式化字符串；设置后 <see cref="FormattedValue"/> 按它输出，默认 null。</summary>
    [DefaultValue(null)]
    public string? ValueFormat
    {
        get => _valueFormat;
        set
        {
            _valueFormat = string.IsNullOrWhiteSpace(value) ? null : value;
            Invalidate();
        }
    }

    /// <summary>当前显示文本；未选时为空字符串。</summary>
    [Browsable(false)]
    public string DisplayText => _value is null ? string.Empty : ElTimeEngine.Format(_value.Value, Format);

    /// <summary>按 <see cref="ValueFormat"/>（未设置时按 <see cref="Format"/>）格式化后的值文本（只读）；未选中时为空字符串。</summary>
    [Browsable(false)]
    public string FormattedValue => _value is null ? string.Empty : ElTimeEngine.Format(_value.Value, _valueFormat ?? Format);

    /// <summary>当前是否存在选中值（只读）。</summary>
    [Browsable(false)]
    public bool HasSelection => _value is not null;

    /// <summary>下拉面板是否打开，默认 false；设置 true 打开、false 关闭。</summary>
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

    /// <summary>按 Start / End / Step 生成候选时间列表（含两端，当 Start 与 End 可被 Step 整除时包含 End）。</summary>
    public IReadOnlyList<TimeSpan> BuildOptions()
    {
        var result = new List<TimeSpan>();
        if (_step <= TimeSpan.Zero || _end < _start)
        {
            return result;
        }

        TimeSpan? min = ElTimeEngine.TryParse(_minTime, out var parsedMin) ? parsedMin : null;
        TimeSpan? max = ElTimeEngine.TryParse(_maxTime, out var parsedMax) ? parsedMax : null;
        for (var current = _start; current <= _end; current += _step)
        {
            if ((min is not null && current < min.Value) || (max is not null && current > max.Value))
            {
                continue;
            }

            result.Add(current);
            if (result.Count >= 10000)
            {
                break;
            }
        }

        return result;
    }

    /// <summary>清空当前选择。</summary>
    public void ClearSelection() => Value = null;

    /// <summary>尝试解析时间文本并写入 <see cref="Value"/>。</summary>
    /// <param name="text">时间文本，如 09:30。</param>
    /// <returns>解析成功返回 true；失败不修改当前值。</returns>
    public bool TrySetText(string? text)
    {
        if (!ElTimeEngine.TryParse(text, out var parsed))
        {
            return false;
        }

        Value = parsed;
        return true;
    }

    /// <summary>打开候选时间浮层。</summary>
    public void OpenPanel()
    {
        if (_popupOpen || !Enabled || !IsHandleCreated || FindForm() is null)
        {
            return;
        }

        var options = BuildOptions();
        if (options.Count == 0)
        {
            return;
        }

        var width = Math.Max(ScaleDip(160), Width - ScaleDip(24));
        var panel = new TimeSelectPanel(Theme, DpiScale, options, _value, Format, width);
        panel.TimeSelected += OnPanelTimeSelected;
        _panel = panel;
        _popupOpen = true;
        Invalidate();
        ElWinOverlayManager.ShowPopover(this, panel, null, OverlayPlacement.BottomStart, OnPanelClosed);
    }

    /// <summary>关闭候选时间浮层（若当前由本控件打开）。</summary>
    public void ClosePanel()
    {
        if (_popupOpen)
        {
            ElWinOverlayManager.HidePopover();
        }
    }

    /// <summary>切换候选时间浮层打开 / 关闭。</summary>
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

    object? IElWinFormControl.GetFormValue()
    {
        CaptureInitial();
        return _value;
    }

    void IElWinFormControl.ResetFormValue()
    {
        CaptureInitial();
        Value = _initialValue;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        CaptureInitial();
        ApplyTokenHeight();
    }

    protected override void OnControlSizeChanged() => ApplyTokenHeight();

    protected override void OnThemeChanged()
    {
        ApplyTokenHeight();
        base.OnThemeChanged();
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

        if (_clearable && _value is not null && !_clearRect.IsEmpty && _clearRect.Contains(e.Location))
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

        if (e.KeyCode == Keys.Escape && _popupOpen)
        {
            ClosePanel();
            e.Handled = true;
            return;
        }

        if (e.KeyCode == Keys.Down && e.Alt)
        {
            TogglePanel();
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
        var arrowWidth = ScaleDip(22);
        var showClear = Clearable && _value is not null && !disabled && (IsHover || focused);
        var clearWidth = showClear ? ScaleDip(20) : 0;
        var textRight = bounds.Right - arrowWidth - clearWidth;
        using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        var text = DisplayText;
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
                Placeholder,
                textRect,
                font,
                theme.Color("TextPlaceholder"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }

        if (showClear)
        {
            _clearRect = new RectangleF(bounds.Right - arrowWidth - ScaleDip(18), bounds.Y + (bounds.Height - ScaleDip(18)) / 2f, ScaleDip(18), ScaleDip(18));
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

        var arrowRect = new RectangleF(bounds.Right - arrowWidth, bounds.Y, arrowWidth, bounds.Height);
        using var arrowFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        ElPainter.DrawText(
            g,
            _popupOpen ? "▴" : "▾",
            Rectangle.Round(arrowRect),
            arrowFont,
            disabled ? theme.Color("DisabledText") : theme.Color("TextSecondary"),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

        if (Focused && ShowFocusCues && Enabled)
        {
            ElPainter.DrawFocusRing(g, RectangleF.Inflate(bounds, -1, -1), Math.Max(0, radius - 1), theme.Color("PrimaryLight5"), ScaleF(1.5f));
        }
    }

    private void OnPanelTimeSelected(TimeSpan value)
    {
        Value = value;
        ElWinOverlayManager.HidePopover();
    }

    private void OnPanelClosed()
    {
        if (_panel is not null)
        {
            _panel.TimeSelected -= OnPanelTimeSelected;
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

    private void ApplyTokenHeight()
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        Height = ScaleDip((float)Theme.ControlHeight(EffectiveSize));
    }

    private void CaptureInitial()
    {
        if (_initialCaptured)
        {
            return;
        }

        _initialCaptured = true;
        _initialValue = _value;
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

/// <summary>固定步长时间列表浮层：最多同时显示 8 行，支持滚轮滚动与点击选择。</summary>
internal sealed class TimeSelectPanel : Control
{
    private const int RowDip = 32;
    private const int PadDip = 4;
    private const int MaxVisibleRows = 8;

    private readonly ElWinTheme _theme;
    private readonly float _scale;
    private readonly IReadOnlyList<TimeSpan> _options;
    private readonly string _format;
    private readonly int _selectedIndex;
    private readonly List<RectangleF> _rowRects = new();
    private int _offset;
    private int _hoverIndex = -1;

    public TimeSelectPanel(ElWinTheme theme, float scale, IReadOnlyList<TimeSpan> options, TimeSpan? selected, string format, int width)
    {
        _theme = theme;
        _scale = scale <= 0 ? 1f : scale;
        _options = options;
        _format = string.IsNullOrWhiteSpace(format) ? "HH:mm" : format;
        _selectedIndex = selected is null ? -1 : IndexOf(selected.Value);
        if (_selectedIndex >= MaxVisibleRows)
        {
            _offset = _selectedIndex - MaxVisibleRows + 1;
        }

        Width = Math.Max(1, width);
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw,
            true);
        BackColor = theme.Color("BgOverlay");
        TabStop = true;
        Height = GetPreferredSize(Size.Empty).Height;
    }

    /// <summary>候选时间列表。</summary>
    public IReadOnlyList<TimeSpan> Options => _options;

    /// <summary>用户选择某个时间时触发。</summary>
    public event Action<TimeSpan>? TimeSelected;

    public override Size GetPreferredSize(Size proposedSize)
    {
        var rows = Math.Min(Math.Max(1, _options.Count), MaxVisibleRows);
        return new Size(Math.Max(1, Width), Px(PadDip * 2 + RowDip * rows));
    }

    /// <summary>按索引选择候选时间（越界忽略），触发 <see cref="TimeSelected"/>。</summary>
    public void SelectAt(int index)
    {
        if (index < 0 || index >= _options.Count)
        {
            return;
        }

        TimeSelected?.Invoke(_options[index]);
    }

    /// <summary>滚动可视窗口（按行）。</summary>
    public void ScrollBy(int delta)
    {
        var maxOffset = Math.Max(0, _options.Count - MaxVisibleRows);
        var next = ElMath.Clamp(_offset + delta, 0, maxOffset);
        if (next != _offset)
        {
            _offset = next;
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.Clear(_theme.Color("BgOverlay"));
        _rowRects.Clear();
        var pad = PxF(PadDip);
        var rowHeight = PxF(RowDip);
        using var font = _theme.CreateFont((float)_theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, _scale);
        using var boldFont = _theme.CreateFont((float)_theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Bold, _scale);
        var visibleRows = Math.Min(MaxVisibleRows, Math.Max(0, _options.Count - _offset));
        for (var row = 0; row < visibleRows; row++)
        {
            var index = _offset + row;
            var option = _options[index];
            var rect = new RectangleF(pad, pad + row * rowHeight, Math.Max(1, Width - pad * 2), rowHeight);
            _rowRects.Add(rect);
            var isSelected = index == _selectedIndex;
            if (isSelected)
            {
                ElPainter.FillRounded(g, RectangleF.Inflate(rect, 0, -PxF(1)), PxF(4), _theme.Color("PrimaryLight9"));
            }
            else if (index == _hoverIndex)
            {
                ElPainter.FillRounded(g, RectangleF.Inflate(rect, 0, -PxF(1)), PxF(4), _theme.Color("FillLight"));
            }

            ElPainter.DrawText(
                g,
                ElTimeEngine.Format(option, _format),
                Rectangle.Round(rect),
                isSelected ? boldFont : font,
                isSelected ? _theme.Color("Primary") : _theme.Color("TextRegular"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var index = HitRow(e.Location);
        if (index != _hoverIndex)
        {
            _hoverIndex = index;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverIndex != -1)
        {
            _hoverIndex = -1;
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        var row = HitRow(e.Location);
        if (row >= 0)
        {
            SelectAt(_offset + row);
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        ScrollBy(e.Delta > 0 ? -1 : 1);
    }

    private int IndexOf(TimeSpan value)
    {
        for (var i = 0; i < _options.Count; i++)
        {
            if (_options[i] == value)
            {
                return i;
            }
        }

        return -1;
    }

    private int HitRow(Point point)
    {
        for (var i = 0; i < _rowRects.Count; i++)
        {
            if (_rowRects[i].Contains(point))
            {
                return i;
            }
        }

        return -1;
    }

    private int Px(float dip) => Math.Max(1, (int)Math.Round(dip * _scale));

    private float PxF(float dip) => dip * _scale;
}
