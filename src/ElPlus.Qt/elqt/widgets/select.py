"""下拉选择（ElSelect / ElSelectOption）与自动补全（ElAutoComplete）。"""

from __future__ import annotations

from dataclasses import dataclass
from typing import Any, Callable, Iterable

from PySide6.QtCore import QEvent, QPointF, QRectF, QSize, Qt, QTimer
from PySide6.QtGui import QFontMetricsF, QPainter, QPalette
from PySide6.QtWidgets import QLineEdit, QSizePolicy

from .._signal import ElSignal
from ..enums import ElOverlayPlacement, coerce_enum
from ..icons import ElIcons
from ..overlay import ElOverlay
from ..painting import draw_text, paint_box, to_qcolor
from ..theme import ElTheme
from ..widget_base import ElWidget
from .input import ElInput


@dataclass
class ElSelectOption:
    """下拉选项（对应 WPF ``ElSelectOption``）。"""

    label: str
    value: Any = None
    disabled: bool = False
    group: str | None = None

    def __post_init__(self) -> None:
        self.label = str(self.label)
        if self.value is None:
            self.value = self.label
        self.disabled = bool(self.disabled)
        if self.group is not None:
            self.group = str(self.group)


def _coerce_option(item, **kwargs) -> ElSelectOption:
    if isinstance(item, ElSelectOption):
        if kwargs:
            if "disabled" in kwargs and kwargs["disabled"]:
                item.disabled = True
            if "group" in kwargs and kwargs["group"] is not None and item.group is None:
                item.group = str(kwargs["group"])
        return item
    if isinstance(item, dict):
        return ElSelectOption(
            item.get("label", item.get("value", "")),
            item.get("value", None),
            bool(item.get("disabled", False)),
            item.get("group"),
        )
    if isinstance(item, (tuple, list)) and len(item) >= 2:
        return ElSelectOption(
            item[0],
            item[1],
            bool(item[2]) if len(item) > 2 else False,
            item[3] if len(item) > 3 else None,
        )
    return ElSelectOption(str(item), item)


class _DropdownBase(ElOverlay):
    """下拉浮层公共基类：锚点宽度、滚动、行点击与键盘导航。"""

    def __init__(self, owner: "ElSelect", *, placement, offset_token: str, padding_token: str, radius_token: str, max_height_token: str) -> None:
        super().__init__(placement=placement, offset=float(ElTheme.token(offset_token)), show_arrow=False)
        self._owner = owner
        self._padding_token = padding_token
        self._radius_token = radius_token
        self._max_height_token = max_height_token
        self._scroll = 0.0
        self._hover_row = -1
        self._rows: list[tuple[str, Any, QRectF]] = []
        self._content_seen = QRectF()

    def _desired_width(self) -> float | None:
        return float(self._owner.width())

    @property
    def hover_row(self) -> int:
        return self._hover_row

    # -- 内容构建 ---------------------------------------------------------
    def _rows_data(self) -> list[tuple[str, Any]]:
        raise NotImplementedError

    def _row_height(self, kind: str) -> float:
        return 0.0

    def _max_height(self) -> float:
        return float(ElTheme.token(self._max_height_token))

    def _total_height(self, rows: list[tuple[str, Any]]) -> float:
        return sum(self._row_height(kind) for kind, _ in rows)

    def body_size_hint(self) -> QSize:
        rows = self._rows_data()
        total = self._total_height(rows)
        max_content = max(1.0, self._max_height() - self._content_padding()[1] - self._content_padding()[3])
        height = min(total, max_content)
        if not rows:
            height = self._empty_height()
        return QSize(0, max(1, int(round(height))))

    def _empty_height(self) -> float:
        return 60.0

    def _ensure_visible(self, index: int) -> None:
        rows = self._rows_data()
        if index < 0 or index >= len(rows):
            return
        tops = self._row_tops(rows)
        row_top = tops[index]
        row_bottom = row_top + self._row_height(rows[index][0])
        view_h = self._view_height(rows)
        if row_top < self._scroll:
            self._scroll = row_top
        elif row_bottom > self._scroll + view_h:
            self._scroll = row_bottom - view_h
        self._clamp_scroll(rows)

    def _clamp_scroll(self, rows: list[tuple[str, Any]]) -> None:
        total = self._total_height(rows)
        view_h = self._view_height(rows)
        self._scroll = max(0.0, min(max(0.0, total - view_h), self._scroll))

    def _view_height(self, rows: list[tuple[str, Any]]) -> float:
        max_content = max(1.0, self._max_height() - self._content_padding()[1] - self._content_padding()[3])
        return min(self._total_height(rows), max_content)

    def _row_tops(self, rows: list[tuple[str, Any]]) -> list[float]:
        tops = []
        y = 0.0
        for kind, _ in rows:
            tops.append(y)
            y += self._row_height(kind)
        return tops

    # -- 交互 -------------------------------------------------------------
    def _row_at(self, pos: QPointF) -> int:
        if not self._content_seen.contains(pos):
            return -1
        local_y = pos.y() - self._content_seen.top() + self._scroll
        rows = self._rows_data()
        tops = self._row_tops(rows)
        for index, top in enumerate(tops):
            if top <= local_y < top + self._row_height(rows[index][0]):
                return index if rows[index][0] == "option" else -1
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

    def wheelEvent(self, event) -> None:  # noqa: N802
        rows = self._rows_data()
        delta = -event.angleDelta().y() / 120.0 * self._row_step(rows)
        if delta:
            self._scroll += delta
            self._clamp_scroll(rows)
            self.update()
            event.accept()
            return
        super().wheelEvent(event)

    def _row_step(self, rows) -> float:
        return 34.0

    def _move_hover(self, delta: int) -> None:
        rows = self._rows_data()
        option_indices = [i for i, (kind, _) in enumerate(rows) if kind == "option"]
        if not option_indices:
            return
        if self._hover_row in option_indices:
            pos = option_indices.index(self._hover_row)
        else:
            pos = -1 if delta > 0 else len(option_indices)
        for _ in range(len(option_indices)):
            pos = (pos + delta) % len(option_indices)
            candidate = option_indices[pos]
            option = rows[candidate][1]
            if not getattr(option, "disabled", False):
                self._hover_row = candidate
                self._ensure_visible(candidate)
                self.update()
                return


class _SelectDropdown(_DropdownBase):
    """ElSelect 的下拉面板。"""

    def __init__(self, owner: "ElSelect") -> None:
        super().__init__(
            owner,
            placement=ElOverlayPlacement.BOTTOM_START,
            offset_token="ElSelectDropdownOffset",
            padding_token="ElSelectDropdownPadding",
            radius_token="ElSelectRadius",
            max_height_token="ElSelectDropdownMaxHeight",
        )

    def _rows_data(self) -> list[tuple[str, Any]]:
        return self._owner._visible_rows()

    def _row_height(self, kind: str) -> float:
        if kind == "group":
            return float(ElTheme.token("ElSelectOptionGroupHeight"))
        return float(ElTheme.token("ElSelectOptionHeight"))

    def _row_step(self, rows) -> float:
        return float(ElTheme.token("ElSelectOptionHeight"))

    def _empty_height(self) -> float:
        return float(ElTheme.token("ElSelectOptionHeight"))

    def _empty_text(self) -> str:
        owner = self._owner
        if not owner.options:
            return owner.empty_text
        return owner.no_match_text

    def _font(self, row_kind: str = "option", *, selected: bool = False):
        if row_kind == "group":
            weight = int(ElTheme.token("ElSelectOptionGroupFontWeight"))
            return self._owner.make_font("ElSelectOptionGroupFontSize", weight)
        weight = 600 if selected else 400
        return self._owner.make_font("ElSelectOptionFontSize", weight)

    def _update_hover_to_selected(self) -> None:
        rows = self._rows_data()
        for index, (kind, option) in enumerate(rows):
            if kind == "option" and self._owner._is_selected(option):
                self._hover_row = index
                self._scroll = 0.0
                self._ensure_visible(index)
                return
        self._hover_row = -1
        self._scroll = 0.0

    def paint_body(self, painter: QPainter, content: QRectF) -> None:
        self._content_seen = QRectF(content)
        rows = self._rows_data()
        option_font = self._font("option")
        metrics = QFontMetricsF(option_font)
        if not rows:
            draw_text(
                painter,
                content,
                self._empty_text(),
                self._owner.make_font("ElSelectEmptyFontSize", 400),
                self._owner.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignCenter,
            )
            return
        self._clamp_scroll(rows)
        view_h = self._view_height(rows)
        painter.save()
        painter.setClipRect(content.adjusted(0.0, 0.0, 0.0, 0.0))
        tops = self._row_tops(rows)
        pad = self._owner.token("ElSelectOptionPadding")
        radius = float(ElTheme.token("ElSelectOptionRadius"))
        for index, (kind, option) in enumerate(rows):
            top = content.top() + tops[index] - self._scroll
            row_h = self._row_height(kind)
            if top + row_h < content.top() or top > content.bottom():
                continue
            rect = QRectF(content.left(), top, content.width(), row_h)
            if kind == "group":
                draw_text(
                    painter,
                    QRectF(rect.left() + pad[0], rect.top(), max(0.0, rect.width() - pad[0] - pad[2]), rect.height()),
                    option,
                    self._font("group"),
                    self._owner.color("TextSecondary"),
                    align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                    elide=True,
                )
                continue
            selected = self._owner._is_selected(option)
            disabled = bool(option.disabled)
            hovered = index == self._hover_row and not disabled
            if hovered:
                paint_box(
                    painter,
                    rect.adjusted(0.0, 1.0, 0.0, -1.0),
                    bg=self._owner.color("FillLight"),
                    border=self._owner.color("FillLight"),
                    border_width=0.0,
                    radius=radius,
                )
            color = self._owner.color(
                "TextDisabled" if disabled else ("Primary" if selected else "TextRegular")
            )
            row_font = self._font("option", selected=selected)
            icon_size = float(ElTheme.token("ElSelectIconSize")) * 0.75
            text_right = rect.right() - pad[2]
            if selected:
                icon_rect = QRectF(
                    text_right - icon_size,
                    rect.center().y() - icon_size / 2.0,
                    icon_size,
                    icon_size,
                )
                ElIcons.paint(painter, icon_rect, "check", self._owner.color("Primary"))
                text_right = icon_rect.left() - pad[0]
            draw_text(
                painter,
                QRectF(rect.left() + pad[0], rect.top(), max(0.0, text_right - rect.left() - pad[0]), rect.height()),
                option.label,
                row_font,
                color,
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
        # 滚动条指示
        total = self._total_height(rows)
        if total > view_h + 0.5:
            bar_h = max(20.0, view_h * view_h / total)
            bar_y = content.top() + (view_h - bar_h) * (self._scroll / max(1.0, total - view_h))
            bar = QRectF(content.right() - 4.0, bar_y, 3.0, bar_h)
            painter.setPen(Qt.PenStyle.NoPen)
            painter.setBrush(to_qcolor(self._owner.color("TextDisabled")))
            painter.drawRoundedRect(bar, 1.5, 1.5)
        painter.restore()

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            row = self._row_at(event.position())
            if row >= 0:
                kind, option = self._rows_data()[row]
                if kind == "option" and not option.disabled:
                    self._owner._select_option(option)
                    event.accept()
                    return
        super().mouseReleaseEvent(event)

    def keyPressEvent(self, event) -> None:  # noqa: N802
        key = event.key()
        if key == Qt.Key.Key_Down:
            self._move_hover(1)
            event.accept()
            return
        if key == Qt.Key.Key_Up:
            self._move_hover(-1)
            event.accept()
            return
        if key in (Qt.Key.Key_Return, Qt.Key.Key_Enter):
            rows = self._rows_data()
            if 0 <= self._hover_row < len(rows):
                kind, option = rows[self._hover_row]
                if kind == "option" and not option.disabled:
                    self._owner._select_option(option)
            event.accept()
            return
        if key == Qt.Key.Key_Escape:
            self.close_overlay()
            event.accept()
            return
        if self._owner.filterable and event.text():
            text = event.text()
            if text.isprintable() and not (event.modifiers() & (Qt.KeyboardModifier.ControlModifier | Qt.KeyboardModifier.AltModifier)):
                self._owner._append_filter_text(text)
                event.accept()
                return
        if key == Qt.Key.Key_Backspace and self._owner.filterable:
            self._owner._backspace_filter()
            event.accept()
            return
        super().keyPressEvent(event)


class ElSelect(ElWidget):
    """下拉选择器（对应 ``ElSelect`` / WPF ``ElSelect``）。

    支持单选 / 多选、清除、可过滤、禁用、最大选中数、折叠标签与空数据文案。
    """

    changed = ElSignal()
    cleared = ElSignal()
    visible_changed = ElSignal()

    def __init__(
        self,
        value=None,
        *,
        options: Iterable | None = None,
        placeholder: str | None = None,
        clearable: bool = False,
        multiple: bool = False,
        filterable: bool = False,
        disabled: bool = False,
        multiple_limit: int = 0,
        collapse_tags: bool = False,
        max_collapse_tags: int = 1,
        loading: bool = False,
        empty_text: str | None = None,
        no_match_text: str | None = None,
        filter_method: Callable[[str, ElSelectOption], bool] | None = None,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._options: list[ElSelectOption] = []
        self._multiple = bool(multiple)
        self._value = [] if self._multiple else None
        self._placeholder = placeholder
        self._clearable = bool(clearable)
        self._filterable = bool(filterable)
        self._disabled_flag = bool(disabled)
        self._multiple_limit = max(0, int(multiple_limit or 0))
        self._collapse_tags = bool(collapse_tags)
        self._max_collapse_tags = max(1, int(max_collapse_tags or 1))
        self._loading = bool(loading)
        self._empty_text = empty_text
        self._no_match_text = no_match_text
        self._filter_method = filter_method
        self._filter_text = ""
        self._visible_flag = False
        self._focused = False
        self._hover_clear = False
        self._hover_arrow = False
        self._syncing = False
        self._line: QLineEdit | None = None
        self._dropdown: _SelectDropdown | None = None
        self._hit: dict[str, QRectF] = {}
        self._tag_close_rects: list[tuple[QRectF, Any]] = []
        self.setFocusPolicy(Qt.FocusPolicy.StrongFocus)
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Fixed)
        if self._filterable:
            line = QLineEdit(self)
            line.setFrame(False)
            line.installEventFilter(self)
            line.textEdited.connect(self._on_filter_edited)
            self._line = line
        self.setEnabled(not self._disabled_flag)
        if options:
            self.set_options(options)
        if value is not None:
            self.value = value
        self._sync_line()

    # -- 选项 -------------------------------------------------------------
    @property
    def options(self) -> list[ElSelectOption]:
        return list(self._options)

    @options.setter
    def options(self, items) -> None:
        self.set_options(items)

    def set_options(self, items: Iterable) -> None:
        self._options = [_coerce_option(item) for item in (items or [])]
        if self._multiple:
            if not isinstance(self._value, list):
                self._value = []
        self._refresh_dropdown()
        self._refresh()

    def add_option(self, label: str, value=None, *, disabled: bool = False, group: str | None = None) -> ElSelectOption:
        option = ElSelectOption(label, value, disabled, group)
        self._options.append(option)
        self._refresh_dropdown()
        self._refresh()
        return option

    def clear_options(self) -> None:
        self._options = []
        self._refresh_dropdown()
        self._refresh()

    # -- 值 ---------------------------------------------------------------
    @property
    def value(self):
        if self._multiple:
            return list(self._value)
        return self._value

    @value.setter
    def value(self, val) -> None:
        self.set_value(val, emit=False)

    def set_value(self, val, *, emit: bool = True) -> None:
        if self._multiple:
            if val is None:
                new = []
            elif isinstance(val, (list, tuple, set)):
                new = list(val)
            else:
                new = [val]
            if self._multiple_limit and len(new) > self._multiple_limit:
                new = new[: self._multiple_limit]
            changed = new != self._value
            self._value = new
        else:
            if isinstance(val, (list, tuple, set)):
                val = list(val)[0] if val else None
            changed = val != self._value
            self._value = val
        self._sync_line()
        if changed:
            self._refresh_dropdown()
            self._refresh()
            if emit:
                self.changed.emit(self.value)

    def _is_selected(self, option: ElSelectOption) -> bool:
        if self._multiple:
            return option.value in self._value
        return self._value is not None and option.value == self._value

    @property
    def selected_options(self) -> list[ElSelectOption]:
        if self._multiple:
            result = []
            for value in self._value:
                found = next((o for o in self._options if o.value == value), None)
                if found is not None:
                    result.append(found)
            return result
        if self._value is None:
            return []
        found = next((o for o in self._options if o.value == self._value), None)
        return [found] if found is not None else []

    @property
    def display_text(self) -> str:
        return ", ".join(o.label for o in self.selected_options)

    @property
    def has_selection(self) -> bool:
        if self._multiple:
            return bool(self._value)
        return self._value is not None

    def clear(self) -> None:
        if not self.has_selection:
            return
        if self._multiple:
            self._value = []
        else:
            self._value = None
        self._filter_text = ""
        self._sync_line()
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
            if self._line is not None:
                self._sync_line()
        self._refresh_dropdown()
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
        if flag and self._line is None:
            line = QLineEdit(self)
            line.setFrame(False)
            line.installEventFilter(self)
            line.textEdited.connect(self._on_filter_edited)
            self._line = line
            self._sync_line_style()
        elif not flag and self._line is not None:
            self._line.hide()
            self._line.deleteLater()
            self._line = None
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
        if self._line is not None:
            self._line.setPlaceholderText(self.placeholder)
        self._refresh()

    @property
    def disabled(self) -> bool:
        return not self.isEnabled()

    @disabled.setter
    def disabled(self, flag: bool) -> None:
        self.setEnabled(not bool(flag))
        if self.isEnabled() is False:
            self.close_dropdown()

    @property
    def loading(self) -> bool:
        return self._loading

    @loading.setter
    def loading(self, flag: bool) -> None:
        self._loading = bool(flag)
        self._refresh()

    @property
    def multiple_limit(self) -> int:
        return self._multiple_limit

    @multiple_limit.setter
    def multiple_limit(self, limit: int) -> None:
        self._multiple_limit = max(0, int(limit or 0))

    @property
    def filter_method(self):
        return self._filter_method

    @filter_method.setter
    def filter_method(self, fn) -> None:
        self._filter_method = fn
        self._refresh_dropdown()

    @property
    def empty_text(self) -> str:
        return self._empty_text if self._empty_text is not None else self.locale().text("el.common.noData", "无数据")

    @empty_text.setter
    def empty_text(self, value: str | None) -> None:
        self._empty_text = value
        self._refresh_dropdown()

    @property
    def no_match_text(self) -> str:
        return self._no_match_text if self._no_match_text is not None else self.locale().text("el.common.noMatch", "无匹配数据")

    @no_match_text.setter
    def no_match_text(self, value: str | None) -> None:
        self._no_match_text = value
        self._refresh_dropdown()

    @property
    def is_dropdown_open(self) -> bool:
        return self._dropdown is not None and self._dropdown.is_open

    # -- 下拉面板 ---------------------------------------------------------
    def _visible_rows(self) -> list[tuple[str, Any]]:
        options = self._options
        query = self._filter_text.strip().lower()
        if query:
            if callable(self._filter_method):
                options = [o for o in options if self._filter_method(query, o)]
            else:
                options = [o for o in options if query in o.label.lower()]
        rows: list[tuple[str, Any]] = []
        current_group = None
        for option in options:
            if option.group and option.group != current_group:
                current_group = option.group
                rows.append(("group", current_group))
            rows.append(("option", option))
        return rows

    def _ensure_dropdown(self) -> _SelectDropdown:
        if self._dropdown is None:
            dropdown = _SelectDropdown(self)
            dropdown.closed.connect(self._on_dropdown_closed)
            self._dropdown = dropdown
        return self._dropdown

    def open_dropdown(self) -> None:
        if not self.isEnabled() or self.is_dropdown_open:
            return
        dropdown = self._ensure_dropdown()
        self._filter_text = ""
        if self._line is not None:
            self._syncing = True
            try:
                self._line.setText("")
            finally:
                self._syncing = False
        dropdown._hover_row = -1
        dropdown._scroll = 0.0
        dropdown.show_at(self)
        self._visible_flag = True
        dropdown._update_hover_to_selected()
        dropdown.update()
        self.visible_changed.emit(True)
        self._refresh()

    def close_dropdown(self) -> None:
        if self._dropdown is not None and self._dropdown.is_open:
            self._dropdown.close_overlay()
        else:
            self._on_dropdown_closed()

    def _on_dropdown_closed(self) -> None:
        was_open = self._visible_flag
        self._visible_flag = False
        self._filter_text = ""
        if self._line is not None:
            self._sync_line()
        if was_open:
            self.visible_changed.emit(False)
        self._refresh()

    def toggle_dropdown(self) -> None:
        if self.is_dropdown_open:
            self.close_dropdown()
        else:
            self.open_dropdown()

    def _refresh_dropdown(self) -> None:
        if self._dropdown is not None and self._dropdown.is_open:
            self._dropdown.updateGeometry()
            self._dropdown._reposition()
            self._dropdown.update()

    def _select_option(self, option: ElSelectOption) -> None:
        if self._multiple:
            if option.value in self._value:
                self._value = [v for v in self._value if v != option.value]
            else:
                if self._multiple_limit and len(self._value) >= self._multiple_limit:
                    return
                self._value = list(self._value) + [option.value]
            self._refresh()
            if self._dropdown is not None and self._dropdown.is_open:
                self._dropdown._reposition()
                self._dropdown.update()
            self.changed.emit(self.value)
            return
        self._value = option.value
        self._filter_text = ""
        self._sync_line()
        self._refresh()
        self.close_dropdown()
        self.changed.emit(self.value)

    def _remove_value(self, value) -> None:
        if not self._multiple:
            return
        new = [v for v in self._value if v != value]
        if new == self._value:
            return
        self._value = new
        self._refresh_dropdown()
        self._refresh()
        self.changed.emit(self.value)

    # -- 过滤输入 ---------------------------------------------------------
    def _append_filter_text(self, text: str) -> None:
        self._filter_text += text
        if self._line is not None:
            self._syncing = True
            try:
                self._line.setText(self._filter_text)
            finally:
                self._syncing = False
        self._refresh_dropdown()
        self._dropdown_reset_hover()

    def _backspace_filter(self) -> None:
        self._filter_text = self._filter_text[:-1]
        if self._line is not None:
            self._syncing = True
            try:
                self._line.setText(self._filter_text)
            finally:
                self._syncing = False
        self._refresh_dropdown()
        self._dropdown_reset_hover()

    def _dropdown_reset_hover(self) -> None:
        if self._dropdown is not None:
            self._dropdown._hover_row = -1
            self._dropdown._scroll = 0.0
            self._dropdown.update()

    def _on_filter_edited(self, text: str) -> None:
        if self._syncing:
            return
        if not self.is_dropdown_open:
            self.open_dropdown()
        self._filter_text = text
        self._refresh_dropdown()
        self._dropdown_reset_hover()

    def _sync_line(self) -> None:
        if self._line is None:
            return
        self._syncing = True
        try:
            if self._multiple:
                self._line.setText("")
            else:
                self._line.setText(self.display_text if not self.is_dropdown_open else "")
        finally:
            self._syncing = False

    def _sync_line_style(self) -> None:
        if self._line is None:
            return
        font = self.make_font(f"ElSelectFontSize{self.size_variant}", 400)
        self._line.setFont(font)
        fg = self.color("TextDisabled" if not self.isEnabled() else "TextRegular").to_hex()
        palette = self._line.palette()
        palette.setColor(QPalette.ColorRole.PlaceholderText, to_qcolor(self.color("TextPlaceholder")))
        self._line.setPalette(palette)
        self._line.setStyleSheet(
            f"background: transparent; border: none; padding: 0px; margin: 0px; color: {fg};"
        )
        self._line.setPlaceholderText(self.placeholder)
        self._line.setEnabled(self.isEnabled())
        self._update_line_geometry()

    # -- 度量与布局 -------------------------------------------------------
    def _height(self) -> float:
        return float(self.token(f"ElSelectHeight{self.size_variant}"))

    def _font(self):
        return self.make_font(f"ElSelectFontSize{self.size_variant}", 400)

    def _padding(self):
        return self.token(f"ElSelectPadding{self.size_variant}")

    def _metrics(self) -> dict:
        font = self._font()
        metrics = QFontMetricsF(font)
        pad = self._padding()
        icon_size = float(self.token("ElSelectIconSize"))
        icon_gap = float(self.token("ElSelectIconGap")[0])
        clear_size = float(self.token("ElSelectClearBoxSize"))
        has_value = self.has_selection
        show_clear = bool(self._clearable and has_value and not self.disabled)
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

    def _content_left(self, info: dict) -> float:
        return info["pad"][0]

    def _content_right(self, info: dict) -> float:
        return self.width() - info["pad"][2] - info["suffix_w"]

    def _update_line_geometry(self) -> None:
        if self._line is None:
            return
        info = self._metrics()
        left = info["pad"][0]
        if self._multiple and self._value:
            # 估算标签占用后的剩余输入区域
            left = min(left + max(40.0, len(self._value) * 52.0), self.width() * 0.55)
        right = self.width() - info["pad"][2] - info["suffix_w"] - 4.0
        metrics = info["metrics"]
        line_h = max(1, int(round(metrics.height())))
        top = int(round((self.height() - line_h) / 2.0))
        self._line.setGeometry(int(round(left)), top, max(10, int(round(right - left))), line_h)

    def _refresh(self) -> None:
        self._sync_line_style()
        super()._refresh()

    def resizeEvent(self, event) -> None:  # noqa: N802
        super().resizeEvent(event)
        self._update_line_geometry()

    def changeEvent(self, event) -> None:  # noqa: N802
        super().changeEvent(event)
        if event.type() == QEvent.Type.EnabledChange and hasattr(self, "_line"):
            if not self.isEnabled():
                self.close_dropdown()
            self._refresh()

    def eventFilter(self, obj, event) -> bool:  # noqa: N802
        if obj is self._line:
            if event.type() == QEvent.Type.FocusIn:
                self._focused = True
                self.update()
                if not self.is_dropdown_open:
                    self.open_dropdown()
            elif event.type() == QEvent.Type.FocusOut:
                self._focused = False
                self.update()
            elif event.type() == QEvent.Type.MouseButtonRelease and event.button() == Qt.MouseButton.LeftButton:
                if not self.is_dropdown_open:
                    self.open_dropdown()
        return super().eventFilter(obj, event)

    # -- 绘制 -------------------------------------------------------------
    def _border_color(self):
        if not self.isEnabled():
            return self.color("DisabledBorder")
        if getattr(self, "_elqt_invalid", False):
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

    def paint_content(self, painter: QPainter) -> None:
        info = self._metrics()
        rect = QRectF(self.rect())
        radius = float(self.token("ElSelectRadius"))
        border_width = float(self.token("ElSelectBorderWidth")[0])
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
        font = info["font"]
        metrics = info["metrics"]
        text_color = self.color("TextDisabled" if not self.isEnabled() else "TextRegular")
        left = self._content_left(info)
        right = self._content_right(info)
        if self._multiple:
            if self._line is None or not self.is_dropdown_open:
                self._paint_tags(painter, QRectF(left, 0.0, max(0.0, right - left), self.height()), info)
            elif self._line is not None and not self._value:
                pass
        else:
            if self._line is None or not self.is_dropdown_open:
                label = self.display_text
                if label:
                    draw_text(
                        painter,
                        QRectF(left, 0.0, max(0.0, right - left), self.height()),
                        label,
                        font,
                        text_color,
                        align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                        elide=True,
                    )
                else:
                    draw_text(
                        painter,
                        QRectF(left, 0.0, max(0.0, right - left), self.height()),
                        self.placeholder,
                        font,
                        self.color("TextPlaceholder"),
                        align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                        elide=True,
                    )
        # 清除按钮
        if "clear" in self._hit:
            clear_rect = self._hit["clear"]
            color = self.color("TextSecondary" if self._hover_clear else "TextPlaceholder")
            ElIcons.paint(painter, clear_rect.adjusted(3, 3, -3, -3), "circle-close-filled", color)
        # 箭头（展开时旋转 180°）
        arrow_rect = self._hit["arrow"]
        if self._loading:
            ElIcons.paint(painter, arrow_rect, "loading", self.color("TextPlaceholder"))
        else:
            painter.save()
            painter.translate(arrow_rect.center())
            if self.is_dropdown_open:
                painter.rotate(180.0)
            local = QRectF(-arrow_rect.width() / 2.0, -arrow_rect.height() / 2.0, arrow_rect.width(), arrow_rect.height())
            ElIcons.paint(painter, local, "arrow-down", self.color("TextSecondary" if not self.isEnabled() else "TextPlaceholder"))
            painter.restore()

    def _paint_tags(self, painter: QPainter, area: QRectF, info: dict) -> None:
        selected = self.selected_options
        if not selected:
            if self._line is None:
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
        tag_font = self.make_font("ElSelectOptionFontSize", 400)
        metrics = QFontMetricsF(tag_font)
        margin_x = float(self.token("ElSelectTagMargin")[0])
        tag_h = min(area.height() - 4.0, metrics.height() + 4.0)
        x = area.left()
        max_right = area.right()
        close_icon = 10.0
        limit = self._max_collapse_tags if self._collapse_tags else len(selected)
        shown = 0
        for index, option in enumerate(selected):
            if index >= limit:
                break
            label = option.label
            text_w = metrics.horizontalAdvance(label)
            tag_w = text_w + 8.0 + 4.0 + close_icon
            if x + tag_w > max_right - 24.0:
                break
            tag_rect = QRectF(x, (self.height() - tag_h) / 2.0, tag_w, tag_h)
            paint_box(
                painter,
                tag_rect,
                bg=self.color("FillLight"),
                border=self.color("BorderLight"),
                border_width=1.0,
                radius=float(self.token("ElSelectOptionRadius")),
            )
            draw_text(
                painter,
                QRectF(tag_rect.left() + 5.0, tag_rect.top(), text_w + 1.0, tag_rect.height()),
                label,
                tag_font,
                self.color("TextRegular"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            )
            close_rect = QRectF(tag_rect.right() - close_icon - 3.0, tag_rect.center().y() - close_icon / 2.0, close_icon, close_icon)
            ElIcons.paint(painter, close_rect, "close", self.color("TextSecondary"))
            self._tag_close_rects.append((close_rect, option.value))
            x += tag_w + margin_x
            shown += 1
        remaining = len(selected) - shown
        if remaining > 0:
            text = f"+{remaining}"
            draw_text(
                painter,
                QRectF(x, area.top(), max(0.0, max_right - x), area.height()),
                text,
                tag_font,
                self.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            )

    # -- 鼠标 / 键盘 ------------------------------------------------------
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
            if self._line is not None:
                self._line.setFocus()
                if not self.is_dropdown_open:
                    self.open_dropdown()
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
            if self._line is not None and event.text() and event.text().strip() and key == Qt.Key.Key_Space:
                super().keyPressEvent(event)
                return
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

    def enterEvent(self, event) -> None:  # noqa: N802
        super().enterEvent(event)

    def focusInEvent(self, event) -> None:  # noqa: N802
        self._focused = True
        self.update()
        super().focusInEvent(event)

    def focusOutEvent(self, event) -> None:  # noqa: N802
        self._focused = False
        self.update()
        super().focusOutEvent(event)


class ElAutoComplete(ElInput):
    """自动补全输入框（对应 ``ElAutoComplete``）：输入触发候选，基于 ElSelect 的选项列表样式。"""

    select = ElSignal()

    def __init__(
        self,
        value: str = "",
        *,
        suggestions: Iterable | None = None,
        placeholder: str = "",
        clearable: bool = False,
        disabled: bool = False,
        trigger_on_focus: bool = False,
        fetch_suggestions: Callable[[str], Iterable] | None = None,
        parent=None,
    ) -> None:
        super().__init__(
            value,
            placeholder=placeholder,
            clearable=clearable,
            disabled=disabled,
            prefix_icon="search",
            parent=parent,
        )
        self._suggestions: list[ElSelectOption] = []
        self._all_suggestions: list[ElSelectOption] = []
        self._fetch = fetch_suggestions
        self._trigger_on_focus = bool(trigger_on_focus)
        self._panel: "_AutoCompletePanel | None" = None
        self._hover_index = -1
        if suggestions:
            self.set_suggestions(suggestions)
        self.changed.connect(self._on_text_changed)
        self._editor.installEventFilter(self)

    def set_suggestions(self, items: Iterable) -> None:
        self._all_suggestions = [_coerce_option(item) for item in (items or [])]
        self._suggestions = list(self._all_suggestions)
        self._refresh_panel()

    @property
    def suggestions(self) -> list[ElSelectOption]:
        return list(self._suggestions)

    @property
    def suggestions_visible(self) -> bool:
        return self._panel is not None and self._panel.is_open

    def _ensure_panel(self) -> "_AutoCompletePanel":
        if self._panel is None:
            panel = _AutoCompletePanel(self)
            panel.closed.connect(self._on_panel_closed)
            self._panel = panel
        return self._panel

    def _on_text_changed(self, text: str) -> None:
        if not self.isEnabled():
            return
        if self._fetch is not None:
            fetched = self._fetch(text)
            self._all_suggestions = [_coerce_option(item) for item in (fetched or [])]
        query = str(text or "").strip().lower()
        if query:
            self._suggestions = [o for o in self._all_suggestions if query in o.label.lower()]
        else:
            self._suggestions = list(self._all_suggestions)
        if self._suggestions or self._fetch is not None:
            self.open_panel()
        else:
            self.close_panel()
        self._refresh_panel()

    def open_panel(self) -> None:
        if not self.isEnabled():
            return
        panel = self._ensure_panel()
        panel._hover_index = -1
        panel._scroll = 0.0
        if not panel.is_open:
            panel.show_at(self)
        panel.updateGeometry()
        panel._reposition()
        panel.update()

    def close_panel(self) -> None:
        if self._panel is not None and self._panel.is_open:
            self._panel.close_overlay()

    def _on_panel_closed(self) -> None:
        if self._panel is not None:
            self._panel._hover_index = -1

    def _refresh_panel(self) -> None:
        if self._panel is not None and self._panel.is_open:
            self._panel.updateGeometry()
            self._panel._reposition()
            self._panel.update()

    def _choose(self, option: ElSelectOption) -> None:
        self.text = option.label
        self.select.emit(option.value)
        self.close_panel()

    def eventFilter(self, obj, event) -> bool:  # noqa: N802
        if obj is self._editor and event.type() == QEvent.Type.FocusIn and self._trigger_on_focus:
            query = self.text.strip().lower()
            if query:
                self._suggestions = [o for o in self._all_suggestions if query in o.label.lower()]
            else:
                self._suggestions = list(self._all_suggestions)
            if self._suggestions or self._fetch is not None:
                self.open_panel()
        if obj is self._editor and event.type() == QEvent.Type.KeyPress:
            key = event.key()
            if self.suggestions_visible:
                if key == Qt.Key.Key_Down:
                    self._panel.move_hover(1)
                    return True
                if key == Qt.Key.Key_Up:
                    self._panel.move_hover(-1)
                    return True
                if key in (Qt.Key.Key_Return, Qt.Key.Key_Enter):
                    index = self._panel._hover_index
                    if 0 <= index < len(self._suggestions):
                        option = self._suggestions[index]
                        if not option.disabled:
                            self._choose(option)
                            return True
                if key == Qt.Key.Key_Escape:
                    self.close_panel()
                    return True
        return super().eventFilter(obj, event)

    def keyPressEvent(self, event) -> None:  # noqa: N802
        super().keyPressEvent(event)


class _AutoCompletePanel(_DropdownBase):
    """自动补全候选面板（复用下拉面板的绘制与滚动机制）。"""

    def __init__(self, owner: ElAutoComplete) -> None:
        super().__init__(
            owner,
            placement=ElOverlayPlacement.BOTTOM_START,
            offset_token="ElAutoCompleteDropdownOffset",
            padding_token="ElAutoCompleteDropdownPadding",
            radius_token="ElAutoCompleteRadius",
            max_height_token="ElAutoCompleteDropdownMaxHeight",
        )

    def _rows_data(self) -> list[tuple[str, Any]]:
        return [("option", option) for option in self._owner._suggestions]

    def _row_height(self, kind: str) -> float:
        return float(ElTheme.token("ElAutoCompleteOptionHeight"))

    def _empty_text(self) -> str:
        return ""

    def _font(self, row_kind: str = "option", *, selected: bool = False):
        return self._owner.make_font("ElAutoCompleteOptionFontSize", 400)

    def paint_body(self, painter: QPainter, content: QRectF) -> None:
        self._content_seen = QRectF(content)
        rows = self._rows_data()
        if not rows:
            draw_text(
                painter,
                content,
                self._owner.locale().text("el.common.noMatch", "无匹配数据"),
                self._owner.make_font("ElAutoCompleteEmptyFontSize", 400),
                self._owner.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignCenter,
            )
            return
        self._clamp_scroll(rows)
        painter.save()
        painter.setClipRect(content)
        tops = self._row_tops(rows)
        pad = self._owner.token("ElAutoCompleteOptionPadding")
        radius = float(ElTheme.token("ElAutoCompleteOptionRadius"))
        font = self._font("option")
        for index, (kind, option) in enumerate(rows):
            top = content.top() + tops[index] - self._scroll
            row_h = self._row_height(kind)
            if top + row_h < content.top() or top > content.bottom():
                continue
            rect = QRectF(content.left(), top, content.width(), row_h)
            disabled = bool(option.disabled)
            hovered = index == self._hover_index and not disabled
            if hovered:
                paint_box(
                    painter,
                    rect.adjusted(0.0, 1.0, 0.0, -1.0),
                    bg=self._owner.color("FillLight"),
                    border=self._owner.color("FillLight"),
                    border_width=0.0,
                    radius=radius,
                )
            draw_text(
                painter,
                QRectF(rect.left() + pad[0], rect.top(), max(0.0, rect.width() - pad[0] - pad[2]), rect.height()),
                option.label,
                font,
                self._owner.color("TextDisabled" if disabled else ("Primary" if hovered else "TextRegular")),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
        painter.restore()

    def move_hover(self, delta: int) -> None:
        rows = self._rows_data()
        if not rows:
            return
        pos = self._hover_index
        for _ in range(len(rows)):
            pos = (pos + delta) % len(rows)
            if not rows[pos][1].disabled:
                self._hover_index = pos
                self._ensure_visible(pos)
                self.update()
                return

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            row = self._row_at(event.position())
            if row >= 0:
                kind, option = self._rows_data()[row]
                if kind == "option" and not option.disabled:
                    self._owner._choose(option)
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
            rows = self._rows_data()
            if 0 <= self._hover_index < len(rows):
                option = rows[self._hover_index][1]
                if not option.disabled:
                    self._owner._choose(option)
            event.accept()
            return
        if key == Qt.Key.Key_Escape:
            self.close_overlay()
            event.accept()
            return
        super().keyPressEvent(event)


class ElSelectV2(ElSelect):
    """下拉选择 V2 兼容入口（对应 ``ElSelectV2`` / ``el-select-v2``）。

    别名占位：复用 :class:`ElSelect` 的下拉面板、单选 / 多选、过滤与清空能力，
    仅额外提供 ``data`` 属性别名（与 ``options`` 同步，构造函数接受 ``data=``）；
    暂未实现虚拟滚动与大数据量优化。
    """

    def __init__(self, data=None, **kwargs) -> None:
        if data is not None and "options" not in kwargs:
            kwargs["options"] = data
        super().__init__(**kwargs)

    @property
    def data(self):
        """选项数据源（与 :attr:`ElSelect.options` 同步）。"""
        return self.options

    @data.setter
    def data(self, items) -> None:
        self.set_options(items)
