"""ElQT 导出完整性测试：``elqt.widgets.__all__`` 全部可解析且无重复。"""

from __future__ import annotations

import ast
import sys
import unittest

import _bootstrap as boot

app = boot.get_app()

import elqt.widgets as widgets


class ExportTests(unittest.TestCase):
    def test_all_exports_resolve(self):
        names = list(widgets.__all__)
        self.assertEqual(len(names), len(set(names)), "存在重复导出名")
        missing = [name for name in names if not hasattr(widgets, name)]
        self.assertEqual(missing, [], "导出缺失")
        for name in names:
            obj = getattr(widgets, name)
            self.assertTrue(isinstance(obj, type) or callable(obj), name)

    def test_key_widgets_exported(self):
        expected = {
            "ElButton",
            "ElInput",
            "ElSelect",
            "ElSelectV2",
            "ElForm",
            "ElTable",
            "ElTableRow",
            "ElTree",
            "ElDatePicker",
            "ElCascader",
            "ElTabs",
            "ElMenu",
            "ElPagination",
            "ElChart",
            "ElChartSeries",
            "ElPieChart",
            "ElPieSlice",
            "ElRadarChart",
            "ElRadarSeries",
            "ElMarkdown",
            "ElRichText",
            "ElChatStream",
            "ElImageCropper",
            "ElBattery",
            "ElSignal",
            "ElGauge",
            "ElLedLabel",
            "ElSplitter",
            "ElCommandPalette",
            "ElNotificationCenter",
        }
        missing = sorted(expected - set(widgets.__all__))
        self.assertEqual(missing, [], "关键控件未导出")


class DependencyGuardTests(unittest.TestCase):
    """零第三方依赖守卫：elqt 只允许 Python 标准库、PySide6 / shiboken6 与自身相对导入。"""

    def test_no_third_party_imports(self):
        root = boot.QT_SRC / "elqt"
        allowed = set(sys.stdlib_module_names) | {"PySide6", "shiboken6", "elqt"}
        offenders = []
        for path in sorted(root.rglob("*.py")):
            tree = ast.parse(path.read_text(encoding="utf-8"))
            for node in ast.walk(tree):
                modules = []
                if isinstance(node, ast.Import):
                    modules = [alias.name for alias in node.names]
                elif isinstance(node, ast.ImportFrom) and node.level == 0 and node.module:
                    modules = [node.module]
                for module in modules:
                    top = module.split(".")[0]
                    if top not in allowed:
                        offenders.append(f"{path.relative_to(root)}:{node.lineno}: {module}")
        self.assertEqual(offenders, [], "发现第三方依赖:" + " | ".join(offenders))


if __name__ == "__main__":
    unittest.main()
