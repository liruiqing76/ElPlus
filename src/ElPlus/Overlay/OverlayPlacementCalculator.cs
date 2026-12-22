using System.Windows;

namespace ElPlus;

/// <summary>
/// 纯函数定位算法（不依赖任何可视元素，可单元测试）：按首选方位放置 → 主轴放不下则翻转 → 交叉轴平移收敛 → 主轴兜底收敛。
/// 坐标系为浮层宿主（窗口内容根）的 DIP 坐标。
/// </summary>
public static class OverlayPlacementCalculator
{
    /// <summary>
    /// 计算浮层最终矩形。
    /// </summary>
    /// <param name="anchor">目标元素在视口坐标系中的矩形。</param>
    /// <param name="popup">浮层期望尺寸。</param>
    /// <param name="viewport">视口矩形（通常为 0,0,窗口内容宽,高）。</param>
    /// <param name="placement">首选方位。</param>
    /// <param name="offset">浮层与目标的间距。</param>
    /// <param name="allowFlip">主轴放不下时是否翻转到对侧。</param>
    /// <param name="padding">浮层与视口边缘的最小留白。</param>
    public static Rect Place(
        Rect anchor,
        Size popup,
        Rect viewport,
        OverlayPlacement placement,
        double offset = 10,
        bool allowFlip = true,
        double padding = 4)
    {
        var width = Math.Max(0, popup.Width);
        var height = Math.Max(0, popup.Height);
        var (side, align) = Split(placement);
        var rect = Build(anchor, width, height, side, align, offset);

        if (allowFlip && !FitsMainAxis(rect, side, viewport, padding))
        {
            var opposite = Opposite(side);
            var alternative = Build(anchor, width, height, opposite, align, offset);
            if (FitsMainAxis(alternative, opposite, viewport, padding) || Space(anchor, opposite, viewport) > Space(anchor, side, viewport))
            {
                side = opposite;
                rect = alternative;
            }
        }

        // 交叉轴平移（保证贴在目标旁边时不被视口裁掉），再做主轴兜底收敛（浮层比可用空间还大时才会生效）
        if (IsVertical(side))
        {
            rect.X = ClampAxis(rect.X, width, viewport.Left, viewport.Right, padding);
            rect.Y = ClampAxis(rect.Y, height, viewport.Top, viewport.Bottom, padding);
        }
        else
        {
            rect.Y = ClampAxis(rect.Y, height, viewport.Top, viewport.Bottom, padding);
            rect.X = ClampAxis(rect.X, width, viewport.Left, viewport.Right, padding);
        }

        return rect;
    }

    private enum Side { Top, Right, Bottom, Left }

    private enum Align { Start, Center, End }

    private static (Side Side, Align Align) Split(OverlayPlacement placement) => placement switch
    {
        OverlayPlacement.TopStart => (Side.Top, Align.Start),
        OverlayPlacement.Top => (Side.Top, Align.Center),
        OverlayPlacement.TopEnd => (Side.Top, Align.End),
        OverlayPlacement.RightStart => (Side.Right, Align.Start),
        OverlayPlacement.Right => (Side.Right, Align.Center),
        OverlayPlacement.RightEnd => (Side.Right, Align.End),
        OverlayPlacement.BottomStart => (Side.Bottom, Align.Start),
        OverlayPlacement.Bottom => (Side.Bottom, Align.Center),
        OverlayPlacement.BottomEnd => (Side.Bottom, Align.End),
        OverlayPlacement.LeftStart => (Side.Left, Align.Start),
        OverlayPlacement.Left => (Side.Left, Align.Center),
        OverlayPlacement.LeftEnd => (Side.Left, Align.End),
        _ => (Side.Bottom, Align.Center),
    };

    private static Side Opposite(Side side) => side switch
    {
        Side.Top => Side.Bottom,
        Side.Bottom => Side.Top,
        Side.Left => Side.Right,
        _ => Side.Left,
    };

    private static bool IsVertical(Side side) => side is Side.Top or Side.Bottom;

    private static Rect Build(Rect anchor, double width, double height, Side side, Align align, double offset)
    {
        double x;
        double y;
        switch (side)
        {
            case Side.Top:
                y = anchor.Top - offset - height;
                x = AlignHorizontal(anchor, width, align);
                break;
            case Side.Bottom:
                y = anchor.Bottom + offset;
                x = AlignHorizontal(anchor, width, align);
                break;
            case Side.Left:
                x = anchor.Left - offset - width;
                y = AlignVertical(anchor, height, align);
                break;
            default:
                x = anchor.Right + offset;
                y = AlignVertical(anchor, height, align);
                break;
        }

        return new Rect(x, y, width, height);
    }

    private static double AlignHorizontal(Rect anchor, double width, Align align) => align switch
    {
        Align.Start => anchor.Left,
        Align.End => anchor.Right - width,
        _ => anchor.Left + (anchor.Width - width) / 2,
    };

    private static double AlignVertical(Rect anchor, double height, Align align) => align switch
    {
        Align.Start => anchor.Top,
        Align.End => anchor.Bottom - height,
        _ => anchor.Top + (anchor.Height - height) / 2,
    };

    private static bool FitsMainAxis(Rect rect, Side side, Rect viewport, double padding) => side switch
    {
        Side.Top => rect.Top >= viewport.Top + padding,
        Side.Bottom => rect.Bottom <= viewport.Bottom - padding,
        Side.Left => rect.Left >= viewport.Left + padding,
        _ => rect.Right <= viewport.Right - padding,
    };

    private static double Space(Rect anchor, Side side, Rect viewport) => side switch
    {
        Side.Top => anchor.Top - viewport.Top,
        Side.Bottom => viewport.Bottom - anchor.Bottom,
        Side.Left => anchor.Left - viewport.Left,
        _ => viewport.Right - anchor.Right,
    };

    private static double ClampAxis(double position, double size, double min, double max, double padding)
    {
        var lo = min + padding;
        var hi = max - padding;
        var usable = hi - lo;
        if (usable <= 0 || size >= usable)
        {
            // 浮层比可用空间还大：贴住视口起始边，保证左/上侧内容可见
            return lo;
        }

        return lo + Math.Clamp(position - lo, 0, usable - size);
    }
}
