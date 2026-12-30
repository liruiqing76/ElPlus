namespace ElPlus;

/// <summary>
/// 可复用的日期面板状态机：负责当前视图（日 / 月 / 十年）、翻页、范围选择与禁用日期判定。
/// 控件（<see cref="ElDatePicker"/> / <see cref="ElCalendar"/>）只负责渲染与交互，把状态变化交给它。
/// </summary>
public sealed class ElDatePanel
{
    private DateTime _viewDate;
    private bool _viewInitialized;

    /// <summary>日期选择器类型，默认 <see cref="ElDatePickerType.Date"/>。</summary>
    public ElDatePickerType Type { get; set; } = ElDatePickerType.Date;

    /// <summary>当前视图级别，默认 <see cref="ElDatePanelView.Date"/>。</summary>
    public ElDatePanelView View { get; set; } = ElDatePanelView.Date;

    /// <summary>今天（由调用方从 <see cref="ElClock.Today"/> 传入）。</summary>
    public DateTime Today { get; set; }

    /// <summary>禁用日期判定；null 表示全部可用。</summary>
    public Func<DateTime, bool>? DisabledDate { get; set; }

    /// <summary>一周起始日，默认周一（与 Element Plus 一致）。</summary>
    public DayOfWeek FirstDayOfWeek { get; set; } = DayOfWeek.Monday;

    /// <summary>当前展示的日期（日视图表示展示月，月视图表示展示年，年视图表示展示十年内的某一年）。</summary>
    public DateTime ViewDate
    {
        get => _viewInitialized ? _viewDate : Today;
        set
        {
            _viewDate = value;
            _viewInitialized = true;
        }
    }

    /// <summary>选中开始日期（单选时即选中值）。</summary>
    public DateTime? SelectedStart { get; private set; }

    /// <summary>选中结束日期（范围选择完成前为 null）。</summary>
    public DateTime? SelectedEnd { get; private set; }

    /// <summary>是否为范围选择类型。</summary>
    public bool IsRange => ElDateEngine.IsRange(Type);

    /// <summary>是否包含时间部分。</summary>
    public bool HasTime => ElDateEngine.HasTime(Type);

    /// <summary>是否正在等待范围终点（已选起点、尚未选终点）。</summary>
    public bool IsPendingRange => IsRange && SelectedStart is not null && SelectedEnd is null;

    /// <summary>年份标题文本（日视图 / 月视图显示四位年份，年视图显示“起始 - 结束”）。</summary>
    public string YearText => View == ElDatePanelView.Year
        ? $"{ElDateEngine.StartOfDecade(ViewDate.Year)} - {ElDateEngine.StartOfDecade(ViewDate.Year) + 9}"
        : ViewDate.Year.ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>月份标题文本（仅日视图使用）。</summary>
    public string MonthText => $"{ViewDate.Month} 月";

    /// <summary>设置选中值并同步视图到选中日期所在月份。</summary>
    /// <param name="start">开始日期（或单选值）。</param>
    /// <param name="end">结束日期；单选传 null。</param>
    public void SetSelection(DateTime? start, DateTime? end)
    {
        SelectedStart = start;
        SelectedEnd = end;
        if (start is not null)
        {
            ViewDate = start.Value;
        }
    }

    /// <summary>跳到今天所在月份并回到日视图。</summary>
    public void GoToToday()
    {
        ViewDate = Today;
        View = ElDatePanelView.Date;
    }

    /// <summary>按当前视图级别翻页：日视图按月、月视图按年、年视图按十年。</summary>
    /// <param name="delta">方向（-1 向前，1 向后）。</param>
    public void Navigate(int delta)
    {
        ViewDate = View switch
        {
            ElDatePanelView.Month => ViewDate.AddYears(delta),
            ElDatePanelView.Year => ViewDate.AddYears(delta * 10),
            _ => ViewDate.AddMonths(delta),
        };
    }

    /// <summary>在日视图按年翻页。</summary>
    /// <param name="delta">方向（-1 向前，1 向后）。</param>
    public void NavigateYear(int delta)
    {
        ViewDate = ViewDate.AddYears(delta);
    }

    /// <summary>为已选起点应用时间部分（用于范围选择首次点击时应用 DefaultTime）。</summary>
    /// <param name="time">时间部分。</param>
    public void ApplyStartTime(TimeSpan time)
    {
        if (SelectedStart is not null)
        {
            SelectedStart = SelectedStart.Value.Date + time;
        }
    }

    /// <summary>生成当前视图的单元格列表。</summary>
    public IReadOnlyList<ElDateCell> BuildCells() => BuildCells(null);

    /// <summary>生成当前视图的单元格列表，支持自定义月份标签格式（如接入多语言文案）。</summary>
    /// <param name="monthLabel">月份标签格式化函数；为 null 时使用内置中文兼容格式。</param>
    public IReadOnlyList<ElDateCell> BuildCells(Func<int, string>? monthLabel) => View switch
    {
        ElDatePanelView.Month => ElDateEngine.BuildMonthCells(ViewDate.Year, SelectedStart, DisabledDate, Today, monthLabel),
        ElDatePanelView.Year => ElDateEngine.BuildYearCells(ElDateEngine.StartOfDecade(ViewDate.Year), SelectedStart, DisabledDate, Today),
        _ => ElDateEngine.BuildDateCells(ViewDate, FirstDayOfWeek, SelectedStart, SelectedEnd, DisabledDate, Today),
    };

    /// <summary>
    /// 点击一个日期单元格：更新选择状态与视图；返回 true 表示本次点击完成了选择（可以关闭面板）。
    /// </summary>
    /// <param name="date">被点击的单元格日期。</param>
    /// <param name="allowDisabled">是否允许选择禁用日期（默认不允许）。</param>
    public bool Select(DateTime date, bool allowDisabled = false)
    {
        if (!allowDisabled && ElDateEngine.IsDisabled(date, DisabledDate))
        {
            return false;
        }

        if (View == ElDatePanelView.Year && Type != ElDatePickerType.Year)
        {
            ViewDate = new DateTime(date.Year, ViewDate.Month, 1);
            View = ElDatePanelView.Month;
            return false;
        }

        if (View == ElDatePanelView.Year || Type == ElDatePickerType.Year)
        {
            SelectedStart = new DateTime(date.Year, 1, 1);
            SelectedEnd = null;
            View = ElDatePanelView.Date;
            return true;
        }

        if (View == ElDatePanelView.Month && Type != ElDatePickerType.Month)
        {
            ViewDate = new DateTime(date.Year, date.Month, 1);
            View = ElDatePanelView.Date;
            return false;
        }

        if (View == ElDatePanelView.Month || Type == ElDatePickerType.Month)
        {
            SelectedStart = new DateTime(date.Year, date.Month, 1);
            SelectedEnd = null;
            View = ElDatePanelView.Date;
            return true;
        }

        if (!IsRange)
        {
            var time = HasTime && SelectedStart is not null ? SelectedStart.Value.TimeOfDay : TimeSpan.Zero;
            SelectedStart = date.Date + time;
            SelectedEnd = null;
            ViewDate = date;
            return true;
        }

        // 范围选择：第一次点击设置起点（等待终点），第二次点击设置终点并规范化顺序
        if (SelectedStart is null || SelectedEnd is not null)
        {
            SelectedStart = date.Date;
            SelectedEnd = null;
            return false;
        }

        var end = date.Date;
        if (end < SelectedStart.Value.Date)
        {
            SelectedEnd = SelectedStart.Value;
            SelectedStart = end;
        }
        else
        {
            SelectedEnd = end;
        }

        return true;
    }

    /// <summary>更新开始日期的时间部分（日期时间类型）。</summary>
    /// <param name="time">新的时间。</param>
    public void SetStartTime(TimeSpan time)
    {
        if (SelectedStart is not null)
        {
            SelectedStart = SelectedStart.Value.Date + time;
        }
    }

    /// <summary>更新结束日期的时间部分（日期时间范围类型）。</summary>
    /// <param name="time">新的时间。</param>
    public void SetEndTime(TimeSpan time)
    {
        if (SelectedEnd is not null)
        {
            SelectedEnd = SelectedEnd.Value.Date + time;
        }
    }
}
