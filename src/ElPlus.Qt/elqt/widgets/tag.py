"""ElTag / ElBadge / ElAvatar —— 标签、徽标与头像。"""

from __future__ import annotations

from PySide6.QtCore import QPointF, QRectF, QSize, Qt
from PySide6.QtGui import QFontMetricsF, QPainterPath, QPen, QPixmap
from PySide6.QtWidgets import QSizePolicy, QWidget

from ..icons import ElIcons
from ..painting import draw_text, make_font, paint_box, rounded_path, to_qcolor
from .base import el_property
from .base_widget import ElWidget
from .enums import ElAvatarShape, ElBadgeType, ElImageFit, ElTagEffect, ElTagType, coerce_enum
from .helpers import tag_colors


class ElTag(ElWidget):
    """标签（对应 ``ElTag`` / ``el-tag``）。"""

    text = el_property("text", "", normalizer=str)
    tag_type = el_property("tag_type", ElTagType.PRIMARY, normalizer=lambda v: coerce_enum(v, ElTagType))
    effect = el_property("effect", ElTagEffect.LIGHT, normalizer=lambda v: coerce_enum(v, ElTagEffect))
    closable = el_property("closable", False, normalizer=bool)
    round_ = el_property("round_", False, normalizer=bool)
    hit = el_property("hit", False, normalizer=bool)

    def __init__(
        self,
        text: str = "",
        *,
        tag_type: ElTagType | str = ElTagType.PRIMARY,
        effect: ElTagEffect | str = ElTagEffect.LIGHT,
        closable: bool = False,
        round_: bool = False,
        hit: bool = False,
        size=None,
        parent=None,
    ) -> None:
        super().__init__(parent)
        from .._signal import ElSignal

        self.click = ElSignal()
        self.close = ElSignal()
        self._text = str(text)
        self._tag_type = coerce_enum(tag_type, ElTagType)
        self._effect = coerce_enum(effect, ElTagEffect)
        self._closable = bool(closable)
        self._round_ = bool(round_)
        self._hit = bool(hit)
        if size is not None:
            self.el_size = size
        self._close_rect = QRectF()
        self.setCursor(Qt.CursorShape.PointingHandCursor)
        self.setSizePolicy(QSizePolicy.Policy.Fixed, QSizePolicy.Policy.Fixed)

    def _font(self):
        return self.make_font("ElTagFontSize", 400)

    def _metrics(self):
        variant = self.size_variant
        height = float(self.token(f"ElTagHeight{variant}"))
        padding = self.token(
            f"ElTagClosablePadding{variant}" if self.closable else f"ElTagPadding{variant}"
        )
        font = self._font()
        metrics = QFontMetricsF(font)
        text_width = metrics.horizontalAdvance(self.text or "")
        gap = float(self.token(f"ElTagCloseGap{variant}")[0]) if self.closable else 0.0
        box = float(self.token(f"ElTagCloseBoxSize{variant}")) if self.closable else 0.0
        width = padding[0] + padding[2] + text_width + (gap + box if self.closable else 0.0)
        return {
            "height": height,
            "padding": padding,
            "font": font,
            "text_width": text_width,
            "gap": gap,
            "box": box,
            "width": width,
        }

    def sizeHint(self) -> QSize:  # noqa: N802
        info = self._metrics()
        return QSize(max(1, int(round(info["width"]))), max(1, int(round(info["height"]))))

    def paint_content(self, painter) -> None:
        info = self._metrics()
        rect = QRectF(self.rect())
        bg, border, fg = tag_colors(self, self.tag_type, self.effect)
        if self.hit and self._hover:
            border = fg
        if not self.isEnabled():
            bg, border, fg = self.color("DisabledBg"), self.color("DisabledBorder"), self.color("DisabledText")
        radius = float(
            self.token("ElTagRadiusRound") if self.round_ else self.token("ElTagRadius")
        )
        border_width = float(self.token("ElTagBorderWidth")[0])
        paint_box(painter, rect, bg=bg, border=border, border_width=border_width, radius=radius)

        pad = info["padding"]
        x = rect.left() + pad[0]
        text_rect = QRectF(x, rect.top(), info["text_width"] + 2, rect.height())
        draw_text(
            painter,
            text_rect,
            self.text or "",
            info["font"],
            fg,
            align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
        )
        self._close_rect = QRectF()
        if self.closable:
            box = info["box"]
            cx = x + info["text_width"] + info["gap"]
            close_rect = QRectF(cx, rect.center().y() - box / 2.0, box, box)
            self._close_rect = close_rect
            icon_size = float(self.token(f"ElTagCloseIconSize{self.size_variant}"))
            center = close_rect.center()
            half = icon_size / 2.0
            pen = QPen(to_qcolor(fg))
            pen.setWidthF(1.4)
            pen.setCapStyle(Qt.PenCapStyle.RoundCap)
            painter.setPen(pen)
            painter.save()
            painter.setClipRect(close_rect)
            painter.drawLine(QPointF(center.x() - half, center.y() - half), QPointF(center.x() + half, center.y() + half))
            painter.drawLine(QPointF(center.x() + half, center.y() - half), QPointF(center.x() - half, center.y() + half))
            painter.restore()

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton and self.isEnabled():
            if self.closable and self._close_rect.contains(event.position()):
                self.close.emit()
            elif self.rect().contains(event.position().toPoint()):
                self.click.emit()
            event.accept()
            return
        super().mouseReleaseEvent(event)


class _BadgeOverlay(QWidget):
    """Badge 的透明绘制层：盖在内容控件之上绘制徽标且不拦截鼠标。"""

    def __init__(self, badge: "ElBadge") -> None:
        super().__init__(badge)
        self._badge = badge
        self.setAttribute(Qt.WidgetAttribute.WA_TransparentForMouseEvents, True)
        self.setAttribute(Qt.WidgetAttribute.WA_NoSystemBackground, True)
        self.setAttribute(Qt.WidgetAttribute.WA_TranslucentBackground, True)

    def paintEvent(self, event) -> None:  # noqa: N802
        from PySide6.QtGui import QPainter

        painter = QPainter(self)
        painter.setRenderHint(QPainter.RenderHint.Antialiasing, True)
        try:
            self._badge._paint_badge(painter, self.rect())
        finally:
            painter.end()


class ElBadge(ElWidget):
    """徽标（对应 ``ElBadge`` / ``el-badge``），可包裹任意内容控件。"""

    value = el_property("value", None)
    max_value = el_property("max_value", 99, normalizer=lambda v: int(v))
    is_dot = el_property("is_dot", False, normalizer=bool)
    hidden = el_property("hidden", False, normalizer=bool)
    show_zero = el_property("show_zero", False, normalizer=bool)
    badge_type = el_property("badge_type", ElBadgeType.DANGER, normalizer=lambda v: coerce_enum(v, ElBadgeType))
    offset_x = el_property("offset_x", 0.0, normalizer=float)
    offset_y = el_property("offset_y", 0.0, normalizer=float)

    def __init__(
        self,
        content: QWidget | None = None,
        *,
        value=None,
        max_value: int = 99,
        is_dot: bool = False,
        hidden: bool = False,
        show_zero: bool = False,
        badge_type: ElBadgeType | str = ElBadgeType.DANGER,
        offset: tuple[float, float] = (0.0, 0.0),
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._value = value
        self._max_value = int(max_value)
        self._is_dot = bool(is_dot)
        self._hidden = bool(hidden)
        self._show_zero = bool(show_zero)
        self._badge_type = coerce_enum(badge_type, ElBadgeType)
        self._offset_x = float(offset[0])
        self._offset_y = float(offset[1])
        self._content: QWidget | None = None
        self._overlay = _BadgeOverlay(self)
        if content is not None:
            self.set_content(content)

    # -- 内容 -------------------------------------------------------------
    def set_content(self, widget: QWidget | None) -> None:
        """设置被包裹的内容控件。"""
        if self._content is not None:
            self._content.setParent(None)
        self._content = widget
        if widget is not None:
            widget.setParent(self)
            widget.show()
        self._overlay.raise_()
        self._layout_children()
        self._refresh()

    @property
    def content(self) -> QWidget | None:
        return self._content

    @property
    def display_value(self) -> str:
        """徽标显示文本（处理 max+ / 0 隐藏）。"""
        if self.is_dot or self.value is None:
            return ""
        raw = self.value
        if isinstance(raw, bool):
            raw = int(raw)
        if isinstance(raw, (int, float)):
            if raw == 0 and not self.show_zero:
                return ""
            if raw > self.max_value:
                return f"{self.max_value}+"
            if isinstance(raw, float) and raw.is_integer():
                return str(int(raw))
        text = str(raw)
        if text == "0" and not self.show_zero:
            return ""
        return text

    @property
    def is_badge_visible(self) -> bool:
        if self.hidden:
            return False
        if self.is_dot:
            return True
        return self.display_value != ""

    # -- 几何 -------------------------------------------------------------
    def _content_rect(self) -> QRectF:
        rect = QRectF(self.rect())
        if self._content is None:
            return rect
        badge_w, badge_h = self._badge_size(font_only=True)
        return rect.adjusted(0, int(badge_h / 2), int(badge_w / 2), 0)

    def _badge_size(self, font_only: bool = False):
        if self.is_dot:
            dot = float(self.token("ElBadgeDotSize"))
            return dot, dot
        height = float(self.token("ElBadgeHeight"))
        text = self.display_value
        if font_only and not text:
            return float(self.token("ElBadgeMinWidth")), height
        font = make_font(
            self.token("ElFontFamily"), float(self.token("ElBadgeFontSize")), 400
        )
        metrics = QFontMetricsF(font)
        padding = self.token("ElBadgePadding")
        width = max(
            float(self.token("ElBadgeMinWidth")),
            metrics.horizontalAdvance(text) + padding[0] + padding[2],
        )
        return width, height

    def _badge_rect(self, local_rect: QRectF) -> QRectF:
        width, height = self._badge_size()
        if self._content is None:
            center = local_rect.center()
            return QRectF(center.x() - width / 2.0, center.y() - height / 2.0, width, height)
        content = self._content_rect()
        cx = content.right() + self.offset_x
        cy = content.top() + self.offset_y
        return QRectF(cx - width / 2.0, cy - height / 2.0, width, height)

    def _layout_children(self) -> None:
        if self._content is not None:
            content_rect = self._content_rect()
            self._content.setGeometry(
                int(round(content_rect.left())),
                int(round(content_rect.top())),
                max(0, int(round(content_rect.width()))),
                max(0, int(round(content_rect.height()))),
            )
        self._overlay.setGeometry(self.rect())
        self._overlay.raise_()

    def resizeEvent(self, event) -> None:  # noqa: N802
        super().resizeEvent(event)
        self._layout_children()

    def _refresh(self) -> None:
        self._layout_children()
        super()._refresh()

    def sizeHint(self) -> QSize:  # noqa: N802
        badge_w, badge_h = self._badge_size(font_only=True)
        if self._content is not None:
            hint = self._content.sizeHint()
            return QSize(
                hint.width() + int(badge_w / 2),
                hint.height() + int(badge_h / 2),
            )
        if self.is_badge_visible:
            return QSize(int(round(badge_w)), int(round(badge_h)))
        return QSize(0, 0)

    def paint_content(self, painter) -> None:
        # 无内容时徽标直接画在本体上；有内容时由透明覆盖层绘制（保证盖在内容之上）
        if self._content is None:
            self._paint_badge(painter, self.rect())

    def _paint_badge(self, painter, local_rect) -> None:
        if not self.is_badge_visible:
            return
        rect = self._badge_rect(QRectF(local_rect))
        token = self.badge_type.value
        bg = self.color(token)
        fg = self.color("White")
        radius = float(self.token("ElBadgeRadius"))
        if self.is_dot:
            painter.setPen(Qt.PenStyle.NoPen)
            painter.setBrush(to_qcolor(bg))
            painter.drawEllipse(rect)
            return
        paint_box(painter, rect, bg=bg, radius=radius)
        text = self.display_value
        font = make_font(
            self.token("ElFontFamily"), float(self.token("ElBadgeFontSize")), 400
        )
        draw_text(painter, rect, text, font, fg, align=Qt.AlignmentFlag.AlignCenter)


class ElAvatar(ElWidget):
    """头像（对应 ``ElAvatar`` / ``el-avatar``）。"""

    shape = el_property("shape", ElAvatarShape.CIRCLE, normalizer=lambda v: coerce_enum(v, ElAvatarShape))
    icon = el_property("icon", None, normalizer=lambda v: ElIcons.get(v) if v is not None else None)
    fit = el_property("fit", ElImageFit.COVER, normalizer=lambda v: coerce_enum(v, ElImageFit))
    alt = el_property("alt", "", normalizer=str)

    def __init__(
        self,
        *,
        shape: ElAvatarShape | str = ElAvatarShape.CIRCLE,
        icon: str | None = None,
        source=None,
        fit: ElImageFit | str = ElImageFit.COVER,
        alt: str = "",
        size=None,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._shape = coerce_enum(shape, ElAvatarShape)
        self._icon = ElIcons.get(icon) if icon is not None else None
        self._source = source
        self._fit = coerce_enum(fit, ElImageFit)
        self._alt = str(alt)
        self._pixmap: QPixmap | None = None
        if size is not None:
            self.el_size = size
        self.setSizePolicy(QSizePolicy.Policy.Fixed, QSizePolicy.Policy.Fixed)
        self._reload_source()

    @property
    def source(self):
        return self._source

    @source.setter
    def source(self, value) -> None:
        self._source = value
        self._reload_source()
        self._refresh()

    def _reload_source(self) -> None:
        self._pixmap = None
        if isinstance(self.source, QPixmap):
            self._pixmap = self.source
        elif isinstance(self.source, str) and self.source:
            pixmap = QPixmap(self.source)
            if not pixmap.isNull():
                self._pixmap = pixmap

    def _avatar_size(self) -> float:
        return float(self.token(f"ElAvatarSize{self.size_variant}"))

    def sizeHint(self) -> QSize:  # noqa: N802
        side = max(1, int(round(self._avatar_size())))
        return QSize(side, side)

    def paint_content(self, painter) -> None:
        rect = QRectF(self.rect())
        side = min(rect.width(), rect.height())
        if self.shape == ElAvatarShape.CIRCLE:
            radius = side / 2.0
        else:
            radius = float(self.token("ElAvatarRadiusSquare"))
        path = rounded_path(rect, radius)
        painter.fillPath(path, to_qcolor(self.color("Fill")))
        if self._pixmap is not None and not self._pixmap.isNull():
            painter.save()
            painter.setClipPath(path)
            self._draw_pixmap(painter, rect)
            painter.restore()
            return
        if self.icon:
            icon_size = side * 0.5
            icon_rect = QRectF(0, 0, icon_size, icon_size)
            icon_rect.moveCenter(rect.center())
            ElIcons.paint(painter, icon_rect, self.icon, self.color("TextSecondary"))
            return
        if self.alt:
            font = make_font(
                self.token("ElFontFamily"),
                float(self.token(f"ElAvatarFontSize{self.size_variant}")),
                400,
            )
            draw_text(painter, rect, self.alt, font, self.color("TextPlaceholder"), align=Qt.AlignmentFlag.AlignCenter)

    def _draw_pixmap(self, painter, rect: QRectF) -> None:
        pixmap = self._pixmap
        pw, ph = pixmap.width(), pixmap.height()
        if pw <= 0 or ph <= 0:
            return
        rw, rh = rect.width(), rect.height()
        fit = self.fit
        if fit == ElImageFit.FILL:
            painter.drawPixmap(rect, pixmap, QRectF(pixmap.rect()))
            return
        if fit == ElImageFit.CONTAIN:
            scale = min(rw / pw, rh / ph)
        elif fit == ElImageFit.COVER:
            scale = max(rw / pw, rh / ph)
        elif fit == ElImageFit.NONE:
            scale = 1.0
        else:  # ScaleDown
            scale = min(1.0, min(rw / pw, rh / ph))
        dw, dh = pw * scale, ph * scale
        target = QRectF(
            rect.center().x() - dw / 2.0, rect.center().y() - dh / 2.0, dw, dh
        )
        painter.drawPixmap(target, pixmap, QRectF(pixmap.rect()))
