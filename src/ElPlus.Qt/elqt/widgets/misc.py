"""杂项控件：分割面板、工具栏、状态栏、引导、向导、命令面板、提及、路径选择、
侧边面板、自定义滚动条、水印、列表框、搜索框与通知中心。
"""

from __future__ import annotations

import os
from dataclasses import dataclass

from PySide6.QtCore import QEvent, QPoint, QPointF, QRect, QRectF, QSize, Qt, QTimer
from PySide6.QtGui import QFontMetricsF, QPainter, QPainterPath, QPen
from PySide6.QtWidgets import (
    QBoxLayout,
    QFileDialog,
    QLineEdit,
    QSizePolicy,
    QVBoxLayout,
    QWidget,
)

from .._signal import ElSignal
from ..color import ElColor
from ..icons import ElIcons
from ..overlay import ElOverlay
from ..painting import draw_text, paint_box, to_qcolor
from ..theme import ElTheme
from ..widget_base import ElWidget
from .button import ElButton


def _clamp(value: float, low: float, high: float) -> float:
    """把数值钳制到闭区间 [low, high]。"""
    return max(low, min(high, value))


def _invoke_callback(callback, *args) -> None:
    """调用可选回调；无参回调也能兼容。"""
    if not callable(callback):
        return
    try:
        callback(*args)
    except TypeError:
        callback()


class ElSplitter(ElWidget):
    """分割面板（对应 ``ElSplitter``）：左右或上下两栏，可拖拽分隔条调整比例。

    ``split="Horizontal"`` 表示左右两栏，``split="Vertical"`` 表示上下两栏；
    支持 ``panels`` 列表或 ``add(widget, size=None)`` 添加子控件。
    """

    resized = ElSignal()

    def __init__(
        self,
        split: str = "Horizontal",
        *,
        panels: list | None = None,
        first_size: float | None = None,
        second_size: float | None = None,
        ratio: float | None = None,
        min_size=None,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._split = self._normalize_split(split)
        self._panels: list[dict] = []
        self._divider_rects: list[QRectF] = []
        self._last_sizes: list[float] = []
        self._min_size_value = min_size
        self._first_hint = None if first_size is None else float(first_size)
        self._second_hint = None if second_size is None else float(second_size)
        self._pending_size_hints = ratio is None and (
            first_size is not None or second_size is not None
        )
        self._ratio_explicit = ratio is not None
        self._ratio = 0.5 if ratio is None else _clamp(float(ratio), 0.0, 1.0)
        self._drag_index = -1
        self._drag_origin = QPointF()
        self._drag_sizes: list[float] = []
        self._hover_divider = -1
        self.setMouseTracking(True)
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Expanding)
        for item in panels or []:
            if isinstance(item, (tuple, list)) and len(item) == 2:
                self.add(item[0], size=item[1])
            else:
                self.add(item)

    # -- 属性 -------------------------------------------------------------
    @staticmethod
    def _normalize_split(value) -> str:
        text = str(value or "Horizontal").strip().lower()
        return "Vertical" if text.startswith("v") else "Horizontal"

    @property
    def split(self) -> str:
        """分割方向：``Horizontal``（左右两栏）或 ``Vertical``（上下两栏）。"""
        return self._split

    @split.setter
    def split(self, value) -> None:
        new = self._normalize_split(value)
        if new == self._split:
            return
        self._split = new
        self._layout_panels()
        self.update()

    @property
    def panels(self) -> list[QWidget]:
        """当前面板子控件列表。"""
        return [panel["widget"] for panel in self._panels]

    @property
    def ratio(self) -> float:
        """第一栏占总可用空间的比例（0~1）。"""
        return self._ratio

    @ratio.setter
    def ratio(self, value) -> None:
        self.set_ratio(value)

    def set_ratio(self, value: float, *, emit: bool = False) -> None:
        """设置第一栏比例并重新布局。"""
        ratio = _clamp(float(value), 0.0, 1.0)
        self._pending_size_hints = False
        self._ratio_explicit = True
        self._ratio = ratio
        self._apply_ratio_weights()
        self._layout_panels()
        self.update()
        if emit:
            self.resized.emit(self.ratio)

    def _apply_ratio_weights(self) -> None:
        count = len(self._panels)
        if count == 0:
            return
        ratio = self._ratio
        if count == 1:
            self._panels[0]["weight"] = 1.0
        elif count == 2:
            self._panels[0]["weight"] = max(1e-6, ratio)
            self._panels[1]["weight"] = max(1e-6, 1.0 - ratio)
        else:
            self._panels[0]["weight"] = max(1e-6, ratio)
            rest = max(1e-6, 1.0 - ratio) / (count - 1)
            for panel in self._panels[1:]:
                panel["weight"] = rest

    @property
    def min_size(self):
        """面板最小尺寸（数字或二元组，对应各栏最小像素）。"""
        return self._min_size_value

    @min_size.setter
    def min_size(self, value) -> None:
        self._min_size_value = value
        self._layout_panels()
        self.update()

    @property
    def first_size(self) -> float:
        """第一栏当前像素尺寸（布局后）。"""
        if self._last_sizes:
            return float(self._last_sizes[0])
        return float(self._first_hint or 0.0)

    @first_size.setter
    def first_size(self, value) -> None:
        self._first_hint = None if value is None else float(value)
        self._pending_size_hints = True
        self._layout_panels()
        self.update()

    @property
    def second_size(self) -> float:
        """第二栏当前像素尺寸（布局后）。"""
        if len(self._last_sizes) >= 2:
            return float(self._last_sizes[1])
        return float(self._second_hint or 0.0)

    @second_size.setter
    def second_size(self, value) -> None:
        self._second_hint = None if value is None else float(value)
        self._pending_size_hints = True
        self._layout_panels()
        self.update()

    def _min_for(self, index: int) -> float:
        default_min = float(self.token("ElSpacingXl"))
        value = self._min_size_value
        if value is None:
            return default_min
        if isinstance(value, (tuple, list)):
            if not value:
                return default_min
            return max(0.0, float(value[min(index, len(value) - 1)]))
        return max(0.0, float(value))

    def _divider_size(self) -> float:
        return float(self.token("ElSplitterDividerSize"))

    def _divider_radius(self) -> float:
        return float(self.token("ElSplitterDividerRadius"))

    # -- 面板管理 ---------------------------------------------------------
    def add(self, widget: QWidget, size: float | None = None) -> QWidget:
        """添加一个面板子控件；``size`` 为初始尺寸权重（可选）。"""
        if widget is None:
            return widget
        if widget.parentWidget() is not self:
            widget.setParent(self)
        widget.show()
        weight = float(size) if size is not None else 1.0
        self._panels.append({"widget": widget, "weight": max(1e-6, weight)})
        if size is None and self._ratio_explicit and not self._pending_size_hints:
            self._apply_ratio_weights()
        else:
            self._sync_ratio_from_weights()
        self._layout_panels()
        self._refresh()
        return widget

    def _sync_ratio_from_weights(self) -> None:
        if len(self._panels) >= 1:
            total = sum(max(1e-6, float(p["weight"])) for p in self._panels)
            if total > 0:
                self._ratio = _clamp(float(self._panels[0]["weight"]) / total, 0.0, 1.0)
                self._ratio_explicit = False

    def _apply_pending_hints(self, available: float) -> None:
        if not self._pending_size_hints or available <= 0 or len(self._panels) < 2:
            return
        if self._first_hint is not None and self._second_hint is not None:
            total = self._first_hint + self._second_hint
            if total > 0:
                self._ratio = _clamp(self._first_hint / total, 0.0, 1.0)
        elif self._first_hint is not None:
            self._ratio = _clamp(self._first_hint / available, 0.0, 1.0)
        elif self._second_hint is not None:
            self._ratio = _clamp((available - self._second_hint) / available, 0.0, 1.0)
        self._pending_size_hints = False
        if len(self._panels) == 2:
            self._panels[0]["weight"] = max(1e-6, self._ratio)
            self._panels[1]["weight"] = max(1e-6, 1.0 - self._ratio)

    def _distribute(self, total: float) -> list[float]:
        count = len(self._panels)
        if count == 0:
            return []
        divider = self._divider_size()
        available = max(0.0, total - divider * (count - 1))
        if count == 1:
            return [available]
        self._apply_pending_hints(available)
        mins = [self._min_for(i) for i in range(count)]
        if count == 2:
            if available <= mins[0] + mins[1]:
                first = available / 2.0
                return [first, available - first]
            raw = available * _clamp(self._ratio, 0.0, 1.0)
            first = _clamp(raw, mins[0], available - mins[1])
            return [first, available - first]
        weights = [max(1e-6, float(p["weight"])) for p in self._panels]
        total_weight = sum(weights)
        sizes = [available * w / total_weight for w in weights]
        for _ in range(count + 2):
            deficit = 0.0
            donors = []
            for i, size in enumerate(sizes):
                if size < mins[i]:
                    deficit += mins[i] - size
                    sizes[i] = mins[i]
                elif size > mins[i]:
                    donors.append(i)
            if deficit <= 1e-9:
                break
            donor_total = sum(sizes[i] - mins[i] for i in donors)
            if donor_total <= 1e-9:
                break
            for i in donors:
                share = (sizes[i] - mins[i]) / donor_total
                sizes[i] -= min(deficit * share, sizes[i] - mins[i])
        return sizes

    def _layout_panels(self) -> None:
        count = len(self._panels)
        horizontal = self._split == "Horizontal"
        total = float(self.width()) if horizontal else float(self.height())
        cross = float(self.height()) if horizontal else float(self.width())
        sizes = self._distribute(total)
        self._last_sizes = sizes
        divider = self._divider_size()
        self._divider_rects = []
        offset = 0.0
        for index, panel in enumerate(self._panels):
            size = sizes[index] if index < len(sizes) else 0.0
            widget = panel["widget"]
            if horizontal:
                widget.setGeometry(int(round(offset)), 0, max(0, int(round(size))), max(0, int(round(cross))))
            else:
                widget.setGeometry(0, int(round(offset)), max(0, int(round(cross))), max(0, int(round(size))))
            offset += size
            if index < count - 1:
                if horizontal:
                    rect = QRectF(offset, 0.0, divider, cross)
                else:
                    rect = QRectF(0.0, offset, cross, divider)
                self._divider_rects.append(rect)
                offset += divider

    def _hit_divider(self, pos: QPointF) -> int:
        for index, rect in enumerate(self._divider_rects):
            if rect.contains(pos):
                return index
        return -1

    def _update_cursor(self, index: int) -> None:
        if index >= 0:
            cursor = Qt.CursorShape.SplitHCursor if self._split == "Horizontal" else Qt.CursorShape.SplitVCursor
            self.setCursor(cursor)
        else:
            self.setCursor(Qt.CursorShape.ArrowCursor)

    # -- 尺寸 -------------------------------------------------------------
    def sizeHint(self) -> QSize:  # noqa: N802
        divider = self._divider_size()
        horizontal = self._split == "Horizontal"
        width = 0.0
        height = 0.0
        for panel in self._panels:
            hint = panel["widget"].sizeHint()
            if horizontal:
                width += float(hint.width())
                height = max(height, float(hint.height()))
            else:
                width = max(width, float(hint.width()))
                height += float(hint.height())
        if self._panels:
            if horizontal:
                width += divider * (len(self._panels) - 1)
            else:
                height += divider * (len(self._panels) - 1)
        if width <= 0 or height <= 0:
            base = float(self.token("ElControlHeightDefault"))
            width = max(width, base * 10.0)
            height = max(height, base * 6.0)
        return QSize(int(round(width)), int(round(height)))

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        divider = self._divider_size()
        count = len(self._panels)
        mins = [self._min_for(i) for i in range(count)]
        base = float(self.token("ElControlHeightDefault"))
        if self._split == "Horizontal":
            total = sum(mins) + divider * max(0, count - 1)
            return QSize(int(round(total)), int(round(base)))
        total = sum(mins) + divider * max(0, count - 1)
        return QSize(int(round(base)), int(round(total)))

    # -- 事件 -------------------------------------------------------------
    def resizeEvent(self, event) -> None:  # noqa: N802
        super().resizeEvent(event)
        self._layout_panels()

    def mousePressEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            index = self._hit_divider(event.position())
            if index >= 0 and len(self._last_sizes) == len(self._panels):
                self._drag_index = index
                self._drag_origin = event.position()
                self._drag_sizes = list(self._last_sizes)
                self._update_cursor(index)
                self.update()
                event.accept()
                return
        super().mousePressEvent(event)

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        if self._drag_index >= 0 and self._drag_index < len(self._panels) - 1 and self._drag_sizes:
            horizontal = self._split == "Horizontal"
            pos = event.position().x() if horizontal else event.position().y()
            origin = self._drag_origin.x() if horizontal else self._drag_origin.y()
            delta = pos - origin
            sizes = list(self._drag_sizes)
            i = self._drag_index
            pair_total = sizes[i] + sizes[i + 1]
            min_i = self._min_for(i)
            min_j = self._min_for(i + 1)
            new_i = _clamp(sizes[i] + delta, min_i, max(min_i, pair_total - min_j))
            new_j = pair_total - new_i
            if new_j < min_j:
                new_j = min_j
                new_i = max(min_i, pair_total - new_j)
            sizes[i] = max(1e-6, new_i)
            sizes[i + 1] = max(1e-6, new_j)
            for k in range(len(self._panels)):
                self._panels[k]["weight"] = max(1e-6, sizes[k])
            self._sync_ratio_from_weights()
            self._layout_panels()
            self.update()
            self.resized.emit(self.ratio)
            event.accept()
            return
        hover = self._hit_divider(event.position())
        if hover != self._hover_divider:
            self._hover_divider = hover
            self._update_cursor(hover)
            self.update()
        super().mouseMoveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if self._drag_index >= 0 and event.button() == Qt.MouseButton.LeftButton:
            self._drag_index = -1
            self._drag_sizes = []
            self._update_cursor(self._hit_divider(event.position()))
            self.update()
            event.accept()
            return
        super().mouseReleaseEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_divider != -1 and self._drag_index < 0:
            self._hover_divider = -1
            self.setCursor(Qt.CursorShape.ArrowCursor)
            self.update()
        super().leaveEvent(event)

    def paint_content(self, painter: QPainter) -> None:
        radius = self._divider_radius()
        for index, rect in enumerate(self._divider_rects):
            active = index == self._drag_index or (self._drag_index < 0 and index == self._hover_divider)
            if active:
                color = self.color("Primary")
            else:
                color = self.color("Fill")
            # 仅在分隔条中央绘制一条圆角把手，保持两边内容可见
            thickness = min(rect.width(), rect.height())
            if self._split == "Horizontal":
                bar = QRectF(rect.center().x() - thickness / 2.0, rect.top(), thickness, rect.height())
            else:
                bar = QRectF(rect.left(), rect.center().y() - thickness / 2.0, rect.width(), thickness)
            paint_box(painter, bar, bg=color, radius=min(radius, thickness / 2.0))


class _ToolBarSeparator(ElWidget):
    """工具栏分隔线（内部使用）。"""

    def __init__(self, vertical: bool = False, parent=None) -> None:
        super().__init__(parent)
        self._vertical_toolbar = bool(vertical)
        if self._vertical_toolbar:
            self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Fixed)
        else:
            self.setSizePolicy(QSizePolicy.Policy.Fixed, QSizePolicy.Policy.Expanding)

    def sizeHint(self) -> QSize:  # noqa: N802
        thickness = float(self.token("ElSpacingMd"))
        cross = float(self.token("ElControlHeightDefault"))
        if self._vertical_toolbar:
            return QSize(int(round(cross)), int(round(thickness)))
        return QSize(int(round(thickness)), int(round(cross)))

    def paint_content(self, painter: QPainter) -> None:
        line_width = float(self.token("ElDividerBorderWidth"))
        margin = float(self.token("ElSpacingXs"))
        pen = QPen(to_qcolor(self.color("BorderLight")))
        pen.setWidthF(line_width)
        painter.setPen(pen)
        if self._vertical_toolbar:
            y = self.height() / 2.0
            painter.drawLine(QPointF(margin, y), QPointF(max(margin, self.width() - margin), y))
        else:
            x = self.width() / 2.0
            painter.drawLine(QPointF(x, margin), QPointF(x, max(margin, self.height() - margin)))


class ElToolBar(ElWidget):
    """工具栏容器（对应 ``ElToolBar``）：横向排列按钮、分隔线与弹性占位。"""

    command = ElSignal()

    def __init__(self, *, vertical: bool = False, parent=None) -> None:
        super().__init__(parent)
        self._vertical = bool(vertical)
        direction = (
            QBoxLayout.Direction.TopToBottom
            if self._vertical
            else QBoxLayout.Direction.LeftToRight
        )
        self._layout = QBoxLayout(direction, self)
        self._layout.setSpacing(0)
        self._apply_layout_tokens()
        if self._vertical:
            self.setSizePolicy(QSizePolicy.Policy.Fixed, QSizePolicy.Policy.Expanding)
        else:
            self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Fixed)

    @property
    def vertical(self) -> bool:
        """是否纵向排列。"""
        return self._vertical

    def _padding(self):
        return self.token("ElToolBarPadding")

    def _apply_layout_tokens(self) -> None:
        pad = self._padding()
        self._layout.setContentsMargins(
            int(round(pad[0])), int(round(pad[1])), int(round(pad[2])), int(round(pad[3]))
        )
        self._layout.setSpacing(int(round(float(self.token("ElSpacingXs")))))

    def _on_theme_changed(self) -> None:
        self._apply_layout_tokens()
        super()._on_theme_changed()

    # -- 内容 -------------------------------------------------------------
    def add(self, widget: QWidget) -> QWidget:
        """添加任意子控件到工具栏。"""
        if widget is not None:
            self._layout.addWidget(widget)
        return widget

    def add_separator(self) -> QWidget:
        """添加一条工具栏分隔线。"""
        separator = _ToolBarSeparator(vertical=self._vertical, parent=self)
        self._layout.addWidget(separator)
        return separator

    def add_spacer(self) -> None:
        """添加弹性空白（把后续内容推到另一端）。"""
        self._layout.addStretch(1)

    def add_button(self, text: str, icon: str | None = None, command=None) -> ElButton:
        """添加一个按钮；点击时发出 ``command(text)`` 并调用回调。"""
        button = ElButton(str(text or ""), icon=icon)
        button.clicked.connect(lambda _checked=False, _b=button: self._on_button_clicked(_b, command))
        self._layout.addWidget(button)
        return button

    def _on_button_clicked(self, button: ElButton, callback) -> None:
        text = button.text()
        if not self.isEnabled() or not button.isEnabled():
            return
        self.command.emit(text)
        _invoke_callback(callback, text)

    # -- 尺寸与绘制 -------------------------------------------------------
    def sizeHint(self) -> QSize:  # noqa: N802
        pad = self._padding()
        spacing = float(self.token("ElSpacingXs"))
        count = 0
        main = 0.0
        cross = float(self.token("ElControlHeightDefault"))
        for index in range(self._layout.count()):
            item = self._layout.itemAt(index)
            widget = item.widget()
            if widget is not None and not widget.isHidden():
                hint = widget.sizeHint()
                if self._vertical:
                    main += float(hint.height())
                    cross = max(cross, float(hint.width()))
                else:
                    main += float(hint.width())
                    cross = max(cross, float(hint.height()))
                count += 1
            elif item.spacerItem() is not None:
                count += 1
        if count > 1:
            main += spacing * (count - 1)
        if self._vertical:
            width = cross + pad[0] + pad[2]
            height = max(main, float(self.token("ElControlHeightDefault"))) + pad[1] + pad[3]
        else:
            width = max(main, float(self.token("ElControlHeightDefault")) * 4.0) + pad[0] + pad[2]
            height = cross + pad[1] + pad[3]
        return QSize(max(1, int(round(width))), max(1, int(round(height))))

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        pad = self._padding()
        base = float(self.token("ElControlHeightDefault"))
        if self._vertical:
            return QSize(int(round(base + pad[0] + pad[2])), int(round(base + pad[1] + pad[3])))
        return QSize(int(round(base + pad[0] + pad[2])), int(round(base + pad[1] + pad[3])))

    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        painter.fillRect(rect, to_qcolor(self.color("BgBase")))
        thickness_spec = self.token("ElToolBarDividerThickness")
        thickness = float(thickness_spec[3] if not self._vertical else thickness_spec[2])
        if thickness > 0:
            pen = QPen(to_qcolor(self.color("BorderLight")))
            pen.setWidthF(thickness)
            painter.setPen(pen)
            if self._vertical:
                x = rect.right() - thickness / 2.0
                painter.drawLine(QPointF(x, rect.top()), QPointF(x, rect.bottom()))
            else:
                y = rect.bottom() - thickness / 2.0
                painter.drawLine(QPointF(rect.left(), y), QPointF(rect.right(), y))


class ElStatusBar(ElWidget):
    """状态栏容器（对应 ``ElStatusBar``）：左右信息区与超时临时消息。"""

    message_changed = ElSignal()

    def __init__(self, *, parent=None) -> None:
        super().__init__(parent)
        self._left_items: list[dict] = []
        self._right_items: list[dict] = []
        self._message = ""
        self._base_message = ""
        self._temp_active = False
        self._timer = QTimer(self)
        self._timer.setSingleShot(True)
        self._timer.timeout.connect(self._on_message_timeout)
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Fixed)

    # -- 内容 -------------------------------------------------------------
    def _padding(self):
        return self.token("ElStatusBarPadding")

    def _font(self):
        return self.make_font("ElFontSizeBase", 400)

    def add_left(self, text_or_widget):
        """在左侧追加文本或控件。"""
        return self._add_item(self._left_items, text_or_widget)

    def add_right(self, text_or_widget):
        """在右侧追加文本或控件。"""
        return self._add_item(self._right_items, text_or_widget)

    def _add_item(self, target: list, value):
        if isinstance(value, QWidget):
            if value.parentWidget() is not self:
                value.setParent(self)
            value.show()
            target.append({"kind": "widget", "widget": value, "rect": QRectF()})
        else:
            target.append({"kind": "text", "text": str(value or ""), "rect": QRectF()})
        self._layout_items()
        self._refresh()
        return value

    @property
    def message(self) -> str:
        """当前显示的状态栏消息。"""
        return self._message

    def set_message(self, text: str, timeout_ms: int = 0) -> None:
        """设置状态栏消息；``timeout_ms > 0`` 时到期后恢复上一条常驻消息。"""
        text = str(text or "")
        self._timer.stop()
        if timeout_ms and int(timeout_ms) > 0:
            if not self._temp_active:
                self._base_message = self._message
            self._message = text
            self._temp_active = True
            if text:
                self._timer.start(int(timeout_ms))
        else:
            self._message = text
            self._base_message = text
            self._temp_active = False
        self.update()
        self.message_changed.emit(self._message)

    def _on_message_timeout(self) -> None:
        self._message = self._base_message
        self._temp_active = False
        self.update()
        self.message_changed.emit(self._message)

    # -- 布局 -------------------------------------------------------------
    def _inner_rect(self) -> QRectF:
        pad = self._padding()
        return QRectF(
            pad[0],
            pad[1],
            max(0.0, self.width() - pad[0] - pad[2]),
            max(0.0, self.height() - pad[1] - pad[3]),
        )

    def _item_width(self, item: dict) -> float:
        if item["kind"] == "widget":
            return float(item["widget"].sizeHint().width())
        metrics = QFontMetricsF(self._font())
        return metrics.horizontalAdvance(item["text"]) + 1.0

    def _layout_items(self) -> None:
        inner = self._inner_rect()
        gap = float(self.token("ElSpacingMd"))

        def place(items: list[dict], start_x: float, left_to_right: bool) -> float:
            x = start_x
            ordered = items if left_to_right else list(reversed(items))
            for item in ordered:
                width = self._item_width(item)
                if item["kind"] == "widget":
                    widget = item["widget"]
                    height = min(float(widget.sizeHint().height()), max(1.0, inner.height()))
                    rect = QRectF(x, inner.top() + (inner.height() - height) / 2.0, max(0.0, width), height)
                    widget.setGeometry(
                        int(round(rect.left())),
                        int(round(rect.top())),
                        max(1, int(round(rect.width()))),
                        max(1, int(round(rect.height()))),
                    )
                else:
                    rect = QRectF(x, inner.top(), max(0.0, width), inner.height())
                item["rect"] = rect
                x += width + gap
            if ordered:
                x -= gap
            return x

        left_end = place(self._left_items, inner.left(), True)
        right_total = self._total_width(self._right_items, gap)
        right_start = inner.right() - right_total
        if self._right_items:
            place(self._right_items, right_start, True)
        self._right_start = right_start
        self._left_end = left_end if self._left_items else inner.left()

    def _total_width(self, items: list[dict], gap: float) -> float:
        if not items:
            return 0.0
        return sum(self._item_width(item) for item in items) + gap * (len(items) - 1)

    def sizeHint(self) -> QSize:  # noqa: N802
        pad = self._padding()
        metrics = QFontMetricsF(self._font())
        gap = float(self.token("ElSpacingMd"))
        left_w = self._total_width(self._left_items, gap)
        right_w = self._total_width(self._right_items, gap)
        width = pad[0] + pad[2] + left_w + right_w
        if self._left_items and self._right_items:
            width += gap
        if width <= 0:
            width = float(self.token("ElControlHeightDefault")) * 8.0
        height = metrics.height() + pad[1] + pad[3]
        return QSize(int(round(width)), int(round(height)))

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        pad = self._padding()
        metrics = QFontMetricsF(self._font())
        return QSize(int(round(pad[0] + pad[2] + float(self.token("ElSpacingXl")))), int(round(metrics.height() + pad[1] + pad[3])))

    def resizeEvent(self, event) -> None:  # noqa: N802
        super().resizeEvent(event)
        self._layout_items()

    def _on_theme_changed(self) -> None:
        self._layout_items()
        super()._on_theme_changed()

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        painter.fillRect(rect, to_qcolor(self.color("BgBase")))
        spec = self.token("ElStatusBarDividerThickness")
        thickness = float(spec[1])
        if thickness > 0:
            pen = QPen(to_qcolor(self.color("BorderLight")))
            pen.setWidthF(thickness)
            painter.setPen(pen)
            y = rect.top() + thickness / 2.0
            painter.drawLine(QPointF(rect.left(), y), QPointF(rect.right(), y))
        font = self._font()
        for item in self._left_items + self._right_items:
            if item["kind"] == "text" and item["text"]:
                draw_text(
                    painter,
                    item["rect"],
                    item["text"],
                    font,
                    self.color("TextRegular"),
                    align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                    elide=True,
                )
        if self._message:
            inner = self._inner_rect()
            left = getattr(self, "_left_end", inner.left()) + (
                float(self.token("ElSpacingMd")) if self._left_items else 0.0
            )
            right = getattr(self, "_right_start", inner.right()) - (
                float(self.token("ElSpacingMd")) if self._right_items else 0.0
            )
            msg_rect = QRectF(left, inner.top(), max(0.0, right - left), inner.height())
            if msg_rect.width() > 0:
                draw_text(
                    painter,
                    msg_rect,
                    self._message,
                    font,
                    self.color("TextSecondary"),
                    align=Qt.AlignmentFlag.AlignCenter,
                    elide=True,
                )


class _TourMask(ElWidget):
    """引导高亮遮罩：覆盖宿主窗口，挖空目标区域并描边（不拦截鼠标）。"""

    def __init__(self, host: QWidget) -> None:
        super().__init__(host)
        self._host = host
        self._cutout = QRectF()
        self.setAttribute(Qt.WidgetAttribute.WA_TransparentForMouseEvents, True)
        self.setAttribute(Qt.WidgetAttribute.WA_NoSystemBackground, True)
        self.setAttribute(Qt.WidgetAttribute.WA_TranslucentBackground, True)
        self.setGeometry(host.rect())
        host.installEventFilter(self)

    def set_cutout(self, rect: QRectF | None) -> None:
        self._cutout = QRectF(rect) if rect is not None else QRectF()
        self.update()

    def detach(self) -> None:
        if self._host is not None:
            try:
                self._host.removeEventFilter(self)
            except RuntimeError:
                pass
            self._host = None
        self.hide()
        self.setParent(None)
        self.deleteLater()

    def eventFilter(self, obj, event) -> bool:  # noqa: N802
        if obj is self._host and event.type() == QEvent.Type.Resize:
            self.setGeometry(self._host.rect())
            self.update()
        return super().eventFilter(obj, event)

    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        path = QPainterPath()
        path.setFillRule(Qt.FillRule.OddEvenFill)
        path.addRect(rect)
        cutout = QRectF(self._cutout)
        radius = float(self.token("ElCornerRadiusBase"))
        has_cutout = cutout.width() > 0 and cutout.height() > 0 and rect.intersects(cutout)
        if has_cutout:
            path.addRoundedRect(cutout, radius, radius)
        mask = to_qcolor(self.color("Overlay"))
        mask.setAlphaF(_clamp(float(self.token("ElImageCropperMaskOpacity")), 0.0, 1.0))
        painter.fillPath(path, mask)
        if has_cutout:
            pen = QPen(to_qcolor(self.color("Primary")))
            pen.setWidthF(float(self.token("ElFocusRingThickness")[0]))
            painter.setPen(pen)
            painter.setBrush(Qt.BrushStyle.NoBrush)
            painter.drawRoundedRect(cutout, radius, radius)


class _TourPanel(ElOverlay):
    """引导气泡面板（标题、描述与上一步 / 下一步 / 完成按钮）。"""

    def __init__(self, owner: "ElTour") -> None:
        super().__init__(
            placement="Bottom",
            offset=float(ElTheme.token("ElTourOffset")),
            show_arrow=False,
        )
        self._owner = owner
        self._padding_token = "ElTourPadding"
        self._radius_token = "ElTourRadius"
        self._step: dict | None = None
        self._index = 0
        self._total = 0
        self._prev_btn = ElButton("", parent=self)
        self._next_btn = ElButton("", button_type="Primary", parent=self)
        self._finish_btn = ElButton("", button_type="Primary", parent=self)
        self._prev_btn.clicked.connect(lambda: self._owner.prev())
        self._next_btn.clicked.connect(lambda: self._owner.next())
        self._finish_btn.clicked.connect(lambda: self._owner.finish())
        self._button_rects: list[tuple[ElButton, QRectF]] = []

    def _title_font(self):
        return self._owner.make_font(
            "ElTourTitleFontSize", int(self._owner.token("ElCardHeaderFontWeight"))
        )

    def _body_font(self):
        return self._owner.make_font("ElTourBodyFontSize", 400)

    def set_step(self, step: dict, index: int, total: int) -> None:
        self._step = step
        self._index = int(index)
        self._total = max(1, int(total))
        locale = self._owner.locale()
        self._prev_btn.setText(locale.text("el.tour.prev", "上一步"))
        self._next_btn.setText(locale.text("el.tour.next", "下一步"))
        self._finish_btn.setText(locale.text("el.tour.finish", "完成"))
        self._prev_btn.setVisible(self._index > 0)
        self._next_btn.setVisible(self._index < self._total - 1)
        self._finish_btn.setVisible(True)
        self.updateGeometry()
        if self.is_open:
            self._reposition()
        self.update()

    def _body_metrics(self, width: float | None = None) -> dict:
        pad = self._content_padding()
        card_w = float(self._owner.token("ElTourCardWidth"))
        surface_w = max(card_w, float(width or 0.0))
        inner_w = max(10.0, surface_w - pad[0] - pad[2])
        title = str(self._step.get("title", "")) if self._step else ""
        description = str(self._step.get("description", "")) if self._step else ""
        title_font = self._title_font()
        body_font = self._body_font()
        title_metrics = QFontMetricsF(title_font)
        body_metrics = QFontMetricsF(body_font)
        title_h = title_metrics.height() if title else 0.0
        gap = float(self._owner.token("ElTourGap")[1])
        if description:
            desc_h = body_metrics.boundingRect(
                QRectF(0.0, 0.0, inner_w, 100000.0),
                int(Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignTop | Qt.TextFlag.TextWordWrap),
                description,
            ).height()
        else:
            desc_h = 0.0
        footer_gap = float(self._owner.token("ElTourGap")[3])
        button_h = max(
            float(self._prev_btn.sizeHint().height()),
            float(self._next_btn.sizeHint().height()),
            float(self._finish_btn.sizeHint().height()),
        )
        body_h = (
            title_h
            + (gap + desc_h if description else 0.0)
            + footer_gap
            + button_h
        )
        return {
            "surface_w": surface_w,
            "inner_w": inner_w,
            "title": title,
            "description": description,
            "title_font": title_font,
            "body_font": body_font,
            "title_metrics": title_metrics,
            "body_metrics": body_metrics,
            "title_h": title_h,
            "desc_h": desc_h,
            "gap": gap,
            "footer_gap": footer_gap,
            "button_h": button_h,
            "body_h": body_h,
        }

    def body_size_hint(self) -> QSize:
        card_w = float(self._owner.token("ElTourCardWidth"))
        pad = self._content_padding()
        inner_w = max(10.0, card_w - pad[0] - pad[2])
        info = self._body_metrics(card_w)
        return QSize(int(round(inner_w)), int(round(info["body_h"])))

    def _desired_width(self) -> float | None:
        return float(self._owner.token("ElTourCardWidth"))

    def _height_for_width(self, width: int) -> int:
        pad = self._content_padding()
        info = self._body_metrics(float(width))
        return int(round(info["body_h"] + pad[1] + pad[3]))

    def _layout_buttons(self, content: QRectF) -> None:
        gap = float(self._owner.token("ElTourButtonGap")[2])
        buttons = [self._prev_btn, self._next_btn, self._finish_btn]
        visible = [b for b in buttons if not b.isHidden()]
        widths = [float(b.sizeHint().width()) for b in visible]
        total_w = sum(widths) + gap * max(0, len(visible) - 1)
        x = content.right() - total_w
        y = content.bottom() - float(self._body_metrics().get("button_h", 0.0))
        self._button_rects = []
        for button, width in zip(visible, widths):
            hint = button.sizeHint()
            rect = QRectF(x, y, width, float(hint.height()))
            button.setGeometry(
                int(round(rect.left())),
                int(round(rect.top())),
                max(1, int(round(rect.width()))),
                max(1, int(round(rect.height()))),
            )
            self._button_rects.append((button, rect))
            x += width + gap

    def paint_body(self, painter: QPainter, content: QRectF) -> None:
        info = self._body_metrics(content.width() + self._content_padding()[0] + self._content_padding()[2])
        y = content.top()
        if info["title"]:
            draw_text(
                painter,
                QRectF(content.left(), y, content.width(), info["title_h"]),
                info["title"],
                info["title_font"],
                self._owner.color("TextPrimary"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
            y += info["title_h"]
        if info["description"]:
            y += info["gap"]
            painter.setFont(info["body_font"])
            painter.setPen(to_qcolor(self._owner.color("TextRegular")))
            painter.drawText(
                QRectF(content.left(), y, content.width(), info["desc_h"] + 1.0),
                int(Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignTop | Qt.TextFlag.TextWordWrap),
                info["description"],
            )
        self._layout_buttons(content)


class ElTour(ElWidget):
    """引导式步骤条控制器（对应 ``ElTour``）：按步骤高亮目标并展示气泡面板。"""

    changed = ElSignal()
    finished = ElSignal()

    def __init__(self, *, parent=None) -> None:
        super().__init__(parent)
        self._steps: list[dict] = []
        self._current = 0
        self._active = False
        self._panel: _TourPanel | None = None
        self._mask: _TourMask | None = None
        self._host: QWidget | None = None
        self._closing_panel = False
        self.setSizePolicy(QSizePolicy.Policy.Preferred, QSizePolicy.Policy.Preferred)

    # -- 步骤 -------------------------------------------------------------
    def add_step(self, target, title: str, description: str = "", placement: str = "Bottom") -> int:
        """添加一个引导步骤；``target`` 可为 QWidget（或全局 QRect）或 None。"""
        self._steps.append(
            {
                "target": target,
                "title": str(title or ""),
                "description": str(description or ""),
                "placement": str(placement or "Bottom"),
            }
        )
        index = len(self._steps) - 1
        if self._current > index:
            self._current = index
        return index

    @property
    def current(self) -> int:
        """当前步骤索引。"""
        return self._current

    @current.setter
    def current(self, value: int) -> None:
        self.set_current(value)

    def set_current(self, index: int) -> None:
        """跳转到指定步骤并刷新面板 / 高亮。"""
        if not self._steps:
            self._current = 0
            return
        index = max(0, min(len(self._steps) - 1, int(index)))
        if index == self._current:
            if self._active:
                self._apply_step()
            return
        self._current = index
        if self._active:
            self._apply_step()
        self.changed.emit(self._current)

    @property
    def is_active(self) -> bool:
        """引导是否正在进行。"""
        return self._active

    # -- 生命周期 ---------------------------------------------------------
    def _resolve_host(self) -> QWidget | None:
        for step in self._steps:
            target = step["target"]
            if isinstance(target, QWidget):
                window = target.window()
                if window is not None:
                    return window
        window = self.window()
        if window is not None:
            return window
        from PySide6.QtWidgets import QApplication

        return QApplication.activeWindow()

    def _ensure_panel(self) -> _TourPanel:
        if self._panel is None:
            panel = _TourPanel(self)
            panel.closed.connect(self._on_panel_closed)
            self._panel = panel
        return self._panel

    def start(self) -> None:
        """开始引导（定位到当前步骤）。"""
        if not self._steps:
            return
        if self._active:
            self._apply_step()
            return
        host = self._resolve_host()
        self._host = host
        if host is not None:
            mask = _TourMask(host)
            mask.show()
            mask.raise_()
            self._mask = mask
        self._current = max(0, min(len(self._steps) - 1, self._current))
        self._active = True
        self._apply_step()
        self.changed.emit(self._current)

    def _target_rect_for_mask(self, target, host: QWidget | None) -> QRectF | None:
        if host is None or target is None:
            return None
        padding = float(self.token("ElSpacingXs"))
        host_origin = host.mapToGlobal(QPoint(0, 0))
        if isinstance(target, QWidget):
            if not target.isVisible():
                return None
            top_left = target.mapToGlobal(QPoint(0, 0))
            rect = QRectF(top_left.x(), top_left.y(), float(target.width()), float(target.height()))
        elif isinstance(target, QRectF):
            rect = QRectF(target)
        elif isinstance(target, QRect):
            rect = QRectF(target)
        else:
            return None
        local = rect.translated(-host_origin.x(), -host_origin.y())
        return local.adjusted(-padding, -padding, padding, padding)

    def _apply_step(self) -> None:
        if not self._steps or not (0 <= self._current < len(self._steps)):
            return
        step = self._steps[self._current]
        host = self._host if self._host is not None else self._resolve_host()
        target = step["target"]
        if self._mask is not None:
            self._mask.set_cutout(self._target_rect_for_mask(target, host))
            if host is not None and self._mask.parentWidget() is not host:
                self._mask.detach()
                mask = _TourMask(host)
                mask.show()
                mask.raise_()
                self._mask = mask
                self._mask.set_cutout(self._target_rect_for_mask(target, host))
        panel = self._ensure_panel()
        panel.set_step(step, self._current, len(self._steps))
        if isinstance(target, QWidget):
            panel.placement = step["placement"]
            panel.show_at(target)
        elif isinstance(target, (QRectF, QRect)):
            panel.placement = step["placement"]
            panel.show_at(QRectF(target).toRect() if isinstance(target, QRectF) else target)
        else:
            panel.placement = "ViewportCenter"
            if host is not None:
                origin = host.mapToGlobal(QPoint(host.width() // 2, host.height() // 2))
                anchor = QRect(origin.x(), origin.y(), 0, 0)
            else:
                anchor = QRectF(0.0, 0.0, 0.0, 0.0).toRect()
            panel.show_at(anchor)
        panel.raise_()

    def next(self) -> None:
        """下一步；已是最后一步时结束引导。"""
        if not self._steps:
            return
        if not self._active:
            self.start()
            return
        if self._current < len(self._steps) - 1:
            self.set_current(self._current + 1)
        else:
            self.finish()

    def prev(self) -> None:
        """上一步。"""
        if not self._active or self._current <= 0:
            return
        self.set_current(self._current - 1)

    def stop(self) -> None:
        """结束引导但不触发 ``finished``。"""
        self._active = False
        self._closing_panel = True
        try:
            if self._panel is not None and self._panel.is_open:
                self._panel.close_overlay()
        finally:
            self._closing_panel = False
        if self._mask is not None:
            mask = self._mask
            self._mask = None
            mask.detach()
        self._host = None

    def finish(self) -> None:
        """结束引导并发出 ``finished``。"""
        was_active = self._active
        self.stop()
        if was_active or self._steps:
            self.finished.emit()

    def _on_panel_closed(self) -> None:
        if self._closing_panel:
            return
        self._active = False
        if self._mask is not None:
            mask = self._mask
            self._mask = None
            mask.detach()
        self._host = None

    def sizeHint(self) -> QSize:  # noqa: N802
        return QSize(0, 0)

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        return QSize(0, 0)

    def paint_content(self, painter: QPainter) -> None:
        # 控制器本身不绘制，视觉由遮罩与气泡面板承担
        return


class ElWizard(ElWidget):
    """向导（对应 ``ElWizard``）：顶部步骤条 + 内容页容器 + 底部上一步 / 下一步按钮。"""

    changed = ElSignal()
    finished = ElSignal()

    def __init__(
        self,
        *,
        current: int = 0,
        next_text: str | None = None,
        prev_text: str | None = None,
        finish_text: str | None = None,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._steps: list[dict] = []
        self._current = 0
        self._next_text = next_text
        self._prev_text = prev_text
        self._finish_text = finish_text
        self._hover_button: str | None = None
        self._prev_rect = QRectF()
        self._next_rect = QRectF()
        self.setMouseTracking(True)
        self.setFocusPolicy(Qt.FocusPolicy.StrongFocus)
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Expanding)
        if current:
            self._current = max(0, int(current))

    # -- 文本与属性 -------------------------------------------------------
    @property
    def prev_text(self) -> str:
        if self._prev_text is not None:
            return str(self._prev_text)
        return self.locale().text("el.tour.prev", "上一步")

    @prev_text.setter
    def prev_text(self, value) -> None:
        self._prev_text = None if value is None else str(value)
        self._refresh()

    @property
    def next_text(self) -> str:
        if self._next_text is not None:
            return str(self._next_text)
        return self.locale().text("el.tour.next", "下一步")

    @next_text.setter
    def next_text(self, value) -> None:
        self._next_text = None if value is None else str(value)
        self._refresh()

    @property
    def finish_text(self) -> str:
        if self._finish_text is not None:
            return str(self._finish_text)
        return self.locale().text("el.tour.finish", "完成")

    @finish_text.setter
    def finish_text(self, value) -> None:
        self._finish_text = None if value is None else str(value)
        self._refresh()

    @property
    def current(self) -> int:
        """当前步骤索引。"""
        return self._current

    @current.setter
    def current(self, value: int) -> None:
        self.set_current(value)

    def set_current(self, index: int) -> None:
        """切换当前步骤并发出 ``changed``。"""
        if not self._steps:
            self._current = 0
            return
        index = max(0, min(len(self._steps) - 1, int(index)))
        if index == self._current:
            self._update_pages()
            self.update()
            return
        self._current = index
        self._update_pages()
        self.update()
        self.changed.emit(self._current)

    @property
    def steps(self) -> list[dict]:
        """已添加步骤的只读副本列表。"""
        return [
            {"title": s["title"], "description": s["description"], "page": s["page"]}
            for s in self._steps
        ]

    def add_step(self, title: str, page_widget: QWidget | None = None, description: str = "") -> int:
        """添加一个向导步骤，返回步骤索引。"""
        if page_widget is not None:
            if page_widget.parentWidget() is not self:
                page_widget.setParent(self)
            page_widget.hide()
        self._steps.append(
            {"title": str(title or ""), "description": str(description or ""), "page": page_widget}
        )
        index = len(self._steps) - 1
        self._update_pages()
        self._refresh()
        return index

    # -- 导航 -------------------------------------------------------------
    def next(self) -> None:
        """下一步；最后一步时触发 ``finish``。"""
        if not self._steps:
            return
        if self._current < len(self._steps) - 1:
            self.set_current(self._current + 1)
        else:
            self.finish()

    def prev(self) -> None:
        """上一步。"""
        if self._current > 0:
            self.set_current(self._current - 1)

    def finish(self) -> None:
        """结束向导并发出 ``finished``。"""
        self.finished.emit()

    # -- 几何 -------------------------------------------------------------
    def _divider_bottom(self) -> float:
        return float(self.token("ElWizardDividerThickness")[3])

    def _footer_divider_top(self) -> float:
        return float(self.token("ElWizardFooterDividerThickness")[1])

    def _title_font(self, active: bool = False):
        weight = 600 if active else 400
        return self.make_font("ElStepsTitleFontSize", weight)

    def _desc_font(self):
        return self.make_font("ElStepsDescFontSize", 400)

    def _button_font(self):
        return self.make_font(f"ElButtonFontSize{self.size_variant}", int(self.token("ElButtonFontWeight")))

    def _button_height(self) -> float:
        return float(self.token(f"ElButtonHeight{self.size_variant}"))

    def _has_descriptions(self) -> bool:
        return any(bool(step["description"]) for step in self._steps)

    def _steps_block_height(self) -> float:
        circle = float(self.token("ElStepsIconSize"))
        title_gap = float(self.token("ElStepsTitleGap")[1])
        title_metrics = QFontMetricsF(self._title_font())
        desc_gap = float(self.token("ElStepsDescGap")[1]) if self._has_descriptions() else 0.0
        desc_metrics = QFontMetricsF(self._desc_font()) if self._has_descriptions() else None
        height = circle + title_gap + title_metrics.height()
        if desc_metrics is not None:
            height += desc_gap + desc_metrics.height()
        return height

    def _header_height(self) -> float:
        pad = self.token("ElWizardHeaderPadding")
        return pad[1] + self._steps_block_height() + pad[3] + self._divider_bottom()

    def _footer_height(self) -> float:
        pad = self.token("ElWizardFooterPadding")
        return self._footer_divider_top() + pad[1] + self._button_height() + pad[3]

    def _content_rect(self) -> QRectF:
        margin = self.token("ElWizardContentMargin")
        top = self._header_height()
        bottom = self.height() - self._footer_height()
        return QRectF(
            margin[0],
            top + margin[1],
            max(0.0, self.width() - margin[0] - margin[2]),
            max(0.0, bottom - top - margin[1] - margin[3]),
        )

    def _button_metrics(self) -> dict:
        font = self._button_font()
        metrics = QFontMetricsF(font)
        pad = self.token(f"ElButtonPadding{self.size_variant}")
        height = self._button_height()
        is_last = bool(self._steps) and self._current >= len(self._steps) - 1
        next_label = self.finish_text if is_last else self.next_text
        prev_label = self.prev_text
        next_w = metrics.horizontalAdvance(next_label) + pad[0] + pad[2]
        prev_w = metrics.horizontalAdvance(prev_label) + pad[0] + pad[2]
        return {
            "font": font,
            "metrics": metrics,
            "pad": pad,
            "height": height,
            "next_label": next_label,
            "prev_label": prev_label,
            "next_w": next_w,
            "prev_w": prev_w,
            "is_last": is_last,
            "gap": float(self.token("ElWizardPrevMargin")[2]),
        }

    def _button_rects(self) -> tuple[QRectF, QRectF]:
        info = self._button_metrics()
        pad = self.token("ElWizardFooterPadding")
        footer_top = self.height() - self._footer_height()
        y = footer_top + self._footer_divider_top() + pad[1]
        height = info["height"]
        next_rect = QRectF(
            self.width() - pad[2] - info["next_w"],
            y,
            info["next_w"],
            height,
        )
        show_prev = self._current > 0
        if show_prev:
            prev_rect = QRectF(
                next_rect.left() - info["gap"] - info["prev_w"],
                y,
                info["prev_w"],
                height,
            )
        else:
            prev_rect = QRectF()
        return prev_rect, next_rect

    def _update_pages(self) -> None:
        rect = self._content_rect()
        for index, step in enumerate(self._steps):
            page = step["page"]
            if page is None:
                continue
            visible = index == self._current
            if visible:
                page.setGeometry(
                    int(round(rect.left())),
                    int(round(rect.top())),
                    max(1, int(round(rect.width()))),
                    max(1, int(round(rect.height()))),
                )
                page.show()
            else:
                page.hide()

    def resizeEvent(self, event) -> None:  # noqa: N802
        super().resizeEvent(event)
        self._update_pages()

    # -- 尺寸 -------------------------------------------------------------
    def sizeHint(self) -> QSize:  # noqa: N802
        width = int(round(float(self.token("ElDialogDefaultWidth"))))
        height = int(
            round(
                self._header_height()
                + self._footer_height()
                + float(self.token("ElControlHeightLarge")) * 5.0
                + float(self.token("ElWizardContentMargin")[1]) * 2.0
            )
        )
        return QSize(width, height)

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        width = int(round(float(self.token("ElControlHeightLarge")) * 6.0))
        height = int(
            round(
                self._header_height()
                + self._footer_height()
                + float(self.token("ElControlHeightDefault")) * 2.0
            )
        )
        return QSize(width, height)

    # -- 交互 -------------------------------------------------------------
    def mousePressEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton and self._steps:
            pos = event.position()
            prev_rect, next_rect = self._button_rects()
            if not prev_rect.isEmpty() and prev_rect.contains(pos):
                self.prev()
                event.accept()
                return
            if next_rect.contains(pos):
                if self._current >= len(self._steps) - 1:
                    self.finish()
                else:
                    self.next()
                event.accept()
                return
        super().mousePressEvent(event)

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        if self._steps:
            pos = event.position()
            prev_rect, next_rect = self._button_rects()
            hover = None
            if not prev_rect.isEmpty() and prev_rect.contains(pos):
                hover = "prev"
            elif next_rect.contains(pos):
                hover = "next"
            if hover != self._hover_button:
                self._hover_button = hover
                self.setCursor(
                    Qt.CursorShape.PointingHandCursor if hover else Qt.CursorShape.ArrowCursor
                )
                self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_button is not None:
            self._hover_button = None
            self.setCursor(Qt.CursorShape.ArrowCursor)
            self.update()
        super().leaveEvent(event)

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        radius = float(self.token("ElCardRadius"))
        paint_box(
            painter,
            rect,
            bg=self.color("BgBase"),
            border=self.color("BorderLight"),
            border_width=float(self.token("ElCardBorderWidth")[0]),
            radius=radius,
        )
        if not self._steps:
            draw_text(
                painter,
                rect,
                self.locale().text("el.common.noData", "无数据"),
                self.make_font("ElFontSizeBase", 400),
                self.color("TextPlaceholder"),
                align=Qt.AlignmentFlag.AlignCenter,
            )
            return
        self._paint_header(painter, rect)
        self._paint_footer(painter, rect)
        current_step = self._steps[self._current]
        if current_step["page"] is None:
            content = self._content_rect()
            draw_text(
                painter,
                content,
                self.locale().text("el.common.noContent", "暂无内容"),
                self.make_font("ElFontSizeBase", 400),
                self.color("TextPlaceholder"),
                align=Qt.AlignmentFlag.AlignCenter,
            )

    def _paint_header(self, painter: QPainter, rect: QRectF) -> None:
        header_h = self._header_height()
        pad = self.token("ElWizardHeaderPadding")
        inner_left = rect.left() + pad[0]
        inner_width = max(0.0, rect.width() - pad[0] - pad[2])
        count = len(self._steps)
        col_w = inner_width / count if count else 0.0
        circle = float(self.token("ElStepsIconSize"))
        circle_radius = circle / 2.0
        line_width = float(self.token("ElStepsLineWidth"))
        title_gap = float(self.token("ElStepsTitleGap")[1])
        title_font = self._title_font()
        title_metrics = QFontMetricsF(title_font)
        active_title_font = self._title_font(active=True)
        desc_font = self._desc_font()
        desc_metrics = QFontMetricsF(desc_font)
        desc_gap = float(self.token("ElStepsDescGap")[1])
        center_y = rect.top() + pad[1] + circle_radius
        centers = [inner_left + col_w * (i + 0.5) for i in range(count)]
        # 连接线
        for i in range(count - 1):
            x1 = centers[i] + circle_radius
            x2 = centers[i + 1] - circle_radius
            color = self.color("Primary") if i < self._current else self.color("BorderLight")
            pen = QPen(to_qcolor(color))
            pen.setWidthF(line_width)
            painter.setPen(pen)
            painter.drawLine(QPointF(x1, center_y), QPointF(x2, center_y))
        number_font = self.make_font("ElStepsIconFontSize", 500)
        for i, step in enumerate(self._steps):
            cx = centers[i]
            circle_rect = QRectF(cx - circle_radius, center_y - circle_radius, circle, circle)
            finished = i < self._current
            active = i == self._current
            if finished:
                bg = border = self.color("Primary")
                fg = self.color("White")
            elif active:
                bg = border = self.color("Primary")
                fg = self.color("White")
            else:
                bg = self.color("FillLight")
                border = self.color("BorderLight")
                fg = self.color("TextSecondary")
            paint_box(painter, circle_rect, bg=bg, border=border, border_width=0.0, radius=circle_radius)
            if finished:
                icon_size = float(self.token("ElStepsIconFontSize"))
                icon_rect = QRectF(
                    cx - icon_size / 2.0,
                    center_y - icon_size / 2.0,
                    icon_size,
                    icon_size,
                )
                ElIcons.paint(painter, icon_rect, "check", self.color("White"))
            else:
                draw_text(
                    painter,
                    circle_rect,
                    str(i + 1),
                    number_font,
                    fg,
                    align=Qt.AlignmentFlag.AlignCenter,
                )
            col_left = inner_left + col_w * i
            title_color = self.color(
                "Primary" if active else ("TextPrimary" if finished else "TextSecondary")
            )
            title_rect = QRectF(
                col_left,
                rect.top() + pad[1] + circle + title_gap,
                col_w,
                title_metrics.height(),
            )
            draw_text(
                painter,
                title_rect,
                step["title"],
                active_title_font if active else title_font,
                title_color,
                align=Qt.AlignmentFlag.AlignHCenter | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
            if step["description"]:
                desc_rect = QRectF(
                    col_left,
                    title_rect.bottom() + desc_gap,
                    col_w,
                    desc_metrics.height(),
                )
                draw_text(
                    painter,
                    desc_rect,
                    step["description"],
                    desc_font,
                    self.color("TextSecondary"),
                    align=Qt.AlignmentFlag.AlignHCenter | Qt.AlignmentFlag.AlignVCenter,
                    elide=True,
                )
        bottom = self._divider_bottom()
        if bottom > 0:
            pen = QPen(to_qcolor(self.color("BorderLight")))
            pen.setWidthF(bottom)
            painter.setPen(pen)
            y = rect.top() + header_h - bottom / 2.0
            painter.drawLine(QPointF(rect.left(), y), QPointF(rect.right(), y))

    def _paint_footer(self, painter: QPainter, rect: QRectF) -> None:
        footer_top = self.height() - self._footer_height()
        top_line = self._footer_divider_top()
        if top_line > 0:
            pen = QPen(to_qcolor(self.color("BorderLight")))
            pen.setWidthF(top_line)
            painter.setPen(pen)
            y = footer_top + top_line / 2.0
            painter.drawLine(QPointF(rect.left(), y), QPointF(rect.right(), y))
        prev_rect, next_rect = self._button_rects()
        self._prev_rect = prev_rect
        self._next_rect = next_rect
        info = self._button_metrics()
        font = info["font"]
        radius = float(self.token("ElButtonRadius"))
        border_width = float(self.token("ElButtonBorderWidth")[0])
        if not prev_rect.isEmpty():
            if self._hover_button == "prev":
                bg, border, fg = self.color("PrimaryLight9"), self.color("PrimaryLight7"), self.color("Primary")
            else:
                bg, border, fg = self.color("BgBase"), self.color("Border"), self.color("TextRegular")
            paint_box(painter, prev_rect, bg=bg, border=border, border_width=border_width, radius=radius)
            draw_text(painter, prev_rect, info["prev_label"], font, fg, align=Qt.AlignmentFlag.AlignCenter)
        next_hover = self._hover_button == "next"
        bg = self.color("PrimaryLight3") if next_hover else self.color("Primary")
        paint_box(painter, next_rect, bg=bg, border=bg, border_width=0.0, radius=radius)
        draw_text(painter, next_rect, info["next_label"], font, self.color("White"), align=Qt.AlignmentFlag.AlignCenter)


class ElCommandPaletteItem:
    """命令面板项（对应 WPF ``ElCommandPaletteItem``）。

    可作为 :meth:`ElCommandPalette.set_commands` 的输入项；提供 ``title`` /
    ``description`` / ``group`` / ``shortcut`` / ``command_parameter`` / ``command`` 字段。
    """

    def __init__(
        self,
        title: str = "",
        *,
        description: str | None = None,
        group: str | None = None,
        shortcut: str | None = None,
        command_parameter=None,
        command=None,
        handler=None,
        name: str | None = None,
        keywords=None,
    ) -> None:
        self.title = str(title or "")
        self.name = str(name or self.title)
        self.description = description
        self.group = group
        self.shortcut = shortcut
        self.command_parameter = command_parameter
        self.command = command
        self.handler = handler if handler is not None else (command if callable(command) else None)
        self.keywords = list(keywords or [])

    def __repr__(self) -> str:  # pragma: no cover - 调试辅助
        return f"ElCommandPaletteItem({self.title!r}, group={self.group!r})"


class ElCommandPaletteExecutedEventArgs:
    """命令面板执行事件参数（对应 WPF ``ElCommandPaletteExecutedEventArgs``）。"""

    def __init__(self, item: ElCommandPaletteItem) -> None:
        self.item = item


@dataclass
class ElCommand:
    """命令面板中的一条命令数据。"""

    name: str
    title: str = ""
    shortcut: str = ""
    description: str = ""
    handler: object = None
    keywords: list = None
    group: str | None = None

    def __post_init__(self) -> None:
        self.name = str(self.name or "")
        self.title = str(self.title or self.name)
        self.shortcut = str(self.shortcut or "")
        self.description = str(self.description or "")
        self.keywords = [str(k) for k in (self.keywords or [])]
        if self.group is not None:
            self.group = str(self.group)


class ElCommandGroup:
    """命令分组（可选）：把一组命令归到同一个分组标题下。"""

    def __init__(self, title: str = "", commands: list | None = None) -> None:
        self.title = str(title or "")
        self.commands = list(commands or [])


class _PaletteOverlay(ElOverlay):
    """命令面板浮层：过滤输入框 + 结果列表。"""

    def __init__(self, owner: "ElCommandPalette") -> None:
        super().__init__(placement="ViewportCenter", offset=0.0, show_arrow=False)
        self._owner = owner
        self._padding_token = "ElCommandPalettePadding"
        self._radius_token = "ElCommandPaletteRadius"
        self._line = QLineEdit(self)
        self._line.setFrame(False)
        self._line.setFocusPolicy(Qt.FocusPolicy.StrongFocus)
        self._line.installEventFilter(self)
        self._line.textChanged.connect(self._on_line_changed)
        self._syncing = False
        self._selected_index = 0
        self._hover_index = -1
        self._scroll = 0.0
        self._row_rects: list[tuple[dict, QRectF]] = []
        self._list_rect = QRectF()
        self._sync_editor_style()
        self._layout_children()

    # -- 样式 / 几何 ------------------------------------------------------
    def _input_font(self):
        return self._owner.make_font(f"ElInputFontSize{self._owner.size_variant}", 400)

    def _input_height(self) -> float:
        return float(self._owner.token(f"ElInputHeight{self._owner.size_variant}"))

    def _item_font(self, weight: int = 400):
        return self._owner.make_font("ElFontSizeBase", weight)

    def _desc_font(self):
        return self._owner.make_font("ElFontSizeSmall", 400)

    def _shortcut_font(self):
        return self._owner.make_font("ElFontSizeSmall", 400, family_token="ElFontFamilyMono")

    def _group_font(self):
        weight = int(self._owner.token("ElCommandPaletteGroupFontWeight"))
        return self._owner.make_font("ElCommandPaletteGroupFontSize", weight)

    def _empty_font(self):
        return self._owner.make_font("ElCommandPaletteEmptyFontSize", 400)

    def _content_rect(self) -> QRectF:
        surface = self._surface_rect()
        pad = self._content_padding()
        return QRectF(
            surface.left() + pad[0],
            surface.top() + pad[1],
            max(0.0, surface.width() - pad[0] - pad[2]),
            max(0.0, surface.height() - pad[1] - pad[3]),
        )

    def _sync_editor_style(self) -> None:
        owner = self._owner
        font = self._input_font()
        fg = owner.color("TextDisabled" if not owner.isEnabled() else "TextRegular").to_hex()
        from PySide6.QtGui import QPalette

        palette = self._line.palette()
        palette.setColor(QPalette.ColorRole.PlaceholderText, to_qcolor(owner.color("TextPlaceholder")))
        self._line.setPalette(palette)
        self._line.setStyleSheet(
            f"background: transparent; border: none; padding: 0px; margin: 0px; color: {fg};"
            f" selection-background-color: {owner.color('PrimaryLight5').to_hex()};"
            f" selection-color: {owner.color('TextPrimary').to_hex()};"
        )
        self._line.setFont(font)
        self._line.setPlaceholderText(owner.placeholder)

    def _on_theme_changed(self) -> None:
        if hasattr(self, "_line"):
            self._sync_editor_style()
        super()._on_theme_changed()

    def _layout_children(self) -> None:
        content = self._content_rect()
        height = max(1, int(round(self._input_height())))
        self._line.setGeometry(
            int(round(content.left())),
            int(round(content.top())),
            max(1, int(round(content.width()))),
            height,
        )

    def resizeEvent(self, event) -> None:  # noqa: N802
        super().resizeEvent(event)
        self._layout_children()

    def _refresh(self) -> None:
        if hasattr(self, "_line"):
            self._layout_children()
        super()._refresh()

    def _desired_width(self) -> float | None:
        return float(self._owner.token("ElDialogDefaultWidth"))

    def _list_margin_top(self) -> float:
        return float(self._owner.token("ElCommandPaletteListMargin")[1])

    def _max_list_height(self) -> float:
        return float(self._owner.token("ElControlHeightLarge")) * 10.0

    # -- 行数据 -----------------------------------------------------------
    def _build_rows(self) -> list[dict]:
        owner = self._owner
        commands = owner._filtered_commands()
        item_pad = owner.token("ElCommandPaletteItemPadding")
        group_pad = owner.token("ElCommandPaletteGroupPadding")
        title_metrics = QFontMetricsF(self._item_font())
        desc_metrics = QFontMetricsF(self._desc_font())
        group_metrics = QFontMetricsF(self._group_font())
        rows: list[dict] = []
        last_group = None
        for cmd_index, cmd in enumerate(commands):
            if cmd.group and cmd.group != last_group:
                last_group = cmd.group
                rows.append(
                    {
                        "kind": "group",
                        "title": cmd.group,
                        "height": group_metrics.height() + group_pad[1] + group_pad[3],
                    }
                )
            elif not cmd.group:
                last_group = None
            item_h = item_pad[1] + item_pad[3] + title_metrics.height()
            if cmd.description:
                item_h += desc_metrics.height()
            rows.append(
                {
                    "kind": "item",
                    "command": cmd,
                    "cmd_index": cmd_index,
                    "height": item_h,
                }
            )
        return rows

    def _list_content_height(self) -> float:
        rows = self._build_rows()
        if not rows:
            pad = self._owner.token("ElCommandPaletteEmptyPadding")
            metrics = QFontMetricsF(self._empty_font())
            return pad[1] + pad[3] + metrics.height()
        total = sum(row["height"] for row in rows)
        return min(total, self._max_list_height())

    def body_size_hint(self) -> QSize:
        height = self._input_height() + self._list_margin_top() + self._list_content_height()
        return QSize(0, max(1, int(round(height))))

    def _height_for_width(self, width: int) -> int:
        pad = self._content_padding()
        return int(round(self._content_padding()[1] + pad[3] + self.body_size_hint().height()))

    # -- 过滤 -------------------------------------------------------------
    def _on_line_changed(self, text: str) -> None:
        if self._syncing:
            return
        self._owner._filter_text = str(text or "")
        self.refresh_results()

    def set_filter_text(self, text: str) -> None:
        self._syncing = True
        try:
            self._line.setText(str(text or ""))
            self._line.setCursorPosition(len(self._line.text()))
        finally:
            self._syncing = False
        self.refresh_results()

    def refresh_results(self) -> None:
        self._selected_index = 0
        self._hover_index = -1
        self._scroll = 0.0
        self.updateGeometry()
        if self.is_open:
            self._reposition()
        self._layout_children()
        self.update()

    def open_palette(self) -> None:
        self._syncing = True
        try:
            self._line.setText("")
        finally:
            self._syncing = False
        self._owner._filter_text = ""
        self._selected_index = 0
        self._hover_index = -1
        self._scroll = 0.0
        self.placement = self._owner._placement
        self._sync_editor_style()
        self.updateGeometry()
        self.show_at(QRectF(0.0, 0.0, 0.0, 0.0).toRect())
        self._layout_children()
        self._line.setFocus()
        self.update()

    # -- 选择与滚动 -------------------------------------------------------
    def _ensure_visible(self, list_height: float) -> None:
        if list_height <= 0:
            return
        rows = self._build_rows()
        top = 0.0
        row_h = 0.0
        found = None
        for row in rows:
            if row["kind"] == "item" and row["cmd_index"] == self._selected_index:
                row_h = row["height"]
                found = True
                break
            top += row["height"]
        if found is None:
            return
        if top < self._scroll:
            self._scroll = top
        elif top + row_h > self._scroll + list_height:
            self._scroll = top + row_h - list_height
        total = sum(row["height"] for row in rows)
        self._scroll = _clamp(self._scroll, 0.0, max(0.0, total - list_height))

    def _move_selection(self, delta: int) -> None:
        commands = self._owner._filtered_commands()
        if not commands:
            return
        count = len(commands)
        self._selected_index = (self._selected_index + delta) % count
        self._hover_index = -1
        list_height = self._list_rect.height() if self._list_rect.height() > 0 else self._list_content_height()
        self._ensure_visible(list_height)
        self.update()

    def _execute_selected(self) -> None:
        commands = self._owner._filtered_commands()
        if 0 <= self._selected_index < len(commands):
            self._owner._execute(commands[self._selected_index])

    def _row_rect_index(self, pos: QPointF) -> int:
        for row, rect in self._row_rects:
            if row["kind"] == "item" and rect.contains(pos):
                return int(row["cmd_index"])
        return -1

    # -- 绘制 -------------------------------------------------------------
    def paint_body(self, painter: QPainter, content: QRectF) -> None:
        owner = self._owner
        input_h = self._input_height()
        line_bottom = content.top() + input_h
        border_width = float(owner.token("ElPopupBorderWidth")[0])
        pen = QPen(to_qcolor(owner.color("BorderLight")))
        pen.setWidthF(border_width)
        painter.setPen(pen)
        sep_y = line_bottom + self._list_margin_top() / 2.0
        painter.drawLine(QPointF(content.left(), sep_y), QPointF(content.right(), sep_y))
        list_top = line_bottom + self._list_margin_top()
        list_rect = QRectF(content.left(), list_top, content.width(), max(0.0, content.bottom() - list_top))
        self._list_rect = list_rect
        rows = self._build_rows()
        self._row_rects = []
        if not rows:
            empty_pad = owner.token("ElCommandPaletteEmptyPadding")
            draw_text(
                painter,
                QRectF(
                    list_rect.left() + empty_pad[0],
                    list_rect.top() + empty_pad[1],
                    max(0.0, list_rect.width() - empty_pad[0] - empty_pad[2]),
                    max(0.0, list_rect.height() - empty_pad[1] - empty_pad[3]),
                ),
                owner.locale().text("el.commandPalette.empty", owner.locale().text("el.common.noMatch", "无匹配数据")),
                self._empty_font(),
                owner.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
            return
        total_h = sum(row["height"] for row in rows)
        self._scroll = _clamp(self._scroll, 0.0, max(0.0, total_h - list_rect.height()))
        self._ensure_visible(list_rect.height())
        painter.save()
        painter.setClipRect(list_rect)
        item_pad = owner.token("ElCommandPaletteItemPadding")
        group_pad = owner.token("ElCommandPaletteGroupPadding")
        shortcut_margin = float(owner.token("ElCommandPaletteShortcutMargin")[0])
        item_radius = float(owner.token("ElSelectOptionRadius"))
        title_metrics = QFontMetricsF(self._item_font())
        desc_metrics = QFontMetricsF(self._desc_font())
        shortcut_metrics = QFontMetricsF(self._shortcut_font())
        group_font = self._group_font()
        group_metrics = QFontMetricsF(group_font)
        y = list_rect.top() - self._scroll
        for row in rows:
            height = row["height"]
            rect = QRectF(list_rect.left(), y, list_rect.width(), height)
            if rect.bottom() >= list_rect.top() and rect.top() <= list_rect.bottom():
                self._row_rects.append((row, rect))
            if rect.bottom() < list_rect.top() or rect.top() > list_rect.bottom():
                y += height
                continue
            if row["kind"] == "group":
                draw_text(
                    painter,
                    QRectF(
                        rect.left() + group_pad[0],
                        rect.top() + group_pad[1],
                        max(0.0, rect.width() - group_pad[0] - group_pad[2]),
                        group_metrics.height(),
                    ),
                    row["title"],
                    group_font,
                    owner.color("TextSecondary"),
                    align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                    elide=True,
                )
            else:
                cmd: ElCommand = row["command"]
                selected = row["cmd_index"] == self._selected_index
                hovered = row["cmd_index"] == self._hover_index
                if selected or hovered:
                    bg = owner.color("PrimaryLight9" if selected else "FillLight")
                    paint_box(
                        painter,
                        rect.adjusted(0.0, 1.0, 0.0, -1.0),
                        bg=bg,
                        border_width=0.0,
                        radius=item_radius,
                    )
                title_font = self._item_font(600 if selected else 400)
                fg = owner.color("Primary" if selected else "TextRegular")
                x_left = rect.left() + item_pad[0]
                x_right = rect.right() - item_pad[2]
                title_y = rect.top() + item_pad[1]
                if cmd.shortcut:
                    shortcut_w = shortcut_metrics.horizontalAdvance(cmd.shortcut)
                    shortcut_rect = QRectF(
                        x_right - shortcut_w,
                        title_y + (title_metrics.height() - shortcut_metrics.height()) / 2.0,
                        shortcut_w,
                        shortcut_metrics.height(),
                    )
                    draw_text(
                        painter,
                        shortcut_rect,
                        cmd.shortcut,
                        self._shortcut_font(),
                        owner.color("TextSecondary"),
                        align=Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter,
                    )
                    x_right = shortcut_rect.left() - shortcut_margin
                draw_text(
                    painter,
                    QRectF(x_left, title_y, max(0.0, x_right - x_left), title_metrics.height()),
                    cmd.title,
                    title_font,
                    fg,
                    align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                    elide=True,
                )
                if cmd.description:
                    draw_text(
                        painter,
                        QRectF(
                            x_left,
                            title_y + title_metrics.height(),
                            max(0.0, rect.right() - item_pad[2] - x_left),
                            desc_metrics.height(),
                        ),
                        cmd.description,
                        self._desc_font(),
                        owner.color("TextSecondary"),
                        align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                        elide=True,
                    )
            y += height
        painter.restore()

    # -- 交互 -------------------------------------------------------------
    def eventFilter(self, obj, event) -> bool:  # noqa: N802
        if obj is self._line and event.type() == QEvent.Type.KeyPress:
            key = event.key()
            if key == Qt.Key.Key_Down:
                self._move_selection(1)
                return True
            if key == Qt.Key.Key_Up:
                self._move_selection(-1)
                return True
            if key in (Qt.Key.Key_Return, Qt.Key.Key_Enter):
                self._execute_selected()
                return True
            if key == Qt.Key.Key_Escape:
                self.close_overlay()
                return True
        return super().eventFilter(obj, event)

    def keyPressEvent(self, event) -> None:  # noqa: N802
        key = event.key()
        if key == Qt.Key.Key_Down:
            self._move_selection(1)
            event.accept()
            return
        if key == Qt.Key.Key_Up:
            self._move_selection(-1)
            event.accept()
            return
        if key in (Qt.Key.Key_Return, Qt.Key.Key_Enter):
            self._execute_selected()
            event.accept()
            return
        super().keyPressEvent(event)

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        index = self._row_rect_index(event.position())
        if index != self._hover_index:
            self._hover_index = index
            self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_index != -1:
            self._hover_index = -1
            self.update()
        super().leaveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            index = self._row_rect_index(event.position())
            if index >= 0:
                self._selected_index = index
                self._execute_selected()
                event.accept()
                return
        super().mouseReleaseEvent(event)


class ElCommandPalette(ElWidget):
    """命令面板（对应 ``ElCommandPalette``）：打开浮层搜索并执行已注册命令。"""

    command_selected = ElSignal()

    def __init__(
        self,
        *,
        commands: list | None = None,
        placeholder: str | None = None,
        placement: str = "ViewportCenter",
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._commands: list[ElCommand] = []
        self._placeholder = None if placeholder is None else str(placeholder)
        self._placement = str(placement or "ViewportCenter")
        self._filter_text = ""
        self._overlay: _PaletteOverlay | None = None
        self.setSizePolicy(QSizePolicy.Policy.Preferred, QSizePolicy.Policy.Preferred)
        if commands:
            self.set_commands(commands)

    # -- 命令注册 ---------------------------------------------------------
    @property
    def placeholder(self) -> str:
        if self._placeholder is not None:
            return self._placeholder
        return self.locale().text("el.common.searchPlaceholder", "请输入搜索内容")

    @placeholder.setter
    def placeholder(self, value) -> None:
        self._placeholder = None if value is None else str(value)
        if self._overlay is not None:
            self._overlay._sync_editor_style()

    @property
    def placement(self) -> str:
        """浮层方位（默认 ``ViewportCenter``）。"""
        return self._placement

    @placement.setter
    def placement(self, value) -> None:
        self._placement = str(value or "ViewportCenter")
        if self._overlay is not None and self._overlay.is_open:
            self._overlay.placement = self._placement
            self._overlay._reposition()

    def add_command(
        self,
        name: str,
        title: str = "",
        shortcut: str = "",
        description: str = "",
        handler=None,
        keywords=None,
        group: str | None = None,
    ) -> ElCommand:
        """注册一条命令并返回它。"""
        command = ElCommand(
            str(name or ""),
            title or str(name or ""),
            shortcut,
            description,
            handler,
            list(keywords or []),
            group,
        )
        self._commands.append(command)
        if self._overlay is not None and self._overlay.is_open:
            self._overlay.refresh_results()
        return command

    def set_commands(self, commands: list) -> None:
        """批量设置命令（支持字典、``ElCommand``、``ElCommandGroup`` 与字符串）。"""
        self._commands = []
        for item in commands or []:
            if isinstance(item, ElCommandGroup):
                for sub in item.commands:
                    self._append_command(sub, default_group=item.title)
            else:
                self._append_command(item)
        if self._overlay is not None and self._overlay.is_open:
            self._overlay.refresh_results()

    def _append_command(self, item, default_group: str | None = None) -> None:
        if isinstance(item, ElCommand):
            if item.group is None and default_group is not None:
                item.group = default_group
            self._commands.append(item)
        elif isinstance(item, ElCommandPaletteItem):
            self._commands.append(
                ElCommand(
                    str(item.name or item.title),
                    str(item.title or item.name),
                    str(item.shortcut or ""),
                    str(item.description or ""),
                    item.handler,
                    list(item.keywords or []),
                    item.group if item.group is not None else default_group,
                )
            )
        elif isinstance(item, dict):
            self._commands.append(
                ElCommand(
                    str(item.get("name", item.get("title", ""))),
                    str(item.get("title", item.get("name", ""))),
                    str(item.get("shortcut", "")),
                    str(item.get("description", "")),
                    item.get("handler"),
                    list(item.get("keywords") or []),
                    item.get("group", default_group),
                )
            )
        elif isinstance(item, (tuple, list)):
            name = str(item[0]) if len(item) > 0 else ""
            title = str(item[1]) if len(item) > 1 else name
            handler = item[2] if len(item) > 2 else None
            self._commands.append(ElCommand(name, title, handler=handler, group=default_group))
        else:
            self._commands.append(ElCommand(str(item), str(item), group=default_group))

    @property
    def commands(self) -> list[ElCommand]:
        """已注册命令列表。"""
        return list(self._commands)

    def _filtered_commands(self) -> list[ElCommand]:
        query = self._filter_text.strip().lower()
        if not query:
            return list(self._commands)
        result = []
        for command in self._commands:
            haystack = " ".join(
                [command.name, command.title, command.description, " ".join(command.keywords)]
            ).lower()
            if query in haystack:
                result.append(command)
        return result

    @property
    def filter_text(self) -> str:
        """当前过滤文本。"""
        return self._filter_text

    @filter_text.setter
    def filter_text(self, value: str) -> None:
        text = str(value or "")
        self._filter_text = text
        if self._overlay is not None:
            self._overlay.set_filter_text(text)

    @property
    def visible_commands(self) -> list[ElCommand]:
        """当前过滤后的命令列表。"""
        return self._filtered_commands()

    @property
    def is_open(self) -> bool:
        return self._overlay is not None and self._overlay.is_open

    def _ensure_overlay(self) -> _PaletteOverlay:
        if self._overlay is None:
            self._overlay = _PaletteOverlay(self)
        return self._overlay

    def open(self) -> None:
        """打开命令面板。"""
        overlay = self._ensure_overlay()
        if overlay.is_open:
            overlay.refresh_results()
            return
        overlay.open_palette()

    def close(self) -> bool:  # noqa: A003
        """关闭命令面板。"""
        if self._overlay is not None and self._overlay.is_open:
            self._overlay.close_overlay()
        return True

    def toggle(self) -> None:
        """切换打开 / 关闭状态。"""
        if self.is_open:
            self.close()
        else:
            self.open()

    def _execute(self, command: ElCommand) -> None:
        self.close()
        if callable(command.handler):
            _invoke_callback(command.handler)
        self.command_selected.emit(command.name)

    def sizeHint(self) -> QSize:  # noqa: N802
        return QSize(0, 0)

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        return QSize(0, 0)

    def paint_content(self, painter: QPainter) -> None:
        # 面板视觉由浮层承担
        return


@dataclass
class ElMentionOption:
    """提及候选项。"""

    label: str
    value: object = None
    prefix: str = "@"
    disabled: bool = False

    def __post_init__(self) -> None:
        self.label = str(self.label or "")
        if self.value is None:
            self.value = self.label
        self.prefix = str(self.prefix or "@")
        self.disabled = bool(self.disabled)


def _coerce_mention_option(item, default_prefix: str = "@") -> ElMentionOption:
    if isinstance(item, ElMentionOption):
        return item
    if isinstance(item, dict):
        prefix = item.get("prefix", default_prefix)
        return ElMentionOption(
            item.get("label", item.get("value", "")),
            item.get("value"),
            prefix,
            bool(item.get("disabled", False)),
        )
    if isinstance(item, (tuple, list)) and len(item) >= 2:
        return ElMentionOption(
            item[0], item[1], item[2] if len(item) > 2 else default_prefix, False
        )
    return ElMentionOption(str(item), item, default_prefix, False)


class _MentionPopup(ElOverlay):
    """提及候选浮层。"""

    def __init__(self, owner: "ElMention") -> None:
        super().__init__(
            placement="BottomStart",
            offset=float(ElTheme.token("ElMentionPopupOffset")),
            show_arrow=False,
        )
        self._owner = owner
        self._padding_token = "ElMentionPopupPadding"
        self._radius_token = "ElMentionRadius"
        self._options: list[ElMentionOption] = []
        self._hover_index = -1
        self._row_rects: list[tuple[int, QRectF]] = []
        self._content_seen = QRectF()

    def set_options(self, options: list[ElMentionOption]) -> None:
        self._options = list(options)
        self._hover_index = self._first_enabled()
        self.updateGeometry()
        if self.is_open:
            self._reposition()
        self.update()

    def _first_enabled(self) -> int:
        for index, option in enumerate(self._options):
            if not option.disabled:
                return index
        return -1

    def _item_height(self) -> float:
        return float(self._owner.token("ElMentionItemHeight"))

    def _max_height(self) -> float:
        return float(self._owner.token("ElMentionPopupMaxHeight"))

    def _font(self):
        return self._owner.make_font("ElMentionItemFontSize", 400)

    def _desired_width(self) -> float | None:
        return max(
            float(self._owner.width()),
            float(self._owner.token("ElMentionPopupMinWidth")),
        )

    def body_size_hint(self) -> QSize:
        pad = self._content_padding()
        view_max = max(1.0, self._max_height() - pad[1] - pad[3])
        if not self._options:
            height = min(self._item_height(), view_max)
        else:
            height = min(len(self._options) * self._item_height(), view_max)
        return QSize(0, max(1, int(round(height))))

    def _row_height(self) -> float:
        return self._item_height()

    def _row_rects_for(self, content: QRectF) -> list[tuple[int, QRectF]]:
        result = []
        row_h = self._row_height()
        for index in range(len(self._options)):
            result.append(
                (index, QRectF(content.left(), content.top() + index * row_h, content.width(), row_h))
            )
        return result

    def paint_body(self, painter: QPainter, content: QRectF) -> None:
        self._content_seen = QRectF(content)
        self._row_rects = self._row_rects_for(content)
        font = self._font()
        metrics = QFontMetricsF(font)
        if not self._options:
            draw_text(
                painter,
                content,
                self._owner.locale().text("el.common.noMatch", "无匹配数据"),
                font,
                self._owner.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignCenter,
                elide=True,
            )
            return
        pad = self._owner.token("ElMentionItemPadding")
        radius = float(self._owner.token("ElMentionItemRadius"))
        painter.save()
        painter.setClipRect(content)
        for index, rect in self._row_rects:
            option = self._options[index]
            hovered = index == self._hover_index and not option.disabled
            if hovered:
                paint_box(
                    painter,
                    rect.adjusted(0.0, 1.0, 0.0, -1.0),
                    bg=self._owner.color("FillLight"),
                    border_width=0.0,
                    radius=radius,
                )
            text_color = self._owner.color(
                "TextDisabled" if option.disabled else ("Primary" if hovered else "TextRegular")
            )
            x = rect.left() + pad[0]
            text = option.label
            if option.prefix:
                # 候选项以轻量前缀标记展示，保持与输入触发一致
                prefix_w = metrics.horizontalAdvance(option.prefix)
                draw_text(
                    painter,
                    QRectF(x, rect.top(), prefix_w + 1.0, rect.height()),
                    option.prefix,
                    font,
                    self._owner.color("TextSecondary"),
                    align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                )
                x += prefix_w
            draw_text(
                painter,
                QRectF(
                    x,
                    rect.top(),
                    max(0.0, rect.right() - pad[2] - x),
                    rect.height(),
                ),
                text,
                font,
                text_color,
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
        painter.restore()

    def move_hover(self, delta: int) -> None:
        if not self._options:
            return
        count = len(self._options)
        pos = self._hover_index
        for _ in range(count):
            pos = (pos + delta) % count
            if not self._options[pos].disabled:
                self._hover_index = pos
                self.update()
                return
        self._hover_index = -1

    def activate_current(self) -> None:
        if 0 <= self._hover_index < len(self._options):
            option = self._options[self._hover_index]
            if not option.disabled:
                self._owner._choose_option(option)

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        pos = event.position()
        hover = -1
        for index, rect in self._row_rects:
            if rect.contains(pos):
                if not self._options[index].disabled:
                    hover = index
                break
        if hover != self._hover_index:
            self._hover_index = hover
            self.update()
        super().mouseMoveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            pos = event.position()
            for index, rect in self._row_rects:
                if rect.contains(pos):
                    option = self._options[index]
                    if not option.disabled:
                        self._owner._choose_option(option)
                    event.accept()
                    return
        super().mouseReleaseEvent(event)

    def keyPressEvent(self, event) -> None:  # noqa: N802
        key = event.key()
        if key == Qt.Key.Key_Down:
            self.move_hover(1)
            event.accept()
            return
        if key == Qt.Key.Key_Up:
            self.move_hover(-1)
            event.accept()
            return
        if key in (Qt.Key.Key_Return, Qt.Key.Key_Enter):
            self.activate_current()
            event.accept()
            return
        if key == Qt.Key.Key_Escape:
            self.close_overlay()
            event.accept()
            return
        super().keyPressEvent(event)


class ElMention(ElWidget):
    """提及输入框（对应 ``ElMention``）：输入前缀后弹出候选并插入提及。"""

    changed = ElSignal()
    select = ElSignal()
    cleared = ElSignal()

    def __init__(
        self,
        text: str = "",
        *,
        placeholder: str | None = None,
        options: list | None = None,
        prefixes: list | None = None,
        filterable: bool = True,
        clearable: bool = False,
        disabled: bool = False,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._value = str(text or "")
        self._placeholder = None if placeholder is None else str(placeholder)
        raw_prefixes = prefixes if prefixes is not None else ["@"]
        self._prefixes = [str(p) for p in raw_prefixes if str(p)]
        if not self._prefixes:
            self._prefixes = ["@"]
        self._options: list[ElMentionOption] = []
        self._filterable = bool(filterable)
        self._clearable = bool(clearable)
        self._focused = False
        self._hover_clear = False
        self._trigger_start = -1
        self._trigger_prefix = ""
        self._updating = False
        self._popup: _MentionPopup | None = None
        self._line = QLineEdit(self)
        self._line.setFrame(False)
        self._line.installEventFilter(self)
        self._updating = True
        self._line.setText(self._value)
        self._updating = False
        self._line.textChanged.connect(self._on_line_changed)
        self._line.textEdited.connect(self._on_text_edited)
        self._line.setPlaceholderText(self.placeholder)
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Fixed)
        self.setEnabled(not disabled)
        if options:
            self.set_options(options)
        self._sync_editor_style()

    # -- 属性 -------------------------------------------------------------
    @property
    def placeholder(self) -> str:
        if self._placeholder is not None:
            return self._placeholder
        return self.locale().text("el.mention.placeholder", "输入 @ 提及成员")

    @placeholder.setter
    def placeholder(self, value) -> None:
        self._placeholder = None if value is None else str(value)
        self._line.setPlaceholderText(self.placeholder)
        self._refresh()

    @property
    def text(self) -> str:
        return self._line.text()

    @text.setter
    def text(self, value: str) -> None:
        value = str(value or "")
        if value == self.text:
            return
        self._updating = True
        try:
            self._line.setText(value)
        finally:
            self._updating = False
        self._value = value
        self._close_popup()
        self._refresh()

    value = text

    @property
    def options(self) -> list[ElMentionOption]:
        return list(self._options)

    @options.setter
    def options(self, items) -> None:
        self.set_options(items)

    def set_options(self, items) -> None:
        """设置候选列表（字符串或 ``{label, value, prefix, disabled}`` 字典）。"""
        default_prefix = self._prefixes[0]
        self._options = [_coerce_mention_option(item, default_prefix) for item in (items or [])]
        if self._popup is not None:
            self._popup.set_options([])
            self._close_popup()

    @property
    def prefixes(self) -> list[str]:
        return list(self._prefixes)

    @prefixes.setter
    def prefixes(self, value) -> None:
        items = [str(p) for p in (value or []) if str(p)]
        self._prefixes = items or ["@"]
        self._close_popup()

    @property
    def filterable(self) -> bool:
        return self._filterable

    @filterable.setter
    def filterable(self, flag: bool) -> None:
        self._filterable = bool(flag)
        self._refresh_popup_for_context()

    @property
    def clearable(self) -> bool:
        return self._clearable

    @clearable.setter
    def clearable(self, flag: bool) -> None:
        self._clearable = bool(flag)
        self._refresh()

    @property
    def disabled(self) -> bool:
        return not self.isEnabled()

    @disabled.setter
    def disabled(self, flag: bool) -> None:
        self.setEnabled(not bool(flag))
        if flag:
            self._close_popup()

    # -- 度量与样式 -------------------------------------------------------
    def _height(self) -> float:
        return float(self.token(f"ElMentionHeight{self.size_variant}"))

    def _padding(self):
        return self.token(f"ElMentionPadding{self.size_variant}")

    def _font(self):
        return self.make_font(f"ElMentionFontSize{self.size_variant}", 400)

    def _clear_size(self) -> float:
        return float(self.token("ElInputClearBoxSize"))

    def _show_clear(self) -> bool:
        return bool(self._clearable and self.text and self.isEnabled())

    def _clear_rect(self) -> QRectF:
        if not self._show_clear():
            return QRectF()
        pad = self._padding()
        size = self._clear_size()
        return QRectF(
            self.width() - pad[2] - size,
            (self.height() - size) / 2.0,
            size,
            size,
        )

    def _update_editor_geometry(self) -> None:
        pad = self._padding()
        metrics = QFontMetricsF(self._font())
        line_h = max(1, int(round(metrics.height())))
        top = int(round((self.height() - line_h) / 2.0))
        right = self.width() - pad[2]
        if self._show_clear():
            right -= self._clear_size() + float(self.token("ElSpacingXs"))
        left = pad[0]
        self._line.setGeometry(
            int(round(left)),
            top,
            max(1, int(round(right - left))),
            line_h,
        )

    def _sync_editor_style(self) -> None:
        from PySide6.QtGui import QPalette

        font = self._font()
        fg = self.color("TextDisabled" if not self.isEnabled() else "TextRegular").to_hex()
        palette = self._line.palette()
        palette.setColor(QPalette.ColorRole.PlaceholderText, to_qcolor(self.color("TextPlaceholder")))
        palette.setColor(QPalette.ColorRole.Text, to_qcolor(self.color("TextRegular")))
        self._line.setPalette(palette)
        self._line.setStyleSheet(
            f"background: transparent; border: none; padding: 0px; margin: 0px; color: {fg};"
            f" selection-background-color: {self.color('PrimaryLight5').to_hex()};"
            f" selection-color: {self.color('TextPrimary').to_hex()};"
        )
        self._line.setFont(font)
        self._update_editor_geometry()

    def _refresh(self) -> None:
        if hasattr(self, "_line"):
            self._sync_editor_style()
        super()._refresh()

    def _on_theme_changed(self) -> None:
        if hasattr(self, "_line"):
            self._sync_editor_style()
        super()._on_theme_changed()

    # -- 尺寸 -------------------------------------------------------------
    def _base_width(self) -> float:
        return float(self.token("ElMentionPopupMinWidth"))

    def sizeHint(self) -> QSize:  # noqa: N802
        return QSize(int(round(self._base_width())), int(round(self._height())))

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        return QSize(
            int(round(float(self.token("ElControlHeightDefault")) * 2.0)),
            int(round(self._height())),
        )

    # -- 提及上下文 -------------------------------------------------------
    def _mention_context(self):
        text = self._line.text()
        cursor = self._line.cursorPosition()
        start = cursor
        while start > 0 and not text[start - 1].isspace():
            start -= 1
        segment = text[start:cursor]
        best_pos = -1
        best_prefix = ""
        for prefix in self._prefixes:
            pos = segment.rfind(prefix)
            if pos >= 0 and start + pos > best_pos:
                best_pos = start + pos
                best_prefix = prefix
        if best_pos < 0:
            return None
        query = text[best_pos + len(best_prefix):cursor]
        return best_pos, best_prefix, query

    def _visible_options(self, query: str) -> list[ElMentionOption]:
        if not self._filterable:
            return list(self._options)
        lowered = query.strip().lower()
        if not lowered:
            return list(self._options)
        result = []
        for option in self._options:
            hay = f"{option.label} {option.value}".lower()
            if lowered in hay:
                result.append(option)
        return result

    def _ensure_popup(self) -> _MentionPopup:
        if self._popup is None:
            self._popup = _MentionPopup(self)
        return self._popup

    def _close_popup(self) -> None:
        if self._popup is not None and self._popup.is_open:
            self._popup.close_overlay()

    def _refresh_popup_for_context(self) -> None:
        if not self.isEnabled():
            self._close_popup()
            return
        ctx = self._mention_context()
        if ctx is None or not self._options:
            self._trigger_start = -1
            self._close_popup()
            return
        self._trigger_start, self._trigger_prefix, query = ctx
        visible = self._visible_options(query)
        popup = self._ensure_popup()
        popup.set_options(visible)
        if not popup.is_open:
            popup.show_at(self)
        popup._reposition()
        popup.update()

    def _on_text_edited(self, _text: str) -> None:
        if self._updating:
            return
        self._refresh_popup_for_context()

    def _on_line_changed(self, text: str) -> None:
        if self._updating:
            return
        self._value = str(text or "")
        if hasattr(self, "_line"):
            self._update_editor_geometry()
        self.update()
        self.changed.emit(self._value)

    def _choose_option(self, option: ElMentionOption) -> None:
        text = self._line.text()
        cursor = self._line.cursorPosition()
        start = self._trigger_start if self._trigger_start >= 0 else cursor
        end = cursor
        prefix = option.prefix or self._trigger_prefix or self._prefixes[0]
        insert = f"{prefix}{option.label} "
        new_text = text[:start] + insert + text[end:]
        self._updating = True
        try:
            self._line.setText(new_text)
            self._line.setCursorPosition(start + len(insert))
        finally:
            self._updating = False
        self._value = new_text
        self._trigger_start = -1
        self._close_popup()
        self._refresh()
        self.changed.emit(new_text)
        self.select.emit(option)

    def clear(self) -> None:
        """清空输入文本并发出 ``cleared``。"""
        if not self.text:
            return
        self._updating = True
        try:
            self._line.setText("")
        finally:
            self._updating = False
        self._value = ""
        self._close_popup()
        self._refresh()
        self.cleared.emit()
        self.changed.emit("")

    # -- 事件 -------------------------------------------------------------
    def resizeEvent(self, event) -> None:  # noqa: N802
        super().resizeEvent(event)
        self._update_editor_geometry()

    def changeEvent(self, event) -> None:  # noqa: N802
        super().changeEvent(event)
        if event.type() == QEvent.Type.EnabledChange and hasattr(self, "_line"):
            if not self.isEnabled():
                self._close_popup()
            self._line.setReadOnly(not self.isEnabled())
            self._refresh()

    def eventFilter(self, obj, event) -> bool:  # noqa: N802
        if obj is self._line:
            et = event.type()
            if et == QEvent.Type.FocusIn:
                self._focused = True
                self.update()
            elif et == QEvent.Type.FocusOut:
                self._focused = False
                self.update()
            elif et == QEvent.Type.KeyPress and self._popup is not None and self._popup.is_open:
                key = event.key()
                if key == Qt.Key.Key_Down:
                    self._popup.move_hover(1)
                    return True
                if key == Qt.Key.Key_Up:
                    self._popup.move_hover(-1)
                    return True
                if key in (Qt.Key.Key_Return, Qt.Key.Key_Enter):
                    self._popup.activate_current()
                    return True
                if key == Qt.Key.Key_Escape:
                    self._close_popup()
                    return True
        return super().eventFilter(obj, event)

    def mousePressEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton and self.isEnabled():
            if self._show_clear() and self._clear_rect().contains(event.position()):
                self.clear()
                self._line.setFocus()
                event.accept()
                return
            self._line.setFocus()
            event.accept()
            return
        super().mousePressEvent(event)

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        over = self._show_clear() and self._clear_rect().contains(event.position())
        if over != self._hover_clear:
            self._hover_clear = over
            self.setCursor(
                Qt.CursorShape.PointingHandCursor if over else Qt.CursorShape.IBeamCursor
            )
            self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_clear:
            self._hover_clear = False
            self.setCursor(Qt.CursorShape.IBeamCursor)
            self.update()
        super().leaveEvent(event)

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        radius = float(self.token("ElMentionRadius"))
        border_width = float(self.token("ElMentionBorderWidth")[0])
        if not self.isEnabled():
            bg, border = self.color("DisabledBg"), self.color("DisabledBorder")
        elif self._focused:
            bg, border = self.color("BgBase"), self.color("Primary")
        elif self._hover:
            bg, border = self.color("BgBase"), self.color("TextDisabled")
        else:
            bg, border = self.color("BgBase"), self.color("Border")
        paint_box(painter, rect, bg=bg, border=border, border_width=border_width, radius=radius)
        clear_rect = self._clear_rect()
        if not clear_rect.isEmpty():
            pad = float(self.token("ElInputIconSize"))
            inset = max(0.0, (clear_rect.width() - pad) / 2.0)
            ElIcons.paint(
                painter,
                clear_rect.adjusted(inset, inset, -inset, -inset),
                "circle-close-filled",
                self.color("TextSecondary" if self._hover_clear else "TextPlaceholder"),
            )


class ElPathPicker(ElWidget):
    """路径选择器（对应 ``ElPathPicker``）：输入框 + 浏览按钮 + 可选面包屑。"""

    changed = ElSignal()
    segment_clicked = ElSignal()

    def __init__(
        self,
        value: str = "",
        *,
        placeholder: str | None = None,
        browse_text: str | None = None,
        separator: str = "/",
        show_breadcrumb: bool = True,
        mode: str = "File",
        disabled: bool = False,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._path = str(value or "")
        self._placeholder = None if placeholder is None else str(placeholder)
        self._browse_text = None if browse_text is None else str(browse_text)
        self._separator = str(separator or "/")
        self._show_breadcrumb = bool(show_breadcrumb)
        self._mode = self._normalize_mode(mode)
        self._hover_button = False
        self._button_pressed = False
        self._pressed_segment: str | None = None
        self._hover_segment: str | None = None
        self._crumb_hits: list[tuple[QRectF, str]] = []
        self.setMouseTracking(True)
        self.setEnabled(not disabled)
        policy = QSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Fixed)
        policy.setHeightForWidth(True)
        self.setSizePolicy(policy)
        self.setFocusPolicy(Qt.FocusPolicy.StrongFocus)

    # -- 属性 -------------------------------------------------------------
    @staticmethod
    def _normalize_mode(value) -> str:
        text = str(value or "File").strip().lower()
        return "Directory" if text.startswith(("d", "dir", "folder")) else "File"

    @property
    def value(self) -> str:
        """当前路径字符串。"""
        return self._path

    @value.setter
    def value(self, val) -> None:
        self.set_path(val, emit=False)

    @property
    def placeholder(self) -> str:
        if self._placeholder is not None:
            return self._placeholder
        return self.locale().text("el.pathPicker.placeholder", "请选择路径")

    @placeholder.setter
    def placeholder(self, value) -> None:
        self._placeholder = None if value is None else str(value)
        self._refresh()

    @property
    def browse_text(self) -> str:
        if self._browse_text is not None:
            return self._browse_text
        return "浏览"

    @browse_text.setter
    def browse_text(self, value) -> None:
        self._browse_text = None if value is None else str(value)
        self._refresh()

    @property
    def separator(self) -> str:
        return self._separator

    @separator.setter
    def separator(self, value) -> None:
        self._separator = str(value or "/")
        self._refresh()

    @property
    def show_breadcrumb(self) -> bool:
        return self._show_breadcrumb

    @show_breadcrumb.setter
    def show_breadcrumb(self, flag: bool) -> None:
        self._show_breadcrumb = bool(flag)
        self._refresh()

    @property
    def mode(self) -> str:
        """浏览模式：``File``（文件）或 ``Directory``（目录）。"""
        return self._mode

    @mode.setter
    def mode(self, value) -> None:
        self._mode = self._normalize_mode(value)

    @property
    def disabled(self) -> bool:
        return not self.isEnabled()

    @disabled.setter
    def disabled(self, flag: bool) -> None:
        self.setEnabled(not bool(flag))

    def set_path(self, path: str, emit: bool = True) -> None:
        """设置路径；``emit=True`` 时若值变化则发出 ``changed``。"""
        new_path = str(path or "")
        changed = new_path != self._path
        self._path = new_path
        self._refresh()
        if changed and emit:
            self.changed.emit(self._path)

    def clear(self) -> None:
        """清空路径（若原来非空则发出 ``changed("")``）。"""
        if not self._path:
            return
        self.set_path("", emit=True)

    # -- 度量 -------------------------------------------------------------
    def _field_height(self) -> float:
        return float(self.token(f"ElInputHeight{self.size_variant}"))

    def _font_size_token(self) -> str:
        return f"ElInputFontSize{self.size_variant}"

    def _padding(self):
        return self.token(f"ElInputPadding{self.size_variant}")

    def _field_font(self):
        return self.make_font(self._font_size_token(), 400)

    def _button_font(self):
        return self.make_font(
            f"ElButtonFontSize{self.size_variant}", int(self.token("ElButtonFontWeight"))
        )

    def _button_width(self) -> float:
        metrics = QFontMetricsF(self._button_font())
        pad = self.token(f"ElButtonPadding{self.size_variant}")
        return metrics.horizontalAdvance(self.browse_text) + pad[0] + pad[2]

    def _crumb_font(self):
        return self.make_font("ElBreadcrumbFontSize", 400)

    def _crumb_height(self) -> float:
        metrics = QFontMetricsF(self._crumb_font())
        pad = self.token("ElBreadcrumbItemPadding")
        return metrics.height() + pad[1] + pad[3]

    def _metrics(self, width: float | None = None) -> dict:
        width = float(self.width()) if width is None else float(width)
        height = self._field_height()
        margin_left = float(self.token("ElPathPickerButtonMargin")[0])
        button_w = self._button_width()
        field_w = max(0.0, width - margin_left - button_w)
        field_rect = QRectF(0.0, 0.0, field_w, height)
        button_rect = QRectF(field_w + margin_left, 0.0, button_w, height)
        crumb_h = self._crumb_height()
        show_crumb = bool(self._show_breadcrumb and self._path)
        gap = float(self.token("ElSpacingXs"))
        total_h = height + ((gap + crumb_h) if show_crumb else 0.0)
        return {
            "width": width,
            "height": height,
            "margin_left": margin_left,
            "button_w": button_w,
            "field_rect": field_rect,
            "button_rect": button_rect,
            "crumb_h": crumb_h,
            "show_crumb": show_crumb,
            "footer_gap": gap,
            "total_h": total_h,
        }

    def hasHeightForWidth(self) -> bool:  # noqa: N802
        return True

    def heightForWidth(self, width: int) -> int:  # noqa: N802
        return int(round(self._metrics(float(width))["total_h"]))

    def sizeHint(self) -> QSize:  # noqa: N802
        width = int(round(float(self.token("ElInputHeightDefault")) * 10.0))
        return QSize(width, int(round(self._metrics(float(width))["total_h"])))

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        width = int(round(float(self.token("ElControlHeightDefault")) * 3.0))
        return QSize(width, int(round(self._metrics(float(width))["total_h"])))

    # -- 面包屑 -----------------------------------------------------------
    def _breadcrumb_segments(self) -> list[tuple[str, str]]:
        path = self._path
        if not path:
            return []
        sep = self._separator
        norm = path
        if sep == "/":
            norm = path.replace("\\", "/")
        elif sep == "\\":
            norm = path.replace("/", "\\")
        parts = [part for part in norm.split(sep) if part != ""]
        if norm.startswith(sep):
            root = sep
        elif parts and len(parts[0]) == 2 and parts[0][1] == ":":
            root = parts[0] + sep
            parts = parts[1:]
        else:
            root = ""
        segments: list[tuple[str, str]] = []
        if root:
            segments.append((root, root))
        cumulative = root
        for part in parts:
            if cumulative and not cumulative.endswith(sep):
                cumulative += sep
            cumulative += part
            segments.append((part, cumulative))
        return segments

    def _layout_breadcrumbs(self, width: float) -> list[tuple[QRectF, str]]:
        info = self._metrics(width)
        if not info["show_crumb"]:
            return []
        font = self._crumb_font()
        metrics = QFontMetricsF(font)
        sep_metrics = self.token("ElBreadcrumbSeparatorMargin")
        y = info["height"] + info["footer_gap"]
        height = info["crumb_h"]
        x = 0.0
        hits: list[tuple[QRectF, str]] = []
        segments = self._breadcrumb_segments()
        sep_text = self._separator
        for index, (label, cumulative) in enumerate(segments):
            if index > 0:
                x += sep_metrics[0]
                sep_w = metrics.horizontalAdvance(sep_text)
                x += sep_w + sep_metrics[2]
            label_w = metrics.horizontalAdvance(label)
            rect = QRectF(x, y, label_w + 1.0, height)
            hits.append((rect, cumulative))
            x += label_w + 1.0
        return hits

    # -- 交互 -------------------------------------------------------------
    def browse(self) -> None:
        """打开系统文件 / 目录选择对话框并更新路径。"""
        if not self.isEnabled():
            return
        start_dir = ""
        if self._path:
            if self._mode == "Directory" and os.path.isdir(self._path):
                start_dir = self._path
            elif os.path.isdir(self._path):
                start_dir = self._path
            else:
                start_dir = os.path.dirname(self._path)
        if self._mode == "Directory":
            selected = QFileDialog.getExistingDirectory(self, self.browse_text, start_dir)
            if selected:
                self.set_path(selected, emit=True)
        else:
            selected, _filter = QFileDialog.getOpenFileName(self, self.browse_text, start_dir)
            if selected:
                self.set_path(selected, emit=True)

    def _segment_at(self, pos: QPointF) -> str | None:
        for rect, path in self._crumb_hits:
            if rect.contains(pos):
                return path
        return None

    def mousePressEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton and self.isEnabled():
            info = self._metrics()
            pos = event.position()
            self._crumb_hits = self._layout_breadcrumbs(info["width"])
            if info["button_rect"].contains(pos):
                self._button_pressed = True
                self.update()
                event.accept()
                return
            segment = self._segment_at(pos)
            if segment is not None:
                self._pressed_segment = segment
                event.accept()
                return
        super().mousePressEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            info = self._metrics()
            pos = event.position()
            if self._button_pressed:
                self._button_pressed = False
                if info["button_rect"].contains(pos) and self.isEnabled():
                    self.update()
                    self.browse()
                    event.accept()
                    return
                self.update()
            if self._pressed_segment is not None:
                segment = self._pressed_segment
                self._pressed_segment = None
                if self.isEnabled() and self._segment_at(pos) == segment:
                    self.segment_clicked.emit(segment)
                    event.accept()
                    return
        super().mouseReleaseEvent(event)

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        info = self._metrics()
        pos = event.position()
        self._crumb_hits = self._layout_breadcrumbs(info["width"])
        over_button = info["button_rect"].contains(pos)
        segment = self._segment_at(pos)
        if over_button != self._hover_button or segment != self._hover_segment:
            self._hover_button = over_button
            self._hover_segment = segment
            self.setCursor(
                Qt.CursorShape.PointingHandCursor
                if (over_button or segment is not None) and self.isEnabled()
                else Qt.CursorShape.ArrowCursor
            )
            self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_button or self._hover_segment is not None:
            self._hover_button = False
            self._hover_segment = None
            self.setCursor(Qt.CursorShape.ArrowCursor)
            self.update()
        super().leaveEvent(event)

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        info = self._metrics()
        disabled = not self.isEnabled()
        # 输入区域
        field_rect = info["field_rect"]
        field_border = self.color("DisabledBorder" if disabled else "Border")
        paint_box(
            painter,
            field_rect,
            bg=self.color("DisabledBg" if disabled else "BgBase"),
            border=field_border,
            border_width=float(self.token("ElInputBorderWidth")[0]),
            radius=float(self.token("ElInputRadius")),
        )
        pad = self._padding()
        text = self._path if self._path else self.placeholder
        text_color = self.color(
            "TextDisabled" if disabled else ("TextRegular" if self._path else "TextPlaceholder")
        )
        draw_text(
            painter,
            QRectF(
                field_rect.left() + pad[0],
                field_rect.top(),
                max(0.0, field_rect.width() - pad[0] - pad[2]),
                field_rect.height(),
            ),
            text,
            self._field_font(),
            text_color,
            align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            elide=True,
        )
        # 浏览按钮
        button_rect = info["button_rect"]
        if disabled:
            bg, border, fg = self.color("DisabledBg"), self.color("DisabledBorder"), self.color("DisabledText")
        elif self._button_pressed:
            bg, border, fg = self.color("PrimaryLight9"), self.color("PrimaryDark2"), self.color("PrimaryDark2")
        elif self._hover_button:
            bg, border, fg = self.color("PrimaryLight9"), self.color("PrimaryLight7"), self.color("Primary")
        else:
            bg, border, fg = self.color("BgBase"), self.color("Border"), self.color("TextRegular")
        paint_box(
            painter,
            button_rect,
            bg=bg,
            border=border,
            border_width=float(self.token("ElButtonBorderWidth")[0]),
            radius=float(self.token("ElButtonRadius")),
        )
        draw_text(
            painter,
            button_rect,
            self.browse_text,
            self._button_font(),
            fg,
            align=Qt.AlignmentFlag.AlignCenter,
        )
        # 面包屑
        self._crumb_hits = self._layout_breadcrumbs(info["width"])
        if self._crumb_hits:
            crumb_font = self._crumb_font()
            metrics = QFontMetricsF(crumb_font)
            sep_margins = self.token("ElBreadcrumbSeparatorMargin")
            sep_text = self._separator
            for index, (rect, path) in enumerate(self._crumb_hits):
                if index > 0:
                    sep_x = rect.left() - sep_margins[0] - metrics.horizontalAdvance(sep_text)
                    sep_rect = QRectF(sep_x, rect.top(), metrics.horizontalAdvance(sep_text) + 1.0, rect.height())
                    draw_text(
                        painter,
                        sep_rect,
                        sep_text,
                        crumb_font,
                        self.color("TextPlaceholder"),
                        align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                    )
                hovered = path == self._hover_segment and not disabled
                color = self.color("TextDisabled" if disabled else ("Primary" if hovered else "TextRegular"))
                label = self._breadcrumb_label(path)
                draw_text(
                    painter,
                    rect,
                    label,
                    crumb_font,
                    color,
                    align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                )

    def _breadcrumb_label(self, cumulative: str) -> str:
        for label, path in self._breadcrumb_segments():
            if path == cumulative:
                return label
        return cumulative


class ElSidePanel(ElWidget):
    """侧边面板容器（对应 ``ElSidePanel``）：带标题头部、可折叠与内容区。"""

    changed = ElSignal()

    def __init__(
        self,
        title: str = "",
        *,
        position: str = "Right",
        size: float | None = None,
        collapsible: bool = True,
        collapsed: bool = False,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._title = str(title or "")
        self._position = self._normalize_position(position)
        self._expanded_size = (
            float(size)
            if size is not None and float(size) > 0
            else float(self.token("ElDrawerDefaultSize"))
        )
        self._collapsible = bool(collapsible)
        self._collapsed = bool(collapsed) and self._collapsible
        self._hover_toggle = False
        self._pressed_toggle = False
        self._content = QWidget(self)
        self._body_layout = QVBoxLayout(self._content)
        self._body_layout.setSpacing(int(round(float(self.token("ElSpacingSm")))))
        self._content.setAttribute(Qt.WidgetAttribute.WA_TranslucentBackground, True)
        self.setMouseTracking(True)
        self.setSizePolicy(QSizePolicy.Policy.Fixed, QSizePolicy.Policy.Expanding)
        self._apply_layout_tokens()
        self._content.setVisible(not self._collapsed)
        self._apply_width()

    # -- 属性 -------------------------------------------------------------
    @staticmethod
    def _normalize_position(value) -> str:
        text = str(value or "Right").strip().lower()
        return "Left" if text.startswith("l") else "Right"

    @property
    def title(self) -> str:
        return self._title

    @title.setter
    def title(self, value) -> None:
        self._title = str(value or "")
        self._refresh()

    @property
    def position(self) -> str:
        """面板所在侧：``Right`` 或 ``Left``（影响折叠箭头方向）。"""
        return self._position

    @position.setter
    def position(self, value) -> None:
        new = self._normalize_position(value)
        if new == self._position:
            return
        self._position = new
        self.update()

    @property
    def size(self) -> float:
        """展开时的面板宽度（像素）。"""
        return self._expanded_size

    @size.setter
    def size(self, value) -> None:
        if value is None:
            return
        self._expanded_size = max(self._collapsed_width(), float(value))
        self._apply_width()
        self._refresh()

    @property
    def collapsible(self) -> bool:
        return self._collapsible

    @collapsible.setter
    def collapsible(self, flag: bool) -> None:
        self._collapsible = bool(flag)
        if not self._collapsible and self._collapsed:
            self._set_collapsed(False, emit=True)
        self.update()

    @property
    def collapsed(self) -> bool:
        return self._collapsed

    @collapsed.setter
    def collapsed(self, flag: bool) -> None:
        if not self._collapsible and flag:
            return
        self._set_collapsed(bool(flag), emit=True)

    def toggle(self) -> None:
        """切换折叠 / 展开。"""
        if not self._collapsible:
            return
        self._set_collapsed(not self._collapsed, emit=True)

    def _set_collapsed(self, flag: bool, *, emit: bool = True) -> None:
        flag = bool(flag)
        if flag == self._collapsed:
            return
        self._collapsed = flag
        self._content.setVisible(not flag)
        self._apply_width()
        self._refresh()
        if emit:
            self.changed.emit(self._collapsed)

    def _collapsed_width(self) -> float:
        return float(self.token("ElControlHeightLarge"))

    def _effective_width(self) -> float:
        if self._collapsed:
            return self._collapsed_width()
        return max(self._expanded_size, self._collapsed_width())

    def _apply_width(self) -> None:
        width = int(round(self._effective_width()))
        self.setFixedWidth(max(1, width))
        self._layout_content()
        self.updateGeometry()

    def _apply_layout_tokens(self) -> None:
        pad = self.token("ElSidePanelPadding")
        self._body_layout.setContentsMargins(
            int(round(pad[0])), int(round(pad[1])), int(round(pad[2])), int(round(pad[3]))
        )

    def _on_theme_changed(self) -> None:
        self._apply_layout_tokens()
        super()._on_theme_changed()

    # -- 内容 -------------------------------------------------------------
    def add(self, widget: QWidget) -> QWidget:
        """添加内容区子控件。"""
        if widget is not None:
            self._body_layout.addWidget(widget)
        return widget

    @property
    def body_layout(self) -> QVBoxLayout:
        return self._body_layout

    # -- 度量 -------------------------------------------------------------
    def _header_font(self):
        return self.make_font(
            "ElCardHeaderFontSize", int(self.token("ElSidePanelTitleFontWeight"))
        )

    def _toggle_box_size(self) -> float:
        return float(self.token("ElControlHeightSmall"))

    def _icon_size(self) -> float:
        return float(self.token("ElInputIconSize"))

    def _header_height(self) -> float:
        pad = self.token("ElSidePanelHeaderPadding")
        metrics = QFontMetricsF(self._header_font())
        return max(metrics.height(), self._toggle_box_size()) + pad[1] + pad[3]

    def _toggle_rect(self) -> QRectF:
        box = self._toggle_box_size()
        header_h = self._header_height()
        pad = self.token("ElSidePanelHeaderPadding")
        if self._collapsed:
            x = (self.width() - box) / 2.0
            y = (header_h - box) / 2.0
        else:
            x = self.width() - pad[2] - box
            y = (header_h - box) / 2.0
        return QRectF(x, y, box, box)

    def _layout_content(self) -> None:
        header_h = self._header_height()
        self._content.setGeometry(
            0,
            int(round(header_h)),
            max(0, self.width()),
            max(0, int(round(self.height() - header_h))),
        )

    def sizeHint(self) -> QSize:  # noqa: N802
        width = int(round(self._effective_width()))
        height = int(
            round(
                self._header_height()
                + max(float(self.token("ElControlHeightLarge")) * 8.0, float(self.token("ElSpacingXxl")))
            )
        )
        return QSize(width, height)

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        width = int(round(self._effective_width()))
        return QSize(width, int(round(self._header_height())))

    def resizeEvent(self, event) -> None:  # noqa: N802
        super().resizeEvent(event)
        self._layout_content()

    # -- 交互 -------------------------------------------------------------
    def mousePressEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton and self._collapsible and self.isEnabled():
            if self._toggle_rect().contains(event.position()):
                self._pressed_toggle = True
                event.accept()
                return
        super().mousePressEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton and self._pressed_toggle:
            self._pressed_toggle = False
            if self._toggle_rect().contains(event.position()):
                self.toggle()
                event.accept()
                return
        super().mouseReleaseEvent(event)

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        hover = self._collapsible and self.isEnabled() and self._toggle_rect().contains(event.position())
        if hover != self._hover_toggle:
            self._hover_toggle = hover
            self.setCursor(
                Qt.CursorShape.PointingHandCursor if hover else Qt.CursorShape.ArrowCursor
            )
            self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_toggle:
            self._hover_toggle = False
            self.setCursor(Qt.CursorShape.ArrowCursor)
            self.update()
        super().leaveEvent(event)

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        radius = float(self.token("ElCardRadius"))
        paint_box(
            painter,
            rect,
            bg=self.color("BgBase"),
            border=self.color("BorderLight"),
            border_width=float(self.token("ElCardBorderWidth")[0]),
            radius=radius,
        )
        header_h = self._header_height()
        pad = self.token("ElSidePanelHeaderPadding")
        toggle_rect = self._toggle_rect()
        if not self._collapsed and self._title:
            title_rect = QRectF(
                pad[0],
                pad[1],
                max(0.0, toggle_rect.left() - pad[0] - float(self.token("ElSidePanelHeaderExtraMargin")[0])),
                header_h - pad[1] - pad[3],
            )
            draw_text(
                painter,
                title_rect,
                self._title,
                self._header_font(),
                self.color("TextPrimary"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
        if self._collapsible:
            icon_size = self._icon_size()
            icon_name = self._toggle_icon_name()
            color = self.color("Primary" if (self._hover_toggle or self._pressed_toggle) else "TextSecondary")
            icon_rect = QRectF(
                toggle_rect.center().x() - icon_size / 2.0,
                toggle_rect.center().y() - icon_size / 2.0,
                icon_size,
                icon_size,
            )
            ElIcons.paint(painter, icon_rect, icon_name, color)
        bottom = float(self.token("ElCardHeaderBorderThickness")[3])
        if bottom > 0:
            pen = QPen(to_qcolor(self.color("BorderLight")))
            pen.setWidthF(bottom)
            painter.setPen(pen)
            y = header_h - bottom / 2.0
            painter.drawLine(QPointF(rect.left(), y), QPointF(rect.right(), y))

    def _toggle_icon_name(self) -> str:
        if self._position == "Right":
            return "arrow-left" if self._collapsed else "arrow-right"
        return "arrow-right" if self._collapsed else "arrow-left"


class ElScrollbar(ElWidget):
    """自定义滚动条（对应 ``ElScrollbar``）：垂直或水平方向，支持拖拽与滚轮。"""

    value_changed = ElSignal()

    def __init__(
        self,
        orientation: str = "Vertical",
        *,
        value: float = 0.0,
        maximum: float = 0.0,
        page_step: float = 10.0,
        single_step: float = 1.0,
        slider_size: float | None = None,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._orientation = self._normalize_orientation(orientation)
        self._maximum = max(0.0, float(maximum))
        self._page_step = max(0.0, float(page_step))
        self._single_step = max(1e-6, abs(float(single_step)))
        self._slider_size = None if slider_size is None else _clamp(float(slider_size), 0.0, 1.0)
        self._value = 0.0
        self._hover_thumb = False
        self._dragging = False
        self._drag_offset = 0.0
        self._value = _clamp(float(value), 0.0, self._maximum)
        self.setMouseTracking(True)
        self.setFocusPolicy(Qt.FocusPolicy.StrongFocus)
        self._apply_size_policy()
        self.setCursor(
            Qt.CursorShape.SizeVerCursor
            if self._orientation == "Vertical"
            else Qt.CursorShape.SizeHorCursor
        )

    # -- 属性 -------------------------------------------------------------
    @staticmethod
    def _normalize_orientation(value) -> str:
        text = str(value or "Vertical").strip().lower()
        return "Horizontal" if text.startswith("h") else "Vertical"

    def _apply_size_policy(self) -> None:
        if self._orientation == "Vertical":
            self.setSizePolicy(QSizePolicy.Policy.Fixed, QSizePolicy.Policy.Expanding)
        else:
            self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Fixed)

    @property
    def orientation(self) -> str:
        """滚动条方向：``Vertical`` 或 ``Horizontal``。"""
        return self._orientation

    @orientation.setter
    def orientation(self, value) -> None:
        new = self._normalize_orientation(value)
        if new == self._orientation:
            return
        self._orientation = new
        self._apply_size_policy()
        self._refresh()

    @property
    def value(self) -> float:
        return self._value

    @value.setter
    def value(self, val) -> None:
        self.set_value(val)

    def set_value(self, value: float, *, emit: bool = True) -> None:
        """设置值并钳制到 ``[0, maximum]``。"""
        try:
            new = _clamp(float(value), 0.0, self._maximum)
        except (TypeError, ValueError):
            return
        changed = abs(new - self._value) > 1e-9
        self._value = new
        if changed:
            self.update()
            if emit:
                self.value_changed.emit(self._value)

    @property
    def maximum(self) -> float:
        return self._maximum

    @maximum.setter
    def maximum(self, value) -> None:
        self._maximum = max(0.0, float(value))
        if self._value > self._maximum:
            self._value = self._maximum
            self.value_changed.emit(self._value)
        self._refresh()

    @property
    def page_step(self) -> float:
        return self._page_step

    @page_step.setter
    def page_step(self, value) -> None:
        self._page_step = max(0.0, float(value))
        self.update()

    @property
    def single_step(self) -> float:
        return self._single_step

    @single_step.setter
    def single_step(self, value) -> None:
        self._single_step = max(1e-6, abs(float(value)))
        self.update()

    @property
    def slider_size(self) -> float:
        """滑块占轨道的比例（0~1）；未显式设置时按 ``page_step`` 推导。"""
        if self._slider_size is not None:
            return self._slider_size
        if self._maximum <= 0:
            return 1.0
        return _clamp(self._page_step / (self._maximum + self._page_step), 0.0, 1.0)

    @slider_size.setter
    def slider_size(self, value) -> None:
        self._slider_size = None if value is None else _clamp(float(value), 0.0, 1.0)
        self.update()

    # -- 度量 -------------------------------------------------------------
    def _thickness(self) -> float:
        return float(self.token("ElSpacingSm"))

    def _track_rect(self) -> QRectF:
        rect = QRectF(self.rect())
        thickness = min(self._thickness(), rect.width() if self._orientation == "Vertical" else rect.height())
        if self._orientation == "Vertical":
            return QRectF(rect.center().x() - thickness / 2.0, rect.top(), thickness, rect.height())
        return QRectF(rect.left(), rect.center().y() - thickness / 2.0, rect.width(), thickness)

    def _track_length(self) -> float:
        track = self._track_rect()
        return track.height() if self._orientation == "Vertical" else track.width()

    def _min_thumb_length(self) -> float:
        return min(float(self.token("ElSpacingXl")), self._track_length())

    def _thumb_length(self) -> float:
        track_len = self._track_length()
        return max(self._min_thumb_length(), min(track_len, track_len * self.slider_size))

    def _progress(self) -> float:
        if self._maximum <= 0:
            return 0.0
        return _clamp(self._value / self._maximum, 0.0, 1.0)

    def _thumb_rect(self) -> QRectF:
        track = self._track_rect()
        track_len = self._track_length()
        length = self._thumb_length()
        progress = self._progress()
        offset = (track_len - length) * progress
        if self._orientation == "Vertical":
            return QRectF(track.left(), track.top() + offset, track.width(), length)
        return QRectF(track.left() + offset, track.top(), length, track.height())

    def _pos_axis(self, pos: QPointF) -> float:
        return pos.y() if self._orientation == "Vertical" else pos.x()

    def _track_start_axis(self) -> float:
        track = self._track_rect()
        return track.top() if self._orientation == "Vertical" else track.left()

    def _value_from_thumb_offset(self, offset: float) -> float:
        track_len = self._track_length()
        length = self._thumb_length()
        span = max(1e-6, track_len - length)
        progress = _clamp(offset / span, 0.0, 1.0)
        return progress * self._maximum

    def sizeHint(self) -> QSize:  # noqa: N802
        thickness = int(round(self._thickness()))
        length = int(round(float(self.token("ElControlHeightLarge")) * 4.0))
        if self._orientation == "Vertical":
            return QSize(thickness, length)
        return QSize(length, thickness)

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        thickness = int(round(self._thickness()))
        length = int(round(float(self.token("ElSpacingXl"))))
        if self._orientation == "Vertical":
            return QSize(thickness, length)
        return QSize(length, thickness)

    # -- 交互 -------------------------------------------------------------
    def mousePressEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton and self.isEnabled():
            pos = event.position()
            thumb = self._thumb_rect()
            tolerance = float(self.token("ElSpacingXs"))
            hit_thumb = thumb.adjusted(-tolerance, -tolerance, tolerance, tolerance).contains(pos)
            if hit_thumb:
                self._dragging = True
                self._drag_offset = self._pos_axis(pos) - (
                    thumb.top() if self._orientation == "Vertical" else thumb.left()
                )
                event.accept()
                return
            track = self._track_rect()
            if track.adjusted(-tolerance, -tolerance, tolerance, tolerance).contains(pos):
                length = self._thumb_length()
                offset = self._pos_axis(pos) - self._track_start_axis() - length / 2.0
                self.set_value(self._value_from_thumb_offset(offset))
                self._dragging = True
                self._drag_offset = length / 2.0
                event.accept()
                return
        super().mousePressEvent(event)

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        pos = event.position()
        if self._dragging:
            offset = self._pos_axis(pos) - self._track_start_axis() - self._drag_offset
            self.set_value(self._value_from_thumb_offset(offset))
            event.accept()
            return
        tolerance = float(self.token("ElSpacingXs"))
        over = self._thumb_rect().adjusted(-tolerance, -tolerance, tolerance, tolerance).contains(pos)
        if over != self._hover_thumb:
            self._hover_thumb = over
            self.update()
        super().mouseMoveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if self._dragging and event.button() == Qt.MouseButton.LeftButton:
            self._dragging = False
            self.update()
            event.accept()
            return
        super().mouseReleaseEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_thumb and not self._dragging:
            self._hover_thumb = False
            self.update()
        super().leaveEvent(event)

    def wheelEvent(self, event) -> None:  # noqa: N802
        if not self.isEnabled():
            super().wheelEvent(event)
            return
        delta = event.angleDelta().y()
        if delta == 0:
            delta = event.angleDelta().x()
        if delta == 0:
            super().wheelEvent(event)
            return
        steps = delta / 120.0
        self.set_value(self._value - steps * self._single_step * 3.0)
        event.accept()

    def keyPressEvent(self, event) -> None:  # noqa: N802
        key = event.key()
        if key in (Qt.Key.Key_Up, Qt.Key.Key_Left):
            self.set_value(self._value - self._single_step)
            event.accept()
            return
        if key in (Qt.Key.Key_Down, Qt.Key.Key_Right):
            self.set_value(self._value + self._single_step)
            event.accept()
            return
        if key in (Qt.Key.Key_PageUp, Qt.Key.Key_PageDown):
            delta = self._page_step if key == Qt.Key.Key_PageDown else -self._page_step
            self.set_value(self._value + delta)
            event.accept()
            return
        if key == Qt.Key.Key_Home:
            self.set_value(0.0)
            event.accept()
            return
        if key == Qt.Key.Key_End:
            self.set_value(self._maximum)
            event.accept()
            return
        super().keyPressEvent(event)

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        track = self._track_rect()
        thickness = min(track.width(), track.height())
        radius = thickness / 2.0
        paint_box(
            painter,
            track,
            bg=self.color("FillLight"),
            border=None,
            border_width=0.0,
            radius=radius,
        )
        thumb = self._thumb_rect()
        if self._dragging:
            color = self.color("TextSecondary")
        elif self._hover_thumb and self.isEnabled():
            color = self.color("TextSecondary")
        else:
            color = self.color("TextDisabled" if self.isEnabled() else "DisabledBorder")
        paint_box(painter, thumb, bg=color, border=None, border_width=0.0, radius=radius)


class _WatermarkOverlay(QWidget):
    """透明水印覆盖层：位于内容控件之上且不拦截鼠标。"""

    def __init__(self, owner: "ElWatermark") -> None:
        super().__init__(owner)
        self._owner = owner
        self.setAttribute(Qt.WidgetAttribute.WA_TransparentForMouseEvents, True)
        self.setAttribute(Qt.WidgetAttribute.WA_NoSystemBackground, True)
        self.setAttribute(Qt.WidgetAttribute.WA_TranslucentBackground, True)

    def paintEvent(self, event) -> None:  # noqa: N802
        painter = QPainter(self)
        painter.setRenderHint(QPainter.RenderHint.Antialiasing, True)
        painter.setRenderHint(QPainter.RenderHint.TextAntialiasing, True)
        try:
            self._owner._paint_watermark(painter, QRectF(self.rect()))
        finally:
            painter.end()


class ElWatermark(ElWidget):
    """水印容器（对应 ``ElWatermark``）：包裹内容并在上层平铺半透明文字。"""

    def __init__(
        self,
        content: QWidget | None = None,
        *,
        text="",
        font_size: float | None = None,
        color=None,
        rotate: float = -22.0,
        gap_x: float | None = None,
        gap_y: float | None = None,
        opacity: float | None = None,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._raw_text = text
        self._texts: list[str] = []
        self._font_size = None if font_size is None else float(font_size)
        self._color = None
        self._rotate = float(rotate)
        self._gap_x = None if gap_x is None else float(gap_x)
        self._gap_y = None if gap_y is None else float(gap_y)
        self._opacity = None if opacity is None else float(opacity)
        self._content: QWidget | None = None
        self._overlay = _WatermarkOverlay(self)
        self._set_text_raw(text)
        if color is not None:
            self.color = color
        if content is not None:
            self.set_content(content)
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Expanding)

    # -- 属性 -------------------------------------------------------------
    def _set_text_raw(self, text) -> None:
        self._raw_text = text
        if isinstance(text, (list, tuple)):
            self._texts = [str(item) for item in text if str(item)]
        elif text is None:
            self._texts = []
        else:
            value = str(text)
            self._texts = [value] if value else []

    @property
    def text(self):
        """水印文本（字符串或字符串列表）。"""
        return self._raw_text

    @text.setter
    def text(self, value) -> None:
        self._set_text_raw(value)
        self._refresh()

    @property
    def font_size(self) -> float:
        if self._font_size is not None:
            return self._font_size
        return float(self.token("ElWatermarkFontSize"))

    @font_size.setter
    def font_size(self, value) -> None:
        self._font_size = None if value is None else float(value)
        self._refresh()

    @property
    def color(self):
        """水印颜色（ElColor 或 None 表示使用 TextPlaceholder）。"""
        return self._color

    @color.setter
    def color(self, value) -> None:
        if value is None:
            self._color = None
        elif isinstance(value, ElColor):
            self._color = value
        else:
            self._color = ElColor.coerce(str(value))
        self._refresh()

    @property
    def rotate(self) -> float:
        return self._rotate

    @rotate.setter
    def rotate(self, value) -> None:
        self._rotate = float(value)
        self._refresh()

    @property
    def gap_x(self) -> float:
        if self._gap_x is not None and self._gap_x > 0:
            return self._gap_x
        return float(self.token("ElWatermarkTileWidth"))

    @gap_x.setter
    def gap_x(self, value) -> None:
        self._gap_x = None if value is None else float(value)
        self._refresh()

    @property
    def gap_y(self) -> float:
        if self._gap_y is not None and self._gap_y > 0:
            return self._gap_y
        return float(self.token("ElWatermarkTileHeight"))

    @gap_y.setter
    def gap_y(self, value) -> None:
        self._gap_y = None if value is None else float(value)
        self._refresh()

    @property
    def opacity(self) -> float:
        if self._opacity is not None:
            return _clamp(self._opacity, 0.0, 1.0)
        return _clamp(float(self.token("ElWatermarkOpacity")), 0.0, 1.0)

    @opacity.setter
    def opacity(self, value) -> None:
        self._opacity = None if value is None else float(value)
        self._refresh()

    @property
    def content(self) -> QWidget | None:
        return self._content

    # -- 内容 -------------------------------------------------------------
    def set_content(self, widget: QWidget | None) -> None:
        """设置被水印覆盖的内容控件（自动铺满整个容器）。"""
        if self._content is not None:
            self._content.setParent(None)
        self._content = widget
        if widget is not None:
            widget.setParent(self)
            widget.show()
        self._overlay.raise_()
        self._layout_children()
        self._refresh()

    def add(self, widget: QWidget) -> QWidget:
        """``set_content`` 的别名。"""
        self.set_content(widget)
        return widget

    def _layout_children(self) -> None:
        rect = self.rect()
        if self._content is not None:
            self._content.setGeometry(rect)
        self._overlay.setGeometry(rect)
        self._overlay.raise_()

    def _refresh(self) -> None:
        self._layout_children()
        self._overlay.update()
        super()._refresh()

    def _on_theme_changed(self) -> None:
        self._layout_children()
        self._overlay.update()
        super()._on_theme_changed()

    def resizeEvent(self, event) -> None:  # noqa: N802
        super().resizeEvent(event)
        self._layout_children()

    # -- 尺寸 -------------------------------------------------------------
    def sizeHint(self) -> QSize:  # noqa: N802
        if self._content is not None:
            return self._content.sizeHint()
        return QSize(int(round(self.gap_x)), int(round(self.gap_y)))

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        if self._content is not None:
            return self._content.minimumSizeHint()
        side = int(round(float(self.token("ElSpacingLg"))))
        return QSize(side, side)

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        # 水印由透明覆盖层绘制，确保盖在子控件之上
        return

    def _paint_watermark(self, painter: QPainter, rect: QRectF) -> None:
        if not self._texts or rect.width() <= 0 or rect.height() <= 0:
            return
        opacity = self.opacity
        if opacity <= 0.0:
            return
        font = self.make_font("ElWatermarkFontSize", 400, size_px=self.font_size)
        base_color = self._color if self._color is not None else ElTheme.color("TextPlaceholder")
        ink = to_qcolor(base_color)
        ink.setAlphaF(opacity)
        metrics = QFontMetricsF(font)
        line_height = metrics.height()
        tile_w = max(1.0, self.gap_x)
        tile_h = max(1.0, self.gap_y)
        total_h = line_height * len(self._texts)
        max_w = max((metrics.horizontalAdvance(t) for t in self._texts), default=1.0)
        painter.save()
        painter.setFont(font)
        painter.setPen(ink)
        start_x = -tile_w
        end_x = rect.width() + tile_w
        start_y = -tile_h
        end_y = rect.height() + tile_h
        y = start_y
        while y <= end_y:
            x = start_x
            while x <= end_x:
                cx = x + tile_w / 2.0
                cy = y + tile_h / 2.0
                painter.save()
                painter.translate(cx, cy)
                painter.rotate(self._rotate)
                for index, line in enumerate(self._texts):
                    top = -total_h / 2.0 + index * line_height
                    painter.drawText(
                        QRectF(-max_w / 2.0 - 1.0, top, max_w + 2.0, line_height),
                        int(Qt.AlignmentFlag.AlignHCenter | Qt.AlignmentFlag.AlignVCenter),
                        line,
                    )
                painter.restore()
                x += tile_w
            y += tile_h
        painter.restore()


class ElListBox(ElWidget):
    """列表框（对应 ``ElListBox``）：单选 / 多选、键盘选择、滚轮滚动与空状态。"""

    changed = ElSignal()
    selection_changed = ElSignal()

    def __init__(
        self,
        items: list | None = None,
        *,
        value=None,
        multiple: bool = False,
        disabled: bool = False,
        empty_text: str | None = None,
        item_height: float | None = None,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._items: list[dict] = []
        self._selected: set[int] = set()
        self._multiple = bool(multiple)
        self._disabled_flag = bool(disabled)
        self._empty_text = empty_text
        self._item_height = None if item_height is None else float(item_height)
        self._scroll = 0.0
        self._hover_index = -1
        self._active_index = -1
        self.setMouseTracking(True)
        self.setFocusPolicy(Qt.FocusPolicy.StrongFocus)
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Preferred)
        self.setEnabled(not self._disabled_flag)
        if items:
            self.set_items(items)
        if value is not None:
            self.set_value(value, emit=False)

    # -- 选项与选择 -------------------------------------------------------
    @staticmethod
    def _normalize_item(item) -> dict:
        if isinstance(item, dict):
            label = str(item.get("label", item.get("value", "")))
            value = item.get("value", label)
            return {"label": label, "value": value, "disabled": bool(item.get("disabled", False))}
        return {"label": str(item), "value": item, "disabled": False}

    @property
    def items(self) -> list[dict]:
        """当前列表项（规范化后的字典列表）。"""
        return [dict(item) for item in self._items]

    @items.setter
    def items(self, values) -> None:
        self.set_items(values)

    def set_items(self, items: list) -> None:
        """设置列表项（字符串或 ``{label, value, disabled}`` 字典）。"""
        selected_values = [
            self._items[index]["value"] for index in sorted(self._selected) if 0 <= index < len(self._items)
        ]
        self._items = [self._normalize_item(item) for item in (items or [])]
        self._selected = set()
        for index, item in enumerate(self._items):
            if item["value"] in selected_values:
                self._selected.add(index)
                if not self._multiple:
                    break
        self._scroll = 0.0
        self._hover_index = -1
        self._active_index = -1
        self._refresh()

    @property
    def multiple(self) -> bool:
        return self._multiple

    @multiple.setter
    def multiple(self, flag: bool) -> None:
        flag = bool(flag)
        if flag == self._multiple:
            return
        self._multiple = flag
        if not flag:
            selected = sorted(self._selected)
            self._selected = {selected[0]} if selected else set()
        self.update()

    @property
    def disabled(self) -> bool:
        return not self.isEnabled()

    @disabled.setter
    def disabled(self, flag: bool) -> None:
        self.setEnabled(not bool(flag))
        if flag:
            self._hover_index = -1
        self.update()

    @property
    def empty_text(self) -> str:
        if self._empty_text is not None:
            return str(self._empty_text)
        return self.locale().text("el.common.noData", "无数据")

    @empty_text.setter
    def empty_text(self, value) -> None:
        self._empty_text = None if value is None else str(value)
        self.update()

    @property
    def item_height(self) -> float:
        if self._item_height is not None:
            return self._item_height
        return float(self.token("ElSelectOptionHeight"))

    @item_height.setter
    def item_height(self, value) -> None:
        self._item_height = None if value is None else float(value)
        self._refresh()

    @property
    def selected_index(self) -> int:
        """单选时的选中索引；未选中或多选时返回首个选中索引 / -1。"""
        if not self._selected:
            return -1
        return min(self._selected)

    @selected_index.setter
    def selected_index(self, index: int) -> None:
        index = int(index)
        if index < 0 or index >= len(self._items) or self._items[index]["disabled"]:
            new_selected = set()
        else:
            new_selected = {index}
        if new_selected == self._selected:
            return
        self._selected = new_selected
        self._active_index = index if new_selected else -1
        self._refresh()
        self._emit_value()

    @property
    def selected_item(self) -> dict | None:
        index = self.selected_index
        if index < 0:
            return None
        return dict(self._items[index])

    @property
    def selected_items(self) -> list[dict]:
        return [dict(self._items[index]) for index in sorted(self._selected) if 0 <= index < len(self._items)]

    @property
    def value(self):
        """单选返回选中值，多选返回选中值列表。"""
        if self._multiple:
            return [
                self._items[index]["value"]
                for index in sorted(self._selected)
                if 0 <= index < len(self._items)
            ]
        index = self.selected_index
        return self._items[index]["value"] if index >= 0 else None

    @value.setter
    def value(self, val) -> None:
        self.set_value(val, emit=False)

    def set_value(self, value, *, emit: bool = True) -> None:
        """按值设置选中项。"""
        new: set[int] = set()
        if self._multiple:
            targets = list(value) if isinstance(value, (list, tuple, set)) else ([] if value is None else [value])
        else:
            targets = [] if value is None else [value]
        for target in targets:
            for index, item in enumerate(self._items):
                if item["value"] == target and not item["disabled"]:
                    new.add(index)
                    if not self._multiple:
                        break
            if not self._multiple and new:
                break
        changed = new != self._selected
        self._selected = new
        self._active_index = min(new) if new else -1
        if changed:
            self._refresh()
            if emit:
                self._emit_value()

    def _emit_value(self) -> None:
        val = self.value
        self.changed.emit(val)
        self.selection_changed.emit(val)

    def clear_selection(self) -> None:
        if not self._selected:
            return
        self._selected = set()
        self._active_index = -1
        self._refresh()
        self._emit_value()

    # -- 度量 -------------------------------------------------------------
    def _font(self, selected: bool = False):
        return self.make_font("ElSelectOptionFontSize", 600 if selected else 400)

    def _empty_font(self):
        return self.make_font("ElSelectOptionFontSize", 400)

    def _border_width(self) -> float:
        return float(self.token("ElSelectBorderWidth")[0])

    def _inner_rect(self) -> QRectF:
        bw = self._border_width()
        rect = QRectF(self.rect())
        return rect.adjusted(bw, bw, -bw, -bw)

    def _content_height(self) -> float:
        return len(self._items) * self.item_height

    def _max_scroll(self) -> float:
        inner = self._inner_rect()
        return max(0.0, self._content_height() - inner.height())

    def _item_at(self, pos: QPointF) -> int:
        inner = self._inner_rect()
        if not inner.contains(pos) or not self._items:
            return -1
        row_h = self.item_height
        local_y = pos.y() - inner.top() + self._scroll
        index = int(local_y // row_h)
        if 0 <= index < len(self._items):
            return index
        return -1

    def _ensure_visible(self, index: int) -> None:
        if index < 0 or index >= len(self._items):
            return
        inner = self._inner_rect()
        row_h = self.item_height
        top = index * row_h
        bottom = top + row_h
        if top < self._scroll:
            self._scroll = top
        elif bottom > self._scroll + inner.height():
            self._scroll = bottom - inner.height()
        self._scroll = _clamp(self._scroll, 0.0, self._max_scroll())

    def sizeHint(self) -> QSize:  # noqa: N802
        width = int(round(float(self.token("ElControlHeightLarge")) * 6.0))
        rows = max(1, min(max(len(self._items), 1), 6))
        height = int(round(self.item_height * rows + self._border_width() * 2.0))
        return QSize(width, height)

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        width = int(round(float(self.token("ElControlHeightDefault")) * 2.0))
        return QSize(width, int(round(self.item_height + self._border_width() * 2.0)))

    # -- 选择操作 ---------------------------------------------------------
    def _toggle_index(self, index: int) -> None:
        if index < 0 or index >= len(self._items):
            return
        item = self._items[index]
        if item["disabled"]:
            return
        if self._multiple:
            if index in self._selected:
                self._selected.remove(index)
            else:
                self._selected.add(index)
        else:
            if self._selected == {index}:
                return
            self._selected = {index}
        self._active_index = index
        self._refresh()
        self._emit_value()

    # -- 事件 -------------------------------------------------------------
    def focusInEvent(self, event) -> None:  # noqa: N802
        super().focusInEvent(event)
        self.update()

    def focusOutEvent(self, event) -> None:  # noqa: N802
        super().focusOutEvent(event)
        self.update()

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        index = self._item_at(event.position()) if self.isEnabled() else -1
        if index >= 0 and self._items[index]["disabled"]:
            index = -1
        if index != self._hover_index:
            self._hover_index = index
            self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_index != -1:
            self._hover_index = -1
            self.update()
        super().leaveEvent(event)

    def mousePressEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton and self.isEnabled():
            index = self._item_at(event.position())
            if index >= 0:
                self._toggle_index(index)
                self.setFocus()
                event.accept()
                return
        super().mousePressEvent(event)

    def wheelEvent(self, event) -> None:  # noqa: N802
        if not self.isEnabled():
            super().wheelEvent(event)
            return
        delta = event.angleDelta().y()
        if delta == 0:
            super().wheelEvent(event)
            return
        steps = delta / 120.0
        self._scroll = _clamp(self._scroll - steps * self.item_height, 0.0, self._max_scroll())
        self.update()
        event.accept()

    def keyPressEvent(self, event) -> None:  # noqa: N802
        if not self.isEnabled() or not self._items:
            super().keyPressEvent(event)
            return
        key = event.key()
        if key in (Qt.Key.Key_Down, Qt.Key.Key_Up):
            delta = 1 if key == Qt.Key.Key_Down else -1
            start = self._active_index if 0 <= self._active_index < len(self._items) else (
                self.selected_index if self.selected_index >= 0 else (-1 if delta > 0 else len(self._items))
            )
            index = start
            for _ in range(len(self._items)):
                index = (index + delta) % len(self._items)
                if not self._items[index]["disabled"]:
                    break
            else:
                super().keyPressEvent(event)
                return
            self._active_index = index
            self._hover_index = index
            self._ensure_visible(index)
            if not self._multiple:
                if self._selected != {index}:
                    self._selected = {index}
                    self._refresh()
                    self._emit_value()
                else:
                    self.update()
            else:
                self.update()
            event.accept()
            return
        if key in (Qt.Key.Key_Space, Qt.Key.Key_Return, Qt.Key.Key_Enter):
            index = self._hover_index if self._hover_index >= 0 else self._active_index
            if index >= 0:
                self._toggle_index(index)
            event.accept()
            return
        if key == Qt.Key.Key_Home:
            self._scroll = 0.0
            self._active_index = 0
            self.update()
            event.accept()
            return
        if key == Qt.Key.Key_End:
            self._scroll = self._max_scroll()
            self._active_index = len(self._items) - 1
            self.update()
            event.accept()
            return
        super().keyPressEvent(event)

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        radius = float(self.token("ElSelectRadius"))
        bw = self._border_width()
        paint_box(
            painter,
            rect,
            bg=self.color("DisabledBg" if not self.isEnabled() else "BgBase"),
            border=self.color("DisabledBorder" if not self.isEnabled() else ("Primary" if self.hasFocus() else "Border")),
            border_width=bw,
            radius=radius,
        )
        inner = self._inner_rect()
        if not self._items:
            margin = self.token("ElListBoxEmptyMargin")
            draw_text(
                painter,
                QRectF(
                    inner.left() + margin[0],
                    inner.top() + margin[1],
                    max(0.0, inner.width() - margin[0] - margin[2]),
                    max(0.0, inner.height() - margin[1] - margin[3]),
                ),
                self.empty_text,
                self._empty_font(),
                self.color("TextPlaceholder"),
                align=Qt.AlignmentFlag.AlignCenter,
                elide=True,
            )
            return
        row_h = self.item_height
        self._scroll = _clamp(self._scroll, 0.0, self._max_scroll())
        painter.save()
        painter.setClipRect(inner)
        item_pad = self.token("ElListBoxItemPadding")
        item_radius = float(self.token("ElSelectOptionRadius"))
        icon_size = float(self.token("ElSelectIconSize"))
        row_step = row_h
        y = inner.top() - self._scroll
        for index, item in enumerate(self._items):
            row_rect = QRectF(inner.left(), y, inner.width(), row_h)
            if row_rect.bottom() >= inner.top() and row_rect.top() <= inner.bottom():
                selected = index in self._selected
                hovered = index == self._hover_index and not item["disabled"] and self.isEnabled()
                disabled = item["disabled"] or not self.isEnabled()
                if selected or hovered:
                    bg_token = "PrimaryLight9" if selected else "FillLight"
                    paint_box(
                        painter,
                        row_rect.adjusted(0.0, 1.0, 0.0, -1.0),
                        bg=self.color(bg_token),
                        border_width=0.0,
                        radius=item_radius,
                    )
                fg = self.color(
                    "TextDisabled" if disabled else ("Primary" if selected else "TextRegular")
                )
                text_right = row_rect.right() - item_pad[2]
                if selected:
                    icon_rect = QRectF(
                        text_right - icon_size,
                        row_rect.center().y() - icon_size / 2.0,
                        icon_size,
                        icon_size,
                    )
                    ElIcons.paint(
                        painter,
                        icon_rect,
                        "check",
                        self.color("TextDisabled" if disabled else "Primary"),
                    )
                    text_right = icon_rect.left() - float(self.token("ElSpacingXs"))
                draw_text(
                    painter,
                    QRectF(
                        row_rect.left() + item_pad[0],
                        row_rect.top(),
                        max(0.0, text_right - row_rect.left() - item_pad[0]),
                        row_rect.height(),
                    ),
                    item["label"],
                    self._font(selected),
                    fg,
                    align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                    elide=True,
                )
            y += row_step
        painter.restore()
        # 滚动条指示
        total = self._content_height()
        if total > inner.height() + 0.5 and inner.height() > 0:
            bar_w = float(self.token("ElSpacingXs"))
            bar_h = max(float(self.token("ElSpacingXl")), inner.height() * inner.height() / total)
            bar_h = min(bar_h, inner.height())
            max_scroll = self._max_scroll()
            ratio = self._scroll / max_scroll if max_scroll > 0 else 0.0
            bar_y = inner.top() + (inner.height() - bar_h) * ratio
            bar = QRectF(inner.right() - bar_w, bar_y, bar_w, bar_h)
            painter.setPen(Qt.PenStyle.NoPen)
            painter.setBrush(to_qcolor(self.color("TextDisabled")))
            painter.drawRoundedRect(bar, bar_w / 2.0, bar_w / 2.0)


class ElSearchBox(ElWidget):
    """搜索框（对应 ``ElSearchBox``）：输入框 + 搜索按钮 + 可选清除按钮。"""

    search = ElSignal()
    changed = ElSignal()
    cleared = ElSignal()

    def __init__(
        self,
        value: str = "",
        *,
        placeholder: str | None = None,
        clearable: bool = False,
        button_text: str | None = None,
        disabled: bool = False,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._value = str(value or "")
        self._placeholder = None if placeholder is None else str(placeholder)
        self._clearable = bool(clearable)
        self._button_text = None if button_text is None else str(button_text)
        self._focused = False
        self._hover_clear = False
        self._hover_button = False
        self._pressed_button = False
        self._syncing = False
        self._line = QLineEdit(self)
        self._line.setFrame(False)
        self._line.installEventFilter(self)
        self._syncing = True
        self._line.setText(self._value)
        self._syncing = False
        self._line.setPlaceholderText(self.placeholder)
        self._line.textChanged.connect(self._on_line_changed)
        self._line.returnPressed.connect(self.submit)
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Fixed)
        self.setEnabled(not disabled)
        self._sync_editor_style()

    # -- 属性 -------------------------------------------------------------
    @property
    def placeholder(self) -> str:
        if self._placeholder is not None:
            return self._placeholder
        return self.locale().text("el.common.searchPlaceholder", "请输入搜索内容")

    @placeholder.setter
    def placeholder(self, value) -> None:
        self._placeholder = None if value is None else str(value)
        self._line.setPlaceholderText(self.placeholder)
        self._refresh()

    @property
    def button_text(self) -> str:
        if self._button_text is not None:
            return self._button_text
        return "搜索"

    @button_text.setter
    def button_text(self, value) -> None:
        self._button_text = None if value is None else str(value)
        self._refresh()

    @property
    def text(self) -> str:
        return self._line.text() if hasattr(self, "_line") else self._value

    @text.setter
    def text(self, value: str) -> None:
        value = str(value or "")
        if value == self.text:
            return
        self._syncing = True
        try:
            self._line.setText(value)
        finally:
            self._syncing = False
        self._value = value
        self._refresh()

    value = text

    @property
    def clearable(self) -> bool:
        return self._clearable

    @clearable.setter
    def clearable(self, flag: bool) -> None:
        self._clearable = bool(flag)
        self._refresh()

    @property
    def disabled(self) -> bool:
        return not self.isEnabled()

    @disabled.setter
    def disabled(self, flag: bool) -> None:
        self.setEnabled(not bool(flag))

    def clear(self) -> None:
        """清空文本并发出 ``cleared``、``changed("")`` 与 ``search("")``。"""
        if not self.text:
            return
        self._syncing = True
        try:
            self._line.setText("")
        finally:
            self._syncing = False
        self._value = ""
        self._refresh()
        self.cleared.emit()
        self.changed.emit("")
        self.search.emit("")

    def submit(self) -> None:
        """触发搜索：发出 ``search(text)``。"""
        if not self.isEnabled():
            return
        self.search.emit(self.text)

    def _on_line_changed(self, text: str) -> None:
        if self._syncing:
            return
        self._value = str(text or "")
        self._update_editor_geometry()
        self.update()
        self.changed.emit(self._value)

    # -- 度量与样式 -------------------------------------------------------
    def _height(self) -> float:
        return float(self.token(f"ElInputHeight{self.size_variant}"))

    def _padding(self):
        return self.token(f"ElInputPadding{self.size_variant}")

    def _field_font(self):
        return self.make_font(f"ElInputFontSize{self.size_variant}", 400)

    def _button_font(self):
        return self.make_font(
            f"ElButtonFontSize{self.size_variant}", int(self.token("ElButtonFontWeight"))
        )

    def _clear_size(self) -> float:
        return float(self.token("ElInputClearBoxSize"))

    def _show_clear(self) -> bool:
        return bool(self._clearable and self.text and self.isEnabled())

    def _metrics(self, width: float | None = None) -> dict:
        width = float(self.width()) if width is None else float(width)
        height = self._height()
        bmetrics = QFontMetricsF(self._button_font())
        bpad = self.token(f"ElButtonPadding{self.size_variant}")
        button_w = max(height, bmetrics.horizontalAdvance(self.button_text) + bpad[0] + bpad[2])
        gap = float(self.token("ElSpacingXs"))
        field_w = max(0.0, width - button_w - gap)
        field_rect = QRectF(0.0, 0.0, field_w, height)
        button_rect = QRectF(field_w + gap, 0.0, button_w, height)
        pad = self._padding()
        clear_size = self._clear_size()
        show_clear = self._show_clear()
        clear_rect = QRectF()
        if show_clear:
            clear_rect = QRectF(
                field_rect.right() - pad[2] - clear_size,
                (height - clear_size) / 2.0,
                clear_size,
                clear_size,
            )
        suffix = (clear_size + float(self.token("ElInputIconGap")[0])) if show_clear else 0.0
        return {
            "width": width,
            "height": height,
            "button_w": button_w,
            "gap": gap,
            "field_rect": field_rect,
            "button_rect": button_rect,
            "pad": pad,
            "clear_rect": clear_rect,
            "show_clear": show_clear,
            "suffix": suffix,
        }

    def _update_editor_geometry(self) -> None:
        if not hasattr(self, "_line"):
            return
        info = self._metrics()
        pad = info["pad"]
        metrics = QFontMetricsF(self._field_font())
        line_h = max(1, int(round(metrics.height())))
        top = int(round((self.height() - line_h) / 2.0))
        left = info["field_rect"].left() + pad[0]
        right = info["field_rect"].right() - pad[2] - info["suffix"]
        self._line.setGeometry(
            int(round(left)),
            top,
            max(1, int(round(right - left))),
            line_h,
        )

    def _sync_editor_style(self) -> None:
        from PySide6.QtGui import QPalette

        if not hasattr(self, "_line"):
            return
        font = self._field_font()
        fg = self.color("TextDisabled" if not self.isEnabled() else "TextRegular").to_hex()
        palette = self._line.palette()
        palette.setColor(QPalette.ColorRole.PlaceholderText, to_qcolor(self.color("TextPlaceholder")))
        palette.setColor(QPalette.ColorRole.Text, to_qcolor(self.color("TextRegular")))
        self._line.setPalette(palette)
        self._line.setStyleSheet(
            f"background: transparent; border: none; padding: 0px; margin: 0px; color: {fg};"
            f" selection-background-color: {self.color('PrimaryLight5').to_hex()};"
            f" selection-color: {self.color('TextPrimary').to_hex()};"
        )
        self._line.setFont(font)
        self._line.setReadOnly(not self.isEnabled())
        self._update_editor_geometry()

    def _refresh(self) -> None:
        self._sync_editor_style()
        super()._refresh()

    def _on_theme_changed(self) -> None:
        self._sync_editor_style()
        super()._on_theme_changed()

    def sizeHint(self) -> QSize:  # noqa: N802
        width = int(round(float(self.token("ElInputHeightDefault")) * 10.0))
        return QSize(width, int(round(self._height())))

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        width = int(round(float(self.token("ElControlHeightDefault")) * 3.0))
        return QSize(width, int(round(self._height())))

    # -- 事件 -------------------------------------------------------------
    def resizeEvent(self, event) -> None:  # noqa: N802
        super().resizeEvent(event)
        self._update_editor_geometry()

    def changeEvent(self, event) -> None:  # noqa: N802
        super().changeEvent(event)
        if event.type() == QEvent.Type.EnabledChange and hasattr(self, "_line"):
            self._line.setReadOnly(not self.isEnabled())
            self._refresh()

    def eventFilter(self, obj, event) -> bool:  # noqa: N802
        if obj is self._line:
            et = event.type()
            if et == QEvent.Type.FocusIn:
                self._focused = True
                self.update()
            elif et == QEvent.Type.FocusOut:
                self._focused = False
                self.update()
        return super().eventFilter(obj, event)

    def mousePressEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton and self.isEnabled():
            info = self._metrics()
            pos = event.position()
            if info["show_clear"] and info["clear_rect"].contains(pos):
                self.clear()
                self._line.setFocus()
                event.accept()
                return
            if info["button_rect"].contains(pos):
                self._pressed_button = True
                self.update()
                event.accept()
                return
            self._line.setFocus()
            event.accept()
            return
        super().mousePressEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton and self._pressed_button:
            self._pressed_button = False
            info = self._metrics()
            if info["button_rect"].contains(event.position()) and self.isEnabled():
                self.update()
                self.submit()
                event.accept()
                return
            self.update()
        super().mouseReleaseEvent(event)

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        info = self._metrics()
        pos = event.position()
        over_clear = bool(info["show_clear"] and info["clear_rect"].contains(pos))
        over_button = info["button_rect"].contains(pos)
        if over_clear != self._hover_clear or over_button != self._hover_button:
            self._hover_clear = over_clear
            self._hover_button = over_button
            self.setCursor(
                Qt.CursorShape.PointingHandCursor
                if (over_clear or over_button) and self.isEnabled()
                else Qt.CursorShape.IBeamCursor
            )
            self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_clear or self._hover_button:
            self._hover_clear = False
            self._hover_button = False
            self.setCursor(Qt.CursorShape.IBeamCursor)
            self.update()
        super().leaveEvent(event)

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        info = self._metrics()
        disabled = not self.isEnabled()
        field_rect = info["field_rect"]
        if disabled:
            border = self.color("DisabledBorder")
            bg = self.color("DisabledBg")
        elif self._focused:
            border = self.color("Primary")
            bg = self.color("BgBase")
        elif self._hover:
            border = self.color("TextDisabled")
            bg = self.color("BgBase")
        else:
            border = self.color("Border")
            bg = self.color("BgBase")
        paint_box(
            painter,
            field_rect,
            bg=bg,
            border=border,
            border_width=float(self.token("ElInputBorderWidth")[0]),
            radius=float(self.token("ElInputRadius")),
        )
        if info["show_clear"]:
            clear_rect = info["clear_rect"]
            icon_token = float(self.token("ElInputIconSize"))
            inset = max(0.0, (clear_rect.width() - icon_token) / 2.0)
            ElIcons.paint(
                painter,
                clear_rect.adjusted(inset, inset, -inset, -inset),
                "circle-close-filled",
                self.color("TextSecondary" if self._hover_clear else "TextPlaceholder"),
            )
        button_rect = info["button_rect"]
        if disabled:
            bb, bb_border, bfg = self.color("DisabledBg"), self.color("DisabledBorder"), self.color("DisabledText")
        elif self._pressed_button:
            bb = bb_border = self.color("PrimaryDark2")
            bfg = self.color("White")
        elif self._hover_button:
            bb = bb_border = self.color("PrimaryLight3")
            bfg = self.color("White")
        else:
            bb = bb_border = self.color("Primary")
            bfg = self.color("White")
        paint_box(
            painter,
            button_rect,
            bg=bb,
            border=bb_border,
            border_width=float(self.token("ElButtonBorderWidth")[0]),
            radius=float(self.token("ElButtonRadius")),
        )
        draw_text(
            painter,
            button_rect,
            self.button_text,
            self._button_font(),
            bfg,
            align=Qt.AlignmentFlag.AlignCenter,
            elide=True,
        )


_NOTIFICATION_CENTER_ICONS = {
    "Success": ("success-filled", "Success"),
    "Warning": ("warning-filled", "Warning"),
    "Info": ("info-filled", "Info"),
    "Error": ("circle-close-filled", "Danger"),
    "Danger": ("circle-close-filled", "Danger"),
}


class ElNotificationItem:
    """通知中心条目（对应 WPF ``ElNotificationItem``）。"""

    def __init__(self, title: str = "", message: str | None = None, time: str | None = None, is_read: bool = False) -> None:
        self.title = str(title or "")
        self.message = None if message is None else str(message)
        self.time = time
        self.is_read = bool(is_read)

    def __repr__(self) -> str:  # pragma: no cover - 调试辅助
        return f"ElNotificationItem({self.title!r}, is_read={self.is_read})"


class ElNotificationCenter(ElWidget):
    """通知中心（对应 ``ElNotificationCenter``）：汇总、展示与移除通知记录。"""

    changed = ElSignal()
    removed = ElSignal()

    def __init__(self, *, width: float | None = None, parent=None) -> None:
        super().__init__(parent)
        self._width = None if width is None else float(width)
        self._items: list[dict] = []
        self._hover_index = -1
        self._hover_close_index = -1
        self.setMouseTracking(True)
        self.setSizePolicy(QSizePolicy.Policy.Preferred, QSizePolicy.Policy.Preferred)

    # -- 数据 -------------------------------------------------------------
    @staticmethod
    def _normalize_type(value) -> str:
        raw = value.value if hasattr(value, "value") else value
        text = str(raw or "Info").strip().lower()
        mapping = {
            "success": "Success",
            "warning": "Warning",
            "info": "Info",
            "error": "Error",
            "danger": "Danger",
        }
        return mapping.get(text, "Info")

    @property
    def items(self) -> list[dict]:
        """当前通知记录列表（字典副本）。"""
        return [dict(item) for item in self._items]

    def add(
        self,
        title: str,
        message: str = "",
        message_type: str = "Info",
        position: str = "TopRight",
    ) -> dict:
        """添加一条通知记录并返回它。

        ``title`` 也可以直接传入 :class:`ElNotificationItem`。
        """
        if isinstance(title, ElNotificationItem):
            item = title
            record = {
                "title": str(item.title or ""),
                "message": str(item.message or ""),
                "message_type": self._normalize_type(message_type),
                "position": str(position or "TopRight"),
                "time": item.time,
                "is_read": bool(item.is_read),
            }
        else:
            record = {
                "title": str(title or ""),
                "message": str(message or ""),
                "message_type": self._normalize_type(message_type),
                "position": str(position or "TopRight"),
            }
        self._items.append(record)
        self._refresh()
        self.changed.emit(self.items)
        return dict(record)

    def remove(self, index: int) -> None:
        """按索引移除一条通知。"""
        try:
            idx = int(index)
        except (TypeError, ValueError):
            return
        if idx < 0 or idx >= len(self._items):
            return
        self._items.pop(idx)
        self._hover_index = -1
        self._hover_close_index = -1
        self._refresh()
        self.removed.emit(idx)
        self.changed.emit(self.items)

    def clear(self) -> None:
        """清空所有通知记录。"""
        if not self._items:
            return
        self._items = []
        self._hover_index = -1
        self._hover_close_index = -1
        self._refresh()
        self.changed.emit(self.items)

    # -- 度量 -------------------------------------------------------------
    def _default_width(self) -> float:
        if self._width is not None and self._width > 0:
            return self._width
        return float(self.token("ElNotificationWidth"))

    def _title_font(self):
        return self.make_font(
            "ElNotificationTitleFontSize", int(self.token("ElNotificationCenterTitleFontWeight"))
        )

    def _message_font(self):
        return self.make_font("ElNotificationFontSize", 400)

    def _empty_font(self):
        return self.make_font("ElNotificationFontSize", 400)

    def _layout_rows(self, width: float) -> list[dict]:
        width = max(1.0, float(width))
        pad = self.token("ElNotificationCenterPadding")
        title_font = self._title_font()
        message_font = self._message_font()
        title_metrics = QFontMetricsF(title_font)
        message_metrics = QFontMetricsF(message_font)
        icon_size = float(self.token("ElNotificationIconSize"))
        icon_gap = float(self.token("ElNotificationIconGap")[0])
        close_size = float(self.token("ElNotificationCloseSize"))
        close_gap = float(self.token("ElNotificationCloseGap")[0])
        message_gap = float(self.token("ElNotificationCenterMessageMargin")[1])
        divider = float(self.token("ElNotificationCenterDividerThickness")[3])
        content_w = max(
            1.0,
            width - pad[0] - pad[2] - icon_size - icon_gap - close_size - close_gap,
        )
        y = 0.0
        rows: list[dict] = []
        for index, record in enumerate(self._items):
            title = record["title"]
            message = record["message"]
            title_h = title_metrics.height() if title else 0.0
            if message:
                message_h = message_metrics.boundingRect(
                    QRectF(0.0, 0.0, content_w, 100000.0),
                    int(Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignTop | Qt.TextFlag.TextWordWrap),
                    message,
                ).height()
            else:
                message_h = 0.0
            gap = message_gap if (title and message) else 0.0
            content_h = max(title_h + gap + message_h, icon_size, close_size)
            row_h = content_h + pad[1] + pad[3]
            content_left = pad[0] + icon_size + icon_gap
            content_right = width - pad[2] - close_size - close_gap
            icon_rect = QRectF(pad[0], y + pad[1], icon_size, icon_size)
            close_rect = QRectF(
                width - pad[2] - close_size,
                y + pad[1] + max(0.0, (title_h - close_size) / 2.0),
                close_size,
                close_size,
            )
            title_rect = QRectF(content_left, y + pad[1], max(0.0, content_right - content_left), title_h)
            message_rect = QRectF(
                content_left,
                y + pad[1] + title_h + gap,
                max(0.0, content_right - content_left),
                message_h,
            )
            rows.append(
                {
                    "index": index,
                    "record": record,
                    "rect": QRectF(0.0, y, width, row_h),
                    "icon_rect": icon_rect,
                    "close_rect": close_rect,
                    "title_rect": title_rect,
                    "message_rect": message_rect,
                }
            )
            y += row_h
            if index < len(self._items) - 1:
                y += divider
        return rows

    def _rows_height(self, width: float) -> float:
        rows = self._layout_rows(width)
        if not rows:
            return self._empty_height()
        last = rows[-1]["rect"]
        return last.bottom()

    def _empty_height(self) -> float:
        margin = self.token("ElNotificationCenterEmptyMargin")
        metrics = QFontMetricsF(self._empty_font())
        return margin[1] + metrics.height() + margin[3]

    def sizeHint(self) -> QSize:  # noqa: N802
        width = self._default_width()
        return QSize(int(round(width)), max(1, int(round(self._rows_height(width)))))

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        width = float(self.token("ElControlHeightDefault")) * 6.0
        return QSize(int(round(width)), max(1, int(round(self._empty_height()))))

    # -- 交互 -------------------------------------------------------------
    def _row_and_close_at(self, pos: QPointF) -> tuple[int, int, int]:
        rows = self._layout_rows(self.width() or self._default_width())
        for row in rows:
            if row["close_rect"].contains(pos):
                return row["index"], row["index"], row["index"]
            if row["rect"].contains(pos):
                return row["index"], -1, row["index"]
        return -1, -1, -1

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        hover, close_hover, _ = self._row_and_close_at(event.position())
        if hover != self._hover_index or close_hover != self._hover_close_index:
            self._hover_index = hover
            self._hover_close_index = close_hover
            self.setCursor(
                Qt.CursorShape.PointingHandCursor
                if close_hover >= 0
                else Qt.CursorShape.ArrowCursor
            )
            self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_index != -1 or self._hover_close_index != -1:
            self._hover_index = -1
            self._hover_close_index = -1
            self.setCursor(Qt.CursorShape.ArrowCursor)
            self.update()
        super().leaveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            _hover, close_hover, _row = self._row_and_close_at(event.position())
            if close_hover >= 0:
                self.remove(close_hover)
                event.accept()
                return
        super().mouseReleaseEvent(event)

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        radius = float(self.token("ElNotificationCenterRadius"))
        paint_box(
            painter,
            rect,
            bg=self.color("BgBase"),
            border=self.color("BorderLight"),
            border_width=float(self.token("ElNotificationBorderWidth")[0]),
            radius=radius,
        )
        width = float(self.width()) if self.width() > 0 else self._default_width()
        rows = self._layout_rows(width)
        if not rows:
            margin = self.token("ElNotificationCenterEmptyMargin")
            draw_text(
                painter,
                QRectF(
                    rect.left() + margin[0],
                    rect.top() + margin[1],
                    max(0.0, rect.width() - margin[0] - margin[2]),
                    max(0.0, rect.height() - margin[1] - margin[3]),
                ),
                self.locale().text("el.notificationCenter.empty", "暂无通知"),
                self._empty_font(),
                self.color("TextPlaceholder"),
                align=Qt.AlignmentFlag.AlignCenter,
                elide=True,
            )
            return
        title_font = self._title_font()
        message_font = self._message_font()
        divider = float(self.token("ElNotificationCenterDividerThickness")[3])
        painter.save()
        clip_path = QPainterPath()
        clip_path.addRoundedRect(rect, radius, radius)
        painter.setClipPath(clip_path)
        for row in rows:
            row_rect = row["rect"]
            record = row["record"]
            if row["index"] == self._hover_index:
                painter.fillRect(row_rect, to_qcolor(self.color("FillLight")))
            icon_name, color_token = _NOTIFICATION_CENTER_ICONS.get(
                record["message_type"], _NOTIFICATION_CENTER_ICONS["Info"]
            )
            if record["message_type"] == "Danger":
                color_token = "Danger"
            ElIcons.paint(painter, row["icon_rect"], icon_name, self.color(color_token))
            if record["title"]:
                draw_text(
                    painter,
                    row["title_rect"],
                    record["title"],
                    title_font,
                    self.color("TextPrimary"),
                    align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                    elide=True,
                )
            if record["message"]:
                painter.setFont(message_font)
                painter.setPen(to_qcolor(self.color("TextRegular")))
                painter.drawText(
                    row["message_rect"],
                    int(Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignTop | Qt.TextFlag.TextWordWrap),
                    record["message"],
                )
            close_color = (
                "TextPrimary"
                if row["index"] == self._hover_close_index
                else "TextSecondary"
            )
            ElIcons.paint(painter, row["close_rect"], "close", self.color(close_color))
            if row["index"] < len(rows) - 1 and divider > 0:
                pen = QPen(to_qcolor(self.color("BorderLight")))
                pen.setWidthF(divider)
                painter.setPen(pen)
                y = row_rect.bottom() + divider / 2.0
                pad = self.token("ElNotificationCenterPadding")
                painter.drawLine(QPointF(pad[0], y), QPointF(max(pad[0], rect.right() - pad[2]), y))
        painter.restore()
