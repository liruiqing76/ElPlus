using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 日历，对应 Element Plus 的 <c>el-calendar</c>。
/// 展示整月日期网格（复用 Core <see cref="ElDateEngine"/> 与 <see cref="ElClock"/>），支持翻月、回到今天、
/// 禁用日期与键盘方向键切换选中日期，Enter / Space 确认当前选中日期并触发 <see cref="DateSelected"/>。
/// </summary>
public class ElCalendar : ElControlBase
{
    private DateTime _value;
    private DateTime _viewDate;
    private Func<DateTime, bool>? _disabledDate;
    private DayOfWeek _firstDayOfWeek = DayOfWeek.Monday;
    private readonly List<RectangleF> _cellRects = new();
    private RectangleF _prevRect;
    private RectangleF _nextRect;
    private RectangleF _todayRect;
    private int _hoverCell = -1;
    private int _hoverButton = -1;
    private DateTime? _endValue;
    private bool _range;
    private ElCalendarView _view = ElCalendarView.Month;

    /// <summary>初始化日历，默认选中并展示通过 <see cref="ElClock"/> 取得的今天。</summary>
    public ElCalendar()
    {
        Size = new Size(420, 340);
        AccessibleRole = AccessibleRole.Table;
        _value = ElClock.Today.Date;
        _viewDate = new DateTime(_value.Year, _value.Month, 1);
    }

    /// <summary>当前选中的日期（时间部分归一为 00:00:00）；默认是构造时 <see cref="ElClock.Today"/>。</summary>
    [DefaultValue(typeof(DateTime), "2000-01-01")]
    public DateTime Value
    {
        get => _value;
        set
        {
            var normalized = value.Date;
            if (_value == normalized)
            {
                return;
            }

            _value = normalized;
            _viewDate = new DateTime(normalized.Year, normalized.Month, 1);
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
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

    /// <summary>范围选择的结束日期（仅 <see cref="Range"/> 为 true 时使用），默认 null；对齐 WPF ElCalendar.EndValue。</summary>
    [DefaultValue(null)]
    public DateTime? EndValue
    {
        get => _endValue;
        set
        {
            _endValue = value?.Date;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>是否开启范围选择；为 true 时 <see cref="Value"/> 为起点、<see cref="EndValue"/> 为终点，默认 false；对齐 WPF ElCalendar.Range。</summary>
    [DefaultValue(false)]
    public bool Range
    {
        get => _range;
        set
        {
            _range = value;
            if (!value)
            {
                _endValue = null;
            }

            Invalidate();
        }
    }

    /// <summary>当前视图级别，默认 <see cref="ElCalendarView.Month"/>；对齐 WPF ElCalendar.View。</summary>
    [DefaultValue(ElCalendarView.Month)]
    public ElCalendarView View
    {
        get => _view;
        set
        {
            _view = value;
            _hoverCell = -1;
            Invalidate();
        }
    }

    /// <summary>当前月视图对应的日期（当月 1 日）。</summary>
    [Browsable(false)]
    public DateTime ViewDate => _viewDate;

    /// <summary>当前月视图标题，格式由当前语言包决定（中文为“yyyy 年 M 月”）。</summary>
    [Browsable(false)]
    public string HeaderText => _view switch
    {
        ElCalendarView.Year => ElWinLocale.Current.CalendarYear(_viewDate.Year),
        ElCalendarView.Decade => $"{_viewDate.Year / 12 * 12} - {_viewDate.Year / 12 * 12 + 11}",
        _ => ElWinLocale.Current.CalendarYearMonth(_viewDate.Year, _viewDate.Month),
    };

    /// <summary>当前月视图的 42 个日期单元格（含前后月补位）。</summary>
    [Browsable(false)]
    public IReadOnlyList<ElDateCell> Cells =>
        ElDateEngine.BuildDateCells(_viewDate, _firstDayOfWeek, _value, _range ? _endValue : null, _disabledDate, ElClock.Today);

    /// <summary>按当前周起始日排列的 7 个星期标题。</summary>
    [Browsable(false)]
    public IReadOnlyList<string> WeekDays
    {
        get
        {
            var names = ElWinLocale.Current.WeekDayNames;
            return Enumerable.Range(0, 7).Select(i => names[((int)_firstDayOfWeek + i) % 7]).ToList();
        }
    }

    /// <summary>用户选择日期（点击单元格、点击今天或键盘切换）时触发。</summary>
    public event EventHandler? DateSelected;

    /// <summary>选中日期值变化时触发（包括外部赋值）。</summary>
    public event EventHandler? ValueChanged;

    /// <summary>切换到上一月视图。</summary>
    public void PreviousMonth()
    {
        _viewDate = _view == ElCalendarView.Month ? _viewDate.AddMonths(-1) : _viewDate.AddYears(-1);
        _hoverCell = -1;
        Invalidate();
    }

    /// <summary>切换到下一月视图。</summary>
    public void NextMonth()
    {
        _viewDate = _view == ElCalendarView.Month ? _viewDate.AddMonths(1) : _viewDate.AddYears(1);
        _hoverCell = -1;
        Invalidate();
    }

    /// <summary>回到今天所在月份；今天未被禁用时同时选中今天并触发事件。</summary>
    public void GoToToday()
    {
        var today = ElClock.Today.Date;
        _viewDate = new DateTime(today.Year, today.Month, 1);
        if (!ElDateEngine.IsDisabled(today, _disabledDate))
        {
            ApplyValue(today, true);
        }
        else
        {
            Invalidate();
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var cell = HitCell(e.Location);
        var button = HitButton(e.Location);
        if (cell != _hoverCell || button != _hoverButton)
        {
            _hoverCell = cell;
            _hoverButton = button;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverCell != -1 || _hoverButton != -1)
        {
            _hoverCell = -1;
            _hoverButton = -1;
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!Enabled || e.Button != MouseButtons.Left)
        {
            return;
        }

        if (_prevRect.Contains(e.Location))
        {
            PreviousMonth();
            return;
        }

        if (_nextRect.Contains(e.Location))
        {
            NextMonth();
            return;
        }

        if (_todayRect.Contains(e.Location))
        {
            GoToToday();
            return;
        }

        var cellIndex = HitCell(e.Location);
        var cells = Cells;
        if (cellIndex >= 0 && cellIndex < cells.Count)
        {
            var cell = cells[cellIndex];
            if (!cell.IsDisabled)
            {
                ApplyValue(cell.Date.Date, true);
            }
        }

        if (_view != ElCalendarView.Month)
        {
            var slot = HitCell(e.Location);
            if (slot >= 0 && slot < 12)
            {
                if (_view == ElCalendarView.Year)
                {
                    _viewDate = new DateTime(_viewDate.Year, slot + 1, 1);
                }
                else
                {
                    var decadeStart = _viewDate.Year / 12 * 12;
                    _viewDate = new DateTime(decadeStart + slot, 1, 1);
                }

                _view = _view == ElCalendarView.Year ? ElCalendarView.Month : ElCalendarView.Year;
                Invalidate();
            }
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!Enabled)
        {
            return;
        }

        DateTime? target = e.KeyCode switch
        {
            Keys.Left => _value.AddDays(-1),
            Keys.Right => _value.AddDays(1),
            Keys.Up => _value.AddDays(-7),
            Keys.Down => _value.AddDays(7),
            Keys.PageUp => _value.AddMonths(-1),
            Keys.PageDown => _value.AddMonths(1),
            Keys.Enter or Keys.Space => _value,
            _ => null,
        };
        if (target is null)
        {
            return;
        }

        e.Handled = true;
        if (!ElDateEngine.IsDisabled(target.Value, _disabledDate))
        {
            ApplyValue(target.Value.Date, true);
        }
    }

    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.PageUp or Keys.PageDown or Keys.Enter or Keys.Space
        || base.IsInputKey(keyData);

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var disabled = !Enabled;
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase) + 2);
        ElPainter.FillRounded(g, bounds, radius, disabled ? theme.Color("DisabledBg") : theme.Color("BgBase"));
        ElPainter.DrawRounded(g, bounds, radius, theme.Color("BorderLight"), 1f);

        var pad = ScaleF(10);
        var inner = RectangleF.Inflate(bounds, -pad, -pad);
        if (inner.Width <= 0 || inner.Height <= 0)
        {
            return;
        }

        var headerH = ScaleF(40);
        var weekH = ScaleF(26);
        DrawHeader(g, theme, inner, headerH, disabled);

        if (_view != ElCalendarView.Month)
        {
            RenderOverviewGrid(g, theme, inner, headerH, disabled);
            return;
        }

        var cells = Cells;
        var weekTop = inner.Y + headerH;
        var weekFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
        string[] dayNames = WeekDays.ToArray();
        var colWidth = inner.Width / 7f;
        for (var i = 0; i < 7; i++)
        {
            var rect = new RectangleF(inner.X + i * colWidth, weekTop, colWidth, weekH);
            ElPainter.DrawText(
                g,
                dayNames[i],
                Rectangle.Round(rect),
                weekFont,
                theme.Color("TextSecondary"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }

        var gridTop = weekTop + weekH + ScaleF(2);
        var rowHeight = Math.Max(1f, (inner.Bottom - gridTop) / 6f);
        _cellRects.Clear();
        var baseFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        var boldFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Bold, DpiScale);

        for (var i = 0; i < cells.Count; i++)
        {
            var cell = cells[i];
            var row = i / 7;
            var col = i % 7;
            var rect = new RectangleF(inner.X + col * colWidth, gridTop + row * rowHeight, colWidth, rowHeight);
            var innerCell = RectangleF.Inflate(rect, -ScaleF(2), -ScaleF(2));
            _cellRects.Add(innerCell);
            var isSelected = cell.IsSelected;
            var cellDisabled = disabled || cell.IsDisabled;
            if (isSelected)
            {
                ElPainter.FillRounded(g, innerCell, ScaleF(6), cellDisabled ? theme.Color("DisabledBorder") : theme.Color("Primary"));
            }
            else if (cell.IsToday)
            {
                ElPainter.DrawRounded(g, innerCell, ScaleF(6), theme.Color("Primary"), Math.Max(1f, DpiScale));
            }
            else if (i == _hoverCell && !cellDisabled)
            {
                ElPainter.FillRounded(g, innerCell, ScaleF(6), theme.Color("Fill"));
            }

            var textColor = cellDisabled
                ? theme.Color("DisabledText")
                : isSelected
                    ? theme.Color("White")
                    : cell.IsCurrent
                        ? cell.IsToday ? theme.Color("Primary") : theme.Color("TextRegular")
                        : theme.Color("TextPlaceholder");
            ElPainter.DrawText(
                g,
                cell.Label,
                Rectangle.Round(rect),
                isSelected || cell.IsToday ? boldFont : baseFont,
                textColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    private void DrawHeader(Graphics g, ElWinTheme theme, RectangleF inner, float headerH, bool disabled)
    {
        var titleFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeMedium), FontStyle.Bold, DpiScale);
        var buttonH = ScaleF(26);
        var buttonY = inner.Y + (headerH - buttonH) / 2f;
        var todayW = ScaleF(44);
        _todayRect = new RectangleF(inner.Right - todayW, buttonY, todayW, buttonH);
        var navSize = ScaleF(26);
        _nextRect = new RectangleF(_todayRect.X - ScaleF(6) - navSize, buttonY, navSize, buttonH);
        _prevRect = new RectangleF(_nextRect.X - ScaleF(2) - navSize, buttonY, navSize, buttonH);

        ElPainter.DrawText(
            g,
            HeaderText,
            Rectangle.Round(new RectangleF(inner.X, inner.Y, Math.Max(0, _prevRect.X - inner.X - ScaleF(6)), headerH)),
            titleFont,
            disabled ? theme.Color("DisabledText") : theme.Color("TextPrimary"),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

        var smallFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
        ElPainter.DrawText(
            g,
            ElWinLocale.Current.TodayText,
            Rectangle.Round(_todayRect),
            smallFont,
            disabled ? theme.Color("DisabledText") : _hoverButton == 2 ? theme.Color("Primary") : theme.Color("TextRegular"),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

        var penColor = disabled ? theme.Color("DisabledText") : theme.Color("TextSecondary");
        DrawChevron(g, new Pen(_hoverButton == 0 ? theme.Color("Primary") : penColor, Math.Max(1f, 1.5f * DpiScale)), _prevRect, false);
        DrawChevron(g, new Pen(_hoverButton == 1 ? theme.Color("Primary") : penColor, Math.Max(1f, 1.5f * DpiScale)), _nextRect, true);
    }

    private void RenderOverviewGrid(Graphics g, ElWinTheme theme, RectangleF inner, float headerH, bool disabled)
    {
        var gridTop = inner.Y + headerH + ScaleF(6);
        var colWidth = inner.Width / 4f;
        var rowHeight = Math.Max(1f, (inner.Bottom - gridTop) / 3f);
        _cellRects.Clear();
        var font = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        var boldFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Bold, DpiScale);
        var decadeStart = _viewDate.Year / 12 * 12;

        for (var i = 0; i < 12; i++)
        {
            var row = i / 4;
            var col = i % 4;
            var rect = new RectangleF(inner.X + col * colWidth, gridTop + row * rowHeight, colWidth, rowHeight);
            var cellRect = RectangleF.Inflate(rect, -ScaleF(3), -ScaleF(3));
            _cellRects.Add(cellRect);
            var label = _view == ElCalendarView.Year ? ElWinLocale.Current.CalendarMonth(i + 1) : $"{decadeStart + i}";
            var isActive = _view == ElCalendarView.Year
                ? _viewDate.Year == _value.Year && i + 1 == _value.Month
                : decadeStart + i == _value.Year;
            if (isActive)
            {
                ElPainter.FillRounded(g, cellRect, ScaleF(6), disabled ? theme.Color("DisabledBorder") : theme.Color("Primary"));
            }
            else if (i == _hoverCell && !disabled)
            {
                ElPainter.FillRounded(g, cellRect, ScaleF(6), theme.Color("Fill"));
            }

            ElPainter.DrawText(
                g,
                label,
                Rectangle.Round(rect),
                isActive ? boldFont : font,
                disabled ? theme.Color("DisabledText") : isActive ? theme.Color("White") : theme.Color("TextRegular"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    private void DrawChevron(Graphics g, Pen pen, RectangleF rect, bool pointRight)
    {
        using (pen)
        {
            pen.StartCap = System.Drawing.Drawing2D.LineCap.Round;
            pen.EndCap = System.Drawing.Drawing2D.LineCap.Round;
            var cx = rect.X + rect.Width / 2f;
            var cy = rect.Y + rect.Height / 2f;
            var halfW = rect.Width * 0.16f;
            var halfH = rect.Height * 0.22f;
            var dx = pointRight ? halfW : -halfW;
            g.DrawLines(pen, new[]
            {
                new PointF(cx - dx, cy - halfH),
                new PointF(cx + dx, cy),
                new PointF(cx - dx, cy + halfH),
            });
        }
    }

    private void ApplyValue(DateTime date, bool fromUser)
    {
        var normalized = date.Date;
        if (_range && _endValue is null && _value != normalized && normalized > _value)
        {
            _endValue = normalized;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
            if (fromUser)
            {
                DateSelected?.Invoke(this, EventArgs.Empty);
            }

            return;
        }

        var changed = _value != normalized;
        _value = normalized;
        if (_range)
        {
            _endValue = null;
        }

        _viewDate = new DateTime(normalized.Year, normalized.Month, 1);
        Invalidate();
        if (changed)
        {
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }

        if (fromUser)
        {
            DateSelected?.Invoke(this, EventArgs.Empty);
        }
    }

    private int HitCell(Point point)
    {
        for (var i = 0; i < _cellRects.Count; i++)
        {
            if (_cellRects[i].Contains(point))
            {
                return i;
            }
        }

        return -1;
    }

    private int HitButton(Point point)
    {
        if (_prevRect.Contains(point))
        {
            return 0;
        }

        if (_nextRect.Contains(point))
        {
            return 1;
        }

        return _todayRect.Contains(point) ? 2 : -1;
    }
}
