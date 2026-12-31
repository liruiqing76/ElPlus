"""ElCard / ElAlert / ElEmpty / ElResult —— 容器与状态展示组件。"""

from __future__ import annotations

from PySide6.QtCore import QPointF, QRectF, QSize, Qt
from PySide6.QtGui import QFontMetricsF, QPen, QPixmap
from PySide6.QtWidgets import QSizePolicy, QVBoxLayout, QWidget

from .._signal import ElSignal
from ..icons import ElIcons
from ..painting import draw_text, make_font, paint_box, to_qcolor
from ..theme import ElTheme
from .base import el_property
from .base_widget import ElWidget
from .enums import ElAlertEffect, ElAlertType, ElCardShadow, coerce_enum
from .helpers import normalize_type_name, type_token


class ElCard(ElWidget):
    """卡片（对应 ``ElCard`` / ``el-card``）。"""

    shadow = el_property(
        "shadow", ElCardShadow.ALWAYS, normalizer=lambda v: coerce_enum(v, ElCardShadow), refresh=False
    )

    def __init__(
        self,
        header: str = "",
        *,
        shadow: ElCardShadow | str = ElCardShadow.ALWAYS,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._header = str(header or "")
        self._shadow = coerce_enum(shadow, ElCardShadow)
        self._layout = QVBoxLayout(self)
        self._layout.setSpacing(0)
        self._update_margins()
        self._update_shadow()

    # -- 头部 / 阴影 / 内容 -----------------------------------------------
    @property
    def header(self) -> str:
        return self._header

    @header.setter
    def header(self, value: str) -> None:
        self._header = str(value or "")
        self._update_margins()
        self._refresh()

    @property
    def shadow(self) -> ElCardShadow:
        return self._shadow

    @shadow.setter
    def shadow(self, value) -> None:
        self._shadow = coerce_enum(value, ElCardShadow)
        self._update_shadow()
        self._refresh()

    def add(self, widget: QWidget) -> QWidget:
        self._layout.addWidget(widget)
        return widget

    def add_layout(self, layout) -> None:
        self._layout.addLayout(layout)

    @property
    def body_layout(self) -> QVBoxLayout:
        return self._layout

    def _header_font(self):
        return self.make_font(
            "ElCardHeaderFontSize", int(self.token("ElCardHeaderFontWeight"))
        )

    def _header_height(self) -> float:
        if not self._header:
            return 0.0
        pad = self.token("ElCardHeaderPadding")
        font = self._header_font()
        metrics = QFontMetricsF(font)
        bottom = float(self.token("ElCardHeaderBorderThickness")[3])
        return metrics.height() + pad[1] + pad[3] + bottom

    def _update_margins(self) -> None:
        pad = ElTheme.token("ElCardPadding")
        header_h = self._header_height()
        self._layout.setContentsMargins(
            int(round(pad[0])),
            int(round((pad[1] if not self._header else 0.0) + header_h)),
            int(round(pad[2])),
            int(round(pad[3])),
        )

    def _update_shadow(self) -> None:
        enabled = self._shadow == ElCardShadow.ALWAYS or (
            self._shadow == ElCardShadow.HOVER and self._hover
        )
        if not enabled:
            self.setGraphicsEffect(None)
            return
        from PySide6.QtGui import QColor
        from PySide6.QtWidgets import QGraphicsDropShadowEffect

        token = "ElCardShadowHover" if self._shadow == ElCardShadow.HOVER else "ElCardShadow"
        spec = ElTheme.token(token)
        effect = QGraphicsDropShadowEffect(self)
        effect.setBlurRadius(float(spec["blur"]))
        effect.setOffset(0.0, float(spec["depth"]))
        color = spec["color"]
        effect.setColor(QColor(color.r, color.g, color.b, int(round(float(spec["opacity"]) * 255))))
        self.setGraphicsEffect(effect)

    def _on_theme_changed(self) -> None:
        self._update_margins()
        self._update_shadow()
        super()._on_theme_changed()

    def enterEvent(self, event) -> None:  # noqa: N802
        super().enterEvent(event)
        if self._shadow == ElCardShadow.HOVER:
            self._update_shadow()

    def leaveEvent(self, event) -> None:  # noqa: N802
        super().leaveEvent(event)
        if self._shadow == ElCardShadow.HOVER:
            self._update_shadow()

    def paint_content(self, painter) -> None:
        rect = QRectF(self.rect())
        radius = float(self.token("ElCardRadius"))
        border_width = float(self.token("ElCardBorderWidth")[0])
        paint_box(
            painter,
            rect,
            bg=self.color("BgBase"),
            border=self.color("BorderLight"),
            border_width=border_width,
            radius=radius,
        )
        if self._header:
            pad = self.token("ElCardHeaderPadding")
            font = self._header_font()
            metrics = QFontMetricsF(font)
            header_h = self._header_height()
            text_rect = QRectF(
                pad[0], pad[1], max(0.0, rect.width() - pad[0] - pad[2]), metrics.height()
            )
            draw_text(
                painter,
                text_rect,
                self._header,
                font,
                self.color("TextPrimary"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
            bottom = float(self.token("ElCardHeaderBorderThickness")[3])
            if bottom > 0:
                pen = QPen(to_qcolor(self.color("BorderLight")))
                pen.setWidthF(bottom)
                painter.setPen(pen)
                y = header_h - bottom / 2.0
                painter.drawLine(QPointF(rect.left(), y), QPointF(rect.right(), y))


_ALERT_ICONS = {
    "Success": "success-filled",
    "Warning": "warning-filled",
    "Info": "info-filled",
    "Error": "circle-close-filled",
}


class ElAlert(ElWidget):
    """提示条（对应 ``ElAlert`` / ``el-alert``）。"""

    title = el_property("title", "", normalizer=str)
    description = el_property("description", "", normalizer=str)
    alert_type = el_property(
        "alert_type", ElAlertType.INFO, normalizer=lambda v: coerce_enum(v, ElAlertType)
    )
    effect = el_property(
        "effect", ElAlertEffect.LIGHT, normalizer=lambda v: coerce_enum(v, ElAlertEffect)
    )
    show_icon = el_property("show_icon", False, normalizer=bool)
    closable = el_property("closable", False, normalizer=bool)
    close_text = el_property("close_text", "", normalizer=str)
    icon = el_property("icon", None, normalizer=lambda v: ElIcons.get(v) if v is not None else None)
    center = el_property("center", False, normalizer=bool)

    def __init__(
        self,
        title: str = "",
        *,
        alert_type: ElAlertType | str = ElAlertType.INFO,
        effect: ElAlertEffect | str = ElAlertEffect.LIGHT,
        description: str = "",
        show_icon: bool = False,
        closable: bool = False,
        close_text: str = "",
        icon: str | None = None,
        center: bool = False,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self.close = ElSignal()
        self._title = str(title or "")
        self._description = str(description or "")
        self._alert_type = coerce_enum(alert_type, ElAlertType)
        self._effect = coerce_enum(effect, ElAlertEffect)
        self._show_icon = bool(show_icon)
        self._closable = bool(closable)
        self._close_text = str(close_text or "")
        self._icon = ElIcons.get(icon) if icon is not None else None
        self._center = bool(center)
        self._close_rect = QRectF()
        policy = QSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Preferred)
        policy.setHeightForWidth(True)
        self.setSizePolicy(policy)

    # -- 颜色 -------------------------------------------------------------
    def _type_token(self) -> str:
        name = normalize_type_name(self.alert_type.value)
        token = type_token(self, name)
        return token or "Info"

    def _icon_name(self) -> str | None:
        if not self.show_icon:
            return None
        if self._icon:
            return self._icon
        return _ALERT_ICONS.get(self._alert_type.value)

    def _colors(self):
        token = self._type_token()
        if self.effect == ElAlertEffect.DARK:
            return self.color(token), self.color("White")
        return self.color(f"{token}Light9"), self.color(token)

    # -- 几何 -------------------------------------------------------------
    def _measure(self, width: float | None = None):
        pad = self.token("ElAlertPadding")
        font = self.make_font("ElAlertFontSize", 400)
        title_metrics = QFontMetricsF(font)
        desc_font = self.make_font("ElAlertDescriptionFontSize", 400)
        desc_metrics = QFontMetricsF(desc_font)
        icon_name = self._icon_name()
        icon_size = float(self.token("ElAlertIconSize")) if icon_name else 0.0
        icon_gap = float(self.token("ElAlertIconGap")[2]) if icon_name else 0.0
        close_size = float(self.token("ElAlertCloseSize")) if self.closable else 0.0
        close_gap = float(self.token("ElAlertCloseGap")[0]) if self.closable else 0.0
        close_font = self.make_font("ElAlertFontSize", 400)
        close_text_width = (
            QFontMetricsF(close_font).horizontalAdvance(self.close_text) if self.close_text else 0.0
        )
        close_width = max(close_size, close_text_width)

        inner_width = None
        if width is not None:
            inner_width = max(
                10.0,
                width - pad[0] - pad[2] - (icon_size + icon_gap if icon_name else 0.0) - (close_gap + close_width if self.closable else 0.0),
            )
        title_w = title_metrics.horizontalAdvance(self.title)
        desc_w = desc_metrics.horizontalAdvance(self.description)
        content_w = max(title_w, desc_w if not inner_width else min(desc_w, inner_width))
        if inner_width is not None:
            content_w = max(0.0, min(max(title_w, desc_w), inner_width))
        else:
            content_w = max(title_w, desc_w)
        desc_gap = float(self.token("ElAlertDescriptionGap")[1]) if self.description else 0.0
        desc_h = 0.0
        if self.description:
            if inner_width is not None:
                desc_h = desc_metrics.boundingRect(
                    QRectF(0, 0, max(1.0, inner_width), 100000.0),
                    int(Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignTop | Qt.TextFlag.TextWordWrap),
                    self.description,
                ).height()
            else:
                desc_h = desc_metrics.height()
        text_h = title_metrics.height() + desc_gap + desc_h
        content_h = max(text_h, icon_size, close_size)
        total_w = (
            pad[0] + pad[2]
            + (icon_size + icon_gap if icon_name else 0.0)
            + content_w
            + (close_gap + close_width if self.closable else 0.0)
        )
        total_h = content_h + pad[1] + pad[3]
        return {
            "pad": pad,
            "font": font,
            "desc_font": desc_font,
            "title_metrics": title_metrics,
            "desc_metrics": desc_metrics,
            "icon_name": icon_name,
            "icon_size": icon_size,
            "icon_gap": icon_gap,
            "close_size": close_size,
            "close_gap": close_gap,
            "close_font": close_font,
            "close_text_width": close_text_width,
            "close_width": close_width,
            "inner_width": inner_width,
            "content_w": content_w,
            "desc_gap": desc_gap,
            "desc_h": desc_h,
            "total_w": total_w,
            "total_h": total_h,
        }

    def hasHeightForWidth(self) -> bool:  # noqa: N802
        return True

    def heightForWidth(self, width: int) -> int:  # noqa: N802
        return int(round(self._measure(float(width))["total_h"]))

    def sizeHint(self) -> QSize:  # noqa: N802
        info = self._measure(None)
        return QSize(int(round(info["total_w"])), int(round(info["total_h"])))

    def paint_content(self, painter) -> None:
        rect = QRectF(self.rect())
        info = self._measure(rect.width())
        bg, fg = self._colors()
        paint_box(
            painter,
            rect,
            bg=bg,
            border=None,
            border_width=0,
            radius=float(self.token("ElAlertRadius")),
        )
        pad = info["pad"]
        x = rect.left() + pad[0]
        center_y = rect.center().y()
        if info["icon_name"]:
            icon_size = info["icon_size"]
            icon_rect = QRectF(x, center_y - icon_size / 2.0, icon_size, icon_size)
            ElIcons.paint(painter, icon_rect, info["icon_name"], fg)
            x += icon_size + info["icon_gap"]
        right = rect.right() - pad[2]
        if self.closable:
            close_w = info["close_width"]
            close_rect = QRectF(right - close_w, center_y - info["close_size"] / 2.0, close_w, info["close_size"])
            self._close_rect = close_rect
            right -= close_w + info["close_gap"]
            if self.close_text:
                draw_text(
                    painter,
                    close_rect,
                    self.close_text,
                    info["close_font"],
                    fg,
                    align=Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter,
                )
            else:
                icon_size = info["close_size"]
                ElIcons.paint(
                    painter,
                    QRectF(close_rect.right() - icon_size, center_y - icon_size / 2.0, icon_size, icon_size),
                    "close",
                    fg,
                )
        else:
            self._close_rect = QRectF()
        content_w = max(0.0, right - x)
        y = rect.top() + pad[1]
        title_metrics = info["title_metrics"]
        align_h = Qt.AlignmentFlag.AlignHCenter if self.center else Qt.AlignmentFlag.AlignLeft
        if self.title:
            title_rect = QRectF(x, y, content_w, title_metrics.height())
            draw_text(
                painter,
                title_rect,
                self.title,
                info["font"],
                fg,
                align=align_h | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
        y += title_metrics.height() + info["desc_gap"]
        if self.description:
            painter.setFont(info["desc_font"])
            painter.setPen(to_qcolor(fg))
            desc_rect = QRectF(x, y, content_w, max(info["desc_h"], 1.0))
            flags = int(
                (Qt.AlignmentFlag.AlignHCenter if self.center else Qt.AlignmentFlag.AlignLeft)
                | Qt.AlignmentFlag.AlignTop
                | Qt.TextFlag.TextWordWrap
            )
            painter.drawText(desc_rect, flags, self.description)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if (
            self.closable
            and event.button() == Qt.MouseButton.LeftButton
            and self._close_rect.contains(event.position())
        ):
            self.close.emit()
            self.hide()
            event.accept()
            return
        super().mouseReleaseEvent(event)


class ElEmpty(ElWidget):
    """空状态（对应 ``ElEmpty`` / ``el-empty``）。"""

    description = el_property("description", None)
    image = el_property("image", None, refresh=False)
    image_size = el_property("image_size", None, normalizer=lambda v: float(v))
    image_stretch = el_property("image_stretch", "Uniform", normalizer=str)

    def __init__(
        self,
        description: str | None = None,
        *,
        image=None,
        image_size: float | None = None,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._description = description
        self._image = image
        self._image_size = float(image_size) if image_size is not None else None
        self._image_stretch = "Uniform"
        self._content: QWidget | None = None
        self._content_rect = QRectF()
        self.setSizePolicy(QSizePolicy.Policy.Preferred, QSizePolicy.Policy.Preferred)

    @property
    def text(self) -> str:
        """描述文案（默认取当前语言包 ``el.common.empty``）。"""
        if self._description is not None:
            return str(self._description)
        return self.locale_text("el.common.empty")

    def set_description(self, value: str | None) -> None:
        self._description = value
        self._refresh()

    @property
    def description_text(self) -> str:
        return self.text

    def set_content(self, widget: QWidget | None) -> None:
        """设置底部操作区控件（Element Plus 默认插槽）。"""
        if self._content is not None:
            self._content.setParent(None)
        self._content = widget
        if widget is not None:
            widget.setParent(self)
            widget.show()
        self._layout_content()
        self._refresh()

    def add(self, widget: QWidget) -> QWidget:
        self.set_content(widget)
        return widget

    def set_image(self, value) -> None:
        self._image = value
        self._refresh()

    def _illustration_size(self) -> float:
        if self._image is not None:
            return float(self._image_size if self._image_size is not None else self.image_size_token())
        return float(self.token("ElEmptyIllustrationSize"))

    def image_size_token(self) -> float:
        return float(self.token("ElEmptyImageSize"))

    def _pixmap(self) -> QPixmap | None:
        if isinstance(self._image, QPixmap):
            return self._image
        if isinstance(self._image, str) and self._image:
            pixmap = QPixmap(self._image)
            return None if pixmap.isNull() else pixmap
        return None

    def _font(self):
        return self.make_font("ElEmptyDescriptionFontSize", 400)

    def _sections(self, width: float):
        pad = self.token("ElEmptyPadding")
        illus = self._illustration_size()
        desc_gap = float(self.token("ElEmptyDescriptionGap")[1])
        extra_gap = float(self.token("ElEmptyExtraGap")[1])
        font = self._font()
        metrics = QFontMetricsF(font)
        desc_w = metrics.horizontalAdvance(self.text)
        desc_h = metrics.height()
        content_h = 0.0
        content_w = 0.0
        if self._content is not None:
            hint = self._content.sizeHint()
            content_h = float(hint.height())
            content_w = float(hint.width())
        total_h = pad[1] + illus + desc_gap + desc_h + (extra_gap + content_h if self._content is not None else 0.0) + pad[3]
        total_w = max(illus, desc_w, content_w) + pad[0] + pad[2]
        return {
            "pad": pad,
            "illus": illus,
            "desc_gap": desc_gap,
            "extra_gap": extra_gap,
            "font": font,
            "metrics": metrics,
            "desc_w": desc_w,
            "desc_h": desc_h,
            "content_h": content_h,
            "total_h": total_h,
            "total_w": total_w,
        }

    def sizeHint(self) -> QSize:  # noqa: N802
        info = self._sections(0)
        return QSize(int(round(max(160.0, info["total_w"]))), int(round(info["total_h"])))

    def _layout_content(self) -> None:
        if self._content is None:
            self._content_rect = QRectF()
            return
        rect = QRectF(self.rect())
        info = self._sections(rect.width())
        hint = self._content.sizeHint()
        x = rect.center().x() - hint.width() / 2.0
        y = rect.top() + info["pad"][1] + info["illus"] + info["desc_gap"] + info["desc_h"] + info["extra_gap"]
        self._content_rect = QRectF(x, y, hint.width(), hint.height())
        self._content.setGeometry(
            int(round(x)), int(round(y)), int(hint.width()), int(hint.height())
        )

    def resizeEvent(self, event) -> None:  # noqa: N802
        super().resizeEvent(event)
        self._layout_content()

    def paint_content(self, painter) -> None:
        rect = QRectF(self.rect())
        info = self._sections(rect.width())
        pad = info["pad"]
        illus = info["illus"]
        cx = rect.center().x()
        top = rect.top() + pad[1]
        image_rect = QRectF(cx - illus / 2.0, top, illus, illus)
        pixmap = self._pixmap()
        if pixmap is not None:
            scaled = pixmap.scaled(
                int(round(illus)),
                int(round(illus)),
                Qt.AspectRatioMode.KeepAspectRatio,
                Qt.TransformationMode.SmoothTransformation,
            )
            target = QRectF(scaled.width(), scaled.height(), scaled.width(), scaled.height())
            target.moveCenter(image_rect.center())
            painter.drawPixmap(target.topLeft(), scaled)
        else:
            # 默认插画：浅色圆角框 + 内嵌盒形图标
            paint_box(
                painter,
                image_rect,
                bg=self.color("FillLight"),
                border=self.color("BorderLight"),
                border_width=1.0,
                radius=float(self.token("ElCornerRadiusLarge")),
            )
            icon_size = float(self.token("ElEmptyIllustrationIconSize"))
            icon_rect = QRectF(0, 0, icon_size, icon_size)
            icon_rect.moveCenter(image_rect.center())
            ElIcons.paint(painter, icon_rect, "box", self.color("TextPlaceholder"))
        desc_top = top + illus + info["desc_gap"]
        draw_text(
            painter,
            QRectF(rect.left() + pad[0], desc_top, max(0.0, rect.width() - pad[0] - pad[2]), info["desc_h"]),
            self.text,
            info["font"],
            self.color("TextSecondary"),
            align=Qt.AlignmentFlag.AlignHCenter | Qt.AlignmentFlag.AlignVCenter,
        )


_RESULT_ICONS = {
    "Success": ("circle-check-filled", "Success"),
    "Warning": ("warning-filled", "Warning"),
    "Info": ("info-filled", "Info"),
    "Error": ("circle-close-filled", "Danger"),
}


class ElResult(ElWidget):
    """结果页（对应 ``ElResult`` / ``el-result``）。"""

    result_icon = el_property(
        "result_icon", "Info", normalizer=lambda v: normalize_type_name(v) if v is not None else "Info"
    )
    custom_icon = el_property(
        "custom_icon", None, normalizer=lambda v: ElIcons.get(v) if v is not None else None
    )
    title = el_property("title", "", normalizer=str)
    sub_title = el_property("sub_title", "", normalizer=str)

    def __init__(
        self,
        title: str = "",
        *,
        result_icon: str = "Info",
        custom_icon: str | None = None,
        sub_title: str = "",
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._result_icon = normalize_type_name(result_icon)
        if self._result_icon not in _RESULT_ICONS:
            self._result_icon = "Info"
        self._custom_icon = ElIcons.get(custom_icon) if custom_icon is not None else None
        self._title = str(title or "")
        self._sub_title = str(sub_title or "")
        self._content: QWidget | None = None
        self.setSizePolicy(QSizePolicy.Policy.Preferred, QSizePolicy.Policy.Preferred)

    def set_content(self, widget: QWidget | None) -> None:
        if self._content is not None:
            self._content.setParent(None)
        self._content = widget
        if widget is not None:
            widget.setParent(self)
            widget.show()
        self._layout_content()
        self._refresh()

    def add(self, widget: QWidget) -> QWidget:
        self.set_content(widget)
        return widget

    def _fonts(self):
        title_font = self.make_font("ElResultTitleFontSize", 600)
        subtitle_font = self.make_font("ElResultSubtitleFontSize", 400)
        return title_font, subtitle_font

    def _sections(self):
        pad = self.token("ElResultPadding")
        icon_size = float(self.token("ElResultIconSize"))
        title_gap = float(self.token("ElResultTitleGap")[1])
        subtitle_gap = float(self.token("ElResultSubtitleGap")[1])
        extra_gap = float(self.token("ElResultExtraGap")[1])
        title_font, subtitle_font = self._fonts()
        title_metrics = QFontMetricsF(title_font)
        subtitle_metrics = QFontMetricsF(subtitle_font)
        blocks = [icon_size]
        if self.title:
            blocks.append(title_gap + title_metrics.height())
        if self.sub_title:
            blocks.append(subtitle_gap + subtitle_metrics.height())
        content_h = 0.0
        content_w = 0.0
        if self._content is not None:
            hint = self._content.sizeHint()
            content_h = float(hint.height())
            content_w = float(hint.width())
            blocks.append(extra_gap + content_h)
        total_h = sum(blocks) + pad[1] + pad[3]
        width_text = max(
            title_metrics.horizontalAdvance(self.title) if self.title else 0.0,
            subtitle_metrics.horizontalAdvance(self.sub_title) if self.sub_title else 0.0,
        )
        total_w = max(icon_size, width_text, content_w) + pad[0] + pad[2]
        return {
            "pad": pad,
            "icon_size": icon_size,
            "title_gap": title_gap,
            "subtitle_gap": subtitle_gap,
            "extra_gap": extra_gap,
            "title_font": title_font,
            "subtitle_font": subtitle_font,
            "title_metrics": title_metrics,
            "subtitle_metrics": subtitle_metrics,
            "content_h": content_h,
            "total_h": total_h,
            "total_w": total_w,
        }

    def sizeHint(self) -> QSize:  # noqa: N802
        info = self._sections()
        return QSize(int(round(max(160.0, info["total_w"]))), int(round(info["total_h"])))

    def _layout_content(self) -> None:
        if self._content is None:
            return
        rect = QRectF(self.rect())
        info = self._sections()
        # 内容整体在控件内垂直居中
        offset_y = rect.top() + max(info["pad"][1], (rect.height() - (info["total_h"] - info["pad"][1] - info["pad"][3])) / 2.0)
        y = offset_y + info["icon_size"]
        if self.title:
            y += info["title_gap"] + info["title_metrics"].height()
        if self.sub_title:
            y += info["subtitle_gap"] + info["subtitle_metrics"].height()
        y += info["extra_gap"]
        hint = self._content.sizeHint()
        x = rect.center().x() - hint.width() / 2.0
        self._content.setGeometry(int(round(x)), int(round(y)), int(hint.width()), int(hint.height()))

    def resizeEvent(self, event) -> None:  # noqa: N802
        super().resizeEvent(event)
        self._layout_content()

    def paint_content(self, painter) -> None:
        rect = QRectF(self.rect())
        info = self._sections()
        offset_y = rect.top() + max(info["pad"][1], (rect.height() - (info["total_h"] - info["pad"][1] - info["pad"][3])) / 2.0)
        cx = rect.center().x()
        icon_size = info["icon_size"]
        icon_name, color_token = _RESULT_ICONS[self._result_icon]
        if self._custom_icon:
            icon_name = self._custom_icon
        icon_rect = QRectF(cx - icon_size / 2.0, offset_y, icon_size, icon_size)
        ElIcons.paint(painter, icon_rect, icon_name, self.color(color_token))
        y = offset_y + icon_size
        if self.title:
            y += info["title_gap"]
            draw_text(
                painter,
                QRectF(rect.left() + info["pad"][0], y, max(0.0, rect.width() - info["pad"][0] - info["pad"][2]), info["title_metrics"].height()),
                self.title,
                info["title_font"],
                self.color("TextPrimary"),
                align=Qt.AlignmentFlag.AlignHCenter | Qt.AlignmentFlag.AlignVCenter,
            )
            y += info["title_metrics"].height()
        if self.sub_title:
            y += info["subtitle_gap"]
            draw_text(
                painter,
                QRectF(rect.left() + info["pad"][0], y, max(0.0, rect.width() - info["pad"][0] - info["pad"][2]), info["subtitle_metrics"].height()),
                self.sub_title,
                info["subtitle_font"],
                self.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignHCenter | Qt.AlignmentFlag.AlignVCenter,
            )


class ElNoticeBar(ElWidget):
    """单行公告条（对应 ``ElNoticeBar``）。"""

    text = el_property("text", "", normalizer=str)
    notice_type = el_property(
        "notice_type", ElAlertType.INFO, normalizer=lambda v: coerce_enum(v, ElAlertType)
    )
    show_icon = el_property("show_icon", True, normalizer=bool)
    closable = el_property("closable", False, normalizer=bool)

    def __init__(
        self,
        text: str = "",
        *,
        notice_type: ElAlertType | str = ElAlertType.INFO,
        show_icon: bool = True,
        closable: bool = False,
        size=None,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self.close = ElSignal()
        self._text = str(text or "")
        self._notice_type = coerce_enum(notice_type, ElAlertType)
        self._show_icon = bool(show_icon)
        self._closable = bool(closable)
        if size is not None:
            self.el_size = size
        self._close_rect = QRectF()
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Fixed)
        self.setCursor(Qt.CursorShape.ArrowCursor)

    def _type_token(self) -> str:
        name = normalize_type_name(self.notice_type.value)
        token = type_token(self, name)
        return token or "Info"

    def _icon_name(self) -> str | None:
        if not self._show_icon:
            return None
        return _ALERT_ICONS.get(self._notice_type.value, "info-filled")

    def _metrics(self):
        variant = self.size_variant
        height = float(self.token(f"ElNoticeBarHeight{variant}"))
        pad = self.token(f"ElNoticeBarPadding{variant}")
        font = self.make_font(f"ElNoticeBarFontSize{variant}", 400)
        icon_name = self._icon_name()
        icon_size = float(self.token("ElNoticeBarIconSize")) if icon_name else 0.0
        icon_gap = float(self.token("ElNoticeBarIconGap")[2]) if icon_name else 0.0
        close_size = float(self.token("ElNoticeBarCloseSize")) if self.closable else 0.0
        close_gap = float(self.token("ElNoticeBarCloseGap")[0]) if self.closable else 0.0
        text_w = QFontMetricsF(font).horizontalAdvance(self.text or "")
        total_w = (
            pad[0] + pad[2] + text_w
            + (icon_size + icon_gap if icon_name else 0.0)
            + (close_size + close_gap if self.closable else 0.0)
        )
        return {
            "height": height,
            "pad": pad,
            "font": font,
            "icon_name": icon_name,
            "icon_size": icon_size,
            "icon_gap": icon_gap,
            "close_size": close_size,
            "close_gap": close_gap,
            "total_w": max(48.0, total_w),
        }

    def sizeHint(self) -> QSize:  # noqa: N802
        info = self._metrics()
        return QSize(int(round(info["total_w"])), int(round(info["height"])))

    def paint_content(self, painter) -> None:
        rect = QRectF(self.rect())
        info = self._metrics()
        token = self._type_token()
        disabled = not self.isEnabled()
        bg = self.color("DisabledBg") if disabled else self.color(f"{token}Light9")
        border = self.color("DisabledBorder") if disabled else self.color(f"{token}Light8")
        fg = self.color("DisabledText") if disabled else self.color(token)
        text_fg = self.color("DisabledText") if disabled else self.color("TextRegular")
        radius = float(self.token("ElNoticeBarRadius"))
        border_width = float(self.token("ElNoticeBarBorderWidth")[0])
        paint_box(painter, rect, bg=bg, border=border, border_width=border_width, radius=radius)

        pad = info["pad"]
        x = rect.left() + pad[0]
        center_y = rect.center().y()
        if info["icon_name"]:
            icon_size = info["icon_size"]
            icon_rect = QRectF(x, center_y - icon_size / 2.0, icon_size, icon_size)
            ElIcons.paint(painter, icon_rect, info["icon_name"], fg)
            x += icon_size + info["icon_gap"]
        right = rect.right() - pad[2]
        if self.closable:
            close_size = info["close_size"]
            self._close_rect = QRectF(right - close_size, center_y - close_size / 2.0, close_size, close_size)
            close_icon = float(self.token("ElNoticeBarCloseIconSize"))
            self._close_rect = QRectF(right - close_size, center_y - close_size / 2.0, close_size, close_size)
            ElIcons.paint(
                painter,
                QRectF(
                    self._close_rect.center().x() - close_icon / 2.0,
                    center_y - close_icon / 2.0,
                    close_icon,
                    close_icon,
                ),
                "close",
                fg,
            )
            right -= close_size + info["close_gap"]
        else:
            self._close_rect = QRectF()
        draw_text(
            painter,
            QRectF(x, rect.top(), max(0.0, right - x), rect.height()),
            self.text or "",
            info["font"],
            text_fg,
            align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            elide=True,
        )

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if (
            self.closable
            and self.isEnabled()
            and event.button() == Qt.MouseButton.LeftButton
            and self._close_rect.contains(event.position())
        ):
            self.close.emit()
            self.hide()
            event.accept()
            return
        super().mouseReleaseEvent(event)
