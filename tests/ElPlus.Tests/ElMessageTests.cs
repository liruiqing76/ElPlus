using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace ElPlus.Tests;

public class ElMessageTests
{
    private static StackPanel Panel(OverlayTestHost host) =>
        Assert.IsType<StackPanel>(host.OverlayContents.Single());

    private static List<ContentControl> Items(OverlayTestHost host) =>
        Panel(host).Children.OfType<ContentControl>().ToList();

    private static string TextOf(ContentControl item) =>
        OverlayTestUtil.Descendants<TextBlock>(item).First().Text;

    [Fact]
    public void Show_DisplaysMessageInStackPanel_AndReturnsHandle()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var handle = ElMessage.Show(new ElMessageOptions
            {
                Text = "保存成功",
                Type = ElMessageType.Success,
                Duration = 0,
                Owner = host.Window,
            });
            host.Pump();

            Assert.True(handle.IsOpen);
            Assert.Equal("保存成功", handle.Text);
            var item = Assert.Single(Items(host));
            Assert.Equal("保存成功", TextOf(item));
        });
    }

    [Fact]
    public void ConvenienceMethods_MapToTypes_AndFallBackToLoadedWindow()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var handles = new[]
            {
                ElMessage.Success("成功", 0),
                ElMessage.Warning("警告", 0),
                ElMessage.Info("信息", 0),
                ElMessage.Error("错误", 0),
            };
            host.Pump();

            // 未指定 Owner 时回退到活动窗口 / 主窗口 / 任一已加载可见窗口（此处只有 host.Window）
            Assert.Equal(4, Items(host).Count);
            Assert.Equal(new[] { "成功", "警告", "信息", "错误" }, Items(host).Select(TextOf));
            Assert.All(handles, h => Assert.True(h.IsOpen));

            ElMessage.CloseAll();
            host.Pump();
            Assert.All(handles, h => Assert.False(h.IsOpen));
            Assert.Empty(host.OverlayContents);
        });
    }

    [Fact]
    public void TwentyMessages_AllDisplayedInOrder_WithoutLoss()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var handles = new List<ElMessageHandle>();
            for (var i = 0; i < 20; i++)
            {
                handles.Add(ElMessage.Show(new ElMessageOptions
                {
                    Text = $"消息 {i}",
                    Duration = 0,
                    Owner = host.Window,
                }));
            }

            host.Pump();

            var items = Items(host);
            Assert.Equal(20, items.Count);
            Assert.Equal(Enumerable.Range(0, 20).Select(i => $"消息 {i}"), items.Select(TextOf));
            Assert.All(handles, h => Assert.True(h.IsOpen));
            Assert.Equal(1, OverlayManager.GetOpenCount(host.Window));

            ElMessage.CloseAll(host.Window);
            host.Pump();
            Assert.Empty(host.OverlayContents);
            Assert.All(handles, h => Assert.False(h.IsOpen));
        });
    }

    [Fact]
    public void HandleClose_RemovesOnlyThatItem_AndKeepsOverlayWhileOthersRemain()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var first = ElMessage.Show(new ElMessageOptions { Text = "第一条", Duration = 0, Owner = host.Window });
            var second = ElMessage.Show(new ElMessageOptions { Text = "第二条", Duration = 0, Owner = host.Window });
            host.Pump();

            first.Close();
            host.Pump();

            Assert.False(first.IsOpen);
            Assert.True(second.IsOpen);
            Assert.Equal("第二条", TextOf(Assert.Single(Items(host))));
            Assert.Single(host.OverlayContents);

            second.Close();
            host.Pump();
            Assert.Empty(host.OverlayContents);
        });
    }

    [Fact]
    public void CloseAll_ClosesEveryHandle_AndRemovesOverlay()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var handles = Enumerable.Range(0, 5)
                .Select(i => ElMessage.Show(new ElMessageOptions { Text = $"m{i}", Duration = 0, Owner = host.Window }))
                .ToList();
            host.Pump();

            ElMessage.CloseAll(host.Window);
            host.Pump();

            Assert.All(handles, h => Assert.False(h.IsOpen));
            Assert.Empty(host.OverlayContents);
            Assert.Equal(0, OverlayManager.GetOpenCount(host.Window));
        });
    }

    [Fact]
    public void AutoClose_AfterDuration_ClosesMessage()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var closed = 0;
            var handle = ElMessage.Show(new ElMessageOptions { Text = "自动关闭", Duration = 40, Owner = host.Window });
            handle.Closed += (_, _) => closed++;
            host.Pump();

            OverlayTestUtil.PumpUntil(() => !handle.IsOpen, 2000);

            Assert.False(handle.IsOpen);
            Assert.Equal(1, closed);
            Assert.Empty(host.OverlayContents);
        });
    }

    [Fact]
    public void DurationZero_DoesNotAutoClose()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var handle = ElMessage.Show(new ElMessageOptions { Text = "常驻", Duration = 0, Owner = host.Window });
            host.Pump();

            OverlayTestUtil.PumpUntil(() => false, 120);
            Assert.True(handle.IsOpen);
            handle.Close();
        });
    }

    [Fact]
    public void ShowClose_True_ShowsCloseButton_AndClickingCloses()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var handle = ElMessage.Show(new ElMessageOptions
            {
                Text = "可关闭",
                Duration = 0,
                ShowClose = true,
                Owner = host.Window,
            });
            host.Pump();

            var item = Assert.Single(Items(host));
            var close = OverlayTestUtil.FindByName<ButtonBase>(item, "PART_Close");
            Assert.NotNull(close);
            Assert.Equal(Visibility.Visible, close!.Visibility);

            OverlayTestUtil.Click(close);
            host.Pump();
            Assert.False(handle.IsOpen);
            Assert.Empty(host.OverlayContents);
        });
    }

    [Fact]
    public void ShowClose_False_HidesCloseButton()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var handle = ElMessage.Show(new ElMessageOptions { Text = "不可关闭", Duration = 0, Owner = host.Window });
            host.Pump();

            var item = Assert.Single(Items(host));
            var close = OverlayTestUtil.FindByName<ButtonBase>(item, "PART_Close");
            Assert.Equal(Visibility.Collapsed, close!.Visibility);
            handle.Close();
        });
    }

    [Fact]
    public void SuccessType_UsesSuccessPaletteColor()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            ElMessage.Show(new ElMessageOptions
            {
                Text = "成功",
                Type = ElMessageType.Success,
                Duration = 0,
                Owner = host.Window,
            });
            host.Pump();

            var item = Assert.Single(Items(host));
            var expected = (SolidColorBrush)Application.Current!.TryFindResource("ElBrushSuccess")!;
            var actual = Assert.IsType<SolidColorBrush>(item.Foreground);
            Assert.Equal(expected.Color, actual.Color);
        });
    }

    [Fact]
    public void HandleClose_IsIdempotent_AndRaisesClosedOnce()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var closed = 0;
            var handle = ElMessage.Show(new ElMessageOptions { Text = "一次", Duration = 0, Owner = host.Window });
            handle.Closed += (_, _) => closed++;
            host.Pump();

            handle.Close();
            handle.Close();
            host.Pump();

            Assert.Equal(1, closed);
        });
    }

    [Fact]
    public void WindowClosed_ClosesMessagesAndHandles()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var host = new OverlayTestHost();
            var closed = 0;
            var handle = ElMessage.Show(new ElMessageOptions { Text = "窗口关闭", Duration = 0, Owner = host.Window });
            handle.Closed += (_, _) => closed++;
            host.Pump();

            host.Window.Close();
            Wpf.DoEvents();

            Assert.False(handle.IsOpen);
            Assert.Equal(1, closed);
        });
    }

    [Fact]
    public void CloseAll_WithWindow_OnlyAffectsThatWindow()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host1 = new OverlayTestHost();
            using var host2 = new OverlayTestHost();
            var first = ElMessage.Show(new ElMessageOptions { Text = "窗口一", Duration = 0, Owner = host1.Window });
            var second = ElMessage.Show(new ElMessageOptions { Text = "窗口二", Duration = 0, Owner = host2.Window });
            host1.Pump();
            host2.Pump();

            ElMessage.CloseAll(host1.Window);
            host1.Pump();
            host2.Pump();

            Assert.False(first.IsOpen);
            Assert.True(second.IsOpen);
            Assert.Empty(host1.OverlayContents);
            Assert.Single(host2.OverlayContents);

            ElMessage.CloseAll(host2.Window);
            host2.Pump();
            Assert.False(second.IsOpen);
        });
    }
}
