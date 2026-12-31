"""生成 ElPlus.QtCpp 与 WPF 控件覆盖对照表（docs/COVERAGE-QTCPP.md）。

用法（仓库根目录）：python -X utf8 tools/elqt_cpp_coverage.py
数据来源：
- WPF：src/ElPlus.Wpf/Controls/El*.cs 中的 public class / record / struct 名称（El*），
  过滤规则与 tools/elqt_coverage.py 保持一致（按基类判定真实控件，排除 10 个模型 / 静态服务），
  得到 121 个对照控件。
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
    r"^public\s+(?:sealed\s+|abstract\s+|static\s+|partial\s+)*(?:class|record|struct)\s+(El[A-Za-z0-9_]+)([^{;\n]*)",
    re.M,
)
_CPP_TYPE = re.compile(r"^\s*(?:class|struct|enum\s+class)\s+(El[A-Za-z0-9_]+)", re.M)


def wpf_types() -> tuple[dict[str, str], dict[str, str]]:
    """返回 (控件类型, 非控件额外类型)，按声明基类判定，规则与 elqt_coverage.py 一致。"""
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


def test_function_count() -> int:
    total = 0
    for path in (CPP_TEST_WIDGETS.parent / "test_core.cpp", CPP_TEST_WIDGETS, CPP_TEST_BEHAVIOR):
        text = path.read_text(encoding="utf-8")
        for name in re.findall(r"void\s+Test\w+::(\w+)\s*\(", text):
            if name not in ("initTestCase", "cleanupTestCase", "init", "cleanup"):
                total += 1
    return total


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
    controls, wpf_extras = wpf_types()
    names = list(controls)
    cpp = cpp_types()
    demo_refs = referenced_names(CPP_DEMO, names)
    widget_test_refs = referenced_names(CPP_TEST_WIDGETS, names)
    behavior_test_refs = referenced_names(CPP_TEST_BEHAVIOR, names)
    test_funcs = test_function_count()

    covered = [name for name in names if name in cpp]
    missing = [name for name in names if name not in cpp]
    extra = [name for name in cpp if name not in controls]

    lines: list[str] = []
    lines.append("# ElPlus.QtCpp 与 WPF 控件覆盖对照")
    lines.append("")
    lines.append("> 本文件由 `python -X utf8 tools/elqt_cpp_coverage.py` 生成，请勿手工修改。")
    lines.append("")
    lines.append(f"- WPF 对照控件（按基类判定真实控件，规则同 docs/COVERAGE.md）：**{len(controls)}**")
    lines.append(f"- WPF 非控件类型（模型 / 静态服务 / 事件参数，单列不计入控件表）：**{len(wpf_extras)}** 个")
    lines.append(f"- ElPlus.QtCpp 同名类 / 枚举：**{len(covered)}**（{len(covered) * 100 // max(1, len(controls))}%）")
    lines.append(f"- Demo 页面显式覆盖：**{len(demo_refs)}** / {len(controls)}")
    lines.append(f"- 渲染测试工厂覆盖：**{len(widget_test_refs)}** / {len(controls)}")
    lines.append(f"- 行为测试引用：**{len(behavior_test_refs)}** / {len(controls)}")
    lines.append(f"- C++ 额外提供类型（含枚举 / 配置 / 辅助数据类）：**{len(extra)}** 个")
    lines.append(f"- 测试函数：**{test_funcs}** 个（QtTest 汇总含每套 `initTestCase` / `cleanupTestCase` 共 {test_funcs + 6} 项）")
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
    lines.append("- 对照控件按基类判定真实控件（121 个），与 WPF / Python ElQT 口径一致；`ElHeader`、`ElInput`、`ElSidePanel` 等均为真实控件并已纳入统计与渲染测试。")
    lines.append("- “同名类 / 枚举”反映类型存在与渲染覆盖；行为覆盖见 `行为测试引用` 列，不等同于逐属性行为等价。")
    lines.append("- Demo 共 24 页（`src/ElPlus.QtCpp/demo/DemoPages.cpp`），另有独立浮层展示图（`overlay-showcase-*`）。")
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
