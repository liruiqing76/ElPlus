"""反馈与模态浮层：ElDialog / ElDrawer / ElMessage / ElNotification / ElMessageBox / ElLoading。"""

from __future__ import annotations

import re
import weakref
from dataclasses import dataclass, field

from PySide6.QtCore import QEvent, QEventLoop, QPoint, QPointF, QRect, QRectF, QSize, Qt, QTimer
from PySide6.QtGui import QFontMetricsF, QPainter, QPen
from PySide6.QtWidgets import QApplication, QLineEdit, QSizePolicy, QVBoxLayout, QWidget

from ._signal import ElSignal
from .color import ElColor
from .enums import ElDrawerDirection, ElMessageType, ElOverlayPlacement, ElNotificationPosition, coerce_enum
from .icons import ElIcons
from .overlay import ElOverlayManager
from .overlay_position import compute_position
from .painting import draw_text, make_font, paint_box, rounded_path, to_qcolor
from .theme import ElTheme
from .widget_base import ElWidget, el_property, init_paint


def resolve_host_window(widget=None):
    """找到承载模态 / 消息浮层的顶层窗口。"""
    if widget is not None:
        if isinstance(widget, QWidget):
            return widget if widget.isWindow() else widget.window()
        return widget
    active = QApplication.activeWindow()
    if active is not None:
        return active
    for candidate in QApplication.topLevelWidgets():
        if candidate.isVisible() and candidate.isWindow():
            return candidate
    return None


_MESSAGE_ICONS = {
    "Success": ("success-filled", "Success"),
    "Warning": ("warning-filled", "Warning"),
    "Info": ("info-filled", "Info"),
    "Error": ("circle-close-filled", "Danger"),
    "Danger": ("circle-close-filled", "Danger"),
}


def _message_type_info(message_type) -> tuple[str, str]:
    name = message_type.value if hasattr(message_type, "value") else str(message_type)
    if name not in _MESSAGE_ICONS:
        normalized = name.strip().lower()
        mapping = {
            "success": "Success",
            "warning": "Warning",
            "info": "Info",
            "error": "Error",
            "danger": "Danger",
        }
        name = mapping.get(normalized, "Info")
    return _MESSAGE_ICONS[name]


# ═══════════════════════════════════════════════════════════════════════════
# 模态面板基类：Dialog / Drawer
# ═══════════════════════════════════════════════════════════════════════════
class _PanelOverlay(ElWidget):
    closed = ElSignal()
    opened = ElSignal()
    _token_prefix = "ElDialog"

    def __init__(
        self,
        *,
        modal: bool = True,
        close_on_click_modal: bool = True,
        close_on_press_escape: bool = True,
        show_close: bool = True,
        before_close=None,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._modal = bool(modal)
        self._close_on_click_modal = bool(close_on_click_modal)
        self._close_on_press_escape = bool(close_on_press_escape)
        self._show_close = bool(show_close)
        self._before_close = before_close
        self._host: QWidget | None = None
        self._is_open = False
        self._close_rect = QRectF()
        self._body_layout = QVBoxLayout(self)
        self._body_layout.setSpacing(8)
        self._dragging = False
        self._drag_anchor = QPointF()
        self._drag_box_origin = QPointF()
        self._drag_offset = QPointF(0, 0)
        self._has_drag_offset = False
        self.setFocusPolicy(Qt.FocusPolicy.StrongFocus)
        self.hide()

    # -- 几何（子类实现） -------------------------------------------------
    def _panel_rect(self) -> QRectF:
        raise NotImplementedError

    def _body_rect(self) -> QRectF:
        raise NotImplementedError

    def _header_rect(self) -> QRectF:
        raise NotImplementedError

    def _header_font(self):
        prefix = self._token_prefix
        return self.make_font(
            f"{prefix}TitleFontSize", int(self.token(f"{prefix}TitleFontWeight"))
        )

    def _header_height(self) -> float:
        font = self._header_font()
        metrics = QFontMetricsF(font)
        pad = self.token(f"{self._token_prefix}HeaderPadding")
        close_size = float(self.token(f"{self._token_prefix}CloseSize"))
        return max(metrics.height(), close_size) + pad[1] + pad[3]

    def _header_content_rect(self) -> tuple[QRectF, QRectF]:
        """返回 (标题区域, 关闭按钮区域)。"""
        panel = self._panel_rect()
        pad = self.token(f"{self._token_prefix}HeaderPadding")
        close_size = float(self.token(f"{self._token_prefix}CloseSize"))
        close_gap = float(self.token(f"{self._token_prefix}CloseGap")[0])
        y = panel.top() + pad[1]
        height = max(QFontMetricsF(self._header_font()).height(), close_size)
        close_rect = QRectF(panel.right() - pad[2] - close_size, y + (height - close_size) / 2.0, close_size, close_size)
        title_right = close_rect.left() - close_gap if self._show_close else panel.right() - pad[2]
        title_rect = QRectF(panel.left() + pad[0], y, max(0.0, title_right - panel.left() - pad[0]), height)
        return title_rect, close_rect

    # -- 打开 / 关闭 ------------------------------------------------------
    def open(self, window=None) -> None:
        """把对话框 / 抽屉挂到目标窗口并显示。"""
        host = resolve_host_window(window if window is not None else self.parentWidget())
        if host is None:
            raise RuntimeError("无法定位承载窗口：请传入 window 或先显示一个窗口。")
        if self._host is not None and self._host is not host:
            try:
                self._host.removeEventFilter(self)
            except Exception:
                pass
        self._host = host
        self.setParent(host)
        self.setGeometry(host.rect())
        host.installEventFilter(self)
        self._has_drag_offset = False
        self._update_layout()
        self.show()
        self.raise_()
        self.setFocus()
        self._is_open = True
        ElOverlayManager.register(self)
        self.opened.emit()

    def close(self) -> bool:  # noqa: A003
        """请求关闭（可有 ``before_close`` 拦截）。"""
        if not self._is_open:
            return True
        if callable(self._before_close):
            allowed = self._before_close()
            if allowed is False:
                return False
        self._do_close()
        return True

    def close_overlay(self) -> bool:
        """经 :class:`ElOverlayManager` 统一关闭浮层（遵循 ``before_close`` 拦截）。"""
        return self.close()

    def _do_close(self) -> None:
        if not self._is_open:
            return
        self._is_open = False
        ElOverlayManager.unregister(self)
        if self._host is not None:
            try:
                self._host.removeEventFilter(self)
            except Exception:
                pass
        self.hide()
        self.closed.emit()

    def eventFilter(self, obj, event) -> bool:  # noqa: N802
        if obj is self._host and event.type() == QEvent.Type.Resize and self._is_open:
            self.setGeometry(self._host.rect())
            self._update_layout()
            self._refresh()
        return super().eventFilter(obj, event)

    def _update_layout(self) -> None:
        if self._host is None:
            return
        body = self._body_rect()
        self._body_layout.setContentsMargins(
            int(round(body.left())),
            int(round(body.top())),
            max(0, int(round(self.width() - body.right()))),
            max(0, int(round(self.height() - body.bottom()))),
        )

    def add(self, widget: QWidget) -> QWidget:
        self._body_layout.addWidget(widget)
        self._update_layout()
        self.update()
        return widget

    @property
    def body_layout(self) -> QVBoxLayout:
        return self._body_layout

    @property
    def is_open(self) -> bool:
        return self._is_open

    # -- 交互 -------------------------------------------------------------
    def _close_hit(self, pos: QPointF) -> bool:
        _title_rect, close_rect = self._header_content_rect()
        return self._show_close and close_rect.contains(pos)

    def mousePressEvent(self, event) -> None:  # noqa: N802
        pos = event.position()
        if event.button() == Qt.MouseButton.LeftButton:
            if self._close_hit(pos):
                self.close()
                event.accept()
                return
            if self._panel_rect().contains(pos):
                if self._can_drag(pos):
                    self._dragging = True
                    self._drag_anchor = pos
                    self._drag_box_origin = self._panel_rect().topLeft()
                    event.accept()
                    return
            elif self._close_on_click_modal:
                self.close()
                event.accept()
                return
        super().mousePressEvent(event)

    def _can_drag(self, pos: QPointF) -> bool:
        return False

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        if self._dragging:
            delta = event.position() - self._drag_anchor
            self._drag_offset = self._drag_box_origin + delta - self._default_panel_origin()
            self._has_drag_offset = True
            self._update_layout()
            self._refresh()
            event.accept()
            return
        super().mouseMoveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if self._dragging:
            self._dragging = False
            event.accept()
            return
        super().mouseReleaseEvent(event)

    def _default_panel_origin(self) -> QPointF:
        return QPointF(0, 0)

    def keyPressEvent(self, event) -> None:  # noqa: N802
        if event.key() == Qt.Key.Key_Escape and self._close_on_press_escape:
            self.close()
            event.accept()
            return
        super().keyPressEvent(event)

    # -- 绘制 -------------------------------------------------------------
    def _draw_mask(self, painter) -> None:
        if self._modal:
            painter.fillRect(QRectF(self.rect()), to_qcolor(self.color("Overlay")))

    def paint_content(self, painter) -> None:
        self._draw_mask(painter)
        panel = self._panel_rect()
        prefix = self._token_prefix
        radius = float(self.token(f"{prefix}Radius"))
        try:
            border_width = float(self.token(f"{prefix}BorderWidth")[0])
        except KeyError:
            border_width = 1.0
        paint_box(
            painter,
            panel,
            bg=self.color("BgBase"),
            border=self.color("BorderLight"),
            border_width=border_width,
            radius=radius,
        )
        self._paint_header(painter, panel)

    def _paint_header(self, painter, panel: QRectF) -> None:
        title_rect, close_rect = self._header_content_rect()
        self._close_rect = close_rect
        title = getattr(self, "_title", "")
        if title:
            draw_text(
                painter,
                title_rect,
                title,
                self._header_font(),
                self.color("TextPrimary"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
        if self._show_close:
            ElIcons.paint(painter, close_rect, "close", self.color("TextSecondary"))


class ElDialog(_PanelOverlay):
    """对话框（对应 ``ElDialog`` / ``el-dialog``）。"""

    def __init__(
        self,
        title: str = "",
        *,
        width: float | None = None,
        fullscreen: bool = False,
        close_on_click_modal: bool = True,
        close_on_press_escape: bool = True,
        show_close: bool = True,
        draggable: bool = False,
        modal: bool = True,
        align_center: bool = False,
        top: float | None = None,
        before_close=None,
        parent=None,
    ) -> None:
        super().__init__(
            modal=modal,
            close_on_click_modal=close_on_click_modal,
            close_on_press_escape=close_on_press_escape,
            show_close=show_close,
            before_close=before_close,
            parent=parent,
        )
        self._token_prefix = "ElDialog"
        self._title = str(title or "")
        self._width = None if width is None else float(width)
        self._fullscreen = bool(fullscreen)
        self._draggable = bool(draggable)
        self._align_center = bool(align_center)
        self._top = None if top is None else float(top)

    # -- 属性 -------------------------------------------------------------
    @property
    def title(self) -> str:
        return self._title

    @title.setter
    def title(self, value: str) -> None:
        self._title = str(value or "")
        if self._is_open:
            self._update_layout()
            self.update()

    @property
    def dialog_width(self):
        return self._width

    @dialog_width.setter
    def dialog_width(self, value) -> None:
        self._width = None if value is None else float(value)
        if self._is_open:
            self._update_layout()
            self._refresh()

    @property
    def fullscreen(self) -> bool:
        return self._fullscreen

    @fullscreen.setter
    def fullscreen(self, value: bool) -> None:
        self._fullscreen = bool(value)
        if self._is_open:
            self._update_layout()
            self._refresh()

    @property
    def draggable(self) -> bool:
        return self._draggable

    @draggable.setter
    def draggable(self, value: bool) -> None:
        self._draggable = bool(value)

    # -- 几何 -------------------------------------------------------------
    def _children_height(self) -> float:
        total = 0.0
        count = 0
        spacing = float(self._body_layout.spacing())
        for index in range(self._body_layout.count()):
            item = self._body_layout.itemAt(index)
            widget = item.widget()
            if widget is not None and not widget.isHidden():
                total += widget.sizeHint().height()
                count += 1
        if count > 1:
            total += spacing * (count - 1)
        return total

    def _panel_rect(self) -> QRectF:
        width = self._width if self._width is not None else float(self.token("ElDialogDefaultWidth"))
        host_w = max(1, self.width() or 1)
        host_h = max(1, self.height() or 1)
        if self._fullscreen:
            return QRectF(0, 0, host_w, host_h)
        box_w = min(width, max(1.0, host_w - 32.0))
        header_h = self._header_height()
        body_pad = self.token("ElDialogBodyPadding")
        content_h = self._children_height()
        min_h = header_h + body_pad[1] + body_pad[3] + 40.0
        box_h = min(host_h - 32.0, max(min_h, header_h + content_h + body_pad[1] + body_pad[3]))
        x = (host_w - box_w) / 2.0
        if self._align_center:
            y = (host_h - box_h) / 2.0
        else:
            y = self._top if self._top is not None else host_h * 0.15
            y = min(y, max(16.0, host_h - box_h - 16.0))
        origin = QPointF(x, y)
        if self._has_drag_offset:
            origin += self._drag_offset
            origin.setX(max(0.0, min(origin.x(), host_w - box_w)))
            origin.setY(max(0.0, min(origin.y(), host_h - box_h)))
        return QRectF(origin.x(), origin.y(), box_w, box_h)

    def _default_panel_origin(self) -> QPointF:
        host_w = max(1, self.width() or 1)
        host_h = max(1, self.height() or 1)
        width = self._width if self._width is not None else float(self.token("ElDialogDefaultWidth"))
        box_w = min(width, max(1.0, host_w - 32.0))
        header_h = self._header_height()
        body_pad = self.token("ElDialogBodyPadding")
        box_h = min(host_h - 32.0, max(header_h + body_pad[1] + body_pad[3] + 40.0, header_h + self._children_height() + body_pad[1] + body_pad[3]))
        x = (host_w - box_w) / 2.0
        if self._align_center:
            y = (host_h - box_h) / 2.0
        else:
            y = self._top if self._top is not None else host_h * 0.15
            y = min(y, max(16.0, host_h - box_h - 16.0))
        return QPointF(x, y)

    def _header_rect(self) -> QRectF:
        panel = self._panel_rect()
        return QRectF(panel.left(), panel.top(), panel.width(), self._header_height())

    def _body_rect(self) -> QRectF:
        panel = self._panel_rect()
        header_h = self._header_height()
        pad = self.token("ElDialogBodyPadding")
        return QRectF(
            panel.left() + pad[0],
            panel.top() + header_h + pad[1],
            max(0.0, panel.width() - pad[0] - pad[2]),
            max(0.0, panel.height() - header_h - pad[1] - pad[3]),
        )

    def _can_drag(self, pos: QPointF) -> bool:
        return self._draggable and not self._fullscreen and self._header_rect().contains(pos) and not self._close_hit(pos)


class ElDrawer(_PanelOverlay):
    """抽屉（对应 ``ElDrawer`` / ``el-drawer``）。"""

    def __init__(
        self,
        title: str = "",
        *,
        direction: ElDrawerDirection | str = ElDrawerDirection.RIGHT,
        size: float | None = None,
        with_header: bool = True,
        close_on_click_modal: bool = True,
        close_on_press_escape: bool = True,
        show_close: bool = True,
        modal: bool = True,
        before_close=None,
        parent=None,
    ) -> None:
        super().__init__(
            modal=modal,
            close_on_click_modal=close_on_click_modal,
            close_on_press_escape=close_on_press_escape,
            show_close=show_close,
            before_close=before_close,
            parent=parent,
        )
        self._token_prefix = "ElDrawer"
        self._title = str(title or "")
        self._direction = coerce_enum(direction, ElDrawerDirection)
        self._size = float(size) if size is not None else float(ElTheme.token("ElDrawerDefaultSize"))
        self._with_header = bool(with_header)

    @property
    def title(self) -> str:
        return self._title

    @title.setter
    def title(self, value: str) -> None:
        self._title = str(value or "")
        if self._is_open:
            self._update_layout()
            self.update()

    @property
    def direction(self) -> ElDrawerDirection:
        return self._direction

    @direction.setter
    def direction(self, value) -> None:
        self._direction = coerce_enum(value, ElDrawerDirection)
        if self._is_open:
            self._update_layout()
            self._refresh()

    @property
    def size(self) -> float:
        return self._size

    @size.setter
    def size(self, value: float) -> None:
        self._size = float(value)
        if self._is_open:
            self._update_layout()
            self._refresh()

    def _header_height(self) -> float:
        if not self._with_header:
            return 0.0
        return super()._header_height()

    def _panel_rect(self) -> QRectF:
        host_w = max(1, self.width() or 1)
        host_h = max(1, self.height() or 1)
        direction = self._direction
        if direction == ElDrawerDirection.LEFT:
            return QRectF(0, 0, min(self._size, host_w), host_h)
        if direction == ElDrawerDirection.RIGHT:
            width = min(self._size, host_w)
            return QRectF(host_w - width, 0, width, host_h)
        if direction == ElDrawerDirection.TOP:
            return QRectF(0, 0, host_w, min(self._size, host_h))
        height = min(self._size, host_h)
        return QRectF(0, host_h - height, host_w, height)

    def _header_rect(self) -> QRectF:
        panel = self._panel_rect()
        return QRectF(panel.left(), panel.top(), panel.width(), self._header_height())

    def _body_rect(self) -> QRectF:
        panel = self._panel_rect()
        header_h = self._header_height()
        pad = self.token("ElDrawerBodyPadding")
        return QRectF(
            panel.left() + pad[0],
            panel.top() + header_h + pad[1],
            max(0.0, panel.width() - pad[0] - pad[2]),
            max(0.0, panel.height() - header_h - pad[1] - pad[3]),
        )

    def _paint_header(self, painter, panel: QRectF) -> None:
        if self._with_header:
            super()._paint_header(painter, panel)
        else:
            self._close_rect = QRectF()


# ═══════════════════════════════════════════════════════════════════════════
# Message / Notification
# ═══════════════════════════════════════════════════════════════════════════
class ElMessageHandle:
    """``ElMessage.show`` 返回的句柄。"""

    def __init__(self, message: "ElMessage") -> None:
        self._message = message
        self.closed = message.closed

    @property
    def is_open(self) -> bool:
        return self._message is not None and self._message._is_open

    def close(self) -> None:
        if self._message is not None:
            self._message.close()


class ElMessage(ElWidget):
    """全局轻提示（对应 ``ElMessage`` / ``ElMessage``）。"""

    closed = ElSignal()
    _stacks: weakref.WeakKeyDictionary = weakref.WeakKeyDictionary()

    def __init__(
        self,
        text: str = "",
        *,
        message_type: ElMessageType | str = ElMessageType.INFO,
        duration: int = 3000,
        show_close: bool = False,
        window=None,
    ) -> None:
        super().__init__(None)
        self._message = str(text or "")
        self._message_type = coerce_enum(message_type, ElMessageType)
        self._duration = int(duration)
        self._show_close = bool(show_close)
        self._close_rect = QRectF()
        self._is_open = False
        self._host = resolve_host_window(window)
        if self._host is None:
            raise RuntimeError("ElMessage 需要一个可见窗口。")
        self.setParent(self._host)
        self._timer = QTimer(self)
        self._timer.setSingleShot(True)
        self._timer.timeout.connect(self.close)
        stack = ElMessage._stacks.setdefault(self._host, [])
        stack.append(self)
        self._is_open = True
        QWidget.show(self)
        self.raise_()
        ElOverlayManager.register(self)
        self._relayout_stack(self._host)
        if self._duration > 0:
            self._timer.start(self._duration)

    def _font(self):
        return self.make_font("ElMessageFontSize", 400)

    def _icon_info(self):
        return _message_type_info(self._message_type.value)

    def _keyword(self) -> str:
        return self._icon_info()[1]

    def _colors(self):
        token = self._keyword()
        return self.color(f"{token}Light9"), self.color(f"{token}Light8"), self.color(token)

    def _metrics(self):
        font = self._font()
        metrics = QFontMetricsF(font)
        pad = self.token("ElMessagePadding")
        icon_size = float(self.token("ElMessageIconSize"))
        icon_gap = float(self.token("ElMessageIconGap")[2])
        close_gap = float(self.token("ElMessageCloseGap")[0]) if self._show_close else 0.0
        close_size = float(self.token("ElMessageCloseSize")) if self._show_close else 0.0
        text_w = metrics.horizontalAdvance(self._message)
        width = pad[0] + icon_size + icon_gap + text_w + pad[2]
        if self._show_close:
            width += close_gap + close_size
        width = max(width, float(self.token("ElMessageMinWidth")))
        height = max(metrics.height(), icon_size) + pad[1] + pad[3]
        return {
            "font": font,
            "metrics": metrics,
            "pad": pad,
            "icon_size": icon_size,
            "icon_gap": icon_gap,
            "close_gap": close_gap,
            "close_size": close_size,
            "width": width,
            "height": height,
        }

    def sizeHint(self) -> QSize:  # noqa: N802
        info = self._metrics()
        return QSize(int(round(info["width"])), int(round(info["height"])))

    def paint_content(self, painter) -> None:
        info = self._metrics()
        rect = QRectF(self.rect())
        bg, border, fg = self._colors()
        radius = float(self.token("ElMessageRadius"))
        border_width = float(self.token("ElMessageBorderWidth")[0])
        paint_box(painter, rect, bg=bg, border=border, border_width=border_width, radius=radius)
        pad = info["pad"]
        icon_name, _token = self._icon_info()
        icon_size = info["icon_size"]
        x = rect.left() + pad[0]
        icon_rect = QRectF(x, rect.center().y() - icon_size / 2.0, icon_size, icon_size)
        ElIcons.paint(painter, icon_rect, icon_name, fg)
        x += icon_size + info["icon_gap"]
        right = rect.right() - pad[2]
        self._close_rect = QRectF()
        if self._show_close:
            close_size = info["close_size"]
            close_rect = QRectF(right - close_size, rect.center().y() - close_size / 2.0, close_size, close_size)
            self._close_rect = close_rect
            right -= close_size + info["close_gap"]
            ElIcons.paint(painter, close_rect, "close", self.color("TextSecondary"))
        draw_text(
            painter,
            QRectF(x, rect.top(), max(0.0, right - x), rect.height()),
            self._message,
            info["font"],
            fg,
            align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            elide=True,
        )

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if (
            self._show_close
            and event.button() == Qt.MouseButton.LeftButton
            and self._close_rect.contains(event.position())
        ):
            self.close()
            event.accept()
            return
        super().mouseReleaseEvent(event)

    def close(self) -> bool:  # noqa: A003
        if not self._is_open:
            return True
        self._is_open = False
        self._timer.stop()
        self.hide()
        ElOverlayManager.unregister(self)
        host = self._host
        stack = ElMessage._stacks.get(host)
        if stack and self in stack:
            stack.remove(self)
            if not stack:
                ElMessage._stacks.pop(host, None)
        self.closed.emit()
        if host is not None:
            ElMessage._relayout_stack(host)
        return True

    def close_overlay(self) -> bool:
        """经 :class:`ElOverlayManager` 统一关闭此消息。"""
        return self.close()

    @classmethod
    def _relayout_stack(cls, window: QWidget) -> None:
        stack = [m for m in cls._stacks.get(window, []) if m._is_open]
        if not stack:
            return
        offset = float(ElTheme.token("ElMessageOffset"))
        gap = float(ElTheme.token("ElMessageGap")[3])
        y = offset
        for message in stack:
            hint = message.sizeHint()
            message.resize(hint)
            x = (window.width() - hint.width()) / 2.0
            message.move(int(round(x)), int(round(y)))
            message.raise_()
            y += hint.height() + gap

    @classmethod
    def show(
        cls,
        text: str = "",
        message_type: ElMessageType | str = ElMessageType.INFO,
        duration: int = 3000,
        *,
        show_close: bool = False,
        window=None,
    ) -> ElMessageHandle:
        """显示一条全局提示。"""
        return ElMessageHandle(
            cls(text, message_type=message_type, duration=duration, show_close=show_close, window=window)
        )

    @classmethod
    def success(cls, text: str = "", duration: int = 3000, **kwargs) -> ElMessageHandle:
        return cls.show(text, ElMessageType.SUCCESS, duration, **kwargs)

    @classmethod
    def warning(cls, text: str = "", duration: int = 3000, **kwargs) -> ElMessageHandle:
        return cls.show(text, ElMessageType.WARNING, duration, **kwargs)

    @classmethod
    def info(cls, text: str = "", duration: int = 3000, **kwargs) -> ElMessageHandle:
        return cls.show(text, ElMessageType.INFO, duration, **kwargs)

    @classmethod
    def error(cls, text: str = "", duration: int = 3000, **kwargs) -> ElMessageHandle:
        return cls.show(text, ElMessageType.ERROR, duration, **kwargs)

    @classmethod
    def close_all(cls, window=None) -> None:
        """关闭全部消息；传入 ``window`` 时仅关闭该窗口宿主上的消息。"""
        if window is not None:
            host = resolve_host_window(window)
            if host is None:
                return
            stacks = [list(cls._stacks.get(host, []))]
        else:
            stacks = [list(stack) for stack in list(cls._stacks.values())]
        for stack in stacks:
            for message in stack:
                message.close()


class ElNotificationHandle:
    """``ElNotification.show`` 返回的句柄。"""

    def __init__(self, notification: "ElNotification") -> None:
        self._notification = notification
        self.closed = notification.closed

    @property
    def is_open(self) -> bool:
        return self._notification is not None and self._notification._is_open

    def close(self) -> None:
        if self._notification is not None:
            self._notification.close()


class ElNotification(ElWidget):
    """通知（对应 ``ElNotification`` / ``ElNotification``）。"""

    closed = ElSignal()
    _stacks: weakref.WeakKeyDictionary = weakref.WeakKeyDictionary()

    def __init__(
        self,
        title: str = "",
        message: str = "",
        *,
        message_type: ElMessageType | str = ElMessageType.INFO,
        position: ElNotificationPosition | str = ElNotificationPosition.TOP_RIGHT,
        duration: int = 4500,
        show_close: bool = True,
        window=None,
    ) -> None:
        super().__init__(None)
        self._title = str(title or "")
        self._message = str(message or "")
        self._message_type = coerce_enum(message_type, ElMessageType)
        self._position = coerce_enum(position, ElNotificationPosition)
        self._duration = int(duration)
        self._show_close = bool(show_close)
        self._close_rect = QRectF()
        self._is_open = False
        self._host = resolve_host_window(window)
        if self._host is None:
            raise RuntimeError("ElNotification 需要一个可见窗口。")
        self.setParent(self._host)
        self._timer = QTimer(self)
        self._timer.setSingleShot(True)
        self._timer.timeout.connect(self.close)
        by_position = ElNotification._stacks.setdefault(self._host, {})
        by_position.setdefault(self._position.value, []).append(self)
        self._is_open = True
        QWidget.show(self)
        self._relayout_stack(self._host, self._position)
        self.raise_()
        ElOverlayManager.register(self)
        if self._duration > 0:
            self._timer.start(self._duration)

    def _title_font(self):
        return self.make_font("ElNotificationTitleFontSize", int(self.token("ElNotificationTitleFontWeight")))

    def _message_font(self):
        return self.make_font("ElNotificationFontSize", 400)

    def _icon_info(self):
        return _message_type_info(self._message_type.value)

    def _metrics(self):
        pad = self.token("ElNotificationPadding")
        title_font = self._title_font()
        message_font = self._message_font()
        title_metrics = QFontMetricsF(title_font)
        message_metrics = QFontMetricsF(message_font)
        icon_size = float(self.token("ElNotificationIconSize"))
        icon_gap = float(self.token("ElNotificationIconGap")[0])
        close_size = float(self.token("ElNotificationCloseSize")) if self._show_close else 0.0
        close_gap = float(self.token("ElNotificationCloseGap")[0]) if self._show_close else 0.0
        width = float(self.token("ElNotificationWidth"))
        inner_width = max(10.0, width - pad[0] - pad[2] - icon_size - icon_gap - (close_gap + close_size if self._show_close else 0.0))
        title_gap = float(self.token("ElNotificationTitleGap")[3]) if self._title and self._message else 0.0
        title_h = title_metrics.height() if self._title else 0.0
        if self._message:
            message_h = message_metrics.boundingRect(
                QRectF(0, 0, inner_width, 100000.0),
                int(Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignTop | Qt.TextFlag.TextWordWrap),
                self._message,
            ).height()
        else:
            message_h = 0.0
        content_h = max(title_h + title_gap + message_h, icon_size, close_size)
        height = content_h + pad[1] + pad[3]
        return {
            "pad": pad,
            "title_font": title_font,
            "message_font": message_font,
            "title_metrics": title_metrics,
            "message_metrics": message_metrics,
            "icon_size": icon_size,
            "icon_gap": icon_gap,
            "close_size": close_size,
            "close_gap": close_gap,
            "width": width,
            "inner_width": inner_width,
            "title_gap": title_gap,
            "title_h": title_h,
            "message_h": message_h,
            "height": height,
        }

    def sizeHint(self) -> QSize:  # noqa: N802
        info = self._metrics()
        return QSize(int(round(info["width"])), int(round(info["height"])))

    def paint_content(self, painter) -> None:
        info = self._metrics()
        rect = QRectF(self.rect())
        pad = info["pad"]
        paint_box(
            painter,
            rect,
            bg=self.color("BgOverlay"),
            border=self.color("BorderLight"),
            border_width=float(self.token("ElNotificationBorderWidth")[0]),
            radius=float(self.token("ElNotificationRadius")),
        )
        icon_name, token = self._icon_info()
        icon_size = info["icon_size"]
        x = rect.left() + pad[0]
        icon_rect = QRectF(x, rect.top() + pad[1] + 1, icon_size, icon_size)
        ElIcons.paint(painter, icon_rect, icon_name, self.color(token))
        x += icon_size + info["icon_gap"]
        right = rect.right() - pad[2]
        self._close_rect = QRectF()
        if self._show_close:
            close_size = info["close_size"]
            close_rect = QRectF(right - close_size, rect.top() + pad[1] + 1, close_size, close_size)
            self._close_rect = close_rect
            right -= close_size + info["close_gap"]
            ElIcons.paint(painter, close_rect, "close", self.color("TextSecondary"))
        content_w = max(0.0, right - x)
        y = rect.top() + pad[1]
        if self._title:
            draw_text(
                painter,
                QRectF(x, y, content_w, info["title_h"]),
                self._title,
                info["title_font"],
                self.color("TextPrimary"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
            y += info["title_h"] + info["title_gap"]
        if self._message:
            painter.setFont(info["message_font"])
            painter.setPen(to_qcolor(self.color("TextRegular")))
            painter.drawText(
                QRectF(x, y, content_w, info["message_h"] + 1.0),
                int(Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignTop | Qt.TextFlag.TextWordWrap),
                self._message,
            )

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if (
            self._show_close
            and event.button() == Qt.MouseButton.LeftButton
            and self._close_rect.contains(event.position())
        ):
            self.close()
            event.accept()
            return
        super().mouseReleaseEvent(event)

    def close(self) -> bool:  # noqa: A003
        if not self._is_open:
            return True
        self._is_open = False
        self._timer.stop()
        self.hide()
        ElOverlayManager.unregister(self)
        host = self._host
        by_position = ElNotification._stacks.get(host)
        if by_position is not None:
            stack = by_position.get(self._position.value)
            if stack and self in stack:
                stack.remove(self)
                if not stack:
                    by_position.pop(self._position.value, None)
            if not by_position:
                ElNotification._stacks.pop(host, None)
        self.closed.emit()
        if host is not None:
            ElNotification._relayout_stack(host, self._position)
        return True

    def close_overlay(self) -> bool:
        """经 :class:`ElOverlayManager` 统一关闭此通知。"""
        return self.close()

    @classmethod
    def _relayout_stack(cls, window: QWidget, position: ElNotificationPosition) -> None:
        by_position = cls._stacks.get(window)
        stack = [n for n in (by_position or {}).get(position.value, []) if n._is_open]
        if not stack:
            return
        offset = float(ElTheme.token("ElNotificationOffset"))
        gap = float(ElTheme.token("ElNotificationGap")[3])
        top = position in (ElNotificationPosition.TOP_RIGHT, ElNotificationPosition.TOP_LEFT)
        left = position in (ElNotificationPosition.TOP_LEFT, ElNotificationPosition.BOTTOM_LEFT)
        y = offset if top else window.height() - offset
        for note in stack:
            hint = note.sizeHint()
            note.resize(hint)
            if top:
                ny = y
                y += hint.height() + gap
            else:
                ny = y - hint.height()
                y -= hint.height() + gap
            nx = offset if left else window.width() - offset - hint.width()
            note.move(int(round(nx)), int(round(ny)))
            note.raise_()

    @classmethod
    def show(
        cls,
        title: str = "",
        message: str = "",
        message_type: ElMessageType | str = ElMessageType.INFO,
        *,
        position: ElNotificationPosition | str = ElNotificationPosition.TOP_RIGHT,
        duration: int = 4500,
        show_close: bool = True,
        window=None,
    ) -> ElNotificationHandle:
        return ElNotificationHandle(
            cls(
                title,
                message,
                message_type=message_type,
                position=position,
                duration=duration,
                show_close=show_close,
                window=window,
            )
        )

    @classmethod
    def success(cls, title: str = "", message: str = "", **kwargs) -> ElNotificationHandle:
        return cls.show(title, message, ElMessageType.SUCCESS, **kwargs)

    @classmethod
    def warning(cls, title: str = "", message: str = "", **kwargs) -> ElNotificationHandle:
        return cls.show(title, message, ElMessageType.WARNING, **kwargs)

    @classmethod
    def info(cls, title: str = "", message: str = "", **kwargs) -> ElNotificationHandle:
        return cls.show(title, message, ElMessageType.INFO, **kwargs)

    @classmethod
    def error(cls, title: str = "", message: str = "", **kwargs) -> ElNotificationHandle:
        return cls.show(title, message, ElMessageType.ERROR, **kwargs)

    @classmethod
    def close_all(cls, window=None) -> None:
        """关闭全部通知；传入 ``window`` 时仅关闭该窗口宿主上的通知。"""
        notes: list[ElNotification] = []
        if window is not None:
            host = resolve_host_window(window)
            if host is None:
                return
            for stack in (cls._stacks.get(host) or {}).values():
                notes.extend(stack)
        else:
            for by_position in list(cls._stacks.values()):
                for stack in by_position.values():
                    notes.extend(stack)
        for note in notes:
            note.close()


# ═══════════════════════════════════════════════════════════════════════════
# MessageBox
# ═══════════════════════════════════════════════════════════════════════════
class ElMessageBoxOptions:
    """消息框选项（对应 WPF ``ElMessageBoxOptions``）。"""

    def __init__(
        self,
        title: str | None = None,
        message: str = "",
        *,
        type: str = "Info",
        confirm_button_text: str | None = None,
        cancel_button_text: str | None = None,
        show_cancel_button: bool = True,
        show_close: bool = True,
        close_on_click_modal: bool = True,
        close_on_press_escape: bool = True,
        distinguish_cancel_and_close: bool = False,
        input_type: str = "Text",
        input_value: str = "",
        input_placeholder: str = "",
        input_pattern: str | None = None,
        input_validator=None,
        input_error_message: str | None = None,
    ) -> None:
        self.title = title
        self.message = message
        self.type = type
        self.confirm_button_text = confirm_button_text
        self.cancel_button_text = cancel_button_text
        self.show_cancel_button = show_cancel_button
        self.show_close = show_close
        self.close_on_click_modal = close_on_click_modal
        self.close_on_press_escape = close_on_press_escape
        self.distinguish_cancel_and_close = distinguish_cancel_and_close
        self.input_type = input_type
        self.input_value = input_value
        self.input_placeholder = input_placeholder
        self.input_pattern = input_pattern
        self.input_validator = input_validator
        self.input_error_message = input_error_message


class ElMessageBox(_PanelOverlay):
    """消息框（对应 ``ElMessageBox``）。"""

    def __init__(
        self,
        message: str = "",
        *,
        title: str | None = None,
        options: ElMessageBoxOptions | None = None,
        window=None,
    ) -> None:
        opts = options or ElMessageBoxOptions(title, message)
        super().__init__(
            modal=True,
            close_on_click_modal=opts.close_on_click_modal,
            close_on_press_escape=opts.close_on_press_escape,
            show_close=opts.show_close,
        )
        self._token_prefix = "ElMessageBox"
        self._options = opts
        self._message = str(opts.message or "")
        self._title_text = opts.title if opts.title is not None else self._locale_title(opts.type)
        self._title = self._title_text
        self._type_name = opts.type
        self._has_input = bool(getattr(opts, "_prompt_mode", False))
        self._error_text = ""
        self._result_confirmed = False
        self._result_value = None
        self._closed_by_cancel = False
        self._confirm_rect = QRectF()
        self._cancel_rect = QRectF()
        self._hover_button: str | None = None
        self._input: QLineEdit | None = None
        self._input_rect = QRectF()
        self._loop: QEventLoop | None = None

    def _locale_title(self, type_name: str) -> str:
        locale = self.locale()
        if str(type_name).lower() == "confirm":
            return locale.text("el.messagebox.confirmTitle", "确认")
        if str(type_name).lower() == "prompt":
            return locale.text("el.messagebox.promptTitle", "输入")
        return locale.text("el.messagebox.alertTitle", "提示")

    # -- 尺寸 -------------------------------------------------------------
    def _icon_info(self):
        return _message_type_info(self._type_name if str(self._type_name).lower() not in ("confirm", "prompt") else "Info")

    def _message_font(self):
        return self.make_font("ElMessageBoxFontSize", 400)

    def _title_font(self):
        return self.make_font("ElMessageBoxTitleFontSize", int(self.token("ElMessageBoxTitleFontWeight")))

    def _header_height(self) -> float:
        if not self._title:
            return 0.0
        metrics = QFontMetricsF(self._title_font())
        close_size = float(self.token("ElMessageBoxCloseSize"))
        return max(metrics.height(), close_size)

    def _header_content_rect(self) -> tuple[QRectF, QRectF]:
        panel = self._panel_rect()
        pad = self.token("ElMessageBoxPadding")
        close_size = float(self.token("ElMessageBoxCloseSize"))
        close_gap = float(self.token("ElMessageBoxCloseGap")[0])
        y = panel.top() + pad[1]
        height = self._header_height()
        close_rect = QRectF(
            panel.right() - pad[2] - close_size,
            y + (height - close_size) / 2.0,
            close_size,
            close_size,
        )
        title_right = close_rect.left() - close_gap if self._show_close else panel.right() - pad[2]
        title_rect = QRectF(
            panel.left() + pad[0], y, max(0.0, title_right - panel.left() - pad[0]), height
        )
        return title_rect, close_rect

    def _paint_header(self, painter, panel: QRectF) -> None:
        _title_rect, close_rect = self._header_content_rect()
        self._close_rect = close_rect
        if self._show_close:
            ElIcons.paint(painter, close_rect, "close", self.color("TextSecondary"))

    def _button_font(self):
        return self.make_font("ElButtonFontSizeDefault", int(self.token("ElButtonFontWeight")))

    def _button_metrics(self):
        font = self._button_font()
        metrics = QFontMetricsF(font)
        height = float(self.token("ElButtonHeightDefault"))
        pad = self.token("ElButtonPaddingDefault")
        confirm_text = self._options.confirm_button_text or self.locale().text("el.common.confirm", "确定")
        cancel_text = self._options.cancel_button_text or self.locale().text("el.common.cancel", "取消")
        confirm_w = metrics.horizontalAdvance(confirm_text) + pad[0] + pad[2]
        cancel_w = metrics.horizontalAdvance(cancel_text) + pad[0] + pad[2] if self._options.show_cancel_button else 0.0
        gap = float(self.token("ElMessageBoxButtonGap")[0]) if self._options.show_cancel_button else 0.0
        return {
            "font": font,
            "metrics": metrics,
            "height": height,
            "pad": pad,
            "confirm_text": confirm_text,
            "cancel_text": cancel_text,
            "confirm_w": confirm_w,
            "cancel_w": cancel_w,
            "gap": gap,
            "buttons_w": confirm_w + cancel_w + gap,
        }

    def _panel_layout(self):
        pad = self.token("ElMessageBoxPadding")
        width = float(self.token("ElMessageBoxWidth"))
        header_h = self._header_height()
        icon_size = float(self.token("ElMessageBoxIconSize"))
        icon_gap = float(self.token("ElMessageBoxIconGap")[2])
        title_font = self._title_font()
        msg_font = self._message_font()
        title_metrics = QFontMetricsF(title_font)
        msg_metrics = QFontMetricsF(msg_font)
        inner_w = max(10.0, width - pad[0] - pad[2])
        text_w = max(10.0, inner_w - icon_size - icon_gap)
        title_gap = float(self.token("ElMessageBoxTitleGap")[3]) if self._title else 0.0
        title_h = title_metrics.height() if self._title else 0.0
        msg_rect_h = msg_metrics.boundingRect(
            QRectF(0, 0, text_w, 100000.0),
            int(Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignTop | Qt.TextFlag.TextWordWrap),
            self._message,
        ).height()
        input_margin = float(self.token("ElMessageBoxInputMargin")[1]) if self._has_input else 0.0
        input_h = float(self.token("ElInputHeightDefault")) if self._has_input else 0.0
        footer_gap = float(self.token("ElMessageBoxFooterGap")[1])
        bm = self._button_metrics()
        error_h = msg_metrics.height() if self._error_text else 0.0
        content_h = max(title_h + title_gap + msg_rect_h, icon_size) + input_margin + input_h + (error_h + 4 if self._error_text else 0.0) + footer_gap + bm["height"]
        height = header_h + pad[1] + content_h + pad[3]
        return {
            "pad": pad,
            "width": width,
            "header_h": header_h,
            "icon_size": icon_size,
            "icon_gap": icon_gap,
            "title_font": title_font,
            "msg_font": msg_font,
            "title_metrics": title_metrics,
            "msg_metrics": msg_metrics,
            "inner_w": inner_w,
            "text_w": text_w,
            "title_gap": title_gap,
            "title_h": title_h,
            "msg_h": msg_rect_h,
            "input_margin": input_margin,
            "input_h": input_h,
            "error_h": error_h,
            "footer_gap": footer_gap,
            "bm": bm,
            "height": height,
        }

    def _panel_rect(self) -> QRectF:
        info = self._panel_layout()
        host_w = max(1, self.width() or 1)
        host_h = max(1, self.height() or 1)
        box_w = min(info["width"], max(1.0, host_w - 24.0))
        box_h = min(info["height"], max(1.0, host_h - 24.0))
        return QRectF((host_w - box_w) / 2.0, (host_h - box_h) / 2.0, box_w, box_h)

    def _header_rect(self) -> QRectF:
        panel = self._panel_rect()
        return QRectF(panel.left(), panel.top(), panel.width(), self._header_height())

    def _body_rect(self) -> QRectF:
        return self._panel_rect()

    def _content_rect(self) -> QRectF:
        info = self._panel_layout()
        panel = self._panel_rect()
        return QRectF(
            panel.left() + info["pad"][0],
            panel.top() + info["header_h"] + info["pad"][1],
            max(0.0, panel.width() - info["pad"][0] - info["pad"][2]),
            max(0.0, panel.height() - info["header_h"] - info["pad"][1] - info["pad"][3]),
        )

    def _button_rects(self):
        info = self._panel_layout()
        content = self._content_rect()
        bm = info["bm"]
        y = content.bottom() - bm["height"]
        confirm_rect = QRectF(content.right() - bm["confirm_w"], y, bm["confirm_w"], bm["height"])
        cancel_rect = QRectF(
            confirm_rect.left() - bm["gap"] - bm["cancel_w"],
            y,
            bm["cancel_w"],
            bm["height"],
        )
        return confirm_rect, cancel_rect

    def _update_input(self) -> None:
        if not self._has_input:
            return
        content = self._content_rect()
        info = self._panel_layout()
        # 输入框位于消息文本下方
        y = content.top() + max(info["title_h"] + info["title_gap"] + info["msg_h"], info["icon_size"]) + info["input_margin"]
        x = content.left()
        self._input_rect = QRectF(x, y, content.width(), info["input_h"])
        if self._input is None:
            self._input = QLineEdit(self)
            self._input.setText(self._options.input_value or "")
            self._input.setPlaceholderText(self._options.input_placeholder or "")
            if str(self._options.input_type).lower() == "password":
                self._input.setEchoMode(QLineEdit.EchoMode.Password)
            self._input.installEventFilter(self)
            self._style_input()
        self._input.setGeometry(
            int(self._input_rect.left() + 11),
            int(self._input_rect.top()),
            max(0, int(self._input_rect.width() - 22)),
            int(self._input_rect.height()),
        )
        self._input.show()
        self._input.raise_()

    def _style_input(self) -> None:
        if self._input is None:
            return
        font = self.make_font("ElInputFontSizeDefault", 400)
        family = font.family()
        size = font.pixelSize()
        color = self.color("TextRegular").to_hex()
        self._input.setStyleSheet(
            "QLineEdit { background: transparent; border: none; outline: none; "
            f"font-family: '{family}'; font-size: {size}px; color: {color}; }}"
        )

    def _on_theme_changed(self) -> None:
        self._style_input()
        super()._on_theme_changed()

    def eventFilter(self, obj, event) -> bool:  # noqa: N802
        if obj is self._input and event.type() == QEvent.Type.Resize:
            pass
        return super().eventFilter(obj, event)

    def paint_content(self, painter) -> None:
        super().paint_content(painter)
        info = self._panel_layout()
        content = self._content_rect()
        icon_name, token = self._icon_info()
        icon_size = info["icon_size"]
        x = content.left()
        y = content.top()
        if str(self._type_name).lower() not in ("confirm", "prompt") or self._type_name in ("Info", "Success", "Warning", "Error", "info", "success", "warning", "error"):
            icon_rect = QRectF(x, y + 1, icon_size, icon_size)
            ElIcons.paint(painter, icon_rect, icon_name, self.color(token))
        x += icon_size + info["icon_gap"]
        text_w = max(0.0, content.right() - x)
        title_top = y
        if self._title:
            draw_text(
                painter,
                QRectF(x, title_top, text_w, info["title_h"]),
                self._title,
                info["title_font"],
                self.color("TextPrimary"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
        msg_top = title_top + info["title_h"] + info["title_gap"]
        painter.setFont(info["msg_font"])
        painter.setPen(to_qcolor(self.color("TextRegular")))
        painter.drawText(
            QRectF(x, msg_top, text_w, info["msg_h"] + 1.0),
            int(Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignTop | Qt.TextFlag.TextWordWrap),
            self._message,
        )
        if self._has_input:
            paint_box(
                painter,
                self._input_rect,
                bg=self.color("BgBase"),
                border=self.color("Border"),
                border_width=float(self.token("ElInputBorderWidth")[0]),
                radius=float(self.token("ElInputRadius")),
            )
        if self._error_text:
            error_top = self._input_rect.bottom() + 4 if self._has_input else msg_top + info["msg_h"] + 4
            draw_text(
                painter,
                QRectF(x, error_top, text_w, info["error_h"]),
                self._error_text,
                info["msg_font"],
                self.color("Danger"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignTop,
            )
        confirm_rect, cancel_rect = self._button_rects()
        self._confirm_rect = confirm_rect
        self._cancel_rect = cancel_rect
        bm = info["bm"]
        radius = float(self.token("ElButtonRadius"))
        if self._options.show_cancel_button:
            hovered = self._hover_button == "cancel"
            if hovered:
                bg, border, fg = self.color("PrimaryLight9"), self.color("PrimaryLight7"), self.color("Primary")
            else:
                bg, border, fg = self.color("BgBase"), self.color("Border"), self.color("TextRegular")
            paint_box(painter, cancel_rect, bg=bg, border=border, border_width=1.0, radius=radius)
            draw_text(painter, cancel_rect, bm["cancel_text"], bm["font"], fg, align=Qt.AlignmentFlag.AlignCenter)
        hovered = self._hover_button == "confirm"
        bg = self.color("PrimaryLight3") if hovered else self.color("Primary")
        paint_box(painter, confirm_rect, bg=bg, radius=radius)
        draw_text(painter, confirm_rect, bm["confirm_text"], bm["font"], self.color("White"), align=Qt.AlignmentFlag.AlignCenter)

    # -- 交互 -------------------------------------------------------------
    def _confirm(self) -> None:
        if self._has_input and self._input is not None:
            value = self._input.text()
            error = self._validate_input(value)
            if error:
                self._error_text = error
                self._update_layout()
                self._refresh()
                return
            self._result_value = value
        self._result_confirmed = True
        self._finish()

    def _validate_input(self, value: str) -> str | None:
        pattern = self._options.input_pattern
        validator = self._options.input_validator
        if pattern:
            try:
                matched = re.search(pattern, value) is not None
            except re.error:
                matched = False
            if not matched:
                return self._options.input_error_message or self.locale().text("el.messagebox.inputError", "输入的数据不合法!")
        if callable(validator):
            try:
                ok = bool(validator(value))
            except Exception:
                ok = False
            if not ok:
                return self._options.input_error_message or self.locale().text("el.messagebox.inputError", "输入的数据不合法!")
        return None

    def _cancel(self) -> None:
        self._result_confirmed = False
        self._result_value = None
        self._closed_by_cancel = True
        self._finish()

    def _finish(self) -> None:
        self._do_close()
        if self._loop is not None:
            self._loop.quit()

    def close(self) -> bool:  # noqa: A003
        if self._is_open:
            self._cancel()
        return True

    def mousePressEvent(self, event) -> None:  # noqa: N802
        pos = event.position()
        if event.button() == Qt.MouseButton.LeftButton:
            if self._close_hit(pos):
                self._cancel()
                event.accept()
                return
            if self._confirm_rect.contains(pos):
                self._confirm()
                event.accept()
                return
            if self._options.show_cancel_button and self._cancel_rect.contains(pos):
                self._cancel()
                event.accept()
                return
            if self._panel_rect().contains(pos):
                return
            if self._close_on_click_modal:
                self._cancel()
                event.accept()
                return
        super().mousePressEvent(event)

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        pos = event.position()
        hover = None
        if self._confirm_rect.contains(pos):
            hover = "confirm"
        elif self._options.show_cancel_button and self._cancel_rect.contains(pos):
            hover = "cancel"
        if hover != self._hover_button:
            self._hover_button = hover
            self.update()
        super().mouseMoveEvent(event)

    def keyPressEvent(self, event) -> None:  # noqa: N802
        if event.key() in (Qt.Key.Key_Return, Qt.Key.Key_Enter):
            self._confirm()
            event.accept()
            return
        if event.key() == Qt.Key.Key_Escape and self._close_on_press_escape:
            self._cancel()
            event.accept()
            return
        super().keyPressEvent(event)

    def open(self, window=None) -> None:
        super().open(window)
        self._update_input()

    def _update_layout(self) -> None:
        super()._update_layout()
        if getattr(self, "_input", None) is not None or getattr(self, "_has_input", False):
            self._update_input()

    def _run(self, window=None):
        self.open(window)
        self._update_input()
        self._loop = QEventLoop()
        self._loop.exec()
        self._loop = None
        self.deleteLater()
        return self._result_confirmed, self._result_value

    # -- 静态入口 ---------------------------------------------------------
    @classmethod
    def alert(
        cls,
        message: str,
        title: str | None = None,
        *,
        window=None,
        confirm_button_text: str | None = None,
        type: str = "Info",
        show_close: bool = True,
        close_on_click_modal: bool = True,
        close_on_press_escape: bool = True,
    ) -> bool:
        options = ElMessageBoxOptions(
            title,
            message,
            type=type,
            confirm_button_text=confirm_button_text,
            show_cancel_button=False,
            show_close=show_close,
            close_on_click_modal=close_on_click_modal,
            close_on_press_escape=close_on_press_escape,
        )
        box = cls(message, title=title, options=options)
        confirmed, _ = box._run(window)
        return confirmed

    @classmethod
    def confirm(
        cls,
        message: str,
        title: str | None = None,
        *,
        window=None,
        confirm_button_text: str | None = None,
        cancel_button_text: str | None = None,
        type: str = "Confirm",
        show_close: bool = True,
        close_on_click_modal: bool = True,
        close_on_press_escape: bool = True,
    ) -> bool:
        options = ElMessageBoxOptions(
            title,
            message,
            type=type,
            confirm_button_text=confirm_button_text,
            cancel_button_text=cancel_button_text,
            show_cancel_button=True,
            show_close=show_close,
            close_on_click_modal=close_on_click_modal,
            close_on_press_escape=close_on_press_escape,
        )
        box = cls(message, title=title, options=options)
        confirmed, _ = box._run(window)
        return confirmed

    @classmethod
    def prompt(
        cls,
        message: str,
        title: str | None = None,
        *,
        window=None,
        input_value: str = "",
        input_placeholder: str = "",
        input_type: str = "Text",
        input_pattern: str | None = None,
        input_validator=None,
        input_error_message: str | None = None,
        confirm_button_text: str | None = None,
        cancel_button_text: str | None = None,
        show_close: bool = True,
        close_on_click_modal: bool = True,
        close_on_press_escape: bool = True,
    ) -> str | None:
        options = ElMessageBoxOptions(
            title,
            message,
            type="Prompt",
            confirm_button_text=confirm_button_text,
            cancel_button_text=cancel_button_text,
            show_cancel_button=True,
            show_close=show_close,
            close_on_click_modal=close_on_click_modal,
            close_on_press_escape=close_on_press_escape,
            input_type=input_type,
            input_value=input_value,
            input_placeholder=input_placeholder,
            input_pattern=input_pattern,
            input_validator=input_validator,
            input_error_message=input_error_message,
        )
        options._prompt_mode = True
        box = cls(message, title=title, options=options)
        confirmed, value = box._run(window)
        return value if confirmed else None


# ═══════════════════════════════════════════════════════════════════════════
# Loading
# ═══════════════════════════════════════════════════════════════════════════
class ElLoadingHandle:
    """``ElLoading.show`` 返回的句柄。"""

    def __init__(self, loading: "ElLoading") -> None:
        self._loading = loading

    @property
    def is_open(self) -> bool:
        return self._loading is not None and self._loading._is_open

    def close(self) -> None:
        if self._loading is not None:
            self._loading.close()


class ElLoading(ElWidget):
    """加载遮罩（对应 ``ElLoading``）。"""

    def __init__(self, target: QWidget, text: str = "") -> None:
        super().__init__(target)
        self.setAttribute(Qt.WidgetAttribute.WA_NoSystemBackground, True)
        self._target = target
        self._text = str(text or "")
        self._angle = 0.0
        self._is_open = True
        self._timer = QTimer(self)
        self._timer.setInterval(16)
        self._timer.timeout.connect(self._tick)
        self._timer.start()
        target.installEventFilter(self)
        self._sync_geometry()
        QWidget.show(self)
        self.raise_()
        ElOverlayManager.register(self)

    def _sync_geometry(self) -> None:
        self.setGeometry(0, 0, self._target.width(), self._target.height())

    def _tick(self) -> None:
        duration = float(self.token("ElIconSpinDuration")) or 1000.0
        self._angle = (self._angle + 360.0 * 16.0 / duration) % 360.0
        self.update()

    def eventFilter(self, obj, event) -> bool:  # noqa: N802
        if obj is self._target and event.type() == QEvent.Type.Resize:
            self._sync_geometry()
        return super().eventFilter(obj, event)

    def _font(self):
        return self.make_font("ElLoadingFontSize", 400)

    def paint_content(self, painter) -> None:
        rect = QRectF(self.rect())
        opacity = float(self.token("ElLoadingMaskOpacity"))
        bg = self.color("BgBase").with_alpha(int(round(opacity * 255)))
        painter.fillRect(rect, to_qcolor(bg))
        icon_size = float(self.token("ElLoadingIconSize"))
        font = self._font()
        metrics = QFontMetricsF(font)
        text_gap = float(self.token("ElLoadingTextGap")[1]) if self._text else 0.0
        total_h = icon_size + text_gap + (metrics.height() if self._text else 0.0)
        top = rect.center().y() - total_h / 2.0
        icon_rect = QRectF(rect.center().x() - icon_size / 2.0, top, icon_size, icon_size)
        painter.save()
        painter.translate(icon_rect.center())
        painter.rotate(self._angle)
        local = QRectF(-icon_size / 2.0, -icon_size / 2.0, icon_size, icon_size)
        ElIcons.paint(painter, local, "loading", self.color("Primary"))
        painter.restore()
        if self._text:
            draw_text(
                painter,
                QRectF(rect.left(), top + icon_size + text_gap, rect.width(), metrics.height()),
                self._text,
                font,
                self.color("Primary"),
                align=Qt.AlignmentFlag.AlignCenter,
            )

    def close(self) -> bool:  # noqa: A003
        if not self._is_open:
            return True
        self._is_open = False
        self._timer.stop()
        ElOverlayManager.unregister(self)
        try:
            self._target.removeEventFilter(self)
        except RuntimeError:
            pass
        self.hide()
        if getattr(self._target, "_elqt_loading", None) is self:
            setattr(self._target, "_elqt_loading", None)
        self.deleteLater()
        return True

    def close_overlay(self) -> bool:
        """经 :class:`ElOverlayManager` 统一关闭加载遮罩。"""
        return self.close()

    @classmethod
    def show(cls, target: QWidget | None = None, text: str = "") -> ElLoadingHandle:  # noqa: A003
        """在目标控件（默认当前活动窗口）上显示加载遮罩。"""
        host = target
        if host is None:
            host = resolve_host_window(None)
        if host is None:
            raise RuntimeError("ElLoading.show 需要一个目标控件或可见窗口。")
        existing = getattr(host, "_elqt_loading", None)
        if existing is not None and getattr(existing, "_is_open", False):
            existing._text = str(text or "")
            existing.update()
            return ElLoadingHandle(existing)
        loading = cls(host, text)
        setattr(host, "_elqt_loading", loading)
        return ElLoadingHandle(loading)

    @classmethod
    def hide(cls, target: QWidget | None = None) -> None:
        host = target if target is not None else resolve_host_window(None)
        if host is None:
            return
        existing = getattr(host, "_elqt_loading", None)
        if existing is not None and getattr(existing, "_is_open", False):
            existing.close()
