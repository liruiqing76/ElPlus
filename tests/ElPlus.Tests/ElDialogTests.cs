using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace ElPlus.Tests;

public class ElDialogTests
{
    private static (OverlayTestHost Host, ElDialog Dialog, Border Body) Create()
    {
        var host = new OverlayTestHost();
        var body = new Border { Width = 120, Height = 40 };
        var dialog = new ElDialog
        {
            Title = "对话框标题",
            Content = body,
        };
        host.Root.Children.Add(dialog);
        host.Pump();
        return (host, dialog, body);
    }

    [Fact]
    public void DefaultStyle_HasNoInlineContentPresenter()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, dialog, _) = Create();
            using (host)
            {
                Assert.NotNull(dialog.Template);
                Assert.Null(OverlayTestUtil.FindByName<ContentPresenter>(dialog, "PART_Content"));
            }
        });
    }

    [Fact]
    public void IsOpen_ShowsModalOverlay_WithTitleAndContent()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, dialog, body) = Create();
            using (host)
            {
                dialog.IsOpen = true;
                host.Pump();

                var surface = host.OverlayContents.Single();
                Assert.Single(host.MaskCanvas.Children);
                var title = OverlayTestUtil.FindByName<TextBlock>(surface, "PART_Title");
                Assert.Equal("对话框标题", title!.Text);
                Assert.Equal(Visibility.Visible, title.Visibility);
                var presenter = OverlayTestUtil.FindByName<ContentPresenter>(surface, "PART_Content");
                Assert.Same(body, presenter!.Content);
                Assert.NotNull(dialog.Handle);
            }
        });
    }

    [Fact]
    public void CloseAsync_WithoutGuard_ClosesOverlayAndSyncsIsOpen()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, dialog, _) = Create();
            using (host)
            {
                dialog.IsOpen = true;
                host.Pump();
                var task = dialog.CloseAsync();
                host.Pump();

                Assert.True(task.IsCompletedSuccessfully);
                Assert.True(task.Result);
                Assert.False(dialog.IsOpen);
                Assert.Null(dialog.Handle);
                Assert.Empty(host.OverlayContents);
            }
        });
    }

    [Fact]
    public void CloseAsync_BeforeCloseFalse_KeepsDialogOpen()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, dialog, _) = Create();
            using (host)
            {
                dialog.BeforeClose = () => Task.FromResult(false);
                dialog.IsOpen = true;
                host.Pump();
                var task = dialog.CloseAsync();
                host.Pump();

                Assert.True(task.IsCompletedSuccessfully);
                Assert.False(task.Result);
                Assert.True(dialog.IsOpen);
                Assert.NotNull(dialog.Handle);
            }
        });
    }

    [Fact]
    public void CloseAsync_BeforeCloseTrue_ClosesDialog()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, dialog, _) = Create();
            using (host)
            {
                var asked = 0;
                dialog.BeforeClose = () =>
                {
                    asked++;
                    return Task.FromResult(true);
                };
                dialog.IsOpen = true;
                host.Pump();
                var task = dialog.CloseAsync();
                host.Pump();

                Assert.Equal(1, asked);
                Assert.True(task.Result);
                Assert.False(dialog.IsOpen);
                Assert.Null(dialog.Handle);
            }
        });
    }

    [Fact]
    public void Escape_RespectsBeforeClose()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, dialog, _) = Create();
            using (host)
            {
                var allow = false;
                dialog.BeforeClose = () => Task.FromResult(allow);
                dialog.IsOpen = true;
                host.Pump();

                host.RaiseEscape();
                host.Pump();
                Assert.True(dialog.IsOpen);

                allow = true;
                host.RaiseEscape();
                host.Pump();
                Assert.False(dialog.IsOpen);
                Assert.False(dialog.IsOpen && dialog.Handle is not null);
            }
        });
    }

    [Fact]
    public void MaskClick_WithCloseOnClickModalTrue_ClosesDialog()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, dialog, _) = Create();
            using (host)
            {
                dialog.IsOpen = true;
                host.Pump();

                var mask = Assert.IsType<System.Windows.Shapes.Rectangle>(host.MaskCanvas.Children[0]);
                OverlayTestUtil.RaiseMouseDown(mask);
                host.Pump();

                Assert.False(dialog.IsOpen);
                Assert.Null(dialog.Handle);
            }
        });
    }

    [Fact]
    public void MaskClick_WithCloseOnClickModalFalse_KeepsDialogOpen()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, dialog, _) = Create();
            using (host)
            {
                dialog.CloseOnClickModal = false;
                dialog.IsOpen = true;
                host.Pump();

                var mask = Assert.IsType<System.Windows.Shapes.Rectangle>(host.MaskCanvas.Children[0]);
                OverlayTestUtil.RaiseMouseDown(mask);
                host.Pump();

                Assert.True(dialog.IsOpen);
                Assert.NotNull(dialog.Handle);
            }
        });
    }

    [Fact]
    public void Fullscreen_SurfaceFillsViewport()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, dialog, _) = Create();
            using (host)
            {
                dialog.Fullscreen = true;
                dialog.IsOpen = true;
                host.Pump();

                var surface = host.OverlayContents.Single();
                Assert.Equal(host.Root.ActualWidth, surface.Width, 1);
                Assert.Equal(host.Root.ActualHeight, surface.Height, 1);
                var bounds = host.BoundsInRoot(surface);
                Assert.Equal(0, bounds.X, 1);
                Assert.Equal(0, bounds.Y, 1);
                Assert.Equal(host.Root.ActualWidth, bounds.Width, 1);
                Assert.Equal(host.Root.ActualHeight, bounds.Height, 1);
            }
        });
    }

    [Fact]
    public void DialogWidth_AppliedToSurface()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, dialog, _) = Create();
            using (host)
            {
                dialog.DialogWidth = 360;
                dialog.IsOpen = true;
                host.Pump();

                var surface = host.OverlayContents.Single();
                Assert.Equal(360, surface.Width, 1);
            }
        });
    }

    [Fact]
    public void DefaultWidth_UsesComponentToken()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, dialog, _) = Create();
            using (host)
            {
                dialog.IsOpen = true;
                host.Pump();

                var surface = host.OverlayContents.Single();
                var expected = (double)Application.Current!.TryFindResource("ElDialogDefaultWidth")!;
                Assert.Equal(expected, surface.Width, 1);
            }
        });
    }

    [Fact]
    public void ShowClose_False_CollapsesCloseButton()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, dialog, _) = Create();
            using (host)
            {
                dialog.ShowClose = false;
                dialog.IsOpen = true;
                host.Pump();

                var surface = host.OverlayContents.Single();
                var close = OverlayTestUtil.FindByName<ButtonBase>(surface, "PART_Close");
                Assert.Equal(Visibility.Collapsed, close!.Visibility);
            }
        });
    }

    [Fact]
    public void EmptyTitle_CollapsesTitleText()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, dialog, _) = Create();
            using (host)
            {
                dialog.Title = string.Empty;
                dialog.IsOpen = true;
                host.Pump();

                var surface = host.OverlayContents.Single();
                var title = OverlayTestUtil.FindByName<TextBlock>(surface, "PART_Title");
                Assert.Equal(Visibility.Collapsed, title!.Visibility);
            }
        });
    }

    [Fact]
    public void OpenedAndClosedEvents_Fire()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, dialog, _) = Create();
            using (host)
            {
                var opened = 0;
                var closed = 0;
                dialog.Opened += (_, _) => opened++;
                dialog.Closed += (_, _) => closed++;
                dialog.IsOpen = true;
                host.Pump();
                Wpf.DoEvents();

                Assert.Equal(1, opened);
                dialog.IsOpen = false;
                host.Pump();
                Assert.Equal(1, closed);
            }
        });
    }

    [Fact]
    public void IsOpenSetFalse_Externally_ClosesOverlay()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, dialog, _) = Create();
            using (host)
            {
                dialog.IsOpen = true;
                host.Pump();
                dialog.IsOpen = false;
                host.Pump();

                Assert.Null(dialog.Handle);
                Assert.Empty(host.OverlayContents);
            }
        });
    }

    [Fact]
    public void CloseButtonClick_ClosesDialog()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, dialog, _) = Create();
            using (host)
            {
                dialog.IsOpen = true;
                host.Pump();
                var surface = host.OverlayContents.Single();
                var close = OverlayTestUtil.FindByName<ButtonBase>(surface, "PART_Close");
                OverlayTestUtil.Click(close!);
                host.Pump();

                Assert.False(dialog.IsOpen);
                Assert.Null(dialog.Handle);
            }
        });
    }

    [Fact]
    public void Unloaded_ClosesDialog()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, dialog, _) = Create();
            using (host)
            {
                dialog.IsOpen = true;
                host.Pump();
                host.Root.Children.Remove(dialog);
                host.Pump();

                Assert.Null(dialog.Handle);
                Assert.Empty(host.OverlayContents);
            }
        });
    }
}
