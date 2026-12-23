using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace ElPlus.Tests;

public class ElNotificationTests
{
    private static List<ContentControl> Items(OverlayTestHost host) =>
        host.OverlayContents.OfType<StackPanel>()
            .SelectMany(panel => panel.Children.OfType<ContentControl>())
            .ToList();

    private static ContentControl SingleItem(OverlayTestHost host) => Assert.Single(Items(host));

    [Fact]
    public void Show_DefaultPositionTopRight_DisplaysTitleAndMessage()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var handle = ElNotification.Show(new ElNotificationOptions
            {
                Title = "通知标题",
                Message = "通知正文",
                Duration = 0,
                Owner = host.Window,
            });
            host.Pump();

            Assert.True(handle.IsOpen);
            Assert.Equal("通知标题", handle.Title);
            Assert.Equal("通知正文", handle.Message);
            var item = SingleItem(host);
            var texts = OverlayTestUtil.Descendants<TextBlock>(item).Select(t => t.Text).ToList();
            Assert.Contains("通知标题", texts);
            Assert.Contains("通知正文", texts);

            var bounds = host.BoundsInRoot(item);
            Assert.Equal(host.Root.ActualWidth - item.ActualWidth - 16, bounds.X, 1);
            Assert.Equal(16, bounds.Y, 1);
        });
    }

    [Theory]
    [InlineData(ElNotificationPosition.TopLeft, true, true)]
    [InlineData(ElNotificationPosition.BottomLeft, true, false)]
    [InlineData(ElNotificationPosition.TopRight, false, true)]
    [InlineData(ElNotificationPosition.BottomRight, false, false)]
    public void Position_PlacesNotificationAtExpectedCorner(ElNotificationPosition position, bool left, bool top)
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            ElNotification.Show(new ElNotificationOptions
            {
                Title = "标题",
                Message = "正文",
                Position = position,
                Duration = 0,
                Owner = host.Window,
            });
            host.Pump();

            var item = SingleItem(host);
            var bounds = host.BoundsInRoot(item);
            var panelBounds = host.BoundsInRoot(host.OverlayContents.Single());
            if (left)
            {
                Assert.Equal(16, bounds.X, 1);
            }
            else
            {
                Assert.Equal(host.Root.ActualWidth - bounds.Width - 16, bounds.X, 1);
            }

            if (top)
            {
                Assert.Equal(16, panelBounds.Y, 1);
            }
            else
            {
                Assert.Equal(host.Root.ActualHeight - 16, panelBounds.Bottom, 1);
            }
        });
    }

    [Fact]
    public void DifferentPositions_UseSeparateHosts()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var first = ElNotification.Show(new ElNotificationOptions { Message = "右上", Duration = 0, Owner = host.Window });
            var second = ElNotification.Show(new ElNotificationOptions
            {
                Message = "左下",
                Position = ElNotificationPosition.BottomLeft,
                Duration = 0,
                Owner = host.Window,
            });
            host.Pump();

            Assert.Equal(2, host.OverlayContents.Count());
            Assert.Equal(2, Items(host).Count);
            Assert.True(first.IsOpen);
            Assert.True(second.IsOpen);

            ElNotification.CloseAll(host.Window);
            host.Pump();
            Assert.Empty(host.OverlayContents);
        });
    }

    [Fact]
    public void SamePosition_StacksNotificationsInOneHost()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var handles = Enumerable.Range(0, 4)
                .Select(i => ElNotification.Show(new ElNotificationOptions { Message = $"通知 {i}", Duration = 0, Owner = host.Window }))
                .ToList();
            host.Pump();

            Assert.Single(host.OverlayContents);
            Assert.Equal(4, Items(host).Count);
            Assert.Equal(
                Enumerable.Range(0, 4).Select(i => $"通知 {i}"),
                Items(host).Select(item => OverlayTestUtil.Descendants<TextBlock>(item).Last().Text));
            Assert.All(handles, h => Assert.True(h.IsOpen));
        });
    }

    [Fact]
    public void HandleClose_RemovesOnlyThatNotification()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var first = ElNotification.Show(new ElNotificationOptions { Message = "一", Duration = 0, Owner = host.Window });
            var second = ElNotification.Show(new ElNotificationOptions { Message = "二", Duration = 0, Owner = host.Window });
            host.Pump();

            first.Close();
            host.Pump();

            Assert.False(first.IsOpen);
            Assert.True(second.IsOpen);
            Assert.Single(Items(host));
            Assert.Single(host.OverlayContents);
        });
    }

    [Fact]
    public void AutoClose_AfterDuration_ClosesNotification()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var closed = 0;
            var handle = ElNotification.Show(new ElNotificationOptions { Message = "自动关闭", Duration = 40, Owner = host.Window });
            handle.Closed += (_, _) => closed++;
            host.Pump();

            OverlayTestUtil.PumpUntil(() => !handle.IsOpen, 2000);

            Assert.False(handle.IsOpen);
            Assert.Equal(1, closed);
            Assert.Empty(host.OverlayContents);
        });
    }

    [Fact]
    public void ShowClose_True_ShowsCloseButton_AndClickingCloses()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var handle = ElNotification.Show(new ElNotificationOptions
            {
                Title = "可关闭",
                Message = "正文",
                Duration = 0,
                ShowClose = true,
                Owner = host.Window,
            });
            host.Pump();

            var close = OverlayTestUtil.FindByName<ButtonBase>(SingleItem(host), "PART_Close");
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
            var handle = ElNotification.Show(new ElNotificationOptions
            {
                Message = "正文",
                Duration = 0,
                ShowClose = false,
                Owner = host.Window,
            });
            host.Pump();

            var close = OverlayTestUtil.FindByName<ButtonBase>(SingleItem(host), "PART_Close");
            Assert.Equal(Visibility.Collapsed, close!.Visibility);
            handle.Close();
        });
    }

    [Fact]
    public void EmptyTitle_CollapsesTitleElement()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var handle = ElNotification.Show(new ElNotificationOptions { Message = "只有正文", Duration = 0, Owner = host.Window });
            host.Pump();

            var title = OverlayTestUtil.FindByName<TextBlock>(SingleItem(host), "PART_Title");
            Assert.Equal(Visibility.Collapsed, title!.Visibility);
            handle.Close();
        });
    }

    [Fact]
    public void ErrorType_UsesDangerForeground()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var handle = ElNotification.Show(new ElNotificationOptions
            {
                Title = "失败",
                Message = "出错了",
                Type = ElMessageType.Error,
                Duration = 0,
                Owner = host.Window,
            });
            host.Pump();

            var item = SingleItem(host);
            var expected = (SolidColorBrush)Application.Current!.TryFindResource("ElBrushDanger")!;
            var actual = Assert.IsType<SolidColorBrush>(item.Foreground);
            Assert.Equal(expected.Color, actual.Color);
            handle.Close();
        });
    }

    [Fact]
    public void ConvenienceMethods_CreateSuccessNotification()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var handle = ElNotification.Show(new ElNotificationOptions
            {
                Title = "成功",
                Message = "已保存",
                Type = ElMessageType.Success,
                Duration = 0,
                Owner = host.Window,
            });
            host.Pump();

            Assert.Equal("成功", handle.Title);
            Assert.Equal("已保存", handle.Message);
            var item = SingleItem(host);
            var expected = (SolidColorBrush)Application.Current!.TryFindResource("ElBrushSuccess")!;
            Assert.Equal(expected.Color, Assert.IsType<SolidColorBrush>(item.Foreground).Color);
            handle.Close();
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
            var first = ElNotification.Show(new ElNotificationOptions { Message = "一", Duration = 0, Owner = host1.Window });
            var second = ElNotification.Show(new ElNotificationOptions { Message = "二", Duration = 0, Owner = host2.Window });
            host1.Pump();
            host2.Pump();

            ElNotification.CloseAll(host1.Window);
            host1.Pump();
            host2.Pump();

            Assert.False(first.IsOpen);
            Assert.True(second.IsOpen);
            Assert.Empty(host1.OverlayContents);
            Assert.Single(host2.OverlayContents);

            ElNotification.CloseAll(host2.Window);
            host2.Pump();
            Assert.False(second.IsOpen);
        });
    }
}
