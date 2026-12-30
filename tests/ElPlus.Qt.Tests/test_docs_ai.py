"""ElQT 图表、文档与 AI 场景组件测试。"""

from __future__ import annotations

import unittest

import _bootstrap as boot

app = boot.get_app()

from PySide6.QtCore import QEvent, QRectF, Qt
from PySide6.QtGui import QMouseEvent
from PySide6.QtWidgets import QVBoxLayout, QWidget

from elqt.widgets import (
    ElAgentPlan,
    ElAgentTree,
    ElApprovalCard,
    ElArtifactCard,
    ElChart,
    ElChartSeries,
    ElChatStream,
    ElCitationList,
    ElContextMeter,
    ElDiffView,
    ElInlineAiToolbar,
    ElMarkdown,
    ElModelPicker,
    ElPieChart,
    ElPieSlice,
    ElPromptComposer,
    ElRadarChart,
    ElRadarSeries,
    ElReasoningTrace,
    ElRichText,
    ElSuggestionChips,
    ElTerminalView,
    ElToolCallCard,
)


def _click(widget, x: float, y: float) -> None:
    event = QMouseEvent(
        QEvent.Type.MouseButtonRelease,
        QPointFCompat(x, y),
        Qt.MouseButton.LeftButton,
        Qt.MouseButton.NoButton,
        Qt.KeyboardModifier.NoModifier,
    )
    widget.mouseReleaseEvent(event)


from PySide6.QtCore import QPointF as QPointFCompat


class WidgetCase(unittest.TestCase):
    width = 720
    height = 760

    def setUp(self):
        boot.reset_app_state()
        self.win = QWidget()
        self.win.resize(self.width, self.height)
        self.layout = QVBoxLayout(self.win)

    def tearDown(self):
        self.win.close()
        self.win.deleteLater()
        boot.process_events(app, 4)

    def add(self, widget):
        self.layout.addWidget(widget)
        return widget

    def show(self):
        self.win.show()
        boot.process_events(app, 4)

    def renders(self, widget):
        self.show()
        pix = widget.grab()
        self.assertGreater(pix.width(), 0)
        self.assertGreater(pix.height(), 0)


class ChartTests(WidgetCase):
    def test_chart_series_lifecycle(self):
        chart = ElChart(
            [{"name": "销量", "data": [120, 200, 150]}, ElChartSeries("成本", [80, 110, 95])],
            categories=["Q1", "Q2", "Q3"],
            chart_type="Bar",
            title="季度对比",
        )
        self.add(chart)
        self.show()
        self.renders(chart)
        self.assertEqual(len(chart.series), 2)
        self.assertEqual(chart.chart_type, "Bar")
        self.assertEqual(chart.categories, ["Q1", "Q2", "Q3"])
        chart.add_series("利润", [40, 90, 55])
        self.assertEqual(len(chart.series), 3)
        chart.chart_type = "Line"
        chart.smooth = True
        chart.stack = True
        self.renders(chart)
        chart.set_data(["a", "b", "c"], [ElChartSeries("X", [5, 5, 5])])
        self.assertEqual(len(chart.series), 1)
        self.assertEqual(chart.categories, ["a", "b", "c"])
        chart.clear()
        self.assertEqual(chart.series, [])
        self.renders(chart)
        self.assertGreater(chart.sizeHint().width(), 0)

    def test_pie_and_radar(self):
        pie = ElPieChart(
            [ElPieSlice("A", 10), {"name": "B", "value": 20}],
            donut=True,
            center_text="合计",
            title="占比",
        )
        self.add(pie)
        self.show()
        self.renders(pie)
        self.assertEqual(len(pie.data), 2)
        self.assertTrue(pie.donut)
        self.assertEqual(pie.center_text, "合计")
        pie.add_slice("C", 5)
        self.assertEqual(len(pie.data), 3)
        pie.clear()
        self.assertEqual(pie.data, [])
        self.renders(pie)

        radar = ElRadarChart(
            ["性能", "成本", "易用", "生态"],
            series=[ElRadarSeries("方案 A", [80, 60, 90, 70])],
            title="方案对比",
        )
        self.add(radar)
        self.show()
        self.renders(radar)
        self.assertEqual(len(radar.indicators), 4)
        self.assertEqual(len(radar.series), 1)
        radar.clear()
        self.assertEqual(radar.series, [])
        self.renders(radar)


class DocumentTests(WidgetCase):
    def test_markdown_render_export_and_streaming(self):
        md = ElMarkdown(
            "# 标题\n\n这是 **加粗** 与 `code`\n\n- 一\n- 二\n\n[链接](https://example.com)",
            streaming=True,
            show_toolbar=True,
        )
        self.add(md)
        self.show()
        self.renders(md)
        html = md.export_html()
        self.assertIn("<h1", html)
        self.assertIn("<strong>", html)
        self.assertIn("<code>", html)
        self.assertIn("<ul>", html)
        self.assertIn('href="https://example.com"', html)
        md.append_text("\n\n追加段落")
        self.assertIn("追加段落", md.text)
        md.streaming = False
        md.show_toolbar = False
        self.renders(md)
        md.clear()
        self.assertEqual(md.text, "")

    def test_markdown_escapes_and_sanitizes_links(self):
        md = ElMarkdown('<script>alert(1)</script>\n\n[x](javascript:alert(1))')
        self.add(md)
        self.show()
        html = md.export_html()
        self.assertNotIn("<script>alert(1)</script>", html)
        self.assertNotIn("javascript:alert", html)

    def test_rich_text_formats_and_signals(self):
        rt = ElRichText("<b>你好</b>", placeholder="请输入", toolbar=True)
        self.add(rt)
        self.show()
        self.renders(rt)
        self.assertIn("你好", rt.plain_text)
        events = []
        rt.changed.connect(lambda: events.append(True))
        rt.set_text("纯文本")
        self.assertEqual(rt.text, "纯文本")
        rt.set_html("<i>斜体</i>")
        self.assertIn("斜体", rt.plain_text)
        rt.toggle_bold()
        rt.toggle_italic()
        rt.toggle_underline()
        rt.set_alignment("Center")
        rt.toggle_list("ul")
        rt.clear_format()
        self.assertTrue(events)
        rt.clear()
        self.assertEqual(rt.plain_text, "")
        self.renders(rt)


class AiConversationTests(WidgetCase):
    def test_chat_stream_composer_and_reasoning(self):
        chat = ElChatStream(
            [{"role": "user", "content": "你好"}, {"role": "assistant", "content": "你好！"}]
        )
        self.add(chat)
        self.show()
        self.renders(chat)
        self.assertEqual(len(chat.messages), 2)
        added = []
        chat.message_added.connect(lambda message: added.append(message["role"]))
        chat.add_message("user", "在吗")
        chat.append_chunk("正在")
        chat.append_chunk("处理")
        chat.finish_streaming()
        self.assertEqual(len(chat.messages), 3)
        self.assertTrue(added)
        chat.clear()
        self.assertEqual(chat.messages, [])

        composer = ElPromptComposer("写一段总结", placeholder="请输入", models=["gpt-4", "claude"])
        self.add(composer)
        submitted = []
        composer.submit.connect(lambda text: submitted.append(text))
        composer.submit_text()
        self.assertEqual(submitted, ["写一段总结"])
        composer.clear()
        self.assertEqual(composer.text, "")
        self.renders(composer)

        trace = ElReasoningTrace([{"title": "分析", "content": "先收集信息"}], expanded=True)
        self.add(trace)
        self.show()
        self.renders(trace)
        toggles = []
        trace.toggled.connect(lambda expanded: toggles.append(expanded))
        trace.add_step("验证", "核对结果")
        self.assertEqual(len(trace.steps), 2)
        trace.toggle()
        self.assertFalse(trace.expanded)
        trace.toggle()
        self.assertTrue(trace.expanded)
        self.assertEqual(toggles, [False, True])
        trace.streaming = True
        self.renders(trace)

    def test_tool_call_and_diff_view(self):
        card = ElToolCallCard(
            "search", arguments={"query": "ElPlus"}, result="找到 3 条", status="Success", expanded=True
        )
        self.add(card)
        self.show()
        self.renders(card)
        self.assertEqual(card.name, "search")
        self.assertEqual(card.status, "Success")
        card.toggle()
        self.assertFalse(card.expanded)
        card.set_result("新结果", "Error")
        self.assertEqual(card.result, "新结果")
        self.assertEqual(card.status, "Error")
        self.renders(card)

        diff = ElDiffView("a\nb\nc", "a\nB\nc\nd", filename="demo.py", language="python")
        self.add(diff)
        self.show()
        self.renders(diff)
        self.assertGreaterEqual(diff.added_count, 2)
        self.assertGreaterEqual(diff.removed_count, 1)
        self.assertTrue(any(line[0] == "add" for line in diff.diff_lines))
        self.assertTrue(any(line[0] == "del" for line in diff.diff_lines))
        diff.set_diff(["x"], ["y", "z"])
        self.assertEqual(diff.filename, "demo.py")

    def test_citation_artifact_plan_and_context(self):
        citations = ElCitationList(
            [
                {"title": "文档 A", "source": "docs/a.md", "snippet": "摘要 A"},
                {"title": "文档 B", "source": "docs/b.md", "snippet": "摘要 B"},
            ]
        )
        self.add(citations)
        self.show()
        self.renders(citations)
        self.assertEqual(len(citations.citations), 2)
        citations.add_citation(title="文档 C", source="docs/c.md", snippet="摘要 C")
        self.assertEqual(len(citations.citations), 3)
        citations.clear()
        self.assertEqual(citations.citations, [])

        artifact = ElArtifactCard(
            "季度报告",
            filename="report.pdf",
            artifact_type="PDF",
            size_bytes=2048,
            description="自动生成的季度报告",
            actions=[{"label": "下载", "name": "download"}],
        )
        self.add(artifact)
        self.show()
        self.renders(artifact)
        self.assertEqual(artifact.title, "季度报告")
        self.assertEqual(artifact.filename, "report.pdf")
        self.assertEqual(len(artifact.actions), 1)

        plan = ElAgentPlan(
            [{"title": "调研", "status": "Done"}, {"title": "实现", "status": "Running"}]
        )
        self.add(plan)
        self.show()
        self.renders(plan)
        self.assertEqual(len(plan.items), 2)
        changes = []
        plan.changed.connect(lambda: changes.append(True))
        self.assertTrue(plan.update_status(1, "Done"))
        self.assertEqual(plan.items[1]["status"], "Done")
        self.assertTrue(changes)

        meter = ElContextMeter(85000, 100000)
        self.add(meter)
        self.show()
        self.renders(meter)
        self.assertAlmostEqual(meter.ratio, 0.85)
        ratios = []
        meter.changed.connect(lambda value: ratios.append(value))
        meter.used = 96000
        self.assertAlmostEqual(meter.ratio, 0.96)
        self.assertEqual(ratios, [meter.ratio])

    def test_model_picker_suggestion_chips_toolbar(self):
        picker = ElModelPicker(["gpt-4", "claude"], value="gpt-4")
        self.add(picker)
        self.show()
        self.renders(picker)
        self.assertEqual(picker.value, "gpt-4")
        self.assertTrue(picker.display_text)
        changes = []
        picker.changed.connect(lambda model: changes.append(model))
        picker.open_dropdown()
        self.assertTrue(picker.is_dropdown_open)
        picker.close_dropdown()
        self.assertFalse(picker.is_dropdown_open)
        picker.set_value("claude")
        self.assertEqual(picker.value, "claude")
        self.assertEqual(changes, ["claude"])
        picker.set_models(["gpt-4o"])
        self.assertEqual(len(picker.models), 1)

        chips = ElSuggestionChips(["帮我总结", "写一段代码"], title="试试")
        self.add(chips)
        self.show()
        self.renders(chips)
        selected = []
        chips.selected.connect(lambda value: selected.append(value))
        layout = chips._layout(QRectF(0, 0, chips.width(), 200))
        rect = layout["rows"][0]["rect"]
        _click(chips, rect.center().x(), rect.center().y())
        self.assertEqual(selected, ["帮我总结"])
        chips.add_suggestion("翻译")
        self.assertEqual(len(chips.suggestions), 3)
        chips.clear()
        self.assertEqual(chips.suggestions, [])

        toolbar = ElInlineAiToolbar()
        self.add(toolbar)
        self.show()
        self.renders(toolbar)
        self.assertGreaterEqual(len(toolbar.actions), 1)
        actions = []
        toolbar.action.connect(lambda name: actions.append(name))
        toolbar.action.emit("translate")
        self.assertEqual(actions, ["translate"])
        toolbar.set_actions([{"label": "总结", "name": "summarize"}])
        self.renders(toolbar)

    def test_approval_terminal_and_agent_tree(self):
        approval = ElApprovalCard(
            "差旅报销",
            description="上海出差",
            requester="张三",
            amount=1200,
            status="Pending",
            details={"金额": "1200 元", "日期": "12-30"},
        )
        self.add(approval)
        self.show()
        self.renders(approval)
        results = []
        approval.approved.connect(lambda: results.append("approved"))
        approval.rejected.connect(lambda: results.append("rejected"))
        approval.decided.connect(lambda status: results.append(status))
        approval.approve()
        self.assertEqual(approval.status, "Approved")
        self.assertIn("approved", results)
        self.assertIn("Approved", results)
        approval.reject()  # 已决后不再改变
        self.assertEqual(approval.status, "Approved")

        terminal = ElTerminalView(title="终端")
        self.add(terminal)
        terminal.resize(400, 150)
        terminal.append_line("ls")
        terminal.append_line("error happened", stream="stderr")
        terminal.append_text("output")
        self.assertEqual(len(terminal.lines), 3)
        self.assertIn("error happened", terminal.text)
        self.show()
        self.renders(terminal)
        terminal.clear()
        self.assertEqual(terminal.lines, [])

        tree = ElAgentTree(
            [
                {
                    "id": "root",
                    "name": "主代理",
                    "status": "Running",
                    "model": "gpt-4",
                    "tokens": 1200,
                    "children": [
                        {"id": "child", "name": "检索代理", "status": "Done", "model": "gpt-4o-mini"}
                    ],
                }
            ],
            title="代理树",
        )
        self.add(tree)
        self.show()
        self.renders(tree)
        self.assertEqual(len(tree.agents), 1)
        self.assertEqual(len(tree.agents[0]["children"]), 1)
        selected = []
        tree.agent_selected.connect(lambda path: selected.append(tuple(path)))
        self.assertEqual(len(tree._row_layout), 2)
        row = tree._row_layout[1]
        rect = row["row_rect"]
        _click(tree, rect.center().x(), rect.center().y())
        self.assertEqual(tree.selected_agent, (0, 0))
        self.assertEqual(selected[-1], (0, 0))
        tree.collapse_all()
        tree._row_layout = []
        self.assertEqual(len(tree._visible_rows()), 1)
        tree.expand_all()
        self.assertEqual(len(tree._visible_rows()), 2)
        tree.toggle_path([0])
        self.assertEqual(len(tree._visible_rows()), 1)


if __name__ == "__main__":
    unittest.main()
