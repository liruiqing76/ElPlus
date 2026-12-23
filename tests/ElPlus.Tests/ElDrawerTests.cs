using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace ElPlus.Tests;

public class ElDrawerTests
{
    private static (OverlayTestHost Host, ElDrawer Drawer) Create(ElDrawerDirection direction = ElDrawerDirection.Right)
    {
        var host = new OverlayTestHost();
        var drawer = new ElDrawer
        {
            Title = "抽屉标题",
            Direction = direction,
            Content = new Border { Width = 120, Height = 40 },
        };
        host.Root.Children.Add(drawer);
        host.Pump();
        return (host, drawer);
    }

    [Theory]
    [InlineData(ElDrawerDirection.Left, 0, 0, 300, 600)]
    [InlineData(ElDrawerDirection.Right, 500, 0, 300, 600)]
    [InlineData(ElDrawerDirection.Top, 0, 0, 800, 300)]
    [InlineData(ElDrawerDirection.Bottom, 0, 300, 800, 300)]
    public void Direction_PlacesAndSizesSurfaceAtViewportEdge(ElDrawerDirection direction, double x, double y, double w, double h)
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, drawer) = Create(direction);
            using (host)
            {
                drawer.Size = 300;
                drawer.IsOpen = true;
                host.Pump();

                var surface = host.OverlayContents.Single();
                var bounds = host.BoundsInRoot(surface);
                Assert.Equal(x, bounds.X, 1);
                Assert.Equal(y, bounds.Y, 1);
                Assert.Equal(w, bounds.Width, 1);
                Assert.Equal(h, bounds.Height, 1);
            }
        });
    }

    [Fact]
    public void DefaultSize_UsesComponentToken()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, drawer) = Create();
            using (host)
            {
                drawer.IsOpen = true;
                host.Pump();

                var surface = host.OverlayContents.Single();
                var expected = (double)Application.Current!.TryFindResource("ElDrawerDefaultSize")!;
                Assert.Equal(expected, surface.Width, 1);
            }
        });
    }

    [Fact]
    public void IsOpen_ShowsModalOverlay_WithTitle()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, drawer) = Create();
            using (host)
            {
                drawer.IsOpen = true;
                host.Pump();

                Assert.Single(host.OverlayContents);
                Assert.Single(host.MaskCanvas.Children);
                var title = OverlayTestUtil.FindByName<TextBlock>(host.OverlayContents.Single(), "PART_Title");
                Assert.Equal("抽屉标题", title!.Text);
                Assert.NotNull(drawer.Handle);
            }
        });
    }

    [Fact]
    public void CloseAsync_BeforeCloseFalse_KeepsDrawerOpen()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, drawer) = Create();
            using (host)
            {
                drawer.BeforeClose = () => Task.FromResult(false);
                drawer.IsOpen = true;
                host.Pump();
                var task = drawer.CloseAsync();
                host.Pump();

                Assert.False(task.Result);
                Assert.True(drawer.IsOpen);
                Assert.NotNull(drawer.Handle);
            }
        });
    }

    [Fact]
    public void CloseAsync_BeforeCloseTrue_ClosesDrawer()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, drawer) = Create();
            using (host)
            {
                drawer.BeforeClose = () => Task.FromResult(true);
                drawer.IsOpen = true;
                host.Pump();
                var task = drawer.CloseAsync();
                host.Pump();

                Assert.True(task.Result);
                Assert.False(drawer.IsOpen);
                Assert.Null(drawer.Handle);
            }
        });
    }

    [Fact]
    public void Escape_ClosesDrawer_AndSyncsIsOpen()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, drawer) = Create();
            using (host)
            {
                drawer.IsOpen = true;
                host.Pump();
                host.RaiseEscape();
                host.Pump();

                Assert.False(drawer.IsOpen);
                Assert.Null(drawer.Handle);
                Assert.Empty(host.OverlayContents);
            }
        });
    }

    [Fact]
    public void NestedDrawers_EscapeClosesTopmostOnly()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var first = new ElDrawer { Title = "第一层", Content = new Border() };
            var second = new ElDrawer { Title = "第二层", Content = new Border() };
            host.Root.Children.Add(first);
            host.Root.Children.Add(second);
            host.Pump();

            first.IsOpen = true;
            second.IsOpen = true;
            host.Pump();
            Assert.Equal(2, OverlayManager.GetOpenCount(host.Window));

            host.RaiseEscape();
            host.Pump();
            Assert.True(first.IsOpen);
            Assert.False(second.IsOpen);
            Assert.Equal(1, OverlayManager.GetOpenCount(host.Window));

            host.RaiseEscape();
            host.Pump();
            Assert.False(first.IsOpen);
            Assert.Equal(0, OverlayManager.GetOpenCount(host.Window));
        });
    }

    [Fact]
    public void MaskClick_ClosesDrawer()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, drawer) = Create();
            using (host)
            {
                drawer.IsOpen = true;
                host.Pump();
                var mask = Assert.IsType<System.Windows.Shapes.Rectangle>(host.MaskCanvas.Children[0]);
                OverlayTestUtil.RaiseMouseDown(mask);
                host.Pump();

                Assert.False(drawer.IsOpen);
                Assert.Null(drawer.Handle);
            }
        });
    }

    [Fact]
    public void ShowClose_False_CollapsesCloseButton()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, drawer) = Create();
            using (host)
            {
                drawer.ShowClose = false;
                drawer.IsOpen = true;
                host.Pump();

                var close = OverlayTestUtil.FindByName<ButtonBase>(host.OverlayContents.Single(), "PART_Close");
                Assert.Equal(Visibility.Collapsed, close!.Visibility);
            }
        });
    }

    [Fact]
    public void OpenedAndClosedEvents_Fire()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, drawer) = Create();
            using (host)
            {
                var opened = 0;
                var closed = 0;
                drawer.Opened += (_, _) => opened++;
                drawer.Closed += (_, _) => closed++;
                drawer.IsOpen = true;
                host.Pump();
                Wpf.DoEvents();
                Assert.Equal(1, opened);

                drawer.IsOpen = false;
                host.Pump();
                Assert.Equal(1, closed);
            }
        });
    }

    [Fact]
    public void DirectionChange_WhileOpen_RepositionsToNewEdge()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, drawer) = Create();
            using (host)
            {
                drawer.Size = 300;
                drawer.IsOpen = true;
                host.Pump();
                Assert.Equal(500, host.BoundsInRoot(host.OverlayContents.Single()).X, 1);

                drawer.Direction = ElDrawerDirection.Left;
                host.Pump();

                var surface = host.OverlayContents.Single();
                Assert.Equal(0, host.BoundsInRoot(surface).X, 1);
                Assert.NotNull(drawer.Handle);
            }
        });
    }

    [Fact]
    public void Unloaded_ClosesDrawer()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, drawer) = Create();
            using (host)
            {
                drawer.IsOpen = true;
                host.Pump();
                host.Root.Children.Remove(drawer);
                host.Pump();

                Assert.Null(drawer.Handle);
                Assert.Empty(host.OverlayContents);
            }
        });
    }
}
