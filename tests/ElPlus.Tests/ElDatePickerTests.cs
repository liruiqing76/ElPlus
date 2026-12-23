using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ElPlus.Tests;

[Collection("M4")]
public class ElDatePickerTests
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

    private static ElDateCell Cell(ListBox listBox, DateTime date) =>
        listBox.Items.Cast<ElDateCell>().Single(c => c.Date == date);

    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var picker = new ElDatePicker();
            Assert.Equal(ElDatePickerType.Date, picker.Type);
            Assert.Null(picker.Value);
            Assert.Null(picker.EndValue);
            Assert.Null(picker.Format);
            Assert.Null(picker.DisabledDate);
            Assert.Equal(DayOfWeek.Monday, picker.FirstDayOfWeek);
            Assert.True(picker.Editable);
            Assert.False(picker.Clearable);
            Assert.False(picker.IsDropDownOpen);
            Assert.Equal(string.Empty, picker.ValueText);
            Assert.False(picker.HasSelection);
            Assert.False(picker.IsRange);
            Assert.Null(picker.Placeholder);
            Assert.Null(picker.Size);
            Assert.Empty(picker.Shortcuts);
        });
    }

    [Fact]
    public void Template_ShouldApply()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var picker = new ElDatePicker { Placeholder = "请选择日期" };
            var window = Wpf.ShowOffscreen(picker, 300, 160);
            try
            {
                Wpf.DoEvents();
                Assert.NotNull(picker.Template);
                Assert.IsType<Border>(picker.Template!.FindName(ElDatePicker.PartRoot, picker));
                Assert.IsType<TextBox>(picker.Template.FindName(ElDatePicker.PartTextBox, picker));
                Assert.IsType<Button>(picker.Template.FindName(ElDatePicker.PartClear, picker));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ManualInput_ShouldParseAndFallback()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var picker = new ElDatePicker();
            var window = Wpf.ShowOffscreen(picker, 300, 160);
            try
            {
                Wpf.DoEvents();
                var box = (TextBox)picker.Template!.FindName(ElDatePicker.PartTextBox, picker)!;
                box.Text = "2026-03-18";
                M4TestUtil.RaiseKey(box, Key.Enter);
                Assert.Equal(new DateTime(2026, 3, 18), picker.Value);
                Assert.Equal("2026-03-18", picker.ValueText);
                Assert.True(picker.HasSelection);

                box.Text = "bad-date";
                M4TestUtil.RaiseKey(box, Key.Enter);
                Assert.Equal(new DateTime(2026, 3, 18), picker.Value);
                Assert.Equal("2026-03-18", box.Text);

                box.Text = string.Empty;
                M4TestUtil.RaiseKey(box, Key.Enter);
                Assert.Null(picker.Value);
                Assert.False(picker.HasSelection);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ManualRangeInput_ShouldParseAndNormalize()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var picker = new ElDatePicker { Type = ElDatePickerType.DateRange };
            var window = Wpf.ShowOffscreen(picker, 320, 160);
            try
            {
                Wpf.DoEvents();
                var box = (TextBox)picker.Template!.FindName(ElDatePicker.PartTextBox, picker)!;
                box.Text = "2026-03-20 - 2026-03-10";
                M4TestUtil.RaiseKey(box, Key.Enter);
                Assert.Equal(new DateTime(2026, 3, 10), picker.Value);
                Assert.Equal(new DateTime(2026, 3, 20), picker.EndValue);
                Assert.Equal("2026-03-10 - 2026-03-20", picker.ValueText);

                box.Text = "2026-03-20";
                M4TestUtil.RaiseKey(box, Key.Enter);
                Assert.Equal(new DateTime(2026, 3, 10), picker.Value);
                Assert.Equal("2026-03-10 - 2026-03-20", box.Text);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void OpenPanel_ShouldShowCurrentMonth_AndCloseOnEscape()
    {
        Wpf.EnsureTheme();
        WithClock(new DateTime(2026, 3, 15), () => Wpf.Run(() =>
        {
            var picker = new ElDatePicker();
            var window = Wpf.ShowOffscreen(picker, 320, 200);
            try
            {
                Wpf.DoEvents();
                picker.IsDropDownOpen = true;
                Wpf.DoEvents();
                Assert.Equal(1, OverlayManager.GetOpenCount(window));

                var listBox = M4TestUtil.FindDescendant<ListBox>(window);
                Assert.NotNull(listBox);
                var cells = listBox!.Items.Cast<ElDateCell>().ToList();
                Assert.Equal(42, cells.Count);
                Assert.True(cells.Single(c => c.Date == new DateTime(2026, 3, 15)).IsToday);

                M4TestUtil.RaiseKey(listBox, Key.Escape);
                Wpf.DoEvents();
                Assert.False(picker.IsDropDownOpen);
                Assert.Equal(0, OverlayManager.GetOpenCount(window));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        }));
    }

    [Fact]
    public void SelectDate_ShouldCommitAndClose()
    {
        Wpf.EnsureTheme();
        WithClock(new DateTime(2026, 3, 15), () => Wpf.Run(() =>
        {
            var picker = new ElDatePicker();
            var changes = 0;
            picker.ValueChanged += (_, _) => changes++;
            var window = Wpf.ShowOffscreen(picker, 320, 200);
            try
            {
                Wpf.DoEvents();
                picker.IsDropDownOpen = true;
                Wpf.DoEvents();
                var listBox = M4TestUtil.FindDescendant<ListBox>(window)!;
                listBox.SelectedItem = Cell(listBox, new DateTime(2026, 3, 18));
                M4TestUtil.RaiseKey(listBox, Key.Enter);

                Assert.Equal(new DateTime(2026, 3, 18), picker.Value);
                Assert.Equal("2026-03-18", picker.ValueText);
                Assert.False(picker.IsDropDownOpen);
                Assert.Equal(0, OverlayManager.GetOpenCount(window));
                Assert.True(changes >= 1);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        }));
    }

    [Fact]
    public void DisabledDate_ShouldNotBeSelectable()
    {
        Wpf.EnsureTheme();
        WithClock(new DateTime(2026, 3, 15), () => Wpf.Run(() =>
        {
            var picker = new ElDatePicker { DisabledDate = d => d.Day == 18 };
            var window = Wpf.ShowOffscreen(picker, 320, 200);
            try
            {
                Wpf.DoEvents();
                picker.IsDropDownOpen = true;
                Wpf.DoEvents();
                var listBox = M4TestUtil.FindDescendant<ListBox>(window)!;
                var disabled = Cell(listBox, new DateTime(2026, 3, 18));
                Assert.True(disabled.IsDisabled);
                listBox.SelectedItem = disabled;
                M4TestUtil.RaiseKey(listBox, Key.Enter);

                Assert.Null(picker.Value);
                Assert.True(picker.IsDropDownOpen);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        }));
    }

    [Fact]
    public void RangeSelection_ShouldHandleReverseOrder()
    {
        Wpf.EnsureTheme();
        WithClock(new DateTime(2026, 3, 15), () => Wpf.Run(() =>
        {
            var picker = new ElDatePicker { Type = ElDatePickerType.DateRange };
            var window = Wpf.ShowOffscreen(picker, 340, 220);
            try
            {
                Wpf.DoEvents();
                picker.IsDropDownOpen = true;
                Wpf.DoEvents();
                var listBox = M4TestUtil.FindDescendant<ListBox>(window)!;

                listBox.SelectedItem = Cell(listBox, new DateTime(2026, 3, 20));
                M4TestUtil.RaiseKey(listBox, Key.Enter);
                Wpf.DoEvents();
                Assert.True(picker.IsDropDownOpen);
                Assert.Null(picker.Value);

                listBox.SelectedItem = Cell(listBox, new DateTime(2026, 3, 10));
                M4TestUtil.RaiseKey(listBox, Key.Enter);

                Assert.Equal(new DateTime(2026, 3, 10), picker.Value);
                Assert.Equal(new DateTime(2026, 3, 20), picker.EndValue);
                Assert.Equal("2026-03-10 - 2026-03-20", picker.ValueText);
                Assert.False(picker.IsDropDownOpen);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        }));
    }

    [Fact]
    public void MonthType_ShouldShowMonthsAndSelect()
    {
        Wpf.EnsureTheme();
        WithClock(new DateTime(2026, 3, 15), () => Wpf.Run(() =>
        {
            var picker = new ElDatePicker { Type = ElDatePickerType.Month, Value = new DateTime(2026, 3, 1) };
            var window = Wpf.ShowOffscreen(picker, 320, 220);
            try
            {
                Wpf.DoEvents();
                Assert.Equal("2026-03", picker.ValueText);
                picker.IsDropDownOpen = true;
                Wpf.DoEvents();
                var listBox = M4TestUtil.FindDescendant<ListBox>(window)!;
                var cells = listBox.Items.Cast<ElDateCell>().ToList();
                Assert.Equal(12, cells.Count);
                Assert.True(cells.Single(c => c.Date == new DateTime(2026, 3, 1)).IsSelected);

                listBox.SelectedItem = Cell(listBox, new DateTime(2026, 7, 1));
                M4TestUtil.RaiseKey(listBox, Key.Enter);
                Assert.Equal(new DateTime(2026, 7, 1), picker.Value);
                Assert.Equal("2026-07", picker.ValueText);
                Assert.False(picker.IsDropDownOpen);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        }));
    }

    [Fact]
    public void YearType_ShouldShowYearsAndSelect()
    {
        Wpf.EnsureTheme();
        WithClock(new DateTime(2026, 3, 15), () => Wpf.Run(() =>
        {
            var picker = new ElDatePicker { Type = ElDatePickerType.Year, Value = new DateTime(2026, 1, 1) };
            var window = Wpf.ShowOffscreen(picker, 320, 220);
            try
            {
                Wpf.DoEvents();
                Assert.Equal("2026", picker.ValueText);
                picker.IsDropDownOpen = true;
                Wpf.DoEvents();
                var listBox = M4TestUtil.FindDescendant<ListBox>(window)!;
                var cells = listBox.Items.Cast<ElDateCell>().ToList();
                Assert.Equal(10, cells.Count);
                Assert.Equal(2020, cells[0].Date.Year);

                listBox.SelectedItem = Cell(listBox, new DateTime(2028, 1, 1));
                M4TestUtil.RaiseKey(listBox, Key.Enter);
                Assert.Equal(new DateTime(2028, 1, 1), picker.Value);
                Assert.Equal("2028", picker.ValueText);
                Assert.False(picker.IsDropDownOpen);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        }));
    }

    [Fact]
    public void DateTimeType_ShouldSelectDateAndTimeByKeyboard()
    {
        Wpf.EnsureTheme();
        WithClock(new DateTime(2026, 3, 15), () => Wpf.Run(() =>
        {
            var picker = new ElDatePicker { Type = ElDatePickerType.DateTime };
            var window = Wpf.ShowOffscreen(picker, 340, 240);
            try
            {
                Wpf.DoEvents();
                picker.IsDropDownOpen = true;
                Wpf.DoEvents();
                var listBox = M4TestUtil.FindDescendant<ListBox>(window)!;
                listBox.SelectedItem = Cell(listBox, new DateTime(2026, 3, 18));
                M4TestUtil.RaiseKey(listBox, Key.Enter);
                Wpf.DoEvents();
                Assert.True(picker.IsDropDownOpen);

                var timeBoxes = M4TestUtil.FindDescendants<TextBox>(window).Where(t => t.MaxLength == 2).ToList();
                Assert.Equal(3, timeBoxes.Count);
                timeBoxes[0].Text = "10";
                timeBoxes[1].Text = "20";
                timeBoxes[2].Text = "30";
                M4TestUtil.RaiseKey(timeBoxes[0], Key.Enter);

                Assert.Equal(new DateTime(2026, 3, 18, 10, 20, 30), picker.Value);
                Assert.Equal("2026-03-18 10:20:30", picker.ValueText);
                Assert.False(picker.IsDropDownOpen);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        }));
    }

    [Fact]
    public void DateTimeRange_ShouldEditEndTimeAndConfirm()
    {
        Wpf.EnsureTheme();
        WithClock(new DateTime(2026, 3, 15), () => Wpf.Run(() =>
        {
            var picker = new ElDatePicker { Type = ElDatePickerType.DateTimeRange };
            var window = Wpf.ShowOffscreen(picker, 380, 280);
            try
            {
                Wpf.DoEvents();
                picker.IsDropDownOpen = true;
                Wpf.DoEvents();
                var listBox = M4TestUtil.FindDescendant<ListBox>(window)!;
                listBox.SelectedItem = Cell(listBox, new DateTime(2026, 3, 10));
                M4TestUtil.RaiseKey(listBox, Key.Enter);
                Wpf.DoEvents();
                listBox.SelectedItem = Cell(listBox, new DateTime(2026, 3, 12));
                M4TestUtil.RaiseKey(listBox, Key.Enter);
                Wpf.DoEvents();
                Assert.True(picker.IsDropDownOpen);

                var timeBoxes = M4TestUtil.FindDescendants<TextBox>(window).Where(t => t.MaxLength == 2).ToList();
                Assert.Equal(6, timeBoxes.Count);
                timeBoxes[3].Text = "18";
                timeBoxes[4].Text = "00";
                timeBoxes[5].Text = "00";
                var confirm = M4TestUtil.FindDescendants<Button>(window).Single(b => Equals(b.Content, "确定"));
                M4TestUtil.Click(confirm);

                Assert.Equal(new DateTime(2026, 3, 10), picker.Value);
                Assert.Equal(new DateTime(2026, 3, 12, 18, 0, 0), picker.EndValue);
                Assert.Equal("2026-03-10 00:00:00 - 2026-03-12 18:00:00", picker.ValueText);
                Assert.False(picker.IsDropDownOpen);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        }));
    }

    [Fact]
    public void Shortcuts_ShouldApplyRangeAndClose()
    {
        Wpf.EnsureTheme();
        WithClock(new DateTime(2026, 3, 15), () => Wpf.Run(() =>
        {
            var picker = new ElDatePicker { Type = ElDatePickerType.DateRange };
            picker.Shortcuts.Add(ElDateShortcut.CreateRange("近一周", today => (today.AddDays(-6), today)));
            var window = Wpf.ShowOffscreen(picker, 380, 220);
            try
            {
                Wpf.DoEvents();
                picker.IsDropDownOpen = true;
                Wpf.DoEvents();
                var shortcut = M4TestUtil.FindDescendants<Button>(window).Single(b => Equals(b.Content, "近一周"));
                M4TestUtil.Click(shortcut);

                Assert.Equal(new DateTime(2026, 3, 9), picker.Value);
                Assert.Equal(new DateTime(2026, 3, 15), picker.EndValue);
                Assert.False(picker.IsDropDownOpen);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        }));
    }

    [Fact]
    public void KeyboardNavigation_ShouldMoveActiveCellAndSelect()
    {
        Wpf.EnsureTheme();
        WithClock(new DateTime(2026, 3, 15), () => Wpf.Run(() =>
        {
            var picker = new ElDatePicker();
            var window = Wpf.ShowOffscreen(picker, 320, 220);
            try
            {
                Wpf.DoEvents();
                picker.IsDropDownOpen = true;
                Wpf.DoEvents();
                var listBox = M4TestUtil.FindDescendant<ListBox>(window)!;

                M4TestUtil.RaiseKey(listBox, Key.Left);
                Assert.Equal(new DateTime(2026, 3, 14), ((ElDateCell)listBox.SelectedItem).Date);
                M4TestUtil.RaiseKey(listBox, Key.Down);
                Assert.Equal(new DateTime(2026, 3, 21), ((ElDateCell)listBox.SelectedItem).Date);
                M4TestUtil.RaiseKey(listBox, Key.Enter);
                Assert.Equal(new DateTime(2026, 3, 21), picker.Value);
                Assert.False(picker.IsDropDownOpen);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        }));
    }

    [Fact]
    public void ClearableAndCustomFormat_ShouldWork()
    {
        Wpf.EnsureTheme();
        WithClock(new DateTime(2026, 3, 15), () => Wpf.Run(() =>
        {
            var picker = new ElDatePicker
            {
                Clearable = true,
                Format = "yyyy/MM/dd",
                Value = new DateTime(2026, 3, 15),
            };
            var window = Wpf.ShowOffscreen(picker, 320, 160);
            try
            {
                Wpf.DoEvents();
                Assert.Equal("2026/03/15", picker.ValueText);
                var clear = (Button)picker.Template!.FindName(ElDatePicker.PartClear, picker)!;
                Assert.Equal(Visibility.Visible, clear.Visibility);
                M4TestUtil.Click(clear);
                Assert.Null(picker.Value);
                Assert.Equal(string.Empty, picker.ValueText);
                Assert.False(picker.HasSelection);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        }));
    }

    [Fact]
    public void NonEditable_ShouldOpenByKeyboard()
    {
        Wpf.EnsureTheme();
        WithClock(new DateTime(2026, 3, 15), () => Wpf.Run(() =>
        {
            var picker = new ElDatePicker { Editable = false };
            var window = Wpf.ShowOffscreen(picker, 320, 200);
            try
            {
                Wpf.DoEvents();
                var box = (TextBox)picker.Template!.FindName(ElDatePicker.PartTextBox, picker)!;
                Assert.True(box.IsReadOnly);
                M4TestUtil.RaiseKey(picker, Key.Down);
                Wpf.DoEvents();
                Assert.True(picker.IsDropDownOpen);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        }));
    }

    [Fact]
    public void FormReset_ShouldRestoreInitialValues()
    {
        Wpf.EnsureTheme();
        WithClock(new DateTime(2026, 3, 15), () => Wpf.Run(() =>
        {
            var picker = new ElDatePicker { Type = ElDatePickerType.DateRange };
            var window = Wpf.ShowOffscreen(picker, 320, 160);
            try
            {
                Wpf.DoEvents();
                picker.Value = new DateTime(2026, 3, 1);
                picker.EndValue = new DateTime(2026, 3, 5);
                Assert.NotNull(((IElFormControl)picker).GetFormValue());
                ((IElFormControl)picker).ResetFormValue();
                Assert.Null(picker.Value);
                Assert.Null(picker.EndValue);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        }));
    }
}
