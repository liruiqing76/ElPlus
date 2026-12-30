namespace ElPlus.Tests;

[Collection("M4")]
public class ElDateEngineTests
{
    [Fact]
    public void ElClock_ShouldUseInjectedProvider_AndReset()
    {
        try
        {
            ElClock.SetProvider(() => new DateTime(2026, 3, 15, 10, 30, 45));
            Assert.Equal(new DateTime(2026, 3, 15, 10, 30, 45), ElClock.Now);
            Assert.Equal(new DateTime(2026, 3, 15), ElClock.Today);
        }
        finally
        {
            ElClock.SetProvider(null);
        }

        Assert.True((DateTime.Now - ElClock.Now).Duration() < TimeSpan.FromMinutes(1));
    }

    [Fact]
    public void StartOfMonth_Year_Decade_ShouldBeCorrect()
    {
        Assert.Equal(new DateTime(2026, 3, 1), ElDateEngine.StartOfMonth(new DateTime(2026, 3, 15)));
        Assert.Equal(new DateTime(2026, 1, 1), ElDateEngine.StartOfYear(new DateTime(2026, 3, 15)));
        Assert.Equal(2020, ElDateEngine.StartOfDecade(2026));
        Assert.Equal(2020, ElDateEngine.StartOfDecade(2020));
        Assert.Equal(1990, ElDateEngine.StartOfDecade(1999));
        Assert.Equal(2030, ElDateEngine.StartOfDecade(2031));
    }

    [Fact]
    public void DefaultFormats_ShouldMatchPickerType()
    {
        Assert.Equal("yyyy-MM-dd", ElDateEngine.GetDefaultFormat(ElDatePickerType.Date));
        Assert.Equal("yyyy-MM-dd", ElDateEngine.GetDefaultFormat(ElDatePickerType.DateRange));
        Assert.Equal("yyyy-MM-dd HH:mm:ss", ElDateEngine.GetDefaultFormat(ElDatePickerType.DateTime));
        Assert.Equal("yyyy-MM-dd HH:mm:ss", ElDateEngine.GetDefaultFormat(ElDatePickerType.DateTimeRange));
        Assert.Equal("yyyy-MM", ElDateEngine.GetDefaultFormat(ElDatePickerType.Month));
        Assert.Equal("yyyy", ElDateEngine.GetDefaultFormat(ElDatePickerType.Year));
        Assert.True(ElDateEngine.IsRange(ElDatePickerType.DateRange));
        Assert.True(ElDateEngine.IsRange(ElDatePickerType.DateTimeRange));
        Assert.False(ElDateEngine.IsRange(ElDatePickerType.Date));
        Assert.True(ElDateEngine.HasTime(ElDatePickerType.DateTime));
        Assert.True(ElDateEngine.HasTime(ElDatePickerType.DateTimeRange));
        Assert.False(ElDateEngine.HasTime(ElDatePickerType.Date));
    }

    [Fact]
    public void BuildDateCells_ShouldProduce42Cells_WithMondayFirstWeek()
    {
        var cells = ElDateEngine.BuildDateCells(
            new DateTime(2026, 3, 15),
            DayOfWeek.Monday,
            null,
            null,
            null,
            new DateTime(2026, 3, 15));

        Assert.Equal(42, cells.Count);
        // 2026-03-01 是周日，周一为首日时网格从 2026-02-23 开始
        Assert.Equal(new DateTime(2026, 2, 23), cells[0].Date);
        Assert.False(cells[0].IsCurrent);
        Assert.Equal(new DateTime(2026, 3, 1), cells[6].Date);
        Assert.True(cells[6].IsCurrent);
        var today = cells.Single(c => c.Date == new DateTime(2026, 3, 15));
        Assert.True(today.IsToday);
        Assert.Equal("15", today.Label);
    }

    [Fact]
    public void BuildDateCells_ShouldRespectFirstDayOfWeek_Sunday()
    {
        var cells = ElDateEngine.BuildDateCells(
            new DateTime(2026, 3, 1),
            DayOfWeek.Sunday,
            null,
            null,
            null,
            new DateTime(2026, 3, 1));

        Assert.Equal(new DateTime(2026, 3, 1), cells[0].Date);
        Assert.True(cells[0].IsToday);
    }

    [Fact]
    public void BuildDateCells_ShouldHandleLeapYear()
    {
        var leap = ElDateEngine.BuildDateCells(
            new DateTime(2024, 2, 1),
            DayOfWeek.Monday,
            null,
            null,
            null,
            new DateTime(2024, 2, 10));
        Assert.Contains(leap, c => c.Date == new DateTime(2024, 2, 29) && c.IsCurrent);

        var common = ElDateEngine.BuildDateCells(
            new DateTime(2023, 2, 1),
            DayOfWeek.Monday,
            null,
            null,
            null,
            new DateTime(2023, 2, 10));
        Assert.DoesNotContain(common, c => c.Date.Year == 2023 && c.Date.Month == 2 && c.Date.Day == 29);
    }

    [Fact]
    public void BuildDateCells_ShouldMarkRange_AndNormalizeReverseRange()
    {
        var cells = ElDateEngine.BuildDateCells(
            new DateTime(2026, 3, 1),
            DayOfWeek.Monday,
            new DateTime(2026, 3, 15),
            new DateTime(2026, 3, 10),
            null,
            new DateTime(2026, 3, 1));

        var start = cells.Single(c => c.Date == new DateTime(2026, 3, 10));
        var end = cells.Single(c => c.Date == new DateTime(2026, 3, 15));
        var middle = cells.Single(c => c.Date == new DateTime(2026, 3, 12));
        Assert.True(start.IsRangeStart);
        Assert.True(start.IsSelected);
        Assert.True(end.IsRangeEnd);
        Assert.True(end.IsSelected);
        Assert.True(middle.IsInRange);
        Assert.False(middle.IsSelected);
    }

    [Fact]
    public void BuildDateCells_ShouldApplyDisabledDate()
    {
        var cells = ElDateEngine.BuildDateCells(
            new DateTime(2026, 3, 1),
            DayOfWeek.Monday,
            null,
            null,
            date => date.Day % 2 == 0,
            new DateTime(2026, 3, 1));

        Assert.True(cells.Single(c => c.Date == new DateTime(2026, 3, 2)).IsDisabled);
        Assert.False(cells.Single(c => c.Date == new DateTime(2026, 3, 3)).IsDisabled);
    }

    [Fact]
    public void BuildMonthAndYearCells_ShouldMarkSelection()
    {
        var months = ElDateEngine.BuildMonthCells(2026, new DateTime(2026, 5, 20), null, new DateTime(2026, 3, 15), m => $"M{m}");
        Assert.Equal(12, months.Count);
        Assert.Equal("M1", months[0].Label);
        Assert.Equal("M12", months[11].Label);
        Assert.True(months[4].IsSelected);
        Assert.True(months[2].IsToday);

        // 不传格式化函数时保持中文兼容默认标签
        var defaultMonths = ElDateEngine.BuildMonthCells(2026, new DateTime(2026, 5, 20), null, new DateTime(2026, 3, 15));
        Assert.Equal("1 月", defaultMonths[0].Label);
        Assert.Equal("12 月", defaultMonths[11].Label);

        var years = ElDateEngine.BuildYearCells(2020, new DateTime(2027, 1, 1), null, new DateTime(2026, 3, 15));
        Assert.Equal(10, years.Count);
        Assert.Equal("2020", years[0].Label);
        Assert.Equal("2029", years[9].Label);
        Assert.True(years[7].IsSelected);
        Assert.True(years[6].IsToday);
    }

    [Fact]
    public void FormatAndFormatRange_ShouldUseTypeDefaultsAndCustomFormat()
    {
        var date = new DateTime(2026, 3, 5, 9, 8, 7);
        Assert.Equal("2026-03-05", ElDateEngine.Format(date, ElDatePickerType.Date));
        Assert.Equal("2026-03-05 09:08:07", ElDateEngine.Format(date, ElDatePickerType.DateTime));
        Assert.Equal("2026-03", ElDateEngine.Format(date, ElDatePickerType.Month));
        Assert.Equal("2026", ElDateEngine.Format(date, ElDatePickerType.Year));
        Assert.Equal("2026/03/05", ElDateEngine.Format(date, ElDatePickerType.Date, "yyyy/MM/dd"));
        Assert.Equal("2026-03-01 - 2026-03-10", ElDateEngine.FormatRange(new DateTime(2026, 3, 1), new DateTime(2026, 3, 10), ElDatePickerType.DateRange));
        Assert.Equal("2026-03-01 - ", ElDateEngine.FormatRange(new DateTime(2026, 3, 1), null, ElDatePickerType.DateRange));
    }

    [Fact]
    public void TryParse_ShouldSupportTypesAndFormats()
    {
        Assert.True(ElDateEngine.TryParse("2026-03-15", ElDatePickerType.Date, null, out var date));
        Assert.Equal(new DateTime(2026, 3, 15), date);
        Assert.Equal(DateTimeKind.Unspecified, date.Kind);

        Assert.True(ElDateEngine.TryParse("2026/3/5", ElDatePickerType.Date, null, out var slash));
        Assert.Equal(new DateTime(2026, 3, 5), slash);

        Assert.True(ElDateEngine.TryParse("2026-03-15 10:20:30", ElDatePickerType.DateTime, null, out var dateTime));
        Assert.Equal(new DateTime(2026, 3, 15, 10, 20, 30), dateTime);

        Assert.True(ElDateEngine.TryParse("2026-03", ElDatePickerType.Month, null, out var month));
        Assert.Equal(new DateTime(2026, 3, 1), month);

        Assert.True(ElDateEngine.TryParse("2026", ElDatePickerType.Year, null, out var year));
        Assert.Equal(new DateTime(2026, 1, 1), year);

        Assert.True(ElDateEngine.TryParse("15/03/2026", ElDatePickerType.Date, "dd/MM/yyyy", out var custom));
        Assert.Equal(new DateTime(2026, 3, 15), custom);

        Assert.False(ElDateEngine.TryParse("不是日期", ElDatePickerType.Date, null, out _));
        Assert.False(ElDateEngine.TryParse("", ElDatePickerType.Date, null, out _));
        Assert.False(ElDateEngine.TryParse(null, ElDatePickerType.Date, null, out _));
        Assert.False(ElDateEngine.TryParse("2026-13", ElDatePickerType.Month, null, out _));
    }

    [Fact]
    public void TryParseRange_ShouldParseAndNormalize()
    {
        Assert.True(ElDateEngine.TryParseRange("2026-03-01 - 2026-03-10", ElDatePickerType.DateRange, null, out var start, out var end));
        Assert.Equal(new DateTime(2026, 3, 1), start);
        Assert.Equal(new DateTime(2026, 3, 10), end);

        Assert.True(ElDateEngine.TryParseRange("2026-03-10 - 2026-03-01", ElDatePickerType.DateRange, null, out var reverseStart, out var reverseEnd));
        Assert.Equal(new DateTime(2026, 3, 1), reverseStart);
        Assert.Equal(new DateTime(2026, 3, 10), reverseEnd);

        Assert.False(ElDateEngine.TryParseRange("2026-03-01", ElDatePickerType.DateRange, null, out _, out _));
        Assert.False(ElDateEngine.TryParseRange("2026-03-01 - bad", ElDatePickerType.DateRange, null, out _, out _));
    }

    [Fact]
    public void ElTimeEngine_ShouldFormatAndParse()
    {
        var time = new TimeSpan(9, 5, 7);
        Assert.Equal("09:05:07", ElTimeEngine.Format(time, null));
        Assert.Equal("09:05", ElTimeEngine.Format(time, "HH:mm"));
        Assert.Equal("9:5:7", ElTimeEngine.Format(time, "H:m:s"));

        Assert.True(ElTimeEngine.TryParse("09:05:07", out var parsed));
        Assert.Equal(time, parsed);
        Assert.True(ElTimeEngine.TryParse("9:05", out var shortTime));
        Assert.Equal(new TimeSpan(9, 5, 0), shortTime);
        Assert.False(ElTimeEngine.TryParse("24:00", out _));
        Assert.False(ElTimeEngine.TryParse("12:60", out _));
        Assert.False(ElTimeEngine.TryParse("abc", out _));
        Assert.False(ElTimeEngine.TryParse("", out _));
    }
}
