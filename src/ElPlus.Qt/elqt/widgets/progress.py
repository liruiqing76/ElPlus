"""ElProgress / ElSkeleton / ElSkeletonItem / ElSegmented / ElSegmentedItem。"""

from __future__ import annotations

import math

from PySide6.QtCore import QRectF, QSize, Qt, QTimer
from PySide6.QtGui import QFontMetricsF, QPainterPath, QPen
from PySide6.QtWidgets import QSizePolicy, QWidget

from .._signal import ElSignal
from ..color import ElColor
from ..icons import ElIcons
from ..painting import draw_text, make_font, paint_box, rounded_path, to_qcolor
from ..theme import ElTheme
from .base import el_property
from .base_widget import ElWidget
from .enums import (
    ElDirection,
    ElProgressStatus,
    ElProgressType,
    ElSkeletonVariant,
    coerce_enum,
)


class ElProgress(ElWidget):
    """进度条（对应 ``ElProgress`` / ``el-progress``）。"""

    percentage = el_property(
        "percentage", 0.0, normalizer=lambda v: max(0.0, min(100.0, float(v)))
    )
    progress_type = el_property(
        "progress_type", ElProgressType.LINE, normalizer=lambda v: coerce_enum(v, ElProgressType)
    )
    stroke_width = el_property("stroke_width", 6.0, normalizer=lambda v: max(1.0, float(v)))
    text_inside = el_property("text_inside", False, normalizer=bool)
    status = el_property(
        "status", ElProgressStatus.NONE, normalizer=lambda v: coerce_enum(v, ElProgressStatus)
    )
    show_text = el_property("show_text", True, normalizer=bool)
    striped = el_property("striped", False, normalizer=bool)
    format = el_property("format", None)

    def __init__(
        self,
        percentage: float = 0.0,
        *,
        progress_type: ElProgressType | str = ElProgressType.LINE,
        stroke_width: float = 6.0,
        text_inside: bool = False,
        status: ElProgressStatus | str = ElProgressStatus.NONE,
        show_text: bool = True,
        indeterminate: bool = False,
        striped: bool = False,
        striped_flow: bool = False,
        duration: float | None = None,
        format=None,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._percentage = max(0.0, min(100.0, float(percentage)))
        self._progress_type = coerce_enum(progress_type, ElProgressType)
        self._stroke_width = max(1.0, float(stroke_width))
        self._text_inside = bool(text_inside)
        self._status = coerce_enum(status, ElProgressStatus)
        self._show_text = bool(show_text)
        self._indeterminate = bool(indeterminate)
        self._striped = bool(striped)
        self._striped_flow = bool(striped_flow)
        self._duration = None if duration is None else float(duration)
        self._format = format
        self._phase = 0.0
        self._timer = QTimer(self)
        self._timer.setInterval(16)
        self._timer.timeout.connect(self._tick)
        self._update_policy()
        if self._indeterminate or self._striped_flow:
            self._timer.start()

    def _update_policy(self) -> None:
        if self._progress_type == ElProgressType.LINE:
            self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Fixed)
        else:
            self.setSizePolicy(QSizePolicy.Policy.Fixed, QSizePolicy.Policy.Fixed)

    @property
    def indeterminate(self) -> bool:
        return self._indeterminate

    @indeterminate.setter
    def indeterminate(self, value: bool) -> None:
        self._indeterminate = bool(value)
        self._sync_timer()
        self.update()

    @property
    def striped_flow(self) -> bool:
        """是否启用流动条纹动画；运行期切换会同步启停动画定时器。"""
        return self._striped_flow

    @striped_flow.setter
    def striped_flow(self, value: bool) -> None:
        self._striped_flow = bool(value)
        self._sync_timer()
        self._refresh()

    @property
    def duration(self):
        """条纹流动一圈的周期（秒）；``None`` 时使用 ``ElProgressStripeDuration`` 令牌。"""
        return self._duration

    @duration.setter
    def duration(self, value) -> None:
        self._duration = None if value is None else float(value)
        self._refresh()

    def _sync_timer(self) -> None:
        if self._indeterminate or self._striped_flow:
            if not self._timer.isActive():
                self._timer.start()
        else:
            self._timer.stop()
            self._phase = 0.0

    def _tick(self) -> None:
        step = 0.016
        if self._striped_flow:
            if self._duration is not None and self._duration > 0:
                cycle = self._duration
            else:
                cycle = max(0.001, float(self.token("ElProgressStripeDuration")))
            step = 0.016 / cycle
        self._phase = (self._phase + step) % 1.0
        self.update()

    def _value_color(self) -> ElColor:
        if self._status == ElProgressStatus.SUCCESS:
            return self.color("Success")
        if self._status == ElProgressStatus.WARNING:
            return self.color("Warning")
        if self._status == ElProgressStatus.EXCEPTION:
            return self.color("Danger")
        return self.color("Primary")

    def _status_icon(self) -> str | None:
        if self._status == ElProgressStatus.SUCCESS:
            return "circle-check"
        if self._status == ElProgressStatus.WARNING:
            return "warning"
        if self._status == ElProgressStatus.EXCEPTION:
            return "circle-close"
        return None

    @property
    def display_text(self) -> str:
        """显示文本（``format`` 回调优先，否则 ``xx%``）。"""
        if self._format is not None:
            return str(self._format(self._percentage))
        return f"{int(round(self._percentage))}%"

    def _font(self):
        return self.make_font("ElProgressFontSize", 400)

    def sizeHint(self) -> QSize:  # noqa: N802
        if self._progress_type == ElProgressType.LINE:
            font = self._font()
            metrics = QFontMetricsF(font)
            height = self._stroke_width
            if self.show_text:
                if self.text_inside:
                    height = max(height, metrics.height())
                else:
                    height = max(height, metrics.height())
            width = 200
            if self.show_text and not self.text_inside:
                width += float(self.token("ElProgressTextMargin")[2]) + max(
                    float(self.token("ElProgressTextMinWidth")), metrics.horizontalAdvance(self.display_text)
                )
            return QSize(int(width), max(1, int(round(height))))
        side = float(self.token("ElProgressCircleSize"))
        return QSize(int(round(side)), int(round(side)))

    def paint_content(self, painter) -> None:
        if self._progress_type == ElProgressType.LINE:
            self._paint_line(painter)
        else:
            self._paint_arc(painter)

    def _paint_line(self, painter) -> None:
        rect = QRectF(self.rect())
        value_color = self._value_color()
        track_color = self.color("BorderLighter")
        font = self._font()
        metrics = QFontMetricsF(font)
        bar_height = self._stroke_width
        if self.show_text and self.text_inside:
            bar_height = max(bar_height, metrics.height())
        radius = float(self.token("ElProgressRadius"))
        if self.show_text and not self.text_inside:
            margin = float(self.token("ElProgressTextMargin")[2])
            min_width = float(self.token("ElProgressTextMinWidth"))
            text_width = max(min_width, metrics.horizontalAdvance(self.display_text))
            bar_rect = QRectF(rect.left(), rect.center().y() - bar_height / 2.0, max(0.0, rect.width() - text_width - margin), bar_height)
        else:
            bar_rect = QRectF(rect.left(), rect.center().y() - bar_height / 2.0, rect.width(), bar_height)
        painter.fillPath(rounded_path(bar_rect, min(radius, bar_rect.height() / 2.0)), to_qcolor(track_color))

        if self._indeterminate:
            seg = bar_rect.width() * 0.35
            travel = bar_rect.width() - seg
            x = bar_rect.left() + travel * self._phase if travel > 0 else bar_rect.left()
            fill_rect = QRectF(x, bar_rect.top(), max(0.0, seg), bar_rect.height())
        else:
            fill_width = bar_rect.width() * self._percentage / 100.0
            fill_rect = QRectF(bar_rect.left(), bar_rect.top(), fill_width, bar_rect.height())
        if fill_rect.width() > 0:
            fill_path = rounded_path(fill_rect, min(radius, fill_rect.height() / 2.0))
            painter.fillPath(fill_path, to_qcolor(value_color))
            if self.striped:
                self._paint_stripes(painter, fill_path, fill_rect, bar_height)
        if self.show_text:
            if self.text_inside:
                text_rect = QRectF(bar_rect)
                draw_text(
                    painter,
                    text_rect,
                    self.display_text,
                    make_font(
                        self.token("ElFontFamily"),
                        float(self.token("ElProgressInnerFontSize")),
                        400,
                    ),
                    self.color("White"),
                    align=Qt.AlignmentFlag.AlignCenter,
                )
            else:
                margin = float(self.token("ElProgressTextMargin")[2])
                min_width = float(self.token("ElProgressTextMinWidth"))
                text_top = rect.top()
                text_rect = QRectF(bar_rect.right() + margin, text_top, max(min_width, metrics.horizontalAdvance(self.display_text)), rect.height())
                icon = self._status_icon()
                if icon is not None:
                    icon_size = float(self.token("ElProgressFontSize"))
                    icon_rect = QRectF(text_rect.left(), rect.center().y() - icon_size / 2.0, icon_size, icon_size)
                    ElIcons.paint(painter, icon_rect, icon, value_color)
                else:
                    draw_text(
                        painter,
                        text_rect,
                        self.display_text,
                        font,
                        value_color,
                        align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                    )

    def _paint_stripes(self, painter, fill_path, fill_rect, bar_height) -> None:
        stripe = float(self.token("ElProgressStripeSize"))
        offset = (self._phase * stripe * 2.0) if self._striped_flow else 0.0
        painter.save()
        painter.setClipPath(fill_path)
        alpha = int(round(float(self.token("ElProgressStripeOpacity")) * 255))
        pen = QPen(to_qcolor(self.color("White").with_alpha(alpha)))
        pen.setWidthF(stripe)
        painter.setPen(pen)
        span = fill_rect.width() + bar_height * 2 + stripe * 2
        x = fill_rect.left() - bar_height - stripe * 2 + (offset % (stripe * 2))
        while x < fill_rect.right() + bar_height:
            painter.drawLine(x, fill_rect.bottom() + stripe, x + bar_height * 2 + stripe, fill_rect.top() - stripe)
            x += stripe * 2
        painter.restore()

    def _paint_arc(self, painter) -> None:
        rect = QRectF(self.rect())
        side = min(rect.width(), rect.height())
        box = QRectF(rect.center().x() - side / 2.0, rect.center().y() - side / 2.0, side, side)
        stroke = self._stroke_width
        inset = stroke / 2.0
        arc_rect = box.adjusted(inset, inset, -inset, -inset)
        value_color = self._value_color()
        track_color = self.color("BorderLighter")
        is_dashboard = self._progress_type == ElProgressType.DASHBOARD
        start_angle = 225.0 if is_dashboard else 90.0
        total_span = 270.0 if is_dashboard else 360.0
        track_pen = QPen(to_qcolor(track_color))
        track_pen.setWidthF(stroke)
        track_pen.setCapStyle(Qt.PenCapStyle.RoundCap if is_dashboard else Qt.PenCapStyle.FlatCap)
        painter.setPen(track_pen)
        painter.setBrush(Qt.BrushStyle.NoBrush)
        painter.drawArc(arc_rect, int(round(start_angle * 16)), int(round(-total_span * 16)))
        if self._percentage > 0:
            value_pen = QPen(to_qcolor(value_color))
            value_pen.setWidthF(stroke)
            value_pen.setCapStyle(Qt.PenCapStyle.RoundCap)
            painter.setPen(value_pen)
            painter.drawArc(
                arc_rect,
                int(round(start_angle * 16)),
                int(round(-total_span * self._percentage / 100.0 * 16)),
            )
        center_rect = QRectF(box.center().x() - side * 0.32, box.center().y() - side * 0.22, side * 0.64, side * 0.44)
        icon = self._status_icon()
        if icon is not None and self.show_text:
            icon_size = float(self.token("ElProgressIconSize")) * 2.0
            icon_rect = QRectF(0, 0, icon_size, icon_size)
            icon_rect.moveCenter(center_rect.center())
            ElIcons.paint(painter, icon_rect, icon, value_color)
        elif self.show_text:
            font = make_font(
                self.token("ElFontFamily"),
                float(self.token("ElProgressCircleFontSize")),
                400,
            )
            draw_text(painter, center_rect, self.display_text, font, self.color("TextPrimary"), align=Qt.AlignmentFlag.AlignCenter)


class ElSkeletonItem(ElWidget):
    """骨架屏占位项（对应 ``ElSkeletonItem``）。"""

    variant = el_property(
        "variant", ElSkeletonVariant.TEXT, normalizer=lambda v: coerce_enum(v, ElSkeletonVariant)
    )
    animated = el_property("animated", False, normalizer=bool)

    def __init__(
        self,
        variant: ElSkeletonVariant | str = ElSkeletonVariant.TEXT,
        *,
        animated: bool = False,
        width: float | None = None,
        height: float | None = None,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._variant = coerce_enum(variant, ElSkeletonVariant)
        self._animated = bool(animated)
        self._explicit_width = width
        self._explicit_height = height
        self._pulse = 0.0
        self._timer = QTimer(self)
        self._timer.setInterval(40)
        self._timer.timeout.connect(self._tick)
        self.setSizePolicy(QSizePolicy.Policy.Preferred, QSizePolicy.Policy.Fixed)
        if self._animated:
            self._timer.start()

    def _tick(self) -> None:
        interval = max(1.0, float(self.token("ElSkeletonPulseDuration")))
        self._pulse = (self._pulse + 40.0 / interval) % 1.0
        self.update()

    def _dimensions(self):
        variant = self._variant
        if variant == ElSkeletonVariant.CIRCLE:
            side = float(self.token("ElSkeletonCircleSize"))
            return side, side
        if variant == ElSkeletonVariant.BUTTON:
            return float(self.token("ElSkeletonButtonWidth")), float(self.token("ElSkeletonButtonHeight"))
        if variant == ElSkeletonVariant.IMAGE:
            return 100.0, 100.0
        if variant == ElSkeletonVariant.RECT:
            return 100.0, 20.0
        if variant == ElSkeletonVariant.CAPTION:
            return 80.0, float(self.token("ElSkeletonCaptionHeight"))
        if variant == ElSkeletonVariant.H1:
            return 120.0, float(self.token("ElSkeletonH1Height"))
        if variant == ElSkeletonVariant.H3:
            return 110.0, float(self.token("ElSkeletonH3Height"))
        if variant == ElSkeletonVariant.H5:
            return 100.0, float(self.token("ElSkeletonH5Height"))
        if variant == ElSkeletonVariant.TEXT:
            return 100.0, float(self.token("ElSkeletonTextHeight"))
        return 100.0, float(self.token("ElSkeletonLineHeight"))

    def _radius(self) -> float:
        if self._variant == ElSkeletonVariant.CIRCLE:
            return float(self.token("ElSkeletonCircleRadius"))
        if self._variant == ElSkeletonVariant.BUTTON:
            return float(self.token("ElSkeletonButtonRadius"))
        if self._variant == ElSkeletonVariant.IMAGE:
            return float(self.token("ElSkeletonImageRadius"))
        return float(self.token("ElSkeletonRadius"))

    def sizeHint(self) -> QSize:  # noqa: N802
        width, height = self._dimensions()
        if self._explicit_width is not None:
            width = float(self._explicit_width)
        if self._explicit_height is not None:
            height = float(self._explicit_height)
        return QSize(max(1, int(round(width))), max(1, int(round(height))))

    def paint_content(self, painter) -> None:
        rect = QRectF(self.rect())
        alpha = 255
        if self._animated:
            alpha = int(150 + 105 * (0.5 + 0.5 * math.cos(self._pulse * math.pi * 2)))
        color = self.color("Fill").with_alpha(alpha)
        radius = self._radius()
        paint_box(painter, rect, bg=color, radius=radius)
        if self._variant == ElSkeletonVariant.IMAGE:
            icon_size = float(self.token("ElSkeletonImageIconSize"))
            icon_rect = QRectF(0, 0, icon_size, icon_size)
            icon_rect.moveCenter(rect.center())
            ElIcons.paint(painter, icon_rect, "picture", self.color("TextPlaceholder").with_alpha(alpha))


class ElSkeleton(ElWidget):
    """骨架屏（对应 ``ElSkeleton`` / ``el-skeleton``）。"""

    loading = el_property("loading", False, normalizer=bool, refresh=False)
    animated = el_property("animated", False, normalizer=bool, refresh=False)
    rows = el_property("rows", 3, normalizer=lambda v: max(1, int(v)), refresh=False)
    count = el_property("count", 1, normalizer=lambda v: max(1, int(v)), refresh=False)

    def __init__(
        self,
        *,
        loading: bool = False,
        animated: bool = False,
        rows: int = 3,
        count: int = 1,
        content: QWidget | None = None,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._loading = bool(loading)
        self._animated = bool(animated)
        self._rows = max(1, int(rows))
        self._count = max(1, int(count))
        self._content: QWidget | None = None
        self._pulse = 0.0
        self._timer = QTimer(self)
        self._timer.setInterval(40)
        self._timer.timeout.connect(self._tick)
        self.setSizePolicy(QSizePolicy.Policy.Preferred, QSizePolicy.Policy.Preferred)
        if content is not None:
            self.set_content(content)
        self._sync_timer()

    def _tick(self) -> None:
        interval = max(1.0, float(self.token("ElSkeletonPulseDuration")))
        self._pulse = (self._pulse + 40.0 / interval) % 1.0
        self.update()

    def _sync_timer(self) -> None:
        if self._loading and self._animated:
            if not self._timer.isActive():
                self._timer.start()
        else:
            self._timer.stop()

    def set_content(self, widget: QWidget | None) -> None:
        """设置加载完成后展示的真实内容控件。"""
        if self._content is not None:
            self._content.setParent(None)
        self._content = widget
        if widget is not None:
            widget.setParent(self)
            widget.setVisible(not self._loading)
        self._layout_content()
        self._refresh()

    @property
    def content(self) -> QWidget | None:
        return self._content

    def _layout_content(self) -> None:
        if self._content is not None:
            self._content.setGeometry(self.rect())
            self._content.setVisible(not self._loading)

    # 让 el_property 的 setter 也能触发动画启停与内容显隐
    @property
    def loading(self) -> bool:
        return self._loading

    @loading.setter
    def loading(self, value: bool) -> None:
        self._loading = bool(value)
        self._sync_timer()
        self._layout_content()
        self._refresh()

    @property
    def animated(self) -> bool:
        return self._animated

    @animated.setter
    def animated(self, value: bool) -> None:
        self._animated = bool(value)
        self._sync_timer()
        self._refresh()

    def resizeEvent(self, event) -> None:  # noqa: N802
        super().resizeEvent(event)
        self._layout_content()

    def sizeHint(self) -> QSize:  # noqa: N802
        if not self._loading and self._content is not None:
            hint = self._content.sizeHint()
            if hint.width() > 0 and hint.height() > 0:
                return hint
        line = float(self.token("ElSkeletonLineHeight"))
        gap = float(self.token("ElSkeletonLineMargin")[1])
        height = self._count * (self._rows * line + max(0, self._rows - 1) * gap) + max(0, self._count - 1) * 24
        return QSize(200, max(1, int(round(height))))

    def paint_content(self, painter) -> None:
        if not self._loading:
            return
        rect = QRectF(self.rect())
        line = float(self.token("ElSkeletonLineHeight"))
        gap = float(self.token("ElSkeletonLineMargin")[1])
        radius = float(self.token("ElSkeletonRadius"))
        alpha = 255
        if self._animated:
            alpha = int(150 + 105 * (0.5 + 0.5 * math.cos(self._pulse * math.pi * 2)))
        color = self.color("Fill").with_alpha(alpha)
        y = rect.top()
        block_height = self._rows * line + max(0, self._rows - 1) * gap
        for index in range(self._count):
            for row in range(self._rows):
                width = rect.width()
                if row == self._rows - 1 and self._rows > 1:
                    width = rect.width() * 0.72
                line_rect = QRectF(rect.left(), y, width, line)
                painter.fillPath(rounded_path(line_rect, radius), to_qcolor(color))
                y += line + (gap if row < self._rows - 1 else 0.0)
            if index < self._count - 1:
                y += 24.0
            if y > rect.bottom():
                break


class ElSegmentedItem:
    """分段控制器条目数据（label / value / disabled / is_pressed）。"""

    def __init__(self, label: str = "", value=None, disabled: bool = False) -> None:
        self.label = str(label)
        self.value = value if value is not None else self.label
        self.disabled = bool(disabled)
        self.is_pressed = False

    def __repr__(self) -> str:
        return f"ElSegmentedItem({self.label!r}, value={self.value!r})"


class ElSegmented(ElWidget):
    """分段控制器（对应 ``ElSegmented`` / ``el-segmented``）。"""

    def __init__(
        self,
        options: list | None = None,
        *,
        selected_index: int = 0,
        block: bool = False,
        direction: ElDirection | str = ElDirection.HORIZONTAL,
        size=None,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self.selection_changed = ElSignal()
        self._entries: list[ElSegmentedItem] = []
        self._selected_index = -1
        self._block = bool(block)
        self._direction = coerce_enum(direction, ElDirection)
        if size is not None:
            self.el_size = size
        self._set_entries(options or [], select_index=selected_index)
        self.setSizePolicy(QSizePolicy.Policy.Preferred, QSizePolicy.Policy.Fixed)

    # -- 数据 -------------------------------------------------------------
    def _normalize_option(self, option) -> ElSegmentedItem:
        if isinstance(option, ElSegmentedItem):
            return option
        if isinstance(option, dict):
            return ElSegmentedItem(
                str(option.get("label", option.get("value", ""))),
                option.get("value"),
                bool(option.get("disabled", False)),
            )
        if isinstance(option, (tuple, list)) and len(option) == 2:
            return ElSegmentedItem(str(option[0]), option[1], False)
        return ElSegmentedItem(str(option), option, False)

    def _set_entries(self, options: list, select_index: int = 0) -> None:
        self._entries = [self._normalize_option(o) for o in options]
        for item in self._entries:
            item.is_pressed = False
        if self._entries and 0 <= select_index < len(self._entries):
            self._selected_index = select_index
        elif self._entries and select_index < 0:
            self._selected_index = -1
        else:
            self._selected_index = 0 if self._entries else -1
        for idx, item in enumerate(self._entries):
            item.is_pressed = idx == self._selected_index
        self._refresh()

    @property
    def options(self):
        return [item.label for item in self._entries]

    @options.setter
    def options(self, value) -> None:
        self._set_entries(list(value or []), self._selected_index)

    @property
    def items(self):
        return list(self._entries)

    @items.setter
    def items(self, value) -> None:
        self._set_entries(list(value or []), self._selected_index)

    @property
    def selected_index(self) -> int:
        return self._selected_index

    @selected_index.setter
    def selected_index(self, value: int) -> None:
        value = int(value)
        if value < -1 or value >= len(self._entries):
            return
        self._selected_index = value
        for idx, item in enumerate(self._entries):
            item.is_pressed = idx == value
        self._refresh()

    @property
    def selected_item(self) -> ElSegmentedItem | None:
        if 0 <= self._selected_index < len(self._entries):
            return self._entries[self._selected_index]
        return None

    @property
    def selected_value(self):
        item = self.selected_item
        return item.value if item is not None else None

    def select(self, index: int) -> None:
        if index == self._selected_index or not (0 <= index < len(self._entries)):
            return
        if self._entries[index].disabled:
            return
        self.selected_index = index
        self.selection_changed.emit(self._selected_index)

    # -- 属性 wrapper（保持 el 命名） --------------------------------------
    @property
    def block(self) -> bool:
        return self._block

    @block.setter
    def block(self, value: bool) -> None:
        self._block = bool(value)
        self._refresh()

    @property
    def direction(self):
        return self._direction

    @direction.setter
    def direction(self, value) -> None:
        self._direction = coerce_enum(value, ElDirection)
        self._refresh()

    # -- 布局 / 绘制 ------------------------------------------------------
    def _font(self):
        return self.make_font(f"ElSegmentedFontSize{self.size_variant}", 400)

    def _item_font(self, selected: bool):
        return self.make_font(
            f"ElSegmentedFontSize{self.size_variant}", 500 if selected else 400
        )

    def _item_rects(self, rect: QRectF | None = None):
        rect = rect if rect is not None else QRectF(self.rect())
        pad = float(self.token("ElSegmentedPadding")[0])
        inner = rect.adjusted(pad, pad, -pad, -pad)
        selected = self._font()
        normal = self._font()
        from PySide6.QtGui import QFontMetricsF

        sel_metrics = QFontMetricsF(selected)
        nor_metrics = QFontMetricsF(normal)
        variant = self.size_variant
        padding_token = f"ElSegmentedItemPadding{variant}"
        vpadding_token = f"ElSegmentedVerticalPadding{variant}"
        if self.direction == ElDirection.HORIZONTAL:
            widths = []
            for item in self._entries:
                text_w = max(
                    sel_metrics.horizontalAdvance(item.label),
                    nor_metrics.horizontalAdvance(item.label),
                )
                if self._block:
                    widths.append(0.0)
                else:
                    pad_item = self.token(padding_token)
                    widths.append(text_w + pad_item[0] + pad_item[2])
            total_fixed = sum(widths)
            if self._block and self._entries:
                each = inner.width() / len(self._entries)
                widths = [each] * len(self._entries)
            rects = []
            x = inner.left()
            for width in widths:
                rects.append(QRectF(x, inner.top(), width, inner.height()))
                x += width
            return rects
        # 垂直
        height_each = inner.height() / max(1, len(self._entries)) if self._block else 0.0
        if not self._block:
            vpad = self.token(vpadding_token)
            height_each = sel_metrics.height() + vpad[1] + vpad[3]
        rects = []
        y = inner.top()
        for item in self._entries:
            rects.append(QRectF(inner.left(), y, inner.width(), height_each))
            y += height_each
        return rects

    def sizeHint(self) -> QSize:  # noqa: N802
        pad = float(self.token("ElSegmentedPadding")[0])
        from PySide6.QtGui import QFontMetricsF

        metrics = QFontMetricsF(self._font())
        variant = self.size_variant
        if self.direction == ElDirection.HORIZONTAL:
            height = float(self.token(f"ElSegmentedHeight{variant}"))
            if self._block:
                return QSize(int(round(height * 2)), int(round(height)))
            item_pad = self.token(f"ElSegmentedItemPadding{variant}")
            widths = [
                max(
                    QFontMetricsF(self._item_font(False)).horizontalAdvance(item.label),
                    QFontMetricsF(self._item_font(True)).horizontalAdvance(item.label),
                )
                + item_pad[0]
                + item_pad[2]
                for item in self._entries
            ]
            return QSize(max(1, int(round(sum(widths) + pad * 2))), int(round(height)))
        vpad = self.token(f"ElSegmentedVerticalPadding{variant}")
        item_height = metrics.height() + vpad[1] + vpad[3]
        item_pad = self.token(f"ElSegmentedItemPadding{variant}")
        widths = [
            max(
                QFontMetricsF(self._item_font(False)).horizontalAdvance(item.label),
                QFontMetricsF(self._item_font(True)).horizontalAdvance(item.label),
            )
            + item_pad[0]
            + item_pad[2]
            for item in self._entries
        ]
        width = (max(widths) if widths else 100) + pad * 2
        height = item_height * len(self._entries) + pad * 2
        return QSize(int(round(width)), int(round(height)))

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton and self.isEnabled():
            pos = event.position()
            for index, rect in enumerate(self._item_rects()):
                if rect.contains(pos):
                    self.select(index)
                    break
            event.accept()
            return
        super().mouseReleaseEvent(event)

    def paint_content(self, painter) -> None:
        rect = QRectF(self.rect())
        radius = float(self.token("ElSegmentedRadius"))
        paint_box(painter, rect, bg=self.color("Fill"), radius=radius)
        rects = self._item_rects(rect)
        item_radius = float(self.token("ElSegmentedItemRadius"))
        for index, (item, item_rect) in enumerate(zip(self._entries, rects)):
            selected = index == self._selected_index
            if selected:
                paint_box(
                    painter,
                    item_rect,
                    bg=self.color("BgBase"),
                    border=self.color("BorderLight"),
                    border_width=1.0,
                    radius=item_radius,
                )
            fg = (
                self.color("DisabledText")
                if item.disabled
                else (self.color("TextPrimary") if selected else self.color("TextRegular"))
            )
            draw_text(
                painter,
                item_rect,
                item.label,
                self._item_font(selected),
                fg,
                align=Qt.AlignmentFlag.AlignCenter,
                elide=True,
            )
