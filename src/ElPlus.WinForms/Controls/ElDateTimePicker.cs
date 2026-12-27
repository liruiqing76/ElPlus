using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 日期时间选择器，对应 Element Plus <c>el-date-picker type="datetime"</c>。
/// 浮层左侧为日历、右侧为时 / 分 / 秒滚动列，底部提供「此刻 / 确定」。
/// </summary>
public class ElDateTimePicker : ElControlBase, IElWinFormControl
{
    private DateTime? _value;
    private string _placeholder = string.Empty;
    private string? _format;
    private DayOfWeek _firstDayOfWeek = DayOfWeek.Monday;
    private bool _clearable = true;
    private bool _invalid;
    private Func<DateTime, bool>? _disabledDate;
    private DateTimePanel? _panel;
    private bool _popupOpen;
    private RectangleF _clearRect;
    private bool _initialCaptured;
    private DateTime? _initialValue;

    /// <summary>初始化日期时间选择器。</summary>
    public ElDateTimePicker()
    {
        Size = new Size(220, 32);
        AccessibleRole = AccessibleRole.ComboBox;
    }

    /// <summary>当前日期时间值；null 表示未选择，默认 null。</summary>
    [DefaultValue(null)]
    public DateTime? Value
    {
        get => _value;
        set
        {
            var normalized = value is null ? (DateTime?)null : Normalize(value.Value);
            if (Nullable.Equals(normalized, _value))
            {
                return;
            }

            _value = normalized;
            if (_panel is not null && _value is not null)
            {
                _panel.SetValue(_value.Value);
            }

            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>占位文本，默认取 <see cref="ElWinLocale"/> 对应文案（中文为“请选择日期时间”）。</summary>
    [DefaultValue("")]
    public string Placeholder
    {
        get => _placeholder.Length > 0 ? _placeholder : ElWinLocale.Current.DateTimePlaceholderText;
        set
        {
            _placeholder = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>自定义显示格式；null 使用 yyyy-MM-dd HH:mm:ss。</summary>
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

    /// <summary>当前生效的显示格式。</summary>
    [Browsable(false)]
    public string EffectiveFormat => string.IsNullOrWhiteSpace(_format) ? ElDateEngine.DateTimeFormat : _format!;

    /// <summary>当前显示文本（空值时为空字符串）。</summary>
    [Browsable(false)]
    public string DisplayText => _value is null ? string.Empty : ElDateEngine.Format(_value.Value, ElDatePickerType.DateTime, _format);

    /// <summary>值变化时触发。</summary>
    public event EventHandler? ValueChanged;

    /// <summary>清空当前值。</summary>
    public void Clear() => Value = null;

    /// <summary>打开日期时间浮层。</summary>
    public void OpenPanel()
    {
        if (_popupOpen || !Enabled || !IsHandleCreated || FindForm() is null)
        {
            return;
        }

        var panel = new DateTimePanel(Theme, DpiScale, _value, _firstDayOfWeek, _disabledDate, EffectiveFormat.IndexOf("s", StringComparison.Ordinal) >= 0 || EffectiveFormat.IndexOf("S", StringComparison.Ordinal) >= 0);
        panel.DateTimeSelected += OnPanelDateTimeSelected;
        _panel = panel;
        _popupOpen = true;
        Invalidate();
        ElWinOverlayManager.ShowPopover(this, panel, null, OverlayPlacement.BottomStart, OnPanelClosed);
    }

    /// <summary>关闭日期时间浮层（若当前由本控件打开）。</summary>
    public void ClosePanel()
    {
        if (_popupOpen)
        {
            ElWinOverlayManager.HidePopover();
        }
    }

    /// <summary>切换日期时间浮层打开 / 关闭。</summary>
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

    /// <summary>尝试解析日期时间文本并写入 <see cref="Value"/>。</summary>
    /// <param name="text">日期时间文本。</param>
    /// <returns>解析成功返回 true；失败不修改当前值。</returns>
    public bool TrySetText(string? text)
    {
        if (!ElDateEngine.TryParse(text, ElDatePickerType.DateTime, _format, out var parsed))
        {
            return false;
        }

        Value = parsed;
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
        Value = _initialValue;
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

        if (_clearable && _value is not null && !_clearRect.IsEmpty && _clearRect.Contains(e.Location))
        {
            Clear();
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
        var iconWidth = ScaleDip(26);
        var showClear = Clearable && _value is not null && !disabled && (IsHover || focused);
        var clearWidth = showClear ? ScaleDip(20) : 0;
        var textRight = bounds.Right - iconWidth - clearWidth;
        var text = DisplayText;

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
                Placeholder,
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
        var penWidth = Math.Max(1f, 1.1f * DpiScale);
        ElPainter.DrawRounded(g, rect, ScaleF(2), color, penWidth);
        using var pen = new Pen(color, penWidth);
        var lineY = rect.Y + size * 0.36f;
        g.DrawLine(pen, rect.Left + 1, lineY, rect.Right - 1, lineY);
        g.DrawLine(pen, rect.Left + size * 0.3f, rect.Y, rect.Left + size * 0.3f, rect.Y + size * 0.22f);
        g.DrawLine(pen, rect.Right - size * 0.3f, rect.Y, rect.Right - size * 0.3f, rect.Y + size * 0.22f);
        var center = new PointF(rect.X + size * 0.5f, rect.Y + size * 0.66f);
        g.DrawLine(pen, center.X, center.Y, center.X, rect.Y + size * 0.5f);
        g.DrawLine(pen, center.X, center.Y, rect.X + size * 0.66f, center.Y);
    }

    private void OnPanelDateTimeSelected(DateTime value)
    {
        Value = value;
        ElWinOverlayManager.HidePopover();
    }

    private void OnPanelClosed()
    {
        if (_panel is not null)
        {
            _panel.DateTimeSelected -= OnPanelDateTimeSelected;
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

    private static DateTime Normalize(DateTime value) =>
        new(value.Year, value.Month, value.Day, value.Hour, value.Minute, value.Second);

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

/// <summary>日期时间浮层内容：左侧日历 + 右侧时间列 + 「此刻 / 确定」。</summary>
internal sealed class DateTimePanel : Control
{
    private const int FooterDip = 36;

    private readonly ElWinTheme _theme;
    private readonly float _scale;
    private readonly TimeSelector _selector;
    private DateTime _pendingDate;

    public DateTimePanel(
        ElWinTheme theme,
        float scale,
        DateTime? initial,
        DayOfWeek firstDayOfWeek,
        Func<DateTime, bool>? disabledDate,
        bool showSeconds)
    {
        _theme = theme;
        _scale = scale <= 0 ? 1f : scale;
        _pendingDate = (initial ?? ElClock.Today).Date;
        DatePanel = new DatePanel(theme, _scale, ElDatePickerType.Date, _pendingDate, firstDayOfWeek, disabledDate, false)
        {
            Location = Point.Empty,
        };
        DatePanel.DateSelected += OnDatePicked;
        Controls.Add(DatePanel);
        _selector = new TimeSelector(_scale, showSeconds) { Value = initial?.TimeOfDay ?? TimeSpan.Zero };
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw,
            true);
        BackColor = theme.Color("BgOverlay");
        TabStop = true;
        var preferred = GetPreferredSize(Size.Empty);
        Size = preferred;
    }

    /// <summary>左侧日历面板。</summary>
    public DatePanel DatePanel { get; }

    /// <summary>右侧时间列选择器。</summary>
    public TimeSelector Selector => _selector;

    /// <summary>当前待确认的日期时间。</summary>
    public DateTime PendingValue => _pendingDate.Date + _selector.Value;

    /// <summary>点击「确定」时触发。</summary>
    public event Action<DateTime>? DateTimeSelected;

    public override Size GetPreferredSize(Size proposedSize)
    {
        var dateSize = DatePanel.PreferredSize;
        var timeSize = _selector.PreferredSize;
        var timeWidth = Math.Max(timeSize.Width, Px(112));
        var width = dateSize.Width + Px(8) + timeWidth;
        var height = Math.Max(dateSize.Height, timeSize.Height + Px(FooterDip));
        return new Size(width, height);
    }

    /// <summary>设置待确认的日期时间。</summary>
    public void SetValue(DateTime value)
    {
        _pendingDate = value.Date;
        _selector.Value = TimeSelector.Normalize(value.TimeOfDay);
        DatePanel.SetSelected(_pendingDate);
        Invalidate();
    }

    /// <summary>选择日期（保持当前时间部分）。</summary>
    public void PickDate(DateTime date)
    {
        _pendingDate = date.Date;
        DatePanel.SetSelected(_pendingDate);
        Invalidate();
    }

    /// <summary>设置待确认的时间部分。</summary>
    public void SetTime(TimeSpan time)
    {
        _selector.Value = TimeSelector.Normalize(time);
        Invalidate();
    }

    /// <summary>点击「此刻」：日期与时间均设为当前系统时间（按注入时钟）。</summary>
    public void ClickNow()
    {
        var now = ElClock.Now;
        _pendingDate = now.Date;
        _selector.Value = TimeSelector.Normalize(now.TimeOfDay);
        DatePanel.SetSelected(_pendingDate);
        Invalidate();
    }

    /// <summary>确认当前日期时间并触发 <see cref="DateTimeSelected"/>。</summary>
    public void Confirm() => DateTimeSelected?.Invoke(PendingValue);

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.Clear(_theme.Color("BgOverlay"));

        var timeLeft = DatePanel.Width + PxF(8);
        var timeWidth = Width - timeLeft;
        using var divider = new Pen(_theme.Color("BorderLight"), 1f);
        g.DrawLine(divider, timeLeft - PxF(4), PxF(8), timeLeft - PxF(4), Height - PxF(8));

        _selector.Render(g, TimeArea(), _theme);
        var footerTop = Height - PxF(FooterDip);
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

        if (_selector.HandleClick(e.Location, TimeArea(), out _))
        {
            Invalidate();
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (_selector.HandleWheel(e.Location, TimeArea(), e.Delta))
        {
            Invalidate();
        }
    }

    private RectangleF ConfirmRect { get; set; }

    private RectangleF NowRect { get; set; }

    private void OnDatePicked(DateTime date)
    {
        _pendingDate = date.Date;
        DatePanel.SetSelected(_pendingDate);
        Invalidate();
    }

    private RectangleF TimeArea()
    {
        var left = DatePanel.Width + PxF(8);
        var size = _selector.PreferredSize;
        return new RectangleF(left, 0, Math.Max(1, Width - left), Math.Max(1, size.Height));
    }

    private int Px(float dip) => Math.Max(1, (int)Math.Round(dip * _scale));

    private float PxF(float dip) => dip * _scale;
}
