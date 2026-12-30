"""ElQT 浮层与反馈组件测试：Tooltip / Popover / Dropdown / Popconfirm / Dialog / Drawer / Message / Notification / MessageBox / Loading。"""

from __future__ import annotations

import gc
import unittest
import weakref

import _bootstrap as boot

app = boot.get_app()

from PySide6.QtCore import QEvent, QPointF, Qt, QTimer
from PySide6.QtGui import QMouseEvent
from PySide6.QtWidgets import QPushButton, QVBoxLayout, QWidget

from elqt import (
    ElDialog,
    ElDrawer,
    ElDropdown,
    ElLoading,
    ElMessage,
    ElMessageBox,
    ElNotification,
    ElOverlayManager,
    ElPopconfirm,
    ElPopover,
    ElTooltip,
)
from elqt.widgets import ElButton


class OverlayCase(unittest.TestCase):
    def setUp(self):
        boot.reset_app_state()
        ElOverlayManager.close_all()
        self.win = QWidget()
        self.win.resize(800, 600)
        self.layout = QVBoxLayout(self.win)
        self.anchor = QPushButton("锚点")
        self.layout.addWidget(self.anchor)
        self.win.show()
        boot.process_events(app, 4)

    def tearDown(self):
        ElOverlayManager.close_all()
        ElMessage.close_all(self.win)
        ElLoading.hide(self.win)
        self.win.close()
        self.win.deleteLater()
        boot.process_events(app, 5)


class OverlayWidgetTests(OverlayCase):
    def test_tooltip_show_and_close(self):
        tip = ElTooltip(self.anchor, "提示文本", placement="Bottom", trigger="Click")
        self.assertFalse(tip.is_open)
        tip.show_at(self.anchor)
        boot.process_events(app)
        self.assertTrue(tip.is_open)
        self.assertIn(tip, ElOverlayManager.active_overlays())
        self.assertGreater(tip.sizeHint().width(), 20)
        self.assertEqual(tip.pos().y() > self.anchor.mapToGlobal(self.anchor.rect().bottomLeft()).y(), True)
        tip.close_overlay()
        boot.process_events(app)
        self.assertFalse(tip.is_open)
        self.assertNotIn(tip, ElOverlayManager.active_overlays())

        tip2 = ElTooltip(self.anchor, "亮色", effect="Light")
        tip2.show_at(self.anchor)
        self.assertEqual(tip2._surface_colors()[0].to_hex(), "#FFFFFF")
        tip2.close_overlay()

    def test_overlay_parent_and_manager_keeps_alive(self):
        tip = ElTooltip(self.anchor, "保活提示", parent=self.anchor)
        self.assertIs(tip.parentWidget(), self.anchor)
        tip.show_at(self.anchor)
        boot.process_events(app)
        ref = weakref.ref(tip)
        del tip
        gc.collect()
        self.assertIsNotNone(ref(), "打开中的浮层应被 ElOverlayManager 强引用保活")
        active = [item for item in ElOverlayManager.active_overlays() if isinstance(item, ElTooltip)]
        self.assertTrue(active)
        self.assertTrue(active[0].is_open)
        ElOverlayManager.close_all()
        boot.process_events(app)
        self.assertFalse(active[0].is_open)
        self.assertNotIn(active[0], ElOverlayManager.active_overlays())

        # 未 show 的浮层由 parent（锚点控件）持有，同样避免被 GC 回收
        pop = ElPopover(self.anchor, "标题", "内容", parent=self.anchor)
        self.assertIs(pop.parentWidget(), self.anchor)
        pop_ref = weakref.ref(pop)
        del pop
        gc.collect()
        self.assertIsNotNone(pop_ref())

    def test_popover_and_popconfirm(self):
        pop = ElPopover(self.anchor, "标题", "这是正文内容", width=240)
        self.assertIsNone(pop.parentWidget())
        pop.show_at(self.anchor)
        boot.process_events(app)
        self.assertTrue(pop.is_open)
        self.assertGreater(pop.size().width(), 200)
        pop.close_overlay()
        self.assertFalse(pop.is_open)

        confirms = []
        cancels = []
        pc = ElPopconfirm(self.anchor, "确定删除吗？")
        pc.confirm.connect(lambda: confirms.append(1))
        pc.cancel.connect(lambda: cancels.append(1))
        pc.show_at(self.anchor)
        boot.process_events(app)
        self.assertTrue(pc.is_open)
        boot.process_events(app)
        release = QMouseEvent(
            QEvent.Type.MouseButtonRelease,
            pc._confirm_rect.center(),
            Qt.MouseButton.LeftButton,
            Qt.MouseButton.NoButton,
            Qt.KeyboardModifier.NoModifier,
        )
        pc.mouseReleaseEvent(release)
        self.assertEqual(confirms, [1])
        self.assertFalse(pc.is_open)

        pc2 = ElPopconfirm(self.anchor, "再确认一次")
        pc2.cancel.connect(lambda: cancels.append(2))
        pc2.show_at(self.anchor)
        boot.process_events(app)
        release = QMouseEvent(
            QEvent.Type.MouseButtonRelease,
            pc2._cancel_rect.center(),
            Qt.MouseButton.LeftButton,
            Qt.MouseButton.NoButton,
            Qt.KeyboardModifier.NoModifier,
        )
        pc2.mouseReleaseEvent(release)
        self.assertEqual(cancels, [2])
        self.assertFalse(pc2.is_open)

    def test_dropdown_commands(self):
        dd = ElDropdown(
            self.anchor,
            [
                "复制",
                {"text": "粘贴", "command": "paste"},
                {"text": "删除", "disabled": True, "divided": True},
                {"text": "设置", "command": "settings"},
            ],
        )
        commands = []
        dd.command.connect(lambda c: commands.append(c))
        dd.show_at(self.anchor)
        boot.process_events(app)
        self.assertTrue(dd.is_open)
        rows = dd._zip_rects()
        self.assertEqual([item[1].text for item in rows], ["复制", "粘贴", "删除", "设置"])
        # 禁用项点击无效
        rect = rows[2][2]
        event = QMouseEvent(
            QEvent.Type.MouseButtonRelease,
            rect.center(),
            Qt.MouseButton.LeftButton,
            Qt.MouseButton.NoButton,
            Qt.KeyboardModifier.NoModifier,
        )
        dd.mouseReleaseEvent(event)
        self.assertTrue(dd.is_open)
        self.assertEqual(commands, [])
        # 点击第二项
        rect = rows[1][2]
        event = QMouseEvent(
            QEvent.Type.MouseButtonRelease,
            rect.center(),
            Qt.MouseButton.LeftButton,
            Qt.MouseButton.NoButton,
            Qt.KeyboardModifier.NoModifier,
        )
        dd.mouseReleaseEvent(event)
        self.assertEqual(commands, ["paste"])
        self.assertFalse(dd.is_open)

        dd.show_at(self.anchor)
        boot.process_events(app)
        dd.close_overlay()


class FeedbackTests(OverlayCase):
    def test_dialog_open_close_and_before_close(self):
        dlg = ElDialog("标题", width=360)
        dlg.add(ElButton("内容按钮"))
        closed = []
        opened = []
        dlg.closed.connect(lambda: closed.append(1))
        dlg.opened.connect(lambda: opened.append(1))
        self.assertFalse(dlg.is_open)
        dlg.open(self.win)
        boot.process_events(app)
        self.assertTrue(dlg.is_open)
        self.assertEqual(opened, [1])
        self.assertEqual(dlg.parentWidget(), self.win)
        self.assertEqual(dlg.size(), self.win.size())
        panel = dlg._panel_rect()
        self.assertEqual(round(panel.width()), 360)
        title_rect, close_rect = dlg._header_content_rect()
        self.assertTrue(close_rect.center().x() > panel.center().x())
        self.assertGreater(panel.height(), 60)

        veto = {"value": False}
        dlg._before_close = lambda: not veto["value"]
        # 第一次关闭被拦截
        veto["value"] = True
        self.assertFalse(dlg.close())
        self.assertTrue(dlg.is_open)
        veto["value"] = True
        dlg._before_close = lambda: False
        self.assertFalse(dlg.close())
        self.assertTrue(dlg.is_open)
        # 点击关闭按钮
        dlg._before_close = None
        press = QMouseEvent(
            QEvent.Type.MouseButtonPress,
            close_rect.center(),
            Qt.MouseButton.LeftButton,
            Qt.MouseButton.LeftButton,
            Qt.KeyboardModifier.NoModifier,
        )
        dlg.mousePressEvent(press)
        self.assertFalse(dlg.is_open)
        self.assertEqual(closed, [1])

    def test_dialog_escape_and_drag(self):
        dlg = ElDialog("可拖拽", width=300, draggable=True)
        dlg.open(self.win)
        boot.process_events(app)
        start = dlg._panel_rect()
        header_center = QPointF(start.center().x(), start.top() + 15)
        down = QMouseEvent(
            QEvent.Type.MouseButtonPress,
            header_center,
            Qt.MouseButton.LeftButton,
            Qt.MouseButton.LeftButton,
            Qt.KeyboardModifier.NoModifier,
        )
        dlg.mousePressEvent(down)
        move = QMouseEvent(
            QEvent.Type.MouseMove,
            header_center + QPointF(40, 30),
            Qt.MouseButton.NoButton,
            Qt.MouseButton.LeftButton,
            Qt.KeyboardModifier.NoModifier,
        )
        dlg.mouseMoveEvent(move)
        up = QMouseEvent(
            QEvent.Type.MouseButtonRelease,
            header_center + QPointF(40, 30),
            Qt.MouseButton.LeftButton,
            Qt.MouseButton.NoButton,
            Qt.KeyboardModifier.NoModifier,
        )
        dlg.mouseReleaseEvent(up)
        moved = dlg._panel_rect()
        self.assertAlmostEqual(moved.left(), start.left() + 40, delta=1.0)
        self.assertAlmostEqual(moved.top(), start.top() + 30, delta=1.0)

        from PySide6.QtGui import QKeyEvent

        esc = QKeyEvent(QEvent.Type.KeyPress, Qt.Key.Key_Escape, Qt.KeyboardModifier.NoModifier)
        dlg.keyPressEvent(esc)
        self.assertFalse(dlg.is_open)

    def test_drawer_placement(self):
        drawer = ElDrawer("抽屉", direction="Left", size=280)
        drawer.add(ElButton("内容"))
        drawer.open(self.win)
        boot.process_events(app)
        panel = drawer._panel_rect()
        self.assertEqual(round(panel.width()), 280)
        self.assertEqual(round(panel.left()), 0)
        self.assertEqual(round(panel.height()), self.win.height())
        drawer.close()
        self.assertFalse(drawer.is_open)

        top = ElDrawer("顶部", direction="Top", size=180)
        top.open(self.win)
        boot.process_events(app)
        panel = top._panel_rect()
        self.assertEqual(round(panel.height()), 180)
        self.assertEqual(round(panel.width()), self.win.width())
        top.close()

    def test_message_stack(self):
        h1 = ElMessage.success("成功", duration=0, window=self.win)
        h2 = ElMessage.warning("警告", duration=0, window=self.win)
        boot.process_events(app)
        self.assertTrue(h1.is_open and h2.is_open)
        m1, m2 = h1._message, h2._message
        self.assertLess(m1.y(), m2.y())
        # 栈中第二条应排在第一条下方
        self.assertGreaterEqual(m2.y(), m1.y() + m1.height() + 1)
        closed = []
        h2.closed.connect(lambda: closed.append(1))
        h2.close()
        boot.process_events(app)
        self.assertFalse(h2.is_open)
        self.assertEqual(closed, [1])
        # 关闭后第一条重新布局到顶部
        h1.close()
        self.assertFalse(h1.is_open)

    def test_notification(self):
        note = ElNotification.show("标题", "内容文本", "Success", position="TopRight", duration=0, window=self.win)
        boot.process_events(app)
        self.assertTrue(note.is_open)
        widget = note._notification
        self.assertGreater(widget.width(), 200)
        self.assertGreater(widget.x(), self.win.width() / 2)
        note.close()
        boot.process_events(app)
        self.assertFalse(note.is_open)

        bottom = ElNotification.show("底部", "内容", "Warning", position="BottomLeft", duration=0, window=self.win)
        boot.process_events(app)
        self.assertLess(bottom._notification.x(), self.win.width() / 2)
        bottom.close()

    def test_message_box_confirm_prompt_alert(self):
        def active_box():
            boxes = [b for b in self.win.findChildren(ElMessageBox) if b._is_open]
            return boxes[-1] if boxes else None

        # confirm 点击确定
        def accept():
            box = active_box()
            self.assertIsNotNone(box)
            box._confirm()

        QTimer.singleShot(30, accept)
        self.assertTrue(ElMessageBox.confirm("确定继续？", window=self.win))

        # confirm 取消
        def cancel():
            box = active_box()
            box._cancel()

        QTimer.singleShot(30, cancel)
        self.assertFalse(ElMessageBox.confirm("取消操作？", window=self.win))

        # prompt 输入值 + 正则校验
        def submit_prompt():
            box = active_box()
            box._input.setText("123")
            box._confirm()
            self.assertTrue(box._is_open)
            self.assertTrue(box._error_text)
            box._input.setText("abc")
            box._confirm()

        QTimer.singleShot(30, submit_prompt)
        self.assertEqual(
            ElMessageBox.prompt("请输入", window=self.win, input_value="x", input_pattern=r"^[a-z]+$"),
            "abc",
        )

        def close_prompt():
            active_box()._cancel()

        QTimer.singleShot(30, close_prompt)
        self.assertIsNone(ElMessageBox.prompt("请输入", window=self.win))

        def accept_alert():
            box = active_box()
            self.assertIsNotNone(box)
            self.assertFalse(box._options.show_cancel_button)
            box._confirm()

        QTimer.singleShot(30, accept_alert)
        self.assertTrue(ElMessageBox.alert("完成", window=self.win, type="Success"))

    def test_feedback_overlays_register_and_close_all(self):
        dlg = ElDialog("对话框")
        dlg.open(self.win)
        drawer = ElDrawer("抽屉")
        drawer.open(self.win)
        box = ElMessageBox("确认？", window=self.win)
        box.open(self.win)
        msg = ElMessage.success("消息", duration=0, window=self.win)
        note = ElNotification.show("标题", "内容", duration=0, window=self.win)
        loading = ElLoading.show(self.win, "加载中")
        boot.process_events(app)
        active = ElOverlayManager.active_overlays()
        for obj in (
            dlg,
            drawer,
            box,
            msg._message,
            note._notification,
            loading._loading,
        ):
            self.assertIn(obj, active)
        self.assertEqual(msg._message.parentWidget(), self.win)
        self.assertEqual(note._notification.parentWidget(), self.win)

        ElOverlayManager.close_all()
        boot.process_events(app)
        self.assertFalse(dlg.is_open)
        self.assertFalse(drawer.is_open)
        self.assertFalse(box.is_open)
        self.assertFalse(msg.is_open)
        self.assertFalse(note.is_open)
        self.assertFalse(loading.is_open)
        self.assertEqual(ElOverlayManager.active_overlays(), [])

    def test_message_close_all_accepts_child_host(self):
        child = QWidget(self.win)
        h1 = ElMessage.success("子控件宿主", duration=0, window=child)
        h2 = ElMessage.success("窗口宿主", duration=0, window=self.win)
        boot.process_events(app)
        self.assertTrue(h1.is_open and h2.is_open)
        # 传入非顶层子控件时归一化到其宿主窗口
        self.assertIs(h1._message._host, self.win)
        ElMessage.close_all(child)
        boot.process_events(app)
        self.assertFalse(h1.is_open)
        self.assertFalse(h2.is_open)
        h3 = ElMessage.success("窗口宿主", duration=0, window=self.win)
        boot.process_events(app)
        self.assertTrue(h3.is_open)
        ElMessage.close_all(self.win)
        boot.process_events(app)
        self.assertFalse(h3.is_open)
        self.assertNotIn(self.win, ElMessage._stacks)

    def test_loading_overlay(self):
        handle = ElLoading.show(self.win, "加载中")
        boot.process_events(app)
        self.assertTrue(handle.is_open)
        self.assertIs(getattr(self.win, "_elqt_loading"), handle._loading)
        self.assertEqual(handle._loading.geometry(), self.win.rect())
        # 重复 show 复用同一实例
        handle2 = ElLoading.show(self.win, "更新文字")
        self.assertIs(handle2._loading, handle._loading)
        handle2.close()
        boot.process_events(app)
        self.assertFalse(handle2.is_open)
        self.assertIsNone(getattr(self.win, "_elqt_loading"))


if __name__ == "__main__":
    unittest.main()
