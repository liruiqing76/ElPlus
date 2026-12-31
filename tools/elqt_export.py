#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""把 ElPlus 的令牌 / 主题 / 语言包 / 图标导出为 ElPlus.Qt 自用的数据文件。

ElQT（PySide6 版 ElPlus）与 .NET 实现共享同一套设计资产：
- `src/ElPlus.Wpf/Themes/Primitives.xaml` 的第一级令牌（字号 / 圆角 / 间距 / 高度 / 动效 / 阴影）
- `src/ElPlus.Wpf/Theme/ElComponentTokens.cs` 的第三级组件令牌默认值（含别名）
- `src/ElPlus.Core/Theme/ElBuiltInThemes.cs` 的 13 套内置主题
- `src/ElPlus.Core/Theme/ElLocaleData.cs` 的 8 套内置语言包
- `assets/icons/*.svg` 的 Element Plus 官方图标

输出（全部提交进仓库，运行时不依赖 .NET）：
- `src/ElPlus.Qt/elqt/data/tokens.json`
- `src/ElPlus.Qt/elqt/data/locales.json`
- `src/ElPlus.Qt/elqt/data/icons.json`
- `src/ElPlus.Qt/elqt/assets/icons/*.svg`

用法（仓库根目录）：
    python tools/elqt_export.py
"""

from __future__ import annotations

import json
import re
import shutil
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
QT_PKG = ROOT / "src" / "ElPlus.Qt" / "elqt"
DATA_DIR = QT_PKG / "data"
ICON_DIR = QT_PKG / "assets" / "icons"

PRIMITIVES = ROOT / "src" / "ElPlus.Wpf" / "Themes" / "Primitives.xaml"
TOKEN_KEYS = ROOT / "src" / "ElPlus.Core" / "Theme" / "ElTokenKeys.cs"
COMPONENT_TOKENS = ROOT / "src" / "ElPlus.Wpf" / "Theme" / "ElComponentTokens.cs"
THEMES = ROOT / "src" / "ElPlus.Core" / "Theme" / "ElBuiltInThemes.cs"
LOCALES = ROOT / "src" / "ElPlus.Core" / "Theme" / "ElLocaleData.cs"
ICONS_SRC = ROOT / "assets" / "icons"

FONT_WEIGHTS = {
    "Light": 300,
    "Normal": 400,
    "Medium": 500,
    "SemiBold": 600,
    "Bold": 700,
}


def parse_primitives() -> tuple[dict, dict]:
    """解析 Primitives.xaml → (令牌表, 阴影表)。"""
    text = PRIMITIVES.read_text(encoding="utf-8")
    tokens: dict[str, dict] = {}
    for m in re.finditer(r'<sys:Double\s+x:Key="(\w+)">([-\d.]+)</sys:Double>', text):
        tokens[m.group(1)] = {"type": "number", "value": float(m.group(2))}
    for m in re.finditer(r'<FontFamily\s+x:Key="(\w+)">([^<]+)</FontFamily>', text):
        tokens[m.group(1)] = {"type": "font", "value": m.group(2).strip()}
    for m in re.finditer(r'<CornerRadius\s+x:Key="(\w+)">([-\d.,\s]+)</CornerRadius>', text):
        parts = [float(x) for x in m.group(2).replace(" ", "").split(",") if x]
        value = parts[0] if len(parts) == 1 else parts
        tokens[m.group(1)] = {"type": "radius", "value": value}
    for m in re.finditer(r'<Thickness\s+x:Key="(\w+)">([-\d.,\s]+)</Thickness>', text):
        parts = [float(x) for x in m.group(2).replace(" ", "").split(",") if x]
        if len(parts) == 1:
            parts = parts * 4
        tokens[m.group(1)] = {"type": "thickness", "value": parts}

    shadows: dict[str, dict] = {}
    for m in re.finditer(r'<DropShadowEffect\s+x:Key="(\w+)"([^>]*)/>', text):
        attrs = dict(re.findall(r'(\w+)="([^"]+)"', m.group(2)))
        shadows[m.group(1)] = {
            "blur": float(attrs.get("BlurRadius", 0)),
            "depth": float(attrs.get("ShadowDepth", 0)),
            "direction": float(attrs.get("Direction", 270)),
            "opacity": float(attrs.get("Opacity", 0.12)),
            "color": attrs.get("Color", "Black"),
        }
    return tokens, shadows


def parse_token_keys() -> dict[str, str]:
    text = TOKEN_KEYS.read_text(encoding="utf-8")
    return dict(re.findall(r'public const string (\w+) = "([^"]+)";', text))


def _thickness_value(args: str) -> list[float]:
    parts = [float(x.strip()) for x in args.split(",") if x.strip()]
    if len(parts) == 1:
        return parts * 4
    if len(parts) == 2:
        h, v = parts
        return [h, v, h, v]
    if len(parts) == 4:
        return parts
    raise ValueError(f"无法解析 Thickness 参数: {args}")


def parse_component_tokens() -> dict[str, dict]:
    """解析 ElComponentTokens.cs → 组件令牌默认值（别名 / 数值 / 四边 / 圆角 / 字重）。"""
    entries: dict[str, dict] = {}
    for line in COMPONENT_TOKENS.read_text(encoding="utf-8").splitlines():
        m = re.match(r'\s*\["(El\w+)"\]\s*=\s*(.+?)\s*,\s*(?://.*)?$', line)
        if not m:
            continue
        key, raw = m.group(1), m.group(2).strip()
        ref = re.fullmatch(r'Ref\("([^"]+)"\)', raw)
        if ref:
            entries[key] = {"ref": ref.group(1)}
            continue
        th = re.fullmatch(r'new Thickness\(([^)]*)\)', raw)
        if th:
            entries[key] = {"type": "thickness", "value": _thickness_value(th.group(1))}
            continue
        cr = re.fullmatch(r'new CornerRadius\(([^)]*)\)', raw)
        if cr:
            entries[key] = {"type": "radius", "value": float(cr.group(1).strip())}
            continue
        num = re.fullmatch(r'([-\d.]+)d', raw)
        if num:
            entries[key] = {"type": "number", "value": float(num.group(1))}
            continue
        fw = re.fullmatch(r'FontWeights\.(\w+)', raw)
        if fw:
            entries[key] = {"type": "fontweight", "value": FONT_WEIGHTS[fw.group(1)]}
            continue
        raise ValueError(f"未识别的组件令牌表达式: {key} = {raw}")
    if not entries:
        raise RuntimeError("ElComponentTokens.cs 未解析到任何令牌")
    return entries


def parse_themes(keys: dict[str, str]) -> list[dict]:
    """解析 ElBuiltInThemes.cs → 内置主题列表（保持源码顺序）。"""
    text = THEMES.read_text(encoding="utf-8")
    themes: list[dict] = []
    for m in re.finditer(r'public static ElThemeSpec (\w+) \{ get; \} =\s*(.*?);\s*\n', text, re.S):
        chain = m.group(2)
        create = re.search(
            r'ElThemeSpec\s*\.\s*Create\(\s*"([^"]+)"\s*,\s*ElThemeMode\.(\w+)\s*(?:,\s*ElColor\.FromHex\("([^"]+)"\))?\s*\)',
            chain,
        )
        if not create:
            continue
        theme: dict = {
            "name": create.group(1),
            "mode": create.group(2),
            "primary": create.group(3),
            "success": None,
            "warning": None,
            "danger": None,
            "info": None,
            "description": "",
            "font_family": None,
            "tokens": {},
            "paddings": {},
            "colors": {},
            "mode_colors": {},
        }
        desc = re.search(r'\.WithDescription\("([^"]*)"\)', chain)
        if desc:
            theme["description"] = desc.group(1)
        fam = re.search(r'\.WithFontFamily\("([^"]*)"\)', chain)
        if fam:
            theme["font_family"] = fam.group(1)
        primary = re.search(r'\.WithPrimary\(ElColor\.FromHex\("([^"]+)"\)\)', chain)
        if primary:
            theme["primary"] = primary.group(1)
        semantic = re.search(
            r'\.WithSemanticColors\(\s*ElColor\.FromHex\("([^"]+)"\),\s*ElColor\.FromHex\("([^"]+)"\),\s*'
            r'ElColor\.FromHex\("([^"]+)"\),\s*ElColor\.FromHex\("([^"]+)"\)\s*\)',
            chain,
        )
        if semantic:
            theme["success"], theme["warning"], theme["danger"], theme["info"] = semantic.groups()
        for tm in re.finditer(r'\.WithToken\(ElTokenKeys\.(\w+),\s*([-\d.]+)\)', chain):
            key = keys.get(tm.group(1), "El" + tm.group(1))
            theme["tokens"][key] = float(tm.group(2))
        for pm in re.finditer(
            r'\.WithPadding\(ElTokenKeys\.(\w+),\s*new ElThickness\(([^)]*)\)\)', chain
        ):
            key = keys.get(pm.group(1), "El" + pm.group(1))
            theme["paddings"][key] = _thickness_value(pm.group(2))
        for cm in re.finditer(
            r'\.WithColor\("([^"]+)",\s*ElColor\.FromHex\("([^"]+)"\)(?:,\s*ElThemeMode\.(\w+))?\)', chain
        ):
            token, color, mode = cm.group(1), cm.group(2), cm.group(3)
            if mode:
                theme["mode_colors"].setdefault(mode, {})[token] = color
            else:
                theme["colors"][token] = color
        themes.append(theme)
    if len(themes) != 13:
        raise RuntimeError(f"内置主题数量异常: {len(themes)} (期望 13)")
    return themes


def parse_locales() -> dict[str, dict[str, str]]:
    """解析 ElLocaleData.cs → {语言标识: {文案键: 文案}}。"""
    text = LOCALES.read_text(encoding="utf-8")
    result: dict[str, dict[str, str]] = {}
    block_re = re.compile(
        r'public static IReadOnlyDictionary<string, string> (\w+) \{ get; \} =\s*new Dictionary<string, string>\(StringComparer\.Ordinal\)\s*\{(.*?)\n\s*\};',
        re.S,
    )
    name_map = {
        "ZhCN": "zh-CN",
        "EnUS": "en-US",
        "ZhTW": "zh-TW",
        "JaJP": "ja-JP",
        "KoKR": "ko-KR",
        "FrFR": "fr-FR",
        "DeDE": "de-DE",
        "EsES": "es-ES",
    }
    for m in block_re.finditer(text):
        code = name_map[m.group(1)]
        entries: dict[str, str] = {}
        for km in re.finditer(r'\["([^"]+)"\]\s*=\s*"((?:[^"\\]|\\.)*)"', m.group(2)):
            entries[km.group(1)] = json.loads('"' + km.group(2) + '"')
        result[code] = entries
    if len(result) != 8:
        raise RuntimeError(f"语言包数量异常: {len(result)} (期望 8)")
    return result


def export_icons() -> list[str]:
    """复制 SVG 图标到 PySide6 包内，返回图标名列表（kebab-case，与文件名一致）。"""
    if not ICONS_SRC.is_dir():
        raise RuntimeError(f"找不到图标目录: {ICONS_SRC}")
    ICON_DIR.mkdir(parents=True, exist_ok=True)
    names: list[str] = []
    for svg in sorted(ICONS_SRC.glob("*.svg")):
        shutil.copy2(svg, ICON_DIR / svg.name)
        names.append(svg.stem)
    license_src = ICONS_SRC / "LICENSE"
    if license_src.exists():
        shutil.copy2(license_src, ICON_DIR / "LICENSE")
    return names


def main() -> int:
    DATA_DIR.mkdir(parents=True, exist_ok=True)
    primitives, shadows = parse_primitives()
    keys = parse_token_keys()
    components = parse_component_tokens()
    themes = parse_themes(keys)
    locales = parse_locales()
    icons = export_icons()

    tokens_doc = {
        "generated_by": "tools/elqt_export.py",
        "token_keys": keys,
        "primitives": primitives,
        "shadows": shadows,
        "components": components,
        "themes": themes,
    }
    (DATA_DIR / "tokens.json").write_text(
        json.dumps(tokens_doc, ensure_ascii=False, indent=1), encoding="utf-8"
    )
    (DATA_DIR / "locales.json").write_text(
        json.dumps(locales, ensure_ascii=False, indent=1), encoding="utf-8"
    )
    (DATA_DIR / "icons.json").write_text(
        json.dumps({"icons": icons}, ensure_ascii=False, indent=1), encoding="utf-8"
    )
    print(f"primitives: {len(primitives)}  shadows: {len(shadows)}")
    print(f"component tokens: {len(components)}  token keys: {len(keys)}")
    print(f"themes: {len(themes)} ({', '.join(t['name'] for t in themes)})")
    print(f"locales: {len(locales)} x {len(locales['zh-CN'])} keys")
    print(f"icons: {len(icons)}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
