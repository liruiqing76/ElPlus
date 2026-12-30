"""数据展示组件：表格、描述列表、时间线、图片、走马灯与树。

包含：

* :class:`ElTable` / :class:`ElTableColumn`（以及 ``ElTableV2`` 别名）
* :class:`ElDescriptions` / :class:`ElDescriptionsItem`
* :class:`ElTimeline` / :class:`ElTimelineItem`
* :class:`ElImage`
* :class:`ElCarousel` / :class:`ElCarouselItem`
* :class:`ElTree` / :class:`ElTreeNode`

所有尺寸 / 圆角 / 字号 / 颜色均取自主题令牌与语义色，主题切换时由
:class:`~elqt.widget_base.ElWidget` 自动重绘。
"""

from __future__ import annotations

import inspect
from typing import Any, Callable, Iterable

from PySide6.QtCore import QEvent, QPointF, QRectF, QSize, Qt, QTimer
from PySide6.QtGui import QFontMetricsF, QImage, QPainter, QPen, QPixmap
from PySide6.QtWidgets import QSizePolicy, QWidget

from .._signal import ElSignal
from ..color import ElColor
from ..enums import ElImageFit, coerce_enum
from ..icons import ElIcons
from ..painting import draw_text, paint_box, rounded_path, to_qcolor
from ..widget_base import ElWidget

__all__ = [
    "ElTable",
    "ElTableV2",
    "ElTableColumn",
    "ElTableRow",
    "ElDescriptions",
    "ElDescriptionsItem",
    "ElTimeline",
    "ElTimelineItem",
    "ElImage",
    "ElCarousel",
    "ElCarouselItem",
    "ElTree",
    "ElTreeV2",
    "ElTreeNode",
]


# ---------------------------------------------------------------------------
# 公共小工具
# ---------------------------------------------------------------------------


def _parse_metric(value, default: float | None = None) -> float | None:
    """把数字或 ``"300px"`` 形式的字符串解析为浮点像素值。"""
    if value is None:
        return default
    if isinstance(value, (int, float)):
        return float(value)
    text = str(value).strip().lower()
    if text.endswith("px"):
        text = text[:-2].strip()
    try:
        return float(text)
    except (TypeError, ValueError):
        return default


def _normalize_align_name(value) -> str:
    """把对齐值归一化为 ``Left`` / ``Center`` / ``Right``。"""
    text = str(value or "Left").strip().lower()
    if text in ("center", "centre", "middle"):
        return "Center"
    if text in ("right", "end"):
        return "Right"
    return "Left"


def _align_flags(align: str) -> Qt.AlignmentFlag:
    """把 ``Left`` / ``Center`` / ``Right`` 转为垂直居中的 Qt 对齐标志。"""
    name = _normalize_align_name(align)
    if name == "Center":
        return Qt.AlignmentFlag.AlignHCenter | Qt.AlignmentFlag.AlignVCenter
    if name == "Right":
        return Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter
    return Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter


def _normalize_choice(value, mapping: dict[str, str], default: str) -> str:
    """在 ``mapping`` 中查找忽略大小写的取值，未命中返回 ``default``。"""
    text = str(value or "").strip().lower()
    for key, display in mapping.items():
        if text == key.lower() or text == str(display).lower():
            return display
    return default


def _coerce_icon(name) -> str | None:
    """把图标名归一化为可用图标（未知图标返回 ``None``）。"""
    if name is None:
        return None
    try:
        return ElIcons.get(str(name))
    except KeyError:
        return None


def _resolve_custom_color(widget: ElWidget, value) -> ElColor:
    """解析自定义颜色：优先按语义色名查找令牌，其次按颜色字符串解析。"""
    if isinstance(value, ElColor):
        return value
    try:
        return widget.color(str(value))
    except Exception:
        try:
            return ElColor.coerce(value)
        except Exception:
            return widget.color("Primary")


def _draw_checkbox(
    painter: QPainter,
    rect: QRectF,
    checked: bool,
    indeterminate: bool,
    disabled: bool,
    widget: ElWidget,
    *,
    hovered: bool = False,
) -> None:
    """绘制小方框复选框（树等自绘控件复用）。"""
    if disabled:
        if checked or indeterminate:
            bg = widget.color("PrimaryLight5")
            border = bg
            fg = widget.color("White")
        else:
            bg = widget.color("FillLight")
            border = widget.color("BorderLight")
            fg = widget.color("TextDisabled")
    elif checked or indeterminate:
        bg = widget.color("PrimaryLight3") if hovered else widget.color("Primary")
        border = widget.color("Primary")
        fg = widget.color("White")
    else:
        bg = widget.color("BgBase")
        border = widget.color("Primary") if hovered else widget.color("Border")
        fg = widget.color("TextRegular")
    radius = float(widget.token("ElCornerRadiusSmall"))
    border_w = float(widget.token("ElCheckboxBorderWidth")[0])
    paint_box(painter, rect, bg=bg, border=border, border_width=border_w, radius=radius)
    if indeterminate:
        line_w = rect.width() * 0.5
        pen = QPen(to_qcolor(fg))
        pen.setCapStyle(Qt.PenCapStyle.RoundCap)
        pen.setWidthF(max(1.0, rect.height() * 0.12))
        painter.setPen(pen)
        cy = rect.center().y()
        painter.drawLine(
            QPointF(rect.center().x() - line_w / 2.0, cy),
            QPointF(rect.center().x() + line_w / 2.0, cy),
        )
    elif checked:
        margin = rect.width() * 0.16
        icon_rect = rect.adjusted(margin, margin, -margin, -margin)
        ElIcons.paint(painter, icon_rect, "check", fg)


def _paint_scrollbar(
    widget: ElWidget,
    painter: QPainter,
    track_rect: QRectF,
    scroll: float,
    total: float,
    view_h: float,
) -> None:
    """在 ``track_rect`` 右侧绘制只读滚动条指示。"""
    if total <= view_h + 0.5 or track_rect.height() <= 0:
        return
    bar_w = float(widget.token("ElSpacingXs"))
    min_h = float(widget.token("ElSpacingXxl"))
    bar_h = min(track_rect.height(), max(min_h, view_h * view_h / max(1.0, total)))
    max_scroll = max(1.0, total - view_h)
    ratio = max(0.0, min(1.0, scroll / max_scroll))
    y = track_rect.top() + (track_rect.height() - bar_h) * ratio
    bar = QRectF(track_rect.right() - bar_w, y, bar_w, bar_h)
    painter.save()
    painter.setPen(Qt.PenStyle.NoPen)
    painter.setBrush(to_qcolor(widget.color("TextDisabled")))
    painter.drawRoundedRect(bar, bar_w / 2.0, bar_w / 2.0)
    painter.restore()


# ---------------------------------------------------------------------------
# ElTable
# ---------------------------------------------------------------------------


class ElTableColumn:
    """表格列定义（对应 Element Plus ``el-table-column``）。"""

    def __init__(
        self,
        label: str = "",
        prop: str | None = None,
        width: float | None = None,
        min_width: float = 80,
        align: str = "Left",
        fixed: bool | str = False,
        sortable: bool = False,
        formatter: Callable | None = None,
        index: int | None = None,
    ) -> None:
        """创建列定义。

        :param label: 表头文本。
        :param prop: 数据字段名；为 ``None`` 时按列位置取值。
        :param width: 固定列宽（像素）；为 ``None`` 时自动分配。
        :param min_width: 自动分配列宽时的最小宽度。
        :param align: 单元格对齐方式（``Left`` / ``Center`` / ``Right``）。
        :param fixed: 是否固定列（保留字段，当前版本按普通列绘制）。
        :param sortable: 是否允许点击表头排序。
        :param formatter: 格式化回调，支持 ``formatter(value)``、
            ``formatter(row, value)``、``formatter(row, value, index)`` 与
            ``formatter(row, column, value, index)``。
        :param index: 行数据为列表 / 元组时的强制列索引。
        """
        self.label = str(label or "")
        self.prop = prop
        self.width = None if width is None else float(width)
        self.min_width = float(min_width) if min_width is not None else 0.0
        self.align = _normalize_align_name(align)
        self.fixed = fixed
        self.sortable = bool(sortable)
        self.formatter = formatter
        self.index = None if index is None else int(index)

    def __repr__(self) -> str:  # pragma: no cover - 调试辅助
        return f"ElTableColumn({self.label!r}, prop={self.prop!r})"


def _coerce_column(spec, position: int) -> ElTableColumn:
    """把列定义（ElTableColumn / dict / 字符串）归一化为 ElTableColumn。"""
    if isinstance(spec, ElTableColumn):
        return spec
    if isinstance(spec, dict):
        label = spec.get("label", spec.get("prop", ""))
        return ElTableColumn(
            label=label,
            prop=spec.get("prop"),
            width=spec.get("width"),
            min_width=spec.get("min_width", 80),
            align=spec.get("align", "Left"),
            fixed=spec.get("fixed", False),
            sortable=bool(spec.get("sortable", False)),
            formatter=spec.get("formatter"),
            index=spec.get("index"),
        )
    return ElTableColumn(label=str(spec))


class ElTable(ElWidget):
    """数据表格（对应 Element Plus ``el-table``）。

    自绘表头与数据行，支持边框、斑马纹、固定表头、悬停 / 当前行高亮、
    点击表头排序、行点击 / 双击事件、键盘上下移动当前行以及滚轮滚动。
    """

    def __init__(
        self,
        data: Iterable | None = None,
        *,
        border: bool = False,
        stripe: bool = False,
        height: float | str | None = None,
        max_height: float | str | None = None,
        row_height: float | None = None,
        empty_text: str | None = None,
        highlight_current_row: bool = False,
        fixed_header: bool = False,
        show_header: bool = True,
        size=None,
        parent=None,
    ) -> None:
        """创建表格。

        :param data: 行数据列表，行可以是 dict 或 list / tuple。
        :param border: 是否绘制纵向与横向网格线。
        :param stripe: 是否隔行变色。
        :param height: 固定高度（数字或 ``"300px"``）。
        :param max_height: 最大高度（数字或 ``"300px"``）。
        :param row_height: 自定义行高；缺省按 ``ElTableRowHeight{Size}``。
        :param empty_text: 空数据文案，缺省取语言包 ``el.common.empty``。
        :param highlight_current_row: 当前行是否使用主色浅底高亮。
        :param fixed_header: 表头固定（滚动时只滚动数据区）。
        :param show_header: 是否显示表头。
        :param size: 尺寸档位（Small / Default / Large）。
        :param parent: 父控件。
        """
        super().__init__(parent)
        self.sort_changed = ElSignal()
        """排序变化信号：``(prop, order)``，``order`` 为 ``"ascending"`` /
        ``"descending"`` / ``None``。"""
        self.row_click = ElSignal()
        """行单击信号：``(row_index, row_data)``。"""
        self.row_double_click = ElSignal()
        """行双击信号：``(row_index, row_data)``。"""
        self.current_changed = ElSignal()
        """当前行变化信号：``(row_index)``，无当前行时为 ``-1``。"""

        self._columns: list[ElTableColumn] = []
        self._source_rows: list[Any] = []
        self._rows: list[Any] = []
        self._border = bool(border)
        self._stripe = bool(stripe)
        self._row_height = None
        if row_height is not None:
            parsed = _parse_metric(row_height)
            self._row_height = max(1.0, parsed) if parsed is not None else None
        self._empty_text = None if empty_text is None else str(empty_text)
        self._highlight_current_row = bool(highlight_current_row)
        self._fixed_header = bool(fixed_header)
        self._show_header = bool(show_header)
        self._current_row = -1
        self._hover_row = -1
        self._scroll = 0.0
        self._sort_prop = None
        self._sort_order: str | None = None
        self._header_cells: list[tuple[int, QRectF]] = []

        self.setMouseTracking(True)
        self.setFocusPolicy(Qt.FocusPolicy.StrongFocus)
        policy = QSizePolicy(
            QSizePolicy.Policy.Expanding,
            QSizePolicy.Policy.Fixed if height is not None else QSizePolicy.Policy.Preferred,
        )
        self.setSizePolicy(policy)
        if height is not None:
            px = _parse_metric(height)
            if px is not None:
                self.setFixedHeight(max(1, int(round(px))))
        if max_height is not None:
            px = _parse_metric(max_height)
            if px is not None:
                self.setMaximumHeight(max(1, int(round(px))))
        if size is not None:
            self.el_size = size
        if data is not None:
            self.set_data(data)

    # -- 列与数据 ---------------------------------------------------------
    @property
    def columns(self) -> list[ElTableColumn]:
        """当前列定义列表。"""
        return list(self._columns)

    @columns.setter
    def columns(self, value) -> None:
        self.set_columns(value or [])

    def set_columns(self, columns: Iterable) -> None:
        """整体替换列定义（接受 ElTableColumn / dict / str）。"""
        self._columns = [_coerce_column(col, idx) for idx, col in enumerate(columns or [])]
        if self._sort_prop is not None and self._find_column(self._sort_prop)[1] is None:
            self._sort_prop = None
            self._sort_order = None
        self._apply_sort()
        self._refresh()

    def add_column(self, column=None, **kwargs) -> ElTableColumn:
        """追加一列并返回归一化后的 :class:`ElTableColumn`。

        可传入 :class:`ElTableColumn`、列字典、字符串标签，或直接使用关键字参数
        （如 ``add_column(label="Name", prop="name", sortable=True)``）。
        """
        if column is None:
            column = kwargs
        elif isinstance(column, str) and kwargs:
            spec = dict(kwargs)
            spec.setdefault("label", column)
            column = spec
        elif isinstance(column, dict) and kwargs:
            spec = dict(column)
            spec.update(kwargs)
            column = spec
        col = _coerce_column(column, len(self._columns))
        self._columns.append(col)
        self._apply_sort()
        self._refresh()
        return col

    @property
    def data(self) -> list:
        """原始行数据列表（未排序）。"""
        return list(self._source_rows)

    @data.setter
    def data(self, value) -> None:
        self.set_data(value)

    def set_data(self, rows: Iterable | None) -> None:
        """设置行数据并重置当前行与滚动位置。"""
        self._source_rows = list(rows or [])
        self._current_row = -1
        self._hover_row = -1
        self._scroll = 0.0
        self._apply_sort()
        self._refresh()

    def _find_column(self, prop):
        for pos, col in enumerate(self._columns):
            if col.prop is not None and col.prop == prop:
                return pos, col
        for pos, col in enumerate(self._columns):
            if col.prop is None and col.label == prop:
                return pos, col
        if isinstance(prop, int) and 0 <= prop < len(self._columns):
            return prop, self._columns[prop]
        return -1, None

    def _cell_value(self, row, col: ElTableColumn, col_pos: int):
        if isinstance(row, dict):
            if col.prop is not None:
                return row.get(col.prop)
            return row.get(col.label)
        if isinstance(row, (list, tuple)):
            idx = col.index if col.index is not None else col_pos
            if 0 <= idx < len(row):
                return row[idx]
            return ""
        if col.prop is not None:
            return getattr(row, col.prop, "")
        return ""

    def _format_cell(self, col: ElTableColumn, row, value, row_idx: int, col_pos: int) -> str:
        fmt = col.formatter
        if fmt is None:
            return "" if value is None else str(value)
        try:
            sig = inspect.signature(fmt)
            positional = [
                p
                for p in sig.parameters.values()
                if p.kind
                in (
                    inspect.Parameter.POSITIONAL_ONLY,
                    inspect.Parameter.POSITIONAL_OR_KEYWORD,
                    inspect.Parameter.VAR_POSITIONAL,
                )
            ]
            has_varargs = any(
                p.kind == inspect.Parameter.VAR_POSITIONAL for p in sig.parameters.values()
            )
            count = len(positional)
        except (TypeError, ValueError):
            has_varargs = False
            count = 1
        try:
            if has_varargs or count >= 4:
                result = fmt(row, col, value, row_idx)
            elif count == 3:
                result = fmt(row, value, row_idx)
            elif count == 2:
                result = fmt(row, value)
            elif count == 1:
                result = fmt(value)
            else:
                result = fmt()
        except Exception:
            result = value
        return "" if result is None else str(result)

    def _column_sort_key(self, col: ElTableColumn):
        if col.prop is not None:
            return col.prop
        return col.label

    @staticmethod
    def _sort_key_value(value):
        if value is None:
            return (1, 0, 0.0, "")
        if isinstance(value, bool):
            return (0, 0, float(int(value)), "")
        if isinstance(value, (int, float)):
            return (0, 0, float(value), "")
        return (0, 1, 0.0, str(value).lower())

    def _apply_sort(self) -> None:
        rows = list(self._source_rows)
        if self._sort_prop is not None and self._sort_order in ("ascending", "descending"):
            pos, col = self._find_column(self._sort_prop)
            if col is not None:
                reverse = self._sort_order == "descending"
                rows.sort(
                    key=lambda r: self._sort_key_value(self._cell_value(r, col, pos)),
                    reverse=reverse,
                )
        self._rows = rows

    def sort_by(self, prop, order: str | None) -> None:
        """按字段排序。

        :param prop: 列字段名（``ElTableColumn.prop``；无 ``prop`` 时为列 label）。
        :param order: ``"ascending"`` / ``"descending"`` / ``None``（取消排序），
            也接受 ``"asc"`` / ``"desc"``。
        :raises ValueError: 当 ``order`` 非法时抛出。
        """
        normalized: str | None
        if order is None:
            normalized = None
        else:
            text = str(order).strip().lower()
            if text in ("ascending", "asc"):
                normalized = "ascending"
            elif text in ("descending", "desc"):
                normalized = "descending"
            elif text in ("", "none", "cancel"):
                normalized = None
            else:
                raise ValueError(f"无效的排序方向: {order!r}")
        self._sort_prop = prop
        self._sort_order = normalized
        self._apply_sort()
        self._current_row = -1
        self._scroll = 0.0
        self._refresh()
        self.sort_changed.emit(self._sort_prop, self._sort_order)

    def _toggle_sort(self, col: ElTableColumn) -> None:
        key = self._column_sort_key(col)
        if self._sort_prop == key and self._sort_order == "ascending":
            order = "descending"
        elif self._sort_prop == key and self._sort_order == "descending":
            order = None
        else:
            order = "ascending"
        self.sort_by(key, order)

    # -- 当前行 -----------------------------------------------------------
    @property
    def current_row(self) -> int:
        """当前选中行索引（无选中为 ``-1``）。"""
        return self._current_row

    @current_row.setter
    def current_row(self, index: int) -> None:
        self.set_current_row(index)

    def set_current_row(self, index: int, *, emit: bool = True) -> None:
        """设置当前行索引；越界负数归为 ``-1``，越界正数忽略。"""
        try:
            index = int(index)
        except (TypeError, ValueError):
            return
        if index < 0:
            index = -1
        elif index >= len(self._rows):
            return
        if index == self._current_row:
            return
        self._current_row = index
        if index >= 0:
            self._ensure_row_visible(index)
        self._refresh()
        if emit:
            self.current_changed.emit(index)

    def current_row_data(self):
        """当前行数据；无选中时返回 ``None``。"""
        if 0 <= self._current_row < len(self._rows):
            return self._rows[self._current_row]
        return None

    # -- 尺寸与令牌 -------------------------------------------------------
    def _table_font(self, header: bool = False):
        weight = int(self.token("ElTableHeaderFontWeight")) if header else 400
        return self.make_font(f"ElTableFontSize{self.size_variant}", weight)

    def _cell_padding(self):
        return self.token(f"ElTableCellPadding{self.size_variant}")

    def _header_height(self) -> float:
        if not self._show_header:
            return 0.0
        return float(self.token("ElTableHeaderHeight"))

    def _row_height_px(self) -> float:
        if self._row_height is not None:
            return self._row_height
        return float(self.token(f"ElTableRowHeight{self.size_variant}"))

    def _column_widths(self, total_width: float) -> list[float]:
        count = len(self._columns)
        if count == 0:
            return []
        widths = [0.0] * count
        flexible: list[int] = []
        remaining = max(0.0, float(total_width))
        for idx, col in enumerate(self._columns):
            if col.width is not None:
                widths[idx] = max(0.0, float(col.width))
                remaining -= widths[idx]
            else:
                flexible.append(idx)
        if flexible:
            mins = [max(0.0, float(self._columns[i].min_width or 0.0)) for i in flexible]
            total_min = sum(mins)
            if remaining <= 0.0:
                for i in flexible:
                    widths[i] = 0.0
            elif total_min > 0.0 and remaining <= total_min:
                for i, m in zip(flexible, mins):
                    widths[i] = remaining * m / total_min
            elif total_min > 0.0:
                extra = (remaining - total_min) / len(flexible)
                for i, m in zip(flexible, mins):
                    widths[i] = m + extra
            else:
                each = remaining / len(flexible)
                for i in flexible:
                    widths[i] = each
        return widths

    def _clamp_scroll(self, value: float) -> float:
        row_h = self._row_height_px()
        if row_h <= 0:
            return 0.0
        total = len(self._rows) * row_h
        view_h = max(0.0, float(self.height()) - self._header_height())
        return max(0.0, min(max(0.0, total - view_h), float(value)))

    def _ensure_row_visible(self, index: int) -> None:
        row_h = self._row_height_px()
        view_h = max(0.0, float(self.height()) - self._header_height())
        if view_h <= 0 or row_h <= 0:
            return
        top = index * row_h
        bottom = top + row_h
        if top < self._scroll:
            self._scroll = top
        elif bottom > self._scroll + view_h:
            self._scroll = bottom - view_h
        self._scroll = self._clamp_scroll(self._scroll)

    def sizeHint(self) -> QSize:  # noqa: N802
        header_h = self._header_height()
        row_h = self._row_height_px()
        row_count = max(1, len(self._rows))
        height = header_h + row_count * row_h
        natural_width = 0.0
        for col in self._columns:
            natural_width += col.width if col.width is not None else col.min_width
        if natural_width <= 0:
            natural_width = float(self.token("ElTableHeaderHeight")) * 8.0
        return QSize(max(1, int(round(natural_width))), max(1, int(round(height))))

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        header_h = self._header_height()
        row_h = self._row_height_px()
        return QSize(0, max(1, int(round(header_h + row_h))))

    # -- 命中测试 ---------------------------------------------------------
    def _row_at(self, pos: QPointF) -> int:
        row_h = self._row_height_px()
        if row_h <= 0:
            return -1
        top = pos.y() - self._header_height()
        if top < 0:
            return -1
        local = top + self._scroll
        index = int(local // row_h)
        if 0 <= index < len(self._rows):
            return index
        return -1

    def _header_at(self, pos: QPointF) -> int:
        if not self._show_header or self._header_height() <= 0:
            return -1
        if pos.y() < 0 or pos.y() > self._header_height():
            return -1
        widths = self._column_widths(float(self.width()))
        x = 0.0
        for idx, width in enumerate(widths):
            if x <= pos.x() <= x + width:
                return idx
            x += width
        return -1

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        if rect.width() <= 0 or rect.height() <= 0:
            return
        radius = float(self.token("ElTableRadius"))
        border_w = float(self.token("ElTableBorderWidth")[0])
        row_border_w = float(self.token("ElTableRowBorderThickness")[3])
        cell_border_w = float(self.token("ElTableCellBorderThickness")[2])
        pad = self._cell_padding()
        header_h = self._header_height()
        row_h = self._row_height_px()
        header_font = self._table_font(True)
        body_font = self._table_font(False)
        widths = self._column_widths(rect.width())
        path = rounded_path(rect, radius)
        painter.save()
        painter.setClipPath(path)
        painter.fillPath(path, to_qcolor(self.color("BgBase")))

        # 表头（滚动时保持固定）
        self._header_cells = []
        if self._show_header and header_h > 0:
            header_rect = QRectF(rect.left(), rect.top(), rect.width(), header_h)
            painter.fillRect(header_rect, to_qcolor(self.color("FillLight")))
            grid_pen = QPen(to_qcolor(self.color("BorderLight")))
            grid_pen.setWidthF(max(1.0, cell_border_w or border_w))
            x = rect.left()
            for cidx, col in enumerate(self._columns):
                w = widths[cidx] if cidx < len(widths) else 0.0
                cell_rect = QRectF(x, header_rect.top(), w, header_h)
                self._header_cells.append((cidx, cell_rect))
                text_right = cell_rect.right() - pad[2]
                sort_w = 0.0
                if col.sortable:
                    sort_icon = float(self.token("ElTableSortIconSize"))
                    sort_gap = float(self.token("ElTableSortIconGap")[2])
                    sort_w = sort_icon + sort_gap
                    key = self._column_sort_key(col)
                    active = self._sort_prop == key and self._sort_order in ("ascending", "descending")
                    if active:
                        icon_rect = QRectF(
                            text_right - sort_icon,
                            header_rect.center().y() - sort_icon / 2.0,
                            sort_icon,
                            sort_icon,
                        )
                        name = "arrow-up" if self._sort_order == "ascending" else "arrow-down"
                        ElIcons.paint(painter, icon_rect, name, self.color("Primary"))
                    else:
                        unit = sort_icon * 0.9
                        top_rect = QRectF(text_right - sort_icon, header_rect.center().y() - unit, sort_icon, unit)
                        bottom_rect = QRectF(text_right - sort_icon, header_rect.center().y(), sort_icon, unit)
                        ElIcons.paint(painter, top_rect, "caret-top", self.color("TextPlaceholder"))
                        ElIcons.paint(painter, bottom_rect, "caret-bottom", self.color("TextPlaceholder"))
                text_x = cell_rect.left() + pad[0]
                text_rect = QRectF(text_x, cell_rect.top(), max(0.0, text_right - sort_w - text_x), header_h)
                draw_text(
                    painter,
                    text_rect,
                    col.label,
                    header_font,
                    self.color("TextPrimary"),
                    align=_align_flags(col.align),
                    elide=True,
                )
                if self._border and cidx < len(self._columns) - 1 and cell_border_w > 0:
                    painter.setPen(grid_pen)
                    painter.drawLine(
                        QPointF(cell_rect.right(), cell_rect.top()),
                        QPointF(cell_rect.right(), cell_rect.bottom()),
                    )
                x += w
            if row_border_w > 0:
                pen = QPen(to_qcolor(self.color("BorderLight")))
                pen.setWidthF(max(1.0, row_border_w))
                painter.setPen(pen)
                painter.drawLine(
                    QPointF(rect.left(), header_rect.bottom()),
                    QPointF(rect.right(), header_rect.bottom()),
                )

        # 数据区
        body_top = rect.top() + header_h
        body_rect = QRectF(rect.left(), body_top, rect.width(), max(0.0, rect.bottom() - body_top))
        painter.save()
        painter.setClipRect(body_rect)
        rows = self._rows
        if not rows:
            empty = self._empty_text if self._empty_text is not None else self.locale_text("el.common.empty")
            draw_text(
                painter,
                body_rect,
                empty,
                body_font,
                self.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignCenter,
                elide=True,
            )
        else:
            total_h = len(rows) * row_h
            view_h = body_rect.height()
            self._scroll = self._clamp_scroll(self._scroll)
            scroll = self._scroll
            first = max(0, int(scroll // row_h)) if row_h > 0 else 0
            last = (
                min(len(rows), int((scroll + view_h) // row_h) + 2)
                if row_h > 0
                else len(rows)
            )
            for ridx in range(first, last):
                row = rows[ridx]
                y = body_top + ridx * row_h - scroll
                row_rect = QRectF(rect.left(), y, rect.width(), row_h)
                if row_rect.bottom() < body_top or row_rect.top() > body_rect.bottom():
                    continue
                if self._highlight_current_row and ridx == self._current_row:
                    bg = self.color("PrimaryLight9")
                elif ridx == self._hover_row:
                    bg = self.color("FillLight")
                elif self._stripe and ridx % 2 == 1:
                    bg = self.color("FillLighter")
                else:
                    bg = self.color("BgBase")
                painter.fillRect(row_rect, to_qcolor(bg))
                x = rect.left()
                for cidx, col in enumerate(self._columns):
                    w = widths[cidx] if cidx < len(widths) else 0.0
                    cell_rect = QRectF(x, row_rect.top(), w, row_h)
                    value = self._cell_value(row, col, cidx)
                    text = self._format_cell(col, row, value, ridx, cidx)
                    text_rect = QRectF(
                        cell_rect.left() + pad[0],
                        cell_rect.top(),
                        max(0.0, w - pad[0] - pad[2]),
                        row_h,
                    )
                    draw_text(
                        painter,
                        text_rect,
                        text,
                        body_font,
                        self.color("TextRegular"),
                        align=_align_flags(col.align),
                        elide=True,
                    )
                    if self._border and cell_border_w > 0 and cidx < len(self._columns) - 1:
                        pen = QPen(to_qcolor(self.color("BorderLight")))
                        pen.setWidthF(cell_border_w)
                        painter.setPen(pen)
                        painter.drawLine(
                            QPointF(cell_rect.right(), row_rect.top()),
                            QPointF(cell_rect.right(), row_rect.bottom()),
                        )
                    x += w
                if row_border_w > 0:
                    pen = QPen(to_qcolor(self.color("BorderLight" if self._border else "BorderLighter")))
                    pen.setWidthF(row_border_w)
                    painter.setPen(pen)
                    painter.drawLine(
                        QPointF(rect.left(), row_rect.bottom()),
                        QPointF(rect.right(), row_rect.bottom()),
                    )
            if total_h > view_h + 0.5:
                _paint_scrollbar(self, painter, body_rect, scroll, total_h, view_h)
        painter.restore()
        painter.restore()

        if border_w > 0:
            paint_box(
                painter,
                rect,
                bg=None,
                border=self.color("BorderLight"),
                border_width=border_w,
                radius=radius,
            )

    # -- 交互 -------------------------------------------------------------
    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        row = self._row_at(event.position())
        if row != self._hover_row:
            self._hover_row = row
            self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_row != -1:
            self._hover_row = -1
            self.update()
        super().leaveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton and self.isEnabled():
            pos = event.position()
            if self._show_header and pos.y() < self._header_height():
                idx = self._header_at(pos)
                if 0 <= idx < len(self._columns):
                    col = self._columns[idx]
                    if col.sortable:
                        self._toggle_sort(col)
                        event.accept()
                        return
            row = self._row_at(pos)
            if 0 <= row < len(self._rows):
                self.set_current_row(row)
                self.row_click.emit(row, self._rows[row])
                event.accept()
                return
        super().mouseReleaseEvent(event)

    def mouseDoubleClickEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton and self.isEnabled():
            row = self._row_at(event.position())
            if 0 <= row < len(self._rows):
                self.set_current_row(row)
                self.row_double_click.emit(row, self._rows[row])
                event.accept()
                return
        super().mouseDoubleClickEvent(event)

    def wheelEvent(self, event) -> None:  # noqa: N802
        row_h = self._row_height_px()
        delta = -event.angleDelta().y() / 120.0 * row_h * 3.0
        if delta:
            new_scroll = self._clamp_scroll(self._scroll + delta)
            if new_scroll != self._scroll:
                self._scroll = new_scroll
                self.update()
                event.accept()
                return
        super().wheelEvent(event)

    def keyPressEvent(self, event) -> None:  # noqa: N802
        key = event.key()
        if self._rows and key in (
            Qt.Key.Key_Up,
            Qt.Key.Key_Down,
            Qt.Key.Key_PageUp,
            Qt.Key.Key_PageDown,
            Qt.Key.Key_Home,
            Qt.Key.Key_End,
        ):
            row_h = self._row_height_px()
            page = max(1, int(max(1.0, float(self.height()) - self._header_height()) // max(1.0, row_h)))
            cur = self._current_row
            if key == Qt.Key.Key_Up:
                target = 0 if cur < 0 else max(0, cur - 1)
            elif key == Qt.Key.Key_Down:
                target = 0 if cur < 0 else min(len(self._rows) - 1, cur + 1)
            elif key == Qt.Key.Key_PageUp:
                target = max(0, (0 if cur < 0 else cur) - page)
            elif key == Qt.Key.Key_PageDown:
                target = min(len(self._rows) - 1, (0 if cur < 0 else cur) + page)
            elif key == Qt.Key.Key_Home:
                target = 0
            else:
                target = len(self._rows) - 1
            self.set_current_row(target)
            event.accept()
            return
        super().keyPressEvent(event)


class ElTableV2(ElTable):
    """表格 V2 兼容入口（对应 Element Plus ``el-table-v2``）。

    别名占位：当前直接复用 :class:`ElTable` 的渲染、排序、选择与滚动能力，
    暂未实现虚拟滚动 / 固定列等 V2 特性；大数据量场景请注意性能限制。
    """


# ---------------------------------------------------------------------------
# ElDescriptions
# ---------------------------------------------------------------------------


class ElDescriptionsItem:
    """描述列表条目（对应 Element Plus ``el-descriptions-item``）。"""

    def __init__(
        self,
        label: str = "",
        value: Any = "",
        span: int = 1,
        label_width: float | None = None,
    ) -> None:
        """创建条目。

        :param label: 标签文本。
        :param value: 值文本（非字符串会自动 ``str``）。
        :param span: 占据的列数（至少 1）。
        :param label_width: 该条目自定义标签宽度；缺省用令牌值。
        """
        self.label = str(label or "")
        self.value = value
        self.span = max(1, int(span or 1))
        self.label_width = None if label_width is None else float(label_width)

    @property
    def value_text(self) -> str:
        """值文本（``None`` 视为空串）。"""
        return "" if self.value is None else str(self.value)

    def __repr__(self) -> str:  # pragma: no cover - 调试辅助
        return f"ElDescriptionsItem({self.label!r}, {self.value!r}, span={self.span})"


class ElDescriptions(ElWidget):
    """描述列表（对应 Element Plus ``el-descriptions``）。

    支持横向 / 纵向排列、跨列条目、边框网格、标题与右侧附加文本。
    """

    def __init__(
        self,
        column: int = 3,
        border: bool = False,
        direction: str = "Horizontal",
        title: str = "",
        extra: str = "",
        size=None,
        parent=None,
    ) -> None:
        """创建描述列表。

        :param column: 每行列数。
        :param border: 是否绘制边框网格与标签填充底色。
        :param direction: ``"Horizontal"``（标签在左）或 ``"Vertical"``（标签在上）。
        :param title: 顶部标题。
        :param extra: 顶部右侧附加文本。
        :param size: 尺寸档位。
        :param parent: 父控件。
        """
        super().__init__(parent)
        self._column = max(1, int(column or 1))
        self._border = bool(border)
        text = str(direction or "Horizontal").strip().lower()
        self._direction = "Vertical" if text == "vertical" else "Horizontal"
        self._title = str(title or "")
        self._extra = str(extra or "")
        self._items: list[ElDescriptionsItem] = []
        policy = QSizePolicy(QSizePolicy.Policy.Preferred, QSizePolicy.Policy.Preferred)
        policy.setHeightForWidth(True)
        self.setSizePolicy(policy)
        if size is not None:
            self.el_size = size

    # -- 属性与条目 -------------------------------------------------------
    @property
    def column(self) -> int:
        return self._column

    @column.setter
    def column(self, value: int) -> None:
        self._column = max(1, int(value or 1))
        self._refresh()

    @property
    def border(self) -> bool:
        return self._border

    @border.setter
    def border(self, value: bool) -> None:
        self._border = bool(value)
        self._refresh()

    @property
    def direction(self) -> str:
        return self._direction

    @direction.setter
    def direction(self, value: str) -> None:
        text = str(value or "Horizontal").strip().lower()
        self._direction = "Vertical" if text == "vertical" else "Horizontal"
        self._refresh()

    @property
    def title(self) -> str:
        return self._title

    @title.setter
    def title(self, value: str) -> None:
        self._title = str(value or "")
        self._refresh()

    @property
    def extra(self) -> str:
        return self._extra

    @extra.setter
    def extra(self, value: str) -> None:
        self._extra = str(value or "")
        self._refresh()

    @property
    def items(self) -> list[ElDescriptionsItem]:
        """当前条目列表。"""
        return list(self._items)

    def add_item(
        self,
        label: str = "",
        value: Any = "",
        span: int = 1,
        label_width: float | None = None,
    ) -> ElDescriptionsItem:
        """添加一个条目并返回 :class:`ElDescriptionsItem`。"""
        item = ElDescriptionsItem(label, value, span, label_width)
        self._items.append(item)
        self._refresh()
        return item

    def add(self, item) -> ElDescriptionsItem:
        """添加条目（接受 ElDescriptionsItem / dict / 二元组）。"""
        if isinstance(item, ElDescriptionsItem):
            entry = item
        elif isinstance(item, dict):
            entry = ElDescriptionsItem(
                item.get("label", ""),
                item.get("value", ""),
                item.get("span", 1),
                item.get("label_width"),
            )
        elif isinstance(item, (tuple, list)):
            values = list(item)
            entry = ElDescriptionsItem(
                values[0] if len(values) > 0 else "",
                values[1] if len(values) > 1 else "",
                values[2] if len(values) > 2 else 1,
                values[3] if len(values) > 3 else None,
            )
        else:
            entry = ElDescriptionsItem(str(item), "")
        self._items.append(entry)
        self._refresh()
        return entry

    # -- 度量与布局 -------------------------------------------------------
    def _fonts(self):
        size_token = f"ElDescriptionsFontSize{self.size_variant}"
        label_font = self.make_font(size_token, int(self.token("ElDescriptionsLabelFontWeight")))
        value_font = self.make_font(size_token, 400)
        title_font = self.make_font(size_token, int(self.token("ElDescriptionsLabelFontWeight")))
        extra_font = self.make_font(size_token, 400)
        return label_font, value_font, title_font, extra_font

    def _build_layout(self, width: float) -> dict:
        width = max(0.0, float(width))
        pad = self.token(f"ElDescriptionsCellPadding{self.size_variant}")
        label_font, value_font, title_font, extra_font = self._fonts()
        label_metrics = QFontMetricsF(label_font)
        value_metrics = QFontMetricsF(value_font)
        title_metrics = QFontMetricsF(title_font)
        extra_metrics = QFontMetricsF(extra_font)
        has_title_row = bool(self._title or self._extra)
        title_row_h = 0.0
        if has_title_row:
            title_row_h = max(
                title_metrics.height() if self._title else 0.0,
                extra_metrics.height() if self._extra else 0.0,
            )
        title_gap = float(self.token("ElDescriptionsVerticalGap")[3]) if has_title_row else 0.0
        table_top = title_row_h + title_gap
        column = self._column
        slot_w = width / column if column > 0 else 0.0
        vertical = self._direction == "Vertical"
        gap_v = float(self.token("ElDescriptionsVerticalGap")[3])

        rows_def: list[list[tuple[ElDescriptionsItem, int, int]]] = []
        current: list[tuple[ElDescriptionsItem, int, int]] = []
        used = 0
        for item in self._items:
            span = max(1, min(column, int(item.span or 1)))
            if current and used + span > column:
                rows_def.append(current)
                current = []
                used = 0
            current.append((item, used, span))
            used += span
        if current:
            rows_def.append(current)

        layout_rows = []
        y = table_top
        for row_def in rows_def:
            heights: list[float] = []
            for item, _start, _span in row_def:
                label_text = item.label or ""
                value_text = item.value_text
                if vertical:
                    label_h = label_metrics.height() if label_text else 0.0
                    value_h = value_metrics.height() if value_text else 0.0
                    inner_h = label_h + (gap_v if label_text and value_text else 0.0) + value_h
                    if inner_h <= 0:
                        inner_h = value_metrics.height()
                    heights.append(pad[1] + inner_h + pad[3])
                else:
                    text_h = max(
                        label_metrics.height() if label_text else 0.0,
                        value_metrics.height() if value_text else 0.0,
                    )
                    heights.append(pad[1] + max(text_h, value_metrics.height()) + pad[3])
            row_h = max(heights) if heights else 0.0
            row_entries = []
            for (item, start, span), _h in zip(row_def, heights):
                x = start * slot_w
                w = span * slot_w
                rect = QRectF(x, 0.0, w, row_h)
                label_text = item.label or ""
                value_text = item.value_text
                if vertical:
                    label_h = label_metrics.height() if label_text else 0.0
                    value_h = value_metrics.height() if value_text else 0.0
                    inner_h = label_h + (gap_v if label_text and value_text else 0.0) + value_h
                    if inner_h <= 0:
                        inner_h = value_metrics.height()
                    top_pad = pad[1] + max(0.0, (row_h - pad[1] - pad[3] - inner_h) / 2.0)
                    label_rect = QRectF(x, top_pad, w, label_h) if label_text else QRectF(x, top_pad, w, 0.0)
                    value_top = top_pad + label_h + (gap_v if label_text and value_text else 0.0)
                    value_rect = QRectF(x, value_top, w, value_h) if value_text else QRectF(x, value_top, w, 0.0)
                else:
                    lw = (
                        float(item.label_width)
                        if item.label_width is not None
                        else float(self.token("ElDescriptionsLabelWidth"))
                    )
                    if w > 0.0:
                        lw = max(0.0, min(lw, w * 0.6))
                    label_rect = QRectF(x, 0.0, lw, row_h)
                    value_rect = QRectF(x + lw, 0.0, max(0.0, w - lw), row_h)
                row_entries.append(
                    {
                        "item": item,
                        "rect": rect,
                        "label_rect": label_rect,
                        "value_rect": value_rect,
                        "label_text": label_text,
                        "value_text": value_text,
                    }
                )
            layout_rows.append({"y": y, "height": row_h, "entries": row_entries})
            y += row_h

        if not layout_rows:
            total_height = table_top + pad[1] + value_metrics.height() + pad[3]
        else:
            total_height = y
        return {
            "width": width,
            "pad": pad,
            "label_font": label_font,
            "value_font": value_font,
            "label_metrics": label_metrics,
            "value_metrics": value_metrics,
            "title_font": title_font,
            "title_metrics": title_metrics,
            "extra_font": extra_font,
            "extra_metrics": extra_metrics,
            "title_row_h": title_row_h,
            "title_gap": title_gap,
            "table_top": table_top,
            "rows": layout_rows,
            "total_height": total_height,
            "empty": not layout_rows,
        }

    def hasHeightForWidth(self) -> bool:  # noqa: N802
        return True

    def heightForWidth(self, width: int) -> int:  # noqa: N802
        return max(1, int(round(self._build_layout(float(width))["total_height"])))

    def sizeHint(self) -> QSize:  # noqa: N802
        pad = self.token(f"ElDescriptionsCellPadding{self.size_variant}")
        label_font, value_font, title_font, extra_font = self._fonts()
        label_metrics = QFontMetricsF(label_font)
        value_metrics = QFontMetricsF(value_font)
        title_metrics = QFontMetricsF(title_font)
        extra_metrics = QFontMetricsF(extra_font)
        label_width = float(self.token("ElDescriptionsLabelWidth"))
        max_label = max(
            [label_width]
            + [label_metrics.horizontalAdvance(item.label) + pad[0] + pad[2] for item in self._items]
        )
        max_value = max(
            [0.0]
            + [
                value_metrics.horizontalAdvance(item.value_text) + pad[0] + pad[2]
                for item in self._items
            ]
        )
        if self._direction == "Vertical":
            slot_w = max(max_label, max_value)
            width = slot_w * self._column
        else:
            width = (max_label + max_value) * self._column
        title_w = title_metrics.horizontalAdvance(self._title) if self._title else 0.0
        extra_w = extra_metrics.horizontalAdvance(self._extra) if self._extra else 0.0
        if self._title and self._extra:
            title_w += float(self.token("ElSpacingSm")) + extra_w
        else:
            title_w = max(title_w, extra_w)
        width = max(width, title_w, 1.0)
        info = self._build_layout(width)
        return QSize(max(1, int(round(width))), max(1, int(round(info["total_height"]))))

    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        if rect.width() <= 0 or rect.height() <= 0:
            return
        info = self._build_layout(rect.width())
        border_w = float(self.token("ElDescriptionsBorderWidth")[0])
        radius = float(self.token("ElDescriptionsRadius")) if self._border else 0.0

        painter.save()
        painter.fillRect(rect, to_qcolor(self.color("BgBase")))
        if self._border:
            path = rounded_path(rect, radius)
            painter.setClipPath(path)

        # 标题与附加文本
        if self._title or self._extra:
            top = rect.top()
            h = info["title_row_h"]
            if self._title:
                extra_w = (
                    info["extra_metrics"].horizontalAdvance(self._extra)
                    + float(self.token("ElSpacingSm"))
                    if self._extra
                    else 0.0
                )
                title_rect = QRectF(rect.left(), top, max(0.0, rect.width() - extra_w), h)
                draw_text(
                    painter,
                    title_rect,
                    self._title,
                    info["title_font"],
                    self.color("TextPrimary"),
                    align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                    elide=True,
                )
            if self._extra:
                extra_rect = QRectF(rect.left(), top, rect.width(), h)
                draw_text(
                    painter,
                    extra_rect,
                    self._extra,
                    info["extra_font"],
                    self.color("TextSecondary"),
                    align=Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter,
                    elide=True,
                )

        pad = info["pad"]
        gap_v = float(self.token("ElDescriptionsVerticalGap")[3])
        vertical = self._direction == "Vertical"
        if info["empty"]:
            empty_rect = QRectF(
                rect.left(),
                rect.top() + info["table_top"],
                rect.width(),
                max(0.0, rect.height() - info["table_top"]),
            )
            draw_text(
                painter,
                empty_rect,
                self.locale_text("el.common.empty"),
                info["value_font"],
                self.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignCenter,
                elide=True,
            )
        else:
            grid_pen = QPen(to_qcolor(self.color("BorderLight")))
            grid_pen.setWidthF(border_w)
            for row in info["rows"]:
                row_y = rect.top() + row["y"]
                for entry in row["entries"]:
                    er = entry["rect"]
                    cell_rect = QRectF(rect.left() + er.left(), row_y, er.width(), er.height())
                    lr = entry["label_rect"]
                    vr = entry["value_rect"]
                    label_rect = QRectF(rect.left() + lr.left(), row_y + lr.top(), lr.width(), lr.height())
                    value_rect = QRectF(rect.left() + vr.left(), row_y + vr.top(), vr.width(), vr.height())
                    if self._border:
                        painter.fillRect(cell_rect, to_qcolor(self.color("BgBase")))
                        if not vertical:
                            painter.fillRect(label_rect, to_qcolor(self.color("FillLight")))
                    label_color = self.color("TextPrimary" if self._border else "TextSecondary")
                    if entry["label_text"]:
                        label_text_rect = label_rect.adjusted(pad[0], 0.0, -pad[2], 0.0)
                        if label_text_rect.width() > 0:
                            draw_text(
                                painter,
                                label_text_rect,
                                entry["label_text"],
                                info["label_font"],
                                label_color,
                                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                                elide=True,
                            )
                    if entry["value_text"]:
                        value_text_rect = value_rect.adjusted(pad[0], 0.0, -pad[2], 0.0)
                        if value_text_rect.width() > 0:
                            draw_text(
                                painter,
                                value_text_rect,
                                entry["value_text"],
                                info["value_font"],
                                self.color("TextRegular"),
                                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                                elide=True,
                            )
                    if self._border and border_w > 0:
                        half = border_w / 2.0
                        painter.setPen(grid_pen)
                        painter.setBrush(Qt.BrushStyle.NoBrush)
                        painter.drawRect(cell_rect.adjusted(half, half, -half, -half))
                        if vertical and entry["label_text"] and entry["value_text"]:
                            sep_y = label_rect.bottom() + gap_v / 2.0
                            painter.drawLine(
                                QPointF(cell_rect.left() + border_w, sep_y),
                                QPointF(cell_rect.right() - border_w, sep_y),
                            )
        painter.restore()
        if self._border and border_w > 0:
            paint_box(
                painter,
                rect,
                bg=None,
                border=self.color("BorderLight"),
                border_width=border_w,
                radius=radius,
            )


# ---------------------------------------------------------------------------
# ElTimeline
# ---------------------------------------------------------------------------


class ElTimelineItem:
    """时间线节点（对应 Element Plus ``el-timeline-item``）。"""

    def __init__(
        self,
        timestamp: str = "",
        content: Any = "",
        item_type: str | None = None,
        icon: str | None = None,
        hollow: bool = False,
        color: Any = None,
        size: str = "Normal",
    ) -> None:
        """创建时间线节点。

        :param timestamp: 时间戳文本。
        :param content: 内容文本，或直接传入 QWidget 作为自定义内容。
        :param item_type: 节点类型（``Primary`` / ``Success`` / ``Warning`` /
            ``Danger`` / ``Info``）。
        :param icon: 节点图标名（来自 ``elqt.assets/icons``）。
        :param hollow: 节点是否为空心圆。
        :param color: 自定义节点颜色（语义色名或颜色字符串）。
        :param size: 节点尺寸档位（保留字段）。
        """
        self.timestamp = str(timestamp or "")
        self.item_type = None if item_type is None else str(item_type)
        self.icon = _coerce_icon(icon)
        self.hollow = bool(hollow)
        self.color = color
        self.size = str(size or "Normal")
        self.content_widget: QWidget | None = None
        self.content: Any = ""
        self._owner: ElTimeline | None = None
        if isinstance(content, QWidget):
            self.set_content(content)
        else:
            self.content = "" if content is None else content

    def set_content(self, widget: QWidget | None) -> QWidget | None:
        """设置自定义内容控件（会通知所属 ElTimeline 重新布局）。"""
        old = self.content_widget
        if old is not None and old is not widget:
            if self._owner is not None:
                self._owner._release_item_widget(old)
            old.setParent(None)
        self.content_widget = widget
        if widget is not None:
            self.content = ""
            if self._owner is not None:
                self._owner._adopt_item_widget(widget)
                self._owner._refresh()
        elif self._owner is not None:
            self._owner._refresh()
        return widget

    @property
    def content_text(self) -> str:
        """内容文本（``None`` 视为空串）。"""
        return "" if self.content is None else str(self.content)

    def __repr__(self) -> str:  # pragma: no cover - 调试辅助
        return f"ElTimelineItem({self.timestamp!r}, {self.content!r}, type={self.item_type!r})"


class ElTimeline(ElWidget):
    """时间线（对应 Element Plus ``el-timeline``）。

    竖向绘制节点、连接线、时间戳与内容文本 / 自定义内容控件，支持反转顺序。
    """

    _TYPE_COLORS = {
        "primary": "Primary",
        "success": "Success",
        "warning": "Warning",
        "danger": "Danger",
        "error": "Danger",
        "info": "Info",
    }

    def __init__(self, reverse: bool = False, parent=None) -> None:
        """创建时间线。

        :param reverse: 是否反转节点显示顺序。
        :param parent: 父控件。
        """
        super().__init__(parent)
        self._reverse = bool(reverse)
        self._items: list[ElTimelineItem] = []
        self.setSizePolicy(QSizePolicy.Policy.Preferred, QSizePolicy.Policy.Preferred)

    # -- 数据 -------------------------------------------------------------
    @property
    def reverse(self) -> bool:
        return self._reverse

    @reverse.setter
    def reverse(self, value: bool) -> None:
        self._reverse = bool(value)
        self._refresh()

    @property
    def items(self) -> list[ElTimelineItem]:
        """当前节点列表（原始顺序）。"""
        return list(self._items)

    def _display_items(self) -> list[ElTimelineItem]:
        return list(reversed(self._items)) if self._reverse else list(self._items)

    def add_item(
        self,
        timestamp: str = "",
        content: Any = "",
        item_type: str | None = None,
        icon: str | None = None,
        hollow: bool = False,
        color: Any = None,
        size: str = "Normal",
    ) -> ElTimelineItem:
        """添加时间线节点并返回 :class:`ElTimelineItem`。"""
        item = ElTimelineItem(
            timestamp=timestamp,
            content=content,
            item_type=item_type,
            icon=icon,
            hollow=hollow,
            color=color,
            size=size,
        )
        self._append_item(item)
        return item

    def add(self, item) -> ElTimelineItem:
        """添加节点（接受 ElTimelineItem / dict / 文本 / QWidget）。"""
        if isinstance(item, ElTimelineItem):
            entry = item
        elif isinstance(item, dict):
            entry = ElTimelineItem(
                timestamp=item.get("timestamp", ""),
                content=item.get("content", ""),
                item_type=item.get("item_type", item.get("type")),
                icon=item.get("icon"),
                hollow=bool(item.get("hollow", False)),
                color=item.get("color"),
                size=item.get("size", "Normal"),
            )
        elif isinstance(item, QWidget):
            entry = ElTimelineItem(content=item)
        else:
            entry = ElTimelineItem(content=str(item))
        self._append_item(entry)
        return entry

    def _append_item(self, item: ElTimelineItem) -> None:
        item._owner = self
        self._items.append(item)
        if item.content_widget is not None:
            self._adopt_item_widget(item.content_widget)
        self._refresh()

    def _adopt_item_widget(self, widget: QWidget) -> None:
        if widget.parentWidget() is not self:
            widget.setParent(self)
        widget.show()

    def _release_item_widget(self, widget: QWidget) -> None:
        if widget.parentWidget() is self:
            widget.hide()

    # -- 度量与布局 -------------------------------------------------------
    def _timeline_font(self):
        return self.make_font("ElTimelineFontSize", 400)

    def _timestamp_font(self):
        return self.make_font("ElTimelineTimestampFontSize", 400)

    def _item_color(self, item: ElTimelineItem) -> ElColor:
        if item.color is not None:
            return _resolve_custom_color(self, item.color)
        key = str(item.item_type or "Primary").strip().lower()
        token = self._TYPE_COLORS.get(key)
        if token is None:
            token = str(item.item_type or "Primary")
        try:
            return self.color(token)
        except Exception:
            return self.color("Primary")

    def _layout_items(self, available_width: float | None = None) -> dict:
        items = self._display_items()
        node_size = float(self.token("ElTimelineNodeSize"))
        node_margin = self.token("ElTimelineNodeMargin")
        content_gap = float(self.token("ElTimelineContentGap")[0])
        item_margin = self.token("ElTimelineItemMargin")
        content_pad = self.token("ElTimelineContentPadding")
        has_ts = any(bool(item.timestamp) for item in items)
        ts_w = float(self.token("ElTimelineTimestampWidth")) if has_ts else 0.0
        content_x = ts_w + node_size + content_gap
        font = self._timeline_font()
        ts_font = self._timestamp_font()
        metrics = QFontMetricsF(font)
        ts_metrics = QFontMetricsF(ts_font)
        top_offset = float(node_margin[1])
        bottom_gap = float(item_margin[3]) if float(item_margin[3]) > 0 else float(content_pad[3])

        entries = []
        y = 0.0
        max_content_w = 0.0
        for item in items:
            widget = item.content_widget
            if widget is not None:
                hint = widget.sizeHint()
                content_w = float(max(1, hint.width()))
                content_h = float(max(1, hint.height()))
            else:
                text = item.content_text
                lines = text.split("\n") if text else []
                content_w = max((metrics.horizontalAdvance(line) for line in lines), default=0.0)
                content_h = metrics.height() * len(lines) if lines else 0.0
            ts_h = ts_metrics.height() if item.timestamp else 0.0
            body_h = max(node_size, ts_h, content_h)
            item_h = top_offset + body_h + bottom_gap
            max_content_w = max(max_content_w, content_w)
            entries.append(
                {
                    "item": item,
                    "y": y,
                    "height": item_h,
                    "node_top": y + top_offset,
                    "content_width": content_w,
                    "content_height": content_h,
                }
            )
            y += item_h

        if available_width is None:
            content_area_w = max_content_w
            natural_width = content_x + max_content_w
        else:
            content_area_w = max(0.0, float(available_width) - content_x)
            natural_width = float(available_width)
        for entry in entries:
            entry["content_x"] = content_x
            entry["content_area_w"] = content_area_w
        return {
            "entries": entries,
            "height": y,
            "ts_w": ts_w,
            "node_size": node_size,
            "node_x": ts_w + node_size / 2.0,
            "content_x": content_x,
            "content_area_w": content_area_w,
            "natural_width": natural_width,
            "font": font,
            "ts_font": ts_font,
            "metrics": metrics,
            "ts_metrics": ts_metrics,
        }

    def _layout_widgets(self) -> None:
        info = self._layout_items(float(self.width()))
        for entry in info["entries"]:
            widget = entry["item"].content_widget
            if widget is None:
                continue
            if widget.parentWidget() is not self:
                widget.setParent(self)
                widget.show()
            widget.setGeometry(
                int(round(entry["content_x"])),
                int(round(entry["node_top"])),
                max(1, int(round(entry["content_area_w"]))),
                max(1, int(round(entry["content_height"]))),
            )

    def _refresh(self) -> None:
        self._layout_widgets()
        super()._refresh()

    def resizeEvent(self, event) -> None:  # noqa: N802
        super().resizeEvent(event)
        self._layout_widgets()

    def sizeHint(self) -> QSize:  # noqa: N802
        info = self._layout_items(None)
        if not info["entries"]:
            return QSize(1, 1)
        return QSize(
            max(1, int(round(info["natural_width"]))),
            max(1, int(round(info["height"]))),
        )

    def paint_content(self, painter: QPainter) -> None:
        info = self._layout_items(float(self.width()))
        entries = info["entries"]
        if not entries:
            return
        node_size = info["node_size"]
        node_x = info["node_x"]
        line_w = float(self.token("ElTimelineLineWidth"))
        node_border = float(self.token("ElTimelineNodeBorderWidth"))
        node_radius = float(self.token("ElTimelineRadius"))
        ts_gap = float(self.token("ElTimelineTimestampGap")[2])

        # 连接线（画在节点下方）
        if len(entries) > 1:
            pen = QPen(to_qcolor(self.color("BorderLight")))
            pen.setWidthF(max(1.0, line_w))
            painter.setPen(pen)
            for idx in range(len(entries) - 1):
                first = entries[idx]
                second = entries[idx + 1]
                y1 = first["node_top"] + node_size / 2.0
                y2 = second["node_top"] + node_size / 2.0
                painter.drawLine(QPointF(node_x, y1), QPointF(node_x, y2))

        for entry in entries:
            item: ElTimelineItem = entry["item"]
            color = self._item_color(item)
            node_rect = QRectF(
                node_x - node_size / 2.0,
                entry["node_top"],
                node_size,
                node_size,
            )
            if item.icon:
                paint_box(
                    painter,
                    node_rect,
                    bg=self.color("BgBase"),
                    border=color,
                    border_width=node_border,
                    radius=node_radius,
                )
                inset = node_size * 0.2
                ElIcons.paint(
                    painter,
                    node_rect.adjusted(inset, inset, -inset, -inset),
                    item.icon,
                    color,
                )
            elif item.hollow:
                paint_box(
                    painter,
                    node_rect,
                    bg=self.color("BgBase"),
                    border=color,
                    border_width=node_border,
                    radius=node_radius,
                )
            else:
                paint_box(
                    painter,
                    node_rect,
                    bg=color,
                    border=color,
                    border_width=0.0,
                    radius=node_radius,
                )

            if item.timestamp:
                ts_rect = QRectF(
                    0.0,
                    entry["node_top"],
                    max(0.0, info["ts_w"] - ts_gap),
                    info["ts_metrics"].height(),
                )
                draw_text(
                    painter,
                    ts_rect,
                    item.timestamp,
                    info["ts_font"],
                    self.color("TextSecondary"),
                    align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                    elide=True,
                )

            if item.content_widget is None:
                text = item.content_text
                if text:
                    lines = text.split("\n")
                    line_h = info["metrics"].height()
                    x = entry["content_x"]
                    width = max(0.0, entry["content_area_w"])
                    for line_idx, line in enumerate(lines):
                        draw_text(
                            painter,
                            QRectF(
                                x,
                                entry["node_top"] + line_idx * line_h,
                                width,
                                line_h,
                            ),
                            line,
                            info["font"],
                            self.color("TextRegular"),
                            align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                            elide=True,
                        )


# ---------------------------------------------------------------------------
# ElImage
# ---------------------------------------------------------------------------


class _ElImagePreview(ElWidget):
    """图片预览遮罩层：覆盖在当前窗口子控件之上，点击或 Esc 关闭。"""

    def __init__(self, owner: "ElImage") -> None:
        parent = owner.window()
        super().__init__(parent)
        self._owner = owner
        self._close_rect = QRectF()
        self.setAttribute(Qt.WidgetAttribute.WA_NoSystemBackground, True)
        self.setFocusPolicy(Qt.FocusPolicy.StrongFocus)
        self.setCursor(Qt.CursorShape.PointingHandCursor)
        if parent is not None:
            parent.installEventFilter(self)

    def eventFilter(self, obj, event) -> bool:  # noqa: N802
        if obj is self.parentWidget() and event.type() == QEvent.Type.Resize:
            self.setGeometry(obj.rect())
        return super().eventFilter(obj, event)

    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        if rect.width() <= 0 or rect.height() <= 0:
            return
        painter.fillRect(rect, to_qcolor(self.color("Overlay")))
        pad = self.token("ElImagePreviewPadding")
        max_w = float(self.token("ElImagePreviewMaxWidth"))
        max_h = float(self.token("ElImagePreviewMaxHeight"))
        avail_w = max(0.0, min(rect.width() - pad[0] - pad[2], max_w))
        avail_h = max(0.0, min(rect.height() - pad[1] - pad[3], max_h))
        area = QRectF(
            rect.left() + pad[0] + (rect.width() - pad[0] - pad[2] - avail_w) / 2.0,
            rect.top() + pad[1] + (rect.height() - pad[1] - pad[3] - avail_h) / 2.0,
            avail_w,
            avail_h,
        )
        pixmap = self._owner._pixmap
        if pixmap is not None and not pixmap.isNull() and avail_w > 0 and avail_h > 0:
            scaled = pixmap.scaled(
                int(round(avail_w)),
                int(round(avail_h)),
                Qt.AspectRatioMode.KeepAspectRatio,
                Qt.TransformationMode.SmoothTransformation,
            )
            target = QRectF(0.0, 0.0, scaled.width(), scaled.height())
            target.moveCenter(area.center())
            painter.setRenderHint(QPainter.RenderHint.SmoothPixmapTransform, True)
            painter.drawPixmap(target, scaled, QRectF(scaled.rect()))
        close_size = float(self.token("ElImagePreviewCloseSize"))
        close_icon = float(self.token("ElImagePreviewCloseIconSize"))
        close_rect = QRectF(
            rect.right() - pad[2] - close_size,
            rect.top() + pad[1],
            close_size,
            close_size,
        )
        self._close_rect = close_rect
        paint_box(
            painter,
            close_rect,
            bg=self.color("BgOverlay"),
            border=self.color("BorderLight"),
            border_width=float(self.token("ElPopupBorderWidth")[0]),
            radius=close_size / 2.0,
        )
        icon_rect = QRectF(0.0, 0.0, close_icon, close_icon)
        icon_rect.moveCenter(close_rect.center())
        ElIcons.paint(painter, icon_rect, "close", self.color("TextPrimary"))

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            self._owner.close_preview()
            event.accept()
            return
        super().mouseReleaseEvent(event)

    def keyPressEvent(self, event) -> None:  # noqa: N802
        if event.key() == Qt.Key.Key_Escape:
            self._owner.close_preview()
            event.accept()
            return
        super().keyPressEvent(event)

    def close_overlay(self) -> None:
        parent = self.parentWidget()
        if parent is not None:
            parent.removeEventFilter(self)
        self.hide()
        self.deleteLater()


class ElImage(ElWidget):
    """图片（对应 Element Plus ``el-image``）。

    支持本地路径 / ``QPixmap`` / ``QImage`` 加载、五种裁切方式、加载失败占位，
    以及点击后在当前窗口内显示半透明预览遮罩（不新建独立窗口）。
    """

    def __init__(
        self,
        source=None,
        *,
        fit: ElImageFit | str = "Fill",
        alt: str = "",
        preview: bool = True,
        lazy: bool = False,
        width: float | str | None = None,
        height: float | str | None = None,
        parent=None,
    ) -> None:
        """创建图片控件。

        :param source: 本地图片路径、``QPixmap`` 或 ``QImage``。
        :param fit: 裁切方式（``Fill`` / ``Contain`` / ``Cover`` / ``None`` / ``ScaleDown``）。
        :param alt: 替代文本（加载失败时显示）。
        :param preview: 是否允许点击打开预览。
        :param lazy: 懒加载标记（当前实现为直接加载，保留参数以对齐 API）。
        :param width: 固定宽度（数字或 ``"120px"``）。
        :param height: 固定高度（数字或 ``"120px"``）。
        :param parent: 父控件。
        """
        super().__init__(parent)
        self._source = None
        self._pixmap: QPixmap | None = None
        self._loaded = False
        self._fit = coerce_enum(fit, ElImageFit)
        self._alt = str(alt or "")
        self._preview = bool(preview)
        self._lazy = bool(lazy)
        self._explicit_width = _parse_metric(width)
        self._explicit_height = _parse_metric(height)
        self._preview_overlay: _ElImagePreview | None = None
        self.setSizePolicy(QSizePolicy.Policy.Fixed, QSizePolicy.Policy.Fixed)
        if self._explicit_width is not None and self._explicit_height is not None:
            self.setFixedSize(
                max(1, int(round(self._explicit_width))),
                max(1, int(round(self._explicit_height))),
            )
        elif self._explicit_width is not None:
            self.setFixedWidth(max(1, int(round(self._explicit_width))))
        elif self._explicit_height is not None:
            self.setFixedHeight(max(1, int(round(self._explicit_height))))
        if self._preview:
            self.setCursor(Qt.CursorShape.PointingHandCursor)
        self.set_source(source)

    # -- 数据 -------------------------------------------------------------
    @property
    def source(self):
        """当前图片源。"""
        return self._source

    @source.setter
    def source(self, value) -> None:
        self.set_source(value)

    def set_source(self, source) -> None:
        """设置图片源并重新加载。"""
        self._source = source
        self._reload_source()
        self._refresh()

    def _reload_source(self) -> None:
        self._pixmap = None
        self._loaded = False
        src = self._source
        if src is None:
            return
        pixmap: QPixmap | None = None
        if isinstance(src, QPixmap):
            if not src.isNull():
                pixmap = src
        elif isinstance(src, QImage):
            if not src.isNull():
                pixmap = QPixmap.fromImage(src)
        else:
            path = str(src)
            if path:
                candidate = QPixmap(path)
                if not candidate.isNull():
                    pixmap = candidate
        self._pixmap = pixmap
        self._loaded = True

    @property
    def fit(self) -> ElImageFit:
        return self._fit

    @fit.setter
    def fit(self, value) -> None:
        self._fit = coerce_enum(value, ElImageFit)
        self._refresh()

    @property
    def alt(self) -> str:
        return self._alt

    @alt.setter
    def alt(self, value: str) -> None:
        self._alt = str(value or "")
        self._refresh()

    @property
    def preview(self) -> bool:
        return self._preview

    @preview.setter
    def preview(self, value: bool) -> None:
        self._preview = bool(value)
        self.setCursor(
            Qt.CursorShape.PointingHandCursor if self._preview else Qt.CursorShape.ArrowCursor
        )
        self._refresh()

    @property
    def has_error(self) -> bool:
        """是否加载失败（已尝试加载但没有得到有效图片）。"""
        return self._loaded and self._source is not None and self._pixmap is None

    def _placeholder_text(self) -> str:
        if self.has_error:
            return self._alt or self.locale_text("el.image.error")
        return self._alt

    # -- 尺寸 -------------------------------------------------------------
    def sizeHint(self) -> QSize:  # noqa: N802
        pixmap = self._pixmap
        has_image = pixmap is not None and not pixmap.isNull()
        if self._explicit_width is not None and self._explicit_height is not None:
            return QSize(
                max(1, int(round(self._explicit_width))),
                max(1, int(round(self._explicit_height))),
            )
        if has_image:
            pw, ph = pixmap.width(), pixmap.height()
            if self._explicit_width is not None:
                w = max(1.0, self._explicit_width)
                h = ph * w / pw if pw > 0 else max(1.0, self._explicit_height or 1.0)
                return QSize(max(1, int(round(w))), max(1, int(round(h))))
            if self._explicit_height is not None:
                h = max(1.0, self._explicit_height)
                w = pw * h / ph if ph > 0 else max(1.0, self._explicit_width or 1.0)
                return QSize(max(1, int(round(w))), max(1, int(round(h))))
            return QSize(max(1, pw), max(1, ph))
        default = 100.0
        w = self._explicit_width if self._explicit_width is not None else default
        h = self._explicit_height if self._explicit_height is not None else default
        return QSize(max(1, int(round(w))), max(1, int(round(h))))

    # -- 预览 -------------------------------------------------------------
    @property
    def is_preview_open(self) -> bool:
        """当前是否打开了预览遮罩。"""
        overlay = self._preview_overlay
        if overlay is None:
            return False
        try:
            return overlay.isVisible()
        except RuntimeError:
            self._preview_overlay = None
            return False

    def open_preview(self) -> None:
        """在当前窗口内打开预览遮罩（无有效图片时忽略）。"""
        if self._pixmap is None or self._pixmap.isNull():
            return
        if self._preview_overlay is not None:
            self._preview_overlay.close_overlay()
            self._preview_overlay = None
        overlay = _ElImagePreview(self)
        overlay.setGeometry(self.window().rect())
        overlay.raise_()
        overlay.show()
        overlay.setFocus()
        self._preview_overlay = overlay

    def close_preview(self) -> None:
        """关闭预览遮罩。"""
        overlay = self._preview_overlay
        self._preview_overlay = None
        if overlay is not None:
            try:
                overlay.close_overlay()
            except RuntimeError:
                pass

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        if rect.width() <= 0 or rect.height() <= 0:
            return
        radius = float(self.token("ElImageRadius"))
        path = rounded_path(rect, radius)
        painter.fillPath(path, to_qcolor(self.color("FillLight")))
        pixmap = self._pixmap
        if pixmap is not None and not pixmap.isNull():
            painter.save()
            painter.setClipPath(path)
            self._draw_pixmap(painter, pixmap, rect)
            painter.restore()
            return
        icon_size = float(self.token("ElImagePlaceholderIconSize"))
        font = self.make_font("ElImageErrorFontSize", 400)
        text = self._placeholder_text()
        metrics = QFontMetricsF(font)
        text_h = metrics.height() if text else 0.0
        gap = float(self.token("ElSpacingXs")) if text else 0.0
        total_h = icon_size + gap + text_h
        top = rect.center().y() - total_h / 2.0
        icon_rect = QRectF(rect.center().x() - icon_size / 2.0, top, icon_size, icon_size)
        ElIcons.paint(painter, icon_rect, "picture", self.color("TextPlaceholder"))
        if text:
            side_pad = float(self.token("ElSpacingSm"))
            text_rect = QRectF(
                rect.left() + side_pad,
                top + icon_size + gap,
                max(0.0, rect.width() - side_pad * 2.0),
                text_h,
            )
            draw_text(
                painter,
                text_rect,
                text,
                font,
                self.color("TextPlaceholder"),
                align=Qt.AlignmentFlag.AlignHCenter | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )

    def _draw_pixmap(self, painter: QPainter, pixmap: QPixmap, rect: QRectF) -> None:
        pw, ph = pixmap.width(), pixmap.height()
        rw, rh = rect.width(), rect.height()
        if pw <= 0 or ph <= 0 or rw <= 0 or rh <= 0:
            return
        painter.setRenderHint(QPainter.RenderHint.SmoothPixmapTransform, True)
        fit = self._fit
        if fit == ElImageFit.FILL:
            painter.drawPixmap(rect, pixmap, QRectF(pixmap.rect()))
            return
        if fit == ElImageFit.CONTAIN:
            scale = min(rw / pw, rh / ph)
        elif fit == ElImageFit.COVER:
            scale = max(rw / pw, rh / ph)
        elif fit == ElImageFit.NONE:
            scale = 1.0
        else:
            scale = min(1.0, min(rw / pw, rh / ph))
        dw, dh = pw * scale, ph * scale
        target = QRectF(
            rect.center().x() - dw / 2.0,
            rect.center().y() - dh / 2.0,
            dw,
            dh,
        )
        painter.drawPixmap(target, pixmap, QRectF(pixmap.rect()))

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if (
            event.button() == Qt.MouseButton.LeftButton
            and self._preview
            and self.isEnabled()
            and self._pixmap is not None
            and not self._pixmap.isNull()
            and self.rect().contains(event.position().toPoint())
        ):
            self.open_preview()
            event.accept()
            return
        super().mouseReleaseEvent(event)


# ---------------------------------------------------------------------------
# ElCarousel
# ---------------------------------------------------------------------------


class ElCarouselItem:
    """走马灯条目：``content`` 可为文本或 ``QWidget``。"""

    def __init__(self, content: Any = "") -> None:
        """创建条目。

        :param content: 文本内容或作为页面显示的子控件。
        """
        self.widget: QWidget | None = content if isinstance(content, QWidget) else None
        self.text = "" if self.widget is not None else ("" if content is None else str(content))

    @property
    def content(self):
        """当前内容（控件或文本）。"""
        return self.widget if self.widget is not None else self.text

    def __repr__(self) -> str:  # pragma: no cover - 调试辅助
        return f"ElCarouselItem({self.content!r})"


class ElCarousel(ElWidget):
    """走马灯（对应 Element Plus ``el-carousel``）。

    支持控件 / 文本条目、左右箭头、底部指示器、悬停或点击切换、自动播放
    以及循环控制。
    """

    def __init__(
        self,
        height: float | str | None = "300px",
        initial_index: int = 0,
        trigger: str = "Click",
        autoplay: bool = True,
        interval: int = 3000,
        arrow: str = "Hover",
        indicator_position: str = "",
        type: str = "",
        loop: bool = True,
        parent=None,
    ) -> None:
        """创建走马灯。

        :param height: 固定高度（数字或 ``"300px"``）；``None`` 用 ``ElCarouselHeight``。
        :param initial_index: 初始显示下标。
        :param trigger: 指示器切换触发方式：``"Click"`` / ``"Hover"``。
        :param autoplay: 是否自动播放。
        :param interval: 自动播放间隔（毫秒）。
        :param arrow: 箭头显示策略：``"Hover"`` / ``"Always"`` / ``"Never"``。
        :param indicator_position: 指示器位置（支持 ``""`` 底部、``"top"`` 顶部）。
        :param type: 卡片类型标记（保留参数）。
        :param loop: 是否循环播放。
        :param parent: 父控件。
        """
        super().__init__(parent)
        self.changed = ElSignal()
        """当前项变化信号：``(index)``。"""
        self._trigger = _normalize_choice(trigger, {"click": "Click", "hover": "Hover"}, "Click")
        self._arrow = _normalize_choice(
            arrow, {"always": "Always", "hover": "Hover", "never": "Never"}, "Hover"
        )
        self._autoplay = bool(autoplay)
        self._interval = max(1, int(interval or 1))
        self._indicator_position = str(indicator_position or "")
        self._type = str(type or "")
        self._loop = bool(loop)
        self._items: list[ElCarouselItem] = []
        self._index = -1
        self._pending_initial_index = int(initial_index or 0)
        self._initial_applied = False
        self._hover_arrow: str | None = None
        self._prev_rect = QRectF()
        self._next_rect = QRectF()
        self._indicator_rects: list[QRectF] = []

        h = _parse_metric(height, float(self.token("ElCarouselHeight")))
        self._height_value = max(1.0, float(h if h is not None else self.token("ElCarouselHeight")))
        self.setFixedHeight(int(round(self._height_value)))
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Fixed)
        self.setMouseTracking(True)

        self._timer = QTimer(self)
        self._timer.setInterval(self._interval)
        self._timer.timeout.connect(self._on_timer_tick)

    # -- 数据与下标 -------------------------------------------------------
    @property
    def items(self) -> list[ElCarouselItem]:
        """当前轮播条目列表。"""
        return list(self._items)

    def add_item(self, content) -> ElCarouselItem:
        """添加条目（接受文本 / QWidget / ElCarouselItem）。"""
        if isinstance(content, ElCarouselItem):
            item = content
        else:
            item = ElCarouselItem(content)
        if item.widget is not None:
            item.widget.setParent(self)
            item.widget.show()
        self._items.append(item)
        if not self._initial_applied:
            count = len(self._items)
            idx = self._pending_initial_index
            idx = idx % count if self._loop else max(0, min(count - 1, idx))
            self._index = idx
        self._sync_children()
        self._sync_timer()
        self._refresh()
        return item

    def add(self, item) -> ElCarouselItem:
        """``add_item`` 的别名。"""
        return self.add_item(item)

    @property
    def index(self) -> int:
        """当前显示条目下标（无条目为 ``-1``）。"""
        return self._index

    @index.setter
    def index(self, value: int) -> None:
        self.set_index(value)

    def set_index(self, index: int, *, emit: bool = True) -> None:
        """切换到指定下标的条目（``loop`` 时越界取模，否则钳制）。"""
        count = len(self._items)
        if count == 0:
            return
        try:
            index = int(index)
        except (TypeError, ValueError):
            return
        self._initial_applied = True
        if self._loop:
            index %= count
        else:
            index = max(0, min(count - 1, index))
        if index == self._index:
            self._sync_children()
            return
        self._index = index
        self._sync_children()
        self._refresh()
        if emit:
            self.changed.emit(self._index)

    def prev(self) -> None:
        """切换到上一项。"""
        if not self._items:
            return
        self.set_index(self._index - 1)

    def next(self) -> None:
        """切换到下一项。"""
        if not self._items:
            return
        self.set_index(self._index + 1)

    def _sync_children(self) -> None:
        rect = self.rect()
        for idx, item in enumerate(self._items):
            if item.widget is not None:
                if item.widget.parentWidget() is not self:
                    item.widget.setParent(self)
                item.widget.setGeometry(rect)
                item.widget.setVisible(idx == self._index)

    def _on_timer_tick(self) -> None:
        count = len(self._items)
        if count <= 1:
            self._timer.stop()
            return
        if not self._loop and self._index >= count - 1:
            self._timer.stop()
            return
        self.set_index(self._index + 1)

    def _sync_timer(self) -> None:
        if self._autoplay and len(self._items) > 1 and self.isVisible():
            if not self._timer.isActive():
                self._timer.start()
        else:
            self._timer.stop()

    def showEvent(self, event) -> None:  # noqa: N802
        super().showEvent(event)
        self._initial_applied = True
        self._sync_children()
        self._sync_timer()

    def hideEvent(self, event) -> None:  # noqa: N802
        super().hideEvent(event)
        self._sync_timer()

    def resizeEvent(self, event) -> None:  # noqa: N802
        super().resizeEvent(event)
        self._sync_children()

    # -- 几何与绘制 -------------------------------------------------------
    def sizeHint(self) -> QSize:  # noqa: N802
        width = 0
        for item in self._items:
            if item.widget is not None:
                width = max(width, item.widget.sizeHint().width())
        if width <= 0:
            width = 360
        return QSize(width, int(round(self._height_value)))

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        return QSize(0, int(round(self._height_value)))

    def _indicator_rects_for(self, rect: QRectF) -> list[QRectF]:
        count = len(self._items)
        if count <= 1:
            return []
        size = float(self.token("ElCarouselIndicatorSize"))
        active_w = float(self.token("ElCarouselIndicatorActiveWidth"))
        gap = float(self.token("ElCarouselIndicatorGap")[0])
        margin = self.token("ElCarouselIndicatorMargin")
        active = self._index if 0 <= self._index < count else 0
        total_w = (count - 1) * size + active_w + (count - 1) * gap
        x = rect.center().x() - total_w / 2.0
        if self._indicator_position.strip().lower() == "top":
            y = rect.top() + float(margin[3])
        else:
            y = rect.bottom() - float(margin[3]) - size
        rects: list[QRectF] = []
        for idx in range(count):
            w = active_w if idx == active else size
            rects.append(QRectF(x, y, w, size))
            x += w + gap
        return rects

    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        if rect.width() <= 0 or rect.height() <= 0:
            return
        radius = float(self.token("ElCarouselRadius"))
        path = rounded_path(rect, radius)
        painter.save()
        painter.setClipPath(path)
        painter.fillPath(path, to_qcolor(self.color("FillLight")))

        # 当前文本条目
        if 0 <= self._index < len(self._items):
            item = self._items[self._index]
            if item.widget is None:
                font = self.make_font("ElFontSizeLarge", 400)
                pad = float(self.token("ElSpacingLg"))
                draw_text(
                    painter,
                    rect.adjusted(pad, pad, -pad, -pad),
                    item.text,
                    font,
                    self.color("TextRegular"),
                    align=Qt.AlignmentFlag.AlignCenter,
                    elide=True,
                )

        # 左右箭头
        show_arrows = len(self._items) > 1 and self._arrow != "Never" and (
            self._arrow == "Always" or self._hover
        )
        if show_arrows:
            size = float(self.token("ElCarouselArrowSize"))
            margin = self.token("ElCarouselArrowMargin")
            arrow_radius = float(self.token("ElCarouselArrowRadius"))
            icon_size = float(self.token("ElCarouselArrowIconSize"))
            cy = rect.center().y()
            self._prev_rect = QRectF(rect.left() + float(margin[0]), cy - size / 2.0, size, size)
            self._next_rect = QRectF(
                rect.right() - float(margin[2]) - size,
                cy - size / 2.0,
                size,
                size,
            )
            for arrow_rect, icon_name, key in (
                (self._prev_rect, "arrow-left", "prev"),
                (self._next_rect, "arrow-right", "next"),
            ):
                hovered = self._hover_arrow == key
                bg = self.color("TextPrimary") if hovered else self.color("Overlay")
                paint_box(painter, arrow_rect, bg=bg, radius=arrow_radius)
                icon_rect = QRectF(0.0, 0.0, icon_size, icon_size)
                icon_rect.moveCenter(arrow_rect.center())
                ElIcons.paint(painter, icon_rect, icon_name, self.color("White"))
        else:
            self._prev_rect = QRectF()
            self._next_rect = QRectF()

        # 指示器
        self._indicator_rects = self._indicator_rects_for(rect)
        indicator_radius = float(self.token("ElCarouselIndicatorRadius"))
        for idx, dot_rect in enumerate(self._indicator_rects):
            active = idx == self._index
            paint_box(
                painter,
                dot_rect,
                bg=self.color("Primary" if active else "BorderLight"),
                radius=indicator_radius,
            )
        painter.restore()

    # -- 交互 -------------------------------------------------------------
    def enterEvent(self, event) -> None:  # noqa: N802
        super().enterEvent(event)
        self.update()

    def leaveEvent(self, event) -> None:  # noqa: N802
        self._hover_arrow = None
        super().leaveEvent(event)
        self.update()

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        pos = event.position()
        prev_hover = self._hover_arrow
        if self._prev_rect.contains(pos):
            self._hover_arrow = "prev"
        elif self._next_rect.contains(pos):
            self._hover_arrow = "next"
        else:
            self._hover_arrow = None
        changed = self._hover_arrow != prev_hover
        if self._trigger == "Hover" and self._indicator_rects:
            target = -1
            for idx, dot_rect in enumerate(self._indicator_rects):
                if dot_rect.adjusted(-2.0, -2.0, 2.0, 2.0).contains(pos):
                    target = idx
                    break
            if target >= 0 and target != self._index:
                self.set_index(target)
                changed = True
        if changed:
            self.update()
        super().mouseMoveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton and self.isEnabled():
            pos = event.position()
            for idx, dot_rect in enumerate(self._indicator_rects):
                if dot_rect.contains(pos):
                    self.set_index(idx)
                    event.accept()
                    return
            if self._prev_rect.contains(pos):
                self.prev()
                event.accept()
                return
            if self._next_rect.contains(pos):
                self.next()
                event.accept()
                return
        super().mouseReleaseEvent(event)


# ---------------------------------------------------------------------------
# ElTree
# ---------------------------------------------------------------------------


class ElTreeNode:
    """树节点（对应 Element Plus ``el-tree-node`` 数据模型）。"""

    def __init__(
        self,
        label: str = "",
        key: Any = None,
        children: list["ElTreeNode"] | None = None,
        disabled: bool = False,
        expanded: bool = False,
        checked: bool = False,
        indeterminate: bool = False,
    ) -> None:
        """创建树节点。

        :param label: 节点文本。
        :param key: 节点唯一标识（来自数据字段 ``node_key``）。
        :param children: 子节点列表。
        :param disabled: 是否禁用复选框与交互。
        :param expanded: 是否展开。
        :param checked: 是否勾选。
        :param indeterminate: 是否半选。
        """
        self.label = str(label or "")
        self.key = key
        self.children: list[ElTreeNode] = list(children or [])
        self.disabled = bool(disabled)
        self.expanded = bool(expanded)
        self.checked = bool(checked)
        self.indeterminate = bool(indeterminate)
        self.parent: ElTreeNode | None = None
        for child in self.children:
            child.parent = self

    def __repr__(self) -> str:  # pragma: no cover - 调试辅助
        return f"ElTreeNode({self.label!r}, key={self.key!r}, children={len(self.children)})"


class ElTree(ElWidget):
    """树形控件（对应 Element Plus ``el-tree``）。

    自绘树行：支持展开 / 收起（含手风琴模式）、复选框严格 / 非严格勾选、
    半选状态、当前节点高亮、节点过滤、滚轮滚动。行点击、勾选变化与展开 / 收起
    均通过信号通知。
    """

    def __init__(
        self,
        data: Iterable | None = None,
        *,
        props: dict | None = None,
        node_key: str = "id",
        show_checkbox: bool = False,
        check_strictly: bool = True,
        default_expanded_keys: Iterable | None = None,
        default_checked_keys: Iterable | None = None,
        highlight_current: bool = True,
        expand_on_click_node: bool = True,
        accordion: bool = False,
        indent: float | None = None,
        filterable: bool = False,
        size=None,
        parent=None,
    ) -> None:
        """创建树。

        :param data: 嵌套 dict 列表，字段由 ``props`` 映射。
        :param props: 字段映射字典，键为 ``label`` / ``children`` / ``disabled``。
        :param node_key: 数据中作为节点 key 的字段名。
        :param show_checkbox: 是否显示复选框。
        :param check_strictly: 严格模式下父节点勾选联动全部子节点、子节点
            变化向上汇总；非严格模式下父勾选不联动子，仅子变化向上提示半选。
        :param default_expanded_keys: 默认展开的节点 key 列表。
        :param default_checked_keys: 默认勾选的节点 key 列表。
        :param highlight_current: 是否高亮当前节点行。
        :param expand_on_click_node: 点击节点标签时是否同时切换展开状态。
        :param accordion: 是否同级只允许展开一个节点。
        :param indent: 每级缩进像素；缺省取令牌 ``ElTreeIndent``。
        :param filterable: 是否启用过滤能力标记（可调用 :meth:`filter`）。
        :param size: 尺寸档位。
        :param parent: 父控件。
        """
        super().__init__(parent)
        self.node_click = ElSignal()
        """节点点击信号：``(node)``。"""
        self.node_expand = ElSignal()
        """节点展开信号：``(node)``。"""
        self.node_collapse = ElSignal()
        """节点收起信号：``(node)``。"""
        self.checked_changed = ElSignal()
        """勾选变化信号：``(keys)``，``keys`` 为当前全部已勾选节点 key 列表（不含半选）。"""
        self.current_changed = ElSignal()
        """当前节点变化信号：``(node)``。"""

        self._props = {"label": "label", "children": "children", "disabled": "disabled"}
        if props:
            for key, value in dict(props).items():
                if value is not None:
                    self._props[str(key)] = str(value)
        self._node_key = str(node_key or "id")
        self._show_checkbox = bool(show_checkbox)
        self._check_strictly = bool(check_strictly)
        self._default_expanded_keys = list(default_expanded_keys or [])
        self._default_checked_keys = list(default_checked_keys or [])
        self._highlight_current = bool(highlight_current)
        self._expand_on_click_node = bool(expand_on_click_node)
        self._accordion = bool(accordion)
        self._indent_override = None if indent is None else float(indent)
        self._filterable = bool(filterable)
        self._filter_text = ""
        self._roots: list[ElTreeNode] = []
        self._current_node: ElTreeNode | None = None
        self._hover_row = -1
        self._scroll = 0.0
        self._row_hits: list[tuple[int, ElTreeNode, dict]] = []

        self.setMouseTracking(True)
        self.setFocusPolicy(Qt.FocusPolicy.StrongFocus)
        self.setSizePolicy(QSizePolicy.Policy.Preferred, QSizePolicy.Policy.Preferred)
        if size is not None:
            self.el_size = size
        if data is not None:
            self.set_data(data)

    # -- 数据构建 ---------------------------------------------------------
    def _build_nodes(
        self,
        items: Iterable,
        parent: ElTreeNode | None = None,
        path: str = "",
    ) -> list[ElTreeNode]:
        label_key = self._props["label"]
        children_key = self._props["children"]
        disabled_key = self._props["disabled"]
        result: list[ElTreeNode] = []
        for idx, entry in enumerate(items or []):
            if isinstance(entry, ElTreeNode):
                node = entry
                node.parent = parent
                child_items = None
            elif isinstance(entry, dict):
                label = entry.get(label_key, entry.get("label", ""))
                disabled = bool(entry.get(disabled_key, entry.get("disabled", False)))
                key = None
                if self._node_key in entry:
                    key = entry.get(self._node_key)
                if key is None and "key" in entry:
                    key = entry.get("key")
                if key is None:
                    key = f"{path}/{idx}" if path else str(idx)
                node = ElTreeNode(label=label, key=key, disabled=disabled)
                child_items = entry.get(children_key)
                if child_items is None and children_key != "children":
                    child_items = entry.get("children")
            else:
                key = f"{path}/{idx}" if path else str(idx)
                node = ElTreeNode(label=str(entry), key=key)
                child_items = None
            node.parent = parent
            if child_items:
                node.children = self._build_nodes(
                    child_items,
                    parent=node,
                    path=str(node.key),
                )
            elif child_items is not None:
                node.children = []
            result.append(node)
        return result

    def _walk(self, nodes: Iterable[ElTreeNode] | None = None):
        for node in self._roots if nodes is None else nodes:
            yield node
            if node.children:
                yield from self._walk(node.children)

    def _apply_defaults(self) -> None:
        expanded_keys = set(self._default_expanded_keys)
        if expanded_keys:
            for node in self._walk():
                if node.key in expanded_keys and node.children:
                    node.expanded = True
        if self._default_checked_keys:
            self._apply_checked_keys(self._default_checked_keys)

    def set_data(self, data: Iterable | None) -> None:
        """重建节点树并重置当前节点与滚动位置。"""
        self._roots = self._build_nodes(list(data or []))
        self._current_node = None
        self._hover_row = -1
        self._scroll = 0.0
        self._apply_defaults()
        self._refresh()

    @property
    def data(self) -> list[ElTreeNode]:
        """根节点列表。"""
        return list(self._roots)

    @property
    def roots(self) -> list[ElTreeNode]:
        """根节点列表（``data`` 的别名）。"""
        return list(self._roots)

    @property
    def current_node(self) -> ElTreeNode | None:
        """当前点击选中的节点；无则为 ``None``。"""
        return self._current_node

    def set_current_node(self, node: ElTreeNode | None) -> None:
        """设置当前节点并重绘（不发出信号）。"""
        self._current_node = node
        self._refresh()

    def get_node(self, key) -> ElTreeNode | None:
        """按 key 查找节点；未找到返回 ``None``。"""
        for node in self._walk():
            if node.key == key:
                return node
        return None

    # -- 展开 / 收起 ------------------------------------------------------
    def _set_expanded(self, node: ElTreeNode, expanded: bool, *, emit: bool = True) -> None:
        if not node.children or node.expanded == expanded:
            return
        if expanded and self._accordion:
            siblings = node.parent.children if node.parent is not None else self._roots
            for sibling in siblings:
                if sibling is not node and sibling.expanded:
                    sibling.expanded = False
        node.expanded = expanded
        if emit:
            (self.node_expand if expanded else self.node_collapse).emit(node)
        self._refresh()

    def expand_node(self, key) -> None:
        """展开指定 key 的节点。"""
        node = self.get_node(key)
        if node is not None:
            self._set_expanded(node, True)

    def collapse_node(self, key) -> None:
        """收起指定 key 的节点。"""
        node = self.get_node(key)
        if node is not None:
            self._set_expanded(node, False)

    # -- 勾选 -------------------------------------------------------------
    def _set_subtree_checked(self, node: ElTreeNode, flag: bool) -> None:
        node.checked = flag
        node.indeterminate = False
        for child in node.children:
            self._set_subtree_checked(child, flag)

    def _recompute_all(self) -> None:
        def visit(node: ElTreeNode) -> None:
            for child in node.children:
                visit(child)
            if node.children:
                if self._check_strictly:
                    all_checked = all(child.checked for child in node.children)
                    any_checked = any(child.checked or child.indeterminate for child in node.children)
                    node.checked = all_checked
                    node.indeterminate = any_checked and not all_checked
                else:
                    node.indeterminate = (not node.checked) and any(
                        child.checked or child.indeterminate for child in node.children
                    )
            else:
                node.indeterminate = False

        for root in self._roots:
            visit(root)

    def _apply_checked_keys(self, keys: Iterable) -> None:
        key_set = set(keys or [])
        for node in self._walk():
            node.checked = False
            node.indeterminate = False
        for node in self._walk():
            if node.key in key_set:
                if self._check_strictly:
                    self._set_subtree_checked(node, True)
                else:
                    node.checked = True
        self._recompute_all()

    def set_checked_keys(self, keys: Iterable | None) -> None:
        """按 key 列表设置勾选状态（先清空全部再应用）。"""
        self._apply_checked_keys(keys or [])
        self._refresh()

    def get_checked_keys(self) -> list:
        """返回所有已勾选节点的 key 列表（半选节点不包含）。"""
        return [node.key for node in self._walk() if node.checked and not node.indeterminate]

    @property
    def checked_keys(self) -> list:
        """已勾选节点 key 列表（``get_checked_keys`` 的属性形式）。"""
        return self.get_checked_keys()

    def _toggle_check(self, node: ElTreeNode) -> None:
        if node.disabled:
            return
        new_checked = not node.checked
        if self._check_strictly:
            self._set_subtree_checked(node, new_checked)
        else:
            node.checked = new_checked
            node.indeterminate = False
        self._recompute_all()
        self._refresh()

    # -- 过滤 -------------------------------------------------------------
    def filter(self, text: str) -> None:
        """按节点 label 过滤显示（忽略大小写，空串清除过滤）。"""
        self._filter_text = str(text or "").strip()
        self._scroll = 0.0
        self._refresh()

    @property
    def filter_text(self) -> str:
        """当前过滤关键字。"""
        return self._filter_text

    def _node_matches(self, node: ElTreeNode) -> bool:
        if not self._filter_text:
            return True
        return self._filter_text.lower() in node.label.lower()

    def _branch_matches(self, node: ElTreeNode) -> bool:
        if self._node_matches(node):
            return True
        return any(self._branch_matches(child) for child in node.children)

    def _visible_rows(self) -> list[tuple[ElTreeNode, int]]:
        filtering = bool(self._filter_text)
        rows: list[tuple[ElTreeNode, int]] = []

        def walk(nodes: list[ElTreeNode], depth: int) -> None:
            for node in nodes:
                if filtering:
                    if not self._branch_matches(node):
                        continue
                    rows.append((node, depth))
                    if node.children and any(self._branch_matches(child) for child in node.children):
                        walk(node.children, depth + 1)
                else:
                    rows.append((node, depth))
                    if node.expanded and node.children:
                        walk(node.children, depth + 1)

        walk(self._roots, 0)
        return rows

    # -- 尺寸与令牌 -------------------------------------------------------
    def _tree_font(self):
        return self.make_font(f"ElTreeFontSize{self.size_variant}", 400)

    def _row_height(self) -> float:
        return float(self.token(f"ElTreeNodeHeight{self.size_variant}"))

    def _indent_px(self) -> float:
        if self._indent_override is not None:
            return self._indent_override
        return float(self.token("ElTreeIndent"))

    def _clamp_scroll(self, value: float) -> float:
        rows = self._visible_rows()
        total = len(rows) * self._row_height()
        view_h = max(0.0, float(self.height()))
        return max(0.0, min(max(0.0, total - view_h), float(value)))

    def sizeHint(self) -> QSize:  # noqa: N802
        rows = self._visible_rows()
        row_h = self._row_height()
        font = self._tree_font()
        metrics = QFontMetricsF(font)
        pad = self.token("ElTreeNodePadding")
        indent = self._indent_px()
        expander = float(self.token("ElTreeExpanderSize"))
        expander_gap = float(self.token("ElTreeExpanderGap")[0])
        cb = 0.0
        if self._show_checkbox:
            cb = float(self.token("ElTreeCheckboxSize")) + float(self.token("ElTreeCheckboxGap")[0])
        max_w = 0.0
        for node, depth in rows:
            width = (
                float(pad[0])
                + depth * indent
                + expander
                + expander_gap
                + cb
                + metrics.horizontalAdvance(node.label)
                + float(pad[2])
            )
            max_w = max(max_w, width)
        if max_w <= 0.0:
            max_w = float(self.token("ElTreeExpanderSize")) * 10.0
        height = max(1, len(rows)) * row_h if rows else row_h
        return QSize(max(1, int(round(max_w))), max(1, int(round(height))))

    def _row_geometry(self, row_index: int, depth: int) -> dict:
        row_h = self._row_height()
        pad = self.token("ElTreeNodePadding")
        indent = self._indent_px()
        expander = float(self.token("ElTreeExpanderSize"))
        expander_gap = float(self.token("ElTreeExpanderGap")[0])
        cb = float(self.token("ElTreeCheckboxSize"))
        cb_gap = float(self.token("ElTreeCheckboxGap")[0])
        row_top = row_index * row_h - self._scroll
        width = float(self.width())
        row_rect = QRectF(0.0, row_top, width, row_h)
        x = float(pad[0]) + depth * indent
        cy = row_top + row_h / 2.0
        expand_rect = QRectF(x, cy - expander / 2.0, expander, expander)
        x += expander + expander_gap
        if self._show_checkbox:
            check_rect = QRectF(x, cy - cb / 2.0, cb, cb)
            x += cb + cb_gap
        else:
            check_rect = QRectF()
        label_rect = QRectF(x, row_top, max(0.0, width - x - float(pad[2])), row_h)
        return {
            "row": row_rect,
            "expand": expand_rect,
            "check": check_rect,
            "label": label_rect,
        }

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        if rect.width() <= 0 or rect.height() <= 0:
            return
        radius = float(self.token("ElTreeRadius"))
        path = rounded_path(rect, radius)
        painter.save()
        painter.setClipPath(path)
        painter.fillPath(path, to_qcolor(self.color("BgBase")))

        rows = self._visible_rows()
        row_h = self._row_height()
        total_h = len(rows) * row_h
        view_h = rect.height()
        self._scroll = self._clamp_scroll(self._scroll)
        self._row_hits = []
        filtering = bool(self._filter_text)

        if not rows:
            draw_text(
                painter,
                rect,
                self.locale_text("el.common.empty"),
                self.make_font("ElTreeEmptyFontSize", 400),
                self.color("TextPlaceholder"),
                align=Qt.AlignmentFlag.AlignCenter,
                elide=True,
            )
        else:
            font = self._tree_font()
            node_radius = float(self.token("ElTreeNodeRadius"))
            first = max(0, int(self._scroll // row_h)) if row_h > 0 else 0
            last = (
                min(len(rows), int((self._scroll + view_h) // row_h) + 2)
                if row_h > 0
                else len(rows)
            )
            for ridx in range(first, last):
                node, depth = rows[ridx]
                geom = self._row_geometry(ridx, depth)
                row_rect = geom["row"]
                if row_rect.bottom() < rect.top() or row_rect.top() > rect.bottom():
                    continue
                self._row_hits.append((ridx, node, geom))
                is_current = self._highlight_current and node is self._current_node
                if is_current:
                    paint_box(
                        painter,
                        row_rect.adjusted(0.0, 0.0, -float(self.token("ElSpacingXs")), 0.0),
                        bg=self.color("PrimaryLight9"),
                        radius=node_radius,
                    )
                elif ridx == self._hover_row:
                    paint_box(
                        painter,
                        row_rect.adjusted(0.0, 0.0, -float(self.token("ElSpacingXs")), 0.0),
                        bg=self.color("FillLight"),
                        radius=node_radius,
                    )
                if node.children:
                    children_shown = filtering and any(
                        self._branch_matches(child) for child in node.children
                    )
                    expanded_visual = node.expanded or children_shown
                    icon = "caret-bottom" if expanded_visual else "caret-right"
                    icon_color = (
                        self.color("TextDisabled") if node.disabled else self.color("TextSecondary")
                    )
                    ElIcons.paint(painter, geom["expand"], icon, icon_color)
                if self._show_checkbox:
                    _draw_checkbox(
                        painter,
                        geom["check"],
                        node.checked and not node.indeterminate,
                        node.indeterminate,
                        node.disabled,
                        self,
                    )
                if node.disabled:
                    label_color = self.color("TextDisabled")
                elif is_current:
                    label_color = self.color("Primary")
                else:
                    label_color = self.color("TextRegular")
                draw_text(
                    painter,
                    geom["label"],
                    node.label,
                    font,
                    label_color,
                    align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                    elide=True,
                )
            if total_h > view_h + 0.5:
                _paint_scrollbar(self, painter, rect, self._scroll, total_h, view_h)
        painter.restore()

        border_w = float(self.token("ElTreeBorderWidth")[0])
        if border_w > 0:
            paint_box(
                painter,
                rect,
                bg=None,
                border=self.color("BorderLight"),
                border_width=border_w,
                radius=radius,
            )

    # -- 交互 -------------------------------------------------------------
    def _row_at(self, pos: QPointF) -> int:
        row_h = self._row_height()
        if row_h <= 0:
            return -1
        local = pos.y() + self._scroll
        if local < 0:
            return -1
        index = int(local // row_h)
        rows = self._visible_rows()
        if 0 <= index < len(rows):
            return index
        return -1

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        row = self._row_at(event.position())
        if row != self._hover_row:
            self._hover_row = row
            self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_row != -1:
            self._hover_row = -1
            self.update()
        super().leaveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton and self.isEnabled():
            pos = event.position()
            rows = self._visible_rows()
            ridx = self._row_at(pos)
            if 0 <= ridx < len(rows):
                node, depth = rows[ridx]
                geom = self._row_geometry(ridx, depth)
                expander_gap = float(self.token("ElTreeExpanderGap")[0])
                expand_hit = geom["expand"].adjusted(
                    -expander_gap / 2.0, -self._row_height() / 2.0, expander_gap / 2.0, self._row_height() / 2.0
                )
                if node.children and expand_hit.contains(pos):
                    self._set_expanded(node, not node.expanded)
                    event.accept()
                    return
                if self._show_checkbox and geom["check"].adjusted(-2.0, -2.0, 2.0, 2.0).contains(pos):
                    if not node.disabled:
                        self._toggle_check(node)
                        self.checked_changed.emit(self.get_checked_keys())
                    event.accept()
                    return
                changed = node is not self._current_node
                self._current_node = node
                self._refresh()
                self.node_click.emit(node)
                if changed:
                    self.current_changed.emit(node)
                if self._expand_on_click_node and node.children:
                    self._set_expanded(node, not node.expanded)
                event.accept()
                return
        super().mouseReleaseEvent(event)

    def wheelEvent(self, event) -> None:  # noqa: N802
        delta = -event.angleDelta().y() / 120.0 * self._row_height() * 3.0
        if delta:
            new_scroll = self._clamp_scroll(self._scroll + delta)
            if new_scroll != self._scroll:
                self._scroll = new_scroll
                self.update()
                event.accept()
                return
        super().wheelEvent(event)


class ElTreeV2(ElTree):
    """树形控件 V2 兼容入口（对应 Element Plus ``el-tree-v2``）。

    别名占位：当前直接复用 :class:`ElTree` 的展开、勾选、过滤与滚动绘制，
    暂未实现虚拟滚动与大数据量优化；大数据量场景请注意性能限制。
    """


class ElTableRow:
    """表格行状态描述（对应 WPF ``ElTableRow``）。

    ElQT 的 :class:`ElTable` 直接自绘行，本类用于向外部 / 自定义渲染暴露行级状态，
    字段语义与 WPF 版一致（``is_selected`` / ``is_header`` / ``is_even`` / ``offset_x`` /
    ``is_summary`` / ``is_current`` / ``row_class_name`` / ``depth`` / ``has_children`` /
    ``is_tree_expanded`` / ``is_expanded``）。
    """

    def __init__(
        self,
        index: int = 0,
        data=None,
        *,
        is_selected: bool = False,
        is_header: bool = False,
        is_even: bool = False,
        offset_x: float = 0.0,
        is_summary: bool = False,
        is_current: bool = False,
        row_class_name: str | None = None,
        depth: int = 0,
        has_children: bool = False,
        is_tree_expanded: bool = False,
        is_expanded: bool = False,
    ) -> None:
        self.index = int(index)
        self.data = data
        self.is_selected = bool(is_selected)
        self.is_header = bool(is_header)
        self.is_even = bool(is_even)
        self.offset_x = float(offset_x)
        self.is_summary = bool(is_summary)
        self.is_current = bool(is_current)
        self.row_class_name = row_class_name
        self.depth = int(depth)
        self.has_children = bool(has_children)
        self.is_tree_expanded = bool(is_tree_expanded)
        self.is_expanded = bool(is_expanded)

    def __repr__(self) -> str:  # pragma: no cover - 调试辅助
        return f"ElTableRow(index={self.index}, current={self.is_current}, selected={self.is_selected})"
