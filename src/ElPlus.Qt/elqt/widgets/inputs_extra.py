"""M4 高级录入组件：ElCascader、ElTreeSelect、ElUpload、ElTransfer、ElColorPicker、ElInputTag。

所有控件均为 ElWidget 自绘实现，外观只引用 ElTheme 令牌与语义配色，
浮层统一通过 :class:`elqt.overlay.ElOverlay` 创建（不使用原生对话框 / 独立 Window）。
"""

from __future__ import annotations

import os
from dataclasses import dataclass
from typing import Any, Callable, Iterable

from PySide6.QtCore import QEvent, QPointF, QRectF, QSize, Qt
from PySide6.QtGui import QColor, QFontMetricsF, QLinearGradient, QPainter, QPalette, QPen
from PySide6.QtWidgets import QFileDialog, QLineEdit, QSizePolicy

from .._signal import ElSignal
from ..color import ElColor
from ..enums import ElOverlayPlacement
from ..icons import ElIcons
from ..overlay import ElOverlay
from ..painting import draw_text, paint_box, rounded_path, to_qcolor
from ..theme import ElTheme
from ..widget_base import ElWidget


# ---------------------------------------------------------------------------
# 公共辅助
# ---------------------------------------------------------------------------

#: 不透明 alpha 值（颜色通道位宽 8 位，用于去掉 alpha 通道时补齐 255）。
_ALPHA_OPAQUE = 255


def _clamp(value: float, lo: float, hi: float) -> float:
    return lo if value < lo else hi if value > hi else value


def _parse_hex_color(value) -> ElColor | None:
    """解析 CSS 风格十六进制颜色（``#RGB`` / ``#RRGGBB`` / ``#RRGGBBAA``，alpha 在末尾）。"""
    if isinstance(value, ElColor):
        return value
    if not isinstance(value, str):
        return None
    raw = value.strip().lstrip("#")
    if len(raw) == 6:
        raw = raw + "FF"
    if len(raw) != 8:
        return None
    try:
        r = int(raw[0:2], 16)
        g = int(raw[2:4], 16)
        b = int(raw[4:6], 16)
        a = int(raw[6:8], 16)
    except ValueError:
        return None
    return ElColor(a, r, g, b)


def _format_hex_color(color: ElColor, include_alpha: bool = False) -> str:
    """格式化 CSS 风格十六进制字符串（``#RRGGBB`` 或 ``#RRGGBBAA``）。"""
    if include_alpha:
        return f"#{color.r:02X}{color.g:02X}{color.b:02X}{color.a:02X}"
    return f"#{color.r:02X}{color.g:02X}{color.b:02X}"


# ---------------------------------------------------------------------------
# ElCascader
# ---------------------------------------------------------------------------


class _CascaderNode:
    """级联选择器节点（label / value / children / disabled）。"""

    __slots__ = ("label", "value", "children", "disabled", "parent", "level")

    def __init__(self, label, value, children=None, disabled: bool = False, parent=None, level: int = 0) -> None:
        self.label = str(label)
        self.value = value
        self.children: list["_CascaderNode"] = list(children or [])
        self.disabled = bool(disabled)
        self.parent = parent
        self.level = level

    @property
    def is_leaf(self) -> bool:
        return not self.children

    def __repr__(self) -> str:
        return f"_CascaderNode({self.label!r}, {self.value!r}, children={len(self.children)})"


def _coerce_cascader_node(item, parent=None, level: int = 0) -> _CascaderNode:
    """把 dict / tuple / list / 标量归一化为级联节点。"""
    if isinstance(item, _CascaderNode):
        node = item
        node.parent = parent
        node.level = level
        for child in node.children:
            _set_cascader_level(child, node, level + 1)
        return node
    children_raw = []
    disabled = False
    if isinstance(item, dict):
        label = item.get("label", item.get("value", ""))
        value = item.get("value", label)
        children_raw = item.get("children") or []
        disabled = bool(item.get("disabled", False))
    elif isinstance(item, (tuple, list)):
        if not item:
            label, value = "", ""
        else:
            label = item[0]
            value = item[1] if len(item) > 1 else label
            if len(item) > 2 and item[2] is not None:
                if isinstance(item[2], bool):
                    disabled = item[2]
                    if len(item) > 3:
                        children_raw = item[3] or []
                else:
                    children_raw = item[2]
                    if len(item) > 3:
                        disabled = bool(item[3])
    else:
        label = str(item)
        value = item
    node = _CascaderNode(label, value, disabled=disabled, parent=parent, level=level)
    node.children = [_coerce_cascader_node(child, node, level + 1) for child in (children_raw or [])]
    return node


def _set_cascader_level(node: _CascaderNode, parent, level: int) -> None:
    node.parent = parent
    node.level = level
    for child in node.children:
        _set_cascader_level(child, node, level + 1)


def _walk_cascader(nodes: list[_CascaderNode], path_nodes=None, path_values=None):
    """深度优先遍历，产出 (节点, 节点路径, 值路径)。"""
    path_nodes = list(path_nodes or [])
    path_values = list(path_values or [])
    for node in nodes:
        nodes_path = path_nodes + [node]
        values_path = path_values + [node.value]
        yield node, nodes_path, values_path
        if node.children:
            yield from _walk_cascader(node.children, nodes_path, values_path)


class _CascaderPanel(ElOverlay):
    """ElCascader 的下拉面板：多列级联菜单 + 可选的搜索过滤结果。"""

    _padding_token = "ElCascaderDropdownPadding"
    _radius_token = "ElCascaderRadius"

    def __init__(self, owner: "ElCascader") -> None:
        super().__init__(
            placement=ElOverlayPlacement.BOTTOM_START,
            offset=float(ElTheme.token("ElCascaderDropdownOffset")),
            show_arrow=False,
        )
        self._owner = owner
        self._hover: tuple | None = None
        self._scroll = 0.0
        self._option_rects: list[tuple[QRectF, int, int, list[_CascaderNode]]] = []
        self._result_rects: list[tuple[QRectF, int, list[_CascaderNode]]] = []
        self._list_rect = QRectF()
        self._line: QLineEdit | None = None
        self._syncing_line = False
        self._setup_search_line()

    def _setup_search_line(self) -> None:
        """按当前 ``filterable`` 创建 / 移除内嵌搜索框。"""
        if self._line is not None:
            self._line.hide()
            self._line.deleteLater()
            self._line = None
        if not self._owner.filterable:
            return
        line = QLineEdit(self)
        line.setFrame(False)
        line.setPlaceholderText(self._owner.locale().text("el.common.searchPlaceholder", "请输入搜索内容"))
        line.textChanged.connect(self._on_search_edited)
        self._line = line
        self._sync_line_style()
        self._layout_line()

    # -- 布局辅助 ---------------------------------------------------------
    def _content_rect(self) -> QRectF:
        surface = self._surface_rect()
        pad = self._content_padding()
        return QRectF(
            surface.left() + pad[0],
            surface.top() + pad[1],
            max(0.0, surface.width() - pad[0] - pad[2]),
            max(0.0, surface.height() - pad[1] - pad[3]),
        )

    def _option_height(self) -> float:
        return float(ElTheme.token("ElCascaderOptionHeight"))

    def _columns(self) -> list[list[_CascaderNode]]:
        owner = self._owner
        if owner.filterable and owner._filter_text.strip():
            return []
        if not owner.show_all_levels:
            nodes = owner._options
            if owner._active_nodes:
                last = owner._active_nodes[-1]
                if last.children:
                    nodes = last.children
            return [nodes]
        columns: list[list[_CascaderNode]] = []
        nodes = owner._options
        index = 0
        while True:
            columns.append(nodes)
            if index < len(owner._active_nodes):
                node = owner._active_nodes[index]
                if node.children:
                    nodes = node.children
                    index += 1
                    continue
            break
        return columns

    def _filter_results(self) -> list[tuple[list[_CascaderNode], list[Any]]]:
        owner = self._owner
        query = owner._filter_text.strip().lower()
        if not query:
            return []
        results: list[tuple[list[_CascaderNode], list[Any]]] = []
        for node, pnodes, pvals in _walk_cascader(owner._options):
            if not node.is_leaf:
                continue
            labels = [n.label for n in pnodes]
            full = owner.separator.join(labels).lower()
            if query in full or any(query in label.lower() for label in labels):
                results.append((pnodes, pvals))
        return results

    def _max_content_height(self) -> float:
        pad = self._content_padding()
        return max(
            1.0,
            float(ElTheme.token("ElCascaderDropdownMaxHeight")) - pad[1] - pad[3],
        )

    # -- ElOverlay 接口 ---------------------------------------------------
    def _desired_width(self) -> float | None:
        pad = self._content_padding()
        menu_w = max(
            float(ElTheme.token("ElCascaderMenuWidth")),
            float(ElTheme.token("ElCascaderMenuMinWidth")),
        )
        div_w = float(ElTheme.token("ElCascaderMenuDividerWidth"))
        query = self._owner._filter_text.strip() if self._owner.filterable else ""
        if query:
            body_w = menu_w
        else:
            columns = self._columns()
            count = max(1, len(columns))
            body_w = count * menu_w + (count - 1) * div_w
        if self._owner.filterable:
            body_w = max(body_w, float(ElTheme.token("ElCascaderSearchPanelWidth")))
        return pad[0] + pad[2] + body_w

    def body_size_hint(self) -> QSize:
        option_h = self._option_height()
        pad = self._content_padding()
        max_content = self._max_content_height()
        search_h = option_h if self._owner.filterable else 0.0
        gap = float(ElTheme.token("ElCascaderOptionGap")[0]) if self._owner.filterable else 0.0
        query = self._owner._filter_text.strip() if self._owner.filterable else ""
        if query:
            rows = len(self._filter_results())
            list_h = rows * option_h if rows else option_h
        else:
            columns = self._columns()
            max_rows = max((len(col) for col in columns), default=0)
            list_h = max_rows * option_h if max_rows else option_h
        height = search_h + gap + list_h
        height = min(height, max_content)
        return QSize(int(round(float(ElTheme.token("ElCascaderMenuWidth")))), max(1, int(round(height))))

    def show_at(self, anchor=None) -> None:
        super().show_at(anchor)
        self._layout_line()
        self.update()

    def resizeEvent(self, event) -> None:  # noqa: N802
        super().resizeEvent(event)
        self._layout_line()

    # -- 搜索框 -----------------------------------------------------------
    def _layout_line(self) -> None:
        if self._line is None:
            return
        content = self._content_rect()
        if content.width() <= 0 or content.height() <= 0:
            return
        option_h = self._option_height()
        self._line.setGeometry(
            int(round(content.left())),
            int(round(content.top())),
            max(1, int(round(content.width()))),
            max(1, int(round(option_h))),
        )

    def _sync_line_style(self) -> None:
        line = getattr(self, "_line", None)
        if line is None:
            return
        owner = self._owner
        font = owner.make_font("ElCascaderOptionFontSize", 400)
        line.setFont(font)
        palette = line.palette()
        palette.setColor(QPalette.ColorRole.PlaceholderText, to_qcolor(owner.color("TextPlaceholder")))
        palette.setColor(QPalette.ColorRole.Text, to_qcolor(owner.color("TextRegular")))
        line.setPalette(palette)
        pad = owner.token("ElCascaderOptionPadding")
        radius = float(owner.token("ElCascaderOptionRadius"))
        border_w = float(owner.token("ElCascaderBorderWidth")[0])
        line.setStyleSheet(
            "QLineEdit {"
            f" background: {owner.color('BgBase').to_hex()};"
            f" border: {border_w:.1f}px solid {owner.color('Border').to_hex()};"
            f" border-radius: {radius:.1f}px;"
            f" padding-left: {pad[0]:.1f}px; padding-right: {pad[2]:.1f}px;"
            f" color: {owner.color('TextRegular').to_hex()};"
            f" selection-background-color: {owner.color('PrimaryLight5').to_hex()};"
            f" selection-color: {owner.color('TextPrimary').to_hex()};"
            " }"
        )
        line.setPlaceholderText(owner.locale().text("el.common.searchPlaceholder", "请输入搜索内容"))

    def _refresh(self) -> None:
        self._sync_line_style()
        super()._refresh()

    def set_search_text(self, text: str) -> None:
        """程序化设置搜索框文本（不触发过滤回调）。"""
        self._syncing_line = True
        try:
            if self._line is not None:
                self._line.setText(str(text or ""))
        finally:
            self._syncing_line = False

    def _on_search_edited(self, text: str) -> None:
        if self._syncing_line:
            return
        self._owner._filter_text = str(text or "")
        self._scroll = 0.0
        self._hover = None
        self.updateGeometry()
        if self.isVisible():
            self._reposition()
        self._layout_line()
        self.update()

    # -- 绘制 -------------------------------------------------------------
    def _paint_empty(self, painter: QPainter, rect: QRectF, text: str) -> None:
        owner = self._owner
        draw_text(
            painter,
            rect,
            text,
            owner.make_font("ElCascaderEmptyFontSize", 400),
            owner.color("TextSecondary"),
            align=Qt.AlignmentFlag.AlignCenter,
        )

    def paint_body(self, painter: QPainter, content: QRectF) -> None:
        owner = self._owner
        option_h = self._option_height()
        option_pad = owner.token("ElCascaderOptionPadding")
        radius = float(owner.token("ElCascaderOptionRadius"))
        gap_x = float(owner.token("ElCascaderOptionGap")[0])
        menu_w = max(
            float(owner.token("ElCascaderMenuWidth")),
            float(owner.token("ElCascaderMenuMinWidth")),
        )
        div_w = float(owner.token("ElCascaderMenuDividerWidth"))
        icon_size = float(owner.token("ElCascaderArrowSize"))
        list_top = content.top()
        if owner.filterable:
            list_top += option_h + gap_x
        list_rect = QRectF(content.left(), list_top, content.width(), max(0.0, content.bottom() - list_top))
        self._list_rect = list_rect
        self._option_rects = []
        self._result_rects = []
        query = owner._filter_text.strip() if owner.filterable else ""

        if query:
            results = self._filter_results()
            if not results:
                self._paint_empty(
                    painter,
                    list_rect,
                    owner.locale().text("el.common.noMatch", "无匹配数据"),
                )
                return
            total = len(results) * option_h
            view_h = list_rect.height()
            self._scroll = _clamp(self._scroll, 0.0, max(0.0, total - view_h))
            painter.save()
            painter.setClipRect(list_rect)
            font = owner.make_font("ElCascaderOptionFontSize", 400)
            for index, (pnodes, pvals) in enumerate(results):
                top = list_rect.top() + index * option_h - self._scroll
                if top + option_h < list_rect.top() or top > list_rect.bottom():
                    continue
                row = QRectF(list_rect.left(), top, list_rect.width(), option_h)
                hovered = self._hover == ("res", index)
                selected = owner._is_path_selected(pvals)
                if hovered:
                    paint_box(painter, row, bg=owner.color("FillLight"), radius=radius)
                color = owner.color("Primary" if selected else "TextRegular")
                text = owner.separator.join(node.label for node in pnodes)
                draw_text(
                    painter,
                    QRectF(row.left() + option_pad[0], row.top(), max(0.0, row.width() - option_pad[0] - option_pad[2]), row.height()),
                    text,
                    owner.make_font("ElCascaderOptionFontSize", 600 if selected else 400),
                    color,
                    align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                    elide=True,
                )
                self._result_rects.append((row, index, pnodes))
            painter.restore()
            return

        columns = self._columns()
        if not columns or not any(columns):
            self._paint_empty(painter, list_rect, owner.locale().text("el.common.noData", "无数据"))
            return
        max_rows = max(len(col) for col in columns)
        total = max_rows * option_h
        view_h = list_rect.height()
        self._scroll = _clamp(self._scroll, 0.0, max(0.0, total - view_h))
        painter.save()
        painter.setClipRect(list_rect)
        x = content.left()
        divider_color = owner.color("BorderLight")
        for col_index, nodes in enumerate(columns):
            if col_index > 0:
                line_x = x - div_w / 2.0
                pen = QPen(to_qcolor(divider_color))
                pen.setWidthF(div_w)
                painter.setPen(pen)
                painter.drawLine(QPointF(line_x, content.top()), QPointF(line_x, content.bottom()))
            for row_index, node in enumerate(nodes):
                top = list_top + row_index * option_h - self._scroll
                if top + option_h < list_top or top > content.bottom():
                    continue
                row = QRectF(x, top, menu_w, option_h)
                path_nodes = owner._active_nodes[: node.level] + [node]
                path_values = [n.value for n in path_nodes]
                selected = owner._is_path_selected(path_values)
                hovered = self._hover == ("col", col_index, row_index) and not node.disabled
                if hovered:
                    paint_box(painter, row, bg=owner.color("FillLight"), radius=radius)
                if node.disabled:
                    color = owner.color("TextDisabled")
                elif selected:
                    color = owner.color("Primary")
                else:
                    color = owner.color("TextRegular")
                row_font = owner.make_font("ElCascaderOptionFontSize", 600 if selected else 400)
                metrics = QFontMetricsF(row_font)
                text_right = row.right() - option_pad[2]
                if node.children:
                    icon_rect = QRectF(
                        text_right - icon_size,
                        row.center().y() - icon_size / 2.0,
                        icon_size,
                        icon_size,
                    )
                    ElIcons.paint(painter, icon_rect, "arrow-right", owner.color("TextPlaceholder"))
                    text_right = icon_rect.left() - gap_x
                elif owner.multiple and selected:
                    icon_rect = QRectF(
                        text_right - icon_size,
                        row.center().y() - icon_size / 2.0,
                        icon_size,
                        icon_size,
                    )
                    ElIcons.paint(painter, icon_rect, "check", owner.color("Primary"))
                    text_right = icon_rect.left() - gap_x
                text_left = row.left() + option_pad[0]
                draw_text(
                    painter,
                    QRectF(text_left, row.top(), max(0.0, text_right - text_left), row.height()),
                    node.label,
                    row_font,
                    color,
                    align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                    elide=True,
                )
                self._option_rects.append((row, col_index, row_index, path_nodes))
            x += menu_w + div_w
        painter.restore()

    # -- 交互 -------------------------------------------------------------
    def _option_at(self, pos: QPointF):
        for row, col_index, row_index, path_nodes in self._option_rects:
            if row.contains(pos):
                return col_index, row_index, path_nodes
        return None

    def _result_at(self, pos: QPointF):
        for row, index, path_nodes in self._result_rects:
            if row.contains(pos):
                return index, path_nodes
        return None

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        pos = event.position()
        hover = None
        option = self._option_at(pos)
        if option is not None:
            hover = ("col", option[0], option[1])
        else:
            result = self._result_at(pos)
            if result is not None:
                hover = ("res", result[0])
        if hover != self._hover:
            self._hover = hover
            self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover is not None:
            self._hover = None
            self.update()
        super().leaveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            pos = event.position()
            option = self._option_at(pos)
            if option is not None:
                _col_index, _row_index, path_nodes = option
                node = path_nodes[-1]
                if not node.disabled:
                    if node.children:
                        self._owner._set_active_path(path_nodes)
                        self._hover = None
                        self._scroll = 0.0
                        self.updateGeometry()
                        self._reposition()
                        self._layout_line()
                        self.update()
                    else:
                        self._owner._select_path(path_nodes)
                        if not self._owner.multiple:
                            self.close_overlay()
                event.accept()
                return
            result = self._result_at(pos)
            if result is not None:
                _index, path_nodes = result
                if not path_nodes[-1].disabled:
                    self._owner._select_path(path_nodes)
                    if not self._owner.multiple:
                        self.close_overlay()
                event.accept()
                return
        super().mouseReleaseEvent(event)

    def wheelEvent(self, event) -> None:  # noqa: N802
        delta = -event.angleDelta().y() / 120.0 * self._option_height()
        if delta:
            self._scroll = max(0.0, self._scroll + delta)
            self.update()
            event.accept()
            return
        super().wheelEvent(event)

    def keyPressEvent(self, event) -> None:  # noqa: N802
        if event.key() == Qt.Key.Key_Escape:
            self.close_overlay()
            event.accept()
            return
        super().keyPressEvent(event)


class ElCascader(ElWidget):
    """级联选择器（对应 ``ElCascader`` / ``el-cascader``）。

    选项为嵌套 dict / tuple / list；支持单选与多选（多选为路径值列表的列表）、
    显示全部层级、标签折叠、清除、搜索过滤与禁用。
    """

    changed = ElSignal()
    cleared = ElSignal()
    visible_changed = ElSignal()

    def __init__(
        self,
        options: Iterable | None = None,
        *,
        value=None,
        placeholder: str | None = None,
        clearable: bool = True,
        disabled: bool = False,
        multiple: bool = False,
        collapse_tags: bool = True,
        max_collapse_tags: int = 1,
        separator: str = " / ",
        show_all_levels: bool = True,
        expand_trigger: str = "Click",
        filterable: bool = False,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._options: list[_CascaderNode] = []
        self._multiple = bool(multiple)
        self._value = [] if self._multiple else None
        self._placeholder = placeholder
        self._clearable = bool(clearable)
        self._disabled_flag = bool(disabled)
        self._collapse_tags = bool(collapse_tags)
        self._max_collapse_tags = max(1, int(max_collapse_tags or 1))
        self._separator = str(separator if separator is not None else " / ")
        self._show_all_levels = bool(show_all_levels)
        self._expand_trigger = str(expand_trigger or "Click")
        self._filterable = bool(filterable)
        self._filter_text = ""
        self._active_nodes: list[_CascaderNode] = []
        self._dropdown: _CascaderPanel | None = None
        self._visible_flag = False
        self._focused = False
        self._hover_clear = False
        self._hit: dict[str, QRectF] = {}
        self._tag_close_rects: list[tuple[QRectF, list[Any]]] = []
        self.setFocusPolicy(Qt.FocusPolicy.StrongFocus)
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Fixed)
        self.setEnabled(not self._disabled_flag)
        if options:
            self.set_options(options)
        if value is not None:
            self.set_value(value, emit=False)

    # -- 选项 -------------------------------------------------------------
    @property
    def options(self) -> list[_CascaderNode]:
        return list(self._options)

    @options.setter
    def options(self, items) -> None:
        self.set_options(items)

    def set_options(self, items: Iterable | None) -> None:
        self._options = [_coerce_cascader_node(item) for item in (items or [])]
        self._active_nodes = []
        self._sync_active_from_value()
        self._refresh_dropdown()
        self._refresh()

    # -- 值 ---------------------------------------------------------------
    @property
    def value(self):
        if self._multiple:
            return [list(path) for path in self._value]
        return list(self._value) if self._value is not None else None

    @value.setter
    def value(self, val) -> None:
        self.set_value(val, emit=False)

    def set_value(self, val, *, emit: bool = True) -> None:
        if self._multiple:
            if val is None:
                new = []
            elif isinstance(val, (list, tuple)):
                new = []
                for item in val:
                    if isinstance(item, (list, tuple)):
                        new.append(list(item))
                    else:
                        new.append([item])
            else:
                new = [[val]]
            changed = new != self._value
            self._value = new
        else:
            if val is None:
                new = None
            elif isinstance(val, (list, tuple)):
                new = list(val) if len(val) else None
            else:
                new = [val]
            changed = new != self._value
            self._value = new
        self._sync_active_from_value()
        self._refresh_dropdown()
        self._refresh()
        if changed and emit:
            self.changed.emit(self.value)

    def _selected_paths_values(self) -> list[list[Any]]:
        if self._multiple:
            return [list(path) for path in self._value]
        return [list(self._value)] if self._value is not None else []

    def _path_labels(self, values) -> list[str]:
        labels: list[str] = []
        current = self._options
        for value in values or []:
            found = None
            for node in current:
                if node.value == value:
                    found = node
                    break
            if found is None:
                return [str(item) for item in (values or [])]
            labels.append(found.label)
            current = found.children
        return labels

    def _selected_path_nodes(self) -> list[tuple[list[Any], list[_CascaderNode]]]:
        wanted = self._selected_paths_values()
        if not wanted:
            return []
        result: list[tuple[list[Any], list[_CascaderNode]]] = []
        for _node, pnodes, pvals in _walk_cascader(self._options):
            if not _node.is_leaf:
                continue
            if any(pvals == path for path in wanted):
                result.append((pvals, pnodes))
        if len(result) == len(wanted):
            return result
        # 值可能指向非叶子或数据尚未加载：仍按值解析标签
        fallback: list[tuple[list[Any], list[_CascaderNode]]] = []
        for path in wanted:
            pnodes: list[_CascaderNode] = []
            current = self._options
            for value in path:
                found = next((n for n in current if n.value == value), None)
                if found is None:
                    break
                pnodes.append(found)
                current = found.children
            if len(pnodes) == len(path):
                fallback.append((list(path), pnodes))
        return fallback

    def _is_path_selected(self, values) -> bool:
        values = list(values or [])
        if self._multiple:
            return any(list(path) == values for path in self._value)
        return self._value is not None and list(self._value) == values

    def _sync_active_from_value(self) -> None:
        paths = self._selected_path_nodes()
        if paths:
            self._active_nodes = list(paths[0][1][:-1])
        else:
            self._active_nodes = []

    @property
    def selected_paths(self) -> list[list[Any]]:
        """当前选中的值路径列表（单选也返回单元素列表）。"""
        return self._selected_paths_values()

    @property
    def display_text(self) -> str:
        paths = self._selected_paths_values()
        if not paths:
            return ""
        texts = [self.separator.join(self._path_labels(path)) for path in paths]
        return ", ".join(texts)

    @property
    def has_selection(self) -> bool:
        if self._multiple:
            return bool(self._value)
        return self._value is not None

    def clear(self) -> None:
        """清空选择并触发 ``cleared`` 与 ``changed``。"""
        if not self.has_selection:
            return
        self._value = [] if self._multiple else None
        self._active_nodes = []
        self._filter_text = ""
        if self._dropdown is not None and self._dropdown._line is not None:
            self._dropdown.set_search_text("")
        self._refresh_dropdown()
        self._refresh()
        self.cleared.emit()
        self.changed.emit(self.value)

    # -- 基本属性 ---------------------------------------------------------
    @property
    def multiple(self) -> bool:
        return self._multiple

    @multiple.setter
    def multiple(self, flag: bool) -> None:
        flag = bool(flag)
        if flag == self._multiple:
            return
        self._multiple = flag
        if flag:
            if self._value is None:
                self._value = []
            elif not isinstance(self._value, list):
                self._value = [[self._value]]
            else:
                self._value = [list(self._value)]
        else:
            if isinstance(self._value, list) and self._value:
                self._value = list(self._value[0])
            else:
                self._value = None
        self._sync_active_from_value()
        self._refresh_dropdown()
        self._refresh()

    @property
    def clearable(self) -> bool:
        return self._clearable

    @clearable.setter
    def clearable(self, flag: bool) -> None:
        self._clearable = bool(flag)
        self._refresh()

    @property
    def placeholder(self) -> str:
        if self._placeholder is not None:
            return self._placeholder
        return self.locale().text("el.select.placeholder", "请选择")

    @placeholder.setter
    def placeholder(self, value: str | None) -> None:
        self._placeholder = value
        self._refresh()

    @property
    def disabled(self) -> bool:
        return not self.isEnabled()

    @disabled.setter
    def disabled(self, flag: bool) -> None:
        self.setEnabled(not bool(flag))
        if not self.isEnabled():
            self.close_dropdown()

    @property
    def collapse_tags(self) -> bool:
        return self._collapse_tags

    @collapse_tags.setter
    def collapse_tags(self, flag: bool) -> None:
        self._collapse_tags = bool(flag)
        self._refresh()

    @property
    def max_collapse_tags(self) -> int:
        return self._max_collapse_tags

    @max_collapse_tags.setter
    def max_collapse_tags(self, count: int) -> None:
        self._max_collapse_tags = max(1, int(count or 1))
        self._refresh()

    @property
    def separator(self) -> str:
        return self._separator

    @separator.setter
    def separator(self, value: str) -> None:
        self._separator = str(value if value is not None else " / ")
        self._refresh()

    @property
    def show_all_levels(self) -> bool:
        return self._show_all_levels

    @show_all_levels.setter
    def show_all_levels(self, flag: bool) -> None:
        self._show_all_levels = bool(flag)
        self._refresh_dropdown()
        self._refresh()

    @property
    def expand_trigger(self) -> str:
        return self._expand_trigger

    @expand_trigger.setter
    def expand_trigger(self, value: str) -> None:
        self._expand_trigger = str(value or "Click")

    @property
    def filterable(self) -> bool:
        return self._filterable

    @filterable.setter
    def filterable(self, flag: bool) -> None:
        flag = bool(flag)
        if flag == self._filterable:
            return
        self._filterable = flag
        self._filter_text = ""
        if self._dropdown is not None:
            self._dropdown._setup_search_line()
        self._refresh_dropdown()
        self._refresh()

    @property
    def invalid(self) -> bool:
        return bool(getattr(self, "_elqt_invalid", False))

    @invalid.setter
    def invalid(self, value: bool) -> None:
        self._elqt_invalid = bool(value)
        self.update()

    def set_invalid(self, value: bool) -> None:
        self.invalid = value

    @property
    def is_dropdown_open(self) -> bool:
        return self._dropdown is not None and self._dropdown.is_open

    # -- 下拉面板 ---------------------------------------------------------
    def _ensure_dropdown(self) -> _CascaderPanel:
        if self._dropdown is None:
            dropdown = _CascaderPanel(self)
            dropdown.closed.connect(self._on_dropdown_closed)
            self._dropdown = dropdown
        return self._dropdown

    def open_dropdown(self) -> None:
        """打开下拉面板。"""
        if not self.isEnabled() or self.is_dropdown_open:
            return
        dropdown = self._ensure_dropdown()
        self._filter_text = ""
        if dropdown._line is not None:
            dropdown.set_search_text("")
        self._sync_active_from_value()
        dropdown._hover = None
        dropdown._scroll = 0.0
        dropdown.updateGeometry()
        dropdown.show_at(self)
        dropdown._layout_line()
        dropdown.update()
        self._visible_flag = True
        self.visible_changed.emit(True)
        self._refresh()

    def close_dropdown(self) -> None:
        """关闭下拉面板。"""
        if self._dropdown is not None and self._dropdown.is_open:
            self._dropdown.close_overlay()
        else:
            self._on_dropdown_closed()

    def toggle_dropdown(self) -> None:
        if self.is_dropdown_open:
            self.close_dropdown()
        else:
            self.open_dropdown()

    def _on_dropdown_closed(self) -> None:
        was_open = self._visible_flag
        self._visible_flag = False
        self._filter_text = ""
        if self._dropdown is not None and self._dropdown._line is not None:
            self._dropdown.set_search_text("")
        if was_open:
            self.visible_changed.emit(False)
        self._refresh()

    def _refresh_dropdown(self) -> None:
        if self._dropdown is not None and self._dropdown.is_open:
            self._dropdown.updateGeometry()
            self._dropdown._reposition()
            self._dropdown._layout_line()
            self._dropdown.update()

    def _set_active_path(self, path_nodes: list[_CascaderNode]) -> None:
        self._active_nodes = list(path_nodes)
        self._refresh_dropdown()

    def _select_path(self, path_nodes: list[_CascaderNode]) -> None:
        if not path_nodes:
            return
        values = [node.value for node in path_nodes]
        if self._multiple:
            selected = self._selected_paths_values()
            if any(path == values for path in selected):
                selected = [path for path in selected if path != values]
            else:
                selected = selected + [values]
            self._value = selected
            self._active_nodes = list(path_nodes[:-1])
            self._refresh_dropdown()
            self._refresh()
            self.changed.emit(self.value)
            return
        changed = self._value != values
        self._value = values
        self._active_nodes = list(path_nodes[:-1])
        self._refresh()
        if changed:
            self.changed.emit(self.value)

    def _remove_path(self, values) -> None:
        if not self._multiple:
            return
        new = [path for path in self._value if path != list(values)]
        if new == self._value:
            return
        self._value = new
        self._refresh_dropdown()
        self._refresh()
        self.changed.emit(self.value)

    # -- 度量与布局 -------------------------------------------------------
    def _height(self) -> float:
        return float(self.token(f"ElCascaderHeight{self.size_variant}"))

    def _font(self):
        return self.make_font(f"ElCascaderFontSize{self.size_variant}", 400)

    def _padding(self):
        return self.token(f"ElCascaderPadding{self.size_variant}")

    def _metrics(self) -> dict:
        font = self._font()
        metrics = QFontMetricsF(font)
        pad = self._padding()
        icon_size = float(self.token("ElCascaderIconSize"))
        icon_gap = float(self.token("ElCascaderIconGap")[0])
        clear_size = float(self.token("ElCascaderClearBoxSize"))
        show_clear = bool(self._clearable and self.has_selection and not self.disabled)
        suffix_w = icon_size + (clear_size + icon_gap if show_clear else 0.0)
        return {
            "font": font,
            "metrics": metrics,
            "pad": pad,
            "icon_size": icon_size,
            "icon_gap": icon_gap,
            "clear_size": clear_size,
            "show_clear": show_clear,
            "suffix_w": suffix_w,
            "height": max(self._height(), metrics.height() + pad[1] + pad[3]),
        }

    def sizeHint(self) -> QSize:  # noqa: N802
        return QSize(220, int(round(self._height())))

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        return QSize(70, int(round(self._height())))

    def _border_color(self):
        if not self.isEnabled():
            return self.color("DisabledBorder")
        if self.invalid:
            return self.color("Danger")
        if self.is_dropdown_open or self._focused:
            return self.color("Primary")
        if self._hover:
            return self.color("TextDisabled")
        return self.color("Border")

    def _build_hit_regions(self, info: dict) -> dict[str, QRectF]:
        regions: dict[str, QRectF] = {"box": QRectF(self.rect())}
        cy = self.height() / 2.0
        arrow_rect = QRectF(
            self.width() - info["pad"][2] - info["icon_size"],
            cy - info["icon_size"] / 2.0,
            info["icon_size"],
            info["icon_size"],
        )
        regions["arrow"] = arrow_rect
        if info["show_clear"]:
            x = arrow_rect.left() - info["icon_gap"] - info["clear_size"]
            regions["clear"] = QRectF(x, cy - info["clear_size"] / 2.0, info["clear_size"], info["clear_size"])
        return regions

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        info = self._metrics()
        rect = QRectF(self.rect())
        radius = float(self.token("ElCascaderRadius"))
        border_width = float(self.token("ElCascaderBorderWidth")[0])
        bg = self.color("DisabledBg") if not self.isEnabled() else self.color("BgBase")
        paint_box(
            painter,
            rect,
            bg=bg,
            border=self._border_color(),
            border_width=border_width,
            radius=radius,
        )
        self._hit = self._build_hit_regions(info)
        self._tag_close_rects = []
        left = info["pad"][0]
        right = self.width() - info["pad"][2] - info["suffix_w"]
        area = QRectF(left, 0.0, max(0.0, right - left), float(self.height()))
        font = info["font"]
        if self._multiple:
            self._paint_tags(painter, area, info)
        else:
            text = self.display_text
            if text:
                draw_text(
                    painter,
                    area,
                    text,
                    font,
                    self.color("TextRegular" if self.isEnabled() else "TextDisabled"),
                    align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                    elide=True,
                )
            else:
                draw_text(
                    painter,
                    area,
                    self.placeholder,
                    font,
                    self.color("TextPlaceholder"),
                    align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                    elide=True,
                )
        if "clear" in self._hit:
            clear_rect = self._hit["clear"]
            color = self.color("TextSecondary" if self._hover_clear else "TextPlaceholder")
            inset = clear_rect.width() * 0.18
            ElIcons.paint(painter, clear_rect.adjusted(inset, inset, -inset, -inset), "circle-close-filled", color)
        arrow_rect = self._hit["arrow"]
        painter.save()
        painter.translate(arrow_rect.center())
        if self.is_dropdown_open:
            painter.rotate(180.0)
        local = QRectF(-arrow_rect.width() / 2.0, -arrow_rect.height() / 2.0, arrow_rect.width(), arrow_rect.height())
        ElIcons.paint(
            painter,
            local,
            "arrow-down",
            self.color("TextSecondary" if not self.isEnabled() else "TextPlaceholder"),
        )
        painter.restore()

    def _paint_tags(self, painter: QPainter, area: QRectF, info: dict) -> None:
        paths = self._selected_path_nodes()
        if not paths:
            draw_text(
                painter,
                area,
                self.placeholder,
                info["font"],
                self.color("TextPlaceholder"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
            return
        tag_font = self.make_font("ElCascaderOptionFontSize", 400)
        metrics = QFontMetricsF(tag_font)
        margin = self.token("ElCascaderTagMargin")
        margin_x = float(margin[2]) if margin[2] > 0 else float(margin[0])
        tag_pad = float(margin[1])
        tag_h = min(area.height() - margin[1] - margin[3], metrics.height() + margin[1] + margin[3])
        close_size = float(self.token("ElCascaderArrowSize"))
        radius = float(self.token("ElCascaderOptionRadius"))
        x = area.left()
        max_right = area.right()
        limit = self._max_collapse_tags if self._collapse_tags else len(paths)
        shown = 0
        for index, (values, pnodes) in enumerate(paths):
            if index >= limit:
                break
            label = pnodes[-1].label if pnodes else self.separator.join(str(v) for v in values)
            text_w = metrics.horizontalAdvance(label)
            tag_w = text_w + tag_pad * 2.0 + close_size
            if x + tag_w > max_right:
                break
            tag_rect = QRectF(x, (self.height() - tag_h) / 2.0, tag_w, tag_h)
            paint_box(
                painter,
                tag_rect,
                bg=self.color("FillLight"),
                border=self.color("BorderLight"),
                border_width=float(self.token("ElCascaderBorderWidth")[0]),
                radius=radius,
            )
            draw_text(
                painter,
                QRectF(tag_rect.left() + tag_pad, tag_rect.top(), text_w + 1.0, tag_rect.height()),
                label,
                tag_font,
                self.color("TextRegular"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
            close_rect = QRectF(
                tag_rect.right() - close_size - tag_pad * 0.5,
                tag_rect.center().y() - close_size / 2.0,
                close_size,
                close_size,
            )
            ElIcons.paint(painter, close_rect, "close", self.color("TextSecondary"))
            self._tag_close_rects.append((close_rect, values))
            x += tag_w + margin_x
            shown += 1
        remaining = len(paths) - shown
        if remaining > 0:
            draw_text(
                painter,
                QRectF(x, area.top(), max(0.0, max_right - x), area.height()),
                f"+{remaining}",
                tag_font,
                self.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            )

    # -- 事件 -------------------------------------------------------------
    def mousePressEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            pos = event.position()
            if not self.isEnabled():
                event.accept()
                return
            if "clear" in self._hit and self._hit["clear"].contains(pos):
                self.clear()
                event.accept()
                return
            for close_rect, values in self._tag_close_rects:
                if close_rect.contains(pos):
                    self._remove_path(values)
                    event.accept()
                    return
            self.setFocus()
            self.toggle_dropdown()
            event.accept()
            return
        super().mousePressEvent(event)

    def keyPressEvent(self, event) -> None:  # noqa: N802
        if not self.isEnabled():
            super().keyPressEvent(event)
            return
        key = event.key()
        if key in (Qt.Key.Key_Down, Qt.Key.Key_Up, Qt.Key.Key_Return, Qt.Key.Key_Enter, Qt.Key.Key_Space):
            if not self.is_dropdown_open:
                self.open_dropdown()
            elif self._dropdown is not None:
                self._dropdown.keyPressEvent(event)
            event.accept()
            return
        if key == Qt.Key.Key_Escape:
            self.close_dropdown()
            event.accept()
            return
        if key == Qt.Key.Key_Delete and self._clearable and self.has_selection:
            self.clear()
            event.accept()
            return
        super().keyPressEvent(event)

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        pos = event.position()
        over_clear = "clear" in self._hit and self._hit["clear"].contains(pos)
        if over_clear != self._hover_clear:
            self._hover_clear = over_clear
            self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_clear:
            self._hover_clear = False
            self.update()
        super().leaveEvent(event)

    def focusInEvent(self, event) -> None:  # noqa: N802
        self._focused = True
        self.update()
        super().focusInEvent(event)

    def focusOutEvent(self, event) -> None:  # noqa: N802
        self._focused = False
        self.update()
        super().focusOutEvent(event)


# ---------------------------------------------------------------------------
# ElTreeSelect
# ---------------------------------------------------------------------------


class _TreeSelectNode:
    """树形下拉节点（label / value / children / disabled）。"""

    __slots__ = ("label", "value", "children", "disabled", "parent", "level")

    def __init__(self, label, value, children=None, disabled: bool = False, parent=None, level: int = 0) -> None:
        self.label = str(label)
        self.value = value
        self.children: list["_TreeSelectNode"] = list(children or [])
        self.disabled = bool(disabled)
        self.parent = parent
        self.level = level

    @property
    def is_leaf(self) -> bool:
        return not self.children

    def __repr__(self) -> str:
        return f"_TreeSelectNode({self.label!r}, {self.value!r}, children={len(self.children)})"


def _coerce_tree_select_node(
    item,
    *,
    props: dict | None,
    node_key: str,
    parent=None,
    level: int = 0,
) -> _TreeSelectNode:
    props = props or {}
    label_field = str(props.get("label") or "label")
    value_field = props.get("value")
    children_field = str(props.get("children") or "children")
    disabled_field = str(props.get("disabled") or "disabled")

    children_raw = []
    disabled = False
    if isinstance(item, _TreeSelectNode):
        node = item
        node.parent = parent
        node.level = level
        for child in node.children:
            _set_tree_level(child, node, level + 1)
        return node
    if isinstance(item, dict):
        label = item.get(label_field, item.get("label", ""))
        if value_field and value_field in item:
            value = item[value_field]
        elif "value" in item:
            value = item["value"]
        elif node_key in item:
            value = item[node_key]
        else:
            value = label
        children_raw = item.get(children_field, item.get("children")) or []
        disabled = bool(item.get(disabled_field, item.get("disabled", False)))
    elif isinstance(item, (tuple, list)):
        if not item:
            label, value = "", ""
        else:
            label = item[0]
            value = item[1] if len(item) > 1 else label
            if len(item) > 2 and isinstance(item[2], (list, tuple)):
                children_raw = item[2]
            if len(item) > 3:
                disabled = bool(item[3])
            elif len(item) > 2 and isinstance(item[2], bool):
                disabled = item[2]
    else:
        label = str(item)
        value = item
    node = _TreeSelectNode(label, value, disabled=disabled, parent=parent, level=level)
    node.children = [
        _coerce_tree_select_node(child, props=props, node_key=node_key, parent=node, level=level + 1)
        for child in (children_raw or [])
    ]
    return node


def _set_tree_level(node: _TreeSelectNode, parent, level: int) -> None:
    node.parent = parent
    node.level = level
    for child in node.children:
        _set_tree_level(child, node, level + 1)


def _walk_tree_select(nodes: list[_TreeSelectNode]):
    for node in nodes:
        yield node
        if node.children:
            yield from _walk_tree_select(node.children)


class _TreeSelectPanel(ElOverlay):
    """ElTreeSelect 的下拉树面板。"""

    _padding_token = "ElTreeSelectDropdownPadding"
    _radius_token = "ElTreeSelectRadius"

    def __init__(self, owner: "ElTreeSelect") -> None:
        super().__init__(
            placement=ElOverlayPlacement.BOTTOM_START,
            offset=float(ElTheme.token("ElTreeSelectDropdownOffset")),
            show_arrow=False,
        )
        self._owner = owner
        self._hover: _TreeSelectNode | None = None
        self._scroll = 0.0
        self._row_rects: list[tuple[QRectF, QRectF, _TreeSelectNode, bool]] = []
        self._list_rect = QRectF()
        self._line: QLineEdit | None = None
        self._syncing_line = False
        self._setup_search_line()

    def _setup_search_line(self) -> None:
        """按当前 ``filterable`` 创建 / 移除内嵌搜索框。"""
        if self._line is not None:
            self._line.hide()
            self._line.deleteLater()
            self._line = None
        if not self._owner.filterable:
            return
        line = QLineEdit(self)
        line.setFrame(False)
        line.setPlaceholderText(self._owner.locale().text("el.common.searchPlaceholder", "请输入搜索内容"))
        line.textChanged.connect(self._on_search_edited)
        self._line = line
        self._sync_line_style()
        self._layout_line()

    # -- 度量 -------------------------------------------------------------
    def _node_height(self) -> float:
        return float(ElTheme.token("ElTreeSelectNodeHeight"))

    def _content_rect(self) -> QRectF:
        surface = self._surface_rect()
        pad = self._content_padding()
        return QRectF(
            surface.left() + pad[0],
            surface.top() + pad[1],
            max(0.0, surface.width() - pad[0] - pad[2]),
            max(0.0, surface.height() - pad[1] - pad[3]),
        )

    def _max_content_height(self) -> float:
        pad = self._content_padding()
        return max(1.0, float(ElTheme.token("ElTreeSelectDropdownMaxHeight")) - pad[1] - pad[3])

    def _search_height(self) -> float:
        if not self._owner.filterable:
            return 0.0
        pad = self._owner.token("ElTreeSelectFilterPadding")
        font = self._owner.make_font("ElTreeSelectNodeFontSize", 400)
        border = float(self._owner.token("ElTreeSelectBorderWidth")[0])
        metrics = QFontMetricsF(font)
        return max(
            self._node_height(),
            metrics.height() + pad[1] + pad[3] + border * 2.0,
        )

    def _search_gap(self) -> float:
        if not self._owner.filterable:
            return 0.0
        margin = self._owner.token("ElTreeSelectFilterMargin")
        return float(margin[3]) if margin[3] > 0 else float(margin[1])

    def _check_size(self) -> float:
        return float(ElTheme.token("ElTreeSelectExpanderSize")) * 1.15

    def _visible_rows(self) -> list[tuple[_TreeSelectNode, int, bool]]:
        owner = self._owner
        query = owner._filter_text.strip().lower()
        rows: list[tuple[_TreeSelectNode, int, bool]] = []
        if query:
            def walk(nodes: list[_TreeSelectNode], level: int) -> list[tuple[_TreeSelectNode, int, bool]]:
                result: list[tuple[_TreeSelectNode, int, bool]] = []
                for node in nodes:
                    child_matches = walk(node.children, level + 1) if node.children else []
                    matched = query in node.label.lower() or query in str(node.value).lower()
                    if matched or child_matches:
                        result.append((node, level, True))
                        result.extend(child_matches)
                return result

            rows = walk(owner._options, 0)
            return rows

        def flatten(nodes: list[_TreeSelectNode], level: int) -> None:
            for node in nodes:
                expanded = node in owner._expanded
                rows.append((node, level, expanded))
                if node.children and expanded:
                    flatten(node.children, level + 1)

        flatten(owner._options, 0)
        return rows

    def _natural_width(self) -> float:
        owner = self._owner
        indent = float(owner.token("ElTreeSelectIndent"))
        expander = float(owner.token("ElTreeSelectExpanderSize"))
        exp_gap = owner.token("ElTreeSelectExpanderGap")
        node_pad = owner.token("ElTreeSelectNodePadding")
        font = owner.make_font("ElTreeSelectNodeFontSize", 400)
        metrics = QFontMetricsF(font)
        rows = self._visible_rows()
        if not rows:
            return 0.0
        max_w = 0.0
        for node, level, _expanded in rows:
            width = (
                level * indent
                + expander
                + float(exp_gap[0])
                + float(exp_gap[2])
                + node_pad[0]
                + node_pad[2]
                + metrics.horizontalAdvance(node.label)
            )
            if owner.multiple:
                width += self._check_size() + float(exp_gap[2])
            max_w = max(max_w, width)
        return max_w

    # -- ElOverlay 接口 ---------------------------------------------------
    def _desired_width(self) -> float | None:
        pad = self._content_padding()
        body = self._natural_width()
        total = pad[0] + pad[2] + body
        return max(float(self._owner.width()), total)

    def body_size_hint(self) -> QSize:
        node_h = self._node_height()
        rows = self._visible_rows()
        list_h = len(rows) * node_h if rows else node_h
        height = self._search_height() + self._search_gap() + list_h
        height = min(height, self._max_content_height())
        return QSize(max(1, int(round(self._natural_width()))), max(1, int(round(height))))

    def show_at(self, anchor=None) -> None:
        super().show_at(anchor)
        self._layout_line()
        self.update()

    def resizeEvent(self, event) -> None:  # noqa: N802
        super().resizeEvent(event)
        self._layout_line()

    # -- 搜索框 -----------------------------------------------------------
    def _layout_line(self) -> None:
        line = self._line
        if line is None:
            return
        content = self._content_rect()
        if content.width() <= 0 or content.height() <= 0:
            return
        line.setGeometry(
            int(round(content.left())),
            int(round(content.top())),
            max(1, int(round(content.width()))),
            max(1, int(round(self._search_height()))),
        )

    def _sync_line_style(self) -> None:
        line = getattr(self, "_line", None)
        if line is None:
            return
        owner = self._owner
        font = owner.make_font("ElTreeSelectNodeFontSize", 400)
        line.setFont(font)
        palette = line.palette()
        palette.setColor(QPalette.ColorRole.PlaceholderText, to_qcolor(owner.color("TextPlaceholder")))
        palette.setColor(QPalette.ColorRole.Text, to_qcolor(owner.color("TextRegular")))
        line.setPalette(palette)
        pad = owner.token("ElTreeSelectFilterPadding")
        radius = float(owner.token("ElTreeSelectNodeRadius"))
        border_w = float(owner.token("ElTreeSelectBorderWidth")[0])
        line.setStyleSheet(
            "QLineEdit {"
            f" background: {owner.color('BgBase').to_hex()};"
            f" border: {border_w:.1f}px solid {owner.color('Border').to_hex()};"
            f" border-radius: {radius:.1f}px;"
            f" padding-left: {pad[0]:.1f}px; padding-right: {pad[2]:.1f}px;"
            f" color: {owner.color('TextRegular').to_hex()};"
            f" selection-background-color: {owner.color('PrimaryLight5').to_hex()};"
            f" selection-color: {owner.color('TextPrimary').to_hex()};"
            " }"
        )
        line.setPlaceholderText(owner.locale().text("el.common.searchPlaceholder", "请输入搜索内容"))

    def _refresh(self) -> None:
        self._sync_line_style()
        super()._refresh()

    def set_search_text(self, text: str) -> None:
        """程序化设置搜索框文本（不触发过滤回调）。"""
        self._syncing_line = True
        try:
            if self._line is not None:
                self._line.setText(str(text or ""))
        finally:
            self._syncing_line = False

    def _on_search_edited(self, text: str) -> None:
        if self._syncing_line:
            return
        self._owner._filter_text = str(text or "")
        self._scroll = 0.0
        self._hover = None
        self.updateGeometry()
        if self.isVisible():
            self._reposition()
        self._layout_line()
        self.update()

    # -- 绘制 -------------------------------------------------------------
    def paint_body(self, painter: QPainter, content: QRectF) -> None:
        owner = self._owner
        node_h = self._node_height()
        node_pad = owner.token("ElTreeSelectNodePadding")
        radius = float(owner.token("ElTreeSelectNodeRadius"))
        indent = float(owner.token("ElTreeSelectIndent"))
        expander = float(owner.token("ElTreeSelectExpanderSize"))
        exp_gap = owner.token("ElTreeSelectExpanderGap")
        border_w = float(owner.token("ElTreeSelectBorderWidth")[0])
        rows = self._visible_rows()
        list_top = content.top() + self._search_height() + self._search_gap()
        list_rect = QRectF(content.left(), list_top, content.width(), max(0.0, content.bottom() - list_top))
        self._list_rect = list_rect
        self._row_rects = []
        if not rows:
            draw_text(
                painter,
                list_rect,
                owner.locale().text("el.common.noData", "无数据"),
                owner.make_font("ElTreeSelectEmptyFontSize", 400),
                owner.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignCenter,
            )
            return
        total = len(rows) * node_h
        self._scroll = _clamp(self._scroll, 0.0, max(0.0, total - list_rect.height()))
        painter.save()
        painter.setClipRect(list_rect)
        query = owner._filter_text.strip()
        for index, (node, level, expanded) in enumerate(rows):
            top = list_top + index * node_h - self._scroll
            if top + node_h < list_top or top > content.bottom():
                continue
            row = QRectF(list_rect.left(), top, list_rect.width(), node_h)
            hovered = self._hover is node and not node.disabled
            if hovered:
                paint_box(painter, row, bg=owner.color("FillLight"), radius=radius)
            x = row.left() + level * indent + node_pad[0]
            expander_rect = QRectF(x, row.center().y() - expander / 2.0, expander, expander)
            if node.children:
                icon = "arrow-down" if (expanded or query) else "arrow-right"
                ElIcons.paint(painter, expander_rect, icon, owner.color("TextPlaceholder"))
            x = expander_rect.right() + float(exp_gap[2])
            if owner.multiple:
                box_size = self._check_size()
                box_rect = QRectF(x, row.center().y() - box_size / 2.0, box_size, box_size)
                checked = owner._is_value_checked(node.value)
                indeterminate = (not owner.check_strictly) and owner._is_indeterminate(node)
                if node.disabled:
                    bg, border = owner.color("DisabledBg"), owner.color("DisabledBorder")
                elif checked or indeterminate:
                    bg, border = owner.color("Primary"), owner.color("Primary")
                else:
                    bg, border = owner.color("BgBase"), owner.color("Border")
                paint_box(painter, box_rect, bg=bg, border=border, border_width=border_w, radius=radius)
                if checked:
                    icon_size = box_size * 0.78
                    ElIcons.paint(
                        painter,
                        QRectF(
                            box_rect.center().x() - icon_size / 2.0,
                            box_rect.center().y() - icon_size / 2.0,
                            icon_size,
                            icon_size,
                        ),
                        "check",
                        owner.color("White"),
                    )
                elif indeterminate:
                    pen = QPen(to_qcolor(owner.color("White")))
                    pen.setWidthF(max(1.0, border_w * 1.5))
                    painter.setPen(pen)
                    half = box_size * 0.24
                    painter.drawLine(
                        QPointF(box_rect.center().x() - half, box_rect.center().y()),
                        QPointF(box_rect.center().x() + half, box_rect.center().y()),
                    )
                x = box_rect.right() + float(exp_gap[2])
            selected = owner._is_node_selected(node)
            if node.disabled:
                fg = owner.color("TextDisabled")
            elif selected:
                fg = owner.color("Primary")
            else:
                fg = owner.color("TextRegular")
            font = owner.make_font("ElTreeSelectNodeFontSize", 600 if selected else 400)
            draw_text(
                painter,
                QRectF(x, row.top(), max(0.0, row.right() - node_pad[2] - x), row.height()),
                node.label,
                font,
                fg,
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
            self._row_rects.append((row, expander_rect, node, expanded))
        painter.restore()

    # -- 交互 -------------------------------------------------------------
    def _row_at(self, pos: QPointF):
        for row, expander_rect, node, expanded in self._row_rects:
            if row.contains(pos):
                return row, expander_rect, node, expanded
        return None

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        hit = self._row_at(event.position())
        hover = hit[2] if hit is not None else None
        if hover is not self._hover:
            self._hover = hover
            self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover is not None:
            self._hover = None
            self.update()
        super().leaveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            hit = self._row_at(event.position())
            if hit is not None:
                _row, expander_rect, node, _expanded = hit
                if node.disabled:
                    event.accept()
                    return
                query = self._owner._filter_text.strip()
                on_expander = node.children and expander_rect.adjusted(-2.0, -2.0, 2.0, 2.0).contains(event.position())
                if on_expander and not query:
                    self._owner._toggle_expand(node)
                    self.updateGeometry()
                    self._reposition()
                    self._layout_line()
                    self.update()
                    event.accept()
                    return
                if self._owner.multiple:
                    self._owner._toggle_check(node)
                    self.updateGeometry()
                    self._reposition()
                    self._layout_line()
                    self.update()
                    event.accept()
                    return
                if node.children:
                    if not query:
                        self._owner._toggle_expand(node)
                    self.updateGeometry()
                    self._reposition()
                    self._layout_line()
                    self.update()
                    event.accept()
                    return
                self._owner._select_node(node)
                event.accept()
                return
        super().mouseReleaseEvent(event)

    def wheelEvent(self, event) -> None:  # noqa: N802
        delta = -event.angleDelta().y() / 120.0 * self._node_height()
        if delta:
            self._scroll = max(0.0, self._scroll + delta)
            self.update()
            event.accept()
            return
        super().wheelEvent(event)

    def keyPressEvent(self, event) -> None:  # noqa: N802
        if event.key() == Qt.Key.Key_Escape:
            self.close_overlay()
            event.accept()
            return
        super().keyPressEvent(event)


class ElTreeSelect(ElWidget):
    """树形下拉选择（对应 ``ElTreeSelect`` / ``el-tree-select``）。

    支持单选 / 多选、树节点展开折叠、父子勾选联动（``check_strictly`` 控制）、
    搜索过滤、标签折叠与清除。
    """

    changed = ElSignal()
    cleared = ElSignal()
    visible_changed = ElSignal()

    def __init__(
        self,
        data: Iterable | None = None,
        *,
        value=None,
        placeholder: str | None = None,
        clearable: bool = True,
        disabled: bool = False,
        multiple: bool = False,
        collapse_tags: bool = True,
        max_collapse_tags: int = 1,
        node_key: str = "id",
        props: dict | None = None,
        check_strictly: bool = True,
        filterable: bool = False,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._options: list[_TreeSelectNode] = []
        self._flat_nodes: list[_TreeSelectNode] = []
        self._multiple = bool(multiple)
        self._value = [] if self._multiple else None
        self._placeholder = placeholder
        self._clearable = bool(clearable)
        self._disabled_flag = bool(disabled)
        self._collapse_tags = bool(collapse_tags)
        self._max_collapse_tags = max(1, int(max_collapse_tags or 1))
        self._node_key = str(node_key or "id")
        self._props = dict(props or {})
        self._check_strictly = bool(check_strictly)
        self._filterable = bool(filterable)
        self._filter_text = ""
        self._expanded: set[_TreeSelectNode] = set()
        self._dropdown: _TreeSelectPanel | None = None
        self._visible_flag = False
        self._focused = False
        self._hover_clear = False
        self._hit: dict[str, QRectF] = {}
        self._tag_close_rects: list[tuple[QRectF, Any]] = []
        self.setFocusPolicy(Qt.FocusPolicy.StrongFocus)
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Fixed)
        self.setEnabled(not self._disabled_flag)
        if data:
            self.set_data(data)
        if value is not None:
            self.set_value(value, emit=False)

    # -- 数据 -------------------------------------------------------------
    @property
    def data(self) -> list[_TreeSelectNode]:
        return list(self._options)

    @data.setter
    def data(self, items) -> None:
        self.set_data(items)

    def set_data(self, items: Iterable | None) -> None:
        self._options = [
            _coerce_tree_select_node(item, props=self._props, node_key=self._node_key)
            for item in (items or [])
        ]
        self._flat_nodes = list(_walk_tree_select(self._options))
        self._expanded = {node for node in self._flat_nodes if node.children}
        self._refresh_dropdown()
        self._refresh()

    @property
    def props(self) -> dict:
        return dict(self._props)

    @props.setter
    def props(self, mapping: dict | None) -> None:
        self._props = dict(mapping or {})
        self.set_data(self._options)

    @property
    def node_key(self) -> str:
        return self._node_key

    @node_key.setter
    def node_key(self, key: str) -> None:
        self._node_key = str(key or "id")
        self.set_data(self._options)

    def _find_node(self, value) -> _TreeSelectNode | None:
        for node in self._flat_nodes:
            if node.value == value:
                return node
        return None

    # -- 值 ---------------------------------------------------------------
    @property
    def value(self):
        if self._multiple:
            return list(self._value)
        return self._value

    @value.setter
    def value(self, val) -> None:
        self.set_value(val, emit=False)

    @property
    def checked_keys(self):
        """多选勾选值的别名（等同于 ``value``）。"""
        return self.value

    def set_value(self, val, *, emit: bool = True) -> None:
        if self._multiple:
            if val is None:
                new = []
            elif isinstance(val, (list, tuple, set)):
                new = list(val)
            else:
                new = [val]
            changed = new != self._value
            self._value = new
        else:
            if isinstance(val, (list, tuple)):
                val = list(val)[0] if val else None
            changed = val != self._value
            self._value = val
        self._expand_selected()
        self._refresh_dropdown()
        self._refresh()
        if changed and emit:
            self.changed.emit(self.value)

    def _is_value_checked(self, value) -> bool:
        if self._multiple:
            return any(item == value for item in self._value)
        return self._value is not None and self._value == value

    def _is_node_selected(self, node: _TreeSelectNode) -> bool:
        if self._multiple:
            return self._is_value_checked(node.value)
        return self._value is not None and node.value == self._value

    def _is_indeterminate(self, node: _TreeSelectNode) -> bool:
        if not node.children:
            return False
        descendants = list(_walk_tree_select(node.children))
        if not descendants:
            return False
        checked = [self._is_value_checked(child.value) for child in descendants]
        return any(checked) and not all(checked)

    def _subtree_values(self, node: _TreeSelectNode) -> list[Any]:
        return [item.value for item in _walk_tree_select([node])]

    def _toggle_check(self, node: _TreeSelectNode) -> None:
        if self._disabled_flag or node.disabled:
            return
        if self._check_strictly:
            if self._is_value_checked(node.value):
                self._value = [v for v in self._value if v != node.value]
            else:
                self._value = list(self._value) + [node.value]
        else:
            subtree = self._subtree_values(node)
            if self._is_value_checked(node.value):
                self._value = [v for v in self._value if not any(v == item for item in subtree)]
            else:
                values = list(self._value)
                for item in subtree:
                    if not any(v == item for v in values):
                        values.append(item)
                self._value = values
            parent = node.parent
            while parent is not None:
                all_checked = bool(parent.children) and all(
                    self._is_value_checked(child.value) for child in parent.children
                )
                if all_checked:
                    if not self._is_value_checked(parent.value):
                        self._value = list(self._value) + [parent.value]
                else:
                    self._value = [v for v in self._value if v != parent.value]
                parent = parent.parent
        self._refresh_dropdown()
        self._refresh()
        self.changed.emit(self.value)

    def _select_node(self, node: _TreeSelectNode) -> None:
        if self._disabled_flag or node.disabled:
            return
        if self._multiple:
            self._toggle_check(node)
            return
        changed = self._value != node.value
        self._value = node.value
        self._expand_ancestors(node)
        self._refresh()
        self.close_dropdown()
        if changed:
            self.changed.emit(self.value)

    def _remove_value(self, value) -> None:
        if not self._multiple:
            return
        new = [item for item in self._value if item != value]
        if new == self._value:
            return
        self._value = new
        self._refresh_dropdown()
        self._refresh()
        self.changed.emit(self.value)

    def _expand_ancestors(self, node: _TreeSelectNode) -> None:
        parent = node.parent
        while parent is not None:
            self._expanded.add(parent)
            parent = parent.parent

    def _expand_selected(self) -> None:
        values = self._value if self._multiple else ([self._value] if self._value is not None else [])
        for value in values:
            node = self._find_node(value)
            if node is not None:
                self._expand_ancestors(node)

    def _toggle_expand(self, node: _TreeSelectNode) -> None:
        if node in self._expanded:
            self._expanded.discard(node)
        else:
            self._expanded.add(node)

    def _selected_nodes(self) -> list[_TreeSelectNode]:
        values = self._value if self._multiple else ([self._value] if self._value is not None else [])
        result: list[_TreeSelectNode] = []
        for value in values:
            node = self._find_node(value)
            if node is not None:
                result.append(node)
        return result

    @property
    def selected_labels(self) -> list[str]:
        """当前选中节点的 label 列表（单选也返回列表）。"""
        return [node.label for node in self._selected_nodes()]

    @property
    def display_text(self) -> str:
        return ", ".join(self.selected_labels)

    @property
    def has_selection(self) -> bool:
        if self._multiple:
            return bool(self._value)
        return self._value is not None

    def clear(self) -> None:
        """清空选择并触发 ``cleared`` 与 ``changed``。"""
        if not self.has_selection:
            return
        self._value = [] if self._multiple else None
        self._filter_text = ""
        if self._dropdown is not None and self._dropdown._line is not None:
            self._dropdown.set_search_text("")
        self._refresh_dropdown()
        self._refresh()
        self.cleared.emit()
        self.changed.emit(self.value)

    # -- 基本属性 ---------------------------------------------------------
    @property
    def multiple(self) -> bool:
        return self._multiple

    @multiple.setter
    def multiple(self, flag: bool) -> None:
        flag = bool(flag)
        if flag == self._multiple:
            return
        self._multiple = flag
        if flag:
            self._value = [] if self._value is None else [self._value]
        else:
            if isinstance(self._value, list):
                self._value = self._value[0] if self._value else None
        self._refresh_dropdown()
        self._refresh()

    @property
    def clearable(self) -> bool:
        return self._clearable

    @clearable.setter
    def clearable(self, flag: bool) -> None:
        self._clearable = bool(flag)
        self._refresh()

    @property
    def placeholder(self) -> str:
        if self._placeholder is not None:
            return self._placeholder
        return self.locale().text("el.select.placeholder", "请选择")

    @placeholder.setter
    def placeholder(self, value: str | None) -> None:
        self._placeholder = value
        self._refresh()

    @property
    def disabled(self) -> bool:
        return not self.isEnabled()

    @disabled.setter
    def disabled(self, flag: bool) -> None:
        self.setEnabled(not bool(flag))
        if not self.isEnabled():
            self.close_dropdown()

    @property
    def check_strictly(self) -> bool:
        return self._check_strictly

    @check_strictly.setter
    def check_strictly(self, flag: bool) -> None:
        self._check_strictly = bool(flag)
        if self._dropdown is not None:
            self._dropdown.update()

    @property
    def collapse_tags(self) -> bool:
        return self._collapse_tags

    @collapse_tags.setter
    def collapse_tags(self, flag: bool) -> None:
        self._collapse_tags = bool(flag)
        self._refresh()

    @property
    def max_collapse_tags(self) -> int:
        return self._max_collapse_tags

    @max_collapse_tags.setter
    def max_collapse_tags(self, count: int) -> None:
        self._max_collapse_tags = max(1, int(count or 1))
        self._refresh()

    @property
    def filterable(self) -> bool:
        return self._filterable

    @filterable.setter
    def filterable(self, flag: bool) -> None:
        flag = bool(flag)
        if flag == self._filterable:
            return
        self._filterable = flag
        self._filter_text = ""
        if self._dropdown is not None:
            self._dropdown._setup_search_line()
        self._refresh_dropdown()
        self._refresh()

    @property
    def is_dropdown_open(self) -> bool:
        return self._dropdown is not None and self._dropdown.is_open

    # -- 下拉面板 ---------------------------------------------------------
    def _ensure_dropdown(self) -> _TreeSelectPanel:
        if self._dropdown is None:
            dropdown = _TreeSelectPanel(self)
            dropdown.closed.connect(self._on_dropdown_closed)
            self._dropdown = dropdown
        return self._dropdown

    def open_dropdown(self) -> None:
        """打开树形下拉面板。"""
        if not self.isEnabled() or self.is_dropdown_open:
            return
        dropdown = self._ensure_dropdown()
        self._filter_text = ""
        if dropdown._line is not None:
            dropdown.set_search_text("")
        self._expand_selected()
        dropdown._hover = None
        dropdown._scroll = 0.0
        dropdown.updateGeometry()
        dropdown.show_at(self)
        dropdown._layout_line()
        dropdown.update()
        self._visible_flag = True
        self.visible_changed.emit(True)
        self._refresh()

    def close_dropdown(self) -> None:
        """关闭树形下拉面板。"""
        if self._dropdown is not None and self._dropdown.is_open:
            self._dropdown.close_overlay()
        else:
            self._on_dropdown_closed()

    def toggle_dropdown(self) -> None:
        if self.is_dropdown_open:
            self.close_dropdown()
        else:
            self.open_dropdown()

    def _on_dropdown_closed(self) -> None:
        was_open = self._visible_flag
        self._visible_flag = False
        self._filter_text = ""
        if self._dropdown is not None and self._dropdown._line is not None:
            self._dropdown.set_search_text("")
        if was_open:
            self.visible_changed.emit(False)
        self._refresh()

    def _refresh_dropdown(self) -> None:
        if self._dropdown is not None and self._dropdown.is_open:
            self._dropdown.updateGeometry()
            self._dropdown._reposition()
            self._dropdown._layout_line()
            self._dropdown.update()

    # -- 度量与布局 -------------------------------------------------------
    def _height(self) -> float:
        return float(self.token(f"ElTreeSelectHeight{self.size_variant}"))

    def _font(self):
        return self.make_font(f"ElTreeSelectFontSize{self.size_variant}", 400)

    def _padding(self):
        return self.token(f"ElTreeSelectPadding{self.size_variant}")

    def _metrics(self) -> dict:
        font = self._font()
        metrics = QFontMetricsF(font)
        pad = self._padding()
        icon_size = float(self.token("ElTreeSelectIconSize"))
        icon_gap = float(self.token("ElTreeSelectIconGap")[0])
        clear_size = float(self.token("ElTreeSelectClearBoxSize"))
        show_clear = bool(self._clearable and self.has_selection and not self.disabled)
        suffix_w = icon_size + (clear_size + icon_gap if show_clear else 0.0)
        return {
            "font": font,
            "metrics": metrics,
            "pad": pad,
            "icon_size": icon_size,
            "icon_gap": icon_gap,
            "clear_size": clear_size,
            "show_clear": show_clear,
            "suffix_w": suffix_w,
            "height": max(self._height(), metrics.height() + pad[1] + pad[3]),
        }

    def sizeHint(self) -> QSize:  # noqa: N802
        return QSize(220, int(round(self._height())))

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        return QSize(70, int(round(self._height())))

    def _border_color(self):
        if not self.isEnabled():
            return self.color("DisabledBorder")
        if self.is_dropdown_open or self._focused:
            return self.color("Primary")
        if self._hover:
            return self.color("TextDisabled")
        return self.color("Border")

    def _build_hit_regions(self, info: dict) -> dict[str, QRectF]:
        regions: dict[str, QRectF] = {"box": QRectF(self.rect())}
        cy = self.height() / 2.0
        arrow_rect = QRectF(
            self.width() - info["pad"][2] - info["icon_size"],
            cy - info["icon_size"] / 2.0,
            info["icon_size"],
            info["icon_size"],
        )
        regions["arrow"] = arrow_rect
        if info["show_clear"]:
            x = arrow_rect.left() - info["icon_gap"] - info["clear_size"]
            regions["clear"] = QRectF(x, cy - info["clear_size"] / 2.0, info["clear_size"], info["clear_size"])
        return regions

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        info = self._metrics()
        rect = QRectF(self.rect())
        radius = float(self.token("ElTreeSelectRadius"))
        border_width = float(self.token("ElTreeSelectBorderWidth")[0])
        bg = self.color("DisabledBg") if not self.isEnabled() else self.color("BgBase")
        paint_box(
            painter,
            rect,
            bg=bg,
            border=self._border_color(),
            border_width=border_width,
            radius=radius,
        )
        self._hit = self._build_hit_regions(info)
        self._tag_close_rects = []
        left = info["pad"][0]
        right = self.width() - info["pad"][2] - info["suffix_w"]
        area = QRectF(left, 0.0, max(0.0, right - left), float(self.height()))
        if self._multiple:
            self._paint_tags(painter, area, info)
        else:
            text = self.display_text
            if text:
                draw_text(
                    painter,
                    area,
                    text,
                    info["font"],
                    self.color("TextRegular" if self.isEnabled() else "TextDisabled"),
                    align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                    elide=True,
                )
            else:
                draw_text(
                    painter,
                    area,
                    self.placeholder,
                    info["font"],
                    self.color("TextPlaceholder"),
                    align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                    elide=True,
                )
        if "clear" in self._hit:
            clear_rect = self._hit["clear"]
            color = self.color("TextSecondary" if self._hover_clear else "TextPlaceholder")
            inset = clear_rect.width() * 0.18
            ElIcons.paint(painter, clear_rect.adjusted(inset, inset, -inset, -inset), "circle-close-filled", color)
        arrow_rect = self._hit["arrow"]
        painter.save()
        painter.translate(arrow_rect.center())
        if self.is_dropdown_open:
            painter.rotate(180.0)
        local = QRectF(-arrow_rect.width() / 2.0, -arrow_rect.height() / 2.0, arrow_rect.width(), arrow_rect.height())
        ElIcons.paint(
            painter,
            local,
            "arrow-down",
            self.color("TextSecondary" if not self.isEnabled() else "TextPlaceholder"),
        )
        painter.restore()

    def _paint_tags(self, painter: QPainter, area: QRectF, info: dict) -> None:
        nodes = self._selected_nodes()
        if not nodes:
            draw_text(
                painter,
                area,
                self.placeholder,
                info["font"],
                self.color("TextPlaceholder"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
            return
        tag_font = self.make_font("ElTreeSelectNodeFontSize", 400)
        metrics = QFontMetricsF(tag_font)
        margin = self.token("ElTreeSelectTagMargin")
        margin_x = float(margin[2]) if margin[2] > 0 else float(margin[0])
        tag_pad = float(margin[1])
        tag_h = min(area.height() - margin[1] - margin[3], metrics.height() + margin[1] + margin[3])
        close_size = float(self.token("ElTreeSelectExpanderSize"))
        radius = float(self.token("ElTreeSelectNodeRadius"))
        x = area.left()
        max_right = area.right()
        limit = self._max_collapse_tags if self._collapse_tags else len(nodes)
        shown = 0
        for index, node in enumerate(nodes):
            if index >= limit:
                break
            text_w = metrics.horizontalAdvance(node.label)
            tag_w = text_w + tag_pad * 2.0 + close_size
            if x + tag_w > max_right:
                break
            tag_rect = QRectF(x, (self.height() - tag_h) / 2.0, tag_w, tag_h)
            paint_box(
                painter,
                tag_rect,
                bg=self.color("FillLight"),
                border=self.color("BorderLight"),
                border_width=float(self.token("ElTreeSelectBorderWidth")[0]),
                radius=radius,
            )
            draw_text(
                painter,
                QRectF(tag_rect.left() + tag_pad, tag_rect.top(), text_w + 1.0, tag_rect.height()),
                node.label,
                tag_font,
                self.color("TextRegular"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
            close_rect = QRectF(
                tag_rect.right() - close_size - tag_pad * 0.5,
                tag_rect.center().y() - close_size / 2.0,
                close_size,
                close_size,
            )
            ElIcons.paint(painter, close_rect, "close", self.color("TextSecondary"))
            self._tag_close_rects.append((close_rect, node.value))
            x += tag_w + margin_x
            shown += 1
        remaining = len(nodes) - shown
        if remaining > 0:
            draw_text(
                painter,
                QRectF(x, area.top(), max(0.0, max_right - x), area.height()),
                f"+{remaining}",
                tag_font,
                self.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            )

    # -- 事件 -------------------------------------------------------------
    def mousePressEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            pos = event.position()
            if not self.isEnabled():
                event.accept()
                return
            if "clear" in self._hit and self._hit["clear"].contains(pos):
                self.clear()
                event.accept()
                return
            for close_rect, value in self._tag_close_rects:
                if close_rect.contains(pos):
                    self._remove_value(value)
                    event.accept()
                    return
            self.setFocus()
            self.toggle_dropdown()
            event.accept()
            return
        super().mousePressEvent(event)

    def keyPressEvent(self, event) -> None:  # noqa: N802
        if not self.isEnabled():
            super().keyPressEvent(event)
            return
        key = event.key()
        if key in (Qt.Key.Key_Down, Qt.Key.Key_Up, Qt.Key.Key_Return, Qt.Key.Key_Enter, Qt.Key.Key_Space):
            if not self.is_dropdown_open:
                self.open_dropdown()
            elif self._dropdown is not None:
                self._dropdown.keyPressEvent(event)
            event.accept()
            return
        if key == Qt.Key.Key_Escape:
            self.close_dropdown()
            event.accept()
            return
        if key == Qt.Key.Key_Delete and self._clearable and self.has_selection:
            self.clear()
            event.accept()
            return
        super().keyPressEvent(event)

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        pos = event.position()
        over_clear = "clear" in self._hit and self._hit["clear"].contains(pos)
        if over_clear != self._hover_clear:
            self._hover_clear = over_clear
            self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_clear:
            self._hover_clear = False
            self.update()
        super().leaveEvent(event)

    def focusInEvent(self, event) -> None:  # noqa: N802
        self._focused = True
        self.update()
        super().focusInEvent(event)

    def focusOutEvent(self, event) -> None:  # noqa: N802
        self._focused = False
        self.update()
        super().focusOutEvent(event)


# ---------------------------------------------------------------------------
# ElUpload
# ---------------------------------------------------------------------------

_UPLOAD_STATUS = {
    "ready": "Ready",
    "uploading": "Uploading",
    "success": "Success",
    "fail": "Fail",
    "failed": "Fail",
    "error": "Fail",
}


@dataclass
class ElUploadFile:
    """上传文件条目（对应 WPF ``ElUploadFile``）。"""

    name: str
    size: int = 0
    status: str = "Ready"
    url: str = ""
    percentage: float = 0.0

    def __post_init__(self) -> None:
        self.name = str(self.name or "")
        try:
            self.size = int(self.size or 0)
        except (TypeError, ValueError):
            self.size = 0
        key = str(self.status or "Ready").strip().lower()
        self.status = _UPLOAD_STATUS.get(key, "Ready")
        self.url = str(self.url or "")
        try:
            self.percentage = _clamp(float(self.percentage or 0.0), 0.0, 100.0)
        except (TypeError, ValueError):
            self.percentage = 0.0


def _coerce_upload_file(value) -> ElUploadFile:
    if isinstance(value, ElUploadFile):
        return value
    if isinstance(value, dict):
        return ElUploadFile(
            name=value.get("name", value.get("label", "")),
            size=value.get("size", 0),
            status=value.get("status", "Ready"),
            url=value.get("url", ""),
            percentage=value.get("percentage", 0),
        )
    return ElUploadFile(str(value))


class ElUpload(ElWidget):
    """文件上传（对应 ``ElUpload`` / ``el-upload``）。

    支持拖拽区域 / 按钮两种触发形态、文件列表自绘、状态与进度显示、
    文件数量限制（``limit``）、``before_upload`` 拦截以及 ``http_request`` 自定义传输。
    """

    changed = ElSignal()
    added = ElSignal()
    removed = ElSignal()
    success = ElSignal()
    error = ElSignal()
    exceed = ElSignal()

    def __init__(
        self,
        file_list: Iterable | None = None,
        *,
        multiple: bool = False,
        limit: int = 0,
        drag: bool = False,
        accept: str = "",
        button_text: str | None = None,
        tip: str | None = None,
        auto_upload: bool = True,
        disabled: bool = False,
        before_upload: Callable | None = None,
        http_request: Callable | None = None,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._files: list[ElUploadFile] = []
        self._multiple = bool(multiple)
        self._limit = max(0, int(limit or 0))
        self._drag = bool(drag)
        self._accept = str(accept or "")
        self._button_text = button_text
        self._tip = tip
        self._auto_upload = bool(auto_upload)
        self._disabled_flag = bool(disabled)
        self._before_upload = before_upload
        self._http_request = http_request
        self._drag_over = False
        self._hover_trigger = False
        self._hover_file: ElUploadFile | None = None
        self._hover_remove: ElUploadFile | None = None
        self._file_rects: list[tuple[QRectF, ElUploadFile]] = []
        self._remove_rects: list[tuple[QRectF, ElUploadFile]] = []
        self._trigger_rect = QRectF()
        self.setMouseTracking(True)
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Fixed)
        self.setAcceptDrops(self._drag)
        self.setEnabled(not self._disabled_flag)
        if file_list:
            self._files = [_coerce_upload_file(item) for item in file_list]

    # -- 属性 -------------------------------------------------------------
    @property
    def files(self) -> list[ElUploadFile]:
        """当前文件列表（副本）。"""
        return list(self._files)

    @property
    def file_list(self) -> list[ElUploadFile]:
        return list(self._files)

    @file_list.setter
    def file_list(self, items) -> None:
        self.set_files(items)

    def set_files(self, items: Iterable | None) -> None:
        self._files = [_coerce_upload_file(item) for item in (items or [])]
        self._refresh()

    @property
    def multiple(self) -> bool:
        return self._multiple

    @multiple.setter
    def multiple(self, flag: bool) -> None:
        self._multiple = bool(flag)

    @property
    def limit(self) -> int:
        return self._limit

    @limit.setter
    def limit(self, value: int) -> None:
        self._limit = max(0, int(value or 0))

    @property
    def drag(self) -> bool:
        return self._drag

    @drag.setter
    def drag(self, flag: bool) -> None:
        self._drag = bool(flag)
        self.setAcceptDrops(self._drag)
        self._refresh()

    @property
    def accept(self) -> str:
        return self._accept

    @accept.setter
    def accept(self, value: str) -> None:
        self._accept = str(value or "")

    @property
    def button_text(self) -> str:
        if self._button_text is not None:
            return str(self._button_text)
        return self.locale().text("el.upload.selectFile", "选择文件")

    @button_text.setter
    def button_text(self, value: str | None) -> None:
        self._button_text = value
        self._refresh()

    @property
    def tip(self) -> str:
        return str(self._tip or "")

    @tip.setter
    def tip(self, value: str | None) -> None:
        self._tip = value
        self._refresh()

    @property
    def auto_upload(self) -> bool:
        return self._auto_upload

    @auto_upload.setter
    def auto_upload(self, flag: bool) -> None:
        self._auto_upload = bool(flag)

    @property
    def disabled(self) -> bool:
        return not self.isEnabled()

    @disabled.setter
    def disabled(self, flag: bool) -> None:
        self.setEnabled(not bool(flag))

    @property
    def before_upload(self):
        return self._before_upload

    @before_upload.setter
    def before_upload(self, callback) -> None:
        self._before_upload = callback

    @property
    def http_request(self):
        return self._http_request

    @http_request.setter
    def http_request(self, callback) -> None:
        self._http_request = callback

    @property
    def has_files(self) -> bool:
        return bool(self._files)

    # -- 文件操作 ---------------------------------------------------------
    @staticmethod
    def _basename(path: str) -> str:
        text = str(path or "").replace("\\", "/")
        name = text.rsplit("/", 1)[-1]
        return name or text

    def add_file(self, path_or_name) -> ElUploadFile | None:
        """添加一个文件（接受本地路径、文件名、字典或 :class:`ElUploadFile`）。"""
        if not self.isEnabled():
            return None
        if isinstance(path_or_name, ElUploadFile):
            file = path_or_name
        elif isinstance(path_or_name, dict):
            file = _coerce_upload_file(path_or_name)
        else:
            text = str(path_or_name or "")
            if not text:
                return None
            name = self._basename(text)
            size = 0
            url = ""
            try:
                if os.path.isfile(text):
                    size = os.path.getsize(text)
                    url = text
            except OSError:
                size = 0
            file = ElUploadFile(name, size=size, status="Ready", url=url, percentage=0.0)
        if self._limit and len(self._files) >= self._limit:
            self.exceed.emit([file])
            return None
        self._files.append(file)
        self.added.emit(file)
        self.changed.emit(list(self._files))
        self._refresh()
        return file

    def remove_file(self, file) -> bool:
        """移除指定文件并触发 ``removed`` / ``changed``。"""
        target = None
        if isinstance(file, ElUploadFile):
            for item in self._files:
                if item is file or item == file:
                    target = item
                    break
        elif isinstance(file, str):
            for item in self._files:
                if item.name == file:
                    target = item
                    break
        else:
            for item in self._files:
                if item == file:
                    target = item
                    break
        if target is None:
            return False
        self._files.remove(target)
        self.removed.emit(target)
        self.changed.emit(list(self._files))
        self._refresh()
        return True

    def clear_files(self) -> None:
        """清空文件列表。"""
        if not self._files:
            return
        self._files = []
        self.changed.emit([])
        self._refresh()

    def submit(self) -> None:
        """提交上传：模拟上传 Ready 文件，或调用自定义 ``http_request``。"""
        if not self.isEnabled():
            return
        for file in list(self._files):
            if file.status != "Ready":
                continue
            if callable(self._before_upload):
                try:
                    allowed = self._before_upload(file)
                except Exception:
                    allowed = False
                if allowed is False:
                    file.status = "Fail"
                    file.percentage = 0.0
                    self._refresh()
                    self.error.emit(file)
                    self.changed.emit(list(self._files))
                    continue
            file.status = "Uploading"
            file.percentage = 0.0
            self._refresh()
            if callable(self._http_request):
                self._run_http_request(file)
            else:
                file.status = "Success"
                file.percentage = 100.0
                self._refresh()
                self.success.emit(file)
                self.changed.emit(list(self._files))

    def _run_http_request(self, file: ElUploadFile) -> None:
        finished = {"done": False}

        def on_progress(value) -> None:
            if finished["done"]:
                return
            try:
                pct = float(value)
            except (TypeError, ValueError):
                return
            file.percentage = _clamp(pct, 0.0, 100.0)
            if pct < 100.0:
                file.status = "Uploading"
            self.update()

        def on_success(*_args) -> None:
            if finished["done"]:
                return
            finished["done"] = True
            file.status = "Success"
            file.percentage = 100.0
            self._refresh()
            self.success.emit(file)
            self.changed.emit(list(self._files))

        def on_error(*_args) -> None:
            if finished["done"]:
                return
            finished["done"] = True
            file.status = "Fail"
            self._refresh()
            self.error.emit(file)
            self.changed.emit(list(self._files))

        try:
            self._http_request(file, on_progress, on_success, on_error)
        except Exception:
            if not finished["done"]:
                on_error()

    def _accept_patterns(self) -> list[str]:
        raw = str(self._accept or "").strip()
        if not raw:
            return []
        patterns: list[str] = []
        for part in raw.replace(";", ",").split(","):
            token = part.strip()
            if not token:
                continue
            if token.startswith("."):
                token = "*" + token
            elif not token.startswith("*") and "/" not in token:
                token = "*." + token
            patterns.append(token)
        return patterns

    def _dialog_filter(self) -> str:
        patterns = self._accept_patterns()
        locale = self.locale()
        if patterns:
            template = locale.text("el.upload.filterAllowed", "允许的文件|{0}|所有文件 (*.*)|*.*")
            return template.format(" ".join(patterns))
        return locale.text("el.upload.filterAll", "所有文件 (*.*)|*.*")

    def trigger_upload(self) -> None:
        """打开系统文件选择框选择文件（非 drag 模式也可通过按钮触发）。"""
        if not self.isEnabled():
            return
        caption = self.locale().text("el.upload.selectFile", "选择文件")
        filter_str = self._dialog_filter()
        paths: list[str] = []
        if self._multiple:
            chosen, _selected = QFileDialog.getOpenFileNames(self, caption, "", filter_str)
            paths = list(chosen or [])
        else:
            chosen, _selected = QFileDialog.getOpenFileName(self, caption, "", filter_str)
            if chosen:
                paths = [chosen]
        added: list[ElUploadFile] = []
        for path in paths:
            file = self.add_file(path)
            if file is not None:
                added.append(file)
        if added and self._auto_upload:
            self.submit()

    # -- 拖放 -------------------------------------------------------------
    def _accept_urls(self, event) -> bool:
        if not self._drag or not self.isEnabled():
            return False
        mime = event.mimeData()
        if mime is None or not mime.hasUrls():
            return False
        return any(url.isLocalFile() for url in mime.urls())

    def dragEnterEvent(self, event) -> None:  # noqa: N802
        if self._accept_urls(event):
            self._drag_over = True
            self.update()
            event.acceptProposedAction()
        else:
            event.ignore()

    def dragMoveEvent(self, event) -> None:  # noqa: N802
        if self._accept_urls(event):
            event.acceptProposedAction()
        else:
            event.ignore()

    def dragLeaveEvent(self, event) -> None:  # noqa: N802
        if self._drag_over:
            self._drag_over = False
            self.update()
        super().dragLeaveEvent(event)

    def dropEvent(self, event) -> None:  # noqa: N802
        self._drag_over = False
        if not self._accept_urls(event):
            event.ignore()
            self.update()
            return
        urls = [url.toLocalFile() for url in event.mimeData().urls() if url.isLocalFile()]
        if not self._multiple:
            urls = urls[:1]
        added = []
        for path in urls:
            file = self.add_file(path)
            if file is not None:
                added.append(file)
        if added and self._auto_upload:
            self.submit()
        self.update()
        event.acceptProposedAction()

    # -- 度量与布局 -------------------------------------------------------
    def _status_text(self, file: ElUploadFile) -> str:
        if file.status == "Fail":
            return self.locale().text("el.upload.failed", "上传失败")
        if file.status == "Success":
            return "100%"
        return f"{int(round(file.percentage))}%"

    def _status_color(self, file: ElUploadFile):
        if not self.isEnabled():
            return self.color("TextDisabled")
        if file.status == "Success":
            return self.color("Success")
        if file.status == "Uploading":
            return self.color("Warning")
        if file.status == "Fail":
            return self.color("Danger")
        return self.color("TextSecondary")

    def _drag_height(self) -> float:
        pad = self.token("ElUploadDragPadding")
        gap = float(self.token("ElUploadDragGap")[3])
        icon = float(self.token("ElUploadIconSize"))
        text_font = self.make_font("ElUploadTextFontSize", 400)
        height = pad[1] + icon + gap + QFontMetricsF(text_font).height()
        if self.tip:
            hint_font = self.make_font("ElUploadHintFontSize", 400)
            height += gap + QFontMetricsF(hint_font).height()
        return height + pad[3]

    def _button_metrics(self) -> dict:
        font = self.make_font(
            "ElUploadButtonFontSize",
            int(self.token("ElUploadButtonFontWeight")),
        )
        metrics = QFontMetricsF(font)
        text = self.button_text
        pad = self.token("ElUploadButtonPadding")
        width = metrics.horizontalAdvance(text) + pad[0] + pad[2]
        height = max(float(self.token("ElUploadButtonHeight")), metrics.height())
        return {"font": font, "metrics": metrics, "text": text, "pad": pad, "width": width, "height": height}

    def _header_height(self) -> float:
        if self._drag:
            return self._drag_height()
        bm = self._button_metrics()
        height = bm["height"]
        if self.tip:
            gap = float(self.token("ElUploadButtonGap")[1])
            hint_font = self.make_font("ElUploadHintFontSize", 400)
            height += gap + QFontMetricsF(hint_font).height()
        return height

    def _list_gap(self) -> float:
        return float(self.token("ElUploadListGap")[1])

    def _row_height(self) -> float:
        return float(self.token("ElUploadItemHeight"))

    def _layout(self) -> dict:
        width = float(self.width())
        header_h = self._header_height()
        trigger = QRectF(0.0, 0.0, width, header_h)
        button_rect = QRectF()
        if not self._drag:
            bm = self._button_metrics()
            button_rect = QRectF(0.0, 0.0, min(width, bm["width"]), bm["height"])
            trigger = button_rect
        y = header_h
        rows: list[tuple[QRectF, ElUploadFile]] = []
        if self._files:
            y += self._list_gap()
            row_h = self._row_height()
            margin_bottom = float(self.token("ElUploadItemMargin")[3])
            for file in self._files:
                row = QRectF(0.0, y, width, row_h)
                rows.append((row, file))
                y += row_h + margin_bottom
        return {
            "trigger": trigger,
            "header_h": header_h,
            "button_rect": button_rect,
            "rows": rows,
            "height": y,
        }

    def _natural_width(self) -> float:
        width = 0.0
        if self._drag:
            pad = self.token("ElUploadDragPadding")
            text_font = self.make_font("ElUploadTextFontSize", 400)
            drag_text = self.locale().text("el.upload.drag", "将文件拖到此处，或")
            click_text = self.locale().text("el.upload.click", "点击上传")
            metrics = QFontMetricsF(text_font)
            width = max(width, metrics.horizontalAdvance(drag_text + click_text) + pad[0] + pad[2])
            if self.tip:
                hint_font = self.make_font("ElUploadHintFontSize", 400)
                width = max(width, QFontMetricsF(hint_font).horizontalAdvance(self.tip) + pad[0] + pad[2])
        else:
            bm = self._button_metrics()
            width = max(width, bm["width"])
            if self.tip:
                hint_font = self.make_font("ElUploadHintFontSize", 400)
                width = max(width, QFontMetricsF(hint_font).horizontalAdvance(self.tip))
        item_font = self.make_font("ElUploadItemFontSize", 400)
        status_font = self.make_font("ElUploadStatusFontSize", 400)
        item_metrics = QFontMetricsF(item_font)
        status_metrics = QFontMetricsF(status_font)
        pad = self.token("ElUploadItemPadding")
        gap = float(self.token("ElUploadItemGap")[0])
        remove_size = float(self.token("ElUploadRemoveSize"))
        for file in self._files:
            row_w = (
                pad[0]
                + remove_size
                + gap
                + item_metrics.horizontalAdvance(file.name)
                + gap
                + status_metrics.horizontalAdvance(self._status_text(file))
                + gap
                + remove_size
                + pad[2]
            )
            width = max(width, row_w)
        return width

    def sizeHint(self) -> QSize:  # noqa: N802
        info = self._layout()
        return QSize(max(1, int(round(self._natural_width()))), max(1, int(round(info["height"]))))

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        return QSize(max(1, int(round(self._natural_width() * 0.5))), self.sizeHint().height())

    def resizeEvent(self, event) -> None:  # noqa: N802
        super().resizeEvent(event)
        self.update()

    # -- 绘制 -------------------------------------------------------------
    def _paint_drag_area(self, painter: QPainter, rect: QRectF) -> None:
        radius = float(self.token("ElUploadRadius"))
        border_w = float(self.token("ElUploadBorderWidth")[0])
        if not self.isEnabled():
            bg, border = self.color("DisabledBg"), self.color("DisabledBorder")
        elif self._drag_over:
            bg, border = self.color("PrimaryLight9"), self.color("Primary")
        elif self._hover_trigger:
            bg, border = self.color("BgBase"), self.color("Primary")
        else:
            bg, border = self.color("BgBase"), self.color("Border")
        paint_box(painter, rect, bg=bg, border=border, border_width=border_w, radius=radius)
        pad = self.token("ElUploadDragPadding")
        gap = float(self.token("ElUploadDragGap")[3])
        icon_size = float(self.token("ElUploadIconSize"))
        icon_rect = QRectF(
            rect.center().x() - icon_size / 2.0,
            rect.top() + pad[1],
            icon_size,
            icon_size,
        )
        icon_color = self.color(
            "TextDisabled"
            if not self.isEnabled()
            else ("Primary" if (self._drag_over or self._hover_trigger) else "TextPlaceholder")
        )
        ElIcons.paint(painter, icon_rect, "upload-filled", icon_color)
        text_font = self.make_font("ElUploadTextFontSize", 400)
        metrics = QFontMetricsF(text_font)
        drag_text = self.locale().text("el.upload.drag", "将文件拖到此处，或")
        click_text = self.locale().text("el.upload.click", "点击上传")
        text_y = icon_rect.bottom() + gap
        text_h = metrics.height()
        total_w = metrics.horizontalAdvance(drag_text) + metrics.horizontalAdvance(click_text)
        start_x = rect.center().x() - total_w / 2.0
        base_color = self.color("TextRegular" if self.isEnabled() else "TextDisabled")
        click_color = self.color("Primary" if self.isEnabled() else "TextDisabled")
        draw_text(
            painter,
            QRectF(start_x, text_y, metrics.horizontalAdvance(drag_text) + 1.0, text_h),
            drag_text,
            text_font,
            base_color,
            align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
        )
        draw_text(
            painter,
            QRectF(
                start_x + metrics.horizontalAdvance(drag_text),
                text_y,
                metrics.horizontalAdvance(click_text) + 1.0,
                text_h,
            ),
            click_text,
            text_font,
            click_color,
            align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
        )
        if self.tip:
            hint_font = self.make_font("ElUploadHintFontSize", 400)
            hint_h = QFontMetricsF(hint_font).height()
            draw_text(
                painter,
                QRectF(rect.left() + pad[0], text_y + text_h + gap, max(0.0, rect.width() - pad[0] - pad[2]), hint_h),
                self.tip,
                hint_font,
                self.color("TextSecondary" if self.isEnabled() else "TextDisabled"),
                align=Qt.AlignmentFlag.AlignCenter,
                elide=True,
            )

    def _paint_button(self, painter: QPainter, rect: QRectF) -> None:
        bm = self._button_metrics()
        radius = float(self.token("ElUploadButtonRadius"))
        border_w = float(self.token("ElUploadBorderWidth")[0])
        if not self.isEnabled():
            bg, border, fg = self.color("DisabledBg"), self.color("DisabledBorder"), self.color("DisabledText")
        elif self._hover_trigger:
            bg, border, fg = self.color("PrimaryLight9"), self.color("PrimaryLight7"), self.color("Primary")
        else:
            bg, border, fg = self.color("BgBase"), self.color("Border"), self.color("TextRegular")
        paint_box(painter, rect, bg=bg, border=border, border_width=border_w, radius=radius)
        draw_text(
            painter,
            rect,
            bm["text"],
            bm["font"],
            fg,
            align=Qt.AlignmentFlag.AlignCenter,
            elide=True,
        )
        if self.tip:
            gap = float(self.token("ElUploadButtonGap")[1])
            hint_font = self.make_font("ElUploadHintFontSize", 400)
            hint_h = QFontMetricsF(hint_font).height()
            draw_text(
                painter,
                QRectF(0.0, rect.bottom() + gap, float(self.width()), hint_h),
                self.tip,
                hint_font,
                self.color("TextSecondary" if self.isEnabled() else "TextDisabled"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )

    def _paint_file_row(self, painter: QPainter, row: QRectF, file: ElUploadFile) -> None:
        radius = float(self.token("ElUploadItemRadius"))
        pad = self.token("ElUploadItemPadding")
        gap = float(self.token("ElUploadItemGap")[0])
        remove_size = float(self.token("ElUploadRemoveSize"))
        item_font = self.make_font("ElUploadItemFontSize", 400)
        status_font = self.make_font("ElUploadStatusFontSize", 400)
        metrics = QFontMetricsF(item_font)
        hovered = self._hover_file is file
        if hovered:
            paint_box(painter, row, bg=self.color("FillLight"), radius=radius)
        left = row.left() + pad[0]
        right = row.right() - pad[2]
        cy = row.center().y()
        icon_rect = QRectF(left, cy - remove_size / 2.0, remove_size, remove_size)
        ElIcons.paint(
            painter,
            icon_rect,
            "document",
            self.color("TextSecondary" if self.isEnabled() else "TextDisabled"),
        )
        remove_rect = QRectF(right - remove_size, cy - remove_size / 2.0, remove_size, remove_size)
        remove_hovered = self._hover_remove is file
        remove_color = self.color(
            "Danger"
            if remove_hovered and self.isEnabled()
            else ("TextDisabled" if not self.isEnabled() else "TextSecondary")
        )
        ElIcons.paint(painter, remove_rect, "delete", remove_color)
        status_text = self._status_text(file)
        status_metrics = QFontMetricsF(status_font)
        status_w = status_metrics.horizontalAdvance(status_text)
        status_rect = QRectF(
            remove_rect.left() - gap - status_w - 1.0,
            row.top(),
            status_w + 1.0,
            row.height(),
        )
        draw_text(
            painter,
            status_rect,
            status_text,
            status_font,
            self._status_color(file),
            align=Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter,
        )
        name_left = icon_rect.right() + gap
        name_right = status_rect.left() - gap
        progress_h = float(self.token("ElUploadProgressHeight"))
        show_progress = file.status == "Uploading"
        name_bottom = row.bottom() - (progress_h if show_progress else 0.0)
        draw_text(
            painter,
            QRectF(name_left, row.top(), max(0.0, name_right - name_left), max(0.0, name_bottom - row.top())),
            file.name,
            item_font,
            self.color("TextRegular" if self.isEnabled() else "TextDisabled"),
            align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            elide=True,
        )
        if show_progress:
            radius_bar = float(self.token("ElUploadProgressRadius"))
            track = QRectF(name_left, row.bottom() - progress_h, max(0.0, name_right - name_left), progress_h)
            if track.width() > 0:
                paint_box(painter, track, bg=self.color("Fill"), radius=min(radius_bar, progress_h / 2.0))
                ratio = _clamp(file.percentage / 100.0, 0.0, 1.0)
                fill = QRectF(track.left(), track.top(), track.width() * ratio, track.height())
                if fill.width() > 0:
                    paint_box(
                        painter,
                        fill,
                        bg=self._status_color(file),
                        radius=min(radius_bar, progress_h / 2.0),
                    )
        self._file_rects.append((row, file))
        self._remove_rects.append((remove_rect, file))

    def paint_content(self, painter: QPainter) -> None:
        info = self._layout()
        self._trigger_rect = info["trigger"]
        self._file_rects = []
        self._remove_rects = []
        if self._drag:
            drag_rect = QRectF(0.0, 0.0, float(self.width()), info["header_h"])
            self._paint_drag_area(painter, drag_rect)
        else:
            self._paint_button(painter, info["button_rect"])
        for row, file in info["rows"]:
            self._paint_file_row(painter, row, file)

    # -- 交互 -------------------------------------------------------------
    def _refresh_hover(self, pos: QPointF) -> None:
        over_trigger = self._trigger_rect.contains(pos) if not self._trigger_rect.isEmpty() else False
        hover_file = None
        for row, file in self._file_rects:
            if row.contains(pos):
                hover_file = file
                break
        hover_remove = None
        for rect, file in self._remove_rects:
            if rect.adjusted(-2.0, -2.0, 2.0, 2.0).contains(pos):
                hover_remove = file
                break
        if (
            over_trigger != self._hover_trigger
            or hover_file is not self._hover_file
            or hover_remove is not self._hover_remove
        ):
            self._hover_trigger = over_trigger
            self._hover_file = hover_file
            self._hover_remove = hover_remove
            self.update()

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        self._refresh_hover(event.position())
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_trigger or self._hover_file is not None or self._hover_remove is not None:
            self._hover_trigger = False
            self._hover_file = None
            self._hover_remove = None
            self.update()
        super().leaveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            pos = event.position()
            if self.isEnabled():
                for rect, file in self._remove_rects:
                    if rect.adjusted(-2.0, -2.0, 2.0, 2.0).contains(pos):
                        self.remove_file(file)
                        event.accept()
                        return
                if not self._trigger_rect.isEmpty() and self._trigger_rect.contains(pos):
                    self.trigger_upload()
                    event.accept()
                    return
            event.accept()
            return
        super().mouseReleaseEvent(event)


# ---------------------------------------------------------------------------
# ElTransfer
# ---------------------------------------------------------------------------


@dataclass
class _TransferItem:
    """穿梭框列表项（key / label / disabled）。"""

    key: Any
    label: str
    disabled: bool = False

    def __repr__(self) -> str:
        return f"_TransferItem({self.key!r}, {self.label!r})"


def _coerce_transfer_item(item, props: dict | None) -> _TransferItem:
    if isinstance(item, _TransferItem):
        return item
    mapping = props or {}
    key_field = str(mapping.get("key") or mapping.get("value") or "key")
    label_field = str(mapping.get("label") or "label")
    disabled_field = str(mapping.get("disabled") or "disabled")
    if isinstance(item, dict):
        label = item.get(label_field, item.get("label", ""))
        if key_field in item:
            key = item[key_field]
        elif "key" in item:
            key = item["key"]
        elif "value" in item:
            key = item["value"]
        elif "id" in item:
            key = item["id"]
        else:
            key = label
        disabled = bool(item.get(disabled_field, item.get("disabled", False)))
        return _TransferItem(key, str(label), disabled)
    return _TransferItem(item, str(item), False)


class ElTransfer(ElWidget):
    """穿梭框（对应 ``ElTransfer`` / ``el-transfer``）。

    左侧为待选列表、右侧为已选列表（``value`` 为右侧 key 列表），
    支持点击选中、通过中间按钮移动、可选搜索过滤与滚轮浏览。
    """

    changed = ElSignal()
    moved = ElSignal()

    def __init__(
        self,
        data: Iterable | None = None,
        *,
        value: Iterable | None = None,
        filterable: bool = True,
        filter_placeholder: str | None = None,
        titles=None,
        button_texts=None,
        disabled: bool = False,
        props: dict | None = None,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._props = dict(props or {})
        self._data: list[_TransferItem] = []
        self._value: list[Any] = []
        self._filterable = bool(filterable)
        self._filter_placeholder = filter_placeholder
        self._titles = tuple(titles) if titles is not None else None
        self._button_texts = self._normalize_button_texts(button_texts)
        self._disabled_flag = bool(disabled)
        self._left_selected: list[Any] = []
        self._right_selected: list[Any] = []
        self._left_filter = ""
        self._right_filter = ""
        self._left_scroll = 0.0
        self._right_scroll = 0.0
        self._hover_side: str | None = None
        self._hover_key: Any = None
        self._hover_button: str | None = None
        self._left_edit: QLineEdit | None = None
        self._right_edit: QLineEdit | None = None
        self._syncing_filters = False
        self._left_item_rects: list[tuple[QRectF, _TransferItem]] = []
        self._right_item_rects: list[tuple[QRectF, _TransferItem]] = []
        self._right_button_rect = QRectF()
        self._left_button_rect = QRectF()
        self.setMouseTracking(True)
        self.setFocusPolicy(Qt.FocusPolicy.StrongFocus)
        self.setSizePolicy(QSizePolicy.Policy.Fixed, QSizePolicy.Policy.Fixed)
        self.setEnabled(not self._disabled_flag)
        if self._filterable:
            self._create_edits()
        self.set_data(data or [])
        if value is not None:
            self.set_value(value, emit=False)

    @staticmethod
    def _normalize_button_texts(button_texts) -> tuple[str, str] | None:
        if button_texts is None:
            return None
        texts = list(button_texts)
        first = str(texts[0]) if len(texts) > 0 and texts[0] is not None else ""
        second = str(texts[1]) if len(texts) > 1 and texts[1] is not None else ""
        return (first, second)

    # -- 数据 / 值 --------------------------------------------------------
    @property
    def data(self) -> list[_TransferItem]:
        return list(self._data)

    @data.setter
    def data(self, items) -> None:
        self.set_data(items)

    def set_data(self, items: Iterable | None) -> None:
        self._data = [_coerce_transfer_item(item, self._props) for item in (items or [])]
        valid_keys = [item.key for item in self._data]
        self._value = [key for key in self._value if any(key == valid for valid in valid_keys)]
        self._left_selected = [key for key in self._left_selected if any(key == valid for valid in valid_keys)]
        self._right_selected = [key for key in self._right_selected if any(key == valid for valid in valid_keys)]
        self._left_scroll = 0.0
        self._right_scroll = 0.0
        self._refresh()

    @property
    def props(self) -> dict:
        return dict(self._props)

    @props.setter
    def props(self, mapping: dict | None) -> None:
        self._props = dict(mapping or {})
        self.set_data(self._data)

    @property
    def value(self) -> list:
        return list(self._value)

    @value.setter
    def value(self, val) -> None:
        self.set_value(val, emit=False)

    def set_value(self, val, *, emit: bool = True) -> None:
        if val is None:
            new: list[Any] = []
        elif isinstance(val, (list, tuple, set)):
            new = list(val)
        else:
            new = [val]
        changed = new != self._value
        self._value = new
        self._right_selected = [key for key in self._right_selected if any(key == item for item in new)]
        self._refresh()
        if changed and emit:
            self.changed.emit(self.value)

    @staticmethod
    def _contains(keys, key) -> bool:
        return any(item == key for item in keys)

    @property
    def left_items(self) -> list[_TransferItem]:
        return [item for item in self._data if not self._contains(self._value, item.key)]

    @property
    def right_items(self) -> list[_TransferItem]:
        result: list[_TransferItem] = []
        for key in self._value:
            found = next((item for item in self._data if item.key == key), None)
            if found is not None:
                result.append(found)
        return result

    @property
    def left_selected(self) -> list:
        return list(self._left_selected)

    @property
    def right_selected(self) -> list:
        return list(self._right_selected)

    def clear_selection(self) -> None:
        self._left_selected = []
        self._right_selected = []
        self.update()

    # -- 基本属性 ---------------------------------------------------------
    @property
    def filterable(self) -> bool:
        return self._filterable

    @filterable.setter
    def filterable(self, flag: bool) -> None:
        flag = bool(flag)
        if flag == self._filterable:
            return
        self._filterable = flag
        if flag:
            self._create_edits()
        else:
            self._destroy_edits()
        self._refresh()

    @property
    def filter_placeholder(self) -> str:
        if self._filter_placeholder is not None:
            return str(self._filter_placeholder)
        return self.locale().text("el.transfer.filterPlaceholder", "请输入搜索内容")

    @filter_placeholder.setter
    def filter_placeholder(self, value: str | None) -> None:
        self._filter_placeholder = value
        self._sync_edit_styles()
        self.update()

    @property
    def titles(self) -> tuple[str, str]:
        if self._titles is not None and len(self._titles) >= 2:
            return (str(self._titles[0]), str(self._titles[1]))
        locale = self.locale()
        return (
            locale.text("el.transfer.leftTitle", "列表 1"),
            locale.text("el.transfer.rightTitle", "列表 2"),
        )

    @titles.setter
    def titles(self, value) -> None:
        self._titles = tuple(value) if value is not None else None
        self._refresh()

    @property
    def button_texts(self) -> tuple[str, str]:
        if self._button_texts is None:
            return ("", "")
        return self._button_texts

    @button_texts.setter
    def button_texts(self, value) -> None:
        self._button_texts = self._normalize_button_texts(value)
        self._refresh()

    @property
    def disabled(self) -> bool:
        return not self.isEnabled()

    @disabled.setter
    def disabled(self, flag: bool) -> None:
        self.setEnabled(not bool(flag))
        self._sync_edit_styles()

    # -- 过滤输入框 -------------------------------------------------------
    def _create_edits(self) -> None:
        for side in ("left", "right"):
            if self._edit(side) is not None:
                continue
            edit = QLineEdit(self)
            edit.setFrame(False)
            edit.setClearButtonEnabled(False)
            edit.textChanged.connect(lambda text, s=side: self._on_filter_changed(s, text))
            edit.installEventFilter(self)
            if side == "left":
                self._left_edit = edit
            else:
                self._right_edit = edit
        self._sync_edit_styles()
        self._layout_edits()

    def _destroy_edits(self) -> None:
        for attr in ("_left_edit", "_right_edit"):
            edit = getattr(self, attr)
            if edit is not None:
                edit.hide()
                edit.deleteLater()
                setattr(self, attr, None)
        self._left_filter = ""
        self._right_filter = ""

    def _edit(self, side: str) -> QLineEdit | None:
        return self._left_edit if side == "left" else self._right_edit

    def _filter_text(self, side: str) -> str:
        return self._left_filter if side == "left" else self._right_filter

    def _on_filter_changed(self, side: str, text: str) -> None:
        if self._syncing_filters:
            return
        if side == "left":
            self._left_filter = str(text or "")
            self._left_scroll = 0.0
        else:
            self._right_filter = str(text or "")
            self._right_scroll = 0.0
        self.update()

    def _sync_edit_styles(self) -> None:
        if not hasattr(self, "_left_edit"):
            return
        font = self.make_font("ElTransferItemFontSize", 400)
        pad = self.token("ElTransferFilterPadding")
        border_w = float(self.token("ElTransferBorderWidth")[0])
        radius = float(self.token("ElTransferItemRadius"))
        fg = self.color("TextDisabled" if not self.isEnabled() else "TextRegular").to_hex()
        bg = self.color("DisabledBg" if not self.isEnabled() else "BgBase").to_hex()
        border = self.color("DisabledBorder" if not self.isEnabled() else "Border").to_hex()
        placeholder = self._resolved_filter_placeholder()
        for edit in (self._left_edit, self._right_edit):
            if edit is None:
                continue
            edit.setFont(font)
            palette = edit.palette()
            palette.setColor(QPalette.ColorRole.PlaceholderText, to_qcolor(self.color("TextPlaceholder")))
            palette.setColor(QPalette.ColorRole.Text, to_qcolor(self.color("TextRegular")))
            edit.setPalette(palette)
            edit.setStyleSheet(
                "QLineEdit {"
                f" background: {bg};"
                f" border: {border_w:.1f}px solid {border};"
                f" border-radius: {radius:.1f}px;"
                f" padding: {pad[1]:.1f}px {pad[2]:.1f}px {pad[3]:.1f}px {pad[0]:.1f}px;"
                f" color: {fg};"
                f" selection-background-color: {self.color('PrimaryLight5').to_hex()};"
                f" selection-color: {self.color('TextPrimary').to_hex()};"
                " }"
            )
            edit.setPlaceholderText(placeholder)
            edit.setEnabled(self.isEnabled())

    def _resolved_filter_placeholder(self) -> str:
        return self.filter_placeholder

    def _filter_height(self) -> float:
        if not self._filterable:
            return 0.0
        pad = self.token("ElTransferFilterPadding")
        font = self.make_font("ElTransferItemFontSize", 400)
        border_w = float(self.token("ElTransferBorderWidth")[0])
        metrics = QFontMetricsF(font)
        return metrics.height() + pad[1] + pad[3] + border_w * 2.0

    def _layout_edits(self) -> None:
        if not self._filterable:
            return
        _left, _right, _rb, _lb = self._panel_rects()
        border_w = float(self.token("ElTransferBorderWidth")[0])
        header_h = float(self.token("ElTransferHeaderHeight"))
        filter_h = self._filter_height()
        for side, edit, panel in (("left", self._left_edit, _left), ("right", self._right_edit, _right)):
            if edit is None:
                continue
            rect = QRectF(
                panel.left() + border_w,
                panel.top() + header_h,
                max(1.0, panel.width() - border_w * 2.0),
                max(1.0, filter_h),
            )
            edit.setGeometry(
                int(round(rect.left())),
                int(round(rect.top())),
                max(1, int(round(rect.width()))),
                max(1, int(round(rect.height()))),
            )

    # -- 度量与布局 -------------------------------------------------------
    def _panel_rects(self) -> tuple[QRectF, QRectF, QRectF, QRectF]:
        list_w = float(self.token("ElTransferListWidth"))
        list_h = float(self.token("ElTransferListHeight"))
        gap = float(self.token("ElTransferGap"))
        btn_w = float(self.token("ElTransferButtonWidth"))
        btn_h = float(self.token("ElTransferButtonHeight"))
        btn_gap_token = self.token("ElTransferButtonGap")
        btn_gap = float(btn_gap_token[1]) if btn_gap_token[1] > 0 else float(btn_gap_token[3])
        left = QRectF(0.0, 0.0, list_w, list_h)
        buttons_x = list_w + gap
        right = QRectF(buttons_x + btn_w + gap, 0.0, list_w, list_h)
        total_btn_h = btn_h * 2.0 + btn_gap
        start_y = (list_h - total_btn_h) / 2.0
        right_btn = QRectF(buttons_x, start_y, btn_w, btn_h)
        left_btn = QRectF(buttons_x, start_y + btn_h + btn_gap, btn_w, btn_h)
        return left, right, right_btn, left_btn

    def _visible_items(self, side: str) -> list[_TransferItem]:
        items = self.left_items if side == "left" else self.right_items
        query = self._filter_text(side).strip().lower()
        if not query:
            return items
        return [
            item
            for item in items
            if query in item.label.lower() or query in str(item.key).lower()
        ]

    def _panel_layout(self, side: str) -> dict:
        left, right, right_btn, left_btn = self._panel_rects()
        panel = left if side == "left" else right
        border_w = float(self.token("ElTransferBorderWidth")[0])
        header_h = float(self.token("ElTransferHeaderHeight"))
        filter_h = self._filter_height() if self._filterable else 0.0
        list_top = panel.top() + header_h + filter_h
        list_rect = QRectF(
            panel.left() + border_w,
            list_top,
            max(0.0, panel.width() - border_w * 2.0),
            max(0.0, panel.bottom() - border_w - list_top),
        )
        edit_rect = QRectF(
            panel.left() + border_w,
            panel.top() + header_h,
            max(0.0, panel.width() - border_w * 2.0),
            filter_h,
        )
        items = self._visible_items(side)
        item_h = float(self.token("ElTransferItemHeight"))
        total_h = len(items) * item_h
        scroll = self._left_scroll if side == "left" else self._right_scroll
        scroll = _clamp(scroll, 0.0, max(0.0, total_h - list_rect.height()))
        if side == "left":
            self._left_scroll = scroll
        else:
            self._right_scroll = scroll
        rows: list[tuple[QRectF, _TransferItem]] = []
        for index, item in enumerate(items):
            top = list_rect.top() + index * item_h - scroll
            if top + item_h < list_rect.top() or top > list_rect.bottom():
                continue
            rows.append((QRectF(list_rect.left(), top, list_rect.width(), item_h), item))
        return {
            "panel": panel,
            "list_rect": list_rect,
            "edit_rect": edit_rect,
            "items": items,
            "rows": rows,
            "header_h": header_h,
            "filter_h": filter_h,
        }

    def sizeHint(self) -> QSize:  # noqa: N802
        list_w = float(self.token("ElTransferListWidth"))
        list_h = float(self.token("ElTransferListHeight"))
        gap = float(self.token("ElTransferGap"))
        btn_w = float(self.token("ElTransferButtonWidth"))
        return QSize(
            int(round(list_w * 2.0 + gap * 2.0 + btn_w)),
            int(round(list_h)),
        )

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        return self.sizeHint()

    def resizeEvent(self, event) -> None:  # noqa: N802
        super().resizeEvent(event)
        self._layout_edits()

    def _refresh(self) -> None:
        self._sync_edit_styles()
        self._layout_edits()
        super()._refresh()

    # -- 移动操作 ---------------------------------------------------------
    def _can_move_right(self) -> bool:
        if not self.isEnabled():
            return False
        return any(
            (not item.disabled) and self._contains(self._left_selected, item.key)
            for item in self.left_items
        )

    def _can_move_left(self) -> bool:
        if not self.isEnabled():
            return False
        return any(
            (not item.disabled) and self._contains(self._right_selected, item.key)
            for item in self.right_items
        )

    def _emit_moved(self, moved_keys: list, direction: str) -> None:
        self._refresh()
        self.changed.emit(self.value)
        self.moved.emit(list(moved_keys), direction)

    def move_to_right(self, keys=None) -> list:
        """把指定 key（默认左侧选中项）移到右侧，返回实际移动的 key 列表。"""
        if not self.isEnabled():
            return []
        left_items = self.left_items
        if keys is None:
            wanted = [
                item.key
                for item in left_items
                if (not item.disabled) and self._contains(self._left_selected, item.key)
            ]
        else:
            wanted = list(keys) if isinstance(keys, (list, tuple, set)) else [keys]
        valid = [
            item.key
            for item in left_items
            if (not item.disabled) and self._contains(wanted, item.key)
        ]
        if not valid:
            return []
        for key in valid:
            if not self._contains(self._value, key):
                self._value = list(self._value) + [key]
        self._left_selected = [key for key in self._left_selected if not self._contains(valid, key)]
        self._right_selected = [key for key in self._right_selected if not self._contains(valid, key)]
        self._emit_moved(valid, "right")
        return valid

    def move_to_left(self, keys=None) -> list:
        """把指定 key（默认右侧选中项）移回左侧，返回实际移动的 key 列表。"""
        if not self.isEnabled():
            return []
        right_items = self.right_items
        if keys is None:
            wanted = [
                item.key
                for item in right_items
                if (not item.disabled) and self._contains(self._right_selected, item.key)
            ]
        else:
            wanted = list(keys) if isinstance(keys, (list, tuple, set)) else [keys]
        valid = [
            item.key
            for item in right_items
            if (not item.disabled) and self._contains(wanted, item.key)
        ]
        if not valid:
            return []
        self._value = [key for key in self._value if not self._contains(valid, key)]
        self._right_selected = [key for key in self._right_selected if not self._contains(valid, key)]
        self._left_selected = [key for key in self._left_selected if not self._contains(valid, key)]
        self._emit_moved(valid, "left")
        return valid

    # -- 绘制 -------------------------------------------------------------
    def _paint_panel(self, painter: QPainter, side: str, layout: dict) -> None:
        panel = layout["panel"]
        border_w = float(self.token("ElTransferBorderWidth")[0])
        radius = float(self.token("ElTransferRadius"))
        if not self.isEnabled():
            bg, border = self.color("DisabledBg"), self.color("DisabledBorder")
        else:
            bg, border = self.color("BgBase"), self.color("Border")
        paint_box(painter, panel, bg=bg, border=border, border_width=border_w, radius=radius)
        header_h = layout["header_h"]
        header_pad = self.token("ElTransferHeaderPadding")
        header_font = self.make_font(
            "ElTransferHeaderFontSize",
            int(self.token("ElTransferHeaderFontWeight")),
        )
        titles = self.titles
        title = titles[0] if side == "left" else titles[1]
        all_items = self.left_items if side == "left" else self.right_items
        selected = self._left_selected if side == "left" else self._right_selected
        selected_count = sum(1 for item in all_items if self._contains(selected, item.key))
        count_text = f"{selected_count}/{len(all_items)}"
        count_font = self.make_font("ElTransferHeaderFontSize", 400)
        count_metrics = QFontMetricsF(count_font)
        count_w = count_metrics.horizontalAdvance(count_text)
        header_rect = QRectF(panel.left(), panel.top(), panel.width(), header_h)
        draw_text(
            painter,
            QRectF(
                header_rect.left() + header_pad[0],
                header_rect.top(),
                max(0.0, header_rect.width() - header_pad[0] - header_pad[2] - count_w),
                header_rect.height(),
            ),
            title,
            header_font,
            self.color("TextPrimary" if self.isEnabled() else "TextDisabled"),
            align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            elide=True,
        )
        draw_text(
            painter,
            QRectF(
                header_rect.right() - header_pad[2] - count_w,
                header_rect.top(),
                count_w + 1.0,
                header_rect.height(),
            ),
            count_text,
            count_font,
            self.color("TextSecondary" if self.isEnabled() else "TextDisabled"),
            align=Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter,
        )
        pen = QPen(to_qcolor(self.color("BorderLight")))
        pen.setWidthF(border_w)
        painter.setPen(pen)
        line_y = header_rect.bottom()
        painter.drawLine(QPointF(panel.left(), line_y), QPointF(panel.right(), line_y))

        list_rect = layout["list_rect"]
        rows = layout["rows"]
        item_font = self.make_font("ElTransferItemFontSize", 400)
        item_pad = self.token("ElTransferItemPadding")
        item_radius = float(self.token("ElTransferItemRadius"))
        painter.save()
        painter.setClipRect(list_rect)
        if not rows and not layout["items"]:
            draw_text(
                painter,
                list_rect,
                self.locale().text("el.common.empty", "暂无数据"),
                self.make_font("ElTransferEmptyFontSize", 400),
                self.color("TextPlaceholder"),
                align=Qt.AlignmentFlag.AlignCenter,
            )
        for row, item in rows:
            selected_key = self._contains(selected, item.key)
            hovered = (
                self._hover_side == side
                and self._hover_key == item.key
                and not item.disabled
            )
            if selected_key:
                paint_box(
                    painter,
                    row,
                    bg=self.color("PrimaryLight9" if self.isEnabled() else "FillLight"),
                    radius=item_radius,
                )
            elif hovered:
                paint_box(painter, row, bg=self.color("FillLight"), radius=item_radius)
            if not self.isEnabled() or item.disabled:
                fg = self.color("TextDisabled")
            elif selected_key:
                fg = self.color("Primary")
            else:
                fg = self.color("TextRegular")
            draw_text(
                painter,
                QRectF(
                    row.left() + item_pad[0],
                    row.top(),
                    max(0.0, row.width() - item_pad[0] - item_pad[2]),
                    row.height(),
                ),
                item.label,
                item_font,
                fg,
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
        painter.restore()

    def _paint_button(self, painter: QPainter, rect: QRectF, direction: str) -> None:
        enabled = self._can_move_right() if direction == "right" else self._can_move_left()
        radius = float(self.token("ElTransferRadius"))
        border_w = float(self.token("ElTransferBorderWidth")[0])
        hovered = self._hover_button == direction and enabled
        if not enabled:
            bg, border, fg = self.color("DisabledBg"), self.color("DisabledBorder"), self.color("DisabledText")
        elif hovered:
            bg, border, fg = self.color("PrimaryLight3"), self.color("PrimaryLight3"), self.color("White")
        else:
            bg, border, fg = self.color("Primary"), self.color("Primary"), self.color("White")
        paint_box(painter, rect, bg=bg, border=border, border_width=border_w, radius=radius)
        texts = self.button_texts
        text = texts[0] if direction == "right" else texts[1]
        if text:
            font = self.make_font("ElTransferItemFontSize", 400)
            draw_text(painter, rect, text, font, fg, align=Qt.AlignmentFlag.AlignCenter, elide=True)
            return
        icon = "arrow-right" if direction == "right" else "arrow-left"
        icon_size = min(rect.width(), rect.height()) * 0.45
        icon_rect = QRectF(
            rect.center().x() - icon_size / 2.0,
            rect.center().y() - icon_size / 2.0,
            icon_size,
            icon_size,
        )
        ElIcons.paint(painter, icon_rect, icon, fg)

    def paint_content(self, painter: QPainter) -> None:
        _left, _right, right_btn, left_btn = self._panel_rects()
        self._right_button_rect = right_btn
        self._left_button_rect = left_btn
        left_layout = self._panel_layout("left")
        right_layout = self._panel_layout("right")
        self._left_item_rects = list(left_layout["rows"])
        self._right_item_rects = list(right_layout["rows"])
        self._paint_panel(painter, "left", left_layout)
        self._paint_panel(painter, "right", right_layout)
        self._paint_button(painter, right_btn, "right")
        self._paint_button(painter, left_btn, "left")

    # -- 交互 -------------------------------------------------------------
    def _hit_item(self, pos: QPointF):
        left_layout = self._panel_layout("left")
        for row, item in left_layout["rows"]:
            if row.contains(pos):
                return "left", item
        right_layout = self._panel_layout("right")
        for row, item in right_layout["rows"]:
            if row.contains(pos):
                return "right", item
        return None

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        pos = event.position()
        hit = self._hit_item(pos)
        hover_side = hit[0] if hit is not None else None
        hover_key = hit[1].key if hit is not None else None
        hover_button = None
        _left, _right, right_btn, left_btn = self._panel_rects()
        if right_btn.contains(pos):
            hover_button = "right"
        elif left_btn.contains(pos):
            hover_button = "left"
        if (
            hover_side != self._hover_side
            or hover_key != self._hover_key
            or hover_button != self._hover_button
        ):
            self._hover_side = hover_side
            self._hover_key = hover_key
            self._hover_button = hover_button
            self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_side is not None or self._hover_button is not None:
            self._hover_side = None
            self._hover_key = None
            self._hover_button = None
            self.update()
        super().leaveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            if not self.isEnabled():
                event.accept()
                return
            pos = event.position()
            _left, _right, right_btn, left_btn = self._panel_rects()
            if right_btn.contains(pos):
                self.move_to_right()
                event.accept()
                return
            if left_btn.contains(pos):
                self.move_to_left()
                event.accept()
                return
            hit = self._hit_item(pos)
            if hit is not None:
                side, item = hit
                if not item.disabled:
                    selected = self._left_selected if side == "left" else self._right_selected
                    if self._contains(selected, item.key):
                        new = [key for key in selected if key != item.key]
                    else:
                        new = list(selected) + [item.key]
                    if side == "left":
                        self._left_selected = new
                    else:
                        self._right_selected = new
                    self.update()
                event.accept()
                return
            event.accept()
            return
        super().mouseReleaseEvent(event)

    def wheelEvent(self, event) -> None:  # noqa: N802
        _left, _right, _rb, _lb = self._panel_rects()
        pos = event.position()
        side = None
        if _left.contains(pos):
            side = "left"
        elif _right.contains(pos):
            side = "right"
        if side is None:
            super().wheelEvent(event)
            return
        item_h = float(self.token("ElTransferItemHeight"))
        delta = -event.angleDelta().y() / 120.0 * item_h
        if delta:
            if side == "left":
                self._left_scroll = max(0.0, self._left_scroll + delta)
            else:
                self._right_scroll = max(0.0, self._right_scroll + delta)
            self.update()
            event.accept()
            return
        super().wheelEvent(event)

    def eventFilter(self, obj, event) -> bool:  # noqa: N802
        if obj in (self._left_edit, self._right_edit) and event.type() == QEvent.Type.KeyPress:
            if event.key() == Qt.Key.Key_Escape:
                edit = obj
                edit.clear()
                return True
        return super().eventFilter(obj, event)


# ---------------------------------------------------------------------------
# ElColorPicker
# ---------------------------------------------------------------------------


def _hsv_to_elcolor(hue: float, sat: float, val: float, alpha: int) -> ElColor:
    """HSV（hue 0~360、sat/val 0~1、alpha 0~255）→ ElColor。"""
    h = int(round(hue)) % 360
    s = int(round(_clamp(sat, 0.0, 1.0) * 255.0))
    v = int(round(_clamp(val, 0.0, 1.0) * 255.0))
    a = int(_clamp(float(alpha), 0.0, 255.0))
    color = QColor()
    color.setHsv(h, s, v, a)
    return ElColor(color.alpha(), color.red(), color.green(), color.blue())


def _elcolor_to_hsv(color: ElColor, fallback_hue: float = 0.0):
    """ElColor → (hue 0~360, sat 0~1, val 0~1, alpha 0~255)。"""
    qc = to_qcolor(color)
    h, s, v, a = qc.getHsv()
    if h < 0:
        h = int(round(fallback_hue)) % 360
    return float(h), s / 255.0, v / 255.0, float(a)


class _ColorPanel(ElOverlay):
    """ElColorPicker 的颜色选择面板（SV 方块 / 色相条 / alpha 条 / hex 输入 / 预设色块）。"""

    _padding_token = "ElColorPickerDropdownPadding"
    _radius_token = "ElColorPickerRadius"

    def __init__(self, owner: "ElColorPicker") -> None:
        super().__init__(
            placement=ElOverlayPlacement.BOTTOM_START,
            offset=float(ElTheme.token("ElColorPickerDropdownOffset")),
            show_arrow=False,
        )
        self._owner = owner
        self._h = 0.0
        self._s = 0.0
        self._v = 0.0
        self._a = 255.0
        self._old_color: ElColor | None = None
        self._rgb_color: ElColor | None = None
        self._drag: str | None = None
        self._syncing = False
        self._sv_rect = QRectF()
        self._hue_rect = QRectF()
        self._alpha_rect = QRectF()
        self._hex_rect = QRectF()
        self._preset_rects: list[tuple[QRectF, ElColor]] = []
        line = QLineEdit(self)
        line.setFrame(False)
        line.setTextMargins(0, 0, 0, 0)
        line.textChanged.connect(self._on_hex_edited)
        line.returnPressed.connect(self._on_hex_enter)
        line.installEventFilter(self)
        self._line = line
        self._sync_line_style()
        self._sync_from_owner(snapshot=True)

    # -- 与字段同步 -------------------------------------------------------
    def _alpha_visible(self) -> bool:
        return bool(self._owner.alpha and self._owner.show_alpha)

    def _hsv_color(self) -> ElColor:
        alpha = int(round(self._a)) if self._owner.alpha else 255
        return _hsv_to_elcolor(self._h, self._s, self._v, alpha)

    def _current_color(self) -> ElColor:
        alpha = int(round(self._a)) if self._owner.alpha else 255
        if self._rgb_color is not None:
            return self._rgb_color.with_alpha(alpha)
        return self._hsv_color()

    def _set_from_color(self, color: ElColor) -> None:
        h, s, v, a = _elcolor_to_hsv(color, self._h)
        self._h, self._s, self._v, self._a = h, s, v, a
        self._rgb_color = ElColor(_ALPHA_OPAQUE, color.r, color.g, color.b)

    def _sync_from_owner(self, *, snapshot: bool = False) -> None:
        current = self._owner.color
        if snapshot:
            self._old_color = current
        if current is None:
            current = ElTheme.color("Primary")
        self._set_from_color(current)
        self._sync_line_text()

    def _sync_line_text(self) -> None:
        color = self._current_color()
        text = _format_hex_color(color, self._owner.alpha)
        self._syncing = True
        try:
            self._line.setText(text)
        finally:
            self._syncing = False

    def _apply(self, *, sync_hex: bool = True, emit: bool = True) -> None:
        color = self._hsv_color()
        if not self._owner.alpha:
            color = color.with_alpha(_ALPHA_OPAQUE)
        self._rgb_color = ElColor(_ALPHA_OPAQUE, color.r, color.g, color.b)
        if sync_hex:
            self._sync_line_text()
        self._owner._apply_picker_color(color, emit=emit)
        self.update()

    def _apply_exact(self, color: ElColor, *, sync_hex: bool = True, emit: bool = True) -> None:
        """直接应用精确颜色（避免 HSV 往返导致的 RGB 漂移）。"""
        if not self._owner.alpha:
            color = color.with_alpha(_ALPHA_OPAQUE)
        self._rgb_color = ElColor(_ALPHA_OPAQUE, color.r, color.g, color.b)
        if sync_hex:
            self._syncing = True
            try:
                self._line.setText(_format_hex_color(color, self._owner.alpha))
            finally:
                self._syncing = False
        self._owner._apply_picker_color(color, emit=emit)
        self.update()

    def sync_from_owner(self) -> None:
        self._sync_from_owner(snapshot=False)
        self.update()

    # -- 布局 -------------------------------------------------------------
    def _content_rect(self) -> QRectF:
        surface = self._surface_rect()
        pad = self._content_padding()
        return QRectF(
            surface.left() + pad[0],
            surface.top() + pad[1],
            max(0.0, surface.width() - pad[0] - pad[2]),
            max(0.0, surface.height() - pad[1] - pad[3]),
        )

    def _body_width(self) -> float:
        pad = self._content_padding()
        return max(1.0, float(ElTheme.token("ElColorPickerPanelWidth")) - pad[0] - pad[2])

    def _compute_layout(self, content: QRectF) -> dict:
        owner = self._owner
        gap = float(owner.token("ElColorPickerSectionGap")[1])
        bar_h = float(owner.token("ElColorPickerSwatchSize"))
        swatch_h = float(owner.token("ElColorPickerPresetSize"))
        input_h = float(owner.token("ElColorPickerInputHeight"))
        hex_margin = float(owner.token("ElColorPickerHexRowMargin")[1])
        sv_rect = QRectF(content.left(), content.top(), content.width(), content.width() * 0.62)
        y = sv_rect.bottom() + gap
        hue_rect = QRectF(content.left(), y, content.width(), bar_h)
        y = hue_rect.bottom()
        alpha_rect = QRectF()
        if self._alpha_visible():
            y += gap
            alpha_rect = QRectF(content.left(), y, content.width(), bar_h)
            y = alpha_rect.bottom()
        y += gap
        swatch_rect = QRectF(content.left(), y, content.width(), swatch_h)
        y = swatch_rect.bottom() + hex_margin
        hex_row = QRectF(content.left(), y, content.width(), input_h)
        y = hex_row.bottom()
        presets: list[tuple[QRectF, ElColor]] = []
        if owner.predefine:
            y += gap
            size = float(owner.token("ElColorPickerPresetSize"))
            preset_gap = owner.token("ElColorPickerPresetGap")
            gap_x = float(preset_gap[0])
            gap_y = float(preset_gap[1])
            columns = max(1, int((content.width() + gap_x) // (size + gap_x)))
            for index, value in enumerate(owner.predefine):
                color = _parse_hex_color(value)
                if color is None:
                    continue
                col = index % columns
                row = index // columns
                rect = QRectF(
                    content.left() + col * (size + gap_x),
                    y + row * (size + gap_y),
                    size,
                    size,
                )
                presets.append((rect, color))
            rows = (len(owner.predefine) + columns - 1) // columns if owner.predefine else 0
            if rows > 0:
                y += rows * size + (rows - 1) * gap_y
        total_h = max(1.0, y - content.top())
        return {
            "sv": sv_rect,
            "hue": hue_rect,
            "alpha": alpha_rect,
            "swatch": swatch_rect,
            "hex_row": hex_row,
            "presets": presets,
            "height": total_h,
        }

    def _hex_input_rect(self, content: QRectF, layout: dict) -> QRectF:
        owner = self._owner
        row = layout["hex_row"]
        label_font = owner.make_font("ElColorPickerLabelFontSize", 400)
        label_w = QFontMetricsF(label_font).horizontalAdvance("HEX")
        gap = float(owner.token("ElColorPickerSwatchMargin")[2])
        left = row.left() + label_w + gap
        return QRectF(left, row.top(), max(1.0, row.right() - left), row.height())

    def _layout_line(self) -> None:
        if not self.isVisible() and not self.is_open:
            return
        content = self._content_rect()
        if content.width() <= 0 or content.height() <= 0:
            return
        layout = self._compute_layout(content)
        rect = self._hex_input_rect(content, layout)
        self._hex_rect = rect
        self._line.setGeometry(
            int(round(rect.left())),
            int(round(rect.top())),
            max(1, int(round(rect.width()))),
            max(1, int(round(rect.height()))),
        )

    # -- ElOverlay 接口 ---------------------------------------------------
    def _desired_width(self) -> float | None:
        return float(ElTheme.token("ElColorPickerPanelWidth"))

    def body_size_hint(self) -> QSize:
        pad = self._content_padding()
        body_w = self._body_width()
        layout = self._compute_layout(QRectF(0.0, 0.0, body_w, 10000.0))
        return QSize(int(round(body_w)), int(round(layout["height"])))

    def show_at(self, anchor=None) -> None:
        self._drag = None
        super().show_at(anchor)
        self._layout_line()
        self.update()

    def resizeEvent(self, event) -> None:  # noqa: N802
        super().resizeEvent(event)
        self._layout_line()

    # -- QLineEdit 样式 ---------------------------------------------------
    def _sync_line_style(self) -> None:
        line = getattr(self, "_line", None)
        if line is None:
            return
        owner = self._owner
        font = owner.make_font("ElColorPickerInputFontSize", 400)
        line.setFont(font)
        palette = line.palette()
        palette.setColor(QPalette.ColorRole.PlaceholderText, to_qcolor(ElTheme.color("TextPlaceholder")))
        palette.setColor(QPalette.ColorRole.Text, to_qcolor(ElTheme.color("TextRegular")))
        line.setPalette(palette)
        pad = owner.token("ElColorPickerInputPadding")
        radius = float(owner.token("ElColorPickerInputRadius"))
        border_w = float(owner.token("ElColorPickerBorderWidth")[0])
        line.setStyleSheet(
            "QLineEdit {"
            f" background: {ElTheme.color('BgBase').to_hex()};"
            f" border: {border_w:.1f}px solid {ElTheme.color('Border').to_hex()};"
            f" border-radius: {radius:.1f}px;"
            f" padding-left: {pad[0]:.1f}px; padding-right: {pad[2]:.1f}px;"
            f" color: {ElTheme.color('TextRegular').to_hex()};"
            f" selection-background-color: {ElTheme.color('PrimaryLight5').to_hex()};"
            f" selection-color: {ElTheme.color('TextPrimary').to_hex()};"
            " }"
        )
        line.setPlaceholderText(_format_hex_color(ElTheme.color("Primary"), owner.alpha))

    def _refresh(self) -> None:
        self._sync_line_style()
        super()._refresh()

    # -- 输入框交互 -------------------------------------------------------
    def _on_hex_edited(self, text: str) -> None:
        if self._syncing:
            return
        color = _parse_hex_color(text)
        if color is None:
            return
        self._set_from_color(color)
        self._apply_exact(color, sync_hex=False, emit=True)

    def _on_hex_enter(self) -> None:
        color = _parse_hex_color(self._line.text())
        if color is None:
            self._sync_line_text()
            return
        self._set_from_color(color)
        self._apply_exact(color, sync_hex=True, emit=True)

    def eventFilter(self, obj, event) -> bool:  # noqa: N802
        if obj is self._line and event.type() == QEvent.Type.KeyPress:
            if event.key() == Qt.Key.Key_Escape:
                self.close_overlay()
                return True
        return super().eventFilter(obj, event)

    # -- 绘制 -------------------------------------------------------------
    def _paint_marker(self, painter: QPainter, center: QPointF, radius: float) -> None:
        border_w = float(self._owner.token("ElColorPickerBorderWidth")[0])
        pen_w = max(1.0, border_w * 2.0)
        painter.setBrush(Qt.BrushStyle.NoBrush)
        painter.setPen(QPen(to_qcolor(ElTheme.color("White")), pen_w * 1.6))
        painter.drawEllipse(center, radius, radius)
        painter.setPen(QPen(to_qcolor(ElTheme.color("TextSecondary")), max(1.0, border_w)))
        painter.drawEllipse(center, radius, radius)

    def paint_body(self, painter: QPainter, content: QRectF) -> None:
        owner = self._owner
        layout = self._compute_layout(content)
        self._sv_rect = layout["sv"]
        self._hue_rect = layout["hue"]
        self._alpha_rect = layout["alpha"]
        self._preset_rects = layout["presets"]
        self._hex_rect = self._hex_input_rect(content, layout)
        radius = float(owner.token("ElColorPickerInputRadius"))
        border_w = float(owner.token("ElColorPickerBorderWidth")[0])

        # 饱和度 / 明度方块
        sv = self._sv_rect
        hue_qc = QColor()
        hue_qc.setHsv(int(round(self._h)) % 360, 255, 255)
        white_qc = to_qcolor(ElTheme.color("White"))
        grad_h = QLinearGradient(sv.topLeft(), sv.topRight())
        grad_h.setColorAt(0.0, white_qc)
        grad_h.setColorAt(1.0, hue_qc)
        black_qc = to_qcolor(ElTheme.color("Black"))
        black_clear = QColor(black_qc)
        black_clear.setAlpha(0)
        grad_v = QLinearGradient(sv.topLeft(), sv.bottomLeft())
        grad_v.setColorAt(0.0, black_clear)
        grad_v.setColorAt(1.0, black_qc)
        painter.save()
        painter.setClipPath(rounded_path(sv, radius))
        painter.fillRect(sv, grad_h)
        painter.fillRect(sv, grad_v)
        painter.restore()
        marker_x = sv.left() + self._s * sv.width()
        marker_y = sv.top() + (1.0 - self._v) * sv.height()
        marker_r = float(owner.token("ElColorPickerSwatchSize")) * 0.32
        self._paint_marker(painter, QPointF(marker_x, marker_y), marker_r)

        # 色相条
        hue_rect = self._hue_rect
        bar_h = hue_rect.height()
        hue_grad = QLinearGradient(hue_rect.topLeft(), hue_rect.topRight())
        for step in range(7):
            qc = QColor()
            qc.setHsv(min(359, step * 60), 255, 255)
            hue_grad.setColorAt(step / 6.0, qc)
        painter.save()
        painter.setClipPath(rounded_path(hue_rect, bar_h / 2.0))
        painter.fillRect(hue_rect, hue_grad)
        painter.restore()
        hue_x = hue_rect.left() + _clamp(self._h / 360.0, 0.0, 1.0) * hue_rect.width()
        painter.setPen(to_qcolor(ElTheme.color("White")))
        painter.setBrush(to_qcolor(ElTheme.color("White")))
        marker_w = max(2.0, border_w * 2.0)
        painter.drawRoundedRect(
            QRectF(hue_x - marker_w / 2.0, hue_rect.top(), marker_w, hue_rect.height()),
            marker_w / 2.0,
            marker_w / 2.0,
        )

        # alpha 条
        if self._alpha_visible():
            alpha_rect = self._alpha_rect
            if self._rgb_color is not None:
                base = to_qcolor(self._rgb_color)
            else:
                base = QColor()
                base.setHsv(int(round(self._h)) % 360, int(round(self._s * 255)), int(round(self._v * 255)))
            base.setAlpha(255)
            base_clear = QColor(base)
            base_clear.setAlpha(0)
            alpha_grad = QLinearGradient(alpha_rect.topLeft(), alpha_rect.topRight())
            alpha_grad.setColorAt(0.0, base_clear)
            alpha_grad.setColorAt(1.0, base)
            painter.save()
            painter.setClipPath(rounded_path(alpha_rect, alpha_rect.height() / 2.0))
            painter.fillRect(alpha_rect, to_qcolor(ElTheme.color("FillLight")))
            painter.fillRect(alpha_rect, alpha_grad)
            painter.restore()
            alpha_x = alpha_rect.left() + _clamp(self._a / 255.0, 0.0, 1.0) * alpha_rect.width()
            painter.setPen(to_qcolor(ElTheme.color("White")))
            painter.setBrush(to_qcolor(ElTheme.color("White")))
            painter.drawRoundedRect(
                QRectF(alpha_x - marker_w / 2.0, alpha_rect.top(), marker_w, alpha_rect.height()),
                marker_w / 2.0,
                marker_w / 2.0,
            )

        # 当前色 / 新色
        swatch_rect = layout["swatch"]
        preset_radius = float(owner.token("ElColorPickerPresetRadius"))
        gap = float(owner.token("ElColorPickerPresetGap")[0])
        half = max(1.0, (swatch_rect.width() - gap) / 2.0)
        old_rect = QRectF(swatch_rect.left(), swatch_rect.top(), half, swatch_rect.height())
        new_rect = QRectF(swatch_rect.left() + half + gap, swatch_rect.top(), half, swatch_rect.height())
        old_color = self._old_color or ElTheme.color("FillLight")
        paint_box(
            painter,
            old_rect,
            bg=old_color,
            border=ElTheme.color("BorderLight"),
            border_width=border_w,
            radius=preset_radius,
        )
        paint_box(
            painter,
            new_rect,
            bg=self._current_color(),
            border=ElTheme.color("BorderLight"),
            border_width=border_w,
            radius=preset_radius,
        )

        # HEX 标签
        row = layout["hex_row"]
        label_font = owner.make_font("ElColorPickerLabelFontSize", 400)
        label_w = QFontMetricsF(label_font).horizontalAdvance("HEX")
        draw_text(
            painter,
            QRectF(row.left(), row.top(), label_w + 1.0, row.height()),
            "HEX",
            label_font,
            ElTheme.color("TextSecondary"),
            align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
        )

        # 预设色块
        current = self._current_color()
        for rect, color in self._preset_rects:
            selected = (
                color.r == current.r
                and color.g == current.g
                and color.b == current.b
            )
            paint_box(
                painter,
                rect,
                bg=color,
                border=ElTheme.color("Primary" if selected else "BorderLight"),
                border_width=border_w,
                radius=float(owner.token("ElColorPickerPresetRadius")),
            )

    # -- 鼠标交互 ---------------------------------------------------------
    def _update_drag(self, pos: QPointF) -> None:
        if self._drag == "sv" and self._sv_rect.width() > 0 and self._sv_rect.height() > 0:
            self._s = _clamp((pos.x() - self._sv_rect.left()) / self._sv_rect.width(), 0.0, 1.0)
            self._v = 1.0 - _clamp((pos.y() - self._sv_rect.top()) / self._sv_rect.height(), 0.0, 1.0)
            self._apply(sync_hex=True, emit=True)
        elif self._drag == "hue" and self._hue_rect.width() > 0:
            ratio = _clamp((pos.x() - self._hue_rect.left()) / self._hue_rect.width(), 0.0, 1.0)
            self._h = ratio * 360.0
            if self._h >= 360.0:
                self._h = 359.999
            self._apply(sync_hex=True, emit=True)
        elif self._drag == "alpha" and self._alpha_rect.width() > 0:
            ratio = _clamp((pos.x() - self._alpha_rect.left()) / self._alpha_rect.width(), 0.0, 1.0)
            self._a = ratio * 255.0
            base = self._rgb_color or self._current_color()
            alpha = int(round(self._a)) if self._owner.alpha else 255
            self._apply_exact(base.with_alpha(alpha), sync_hex=True, emit=True)

    def _apply_preset(self, color: ElColor) -> None:
        self._set_from_color(color)
        self._apply_exact(color, sync_hex=True, emit=True)

    def mousePressEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            pos = event.position()
            for rect, color in self._preset_rects:
                if rect.contains(pos):
                    self._apply_preset(color)
                    event.accept()
                    return
            if self._sv_rect.contains(pos):
                self._drag = "sv"
                self._update_drag(pos)
                event.accept()
                return
            if self._hue_rect.contains(pos):
                self._drag = "hue"
                self._update_drag(pos)
                event.accept()
                return
            if self._alpha_visible() and self._alpha_rect.contains(pos):
                self._drag = "alpha"
                self._update_drag(pos)
                event.accept()
                return
        super().mousePressEvent(event)

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        if self._drag is not None:
            self._update_drag(event.position())
            event.accept()
            return
        super().mouseMoveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if self._drag is not None:
            self._drag = None
            event.accept()
            return
        super().mouseReleaseEvent(event)


class ElColorPicker(ElWidget):
    """颜色选择器（对应 ``ElColorPicker`` / ``el-color-picker``）。

    ``value`` 为 CSS 风格十六进制字符串（``#RRGGBB``，``alpha=True`` 时为 ``#RRGGBBAA``），
    提供自绘色块字段与包含 SV 方块、色相条、alpha 条、hex 输入与预设色的浮层面板。
    """

    changed = ElSignal()
    cleared = ElSignal()
    visible_changed = ElSignal()

    def __init__(
        self,
        value=None,
        *,
        alpha: bool = False,
        predefine: Iterable | None = None,
        clearable: bool = False,
        disabled: bool = False,
        show_alpha: bool = True,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._value: str | None = None
        self._alpha = bool(alpha)
        self._show_alpha = bool(show_alpha)
        self._predefine: list[str] = []
        self._clearable = bool(clearable)
        self._disabled_flag = bool(disabled)
        self._focused = False
        self._hover_clear = False
        self._visible_flag = False
        self._panel: _ColorPanel | None = None
        self._hit: dict[str, QRectF] = {}
        self.setMouseTracking(True)
        self.setFocusPolicy(Qt.FocusPolicy.StrongFocus)
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Fixed)
        self.setEnabled(not self._disabled_flag)
        if predefine is not None:
            self.predefine = predefine
        if value is not None:
            self.set_value(value, emit=False)

    # -- 属性 -------------------------------------------------------------
    @property
    def value(self) -> str | None:
        return self._value

    @value.setter
    def value(self, val) -> None:
        self.set_value(val, emit=False)

    @property
    def color(self) -> ElColor | None:
        """当前颜色的 :class:`ElColor` 值（未选色时为 None）。"""
        if self._value is None:
            return None
        return _parse_hex_color(self._value)

    @property
    def display_text(self) -> str:
        return self._value or ""

    @property
    def has_selection(self) -> bool:
        return self._value is not None

    def set_value(self, value, *, emit: bool = True) -> bool:
        """设置颜色值（字符串 hex / ElColor / None）；非法字符串会被忽略并返回 False。"""
        if value is None:
            new_value = None
        else:
            color = _parse_hex_color(value)
            if color is None:
                return False
            if not self._alpha:
                color = color.with_alpha(_ALPHA_OPAQUE)
            new_value = _format_hex_color(color, self._alpha)
        changed = new_value != self._value
        self._value = new_value
        if self._panel is not None and self._panel.is_open:
            self._panel.sync_from_owner()
        self._refresh()
        if changed and emit:
            self.changed.emit(self._value)
        return True

    def clear(self) -> None:
        """清空选中颜色。"""
        if self._value is None:
            return
        self._value = None
        if self._panel is not None and self._panel.is_open:
            self._panel.sync_from_owner()
        self._refresh()
        self.cleared.emit()
        self.changed.emit(self._value)

    def _apply_picker_color(self, color: ElColor, *, emit: bool = True) -> None:
        if not self._alpha:
            color = color.with_alpha(_ALPHA_OPAQUE)
        new_value = _format_hex_color(color, self._alpha)
        changed = new_value != self._value
        self._value = new_value
        self._refresh()
        if changed and emit:
            self.changed.emit(self._value)

    @property
    def alpha(self) -> bool:
        return self._alpha

    @alpha.setter
    def alpha(self, flag: bool) -> None:
        flag = bool(flag)
        if flag == self._alpha:
            return
        old = self.color
        self._alpha = flag
        if old is not None:
            if not flag:
                old = old.with_alpha(_ALPHA_OPAQUE)
            self._value = _format_hex_color(old, flag)
        self._recanonicalize_predefine()
        if self._panel is not None and self._panel.is_open:
            self._panel._sync_from_owner(snapshot=False)
            self._panel.updateGeometry()
            self._panel._reposition()
            self._panel._layout_line()
            self._panel.update()
        self._refresh()

    @property
    def show_alpha(self) -> bool:
        return self._show_alpha

    @show_alpha.setter
    def show_alpha(self, flag: bool) -> None:
        self._show_alpha = bool(flag)
        if self._panel is not None and self._panel.is_open:
            self._panel.updateGeometry()
            self._panel._reposition()
            self._panel._layout_line()
            self._panel.update()
        self._refresh()

    @property
    def predefine(self) -> list[str]:
        return list(self._predefine)

    @predefine.setter
    def predefine(self, colors: Iterable | None) -> None:
        result: list[str] = []
        for item in colors or []:
            color = _parse_hex_color(item)
            if color is None:
                continue
            if not self._alpha:
                color = color.with_alpha(_ALPHA_OPAQUE)
            result.append(_format_hex_color(color, self._alpha))
        self._predefine = result
        if self._panel is not None:
            self._panel.updateGeometry()
            if self._panel.is_open:
                self._panel._reposition()
                self._panel._layout_line()
            self._panel.update()
        self._refresh()

    def _recanonicalize_predefine(self) -> None:
        self.predefine = list(self._predefine)

    @property
    def clearable(self) -> bool:
        return self._clearable

    @clearable.setter
    def clearable(self, flag: bool) -> None:
        self._clearable = bool(flag)
        self._refresh()

    @property
    def placeholder(self) -> str:
        return self.locale().text("el.colorpicker.select", "选择颜色")

    @property
    def disabled(self) -> bool:
        return not self.isEnabled()

    @disabled.setter
    def disabled(self, flag: bool) -> None:
        self.setEnabled(not bool(flag))
        if not self.isEnabled():
            self.close_dropdown()

    @property
    def is_dropdown_open(self) -> bool:
        return self._panel is not None and self._panel.is_open

    # -- 面板 -------------------------------------------------------------
    def _ensure_panel(self) -> _ColorPanel:
        if self._panel is None:
            panel = _ColorPanel(self)
            panel.closed.connect(self._on_panel_closed)
            self._panel = panel
        return self._panel

    def open_dropdown(self) -> None:
        """打开取色面板。"""
        if not self.isEnabled() or self.is_dropdown_open:
            return
        panel = self._ensure_panel()
        panel._sync_from_owner(snapshot=True)
        panel.updateGeometry()
        panel.show_at(self)
        panel._layout_line()
        panel.update()
        self._visible_flag = True
        self.visible_changed.emit(True)
        self._refresh()

    def close_dropdown(self) -> None:
        """关闭取色面板。"""
        if self._panel is not None and self._panel.is_open:
            self._panel.close_overlay()
        else:
            self._on_panel_closed()

    def toggle_dropdown(self) -> None:
        if self.is_dropdown_open:
            self.close_dropdown()
        else:
            self.open_dropdown()

    def _on_panel_closed(self) -> None:
        was_open = self._visible_flag
        self._visible_flag = False
        if self._panel is not None:
            self._panel._drag = None
        if was_open:
            self.visible_changed.emit(False)
        self._refresh()

    # -- 度量与布局 -------------------------------------------------------
    def _height(self) -> float:
        return float(self.token(f"ElColorPickerHeight{self.size_variant}"))

    def _font(self):
        return self.make_font(f"ElColorPickerFontSize{self.size_variant}", 400)

    def _padding(self):
        return self.token(f"ElColorPickerPadding{self.size_variant}")

    def _metrics(self) -> dict:
        font = self._font()
        metrics = QFontMetricsF(font)
        pad = self._padding()
        icon_size = float(self.token("ElColorPickerIconSize"))
        icon_gap = float(self.token("ElColorPickerIconGap")[0])
        clear_size = float(self.token("ElColorPickerClearBoxSize"))
        swatch_size = float(self.token("ElColorPickerSwatchSize"))
        swatch_margin = self.token("ElColorPickerSwatchMargin")
        show_clear = bool(self._clearable and self.has_selection and not self.disabled)
        suffix_w = icon_size + (clear_size + icon_gap if show_clear else 0.0)
        return {
            "font": font,
            "metrics": metrics,
            "pad": pad,
            "icon_size": icon_size,
            "icon_gap": icon_gap,
            "clear_size": clear_size,
            "swatch_size": swatch_size,
            "swatch_margin": swatch_margin,
            "show_clear": show_clear,
            "suffix_w": suffix_w,
            "height": max(self._height(), metrics.height() + pad[1] + pad[3], swatch_size + pad[1] + pad[3]),
        }

    def sizeHint(self) -> QSize:  # noqa: N802
        return QSize(220, int(round(self._height())))

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        return QSize(70, int(round(self._height())))

    def _border_color(self):
        if not self.isEnabled():
            return ElTheme.color("DisabledBorder")
        if self.is_dropdown_open or self._focused:
            return ElTheme.color("Primary")
        if self._hover:
            return ElTheme.color("TextDisabled")
        return ElTheme.color("Border")

    def _build_hit_regions(self, info: dict) -> dict[str, QRectF]:
        regions: dict[str, QRectF] = {"box": QRectF(self.rect())}
        cy = self.height() / 2.0
        arrow_rect = QRectF(
            self.width() - info["pad"][2] - info["icon_size"],
            cy - info["icon_size"] / 2.0,
            info["icon_size"],
            info["icon_size"],
        )
        regions["arrow"] = arrow_rect
        if info["show_clear"]:
            x = arrow_rect.left() - info["icon_gap"] - info["clear_size"]
            regions["clear"] = QRectF(x, cy - info["clear_size"] / 2.0, info["clear_size"], info["clear_size"])
        return regions

    def paint_content(self, painter: QPainter) -> None:
        info = self._metrics()
        rect = QRectF(self.rect())
        radius = float(self.token("ElColorPickerRadius"))
        border_width = float(self.token("ElColorPickerBorderWidth")[0])
        bg = ElTheme.color("DisabledBg") if not self.isEnabled() else ElTheme.color("BgBase")
        paint_box(
            painter,
            rect,
            bg=bg,
            border=self._border_color(),
            border_width=border_width,
            radius=radius,
        )
        self._hit = self._build_hit_regions(info)
        pad = info["pad"]
        cy = self.height() / 2.0
        swatch_size = info["swatch_size"]
        swatch_rect = QRectF(pad[0], cy - swatch_size / 2.0, swatch_size, swatch_size)
        color = self.color
        swatch_bg = color if color is not None else ElTheme.color("FillLight")
        paint_box(
            painter,
            swatch_rect,
            bg=swatch_bg,
            border=ElTheme.color("BorderLight"),
            border_width=border_width,
            radius=float(self.token("ElColorPickerSwatchRadius")),
        )
        margin = info["swatch_margin"]
        gap_x = float(margin[2]) if margin[2] > 0 else float(margin[0])
        text_left = swatch_rect.right() + gap_x
        text_right = self.width() - pad[2] - info["suffix_w"]
        text_rect = QRectF(text_left, 0.0, max(0.0, text_right - text_left), float(self.height()))
        if self._value is not None:
            draw_text(
                painter,
                text_rect,
                self._value,
                info["font"],
                ElTheme.color("TextRegular" if self.isEnabled() else "TextDisabled"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
        else:
            draw_text(
                painter,
                text_rect,
                self.placeholder,
                info["font"],
                ElTheme.color("TextPlaceholder" if self.isEnabled() else "TextDisabled"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
        if "clear" in self._hit:
            clear_rect = self._hit["clear"]
            color_icon = ElTheme.color("TextSecondary" if self._hover_clear else "TextPlaceholder")
            inset = clear_rect.width() * 0.18
            ElIcons.paint(painter, clear_rect.adjusted(inset, inset, -inset, -inset), "circle-close-filled", color_icon)
        arrow_rect = self._hit["arrow"]
        painter.save()
        painter.translate(arrow_rect.center())
        if self.is_dropdown_open:
            painter.rotate(180.0)
        local = QRectF(-arrow_rect.width() / 2.0, -arrow_rect.height() / 2.0, arrow_rect.width(), arrow_rect.height())
        ElIcons.paint(
            painter,
            local,
            "arrow-down",
            ElTheme.color("TextSecondary" if not self.isEnabled() else "TextPlaceholder"),
        )
        painter.restore()

    # -- 事件 -------------------------------------------------------------
    def mousePressEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            pos = event.position()
            if not self.isEnabled():
                event.accept()
                return
            if "clear" in self._hit and self._hit["clear"].contains(pos):
                self.clear()
                event.accept()
                return
            self.setFocus()
            self.toggle_dropdown()
            event.accept()
            return
        super().mousePressEvent(event)

    def keyPressEvent(self, event) -> None:  # noqa: N802
        if not self.isEnabled():
            super().keyPressEvent(event)
            return
        key = event.key()
        if key in (Qt.Key.Key_Down, Qt.Key.Key_Up, Qt.Key.Key_Return, Qt.Key.Key_Enter, Qt.Key.Key_Space):
            if not self.is_dropdown_open:
                self.open_dropdown()
            event.accept()
            return
        if key == Qt.Key.Key_Escape:
            self.close_dropdown()
            event.accept()
            return
        if key == Qt.Key.Key_Delete and self._clearable and self.has_selection:
            self.clear()
            event.accept()
            return
        super().keyPressEvent(event)

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        pos = event.position()
        over_clear = "clear" in self._hit and self._hit["clear"].contains(pos)
        if over_clear != self._hover_clear:
            self._hover_clear = over_clear
            self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_clear:
            self._hover_clear = False
            self.update()
        super().leaveEvent(event)

    def focusInEvent(self, event) -> None:  # noqa: N802
        self._focused = True
        self.update()
        super().focusInEvent(event)

    def focusOutEvent(self, event) -> None:  # noqa: N802
        self._focused = False
        self.update()
        super().focusOutEvent(event)


# ---------------------------------------------------------------------------
# ElInputTag
# ---------------------------------------------------------------------------


class ElInputTag(ElWidget):
    """标签输入框（对应 ``ElInputTag`` / ``el-input-tag``）。

    已选标签自绘在输入框左侧，内嵌透明 QLineEdit 负责输入；
    支持回车 / 空格 / 失焦提交、退格删除末尾标签、最大标签数与清除。
    """

    changed = ElSignal()
    added = ElSignal()
    removed = ElSignal()
    cleared = ElSignal()

    def __init__(
        self,
        value=None,
        *,
        placeholder: str | None = None,
        clearable: bool = True,
        disabled: bool = False,
        max_tags: int = 0,
        trigger: str = "Enter",
        save_on_blur: bool = False,
        draggable: bool = False,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._tags: list[str] = []
        self._placeholder = placeholder
        self._clearable = bool(clearable)
        self._disabled_flag = bool(disabled)
        self._max_tags = max(0, int(max_tags or 0))
        self._trigger = str(trigger or "Enter")
        self._save_on_blur = bool(save_on_blur)
        self._draggable = bool(draggable)
        self._focused = False
        self._hover_clear = False
        self._hover_close_index = -1
        self._clear_rect = QRectF()
        self._tag_close_rects: list[tuple[QRectF, str, int]] = []
        self._line = QLineEdit(self)
        self._line.setFrame(False)
        self._line.setTextMargins(0, 0, 0, 0)
        self._line.installEventFilter(self)
        self._line.textChanged.connect(self._on_text_changed)
        self.setMouseTracking(True)
        self.setFocusPolicy(Qt.FocusPolicy.StrongFocus)
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Fixed)
        self.setEnabled(not self._disabled_flag)
        if value is not None:
            self.set_value(value, emit=False)
        self._sync_line_style()

    # -- 属性 -------------------------------------------------------------
    @property
    def value(self) -> list[str]:
        return list(self._tags)

    @value.setter
    def value(self, val) -> None:
        self.set_value(val, emit=False)

    tags = value

    def set_value(self, val, *, emit: bool = True) -> None:
        if val is None:
            new: list[str] = []
        elif isinstance(val, str):
            new = [val] if val.strip() else []
        elif isinstance(val, (list, tuple)):
            new = [str(item) for item in val if item is not None and str(item).strip()]
        else:
            new = [str(val)]
        if self._max_tags:
            new = new[: self._max_tags]
        changed = new != self._tags
        self._tags = new
        self._refresh()
        if changed and emit:
            self.changed.emit(self.value)

    @property
    def placeholder(self) -> str:
        if self._placeholder is not None:
            return str(self._placeholder)
        return self.locale().text("el.inputTag.placeholder", "请输入后按回车添加")

    @placeholder.setter
    def placeholder(self, value: str | None) -> None:
        self._placeholder = value
        self._refresh()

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

    @property
    def max_tags(self) -> int:
        return self._max_tags

    @max_tags.setter
    def max_tags(self, count: int) -> None:
        self._max_tags = max(0, int(count or 0))
        if self._max_tags and len(self._tags) > self._max_tags:
            self._tags = self._tags[: self._max_tags]
            self.changed.emit(self.value)
        self._refresh()

    @property
    def trigger(self) -> str:
        return self._trigger

    @trigger.setter
    def trigger(self, value: str) -> None:
        self._trigger = str(value or "Enter")

    @property
    def save_on_blur(self) -> bool:
        return self._save_on_blur

    @save_on_blur.setter
    def save_on_blur(self, flag: bool) -> None:
        self._save_on_blur = bool(flag)

    @property
    def draggable(self) -> bool:
        return self._draggable

    @draggable.setter
    def draggable(self, flag: bool) -> None:
        self._draggable = bool(flag)

    @property
    def invalid(self) -> bool:
        return bool(getattr(self, "_elqt_invalid", False))

    @invalid.setter
    def invalid(self, value: bool) -> None:
        self._elqt_invalid = bool(value)
        self.update()

    def set_invalid(self, value: bool) -> None:
        self.invalid = value

    # -- 标签操作 ---------------------------------------------------------
    def add_tag(self, tag) -> bool:
        """添加一个标签；空标签 / 达到 ``max_tags`` / 禁用时返回 False。"""
        text = str(tag if tag is not None else "").strip()
        if not text or not self.isEnabled():
            return False
        if self._max_tags and len(self._tags) >= self._max_tags:
            return False
        self._tags.append(text)
        self.added.emit(text)
        self.changed.emit(self.value)
        self._refresh()
        return True

    def remove_at(self, index: int) -> bool:
        """按索引移除标签。"""
        if index < 0 or index >= len(self._tags):
            return False
        tag = self._tags.pop(index)
        self.removed.emit(tag)
        self.changed.emit(self.value)
        self._refresh()
        return True

    def remove_tag(self, tag) -> bool:
        """按标签文本移除第一个匹配项。"""
        text = str(tag if tag is not None else "").strip()
        for index, existing in enumerate(self._tags):
            if existing == text:
                return self.remove_at(index)
        return False

    def clear(self) -> None:
        """清空全部标签与输入文本。"""
        had = bool(self._tags) or bool(self._line.text())
        self._tags = []
        if self._line.text():
            self._line.clear()
        if not had:
            return
        self.cleared.emit()
        self.changed.emit(self.value)
        self._refresh()

    def commit(self) -> bool:
        """把输入框中的文本提交为标签（成功后清空输入框）。"""
        text = self._line.text().strip()
        if not text:
            return False
        if self.add_tag(text):
            self._line.clear()
            return True
        return False

    def focus_input(self) -> None:
        """聚焦输入框。"""
        self._line.setFocus()

    # -- 度量 / 令牌 ------------------------------------------------------
    def _font(self):
        return self.make_font("ElInputTagFontSize", 400)

    def _tag_font(self):
        for key in ("ElInputTagTagFontSize", "ElTagFontSize"):
            try:
                return self.make_font(key, 400)
            except KeyError:
                continue
        return self._font()

    def _metric_first(self, *keys: str) -> float:
        for key in keys:
            try:
                return float(self.token(key))
            except KeyError:
                continue
        return 0.0

    def _thickness_first(self, *keys: str):
        for key in keys:
            try:
                return self.token(key)
            except KeyError:
                continue
        return (0.0, 0.0, 0.0, 0.0)

    def _height(self) -> float:
        return float(self.token(f"ElInputTagHeight{self.size_variant}"))

    def _tag_metrics(self) -> dict:
        variant = self.size_variant
        pad = self.token("ElInputTagPadding")
        height = self._height()
        inner_h = max(1.0, height - pad[1] - pad[3])
        tag_h_token = self._metric_first(
            f"ElInputTagTagHeight{variant}",
            f"ElTagHeight{variant}",
        )
        tag_h = min(inner_h, tag_h_token) if tag_h_token > 0 else inner_h
        tag_pad = self._thickness_first(
            f"ElInputTagTagPadding{variant}",
            f"ElTagClosablePadding{variant}",
        )
        close_box = self._metric_first(
            f"ElInputTagTagCloseBoxSize{variant}",
            f"ElTagCloseBoxSize{variant}",
        )
        close_icon = self._metric_first(
            f"ElInputTagTagCloseIconSize{variant}",
            f"ElTagCloseIconSize{variant}",
        )
        radius = self._metric_first("ElInputTagTagRadius", "ElTagRadius")
        border_w = self._thickness_first("ElInputTagTagBorderWidth", "ElTagBorderWidth")
        return {
            "height": tag_h,
            "pad": tag_pad,
            "close_box": close_box,
            "close_icon": close_icon,
            "radius": radius,
            "border_width": float(border_w[0]) if border_w else 0.0,
        }

    def _font_metrics(self) -> dict:
        font = self._font()
        metrics = QFontMetricsF(font)
        pad = self.token("ElInputTagPadding")
        gap = float(self.token("ElInputTagGap")[0])
        clear_size = self._metric_first(
            f"ElInputTagClearBoxSize{self.size_variant}",
            "ElInputClearBoxSize",
        )
        show_clear = bool(self._clearable and self._tags and not self.disabled)
        suffix_w = (clear_size + gap) if show_clear else 0.0
        return {
            "font": font,
            "metrics": metrics,
            "pad": pad,
            "gap": gap,
            "clear_size": clear_size,
            "show_clear": show_clear,
            "suffix_w": suffix_w,
            "height": max(self._height(), metrics.height() + pad[1] + pad[3]),
        }

    def _layout(self) -> dict:
        info = self._font_metrics()
        pad = info["pad"]
        gap = info["gap"]
        tag_metrics = self._tag_metrics()
        tag_font = self._tag_font()
        tag_text_metrics = QFontMetricsF(tag_font)
        width = float(self.width())
        height = float(self.height())
        cy = height / 2.0
        left = pad[0]
        right = width - pad[2] - info["suffix_w"]
        input_min = float(self.token("ElInputTagInputMinWidth"))
        tags_right = right - input_min
        entries: list[tuple[QRectF, QRectF, QRectF, str, int]] = []
        x = left
        tag_h = tag_metrics["height"]
        tag_pad = tag_metrics["pad"]
        close_box = tag_metrics["close_box"]
        for index, tag in enumerate(self._tags):
            text_w = tag_text_metrics.horizontalAdvance(tag)
            tag_w = float(tag_pad[0]) + text_w + float(tag_pad[2]) + close_box
            if x + tag_w > max(left, tags_right):
                break
            tag_rect = QRectF(x, cy - tag_h / 2.0, tag_w, tag_h)
            text_rect = QRectF(tag_rect.left() + float(tag_pad[0]), tag_rect.top(), text_w + 1.0, tag_rect.height())
            close_rect = QRectF(
                tag_rect.right() - float(tag_pad[2]) - close_box,
                cy - close_box / 2.0,
                close_box,
                close_box,
            )
            entries.append((tag_rect, text_rect, close_rect, tag, index))
            x += tag_w + gap
        remaining = len(self._tags) - len(entries)
        overflow_rect = QRectF()
        if remaining > 0:
            overflow = f"+{remaining}"
            overflow_w = tag_text_metrics.horizontalAdvance(overflow)
            overflow_rect = QRectF(x, 0.0, overflow_w + 1.0, height)
            x += overflow_w + gap
        line_left = x if entries or remaining > 0 else left
        line_rect = QRectF(line_left, 0.0, max(1.0, right - line_left), height)
        clear_rect = QRectF()
        if info["show_clear"]:
            clear_size = info["clear_size"]
            clear_rect = QRectF(
                width - pad[2] - clear_size,
                cy - clear_size / 2.0,
                clear_size,
                clear_size,
            )
        self._tag_close_rects = [(close_rect, tag, index) for (_rect, _text, close_rect, tag, index) in entries]
        self._clear_rect = clear_rect
        return {
            "info": info,
            "entries": entries,
            "overflow_rect": overflow_rect,
            "remaining": remaining,
            "line_rect": line_rect,
            "clear_rect": clear_rect,
            "tag_font": tag_font,
            "tag_metrics": tag_metrics,
        }

    def _sync_line_style(self) -> None:
        line = getattr(self, "_line", None)
        if line is None:
            return
        font = self._font()
        line.setFont(font)
        fg = self.color("TextDisabled" if not self.isEnabled() else "TextRegular").to_hex()
        palette = line.palette()
        palette.setColor(QPalette.ColorRole.PlaceholderText, to_qcolor(self.color("TextPlaceholder")))
        palette.setColor(QPalette.ColorRole.Text, to_qcolor(self.color("TextRegular")))
        line.setPalette(palette)
        line.setStyleSheet(
            f"background: transparent; border: none; padding: 0px; margin: 0px; color: {fg};"
            f" selection-background-color: {self.color('PrimaryLight5').to_hex()};"
            f" selection-color: {self.color('TextPrimary').to_hex()};"
        )
        line.setEnabled(self.isEnabled())
        self._update_line_geometry()

    def _update_line_geometry(self) -> None:
        if not hasattr(self, "_line"):
            return
        layout = self._layout()
        rect = layout["line_rect"]
        metrics = layout["info"]["metrics"]
        line_h = max(1, int(round(metrics.height())))
        top = int(round((self.height() - line_h) / 2.0))
        self._line.setGeometry(
            int(round(rect.left())),
            top,
            max(1, int(round(rect.width()))),
            line_h,
        )

    def _refresh(self) -> None:
        self._sync_line_style()
        super()._refresh()

    def resizeEvent(self, event) -> None:  # noqa: N802
        super().resizeEvent(event)
        self._update_line_geometry()

    def changeEvent(self, event) -> None:  # noqa: N802
        super().changeEvent(event)
        if event.type() == QEvent.Type.EnabledChange and hasattr(self, "_line"):
            self._sync_line_style()
            self.update()

    def sizeHint(self) -> QSize:  # noqa: N802
        return QSize(220, int(round(self._height())))

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        info = self._font_metrics()
        pad = info["pad"]
        input_min = float(self.token("ElInputTagInputMinWidth"))
        min_w = pad[0] + input_min + pad[2] + info["suffix_w"]
        return QSize(int(round(min_w)), int(round(self._height())))

    def _border_color(self):
        if not self.isEnabled():
            return self.color("DisabledBorder")
        if self.invalid:
            return self.color("Danger")
        if self._focused:
            return self.color("Primary")
        if self._hover:
            return self.color("TextDisabled")
        return self.color("Border")

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        layout = self._layout()
        info = layout["info"]
        rect = QRectF(self.rect())
        radius = float(self.token("ElInputTagRadius"))
        border_width = float(self.token("ElInputTagBorderWidth")[0])
        bg = self.color("DisabledBg") if not self.isEnabled() else self.color("BgBase")
        paint_box(
            painter,
            rect,
            bg=bg,
            border=self._border_color(),
            border_width=border_width,
            radius=radius,
        )
        self._tag_close_rects = []
        tag_metrics = layout["tag_metrics"]
        tag_font = layout["tag_font"]
        close_icon_size = tag_metrics["close_icon"]
        for tag_rect, text_rect, close_rect, tag, index in layout["entries"]:
            paint_box(
                painter,
                tag_rect,
                bg=self.color("FillLight"),
                border=self.color("BorderLight"),
                border_width=tag_metrics["border_width"],
                radius=tag_metrics["radius"],
            )
            draw_text(
                painter,
                text_rect,
                tag,
                tag_font,
                self.color("TextRegular" if self.isEnabled() else "TextDisabled"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
            icon_rect = QRectF(
                close_rect.center().x() - close_icon_size / 2.0,
                close_rect.center().y() - close_icon_size / 2.0,
                close_icon_size,
                close_icon_size,
            )
            close_color = self.color(
                "Danger"
                if self._hover_close_index == index and self.isEnabled()
                else ("TextDisabled" if not self.isEnabled() else "TextSecondary")
            )
            ElIcons.paint(painter, icon_rect, "close", close_color)
            self._tag_close_rects.append((close_rect, tag, index))
        if layout["remaining"] > 0:
            draw_text(
                painter,
                layout["overflow_rect"],
                f"+{layout['remaining']}",
                tag_font,
                self.color("TextSecondary" if self.isEnabled() else "TextDisabled"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            )
        if not self._tags and not self._line.text():
            placeholder_rect = QRectF(
                info["pad"][0],
                0.0,
                max(0.0, self.width() - info["pad"][0] - info["pad"][2] - info["suffix_w"]),
                float(self.height()),
            )
            draw_text(
                painter,
                placeholder_rect,
                self.placeholder,
                info["font"],
                self.color("TextPlaceholder"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
        self._clear_rect = layout["clear_rect"]
        if not self._clear_rect.isEmpty():
            clear_color = self.color("TextSecondary" if self._hover_clear else "TextPlaceholder")
            inset = self._clear_rect.width() * 0.18
            ElIcons.paint(
                painter,
                self._clear_rect.adjusted(inset, inset, -inset, -inset),
                "circle-close-filled",
                clear_color,
            )

    # -- 交互 -------------------------------------------------------------
    def _close_index_at(self, pos: QPointF) -> int:
        for close_rect, _tag, index in self._tag_close_rects:
            if close_rect.contains(pos):
                return index
        return -1

    def mousePressEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            pos = event.position()
            if not self.isEnabled():
                event.accept()
                return
            if not self._clear_rect.isEmpty() and self._clear_rect.contains(pos):
                self.clear()
                event.accept()
                return
            index = self._close_index_at(pos)
            if index >= 0:
                self.remove_at(index)
                event.accept()
                return
            self._line.setFocus()
            event.accept()
            return
        super().mousePressEvent(event)

    def keyPressEvent(self, event) -> None:  # noqa: N802
        if not self.isEnabled():
            super().keyPressEvent(event)
            return
        key = event.key()
        if key == Qt.Key.Key_Backspace and not self._line.text() and self._tags:
            self.remove_at(len(self._tags) - 1)
            event.accept()
            return
        if key in (Qt.Key.Key_Return, Qt.Key.Key_Enter):
            self.commit()
            event.accept()
            return
        if key == Qt.Key.Key_Space and self._trigger.lower() == "space" and self._line.text().strip():
            self.commit()
            event.accept()
            return
        super().keyPressEvent(event)

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        pos = event.position()
        over_clear = (not self._clear_rect.isEmpty()) and self._clear_rect.contains(pos)
        close_index = self._close_index_at(pos) if self.isEnabled() else -1
        if over_clear != self._hover_clear or close_index != self._hover_close_index:
            self._hover_clear = over_clear
            self._hover_close_index = close_index
            self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_clear or self._hover_close_index != -1:
            self._hover_clear = False
            self._hover_close_index = -1
            self.update()
        super().leaveEvent(event)

    def focusInEvent(self, event) -> None:  # noqa: N802
        self._focused = True
        self.update()
        super().focusInEvent(event)

    def focusOutEvent(self, event) -> None:  # noqa: N802
        self._focused = False
        self.update()
        super().focusOutEvent(event)

    def eventFilter(self, obj, event) -> bool:  # noqa: N802
        if obj is self._line:
            et = event.type()
            if et == QEvent.Type.FocusIn:
                self._focused = True
                self.update()
            elif et == QEvent.Type.FocusOut:
                self._focused = False
                if self._trigger.lower() == "blur" or self._save_on_blur:
                    self.commit()
                self.update()
            elif et == QEvent.Type.KeyPress:
                key = event.key()
                modifiers = event.modifiers()
                plain = not (
                    modifiers
                    & (Qt.KeyboardModifier.ControlModifier | Qt.KeyboardModifier.AltModifier | Qt.KeyboardModifier.MetaModifier)
                )
                if key in (Qt.Key.Key_Return, Qt.Key.Key_Enter) and plain:
                    if self._line.text().strip():
                        self.commit()
                    return True
                if (
                    key == Qt.Key.Key_Space
                    and plain
                    and self._trigger.lower() == "space"
                    and self._line.text().strip()
                ):
                    self.commit()
                    return True
                if key == Qt.Key.Key_Backspace and not self._line.text() and self._tags:
                    self.remove_at(len(self._tags) - 1)
                    return True
                if key == Qt.Key.Key_Escape and self._line.text():
                    self._line.clear()
                    return True
        return super().eventFilter(obj, event)

    def _on_text_changed(self, _text: str) -> None:
        self.update()


__all__ = [
    "ElCascader",
    "ElTreeSelect",
    "ElUpload",
    "ElUploadFile",
    "ElTransfer",
    "ElColorPicker",
    "ElInputTag",
]

