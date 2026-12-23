using System.Windows;

namespace ElPlus.Tests;

public class OverlayPlacementCalculatorTests
{
    private static readonly Rect Viewport = new(0, 0, 1000, 800);

    [Fact]
    public void Bottom_PlacesBelowAnchor_Centered()
    {
        var anchor = new Rect(400, 300, 100, 32);
        var rect = OverlayPlacementCalculator.Place(anchor, new Size(200, 120), Viewport, OverlayPlacement.Bottom, offset: 10);
        Assert.Equal(new Rect(350, 342, 200, 120), rect);
    }

    [Theory]
    [InlineData(OverlayPlacement.TopStart, 400, 170)]
    [InlineData(OverlayPlacement.Top, 350, 170)]
    [InlineData(OverlayPlacement.TopEnd, 300, 170)]
    [InlineData(OverlayPlacement.BottomStart, 400, 342)]
    [InlineData(OverlayPlacement.BottomEnd, 300, 342)]
    public void TopAndBottom_AlignmentsAlignWithAnchorEdges(OverlayPlacement placement, double expectedX, double expectedY)
    {
        var anchor = new Rect(400, 300, 100, 32);
        var rect = OverlayPlacementCalculator.Place(anchor, new Size(200, 120), Viewport, placement, offset: 10);
        Assert.Equal(new Rect(expectedX, expectedY, 200, 120), rect);
    }

    [Theory]
    [InlineData(OverlayPlacement.RightStart, 510, 300)]
    [InlineData(OverlayPlacement.Right, 510, 256)]
    [InlineData(OverlayPlacement.RightEnd, 510, 212)]
    [InlineData(OverlayPlacement.LeftStart, 190, 300)]
    [InlineData(OverlayPlacement.Left, 190, 256)]
    [InlineData(OverlayPlacement.LeftEnd, 190, 212)]
    public void LeftAndRight_AlignmentsAlignWithAnchorEdges(OverlayPlacement placement, double expectedX, double expectedY)
    {
        var anchor = new Rect(400, 300, 100, 32);
        var rect = OverlayPlacementCalculator.Place(anchor, new Size(200, 120), Viewport, placement, offset: 10);
        Assert.Equal(new Rect(expectedX, expectedY, 200, 120), rect);
    }

    [Fact]
    public void Bottom_NoRoomBelow_FlipsToTop()
    {
        var anchor = new Rect(400, 730, 100, 30);
        var rect = OverlayPlacementCalculator.Place(anchor, new Size(200, 120), Viewport, OverlayPlacement.Bottom, offset: 10);
        Assert.Equal(new Rect(350, 600, 200, 120), rect);
        Assert.True(rect.Bottom < anchor.Top);
    }

    [Fact]
    public void Top_NoRoomAbove_FlipsToBottom()
    {
        var anchor = new Rect(400, 20, 100, 30);
        var rect = OverlayPlacementCalculator.Place(anchor, new Size(200, 120), Viewport, OverlayPlacement.Top, offset: 10);
        Assert.Equal(new Rect(350, 60, 200, 120), rect);
        Assert.True(rect.Top > anchor.Bottom);
    }

    [Fact]
    public void Left_NoRoomOnLeft_FlipsToRight()
    {
        var anchor = new Rect(40, 300, 90, 32);
        var rect = OverlayPlacementCalculator.Place(anchor, new Size(200, 120), Viewport, OverlayPlacement.Left, offset: 10);
        Assert.Equal(new Rect(140, 256, 200, 120), rect);
        Assert.True(rect.Left > anchor.Right);
    }

    [Fact]
    public void Right_NoRoomOnRight_FlipsToLeft()
    {
        var anchor = new Rect(880, 300, 90, 32);
        var rect = OverlayPlacementCalculator.Place(anchor, new Size(200, 120), Viewport, OverlayPlacement.Right, offset: 10);
        Assert.Equal(new Rect(670, 256, 200, 120), rect);
        Assert.True(rect.Right < anchor.Left);
    }

    [Fact]
    public void FlipDisabled_KeepsPreferredSide_AndClampsIntoViewport()
    {
        var anchor = new Rect(400, 730, 100, 30);
        var flipped = OverlayPlacementCalculator.Place(anchor, new Size(200, 120), Viewport, OverlayPlacement.Bottom, offset: 10, allowFlip: true);
        var notFlipped = OverlayPlacementCalculator.Place(anchor, new Size(200, 120), Viewport, OverlayPlacement.Bottom, offset: 10, allowFlip: false);

        Assert.Equal(600, flipped.Y);
        Assert.True(flipped.Y < anchor.Top);
        // 禁止翻转时优先方位不放宽，但兜底收敛仍保证浮层完整留在视口内
        Assert.Equal(676, notFlipped.Y); // 770 被推回到 796 - 120
        Assert.Equal(796, notFlipped.Bottom);
    }

    [Fact]
    public void CrossAxis_ShiftsBackIntoViewport_WhenAnchorNearEdges()
    {
        var popup = new Size(200, 80);

        var rightEdge = OverlayPlacementCalculator.Place(new Rect(930, 100, 60, 30), popup, Viewport, OverlayPlacement.Bottom);
        Assert.Equal(Viewport.Right - 4 - 200, rightEdge.X);
        Assert.Equal(100 + 30 + 10, rightEdge.Y);

        var leftEdge = OverlayPlacementCalculator.Place(new Rect(10, 100, 60, 30), popup, Viewport, OverlayPlacement.Top);
        Assert.Equal(4, leftEdge.X);

        // 左右方位时同样沿 Y 轴收敛：760 + 30 - 160 越界，应被推到 796 - 160 = 636
        var bottomEdge = OverlayPlacementCalculator.Place(new Rect(100, 760, 60, 30), new Size(120, 160), Viewport, OverlayPlacement.Right, allowFlip: false);
        Assert.Equal(636, bottomEdge.Y);
        Assert.True(bottomEdge.Y + bottomEdge.Height <= Viewport.Bottom - 4);
    }

    [Fact]
    public void PopupLargerThanViewport_ClampsToPadding()
    {
        var viewport = new Rect(0, 0, 300, 300);
        var anchor = new Rect(100, 100, 80, 30);
        var rect = OverlayPlacementCalculator.Place(anchor, new Size(400, 400), viewport, OverlayPlacement.Bottom);
        Assert.Equal(4, rect.X);
        Assert.Equal(4, rect.Y);
        Assert.Equal(400, rect.Width);
        Assert.Equal(400, rect.Height);
    }

    [Fact]
    public void AllTwelvePlacements_ForCenteredAnchor_StayInsideViewport_AndAvoidAnchor()
    {
        var popup = new Size(160, 90);
        foreach (var placement in Enum.GetValues<OverlayPlacement>().Where(p => p < OverlayPlacement.ViewportCenter))
        {
            for (var i = 0; i < 9; i++)
            {
                // 3x3 位置：四角、四边中点、正中央
                var ax = i % 3 switch { 0 => 12, 1 => 450, _ => 900 };
                var ay = i / 3 switch { 0 => 10, 1 => 350, _ => 700 };
                var anchor = new Rect(ax, ay, 70, 30);
                var rect = OverlayPlacementCalculator.Place(anchor, popup, Viewport, placement);

                Assert.True(rect.Left >= 4 - 0.001, $"{placement}: left {rect.Left}");
                Assert.True(rect.Top >= 4 - 0.001, $"{placement}: top {rect.Top}");
                Assert.True(rect.Right <= 996 + 0.001, $"{placement}: right {rect.Right}");
                Assert.True(rect.Bottom <= 796 + 0.001, $"{placement}: bottom {rect.Bottom}");
                Assert.False(rect.IntersectsWith(anchor), $"{placement} @({ax},{ay}) overlaps anchor");
            }
        }
    }

    [Fact]
    public void OffsetZero_PlacesPopupFlushAgainstAnchor()
    {
        var anchor = new Rect(400, 300, 100, 32);
        var rect = OverlayPlacementCalculator.Place(anchor, new Size(200, 100), Viewport, OverlayPlacement.Bottom, offset: 0);
        Assert.Equal(anchor.Bottom, rect.Top);
    }
}
