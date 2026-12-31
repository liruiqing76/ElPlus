"""ElQT 演示应用主窗口。

左/顶部导航切换页面，右上角可切换 13 套内置主题、尺寸档位与语言。
``python -m elqt.demo --screenshot artifacts/qt-shots`` 会把各页面在浅色 / 深色主题下
分别渲染为 PNG，便于离屏验收。
"""

from __future__ import annotations

import argparse
import importlib
import sys
from pathlib import Path

from PySide6.QtCore import Qt
from PySide6.QtGui import QPainter
from PySide6.QtWidgets import (
    QApplication,
    QHBoxLayout,
    QScrollArea,
    QVBoxLayout,
    QWidget,
)

from .. import ElBuiltInThemes, ElConfig, ElConfigScope, ElSize, ElSizeScope, ElTheme
from ..icons import ElIcons
from ..painting import draw_text, paint_box, to_qcolor
from ..theme import ElThemeMode, resolve_theme
from ..widget_base import ElWidget
from ..widgets import (
    ElAlert,
    ElAutoComplete,
    ElAvatar,
    ElBadge,
    ElButton,
    ElButtonGroup,
    ElCard,
    ElCheckbox,
    ElCheckboxGroup,
    ElCol,
    ElContainer,
    ElDivider,
    ElEmpty,
    ElForm,
    ElFormRule,
    ElIcon,
    ElInput,
    ElInputNumber,
    ElLink,
    ElParagraph,
    ElProgress,
    ElRadioGroup,
    ElRate,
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
)


def _log_build_error(section: str, exc: Exception) -> None:
    """记录演示页面局部构建失败（输出到 stderr，避免静默吞错）。"""
    print(f"[ElQT Demo] 构建「{section}」失败: {exc}", file=sys.stderr)


class Page(ElWidget):
    """演示页面容器：绘制 ``BgPage`` 背景并纵向排列内容。"""

    def __init__(self, parent=None) -> None:
        super().__init__(parent)
        self._layout = QVBoxLayout(self)
        self._layout.setContentsMargins(24, 20, 24, 32)
        self._layout.setSpacing(16)
        self._layout.addStretch(1)

    def add(self, widget: QWidget, stretch: int = 0) -> QWidget:
        self._layout.insertWidget(self._layout.count() - 1, widget, stretch)
        return widget

    def add_section(self, title: str) -> "ElCard":
        card = ElCard(title)
        self.add(card)
        return card

    def paint_content(self, painter: QPainter) -> None:
        painter.fillRect(self.rect(), to_qcolor(self.color("BgPage")))


def build_overview_page() -> Page:
    page = Page()
    page.add(ElTitle("ElPlus Qt · ElQT", level=2))
    page.add(
        ElParagraph(
            "PySide6 自绘 · 与 WPF / WinForms / QtCpp 同源令牌 / 主题 / 图标 / 语言包 · "
            "121 个真实控件 · 15 页 Demo"
        )
    )

    card = page.add_section("概览统计")
    row = ElRow(gutter=12)
    for value, title, suffix in [
        (121, "控件覆盖", " 个"),
        (13, "内置主题", " 套"),
        (8, "语言包", " 种"),
        (293, "图标", " 枚"),
    ]:
        col = ElCol(6)
        stat = ElStatistic(value, title=title, precision=0, suffix=suffix)
        stat.setMinimumHeight(72)
        col.add(stat)
        row.add(col)
    card.add(row)

    page.add(ElAlert("与 WPF / WinForms / QtCpp 同源", alert_type="Info", description="复用 tokens.json / locales.json / icons.json，无需重复定义外观。"))
    page.add(ElAlert("视觉体系已就绪", alert_type="Success", description="分级阴影、高光与内阴影令牌均在共享 token 数据中定义，深浅主题自动切换。"))

    pages_card = page.add_section("Demo 页面 · 15 页")
    tags = ElSpace(wrap=True)
    for label in [
        "总览",
        "基础组件",
        "展示组件",
        "表单控件",
        "日期与选择",
        "浮层反馈",
        "数据展示",
        "高级组件",
        "图表文档",
        "文档编辑",
        "AI · 对话",
        "AI · 卡片",
        "布局导航",
        "杂项辅助",
        "主题与令牌",
    ]:
        tags.add(ElTag(label))
    pages_card.add(tags)

    quality_card = page.add_section("覆盖与验证")
    quality_row = ElRow(gutter=12)
    for value, title, suffix in [(100.0, "控件覆盖", " %"), (74.6, "行为覆盖", " %")]:
        col = ElCol(6)
        stat = ElStatistic(value, title=title, precision=1, suffix=suffix)
        stat.setMinimumHeight(72)
        col.add(stat)
        quality_row.add(col)
    quality_card.add(quality_row)
    quality_card.add(ElProgress(100, progress_type="Line", status="Success"))
    quality_card.add(ElText("共享数据 · 8 语言 × 193 键 / 293 图标"))
    return page


def build_basic_page(actions: dict | None = None) -> Page:
    page = Page()
    page.add(ElTitle("基础组件", level=2))
    page.add(
        ElParagraph("按钮 / 标签 / 徽标 / 头像")
    )

    card = page.add_section("按钮 Button")
    row = ElRow(gutter=10)
    for text, kwargs in [
        ("主要", {"button_type": "Primary"}),
        ("成功", {"button_type": "Success"}),
        ("警告", {"button_type": "Warning"}),
        ("危险", {"button_type": "Danger"}),
        ("信息", {"button_type": "Info"}),
        ("默认", {}),
        ("描边", {"button_type": "Primary", "plain": True}),
        ("圆角", {"button_type": "Primary", "round_": True}),
        ("文字", {"text_button": True}),
        ("禁用", {"button_type": "Primary"}),
    ]:
        btn = ElButton(text, **kwargs)
        if text == "禁用":
            btn.setEnabled(False)
        col = ElCol(3)
        col.add(btn)
        row.add(col)
    card.add(row)

    row2 = ElRow(gutter=10)
    icon_btn = ElButton("搜索", button_type="Primary", icon="search")
    plus_btn = ElButton("", icon="plus", circle=True, button_type="Primary")
    loading_btn = ElButton("加载中", loading=True, button_type="Primary")
    link_btn = ElButton("ElLink", text_button=True, icon="link")
    for w in (icon_btn, plus_btn, loading_btn, link_btn):
        col = ElCol(6)
        col.add(w)
        row2.add(col)
    card.add(row2)

    tag_card = page.add_section("标签、徽标与头像")
    tags = ElSpace(wrap=True)
    for text, t, effect in [
        ("默认", "", "Light"),
        ("成功", "Success", "Light"),
        ("警告", "Warning", "Dark"),
        ("危险", "Danger", "Plain"),
        ("可关闭", "Primary", "Light"),
    ]:
        kwargs = {"tag_type": t or "Primary", "effect": effect}
        tag = ElTag(text, closable=(text == "可关闭"), **kwargs)
        tags.add(tag)
    tag_card.add(tags)
    row = ElHBox()
    for badge in (
        ElBadge(ElButton("消息", icon="message"), value=12),
        ElBadge(ElButton("溢出", icon="bell"), value=230, max_value=99),
        ElBadge(ElButton("红点", icon="chat-dot-round"), is_dot=True),
    ):
        from PySide6.QtWidgets import QSizePolicy

        badge.setSizePolicy(QSizePolicy.Policy.Fixed, QSizePolicy.Policy.Fixed)
        row.add_widget(badge)
    row.add_widget(ElAvatar(icon="user", shape="Circle"))
    row.add_widget(ElAvatar(icon="setting", shape="Square"))
    tag_card.add(row)
    return page
def build_display_page() -> Page:
    page = Page()
    page.add(ElTitle("展示组件", level=2))
    page.add(ElParagraph("提示 / 进度 / 分段 / 骨架 / 统计 / 分割线 / 链接 / 空状态 / 图标"))
    feedback_card = page.add_section("反馈展示")
    feedback_card.add(ElAlert("这是一条信息提示", alert_type="Info", description="支持标题、描述与可关闭操作。"))
    feedback_card.add(ElAlert("操作成功", alert_type="Success", effect="Light", show_icon=True))
    progress_row = ElHBox()
    progress_row.add_widget(ElProgress(72, progress_type="Line"), 2)
    progress_row.add_widget(ElProgress(100, progress_type="Circle", status="Success"))
    progress_row.add_widget(ElProgress(48, progress_type="Dashboard"))
    feedback_card.add(progress_row)
    seg = ElSegmented(["每日", "每周", "每月", {"label": "自定义", "disabled": True}], selected_index=1)
    feedback_card.add(seg)
    feedback_card.add(ElSkeleton(rows=2, animated=False))

    misc_card = page.add_section("其他基础控件")
    row = ElHBox()
    row.add_widget(ElStatistic(26893.5, title="活跃用户", precision=1, suffix=" 人"))
    row.add_widget(ElStatistic(92.4, title="完成率", precision=1, suffix=" %"))
    misc_card.add(row)
    misc_card.add(ElDivider(content_position="Center"))
    misc_card.add(ElLink("访问 ElPlus 仓库", href="https://github.com/", underline=True))
    misc_card.add(ElEmpty("暂无数据"))
    icon_row = ElSpace()
    for name in ("search", "setting", "delete", "edit", "download", "upload", "star-filled", "warning"):
        icon_row.add(ElIcon(name, size=18))
    misc_card.add(icon_row)
    return page


class ElHBox(QWidget):
    """演示用横向排列容器。"""

    def __init__(self, spacing: int = 12, parent=None) -> None:
        super().__init__(parent)
        from PySide6.QtWidgets import QSizePolicy

        layout = QHBoxLayout(self)
        layout.setContentsMargins(0, 0, 0, 0)
        layout.setSpacing(spacing)
        layout.addStretch(0)
        self._layout = layout
        self.setSizePolicy(QSizePolicy.Policy.Preferred, QSizePolicy.Policy.Fixed)

    def add_widget(self, widget: QWidget, stretch: int = 0) -> QWidget:
        self._layout.insertWidget(self._layout.count() - 1, widget, stretch)
        return widget


def build_form_page() -> Page:
    page = Page()
    page.add(ElTitle("表单控件", level=2))
    model = {
        "name": "张三",
        "password": "",
        "age": 24,
        "city": "sh",
        "hobbies": ["reading"],
        "gender": "male",
        "notify": True,
        "volume": 45,
        "score": 4,
    }
    form = ElForm(model, label_width=88)
    name = ElInput(model["name"], clearable=True, prefix_icon="user")
    form.add_field(
        "name",
        "用户名",
        name,
        rules=[ElFormRule(required=True), ElFormRule(min_length=2, trigger="Change")],
    )
    form.add_field(
        "password",
        "密码",
        ElInput("", input_type="password", show_password=True, placeholder="请输入密码"),
    )
    form.add_field("age", "年龄", ElInputNumber(24, min_value=0, max_value=120), rules=[{"min": 18}])
    city = ElSelect(placeholder="请选择城市", clearable=True)
    city.set_options(
        [
            {"label": "北京", "value": "bj"},
            {"label": "上海", "value": "sh"},
            {"label": "广州", "value": "gz"},
            {"label": "深圳", "value": "sz"},
        ]
    )
    city.value = model["city"]
    form.add_field("city", "城市", city, rules=[ElFormRule(required=True)])
    hobbies = ElCheckboxGroup(model["hobbies"])
    hobbies.add_option("阅读", "reading")
    hobbies.add_option("音乐", "music")
    hobbies.add_option("运动", "sports", button=True)
    form.add_field("hobbies", "爱好", hobbies)
    gender = ElRadioGroup(model["gender"])
    gender.add_option("男", "male")
    gender.add_option("女", "female")
    gender.add_option("保密", "secret", button=True)
    form.add_field("gender", "性别", gender)
    form.add_field("notify", "通知", ElSwitch(model["notify"], active_text="开", inactive_text="关"))
    page.add(form)
    return page
def build_datetime_page() -> Page:
    page = Page()
    page.add(ElTitle("日期与选择", level=2))
    card = page.add_section("选择与评分")
    row = ElHBox()
    slider = ElSlider(45, show_stops=True)
    row.add_widget(ElText("音量"), 0)
    row.add_widget(slider, 1)
    row.add_widget(ElRate(4, allow_half=True, show_score=True, texts=["差", "一般", "好", "很好", "极好"]))
    card.add(row)
    ac = ElAutoComplete("", placeholder="输入关键字搜索", suggestions=["Element Plus", "ElPlus", "ElQT", "PySide6"])
    card.add(ac)

    # 日期时间控件（若模块存在）
    try:
        from ..widgets.date_time import ElCalendar, ElDatePicker, ElTimePicker, ElTimeSelect
    except Exception as exc:
        _log_build_error("日期时间", exc)
        ElCalendar = None
    if ElCalendar is not None:
        dt_card = page.add_section("日期时间")
        import datetime as _dt

        row = ElHBox()
        dp = ElDatePicker(_dt.date(2026, 12, 30), placeholder="选择日期")
        row.add_widget(dp, 1)
        row.add_widget(ElDatePicker((_dt.date(2026, 12, 1), _dt.date(2026, 12, 20)), picker_type="DateRange"), 1)
        dt_card.add(row)
        row2 = ElHBox()
        row2.add_widget(ElTimePicker(_dt.time(9, 30, 0)), 1)
        row2.add_widget(ElTimeSelect(value="09:00"), 1)
        dt_card.add(row2)
        dt_card.add(ElCalendar(_dt.date(2026, 12, 30)))
    return page


def build_feedback_page(actions: dict | None = None) -> Page:
    page = Page()
    page.add(ElTitle("浮层与反馈", level=2))
    page.add(ElParagraph("所有浮层统一经 ElOverlayManager 管理：Tooltip、Popover、Dropdown、Popconfirm、Dialog、Drawer、Message、Notification、MessageBox 与 Loading。"))
    card = page.add_section("浮层触发")
    row = ElHBox()
    actions = actions or {}
    for name, text, kwargs in [
        ("dialog", "打开 Dialog", {"button_type": "Primary"}),
        ("drawer", "打开 Drawer", {"button_type": "Primary", "plain": True}),
        ("message", "显示 Message", {"button_type": "Success", "plain": True}),
        ("notification", "显示 Notification", {"button_type": "Warning", "plain": True}),
        ("messagebox", "MessageBox.confirm", {"button_type": "Danger", "plain": True}),
        ("loading", "显示 Loading", {}),
    ]:
        btn = ElButton(text, **kwargs)
        if name in actions:
            btn.clicked.connect(actions[name])
        row.add_widget(btn)
    card.add(row)
    row2 = ElHBox()
    tip_btn = ElButton("Hover Tooltip")
    row2.add_widget(tip_btn)
    pop_btn = ElButton("Popover")
    row2.add_widget(pop_btn)
    dd_btn = ElButton("Dropdown")
    row2.add_widget(dd_btn)
    pc_btn = ElButton("Popconfirm")
    row2.add_widget(pc_btn)
    card.add(row2)
    _build_anchored_overlays(tip_btn, pop_btn, dd_btn, pc_btn)
    section = page.add_section("反馈样式预览")
    for t, label in (("Info", "信息"), ("Success", "成功"), ("Warning", "警告"), ("Error", "错误")):
        section.add(ElAlert(f"{label}提示文案", alert_type=t, effect="Light", show_icon=True))
    return page


def _build_anchored_overlays(tip_btn, pop_btn, dd_btn, pc_btn) -> None:
    """把 Tooltip / Popover / Dropdown / Popconfirm 绑定到演示按钮。"""
    from ..overlay import ElDropdown, ElPopconfirm, ElPopover, ElTooltip

    tooltip = ElTooltip(tip_btn, "这是鼠标悬浮提示", placement="Top", trigger="Hover", parent=tip_btn)
    tooltip.show_arrow = True
    popover = ElPopover(pop_btn, "弹出框标题", "支持标题与正文内容的弹出框。", width=240, parent=pop_btn)
    popover.bind_trigger(pop_btn, "Click")
    dropdown = ElDropdown(
        dd_btn,
        [
            {"text": "复制", "command": "copy"},
            {"text": "粘贴", "command": "paste"},
            {"text": "删除", "command": "delete", "divided": True},
        ],
        parent=dd_btn,
    )
    dropdown.bind_trigger(dd_btn, "Click")
    popconfirm = ElPopconfirm(pc_btn, "确定要删除吗？", parent=pc_btn)
    popconfirm.bind_trigger(pc_btn, "Click")


def build_data_page() -> Page:
    page = Page()
    page.add(ElTitle("数据与导航", level=2))
    # 数据展示
    try:
        from ..widgets.data_display import ElDescriptions, ElTable, ElTimeline

        card = page.add_section("表格 Table")
        table = ElTable(
            [
                {"name": "张三", "role": "前端", "city": "上海"},
                {"name": "李四", "role": "后端", "city": "北京"},
                {"name": "王五", "role": "测试", "city": "深圳"},
            ],
            stripe=True,
            border=True,
        )
        table.columns = [
            {"label": "姓名", "prop": "name"},
            {"label": "角色", "prop": "role"},
            {"label": "城市", "prop": "city"},
        ]
        table.setMinimumHeight(180)
        card.add(table)

        card2 = page.add_section("描述列表与时间线")
        desc = ElDescriptions(column=3, border=True)
        desc.add_item("用户名", "张三")
        desc.add_item("手机号", "138****8000")
        desc.add_item("城市", "上海")
        desc.add_item("备注", "支持跨列显示较长的说明内容", span=2)
        card2.add(desc)
        timeline = ElTimeline()
        timeline.add_item("2026-12-29", "提交需求")
        timeline.add_item("2026-12-30", "完成 ElQT 组件库", item_type="Success")
        timeline.setMinimumHeight(140)
        card2.add(timeline)
    except Exception as exc:
        _log_build_error("高级组件-数据展示", exc)

    # 导航
    try:
        from ..widgets.navigation import ElBreadcrumb, ElCollapse, ElPagination, ElSteps, ElTabs

        card = page.add_section("标签页与分页")
        tabs = ElTabs()
        pane1 = tabs.add_tab("概览")
        pane1.add(ElParagraph("标签页内容区域：支持多面板切换与自定义内容。"))
        pane2 = tabs.add_tab("配置")
        pane2.add(ElParagraph("第二个面板。"))
        tabs.setMinimumHeight(150)
        card.add(tabs)
        card.add(ElPagination(total=126, current_page=3, page_size=10))
        steps = ElSteps(active=1)
        steps.add_step("提交", "填写基础信息")
        steps.add_step("审核", "等待审核")
        steps.add_step("完成", "发布上线")
        card.add(steps)
        breadcrumb = ElBreadcrumb()
        breadcrumb.add_item("首页")
        breadcrumb.add_item("组件")
        breadcrumb.add_item("高级组件")
        card.add(breadcrumb)
    except Exception as exc:
        _log_build_error("高级组件-导航", exc)
    return page


def build_advanced_page() -> Page:
    page = Page()
    page.add(ElTitle("高级组件", level=2))
    # 高级输入
    try:
        from ..widgets.inputs_extra import ElCascader, ElColorPicker, ElInputTag, ElTransfer, ElTreeSelect, ElUpload

        card = page.add_section("高级录入")
        row = ElHBox()
        cascader = ElCascader(
            [
                {"label": "浙江", "value": "zj", "children": [{"label": "杭州", "value": "hz"}, {"label": "宁波", "value": "nb"}]},
                {"label": "江苏", "value": "js", "children": [{"label": "南京", "value": "nj"}, {"label": "苏州", "value": "sz"}]},
            ],
            placeholder="请选择地区",
            clearable=True,
        )
        row.add_widget(cascader, 1)
        ts = ElTreeSelect(
            [{"id": "1", "label": "总公司", "children": [{"id": "1-1", "label": "研发部"}, {"id": "1-2", "label": "市场部"}]}],
            placeholder="请选择部门",
            clearable=True,
        )
        row.add_widget(ts, 1)
        row.add_widget(ElColorPicker("#409EFF"))
        card.add(row)
        row2 = ElHBox()
        row2.add_widget(ElInputTag(["Vue", "TypeScript"], placeholder="输入标签后回车"), 1)
        card.add(row2)
        transfer = ElTransfer(
            [{"key": f"k{i}", "label": f"成员 {i}"} for i in range(1, 8)],
            value=["k2", "k5"],
        )
        transfer.setMinimumHeight(240)
        card.add(transfer)
        upload = ElUpload(drag=True, tip="仅支持 PNG / JPG 文件")
        upload.setMinimumHeight(150)
        card.add(upload)
    except Exception as exc:
        _log_build_error("高级组件-高级录入", exc)

    # 工业小件
    try:
        from ..widgets.industrial import ElBattery, ElGauge, ElLedLabel, ElSignal

        card = page.add_section("工业小件")
        row = ElHBox()
        row.add_widget(ElBattery(78), 0)
        row.add_widget(ElBattery(16), 0)
        row.add_widget(ElBattery(55, charging=True), 0)
        row.add_widget(ElSignal(4), 0)
        row.add_widget(ElLedLabel("运行中"), 0)
        row.add_widget(ElLedLabel("已停止", on=False), 0)
        card.add(row)
        gauges = ElHBox()
        gauges.add_widget(ElGauge(72, max=100, warn_value=85, title="CPU", unit="%"), 0)
        gauges.add_widget(ElGauge(92, max=100, warn_value=85, title="内存", unit="%"), 0)
        card.add(gauges)
    except Exception as exc:
        _log_build_error("高级组件-工业小件", exc)
    return page



def build_charts_page() -> Page:
    page = Page()
    page.add(ElTitle("图表与文档", level=2))
    page.add(ElParagraph("折线 / 柱状 / 饼图 / 雷达图"))
    try:
        from ..widgets.charts import ElChart, ElPieChart, ElRadarChart

        card = page.add_section("折线 / 柱状图")
        chart = ElChart(
            [
                {"name": "销量", "data": [120, 200, 150, 260, 180]},
                {"name": "成本", "data": [80, 110, 95, 140, 105]},
            ],
            categories=["1月", "2月", "3月", "4月", "5月"],
            chart_type="Line",
            title="月度趋势",
            smooth=True,
        )
        chart.setMinimumHeight(260)
        card.add(chart)

        card = page.add_section("饼图与雷达图")
        row = ElHBox()
        pie = ElPieChart(
            [
                {"name": "桌面端", "value": 42},
                {"name": "移动端", "value": 31},
                {"name": "其他", "value": 27},
            ],
            donut=True,
            center_text="100%",
            title="平台占比",
        )
        pie.setMinimumHeight(230)
        row.add_widget(pie, 1)
        radar = ElRadarChart(
            ["性能", "易用", "生态", "成本", "扩展"],
            series=[{"name": "方案 A", "values": [85, 70, 90, 65, 78]}],
            title="能力评估",
        )
        radar.setMinimumHeight(230)
        row.add_widget(radar, 1)
        card.add(row)
    except Exception as exc:
        _log_build_error("图表与文档-图表", exc)
    return page


def build_document_page() -> Page:
    page = Page()
    page.add(ElTitle("文档与编辑", level=2))
    page.add(ElParagraph("Markdown / 富文本"))
    try:
        from ..widgets.document import ElMarkdown, ElRichText

        card = page.add_section("Markdown 与富文本")
        row = ElHBox()
        md = ElMarkdown(
            "## 快速开始\n\nElQT 支持 **Markdown** 流式渲染与 `代码` 片段。\n\n- 令牌驱动主题\n- 零第三方依赖\n- 与 ElPlus 共享数据",
            streaming=True,
        )
        md.setMinimumHeight(200)
        row.add_widget(md, 1)
        rt = ElRichText(
            "<b>富文本编辑器</b>：支持加粗、斜体、下划线、标题、列表与对齐。",
            placeholder="请输入内容",
        )
        rt.setMinimumHeight(200)
        row.add_widget(rt, 1)
        card.add(row)
    except Exception as exc:
        _log_build_error("图表与文档-文档", exc)
    return page


def build_ai_page() -> Page:
    page = Page()
    page.add(ElTitle("AI 场景组件", level=2))
    try:
        from ..widgets.ai_widgets import (
            ElAgentPlan,
            ElAgentTree,
            ElApprovalCard,
            ElArtifactCard,
            ElChatStream,
            ElCitationList,
            ElContextMeter,
            ElDiffView,
            ElInlineAiToolbar,
            ElModelPicker,
            ElPromptComposer,
            ElReasoningTrace,
            ElSuggestionChips,
            ElTerminalView,
            ElToolCallCard,
        )

        card = page.add_section("对话与输入")
        chat = ElChatStream(
            [
                {"role": "user", "content": "帮我总结这份季度报告的重点"},
                {"role": "assistant", "content": "重点包括收入增长 18%、成本下降 6%，以及华东区新签客户增加。"},
            ]
        )
        chat.setMinimumHeight(220)
        card.add(chat)
        composer = ElPromptComposer(
            "继续分析下季度风险",
            placeholder="输入提示词，Ctrl+Enter 发送",
            models=["gpt-4.1", "claude-sonnet", "deepseek-v4"],
        )
        composer.setMinimumHeight(130)
        card.add(composer)

    except Exception as exc:
        _log_build_error("AI 场景组件-对话", exc)
    return page


def build_ai_cards_page() -> Page:
    page = Page()
    page.add(ElTitle("AI · 推理与卡片", level=2))
    page.add(ElParagraph("推理轨迹 / 工具调用 / 差异 / 引用 / 计划 / 产物 / 审批 / 代理树 / 上下文 / 模型 / 终端"))
    try:
        from ..widgets.ai_widgets import (
            ElAgentPlan,
            ElAgentTree,
            ElApprovalCard,
            ElArtifactCard,
            ElCitationList,
            ElContextMeter,
            ElDiffView,
            ElInlineAiToolbar,
            ElModelPicker,
            ElReasoningTrace,
            ElSuggestionChips,
            ElTerminalView,
            ElToolCallCard,
        )

        card = page.add_section("推理、工具调用与差异")
        row = ElHBox()
        trace = ElReasoningTrace(
            [
                {"title": "读取需求", "content": "整理用户目标与约束"},
                {"title": "检索代码", "content": "定位相关组件与测试"},
            ],
            expanded=True,
        )
        trace.setMinimumHeight(160)
        row.add_widget(trace, 1)
        call = ElToolCallCard(
            "search_files",
            arguments={"pattern": "ElChart", "path": "src"},
            result="匹配 6 个文件",
            status="Success",
            expanded=True,
        )
        call.setMinimumHeight(160)
        row.add_widget(call, 1)
        card.add(row)
        diff = ElDiffView(
            "def greet(name):\n    return 'Hi ' + name",
            "def greet(name: str) -> str:\n    return f'Hello, {name}!'",
            filename="greet.py",
            language="python",
        )
        diff.setMinimumHeight(150)
        card.add(diff)
        citations = ElCitationList(
            [
                {"title": "ElPlus 架构说明", "source": "docs/STANDARDS.md", "snippet": "三级令牌与主题数据化约束。"},
            ]
        )
        card.add(citations)

        card = page.add_section("代理计划、产物与审批")
        row = ElHBox()
        plan = ElAgentPlan(
            [
                {"title": "需求分析", "status": "Done"},
                {"title": "实现组件", "status": "Running"},
                {"title": "回归测试", "status": "Pending"},
            ],
            title="任务计划",
        )
        plan.setMinimumHeight(160)
        row.add_widget(plan, 1)
        artifacts = ElArtifactCard(
            "季度报告",
            filename="q4-report.pdf",
            artifact_type="PDF",
            size_bytes=24576,
            description="自动生成的季度经营分析报告",
            actions=[{"label": "下载", "name": "download"}],
        )
        artifacts.setMinimumHeight(160)
        row.add_widget(artifacts, 1)
        card.add(row)
        row = ElHBox()
        approval = ElApprovalCard(
            "差旅报销",
            description="上海出差 · 12 月 26 日 - 12 月 28 日",
            requester="张三",
            amount=1280,
            details={"交通": "680 元", "住宿": "600 元"},
        )
        approval.setMinimumHeight(220)
        row.add_widget(approval, 1)
        tree = ElAgentTree(
            [
                {
                    "name": "主代理",
                    "status": "Running",
                    "model": "gpt-4.1",
                    "tokens": 1240,
                    "children": [
                        {"name": "检索代理", "status": "Done", "model": "gpt-4.1-mini", "tokens": 320},
                        {"name": "编码代理", "status": "Running", "model": "gpt-4.1", "tokens": 860},
                    ],
                }
            ],
            title="代理树",
        )
        tree.setMinimumHeight(220)
        row.add_widget(tree, 1)
        card.add(row)

        card = page.add_section("上下文、模型与快捷操作")
        row = ElHBox()
        meter = ElContextMeter(72000, 100000)
        meter.setMinimumHeight(36)
        row.add_widget(meter, 1)
        picker = ElModelPicker(["gpt-4.1", "claude-sonnet", "deepseek-v4"], value="gpt-4.1")
        row.add_widget(picker, 0)
        card.add(row)
        chips = ElSuggestionChips(["总结要点", "生成测试", "优化代码"], title="建议操作")
        card.add(chips)
        toolbar = ElInlineAiToolbar()
        card.add(toolbar)
        terminal = ElTerminalView(title="终端输出", lines=["$ dotnet test", "Passed! 126 tests"])
        terminal.setMinimumHeight(140)
        card.add(terminal)
    except Exception as exc:
        _log_build_error("AI 场景组件-卡片", exc)
    return page


def build_layout_page() -> Page:
    page = Page()
    page.add(ElTitle("布局与导航", level=2))
    try:
        from ..widgets.misc import (
            ElPathPicker,
            ElSearchBox,
            ElSidePanel,
            ElSplitter,
            ElStatusBar,
            ElToolBar,
            ElWizard,
        )

        card = page.add_section("工具条、状态栏与向导")
        toolbar = ElToolBar()
        toolbar.add_button("新建", icon="plus")
        toolbar.add_separator()
        toolbar.add_button("保存", icon="check")
        toolbar.add_button("删除", icon="delete")
        card.add(toolbar)
        status = ElStatusBar()
        status.add_left("就绪")
        status.add_right("Ln 1, Col 1")
        status.set_message("已保存")
        card.add(status)
        wizard = ElWizard()
        wizard.add_step("选择模板", None, "从模板开始")
        wizard.add_step("填写信息", None, "完善内容")
        wizard.setMinimumHeight(190)
        card.add(wizard)

        card = page.add_section("分割面板、侧栏与搜索")
        splitter = ElSplitter(
            panels=[ElText("左侧面板（可拖拽分隔条）"), ElText("右侧面板")], ratio=0.4
        )
        splitter.setMinimumHeight(110)
        card.add(splitter)
        row = ElHBox()
        row.add_widget(ElSearchBox("", placeholder="搜索组件", clearable=True, button_text="搜索"), 1)
        row.add_widget(ElPathPicker("C:/Users/demo/docs"), 1)
        card.add(row)
        side = ElSidePanel("属性面板", position="Right", size=240)
        side.add(ElText("侧边面板内容"))
        side.setMinimumHeight(120)
        card.add(side)
    except Exception as exc:
        _log_build_error("布局与导航", exc)
    return page


def build_misc_page() -> Page:
    page = Page()
    page.add(ElTitle("杂项与辅助组件", level=2))
    try:
        from ..widgets.image_cropper import ElImageCropper
        from ..widgets.misc import (
            ElListBox,
            ElNotificationCenter,
            ElScrollbar,
            ElWatermark,
        )
        from ..widgets import ElKbd, ElNoticeBar, ElPinBox

        card = page.add_section("新增组件 · Kbd / NoticeBar / PinBox")
        kbd_row = ElHBox()
        for kbd in (
            ElKbd("Ctrl"),
            ElKbd("Shift"),
            ElKbd("P"),
            ElKbd("Small", size="Small"),
            ElKbd("Large", size="Large"),
        ):
            kbd_row.add_widget(kbd)
        card.add(kbd_row)
        card.add(
            ElNoticeBar(
                "系统将于今晚 22:00 进行例行维护，预计持续 30 分钟。",
                notice_type="Warning",
                closable=True,
            )
        )
        card.add(
            ElNoticeBar(
                "版本 v1.4.0 已发布：新增 PinBox / NoticeBar / Kbd 三个组件。",
                notice_type="Success",
            )
        )
        pin_row = ElHBox()
        pin = ElPinBox(length=6, value="12")
        pin_row.add_widget(pin)
        pin_row.add_widget(ElPinBox(length=4, mask=True, value="2026"))
        pin_row.add_widget(ElPinBox(length=4, size="Small", value="2026"))
        pin_row.add_widget(ElPinBox(length=4, size="Large"))
        card.add(pin_row)

        card = page.add_section("列表与通知中心")
        row = ElHBox()
        listbox = ElListBox(
            [
                {"label": "基础组件", "value": "basic"},
                {"label": "表单控件", "value": "form"},
                {"label": "高级组件", "value": "advanced"},
            ],
            value="form",
        )
        listbox.setMinimumHeight(150)
        row.add_widget(listbox, 1)
        center = ElNotificationCenter()
        center.add("部署完成", "v0.1.0 已发布到测试环境", message_type="Success")
        center.add("构建提醒", "有 2 条新告警待处理", message_type="Warning")
        center.setMinimumHeight(170)
        row.add_widget(center, 1)
        card.add(row)

        card = page.add_section("水印与图片裁剪")
        row = ElHBox()
        from PySide6.QtGui import QImage

        image = QImage(320, 180, QImage.Format.Format_ARGB32)
        image.fill(to_qcolor(ElTheme.color("Primary")))
        cropper = ElImageCropper(image)
        cropper.setMinimumHeight(220)
        row.add_widget(cropper, 1)
        watermark = ElWatermark(text="ElPlus")
        watermark.add(ElText("受水印保护的内容区"))
        watermark.setMinimumHeight(220)
        row.add_widget(watermark, 1)
        card.add(row)
        scrollbar = ElScrollbar("Vertical", value=30, maximum=100)
        scrollbar.setFixedWidth(18)
        scrollbar.setFixedHeight(100)
        card.add(scrollbar)
    except Exception as exc:
        _log_build_error("杂项与辅助组件", exc)
    return page

class _ThemePreviewSwatches(ElWidget):
    """主题卡内的语义色预览条：用该主题解析后的调色板直接绘制 9 枚色块。"""

    def __init__(self, spec, parent=None) -> None:
        super().__init__(parent)
        self._palette = resolve_theme(spec).palette
        self.setMinimumHeight(42)

    def paint_content(self, painter: QPainter) -> None:
        from PySide6.QtCore import QRectF

        rect = QRectF(self.rect())
        names = ["Primary", "Success", "Warning", "Danger", "Info", "BgPage", "BgBase", "TextPrimary", "Border"]
        gap = 6.0
        chip_w = max(8.0, (rect.width() - gap * (len(names) - 1)) / len(names))
        chip_h = min(32.0, max(12.0, rect.height() - 4.0))
        y = (rect.height() - chip_h) / 2.0
        border = self._palette["BorderLight"] if "BorderLight" in self._palette else self._palette["Primary"]
        for index, name in enumerate(names):
            color = self._palette[name] if name in self._palette else self._palette["Primary"]
            paint_box(
                painter,
                QRectF(index * (chip_w + gap), y, chip_w, chip_h),
                bg=color,
                border=border,
                border_width=1.0,
                radius=4.0,
            )


def build_themes_page() -> Page:
    """主题与令牌页：展示全部内置主题的解析后色板并支持一键切换。"""
    page = Page()
    page.add(ElTitle("主题与令牌", level=2))
    page.add(
        ElParagraph(
            "13 套内置主题全部由共享 tokens.json 数据驱动：主题是数据而不是代码，"
            "每张卡片直接展示该主题解析后的主色 / 语义色 / 表面色，点击即可整站切换。"
        )
    )
    from PySide6.QtWidgets import QGridLayout

    grid_host = QWidget()
    grid = QGridLayout(grid_host)
    grid.setContentsMargins(0, 0, 0, 0)
    grid.setHorizontalSpacing(14)
    grid.setVerticalSpacing(14)
    for index, spec in enumerate(ElBuiltInThemes.all()):
        card = ElCard(spec.name)
        card.add(_ThemePreviewSwatches(spec, card))
        card.add(ElParagraph(spec.description or ""))
        tags = ElSpace(wrap=True)
        tags.add(ElTag(spec.mode, tag_type="Info"))
        tags.add(ElTag(spec.primary_color.to_hex().upper(), tag_type="Primary"))
        tags.add(ElTag(f"{float(spec.token_overrides.get('ElCornerRadiusBase', 4)):g}px 圆角"))
        card.add(tags)
        button = ElButton("应用此主题", button_type="Primary")
        name = spec.name
        button.clicked.connect(lambda _checked=False, target=name: ElTheme.apply_theme(target))
        card.add(button)
        grid.addWidget(card, index // 3, index % 3)
    page.add(grid_host)

    palette_card = page.add_section("运行时调色板与控件预览")
    preview_row = ElHBox()
    for label, token in [
        ("主色", "Primary"),
        ("成功", "Success"),
        ("警告", "Warning"),
        ("危险", "Danger"),
        ("信息", "Info"),
    ]:
        preview_row.add_widget(ElTag(label, tag_type=token if token != "Primary" else "Primary"))
    preview_row.add_widget(ElButton("主按钮", button_type="Primary"))
    preview_row.add_widget(ElButton("朴素按钮", plain=True))
    preview_row.add_widget(ElSwitch(True))
    palette_card.add(preview_row)
    palette_card.add(
        ElAlert(
            "主题切换即时生效",
            alert_type="Info",
            description="所有控件颜色 / 圆角 / 尺寸均来自语义令牌，切换后自动重绘，无需重建页面。",
        )
    )
    return page


def build_all_pages(actions: dict | None = None, window=None) -> list[tuple[str, Page]]:
    """构建全部演示页面：``[(key, page), ...]``。"""
    pages: list[tuple[str, Page]] = [
        ("overview", build_overview_page()),
        ("basic", build_basic_page(actions)),
        ("display", build_display_page()),
        ("form", build_form_page()),
        ("datetime", build_datetime_page()),
        ("feedback", build_feedback_page(actions)),
        ("data", build_data_page()),
        ("advanced", build_advanced_page()),
        ("charts", build_charts_page()),
        ("document", build_document_page()),
        ("ai", build_ai_page()),
        ("ai-cards", build_ai_cards_page()),
        ("layout", build_layout_page()),
        ("misc", build_misc_page()),
        ("themes", build_themes_page()),
    ]
    return pages

class DemoWindow(ElWidget):
    """演示主窗口：顶部工具栏 + 页面切换 + 可滚动内容区。"""

    def __init__(self, actions: dict | None = None, parent=None) -> None:
        super().__init__(parent)
        self.resize(1180, 800)
        self.setWindowTitle("ElQT · ElPlus for Qt (PySide6)")
        self._actions = actions or {}
        self._pages = build_all_pages(self._actions, self)
        self._page_keys = [key for key, _ in self._pages]

        root = QVBoxLayout(self)
        root.setContentsMargins(0, 0, 0, 0)
        root.setSpacing(0)

        header = _HeaderBar(self)
        root.addWidget(header)

        body = QHBoxLayout()
        body.setContentsMargins(0, 0, 0, 0)
        body.setSpacing(0)
        self._nav = _NavRail(self, self._page_keys)
        body.addWidget(self._nav)
        from PySide6.QtWidgets import QStackedWidget

        self._stack = QStackedWidget(self)
        self._scrolls: dict[str, QScrollArea] = {}
        for key, page in self._pages:
            scroll = QScrollArea(self._stack)
            scroll.setWidgetResizable(True)
            scroll.setFrameShape(QScrollArea.Shape.NoFrame)
            scroll.setStyleSheet("QScrollArea { border: none; background: transparent; }")
            scroll.viewport().setAutoFillBackground(False)
            scroll.viewport().setStyleSheet("background: transparent;")
            scroll.setWidget(page)
            self._stack.addWidget(scroll)
            self._scrolls[key] = scroll
        body.addWidget(self._stack, 1)
        root.addLayout(body, 1)

        self._current_key: str | None = None
        self.select_page(self._page_keys[0])
        self._nav.selected_changed.connect(self.select_page)
        self._header = header

    @property
    def pages(self) -> dict[str, Page]:
        return dict(self._pages)

    def select_page(self, key: str) -> None:
        if key == self._current_key:
            return
        page = dict(self._pages).get(key)
        if page is None:
            return
        self._current_key = key
        self._stack.setCurrentWidget(self._scrolls[key])
        self._nav.set_selected(key)
        header = getattr(self, "_header", None)
        if header is not None:
            header.set_page_title(key)

    def paint_content(self, painter: QPainter) -> None:
        painter.fillRect(self.rect(), to_qcolor(self.color("BgPage")))


class _HeaderBar(ElWidget):
    """顶部栏：标题 + 主题 / 尺寸 / 语言选择。"""

    def __init__(self, window: "DemoWindow") -> None:
        super().__init__(window)
        self._window = window
        self.setFixedHeight(64)
        layout = QHBoxLayout(self)
        layout.setContentsMargins(20, 0, 20, 0)
        layout.setSpacing(12)
        icon = ElIcon("element-plus", size=26)
        icon.icon_color = self.color("Primary")
        self._icon = icon
        layout.addWidget(icon)
        self._title = ElText("ElQT 演示", text_type="Primary")
        self._title.setStyleSheet("font-weight: 600;")
        layout.addWidget(self._title)
        self._spacer = QWidget()
        self._spacer.setSizePolicy(self._spacer.sizePolicy().horizontalPolicy().Expanding, self._spacer.sizePolicy().verticalPolicy())
        layout.addWidget(self._spacer, 1)

        self._theme_select = ElSelect(parent=self)
        self._theme_select.set_options([t.name for t in ElBuiltInThemes.all()])
        self._theme_select.setFixedWidth(130)
        self._theme_select.value = ElTheme.current_theme().name
        self._theme_select.changed.connect(self._on_theme_selected)
        layout.addWidget(self._theme_select)

        self._size_seg = ElSegmented(["Small", "Default", "Large"], selected_index=1)
        self._size_seg.selection_changed.connect(self._on_size_changed)
        layout.addWidget(self._size_seg)

        self._locale_select = ElSelect(parent=self)
        self._locale_select.set_options(["zh-CN", "en-US", "zh-TW", "ja-JP", "ko-KR", "fr-FR", "de-DE", "es-ES"])
        self._locale_select.value = ElConfig.default_locale
        self._locale_select.setFixedWidth(110)
        self._locale_select.changed.connect(self._on_locale_changed)
        layout.addWidget(self._locale_select)

    def _on_theme_selected(self, name) -> None:
        ElTheme.apply_theme(name or "Light")
        current = ElTheme.current_theme().name
        if self._theme_select.value != current:
            self._theme_select.value = current

    def _on_size_changed(self, index, *_args) -> None:
        mapping = {0: ElSize.SMALL, 1: ElSize.DEFAULT, 2: ElSize.LARGE}
        size = mapping.get(index, ElSize.DEFAULT) if isinstance(index, int) else ElSize.DEFAULT
        ElConfig.default_size = size
        ElSizeScope.set_size(self._window, size)
        self._window.updateGeometry()
        self._window.update()

    def _on_locale_changed(self, name) -> None:
        ElConfig.default_locale = str(name or "zh-CN")
        ElConfigScope.set_locale(self._window, ElConfig.default_locale)
        for widget in self._window.findChildren(QWidget):
            widget.update()

    def set_page_title(self, key: str) -> None:
        self.update()

    def paint_content(self, painter: QPainter) -> None:
        rect = self.rect()
        painter.fillRect(rect, to_qcolor(self.color("BgBase")))
        painter.setPen(to_qcolor(self.color("BorderLight")))
        painter.drawLine(0, rect.height() - 1, rect.width(), rect.height() - 1)


class _NavRail(ElWidget):
    """左侧导航栏。"""

    def __init__(self, window: "DemoWindow", keys: list[str]) -> None:
        super().__init__(window)
        from .._signal import ElSignal

        self.selected_changed = ElSignal()
        self._keys = list(keys)
        self._labels = {
            "overview": ("总览", "grid"),
            "basic": ("基础组件", "grid"),
            "display": ("展示组件", "view"),
            "form": ("表单控件", "edit"),
            "datetime": ("日期与选择", "clock"),
            "feedback": ("浮层反馈", "message"),
            "data": ("数据展示", "data-analysis"),
            "advanced": ("高级组件", "operation"),
            "charts": ("图表文档", "data-analysis"),
            "document": ("文档编辑", "document"),
            "ai": ("AI · 对话", "magic-stick"),
            "ai-cards": ("AI · 卡片", "magic-stick"),
            "layout": ("布局导航", "menu"),
            "misc": ("杂项辅助", "tools"),
            "themes": ("主题与令牌", "brush"),
        }
        self._selected = self._keys[0]
        self._rects: list[tuple[str, object]] = []
        self.setFixedWidth(224)

    def set_selected(self, key: str) -> None:
        self._selected = key
        self.update()

    def paint_content(self, painter: QPainter) -> None:
        rect = self.rect()
        painter.fillRect(rect, to_qcolor(self.color("BgBase")))
        painter.setPen(to_qcolor(self.color("BorderLight")))
        painter.drawLine(rect.width() - 1, 0, rect.width() - 1, rect.height())
        y = 16.0
        item_h = 44.0
        self._rects = []
        for key in self._keys:
            label, icon = self._labels.get(key, (key, "menu"))
            item = QRectFCompat(12.0, y, rect.width() - 24.0, item_h)
            selected = key == self._selected
            bg = self.color("PrimaryLight9") if selected else None
            if bg is not None:
                paint_box(painter, item, bg=bg, border=bg, border_width=0.0, radius=float(self.token("ElCornerRadiusBase")))
            fg = self.color("Primary") if selected else self.color("TextRegular")
            ElIcons.paint(painter, QRectFCompat(item.left() + 12, item.center().y() - 9, 18, 18), icon, fg)
            draw_text(
                painter,
                QRectFCompat(item.left() + 40, item.top(), item.width() - 48, item.height()),
                label,
                self.make_font("ElFontSizeBase", 600 if selected else 400),
                fg,
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            )
            self._rects.append((key, item))
            y += item_h + 4.0

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            for key, rect in self._rects:
                if rect.contains(event.position()):
                    if key != self._selected:
                        self._selected = key
                        self.update()
                        self.selected_changed.emit(key)
                    event.accept()
                    return
        super().mouseReleaseEvent(event)


class QRectFCompat:
    """轻量 QRectF 工厂（避免在模块顶部重复导入）。"""

    def __new__(cls, x, y, w, h):
        from PySide6.QtCore import QRectF

        return QRectF(x, y, w, h)


def _default_actions(window: "DemoWindow") -> dict:
    from ..feedback import ElDialog, ElDrawer, ElLoading, ElMessage, ElMessageBox, ElNotification
    from ..overlay import ElDropdown, ElPopconfirm, ElPopover, ElTooltip

    def show_dialog():
        dlg = ElDialog("对话框标题", width=420)
        dlg.add(ElParagraph("这是一个由 ElOverlayManager 统一管理的对话框，可拖拽、可 Esc 关闭。"))
        btn_row = ElHBox()
        btn_row.add_widget(ElButton("取消", button_type="Info", plain=True))
        btn_row.add_widget(ElButton("确定", button_type="Primary"))
        dlg.add(btn_row)
        dlg.open(window)

    def show_drawer():
        drawer = ElDrawer("抽屉标题", direction="Right", size=380)
        drawer.add(ElParagraph("抽屉内容区：适合放置表单或详情。"))
        drawer.open(window)

    return {
        "dialog": show_dialog,
        "drawer": show_drawer,
        "message": lambda: ElMessage.success("操作成功", window=window),
        "notification": lambda: ElNotification.show("通知", "这是一条通知消息", "Info", window=window),
        "messagebox": lambda: ElMessageBox.confirm("确定要删除这条记录吗？", window=window),
        "loading": lambda: _toggle_loading(window),
    }


_loading_handle = {"handle": None}


def _toggle_loading(window) -> None:
    from ..feedback import ElLoading

    handle = _loading_handle.get("handle")
    if handle is not None and handle.is_open:
        handle.close()
        _loading_handle["handle"] = None
    else:
        handle = ElLoading.show(window, "加载中…")
        _loading_handle["handle"] = handle


def run(argv: list[str] | None = None) -> int:
    """程序入口：解析参数并启动演示窗口或执行离屏截图。"""
    parser = argparse.ArgumentParser(description="ElQT 演示程序")
    parser.add_argument("--screenshot", metavar="DIR", help="离屏截图输出目录")
    parser.add_argument("--theme", default="Light", help="截图/启动主题（默认 Light）")
    parser.add_argument("--all-themes", action="store_true", help="截图为全部 13 套内置主题各生成一份")
    args = parser.parse_args(argv if argv is not None else sys.argv[1:])

    app = QApplication.instance() or QApplication(sys.argv[:1])
    ElTheme.apply(args.theme if ElBuiltInThemes.try_find(args.theme) else "Light")

    if args.screenshot:
        from ..feedback import ElDialog

        out_dir = Path(args.screenshot)
        out_dir.mkdir(parents=True, exist_ok=True)
        window = DemoWindow(_default_actions(None))
        window.resize(1180, 800)
        window.show()
        app.processEvents()
        themes = [t.name for t in ElBuiltInThemes.all()] if args.all_themes else ["Light", "Dark"]
        saved = []
        for theme_name in themes:
            ElTheme.apply_theme(theme_name)
            window._header._theme_select.value = theme_name
            app.processEvents()
            for index, (key, page) in enumerate(window._pages, 1):
                window.select_page(key)
                for _ in range(4):
                    app.processEvents()
                pix = window.grab()
                name = f"{index:02d}-{key}-{theme_name.lower()}.png"
                path = out_dir / name
                if pix.save(str(path)):
                    saved.append((path, pix.width(), pix.height()))
                # 附加：反馈页打开对话框的截图
                if key == "feedback" and theme_name in ("Light", "Dark"):
                    dlg = ElDialog("对话框标题", width=420)
                    dlg.add(ElParagraph("这是一个由 ElOverlayManager 统一管理的对话框。"))
                    dlg.open(window)
                    app.processEvents()
                    pix2 = window.grab()
                    path2 = out_dir / f"{index:02d}-{key}-dialog-{theme_name.lower()}.png"
                    if pix2.save(str(path2)):
                        saved.append((path2, pix2.width(), pix2.height()))
                    dlg.close()
                    app.processEvents()
        window.close()
        print(f"ElQT 截图完成：{len(saved)} 张 -> {out_dir}")
        for path, w, h in saved:
            print(f"  {path.name} {w}x{h}")
        return 0

    actions = _default_actions(None)
    window = DemoWindow(actions)
    window.show()
    return app.exec()


if __name__ == "__main__":
    raise SystemExit(run())
