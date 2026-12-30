"""布局容器：ElRow / ElCol / ElContainer / ElHeader / ElAside / ElMain / ElFooter。"""

from __future__ import annotations

from PySide6.QtCore import QSize
from PySide6.QtWidgets import QBoxLayout, QGridLayout, QSizePolicy, QVBoxLayout, QWidget

from .base_widget import ElWidget
from .enums import ElDirection, coerce_enum


class ElCol(QWidget):
    """栅格列（对应 ``ElCol``，24 栅格；``span`` 占列数，``offset`` 左偏移列数）。"""

    def __init__(
        self,
        span: int = 24,
        *,
        offset: int = 0,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._span = max(0, min(24, int(span)))
        self._offset = max(0, min(24, int(offset)))
        self._layout = QVBoxLayout(self)
        self._layout.setContentsMargins(0, 0, 0, 0)
        self._layout.setSpacing(0)

    @property
    def span(self) -> int:
        return self._span

    @span.setter
    def span(self, value: int) -> None:
        self._span = max(0, min(24, int(value)))

    @property
    def offset(self) -> int:
        return self._offset

    @offset.setter
    def offset(self, value: int) -> None:
        self._offset = max(0, min(24, int(value)))

    def add(self, widget: QWidget, stretch: int = 0) -> QWidget:
        self._layout.addWidget(widget, stretch)
        return widget

    @property
    def body_layout(self) -> QVBoxLayout:
        return self._layout


class ElRow(QWidget):
    """栅格行（对应 ``ElRow``，``gutter`` 为列间距）。"""

    def __init__(self, gutter: int = 0, *, wrap: bool = True, parent=None) -> None:
        super().__init__(parent)
        self._gutter = max(0, int(gutter))
        self._wrap = bool(wrap)
        self._grid = QGridLayout(self)
        self._grid.setContentsMargins(0, 0, 0, 0)
        self._grid.setHorizontalSpacing(self._gutter)
        self._grid.setVerticalSpacing(self._gutter)
        for column in range(24):
            self._grid.setColumnStretch(column, 1)
        self._cursor = 0
        self._row = 0
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Preferred)

    @property
    def gutter(self) -> int:
        return self._gutter

    @gutter.setter
    def gutter(self, value: int) -> None:
        self._gutter = max(0, int(value))
        self._grid.setHorizontalSpacing(self._gutter)
        self._grid.setVerticalSpacing(self._gutter)

    def add(self, col: ElCol) -> ElCol:
        """添加一列（超出 24 栅格时自动换行）。"""
        if not isinstance(col, ElCol):
            wrapper = ElCol()
            wrapper.add(col)
            col = wrapper
        offset = col.offset
        span = max(1, col.span)
        if self._cursor + offset + span > 24 and self._cursor > 0:
            self._row += 1
            self._cursor = 0
        self._grid.addWidget(col, self._row, self._cursor + offset, 1, span)
        self._cursor += offset + span
        if self._cursor >= 24:
            self._row += 1
            self._cursor = 0
        return col

    def add_widget(self, widget: QWidget, *, span: int = 24, offset: int = 0) -> ElCol:
        col = ElCol(span, offset=offset)
        col.add(widget)
        self.add(col)
        return col


def _container_layout(container: QWidget, direction: ElDirection) -> QBoxLayout:
    orientation = (
        QBoxLayout.Direction.LeftToRight
        if direction == ElDirection.HORIZONTAL
        else QBoxLayout.Direction.TopToBottom
    )
    old = container.layout()
    if old is not None:
        holder = QWidget()
        holder.setLayout(old)
        holder.deleteLater()
    layout = QBoxLayout(orientation, container)
    layout.setContentsMargins(0, 0, 0, 0)
    layout.setSpacing(0)
    return layout


class ElContainer(QWidget):
    """布局容器（对应 ``ElContainer``），横向或纵向排列子元素。"""

    def __init__(
        self,
        direction: ElDirection | str = ElDirection.HORIZONTAL,
        *,
        children: list[QWidget] | None = None,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._direction = coerce_enum(direction, ElDirection)
        self._layout = _container_layout(self, self._direction)
        for child in children or []:
            self.add(child)

    @property
    def direction(self) -> ElDirection:
        return self._direction

    @direction.setter
    def direction(self, value) -> None:
        direction = coerce_enum(value, ElDirection)
        if direction == self._direction:
            return
        self._direction = direction
        self._layout = _container_layout(self, direction)

    def add(self, widget: QWidget, stretch: int = 0) -> QWidget:
        self._layout.addWidget(widget, stretch)
        return widget

    def add_stretch(self, stretch: int = 1) -> None:
        self._layout.addStretch(stretch)

    @property
    def body_layout(self) -> QBoxLayout:
        return self._layout


class _LayoutSection(ElWidget):
    """Header / Footer / Aside / Main 的公共实现：内边距来自布局令牌。"""

    _padding_token = "ElLayoutMainPadding"
    _size_token: str | None = None
    _horizontal = False

    def __init__(self, parent=None) -> None:
        super().__init__(parent)
        self._layout = QVBoxLayout(self)
        self._layout.setSpacing(0)
        self._apply_padding()
        if self._size_token:
            if self._horizontal:
                self.setSizePolicy(QSizePolicy.Policy.Fixed, QSizePolicy.Policy.Expanding)
            else:
                self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Fixed)
        else:
            self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Expanding)

    def _padding(self):
        return self.token(self._padding_token)

    def _apply_padding(self) -> None:
        from ..theme import ElTheme

        pad = ElTheme.token(self._padding_token)
        self._layout.setContentsMargins(
            int(round(pad[0])), int(round(pad[1])), int(round(pad[2])), int(round(pad[3]))
        )

    def _on_theme_changed(self) -> None:
        self._apply_padding()
        super()._on_theme_changed()

    def paint_content(self, painter) -> None:
        # 背景由外层容器决定（透明）
        pass

    def add(self, widget: QWidget, stretch: int = 0) -> QWidget:
        self._layout.addWidget(widget, stretch)
        return widget

    @property
    def body_layout(self) -> QVBoxLayout:
        return self._layout

    def sizeHint(self) -> QSize:  # noqa: N802
        from ..theme import ElTheme

        pad = ElTheme.token(self._padding_token)
        base = self._layout.sizeHint()
        width = base.width()
        height = base.height()
        if self._size_token:
            size = float(ElTheme.token(self._size_token))
            if self._horizontal:
                width = size
                height = max(height, 1)
            else:
                height = size
                width = max(width, 1)
        return QSize(int(round(width)), int(round(height)))


class ElHeader(_LayoutSection):
    """布局头部（高度走 ``ElLayoutHeaderHeight``，内边距走 ``ElLayoutHeaderPadding``）。"""

    _padding_token = "ElLayoutHeaderPadding"
    _size_token = "ElLayoutHeaderHeight"


class ElFooter(_LayoutSection):
    """布局底部（高度走 ``ElLayoutFooterHeight``，内边距走 ``ElLayoutFooterPadding``）。"""

    _padding_token = "ElLayoutFooterPadding"
    _size_token = "ElLayoutFooterHeight"


class ElAside(_LayoutSection):
    """布局侧栏（宽度走 ``ElLayoutAsideWidth``，内边距走 ``ElLayoutAsidePadding``）。"""

    _padding_token = "ElLayoutAsidePadding"
    _size_token = "ElLayoutAsideWidth"
    _horizontal = True


class ElMain(_LayoutSection):
    """布局主体（内边距走 ``ElLayoutMainPadding``）。"""

    _padding_token = "ElLayoutMainPadding"
