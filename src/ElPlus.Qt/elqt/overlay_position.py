"""浮层定位算法（纯函数，对应 OverlayManager 的 12 方位 + 自动翻转 + 视口收敛）。"""

from __future__ import annotations

from .enums import ElOverlayPlacement


def parse_placement(placement) -> ElOverlayPlacement:
    if isinstance(placement, ElOverlayPlacement):
        return placement
    text = str(placement).strip()
    norm = text.replace("-", "").replace("_", "").lower()
    for member in ElOverlayPlacement:
        if member.name.replace("_", "").lower() == norm or member.value.lower() == norm:
            return member
    # 兼容 kebab-case 字符串（如 "bottom-start"）
    kebab_map = {
        "top-start": ElOverlayPlacement.TOP_START,
        "top": ElOverlayPlacement.TOP,
        "top-end": ElOverlayPlacement.TOP_END,
        "right-start": ElOverlayPlacement.RIGHT_START,
        "right": ElOverlayPlacement.RIGHT,
        "right-end": ElOverlayPlacement.RIGHT_END,
        "bottom-start": ElOverlayPlacement.BOTTOM_START,
        "bottom": ElOverlayPlacement.BOTTOM,
        "bottom-end": ElOverlayPlacement.BOTTOM_END,
        "left-start": ElOverlayPlacement.LEFT_START,
        "left": ElOverlayPlacement.LEFT,
        "left-end": ElOverlayPlacement.LEFT_END,
    }
    if text.lower() in kebab_map:
        return kebab_map[text.lower()]
    raise ValueError(f"未知的浮层方位: {placement}")


_FLIP = {
    ElOverlayPlacement.TOP_START: ElOverlayPlacement.BOTTOM_START,
    ElOverlayPlacement.TOP: ElOverlayPlacement.BOTTOM,
    ElOverlayPlacement.TOP_END: ElOverlayPlacement.BOTTOM_END,
    ElOverlayPlacement.BOTTOM_START: ElOverlayPlacement.TOP_START,
    ElOverlayPlacement.BOTTOM: ElOverlayPlacement.TOP,
    ElOverlayPlacement.BOTTOM_END: ElOverlayPlacement.TOP_END,
    ElOverlayPlacement.LEFT_START: ElOverlayPlacement.RIGHT_START,
    ElOverlayPlacement.LEFT: ElOverlayPlacement.RIGHT,
    ElOverlayPlacement.LEFT_END: ElOverlayPlacement.RIGHT_END,
    ElOverlayPlacement.RIGHT_START: ElOverlayPlacement.LEFT_START,
    ElOverlayPlacement.RIGHT: ElOverlayPlacement.LEFT,
    ElOverlayPlacement.RIGHT_END: ElOverlayPlacement.LEFT_END,
}


def compute_position(
    anchor_rect,
    size,
    placement="Bottom",
    offset: int = 0,
    viewport=None,
) -> tuple[int, int, str]:
    """计算浮层左上角坐标与最终方位。

    :param anchor_rect: 锚点矩形 (QRect / 4 元组 x,y,w,h)，视口坐标
    :param size: 浮层尺寸 (QSize / (w,h))
    :param placement: ElOverlayPlacement 或字符串（如 ``BottomStart`` / ``bottom-start``）
    :param offset: 与锚点的间距
    :param viewport: 视口矩形（默认为锚点所在的屏幕矩形；可传 None 跳过边界约束）
    :return: ``(x, y, resolved_placement_value)``
    """
    from PySide6.QtCore import QRect

    if not isinstance(anchor_rect, QRect):
        anchor_rect = QRect(*[int(round(v)) for v in anchor_rect])
    if hasattr(size, "width"):
        width, height = int(round(size.width())), int(round(size.height()))
    else:
        width, height = int(round(size[0])), int(round(size[1]))
    if viewport is not None and not isinstance(viewport, QRect):
        viewport = QRect(*[int(round(v)) for v in viewport])

    resolved = parse_placement(placement)
    value = resolved.value

    # -- 视口定位（Message / Notification / Dialog / Drawer 等） ------------
    if value.startswith("Viewport"):
        if viewport is None:
            viewport = QRect(0, 0, 1920, 1080)
        vp = viewport
        if value == "ViewportCenter":
            x = vp.x() + (vp.width() - width) // 2
            y = vp.y() + (vp.height() - height) // 2
        elif value == "ViewportTop":
            x = vp.x() + (vp.width() - width) // 2
            y = vp.y() + offset
        elif value == "ViewportTopStart":
            x = vp.x() + offset
            y = vp.y() + offset
        elif value == "ViewportTopEnd":
            x = vp.right() + 1 - width - offset
            y = vp.y() + offset
        elif value == "ViewportBottom":
            x = vp.x() + (vp.width() - width) // 2
            y = vp.bottom() + 1 - height - offset
        elif value == "ViewportBottomStart":
            x = vp.x() + offset
            y = vp.bottom() + 1 - height - offset
        elif value == "ViewportBottomEnd":
            x = vp.right() + 1 - width - offset
            y = vp.bottom() + 1 - height - offset
        elif value == "ViewportLeftEdge":
            x = vp.x()
            y = vp.y()
            height = vp.height()
        elif value == "ViewportRightEdge":
            x = vp.right() + 1 - width
            y = vp.y()
            height = vp.height()
        elif value == "ViewportTopEdge":
            x = vp.x()
            y = vp.y()
            width = vp.width()
        else:  # ViewportBottomEdge
            x = vp.x()
            y = vp.bottom() + 1 - height
            width = vp.width()
        return x, y, value

    # -- 锚点定位 12 方位 --------------------------------------------------
    horizontal = resolved in (
        ElOverlayPlacement.LEFT_START,
        ElOverlayPlacement.LEFT,
        ElOverlayPlacement.LEFT_END,
        ElOverlayPlacement.RIGHT_START,
        ElOverlayPlacement.RIGHT,
        ElOverlayPlacement.RIGHT_END,
    )
    if resolved in (ElOverlayPlacement.TOP_START, ElOverlayPlacement.TOP, ElOverlayPlacement.TOP_END):
        x, y = _top(anchor_rect, width, height, resolved, offset)
    elif resolved in (ElOverlayPlacement.BOTTOM_START, ElOverlayPlacement.BOTTOM, ElOverlayPlacement.BOTTOM_END):
        x, y = _bottom(anchor_rect, width, height, resolved, offset)
    elif resolved in (ElOverlayPlacement.LEFT_START, ElOverlayPlacement.LEFT, ElOverlayPlacement.LEFT_END):
        x, y = _left(anchor_rect, width, height, resolved, offset)
    else:
        x, y = _right(anchor_rect, width, height, resolved, offset)

    # 溢出翻转（优先选空间足够的一侧）
    flipped = _FLIP.get(resolved)
    if viewport is not None and flipped is not None:
        overflow_top = y < viewport.y()
        overflow_bottom = y + height > viewport.bottom() + 1
        overflow_left = x < viewport.x()
        overflow_right = x + width > viewport.right() + 1
        if horizontal:
            if (resolved in (ElOverlayPlacement.LEFT_START, ElOverlayPlacement.LEFT, ElOverlayPlacement.LEFT_END) and overflow_left) or (
                resolved in (ElOverlayPlacement.RIGHT_START, ElOverlayPlacement.RIGHT, ElOverlayPlacement.RIGHT_END) and overflow_right
            ):
                resolved = flipped
                x, y = _right(anchor_rect, width, height, resolved, offset) if resolved in (ElOverlayPlacement.RIGHT_START, ElOverlayPlacement.RIGHT, ElOverlayPlacement.RIGHT_END) else _left(anchor_rect, width, height, resolved, offset)
        else:
            if (resolved in (ElOverlayPlacement.TOP_START, ElOverlayPlacement.TOP, ElOverlayPlacement.TOP_END) and overflow_top) or (
                resolved in (ElOverlayPlacement.BOTTOM_START, ElOverlayPlacement.BOTTOM, ElOverlayPlacement.BOTTOM_END) and overflow_bottom
            ):
                resolved = flipped
                x, y = _bottom(anchor_rect, width, height, resolved, offset) if resolved in (ElOverlayPlacement.BOTTOM_START, ElOverlayPlacement.BOTTOM, ElOverlayPlacement.BOTTOM_END) else _top(anchor_rect, width, height, resolved, offset)

    # 视口收敛（贴边留 8px 或屏幕边界）
    margin = 8
    if viewport is not None:
        max_x = max(viewport.x(), viewport.right() + 1 - width - margin)
        max_y = max(viewport.y(), viewport.bottom() + 1 - height - margin)
        x = min(max(x, viewport.x() + margin), max_x)
        y = min(max(y, viewport.y() + margin), max_y)
    return x, y, resolved.value


def _align_x(anchor, width: int, placement) -> int:
    if placement in (ElOverlayPlacement.TOP_START, ElOverlayPlacement.BOTTOM_START):
        return anchor.x()
    if placement in (ElOverlayPlacement.TOP_END, ElOverlayPlacement.BOTTOM_END):
        return anchor.x() + anchor.width() - width
    return anchor.x() + (anchor.width() - width) // 2


def _align_y(anchor, height: int, placement) -> int:
    if placement in (ElOverlayPlacement.LEFT_START, ElOverlayPlacement.RIGHT_START):
        return anchor.y()
    if placement in (ElOverlayPlacement.LEFT_END, ElOverlayPlacement.RIGHT_END):
        return anchor.y() + anchor.height() - height
    return anchor.y() + (anchor.height() - height) // 2


def _top(anchor, width, height, placement, offset):
    return _align_x(anchor, width, placement), anchor.y() - height - offset


def _bottom(anchor, width, height, placement, offset):
    return _align_x(anchor, width, placement), anchor.y() + anchor.height() + offset


def _left(anchor, width, height, placement, offset):
    return anchor.x() - width - offset, _align_y(anchor, height, placement)


def _right(anchor, width, height, placement, offset):
    return anchor.x() + anchor.width() + offset, _align_y(anchor, height, placement)
