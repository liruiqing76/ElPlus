"""图表控件：ElChart（折线 / 柱状）、ElPieChart（饼图 / 环形图）、ElRadarChart（雷达图）。

全部使用纯 ``QPainter`` 自绘，不依赖任何第三方图表库；颜色与尺寸均来自
ElQT 主题令牌（组件令牌 ``ElChart*`` 与语义颜色 ``self.color(...)``）。
"""

from __future__ import annotations

import math
from typing import Iterable

from PySide6.QtCore import QPointF, QRectF, QSize, Qt
from PySide6.QtGui import (
    QFontMetricsF,
    QPainter,
    QPainterPath,
    QPen,
    QPolygonF,
)
from PySide6.QtWidgets import QSizePolicy

from ..color import ElColor
from ..painting import draw_text, paint_box, to_qcolor
from ..widget_base import ElWidget

__all__ = [
    "ElChart",
    "ElChartSeries",
    "ElPieChart",
    "ElPieSlice",
    "ElRadarChart",
    "ElRadarSeries",
]


class ElChartSeries:
    """图表数据系列（对应 WPF ``ElChartSeries``）：名称 + 数值序列 + 可选覆盖颜色。"""

    def __init__(self, name: str = "", values=None, *, color=None, kind: str = "Bar", smooth: bool = False) -> None:
        self.name = "" if name is None else str(name)
        self.values = [float(v) for v in (values or [])]
        self.color = color
        self.kind = str(kind or "Bar")
        self.smooth = bool(smooth)

    @property
    def data(self):
        """``values`` 的别名（与 ElChart 的系列字典格式兼容）。"""
        return self.values

    @data.setter
    def data(self, value) -> None:
        self.values = [float(v) for v in (value or [])]


class ElPieSlice:
    """饼图扇区数据（对应 WPF ``ElPieSlice``）：名称 + 非负数值 + 可选覆盖颜色。"""

    def __init__(self, name: str = "", value: float = 0.0, *, color=None) -> None:
        self.name = "" if name is None else str(name)
        self.value = max(0.0, float(value or 0.0))
        self.color = color


class ElRadarSeries:
    """雷达图数据系列（对应 WPF ``ElRadarSeries``）：名称 + 各维度数值 + 可选覆盖颜色。"""

    def __init__(self, name: str = "", values=None, *, color=None) -> None:
        self.name = "" if name is None else str(name)
        self.values = [float(v) for v in (values or [])]
        self.color = color

    @property
    def data(self):
        """``values`` 的别名（与雷达图系列归一化兼容）。"""
        return self.values

    @data.setter
    def data(self, value) -> None:
        self.values = [float(v) for v in (value or [])]


# ── 通用工具 ─────────────────────────────────────────────────────────────────


def _coerce_color(value) -> ElColor | None:
    """把用户传入的 ElColor / 十六进制字符串转换为 ElColor；无效返回 None。"""
    if value is None:
        return None
    try:
        return ElColor.coerce(value)
    except (TypeError, ValueError):
        return None


def _format_number(value: float, decimals: int | None = None) -> str:
    """格式化数值：整数不带小数，浮点保留必要位数并加千分位。"""
    if value is None or (isinstance(value, float) and (math.isnan(value) or math.isinf(value))):
        return ""
    if decimals is not None:
        text = f"{value:,.{max(0, decimals)}f}"
        if decimals > 0:
            text = text.rstrip("0").rstrip(".")
        return text
    if abs(value - round(value)) < 1e-9:
        return f"{int(round(value)):,}"
    return f"{value:,.2f}".rstrip("0").rstrip(".")


def _nice_step(raw_step: float) -> float:
    """把任意步长取整为 1 / 2 / 2.5 / 5 / 10 × 10^n 的「好看」步长。"""
    if raw_step <= 0 or math.isnan(raw_step) or math.isinf(raw_step):
        return 1.0
    magnitude = 10.0 ** math.floor(math.log10(raw_step))
    residual = raw_step / magnitude
    if residual <= 1.0:
        nice = 1.0
    elif residual <= 2.0:
        nice = 2.0
    elif residual <= 2.5:
        nice = 2.5
    elif residual <= 5.0:
        nice = 5.0
    else:
        nice = 10.0
    return nice * magnitude


def _auto_ticks(data_min: float, data_max: float, target: int = 5) -> tuple[float, float, list[float], float]:
    """根据数据范围生成 4~6 档刻度，返回 ``(lo, hi, ticks, step)``。"""
    lo = min(0.0, data_min) if data_min >= 0 else data_min
    hi = max(0.0, data_max) if data_max <= 0 else data_max
    if math.isclose(lo, hi):
        if lo == 0:
            hi = 1.0
        elif lo > 0:
            hi = lo + abs(lo) * 0.2 + 1.0
        else:
            lo = hi - abs(hi) * 0.2 - 1.0
    span = max(hi - lo, 1e-9)
    step = _nice_step(span / max(1, target - 1))
    # 调整步长使刻度数量落在 4~6 档
    for _ in range(12):
        start = math.floor(lo / step + 1e-9) * step
        end = math.ceil(hi / step - 1e-9) * step
        count = int(round((end - start) / step)) + 1
        if 4 <= count <= 6:
            lo, hi = start, end
            break
        step = _nice_step(step * (1.5 if count > 6 else 0.6))
    start = math.floor(lo / step + 1e-9) * step
    end = math.ceil(hi / step - 1e-9) * step
    count = max(2, int(round((end - start) / step)) + 1)
    ticks = [start + step * index for index in range(count)]
    return start, end, ticks, step


def _normalize_series_list(series: Iterable | None) -> list[dict]:
    """归一化图表系列数据为 ``[{"name", "data", "color"}]``。"""
    result: list[dict] = []
    for item in series or []:
        raw_name = ""
        raw_data: Iterable = []
        raw_color = None
        if isinstance(item, dict):
            raw_name = item.get("name", item.get("label", ""))
            raw_data = item.get("data", item.get("values", [])) or []
            raw_color = item.get("color")
        elif isinstance(item, (list, tuple)):
            raw_data = item
        elif hasattr(item, "data"):
            raw_name = getattr(item, "name", "") or ""
            raw_data = getattr(item, "data", []) or []
            raw_color = getattr(item, "color", None)
        else:
            continue
        values: list[float | None] = []
        for value in raw_data:
            if value is None:
                values.append(None)
                continue
            try:
                values.append(float(value))
            except (TypeError, ValueError):
                values.append(None)
        result.append({"name": str(raw_name or ""), "data": values, "color": raw_color})
    return result


def _series_palette(widget: ElWidget, override: list[ElColor] | None) -> list[ElColor]:
    """默认系列调色板（Primary / Success / Warning / Danger / Info）。"""
    if override:
        return list(override)
    return [
        widget.color("Primary"),
        widget.color("Success"),
        widget.color("Warning"),
        widget.color("Danger"),
        widget.color("Info"),
    ]


def _series_color(widget: ElWidget, raw, index: int, override: list[ElColor] | None) -> ElColor:
    """解析某条系列的颜色：优先显式颜色，否则按顺序取调色板。"""
    explicit = _coerce_color(raw)
    if explicit is not None:
        return explicit
    palette = _series_palette(widget, override)
    return palette[index % len(palette)]


def _paint_tooltip(
    widget: ElWidget,
    painter: QPainter,
    anchor: QPointF,
    rows: list[tuple[str, ElColor | None, str]],
) -> None:
    """在锚点旁绘制深色气泡提示（ElChartTooltip* 令牌）。"""
    if not rows:
        return
    font = widget.make_font("ElChartTooltipFontSize", 400)
    metrics = QFontMetricsF(font)
    row_h = float(widget.token("ElChartTooltipRowHeight"))
    marker = float(widget.token("ElChartTooltipMarkerSize"))
    marker_gap = float(widget.token("ElChartTooltipMarkerGap"))
    pad = widget.token("ElChartTooltipPadding")
    radius = float(widget.token("ElChartTooltipRadius"))
    border_w = float(widget.token("ElChartTooltipBorderWidth")[0])
    offset = float(widget.token("ElChartTooltipOffset"))

    max_text = 0.0
    for title, color, value in rows:
        width = metrics.horizontalAdvance(title)
        if color is not None:
            width = marker + marker_gap + width
        if value:
            width += float(widget.token("ElChartTooltipMarkerGap")) + metrics.horizontalAdvance(value)
        max_text = max(max_text, width)
    width = max_text + pad[0] + pad[2]
    height = row_h * len(rows) + pad[1] + pad[3]
    left = anchor.x() + offset
    top = anchor.y() + offset
    if left + width > widget.width():
        left = anchor.x() - offset - width
    if top + height > widget.height():
        top = anchor.y() - offset - height
    left = max(0.0, min(left, max(0.0, widget.width() - width)))
    top = max(0.0, min(top, max(0.0, widget.height() - height)))
    box = QRectF(left, top, width, height)
    bg = widget.color("TextPrimary")
    paint_box(painter, box, bg=bg, border=bg, border_width=border_w, radius=radius)
    fg = widget.color("BgBase")
    y = top + pad[1]
    for title, color, value in rows:
        x = left + pad[0]
        if color is not None:
            painter.setPen(Qt.PenStyle.NoPen)
            painter.setBrush(to_qcolor(color))
            painter.drawRoundedRect(
                QRectF(x, y + (row_h - marker) / 2.0, marker, marker),
                marker / 2.0,
                marker / 2.0,
            )
            x += marker + marker_gap
        draw_text(
            painter,
            QRectF(x, y, max(0.0, left + width - pad[2] - x), row_h),
            title,
            font,
            fg,
            align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
        )
        if value:
            draw_text(
                painter,
                QRectF(left + pad[0], y, max(0.0, width - pad[0] - pad[2]), row_h),
                value,
                font,
                fg,
                align=Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter,
            )
        y += row_h


class ElChart(ElWidget):
    """通用折线 / 柱状图（对应 WPF ``ElChart`` 的基础能力）。

    支持多系列、分类轴、网格与图例、平滑折线、堆叠柱状 / 堆叠折线以及鼠标悬停提示。
    数据项格式：``{"name": "销量", "data": [120, 200, 150], "color": 可选}``，
    也支持直接传入数值列表（``[[1, 2], [3, 4]]``）。
    """

    def __init__(
        self,
        series: Iterable | None = None,
        *,
        categories: Iterable | None = None,
        chart_type: str = "Line",
        title: str = "",
        show_legend: bool = True,
        show_grid: bool = True,
        smooth: bool = False,
        stack: bool = False,
        y_min: float | None = None,
        y_max: float | None = None,
        palette: Iterable | None = None,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._series: list[dict] = []
        self._categories: list[str] = []
        self._chart_type = self._normalize_chart_type(chart_type)
        self._title = str(title or "")
        self._show_legend = bool(show_legend)
        self._show_grid = bool(show_grid)
        self._smooth = bool(smooth)
        self._stack = bool(stack)
        self._y_min = None if y_min is None else float(y_min)
        self._y_max = None if y_max is None else float(y_max)
        self._palette_override: list[ElColor] | None = None
        if palette:
            coerced = []
            for entry in palette:
                color = _coerce_color(entry)
                if color is not None:
                    coerced.append(color)
            self._palette_override = coerced or None
        self._hover_index = -1
        self._hover_pos = QPointF()
        self._plot_rect = QRectF()
        self._slot_width = 1.0

        min_width = float(self.token("ElChartMinWidth")) + float(self.token("ElChartYAxisLabelWidth"))
        min_height = float(self.token("ElChartMinHeight")) + float(self.token("ElChartAxisLabelHeight"))
        self.setMinimumSize(max(1, int(round(min_width))), max(1, int(round(min_height))))
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Expanding)
        self.setMouseTracking(True)

        if categories is not None:
            self._categories = [str(item) for item in categories]
        if series is not None:
            self._series = _normalize_series_list(series)

    # -- 属性 -------------------------------------------------------------
    @staticmethod
    def _normalize_chart_type(value) -> str:
        text = str(value or "Line").strip().lower()
        return "Bar" if text == "bar" else "Line"

    @property
    def chart_type(self) -> str:
        """图表类型：``"Line"`` 或 ``"Bar"``。"""
        return self._chart_type

    @chart_type.setter
    def chart_type(self, value) -> None:
        normalized = self._normalize_chart_type(value)
        if normalized != self._chart_type:
            self._chart_type = normalized
            self._refresh()

    @property
    def title(self) -> str:
        return self._title

    @title.setter
    def title(self, value: str) -> None:
        self._title = str(value or "")
        self._refresh()

    @property
    def categories(self) -> list[str]:
        return list(self._categories)

    @categories.setter
    def categories(self, values) -> None:
        self._categories = [str(item) for item in (values or [])]
        self._refresh()

    @property
    def series(self) -> list[dict]:
        return [dict(item, data=list(item["data"])) for item in self._series]

    @property
    def show_legend(self) -> bool:
        return self._show_legend

    @show_legend.setter
    def show_legend(self, flag: bool) -> None:
        self._show_legend = bool(flag)
        self._refresh()

    @property
    def show_grid(self) -> bool:
        return self._show_grid

    @show_grid.setter
    def show_grid(self, flag: bool) -> None:
        self._show_grid = bool(flag)
        self._refresh()

    @property
    def smooth(self) -> bool:
        return self._smooth

    @smooth.setter
    def smooth(self, flag: bool) -> None:
        self._smooth = bool(flag)
        self._refresh()

    @property
    def stack(self) -> bool:
        return self._stack

    @stack.setter
    def stack(self, flag: bool) -> None:
        self._stack = bool(flag)
        self._refresh()

    # -- 数据 API ---------------------------------------------------------
    def set_data(self, categories: Iterable | None = None, series: Iterable | None = None) -> None:
        """替换分类与系列数据（传入 ``None`` 的一侧保持不变）。"""
        if categories is not None:
            self._categories = [str(item) for item in categories]
        if series is not None:
            self._series = _normalize_series_list(series)
        self._hover_index = -1
        self._refresh()

    def add_series(self, name: str, data: Iterable, color=None) -> dict:
        """追加一条系列数据并重绘。"""
        item = _normalize_series_list([{"name": name, "data": data, "color": color}])[0]
        self._series.append(item)
        self._refresh()
        return item

    def clear(self) -> None:
        """清空所有分类与系列数据。"""
        self._categories = []
        self._series = []
        self._hover_index = -1
        self._refresh()

    # -- 度量 -------------------------------------------------------------
    def sizeHint(self) -> QSize:  # noqa: N802
        pad = self.token("ElChartPadding")
        width = float(self.token("ElChartMinWidth")) * 3.0
        height = (
            float(self.token("ElChartMinHeight")) * 2.0
            + float(self.token("ElChartTitleHeight"))
            + float(pad[1])
            + float(pad[3])
        )
        return QSize(max(1, int(round(width))), max(1, int(round(height))))

    def _series_name(self, item: dict, index: int) -> str:
        if item.get("name"):
            return item["name"]
        base = self.locale().text("el.chart.series", "系列")
        return f"{base} {index + 1}"

    def _category_count(self) -> int:
        longest = max((len(item["data"]) for item in self._series), default=0)
        return max(longest, len(self._categories))

    def _category_label(self, index: int) -> str:
        if index < len(self._categories):
            return self._categories[index]
        return str(index + 1)

    def _has_data(self) -> bool:
        return any(any(value is not None for value in item["data"]) for item in self._series)

    def _axis_values(self) -> tuple[float, float, list[float], float | None]:
        """计算 Y 轴上下界、刻度数组与步长（显式上下界时步长为 None）。"""
        data_min = math.inf
        data_max = -math.inf
        for item in self._series:
            if self._stack:
                continue
            for value in item["data"]:
                if value is None:
                    continue
                data_min = min(data_min, value)
                data_max = max(data_max, value)
        if self._stack:
            n = self._category_count()
            pos = [0.0] * n
            neg = [0.0] * n
            for item in self._series:
                for index, value in enumerate(item["data"]):
                    if value is None or index >= n:
                        continue
                    if value >= 0:
                        pos[index] += value
                    else:
                        neg[index] += value
            for index in range(n):
                data_min = min(data_min, neg[index])
                data_max = max(data_max, pos[index])
        if data_min is math.inf:
            data_min, data_max = 0.0, 1.0
        if self._y_min is not None and self._y_max is not None:
            lo, hi = self._y_min, self._y_max
            if math.isclose(lo, hi):
                hi = lo + 1.0
            ticks = [lo + (hi - lo) * index / 4.0 for index in range(5)]
            return lo, hi, ticks, None
        if self._y_min is not None:
            data_min = self._y_min
        if self._y_max is not None:
            data_max = self._y_max
        lo, hi, ticks, step = _auto_ticks(data_min, data_max, 5)
        if self._y_min is not None:
            lo = self._y_min
            ticks = [value for value in ticks if value >= lo - step * 1e-6]
            if not ticks or not math.isclose(ticks[0], lo):
                ticks.insert(0, lo)
        if self._y_max is not None:
            hi = self._y_max
            ticks = [value for value in ticks if value <= hi + step * 1e-6]
            if not ticks or not math.isclose(ticks[-1], hi):
                ticks.append(hi)
        if not ticks:
            ticks = [lo, (lo + hi) / 2.0, hi]
        return lo, hi, ticks, step

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        radius = float(self.token("ElChartRadius"))
        border_w = float(self.token("ElChartBorderWidth")[0])
        paint_box(
            painter,
            rect,
            bg=self.color("BgBase"),
            border=self.color("BorderLight"),
            border_width=border_w,
            radius=radius,
        )
        pad = self.token("ElChartPadding")
        inner = rect.adjusted(pad[0], pad[1], -pad[2], -pad[3])
        if inner.width() <= 1 or inner.height() <= 1:
            return
        y = inner.top()
        title_font = self.make_font("ElChartTitleFontSize", int(self.token("ElChartTitleFontWeight")))
        if self._title:
            title_h = float(self.token("ElChartTitleHeight"))
            draw_text(
                painter,
                QRectF(inner.left(), y, inner.width(), title_h),
                self._title,
                title_font,
                self.color("TextPrimary"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
            y += title_h
        if self._show_legend and self._series:
            y = self._paint_legend(painter, QRectF(inner.left(), y, inner.width(), float(self.token("ElChartLegendHeight"))))
        if not self._has_data():
            self._plot_rect = QRectF()
            draw_text(
                painter,
                QRectF(inner.left(), y, inner.width(), max(0.0, inner.bottom() - y)),
                self.locale().text("el.common.noData", "无数据"),
                self.make_font("ElChartLegendFontSize", 400),
                self.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignCenter,
            )
            return

        pad_top_gap = float(self.token("ElChartPlotGap"))
        axis_h = float(self.token("ElChartAxisLabelHeight"))
        label_w = float(self.token("ElChartYAxisLabelWidth"))
        label_gap = float(self.token("ElChartYAxisLabelGap"))
        plot = QRectF(
            inner.left() + label_w + label_gap,
            y + pad_top_gap,
            max(1.0, inner.width() - label_w - label_gap),
            max(1.0, inner.bottom() - y - pad_top_gap - axis_h),
        )
        self._plot_rect = plot
        count = max(1, self._category_count())
        self._slot_width = plot.width() / count

        lo, hi, ticks, step = self._axis_values()
        if math.isclose(lo, hi):
            hi = lo + 1.0

        def map_y(value: float) -> float:
            return plot.bottom() - (value - lo) / (hi - lo) * plot.height()

        label_font = self.make_font("ElChartLabelFontSize", 400)
        label_metrics = QFontMetricsF(label_font)
        grid_pen = QPen(to_qcolor(self.color("BorderLighter")))
        grid_pen.setWidthF(float(self.token("ElChartGridStroke")))
        axis_pen = QPen(to_qcolor(self.color("BorderLight")))
        axis_pen.setWidthF(float(self.token("ElChartAxisStroke")))

        # 网格线与 Y 轴刻度标签
        for tick in ticks:
            tick_y = map_y(tick)
            if self._show_grid:
                painter.setPen(grid_pen)
                painter.drawLine(QPointF(plot.left(), tick_y), QPointF(plot.right(), tick_y))
            decimals = None
            if step is not None and step < 1:
                decimals = min(2, max(0, int(math.ceil(-math.log10(step)))))
            label = _format_number(tick, decimals)
            draw_text(
                painter,
                QRectF(
                    inner.left(),
                    tick_y - label_metrics.height() / 2.0,
                    max(0.0, label_w),
                    label_metrics.height(),
                ),
                label,
                label_font,
                self.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter,
            )

        # 坐标轴
        painter.setPen(axis_pen)
        painter.drawLine(QPointF(plot.left(), plot.top()), QPointF(plot.left(), plot.bottom()))
        base_value = min(max(0.0, lo), hi)
        zero_y = map_y(base_value)
        if lo < 0 < hi:
            painter.drawLine(QPointF(plot.left(), zero_y), QPointF(plot.right(), zero_y))
        painter.drawLine(QPointF(plot.left(), plot.bottom()), QPointF(plot.right(), plot.bottom()))

        # X 轴标签
        max_label_w = max((label_metrics.horizontalAdvance(self._category_label(i)) for i in range(count)), default=0.0)
        step_skip = max(1, int(math.ceil((max_label_w + float(self.token("ElChartPlotGap"))) / max(1.0, self._slot_width))))
        for index in range(count):
            center_x = plot.left() + (index + 0.5) * self._slot_width
            if index % step_skip != 0:
                continue
            draw_text(
                painter,
                QRectF(
                    center_x - self._slot_width / 2.0,
                    plot.bottom(),
                    self._slot_width,
                    axis_h,
                ),
                self._category_label(index),
                label_font,
                self.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignCenter,
                elide=True,
            )

        if self._chart_type == "Bar":
            self._paint_bars(painter, plot, count, lo, hi, map_y, base_value)
        else:
            self._paint_lines(painter, plot, count, map_y)

        if 0 <= self._hover_index < count:
            center_x = plot.left() + (self._hover_index + 0.5) * self._slot_width
            if self._hover_pos.x() >= plot.left() - self._slot_width and self._hover_pos.x() <= plot.right() + self._slot_width:
                highlight_pen = QPen(to_qcolor(self.color("Primary")))
                highlight_pen.setWidthF(float(self.token("ElChartGridStroke")))
                highlight_pen.setStyle(Qt.PenStyle.DashLine)
                painter.setPen(highlight_pen)
                painter.drawLine(QPointF(center_x, plot.top()), QPointF(center_x, plot.bottom()))
            self._paint_hover_tooltip(painter, count)

    def _paint_legend(self, painter: QPainter, row: QRectF) -> float:
        font = self.make_font("ElChartLegendFontSize", 400)
        metrics = QFontMetricsF(font)
        marker = float(self.token("ElChartLegendMarkerSize"))
        gap = float(self.token("ElChartLegendGap"))
        marker_gap = float(self.token("ElChartLegendMarkerTextGap"))
        x = row.left()
        right = row.right()
        for index, item in enumerate(self._series):
            name = self._series_name(item, index)
            text_w = metrics.horizontalAdvance(name)
            item_w = marker + marker_gap + text_w
            if x + item_w > right + 0.5 and x > row.left():
                break
            color = _series_color(self, item.get("color"), index, self._palette_override)
            painter.setPen(Qt.PenStyle.NoPen)
            painter.setBrush(to_qcolor(color))
            marker_y = row.center().y() - marker / 2.0
            painter.drawRoundedRect(
                QRectF(x, marker_y, marker, marker),
                min(marker / 2.0, float(self.token("ElCornerRadiusSmall"))),
                min(marker / 2.0, float(self.token("ElCornerRadiusSmall"))),
            )
            draw_text(
                painter,
                QRectF(x + marker + marker_gap, row.top(), text_w + 2.0, row.height()),
                name,
                font,
                self.color("TextRegular"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            )
            x += item_w + gap
        return row.bottom()

    def _paint_lines(self, painter: QPainter, plot: QRectF, count: int, map_y) -> None:
        line_w = float(self.token("ElChartLineStroke"))
        point_r = float(self.token("ElChartPointRadius"))
        pos = [0.0] * count
        neg = [0.0] * count
        for index, item in enumerate(self._series):
            color = _series_color(self, item.get("color"), index, self._palette_override)
            pen = QPen(to_qcolor(color))
            pen.setWidthF(line_w)
            pen.setCapStyle(Qt.PenCapStyle.RoundCap)
            pen.setJoinStyle(Qt.PenJoinStyle.RoundJoin)
            segments: list[list[QPointF]] = []
            current: list[QPointF] = []
            points: list[tuple[int, float]] = []
            for c_index in range(count):
                value = item["data"][c_index] if c_index < len(item["data"]) else None
                if value is None:
                    if current:
                        segments.append(current)
                        current = []
                    continue
                if self._stack:
                    if value >= 0:
                        stacked = pos[c_index] + value
                        pos[c_index] = stacked
                    else:
                        stacked = neg[c_index] + value
                        neg[c_index] = stacked
                    plot_value = stacked
                else:
                    plot_value = value
                x = plot.left() + (c_index + 0.5) * self._slot_width
                y = map_y(plot_value)
                point = QPointF(x, y)
                current.append(point)
                points.append((c_index, plot_value))
            if current:
                segments.append(current)

            painter.setPen(pen)
            painter.setBrush(Qt.BrushStyle.NoBrush)
            for segment in segments:
                if len(segment) == 1:
                    continue
                path = QPainterPath()
                path.moveTo(segment[0])
                if self._smooth and len(segment) > 2:
                    for index in range(1, len(segment)):
                        prev = segment[index - 1]
                        cur = segment[index]
                        mid_x = (prev.x() + cur.x()) / 2.0
                        path.cubicTo(QPointF(mid_x, prev.y()), QPointF(mid_x, cur.y()), cur)
                else:
                    for point in segment[1:]:
                        path.lineTo(point)
                painter.drawPath(path)

            painter.setPen(Qt.PenStyle.NoPen)
            for c_index, plot_value in points:
                x = plot.left() + (c_index + 0.5) * self._slot_width
                y = map_y(plot_value)
                r = point_r * (1.6 if c_index == self._hover_index else 1.0)
                painter.setBrush(to_qcolor(color))
                painter.drawEllipse(QPointF(x, y), r, r)

    def _paint_bars(
        self,
        painter: QPainter,
        plot: QRectF,
        count: int,
        lo: float,
        hi: float,
        map_y,
        base_value: float,
    ) -> None:
        radius = float(self.token("ElChartBarRadius"))
        gap_ratio = float(self.token("ElChartBarInnerGapRatio"))
        spacing = float(self.token("ElChartBarSpacing"))
        base_y = map_y(base_value)
        series_count = max(1, len(self._series))
        if self._stack:
            pos = [0.0] * count
            neg = [0.0] * count
            for c_index in range(count):
                slot_left = plot.left() + c_index * self._slot_width
                bar_w = max(1.0, self._slot_width * (1.0 - gap_ratio))
                bar_x = slot_left + (self._slot_width - bar_w) / 2.0
                for s_index, item in enumerate(self._series):
                    value = item["data"][c_index] if c_index < len(item["data"]) else None
                    if value is None or value == 0:
                        continue
                    color = _series_color(self, item.get("color"), s_index, self._palette_override)
                    if value >= 0:
                        low = pos[c_index]
                        high = low + value
                        pos[c_index] = high
                    else:
                        low = neg[c_index]
                        high = low + value
                        neg[c_index] = high
                    y0 = map_y(low)
                    y1 = map_y(high)
                    top, bottom = min(y0, y1), max(y0, y1)
                    if bottom - top <= 0:
                        continue
                    painter.setPen(Qt.PenStyle.NoPen)
                    painter.setBrush(to_qcolor(color))
                    painter.drawRoundedRect(
                        QRectF(bar_x, top, bar_w, bottom - top),
                        min(radius, bar_w / 2.0, (bottom - top) / 2.0),
                        min(radius, bar_w / 2.0, (bottom - top) / 2.0),
                    )
            return

        group_w = max(1.0, self._slot_width * (1.0 - gap_ratio))
        bar_w = max(1.0, (group_w - spacing * (series_count - 1)) / series_count)
        for c_index in range(count):
            slot_left = plot.left() + c_index * self._slot_width
            group_left = slot_left + (self._slot_width - group_w) / 2.0
            for s_index, item in enumerate(self._series):
                value = item["data"][c_index] if c_index < len(item["data"]) else None
                if value is None:
                    continue
                color = _series_color(self, item.get("color"), s_index, self._palette_override)
                bar_x = group_left + s_index * (bar_w + spacing)
                y0 = base_y
                y1 = map_y(value)
                top, bottom = min(y0, y1), max(y0, y1)
                if bottom - top <= 0:
                    continue
                painter.setPen(Qt.PenStyle.NoPen)
                painter.setBrush(to_qcolor(color))
                painter.drawRoundedRect(
                    QRectF(bar_x, top, bar_w, bottom - top),
                    min(radius, bar_w / 2.0, (bottom - top) / 2.0),
                    min(radius, bar_w / 2.0, (bottom - top) / 2.0),
                )
                if c_index == self._hover_index:
                    highlight = QPen(to_qcolor(self.color("TextPrimary")))
                    highlight.setWidthF(float(self.token("ElChartAxisStroke")))
                    painter.setPen(highlight)
                    painter.setBrush(Qt.BrushStyle.NoBrush)
                    painter.drawRoundedRect(
                        QRectF(bar_x, top, bar_w, bottom - top),
                        min(radius, bar_w / 2.0, (bottom - top) / 2.0),
                        min(radius, bar_w / 2.0, (bottom - top) / 2.0),
                    )

    def _paint_hover_tooltip(self, painter: QPainter, count: int) -> None:
        if not (0 <= self._hover_index < count):
            return
        rows: list[tuple[str, ElColor | None, str]] = [(self._category_label(self._hover_index), None, "")]
        for index, item in enumerate(self._series):
            value = item["data"][self._hover_index] if self._hover_index < len(item["data"]) else None
            if value is None:
                continue
            color = _series_color(self, item.get("color"), index, self._palette_override)
            rows.append((self._series_name(item, index), color, _format_number(value)))
        if len(rows) <= 1:
            return
        _paint_tooltip(self, painter, self._hover_pos, rows)

    # -- 交互 -------------------------------------------------------------
    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        pos = event.position()
        self._hover_pos = QPointF(pos)
        plot = self._plot_rect
        index = -1
        if plot.width() > 0 and self._slot_width > 0:
            if plot.left() <= pos.x() <= plot.right() and plot.top() <= pos.y() <= plot.bottom() + float(self.token("ElChartAxisLabelHeight")):
                index = int((pos.x() - plot.left()) / self._slot_width)
                index = max(0, min(self._category_count() - 1, index))
        if index != self._hover_index:
            self._hover_index = index
            self.update()
        elif index >= 0:
            self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_index != -1:
            self._hover_index = -1
            self.update()
        super().leaveEvent(event)


class ElPieChart(ElWidget):
    """饼图 / 环形图。

    ``data`` 接受 ``[{"name": "A", "value": 10, "color": 可选}]`` 或 ``[("A", 10)]``；
    ``donut=True`` 时中心镂空，可通过 ``center_text`` 自定义中心文案（默认显示总值）。
    """

    def __init__(
        self,
        data: Iterable | None = None,
        *,
        donut: bool = False,
        title: str = "",
        show_legend: bool = True,
        inner_ratio: float = 0.6,
        center_text: str = "",
        palette: Iterable | None = None,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._data: list[dict] = []
        self._donut = bool(donut)
        self._title = str(title or "")
        self._show_legend = bool(show_legend)
        self._inner_ratio = max(0.0, min(0.95, float(inner_ratio)))
        self._center_text = str(center_text or "")
        self._palette_override: list[ElColor] | None = None
        if palette:
            coerced = [_coerce_color(entry) for entry in palette]
            self._palette_override = [c for c in coerced if c is not None] or None
        self._hover_index = -1
        self._hover_pos = QPointF()
        self._pie_center = QPointF()
        self._outer_radius = 0.0
        self._inner_radius = 0.0
        self._slice_angles: list[tuple[float, float]] = []
        min_width = float(self.token("ElChartMinWidth")) + float(self.token("ElChartYAxisLabelWidth"))
        min_height = float(self.token("ElChartMinHeight")) + float(self.token("ElChartAxisLabelHeight"))
        self.setMinimumSize(max(1, int(round(min_width))), max(1, int(round(min_height))))
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Expanding)
        self.setMouseTracking(True)
        if data is not None:
            self._data = self._normalize_data(data)

    # -- 数据与属性 -------------------------------------------------------
    @staticmethod
    def _normalize_data(data: Iterable | None) -> list[dict]:
        result: list[dict] = []
        for item in data or []:
            name = ""
            value = 0.0
            color = None
            if isinstance(item, dict):
                name = str(item.get("name", item.get("label", "")))
                raw_value = item.get("value", 0)
                color = item.get("color")
            elif isinstance(item, (tuple, list)):
                if len(item) >= 1:
                    name = str(item[0])
                raw_value = item[1] if len(item) >= 2 else 0
                color = item[2] if len(item) >= 3 else None
            elif hasattr(item, "value"):
                name = str(getattr(item, "name", "") or "")
                raw_value = getattr(item, "value", 0)
                color = getattr(item, "color", None)
            else:
                continue
            try:
                value = max(0.0, float(raw_value))
            except (TypeError, ValueError):
                value = 0.0
            result.append({"name": name, "value": value, "color": color})
        return result

    @property
    def data(self) -> list[dict]:
        return [dict(item) for item in self._data]

    @data.setter
    def data(self, values) -> None:
        self.set_data(values)

    @property
    def donut(self) -> bool:
        return self._donut

    @donut.setter
    def donut(self, flag: bool) -> None:
        self._donut = bool(flag)
        self._refresh()

    @property
    def inner_ratio(self) -> float:
        return self._inner_ratio

    @inner_ratio.setter
    def inner_ratio(self, value: float) -> None:
        self._inner_ratio = max(0.0, min(0.95, float(value)))
        self._refresh()

    @property
    def center_text(self) -> str:
        return self._center_text

    @center_text.setter
    def center_text(self, value: str) -> None:
        self._center_text = str(value or "")
        self._refresh()

    @property
    def title(self) -> str:
        return self._title

    @title.setter
    def title(self, value: str) -> None:
        self._title = str(value or "")
        self._refresh()

    @property
    def show_legend(self) -> bool:
        return self._show_legend

    @show_legend.setter
    def show_legend(self, flag: bool) -> None:
        self._show_legend = bool(flag)
        self._refresh()

    def set_data(self, data: Iterable | None) -> None:
        """替换饼图数据。"""
        self._data = self._normalize_data(data)
        self._hover_index = -1
        self._refresh()

    def add_slice(self, name: str, value: float, color=None) -> dict:
        """追加一个扇区并重绘。"""
        item = self._normalize_data([(name, value, color)])[0]
        self._data.append(item)
        self._refresh()
        return item

    def clear(self) -> None:
        """清空所有扇区数据。"""
        self._data = []
        self._hover_index = -1
        self._refresh()

    # -- 度量 -------------------------------------------------------------
    def sizeHint(self) -> QSize:  # noqa: N802
        width = float(self.token("ElChartMinWidth")) * 3.0
        height = float(self.token("ElControlHeightDefault")) * 10.0
        return QSize(max(1, int(round(width))), max(1, int(round(height))))

    def _slice_color(self, index: int) -> ElColor:
        item = self._data[index]
        return _series_color(self, item.get("color"), index, self._palette_override)

    def _total(self) -> float:
        return sum(item["value"] for item in self._data)

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        radius = float(self.token("ElChartRadius"))
        border_w = float(self.token("ElChartBorderWidth")[0])
        paint_box(
            painter,
            rect,
            bg=self.color("BgBase"),
            border=self.color("BorderLight"),
            border_width=border_w,
            radius=radius,
        )
        pad = self.token("ElChartPadding")
        inner = rect.adjusted(pad[0], pad[1], -pad[2], -pad[3])
        if inner.width() <= 1 or inner.height() <= 1:
            return
        y = inner.top()
        if self._title:
            title_h = float(self.token("ElChartTitleHeight"))
            draw_text(
                painter,
                QRectF(inner.left(), y, inner.width(), title_h),
                self._title,
                self.make_font("ElChartTitleFontSize", int(self.token("ElChartTitleFontWeight"))),
                self.color("TextPrimary"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
            y += title_h
        area = QRectF(inner.left(), y, inner.width(), max(0.0, inner.bottom() - y))
        total = self._total()
        if total <= 0 or not self._data:
            self._pie_center = QPointF()
            self._outer_radius = 0.0
            self._slice_angles = []
            draw_text(
                painter,
                area,
                self.locale().text("el.common.noData", "无数据"),
                self.make_font("ElChartLegendFontSize", 400),
                self.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignCenter,
            )
            return

        legend_font = self.make_font("ElChartLegendFontSize", 400)
        legend_metrics = QFontMetricsF(legend_font)
        marker = float(self.token("ElChartLegendMarkerSize"))
        marker_gap = float(self.token("ElChartLegendMarkerTextGap"))
        legend_gap = float(self.token("ElChartLegendGap"))
        legend_row_h = float(self.token("ElChartLegendHeight"))
        percent_texts = [f"{item['value'] / total * 100.0:.0f}%" for item in self._data]
        percent_width = max((legend_metrics.horizontalAdvance(text) for text in percent_texts), default=0.0)
        name_width = max((legend_metrics.horizontalAdvance(item["name"] or "") for item in self._data), default=0.0)
        legend_w = 0.0
        if self._show_legend:
            legend_w = min(
                max(0.0, area.width() * 0.45),
                marker + marker_gap + name_width + legend_gap + percent_width,
            )
            if legend_w < marker + marker_gap + float(self.token("ElChartLegendGap")):
                legend_w = 0.0
        pie_area = QRectF(
            area.left(),
            area.top(),
            max(1.0, area.width() - (legend_w + legend_gap if legend_w else 0.0)),
            area.height(),
        )
        hover_offset = float(self.token("ElChartPieHoverOffset"))
        radius_outer = max(1.0, min(pie_area.width(), pie_area.height()) / 2.0 - hover_offset)
        center = pie_area.center()
        self._pie_center = QPointF(center)
        self._outer_radius = radius_outer
        inner_radius = radius_outer * self._inner_ratio if self._donut else 0.0
        self._inner_radius = inner_radius
        pie_rect = QRectF(center.x() - radius_outer, center.y() - radius_outer, radius_outer * 2.0, radius_outer * 2.0)
        bg = self.color("BgBase")
        gap = float(self.token("ElChartPieGap"))
        self._slice_angles = []
        start_deg = 0.0
        for index, item in enumerate(self._data):
            sweep = item["value"] / total * 360.0 if total > 0 else 0.0
            self._slice_angles.append((start_deg, sweep))
            start_deg += sweep

        for index, item in enumerate(self._data):
            start, sweep = self._slice_angles[index]
            if sweep <= 0:
                continue
            color = self._slice_color(index)
            offset = QPointF(0.0, 0.0)
            if index == self._hover_index:
                mid = math.radians(start + sweep / 2.0 - 90.0)
                offset = QPointF(math.cos(mid) * hover_offset, math.sin(mid) * hover_offset)
            slice_rect = pie_rect.translated(offset)
            pen = QPen(to_qcolor(bg))
            pen.setWidthF(max(0.0, gap))
            painter.setPen(pen)
            painter.setBrush(to_qcolor(color))
            qt_start = int(round((90.0 - start) * 16.0))
            qt_span = int(round(-sweep * 16.0))
            painter.drawPie(slice_rect, qt_start, qt_span)
            if sweep >= float(self.token("ElChartPiePercentMinSweep")):
                ratio = float(self.token("ElChartPiePercentRadiusRatio"))
                if self._donut:
                    label_r = (radius_outer + inner_radius) / 2.0
                else:
                    label_r = radius_outer * ratio
                mid = math.radians(start + sweep / 2.0 - 90.0)
                lx = center.x() + offset.x() + math.cos(mid) * label_r
                ly = center.y() + offset.y() + math.sin(mid) * label_r
                percent_font = self.make_font("ElChartPiePercentFontSize", 500)
                pw = float(self.token("ElChartPiePercentWidth"))
                ph = float(self.token("ElChartPiePercentHeight"))
                draw_text(
                    painter,
                    QRectF(lx - pw / 2.0, ly - ph / 2.0, pw, ph),
                    percent_texts[index],
                    percent_font,
                    self.color("White"),
                    align=Qt.AlignmentFlag.AlignCenter,
                )

        if self._donut:
            hole_radius = max(0.0, inner_radius)
            painter.setPen(Qt.PenStyle.NoPen)
            painter.setBrush(to_qcolor(bg))
            painter.drawEllipse(center, hole_radius, hole_radius)
            label = self._center_text or _format_number(total)
            if label and hole_radius > 0:
                center_font = self.make_font(
                    "ElChartTitleFontSize", int(self.token("ElChartTitleFontWeight"))
                )
                available = hole_radius * math.sqrt(2.0)
                draw_text(
                    painter,
                    QRectF(center.x() - available / 2.0, center.y() - available / 4.0, available, available / 2.0),
                    label,
                    center_font,
                    self.color("TextPrimary"),
                    align=Qt.AlignmentFlag.AlignCenter,
                    elide=True,
                )

        if self._show_legend and legend_w > 0:
            legend_left = area.right() - legend_w
            row_h = min(float(legend_row_h), max(1.0, area.height() / max(1, len(self._data))))
            top = area.top()
            painter.save()
            painter.setClipRect(area)
            for index, item in enumerate(self._data):
                row_rect = QRectF(legend_left, top + index * row_h, legend_w, row_h)
                if row_rect.top() >= area.bottom():
                    break
                color = self._slice_color(index)
                marker_y = row_rect.center().y() - marker / 2.0
                painter.setPen(Qt.PenStyle.NoPen)
                painter.setBrush(to_qcolor(color))
                painter.drawRoundedRect(
                    QRectF(row_rect.left(), marker_y, marker, marker),
                    min(marker / 2.0, float(self.token("ElCornerRadiusSmall"))),
                    min(marker / 2.0, float(self.token("ElCornerRadiusSmall"))),
                )
                text_left = row_rect.left() + marker + marker_gap
                percent_left = row_rect.right() - percent_width
                name_color = self.color("TextPrimary" if index == self._hover_index else "TextRegular")
                draw_text(
                    painter,
                    QRectF(text_left, row_rect.top(), max(0.0, percent_left - legend_gap - text_left), row_rect.height()),
                    item["name"] or "",
                    legend_font,
                    name_color,
                    align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                    elide=True,
                )
                draw_text(
                    painter,
                    QRectF(percent_left, row_rect.top(), percent_width, row_rect.height()),
                    percent_texts[index],
                    legend_font,
                    self.color("TextSecondary"),
                    align=Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter,
                )
                top += row_h
            painter.restore()

        if self._hover_index >= 0 and self._hover_index < len(self._data):
            item = self._data[self._hover_index]
            color = self._slice_color(self._hover_index)
            _paint_tooltip(
                self,
                painter,
                self._hover_pos,
                [(item["name"] or "", color, f"{_format_number(item['value'])} ({percent_texts[self._hover_index]})")],
            )

    # -- 交互 -------------------------------------------------------------
    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        pos = event.position()
        self._hover_pos = QPointF(pos)
        index = -1
        if self._outer_radius > 0 and self._slice_angles:
            dx = pos.x() - self._pie_center.x()
            dy = pos.y() - self._pie_center.y()
            dist = math.hypot(dx, dy)
            if dist <= self._outer_radius and dist >= self._inner_radius:
                angle = (math.degrees(math.atan2(dy, dx)) + 90.0) % 360.0
                for slice_index, (start, sweep) in enumerate(self._slice_angles):
                    if start <= angle < start + sweep:
                        index = slice_index
                        break
        if index != self._hover_index:
            self._hover_index = index
            self.update()
        elif index >= 0:
            self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_index != -1:
            self._hover_index = -1
            self.update()
        super().leaveEvent(event)


class ElRadarChart(ElWidget):
    """雷达图。

    ``indicators`` 为 ``[{"name": "攻击", "max": 100}]`` 或字符串列表（默认最大值 100）；
    ``series`` 为 ``[{"name": "角色 A", "values": [80, 60, 70]}]``。
    """

    def __init__(
        self,
        indicators: Iterable | None = None,
        *,
        series: Iterable | None = None,
        title: str = "",
        show_legend: bool = True,
        max_value: float | None = None,
        levels: int = 4,
        palette: Iterable | None = None,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._indicators: list[dict] = []
        self._series: list[dict] = []
        self._title = str(title or "")
        self._show_legend = bool(show_legend)
        self._max_value = None if max_value is None else float(max_value)
        self._levels = max(1, int(levels))
        self._palette_override: list[ElColor] | None = None
        if palette:
            coerced = [_coerce_color(entry) for entry in palette]
            self._palette_override = [c for c in coerced if c is not None] or None
        min_width = float(self.token("ElChartMinWidth")) + float(self.token("ElChartYAxisLabelWidth"))
        min_height = float(self.token("ElChartMinHeight")) + float(self.token("ElChartAxisLabelHeight"))
        self.setMinimumSize(max(1, int(round(min_width))), max(1, int(round(min_height))))
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Expanding)
        if indicators is not None:
            self._indicators = self._normalize_indicators(indicators)
        if series is not None:
            self._series = _normalize_series_list(series)

    # -- 数据与属性 -------------------------------------------------------
    def _normalize_indicators(self, indicators: Iterable | None) -> list[dict]:
        result: list[dict] = []
        for item in indicators or []:
            if isinstance(item, dict):
                name = str(item.get("name", item.get("label", "")))
                raw_max = item.get("max", self._max_value if self._max_value is not None else 100.0)
            else:
                name = str(item)
                raw_max = self._max_value if self._max_value is not None else 100.0
            try:
                maximum = float(raw_max)
            except (TypeError, ValueError):
                maximum = 100.0
            if self._max_value is not None:
                maximum = self._max_value
            if maximum <= 0:
                maximum = 1.0
            result.append({"name": name, "max": maximum})
        return result

    @property
    def indicators(self) -> list[dict]:
        return [dict(item) for item in self._indicators]

    @property
    def series(self) -> list[dict]:
        return [dict(item, data=list(item["data"])) for item in self._series]

    @property
    def title(self) -> str:
        return self._title

    @title.setter
    def title(self, value: str) -> None:
        self._title = str(value or "")
        self._refresh()

    @property
    def show_legend(self) -> bool:
        return self._show_legend

    @show_legend.setter
    def show_legend(self, flag: bool) -> None:
        self._show_legend = bool(flag)
        self._refresh()

    @property
    def levels(self) -> int:
        return self._levels

    @levels.setter
    def levels(self, value: int) -> None:
        self._levels = max(1, int(value))
        self._refresh()

    def set_data(self, indicators: Iterable | None = None, series: Iterable | None = None) -> None:
        """替换指标与系列数据（传入 ``None`` 的一侧保持不变）。"""
        if indicators is not None:
            self._indicators = self._normalize_indicators(indicators)
        if series is not None:
            self._series = _normalize_series_list(series)
        self._refresh()

    def clear(self) -> None:
        """清空指标与系列数据。"""
        self._indicators = []
        self._series = []
        self._refresh()

    # -- 度量 -------------------------------------------------------------
    def sizeHint(self) -> QSize:  # noqa: N802
        width = float(self.token("ElChartMinWidth")) * 3.0
        height = float(self.token("ElControlHeightDefault")) * 10.0
        return QSize(max(1, int(round(width))), max(1, int(round(height))))

    def _series_name(self, item: dict, index: int) -> str:
        if item.get("name"):
            return item["name"]
        base = self.locale().text("el.chart.series", "系列")
        return f"{base} {index + 1}"

    def _paint_legend(self, painter: QPainter, row: QRectF) -> float:
        font = self.make_font("ElChartLegendFontSize", 400)
        metrics = QFontMetricsF(font)
        marker = float(self.token("ElChartLegendMarkerSize"))
        gap = float(self.token("ElChartLegendGap"))
        marker_gap = float(self.token("ElChartLegendMarkerTextGap"))
        x = row.left()
        for index, item in enumerate(self._series):
            name = self._series_name(item, index)
            text_w = metrics.horizontalAdvance(name)
            item_w = marker + marker_gap + text_w
            if x + item_w > row.right() + 0.5 and x > row.left():
                break
            color = _series_color(self, item.get("color"), index, self._palette_override)
            painter.setPen(Qt.PenStyle.NoPen)
            painter.setBrush(to_qcolor(color))
            painter.drawRoundedRect(
                QRectF(x, row.center().y() - marker / 2.0, marker, marker),
                min(marker / 2.0, float(self.token("ElCornerRadiusSmall"))),
                min(marker / 2.0, float(self.token("ElCornerRadiusSmall"))),
            )
            draw_text(
                painter,
                QRectF(x + marker + marker_gap, row.top(), text_w + 2.0, row.height()),
                name,
                font,
                self.color("TextRegular"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            )
            x += item_w + gap
        return row.bottom()

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        paint_box(
            painter,
            rect,
            bg=self.color("BgBase"),
            border=self.color("BorderLight"),
            border_width=float(self.token("ElChartBorderWidth")[0]),
            radius=float(self.token("ElChartRadius")),
        )
        pad = self.token("ElChartPadding")
        inner = rect.adjusted(pad[0], pad[1], -pad[2], -pad[3])
        if inner.width() <= 1 or inner.height() <= 1:
            return
        y = inner.top()
        if self._title:
            title_h = float(self.token("ElChartTitleHeight"))
            draw_text(
                painter,
                QRectF(inner.left(), y, inner.width(), title_h),
                self._title,
                self.make_font("ElChartTitleFontSize", int(self.token("ElChartTitleFontWeight"))),
                self.color("TextPrimary"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
            y += title_h
        if self._show_legend and self._series:
            y = self._paint_legend(painter, QRectF(inner.left(), y, inner.width(), float(self.token("ElChartLegendHeight"))))
        area = QRectF(inner.left(), y, inner.width(), max(0.0, inner.bottom() - y))
        if not self._indicators:
            draw_text(
                painter,
                area,
                self.locale().text("el.common.noData", "无数据"),
                self.make_font("ElChartLegendFontSize", 400),
                self.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignCenter,
            )
            return

        count = len(self._indicators)
        label_reserve = float(self.token("ElChartRadarLabelReserve"))
        label_offset = float(self.token("ElChartRadarLabelOffset"))
        label_width = float(self.token("ElChartRadarLabelWidth"))
        label_height = float(self.token("ElChartRadarLabelHeight"))
        label_font = self.make_font("ElChartLabelFontSize", 400)
        label_metrics = QFontMetricsF(label_font)
        half_w = area.width() / 2.0
        half_h = area.height() / 2.0
        radius = max(1.0, min(half_w, half_h) - label_reserve)
        if radius <= 2:
            radius = max(1.0, min(half_w, half_h) * 0.6)
        center = area.center()

        def angle_at(index: int) -> float:
            return math.radians(-90.0 + 360.0 * index / count)

        def point_at(index: int, ratio: float) -> QPointF:
            angle = angle_at(index)
            return QPointF(
                center.x() + math.cos(angle) * radius * ratio,
                center.y() + math.sin(angle) * radius * ratio,
            )

        grid_pen = QPen(to_qcolor(self.color("BorderLight")))
        grid_pen.setWidthF(float(self.token("ElChartGridStroke")))
        spoke_pen = QPen(to_qcolor(self.color("BorderLighter")))
        spoke_pen.setWidthF(float(self.token("ElChartGridStroke")))
        for level in range(1, self._levels + 1):
            ratio = level / float(self._levels)
            polygon = QPolygonF([point_at(index, ratio) for index in range(count)])
            painter.setPen(grid_pen)
            painter.setBrush(Qt.BrushStyle.NoBrush)
            painter.drawPolygon(polygon)
        for index in range(count):
            painter.setPen(spoke_pen)
            painter.drawLine(center, point_at(index, 1.0))

        # 指标标签
        for index, indicator in enumerate(self._indicators):
            angle = angle_at(index)
            cos_a = math.cos(angle)
            sin_a = math.sin(angle)
            tip = point_at(index, 1.0)
            offset_x = cos_a * label_offset
            offset_y = sin_a * label_offset
            text_w = label_metrics.horizontalAdvance(indicator["name"])
            box_w = max(1.0, min(label_width, min(text_w, max(1.0, area.width() - 2.0))))
            box_h = max(label_height, label_metrics.height())
            if cos_a > 0.25:
                left = tip.x() + offset_x
                align = Qt.AlignmentFlag.AlignLeft
            elif cos_a < -0.25:
                left = tip.x() + offset_x - box_w
                align = Qt.AlignmentFlag.AlignRight
            else:
                left = tip.x() + offset_x - box_w / 2.0
                align = Qt.AlignmentFlag.AlignHCenter
            top = tip.y() + offset_y - box_h / 2.0
            left = max(area.left(), min(left, area.right() - box_w))
            top = max(area.top(), min(top, area.bottom() - box_h))
            draw_text(
                painter,
                QRectF(left, top, box_w, box_h),
                indicator["name"],
                label_font,
                self.color("TextSecondary"),
                align=align | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )

        # 数据多边形
        fill_opacity = max(0.0, min(1.0, float(self.token("ElChartRadarFillOpacity"))))
        stroke = float(self.token("ElChartRadarStroke"))
        point_r = float(self.token("ElChartPointRadius"))
        for s_index, item in enumerate(self._series):
            color = _series_color(self, item.get("color"), s_index, self._palette_override)
            vertices: list[QPointF] = []
            for index, indicator in enumerate(self._indicators):
                value = item["data"][index] if index < len(item["data"]) else None
                if value is None:
                    value = 0.0
                ratio = max(0.0, min(1.0, value / indicator["max"]))
                vertices.append(point_at(index, ratio))
            if not vertices:
                continue
            polygon = QPolygonF(vertices)
            fill_color = color.with_alpha(int(round(fill_opacity * 255)))
            painter.setPen(QPen(to_qcolor(color), stroke))
            painter.setBrush(to_qcolor(fill_color))
            painter.drawPolygon(polygon)
            painter.setPen(Qt.PenStyle.NoPen)
            painter.setBrush(to_qcolor(color))
            for vertex in vertices:
                painter.drawEllipse(vertex, point_r, point_r)

        if not self._series:
            draw_text(
                painter,
                QRectF(center.x() - label_width / 2.0, center.y() - label_height / 2.0, label_width, label_height),
                self.locale().text("el.common.noData", "无数据"),
                self.make_font("ElChartLegendFontSize", 400),
                self.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignCenter,
                elide=True,
            )
