#include <ElPlus/ElPlus.h>

#include <QApplication>
#include <QImage>
#include <QMap>
#include <QPainter>
#include <QtTest>
#include <functional>
#include <memory>

using namespace ElPlus;

namespace {

using Factory = std::function<QWidget*()>;

QList<QPair<QString, Factory>> allWidgetFactories() {
    QList<QPair<QString, Factory>> list;
    auto add = [&list](const QString& name, Factory f) { list.append({name, std::move(f)}); };

    add(QStringLiteral("ElAffix"), [] { return new ElAffix(); });
    add(QStringLiteral("ElAside"), [] {
        auto* w = new ElAside();
        w->add(new ElText(QStringLiteral("侧栏")));
        return w;
    });
    add(QStringLiteral("ElAlert"), [] {
        auto* w = new ElAlert(QStringLiteral("提示"), ElAlertType::Success);
        w->setDescription(QStringLiteral("操作已成功完成，请继续下一步。"));
        w->setClosable(true);
        return w;
    });
    add(QStringLiteral("ElAnchor"), [] {
        auto* w = new ElAnchor();
        w->addLink(QStringLiteral("基础用法"), QStringLiteral("#basic"));
        w->addLink(QStringLiteral("主题"), QStringLiteral("#theme"));
        w->addLink(QStringLiteral("浮层"), QStringLiteral("#overlay"));
        return w;
    });
    add(QStringLiteral("ElAutoComplete"), [] {
        auto* w = new ElAutoComplete({QStringLiteral("ElPlus"), QStringLiteral("ElQT"), QStringLiteral("Element Plus")});
        w->setPlaceholder(QStringLiteral("输入关键字"));
        w->setText(QStringLiteral("El"));
        return w;
    });
    add(QStringLiteral("ElAvatar"), [] { return new ElAvatar(QStringLiteral("El")); });
    add(QStringLiteral("ElBacktop"), [] { return new ElBacktop(); });
    add(QStringLiteral("ElBadge"), [] { return new ElBadge(QStringLiteral("12")); });
    add(QStringLiteral("ElBattery"), [] { return new ElBattery(76); });
    add(QStringLiteral("ElBreadcrumb"), [] {
        auto* w = new ElBreadcrumb();
        w->addItem(QStringLiteral("首页"), QStringLiteral("/"));
        w->addItem(QStringLiteral("组件"));
        w->addItem(QStringLiteral("面包屑"));
        return w;
    });
    add(QStringLiteral("ElButton"), [] {
        auto* w = new ElButton(QStringLiteral("主要按钮"));
        w->setButtonType(ElButtonType::Primary);
        return w;
    });
    add(QStringLiteral("ElButtonGroup"), [] {
        auto* w = new ElButtonGroup();
        w->addButton(new ElButton(QStringLiteral("上一页")));
        auto* primary = new ElButton(QStringLiteral("下一页"));
        primary->setButtonType(ElButtonType::Primary);
        w->addButton(primary);
        return w;
    });
    add(QStringLiteral("ElCalendar"), [] { return new ElCalendar(QDate(2026, 12, 30)); });
    add(QStringLiteral("ElCard"), [] {
        auto* w = new ElCard(QStringLiteral("卡片标题"));
        w->add(new ElText(QStringLiteral("卡片内容区，展示典型的信息分组。")));
        return w;
    });
    add(QStringLiteral("ElCarousel"), [] {
        auto* w = new ElCarousel();
        w->addItem(QStringLiteral("第一屏"));
        w->addItem(QStringLiteral("第二屏"));
        w->addItem(QStringLiteral("第三屏"));
        return w;
    });
    add(QStringLiteral("ElCascader"), [] {
        auto* w = new ElCascader();
        ElCascaderOption guide(QStringLiteral("指南"));
        ElCascaderOption install(QStringLiteral("安装"), QStringLiteral("install"));
        ElCascaderOption vue(QStringLiteral("Vue"), QStringLiteral("vue"));
        guide.children = {install, vue};
        w->setOptions({guide});
        return w;
    });
    add(QStringLiteral("ElChart"), [] {
        auto* w = new ElChart();
        w->setChartType(QStringLiteral("Bar"));
        w->setTitle(QStringLiteral("季度销售"));
        w->setData({QStringLiteral("Q1"), QStringLiteral("Q2"), QStringLiteral("Q3"), QStringLiteral("Q4")},
                   {ElChartSeries(QStringLiteral("线上"), {120, 180, 150, 210}),
                    ElChartSeries(QStringLiteral("线下"), {80, 100, 130, 110})});
        return w;
    });
    add(QStringLiteral("ElChartSeries"), [] { return new QWidget(); });
    add(QStringLiteral("ElCheckbox"), [] { return new ElCheckbox(QStringLiteral("选项"), true); });
    add(QStringLiteral("ElCheckboxButton"), [] { return new ElCheckboxButton(QStringLiteral("按钮勾选"), true); });
    add(QStringLiteral("ElCheckboxGroup"), [] {
        auto* w = new ElCheckboxGroup();
        w->add(new ElCheckbox(QStringLiteral("苹果"), true));
        w->add(new ElCheckbox(QStringLiteral("香蕉")));
        w->add(new ElCheckbox(QStringLiteral("橙子")));
        return w;
    });
    add(QStringLiteral("ElCol"), [] { return new ElCol(12); });
    add(QStringLiteral("ElCollapse"), [] {
        auto* w = new ElCollapse();
        w->addItem(QStringLiteral("一致性"), QStringLiteral("c1"), QStringLiteral("与 Element Plus 行为一致。"));
        w->addItem(QStringLiteral("反馈"), QStringLiteral("c2"), QStringLiteral("清晰的反馈是必要的前提。"));
        w->addItem(QStringLiteral("效率"), QStringLiteral("c3"), QStringLiteral("简化流程、及时反馈。"));
        w->setActiveNames({QStringLiteral("c1")});
        return w;
    });
    add(QStringLiteral("ElColorPicker"), [] { return new ElColorPicker(QStringLiteral("#409EFF")); });
    add(QStringLiteral("ElCommandPalette"), [] {
        auto* w = new ElCommandPalette();
        w->addCommand(QStringLiteral("打开文件"), QStringLiteral("快速打开工作区文件"), QStringLiteral("文件"), QStringLiteral("Ctrl+O"));
        w->addCommand(QStringLiteral("切换主题"), QStringLiteral("深色 / 浅色主题"), QStringLiteral("外观"));
        return w;
    });
    add(QStringLiteral("ElCommandPaletteExecutedEventArgs"), [] { return new QWidget(); });
    add(QStringLiteral("ElCommandPaletteItem"), [] { return new QWidget(); });
    add(QStringLiteral("ElContainer"), [] { return new ElContainer(); });
    add(QStringLiteral("ElContextMeter"), [] { return new ElContextMeter(64000, 128000); });
    add(QStringLiteral("ElDatePicker"), [] { return new ElDatePicker(QDate(2026, 12, 30)); });
    add(QStringLiteral("ElDescriptions"), [] {
        auto* w = new ElDescriptions(3);
        w->addItem(QStringLiteral("用户名"), QStringLiteral("Element Plus"));
        w->addItem(QStringLiteral("手机号"), QStringLiteral("18100000000"));
        w->addItem(QStringLiteral("居住地"), QStringLiteral("上海市"));
        w->addItem(QStringLiteral("备注"), QStringLiteral("无"), 2);
        return w;
    });
    add(QStringLiteral("ElDialog"), [] {
        auto* w = new ElDialog(QStringLiteral("提示"));
        w->setDialogWidth(420);
        w->setGeometry(0, 0, 800, 600);
        return w;
    });
    add(QStringLiteral("ElDiffView"), [] {
        auto* w = new ElDiffView();
        w->setFilename(QStringLiteral("src/main.cpp"));
        w->setText(QStringLiteral("int a = 1;\nreturn a;"), QStringLiteral("int a = 2;\nreturn a + 1;"));
        return w;
    });
    add(QStringLiteral("ElDivider"), [] { return new ElDivider(QStringLiteral("分割线")); });
    add(QStringLiteral("ElDrawer"), [] {
        auto* w = new ElDrawer(QStringLiteral("抽屉标题"));
        w->setGeometry(0, 0, 800, 600);
        return w;
    });
    add(QStringLiteral("ElDropdown"), [] {
        auto* w = new ElDropdown({QStringLiteral("选项一"), QStringLiteral("选项二"), QStringLiteral("-"), QStringLiteral("选项三")});
        return w;
    });
    add(QStringLiteral("ElEmpty"), [] { return new ElEmpty(QStringLiteral("暂无数据")); });
    add(QStringLiteral("ElFooter"), [] { return new ElFooter(); });
    add(QStringLiteral("ElForm"), [] {
        auto* w = new ElForm();
        auto* item = new ElFormItem(QStringLiteral("name"), QStringLiteral("用户名"));
        auto* input = new ElInput(QStringLiteral("Element"));
        input->setProperty("el_value", input->text());
        item->setFieldWidget(input);
        item->addRule(ElFormRule().setRequired(true).setMessage(QStringLiteral("请输入用户名")));
        w->addItem(item);
        return w;
    });
    add(QStringLiteral("ElFormItem"), [] {
        auto* w = new ElFormItem(QStringLiteral("email"), QStringLiteral("邮箱"));
        return w;
    });
    add(QStringLiteral("ElGauge"), [] {
        auto* w = new ElGauge(72, 100);
        w->setTitle(QStringLiteral("CPU"));
        w->setUnit(QStringLiteral("%"));
        w->setWarnValue(80);
        return w;
    });
    add(QStringLiteral("ElIcon"), [] { return new ElIcon(QStringLiteral("setting")); });
    add(QStringLiteral("ElImage"), [] {
        auto* w = new ElImage();
        w->setAlt(QStringLiteral("图片占位"));
        return w;
    });
    add(QStringLiteral("ElImageCropper"), [] { return new ElImageCropper(); });
    add(QStringLiteral("ElInlineAiToolbar"), [] {
        auto* w = new ElInlineAiToolbar();
        w->addAction(QStringLiteral("润色"), QStringLiteral("AI"));
        w->addAction(QStringLiteral("翻译"));
        w->addAction(QStringLiteral("总结"));
        return w;
    });
    add(QStringLiteral("ElInputNumber"), [] { return new ElInputNumber(3); });
    add(QStringLiteral("ElInputTag"), [] { return new ElInputTag({QStringLiteral("标签一"), QStringLiteral("标签二")}); });
    add(QStringLiteral("ElLedLabel"), [] { return new ElLedLabel(QStringLiteral("运行中"), true); });
    add(QStringLiteral("ElLink"), [] { return new ElLink(QStringLiteral("链接"), QStringLiteral("https://example.com")); });
    add(QStringLiteral("ElListBox"), [] {
        auto* w = new ElListBox({QStringLiteral("选项一"), QStringLiteral("选项二"), QStringLiteral("选项三")});
        w->setCurrentIndex(1);
        return w;
    });
    add(QStringLiteral("ElLoading"), [] {
        auto* w = new ElLoading(nullptr, QStringLiteral("加载中…"));
        w->resize(240, 140);
        return w;
    });
    add(QStringLiteral("ElMain"), [] { return new ElMain(); });
    add(QStringLiteral("ElMarkdown"), [] {
        auto* w = new ElMarkdown(QStringLiteral("# 标题\n\n这是一段 **加粗** 与 *斜体* 文本，包含 `code`。\n\n- 列表一\n- 列表二\n\n> 引用文本"));
        return w;
    });
    add(QStringLiteral("ElMention"), [] {
        auto* w = new ElMention({ElMentionOption(QStringLiteral("Alice")), ElMentionOption(QStringLiteral("Bob"))});
        w->setText(QStringLiteral("hello @"));
        return w;
    });
    add(QStringLiteral("ElMenu"), [] {
        auto* w = new ElMenu();
        w->addItem(QStringLiteral("home"), QStringLiteral("首页"), QStringLiteral("setting"));
        w->addItem(QStringLiteral("docs"), QStringLiteral("文档"), QStringLiteral("document"));
        auto* sub = w->addSubmenu(QStringLiteral("more"), QStringLiteral("更多"));
        sub->addItem(QStringLiteral("about"), QStringLiteral("关于"));
        w->setActiveIndex(QStringLiteral("home"));
        return w;
    });
    add(QStringLiteral("ElMessage"), [] { return new ElMessage(QStringLiteral("操作成功"), ElMessageType::Success); });
    add(QStringLiteral("ElMessageBox"), [] {
        auto* w = new ElMessageBox(QStringLiteral("提示"), QStringLiteral("确定要执行此操作吗？"), ElMessageType::Warning);
        w->setShowCancelButton(true);
        w->setGeometry(0, 0, 800, 600);
        return w;
    });
    add(QStringLiteral("ElModelPicker"), [] {
        auto* w = new ElModelPicker({ElModelPickerItem(QStringLiteral("GPT-4o"), QStringLiteral("OpenAI")),
                                     ElModelPickerItem(QStringLiteral("DeepSeek V3"), QStringLiteral("DeepSeek"))});
        return w;
    });
    add(QStringLiteral("ElNotification"), [] {
        auto* w = new ElNotification(QStringLiteral("通知"), QStringLiteral("这是一条通知内容"),
                                     ElMessageType::Info);
        return w;
    });
    add(QStringLiteral("ElNotificationCenter"), [] {
        auto* w = new ElNotificationCenter();
        w->addNotification(ElNotificationItem(QStringLiteral("构建完成"), QStringLiteral("主分支构建成功"), QStringLiteral("10:00")));
        w->addNotification(ElNotificationItem(QStringLiteral("新评论"), QStringLiteral("有人回复了你的讨论"), QStringLiteral("09:30")));
        return w;
    });
    add(QStringLiteral("ElNotificationItem"), [] { return new QWidget(); });
    add(QStringLiteral("ElPagination"), [] { return new ElPagination(256, 10); });
    add(QStringLiteral("ElParagraph"), [] { return new ElParagraph(QStringLiteral("这是一段正文内容，用于说明组件的行为与用法。")); });
    add(QStringLiteral("ElPathPicker"), [] { return new ElPathPicker(QStringLiteral("D:/code/ElPlus")); });
    add(QStringLiteral("ElPieChart"), [] {
        auto* w = new ElPieChart();
        w->setTitle(QStringLiteral("流量来源"));
        w->setData({ElPieSlice(QStringLiteral("直接访问"), 30), ElPieSlice(QStringLiteral("搜索引擎"), 50),
                    ElPieSlice(QStringLiteral("社交媒体"), 20)});
        return w;
    });
    add(QStringLiteral("ElPieSlice"), [] { return new QWidget(); });
    add(QStringLiteral("ElPopconfirm"), [] { return new ElPopconfirm(QStringLiteral("确定删除吗？")); });
    add(QStringLiteral("ElPopover"), [] { return new ElPopover(QStringLiteral("标题"), QStringLiteral("弹出内容")); });
    add(QStringLiteral("ElProgress"), [] { return new ElProgress(65, ElProgressType::Line); });
    add(QStringLiteral("ElPromptComposer"), [] {
        auto* w = new ElPromptComposer(QStringLiteral("描述你希望构建的内容…"));
        w->setText(QStringLiteral("帮我总结这份文档"));
        return w;
    });
    add(QStringLiteral("ElRadarChart"), [] {
        auto* w = new ElRadarChart();
        w->setTitle(QStringLiteral("能力评估"));
        w->setData({QStringLiteral("性能"), QStringLiteral("体验"), QStringLiteral("生态"), QStringLiteral("易用性")},
                   {ElRadarSeries(QStringLiteral("ElPlus"), {92, 88, 80, 95})});
        return w;
    });
    add(QStringLiteral("ElRadarSeries"), [] { return new QWidget(); });
    add(QStringLiteral("ElRadio"), [] { return new ElRadio(QStringLiteral("单选"), true); });
    add(QStringLiteral("ElRadioButton"), [] { return new ElRadioButton(QStringLiteral("按钮单选"), true); });
    add(QStringLiteral("ElRadioGroup"), [] {
        auto* w = new ElRadioGroup();
        w->add(new ElRadio(QStringLiteral("选项 A"), true));
        w->add(new ElRadio(QStringLiteral("选项 B")));
        return w;
    });
    add(QStringLiteral("ElRate"), [] { auto* w = new ElRate(5); w->setValue(3.5); return w; });
    add(QStringLiteral("ElReasoningTrace"), [] {
        auto* w = new ElReasoningTrace();
        w->addStep(QStringLiteral("理解问题"), QStringLiteral("拆解用户输入的核心诉求"));
        w->addStep(QStringLiteral("检索资料"), QStringLiteral("查找相关文档与示例"));
        return w;
    });
    add(QStringLiteral("ElResult"), [] { return new ElResult(QStringLiteral("操作成功")); });
    add(QStringLiteral("ElRichText"), [] {
        auto* w = new ElRichText(QStringLiteral("富文本编辑示例"));
        w->setPlaceholder(QStringLiteral("请输入内容…"));
        return w;
    });
    add(QStringLiteral("ElRow"), [] {
        auto* w = new ElRow(12);
        auto* col = new ElCol(12);
        w->addWidget(col);
        return w;
    });
    add(QStringLiteral("ElScrollbar"), [] { auto* w = new ElScrollbar(); w->setMaximum(100); w->setValue(40); return w; });
    add(QStringLiteral("ElSearchBox"), [] { return new ElSearchBox(QStringLiteral("搜索")); });
    add(QStringLiteral("ElSegmented"), [] {
        auto* w = new ElSegmented({QStringLiteral("日"), QStringLiteral("周"), QStringLiteral("月")});
        w->setSelectedIndex(1);
        return w;
    });
    add(QStringLiteral("ElSegmentedItem"), [] { return new ElSegmentedItem(QStringLiteral("选项")); });
    add(QStringLiteral("ElSelect"), [] {
        auto* w = new ElSelect();
        w->setOptions({ElSelectOption(QStringLiteral("选项一"), QStringLiteral("1")),
                       ElSelectOption(QStringLiteral("选项二"), QStringLiteral("2"))});
        w->setValue(QStringLiteral("2"));
        return w;
    });
    add(QStringLiteral("ElSelectV2"), [] {
        auto* w = new ElSelectV2();
        w->setOptions({ElSelectOption(QStringLiteral("上海"), QStringLiteral("sh")),
                       ElSelectOption(QStringLiteral("北京"), QStringLiteral("bj"))});
        return w;
    });
    add(QStringLiteral("ElSignal"), [] { return new ElSignal(4); });
    add(QStringLiteral("ElSkeleton"), [] { return new ElSkeleton(3); });
    add(QStringLiteral("ElSkeletonItem"), [] { return new ElSkeletonItem(); });
    add(QStringLiteral("ElSlider"), [] { return new ElSlider(40, 0, 100); });
    add(QStringLiteral("ElSpace"), [] {
        auto* w = new ElSpace();
        w->addWidget(new ElButton(QStringLiteral("一")));
        w->addWidget(new ElButton(QStringLiteral("二")));
        return w;
    });
    add(QStringLiteral("ElSplitter"), [] {
        auto* w = new ElSplitter(ElDirection::Horizontal);
        w->add(new ElText(QStringLiteral("左侧面板"))); w->add(new ElText(QStringLiteral("右侧面板")));
        return w;
    });
    add(QStringLiteral("ElStatistic"), [] { auto* w = new ElStatistic(12680, 0); w->setTitle(QStringLiteral("活跃用户")); return w; });
    add(QStringLiteral("ElStatusBar"), [] { return new ElStatusBar(); });
    add(QStringLiteral("ElSteps"), [] {
        auto* w = new ElSteps();
        w->addStep(QStringLiteral("填写信息"), QStringLiteral("基础资料"));
        w->addStep(QStringLiteral("确认信息"), QStringLiteral("核对内容"));
        w->addStep(QStringLiteral("完成"), QStringLiteral("提交成功"));
        w->setActive(1);
        return w;
    });
    add(QStringLiteral("ElSuggestionChips"), [] {
        auto* w = new ElSuggestionChips(QStringLiteral("你可以这样问"));
        w->setSuggestions({QStringLiteral("帮我写一份周报"), QStringLiteral("总结会议纪要"), QStringLiteral("优化这段代码")});
        return w;
    });
    add(QStringLiteral("ElSwitch"), [] { return new ElSwitch(true); });
    add(QStringLiteral("ElTable"), [] {
        auto* w = new ElTable(
            {ElTableColumn(QStringLiteral("姓名"), QStringLiteral("name"), 120, true),
             ElTableColumn(QStringLiteral("部门"), QStringLiteral("dept"), 120),
             ElTableColumn(QStringLiteral("城市"), QStringLiteral("city"))},
            {ElTableRow({QStringLiteral("张三"), QStringLiteral("研发"), QStringLiteral("上海")}),
             ElTableRow({QStringLiteral("李四"), QStringLiteral("设计"), QStringLiteral("北京")}),
             ElTableRow({QStringLiteral("王五"), QStringLiteral("产品"), QStringLiteral("深圳")})});
        w->setBorder(true);
        w->setStripe(true);
        return w;
    });
    add(QStringLiteral("ElTableRow"), [] { return new QWidget(); });
    add(QStringLiteral("ElTableV2"), [] {
        auto* w = new ElTableV2(
            {ElTableColumn(QStringLiteral("名称"), QStringLiteral("name")), ElTableColumn(QStringLiteral("数量"), QStringLiteral("count"))},
            {ElTableRow({QStringLiteral("组件"), QStringLiteral("118")})});
        return w;
    });
    add(QStringLiteral("ElTabs"), [] {
        auto* w = new ElTabs();
        w->addTab(QStringLiteral("用户管理"));
        w->addTab(QStringLiteral("配置管理"));
        w->addTab(QStringLiteral("角色管理"));
        w->setClosable(true);
        w->setEditable(true);
        return w;
    });
    add(QStringLiteral("ElTag"), [] { return new ElTag(QStringLiteral("标签"), ElTagType::Success); });
    add(QStringLiteral("ElKbd"), [] { return new ElKbd(QStringLiteral("Ctrl")); });
    add(QStringLiteral("ElNoticeBar"), [] {
        auto* w = new ElNoticeBar(QStringLiteral("系统维护公告"), ElAlertType::Warning);
        w->setClosable(true);
        return w;
    });
    add(QStringLiteral("ElPinBox"), [] { return new ElPinBox(QStringLiteral("12"), 6); });
    add(QStringLiteral("ElTerminalView"), [] {
        auto* w = new ElTerminalView(QStringLiteral("终端"));
        w->appendLine(QStringLiteral("$ dotnet build ElPlus.sln"), QStringLiteral("input"));
        w->appendLine(QStringLiteral("Build succeeded."));
        w->appendLine(QStringLiteral("0 Warning(s)"), QStringLiteral("stderr"));
        return w;
    });
    add(QStringLiteral("ElText"), [] { return new ElText(QStringLiteral("这是一段普通文本。")); });
    add(QStringLiteral("ElTimePicker"), [] { return new ElTimePicker(QTime(9, 30)); });
    add(QStringLiteral("ElTimeSelect"), [] { return new ElTimeSelect(QStringLiteral("09:30")); });
    add(QStringLiteral("ElTimeline"), [] {
        auto* w = new ElTimeline();
        w->addItem(QStringLiteral("提交订单"), QStringLiteral("2026-12-30 09:00"));
        w->addItem(QStringLiteral("支付完成"), QStringLiteral("2026-12-30 09:05"));
        w->addItem(QStringLiteral("发货"), QStringLiteral("2026-12-30 12:00"));
        return w;
    });
    add(QStringLiteral("ElTitle"), [] { return new ElTitle(QStringLiteral("标题一"), 1); });
    add(QStringLiteral("ElToolBar"), [] { return new ElToolBar(); });
    add(QStringLiteral("ElTooltip"), [] { return new ElTooltip(QStringLiteral("提示文字")); });
    add(QStringLiteral("ElTour"), [] {
        auto* w = new ElTour();
        w->addStep(nullptr, QStringLiteral("欢迎使用"), QStringLiteral("这是一个引导步骤示例。"));
        return w;
    });
    add(QStringLiteral("ElTransfer"), [] {
        auto* w = new ElTransfer({ElTransferItem(QStringLiteral("a"), QStringLiteral("选项 A")),
                                  ElTransferItem(QStringLiteral("b"), QStringLiteral("选项 B"))});
        return w;
    });
    add(QStringLiteral("ElTree"), [] {
        auto* w = new ElTree({ElTreeNode(QStringLiteral("一级 1"), QStringLiteral("1"),
                                         {ElTreeNode(QStringLiteral("二级 1-1"), QStringLiteral("1-1")),
                                          ElTreeNode(QStringLiteral("二级 1-2"), QStringLiteral("1-2"))}),
                              ElTreeNode(QStringLiteral("一级 2"), QStringLiteral("2"))});
        w->setShowCheckbox(true);
        return w;
    });
    add(QStringLiteral("ElTreeSelect"), [] {
        auto* w = new ElTreeSelect();
        ElTreeSelectNode root(QStringLiteral("全部"));
        root.children = {ElTreeSelectNode(QStringLiteral("子项"), QStringLiteral("child"))};
        w->setNodes({root});
        return w;
    });
    add(QStringLiteral("ElTreeV2"), [] {
        auto* w = new ElTreeV2({ElTreeNode(QStringLiteral("节点"), QStringLiteral("n"))});
        return w;
    });
    add(QStringLiteral("ElUpload"), [] { auto* w = new ElUpload(); w->addFile(ElUploadFile(QStringLiteral("report.pdf"), 102400)); return w; });
    add(QStringLiteral("ElWatermark"), [] { return new ElWatermark(QStringLiteral("ElPlus 水印")); });
    add(QStringLiteral("ElWizard"), [] {
        auto* w = new ElWizard();
        w->addStep(QStringLiteral("基本信息"), nullptr, QStringLiteral("填写基本信息内容。"));
        w->addStep(QStringLiteral("确认"), nullptr, QStringLiteral("确认所有信息后完成。"));
        return w;
    });

    // AI 组件
    add(QStringLiteral("ElAgentPlan"), [] {
        auto* w = new ElAgentPlan(QStringLiteral("执行计划"));
        w->addStep(QStringLiteral("分析需求"), QStringLiteral("解析用户目标与约束"), QStringLiteral("done"));
        w->addStep(QStringLiteral("生成方案"), QStringLiteral("输出实现步骤"), QStringLiteral("running"));
        w->addStep(QStringLiteral("校验结果"), QStringLiteral("运行测试并检查"));
        return w;
    });
    add(QStringLiteral("ElAgentTree"), [] {
        auto* w = new ElAgentTree(QStringLiteral("Agent 树"));
        ElAgentNode root(QStringLiteral("协调者"), QStringLiteral("running"), QStringLiteral("调度子任务"));
        root.children = {ElAgentNode(QStringLiteral("检索 Agent"), QStringLiteral("done"), QString(), 820),
                         ElAgentNode(QStringLiteral("编码 Agent"), QStringLiteral("running"))};
        w->setTree({root});
        return w;
    });
    add(QStringLiteral("ElApprovalCard"), [] {
        auto* w = new ElApprovalCard(QStringLiteral("执行命令审批"));
        w->setDescription(QStringLiteral("Agent 请求在终端执行构建命令。"));
        w->setRequester(QStringLiteral("Coding Agent"));
        w->setDetails({qMakePair(QStringLiteral("工具"), QStringLiteral("terminal.run")),
                       qMakePair(QStringLiteral("命令"), QStringLiteral("dotnet build"))});
        return w;
    });
    add(QStringLiteral("ElArtifactCard"), [] {
        auto* w = new ElArtifactCard();
        w->setArtifact(QStringLiteral("发布说明"), QStringLiteral("release-notes.md"), QStringLiteral("Markdown"),
                       20480, QStringLiteral("包含本次版本的变更条目与升级指南。"));
        w->setActions({QStringLiteral("预览"), QStringLiteral("下载")});
        return w;
    });
    add(QStringLiteral("ElChatStream"), [] {
        auto* w = new ElChatStream();
        w->addMessage(QStringLiteral("user"), QStringLiteral("帮我总结一下 ElPlus 的定位。"));
        w->addMessage(QStringLiteral("assistant"), QStringLiteral("ElPlus 是 Element Plus 风格的 .NET 组件库。"), QString(), QString(), true);
        return w;
    });
    add(QStringLiteral("ElCitationList"), [] {
        auto* w = new ElCitationList();
        w->addCitation(ElCitation(QStringLiteral("Element Plus 文档"), QStringLiteral("一套为开发者、设计师和产品经理准备的组件库。"),
                                  QStringLiteral("element-plus.org"), QStringLiteral("https://element-plus.org")));
        w->addCitation(ElCitation(QStringLiteral("Qt 官方文档"), QStringLiteral("Qt 6 跨平台框架文档。"),
                                  QStringLiteral("doc.qt.io"), QStringLiteral("https://doc.qt.io")));
        return w;
    });
    add(QStringLiteral("ElToolCallCard"), [] {
        auto* w = new ElToolCallCard(QStringLiteral("search_docs"));
        w->setArguments(QStringLiteral("{\"query\": \"ElTabs\", \"limit\": 3}"));
        w->setResult(QStringLiteral("返回 3 条匹配结果"), QStringLiteral("Success"));
        w->setDurationMs(128);
        return w;
    });
    add(QStringLiteral("ElHeader"), [] {
        auto* w = new ElHeader();
        w->add(new ElText(QStringLiteral("头部")));
        return w;
    });
    add(QStringLiteral("ElInput"), [] { return new ElInput(QStringLiteral("输入内容")); });
    add(QStringLiteral("ElSidePanel"), [] { return new ElSidePanel(QStringLiteral("侧边面板")); });
    return list;
}

} // namespace

class TestWidgets : public QObject {
    Q_OBJECT
private slots:
    void initTestCase();
    void allWpfControlsHaveFactories();
    void renderAllWidgetsLightAndDark();
    void themeSwitchRedrawsWidgets();
};

void TestWidgets::initTestCase() {
    ElTheme::apply(QStringLiteral("light"));
}

void TestWidgets::allWpfControlsHaveFactories() {
    const QList<QPair<QString, Factory>> factories = allWidgetFactories();
    QSet<QString> names;
    for (const auto& entry : factories) names.insert(entry.first);
    QCOMPARE(names.size(), 131);
    // 关键名单抽查，防止漏项
    const QStringList required = {
        QStringLiteral("ElAffix"), QStringLiteral("ElAlert"), QStringLiteral("ElAnchor"), QStringLiteral("ElAvatar"),
        QStringLiteral("ElBacktop"), QStringLiteral("ElBadge"), QStringLiteral("ElButton"), QStringLiteral("ElButtonGroup"),
        QStringLiteral("ElCalendar"), QStringLiteral("ElCard"), QStringLiteral("ElCarousel"), QStringLiteral("ElCascader"),
        QStringLiteral("ElChart"), QStringLiteral("ElCheckbox"), QStringLiteral("ElCheckboxButton"), QStringLiteral("ElCheckboxGroup"),
        QStringLiteral("ElCol"), QStringLiteral("ElCollapse"), QStringLiteral("ElColorPicker"), QStringLiteral("ElCommandPalette"),
        QStringLiteral("ElContainer"), QStringLiteral("ElContextMeter"), QStringLiteral("ElDatePicker"), QStringLiteral("ElDescriptions"),
        QStringLiteral("ElDialog"), QStringLiteral("ElDiffView"), QStringLiteral("ElDivider"), QStringLiteral("ElDrawer"),
        QStringLiteral("ElDropdown"), QStringLiteral("ElEmpty"), QStringLiteral("ElFooter"), QStringLiteral("ElForm"),
        QStringLiteral("ElFormItem"), QStringLiteral("ElGauge"), QStringLiteral("ElIcon"), QStringLiteral("ElImage"),
        QStringLiteral("ElHeader"), QStringLiteral("ElImageCropper"), QStringLiteral("ElInlineAiToolbar"),
        QStringLiteral("ElInput"), QStringLiteral("ElInputNumber"), QStringLiteral("ElInputTag"),
        QStringLiteral("ElKbd"), QStringLiteral("ElNoticeBar"), QStringLiteral("ElPinBox"),
        QStringLiteral("ElLedLabel"), QStringLiteral("ElLink"), QStringLiteral("ElListBox"), QStringLiteral("ElLoading"),
        QStringLiteral("ElMain"), QStringLiteral("ElMarkdown"), QStringLiteral("ElMention"), QStringLiteral("ElMenu"),
        QStringLiteral("ElMessage"), QStringLiteral("ElMessageBox"), QStringLiteral("ElModelPicker"), QStringLiteral("ElNotification"),
        QStringLiteral("ElNotificationCenter"), QStringLiteral("ElPagination"), QStringLiteral("ElParagraph"), QStringLiteral("ElPathPicker"),
        QStringLiteral("ElPieChart"), QStringLiteral("ElPopconfirm"), QStringLiteral("ElPopover"), QStringLiteral("ElProgress"),
        QStringLiteral("ElPromptComposer"), QStringLiteral("ElRadarChart"), QStringLiteral("ElRadio"), QStringLiteral("ElRadioButton"),
        QStringLiteral("ElRadioGroup"), QStringLiteral("ElRate"), QStringLiteral("ElReasoningTrace"), QStringLiteral("ElResult"),
        QStringLiteral("ElRichText"), QStringLiteral("ElRow"), QStringLiteral("ElScrollbar"), QStringLiteral("ElSearchBox"),
        QStringLiteral("ElSidePanel"),
        QStringLiteral("ElSegmented"), QStringLiteral("ElSegmentedItem"), QStringLiteral("ElSelect"), QStringLiteral("ElSelectV2"),
        QStringLiteral("ElSignal"), QStringLiteral("ElSkeleton"), QStringLiteral("ElSkeletonItem"), QStringLiteral("ElSlider"),
        QStringLiteral("ElSpace"), QStringLiteral("ElSplitter"), QStringLiteral("ElStatistic"), QStringLiteral("ElStatusBar"),
        QStringLiteral("ElSteps"), QStringLiteral("ElSuggestionChips"), QStringLiteral("ElSwitch"), QStringLiteral("ElTable"),
        QStringLiteral("ElTableV2"), QStringLiteral("ElTabs"), QStringLiteral("ElTag"), QStringLiteral("ElTerminalView"),
        QStringLiteral("ElText"), QStringLiteral("ElTimePicker"), QStringLiteral("ElTimeSelect"), QStringLiteral("ElTimeline"),
        QStringLiteral("ElTitle"), QStringLiteral("ElToolBar"), QStringLiteral("ElTooltip"), QStringLiteral("ElTour"),
        QStringLiteral("ElTransfer"), QStringLiteral("ElTree"), QStringLiteral("ElTreeSelect"), QStringLiteral("ElTreeV2"),
        QStringLiteral("ElUpload"), QStringLiteral("ElWatermark"), QStringLiteral("ElWizard"), QStringLiteral("ElAgentPlan"),
        QStringLiteral("ElAgentTree"), QStringLiteral("ElApprovalCard"), QStringLiteral("ElArtifactCard"), QStringLiteral("ElChatStream"),
        QStringLiteral("ElCitationList"), QStringLiteral("ElToolCallCard")
    };
    for (const QString& name : required) {
        QVERIFY2(names.contains(name), qPrintable(QStringLiteral("缺少测试工厂: ") + name));
    }
}

void TestWidgets::renderAllWidgetsLightAndDark() {
    const QList<QPair<QString, Factory>> factories = allWidgetFactories();
    QStringList failures;
    for (const QString& themeName : {QStringLiteral("light"), QStringLiteral("dark")}) {
        ElTheme::apply(themeName);
        for (const auto& entry : factories) {
            QString stage = QStringLiteral("构造");
            std::unique_ptr<QWidget> widget;
            try {
                widget.reset(entry.second());
                QVERIFY2(widget != nullptr, qPrintable(entry.first));
                stage = QStringLiteral("sizeHint");
                QSize hint = widget->sizeHint();
                if (hint.width() < 120) hint.setWidth(120);
                if (hint.height() < 60) hint.setHeight(60);
                const int w = qBound(160, hint.width(), 720);
                const int h = qBound(80, hint.height(), 560);
                stage = QStringLiteral("render");
                widget->resize(w, h);
                QImage image(w, h, QImage::Format_ARGB32_Premultiplied);
                image.fill(Qt::transparent);
                {
                    QPainter painter(&image);
                    widget->render(&painter);
                    painter.end();
                }
                stage = QStringLiteral("析构");
                widget.reset();
            } catch (const std::exception& ex) {
                failures << QStringLiteral("%1 [%2] %3 抛出异常: %4")
                                .arg(entry.first, themeName, stage, QString::fromUtf8(ex.what()));
                widget.reset();
            } catch (...) {
                failures << QStringLiteral("%1 [%2] %3 抛出未知异常")
                                .arg(entry.first, themeName, stage);
                widget.reset();
            }
        }
    }
    ElTheme::apply(QStringLiteral("light"));
    if (!failures.isEmpty()) {
        const QByteArray message = failures.join(QStringLiteral("\n")).toUtf8();
        QVERIFY2(false, message.constData());
    }
}

void TestWidgets::themeSwitchRedrawsWidgets() {
    ElButton button(QStringLiteral("主题"));
    button.resize(120, 36);
    QImage light(120, 36, QImage::Format_ARGB32_Premultiplied);
    light.fill(Qt::transparent);
    {
        QPainter p(&light);
        button.render(&p);
    }
    ElTheme::apply(QStringLiteral("dark"));
    QImage dark(120, 36, QImage::Format_ARGB32_Premultiplied);
    dark.fill(Qt::transparent);
    {
        QPainter p(&dark);
        button.render(&p);
    }
    QVERIFY(light != dark);
    ElTheme::apply(QStringLiteral("light"));
}

QTEST_MAIN(TestWidgets)
#include "test_widgets.moc"
