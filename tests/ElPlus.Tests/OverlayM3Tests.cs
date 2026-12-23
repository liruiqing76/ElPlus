using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ElPlus.Tests;

public class OverlayM3Tests
{
    private static readonly Rect Viewport = new(0, 0, 1000, 800);

    [Fact]
    public void ViewportCenter_CentersPopupInViewport()
    {
        var rect = OverlayPlacementCalculator.Place(new Rect(0, 0, 10, 10), new Size(200, 100), Viewport, OverlayPlacement.ViewportCenter);
        Assert.Equal(new Rect(400, 350, 200, 100), rect);
    }

    [Fact]
    public void ViewportTop_CentersHorizontally_AndRespectsOffset()
    {
        var rect = OverlayPlacementCalculator.Place(new Rect(0, 0, 10, 10), new Size(200, 100), Viewport, OverlayPlacement.ViewportTop, offset: 16);
        Assert.Equal(new Rect(400, 16, 200, 100), rect);
    }

    [Fact]
    public void ViewportTopStart_AnchorsTopLeft_WithOffset()
    {
        var rect = OverlayPlacementCalculator.Place(new Rect(0, 0, 10, 10), new Size(200, 100), Viewport, OverlayPlacement.ViewportTopStart, offset: 16);
        Assert.Equal(new Rect(16, 16, 200, 100), rect);
    }

    [Fact]
    public void ViewportTopEnd_AnchorsTopRight_WithOffset()
    {
        var rect = OverlayPlacementCalculator.Place(new Rect(0, 0, 10, 10), new Size(200, 100), Viewport, OverlayPlacement.ViewportTopEnd, offset: 16);
        Assert.Equal(new Rect(784, 16, 200, 100), rect);
    }

    [Fact]
    public void ViewportBottom_CentersHorizontally_AboveBottomOffset()
    {
        var rect = OverlayPlacementCalculator.Place(new Rect(0, 0, 10, 10), new Size(200, 100), Viewport, OverlayPlacement.ViewportBottom, offset: 16);
        Assert.Equal(new Rect(400, 684, 200, 100), rect);
    }

    [Fact]
    public void ViewportBottomStart_AnchorsBottomLeft_WithOffset()
    {
        var rect = OverlayPlacementCalculator.Place(new Rect(0, 0, 10, 10), new Size(200, 100), Viewport, OverlayPlacement.ViewportBottomStart, offset: 16);
        Assert.Equal(new Rect(16, 684, 200, 100), rect);
    }

    [Fact]
    public void ViewportBottomEnd_AnchorsBottomRight_WithOffset()
    {
        var rect = OverlayPlacementCalculator.Place(new Rect(0, 0, 10, 10), new Size(200, 100), Viewport, OverlayPlacement.ViewportBottomEnd, offset: 16);
        Assert.Equal(new Rect(784, 684, 200, 100), rect);
    }

    [Fact]
    public void ViewportLeftEdge_StretchesFullHeight_AtLeft()
    {
        var rect = OverlayPlacementCalculator.Place(new Rect(0, 0, 10, 10), new Size(300, 100), Viewport, OverlayPlacement.ViewportLeftEdge);
        Assert.Equal(new Rect(0, 0, 300, 800), rect);
    }

    [Fact]
    public void ViewportRightEdge_StretchesFullHeight_AtRight()
    {
        var rect = OverlayPlacementCalculator.Place(new Rect(0, 0, 10, 10), new Size(300, 100), Viewport, OverlayPlacement.ViewportRightEdge);
        Assert.Equal(new Rect(700, 0, 300, 800), rect);
    }

    [Fact]
    public void ViewportTopEdge_StretchesFullWidth_AtTop()
    {
        var rect = OverlayPlacementCalculator.Place(new Rect(0, 0, 10, 10), new Size(300, 120), Viewport, OverlayPlacement.ViewportTopEdge);
        Assert.Equal(new Rect(0, 0, 1000, 120), rect);
    }

    [Fact]
    public void ViewportBottomEdge_StretchesFullWidth_AtBottom()
    {
        var rect = OverlayPlacementCalculator.Place(new Rect(0, 0, 10, 10), new Size(300, 120), Viewport, OverlayPlacement.ViewportBottomEdge);
        Assert.Equal(new Rect(0, 680, 1000, 120), rect);
    }

    [Fact]
    public void ViewportEdge_ClampsSizeToViewport()
    {
        var rect = OverlayPlacementCalculator.Place(new Rect(0, 0, 10, 10), new Size(2000, 1200), Viewport, OverlayPlacement.ViewportRightEdge);
        Assert.Equal(new Rect(0, 0, 1000, 800), rect);
    }

    [Theory]
    [InlineData(350, 342, 200, 100, OverlayPlacement.Bottom)]
    [InlineData(350, 170, 200, 100, OverlayPlacement.Top)]
    [InlineData(400, 342, 200, 100, OverlayPlacement.BottomStart)]
    [InlineData(300, 170, 200, 100, OverlayPlacement.TopEnd)]
    [InlineData(510, 266, 200, 100, OverlayPlacement.Right)]
    [InlineData(190, 266, 200, 100, OverlayPlacement.Left)]
    [InlineData(190, 232, 200, 100, OverlayPlacement.LeftEnd)]
    [InlineData(510, 300, 200, 100, OverlayPlacement.RightStart)]
    public void ResolvePlacement_DetectsActualSideAndAlignment(double x, double y, double w, double h, OverlayPlacement expected)
    {
        var anchor = new Rect(400, 300, 100, 32);
        Assert.Equal(expected, OverlayPlacementCalculator.ResolvePlacement(anchor, new Rect(x, y, w, h)));
    }

    [Fact]
    public void ResolvePlacement_OverlappingPopup_UsesCenterOffset()
    {
        var anchor = new Rect(400, 300, 100, 32);
        Assert.Equal(OverlayPlacement.BottomEnd, OverlayPlacementCalculator.ResolvePlacement(anchor, new Rect(380, 300, 200, 100)));
        Assert.Equal(OverlayPlacement.TopEnd, OverlayPlacementCalculator.ResolvePlacement(anchor, new Rect(380, 220, 200, 100)));
    }

    [Fact]
    public void ComputeArrowOffset_CenteredPopup_ReturnsZero()
    {
        var anchor = new Rect(400, 300, 100, 32);
        var popup = new Rect(350, 342, 200, 100);
        Assert.Equal(0, OverlayPlacementCalculator.ComputeArrowOffset(anchor, popup, OverlayPlacement.Bottom), 3);
    }

    [Fact]
    public void ComputeArrowOffset_ClampsToPopupMargin()
    {
        var anchor = new Rect(0, 300, 20, 32);
        var popup = new Rect(0, 342, 200, 100);
        var offset = OverlayPlacementCalculator.ComputeArrowOffset(anchor, popup, OverlayPlacement.Bottom, margin: 12);
        Assert.Equal(-88, offset, 3);
    }

    [Fact]
    public void ComputeArrowOffset_ForSidePlacement_UsesVerticalAxis()
    {
        var anchor = new Rect(400, 300, 100, 32);
        var popup = new Rect(510, 100, 200, 100);
        var offset = OverlayPlacementCalculator.ComputeArrowOffset(anchor, popup, OverlayPlacement.Right, margin: 12);
        Assert.Equal(38, offset, 3);
    }

    [Fact]
    public void ComputeArrowOffset_EmptyPopup_ReturnsZero()
    {
        Assert.Equal(0, OverlayPlacementCalculator.ComputeArrowOffset(new Rect(0, 0, 10, 10), Rect.Empty, OverlayPlacement.Bottom));
    }

    [Fact]
    public void Show_WithShowArrow_WritesResolvedPlacementAndArrowOffsetToContent()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var popup = new Border { Width = 200, Height = 100 };
            var handle = OverlayManager.Show(host.Target, popup, new OverlayOptions
            {
                Placement = OverlayPlacement.Bottom,
                Offset = 10,
                ShowArrow = true,
            });
            host.Pump();

            Assert.Equal(OverlayPlacement.Bottom, handle.ResolvedPlacement);
            Assert.Equal(OverlayPlacement.Bottom, OverlayManager.GetResolvedPlacement(popup));
            Assert.Equal(0, OverlayManager.GetArrowOffset(popup), 1);
            handle.Close();
        });
    }

    [Fact]
    public void Show_FlipToTop_UpdatesResolvedPlacementAndRaisesPlacementChanged()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var popup = new Border { Width = 200, Height = 100 };
            var handle = OverlayManager.Show(host.Target, popup, new OverlayOptions
            {
                Placement = OverlayPlacement.Bottom,
                Offset = 10,
                ShowArrow = true,
            });
            var changes = 0;
            handle.PlacementChanged += (_, _) => changes++;
            host.Pump();
            Assert.Equal(OverlayPlacement.Bottom, handle.ResolvedPlacement);

            Canvas.SetTop(host.Target, 520);
            host.Pump();

            Assert.True(changes >= 1, "翻转后应触发 PlacementChanged");
            Assert.Equal(OverlayPlacement.Top, handle.ResolvedPlacement);
            Assert.Equal(OverlayPlacement.Top, OverlayManager.GetResolvedPlacement(popup));
            handle.Close();
        });
    }

    [Fact]
    public void Show_FocusTrap_MovesFocusIntoPopup_AndRestoresOnClose()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            host.Window.Activate();
            host.Pump();
            var outside = new Button { Content = "outside" };
            host.Root.Children.Add(outside);
            Keyboard.Focus(outside);
            host.Pump();

            var first = new Button { Content = "first" };
            var second = new Button { Content = "second" };
            var panel = new StackPanel();
            panel.Children.Add(first);
            panel.Children.Add(second);

            var handle = OverlayManager.Show(host.Target, panel, new OverlayOptions { FocusTrap = true });
            host.Pump();
            Wpf.DoEvents();

            Assert.True(first.IsKeyboardFocused || second.IsKeyboardFocused, "焦点应移入浮层内");

            handle.Close();
            host.Pump();
            Assert.True(outside.IsKeyboardFocused, "关闭后焦点应回还给打开前的元素");
        });
    }

    [Fact]
    public void Show_FocusTrap_TabCyclesWithinPopup()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            host.Window.Activate();
            host.Pump();

            var first = new Button { Content = "first" };
            var second = new Button { Content = "second" };
            var panel = new StackPanel();
            panel.Children.Add(first);
            panel.Children.Add(second);

            var handle = OverlayManager.Show(host.Target, panel, new OverlayOptions { FocusTrap = true });
            host.Pump();
            Wpf.DoEvents();

            host.RaiseTab();
            host.Pump();
            var afterFirstTab = Keyboard.FocusedElement;

            host.RaiseTab();
            host.Pump();
            var afterSecondTab = Keyboard.FocusedElement;

            host.RaiseTab();
            host.Pump();
            var afterThirdTab = Keyboard.FocusedElement;

            Assert.NotNull(afterFirstTab);
            Assert.NotNull(afterSecondTab);
            Assert.NotSame(afterFirstTab, afterSecondTab);
            Assert.Same(afterFirstTab, afterThirdTab);
            Assert.True(first.IsKeyboardFocused || second.IsKeyboardFocused);
            handle.Close();
        });
    }

    [Fact]
    public void Show_BeforeCloseRejectsEscape_KeepsOverlayOpen()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var handle = OverlayManager.Show(host.Target, new Border { Width = 100, Height = 60 }, new OverlayOptions
            {
                BeforeClose = () => Task.FromResult(false),
            });
            host.Pump();

            host.RaiseEscape();
            host.Pump();

            Assert.True(handle.IsOpen);
            Assert.Equal(1, OverlayManager.GetOpenCount(host.Window));
            handle.Close();
        });
    }

    [Fact]
    public void Show_BeforeCloseAllowsEscape_ClosesOverlay()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var asked = 0;
            var handle = OverlayManager.Show(host.Target, new Border { Width = 100, Height = 60 }, new OverlayOptions
            {
                BeforeClose = () =>
                {
                    asked++;
                    return Task.FromResult(true);
                },
            });
            host.Pump();

            host.RaiseEscape();
            host.Pump();

            Assert.Equal(1, asked);
            Assert.False(handle.IsOpen);
        });
    }

    [Fact]
    public void Show_ClosingDuration_DelaysClosedEventUntilAnimationCompletes()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var closed = 0;
            var handle = OverlayManager.Show(host.Target, new Border { Width = 100, Height = 60 }, new OverlayOptions
            {
                ClosingDuration = 60,
            });
            handle.Closed += (_, _) => closed++;
            host.Pump();

            handle.Close();
            Assert.False(handle.IsOpen);
            Assert.Equal(0, closed);

            OverlayTestUtil.PumpUntil(() => closed == 1, 2000);
            Assert.Equal(1, closed);
            Assert.Equal(0, OverlayManager.GetOpenCount(host.Window));
        });
    }

    [Fact]
    public void Show_CoverTarget_CoversTargetRectExactly()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var popup = new Border();
            var handle = OverlayManager.Show(host.Target, popup, new OverlayOptions { CoverTarget = true });
            host.Pump();

            var expected = host.BoundsInRoot(host.Target);
            var actual = host.BoundsInRoot(popup);
            Assert.Equal(expected.X, actual.X, 1);
            Assert.Equal(expected.Y, actual.Y, 1);
            Assert.Equal(expected.Width, actual.Width, 1);
            Assert.Equal(expected.Height, actual.Height, 1);
            handle.Close();
        });
    }

    [Fact]
    public void Show_Modal_CreatesMaskCoveringViewport_AndRemovesOnClose()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var handle = OverlayManager.Show(host.Target, new Border { Width = 100, Height = 60 }, new OverlayOptions { Modal = true });
            host.Pump();

            Assert.Single(host.MaskCanvas.Children);
            var mask = Assert.IsType<System.Windows.Shapes.Rectangle>(host.MaskCanvas.Children[0]);
            Assert.Equal(host.Root.ActualWidth, mask.Width, 1);
            Assert.Equal(host.Root.ActualHeight, mask.Height, 1);

            handle.Close();
            host.Pump();
            Assert.Empty(host.MaskCanvas.Children);
        });
    }

    [Fact]
    public void Show_MultipleOverlays_CloseOrderAndZOrderPreserved()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var first = new Border { Width = 120, Height = 40 };
            var second = new Border { Width = 120, Height = 40 };
            var third = new Border { Width = 120, Height = 40 };
            var closed = new List<string>();

            var handleA = OverlayManager.Show(host.Target, first, new OverlayOptions { Placement = OverlayPlacement.Bottom });
            handleA.Closed += (_, _) => closed.Add("A");
            var handleB = OverlayManager.Show(host.Target, second, new OverlayOptions { Placement = OverlayPlacement.Right });
            handleB.Closed += (_, _) => closed.Add("B");
            var handleC = OverlayManager.Show(host.Target, third, new OverlayOptions { Placement = OverlayPlacement.Left });
            handleC.Closed += (_, _) => closed.Add("C");
            host.Pump();

            var panel = host.PopupPanel;
            Assert.Equal(3, panel.Children.Count);
            Assert.Same(first, panel.Children[0]);
            Assert.Same(second, panel.Children[1]);
            Assert.Same(third, panel.Children[2]);

            // 关闭中间层：下层与上层顺序保持不变
            handleB.Close();
            host.Pump();
            Assert.Equal(new[] { "B" }, closed);
            Assert.Equal(2, panel.Children.Count);
            Assert.Same(first, panel.Children[0]);
            Assert.Same(third, panel.Children[1]);

            // Esc 从最上层开始依次关闭
            host.RaiseEscape();
            host.Pump();
            Assert.Equal(new[] { "B", "C" }, closed);
            Assert.True(handleA.IsOpen);

            host.RaiseEscape();
            host.Pump();
            Assert.Equal(new[] { "B", "C", "A" }, closed);
            Assert.Equal(0, OverlayManager.GetOpenCount(host.Window));
        });
    }

    [Fact]
    public void Show_ClickInsideTopOverlay_DoesNotCloseLowerOverlay()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var lower = new Border { Width = 120, Height = 40 };
            var upper = new Border { Width = 120, Height = 40 };
            var handleA = OverlayManager.Show(host.Target, lower, new OverlayOptions { Placement = OverlayPlacement.Bottom });
            var handleB = OverlayManager.Show(host.Target, upper, new OverlayOptions { Placement = OverlayPlacement.Right });
            host.Pump();

            OverlayTestUtil.RaiseMouseDown(upper);
            host.Pump();

            Assert.True(handleA.IsOpen);
            Assert.True(handleB.IsOpen);
            handleA.Close();
            handleB.Close();
        });
    }

    [Fact]
    public void Show_TargetInScrollViewer_FollowsTargetWhenScrolled()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var target = new Button { Width = 100, Height = 32, Content = "scrolling" };
            var stack = new StackPanel();
            stack.Children.Add(new Border { Height = 40 });
            stack.Children.Add(target);
            stack.Children.Add(new Border { Height = 900 });

            var scrollViewer = new ScrollViewer
            {
                Width = 300,
                Height = 220,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = stack,
            };
            host.Root.Children.Add(scrollViewer);
            Canvas.SetLeft(scrollViewer, 100);
            Canvas.SetTop(scrollViewer, 100);
            host.Pump();

            var popup = new Border { Width = 100, Height = 40 };
            var handle = OverlayManager.Show(target, popup, new OverlayOptions
            {
                Placement = OverlayPlacement.Bottom,
                Offset = 8,
            });
            host.Pump();
            var before = host.BoundsInRoot(popup);

            scrollViewer.ScrollToVerticalOffset(120);
            host.Pump();
            var after = host.BoundsInRoot(popup);

            Assert.True(before.Y - after.Y >= 100, $"滚动后浮层应跟随目标上移，实际 {before.Y} -> {after.Y}");
            Assert.Equal(before.X, after.X, 1);
            handle.Close();
        });
    }

    [Fact]
    public void Show_CoverTarget_ModalMaskCoversOnlyTarget()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var handle = OverlayManager.Show(host.Target, new Border(), new OverlayOptions { Modal = true, CoverTarget = true });
            host.Pump();

            var mask = Assert.IsType<System.Windows.Shapes.Rectangle>(host.MaskCanvas.Children[0]);
            var expected = host.BoundsInRoot(host.Target);
            Assert.Equal(expected.Width, mask.Width, 1);
            Assert.Equal(expected.Height, mask.Height, 1);
            handle.Close();
        });
    }
}
