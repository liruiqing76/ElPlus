"""ElQT 杂项与辅助控件测试：Splitter / ToolBar / StatusBar / Tour / Wizard / CommandPalette /
Mention / PathPicker / SidePanel / Scrollbar / Watermark / ListBox / SearchBox /
NotificationCenter / ImageCropper。"""

from __future__ import annotations

import unittest

import _bootstrap as boot

app = boot.get_app()

from PySide6.QtCore import QRect, QRectF, Qt
from PySide6.QtGui import QColor, QImage
from PySide6.QtWidgets import QLabel, QPushButton, QVBoxLayout, QWidget

from elqt.overlay import ElOverlayManager
from elqt.widgets.image_cropper import ElImageCropper
from elqt.widgets.misc import (
    ElCommandPalette,
    ElCommandPaletteExecutedEventArgs,
    ElCommandPaletteItem,
    ElListBox,
    ElMention,
    ElNotificationCenter,
    ElNotificationItem,
    ElPathPicker,
    ElScrollbar,
    ElSearchBox,
    ElSidePanel,
    ElSplitter,
    ElStatusBar,
    ElToolBar,
    ElTour,
    ElWatermark,
    ElWizard,
)


class MiscCase(unittest.TestCase):
    def setUp(self):
        boot.reset_app_state()
        ElOverlayManager.close_all()
        self.win = QWidget()
        self.win.resize(720, 640)
        self.layout = QVBoxLayout(self.win)

    def tearDown(self):
        ElOverlayManager.close_all()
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


class LayoutWidgetTests(MiscCase):
    def test_splitter_panels_and_ratio(self):
        splitter = ElSplitter(panels=[QLabel("左"), QLabel("右")], ratio=0.4)
        self.add(splitter)
        splitter.resize(300, 120)
        self.show()
        self.renders(splitter)
        self.assertEqual(splitter.ratio, 0.4)
        self.assertEqual(len(splitter.panels), 2)
        splitter.set_ratio(0.6)
        self.assertEqual(splitter.ratio, 0.6)
        splitter.add(QLabel("新增"))
        self.assertEqual(len(splitter.panels), 3)

    def test_toolbar_statusbar_wizard(self):
        toolbar = ElToolBar()
        button = toolbar.add_button("新建", icon="plus")
        toolbar.add_separator()
        toolbar.add_spacer()
        self.add(toolbar)
        self.show()
        self.renders(toolbar)
        self.assertIsNotNone(button)
        self.assertGreater(toolbar.sizeHint().width(), 0)

        status = ElStatusBar()
        status.add_left("就绪")
        status.add_right(QLabel("Ln 1"))
        messages = []
        status.message_changed.connect(lambda text: messages.append(text))
        status.set_message("已保存")
        self.add(status)
        self.assertEqual(status.message, "已保存")
        self.assertEqual(messages, ["已保存"])
        self.renders(status)

        wizard = ElWizard()
        wizard.add_step("第一步", None, "填写信息")
        wizard.add_step("第二步", None, "确认提交")
        self.add(wizard)
        self.show()
        self.renders(wizard)
        self.assertEqual(wizard.current, 0)
        self.assertEqual(len(wizard.steps), 2)
        wizard.next()
        self.assertEqual(wizard.current, 1)
        wizard.prev()
        self.assertEqual(wizard.current, 0)
        finished = []
        wizard.finished.connect(lambda: finished.append(True))
        wizard.next()
        wizard.finish()
        self.assertTrue(finished)


class OverlayWidgetTests(MiscCase):
    def test_tour_steps(self):
        target = QPushButton("目标", self.win)
        target.setGeometry(40, 40, 120, 32)
        self.layout.addWidget(target)
        self.show()
        tour = ElTour(parent=self.win)
        steps = []
        tour.finished.connect(lambda: steps.append("finished"))
        tour.changed.connect(lambda index: steps.append(index))
        tour.add_step(target, "第一步", "点击这里")
        tour.add_step(None, "第二步", "结束")
        self.assertEqual(len(tour._steps), 2)
        tour.start()
        self.assertTrue(tour.is_active)
        self.assertEqual(tour.current, 0)
        tour.next()
        self.assertEqual(tour.current, 1)
        tour.finish()
        self.assertFalse(tour.is_active)
        self.assertIn("finished", steps)
        tour.stop()

    def test_command_palette_open_filter_and_select(self):
        palette = ElCommandPalette(
            commands=[("open", "打开文件"), ("save", "保存文档")], parent=self.win
        )
        self.show()
        selected = []
        palette.command_selected.connect(lambda name: selected.append(name))
        self.assertFalse(palette.is_open)
        self.assertEqual(len(palette.visible_commands), 2)
        palette.open()
        self.assertTrue(palette.is_open)
        palette.filter_text = "保存"
        self.assertEqual([c.name for c in palette.visible_commands], ["save"])
        palette.add_command("close", "关闭")
        palette.filter_text = ""
        self.assertEqual(len(palette.visible_commands), 3)
        palette.command_selected.emit("open")
        self.assertEqual(selected, ["open"])
        palette.close()
        self.assertFalse(palette.is_open)

    def test_mention_options_clear(self):
        mention = ElMention("hello @al", options=["alice", "bob"], prefixes=["@"], clearable=True)
        self.add(mention)
        self.show()
        self.renders(mention)
        self.assertEqual(mention.text, "hello @al")
        self.assertEqual(len(mention.options), 2)
        mention.set_options(["carol"])
        self.assertEqual(len(mention.options), 1)
        mention.clear()
        self.assertEqual(mention.text, "")


class PanelInputWidgetTests(MiscCase):
    def test_path_picker_and_side_panel(self):
        picker = ElPathPicker("C:/Users/demo/docs", separator="/")
        self.add(picker)
        self.show()
        self.renders(picker)
        self.assertEqual(picker.value, "C:/Users/demo/docs")
        picker.set_path("C:/Users/demo/file.txt")
        self.assertEqual(picker.value, "C:/Users/demo/file.txt")
        picker.clear()
        self.assertEqual(picker.value, "")

        panel = ElSidePanel("属性", position="Right", size=220)
        content = panel.add(QLabel("面板内容"))
        self.add(panel)
        self.show()
        self.renders(panel)
        self.assertIsNotNone(content)
        self.assertFalse(panel.collapsed)
        panel.toggle()
        self.assertTrue(panel.collapsed)
        panel.toggle()
        self.assertFalse(panel.collapsed)

    def test_scrollbar_and_watermark(self):
        scrollbar = ElScrollbar("Vertical", value=20, maximum=100, page_step=20)
        self.add(scrollbar)
        self.show()
        self.renders(scrollbar)
        self.assertEqual(scrollbar.value, 20)
        changes = []
        scrollbar.value_changed if hasattr(scrollbar, "value_changed") else None
        scrollbar.set_value(50)
        self.assertEqual(scrollbar.value, 50)
        scrollbar.set_value(500)
        self.assertEqual(scrollbar.value, 100)
        scrollbar.set_value(-10)
        self.assertEqual(scrollbar.value, 0)

        host = QWidget()
        host.resize(200, 100)
        watermark = ElWatermark(host, text="ElPlus", opacity=0.2)
        watermark.add(QLabel("内容"))
        watermark.resize(200, 100)
        watermark.show()
        boot.process_events(app, 2)
        pix = watermark.grab()
        self.assertGreater(pix.width(), 0)
        self.assertEqual(watermark.text, "ElPlus")
        self.assertAlmostEqual(watermark.opacity, 0.2)
        host.close()

    def test_listbox_selection(self):
        listbox = ElListBox(["A", "B", "C"], value="B")
        self.add(listbox)
        self.show()
        self.renders(listbox)
        self.assertEqual(listbox.value, "B")
        self.assertEqual(listbox.selected_index, 1)
        self.assertEqual(listbox.selected_item["label"], "B")
        events = []
        listbox.selection_changed.connect(lambda value: events.append(value))
        listbox.value = "C"
        self.assertEqual(listbox.value, "C")
        multiple = ElListBox(["A", "B", "C"], multiple=True)
        self.add(multiple)
        multiple.set_value(["A", "C"])
        self.assertEqual(multiple.value, ["A", "C"])
        self.assertEqual([item["label"] for item in multiple.selected_items], ["A", "C"])
        multiple.clear_selection()
        self.assertEqual(multiple.value, [])


    def test_command_palette_and_notification_item_types(self):
        item = ElCommandPaletteItem("打开设置", shortcut="Ctrl+,", group="系统")
        palette = ElCommandPalette(commands=[item], parent=self.win)
        self.show()
        palette.open()
        self.assertEqual([c.title for c in palette.visible_commands], ["打开设置"])
        self.assertEqual(palette.visible_commands[0].group, "系统")
        args = ElCommandPaletteExecutedEventArgs(item)
        self.assertIs(args.item, item)
        palette.close()

        center = ElNotificationCenter()
        self.add(center)
        center.add(ElNotificationItem("构建失败", "缺少依赖", time="10:30", is_read=False))
        self.assertEqual(center.items[0]["title"], "构建失败")
        self.assertEqual(center.items[0]["message"], "缺少依赖")
        self.assertEqual(center.items[0]["time"], "10:30")
        self.assertFalse(center.items[0]["is_read"])
        self.renders(center)

    def test_searchbox_and_notification_center(self):
        search = ElSearchBox("abc", clearable=True, button_text="搜索")
        self.add(search)
        self.show()
        self.renders(search)
        self.assertEqual(search.text, "abc")
        searches = []
        search.search.connect(lambda text: searches.append(text))
        search.submit()
        self.assertTrue(searches)
        search.clear()
        self.assertEqual(search.text, "")

        center = ElNotificationCenter()
        self.add(center)
        self.show()
        self.renders(center)
        changed = []
        removed = []
        center.changed.connect(lambda items: changed.append(len(items)))
        center.removed.connect(lambda index: removed.append(index))
        item = center.add("告警", "CPU 过高", message_type="Warning")
        self.assertEqual(item["message_type"], "Warning")
        center.add("提示", "任务完成")
        self.assertEqual(len(center.items), 2)
        center.remove(0)
        self.assertEqual(removed, [0])
        self.assertEqual(len(center.items), 1)
        center.clear()
        self.assertEqual(center.items, [])
        self.assertEqual(changed[-1], 0)


class ImageCropperTests(MiscCase):
    def _image(self):
        image = QImage(200, 100, QImage.Format.Format_ARGB32)
        image.fill(QColor("#409EFF"))
        return image

    def test_load_crop_zoom_reset(self):
        cropper = ElImageCropper()
        self.add(cropper)
        self.show()
        self.assertTrue(cropper.load_image(self._image()))
        self.assertIsNotNone(cropper.image)
        self.assertEqual(cropper.crop_rect, QRect(0, 0, 200, 100))
        events = []
        cropper.changed.connect(lambda rect: events.append(rect))
        cropper.set_crop_rect(QRectF(20, 10, 100, 50))
        self.assertEqual(cropper.crop_rect, QRect(20, 10, 100, 50))
        cropped = cropper.cropped_image()
        self.assertEqual(cropped.size().width(), 100)
        self.assertEqual(cropped.size().height(), 50)
        cropper.set_zoom(2.0)
        self.assertEqual(cropper.zoom, 2.0)
        cropper.zoom_in()
        self.assertGreater(cropper.zoom, 2.0)
        cropper.zoom_out()
        cropper.reset()
        self.assertEqual(cropper.zoom, 1.0)
        self.assertEqual(cropper.crop_rect, QRect(0, 0, 200, 100))
        self.renders(cropper)
        cropper.clear()
        self.assertIsNone(cropper.image)

    def test_aspect_ratio_and_output_size(self):
        cropper = ElImageCropper(aspect_ratio=1.0, output_width=64, output_height=64)
        self.add(cropper)
        self.show()
        self.assertTrue(cropper.load_image(self._image()))
        rect = cropper.crop_rect
        self.assertAlmostEqual(rect.width(), rect.height(), delta=1.0)
        cropped = cropper.cropped_image()
        self.assertEqual(cropped.size().width(), 64)
        self.assertEqual(cropped.size().height(), 64)
        self.renders(cropper)


if __name__ == "__main__":
    unittest.main()
