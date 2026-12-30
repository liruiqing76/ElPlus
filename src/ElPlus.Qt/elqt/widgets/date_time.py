"""日期时间控件：ElDatePicker、ElTimePicker、ElTimeSelect 与 ElCalendar。

所有控件都只通过主题令牌读取颜色、字号、圆角与间距，通过语言包读取文案；
浮层面板统一继承 :class:`elqt.overlay.ElOverlay`，不复用任何第三方依赖。
"""

from __future__ import annotations

import calendar as _calendar
import datetime as _dt
import re
from dataclasses import dataclass
from enum import Enum
from typing import Any, Callable, Iterable

from PySide6.QtCore import QEvent, QPointF, QRectF, QSize, Qt
from PySide6.QtGui import QFontMetricsF, QPainter, QPalette, QPen
from PySide6.QtWidgets import QLineEdit, QSizePolicy

from .._signal import ElSignal
from ..enums import ElOverlayPlacement
from ..icons import ElIcons
from ..overlay import ElOverlay
from ..painting import draw_text, paint_box, to_qcolor
from ..theme import ElTheme
from ..widget_base import ElWidget


# ── 枚举与解析辅助 ───────────────────────────────────────────────────────────


class ElDatePickerType(str, Enum):
    """ElDatePicker 的面板类型（与 Element Plus 的 type 取值对齐）。"""

    DATE = "Date"
    DATETIME = "DateTime"
    DATE_RANGE = "DateRange"
    DATETIME_RANGE = "DateTimeRange"
    MONTH = "Month"
    YEAR = "Year"
    MONTH_RANGE = "MonthRange"


_PICKER_TYPE_MAP = {
    "date": "Date",
    "datetime": "DateTime",
    "daterange": "DateRange",
    "datetimerange": "DateTimeRange",
    "month": "Month",
    "year": "Year",
    "monthrange": "MonthRange",
}

_DEFAULT_FORMATS = {
    "Date": "yyyy-MM-dd",
    "DateTime": "yyyy-MM-dd HH:mm:ss",
    "DateRange": "yyyy-MM-dd",
    "DateTimeRange": "yyyy-MM-dd HH:mm:ss",
    "Month": "yyyy-MM",
    "Year": "yyyy",
    "MonthRange": "yyyy-MM",
}

_FORMAT_TOKENS: tuple[tuple[str, Callable[[Any], str]], ...] = (
    ("yyyy", lambda v: f"{getattr(v, 'year', 0):04d}"),
    ("YYYY", lambda v: f"{getattr(v, 'year', 0):04d}"),
    ("yy", lambda v: f"{getattr(v, 'year', 0) % 100:02d}"),
    ("YY", lambda v: f"{getattr(v, 'year', 0) % 100:02d}"),
    ("MM", lambda v: f"{getattr(v, 'month', 0):02d}"),
    ("dd", lambda v: f"{getattr(v, 'day', 0):02d}"),
    ("HH", lambda v: f"{getattr(v, 'hour', 0):02d}"),
    ("mm", lambda v: f"{getattr(v, 'minute', 0):02d}"),
    ("ss", lambda v: f"{getattr(v, 'second', 0):02d}"),
    ("M", lambda v: f"{getattr(v, 'month', 0)}"),
    ("d", lambda v: f"{getattr(v, 'day', 0)}"),
    ("H", lambda v: f"{getattr(v, 'hour', 0)}"),
    ("m", lambda v: f"{getattr(v, 'minute', 0)}"),
    ("s", lambda v: f"{getattr(v, 'second', 0)}"),
)

_STRPTIME_TOKENS = (
    ("yyyy", "%Y"),
    ("YYYY", "%Y"),
    ("yy", "%y"),
    ("YY", "%y"),
    ("MM", "%m"),
    ("dd", "%d"),
    ("HH", "%H"),
    ("mm", "%M"),
    ("ss", "%S"),
    ("M", "%m"),
    ("d", "%d"),
    ("H", "%H"),
    ("m", "%M"),
    ("s", "%S"),
)


def _normalize_picker_type(value) -> str:
    raw = value.value if isinstance(value, Enum) else getattr(value, "value", value)
    key = re.sub(r"[^a-z0-9]", "", str(raw if raw is not None else "Date").strip().lower())
    if key not in _PICKER_TYPE_MAP:
        raise ValueError(f"未知的日期选择器类型: {value}")
    return _PICKER_TYPE_MAP[key]


def _is_range_type(picker_type: str) -> bool:
    return picker_type in ("DateRange", "DateTimeRange", "MonthRange")


def _is_datetime_type(picker_type: str) -> bool:
    return picker_type in ("DateTime", "DateTimeRange")


def _default_format(picker_type: str) -> str:
    return _DEFAULT_FORMATS.get(picker_type, "yyyy-MM-dd")


def _format_temporal(value, pattern: str) -> str:
    """按 ``yyyy/MM/dd/HH/mm/ss`` 风格格式串格式化 date / datetime / time。"""
    if value is None:
        return ""
    pattern = str(pattern or "")
    out: list[str] = []
    index = 0
    length = len(pattern)
    while index < length:
        for token, resolver in _FORMAT_TOKENS:
            if pattern.startswith(token, index):
                out.append(resolver(value))
                index += len(token)
                break
        else:
            out.append(pattern[index])
            index += 1
    return "".join(out)


def _pattern_to_strptime(pattern: str) -> str:
    out: list[str] = []
    index = 0
    length = len(pattern)
    while index < length:
        for token, replacement in _STRPTIME_TOKENS:
            if pattern.startswith(token, index):
                out.append(replacement)
                index += len(token)
                break
        else:
            char = pattern[index]
            out.append("%%" if char == "%" else char)
            index += 1
    return "".join(out)


def _parse_temporal_text(text, picker_type: str, pattern: str | None = None):
    raw = str(text or "").strip()
    if not raw:
        return None
    parsed: _dt.datetime | None = None
    try:
        parsed = _dt.datetime.fromisoformat(raw)
    except ValueError:
        parsed = None
    if parsed is None:
        normalized = (
            raw.replace("年", "-")
            .replace("月", "-")
            .replace("日", " ")
            .replace("/", "-")
            .replace(".", "-")
        )
        normalized = re.sub(r"\s+", " ", normalized).strip("- ")
        formats: list[str] = []
        if pattern:
            formats.append(_pattern_to_strptime(pattern))
        formats.extend(
            [
                "%Y-%m-%d %H:%M:%S",
                "%Y-%m-%d %H:%M",
                "%Y-%m-%d",
                "%Y-%m",
                "%Y",
            ]
        )
        for candidate in (raw, normalized):
            for fmt in formats:
                try:
                    parsed = _dt.datetime.strptime(candidate, fmt)
                    break
                except ValueError:
                    continue
            if parsed is not None:
                break
    if parsed is None:
        return None
    if _is_datetime_type(picker_type):
        return parsed.replace(microsecond=0)
    day = parsed.date()
    if picker_type in ("Month", "MonthRange"):
        return _dt.date(day.year, day.month, 1)
    if picker_type == "Year":
        return _dt.date(day.year, 1, 1)
    return day


def _apply_picker_type_to_date(day: _dt.date, picker_type: str) -> _dt.date:
    if picker_type in ("Month", "MonthRange"):
        return _dt.date(day.year, day.month, 1)
    if picker_type == "Year":
        return _dt.date(day.year, 1, 1)
    return day


def _normalize_single_value(value, picker_type: str, pattern: str | None = None):
    if value is None:
        return None
    if isinstance(value, _dt.datetime):
        if _is_datetime_type(picker_type):
            return value.replace(microsecond=0)
        return _apply_picker_type_to_date(value.date(), picker_type)
    if isinstance(value, _dt.date):
        if _is_datetime_type(picker_type):
            return _dt.datetime.combine(value, _dt.time(0, 0, 0))
        return _apply_picker_type_to_date(value, picker_type)
    if isinstance(value, str):
        return _parse_temporal_text(value, picker_type, pattern)
    return None


def _parse_time_value(value) -> _dt.time | None:
    if value is None:
        return None
    if isinstance(value, _dt.datetime):
        return value.time().replace(microsecond=0)
    if isinstance(value, _dt.time):
        return value.replace(microsecond=0)
    text = str(value).strip()
    if not text:
        return None
    parts = text.split(":")
    if len(parts) not in (2, 3):
        return None
    try:
        numbers = [int(part) for part in parts]
    except ValueError:
        return None
    if len(numbers) == 2:
        hour, minute = numbers
        second = 0
    else:
        hour, minute, second = numbers
    if not (0 <= hour <= 23 and 0 <= minute <= 59 and 0 <= second <= 59):
        return None
    return _dt.time(hour, minute, second)


def _format_time_value(value: _dt.time | None, pattern: str = "HH:mm:ss") -> str:
    return _format_temporal(value, pattern)


def _add_months(year: int, month: int, delta: int) -> tuple[int, int]:
    total = year * 12 + (month - 1) + delta
    clamped = max(12, min(9999 * 12 + 11, total))
    return clamped // 12, clamped % 12 + 1


def _days_in_month(year: int, month: int) -> int:
    return _calendar.monthrange(year, month)[1]


# ── 快捷项数据结构 ───────────────────────────────────────────────────────────


@dataclass
class ElDateShortcut:
    """ElDatePicker 的快捷项：``label`` 为显示文案，``resolver`` 为固定值或解析函数。"""

    label: str
    resolver: Any = None


def _coerce_shortcut(item) -> ElDateShortcut:
    if isinstance(item, ElDateShortcut):
        return item
    if isinstance(item, dict):
        label = item.get("label", item.get("text", ""))
        resolver = item.get("resolver", item.get("value"))
        return ElDateShortcut(str(label), resolver)
    if hasattr(item, "label"):
        resolver = getattr(item, "resolver", None)
        if resolver is None:
            resolver = getattr(item, "value", None)
        return ElDateShortcut(str(getattr(item, "label")), resolver)
    if isinstance(item, (tuple, list)) and len(item) >= 2:
        return ElDateShortcut(str(item[0]), item[1])
    raise ValueError(f"无法识别的快捷项: {item!r}")


def _resolve_shortcut(shortcut: ElDateShortcut, today: _dt.date):
    resolver = shortcut.resolver
    if callable(resolver):
        try:
            return resolver(today)
        except TypeError:
            return resolver()
    return resolver


# ── ElDatePicker ─────────────────────────────────────────────────────────────


class ElDatePicker(ElWidget):
    """日期选择器（对应 ``ElDatePicker``）。

    支持 Date / DateTime / DateRange / DateTimeRange / Month / Year / MonthRange
    七种 ``picker_type``；点击输入框或日历图标打开浮层，面板内支持日/月/年视图
    切换、快捷项、禁用日期、今天/此刻 footer 与键盘操作。
    """

    changed = ElSignal()
    cleared = ElSignal()
    visible_changed = ElSignal()

    def __init__(
        self,
        value=None,
        *,
        picker_type: "ElDatePickerType | str" = "Date",
        placeholder: str | None = None,
        clearable: bool = True,
        disabled: bool = False,
        editable: bool = False,
        format: str | None = None,
        value_format: str | None = None,
        shortcuts: Iterable | None = None,
        disabled_date: Callable[[_dt.date], bool] | None = None,
        first_day_of_week: int = 0,
        range_separator: str = " - ",
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._picker_type = _normalize_picker_type(picker_type)
        self._placeholder = placeholder
        self._clearable = bool(clearable)
        self._editable = bool(editable)
        self._format = str(format) if format else None
        self._value_format = str(value_format) if value_format else None
        self._shortcuts: list[ElDateShortcut] = [
            _coerce_shortcut(item) for item in (shortcuts or [])
        ]
        self._disabled_date = disabled_date
        self._first_day_of_week = int(first_day_of_week) % 7
        self._range_separator = str(range_separator)
        self._value = None
        self._hover_clear = False
        self._focused = False
        self._visible_flag = False
        self._syncing = False
        self._hit: dict[str, QRectF] = {}
        self._panel: "_DatePanel | None" = None
        self._line: QLineEdit | None = None
        self.setFocusPolicy(Qt.FocusPolicy.StrongFocus)
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Fixed)
        self.setCursor(Qt.CursorShape.PointingHandCursor)
        if self._editable:
            self._create_line()
        self._value = self._normalize_value(value)
        self.setEnabled(not bool(disabled))
        self._sync_style()

    # -- 属性 -------------------------------------------------------------
    @property
    def picker_type(self) -> str:
        """当前面板类型（规范名称：``Date`` / ``DateTime`` / ``DateRange`` 等）。"""
        return self._picker_type

    @picker_type.setter
    def picker_type(self, value) -> None:
        new_type = _normalize_picker_type(value)
        if new_type == self._picker_type:
            return
        self.close_panel()
        self._picker_type = new_type
        self._value = self._normalize_value(self._value)
        self._refresh()

    @property
    def placeholder(self) -> str:
        """占位文案；未显式设置时按类型与语言包生成默认文案。"""
        if self._placeholder is not None:
            return self._placeholder
        locale = self.locale()
        if _is_range_type(self._picker_type):
            start = locale.text("el.datepicker.start", "开始")
            end = locale.text("el.datepicker.end", "结束")
            return f"{start}{self._range_separator}{end}"
        if _is_datetime_type(self._picker_type):
            return locale.text("el.datepicker.dateTimePlaceholder", "请选择日期时间")
        return locale.text("el.datepicker.placeholder", "请选择日期")

    @placeholder.setter
    def placeholder(self, value: str | None) -> None:
        self._placeholder = value
        self._refresh()

    @property
    def clearable(self) -> bool:
        return self._clearable

    @clearable.setter
    def clearable(self, value: bool) -> None:
        self._clearable = bool(value)
        self._refresh()

    @property
    def editable(self) -> bool:
        return self._editable

    @editable.setter
    def editable(self, value: bool) -> None:
        flag = bool(value)
        if flag == self._editable:
            return
        self._editable = flag
        if flag and self._line is None:
            self._create_line()
            self._sync_style()
        elif not flag and self._line is not None:
            self._line.hide()
            self._line.deleteLater()
            self._line = None
        self._refresh()

    @property
    def format(self) -> str | None:
        return self._format

    @format.setter
    def format(self, value: str | None) -> None:
        self._format = str(value) if value else None
        self._refresh()

    @property
    def value_format(self) -> str | None:
        return self._value_format

    @value_format.setter
    def value_format(self, value: str | None) -> None:
        self._value_format = str(value) if value else None
        self._refresh()

    @property
    def shortcuts(self) -> list[ElDateShortcut]:
        return list(self._shortcuts)

    @shortcuts.setter
    def shortcuts(self, items: Iterable | None) -> None:
        self.set_shortcuts(items)

    def set_shortcuts(self, items: Iterable | None) -> None:
        """设置快捷项列表（dict / ElDateShortcut / 带 label 与 resolver 的对象）。"""
        self._shortcuts = [_coerce_shortcut(item) for item in (items or [])]
        if self._panel is not None and self._panel.is_open:
            self._panel.updateGeometry()
            self._panel._reposition()
            self._panel.update()
        self._refresh()

    @property
    def disabled_date(self):
        return self._disabled_date

    @disabled_date.setter
    def disabled_date(self, value) -> None:
        self._disabled_date = value if callable(value) else None
        if self._panel is not None and self._panel.is_open:
            self._panel.update()

    @property
    def first_day_of_week(self) -> int:
        """每周第一天（0=周日，1=周一，…，6=周六）。"""
        return self._first_day_of_week

    @first_day_of_week.setter
    def first_day_of_week(self, value: int) -> None:
        self._first_day_of_week = int(value) % 7
        if self._panel is not None and self._panel.is_open:
            self._panel.update()
        self._refresh()

    @property
    def range_separator(self) -> str:
        return self._range_separator

    @range_separator.setter
    def range_separator(self, value: str) -> None:
        self._range_separator = str(value)
        self._refresh()

    @property
    def disabled(self) -> bool:
        return not self.isEnabled()

    @disabled.setter
    def disabled(self, value: bool) -> None:
        self.setEnabled(not bool(value))
        if not self.isEnabled():
            self.close_panel()

    @property
    def value(self):
        """当前值；Date/DateTime 返回 date/datetime，范围类型返回 ``(start, end)`` 元组。"""
        return self._value

    @value.setter
    def value(self, val) -> None:
        self.set_value(val, emit=False)

    def set_value(self, val, *, emit: bool = False) -> None:
        """程序赋值（默认不发 ``changed``；``emit=True`` 时在值变化后触发）。"""
        new_value = self._normalize_value(val)
        changed = new_value != self._value
        self._value = new_value
        self._refresh()
        if emit and changed:
            self.changed.emit(self.value)

    @property
    def end_value(self):
        """范围类型下的结束值，非范围或未选时返回 ``None``。"""
        if _is_range_type(self._picker_type) and isinstance(self._value, tuple):
            return self._value[1]
        return None

    @end_value.setter
    def end_value(self, val) -> None:
        if not _is_range_type(self._picker_type):
            return
        new_end = _normalize_single_value(val, self._picker_type, self._format)
        start = self._value[0] if isinstance(self._value, tuple) else None
        if start is None and new_end is None:
            self.set_value(None, emit=False)
        elif start is None:
            self.set_value((new_end, new_end), emit=False)
        elif new_end is None:
            self.set_value(None, emit=False)
        else:
            self.set_value((start, new_end), emit=False)

    @property
    def has_value(self) -> bool:
        if _is_range_type(self._picker_type):
            return isinstance(self._value, tuple) and len(self._value) == 2
        return self._value is not None

    @property
    def display_text(self) -> str:
        """按 ``format`` 生成的显示文本；无值时为空字符串。"""
        if not self.has_value:
            return ""
        pattern = self._format or _default_format(self._picker_type)
        if _is_range_type(self._picker_type):
            start, end = self._value
            return (
                f"{_format_temporal(start, pattern)}"
                f"{self._range_separator}"
                f"{_format_temporal(end, pattern)}"
            )
        return _format_temporal(self._value, pattern)

    def formatted_value(self) -> str:
        """按 ``value_format``（未设置时回落 ``format`` / 默认格式）格式化当前值。"""
        if not self.has_value:
            return ""
        pattern = self._value_format or self._format or _default_format(self._picker_type)
        if _is_range_type(self._picker_type):
            start, end = self._value
            return (
                f"{_format_temporal(start, pattern)}"
                f"{self._range_separator}"
                f"{_format_temporal(end, pattern)}"
            )
        return _format_temporal(self._value, pattern)

    def clear(self) -> None:
        """清空当前值并触发 ``cleared`` 与 ``changed(None)``。"""
        if not self.has_value:
            return
        self.close_panel()
        self._value = None
        self._refresh()
        self.cleared.emit()
        self.changed.emit(None)

    def _normalize_value(self, value, picker_type: str | None = None):
        ptype = picker_type or self._picker_type
        pattern = self._format
        if _is_range_type(ptype):
            if value is None:
                return None
            if isinstance(value, (tuple, list)):
                if not value:
                    return None
                if len(value) == 1:
                    first = _normalize_single_value(value[0], ptype, pattern)
                    return None if first is None else (first, first)
                start = _normalize_single_value(value[0], ptype, pattern)
                end = _normalize_single_value(value[1], ptype, pattern)
                if start is None and end is None:
                    return None
                if start is None:
                    start = end
                if end is None:
                    end = start
                if start > end:
                    start, end = end, start
                return (start, end)
            single = _normalize_single_value(value, ptype, pattern)
            return None if single is None else (single, single)
        if isinstance(value, (tuple, list)):
            value = value[0] if value else None
        return _normalize_single_value(value, ptype, pattern)

    def _is_date_disabled(self, day: _dt.date) -> bool:
        if not callable(self._disabled_date):
            return False
        try:
            return bool(self._disabled_date(day))
        except Exception:
            return False

    # -- 编辑框（editable） ------------------------------------------------
    def _create_line(self) -> None:
        line = QLineEdit(self)
        line.setFrame(False)
        line.installEventFilter(self)
        line.returnPressed.connect(self._commit_edit)
        line.editingFinished.connect(self._commit_edit)
        self._line = line

    def _sync_line_text(self, *, force: bool = False) -> None:
        if self._line is None:
            return
        if not force and self._line.hasFocus():
            return
        self._syncing = True
        try:
            self._line.setText(self.display_text)
        finally:
            self._syncing = False

    def _sync_style(self) -> None:
        if self._line is None:
            return
        font = self.make_font(f"ElDatePickerFontSize{self.size_variant}", 400)
        self._line.setFont(font)
        fg = self.color("TextDisabled" if not self.isEnabled() else "TextRegular").to_hex()
        palette = self._line.palette()
        palette.setColor(QPalette.ColorRole.PlaceholderText, to_qcolor(self.color("TextPlaceholder")))
        palette.setColor(
            QPalette.ColorRole.Text,
            to_qcolor(self.color("TextDisabled" if not self.isEnabled() else "TextRegular")),
        )
        self._line.setPalette(palette)
        self._line.setStyleSheet(
            f"background: transparent; border: none; padding: 0px; margin: 0px; color: {fg};"
            f" selection-background-color: {self.color('PrimaryLight5').to_hex()};"
            f" selection-color: {self.color('TextPrimary').to_hex()};"
        )
        self._line.setPlaceholderText(self.placeholder)
        self._line.setEnabled(self.isEnabled())
        self._line.setReadOnly(not self.isEnabled())
        self._sync_line_text()
        self._update_line_geometry()

    def _update_line_geometry(self) -> None:
        if self._line is None:
            return
        info = self._metrics()
        left = info["pad"][0] + info["prefix_w"]
        right = self.width() - info["pad"][2] - info["suffix_w"]
        metrics = info["metrics"]
        line_h = max(1, int(round(metrics.height())))
        top = int(round((self.height() - line_h) / 2.0))
        self._line.setGeometry(
            int(round(left)),
            top,
            max(10, int(round(right - left))),
            line_h,
        )

    def _parse_input_text(self, text: str):
        raw = text.strip()
        if not raw:
            return None
        if _is_range_type(self._picker_type) and self._range_separator in raw:
            left, right = raw.split(self._range_separator, 1)
            start = _parse_temporal_text(left.strip(), self._picker_type, self._format)
            end = _parse_temporal_text(right.strip(), self._picker_type, self._format)
            if start is None and end is None:
                return None
            return (start or end, end or start)
        return _parse_temporal_text(raw, self._picker_type, self._format)

    def _commit_edit(self) -> None:
        if self._line is None or self._syncing:
            return
        text = self._line.text().strip()
        if text == self.display_text:
            return
        if not text:
            if self.has_value:
                self._value = None
                self._sync_line_text(force=True)
                self._refresh()
                self.cleared.emit()
                self.changed.emit(None)
            return
        parsed = self._parse_input_text(text)
        new_value = self._normalize_value(parsed) if parsed is not None else None
        if new_value is None:
            self._sync_line_text(force=True)
            return
        old_value = self._value
        self._value = new_value
        self._sync_line_text(force=True)
        self._refresh()
        if new_value != old_value:
            self.changed.emit(self.value)

    # -- 尺寸 / 度量 ------------------------------------------------------
    def _font(self):
        return self.make_font(f"ElDatePickerFontSize{self.size_variant}", 400)

    def _height(self) -> float:
        return float(self.token(f"ElDatePickerHeight{self.size_variant}"))

    def _padding(self):
        return self.token(f"ElDatePickerPadding{self.size_variant}")

    def _metrics(self) -> dict:
        font = self._font()
        metrics = QFontMetricsF(font)
        pad = self._padding()
        icon_size = float(self.token("ElDatePickerIconSize"))
        icon_gap = float(self.token("ElDatePickerIconGap")[0])
        clear_size = float(self.token("ElDatePickerClearBoxSize"))
        has_value = self.has_value
        show_clear = bool(
            self._clearable and self.isEnabled() and (has_value or self._hover)
        )
        prefix_w = icon_size + icon_gap
        suffix_w = clear_size if show_clear else 0.0
        return {
            "font": font,
            "metrics": metrics,
            "pad": pad,
            "icon_size": icon_size,
            "icon_gap": icon_gap,
            "clear_size": clear_size,
            "show_clear": show_clear,
            "prefix_w": prefix_w,
            "suffix_w": suffix_w,
            "height": max(self._height(), metrics.height() + pad[1] + pad[3]),
        }

    def sizeHint(self) -> QSize:  # noqa: N802
        width = 320 if _is_range_type(self._picker_type) else 220
        return QSize(width, int(round(self._height())))

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        width = 140 if _is_range_type(self._picker_type) else 80
        return QSize(width, int(round(self._height())))

    # -- 刷新 / 事件 ------------------------------------------------------
    def _refresh(self) -> None:
        self._sync_style()
        super()._refresh()

    def resizeEvent(self, event) -> None:  # noqa: N802
        super().resizeEvent(event)
        self._update_line_geometry()

    def changeEvent(self, event) -> None:  # noqa: N802
        super().changeEvent(event)
        if event.type() == QEvent.Type.EnabledChange:
            if not self.isEnabled():
                self.close_panel()
            self._refresh()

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
                self._commit_edit()
                self.update()
            elif et == QEvent.Type.KeyPress:
                key = event.key()
                if key in (Qt.Key.Key_Return, Qt.Key.Key_Enter):
                    self._commit_edit()
                    return True
                if key == Qt.Key.Key_Escape:
                    self.close_panel()
                    return True
            elif et == QEvent.Type.MouseButtonRelease and event.button() == Qt.MouseButton.LeftButton:
                self.open_panel()
                return True
        return super().eventFilter(obj, event)

    # -- 下拉面板 ---------------------------------------------------------
    @property
    def is_panel_open(self) -> bool:
        return self._panel is not None and self._panel.is_open

    is_dropdown_open = is_panel_open

    def _ensure_panel(self) -> "_DatePanel":
        if self._panel is None:
            panel = _DatePanel(self)
            panel.closed.connect(self._on_panel_closed)
            self._panel = panel
        return self._panel

    def open_panel(self) -> None:
        """打开日期面板浮层。"""
        if not self.isEnabled() or self.is_panel_open:
            return
        panel = self._ensure_panel()
        panel.prepare_open()
        panel.show_at(self)
        self._visible_flag = True
        panel.setFocus(Qt.FocusReason.PopupFocusReason)
        panel.raise_()
        self.visible_changed.emit(True)
        self._refresh()

    def close_panel(self) -> None:
        """关闭日期面板浮层。"""
        if self._panel is not None and self._panel.is_open:
            self._panel.close_overlay()
        elif self._visible_flag:
            self._on_panel_closed()

    def toggle_panel(self) -> None:
        if self.is_panel_open:
            self.close_panel()
        else:
            self.open_panel()

    def _on_panel_closed(self) -> None:
        was_open = self._visible_flag
        self._visible_flag = False
        if was_open:
            self.visible_changed.emit(False)
        self._refresh()

    def _apply_user_value(self, value) -> None:
        new_value = self._normalize_value(value)
        if new_value is None:
            return
        self._value = new_value
        self._refresh()
        self.close_panel()
        self.changed.emit(self.value)

    # -- 绘制 -------------------------------------------------------------
    def _border_color(self):
        if not self.isEnabled():
            return self.color("DisabledBorder")
        if self.is_panel_open or self._focused:
            return self.color("Primary")
        if self._hover:
            return self.color("TextDisabled")
        return self.color("Border")

    def _build_hit_regions(self, info: dict) -> dict[str, QRectF]:
        regions: dict[str, QRectF] = {"box": QRectF(self.rect())}
        if info["show_clear"]:
            cy = self.height() / 2.0
            size = info["clear_size"]
            x = self.width() - info["pad"][2] - size
            regions["clear"] = QRectF(x, cy - size / 2.0, size, size)
        return regions

    def paint_content(self, painter: QPainter) -> None:
        info = self._metrics()
        rect = QRectF(self.rect())
        radius = float(self.token("ElDatePickerRadius"))
        border_width = float(self.token("ElDatePickerBorderWidth")[0])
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
        pad = info["pad"]
        icon_size = info["icon_size"]
        icon_rect = QRectF(
            pad[0],
            (self.height() - icon_size) / 2.0,
            icon_size,
            icon_size,
        )
        icon_color = self.color(
            "TextDisabled" if not self.isEnabled() else "TextPlaceholder"
        )
        ElIcons.paint(painter, icon_rect, "calendar", icon_color)
        left = pad[0] + info["prefix_w"]
        right = self.width() - pad[2] - info["suffix_w"]
        text_rect = QRectF(left, 0.0, max(0.0, right - left), float(self.height()))
        if self._line is None:
            text = self.display_text
            if text:
                draw_text(
                    painter,
                    text_rect,
                    text,
                    info["font"],
                    self.color("TextDisabled" if not self.isEnabled() else "TextRegular"),
                    align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                    elide=True,
                )
            else:
                draw_text(
                    painter,
                    text_rect,
                    self.placeholder,
                    info["font"],
                    self.color("TextPlaceholder"),
                    align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                    elide=True,
                )
        if "clear" in self._hit:
            region = self._hit["clear"]
            clear_color = self.color("TextSecondary" if self._hover_clear else "TextPlaceholder")
            ElIcons.paint(painter, region.adjusted(3, 3, -3, -3), "circle-close-filled", clear_color)

    # -- 鼠标 / 键盘 ------------------------------------------------------
    def mousePressEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            if not self.isEnabled():
                event.accept()
                return
            pos = event.position()
            if "clear" in self._hit and self._hit["clear"].contains(pos):
                self.clear()
                event.accept()
                return
            self.setFocus()
            self.toggle_panel()
            event.accept()
            return
        super().mousePressEvent(event)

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

    def keyPressEvent(self, event) -> None:  # noqa: N802
        if not self.isEnabled():
            super().keyPressEvent(event)
            return
        key = event.key()
        if key == Qt.Key.Key_Escape:
            self.close_panel()
            event.accept()
            return
        if key in (Qt.Key.Key_Down, Qt.Key.Key_Return, Qt.Key.Key_Enter, Qt.Key.Key_Space):
            if not self.is_panel_open:
                self.open_panel()
            elif self._panel is not None:
                self._panel.keyPressEvent(event)
            event.accept()
            return
        if key == Qt.Key.Key_Delete and self._clearable and self.has_value:
            self.clear()
            event.accept()
            return
        if self.is_panel_open and self._panel is not None:
            self._panel.keyPressEvent(event)
            event.accept()
            return
        super().keyPressEvent(event)


class _DatePanel(ElOverlay):
    """ElDatePicker 的日历面板（日 / 月 / 年视图、范围、时间输入、快捷项与 footer）。"""

    def __init__(self, owner: ElDatePicker) -> None:
        super().__init__(
            placement=ElOverlayPlacement.BOTTOM_START,
            offset=float(ElTheme.token("ElDatePickerDropdownOffset")),
            show_arrow=False,
        )
        self._owner = owner
        self._padding_token = "ElDatePickerDropdownPadding"
        self._radius_token = "ElDatePickerRadius"
        self.setFocusPolicy(Qt.FocusPolicy.StrongFocus)
        today = _dt.date.today()
        now = _dt.datetime.now().replace(microsecond=0)
        self._view_mode = "date"
        self._view_year = today.year
        self._view_month = today.month
        self._pending_date: _dt.date | None = None
        self._pending_time: _dt.time = now.time()
        self._range_end_time: _dt.time = now.time()
        self._range_anchor: _dt.date | None = None
        self._hover_key: str | None = None
        self._hover_date: _dt.date | None = None
        self._hover_month: int | None = None
        self._hover_year: int | None = None
        self._active_date: _dt.date = today
        self._shortcut_rects: list[tuple[ElDateShortcut, QRectF]] = []
        self._nav_rects: dict[str, QRectF] = {}
        self._header_rects: dict[str, QRectF] = {}
        self._cell_rects: list[tuple[_dt.date, QRectF, bool]] = []
        self._month_rects: list[tuple[int, QRectF]] = []
        self._year_rects: list[tuple[int, QRectF]] = []
        self._footer_rects: dict[str, QRectF] = {}
        self._time_edits: list[QLineEdit] = []
        self._focused_time_edit: QLineEdit | None = None
        self._time_syncing = False
        for _ in range(3):
            edit = QLineEdit(self)
            edit.setFrame(False)
            edit.setAlignment(Qt.AlignmentFlag.AlignCenter)
            edit.setMaxLength(2)
            edit.setFocusPolicy(Qt.FocusPolicy.ClickFocus)
            edit.installEventFilter(self)
            edit.hide()
            self._time_edits.append(edit)
        self._style_time_edits()

    # -- 基础判断与语言 ---------------------------------------------------
    def _ptype(self) -> str:
        return self._owner.picker_type

    def _is_range(self) -> bool:
        return _is_range_type(self._ptype())

    def _is_datetime(self) -> bool:
        return _is_datetime_type(self._ptype())

    def _two_month(self) -> bool:
        return self._is_range() and self._ptype() != "MonthRange" and self._view_mode == "date"

    def _show_time_section(self) -> bool:
        return self._ptype() == "DateTime" and self._view_mode == "date"

    def _locale_text(self, key: str, default: str) -> str:
        return self.locale().text(key, default)

    def _locale_format(self, key: str, default: str, *args) -> str:
        locale = self.locale()
        try:
            return locale.format(key, *args)
        except Exception:
            try:
                return default.format(*args)
            except Exception:
                return default

    def _month_label(self, month: int) -> str:
        return self._locale_format("el.calendar.month", "{0} 月", month)

    def _header_year_label(self, year: int) -> str:
        return self._locale_format("el.calendar.year", "{0} 年", year)

    # -- 刷新 / 样式 ------------------------------------------------------
    def _refresh(self) -> None:
        if hasattr(self, "_time_edits"):
            self._style_time_edits()
        super()._refresh()

    def _style_time_edits(self) -> None:
        if not hasattr(self, "_time_edits"):
            return
        font = self.make_font("ElDatePickerTimeInputFontSize", 400)
        fg = self.color("TextRegular").to_hex()
        for edit in self._time_edits:
            edit.setFont(font)
            palette = edit.palette()
            palette.setColor(QPalette.ColorRole.Text, to_qcolor(self.color("TextRegular")))
            palette.setColor(QPalette.ColorRole.Highlight, to_qcolor(self.color("PrimaryLight5")))
            palette.setColor(QPalette.ColorRole.HighlightedText, to_qcolor(self.color("TextPrimary")))
            edit.setPalette(palette)
            edit.setStyleSheet(
                f"background: transparent; border: none; padding: 0px; margin: 0px; color: {fg};"
            )

    def _sync_time_edits(self) -> None:
        if not self._time_edits:
            return
        if not self._show_time_section():
            for edit in self._time_edits:
                edit.hide()
            return
        current = self._pending_time or _dt.time(0, 0, 0)
        values = [current.hour, current.minute, current.second]
        self._time_syncing = True
        try:
            for edit, value in zip(self._time_edits, values):
                text = f"{value:02d}"
                if edit.text() != text:
                    edit.setText(text)
        finally:
            self._time_syncing = False
        self._style_time_edits()

    # -- 尺寸与布局度量 ---------------------------------------------------
    def _shortcut_area_width(self) -> float:
        if not self._owner.shortcuts:
            return 0.0
        pad = self.token("ElDatePickerShortcutPanelPadding")
        margin = self.token("ElDatePickerShortcutPanelMargin")
        width = float(self.token("ElDatePickerShortcutWidth"))
        return pad[0] + width + pad[2] + margin[2]

    def _panel_total_width(self) -> float:
        token = "ElDatePickerPanelWidthRange" if self._is_range() else "ElDatePickerPanelWidth"
        base = float(self.token(token))
        if self._two_month():
            base *= 2.0
        return base + self._shortcut_area_width()

    def _desired_width(self) -> float | None:
        return max(float(self._owner.width()), self._panel_total_width())

    def _date_cell_metrics(self) -> tuple[tuple[float, float, float, float], float, float]:
        margin = self.token("ElDatePickerCellMargin")
        cell_h = float(self.token("ElDatePickerCellHeight"))
        row_h = cell_h + margin[1] + margin[3]
        return margin, cell_h, row_h

    def _calendar_rows(self) -> int:
        if self._view_mode == "date":
            return 6
        if self._view_mode == "month":
            return 4
        return 2

    def _time_section_height(self) -> float:
        section_margin = self.token("ElDatePickerTimeSectionMargin")
        row_margin = self.token("ElDatePickerTimeRowMargin")
        input_h = float(self.token("ElDatePickerTimeInputHeight"))
        return section_margin[1] + input_h + row_margin[3]

    def _footer_block_height(self) -> float:
        pad = self.token("ElDatePickerFooterPadding")
        return pad[1] + float(self.token("ElDatePickerFooterHeight")) + pad[3]

    def _body_height(self) -> float:
        header_h = float(self.token("ElDatePickerHeaderHeight"))
        margin, _cell_h, row_h = self._date_cell_metrics()
        week_h = float(self.token("ElDatePickerWeekHeight")) if self._view_mode == "date" else 0.0
        height = header_h + week_h + row_h * self._calendar_rows()
        if self._show_time_section():
            height += self._time_section_height()
        height += self._footer_block_height()
        return height

    def body_size_hint(self) -> QSize:
        pad = self._content_padding()
        width = max(10.0, self._panel_total_width() - pad[0] - pad[2])
        return QSize(int(round(width)), int(round(self._body_height())))

    # -- 打开时状态重置 ---------------------------------------------------
    def prepare_open(self) -> None:
        owner = self._owner
        ptype = owner.picker_type
        today = _dt.date.today()
        now = _dt.datetime.now().replace(microsecond=0)
        self._hover_key = None
        self._hover_date = None
        self._hover_month = None
        self._hover_year = None
        self._range_anchor = None
        self._focused_time_edit = None
        value = owner.value
        if _is_range_type(ptype):
            self._pending_date = None
            if isinstance(value, tuple) and len(value) == 2:
                start_val, end_val = value
                start_day = start_val.date() if isinstance(start_val, _dt.datetime) else start_val
                self._view_year, self._view_month = start_day.year, start_day.month
                self._active_date = start_day
                if ptype == "DateTimeRange":
                    self._pending_time = (
                        start_val.time().replace(microsecond=0)
                        if isinstance(start_val, _dt.datetime)
                        else now.time()
                    )
                    self._range_end_time = (
                        end_val.time().replace(microsecond=0)
                        if isinstance(end_val, _dt.datetime)
                        else self._pending_time
                    )
                else:
                    self._pending_time = _dt.time(0, 0, 0)
                    self._range_end_time = _dt.time(0, 0, 0)
            else:
                self._view_year, self._view_month = today.year, today.month
                self._active_date = today
                if ptype == "DateTimeRange":
                    self._pending_time = now.time()
                    self._range_end_time = now.time()
                else:
                    self._pending_time = _dt.time(0, 0, 0)
                    self._range_end_time = _dt.time(0, 0, 0)
        else:
            self._pending_time = now.time() if ptype == "DateTime" else _dt.time(0, 0, 0)
            if isinstance(value, _dt.datetime):
                self._pending_date = value.date()
                self._pending_time = value.time().replace(microsecond=0)
                self._active_date = value.date()
                self._view_year, self._view_month = value.year, value.month
            elif isinstance(value, _dt.date):
                self._pending_date = value
                self._active_date = value
                self._view_year, self._view_month = value.year, value.month
            else:
                self._pending_date = None
                self._active_date = today
                self._view_year, self._view_month = today.year, today.month
        if ptype in ("Month", "MonthRange"):
            self._view_mode = "month"
        elif ptype == "Year":
            self._view_mode = "year"
        else:
            self._view_mode = "date"
        self._sync_time_edits()
        self.updateGeometry()
        self.update()

    # -- 值辅助 -----------------------------------------------------------
    def _range_bounds(self) -> tuple[_dt.date | None, _dt.date | None]:
        if not self._is_range():
            return self._pending_date, self._pending_date
        if self._range_anchor is not None:
            start = self._range_anchor
            end = start
            if (
                self._view_mode == "date"
                and self._hover_date is not None
                and not self._owner._is_date_disabled(self._hover_date)
            ):
                end = self._hover_date
            if end < start:
                start, end = end, start
            return start, end
        value = self._owner.value
        if isinstance(value, tuple) and len(value) == 2:
            start_val, end_val = value
            start = start_val.date() if isinstance(start_val, _dt.datetime) else start_val
            end = end_val.date() if isinstance(end_val, _dt.datetime) else end_val
            if start is not None and end is not None:
                return (start, end) if start <= end else (end, start)
        return None, None

    def _compose_single(self, day: _dt.date):
        ptype = self._ptype()
        if ptype == "DateTime":
            return _dt.datetime.combine(day, self._pending_time or _dt.time(0, 0, 0))
        if ptype == "Month":
            return _dt.date(day.year, day.month, 1)
        if ptype == "Year":
            return _dt.date(day.year, 1, 1)
        return day

    # -- 操作 -------------------------------------------------------------
    def _relayout(self) -> None:
        self.updateGeometry()
        if self.is_open:
            self._reposition()
        self.update()

    def _click_date(self, day: _dt.date) -> None:
        if self._owner._is_date_disabled(day):
            return
        ptype = self._ptype()
        if not _is_range_type(ptype):
            self._owner._apply_user_value(self._compose_single(day))
            return
        if self._range_anchor is None:
            self._range_anchor = day
            self._pending_date = day
            self._active_date = day
            self._hover_date = day
            self.update()
            return
        start_day, end_day = self._range_anchor, day
        if end_day < start_day:
            start_day, end_day = end_day, start_day
        self._range_anchor = None
        if ptype == "DateTimeRange":
            start_val = _dt.datetime.combine(start_day, self._pending_time or _dt.time(0, 0, 0))
            end_val = _dt.datetime.combine(end_day, self._range_end_time or self._pending_time or _dt.time(0, 0, 0))
            self._owner._apply_user_value((start_val, end_val))
        else:
            self._owner._apply_user_value((start_day, end_day))

    def _set_view_mode(self, mode: str) -> None:
        if mode == "month":
            month = self._active_date.month if self._active_date.year == self._view_year else 1
            self._active_date = _dt.date(self._view_year, month, 1)
        elif mode == "year":
            decade = (self._view_year // 10) * 10
            year = self._active_date.year
            if not (decade <= year <= decade + 9):
                year = self._view_year
            self._active_date = _dt.date(year, 1, 1)
        self._view_mode = mode
        self._sync_time_edits()
        self._relayout()

    def _click_month(self, month: int) -> None:
        ptype = self._ptype()
        month_day = _dt.date(self._view_year, month, 1)
        self._active_date = month_day
        if ptype in ("Month", "MonthRange"):
            self._click_date(month_day)
            return
        if ptype == "Year":
            return
        self._view_month = month
        self._view_mode = "date"
        days = _days_in_month(self._view_year, month)
        self._active_date = _dt.date(self._view_year, month, min(self._active_date.day, days))
        self._relayout()

    def _click_year(self, year: int) -> None:
        ptype = self._ptype()
        self._active_date = _dt.date(year, 1, 1)
        if ptype == "Year":
            self._click_date(_dt.date(year, 1, 1))
            return
        self._view_year = year
        self._view_mode = "month"
        self._active_date = _dt.date(year, self._active_date.month, 1)
        self._relayout()

    def _click_header(self, key: str) -> None:
        kind = key.split("_")[0]
        if kind == "year":
            if self._view_mode in ("date", "month"):
                self._set_view_mode("year")
        elif kind == "month" and self._view_mode == "date":
            self._set_view_mode("month")

    def _navigate(self, direction: int) -> None:
        if self._view_mode == "date":
            self._shift_months(direction)
            self.update()
        elif self._view_mode == "month":
            self._view_year = max(1, min(9999, self._view_year + direction))
            self._active_date = _dt.date(self._view_year, self._active_date.month, 1)
            self.update()
        else:
            self._view_year = max(1, min(9999, self._view_year + direction * 10))
            decade = (self._view_year // 10) * 10
            year = self._active_date.year
            if not (decade <= year <= decade + 9):
                self._active_date = _dt.date(self._view_year, 1, 1)
            self.update()

    def _next_month_tuple(self) -> tuple[int, int]:
        return _add_months(self._view_year, self._view_month, 1)

    def _displayed_months(self) -> list[tuple[int, int]]:
        months = [(self._view_year, self._view_month)]
        if self._two_month():
            months.append(self._next_month_tuple())
        return months

    def _shift_months(self, delta: int) -> None:
        year, month = _add_months(self._view_year, self._view_month, delta)
        self._view_year, self._view_month = year, month
        if (self._active_date.year, self._active_date.month) not in self._displayed_months():
            days = _days_in_month(year, month)
            self._active_date = _dt.date(year, month, min(self._active_date.day, days))

    def _click_footer(self, kind: str) -> None:
        ptype = self._ptype()
        today = _dt.date.today()
        if kind == "now":
            now = _dt.datetime.now().replace(microsecond=0)
            if self._owner._is_date_disabled(today):
                return
            if ptype == "DateTime":
                value = now
            elif ptype == "DateTimeRange":
                value = (now, now)
            else:
                value = today
            self._owner._apply_user_value(value)
            return
        if self._owner._is_date_disabled(today):
            return
        if ptype == "DateTime":
            value = _dt.datetime.combine(today, self._pending_time or _dt.time(0, 0, 0))
        elif ptype == "DateTimeRange":
            start_time = self._pending_time or _dt.time(0, 0, 0)
            end_time = self._range_end_time or start_time
            value = (
                _dt.datetime.combine(today, start_time),
                _dt.datetime.combine(today, end_time),
            )
        elif ptype == "Month":
            value = _dt.date(today.year, today.month, 1)
        elif ptype == "MonthRange":
            day = _dt.date(today.year, today.month, 1)
            value = (day, day)
        elif ptype == "Year":
            value = _dt.date(today.year, 1, 1)
        elif ptype == "DateRange":
            value = (today, today)
        else:
            value = today
        self._owner._apply_user_value(value)

    def _click_shortcut(self, shortcut: ElDateShortcut) -> None:
        today = _dt.date.today()
        result = _resolve_shortcut(shortcut, today)
        if result is None:
            return
        ptype = self._ptype()
        if _is_range_type(ptype) and not (
            isinstance(result, (tuple, list)) and len(result) >= 2
        ):
            result = (result, result)
        value = self._owner._normalize_value(result)
        if value is None:
            return
        self._owner._apply_user_value(value)

    def _select_active(self) -> None:
        if self._view_mode == "date":
            self._click_date(self._active_date)
        elif self._view_mode == "month":
            self._click_month(self._active_date.month)
        else:
            self._click_year(self._active_date.year)

    # -- 时间输入编辑 -----------------------------------------------------
    def _commit_time_edits(self) -> None:
        if self._time_syncing or not self._time_edits:
            return
        current = self._pending_time or _dt.time(0, 0, 0)
        values = [current.hour, current.minute, current.second]
        limits = [23, 59, 59]
        for index, edit in enumerate(self._time_edits):
            text = edit.text().strip()
            try:
                value = int(text)
            except ValueError:
                value = values[index]
            values[index] = max(0, min(limits[index], value))
        new_time = _dt.time(*values)
        changed = new_time != current
        self._pending_time = new_time
        self._time_syncing = True
        try:
            for edit, value in zip(self._time_edits, values):
                text = f"{value:02d}"
                if edit.text() != text:
                    edit.setText(text)
        finally:
            self._time_syncing = False
        if changed:
            self.update()

    def _adjust_time_part(self, index: int, delta: int) -> None:
        self._commit_time_edits()
        current = self._pending_time or _dt.time(0, 0, 0)
        parts = [current.hour, current.minute, current.second]
        limits = [24, 60, 60]
        parts[index] = (parts[index] + delta) % limits[index]
        self._pending_time = _dt.time(*parts)
        self._sync_time_edits()
        self.update()

    def eventFilter(self, obj, event) -> bool:  # noqa: N802
        if obj in self._time_edits:
            et = event.type()
            index = self._time_edits.index(obj)
            if et == QEvent.Type.FocusIn:
                self._focused_time_edit = obj
                self.update()
            elif et == QEvent.Type.FocusOut:
                if self._focused_time_edit is obj:
                    self._focused_time_edit = None
                if not self._time_syncing:
                    self._commit_time_edits()
                self.update()
            elif et == QEvent.Type.KeyPress:
                key = event.key()
                if key in (Qt.Key.Key_Return, Qt.Key.Key_Enter):
                    self._commit_time_edits()
                    self._select_active()
                    return True
                if key == Qt.Key.Key_Escape:
                    self.close_overlay()
                    return True
                if key == Qt.Key.Key_Up:
                    self._adjust_time_part(index, 1)
                    return True
                if key == Qt.Key.Key_Down:
                    self._adjust_time_part(index, -1)
                    return True
            elif et == QEvent.Type.Wheel:
                delta = 1 if event.angleDelta().y() > 0 else -1
                self._adjust_time_part(index, delta)
                return True
        return super().eventFilter(obj, event)

    # -- 命中区域 ---------------------------------------------------------
    def _reset_hits(self) -> None:
        self._shortcut_rects = []
        self._nav_rects = {}
        self._header_rects = {}
        self._cell_rects = []
        self._month_rects = []
        self._year_rects = []
        self._footer_rects = {}

    def _find_hit(self, pos: QPointF):
        for index, (_shortcut, rect) in enumerate(self._shortcut_rects):
            if rect.contains(pos):
                return ("shortcut", index)
        for key, rect in self._nav_rects.items():
            if rect.contains(pos):
                return ("nav", key)
        for key, rect in self._header_rects.items():
            if rect.contains(pos):
                return ("header", key)
        for key, rect in self._footer_rects.items():
            if rect.contains(pos):
                return ("footer", key)
        for day, rect, _current in self._cell_rects:
            if rect.contains(pos):
                return ("cell", day)
        for month, rect in self._month_rects:
            if rect.contains(pos):
                return ("month", month)
        for year, rect in self._year_rects:
            if rect.contains(pos):
                return ("year", year)
        return (None, None)

    # -- 鼠标 / 键盘 ------------------------------------------------------
    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        pos = event.position()
        kind, payload = self._find_hit(pos)
        key: str | None = None
        hover_date = None
        hover_month = None
        hover_year = None
        if kind == "cell":
            hover_date = payload
            key = "cell"
        elif kind == "month":
            hover_month = payload
            key = "month"
        elif kind == "year":
            hover_year = payload
            key = "year"
        elif kind == "shortcut":
            key = f"shortcut:{payload}"
        elif kind is not None:
            key = f"{kind}:{payload}"
        if (
            key != self._hover_key
            or hover_date != self._hover_date
            or hover_month != self._hover_month
            or hover_year != self._hover_year
        ):
            self._hover_key = key
            self._hover_date = hover_date
            self._hover_month = hover_month
            self._hover_year = hover_year
            self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if (
            self._hover_key is not None
            or self._hover_date is not None
            or self._hover_month is not None
            or self._hover_year is not None
        ):
            self._hover_key = None
            self._hover_date = None
            self._hover_month = None
            self._hover_year = None
            self.update()
        super().leaveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            kind, payload = self._find_hit(event.position())
            if kind == "shortcut":
                self._click_shortcut(self._shortcut_rects[payload][0])
                event.accept()
                return
            if kind == "nav":
                self._navigate(-1 if str(payload).startswith("prev") else 1)
                event.accept()
                return
            if kind == "header":
                self._click_header(str(payload))
                event.accept()
                return
            if kind == "footer":
                self._click_footer(str(payload))
                event.accept()
                return
            if kind == "cell":
                self._click_date(payload)
                event.accept()
                return
            if kind == "month":
                self._click_month(int(payload))
                event.accept()
                return
            if kind == "year":
                self._click_year(int(payload))
                event.accept()
                return
        super().mouseReleaseEvent(event)

    def keyPressEvent(self, event) -> None:  # noqa: N802
        key = event.key()
        mods = event.modifiers()
        if key == Qt.Key.Key_Escape:
            self.close_overlay()
            event.accept()
            return
        if key in (Qt.Key.Key_Return, Qt.Key.Key_Enter):
            self._select_active()
            event.accept()
            return
        if self._view_mode == "date":
            if key == Qt.Key.Key_Left:
                self._move_active_days(-1)
            elif key == Qt.Key.Key_Right:
                self._move_active_days(1)
            elif key == Qt.Key.Key_Up:
                self._move_active_days(-7)
            elif key == Qt.Key.Key_Down:
                self._move_active_days(7)
            elif key == Qt.Key.Key_PageUp:
                self._page_active_months(-12 if mods & Qt.KeyboardModifier.ShiftModifier else -1)
            elif key == Qt.Key.Key_PageDown:
                self._page_active_months(12 if mods & Qt.KeyboardModifier.ShiftModifier else 1)
            else:
                super().keyPressEvent(event)
                return
            event.accept()
            return
        if self._view_mode == "month":
            if key == Qt.Key.Key_Left:
                self._move_active_months(-1)
            elif key == Qt.Key.Key_Right:
                self._move_active_months(1)
            elif key == Qt.Key.Key_Up:
                self._move_active_months(-3)
            elif key == Qt.Key.Key_Down:
                self._move_active_months(3)
            elif key == Qt.Key.Key_PageUp:
                self._move_active_months(-12)
            elif key == Qt.Key.Key_PageDown:
                self._move_active_months(12)
            else:
                super().keyPressEvent(event)
                return
            event.accept()
            return
        if key == Qt.Key.Key_Left:
            self._move_active_years(-1)
        elif key == Qt.Key.Key_Right:
            self._move_active_years(1)
        elif key == Qt.Key.Key_Up:
            self._move_active_years(-5)
        elif key == Qt.Key.Key_Down:
            self._move_active_years(5)
        elif key == Qt.Key.Key_PageUp:
            self._move_active_years(-10)
        elif key == Qt.Key.Key_PageDown:
            self._move_active_years(10)
        else:
            super().keyPressEvent(event)
            return
        event.accept()

    def _move_active_days(self, days: int) -> None:
        new_day = self._active_date + _dt.timedelta(days=days)
        self._active_date = new_day
        if (new_day.year, new_day.month) not in self._displayed_months():
            self._view_year, self._view_month = new_day.year, new_day.month
        self.update()

    def _page_active_months(self, delta: int) -> None:
        base = self._active_date
        year, month = _add_months(base.year, base.month, delta)
        days = _days_in_month(year, month)
        self._active_date = _dt.date(year, month, min(base.day, days))
        self._view_year, self._view_month = year, month
        self.update()

    def _move_active_months(self, delta: int) -> None:
        base = self._active_date
        year, month = _add_months(base.year, base.month, delta)
        self._active_date = _dt.date(year, month, 1)
        self._view_year = year
        self._view_mode = "month"
        self.update()

    def _move_active_years(self, delta: int) -> None:
        year = max(1, min(9999, self._active_date.year + delta))
        self._active_date = _dt.date(year, 1, 1)
        self._view_year = (year // 10) * 10
        self.update()

    # -- 绘制 -------------------------------------------------------------
    def paint_body(self, painter: QPainter, content: QRectF) -> None:
        self._reset_hits()
        self._paint_shortcuts(painter, content)
        cal_left = content.left() + self._shortcut_area_width()
        cal_width = max(10.0, content.right() - cal_left)
        footer_top = content.bottom() - self._footer_block_height()
        if self._show_time_section():
            self._paint_date_view(painter, content, cal_left, cal_width)
            self._paint_time_section(painter, cal_left, footer_top)
        else:
            for edit in self._time_edits:
                edit.hide()
            if self._view_mode == "date":
                self._paint_date_view(painter, content, cal_left, cal_width)
            elif self._view_mode == "month":
                self._paint_month_view(painter, content, cal_left, cal_width)
            else:
                self._paint_year_view(painter, content, cal_left, cal_width)
        self._paint_footer(painter, content, cal_left)

    def _paint_shortcuts(self, painter: QPainter, content: QRectF) -> None:
        shortcuts = self._owner.shortcuts
        if not shortcuts:
            return
        pad = self.token("ElDatePickerShortcutPanelPadding")
        margin = self.token("ElDatePickerShortcutPanelMargin")
        border = self.token("ElDatePickerShortcutPanelBorderThickness")
        area_width = self._shortcut_area_width()
        panel_width = area_width - margin[2]
        panel_rect = QRectF(content.left(), content.top(), panel_width, content.height())
        sep_width = border[2]
        if sep_width > 0:
            sep_x = panel_rect.right() - sep_width / 2.0
            pen = QPen(to_qcolor(self.color("BorderLight")))
            pen.setWidthF(sep_width)
            painter.setPen(pen)
            painter.drawLine(
                QPointF(sep_x, content.top()),
                QPointF(sep_x, content.bottom()),
            )
        font = self.make_font("ElDatePickerShortcutFontSize", 400)
        metrics = QFontMetricsF(font)
        padding = self.token("ElDatePickerShortcutPadding")
        item_margin = self.token("ElDatePickerShortcutMargin")
        radius = float(self.token("ElDatePickerShortcutRadius"))
        button_width = float(self.token("ElDatePickerShortcutWidth"))
        x = panel_rect.left() + pad[0]
        y = content.top() + pad[1]
        painter.save()
        painter.setClipRect(panel_rect)
        for index, shortcut in enumerate(shortcuts):
            button_h = metrics.height() + padding[1] + padding[3]
            slot_top = y + item_margin[1]
            rect = QRectF(x, slot_top, button_width, button_h)
            hovered = self._hover_key == f"shortcut:{index}"
            if hovered:
                paint_box(painter, rect, bg=self.color("FillLight"), radius=radius)
            text_rect = QRectF(
                rect.left() + padding[0],
                rect.top(),
                max(0.0, rect.width() - padding[0] - padding[2]),
                rect.height(),
            )
            draw_text(
                painter,
                text_rect,
                shortcut.label,
                font,
                self.color("Primary" if hovered else "TextRegular"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
            self._shortcut_rects.append((shortcut, rect))
            y += button_h + item_margin[1] + item_margin[3]
        painter.restore()

    def _paint_date_view(self, painter: QPainter, content: QRectF, cal_left: float, cal_width: float) -> None:
        header_h = float(self.token("ElDatePickerHeaderHeight"))
        week_h = float(self.token("ElDatePickerWeekHeight"))
        _margin, _cell_h, row_h = self._date_cell_metrics()
        top = content.top()
        grid_top = top + header_h + week_h
        if self._two_month():
            gap = self.token("ElDatePickerPanelGap")[0]
            col_width = max(10.0, (cal_width - gap) / 2.0)
            next_year, next_month = self._next_month_tuple()
            columns = [
                (cal_left, col_width, self._view_year, self._view_month, 0),
                (cal_left + col_width + gap, col_width, next_year, next_month, 1),
            ]
        else:
            columns = [(cal_left, cal_width, self._view_year, self._view_month, 0)]
        for x, width, year, month, index in columns:
            header_rect = QRectF(x, top, width, header_h)
            self._paint_header(painter, header_rect, year, month, index, show_month=True)
            week_rect = QRectF(x, top + header_h, width, week_h)
            self._paint_week_header(painter, week_rect)
            self._paint_date_grid(painter, x, width, grid_top, year, month, row_h)

    def _paint_week_header(self, painter: QPainter, rect: QRectF) -> None:
        raw = self._locale_text("el.datepicker.weekdays", "日,一,二,三,四,五,六")
        labels = [part.strip() for part in raw.split(",")]
        if len(labels) < 7:
            labels = ["日", "一", "二", "三", "四", "五", "六"]
        first = self._owner.first_day_of_week
        font = self.make_font("ElDatePickerWeekFontSize", 400)
        col_width = rect.width() / 7.0
        for index in range(7):
            label = labels[(first + index) % 7]
            cell = QRectF(rect.left() + index * col_width, rect.top(), col_width, rect.height())
            draw_text(
                painter,
                cell,
                label,
                font,
                self.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignCenter,
            )

    def _paint_header(self, painter: QPainter, rect: QRectF, year: int, month: int, index: int, *, show_month: bool) -> None:
        header_h = rect.height()
        btn_pad = self.token("ElDatePickerHeaderButtonPadding")
        gap = self.token("ElDatePickerHeaderGap")[0]
        icon_size = float(self.token("ElDatePickerIconSize"))
        font = self.make_font(
            "ElDatePickerHeaderFontSize",
            int(self.token("ElDatePickerHeaderFontWeight")),
        )
        metrics = QFontMetricsF(font)
        radius = float(self.token("ElDatePickerCellRadius"))
        nav_w = icon_size + btn_pad[0] + btn_pad[2]
        nav_h = icon_size + btn_pad[1] + btn_pad[3]
        nav_y = rect.top() + (header_h - nav_h) / 2.0
        prev_rect = QRectF(rect.left(), nav_y, nav_w, nav_h)
        next_rect = QRectF(rect.right() - nav_w, nav_y, nav_w, nav_h)
        prev_key = f"prev_{index}"
        next_key = f"next_{index}"
        for key, box in ((prev_key, prev_rect), (next_key, next_rect)):
            if self._hover_key == f"nav:{key}":
                paint_box(painter, box, bg=self.color("FillLight"), radius=radius)
        for box, icon in ((prev_rect, "arrow-left"), (next_rect, "arrow-right")):
            icon_rect = QRectF(
                box.center().x() - icon_size / 2.0,
                box.center().y() - icon_size / 2.0,
                icon_size,
                icon_size,
            )
            ElIcons.paint(painter, icon_rect, icon, self.color("TextRegular"))
        self._nav_rects[prev_key] = prev_rect
        self._nav_rects[next_key] = next_rect
        if self._view_mode == "year":
            decade = (self._view_year // 10) * 10
            title = f"{decade} - {decade + 9}"
            draw_text(
                painter,
                rect,
                title,
                font,
                self.color("TextRegular"),
                align=Qt.AlignmentFlag.AlignCenter,
            )
            return
        year_text = self._header_year_label(year)
        month_text = self._month_label(month) if show_month else ""
        year_w = metrics.horizontalAdvance(year_text) + btn_pad[0] + btn_pad[2]
        month_w = (
            metrics.horizontalAdvance(month_text) + btn_pad[0] + btn_pad[2]
            if month_text
            else 0.0
        )
        group_w = year_w + (gap + month_w if month_text else 0.0)
        max_center_left = min(prev_rect.right(), next_rect.left())
        group_x = rect.left() + max(nav_w, (rect.width() - group_w) / 2.0)
        if group_x + group_w > max_center_left:
            group_x = max(rect.left() + nav_w, max_center_left - group_w)
        btn_h = metrics.height() + btn_pad[1] + btn_pad[3]
        btn_y = rect.top() + (header_h - btn_h) / 2.0
        year_rect = QRectF(group_x, btn_y, year_w, btn_h)
        year_key = f"year_{index}"
        if self._hover_key == f"header:{year_key}":
            paint_box(painter, year_rect, bg=self.color("FillLight"), radius=radius)
        draw_text(
            painter,
            year_rect,
            year_text,
            font,
            self.color("TextRegular"),
            align=Qt.AlignmentFlag.AlignCenter,
        )
        self._header_rects[year_key] = year_rect
        if month_text:
            month_rect = QRectF(group_x + year_w + gap, btn_y, month_w, btn_h)
            month_key = f"month_{index}"
            if self._hover_key == f"header:{month_key}":
                paint_box(painter, month_rect, bg=self.color("FillLight"), radius=radius)
            draw_text(
                painter,
                month_rect,
                month_text,
                font,
                self.color("TextRegular"),
                align=Qt.AlignmentFlag.AlignCenter,
            )
            self._header_rects[month_key] = month_rect

    def _paint_date_grid(self, painter: QPainter, x: float, width: float, top: float, year: int, month: int, row_h: float) -> None:
        margin, _cell_h, _row_h = self._date_cell_metrics()
        first = _dt.date(year, month, 1)
        first_sun0 = (first.weekday() + 1) % 7
        offset = (first_sun0 - self._owner.first_day_of_week) % 7
        grid_start = first - _dt.timedelta(days=offset)
        col_width = width / 7.0
        cell_font = self.make_font("ElDatePickerCellFontSize", 400)
        bold_weight = int(self.token("ElDatePickerHeaderFontWeight"))
        bold_font = self.make_font("ElDatePickerCellFontSize", bold_weight)
        radius = float(self.token("ElDatePickerCellRadius"))
        border_width = float(self.token("ElDatePickerBorderWidth")[0])
        today = _dt.date.today()
        range_start, range_end = self._range_bounds()
        single_selected = None if self._is_range() else self._pending_date
        for row in range(6):
            for col in range(7):
                day = grid_start + _dt.timedelta(days=row * 7 + col)
                slot = QRectF(
                    x + col * col_width,
                    top + row * row_h,
                    col_width,
                    row_h,
                )
                cell = slot.adjusted(margin[0], margin[1], -margin[2], -margin[3])
                in_month = day.month == month and day.year == year
                self._cell_rects.append((day, cell, in_month))
                disabled = self._owner._is_date_disabled(day)
                is_start = range_start is not None and day == range_start
                is_end = range_end is not None and day == range_end
                is_endpoint = (
                    (single_selected is not None and day == single_selected)
                    or (self._is_range() and (is_start or is_end))
                )
                in_range = (
                    self._is_range()
                    and range_start is not None
                    and range_end is not None
                    and range_start < day < range_end
                )
                hovered = (
                    self._hover_key == "cell"
                    and self._hover_date == day
                    and not disabled
                )
                bg = None
                fg = self.color("TextRegular")
                weight = 400
                if is_endpoint:
                    bg = self.color("Primary")
                    fg = self.color("White")
                elif in_range:
                    bg = self.color("PrimaryLight9")
                    fg = self.color("Primary")
                elif hovered:
                    bg = self.color("FillLight")
                if day == today and not is_endpoint and not in_range:
                    fg = self.color("Primary")
                    weight = bold_weight
                if disabled:
                    fg = self.color("TextDisabled")
                elif not in_month and not is_endpoint and not in_range and day != today:
                    fg = self.color("TextPlaceholder")
                if bg is not None:
                    paint_box(painter, cell, bg=bg, radius=radius)
                if (
                    day == self._active_date
                    and self.hasFocus()
                    and not is_endpoint
                ):
                    paint_box(
                        painter,
                        cell,
                        border=self.color("Primary"),
                        border_width=border_width,
                        radius=radius,
                    )
                font = bold_font if weight == bold_weight else cell_font
                draw_text(
                    painter,
                    cell,
                    str(day.day),
                    font,
                    fg,
                    align=Qt.AlignmentFlag.AlignCenter,
                )

    def _paint_month_view(self, painter: QPainter, content: QRectF, cal_left: float, cal_width: float) -> None:
        header_h = float(self.token("ElDatePickerHeaderHeight"))
        self._paint_header(
            painter,
            QRectF(cal_left, content.top(), cal_width, header_h),
            self._view_year,
            self._view_month,
            0,
            show_month=False,
        )
        margin, _cell_h, row_h = self._date_cell_metrics()
        min_cell_w = float(self.token("ElDatePickerMonthCellWidth"))
        cell_w = max(min_cell_w, cal_width / 3.0)
        if cell_w * 3.0 > cal_width:
            cell_w = cal_width / 3.0
        grid_x = cal_left + (cal_width - cell_w * 3.0) / 2.0
        grid_top = content.top() + header_h
        cell_font = self.make_font("ElDatePickerCellFontSize", 400)
        bold_weight = int(self.token("ElDatePickerHeaderFontWeight"))
        bold_font = self.make_font("ElDatePickerCellFontSize", bold_weight)
        radius = float(self.token("ElDatePickerCellRadius"))
        border_width = float(self.token("ElDatePickerBorderWidth")[0])
        today = _dt.date.today()
        today_key = (today.year, today.month)
        single_month = None
        if not self._is_range():
            raw = self._pending_date or self._owner.value
            if isinstance(raw, _dt.datetime):
                raw = raw.date()
            if isinstance(raw, _dt.date) and raw.year == self._view_year:
                single_month = raw.month
        start_day, end_day = self._range_bounds()
        start_key = (start_day.year, start_day.month) if start_day is not None else None
        end_key = (end_day.year, end_day.month) if end_day is not None else None
        ptype = self._ptype()
        for month in range(1, 13):
            index = month - 1
            row = index // 3
            col = index % 3
            slot = QRectF(
                grid_x + col * cell_w,
                grid_top + row * row_h,
                cell_w,
                row_h,
            )
            cell = slot.adjusted(margin[0], margin[1], -margin[2], -margin[3])
            self._month_rects.append((month, cell))
            key = (self._view_year, month)
            is_endpoint = (
                single_month == month
                or (self._is_range() and key in (start_key, end_key))
            )
            in_range = (
                self._is_range()
                and start_key is not None
                and end_key is not None
                and start_key < key < end_key
            )
            hovered = self._hover_key == "month" and self._hover_month == month
            disabled = ptype in ("Month", "MonthRange") and self._owner._is_date_disabled(
                _dt.date(self._view_year, month, 1)
            )
            bg = None
            fg = self.color("TextRegular")
            weight = 400
            if is_endpoint:
                bg = self.color("Primary")
                fg = self.color("White")
            elif in_range:
                bg = self.color("PrimaryLight9")
                fg = self.color("Primary")
            elif hovered:
                bg = self.color("FillLight")
            if key == today_key:
                if not is_endpoint and not in_range:
                    fg = self.color("Primary")
                    weight = bold_weight
            if disabled:
                fg = self.color("TextDisabled")
            if bg is not None:
                paint_box(painter, cell, bg=bg, radius=radius)
            if (
                self._view_mode == "month"
                and self._active_date.year == self._view_year
                and self._active_date.month == month
                and self.hasFocus()
                and not is_endpoint
            ):
                paint_box(
                    painter,
                    cell,
                    border=self.color("Primary"),
                    border_width=border_width,
                    radius=radius,
                )
            font = bold_font if weight == bold_weight else cell_font
            draw_text(
                painter,
                cell,
                self._month_label(month),
                font,
                fg,
                align=Qt.AlignmentFlag.AlignCenter,
            )

    def _paint_year_view(self, painter: QPainter, content: QRectF, cal_left: float, cal_width: float) -> None:
        header_h = float(self.token("ElDatePickerHeaderHeight"))
        self._paint_header(
            painter,
            QRectF(cal_left, content.top(), cal_width, header_h),
            self._view_year,
            self._view_month,
            0,
            show_month=False,
        )
        margin, _cell_h, row_h = self._date_cell_metrics()
        decade = (self._view_year // 10) * 10
        min_cell_w = float(self.token("ElDatePickerYearCellWidth"))
        cell_w = max(min_cell_w, cal_width / 5.0)
        if cell_w * 5.0 > cal_width:
            cell_w = cal_width / 5.0
        grid_x = cal_left + (cal_width - cell_w * 5.0) / 2.0
        grid_top = content.top() + header_h
        cell_font = self.make_font("ElDatePickerCellFontSize", 400)
        bold_weight = int(self.token("ElDatePickerHeaderFontWeight"))
        bold_font = self.make_font("ElDatePickerCellFontSize", bold_weight)
        radius = float(self.token("ElDatePickerCellRadius"))
        border_width = float(self.token("ElDatePickerBorderWidth")[0])
        today_year = _dt.date.today().year
        single_year = None
        if not self._is_range():
            raw = self._pending_date or self._owner.value
            if isinstance(raw, _dt.datetime):
                raw = raw.date()
            if isinstance(raw, _dt.date):
                single_year = raw.year
        start_day, end_day = self._range_bounds()
        start_year = start_day.year if start_day is not None else None
        end_year = end_day.year if end_day is not None else None
        ptype = self._ptype()
        for offset in range(10):
            year = decade + offset
            row = offset // 5
            col = offset % 5
            slot = QRectF(
                grid_x + col * cell_w,
                grid_top + row * row_h,
                cell_w,
                row_h,
            )
            cell = slot.adjusted(margin[0], margin[1], -margin[2], -margin[3])
            self._year_rects.append((year, cell))
            is_endpoint = (
                single_year == year
                or (self._is_range() and year in (start_year, end_year))
            )
            in_range = (
                self._is_range()
                and start_year is not None
                and end_year is not None
                and start_year < year < end_year
            )
            hovered = self._hover_key == "year" and self._hover_year == year
            disabled = ptype == "Year" and self._owner._is_date_disabled(
                _dt.date(year, 1, 1)
            )
            bg = None
            fg = self.color("TextRegular")
            weight = 400
            if is_endpoint:
                bg = self.color("Primary")
                fg = self.color("White")
            elif in_range:
                bg = self.color("PrimaryLight9")
                fg = self.color("Primary")
            elif hovered:
                bg = self.color("FillLight")
            if year == today_year and not is_endpoint and not in_range:
                fg = self.color("Primary")
                weight = bold_weight
            if disabled:
                fg = self.color("TextDisabled")
            if bg is not None:
                paint_box(painter, cell, bg=bg, radius=radius)
            if (
                self._view_mode == "year"
                and self._active_date.year == year
                and self.hasFocus()
                and not is_endpoint
            ):
                paint_box(
                    painter,
                    cell,
                    border=self.color("Primary"),
                    border_width=border_width,
                    radius=radius,
                )
            font = bold_font if weight == bold_weight else cell_font
            draw_text(
                painter,
                cell,
                str(year),
                font,
                fg,
                align=Qt.AlignmentFlag.AlignCenter,
            )

    def _paint_time_section(self, painter: QPainter, cal_left: float, footer_top: float) -> None:
        row_margin = self.token("ElDatePickerTimeRowMargin")
        input_h = float(self.token("ElDatePickerTimeInputHeight"))
        input_w = float(self.token("ElDatePickerTimeInputWidth"))
        gap = self.token("ElDatePickerTimeInputGap")[0]
        input_pad = self.token("ElDatePickerTimeInputPadding")
        radius = float(self.token("ElDatePickerTimeInputRadius"))
        label_margin = self.token("ElDatePickerTimeLabelMargin")
        border_width = float(self.token("ElDatePickerBorderWidth")[0])
        y = footer_top - row_margin[3] - input_h
        label_font = self.make_font("ElDatePickerCellFontSize", 400)
        label = self._locale_text("el.datepicker.time", "时间")
        label_w = QFontMetricsF(label_font).horizontalAdvance(label) + label_margin[2]
        draw_text(
            painter,
            QRectF(cal_left + label_margin[0], y, label_w, input_h),
            label,
            label_font,
            self.color("TextSecondary"),
            align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
        )
        x = cal_left + label_margin[0] + label_w
        input_font = self.make_font("ElDatePickerTimeInputFontSize", 400)
        metrics = QFontMetricsF(input_font)
        line_h = max(1, int(round(metrics.height())))
        for index, edit in enumerate(self._time_edits):
            box = QRectF(x, y, input_w, input_h)
            focused = edit.hasFocus() or self._focused_time_edit is edit
            paint_box(
                painter,
                box,
                bg=self.color("BgBase"),
                border=self.color("Primary" if focused else "Border"),
                border_width=border_width,
                radius=radius,
            )
            if not edit.isVisible():
                edit.show()
            line_left = box.left() + input_pad[0]
            line_width = max(1.0, box.width() - input_pad[0] - input_pad[2])
            line_top = box.center().y() - line_h / 2.0
            target = QRectF(line_left, line_top, line_width, line_h).toRect()
            if edit.geometry() != target:
                edit.setGeometry(target)
            x += input_w + gap

    def _paint_footer(self, painter: QPainter, content: QRectF, left: float) -> None:
        footer_pad = self.token("ElDatePickerFooterPadding")
        footer_h = float(self.token("ElDatePickerFooterHeight"))
        btn_pad = self.token("ElDatePickerFooterButtonPadding")
        gap = self.token("ElDatePickerFooterGap")[0]
        font = self.make_font("ElDatePickerFooterFontSize", 400)
        metrics = QFontMetricsF(font)
        y = content.bottom() - footer_pad[3] - footer_h
        x = left + footer_pad[0]
        buttons = [("today", self._locale_text("el.common.today", "今天"))]
        if self._is_datetime():
            buttons.append(("now", self._locale_text("el.common.now", "此刻")))
        for kind, label in buttons:
            width = metrics.horizontalAdvance(label) + btn_pad[0] + btn_pad[2]
            rect = QRectF(x, y, width, footer_h)
            if self._hover_key == f"footer:{kind}":
                paint_box(
                    painter,
                    rect,
                    bg=self.color("FillLight"),
                    radius=float(self.token("ElDatePickerCellRadius")),
                )
            draw_text(
                painter,
                QRectF(
                    rect.left() + btn_pad[0],
                    rect.top(),
                    max(0.0, rect.width() - btn_pad[0] - btn_pad[2]),
                    rect.height(),
                ),
                label,
                font,
                self.color("Primary"),
                align=Qt.AlignmentFlag.AlignCenter,
            )
            self._footer_rects[kind] = rect
            x = rect.right() + gap


# ── ElTimePicker ─────────────────────────────────────────────────────────────


class ElTimePicker(ElWidget):
    """时间选择器（对应 ``ElTimePicker``）：值为 ``datetime.time``，下拉三列时/分/秒。"""

    changed = ElSignal()
    cleared = ElSignal()
    visible_changed = ElSignal()

    def __init__(
        self,
        value=None,
        *,
        placeholder: str | None = None,
        clearable: bool = False,
        disabled: bool = False,
        format: str | None = None,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._placeholder = placeholder
        self._clearable = bool(clearable)
        self._format = str(format) if format else "HH:mm:ss"
        self._value: _dt.time | None = _parse_time_value(value)
        self._hover_clear = False
        self._focused = False
        self._visible_flag = False
        self._hit: dict[str, QRectF] = {}
        self._panel: "_TimePanel | None" = None
        self.setFocusPolicy(Qt.FocusPolicy.StrongFocus)
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Fixed)
        self.setCursor(Qt.CursorShape.PointingHandCursor)
        self.setEnabled(not bool(disabled))

    # -- 属性 -------------------------------------------------------------
    @property
    def value(self) -> _dt.time | None:
        """当前时间（``datetime.time``），未选择时为 ``None``。"""
        return self._value

    @value.setter
    def value(self, val) -> None:
        self.set_value(val, emit=False)

    def set_value(self, val, *, emit: bool = False) -> None:
        """程序赋值（默认不发 ``changed``；``emit=True`` 时在值变化后触发）。"""
        new_value = _parse_time_value(val)
        changed = new_value != self._value
        self._value = new_value
        self._refresh()
        if emit and changed:
            self.changed.emit(self.value)

    @property
    def string_value(self) -> str:
        """按 ``format`` 格式化后的时间字符串；无值时为空字符串。"""
        return _format_time_value(self._value, self._format)

    @string_value.setter
    def string_value(self, value) -> None:
        self.set_value(value, emit=False)

    @property
    def display_text(self) -> str:
        return self.string_value

    @property
    def placeholder(self) -> str:
        if self._placeholder is not None:
            return self._placeholder
        return self.locale().text("el.timepicker.placeholder", "请选择时间")

    @placeholder.setter
    def placeholder(self, value: str | None) -> None:
        self._placeholder = value
        self._refresh()

    @property
    def clearable(self) -> bool:
        return self._clearable

    @clearable.setter
    def clearable(self, value: bool) -> None:
        self._clearable = bool(value)
        self._refresh()

    @property
    def format(self) -> str:
        return self._format

    @format.setter
    def format(self, value: str | None) -> None:
        self._format = str(value) if value else "HH:mm:ss"
        self._refresh()

    @property
    def disabled(self) -> bool:
        return not self.isEnabled()

    @disabled.setter
    def disabled(self, value: bool) -> None:
        self.setEnabled(not bool(value))
        if not self.isEnabled():
            self.close_panel()

    @property
    def has_value(self) -> bool:
        return self._value is not None

    def clear(self) -> None:
        """清空时间并触发 ``cleared`` 与 ``changed(None)``。"""
        if self._value is None:
            return
        self.close_panel()
        self._value = None
        self._refresh()
        self.cleared.emit()
        self.changed.emit(None)

    # -- 尺寸 / 度量 ------------------------------------------------------
    def _font(self):
        return self.make_font(f"ElTimePickerFontSize{self.size_variant}", 400)

    def _height(self) -> float:
        return float(self.token(f"ElTimePickerHeight{self.size_variant}"))

    def _padding(self):
        return self.token(f"ElTimePickerPadding{self.size_variant}")

    def _metrics(self) -> dict:
        font = self._font()
        metrics = QFontMetricsF(font)
        pad = self._padding()
        icon_size = float(self.token("ElTimePickerIconSize"))
        icon_gap = float(self.token("ElTimePickerIconGap")[0])
        clear_size = float(self.token("ElTimePickerClearBoxSize"))
        show_clear = bool(self._clearable and self.has_value and self.isEnabled())
        return {
            "font": font,
            "metrics": metrics,
            "pad": pad,
            "icon_size": icon_size,
            "icon_gap": icon_gap,
            "clear_size": clear_size,
            "show_clear": show_clear,
            "prefix_w": icon_size + icon_gap,
            "suffix_w": clear_size if show_clear else 0.0,
            "height": max(self._height(), metrics.height() + pad[1] + pad[3]),
        }

    def sizeHint(self) -> QSize:  # noqa: N802
        return QSize(180, int(round(self._height())))

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        return QSize(80, int(round(self._height())))

    # -- 面板 -------------------------------------------------------------
    @property
    def is_panel_open(self) -> bool:
        return self._panel is not None and self._panel.is_open

    is_dropdown_open = is_panel_open

    def _ensure_panel(self) -> "_TimePanel":
        if self._panel is None:
            panel = _TimePanel(self)
            panel.closed.connect(self._on_panel_closed)
            self._panel = panel
        return self._panel

    def open_panel(self) -> None:
        """打开时间选择面板。"""
        if not self.isEnabled() or self.is_panel_open:
            return
        panel = self._ensure_panel()
        panel.prepare_open()
        panel.show_at(self)
        self._visible_flag = True
        panel.setFocus(Qt.FocusReason.PopupFocusReason)
        panel.raise_()
        self.visible_changed.emit(True)
        self._refresh()

    def close_panel(self) -> None:
        """关闭时间选择面板。"""
        if self._panel is not None and self._panel.is_open:
            self._panel.close_overlay()
        elif self._visible_flag:
            self._on_panel_closed()

    def toggle_panel(self) -> None:
        if self.is_panel_open:
            self.close_panel()
        else:
            self.open_panel()

    def _on_panel_closed(self) -> None:
        was_open = self._visible_flag
        self._visible_flag = False
        if was_open:
            self.visible_changed.emit(False)
        self._refresh()

    def _apply_user_value(self, value: _dt.time) -> None:
        self._value = value
        self._refresh()
        self.close_panel()
        self.changed.emit(self.value)

    # -- 刷新 / 事件 ------------------------------------------------------
    def _refresh(self) -> None:
        super()._refresh()

    def changeEvent(self, event) -> None:  # noqa: N802
        super().changeEvent(event)
        if event.type() == QEvent.Type.EnabledChange:
            if not self.isEnabled():
                self.close_panel()
            self._refresh()

    def focusInEvent(self, event) -> None:  # noqa: N802
        self._focused = True
        self.update()
        super().focusInEvent(event)

    def focusOutEvent(self, event) -> None:  # noqa: N802
        self._focused = False
        self.update()
        super().focusOutEvent(event)

    # -- 绘制 -------------------------------------------------------------
    def _border_color(self):
        if not self.isEnabled():
            return self.color("DisabledBorder")
        if self.is_panel_open or self._focused:
            return self.color("Primary")
        if self._hover:
            return self.color("TextDisabled")
        return self.color("Border")

    def _build_hit_regions(self, info: dict) -> dict[str, QRectF]:
        regions: dict[str, QRectF] = {"box": QRectF(self.rect())}
        if info["show_clear"]:
            cy = self.height() / 2.0
            size = info["clear_size"]
            x = self.width() - info["pad"][2] - size
            regions["clear"] = QRectF(x, cy - size / 2.0, size, size)
        return regions

    def paint_content(self, painter: QPainter) -> None:
        info = self._metrics()
        rect = QRectF(self.rect())
        radius = float(self.token("ElTimePickerRadius"))
        border_width = float(self.token("ElTimePickerBorderWidth")[0])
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
        pad = info["pad"]
        icon_size = info["icon_size"]
        icon_rect = QRectF(
            pad[0],
            (self.height() - icon_size) / 2.0,
            icon_size,
            icon_size,
        )
        ElIcons.paint(
            painter,
            icon_rect,
            "clock",
            self.color("TextDisabled" if not self.isEnabled() else "TextPlaceholder"),
        )
        left = pad[0] + info["prefix_w"]
        right = self.width() - pad[2] - info["suffix_w"]
        text_rect = QRectF(left, 0.0, max(0.0, right - left), float(self.height()))
        text = self.display_text
        if text:
            draw_text(
                painter,
                text_rect,
                text,
                info["font"],
                self.color("TextDisabled" if not self.isEnabled() else "TextRegular"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
        else:
            draw_text(
                painter,
                text_rect,
                self.placeholder,
                info["font"],
                self.color("TextPlaceholder"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
        if "clear" in self._hit:
            region = self._hit["clear"]
            clear_color = self.color("TextSecondary" if self._hover_clear else "TextPlaceholder")
            ElIcons.paint(painter, region.adjusted(3, 3, -3, -3), "circle-close-filled", clear_color)

    # -- 鼠标 / 键盘 ------------------------------------------------------
    def mousePressEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            if not self.isEnabled():
                event.accept()
                return
            pos = event.position()
            if "clear" in self._hit and self._hit["clear"].contains(pos):
                self.clear()
                event.accept()
                return
            self.setFocus()
            self.toggle_panel()
            event.accept()
            return
        super().mousePressEvent(event)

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

    def keyPressEvent(self, event) -> None:  # noqa: N802
        if not self.isEnabled():
            super().keyPressEvent(event)
            return
        key = event.key()
        if key == Qt.Key.Key_Escape:
            self.close_panel()
            event.accept()
            return
        if key in (Qt.Key.Key_Down, Qt.Key.Key_Return, Qt.Key.Key_Enter, Qt.Key.Key_Space):
            if not self.is_panel_open:
                self.open_panel()
            elif self._panel is not None:
                self._panel.keyPressEvent(event)
            event.accept()
            return
        if key == Qt.Key.Key_Delete and self._clearable and self.has_value:
            self.clear()
            event.accept()
            return
        if self.is_panel_open and self._panel is not None:
            self._panel.keyPressEvent(event)
            event.accept()
            return
        super().keyPressEvent(event)


class _TimePanel(ElOverlay):
    """ElTimePicker 的下拉面板：时 / 分 / 秒三列滚轮列表与 footer 按钮。"""

    def __init__(self, owner: ElTimePicker) -> None:
        super().__init__(
            placement=ElOverlayPlacement.BOTTOM_START,
            offset=float(ElTheme.token("ElTimePickerDropdownOffset")),
            show_arrow=False,
        )
        self._owner = owner
        self._padding_token = "ElTimePickerDropdownPadding"
        self._radius_token = "ElTimePickerRadius"
        self.setFocusPolicy(Qt.FocusPolicy.StrongFocus)
        self._hour = 0
        self._minute = 0
        self._second = 0
        self._active_column = 0
        self._scrolls = [0.0, 0.0, 0.0]
        self._hover_item: tuple[int, int] | None = None
        self._hover_footer: str | None = None
        self._column_rects: list[QRectF] = []
        self._footer_rects: dict[str, QRectF] = {}

    def _column_count(self, column: int) -> int:
        return 24 if column == 0 else 60

    def _selected_index(self, column: int) -> int:
        return [self._hour, self._minute, self._second][column]

    def _set_selected_index(self, column: int, value: int) -> None:
        if column == 0:
            self._hour = value
        elif column == 1:
            self._minute = value
        else:
            self._second = value

    # -- 尺寸 -------------------------------------------------------------
    def _footer_button_height(self) -> float:
        font = self.make_font("ElTimePickerFooterFontSize", 400)
        metrics = QFontMetricsF(font)
        pad = self.token("ElTimePickerFooterButtonPadding")
        return metrics.height() + pad[1] + pad[3]

    def _footer_block_height(self) -> float:
        pad = self.token("ElTimePickerFooterPadding")
        return pad[1] + self._footer_button_height() + pad[3]

    def _columns_width(self) -> float:
        col_w = float(self.token("ElTimePickerColumnWidth"))
        gap = float(self.token("ElSpacingXs"))
        return col_w * 3.0 + gap * 2.0

    def _desired_width(self) -> float | None:
        pad = self._content_padding()
        total = self._columns_width() + pad[0] + pad[2]
        return max(float(self._owner.width()), total)

    def body_size_hint(self) -> QSize:
        height = float(self.token("ElTimePickerColumnHeight")) + self._footer_block_height()
        return QSize(int(round(self._columns_width())), int(round(height)))

    # -- 打开状态 ---------------------------------------------------------
    def _item_height(self) -> float:
        return float(self.token("ElTimePickerItemHeight"))

    def _max_scroll(self, column: int) -> float:
        total = self._column_count(column) * self._item_height()
        view = float(self.token("ElTimePickerColumnHeight"))
        return max(0.0, total - view)

    def _center_column(self, column: int) -> None:
        item_h = self._item_height()
        view = float(self.token("ElTimePickerColumnHeight"))
        selected = self._selected_index(column)
        scroll = selected * item_h - (view - item_h) / 2.0
        self._scrolls[column] = max(0.0, min(self._max_scroll(column), scroll))

    def _clamp_column(self, column: int) -> None:
        self._scrolls[column] = max(0.0, min(self._max_scroll(column), self._scrolls[column]))

    def prepare_open(self) -> None:
        owner = self._owner
        value = owner.value
        if value is None:
            value = _dt.datetime.now().time().replace(microsecond=0)
        self._hour, self._minute, self._second = value.hour, value.minute, value.second
        self._active_column = 0
        self._hover_item = None
        self._hover_footer = None
        for column in range(3):
            self._center_column(column)
        self.updateGeometry()
        self.update()

    # -- 命中 / 操作 ------------------------------------------------------
    def _column_at(self, pos: QPointF) -> int:
        for index, rect in enumerate(self._column_rects):
            if rect.contains(pos):
                return index
        return -1

    def _item_at(self, pos: QPointF) -> tuple[int, int] | None:
        column = self._column_at(pos)
        if column < 0:
            return None
        rect = self._column_rects[column]
        item_h = self._item_height()
        local_y = pos.y() - rect.top() + self._scrolls[column]
        index = int(local_y // item_h)
        if 0 <= index < self._column_count(column):
            return (column, index)
        return None

    def _commit(self) -> None:
        value = _dt.time(self._hour, self._minute, self._second)
        self._owner._apply_user_value(value)

    def _click_footer(self, kind: str) -> None:
        if kind == "cancel":
            self.close_overlay()
            return
        if kind == "now":
            now = _dt.datetime.now().time().replace(microsecond=0)
            self._hour, self._minute, self._second = now.hour, now.minute, now.second
            for column in range(3):
                self._center_column(column)
            self._commit()
            return
        self._commit()

    # -- 鼠标 / 键盘 ------------------------------------------------------
    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        pos = event.position()
        hover_footer = None
        for kind, rect in self._footer_rects.items():
            if rect.contains(pos):
                hover_footer = kind
                break
        item = None if hover_footer is not None else self._item_at(pos)
        if hover_footer != self._hover_footer or item != self._hover_item:
            self._hover_footer = hover_footer
            self._hover_item = item
            self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_item is not None or self._hover_footer is not None:
            self._hover_item = None
            self._hover_footer = None
            self.update()
        super().leaveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            pos = event.position()
            for kind, rect in self._footer_rects.items():
                if rect.contains(pos):
                    self._click_footer(kind)
                    event.accept()
                    return
            item = self._item_at(pos)
            if item is not None:
                column, index = item
                self._active_column = column
                self._set_selected_index(column, index)
                self.update()
                event.accept()
                return
        super().mouseReleaseEvent(event)

    def wheelEvent(self, event) -> None:  # noqa: N802
        column = self._column_at(event.position())
        if column >= 0:
            steps = -event.angleDelta().y() / 120.0
            if steps:
                self._scrolls[column] += steps * self._item_height()
                self._clamp_column(column)
                self._hover_item = self._item_at(event.position())
                self.update()
            event.accept()
            return
        super().wheelEvent(event)

    def keyPressEvent(self, event) -> None:  # noqa: N802
        key = event.key()
        if key == Qt.Key.Key_Escape:
            self.close_overlay()
            event.accept()
            return
        if key in (Qt.Key.Key_Return, Qt.Key.Key_Enter):
            self._commit()
            event.accept()
            return
        if key == Qt.Key.Key_Left:
            self._active_column = max(0, self._active_column - 1)
            event.accept()
            return
        if key == Qt.Key.Key_Right:
            self._active_column = min(2, self._active_column + 1)
            event.accept()
            return
        if key in (Qt.Key.Key_Up, Qt.Key.Key_Down):
            delta = 1 if key == Qt.Key.Key_Down else -1
            column = self._active_column
            count = self._column_count(column)
            value = (self._selected_index(column) + delta) % count
            self._set_selected_index(column, value)
            self._center_column(column)
            self.update()
            event.accept()
            return
        super().keyPressEvent(event)

    # -- 绘制 -------------------------------------------------------------
    def _paint_column(self, painter: QPainter, column: int, rect: QRectF) -> None:
        item_h = self._item_height()
        radius = float(self.token("ElTimePickerItemRadius"))
        font = self.make_font("ElTimePickerItemFontSize", 400)
        selected_font = self.make_font(
            "ElTimePickerItemFontSize",
            int(self.token("ElTimePickerSelectedFontWeight")),
        )
        selected = self._selected_index(column)
        count = self._column_count(column)
        scroll = self._scrolls[column]
        painter.save()
        painter.setClipRect(rect)
        for index in range(count):
            y = rect.top() + index * item_h - scroll
            if y + item_h <= rect.top() or y >= rect.bottom():
                continue
            item_rect = QRectF(rect.left(), y, rect.width(), item_h)
            is_selected = index == selected
            hovered = self._hover_item == (column, index)
            if is_selected:
                paint_box(painter, item_rect, bg=self.color("Fill"), radius=radius)
            elif hovered:
                paint_box(painter, item_rect, bg=self.color("FillLight"), radius=radius)
            draw_text(
                painter,
                item_rect,
                f"{index:02d}",
                selected_font if is_selected else font,
                self.color("Primary" if is_selected else "TextRegular"),
                align=Qt.AlignmentFlag.AlignCenter,
            )
        painter.restore()

    def _paint_footer(self, painter: QPainter, content: QRectF) -> None:
        pad = self.token("ElTimePickerFooterPadding")
        btn_pad = self.token("ElTimePickerFooterButtonPadding")
        font = self.make_font("ElTimePickerFooterFontSize", 400)
        metrics = QFontMetricsF(font)
        btn_h = metrics.height() + btn_pad[1] + btn_pad[3]
        y = content.bottom() - pad[3] - btn_h
        gap = float(self.token("ElSpacingXs"))
        labels = {
            "now": self.locale().text("el.common.now", "此刻"),
            "cancel": self.locale().text("el.common.cancel", "取消"),
            "confirm": self.locale().text("el.common.confirm", "确定"),
        }
        widths = {
            kind: metrics.horizontalAdvance(label) + btn_pad[0] + btn_pad[2]
            for kind, label in labels.items()
        }
        positions: dict[str, QRectF] = {}
        positions["now"] = QRectF(content.left(), y, widths["now"], btn_h)
        confirm_x = content.right() - widths["confirm"]
        positions["confirm"] = QRectF(confirm_x, y, widths["confirm"], btn_h)
        cancel_x = confirm_x - gap - widths["cancel"]
        positions["cancel"] = QRectF(cancel_x, y, widths["cancel"], btn_h)
        for kind in ("now", "cancel", "confirm"):
            rect = positions[kind]
            self._footer_rects[kind] = rect
            if self._hover_footer == kind:
                paint_box(
                    painter,
                    rect,
                    bg=self.color("FillLight"),
                    radius=float(self.token("ElTimePickerItemRadius")),
                )
            draw_text(
                painter,
                QRectF(
                    rect.left() + btn_pad[0],
                    rect.top(),
                    max(0.0, rect.width() - btn_pad[0] - btn_pad[2]),
                    rect.height(),
                ),
                labels[kind],
                font,
                self.color("Primary" if kind in ("now", "confirm") else "TextRegular"),
                align=Qt.AlignmentFlag.AlignCenter,
            )

    def paint_body(self, painter: QPainter, content: QRectF) -> None:
        self._column_rects = []
        self._footer_rects = {}
        col_w = float(self.token("ElTimePickerColumnWidth"))
        col_h = float(self.token("ElTimePickerColumnHeight"))
        gap = float(self.token("ElSpacingXs"))
        x = content.left()
        for column in range(3):
            rect = QRectF(x, content.top(), col_w, col_h)
            self._column_rects.append(rect)
            self._paint_column(painter, column, rect)
            x += col_w + gap
        self._paint_footer(painter, content)


# ── ElTimeSelect ─────────────────────────────────────────────────────────────


class ElTimeSelect(ElWidget):
    """时间下拉选择（对应 ``ElTimeSelect``）：按 start/end/step 或 options 生成时间列表。"""

    changed = ElSignal()
    cleared = ElSignal()
    visible_changed = ElSignal()

    def __init__(
        self,
        value=None,
        *,
        start: str = "09:00",
        end: str = "18:00",
        step: str = "00:30",
        options: Iterable | None = None,
        placeholder: str | None = None,
        clearable: bool = False,
        disabled: bool = False,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._start = str(start)
        self._end = str(end)
        self._step = str(step)
        self._options_explicit = options is not None
        self._options: list[str] = []
        self._with_seconds = False
        self._placeholder = placeholder
        self._clearable = bool(clearable)
        self._focused = False
        self._hover_clear = False
        self._visible_flag = False
        self._hit: dict[str, QRectF] = {}
        self._dropdown: "_TimeSelectDropdown | None" = None
        self._value: str | None = None
        self.setFocusPolicy(Qt.FocusPolicy.StrongFocus)
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Fixed)
        self.setCursor(Qt.CursorShape.PointingHandCursor)
        if options is not None:
            self._apply_options([str(item) for item in options], explicit=True)
        else:
            self._regenerate_options()
        self._value = self._normalize_value(value)
        self.setEnabled(not bool(disabled))

    # -- 选项 -------------------------------------------------------------
    def _apply_options(self, items: list[str], *, explicit: bool) -> None:
        self._options = [str(item) for item in items]
        self._options_explicit = explicit
        if self._options:
            self._with_seconds = any(str(item).count(":") >= 2 for item in self._options)
        elif not explicit:
            self._with_seconds = False

    def _regenerate_options(self) -> None:
        start_t = _parse_time_value(self._start)
        end_t = _parse_time_value(self._end)
        step_t = _parse_time_value(self._step)
        if start_t is None or end_t is None or step_t is None:
            raise ValueError("start / end / step 需要 HH:mm 或 HH:mm:ss 格式")
        step_seconds = step_t.hour * 3600 + step_t.minute * 60 + step_t.second
        if step_seconds <= 0:
            raise ValueError("step 必须大于 0")
        with_seconds = any(
            str(item).count(":") >= 2 for item in (self._start, self._end, self._step)
        )
        self._with_seconds = with_seconds
        start_seconds = start_t.hour * 3600 + start_t.minute * 60 + start_t.second
        end_seconds = end_t.hour * 3600 + end_t.minute * 60 + end_t.second
        items: list[str] = []
        current = start_seconds
        while current <= end_seconds:
            hour = current // 3600
            minute = (current % 3600) // 60
            second = current % 60
            if with_seconds:
                items.append(f"{hour:02d}:{minute:02d}:{second:02d}")
            else:
                items.append(f"{hour:02d}:{minute:02d}")
            current += step_seconds
        if not items:
            items.append(
                f"{start_t.hour:02d}:{start_t.minute:02d}:{start_t.second:02d}"
                if with_seconds
                else f"{start_t.hour:02d}:{start_t.minute:02d}"
            )
        self._options = items

    @property
    def options(self) -> list[str]:
        return list(self._options)

    @options.setter
    def options(self, items: Iterable) -> None:
        self.set_options(items)

    def set_options(self, items: Iterable) -> None:
        """直接设置选项列表（字符串列表，如 ``["09:00", "09:30"]``）。"""
        self._apply_options([str(item) for item in (items or [])], explicit=True)
        self._value = self._normalize_value(self._value)
        if self._dropdown is not None and self._dropdown.is_open:
            self._dropdown.prepare_open()
            self._dropdown._reposition()
            self._dropdown.update()
        self._refresh()

    @property
    def start(self) -> str:
        return self._start

    @start.setter
    def start(self, value: str) -> None:
        self._start = str(value)
        if not self._options_explicit:
            self._regenerate_options()
            self._value = self._normalize_value(self._value)
            self._refresh()

    @property
    def end(self) -> str:
        return self._end

    @end.setter
    def end(self, value: str) -> None:
        self._end = str(value)
        if not self._options_explicit:
            self._regenerate_options()
            self._value = self._normalize_value(self._value)
            self._refresh()

    @property
    def step(self) -> str:
        return self._step

    @step.setter
    def step(self, value: str) -> None:
        self._step = str(value)
        if not self._options_explicit:
            self._regenerate_options()
            self._value = self._normalize_value(self._value)
            self._refresh()

    # -- 值 ---------------------------------------------------------------
    def _normalize_value(self, value) -> str | None:
        if value is None:
            return None
        text = str(value).strip()
        if not text:
            return None
        parsed = _parse_time_value(text)
        if parsed is None:
            return None
        for option in self._options:
            if _parse_time_value(option) == parsed:
                return option
        fmt = "HH:mm:ss" if self._with_seconds else "HH:mm"
        return _format_time_value(parsed, fmt)

    @property
    def value(self) -> str | None:
        """当前选中的时间字符串，未选择时为 ``None``。"""
        return self._value

    @value.setter
    def value(self, val) -> None:
        self.set_value(val, emit=False)

    def set_value(self, val, *, emit: bool = False) -> None:
        """程序赋值（默认不发 ``changed``；``emit=True`` 时在值变化后触发）。"""
        new_value = self._normalize_value(val)
        changed = new_value != self._value
        self._value = new_value
        if self._dropdown is not None and self._dropdown.is_open:
            self._dropdown.prepare_open()
            self._dropdown.update()
        self._refresh()
        if emit and changed:
            self.changed.emit(self.value)

    @property
    def has_value(self) -> bool:
        return self._value is not None

    @property
    def display_text(self) -> str:
        return self._value or ""

    @property
    def placeholder(self) -> str:
        if self._placeholder is not None:
            return self._placeholder
        return self.locale().text("el.timepicker.placeholder", "请选择时间")

    @placeholder.setter
    def placeholder(self, value: str | None) -> None:
        self._placeholder = value
        self._refresh()

    @property
    def clearable(self) -> bool:
        return self._clearable

    @clearable.setter
    def clearable(self, value: bool) -> None:
        self._clearable = bool(value)
        self._refresh()

    @property
    def disabled(self) -> bool:
        return not self.isEnabled()

    @disabled.setter
    def disabled(self, value: bool) -> None:
        self.setEnabled(not bool(value))
        if not self.isEnabled():
            self.close_dropdown()

    def clear(self) -> None:
        """清空当前选择并触发 ``cleared`` 与 ``changed(None)``。"""
        if self._value is None:
            return
        self._value = None
        if self._dropdown is not None and self._dropdown.is_open:
            self._dropdown.update()
        self._refresh()
        self.cleared.emit()
        self.changed.emit(None)

    # -- 尺寸 / 度量 ------------------------------------------------------
    def _font(self):
        return self.make_font(f"ElTimeSelectFontSize{self.size_variant}", 400)

    def _height(self) -> float:
        return float(self.token(f"ElTimeSelectHeight{self.size_variant}"))

    def _padding(self):
        return self.token(f"ElTimeSelectPadding{self.size_variant}")

    def _metrics(self) -> dict:
        font = self._font()
        metrics = QFontMetricsF(font)
        pad = self._padding()
        icon_size = float(self.token("ElTimeSelectIconSize"))
        icon_gap = float(self.token("ElTimeSelectIconGap")[0])
        clear_size = float(self.token("ElTimeSelectClearBoxSize"))
        show_clear = bool(self._clearable and self.has_value and self.isEnabled())
        return {
            "font": font,
            "metrics": metrics,
            "pad": pad,
            "icon_size": icon_size,
            "icon_gap": icon_gap,
            "clear_size": clear_size,
            "show_clear": show_clear,
            "prefix_w": icon_size + icon_gap,
            "suffix_w": clear_size if show_clear else 0.0,
            "height": max(self._height(), metrics.height() + pad[1] + pad[3]),
        }

    def sizeHint(self) -> QSize:  # noqa: N802
        return QSize(180, int(round(self._height())))

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        return QSize(80, int(round(self._height())))

    # -- 下拉面板 ---------------------------------------------------------
    @property
    def is_dropdown_open(self) -> bool:
        return self._dropdown is not None and self._dropdown.is_open

    is_panel_open = is_dropdown_open

    def _ensure_dropdown(self) -> "_TimeSelectDropdown":
        if self._dropdown is None:
            dropdown = _TimeSelectDropdown(self)
            dropdown.closed.connect(self._on_dropdown_closed)
            self._dropdown = dropdown
        return self._dropdown

    def open_dropdown(self) -> None:
        """打开时间列表下拉面板。"""
        if not self.isEnabled() or self.is_dropdown_open:
            return
        dropdown = self._ensure_dropdown()
        dropdown.prepare_open()
        dropdown.show_at(self)
        self._visible_flag = True
        dropdown.setFocus(Qt.FocusReason.PopupFocusReason)
        dropdown.raise_()
        self.visible_changed.emit(True)
        self._refresh()

    def close_dropdown(self) -> None:
        """关闭时间列表下拉面板。"""
        if self._dropdown is not None and self._dropdown.is_open:
            self._dropdown.close_overlay()
        elif self._visible_flag:
            self._on_dropdown_closed()

    def toggle_dropdown(self) -> None:
        if self.is_dropdown_open:
            self.close_dropdown()
        else:
            self.open_dropdown()

    def _on_dropdown_closed(self) -> None:
        was_open = self._visible_flag
        self._visible_flag = False
        if was_open:
            self.visible_changed.emit(False)
        self._refresh()

    def _select_option(self, option: str) -> None:
        self._value = option
        self._refresh()
        self.close_dropdown()
        self.changed.emit(self.value)

    # -- 刷新 / 事件 ------------------------------------------------------
    def changeEvent(self, event) -> None:  # noqa: N802
        super().changeEvent(event)
        if event.type() == QEvent.Type.EnabledChange:
            if not self.isEnabled():
                self.close_dropdown()
            self._refresh()

    def focusInEvent(self, event) -> None:  # noqa: N802
        self._focused = True
        self.update()
        super().focusInEvent(event)

    def focusOutEvent(self, event) -> None:  # noqa: N802
        self._focused = False
        self.update()
        super().focusOutEvent(event)

    # -- 绘制 -------------------------------------------------------------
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
        if info["show_clear"]:
            cy = self.height() / 2.0
            size = info["clear_size"]
            x = self.width() - info["pad"][2] - size
            regions["clear"] = QRectF(x, cy - size / 2.0, size, size)
        return regions

    def paint_content(self, painter: QPainter) -> None:
        info = self._metrics()
        rect = QRectF(self.rect())
        radius = float(self.token("ElTimeSelectRadius"))
        border_width = float(self.token("ElTimeSelectBorderWidth")[0])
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
        pad = info["pad"]
        icon_size = info["icon_size"]
        icon_rect = QRectF(
            pad[0],
            (self.height() - icon_size) / 2.0,
            icon_size,
            icon_size,
        )
        ElIcons.paint(
            painter,
            icon_rect,
            "clock",
            self.color("TextDisabled" if not self.isEnabled() else "TextPlaceholder"),
        )
        left = pad[0] + info["prefix_w"]
        right = self.width() - pad[2] - info["suffix_w"]
        text_rect = QRectF(left, 0.0, max(0.0, right - left), float(self.height()))
        text = self.display_text
        if text:
            draw_text(
                painter,
                text_rect,
                text,
                info["font"],
                self.color("TextDisabled" if not self.isEnabled() else "TextRegular"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
        else:
            draw_text(
                painter,
                text_rect,
                self.placeholder,
                info["font"],
                self.color("TextPlaceholder"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
        if "clear" in self._hit:
            region = self._hit["clear"]
            clear_color = self.color("TextSecondary" if self._hover_clear else "TextPlaceholder")
            ElIcons.paint(painter, region.adjusted(3, 3, -3, -3), "circle-close-filled", clear_color)

    # -- 鼠标 / 键盘 ------------------------------------------------------
    def mousePressEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            if not self.isEnabled():
                event.accept()
                return
            pos = event.position()
            if "clear" in self._hit and self._hit["clear"].contains(pos):
                self.clear()
                event.accept()
                return
            self.setFocus()
            self.toggle_dropdown()
            event.accept()
            return
        super().mousePressEvent(event)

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

    def keyPressEvent(self, event) -> None:  # noqa: N802
        if not self.isEnabled():
            super().keyPressEvent(event)
            return
        key = event.key()
        if key == Qt.Key.Key_Escape:
            self.close_dropdown()
            event.accept()
            return
        if key in (Qt.Key.Key_Down, Qt.Key.Key_Up, Qt.Key.Key_Return, Qt.Key.Key_Enter, Qt.Key.Key_Space):
            if not self.is_dropdown_open:
                self.open_dropdown()
            elif self._dropdown is not None:
                self._dropdown.keyPressEvent(event)
            event.accept()
            return
        if key == Qt.Key.Key_Delete and self._clearable and self.has_value:
            self.clear()
            event.accept()
            return
        if self.is_dropdown_open and self._dropdown is not None:
            self._dropdown.keyPressEvent(event)
            event.accept()
            return
        super().keyPressEvent(event)


class _TimeSelectDropdown(ElOverlay):
    """ElTimeSelect 的下拉列表（复用 ElOverlay 浮层骨架与滚动行绘制）。"""

    def __init__(self, owner: ElTimeSelect) -> None:
        super().__init__(
            placement=ElOverlayPlacement.BOTTOM_START,
            offset=float(ElTheme.token("ElTimeSelectDropdownOffset")),
            show_arrow=False,
        )
        self._owner = owner
        self._padding_token = "ElTimeSelectDropdownPadding"
        self._radius_token = "ElTimeSelectRadius"
        self.setFocusPolicy(Qt.FocusPolicy.StrongFocus)
        self._scroll = 0.0
        self._hover_index = -1
        self._content_seen = QRectF()

    def _desired_width(self) -> float | None:
        return float(self._owner.width())

    def _row_height(self) -> float:
        return float(self.token("ElTimeSelectOptionHeight"))

    def _max_content_height(self) -> float:
        pad = self._content_padding()
        return max(1.0, float(self.token("ElTimeSelectDropdownMaxHeight")) - pad[1] - pad[3])

    def _view_height(self) -> float:
        total = len(self._owner.options) * self._row_height()
        return min(total, self._max_content_height())

    def body_size_hint(self) -> QSize:
        rows = self._owner.options
        height = min(
            len(rows) * self._row_height(),
            self._max_content_height(),
        )
        if not rows:
            height = self._row_height()
        return QSize(0, max(1, int(round(height))))

    def _max_scroll(self) -> float:
        total = len(self._owner.options) * self._row_height()
        return max(0.0, total - self._view_height())

    def _clamp_scroll(self) -> None:
        self._scroll = max(0.0, min(self._max_scroll(), self._scroll))

    def _ensure_visible(self, index: int) -> None:
        rows = len(self._owner.options)
        if index < 0 or index >= rows:
            return
        row_h = self._row_height()
        top = index * row_h
        bottom = top + row_h
        view_h = self._view_height()
        if top < self._scroll:
            self._scroll = top
        elif bottom > self._scroll + view_h:
            self._scroll = bottom - view_h
        self._clamp_scroll()

    def prepare_open(self) -> None:
        self._hover_index = -1
        self._scroll = 0.0
        options = self._owner.options
        if self._owner.value in options:
            index = options.index(self._owner.value)
            self._hover_index = index
            self._ensure_visible(index)
        self.updateGeometry()
        self.update()

    def _index_at(self, pos: QPointF) -> int:
        if not self._content_seen.contains(pos):
            return -1
        local_y = pos.y() - self._content_seen.top() + self._scroll
        index = int(local_y // self._row_height())
        if 0 <= index < len(self._owner.options):
            return index
        return -1

    def _move_hover(self, delta: int) -> None:
        count = len(self._owner.options)
        if count <= 0:
            return
        if 0 <= self._hover_index < count:
            pos = self._hover_index
        else:
            pos = -1 if delta > 0 else count
        pos = (pos + delta) % count
        self._hover_index = pos
        self._ensure_visible(pos)
        self.update()

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        index = self._index_at(event.position())
        if index != self._hover_index:
            self._hover_index = index
            self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_index != -1:
            self._hover_index = -1
            self.update()
        super().leaveEvent(event)

    def wheelEvent(self, event) -> None:  # noqa: N802
        steps = -event.angleDelta().y() / 120.0
        if steps:
            self._scroll += steps * self._row_height()
            self._clamp_scroll()
            self._hover_index = self._index_at(event.position())
            self.update()
            event.accept()
            return
        super().wheelEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            index = self._index_at(event.position())
            if index >= 0:
                self._owner._select_option(self._owner.options[index])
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
        if key == Qt.Key.Key_PageDown:
            self._move_hover(5)
            event.accept()
            return
        if key == Qt.Key.Key_PageUp:
            self._move_hover(-5)
            event.accept()
            return
        if key in (Qt.Key.Key_Return, Qt.Key.Key_Enter):
            options = self._owner.options
            if 0 <= self._hover_index < len(options):
                self._owner._select_option(options[self._hover_index])
            event.accept()
            return
        if key == Qt.Key.Key_Escape:
            self.close_overlay()
            event.accept()
            return
        super().keyPressEvent(event)

    def paint_body(self, painter: QPainter, content: QRectF) -> None:
        self._content_seen = QRectF(content)
        options = self._owner.options
        if not options:
            draw_text(
                painter,
                content,
                self._owner.locale().text("el.common.noData", "无数据"),
                self._owner.make_font("ElTimeSelectOptionFontSize", 400),
                self._owner.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignCenter,
            )
            return
        self._clamp_scroll()
        row_h = self._row_height()
        pad = self.token("ElTimeSelectOptionPadding")
        radius = float(self.token("ElTimeSelectOptionRadius"))
        font = self.make_font("ElTimeSelectOptionFontSize", 400)
        gap = float(self.token("ElTimeSelectOptionGap")[0])
        icon_size = float(self.token("ElTimeSelectIconSize"))
        painter.save()
        painter.setClipRect(content)
        for index, option in enumerate(options):
            top = content.top() + index * row_h - self._scroll
            if top + row_h <= content.top() or top >= content.bottom():
                continue
            row_rect = QRectF(content.left(), top, content.width(), row_h)
            selected = self._owner.value == option
            hovered = index == self._hover_index
            if selected:
                paint_box(painter, row_rect, bg=self.color("Fill"), radius=radius)
            elif hovered:
                paint_box(painter, row_rect, bg=self.color("FillLight"), radius=radius)
            text_right = row_rect.right() - pad[2]
            if selected:
                icon_rect = QRectF(
                    text_right - icon_size,
                    row_rect.center().y() - icon_size / 2.0,
                    icon_size,
                    icon_size,
                )
                ElIcons.paint(painter, icon_rect, "check", self.color("Primary"))
                text_right = icon_rect.left() - gap
            draw_text(
                painter,
                QRectF(
                    row_rect.left() + pad[0],
                    row_rect.top(),
                    max(0.0, text_right - row_rect.left() - pad[0]),
                    row_rect.height(),
                ),
                option,
                font,
                self.color("Primary" if selected else "TextRegular"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
        painter.restore()


# ── ElCalendar ───────────────────────────────────────────────────────────────


class ElCalendar(ElWidget):
    """月历（对应 ``ElCalendar``）：月份导航、今天标记、选中与范围高亮。"""

    changed = ElSignal()

    def __init__(
        self,
        value=None,
        *,
        range=None,
        first_day_of_week: int = 0,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._value: _dt.date | None = None
        self._range: tuple[_dt.date, _dt.date] | None = None
        self._first_day_of_week = int(first_day_of_week) % 7
        today = _dt.date.today()
        self._view_year = today.year
        self._view_month = today.month
        self._active_date = today
        self._hover_date: _dt.date | None = None
        self._hover_part: str | None = None
        self._hover_nav_key: str | None = None
        self._nav_rects: dict[str, QRectF] = {}
        self._cell_rects: list[tuple[_dt.date, QRectF]] = []
        self.setFocusPolicy(Qt.FocusPolicy.StrongFocus)
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Fixed)
        self.setCursor(Qt.CursorShape.PointingHandCursor)
        self._value = self._coerce_date(value)
        if self._value is not None:
            self._view_year, self._view_month = self._value.year, self._value.month
            self._active_date = self._value
        self._range = self._coerce_range(range)

    # -- 值 ---------------------------------------------------------------
    @staticmethod
    def _coerce_date(value) -> _dt.date | None:
        if value is None:
            return None
        if isinstance(value, _dt.datetime):
            return value.date()
        if isinstance(value, _dt.date):
            return value
        if isinstance(value, str):
            return _parse_temporal_text(value, "Date")
        return None

    def _coerce_range(self, value) -> tuple[_dt.date, _dt.date] | None:
        if value is None:
            return None
        if not isinstance(value, (tuple, list)) or len(value) < 2:
            return None
        start = self._coerce_date(value[0])
        end = self._coerce_date(value[1])
        if start is None or end is None:
            return None
        return (start, end) if start <= end else (end, start)

    @property
    def value(self) -> _dt.date | None:
        """当前选中的日期，未选择时为 ``None``。"""
        return self._value

    @value.setter
    def value(self, val) -> None:
        self.set_value(val, emit=False)

    def set_value(self, val, *, emit: bool = False) -> None:
        """程序赋值（默认不发 ``changed``；``emit=True`` 时在值变化后触发）。"""
        new_value = self._coerce_date(val)
        changed = new_value != self._value
        self._value = new_value
        if new_value is not None:
            self._view_year, self._view_month = new_value.year, new_value.month
            self._active_date = new_value
        self._refresh()
        if emit and changed:
            self.changed.emit(self.value)

    @property
    def range(self) -> tuple[_dt.date, _dt.date] | None:
        """可选的日期范围二元组，用于在月历上绘制范围高亮。"""
        return self._range

    @range.setter
    def range(self, value) -> None:
        self.set_range(value)

    def set_range(self, value) -> None:
        """设置或清除范围高亮（自动排序起止日期）。"""
        self._range = self._coerce_range(value)
        self._refresh()

    @property
    def first_day_of_week(self) -> int:
        return self._first_day_of_week

    @first_day_of_week.setter
    def first_day_of_week(self, value: int) -> None:
        self._first_day_of_week = int(value) % 7
        self._refresh()

    def increment_month(self) -> None:
        """切换到下一个月。"""
        self._shift_view(1)

    def decrement_month(self) -> None:
        """切换到上一个月。"""
        self._shift_view(-1)

    def prev_month(self) -> None:
        """切换到上一个月。"""
        self._shift_view(-1)

    def next_month(self) -> None:
        """切换到下一个月。"""
        self._shift_view(1)

    def _shift_view(self, delta: int) -> None:
        year, month = _add_months(self._view_year, self._view_month, delta)
        self._view_year, self._view_month = year, month
        days = _days_in_month(year, month)
        self._active_date = _dt.date(year, month, min(self._active_date.day, days))
        self._refresh()

    # -- 尺寸 -------------------------------------------------------------
    def _layout_metrics(self) -> dict:
        pad = self.token("ElCalendarPadding")
        header_h = float(self.token("ElCalendarHeaderHeight"))
        header_pad = self.token("ElCalendarHeaderPadding")
        week_h = float(self.token("ElCalendarWeekHeight"))
        cell_h = float(self.token("ElCalendarCellHeight"))
        cell_margin = self.token("ElCalendarCellMargin")
        height = (
            pad[1]
            + pad[3]
            + header_pad[1]
            + header_pad[3]
            + header_h
            + week_h
            + cell_h * 6.0
        )
        return {
            "pad": pad,
            "header_h": header_h,
            "header_pad": header_pad,
            "week_h": week_h,
            "cell_h": cell_h,
            "cell_margin": cell_margin,
            "height": height,
        }

    def sizeHint(self) -> QSize:  # noqa: N802
        info = self._layout_metrics()
        return QSize(420, int(round(info["height"])))

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        info = self._layout_metrics()
        return QSize(280, int(round(info["height"])))

    # -- 交互 -------------------------------------------------------------
    def _click_date(self, day: _dt.date) -> None:
        self._value = day
        self._active_date = day
        self._view_year, self._view_month = day.year, day.month
        self._refresh()
        self.changed.emit(day)

    def _hit_at(self, pos: QPointF):
        for key, rect in self._nav_rects.items():
            if rect.contains(pos):
                return ("nav", key)
        for day, rect in self._cell_rects:
            if rect.contains(pos):
                return ("cell", day)
        return (None, None)

    def mousePressEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            kind, payload = self._hit_at(event.position())
            if kind == "nav":
                self._shift_view(-1 if payload == "prev" else 1)
                self.setFocus()
                event.accept()
                return
            if kind == "cell":
                self.setFocus()
                self._click_date(payload)
                event.accept()
                return
        super().mousePressEvent(event)

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        kind, payload = self._hit_at(event.position())
        hover_part = kind
        hover_date = payload if kind == "cell" else None
        hover_nav = payload if kind == "nav" else None
        if (
            hover_part != self._hover_part
            or hover_date != self._hover_date
            or hover_nav != self._hover_nav_key
        ):
            self._hover_part = hover_part
            self._hover_date = hover_date
            self._hover_nav_key = hover_nav
            self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if (
            self._hover_part is not None
            or self._hover_date is not None
            or self._hover_nav_key is not None
        ):
            self._hover_part = None
            self._hover_date = None
            self._hover_nav_key = None
            self.update()
        super().leaveEvent(event)

    def focusInEvent(self, event) -> None:  # noqa: N802
        self.update()
        super().focusInEvent(event)

    def focusOutEvent(self, event) -> None:  # noqa: N802
        self.update()
        super().focusOutEvent(event)

    def keyPressEvent(self, event) -> None:  # noqa: N802
        key = event.key()
        if key == Qt.Key.Key_Left:
            self._move_active(-1)
        elif key == Qt.Key.Key_Right:
            self._move_active(1)
        elif key == Qt.Key.Key_Up:
            self._move_active(-7)
        elif key == Qt.Key.Key_Down:
            self._move_active(7)
        elif key == Qt.Key.Key_PageUp:
            year, month = _add_months(
                self._active_date.year, self._active_date.month, -1
            )
            days = _days_in_month(year, month)
            self._active_date = _dt.date(
                year, month, min(self._active_date.day, days)
            )
            self._view_year, self._view_month = year, month
            self.update()
        elif key == Qt.Key.Key_PageDown:
            year, month = _add_months(
                self._active_date.year, self._active_date.month, 1
            )
            days = _days_in_month(year, month)
            self._active_date = _dt.date(
                year, month, min(self._active_date.day, days)
            )
            self._view_year, self._view_month = year, month
            self.update()
        elif key in (Qt.Key.Key_Return, Qt.Key.Key_Enter):
            self._click_date(self._active_date)
        else:
            super().keyPressEvent(event)
            return
        event.accept()

    def _move_active(self, days: int) -> None:
        new_day = self._active_date + _dt.timedelta(days=days)
        self._active_date = new_day
        self._view_year, self._view_month = new_day.year, new_day.month
        self.update()

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        border_width = float(self.token("ElCalendarBorderWidth")[0])
        radius = float(self.token("ElCalendarRadius"))
        paint_box(
            painter,
            rect,
            bg=self.color("BgBase"),
            border=self.color("BorderLight"),
            border_width=border_width,
            radius=radius,
        )
        self._nav_rects = {}
        self._cell_rects = []
        info = self._layout_metrics()
        pad = info["pad"]
        inner = rect.adjusted(pad[0], pad[1], -pad[2], -pad[3])
        header_pad = info["header_pad"]
        header_rect = QRectF(
            inner.left() + header_pad[0],
            inner.top() + header_pad[1],
            max(0.0, inner.width() - header_pad[0] - header_pad[2]),
            info["header_h"],
        )
        self._paint_header(painter, header_rect)
        week_rect = QRectF(
            inner.left(),
            header_rect.bottom() + header_pad[3],
            inner.width(),
            info["week_h"],
        )
        self._paint_week_header(painter, week_rect)
        grid_rect = QRectF(
            inner.left(),
            week_rect.bottom(),
            inner.width(),
            max(0.0, inner.bottom() - week_rect.bottom()),
        )
        self._paint_grid(painter, grid_rect)

    def _paint_header(self, painter: QPainter, rect: QRectF) -> None:
        font = self.make_font(
            "ElCalendarTitleFontSize",
            int(self.token("ElCalendarTitleFontWeight")),
        )
        title = self._locale_format(
            "el.calendar.yearMonth",
            "{0} 年 {1} 月",
            self._view_year,
            self._view_month,
        )
        nav_size = float(self.token("ElCalendarNavButtonSize"))
        icon_size = float(self.token("ElCalendarIconSize"))
        gap = float(self.token("ElSpacingXs"))
        nav_y = rect.center().y() - nav_size / 2.0
        next_rect = QRectF(rect.right() - nav_size, nav_y, nav_size, nav_size)
        prev_rect = QRectF(
            next_rect.left() - gap - nav_size,
            nav_y,
            nav_size,
            nav_size,
        )
        for key, box, icon in (
            ("prev", prev_rect, "arrow-left"),
            ("next", next_rect, "arrow-right"),
        ):
            hovered = self._hover_nav_key == key
            if hovered:
                paint_box(
                    painter,
                    box,
                    bg=self.color("FillLight"),
                    radius=float(self.token("ElCornerRadiusCircle")),
                )
            icon_rect = QRectF(
                box.center().x() - icon_size / 2.0,
                box.center().y() - icon_size / 2.0,
                icon_size,
                icon_size,
            )
            ElIcons.paint(painter, icon_rect, icon, self.color("TextRegular"))
            self._nav_rects[key] = box
        title_rect = QRectF(
            rect.left(),
            rect.top(),
            max(0.0, prev_rect.left() - rect.left()),
            rect.height(),
        )
        draw_text(
            painter,
            title_rect,
            title,
            font,
            self.color("TextPrimary"),
            align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            elide=True,
        )

    def _locale_format(self, key: str, default: str, *args) -> str:
        locale = self.locale()
        try:
            return locale.format(key, *args)
        except Exception:
            try:
                return default.format(*args)
            except Exception:
                return default

    def _paint_week_header(self, painter: QPainter, rect: QRectF) -> None:
        raw = self.locale().text("el.datepicker.weekdays", "日,一,二,三,四,五,六")
        labels = [part.strip() for part in raw.split(",")]
        if len(labels) < 7:
            labels = ["日", "一", "二", "三", "四", "五", "六"]
        font = self.make_font("ElCalendarWeekFontSize", 400)
        col_width = rect.width() / 7.0
        for index in range(7):
            label = labels[(self._first_day_of_week + index) % 7]
            cell = QRectF(
                rect.left() + index * col_width,
                rect.top(),
                col_width,
                rect.height(),
            )
            draw_text(
                painter,
                cell,
                label,
                font,
                self.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignCenter,
            )

    def _paint_grid(self, painter: QPainter, rect: QRectF) -> None:
        info = self._layout_metrics()
        cell_h = info["cell_h"]
        margin = info["cell_margin"]
        col_width = rect.width() / 7.0
        first = _dt.date(self._view_year, self._view_month, 1)
        first_sun0 = (first.weekday() + 1) % 7
        offset = (first_sun0 - self._first_day_of_week) % 7
        grid_start = first - _dt.timedelta(days=offset)
        cell_font = self.make_font("ElCalendarCellFontSize", 400)
        bold_weight = int(self.token("ElCalendarTitleFontWeight"))
        bold_font = self.make_font("ElCalendarCellFontSize", bold_weight)
        radius = float(self.token("ElCalendarCellRadius"))
        border_width = float(self.token("ElCalendarBorderWidth")[0])
        today = _dt.date.today()
        today_text = self.locale().text("el.common.today", "今天")
        today_font = self.make_font("ElCalendarTodayFontSize", 400)
        today_metrics = QFontMetricsF(today_font)
        today_pad = self.token("ElCalendarTodayPadding")
        today_tag_w = today_metrics.horizontalAdvance(today_text) + today_pad[0] + today_pad[2]
        today_tag_h = today_metrics.height() + today_pad[1] + today_pad[3]
        range_start = self._range[0] if self._range is not None else None
        range_end = self._range[1] if self._range is not None else None
        for row in range(6):
            for col in range(7):
                day = grid_start + _dt.timedelta(days=row * 7 + col)
                slot = QRectF(
                    rect.left() + col * col_width,
                    rect.top() + row * cell_h,
                    col_width,
                    cell_h,
                )
                cell = slot.adjusted(margin[0], margin[1], -margin[2], -margin[3])
                self._cell_rects.append((day, cell))
                in_month = day.month == self._view_month and day.year == self._view_year
                is_selected = self._value == day
                is_range_start = range_start is not None and day == range_start
                is_range_end = range_end is not None and day == range_end
                is_endpoint = is_selected or is_range_start or is_range_end
                in_range = (
                    range_start is not None
                    and range_end is not None
                    and range_start < day < range_end
                )
                hovered = (
                    self._hover_part == "cell" and self._hover_date == day
                )
                bg = None
                fg = self.color("TextRegular")
                weight = 400
                if is_endpoint:
                    bg = self.color("Primary")
                    fg = self.color("White")
                elif in_range:
                    bg = self.color("PrimaryLight9")
                    fg = self.color("Primary")
                elif hovered:
                    bg = self.color("FillLight")
                if day == today and not is_endpoint and not in_range:
                    fg = self.color("Primary")
                    weight = bold_weight
                if not in_month and not is_endpoint and not in_range and day != today:
                    fg = self.color("TextPlaceholder")
                if bg is not None:
                    paint_box(painter, cell, bg=bg, radius=radius)
                if self.hasFocus() and day == self._active_date and not is_endpoint:
                    paint_box(
                        painter,
                        cell,
                        border=self.color("Primary"),
                        border_width=border_width,
                        radius=radius,
                    )
                font = bold_font if weight == bold_weight else cell_font
                if day == today:
                    number_rect = QRectF(
                        cell.left(),
                        cell.top(),
                        cell.width(),
                        max(0.0, cell.height() - today_tag_h),
                    )
                    tag_rect = QRectF(
                        cell.center().x() - today_tag_w / 2.0,
                        cell.bottom() - today_tag_h,
                        today_tag_w,
                        today_tag_h,
                    )
                    if is_endpoint:
                        tag_bg = self.color("White")
                        tag_fg = self.color("Primary")
                    else:
                        tag_bg = self.color("Primary")
                        tag_fg = self.color("White")
                    paint_box(painter, tag_rect, bg=tag_bg, radius=radius)
                    draw_text(
                        painter,
                        tag_rect,
                        today_text,
                        today_font,
                        tag_fg,
                        align=Qt.AlignmentFlag.AlignCenter,
                    )
                    draw_text(
                        painter,
                        number_rect,
                        str(day.day),
                        font,
                        fg,
                        align=Qt.AlignmentFlag.AlignCenter,
                    )
                else:
                    draw_text(
                        painter,
                        cell,
                        str(day.day),
                        font,
                        fg,
                        align=Qt.AlignmentFlag.AlignCenter,
                    )
