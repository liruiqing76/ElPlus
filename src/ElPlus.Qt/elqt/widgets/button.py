"""ElButton / ElButtonGroup —— Element Plus 风格按钮。"""

from __future__ import annotations

from PySide6.QtCore import QRectF, QSize, Qt, QTimer
from PySide6.QtGui import QFontMetricsF
from PySide6.QtWidgets import QAbstractButton, QHBoxLayout, QSizePolicy, QWidget

from ..icons import ElIcons
from ..painting import draw_text, make_font, paint_box
from ..theme import ElTheme
from .base import _ElWidgetMixin, el_property
from .base_widget import init_paint
from .enums import ElButtonType, coerce_enum
from .helpers import solid_colors


def _is_cjk(char: str) -> bool:
    code = ord(char)
    return 0x2E80 <= code <= 0x9FFF or 0xF900 <= code <= 0xFAFF


class ElButton(_ElWidgetMixin, QAbstractButton):
    """Element Plus 风格按钮（对应 ``ElButton`` / ``el-button``）。

    支持 Type / Plain / Round / Circle / Loading / Text / Icon / Size；
    禁用沿用 Qt 原生 ``setEnabled(False)``。
    """

    button_type = el_property(
        "button_type", ElButtonType.DEFAULT, normalizer=lambda v: coerce_enum(v, ElButtonType)
    )
    plain = el_property("plain", False, normalizer=bool)
    round_ = el_property("round_", False, normalizer=bool)
    circle = el_property("circle", False, normalizer=bool)
    text_button = el_property("text_button", False, normalizer=bool)
    icon = el_property(
        "icon", None, normalizer=lambda v: ElIcons.get(v) if v is not None else None
    )
    auto_insert_space = el_property("auto_insert_space", False, normalizer=bool)

    def __init__(
        self,
        text: str = "",
        *,
        button_type: ElButtonType | str = ElButtonType.DEFAULT,
        plain: bool = False,
        round_: bool = False,
        circle: bool = False,
        loading: bool = False,
        text_button: bool = False,
        icon: str | None = None,
        auto_insert_space: bool = False,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._init_el_widget()
        self._angle = 0.0
        self._spin_timer = QTimer(self)
        self._spin_timer.setInterval(16)
        self._spin_timer.timeout.connect(self._tick)
        self._button_type = coerce_enum(button_type, ElButtonType)
        self._plain = bool(plain)
        self._round_ = bool(round_)
        self._circle = bool(circle)
        self._loading = False
        self._text_button = bool(text_button)
        self._icon = ElIcons.get(icon) if icon is not None else None
        self._auto_insert_space = bool(auto_insert_space)
        self.setText(text)
        self.setCursor(Qt.CursorShape.PointingHandCursor)
        self.setFocusPolicy(Qt.FocusPolicy.TabFocus)
        self.setSizePolicy(QSizePolicy.Policy.Fixed, QSizePolicy.Policy.Fixed)
        self.pressed.connect(self.update)
        self.released.connect(self.update)
        if loading:
            self.loading = True

    # -- loading ----------------------------------------------------------
    @property
    def loading(self) -> bool:
        return self._loading

    @loading.setter
    def loading(self, value: bool) -> None:
        value = bool(value)
        if value == self._loading:
            return
        self._loading = value
        if value:
            self._spin_timer.start()
        else:
            self._spin_timer.stop()
            self._angle = 0.0
        self.setCursor(
            Qt.CursorShape.ArrowCursor
            if value or not self.isEnabled()
            else Qt.CursorShape.PointingHandCursor
        )
        self._refresh()

    def _tick(self) -> None:
        duration = float(ElTheme.token("ElIconSpinDuration")) or 1000.0
        self._angle = (self._angle + 360.0 * 16.0 / duration) % 360.0
        self.update()

    def setEnabled(self, enabled: bool) -> None:  # noqa: N802
        super().setEnabled(enabled)
        if not self._loading:
            self.setCursor(
                Qt.CursorShape.PointingHandCursor
                if enabled
                else Qt.CursorShape.ArrowCursor
            )
        self.update()

    # -- 交互：loading 时吞掉点击 ------------------------------------------
    def mousePressEvent(self, event) -> None:  # noqa: N802
        if self._loading or not self.isEnabled():
            event.accept()
            return
        super().mousePressEvent(event)
        self.update()

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if self._loading or not self.isEnabled():
            event.accept()
            return
        super().mouseReleaseEvent(event)
        self.update()

    def keyPressEvent(self, event) -> None:  # noqa: N802
        if self._loading:
            event.accept()
            return
        super().keyPressEvent(event)

    def setText(self, text: str) -> None:  # noqa: N802
        super().setText(text)
        self.updateGeometry()
        self.update()

    # -- 尺寸 -------------------------------------------------------------
    def _display_text(self) -> str:
        text = self.text()
        if (
            self._auto_insert_space
            and len(text) == 2
            and all(_is_cjk(ch) for ch in text)
        ):
            return f"{text[0]} {text[1]}"
        return text

    def _font(self):
        token = f"ElButtonFontSize{self.size_variant}"
        return self.make_font(token, int(self.token("ElButtonFontWeight")))

    def _show_icon(self) -> bool:
        return self._loading or self._icon is not None

    def sizeHint(self) -> QSize:  # noqa: N802
        variant = self.size_variant
        height = float(self.token(f"ElButtonHeight{variant}"))
        if self._circle:
            size = int(round(height))
            return QSize(size, size)
        padding = self.token(f"ElButtonPadding{variant}")
        font = self._font()
        metrics = QFontMetricsF(font)
        width = padding[0] + padding[2] + metrics.horizontalAdvance(self._display_text())
        if self._show_icon():
            icon_size = font.pixelSize()
            gap = self.token("ElButtonIconGap")[2]
            width += icon_size + (0 if self._circle else gap)
        return QSize(max(1, int(round(width))), max(1, int(round(height))))

    # -- 绘制 -------------------------------------------------------------
    def _resolve_colors(self):
        disabled = not self.isEnabled()
        if disabled:
            if self._text_button:
                return None, None, self.color("DisabledText")
            return self.color("DisabledBg"), self.color("DisabledBorder"), self.color("DisabledText")

        pressed = self.isDown() or self.isChecked()
        hovered = self._hover or pressed
        if self._text_button:
            bg = self.color("Fill") if hovered else None
            fg = self.color("Primary") if hovered else self.color("TextRegular")
            return bg, None, fg
        return solid_colors(
            self, self._button_type, plain=self._plain, hover=hovered and not pressed, pressed=pressed
        )

    def paintEvent(self, event) -> None:  # noqa: N802
        from PySide6.QtGui import QPainter

        painter = QPainter(self)
        init_paint(painter)
        try:
            self.paint_content(painter)
        finally:
            painter.end()

    def paint_content(self, painter) -> None:
        rect = QRectF(self.rect())
        bg, border, fg = self._resolve_colors()
        if self._circle:
            radius = float(self.token("ElButtonRadiusCircle"))
        elif self._round_:
            radius = float(self.token("ElButtonRadiusRound"))
        else:
            radius = float(self.token("ElButtonRadius"))
        border_width = float(self.token("ElButtonBorderWidth")[0])
        if self._text_button:
            border_width = 0.0
        paint_box(painter, rect, bg=bg, border=border, border_width=border_width, radius=radius)

        font = self._font()
        metrics = QFontMetricsF(font)
        weight = int(self.token("ElButtonFontWeight"))
        variant = self.size_variant
        padding = self.token(f"ElButtonPadding{variant}")
        content = QRectF(
            rect.left() + padding[0],
            rect.top(),
            max(0.0, rect.width() - padding[0] - padding[2]),
            rect.height(),
        )

        text = "" if self._circle else self._display_text()
        icon_size = float(font.pixelSize())
        show_icon = self._show_icon()
        gap = float(self.token("ElButtonIconGap")[2]) if not self._circle else 0.0
        text_width = metrics.horizontalAdvance(text) if text else 0.0
        total = (icon_size if show_icon else 0.0) + (gap if show_icon and text else 0.0) + text_width
        start_x = content.left() + max(0.0, (content.width() - total) / 2.0)

        if show_icon:
            icon_rect = QRectF(start_x, rect.top() + (rect.height() - icon_size) / 2.0, icon_size, icon_size)
            if self._loading:
                painter.save()
                painter.translate(icon_rect.center())
                painter.rotate(self._angle)
                local = QRectF(-icon_size / 2.0, -icon_size / 2.0, icon_size, icon_size)
                ElIcons.paint(painter, local, "loading", fg)
                painter.restore()
            else:
                ElIcons.paint(painter, icon_rect, self._icon, fg)
            start_x += icon_size + (gap if text else 0.0)

        if text:
            text_rect = QRectF(start_x, rect.top(), max(0.0, content.right() - start_x), rect.height())
            draw_text(painter, text_rect, text, font, fg, align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter)

        if self.hasFocus():
            paint_box(
                painter,
                rect.adjusted(0.5, 0.5, -0.5, -0.5),
                border=self.color("Primary"),
                border_width=1.0,
                radius=max(0.0, radius - 0.5),
            )


class ElButtonGroup(QWidget):
    """按钮组容器（水平排列，间距为 0）。"""

    def __init__(self, parent=None) -> None:
        super().__init__(parent)
        self._layout = QHBoxLayout(self)
        self._layout.setContentsMargins(0, 0, 0, 0)
        self._layout.setSpacing(0)
        self.setSizePolicy(QSizePolicy.Policy.Fixed, QSizePolicy.Policy.Fixed)

    def add_button(self, button: QWidget) -> QWidget:
        self._layout.addWidget(button)
        return button

    def add(self, button: QWidget) -> QWidget:
        return self.add_button(button)

    def buttons(self) -> list[QWidget]:
        return [
            self._layout.itemAt(i).widget()
            for i in range(self._layout.count())
            if self._layout.itemAt(i).widget() is not None
        ]
