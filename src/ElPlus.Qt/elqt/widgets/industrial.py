"""工业小件：ElBattery / ElSignal / ElLedLabel / ElGauge（对应 ElPlus.Wpf ``ElIndustrial.cs``）。"""

from __future__ import annotations

import math

from PySide6.QtCore import QPointF, QRectF, QSize, Qt
from PySide6.QtGui import QPainterPath, QPen
from PySide6.QtWidgets import QSizePolicy

from ..color import ElColor
from ..painting import draw_text, paint_box, to_qcolor
from .base_widget import ElWidget


def _clamp_finite(value, low: float, high: float, fallback: float) -> float:
    try:
        number = float(value)
    except (TypeError, ValueError):
        return fallback
    if not math.isfinite(number):
        return fallback
    return max(low, min(high, number))


class ElBattery(ElWidget):
    """电池电量指示：圆角电池体 + 正极凸头 + 电量填充。

    填充色随阈值变化：充足走主色、低于 ``warn_threshold`` 走警告色、低于其一半走危险色；
    ``charging`` 为真时走成功色并叠加闪电标记。
    """

    def __init__(
        self,
        level: float = 0.0,
        *,
        warn_threshold: float = 20.0,
        charging: bool = False,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._level = _clamp_finite(level, 0.0, 100.0, 0.0)
        self._warn_threshold = _clamp_finite(warn_threshold, 1.0, 100.0, 20.0)
        self._charging = bool(charging)
        self.setSizePolicy(QSizePolicy.Policy.Fixed, QSizePolicy.Policy.Fixed)

    @property
    def level(self) -> float:
        """电量百分比（0–100，默认 0），赋值自动钳制，NaN 视为 0。"""
        return self._level

    @level.setter
    def level(self, value: float) -> None:
        self._level = _clamp_finite(value, 0.0, 100.0, 0.0)
        self._refresh()

    @property
    def warn_threshold(self) -> float:
        """警告阈值（1–100，默认 20）。"""
        return self._warn_threshold

    @warn_threshold.setter
    def warn_threshold(self, value: float) -> None:
        self._warn_threshold = _clamp_finite(value, 1.0, 100.0, 20.0)
        self._refresh()

    @property
    def charging(self) -> bool:
        """是否充电中（默认 False）。"""
        return self._charging

    @charging.setter
    def charging(self, value: bool) -> None:
        self._charging = bool(value)
        self._refresh()

    def sizeHint(self) -> QSize:  # noqa: N802
        return QSize(int(round(self.token("ElBatteryWidth"))), int(round(self.token("ElBatteryHeight"))))

    def paint_content(self, painter) -> None:
        width = float(self.width())
        height = float(self.height())
        if width <= 0.0 or height <= 0.0:
            return

        stroke = float(self.token("ElBatteryBorderThickness"))
        cap_width = float(self.token("ElBatteryCapWidth"))
        cap_gap = float(self.token("ElBatteryCapGap"))
        radius = float(self.token("ElBatteryRadius"))
        padding = float(self.token("ElBatteryPadding"))
        border = to_qcolor(self.color("Border"))
        inset = stroke / 2.0
        body_width = max(0.0, width - stroke - cap_width - cap_gap)
        body_height = max(0.0, height - stroke)
        if body_width <= 0.0 or body_height <= 0.0:
            return

        body = QRectF(inset, inset, body_width, body_height)
        corner = min(radius, min(body.width(), body.height()) / 2.0)
        pen = QPen(border)
        pen.setWidthF(stroke)
        painter.setPen(pen)
        painter.setBrush(Qt.BrushStyle.NoBrush)
        painter.drawRoundedRect(body, corner, corner)

        # 正极凸头：高度为电池体一半，垂直居中
        cap_height = body_height * 0.5
        cap_left = body.right() + cap_gap
        cap = QRectF(cap_left, (height - cap_height) / 2.0, max(0.0, width - inset - cap_left), cap_height)
        if cap.width() > 0.0 and cap.height() > 0.0:
            cap_corner = min(radius / 2.0, min(cap.width(), cap.height()) / 2.0)
            painter.setPen(Qt.PenStyle.NoPen)
            painter.setBrush(border)
            painter.drawRoundedRect(cap, cap_corner, cap_corner)

        # 电量填充
        fill_height = max(0.0, body.height() - padding * 2.0)
        fill_width = max(0.0, (body.width() - padding * 2.0) * (self._level / 100.0))
        if fill_width > 0.5 and fill_height > 0.0:
            if self._charging:
                fill_color = self.color("Success")
            elif self._level <= self._warn_threshold / 2.0:
                fill_color = self.color("Danger")
            elif self._level <= self._warn_threshold:
                fill_color = self.color("Warning")
            else:
                fill_color = self.color("Primary")
            fill_rect = QRectF(body.x() + padding, body.y() + padding, fill_width, fill_height)
            fill_corner = max(0.0, radius - stroke)
            fill_corner = min(fill_corner, min(fill_rect.width(), fill_rect.height()) / 2.0)
            paint_box(painter, fill_rect, bg=fill_color, radius=fill_corner)

        # 充电闪电标记
        if self._charging:
            cx = body.x() + body.width() / 2.0
            cy = body.y() + body.height() / 2.0
            size = min(body.width(), body.height()) * 0.22
            points = [
                QPointF(cx + size * 0.2, cy - size * 1.4),
                QPointF(cx - size * 0.6, cy + size * 0.2),
                QPointF(cx - size * 0.05, cy + size * 0.2),
                QPointF(cx - size * 0.2, cy + size * 1.4),
                QPointF(cx + size * 0.6, cy - size * 0.2),
                QPointF(cx + size * 0.05, cy - size * 0.2),
            ]
            bolt = QPainterPath(points[0])
            for point in points[1:]:
                bolt.lineTo(point)
            bolt.closeSubpath()
            painter.fillPath(bolt, to_qcolor(self.color("Warning")))


class ElSignal(ElWidget):
    """信号强度指示：五根自左向右递进的圆角竖条，低于 ``level`` 的档位点亮。"""

    def __init__(self, level: int = 5, *, parent=None) -> None:
        super().__init__(parent)
        self._level = self._coerce(level)
        self.setSizePolicy(QSizePolicy.Policy.Fixed, QSizePolicy.Policy.Fixed)

    @staticmethod
    def _coerce(value) -> int:
        try:
            number = int(value)
        except (TypeError, ValueError):
            number = 0
        return max(0, min(5, number))

    @property
    def level(self) -> int:
        """信号档位（0–5，默认 5），0 全灭 / 5 全亮。"""
        return self._level

    @level.setter
    def level(self, value: int) -> None:
        self._level = self._coerce(value)
        self._refresh()

    def sizeHint(self) -> QSize:  # noqa: N802
        return QSize(int(round(self.token("ElSignalWidth"))), int(round(self.token("ElSignalHeight"))))

    def paint_content(self, painter) -> None:
        width = float(self.width())
        height = float(self.height())
        if width <= 0.0 or height <= 0.0:
            return

        bars = 5
        bar_width = float(self.token("ElSignalBarWidth"))
        gap = float(self.token("ElSignalBarGap"))
        radius = float(self.token("ElSignalBarRadius"))
        on = self.color("Primary")
        off = self.color("Fill")
        total = bars * bar_width + (bars - 1) * gap
        x = max(0.0, (width - total) / 2.0)
        for index in range(bars):
            bar_height = height * (index + 1) / bars
            rect = QRectF(x + index * (bar_width + gap), height - bar_height, bar_width, bar_height)
            corner = min(radius, min(rect.width(), rect.height()) / 2.0)
            paint_box(painter, rect, bg=on if index < self._level else off, radius=corner)


class ElLedLabel(ElWidget):
    """LED 指示灯 + 状态文本：圆点灯亮灭 + 右侧单行文本。"""

    def __init__(
        self,
        text: str = "",
        *,
        on: bool = True,
        led_color=None,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._on = bool(on)
        self._text = "" if text is None else str(text)
        self._led_color = self._normalize_color(led_color)
        self.setSizePolicy(QSizePolicy.Policy.Fixed, QSizePolicy.Policy.Fixed)

    @staticmethod
    def _normalize_color(value):
        if value is None:
            return None
        return ElColor.coerce(value)

    @property
    def on(self) -> bool:
        """LED 是否点亮（默认 True）。"""
        return self._on

    @on.setter
    def on(self, value: bool) -> None:
        self._on = bool(value)
        self._refresh()

    @property
    def text(self) -> str:
        """标签文本（默认空字符串；None 规范化为空字符串）。"""
        return self._text

    @text.setter
    def text(self, value: str) -> None:
        self._text = "" if value is None else str(value)
        self._refresh()

    @property
    def led_color(self):
        """灯色覆盖（ElColor / 十六进制字符串 / None）。"""
        return self._led_color

    @led_color.setter
    def led_color(self, value) -> None:
        self._led_color = self._normalize_color(value)
        self._refresh()

    def sizeHint(self) -> QSize:  # noqa: N802
        return QSize(int(round(self.token("ElLedLabelWidth"))), int(round(self.token("ElLedLabelHeight"))))

    def paint_content(self, painter) -> None:
        width = float(self.width())
        height = float(self.height())
        if width <= 0.0 or height <= 0.0:
            return

        diameter = min(float(self.token("ElLedLabelDotSize")), height)
        halo_width = float(self.token("ElLedLabelHaloWidth"))
        halo_inset = float(self.token("ElLedLabelHaloInset"))
        halo_opacity = float(self.token("ElLedLabelHaloOpacity"))
        gap = float(self.token("ElLedLabelDotTextGap"))
        halo_extent = (halo_inset + halo_width / 2.0) if self._on else 0.0
        center = QPointF(halo_extent + diameter / 2.0, height / 2.0)
        dot_color = self._led_color or self.color("Success" if self._on else "Fill")

        painter.setPen(Qt.PenStyle.NoPen)
        painter.setBrush(to_qcolor(dot_color))
        painter.drawEllipse(center, diameter / 2.0, diameter / 2.0)

        if self._on:
            halo_pen = QPen(to_qcolor(dot_color))
            halo_pen.setWidthF(halo_width)
            painter.setOpacity(max(0.0, min(1.0, halo_opacity)))
            painter.setPen(halo_pen)
            painter.setBrush(Qt.BrushStyle.NoBrush)
            radius = diameter / 2.0 + halo_inset
            painter.drawEllipse(center, radius, radius)
            painter.setOpacity(1.0)

        if self._text:
            font = self.make_font("ElLedLabelFontSize", 400)
            text_left = halo_extent + diameter + gap
            box = QRectF(text_left, 0.0, max(0.0, width - text_left), height)
            draw_text(
                painter,
                box,
                self._text,
                font,
                self.color("TextRegular"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )


class ElGauge(ElWidget):
    """半圆仪表盘：顶部 180° 弧轨 + 高亮弧 + 指针 + 数值 / 标题文本。"""

    def __init__(
        self,
        value: float = 0.0,
        *,
        max: float = 100.0,  # noqa: A002 (与 WPF 属性名一致)
        warn_value: float | None = None,
        title: str | None = None,
        unit: str | None = None,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._max = self._coerce_max(max)
        self._value = _clamp_finite(value, 0.0, self._max, 0.0)
        self._warn_value = None if warn_value is None else float(warn_value)
        self._title = title
        self._unit = unit
        self.setSizePolicy(QSizePolicy.Policy.Fixed, QSizePolicy.Policy.Fixed)

    @staticmethod
    def _coerce_max(value) -> float:
        try:
            number = float(value)
        except (TypeError, ValueError):
            return 100.0
        if not math.isfinite(number):
            return 100.0
        return max(1.0, number)

    @property
    def value(self) -> float:
        """当前值（0–max，默认 0）。"""
        return self._value

    @value.setter
    def value(self, value: float) -> None:
        self._value = _clamp_finite(value, 0.0, self._max, 0.0)
        self._refresh()

    @property
    def max(self) -> float:  # noqa: A003
        """量程上限（≥1，默认 100）；修改后同步重新钳制 value。"""
        return self._max

    @max.setter
    def max(self, value: float) -> None:  # noqa: A003
        self._max = self._coerce_max(value)
        self._value = _clamp_finite(self._value, 0.0, self._max, 0.0)
        self._refresh()

    @property
    def warn_value(self) -> float | None:
        """警告阈值；None（默认）不启用告警色。"""
        return self._warn_value

    @warn_value.setter
    def warn_value(self, value) -> None:
        self._warn_value = None if value is None else float(value)
        self._refresh()

    @property
    def title(self) -> str | None:
        """仪表标题（显示在数值下方）；None（默认）不显示。"""
        return self._title

    @title.setter
    def title(self, value) -> None:
        self._title = value
        self._refresh()

    @property
    def unit(self) -> str | None:
        """数值单位（显示在数值后，以空格分隔）；None（默认）不显示。"""
        return self._unit

    @unit.setter
    def unit(self, value) -> None:
        self._unit = value
        self._refresh()

    def sizeHint(self) -> QSize:  # noqa: N802
        return QSize(int(round(self.token("ElGaugeWidth"))), int(round(self.token("ElGaugeHeight"))))

    def _arc_pen(self, color, thickness: float) -> QPen:
        pen = QPen(to_qcolor(color))
        pen.setWidthF(thickness)
        pen.setCapStyle(Qt.PenCapStyle.RoundCap)
        return pen

    @staticmethod
    def _arc_path(center: QPointF, radius: float, sweep_degrees: float) -> QPainterPath:
        # Qt 角度自 3 点钟逆时针为正；顶部半圆 = 起点 180°、顺时针（负）扫过 sweep。
        rect = QRectF(center.x() - radius, center.y() - radius, radius * 2.0, radius * 2.0)
        path = QPainterPath()
        path.arcMoveTo(rect, 180.0)
        path.arcTo(rect, 180.0, -sweep_degrees)
        return path

    def paint_content(self, painter) -> None:
        width = float(self.width())
        height = float(self.height())
        if width <= 0.0 or height <= 0.0:
            return

        stroke_width = float(self.token("ElGaugeStrokeWidth"))
        arc_inset = float(self.token("ElGaugeArcInset"))
        arc_top = float(self.token("ElGaugeArcTop"))
        value_offset = float(self.token("ElGaugeValueOffset"))
        value_height = float(self.token("ElGaugeValueHeight"))
        title_height = float(self.token("ElGaugeTitleHeight"))
        max_value = self._max
        ratio = max(0.0, min(1.0, self._value / max_value)) if max_value > 0.0 else 0.0
        warn = self._warn_value is not None and self._value >= self._warn_value
        arc_color = self.color("Warning" if warn else "Primary")
        track_color = self.color("Fill")

        radius = min(
            (width - arc_inset * 2.0 - stroke_width) / 2.0,
            height - arc_top - stroke_width / 2.0 - value_offset - value_height - title_height,
        )
        if radius <= 0.0:
            return

        center = QPointF(width / 2.0, arc_top + stroke_width / 2.0 + radius)
        painter.setBrush(Qt.BrushStyle.NoBrush)
        painter.setPen(self._arc_pen(track_color, stroke_width))
        painter.drawPath(self._arc_path(center, radius, 180.0))

        sweep = 180.0 * ratio
        if sweep > 0.1:
            painter.setPen(self._arc_pen(arc_color, stroke_width))
            painter.drawPath(self._arc_path(center, radius, min(sweep, 179.9)))

        # 指针与轴心
        needle_length = max(0.0, radius - float(self.token("ElGaugeNeedleInset")))
        angle = math.radians(180.0 + sweep)
        tip = QPointF(center.x() + math.cos(angle) * needle_length, center.y() + math.sin(angle) * needle_length)
        needle_pen = self._arc_pen(arc_color, float(self.token("ElGaugeNeedleWidth")))
        painter.setPen(needle_pen)
        painter.drawLine(center, tip)

        hub_radius = float(self.token("ElGaugeHubRadius"))
        painter.setPen(Qt.PenStyle.NoPen)
        painter.setBrush(to_qcolor(arc_color))
        painter.drawEllipse(center, hub_radius, hub_radius)

        # 数值与标题
        value_font_size = float(self.token("ElGaugeValueFontSize"))
        value_weight = int(round(float(self.token("ElGaugeValueFontWeight"))))
        formatted = f"{self._value:.1f}".rstrip("0").rstrip(".")
        value_text = formatted if self._unit is None else f"{formatted} {self._unit}"
        value_font = self.make_font("ElFontSizeLarge", value_weight, size_px=value_font_size)
        value_box = QRectF(0.0, center.y() + value_offset, width, value_height)
        draw_text(
            painter,
            value_box,
            value_text,
            value_font,
            self.color("TextPrimary"),
            align=Qt.AlignmentFlag.AlignHCenter | Qt.AlignmentFlag.AlignVCenter,
        )
        if self._title:
            title_font = self.make_font("ElGaugeTitleFontSize", 400)
            title_box = QRectF(0.0, value_box.bottom(), width, title_height)
            draw_text(
                painter,
                title_box,
                self._title,
                title_font,
                self.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignHCenter | Qt.AlignmentFlag.AlignVCenter,
            )


__all__ = ["ElBattery", "ElSignal", "ElLedLabel", "ElGauge"]
