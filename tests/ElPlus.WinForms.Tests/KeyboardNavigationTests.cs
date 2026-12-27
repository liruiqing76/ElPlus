using System.Drawing;
using System.Windows.Forms;

namespace ElPlus.WinForms.Tests;

/// <summary>P2-5 键盘导航：下拉选择 / 自动补全 / 日期面板 / 评分 / 滑块 / 表格。</summary>
public class KeyboardNavigationTests
{
    private sealed class TestSelect : ElSelect
    {
        public bool ClaimsInput(Keys key) => IsInputKey(key);
    }

    private sealed class TestDatePicker : ElDatePicker
    {
        public bool ClaimsInput(Keys key) => IsInputKey(key);
    }

    private sealed class SampleRow
    {
        public SampleRow(string name) => Name = name;

        public string Name { get; }
    }

    [Fact]
    public void Select_HomeEnd_ShouldSelectFirstAndLastEnabledOptionWhenClosed()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                ElWinOverlayManager.CloseAll();
                var select = new ElSelect { Width = 200, AutomaticDropdown = false };
                select.Items.Add(new ElOption("A", "a"));
                select.Items.Add(new ElOption("B", "b") { Disabled = true });
                select.Items.Add(new ElOption("C", "c"));
                select.Items.Add(new ElOption("D", "d"));
                select.Items.Add(new ElOption("E", "e"));
                using var form = WinFormsTestHost.ShowOffscreen(select, 420, 260);

                select.SelectedIndex = 2;
                WinFormsTestHost.SendKey(select, Keys.Home);
                Assert.Equal(0, select.SelectedIndex);

                WinFormsTestHost.SendKey(select, Keys.End);
                Assert.Equal(4, select.SelectedIndex);
            }
            finally
            {
                ElWinOverlayManager.CloseAll();
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void Select_DropdownKeyboard_ShouldSkipDisabledAndSupportHomeEndPage()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                ElWinOverlayManager.CloseAll();
                var select = new ElSelect { Width = 200, AutomaticDropdown = false };
                for (var i = 0; i < 12; i++)
                {
                    select.Items.Add(new ElOption($"O{i}", i) { Disabled = i == 1 });
                }

                using var form = WinFormsTestHost.ShowOffscreen(select, 420, 260);
                select.SelectedIndex = 0;
                select.ToggleDropdown();
                WinFormsTestHost.DoEvents();
                Assert.True(ElWinOverlayManager.IsDropdownVisible);

                WinFormsTestHost.SendKey(select, Keys.Down);
                WinFormsTestHost.SendKey(select, Keys.Enter);
                WinFormsTestHost.DoEvents();
                Assert.Equal(2, select.SelectedIndex);
                Assert.False(ElWinOverlayManager.IsDropdownVisible);

                select.ToggleDropdown();
                WinFormsTestHost.DoEvents();
                WinFormsTestHost.SendKey(select, Keys.End);
                WinFormsTestHost.SendKey(select, Keys.Enter);
                WinFormsTestHost.DoEvents();
                Assert.Equal(11, select.SelectedIndex);

                select.ToggleDropdown();
                WinFormsTestHost.DoEvents();
                WinFormsTestHost.SendKey(select, Keys.Home);
                WinFormsTestHost.SendKey(select, Keys.PageDown);
                WinFormsTestHost.SendKey(select, Keys.Enter);
                WinFormsTestHost.DoEvents();
                Assert.Equal(8, select.SelectedIndex);

                select.ToggleDropdown();
                WinFormsTestHost.DoEvents();
                WinFormsTestHost.SendKey(select, Keys.PageUp);
                WinFormsTestHost.SendKey(select, Keys.End);
                WinFormsTestHost.SendKey(select, Keys.PageUp);
                // 从末项 11 上一页（8 行）回到索引 3，再回车确认。
                WinFormsTestHost.SendKey(select, Keys.Enter);
                WinFormsTestHost.DoEvents();
                Assert.Equal(3, select.SelectedIndex);
            }
            finally
            {
                ElWinOverlayManager.CloseAll();
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void Select_FilterBoxKeyboard_ShouldForwardNavigationAndClose()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                ElWinOverlayManager.CloseAll();
                var select = new ElSelect { Width = 200, Filterable = true, AutomaticDropdown = false };
                select.Items.Add(new ElOption("A", "a"));
                select.Items.Add(new ElOption("B", "b"));
                select.Items.Add(new ElOption("C", "c"));
                using var form = WinFormsTestHost.ShowOffscreen(select, 420, 260);

                select.ToggleDropdown();
                WinFormsTestHost.DoEvents();
                Assert.True(ElWinOverlayManager.IsDropdownVisible);
                var filterBox = Assert.IsType<TextBox>(Assert.Single(select.Controls.OfType<TextBox>()));

                filterBox.Text = "A";
                filterBox.SelectionStart = filterBox.TextLength;
                WinFormsTestHost.SendKey(filterBox, Keys.Home);
                Assert.Equal(0, filterBox.SelectionStart);
                Assert.True(ElWinOverlayManager.IsDropdownVisible);

                WinFormsTestHost.SendKey(filterBox, Keys.Down);
                WinFormsTestHost.SendKey(filterBox, Keys.Down);
                WinFormsTestHost.SendKey(filterBox, Keys.Enter);
                WinFormsTestHost.DoEvents();
                Assert.Equal(1, select.SelectedIndex);
                Assert.False(ElWinOverlayManager.IsDropdownVisible);

                select.ToggleDropdown();
                WinFormsTestHost.DoEvents();
                Assert.True(ElWinOverlayManager.IsDropdownVisible);
                WinFormsTestHost.SendKey(filterBox, Keys.Escape);
                WinFormsTestHost.DoEvents();
                Assert.False(ElWinOverlayManager.IsDropdownVisible);
            }
            finally
            {
                ElWinOverlayManager.CloseAll();
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void SelectDropdownList_ShouldScrollVisibleWindowAndFollowKeyboard()
    {
        WinFormsTestHost.Run(() =>
        {
            var items = new List<ElOption>();
            for (var i = 0; i < 12; i++)
            {
                items.Add(new ElOption($"Item{i}", i));
            }

            var list = new SelectDropdownList(items, ElWinThemeManager.Current, 1f, -1);
            using var form = WinFormsTestHost.ShowOffscreen(list, 240, 320);
            Assert.Equal(8 * 32 + 8, list.GetPreferredSize(Size.Empty).Height);
            Assert.Equal(0, list.ScrollOffset);

            list.HandleWheel(-120);
            Assert.True(list.ScrollOffset > 0);
            list.HandleWheel(120 * 10);
            Assert.Equal(0, list.ScrollOffset);

            list.MoveHover(1);
            list.MoveHoverPage(1);
            Assert.Equal(8, list.HoveredIndex);
            Assert.Equal(1, list.ScrollOffset);
        });
    }

    [Fact]
    public void DatePanel_HandleKey_ShouldNavigateByViewAndPickActiveCell()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var selected = new DateTime(2026, 12, 24);
                var panel = new DatePanel(
                    ElWinThemeManager.Current,
                    1f,
                    ElDatePickerType.Date,
                    selected,
                    DayOfWeek.Monday,
                    date => date == new DateTime(2026, 12, 25),
                    true);
                DateTime? picked = null;
                panel.DateSelected += date => picked = date;
                using var form = WinFormsTestHost.ShowOffscreen(panel, 340, 420);

                Assert.True(panel.HandleKey(Keys.Right));
                Assert.Equal(new DateTime(2026, 12, 25), panel.ActiveDate);
                Assert.False(panel.HandleKey(Keys.Enter));
                Assert.Null(picked);

                Assert.True(panel.HandleKey(Keys.Right));
                Assert.Equal(new DateTime(2026, 12, 26), panel.ActiveDate);
                Assert.True(panel.HandleKey(Keys.Down));
                Assert.Equal(new DateTime(2027, 1, 2), panel.ActiveDate);
                Assert.True(panel.HandleKey(Keys.PageUp));
                Assert.Equal(new DateTime(2026, 12, 2), panel.ActiveDate);
                Assert.True(panel.HandleKey(Keys.Home));
                Assert.Equal(DateTime.Today, panel.ActiveDate);
                Assert.True(panel.HandleKey(Keys.Space));
                Assert.Equal(DateTime.Today, picked);
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void DatePanel_MonthView_ShouldNavigateByMonthsAndYears()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var panel = new DatePanel(
                    ElWinThemeManager.Current,
                    1f,
                    ElDatePickerType.Month,
                    new DateTime(2026, 12, 24),
                    DayOfWeek.Monday,
                    null,
                    false);
                using var form = WinFormsTestHost.ShowOffscreen(panel, 340, 360);

                Assert.True(panel.HandleKey(Keys.Right));
                Assert.Equal(2027, panel.ActiveDate.Year);
                Assert.Equal(1, panel.ActiveDate.Month);
                Assert.True(panel.HandleKey(Keys.Down));
                Assert.Equal(2027, panel.ActiveDate.Year);
                Assert.Equal(4, panel.ActiveDate.Month);
                Assert.False(panel.HandleKey(Keys.PageUp));
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void DatePicker_Keyboard_ShouldDispatchToPanelOnlyWhenOpen()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                ElWinOverlayManager.CloseAll();
                var picker = new TestDatePicker
                {
                    Width = 220,
                    Value = new DateTime(2026, 12, 24),
                };
                using var form = WinFormsTestHost.ShowOffscreen(picker, 460, 340);
                Assert.False(picker.ClaimsInput(Keys.Space));
                Assert.False(picker.ClaimsInput(Keys.Home));
                Assert.True(picker.ClaimsInput(Keys.Enter));

                picker.OpenPanel();
                WinFormsTestHost.DoEvents();
                Assert.True(picker.IsDropDownOpen);
                Assert.True(picker.ClaimsInput(Keys.Space));
                Assert.True(picker.ClaimsInput(Keys.PageDown));

                WinFormsTestHost.SendKey(picker, Keys.Right);
                WinFormsTestHost.SendKey(picker, Keys.Enter);
                WinFormsTestHost.DoEvents();
                Assert.False(picker.IsDropDownOpen);
                Assert.Equal(new DateTime(2026, 12, 25), picker.Value!.Value.Date);
            }
            finally
            {
                ElWinOverlayManager.CloseAll();
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void AutoComplete_HomeEndPage_ShouldNotHijackEditorOrHover()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                ElWinOverlayManager.CloseAll();
                var auto = new ElAutoComplete { Width = 220, FilterSuggestions = false };
                auto.Suggestions.Add(new ElOption("Alpha", "a"));
                auto.Suggestions.Add(new ElOption("Beta", "b"));
                auto.Suggestions.Add(new ElOption("Gamma", "g"));
                using var form = WinFormsTestHost.ShowOffscreen(auto, 440, 280);
                auto.Text = "x";
                WinFormsTestHost.DoEvents();
                Assert.True(auto.IsDropDownOpen);

                WinFormsTestHost.SendKey(auto.Editor, Keys.Down);
                WinFormsTestHost.SendKey(auto.Editor, Keys.End);
                WinFormsTestHost.SendKey(auto.Editor, Keys.PageDown);
                WinFormsTestHost.SendKey(auto.Editor, Keys.Enter);
                WinFormsTestHost.DoEvents();
                Assert.Equal("Alpha", auto.Text);
                Assert.Equal("a", auto.SelectedValue);
            }
            finally
            {
                ElWinOverlayManager.CloseAll();
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void Rate_And_Slider_ShouldSupportHomeEndAndPageKeys()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var rate = new ElRate { Max = 5, AllowHalf = true, Value = 2.5, Width = 180 };
                using var rateForm = WinFormsTestHost.ShowOffscreen(rate, 320, 120);
                WinFormsTestHost.SendKey(rate, Keys.End);
                Assert.Equal(5, rate.Value);
                WinFormsTestHost.SendKey(rate, Keys.Home);
                Assert.Equal(0, rate.Value);

                var slider = new ElSlider { Min = 0, Max = 100, Step = 2, Value = 20, Width = 240 };
                using var sliderForm = WinFormsTestHost.ShowOffscreen(slider, 320, 120);
                WinFormsTestHost.SendKey(slider, Keys.PageUp);
                Assert.Equal(40, slider.Value);
                WinFormsTestHost.SendKey(slider, Keys.PageDown);
                Assert.Equal(20, slider.Value);
                WinFormsTestHost.SendKey(slider, Keys.End);
                Assert.Equal(100, slider.Value);
                WinFormsTestHost.SendKey(slider, Keys.Home);
                Assert.Equal(0, slider.Value);
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void Table_Keyboard_ShouldNavigatePagesAndFollowScroll()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var table = new ElTable { Width = 360, Height = 220 };
                table.Columns.Add(new ElTableColumn("名称", nameof(SampleRow.Name), 140));
                for (var i = 0; i < 24; i++)
                {
                    table.Items.Add(new SampleRow($"R{i}"));
                }

                using var form = WinFormsTestHost.ShowOffscreen(table, 420, 260);
                WinFormsTestHost.SendKey(table, Keys.Down);
                Assert.Equal(0, table.SelectedIndex);
                WinFormsTestHost.SendKey(table, Keys.PageDown);
                Assert.True(table.SelectedIndex > 0);
                WinFormsTestHost.SendKey(table, Keys.End);
                Assert.Equal(23, table.SelectedIndex);
                Assert.True(table.VerticalScrollOffset > 0);
                WinFormsTestHost.SendKey(table, Keys.Home);
                Assert.Equal(0, table.SelectedIndex);
                Assert.Equal(0, table.VerticalScrollOffset);
                WinFormsTestHost.SendKey(table, Keys.Up);
                Assert.Equal(0, table.SelectedIndex);
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }
}
