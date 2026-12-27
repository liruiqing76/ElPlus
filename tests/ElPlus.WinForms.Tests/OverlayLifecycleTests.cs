using System.Drawing;
using System.Windows.Forms;

namespace ElPlus.WinForms.Tests;

/// <summary>WinForms 浮层在 owner 关闭时的生命周期清理（审计 P1-2）。</summary>
public class OverlayLifecycleTests
{
    private static Form ShowHost(Control? child = null)
    {
        var host = new Form
        {
            Width = 420,
            Height = 260,
            StartPosition = FormStartPosition.Manual,
            Location = new Point(-2000, 50),
        };
        if (child is not null)
        {
            host.Controls.Add(child);
        }

        host.Show();
        WinFormsTestHost.DoEvents();
        return host;
    }

    [Fact]
    public void Message_OwnerClosed_ShouldCleanupAndInvokeCallback()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                ElWinOverlayManager.CloseAll();
                var host = ShowHost();
                var closed = 0;
                ElMessage.Show(host, "保存成功", ElMessageType.Success, 0, true, () => closed++);
                WinFormsTestHost.DoEvents();
                Assert.Equal(1, ElWinOverlayManager.VisibleMessageCount);

                host.Close();
                WinFormsTestHost.DoEvents();
                Assert.Equal(0, ElWinOverlayManager.VisibleMessageCount);
                Assert.Equal(1, closed);
                host.Dispose();
            }
            finally
            {
                ElWinOverlayManager.CloseAll();
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void Notification_OwnerClosed_ShouldCleanupAndInvokeCallback()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                ElWinOverlayManager.CloseAll();
                var host = ShowHost();
                var closed = 0;
                ElNotification.Show(host, "提交成功", "数据已保存", ElMessageType.Success, 0, true, () => closed++);
                WinFormsTestHost.DoEvents();
                Assert.Equal(1, ElWinOverlayManager.VisibleNotificationCount);

                host.Close();
                WinFormsTestHost.DoEvents();
                Assert.Equal(0, ElWinOverlayManager.VisibleNotificationCount);
                Assert.Equal(1, closed);
                host.Dispose();
            }
            finally
            {
                ElWinOverlayManager.CloseAll();
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void Dropdown_OwnerClosed_ShouldCleanupAndInvokeCallback()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                ElWinOverlayManager.CloseAll();
                var select = new ElSelect { Width = 180, AutomaticDropdown = false };
                select.Items.Add(new ElOption("A", "a"));
                var host = ShowHost(select);
                var closed = 0;
                ElWinOverlayManager.ShowDropdown(select, new Label { Text = "content" }, 180, () => closed++);
                WinFormsTestHost.DoEvents();
                Assert.True(ElWinOverlayManager.IsDropdownVisible);

                host.Close();
                WinFormsTestHost.DoEvents();
                Assert.False(ElWinOverlayManager.IsDropdownVisible);
                Assert.Equal(1, closed);
                host.Dispose();
            }
            finally
            {
                ElWinOverlayManager.CloseAll();
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void Popover_OwnerClosed_ShouldCleanupAndInvokeCallback()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                ElWinOverlayManager.CloseAll();
                var label = new Label { Text = "target", Location = new Point(20, 20) };
                var host = ShowHost(label);
                var closed = 0;
                ElWinOverlayManager.ShowPopover(label, new Panel { Size = new Size(80, 40) }, null, OverlayPlacement.Bottom, () => closed++);
                WinFormsTestHost.DoEvents();
                Assert.True(ElWinOverlayManager.IsPopoverVisible);

                host.Close();
                WinFormsTestHost.DoEvents();
                Assert.False(ElWinOverlayManager.IsPopoverVisible);
                Assert.Equal(1, closed);
                host.Dispose();
            }
            finally
            {
                ElWinOverlayManager.CloseAll();
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void Tooltip_OwnerClosed_ShouldCleanupAndAllowReuse()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                ElWinOverlayManager.CloseAll();
                var label = new Label { Text = "target", Location = new Point(20, 20) };
                var host = ShowHost(label);
                ElWinOverlayManager.ShowTooltip(label, "提示");
                WinFormsTestHost.DoEvents();
                Assert.True(ElWinOverlayManager.IsTooltipVisible);

                host.Close();
                WinFormsTestHost.DoEvents();
                Assert.False(ElWinOverlayManager.IsTooltipVisible);
                host.Dispose();

                var secondLabel = new Label { Text = "target", Location = new Point(20, 20) };
                var secondHost = ShowHost(secondLabel);
                ElWinOverlayManager.ShowTooltip(secondLabel, "再次提示");
                WinFormsTestHost.DoEvents();
                Assert.True(ElWinOverlayManager.IsTooltipVisible);
                secondHost.Close();
                WinFormsTestHost.DoEvents();
                secondHost.Dispose();
            }
            finally
            {
                ElWinOverlayManager.CloseAll();
                ElWinThemeManager.Reset();
            }
        });
    }
}
