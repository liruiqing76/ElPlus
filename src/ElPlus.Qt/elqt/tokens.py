"""设计令牌数据与解析（第一级 Primitive + 第三级 Component）。

数据由 ``tools/elqt_export.py`` 从 ElPlus 的 ``Primitives.xaml`` 与
``ElComponentTokens.cs`` 导出到 ``data/tokens.json``，保证 ElQT 与 .NET 实现
共享同一套令牌默认值。
"""

from __future__ import annotations

import json
from pathlib import Path

from .color import ElColor

_DATA_DIR = Path(__file__).resolve().parent / "data"

FONT_WEIGHT_NAMES = {
    "light": 300,
    "normal": 400,
    "regular": 400,
    "medium": 500,
    "semibold": 600,
    "semi-bold": 600,
    "bold": 700,
}


class ElTokenError(ValueError):
    """令牌未知、类型不符或别名环。"""


class TokenRef:
    """组件令牌默认值里的别名引用（对应 ``ElTokenRef.To(...)``）。"""

    __slots__ = ("name",)

    def __init__(self, name: str) -> None:
        self.name = name

    def __repr__(self) -> str:
        return f"TokenRef({self.name!r})"

    def __eq__(self, other: object) -> bool:
        return isinstance(other, TokenRef) and other.name == self.name


def _load_tokens_doc() -> dict:
    with open(_DATA_DIR / "tokens.json", encoding="utf-8") as handle:
        return json.load(handle)


_TOKENS_DOC = _load_tokens_doc()


class ElTokenKeys:
    """令牌键名常量，与 ElPlus.Core 的 ``ElTokenKeys`` 一一对应。"""

    pass


for _cname, _ckey in _TOKENS_DOC.get("token_keys", {}).items():
    setattr(ElTokenKeys, _cname, _ckey)


def _normalize(kind: str, value, key: str = ""):
    """按令牌类型归一化取值。"""
    if kind == "number" or kind == "radius":
        if isinstance(value, bool) or not isinstance(value, (int, float)):
            raise ElTokenError(f"令牌 {key} 需要数值，收到: {type(value).__name__}")
        return float(value)
    if kind == "fontweight":
        if isinstance(value, str):
            lowered = value.strip().lower()
            if lowered in FONT_WEIGHT_NAMES:
                return FONT_WEIGHT_NAMES[lowered]
            raise ElTokenError(f"令牌 {key} 收到未知字重: {value}")
        if isinstance(value, bool) or not isinstance(value, (int, float)):
            raise ElTokenError(f"令牌 {key} 需要字重值，收到: {type(value).__name__}")
        return int(value)
    if kind == "thickness":
        return _normalize_thickness(value, key)
    if kind == "font":
        if not isinstance(value, str):
            raise ElTokenError(f"令牌 {key} 需要字体族字符串，收到: {type(value).__name__}")
        return value
    if kind == "shadow":
        if isinstance(value, str):
            value = get_shadow(value)
        if not isinstance(value, dict):
            raise ElTokenError(f"令牌 {key} 需要阴影规格字典，收到: {type(value).__name__}")
        return dict(value)
    raise ElTokenError(f"未知令牌类型: {kind}")


def _normalize_thickness(value, key: str = "") -> tuple[float, float, float, float]:
    if isinstance(value, (int, float)) and not isinstance(value, bool):
        number = float(value)
        return (number, number, number, number)
    if isinstance(value, (tuple, list)):
        parts = []
        for item in value:
            if isinstance(item, bool) or not isinstance(item, (int, float)):
                raise ElTokenError(f"令牌 {key} 的四边值必须为数值")
            parts.append(float(item))
        if len(parts) == 1:
            return (parts[0], parts[0], parts[0], parts[0])
        if len(parts) == 2:
            return (parts[0], parts[1], parts[0], parts[1])
        if len(parts) == 4:
            return (parts[0], parts[1], parts[2], parts[3])
    raise ElTokenError(f"令牌 {key} 需要四边值（1 / 2 / 4 个数值）")


# ── 加载令牌默认值（必须在归一化函数定义之后） ──────────────────────────────
#: 第一级令牌（与主题无关的设计尺子）
PRIMITIVES: dict[str, object] = {}
for _key, _rule in _TOKENS_DOC["primitives"].items():
    PRIMITIVES[_key] = _normalize(_rule["type"], _rule["value"], _key)

#: 第三级组件令牌默认值（可能是 TokenRef 别名）
COMPONENT_DEFAULTS: dict[str, object] = {}
for _key, _rule in _TOKENS_DOC["components"].items():
    if "ref" in _rule:
        COMPONENT_DEFAULTS[_key] = TokenRef(_rule["ref"])
    else:
        COMPONENT_DEFAULTS[_key] = _normalize(_rule["type"], _rule["value"], _key)

#: 阴影令牌（Primitives.xaml 的 DropShadowEffect，作为可被组件令牌引用的独立令牌）
SHADOWS: dict[str, dict] = {}
for _key, _rule in _TOKENS_DOC.get("shadows", {}).items():
    _color_raw = str(_rule.get("color", "Black"))
    if _color_raw.lower() == "black":
        _shadow_color = ElColor(255, 0, 0, 0)
    elif _color_raw.lower() == "white":
        _shadow_color = ElColor(255, 255, 255, 255)
    else:
        _shadow_color = ElColor.from_hex(_color_raw)
    SHADOWS[_key] = {
        "blur": float(_rule.get("blur", 0)),
        "depth": float(_rule.get("depth", 0)),
        "direction": float(_rule.get("direction", 270)),
        "opacity": float(_rule.get("opacity", 0.12)),
        "color": _shadow_color,
    }

#: 全部令牌默认值 = Primitive + Component + Shadow
DEFAULTS: dict[str, object] = {**PRIMITIVES, **COMPONENT_DEFAULTS, **SHADOWS}


def _raw_kinds() -> dict[str, str]:
    """从导出数据的 ``type`` 字段读取每个令牌的声明类型（别名沿链解析）。"""
    raw: dict[str, str | None] = {}
    for key, rule in _TOKENS_DOC["primitives"].items():
        raw[key] = rule["type"]
    for key, rule in _TOKENS_DOC["components"].items():
        raw[key] = None if "ref" in rule else rule["type"]
    for key in _TOKENS_DOC.get("shadows", {}):
        raw[key] = "shadow"
    resolved: dict[str, str] = {}

    def walk(key: str, visiting: list[str]) -> str:
        if key in resolved:
            return resolved[key]
        if key in visiting:
            raise ElTokenError(f"令牌别名环: {' -> '.join(visiting + [key])}")
        kind = raw.get(key)
        if kind is None:
            target = COMPONENT_DEFAULTS[key].name  # type: ignore[union-attr]
            if target not in raw:
                raise ElTokenError(f"令牌 {key} 的别名目标不存在: {target}")
            kind = walk(target, visiting + [key])
        resolved[key] = kind
        return kind

    for key in raw:
        walk(key, [])
    return resolved


# 预计算每个令牌的声明类型（number / radius / thickness / fontweight / font）
TOKEN_KINDS: dict[str, str] = _raw_kinds()


def normalize_token_value(key: str, value):
    """把外部传入的令牌值归一化为内部表示（并校验类型）。

    ``CornerRadius`` 令牌在 Python 里同样用浮点表示；数值令牌需提供 int / float；
    四边令牌支持数值、2 元组或 4 元组。
    """
    if key not in DEFAULTS:
        raise ElTokenError(f"未知令牌: {key}。可覆盖的令牌见 Primitives 与 ElComponentTokens。")
    if isinstance(value, TokenRef):
        target = value.name
        if target not in DEFAULTS:
            raise ElTokenError(f"令牌 {key} 的别名目标不存在: {target}")
        if TOKEN_KINDS[target] != TOKEN_KINDS[key]:
            raise ElTokenError(f"令牌 {key} 的别名类型不匹配: {target}")
        return value
    kind = TOKEN_KINDS[key]
    if kind == "radius":
        # 兼容 WPF CornerRadius(4) / 4
        return _normalize("radius", value, key)
    return _normalize(kind, value, key)


def resolve_tokens(overrides: dict[str, object] | None = None) -> dict[str, object]:
    """解析全部令牌（展开别名），应用主题覆盖并做类型校验。

    任何未知令牌 / 类型不符 / 别名环都会抛 :class:`ElTokenError`，且不修改全局状态。
    """
    source: dict[str, object] = dict(DEFAULTS)
    overrides = overrides or {}
    for key, value in overrides.items():
        normalized = normalize_token_value(key, value)
        # 别名覆盖也要求目标最终类型一致
        source[key] = normalized

    resolved: dict[str, object] = {}

    def resolve(key: str, stack: list[str]) -> object:
        if key in resolved:
            return resolved[key]
        if key in stack:
            cycle = " -> ".join(stack + [key])
            raise ElTokenError(f"令牌别名环: {cycle}")
        value = source[key]
        if isinstance(value, TokenRef):
            if value.name not in source:
                raise ElTokenError(f"未知令牌别名: {key} -> {value.name}")
            if TOKEN_KINDS[value.name] != TOKEN_KINDS[key]:
                raise ElTokenError(
                    f"令牌 {key} 别名类型不匹配: 期望 {TOKEN_KINDS[key]}，实际 {TOKEN_KINDS[value.name]}"
                )
            result = resolve(value.name, stack + [key])
        else:
            result = value
        resolved[key] = result
        return result

    for key in source:
        resolve(key, [])
    return resolved


def get_shadow(name: str) -> dict[str, object]:
    """取阴影令牌规格（``ElShadowLighter`` / ``Light`` / ``Base`` / ``Dark``）。"""
    spec = SHADOWS.get(name)
    if spec is None:
        raise KeyError(f"未知阴影令牌: {name}")
    return dict(spec)


# 导出主题原始数据（供 theme.py 构造内置主题）
BUILTIN_THEME_DATA: list[dict] = _TOKENS_DOC["themes"]
