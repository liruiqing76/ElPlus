"""主题定义、内置主题注册表与全局主题引擎。

对应 WPF 侧的 ``ElThemeDefinition`` / ``ElThemes`` / ``ElTheme`` / ``ElThemeEngine``。
主题是可序列化的数据（ThemeSpec），控件只读取解析后的令牌，不写死任何颜色或尺寸。
"""

from __future__ import annotations

import json
import os
from enum import Enum
from pathlib import Path
from typing import Any, Callable, Iterable

from .color import ElColor
from ._signal import ElSignal
from .palette import ElTokenPalette
from .tokens import (
    BUILTIN_THEME_DATA,
    ElTokenError,
    TOKEN_KINDS,
    TokenRef,
    get_shadow,
    normalize_token_value,
    resolve_tokens,
)


class ElThemeMode(str, Enum):
    """主题模式（对应 Element Plus 的浅色 / html.dark）。"""

    LIGHT = "Light"
    DARK = "Dark"


def _normalize_mode(mode: "ElThemeMode | str") -> str:
    if isinstance(mode, ElThemeMode):
        return mode.value
    text = str(mode)
    lowered = text.strip().lower()
    if lowered == "light":
        return "Light"
    if lowered == "dark":
        return "Dark"
    raise ValueError(f"未知主题模式: {mode}")


class ElThemeError(ValueError):
    """主题定义非法（未知令牌、类型不符、别名环等）。"""


class ThemeSpec:
    """一套主题的不可变数据描述。

    组成：
    1. 模式（Light / Dark）与 5 个语义种子色（primary / success / warning / danger / info）；
    2. 颜色令牌覆盖（可按模式区分）；
    3. 标量 / 组件令牌覆盖；
    4. 可选字体族覆盖。

    所有 ``with_*`` 方法返回新实例，原实例不变，因此可以安全地做
    「基础主题 + 差异化覆盖」的派生。
    """

    __slots__ = (
        "name",
        "description",
        "mode",
        "primary",
        "success",
        "warning",
        "danger",
        "info",
        "font_family",
        "token_overrides",
        "color_overrides",
        "mode_color_overrides",
    )

    def __init__(
        self,
        name: str,
        mode: str = "Light",
        primary: ElColor | None = None,
        *,
        description: str = "",
        success: ElColor | None = None,
        warning: ElColor | None = None,
        danger: ElColor | None = None,
        info: ElColor | None = None,
        font_family: str | None = None,
        token_overrides: dict[str, Any] | None = None,
        color_overrides: dict[str, ElColor] | None = None,
        mode_color_overrides: dict[str, dict[str, ElColor]] | None = None,
    ) -> None:
        self.name = name
        self.description = description
        self.mode = _normalize_mode(mode)
        self.primary = primary
        self.success = success
        self.warning = warning
        self.danger = danger
        self.info = info
        self.font_family = font_family
        self.token_overrides = dict(token_overrides or {})
        self.color_overrides = dict(color_overrides or {})
        self.mode_color_overrides = {
            _normalize_mode(k): dict(v) for k, v in (mode_color_overrides or {}).items()
        }

    # -- 构造 -------------------------------------------------------------
    @classmethod
    def create(
        cls,
        name: str,
        mode: "ElThemeMode | str" = "Light",
        primary: "ElColor | str | None" = None,
    ) -> "ThemeSpec":
        """创建主题规格（默认种子色与 Element Plus 一致）。"""
        if not isinstance(name, str) or not name.strip():
            raise ValueError("主题名称不能为空。")
        return cls(
            name.strip(),
            mode,
            ElColor.coerce(primary) if primary is not None else None,
        )

    @property
    def has_default_semantic_seeds(self) -> bool:
        return (
            self.success is None
            and self.warning is None
            and self.danger is None
            and self.info is None
        )

    @property
    def primary_color(self) -> ElColor:
        """主色（未设置时回落 Element Plus 默认 #409EFF）。"""
        return self.primary or ElColor.from_hex("#409EFF")

    # -- 派生 -------------------------------------------------------------
    def _clone(self, **changes) -> "ThemeSpec":
        base = {
            "name": self.name,
            "description": self.description,
            "mode": self.mode,
            "primary": self.primary,
            "success": self.success,
            "warning": self.warning,
            "danger": self.danger,
            "info": self.info,
            "font_family": self.font_family,
            "token_overrides": dict(self.token_overrides),
            "color_overrides": dict(self.color_overrides),
            "mode_color_overrides": {
                k: dict(v) for k, v in self.mode_color_overrides.items()
            },
        }
        base.update(changes)
        return ThemeSpec(**base)

    def with_description(self, description: str) -> "ThemeSpec":
        return self._clone(description=description or "")

    def with_mode(self, mode: "ElThemeMode | str") -> "ThemeSpec":
        normalized = _normalize_mode(mode)
        return self if normalized == self.mode else self._clone(mode=normalized)

    def with_primary(self, color: "ElColor | str") -> "ThemeSpec":
        return self._clone(primary=ElColor.coerce(color))

    def with_semantic_colors(
        self,
        success: "ElColor | str | None" = None,
        warning: "ElColor | str | None" = None,
        danger: "ElColor | str | None" = None,
        info: "ElColor | str | None" = None,
    ) -> "ThemeSpec":
        return self._clone(
            success=ElColor.coerce(success) if success is not None else None,
            warning=ElColor.coerce(warning) if warning is not None else None,
            danger=ElColor.coerce(danger) if danger is not None else None,
            info=ElColor.coerce(info) if info is not None else None,
        )

    def with_color(
        self,
        token: str,
        color: "ElColor | str",
        only_for_mode: "ElThemeMode | str | None" = None,
    ) -> "ThemeSpec":
        """覆盖一个调色板颜色令牌（未知令牌在解析主题时报错）。"""
        if not isinstance(token, str) or not token.strip():
            raise ValueError("颜色令牌名不能为空。")
        value = ElColor.coerce(color)
        copy = self._clone()
        if only_for_mode is not None:
            mode = _normalize_mode(only_for_mode)
            copy.mode_color_overrides.setdefault(mode, {})[token] = value
        else:
            copy.color_overrides[token] = value
        return copy

    def with_token(self, key: str, value: Any) -> "ThemeSpec":
        """覆盖一个标量 / 组件令牌（未知令牌或类型不符在解析主题时报错）。"""
        copy = self._clone()
        copy.token_overrides[key] = value
        return copy

    def with_padding(
        self,
        key: str,
        left: float,
        top: float | None = None,
        right: float | None = None,
        bottom: float | None = None,
    ) -> "ThemeSpec":
        """覆盖一个四边令牌；支持 ``(all)`` / ``(horizontal, vertical)`` / ``(left, top, right, bottom)``。"""
        if top is None:
            value = (float(left), float(left), float(left), float(left))
        elif right is None:
            value = (float(left), float(top), float(left), float(top))
        elif bottom is None:
            value = (float(left), float(top), float(right), float(top))
        else:
            value = (float(left), float(top), float(right), float(bottom))
        return self.with_token(key, value)

    def with_font_family(self, font_family: str) -> "ThemeSpec":
        return self._clone(font_family=font_family)

    def without_token(self, key: str) -> "ThemeSpec":
        if key not in self.token_overrides:
            return self
        copy = self._clone()
        del copy.token_overrides[key]
        return copy

    def derive(
        self,
        *,
        mode: "ElThemeMode | str | None" = None,
        primary: "ElColor | str | None" = None,
    ) -> "ThemeSpec":
        """复制主题规格，可同时替换模式或主色（对应 ``ElThemeSpec.Clone``）。"""
        copy = self._clone()
        if mode is not None:
            copy.mode = _normalize_mode(mode)
        if primary is not None:
            copy.primary = ElColor.coerce(primary)
        return copy

    # -- 序列化 -----------------------------------------------------------
    def to_dict(self) -> dict:
        """转为可 JSON 序列化的字典。"""
        return {
            "name": self.name,
            "description": self.description,
            "mode": self.mode,
            "primary": self.primary.to_hex(include_alpha=True) if self.primary else None,
            "success": self.success.to_hex(include_alpha=True) if self.success else None,
            "warning": self.warning.to_hex(include_alpha=True) if self.warning else None,
            "danger": self.danger.to_hex(include_alpha=True) if self.danger else None,
            "info": self.info.to_hex(include_alpha=True) if self.info else None,
            "fontFamily": self.font_family,
            "tokenOverrides": _encode_token_overrides(self.token_overrides),
            "colorOverrides": {
                k: v.to_hex(include_alpha=True) for k, v in self.color_overrides.items()
            },
            "modeColorOverrides": {
                mode: {k: v.to_hex(include_alpha=True) for k, v in colors.items()}
                for mode, colors in self.mode_color_overrides.items()
            },
        }

    @classmethod
    def from_dict(cls, data: dict) -> "ThemeSpec":
        """从 ``to_dict`` 结果还原主题规格。"""
        if not isinstance(data, dict) or not data.get("name"):
            raise ValueError("主题 JSON 缺少 name 字段。")
        spec = cls.create(
            str(data["name"]),
            data.get("mode", "Light"),
            data.get("primary"),
        )
        spec = spec.with_description(str(data.get("description", "")))
        spec = spec.with_semantic_colors(
            data.get("success"), data.get("warning"), data.get("danger"), data.get("info")
        )
        if data.get("fontFamily"):
            spec = spec.with_font_family(str(data["fontFamily"]))
        for key, value in (data.get("tokenOverrides") or {}).items():
            spec = spec.with_token(key, _decode_token_override(key, value))
        for token, color in (data.get("colorOverrides") or {}).items():
            spec = spec.with_color(token, color)
        for mode, colors in (data.get("modeColorOverrides") or {}).items():
            for token, color in colors.items():
                spec = spec.with_color(token, color, mode)
        return spec

    def __repr__(self) -> str:
        return f"ThemeSpec({self.name!r}, {self.mode!r}, primary={self.primary_color})"


def _encode_token_overrides(overrides: dict[str, Any]) -> dict[str, Any]:
    encoded: dict[str, Any] = {}
    for key, value in overrides.items():
        if isinstance(value, TokenRef):
            encoded[key] = {"$ref": value.name}
        elif isinstance(value, tuple):
            encoded[key] = list(value)
        elif isinstance(value, ElColor):
            encoded[key] = value.to_hex(include_alpha=True)
        else:
            encoded[key] = value
    return encoded


def _decode_token_override(key: str, value: Any) -> Any:
    if isinstance(value, dict) and "$ref" in value:
        return TokenRef(str(value["$ref"]))
    if isinstance(value, list):
        return tuple(value)
    return value


def _spec_from_export(data: dict) -> ThemeSpec:
    spec = ThemeSpec.create(data["name"], data["mode"], data.get("primary"))
    spec = spec.with_description(data.get("description", ""))
    if data.get("font_family"):
        spec = spec.with_font_family(data["font_family"])
    if data.get("success") or data.get("warning") or data.get("danger") or data.get("info"):
        spec = spec.with_semantic_colors(
            data.get("success"), data.get("warning"), data.get("danger"), data.get("info")
        )
    for key, value in data.get("tokens", {}).items():
        spec = spec.with_token(key, value)
    for key, value in data.get("paddings", {}).items():
        spec = spec.with_token(key, tuple(value))
    for token, color in data.get("colors", {}).items():
        spec = spec.with_color(token, color)
    for mode, colors in data.get("mode_colors", {}).items():
        for token, color in colors.items():
            spec = spec.with_color(token, color, mode)
    return spec


class ElBuiltInThemes:
    """内置主题注册表（与 ElPlus.Core ``ElBuiltInThemes`` 一致：13 套内置主题）。"""

    _registry: list[ThemeSpec] = []
    _by_name: dict[str, ThemeSpec] = {}

    @classmethod
    def _init(cls) -> None:
        if cls._registry:
            return
        for data in BUILTIN_THEME_DATA:
            spec = _spec_from_export(data)
            cls._registry.append(spec)
            cls._by_name[spec.name.lower()] = spec

    @classmethod
    def find(cls, name: str) -> ThemeSpec:
        cls._init()
        if isinstance(name, ThemeSpec):
            return name
        found = cls._by_name.get(str(name).strip().lower())
        if found is None:
            raise KeyError(f"未找到名为 '{name}' 的主题。")
        return found

    @classmethod
    def try_find(cls, name: str) -> ThemeSpec | None:
        cls._init()
        return cls._by_name.get(str(name).strip().lower())

    @classmethod
    def register(cls, theme: ThemeSpec) -> None:
        """注册或按同名替换自定义主题。"""
        cls._init()
        if not isinstance(theme, ThemeSpec):
            raise TypeError("register 需要 ThemeSpec 实例。")
        key = theme.name.strip().lower()
        existing = cls._by_name.get(key)
        if existing is not None:
            idx = cls._registry.index(existing)
            cls._registry[idx] = theme
        else:
            cls._registry.append(theme)
        cls._by_name[key] = theme

    @classmethod
    def all(cls) -> list[ThemeSpec]:
        cls._init()
        return list(cls._registry)


# 初始化内置主题并把每个主题挂成类属性（ElBuiltInThemes.Light / .Dark / ...）
ElBuiltInThemes._init()
for _spec in ElBuiltInThemes.all():
    setattr(ElBuiltInThemes, _spec.name, _spec)

# 常用别名
ElThemes = ElBuiltInThemes
LIGHT = ElBuiltInThemes.Light
DARK = ElBuiltInThemes.Dark


class ElResolvedTheme:
    """主题解析结果：调色板 + 已展开别名的全部标量 / 组件令牌。"""

    __slots__ = ("palette", "tokens", "spec")

    def __init__(self, palette: ElTokenPalette, tokens: dict[str, object], spec: ThemeSpec):
        self.palette = palette
        self.tokens = tokens
        self.spec = spec

    def token(self, key: str) -> Any:
        if key not in self.tokens:
            raise KeyError(f"未知令牌: {key}")
        return self.tokens[key]

    def color(self, name: str) -> ElColor:
        return self.palette[name]


def resolve_theme(theme: ThemeSpec) -> ElResolvedTheme:
    """解析主题规格；任何非法覆盖都会在这里抛异常，不留下半应用状态。"""
    if not isinstance(theme, ThemeSpec):
        raise TypeError("resolve_theme 需要 ThemeSpec。")
    palette = ElTokenPalette.from_theme(theme)
    overrides: dict[str, Any] = dict(theme.token_overrides)
    if theme.font_family:
        overrides["ElFontFamily"] = theme.font_family
    try:
        tokens = resolve_tokens(overrides)
    except ElTokenError as exc:
        raise ElThemeError(str(exc)) from exc
    return ElResolvedTheme(palette, tokens, theme)


class ElTheme:
    """全局主题入口（对应 WPF ``ElTheme``）。

    用法::

        ElTheme.apply()                      # 装载默认浅色主题
        ElTheme.apply_theme("Dark")          # 切换内置 / 自定义主题
        ElTheme.set_mode(ElThemeMode.DARK)   # 只切浅色 / 深色
        ElTheme.set_primary_color("#722ED1") # 只换主色
        ElTheme.set_token(ElTokenKeys.CornerRadiusBase, 8)
    """

    _current: ThemeSpec = ElBuiltInThemes.Light
    _resolved: ElResolvedTheme = resolve_theme(ElBuiltInThemes.Light)
    _applied: bool = False
    changed: ElSignal = ElSignal()

    # -- 查询 -------------------------------------------------------------
    @classmethod
    def is_applied(cls) -> bool:
        return cls._applied

    @classmethod
    def current_theme(cls) -> ThemeSpec:
        return cls._current

    @classmethod
    def mode(cls) -> ElThemeMode:
        return ElThemeMode(cls._resolved.spec.mode)

    @classmethod
    def primary_color(cls) -> ElColor:
        return cls._current.primary_color

    @classmethod
    def palette(cls) -> ElTokenPalette:
        return cls._resolved.palette

    @classmethod
    def tokens(cls) -> dict[str, object]:
        return dict(cls._resolved.tokens)

    @classmethod
    def token(cls, key: str) -> Any:
        return cls._resolved.token(key)

    @classmethod
    def color(cls, name: str) -> ElColor:
        return cls._resolved.color(name)

    @classmethod
    def shadow(cls, name: str = "ElShadowBase") -> dict[str, object]:
        return get_shadow(name)

    # -- 应用主题 ---------------------------------------------------------
    @classmethod
    def apply(
        cls,
        theme: "ThemeSpec | str | None" = None,
        *,
        mode: "ElThemeMode | str | None" = None,
        primary: "ElColor | str | None" = None,
    ) -> None:
        """应用主题。

        不传 ``theme`` 时从默认主题族（Light）开始，按需附上 ``mode`` / ``primary``；
        传名称时查找已注册主题；传 ``ThemeSpec`` 时直接应用该定义。
        """
        if theme is None:
            spec = ElBuiltInThemes.Light
            if mode is not None:
                spec = spec.with_mode(mode)
            if primary is not None:
                spec = spec.with_primary(primary)
        elif isinstance(theme, ThemeSpec):
            spec = theme
            if mode is not None:
                spec = spec.with_mode(mode)
            if primary is not None:
                spec = spec.with_primary(primary)
        else:
            spec = ElBuiltInThemes.find(str(theme))
        cls._apply_spec(spec)

    @classmethod
    def apply_theme(cls, theme: "ThemeSpec | str") -> None:
        """应用一套完整主题（内置名称或自定义 ThemeSpec）。"""
        cls._apply_spec(ElBuiltInThemes.find(theme) if isinstance(theme, str) else theme)

    @classmethod
    def set_mode(cls, mode: "ElThemeMode | str") -> None:
        """切换浅色 / 深色，保留当前主题的其它覆盖。"""
        next_spec = cls._current.with_mode(mode)
        if next_spec is cls._current:
            return
        cls._apply_spec(next_spec)

    @classmethod
    def set_primary_color(cls, color: "ElColor | str") -> None:
        """设置主色并重新推导 primary-light-3/5/7/8/9 与 primary-dark-2。"""
        next_spec = cls._current.with_primary(color)
        if next_spec.primary == cls._current.primary:
            return
        cls._apply_spec(next_spec)

    @classmethod
    def set_token(cls, key: str, value: Any) -> None:
        """运行时覆盖单个令牌（标量或组件级）；未知令牌或类型不符抛异常且不改状态。"""
        next_spec = cls._current.with_token(key, value)
        cls._apply_spec(next_spec)

    @classmethod
    def clear_token(cls, key: str) -> None:
        """清除某个令牌的运行时覆盖，回落到默认值 / 别名。"""
        next_spec = cls._current.without_token(key)
        if next_spec is cls._current:
            return
        cls._apply_spec(next_spec)

    @classmethod
    def toggle(cls) -> ElThemeMode:
        """在浅色与深色之间切换，返回切换后的模式。"""
        next_mode = ElThemeMode.DARK if cls.mode() == ElThemeMode.LIGHT else ElThemeMode.LIGHT
        cls.set_mode(next_mode)
        return next_mode

    @classmethod
    def _apply_spec(cls, spec: ThemeSpec) -> None:
        # 先解析（可能抛异常），成功后再整体替换状态，保证失败是原子的
        resolved = resolve_theme(spec)
        cls._current = spec
        cls._resolved = resolved
        cls._applied = True
        cls.changed.emit()

    # -- 序列化便捷入口 ---------------------------------------------------
    @classmethod
    def serialize(cls, theme: ThemeSpec | None = None) -> dict:
        """把主题序列化为可 JSON 的字典（默认序列化当前主题）。"""
        return (theme or cls._current).to_dict()

    @classmethod
    def deserialize(cls, data: dict) -> ThemeSpec:
        """从字典还原主题规格（不自动应用）。"""
        return ThemeSpec.from_dict(data)

    @classmethod
    def save_theme(cls, path: "str | os.PathLike[str]", theme: ThemeSpec | None = None) -> None:
        Path(path).write_text(
            json.dumps(cls.serialize(theme), ensure_ascii=False, indent=2), encoding="utf-8"
        )

    @classmethod
    def load_theme(cls, path: "str | os.PathLike[str]") -> ThemeSpec:
        data = json.loads(Path(path).read_text(encoding="utf-8"))
        return ThemeSpec.from_dict(data)
