"""内置语言包（8 套语言 × 102 个文案键，数据来自 ElLocaleData.cs）。"""

from __future__ import annotations

import json
from pathlib import Path

_DATA_DIR = Path(__file__).resolve().parent / "data"
_LOCALE_DATA: dict[str, dict[str, str]] = json.loads(
    (_DATA_DIR / "locales.json").read_text(encoding="utf-8")
)

_NAMES = ["zh-CN", "en-US", "zh-TW", "ja-JP", "ko-KR", "fr-FR", "de-DE", "es-ES"]
_CACHE: dict[str, "ElLocale"] = {}


def _resolve_builtin_key(name: str | None) -> str:
    """按语言标识做前缀匹配（与 ElLocaleData.Get 一致），未知标识回落 zh-CN。"""
    if not name or not str(name).strip():
        return "zh-CN"
    normalized = str(name).strip()
    lowered = normalized.lower()
    if lowered.startswith("zh"):
        if "tw" in lowered or "hk" in lowered or "hant" in lowered:
            return "zh-TW"
        return "zh-CN"
    mapping = {
        "en": "en-US",
        "ja": "ja-JP",
        "ko": "ko-KR",
        "fr": "fr-FR",
        "de": "de-DE",
        "es": "es-ES",
    }
    for prefix, code in mapping.items():
        if lowered.startswith(prefix):
            return code
    return "zh-CN"


class ElLocale:
    """一套文案表（对应 WPF / WinForms 的 ``ElLocale``）。"""

    def __init__(self, name: str, data: dict[str, str]) -> None:
        self.name = name
        self._data = data

    def __getitem__(self, key: str) -> str:
        try:
            return self._data[key]
        except KeyError as exc:
            raise KeyError(f"未知文案键: {key}") from exc

    def text(self, key: str, default: str | None = None) -> str:
        """取文案；缺省时返回 ``default``（若给了）或键本身。"""
        value = self._data.get(key)
        if value is None:
            return key if default is None else default
        return value

    def format(self, key: str, *args, **kwargs) -> str:
        """取文案并做 ``str.format`` 替换（支持位置参数与关键字参数）。"""
        return self.text(key).format(*args, **kwargs)

    def with_(self, overrides: dict[str, str], name: str | None = None) -> "ElLocale":
        """基于当前语言包派生一个新语言包（覆盖部分文案）。"""
        merged = dict(self._data)
        merged.update(overrides)
        return ElLocale(name or self.name, merged)

    def items(self):
        return self._data.items()

    def __repr__(self) -> str:
        return f"ElLocale({self.name!r}, {len(self._data)} keys)"

    # -- 内置语言包 -------------------------------------------------------
    @classmethod
    def names(cls) -> list[str]:
        return list(_NAMES)

    @classmethod
    def from_name(cls, name: str | None = None) -> "ElLocale":
        """按语言标识获取内置语言包（前缀匹配，未知标识回落 zh-CN）。"""
        code = _resolve_builtin_key(name)
        locale = _CACHE.get(code)
        if locale is None:
            locale = cls(code, dict(_LOCALE_DATA[code]))
            _CACHE[code] = locale
        return locale

    @classmethod
    def current(cls) -> "ElLocale":
        """按全局默认语言（``ElConfig.default_locale``）取语言包。"""
        from .config import ElConfig

        return cls.from_name(ElConfig.default_locale)


ZH_CN = ElLocale.from_name("zh-CN")
EN_US = ElLocale.from_name("en-US")
