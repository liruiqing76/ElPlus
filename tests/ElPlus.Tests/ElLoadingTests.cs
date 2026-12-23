using System.Windows;
using System.Windows.Controls;

namespace ElPlus.Tests;

public class ElLoadingTests
{
    [Fact]
    public void Show_DisplaysOverlayWithMaskAndText()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var handle = ElLoading.Show(host.Window, "加载中…");
            host.Pump();

            Assert.True(handle.IsOpen);
            var surface = host.OverlayContents.Single();
            var text = OverlayTestUtil.FindByName<TextBlock>(surface, "PART_Text");
            Assert.Equal("加载中…", text!.Text);
            Assert.Equal(Visibility.Visible, text.Visibility);

            var mask = Assert.IsType<System.Windows.Shapes.Rectangle>(host.MaskCanvas.Children[0]);
            Assert.Equal(host.Root.ActualWidth, mask.Width, 1);
            Assert.Equal(host.Root.ActualHeight, mask.Height, 1);

            handle.Close();
            host.Pump();
            Assert.Empty(host.OverlayContents);
            Assert.Empty(host.MaskCanvas.Children);
        });
    }

    [Fact]
    public void Show_SameWindowTwice_ReturnsExistingHandle()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var first = ElLoading.Show(host.Window, "一");
            var second = ElLoading.Show(host.Window, "二");
            host.Pump();

            Assert.Same(first, second);
            Assert.Single(host.OverlayContents);
            first.Close();
        });
    }

    [Fact]
    public void NullText_HidesTextBlock()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var handle = ElLoading.Show(host.Window);
            host.Pump();

            var text = OverlayTestUtil.FindByName<TextBlock>(host.OverlayContents.Single(), "PART_Text");
            Assert.Equal(Visibility.Collapsed, text!.Visibility);
            handle.Close();
        });
    }

    [Fact]
    public void HandleClose_RaisesClosedOnce_AndHideClosesAll()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var closed = 0;
            var handle = ElLoading.Show(host.Window, "加载中");
            handle.Closed += (_, _) => closed++;
            host.Pump();

            handle.Close();
            handle.Close();
            host.Pump();
            Assert.Equal(1, closed);
            Assert.False(handle.IsOpen);

            var again = ElLoading.Show(host.Window, "再来");
            host.Pump();
            ElLoading.Hide(host.Window);
            host.Pump();
            Assert.False(again.IsOpen);
            Assert.Empty(host.OverlayContents);
        });
    }

    [Fact]
    public void IsLoadingAttached_CoversTargetElement_AndMaskOnlyCoversTarget()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var target = new Border { Width = 200, Height = 120 };
            Canvas.SetLeft(target, 100);
            Canvas.SetTop(target, 100);
            host.Root.Children.Add(target);
            host.Pump();

            ElLoading.SetText(target, "处理中");
            ElLoading.SetIsLoading(target, true);
            host.Pump();

            var surface = host.OverlayContents.Single();
            var bounds = host.BoundsInRoot(surface);
            var expected = host.BoundsInRoot(target);
            Assert.Equal(expected.X, bounds.X, 1);
            Assert.Equal(expected.Y, bounds.Y, 1);
            Assert.Equal(expected.Width, bounds.Width, 1);
            Assert.Equal(expected.Height, bounds.Height, 1);

            var mask = Assert.IsType<System.Windows.Shapes.Rectangle>(host.MaskCanvas.Children[0]);
            Assert.Equal(200, mask.Width, 1);
            Assert.Equal(120, mask.Height, 1);

            var text = OverlayTestUtil.FindByName<TextBlock>(surface, "PART_Text");
            Assert.Equal("处理中", text!.Text);

            ElLoading.SetIsLoading(target, false);
            host.Pump();
            Assert.Empty(host.OverlayContents);
            Assert.Empty(host.MaskCanvas.Children);
        });
    }

    [Fact]
    public void IsLoadingAttached_SetBeforeLoaded_OpensAfterElementLoaded()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var target = new Border { Width = 160, Height = 80 };
            ElLoading.SetIsLoading(target, true);
            Assert.Empty(host.OverlayContents);

            host.Root.Children.Add(target);
            host.Pump();
            host.Pump();

            Assert.Single(host.OverlayContents);
            ElLoading.SetIsLoading(target, false);
            host.Pump();
        });
    }

    [Fact]
    public void IsLoadingAttached_TextChange_UpdatesRenderedText()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var target = new Border { Width = 160, Height = 80 };
            host.Root.Children.Add(target);
            host.Pump();

            ElLoading.SetText(target, "旧文字");
            ElLoading.SetIsLoading(target, true);
            host.Pump();

            ElLoading.SetText(target, "新文字");
            host.Pump();

            var text = OverlayTestUtil.FindByName<TextBlock>(host.OverlayContents.Single(), "PART_Text");
            Assert.Equal("新文字", text!.Text);

            ElLoading.SetIsLoading(target, false);
            host.Pump();
        });
    }

    [Fact]
    public void IsLoadingAttached_ElementUnloaded_ClosesOverlayAndClearsFlag()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var target = new Border { Width = 160, Height = 80 };
            host.Root.Children.Add(target);
            host.Pump();

            ElLoading.SetIsLoading(target, true);
            host.Pump();
            Assert.Single(host.OverlayContents);

            host.Root.Children.Remove(target);
            host.Pump();

            Assert.Empty(host.OverlayContents);
            Assert.False(ElLoading.GetIsLoading(target));
        });
    }

    [Fact]
    public void IsLoadingAttached_NonFrameworkElement_Throws()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => ElLoading.SetIsLoading(new DependencyObject(), true));
        Assert.Contains("FrameworkElement", exception.Message);
    }
}
