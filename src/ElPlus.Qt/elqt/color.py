"""ARGB 颜色值（与 ElPlus.Core 的 ElColor 语义一致）。"""

from __future__ import annotations

import math


def _clamp01(value: float) -> float:
    return 0.0 if value < 0.0 else 1.0 if value > 1.0 else value


def _round_half_away(value: float) -> int:
    """与 .NET Math.Round(..., MidpointRounding.AwayFromZero) 一致的四舍五入。"""
    return int(math.floor(value + 0.5)) if value >= 0 else -int(math.floor(-value + 0.5))


class ElColor:
    """与 UI 框架无关的 ARGB 颜色值，供调色板推导与 Qt 渲染层转换。"""

    __slots__ = ("a", "r", "g", "b")

    def __init__(self, a: int, r: int, g: int, b: int) -> None:
        self.a = max(0, min(255, int(a)))
        self.r = max(0, min(255, int(r)))
        self.g = max(0, min(255, int(g)))
        self.b = max(0, min(255, int(b)))

    # -- 构造 / 解析 -------------------------------------------------------
    @classmethod
    def from_hex(cls, value: str) -> "ElColor":
        """解析 ``#RRGGBB`` 或 ``#AARRGGBB``（允许省略前导 #）。"""
        if not isinstance(value, str) or not value.strip():
            raise ValueError("颜色字符串不能为空。")
        raw = value.strip().lstrip("#")
        if len(raw) == 6:
            raw = "FF" + raw
        if len(raw) != 8:
            raise ValueError(f"无法解析颜色: {value}")
        try:
            number = int(raw, 16)
        except ValueError as exc:
            raise ValueError(f"无法解析颜色: {value}") from exc
        return cls(
            (number >> 24) & 0xFF,
            (number >> 16) & 0xFF,
            (number >> 8) & 0xFF,
            number & 0xFF,
        )

    @classmethod
    def coerce(cls, value: "ElColor | str") -> "ElColor":
        """接受 ElColor 或十六进制字符串。"""
        if isinstance(value, ElColor):
            return value
        if isinstance(value, str):
            return cls.from_hex(value)
        raise TypeError(f"需要 ElColor 或颜色字符串，收到: {type(value).__name__}")

    # -- 转换 -------------------------------------------------------------
    def to_hex(self, include_alpha: bool = False) -> str:
        """输出 ``#RRGGBB``；``include_alpha=True`` 时输出 ``#AARRGGBB``。"""
        if include_alpha:
            return f"#{self.a:02X}{self.r:02X}{self.g:02X}{self.b:02X}"
        return f"#{self.r:02X}{self.g:02X}{self.b:02X}"

    def to_argb(self) -> int:
        return (self.a << 24) | (self.r << 16) | (self.g << 8) | self.b

    def with_alpha(self, alpha: int) -> "ElColor":
        return ElColor(alpha, self.r, self.g, self.b)

    def to_qcolor(self):
        """转为 QtGui.QColor（延迟导入，便于纯数据测试）。"""
        from PySide6.QtGui import QColor

        return QColor(self.r, self.g, self.b, self.a)

    # -- 混色 -------------------------------------------------------------
    @staticmethod
    def mix(first: "ElColor", second: "ElColor", weight_of_first: float) -> "ElColor":
        """Sass ``mix`` 语义线性混色，``weight_of_first`` 为第一个颜色的占比（0~1）。"""
        weight = _clamp01(float(weight_of_first))
        blend = lambda ca, cb: _round_half_away(ca * weight + cb * (1.0 - weight))
        return ElColor(
            255,
            blend(first.r, second.r),
            blend(first.g, second.g),
            blend(first.b, second.b),
        )

    # -- 协议 -------------------------------------------------------------
    def __eq__(self, other: object) -> bool:
        return isinstance(other, ElColor) and (
            self.a == other.a
            and self.r == other.r
            and self.g == other.g
            and self.b == other.b
        )

    def __hash__(self) -> int:
        return hash((self.a, self.r, self.g, self.b))

    def __repr__(self) -> str:
        return f"ElColor({self.to_hex(include_alpha=True)})"

    def __str__(self) -> str:
        return self.to_hex()
