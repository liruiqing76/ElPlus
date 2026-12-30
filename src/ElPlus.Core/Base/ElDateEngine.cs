using System.Globalization;

namespace ElPlus;

/// <summary>日期选择器类型，对应 Element Plus <c>el-date-picker</c> 的 <c>type</c>。</summary>
public enum ElDatePickerType
{
    /// <summary>日期（yyyy-MM-dd）。</summary>
    Date,

    /// <summary>日期时间（yyyy-MM-dd HH:mm:ss）。</summary>
    DateTime,

    /// <summary>日期范围（开始 - 结束）。</summary>
    DateRange,

    /// <summary>日期时间范围（开始 - 结束）。</summary>
    DateTimeRange,

    /// <summary>月份（yyyy-MM）。</summary>
    Month,

    /// <summary>年份（yyyy）。</summary>
    Year,
}

/// <summary>
/// 日期面板与日期解析的纯函数引擎（不依赖 WPF，不直接读取系统时间）。
/// 所有「今天」都由调用方传入，便于测试固定日期与跨时区场景。
/// </summary>
public static class ElDateEngine
{
    /// <summary>日期默认格式。</summary>
    public const string DateFormat = "yyyy-MM-dd";

    /// <summary>日期时间默认格式。</summary>
    public const string DateTimeFormat = "yyyy-MM-dd HH:mm:ss";

    /// <summary>月份默认格式。</summary>
    public const string MonthFormat = "yyyy-MM";

    /// <summary>年份默认格式。</summary>
    public const string YearFormat = "yyyy";

    /// <summary>时间默认格式。</summary>
    public const string TimeFormat = "HH:mm:ss";

    /// <summary>范围文本的分隔符。</summary>
    public const string RangeSeparator = " - ";

    /// <summary>获取指定类型对应的默认格式。</summary>
    /// <param name="type">日期选择器类型。</param>
    public static string GetDefaultFormat(ElDatePickerType type) => type switch
    {
        ElDatePickerType.DateTime or ElDatePickerType.DateTimeRange => DateTimeFormat,
        ElDatePickerType.Month => MonthFormat,
        ElDatePickerType.Year => YearFormat,
        _ => DateFormat,
    };

    /// <summary>是否为范围类型。</summary>
    /// <param name="type">日期选择器类型。</param>
    public static bool IsRange(ElDatePickerType type) =>
        type is ElDatePickerType.DateRange or ElDatePickerType.DateTimeRange;

    /// <summary>是否包含时间部分。</summary>
    /// <param name="type">日期选择器类型。</param>
    public static bool HasTime(ElDatePickerType type) =>
        type is ElDatePickerType.DateTime or ElDatePickerType.DateTimeRange;

    /// <summary>取当月 1 日。</summary>
    /// <param name="value">任意日期。</param>
    public static DateTime StartOfMonth(DateTime value) => new(value.Year, value.Month, 1);

    /// <summary>取当年 1 月 1 日。</summary>
    /// <param name="value">任意日期。</param>
    public static DateTime StartOfYear(DateTime value) => new(value.Year, 1, 1);

    /// <summary>取年份所在十年的起始年（如 2026 → 2020）。</summary>
    /// <param name="year">年份。</param>
    public static int StartOfDecade(int year) => year - (((year % 10) + 10) % 10);

    /// <summary>生成日期网格（固定 42 格，6 行 × 7 列），包含前后月补位日期。</summary>
    /// <param name="viewMonth">当前展示的月份（取该月任意一天即可）。</param>
    /// <param name="firstDayOfWeek">一周的起始日。</param>
    /// <param name="selectedStart">选中开始日期（或单选值）。</param>
    /// <param name="selectedEnd">选中结束日期（范围选择时提供）。</param>
    /// <param name="disabledDate">禁用判定；null 表示全部可用。</param>
    /// <param name="today">今天（由调用方从注入时钟传入）。</param>
    public static IReadOnlyList<ElDateCell> BuildDateCells(
        DateTime viewMonth,
        DayOfWeek firstDayOfWeek,
        DateTime? selectedStart,
        DateTime? selectedEnd,
        Func<DateTime, bool>? disabledDate,
        DateTime today)
    {
        var first = StartOfMonth(viewMonth);
        var offset = ((int)first.DayOfWeek - (int)firstDayOfWeek + 7) % 7;
        var start = first.AddDays(-offset);
        var startDate = selectedStart?.Date;
        var endDate = selectedEnd?.Date;
        if (startDate is not null && endDate is not null && endDate < startDate)
        {
            (startDate, endDate) = (endDate, startDate);
        }

        var todayDate = today.Date;
        var cells = new List<ElDateCell>(42);
        for (var i = 0; i < 42; i++)
        {
            var date = start.AddDays(i);
            var isStart = startDate is not null && date == startDate;
            var isEnd = endDate is not null && date == endDate;
            var hasRange = startDate is not null && endDate is not null;
            cells.Add(new ElDateCell
            {
                Date = date,
                Label = date.Day.ToString(CultureInfo.InvariantCulture),
                View = ElDatePanelView.Date,
                IsCurrent = date.Month == first.Month && date.Year == first.Year,
                IsToday = date == todayDate,
                IsSelected = isStart || isEnd,
                IsInRange = hasRange && date > startDate && date < endDate,
                IsRangeStart = hasRange && isStart,
                IsRangeEnd = hasRange && isEnd,
                IsDisabled = IsDisabled(date, disabledDate),
            });
        }

        return cells;
    }

    /// <summary>生成月份网格（12 个月）。</summary>
    /// <param name="year">年份。</param>
    /// <param name="selected">当前选中日期。</param>
    /// <param name="disabledDate">禁用判定；null 表示全部可用。</param>
    /// <param name="today">今天（由调用方传入）。</param>
    public static IReadOnlyList<ElDateCell> BuildMonthCells(
        int year,
        DateTime? selected,
        Func<DateTime, bool>? disabledDate,
        DateTime today) =>
        BuildMonthCells(year, selected, disabledDate, today, null);

    /// <summary>生成月份网格（12 个月），支持自定义月份标签格式（如接入多语言文案）。</summary>
    /// <param name="year">年份。</param>
    /// <param name="selected">当前选中日期。</param>
    /// <param name="disabledDate">禁用判定；null 表示全部可用。</param>
    /// <param name="today">今天（由调用方传入）。</param>
    /// <param name="monthLabel">月份标签格式化函数；为 null 时使用中文兼容格式“N 月”。</param>
    public static IReadOnlyList<ElDateCell> BuildMonthCells(
        int year,
        DateTime? selected,
        Func<DateTime, bool>? disabledDate,
        DateTime today,
        Func<int, string>? monthLabel)
    {
        var cells = new List<ElDateCell>(12);
        for (var month = 1; month <= 12; month++)
        {
            var date = new DateTime(year, month, 1);
            cells.Add(new ElDateCell
            {
                Date = date,
                Label = monthLabel is null ? $"{month} 月" : monthLabel(month),
                View = ElDatePanelView.Month,
                IsCurrent = true,
                IsToday = date.Year == today.Year && date.Month == today.Month,
                IsSelected = selected is not null && selected.Value.Year == year && selected.Value.Month == month,
                IsDisabled = IsDisabled(date, disabledDate),
            });
        }

        return cells;
    }

    /// <summary>生成十年网格（10 个年份）。</summary>
    /// <param name="decadeStart">十年起始年（由 <see cref="StartOfDecade"/> 计算）。</param>
    /// <param name="selected">当前选中日期。</param>
    /// <param name="disabledDate">禁用判定；null 表示全部可用。</param>
    /// <param name="today">今天（由调用方传入）。</param>
    public static IReadOnlyList<ElDateCell> BuildYearCells(
        int decadeStart,
        DateTime? selected,
        Func<DateTime, bool>? disabledDate,
        DateTime today)
    {
        var cells = new List<ElDateCell>(10);
        for (var year = decadeStart; year < decadeStart + 10; year++)
        {
            var date = new DateTime(year, 1, 1);
            cells.Add(new ElDateCell
            {
                Date = date,
                Label = year.ToString(CultureInfo.InvariantCulture),
                View = ElDatePanelView.Year,
                IsCurrent = true,
                IsToday = year == today.Year,
                IsSelected = selected is not null && selected.Value.Year == year,
                IsDisabled = IsDisabled(date, disabledDate),
            });
        }

        return cells;
    }

    /// <summary>判断日期是否被禁用（只比较日期部分）。</summary>
    /// <param name="date">待判断日期。</param>
    /// <param name="disabledDate">禁用判定；null 表示全部可用。</param>
    public static bool IsDisabled(DateTime date, Func<DateTime, bool>? disabledDate) =>
        disabledDate is not null && disabledDate(date.Date);

    /// <summary>规范化日期范围（保证 Start ≤ End）。</summary>
    /// <param name="start">起点。</param>
    /// <param name="end">终点。</param>
    public static (DateTime Start, DateTime End) NormalizeRange(DateTime start, DateTime end) =>
        end < start ? (end, start) : (start, end);

    /// <summary>按指定类型 / 格式把日期格式化为显示文本。</summary>
    /// <param name="value">日期值。</param>
    /// <param name="type">日期选择器类型。</param>
    /// <param name="format">自定义格式；null 使用类型默认格式。</param>
    public static string Format(DateTime value, ElDatePickerType type, string? format = null)
    {
        var effective = string.IsNullOrWhiteSpace(format) ? GetDefaultFormat(type) : format!;
        return value.ToString(effective, CultureInfo.InvariantCulture);
    }

    /// <summary>格式化范围显示文本。</summary>
    /// <param name="start">开始日期。</param>
    /// <param name="end">结束日期；null 时只输出开始日期加分隔符。</param>
    /// <param name="type">日期选择器类型。</param>
    /// <param name="format">自定义格式；null 使用类型默认格式。</param>
    public static string FormatRange(DateTime start, DateTime? end, ElDatePickerType type, string? format = null)
    {
        var startText = Format(start, type, format);
        return end is null ? startText + RangeSeparator : startText + RangeSeparator + Format(end.Value, type, format);
    }

    /// <summary>尝试按指定类型解析手工输入的文本。</summary>
    /// <param name="text">输入文本。</param>
    /// <param name="type">日期选择器类型。</param>
    /// <param name="format">自定义格式；null 使用类型默认格式。</param>
    /// <param name="value">解析成功时的结果。</param>
    public static bool TryParse(string? text, ElDatePickerType type, string? format, out DateTime value)
    {
        value = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var trimmed = text!.Trim();
        var effective = string.IsNullOrWhiteSpace(format) ? GetDefaultFormat(type) : format!;
        if (type == ElDatePickerType.Month)
        {
            if (DateTime.TryParseExact(trimmed, new[] { effective, "yyyy-M", "yyyy/MM", "yyyy/M" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out var month))
            {
                value = new DateTime(month.Year, month.Month, 1);
                return true;
            }

            return false;
        }

        if (type == ElDatePickerType.Year)
        {
            if (DateTime.TryParseExact(trimmed, new[] { effective, "yyyy" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out var year))
            {
                value = new DateTime(year.Year, 1, 1);
                return true;
            }

            return false;
        }

        var formats = new List<string> { effective };
        if (type is ElDatePickerType.Date or ElDatePickerType.DateRange)
        {
            formats.AddRange(new[] { "yyyy-M-d", "yyyy/M/d", "yyyy.MM.dd" });
        }
        else
        {
            formats.AddRange(new[] { "yyyy-M-d H:mm:ss", "yyyy-M-d H:mm", "yyyy-M-d", "yyyy/MM/dd HH:mm:ss", "yyyy/MM/dd" });
        }

        if (DateTime.TryParseExact(trimmed, formats.ToArray(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            value = HasTime(type) ? parsed : parsed.Date;
            return true;
        }

        if (DateTime.TryParse(trimmed, CultureInfo.CurrentCulture, DateTimeStyles.None, out var fallback))
        {
            value = HasTime(type) ? fallback : fallback.Date;
            return true;
        }

        return false;
    }

    /// <summary>尝试解析范围文本（“开始 - 结束”）。</summary>
    /// <param name="text">输入文本。</param>
    /// <param name="type">日期选择器类型。</param>
    /// <param name="format">自定义格式；null 使用类型默认格式。</param>
    /// <param name="start">解析成功时的开始日期。</param>
    /// <param name="end">解析成功时的结束日期。</param>
    public static bool TryParseRange(string? text, ElDatePickerType type, string? format, out DateTime start, out DateTime end)
    {
        start = default;
        end = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var parts = text!.Split(new[] { RangeSeparator }, StringSplitOptions.None);
        if (parts.Length != 2)
        {
            parts = ElSplit.SplitTrim(text, new[] { '-' });
            if (parts.Length != 2 || !LooksLikeDate(parts[0]))
            {
                return false;
            }

            // 重新按空白连接，避免把日期自身的连字符拆开（仅当用户输入 "yyyy-MM-dd - yyyy-MM-dd" 之外的形式）
            var index = text.IndexOf(" - ", StringComparison.Ordinal);
            if (index < 0)
            {
                return false;
            }

            parts = new[] { text.Substring(0, index), text.Substring(index + 3) };
        }

        if (!TryParse(parts[0], type, format, out start) || !TryParse(parts[1], type, format, out end))
        {
            return false;
        }

        (start, end) = NormalizeRange(start, end);
        return true;
    }

    private static bool LooksLikeDate(string text) => text.Length > 0 && char.IsDigit(text.TrimStart()[0]);
}
