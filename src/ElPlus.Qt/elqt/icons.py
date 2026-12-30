"""Element Plus 官方图标（293 个，来自 assets/icons 的 SVG）。

用法::

    ElIcons.Search                 # -> "search"
    ElIcons.get("add-location")    # -> "add-location"
    ElIcons.render_pixmap("search", "#606266", 16)
    ElIcons.paint(painter, rect, "search", color)

图标用 QtSvg 按当前前景色着色渲染并按 (图标, 颜色, 尺寸) 缓存。
"""

from __future__ import annotations

import json
import re
from pathlib import Path

_ASSETS_DIR = Path(__file__).resolve().parent / "assets" / "icons"
_DATA_DIR = Path(__file__).resolve().parent / "data"

with open(_DATA_DIR / "icons.json", encoding="utf-8") as _handle:
    _ICON_NAMES: set[str] = set(json.load(_handle)["icons"])

_SVG_CACHE: dict[str, bytes] = {}
_PIXMAP_CACHE: dict[tuple[str, str, int], object] = {}


def _pascal_to_kebab(name: str) -> str:
    step1 = re.sub(r"(?<=[a-z0-9])(?=[A-Z])", "-", name)
    return step1.lower()


def canonical_icon_name(name: str) -> str:
    """把 PascalCase / kebab-case 图标名归一化为 SVG 文件名（kebab-case）。"""
    if not isinstance(name, str) or not name.strip():
        raise KeyError("图标名不能为空。")
    raw = name.strip()
    candidates = [raw, _pascal_to_kebab(raw), raw.lower().replace("_", "-")]
    for candidate in candidates:
        if candidate in _ICON_NAMES:
            return candidate
    raise KeyError(f"未知图标: {name}")


class _ElIconsMeta(type):
    def __getattr__(cls, name: str):
        if name.startswith("_"):
            raise AttributeError(name)
        try:
            return canonical_icon_name(name)
        except KeyError as exc:
            raise AttributeError(f"未知图标: {name}") from exc


class ElIcons(metaclass=_ElIconsMeta):
    """图标集合门面（对应 WPF ``ElIcons``）：属性访问返回 kebab-case 图标名。"""

    @classmethod
    def get(cls, name: str) -> str:
        return canonical_icon_name(name)

    @classmethod
    def has(cls, name: str) -> bool:
        try:
            canonical_icon_name(name)
            return True
        except KeyError:
            return False

    @classmethod
    def names(cls) -> list[str]:
        return sorted(_ICON_NAMES)

    @classmethod
    def svg_bytes(cls, name: str) -> bytes:
        canonical = canonical_icon_name(name)
        data = _SVG_CACHE.get(canonical)
        if data is None:
            data = (_ASSETS_DIR / f"{canonical}.svg").read_bytes()
            _SVG_CACHE[canonical] = data
        return data

    @classmethod
    def render_pixmap(cls, name: str, color, size: int):
        """把图标按指定前景色渲染为 QPixmap（带缓存）。"""
        from PySide6.QtCore import QByteArray
        from PySide6.QtGui import QPainter, QPixmap
        from PySide6.QtCore import Qt
        from PySide6.QtSvg import QSvgRenderer

        from .color import ElColor

        canonical = canonical_icon_name(name)
        resolved_color = ElColor.coerce(color)
        pixel_size = max(1, int(round(size)))
        key = (canonical, resolved_color.to_hex(), pixel_size)
        cached = _PIXMAP_CACHE.get(key)
        if cached is not None:
            return cached

        svg = cls.svg_bytes(canonical).replace(
            b"currentColor", resolved_color.to_hex().encode("ascii")
        )
        renderer = QSvgRenderer(QByteArray(svg))
        pixmap = QPixmap(pixel_size, pixel_size)
        pixmap.fill(Qt.GlobalColor.transparent)
        painter = QPainter(pixmap)
        painter.setRenderHint(QPainter.RenderHint.Antialiasing, True)
        renderer.render(painter)
        painter.end()
        _PIXMAP_CACHE[key] = pixmap
        return pixmap

    @classmethod
    def paint(cls, painter, rect, name: str, color) -> None:
        """在 ``rect``（QRectF）内居中绘制图标。"""
        from PySide6.QtCore import QRectF, Qt
        from PySide6.QtGui import QPainter

        pixel_size = max(1, int(round(min(rect.width(), rect.height()))))
        pixmap = cls.render_pixmap(name, color, pixel_size)
        target = QRectF(0, 0, pixmap.width(), pixmap.height())
        target.moveCenter(rect.center())
        painter.setRenderHint(QPainter.RenderHint.SmoothPixmapTransform, True)
        painter.drawPixmap(target, pixmap, QRectF(pixmap.rect()))
