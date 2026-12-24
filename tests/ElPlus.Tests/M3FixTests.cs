using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using ElPlus.Icons;

namespace ElPlus.Tests;

/// <summary>对齐修复计划 M-05 / M-06 / M-07 / M-08 的行为测试。</summary>
public class M3FixTests
{
    private static void RaiseWheel(UIElement target)
    {
        target.RaiseEvent(new MouseWheelEventArgs(Mouse.PrimaryDevice, 0, -120)
        {
            RoutedEvent = UIElement.PreviewMouseWheelEvent,
        });
    }

    private static (ElTooltip Tooltip, OverlayTestHost Host) CreateTooltip(Action<ElTooltip>? configure = null)
    {
        var host = new OverlayTestHost();
        var tooltip = new ElTooltip
        {
            Tip = "提示内容",
            Content = new Button { Content = "悬停我" },
            ShowAfter = 0,
            HideAfter = 0,
        };
        configure?.Invoke(tooltip);
        Canvas.SetLeft(tooltip, 100);
        Canvas.SetTop(tooltip, 100);
        host.Root.Children.Add(tooltip);
        host.Pump();
        return (tooltip, host);
    }

    private static (ElPopover Popover, OverlayTestHost Host) CreatePopover(Action<ElPopover>? configure = null)
    {
        var host = new OverlayTestHost();
        var popover = new ElPopover
        {
            Title = "标题",
            Body = "正文内容",
            Content = new Button { Content = "点我" },
        };
        configure?.Invoke(popover);
        Canvas.SetLeft(popover, 100);
        Canvas.SetTop(popover, 250);
        host.Root.Children.Add(popover);
        host.Pump();
        return (popover, host);
    }

    private static (ElDropdown Dropdown, OverlayTestHost Host) CreateDropdown(Action<ElDropdown>? configure = null)
    {
        var host = new OverlayTestHost();
        var dropdown = new ElDropdown
        {
            ItemsSource = new List<ElDropdownItem>
            {
                new() { Text = "新建", Command = "create" },
                new() { Text = "编辑", Command = "edit", Divided = true },
                new() { Text = "删除", Command = "delete", Disabled = true },
            },
            Content = new Button { Content = "更多操作" },
        };
        configure?.Invoke(dropdown);
        Canvas.SetLeft(dropdown, 100);
        Canvas.SetTop(dropdown, 100);
        host.Root.Children.Add(dropdown);
        host.Pump();
        return (dropdown, host);
    }

    private static (ElDialog Dialog, OverlayTestHost Host, Border Body) CreateDialog(Action<ElDialog>? configure = null)
    {
        var host = new OverlayTestHost();
        var body = new Border { Width = 120, Height = 40 };
        var dialog = new ElDialog
        {
            Title = "对话框",
            Content = body,
        };
        configure?.Invoke(dialog);
        host.Root.Children.Add(dialog);
        host.Pump();
        return (dialog, host, body);
    }

    private static (ElDrawer Drawer, OverlayTestHost Host, Border Body) CreateDrawer(Action<ElDrawer>? configure = null)
    {
        var host = new OverlayTestHost();
        var body = new Border { Width = 120, Height = 40 };
        var drawer = new ElDrawer
        {
            Title = "抽屉",
            Content = body,
        };
        configure?.Invoke(drawer);
        host.Root.Children.Add(drawer);
        host.Pump();
        return (drawer, host, body);
    }

    // ── M-05 Tooltip / Popover / Dropdown ─────────────────────────────────────

    [Fact]
    public void Tooltip_Placement_Offset_ShowArrow_ChangeWhileOpen_RefreshOverlay()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (tooltip, host) = CreateTooltip();
            using (host)
            {
                tooltip.IsOpen = true;
                host.Pump();
                var surface = host.OverlayContents.Single();
                var anchor = host.BoundsInRoot(tooltip);

                tooltip.Placement = OverlayPlacement.Right;
                host.Pump();
                Assert.Equal(OverlayPlacement.Right, tooltip.Handle!.Options.Placement);
                var bounds = host.BoundsInRoot(host.OverlayContents.Single());
                Assert.True(bounds.Left >= anchor.Right + 9, $"改为右侧后浮层应在目标右侧，实际 Left={bounds.Left}，anchor.Right={anchor.Right}");
                Assert.Equal(OverlayPlacement.Right, tooltip.Handle.ResolvedPlacement);

                tooltip.Offset = 30;
                host.Pump();
                Assert.Equal(30, tooltip.Handle.Options.Offset, 1);
                anchor = host.BoundsInRoot(tooltip);
                bounds = host.BoundsInRoot(host.OverlayContents.Single());
                Assert.Equal(anchor.Right + 30, bounds.Left, 1);

                var arrow = OverlayTestUtil.FindByName<System.Windows.Shapes.Path>(host.OverlayContents.Single(), "PART_Arrow")!;
                tooltip.ShowArrow = false;
                host.Pump();
                Assert.False(tooltip.Handle.Options.ShowArrow);
                Assert.Equal(Visibility.Collapsed, arrow.Visibility);

                tooltip.ShowArrow = true;
                host.Pump();
                Assert.True(tooltip.Handle.Options.ShowArrow);
                Assert.Equal(Visibility.Visible, arrow.Visibility);
            }
        });
    }

    [Fact]
    public void Popover_Placement_Offset_ShowArrow_ChangeWhileOpen_RefreshOverlay()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (popover, host) = CreatePopover();
            using (host)
            {
                popover.IsOpen = true;
                host.Pump();
                Assert.NotNull(popover.Handle);

                popover.Placement = OverlayPlacement.Top;
                popover.Offset = 25;
                popover.ShowArrow = false;
                host.Pump();

                Assert.Equal(OverlayPlacement.Top, popover.Handle!.Options.Placement);
                Assert.Equal(25, popover.Handle.Options.Offset, 1);
                Assert.False(popover.Handle.Options.ShowArrow);

                var anchor = host.BoundsInRoot(popover);
                var bounds = host.BoundsInRoot(host.OverlayContents.Single());
                Assert.Equal(anchor.Top - 25, bounds.Bottom, 1);
                var arrow = OverlayTestUtil.FindByName<System.Windows.Shapes.Path>(host.OverlayContents.Single(), "PART_Arrow")!;
                Assert.Equal(Visibility.Collapsed, arrow.Visibility);
            }
        });
    }

    [Fact]
    public void Dropdown_Placement_PopperOffset_ChangeWhileOpen_RefreshOverlay()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (dropdown, host) = CreateDropdown();
            using (host)
            {
                dropdown.IsOpen = true;
                host.Pump();
                Assert.NotNull(dropdown.Handle);

                dropdown.Placement = OverlayPlacement.RightStart;
                dropdown.PopperOffset = 30;
                host.Pump();

                Assert.Equal(OverlayPlacement.RightStart, dropdown.Handle!.Options.Placement);
                Assert.Equal(30, dropdown.Handle.Options.Offset, 1);

                var anchor = host.BoundsInRoot(dropdown);
                var bounds = host.BoundsInRoot(host.OverlayContents.Single());
                Assert.Equal(anchor.Right + 30, bounds.Left, 1);
            }
        });
    }

    // ── M-06 Dialog / Drawer ──────────────────────────────────────────────────

    [Fact]
    public void Dialog_DestroyOnClose_ClearsContent_AndRebuildsOnReopen()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (dialog, host, body) = CreateDialog(d => d.DestroyOnClose = true);
            using (host)
            {
                dialog.IsOpen = true;
                host.Pump();
                var first = host.OverlayContents.Single();
                Assert.Same(body, OverlayTestUtil.FindByName<ContentPresenter>(first, "PART_Content")!.Content);

                dialog.IsOpen = false;
                host.Pump();
                Assert.Empty(host.OverlayContents);
                Assert.Null(first.DataContext);

                dialog.IsOpen = true;
                host.Pump();
                var second = host.OverlayContents.Single();
                Assert.NotSame(first, second);
                Assert.Same(body, OverlayTestUtil.FindByName<ContentPresenter>(second, "PART_Content")!.Content);
            }
        });
    }

    [Fact]
    public void Drawer_DestroyOnClose_ClearsContent_AndRebuildsOnReopen()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (drawer, host, body) = CreateDrawer(d => d.DestroyOnClose = true);
            using (host)
            {
                drawer.IsOpen = true;
                host.Pump();
                var first = host.OverlayContents.Single();
                Assert.Same(body, OverlayTestUtil.FindByName<ContentPresenter>(first, "PART_Content")!.Content);

                drawer.IsOpen = false;
                host.Pump();
                Assert.Empty(host.OverlayContents);
                Assert.Null(first.DataContext);

                drawer.IsOpen = true;
                host.Pump();
                var second = host.OverlayContents.Single();
                Assert.NotSame(first, second);
                Assert.Same(body, OverlayTestUtil.FindByName<ContentPresenter>(second, "PART_Content")!.Content);
            }
        });
    }

    [Fact]
    public void Drawer_AppendToBody_NonModal_ClickOutside_Closes()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (drawer, host, _) = CreateDrawer(d =>
            {
                d.AppendToBody = true;
                d.Modal = false;
            });
            using (host)
            {
                drawer.IsOpen = true;
                host.Pump();
                Assert.NotNull(drawer.Handle);
                Assert.Empty(host.MaskCanvas.Children);

                OverlayTestUtil.RaiseMouseDown(host.Target);
                host.Pump();

                Assert.False(drawer.IsOpen);
                Assert.Null(drawer.Handle);
                Assert.Empty(host.OverlayContents);
            }
        });
    }

    [Fact]
    public void Dialog_TopAlignCenter_Fullscreen_ChangeWhileOpen_Repositions()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (dialog, host, _) = CreateDialog();
            using (host)
            {
                dialog.IsOpen = true;
                host.Pump();
                Assert.Equal(host.Root.ActualHeight * 0.15, host.BoundsInRoot(host.OverlayContents.Single()).Y, 1);

                dialog.Top = 40;
                host.Pump();
                Assert.Equal(40, host.BoundsInRoot(host.OverlayContents.Single()).Y, 1);

                dialog.AlignCenter = true;
                host.Pump();
                var centered = host.BoundsInRoot(host.OverlayContents.Single());
                Assert.Equal(host.Root.ActualHeight / 2, centered.Y + centered.Height / 2, 1);

                dialog.AlignCenter = false;
                dialog.Fullscreen = true;
                host.Pump();
                var surface = host.OverlayContents.Single();
                var full = host.BoundsInRoot(surface);
                Assert.Equal(host.Root.ActualWidth, surface.Width, 1);
                Assert.Equal(host.Root.ActualHeight, surface.Height, 1);
                Assert.Equal(0, full.X, 1);
                Assert.Equal(0, full.Y, 1);
            }
        });
    }

    [Fact]
    public void Dialog_CloseOptions_ChangeWhileOpen_UpdateOverlay()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (dialog, host, _) = CreateDialog();
            using (host)
            {
                dialog.IsOpen = true;
                host.Pump();

                dialog.CloseOnClickModal = false;
                dialog.CloseOnPressEscape = false;
                host.Pump();
                Assert.False(dialog.Handle!.Options.DismissOnClickOutside);
                Assert.False(dialog.Handle.Options.DismissOnEscape);

                var mask = Assert.IsType<System.Windows.Shapes.Rectangle>(host.MaskCanvas.Children[0]);
                OverlayTestUtil.RaiseMouseDown(mask);
                host.Pump();
                Assert.True(dialog.IsOpen);

                host.RaiseEscape();
                host.Pump();
                Assert.True(dialog.IsOpen);

                dialog.CloseOnClickModal = true;
                dialog.CloseOnPressEscape = true;
                host.Pump();
                Assert.True(dialog.Handle.Options.DismissOnClickOutside);
                Assert.True(dialog.Handle.Options.DismissOnEscape);

                mask = Assert.IsType<System.Windows.Shapes.Rectangle>(host.MaskCanvas.Children[0]);
                OverlayTestUtil.RaiseMouseDown(mask);
                host.Pump();
                Assert.False(dialog.IsOpen);
                Assert.Empty(host.OverlayContents);
            }
        });
    }

    [Fact]
    public void Dialog_ModalChange_WhileOpen_SwitchesMask()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (dialog, host, _) = CreateDialog();
            using (host)
            {
                var closed = 0;
                dialog.Closed += (_, _) => closed++;
                dialog.IsOpen = true;
                host.Pump();
                Assert.Single(host.MaskCanvas.Children);

                dialog.Modal = false;
                host.Pump();
                Assert.NotNull(dialog.Handle);
                Assert.Single(host.OverlayContents);
                Assert.Empty(host.MaskCanvas.Children);

                dialog.Modal = true;
                host.Pump();
                Assert.NotNull(dialog.Handle);
                Assert.Single(host.OverlayContents);
                Assert.Single(host.MaskCanvas.Children);
                Assert.Equal(0, closed);
            }
        });
    }

    // ── M-07 MessageBox ──────────────────────────────────────────────────────

    [Fact]
    public void MessageBox_AlignCenter_CentersVertically()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            _ = ElMessageBox.ConfirmAsync("正文", "标题", new ElMessageBoxOptions
            {
                Owner = host.Window,
                AlignCenter = true,
            });
            host.Pump();

            var surface = host.OverlayContents.Single();
            var bounds = host.BoundsInRoot(surface);
            Assert.Equal(host.Root.ActualHeight / 2, bounds.Y + bounds.Height / 2, 1);
            Assert.Equal(TextAlignment.Center, OverlayTestUtil.FindByName<TextBlock>(surface, "PART_Title")!.TextAlignment);
            OverlayTestUtil.Click(OverlayTestUtil.FindByName<ButtonBase>(surface, "PART_Cancel")!);
            host.Pump();
        });
    }

    [Fact]
    public void MessageBox_Alert_CloseButton_ReturnsFalse()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var task = ElMessageBox.AlertAsync("正文", "标题", new ElMessageBoxOptions { Owner = host.Window });
            host.Pump();

            var close = OverlayTestUtil.FindByName<ButtonBase>(host.OverlayContents.Single(), "PART_Close")!;
            OverlayTestUtil.Click(close);
            host.Pump();

            Assert.True(task.IsCompletedSuccessfully);
            Assert.False(task.Result);
            Assert.Empty(host.OverlayContents);
        });
    }

    [Fact]
    public void MessageBox_InvalidInputPattern_TreatedAsValidationFailure()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var task = ElMessageBox.PromptAsync("名称", "重命名", new ElMessageBoxOptions
            {
                Owner = host.Window,
                InputPattern = "[",
                InputErrorMessage = "格式不合法",
            });
            host.Pump();

            var surface = host.OverlayContents.Single();
            var input = OverlayTestUtil.FindByName<ElInput>(surface, "PART_Input")!;
            input.Text = "abc";
            OverlayTestUtil.Click(OverlayTestUtil.FindByName<ButtonBase>(surface, "PART_Confirm")!);
            host.Pump();

            Assert.False(task.IsCompleted);
            Assert.Single(host.OverlayContents);
            var error = OverlayTestUtil.FindByName<TextBlock>(surface, "PART_InputError")!;
            Assert.Equal(Visibility.Visible, error.Visibility);
            Assert.Equal("格式不合法", error.Text);

            OverlayTestUtil.Click(OverlayTestUtil.FindByName<ButtonBase>(surface, "PART_Cancel")!);
            host.Pump();
            Assert.True(task.IsCompletedSuccessfully);
            Assert.Null(task.Result);
        });
    }

    // ── M-08 Loading ────────────────────────────────────────────────────────

    [Fact]
    public void Loading_Attached_LockScroll_OnlyLocksTargetScrollViewer()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var target = new Border { Width = 100, Height = 60 };
            var content = new StackPanel();
            content.Children.Add(target);
            content.Children.Add(new Border { Height = 400 });

            var scroll1 = new ScrollViewer { Width = 150, Height = 100, Content = content };
            Canvas.SetLeft(scroll1, 0);
            Canvas.SetTop(scroll1, 0);
            var scroll2 = new ScrollViewer
            {
                Width = 150,
                Height = 100,
                Content = new Border { Height = 400 },
            };
            Canvas.SetLeft(scroll2, 200);
            Canvas.SetTop(scroll2, 0);
            host.Root.Children.Add(scroll1);
            host.Root.Children.Add(scroll2);
            host.Pump();

            var seen1 = 0;
            var seen2 = 0;
            scroll1.PreviewMouseWheel += (_, _) => seen1++;
            scroll2.PreviewMouseWheel += (_, _) => seen2++;

            ElLoading.SetIsLoading(target, true);
            host.Pump();
            Assert.Single(host.OverlayContents);

            RaiseWheel(scroll1);
            Assert.Equal(0, seen1);
            RaiseWheel(scroll2);
            Assert.Equal(1, seen2);

            ElLoading.SetLockScroll(target, false);
            host.Pump();
            RaiseWheel(scroll1);
            Assert.Equal(1, seen1);

            ElLoading.SetIsLoading(target, false);
            host.Pump();
            Assert.Empty(host.OverlayContents);
        });
    }

    [Fact]
    public void Loading_Service_RepeatedShow_UpdatesExistingInstance()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var scroll = new ScrollViewer
            {
                Width = 200,
                Height = 100,
                Content = new Border { Width = 100, Height = 500 },
            };
            host.Root.Children.Add(scroll);
            host.Pump();
            var seen = 0;
            scroll.PreviewMouseWheel += (_, _) => seen++;

            var first = ElLoading.Show(host.Window, "一", new ElLoadingOptions
            {
                CustomClass = "c1",
                Spinner = ElIcons.Loading,
                LockScroll = true,
            });
            host.Pump();
            var surface = host.OverlayContents.Single();
            Assert.Equal("一", OverlayTestUtil.FindByName<TextBlock>(surface, "PART_Text")!.Text);
            Assert.Equal("c1", surface.Tag);
            Assert.Same(ElIcons.Loading, OverlayTestUtil.Descendants<ElIcon>(surface).First().Data);
            RaiseWheel(scroll);
            Assert.Equal(0, seen);

            var brush = new SolidColorBrush(Color.FromRgb(9, 8, 7));
            var second = ElLoading.Show(host.Window, "二", new ElLoadingOptions
            {
                CustomClass = "c2",
                Spinner = ElIcons.Close,
                LockScroll = false,
                Background = brush,
            });
            host.Pump();

            Assert.Same(first, second);
            Assert.True(first.IsOpen);
            Assert.Single(host.OverlayContents);
            var updated = host.OverlayContents.Single();
            Assert.Same(surface, updated);
            Assert.Equal("二", OverlayTestUtil.FindByName<TextBlock>(updated, "PART_Text")!.Text);
            Assert.Equal("c2", updated.Tag);
            Assert.Same(ElIcons.Close, OverlayTestUtil.Descendants<ElIcon>(updated).First().Data);
            var mask = Assert.IsType<System.Windows.Shapes.Rectangle>(host.MaskCanvas.Children[0]);
            Assert.Same(brush, mask.Fill);
            RaiseWheel(scroll);
            Assert.Equal(1, seen);

            first.Close();
            host.Pump();
            Assert.False(first.IsOpen);
            Assert.Empty(host.OverlayContents);
        });
    }
}
