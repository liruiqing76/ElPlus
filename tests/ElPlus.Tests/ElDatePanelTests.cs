namespace ElPlus.Tests;

[Collection("M4")]
public class ElDatePanelTests
{
    private static ElDatePanel CreatePanel(ElDatePickerType type = ElDatePickerType.Date) => new()
    {
        Type = type,
        Today = new DateTime(2026, 3, 15),
        ViewDate = new DateTime(2026, 3, 15),
    };

    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        var panel = new ElDatePanel();
        Assert.Equal(ElDatePickerType.Date, panel.Type);
        Assert.Equal(ElDatePanelView.Date, panel.View);
        Assert.Equal(DayOfWeek.Monday, panel.FirstDayOfWeek);
        Assert.False(panel.IsRange);
        Assert.False(panel.HasTime);
        Assert.False(panel.IsPendingRange);
        Assert.Null(panel.SelectedStart);
        Assert.Null(panel.SelectedEnd);
    }

    [Fact]
    public void Titles_ShouldReflectViewAndDecade()
    {
        var panel = CreatePanel();
        Assert.Equal("2026", panel.YearText);
        Assert.Equal("3 月", panel.MonthText);

        panel.View = ElDatePanelView.Year;
        Assert.Equal("2020 - 2029", panel.YearText);
    }

    [Fact]
    public void Navigate_ShouldMoveMonthYearDecadeByView()
    {
        var panel = CreatePanel();
        panel.Navigate(1);
        Assert.Equal(new DateTime(2026, 4, 15), panel.ViewDate);
        panel.Navigate(-1);
        Assert.Equal(new DateTime(2026, 3, 15), panel.ViewDate);

        panel.View = ElDatePanelView.Month;
        panel.Navigate(1);
        Assert.Equal(2027, panel.ViewDate.Year);
        panel.Navigate(-1);
        Assert.Equal(2026, panel.ViewDate.Year);

        panel.View = ElDatePanelView.Year;
        panel.Navigate(1);
        Assert.Equal(2036, panel.ViewDate.Year);
        panel.Navigate(-1);
        Assert.Equal(2026, panel.ViewDate.Year);

        panel.View = ElDatePanelView.Date;
        panel.NavigateYear(1);
        Assert.Equal(2027, panel.ViewDate.Year);
    }

    [Fact]
    public void GoToToday_ShouldResetViewToToday()
    {
        var panel = CreatePanel();
        panel.View = ElDatePanelView.Month;
        panel.ViewDate = new DateTime(2030, 1, 1);
        panel.GoToToday();
        Assert.Equal(ElDatePanelView.Date, panel.View);
        Assert.Equal(new DateTime(2026, 3, 15), panel.ViewDate);
    }

    [Fact]
    public void Select_Single_ShouldCommitAndSyncView()
    {
        var panel = CreatePanel();
        var completed = panel.Select(new DateTime(2026, 5, 20));
        Assert.True(completed);
        Assert.Equal(new DateTime(2026, 5, 20), panel.SelectedStart);
        Assert.Null(panel.SelectedEnd);
        Assert.Equal(5, panel.ViewDate.Month);
        Assert.False(panel.IsPendingRange);
    }

    [Fact]
    public void Select_Range_ShouldCompleteOnSecondClick_AndNormalizeReverse()
    {
        var panel = CreatePanel(ElDatePickerType.DateRange);
        Assert.False(panel.Select(new DateTime(2026, 3, 20)));
        Assert.True(panel.IsPendingRange);
        Assert.Equal(new DateTime(2026, 3, 20), panel.SelectedStart);
        Assert.Null(panel.SelectedEnd);

        Assert.True(panel.Select(new DateTime(2026, 3, 10)));
        Assert.Equal(new DateTime(2026, 3, 10), panel.SelectedStart);
        Assert.Equal(new DateTime(2026, 3, 20), panel.SelectedEnd);
        Assert.False(panel.IsPendingRange);
    }

    [Fact]
    public void Select_Range_SameDay_ShouldSetEqualEndpoints()
    {
        var panel = CreatePanel(ElDatePickerType.DateRange);
        Assert.False(panel.Select(new DateTime(2026, 3, 10)));
        Assert.True(panel.Select(new DateTime(2026, 3, 10)));
        Assert.Equal(new DateTime(2026, 3, 10), panel.SelectedStart);
        Assert.Equal(new DateTime(2026, 3, 10), panel.SelectedEnd);
    }

    [Fact]
    public void Select_ShouldRejectDisabledDate()
    {
        var panel = CreatePanel();
        panel.DisabledDate = d => d.Day == 15;
        Assert.False(panel.Select(new DateTime(2026, 3, 15)));
        Assert.Null(panel.SelectedStart);
        Assert.True(panel.Select(new DateTime(2026, 3, 16)));
        Assert.Equal(new DateTime(2026, 3, 16), panel.SelectedStart);
    }

    [Fact]
    public void Select_MonthAndYearViews_ShouldReturnToDateView()
    {
        var monthPanel = CreatePanel(ElDatePickerType.Month);
        monthPanel.View = ElDatePanelView.Month;
        Assert.True(monthPanel.Select(new DateTime(2026, 7, 1)));
        Assert.Equal(new DateTime(2026, 7, 1), monthPanel.SelectedStart);
        Assert.Equal(ElDatePanelView.Date, monthPanel.View);

        var yearPanel = CreatePanel(ElDatePickerType.Year);
        yearPanel.View = ElDatePanelView.Year;
        Assert.True(yearPanel.Select(new DateTime(2028, 1, 1)));
        Assert.Equal(new DateTime(2028, 1, 1), yearPanel.SelectedStart);
        Assert.Equal(ElDatePanelView.Date, yearPanel.View);
    }

    [Fact]
    public void DateTimeSelection_ShouldPreserveAndUpdateTime()
    {
        var panel = CreatePanel(ElDatePickerType.DateTime);
        panel.SetSelection(new DateTime(2026, 3, 10, 8, 30, 0), null);
        Assert.True(panel.Select(new DateTime(2026, 3, 12)));
        Assert.Equal(new DateTime(2026, 3, 12, 8, 30, 0), panel.SelectedStart);

        panel.SetStartTime(new TimeSpan(22, 15, 30));
        Assert.Equal(new DateTime(2026, 3, 12, 22, 15, 30), panel.SelectedStart);
    }

    [Fact]
    public void DateTimeRangeSelection_ShouldUpdateEndTime()
    {
        var panel = CreatePanel(ElDatePickerType.DateTimeRange);
        panel.SetSelection(new DateTime(2026, 3, 10, 9, 0, 0), new DateTime(2026, 3, 12, 18, 0, 0));
        panel.SetEndTime(new TimeSpan(23, 59, 59));
        Assert.Equal(new DateTime(2026, 3, 12, 23, 59, 59), panel.SelectedEnd);
        panel.SetStartTime(new TimeSpan(1, 2, 3));
        Assert.Equal(new DateTime(2026, 3, 10, 1, 2, 3), panel.SelectedStart);
    }

    [Fact]
    public void BuildCells_ShouldReflectCurrentView()
    {
        var panel = CreatePanel();
        Assert.Equal(42, panel.BuildCells().Count);

        panel.View = ElDatePanelView.Month;
        Assert.Equal(12, panel.BuildCells().Count);

        panel.View = ElDatePanelView.Year;
        var years = panel.BuildCells();
        Assert.Equal(10, years.Count);
        Assert.Equal(2020, years[0].Date.Year);
    }
}
