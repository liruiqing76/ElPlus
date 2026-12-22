using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ElPlus.Tests;

public class OverlayManagerTests
{
    private sealed class Host : IDisposable
    {
        public Window Window { get; }

        public Canvas Root { get; }

        public Button Target { get; }

        public Button Other { get; }

        public Host(double targetLeft = 350, double targetTop = 280)
        {
            Root = new Canvas
            {
                Width = 800,
                Height = 600,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
            };

            Other = new Button { Width = 70, Height = 30, Content = "other" };
            Canvas.SetLeft(Other, 20);
            Canvas.SetTop(Other, 20);
            Root.Children.Add(Other);

            Target = new Button { Width = 100, Height = 32, Content = "target" };
            Canvas.SetLeft(Target, targetLeft);
            Canvas.SetTop(Target, targetTop);
            Root.Children.Add(Target);

            Window = new Window
            {
                Width = 800,
                Height = 600,
                Content = Root,
                WindowStyle = WindowStyle.None,
                ResizeMode = ResizeMode.NoResize,
                ShowInTaskbar = false,
                ShowActivated = false,
                Left = -3000,
                Top = -3000,
                WindowStartupLocation = WindowStartupLocation.Manual,
            };
            Window.Show();
            Window.UpdateLayout();
            Wpf.DoEvents();
        }

        public AdornerDecorator Decorator
        {
            get
            {
                DependencyObject? node = Root;
                while (node is not null && node is not AdornerDecorator)
                {
                    node = VisualTreeHelper.GetParent(node);
                }

                return Assert.IsType<AdornerDecorator>(node);
            }
        }

        /// <summary>
        /// 浮层内容在 AdornerLayer 中（与页面根节点 Canvas 是兄弟），公共坐标根取 AdornerDecorator。
        /// 页面根 Canvas 与 AdornerDecorator 原点重合，因此坐标数值与页面根坐标一致。
        /// </summary>
        public Rect BoundsInRoot(FrameworkElement element) =>
            element.TransformToAncestor(Decorator).TransformBounds(new Rect(0, 0, element.ActualWidth, element.ActualHeight));

        public void Dispose()
        {
            if (Window.IsLoaded)
            {
                OverlayManager.CloseAll(Window);
                Window.Close();
            }

            Wpf.DoEvents();
        }
    }

    [Fact]
    public void Show_PlacesPopupBelowTarget_AndCloseIsIdempotent()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new Host();
            var popup = new Border { Width = 200, Height = 100 };
            var closedEvents = 0;
            var handle = OverlayManager.Show(host.Target, popup, new OverlayOptions { Placement = OverlayPlacement.Bottom, Offset = 10 });
            handle.Closed += (_, _) => closedEvents++;

            host.Window.UpdateLayout();
            Wpf.DoEvents();

            Assert.True(handle.IsOpen);
            Assert.Equal(1, OverlayManager.GetOpenCount(host.Window));
            var rect = host.BoundsInRoot(popup);
            Assert.Equal(300, rect.X, 1); // 350 + 50 - 100
            Assert.Equal(322, rect.Y, 1); // 280 + 32 + 10
            Assert.Equal(200, rect.Width, 1);
            Assert.Equal(100, rect.Height, 1);

            handle.Dispose();
            Assert.False(handle.IsOpen);
            Assert.Equal(0, OverlayManager.GetOpenCount(host.Window));
            Assert.Equal(1, closedEvents);
            Assert.Null(VisualTreeHelper.GetParent(popup));

            handle.Close();
            Assert.Equal(1, closedEvents);
        });
    }

    [Fact]
    public void Show_WhenNoRoomBelow_FlipsAboveTarget()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new Host(targetTop: 540);
            var popup = new Border { Width = 200, Height = 100 };
            var handle = OverlayManager.Show(host.Target, popup, new OverlayOptions { Placement = OverlayPlacement.Bottom, Offset = 10 });
            host.Window.UpdateLayout();
            Wpf.DoEvents();

            var rect = host.BoundsInRoot(popup);
            Assert.Equal(300, rect.X, 1);
            Assert.Equal(430, rect.Y, 1); // 540 - 10 - 100，翻到目标上方
            Assert.True(rect.Bottom < host.BoundsInRoot(host.Target).Top);

            handle.Close();
        });
    }

    [Fact]
    public void Show_WithFlipDisabled_KeepsPreferredSide_AndStaysInsideViewport()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new Host(targetTop: 540);
            var popup = new Border { Width = 200, Height = 100 };
            var handle = OverlayManager.Show(host.Target, popup, new OverlayOptions { Placement = OverlayPlacement.Bottom, Offset = 10, Flip = false });
            host.Window.UpdateLayout();
            Wpf.DoEvents();

            var rect = host.BoundsInRoot(popup);
            // 不翻转：531 起放不下仍优先下侧，被兜底收敛推回到视口底部内（600 - 4 - 100 = 496）
            Assert.Equal(496, rect.Y, 1);
            Assert.True(rect.Bottom <= 600 - 4 + 0.001);

            handle.Close();
        });
    }

    [Fact]
    public void ClickOutside_ClosesPopup_ClickInsideContentOrTarget_DoesNot()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new Host();

            var first = OverlayManager.Show(host.Target, new Border { Width = 200, Height = 100, Background = Brushes.Transparent });
            host.Window.UpdateLayout();
            Wpf.DoEvents();
            RaisePreviewMouseDown(host.Other); // 外部元素
            Assert.False(first.IsOpen);
            Assert.Equal(0, OverlayManager.GetOpenCount(host.Window));

            var second = OverlayManager.Show(host.Target, new Border { Width = 200, Height = 100, Background = Brushes.Transparent });
            host.Window.UpdateLayout();
            Wpf.DoEvents();
            RaisePreviewMouseDown(second.Content); // 浮层内容内部
            Assert.True(second.IsOpen);
            RaisePreviewMouseDown(host.Target); // 触发目标本身
            Assert.True(second.IsOpen);

            second.Close();
        });
    }

    [Fact]
    public void Escape_ClosesOnlyTopmostEscapeEnabledOverlay()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new Host();
            var first = OverlayManager.Show(host.Target, new Border { Width = 120, Height = 60 });
            var second = OverlayManager.Show(host.Other, new Border { Width = 120, Height = 60 });
            host.Window.UpdateLayout();
            Wpf.DoEvents();
            Assert.Equal(2, OverlayManager.GetOpenCount(host.Window));

            RaiseEscape(host.Window);

            Assert.False(second.IsOpen);
            Assert.True(first.IsOpen);
            Assert.Equal(1, OverlayManager.GetOpenCount(host.Window));

            RaiseEscape(host.Window);
            Assert.False(first.IsOpen);
            Assert.Equal(0, OverlayManager.GetOpenCount(host.Window));
        });
    }

    [Fact]
    public void DismissOptionsDisabled_KeepOverlayOpen_OnOutsideClickAndEscape()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new Host();
            var handle = OverlayManager.Show(host.Target, new Border { Width = 120, Height = 60 }, new OverlayOptions
            {
                Placement = OverlayPlacement.Bottom,
                DismissOnClickOutside = false,
                DismissOnEscape = false,
            });
            host.Window.UpdateLayout();
            Wpf.DoEvents();

            RaisePreviewMouseDown(host.Other);
            RaiseEscape(host.Window);

            Assert.True(handle.IsOpen);
            handle.Close();
            Assert.False(handle.IsOpen);
        });
    }

    [Fact]
    public void Modal_MaskCoversViewport_BlocksUnderlyingHitTest_AndClickingMaskCloses()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new Host();
            var popup = new Border { Width = 160, Height = 80, Background = Brushes.White };
            var handle = OverlayManager.Show(host.Target, popup, new OverlayOptions
            {
                Placement = OverlayPlacement.Bottom,
                Offset = 10,
                Modal = true,
            });
            host.Window.UpdateLayout();
            Wpf.DoEvents();

            // Other 按钮位于 (20,20)-(90,50)，浮层在 (320,322) 附近不遮挡它
            var hit = VisualTreeHelper.HitTest(host.Decorator, new Point(40, 35));
            Assert.NotNull(hit);
            var mask = Assert.IsType<Rectangle>(hit!.VisualHit);
            Assert.False(IsSelfOrDescendant(hit.VisualHit, host.Other));

            RaisePreviewMouseDown(mask);
            Assert.False(handle.IsOpen);
            Assert.Equal(0, OverlayManager.GetOpenCount(host.Window));

            // 对照：非模态浮层不遮挡下层点击
            var normal = OverlayManager.Show(host.Target, new Border { Width = 160, Height = 80 });
            host.Window.UpdateLayout();
            Wpf.DoEvents();
            var normalHit = VisualTreeHelper.HitTest(host.Decorator, new Point(40, 35));
            Assert.NotNull(normalHit);
            Assert.True(IsSelfOrDescendant(normalHit!.VisualHit, host.Other));
            normal.Close();
        });
    }

    [Fact]
    public void Modal_MaskClick_WithDismissDisabled_KeepsOpen_AndDrawsDefaultOverlayBrush()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new Host();
            var popup = new Border { Width = 160, Height = 80 };
            var handle = OverlayManager.Show(host.Target, popup, new OverlayOptions
            {
                Placement = OverlayPlacement.Bottom,
                Modal = true,
                DismissOnClickOutside = false,
            });
            host.Window.UpdateLayout();
            Wpf.DoEvents();

            var hit = VisualTreeHelper.HitTest(host.Decorator, new Point(40, 35));
            var mask = Assert.IsType<Rectangle>(hit!.VisualHit);
            Assert.Equal(Color.FromArgb(0x80, 0, 0, 0), ((SolidColorBrush)mask.Fill).Color);
            Assert.Equal(host.Root.ActualWidth, mask.Width, 1);
            Assert.Equal(host.Root.ActualHeight, mask.Height, 1);

            RaisePreviewMouseDown(mask);
            Assert.True(handle.IsOpen);

            handle.Close();
            Assert.False(handle.IsOpen);
        });
    }

    [Fact]
    public void ContentWithExistingParent_Throws_AndCanBeReusedAfterClose()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new Host();
            var popup = new Border { Width = 50, Height = 30 };
            var first = OverlayManager.Show(host.Target, popup);
            host.Window.UpdateLayout();
            Wpf.DoEvents();

            var ex = Assert.Throws<InvalidOperationException>(() => OverlayManager.Show(host.Target, popup));
            Assert.Contains("其他父级", ex.Message);

            first.Close();
            var second = OverlayManager.Show(host.Target, popup);
            Assert.True(second.IsOpen);
            second.Close();
        });
    }

    [Fact]
    public void DetachedTarget_Throws()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var ex = Assert.Throws<InvalidOperationException>(() => OverlayManager.Show(new Button(), new Border()));
            Assert.Contains("不在任何窗口", ex.Message);
        });
    }

    [Fact]
    public void TargetMoved_RepositionsPopupToFollow()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new Host();
            var popup = new Border { Width = 200, Height = 100 };
            var handle = OverlayManager.Show(host.Target, popup, new OverlayOptions { Placement = OverlayPlacement.Bottom, Offset = 10 });
            host.Window.UpdateLayout();
            Wpf.DoEvents();
            Assert.Equal(300, host.BoundsInRoot(popup).X, 1);

            Canvas.SetLeft(host.Target, 100);
            host.Root.UpdateLayout();
            Wpf.DoEvents();

            var rect = host.BoundsInRoot(popup);
            Assert.Equal(50, rect.X, 1); // 100 + 50 - 100
            Assert.Equal(322, rect.Y, 1);
            handle.Close();
        });
    }

    [Fact]
    public void TargetRemovedFromTree_ClosesOverlay()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new Host();
            var closed = 0;
            var handle = OverlayManager.Show(host.Target, new Border { Width = 100, Height = 60 });
            handle.Closed += (_, _) => closed++;
            host.Window.UpdateLayout();
            Wpf.DoEvents();

            host.Root.Children.Remove(host.Target);
            host.Root.UpdateLayout();
            Wpf.DoEvents();
            Wpf.DoEvents();

            Assert.False(handle.IsOpen);
            Assert.Equal(1, closed);
            Assert.Equal(0, OverlayManager.GetOpenCount(host.Window));
        });
    }

    private static void RaisePreviewMouseDown(UIElement target)
    {
        var args = new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
        {
            RoutedEvent = UIElement.PreviewMouseDownEvent,
        };
        target.RaiseEvent(args);
    }

    private static void RaiseEscape(Window window)
    {
        var source = PresentationSource.FromVisual(window)
                     ?? throw new InvalidOperationException("窗口没有 PresentationSource。");
        var args = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.Escape)
        {
            RoutedEvent = Keyboard.PreviewKeyDownEvent,
        };
        window.RaiseEvent(args);
    }

    private static bool IsSelfOrDescendant(DependencyObject? node, DependencyObject ancestor)
    {
        var current = node;
        while (current is not null)
        {
            if (ReferenceEquals(current, ancestor))
            {
                return true;
            }

            current = VisualTreeHelper.GetParent(current);
        }

        return false;
    }
}
