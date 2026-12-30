"""ElQT 控件基类：主题联动重绘、尺寸解析、令牌 / 字体 / 文案访问。"""

from __future__ import annotations

from .config import ElConfigScope, ElSizeScope, normalize_size
from .locale import ElLocale
from .painting import make_font
from .theme import ElTheme
from PySide6.QtCore import QEvent
from PySide6.QtGui import QPainter
from PySide6.QtWidgets import QWidget


def el_property(name: str, default=None, normalizer=None, *, refresh: bool = True):
    """声明一个带刷新触发的 Qt 控件属性（属性值存于 ``_<name>``）。"""
    storage = "_" + name

    def getter(self):
        return getattr(self, storage, default)

    def setter(self, value):
        if normalizer is not None and value is not None:
            value = normalizer(value)
        setattr(self, storage, value)
        if refresh:
            self._refresh()

    return property(getter, setter)


class _ElWidgetMixin:
    """与 QWidget 混用的公共能力（便于 QAbstractButton 等子类复用）。"""

    def _init_el_widget(self) -> None:
        from ._signal import ElSignal

        self._elqt_size = None
        self._hover = False
        # 类级声明的 ElSignal 需要复制为实例级，避免同一控件的多个实例共用监听列表
        for cls in type(self).__mro__:
            for name, value in vars(cls).items():
                if isinstance(value, ElSignal) and name not in self.__dict__:
                    setattr(self, name, ElSignal())
        ElTheme.changed.connect(self._on_theme_changed)

    # -- 尺寸档位 ---------------------------------------------------------
    @property
    def el_size(self):
        """本控件的尺寸档位覆盖（ElSize 或 None = 继承父级 / 全局默认）。"""
        return getattr(self, "_elqt_size", None)

    @el_size.setter
    def el_size(self, value) -> None:
        self._elqt_size = normalize_size(value) if value is not None else None
        self._refresh()

    def resolved_size(self):
        """解析生效的尺寸档位（ElSize）。"""
        return ElSizeScope.get_size(self)

    @property
    def size_variant(self) -> str:
        """生效尺寸的后缀字符串：``Small`` / ``Default`` / ``Large``。"""
        return self.resolved_size().value

    # -- 令牌 / 配色 / 字体 -----------------------------------------------
    def token(self, key: str):
        return ElTheme.token(key)

    def color(self, name: str):
        return ElTheme.color(name)

    def make_font(
        self,
        size_token: str = "ElFontSizeBase",
        weight: int = 400,
        *,
        size_px: float | None = None,
        family_token: str = "ElFontFamily",
        **kwargs,
    ):
        size = float(self.token(size_token)) if size_px is None else float(size_px)
        return make_font(self.token(family_token), size, weight, **kwargs)

    # -- 文案 -------------------------------------------------------------
    def locale(self) -> ElLocale:
        return ElLocale.from_name(ElConfigScope.resolve_locale_name(self))

    def locale_text(self, key: str, default: str | None = None) -> str:
        return self.locale().text(key, default)

    # -- 刷新 -------------------------------------------------------------
    def _refresh(self) -> None:
        self.updateGeometry()
        self.update()

    def _on_theme_changed(self) -> None:
        self._refresh()

    def enterEvent(self, event) -> None:  # noqa: N802 (Qt 命名)
        self._hover = True
        self.update()
        super().enterEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        self._hover = False
        self.update()
        super().leaveEvent(event)

    def changeEvent(self, event) -> None:  # noqa: N802
        from PySide6.QtCore import QEvent

        super().changeEvent(event)
        if event.type() == QEvent.Type.EnabledChange:
            self.update()


def init_paint(painter) -> None:
    """统一开启抗锯齿。"""
    from PySide6.QtGui import QPainter

    painter.setRenderHint(QPainter.RenderHint.Antialiasing, True)
    painter.setRenderHint(QPainter.RenderHint.TextAntialiasing, True)


class ElWidget(_ElWidgetMixin, QWidget):
    """所有 ElQT 自绘控件的基类。"""

    def __init__(self, parent=None) -> None:
        super().__init__(parent)
        self._init_el_widget()

    def paintEvent(self, event) -> None:  # noqa: N802
        painter = QPainter(self)
        init_paint(painter)
        try:
            self.paint_content(painter)
        finally:
            painter.end()

    def paint_content(self, painter: QPainter) -> None:
        """子类实现：在控件的完整矩形内绘制内容。"""
        raise NotImplementedError
