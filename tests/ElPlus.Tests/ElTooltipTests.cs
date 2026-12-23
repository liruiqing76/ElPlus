using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Shapes;

namespace ElPlus.Tests;

public class ElTooltipTests
{
    private static (OverlayTestHost Host, ElTooltip Tooltip) Create(double left = 100, double top = 100)
    {
        var host = new OverlayTestHost();
        var tooltip = new ElTooltip
        {
            Tip = "提示内容",
            Content = new Button { Content = "悬停我" },
            ShowAfter = 0,
            HideAfter = 0,
        };
        Canvas.SetLeft(tooltip, left);
        Canvas.SetTop(tooltip, top);
        host.Root.Children.Add(tooltip);
        host.Pump();
        return (host, tooltip);
    }

    [Fact]
    public void DefaultStyle_AppliesTemplate()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, tooltip) = Create();
            using (host)
            {
                Assert.NotNull(tooltip.Template);
                Assert.NotNull(OverlayTestUtil.FindByName<ContentPresenter>(tooltip, "PART_Content"));
            }
        });
    }

    [Fact]
    public void IsOpen_Controlled_ShowsOverlay_AndSyncsFalseOnClose()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, tooltip) = Create();
            using (host)
            {
                tooltip.IsOpen = true;
                host.Pump();

                Assert.Single(host.OverlayContents);
                Assert.NotNull(tooltip.Handle);
                Assert.True(tooltip.Handle!.IsOpen);

                tooltip.IsOpen = false;
                host.Pump();
                Assert.Null(tooltip.Handle);
                Assert.Empty(host.OverlayContents);
            }
        });
    }

    [Fact]
    public void Tip_String_IsRenderedInsideSurface()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, tooltip) = Create();
            using (host)
            {
                tooltip.IsOpen = true;
                host.Pump();

                var surface = host.OverlayContents.Single();
                var text = OverlayTestUtil.Descendants<TextBlock>(surface).FirstOrDefault();
                Assert.NotNull(text);
                Assert.Equal("提示内容", text!.Text);
            }
        });
    }

    [Fact]
    public void Tip_UIElement_IsUsedAsSurfaceContent()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, tooltip) = Create();
            using (host)
            {
                var badge = new Border { Width = 40, Height = 20 };
                tooltip.Tip = badge;
                tooltip.IsOpen = true;
                host.Pump();

                var surface = Assert.IsType<ContentControl>(host.OverlayContents.Single());
                Assert.Same(badge, surface.Content);
            }
        });
    }

    [Fact]
    public void TipChange_WhileOpen_UpdatesSurfaceContent()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, tooltip) = Create();
            using (host)
            {
                tooltip.IsOpen = true;
                host.Pump();
                tooltip.Tip = "新提示";
                host.Pump();

                var surface = host.OverlayContents.Single();
                Assert.Equal("新提示", Assert.IsType<ContentControl>(surface).Content);
            }
        });
    }

    [Fact]
    public void Placement_FlipNearBottomEdge_UpdatesResolvedPlacement()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var host = new OverlayTestHost();
            using (host)
            {
                var tooltip = new ElTooltip
                {
                    Tip = "底部提示",
                    Content = new Button { Content = "底部" },
                    Placement = OverlayPlacement.Bottom,
                    IsOpen = true,
                };
                Canvas.SetLeft(tooltip, 350);
                Canvas.SetTop(tooltip, 540);
                host.Root.Children.Add(tooltip);
                host.Pump();

                Assert.NotNull(tooltip.Handle);
                Assert.Equal(OverlayPlacement.Top, tooltip.Handle!.ResolvedPlacement);
                var surface = host.OverlayContents.Single();
                Assert.Equal(OverlayPlacement.Top, OverlayManager.GetResolvedPlacement(surface));
            }
        });
    }

    [Fact]
    public void ShowArrow_False_CollapsesArrowPart()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, tooltip) = Create();
            using (host)
            {
                tooltip.ShowArrow = false;
                tooltip.IsOpen = true;
                host.Pump();

                var surface = host.OverlayContents.Single();
                var arrow = OverlayTestUtil.FindByName<Path>(surface, "PART_Arrow");
                Assert.NotNull(arrow);
                Assert.Equal(Visibility.Collapsed, arrow!.Visibility);
            }
        });
    }

    [Fact]
    public void ShowArrow_True_ShowsArrowPart()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, tooltip) = Create();
            using (host)
            {
                tooltip.IsOpen = true;
                host.Pump();

                var surface = host.OverlayContents.Single();
                var arrow = OverlayTestUtil.FindByName<Path>(surface, "PART_Arrow");
                Assert.NotNull(arrow);
                Assert.Equal(Visibility.Visible, arrow!.Visibility);
            }
        });
    }

    [Fact]
    public void Disabled_PreventsOpening()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, tooltip) = Create();
            using (host)
            {
                tooltip.Disabled = true;
                tooltip.IsOpen = true;
                host.Pump();

                Assert.Null(tooltip.Handle);
                Assert.Empty(host.OverlayContents);
            }
        });
    }

    [Fact]
    public void Disabled_WhileOpen_ClosesOverlay()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, tooltip) = Create();
            using (host)
            {
                tooltip.IsOpen = true;
                host.Pump();
                Assert.NotNull(tooltip.Handle);

                tooltip.Disabled = true;
                host.Pump();
                Assert.Null(tooltip.Handle);
                Assert.False(tooltip.IsOpen);
            }
        });
    }

    [Fact]
    public void HoverTrigger_OpensAndClosesImmediately_WhenDelaysAreZero()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, tooltip) = Create();
            using (host)
            {
                tooltip.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = UIElement.MouseEnterEvent });
                host.Pump();
                Assert.NotNull(tooltip.Handle);

                tooltip.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = UIElement.MouseLeaveEvent });
                host.Pump();
                Assert.Null(tooltip.Handle);
            }
        });
    }

    [Fact]
    public void ClickTrigger_TogglesOpenAndClose()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, tooltip) = Create();
            using (host)
            {
                tooltip.Trigger = ElOverlayTrigger.Click;
                tooltip.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonUpEvent });
                host.Pump();
                Assert.NotNull(tooltip.Handle);

                tooltip.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonUpEvent });
                host.Pump();
                Assert.Null(tooltip.Handle);
            }
        });
    }

    [Fact]
    public void FocusTrigger_OpensOnFocus_AndClosesOnBlur()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, tooltip) = Create();
            using (host)
            {
                tooltip.Trigger = ElOverlayTrigger.Focus;
                tooltip.RaiseEvent(new KeyboardFocusChangedEventArgs(Keyboard.PrimaryDevice, 0, null, tooltip)
                {
                    RoutedEvent = Keyboard.GotKeyboardFocusEvent,
                });
                host.Pump();
                Assert.NotNull(tooltip.Handle);

                tooltip.RaiseEvent(new KeyboardFocusChangedEventArgs(Keyboard.PrimaryDevice, 0, tooltip, null)
                {
                    RoutedEvent = Keyboard.LostKeyboardFocusEvent,
                });
                host.Pump();
                Assert.Null(tooltip.Handle);
            }
        });
    }

    [Fact]
    public void Escape_ClosesTooltip_AndSyncsIsOpen()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, tooltip) = Create();
            using (host)
            {
                tooltip.IsOpen = true;
                host.Pump();
                host.RaiseEscape();
                host.Pump();

                Assert.Null(tooltip.Handle);
                Assert.False(tooltip.IsOpen);
            }
        });
    }

    [Fact]
    public void Unloaded_ClosesOverlay()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, tooltip) = Create();
            using (host)
            {
                tooltip.IsOpen = true;
                host.Pump();
                Assert.NotNull(tooltip.Handle);

                host.Root.Children.Remove(tooltip);
                host.Pump();
                Assert.Null(tooltip.Handle);
                Assert.Empty(host.OverlayContents);
            }
        });
    }
}
