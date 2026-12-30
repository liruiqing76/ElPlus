using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace ElPlus.WinForms.Tests;

public class Phase5AdvancedTests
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

    private static void LeftClick(Control target, int x, int y)
    {
        var method = target.GetType().GetMethod("OnMouseUp", BindingFlags.Instance | BindingFlags.NonPublic)!;
        method.Invoke(target, new object[] { new MouseEventArgs(MouseButtons.Left, 1, x, y, 0) });
    }

    [Fact]
    public void DatePicker_ShouldNavigateDrillDownAndSelect()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                ElWinOverlayManager.CloseAll();
                ElClock.SetProvider(() => new DateTime(2026, 12, 24, 10, 0, 0));

                var picker = new ElDatePicker
                {
                    Width = 200,
                    Value = new DateTime(2026, 12, 24, 13, 45, 0),
                    DisabledDate = date => date.DayOfWeek == DayOfWeek.Saturday,
                };
                var changes = 0;
                picker.ValueChanged += (_, _) => changes++;
                using var form = WinFormsTestHost.ShowOffscreen(picker, 320, 120);

                Assert.Equal(new DateTime(2026, 12, 24), picker.Value);
                Assert.Equal("2026-12-24", picker.DisplayText);
                picker.Value = new DateTime(2026, 12, 25);
                Assert.Equal(1, changes);

                picker.OpenPanel();
                WinFormsTestHost.DoEvents();
                Assert.True(ElWinOverlayManager.IsPopoverVisible);
                var popup = ElWinOverlayManager.ActivePopover!;
                var panel = FindControl<DatePanel>(popup)!;
                Assert.NotNull(panel);
                Assert.Equal(ElDatePanelView.Date, panel.View);
                Assert.Equal(42, panel.Cells.Count);
                Paint(panel);

                var disabledCell = panel.Cells.First(cell => cell.Date == new DateTime(2026, 12, 5));
                Assert.True(disabledCell.IsDisabled);
                var selectedEvents = 0;
                panel.DateSelected += _ => selectedEvents++;
                panel.PickCell(disabledCell);
                Assert.Equal(0, selectedEvents);
                Assert.True(popup.Visible);

                panel.DrillDown();
                Assert.Equal(ElDatePanelView.Month, panel.View);
                Assert.Equal(12, panel.Cells.Count);
                panel.DrillDown();
                Assert.Equal(ElDatePanelView.Year, panel.View);
                Assert.Equal(10, panel.Cells.Count);
                var yearBefore = panel.ViewDate.Year;
                panel.Shift(1);
                Assert.Equal(yearBefore + 10, panel.ViewDate.Year);
                Paint(panel);

                panel.PickCell(panel.Cells[2]);
                Assert.Equal(ElDatePanelView.Month, panel.View);
                panel.PickCell(panel.Cells[5]);
                Assert.Equal(ElDatePanelView.Date, panel.View);

                picker.ClosePanel();
                WinFormsTestHost.DoEvents();
                Assert.False(ElWinOverlayManager.IsPopoverVisible);

                picker.OpenPanel();
                WinFormsTestHost.DoEvents();
                panel = FindControl<DatePanel>(ElWinOverlayManager.ActivePopover!)!;
                var target = panel.Cells.First(cell => cell.Date == new DateTime(2026, 12, 18));
                panel.PickCell(target);
                WinFormsTestHost.DoEvents();
                Assert.Equal(new DateTime(2026, 12, 18), picker.Value);
                Assert.False(ElWinOverlayManager.IsPopoverVisible);
                Paint(picker);

                picker.Clear();
                Assert.Null(picker.Value);
                Assert.Equal(string.Empty, picker.DisplayText);

                var monthPicker = new ElDatePicker { PickerType = ElDatePickerType.Month, Width = 150 };
                form.Controls.Add(monthPicker);
                Assert.True(monthPicker.TrySetText("2026-07"));
                Assert.Equal(new DateTime(2026, 7, 1), monthPicker.Value);
                Assert.Equal("2026-07", monthPicker.DisplayText);
                Assert.False(monthPicker.TrySetText("not-a-date"));
                Assert.Equal(new DateTime(2026, 7, 1), monthPicker.Value);
                monthPicker.OpenPanel();
                WinFormsTestHost.DoEvents();
                Assert.Equal(ElDatePanelView.Month, FindControl<DatePanel>(ElWinOverlayManager.ActivePopover!)!.View);
                monthPicker.ClosePanel();

                var yearPicker = new ElDatePicker { PickerType = ElDatePickerType.Year, Width = 130 };
                form.Controls.Add(yearPicker);
                Assert.True(yearPicker.TrySetText("2026"));
                Assert.Equal(new DateTime(2026, 1, 1), yearPicker.Value);
                yearPicker.OpenPanel();
                WinFormsTestHost.DoEvents();
                Assert.Equal(ElDatePanelView.Year, FindControl<DatePanel>(ElWinOverlayManager.ActivePopover!)!.View);
                yearPicker.ClosePanel();
                Paint(new ElDatePicker { Width = 160, Enabled = false });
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
    public void DateTimePicker_ShouldCombineDateAndTime()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                ElWinOverlayManager.CloseAll();
                ElClock.SetProvider(() => new DateTime(2026, 12, 24, 15, 20, 30));

                var picker = new ElDateTimePicker
                {
                    Width = 230,
                    Value = new DateTime(2026, 12, 24, 9, 30, 15),
                };
                var changes = 0;
                picker.ValueChanged += (_, _) => changes++;
                using var form = WinFormsTestHost.ShowOffscreen(picker, 320, 120);
                Assert.Equal("2026-12-24 09:30:15", picker.DisplayText);

                picker.OpenPanel();
                WinFormsTestHost.DoEvents();
                Assert.True(ElWinOverlayManager.IsPopoverVisible);
                var panel = FindControl<DateTimePanel>(ElWinOverlayManager.ActivePopover!)!;
                Assert.NotNull(panel);
                Assert.Equal(new DateTime(2026, 12, 24, 9, 30, 15), panel.PendingValue);
                Paint(panel);

                panel.PickDate(new DateTime(2026, 12, 25));
                panel.SetTime(new TimeSpan(18, 45, 0));
                Assert.Equal(new DateTime(2026, 12, 25, 18, 45, 0), panel.PendingValue);
                panel.ClickNow();
                Assert.Equal(new DateTime(2026, 12, 24, 15, 20, 30), panel.PendingValue);

                panel.Confirm();
                WinFormsTestHost.DoEvents();
                Assert.Equal(1, changes);
                Assert.Equal(new DateTime(2026, 12, 24, 15, 20, 30), picker.Value);
                Assert.False(ElWinOverlayManager.IsPopoverVisible);
                Assert.Equal("2026-12-24 15:20:30", picker.DisplayText);
                Paint(picker);

                Assert.True(picker.TrySetText("2027-01-02 08:00:00"));
                Assert.Equal(new DateTime(2027, 1, 2, 8, 0, 0), picker.Value);
                Assert.False(picker.TrySetText("bad"));
                Assert.Equal(new DateTime(2027, 1, 2, 8, 0, 0), picker.Value);
                picker.Clear();
                Assert.Null(picker.Value);
                Assert.Equal(string.Empty, picker.DisplayText);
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
    public void TimePicker_ShouldFormatParseAndConfirm()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                ElWinOverlayManager.CloseAll();
                ElClock.SetProvider(() => new DateTime(2026, 12, 24, 7, 8, 9));

                var picker = new ElTimePicker
                {
                    Width = 160,
                    Value = new TimeSpan(9, 30, 0),
                    Format = "HH:mm",
                };
                var changes = 0;
                picker.ValueChanged += (_, _) => changes++;
                using var form = WinFormsTestHost.ShowOffscreen(picker, 260, 100);

                Assert.Equal("09:30", picker.DisplayText);
                Assert.False(picker.ShowSeconds);
                picker.Value = TimeSpan.FromHours(30);
                Assert.Equal(new TimeSpan(23, 59, 59), picker.Value);
                picker.Value = TimeSpan.FromHours(-1);
                Assert.Equal(TimeSpan.Zero, picker.Value);
                Assert.Equal(2, changes);

                picker.Format = null;
                Assert.True(picker.ShowSeconds);
                picker.Value = new TimeSpan(9, 30, 5);
                Assert.Equal("09:30:05", picker.DisplayText);
                Paint(picker);

                picker.OpenPanel();
                WinFormsTestHost.DoEvents();
                Assert.True(ElWinOverlayManager.IsPopoverVisible);
                var panel = FindControl<TimePanel>(ElWinOverlayManager.ActivePopover!)!;
                Assert.NotNull(panel);
                Assert.True(panel.Selector.ShowSeconds);
                panel.SelectColumn(0, 8);
                panel.SelectColumn(1, 15);
                panel.SelectColumn(2, 45);
                Assert.Equal(new TimeSpan(8, 15, 45), panel.Value);
                Paint(panel);
                panel.Confirm();
                WinFormsTestHost.DoEvents();
                Assert.Equal(new TimeSpan(8, 15, 45), picker.Value);
                Assert.False(ElWinOverlayManager.IsPopoverVisible);

                picker.Value = new TimeSpan(9, 0, 0);
                picker.OpenPanel();
                WinFormsTestHost.DoEvents();
                panel = FindControl<TimePanel>(ElWinOverlayManager.ActivePopover!)!;
                panel.ClickNow();
                Assert.Equal(new TimeSpan(7, 8, 9), panel.Value);
                panel.Confirm();
                WinFormsTestHost.DoEvents();
                Assert.Equal(new TimeSpan(7, 8, 9), picker.Value);

                Assert.True(picker.TrySetText("10:20"));
                Assert.Equal(new TimeSpan(10, 20, 0), picker.Value);
                Assert.False(picker.TrySetText("25:99"));
                Assert.Equal(new TimeSpan(10, 20, 0), picker.Value);
                picker.Format = "HH:mm";
                Assert.Equal("10:20", picker.DisplayText);
                picker.Clear();
                Assert.Null(picker.Value);
                Paint(new ElTimePicker { Width = 160, Enabled = false });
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
    public void ColorPicker_ShouldParsePickAndClear()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                ElWinOverlayManager.CloseAll();
                var picker = new ElColorPicker { Width = 176 };
                var changes = 0;
                picker.ValueChanged += (_, _) => changes++;
                using var form = WinFormsTestHost.ShowOffscreen(picker, 280, 100);
                Assert.Null(picker.Value);
                Assert.Equal(string.Empty, picker.DisplayText);
                Paint(picker);

                Assert.True(picker.TrySetHex("#409EFF"));
                Assert.Equal(1, changes);
                Assert.Equal("#409EFF", picker.DisplayText);
                Assert.False(picker.TrySetHex("not-a-color"));
                Assert.Equal(1, changes);
                Assert.Equal("#409EFF", picker.DisplayText);
                Paint(picker);

                picker.OpenPanel();
                WinFormsTestHost.DoEvents();
                Assert.True(ElWinOverlayManager.IsPopoverVisible);
                var panel = FindControl<ColorPalettePanel>(ElWinOverlayManager.ActivePopover!)!;
                Assert.NotNull(panel);
                Paint(panel);
                var picked = Color.FromArgb(255, 103, 194, 58);
                panel.PickColor(picked);
                WinFormsTestHost.DoEvents();
                Assert.Equal(2, changes);
                Assert.Equal(picked, picker.Value);
                Assert.False(ElWinOverlayManager.IsPopoverVisible);

                picker.OpenPanel();
                WinFormsTestHost.DoEvents();
                panel = FindControl<ColorPalettePanel>(ElWinOverlayManager.ActivePopover!)!;
                panel.RequestClear();
                WinFormsTestHost.DoEvents();
                Assert.Equal(3, changes);
                Assert.Null(picker.Value);
                Assert.False(ElWinOverlayManager.IsPopoverVisible);
                Assert.True(ElColorPalette.TryParse("#67C23A", out var parsed));
                Assert.Equal(103, parsed.R);
                Assert.False(ElColorPalette.TryParse(null, out _));
            }
            finally
            {
                ElWinOverlayManager.CloseAll();
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void Cascader_ShouldExpandCommitAndValidatePath()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                ElWinOverlayManager.CloseAll();
                var cascader = new ElCascader { Width = 300 };
                var zhejiang = new ElCascaderOption("浙江", "zj",
                    new ElCascaderOption("杭州", "hz",
                        new ElCascaderOption("西湖区", "xh"),
                        new ElCascaderOption("余杭区", "yh")),
                    new ElCascaderOption("宁波", "nb",
                        new ElCascaderOption("鄞州区", "yz")));
                cascader.Options.Add(zhejiang);
                cascader.Options.Add(new ElCascaderOption("江苏", "js",
                    new ElCascaderOption("南京", "nj")));
                cascader.Options.Add(new ElCascaderOption("海外（禁用）", "disabled") { Disabled = true });
                var changes = 0;
                cascader.ValueChanged += (_, _) => changes++;
                using var form = WinFormsTestHost.ShowOffscreen(cascader, 360, 100);
                Assert.Equal(string.Empty, cascader.DisplayText);
                Paint(cascader);

                Assert.False(cascader.SelectPath(new object?[] { "zj", "hz" }));
                Assert.False(cascader.SelectPath(new object?[] { "zj", "hz", "none" }));
                Assert.True(cascader.SelectPath(new object?[] { "zj", "hz", "xh" }));
                Assert.Equal(1, changes);
                Assert.Equal("浙江 / 杭州 / 西湖区", cascader.DisplayText);
                Assert.Equal(3, cascader.SelectedPath.Count);
                Assert.Equal(new object?[] { "xh" }, cascader.SelectedValues);
                Paint(cascader);
                cascader.Clear();
                Assert.Equal(2, changes);
                Assert.Empty(cascader.SelectedPath);

                cascader.OpenPanel();
                WinFormsTestHost.DoEvents();
                Assert.True(ElWinOverlayManager.IsPopoverVisible);
                var panel = FindControl<CascaderPanel>(ElWinOverlayManager.ActivePopover!)!;
                Assert.NotNull(panel);
                Assert.Single(panel.Columns);
                Paint(panel);
                panel.Activate(2, 0);
                Assert.Single(panel.Columns);
                panel.Activate(0, 0);
                Assert.Equal(2, panel.Columns.Count);
                panel.Activate(1, 0);
                Assert.Equal(3, panel.Columns.Count);
                Paint(panel);
                panel.Activate(2, 1);
                WinFormsTestHost.DoEvents();
                Assert.Equal(3, changes);
                Assert.Equal("浙江 / 杭州 / 余杭区", cascader.DisplayText);
                Assert.False(ElWinOverlayManager.IsPopoverVisible);
                Assert.Equal(3, cascader.SelectedPath.Count);
                Assert.Equal("zj", cascader.SelectedPath[0].Value);
                Assert.Equal("hz", cascader.SelectedPath[1].Value);
                Assert.Equal("yh", cascader.SelectedPath[2].Value);
                Assert.Equal(new object?[] { "yh" }, cascader.SelectedValues);
            }
            finally
            {
                ElWinOverlayManager.CloseAll();
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void Upload_ShouldAddRemoveResizeAndRender()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var upload = new ElUpload { Width = 700 };
                var changes = 0;
                upload.FilesChanged += (_, _) => changes++;
                using var form = WinFormsTestHost.ShowOffscreen(upload, 760, 320);
                var baseHeight = upload.Height;
                Paint(upload);

                var first = upload.AddFile("a.txt", 500);
                Assert.NotNull(first);
                Assert.Equal("500 B", first!.SizeText);
                Assert.Equal(1, changes);
                var second = upload.AddFile("b.pdf", 2048);
                Assert.NotNull(second);
                Assert.Equal("2 KB", second!.SizeText);
                Assert.Equal(2, changes);
                Assert.True(upload.Height > baseHeight);

                upload.MaxSizeMb = 1;
                Assert.Null(upload.AddFile("huge.bin", 2L * 1024 * 1024));
                Assert.Equal(2, upload.Files.Count);
                Assert.Equal(2, changes);

                second.Status = ElUploadStatus.Fail;
                Paint(upload);
                Assert.True(upload.RemoveAt(0));
                Assert.Single(upload.Files);
                Assert.True(upload.Height < baseHeight + 50);
                Assert.False(upload.RemoveAt(9));
                upload.Clear();
                Assert.Empty(upload.Files);
                Assert.Equal(baseHeight, upload.Height);
                Paint(new ElUpload { Width = 300, Enabled = false });
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void Transfer_ShouldMoveItemsAndToggleSelection()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var transfer = new ElTransfer { Width = 640, Height = 260 };
                transfer.Items.Add(new ElOption("北京", "beijing"));
                transfer.Items.Add(new ElOption("上海", "shanghai"));
                transfer.Items.Add(new ElOption("广州", "guangzhou"));
                transfer.Items.Add(new ElOption("深圳", "shenzhen"));
                transfer.TargetKeys.Add("guangzhou");
                var targetChanges = 0;
                var selectionChanges = 0;
                transfer.TargetKeysChanged += (_, _) => targetChanges++;
                transfer.SelectionChanged += (_, _) => selectionChanges++;
                using var form = WinFormsTestHost.ShowOffscreen(transfer, 700, 320);
                Paint(transfer);

                LeftClick(transfer, 100, 50);
                Assert.Contains("beijing", transfer.SelectedLeftKeys);
                Assert.Equal(1, selectionChanges);
                Paint(transfer);

                LeftClick(transfer, 320, 110);
                Assert.Equal(2, transfer.TargetKeys.Count);
                Assert.Contains("beijing", transfer.TargetKeys);
                Assert.Empty(transfer.SelectedLeftKeys);
                Assert.Equal(1, targetChanges);
                Paint(transfer);

                LeftClick(transfer, 400, 50);
                Assert.Contains("beijing", transfer.SelectedRightKeys);
                LeftClick(transfer, 320, 149);
                Assert.DoesNotContain("beijing", transfer.TargetKeys);
                Assert.Contains("guangzhou", transfer.TargetKeys);
                Assert.Equal(2, targetChanges);

                transfer.TargetKeys.Add("shanghai");
                Assert.Equal(3, targetChanges);
                Assert.Equal(2, transfer.TargetKeys.Count);
                transfer.ClearSelection();
                Assert.Empty(transfer.SelectedLeftKeys);
                Assert.Empty(transfer.SelectedRightKeys);
                transfer.MoveToRight();
                Assert.Equal(2, transfer.TargetKeys.Count);

                var disabledTransfer = new ElTransfer { Width = 640, Height = 200 };
                disabledTransfer.Items.Add(new ElOption("可选", "x"));
                disabledTransfer.Items.Add(new ElOption("禁用", "y") { Disabled = true });
                form.Controls.Add(disabledTransfer);
                Paint(disabledTransfer);
                LeftClick(disabledTransfer, 100, 50);
                Assert.Contains("x", disabledTransfer.SelectedLeftKeys);
                LeftClick(disabledTransfer, 100, 82);
                Assert.DoesNotContain("y", disabledTransfer.SelectedLeftKeys);
                Paint(disabledTransfer);
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void Transfer_ShouldScrollWithMouseWheelAndClampToBounds()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var transfer = new WheelTransfer { Width = 640, Height = 200 };
                for (var i = 0; i < 20; i++)
                {
                    transfer.Items.Add(new ElOption($"项目 {i}", $"k{i}"));
                }

                using var form = WinFormsTestHost.ShowOffscreen(transfer, 700, 260);
                Paint(transfer);

                LeftClick(transfer, 100, 50);
                Assert.Contains("k0", transfer.SelectedLeftKeys);
                transfer.ClearSelection();

                transfer.Wheel(-120, 100, 100);
                Paint(transfer);
                LeftClick(transfer, 100, 50);
                Assert.Contains("k2", transfer.SelectedLeftKeys);
                transfer.ClearSelection();

                transfer.Wheel(120 * 20, 100, 100);
                Paint(transfer);
                LeftClick(transfer, 100, 50);
                Assert.Contains("k0", transfer.SelectedLeftKeys);

                transfer.Wheel(-120 * 40, 100, 100);
                Paint(transfer);
                LeftClick(transfer, 100, 150);
                Assert.Contains("k18", transfer.SelectedLeftKeys);
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    private sealed class WheelTransfer : ElTransfer
    {
        public void Wheel(int delta, int x, int y) =>
            OnMouseWheel(new MouseEventArgs(MouseButtons.None, 0, x, y, delta));
    }
}
