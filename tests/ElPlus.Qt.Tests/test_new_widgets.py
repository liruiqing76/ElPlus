"""新增组件测试：ElKbd / ElNoticeBar / ElPinBox。"""

from __future__ import annotations

import unittest

import _bootstrap as boot

app = boot.get_app()

from PySide6.QtCore import QEvent, QPointF, Qt
from PySide6.QtGui import QKeyEvent, QMouseEvent, QPainter, QPixmap
from PySide6.QtWidgets import QApplication

from elqt import ElSize, ElTheme
from elqt.widgets import ElKbd, ElNoticeBar, ElPinBox


def _render(widget, width: int, height: int) -> None:
    widget.resize(width, height)
    pixmap = QPixmap(width, height)
    pixmap.fill(Qt.GlobalColor.transparent)
    painter = QPainter(pixmap)
    try:
        widget.paint_content(painter)
    finally:
        painter.end()


class NewWidgetTests(unittest.TestCase):
    def setUp(self):
        boot.reset_app_state()

    def test_kbd_size_and_text(self):
        small = ElKbd("K", size=ElSize.SMALL)
        default = ElKbd("Ctrl")
        large = ElKbd("Enter", size=ElSize.LARGE)
        self.assertEqual(small.sizeHint().height(), 18)
        self.assertEqual(default.sizeHint().height(), 22)
        self.assertEqual(large.sizeHint().height(), 26)
        self.assertGreater(large.sizeHint().width(), default.sizeHint().width())
        default.text = "Shift"
        self.assertGreater(default.sizeHint().width(), 20)
        _render(default, default.sizeHint().width(), default.sizeHint().height())

    def test_notice_bar_close_and_type(self):
        bar = ElNoticeBar("系统维护", notice_type="Warning", closable=True)
        self.assertEqual(bar.notice_type.value, "Warning")
        self.assertEqual(bar._type_token(), "Warning")
        self.assertTrue(bar.show_icon)
        closed = []
        bar.close.connect(lambda: closed.append(True))
        _render(bar, 360, 32)
        self.assertFalse(bar._close_rect.isEmpty())
        center = bar._close_rect.center()
        event = QMouseEvent(
            QEvent.Type.MouseButtonRelease,
            QPointF(center.x(), center.y()),
            Qt.MouseButton.LeftButton,
            Qt.MouseButton.NoButton,
            Qt.KeyboardModifier.NoModifier,
        )
        bar.mouseReleaseEvent(event)
        self.assertEqual(closed, [True])
        self.assertTrue(bar.isHidden())

        bar2 = ElNoticeBar("x")
        bar2.resize(300, 32)
        self.assertEqual(bar2.sizeHint().height(), 32)
        bar2.el_size = ElSize.LARGE
        self.assertEqual(bar2.sizeHint().height(), 40)
        bar2.el_size = ElSize.SMALL
        self.assertEqual(bar2.sizeHint().height(), 24)

    def test_pin_box_input_events(self):
        box = ElPinBox(length=4)
        changed: list[str] = []
        completed: list[str] = []
        box.value_changed.connect(changed.append)
        box.completed.connect(completed.append)
        box.input_text("a1b2")
        self.assertEqual(box.value, "12")
        self.assertEqual(changed, ["12"])
        self.assertEqual(completed, [])
        box.input_text("345")
        self.assertEqual(box.value, "1234")
        self.assertEqual(completed, ["1234"])
        box.input_text("abc")
        self.assertEqual(box.value, "1234")
        box.value = "9x8y7z6w5"
        self.assertEqual(box.value, "9876")
        QApplication.clipboard().setText("a8b9")
        box.value = "12"
        self.assertTrue(box.paste())
        self.assertEqual(box.value, "1289")
        box.value = "9876"
        box.length = 2
        self.assertEqual(box.value, "98")
        _render(box, 200, 32)

    def test_pin_box_keyboard_and_mask(self):
        box = ElPinBox(value="123456", length=6)
        box.input_text("7")
        self.assertEqual(box.value, "123457")

        def press(key, text=""):
            event = QKeyEvent(QEvent.Type.KeyPress, key, Qt.KeyboardModifier.NoModifier, text)
            box.keyPressEvent(event)

        press(Qt.Key.Key_Backspace)
        self.assertEqual(box.value, "12345")
        press(Qt.Key.Key_Left)
        press(Qt.Key.Key_9, "9")
        self.assertEqual(box.value, "12349")
        press(Qt.Key.Key_Home)
        press(Qt.Key.Key_8, "8")
        self.assertEqual(box.value, "82349")
        press(Qt.Key.Key_Delete)
        self.assertEqual(box.value, "8349")
        press(Qt.Key.Key_End)
        press(Qt.Key.Key_7, "7")
        self.assertEqual(box.value, "83497")
        press(Qt.Key.Key_Home)
        press(Qt.Key.Key_Right)
        press(Qt.Key.Key_Backspace)
        self.assertEqual(box.value, "8497")

        QApplication.clipboard().setText("a1b2")
        box.value = ""
        paste_event = QKeyEvent(
            QEvent.Type.KeyPress, Qt.Key.Key_V, Qt.KeyboardModifier.ControlModifier, ""
        )
        box.keyPressEvent(paste_event)
        self.assertEqual(box.value, "12")

        box.mask = True
        _render(box, 300, 32)
        self.assertTrue(box.mask)
        self.assertEqual(box.value, "12")


if __name__ == "__main__":
    unittest.main()
