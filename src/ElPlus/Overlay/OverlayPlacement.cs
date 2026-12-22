namespace ElPlus;

/// <summary>
/// 浮层相对目标元素的 12 个方位，命名与 Element Plus 的 placement 对齐：
/// <c>top-start</c> → <see cref="TopStart"/>，<c>bottom-end</c> → <see cref="BottomEnd"/>。
/// Start/End 指沿交叉轴对齐目标元素的起始边/结束边（垂直方向为左/右，水平方向为上/下）。
/// </summary>
public enum OverlayPlacement
{
    TopStart,
    Top,
    TopEnd,
    RightStart,
    Right,
    RightEnd,
    BottomStart,
    Bottom,
    BottomEnd,
    LeftStart,
    Left,
    LeftEnd,
}
