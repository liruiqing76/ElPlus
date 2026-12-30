"""ElQT —— ElPlus 的 Qt（PySide6）实现。

只依赖 PySide6 官方模块与 Python 标准库；设计令牌 / 主题 / 图标 / 语言包
与 ElPlus 的 .NET 实现共享同一套数据（由 ``tools/elqt_export.py`` 导出）。
"""

from __future__ import annotations

from .color import ElColor
from .config import ElConfig, ElConfigScope, ElSize, ElSizeScope, normalize_size
from .icons import ElIcons
from .locale import EN_US, ZH_CN, ElLocale
from .palette import ElTokenPalette
from .theme import (
    ElBuiltInThemes,
    ElResolvedTheme,
    ElTheme,
    ElThemeError,
    ElThemeMode,
    ElThemes,
    ThemeSpec,
    resolve_theme,
)
from .tokens import ElTokenError, ElTokenKeys
from .overlay import (
    ElDropdown,
    ElDropdownItem,
    ElOverlay,
    ElOverlayManager,
    ElPopconfirm,
    ElPopover,
    ElTooltip,
)
from .feedback import (
    ElDialog,
    ElDrawer,
    ElLoading,
    ElLoadingHandle,
    ElMessage,
    ElMessageBox,
    ElMessageBoxOptions,
    ElMessageHandle,
    ElNotification,
    ElNotificationHandle,
)

__version__ = "0.1.0"

__all__ = [
    "__version__",
    "ElColor",
    "ElConfig",
    "ElConfigScope",
    "ElSize",
    "ElSizeScope",
    "normalize_size",
    "ElIcons",
    "ElLocale",
    "ZH_CN",
    "EN_US",
    "ElTokenPalette",
    "ElBuiltInThemes",
    "ElResolvedTheme",
    "ElTheme",
    "ElThemeError",
    "ElThemeMode",
    "ElThemes",
    "ThemeSpec",
    "resolve_theme",
    "ElTokenError",
    "ElTokenKeys",
    "ElOverlay",
    "ElOverlayManager",
    "ElTooltip",
    "ElPopover",
    "ElDropdown",
    "ElDropdownItem",
    "ElPopconfirm",
    "ElDialog",
    "ElDrawer",
    "ElMessage",
    "ElMessageHandle",
    "ElNotification",
    "ElNotificationHandle",
    "ElMessageBox",
    "ElMessageBoxOptions",
    "ElLoading",
    "ElLoadingHandle",
]
