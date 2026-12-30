"""控件通用绘制 / 类型色辅助。"""

from __future__ import annotations

from ..color import ElColor

_TYPE_NAMES = {
    "default": "Default",
    "primary": "Primary",
    "success": "Success",
    "warning": "Warning",
    "danger": "Danger",
    "error": "Error",
    "info": "Info",
}

_SEMANTIC_TOKENS = {
    "Primary": "Primary",
    "Success": "Success",
    "Warning": "Warning",
    "Danger": "Danger",
    "Error": "Danger",
    "Info": "Info",
}


def normalize_type_name(value) -> str:
    """把类型字符串 / 枚举归一化为规范首字母大写名（Default / Primary / Success / Warning / Danger / Error / Info）。"""
    if value is None:
        return "Default"
    raw = value.value if hasattr(value, "value") else str(value)
    key = str(raw).strip().lower()
    if key not in _TYPE_NAMES:
        raise ValueError(f"未知类型: {value}")
    return _TYPE_NAMES[key]


def type_token(widget, value) -> str | None:
    """语义类型 → 颜色令牌前缀；Default 返回 None。"""
    name = normalize_type_name(value)
    return _SEMANTIC_TOKENS.get(name)


def semantic_color(widget, value) -> ElColor | None:
    """语义类型 → 对应主色（Default 返回 None）。"""
    token = type_token(widget, value)
    return widget.color(token) if token else None


def solid_colors(widget, type_value: str, *, plain: bool = False, hover: bool = False, pressed: bool = False):
    """返回 (bg, border, fg) 三元组，对齐 WPF ElButton 的实心 / 朴素状态矩阵。"""
    token = type_token(widget, type_value)
    if token is None:
        if hover:
            return (
                widget.color("PrimaryLight9"),
                widget.color("PrimaryLight7"),
                widget.color("Primary"),
            )
        if pressed:
            return (
                widget.color("PrimaryLight9"),
                widget.color("PrimaryDark2"),
                widget.color("PrimaryDark2"),
            )
        return widget.color("BgBase"), widget.color("Border"), widget.color("TextRegular")

    if plain:
        if pressed:
            return widget.color(f"{token}Dark2"), widget.color(f"{token}Dark2"), widget.color("White")
        if hover:
            return widget.color(token), widget.color(token), widget.color("White")
        return (
            widget.color(f"{token}Light9"),
            widget.color(f"{token}Light5"),
            widget.color(token),
        )

    if pressed:
        return widget.color(f"{token}Dark2"), widget.color(f"{token}Dark2"), widget.color("White")
    if hover:
        return widget.color(f"{token}Light3"), widget.color(f"{token}Light3"), widget.color("White")
    return widget.color(token), widget.color(token), widget.color("White")


def tag_colors(widget, type_value: str, effect_value: str):
    """返回标签 (bg, border, fg) 三元组（Light / Dark / Plain）。"""
    token = type_token(widget, type_value) or "Primary"
    effect = str(effect_value.value if hasattr(effect_value, "value") else effect_value).lower()
    if effect == "dark":
        return widget.color(token), widget.color(token), widget.color("White")
    if effect == "plain":
        return (
            widget.color("BgBase"),
            widget.color(f"{token}Light5"),
            widget.color(token),
        )
    return (
        widget.color(f"{token}Light9"),
        widget.color(f"{token}Light8"),
        widget.color(token),
    )
