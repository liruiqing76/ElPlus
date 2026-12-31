"""排版与布局辅助控件：ElText / ElTitle / ElParagraph / ElLink / ElDivider / ElSpace / ElStatistic。"""

from __future__ import annotations

from decimal import Decimal, ROUND_HALF_UP

from PySide6.QtCore import QEvent, QPointF, QRectF, QSize, Qt, QTimer
from PySide6.QtGui import QFontMetricsF, QPen
from PySide6.QtWidgets import QApplication, QBoxLayout, QSizePolicy, QWidget

from .._signal import ElSignal
from ..icons import ElIcons
from ..painting import draw_text, make_font, paint_box, text_width, to_qcolor
from ..theme import ElTheme
from .base import el_property
from .base_widget import ElWidget
from .enums import (
    ElBorderStyle,
    ElContentPosition,
    ElDirection,
    ElDividerDirection,
    ElLinkType,
    ElTextType,
    coerce_enum,
)
from .flow_layout import FlowLayout
from .helpers import normalize_type_name, type_token


def _copy_text(text: str) -> None:
    clipboard = QApplication.clipboard()
    if clipboard is not None:
        clipboard.setText(text)


class _CopyableMixin:
    """段落 / 文本 / 标题共用的「复制」图标绘制与点击处理。"""

    copied: ElSignal

    def _init_copy_state(self) -> None:
        self.copied = ElSignal()
        self._copy_rect = QRectF()
        self._copied_recently = False
        self._copied_timer = QTimer(self)
        self._copied_timer.setSingleShot(True)
        self._copied_timer.setInterval(1200)
        self._copied_timer.timeout.connect(self._clear_copied)

    def _clear_copied(self) -> None:
        self._copied_recently = False
        self.update()

    def copy(self) -> None:
        """复制文本到系统剪贴板并触发 ``copied`` 信号。"""
        _copy_text(self.text or "")
        self._copied_recently = True
        self._copied_timer.start()
        self.copied.emit()
        self.update()

    def _copy_icon_rect(self, start_x: float, top: float, icon_size: float) -> QRectF:
        return QRectF(start_x, top, icon_size, icon_size)

    def _paint_copy_icon(self, painter, x: float, center_y: float, icon_size: float, color) -> float:
        rect = QRectF(x, center_y - icon_size / 2.0, icon_size, icon_size)
        self._copy_rect = rect
        name = "check" if self._copied_recently else "copy-document"
        ElIcons.paint(
            painter, rect, name, self.color("Success") if self._copied_recently else color
        )
        return icon_size

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if (
            getattr(self, "copyable", False)
            and event.button() == Qt.MouseButton.LeftButton
            and self._copy_rect.contains(event.position())
        ):
            self.copy()
            event.accept()
            return
        super().mouseReleaseEvent(event)


class ElText(_CopyableMixin, ElWidget):
    """文本组件（对应 ``ElText`` / ``el-text``）。"""

    text = el_property("text", "", normalizer=str)
    text_type = el_property(
        "text_type", None, normalizer=lambda v: None if v is None else normalize_type_name(v)
    )
    bold = el_property("bold", False, normalizer=bool)
    italic = el_property("italic", False, normalizer=bool)
    underline = el_property("underline", False, normalizer=bool)
    truncated = el_property("truncated", False, normalizer=bool)
    copyable = el_property("copyable", False, normalizer=bool)

    def __init__(
        self,
        text: str = "",
        *,
        text_type=None,
        size=None,
        bold: bool = False,
        italic: bool = False,
        underline: bool = False,
        truncated: bool = False,
        copyable: bool = False,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._init_copy_state()
        self._text = str(text)
        self._text_type = None if text_type is None else normalize_type_name(text_type)
        if size is not None:
            self.el_size = size
        self._bold = bool(bold)
        self._italic = bool(italic)
        self._underline = bool(underline)
        self._truncated = bool(truncated)
        self._copyable = bool(copyable)
        self.setSizePolicy(QSizePolicy.Policy.Preferred, QSizePolicy.Policy.Fixed)
        if self._copyable:
            self.setCursor(Qt.CursorShape.PointingHandCursor)

    def _token(self) -> str:
        return f"ElTextFontSize{self.size_variant}"

    def _font(self):
        weight = 700 if self.bold else 400
        return self.make_font(self._token(), weight, italic=self.italic, underline=self.underline)

    def _fg(self):
        if not self.isEnabled():
            return self.color("TextDisabled")
        token = type_token(self, self.text_type) if self.text_type else None
        return self.color(token) if token else self.color("TextRegular")

    def sizeHint(self) -> QSize:  # noqa: N802
        font = self._font()
        metrics = QFontMetricsF(font)
        width = metrics.horizontalAdvance(self.text or "")
        if self.copyable:
            width += font.pixelSize() + 4
        return QSize(int(round(width)) + 2, int(round(metrics.height())))

    def paint_content(self, painter) -> None:
        rect = QRectF(self.rect())
        font = self._font()
        fg = self._fg()
        metrics = QFontMetricsF(font)
        icon_size = float(font.pixelSize())
        text_rect = QRectF(rect)
        if self.copyable:
            text_rect.setWidth(max(0.0, rect.width() - icon_size - 4))
        draw_text(
            painter,
            text_rect,
            self.text or "",
            font,
            fg,
            align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            elide=self.truncated,
        )
        if self.copyable:
            x = min(rect.right() - icon_size, text_rect.left() + min(text_rect.width(), metrics.horizontalAdvance(self.text or "") + 4))
            self._paint_copy_icon(painter, x, rect.center().y(), icon_size, self.color("TextSecondary"))


class ElTitle(_CopyableMixin, ElWidget):
    """标题组件（对应 ``ElTitle`` / ``el-title``），Level 1..6。"""

    text = el_property("text", "", normalizer=str)
    level = el_property("level", 1, normalizer=lambda v: max(1, min(6, int(v))))
    copyable = el_property("copyable", False, normalizer=bool)

    def __init__(
        self,
        text: str = "",
        *,
        level: int = 1,
        copyable: bool = False,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._init_copy_state()
        self._text = str(text)
        self._level = max(1, min(6, int(level)))
        self._copyable = bool(copyable)
        self.setSizePolicy(QSizePolicy.Policy.Preferred, QSizePolicy.Policy.Fixed)
        if self._copyable:
            self.setCursor(Qt.CursorShape.PointingHandCursor)

    def _font(self):
        return self.make_font(
            f"ElTitleFontSize{self.level}", int(self.token("ElTitleFontWeight"))
        )

    def _fg(self):
        return self.color("TextPrimary") if self.isEnabled() else self.color("TextDisabled")

    def sizeHint(self) -> QSize:  # noqa: N802
        font = self._font()
        metrics = QFontMetricsF(font)
        width = metrics.horizontalAdvance(self.text or "")
        if self.copyable:
            width += font.pixelSize() + 6
        return QSize(int(round(width)) + 2, int(round(metrics.height())))

    def paint_content(self, painter) -> None:
        rect = QRectF(self.rect())
        font = self._font()
        fg = self._fg()
        metrics = QFontMetricsF(font)
        icon_size = float(font.pixelSize()) * 0.8
        text_rect = QRectF(rect)
        if self.copyable:
            text_rect.setWidth(max(0.0, rect.width() - icon_size - 6))
        draw_text(
            painter,
            text_rect,
            self.text or "",
            font,
            fg,
            align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
        )
        if self.copyable:
            x = min(rect.right() - icon_size, text_rect.left() + metrics.horizontalAdvance(self.text or "") + 6)
            self._paint_copy_icon(painter, x, rect.center().y(), icon_size, self.color("TextSecondary"))


class ElParagraph(_CopyableMixin, ElWidget):
    """段落组件（对应 ``ElParagraph`` / ``el-paragraph``），支持换行、截断与复制。"""

    text = el_property("text", "", normalizer=str)
    truncated = el_property("truncated", False, normalizer=bool)
    copyable = el_property("copyable", False, normalizer=bool)

    def __init__(
        self,
        text: str = "",
        *,
        size=None,
        truncated: bool = False,
        copyable: bool = False,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._init_copy_state()
        self._text = str(text)
        if size is not None:
            self.el_size = size
        self._truncated = bool(truncated)
        self._copyable = bool(copyable)
        policy = QSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Preferred)
        policy.setHeightForWidth(True)
        self.setSizePolicy(policy)
        if self._copyable:
            self.setCursor(Qt.CursorShape.PointingHandCursor)

    def _font(self):
        return self.make_font(f"ElParagraphFontSize{self.size_variant}", 400)

    def _fg(self):
        return self.color("TextRegular") if self.isEnabled() else self.color("TextDisabled")

    def hasHeightForWidth(self) -> bool:  # noqa: N802
        return True

    def heightForWidth(self, width: int) -> int:  # noqa: N802
        font = self._font()
        metrics = QFontMetricsF(font)
        if self.truncated:
            return int(round(metrics.height())) + 2
        text_rect = metrics.boundingRect(
            QRectF(0, 0, max(1.0, float(width)), 100000.0),
            int(Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignTop | Qt.TextFlag.TextWordWrap),
            self.text or "",
        )
        return int(round(text_rect.height())) + 2

    def sizeHint(self) -> QSize:  # noqa: N802
        font = self._font()
        metrics = QFontMetricsF(font)
        if self.truncated:
            width = metrics.horizontalAdvance(self.text or "")
        else:
            width = min(600.0, metrics.horizontalAdvance(self.text or ""))
        if self.copyable:
            width += font.pixelSize() + 4
        width = max(30.0, width)
        return QSize(int(round(width)), self.heightForWidth(int(round(width))))

    def paint_content(self, painter) -> None:
        rect = QRectF(self.rect())
        font = self._font()
        fg = self._fg()
        icon_size = float(font.pixelSize())
        text_rect = QRectF(rect)
        if self.copyable:
            text_rect.setWidth(max(0.0, rect.width() - icon_size - 4))
        if self.truncated:
            draw_text(
                painter,
                text_rect,
                self.text or "",
                font,
                fg,
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
        else:
            painter.setFont(font)
            painter.setPen(to_qcolor(fg))
            painter.drawText(
                text_rect,
                int(Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignTop | Qt.TextFlag.TextWordWrap),
                self.text or "",
            )
        if self.copyable:
            self._paint_copy_icon(painter, rect.right() - icon_size, rect.top() + icon_size / 2.0, icon_size, self.color("TextSecondary"))


class ElLink(ElWidget):
    """文字链接（对应 ``ElLink`` / ``el-link``）。"""

    text = el_property("text", "", normalizer=str)
    href = el_property("href", "", normalizer=str)
    target = el_property("target", "_blank", normalizer=str)
    link_type = el_property(
        "link_type", ElLinkType.DEFAULT, normalizer=lambda v: coerce_enum(v, ElLinkType)
    )
    underline = el_property("underline", True, normalizer=bool)
    icon = el_property(
        "icon", None, normalizer=lambda v: ElIcons.get(v) if v is not None else None
    )

    def __init__(
        self,
        text: str = "",
        *,
        href: str = "",
        link_type: ElLinkType | str = ElLinkType.DEFAULT,
        underline: bool = True,
        icon: str | None = None,
        target: str = "_blank",
        parent=None,
    ) -> None:
        super().__init__(parent)
        self.clicked = ElSignal()
        self.request_navigate = ElSignal()
        self._text = str(text)
        self._href = str(href)
        self._target = str(target)
        self._link_type = coerce_enum(link_type, ElLinkType)
        self._underline = bool(underline)
        self._icon = ElIcons.get(icon) if icon is not None else None
        self.setCursor(Qt.CursorShape.PointingHandCursor)
        self.setFocusPolicy(Qt.FocusPolicy.TabFocus)
        self.setSizePolicy(QSizePolicy.Policy.Fixed, QSizePolicy.Policy.Fixed)

    def _font(self):
        return self.make_font(
            f"ElLinkFontSize{self.size_variant}",
            int(self.token("ElLinkFontWeight")),
            underline=self.underline or self._hover,
        )

    def _fg(self):
        if not self.isEnabled():
            return self.color("TextDisabled")
        if self.link_type == ElLinkType.DEFAULT:
            return self.color("TextRegular")
        return self.color(self.link_type.value)

    def sizeHint(self) -> QSize:  # noqa: N802
        font = self._font()
        metrics = QFontMetricsF(font)
        width = metrics.horizontalAdvance(self.text or "")
        if self.icon:
            width += font.pixelSize() + float(self.token("ElLinkIconGap")[2])
        return QSize(int(round(width)) + 2, int(round(metrics.height())))

    def activate(self) -> None:
        """触发点击与跳转事件。"""
        if not self.isEnabled():
            return
        self.clicked.emit()
        if self.href:
            self.request_navigate.emit(self.href)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton and self.rect().contains(event.position().toPoint()):
            self.activate()
            event.accept()
            return
        super().mouseReleaseEvent(event)

    def keyPressEvent(self, event) -> None:  # noqa: N802
        if event.key() in (Qt.Key.Key_Return, Qt.Key.Key_Enter, Qt.Key.Key_Space):
            self.activate()
            event.accept()
            return
        super().keyPressEvent(event)

    def paint_content(self, painter) -> None:
        rect = QRectF(self.rect())
        font = self._font()
        fg = self._fg()
        metrics = QFontMetricsF(font)
        x = rect.left()
        if self.icon:
            icon_size = float(font.pixelSize())
            icon_rect = QRectF(x, rect.center().y() - icon_size / 2.0, icon_size, icon_size)
            ElIcons.paint(painter, icon_rect, self.icon, fg)
            x += icon_size + float(self.token("ElLinkIconGap")[2])
        text_rect = QRectF(x, rect.top(), max(0.0, rect.right() - x), rect.height())
        draw_text(
            painter,
            text_rect,
            self.text or "",
            font,
            fg,
            align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
        )
        if self.hasFocus():
            paint_box(painter, rect, border=self.color("Primary"), border_width=1.0, radius=2.0)


class ElDivider(ElWidget):
    """分割线（对应 ``ElDivider`` / ``el-divider``）。"""

    content_position = el_property(
        "content_position", ElContentPosition.CENTER, normalizer=lambda v: coerce_enum(v, ElContentPosition)
    )
    border_style = el_property(
        "border_style", ElBorderStyle.SOLID, normalizer=lambda v: coerce_enum(v, ElBorderStyle)
    )
    text = el_property("text", "", normalizer=str)

    def __init__(
        self,
        text: str = "",
        *,
        direction: ElDividerDirection | str = ElDividerDirection.HORIZONTAL,
        content_position: ElContentPosition | str = ElContentPosition.CENTER,
        border_style: ElBorderStyle | str = ElBorderStyle.SOLID,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._text = str(text)
        self._direction = coerce_enum(direction, ElDividerDirection)
        self._content_position = coerce_enum(content_position, ElContentPosition)
        self._border_style = coerce_enum(border_style, ElBorderStyle)
        self._apply_policy()

    def _apply_policy(self) -> None:
        if self.direction == ElDividerDirection.VERTICAL:
            self.setSizePolicy(QSizePolicy.Policy.Fixed, QSizePolicy.Policy.Expanding)
        else:
            self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Fixed)

    def direction_changed(self) -> None:
        self._apply_policy()

    @property
    def direction(self):
        return self._direction

    @direction.setter
    def direction(self, value) -> None:
        self._direction = coerce_enum(value, ElDividerDirection)
        self._apply_policy()
        self._refresh()

    def _font(self):
        return self.make_font("ElDividerFontSize", 400)

    def _pen_style(self):
        if self.border_style == ElBorderStyle.DASHED:
            return Qt.PenStyle.DashLine
        if self.border_style == ElBorderStyle.DOTTED:
            return Qt.PenStyle.DotLine
        return Qt.PenStyle.SolidLine

    def sizeHint(self) -> QSize:  # noqa: N802
        border_width = float(self.token("ElDividerBorderWidth"))
        if self.direction == ElDividerDirection.VERTICAL:
            margins = self.token("ElDividerVerticalMargin")
            width = float(self.token("ElDividerVerticalWidth")) + margins[0] + margins[2]
            return QSize(max(1, int(round(width))), 24)
        margins = self.token("ElDividerHorizontalMargin")
        height = border_width + margins[1] + margins[3]
        width = 200
        if self.text:
            font = self._font()
            metrics = QFontMetricsF(font)
            pad = self.token("ElDividerContentPadding")
            width = int(round(metrics.horizontalAdvance(self.text) + pad[0] + pad[2]))
            height = max(height, metrics.height() + margins[1] + margins[3])
        return QSize(width, max(1, int(round(height))))

    def paint_content(self, painter) -> None:
        rect = QRectF(self.rect())
        color = self.color("Border")
        style = self._pen_style()
        thickness = float(self.token("ElDividerBorderWidth"))
        if self.direction == ElDividerDirection.VERTICAL:
            margins = self.token("ElDividerVerticalMargin")
            width = float(self.token("ElDividerVerticalWidth"))
            pen = QPen(to_qcolor(color))
            pen.setWidthF(width)
            pen.setStyle(style)
            painter.setPen(pen)
            x = rect.center().x()
            painter.drawLine(x, rect.top() + margins[1], x, rect.bottom() - margins[3])
            return

        margins = self.token("ElDividerHorizontalMargin")
        y = rect.center().y()
        pen = QPen(to_qcolor(color))
        pen.setWidthF(thickness)
        pen.setStyle(style)
        painter.setPen(pen)
        left = rect.left()
        right = rect.right()
        if not self.text:
            painter.drawLine(left, y, right, y)
            return
        font = self._font()
        metrics = QFontMetricsF(font)
        pad = self.token("ElDividerContentPadding")
        text_width = metrics.horizontalAdvance(self.text) + pad[0] + pad[2]
        if self.content_position == ElContentPosition.LEFT:
            start = left
        elif self.content_position == ElContentPosition.RIGHT:
            start = right - text_width
        else:
            start = left + (rect.width() - text_width) / 2.0
        end = start + text_width
        if start > left:
            painter.drawLine(left, y, start, y)
        if end < right:
            painter.drawLine(end, y, right, y)
        draw_text(
            painter,
            QRectF(start + pad[0], rect.top(), metrics.horizontalAdvance(self.text), rect.height()),
            self.text,
            font,
            self.color("TextRegular"),
            align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
        )


class ElSpace(QWidget):
    """间距容器（对应 ``ElSpace`` / ``el-space``），支持方向、间距与自动换行。"""

    def __init__(
        self,
        items: list | None = None,
        *,
        direction: ElDirection | str = ElDirection.HORIZONTAL,
        space_size="small",
        wrap: bool = False,
        alignment=None,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._items: list = []
        self._stretch = False
        self._direction = coerce_enum(direction, ElDirection)
        self._space_size = space_size
        self._wrap = bool(wrap)
        self._alignment = alignment
        self._count = 0
        for item in items or []:
            self.add(item)
        self._rebuild()

    def _spacing_px(self) -> int:
        value = self._space_size
        if value is None:
            value = "small"
        if isinstance(value, (int, float)) and not isinstance(value, bool):
            return int(round(float(value)))
        mapping = {"small": "ElSpacingSm", "default": "ElSpacingMd", "medium": "ElSpacingMd", "large": "ElSpacingLg"}
        key = str(value).lower()
        if key in mapping:
            return int(round(float(ElTheme.token(mapping[key]))))
        return 8

    def _rebuild(self) -> None:
        old = self.layout()
        if old is not None:
            # 把旧布局移到临时父控件上以解除当前控件绑定
            holder = QWidget()
            holder.setLayout(old)
            holder.deleteLater()
        spacing = self._spacing_px()
        if self._wrap and self._direction == ElDirection.HORIZONTAL:
            layout = FlowLayout(self, spacing=max(0, spacing))
        else:
            orientation = (
                QBoxLayout.Direction.LeftToRight
                if self._direction == ElDirection.HORIZONTAL
                else QBoxLayout.Direction.TopToBottom
            )
            layout = QBoxLayout(orientation, self)
            layout.setContentsMargins(0, 0, 0, 0)
            layout.setSpacing(max(0, spacing))
        for index in range(layout.count()):
            pass
        for item in self._items:
            if item is None:
                if isinstance(layout, QBoxLayout):
                    layout.addStretch(1)
            elif isinstance(item, QWidget):
                layout.addWidget(item)
            else:
                layout.addWidget(item)
        if self._alignment is not None and isinstance(layout, QBoxLayout):
            flag = _alignment_flag(self._alignment)
            if flag is not None:
                layout.setAlignment(flag)
        self.updateGeometry()

    # -- 构建 -------------------------------------------------------------
    def add(self, widget) -> None:
        self._items.append(widget)
        self._rebuild()

    def add_widget(self, widget) -> None:
        self.add(widget)

    def add_stretch(self) -> None:
        self._items.append(None)
        self._rebuild()

    def set_widgets(self, widgets: list) -> None:
        self._items = list(widgets)
        self._rebuild()

    @property
    def direction(self):
        return self._direction

    @direction.setter
    def direction(self, value) -> None:
        self._direction = coerce_enum(value, ElDirection)
        self._rebuild()

    @property
    def space_size(self):
        return self._space_size

    @space_size.setter
    def space_size(self, value) -> None:
        self._space_size = value
        self._rebuild()

    @property
    def wrap(self) -> bool:
        return self._wrap

    @wrap.setter
    def wrap(self, value: bool) -> None:
        self._wrap = bool(value)
        self._rebuild()


def _alignment_flag(value):
    text = str(value).lower().replace("-", "").replace("_", "")
    mapping = {
        "start": Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignTop,
        "center": Qt.AlignmentFlag.AlignCenter,
        "end": Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignBottom,
        "stretch": Qt.AlignmentFlag.AlignJustify,
    }
    return mapping.get(text)


class ElStatistic(ElWidget):
    """统计数值（对应 ``ElStatistic`` / ``el-statistic``）。"""

    title = el_property("title", "", normalizer=str)
    value = el_property("value", None)
    precision = el_property("precision", None, normalizer=lambda v: None if v is None else max(0, min(20, int(v))))
    prefix = el_property("prefix", "", normalizer=str)
    suffix = el_property("suffix", "", normalizer=str)
    formatter = el_property("formatter", None)
    group_separator = el_property("group_separator", ",", normalizer=str)

    def __init__(
        self,
        value=None,
        *,
        title: str = "",
        precision: int | None = None,
        prefix: str = "",
        suffix: str = "",
        formatter=None,
        group_separator: str = ",",
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._title = str(title)
        self._value = value
        self._precision = None if precision is None else max(0, min(20, int(precision)))
        self._prefix = str(prefix)
        self._suffix = str(suffix)
        self._formatter = formatter
        self._group_separator = str(group_separator)
        self.setSizePolicy(QSizePolicy.Policy.Preferred, QSizePolicy.Policy.Fixed)

    @property
    def formatted_value(self) -> str:
        """格式化后的数值文本。"""
        if self._formatter is not None:
            return str(self._formatter(self._value))
        return self.format_value(self._value, self._precision, self._group_separator)

    @staticmethod
    def format_value(value, precision: int | None = None, group_separator: str = ",") -> str:
        """静态格式化入口（对应 WPF ``ElStatistic.FormatValue``）。"""
        if value is None:
            return ""
        if isinstance(value, str):
            return value
        import datetime as _dt

        if isinstance(value, (_dt.datetime, _dt.date)):
            if isinstance(value, _dt.datetime):
                return value.strftime("%Y-%m-%d %H:%M:%S")
            return value.strftime("%Y-%m-%d")
        if isinstance(value, bool) or not isinstance(value, (int, float, Decimal)):
            return str(value)
        decimal_value = Decimal(str(value))
        if precision is not None:
            digits = max(0, min(20, int(precision)))
            quant = Decimal(1).scaleb(-digits)
            rounded = decimal_value.quantize(quant, rounding=ROUND_HALF_UP)
            text = f"{rounded:,.{digits}f}"
        else:
            text = f"{decimal_value:,.15f}"
            if "." in text:
                text = text.rstrip("0").rstrip(".")
        if not group_separator:
            text = text.replace(",", "")
        elif group_separator != ",":
            text = text.replace(",", group_separator)
        return text

    def _fonts(self):
        family = self.token("ElFontFamily")
        title_font = make_font(family, float(self.token("ElStatisticTitleFontSize")), 400)
        value_font = make_font(
            family, float(self.token("ElStatisticValueFontSize")), int(self.token("ElStatisticFontWeight"))
        )
        suffix_font = make_font(family, float(self.token("ElStatisticSuffixFontSize")), 400)
        return title_font, value_font, suffix_font

    def sizeHint(self) -> QSize:  # noqa: N802
        title_font, value_font, suffix_font = self._fonts()
        title_metrics = QFontMetricsF(title_font)
        value_metrics = QFontMetricsF(value_font)
        suffix_metrics = QFontMetricsF(suffix_font)
        gaps = self.token("ElStatisticPrefixGap")
        suffix_gap = self.token("ElStatisticSuffixGap")
        title_gap = self.token("ElStatisticTitleGap")
        width = max(
            title_metrics.horizontalAdvance(self.title or ""),
            suffix_metrics.horizontalAdvance(self.prefix or "") + gaps[2]
            + value_metrics.horizontalAdvance(self.formatted_value)
            + suffix_gap[0] + suffix_metrics.horizontalAdvance(self.suffix or ""),
        )
        height = title_metrics.height() + title_gap[3] + value_metrics.height()
        return QSize(int(round(width)) + 2, int(round(height)))

    def paint_content(self, painter) -> None:
        rect = QRectF(self.rect())
        title_font, value_font, suffix_font = self._fonts()
        title_metrics = QFontMetricsF(title_font)
        value_metrics = QFontMetricsF(value_font)
        suffix_metrics = QFontMetricsF(suffix_font)
        title_gap = self.token("ElStatisticTitleGap")
        prefix_gap = self.token("ElStatisticPrefixGap")
        suffix_gap = self.token("ElStatisticSuffixGap")
        y = rect.top()
        if self.title:
            draw_text(
                painter,
                QRectF(rect.left(), y, rect.width(), title_metrics.height()),
                self.title,
                title_font,
                self.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            )
        y += title_metrics.height() + title_gap[3]
        x = rect.left()
        value_height = value_metrics.height()
        if self.prefix:
            prefix_w = suffix_metrics.horizontalAdvance(self.prefix)
            draw_text(
                painter,
                QRectF(x, y, prefix_w + 2, value_height),
                self.prefix,
                suffix_font,
                self.color("TextRegular"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            )
            x += prefix_w + prefix_gap[2]
        value_text = self.formatted_value
        value_w = value_metrics.horizontalAdvance(value_text)
        draw_text(
            painter,
            QRectF(x, y, value_w + 2, value_height),
            value_text,
            value_font,
            self.color("TextPrimary"),
            align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
        )
        x += value_w
        if self.suffix:
            x += suffix_gap[0]
            draw_text(
                painter,
                QRectF(x, y, max(0.0, rect.right() - x), value_height),
                self.suffix,
                suffix_font,
                self.color("TextRegular"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            )



class ElKbd(ElWidget):
    """键盘按键 / 键帽（对应 ``ElKbd``）。"""

    text = el_property("text", "", normalizer=str)

    def __init__(self, text: str = "", *, size=None, parent=None) -> None:
        super().__init__(parent)
        self._text = str(text or "")
        if size is not None:
            self.el_size = size
        self.setSizePolicy(QSizePolicy.Policy.Fixed, QSizePolicy.Policy.Fixed)

    def _metrics(self):
        variant = self.size_variant
        height = float(self.token(f"ElKbdHeight{variant}"))
        pad = self.token(f"ElKbdPadding{variant}")
        font = self.make_font(f"ElKbdFontSize{variant}", 500, family_token="ElFontFamilyMono")
        metrics = QFontMetricsF(font)
        text_w = metrics.horizontalAdvance(self.text or "")
        width = pad[0] + pad[2] + text_w
        return height, pad, font, max(20.0, width)

    def sizeHint(self) -> QSize:  # noqa: N802
        height, _pad, _font, width = self._metrics()
        return QSize(int(round(width)), int(round(height)))

    def paint_content(self, painter) -> None:
        rect = QRectF(self.rect())
        _height, _pad, font, _width = self._metrics()
        disabled = not self.isEnabled()
        bg = self.color("DisabledBg") if disabled else self.color("FillLight")
        border = self.color("DisabledBorder") if disabled else self.color("Border")
        fg = self.color("DisabledText") if disabled else self.color("TextRegular")
        radius = float(self.token("ElKbdRadius"))
        paint_box(painter, rect, bg=bg, border=border, border_width=1.0, radius=radius)
        # 底部加厚描边模拟按键厚度（对应 WPF ElKbdBorderThickness 下边 2px）
        depth = float(self.token("ElKbdBorderThickness")[3])
        if depth > 0:
            pen = QPen(to_qcolor(border))
            pen.setWidthF(depth)
            painter.setPen(pen)
            y = rect.bottom() - depth / 2.0
            painter.drawLine(QPointF(rect.left() + radius, y), QPointF(rect.right() - radius, y))
        draw_text(
            painter,
            rect,
            self.text or "",
            font,
            fg,
            align=Qt.AlignmentFlag.AlignHCenter | Qt.AlignmentFlag.AlignVCenter,
        )


# 避免未使用 import 警告（QEvent 供子类事件使用时可用）
__all__ = [
    "ElText",
    "ElTitle",
    "ElParagraph",
    "ElLink",
    "ElDivider",
    "ElSpace",
    "ElStatistic",
    "ElKbd",
]
