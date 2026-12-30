"""全局配置、尺寸档位与继承式作用域（对应 ElSize / ElSizeScope / ElConfig / ElConfigScope）。"""

from __future__ import annotations

from enum import Enum


class ElSize(str, Enum):
    """控件尺寸档位，对应 Element Plus 的 ``size="large | default | small"``。"""

    LARGE = "Large"
    DEFAULT = "Default"
    SMALL = "Small"


def normalize_size(value: "ElSize | str | None") -> ElSize:
    """把 ElSize / 字符串归一化为 :class:`ElSize`。"""
    if value is None:
        raise ValueError("size 不能为空。")
    if isinstance(value, ElSize):
        return value
    text = str(value).strip().lower()
    mapping = {"large": ElSize.LARGE, "default": ElSize.DEFAULT, "small": ElSize.SMALL}
    if text not in mapping:
        raise ValueError(f"未知尺寸档位: {value}")
    return mapping[text]


class ElConfig:
    """全局配置（对应 ``ElConfig``）。"""

    #: 全局默认尺寸档位
    default_size: ElSize = ElSize.DEFAULT
    #: 全局默认语言标识
    default_locale: str = "zh-CN"

    @classmethod
    def reset(cls) -> None:
        """恢复默认配置（测试用）。"""
        cls.default_size = ElSize.DEFAULT
        cls.default_locale = "zh-CN"


class ElSizeScope:
    """在任意控件（及其后代）上挂尺寸作用域（对应 WPF ``ElSizeScope.AddOwner``）。"""

    @staticmethod
    def set_size(widget, size: "ElSize | str | None") -> None:
        if size is None:
            if hasattr(widget, "_elqt_size_scope"):
                delattr(widget, "_elqt_size_scope")
        else:
            setattr(widget, "_elqt_size_scope", normalize_size(size))

    @staticmethod
    def get_size(widget) -> ElSize:
        """解析控件生效的尺寸档位：自身覆盖 → 祖先覆盖（控件 Size / 作用域）→ 全局默认。"""
        node = widget
        while node is not None:
            own = getattr(node, "_elqt_size", None)
            if own is not None:
                return normalize_size(own)
            scope = getattr(node, "_elqt_size_scope", None)
            if scope is not None:
                return normalize_size(scope)
            node = node.parentWidget() if hasattr(node, "parentWidget") else None
        return ElConfig.default_size


class ElConfigScope:
    """在任意控件（及其后代）上挂语言作用域（对应 WPF ``ElConfigScope.Locale``）。"""

    @staticmethod
    def set_locale(widget, locale: str | None) -> None:
        if locale is None:
            if hasattr(widget, "_elqt_locale_scope"):
                delattr(widget, "_elqt_locale_scope")
        else:
            setattr(widget, "_elqt_locale_scope", str(locale))

    @staticmethod
    def resolve_locale_name(widget) -> str:
        node = widget
        while node is not None:
            scope = getattr(node, "_elqt_locale_scope", None)
            if scope:
                return str(scope)
            node = node.parentWidget() if hasattr(node, "parentWidget") else None
        return ElConfig.default_locale
