"""ElQT M4 复杂录入与工业小件测试。

覆盖：DatePicker / TimePicker / TimeSelect / Calendar、
Cascader / TreeSelect / Upload / Transfer / ColorPicker / InputTag、
Battery / Signal / LedLabel / Gauge。
"""

from __future__ import annotations

import datetime as dt
import unittest

import _bootstrap as boot

app = boot.get_app()

from PySide6.QtGui import QKeyEvent
from PySide6.QtCore import QEvent, Qt
from PySide6.QtWidgets import QHBoxLayout, QVBoxLayout, QWidget

from elqt import ElTheme
from elqt.widgets import (
    ElBattery,
    ElCalendar,
    ElCascader,
    ElColorPicker,
    ElDatePicker,
    ElDateShortcut,
    ElGauge,
    ElInputTag,
    ElLedLabel,
    ElSignal,
    ElTimePicker,
    ElTimeSelect,
    ElTransfer,
    ElTreeSelect,
    ElUpload,
    ElUploadFile,
)


class WidgetCase(unittest.TestCase):
    width = 640
    height = 680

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
        self.assertFalse(pix.isNull())


class DatePickerTests(WidgetCase):
    def test_single_value_display_and_clear(self):
        picker = ElDatePicker(dt.date(2026, 12, 30))
        self.add(picker)
        self.show()
        self.assertEqual(picker.value, dt.date(2026, 12, 30))
        self.assertTrue(picker.has_value)
        self.assertEqual(picker.display_text, "2026-12-30")
        self.assertEqual(picker.formatted_value(), "2026-12-30")
        events = []
        picker.cleared.connect(lambda: events.append("cleared"))
        picker.changed.connect(lambda v: events.append(("changed", v)))
        picker.clear()
        self.assertFalse(picker.has_value)
        self.assertEqual(events[0], "cleared")
        self.assertEqual(events[1], ("changed", None))
        # 程序赋值不触发 changed
        picker.set_value(dt.date(2027, 1, 2))
        self.assertEqual(len(events), 2)
        self.assertEqual(picker.display_text, "2027-01-02")

    def test_panel_click_selects_date_and_closes(self):
        picker = ElDatePicker(dt.date(2026, 12, 1))
        self.add(picker)
        self.show()
        changes = []
        picker.changed.connect(lambda v: changes.append(v))
        picker.open_panel()
        self.assertTrue(picker.is_panel_open)
        panel = picker._ensure_panel()
        panel._click_date(dt.date(2026, 12, 18))
        self.assertEqual(picker.value, dt.date(2026, 12, 18))
        self.assertEqual(changes, [dt.date(2026, 12, 18)])
        self.assertFalse(picker.is_panel_open)

    def test_range_selection_and_reversed_order(self):
        picker = ElDatePicker(picker_type="DateRange")
        self.add(picker)
        self.show()
        self.assertEqual(picker.display_text, "")
        picker.open_panel()
        panel = picker._ensure_panel()
        panel._click_date(dt.date(2026, 12, 20))
        self.assertTrue(picker.is_panel_open)
        panel._click_date(dt.date(2026, 12, 5))
        self.assertEqual(picker.value, (dt.date(2026, 12, 5), dt.date(2026, 12, 20)))
        self.assertEqual(picker.end_value, dt.date(2026, 12, 20))
        self.assertEqual(picker.display_text, "2026-12-05 - 2026-12-20")

    def test_disabled_date_and_shortcut(self):
        blocked = dt.date(2026, 12, 10)
        today = dt.date.today()
        picker = ElDatePicker(
            dt.date(2026, 12, 1),
            disabled_date=lambda day: day == blocked,
            shortcuts=[
                ElDateShortcut("今天", lambda now: now),
                ("昨天", lambda now: now - dt.timedelta(days=1)),
            ],
        )
        self.add(picker)
        self.show()
        self.assertEqual(len(picker.shortcuts), 2)
        picker.open_panel()
        panel = picker._ensure_panel()
        panel._click_date(blocked)
        self.assertEqual(picker.value, dt.date(2026, 12, 1))
        panel._click_shortcut(picker.shortcuts[1])
        self.assertEqual(picker.value, today - dt.timedelta(days=1))

    def test_datetime_and_month_formats(self):
        picker = ElDatePicker(
            dt.datetime(2026, 12, 30, 8, 15, 30), picker_type="DateTime"
        )
        self.add(picker)
        self.show()
        self.assertIn("08:15:30", picker.display_text)
        month = ElDatePicker(dt.date(2026, 12, 1), picker_type="Month")
        self.assertEqual(month.display_text, "2026-12")
        year = ElDatePicker(dt.date(2019, 1, 1), picker_type="Year")
        self.assertEqual(year.display_text, "2019")
        self.add(month)
        self.add(year)
        self.renders(picker)


class TimeAndCalendarTests(WidgetCase):
    def test_time_picker_panel_commit_and_keyboard(self):
        picker = ElTimePicker("12:30:00")
        self.add(picker)
        self.show()
        self.assertEqual(picker.string_value, "12:30:00")
        self.assertEqual(picker.value, dt.time(12, 30, 0))
        changes = []
        picker.changed.connect(lambda v: changes.append(v))
        picker.open_panel()
        self.assertTrue(picker.is_panel_open)
        panel = picker._ensure_panel()
        panel._set_selected_index(0, 8)
        panel._set_selected_index(1, 5)
        key = QKeyEvent(QEvent.Type.KeyPress, Qt.Key.Key_Return, Qt.KeyboardModifier.NoModifier)
        panel.keyPressEvent(key)
        self.assertEqual(picker.value, dt.time(8, 5, 0))
        self.assertTrue(changes)
        self.assertFalse(picker.is_panel_open)

    def test_time_picker_clear(self):
        picker = ElTimePicker("09:00:00", clearable=True)
        self.add(picker)
        self.show()
        events = []
        picker.cleared.connect(lambda: events.append("cleared"))
        picker.clear()
        self.assertFalse(picker.has_value)
        self.assertEqual(events, ["cleared"])

    def test_time_select_options_and_dropdown(self):
        widget = ElTimeSelect("09:30")
        self.add(widget)
        self.show()
        self.assertEqual(widget.value, "09:30")
        self.assertEqual(len(widget.options), 19)
        changes = []
        widget.changed.connect(lambda v: changes.append(v))
        widget.open_dropdown()
        self.assertTrue(widget.is_dropdown_open)
        dropdown = widget._ensure_dropdown()
        for _ in range(2):
            key = QKeyEvent(QEvent.Type.KeyPress, Qt.Key.Key_Down, Qt.KeyboardModifier.NoModifier)
            dropdown.keyPressEvent(key)
        enter = QKeyEvent(QEvent.Type.KeyPress, Qt.Key.Key_Return, Qt.KeyboardModifier.NoModifier)
        dropdown.keyPressEvent(enter)
        self.assertEqual(widget.value, "10:30")
        self.assertEqual(changes, ["10:30"])
        custom = ElTimeSelect(options=["08:00", "08:30"], value="08:30", clearable=True)
        self.add(custom)
        self.assertEqual(custom.options, ["08:00", "08:30"])
        custom.clear()
        self.assertIsNone(custom.value)

    def test_calendar_click_and_navigation(self):
        cal = ElCalendar(dt.date(2026, 12, 30))
        self.add(cal)
        self.show()
        self.assertEqual(cal.value, dt.date(2026, 12, 30))
        events = []
        cal.changed.connect(lambda v: events.append(v))
        cal._click_date(dt.date(2026, 12, 12))
        self.assertEqual(cal.value, dt.date(2026, 12, 12))
        self.assertEqual(events, [dt.date(2026, 12, 12)])
        cal.prev_month()
        cal.next_month()
        cal.next_month()
        pix = cal.grab()
        self.assertGreater(pix.width(), 0)


class InputExtrasTests(WidgetCase):
    options = [
        {
            "value": "zj",
            "label": "浙江",
            "children": [
                {
                    "value": "hz",
                    "label": "杭州",
                    "children": [{"value": "xh", "label": "西湖"}],
                }
            ],
        },
        {"value": "js", "label": "江苏", "children": [{"value": "nj", "label": "南京"}]},
    ]

    def test_cascader_single_multiple_and_clear(self):
        casc = ElCascader(self.options, value=["zj", "hz", "xh"])
        self.add(casc)
        self.show()
        self.assertEqual(casc.display_text, "浙江 / 杭州 / 西湖")
        self.assertTrue(casc.has_selection)
        self.renders(casc)
        events = []
        casc.changed.connect(lambda v: events.append(v))
        casc.open_dropdown()
        self.assertTrue(casc.is_dropdown_open)
        self.assertIsNotNone(casc._dropdown)
        casc.clear()
        self.assertFalse(casc.has_selection)
        self.assertTrue(events)

        multi = ElCascader(self.options, multiple=True)
        self.add(multi)
        multi.set_value([["zj", "hz", "xh"], ["js", "nj"]])
        self.assertTrue(multi.has_selection)
        self.assertEqual(len(multi.value), 2)

    def test_tree_select_value_and_filter(self):
        data = [
            {
                "id": "1",
                "label": "研发",
                "children": [{"id": "1-1", "label": "前端"}, {"id": "1-2", "label": "后端"}],
            },
            {"id": "2", "label": "市场"},
        ]
        select = ElTreeSelect(data, value="1-1")
        self.add(select)
        self.show()
        self.assertEqual(select.value, "1-1")
        self.assertEqual(select.selected_labels, ["前端"])
        self.assertEqual(select.display_text, "前端")
        events = []
        select.changed.connect(lambda v: events.append(v))
        select.open_dropdown()
        self.assertTrue(select.is_dropdown_open)
        select.clear()
        self.assertTrue(events)
        multi = ElTreeSelect(data, multiple=True, check_strictly=False)
        self.add(multi)
        multi.set_value(["1-1"])
        self.assertTrue(multi.has_selection)

    def test_upload_add_submit_limit_and_veto(self):
        upload = ElUpload(auto_upload=False)
        self.add(upload)
        self.show()
        added = []
        upload.added.connect(lambda f: added.append(f.name))
        upload.add_file("report.txt")
        upload.add_file(ElUploadFile("photo.png", size=2048))
        self.assertEqual([f.name for f in upload.files], ["report.txt", "photo.png"])
        self.assertEqual(added, ["report.txt", "photo.png"])
        upload.submit()
        self.assertTrue(all(f.status == "Success" and f.percentage == 100.0 for f in upload.files))
        self.renders(upload)
        self.assertTrue(upload.remove_file("photo.png"))
        self.assertEqual(len(upload.files), 1)

        exceeded = []
        limited = ElUpload(auto_upload=False, limit=1)
        limited.exceed.connect(lambda files: exceeded.append(len(files)))
        limited.add_file("a.txt")
        limited.add_file("b.txt")
        self.assertEqual(len(limited.files), 1)
        self.assertEqual(exceeded, [1])

        rejected = ElUpload(auto_upload=False, before_upload=lambda file: False)
        rejected.add_file("c.txt")
        rejected.submit()
        self.assertEqual(rejected.files[0].status, "Fail")

    def test_transfer_move_and_filter(self):
        transfer = ElTransfer(
            [{"key": "1", "label": "选项一"}, {"key": "2", "label": "选项二"}],
            value=["2"],
        )
        self.add(transfer)
        self.show()
        self.assertEqual(transfer.value, ["2"])
        self.assertEqual([item.key for item in transfer.left_items], ["1"])
        moved = []
        transfer.moved.connect(lambda keys, direction: moved.append((list(keys), direction)))
        self.assertEqual(transfer.move_to_right(["1"]), ["1"])
        self.assertEqual(transfer.value, ["2", "1"])
        self.assertEqual(moved[-1], (["1"], "right"))
        self.assertEqual(transfer.move_to_left(["1"]), ["1"])
        self.assertEqual(transfer.value, ["2"])
        self.renders(transfer)

    def test_color_picker_value_alpha_and_clear(self):
        picker = ElColorPicker("#409EFF", alpha=True, clearable=True)
        self.add(picker)
        self.show()
        self.assertEqual(picker.value, "#409EFFFF")
        self.assertEqual(picker.display_text, "#409EFFFF")
        events = []
        picker.changed.connect(lambda v: events.append(v))
        picker.set_value("#FF0000")
        self.assertEqual(picker.value, "#FF0000FF")
        picker.open_dropdown()
        self.assertTrue(picker.is_dropdown_open)
        picker.close_dropdown()
        self.assertFalse(picker.is_dropdown_open)
        picker.clear()
        self.assertFalse(picker.has_selection)
        self.renders(picker)

    def test_input_tag_add_remove_limits(self):
        tags = ElInputTag(["a", "b"], max_tags=4)
        self.add(tags)
        self.show()
        events = []
        tags.changed.connect(lambda v: events.append(list(v)))
        tags.add_tag("c")
        self.assertEqual(tags.tags, ["a", "b", "c"])
        tags.remove_tag("b")
        self.assertEqual(tags.tags, ["a", "c"])
        tags.add_tag("d")
        tags.add_tag("e")  # 超出 max_tags
        self.assertEqual(len(tags.tags), 4)
        self.assertEqual(tags.tags, ["a", "c", "d", "e"])
        self.assertTrue(events)
        tags.clear()
        self.assertEqual(tags.tags, [])
        self.renders(tags)


class IndustrialTests(WidgetCase):
    width = 520
    height = 460

    def test_battery_levels_and_clamping(self):
        battery = ElBattery(65)
        self.add(battery)
        self.show()
        self.assertEqual(battery.level, 65.0)
        battery.level = 150
        self.assertEqual(battery.level, 100.0)
        battery.level = -10
        self.assertEqual(battery.level, 0.0)
        battery.level = float("nan")
        self.assertEqual(battery.level, 0.0)
        battery.warn_threshold = 500
        self.assertEqual(battery.warn_threshold, 100.0)
        battery.warn_threshold = 0
        self.assertEqual(battery.warn_threshold, 1.0)
        battery.level = 40
        battery.charging = True
        self.assertTrue(battery.charging)
        self.renders(battery)
        self.assertEqual(battery.sizeHint().width(), 64)

    def test_signal_levels(self):
        signal = ElSignal(3)
        self.add(signal)
        self.show()
        self.assertEqual(signal.level, 3)
        signal.level = 9
        self.assertEqual(signal.level, 5)
        signal.level = -2
        self.assertEqual(signal.level, 0)
        self.renders(signal)
        self.assertEqual(signal.sizeHint().height(), 26)

    def test_led_label_properties(self):
        led = ElLedLabel("运行中")
        self.add(led)
        self.show()
        self.assertTrue(led.on)
        self.assertEqual(led.text, "运行中")
        self.assertIsNone(led.led_color)
        self.renders(led)
        led.on = False
        led.text = None
        self.assertEqual(led.text, "")
        led.led_color = "#00FF00"
        self.assertEqual(led.led_color.to_hex(), "#00FF00")
        led.led_color = None
        self.assertIsNone(led.led_color)
        self.renders(led)

    def test_gauge_value_clamp_warn_and_text(self):
        gauge = ElGauge(72, max=100, warn_value=80, title="CPU", unit="%")
        self.add(gauge)
        self.show()
        self.assertEqual(gauge.value, 72.0)
        self.assertEqual(gauge.max, 100.0)
        gauge.value = 150
        self.assertEqual(gauge.value, 100.0)
        gauge.max = 200
        self.assertEqual(gauge.value, 100.0)
        gauge.max = 0
        self.assertEqual(gauge.max, 1.0)
        gauge.max = 50
        gauge.value = 60
        self.assertEqual(gauge.value, 50.0)
        gauge.value = float("nan")
        self.assertEqual(gauge.value, 0.0)
        self.assertEqual(gauge.sizeHint().width(), 180)
        self.renders(gauge)


if __name__ == "__main__":
    unittest.main()
