"""导航类组件：ElTabs / ElBreadcrumb / ElSteps / ElMenu / ElCollapse / ElPagination / ElBacktop / ElAnchor / ElAffix。

全部自绘，颜色只来自语义令牌（``self.color(...)``），尺寸 / 圆角 / 字号只来自令牌
（``self.token(...)``），主题切换时由 :class:`ElWidget` 自动重绘。
"""

from __future__ import annotations

from PySide6.QtCore import QEvent, QPoint, QPointF, QRect, QRectF, QSize, Qt
from PySide6.QtGui import QColor, QFontMetricsF, QPainter, QPainterPath, QPen
from PySide6.QtWidgets import (
    QAbstractScrollArea,
    QGraphicsDropShadowEffect,
    QLabel,
    QLineEdit,
    QSizePolicy,
    QVBoxLayout,
    QWidget,
)

from .._signal import ElSignal
from ..enums import ElDirection, ElOverlayPlacement, coerce_enum
from ..icons import ElIcons
from ..overlay import ElOverlay
from ..painting import draw_text, paint_box, rounded_path, to_qcolor
from .base_widget import ElWidget


# ── 公共辅助 ────────────────────────────────────────────────────────────────
def _hairline(widget) -> float:
    """通用发丝边框宽度（使用已有的 1px 边框令牌，避免写死数值）。"""
    return float(widget.token("ElPopupBorderWidth")[0])


def _paragraph_flags():
    return Qt.TextFlag.TextWordWrap | Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignTop


def _paragraph_height(text: str, font, width: float) -> float:
    """按给定宽度计算自动换行文本高度。"""
    if not text:
        return 0.0
    metrics = QFontMetricsF(font)
    bounds = metrics.boundingRect(QRectF(0.0, 0.0, max(1.0, float(width)), 1e9), _paragraph_flags(), text)
    return float(bounds.height())


def _top_rounded_path(rect, radius: float) -> QPainterPath:
    """仅顶部两角圆角的路径。"""
    rect = QRectF(rect)
    limit = min(rect.width() / 2.0, rect.height())
    r = max(0.0, min(float(radius), limit))
    path = QPainterPath()
    if r <= 0.0:
        path.addRect(rect)
        return path
    path.moveTo(rect.left(), rect.bottom())
    path.lineTo(rect.left(), rect.top() + r)
    path.quadTo(rect.left(), rect.top(), rect.left() + r, rect.top())
    path.lineTo(rect.right() - r, rect.top())
    path.quadTo(rect.right(), rect.top(), rect.right(), rect.top() + r)
    path.lineTo(rect.right(), rect.bottom())
    path.closeSubpath()
    return path


def _as_content_widget(value, parent=None):
    """把字符串内容包装为 QLabel，QWidget 原样返回。"""
    if value is None:
        return None
    if isinstance(value, QWidget):
        return value
    label = QLabel(str(value), parent)
    label.setWordWrap(True)
    return label


# ── 1. ElTabs / ElTabPane ───────────────────────────────────────────────────
_TABS_TYPES = {"line": "Line", "card": "Card", "bordercard": "BorderCard"}


def _normalize_tabs_type(value) -> str:
    if value is None:
        return "Line"
    raw = value.value if hasattr(value, "value") else str(value)
    key = str(raw).strip().replace("-", "").replace("_", "").lower()
    if key not in _TABS_TYPES:
        raise ValueError(f"未知的标签页类型: {value}（可选: Line / Card / BorderCard）")
    return _TABS_TYPES[key]


class ElTabPane(QWidget):
    """标签页面板容器：持有标签文案与内容控件，由 :class:`ElTabs` 负责显示 / 定位。

    面板本身是普通的 ``QWidget`` 容器，内容通过 :meth:`add` 或 :meth:`set_content` 管理。
    """

    def __init__(
        self,
        label: str = "",
        name=None,
        content=None,
        *,
        disabled: bool = False,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._label = str(label or "")
        self._name = name
        self._disabled = bool(disabled)
        self._owner: "ElTabs | None" = None
        self._widgets: list[QWidget] = []
        self._layout = QVBoxLayout(self)
        self._layout.setContentsMargins(0, 0, 0, 0)
        self._layout.setSpacing(0)
        if content is not None:
            self.set_content(content)

    # -- 属性 -------------------------------------------------------------
    @property
    def label(self) -> str:
        """标签显示的文本。"""
        return self._label

    @label.setter
    def label(self, value: str) -> None:
        self._label = str(value or "")
        if self._owner is not None:
            self._owner._refresh()

    @property
    def name(self):
        """标签的唯一标识（可被 ``ElTabs.active_name`` 引用）。"""
        return self._name

    @name.setter
    def name(self, value) -> None:
        self._name = value
        if self._owner is not None:
            self._owner._refresh()

    @property
    def disabled(self) -> bool:
        """标签是否禁用（禁用后不可点击切换）。"""
        return self._disabled

    @disabled.setter
    def disabled(self, flag: bool) -> None:
        self._disabled = bool(flag)
        if self._owner is not None:
            self._owner._refresh()

    @property
    def content(self) -> QWidget | None:
        """当前内容控件（最近添加的一个）。"""
        return self._widgets[-1] if self._widgets else None

    # -- 内容管理 ---------------------------------------------------------
    def set_content(self, content) -> QWidget | None:
        """替换面板内容：接受 ``QWidget``、字符串（自动包装为 QLabel）或 ``None``。"""
        for widget in self._widgets:
            self._layout.removeWidget(widget)
            widget.setParent(None)
        self._widgets.clear()
        if content is None:
            self.updateGeometry()
            return None
        widget = _as_content_widget(content, self)
        if widget is None:
            self.updateGeometry()
            return None
        widget.setParent(self)
        self._layout.addWidget(widget)
        self._widgets.append(widget)
        self.updateGeometry()
        return widget

    def add(self, content) -> QWidget | None:
        """向面板追加内容控件（字符串自动包装为 QLabel）。"""
        widget = _as_content_widget(content, self)
        if widget is None:
            return None
        widget.setParent(self)
        self._layout.addWidget(widget)
        self._widgets.append(widget)
        self.updateGeometry()
        return widget

    def sizeHint(self) -> QSize:  # noqa: N802
        if self._widgets:
            hint = self._layout.sizeHint()
            if hint.width() > 0 or hint.height() > 0:
                return hint
        return QSize(240, 120)

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        if self._widgets:
            hint = self._layout.minimumSize()
            if hint.width() > 0 or hint.height() > 0:
                return hint
        return QSize(80, 32)


class ElTabs(ElWidget):
    """标签页（对应 ``ElTabs`` / ``el-tabs``）。

    支持三种外观：``Line``（下划线）、``Card``（卡片）、``BorderCard``（边框卡片），
    标签栏完全自绘，内容区由 :class:`ElTabPane` 子控件承载。点击标签或键盘左右键切换。

    信号：
        - ``changed(index: int)``：活动标签变化时发出，参数为新的活动下标（无活动标签时为 ``-1``）。
        - ``tab_changed(name)``：活动标签变化时发出，参数为新的活动标签 ``name``（可为 ``None``）。
        - ``tab_remove(name)``：标签被关闭时发出，参数为被移除标签的 ``name``。
        - ``tab_add(name)``：可编辑模式下新增标签时发出，参数为新标签的 ``name``。
    """

    def __init__(
        self,
        type: str = "Line",
        model_value=None,
        stretch: bool = False,
        closable: bool = False,
        editable: bool = False,
        *,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self.changed = ElSignal()
        self.tab_changed = ElSignal()
        self.tab_remove = ElSignal()
        self.tab_add = ElSignal()
        self._type = _normalize_tabs_type(type)
        self._panes: list[ElTabPane] = []
        self._active_index = -1
        self._pending_value = model_value
        self._stretch = bool(stretch)
        self._closable = bool(closable)
        self._editable = bool(editable)
        self._hover_index = -1
        self._hover_close = False
        self._hover_add = False
        self.setFocusPolicy(Qt.FocusPolicy.StrongFocus)
        self.setMouseTracking(True)
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Preferred)

    # -- 数据 -------------------------------------------------------------
    @property
    def tabs(self) -> list[ElTabPane]:
        """全部标签面板（按添加顺序返回副本）。"""
        return list(self._panes)

    @property
    def type(self) -> str:
        """标签页外观类型：``Line`` / ``Card`` / ``BorderCard``。"""
        return self._type

    @type.setter
    def type(self, value) -> None:
        canonical = _normalize_tabs_type(value)
        if canonical == self._type:
            return
        self._type = canonical
        self._refresh()

    @property
    def stretch(self) -> bool:
        """是否让标签平分整行宽度。"""
        return self._stretch

    @stretch.setter
    def stretch(self, flag: bool) -> None:
        self._stretch = bool(flag)
        self._refresh()

    @property
    def closable(self) -> bool:
        """是否为每个标签显示关闭按钮。"""
        return self._closable

    @closable.setter
    def closable(self, flag: bool) -> None:
        self._closable = bool(flag)
        self._refresh()

    @property
    def editable(self) -> bool:
        """是否在标签栏末尾显示新增按钮。"""
        return self._editable

    @editable.setter
    def editable(self, flag: bool) -> None:
        self._editable = bool(flag)
        self._refresh()

    def _generated_name(self, base: str) -> str:
        existing = {pane.name for pane in self._panes}
        candidate = base or "tab"
        if candidate not in existing:
            return candidate
        suffix = 2
        while f"{candidate}-{suffix}" in existing:
            suffix += 1
        return f"{candidate}-{suffix}"

    def add_pane(self, pane: ElTabPane) -> ElTabPane:
        """添加一个已经创建好的 :class:`ElTabPane`。"""
        if not isinstance(pane, ElTabPane):
            raise TypeError("add_pane 需要 ElTabPane 实例。")
        if pane._owner is not None and pane._owner is not self:
            pane._owner.remove_tab(pane)
        if pane.name is None:
            pane._name = self._generated_name(str(pane.label))
        pane._owner = self
        pane.setParent(self)
        self._panes.append(pane)
        if self._pending_value is not None and pane.name == self._pending_value:
            self._active_index = len(self._panes) - 1
            self._pending_value = None
        elif self._active_index < 0 and not pane.disabled:
            self._active_index = len(self._panes) - 1
        self._sync_panes()
        self._refresh()
        return pane

    def add_tab(self, label: str, name=None, content=None, *, disabled: bool = False) -> ElTabPane:
        """新建并添加一个标签页，返回对应的 :class:`ElTabPane`。"""
        pane = ElTabPane(label, name=name, content=content, disabled=disabled)
        return self.add_pane(pane)

    def _resolve_pane(self, target):
        if isinstance(target, ElTabPane):
            return target if target in self._panes else None
        if isinstance(target, int):
            if 0 <= target < len(self._panes):
                return self._panes[target]
            return None
        for pane in self._panes:
            if pane.name == target:
                return pane
        return None

    def remove_tab(self, target) -> bool:
        """移除标签（可传面板、下标或 ``name``）；返回是否移除成功。"""
        pane = self._resolve_pane(target)
        if pane is None:
            return False
        old_index = self._panes.index(pane)
        was_active = old_index == self._active_index
        self._panes.remove(pane)
        name = pane.name
        pane._owner = None
        pane.setParent(None)
        pane.hide()
        if was_active:
            if self._panes:
                new_index = min(old_index, len(self._panes) - 1)
            else:
                new_index = -1
            self._active_index = new_index
            self._sync_panes()
        elif self._active_index > old_index:
            self._active_index -= 1
        self.tab_remove.emit(name)
        if was_active:
            self._refresh()
            self.changed.emit(self._active_index)
            self.tab_changed.emit(self.active_name)
        else:
            self._refresh()
        return True

    def _pane_at(self, index: int) -> ElTabPane | None:
        if 0 <= index < len(self._panes):
            return self._panes[index]
        return None

    @property
    def active_index(self) -> int:
        """当前活动标签下标（无活动标签时为 ``-1``）。"""
        return self._active_index

    @active_index.setter
    def active_index(self, value: int) -> None:
        self._activate_index(int(value), emit=False)

    @property
    def active_name(self):
        """当前活动标签的 ``name``（无活动标签时为 ``None``）。"""
        pane = self._pane_at(self._active_index)
        return pane.name if pane is not None else None

    @active_name.setter
    def active_name(self, value) -> None:
        self._activate_name(value, emit=False)

    @property
    def value(self):
        """``model_value`` 对应值（与 ``active_name`` 等价）。"""
        return self.active_name

    @value.setter
    def value(self, val) -> None:
        self._activate_name(val, emit=False)

    @property
    def model_value(self):
        """``active_name`` 的别名。"""
        return self.active_name

    @model_value.setter
    def model_value(self, val) -> None:
        self._activate_name(val, emit=False)

    def _activate_name(self, name, *, emit: bool) -> None:
        if name is None:
            return
        for index, pane in enumerate(self._panes):
            if pane.name == name:
                self._activate_index(index, emit=emit)
                return

    def _activate_index(self, index: int, *, emit: bool) -> None:
        if index == self._active_index:
            return
        pane = self._pane_at(index)
        if pane is None or pane.disabled:
            return
        self._active_index = index
        self._sync_panes()
        self._refresh()
        if emit:
            self.changed.emit(self._active_index)
            self.tab_changed.emit(self.active_name)

    def _next_enabled_index(self, start: int, step: int) -> int:
        count = len(self._panes)
        for offset in range(1, count + 1):
            index = (start + step * offset) % count
            if not self._panes[index].disabled:
                return index
        return -1

    # -- 度量 / 布局 ------------------------------------------------------
    def _header_height(self) -> float:
        return float(self.token(f"ElTabsItemHeight{self.size_variant}"))

    def _item_font(self, active: bool):
        return self.make_font(f"ElTabsFontSize{self.size_variant}", 600 if active else 400)

    def _item_padding(self):
        return self.token(f"ElTabsItemPadding{self.size_variant}")

    def _close_size(self) -> float:
        return float(self.token(f"ElTabsFontSize{self.size_variant}"))

    def _close_gap(self) -> float:
        return float(self.token("ElSpacingXs"))

    def _layout_tabs(self):
        """返回 ([(pane, rect)], add_rect 或 None)。"""
        count = len(self._panes)
        if count == 0:
            return [], (QRectF(0.0, 0.0, self._header_height(), self._header_height()) if self._editable else None)
        header_h = self._header_height()
        pad = self._item_padding()
        close_extra = (self._close_size() + self._close_gap()) if self._closable else 0.0
        metrics_normal = QFontMetricsF(self._item_font(False))
        metrics_active = QFontMetricsF(self._item_font(True))
        natural: list[float] = []
        for pane in self._panes:
            text_w = max(
                metrics_normal.horizontalAdvance(pane.label),
                metrics_active.horizontalAdvance(pane.label),
            )
            natural.append(text_w + pad[0] + pad[2] + close_extra)
        gap = float(self.token("ElTabsGap")[0]) if self._type == "Line" else 0.0
        add_w = header_h if self._editable else 0.0
        total_w = float(self.width()) if self.width() > 0 else 0.0
        if self._stretch and total_w > 0:
            reserved = gap * (count - 1) + (add_w + gap if self._editable else 0.0)
            available = max(0.0, total_w - reserved)
            widths = [available / count] * count
        else:
            widths = natural
        rects: list[tuple[ElTabPane, QRectF]] = []
        x = 0.0
        for pane, width in zip(self._panes, widths):
            rects.append((pane, QRectF(x, 0.0, max(0.0, width), header_h)))
            x += width + gap
        add_rect = QRectF(x, 0.0, add_w, header_h) if self._editable else None
        return rects, add_rect

    def _close_rect(self, tab_rect: QRectF) -> QRectF:
        pad = self._item_padding()
        size = self._close_size()
        return QRectF(
            tab_rect.right() - pad[2] - size,
            tab_rect.center().y() - size / 2.0,
            size,
            size,
        )

    def _tab_text_rect(self, tab_rect: QRectF) -> QRectF:
        pad = self._item_padding()
        extra = (self._close_size() + self._close_gap()) if self._closable else 0.0
        return QRectF(
            tab_rect.left() + pad[0],
            tab_rect.top(),
            max(0.0, tab_rect.width() - pad[0] - pad[2] - extra),
            tab_rect.height(),
        )

    def _content_inset(self) -> tuple[float, float, float, float]:
        pad = self.token("ElTabsContentPadding")
        bw = float(self.token("ElTabsBorderWidth")[0]) if self._type == "BorderCard" else 0.0
        return pad[0] + bw, pad[1], pad[2] + bw, pad[3] + bw

    def _sync_panes(self) -> None:
        left, top_pad, right, bottom = self._content_inset()
        header_h = self._header_height()
        width = max(0.0, float(self.width()) - left - right)
        height = max(0.0, float(self.height()) - header_h - top_pad - bottom)
        for index, pane in enumerate(self._panes):
            pane.setGeometry(
                int(round(left)),
                int(round(header_h + top_pad)),
                int(round(width)),
                int(round(height)),
            )
            pane.setVisible(index == self._active_index)

    def resizeEvent(self, event) -> None:  # noqa: N802
        super().resizeEvent(event)
        self._sync_panes()

    def sizeHint(self) -> QSize:  # noqa: N802
        header_h = self._header_height()
        rects, add_rect = self._layout_tabs()
        pad = self.token("ElTabsContentPadding")
        bw = float(self.token("ElTabsBorderWidth")[0]) if self._type == "BorderCard" else 0.0
        bar_w = 0.0
        if rects:
            bar_w = rects[-1][1].right()
        elif add_rect is not None:
            bar_w = add_rect.right()
        if add_rect is not None and rects:
            bar_w = add_rect.right()
        active = self._pane_at(self._active_index)
        content_w = 0.0
        content_h = 0.0
        if active is not None:
            hint = active.sizeHint()
            content_w = float(hint.width())
            content_h = float(hint.height())
        width = max(bar_w, content_w) + pad[0] + pad[2] + bw * 2.0
        if width <= 0.0:
            width = header_h * 4.0
        height = header_h + content_h + pad[1] + pad[3] + bw * 2.0
        return QSize(max(1, int(round(width))), max(1, int(round(height))))

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        header_h = self._header_height()
        return QSize(int(round(header_h * 2.0)), int(round(header_h)))

    # -- 交互 -------------------------------------------------------------
    def _hit_test(self, pos: QPointF) -> tuple[str | None, int]:
        rects, add_rect = self._layout_tabs()
        if self._closable:
            for index, (pane, rect) in enumerate(rects):
                if not pane.disabled and self._close_rect(rect).contains(pos):
                    return "close", index
        for index, (pane, rect) in enumerate(rects):
            if rect.contains(pos):
                return "tab", index
        if add_rect is not None and add_rect.contains(pos):
            return "add", -1
        return None, -1

    def mousePressEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            self.setFocus(Qt.FocusReason.MouseFocusReason)
            event.accept()
            return
        super().mousePressEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton and self.isEnabled():
            kind, index = self._hit_test(event.position())
            if kind == "close":
                self.remove_tab(index)
            elif kind == "tab":
                self._activate_index(index, emit=True)
            elif kind == "add":
                self._add_new_tab()
            event.accept()
            return
        super().mouseReleaseEvent(event)

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        kind, index = self._hit_test(event.position())
        hover_index = index if kind in ("tab", "close") else -1
        hover_close = kind == "close"
        hover_add = kind == "add"
        if (
            hover_index != self._hover_index
            or hover_close != self._hover_close
            or hover_add != self._hover_add
        ):
            self._hover_index = hover_index
            self._hover_close = hover_close
            self._hover_add = hover_add
            self.update()
        if kind in ("tab", "close", "add"):
            pane = self._pane_at(index) if kind in ("tab", "close") else None
            interactive = kind == "add" or (pane is not None and not pane.disabled)
            self.setCursor(Qt.CursorShape.PointingHandCursor if interactive else Qt.CursorShape.ArrowCursor)
        else:
            self.setCursor(Qt.CursorShape.ArrowCursor)
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_index != -1 or self._hover_close or self._hover_add:
            self._hover_index = -1
            self._hover_close = False
            self._hover_add = False
            self.update()
        self.setCursor(Qt.CursorShape.ArrowCursor)
        super().leaveEvent(event)

    def keyPressEvent(self, event) -> None:  # noqa: N802
        key = event.key()
        if key in (Qt.Key.Key_Left, Qt.Key.Key_Up):
            if self._panes:
                if self._active_index < 0:
                    target = self._next_enabled_index(-1, 1)
                else:
                    target = self._next_enabled_index(self._active_index, -1)
                self._activate_index(target, emit=True)
            event.accept()
            return
        if key in (Qt.Key.Key_Right, Qt.Key.Key_Down):
            if self._panes:
                if self._active_index < 0:
                    target = self._next_enabled_index(-1, 1)
                else:
                    target = self._next_enabled_index(self._active_index, 1)
                self._activate_index(target, emit=True)
            event.accept()
            return
        if key == Qt.Key.Key_Home and self._panes:
            target = self._next_enabled_index(-1, 1)
            self._activate_index(target, emit=True)
            event.accept()
            return
        if key == Qt.Key.Key_End and self._panes:
            for index in range(len(self._panes) - 1, -1, -1):
                if not self._panes[index].disabled:
                    self._activate_index(index, emit=True)
                    break
            event.accept()
            return
        super().keyPressEvent(event)

    def _add_new_tab(self) -> None:
        label = self.locale().text("el.tabs.newTab", "新标签")
        name = self._generated_name("new-tab")
        pane = self.add_tab(label, name=name)
        self.tab_add.emit(pane.name)
        self._activate_index(len(self._panes) - 1, emit=True)

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        width = float(self.width())
        height = float(self.height())
        header_h = self._header_height()
        rects, add_rect = self._layout_tabs()
        border_w = float(self.token("ElTabsBorderWidth")[0])
        radius = float(self.token("ElTabsRadius"))
        line_color = self.color("BorderLight")
        active_index = self._active_index

        if self._type == "BorderCard":
            paint_box(
                painter,
                QRectF(0.0, 0.0, width, height),
                bg=self.color("BgBase"),
                border=line_color,
                border_width=border_w,
                radius=radius,
            )
            header_rect = QRectF(border_w, border_w, max(0.0, width - 2.0 * border_w), max(0.0, header_h - border_w))
            painter.fillPath(
                _top_rounded_path(header_rect, max(0.0, radius - border_w)),
                to_qcolor(self.color("FillLight")),
            )
            line_y = header_h - border_w / 2.0
            painter.setPen(QPen(to_qcolor(line_color), border_w))
            painter.drawLine(QPointF(border_w, line_y), QPointF(width - border_w, line_y))
        elif self._type == "Card":
            line_y = header_h - border_w / 2.0
            painter.setPen(QPen(to_qcolor(line_color), border_w))
            painter.drawLine(QPointF(0.0, line_y), QPointF(width, line_y))
        else:
            line_y = header_h - border_w / 2.0
            painter.setPen(QPen(to_qcolor(line_color), border_w))
            painter.drawLine(QPointF(0.0, line_y), QPointF(width, line_y))

        # 背景层：Card 非活动标签 / BorderCard 活动标签
        for index, (pane, rect) in enumerate(rects):
            active = index == active_index
            if self._type == "Card":
                if active:
                    paint_box(
                        painter,
                        rect,
                        bg=self.color("BgBase"),
                        border=line_color,
                        border_width=border_w,
                        radius=radius,
                    )
                    cover = QRectF(
                        rect.left() + border_w,
                        header_h - border_w,
                        max(0.0, rect.width() - 2.0 * border_w),
                        border_w,
                    )
                    painter.fillRect(cover, to_qcolor(self.color("BgBase")))
                else:
                    paint_box(
                        painter,
                        rect,
                        bg=self.color("FillLight"),
                        border=line_color,
                        border_width=border_w,
                        radius=radius,
                    )
            elif self._type == "BorderCard":
                if active:
                    tab_rect = QRectF(rect.left(), border_w, rect.width(), max(0.0, header_h - border_w))
                    painter.fillPath(
                        _top_rounded_path(tab_rect, max(0.0, radius - border_w)),
                        to_qcolor(self.color("BgBase")),
                    )

        # 文字 / 关闭按钮 / 指示器
        bar_w = float(self.token("ElTabsBarWidth"))
        for index, (pane, rect) in enumerate(rects):
            active = index == active_index
            hovered = index == self._hover_index
            if pane.disabled:
                fg = self.color("TextDisabled")
            elif active or hovered:
                fg = self.color("Primary")
            else:
                fg = self.color("TextRegular")
            draw_text(
                painter,
                self._tab_text_rect(rect),
                pane.label,
                self._item_font(active),
                fg,
                align=Qt.AlignmentFlag.AlignCenter,
                elide=True,
            )
            if self._closable:
                close_rect = self._close_rect(rect)
                if pane.disabled:
                    close_color = self.color("TextDisabled")
                elif hovered and self._hover_close:
                    close_color = self.color("Primary")
                else:
                    close_color = self.color("TextSecondary")
                ElIcons.paint(painter, close_rect, "close", close_color)
            if self._type == "Line" and active:
                bar_rect = QRectF(rect.left(), header_h - bar_w, rect.width(), bar_w)
                painter.fillPath(
                    rounded_path(bar_rect, bar_w / 2.0),
                    to_qcolor(self.color("Primary")),
                )
            elif self._type == "BorderCard" and index < len(rects) - 1:
                sep_x = rect.right()
                painter.setPen(QPen(to_qcolor(line_color), border_w))
                painter.drawLine(
                    QPointF(sep_x, border_w),
                    QPointF(sep_x, header_h),
                )

        if self._editable and add_rect is not None:
            # 空列表时 add_rect 可能为默认宽度；有效时按 header 高度绘制
            icon_size = self._close_size()
            color = self.color("Primary" if self._hover_add else "TextRegular")
            icon_rect = QRectF(
                add_rect.center().x() - icon_size / 2.0,
                add_rect.center().y() - icon_size / 2.0,
                icon_size,
                icon_size,
            )
            ElIcons.paint(painter, icon_rect, "plus", color)


# ── 2. ElBreadcrumb / ElBreadcrumbItem ─────────────────────────────────────
class ElBreadcrumbItem:
    """面包屑条目数据对象（``text`` 为显示文本，``to`` 为目标路由 / 地址）。"""

    def __init__(self, text: str = "", to=None) -> None:
        self.text = str(text or "")
        self.to = to

    def __repr__(self) -> str:
        return f"ElBreadcrumbItem({self.text!r}, to={self.to!r})"


class ElBreadcrumb(ElWidget):
    """面包屑（对应 ``ElBreadcrumb`` / ``el-breadcrumb``）。

    分隔符支持文本或图标；除最后一项外均可点击，悬停高亮为主色，点击发出 ``item_clicked``。

    信号：
        - ``item_clicked(index: int, item: ElBreadcrumbItem)``：点击非最后一项时发出。
    """

    def __init__(self, separator: str = "/", separator_icon: str | None = None, *, parent=None) -> None:
        super().__init__(parent)
        self.item_clicked = ElSignal()
        self._separator = str(separator if separator is not None else "/")
        self._separator_icon = separator_icon
        self._items: list[ElBreadcrumbItem] = []
        self._hover_index = -1
        self.setMouseTracking(True)
        self.setSizePolicy(QSizePolicy.Policy.Preferred, QSizePolicy.Policy.Fixed)

    # -- 属性 -------------------------------------------------------------
    @property
    def separator(self) -> str:
        """文本分隔符（``separator_icon`` 为空时生效）。"""
        return self._separator

    @separator.setter
    def separator(self, value: str) -> None:
        self._separator = str(value if value is not None else "")
        self._refresh()

    @property
    def separator_icon(self) -> str | None:
        """图标分隔符名称（``ElIcons`` 名称，设置后优先于文本分隔符）。"""
        return self._separator_icon

    @separator_icon.setter
    def separator_icon(self, value: str | None) -> None:
        self._separator_icon = value
        self._refresh()

    @property
    def items(self) -> list[ElBreadcrumbItem]:
        """全部面包屑条目（副本）。"""
        return list(self._items)

    def add_item(self, text: str, to=None) -> ElBreadcrumbItem:
        """追加条目并返回 :class:`ElBreadcrumbItem`。"""
        return self.add(ElBreadcrumbItem(text, to))

    def add(self, item) -> ElBreadcrumbItem:
        """追加一个 :class:`ElBreadcrumbItem`（或把字符串作为文本）。"""
        if not isinstance(item, ElBreadcrumbItem):
            item = ElBreadcrumbItem(str(item))
        self._items.append(item)
        self._refresh()
        return item

    # -- 度量 / 布局 ------------------------------------------------------
    def _metrics(self):
        font = self.make_font("ElBreadcrumbFontSize", 400)
        metrics = QFontMetricsF(font)
        pad = self.token("ElBreadcrumbItemPadding")
        sep_margin = self.token("ElBreadcrumbSeparatorMargin")
        return font, metrics, pad, sep_margin

    def _separator_extent(self, metrics) -> float:
        _font, _metrics, _pad, sep_margin = self._metrics()
        if self._separator_icon:
            content = float(self.token("ElBreadcrumbFontSize"))
        else:
            content = metrics.horizontalAdvance(self._separator)
        return sep_margin[0] + content + sep_margin[2]

    def _layout_items(self):
        font, metrics, pad, sep_margin = self._metrics()
        item_h = metrics.height() + pad[1] + pad[3]
        total_h = float(self.height()) if self.height() > 0 else item_h
        y = max(0.0, (total_h - item_h) / 2.0)
        entries = []
        x = 0.0
        count = len(self._items)
        for index, item in enumerate(self._items):
            text_w = metrics.horizontalAdvance(item.text)
            width = text_w + pad[0] + pad[2]
            rect = QRectF(x, y, width, item_h)
            sep_rect = None
            if index < count - 1:
                sep_rect = QRectF(rect.right(), y, self._separator_extent(metrics), item_h)
            entries.append((item, rect, sep_rect))
            x = sep_rect.right() if sep_rect is not None else rect.right()
        return entries, font, metrics, pad, sep_margin

    def sizeHint(self) -> QSize:  # noqa: N802
        entries, _font, metrics, pad, _sep_margin = self._layout_items()
        width = entries[-1][2].right() if entries and entries[-1][2] is not None else (entries[-1][1].right() if entries else 0.0)
        height = metrics.height() + pad[1] + pad[3]
        return QSize(max(1, int(round(width)) + 1), max(1, int(round(height)) + 1))

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        return QSize(0, self.sizeHint().height())

    # -- 交互 -------------------------------------------------------------
    def _index_at(self, pos: QPointF) -> int:
        entries, _font, _metrics, _pad, _sep_margin = self._layout_items()
        for index, (_item, rect, _sep_rect) in enumerate(entries):
            if rect.contains(pos):
                return index
        return -1

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        index = self._index_at(event.position())
        clickable = 0 <= index < len(self._items) - 1
        hover = index if clickable else -1
        if hover != self._hover_index:
            self._hover_index = hover
            self.update()
        self.setCursor(Qt.CursorShape.PointingHandCursor if clickable else Qt.CursorShape.ArrowCursor)
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_index != -1:
            self._hover_index = -1
            self.update()
        self.setCursor(Qt.CursorShape.ArrowCursor)
        super().leaveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton and self.isEnabled():
            index = self._index_at(event.position())
            if 0 <= index < len(self._items) - 1:
                self.item_clicked.emit(index, self._items[index])
                event.accept()
                return
        super().mouseReleaseEvent(event)

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        entries, font, metrics, pad, sep_margin = self._layout_items()
        count = len(entries)
        for index, (item, rect, sep_rect) in enumerate(entries):
            is_last = index == count - 1
            hovered = index == self._hover_index and not is_last
            if is_last:
                fg = self.color("TextRegular")
            elif hovered:
                fg = self.color("Primary")
            else:
                fg = self.color("TextRegular")
            text_rect = QRectF(rect.left() + pad[0], rect.top(), max(0.0, rect.width() - pad[0] - pad[2]), rect.height())
            draw_text(
                painter,
                text_rect,
                item.text,
                font,
                fg,
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
            if sep_rect is None:
                continue
            if self._separator_icon:
                size = float(self.token("ElBreadcrumbFontSize"))
                icon_rect = QRectF(
                    sep_rect.left() + sep_margin[0],
                    sep_rect.center().y() - size / 2.0,
                    size,
                    size,
                )
                ElIcons.paint(painter, icon_rect, self._separator_icon, self.color("TextPlaceholder"))
            else:
                content_w = metrics.horizontalAdvance(self._separator)
                sep_text_rect = QRectF(
                    sep_rect.left() + sep_margin[0],
                    sep_rect.top(),
                    content_w,
                    sep_rect.height(),
                )
                draw_text(
                    painter,
                    sep_text_rect,
                    self._separator,
                    font,
                    self.color("TextPlaceholder"),
                    align=Qt.AlignmentFlag.AlignCenter,
                )


# ── 3. ElSteps / ElStep ────────────────────────────────────────────────────
_STEP_STATUS = {"wait": "Wait", "process": "Process", "finish": "Finish", "error": "Error", "success": "Success"}


def _normalize_step_status(value) -> str | None:
    if value is None:
        return None
    raw = value.value if hasattr(value, "value") else str(value)
    key = str(raw).strip().lower()
    if key not in _STEP_STATUS:
        raise ValueError(f"未知的步骤状态: {value}（可选: Wait / Process / Finish / Error / Success）")
    return _STEP_STATUS[key]


class ElStep:
    """步骤条条目数据（``title`` / ``description`` / ``icon`` / ``status``）。"""

    def __init__(self, title: str = "", description: str = "", icon: str | None = None, status=None) -> None:
        self.title = str(title or "")
        self.description = str(description or "")
        self.icon = icon
        self.status = _normalize_step_status(status)

    def __repr__(self) -> str:
        return f"ElStep({self.title!r}, status={self.status!r})"


class ElSteps(ElWidget):
    """步骤条（对应 ``ElSteps`` / ``el-steps``）。

    支持横向 / 纵向、居中标题、简单模式；节点按状态绘制对勾 / 图标 / 序号。
    """

    def __init__(
        self,
        active: int = 0,
        direction: ElDirection | str = "Horizontal",
        process_status: str = "Process",
        finish_status: str = "Finish",
        align_center: bool = False,
        simple: bool = False,
        *,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._steps: list[ElStep] = []
        self._active = int(active)
        self._direction = coerce_enum(direction, ElDirection, ElDirection.HORIZONTAL)
        self._process_status = _normalize_step_status(process_status) or "Process"
        self._finish_status = _normalize_step_status(finish_status) or "Finish"
        self._align_center = bool(align_center)
        self._simple = bool(simple)
        self._update_policy()

    # -- 属性 -------------------------------------------------------------
    @property
    def active(self) -> int:
        """当前进行中的步骤下标。"""
        return self._active

    @active.setter
    def active(self, value: int) -> None:
        self._active = int(value)
        self._refresh()

    @property
    def direction(self) -> ElDirection:
        """排列方向：``ElDirection.HORIZONTAL`` / ``VERTICAL``。"""
        return self._direction

    @direction.setter
    def direction(self, value) -> None:
        self._direction = coerce_enum(value, ElDirection, ElDirection.HORIZONTAL)
        self._update_policy()
        self._refresh()

    @property
    def process_status(self) -> str:
        """当前步骤状态（``Process`` 或 ``Wait``）。"""
        return self._process_status

    @process_status.setter
    def process_status(self, value) -> None:
        self._process_status = _normalize_step_status(value) or "Process"
        self._refresh()

    @property
    def finish_status(self) -> str:
        """已完成步骤状态（``Finish`` 或 ``Wait``）。"""
        return self._finish_status

    @finish_status.setter
    def finish_status(self, value) -> None:
        self._finish_status = _normalize_step_status(value) or "Finish"
        self._refresh()

    @property
    def align_center(self) -> bool:
        """横向模式下是否将标题 / 描述居中放在节点下方。"""
        return self._align_center

    @align_center.setter
    def align_center(self, flag: bool) -> None:
        self._align_center = bool(flag)
        self._refresh()

    @property
    def simple(self) -> bool:
        """是否使用紧凑的简单模式。"""
        return self._simple

    @simple.setter
    def simple(self, flag: bool) -> None:
        self._simple = bool(flag)
        self._update_policy()
        self._refresh()

    @property
    def steps(self) -> list[ElStep]:
        """全部步骤条目（副本）。"""
        return list(self._steps)

    def add_step(self, title: str, description: str = "", icon: str | None = None, status=None) -> ElStep:
        """追加一个步骤并返回 :class:`ElStep`。"""
        return self.add(ElStep(title, description, icon, status))

    def add(self, step) -> ElStep:
        """追加一个 :class:`ElStep`（也接受 dict）。"""
        if isinstance(step, dict):
            step = ElStep(**step)
        if not isinstance(step, ElStep):
            step = ElStep(str(step))
        self._steps.append(step)
        self._refresh()
        return step

    def _update_policy(self) -> None:
        if self._simple or self._direction == ElDirection.HORIZONTAL:
            self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Fixed)
        else:
            self.setSizePolicy(QSizePolicy.Policy.Preferred, QSizePolicy.Policy.Fixed)

    # -- 状态 / 调色板 ----------------------------------------------------
    def _resolve_status(self, index: int, step: ElStep) -> str:
        if step.status is not None:
            return step.status
        if index < self._active:
            return self._finish_status
        if index == self._active:
            return self._process_status
        return "Wait"

    def _palette(self, status: str) -> dict:
        if status == "Finish":
            return {
                "bg": self.color("PrimaryLight9"),
                "border": self.color("Primary"),
                "fg": self.color("Primary"),
                "title": self.color("TextPrimary"),
                "desc": self.color("TextSecondary"),
                "line": self.color("Primary"),
                "weight": 500,
                "icon": "check",
            }
        if status == "Success":
            return {
                "bg": self.color("SuccessLight9"),
                "border": self.color("Success"),
                "fg": self.color("Success"),
                "title": self.color("TextPrimary"),
                "desc": self.color("TextSecondary"),
                "line": self.color("Success"),
                "weight": 500,
                "icon": "check",
            }
        if status == "Process":
            return {
                "bg": self.color("Primary"),
                "border": self.color("Primary"),
                "fg": self.color("White"),
                "title": self.color("TextPrimary"),
                "desc": self.color("TextSecondary"),
                "line": self.color("BorderLight"),
                "weight": 600,
                "icon": None,
            }
        if status == "Error":
            return {
                "bg": self.color("Danger"),
                "border": self.color("Danger"),
                "fg": self.color("White"),
                "title": self.color("Danger"),
                "desc": self.color("TextSecondary"),
                "line": self.color("Danger"),
                "weight": 500,
                "icon": "close",
            }
        return {
            "bg": self.color("FillLight"),
            "border": self.color("Border"),
            "fg": self.color("TextSecondary"),
            "title": self.color("TextSecondary"),
            "desc": self.color("TextPlaceholder"),
            "line": self.color("BorderLight"),
            "weight": 400,
            "icon": None,
        }

    def _title_font(self, weight: int):
        return self.make_font("ElStepsTitleFontSize", weight)

    def _desc_font(self):
        return self.make_font("ElStepsDescFontSize", 400)

    def _paint_node(self, painter: QPainter, circle_rect: QRectF, index: int, step: ElStep, pal: dict, status: str) -> None:
        side = circle_rect.width()
        line_w = float(self.token("ElStepsLineWidth"))
        paint_box(
            painter,
            circle_rect,
            bg=pal["bg"],
            border=pal["border"],
            border_width=line_w,
            radius=side / 2.0,
        )
        icon_name = step.icon or pal["icon"]
        if status == "Finish" and step.icon is None:
            icon_name = "check"
        if icon_name:
            icon_size = side * 0.55
            icon_rect = QRectF(
                circle_rect.center().x() - icon_size / 2.0,
                circle_rect.center().y() - icon_size / 2.0,
                icon_size,
                icon_size,
            )
            ElIcons.paint(painter, icon_rect, icon_name, pal["fg"])
        else:
            draw_text(
                painter,
                circle_rect,
                str(index + 1),
                self.make_font("ElStepsIconFontSize", 600),
                pal["fg"],
                align=Qt.AlignmentFlag.AlignCenter,
            )

    # -- 尺寸 -------------------------------------------------------------
    def _step_text_widths(self, step: ElStep, pal: dict, desc_metrics) -> tuple[float, float]:
        title_metrics = QFontMetricsF(self._title_font(pal["weight"]))
        title_w = title_metrics.horizontalAdvance(step.title)
        desc_w = desc_metrics.horizontalAdvance(step.description) if step.description else 0.0
        return title_w, desc_w

    def sizeHint(self) -> QSize:  # noqa: N802
        count = len(self._steps)
        if count == 0:
            height = float(self.token("ElControlHeightDefault"))
            return QSize(int(round(height * 4.0)), int(round(height)))
        if self._simple:
            pad = float(self.token("ElSpacingMd"))
            gap = float(self.token("ElStepsGap")[2])
            icon_size = float(self.token("ElStepsIconFontSize"))
            width = pad * 2.0
            for index, step in enumerate(self._steps):
                status = self._resolve_status(index, step)
                pal = self._palette(status)
                weight = 600 if status == "Process" else (500 if status in ("Finish", "Success") else 400)
                metrics = QFontMetricsF(self._title_font(weight))
                width += metrics.horizontalAdvance(step.title)
                if index < count - 1:
                    width += gap * 2.0 + icon_size
            height = max(float(self.token("ElControlHeightDefault")), QFontMetricsF(self._title_font(400)).height() + float(self.token("ElSpacingSm")) * 2.0)
            return QSize(max(1, int(round(width))), max(1, int(round(height))))
        circle = float(self.token("ElStepsIconSize"))
        gap_circle = float(self.token("ElStepsCircleGap")[2])
        gap_line = float(self.token("ElStepsGap")[2])
        title_gap = float(self.token("ElStepsTitleGap")[1])
        desc_gap = float(self.token("ElStepsDescGap")[1])
        vgap = float(self.token("ElStepsVerticalGap")[3])
        desc_metrics = QFontMetricsF(self._desc_font())
        desc_h = desc_metrics.height()
        if self._direction == ElDirection.VERTICAL:
            total_w = 0.0
            total_h = 0.0
            for index, step in enumerate(self._steps):
                status = self._resolve_status(index, step)
                pal = self._palette(status)
                title_metrics = QFontMetricsF(self._title_font(pal["weight"]))
                title_w, desc_w = self._step_text_widths(step, pal, desc_metrics)
                total_w = max(total_w, circle + gap_circle + max(title_w, desc_w))
                title_h = title_metrics.height()
                offset = max(0.0, (circle - title_h) / 2.0)
                row_h = max(circle, offset + title_h + (desc_gap + desc_h if step.description else 0.0))
                total_h += row_h + (vgap if index < count - 1 else 0.0)
            return QSize(max(1, int(round(total_w))), max(1, int(round(total_h))))
        max_col_w = 0.0
        max_h = 0.0
        for index, step in enumerate(self._steps):
            status = self._resolve_status(index, step)
            pal = self._palette(status)
            title_metrics = QFontMetricsF(self._title_font(pal["weight"]))
            title_w, desc_w = self._step_text_widths(step, pal, desc_metrics)
            title_h = title_metrics.height()
            if self._align_center:
                col_w = max(circle, max(title_w, desc_w)) + gap_line * 2.0
                row_h = circle + title_gap + title_h + (desc_gap + desc_h if step.description else 0.0)
            else:
                col_w = circle + gap_circle + max(title_w, desc_w) + gap_line
                row_h = max(circle, title_h + (desc_gap + desc_h if step.description else 0.0))
            max_col_w = max(max_col_w, col_w)
            max_h = max(max_h, row_h)
        total_w = max_col_w * count
        return QSize(max(1, int(round(total_w))), max(1, int(round(max_h))))

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        return self.sizeHint()

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        if not self._steps:
            return
        if self._simple:
            self._paint_simple(painter)
        elif self._direction == ElDirection.VERTICAL:
            self._paint_vertical(painter)
        else:
            self._paint_horizontal(painter)

    def _paint_simple(self, painter: QPainter) -> None:
        count = len(self._steps)
        rect = QRectF(self.rect())
        pad = float(self.token("ElSpacingMd"))
        gap = float(self.token("ElStepsGap")[2])
        height = max(float(self.token("ElControlHeightDefault")), float(rect.height()))
        box = QRectF(rect.left(), rect.top() + max(0.0, (rect.height() - height) / 2.0), rect.width(), height)
        paint_box(
            painter,
            box,
            bg=self.color("FillLight"),
            border=None,
            border_width=0.0,
            radius=float(self.token("ElCornerRadiusBase")),
        )
        icon_size = float(self.token("ElStepsIconFontSize"))
        x = box.left() + pad
        for index, step in enumerate(self._steps):
            status = self._resolve_status(index, step)
            pal = self._palette(status)
            weight = 600 if status == "Process" else (500 if status in ("Finish", "Success") else 400)
            font = self._title_font(weight)
            width = QFontMetricsF(font).horizontalAdvance(step.title)
            color = self.color("Primary") if status == "Process" else pal["title"]
            draw_text(
                painter,
                QRectF(x, box.top(), width, box.height()),
                step.title,
                font,
                color,
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            )
            x += width
            if index < count - 1:
                icon_rect = QRectF(x + gap, box.center().y() - icon_size / 2.0, icon_size, icon_size)
                ElIcons.paint(painter, icon_rect, "arrow-right", self.color("TextPlaceholder"))
                x += gap + icon_size + gap

    def _paint_horizontal(self, painter: QPainter) -> None:
        count = len(self._steps)
        rect = QRectF(self.rect())
        col_w = rect.width() / count
        circle = float(self.token("ElStepsIconSize"))
        gap_circle = float(self.token("ElStepsCircleGap")[2])
        gap_line = float(self.token("ElStepsGap")[2])
        title_gap = float(self.token("ElStepsTitleGap")[1])
        desc_gap = float(self.token("ElStepsDescGap")[1])
        line_w = float(self.token("ElStepsLineWidth"))
        desc_font = self._desc_font()
        desc_h = QFontMetricsF(desc_font).height()
        for index, step in enumerate(self._steps):
            status = self._resolve_status(index, step)
            pal = self._palette(status)
            title_font = self._title_font(pal["weight"])
            title_h = QFontMetricsF(title_font).height()
            col_left = rect.left() + index * col_w
            if self._align_center:
                circle_rect = QRectF(col_left + (col_w - circle) / 2.0, rect.top(), circle, circle)
                title_y = circle_rect.bottom() + title_gap
                text_x = col_left + gap_line
                text_w = max(0.0, col_w - gap_line * 2.0)
                text_align = Qt.AlignmentFlag.AlignHCenter | Qt.AlignmentFlag.AlignVCenter
            else:
                circle_rect = QRectF(col_left, rect.top(), circle, circle)
                title_y = rect.top() + max(0.0, (circle - title_h) / 2.0)
                text_x = col_left + circle + gap_circle
                text_w = max(0.0, col_w - circle - gap_circle - gap_line)
                text_align = Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter
            self._paint_node(painter, circle_rect, index, step, pal, status)
            draw_text(
                painter,
                QRectF(text_x, title_y, text_w, title_h),
                step.title,
                title_font,
                pal["title"],
                align=text_align,
                elide=True,
            )
            if step.description:
                desc_y = title_y + title_h + desc_gap
                draw_text(
                    painter,
                    QRectF(text_x, desc_y, text_w, desc_h),
                    step.description,
                    desc_font,
                    pal["desc"],
                    align=text_align,
                    elide=True,
                )
            if index < count - 1:
                x1 = circle_rect.right() + gap_line
                x2 = col_left + col_w - gap_line
                if x2 > x1:
                    pen = QPen(to_qcolor(pal["line"]), line_w)
                    painter.setPen(pen)
                    painter.drawLine(QPointF(x1, circle_rect.center().y()), QPointF(x2, circle_rect.center().y()))

    def _paint_vertical(self, painter: QPainter) -> None:
        count = len(self._steps)
        rect = QRectF(self.rect())
        circle = float(self.token("ElStepsIconSize"))
        gap_circle = float(self.token("ElStepsCircleGap")[2])
        gap_line = float(self.token("ElStepsGap")[2])
        desc_gap = float(self.token("ElStepsDescGap")[1])
        vgap = float(self.token("ElStepsVerticalGap")[3])
        line_w = float(self.token("ElStepsLineWidth"))
        desc_font = self._desc_font()
        desc_h = QFontMetricsF(desc_font).height()
        y = rect.top()
        for index, step in enumerate(self._steps):
            status = self._resolve_status(index, step)
            pal = self._palette(status)
            title_font = self._title_font(pal["weight"])
            title_h = QFontMetricsF(title_font).height()
            circle_rect = QRectF(rect.left(), y, circle, circle)
            title_y = y + max(0.0, (circle - title_h) / 2.0)
            text_x = rect.left() + circle + gap_circle
            text_w = max(0.0, rect.width() - circle - gap_circle)
            self._paint_node(painter, circle_rect, index, step, pal, status)
            draw_text(
                painter,
                QRectF(text_x, title_y, text_w, title_h),
                step.title,
                title_font,
                pal["title"],
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
            bottom = max(circle_rect.bottom(), title_y + title_h)
            if step.description:
                desc_y = title_y + title_h + desc_gap
                draw_text(
                    painter,
                    QRectF(text_x, desc_y, text_w, desc_h),
                    step.description,
                    desc_font,
                    pal["desc"],
                    align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                    elide=True,
                )
                bottom = max(bottom, desc_y + desc_h)
            row_h = bottom - y
            if index < count - 1:
                next_top = y + row_h + vgap
                x = circle_rect.center().x()
                y1 = circle_rect.bottom() + gap_line
                y2 = next_top - gap_line
                if y2 > y1:
                    pen = QPen(to_qcolor(pal["line"]), line_w)
                    painter.setPen(pen)
                    painter.drawLine(QPointF(x, y1), QPointF(x, y2))
            y += row_h + vgap


# ── 4. ElMenu / ElMenuItem / ElSubMenu ─────────────────────────────────────
_MENU_MODES = {"vertical": "Vertical", "horizontal": "Horizontal"}


def _normalize_menu_mode(value) -> str:
    if value is None:
        return "Vertical"
    raw = value.value if hasattr(value, "value") else str(value)
    key = str(raw).strip().replace("-", "").replace("_", "").lower()
    if key not in _MENU_MODES:
        raise ValueError(f"未知的菜单模式: {value}（可选: Vertical / Horizontal）")
    return _MENU_MODES[key]


class _MenuSignal(ElSignal):
    """既可当作信号（``connect`` / ``emit``）又可当作方法调用的 ``ElSignal``。"""

    def __init__(self, action=None) -> None:
        super().__init__()
        self._action = action

    def __call__(self, *args, **kwargs):
        if self._action is not None:
            return self._action(*args, **kwargs)
        return None


class _MenuEntry:
    """菜单条目公共数据（``index`` / ``title`` / ``icon`` / ``disabled`` / ``level``）。"""

    is_submenu = False

    def __init__(self, menu: "ElMenu", index, title: str, icon: str | None = None, disabled: bool = False, parent=None) -> None:
        self.menu = menu
        self.index = index
        self.title = str(title or "")
        self.icon = icon
        self.disabled = bool(disabled)
        self.parent = parent
        if parent is None:
            self.level = 0
        elif isinstance(parent, ElSubMenu):
            self.level = parent.level + 1
        else:
            self.level = 0

    def __repr__(self) -> str:
        return f"{type(self).__name__}({self.index!r}, {self.title!r})"


class ElMenuItem(_MenuEntry):
    """菜单叶子项（数据对象，由父级 :class:`ElMenu` 统一命中测试与绘制）。"""

    is_submenu = False


class ElSubMenu(_MenuEntry):
    """子菜单（数据对象），可通过 :meth:`add_item` / :meth:`add_submenu` 递归添加子项。"""

    is_submenu = True

    def __init__(self, menu: "ElMenu", index, title: str, icon: str | None = None, disabled: bool = False, parent=None) -> None:
        super().__init__(menu, index, title, icon, disabled, parent)
        self._children: list[_MenuEntry] = []

    @property
    def children(self) -> list[_MenuEntry]:
        """直接子项列表（副本）。"""
        return list(self._children)

    def add_item(self, index, title: str, icon: str | None = None, disabled: bool = False) -> ElMenuItem:
        """向本子菜单追加一个叶子项。"""
        item = ElMenuItem(self.menu, index, title, icon=icon, disabled=disabled, parent=self)
        self.menu._register_entry(item)
        self._children.append(item)
        self.menu._refresh()
        return item

    def add_submenu(self, index, title: str, icon: str | None = None, disabled: bool = False) -> "ElSubMenu":
        """向本子菜单追加一个嵌套子菜单。"""
        submenu = ElSubMenu(self.menu, index, title, icon=icon, disabled=disabled, parent=self)
        self.menu._register_entry(submenu)
        self._children.append(submenu)
        self.menu._refresh()
        return submenu


class _MenuPopup(ElOverlay):
    """ElMenu 在水平 / 折叠模式下弹出的子菜单面板（多级子菜单在面板内展开）。"""

    def __init__(self, menu: "ElMenu", root: ElSubMenu) -> None:
        placement = (
            ElOverlayPlacement.BOTTOM_START
            if menu.mode == "Horizontal"
            else ElOverlayPlacement.RIGHT_START
        )
        super().__init__(
            placement=placement,
            offset=float(menu.token("ElMenuPopupMargin")[0]),
            show_arrow=False,
        )
        self._menu = menu
        self._root = root
        self._padding_token = "ElMenuPopupPadding"
        self._radius_token = "ElMenuPopupRadius"
        self._hover_index = None
        self._row_h = float(menu.token("ElControlHeightDefault"))
        self.setMouseTracking(True)

    def _rows(self) -> list[tuple[_MenuEntry, int]]:
        rows: list[tuple[_MenuEntry, int]] = []

        def walk(entries: list[_MenuEntry], depth: int) -> None:
            for entry in entries:
                rows.append((entry, depth))
                if isinstance(entry, ElSubMenu) and entry.index in self._menu._opened:
                    walk(entry._children, depth + 1)

        walk(self._root._children, 0)
        return rows

    def _content_rect(self) -> QRectF:
        pad = self._menu.token("ElMenuPopupPadding")
        return QRectF(
            pad[0],
            pad[1],
            max(0.0, float(self.width()) - pad[0] - pad[2]),
            max(0.0, float(self.height()) - pad[1] - pad[3]),
        )

    def _row_natural_width(self, entry: _MenuEntry, depth: int) -> float:
        menu = self._menu
        pad = menu.token(f"ElMenuItemPadding{menu.size_variant}")
        indent = float(menu.token("ElMenuIndent"))
        icon_size = float(menu.token("ElMenuItemIconSize"))
        icon_gap = float(menu.token("ElMenuItemIconGap")[0])
        arrow_size = float(menu.token("ElMenuItemArrowSize"))
        arrow_gap = float(menu.token("ElMenuItemArrowGap")[0])
        font = menu.make_font(f"ElMenuFontSize{menu.size_variant}", 400)
        width = pad[0] + pad[2] + depth * indent
        if entry.icon:
            width += icon_size + icon_gap
        width += QFontMetricsF(font).horizontalAdvance(entry.title)
        if entry.is_submenu:
            width += arrow_gap + arrow_size
        return width

    def body_size_hint(self) -> QSize:
        menu = self._menu
        pad = menu.token("ElMenuPopupPadding")
        min_width = float(menu.token("ElMenuPopupMinWidth"))
        rows = self._rows()
        content_width = 0.0
        for entry, depth in rows:
            content_width = max(content_width, self._row_natural_width(entry, depth))
        body_width = max(content_width, max(0.0, min_width - pad[0] - pad[2]))
        body_height = max(1, len(rows)) * self._row_h
        return QSize(int(round(body_width)), int(round(body_height)))

    def paint_body(self, painter: QPainter, content: QRectF) -> None:
        menu = self._menu
        rows = self._rows()
        radius = float(menu.token("ElMenuItemRadius"))
        enabled = menu.isEnabled()
        for position, (entry, depth) in enumerate(rows):
            rect = QRectF(content.left(), content.top() + position * self._row_h, content.width(), self._row_h)
            active = not entry.is_submenu and entry.index == menu.active_index
            hovered = enabled and entry.index == self._hover_index and not entry.disabled
            if active and enabled and not entry.disabled:
                paint_box(
                    painter,
                    rect,
                    bg=menu.color("PrimaryLight9"),
                    border=None,
                    border_width=0.0,
                    radius=radius,
                )
            elif hovered:
                paint_box(
                    painter,
                    rect,
                    bg=menu.color("FillLight"),
                    border=None,
                    border_width=0.0,
                    radius=radius,
                )
            if not enabled or entry.disabled:
                fg = menu.color("TextDisabled")
            elif active:
                fg = menu.color("Primary")
            elif hovered:
                fg = menu.color("TextPrimary")
            else:
                fg = menu.color("TextRegular")
            menu._paint_entry_content(painter, rect, entry, depth, fg, active=active)

    def _hit_entry(self, pos: QPointF) -> _MenuEntry | None:
        rows = self._rows()
        content = self._content_rect()
        for position, (entry, _depth) in enumerate(rows):
            rect = QRectF(content.left(), content.top() + position * self._row_h, content.width(), self._row_h)
            if rect.contains(pos):
                return entry
        return None

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        entry = self._hit_entry(event.position())
        hover_index = entry.index if entry is not None else None
        if hover_index != self._hover_index:
            self._hover_index = hover_index
            self.update()
        clickable = entry is not None and not entry.disabled and self._menu.isEnabled()
        self.setCursor(Qt.CursorShape.PointingHandCursor if clickable else Qt.CursorShape.ArrowCursor)
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_index is not None:
            self._hover_index = None
            self.update()
        super().leaveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            entry = self._hit_entry(event.position())
            if entry is not None and not entry.disabled and self._menu.isEnabled():
                menu = self._menu
                if entry.is_submenu:
                    if entry.index in menu._opened:
                        menu._close_by_index(entry.index)
                    else:
                        menu._open_by_index(entry.index)
                    self.update()
                else:
                    menu._select_entry(entry, emit=True)
                    self.close_overlay()
                event.accept()
                return
        super().mouseReleaseEvent(event)


class ElMenu(ElWidget):
    """导航菜单（对应 ``ElMenu`` / ``el-menu``）。

    支持垂直内联展开（完整可用）、水平模式与折叠模式（子菜单通过 ``ElOverlay`` 浮层弹出）。
    每个条目通过 ``index`` 唯一标识；叶子项点击选中并高亮主色，禁用项不可点击。

    信号 / 方法与便捷调用：
        - ``select`` 是 :class:`ElSignal` 且可直接调用：``menu.select(index)`` 以编程方式选中；
          ``menu.select.connect(fn)`` / ``menu.select.emit(index)`` 作为信号使用；发出参数为 ``index``。
        - ``open`` 同理：``menu.open(index)`` 打开子菜单；信号参数为 ``index``。
        - ``close`` 同理：``menu.close(index)`` 收起子菜单；信号参数为 ``index``；
          无参调用 ``menu.close()`` 保持 ``QWidget.close()`` 语义（关闭控件自身）。

    属性：
        - ``active_index``：当前选中叶子项的 ``index``（默认 ``None``）。
        - ``opened_menus``：已打开子菜单 ``index`` 的集合（副本）。
        - ``collapse``：垂直模式是否折叠为仅图标（宽度使用 ``ElMenuCollapsedWidth``）。
        - ``mode``：``Vertical`` / ``Horizontal``。
        - ``router`` / ``ellipsis``：保留属性（``ellipsis`` 暂不做横向溢出自动折叠）。
    """

    def __init__(
        self,
        mode: str = "Vertical",
        default_active=None,
        default_openeds=None,
        collapse: bool = False,
        router: bool = False,
        ellipsis: bool = False,
        *,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._mode = _normalize_menu_mode(mode)
        self._active_index = default_active
        self._opened: set = set()
        self._collapse = bool(collapse)
        self._router = bool(router)
        self._ellipsis = bool(ellipsis)
        self._entries: list[_MenuEntry] = []
        self._index_map: dict = {}
        self._hover_index = None
        self._popup: _MenuPopup | None = None
        self._popup_root: ElSubMenu | None = None
        self.select = _MenuSignal(self._select_by_index)
        self.open = _MenuSignal(self._open_by_index)
        self.close = _MenuSignal(self._close_dispatch)
        if default_openeds is not None:
            if isinstance(default_openeds, (str, bytes)):
                raw_opened = [default_openeds]
            else:
                raw_opened = list(default_openeds)
            self._opened = set(raw_opened)
        self.setMouseTracking(True)
        self._update_policy()

    # -- 数据 -------------------------------------------------------------
    def _register_entry(self, entry: _MenuEntry) -> None:
        if entry.index in self._index_map:
            raise ValueError(f"菜单项 index 重复: {entry.index!r}")
        self._index_map[entry.index] = entry

    def add_item(self, index, title: str, icon: str | None = None, disabled: bool = False) -> ElMenuItem:
        """向根菜单追加一个叶子项并返回 :class:`ElMenuItem`。"""
        item = ElMenuItem(self, index, title, icon=icon, disabled=disabled, parent=None)
        self._entries.append(item)
        self._register_entry(item)
        self._refresh()
        return item

    def add_submenu(self, index, title: str, icon: str | None = None, disabled: bool = False) -> ElSubMenu:
        """向根菜单追加一个子菜单并返回 :class:`ElSubMenu`。"""
        submenu = ElSubMenu(self, index, title, icon=icon, disabled=disabled, parent=None)
        self._entries.append(submenu)
        self._register_entry(submenu)
        self._refresh()
        return submenu

    @property
    def mode(self) -> str:
        """菜单方向：``Vertical`` / ``Horizontal``。"""
        return self._mode

    @mode.setter
    def mode(self, value) -> None:
        normalized = _normalize_menu_mode(value)
        if normalized == self._mode:
            return
        self._close_popup_if_open()
        self._mode = normalized
        self._update_policy()
        self._refresh()

    @property
    def active_index(self):
        """当前选中叶子项的 ``index``（可为 ``None``）。设置时不发信号。"""
        return self._active_index

    @active_index.setter
    def active_index(self, value) -> None:
        self._active_index = value
        self._refresh()

    @property
    def opened_menus(self) -> set:
        """已打开子菜单 ``index`` 的集合（副本）。"""
        return set(self._opened)

    @opened_menus.setter
    def opened_menus(self, value) -> None:
        if value is None:
            raw = []
        elif isinstance(value, (str, bytes)):
            raw = [value]
        else:
            raw = list(value)
        valid = {idx for idx in raw if isinstance(self._index_map.get(idx), ElSubMenu)}
        self._opened = valid
        if self._popup is not None and self._popup.is_open and self._popup_root is not None:
            if self._popup_root.index not in self._opened:
                self._popup.close_overlay()
            else:
                self._popup.updateGeometry()
                self._popup._reposition()
                self._popup.update()
        self._refresh()

    @property
    def collapse(self) -> bool:
        """垂直模式是否折叠（仅显示图标，子菜单弹出显示）。"""
        return self._collapse

    @collapse.setter
    def collapse(self, flag: bool) -> None:
        flag = bool(flag)
        if flag == self._collapse:
            return
        self._close_popup_if_open()
        self._collapse = flag
        self._refresh()

    @property
    def router(self) -> bool:
        """是否启用路由模式（保留属性，交由使用方在 ``select`` 回调中处理）。"""
        return self._router

    @router.setter
    def router(self, flag: bool) -> None:
        self._router = bool(flag)

    @property
    def ellipsis(self) -> bool:
        """是否启用横向溢出省略（保留属性；当前实现不做自动折叠）。"""
        return self._ellipsis

    @ellipsis.setter
    def ellipsis(self, flag: bool) -> None:
        self._ellipsis = bool(flag)

    # -- 选择 / 展开 ------------------------------------------------------
    def _select_by_index(self, index):
        entry = self._index_map.get(index)
        if entry is None or entry.disabled or entry.is_submenu:
            return None
        self._select_entry(entry, emit=True)
        return None

    def _select_entry(self, entry: _MenuEntry, *, emit: bool = True) -> None:
        if entry.disabled or entry.is_submenu:
            return
        self._active_index = entry.index
        self._refresh()
        if emit:
            self.select.emit(entry.index)

    def _subtree_indices(self, entry: ElSubMenu) -> list:
        result = [entry.index]
        for child in entry._children:
            if isinstance(child, ElSubMenu):
                result.extend(self._subtree_indices(child))
        return result

    def _open_by_index(self, index):
        entry = self._index_map.get(index)
        if not isinstance(entry, ElSubMenu) or entry.disabled:
            return None
        changed = index not in self._opened
        if changed:
            self._opened.add(index)
            self._refresh()
            self.open.emit(index)
        if self._popup is not None and self._popup.is_open:
            self._popup.updateGeometry()
            self._popup._reposition()
            self._popup.update()
        elif self._uses_popup() and entry.level == 0 and entry._children and index in self._opened:
            self._show_popup(entry)
        return None

    def _close_dispatch(self, index=None):
        if index is None:
            QWidget.close(self)
            return None
        return self._close_by_index(index)

    def _close_by_index(self, index):
        entry = self._index_map.get(index)
        if not isinstance(entry, ElSubMenu):
            return None
        changed = index in self._opened
        if changed:
            self._opened.discard(index)
            self._refresh()
            self.close.emit(index)
        if self._popup is not None and self._popup.is_open and self._popup_root is not None:
            root = self._popup_root
            if root is entry:
                self._popup.close_overlay()
            elif index in self._subtree_indices(root):
                self._popup.updateGeometry()
                self._popup._reposition()
                self._popup.update()
        return None

    def _uses_popup(self) -> bool:
        return self._mode == "Horizontal" or self._collapse

    def _contains_active(self, entry: _MenuEntry) -> bool:
        if not entry.is_submenu:
            return entry.index == self._active_index
        for child in entry._children:
            if self._contains_active(child):
                return True
        return False

    # -- 弹出子菜单 -------------------------------------------------------
    def _popup_anchor(self, entry: ElSubMenu):
        for row_entry, _depth, rect in self._layout_rows():
            if row_entry is entry:
                if self._mode == "Horizontal":
                    point = self.mapToGlobal(QPoint(int(round(rect.left())), int(round(rect.bottom()))))
                    return QRect(point, QSize(max(1, int(round(rect.width()))), 1))
                point = self.mapToGlobal(QPoint(int(round(rect.right())), int(round(rect.top()))))
                return QRect(point, QSize(1, max(1, int(round(rect.height())))))
        return self

    def _show_popup(self, entry: ElSubMenu) -> None:
        anchor = self._popup_anchor(entry)
        popup = _MenuPopup(self, entry)
        popup.closed.connect(self._on_popup_closed)
        self._popup = popup
        self._popup_root = entry
        popup.show_at(anchor)

    def _on_popup_closed(self) -> None:
        root = self._popup_root
        popup = self._popup
        self._popup_root = None
        self._popup = None
        if root is not None:
            removals = self._subtree_indices(root)
            was_open = root.index in self._opened
            for idx in removals:
                self._opened.discard(idx)
            self._refresh()
            if was_open:
                self.close.emit(root.index)
        if popup is not None:
            popup.deleteLater()

    def _close_popup_if_open(self) -> None:
        if self._popup is not None and self._popup.is_open:
            self._popup.close_overlay()

    def _toggle_popup_submenu(self, entry: ElSubMenu) -> None:
        if not entry._children:
            return
        if self._popup is not None and self._popup.is_open:
            if self._popup_root is entry:
                self._popup.close_overlay()
                return
            self._popup.close_overlay()
        if entry.index not in self._opened:
            self._opened.add(entry.index)
            self._refresh()
            self.open.emit(entry.index)
        self._show_popup(entry)

    # -- 度量 / 布局 ------------------------------------------------------
    def _update_policy(self) -> None:
        if self._mode == "Horizontal":
            self.setSizePolicy(QSizePolicy.Policy.Preferred, QSizePolicy.Policy.Fixed)
        else:
            self.setSizePolicy(QSizePolicy.Policy.Fixed, QSizePolicy.Policy.Fixed)

    def _row_height(self) -> float:
        return float(self.token(f"ElMenuItemHeight{self.size_variant}"))

    def _horizontal_natural_width(self, entry: _MenuEntry) -> float:
        pad = self.token(f"ElMenuItemPadding{self.size_variant}")
        font = self.make_font(f"ElMenuFontSize{self.size_variant}", 400)
        width = pad[0] + pad[2]
        if entry.icon:
            width += float(self.token("ElMenuItemIconSize")) + float(self.token("ElMenuItemIconGap")[0])
        width += QFontMetricsF(font).horizontalAdvance(entry.title)
        if entry.is_submenu:
            width += float(self.token("ElMenuItemArrowGap")[0]) + float(self.token("ElMenuItemArrowSize"))
        return width

    def _layout_rows(self) -> list[tuple[_MenuEntry, int, QRectF]]:
        row_h = self._row_height()
        if self._mode == "Horizontal":
            rows: list[tuple[_MenuEntry, int, QRectF]] = []
            x = 0.0
            for entry in self._entries:
                width = self._horizontal_natural_width(entry)
                rows.append((entry, 0, QRectF(x, 0.0, width, row_h)))
                x += width
            return rows
        width = float(self.width()) if self.width() > 0 else float(
            self.token("ElMenuCollapsedWidth" if self._collapse else "ElMenuWidth")
        )
        rows = []
        y = 0.0
        if self._collapse:
            for entry in self._entries:
                rows.append((entry, 0, QRectF(0.0, y, width, row_h)))
                y += row_h
            return rows

        def walk(entries: list[_MenuEntry], depth: int) -> None:
            nonlocal y
            for entry in entries:
                rows.append((entry, depth, QRectF(0.0, y, width, row_h)))
                y += row_h
                if isinstance(entry, ElSubMenu) and entry.index in self._opened:
                    walk(entry._children, depth + 1)

        walk(self._entries, 0)
        return rows

    def _visible_entry_count(self) -> int:
        if self._mode == "Horizontal" or self._collapse:
            return len(self._entries)
        count = 0

        def walk(entries: list[_MenuEntry]) -> None:
            nonlocal count
            for entry in entries:
                count += 1
                if isinstance(entry, ElSubMenu) and entry.index in self._opened:
                    walk(entry._children)

        walk(self._entries)
        return count

    def sizeHint(self) -> QSize:  # noqa: N802
        row_h = self._row_height()
        if self._mode == "Horizontal":
            width = sum(self._horizontal_natural_width(entry) for entry in self._entries)
            return QSize(max(1, int(round(width))), max(1, int(round(row_h))))
        width = float(self.token("ElMenuCollapsedWidth" if self._collapse else "ElMenuWidth"))
        count = max(1, self._visible_entry_count())
        return QSize(int(round(width)), max(1, int(round(row_h * count))))

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        return self.sizeHint()

    # -- 交互 -------------------------------------------------------------
    def _hit_entry(self, pos: QPointF) -> _MenuEntry | None:
        for entry, _depth, rect in self._layout_rows():
            if rect.contains(pos):
                return entry
        return None

    def mousePressEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            event.accept()
            return
        super().mousePressEvent(event)

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        entry = self._hit_entry(event.position())
        hover_index = entry.index if entry is not None else None
        if hover_index != self._hover_index:
            self._hover_index = hover_index
            self.update()
        clickable = entry is not None and not entry.disabled and self.isEnabled()
        self.setCursor(Qt.CursorShape.PointingHandCursor if clickable else Qt.CursorShape.ArrowCursor)
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_index is not None:
            self._hover_index = None
            self.update()
        self.setCursor(Qt.CursorShape.ArrowCursor)
        super().leaveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton and self.isEnabled():
            entry = self._hit_entry(event.position())
            if entry is not None and not entry.disabled:
                if entry.is_submenu:
                    if self._mode == "Vertical" and not self._collapse:
                        if entry.index in self._opened:
                            self._close_by_index(entry.index)
                        else:
                            self._open_by_index(entry.index)
                    else:
                        self._toggle_popup_submenu(entry)
                else:
                    self._select_entry(entry, emit=True)
                event.accept()
                return
        super().mouseReleaseEvent(event)

    def hideEvent(self, event) -> None:  # noqa: N802
        self._close_popup_if_open()
        super().hideEvent(event)

    # -- 绘制 -------------------------------------------------------------
    def _paint_entry_content(
        self,
        painter: QPainter,
        rect: QRectF,
        entry: _MenuEntry,
        depth: int,
        fg,
        *,
        active: bool,
        collapsed: bool = False,
        horizontal: bool = False,
    ) -> None:
        pad = self.token(f"ElMenuItemPadding{self.size_variant}")
        icon_size = float(self.token("ElMenuItemIconSize"))
        icon_gap = float(self.token("ElMenuItemIconGap")[0])
        arrow_size = float(self.token("ElMenuItemArrowSize"))
        arrow_gap = float(self.token("ElMenuItemArrowGap")[0])
        indent = float(self.token("ElMenuIndent"))
        font = self.make_font(f"ElMenuFontSize{self.size_variant}", 500 if active else 400)
        if collapsed:
            if entry.icon:
                icon_rect = QRectF(
                    rect.center().x() - icon_size / 2.0,
                    rect.center().y() - icon_size / 2.0,
                    icon_size,
                    icon_size,
                )
                ElIcons.paint(painter, icon_rect, entry.icon, fg)
            else:
                draw_text(
                    painter,
                    rect,
                    entry.title[:1],
                    font,
                    fg,
                    align=Qt.AlignmentFlag.AlignCenter,
                )
            return
        x = rect.left() + pad[0] + depth * indent
        if entry.icon:
            icon_rect = QRectF(x, rect.center().y() - icon_size / 2.0, icon_size, icon_size)
            ElIcons.paint(painter, icon_rect, entry.icon, fg)
            x += icon_size + icon_gap
        right = rect.right() - pad[2]
        if entry.is_submenu:
            if horizontal:
                arrow_name = "arrow-down"
            else:
                arrow_name = "arrow-down" if entry.index in self._opened else "arrow-right"
            arrow_rect = QRectF(
                right - arrow_size,
                rect.center().y() - arrow_size / 2.0,
                arrow_size,
                arrow_size,
            )
            ElIcons.paint(painter, arrow_rect, arrow_name, fg)
            right -= arrow_size + arrow_gap
        text_rect = QRectF(x, rect.top(), max(0.0, right - x), rect.height())
        draw_text(
            painter,
            text_rect,
            entry.title,
            font,
            fg,
            align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            elide=True,
        )

    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        enabled = self.isEnabled()
        painter.fillRect(rect, to_qcolor(self.color("BgBase")))
        rows = self._layout_rows()
        radius = float(self.token("ElMenuItemRadius"))
        collapsed = self._collapse and self._mode == "Vertical"
        horizontal = self._mode == "Horizontal"
        for entry, depth, row_rect in rows:
            active = self._contains_active(entry)
            hovered = enabled and entry.index == self._hover_index and not entry.disabled
            if horizontal:
                if hovered and not active:
                    paint_box(
                        painter,
                        row_rect,
                        bg=self.color("FillLight"),
                        border=None,
                        border_width=0.0,
                        radius=radius,
                    )
            else:
                if active and enabled and not entry.disabled:
                    paint_box(
                        painter,
                        row_rect,
                        bg=self.color("PrimaryLight9"),
                        border=None,
                        border_width=0.0,
                        radius=radius,
                    )
                elif hovered:
                    paint_box(
                        painter,
                        row_rect,
                        bg=self.color("FillLight"),
                        border=None,
                        border_width=0.0,
                        radius=radius,
                    )
            if not enabled or entry.disabled:
                fg = self.color("TextDisabled")
            elif active:
                fg = self.color("Primary")
            elif hovered:
                fg = self.color("TextPrimary")
            else:
                fg = self.color("TextRegular")
            self._paint_entry_content(
                painter,
                row_rect,
                entry,
                depth,
                fg,
                active=active,
                collapsed=collapsed,
                horizontal=horizontal,
            )
            if horizontal and active and enabled and not entry.disabled:
                bar_h = float(self.token("ElMenuPopupBorderWidth")[0]) * 2.0
                bar_rect = QRectF(row_rect.left(), row_rect.bottom() - bar_h, row_rect.width(), bar_h)
                painter.fillPath(rounded_path(bar_rect, bar_h / 2.0), to_qcolor(self.color("Primary")))
        if horizontal:
            bw = float(self.token("ElMenuPopupBorderWidth")[0])
            painter.setPen(QPen(to_qcolor(self.color("BorderLight")), bw))
            painter.drawLine(
                QPointF(rect.left(), rect.bottom() - bw / 2.0),
                QPointF(rect.right(), rect.bottom() - bw / 2.0),
            )


# ── 5. ElCollapse / ElCollapseItem ─────────────────────────────────────────
def _normalize_active_names(value, accordion: bool) -> list:
    if value is None:
        result: list = []
    elif isinstance(value, (list, tuple, set, frozenset)):
        result = []
        for item in value:
            if item not in result:
                result.append(item)
    else:
        result = [value]
    if accordion and len(result) > 1:
        result = result[:1]
    return result


class ElCollapseItem(ElWidget):
    """折叠面板条目：自绘标题栏（右侧箭头展开旋转 90°）与内容区。

    内容可以是字符串（自动换行绘制）或任意 ``QWidget``（通过 :meth:`set_content` 设置）。
    通常由 :class:`ElCollapse` 通过 ``add_item`` 创建并管理展开状态。
    """

    def __init__(
        self,
        title: str = "",
        name=None,
        content=None,
        *,
        owner: "ElCollapse | None" = None,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._title = str(title or "")
        self._name = name
        self._owner = owner
        self._expanded = False
        self._hover_header = False
        self._content_text: str | None = None
        self._content_widget: QWidget | None = None
        policy = QSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Fixed)
        policy.setHeightForWidth(True)
        self.setSizePolicy(policy)
        self.setMouseTracking(True)
        if content is not None:
            self.set_content(content)

    # -- 属性 -------------------------------------------------------------
    @property
    def title(self) -> str:
        """标题栏文本。"""
        return self._title

    @title.setter
    def title(self, value: str) -> None:
        self._title = str(value or "")
        self.updateGeometry()
        self.update()

    @property
    def name(self):
        """条目标识（用于 ``ElCollapse.active_names``）。"""
        return self._name

    @name.setter
    def name(self, value) -> None:
        self._name = value

    @property
    def expanded(self) -> bool:
        """是否处于展开状态。"""
        return self._expanded

    @expanded.setter
    def expanded(self, flag: bool) -> None:
        flag = bool(flag)
        if flag == self._expanded:
            return
        self._expanded = flag
        self._sync_expanded()

    @property
    def content(self):
        """当前内容（QWidget 或字符串；无内容时为 ``None``）。"""
        return self._content_widget if self._content_widget is not None else self._content_text

    def set_content(self, content) -> None:
        """设置内容：接受 ``QWidget``、字符串或 ``None``。"""
        if self._content_widget is not None:
            self._content_widget.setParent(None)
            self._content_widget = None
        self._content_text = None
        if isinstance(content, QWidget):
            self._content_widget = content
            content.setParent(self)
            content.setVisible(self._expanded)
        elif content is not None:
            self._content_text = str(content)
        self._layout_content()
        self.updateGeometry()
        self.update()

    # -- 度量 -------------------------------------------------------------
    def _header_height(self) -> float:
        return float(self.token("ElCollapseHeaderHeight"))

    def _header_font(self):
        return self.make_font("ElCollapseFontSize", int(self.token("ElCollapseHeaderFontWeight")))

    def _body_font(self):
        return self.make_font("ElCollapseFontSize", 400)

    def _content_pad(self):
        return self.token("ElCollapseContentPadding")

    def _header_pad(self):
        return self.token("ElCollapseHeaderPadding")

    def _hint_width(self) -> float:
        header_font = self._header_font()
        title_w = QFontMetricsF(header_font).horizontalAdvance(self._title)
        hpad = self._header_pad()
        icon_size = float(self.token("ElCollapseIconSize"))
        icon_gap = float(self.token("ElCollapseIconGap")[2])
        natural = hpad[0] + title_w + icon_gap + icon_size + hpad[2]
        pad = self._content_pad()
        content_w = 0.0
        if self._content_widget is not None:
            hint = self._content_widget.sizeHint()
            content_w = float(hint.width()) + pad[0] + pad[2]
        if self._content_text is not None:
            text_w = QFontMetricsF(self._body_font()).horizontalAdvance(self._content_text)
            content_w = max(content_w, text_w + pad[0] + pad[2])
        min_width = float(self.token("ElCollapseHeaderHeight")) * 4.0
        return max(natural, content_w, min_width)

    def _content_height(self, width: float) -> float:
        pad = self._content_pad()
        inner = 0.0
        if self._content_widget is not None:
            hint = self._content_widget.sizeHint()
            inner = float(hint.height())
            if inner <= 0.0:
                inner = float(self.token("ElControlHeightDefault"))
        elif self._content_text is not None:
            inner = _paragraph_height(self._content_text, self._body_font(), max(1.0, width - pad[0] - pad[2]))
        return pad[1] + inner + pad[3]

    def _desired_height(self, width: float) -> float:
        height = self._header_height()
        if self._expanded:
            height += self._content_height(width)
        return height

    def heightForWidth(self, width: int) -> int:  # noqa: N802
        return max(1, int(round(self._desired_height(float(width)))))

    def hasHeightForWidth(self) -> bool:  # noqa: N802
        return True

    def sizeHint(self) -> QSize:  # noqa: N802
        hint_width = self._hint_width()
        width = float(self.width()) if self.width() > 0 else hint_width
        return QSize(max(1, int(round(hint_width))), max(1, int(round(self._desired_height(width)))))

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        width = float(self.width()) if self.width() > 0 else self._hint_width()
        return QSize(
            int(round(float(self.token("ElCollapseHeaderHeight")) * 2.0)),
            max(1, int(round(self._desired_height(width)))),
        )

    # -- 内容布局 ---------------------------------------------------------
    def _layout_content(self) -> None:
        if self._content_widget is None:
            return
        if not self._expanded:
            self._content_widget.hide()
            return
        pad = self._content_pad()
        header_h = self._header_height()
        width = float(self.width())
        x = pad[0]
        y = header_h + pad[1]
        w = max(0.0, width - pad[0] - pad[2])
        h = max(0.0, float(self.height()) - header_h - pad[1] - pad[3])
        self._content_widget.setGeometry(int(round(x)), int(round(y)), int(round(w)), int(round(h)))
        self._content_widget.show()

    def _sync_expanded(self) -> None:
        if self._content_widget is not None:
            self._content_widget.setVisible(self._expanded)
        self._layout_content()
        self.updateGeometry()
        self.update()

    def resizeEvent(self, event) -> None:  # noqa: N802
        super().resizeEvent(event)
        self._layout_content()

    # -- 交互 -------------------------------------------------------------
    def mousePressEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton and event.position().y() <= self._header_height():
            event.accept()
            return
        super().mousePressEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if (
            event.button() == Qt.MouseButton.LeftButton
            and self.isEnabled()
            and event.position().y() <= self._header_height()
        ):
            if self._owner is not None:
                self._owner._toggle_item(self)
            else:
                self._expanded = not self._expanded
                self._sync_expanded()
            event.accept()
            return
        super().mouseReleaseEvent(event)

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        over_header = event.position().y() <= self._header_height()
        if over_header != self._hover_header:
            self._hover_header = over_header
            self.update()
        self.setCursor(Qt.CursorShape.PointingHandCursor if over_header else Qt.CursorShape.ArrowCursor)
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_header:
            self._hover_header = False
            self.update()
        self.setCursor(Qt.CursorShape.ArrowCursor)
        super().leaveEvent(event)

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        header_h = self._header_height()
        hpad = self._header_pad()
        icon_size = float(self.token("ElCollapseIconSize"))
        icon_gap = float(self.token("ElCollapseIconGap")[2])
        enabled = self.isEnabled()
        if not enabled:
            title_color = self.color("TextDisabled")
            icon_color = self.color("TextDisabled")
        elif self._hover_header:
            title_color = self.color("Primary")
            icon_color = self.color("Primary")
        else:
            title_color = self.color("TextPrimary")
            icon_color = self.color("TextSecondary")
        arrow_center_x = rect.right() - hpad[2] - icon_size / 2.0
        arrow_center_y = header_h / 2.0
        title_rect = QRectF(
            hpad[0],
            0.0,
            max(0.0, arrow_center_x - icon_size / 2.0 - icon_gap - hpad[0]),
            header_h,
        )
        draw_text(
            painter,
            title_rect,
            self._title,
            self._header_font(),
            title_color,
            align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            elide=True,
        )
        painter.save()
        painter.translate(arrow_center_x, arrow_center_y)
        if self._expanded:
            painter.rotate(90.0)
        ElIcons.paint(
            painter,
            QRectF(-icon_size / 2.0, -icon_size / 2.0, icon_size, icon_size),
            "arrow-right",
            icon_color,
        )
        painter.restore()

        if self._expanded and self._content_text is not None and self._content_widget is None:
            pad = self._content_pad()
            text_rect = QRectF(
                pad[0],
                header_h + pad[1],
                max(0.0, rect.width() - pad[0] - pad[2]),
                max(0.0, rect.height() - header_h - pad[1] - pad[3]),
            )
            painter.setFont(self._body_font())
            painter.setPen(to_qcolor(self.color("TextRegular" if enabled else "TextDisabled")))
            painter.drawText(text_rect, _paragraph_flags(), self._content_text)

        border_w = float(self.token("ElCollapseItemBorderWidth")[3])
        if border_w > 0.0:
            painter.setPen(QPen(to_qcolor(self.color("BorderLight")), border_w))
            painter.drawLine(
                QPointF(rect.left(), rect.bottom() - border_w / 2.0),
                QPointF(rect.right(), rect.bottom() - border_w / 2.0),
            )


class ElCollapse(ElWidget):
    """折叠面板（对应 ``ElCollapse`` / ``el-collapse``）。

    ``active_names`` 为当前展开条目的 ``name`` 列表；``accordion=True`` 时手风琴模式只允许展开一项。
    点击标题栏切换展开状态并发出 ``changed``。

    信号：
        - ``changed(names: list)``：展开状态因用户点击变化时发出，参数为最新展开的 ``name`` 列表。
    """

    def __init__(self, model_value=None, accordion: bool = False, bordered: bool = False, *, parent=None) -> None:
        super().__init__(parent)
        self.changed = ElSignal()
        self._items: list[ElCollapseItem] = []
        self._accordion = bool(accordion)
        self._bordered = bool(bordered)
        self._active: list = _normalize_active_names(model_value, self._accordion)
        self._layout = QVBoxLayout(self)
        self._layout.setSpacing(0)
        self._update_margins()
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Fixed)

    # -- 属性 -------------------------------------------------------------
    @property
    def items(self) -> list[ElCollapseItem]:
        """全部折叠条目（副本）。"""
        return list(self._items)

    @property
    def accordion(self) -> bool:
        """是否手风琴模式（同一时间最多展开一项）。"""
        return self._accordion

    @accordion.setter
    def accordion(self, flag: bool) -> None:
        flag = bool(flag)
        if flag == self._accordion:
            return
        self._accordion = flag
        if flag and len(self._active) > 1:
            self._active = self._active[:1]
        self._apply_items()
        self._refresh()

    @property
    def bordered(self) -> bool:
        """是否显示外边框（使用 ``ElCollapseBorderWidth`` / ``ElCollapseRadius``）。"""
        return self._bordered

    @bordered.setter
    def bordered(self, flag: bool) -> None:
        flag = bool(flag)
        if flag == self._bordered:
            return
        self._bordered = flag
        self._update_margins()
        self.updateGeometry()
        self.update()

    @property
    def active_names(self) -> list:
        """当前展开条目的 ``name`` 列表（副本）。赋值时不发信号。"""
        return list(self._active)

    @active_names.setter
    def active_names(self, value) -> None:
        self._active = _normalize_active_names(value, self._accordion)
        self._apply_items()
        self._refresh()

    @property
    def value(self):
        """``active_names`` 的别名。"""
        return self.active_names

    @value.setter
    def value(self, val) -> None:
        self.active_names = val

    @property
    def model_value(self):
        """``active_names`` 的别名。"""
        return self.active_names

    @model_value.setter
    def model_value(self, val) -> None:
        self.active_names = val

    def _update_margins(self) -> None:
        if self._bordered:
            bw = float(self.token("ElCollapseBorderWidth")[0])
            self._layout.setContentsMargins(int(round(bw)), int(round(bw)), int(round(bw)), int(round(bw)))
        else:
            self._layout.setContentsMargins(0, 0, 0, 0)

    def _unique_name(self) -> str:
        existing = {item.name for item in self._items}
        number = 1
        while str(number) in existing:
            number += 1
        return str(number)

    def add_item(self, title: str, name=None, content=None) -> ElCollapseItem:
        """追加一个折叠条目并返回 :class:`ElCollapseItem`。"""
        if name is None:
            name = self._unique_name()
        item = ElCollapseItem(title, name=name, content=content, owner=self)
        return self.add(item)

    def add(self, item) -> ElCollapseItem:
        """追加一个已创建的 :class:`ElCollapseItem`。"""
        if not isinstance(item, ElCollapseItem):
            raise TypeError("add 需要 ElCollapseItem 实例。")
        if item.name is None:
            item.name = self._unique_name()
        item._owner = self
        self._items.append(item)
        self._layout.addWidget(item)
        item._expanded = item.name in self._active
        item._sync_expanded()
        self.updateGeometry()
        self.update()
        return item

    def _apply_items(self) -> None:
        active = set(self._active)
        for item in self._items:
            flag = item.name in active
            if item._expanded != flag:
                item._expanded = flag
                item._sync_expanded()

    def _toggle_item(self, item: ElCollapseItem) -> None:
        name = item.name
        if name in self._active:
            new_active = [value for value in self._active if value != name]
        elif self._accordion:
            new_active = [name]
        else:
            new_active = list(self._active) + [name]
        self._active = new_active
        self._apply_items()
        self._layout.invalidate()
        self._layout.activate()
        self.updateGeometry()
        self.update()
        self.changed.emit(list(self._active))

    # -- 度量 / 绘制 ------------------------------------------------------
    def sizeHint(self) -> QSize:  # noqa: N802
        bw = float(self.token("ElCollapseBorderWidth")[0]) if self._bordered else 0.0
        if not self._items:
            return QSize(int(round(float(self.token("ElCollapseHeaderHeight")) * 4.0)), int(round(bw * 2.0)))
        hint_width = max(item.sizeHint().width() for item in self._items)
        inner_width = max(1.0, float(hint_width))
        height = sum(item._desired_height(inner_width) for item in self._items)
        width = hint_width + bw * 2.0
        return QSize(max(1, int(round(width))), max(1, int(round(height + bw * 2.0))))

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        bw = float(self.token("ElCollapseBorderWidth")[0]) if self._bordered else 0.0
        width = max(
            (item.minimumSizeHint().width() for item in self._items),
            default=int(round(float(self.token("ElCollapseHeaderHeight")) * 2.0)),
        )
        return QSize(int(round(width + bw * 2.0)), int(round(bw * 2.0)))

    def paint_content(self, painter: QPainter) -> None:
        if not self._bordered:
            return
        bw = float(self.token("ElCollapseBorderWidth")[0])
        paint_box(
            painter,
            QRectF(self.rect()),
            bg=self.color("BgBase"),
            border=self.color("BorderLight"),
            border_width=bw,
            radius=float(self.token("ElCollapseRadius")),
        )


# ── 6. ElPagination ────────────────────────────────────────────────────────
DEFAULT_PAGINATION_LAYOUT = "prev, pager, next, jumper, ->, total"
DEFAULT_PAGE_SIZES = (10, 20, 30, 40, 50, 100)


def _normalize_page_sizes(value) -> list[int]:
    if value is None:
        return [int(item) for item in DEFAULT_PAGE_SIZES]
    result: list[int] = []
    for item in value:
        try:
            size = int(item)
        except (TypeError, ValueError):
            continue
        if size > 0 and size not in result:
            result.append(size)
    return result


class _PaginationSizesPopup(ElOverlay):
    """ElPagination 每页条数下拉面板。"""

    def __init__(self, owner: "ElPagination") -> None:
        super().__init__(
            placement=ElOverlayPlacement.BOTTOM_START,
            offset=float(owner.token("ElPaginationGap")[0]),
            show_arrow=False,
        )
        self._owner = owner
        self._padding_token = "ElSelectDropdownPadding"
        self._radius_token = "ElPaginationRadius"
        self._hover_row = -1
        self.setMouseTracking(True)

    def _row_height(self) -> float:
        return float(self._owner.token(f"ElPaginationButtonHeight{self._owner._variant()}"))

    def _rows(self) -> list[int]:
        return self._owner.page_sizes

    def _desired_width(self) -> float | None:
        return float(self._owner._sizes_width())

    def body_size_hint(self) -> QSize:
        rows = self._rows()
        return QSize(0, int(round(max(1, len(rows)) * self._row_height())))

    def _content_rect(self) -> QRectF:
        pad = self._owner.token("ElSelectDropdownPadding")
        return QRectF(
            pad[0],
            pad[1],
            max(0.0, float(self.width()) - pad[0] - pad[2]),
            max(0.0, float(self.height()) - pad[1] - pad[3]),
        )

    def _row_rect(self, index: int) -> QRectF:
        content = self._content_rect()
        return QRectF(
            content.left(),
            content.top() + index * self._row_height(),
            content.width(),
            self._row_height(),
        )

    def _row_at(self, pos: QPointF) -> int:
        rows = self._rows()
        for index in range(len(rows)):
            if self._row_rect(index).contains(pos):
                return index
        return -1

    def paint_body(self, painter: QPainter, content: QRectF) -> None:
        owner = self._owner
        rows = self._rows()
        row_h = self._row_height()
        variant = owner._variant()
        pad = owner.token(f"ElPaginationButtonPadding{variant}")
        font = owner.make_font(f"ElPaginationFontSize{variant}", 400)
        font_selected = owner.make_font(
            f"ElPaginationFontSize{variant}",
            int(owner.token("ElPaginationCurrentFontWeight")),
        )
        radius = float(owner.token("ElPaginationRadius"))
        for index, size in enumerate(rows):
            rect = QRectF(content.left(), content.top() + index * row_h, content.width(), row_h)
            hovered = index == self._hover_row
            selected = size == owner.page_size
            if hovered:
                paint_box(
                    painter,
                    rect,
                    bg=owner.color("FillLight"),
                    border=None,
                    border_width=0.0,
                    radius=radius,
                )
            color = owner.color("Primary" if selected else "TextRegular")
            text = owner.locale().format("el.pagination.pageSize", size)
            draw_text(
                painter,
                rect.adjusted(pad[0], 0.0, -pad[2], 0.0),
                text,
                font_selected if selected else font,
                color,
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        row = self._row_at(event.position())
        if row != self._hover_row:
            self._hover_row = row
            self.update()
        self.setCursor(Qt.CursorShape.PointingHandCursor if row >= 0 else Qt.CursorShape.ArrowCursor)
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_row != -1:
            self._hover_row = -1
            self.update()
        super().leaveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            row = self._row_at(event.position())
            rows = self._rows()
            if 0 <= row < len(rows):
                self._owner.set_page_size(rows[row], emit=True)
                self.close_overlay()
                event.accept()
                return
        super().mouseReleaseEvent(event)


class ElPagination(ElWidget):
    """分页器（对应 ``ElPagination`` / ``el-pagination``）。

    完全自绘：上一页 / 下一页箭头、页码按钮（超过 7 页时显示省略号与首尾页）、
    总数文案、可输入的跳转框（内嵌 ``QLineEdit``）与每页条数下拉（``ElOverlay`` 面板）。
    支持 ``background`` 背景块模式、``small`` 小尺寸、``disabled`` 禁用态与键盘左右键翻页。

    信号：
        - ``current_changed(page: int)``：当前页变化时发出。
        - ``size_changed(size: int)``：每页条数变化时发出。
        - ``changed(current: int, size: int)``：当前页或每页条数变化时发出（两个值同时携带）。
    """

    def __init__(
        self,
        current_page: int = 1,
        page_size: int = 10,
        total: int = 0,
        page_sizes=None,
        layout: str = DEFAULT_PAGINATION_LAYOUT,
        background: bool = False,
        small: bool = False,
        disabled: bool = False,
        hide_on_single_page: bool = False,
        *,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self.current_changed = ElSignal()
        self.size_changed = ElSignal()
        self.changed = ElSignal()
        self._page_size = max(1, int(page_size))
        self._total = max(0, int(total))
        self._current_page = 1
        self._page_sizes = _normalize_page_sizes(page_sizes)
        self._layout = str(layout) if layout is not None and str(layout).strip() else DEFAULT_PAGINATION_LAYOUT
        self._background = bool(background)
        self._small = bool(small)
        self._hide_on_single_page = bool(hide_on_single_page)
        self._hover_key: str | None = None
        self._geom: dict | None = None
        self._sizes_popup: _PaginationSizesPopup | None = None
        self._ever_shown = False
        line = QLineEdit(self)
        line.setAlignment(Qt.AlignmentFlag.AlignCenter)
        line.setFrame(False)
        line.setMaxLength(10)
        line.returnPressed.connect(self._commit_jump)
        line.editingFinished.connect(self._commit_jump)
        self._line = line
        self._current_page = max(1, min(int(current_page), self.page_count))
        self.setFocusPolicy(Qt.FocusPolicy.StrongFocus)
        self.setMouseTracking(True)
        self.setSizePolicy(QSizePolicy.Policy.Preferred, QSizePolicy.Policy.Fixed)
        self._sync_jumper_style()
        self.setEnabled(not disabled)
        self._update_layout()
        self._sync_visibility()

    # -- 属性 -------------------------------------------------------------
    @property
    def current_page(self) -> int:
        """当前页码（从 1 开始，自动钳制到 ``[1, page_count]``）。赋值时不发信号。"""
        return self._current_page

    @current_page.setter
    def current_page(self, value: int) -> None:
        self.set_current_page(value, emit=False)

    @property
    def page_size(self) -> int:
        """每页条数。赋值时不发信号。"""
        return self._page_size

    @page_size.setter
    def page_size(self, value: int) -> None:
        self.set_page_size(value, emit=False)

    @property
    def total(self) -> int:
        """数据总条数。"""
        return self._total

    @total.setter
    def total(self, value: int) -> None:
        new_total = max(0, int(value))
        if new_total == self._total:
            return
        self._total = new_total
        self._clamp_current()
        self._sync_visibility()
        self._refresh()

    @property
    def page_count(self) -> int:
        """总页数（至少为 1）。"""
        return max(1, (self._total + self._page_size - 1) // self._page_size)

    @property
    def page_sizes(self) -> list[int]:
        """每页条数可选项列表（副本）。"""
        return list(self._page_sizes)

    @page_sizes.setter
    def page_sizes(self, value) -> None:
        self._page_sizes = _normalize_page_sizes(value)
        if self._sizes_popup is not None and self._sizes_popup.is_open:
            self._sizes_popup.close_overlay()
        self._refresh()

    @property
    def layout(self) -> str:
        """布局字符串（逗号分隔：``prev, pager, next, jumper, total, sizes, ->``）。"""
        return self._layout

    @layout.setter
    def layout(self, value: str) -> None:
        self._layout = str(value) if value is not None and str(value).strip() else DEFAULT_PAGINATION_LAYOUT
        self._refresh()

    @property
    def background(self) -> bool:
        """是否为按钮背景块模式。"""
        return self._background

    @background.setter
    def background(self, flag: bool) -> None:
        self._background = bool(flag)
        self._refresh()

    @property
    def small(self) -> bool:
        """是否使用小尺寸令牌（``*Small`` 档）。"""
        return self._small

    @small.setter
    def small(self, flag: bool) -> None:
        self._small = bool(flag)
        self._refresh()

    @property
    def disabled(self) -> bool:
        """是否禁用整个分页器。"""
        return not self.isEnabled()

    @disabled.setter
    def disabled(self, flag: bool) -> None:
        self.setEnabled(not bool(flag))

    @property
    def hide_on_single_page(self) -> bool:
        """总页数不超过 1 时是否隐藏自身。"""
        return self._hide_on_single_page

    @hide_on_single_page.setter
    def hide_on_single_page(self, flag: bool) -> None:
        self._hide_on_single_page = bool(flag)
        self._sync_visibility()
        self._refresh()

    # -- 值与变更 ---------------------------------------------------------
    def _clamp_current(self) -> bool:
        clamped = max(1, min(self._current_page, self.page_count))
        if clamped != self._current_page:
            self._current_page = clamped
            return True
        return False

    def set_current_page(self, page, *, emit: bool = True) -> None:
        """设置当前页（自动钳制）；``emit=True`` 时变化后发出 ``current_changed`` 与 ``changed``。"""
        try:
            value = int(page)
        except (TypeError, ValueError):
            return
        value = max(1, min(self.page_count, value))
        if value == self._current_page:
            return
        self._current_page = value
        self._refresh()
        if emit:
            self.current_changed.emit(value)
            self.changed.emit(value, self._page_size)

    def set_page_size(self, size, *, emit: bool = True) -> None:
        """设置每页条数；变化后按新页数钳制当前页，并按需发出信号。"""
        try:
            value = int(size)
        except (TypeError, ValueError):
            return
        if value <= 0 or value == self._page_size:
            return
        old_page = self._current_page
        self._page_size = value
        page_clamped = self._clamp_current()
        self._sync_visibility()
        self._refresh()
        if emit:
            self.size_changed.emit(value)
            if page_clamped and self._current_page != old_page:
                self.current_changed.emit(self._current_page)
            self.changed.emit(self._current_page, value)

    def prev_page(self) -> None:
        """翻到上一页（发出信号）。"""
        self.set_current_page(self._current_page - 1, emit=True)

    def next_page(self) -> None:
        """翻到下一页（发出信号）。"""
        self.set_current_page(self._current_page + 1, emit=True)

    # -- 度量 -------------------------------------------------------------
    def _variant(self) -> str:
        return "Small" if self._small else self.size_variant

    def _font(self, weight: int = 400):
        return self.make_font(f"ElPaginationFontSize{self._variant()}", weight)

    def _button_height(self) -> float:
        return float(self.token(f"ElPaginationButtonHeight{self._variant()}"))

    def _button_min_width(self) -> float:
        return float(self.token("ElPaginationButtonMinWidth"))

    def _hpad(self):
        return self.token(f"ElPaginationButtonPadding{self._variant()}")

    def _gap(self) -> float:
        return float(self.token("ElPaginationGap")[0])

    def _icon_size(self) -> float:
        return float(self.token("ElPaginationIconSize"))

    def _layout_tokens(self) -> list[str]:
        tokens: list[str] = []
        for part in str(self._layout).split(","):
            name = part.strip().lower()
            if not name:
                continue
            if name == "->" or name in ("prev", "pager", "next", "jumper", "total", "sizes"):
                tokens.append(name)
        return tokens or ["prev", "pager", "next"]

    def _pager_items(self) -> list[tuple[str, int]]:
        count = self.page_count
        current = self._current_page
        if count <= 7:
            return [("page", number) for number in range(1, count + 1)]
        if current <= 4:
            items = [("page", number) for number in range(1, 7)]
            items.append(("more", 1))
            items.append(("page", count))
            return items
        if current >= count - 3:
            items = [("page", 1), ("more", -1)]
            items.extend(("page", number) for number in range(count - 5, count + 1))
            return items
        items = [("page", 1), ("more", -1)]
        items.extend(("page", number) for number in range(current - 2, current + 3))
        items.append(("more", 1))
        items.append(("page", count))
        return items

    def _sizes_text(self) -> str:
        return self.locale().format("el.pagination.pageSize", self._page_size)

    def _sizes_width(self) -> float:
        metrics = QFontMetricsF(self._font(400))
        pad = self._hpad()
        return max(
            float(self.token("ElPaginationSizesWidth")),
            metrics.horizontalAdvance(self._sizes_text()) + pad[0] + pad[2] + self._icon_size() + self._gap(),
        )

    def _compute_layout(self, width: float) -> dict:
        metrics = QFontMetricsF(self._font(400))
        button_h = self._button_height()
        gap = self._gap()
        pad = self._hpad()
        min_w = self._button_min_width()
        icon = self._icon_size()
        top = max(0.0, (float(self.height()) - button_h) / 2.0) if self.height() > 0 else 0.0
        entries: list[dict] = []
        for token in self._layout_tokens():
            if token == "->":
                entries.append({"kind": "spacer"})
                continue
            if token == "prev" or token == "next":
                entries.append({"kind": token, "width": max(min_w, button_h)})
            elif token == "pager":
                pager_items = self._pager_items()
                widths = []
                for kind, value in pager_items:
                    if kind == "page":
                        text_w = metrics.horizontalAdvance(str(value))
                    else:
                        text_w = icon
                    widths.append(max(min_w, text_w + pad[0] + pad[2]))
                pager_w = sum(widths) + gap * max(0, len(widths) - 1)
                entries.append({"kind": "pager", "width": pager_w, "items": pager_items, "item_widths": widths})
            elif token == "total":
                text = self.locale().format("el.pagination.total", self._total)
                entries.append({"kind": "total", "width": metrics.horizontalAdvance(text), "text": text})
            elif token == "jumper":
                goto_text = self.locale().text("el.pagination.goto", "前往")
                page_text = self.locale().text("el.pagination.page", "页")
                jump_gap = self.token("ElPaginationJumpGap")
                jump_w = float(self.token("ElPaginationJumpWidth"))
                width_needed = (
                    metrics.horizontalAdvance(goto_text)
                    + jump_gap[0]
                    + jump_w
                    + jump_gap[2]
                    + metrics.horizontalAdvance(page_text)
                )
                entries.append(
                    {
                        "kind": "jumper",
                        "width": width_needed,
                        "goto": goto_text,
                        "page": page_text,
                        "jump_gap": jump_gap,
                        "jump_w": jump_w,
                    }
                )
            elif token == "sizes":
                if not self._page_sizes:
                    continue
                text = self._sizes_text()
                width_needed = max(
                    float(self.token("ElPaginationSizesWidth")),
                    metrics.horizontalAdvance(text) + pad[0] + pad[2] + icon + gap,
                )
                entries.append({"kind": "sizes", "width": width_needed, "text": text})
        spacer_index = next((index for index, entry in enumerate(entries) if entry["kind"] == "spacer"), None)
        if spacer_index is None:
            left_entries = entries
            right_entries: list[dict] = []
        else:
            left_entries = entries[:spacer_index]
            right_entries = entries[spacer_index + 1 :]

        def group_width(group: list[dict]) -> float:
            return sum(entry["width"] for entry in group) + gap * max(0, len(group) - 1)

        left_width = group_width(left_entries)
        right_width = group_width(right_entries)
        x = 0.0
        for entry in left_entries:
            entry["x"] = x
            x += entry["width"] + gap
        if right_entries:
            right_x = max(x, float(width) - right_width)
            for entry in right_entries:
                entry["x"] = right_x
                right_x += entry["width"] + gap
        natural_width = left_width + (gap + right_width if right_entries else 0.0)
        geom = {
            "width": float(width),
            "height": button_h,
            "top": top,
            "natural_width": natural_width,
            "prev": None,
            "next": None,
            "total": None,
            "total_text": None,
            "jumper": None,
            "sizes": None,
            "pagers": [],
        }
        for entry in entries:
            if entry["kind"] == "spacer":
                continue
            x0 = entry.get("x", 0.0)
            w = entry["width"]
            rect = QRectF(x0, top, w, button_h)
            kind = entry["kind"]
            if kind == "prev" or kind == "next":
                geom[kind] = rect
            elif kind == "total":
                geom["total"] = rect
                geom["total_text"] = entry["text"]
            elif kind == "sizes":
                geom["sizes"] = {"rect": rect, "text": entry["text"]}
            elif kind == "jumper":
                jg = entry["jump_gap"]
                goto_w = metrics.horizontalAdvance(entry["goto"])
                goto_rect = QRectF(x0, top, goto_w, button_h)
                line_rect = QRectF(goto_rect.right() + jg[0], top, entry["jump_w"], button_h)
                page_rect = QRectF(line_rect.right() + jg[2], top, metrics.horizontalAdvance(entry["page"]), button_h)
                geom["jumper"] = {
                    "goto": goto_rect,
                    "line": line_rect,
                    "page": page_rect,
                    "goto_text": entry["goto"],
                    "page_text": entry["page"],
                }
            elif kind == "pager":
                px = x0
                for (pkind, pvalue), pw in zip(entry["items"], entry["item_widths"]):
                    geom["pagers"].append((pkind, pvalue, QRectF(px, top, pw, button_h)))
                    px += pw + gap
        return geom

    def _update_layout(self) -> None:
        width = float(self.width()) if self.width() > 0 else float(self.sizeHint().width())
        geom = self._compute_layout(width)
        self._geom = geom
        line = getattr(self, "_line", None)
        if line is None:
            return
        jumper = geom.get("jumper")
        if jumper is not None:
            rect = jumper["line"]
            line.setGeometry(
                int(round(rect.x())),
                int(round(rect.y())),
                int(round(rect.width())),
                int(round(rect.height())),
            )
            line.setVisible(True)
            if not line.hasFocus():
                line.setText(str(self._current_page))
        else:
            line.setVisible(False)

    def sizeHint(self) -> QSize:  # noqa: N802
        geom = self._compute_layout(0.0)
        return QSize(
            max(1, int(round(geom["natural_width"]))),
            max(1, int(round(geom["height"]))),
        )

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        return self.sizeHint()

    def _sync_jumper_style(self) -> None:
        line = getattr(self, "_line", None)
        if line is None:
            return
        variant = self._variant()
        line.setFont(self._font(400))
        enabled = self.isEnabled()
        fg = self.color("TextRegular" if enabled else "TextDisabled").to_hex()
        bg = self.color("BgBase" if enabled else "DisabledBg").to_hex()
        border = self.color("Border" if enabled else "DisabledBorder").to_hex()
        bw = float(self.token("ElPaginationBorderWidth")[0])
        radius = float(self.token("ElPaginationRadius"))
        selection_bg = self.color("PrimaryLight5").to_hex()
        selection_fg = self.color("TextPrimary").to_hex()
        line.setStyleSheet(
            "QLineEdit {"
            f" background: {bg}; border: {bw:g}px solid {border}; border-radius: {radius:g}px;"
            f" padding: 0px; margin: 0px; color: {fg};"
            f" selection-background-color: {selection_bg}; selection-color: {selection_fg};"
            " }"
        )

    def _sync_visibility(self) -> None:
        hidden = self._hide_on_single_page and self.page_count <= 1
        if hidden:
            self.setVisible(False)
        elif self.isVisible() or self.parentWidget() is not None or self._ever_shown:
            self.setVisible(True)

    def showEvent(self, event) -> None:  # noqa: N802
        self._ever_shown = True
        super().showEvent(event)
        if self._hide_on_single_page and self.page_count <= 1:
            self.setVisible(False)

    def _refresh(self) -> None:
        if hasattr(self, "_line") and self._line is not None:
            self._sync_jumper_style()
            self._update_layout()
        super()._refresh()

    def resizeEvent(self, event) -> None:  # noqa: N802
        super().resizeEvent(event)
        if self._sizes_popup is not None and self._sizes_popup.is_open:
            self._sizes_popup.close_overlay()
        self._update_layout()

    def changeEvent(self, event) -> None:  # noqa: N802
        super().changeEvent(event)
        if event.type() == QEvent.Type.EnabledChange and hasattr(self, "_line") and self._line is not None:
            if hasattr(self, "_geom"):
                self._sync_jumper_style()
                self._update_layout()
            self.update()

    # -- 交互 -------------------------------------------------------------
    def _commit_jump(self) -> None:
        if self._line is None or not self.isEnabled():
            return
        text = self._line.text().strip()
        if not text:
            self._line.setText(str(self._current_page))
            return
        try:
            value = int(text)
        except ValueError:
            self._line.setText(str(self._current_page))
            return
        self.set_current_page(value, emit=True)
        self._line.setText(str(self._current_page))

    def _hit_at(self, pos: QPointF) -> str | None:
        geom = self._geom
        if geom is None or not self.isEnabled():
            return None
        prev_rect = geom.get("prev")
        if prev_rect is not None and prev_rect.contains(pos):
            return "prev" if self._current_page > 1 else None
        next_rect = geom.get("next")
        if next_rect is not None and next_rect.contains(pos):
            return "next" if self._current_page < self.page_count else None
        for kind, value, rect in geom["pagers"]:
            if rect.contains(pos):
                return f"page:{value}" if kind == "page" else f"more:{value}"
        sizes = geom.get("sizes")
        if sizes is not None and sizes["rect"].contains(pos):
            return "sizes"
        return None

    def _handle_hit(self, key: str) -> None:
        if key == "prev":
            self.set_current_page(self._current_page - 1, emit=True)
        elif key == "next":
            self.set_current_page(self._current_page + 1, emit=True)
        elif key == "sizes":
            self._toggle_sizes_popup()
        elif key.startswith("page:"):
            self.set_current_page(int(key.split(":", 1)[1]), emit=True)
        elif key.startswith("more:"):
            direction = int(key.split(":", 1)[1])
            target = max(1, min(self.page_count, self._current_page + direction * 5))
            self.set_current_page(target, emit=True)

    def _toggle_sizes_popup(self) -> None:
        if not self._page_sizes or not self.isEnabled():
            return
        if self._sizes_popup is None:
            popup = _PaginationSizesPopup(self)
            popup.closed.connect(self._on_sizes_popup_closed)
            self._sizes_popup = popup
        if self._sizes_popup.is_open:
            self._sizes_popup.close_overlay()
            return
        geom = self._geom
        anchor: QRect | QWidget = self
        if geom is not None and geom.get("sizes") is not None:
            sizes_rect = geom["sizes"]["rect"]
            top_left = self.mapToGlobal(QPoint(int(round(sizes_rect.left())), int(round(sizes_rect.bottom()))))
            anchor = QRect(top_left, QSize(max(1, int(round(sizes_rect.width()))), 1))
        self._sizes_popup.show_at(anchor)

    def _on_sizes_popup_closed(self) -> None:
        self.update()

    def mousePressEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            self.setFocus(Qt.FocusReason.MouseFocusReason)
            event.accept()
            return
        super().mousePressEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton and self.isEnabled():
            key = self._hit_at(event.position())
            if key is not None:
                self._handle_hit(key)
                event.accept()
                return
        super().mouseReleaseEvent(event)

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        key = self._hit_at(event.position())
        if key != self._hover_key:
            self._hover_key = key
            self.update()
        self.setCursor(Qt.CursorShape.PointingHandCursor if key is not None else Qt.CursorShape.ArrowCursor)
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_key is not None:
            self._hover_key = None
            self.update()
        self.setCursor(Qt.CursorShape.ArrowCursor)
        super().leaveEvent(event)

    def keyPressEvent(self, event) -> None:  # noqa: N802
        if self.isEnabled():
            key = event.key()
            if key in (Qt.Key.Key_Left, Qt.Key.Key_PageUp):
                self.set_current_page(self._current_page - 1, emit=True)
                event.accept()
                return
            if key in (Qt.Key.Key_Right, Qt.Key.Key_PageDown):
                self.set_current_page(self._current_page + 1, emit=True)
                event.accept()
                return
            if key == Qt.Key.Key_Home:
                self.set_current_page(1, emit=True)
                event.accept()
                return
            if key == Qt.Key.Key_End:
                self.set_current_page(self.page_count, emit=True)
                event.accept()
                return
        super().keyPressEvent(event)

    # -- 绘制 -------------------------------------------------------------
    def _paint_button(
        self,
        painter: QPainter,
        rect: QRectF,
        *,
        text: str | None = None,
        icon: str | None = None,
        disabled: bool = False,
        hovered: bool = False,
        selected: bool = False,
    ) -> None:
        background = self._background
        radius = float(self.token("ElPaginationRadius"))
        fg = None
        if background:
            if selected and not disabled:
                bg = self.color("Primary")
                fg = self.color("White")
            else:
                bg = self.color("FillLight")
                if disabled:
                    fg = self.color("TextDisabled")
                elif hovered:
                    fg = self.color("Primary")
                else:
                    fg = self.color("TextRegular")
            paint_box(painter, rect, bg=bg, border=None, border_width=0.0, radius=radius)
        else:
            if selected and not disabled:
                fg = self.color("Primary")
            elif disabled:
                fg = self.color("TextDisabled")
            elif hovered:
                fg = self.color("Primary")
            else:
                fg = self.color("TextRegular")
        if text is not None:
            weight = int(self.token("ElPaginationCurrentFontWeight")) if selected and not disabled else 400
            draw_text(
                painter,
                rect,
                text,
                self._font(weight),
                fg,
                align=Qt.AlignmentFlag.AlignCenter,
            )
        if icon is not None:
            size = self._icon_size()
            icon_rect = QRectF(
                rect.center().x() - size / 2.0,
                rect.center().y() - size / 2.0,
                size,
                size,
            )
            ElIcons.paint(painter, icon_rect, icon, fg)

    def paint_content(self, painter: QPainter) -> None:
        if self._geom is None or abs(self._geom.get("width", -1.0) - float(self.width())) > 0.5:
            self._update_layout()
        geom = self._geom
        if geom is None:
            return
        enabled = self.isEnabled()
        prev_rect = geom.get("prev")
        if prev_rect is not None:
            prev_disabled = not enabled or self._current_page <= 1
            prev_hover = not prev_disabled and self._hover_key == "prev"
            self._paint_button(
                painter,
                prev_rect,
                icon="arrow-left",
                disabled=prev_disabled,
                hovered=prev_hover,
            )
        next_rect = geom.get("next")
        if next_rect is not None:
            next_disabled = not enabled or self._current_page >= self.page_count
            next_hover = not next_disabled and self._hover_key == "next"
            self._paint_button(
                painter,
                next_rect,
                icon="arrow-right",
                disabled=next_disabled,
                hovered=next_hover,
            )
        for kind, value, rect in geom["pagers"]:
            if kind == "page":
                selected = value == self._current_page
                disabled = not enabled
                hovered = not disabled and self._hover_key == f"page:{value}"
                self._paint_button(
                    painter,
                    rect,
                    text=str(value),
                    disabled=disabled,
                    hovered=hovered,
                    selected=selected,
                )
            else:
                more_key = f"more:{value}"
                hovered = enabled and self._hover_key == more_key
                icon_name = ("arrow-left" if value < 0 else "arrow-right") if hovered else "more"
                self._paint_button(
                    painter,
                    rect,
                    icon=icon_name,
                    disabled=not enabled,
                    hovered=hovered,
                )
        if geom.get("total") is not None:
            draw_text(
                painter,
                geom["total"],
                geom["total_text"],
                self._font(400),
                self.color("TextRegular" if enabled else "TextDisabled"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            )
        jumper = geom.get("jumper")
        if jumper is not None:
            text_color = self.color("TextRegular" if enabled else "TextDisabled")
            draw_text(
                painter,
                jumper["goto"],
                jumper["goto_text"],
                self._font(400),
                text_color,
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            )
            draw_text(
                painter,
                jumper["page"],
                jumper["page_text"],
                self._font(400),
                text_color,
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            )
        sizes = geom.get("sizes")
        if sizes is not None:
            rect = sizes["rect"]
            hovered = enabled and self._hover_key == "sizes"
            bw = float(self.token("ElPaginationBorderWidth")[0])
            radius = float(self.token("ElPaginationRadius"))
            if not enabled:
                bg = self.color("DisabledBg")
                border = self.color("DisabledBorder")
                fg = self.color("DisabledText")
            else:
                bg = self.color("BgBase")
                border = self.color("Primary" if hovered else "Border")
                fg = self.color("TextRegular")
            paint_box(painter, rect, bg=bg, border=border, border_width=bw, radius=radius)
            pad = self._hpad()
            icon = self._icon_size()
            gap = self._gap()
            arrow_rect = QRectF(
                rect.right() - pad[2] - icon,
                rect.center().y() - icon / 2.0,
                icon,
                icon,
            )
            ElIcons.paint(
                painter,
                arrow_rect,
                "arrow-down",
                self.color("TextDisabled" if not enabled else "TextSecondary"),
            )
            text_rect = QRectF(
                rect.left() + pad[0],
                rect.top(),
                max(0.0, arrow_rect.left() - gap - rect.left() - pad[0]),
                rect.height(),
            )
            draw_text(
                painter,
                text_rect,
                sizes["text"],
                self._font(400),
                fg,
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )


# ── 滚动区域解析公共辅助 ───────────────────────────────────────────────────
def _find_scroll_area(widget) -> QAbstractScrollArea | None:
    """从控件自身 / 祖先 / 子树中寻找可监听的 QAbstractScrollArea（或具备 verticalScrollBar 的对象）。"""
    if widget is None:
        return None
    if isinstance(widget, QAbstractScrollArea) or hasattr(widget, "verticalScrollBar"):
        return widget
    node = widget.parentWidget() if isinstance(widget, QWidget) else None
    while node is not None:
        if isinstance(node, QAbstractScrollArea) or hasattr(node, "verticalScrollBar"):
            return node
        node = node.parentWidget()
    if isinstance(widget, QWidget):
        found = widget.findChild(QAbstractScrollArea)
        if found is not None:
            return found
    return None


def _resolve_scroll_area(widget, target=None) -> QAbstractScrollArea | None:
    """优先使用显式 ``target``，否则从控件自身 / 父级 / 子树寻找滚动区域。"""
    if target is not None:
        if isinstance(target, QAbstractScrollArea) or hasattr(target, "verticalScrollBar"):
            return target
        if isinstance(target, QWidget):
            found = _find_scroll_area(target)
            if found is not None:
                return found
    found = _find_scroll_area(widget)
    if found is not None:
        return found
    parent = widget.parentWidget() if isinstance(widget, QWidget) else None
    if parent is not None:
        return parent.findChild(QAbstractScrollArea)
    return None


# ── 7. ElBacktop ───────────────────────────────────────────────────────────
class ElBacktop(ElWidget):
    """返回顶部按钮（对应 ``ElBacktop`` / ``el-backtop``）。

    固定在父窗口 / 容器右下角（偏移取组件令牌 ``ElBacktopMargin``，可被 ``right`` / ``bottom`` 覆盖）。
    监听目标滚动区域（``target`` 或父级 / 父窗口内的 ``QScrollArea``）的垂直滚动条；
    滚动值达到 ``visibility_height`` 后显示，点击把滚动条置 0 并发出 ``clicked``。
    若找不到可监听的滚动条，按钮保持可见且仍可点击。

    信号：
        - ``clicked()``：点击按钮时发出（无参数）。
    """

    def __init__(
        self,
        visibility_height: int = 200,
        target=None,
        right: float | None = None,
        bottom: float | None = None,
        *,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self.clicked = ElSignal()
        self._visibility_height = max(0, int(visibility_height))
        self._target = target
        self._right_override = None if right is None else float(right)
        self._bottom_override = None if bottom is None else float(bottom)
        self._scroll_area = None
        self._bound_bar = None
        self._scroll_value = 0
        self._apply_size()
        self._apply_shadow()
        self.setCursor(Qt.CursorShape.PointingHandCursor)
        if parent is not None:
            parent.installEventFilter(self)
            self._reposition()
        self._bind_scroll()

    # -- 属性 -------------------------------------------------------------
    @property
    def visibility_height(self) -> int:
        """滚动超过该像素值后显示按钮。"""
        return self._visibility_height

    @visibility_height.setter
    def visibility_height(self, value: int) -> None:
        self._visibility_height = max(0, int(value))
        self._on_scroll_changed(self._scroll_value)

    @property
    def target(self):
        """监听的滚动目标（``QAbstractScrollArea`` / 具备 ``verticalScrollBar`` 的对象，或 ``None``）。"""
        return self._target

    @target.setter
    def target(self, value) -> None:
        self._target = value
        self._bind_scroll()

    @property
    def right(self) -> float:
        """距父容器右边缘的偏移。"""
        if self._right_override is not None:
            return self._right_override
        return float(self.token("ElBacktopMargin")[2])

    @right.setter
    def right(self, value: float | None) -> None:
        self._right_override = None if value is None else float(value)
        self._reposition()

    @property
    def bottom(self) -> float:
        """距父容器下边缘的偏移。"""
        if self._bottom_override is not None:
            return self._bottom_override
        return float(self.token("ElBacktopMargin")[3])

    @bottom.setter
    def bottom(self, value: float | None) -> None:
        self._bottom_override = None if value is None else float(value)
        self._reposition()

    # -- 尺寸 / 外观 ------------------------------------------------------
    def _apply_size(self) -> None:
        side = float(self.token("ElBacktopSize"))
        size = max(1, int(round(side)))
        if self.width() != size or self.height() != size:
            self.setFixedSize(size, size)

    def _apply_shadow(self) -> None:
        spec = self.token("ElBacktopShadow")
        if not isinstance(spec, dict):
            return
        effect = QGraphicsDropShadowEffect(self)
        effect.setBlurRadius(float(spec.get("blur", 0.0)))
        effect.setOffset(0.0, float(spec.get("depth", 0.0)))
        color = spec.get("color")
        if color is not None:
            effect.setColor(
                QColor(
                    int(color.r),
                    int(color.g),
                    int(color.b),
                    int(round(float(spec.get("opacity", 0.12)) * 255)),
                )
            )
        self.setGraphicsEffect(effect)

    def _on_theme_changed(self) -> None:
        self._apply_size()
        self._apply_shadow()
        super()._on_theme_changed()

    def sizeHint(self) -> QSize:  # noqa: N802
        side = max(1, int(round(float(self.token("ElBacktopSize")))))
        return QSize(side, side)

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        return self.sizeHint()

    # -- 滚动绑定 / 定位 --------------------------------------------------
    def _bind_scroll(self) -> None:
        if self._bound_bar is not None:
            try:
                self._bound_bar.valueChanged.disconnect(self._on_scroll_changed)
            except (RuntimeError, TypeError):
                pass
            self._bound_bar = None
        area = _resolve_scroll_area(self, self._target)
        self._scroll_area = area
        bar = None
        if area is not None and hasattr(area, "verticalScrollBar"):
            bar = area.verticalScrollBar()
        if bar is None:
            self._scroll_value = 0
            self._apply_visibility(True)
            return
        self._bound_bar = bar
        bar.valueChanged.connect(self._on_scroll_changed)
        self._scroll_value = int(bar.value())
        self._on_scroll_changed(int(bar.value()))

    def _on_scroll_changed(self, value) -> None:
        self._scroll_value = int(value)
        self._apply_visibility(self._scroll_value >= self._visibility_height)

    def _apply_visibility(self, visible: bool) -> None:
        if visible:
            if self.isVisible() or self.parentWidget() is not None:
                self.setVisible(True)
        else:
            self.setVisible(False)

    def _reposition(self) -> None:
        parent = self.parentWidget()
        if parent is None:
            return
        x = float(parent.width()) - float(self.width()) - self.right
        y = float(parent.height()) - float(self.height()) - self.bottom
        self.move(max(0, int(round(x))), max(0, int(round(y))))
        self.raise_()

    def eventFilter(self, obj, event) -> bool:  # noqa: N802
        if obj is self.parentWidget() and event.type() == QEvent.Type.Resize:
            self._reposition()
        return super().eventFilter(obj, event)

    def showEvent(self, event) -> None:  # noqa: N802
        super().showEvent(event)
        area = _resolve_scroll_area(self, self._target)
        if area is not self._scroll_area or (self._bound_bar is None and area is not None):
            self._bind_scroll()
        self._reposition()

    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        radius = float(self.token("ElBacktopRadius"))
        bg = self.color("PrimaryLight9") if self._hover else self.color("BgBase")
        border = self.color("Primary" if self._hover else "BorderLight")
        bw = _hairline(self) if self._hover else 0.0
        paint_box(painter, rect, bg=bg, border=border, border_width=bw, radius=radius)
        icon_size = float(self.token("ElBacktopIconSize"))
        icon_rect = QRectF(
            rect.center().x() - icon_size / 2.0,
            rect.center().y() - icon_size / 2.0,
            icon_size,
            icon_size,
        )
        ElIcons.paint(painter, icon_rect, "caret-top", self.color("Primary"))

    # -- 交互 -------------------------------------------------------------
    def click(self) -> None:
        """执行返回顶部动作：滚动条置 0 并发出 ``clicked``。"""
        if self._bound_bar is not None:
            self._bound_bar.setValue(0)
        self._apply_visibility(False if self._bound_bar is not None else True)
        self.clicked.emit()

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton and self.rect().contains(event.position().toPoint()):
            self.click()
            event.accept()
            return
        super().mouseReleaseEvent(event)


# ── 8. ElAnchor ────────────────────────────────────────────────────────────
class ElAnchorLink:
    """锚点链接数据（``href`` 如 ``"#section"``，``title`` 为显示文本）。"""

    def __init__(self, href: str, title: str = "") -> None:
        self.href = str(href)
        self.title = str(title) if title != "" else self.href

    def __repr__(self) -> str:
        return f"ElAnchorLink({self.href!r}, {self.title!r})"


class ElAnchor(ElWidget):
    """锚点导航（对应 ``ElAnchor`` / ``el-anchor``，简化版）。

    纵向排列锚点链接，左侧绘制基础竖线与当前活动指示条（主色）。点击链接后更新
    ``active_href``、发出 ``changed(href)``，并在 ``content`` 容器中查找 ``id`` 对应的控件滚动到可见。

    信号：
        - ``changed(href: str)``：点击切换锚点时发出，参数为新的 ``href``。
    """

    def __init__(self, content=None, active_href: str | None = None, *, parent=None) -> None:
        super().__init__(parent)
        self.changed = ElSignal()
        self._content = content
        self._active_href = active_href
        self._links: list[ElAnchorLink] = []
        self._hover_index = -1
        self.setMouseTracking(True)
        self.setSizePolicy(QSizePolicy.Policy.Fixed, QSizePolicy.Policy.Preferred)

    # -- 属性 -------------------------------------------------------------
    @property
    def links(self) -> list[ElAnchorLink]:
        """全部锚点链接（副本）。"""
        return list(self._links)

    @property
    def content(self):
        """用于查找目标控件与滚动区域的容器（``QWidget`` / ``QAbstractScrollArea``）。"""
        return self._content

    @content.setter
    def content(self, value) -> None:
        self._content = value

    @property
    def active_href(self) -> str | None:
        """当前激活的 ``href``（设置时不发信号）。"""
        return self._active_href

    @active_href.setter
    def active_href(self, value) -> None:
        self._active_href = value
        self.update()

    def add_link(self, href: str, title: str = "") -> ElAnchorLink:
        """追加一个锚点链接并返回 :class:`ElAnchorLink`；未显式设置 active 时首个链接默认激活。"""
        link = ElAnchorLink(href, title)
        self._links.append(link)
        if self._active_href is None and len(self._links) == 1:
            self._active_href = link.href
        self.updateGeometry()
        self.update()
        return link

    # -- 度量 / 布局 ------------------------------------------------------
    def _item_height(self) -> float:
        return float(self.token("ElAnchorItemHeight"))

    def _layout_links(self) -> list[QRectF]:
        pad = self.token("ElAnchorPadding")
        width = float(self.width()) if self.width() > 0 else float(self.token("ElAnchorWidth"))
        rect_width = max(0.0, width - pad[0] - pad[2])
        rects: list[QRectF] = []
        y = pad[1]
        item_h = self._item_height()
        for _link in self._links:
            rects.append(QRectF(pad[0], y, rect_width, item_h))
            y += item_h
        return rects

    def sizeHint(self) -> QSize:  # noqa: N802
        pad = self.token("ElAnchorPadding")
        width = float(self.token("ElAnchorWidth"))
        height = pad[1] + pad[3] + len(self._links) * self._item_height()
        return QSize(int(round(width)), max(1, int(round(height))))

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        return QSize(int(round(float(self.token("ElAnchorWidth")))), self.sizeHint().height())

    # -- 交互 -------------------------------------------------------------
    def _index_at(self, pos: QPointF) -> int:
        for index, rect in enumerate(self._layout_links()):
            if rect.contains(pos):
                return index
        return -1

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        index = self._index_at(event.position())
        if index != self._hover_index:
            self._hover_index = index
            self.update()
        self.setCursor(Qt.CursorShape.PointingHandCursor if index >= 0 else Qt.CursorShape.ArrowCursor)
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_index != -1:
            self._hover_index = -1
            self.update()
        self.setCursor(Qt.CursorShape.ArrowCursor)
        super().leaveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton and self.isEnabled():
            index = self._index_at(event.position())
            if 0 <= index < len(self._links):
                link = self._links[index]
                self._active_href = link.href
                self.update()
                self._scroll_to(link.href)
                self.changed.emit(link.href)
                event.accept()
                return
        super().mouseReleaseEvent(event)

    def _scroll_to(self, href: str) -> None:
        target_id = href[1:] if href.startswith("#") else href
        if not target_id:
            return
        root = self._content if isinstance(self._content, QWidget) else self.parentWidget()
        if root is None:
            root = self.window()
        target_widget = None
        if root is not None:
            target_widget = root.findChild(QWidget, target_id)
            if target_widget is None:
                target_widget = root.window().findChild(QWidget, target_id)
        if target_widget is None:
            return
        area = _resolve_scroll_area(target_widget, self._content)
        if area is None:
            area = _resolve_scroll_area(self, self._content)
        if area is None:
            return
        if hasattr(area, "ensureWidgetVisible"):
            try:
                area.ensureWidgetVisible(target_widget, 0, 0)
                return
            except (RuntimeError, TypeError):
                pass
        if hasattr(area, "verticalScrollBar") and hasattr(area, "viewport"):
            bar = area.verticalScrollBar()
            offset = target_widget.mapTo(area.viewport(), QPoint(0, 0)).y()
            bar.setValue(int(bar.value()) + int(offset))

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        pad = self.token("ElAnchorPadding")
        indicator_w = float(self.token("ElAnchorIndicatorWidth"))
        border_w = float(self.token("ElAnchorBorderThickness")[0])
        item_radius = float(self.token("ElAnchorItemRadius"))
        item_pad = self.token("ElAnchorItemPadding")
        font_normal = self.make_font("ElAnchorItemFontSize", 400)
        font_active = self.make_font("ElAnchorItemFontSize", 500)
        if border_w > 0.0:
            painter.setPen(QPen(to_qcolor(self.color("BorderLight")), border_w))
            painter.drawLine(
                QPointF(border_w / 2.0, pad[1]),
                QPointF(border_w / 2.0, rect.bottom() - pad[3]),
            )
        rects = self._layout_links()
        active_index = -1
        for index, link in enumerate(self._links):
            if link.href == self._active_href:
                active_index = index
                break
        for index, (link, item_rect) in enumerate(zip(self._links, rects)):
            active = index == active_index
            hovered = index == self._hover_index
            if hovered and not active:
                paint_box(
                    painter,
                    item_rect,
                    bg=self.color("FillLight"),
                    border=None,
                    border_width=0.0,
                    radius=item_radius,
                )
            if not self.isEnabled():
                fg = self.color("TextDisabled")
            elif active or hovered:
                fg = self.color("Primary")
            else:
                fg = self.color("TextRegular")
            draw_text(
                painter,
                item_rect.adjusted(item_pad[0], item_pad[1], -item_pad[2], -item_pad[3]),
                link.title,
                font_active if active else font_normal,
                fg,
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
        if 0 <= active_index < len(rects):
            active_rect = rects[active_index]
            indicator = QRectF(0.0, active_rect.top(), indicator_w, active_rect.height())
            painter.fillPath(
                rounded_path(indicator, min(item_radius, indicator_w / 2.0)),
                to_qcolor(self.color("Primary")),
            )


# ── 9. ElAffix ─────────────────────────────────────────────────────────────
class ElAffix(ElWidget):
    """固钉容器（对应 ``ElAffix`` / ``el-affix``，简化实现）。

    作为占位容器（可通过 :meth:`add` / :meth:`set_content` 放置内容）；监听 ``target``
    （或父级滚动区域）的垂直滚动与父容器尺寸变化：当元素在视口中的顶部位置小于 ``offset``
    时进入固定态（``is_fixed=True``），贴合到滚动视口顶部并提升堆叠，同时发出 ``changed(True)``；
    滚回后恢复原位置并发出 ``changed(False)``。无滚动区域时按自身在父容器中的 ``y`` 与
    ``offset`` 比较。``z_index`` 为保留属性，固定时会调用 ``raise_()`` 提升。

    信号：
        - ``changed(fixed: bool)``：固定状态变化时发出，参数为新的固定状态。
    """

    def __init__(
        self,
        offset: float = 0.0,
        target=None,
        z_index: int = 100,
        *,
        content=None,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self.changed = ElSignal()
        self._offset = float(offset or 0.0)
        self._target = target
        self._z_index = int(z_index)
        self._fixed = False
        self._updating = False
        self._has_base = False
        self._base_geometry = QRect()
        self._scroll_area = None
        self._bound_bar = None
        self._layout = QVBoxLayout(self)
        self._layout.setContentsMargins(0, 0, 0, 0)
        self._layout.setSpacing(0)
        self.setSizePolicy(QSizePolicy.Policy.Preferred, QSizePolicy.Policy.Fixed)
        if content is not None:
            self.set_content(content)
        if parent is not None:
            parent.installEventFilter(self)
        self._bind_scroll()

    # -- 属性 -------------------------------------------------------------
    @property
    def offset(self) -> float:
        """触发固定 / 固定后距视口顶部的偏移（像素）。"""
        return self._offset

    @offset.setter
    def offset(self, value: float) -> None:
        self._offset = float(value or 0.0)
        self.update_fixed()
        self.update()

    @property
    def target(self):
        """监听的滚动目标（``QAbstractScrollArea`` / 具备 ``verticalScrollBar`` 的对象，或 ``None``）。"""
        return self._target

    @target.setter
    def target(self, value) -> None:
        self._unbind_scroll()
        self._target = value
        self._bind_scroll()
        self.update_fixed()

    @property
    def z_index(self) -> int:
        """堆叠层级（保留属性；固定时通过 ``raise_()`` 提升）。"""
        return self._z_index

    @z_index.setter
    def z_index(self, value: int) -> None:
        self._z_index = int(value)
        if self._fixed:
            self.raise_()

    @property
    def is_fixed(self) -> bool:
        """当前是否处于固定态。"""
        return self._fixed

    @property
    def fixed(self) -> bool:
        """``is_fixed`` 的别名。"""
        return self._fixed

    # -- 内容 -------------------------------------------------------------
    def add(self, widget: QWidget) -> QWidget:
        """向占位容器添加内容控件。"""
        self._layout.addWidget(widget)
        self.updateGeometry()
        return widget

    def set_content(self, content) -> QWidget | None:
        """替换容器内容（接受 ``QWidget``、字符串或 ``None``）。"""
        while self._layout.count():
            item = self._layout.takeAt(0)
            old = item.widget()
            if old is not None:
                old.setParent(None)
        if content is None:
            self.updateGeometry()
            return None
        widget = _as_content_widget(content, self)
        if widget is None:
            self.updateGeometry()
            return None
        widget.setParent(self)
        self._layout.addWidget(widget)
        self.updateGeometry()
        return widget

    def sizeHint(self) -> QSize:  # noqa: N802
        hint = self._layout.sizeHint()
        if hint.width() > 0 and hint.height() > 0:
            return hint
        height = float(self.token("ElControlHeightDefault"))
        return QSize(int(round(height * 3.0)), int(round(height)))

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        hint = self._layout.minimumSize()
        if hint.width() > 0 and hint.height() > 0:
            return hint
        return QSize(1, 1)

    # -- 滚动绑定 ---------------------------------------------------------
    def _bind_scroll(self) -> None:
        self._unbind_scroll()
        area = _resolve_scroll_area(self, self._target)
        self._scroll_area = area
        if area is not None and hasattr(area, "verticalScrollBar"):
            bar = area.verticalScrollBar()
            bar.valueChanged.connect(self._on_scroll_changed)
            self._bound_bar = bar

    def _unbind_scroll(self) -> None:
        if self._bound_bar is not None:
            try:
                self._bound_bar.valueChanged.disconnect(self._on_scroll_changed)
            except (RuntimeError, TypeError):
                pass
            self._bound_bar = None
        self._scroll_area = None

    def _on_scroll_changed(self, _value) -> None:
        self.update_fixed()

    def _inside_scroll_content(self) -> bool:
        area = self._scroll_area
        if area is None:
            return False
        viewport = area.viewport() if hasattr(area, "viewport") else None
        content = area.widget() if hasattr(area, "widget") else None
        node = self.parentWidget()
        while node is not None:
            if node is viewport or node is content or node is area:
                return True
            node = node.parentWidget()
        return False

    def update_fixed(self) -> None:
        """重新计算固定状态（滚动 / 尺寸变化时自动调用，也可手动触发）。"""
        if self._updating:
            return
        self._updating = True
        try:
            if not self._fixed:
                self._base_geometry = self.geometry()
                self._has_base = True
            base = self._base_geometry
            area = self._scroll_area
            bar = self._bound_bar
            inside = self._inside_scroll_content()
            scroll = float(bar.value()) if (inside and bar is not None) else 0.0
            virtual_y = float(base.y()) - scroll
            fixed = virtual_y < self._offset
            if fixed:
                target_x = base.x()
                if inside and bar is not None:
                    target_y = int(round(scroll + self._offset))
                else:
                    target_y = int(round(self._offset))
                if fixed != self._fixed:
                    self._fixed = True
                    self.move(target_x, target_y)
                    self.raise_()
                    self.update()
                    self.changed.emit(True)
                elif self.x() != target_x or self.y() != target_y:
                    self.move(target_x, target_y)
                    self.raise_()
            else:
                if self._fixed:
                    self._fixed = False
                    self.setGeometry(base)
                    self.update()
                    self.changed.emit(False)
        finally:
            self._updating = False

    def eventFilter(self, obj, event) -> bool:  # noqa: N802
        if obj is self.parentWidget() and event.type() == QEvent.Type.Resize:
            self.update_fixed()
        return super().eventFilter(obj, event)

    def showEvent(self, event) -> None:  # noqa: N802
        super().showEvent(event)
        area = _resolve_scroll_area(self, self._target)
        if area is not self._scroll_area and not self._fixed:
            self._bind_scroll()
        self.update_fixed()

    def moveEvent(self, event) -> None:  # noqa: N802
        super().moveEvent(event)
        if not self._fixed and not self._updating:
            self.update_fixed()

    def resizeEvent(self, event) -> None:  # noqa: N802
        super().resizeEvent(event)
        if not self._fixed and not self._updating:
            self.update_fixed()

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        radius = float(self.token("ElCornerRadiusBase"))
        bw = _hairline(self)
        if self._fixed:
            bg = self.color("BgBase")
            border = self.color("BorderLight")
        else:
            bg = self.color("FillLight")
            border = self.color("BorderLight")
        paint_box(painter, rect, bg=bg, border=border, border_width=bw, radius=radius)


