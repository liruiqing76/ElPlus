"""ElQT 导航类组件测试：Tabs / Breadcrumb / Steps / Menu / Collapse / Pagination / Backtop / Anchor / Affix。"""

from __future__ import annotations

import unittest

import _bootstrap as boot

app = boot.get_app()

from PySide6.QtCore import QEvent, QPointF, Qt
from PySide6.QtGui import QKeyEvent, QMouseEvent
from PySide6.QtWidgets import QScrollArea, QVBoxLayout, QWidget

from elqt.widgets.navigation import (
    ElAffix,
    ElAnchor,
    ElBacktop,
    ElBreadcrumb,
    ElCollapse,
    ElMenu,
    ElPagination,
    ElSteps,
    ElTabPane,
    ElTabs,
)


def _click(widget, x: float, y: float) -> None:
    pos = QPointF(x, y)
    release = QMouseEvent(
        QEvent.Type.MouseButtonRelease,
        pos,
        Qt.MouseButton.LeftButton,
        Qt.MouseButton.NoButton,
        Qt.KeyboardModifier.NoModifier,
    )
    widget.mouseReleaseEvent(release)


class NavCase(unittest.TestCase):
    width = 720
    height = 600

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


class TabsTests(NavCase):
    def test_add_switch_remove_and_click(self):
        tabs = ElTabs(closable=True, editable=True)
        page_a = QWidget()
        page_b = QWidget()
        tabs.add_pane(ElTabPane("首页", "home", page_a))
        tabs.add_pane(ElTabPane("设置", "settings", page_b))
        self.add(tabs)
        self.show()
        self.renders(tabs)
        self.assertEqual(tabs.active_name, "home")
        self.assertEqual(tabs.active_index, 0)
        events = []
        tabs.tab_changed.connect(lambda name: events.append(name))
        rects, _add_rect = tabs._layout_tabs()
        rect = rects[1][1]
        _click(tabs, rect.center().x(), rect.center().y())
        self.assertEqual(tabs.active_name, "settings")
        self.assertEqual(tabs.active_index, 1)
        self.assertEqual(events, ["settings"])
        tabs.active_index = 0
        self.assertEqual(tabs.active_name, "home")
        new_pane = tabs.add_tab("日志", "log", "log content")
        self.assertEqual(new_pane.name, "log")
        self.assertEqual(len(tabs.tabs), 3)
        removed = []
        tabs.tab_remove.connect(lambda name: removed.append(name))
        self.assertTrue(tabs.remove_tab("log"))
        self.assertEqual(len(tabs.tabs), 2)
        self.assertEqual(removed, ["log"])


class BreadcrumbStepsTests(NavCase):
    def test_breadcrumb_click_and_separator(self):
        crumb = ElBreadcrumb(separator=" / ")
        crumb.add_item("首页", "/")
        crumb.add_item("列表", "/list")
        crumb.add_item("详情", "/detail")
        self.add(crumb)
        self.show()
        self.renders(crumb)
        self.assertEqual(len(crumb.items), 3)
        self.assertEqual(crumb.separator, " / ")
        events = []
        crumb.item_clicked.connect(lambda index, item: events.append((index, item.text)))
        entries = crumb._layout_items()[0]
        rect = entries[1][1]
        _click(crumb, rect.center().x(), rect.center().y())
        self.assertEqual(events, [(1, "列表")])
        # 最后一项不可点击
        last = entries[2][1]
        _click(crumb, last.center().x(), last.center().y())
        self.assertEqual(len(events), 1)

    def test_steps_horizontal_vertical_and_simple(self):
        steps = ElSteps(1)
        steps.add_step("已完成", "10:00")
        steps.add_step("进行中", "10:05")
        steps.add_step("待开始")
        self.add(steps)
        self.show()
        self.renders(steps)
        self.assertEqual(len(steps.steps), 3)
        steps.active = 2
        self.assertEqual(steps.active, 2)
        vertical = ElSteps(0, direction="Vertical", simple=True)
        vertical.add_step("A")
        vertical.add_step("B")
        self.add(vertical)
        self.show()
        self.renders(vertical)


class MenuCollapseTests(NavCase):
    def test_menu_select_and_submenu(self):
        menu = ElMenu()
        menu.add_item("home", "首页", "house")
        submenu = menu.add_submenu("system", "系统")
        submenu.add_item("user", "用户")
        submenu.add_item("role", "角色", disabled=True)
        self.add(menu)
        self.show()
        self.renders(menu)
        selected = []
        menu.select.connect(lambda index: selected.append(index))
        menu.select("home")
        self.assertEqual(selected, ["home"])
        self.assertEqual(menu.active_index, "home")
        opened = []
        menu.open.connect(lambda index: opened.append(index))
        menu.open("system")
        self.assertIn("system", menu.opened_menus)
        self.assertEqual(opened, ["system"])
        menu.close("system")
        self.assertNotIn("system", menu.opened_menus)

    def test_collapse_toggle_and_accordion(self):
        collapse = ElCollapse()
        collapse.add_item("基本信息", "info", "内容 A")
        collapse.add_item("高级设置", "advanced", "内容 B")
        self.add(collapse)
        self.show()
        self.renders(collapse)
        self.assertEqual(collapse.active_names, [])
        events = []
        collapse.changed.connect(lambda names: events.append(list(names)))
        collapse._toggle_item(collapse.items[0])
        self.assertEqual(collapse.active_names, ["info"])
        collapse._toggle_item(collapse.items[1])
        self.assertEqual(collapse.active_names, ["info", "advanced"])
        collapse._toggle_item(collapse.items[0])
        self.assertEqual(collapse.active_names, ["advanced"])

        accordion = ElCollapse(accordion=True)
        accordion.add_item("A", "a", "a")
        accordion.add_item("B", "b", "b")
        self.add(accordion)
        accordion._toggle_item(accordion.items[0])
        accordion._toggle_item(accordion.items[1])
        self.assertEqual(accordion.active_names, ["b"])
        self.assertTrue(events)


class PaginationTests(NavCase):
    def test_paging_events_and_page_size(self):
        pager = ElPagination(1, 10, 200)
        self.add(pager)
        self.show()
        self.renders(pager)
        self.assertEqual(pager.page_count, 20)
        current_events = []
        size_events = []
        changed = []
        pager.current_changed.connect(lambda page: current_events.append(page))
        pager.size_changed.connect(lambda size: size_events.append(size))
        pager.changed.connect(lambda page, size: changed.append((page, size)))
        pager.next_page()
        self.assertEqual(pager.current_page, 2)
        self.assertEqual(current_events, [2])
        pager.prev_page()
        self.assertEqual(pager.current_page, 1)
        pager.set_current_page(9, emit=True)
        self.assertEqual(pager.current_page, 9)
        self.assertEqual(current_events[-1], 9)
        pager.set_page_size(20, emit=True)
        self.assertEqual(pager.page_size, 20)
        self.assertEqual(pager.page_count, 10)
        self.assertEqual(size_events, [20])
        self.assertEqual(changed[-1], (9, 20))
        pager.current_page = 50
        self.assertEqual(pager.current_page, 10)  # 钳制到末页
        self.renders(pager)


class HelpersTests(NavCase):
    def test_backtop_visibility_and_click(self):
        scroll = QScrollArea()
        scroll.setWidgetResizable(True)
        content = QWidget()
        content.setMinimumHeight(900)
        scroll.setWidget(content)
        scroll.resize(360, 220)
        self.add(scroll)
        self.show()
        backtop = ElBacktop(100, target=scroll, parent=scroll)
        clicked = []
        backtop.clicked.connect(lambda: clicked.append(True))
        scroll.verticalScrollBar().setValue(150)
        boot.process_events(app)
        self.assertTrue(backtop.isVisible())
        backtop.click()
        boot.process_events(app)
        self.assertEqual(scroll.verticalScrollBar().value(), 0)
        self.assertTrue(clicked)
        scroll.verticalScrollBar().setValue(20)
        boot.process_events(app)
        backtop.deleteLater()

    def test_anchor_links_and_click(self):
        content = QWidget()
        content.setMinimumHeight(500)
        layout = QVBoxLayout(content)
        for index in range(4):
            section = QWidget()
            section.setObjectName(f"sec-{index}")
            section.setMinimumHeight(120)
            layout.addWidget(section)
        scroll = QScrollArea()
        scroll.setWidgetResizable(True)
        scroll.setWidget(content)
        anchor = ElAnchor(scroll)
        anchor.add_link("#sec-0", "第一节")
        anchor.add_link("#sec-1", "第二节")
        anchor.add_link("#sec-2", "第三节")
        self.add(anchor)
        self.add(scroll)
        self.show()
        self.renders(anchor)
        self.assertEqual([link.href for link in anchor.links], ["#sec-0", "#sec-1", "#sec-2"])
        events = []
        anchor.changed.connect(lambda href: events.append(href))
        rect = anchor._layout_links()[1]
        _click(anchor, rect.center().x(), rect.center().y())
        self.assertEqual(anchor.active_href, "#sec-1")
        self.assertEqual(events, ["#sec-1"])

    def test_affix_properties_and_content(self):
        container = QWidget()
        container.resize(300, 200)
        affix = ElAffix(offset=12, z_index=5, content="固钉内容", parent=container)
        affix.resize(100, 40)
        events = []
        affix.changed.connect(lambda fixed: events.append(fixed))
        self.assertEqual(affix.offset, 12)
        self.assertEqual(affix.z_index, 5)
        self.assertFalse(affix.is_fixed)
        affix.update_fixed()
        boot.process_events(app)
        container.show()
        boot.process_events(app)
        affix.grab()
        affix.deleteLater()
        container.deleteLater()


if __name__ == "__main__":
    unittest.main()
