"""生成 ElPlus.QtCpp 与 WPF 控件覆盖对照表（docs/COVERAGE-QTCPP.md）。

用法（仓库根目录）：python -X utf8 tools/elqt_cpp_coverage.py
数据来源：
- WPF：src/ElPlus.Wpf/Controls/El*.cs 中的 public class / record / struct 名称（El*），
  过滤规则与 tools/elqt_coverage.py 保持一致（排除 partial 内部部件类），得到 125 个对照控件。
- C++：src/ElPlus.QtCpp/include/ElPlus/*.h 中 class / struct / enum class 定义。
- Demo：src/ElPlus.QtCpp/demo/DemoPages.cpp 中出现的类名。
- 测试：tests/test_widgets.cpp（125 工厂渲染）与 tests/test_behavior.cpp（行为测试）。
"""

from __future__ import annotations

import re
import sys
from pathlib import Path

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")

ROOT = Path(__file__).resolve().parents[1]
WPF_CONTROLS = ROOT / "src" / "ElPlus.Wpf" / "Controls"
CPP_INCLUDE = ROOT / "src" / "ElPlus.QtCpp" / "include" / "ElPlus"
CPP_DEMO = ROOT / "src" / "ElPlus.QtCpp" / "demo" / "DemoPages.cpp"
CPP_TEST_WIDGETS = ROOT / "src" / "ElPlus.QtCpp" / "tests" / "test_widgets.cpp"
CPP_TEST_BEHAVIOR = ROOT / "src" / "ElPlus.QtCpp" / "tests" / "test_behavior.cpp"
OUT = ROOT / "docs" / "COVERAGE-QTCPP.md"

_WPF_CLASS = re.compile(
    r"^public\s+(?:sealed\s+|abstract\s+|static\s+|partial\s+)*(?:class|record|struct)\s+(El[A-Za-z0-9_]+)",
    re.M,
)
_CPP_TYPE = re.compile(r"^\s*(?:class|struct|enum\s+class)\s+(El[A-Za-z0-9_]+)", re.M)


def wpf_controls() -> dict[str, str]:
    result: dict[str, set[str]] = {}
    for path in sorted(WPF_CONTROLS.glob("El*.cs")):
        text = path.read_text(encoding="utf-8")
        for name in _WPF_CLASS.findall(text):
            result.setdefault(name, set()).add(path.stem)
    return {name: sorted(files)[0] for name, files in sorted(result.items())}


def cpp_types() -> dict[str, str]:
    result: dict[str, str] = {}
    for path in sorted(CPP_INCLUDE.glob("*.h")):
        text = path.read_text(encoding="utf-8")
        for name in _CPP_TYPE.findall(text):
            result.setdefault(name, path.name)
    return dict(sorted(result.items()))


def referenced_names(path: Path, names: list[str]) -> set[str]:
    text = path.read_text(encoding="utf-8")
    return {name for name in names if re.search(r"\b" + re.escape(name) + r"\b", text)}


def main() -> int:
    raw_wpf = wpf_controls()
    internal_suffixes = ("Interaction", "Panel", "Header", "Rows", "Commands", "Data", "Input", "Summary")
    controls = {
        name: origin for name, origin in raw_wpf.items() if not name.endswith(internal_suffixes)
    }
    names = list(controls)
    cpp = cpp_types()
    demo_refs = referenced_names(CPP_DEMO, names)
    widget_test_refs = referenced_names(CPP_TEST_WIDGETS, names)
    behavior_test_refs = referenced_names(CPP_TEST_BEHAVIOR, names)

    covered = [name for name in names if name in cpp]
    missing = [name for name in names if name not in cpp]
    extra = [name for name in cpp if name not in raw_wpf]

    lines: list[str] = []
    lines.append("# ElPlus.QtCpp 与 WPF 控件覆盖对照")
    lines.append("")
    lines.append("> 本文件由 `python -X utf8 tools/elqt_cpp_coverage.py` 生成，请勿手工修改。")
    lines.append("")
    lines.append(f"- WPF 对照控件（过滤规则同 docs/COVERAGE.md）：**{len(controls)}**")
    lines.append(f"- ElPlus.QtCpp 同名类 / 枚举：**{len(covered)}**（{len(covered) * 100 // max(1, len(controls))}%）")
    lines.append(f"- Demo 页面显式覆盖：**{len(demo_refs)}** / {len(controls)}")
    lines.append(f"- 渲染测试工厂覆盖：**{len(widget_test_refs)}** / {len(controls)}")
    lines.append(f"- 行为测试引用：**{len(behavior_test_refs)}** / {len(controls)}")
    lines.append(f"- C++ 额外提供类型（含枚举 / 配置 / 辅助数据类）：**{len(extra)}** 个")
    lines.append("")
    if missing:
        lines.append("## 缺口")
        lines.append("")
        lines.append("| WPF 控件 | 来源文件 |")
        lines.append("|---|---|")
        for name in missing:
            lines.append(f"| {name} | `{controls[name]}.cs` |")
        lines.append("")
    lines.append("## 已覆盖")
    lines.append("")
    lines.append("| WPF 控件 | 来源文件 | C++ 头文件 | Demo | 渲染测试 | 行为测试 |")
    lines.append("|---|---|---|---|---|---|")
    for name in covered:
        lines.append(
            f"| {name} | `{controls[name]}.cs` | `{cpp[name]}` | "
            f"{'✓' if name in demo_refs else '—'} | "
            f"{'✓' if name in widget_test_refs else '—'} | "
            f"{'✓' if name in behavior_test_refs else '—'} |"
        )
    lines.append("")
    lines.append("## 额外类型")
    lines.append("")
    lines.append(", ".join(f"`{name}`" for name in extra) if extra else "无。")
    lines.append("")
    lines.append("## 说明")
    lines.append("")
    lines.append("- ElPlus.QtCpp 为 Qt 6 C++17 原生自绘实现，令牌 / 语言 / 图标数据复用 `src/ElPlus.Qt/elqt/data`（由 `tools/elqt_export.py` 导出）。")
    lines.append("- 过滤列表与 WPF / Python ElQT 的 125 个对照控件一致；`ElHeader`、`ElInput`、`ElSidePanel` 等虽因过滤规则不在 125 表中，C++ 侧同样已实现并纳入渲染测试。")
    lines.append("- Demo 共 13 页（`src/ElPlus.QtCpp/demo/DemoPages.cpp`），另有独立浮层展示图（`overlay-showcase-*`）。")
    lines.append("- 复现验证：`dotnet` 与 CMake 说明见 `src/ElPlus.QtCpp/README.md`。")
    lines.append("")

    OUT.write_text("\n".join(lines), encoding="utf-8")
    print(
        f"WPF controls: {len(controls)}, C++ covered: {len(covered)}, "
        f"extra C++ types: {len(extra)}, demo: {len(demo_refs)}, widget tests: {len(widget_test_refs)}"
    )
    if missing:
        print("Missing C++ types:", ", ".join(missing))
    missing_demo = [name for name in names if name not in demo_refs]
    if missing_demo:
        print("Missing in DemoPages.cpp:", ", ".join(missing_demo))
    missing_tests = [name for name in names if name not in widget_test_refs]
    if missing_tests:
        print("Missing in test_widgets.cpp:", ", ".join(missing_tests))
    print(f"Wrote {OUT}")
    return 1 if (missing or missing_demo or missing_tests) else 0


if __name__ == "__main__":
    raise SystemExit(main())
