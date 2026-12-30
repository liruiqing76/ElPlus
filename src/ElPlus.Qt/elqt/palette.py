"""语义调色板：由主色 / 语义种子色与主题模式推导全部颜色令牌。

移植自 ElPlus.Core 的 ``ElTokenPalette`` / WPF ``ElPalette``（含 ``FillDark`` 令牌），
保证 ElQT 与 .NET 实现的颜色推导公式、令牌命名完全一致。
"""

from __future__ import annotations

from .color import ElColor

# -- 默认语义种子色（Element Plus） -------------------------------------------
DEFAULT_PRIMARY = ElColor.from_hex("#409EFF")
DEFAULT_SUCCESS = ElColor.from_hex("#67C23A")
DEFAULT_WARNING = ElColor.from_hex("#E6A23C")
DEFAULT_DANGER = ElColor.from_hex("#F56C6C")
DEFAULT_INFO = ElColor.from_hex("#909399")
DARK_MIX_BASE = ElColor.from_hex("#141414")

WHITE = ElColor(255, 255, 255, 255)
BLACK = ElColor(255, 0, 0, 0)

_LIGHT_NEUTRALS = {
    "TextPrimary": "#303133",
    "TextRegular": "#606266",
    "TextSecondary": "#909399",
    "TextPlaceholder": "#A8ABB2",
    "TextDisabled": "#C0C4CC",
    "Border": "#DCDFE6",
    "BorderLight": "#E4E7ED",
    "BorderLighter": "#EBEEF5",
    "BorderExtraLight": "#F2F6FC",
    "Fill": "#F0F2F5",
    "FillLight": "#F5F7FA",
    "FillLighter": "#FAFAFA",
    "FillExtraLight": "#FAFCFF",
    "FillDark": "#EBEDF0",
    "BgPage": "#F2F3F5",
    "BgBase": "#FFFFFF",
    "BgOverlay": "#FFFFFF",
    "DisabledBg": "#F5F7FA",
    "DisabledText": "#A8ABB2",
    "DisabledBorder": "#E4E7ED",
    "Mask": "#E6FFFFFF",
    "Overlay": "#80000000",
}

_DARK_NEUTRALS = {
    "TextPrimary": "#E5EAF3",
    "TextRegular": "#CFD3DC",
    "TextSecondary": "#A3A6AD",
    "TextPlaceholder": "#8D9095",
    "TextDisabled": "#6C6E72",
    "Border": "#4C4D4F",
    "BorderLight": "#414243",
    "BorderLighter": "#363637",
    "BorderExtraLight": "#2B2B2C",
    "Fill": "#303030",
    "FillLight": "#262727",
    "FillLighter": "#1D1D1D",
    "FillExtraLight": "#191919",
    "FillDark": "#424243",
    "BgPage": "#0A0A0A",
    "BgBase": "#141414",
    "BgOverlay": "#1D1E1F",
    "DisabledBg": "#262727",
    "DisabledText": "#6C6E72",
    "DisabledBorder": "#414243",
    "Mask": "#CC000000",
    "Overlay": "#80000000",
}


class ElTokenPalette:
    """一套主题模式下的全部颜色令牌。"""

    def __init__(
        self,
        mode: str,
        primary: ElColor,
        success: ElColor,
        warning: ElColor,
        danger: ElColor,
        info: ElColor,
        colors: dict[str, ElColor],
    ) -> None:
        self.mode = mode
        self.primary = primary
        self.success = success
        self.warning = warning
        self.danger = danger
        self.info = info
        self.colors = colors

    def __getitem__(self, token: str) -> ElColor:
        try:
            return self.colors[token]
        except KeyError as exc:
            raise KeyError(f"未知的调色板令牌: {token}") from exc

    def __contains__(self, token: str) -> bool:
        return token in self.colors

    @classmethod
    def create(
        cls,
        mode: str = "Light",
        primary: ElColor | None = None,
        success: ElColor | None = None,
        warning: ElColor | None = None,
        danger: ElColor | None = None,
        info: ElColor | None = None,
    ) -> "ElTokenPalette":
        """按种子色与模式推导全部颜色令牌（种子色接受 ElColor 或十六进制字符串）。"""
        mode = _normalize_mode(mode)
        primary = ElColor.coerce(primary) if primary is not None else DEFAULT_PRIMARY
        success = ElColor.coerce(success) if success is not None else DEFAULT_SUCCESS
        warning = ElColor.coerce(warning) if warning is not None else DEFAULT_WARNING
        danger = ElColor.coerce(danger) if danger is not None else DEFAULT_DANGER
        info = ElColor.coerce(info) if info is not None else DEFAULT_INFO

        colors: dict[str, ElColor] = {"White": WHITE, "Black": BLACK}
        neutrals = _LIGHT_NEUTRALS if mode == "Light" else _DARK_NEUTRALS
        for name, hex_value in neutrals.items():
            colors[name] = ElColor.from_hex(hex_value)

        light_mix_base = WHITE if mode == "Light" else DARK_MIX_BASE
        dark_mix_base = BLACK if mode == "Light" else WHITE
        _add_type(colors, "Primary", primary, light_mix_base, dark_mix_base)
        _add_type(colors, "Success", success, light_mix_base, dark_mix_base)
        _add_type(colors, "Warning", warning, light_mix_base, dark_mix_base)
        _add_type(colors, "Danger", danger, light_mix_base, dark_mix_base)
        _add_type(colors, "Info", info, light_mix_base, dark_mix_base)

        return cls(mode, primary, success, warning, danger, info, colors)

    @classmethod
    def from_theme(cls, theme) -> "ElTokenPalette":
        """按主题规格（ThemeSpec）生成调色板并应用颜色覆盖。

        未知颜色令牌会抛 ``KeyError``（与 .NET 实现一致）。
        """
        palette = cls.create(
            theme.mode,
            theme.primary,
            theme.success,
            theme.warning,
            theme.danger,
            theme.info,
        )
        if not theme.color_overrides and not theme.mode_color_overrides:
            return palette
        colors = dict(palette.colors)
        _apply_overrides(colors, theme.color_overrides)
        mode_overrides = theme.mode_color_overrides.get(palette.mode)
        if mode_overrides:
            _apply_overrides(colors, mode_overrides)
        return cls(
            palette.mode,
            theme.primary or DEFAULT_PRIMARY,
            theme.success or DEFAULT_SUCCESS,
            theme.warning or DEFAULT_WARNING,
            theme.danger or DEFAULT_DANGER,
            theme.info or DEFAULT_INFO,
            colors,
        )


def _normalize_mode(mode) -> str:
    if hasattr(mode, "value"):
        mode = mode.value
    text = str(mode)
    if text.lower() not in ("light", "dark"):
        raise ValueError(f"未知主题模式: {mode}")
    return "Light" if text.lower() == "light" else "Dark"


def _apply_overrides(colors: dict[str, ElColor], overrides) -> None:
    for token, color in overrides.items():
        if token not in colors:
            raise KeyError(f"未知的颜色令牌: {token}")
        colors[token] = ElColor.coerce(color)


def _add_type(
    colors: dict[str, ElColor],
    name: str,
    base: ElColor,
    light_mix_base: ElColor,
    dark_mix_base: ElColor,
) -> None:
    colors[name] = base
    for step in (3, 5, 7, 8, 9):
        colors[f"{name}Light{step}"] = ElColor.mix(light_mix_base, base, step / 10.0)
    colors[f"{name}Dark2"] = ElColor.mix(dark_mix_base, base, 0.2)
