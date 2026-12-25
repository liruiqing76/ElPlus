using System.Drawing;
using System.Windows.Forms;

namespace ElPlus.WinForms.Tests;

public class OverlayTests
{
    [Fact]
    public void Tooltip_ShouldShowAndHideViaOverlayManager()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var target = new ElButton { Text = "悬停", Width = 100 };
                using var form = WinFormsTestHost.ShowOffscreen(target);
                using var tooltip = new ElTooltip
                {
                    Target = target,
                    Text = "提示内容",
                    Placement = OverlayPlacement.Bottom,
                    ShowAfter = 0,
                    HideAfter = 0,
                };

                tooltip.Show();
                WinFormsTestHost.DoEvents();
                Assert.True(ElWinOverlayManager.IsTooltipVisible);

                tooltip.Hide();
                WinFormsTestHost.DoEvents();
                Assert.False(ElWinOverlayManager.IsTooltipVisible);
            }
            finally
            {
                ElWinOverlayManager.CloseAll();
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void Dialog_ShouldReturnResultAndInvokeFactoryOnce()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                ElWinOverlayManager.CloseAll();
                using var owner = new Form
                {
                    Width = 400,
                    Height = 300,
                    StartPosition = FormStartPosition.Manual,
                    Location = new Point(-3000, -3000),
                    ShowInTaskbar = false,
                };
                owner.Show();
                WinFormsTestHost.DoEvents();

                var calls = 0;
                var timer = new System.Windows.Forms.Timer { Interval = 60 };
                timer.Tick += (_, _) =>
                {
                    timer.Stop();
                    ElWinOverlayManager.CloseTopDialog(true);
                };
                timer.Start();

                var result = ElDialog.ShowDialog(owner, new ElDialogOptions
                {
                    Title = "测试对话框",
                    Width = 360,
                    Height = 200,
                    ShowFooter = false,
                    ContentFactory = () =>
                    {
                        calls++;
                        return new Label { Text = "内容", Dock = DockStyle.Fill };
                    },
                });
                timer.Dispose();

                Assert.True(result);
                Assert.Equal(1, calls);
                Assert.Equal(0, ElWinOverlayManager.ActiveDialogCount);
            }
            finally
            {
                ElWinOverlayManager.CloseAll();
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void Dialog_WithFooter_ShouldBuildAndCloseWithResult()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                ElWinOverlayManager.CloseAll();
                using var owner = new Form
                {
                    Width = 400,
                    Height = 300,
                    StartPosition = FormStartPosition.Manual,
                    Location = new Point(-3000, -3000),
                    ShowInTaskbar = false,
                };
                owner.Show();
                WinFormsTestHost.DoEvents();

                var timer = new System.Windows.Forms.Timer { Interval = 60 };
                timer.Tick += (_, _) =>
                {
                    timer.Stop();
                    ElWinOverlayManager.CloseTopDialog(true);
                };
                timer.Start();

                var result = ElDialog.ShowDialog(owner, new ElDialogOptions
                {
                    Title = "带底部按钮对话框",
                    Width = 380,
                    Height = 220,
                    ContentFactory = () => new Label { Text = "内容", Dock = DockStyle.Fill },
                });
                timer.Dispose();

                Assert.True(result);
                Assert.Equal(0, ElWinOverlayManager.ActiveDialogCount);
            }
            finally
            {
                ElWinOverlayManager.CloseAll();
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void DialogOptions_ShouldValidateNullArguments()
    {
        WinFormsTestHost.Run(() =>
        {
            Assert.Throws<ArgumentNullException>(() => ElDialog.ShowDialog(null!, new ElDialogOptions()));
            using var owner = new Form();
            Assert.Throws<ArgumentNullException>(() => ElDialog.ShowDialog(owner, null!));
        });
    }

    [Fact]
    public void Tooltip_ShouldValidateNullTarget()
    {
        Assert.Throws<ArgumentNullException>(() => ElWinOverlayManager.ShowTooltip(null!, "x"));
    }
}
