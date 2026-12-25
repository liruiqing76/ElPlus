using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace ElPlus.WinForms.Tests;

public class Phase8ControlTests
{
    private static void Paint(Control control)
    {
        using var bitmap = new Bitmap(Math.Max(1, control.Width), Math.Max(1, control.Height));
        control.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
    }

    private static void InvokeNonPublic(object target, string method, params object?[] args)
    {
        var type = target.GetType();
        MethodInfo? info = null;
        while (type is not null && info is null)
        {
            info = type.GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            type = type.BaseType;
        }

        info!.Invoke(target, args);
    }

    private static void AutoCloseDialog(bool result)
    {
        var timer = new System.Windows.Forms.Timer { Interval = 60 };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            timer.Dispose();
            if (!ElWinOverlayManager.CloseTopDialog(result))
            {
                ElWinOverlayManager.CloseTopDrawer(result);
            }
        };
        timer.Start();
    }

    private static void AutoCloseDrawer(bool result)
    {
        var timer = new System.Windows.Forms.Timer { Interval = 60 };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            timer.Dispose();
            ElWinOverlayManager.CloseTopDrawer(result);
        };
        timer.Start();
    }

    [Fact]
    public void Affix_ShouldPinWhenScrolledAndRestore()
    {
        WinFormsTestHost.Run(() =>
        {
            var panel = new Panel { AutoScroll = true, Width = 300, Height = 180 };
            var spacer = new Panel { Width = 280, Height = 800 };
            panel.Controls.Add(spacer);
            var affix = new ElAffix
            {
                Top = 50,
                Left = 10,
                Width = 160,
                Height = 32,
                Offset = 10,
                Target = panel,
            };
            var changes = 0;
            affix.PinnedChanged += (_, _) => changes++;
            panel.Controls.Add(affix);
            using var form = WinFormsTestHost.ShowOffscreen(panel, 320, 200);
            panel.AutoScrollPosition = Point.Empty;
            affix.UpdatePosition();
            Paint(affix);
            Assert.False(affix.IsPinned);
            Assert.Equal(50, affix.Top);

            panel.AutoScrollPosition = new Point(0, 100);
            affix.UpdatePosition();
            Assert.True(affix.IsPinned);
            Assert.Equal(10, affix.Top);

            panel.AutoScrollPosition = Point.Empty;
            affix.UpdatePosition();
            Assert.False(affix.IsPinned);
            Assert.Equal(50, affix.Top);
            Assert.True(changes >= 2);

            affix.Placement = ElAffixPlacement.Bottom;
            affix.Top = 500;
            panel.AutoScrollPosition = new Point(0, 200);
            affix.UpdatePosition();
            Assert.True(affix.IsPinned);
            Assert.Equal(138, affix.Top);
        });
    }

    [Fact]
    public void Tour_ShouldNavigateFinishAndClose()
    {
        WinFormsTestHost.Run(() =>
        {
            var panel = new Panel { Width = 700, Height = 420 };
            var target = new ElButton { Text = "目标", Left = 40, Top = 40, Width = 100, Height = 32 };
            panel.Controls.Add(target);
            var tour = new ElTour { Width = 320, Height = 164 };
            tour.Steps.Add(new ElTourStep("第一步", "说明一") { Target = target });
            tour.Steps.Add(new ElTourStep("第二步", "说明二"));
            var stepChanges = 0;
            var finished = 0;
            var closed = 0;
            tour.StepChanged += (_, _) => stepChanges++;
            tour.Finished += (_, _) => finished++;
            tour.Closed += (_, _) => closed++;
            panel.Controls.Add(tour);
            using var form = WinFormsTestHost.ShowOffscreen(panel, 720, 440);

            Assert.False(tour.Visible);
            tour.Open();
            Assert.True(tour.IsOpen);
            Assert.True(tour.Visible);
            Assert.Equal(0, tour.CurrentIndex);
            Assert.Equal("第一步", tour.CurrentStep?.Title);
            Assert.Equal(target.Left, tour.Left);
            Assert.True(tour.Top > target.Top);
            Paint(tour);

            tour.Next();
            Assert.Equal(1, tour.CurrentIndex);
            Assert.Equal("第二步", tour.CurrentStep?.Title);
            tour.Previous();
            Assert.Equal(0, tour.CurrentIndex);
            tour.Next();
            tour.Next();
            Assert.Equal(1, finished);
            Assert.Equal(1, closed);
            Assert.False(tour.IsOpen);
            Assert.False(tour.Visible);

            tour.Open();
            InvokeNonPublic(tour, "OnKeyDown", new KeyEventArgs(Keys.Right));
            Assert.Equal(1, tour.CurrentIndex);
            InvokeNonPublic(tour, "OnKeyDown", new KeyEventArgs(Keys.Left));
            Assert.Equal(0, tour.CurrentIndex);
            InvokeNonPublic(tour, "OnKeyDown", new KeyEventArgs(Keys.Escape));
            Assert.False(tour.IsOpen);
            Assert.True(stepChanges >= 4);
        });
    }

    [Fact]
    public void Loading_ShouldShowAndHideOverlay()
    {
        WinFormsTestHost.Run(() =>
        {
            var host = new Panel { Width = 320, Height = 180 };
            using var form = WinFormsTestHost.ShowOffscreen(host, 340, 200);
            Assert.False(ElLoading.IsLoading(host));
            var handle = ElLoading.Show(host, "加载中");
            Assert.True(ElLoading.IsLoading(host));
            Assert.False(handle.IsClosed);
            Paint(host);

            handle.Close();
            Assert.True(handle.IsClosed);
            Assert.False(ElLoading.IsLoading(host));
            handle.Close();

            ElLoading.Show(host);
            Assert.True(ElLoading.IsLoading(host));
            ElLoading.Hide(host);
            Assert.False(ElLoading.IsLoading(host));
        });
    }

    [Fact]
    public void MessageBox_AlertConfirmPrompt_ShouldReturnResults()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                var owner = new Form { Width = 360, Height = 240, StartPosition = FormStartPosition.Manual, Location = new Point(-3000, -3000) };
                owner.Show();
                WinFormsTestHost.DoEvents();
                Assert.True(ElWinOverlayManager.ActiveDialogCount == 0);

                AutoCloseDialog(true);
                Assert.True(ElMessageBox.Alert(owner, "操作成功"));
                Assert.Equal(0, ElWinOverlayManager.ActiveDialogCount);

                AutoCloseDialog(true);
                Assert.True(ElMessageBox.Confirm(owner, "确定删除？"));
                AutoCloseDialog(false);
                Assert.False(ElMessageBox.Confirm(owner, "确定删除？"));

                AutoCloseDialog(true);
                Assert.Equal("默认值", ElMessageBox.Prompt(owner, "请输入名称", "输入", "默认值"));
                AutoCloseDialog(false);
                Assert.Null(ElMessageBox.Prompt(owner, "请输入名称", "输入", "默认值"));
                owner.Close();
            }
            finally
            {
                ElWinOverlayManager.CloseAll();
            }
        });
    }

    [Fact]
    public void Drawer_ShouldShowWithDirectionAndClose()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                var owner = new Form { Width = 600, Height = 400, StartPosition = FormStartPosition.Manual, Location = new Point(-3000, -3000) };
                owner.Show();
                WinFormsTestHost.DoEvents();
                Assert.Equal(0, ElWinOverlayManager.ActiveDrawerCount);

                AutoCloseDrawer(true);
                var confirmed = ElDrawer.ShowDialog(owner, new ElDrawerOptions
                {
                    Title = "详情",
                    Direction = ElDrawerDirection.Right,
                    Size = 300,
                    ContentFactory = () => new Label { Text = "抽屉内容", Dock = DockStyle.Fill },
                });
                Assert.True(confirmed);
                Assert.Equal(0, ElWinOverlayManager.ActiveDrawerCount);

                AutoCloseDrawer(false);
                var cancelled = ElDrawer.ShowDialog(owner, new ElDrawerOptions
                {
                    Title = "左侧",
                    Direction = ElDrawerDirection.Left,
                    Size = 260,
                    ShowClose = false,
                });
                Assert.False(cancelled);
                Assert.Equal(0, ElWinOverlayManager.ActiveDrawerCount);
                owner.Close();
            }
            finally
            {
                ElWinOverlayManager.CloseAll();
            }
        });
    }

    [Fact]
    public void DrawerForm_ShouldSizeAndPositionByDirection()
    {
        WinFormsTestHost.Run(() =>
        {
            var owner = new Form { Width = 500, Height = 360, StartPosition = FormStartPosition.Manual, Location = new Point(40, 40) };
            using var form = new DrawerForm(new ElDrawerOptions { Title = "抽屉", Direction = ElDrawerDirection.Bottom, Size = 200 });
            form.Show(owner);
            WinFormsTestHost.DoEvents();
            Assert.Equal(owner.Width, form.Width);
            Assert.Equal(200, form.Height);
            Assert.Equal(owner.Bottom, form.Bottom);
            form.Close();
        });
    }
}
