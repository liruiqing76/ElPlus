"""QPainter 绘制辅助：圆角背景 / 边框 / 文本 / 字体构造。"""

from __future__ import annotations

from .color import ElColor
from .icons import ElIcons


def to_qcolor(color, alpha: int | None = None):
    """ElColor / 十六进制字符串 → QColor。"""
    from PySide6.QtGui import QColor

    resolved = ElColor.coerce(color)
    if alpha is not None:
        resolved = resolved.with_alpha(alpha)
    return QColor(resolved.r, resolved.g, resolved.b, resolved.a)


def rounded_path(rect, radius: float):
    """构造圆角矩形路径（半径自动钳制到短边一半）。"""
    from PySide6.QtCore import QRectF
    from PySide6.QtGui import QPainterPath

    rect = QRectF(rect)
    limit = min(rect.width(), rect.height()) / 2.0
    r = max(0.0, min(float(radius), limit))
    path = QPainterPath()
    if r <= 0.0:
        path.addRect(rect)
    else:
        path.addRoundedRect(rect, r, r)
    return path


def paint_box(painter, rect, *, bg=None, border=None, border_width: float = 1.0, radius: float = 0.0) -> None:
    """绘制圆角背景与内描边（边框完整落在 rect 内，对齐 WPF Border 行为）。"""
    from PySide6.QtCore import QRectF, Qt
    from PySide6.QtGui import QPen

    rect = QRectF(rect)
    if bg is not None:
        painter.fillPath(rounded_path(rect, radius), to_qcolor(bg))
    if border is not None and border_width > 0:
        half = border_width / 2.0
        inner = rect.adjusted(half, half, -half, -half)
        if inner.width() > 0 and inner.height() > 0:
            pen = QPen(to_qcolor(border))
            pen.setWidthF(float(border_width))
            painter.setPen(pen)
            painter.setBrush(Qt.BrushStyle.NoBrush)
            painter.drawPath(rounded_path(inner, max(0.0, radius - half)))


def make_font(
    family_stack: str,
    size_px: float,
    weight: int = 400,
    *,
    italic: bool = False,
    underline: bool = False,
    strike_out: bool = False,
):
    """按字体族栈与像素字号构造 QFont（weight 用 300~700 数值，对应 Qt5 字重习惯）。"""
    from PySide6.QtGui import QFont

    weight_map = {
        100: QFont.Weight.Thin,
        200: QFont.Weight.ExtraLight,
        300: QFont.Weight.Light,
        400: QFont.Weight.Normal,
        500: QFont.Weight.Medium,
        600: QFont.Weight.DemiBold,
        700: QFont.Weight.Bold,
        800: QFont.Weight.ExtraBold,
        900: QFont.Weight.Black,
    }
    font = QFont()
    families = [part.strip() for part in str(family_stack).split(",") if part.strip()]
    if families:
        font.setFamilies(families)
    font.setPixelSize(max(1, int(round(float(size_px)))))
    numeric_weight = int(weight)
    chosen = QFont.Weight.Normal
    for threshold in sorted(weight_map):
        if numeric_weight >= threshold:
            chosen = weight_map[threshold]
    font.setWeight(chosen)
    font.setItalic(bool(italic))
    font.setUnderline(bool(underline))
    font.setStrikeOut(bool(strike_out))
    return font


def text_width(text: str, font) -> float:
    from PySide6.QtGui import QFontMetricsF

    return QFontMetricsF(font).horizontalAdvance(text)


def draw_text(
    painter,
    rect,
    text: str,
    font,
    color,
    *,
    align=None,
    elide: bool = False,
    margin: float = 0.0,
) -> None:
    """在矩形内绘制单行文本。"""
    from PySide6.QtCore import QRectF, Qt
    from PySide6.QtGui import QFontMetricsF

    if align is None:
        align = Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter
    rect = QRectF(rect)
    if margin:
        rect = rect.adjusted(margin, 0, -margin, 0)
    if elide and text:
        metrics = QFontMetricsF(font)
        text = metrics.elidedText(text, Qt.TextElideMode.ElideRight, rect.width())
    painter.setFont(font)
    painter.setPen(to_qcolor(color))
    painter.drawText(rect, align, text)


def draw_icon(painter, rect, name: str, color) -> None:
    """在矩形内居中绘制图标。"""
    ElIcons.paint(painter, rect, name, color)
