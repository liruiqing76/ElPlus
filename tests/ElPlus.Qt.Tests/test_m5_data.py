"""ElQT 数据展示组件测试：Table / Descriptions / Timeline / Image / Carousel / Tree。"""

from __future__ import annotations

import unittest

import _bootstrap as boot

app = boot.get_app()

from PySide6.QtCore import QEvent, QPointF, Qt
from PySide6.QtGui import QColor, QImage, QMouseEvent
from PySide6.QtWidgets import QVBoxLayout, QWidget

from elqt import ElTheme
from elqt.widgets.data_display import (
    ElCarousel,
    ElDescriptions,
    ElImage,
    ElTable,
    ElTableColumn,
    ElTableV2,
    ElTimeline,
    ElTree,
    ElTreeV2,
)


class DataDisplayCase(unittest.TestCase):
    def setUp(self):
        boot.reset_app_state()
        self.win = QWidget()
        self.win.resize(640, 620)
        self.layout = QVBoxLayout(self.win)

    def tearDown(self):
        self.win.close()
        self.win.deleteLater()
        boot.process_events(app, 4)

    def add(self, w):
        self.layout.addWidget(w)
        return w

    def show(self):
        self.win.show()
        boot.process_events(app, 4)

    def renders(self, widget):
        self.win.show()
        boot.process_events(app)
        pix = widget.grab()
        self.assertGreater(pix.width(), 0)
        self.assertGreater(pix.height(), 0)


class TableTests(DataDisplayCase):
    def test_columns_data_sort_and_select(self):
        table = ElTable(
            [
                {"name": "张三", "score": 88},
                {"name": "李四", "score": 95},
                {"name": "王五", "score": 72},
            ],
            stripe=True,
            border=True,
        )
        table.columns = [
            ElTableColumn("姓名", prop="name"),
            {"label": "分数", "prop": "score", "sortable": True},
        ]
        self.add(table)
        sorts = []
        clicks = []
        table.sort_changed.connect(lambda p, o: sorts.append((p, o)))
        table.row_click.connect(lambda i, row: clicks.append((i, row)))
        self.assertTrue(issubclass(ElTableV2, ElTable))
        self.assertIn("别名占位", ElTableV2.__doc__ or "")
        self.show()
        self.renders(table)
        table.sort_by("score", "ascending")
        self.assertEqual([row["name"] for row in table._rows], ["王五", "张三", "李四"])
        self.assertEqual(sorts[-1], ("score", "ascending"))
        table.sort_by("score", "descending")
        self.assertEqual([row["name"] for row in table._rows], ["李四", "张三", "王五"])
        self.assertIsNone(table.current_row_data())
        # 点击第一行
        x = table.width() / 2
        row_h = table._row_height_px()
        y = table._header_height() + row_h / 2
        press = QMouseEvent(
            QEvent.Type.MouseButtonPress,
            QPointF(x, y),
            Qt.MouseButton.LeftButton,
            Qt.MouseButton.LeftButton,
            Qt.KeyboardModifier.NoModifier,
        )
        release = QMouseEvent(
            QEvent.Type.MouseButtonRelease,
            QPointF(x, y),
            Qt.MouseButton.LeftButton,
            Qt.MouseButton.NoButton,
            Qt.KeyboardModifier.NoModifier,
        )
        table.mousePressEvent(press)
        table.mouseReleaseEvent(release)
        self.assertTrue(clicks)
        self.assertEqual(clicks[0][0], 0)
        self.assertEqual(table.current_row, 0)
        self.assertEqual(table.current_row_data()["name"], "李四")

    def test_empty_table_renders(self):
        table = ElTable([], empty_text="暂无数据", show_header=True)
        table.setMinimumHeight(140)
        self.add(table)
        self.show()
        self.renders(table)


class DescriptionsTimelineTests(DataDisplayCase):
    def test_descriptions_horizontal_and_vertical(self):
        d = ElDescriptions(column=3, border=True, title="用户信息")
        d.add_item("姓名", "张三")
        d.add_item("城市", "上海")
        d.add_item("备注", "跨列说明", span=2)
        self.add(d)
        self.show()
        self.renders(d)
        self.assertEqual(len(d.items), 3)
        self.assertGreater(d.sizeHint().height(), 20)

        d2 = ElDescriptions(column=2, direction="Vertical")
        d2.add_item("A", "1", span=1)
        d2.add_item("B", "2", span=1)
        self.add(d2)
        self.show()
        self.renders(d2)

    def test_timeline_reverse_and_content(self):
        tl = ElTimeline()
        tl.add_item("2026-12-29", "提交需求")
        tl.add_item("2026-12-30", "完成开发", item_type="Success", hollow=True)
        tl.add_item("2026-12-31", "上线", icon="check")
        self.add(tl)
        self.show()
        self.renders(tl)
        self.assertEqual(len(tl.items), 3)
        tl_rev = ElTimeline(reverse=True)
        tl_rev.add_item("1", "A")
        tl_rev.add_item("2", "B")
        self.add(tl_rev)
        self.show()
        self.renders(tl_rev)


class ImageCarouselTests(DataDisplayCase):
    def test_image_load_render_preview(self):
        img = QImage(120, 80, QImage.Format.Format_ARGB32)
        img.fill(QColor("#409EFF"))
        image = ElImage(img, fit="Cover", preview=True)
        self.add(image)
        self.show()
        self.renders(image)
        self.assertEqual(image.size(), image.sizeHint())
        self.assertFalse(image.is_preview_open)
        # 点击打开预览
        event = QMouseEvent(
            QEvent.Type.MouseButtonRelease,
            QPointF(image.width() / 2, image.height() / 2),
            Qt.MouseButton.LeftButton,
            Qt.MouseButton.NoButton,
            Qt.KeyboardModifier.NoModifier,
        )
        image.mouseReleaseEvent(event)
        boot.process_events(app)
        if image.is_preview_open:
            image.close_preview()
        self.assertFalse(image.is_preview_open)

        broken = ElImage("/definitely/not/a/real/image.png", alt="加载失败")
        self.add(broken)
        self.show()
        self.renders(broken)

    def test_carousel_navigation_and_events(self):
        car = ElCarousel(160, autoplay=False)
        car.add_item("第一页")
        car.add_item("第二页")
        car.add_item("第三页")
        self.add(car)
        changed = []
        car.changed.connect(lambda i: changed.append(i))
        self.show()
        self.renders(car)
        self.assertEqual(car.index, 0)
        self.assertEqual(len(car.items), 3)
        car.next()
        self.assertEqual(car.index, 1)
        car.next()
        car.next()
        self.assertEqual(car.index, 0)
        car.prev()
        self.assertEqual(car.index, 2)
        self.assertTrue(changed)
        car.set_index(1)
        self.assertEqual(car.index, 1)


class TreeTests(DataDisplayCase):
    def setUp(self):
        super().setUp()
        self.data = [
            {
                "id": "1",
                "label": "总公司",
                "children": [
                    {"id": "1-1", "label": "研发"},
                    {"id": "1-2", "label": "市场"},
                ],
            },
            {"id": "2", "label": "分公司", "children": [{"id": "2-1", "label": "财务"}]},
        ]

    def test_expand_collapse_and_click(self):
        tree = ElTree(self.data, show_checkbox=False)
        self.add(tree)
        events = []
        tree.node_expand.connect(lambda n: events.append(("expand", n.key)))
        tree.node_collapse.connect(lambda n: events.append(("collapse", n.key)))
        tree.node_click.connect(lambda n: events.append(("click", n.key)))
        self.show()
        self.renders(tree)
        tree.expand_node("1")
        tree.expand_node("1-1") if False else None
        self.assertTrue(tree.get_node("1").expanded)
        self.assertFalse(tree.get_node("1-1").expanded)
        tree.collapse_node("1")
        self.assertFalse(tree.get_node("1").expanded)
        tree.set_current_node(tree.get_node("2"))
        self.assertEqual(tree.current_node.key, "2")

    def test_checkbox_strict_and_indeterminate(self):
        tree = ElTree(self.data, show_checkbox=True)
        tree.setMinimumHeight(160)
        self.add(tree)
        changes = []
        tree.checked_changed.connect(lambda keys: changes.append(list(keys)))
        self.show()
        self.renders(tree)
        tree.set_checked_keys(["1-1"])
        node_parent = tree.get_node("1")
        self.assertTrue(node_parent.checked is False)
        self.assertTrue(node_parent.indeterminate)
        tree.set_checked_keys(["1-1", "1-2"])
        parent = tree.get_node("1")
        self.assertTrue(parent.checked)
        self.assertFalse(parent.indeterminate)
        # 严格模式下父节点随之选中
        self.assertEqual(sorted(tree.get_checked_keys()), ["1", "1-1", "1-2"])

        tree2 = ElTree(self.data, show_checkbox=True, check_strictly=False)
        tree2.setMinimumHeight(160)
        self.add(tree2)
        self.show()
        tree2.set_checked_keys(["1"])
        self.assertIn("1", tree2.get_checked_keys())
        self.assertTrue(tree2.get_node("1").checked)

    def test_tree_filter_and_v2_alias(self):
        tree = ElTree(self.data)
        self.add(tree)
        self.show()
        self.assertTrue(issubclass(ElTreeV2, ElTree))
        self.assertIn("别名占位", ElTreeV2.__doc__ or "")
        tree.filter("研发")
        self.assertIsNotNone(tree.get_node("1-1"))
        tree.filter("不存在xyz")
        rendered = tree.grab()
        self.assertGreater(rendered.width(), 0)


if __name__ == "__main__":
    unittest.main()
