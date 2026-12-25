using System.Windows.Forms;
using Xunit;

namespace ElPlus.WinForms.Tests;

/// <summary>ElTimeSelect 的 Element Plus 语义补齐测试（对齐 WPF 同名成员与默认值）。</summary>
public class ElTimeSelectParityTests
{
    [Fact]
    public void TimeSelect_Defaults_ShouldMatchWpf()
    {
        WinFormsTestHost.Run(() =>
        {
            using var select = new ElTimeSelect();

            Assert.Null(select.MinTime);
            Assert.Null(select.MaxTime);
            Assert.Null(select.ValueFormat);
            Assert.True(select.Editable);
            Assert.False(select.HasSelection);
            Assert.False(select.IsDropDownOpen);
            Assert.Equal(string.Empty, select.FormattedValue);
            Assert.Equal(new TimeSpan(9, 0, 0), select.Start);
            Assert.Equal(new TimeSpan(18, 0, 0), select.End);
            Assert.Equal(new TimeSpan(0, 30, 0), select.Step);
            Assert.Equal("HH:mm", select.Format);
            Assert.Equal("请选择时间", select.Placeholder);
            Assert.True(select.Clearable);
        });
    }

    [Fact]
    public void TimeSelect_MinMaxTime_ShouldFilterBuildOptions()
    {
        WinFormsTestHost.Run(() =>
        {
            using var select = new ElTimeSelect();

            // 默认 09:00 - 18:00 / 30 分钟步进 → 19 项
            var all = select.BuildOptions();
            Assert.Equal(19, all.Count);
            Assert.Equal(new TimeSpan(9, 0, 0), all[0]);
            Assert.Equal(new TimeSpan(18, 0, 0), all[^1]);

            select.MinTime = "10:00";
            select.MaxTime = "12:00";
            var filtered = select.BuildOptions();
            Assert.Equal(new[]
            {
                new TimeSpan(10, 0, 0),
                new TimeSpan(10, 30, 0),
                new TimeSpan(11, 0, 0),
                new TimeSpan(11, 30, 0),
                new TimeSpan(12, 0, 0),
            }, filtered);

            // 非法边界文本忽略，等同不限制
            select.MinTime = "not-a-time";
            select.MaxTime = string.Empty;
            Assert.Equal(19, select.BuildOptions().Count);
        });
    }

    [Fact]
    public void TimeSelect_FormattedValue_ShouldFollowValueFormat()
    {
        WinFormsTestHost.Run(() =>
        {
            using var select = new ElTimeSelect { Value = new TimeSpan(9, 30, 0) };

            Assert.True(select.HasSelection);
            Assert.Equal("09:30", select.DisplayText);
            Assert.Equal("09:30", select.FormattedValue);

            select.ValueFormat = "HH:mm:ss";
            Assert.Equal("09:30", select.DisplayText);
            Assert.Equal("09:30:00", select.FormattedValue);

            select.ValueFormat = "   ";
            Assert.Null(select.ValueFormat);
            Assert.Equal("09:30", select.FormattedValue);

            select.Value = null;
            Assert.False(select.HasSelection);
            Assert.Equal(string.Empty, select.FormattedValue);
        });
    }

    [Fact]
    public void TimeSelect_Value_ShouldNormalizeAndFireChange()
    {
        WinFormsTestHost.Run(() =>
        {
            using var select = new ElTimeSelect();
            var changes = 0;
            select.ValueChanged += (_, _) => changes++;

            select.Value = new TimeSpan(9, 30, 0);
            Assert.Equal(1, changes);
            Assert.Equal(new TimeSpan(9, 30, 0), select.Value);

            // 越界钳制到 00:00:00 - 23:59:59
            select.Value = new TimeSpan(25, 0, 0);
            Assert.Equal(new TimeSpan(23, 59, 59), select.Value);
            select.Value = new TimeSpan(-1, 0, 0);
            Assert.Equal(TimeSpan.Zero, select.Value);

            // 相同值不重复触发
            select.Value = TimeSpan.Zero;
            Assert.Equal(3, changes);

            select.ClearSelection();
            Assert.Null(select.Value);
            Assert.Equal(4, changes);
        });
    }

    [Fact]
    public void TimeSelect_TrySetText_ShouldParseAndUpdate()
    {
        WinFormsTestHost.Run(() =>
        {
            using var select = new ElTimeSelect();

            Assert.True(select.TrySetText("9:30"));
            Assert.Equal(new TimeSpan(9, 30, 0), select.Value);
            Assert.Equal("09:30", select.DisplayText);

            Assert.True(select.TrySetText("08:05:20"));
            Assert.Equal(new TimeSpan(8, 5, 20), select.Value);

            Assert.False(select.TrySetText("not-a-time"));
            Assert.Equal(new TimeSpan(8, 5, 20), select.Value);

            Assert.False(select.TrySetText(null));
            Assert.Equal(new TimeSpan(8, 5, 20), select.Value);
        });
    }

    [Fact]
    public void TimeSelect_IsDropDownOpen_ShouldBeSettable()
    {
        WinFormsTestHost.Run(() =>
        {
            using var select = new ElTimeSelect();
            using var form = WinFormsTestHost.ShowOffscreen(select, 320, 120);

            Assert.False(select.IsDropDownOpen);
            select.IsDropDownOpen = true;
            Assert.True(select.IsDropDownOpen);

            select.IsDropDownOpen = false;
            Assert.False(select.IsDropDownOpen);
        });
    }

    [Fact]
    public void TimeSelect_EditableAndBounds_ShouldRoundtrip()
    {
        WinFormsTestHost.Run(() =>
        {
            using var select = new ElTimeSelect();

            select.Editable = false;
            Assert.False(select.Editable);
            select.Editable = true;
            Assert.True(select.Editable);

            select.MinTime = "08:30";
            Assert.Equal("08:30", select.MinTime);
            select.MaxTime = " 17:15 ";
            Assert.Equal(" 17:15 ", select.MaxTime);
        });
    }
}
