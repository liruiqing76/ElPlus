"""选择类表单控件：ElCheckbox / ElCheckboxButton / ElCheckboxGroup / ElRadio / ElRadioButton / ElRadioGroup / ElSwitch。"""

from __future__ import annotations

from PySide6.QtCore import QPointF, QRectF, QSize, Qt
from PySide6.QtGui import QFontMetricsF, QPainter
from PySide6.QtWidgets import QBoxLayout, QSizePolicy, QWidget

from .._signal import ElSignal
from ..enums import ElDirection, coerce_enum
from ..icons import ElIcons
from ..painting import draw_text, paint_box, to_qcolor
from ..theme import ElTheme
from ..widget_base import ElWidget


class _CheckableBase(ElWidget):
    """复选框 / 单选框公共绘制与交互（方框 vs 圆框由子类覆盖）。"""

    changed = ElSignal()

    _box_size_token = "ElCheckboxSize"
    _font_token = "ElCheckboxFontSize"
    _height_token = "ElCheckboxHeight"
    _gap_token = "ElCheckboxGap"
    _icon_token = "ElCheckboxIconSize"
    _radius_token = "ElCheckboxRadius"
    _border_token = "ElCheckboxBorderWidth"

    def __init__(
        self,
        text: str = "",
        *,
        value=None,
        checked: bool = False,
        indeterminate: bool = False,
        disabled: bool = False,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._text = str(text or "")
        self._value = value if value is not None else self._text
        self._checked = bool(checked)
        self._indeterminate = bool(indeterminate)
        self._group = None
        self._hover_box = False
        self.setFocusPolicy(Qt.FocusPolicy.StrongFocus)
        self.setSizePolicy(QSizePolicy.Policy.Fixed, QSizePolicy.Policy.Fixed)
        self.setEnabled(not disabled)
        self.setCursor(Qt.CursorShape.PointingHandCursor)

    # -- 属性 -------------------------------------------------------------
    @property
    def text(self) -> str:
        return self._text

    @text.setter
    def text(self, value: str) -> None:
        self._text = str(value or "")
        self._refresh()

    label = text

    @property
    def value(self):
        return self._value

    @value.setter
    def value(self, val) -> None:
        self._value = val

    @property
    def checked(self) -> bool:
        return self._checked

    @checked.setter
    def checked(self, flag: bool) -> None:
        self._set_checked(bool(flag), emit=False)

    @property
    def indeterminate(self) -> bool:
        return self._indeterminate

    @indeterminate.setter
    def indeterminate(self, flag: bool) -> None:
        self._indeterminate = bool(flag)
        self._refresh()

    @property
    def disabled(self) -> bool:
        return not self.isEnabled()

    @disabled.setter
    def disabled(self, flag: bool) -> None:
        self.setEnabled(not bool(flag))

    def _set_checked(self, flag: bool, *, emit: bool = True) -> None:
        if flag == self._checked:
            return
        self._checked = flag
        if flag:
            self._indeterminate = False
        self._refresh()
        if emit:
            self.changed.emit(self._checked)

    # -- 度量 -------------------------------------------------------------
    def _font(self):
        return self.make_font(f"{self._font_token}{self.size_variant}", 400)

    def _box_size(self) -> float:
        return float(self.token(f"{self._box_size_token}{self.size_variant}"))

    def _height(self) -> float:
        return float(self.token(f"{self._height_token}{self.size_variant}"))

    def _gap(self) -> float:
        return float(self.token(self._gap_token)[0])

    def _layout_metrics(self) -> dict:
        font = self._font()
        metrics = QFontMetricsF(font)
        box = self._box_size()
        gap = self._gap() if self._text else 0.0
        text_w = metrics.horizontalAdvance(self._text) if self._text else 0.0
        height = max(self._height(), box)
        width = box + gap + text_w
        return {"font": font, "metrics": metrics, "box": box, "gap": gap, "text_w": text_w, "height": height, "width": width}

    def sizeHint(self) -> QSize:  # noqa: N802
        info = self._layout_metrics()
        return QSize(int(round(info["width"])) + 1, int(round(info["height"])))

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        return self.sizeHint()

    # -- 交互 -------------------------------------------------------------
    def _toggle(self) -> None:
        if not self.isEnabled():
            return
        if self._group is not None and hasattr(self._group, "_on_child_toggle"):
            self._group._on_child_toggle(self)
            return
        self._set_checked(not self._checked, emit=True)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton and self.rect().contains(event.position().toPoint()):
            self._toggle()
            event.accept()
            return
        super().mouseReleaseEvent(event)

    def keyPressEvent(self, event) -> None:  # noqa: N802
        if event.key() == Qt.Key.Key_Space:
            self._toggle()
            event.accept()
            return
        super().keyPressEvent(event)

    def enterEvent(self, event) -> None:  # noqa: N802
        self._hover_box = True
        super().enterEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        self._hover_box = False
        super().leaveEvent(event)

    # -- 颜色 -------------------------------------------------------------
    def _box_colors(self) -> tuple:
        """返回 (背景, 边框, 前景/勾选图标色)。"""
        if not self.isEnabled():
            if self._checked or self._indeterminate:
                return self.color("PrimaryLight5"), self.color("PrimaryLight5"), self.color("White")
            return self.color("FillLight"), self.color("BorderLight"), self.color("TextDisabled")
        if self._checked or self._indeterminate:
            bg = self.color("Primary")
            if self._hover_box:
                bg = self.color("PrimaryLight3")
            return bg, self.color("Primary"), self.color("White")
        border = self.color("Primary") if self._hover_box else self.color("Border")
        return self.color("BgBase"), border, self.color("TextRegular")

    def _label_color(self):
        if not self.isEnabled():
            return self.color("TextDisabled")
        return self.color("TextPrimary")

    def paint_content(self, painter: QPainter) -> None:
        info = self._layout_metrics()
        box = info["box"]
        height = float(self.height())
        y = (height - box) / 2.0
        box_rect = QRectF(0.0, y, box, box)
        self._paint_box(painter, box_rect, info)
        if self._text:
            text_rect = QRectF(box + info["gap"], 0.0, max(0.0, self.width() - box - info["gap"]), height)
            draw_text(
                painter,
                text_rect,
                self._text,
                info["font"],
                self._label_color(),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )

    def _paint_box(self, painter, rect: QRectF, info: dict) -> None:
        bg, border, fg = self._box_colors()
        radius = float(self.token(self._radius_token))
        border_width = float(self.token(self._border_token)[0])
        paint_box(painter, rect, bg=bg, border=border, border_width=border_width, radius=radius)
        if self._icon_token.startswith("ElCheckbox"):
            icon_size = float(self.token(f"{self._icon_token}{self.size_variant}"))
        else:
            icon_size = rect.width() * 0.72
        icon_rect = QRectF(
            rect.center().x() - icon_size / 2.0,
            rect.center().y() - icon_size / 2.0,
            icon_size,
            icon_size,
        )
        if self._indeterminate:
            painter.setPen(to_qcolor(fg))
            painter.setBrush(to_qcolor(fg))
            line_w = max(1.5, icon_size * 0.42)
            painter.drawRoundedRect(
                QRectF(rect.center().x() - line_w / 2.0, rect.center().y() - 1.0, line_w, 2.0),
                1.0,
                1.0,
            )
        elif self._checked:
            ElIcons.paint(painter, icon_rect, "check", fg)


class ElCheckbox(_CheckableBase):
    """复选框（对应 ``ElCheckbox``）。"""

    pass


class ElCheckboxButton(_CheckableBase):
    """按钮式复选框（对应 ``ElCheckboxButton``）。"""

    _font_token = "ElCheckboxFontSize"
    _height_token = "ElCheckboxHeight"
    _radius_token = "ElCheckboxButtonRadius"

    def __init__(self, text: str = "", *, value=None, checked: bool = False, disabled: bool = False, parent=None) -> None:
        super().__init__(text, value=value, checked=checked, disabled=disabled, parent=parent)

    def _padding(self):
        return self.token(f"ElCheckboxButtonPadding{self.size_variant}")

    def _layout_metrics(self) -> dict:
        font = self._font()
        metrics = QFontMetricsF(font)
        pad = self._padding()
        text_w = metrics.horizontalAdvance(self._text) if self._text else 0.0
        height = max(self._height(), metrics.height() + pad[1] + pad[3])
        width = text_w + pad[0] + pad[2]
        return {
            "font": font,
            "metrics": metrics,
            "pad": pad,
            "text_w": text_w,
            "height": height,
            "width": width,
        }

    def paint_content(self, painter: QPainter) -> None:
        info = self._layout_metrics()
        rect = QRectF(self.rect())
        radius = float(self.token("ElCheckboxButtonRadius"))
        border_width = float(self.token("ElCheckboxBorderWidth")[0])
        if not self.isEnabled():
            if self._checked:
                bg = border = self.color("PrimaryLight5")
                fg = self.color("White")
            else:
                bg = self.color("FillLight")
                border = self.color("BorderLight")
                fg = self.color("TextDisabled")
        elif self._checked:
            bg = border = self.color("PrimaryLight3") if self._hover_box else self.color("Primary")
            fg = self.color("White")
        else:
            bg = self.color("BgBase")
            border = self.color("Primary") if self._hover_box else self.color("Border")
            fg = self.color("Primary") if self._hover_box else self.color("TextRegular")
        paint_box(painter, rect, bg=bg, border=border, border_width=border_width, radius=radius)
        draw_text(
            painter,
            rect,
            self._text,
            info["font"],
            fg,
            align=Qt.AlignmentFlag.AlignCenter,
            elide=True,
        )


class _CheckGroupBase(QWidget):
    """ElCheckboxGroup / ElRadioGroup 公共容器：横向 / 纵向排列。"""

    changed = ElSignal()

    _group_gap_token = "ElCheckboxGroupGap"

    def __init__(self, direction: ElDirection | str = ElDirection.HORIZONTAL, *, spacing: float | None = None, parent=None) -> None:
        super().__init__(parent)
        from PySide6.QtWidgets import QBoxLayout

        self._direction = coerce_enum(direction, ElDirection)
        orientation = (
            QBoxLayout.Direction.LeftToRight
            if self._direction == ElDirection.HORIZONTAL
            else QBoxLayout.Direction.TopToBottom
        )
        self._layout = QBoxLayout(orientation, self)
        self._layout.setContentsMargins(0, 0, 0, 0)
        if spacing is None:
            spacing = float(ElTheme.token(self._group_gap_token))
        self._layout.setSpacing(int(round(spacing)))
        self._layout.addStretch(1)
        self._items: list = []
        self.setSizePolicy(QSizePolicy.Policy.Preferred, QSizePolicy.Policy.Preferred)

    @property
    def items(self) -> list:
        return list(self._items)

    def add(self, item):
        """添加一个选项控件并接管选择状态。"""
        if item not in self._items:
            self._items.append(item)
            item._group = self
            item.changed.connect(lambda _checked, _item=item: self._on_child_changed(_item))
            self._layout.insertWidget(self._layout.count() - 1, item)
        self._sync_from_value(emit=False)
        return item

    def body_layout(self):
        return self._layout

    def _on_child_toggle(self, item) -> None:
        """用户点击选项时由选项控件回调（默认按单选/多选子类实现）。"""
        raise NotImplementedError

    def _on_child_changed(self, item) -> None:
        """选项自身 ``changed`` 触发（例如程序改 checked 也会到达）。"""

    def _sync_from_value(self, *, emit: bool = False) -> None:
        raise NotImplementedError


class ElCheckboxGroup(_CheckGroupBase):
    """复选框组（对应 ``ElCheckboxGroup``）：``value`` 为已选值列表。"""

    def __init__(
        self,
        value=None,
        *,
        min_value: int | None = None,
        max_value: int | None = None,
        direction: ElDirection | str = ElDirection.HORIZONTAL,
        parent=None,
    ) -> None:
        super().__init__(direction, parent=parent)
        self._value: list = list(value or [])
        self._min = None if min_value is None else int(min_value)
        self._max = None if max_value is None else int(max_value)
        self._updating = False

    @property
    def value(self) -> list:
        return list(self._value)

    @value.setter
    def value(self, values) -> None:
        self._value = list(values or [])
        self._sync_from_value(emit=False)

    def add_option(self, label: str, value=None, *, disabled: bool = False, button: bool = False):
        cls = ElCheckboxButton if button else ElCheckbox
        item = cls(label, value=value, disabled=disabled)
        item.checked = (item.value in self._value)
        return self.add(item)

    def _sync_from_value(self, *, emit: bool = False) -> None:
        if self._updating:
            return
        self._updating = True
        try:
            for item in self._items:
                item._set_checked(item.value in self._value, emit=False)
        finally:
            self._updating = False

    def _on_child_toggle(self, item) -> None:
        if self._updating:
            return
        if not item.checked and len(self._value) >= (self._max if self._max is not None else 10**9):
            item._set_checked(False, emit=False)
            return
        if item.checked and self._min is not None and len(self._value) <= self._min:
            item._set_checked(True, emit=False)
            return
        item._set_checked(not item.checked, emit=False)
        self._on_child_changed(item)

    def _on_child_changed(self, item) -> None:
        if self._updating:
            return
        values = [cb.value for cb in self._items if getattr(cb, "checked", False)]
        if values != self._value:
            self._value = values
            self.changed.emit(list(values))

    def _on_checked_changed(self) -> None:
        if self._updating:
            return
        self._value = [cb.value for cb in self._items if cb.checked]
        self.changed.emit(list(self._value))

    def _refresh(self) -> None:
        super()._refresh()


class ElRadio(_CheckableBase):
    """单选框（对应 ``ElRadio``）。"""

    _box_size_token = "ElRadioSize"
    _font_token = "ElRadioFontSize"
    _height_token = "ElRadioHeight"
    _gap_token = "ElRadioGap"
    _radius_token = "ElRadioRadius"
    _border_token = "ElRadioBorderWidth"
    _icon_token = "ElRadioInnerSize"

    def __init__(
        self,
        text: str = "",
        *,
        value=None,
        checked: bool = False,
        disabled: bool = False,
        parent=None,
    ) -> None:
        super().__init__(text, value=value, checked=checked, disabled=disabled, parent=parent)

    def _box_colors(self) -> tuple:
        if not self.isEnabled():
            if self._checked:
                return self.color("BgBase"), self.color("PrimaryLight5"), self.color("PrimaryLight5")
            return self.color("FillLight"), self.color("BorderLight"), self.color("TextDisabled")
        if self._checked:
            return self.color("BgBase"), self.color("Primary"), self.color("Primary")
        border = self.color("Primary") if self._hover_box else self.color("Border")
        return self.color("BgBase"), border, self.color("Primary")

    def _paint_box(self, painter, rect: QRectF, info: dict) -> None:
        bg, border, dot = self._box_colors()
        border_width = float(self.token("ElRadioBorderWidth")[0])
        radius = rect.width() / 2.0
        paint_box(painter, rect, bg=bg, border=border, border_width=border_width, radius=radius)
        if self._checked:
            inner = float(self.token("ElRadioInnerSize"))
            inner = min(inner, rect.width() - 2 * border_width - 2.0)
            if inner > 0:
                dot_rect = QRectF(
                    rect.center().x() - inner / 2.0,
                    rect.center().y() - inner / 2.0,
                    inner,
                    inner,
                )
                painter.setPen(Qt.PenStyle.NoPen)
                painter.setBrush(to_qcolor(dot))
                painter.drawEllipse(dot_rect)

    def _toggle(self) -> None:
        if not self.isEnabled():
            return
        if self._group is not None and hasattr(self._group, "_on_child_toggle"):
            self._group._on_child_toggle(self)
            return
        self._set_checked(True, emit=True)


class ElRadioButton(ElRadio):
    """按钮式单选框（对应 ``ElRadioButton``）。"""

    def __init__(self, text: str = "", *, value=None, checked: bool = False, disabled: bool = False, parent=None) -> None:
        super().__init__(text, value=value, checked=checked, disabled=disabled, parent=parent)

    def _padding(self):
        return self.token(f"ElRadioButtonPadding{self.size_variant}")

    def _layout_metrics(self) -> dict:
        font = self._font()
        metrics = QFontMetricsF(font)
        pad = self._padding()
        text_w = metrics.horizontalAdvance(self._text) if self._text else 0.0
        height = max(self._height(), metrics.height() + pad[1] + pad[3])
        width = text_w + pad[0] + pad[2]
        return {
            "font": font,
            "metrics": metrics,
            "pad": pad,
            "text_w": text_w,
            "height": height,
            "width": width,
        }

    def paint_content(self, painter: QPainter) -> None:
        info = self._layout_metrics()
        rect = QRectF(self.rect())
        radius = float(self.token("ElRadioButtonRadius"))
        border_width = float(self.token("ElRadioBorderWidth")[0])
        if not self.isEnabled():
            if self._checked:
                bg = border = self.color("PrimaryLight5")
                fg = self.color("White")
            else:
                bg = self.color("FillLight")
                border = self.color("BorderLight")
                fg = self.color("TextDisabled")
        elif self._checked:
            bg = border = self.color("Primary")
            fg = self.color("White")
        else:
            bg = self.color("BgBase")
            border = self.color("Primary") if self._hover_box else self.color("Border")
            fg = self.color("Primary") if self._hover_box else self.color("TextRegular")
        paint_box(painter, rect, bg=bg, border=border, border_width=border_width, radius=radius)
        draw_text(
            painter,
            rect,
            self._text,
            info["font"],
            fg,
            align=Qt.AlignmentFlag.AlignCenter,
            elide=True,
        )


class ElRadioGroup(_CheckGroupBase):
    """单选框组（对应 ``ElRadioGroup``）。"""

    _group_gap_token = "ElRadioGroupGap"

    def __init__(
        self,
        value=None,
        *,
        direction: ElDirection | str = ElDirection.HORIZONTAL,
        parent=None,
    ) -> None:
        super().__init__(direction, parent=parent)
        self._value = value
        self._updating = False

    @property
    def value(self):
        return self._value

    @value.setter
    def value(self, val) -> None:
        self._value = val
        self._sync_from_value(emit=False)

    def add_option(self, label: str, value=None, *, disabled: bool = False, button: bool = False):
        cls = ElRadioButton if button else ElRadio
        item = cls(label, value=value, disabled=disabled)
        item.checked = item.value == self._value if self._value is not None else False
        return self.add(item)

    def _sync_from_value(self, *, emit: bool = False) -> None:
        if self._updating:
            return
        self._updating = True
        try:
            for item in self._items:
                want = self._value is not None and item.value == self._value
                item._set_checked(want, emit=False)
        finally:
            self._updating = False

    def _on_child_toggle(self, item) -> None:
        if self._updating or not item.isEnabled():
            return
        self._updating = True
        try:
            for other in self._items:
                other._set_checked(other is item, emit=False)
        finally:
            self._updating = False
        changed = item.value != self._value
        self._value = item.value
        if changed:
            self.changed.emit(self._value)

    def _on_child_changed(self, item) -> None:
        if self._updating:
            return
        if item.checked:
            self._updating = True
            try:
                for other in self._items:
                    if other is not item:
                        other._set_checked(False, emit=False)
            finally:
                self._updating = False
            if item.value != self._value:
                self._value = item.value
                self.changed.emit(self._value)


class ElSwitch(ElWidget):
    """开关（对应 ``ElSwitch``）：可带左右文案与切换前拦截回调。"""

    changed = ElSignal()

    def __init__(
        self,
        checked: bool = False,
        *,
        active_text: str = "",
        inactive_text: str = "",
        disabled: bool = False,
        before_change=None,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._checked = bool(checked)
        self._active_text = str(active_text or "")
        self._inactive_text = str(inactive_text or "")
        self._before_change = before_change
        self._loading = False
        self.setFocusPolicy(Qt.FocusPolicy.StrongFocus)
        self.setSizePolicy(QSizePolicy.Policy.Fixed, QSizePolicy.Policy.Fixed)
        self.setEnabled(not disabled)
        self.setCursor(Qt.CursorShape.PointingHandCursor)

    @property
    def checked(self) -> bool:
        return self._checked

    @checked.setter
    def checked(self, flag: bool) -> None:
        flag = bool(flag)
        if flag != self._checked:
            self._checked = flag
            self._refresh()

    @property
    def value(self) -> bool:
        return self._checked

    @value.setter
    def value(self, flag: bool) -> None:
        self.checked = flag

    @property
    def active_text(self) -> str:
        return self._active_text

    @active_text.setter
    def active_text(self, value: str) -> None:
        self._active_text = str(value or "")
        self._refresh()

    @property
    def inactive_text(self) -> str:
        return self._inactive_text

    @inactive_text.setter
    def inactive_text(self, value: str) -> None:
        self._inactive_text = str(value or "")
        self._refresh()

    @property
    def disabled(self) -> bool:
        return not self.isEnabled()

    @disabled.setter
    def disabled(self, flag: bool) -> None:
        self.setEnabled(not bool(flag))

    @property
    def loading(self) -> bool:
        return self._loading

    @loading.setter
    def loading(self, flag: bool) -> None:
        self._loading = bool(flag)
        self.update()

    def _font(self):
        return self.make_font(f"ElSwitchFontSize{self.size_variant}", 400)

    def _track_size(self) -> QSize:
        return QSize(
            int(round(float(self.token(f"ElSwitchWidth{self.size_variant}")))),
            int(round(float(self.token(f"ElSwitchHeight{self.size_variant}")))),
        )

    def _gap_left(self) -> float:
        return float(self.token("ElSwitchTextGapLeft")[2]) if self._inactive_text else 0.0

    def _gap_right(self) -> float:
        return float(self.token("ElSwitchTextGap")[0]) if self._active_text else 0.0

    def _text_metrics(self):
        font = self._font()
        metrics = QFontMetricsF(font)
        left_w = metrics.horizontalAdvance(self._inactive_text) if self._inactive_text else 0.0
        right_w = metrics.horizontalAdvance(self._active_text) if self._active_text else 0.0
        return font, metrics, left_w, right_w

    def _track_rect(self) -> QRectF:
        track = self._track_size()
        _font, _metrics, left_w, _right_w = self._text_metrics()
        x = left_w + self._gap_left()
        y = (self.height() - track.height()) / 2.0
        return QRectF(x, y, track.width(), track.height())

    def sizeHint(self) -> QSize:  # noqa: N802
        track = self._track_size()
        font, metrics, left_w, right_w = self._text_metrics()
        width = track.width() + left_w + right_w + self._gap_left() + self._gap_right()
        height = max(track.height(), metrics.height())
        return QSize(int(round(width)) + 1, int(round(height)) + 1)

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        return self.sizeHint()

    def _toggle(self) -> None:
        if not self.isEnabled() or self._loading:
            return
        target = not self._checked
        if callable(self._before_change):
            try:
                allowed = self._before_change()
            except Exception:
                allowed = False
            if allowed is False:
                return
        self._checked = target
        self._refresh()
        self.changed.emit(self._checked)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton and self.rect().contains(event.position().toPoint()):
            self._toggle()
            event.accept()
            return
        super().mouseReleaseEvent(event)

    def keyPressEvent(self, event) -> None:  # noqa: N802
        if event.key() in (Qt.Key.Key_Space, Qt.Key.Key_Return, Qt.Key.Key_Enter):
            self._toggle()
            event.accept()
            return
        super().keyPressEvent(event)

    def paint_content(self, painter: QPainter) -> None:
        track = self._track_rect()
        font, metrics, left_w, _right_w = self._text_metrics()
        radius = min(float(self.token("ElSwitchRadius")), track.height() / 2.0)
        border = self.color("Border")
        if not self.isEnabled():
            bg = self.color("PrimaryLight5") if self._checked else self.color("FillLight")
            border = self.color("PrimaryLight5") if self._checked else self.color("BorderLight")
        elif self._checked:
            bg = self.color("PrimaryLight3") if self._hover else self.color("Primary")
            border = bg
        else:
            bg = self.color("BorderLight") if self._hover else self.color("Border")
        paint_box(painter, track, bg=bg, border=border, border_width=0.0, radius=radius)
        thumb = float(self.token(f"ElSwitchThumbSize{self.size_variant}"))
        margin = self.token("ElSwitchThumbMargin")
        left = margin[0] if not self._checked else track.width() - thumb - margin[0]
        thumb_rect = QRectF(track.left() + left, track.center().y() - thumb / 2.0, thumb, thumb)
        painter.setPen(Qt.PenStyle.NoPen)
        painter.setBrush(to_qcolor(self.color("BgBase")))
        painter.drawEllipse(thumb_rect)
        if self._inactive_text:
            color = self.color("TextPrimary") if not self._checked else self.color("TextPlaceholder")
            if not self.isEnabled():
                color = self.color("TextDisabled")
            draw_text(
                painter,
                QRectF(0.0, 0.0, left_w, self.height()),
                self._inactive_text,
                font,
                color,
                align=Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
        if self._active_text:
            color = self.color("Primary") if self._checked else self.color("TextPlaceholder")
            if not self.isEnabled():
                color = self.color("TextDisabled")
            start = track.right() + self._gap_right()
            draw_text(
                painter,
                QRectF(start, 0.0, max(0.0, self.width() - start), self.height()),
                self._active_text,
                font,
                color,
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
