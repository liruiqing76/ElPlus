using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ElPlus.Tests;

[Collection("M4")]
public class ElCalendarTests
{
    private static void WithClock(DateTime now, Action action)
    {
        try
        {
            ElClock.SetProvider(() => now);
            action();
        }
        finally
        {
            ElClock.SetProvider(null);
        }
    }

    [Fact]
    public void Defaults_ShouldSelectTodayFromClock()
    {
        Wpf.EnsureTheme();
        WithClock(new DateTime(2026, 3, 15, 8, 0, 0), () => Wpf.Run(() =>
        {
            var calendar = new ElCalendar();
            Assert.Equal(new DateTime(2026, 3, 15), calendar.Value);
            Assert.Equal(new DateTime(2026, 3, 15), calendar.ViewDate);
            Assert.Equal("2026 年 3 月", calendar.HeaderText);
            Assert.Equal(42, calendar.Cells.Count);
            Assert.Equal(7, calendar.WeekDays.Count);
            Assert.Equal("一", calendar.WeekDays[0]);
            Assert.Null(calendar.DisabledDate);
            Assert.Equal(DayOfWeek.Monday, calendar.FirstDayOfWeek);
            var today = calendar.Cells.Single(c => c.Date == new DateTime(2026, 3, 15));
            Assert.True(today.IsToday);
            Assert.True(today.IsSelected);
        }));
    }

    [Fact]
    public void DefaultDateTimeValue_ShouldFallbackToTodayWithoutThrowing()
    {
        // 绑定在 DataContext 就绪前写入 DateTime.MinValue（依赖属性默认值）时不能日期下溢崩溃
        Wpf.EnsureTheme();
        WithClock(new DateTime(2026, 3, 15), () => Wpf.Run(() =>
        {
            var calendar = new ElCalendar();
            var exception = Record.Exception(() => calendar.Value = default);
            Assert.Null(exception);
            Assert.Equal(new DateTime(2026, 3, 15), calendar.ViewDate);
            Assert.Equal("2026 年 3 月", calendar.HeaderText);
            Assert.Equal(42, calendar.Cells.Count);
            Assert.DoesNotContain(calendar.Cells, c => c.IsSelected);

            // 页面切换仍可正常工作（展示日期已被回退到今天）
            calendar.PreviousMonth();
            Assert.Equal("2026 年 2 月", calendar.HeaderText);
            calendar.NextMonth();
            Assert.Equal("2026 年 3 月", calendar.HeaderText);
        }));
    }

    [Fact]
    public void FirstDayOfWeek_ShouldReorderWeekHeaderAndGrid()
    {
        Wpf.EnsureTheme();
        WithClock(new DateTime(2026, 3, 15), () => Wpf.Run(() =>
        {
            var calendar = new ElCalendar { FirstDayOfWeek = DayOfWeek.Sunday };
            Assert.Equal("日", calendar.WeekDays[0]);
            Assert.Equal(new DateTime(2026, 3, 1), calendar.Cells[0].Date);
        }));
    }

    [Fact]
    public void Template_ShouldApplyAndExposeParts()
    {
        Wpf.EnsureTheme();
        WithClock(new DateTime(2026, 3, 15), () => Wpf.Run(() =>
        {
            var calendar = new ElCalendar();
            var window = Wpf.ShowOffscreen(calendar, 360, 360);
            try
            {
                Wpf.DoEvents();
                Assert.NotNull(calendar.Template);
                Assert.IsType<Button>(calendar.Template!.FindName(ElCalendar.PartPrev, calendar));
                Assert.IsType<Button>(calendar.Template.FindName(ElCalendar.PartNext, calendar));
                Assert.IsType<Button>(calendar.Template.FindName(ElCalendar.PartToday, calendar));
                Assert.IsType<TextBlock>(calendar.Template.FindName(ElCalendar.PartTitle, calendar));
                Assert.IsType<ListBox>(calendar.Template.FindName(ElCalendar.PartList, calendar));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        }));
    }

    [Fact]
    public void PrevNextAndToday_ShouldNavigateViewWithoutChangingValue()
    {
        Wpf.EnsureTheme();
        WithClock(new DateTime(2026, 3, 15), () => Wpf.Run(() =>
        {
            var calendar = new ElCalendar();
            var window = Wpf.ShowOffscreen(calendar, 360, 360);
            try
            {
                Wpf.DoEvents();
                var prev = (Button)calendar.Template!.FindName(ElCalendar.PartPrev, calendar)!;
                var next = (Button)calendar.Template.FindName(ElCalendar.PartNext, calendar)!;
                var today = (Button)calendar.Template.FindName(ElCalendar.PartToday, calendar)!;

                M4TestUtil.Click(prev);
                Assert.Equal("2026 年 2 月", calendar.HeaderText);
                Assert.Equal(new DateTime(2026, 3, 15), calendar.Value);

                M4TestUtil.Click(next);
                M4TestUtil.Click(next);
                Assert.Equal("2026 年 4 月", calendar.HeaderText);

                M4TestUtil.Click(today);
                Assert.Equal("2026 年 3 月", calendar.HeaderText);
                Assert.Equal(new DateTime(2026, 3, 15), calendar.Value);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        }));
    }

    [Fact]
    public void SelectingCell_ShouldUpdateValueAndRaiseEvent()
    {
        Wpf.EnsureTheme();
        WithClock(new DateTime(2026, 3, 15), () => Wpf.Run(() =>
        {
            var calendar = new ElCalendar();
            var selected = 0;
            calendar.DateSelected += (_, _) => selected++;
            var window = Wpf.ShowOffscreen(calendar, 360, 360);
            try
            {
                Wpf.DoEvents();
                var list = (ListBox)calendar.Template!.FindName(ElCalendar.PartList, calendar)!;
                var target = list.Items.Cast<ElDateCell>().Single(c => c.Date == new DateTime(2026, 3, 20));
                list.SelectedItem = target;
                M4TestUtil.RaiseKey(list, Key.Enter);

                Assert.Equal(new DateTime(2026, 3, 20), calendar.Value);
                Assert.Equal(1, selected);
                Assert.Equal(new DateTime(2026, 3, 20), calendar.ViewDate);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        }));
    }

    [Fact]
    public void DisabledDate_ShouldPreventSelection()
    {
        Wpf.EnsureTheme();
        WithClock(new DateTime(2026, 3, 15), () => Wpf.Run(() =>
        {
            var calendar = new ElCalendar { DisabledDate = d => d.Day == 20 };
            var selected = 0;
            calendar.DateSelected += (_, _) => selected++;
            var window = Wpf.ShowOffscreen(calendar, 360, 360);
            try
            {
                Wpf.DoEvents();
                var list = (ListBox)calendar.Template!.FindName(ElCalendar.PartList, calendar)!;
                var disabled = list.Items.Cast<ElDateCell>().Single(c => c.Date == new DateTime(2026, 3, 20));
                Assert.True(disabled.IsDisabled);
                list.SelectedItem = disabled;
                M4TestUtil.RaiseKey(list, Key.Enter);

                Assert.Equal(new DateTime(2026, 3, 15), calendar.Value);
                Assert.Equal(0, selected);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        }));
    }

    [Fact]
    public void KeyboardArrows_ShouldMoveSelectionAndMonth()
    {
        Wpf.EnsureTheme();
        WithClock(new DateTime(2026, 3, 15), () => Wpf.Run(() =>
        {
            var calendar = new ElCalendar();
            var window = Wpf.ShowOffscreen(calendar, 360, 360);
            try
            {
                Wpf.DoEvents();
                var list = (ListBox)calendar.Template!.FindName(ElCalendar.PartList, calendar)!;
                M4TestUtil.RaiseKey(list, Key.Left);
                Assert.Equal(new DateTime(2026, 3, 14), calendar.Value);
                M4TestUtil.RaiseKey(list, Key.Right);
                Assert.Equal(new DateTime(2026, 3, 15), calendar.Value);
                M4TestUtil.RaiseKey(list, Key.Down);
                Assert.Equal(new DateTime(2026, 3, 22), calendar.Value);
                M4TestUtil.RaiseKey(list, Key.PageDown);
                Assert.Equal(new DateTime(2026, 4, 22), calendar.Value);
                Assert.Equal("2026 年 4 月", calendar.HeaderText);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        }));
    }

    [Fact]
    public void FormReset_ShouldRestoreInitialValue()
    {
        Wpf.EnsureTheme();
        WithClock(new DateTime(2026, 3, 15), () => Wpf.Run(() =>
        {
            var calendar = new ElCalendar();
            var window = Wpf.ShowOffscreen(calendar, 360, 360);
            try
            {
                Wpf.DoEvents();
                Assert.Equal(new DateTime(2026, 3, 15), ((IElFormControl)calendar).GetFormValue());
                calendar.Value = new DateTime(2026, 3, 20);
                ((IElFormControl)calendar).ResetFormValue();
                Assert.Equal(new DateTime(2026, 3, 15), calendar.Value);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        }));
    }
}
