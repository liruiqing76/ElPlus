namespace ElPlus;

/// <summary>
/// 浮层相对目标元素的 12 个方位，命名与 Element Plus 的 placement 对齐：
/// <c>top-start</c> → <see cref="TopStart"/>，<c>bottom-end</c> → <see cref="BottomEnd"/>。
/// Start/End 指沿交叉轴对齐目标元素的起始边/结束边（垂直方向为左/右，水平方向为上/下）。
/// <para>
/// 另有一组视口定位（<c>Viewport*</c>），不依赖锚点位置，供 Message / Notification / Dialog / Drawer 使用：
/// 普通视口定位按 <c>Offset</c> 与视口边缘保持间距，<c>*Edge</c> 贴边并拉伸交叉轴（抽屉用）。
/// </para>
/// </summary>
public enum OverlayPlacement
{
    /// <summary>目标上方，左对齐。</summary>
    TopStart,

    /// <summary>目标上方，水平居中。</summary>
    Top,

    /// <summary>目标上方，右对齐。</summary>
    TopEnd,

    /// <summary>目标右侧，上对齐。</summary>
    RightStart,

    /// <summary>目标右侧，垂直居中。</summary>
    Right,

    /// <summary>目标右侧，下对齐。</summary>
    RightEnd,

    /// <summary>目标下方，左对齐。</summary>
    BottomStart,

    /// <summary>目标下方，水平居中（默认）。</summary>
    Bottom,

    /// <summary>目标下方，右对齐。</summary>
    BottomEnd,

    /// <summary>目标左侧，上对齐。</summary>
    LeftStart,

    /// <summary>目标左侧，垂直居中。</summary>
    Left,

    /// <summary>目标左侧，下对齐。</summary>
    LeftEnd,

    /// <summary>视口正中（不依赖锚点）。</summary>
    ViewportCenter,

    /// <summary>视口顶部水平居中，距顶边 <c>Offset</c>（不依赖锚点）。</summary>
    ViewportTop,

    /// <summary>视口左上角，距左边 / 顶边 <c>Offset</c>（不依赖锚点）。</summary>
    ViewportTopStart,

    /// <summary>视口右上角，距右边 / 顶边 <c>Offset</c>（不依赖锚点）。</summary>
    ViewportTopEnd,

    /// <summary>视口底部水平居中，距底边 <c>Offset</c>（不依赖锚点）。</summary>
    ViewportBottom,

    /// <summary>视口左下角，距左边 / 底边 <c>Offset</c>（不依赖锚点）。</summary>
    ViewportBottomStart,

    /// <summary>视口右下角，距右边 / 底边 <c>Offset</c>（不依赖锚点）。</summary>
    ViewportBottomEnd,

    /// <summary>贴视口左边、纵向拉伸（抽屉用，不依赖锚点）。</summary>
    ViewportLeftEdge,

    /// <summary>贴视口右边、纵向拉伸（抽屉用，不依赖锚点）。</summary>
    ViewportRightEdge,

    /// <summary>贴视口顶边、横向拉伸（抽屉用，不依赖锚点）。</summary>
    ViewportTopEdge,

    /// <summary>贴视口底边、横向拉伸（抽屉用，不依赖锚点）。</summary>
    ViewportBottomEdge,
}
