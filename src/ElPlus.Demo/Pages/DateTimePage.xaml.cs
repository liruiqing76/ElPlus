using System.Windows;
using System.Windows.Controls;

namespace ElPlus.Demo.Pages;

public partial class DateTimePage : UserControl
{
    public DateTimePage()
    {
        InitializeComponent();

        DemoDate.Value = new DateTime(2026, 3, 15);
        DemoDateTime.Value = new DateTime(2026, 3, 15, 9, 30, 0);
        DemoMonth.Value = new DateTime(2026, 3, 1);
        DemoYear.Value = new DateTime(2026, 1, 1);

        DemoDateRange.Value = new DateTime(2026, 3, 10);
        DemoDateRange.EndValue = new DateTime(2026, 3, 16);
        DemoDateRange.ValueChanged += (_, _) => UpdateRangeStatus();
        UpdateRangeStatus();

        DemoDateTimeRange.Value = new DateTime(2026, 3, 10, 8, 0, 0);
        DemoDateTimeRange.EndValue = new DateTime(2026, 3, 16, 18, 0, 0);

        DemoDateDisabled.DisabledDate = d => d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
        DemoDateShortcut.Shortcuts.Add(ElDateShortcut.Create("今天", today => today));
        DemoDateShortcut.Shortcuts.Add(ElDateShortcut.CreateRange("近一周", today => (today.AddDays(-6), today)));
        DemoDateShortcut.Shortcuts.Add(ElDateShortcut.CreateRange("近一月", today => (today.AddDays(-29), today)));

        DemoTimePicker.Value = new TimeSpan(9, 30, 0);
        DemoTimePickerFixed.Value = new TimeSpan(14, 0, 0);
        DemoTimeSelect.Value = new TimeSpan(10, 30, 0);
        DemoTimeSelectStep.Start = new TimeSpan(8, 0, 0);
        DemoTimeSelectStep.End = new TimeSpan(20, 0, 0);
        DemoTimeSelectStep.Step = new TimeSpan(0, 15, 0);
        DemoTimeSelectStep.Value = new TimeSpan(8, 45, 0);

        DemoCalendar.Value = new DateTime(2026, 3, 13);
        DemoCalendar.DisabledDate = d => d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
        DemoCalendar.DateSelected += (_, _) =>
            CalendarStatusText.Text = $"已选择：{DemoCalendar.Value:yyyy-MM-dd}";
    }

    // ── 截图脚本驱动 ─────────────────────────────────────────────

    /// <summary>展开日期选择器面板（截图脚本使用）。</summary>
    public void OpenDatePickerDemo() => DemoDate.IsDropDownOpen = true;

    /// <summary>展开日期范围面板（截图脚本使用）。</summary>
    public void OpenDateRangeDemo() => DemoDateRange.IsDropDownOpen = true;

    /// <summary>展开日期时间范围面板（截图脚本使用）。</summary>
    public void OpenDateTimeRangeDemo() => DemoDateTimeRange.IsDropDownOpen = true;

    /// <summary>展开时间选择器面板（截图脚本使用）。</summary>
    public void OpenTimePickerDemo() => DemoTimePicker.IsDropDownOpen = true;

    /// <summary>展开时间下拉列表（截图脚本使用）。</summary>
    public void OpenTimeSelectDemo() => DemoTimeSelect.IsDropDownOpen = true;

    /// <summary>关闭所有下拉面板并重置状态（截图脚本在每步之间调用）。</summary>
    public void ResetDemos()
    {
        DemoDate.IsDropDownOpen = false;
        DemoDateTime.IsDropDownOpen = false;
        DemoMonth.IsDropDownOpen = false;
        DemoYear.IsDropDownOpen = false;
        DemoDateRange.IsDropDownOpen = false;
        DemoDateTimeRange.IsDropDownOpen = false;
        DemoDateDisabled.IsDropDownOpen = false;
        DemoDateShortcut.IsDropDownOpen = false;
        DemoTimePicker.IsDropDownOpen = false;
        DemoTimePickerFixed.IsDropDownOpen = false;
        DemoTimeSelect.IsDropDownOpen = false;
        DemoTimeSelectStep.IsDropDownOpen = false;
        if (Window.GetWindow(this) is { } window)
        {
            OverlayManager.CloseAll(window);
        }
    }

    private void UpdateRangeStatus() =>
        DateRangeStatusText.Text = DemoDateRange.HasSelection ? $"范围：{DemoDateRange.ValueText}" : "范围：未选择";
}
