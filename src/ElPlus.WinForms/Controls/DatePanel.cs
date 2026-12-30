using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>日期面板：由 <see cref="ElDatePicker"/> 与 <see cref="ElDateTimePicker"/> 放入浮层宿主，负责日历绘制与日期选择。</summary>
internal sealed class DatePanel : Control
{
    private const int HeaderDip = 36;
    private const int WeekDip = 24;
    private const int RowDip = 32;
    private const int FooterDip = 34;
    private const int PadDip = 12;
    private const int ShortcutDip = 96;

    private readonly ElWinTheme _theme;
    private readonly float _scale;
    private readonly ElDatePickerType _pickerType;
    private readonly DayOfWeek _firstDayOfWeek;
    private readonly Func<DateTime, bool>? _disabledDate;
    private readonly List<RectangleF> _cellRects = new();
    private readonly List<RectangleF> _shortcutRects = new();
    private readonly HashSet<DateTime> _selectedSet = new();
    private readonly List<ElDateShortcut> _shortcuts = new();
    private ElDatePanelView _view;
    private DateTime _viewDate;
    private DateTime? _selected;
    private DateTime? _selectedEnd;
    private bool _multiSelect;
    private IReadOnlyList<ElDateCell> _cells = Array.Empty<ElDateCell>();
    private int _hoverCell = -1;
    private int _hoverAction = -1;
    private int _hoverShortcut = -1;

    public DatePanel(
        ElWinTheme theme,
        float scale,
        ElDatePickerType pickerType,
        DateTime? selected,
        DayOfWeek firstDayOfWeek,
        Func<DateTime, bool>? disabledDate,
        bool showFooter,
        DateTime? selectedEnd = null,
        bool multiSelect = false)
    {
        _theme = theme;
        _scale = scale <= 0 ? 1f : scale;
        _pickerType = pickerType;
        _firstDayOfWeek = firstDayOfWeek;
        _disabledDate = disabledDate;
        ShowFooter = showFooter;
        _selectedEnd = selectedEnd?.Date;
        _multiSelect = multiSelect;
        _selected = selected?.Date;
        var seed = selected?.Date ?? ElClock.Today;
        _viewDate = new DateTime(seed.Year, seed.Month, 1);
        _view = pickerType switch
        {
            ElDatePickerType.Month => ElDatePanelView.Month,
            ElDatePickerType.Year => ElDatePanelView.Year,
            _ => ElDatePanelView.Date,
        };
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw,
            true);
        BackColor = theme.Color("BgOverlay");
        TabStop = true;
    }

    /// <summary>是否绘制底部「今天 / 清空」栏。</summary>
    public bool ShowFooter { get; }

    /// <summary>是否为范围选择（由 <see cref="ElDateEngine.IsRange"/> 判定）。</summary>
    public bool IsRange => ElDateEngine.IsRange(_pickerType);

    /// <summary>快捷选项集合；非空时在面板左侧渲染为一列可点击项。</summary>
    public IList<ElDateShortcut> Shortcuts => _shortcuts;

    /// <summary>多选模式下已选日期集合（只读视图）。</summary>
    public IReadOnlyCollection<DateTime> SelectedDates => _selectedSet;

    /// <summary>当前视图级别。</summary>
    public ElDatePanelView View => _view;

    /// <summary>当前视图对应的日期（日视图为当月 1 日，月视图为当年 1 日）。</summary>
    public DateTime ViewDate => _viewDate;

    /// <summary>当前视图的单元格列表（每次取值为最新计算结果）。</summary>
    public IReadOnlyList<ElDateCell> Cells
    {
        get
        {
            EnsureCells();
            return _cells;
        }
    }

    /// <summary>用户确认某个日期（日视图点击单元格 / 点击今天）时触发。</summary>
    public event Action<DateTime>? DateSelected;

    /// <summary>范围模式下用户完成一次完整范围选择时触发（参数为规范化的起止日期）。</summary>
    public event Action<DateTime, DateTime>? RangeSelected;

    /// <summary>多选模式下已选集合发生变化时触发。</summary>
    public event Action<IReadOnlyList<DateTime>>? MultiSelectionChanged;

    /// <summary>用户点击快捷选项时触发（参数为解析后的起止日期，结束为 null 表示单选）。</summary>
    public event Action<DateTime, DateTime?>? ShortcutSelected;

    /// <summary>用户点击清空时触发。</summary>
    public event Action? ClearRequested;

    public override Size GetPreferredSize(Size proposedSize)
    {
        var height = HeaderDip + WeekDip + RowDip * 6 + (ShowFooter ? FooterDip : 0);
        var width = 280 + (_shortcuts.Count > 0 ? ShortcutDip : 0);
        return new Size(Px(width), Px(height));
    }

    /// <summary>更新选中值并定位到其所在月份。</summary>
    public void SetSelected(DateTime? value)
    {
        _selected = value?.Date;
        _selectedEnd = null;
        if (_selected is not null)
        {
            _viewDate = new DateTime(_selected.Value.Year, _selected.Value.Month, 1);
        }

        Invalidate();
    }

    /// <summary>更新范围选中值（起止日期），并定位到起始日期所在月份。</summary>
    /// <param name="start">起始日期；null 表示无选择。</param>
    /// <param name="end">结束日期；null 表示尚未选完。</param>
    public void SetRange(DateTime? start, DateTime? end)
    {
        _selected = start?.Date;
        _selectedEnd = end?.Date;
        if (_selected is not null)
        {
            _viewDate = new DateTime(_selected.Value.Year, _selected.Value.Month, 1);
        }

        Invalidate();
    }

    /// <summary>更新多选模式下的已选日期集合。</summary>
    /// <param name="dates">已选日期集合；null 视为空集合。</param>
    public void SetMultiSelection(IEnumerable<DateTime>? dates)
    {
        _selectedSet.Clear();
        if (dates is not null)
        {
            foreach (var date in dates)
            {
                _selectedSet.Add(date.Date);
            }
        }

        Invalidate();
    }

    /// <summary>按当前视图级别前后翻页（日 ±1 月，月 ±1 年，年 ±10 年）。</summary>
    public void Shift(int delta)
    {
        _viewDate = _view switch
        {
            ElDatePanelView.Date => _viewDate.AddMonths(delta),
            ElDatePanelView.Month => _viewDate.AddYears(delta),
            _ => _viewDate.AddYears(delta * 10),
        };
        _hoverCell = -1;
        Invalidate();
    }

    /// <summary>视图下钻一级：日 → 月 → 年。</summary>
    public void DrillDown()
    {
        if (_view == ElDatePanelView.Date)
        {
            _view = ElDatePanelView.Month;
            Invalidate();
        }
        else if (_view == ElDatePanelView.Month)
        {
            _view = ElDatePanelView.Year;
            Invalidate();
        }
    }

    /// <summary>处理单元格点击：日视图提交日期，月 / 年视图下钻。</summary>
    public void PickCell(ElDateCell cell)
    {
        if (cell.IsDisabled)
        {
            return;
        }

        if (_view == ElDatePanelView.Date)
        {
            if (_multiSelect)
            {
                ToggleMulti(cell.Date.Date);
                return;
            }

            if (IsRange)
            {
                PickRange(cell.Date.Date);
                return;
            }

            DateSelected?.Invoke(cell.Date);
            return;
        }

        if (_view == ElDatePanelView.Month)
        {
            _viewDate = new DateTime(_viewDate.Year, cell.Date.Month, 1);
            _view = ElDatePanelView.Date;
        }
        else
        {
            _viewDate = new DateTime(cell.Date.Year, _viewDate.Month, 1);
            _view = ElDatePanelView.Month;
        }

        _hoverCell = -1;
        Invalidate();
    }

    /// <summary>多选模式下切换某个日期的选中状态并触发 <see cref="MultiSelectionChanged"/>。</summary>
    /// <param name="date">目标日期。</param>
    public void ToggleMulti(DateTime date)
    {
        var key = date.Date;
        if (!_selectedSet.Remove(key))
        {
            _selectedSet.Add(key);
        }

        _selected = _selectedSet.Count > 0 ? _selectedSet.Min() : null;
        Invalidate();
        MultiSelectionChanged?.Invoke(_selectedSet.OrderBy(item => item).ToList());
    }

    /// <summary>
    /// 范围模式下的点击推进：尚未开始或已完成时以本次点击为起点，已选起点时以本次点击为终点并触发 <see cref="RangeSelected"/>。
    /// </summary>
    /// <param name="date">本次点击的日期。</param>
    public void PickRange(DateTime date)
    {
        var value = date.Date;
        if (_selected is null || _selectedEnd is not null)
        {
            _selected = value;
            _selectedEnd = null;
            Invalidate();
            return;
        }

        var (start, end) = ElDateEngine.NormalizeRange(_selected.Value, value);
        _selected = start;
        _selectedEnd = end;
        Invalidate();
        RangeSelected?.Invoke(start, end);
    }

    /// <summary>应用一个快捷选项：单选时触发 <see cref="DateSelected"/>，范围时触发 <see cref="RangeSelected"/>。</summary>
    /// <param name="shortcut">快捷选项；<see cref="ElDateShortcut.Resolver"/> 为 null 时忽略。</param>
    public void ApplyShortcut(ElDateShortcut shortcut)
    {
        if (shortcut?.Resolver is null)
        {
            return;
        }

        var (start, end) = shortcut.Resolver(ElClock.Today);
        if (end is null)
        {
            DateSelected?.Invoke(start.Date);
            return;
        }

        var (normalizedStart, normalizedEnd) = ElDateEngine.NormalizeRange(start, end.Value);
        ShortcutSelected?.Invoke(normalizedStart, normalizedEnd);
        RangeSelected?.Invoke(normalizedStart, normalizedEnd);
    }

    /// <summary>点击「今天」：若今天未被禁用则提交今天。</summary>
    public void ClickToday()
    {
        var today = ElClock.Today;
        if (!ElDateEngine.IsDisabled(today, _disabledDate))
        {
            DateSelected?.Invoke(today);
        }
    }

    /// <summary>当前活动格锚点日期：有悬停格时取该格日期，否则取选中日（无选中取今天）。</summary>
    public DateTime ActiveDate
    {
        get
        {
            EnsureCells();
            return _hoverCell >= 0 && _hoverCell < _cells.Count ? _cells[_hoverCell].Date : _selected ?? ElClock.Today;
        }
    }

    /// <summary>
    /// 处理面板键盘导航：方向键按视图步进（日期视图 ±1 / ±7 天、月份视图 ±1 / ±3 月、年份视图 ±1 / ±5 年）、
    /// <see cref="Keys.PageUp"/> / <see cref="Keys.PageDown"/> 切月、<see cref="Keys.Home"/> 跳今天、
    /// <see cref="Keys.Enter"/> / <see cref="Keys.Space"/> 确认活动格。返回是否消费该键。
    /// </summary>
    /// <param name="key">按键。</param>
    public bool HandleKey(Keys key)
    {
        EnsureCells();
        var anchor = ActiveDate;
        var delta = key switch
        {
            Keys.Left => -1,
            Keys.Right => 1,
            Keys.Up => _view == ElDatePanelView.Date ? -7 : _view == ElDatePanelView.Month ? -3 : -5,
            Keys.Down => _view == ElDatePanelView.Date ? 7 : _view == ElDatePanelView.Month ? 3 : 5,
            _ => 0,
        };
        if (delta != 0)
        {
            MoveActive(_view == ElDatePanelView.Date ? anchor.AddDays(delta)
                : _view == ElDatePanelView.Month ? anchor.AddMonths(delta)
                : anchor.AddYears(delta));
            return true;
        }

        if (_view == ElDatePanelView.Date && key is Keys.PageUp or Keys.PageDown)
        {
            MoveActive(anchor.AddMonths(key == Keys.PageUp ? -1 : 1));
            return true;
        }

        if (key == Keys.Home)
        {
            MoveActive(ElClock.Today);
            return true;
        }

        if (key is Keys.Enter or Keys.Space)
        {
            var index = _hoverCell;
            if (index < 0)
            {
                MoveActive(anchor);
                index = _hoverCell;
            }

            if (index >= 0 && index < _cells.Count && !_cells[index].IsDisabled)
            {
                PickCell(_cells[index]);
                return true;
            }

            return false;
        }

        return false;
    }

    /// <summary>把活动格移动到指定日期 / 月份 / 年份；目标不在当前窗口时自动切换视图月份（或年份 / 十年）。</summary>
    /// <param name="target">目标日期。</param>
    public void MoveActive(DateTime target)
    {
        switch (_view)
        {
            case ElDatePanelView.Date:
                _viewDate = new DateTime(target.Year, target.Month, 1);
                break;
            case ElDatePanelView.Month:
                _viewDate = new DateTime(target.Year, 1, 1);
                break;
            default:
                _viewDate = new DateTime(ElDateEngine.StartOfDecade(target.Year), 1, 1);
                break;
        }

        EnsureCells();
        _hoverCell = IndexOfCell(target);
        _hoverAction = -1;
        _hoverShortcut = -1;
        Invalidate();
    }

    /// <summary>按当前视图在单元格集合中定位目标日期；找不到返回 -1。</summary>
    private int IndexOfCell(DateTime target)
    {
        for (var i = 0; i < _cells.Count; i++)
        {
            var date = _cells[i].Date;
            if (_view == ElDatePanelView.Date && date == target)
            {
                return i;
            }

            if (_view == ElDatePanelView.Month && date.Year == target.Year && date.Month == target.Month)
            {
                return i;
            }

            if (_view == ElDatePanelView.Year && date.Year == target.Year)
            {
                return i;
            }
        }

        return -1;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!e.Handled && HandleKey(e.KeyCode))
        {
            e.Handled = true;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.Clear(_theme.Color("BgOverlay"));

        EnsureCells();
        _cellRects.Clear();
        _shortcutRects.Clear();
        var bounds = new RectangleF(0, 0, Width, Height);
        var headerH = PxF(HeaderDip);
        var weekH = PxF(WeekDip);
        var pad = PxF(PadDip);
        var gridLeft = pad + (_shortcuts.Count > 0 ? PxF(ShortcutDip) : 0);
        var gridWidth = bounds.Width - gridLeft - pad;
        var baseFont = _theme.GetFont((float)_theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, _scale);
        var boldFont = _theme.GetFont((float)_theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Bold, _scale);

        if (_shortcuts.Count > 0)
        {
            DrawShortcuts(g, baseFont, bounds, headerH, pad);
        }

        DrawHeader(g, bounds, headerH, gridLeft, gridWidth);
        var gridTop = headerH;
        if (_view == ElDatePanelView.Date)
        {
            DrawWeekdays(g, gridLeft, gridTop, gridWidth, weekH);
            gridTop += weekH;
        }

        var cols = _view == ElDatePanelView.Date ? 7 : 3;
        var colWidth = gridWidth / cols;
        var rowHeight = PxF(RowDip);

        for (var i = 0; i < _cells.Count; i++)
        {
            var cell = _cells[i];
            var row = i / cols;
            var col = i % cols;
            var rect = new RectangleF(gridLeft + col * colWidth, gridTop + row * rowHeight, colWidth, rowHeight);
            var inner = RectangleF.Inflate(rect, -PxF(2), -PxF(2));
            _cellRects.Add(inner);

            var isSelected = cell.IsSelected;
            if (isSelected)
            {
                ElPainter.FillRounded(g, inner, PxF(4), _theme.Color("Primary"));
            }
            else if (cell.IsInRange)
            {
                ElPainter.FillRounded(g, inner, PxF(4), _theme.Color("PrimaryLight9"));
            }
            else if (cell.IsToday)
            {
                ElPainter.DrawRounded(g, inner, PxF(4), _theme.Color("Primary"), Math.Max(1f, _scale));
            }
            else if (i == _hoverCell && !cell.IsDisabled)
            {
                ElPainter.FillRounded(g, inner, PxF(4), _theme.Color("Fill"));
            }

            var textColor = cell.IsDisabled
                ? _theme.Color("DisabledText")
                : isSelected
                    ? _theme.Color("White")
                    : cell.IsCurrent ? (cell.IsToday ? _theme.Color("Primary") : _theme.Color("TextRegular")) : _theme.Color("TextPlaceholder");
            ElPainter.DrawText(
                g,
                cell.Label,
                Rectangle.Round(rect),
                isSelected || cell.IsToday ? boldFont : baseFont,
                textColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }

        if (ShowFooter)
        {
            DrawFooter(g, bounds, baseFont);
        }
    }

    private void DrawHeader(Graphics g, RectangleF bounds, float headerH, float gridLeft, float gridWidth)
    {
        var buttonSize = PxF(24);
        var margin = PxF(8);
        var gridRight = gridLeft + gridWidth;
        var prevRect = new RectangleF(gridLeft + margin, (headerH - buttonSize) / 2f, buttonSize, headerH);
        var nextRect = new RectangleF(gridRight - margin - buttonSize, prevRect.Y, buttonSize, headerH);
        var labelRect = new RectangleF(gridLeft + PxF(40), 0, Math.Max(0, gridWidth - PxF(80)), headerH);

        using var pen = new Pen(_theme.Color(_hoverAction == 0 ? "Primary" : "TextSecondary"), Math.Max(1f, 1.5f * _scale))
        {
            StartCap = System.Drawing.Drawing2D.LineCap.Round,
            EndCap = System.Drawing.Drawing2D.LineCap.Round,
        };
        DrawChevron(g, pen, prevRect, false);
        using var nextPen = new Pen(_theme.Color(_hoverAction == 1 ? "Primary" : "TextSecondary"), Math.Max(1f, 1.5f * _scale))
        {
            StartCap = System.Drawing.Drawing2D.LineCap.Round,
            EndCap = System.Drawing.Drawing2D.LineCap.Round,
        };
        DrawChevron(g, nextPen, nextRect, true);

        var font = _theme.GetFont((float)_theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Bold, _scale);
        ElPainter.DrawText(
            g,
            HeaderLabel(),
            Rectangle.Round(labelRect),
            font,
            _theme.Color(_hoverAction == 2 ? "Primary" : "TextPrimary"),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }

    /// <summary>绘制左侧快捷选项列（Element Plus <c>shortcuts</c>），并记录每项命中区域。</summary>
    private void DrawShortcuts(Graphics g, Font font, RectangleF bounds, float headerH, float pad)
    {
        var width = PxF(ShortcutDip);
        var rowHeight = PxF(RowDip);
        using var divider = new Pen(_theme.Color("BorderLight"), 1f);
        g.DrawLine(divider, pad + width, headerH * 0.5f, pad + width, bounds.Bottom - (ShowFooter ? PxF(FooterDip) : 0) - pad * 0.5f);

        for (var i = 0; i < _shortcuts.Count; i++)
        {
            var rect = new RectangleF(pad, headerH + i * rowHeight, width - PxF(8), rowHeight);
            _shortcutRects.Add(rect);
            var inner = RectangleF.Inflate(rect, -PxF(2), -PxF(2));
            if (i == _hoverShortcut)
            {
                ElPainter.FillRounded(g, inner, PxF(4), _theme.Color("Fill"));
            }

            ElPainter.DrawText(
                g,
                _shortcuts[i].Label,
                Rectangle.Round(rect),
                font,
                _theme.Color(i == _hoverShortcut ? "Primary" : "TextRegular"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }

    private void DrawFooter(Graphics g, RectangleF bounds, Font font)
    {
        var footerTop = bounds.Bottom - PxF(FooterDip);
        using var line = new Pen(_theme.Color("BorderLight"), 1f);
        g.DrawLine(line, PxF(PadDip), footerTop, bounds.Width - PxF(PadDip), footerTop);

        var buttonW = PxF(44);
        var buttonH = PxF(26);
        var gap = PxF(6);
        ClearButtonRect = new RectangleF(bounds.Width - PxF(PadDip) - buttonW, footerTop + PxF(4), buttonW, buttonH);
        TodayButtonRect = new RectangleF(ClearButtonRect.X - gap - buttonW, ClearButtonRect.Y, buttonW, buttonH);
        var todayDisabled = ElDateEngine.IsDisabled(ElClock.Today, _disabledDate);

        ElPainter.DrawText(
            g,
            ElWinLocale.Current.TodayText,
            Rectangle.Round(TodayButtonRect),
            font,
            todayDisabled ? _theme.Color("DisabledText") : _theme.Color(_hoverAction == 3 ? "Primary" : "TextRegular"),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        ElPainter.DrawText(
            g,
            ElWinLocale.Current.ClearText,
            Rectangle.Round(ClearButtonRect),
            font,
            _theme.Color(_hoverAction == 4 ? "Danger" : "TextSecondary"),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }

    private void DrawWeekdays(Graphics g, float left, float top, float width, float height)
    {
        var names = ElWinLocale.Current.WeekDayNames;
        var colWidth = width / 7f;
        var font = _theme.GetFont((float)_theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, _scale);
        for (var i = 0; i < 7; i++)
        {
            var day = ((int)_firstDayOfWeek + i) % 7;
            var rect = new RectangleF(left + i * colWidth, top, colWidth, height);
            ElPainter.DrawText(
                g,
                names[day],
                Rectangle.Round(rect),
                font,
                _theme.Color("TextSecondary"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    private static void DrawChevron(Graphics g, Pen pen, RectangleF rect, bool pointRight)
    {
        var cx = rect.X + rect.Width / 2f;
        var cy = rect.Y + rect.Height / 2f;
        var halfW = rect.Width * 0.18f;
        var halfH = rect.Height * 0.24f;
        var dx = pointRight ? halfW : -halfW;
        g.DrawLines(pen, new[]
        {
            new PointF(cx - dx, cy - halfH),
            new PointF(cx + dx, cy),
            new PointF(cx - dx, cy + halfH),
        });
    }

    private string HeaderLabel()
    {
        return _view switch
        {
            ElDatePanelView.Date => ElWinLocale.Current.CalendarYearMonth(_viewDate.Year, _viewDate.Month),
            ElDatePanelView.Month => ElWinLocale.Current.CalendarYear(_viewDate.Year),
            _ => $"{ElDateEngine.StartOfDecade(_viewDate.Year)} - {ElDateEngine.StartOfDecade(_viewDate.Year) + 9}",
        };
    }

    private void EnsureCells()
    {
        var today = ElClock.Today;
        if (_view == ElDatePanelView.Date)
        {
            var dateCells = ElDateEngine.BuildDateCells(_viewDate, _firstDayOfWeek, _selected, _selectedEnd, _disabledDate, today);
            _cells = _multiSelect ? MarkMultiSelection(dateCells) : dateCells;
            return;
        }

        _cells = _view == ElDatePanelView.Month
            ? ElDateEngine.BuildMonthCells(_viewDate.Year, _selected, _disabledDate, today, ElWinLocale.Current.CalendarMonth)
            : ElDateEngine.BuildYearCells(ElDateEngine.StartOfDecade(_viewDate.Year), _selected, _disabledDate, today);
    }

    /// <summary>把多选集合标记到日期单元格上（引擎只认识单选 / 范围两种选中态）。</summary>
    private IReadOnlyList<ElDateCell> MarkMultiSelection(IReadOnlyList<ElDateCell> cells)
    {
        var marked = new List<ElDateCell>(cells.Count);
        foreach (var cell in cells)
        {
            marked.Add(new ElDateCell
            {
                Date = cell.Date,
                Label = cell.Label,
                View = cell.View,
                IsCurrent = cell.IsCurrent,
                IsToday = cell.IsToday,
                IsSelected = _selectedSet.Contains(cell.Date.Date),
                IsDisabled = cell.IsDisabled,
                ClassName = cell.ClassName,
            });
        }

        return marked;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var cell = HitCell(e.Location);
        var action = HitHeaderAction(e.Location);
        var shortcut = HitShortcut(e.Location);
        if (cell != _hoverCell || action != _hoverAction || shortcut != _hoverShortcut)
        {
            _hoverCell = cell;
            _hoverAction = action;
            _hoverShortcut = shortcut;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverCell != -1 || _hoverAction != -1 || _hoverShortcut != -1)
        {
            _hoverCell = -1;
            _hoverAction = -1;
            _hoverShortcut = -1;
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

        var shortcut = HitShortcut(e.Location);
        if (shortcut >= 0 && shortcut < _shortcuts.Count)
        {
            ApplyShortcut(_shortcuts[shortcut]);
            return;
        }

        var headerH = PxF(HeaderDip);
        var buttonSize = PxF(24);
        var margin = PxF(8);
        var gridLeft = PxF(PadDip) + (_shortcuts.Count > 0 ? PxF(ShortcutDip) : 0);
        var gridWidth = Width - gridLeft - PxF(PadDip);
        if (new RectangleF(gridLeft + margin, 0, buttonSize, headerH).Contains(e.Location))
        {
            Shift(-1);
            return;
        }

        if (new RectangleF(gridLeft + gridWidth - margin - buttonSize, 0, buttonSize, headerH).Contains(e.Location))
        {
            Shift(1);
            return;
        }

        if (_view != ElDatePanelView.Year && new RectangleF(gridLeft + PxF(40), 0, Math.Max(0, gridWidth - PxF(80)), headerH).Contains(e.Location))
        {
            DrillDown();
            return;
        }

        if (ShowFooter)
        {
            if (!TodayButtonRect.IsEmpty && TodayButtonRect.Contains(e.Location))
            {
                ClickToday();
                return;
            }

            if (!ClearButtonRect.IsEmpty && ClearButtonRect.Contains(e.Location))
            {
                ClearRequested?.Invoke();
                return;
            }
        }

        var cellIndex = HitCell(e.Location);
        EnsureCells();
        if (cellIndex >= 0 && cellIndex < _cells.Count)
        {
            PickCell(_cells[cellIndex]);
        }
    }

    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Enter or Keys.Space
            or Keys.PageUp or Keys.PageDown or Keys.Home
            || base.IsInputKey(keyData);

    private RectangleF TodayButtonRect { get; set; }

    private RectangleF ClearButtonRect { get; set; }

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

    private int HitHeaderAction(Point point)
    {
        if (ShowFooter)
        {
            if (!TodayButtonRect.IsEmpty && TodayButtonRect.Contains(point))
            {
                return 3;
            }

            if (!ClearButtonRect.IsEmpty && ClearButtonRect.Contains(point))
            {
                return 4;
            }
        }

        var headerH = PxF(HeaderDip);
        if (point.Y > headerH)
        {
            return -1;
        }

        var gridLeft = PxF(PadDip) + (_shortcuts.Count > 0 ? PxF(ShortcutDip) : 0);
        var gridWidth = Width - gridLeft - PxF(PadDip);
        if (point.X < gridLeft || point.X > gridLeft + gridWidth)
        {
            return -1;
        }

        var buttonSize = PxF(24);
        var margin = PxF(8);
        if (new RectangleF(gridLeft + margin, 0, buttonSize, headerH).Contains(point))
        {
            return 0;
        }

        if (new RectangleF(gridLeft + gridWidth - margin - buttonSize, 0, buttonSize, headerH).Contains(point))
        {
            return 1;
        }

        return _view != ElDatePanelView.Year ? 2 : -1;
    }

    private int HitShortcut(Point point)
    {
        for (var i = 0; i < _shortcutRects.Count; i++)
        {
            if (_shortcutRects[i].Contains(point))
            {
                return i;
            }
        }

        return -1;
    }

    private int Px(float dip) => Math.Max(1, (int)Math.Round(dip * _scale));

    private float PxF(float dip) => dip * _scale;
}
