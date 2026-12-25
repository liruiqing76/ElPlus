using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using ElPlus.Icons;
using Path = System.Windows.Shapes.Path;

namespace ElPlus.Tests;

/// <summary>M3 对齐补缺（Tooltip / Popover / Dropdown / Dialog / Drawer / MessageBox / Message / Notification / Loading）的行为测试。</summary>
public class M3ParityTests
{
    private static Color ResourceColor(string key) =>
        Assert.IsType<SolidColorBrush>(Application.Current!.TryFindResource(key)).Color;

    private static double ResourceDouble(string key) =>
        Convert.ToDouble(Application.Current!.TryFindResource(key));

    private static void RaiseKeyDown(UIElement target, Key key)
    {
        var source = PresentationSource.FromVisual(target)
                     ?? throw new InvalidOperationException("目标没有 PresentationSource。");
        target.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, key)
        {
            RoutedEvent = Keyboard.KeyDownEvent,
        });
    }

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
        Canvas.SetTop(popover, 100);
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

    private static (ElDialog Dialog, OverlayTestHost Host) CreateDialog(Action<ElDialog>? configure = null)
    {
        var host = new OverlayTestHost();
        var dialog = new ElDialog
        {
            Title = "对话框",
            Content = new Border { Width = 120, Height = 40 },
        };
        configure?.Invoke(dialog);
        host.Root.Children.Add(dialog);
        host.Pump();
        return (dialog, host);
    }

    private static (ElDrawer Drawer, OverlayTestHost Host) CreateDrawer(Action<ElDrawer>? configure = null)
    {
        var host = new OverlayTestHost();
        var drawer = new ElDrawer
        {
            Title = "抽屉",
            Content = new Border { Width = 120, Height = 40 },
        };
        configure?.Invoke(drawer);
        host.Root.Children.Add(drawer);
        host.Pump();
        return (drawer, host);
    }

    private static ScrollViewer AddScrollViewer(OverlayTestHost host)
    {
        var scroll = new ScrollViewer
        {
            Width = 200,
            Height = 100,
            Content = new Border { Width = 100, Height = 500 },
        };
        host.Root.Children.Add(scroll);
        host.Pump();
        return scroll;
    }

    // ── Tooltip ──────────────────────────────────────────────────────────────

    [Fact]
    public void Tooltip_Effect_Light_ChangesSurfaceBackground()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (tooltip, host) = CreateTooltip(t => t.Effect = ElPopupEffect.Light);
            using (host)
            {
                tooltip.IsOpen = true;
                host.Pump();

                var surface = host.OverlayContents.Single();
                var border = OverlayTestUtil.FindByName<Border>(surface, "PART_Surface")!;
                Assert.Equal(ResourceColor("ElBrushBgOverlay"), Assert.IsType<SolidColorBrush>(border.Background).Color);
            }
        });
    }

    [Fact]
    public void Tooltip_DefaultEffect_IsDark()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (tooltip, host) = CreateTooltip();
            using (host)
            {
                Assert.Equal(ElPopupEffect.Dark, tooltip.Effect);
                tooltip.IsOpen = true;
                host.Pump();

                var border = OverlayTestUtil.FindByName<Border>(host.OverlayContents.Single(), "PART_Surface")!;
                Assert.Equal(ResourceColor("ElBrushTextPrimary"), Assert.IsType<SolidColorBrush>(border.Background).Color);
            }
        });
    }

    [Fact]
    public void Tooltip_Offset_IsAppliedToOverlayOptions()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (tooltip, host) = CreateTooltip(t => t.Offset = 24);
            using (host)
            {
                tooltip.IsOpen = true;
                host.Pump();

                Assert.NotNull(tooltip.Handle);
                Assert.Equal(24, tooltip.Handle!.Options.Offset, 1);
            }
        });
    }

    [Fact]
    public void Tooltip_Enterable_False_DisablesSurfaceHitTest()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (tooltip, host) = CreateTooltip(t => t.Enterable = false);
            using (host)
            {
                tooltip.IsOpen = true;
                host.Pump();

                var surface = Assert.IsType<ContentControl>(host.OverlayContents.Single());
                Assert.False(surface.IsHitTestVisible);
            }
        });
    }

    [Fact]
    public void Tooltip_RawContent_UsesRegularFontSize()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (tooltip, host) = CreateTooltip(t => t.RawContent = true);
            using (host)
            {
                tooltip.IsOpen = true;
                host.Pump();

                var presenter = OverlayTestUtil.FindByName<ContentPresenter>(host.OverlayContents.Single(), "PART_Content")!;
                Assert.Equal(ResourceDouble("ElFontSizeBase"), TextElement.GetFontSize(presenter), 1);
            }
        });
    }

    [Fact]
    public void Tooltip_TriggerKeys_CustomKey_TogglesOnKeyDown()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (tooltip, host) = CreateTooltip(t =>
            {
                t.Trigger = ElOverlayTrigger.Click;
                t.TriggerKeys = new List<Key> { Key.F };
            });
            using (host)
            {
                RaiseKeyDown(tooltip, Key.F);
                host.Pump();
                Assert.NotNull(tooltip.Handle);

                RaiseKeyDown(tooltip, Key.F);
                host.Pump();
                Assert.Null(tooltip.Handle);
            }
        });
    }

    // ── Popover ──────────────────────────────────────────────────────────────

    [Fact]
    public void Popover_Width_IsAppliedToSurface()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (popover, host) = CreatePopover(p => p.Width = 320);
            using (host)
            {
                popover.IsOpen = true;
                host.Pump();

                var surface = Assert.IsType<ContentControl>(host.OverlayContents.Single());
                Assert.Equal(320, surface.Width, 1);
            }
        });
    }

    [Fact]
    public void Popover_Effect_Dark_ChangesSurfaceBackground()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (popover, host) = CreatePopover(p => p.Effect = ElPopupEffect.Dark);
            using (host)
            {
                popover.IsOpen = true;
                host.Pump();

                var border = OverlayTestUtil.FindByName<Border>(host.OverlayContents.Single(), "PART_Surface")!;
                Assert.Equal(ResourceColor("ElBrushTextPrimary"), Assert.IsType<SolidColorBrush>(border.Background).Color);
            }
        });
    }

    [Fact]
    public void Popover_Offset_And_Enterable_AreApplied()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (popover, host) = CreatePopover(p =>
            {
                p.Offset = 18;
                p.Enterable = false;
            });
            using (host)
            {
                popover.IsOpen = true;
                host.Pump();

                Assert.Equal(18, popover.Handle!.Options.Offset, 1);
                Assert.False(Assert.IsType<ContentControl>(host.OverlayContents.Single()).IsHitTestVisible);
            }
        });
    }

    [Fact]
    public void Popover_ShowAfter_DelaysHoverOpen_AndHideAfter_Closes()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (popover, host) = CreatePopover(p =>
            {
                p.Trigger = ElOverlayTrigger.Hover;
                p.ShowAfter = 60;
                p.HideAfter = 0;
            });
            using (host)
            {
                popover.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = UIElement.MouseEnterEvent });
                host.Pump();
                Assert.Null(popover.Handle);

                OverlayTestUtil.PumpUntil(() => popover.Handle is not null, 2000);
                Assert.NotNull(popover.Handle);

                popover.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = UIElement.MouseLeaveEvent });
                host.Pump();
                Assert.Null(popover.Handle);
            }
        });
    }

    // ── Dropdown ─────────────────────────────────────────────────────────────

    [Fact]
    public void Dropdown_HideOnClick_False_KeepsMenuOpen()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (dropdown, host) = CreateDropdown(d => d.HideOnClick = false);
            using (host)
            {
                ElDropdownCommandEventArgs? received = null;
                dropdown.Command += (_, e) => received = e;
                dropdown.IsOpen = true;
                host.Pump();

                var surface = host.OverlayContents.Single();
                var listBox = Assert.IsType<ListBox>(Assert.IsType<Border>(surface).Child);
                var container = Assert.IsType<ListBoxItem>(listBox.ItemContainerGenerator.ContainerFromIndex(0));
                container.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
                {
                    RoutedEvent = UIElement.MouseUpEvent,
                });
                host.Pump();

                Assert.NotNull(received);
                Assert.True(dropdown.IsOpen);
                Assert.NotNull(dropdown.Handle);
            }
        });
    }

    [Fact]
    public void Dropdown_MaxHeight_IsAppliedToListBox()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (dropdown, host) = CreateDropdown(d => d.MaxHeight = 120);
            using (host)
            {
                dropdown.IsOpen = true;
                host.Pump();

                var listBox = Assert.IsType<ListBox>(Assert.IsType<Border>(host.OverlayContents.Single()).Child);
                Assert.Equal(120, listBox.MaxHeight, 1);
            }
        });
    }

    [Fact]
    public void Dropdown_PopperOffset_And_PopperClass_AreApplied()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (dropdown, host) = CreateDropdown(d =>
            {
                d.PopperOffset = 22;
                d.PopperClass = "x-popper";
            });
            using (host)
            {
                dropdown.IsOpen = true;
                host.Pump();

                var surface = Assert.IsType<Border>(host.OverlayContents.Single());
                Assert.Equal(22, dropdown.Handle!.Options.Offset, 1);
                Assert.Equal("x-popper", surface.Tag);
            }
        });
    }

    [Fact]
    public void Dropdown_SplitButton_ShowsButton_TogglesMenu_AndRaisesMainButtonClick()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (dropdown, host) = CreateDropdown(d => d.SplitButton = true);
            using (host)
            {
                var clicked = 0;
                dropdown.MainButtonClick += (_, _) => clicked++;
                dropdown.Trigger = ElOverlayTrigger.Click;

                var split = OverlayTestUtil.FindByName<ButtonBase>(dropdown, "PART_SplitButton");
                Assert.NotNull(split);
                Assert.Equal(Visibility.Visible, split!.Visibility);

                dropdown.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
                {
                    RoutedEvent = UIElement.PreviewMouseLeftButtonUpEvent,
                });
                host.Pump();
                Assert.Equal(1, clicked);

                OverlayTestUtil.Click(split);
                host.Pump();
                Assert.NotNull(dropdown.Handle);

                OverlayTestUtil.Click(split);
                host.Pump();
                Assert.Null(dropdown.Handle);
            }
        });
    }

    [Fact]
    public void Dropdown_ShowTimeout_DelaysHoverOpen()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (dropdown, host) = CreateDropdown(d =>
            {
                d.Trigger = ElOverlayTrigger.Hover;
                d.ShowTimeout = 60;
                d.HideTimeout = 0;
            });
            using (host)
            {
                dropdown.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = UIElement.MouseEnterEvent });
                host.Pump();
                Assert.Null(dropdown.Handle);

                OverlayTestUtil.PumpUntil(() => dropdown.Handle is not null, 2000);
                Assert.NotNull(dropdown.Handle);

                dropdown.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = UIElement.MouseLeaveEvent });
                host.Pump();
                Assert.Null(dropdown.Handle);
            }
        });
    }

    [Fact]
    public void Dropdown_Type_And_Size_FlowToSplitButton()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (dropdown, host) = CreateDropdown(d =>
            {
                d.SplitButton = true;
                d.Type = ElButtonType.Primary;
                d.Size = ElSize.Large;
            });
            using (host)
            {
                var split = OverlayTestUtil.FindByName<ElButton>(dropdown, "PART_SplitButton");
                Assert.NotNull(split);
                Assert.Equal(ElButtonType.Primary, split!.Type);
                Assert.Equal<ElSize?>(ElSize.Large, split.Size);
            }
        });
    }

    // ── Dialog ───────────────────────────────────────────────────────────────

    [Fact]
    public void Dialog_DefaultPlacement_IsTop15Percent_AndTopOverrides()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (dialog, host) = CreateDialog();
            using (host)
            {
                dialog.IsOpen = true;
                host.Pump();
                var surface = host.OverlayContents.Single();
                var bounds = host.BoundsInRoot(surface);
                Assert.Equal(host.Root.ActualHeight * 0.15, bounds.Y, 1);
                dialog.IsOpen = false;
                host.Pump();

                dialog.Top = 40;
                dialog.IsOpen = true;
                host.Pump();
                Assert.Equal(40, host.BoundsInRoot(host.OverlayContents.Single()).Y, 1);
            }
        });
    }

    [Fact]
    public void Dialog_AlignCenter_CentersVertically()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (dialog, host) = CreateDialog(d => d.AlignCenter = true);
            using (host)
            {
                dialog.IsOpen = true;
                host.Pump();

                var bounds = host.BoundsInRoot(host.OverlayContents.Single());
                Assert.Equal(host.Root.ActualHeight / 2, bounds.Y + bounds.Height / 2, 1);
            }
        });
    }

    [Fact]
    public void Dialog_DestroyOnClose_ControlsSurfaceReuse()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (dialog, host) = CreateDialog();
            using (host)
            {
                dialog.IsOpen = true;
                host.Pump();
                var first = host.OverlayContents.Single();
                dialog.IsOpen = false;
                host.Pump();
                dialog.IsOpen = true;
                host.Pump();
                Assert.Same(first, host.OverlayContents.Single());
                dialog.IsOpen = false;
                host.Pump();

                dialog.DestroyOnClose = true;
                dialog.IsOpen = true;
                host.Pump();
                Assert.NotSame(first, host.OverlayContents.Single());
            }
        });
    }

    [Fact]
    public void Dialog_OpenDelay_DelaysOpening_AndCloseDelay_DelaysClosing()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (dialog, host) = CreateDialog(d =>
            {
                d.OpenDelay = 300;
                d.CloseDelay = 300;
            });
            using (host)
            {
                dialog.IsOpen = true;
                host.Pump();
                Assert.Null(dialog.Handle);

                OverlayTestUtil.PumpUntil(() => dialog.Handle is not null, 2000);
                Assert.NotNull(dialog.Handle);

                dialog.IsOpen = false;
                host.Pump();
                Assert.NotNull(dialog.Handle);

                OverlayTestUtil.PumpUntil(() => dialog.Handle is null, 2000);
                Assert.Null(dialog.Handle);
                Assert.Empty(host.OverlayContents);
            }
        });
    }

    [Fact]
    public void Dialog_LockScroll_BlocksWheelOutsideSurface()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (dialog, host) = CreateDialog();
            using (host)
            {
                var scroll = AddScrollViewer(host);
                var seen = 0;
                scroll.PreviewMouseWheel += (_, _) => seen++;

                dialog.IsOpen = true;
                host.Pump();
                RaiseWheel(scroll);
                Assert.Equal(0, seen);

                dialog.IsOpen = false;
                host.Pump();
                dialog.LockScroll = false;
                dialog.IsOpen = true;
                host.Pump();
                RaiseWheel(scroll);
                Assert.Equal(1, seen);
            }
        });
    }

    [Fact]
    public void Dialog_ClassNames_Footer_And_Overflow_AreApplied()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (dialog, host) = CreateDialog(d =>
            {
                d.ModalClass = "modal-x";
                d.HeaderClass = "head-x";
                d.BodyClass = "body-x";
                d.FooterClass = "foot-x";
                d.Footer = "页脚内容";
                d.Overflow = true;
            });
            using (host)
            {
                dialog.IsOpen = true;
                host.Pump();

                var surface = host.OverlayContents.Single();
                Assert.Equal("modal-x", surface.Tag);
                Assert.Equal("head-x", OverlayTestUtil.FindByName<FrameworkElement>(surface, "PART_Header")!.Tag);
                Assert.Equal("body-x", OverlayTestUtil.FindByName<FrameworkElement>(surface, "PART_Content")!.Tag);
                var footer = OverlayTestUtil.FindByName<ContentPresenter>(surface, "PART_Footer")!;
                Assert.Equal("foot-x", footer.Tag);
                Assert.Equal(Visibility.Visible, footer.Visibility);
                Assert.Equal("页脚内容", footer.Content);

                var scroll = OverlayTestUtil.FindByName<ScrollViewer>(surface, "PART_BodyScroll")!;
                Assert.Equal(ScrollBarVisibility.Auto, scroll.VerticalScrollBarVisibility);
            }
        });
    }

    // ── Drawer ───────────────────────────────────────────────────────────────

    [Fact]
    public void Drawer_WithHeader_False_HidesHeader()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (drawer, host) = CreateDrawer(d => d.WithHeader = false);
            using (host)
            {
                drawer.IsOpen = true;
                host.Pump();

                var header = OverlayTestUtil.FindByName<FrameworkElement>(host.OverlayContents.Single(), "PART_Header")!;
                Assert.Equal(Visibility.Collapsed, header.Visibility);
            }
        });
    }

    [Fact]
    public void Drawer_Footer_And_ClassNames_AreApplied()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (drawer, host) = CreateDrawer(d =>
            {
                d.ModalClass = "dm";
                d.HeaderClass = "dh";
                d.BodyClass = "db";
                d.FooterClass = "df";
                d.Footer = "抽屉页脚";
            });
            using (host)
            {
                drawer.IsOpen = true;
                host.Pump();

                var surface = host.OverlayContents.Single();
                Assert.Equal("dm", surface.Tag);
                Assert.Equal("dh", OverlayTestUtil.FindByName<FrameworkElement>(surface, "PART_Header")!.Tag);
                Assert.Equal("db", OverlayTestUtil.FindByName<FrameworkElement>(surface, "PART_Content")!.Tag);
                var footer = OverlayTestUtil.FindByName<ContentPresenter>(surface, "PART_Footer")!;
                Assert.Equal("df", footer.Tag);
                Assert.Equal(Visibility.Visible, footer.Visibility);
                Assert.Equal("抽屉页脚", footer.Content);
            }
        });
    }

    [Fact]
    public void Drawer_DestroyOnClose_ControlsSurfaceReuse()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (drawer, host) = CreateDrawer();
            using (host)
            {
                drawer.IsOpen = true;
                host.Pump();
                var first = host.OverlayContents.Single();
                drawer.IsOpen = false;
                host.Pump();
                drawer.IsOpen = true;
                host.Pump();
                Assert.Same(first, host.OverlayContents.Single());
                drawer.IsOpen = false;
                host.Pump();

                drawer.DestroyOnClose = true;
                drawer.IsOpen = true;
                host.Pump();
                Assert.NotSame(first, host.OverlayContents.Single());
            }
        });
    }

    [Fact]
    public void Drawer_AppendToBody_OpensAtViewportEdge()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (drawer, host) = CreateDrawer(d =>
            {
                d.AppendToBody = true;
                d.Size = 300;
            });
            using (host)
            {
                drawer.IsOpen = true;
                host.Pump();

                Assert.NotNull(drawer.Handle);
                var bounds = host.BoundsInRoot(host.OverlayContents.Single());
                Assert.Equal(500, bounds.X, 1);
                Assert.Equal(300, bounds.Width, 1);
            }
        });
    }

    [Fact]
    public void Drawer_OpenDelay_And_CloseDelay_AreRespected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (drawer, host) = CreateDrawer(d =>
            {
                d.OpenDelay = 300;
                d.CloseDelay = 300;
            });
            using (host)
            {
                drawer.IsOpen = true;
                host.Pump();
                Assert.Null(drawer.Handle);

                OverlayTestUtil.PumpUntil(() => drawer.Handle is not null, 2000);
                Assert.NotNull(drawer.Handle);

                drawer.IsOpen = false;
                host.Pump();
                Assert.NotNull(drawer.Handle);

                OverlayTestUtil.PumpUntil(() => drawer.Handle is null, 2000);
                Assert.Null(drawer.Handle);
            }
        });
    }

    [Fact]
    public void Drawer_Resizable_ShowsResizer_AndResizesByDirection()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (drawer, host) = CreateDrawer(d =>
            {
                d.Resizable = true;
                d.Size = 300;
            });
            using (host)
            {
                drawer.IsOpen = true;
                host.Pump();

                var resizer = OverlayTestUtil.FindByName<FrameworkElement>(host.OverlayContents.Single(), "PART_Resizer")!;
                Assert.Equal(Visibility.Visible, resizer.Visibility);

                drawer.ResizeBy(-50, 0);
                host.Pump();
                Assert.Equal(350, drawer.Size, 1);
                Assert.Equal(350, host.OverlayContents.Single().Width, 1);

                Assert.Equal(350, ElDrawer.ComputeResizeSize(ElDrawerDirection.Left, 300, 50, 0), 1);
                Assert.Equal(350, ElDrawer.ComputeResizeSize(ElDrawerDirection.Top, 300, 0, 50), 1);
                Assert.Equal(250, ElDrawer.ComputeResizeSize(ElDrawerDirection.Bottom, 300, 0, 50), 1);
            }
        });
    }

    [Fact]
    public void Drawer_LockScroll_BlocksWheelOutsideSurface()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (drawer, host) = CreateDrawer();
            using (host)
            {
                var scroll = AddScrollViewer(host);
                var seen = 0;
                scroll.PreviewMouseWheel += (_, _) => seen++;

                drawer.IsOpen = true;
                host.Pump();
                RaiseWheel(scroll);
                Assert.Equal(0, seen);

                drawer.IsOpen = false;
                host.Pump();
                drawer.LockScroll = false;
                drawer.IsOpen = true;
                host.Pump();
                RaiseWheel(scroll);
                Assert.Equal(1, seen);
            }
        });
    }

    // ── MessageBox ───────────────────────────────────────────────────────────

    [Fact]
    public void MessageBox_InputType_Password_And_TextArea_AreApplied()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            _ = ElMessageBox.PromptAsync("密码", "输入", new ElMessageBoxOptions
            {
                Owner = host.Window,
                InputType = ElInputType.Password,
            });
            host.Pump();

            var input = OverlayTestUtil.FindByName<ElInput>(host.OverlayContents.Single(), "PART_Input")!;
            Assert.Equal(ElInputType.Password, input.Type);
            OverlayTestUtil.Click(OverlayTestUtil.FindByName<ButtonBase>(host.OverlayContents.Single(), "PART_Cancel")!);
            host.Pump();

            _ = ElMessageBox.PromptAsync("备注", "输入", new ElMessageBoxOptions
            {
                Owner = host.Window,
                InputType = ElInputType.TextArea,
            });
            host.Pump();
            input = OverlayTestUtil.FindByName<ElInput>(host.OverlayContents.Single(), "PART_Input")!;
            Assert.Equal(ElInputType.TextArea, input.Type);
            OverlayTestUtil.Click(OverlayTestUtil.FindByName<ButtonBase>(host.OverlayContents.Single(), "PART_Cancel")!);
            host.Pump();
        });
    }

    [Fact]
    public void MessageBox_InputPattern_Invalid_ShowsError_AndKeepsOpen()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var task = ElMessageBox.PromptAsync("名称", "重命名", new ElMessageBoxOptions
            {
                Owner = host.Window,
                InputPattern = "^[a-z]+$",
                InputErrorMessage = "仅小写字母",
            });
            host.Pump();

            var surface = host.OverlayContents.Single();
            var input = OverlayTestUtil.FindByName<ElInput>(surface, "PART_Input")!;
            var error = OverlayTestUtil.FindByName<TextBlock>(surface, "PART_InputError")!;
            input.Text = "ABC";
            OverlayTestUtil.Click(OverlayTestUtil.FindByName<ButtonBase>(surface, "PART_Confirm")!);
            host.Pump();

            Assert.False(task.IsCompleted);
            Assert.Equal(Visibility.Visible, error.Visibility);
            Assert.Equal("仅小写字母", error.Text);
            Assert.Single(host.OverlayContents);

            input.Text = "abc";
            OverlayTestUtil.Click(OverlayTestUtil.FindByName<ButtonBase>(surface, "PART_Confirm")!);
            host.Pump();
            Assert.True(task.IsCompletedSuccessfully);
            Assert.Equal("abc", task.Result);
        });
    }

    [Fact]
    public void MessageBox_InputValidator_Failure_ShowsDefaultError()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var task = ElMessageBox.PromptAsync("名称", "重命名", new ElMessageBoxOptions
            {
                Owner = host.Window,
                InputValidator = value => value.Length >= 3,
            });
            host.Pump();

            var surface = host.OverlayContents.Single();
            var input = OverlayTestUtil.FindByName<ElInput>(surface, "PART_Input")!;
            input.Text = "ab";
            OverlayTestUtil.Click(OverlayTestUtil.FindByName<ButtonBase>(surface, "PART_Confirm")!);
            host.Pump();

            Assert.False(task.IsCompleted);
            var error = OverlayTestUtil.FindByName<TextBlock>(surface, "PART_InputError")!;
            Assert.Equal(Visibility.Visible, error.Visibility);
            Assert.False(string.IsNullOrEmpty(error.Text));

            input.Text = "abcd";
            OverlayTestUtil.Click(OverlayTestUtil.FindByName<ButtonBase>(surface, "PART_Confirm")!);
            host.Pump();
            Assert.Equal("abcd", task.Result);
        });
    }

    [Fact]
    public void MessageBox_DistinguishCancelAndClose_ReturnsDifferentResults()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var cancelTask = ElMessageBox.ConfirmWithResultAsync("确定吗？", "确认", new ElMessageBoxOptions
            {
                Owner = host.Window,
                DistinguishCancelAndClose = true,
            });
            host.Pump();
            OverlayTestUtil.Click(OverlayTestUtil.FindByName<ButtonBase>(host.OverlayContents.Single(), "PART_Cancel")!);
            host.Pump();
            Assert.Equal(ElMessageBoxResult.Cancel, cancelTask.Result);

            var closeTask = ElMessageBox.ConfirmWithResultAsync("确定吗？", "确认", new ElMessageBoxOptions
            {
                Owner = host.Window,
                DistinguishCancelAndClose = true,
            });
            host.Pump();
            OverlayTestUtil.Click(OverlayTestUtil.FindByName<ButtonBase>(host.OverlayContents.Single(), "PART_Close")!);
            host.Pump();
            Assert.Equal(ElMessageBoxResult.Close, closeTask.Result);

            var mergedTask = ElMessageBox.ConfirmWithResultAsync("确定吗？", "确认", new ElMessageBoxOptions
            {
                Owner = host.Window,
                DistinguishCancelAndClose = false,
            });
            host.Pump();
            OverlayTestUtil.Click(OverlayTestUtil.FindByName<ButtonBase>(host.OverlayContents.Single(), "PART_Close")!);
            host.Pump();
            Assert.Equal(ElMessageBoxResult.Cancel, mergedTask.Result);
        });
    }

    [Fact]
    public void MessageBox_PromptWithResult_ReturnsActionAndValue()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var task = ElMessageBox.PromptWithResultAsync("名称", "重命名", new ElMessageBoxOptions
            {
                Owner = host.Window,
                DistinguishCancelAndClose = true,
            });
            host.Pump();
            var surface = host.OverlayContents.Single();
            OverlayTestUtil.FindByName<ElInput>(surface, "PART_Input")!.Text = "新名称";
            OverlayTestUtil.Click(OverlayTestUtil.FindByName<ButtonBase>(surface, "PART_Confirm")!);
            host.Pump();

            Assert.True(task.IsCompletedSuccessfully);
            Assert.Equal(ElMessageBoxResult.Confirm, task.Result.Result);
            Assert.Equal("新名称", task.Result.Value);
        });
    }

    [Fact]
    public void MessageBox_Center_AlignsTitleMessageAndFooter()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            _ = ElMessageBox.ConfirmAsync("正文", "标题", new ElMessageBoxOptions
            {
                Owner = host.Window,
                Center = true,
            });
            host.Pump();

            var surface = host.OverlayContents.Single();
            Assert.Equal(TextAlignment.Center, OverlayTestUtil.FindByName<TextBlock>(surface, "PART_Title")!.TextAlignment);
            Assert.Equal(TextAlignment.Center, OverlayTestUtil.FindByName<TextBlock>(surface, "PART_Message")!.TextAlignment);
            Assert.Equal(HorizontalAlignment.Center, OverlayTestUtil.FindByName<FrameworkElement>(surface, "PART_Footer")!.HorizontalAlignment);
            OverlayTestUtil.Click(OverlayTestUtil.FindByName<ButtonBase>(surface, "PART_Cancel")!);
            host.Pump();

            _ = ElMessageBox.ConfirmAsync("正文", "标题", new ElMessageBoxOptions
            {
                Owner = host.Window,
                AlignCenter = true,
            });
            host.Pump();
            surface = host.OverlayContents.Single();
            Assert.Equal(TextAlignment.Center, OverlayTestUtil.FindByName<TextBlock>(surface, "PART_Title")!.TextAlignment);
            OverlayTestUtil.Click(OverlayTestUtil.FindByName<ButtonBase>(surface, "PART_Cancel")!);
            host.Pump();
        });
    }

    [Fact]
    public void MessageBox_CustomClass_And_CustomStyle_AreApplied()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var defaultStyle = Assert.IsType<Style>(Application.Current!.TryFindResource("ElMessageBoxSurface"));
            var customStyle = new Style(typeof(ContentControl), defaultStyle);
            _ = ElMessageBox.ConfirmAsync("正文", "标题", new ElMessageBoxOptions
            {
                Owner = host.Window,
                CustomClass = "mbx",
                CustomStyle = customStyle,
            });
            host.Pump();

            var surface = host.OverlayContents.Single();
            Assert.Equal("mbx", surface.Tag);
            Assert.Same(customStyle, surface.Style);
            OverlayTestUtil.Click(OverlayTestUtil.FindByName<ButtonBase>(surface, "PART_Cancel")!);
            host.Pump();
        });
    }

    [Fact]
    public void MessageBox_BeforeClose_RejectKeepsOpen_AllowCloses_AndCallbackFires()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var allow = false;
            var callbacks = new List<ElMessageBoxResult>();
            var task = ElMessageBox.ConfirmAsync("正文", "标题", new ElMessageBoxOptions
            {
                Owner = host.Window,
                BeforeClose = _ => Task.FromResult(allow),
                Callback = callbacks.Add,
            });
            host.Pump();

            var surface = host.OverlayContents.Single();
            OverlayTestUtil.Click(OverlayTestUtil.FindByName<ButtonBase>(surface, "PART_Confirm")!);
            host.Pump();
            Assert.False(task.IsCompleted);
            Assert.Empty(callbacks);
            Assert.Single(host.OverlayContents);

            allow = true;
            OverlayTestUtil.Click(OverlayTestUtil.FindByName<ButtonBase>(surface, "PART_Confirm")!);
            host.Pump();
            Assert.True(task.IsCompletedSuccessfully);
            Assert.True(task.Result);
            Assert.Equal(new[] { ElMessageBoxResult.Confirm }, callbacks);
            Assert.Empty(host.OverlayContents);
        });
    }

    [Fact]
    public void MessageBox_Draggable_StartsDragOnHeaderMouseDown()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            _ = ElMessageBox.AlertAsync("正文", "标题", new ElMessageBoxOptions
            {
                Owner = host.Window,
                Draggable = true,
            });
            host.Pump();

            var surface = host.OverlayContents.Single();
            var header = OverlayTestUtil.FindByName<FrameworkElement>(surface, "PART_Header")!;
            header.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
            {
                RoutedEvent = UIElement.MouseLeftButtonDownEvent,
            });
            host.Pump();
            Assert.IsType<TranslateTransform>(surface.RenderTransform);
            header.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
            {
                RoutedEvent = UIElement.MouseLeftButtonUpEvent,
            });
            host.Pump();

            OverlayTestUtil.Click(OverlayTestUtil.FindByName<ButtonBase>(surface, "PART_Confirm")!);
            host.Pump();
        });
    }

    // ── Message ──────────────────────────────────────────────────────────────

    [Fact]
    public void Message_Grouping_MergesSameTextAndType_WithCount()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var first = ElMessage.Show(new ElMessageOptions { Text = "重复", Type = ElMessageType.Info, Grouping = true, Duration = 0, Owner = host.Window });
            var second = ElMessage.Show(new ElMessageOptions { Text = "重复", Type = ElMessageType.Info, Grouping = true, Duration = 0, Owner = host.Window });
            host.Pump();

            var panel = Assert.IsType<StackPanel>(host.OverlayContents.Single());
            var item = Assert.Single(panel.Children.OfType<ContentControl>());
            var count = OverlayTestUtil.FindByName<TextBlock>(item, "PART_Count")!;
            Assert.Equal(Visibility.Visible, count.Visibility);
            Assert.Equal("×2", count.Text);

            first.Close();
            host.Pump();
            Assert.False(first.IsOpen);
            Assert.False(second.IsOpen);
            Assert.Empty(host.OverlayContents);
        });
    }

    [Fact]
    public void Message_Offset_AppliesTopOffset()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var handle = ElMessage.Show(new ElMessageOptions { Text = "偏移", Duration = 0, Offset = 40, Owner = host.Window });
            host.Pump();

            var item = Assert.IsType<ContentControl>(Assert.IsType<StackPanel>(host.OverlayContents.Single()).Children[0]);
            Assert.Equal(40, host.BoundsInRoot(item).Y, 1);
            handle.Close();
        });
    }

    [Fact]
    public void Message_Plain_RemovesBackground()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var handle = ElMessage.Show(new ElMessageOptions { Text = "朴素", Plain = true, Duration = 0, Owner = host.Window });
            host.Pump();

            var item = Assert.IsType<ContentControl>(Assert.IsType<StackPanel>(host.OverlayContents.Single()).Children[0]);
            Assert.Null(item.Background);
            handle.Close();
        });
    }

    [Fact]
    public void Message_CustomIcon_IsRendered_AndOnCloseFires()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            ElMessageHandle? closed = null;
            var handle = ElMessage.Show(new ElMessageOptions
            {
                Text = "自定义图标",
                Duration = 0,
                Icon = ElIcons.Close,
                OnClose = h => closed = h,
                Owner = host.Window,
            });
            host.Pump();

            var item = Assert.IsType<ContentControl>(Assert.IsType<StackPanel>(host.OverlayContents.Single()).Children[0]);
            var custom = OverlayTestUtil.FindByName<Path>(item, "PART_CustomIcon")!;
            Assert.Equal(Visibility.Visible, custom.Visibility);
            Assert.Same(ElIcons.Close, custom.Data);
            var defaultIcon = OverlayTestUtil.FindByName<Path>(item, "PART_Icon")!;
            Assert.Equal(Visibility.Collapsed, defaultIcon.Visibility);

            handle.Close();
            host.Pump();
            Assert.Same(handle, closed);
        });
    }

    // ── Notification ─────────────────────────────────────────────────────────

    [Fact]
    public void Notification_Offset_AppliesTopOffset()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var handle = ElNotification.Show(new ElNotificationOptions
            {
                Message = "偏移",
                Duration = 0,
                Offset = 30,
                Owner = host.Window,
            });
            host.Pump();

            var item = Assert.IsType<ContentControl>(Assert.IsType<StackPanel>(host.OverlayContents.Single()).Children[0]);
            Assert.Equal(30, host.BoundsInRoot(item).Y, 1);
            handle.Close();
        });
    }

    [Fact]
    public void Notification_CustomIcon_IsRendered_AndOnCloseFires()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            ElNotificationHandle? closed = null;
            var handle = ElNotification.Show(new ElNotificationOptions
            {
                Title = "标题",
                Message = "正文",
                Duration = 0,
                Icon = ElIcons.Close,
                OnClose = h => closed = h,
                Owner = host.Window,
            });
            host.Pump();

            var item = Assert.IsType<ContentControl>(Assert.IsType<StackPanel>(host.OverlayContents.Single()).Children[0]);
            var custom = OverlayTestUtil.FindByName<Path>(item, "PART_CustomIcon")!;
            Assert.Equal(Visibility.Visible, custom.Visibility);
            Assert.Same(ElIcons.Close, custom.Data);
            Assert.Equal(Visibility.Collapsed, OverlayTestUtil.FindByName<Path>(item, "PART_Icon")!.Visibility);

            handle.Close();
            host.Pump();
            Assert.Same(handle, closed);
        });
    }

    // ── Loading ──────────────────────────────────────────────────────────────

    [Fact]
    public void Loading_Options_Background_CustomClass_And_Spinner_AreApplied()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var brush = new SolidColorBrush(Color.FromRgb(1, 2, 3));
            var handle = ElLoading.Show(new ElLoadingOptions
            {
                Owner = host.Window,
                Background = brush,
                CustomClass = "ld-x",
                Spinner = ElIcons.Close,
                LockScroll = false,
            });
            host.Pump();

            var mask = Assert.IsType<Rectangle>(host.MaskCanvas.Children[0]);
            Assert.Same(brush, mask.Fill);
            var surface = host.OverlayContents.Single();
            Assert.Equal("ld-x", surface.Tag);
            var icon = OverlayTestUtil.Descendants<ElIcon>(surface).First();
            Assert.Same(ElIcons.Close, icon.Data);

            handle.Close();
            host.Pump();
        });
    }

    [Fact]
    public void Loading_LockScroll_BlocksWheel_WhenEnabled()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var scroll = AddScrollViewer(host);
            var seen = 0;
            scroll.PreviewMouseWheel += (_, _) => seen++;

            var handle = ElLoading.Show(host.Window, "加载中");
            host.Pump();
            RaiseWheel(scroll);
            Assert.Equal(0, seen);
            handle.Close();
            host.Pump();

            handle = ElLoading.Show(host.Window, "加载中", new ElLoadingOptions { LockScroll = false });
            host.Pump();
            RaiseWheel(scroll);
            Assert.Equal(1, seen);
            handle.Close();
            host.Pump();
        });
    }

    [Fact]
    public void Loading_Attached_CustomClass_And_Spinner_AreApplied_AndLiveUpdated()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var target = new Border { Width = 200, Height = 120 };
            host.Root.Children.Add(target);
            host.Pump();

            ElLoading.SetCustomClass(target, "att");
            ElLoading.SetSpinner(target, ElIcons.Close);
            ElLoading.SetLockScroll(target, false);
            ElLoading.SetIsLoading(target, true);
            host.Pump();

            var surface = host.OverlayContents.Single();
            Assert.Equal("att", surface.Tag);
            Assert.Same(ElIcons.Close, OverlayTestUtil.Descendants<ElIcon>(surface).First().Data);

            ElLoading.SetCustomClass(target, "att2");
            ElLoading.SetSpinner(target, ElIcons.Loading);
            host.Pump();
            Assert.Equal("att2", surface.Tag);
            Assert.Same(ElIcons.Loading, OverlayTestUtil.Descendants<ElIcon>(surface).First().Data);

            ElLoading.SetIsLoading(target, false);
            host.Pump();
            Assert.Empty(host.OverlayContents);
        });
    }
}
