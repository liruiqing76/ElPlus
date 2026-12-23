using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Shapes;

namespace ElPlus.Tests;

public class ElPopoverTests
{
    private static (OverlayTestHost Host, ElPopover Popover) Create(double left = 100, double top = 100)
    {
        var host = new OverlayTestHost();
        var popover = new ElPopover
        {
            Title = "标题",
            Body = "正文内容",
            Content = new Button { Content = "点我" },
        };
        Canvas.SetLeft(popover, left);
        Canvas.SetTop(popover, top);
        host.Root.Children.Add(popover);
        host.Pump();
        return (host, popover);
    }

    [Fact]
    public void DefaultStyle_AppliesTemplate()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, popover) = Create();
            using (host)
            {
                Assert.NotNull(popover.Template);
                Assert.NotNull(OverlayTestUtil.FindByName<ContentPresenter>(popover, "PART_Content"));
            }
        });
    }

    [Fact]
    public void IsOpen_Controlled_ShowsTitleAndBody()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, popover) = Create();
            using (host)
            {
                popover.IsOpen = true;
                host.Pump();

                var surface = host.OverlayContents.Single();
                var title = OverlayTestUtil.FindByName<TextBlock>(surface, "PART_Title");
                Assert.NotNull(title);
                Assert.Equal("标题", title!.Text);
                Assert.Equal(Visibility.Visible, title.Visibility);

                var body = OverlayTestUtil.FindByName<ContentPresenter>(surface, "PART_Content");
                Assert.NotNull(body);
                Assert.Equal("正文内容", body!.Content);
                Assert.NotNull(popover.Handle);
            }
        });
    }

    [Fact]
    public void EmptyTitle_CollapsesTitleElement()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, popover) = Create();
            using (host)
            {
                popover.Title = null;
                popover.IsOpen = true;
                host.Pump();

                var surface = host.OverlayContents.Single();
                var title = OverlayTestUtil.FindByName<TextBlock>(surface, "PART_Title");
                Assert.Equal(Visibility.Collapsed, title!.Visibility);
            }
        });
    }

    [Fact]
    public void TitleChange_WhileOpen_UpdatesVisibility()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, popover) = Create();
            using (host)
            {
                popover.IsOpen = true;
                host.Pump();
                popover.Title = string.Empty;
                host.Pump();

                var surface = host.OverlayContents.Single();
                var title = OverlayTestUtil.FindByName<TextBlock>(surface, "PART_Title");
                Assert.Equal(Visibility.Collapsed, title!.Visibility);
            }
        });
    }

    [Fact]
    public void Body_UIElement_IsUsedDirectly()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, popover) = Create();
            using (host)
            {
                var body = new Border { Width = 60, Height = 24 };
                popover.Body = body;
                popover.IsOpen = true;
                host.Pump();

                var surface = host.OverlayContents.Single();
                var presenter = OverlayTestUtil.FindByName<ContentPresenter>(surface, "PART_Content");
                Assert.Same(body, presenter!.Content);
            }
        });
    }

    [Fact]
    public void Placement_FlipNearBottomEdge_UpdatesArrowPlacement()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var host = new OverlayTestHost();
            using (host)
            {
                var popover = new ElPopover
                {
                    Title = "底部",
                    Body = "内容",
                    Content = new Button { Content = "触发" },
                    Placement = OverlayPlacement.Bottom,
                    IsOpen = true,
                };
                Canvas.SetLeft(popover, 350);
                Canvas.SetTop(popover, 540);
                host.Root.Children.Add(popover);
                host.Pump();

                Assert.NotNull(popover.Handle);
                Assert.Equal(OverlayPlacement.Top, popover.Handle!.ResolvedPlacement);
                var surface = host.OverlayContents.Single();
                var arrow = OverlayTestUtil.FindByName<Path>(surface, "PART_Arrow");
                Assert.Equal(Visibility.Visible, arrow!.Visibility);
            }
        });
    }

    [Fact]
    public void ShowArrow_False_HidesArrow()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, popover) = Create();
            using (host)
            {
                popover.ShowArrow = false;
                popover.IsOpen = true;
                host.Pump();

                var surface = host.OverlayContents.Single();
                var arrow = OverlayTestUtil.FindByName<Path>(surface, "PART_Arrow");
                Assert.Equal(Visibility.Collapsed, arrow!.Visibility);
            }
        });
    }

    [Fact]
    public void Disabled_PreventsOpening()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, popover) = Create();
            using (host)
            {
                popover.Disabled = true;
                popover.IsOpen = true;
                host.Pump();
                Assert.Null(popover.Handle);
                Assert.Empty(host.OverlayContents);
            }
        });
    }

    [Fact]
    public void Escape_ClosesPopover_AndSyncsIsOpen()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, popover) = Create();
            using (host)
            {
                popover.IsOpen = true;
                host.Pump();
                host.RaiseEscape();
                host.Pump();

                Assert.Null(popover.Handle);
                Assert.False(popover.IsOpen);
            }
        });
    }

    [Fact]
    public void ClickTrigger_TogglesOpenAndClose()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, popover) = Create();
            using (host)
            {
                popover.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonUpEvent });
                host.Pump();
                Assert.NotNull(popover.Handle);

                popover.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonUpEvent });
                host.Pump();
                Assert.Null(popover.Handle);
            }
        });
    }

    [Fact]
    public void Unloaded_ClosesOverlay()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, popover) = Create();
            using (host)
            {
                popover.IsOpen = true;
                host.Pump();
                host.Root.Children.Remove(popover);
                host.Pump();

                Assert.Null(popover.Handle);
                Assert.Empty(host.OverlayContents);
            }
        });
    }
}
