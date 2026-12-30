"""浮层基础设施与弹层控件：ElOverlayManager / ElOverlay / ElTooltip / ElPopover / ElDropdown / ElPopconfirm。

所有浮层统一通过 :class:`ElOverlayManager` 注册与关闭，使用 Qt 原生弹出窗口机制
（``Qt.Popup``，自动处理点击外部关闭与跨窗口绘制），定位算法在
``overlay_position.compute_position``（12 方位 + 自动翻转 + 视口收敛）。
"""

from __future__ import annotations

import weakref
from PySide6.QtCore import QEvent, QPoint, QPointF, QRect, QRectF, QSize, Qt, QTimer
from PySide6.QtGui import QFontMetricsF, QGuiApplication, QPainter, QPen, QPolygonF, QRegion
from PySide6.QtWidgets import QSizePolicy, QWidget

from ._signal import ElSignal
from .color import ElColor
from .enums import ElOverlayPlacement, ElOverlayTrigger, coerce_enum
from .icons import ElIcons
from .overlay_position import compute_position, parse_placement
from .painting import draw_text, make_font, paint_box, rounded_path, to_qcolor
from .theme import ElTheme
from .widget_base import ElWidget, el_property, init_paint


class ElOverlayManager:
    """浮层管理器：统一登记 / 关闭所有活动浮层（对应 WPF ``OverlayManager``）。

    登记对象包括 ``ElOverlay``（Popup 类弹层）以及挂在宿主窗口上的反馈浮层
    （Dialog / Drawer / MessageBox / Message / Notification / Loading）。
    管理器在浮层打开期间持有强引用，关闭或底层 QObject 销毁时自动注销。
    """

    _popups: list[object] = []

    @classmethod
    def register(cls, overlay: object) -> None:
        if any(item is overlay for item in cls._popups):
            return
        cls._popups.append(overlay)
        cls._bind_destroyed(overlay)

    @classmethod
    def _bind_destroyed(cls, overlay: object) -> None:
        if getattr(overlay, "_elqt_overlay_manager_bound", False):
            return
        destroyed = getattr(overlay, "destroyed", None)
        if destroyed is None:
            return
        try:
            overlay._elqt_overlay_manager_bound = True
            ref = weakref.ref(overlay)

            def _on_destroyed(*_args, ref=ref):
                target = ref()
                if target is not None:
                    cls.unregister(target)

            destroyed.connect(_on_destroyed)
        except (AttributeError, RuntimeError, TypeError):
            pass

    @classmethod
    def unregister(cls, overlay: object) -> None:
        cls._popups = [item for item in cls._popups if item is not overlay]

    @classmethod
    def close_all(cls) -> None:
        """关闭所有已打开的浮层并清空登记表。"""
        for overlay in list(cls._popups):
            close = getattr(overlay, "close_overlay", None)
            if callable(close):
                close()
            else:
                cls.unregister(overlay)

    @classmethod
    def active_overlays(cls) -> list[object]:
        """返回当前活动浮层列表的副本。"""
        return list(cls._popups)


class ElOverlay(ElWidget):
    """弹出浮层基类（圆角表面 + 可选箭头 + 定位 / 关闭生命周期）。"""

    closed = ElSignal()
    _padding_token = "ElPopupPadding"
    _radius_token = "ElPopupRadius"

    def __init__(
        self,
        *,
        placement: ElOverlayPlacement | str = "Bottom",
        offset: float = 10.0,
        show_arrow: bool = False,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self.setWindowFlags(
            Qt.WindowType.Popup
            | Qt.WindowType.FramelessWindowHint
            | Qt.WindowType.NoDropShadowWindowHint
        )
        self.setAttribute(Qt.WidgetAttribute.WA_TranslucentBackground, True)
        self._placement = parse_placement(placement)
        self._offset = float(offset)
        self._show_arrow = bool(show_arrow)
        self._anchor = None
        self._trigger_anchor = None
        self._trigger = ElOverlayTrigger.HOVER
        self._disabled = False
        self._is_open = False
        self._resolved_placement = self._placement.value
        self._show_timer = QTimer(self)
        self._show_timer.setSingleShot(True)
        self._show_timer.timeout.connect(self._show_from_timer)
        self._hide_timer = QTimer(self)
        self._hide_timer.setSingleShot(True)
        self._hide_timer.timeout.connect(self._maybe_hide)

    # -- 属性 -------------------------------------------------------------
    @property
    def is_open(self) -> bool:
        return self._is_open

    @property
    def placement(self) -> ElOverlayPlacement:
        return self._placement

    @placement.setter
    def placement(self, value) -> None:
        self._placement = parse_placement(value)
        if self._is_open:
            self._reposition()
            self.update()

    @property
    def show_arrow(self) -> bool:
        return self._show_arrow

    @show_arrow.setter
    def show_arrow(self, value: bool) -> None:
        self._show_arrow = bool(value)
        if self._is_open:
            self._reposition()

    @property
    def disabled(self) -> bool:
        return self._disabled

    @disabled.setter
    def disabled(self, value: bool) -> None:
        self._disabled = bool(value)
        if self._disabled:
            self.close_overlay()

    # -- 触发绑定 ---------------------------------------------------------
    def bind_trigger(
        self,
        anchor,
        trigger: ElOverlayTrigger | str = ElOverlayTrigger.HOVER,
        show_after: int = 0,
        hide_after: int = 0,
    ) -> None:
        """把浮层绑定到锚点控件（Hover / Click / Focus / ContextMenu）。"""
        if self._trigger_anchor is not None:
            self._trigger_anchor.removeEventFilter(self)
        self._anchor = anchor
        self._trigger_anchor = anchor
        self._trigger = coerce_enum(trigger, ElOverlayTrigger)
        self._show_after = max(0, int(show_after or 0))
        self._hide_after = max(0, int(hide_after or 0))
        if anchor is not None and hasattr(anchor, "installEventFilter"):
            anchor.installEventFilter(self)

    def _on_anchor_enter(self) -> None:
        if self._trigger != ElOverlayTrigger.HOVER or self._disabled:
            return
        self._hide_timer.stop()
        if not self._is_open:
            if self._show_after > 0:
                self._show_timer.start(self._show_after)
            else:
                self.show_at(self._anchor)

    def _on_anchor_leave(self) -> None:
        if self._trigger != ElOverlayTrigger.HOVER:
            return
        self._show_timer.stop()
        if self._is_open:
            if self._hide_after > 0:
                self._hide_timer.start(self._hide_after)
            else:
                self._hide_timer.start(80)

    def _show_from_timer(self) -> None:
        if not self._is_open and self._trigger_anchor is not None and not self._disabled:
            self.show_at(self._anchor)

    def _maybe_hide(self) -> None:
        if self._trigger != ElOverlayTrigger.HOVER:
            return
        anchor_hovered = bool(self._trigger_anchor and self._trigger_anchor.underMouse())
        self_hovered = self.underMouse()
        if not anchor_hovered and not self_hovered:
            self.close_overlay()

    def eventFilter(self, obj, event) -> bool:  # noqa: N802
        if obj is self._trigger_anchor and not self._disabled:
            event_type = event.type()
            if event_type == QEvent.Type.Enter:
                self._on_anchor_enter()
            elif event_type == QEvent.Type.Leave:
                self._on_anchor_leave()
            elif event_type == QEvent.Type.MouseButtonRelease:
                if self._trigger == ElOverlayTrigger.CLICK:
                    self.toggle()
                    return True
            elif event_type == QEvent.Type.FocusIn and self._trigger == ElOverlayTrigger.FOCUS:
                self.show_at(self._anchor)
            elif event_type == QEvent.Type.FocusOut and self._trigger == ElOverlayTrigger.FOCUS:
                self.close_overlay()
            elif event_type == QEvent.Type.ContextMenu:
                if self._trigger == ElOverlayTrigger.CONTEXT_MENU:
                    self.toggle()
                    return True
            elif event_type == QEvent.Type.Destroy:
                self._trigger_anchor = None
                self.close_overlay()
        return super().eventFilter(obj, event)

    def enterEvent(self, event) -> None:  # noqa: N802
        super().enterEvent(event)
        self._hide_timer.stop()

    def leaveEvent(self, event) -> None:  # noqa: N802
        super().leaveEvent(event)
        if self._trigger == ElOverlayTrigger.HOVER and self._is_open:
            self._hide_timer.start(max(80, self._hide_after))

    # -- 打开 / 关闭 ------------------------------------------------------
    def _anchor_global_rect(self) -> QRect:
        anchor = self._anchor
        if isinstance(anchor, QWidget):
            top_left = anchor.mapToGlobal(QPoint(0, 0))
            return QRect(top_left, anchor.size())
        if isinstance(anchor, QRect):
            return QRect(anchor)
        return QRect(self.pos(), QSize(0, 0))

    def _viewport_rect(self) -> QRect:
        anchor_rect = self._anchor_global_rect()
        screen = QGuiApplication.screenAt(anchor_rect.center())
        if screen is None:
            screen = QGuiApplication.primaryScreen()
        if screen is None:
            return QRect(0, 0, 1920, 1080)
        return screen.availableGeometry()

    def _arrow_inset(self) -> float:
        if not self._show_arrow:
            return 0.0
        return float(self.token("ElPopupArrowSize")) + float(self.token("ElPopupArrowStrokeThickness"))

    def _surface_rect(self, rect: QRectF | None = None) -> QRectF:
        rect = QRectF(self.rect()) if rect is None else QRectF(rect)
        inset = self._arrow_inset()
        return rect.adjusted(inset, inset, -inset, -inset)

    def _surface_colors(self):
        """返回 (背景, 边框, 文字) 颜色三元组；子类可覆盖（如 Tooltip 深色效果）。"""
        return self.color("BgOverlay"), self.color("BorderLight"), self.color("TextRegular")

    def _content_padding(self):
        return self.token(self._padding_token)

    def _surface_radius(self) -> float:
        return float(self.token(self._radius_token))

    def body_size_hint(self) -> QSize:
        return QSize(0, 0)

    def sizeHint(self) -> QSize:  # noqa: N802
        body = self.body_size_hint()
        pad = self._content_padding()
        inset = self._arrow_inset()
        return QSize(
            max(1, int(round(body.width() + pad[0] + pad[2] + inset * 2))),
            max(1, int(round(body.height() + pad[1] + pad[3] + inset * 2))),
        )

    def show_at(self, anchor=None) -> None:
        """在锚点（控件或全局 QRect）旁显示浮层。"""
        if anchor is not None:
            self._anchor = anchor
        if self._anchor is None:
            return
        self._hide_timer.stop()
        self._show_timer.stop()
        self._reposition()
        self.show()
        self.raise_()
        self._is_open = True
        ElOverlayManager.register(self)

    def _reposition(self) -> None:
        anchor_rect = self._anchor_global_rect()
        hint = self.sizeHint()
        width = hint.width()
        height = hint.height()
        custom_width = self._desired_width()
        if custom_width:
            width = max(width, int(round(custom_width)))
            # 宽度变化后按新宽度重新测量高度
            height = self._height_for_width(width)
        self.resize(width, height)
        x, y, resolved = compute_position(
            anchor_rect,
            QSize(width, height),
            self._placement,
            int(round(self._offset)),
            self._viewport_rect(),
        )
        self._resolved_placement = resolved
        self.move(x, y)

    def _desired_width(self) -> float | None:
        return None

    def _height_for_width(self, width: int) -> int:
        return self.sizeHint().height()

    def close_overlay(self) -> None:
        """关闭浮层并触发 ``closed``。"""
        if not self._is_open:
            return
        self._is_open = False
        self._show_timer.stop()
        self._hide_timer.stop()
        self.hide()
        ElOverlayManager.unregister(self)
        self.closed.emit()

    def toggle(self) -> None:
        if self._is_open:
            self.close_overlay()
        else:
            self.show_at(self._anchor)

    def hideEvent(self, event) -> None:  # noqa: N802
        super().hideEvent(event)
        if self._is_open:
            self._is_open = False
            ElOverlayManager.unregister(self)
            self.closed.emit()

    def keyPressEvent(self, event) -> None:  # noqa: N802
        if event.key() == Qt.Key.Key_Escape:
            self.close_overlay()
            event.accept()
            return
        super().keyPressEvent(event)

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter) -> None:
        rect = QRectF(self.rect())
        surface = self._surface_rect(rect)
        bg, border, _fg = self._surface_colors()
        radius = self._surface_radius()
        border_width = float(self.token("ElPopupBorderWidth")[0])
        paint_box(painter, surface, bg=bg, border=border, border_width=border_width, radius=radius)
        if self._show_arrow:
            self._paint_arrow(painter, surface, bg, border, border_width)
        pad = self._content_padding()
        content = QRectF(
            surface.left() + pad[0],
            surface.top() + pad[1],
            max(0.0, surface.width() - pad[0] - pad[2]),
            max(0.0, surface.height() - pad[1] - pad[3]),
        )
        self.paint_body(painter, content)

    def _arrow_side(self) -> str:
        value = self._resolved_placement
        if value.startswith("Top"):
            return "bottom"
        if value.startswith("Bottom"):
            return "top"
        if value.startswith("Left"):
            return "right"
        if value.startswith("Right"):
            return "left"
        return "none"

    def _paint_arrow(self, painter, surface: QRectF, bg, border, border_width: float) -> None:
        side = self._arrow_side()
        if side == "none":
            return
        arrow = float(self.token("ElPopupArrowSize"))
        if arrow <= 0:
            return
        anchor_rect = self._anchor_global_rect()
        origin = self.mapToGlobal(QPoint(0, 0))
        anchor_center = anchor_rect.center()
        local_cx = anchor_center.x() - origin.x()
        local_cy = anchor_center.y() - origin.y()
        color_fill = to_qcolor(bg)
        color_line = to_qcolor(border)
        pen = QPen(color_line)
        pen.setWidthF(border_width)
        painter.setPen(pen)
        if side in ("top", "bottom"):
            x = min(max(local_cx, surface.left() + arrow + self._surface_radius()), surface.right() - arrow - self._surface_radius())
            if side == "top":
                base_y = surface.top() + border_width / 2.0
                poly = QPolygonF([QPointF(x - arrow, base_y), QPointF(x + arrow, base_y), QPointF(x, base_y - arrow)])
            else:
                base_y = surface.bottom() - border_width / 2.0
                poly = QPolygonF([QPointF(x - arrow, base_y), QPointF(x + arrow, base_y), QPointF(x, base_y + arrow)])
        else:
            y = min(max(local_cy, surface.top() + arrow + self._surface_radius()), surface.bottom() - arrow - self._surface_radius())
            if side == "left":
                base_x = surface.left() + border_width / 2.0
                poly = QPolygonF([QPointF(base_x, y - arrow), QPointF(base_x, y + arrow), QPointF(base_x - arrow, y)])
            else:
                base_x = surface.right() - border_width / 2.0
                poly = QPolygonF([QPointF(base_x, y - arrow), QPointF(base_x, y + arrow), QPointF(base_x + arrow, y)])
        painter.setBrush(color_fill)
        painter.drawPolygon(poly)

    def paint_body(self, painter, content: QRectF) -> None:
        """子类实现浮层内容绘制。"""


class ElTooltip(ElOverlay):
    """文字提示（对应 ``ElTooltip`` / ``el-tooltip``）。"""

    def __init__(
        self,
        anchor=None,
        tip: str = "",
        *,
        placement: ElOverlayPlacement | str = "Top",
        trigger: ElOverlayTrigger | str = ElOverlayTrigger.HOVER,
        show_after: int = 0,
        hide_after: int = 0,
        disabled: bool = False,
        show_arrow: bool = True,
        effect: str = "Dark",
        parent=None,
    ) -> None:
        super().__init__(
            placement=placement,
            offset=float(ElTheme.token("ElTooltipOffset")),
            show_arrow=show_arrow,
            parent=parent,
        )
        self._padding_token = "ElTooltipPadding"
        self._radius_token = "ElTooltipRadius"
        self._tip = str(tip or "")
        self._effect = str(effect or "Dark")
        self._disabled = bool(disabled)
        if anchor is not None:
            self.bind_trigger(anchor, trigger, show_after, hide_after)

    @property
    def tip(self) -> str:
        return self._tip

    @tip.setter
    def tip(self, value: str) -> None:
        self._tip = str(value or "")
        if self._is_open:
            self._reposition()
            self.update()

    @property
    def effect(self) -> str:
        return self._effect

    @effect.setter
    def effect(self, value: str) -> None:
        self._effect = str(value)
        self.update()

    def _font(self):
        return self.make_font("ElTooltipFontSize", 400)

    def _surface_colors(self):
        if str(self._effect).lower() == "dark":
            bg = self.color("TextPrimary")
            return bg, bg, self.color("BgBase")
        return self.color("BgOverlay"), self.color("BorderLight"), self.color("TextRegular")

    def body_size_hint(self) -> QSize:
        return QSize(0, 0)

    def _text_rect_metrics(self):
        font = self._font()
        metrics = QFontMetricsF(font)
        lines = self._tip.split("\n") if self._tip else [""]
        width = max((metrics.horizontalAdvance(line) for line in lines), default=0.0)
        height = metrics.height() * max(1, len(lines))
        return font, metrics, width, height, lines

    def sizeHint(self) -> QSize:  # noqa: N802
        _font, _metrics, width, height, _lines = self._text_rect_metrics()
        pad = self._content_padding()
        inset = self._arrow_inset()
        return QSize(
            max(1, int(round(width + pad[0] + pad[2] + inset * 2))),
            max(1, int(round(height + pad[1] + pad[3] + inset * 2))),
        )

    def paint_body(self, painter, content: QRectF) -> None:
        font, metrics, _width, _height, lines = self._text_rect_metrics()
        _bg, _border, fg = self._surface_colors()
        line_height = metrics.height()
        for index, line in enumerate(lines):
            line_rect = QRectF(content.left(), content.top() + index * line_height, content.width(), line_height)
            draw_text(
                painter,
                line_rect,
                line,
                font,
                fg,
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )


class ElPopover(ElOverlay):
    """文字弹出框（对应 ``ElPopover`` / ``el-popover``）。"""

    def __init__(
        self,
        anchor=None,
        title: str = "",
        body: str = "",
        *,
        placement: ElOverlayPlacement | str = "Bottom",
        trigger: ElOverlayTrigger | str = ElOverlayTrigger.CLICK,
        width: float | None = None,
        show_arrow: bool = True,
        disabled: bool = False,
        show_after: int = 0,
        hide_after: int = 0,
        content: QWidget | None = None,
        parent=None,
    ) -> None:
        super().__init__(
            placement=placement,
            offset=float(ElTheme.token("ElPopoverOffset")),
            show_arrow=show_arrow,
            parent=parent,
        )
        self._padding_token = "ElPopoverPadding"
        self._radius_token = "ElPopoverRadius"
        self._title = str(title or "")
        self._body = str(body or "")
        self._fixed_width = float(width) if width is not None else None
        self._disabled = bool(disabled)
        self._content_widget: QWidget | None = None
        if content is not None:
            self.set_content(content)
        if anchor is not None:
            self.bind_trigger(anchor, trigger, show_after, hide_after)

    # -- 属性 -------------------------------------------------------------
    @property
    def title(self) -> str:
        return self._title

    @title.setter
    def title(self, value: str) -> None:
        self._title = str(value or "")
        if self._is_open:
            self._reposition()
            self.update()

    @property
    def body(self) -> str:
        return self._body

    @body.setter
    def body(self, value: str) -> None:
        self._body = str(value or "")
        if self._is_open:
            self._reposition()
            self.update()

    @property
    def width(self) -> float | None:
        return self._fixed_width

    @width.setter
    def width(self, value: float | None) -> None:
        self._fixed_width = None if value is None else float(value)
        if self._is_open:
            self._reposition()
            self.update()

    def set_content(self, widget: QWidget | None) -> None:
        """设置自定义内容控件（放在文字下方）。"""
        if self._content_widget is not None:
            self._content_widget.setParent(None)
        self._content_widget = widget
        if widget is not None:
            widget.setParent(self)
            widget.show()
        if self._is_open:
            self._reposition()
        self._layout_content()

    def _title_font(self):
        return self.make_font("ElPopoverTitleFontSize", int(self.token("ElPopoverTitleFontWeight")))

    def _body_font(self):
        return self.make_font("ElPopoverFontSize", 400)

    def _metrics(self):
        title_font = self._title_font()
        body_font = self._body_font()
        title_metrics = QFontMetricsF(title_font)
        body_metrics = QFontMetricsF(body_font)
        title_w = title_metrics.horizontalAdvance(self._title) if self._title else 0.0
        body_w = body_metrics.horizontalAdvance(self._body) if self._body else 0.0
        title_h = title_metrics.height() if self._title else 0.0
        title_gap = float(self.token("ElPopoverTitleGap")[3]) if self._title and (self._body or self._content_widget) else 0.0
        content_w = 0.0
        content_h = 0.0
        if self._content_widget is not None:
            hint = self._content_widget.sizeHint()
            content_w = float(hint.width())
            content_h = float(hint.height())
        min_width = float(self.token("ElPopoverMinWidth"))
        natural_body_w = max(title_w, body_w, content_w)
        if self._fixed_width is not None:
            surface_width = max(float(self._fixed_width), min_width)
            body_width = max(1.0, surface_width - self._content_padding()[0] - self._content_padding()[2])
        else:
            body_width = natural_body_w
            surface_width = max(min_width, body_width + self._content_padding()[0] + self._content_padding()[2])
        if self._body:
            if self._fixed_width is not None:
                body_h = body_metrics.boundingRect(
                    QRectF(0, 0, body_width, 100000.0),
                    int(Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignTop | Qt.TextFlag.TextWordWrap),
                    self._body,
                ).height()
            else:
                body_h = body_metrics.height() * max(1, len(self._body.split("\n")))
        else:
            body_h = 0.0
        body_gap = 0.0
        if title_h > 0 and (self._body or self._content_widget is not None):
            body_gap = title_gap
        body_height = body_h + content_h + (0.0 if not (body_h and content_h) else 4.0)
        total_body_h = title_h + body_gap + body_height
        return {
            "title_font": title_font,
            "body_font": body_font,
            "title_metrics": title_metrics,
            "body_metrics": body_metrics,
            "title_h": title_h,
            "title_gap": title_gap,
            "body_w": body_width,
            "body_h": body_h,
            "content_h": content_h,
            "content_w": content_w,
            "surface_width": surface_width,
            "total_body_h": total_body_h,
            "body_gap": body_gap,
        }

    def body_size_hint(self) -> QSize:
        info = self._metrics()
        return QSize(int(round(info["surface_width"] - self._content_padding()[0] - self._content_padding()[2])), int(round(info["total_body_h"])))

    def _desired_width(self) -> float | None:
        info = self._metrics()
        inset = self._arrow_inset()
        pad = self._content_padding()
        return info["surface_width"] + inset * 2

    def _height_for_width(self, width: int) -> int:
        pad = self._content_padding()
        inset = self._arrow_inset()
        info = self._metrics()
        return int(round(info["total_body_h"] + pad[1] + pad[3] + inset * 2))

    def _body_top_offset(self) -> float:
        info = self._metrics()
        return info["title_h"] + info["body_gap"]

    def _layout_content(self) -> None:
        if self._content_widget is None or not self._is_open:
            return
        surface = self._surface_rect()
        pad = self._content_padding()
        info = self._metrics()
        top = surface.top() + pad[1] + self._body_top_offset() + info["body_h"]
        x = surface.left() + pad[0]
        width = max(0.0, surface.width() - pad[0] - pad[2])
        hint = self._content_widget.sizeHint()
        self._content_widget.setGeometry(
            int(round(x)), int(round(top)), int(round(min(hint.width(), width))), int(round(hint.height()))
        )

    def resizeEvent(self, event) -> None:  # noqa: N802
        super().resizeEvent(event)
        self._layout_content()

    def show_at(self, anchor=None) -> None:
        super().show_at(anchor)
        self._layout_content()

    def paint_body(self, painter, content: QRectF) -> None:
        info = self._metrics()
        bg, _border, fg = self._surface_colors()
        y = content.top()
        if self._title:
            draw_text(
                painter,
                QRectF(content.left(), y, content.width(), info["title_h"]),
                self._title,
                info["title_font"],
                self.color("TextPrimary"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
            y += info["title_h"] + info["body_gap"]
        if self._body:
            if self._fixed_width is not None:
                painter.setFont(info["body_font"])
                painter.setPen(to_qcolor(self.color("TextRegular")))
                painter.drawText(
                    QRectF(content.left(), y, content.width(), info["body_h"]),
                    int(Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignTop | Qt.TextFlag.TextWordWrap),
                    self._body,
                )
            else:
                lines = self._body.split("\n")
                line_h = info["body_metrics"].height()
                for index, line in enumerate(lines):
                    draw_text(
                        painter,
                        QRectF(content.left(), y + index * line_h, content.width(), line_h),
                        line,
                        info["body_font"],
                        self.color("TextRegular"),
                        align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                        elide=True,
                    )


class ElDropdownItem:
    """下拉菜单项数据（text / command / disabled / divided / icon）。"""

    def __init__(
        self,
        text: str = "",
        command=None,
        *,
        disabled: bool = False,
        divided: bool = False,
        icon: str | None = None,
    ) -> None:
        self.text = str(text)
        self.command = text if command is None else command
        self.disabled = bool(disabled)
        self.divided = bool(divided)
        self.icon = ElIcons.get(icon) if icon is not None else None

    def __repr__(self) -> str:
        return f"ElDropdownItem({self.text!r}, command={self.command!r})"


class ElDropdown(ElOverlay):
    """下拉菜单（对应 ``ElDropdown`` / ``el-dropdown``）。"""

    def __init__(
        self,
        anchor=None,
        items: list | None = None,
        *,
        placement: ElOverlayPlacement | str = "BottomStart",
        trigger: ElOverlayTrigger | str = ElOverlayTrigger.HOVER,
        disabled: bool = False,
        max_height: float | None = None,
        parent=None,
    ) -> None:
        super().__init__(
            placement=placement,
            offset=float(ElTheme.token("ElDropdownOffset")),
            show_arrow=False,
            parent=parent,
        )
        self._padding_token = "ElDropdownMenuPadding"
        self._radius_token = "ElPopupRadius"
        self.command = ElSignal()
        self._entries: list[ElDropdownItem] = []
        self._hover_index = -1
        self._item_rects: list[tuple[int, QRectF]] = []
        self._disabled = bool(disabled)
        self._max_height = float(max_height) if max_height is not None else float(ElTheme.token("ElDropdownMenuMaxHeight"))
        self.set_items(items or [])
        if anchor is not None:
            self.bind_trigger(anchor, trigger, 0, 160)

    def set_items(self, items: list) -> None:
        entries: list[ElDropdownItem] = []
        for item in items or []:
            if isinstance(item, ElDropdownItem):
                entries.append(item)
            elif isinstance(item, dict):
                entries.append(
                    ElDropdownItem(
                        str(item.get("text", item.get("label", ""))),
                        item.get("command", item.get("text", item.get("label", ""))),
                        disabled=bool(item.get("disabled", False)),
                        divided=bool(item.get("divided", False)),
                        icon=item.get("icon"),
                    )
                )
            else:
                entries.append(ElDropdownItem(str(item)))
        self._entries = entries
        self._hover_index = -1
        if self._is_open:
            self._reposition()
            self.update()

    @property
    def items(self) -> list[ElDropdownItem]:
        return list(self._entries)

    def _item_font(self):
        return self.make_font("ElDropdownItemFontSize", 400)

    def _menu_width(self) -> float:
        font = self._item_font()
        metrics = QFontMetricsF(font)
        item_pad = self.token("ElDropdownItemPadding")
        icon_size = float(self.token("ElDropdownItemIconSize"))
        icon_gap = float(self.token("ElDropdownItemIconGap")[2])
        menu_pad = self._content_padding()
        max_w = 0.0
        has_icon = any(item.icon for item in self._entries)
        for item in self._entries:
            text_w = metrics.horizontalAdvance(item.text)
            row = item_pad[0] + item_pad[2] + text_w
            if item.icon:
                row += icon_size + icon_gap
            elif has_icon:
                row += icon_size + icon_gap
            max_w = max(max_w, row)
        return max(float(self.token("ElDropdownMenuMinWidth")), max_w + menu_pad[0] + menu_pad[2])

    def body_size_hint(self) -> QSize:
        menu_pad = self._content_padding()
        item_h = float(self.token("ElDropdownItemHeight"))
        div_h = float(self.token("ElDropdownDividerHeight"))
        div_margin = self.token("ElDropdownDividerMargin")
        height = 0.0
        for index, item in enumerate(self._entries):
            if item.divided and index > 0:
                height += div_margin[1] + div_h + div_margin[3]
            height += item_h
        width = self._menu_width() - menu_pad[0] - menu_pad[2]
        return QSize(int(round(width)), int(round(min(height, self._max_height - menu_pad[1] - menu_pad[3]))))

    def _compute_item_rects(self, content: QRectF):
        item_h = float(self.token("ElDropdownItemHeight"))
        div_h = float(self.token("ElDropdownDividerHeight"))
        div_margin = self.token("ElDropdownDividerMargin")
        rects: list[tuple[int, QRectF]] = []
        y = content.top()
        for index, item in enumerate(self._entries):
            if item.divided and index > 0:
                y += div_margin[1] + div_h + div_margin[3]
            rects.append((index, QRectF(content.left(), y, content.width(), item_h)))
            y += item_h
        return rects

    def paint_body(self, painter, content: QRectF) -> None:
        self._item_rects = self._compute_item_rects(content)
        div_h = float(self.token("ElDropdownDividerHeight"))
        div_margin = self.token("ElDropdownDividerMargin")
        item_h = float(self.token("ElDropdownItemHeight"))
        item_radius = float(self.token("ElDropdownItemRadius"))
        item_font = self._item_font()
        item_pad = self.token("ElDropdownItemPadding")
        icon_size = float(self.token("ElDropdownItemIconSize"))
        icon_gap = float(self.token("ElDropdownItemIconGap")[2])
        prev_bottom = content.top()
        for index, item, rect in self._zip_rects():
            if item.divided and index > 0:
                line_y = prev_bottom + div_margin[1] + div_h / 2.0
                pen = QPen(to_qcolor(self.color("BorderLight")))
                pen.setWidthF(div_h)
                painter.setPen(pen)
                painter.drawLine(QPointF(content.left(), line_y), QPointF(content.right(), line_y))
            disabled = item.disabled
            if index == self._hover_index and not disabled:
                paint_box(painter, rect, bg=self.color("FillLight"), radius=item_radius)
            fg = self.color("DisabledText") if disabled else self.color("TextRegular")
            x = rect.left() + item_pad[0]
            if item.icon:
                icon_rect = QRectF(x, rect.center().y() - icon_size / 2.0, icon_size, icon_size)
                ElIcons.paint(painter, icon_rect, item.icon, fg)
                x += icon_size + icon_gap
            draw_text(
                painter,
                QRectF(x, rect.top(), max(0.0, rect.right() - x - item_pad[2]), rect.height()),
                item.text,
                item_font,
                fg,
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
            prev_bottom = rect.bottom()

    def _zip_rects(self):
        item_h = float(self.token("ElDropdownItemHeight"))
        div_h = float(self.token("ElDropdownDividerHeight"))
        div_margin = self.token("ElDropdownDividerMargin")
        y = self._surface_rect().top() + self._content_padding()[1]
        content = self._surface_rect()
        pad = self._content_padding()
        left = content.left() + pad[0]
        width = max(0.0, content.width() - pad[0] - pad[2])
        result = []
        for index, item in enumerate(self._entries):
            if item.divided and index > 0:
                y += div_margin[1] + div_h + div_margin[3]
            result.append((index, item, QRectF(left, y, width, item_h)))
            y += item_h
        return result

    def _item_at(self, pos: QPointF) -> int:
        for index, item, rect in self._zip_rects():
            if rect.contains(pos):
                return -1 if item.disabled else index
        return -1

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        idx = self._item_at(event.position())
        if idx != self._hover_index:
            self._hover_index = idx
            self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_index != -1:
            self._hover_index = -1
            self.update()
        super().leaveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            idx = self._item_at(event.position())
            if idx >= 0:
                item = self._entries[idx]
                self.command.emit(item.command)
                self.close_overlay()
                event.accept()
                return
        super().mouseReleaseEvent(event)


class ElPopconfirm(ElOverlay):
    """气泡确认框（对应 ``ElPopconfirm`` / ``el-popconfirm``）。"""

    def __init__(
        self,
        anchor=None,
        title: str = "",
        *,
        confirm_button_text: str = "确定",
        cancel_button_text: str = "取消",
        placement: ElOverlayPlacement | str = "Top",
        trigger: ElOverlayTrigger | str = ElOverlayTrigger.CLICK,
        show_cancel_button: bool = True,
        disabled: bool = False,
        parent=None,
    ) -> None:
        super().__init__(
            placement=placement,
            offset=float(ElTheme.token("ElPopoverOffset")),
            show_arrow=True,
            parent=parent,
        )
        self._padding_token = "ElPopoverPadding"
        self._radius_token = "ElPopoverRadius"
        self.confirm = ElSignal()
        self.cancel = ElSignal()
        self._title = str(title or "")
        self._confirm_text = str(confirm_button_text)
        self._cancel_text = str(cancel_button_text)
        self._show_cancel = bool(show_cancel_button)
        self._disabled = bool(disabled)
        self._confirm_rect = QRectF()
        self._cancel_rect = QRectF()
        self._hover_button: str | None = None
        if anchor is not None:
            self.bind_trigger(anchor, trigger)

    def _title_font(self):
        return self.make_font("ElPopoverFontSize", 400)

    def _button_font(self):
        return self.make_font("ElButtonFontSizeSmall", int(self.token("ElButtonFontWeight")))

    def _button_metrics(self):
        font = self._button_font()
        metrics = QFontMetricsF(font)
        height = float(self.token("ElButtonHeightSmall"))
        pad = self.token("ElButtonPaddingSmall")
        radius = float(self.token("ElButtonRadius"))
        confirm_w = metrics.horizontalAdvance(self._confirm_text) + pad[0] + pad[2]
        cancel_w = (
            metrics.horizontalAdvance(self._cancel_text) + pad[0] + pad[2]
            if self._show_cancel
            else 0.0
        )
        gap = float(self.token("ElPopconfirmButtonGap")[2]) if self._show_cancel else 0.0
        buttons_w = cancel_w + gap + confirm_w
        return {
            "font": font,
            "metrics": metrics,
            "height": height,
            "pad": pad,
            "radius": radius,
            "confirm_w": confirm_w,
            "cancel_w": cancel_w,
            "gap": gap,
            "buttons_w": buttons_w,
        }

    def _layout_metrics(self):
        font = self._title_font()
        metrics = QFontMetricsF(font)
        title_w = max((metrics.horizontalAdvance(line) for line in self._title.split("\n")), default=0.0)
        title_h = metrics.height() * max(1, len(self._title.split("\n")))
        bm = self._button_metrics()
        msg_gap = float(self.token("ElPopconfirmMessageGap")[3])
        width = max(title_w, bm["buttons_w"], float(self.token("ElPopoverMinWidth")) - self._content_padding()[0] - self._content_padding()[2])
        return {
            "font": font,
            "metrics": metrics,
            "title_w": title_w,
            "title_h": title_h,
            "msg_gap": msg_gap,
            "width": width,
            "buttons_w": bm["buttons_w"],
            "button_h": bm["height"],
            "bm": bm,
            "total_h": title_h + msg_gap + bm["height"],
        }

    def body_size_hint(self) -> QSize:
        info = self._layout_metrics()
        return QSize(int(round(max(info["width"], 10.0))), int(round(info["total_h"])))

    def _button_rects(self, content: QRectF):
        info = self._layout_metrics()
        bm = info["bm"]
        y = content.top() + info["title_h"] + info["msg_gap"]
        confirm_rect = QRectF(content.right() - bm["confirm_w"], y, bm["confirm_w"], bm["height"])
        cancel_rect = QRectF(
            confirm_rect.left() - bm["gap"] - bm["cancel_w"],
            y,
            bm["cancel_w"],
            bm["height"],
        )
        return confirm_rect, cancel_rect

    def paint_body(self, painter, content: QRectF) -> None:
        info = self._layout_metrics()
        y = content.top()
        line_h = info["metrics"].height()
        for index, line in enumerate(self._title.split("\n")):
            draw_text(
                painter,
                QRectF(content.left(), y + index * line_h, content.width(), line_h),
                line,
                info["font"],
                self.color("TextRegular"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            )
        confirm_rect, cancel_rect = self._button_rects(content)
        self._confirm_rect = confirm_rect
        self._cancel_rect = cancel_rect
        bm = info["bm"]
        radius = bm["radius"]
        font = bm["font"]
        # 取消按钮（默认样式）
        if self._show_cancel:
            hovered = self._hover_button == "cancel"
            if hovered:
                bg, border = self.color("PrimaryLight9"), self.color("PrimaryLight7")
                fg = self.color("Primary")
            else:
                bg, border, fg = self.color("BgBase"), self.color("Border"), self.color("TextRegular")
            paint_box(painter, cancel_rect, bg=bg, border=border, border_width=1.0, radius=radius)
            draw_text(painter, cancel_rect, self._cancel_text, font, fg, align=Qt.AlignmentFlag.AlignCenter)
        # 确定按钮（主色）
        hovered = self._hover_button == "confirm"
        bg = self.color("PrimaryLight3") if hovered else self.color("Primary")
        paint_box(painter, confirm_rect, bg=bg, radius=radius)
        draw_text(
            painter,
            confirm_rect,
            self._confirm_text,
            font,
            self.color("White"),
            align=Qt.AlignmentFlag.AlignCenter,
        )

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        pos = event.position()
        hover = None
        if self._confirm_rect.contains(pos):
            hover = "confirm"
        elif self._show_cancel and self._cancel_rect.contains(pos):
            hover = "cancel"
        if hover != self._hover_button:
            self._hover_button = hover
            self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_button is not None:
            self._hover_button = None
            self.update()
        super().leaveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            pos = event.position()
            if self._confirm_rect.contains(pos):
                self.confirm.emit()
                self.close_overlay()
                event.accept()
                return
            if self._show_cancel and self._cancel_rect.contains(pos):
                self.cancel.emit()
                self.close_overlay()
                event.accept()
                return
        super().mouseReleaseEvent(event)
