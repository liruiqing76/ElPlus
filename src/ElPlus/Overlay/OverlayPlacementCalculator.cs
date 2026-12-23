using System.Windows;

namespace ElPlus;

/// <summary>
/// 纯函数定位算法（不依赖任何可视元素，可单元测试）：按首选方位放置 → 主轴放不下则翻转 → 交叉轴平移收敛 → 主轴兜底收敛。
/// 坐标系为浮层宿主（窗口内容根）的 DIP 坐标。
/// <para>
/// 另含视口定位（Message / Notification / Dialog / Drawer）与箭头解析（<see cref="ResolvePlacement"/> /
/// <see cref="ComputeArrowOffset"/>）两个纯函数，便于单独测试翻转后的箭头方向与偏移。
/// </para>
/// </summary>
public static class OverlayPlacementCalculator
{
    /// <summary>
    /// 计算浮层最终矩形。
    /// </summary>
    /// <param name="anchor">目标元素在视口坐标系中的矩形。</param>
    /// <param name="popup">浮层期望尺寸。</param>
    /// <param name="viewport">视口矩形（通常为 0,0,窗口内容宽,高）。</param>
    /// <param name="placement">首选方位（含 <c>Viewport*</c> 视口定位）。</param>
    /// <param name="offset">浮层与目标（或视口边缘）的间距。</param>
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
        if (IsViewportPlacement(placement))
        {
            return PlaceViewport(width, height, viewport, placement, offset, padding);
        }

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

    /// <summary>
    /// 根据最终矩形反推实际方位（用于箭头方向随翻转更新）：优先判断浮层位于目标的哪一侧，再判断交叉轴对齐方式。
    /// </summary>
    /// <param name="anchor">目标元素矩形。</param>
    /// <param name="popup">浮层最终矩形。</param>
    public static OverlayPlacement ResolvePlacement(Rect anchor, Rect popup)
    {
        const double epsilon = 0.5;
        if (popup.Bottom <= anchor.Top + epsilon)
        {
            return TopPlacement(AlignOf(anchor, popup, horizontal: true));
        }

        if (popup.Top >= anchor.Bottom - epsilon)
        {
            return BottomPlacement(AlignOf(anchor, popup, horizontal: true));
        }

        if (popup.Right <= anchor.Left + epsilon)
        {
            return LeftPlacement(AlignOf(anchor, popup, horizontal: false));
        }

        if (popup.Left >= anchor.Right - epsilon)
        {
            return RightPlacement(AlignOf(anchor, popup, horizontal: false));
        }

        // 浮层与目标在主轴上有重叠（视口过小被收敛）：按中心相对位置判断
        var anchorCenter = new Point(anchor.Left + anchor.Width / 2, anchor.Top + anchor.Height / 2);
        var popupCenter = new Point(popup.Left + popup.Width / 2, popup.Top + popup.Height / 2);
        var dx = popupCenter.X - anchorCenter.X;
        var dy = popupCenter.Y - anchorCenter.Y;
        if (Math.Abs(dx) >= Math.Abs(dy))
        {
            return dx >= 0 ? RightPlacement(AlignOf(anchor, popup, horizontal: false)) : LeftPlacement(AlignOf(anchor, popup, horizontal: false));
        }

        return dy >= 0 ? BottomPlacement(AlignOf(anchor, popup, horizontal: true)) : TopPlacement(AlignOf(anchor, popup, horizontal: true));
    }

    /// <summary>
    /// 计算箭头沿交叉轴的偏移量（相对浮层中心）：正值向右 / 向下，负值向左 / 向上。
    /// 箭头中心会被钳制在浮层两端留出 <paramref name="margin"/> 的范围内，避免箭头超出圆角。
    /// </summary>
    /// <param name="anchor">目标元素矩形。</param>
    /// <param name="popup">浮层最终矩形。</param>
    /// <param name="placement">实际方位（通常来自 <see cref="ResolvePlacement"/>）。</param>
    /// <param name="margin">箭头中心距浮层两端的最小距离。</param>
    public static double ComputeArrowOffset(Rect anchor, Rect popup, OverlayPlacement placement, double margin = 12)
    {
        if (popup.Width <= 0 || popup.Height <= 0)
        {
            return 0;
        }

        var vertical = placement is OverlayPlacement.TopStart or OverlayPlacement.Top or OverlayPlacement.TopEnd
            or OverlayPlacement.BottomStart or OverlayPlacement.Bottom or OverlayPlacement.BottomEnd;
        if (vertical)
        {
            var center = anchor.Left + anchor.Width / 2;
            var lo = popup.Left + Math.Min(margin, popup.Width / 2);
            var hi = popup.Right - Math.Min(margin, popup.Width / 2);
            var clamped = Math.Clamp(center, lo, hi);
            return clamped - (popup.Left + popup.Width / 2);
        }

        var centerY = anchor.Top + anchor.Height / 2;
        var top = popup.Top + Math.Min(margin, popup.Height / 2);
        var bottom = popup.Bottom - Math.Min(margin, popup.Height / 2);
        var clampedY = Math.Clamp(centerY, top, bottom);
        return clampedY - (popup.Top + popup.Height / 2);
    }

    private static Rect PlaceViewport(double width, double height, Rect viewport, OverlayPlacement placement, double offset, double padding)
    {
        switch (placement)
        {
            case OverlayPlacement.ViewportCenter:
                return new Rect(
                    viewport.Left + Math.Max(0, (viewport.Width - width) / 2),
                    viewport.Top + Math.Max(0, (viewport.Height - height) / 2),
                    width,
                    height);

            case OverlayPlacement.ViewportTop:
                return new Rect(viewport.Left + (viewport.Width - width) / 2, viewport.Top + offset, width, height);

            case OverlayPlacement.ViewportTopStart:
                return new Rect(viewport.Left + offset, viewport.Top + offset, width, height);

            case OverlayPlacement.ViewportTopEnd:
                return new Rect(viewport.Right - width - offset, viewport.Top + offset, width, height);

            case OverlayPlacement.ViewportBottom:
                return new Rect(viewport.Left + (viewport.Width - width) / 2, viewport.Bottom - height - offset, width, height);

            case OverlayPlacement.ViewportBottomStart:
                return new Rect(viewport.Left + offset, viewport.Bottom - height - offset, width, height);

            case OverlayPlacement.ViewportBottomEnd:
                return new Rect(viewport.Right - width - offset, viewport.Bottom - height - offset, width, height);

            case OverlayPlacement.ViewportLeftEdge:
                return new Rect(viewport.Left, viewport.Top, Math.Min(width, viewport.Width), viewport.Height);

            case OverlayPlacement.ViewportRightEdge:
                return new Rect(viewport.Right - Math.Min(width, viewport.Width), viewport.Top, Math.Min(width, viewport.Width), viewport.Height);

            case OverlayPlacement.ViewportTopEdge:
                return new Rect(viewport.Left, viewport.Top, viewport.Width, Math.Min(height, viewport.Height));

            case OverlayPlacement.ViewportBottomEdge:
                return new Rect(viewport.Left, viewport.Bottom - Math.Min(height, viewport.Height), viewport.Width, Math.Min(height, viewport.Height));

            default:
                return new Rect(
                    ClampAxis(viewport.Left + (viewport.Width - width) / 2, width, viewport.Left, viewport.Right, padding),
                    ClampAxis(viewport.Top + (viewport.Height - height) / 2, height, viewport.Top, viewport.Bottom, padding),
                    width,
                    height);
        }
    }

    private static bool IsViewportPlacement(OverlayPlacement placement) =>
        placement >= OverlayPlacement.ViewportCenter;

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

    private static Align AlignOf(Rect anchor, Rect popup, bool horizontal)
    {
        const double tolerance = 1.0;
        if (horizontal)
        {
            if (Math.Abs(popup.Left - anchor.Left) <= tolerance)
            {
                return Align.Start;
            }

            if (Math.Abs(popup.Right - anchor.Right) <= tolerance)
            {
                return Align.End;
            }

            var diff = popup.Left + popup.Width / 2 - (anchor.Left + anchor.Width / 2);
            if (Math.Abs(diff) <= tolerance)
            {
                return Align.Center;
            }

            return diff < 0 ? Align.Start : Align.End;
        }

        if (Math.Abs(popup.Top - anchor.Top) <= tolerance)
        {
            return Align.Start;
        }

        if (Math.Abs(popup.Bottom - anchor.Bottom) <= tolerance)
        {
            return Align.End;
        }

        var diffY = popup.Top + popup.Height / 2 - (anchor.Top + anchor.Height / 2);
        if (Math.Abs(diffY) <= tolerance)
        {
            return Align.Center;
        }

        return diffY < 0 ? Align.Start : Align.End;
    }

    private static OverlayPlacement TopPlacement(Align align) => align switch
    {
        Align.Start => OverlayPlacement.TopStart,
        Align.End => OverlayPlacement.TopEnd,
        _ => OverlayPlacement.Top,
    };

    private static OverlayPlacement BottomPlacement(Align align) => align switch
    {
        Align.Start => OverlayPlacement.BottomStart,
        Align.End => OverlayPlacement.BottomEnd,
        _ => OverlayPlacement.Bottom,
    };

    private static OverlayPlacement LeftPlacement(Align align) => align switch
    {
        Align.Start => OverlayPlacement.LeftStart,
        Align.End => OverlayPlacement.LeftEnd,
        _ => OverlayPlacement.Left,
    };

    private static OverlayPlacement RightPlacement(Align align) => align switch
    {
        Align.Start => OverlayPlacement.RightStart,
        Align.End => OverlayPlacement.RightEnd,
        _ => OverlayPlacement.Right,
    };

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
