"""ElIcon —— Element Plus 风格图标控件。"""

from __future__ import annotations

from PySide6.QtCore import QRectF, QSize, Qt, QTimer
from PySide6.QtWidgets import QSizePolicy

from ..color import ElColor
from ..icons import ElIcons
from ..painting import to_qcolor
from ..theme import ElTheme
from .base import el_property
from .base_widget import ElWidget


class ElIcon(ElWidget):
    """图标控件（对应 ElPlus ``ElIcon`` 与 Element Plus ``el-icon``）。"""

    name = el_property("name", None, normalizer=lambda v: ElIcons.get(v) if v is not None else None)
    icon_size = el_property("icon_size", None, normalizer=lambda v: float(v))
    icon_color = el_property(
        "icon_color", None, normalizer=lambda v: ElColor.coerce(v) if v is not None else None
    )

    def __init__(
        self,
        name: str | None = None,
        *,
        size: float | None = None,
        color=None,
        spin: bool = False,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._angle = 0.0
        self._timer = QTimer(self)
        self._timer.setInterval(16)
        self._timer.timeout.connect(self._tick)
        self._name = ElIcons.get(name) if name is not None else None
        self._icon_size = float(size) if size is not None else None
        self._icon_color = ElColor.coerce(color) if color is not None else None
        self._spin = bool(spin)
        self.setSizePolicy(QSizePolicy.Policy.Fixed, QSizePolicy.Policy.Fixed)
        if self._spin:
            self._timer.start()

    # -- 属性变化时启停动画 -------------------------------------------------
    @property
    def spin(self) -> bool:
        return self._spin

    @spin.setter
    def spin(self, value) -> None:
        self._spin = bool(value)
        self._apply_spin_state()
        self.update()

    def _apply_spin_state(self) -> None:
        if self._spin and self.isVisible():
            if not self._timer.isActive():
                self._timer.start()
        else:
            self._timer.stop()
            self._angle = 0.0

    def showEvent(self, event) -> None:  # noqa: N802
        super().showEvent(event)
        self._apply_spin_state()

    def hideEvent(self, event) -> None:  # noqa: N802
        super().hideEvent(event)
        self._timer.stop()

    def _tick(self) -> None:
        duration = float(ElTheme.token("ElIconSpinDuration")) or 1000.0
        self._angle = (self._angle + 360.0 * 16.0 / duration) % 360.0
        self.update()

    def effective_icon_size(self) -> float:
        if self._icon_size is not None:
            return self._icon_size
        return float(ElTheme.token(f"ElIconSize{self.size_variant}"))

    def sizeHint(self) -> QSize:  # noqa: N802
        size = max(1, int(round(self.effective_icon_size())))
        return QSize(size, size)

    def paint_content(self, painter) -> None:
        name = self._name
        if not name:
            return
        size = self.effective_icon_size()
        color = self._icon_color or self.color("TextRegular")
        if not self.isEnabled():
            color = self.color("TextDisabled")
        rect = QRectF(0, 0, size, size)
        rect.moveCenter(QRectF(self.rect()).center())
        if self._spin and self._angle:
            painter.save()
            painter.translate(rect.center())
            painter.rotate(self._angle)
            local = QRectF(-size / 2.0, -size / 2.0, size, size)
            ElIcons.paint(painter, local, name, color)
            painter.restore()
        else:
            ElIcons.paint(painter, rect, name, color)

    # 让 el_property 的 setter 在旋转变更时也维护定时器
    def set_spin(self, value: bool) -> None:
        self._spin = bool(value)
        self._apply_spin_state()
        self.update()

    def set_name(self, value: str | None) -> None:
        self._name = ElIcons.get(value) if value is not None else None
        self._refresh()
