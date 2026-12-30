"""生成 ElQT 与 WPF 控件覆盖对照表（docs/COVERAGE.md）。

用法（仓库根目录）：python tools/elqt_coverage.py
数据来源：
- WPF：src/ElPlus.Wpf/Controls/*.cs 中的 public class / record / struct 名称（El*）
- ElQT：src/ElPlus.Qt/elqt/widgets/*.py、overlay.py、feedback.py 中定义的 El* 类与模块级别名
"""

from __future__ import annotations

import ast
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
WPF_CONTROLS = ROOT / "src" / "ElPlus.Wpf" / "Controls"
QT_ELQT = ROOT / "src" / "ElPlus.Qt" / "elqt"
OUT = ROOT / "docs" / "COVERAGE.md"

_WPF_CLASS = re.compile(r"^public\s+(?:sealed\s+|abstract\s+|static\s+|partial\s+)*(?:class|record|struct)\s+(El[A-Za-z0-9_]+)([^{;\n]*)", re.M)


def wpf_types() -> tuple[dict[str, str], dict[str, str]]:
    """返回 (控件类型, 非控件额外类型)：按声明基类判定，排除模型 / 静态服务 / EventArgs。"""
    raw: dict[str, tuple[str, str]] = {}
    for path in sorted(WPF_CONTROLS.glob("El*.cs")):
        text = path.read_text(encoding="utf-8")
        for name, tail in _WPF_CLASS.findall(text):
            base = tail.strip()
            base = base[1:].split(",")[0].strip() if base.startswith(":") else base
            raw.setdefault(name, (path.stem, base.split("<")[0].strip()))

    def is_control(name: str, stack: set[str]) -> bool:
        if name in stack or name not in raw:
            return False
        base = raw[name][1]
        if not base or base == "EventArgs" or base.endswith("EventArgs"):
            return False
        if base.startswith("El"):
            return is_control(base, stack | {name})
        return True

    controls = {name: info[0] for name, info in sorted(raw.items()) if is_control(name, set())}
    extras = {name: info[0] for name, info in sorted(raw.items()) if name not in controls}
    return controls, extras


def wpf_controls() -> dict[str, str]:
    return wpf_types()[0]


def qt_classes() -> dict[str, str]:
    result: dict[str, str] = {}
    files = sorted((QT_ELQT / "widgets").glob("*.py")) + [QT_ELQT / "overlay.py", QT_ELQT / "feedback.py"]
    for path in files:
        if path.name == "enums.py" or path.name.startswith("_"):
            continue
        try:
            tree = ast.parse(path.read_text(encoding="utf-8"))
        except SyntaxError:
            continue
        for node in tree.body:
            if isinstance(node, ast.ClassDef) and node.name.startswith("El"):
                result.setdefault(node.name, path.name)
            elif isinstance(node, ast.Assign):
                for target in node.targets:
                    if isinstance(target, ast.Name) and target.id.startswith("El"):
                        result.setdefault(target.id, path.name)
    return dict(sorted(result.items()))


def main() -> None:
    controls, wpf_extras = wpf_types()
    qt = qt_classes()
    covered = [name for name in controls if name in qt]
    missing = [name for name in controls if name not in qt]
    extra = [name for name in qt if name not in controls]

    lines: list[str] = []
    lines.append("# ElQT 与 WPF 控件覆盖对照")
    lines.append("")
    lines.append("> 本文件由 `python tools/elqt_coverage.py` 生成，请勿手工修改。")
    lines.append("")
    lines.append(f"- WPF 控件类（去重，按基类判定真实控件，排除模型 / 静态服务 / EventArgs）：**{len(controls)}**")
    lines.append(f"- WPF 非控件类型（单列）：**{len(wpf_extras)}** 个")
    lines.append(f"- ElQT 已实现同名类 / 别名：**{len(covered)}**（{len(covered) * 100 // max(1, len(controls))}%）")
    lines.append(f"- ElQT 额外提供（含模型 / 静态服务 / 事件参数）：{', '.join(extra) if extra else '无'}")
    lines.append("")
    lines.append("## 已覆盖")
    lines.append("")
    lines.append("| WPF 控件 | 来源文件 | ElQT 模块 |")
    lines.append("|---|---|---|")
    for name in covered:
        lines.append(f"| {name} | `{controls[name]}.cs` | `{qt[name]}` |")
    lines.append("")
    lines.append("## 未覆盖 / 待补齐")
    lines.append("")
    if missing:
        lines.append("| WPF 控件 | 来源文件 |")
        lines.append("|---|---|")
        for name in missing:
            lines.append(f"| {name} | `{controls[name]}.cs` |")
    else:
        lines.append("无。")
    lines.append("")
    lines.append("## 说明")
    lines.append("")
    lines.append("- ElQT 为 **Qt（PySide6）原生自绘重写**，不是对 WPF/WinForms 实现的封装；类名、属性 / 信号语义与令牌来源对齐 ElPlus。")
    lines.append("- WPF 中的同一控件可能拆分为多个 partial / 部件文件（如 `ElDatePicker.Panel`、`ElTable.Header`），已按控件主类合并统计；模型 / 静态服务 / 事件参数不计入控件数。")
    lines.append("- 详见 `src/ElPlus.Qt/README.md` 与各模块文档字符串中的简化 / 取舍说明。")
    lines.append("")
    OUT.write_text("\n".join(lines), encoding="utf-8")
    print(f"WPF controls: {len(controls)}, ElQT covered: {len(covered)}, extra: {len(extra)}")
    if missing:
        print("Missing:", ", ".join(missing))
    print(f"Wrote {OUT}")


if __name__ == "__main__":
    main()
