using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace ElPlus.WinForms.Tests;

public class Phase6NavigationTests
{
    private static T? FindControl<T>(Control root)
        where T : Control
    {
        foreach (Control child in root.Controls)
        {
            if (child is T matched)
            {
                return matched;
            }

            var nested = FindControl<T>(child);
            if (nested is not null)
            {
                return nested;
            }
        }

        return root as T;
    }

    private static void Paint(Control control)
    {
        using var bitmap = new Bitmap(Math.Max(1, control.Width), Math.Max(1, control.Height));
        control.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
    }

    private static object? InvokeNonPublic(object target, string method, params object?[] args)
    {
        var type = target.GetType();
        MethodInfo? info = null;
        while (type is not null && info is null)
        {
            info = type.GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            type = type.BaseType;
        }

        return info!.Invoke(target, args);
    }

    private static void LeftClick(Control target, int x, int y) =>
        InvokeNonPublic(target, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, x, y, 0));

    [Fact]
    public void Menu_ShouldSelectExpandAndSupportHorizontalPopup()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                ElWinOverlayManager.CloseAll();
                var menu = new ElMenu { Width = 220, Height = 260, SelectedName = "home" };
                menu.DefaultOpeneds.Add("components");
                menu.Items.Add(new ElMenuItem("首页", "home"));
                var components = new ElMenuItem("组件", "components",
                    new ElMenuItem("按钮", "button"),
                    new ElMenuItem("表格", "table"));
                menu.Items.Add(components);
                menu.Items.Add(new ElMenuItem("禁用项", "disabled") { Disabled = true });
                var changes = 0;
                menu.SelectionChanged += (_, _) => changes++;
                using var form = WinFormsTestHost.ShowOffscreen(menu, 300, 320);
                Paint(menu);

                Assert.Equal("首页", menu.SelectedItem?.Label);
                Assert.True(menu.IsExpanded(components));
                Assert.Equal(5, menu.VisibleItems.Count);
                Assert.Equal("禁用项", menu.VisibleItems[4].Label);

                LeftClick(menu, 50, 140);
                Assert.Equal("table", menu.SelectedName);
                Assert.Equal("表格", menu.SelectedItem?.Label);
                Assert.Equal(1, changes);

                LeftClick(menu, 50, 180);
                Assert.Equal("table", menu.SelectedName);
                Assert.Equal(1, changes);

                LeftClick(menu, 50, 60);
                Assert.False(menu.IsExpanded(components));
                Assert.Equal(3, menu.VisibleItems.Count);
                Paint(menu);

                LeftClick(menu, 50, 60);
                Assert.True(menu.IsExpanded(components));
                Assert.Equal(5, menu.VisibleItems.Count);
                Paint(menu);

                menu.ToggleSubMenu(components);
                Assert.False(menu.IsExpanded(components));
                menu.ToggleSubMenu(components);
                Assert.True(menu.IsExpanded(components));
                Paint(menu);

                LeftClick(menu, 50, 20);
                InvokeNonPublic(menu, "OnKeyDown", new KeyEventArgs(Keys.Down));
                InvokeNonPublic(menu, "OnKeyDown", new KeyEventArgs(Keys.Down));
                InvokeNonPublic(menu, "OnKeyDown", new KeyEventArgs(Keys.Enter));
                Assert.Equal("button", menu.SelectedName);
                Assert.Equal(3, changes);

                menu.SelectItem(menu.FindItem("disabled")!);
                Assert.Equal("button", menu.SelectedName);
                Assert.NotNull(menu.FindItem("button"));

                var horizontal = new ElMenu { Mode = ElMenuMode.Horizontal, Width = 480, Height = 48, SelectedName = "discover" };
                horizontal.Items.Add(new ElMenuItem("发现", "discover"));
                var recommend = new ElMenuItem("推荐", "recommend",
                    new ElMenuItem("后端", "backend"),
                    new ElMenuItem("前端", "frontend"));
                horizontal.Items.Add(recommend);
                horizontal.Items.Add(new ElMenuItem("禁用", "disabled") { Disabled = true });
                var horizontalChanges = 0;
                horizontal.SelectionChanged += (_, _) => horizontalChanges++;
                form.Controls.Add(horizontal);
                Paint(horizontal);

                horizontal.ToggleSubMenu(recommend);
                WinFormsTestHost.DoEvents();
                Assert.True(ElWinOverlayManager.IsPopoverVisible);
                var popupPanel = FindControl<MenuPopupPanel>(ElWinOverlayManager.ActivePopover!)!;
                Assert.NotNull(popupPanel);
                Paint(popupPanel);
                popupPanel.ActivateRow(0);
                WinFormsTestHost.DoEvents();
                Assert.Equal("backend", horizontal.SelectedName);
                Assert.Equal(1, horizontalChanges);
                Assert.False(ElWinOverlayManager.IsPopoverVisible);

                LeftClick(horizontal, 20, 24);
                Assert.Equal("discover", horizontal.SelectedName);
                Assert.Equal(2, horizontalChanges);
                Paint(horizontal);
            }
            finally
            {
                ElWinOverlayManager.CloseAll();
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void Breadcrumb_ShouldRenderAndRaiseItemClick()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var breadcrumb = new ElBreadcrumb { Width = 420 };
                breadcrumb.Items.Add(new ElBreadcrumbItem("首页", "/"));
                breadcrumb.Items.Add(new ElBreadcrumbItem("组件", "/components"));
                breadcrumb.Items.Add(new ElBreadcrumbItem("面包屑", "/components/breadcrumb"));
                var clicked = new List<string>();
                breadcrumb.ItemClick += (_, item) => clicked.Add($"{item.Text}:{item.Value}");
                using var form = WinFormsTestHost.ShowOffscreen(breadcrumb, 460, 60);
                Paint(breadcrumb);

                var rects = breadcrumb.ItemRects;
                Assert.Equal(3, rects.Count);
                LeftClick(breadcrumb, (int)(rects[0].X + rects[0].Width / 2), (int)(rects[0].Y + rects[0].Height / 2));
                Assert.Equal("首页:/", clicked[^1]);
                LeftClick(breadcrumb, (int)(rects[1].X + rects[1].Width / 2), (int)(rects[1].Y + rects[1].Height / 2));
                Assert.Equal("组件:/components", clicked[^1]);
                Assert.Equal(2, clicked.Count);

                breadcrumb.Separator = ">";
                Paint(breadcrumb);
                Assert.Equal(">", breadcrumb.Separator);
                Paint(new ElBreadcrumb { Width = 200, Enabled = false });
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void Statistic_ShouldFormatAndRender()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                Assert.Equal("1,234,567.89", ElStatistic.FormatValue(1234567.891m, 2, ",", null));
                Assert.Equal("1234567.89", ElStatistic.FormatValue(1234567.891m, 2, "", null));
                Assert.Equal("1234567.891", ElStatistic.FormatValue(1234567.891m, null, null));
                Assert.Equal("1,000", ElStatistic.FormatValue(1000, null, ","));
                Assert.Equal("1000", ElStatistic.FormatValue(1000, null, ""));
                Assert.Equal("2026-12-24 18:30", ElStatistic.FormatValue(new DateTime(2026, 12, 24, 18, 30, 0), null, ",", "yyyy-MM-dd HH:mm"));
                Assert.Equal("abc", ElStatistic.FormatValue("abc", 2, ","));
                Assert.Equal(string.Empty, ElStatistic.FormatValue(null, 2, ","));

                var statistic = new ElStatistic
                {
                    Width = 240,
                    Height = 76,
                    Title = "累计销售额",
                    Value = 98.655,
                    Precision = 2,
                    GroupSeparator = "",
                    Prefix = "¥",
                    Suffix = "元",
                };
                using var form = WinFormsTestHost.ShowOffscreen(statistic, 300, 110);
                Assert.Equal("98.66", statistic.FormattedValue);
                Paint(statistic);

                statistic.Value = 1234;
                statistic.Precision = 0;
                statistic.GroupSeparator = ",";
                Assert.Equal("1,234", statistic.FormattedValue);
                statistic.Formatter = value => $"约 {value}";
                Assert.Equal("约 1234", statistic.FormattedValue);
                statistic.Formatter = null;
                statistic.Value = null;
                Assert.Equal(string.Empty, statistic.FormattedValue);
                Paint(statistic);
                Paint(new ElStatistic { Width = 180, Height = 60, Enabled = false, Value = 5 });
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void Calendar_ShouldSelectNavigateAndSkipDisabled()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                ElClock.SetProvider(() => new DateTime(2026, 12, 24, 10, 0, 0));
                var calendar = new ElCalendar
                {
                    Width = 420,
                    Height = 330,
                    Value = new DateTime(2026, 12, 24),
                    DisabledDate = date => date.DayOfWeek == DayOfWeek.Saturday,
                };
                var valueChanges = 0;
                var selectedEvents = 0;
                calendar.ValueChanged += (_, _) => valueChanges++;
                calendar.DateSelected += (_, _) => selectedEvents++;
                using var form = WinFormsTestHost.ShowOffscreen(calendar, 480, 380);
                Paint(calendar);

                Assert.Equal("2026 年 12 月", calendar.HeaderText);
                Assert.Equal(42, calendar.Cells.Count);
                Assert.Equal("一", calendar.WeekDays[0]);
                Assert.Equal(new DateTime(2026, 12, 1), calendar.ViewDate);

                calendar.NextMonth();
                Assert.Equal("2027 年 1 月", calendar.HeaderText);
                calendar.PreviousMonth();
                calendar.PreviousMonth();
                Assert.Equal("2026 年 11 月", calendar.HeaderText);
                calendar.GoToToday();
                Assert.Equal("2026 年 12 月", calendar.HeaderText);
                Assert.Equal(new DateTime(2026, 12, 24), calendar.Value);
                Assert.Equal(1, selectedEvents);
                Paint(calendar);

                LeftClick(calendar, 96, 179);
                Assert.Equal(new DateTime(2026, 12, 15), calendar.Value);
                Assert.Equal(1, valueChanges);
                Assert.Equal(2, selectedEvents);

                LeftClick(calendar, 324, 179);
                Assert.Equal(new DateTime(2026, 12, 15), calendar.Value);
                Assert.Equal(1, valueChanges);

                InvokeNonPublic(calendar, "OnKeyDown", new KeyEventArgs(Keys.Right));
                Assert.Equal(new DateTime(2026, 12, 16), calendar.Value);
                InvokeNonPublic(calendar, "OnKeyDown", new KeyEventArgs(Keys.Up));
                Assert.Equal(new DateTime(2026, 12, 9), calendar.Value);
                InvokeNonPublic(calendar, "OnKeyDown", new KeyEventArgs(Keys.PageUp));
                Assert.Equal(new DateTime(2026, 11, 9), calendar.Value);
                InvokeNonPublic(calendar, "OnKeyDown", new KeyEventArgs(Keys.PageDown));
                Assert.Equal(new DateTime(2026, 12, 9), calendar.Value);
                var beforeConfirm = selectedEvents;
                InvokeNonPublic(calendar, "OnKeyDown", new KeyEventArgs(Keys.Enter));
                Assert.Equal(new DateTime(2026, 12, 9), calendar.Value);
                Assert.Equal(beforeConfirm + 1, selectedEvents);
                InvokeNonPublic(calendar, "OnKeyDown", new KeyEventArgs(Keys.Space));
                Assert.Equal(beforeConfirm + 2, selectedEvents);
                var isInputKey = calendar.GetType().GetMethod("IsInputKey", BindingFlags.Instance | BindingFlags.NonPublic)!;
                Assert.Equal(true, isInputKey.Invoke(calendar, new object[] { Keys.Enter }));
                Assert.Equal(true, isInputKey.Invoke(calendar, new object[] { Keys.Space }));
                calendar.GoToToday();
                Assert.Equal(new DateTime(2026, 12, 24), calendar.Value);
                Paint(calendar);
            }
            finally
            {
                ElClock.SetProvider(null);
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void TimeSelect_ShouldBuildOptionsSelectAndClear()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                ElWinOverlayManager.CloseAll();
                ElClock.SetProvider(() => new DateTime(2026, 12, 24, 10, 0, 0));
                var select = new ElTimeSelect
                {
                    Width = 200,
                    Start = new TimeSpan(9, 0, 0),
                    End = new TimeSpan(11, 0, 0),
                    Step = new TimeSpan(0, 30, 0),
                    Value = new TimeSpan(9, 30, 0),
                };
                var changes = 0;
                select.ValueChanged += (_, _) => changes++;
                using var form = WinFormsTestHost.ShowOffscreen(select, 280, 100);

                var options = select.BuildOptions();
                Assert.Equal(5, options.Count);
                Assert.Equal(new TimeSpan(9, 0, 0), options[0]);
                Assert.Equal(new TimeSpan(11, 0, 0), options[^1]);
                Assert.Equal("09:30", select.DisplayText);
                Paint(select);

                select.Step = new TimeSpan(0, 45, 0);
                select.Start = new TimeSpan(8, 0, 0);
                select.End = new TimeSpan(12, 0, 0);
                Assert.Equal(6, select.BuildOptions().Count);
                select.Step = TimeSpan.Zero;
                Assert.Empty(select.BuildOptions());
                select.End = new TimeSpan(8, 0, 0);
                select.Start = new TimeSpan(9, 0, 0);
                select.Step = new TimeSpan(0, 30, 0);
                Assert.Empty(select.BuildOptions());

                select.Start = new TimeSpan(9, 0, 0);
                select.End = new TimeSpan(11, 0, 0);
                Assert.True(select.TrySetText("10:15"));
                Assert.Equal(new TimeSpan(10, 15, 0), select.Value);
                Assert.Equal("10:15", select.DisplayText);
                Assert.False(select.TrySetText("bad"));
                Assert.Equal(new TimeSpan(10, 15, 0), select.Value);

                select.OpenPanel();
                WinFormsTestHost.DoEvents();
                Assert.True(ElWinOverlayManager.IsPopoverVisible);
                var panel = FindControl<TimeSelectPanel>(ElWinOverlayManager.ActivePopover!)!;
                Assert.NotNull(panel);
                Assert.Equal(5, panel.Options.Count);
                Paint(panel);
                panel.ScrollBy(1);
                var before = changes;
                panel.SelectAt(2);
                WinFormsTestHost.DoEvents();
                Assert.Equal(new TimeSpan(10, 0, 0), select.Value);
                Assert.Equal(before + 1, changes);
                Assert.False(ElWinOverlayManager.IsPopoverVisible);

                select.ClearSelection();
                Assert.Null(select.Value);
                Assert.Equal(string.Empty, select.DisplayText);
                var afterClear = changes;
                select.ClearSelection();
                Assert.Equal(afterClear, changes);
                Paint(new ElTimeSelect { Width = 180, Enabled = false });
            }
            finally
            {
                ElWinOverlayManager.CloseAll();
                ElClock.SetProvider(null);
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void AutoComplete_ShouldFilterSelectAndHandleKeyboard()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                ElWinOverlayManager.CloseAll();
                var auto = new ElAutoComplete { Width = 300, Clearable = true };
                foreach (var text in new[] { "Element Plus", "ElPlus.WPF", "ElPlus.WinForms", "WPF 主题" })
                {
                    auto.Suggestions.Add(new ElOption(text));
                }

                var textChanges = 0;
                var selected = new List<string>();
                auto.ValueChanged += (_, _) => textChanges++;
                auto.SuggestionSelected += (_, item) => selected.Add(item.Label);
                using var form = WinFormsTestHost.ShowOffscreen(auto, 360, 90);
                Paint(auto);

                auto.Text = "W";
                WinFormsTestHost.DoEvents();
                Assert.Equal(1, textChanges);
                Assert.True(ElWinOverlayManager.IsDropdownVisible);
                var list = FindControl<AutoCompleteList>(ElWinOverlayManager.ActiveDropdown!)!;
                Assert.NotNull(list);
                Paint(list);
                list.Activate(0);
                WinFormsTestHost.DoEvents();
                Assert.Equal("ElPlus.WPF", auto.Text);
                Assert.Equal("ElPlus.WPF", auto.SelectedItem?.Label);
                Assert.Single(selected);
                Assert.Equal(2, textChanges);
                Assert.False(ElWinOverlayManager.IsDropdownVisible);

                auto.Text = "zzz";
                WinFormsTestHost.DoEvents();
                Assert.False(ElWinOverlayManager.IsDropdownVisible);

                auto.Text = "ElPlus";
                WinFormsTestHost.DoEvents();
                Assert.True(ElWinOverlayManager.IsDropdownVisible);
                InvokeNonPublic(auto.Editor, "OnKeyDown", new KeyEventArgs(Keys.Down));
                InvokeNonPublic(auto.Editor, "OnKeyDown", new KeyEventArgs(Keys.Down));
                InvokeNonPublic(auto.Editor, "OnKeyDown", new KeyEventArgs(Keys.Enter));
                WinFormsTestHost.DoEvents();
                Assert.Equal("ElPlus.WinForms", auto.Text);
                Assert.Equal("ElPlus.WinForms", auto.SelectedItem?.Label);
                Assert.Equal(2, selected.Count);
                Assert.False(ElWinOverlayManager.IsDropdownVisible);

                auto.Clear();
                Assert.Equal(string.Empty, auto.Text);
                Assert.Null(auto.SelectedItem);
                Assert.False(ElWinOverlayManager.IsDropdownVisible);

                var all = new ElAutoComplete { Width = 240, TriggerOnFocus = true, FilterSuggestions = false };
                all.Suggestions.Add(new ElOption("选项 A"));
                all.Suggestions.Add(new ElOption("选项 B"));
                form.Controls.Add(all);
                Paint(all);
                all.Text = "x";
                WinFormsTestHost.DoEvents();
                Assert.True(ElWinOverlayManager.IsDropdownVisible);
                var allList = FindControl<AutoCompleteList>(ElWinOverlayManager.ActiveDropdown!)!;
                Assert.NotNull(allList);
                allList.Activate(1);
                WinFormsTestHost.DoEvents();
                Assert.Equal("选项 B", all.Text);
                Assert.Equal("选项 B", all.SelectedItem?.Label);
                Paint(new ElAutoComplete { Width = 200, Enabled = false });
            }
            finally
            {
                ElWinOverlayManager.CloseAll();
                ElWinThemeManager.Reset();
            }
        });
    }
}
