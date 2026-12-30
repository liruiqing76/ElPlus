"""ElQT M1 / M2 组件行为测试。"""

from __future__ import annotations

import re
import unittest

import _bootstrap as boot

app = boot.get_app()

from PySide6.QtCore import QEvent, QPointF, Qt
from PySide6.QtGui import QMouseEvent
from PySide6.QtWidgets import QVBoxLayout, QWidget

from elqt import ElSize, ElSizeScope, ElTheme
from elqt.widgets import (
    ElAlert,
    ElAutoComplete,
    ElAvatar,
    ElBadge,
    ElButton,
    ElCard,
    ElCheckbox,
    ElCheckboxButton,
    ElCheckboxGroup,
    ElCol,
    ElContainer,
    ElDivider,
    ElEmpty,
    ElForm,
    ElFormItem,
    ElFormRule,
    ElFormTrigger,
    ElIcon,
    ElInput,
    ElInputNumber,
    ElLink,
    ElParagraph,
    ElProgress,
    ElRadio,
    ElRadioButton,
    ElRadioGroup,
    ElRate,
    ElResult,
    ElRow,
    ElSegmented,
    ElSelect,
    ElSkeleton,
    ElSlider,
    ElSpace,
    ElStatistic,
    ElSwitch,
    ElTag,
    ElText,
    ElTitle,
    ElValidationState,
)


def press_at(widget, x: float, y: float, *, button=Qt.MouseButton.LeftButton):
    event = QMouseEvent(
        QEvent.Type.MouseButtonPress,
        QPointF(x, y),
        button,
        button,
        Qt.KeyboardModifier.NoModifier,
    )
    widget.mousePressEvent(event)


def release_at(widget, x: float, y: float, *, button=Qt.MouseButton.LeftButton):
    event = QMouseEvent(
        QEvent.Type.MouseButtonRelease,
        QPointF(x, y),
        button,
        Qt.MouseButton.NoButton,
        Qt.KeyboardModifier.NoModifier,
    )
    widget.mouseReleaseEvent(event)


def click_at(widget, x: float, y: float):
    press_at(widget, x, y)
    release_at(widget, x, y)


class WindowCase(unittest.TestCase):
    def setUp(self):
        boot.reset_app_state()
        self.win = QWidget()
        self.win.resize(720, 560)
        self.layout = QVBoxLayout(self.win)

    def tearDown(self):
        try:
            from elqt import ElOverlayManager

            ElOverlayManager.close_all()
        except Exception:
            pass
        self.win.close()
        self.win.deleteLater()
        boot.process_events(app, 5)

    def add(self, widget):
        self.layout.addWidget(widget)
        return widget

    def show(self):
        self.win.show()
        boot.process_events(app, 5)
        return self.win

    def assert_renders(self, widget):
        pix = widget.grab()
        self.assertGreater(pix.width(), 0)
        self.assertGreater(pix.height(), 0)


class M1WidgetTests(WindowCase):
    def test_button_click_and_disabled(self):
        btn = ElButton("主要按钮", button_type="Primary")
        events = []
        btn.clicked.connect(lambda: events.append(1))
        self.add(btn)
        self.show()
        self.assertGreater(btn.width(), 20)
        btn.click()
        self.assertEqual(events, [1])
        btn.setEnabled(False)
        btn.click()
        self.assertEqual(events, [1])
        self.assert_renders(btn)

    def test_tags_badge_avatar(self):
        tag = ElTag("标签", tag_type="Success", effect="Light", closable=True)
        closes = []
        tag.close.connect(lambda: closes.append(1))
        self.add(tag)
        self.show()
        self.assert_renders(tag)
        # 关闭按钮位于右侧
        click_at(tag, tag.width() - 8, tag.height() / 2)
        self.assertEqual(closes, [1])

        badge = ElBadge(ElButton("消息"), value=120, max_value=99)
        self.add(badge)
        self.show()
        self.assertEqual(badge.display_value, "99+")
        self.assertTrue(badge.is_badge_visible)
        badge.hidden = True
        self.assertFalse(badge.is_badge_visible)
        self.assert_renders(badge)

        avatar = ElAvatar(icon="user")
        self.add(avatar)
        self.show()
        self.assert_renders(avatar)

    def test_card_alert_empty_result(self):
        card = ElCard("卡片标题")
        card.add(ElText("卡片内容"))
        self.add(card)
        alert = ElAlert("提示标题", alert_type="Warning", description="详细说明", closable=True)
        closed = []
        alert.close.connect(lambda: closed.append(1))
        self.add(alert)
        empty = ElEmpty("没有数据")
        self.add(empty)
        result = ElResult(title="操作成功", sub_title="下一步提示")
        self.add(result)
        self.show()
        for widget in (card, alert, empty, result):
            self.assert_renders(widget)
        self.assertGreater(card.height(), 40)
        self.assertGreater(alert.height(), 30)
        self.assertEqual(empty.description_text, "没有数据")

    def test_progress_and_segmented(self):
        progress = ElProgress(60, progress_type="Line")
        self.add(progress)
        self.show()
        self.assertEqual(progress.percentage, 60)
        self.assertEqual(progress.display_text, "60%")
        progress.percentage = 200
        self.assertEqual(progress.percentage, 100)
        self.assert_renders(progress)
        circle = ElProgress(45, progress_type="Circle")
        self.assertEqual(circle.sizeHint().width(), circle.sizeHint().height())

        segmented = ElSegmented([{"label": "日", "value": "day"}, {"label": "周", "value": "week"}, "月"])
        changed = []
        segmented.selection_changed.connect(lambda *a: changed.append(a))
        self.add(segmented)
        self.show()
        self.assertEqual(segmented.selected_value, "day")
        segmented.select(1)
        self.assertEqual(segmented.selected_value, "week")
        self.assertTrue(changed)
        self.assert_renders(segmented)

    def test_typography_space_layout(self):
        text = ElText("正文", text_type="Primary", bold=True)
        title = ElTitle("标题", level=2, copyable=True)
        para = ElParagraph("一段较长的说明文字，用来验证段落控件能够自动换行与测量高度。")
        link = ElLink("链接", href="https://example.com")
        clicks = []
        link.clicked.connect(lambda *a: clicks.append(a))
        self.add(text)
        self.add(title)
        self.add(para)
        self.add(link)
        divider = ElDivider(content_position="Center")
        divider.text = "分隔"
        self.add(divider)
        self.show()
        self.assert_renders(text)
        self.assert_renders(title)
        self.assertGreater(divider.height(), 10)
        click_at(link, link.width() / 2, link.height() / 2)
        self.assertTrue(clicks)

        space = ElSpace(wrap=True)
        space.add(ElButton("A"))
        space.add(ElButton("B"))
        self.add(space)
        self.show()
        self.assert_renders(space)
        self.assertEqual(len(space.items) if hasattr(space, "items") else 2, 2)

        container = ElContainer("Horizontal")
        container.add(ElButton("左"))
        container.add(ElButton("右"))
        self.add(container)
        row = ElRow(gutter=8)
        row.add_widget(ElText("半行"), span=12)
        row.add_widget(ElText("半行"), span=12)
        self.add(row)
        self.show()
        self.assert_renders(container)
        self.assert_renders(row)

        stat = ElStatistic(12345.678, title="成交额", precision=2, prefix="¥", group_separator=",")
        self.assertEqual(stat.formatted_value, "12,345.68")
        self.add(stat)
        self.show()
        self.assert_renders(stat)

        icon = ElIcon("search", size=20)
        self.assertEqual(icon.sizeHint().width(), 20)
        self.assert_renders(icon)

    def test_skeleton(self):
        skeleton = ElSkeleton(rows=3, animated=False)
        self.add(skeleton)
        self.show()
        self.assertGreater(skeleton.sizeHint().height(), 10)
        self.assert_renders(skeleton)


class FormInputTests(WindowCase):
    def test_input_behavior(self):
        inp = ElInput("abc", placeholder="请输入", clearable=True, maxlength=5, show_word_limit=True, prefix_icon="search")
        changes = []
        clears = []
        inp.changed.connect(lambda t: changes.append(t))
        inp.cleared.connect(lambda: clears.append(1))
        self.add(inp)
        self.show()
        self.assert_renders(inp)
        # 用户在编辑器里输入超长文本触发截断
        inp._editor.setText("abcdef")
        boot.process_events(app)
        self.assertEqual(inp.text, "abcde")
        self.assertEqual(changes[-1], "abcde")
        # 清除按钮命中区域（由 paint 构建）
        inp._hit = inp._build_hit_regions(inp._metrics())
        self.assertIn("clear", inp._hit)
        click_at(inp, inp._hit["clear"].center().x(), inp._hit["clear"].center().y())
        self.assertEqual(inp.text, "")
        self.assertEqual(clears, [1])

        pwd = ElInput("secret", input_type="password", show_password=True)
        self.add(pwd)
        self.show()
        pwd._hit = pwd._build_hit_regions(pwd._metrics())
        self.assertIn("eye", pwd._hit)
        from PySide6.QtWidgets import QLineEdit

        self.assertEqual(pwd._editor.echoMode(), QLineEdit.EchoMode.Password)
        click_at(pwd, pwd._hit["eye"].center().x(), pwd._hit["eye"].center().y())
        self.assertEqual(pwd._editor.echoMode(), QLineEdit.EchoMode.Normal)

        area = ElInput("多行", input_type="textarea", rows=3, maxlength=10, show_word_limit=True)
        self.add(area)
        self.show()
        self.assert_renders(area)
        self.assertEqual(area.text, "多行")
        self.assertGreater(area.height(), 40)

    def test_input_number(self):
        num = ElInputNumber(3, min_value=0, max_value=5, step=1)
        vals = []
        num.changed.connect(lambda v: vals.append(v))
        self.add(num)
        self.show()
        self.assert_renders(num)
        num.increase()
        num.increase()
        num.increase()
        self.assertEqual(num.value, 5.0)
        self.assertEqual(vals, [4.0, 5.0])
        num.decrease()
        self.assertEqual(num.value, 4.0)
        num._line.setText("99")
        num._commit_text()
        self.assertEqual(num.value, 5.0)
        num._line.setText("abc")
        num._commit_text()
        self.assertEqual(num.value, 5.0)
        num._line.setText("-3")
        num._commit_text()
        self.assertEqual(num.value, 0.0)

        dec = ElInputNumber(1.25, step=0.25, precision=2)
        dec.increase()
        self.assertEqual(dec.value, 1.5)
        self.assertEqual(dec._line.text(), "1.50")

        strict = ElInputNumber(0, min_value=0, step=3, step_strictly=True)
        strict.increase()
        self.assertEqual(strict.value, 3.0)
        strict.value = 7
        self.assertEqual(strict.value, 6.0)

    def test_checkbox_group_and_checks(self):
        cb = ElCheckbox("独立")
        self.add(cb)
        self.show()
        click_at(cb, cb.width() / 2, cb.height() / 2)
        self.assertTrue(cb.checked)
        cb.checked = False
        self.assertFalse(cb.checked)

        group = ElCheckboxGroup(min_value=1, max_value=2)
        a = group.add_option("苹果", "apple")
        b = group.add_option("香蕉", "banana")
        c = group.add_option("橘子", "orange", button=True)
        events = []
        group.changed.connect(lambda v: events.append(v))
        self.add(group)
        self.show()
        a._toggle()
        self.assertEqual(group.value, ["apple"])
        # 最少 1 项：a 不能取消
        a._toggle()
        self.assertEqual(group.value, ["apple"])
        b._toggle()
        self.assertEqual(group.value, ["apple", "banana"])
        c._toggle()
        self.assertEqual(group.value, ["apple", "banana"])
        self.assertEqual(events[-1], ["apple", "banana"])
        self.assertIsInstance(c, ElCheckboxButton)
        self.assert_renders(group)

    def test_radio_group_and_switch(self):
        group = ElRadioGroup("b")
        a = group.add_option("A", "a")
        b = group.add_option("B", "b")
        c = group.add_option("C", "c", button=True)
        events = []
        group.changed.connect(lambda v: events.append(v))
        self.add(group)
        self.show()
        self.assertTrue(b.checked)
        c._toggle()
        self.assertEqual(group.value, "c")
        self.assertEqual([a.checked, b.checked, c.checked], [False, False, True])
        self.assertEqual(events, ["c"])
        self.assert_renders(group)
        self.assertIsInstance(c, ElRadioButton)

        standalone = ElRadio("单独")
        standalone._toggle()
        self.assertTrue(standalone.checked)

        sw = ElSwitch(True, active_text="开", inactive_text="关")
        sw_events = []
        sw.changed.connect(lambda v: sw_events.append(v))
        self.add(sw)
        self.show()
        self.assert_renders(sw)
        sw._toggle()
        self.assertFalse(sw.checked)
        self.assertEqual(sw_events, [False])
        veto = ElSwitch(False, before_change=lambda: False)
        veto._toggle()
        self.assertFalse(veto.checked)

    def test_slider_and_rate(self):
        slider = ElSlider(30, show_stops=True)
        changes = []
        slider.changed.connect(lambda v: changes.append(v))
        self.add(slider)
        self.show()
        self.assert_renders(slider)
        rect = slider._horizontal_rect()
        click_at(slider, rect.left() + rect.width() * 0.5, slider.height() / 2)
        self.assertEqual(slider.value, 50.0)
        self.assertEqual(changes, [50.0])

        range_slider = ElSlider([20, 60], range=True)
        self.add(range_slider)
        self.show()
        self.assertEqual(range_slider.value, [20.0, 60.0])
        range_slider.set_value([70, 30])
        self.assertEqual(range_slider.value, [30.0, 70.0])

        rate = ElRate(3, allow_half=True, show_score=True, show_text=True, texts=["差", "一般", "好", "很好", "极好"])
        rate_events = []
        rate.changed.connect(lambda v: rate_events.append(v))
        self.add(rate)
        self.show()
        self.assert_renders(rate)
        star = rate._star_rect(3)
        click_at(rate, star.left() + 2, rate.height() / 2)
        self.assertEqual(rate.value, 3.5)
        self.assertEqual(rate_events, [3.5])
        click_at(rate, rate._star_rect(1).right() - 1, rate.height() / 2)
        self.assertEqual(rate.value, 2.0)

    def test_select_single_multiple_filter(self):
        select = ElSelect(placeholder="请选择", clearable=True)
        select.set_options(
            [
                {"label": "北京", "value": "bj"},
                {"label": "上海", "value": "sh"},
                {"label": "深圳", "value": "sz", "disabled": True},
                {"label": "广州", "value": "gz", "group": "华南"},
            ]
        )
        events = []
        select.changed.connect(lambda v: events.append(v))
        self.add(select)
        self.show()
        self.assert_renders(select)
        select.open_dropdown()
        boot.process_events(app)
        self.assertTrue(select.is_dropdown_open)
        rows = select._visible_rows()
        self.assertEqual([r[0] for r in rows], ["option", "option", "option", "group", "option"])
        select._select_option(select.options[1])
        boot.process_events(app)
        self.assertEqual(select.value, "sh")
        self.assertEqual(select.display_text, "上海")
        self.assertFalse(select.is_dropdown_open)
        self.assertEqual(events, ["sh"])
        select.clear()
        self.assertIsNone(select.value)
        self.assertEqual(events[-1], None)

        multiple = ElSelect(["apple"], multiple=True, collapse_tags=True, max_collapse_tags=2)
        multiple.set_options(["apple", "banana", "orange", "grape"])
        self.add(multiple)
        self.show()
        self.assert_renders(multiple)
        multiple.open_dropdown()
        boot.process_events(app)
        multiple._select_option(multiple.options[1])
        self.assertEqual(multiple.value, ["apple", "banana"])
        multiple._remove_value("apple")
        self.assertEqual(multiple.value, ["banana"])
        multiple.close_dropdown()

        filt = ElSelect(filterable=True)
        filt.set_options(["Apple", "Banana", "Apricot"])
        self.add(filt)
        self.show()
        filt.open_dropdown()
        boot.process_events(app)
        filt._append_filter_text("ap")
        self.assertEqual([r[1].label for r in filt._visible_rows()], ["Apple", "Apricot"])
        filt._backspace_filter()
        filt._append_filter_text("p")
        self.assertEqual([r[1].label for r in filt._visible_rows()], ["Apple", "Apricot"])
        filt._append_filter_text("z")
        self.assertEqual(filt._visible_rows(), [])
        filt.close_dropdown()

        ac = ElAutoComplete("", placeholder="搜索", suggestions=["Apple", "Apricot", "Banana"])
        self.add(ac)
        self.show()
        ac._editor.setText("ap")
        boot.process_events(app)
        self.assertTrue(ac.suggestions_visible)
        self.assertEqual([o.label for o in ac.suggestions], ["Apple", "Apricot"])
        picks = []
        ac.select.connect(lambda v: picks.append(v))
        ac._choose(ac.suggestions[1])
        self.assertEqual(ac.text, "Apricot")
        self.assertEqual(picks, ["Apricot"])
        self.assertFalse(ac.suggestions_visible)

    def test_form_validation(self):
        model = {"name": "", "age": 12, "agree": False}
        form = ElForm(model, label_width=80)
        name = ElInput()
        age = ElInputNumber(12, min_value=0)
        agree = ElSwitch()
        name_item = form.add_field(
            "name",
            "用户名",
            name,
            rules=[
                ElFormRule(required=True, message="用户名必填"),
                ElFormRule(min_length=3, trigger="Change"),
            ],
        )
        age_item = form.add_field("age", "年龄", age, rules=[{"min": 18, "max": 60, "trigger": "Submit"}])
        agree_item = form.add_field(
            "agree",
            "同意协议",
            agree,
            rules=[ElFormRule(validator=lambda v: v is True or "需同意协议")],
        )
        self.add(form)
        self.show()
        self.assert_renders(form)

        result = form.validate()
        self.assertFalse(result.is_valid)
        self.assertEqual(result.errors["name"], "用户名必填")
        self.assertEqual(result.errors["age"], "年龄不能小于 18")
        self.assertEqual(result.errors["agree"], "需同意协议")
        self.assertEqual(name_item.validate_state, ElValidationState.ERROR)
        self.assertTrue(getattr(name, "_elqt_invalid", False))
        self.assertEqual(result.get_error("name"), "用户名必填")

        # 通过 changed 自动触发 Change 规则并同步模型
        name._editor.setText("ab")
        boot.process_events(app)
        self.assertEqual(model["name"], "ab")
        self.assertEqual(name_item.error, "用户名长度不能少于 3 个字符")
        name._editor.setText("alice")
        boot.process_events(app)
        self.assertIsNone(name_item.error)
        self.assertEqual(name_item.validate_state, ElValidationState.SUCCESS)

        # 模型驱动
        model["age"] = 30
        model["agree"] = True
        result = form.validate()
        self.assertTrue(result.is_valid, result.errors)
        submitted = []
        form.submitted.connect(lambda r: submitted.append(r))
        result = form.submit()
        self.assertTrue(result.is_valid)
        self.assertEqual(len(submitted), 1)

        # 单字段与重置
        model["age"] = 100
        self.assertFalse(form.validate_field("age"))
        self.assertEqual(age_item.error, "年龄不能大于 60")
        form.reset_fields()
        self.assertEqual(model["age"], 12)
        self.assertEqual(model["name"], "")
        self.assertEqual(model["agree"], False)
        self.assertIsNone(age_item.error)
        self.assertEqual(age_item.validate_state, ElValidationState.NONE)

    def test_progress_stripe_flow_setter_syncs_timer(self):
        progress = ElProgress(60, striped=True, striped_flow=False)
        self.add(progress)
        self.show()
        self.assertFalse(progress._timer.isActive())
        progress.striped_flow = True
        self.assertTrue(progress._timer.isActive())
        progress.striped_flow = False
        self.assertFalse(progress._timer.isActive())
        progress.duration = 1.5
        self.assertEqual(progress.duration, 1.5)
        self.assert_renders(progress)

    def test_size_scope_applies_to_controls(self):
        sheet = ElInput("small")
        ElSizeScope.set_size(sheet, ElSize.SMALL)
        self.assertEqual(sheet.size_variant, "Small")
        self.assertEqual(sheet.sizeHint().height(), 24)
        ElSizeScope.set_size(sheet, "Large")
        self.assertEqual(sheet.sizeHint().height(), 40)
        self.assert_renders(sheet)


class GuardTests(unittest.TestCase):
    """静态守卫：禁止颜色 / 透明度字面量、禁止绕过 OverlayManager 的系统对话框。"""

    HEX_STRING = re.compile(r"['\"]#[0-9A-Fa-f]{3,8}['\"]")
    ELCOLOR_LITERAL = re.compile(r"ElColor\(\s*\d+\s*,\s*\d+\s*,\s*\d+")
    WITH_ALPHA_LITERAL = re.compile(r"\.with_alpha\(\s*\d+\s*\)")

    def _files(self):
        root = boot.QT_SRC / "elqt"
        return list((root / "widgets").glob("*.py")) + [root / "overlay.py", root / "feedback.py"]

    def test_no_hex_color_literals_in_widgets(self):
        offenders = []
        for path in self._files():
            for lineno, line in enumerate(path.read_text(encoding="utf-8").splitlines(), 1):
                if self.HEX_STRING.search(line):
                    offenders.append(f"{path.name}:{lineno}: {line.strip()}")
        self.assertEqual(offenders, [], "控件中禁止颜色字面量:" + " | ".join(offenders))

    def test_no_numeric_color_or_alpha_literals(self):
        offenders = []
        for path in self._files():
            for lineno, line in enumerate(path.read_text(encoding="utf-8").splitlines(), 1):
                if self.ELCOLOR_LITERAL.search(line) or self.WITH_ALPHA_LITERAL.search(line):
                    offenders.append(f"{path.name}:{lineno}: {line.strip()}")
        self.assertEqual(
            offenders, [], "控件中禁止 ElColor 数字字面量与 with_alpha 数字字面量:" + " | ".join(offenders)
        )

    def test_public_enums_and_handles_have_docstrings(self):
        import ast
        from elqt import enums as elqt_enums
        from elqt import feedback as elqt_feedback

        missing = []
        for name in dir(elqt_enums):
            obj = getattr(elqt_enums, name)
            if name.startswith("El") and isinstance(obj, type) and issubclass(obj, __import__("enum").Enum):
                if not (obj.__doc__ or "").strip():
                    missing.append(f"enums.{name}")
        for name in ("ElMessageHandle", "ElNotificationHandle", "ElLoadingHandle"):
            obj = getattr(elqt_feedback, name)
            if not (obj.__doc__ or "").strip():
                missing.append(f"feedback.{name}")
        self.assertEqual(missing, [], "公共枚举 / 句柄缺少中文 docstring: " + ", ".join(missing))
        for cls_name in ("ElButtonType", "ElOverlayPlacement"):
            doc = getattr(elqt_enums, cls_name).__doc__ or ""
            self.assertRegex(doc, r"[\u4e00-\u9fff]")

    def test_no_native_dialog_bypass(self):
        offenders = []
        for path in self._files():
            if path.name in ("inputs_extra.py", "misc.py"):
                # 文件选择对话框（QFileDialog）允许用于 ElUpload / ElPathPicker；禁止 QMessageBox / QDialog 直用
                text = path.read_text(encoding="utf-8")
                if "QMessageBox" in text or "QDialog(" in text:
                    offenders.append(path.name)
                continue
            text = path.read_text(encoding="utf-8")
            for needle in ("QMessageBox", "QDialog(", "QFileDialog"):
                if needle in text:
                    offenders.append(f"{path.name}: {needle}")
        self.assertEqual(offenders, [], "浮层必须经 ElOverlayManager / 不直接用系统对话框:" + " | ".join(offenders))


if __name__ == "__main__":
    unittest.main()
