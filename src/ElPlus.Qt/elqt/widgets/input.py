"""文本输入（ElInput）与数字输入（ElInputNumber）。"""

from __future__ import annotations

import math
from decimal import Decimal, InvalidOperation

from PySide6.QtCore import QEvent, QPointF, QRectF, QSize, Qt, QTimer
from PySide6.QtGui import QColor, QFontMetricsF, QPainter, QPalette
from PySide6.QtWidgets import (
    QApplication,
    QFrame,
    QLineEdit,
    QPlainTextEdit,
    QSizePolicy,
    QWidget,
)

from .._signal import ElSignal
from ..enums import ElInputType, coerce_enum
from ..icons import ElIcons
from ..painting import draw_text, paint_box, to_qcolor
from ..widget_base import ElWidget, el_property
from .helpers import type_token


def _validated_type(value) -> str:
    if isinstance(value, ElInputType):
        return value.value.lower()
    text = str(value or "text").strip().lower()
    return "textarea" if text == "textarea" else "password" if text == "password" else "text"


class ElInput(ElWidget):
    """输入框（对应 ``ElInput``）：支持密码、文本域、清除、字数统计与前后缀图标。"""

    changed = ElSignal()
    cleared = ElSignal()
    confirm = ElSignal()
    focus_changed = ElSignal()

    def __init__(
        self,
        text: str = "",
        *,
        placeholder: str = "",
        input_type: ElInputType | str = "text",
        clearable: bool = False,
        show_password: bool = False,
        maxlength: int | None = None,
        show_word_limit: bool = False,
        prefix_icon: str | None = None,
        suffix_icon: str | None = None,
        disabled: bool = False,
        readonly: bool = False,
        autofocus: bool = False,
        rows: int = 2,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._input_type = _validated_type(input_type)
        self._placeholder = str(placeholder or "")
        self._clearable = bool(clearable)
        self._show_password = bool(show_password)
        self._maxlength = None if maxlength is None else max(0, int(maxlength))
        self._show_word_limit = bool(show_word_limit)
        self._prefix_icon = prefix_icon
        self._suffix_icon = suffix_icon
        self._readonly = bool(readonly)
        self._autofocus = bool(autofocus)
        self._rows = max(1, int(rows))
        self._password_visible = False
        self._focused = False
        self._hover_clear = False
        self._hover_eye = False
        self._syncing = False
        self._hit: dict[str, QRectF] = {}
        self._editor: QLineEdit | QPlainTextEdit
        if self._input_type == "textarea":
            editor = QPlainTextEdit(self)
            editor.setFrameShape(QFrame.Shape.NoFrame)
            editor.setVerticalScrollBarPolicy(Qt.ScrollBarPolicy.ScrollBarAsNeeded)
            editor.setHorizontalScrollBarPolicy(Qt.ScrollBarPolicy.ScrollBarAlwaysOff)
            editor.setTabChangesFocus(True)
            editor.textChanged.connect(self._on_editor_changed)
            self._editor = editor
            self.setCursor(Qt.CursorShape.IBeamCursor)
        else:
            editor = QLineEdit(self)
            editor.setFrame(False)
            if self._input_type == "password":
                editor.setEchoMode(QLineEdit.EchoMode.Password)
            editor.textChanged.connect(self._on_editor_changed)
            editor.returnPressed.connect(lambda: self.confirm.emit())
            self._editor = editor
        self._editor.installEventFilter(self)
        if isinstance(self._editor, QPlainTextEdit):
            self._editor.setPlainText(str(text or ""))
        else:
            self._editor.setText(str(text or ""))
        self._editor.setPlaceholderText(self._placeholder)
        self._editor.setReadOnly(self._readonly)
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Fixed)
        self.setEnabled(not disabled)
        self._sync_editor_style()

    # -- 属性 -------------------------------------------------------------
    @property
    def text(self) -> str:
        if isinstance(self._editor, QPlainTextEdit):
            return self._editor.toPlainText()
        return self._editor.text()

    @text.setter
    def text(self, value: str) -> None:
        value = str(value or "")
        if value == self.text:
            return
        self._syncing = True
        try:
            if isinstance(self._editor, QPlainTextEdit):
                self._editor.setPlainText(value)
            else:
                self._editor.setText(value)
        finally:
            self._syncing = False
        self._refresh()

    value = text

    @property
    def placeholder(self) -> str:
        return self._placeholder

    @placeholder.setter
    def placeholder(self, value: str) -> None:
        self._placeholder = str(value or "")
        self._editor.setPlaceholderText(self._placeholder)
        self._refresh()

    @property
    def input_type(self) -> str:
        return self._input_type

    @input_type.setter
    def input_type(self, value) -> None:
        new_type = _validated_type(value)
        if new_type == self._input_type:
            return
        self._input_type = new_type
        if isinstance(self._editor, QLineEdit):
            self._editor.setEchoMode(
                QLineEdit.EchoMode.Password
                if new_type == "password" and not self._password_visible
                else QLineEdit.EchoMode.Normal
            )
        self._refresh()

    @property
    def clearable(self) -> bool:
        return self._clearable

    @clearable.setter
    def clearable(self, value: bool) -> None:
        self._clearable = bool(value)
        self._refresh()

    @property
    def show_password(self) -> bool:
        return self._show_password

    @show_password.setter
    def show_password(self, value: bool) -> None:
        self._show_password = bool(value)
        self._refresh()

    @property
    def maxlength(self):
        return self._maxlength

    @maxlength.setter
    def maxlength(self, value) -> None:
        self._maxlength = None if value is None else max(0, int(value))
        if self._maxlength is not None and len(self.text) > self._maxlength:
            self.text = self.text[: self._maxlength]
        self._refresh()

    @property
    def show_word_limit(self) -> bool:
        return self._show_word_limit

    @show_word_limit.setter
    def show_word_limit(self, value: bool) -> None:
        self._show_word_limit = bool(value)
        self._refresh()

    @property
    def prefix_icon(self):
        return self._prefix_icon

    @prefix_icon.setter
    def prefix_icon(self, value) -> None:
        self._prefix_icon = value
        self._refresh()

    @property
    def suffix_icon(self):
        return self._suffix_icon

    @suffix_icon.setter
    def suffix_icon(self, value) -> None:
        self._suffix_icon = value
        self._refresh()

    @property
    def disabled(self) -> bool:
        return not self.isEnabled()

    @disabled.setter
    def disabled(self, value: bool) -> None:
        self.setEnabled(not bool(value))

    @property
    def readonly(self) -> bool:
        return self._readonly

    @readonly.setter
    def readonly(self, value: bool) -> None:
        self._readonly = bool(value)
        self._editor.setReadOnly(self._readonly)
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

    def clear(self) -> None:
        """清空文本并触发 ``cleared``。"""
        if not self.text:
            return
        self.text = ""
        self.cleared.emit()
        self.changed.emit("")

    def focus_editor(self) -> None:
        self._editor.setFocus()

    # -- 字号 / 尺寸 ------------------------------------------------------
    def _size_tokens(self) -> tuple[str, str, str]:
        suffix = self.size_variant
        if self._input_type == "textarea":
            pad = self.token("ElInputTextAreaPadding")
            return f"ElInputFontSize{suffix}", None, pad
        return f"ElInputFontSize{suffix}", f"ElInputHeight{suffix}", self.token(f"ElInputPadding{suffix}")

    def _font(self):
        font_token = f"ElInputFontSize{self.size_variant}"
        return self.make_font(font_token, 400)

    def _metrics(self) -> dict:
        font = self._font()
        metrics = QFontMetricsF(font)
        pad = self.token(
            "ElInputTextAreaPadding" if self._input_type == "textarea" else f"ElInputPadding{self.size_variant}"
        )
        icon_size = float(self.token("ElInputIconSize"))
        icon_gap = float(self.token("ElInputIconGap")[0])
        clear_size = float(self.token("ElInputClearBoxSize"))
        word_font = self.make_font("ElInputWordLimitFontSize", 400)
        word_text = ""
        if self._show_word_limit and self._maxlength is not None:
            word_text = f"{len(self.text)}/{self._maxlength}"
        word_w = QFontMetricsF(word_font).horizontalAdvance(word_text) if word_text else 0.0
        word_gap = float(self.token("ElInputWordLimitGap")[0]) if word_text else 0.0
        has_clear = bool(self._clearable and self.text and not self._readonly)
        has_eye = bool(
            self._show_password
            and self._input_type == "password"
            and not self._readonly
        )
        has_suffix_icon = bool(self._suffix_icon)
        # 从右到左累加后缀宽度
        items: list[tuple[str, float]] = []
        if has_clear:
            items.append(("clear", clear_size))
        if has_eye:
            items.append(("eye", icon_size))
        if has_suffix_icon:
            items.append(("suffix", icon_size))
        if word_text:
            items.append(("word", word_w))
        suffix_w = 0.0
        for idx, (kind, w) in enumerate(items):
            if idx > 0:
                prev_kind = items[idx - 1][0]
                suffix_w += word_gap if (kind == "word" or prev_kind == "word") else icon_gap
            suffix_w += w
        prefix_w = 0.0
        if self._prefix_icon:
            prefix_w = icon_size + icon_gap
        if self._input_type == "textarea":
            height = (
                pad[1]
                + pad[3]
                + metrics.height() * self._rows
                + 4.0
            )
            min_heights = {
                "Small": self.token("ElInputTextAreaMinHeightSmall"),
                "Default": self.token("ElInputTextAreaMinHeightDefault"),
                "Large": self.token("ElInputTextAreaMinHeightLarge"),
            }
            height = max(height, float(min_heights[self.size_variant]))
        else:
            height = float(self.token(f"ElInputHeight{self.size_variant}"))
        bottom_pad = pad[3]
        if word_text and self._input_type == "textarea":
            bottom_pad += QFontMetricsF(word_font).height() + 4.0
        return {
            "font": font,
            "metrics": metrics,
            "pad": pad,
            "icon_size": icon_size,
            "icon_gap": icon_gap,
            "clear_size": clear_size,
            "word_font": word_font,
            "word_text": word_text,
            "word_w": word_w,
            "word_gap": word_gap,
            "items": items,
            "has_clear": has_clear,
            "has_eye": has_eye,
            "has_suffix_icon": has_suffix_icon,
            "suffix_w": suffix_w,
            "prefix_w": prefix_w,
            "height": height,
            "bottom_pad": bottom_pad,
        }

    def sizeHint(self) -> QSize:  # noqa: N802
        info = self._metrics()
        width = 240.0 if self._input_type == "textarea" else 210.0
        return QSize(int(round(width)), int(round(info["height"])))

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        info = self._metrics()
        return QSize(60, int(round(info["height"])))

    def _editor_geometry(self, info: dict) -> tuple[int, int, int, int]:
        pad = info["pad"]
        left = pad[0] + info["prefix_w"]
        right = self.width() - pad[2] - info["suffix_w"]
        top = pad[1]
        height = self.height() - pad[1] - info["bottom_pad"]
        if self._input_type != "textarea":
            metrics = info["metrics"]
            height = max(1, int(round(metrics.height())))
            top = int(round((self.height() - height) / 2.0))
        return int(round(left)), int(round(top)), max(1, int(round(right - left))), max(1, int(round(height)))

    def _update_editor_geometry(self) -> None:
        info = self._metrics()
        x, y, w, h = self._editor_geometry(info)
        self._editor.setGeometry(x, y, w, h)

    def _refresh(self) -> None:
        self._sync_editor_style()
        self._update_editor_geometry()
        super()._refresh()

    def _sync_editor_style(self) -> None:
        info = {
            "font": self.make_font(f"ElInputFontSize{self.size_variant}", 400),
            "icon_size": float(self.token("ElInputIconSize")),
            "pad": self.token(
                "ElInputTextAreaPadding" if self._input_type == "textarea" else f"ElInputPadding{self.size_variant}"
            ),
            "icon_gap": 0.0,
            "clear_size": 0.0,
            "word_font": None,
            "word_text": "",
            "word_w": 0.0,
            "word_gap": 0.0,
            "items": [],
            "has_clear": False,
            "has_eye": False,
            "has_suffix_icon": False,
            "suffix_w": 0.0,
            "prefix_w": 0.0,
            "height": 32.0,
            "bottom_pad": 0.0,
        }
        # 仅计算字体与圆角等必要信息用于样式
        font = self.make_font(f"ElInputFontSize{self.size_variant}", 400)
        fg = self.color("TextDisabled" if not self.isEnabled() else "TextRegular").to_hex()
        self._editor.setFont(font)
        palette = self._editor.palette()
        palette.setColor(QPalette.ColorRole.PlaceholderText, to_qcolor(self.color("TextPlaceholder")))
        palette.setColor(QPalette.ColorRole.Text, to_qcolor(self.color("TextRegular")))
        self._editor.setPalette(palette)
        self._editor.setStyleSheet(
            f"background: transparent; border: none; padding: 0px; margin: 0px; color: {fg};"
            f" selection-background-color: {self.color('PrimaryLight5').to_hex()};"
            f" selection-color: {self.color('TextPrimary').to_hex()};"
        )
        if isinstance(self._editor, QPlainTextEdit):
            self._editor.setFrameShape(QFrame.Shape.NoFrame)
            self._editor.document().setDocumentMargin(0)
        self._update_editor_geometry()

    def _on_editor_changed(self) -> None:
        if self._syncing:
            return
        text = self.text
        if self._maxlength is not None and len(text) > self._maxlength:
            cursor_pos = None
            if isinstance(self._editor, QLineEdit):
                cursor_pos = self._editor.cursorPosition()
            self._syncing = True
            try:
                truncated = text[: self._maxlength]
                if isinstance(self._editor, QPlainTextEdit):
                    self._editor.setPlainText(truncated)
                else:
                    self._editor.setText(truncated)
                    if cursor_pos is not None:
                        self._editor.setCursorPosition(min(cursor_pos, len(truncated)))
            finally:
                self._syncing = False
            text = truncated
        self._update_editor_geometry()
        self.update()
        self.changed.emit(text)

    def eventFilter(self, obj, event) -> bool:  # noqa: N802
        if obj is self._editor:
            et = event.type()
            if et == QEvent.Type.FocusIn:
                self._focused = True
                self.focus_changed.emit(True)
                self.update()
            elif et == QEvent.Type.FocusOut:
                self._focused = False
                self.focus_changed.emit(False)
                self.update()
        return super().eventFilter(obj, event)

    def changeEvent(self, event) -> None:  # noqa: N802
        super().changeEvent(event)
        if event.type() == QEvent.Type.EnabledChange and hasattr(self, "_editor"):
            self._editor.setReadOnly(self._readonly or not self.isEnabled())
            self._refresh()

    def showEvent(self, event) -> None:  # noqa: N802
        super().showEvent(event)
        if self._autofocus:
            self._editor.setFocus()

    def resizeEvent(self, event) -> None:  # noqa: N802
        super().resizeEvent(event)
        self._update_editor_geometry()

    # -- 交互 -------------------------------------------------------------
    def _build_hit_regions(self, info: dict) -> dict[str, QRectF]:
        regions: dict[str, QRectF] = {}
        regions["box"] = QRectF(self.rect())
        if self._input_type == "textarea":
            # textarea 的后缀图标放右上角
            x = self.width() - info["pad"][2]
            for kind, w in reversed(info["items"]):
                x -= w
                if kind == "clear":
                    regions["clear"] = QRectF(x, info["pad"][1], w, info["icon_size"])
                elif kind == "eye":
                    regions["eye"] = QRectF(x, info["pad"][1], w, info["icon_size"])
                elif kind == "suffix":
                    regions["suffix"] = QRectF(x, info["pad"][1], w, info["icon_size"])
                x -= info["icon_gap"]
            return regions
        x = self.width() - info["pad"][2]
        for kind, w in reversed(info["items"]):
            x -= w
            cy = self.height() / 2.0
            if kind == "clear":
                regions["clear"] = QRectF(x, cy - w / 2.0, w, w)
            elif kind == "eye":
                regions["eye"] = QRectF(x, cy - info["icon_size"] / 2.0, info["icon_size"], info["icon_size"])
            elif kind == "suffix":
                regions["suffix"] = QRectF(x, cy - info["icon_size"] / 2.0, info["icon_size"], info["icon_size"])
            elif kind == "word":
                regions["word"] = QRectF(x, cy - 8.0, w, 16.0)
            x -= info["icon_gap"]
        return regions

    def _border_color(self) -> QColor:
        if not self.isEnabled():
            return self.color("DisabledBorder")
        if getattr(self, "_elqt_invalid", False):
            return self.color("Danger")
        if self._focused:
            return self.color("Primary")
        if self._hover:
            return self.color("TextDisabled")
        return self.color("Border")

    def paint_content(self, painter) -> None:
        info = self._metrics()
        rect = QRectF(self.rect())
        radius = float(self.token("ElInputRadius"))
        border_width = float(self.token("ElInputBorderWidth")[0])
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
        if self._prefix_icon:
            icon_rect = self._prefix_icon_rect(info)
            ElIcons.paint(painter, icon_rect, self._prefix_icon, self.color("TextPlaceholder"))
        # 后缀图标
        if "clear" in self._hit:
            region = self._hit["clear"]
            color = self.color("TextSecondary" if self._hover_clear else "TextPlaceholder")
            ElIcons.paint(painter, region.adjusted(4, 4, -4, -4), "circle-close-filled", color)
        if "eye" in self._hit:
            region = self._hit["eye"]
            icon = "view" if self._password_visible else "hide"
            color = self.color("TextSecondary" if self._hover_eye else "TextPlaceholder")
            ElIcons.paint(painter, region, icon, color)
        if "suffix" in self._hit and self._suffix_icon:
            ElIcons.paint(painter, self._hit["suffix"], self._suffix_icon, self.color("TextPlaceholder"))
        if info["word_text"]:
            word_font = info["word_font"]
            metrics = QFontMetricsF(word_font)
            text_w = metrics.horizontalAdvance(info["word_text"])
            text_h = metrics.height()
            if self._input_type == "textarea":
                x = rect.right() - pad[2] - text_w
                y = rect.bottom() - pad[3] - text_h
            else:
                x = rect.right() - pad[2] - text_w
                y = (rect.height() - text_h) / 2.0
            draw_text(
                painter,
                QRectF(x, y, text_w + 1, text_h),
                info["word_text"],
                word_font,
                self.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter,
            )

    def _prefix_icon_rect(self, info: dict) -> QRectF:
        pad = info["pad"]
        icon_size = info["icon_size"]
        if self._input_type == "textarea":
            return QRectF(pad[0], pad[1], icon_size, icon_size)
        return QRectF(
            pad[0],
            (self.height() - icon_size) / 2.0,
            icon_size,
            icon_size,
        )

    def mousePressEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            pos = event.position()
            if "clear" in self._hit and self._hit["clear"].contains(pos):
                self.clear()
                self._editor.setFocus()
                event.accept()
                return
            if "eye" in self._hit and self._hit["eye"].contains(pos):
                self._password_visible = not self._password_visible
                if isinstance(self._editor, QLineEdit):
                    self._editor.setEchoMode(
                        QLineEdit.EchoMode.Normal
                        if self._password_visible
                        else QLineEdit.EchoMode.Password
                    )
                self.update()
                event.accept()
                return
            self._editor.setFocus()
            event.accept()
            return
        super().mousePressEvent(event)

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        pos = event.position()
        over_clear = "clear" in self._hit and self._hit["clear"].contains(pos)
        over_eye = "eye" in self._hit and self._hit["eye"].contains(pos)
        if over_clear != self._hover_clear or over_eye != self._hover_eye:
            self._hover_clear = over_clear
            self._hover_eye = over_eye
            if over_clear or over_eye:
                self.setCursor(Qt.CursorShape.PointingHandCursor)
            else:
                self.setCursor(Qt.CursorShape.IBeamCursor)
            self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        self._hover_clear = False
        self._hover_eye = False
        self.setCursor(Qt.CursorShape.IBeamCursor)
        super().leaveEvent(event)


class ElInputNumber(ElWidget):
    """数字输入框（对应 ``ElInputNumber``）：步进、范围钳制、精度与严格步长。"""

    changed = ElSignal()
    increased = ElSignal()
    decreased = ElSignal()

    def __init__(
        self,
        value: float = 0.0,
        *,
        min_value: float | None = None,
        max_value: float | None = None,
        step: float = 1.0,
        precision: int | None = None,
        step_strictly: bool = False,
        disabled: bool = False,
        controls: bool = True,
        controls_position: str = "Right",
        placeholder: str = "",
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._min_value = None if min_value is None else float(min_value)
        self._max_value = None if max_value is None else float(max_value)
        self._step = abs(float(step)) or 1.0
        self._precision = None if precision is None else max(0, int(precision))
        self._step_strictly = bool(step_strictly)
        self._controls = bool(controls)
        self._controls_position = "Left" if str(controls_position).lower() == "left" else "Right"
        self._placeholder = str(placeholder or "")
        self._value = 0.0
        self._hover_button: str | None = None
        self._focused = False
        self._syncing = False
        self._repeat_timer = QTimer(self)
        self._repeat_timer.setInterval(120)
        self._repeat_timer.timeout.connect(self._repeat_step)
        self._repeat_dir = 0
        self._line = QLineEdit(self)
        self._line.setFrame(False)
        self._line.setPlaceholderText(self._placeholder)
        self._line.installEventFilter(self)
        self._line.editingFinished.connect(self._commit_text)
        self._line.returnPressed.connect(self._commit_text)
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Fixed)
        self._value = self._normalize(float(value))
        self.setEnabled(not disabled)
        self._format_into_editor()
        self._sync_style()

    # -- 数值逻辑 ---------------------------------------------------------
    def _derived_precision(self) -> int:
        if self._precision is not None:
            return self._precision
        text = f"{self._step:.10f}".rstrip("0").rstrip(".")
        return len(text.split(".")[1]) if "." in text else 0

    def _normalize(self, value: float) -> float:
        value = float(value)
        if self._step_strictly:
            base = self._min_value if self._min_value is not None else 0.0
            steps = round((value - base) / self._step)
            value = base + steps * self._step
        if self._min_value is not None:
            value = max(self._min_value, value)
        if self._max_value is not None:
            value = min(self._max_value, value)
        precision = self._derived_precision()
        if precision >= 0:
            try:
                value = float(Decimal(str(value)).quantize(Decimal(1).scaleb(-precision), rounding="ROUND_HALF_UP"))
            except InvalidOperation:
                pass
        if value == 0.0:
            value = 0.0
        return value

    def _format_value(self, value: float) -> str:
        precision = self._derived_precision()
        if precision > 0:
            return f"{value:.{precision}f}"
        if float(value).is_integer():
            return str(int(round(value)))
        return f"{value:.10f}".rstrip("0").rstrip(".")

    def _format_into_editor(self) -> None:
        self._syncing = True
        try:
            self._line.setText(self._format_value(self._value))
        finally:
            self._syncing = False
        self._line.setCursorPosition(len(self._line.text()))

    @property
    def value(self) -> float:
        return self._value

    @value.setter
    def value(self, value) -> None:
        self.set_value(value)

    def set_value(self, value, *, emit: bool = True) -> None:
        try:
            numeric = float(value)
        except (TypeError, ValueError):
            return
        if math.isnan(numeric) or math.isinf(numeric):
            return
        new_value = self._normalize(numeric)
        changed = new_value != self._value
        self._value = new_value
        self._format_into_editor()
        self.update()
        if changed and emit:
            self.changed.emit(self._value)

    @property
    def min_value(self):
        return self._min_value

    @min_value.setter
    def min_value(self, value) -> None:
        self._min_value = None if value is None else float(value)
        self.set_value(self._value, emit=False)

    @property
    def max_value(self):
        return self._max_value

    @max_value.setter
    def max_value(self, value) -> None:
        self._max_value = None if value is None else float(value)
        self.set_value(self._value, emit=False)

    @property
    def step(self) -> float:
        return self._step

    @step.setter
    def step(self, value) -> None:
        self._step = abs(float(value)) or 1.0
        self._refresh()

    @property
    def precision(self):
        return self._precision

    @precision.setter
    def precision(self, value) -> None:
        self._precision = None if value is None else max(0, int(value))
        self.set_value(self._value, emit=False)

    @property
    def step_strictly(self) -> bool:
        return self._step_strictly

    @step_strictly.setter
    def step_strictly(self, value: bool) -> None:
        self._step_strictly = bool(value)
        self.set_value(self._value, emit=False)

    @property
    def controls(self) -> bool:
        return self._controls

    @controls.setter
    def controls(self, value: bool) -> None:
        self._controls = bool(value)
        self._refresh()

    @property
    def controls_position(self) -> str:
        return self._controls_position

    @controls_position.setter
    def controls_position(self, value: str) -> None:
        self._controls_position = "Left" if str(value).lower() == "left" else "Right"
        self._refresh()

    @property
    def placeholder(self) -> str:
        return self._placeholder

    @placeholder.setter
    def placeholder(self, value: str) -> None:
        self._placeholder = str(value or "")
        self._line.setPlaceholderText(self._placeholder)

    @property
    def disabled(self) -> bool:
        return not self.isEnabled()

    @disabled.setter
    def disabled(self, value: bool) -> None:
        self.setEnabled(not bool(value))

    @property
    def invalid(self) -> bool:
        return bool(getattr(self, "_elqt_invalid", False))

    @invalid.setter
    def invalid(self, value: bool) -> None:
        self._elqt_invalid = bool(value)
        self.update()

    def set_invalid(self, value: bool) -> None:
        self.invalid = value

    def _can_increase(self) -> bool:
        return self._max_value is None or self._value < self._max_value - 1e-12

    def _can_decrease(self) -> bool:
        return self._min_value is None or self._value > self._min_value + 1e-12

    def increase(self) -> None:
        """增加一个步长并钳制到范围。"""
        if not self.isEnabled():
            return
        self.set_value(self._value + self._step)
        self.increased.emit(self._value)

    def decrease(self) -> None:
        """减少一个步长并钳制到范围。"""
        if not self.isEnabled():
            return
        self.set_value(self._value - self._step)
        self.decreased.emit(self._value)

    def _commit_text(self) -> None:
        text = self._line.text().strip()
        if not text:
            self.set_value(self._value, emit=False)
            return
        try:
            numeric = float(text)
        except ValueError:
            self._format_into_editor()
            return
        previous = self._value
        self.set_value(numeric, emit=False)
        self._format_into_editor()
        if self._value != previous:
            self.changed.emit(self._value)

    # -- 样式 / 布局 ------------------------------------------------------
    def _font(self):
        return self.make_font(f"ElInputNumberFontSize{self.size_variant}", 400)

    def _button_width(self) -> float:
        return float(self.token("ElInputNumberButtonWidth")) if self._controls else 0.0

    def _height(self) -> float:
        return float(self.token(f"ElInputNumberHeight{self.size_variant}"))

    def _padding(self):
        return self.token(f"ElInputNumberPadding{self.size_variant}")

    def sizeHint(self) -> QSize:  # noqa: N802
        return QSize(180, int(round(self._height())))

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        return QSize(80, int(round(self._height())))

    def _button_rects(self) -> tuple[QRectF, QRectF]:
        if not self._controls:
            return QRectF(), QRectF()
        width = self._button_width()
        left = 0.0 if self._controls_position == "Left" else self.width() - width
        height = float(self.height())
        return (
            QRectF(left, 0.0, width, height / 2.0),
            QRectF(left, height / 2.0, width, height / 2.0),
        )

    def _update_editor_geometry(self) -> None:
        pad = self._padding()
        bw = self._button_width()
        height = float(self.height())
        metrics = QFontMetricsF(self._font())
        line_h = max(1, int(round(metrics.height())))
        top = int(round((height - line_h) / 2.0))
        if self._controls_position == "Left":
            left = pad[0] + bw + 6.0
            right = self.width() - pad[2]
        else:
            left = pad[0]
            right = self.width() - bw - 6.0
        if not self._controls:
            right = self.width() - pad[2]
        x = int(round(left))
        w = max(1, int(round(right - left)))
        self._line.setGeometry(x, top, w, line_h)

    def _sync_style(self) -> None:
        font = self._font()
        self._line.setFont(font)
        fg = self.color("TextDisabled" if not self.isEnabled() else "TextRegular").to_hex()
        palette = self._line.palette()
        palette.setColor(QPalette.ColorRole.PlaceholderText, to_qcolor(self.color("TextPlaceholder")))
        self._line.setPalette(palette)
        self._line.setStyleSheet(
            f"background: transparent; border: none; padding: 0px; margin: 0px; color: {fg};"
        )
        self._update_editor_geometry()

    def _refresh(self) -> None:
        self._sync_style()
        super()._refresh()

    def resizeEvent(self, event) -> None:  # noqa: N802
        super().resizeEvent(event)
        self._update_editor_geometry()

    def changeEvent(self, event) -> None:  # noqa: N802
        super().changeEvent(event)
        if event.type() == QEvent.Type.EnabledChange and hasattr(self, "_line"):
            self._line.setReadOnly(not self.isEnabled())
            self._refresh()

    def eventFilter(self, obj, event) -> bool:  # noqa: N802
        if obj is self._line:
            if event.type() == QEvent.Type.FocusIn:
                self._focused = True
                self.update()
            elif event.type() == QEvent.Type.FocusOut:
                self._focused = False
                self._commit_text()
                self.update()
        return super().eventFilter(obj, event)

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter) -> None:
        rect = QRectF(self.rect())
        radius = float(self.token("ElInputNumberRadius"))
        border_width = float(self.token("ElInputNumberBorderWidth")[0])
        if not self.isEnabled():
            border = self.color("DisabledBorder")
            bg = self.color("DisabledBg")
        elif getattr(self, "_elqt_invalid", False):
            border = self.color("Danger")
            bg = self.color("BgBase")
        elif self._focused:
            border = self.color("Primary")
            bg = self.color("BgBase")
        elif self._hover:
            border = self.color("TextDisabled")
            bg = self.color("BgBase")
        else:
            border = self.color("Border")
            bg = self.color("BgBase")
        paint_box(painter, rect, bg=bg, border=border, border_width=border_width, radius=radius)
        if self._controls:
            up, down = self._button_rects()
            bw = self._button_width()
            # 按钮区背景与分隔线
            left = up.left() if self._controls_position == "Right" else 0.0
            panel = QRectF(left, 1.0, bw, self.height() - 2.0)
            if self._hover_button == "up":
                painter.fillRect(up, to_qcolor(self.color("FillLight")))
            elif self._hover_button == "down":
                painter.fillRect(down, to_qcolor(self.color("FillLight")))
            sep = self.color("BorderLight")
            painter.setPen(to_qcolor(sep))
            if self._controls_position == "Right":
                painter.drawLine(QPointF(left, 1.0), QPointF(left, self.height() - 1.0))
            else:
                painter.drawLine(QPointF(left + bw, 1.0), QPointF(left + bw, self.height() - 1.0))
            painter.setPen(to_qcolor(sep))
            painter.drawLine(QPointF(left, up.bottom()), QPointF(left + bw, up.bottom()))
            icon_size = float(self.token("ElInputNumberButtonFontSize"))
            up_color = self.color(
                "TextSecondary"
                if self.isEnabled() and self._can_increase()
                else "TextDisabled"
            )
            down_color = self.color(
                "TextSecondary"
                if self.isEnabled() and self._can_decrease()
                else "TextDisabled"
            )
            up_icon = QRectF(
                up.center().x() - icon_size / 2.0,
                up.center().y() - icon_size / 2.0,
                icon_size,
                icon_size,
            )
            ElIcons.paint(painter, up_icon, "arrow-up", up_color)
            ElIcons.paint(painter, QRectF(down.center().x() - icon_size / 2.0, down.center().y() - icon_size / 2.0, icon_size, icon_size), "arrow-down", down_color)

    def _button_at(self, pos: QPointF) -> str | None:
        if not self._controls:
            return None
        up, down = self._button_rects()
        if up.contains(pos):
            return "up"
        if down.contains(pos):
            return "down"
        return None

    def mousePressEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            button = self._button_at(event.position())
            if button is not None:
                self._qt_btn_pressed = True
                if button == "up":
                    self.increase()
                    self._repeat_dir = 1
                else:
                    self.decrease()
                    self._repeat_dir = -1
                self._hover_button = button
                self._repeat_timer.start(400)
                self.update()
                event.accept()
                return
            self._line.setFocus()
            event.accept()
            return
        super().mousePressEvent(event)

    def _repeat_step(self) -> None:
        if self._repeat_dir > 0:
            self.increase()
        elif self._repeat_dir < 0:
            self.decrease()
        if not self._can_increase() and self._repeat_dir > 0:
            self._repeat_timer.stop()
        if not self._can_decrease() and self._repeat_dir < 0:
            self._repeat_timer.stop()

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        self._repeat_timer.stop()
        self._repeat_dir = 0
        if getattr(self, "_qt_btn_pressed", False):
            self._qt_btn_pressed = False
            event.accept()
            return
        super().mouseReleaseEvent(event)

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        button = self._button_at(event.position())
        if button != self._hover_button:
            self._hover_button = button
            self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_button is not None:
            self._hover_button = None
            self.update()
        super().leaveEvent(event)

    def wheelEvent(self, event) -> None:  # noqa: N802
        if self.isEnabled() and (self._focused or self._hover):
            if event.angleDelta().y() > 0:
                self.increase()
            elif event.angleDelta().y() < 0:
                self.decrease()
            event.accept()
            return
        super().wheelEvent(event)

    def keyPressEvent(self, event) -> None:  # noqa: N802
        if event.key() == Qt.Key.Key_Up:
            self.increase()
            event.accept()
            return
        if event.key() == Qt.Key.Key_Down:
            self.decrease()
            event.accept()
            return
        super().keyPressEvent(event)


class ElPinBox(ElWidget):
    """PIN / 验证码分格输入框（对应 ``ElPinBox``）。

    仅接受数字字符；支持键盘数字输入、退格 / 删除、左右 / Home / End 移动活动格与
    ``input_text`` 多字符输入；输入满 ``length`` 位时触发 ``completed``。
    """

    def __init__(
        self,
        value: str = "",
        *,
        length: int = 6,
        mask: bool = False,
        size=None,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self.value_changed = ElSignal()
        self.completed = ElSignal()
        self._length = max(1, min(12, int(length)))
        self._value = ""
        self._mask = bool(mask)
        self._active_index = 0
        if size is not None:
            self.el_size = size
        self.setFocusPolicy(Qt.FocusPolicy.StrongFocus)
        self.setCursor(Qt.CursorShape.IBeamCursor)
        self.setSizePolicy(QSizePolicy.Policy.Fixed, QSizePolicy.Policy.Fixed)
        if value:
            self.value = value

    @property
    def length(self) -> int:
        return self._length

    @length.setter
    def length(self, value: int) -> None:
        normalized = max(1, min(12, int(value)))
        if normalized == self._length:
            return
        self._length = normalized
        if len(self._value) > self._length:
            self._set_value(self._value[: self._length], keep_active=False)
        self._active_index = min(self._active_index, self._length - 1)
        self._refresh()

    @property
    def value(self) -> str:
        return self._value

    @value.setter
    def value(self, value: str) -> None:
        self._set_value(self._sanitize(value), keep_active=False)
        self._refresh()

    @property
    def mask(self) -> bool:
        return self._mask

    @mask.setter
    def mask(self, value: bool) -> None:
        self._mask = bool(value)
        self._refresh()

    def input_text(self, text: str) -> None:
        """输入一段文本（仅保留数字字符，非数字忽略）。"""
        if not self.isEnabled() or not text:
            return
        digits = "".join(ch for ch in str(text) if ch.isdigit())
        if not digits:
            return
        chars = list(self._value)
        position = min(self._active_index, len(chars))
        for ch in digits:
            if position >= self._length:
                break
            if position < len(chars):
                chars[position] = ch
            else:
                chars.append(ch)
            position += 1
        self._set_value("".join(chars), keep_active=True)
        self._active_index = max(0, min(position, self._length - 1))
        self._refresh()

    def paste(self) -> bool:
        """从系统剪贴板读取文本并按 ``input_text`` 规则输入（仅保留数字）；返回值是否变化。"""
        if not self.isEnabled():
            return False
        clipboard = QApplication.clipboard()
        text = clipboard.text() if clipboard is not None else ""
        if not text:
            return False
        before = self._value
        self.input_text(text)
        return self._value != before

    def _sanitize(self, raw) -> str:
        text = "" if raw is None else str(raw)
        digits = [ch for ch in text if ch.isdigit()]
        return "".join(digits[: self._length])

    def _set_value(self, next_value: str, *, keep_active: bool) -> None:
        if next_value == self._value:
            if not keep_active:
                self._active_index = min(len(self._value), self._length - 1)
            return
        previous = self._value
        self._value = next_value
        if not keep_active:
            self._active_index = min(len(self._value), self._length - 1)
        self.update()
        self.value_changed.emit(self._value)
        if len(self._value) == self._length and len(previous) != self._length:
            self.completed.emit(self._value)

    def _metrics(self):
        variant = self.size_variant
        cell_w = float(self.token(f"ElPinBoxCellWidth{variant}"))
        cell_h = float(self.token(f"ElPinBoxCellHeight{variant}"))
        gap = float(self.token(f"ElPinBoxCellGap{variant}")[2])
        font = self.make_font(f"ElPinBoxFontSize{variant}", 500)
        return cell_w, cell_h, gap, font

    def _cell_rects(self):
        cell_w, cell_h, gap, _font = self._metrics()
        top = (self.height() - cell_h) / 2.0
        return [
            QRectF(i * (cell_w + gap), top, cell_w, cell_h) for i in range(self._length)
        ]

    def sizeHint(self) -> QSize:  # noqa: N802
        cell_w, cell_h, gap, _font = self._metrics()
        width = self._length * cell_w + max(0, self._length - 1) * gap
        return QSize(int(round(width)), int(round(cell_h)))

    def paint_content(self, painter) -> None:
        cell_w, cell_h, _gap, font = self._metrics()
        radius = float(self.token("ElPinBoxRadius"))
        border_w = float(self.token("ElPinBoxBorderWidth")[0])
        active_w = float(self.token("ElPinBoxActiveBorderWidth")[0])
        disabled = not self.isEnabled()
        focused = self.hasFocus() and not disabled
        for index, rect in enumerate(self._cell_rects()):
            filled = index < len(self._value)
            active = index == self._active_index
            bg = self.color("DisabledBg") if disabled else self.color("BgBase")
            if disabled:
                border = self.color("DisabledBorder")
            elif active:
                border = self.color("Primary")
            elif filled:
                border = self.color("PrimaryLight5")
            else:
                border = self.color("Border")
            fg = self.color("DisabledText") if disabled else self.color("TextPrimary")
            paint_box(
                painter,
                rect,
                bg=bg,
                border=border,
                border_width=active_w if (active and focused) else border_w,
                radius=radius,
            )
            if filled:
                display = "●" if self._mask else self._value[index]
                draw_text(
                    painter,
                    rect,
                    display,
                    font,
                    fg,
                    align=Qt.AlignmentFlag.AlignHCenter | Qt.AlignmentFlag.AlignVCenter,
                )

    def keyPressEvent(self, event) -> None:  # noqa: N802
        if not self.isEnabled():
            super().keyPressEvent(event)
            return
        key = event.key()
        if key == Qt.Key.Key_V and (event.modifiers() & Qt.KeyboardModifier.ControlModifier):
            if self.paste():
                event.accept()
                return
        if key == Qt.Key.Key_Backspace:
            if self._value:
                index = min(self._active_index, len(self._value) - 1)
                self._set_value(self._value[:index] + self._value[index + 1 :], keep_active=True)
                self._active_index = max(0, min(index, self._length - 1))
                self._refresh()
            event.accept()
            return
        if key == Qt.Key.Key_Delete:
            if self._value:
                index = min(self._active_index, len(self._value) - 1)
                self._set_value(self._value[:index] + self._value[index + 1 :], keep_active=True)
                self._active_index = max(0, min(index, self._length - 1))
                self._refresh()
            event.accept()
            return
        if key == Qt.Key.Key_Left:
            self._active_index = max(0, self._active_index - 1)
            self._refresh()
            event.accept()
            return
        if key == Qt.Key.Key_Right:
            self._active_index = min(self._length - 1, self._active_index + 1)
            self._refresh()
            event.accept()
            return
        if key == Qt.Key.Key_Home:
            self._active_index = 0
            self._refresh()
            event.accept()
            return
        if key == Qt.Key.Key_End:
            self._active_index = min(len(self._value), self._length - 1)
            self._refresh()
            event.accept()
            return
        text = event.text()
        if text and any(ch.isdigit() for ch in text):
            self.input_text(text)
            event.accept()
            return
        super().keyPressEvent(event)

    def mousePressEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton and self.isEnabled():
            self.setFocus()
            cell_w, cell_h, gap, _font = self._metrics()
            x = event.position().x()
            index = int(x // (cell_w + gap)) if (cell_w + gap) > 0 else 0
            self._active_index = max(0, min(index, self._length - 1))
            self.update()
            event.accept()
            return
        super().mousePressEvent(event)

    def focusInEvent(self, event) -> None:  # noqa: N802
        super().focusInEvent(event)
        self.update()

    def focusOutEvent(self, event) -> None:  # noqa: N802
        super().focusOutEvent(event)
        self.update()
