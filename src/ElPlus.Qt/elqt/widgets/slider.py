"""滑块（ElSlider）与评分（ElRate）。"""

from __future__ import annotations

import math

from PySide6.QtCore import QPointF, QRectF, QSize, Qt
from PySide6.QtGui import QFontMetricsF, QPainter
from PySide6.QtWidgets import QSizePolicy

from .._signal import ElSignal
from ..icons import ElIcons
from ..painting import draw_text, paint_box, rounded_path, to_qcolor
from ..theme import ElTheme
from ..widget_base import ElWidget


def _decimal_places(value: float) -> int:
    text = f"{abs(float(value)):.10f}".rstrip("0").rstrip(".")
    return len(text.split(".")[1]) if "." in text else 0


class ElSlider(ElWidget):
    """滑块（对应 ``ElSlider``）：支持单值与范围选择、刻度点、键盘与悬浮提示。"""

    input = ElSignal()
    changed = ElSignal()

    def __init__(
        self,
        value=0.0,
        *,
        min_value: float = 0.0,
        max_value: float = 100.0,
        step: float = 1.0,
        range: bool = False,
        disabled: bool = False,
        show_stops: bool = False,
        show_tooltip: bool = True,
        vertical: bool = False,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._min = float(min_value)
        self._max = float(max_value)
        if self._max <= self._min:
            self._max = self._min + 1.0
        self._step = abs(float(step)) or 1.0
        self._vertical = bool(vertical)
        self._show_stops = bool(show_stops)
        self._show_tooltip = bool(show_tooltip)
        self._dragging_index: int | None = None
        self._hover_index: int | None = None
        self._active_index = 0
        self._range = bool(range)
        self._value = 0.0
        self._range_value = [self._min, self._max]
        self._apply_initial_value(value, range)
        self.setFocusPolicy(Qt.FocusPolicy.StrongFocus)
        self.setEnabled(not disabled)
        if self._vertical:
            self.setSizePolicy(QSizePolicy.Policy.Fixed, QSizePolicy.Policy.Expanding)
        else:
            self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Fixed)
        self.setCursor(Qt.CursorShape.PointingHandCursor)

    # -- 数值 -------------------------------------------------------------
    def _precision(self) -> int:
        return max(_decimal_places(self._step), _decimal_places(self._min))

    def _snap(self, value: float) -> float:
        value = max(self._min, min(self._max, float(value)))
        steps = round((value - self._min) / self._step)
        snapped = self._min + steps * self._step
        precision = self._precision()
        if precision > 0:
            snapped = round(snapped, precision)
        else:
            snapped = float(round(snapped))
        return max(self._min, min(self._max, snapped))

    def _apply_initial_value(self, value, is_range: bool) -> None:
        if is_range or isinstance(value, (list, tuple)):
            self._range = True
            values = list(value) if isinstance(value, (list, tuple)) else [self._min, self._max]
            if len(values) != 2:
                values = [self._min, self._max]
            a = self._snap(values[0])
            b = self._snap(values[1])
            if a > b:
                a, b = b, a
            self._range_value = [a, b]
            self._value = a
        else:
            self._range = False
            self._value = self._snap(value)

    @property
    def value(self):
        if self._range:
            return list(self._range_value)
        return self._value

    @value.setter
    def value(self, val) -> None:
        self.set_value(val)

    def set_value(self, value, *, emit: bool = True) -> None:
        """设置值（范围模式接受二元组），非法输入被忽略。"""
        if self._range or isinstance(value, (list, tuple)):
            if not isinstance(value, (list, tuple)) or len(value) != 2:
                return
            try:
                a = self._snap(float(value[0]))
                b = self._snap(float(value[1]))
            except (TypeError, ValueError):
                return
            if a > b:
                a, b = b, a
            old = list(self._range_value)
            self._range = True
            self._range_value = [a, b]
            if old != self._range_value:
                self._refresh()
                if emit:
                    self.changed.emit(self.value)
            return
        try:
            new = self._snap(float(value))
        except (TypeError, ValueError):
            return
        old = self._value
        self._value = new
        if new != old:
            self._refresh()
            if emit:
                self.changed.emit(self._value)

    @property
    def min_value(self) -> float:
        return self._min

    @min_value.setter
    def min_value(self, val) -> None:
        self._min = float(val)
        if self._max <= self._min:
            self._max = self._min + 1.0
        self._apply_initial_value(self.value, self._range)
        self._refresh()

    @property
    def max_value(self) -> float:
        return self._max

    @max_value.setter
    def max_value(self, val) -> None:
        self._max = float(val)
        if self._max <= self._min:
            self._min = self._max - 1.0
        self._apply_initial_value(self.value, self._range)
        self._refresh()

    @property
    def step(self) -> float:
        return self._step

    @step.setter
    def step(self, val) -> None:
        self._step = abs(float(val)) or 1.0
        self._apply_initial_value(self.value, self._range)
        self._refresh()

    @property
    def range(self) -> bool:
        return self._range

    @range.setter
    def range(self, flag: bool) -> None:
        flag = bool(flag)
        if flag == self._range:
            return
        current = self.value
        if flag:
            self._range = True
            if isinstance(current, (list, tuple)):
                self._range_value = list(current)
            else:
                self._range_value = [self._min, max(self._min, current)]
        else:
            self._range = False
            if isinstance(current, (list, tuple)):
                self._value = current[0]
            else:
                self._value = current
        self._refresh()

    @property
    def disabled(self) -> bool:
        return not self.isEnabled()

    @disabled.setter
    def disabled(self, flag: bool) -> None:
        self.setEnabled(not bool(flag))

    @property
    def show_stops(self) -> bool:
        return self._show_stops

    @show_stops.setter
    def show_stops(self, flag: bool) -> None:
        self._show_stops = bool(flag)
        self.update()

    @property
    def show_tooltip(self) -> bool:
        return self._show_tooltip

    @show_tooltip.setter
    def show_tooltip(self, flag: bool) -> None:
        self._show_tooltip = bool(flag)
        self.update()

    def format_value(self, value: float) -> str:
        precision = self._precision()
        if precision > 0:
            return f"{value:.{precision}f}"
        return str(int(round(value)))

    # -- 几何 -------------------------------------------------------------
    def _height(self) -> float:
        return float(self.token(f"ElSliderHeight{self.size_variant}"))

    def _thumb_size(self) -> float:
        return float(self.token(f"ElSliderThumbSize{self.size_variant}"))

    def _track_height(self) -> float:
        return float(self.token(f"ElSliderTrackHeight{self.size_variant}"))

    def _horizontal_rect(self) -> QRectF:
        thumb = self._thumb_size()
        pad = thumb / 2.0
        return QRectF(pad, self._track_height() / 2.0, max(1.0, self.width() - thumb), self._track_height())

    def _vertical_rect(self) -> QRectF:
        thumb = self._thumb_size()
        pad = thumb / 2.0
        return QRectF(
            self._track_height() / 2.0,
            pad,
            self._track_height(),
            max(1.0, self.height() - thumb),
        )

    def sizeHint(self) -> QSize:  # noqa: N802
        if self._vertical:
            return QSize(int(round(self._height())), 220)
        return QSize(220, int(round(self._height())))

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        if self._vertical:
            return QSize(int(round(self._height())), 60)
        return QSize(60, int(round(self._height())))

    def _ratio_of(self, value: float) -> float:
        return (value - self._min) / (self._max - self._min)

    def _value_of_pos(self, pos: QPointF) -> float:
        if self._vertical:
            rect = self._vertical_rect()
            # 垂直方向：底部为最小值，顶部为最大值
            ratio = 1.0 - (pos.y() - rect.top()) / rect.height()
        else:
            rect = self._horizontal_rect()
            ratio = (pos.x() - rect.left()) / rect.width()
        ratio = max(0.0, min(1.0, ratio))
        return self._snap(self._min + ratio * (self._max - self._min))

    def _thumb_center(self, value: float) -> QPointF:
        ratio = self._ratio_of(value)
        if self._vertical:
            rect = self._vertical_rect()
            return QPointF(self.width() / 2.0, rect.bottom() - ratio * rect.height())
        rect = self._horizontal_rect()
        return QPointF(rect.left() + ratio * rect.width(), self.height() / 2.0)

    def _track_rect(self) -> QRectF:
        if self._vertical:
            rect = self._vertical_rect()
            return QRectF(
                (self.width() - rect.width()) / 2.0,
                rect.top(),
                rect.width(),
                rect.height(),
            )
        rect = self._horizontal_rect()
        return QRectF(
            rect.left(),
            (self.height() - rect.height()) / 2.0,
            rect.width(),
            rect.height(),
        )

    def _values(self) -> list[float]:
        return list(self._range_value) if self._range else [self._value]

    def _thumb_at(self, pos: QPointF) -> int | None:
        thumb_r = self._thumb_size() / 2.0 + 4.0
        for index, value in enumerate(self._values()):
            center = self._thumb_center(value)
            if math.hypot(pos.x() - center.x(), pos.y() - center.y()) <= thumb_r:
                return index
        return None

    def _nearest_thumb(self, pos: QPointF) -> int:
        if not self._range:
            return 0
        center0 = self._thumb_center(self._range_value[0])
        center1 = self._thumb_center(self._range_value[1])
        d0 = abs((pos.x() if not self._vertical else pos.y()) - (center0.x() if not self._vertical else center0.y()))
        d1 = abs((pos.x() if not self._vertical else pos.y()) - (center1.x() if not self._vertical else center1.y()))
        return 0 if d0 <= d1 else 1

    def _set_index_value(self, index: int, value: float, *, emit_input: bool = True, emit_change: bool = False) -> None:
        value = self._snap(value)
        if self._range:
            values = list(self._range_value)
            values[index] = value
            if index == 0 and values[0] > values[1]:
                values[0] = values[1]
            if index == 1 and values[1] < values[0]:
                values[1] = values[0]
            if values == self._range_value:
                return
            self._range_value = values
        else:
            if value == self._value:
                return
            self._value = value
        self.update()
        if emit_input:
            self.input.emit(self.value)
        if emit_change:
            self.changed.emit(self.value)

    # -- 交互 -------------------------------------------------------------
    def mousePressEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton and self.isEnabled():
            pos = event.position()
            hit = self._thumb_at(pos)
            if hit is None:
                hit = self._nearest_thumb(pos)
                self._set_index_value(hit, self._value_of_pos(pos), emit_input=True)
            self._dragging_index = hit
            self._active_index = hit
            self.setFocus()
            self.update()
            event.accept()
            return
        super().mousePressEvent(event)

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        pos = event.position()
        if self._dragging_index is not None:
            if self._range:
                idx = self._dragging_index
                value = self._value_of_pos(pos)
                if idx == 0:
                    value = min(value, self._range_value[1])
                else:
                    value = max(value, self._range_value[0])
                self._set_index_value(idx, value, emit_input=True)
            else:
                self._set_index_value(0, self._value_of_pos(pos), emit_input=True)
            event.accept()
            return
        hover = self._thumb_at(pos) if self.isEnabled() else None
        if hover != self._hover_index:
            self._hover_index = hover
            self.update()
        super().mouseMoveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if self._dragging_index is not None and event.button() == Qt.MouseButton.LeftButton:
            index = self._dragging_index
            self._dragging_index = None
            self._hover_index = self._thumb_at(event.position())
            self.update()
            if index is not None:
                self.changed.emit(self.value)
            event.accept()
            return
        super().mouseReleaseEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        self._hover_index = None
        self.update()
        super().leaveEvent(event)

    def wheelEvent(self, event) -> None:  # noqa: N802
        if not self.isEnabled():
            super().wheelEvent(event)
            return
        delta = 1 if event.angleDelta().y() > 0 else -1
        index = self._active_index if self._range else 0
        base = self._range_value[index] if self._range else self._value
        self._set_index_value(index, base + delta * self._step, emit_input=True, emit_change=True)
        event.accept()

    def keyPressEvent(self, event) -> None:  # noqa: N802
        if not self.isEnabled():
            super().keyPressEvent(event)
            return
        key = event.key()
        index = self._active_index if self._range else 0
        if key in (Qt.Key.Key_Left, Qt.Key.Key_Down):
            base = self._range_value[index] if self._range else self._value
            self._set_index_value(index, base - self._step, emit_input=True, emit_change=True)
            event.accept()
            return
        if key in (Qt.Key.Key_Right, Qt.Key.Key_Up):
            base = self._range_value[index] if self._range else self._value
            self._set_index_value(index, base + self._step, emit_input=True, emit_change=True)
            event.accept()
            return
        if key == Qt.Key.Key_Home:
            self._set_index_value(index, self._min, emit_input=True, emit_change=True)
            event.accept()
            return
        if key == Qt.Key.Key_End:
            self._set_index_value(index, self._max, emit_input=True, emit_change=True)
            event.accept()
            return
        if self._range and key == Qt.Key.Key_Tab:
            self._active_index = 1 - self._active_index
            self.update()
            event.accept()
            return
        super().keyPressEvent(event)

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        track = self._track_rect()
        radius = float(self.token("ElSliderRadius"))
        radius = min(radius, track.height() / 2.0)
        if not self.isEnabled():
            runway = self.color("FillLight")
            filled = self.color("PrimaryLight5")
            thumb_bg = self.color("BgBase")
            thumb_border = self.color("PrimaryLight5")
        else:
            runway = self.color("BorderLight")
            filled = self.color("Primary")
            thumb_bg = self.color("BgBase")
            thumb_border = self.color("Primary")
        paint_box(painter, track, bg=runway, border=runway, border_width=0.0, radius=radius)
        values = self._values()
        if self._range:
            start = self._thumb_center(values[0])
            end = self._thumb_center(values[1])
            if self._vertical:
                bar = QRectF(track.left(), end.y(), track.width(), max(0.0, start.y() - end.y()))
            else:
                bar = QRectF(start.x(), track.top(), max(0.0, end.x() - start.x()), track.height())
        else:
            end = self._thumb_center(values[0])
            if self._vertical:
                bar = QRectF(track.left(), end.y(), track.width(), max(0.0, track.bottom() - end.y()))
            else:
                bar = QRectF(track.left(), track.top(), max(0.0, end.x() - track.left()), track.height())
        if bar.width() > 0 and bar.height() > 0:
            paint_box(painter, bar, bg=filled, border=filled, border_width=0.0, radius=radius)
        if self._show_stops:
            stop_count = int(round((self._max - self._min) / self._step))
            if 1 <= stop_count <= 100:
                dot = max(4.0, self._track_height())
                for i in range(stop_count + 1):
                    value = self._min + i * self._step
                    center = self._thumb_center(value)
                    dot_rect = QRectF(center.x() - dot / 2.0, center.y() - dot / 2.0, dot, dot)
                    painter.setPen(Qt.PenStyle.NoPen)
                    painter.setBrush(to_qcolor(self.color("BgBase")))
                    painter.drawEllipse(dot_rect)
        thumb_size = self._thumb_size()
        border_width = float(self.token("ElSliderThumbBorderWidth")[0])
        for index, value in enumerate(values):
            center = self._thumb_center(value)
            rect = QRectF(
                center.x() - thumb_size / 2.0,
                center.y() - thumb_size / 2.0,
                thumb_size,
                thumb_size,
            )
            active = (
                self._dragging_index == index
                or self._hover_index == index
                or (self.hasFocus() and self._range and self._active_index == index)
                or (not self._range and (self._hover_index is not None or self._dragging_index is not None or self.hasFocus()))
            )
            if active and self.isEnabled():
                border = self.color("PrimaryLight3") if (self._hover_index == index and self._dragging_index is None) else self.color("Primary")
            else:
                border = thumb_border
            painter.setPen(Qt.PenStyle.NoPen)
            painter.setBrush(to_qcolor(thumb_bg))
            painter.drawEllipse(rect)
            painter.setBrush(Qt.BrushStyle.NoBrush)
            from PySide6.QtGui import QPen

            pen = QPen(to_qcolor(border))
            pen.setWidthF(border_width)
            painter.setPen(pen)
            painter.drawEllipse(rect.adjusted(border_width / 2.0, border_width / 2.0, -border_width / 2.0, -border_width / 2.0))
            painter.setPen(Qt.PenStyle.NoPen)
        # 悬浮 / 拖拽提示气泡
        show_index = self._dragging_index if self._dragging_index is not None else self._hover_index
        if self._show_tooltip and self.isEnabled() and show_index is not None:
            value = values[show_index]
            self._paint_tooltip(painter, value)
        if self.hasFocus() and self.isEnabled():
            # 焦点环
            from PySide6.QtGui import QPen

            pen = QPen(to_qcolor(self.color("PrimaryLight5")))
            pen.setWidthF(2.0)
            painter.setPen(pen)
            painter.setBrush(Qt.BrushStyle.NoBrush)
            track_outer = track.adjusted(-3.0, -3.0, 3.0, 3.0)
            painter.drawRoundedRect(track_outer, radius + 3.0, radius + 3.0)
            painter.setPen(Qt.PenStyle.NoPen)

    def _paint_tooltip(self, painter: QPainter, value: float) -> None:
        text = self.format_value(value)
        font = self.make_font("ElTooltipFontSize", 400)
        metrics = QFontMetricsF(font)
        pad = self.token("ElTooltipPadding")
        width = metrics.horizontalAdvance(text) + pad[0] + pad[2]
        height = metrics.height() + pad[1] + pad[3]
        center = self._thumb_center(value)
        if self._vertical:
            x = center.x() + self._thumb_size() / 2.0 + 6.0
            y = center.y() - height / 2.0
        else:
            x = center.x() - width / 2.0
            y = center.y() - self._thumb_size() / 2.0 - height - 6.0
        x = max(0.0, min(self.width() - width, x))
        y = max(0.0, y)
        rect = QRectF(x, y, width, height)
        radius = float(self.token("ElTooltipRadius"))
        bg = self.color("TextPrimary")
        paint_box(painter, rect, bg=bg, border=bg, border_width=0.0, radius=radius)
        draw_text(
            painter,
            rect,
            text,
            font,
            self.color("BgBase"),
            align=Qt.AlignmentFlag.AlignCenter,
        )


class ElRate(ElWidget):
    """评分（对应 ``ElRate``）：支持半星、显示分数 / 辅助文字与悬浮预览。"""

    changed = ElSignal()

    def __init__(
        self,
        value: float = 0.0,
        *,
        max_value: int = 5,
        allow_half: bool = False,
        disabled: bool = False,
        show_score: bool = False,
        show_text: bool = False,
        texts: list[str] | None = None,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._value = float(value)
        self._max = max(1, int(max_value))
        self._allow_half = bool(allow_half)
        self._show_score = bool(show_score)
        self._show_text = bool(show_text)
        self._texts = list(texts or [])
        self._hover_value: float | None = None
        self._clamp_value()
        self.setFocusPolicy(Qt.FocusPolicy.StrongFocus)
        self.setSizePolicy(QSizePolicy.Policy.Fixed, QSizePolicy.Policy.Fixed)
        self.setEnabled(not disabled)
        self.setCursor(Qt.CursorShape.PointingHandCursor)

    def _clamp_value(self) -> None:
        self._value = max(0.0, min(float(self._max), self._value))
        if self._allow_half:
            self._value = round(self._value * 2.0) / 2.0
        else:
            self._value = float(round(self._value))

    @property
    def value(self) -> float:
        return self._value

    @value.setter
    def value(self, val) -> None:
        try:
            numeric = float(val)
        except (TypeError, ValueError):
            return
        old = self._value
        self._value = numeric
        self._clamp_value()
        self._refresh()
        if self._value != old:
            self.changed.emit(self._value)

    @property
    def max_value(self) -> int:
        return self._max

    @max_value.setter
    def max_value(self, val: int) -> None:
        self._max = max(1, int(val))
        self._clamp_value()
        self._refresh()

    @property
    def allow_half(self) -> bool:
        return self._allow_half

    @allow_half.setter
    def allow_half(self, flag: bool) -> None:
        self._allow_half = bool(flag)
        self._clamp_value()
        self._refresh()

    @property
    def disabled(self) -> bool:
        return not self.isEnabled()

    @disabled.setter
    def disabled(self, flag: bool) -> None:
        self.setEnabled(not bool(flag))

    def _star_size(self) -> float:
        return float(self.token(f"ElRateStarSize{self.size_variant}"))

    def _gap(self) -> float:
        return float(self.token("ElRateGap")[0])

    def _score_gap(self) -> float:
        return float(self.token("ElRateScoreGap")[0])

    def _font(self):
        return self.make_font(f"ElRateFontSize{self.size_variant}", 400)

    def _score_text(self, value: float) -> str:
        if self._allow_half and abs(value - round(value)) > 1e-9:
            return f"{value:.1f}"
        return str(int(round(value)))

    def _text_label(self, value: float) -> str:
        if not self._texts:
            return ""
        index = int(math.ceil(value)) - 1
        if index < 0:
            index = 0
        if index >= len(self._texts):
            index = len(self._texts) - 1
        return str(self._texts[index])

    def _has_extra(self) -> bool:
        return self._show_score or (self._show_text and bool(self._texts))

    def _metrics(self) -> dict:
        star = self._star_size()
        gap = self._gap()
        count = self._max
        stars_w = star * count + gap * (count - 1)
        font = self._font()
        metrics = QFontMetricsF(font)
        display_value = self._hover_value if self._hover_value is not None else self._value
        extra_w = 0.0
        score_gap = self._score_gap() if self._has_extra() else 0.0
        if self._show_score:
            extra_w += metrics.horizontalAdvance(self._score_text(display_value))
        if self._show_text and self._texts:
            if self._show_score:
                extra_w += self._score_gap()
            extra_w += metrics.horizontalAdvance(self._text_label(display_value))
        width = stars_w + (score_gap + extra_w if extra_w else 0.0)
        height = max(star, metrics.height())
        return {
            "star": star,
            "gap": gap,
            "font": font,
            "metrics": metrics,
            "stars_w": stars_w,
            "extra_w": extra_w,
            "score_gap": score_gap,
            "display_value": display_value,
            "height": height,
            "width": width,
        }

    def sizeHint(self) -> QSize:  # noqa: N802
        info = self._metrics()
        return QSize(int(round(info["width"])) + 2, int(round(info["height"])) + 2)

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        return self.sizeHint()

    def _star_rect(self, index: int) -> QRectF:
        star = self._star_size()
        x = index * (star + self._gap())
        y = (self.height() - star) / 2.0
        return QRectF(x, y, star, star)

    def _value_from_pos(self, x: float) -> float:
        star = self._star_size()
        gap = self._gap()
        step = star + gap
        if x <= 0.0:
            return 0.0
        index = int(x // step)
        if index >= self._max:
            return float(self._max)
        offset = x - index * step
        if offset > star:
            offset = star
        if self._allow_half:
            return float(index) + (0.5 if offset <= star / 2.0 else 1.0)
        return float(index + 1)

    def _apply_value(self, value: float, *, emit: bool) -> None:
        old = self._value
        self._value = max(0.0, min(float(self._max), value))
        if self._allow_half:
            self._value = round(self._value * 2.0) / 2.0
        else:
            self._value = float(round(self._value))
        self.update()
        if emit and self._value != old:
            self.changed.emit(self._value)

    def mousePressEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton and self.isEnabled():
            self._apply_value(self._value_from_pos(event.position().x()), emit=True)
            self.setFocus()
            event.accept()
            return
        super().mousePressEvent(event)

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        if self.isEnabled():
            value = self._value_from_pos(event.position().x())
            if value != self._hover_value:
                self._hover_value = value
                self.update()
        super().mouseMoveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton and self.isEnabled():
            self._apply_value(self._value_from_pos(event.position().x()), emit=True)
            event.accept()
            return
        super().mouseReleaseEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_value is not None:
            self._hover_value = None
            self.update()
        super().leaveEvent(event)

    def keyPressEvent(self, event) -> None:  # noqa: N802
        if not self.isEnabled():
            super().keyPressEvent(event)
            return
        delta = self._step()
        if event.key() in (Qt.Key.Key_Right, Qt.Key.Key_Up):
            self._apply_value(self._value + delta, emit=True)
            event.accept()
            return
        if event.key() in (Qt.Key.Key_Left, Qt.Key.Key_Down):
            self._apply_value(self._value - delta, emit=True)
            event.accept()
            return
        super().keyPressEvent(event)

    def _step(self) -> float:
        return 0.5 if self._allow_half else 1.0

    def paint_content(self, painter: QPainter) -> None:
        info = self._metrics()
        display_value = info["display_value"]
        if not self.isEnabled():
            filled_color = self.color("TextDisabled")
            void_color = self.color("FillDark")
        else:
            filled_color = self.color("Warning")
            void_color = self.color("TextDisabled")
        star = info["star"]
        for index in range(self._max):
            rect = self._star_rect(index)
            amount = display_value - index
            if amount <= 0:
                ElIcons.paint(painter, rect, "star-filled", void_color)
            elif amount >= 1:
                ElIcons.paint(painter, rect, "star-filled", filled_color)
            else:
                # 半星：先画空星，再裁剪左半绘制实星
                ElIcons.paint(painter, rect, "star-filled", void_color)
                painter.save()
                painter.setClipRect(QRectF(rect.left(), rect.top(), rect.width() / 2.0, rect.height()))
                ElIcons.paint(painter, rect, "star-filled", filled_color)
                painter.restore()
        if self._has_extra():
            font = info["font"]
            metrics = info["metrics"]
            x = info["stars_w"] + info["score_gap"]
            color = self.color("TextRegular" if self.isEnabled() else "TextDisabled")
            if self._show_score:
                score_text = self._score_text(display_value)
                score_w = metrics.horizontalAdvance(score_text)
                draw_text(
                    painter,
                    QRectF(x, 0.0, score_w + 1.0, self.height()),
                    score_text,
                    font,
                    self.color("Warning" if self.isEnabled() else "TextDisabled"),
                    align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                )
                x += score_w
                if self._show_text and self._texts:
                    x += self._score_gap()
            if self._show_text and self._texts:
                text_w = max(0.0, self.width() - x)
                draw_text(
                    painter,
                    QRectF(x, 0.0, text_w, self.height()),
                    self._text_label(display_value),
                    font,
                    color,
                    align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                    elide=True,
                )
