"""ElQT 自动化测试公共引导：离屏 Qt 平台、包路径与共享 QApplication。"""

from __future__ import annotations

import os
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
QT_SRC = ROOT / "src" / "ElPlus.Qt"
if str(QT_SRC) not in sys.path:
    sys.path.insert(0, str(QT_SRC))

os.environ.setdefault("QT_QPA_PLATFORM", "offscreen")
_fonts = Path(os.environ.get("WINDIR", r"C:\Windows")) / "Fonts"
if _fonts.is_dir():
    os.environ.setdefault("QT_QPA_FONTDIR", str(_fonts))

_app = None


def get_app():
    """返回进程内唯一的 QApplication（已应用默认浅色主题）。"""
    global _app
    from PySide6.QtWidgets import QApplication

    if QApplication.instance() is None:
        _app = QApplication.instance() or QApplication([])
    app = QApplication.instance()
    from elqt import ElTheme

    if not ElTheme.is_applied():
        ElTheme.apply()
    return app


def reset_app_state() -> None:
    """在每个测试开始前恢复默认主题、尺寸与语言配置。"""
    from elqt import ElConfig, ElTheme

    ElTheme.apply("Light")
    ElConfig.reset()


def process_events(app=None, rounds: int = 3) -> None:
    from PySide6.QtWidgets import QApplication

    app = app or QApplication.instance()
    for _ in range(rounds):
        if app is not None:
            app.processEvents()
