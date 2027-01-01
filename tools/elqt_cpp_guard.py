"""ElPlus.QtCpp 规范守卫（静态检查）。

用法（仓库根目录）：python -X utf8 tools/elqt_cpp_guard.py
检查项：
1. 控件源码禁止颜色字面量（十六进制字符串 / Qt 命名颜色）；调色板与主题默认色定义处白名单。
2. 浮层禁止绕过 ElOverlayManager 直接使用 QMessageBox / QFileDialog / QDialog 等系统对话框。
3. 禁止 TODO / FIXME / qDebug / qInfo / qWarning / printf 等调试残留。
4. 所有 `token*` / `scalar` 引用的静态令牌键必须存在于共享 tokens.json（含 `+ sizeVariant()` / `.arg(suffix)` 三档展开）。
5. 所有 `color(...)` 引用的颜色名必须属于调色板允许集合（基础色 + Primary/Success/Warning/Danger/Info 派生色）。
6. 所有 `localeText(...)` 引用的本地化键必须存在于共享 locales.json（且 8 套语言都提供该键）。
7. 库源码禁止 `ElColor(数字, 数字, ...)` 颜色构造字面量与 `setFixedWidth/Height/Size(数字)` 固定尺寸字面量。
8. Demo 文案禁止残留过时的覆盖 / 测试计数（如 `125 个控件`、`125/125`、`26 项行为测试`）。
"""

from __future__ import annotations

import json
import re
import sys
from pathlib import Path

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")

ROOT = Path(__file__).resolve().parents[1]
QT_CPP = ROOT / "src" / "ElPlus.QtCpp"
ELDIARY = ROOT / "src" / "ElDiary"
LIB_DIRS = [QT_CPP / "src", QT_CPP / "include"]
ALL_DIRS = LIB_DIRS + [QT_CPP / "demo", QT_CPP / "tests", ELDIARY]
TOKENS = ROOT / "src" / "ElPlus.Qt" / "elqt" / "data" / "tokens.json"
LOCALES = ROOT / "src" / "ElPlus.Qt" / "elqt" / "data" / "locales.json"

HEX_COLOR = re.compile(r'"(#[0-9A-Fa-f]{3,8})"')
QT_NAMED_COLOR = re.compile(
    r"\bQt::(white|black|red|green|blue|darkRed|darkGreen|darkBlue|cyan|darkCyan|magenta|"
    r"darkMagenta|yellow|darkYellow|gray|darkGray|lightGray)\b"
)
SYSTEM_DIALOG = re.compile(r"\b(QMessageBox|QFileDialog|QInputDialog|QColorDialog|QFontDialog|QDialog)\b")
DEBUG_RESIDUE = re.compile(r"\b(TODO|FIXME|qDebug|qInfo|qWarning|std::cout|std::cerr|printf|fprintf)\b")

# 颜色默认值与调色板推导是令牌数据的唯一落点，允许在这里出现十六进制颜色。
HEX_ALLOWLIST = {
    "src/core/ElPalette.cpp",
    "src/core/ElTheme.cpp",
    "include/ElPlus/ElPalette.h",
}
# ElColorPicker 构造默认值保留与 WPF 一致的 Element Plus 主色；仅允许这一行。
HEX_LINE_ALLOWLIST = {
    ("include/ElPlus/ElInputs.h", 'explicit ElColorPicker(const QString& color = QStringLiteral("#409EFF"),'),
}

TOKEN_REF = re.compile(
    r'\b(?:tokenNumber|tokenThickness|tokenShadow|tokenFont|token|scalar)\s*\(\s*'
    r'(?:this\s*,\s*)?QStringLiteral\("([^"]+)"\)([^\n]*)'
)
COLOR_REF = re.compile(r'(?:ElTheme::)?color\(QStringLiteral\("([^"]+)"\)\)')
LOCALE_REF = re.compile(r'localeText\s*\(\s*QStringLiteral\("([^"]+)"\)')
ELCOLOR_LITERAL = re.compile(r'\bElColor\s*\(\s*\d+\s*,\s*\d+')
FIXED_SIZE_LITERAL = re.compile(r'\bsetFixed(?:Width|Height|Size)\s*\(\s*\d')
STALE_DEMO_COUNT = re.compile(r'125\s*个控件|125\s*控件|125/125|26\s*项行为测试|41\s*项测试')
ELCOLOR_ALLOWLIST = {
    "src/core/ElTokens.cpp",
    "src/core/ElColor.cpp",
    "src/core/ElPalette.cpp",
    "src/core/ElTheme.cpp",
    "include/ElPlus/ElPainting.h",
    "include/ElPlus/ElPalette.h",
}
SIZE_SUFFIXES = ("Default", "Small", "Large")

COLOR_BASES = {
    "TextPrimary", "TextRegular", "TextSecondary", "TextPlaceholder", "TextDisabled",
    "Border", "BorderLight", "BorderLighter", "BorderExtraLight",
    "Fill", "FillLight", "FillLighter", "FillExtraLight", "FillDark",
    "BgPage", "BgBase", "BgOverlay", "DisabledBg", "DisabledText", "DisabledBorder",
    "Mask", "Overlay", "White", "Black",
}
COLOR_TYPES = ("Primary", "Success", "Warning", "Danger", "Info")


def valid_color_names() -> set[str]:
    names = set(COLOR_BASES)
    for base in COLOR_TYPES:
        names.add(base)
        for step in (3, 5, 7, 8, 9):
            names.add(f"{base}Light{step}")
        names.add(f"{base}Dark2")
    return names


def rel(path: Path) -> str:
    if path.is_relative_to(QT_CPP):
        return path.relative_to(QT_CPP).as_posix()
    return path.relative_to(QT_CPP.parent).as_posix()


def is_build_output(path: Path) -> bool:
    return any(part == "build" or part.startswith("build-") for part in path.parts)


def source_files(dirs: list[Path]) -> list[Path]:
    files: list[Path] = []
    for directory in dirs:
        for path in sorted(directory.rglob("*")):
            if path.suffix in (".cpp", ".h") and not is_build_output(path):
                files.append(path)
    return files


def main() -> int:
    tokens_doc = json.loads(TOKENS.read_text(encoding="utf-8"))
    locales_doc = json.loads(LOCALES.read_text(encoding="utf-8"))
    if not isinstance(locales_doc, dict) or not locales_doc:
        print("ElPlus.QtCpp 规范守卫失败：locales.json 为空或格式错误")
        return 1
    valid_locales = set.intersection(*(set(v.keys()) for v in locales_doc.values() if isinstance(v, dict)))
    valid_tokens = (
        set(tokens_doc.get("primitives", {}))
        | set(tokens_doc.get("components", {}))
        | set(tokens_doc.get("shadows", {}))
        | set(tokens_doc.get("token_keys", {}).values())
    )
    valid_colors = valid_color_names()

    errors: list[str] = []

    for path in source_files(LIB_DIRS):
        relpath = rel(path)
        for lineno, line in enumerate(path.read_text(encoding="utf-8").splitlines(), 1):
            if relpath not in HEX_ALLOWLIST and (relpath, line.strip()) not in HEX_LINE_ALLOWLIST:
                match = HEX_COLOR.search(line)
                if match:
                    errors.append(f"[颜色字面量] {relpath}:{lineno}: {line.strip()}")
            match = QT_NAMED_COLOR.search(line)
            if match:
                errors.append(f"[Qt 命名颜色] {relpath}:{lineno}: {line.strip()}")
            if SYSTEM_DIALOG.search(line):
                errors.append(f"[系统对话框绕过 OverlayManager] {relpath}:{lineno}: {line.strip()}")

    for path in source_files(ALL_DIRS):
        relpath = rel(path)
        for lineno, line in enumerate(path.read_text(encoding="utf-8").splitlines(), 1):
            if DEBUG_RESIDUE.search(line):
                errors.append(f"[调试残留] {relpath}:{lineno}: {line.strip()}")

    checked_tokens = 0
    checked_colors = 0
    checked_locales = 0
    for path in source_files(LIB_DIRS + [QT_CPP / "demo"]):
        relpath = rel(path)
        for lineno, line in enumerate(path.read_text(encoding="utf-8").splitlines(), 1):
            for match in TOKEN_REF.finditer(line):
                key, tail = match.group(1), match.group(2)
                checked_tokens += 1
                if "%1" in key and ".arg(" in tail:
                    candidates = [key.replace("%1", suffix) for suffix in SIZE_SUFFIXES]
                elif "+ sizeVariant()" in tail or "+ suffix" in tail:
                    candidates = [key + suffix for suffix in SIZE_SUFFIXES]
                else:
                    candidates = [key]
                for candidate in candidates:
                    if candidate not in valid_tokens:
                        errors.append(f"[未知令牌] {relpath}:{lineno}: {candidate}")
            for match in COLOR_REF.finditer(line):
                checked_colors += 1
                if match.group(1) not in valid_colors:
                    errors.append(f"[未知颜色令牌] {relpath}:{lineno}: {match.group(1)}")

    for path in source_files(ALL_DIRS):
        relpath = rel(path)
        for lineno, line in enumerate(path.read_text(encoding="utf-8").splitlines(), 1):
            for match in LOCALE_REF.finditer(line):
                checked_locales += 1
                if match.group(1) not in valid_locales:
                    errors.append(f"[未知本地化键] {relpath}:{lineno}: {match.group(1)}")

    for path in source_files(LIB_DIRS):
        relpath = rel(path)
        for lineno, line in enumerate(path.read_text(encoding="utf-8").splitlines(), 1):
            if relpath not in ELCOLOR_ALLOWLIST and ELCOLOR_LITERAL.search(line):
                errors.append(f"[颜色构造字面量] {relpath}:{lineno}: {line.strip()}")
            if FIXED_SIZE_LITERAL.search(line):
                errors.append(f"[固定尺寸字面量] {relpath}:{lineno}: {line.strip()}")

    for path in source_files([QT_CPP / "demo"]):
        relpath = rel(path)
        for lineno, line in enumerate(path.read_text(encoding="utf-8").splitlines(), 1):
            if STALE_DEMO_COUNT.search(line):
                errors.append(f"[过时演示计数] {relpath}:{lineno}: {line.strip()}")

    if errors:
        print(f"ElPlus.QtCpp 规范守卫失败：{len(errors)} 项")
        for error in errors:
            print(" -", error)
        return 1
    print(
        f"ElPlus.QtCpp 规范守卫通过：令牌引用 {checked_tokens} 处，颜色引用 {checked_colors} 处，"
        f"本地化键 {checked_locales} 处，检查文件 {len(source_files(ALL_DIRS))} 个"
    )
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
