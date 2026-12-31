#include "DemoPages.h"

#include <ElPlus/ElPlus.h>

#include <QGridLayout>
#include <QHBoxLayout>
#include <QImage>
#include <QPainter>
#include <QScrollArea>
#include <QTimer>
#include <QVBoxLayout>

using namespace ElPlus;

namespace {

class DemoPage : public ElWidget {
public:
    DemoPage(const QString& title, const QString& subtitle) : ElWidget() {
        setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Expanding);
        auto* root = new QVBoxLayout(this);
        root->setContentsMargins(26, 20, 26, 20);
        root->setSpacing(12);
        auto* heading = new ElTitle(title, 3);
        root->addWidget(heading);
        auto* sub = new ElText(subtitle);
        root->addWidget(sub);

        auto* scroll = new QScrollArea();
        scroll->setWidgetResizable(true);
        scroll->setFrameShape(QFrame::NoFrame);
        scroll->setHorizontalScrollBarPolicy(Qt::ScrollBarAlwaysOff);
        scroll->setStyleSheet(QStringLiteral("QScrollArea { background: transparent; border: none; }"));
        auto* content = new QWidget();
        content->setStyleSheet(QStringLiteral("background: transparent;"));
        m_layout = new QVBoxLayout(content);
        m_layout->setContentsMargins(0, 0, 0, 10);
        m_layout->setSpacing(12);
        scroll->setWidget(content);
        root->addWidget(scroll, 1);
    }

    QVBoxLayout* body() const { return m_layout; }

    void finish() { m_layout->addStretch(1); }

    void addSection(const QString& text) {
        auto* label = new ElText(text);
        label->setBold(true);
        m_layout->addWidget(label);
    }

protected:
    void paintContent(QPainter* painter) override {
        painter->fillRect(rect(), color(QStringLiteral("BgPage")).toQColor());
    }

private:
    QVBoxLayout* m_layout = nullptr;
};

QWidget* row(const QList<QWidget*>& widgets, int spacing = 10, int stretch = 0) {
    auto* container = new QWidget();
    auto* layout = new QHBoxLayout(container);
    layout->setContentsMargins(0, 0, 0, 0);
    layout->setSpacing(spacing);
    for (QWidget* widget : widgets) {
        if (stretch > 0) layout->addWidget(widget, stretch);
        else layout->addWidget(widget);
    }
    return container;
}

QWidget* column(const QList<QWidget*>& widgets, int spacing = 10, int stretch = 0) {
    auto* container = new QWidget();
    auto* layout = new QVBoxLayout(container);
    layout->setContentsMargins(0, 0, 0, 0);
    layout->setSpacing(spacing);
    for (QWidget* widget : widgets) {
        if (stretch > 0) layout->addWidget(widget, stretch);
        else layout->addWidget(widget);
    }
    return container;
}

QWidget* grid(const QList<QWidget*>& widgets, int columns, int spacing = 14) {
    auto* container = new QWidget();
    auto* layout = new QGridLayout(container);
    layout->setContentsMargins(0, 0, 0, 0);
    layout->setHorizontalSpacing(spacing);
    layout->setVerticalSpacing(spacing);
    for (int i = 0; i < widgets.size(); ++i) {
        layout->addWidget(widgets.at(i), i / columns, i % columns);
    }
    for (int c = 0; c < columns; ++c) layout->setColumnStretch(c, 1);
    return container;
}

ElCard* card(const QString& title, QWidget* content, int stretch = 0) {
    auto* c = new ElCard(title);
    if (stretch > 0) content->setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Expanding);
    c->add(content);
    return c;
}

ElInput* makeInput(const QString& text, const QString& placeholder) {
    auto* input = new ElInput(text);
    input->setPlaceholder(placeholder);
    return input;
}

QImage makeSampleImage() {
    QImage image(360, 220, QImage::Format_ARGB32);
    QPainter p(&image);
    QLinearGradient gradient(0, 0, image.width(), image.height());
    gradient.setColorAt(0.0, ElTheme::color(QStringLiteral("Primary")));
    gradient.setColorAt(1.0, ElTheme::color(QStringLiteral("Info")));
    p.fillRect(image.rect(), gradient);
    p.setPen(QPen(ElTheme::color(QStringLiteral("White")), 2));
    p.setBrush(Qt::NoBrush);
    p.drawEllipse(QPointF(image.width() * 0.68, image.height() * 0.36), 48, 48);
    p.drawPolygon(QPolygonF({QPointF(0, image.height()),
                             QPointF(image.width() * 0.34, image.height() * 0.48),
                             QPointF(image.width() * 0.58, image.height() * 0.78),
                             QPointF(image.width() * 0.82, image.height() * 0.56),
                             QPointF(image.width(), image.height())}));
    return image;
}

// ── 总览 ────────────────────────────────────────────────────────────────
ElWidget* createOverviewPage() {
    auto* page = new DemoPage(QStringLiteral("总览"),
                              QStringLiteral("ElPlus Qt C++ · 令牌驱动 · 原生自绘 · 121 个真实控件 · 24 页 Demo"));
    auto makeStat = [](double value, const QString& title, const QString& suffix) {
        auto* stat = new ElStatistic(value, 0);
        stat->setSuffix(suffix);
        stat->setMinimumHeight(40);
        return card(title, row({stat}), 0);
    };
    page->body()->addWidget(row({makeStat(121, QStringLiteral("控件覆盖"), QStringLiteral("个")),
                                 makeStat(13, QStringLiteral("内置主题"), QStringLiteral("套")),
                                 makeStat(8, QStringLiteral("语言包"), QStringLiteral("种")),
                                 makeStat(293, QStringLiteral("图标"), QStringLiteral("枚"))},
                                14, 1));
    auto* success = new ElAlert(QStringLiteral("视觉体系已就绪"), ElAlertType::Success);
    success->setDescription(QStringLiteral("分级阴影、高光与内阴影令牌均在共享 token 数据中定义，深浅主题自动切换。"));
    success->setClosable(false);
    auto* info = new ElAlert(QStringLiteral("与 WPF / WinForms 同源"), ElAlertType::Info);
    info->setDescription(QStringLiteral("复用 ElQT 的 tokens.json / locales.json / icons.json，无需重复定义外观。"));
    info->setClosable(false);
    page->body()->addWidget(row({success, info}, 12, 1));

    auto* buttons = new ElButton(QStringLiteral("主要按钮"));
    buttons->setButtonType(ElButtonType::Primary);
    auto* tags = row({new ElTag(QStringLiteral("Primary")),
                      new ElTag(QStringLiteral("Success"), ElTagType::Success),
                      new ElTag(QStringLiteral("Warning"), ElTagType::Warning),
                      new ElTag(QStringLiteral("Danger"), ElTagType::Danger),
                      new ElTag(QStringLiteral("Info"), ElTagType::Info)});
    auto* progress = new ElProgress(68.0);
    auto* segmented = new ElSegmented({QStringLiteral("浅色"), QStringLiteral("深色"), QStringLiteral("紧凑")});
    segmented->setSelectedIndex(0);
    page->body()->addWidget(row({card(QStringLiteral("按钮与标签"), column({row({buttons, new ElButton(QStringLiteral("次要按钮")), new ElButton(QStringLiteral("虚线按钮"))}), tags})),
                                 card(QStringLiteral("进度与分段"), column({progress, segmented}))},
                                14, 1));

    page->body()->addWidget(card(QStringLiteral("卡片层级"),
                                 row({new ElText(QStringLiteral("卡片通过独立阴影层与高光层获得层次，而不是依赖边框堆叠。")),
                                      new ElTag(QStringLiteral("Shadow + Highlight")),
                                      new ElTag(QStringLiteral("一档阴影")),
                                      new ElTag(QStringLiteral("二档阴影"))})));

    auto* groupTags = grid({
        new ElTag(QStringLiteral("基础组件")),
        new ElTag(QStringLiteral("展示组件"), ElTagType::Success),
        new ElTag(QStringLiteral("表单输入"), ElTagType::Info),
        new ElTag(QStringLiteral("选择校验"), ElTagType::Warning),
        new ElTag(QStringLiteral("布局容器")),
        new ElTag(QStringLiteral("布局辅助"), ElTagType::Danger),
        new ElTag(QStringLiteral("数据展示"), ElTagType::Warning),
        new ElTag(QStringLiteral("树与列表"), ElTagType::Info),
        new ElTag(QStringLiteral("导航组件"), ElTagType::Success),
        new ElTag(QStringLiteral("菜单与通知"), ElTagType::Warning),
        new ElTag(QStringLiteral("反馈与浮层"), ElTagType::Danger),
        new ElTag(QStringLiteral("浮层与引导"), ElTagType::Info)}, 4, 8);
    auto* coverage = new ElProgress(100.0);
    coverage->setStatus(ElProgressStatus::Success);
    auto* behavior = new ElProgress(100.0);
    behavior->setStatus(ElProgressStatus::Success);
    auto* localeAssets = new ElProgress(100.0);
    localeAssets->setStatus(ElProgressStatus::Success);
    auto* quality = column({
        new ElText(QStringLiteral("控件覆盖 · 121 / 121")),
        coverage,
        new ElText(QStringLiteral("行为覆盖 · 121 / 121（100%）")),
        behavior,
        new ElText(QStringLiteral("共享数据 · 8 语言 × 193 键 / 293 图标")),
        localeAssets});
    page->body()->addWidget(row({card(QStringLiteral("组件分组"), groupTags),
                                 card(QStringLiteral("覆盖与验证"), quality)}, 14, 1));

    auto* pageTags = grid({
        new ElTag(QStringLiteral("总览")),
        new ElTag(QStringLiteral("基础组件")),
        new ElTag(QStringLiteral("展示组件")),
        new ElTag(QStringLiteral("表单输入")),
        new ElTag(QStringLiteral("选择校验")),
        new ElTag(QStringLiteral("布局容器")),
        new ElTag(QStringLiteral("布局辅助")),
        new ElTag(QStringLiteral("数据展示")),
        new ElTag(QStringLiteral("树与列表")),
        new ElTag(QStringLiteral("导航组件")),
        new ElTag(QStringLiteral("菜单与通知")),
        new ElTag(QStringLiteral("反馈与浮层")),
        new ElTag(QStringLiteral("浮层与引导")),
        new ElTag(QStringLiteral("图表")),
        new ElTag(QStringLiteral("工业组件")),
        new ElTag(QStringLiteral("文档编辑")),
        new ElTag(QStringLiteral("终端媒体")),
        new ElTag(QStringLiteral("AI · 对话")),
        new ElTag(QStringLiteral("AI · 推理与工具")),
        new ElTag(QStringLiteral("AI · 卡片")),
        new ElTag(QStringLiteral("AI · 协作")),
        new ElTag(QStringLiteral("主题与令牌")),
        new ElTag(QStringLiteral("更多组件")),
        new ElTag(QStringLiteral("更多数据组件"))}, 6, 8);
    page->body()->addWidget(card(QStringLiteral("Demo 页面 · 24 页"), pageTags));
    return page;
}

// ── 基础组件 ─────────────────────────────────────────────────────────────
ElWidget* createBasicPage() {
    auto* page = new DemoPage(QStringLiteral("基础组件"),
                              QStringLiteral("按钮 / 标签 / 徽标 / 头像"));
    auto* buttonGrid = [&]() {
        auto* first = row({new ElButton(QStringLiteral("默认")),
                           [&] { auto* b = new ElButton(QStringLiteral("主要")); b->setButtonType(ElButtonType::Primary); return b; }(),
                           [&] { auto* b = new ElButton(QStringLiteral("成功")); b->setButtonType(ElButtonType::Success); return b; }(),
                           [&] { auto* b = new ElButton(QStringLiteral("警告")); b->setButtonType(ElButtonType::Warning); return b; }(),
                           [&] { auto* b = new ElButton(QStringLiteral("危险")); b->setButtonType(ElButtonType::Danger); return b; }()});
        auto* second = row({[&] { auto* b = new ElButton(QStringLiteral("朴素")); b->setPlain(true); return b; }(),
                            [&] { auto* b = new ElButton(QStringLiteral("圆角")); b->setRound(true); return b; }(),
                            [&] { auto* b = new ElButton(QStringLiteral("加载中")); b->setLoading(true); return b; }(),
                            [&] { auto* b = new ElButton(QStringLiteral("禁用")); b->setEnabled(false); return b; }()});
        auto* third = row({[&] { auto* b = new ElButton(QStringLiteral("小号")); b->setElSize(ElSize::Small); return b; }(),
                           [&] { auto* b = new ElButton(QStringLiteral("默认")); return b; }(),
                           [&] { auto* b = new ElButton(QStringLiteral("大号")); b->setElSize(ElSize::Large); return b; }()});
        return column({first, second, third});
    }();
    auto* tagsAndAvatars = column({
        row({new ElTag(QStringLiteral("标签一")),
             [&] { auto* t = new ElTag(QStringLiteral("标签二"), ElTagType::Success); t->setEffect(ElTagEffect::Dark); return t; }(),
             [&] { auto* t = new ElTag(QStringLiteral("可关闭"), ElTagType::Warning); t->setClosable(true); return t; }()}),
        row({new ElBadge(QStringLiteral("12")),
             [&] { auto* b = new ElBadge(QStringLiteral("99+")); b->setBadgeType(ElBadgeType::Danger); return b; }(),
             [&] { auto* b = new ElBadge(QStringLiteral("NEW")); b->setBadgeType(ElBadgeType::Success); return b; }()}),
        row({new ElAvatar(QStringLiteral("El")),
             [&] { auto* a = new ElAvatar(QStringLiteral("QT")); a->setShape(ElAvatarShape::Square); return a; }(),
             new ElAvatar(QStringLiteral("+3"))})
    });
    page->body()->addWidget(grid({card(QStringLiteral("按钮 Button"), buttonGrid),
                                  card(QStringLiteral("标签 / 徽标 / 头像"), tagsAndAvatars)},
                                 2));
    return page;
}

// ── 展示 ────────────────────────────────────────────────────────────────
ElWidget* createDisplayPage() {
    auto* page = new DemoPage(QStringLiteral("展示组件"),
                              QStringLiteral("提示 / 进度 / 骨架 / 空状态 / 结果 / 分段 / 分割线"));
    auto* alerts = column({
        [&] { auto* a = new ElAlert(QStringLiteral("成功提示"), ElAlertType::Success, nullptr); a->setDescription(QStringLiteral("数据已同步到本地。")); return a; }(),
        [&] { auto* a = new ElAlert(QStringLiteral("警告提示"), ElAlertType::Warning, nullptr); a->setClosable(true); return a; }(),
        [&] { auto* a = new ElAlert(QStringLiteral("错误提示"), ElAlertType::Error, nullptr); a->setEffect(ElAlertEffect::Dark); return a; }()
    });
    auto* progressAndSkeleton = column({
        [&] { auto* p = new ElProgress(72.0); p->setShowText(true); return p; }(),
        row({[&] { auto* p = new ElProgress(58.0, ElProgressType::Circle); return p; }(),
             [&] { auto* p = new ElProgress(36.0, ElProgressType::Dashboard); return p; }(),
             new ElSkeleton(2)})
    });
    page->body()->addWidget(grid({card(QStringLiteral("提示 Alert"), alerts),
                                  card(QStringLiteral("进度 / 骨架"), progressAndSkeleton)},
                                 2));
    auto* empty = new ElEmpty(QStringLiteral("暂无笔记"));
    auto* result = new ElResult(QStringLiteral("保存成功"));
    result->setSubTitle(QStringLiteral("内容已写入本地存储"));
    page->body()->addWidget(grid({card(QStringLiteral("空状态 Empty"), row({empty})),
                                  card(QStringLiteral("结果 Result"), row({result})),
                                  card(QStringLiteral("分段控制器"), column({
                                      [&] { auto* s = new ElSegmented({QStringLiteral("列表"), QStringLiteral("卡片"), QStringLiteral("统计")}); s->setSelectedIndex(1); return s; }(),
                                      new ElDivider(QStringLiteral("分隔线")),
                                      new ElText(QStringLiteral("文本 Text 支持主色、成功、警告、危险与次要色。"))}))},
                                 3));
    return page;
}

// ── 表单 ────────────────────────────────────────────────────────────────
ElWidget* createFormPage() {
    auto* page = new DemoPage(QStringLiteral("表单输入"),
                              QStringLiteral("输入 / 数字 / 下拉 / 日期时间 / 上传 / 穿梭框"));
    auto* textInput = makeInput(QStringLiteral("ElPlus Qt C++"), QStringLiteral("请输入内容"));
    textInput->setClearable(true);
    auto* password = makeInput(QString(), QStringLiteral("密码"));
    password->setInputType(ElInputType::Password);
    password->setShowPassword(true);
    auto* textarea = new ElInput(QStringLiteral("多行文本输入，用于笔记正文或备注。"));
    textarea->setInputType(ElInputType::TextArea);
    textarea->setRows(3);
    auto* number = new ElInputNumber(42);
    number->setMinimum(0);
    number->setMaximum(100);
    auto* select = new ElSelect();
    select->setOptions({ElSelectOption(QStringLiteral("基础"), QStringLiteral("basic")),
                        ElSelectOption(QStringLiteral("进阶"), QStringLiteral("advanced")),
                        ElSelectOption(QStringLiteral("专家"), QStringLiteral("expert"))});
    select->setValue(QStringLiteral("advanced"));
    auto* autoComplete = new ElAutoComplete({QStringLiteral("ElPlus.Wpf"), QStringLiteral("ElPlus.Qt"),
                                             QStringLiteral("ElPlus.WinForms")});
    autoComplete->setText(QStringLiteral("ElPlus"));
    auto* datePicker = new ElDatePicker(QDate(2026, 12, 30));
    auto* timePicker = new ElTimePicker(QTime(9, 30));
    auto* colorPicker = new ElColorPicker(QStringLiteral("#409EFF"));
    auto* tagInput = new ElInputTag({QStringLiteral("Qt"), QStringLiteral("C++"), QStringLiteral("控件")});
    auto* upload = new ElUpload(QStringLiteral(".png,.pdf"));
    upload->addFile(ElUploadFile(QStringLiteral("笔记导出.pdf"), 48213));
    auto* left = column({row({textInput, password}), textarea, row({number, select}),
                         row({autoComplete, datePicker}), row({timePicker, colorPicker}),
                         tagInput});

    page->body()->addWidget(card(QStringLiteral("输入控件"), left));
    auto* transfer = new ElTransfer({ElTransferItem(QStringLiteral("a"), QStringLiteral("搜索")),
                                     ElTransferItem(QStringLiteral("b"), QStringLiteral("导出")),
                                     ElTransferItem(QStringLiteral("c"), QStringLiteral("同步")),
                                     ElTransferItem(QStringLiteral("d"), QStringLiteral("导入"))});
    transfer->setValue({QStringLiteral("b")});
    page->body()->addWidget(grid({card(QStringLiteral("上传 Upload"), upload),
                                  card(QStringLiteral("穿梭框 Transfer"), transfer)}, 2));
    return page;
}

// ── 选择校验 ────────────────────────────────────────────────────────────
ElWidget* createChoicePage() {
    auto* page = new DemoPage(QStringLiteral("选择校验"),
                              QStringLiteral("复选 / 单选 / 开关 / 滑块 / 评分 / 表单校验 / 级联 / 树选 / 提及 / 路径 / 模型"));
    auto* cascader = new ElCascader();
    ElCascaderOption guide(QStringLiteral("指南"));
    ElCascaderOption install(QStringLiteral("安装"), QStringLiteral("install"));
    install.children = {ElCascaderOption(QStringLiteral("源码构建"), QStringLiteral("source")),
                        ElCascaderOption(QStringLiteral("包管理"), QStringLiteral("package"))};
    guide.children = {install};
    cascader->setOptions({guide});
    cascader->setValuePath({QStringLiteral("guide"), QStringLiteral("install"), QStringLiteral("package")});
    auto* treeSelect = new ElTreeSelect();
    ElTreeSelectNode root(QStringLiteral("全部"));
    root.children = {ElTreeSelectNode(QStringLiteral("Qt"), QStringLiteral("qt")),
                     ElTreeSelectNode(QStringLiteral("WPF"), QStringLiteral("wpf"))};
    treeSelect->setNodes({root});
    treeSelect->setValue(QStringLiteral("qt"));
    auto* mention = new ElMention({ElMentionOption(QStringLiteral("alice")),
                                   ElMentionOption(QStringLiteral("bob"))});
    mention->setText(QStringLiteral("@al"));
    auto* pathPicker = new ElPathPicker(QStringLiteral("D:/code/ElPlus/artifacts"));
    auto* modelPicker = new ElModelPicker({ElModelPickerItem(QStringLiteral("el-plus-4.1"), QStringLiteral("128k")),
                                           ElModelPickerItem(QStringLiteral("el-plus-mini"), QStringLiteral("32k"))});
    auto* checks = new ElCheckboxGroup();
    checks->add(new ElCheckbox(QStringLiteral("复选框 A"), true));
    checks->add(new ElCheckbox(QStringLiteral("复选框 B")));
    auto* radios = new ElRadioGroup();
    radios->add(new ElRadio(QStringLiteral("选项一"), true));
    radios->add(new ElRadio(QStringLiteral("选项二")));
    auto* sw = new ElSwitch(true);
    sw->setActiveText(QStringLiteral("开"));
    sw->setInactiveText(QStringLiteral("关"));
    auto* slider = new ElSlider(40, 0, 100);
    auto* rate = new ElRate(5);
    rate->setValue(4.0);
    auto* form = new ElForm();
    form->addField(QStringLiteral("title"), QStringLiteral("标题"),
                   makeInput(QStringLiteral("我的第一篇笔记"), QStringLiteral("请输入标题")),
                   {ElFormRule().setRequired(true).setMessage(QStringLiteral("标题不能为空"))});
    form->addField(QStringLiteral("category"), QStringLiteral("分类"),
                   [&] { auto* s = new ElSelect(); s->setOptions({QStringLiteral("工作"), QStringLiteral("生活")}); s->setValue(QStringLiteral("工作")); return s; }());
    auto* right = column({row({checks, radios}), row({sw, slider}), rate, form,
                          row({mention, pathPicker}), row({cascader, treeSelect, modelPicker})});

    page->body()->addWidget(card(QStringLiteral("选择与校验"), right));
    return page;
}

// ── 布局 ────────────────────────────────────────────────────────────────
ElWidget* createLayoutPage() {
    auto* page = new DemoPage(QStringLiteral("布局容器"),
                              QStringLiteral("Container / Header / Aside / Main / Footer / Row / Col"));
    auto* container = new ElContainer(ElDirection::Vertical);
    container->setFixedHeight(210);
    auto* header = new ElHeader();
    header->add(new ElText(QStringLiteral("ElPlus Qt 示例窗口")));
    auto* footer = new ElFooter();
    footer->add(new ElText(QStringLiteral("状态：本地 · C++17 · Qt 6")));
    auto* body = new ElContainer(ElDirection::Horizontal);
    auto* aside = new ElAside();
    aside->add(new ElText(QStringLiteral("侧边导航")));
    auto* main = new ElMain();
    main->add(new ElText(QStringLiteral("主内容区域 Main")));
    main->add(new ElText(QStringLiteral("容器内边距来自令牌")));
    body->add(aside);
    body->add(main, 1);
    container->add(header);
    container->add(body, 1);
    container->add(footer);

    auto* rowCol = new ElRow(12);
    auto addMetric = [&](int span, const QString& title, double value, const QString& suffix) {
        auto* col = new ElCol(span);
        auto* stat = new ElStatistic(value, 0);
        stat->setSuffix(suffix);
        stat->setMinimumHeight(40);
        col->add(stat);
        rowCol->add(col);
    };
    addMetric(8, QStringLiteral("今日笔记"), 6, QStringLiteral("篇"));
    addMetric(8, QStringLiteral("总字数"), 1280, QStringLiteral("字"));
    addMetric(8, QStringLiteral("标签"), 12, QStringLiteral("个"));
    addMetric(12, QStringLiteral("活跃天数"), 18, QStringLiteral("天"));
    addMetric(12, QStringLiteral("回收站"), 2, QStringLiteral("项"));
    page->body()->addWidget(row({card(QStringLiteral("容器布局"), container),
                                 card(QStringLiteral("栅格 Row / Col"), rowCol)}, 14, 1));
    return page;
}

// ── 布局辅助 ────────────────────────────────────────────────────────────
ElWidget* createLayoutAuxPage() {
    auto* page = new DemoPage(QStringLiteral("布局辅助"),
                              QStringLiteral("Collapse / Splitter / ToolBar / StatusBar / Scrollbar / Affix / Backtop / SidePanel"));
    auto* collapse = new ElCollapse();
    collapse->addItem(QStringLiteral("基础用法"), QStringLiteral("basic"),
                      QStringLiteral("折叠面板内容区支持文本或自定义控件。"));
    collapse->addItem(QStringLiteral("手风琴模式"), QStringLiteral("accordion"),
                      QStringLiteral("同一时间只展开一个面板。"));
    collapse->addItem(QStringLiteral("嵌套内容"), QStringLiteral("nested"),
                      QStringLiteral("可以嵌入任意 ElPlus 控件。"));
    collapse->setActiveNames({QStringLiteral("basic")});

    auto* splitter = new ElSplitter(ElDirection::Horizontal);
    splitter->add(new ElText(QStringLiteral("左侧面板")));
    splitter->add(new ElText(QStringLiteral("右侧面板")));
    splitter->setFixedHeight(170);
    splitter->setRatio(0.42);

    auto* toolBar = new ElToolBar();
    toolBar->add(new ElButton(QStringLiteral("新建")));
    toolBar->add(new ElButton(QStringLiteral("保存")));
    toolBar->addSeparator();
    toolBar->add(new ElText(QStringLiteral("最近编辑：总览页")));
    toolBar->addStretch(1);
    toolBar->add(new ElTag(QStringLiteral("自动保存")));
    auto* statusBar = new ElStatusBar();
    statusBar->add(new ElText(QStringLiteral("就绪")));
    statusBar->addStretch(1);
    statusBar->add(new ElText(QStringLiteral("行 1，列 1")));
    auto* scrollbar = new ElScrollbar(Qt::Horizontal);
    scrollbar->setMaximum(200);
    scrollbar->setPageStep(60);
    scrollbar->setValue(60);

    page->body()->addWidget(grid({card(QStringLiteral("折叠面板 Collapse"), collapse),
                                  card(QStringLiteral("分割面板 Splitter"), splitter),
                                  card(QStringLiteral("工具栏 / 状态栏 / 滚动条"),
                                       column({toolBar, statusBar, scrollbar}))}, 3));

    auto* affix = new ElAffix();
    affix->setContent(new ElText(QStringLiteral("固钉内容")));
    affix->setFixed(true);
    auto* backtop = new ElBacktop();
    auto* sidePanelButton = new ElButton(QStringLiteral("打开侧边面板"));
    QObject::connect(sidePanelButton, &ElButton::clicked, page, [sidePanelButton]() {
        QWidget* host = sidePanelButton->window();
        auto* panel = new ElSidePanel(QStringLiteral("侧边面板"), host);
        panel->add(new ElText(QStringLiteral("从宿主右侧展开的属性面板。")));
        QObject::connect(panel, &ElSidePanel::closed, panel, &QObject::deleteLater);
        panel->open(host);
    });
    page->body()->addWidget(card(QStringLiteral("固钉 Affix / 回到顶部 Backtop / 侧边面板 SidePanel"),
                                 row({affix, backtop, sidePanelButton,
                                      new ElText(QStringLiteral("挂靠宿主右侧的辅助面板与快速定位入口。"))})));
    return page;
}

// ── 数据展示 ─────────────────────────────────────────────────────────────
ElWidget* createDataPage() {
    auto* page = new DemoPage(QStringLiteral("数据展示"),
                              QStringLiteral("表格 / 描述列表 / 时间线"));
    auto* table = new ElTable(
        {ElTableColumn(QStringLiteral("标题"), QStringLiteral("title"), -1, true),
         ElTableColumn(QStringLiteral("分类"), QStringLiteral("category"), 100),
         ElTableColumn(QStringLiteral("更新时间"), QStringLiteral("updated"), 130)},
        {ElTableRow({QStringLiteral("ElPlus 架构概览"), QStringLiteral("开发"), QStringLiteral("12-30 09:20")}),
         ElTableRow({QStringLiteral("令牌体系与主题"), QStringLiteral("设计"), QStringLiteral("12-29 18:05")}),
         ElTableRow({QStringLiteral("Qt C++ 移植记录"), QStringLiteral("开发"), QStringLiteral("12-28 21:40")}),
         ElTableRow({QStringLiteral("发布检查清单"), QStringLiteral("流程"), QStringLiteral("12-27 14:10")})});
    table->setStripe(true);
    table->setCurrentRow(0);
    auto* descriptions = new ElDescriptions(2);
    descriptions->addItem(QStringLiteral("项目"), QStringLiteral("ElPlus"));
    descriptions->addItem(QStringLiteral("模块"), QStringLiteral("ElPlus.QtCpp"));
    descriptions->addItem(QStringLiteral("语言"), QStringLiteral("C++17"));
    descriptions->addItem(QStringLiteral("依赖"), QStringLiteral("Qt 6.5+"));
    auto* timeline = new ElTimeline();
    timeline->addItem(ElTimelineItem(QStringLiteral("完成核心与令牌加载"), QStringLiteral("09:00"), true));
    timeline->addItem(ElTimelineItem(QStringLiteral("121 个真实控件全部通过渲染"), QStringLiteral("10:30"), true));
    timeline->addItem(QStringLiteral("生成 Demo 与截图"), QStringLiteral("11:15"));

    page->body()->addWidget(row({card(QStringLiteral("表格 Table"), table),
                                 card(QStringLiteral("描述列表 / 时间线"), column({descriptions, timeline}))}, 14, 2));
    return page;
}

// ── 树与列表 ────────────────────────────────────────────────────────────
ElWidget* createDataListPage() {
    auto* page = new DemoPage(QStringLiteral("树与列表"),
                              QStringLiteral("树 / 列表 / 轮播 / 图片"));
    auto* tree = new ElTree();
    ElTreeNode root(QStringLiteral("ElPlus"), QStringLiteral("root"));
    ElTreeNode qt(QStringLiteral("Qt C++"), QStringLiteral("qt"));
    qt.children = {ElTreeNode(QStringLiteral("基础组件"), QStringLiteral("basic")),
                   ElTreeNode(QStringLiteral("AI 组件"), QStringLiteral("ai"))};
    root.children = {qt, ElTreeNode(QStringLiteral("WPF"), QStringLiteral("wpf"))};
    root.expanded = true;
    qt.expanded = true;
    tree->setNodes({root});
    tree->setShowCheckbox(true);
    tree->setCheckedKeys({QStringLiteral("basic"), QStringLiteral("ai")});

    auto* list = new ElListBox({QStringLiteral("工作笔记"), QStringLiteral("读书摘录"),
                                QStringLiteral("旅行计划"), QStringLiteral("灵感碎片")});
    list->setCurrentIndex(1);
    list->setValue({QStringLiteral("读书摘录")});

    auto* carousel = new ElCarousel();
    carousel->addItem(QStringLiteral("本地优先"));
    carousel->addItem(QStringLiteral("令牌驱动"));
    carousel->addItem(QStringLiteral("双端一致"));
    carousel->setAutoplay(false);
    carousel->setCurrentIndex(1);
    carousel->setFixedHeight(170);

    auto* image = new ElImage();
    image->setAlt(QStringLiteral("示例图片占位"));
    image->setMinimumHeight(140);

    page->body()->addWidget(grid({card(QStringLiteral("树 Tree"), tree),
                                  card(QStringLiteral("列表 ListBox"), list),
                                  card(QStringLiteral("轮播 Carousel"), carousel),
                                  card(QStringLiteral("图片 Image"), image)}, 4));
    return page;
}

// ── 导航 ────────────────────────────────────────────────────────────────
ElWidget* createNavigationPage() {
    auto* page = new DemoPage(QStringLiteral("导航组件"),
                              QStringLiteral("标签页 / 面包屑 / 步骤条 / 分页"));
    auto* tabs = new ElTabs();
    tabs->addTab(QStringLiteral("概览"), QStringLiteral("overview"),
                 row({new ElText(QStringLiteral("标签页内容区域：概览"))}));
    tabs->addTab(QStringLiteral("配置"), QStringLiteral("config"),
                 row({new ElText(QStringLiteral("标签页内容区域：配置"))}));
    tabs->addTab(QStringLiteral("日志"), QStringLiteral("logs"),
                 row({new ElText(QStringLiteral("标签页内容区域：日志"))}));
    tabs->setClosable(true);
    tabs->setFixedHeight(220);

    auto* breadcrumb = new ElBreadcrumb();
    breadcrumb->addItem(QStringLiteral("首页"), QStringLiteral("/"));
    breadcrumb->addItem(QStringLiteral("组件"));
    breadcrumb->addItem(QStringLiteral("导航"));
    auto* pagination = new ElPagination(86, 10);
    pagination->setCurrentPage(3);
    pagination->setPageSizes({10, 20, 50});
    auto* steps = new ElSteps();
    steps->addStep(QStringLiteral("填写信息"), QStringLiteral("账号与偏好"));
    steps->addStep(QStringLiteral("确认配置"), QStringLiteral("检查选项"));
    steps->addStep(QStringLiteral("完成创建"));
    steps->setActive(1);

    auto* menu = new ElMenu();
    menu->addItem(QStringLiteral("home"), QStringLiteral("首页"), QStringLiteral("house"));
    menu->addItem(QStringLiteral("docs"), QStringLiteral("文档"), QStringLiteral("document"));
    auto* sub = menu->addSubmenu(QStringLiteral("components"), QStringLiteral("组件"), QStringLiteral("menu"));
    sub->addItem(QStringLiteral("basic"), QStringLiteral("基础组件"));
    sub->addItem(QStringLiteral("form"), QStringLiteral("表单组件"));
    menu->addItem(QStringLiteral("about"), QStringLiteral("关于"), QStringLiteral("info-filled"));
    menu->setActiveIndex(QStringLiteral("docs"));
    menu->setFixedHeight(210);

    auto* anchor = new ElAnchor();
    anchor->addLink(QStringLiteral("基础用法"), QStringLiteral("#basic"));
    anchor->addLink(QStringLiteral("主题"), QStringLiteral("#theme"));
    anchor->addLink(QStringLiteral("浮层"), QStringLiteral("#overlay"));
    anchor->setActiveHref(QStringLiteral("#theme"));

    auto* notes = new ElNotificationCenter();
    notes->addNotification(ElNotificationItem(QStringLiteral("构建完成"), QStringLiteral("121 个真实控件全部通过渲染"),
                                              QStringLiteral("10:30")));
    notes->addNotification(ElNotificationItem(QStringLiteral("评论提醒"), QStringLiteral("有一篇笔记收到回复"),
                                              QStringLiteral("10:12")));
    notes->addNotification(ElNotificationItem(QStringLiteral("系统通知"), QStringLiteral("主题令牌已同步"),
                                              QStringLiteral("09:40"), true));

    page->body()->addWidget(row({card(QStringLiteral("标签页 Tabs"), tabs),
                                 card(QStringLiteral("面包屑 / 步骤条"), column({
                                     breadcrumb,
                                     pagination,
                                     steps}))}, 14, 1));
    return page;
}

// ── 菜单与通知 ──────────────────────────────────────────────────────────
ElWidget* createNavigationMenuPage() {
    auto* page = new DemoPage(QStringLiteral("菜单与通知"),
                              QStringLiteral("Menu / Anchor / NotificationCenter"));
    auto* menu = new ElMenu();
    menu->addItem(QStringLiteral("home"), QStringLiteral("首页"), QStringLiteral("house"));
    menu->addItem(QStringLiteral("docs"), QStringLiteral("文档"), QStringLiteral("document"));
    auto* sub = menu->addSubmenu(QStringLiteral("components"), QStringLiteral("组件"), QStringLiteral("menu"));
    sub->addItem(QStringLiteral("basic"), QStringLiteral("基础组件"));
    sub->addItem(QStringLiteral("form"), QStringLiteral("表单组件"));
    menu->addItem(QStringLiteral("about"), QStringLiteral("关于"), QStringLiteral("info-filled"));
    menu->setActiveIndex(QStringLiteral("docs"));
    menu->setFixedHeight(210);

    auto* anchor = new ElAnchor();
    anchor->addLink(QStringLiteral("基础用法"), QStringLiteral("#basic"));
    anchor->addLink(QStringLiteral("主题"), QStringLiteral("#theme"));
    anchor->addLink(QStringLiteral("浮层"), QStringLiteral("#overlay"));
    anchor->setActiveHref(QStringLiteral("#theme"));

    auto* notes = new ElNotificationCenter();
    notes->addNotification(ElNotificationItem(QStringLiteral("构建完成"), QStringLiteral("121 个真实控件全部通过渲染"),
                                              QStringLiteral("10:30")));
    notes->addNotification(ElNotificationItem(QStringLiteral("评论提醒"), QStringLiteral("有一篇笔记收到回复"),
                                              QStringLiteral("10:12")));
    notes->addNotification(ElNotificationItem(QStringLiteral("系统通知"), QStringLiteral("主题令牌已同步"),
                                              QStringLiteral("09:40"), true));

    page->body()->addWidget(row({card(QStringLiteral("导航菜单 Menu"), menu),
                                 card(QStringLiteral("锚点 Anchor"), anchor),
                                 card(QStringLiteral("通知中心"), notes)}, 14, 1));
    return page;
}

// ── 反馈与浮层 ───────────────────────────────────────────────────────────
ElWidget* createFeedbackPage() {
    auto* page = new DemoPage(QStringLiteral("反馈与浮层"),
                              QStringLiteral("Dialog / Drawer / Message / Notification / MessageBox / Loading"));
    auto addTrigger = [](const QString& title, const QString& desc, const QString& buttonText,
                         std::function<void(QWidget*)> onClick) {
        auto* pageWidget = new QWidget();
        auto* layout = new QVBoxLayout(pageWidget);
        layout->setContentsMargins(0, 0, 0, 0);
        layout->setSpacing(10);
        auto* text = new ElText(desc);
        layout->addWidget(text);
        auto* button = new ElButton(buttonText);
        button->setButtonType(ElButtonType::Primary);
        QObject::connect(button, &ElButton::clicked, pageWidget, [pageWidget, onClick]() {
            onClick(pageWidget->window());
        });
        layout->addWidget(button, 0, Qt::AlignLeft);
        return card(title, pageWidget);
    };

    auto* openDialog = addTrigger(QStringLiteral("对话框 Dialog"),
                                  QStringLiteral("模态遮罩 + 居中面板，可拖拽、可关闭。"),
                                  QStringLiteral("打开对话框"), [](QWidget* host) {
        auto* dialog = new ElDialog(QStringLiteral("编辑笔记"), host);
        dialog->setDialogWidth(360);
        dialog->setContentWidget(new ElText(QStringLiteral("这是通过 OverlayManager 打开的对话框内容。")));
        QObject::connect(dialog, &ElOverlay::closed, dialog, &QObject::deleteLater);
        dialog->open(host);
    });
    auto* openDrawer = addTrigger(QStringLiteral("抽屉 Drawer"),
                                  QStringLiteral("从右侧滑出，承载详情与辅助编辑。"),
                                  QStringLiteral("打开抽屉"), [](QWidget* host) {
        auto* drawer = new ElDrawer(QStringLiteral("笔记详情"), host);
        drawer->setDrawerSize(320);
        drawer->setContentWidget(new ElText(QStringLiteral("抽屉内容区，适合放属性面板。")));
        QObject::connect(drawer, &ElOverlay::closed, drawer, &QObject::deleteLater);
        drawer->open(host);
    });
    auto* showMessage = addTrigger(QStringLiteral("消息 Message"),
                                   QStringLiteral("顶部居中轻提示，自动消失。"),
                                   QStringLiteral("显示成功消息"), [](QWidget* host) {
        ElMessage::success(QStringLiteral("保存成功"), 2200, host);
    });
    auto* showNotification = addTrigger(QStringLiteral("通知 Notification"),
                                        QStringLiteral("角落堆叠通知，可手动关闭。"),
                                        QStringLiteral("显示通知"), [](QWidget* host) {
        ElNotification::success(QStringLiteral("后台任务完成"),
                                QStringLiteral("导出已生成 24 张截图"), host, 3000);
    });
    auto* showConfirm = addTrigger(QStringLiteral("确认框 MessageBox"),
                                   QStringLiteral("alert / confirm / prompt 三种模式。"),
                                   QStringLiteral("打开确认框"), [](QWidget* host) {
        auto* box = new ElMessageBox(QStringLiteral("确认删除"), QStringLiteral("删除后可在回收站恢复。"),
                                     ElMessageType::Warning, host);
        box->setShowInput(true);
        box->setInputPlaceholder(QStringLiteral("输入删除原因（可选）"));
        QObject::connect(box, &ElOverlay::closed, box, &QObject::deleteLater);
        box->open(host);
    });
    auto* showLoading = addTrigger(QStringLiteral("加载 Loading"),
                                   QStringLiteral("目标控件上方遮罩与旋转指示。"),
                                   QStringLiteral("显示加载 1.5 秒"), [](QWidget* host) {
        QWidget* target = host;
        ElLoading::showFor(target, QStringLiteral("正在加载"));
        QTimer::singleShot(1500, target, [target]() { ElLoading::hideFor(target); });
    });

    page->body()->addWidget(grid({openDialog, openDrawer, showMessage, showNotification,
                                  showConfirm, showLoading}, 3));
    return page;
}

// ── 浮层与引导 ──────────────────────────────────────────────────────────
ElWidget* createFeedbackFloatPage() {
    auto* page = new DemoPage(QStringLiteral("浮层与引导"),
                              QStringLiteral("Tooltip / Popover / Dropdown / Popconfirm / CommandPalette / Tour"));
    struct TriggerCell {
        ElCard* card = nullptr;
        ElButton* button = nullptr;
        QWidget* body = nullptr;
    };
    auto makeCell = [](const QString& title, const QString& desc, const QString& buttonText) {
        auto* body = new QWidget();
        auto* layout = new QVBoxLayout(body);
        layout->setContentsMargins(0, 0, 0, 0);
        layout->setSpacing(10);
        layout->addWidget(new ElText(desc));
        auto* button = new ElButton(buttonText);
        button->setButtonType(ElButtonType::Primary);
        layout->addWidget(button, 0, Qt::AlignLeft);
        return TriggerCell{card(title, body), button, body};
    };

    TriggerCell tipCell = makeCell(QStringLiteral("文字提示 Tooltip"),
                                   QStringLiteral("悬停锚点时显示轻量文字提示。"),
                                   QStringLiteral("悬停查看提示"));
    auto* tooltip = new ElTooltip(QStringLiteral("这是一条文字提示 Tooltip"), tipCell.body);
    tooltip->attach(tipCell.button);

    TriggerCell popoverCell = makeCell(QStringLiteral("弹出框 Popover"),
                                       QStringLiteral("标题 + 正文，定位在锚点旁。"),
                                       QStringLiteral("打开弹出框"));
    QObject::connect(popoverCell.button, &ElButton::clicked, popoverCell.body,
                     [popoverCell]() {
        QWidget* host = popoverCell.body->window();
        auto* overlay = new ElPopover(QStringLiteral("弹出框 Popover"),
                                      QStringLiteral("标题 + 正文，定位在锚点旁。"), host);
        QObject::connect(overlay, &ElOverlay::closed, overlay, &QObject::deleteLater);
        overlay->showAt(popoverCell.button);
    });

    TriggerCell dropdownCell = makeCell(QStringLiteral("下拉菜单 Dropdown"),
                                        QStringLiteral("锚点展开菜单，选择后发出命令。"),
                                        QStringLiteral("展开下拉菜单"));
    QObject::connect(dropdownCell.button, &ElButton::clicked, dropdownCell.body,
                     [dropdownCell]() {
        QWidget* host = dropdownCell.body->window();
        auto* overlay = new ElDropdown({QStringLiteral("编辑"), QStringLiteral("复制链接"),
                                        QStringLiteral("删除")}, host);
        QObject::connect(overlay, &ElOverlay::closed, overlay, &QObject::deleteLater);
        overlay->showAt(dropdownCell.button);
    });

    TriggerCell popconfirmCell = makeCell(QStringLiteral("气泡确认 Popconfirm"),
                                          QStringLiteral("在锚点旁二次确认危险操作。"),
                                          QStringLiteral("打开气泡确认"));
    QObject::connect(popconfirmCell.button, &ElButton::clicked, popconfirmCell.body,
                     [popconfirmCell]() {
        QWidget* host = popconfirmCell.body->window();
        auto* overlay = new ElPopconfirm(QStringLiteral("确认删除这条记录吗？"), host);
        QObject::connect(overlay, &ElOverlay::closed, overlay, &QObject::deleteLater);
        overlay->showAt(popconfirmCell.button);
    });

    TriggerCell paletteCell = makeCell(QStringLiteral("命令面板 CommandPalette"),
                                       QStringLiteral("搜索、过滤并通过键盘执行命令。"),
                                       QStringLiteral("打开命令面板"));
    QObject::connect(paletteCell.button, &ElButton::clicked, paletteCell.body,
                     [paletteCell]() {
        QWidget* host = paletteCell.body->window();
        auto* palette = new ElCommandPalette(host);
        palette->addItem(ElCommandPaletteItem(QStringLiteral("构建项目"),
                                              QStringLiteral("cmake --build build"),
                                              QStringLiteral("构建"), QStringLiteral("Ctrl+B")));
        palette->addCommand(QStringLiteral("运行测试"), QStringLiteral("ctest --output-on-failure"),
                            QStringLiteral("测试"), QStringLiteral("Ctrl+T"));
        QObject::connect(palette, &ElCommandPalette::executed, palette,
                         [](const ElCommandPaletteExecutedEventArgs& args) { Q_UNUSED(args); });
        QObject::connect(palette, &ElOverlay::closed, palette, &QObject::deleteLater);
        palette->open(host);
    });

    TriggerCell tourCell = makeCell(QStringLiteral("漫游引导 Tour"),
                                    QStringLiteral("聚光遮罩 + 跟随目标的步骤卡片。"),
                                    QStringLiteral("开始漫游引导"));
    QObject::connect(tourCell.button, &ElButton::clicked, tourCell.body,
                     [tourCell]() {
        QWidget* host = tourCell.body->window();
        auto* tour = new ElTour(host);
        tour->addStep(tourCell.button, QStringLiteral("漫游引导"),
                      QStringLiteral("高亮目标控件并显示说明卡片。"),
                      ElOverlayPlacement::Bottom);
        QObject::connect(tour, &ElTour::finished, tour, &QObject::deleteLater);
        QObject::connect(tour, &ElTour::stopped, tour, &QObject::deleteLater);
        tour->start(host);
    });

    page->body()->addWidget(grid({tipCell.card, popoverCell.card, dropdownCell.card,
                                  popconfirmCell.card, paletteCell.card, tourCell.card}, 3));
    auto* alert = new ElAlert(QStringLiteral("浮层统一出口：ElOverlayManager"),
                              ElAlertType::Info);
    alert->setDescription(QStringLiteral("Tooltip / Popover / Dropdown / Select / Dialog / Drawer / Message / Notification "
                                         "全部经 ElOverlayManager 登记与关闭。"));
    alert->setClosable(false);
    page->body()->addWidget(alert);
    return page;
}

// ── 图表与工业组件 ───────────────────────────────────────────────────────
ElWidget* createChartsPage() {
    auto* page = new DemoPage(QStringLiteral("图表"),
                              QStringLiteral("折线 / 柱状 / 环形 / 雷达"));
    auto* chart = new ElChart();
    chart->setChartType(QStringLiteral("Line"));
    chart->setTitle(QStringLiteral("近五日活跃度"));
    chart->setCategories({QStringLiteral("周一"), QStringLiteral("周二"), QStringLiteral("周三"),
                          QStringLiteral("周四"), QStringLiteral("周五")});
    chart->setSeries({ElChartSeries(QStringLiteral("笔记"), {12, 18, 15, 24, 21}),
                      ElChartSeries(QStringLiteral("任务"), {8, 10, 13, 12, 16})});
    chart->setSmooth(true);
    chart->setFixedHeight(280);

    auto* pie = new ElPieChart();
    pie->setDonut(true);
    pie->setInnerRatio(0.62);
    pie->setCenterText(QStringLiteral("128篇"));
    pie->setTitle(QStringLiteral("分类占比"));
    pie->setData({ElPieSlice(QStringLiteral("工作"), 46),
                  ElPieSlice(QStringLiteral("生活"), 32),
                  ElPieSlice(QStringLiteral("学习"), 28),
                  ElPieSlice(QStringLiteral("灵感"), 22)});
    pie->setFixedHeight(280);

    auto* radar = new ElRadarChart();
    radar->setTitle(QStringLiteral("组件维度评估"));
    radar->setIndicators({QStringLiteral("覆盖"), QStringLiteral("主题"), QStringLiteral("性能"),
                          QStringLiteral("文档"), QStringLiteral("易用")});
    radar->setSeries({ElRadarSeries(QStringLiteral("当前"), {95, 90, 82, 88, 84}),
                      ElRadarSeries(QStringLiteral("目标"), {100, 95, 90, 95, 92})});
    radar->setFixedHeight(270);

    page->body()->addWidget(row({card(QStringLiteral("折线图 / 柱状图 ElChart"), chart),
                                 card(QStringLiteral("环形图 ElPieChart"), pie)}, 14, 3));
    page->body()->addWidget(card(QStringLiteral("雷达图 ElRadarChart"), radar));
    return page;
}

// ── 工业组件 ────────────────────────────────────────────────────────────
ElWidget* createIndustrialPage() {
    auto* page = new DemoPage(QStringLiteral("工业组件"),
                              QStringLiteral("仪表盘 / 电池 / 信号 / LED / 进度"));
    auto* gauge = new ElGauge(72, 100);
    gauge->setTitle(QStringLiteral("CPU"));
    gauge->setUnit(QStringLiteral("%"));
    gauge->setWarnValue(85);
    gauge->setFixedHeight(220);

    auto* battery = new ElBattery(76);
    battery->setCharging(true);
    auto* signal = new ElSignal(4);
    auto* led = new ElLedLabel(QStringLiteral("同步服务运行中"), true, QStringLiteral("Success"));
    auto* ledWarn = new ElLedLabel(QStringLiteral("备份延迟"), false, QStringLiteral("Warning"));
    auto* industrial = column({row({battery, signal}), led, ledWarn,
                               new ElProgress(64.0)});

    page->body()->addWidget(row({card(QStringLiteral("仪表盘 ElGauge"), gauge),
                                 card(QStringLiteral("工业状态"), industrial)}, 14, 2));
    return page;
}

// ── 文档与编辑 ───────────────────────────────────────────────────────────
ElWidget* createDocumentPage() {
    auto* page = new DemoPage(QStringLiteral("文档与编辑"),
                              QStringLiteral("Markdown / 富文本"));
    auto* markdown = new ElMarkdown(
        QStringLiteral("# ElPlus Qt C++\n\n"
                       "支持 **流式输出** 与 `inline code`。\n\n"
                       "- 令牌统一\n- 主题自动切换\n- 121 个真实控件\n\n"
                       "> 行为与 API 对齐 Element Plus，底层用 Qt 原生自绘实现。"));
    markdown->setFixedHeight(250);
    auto* rich = new ElRichText(QStringLiteral("富文本编辑器：支持加粗、斜体、下划线、标题、列表与对齐。"));
    rich->setFixedHeight(250);
    page->body()->addWidget(row({card(QStringLiteral("Markdown"), markdown),
                                 card(QStringLiteral("富文本 RichText"), rich)}, 14, 1));
    return page;
}

// ── 终端与媒体 ──────────────────────────────────────────────────────────
ElWidget* createMediaPage() {
    auto* page = new DemoPage(QStringLiteral("终端与媒体"),
                              QStringLiteral("终端 / 图片裁剪 / 水印"));
    auto* terminal = new ElTerminalView(QStringLiteral("构建日志"));
    terminal->appendLine(QStringLiteral("$ cmake --build build"), QStringLiteral("input"));
    terminal->appendLine(QStringLiteral("[121/121] Linking CXX executable ElPlusQtDemo"), QStringLiteral("stdout"));
    terminal->appendLine(QStringLiteral("warning: 0 errors, 0 warnings"), QStringLiteral("stdout"));
    terminal->appendLine(QStringLiteral("Build finished successfully."), QStringLiteral("system"));
    terminal->setFixedHeight(180);

    auto* cropper = new ElImageCropper();
    cropper->setImage(makeSampleImage());
    cropper->setOutputWidth(240);
    cropper->setOutputHeight(160);
    cropper->setFixedHeight(200);

    auto* watermark = new ElWatermark(QStringLiteral("ElPlus · 预览"));
    watermark->setContent(new ElText(QStringLiteral("水印层覆盖在任意内容控件之上。")));
    watermark->setFixedHeight(180);

    page->body()->addWidget(row({card(QStringLiteral("终端 TerminalView"), terminal),
                                 card(QStringLiteral("图片裁剪 ImageCropper"), cropper),
                                 card(QStringLiteral("水印 Watermark"), watermark)}, 14, 2));
    return page;
}

// ── AI · 对话 ────────────────────────────────────────────────────────────
ElWidget* createAiChatPage() {
    auto* page = new DemoPage(QStringLiteral("AI · 对话"),
                              QStringLiteral("ChatStream / PromptComposer"));
    auto* stream = new ElChatStream();
    stream->addMessage(QStringLiteral("user"), QStringLiteral("帮我总结一下 ElPlus.QtCpp 的交付内容。"));
    stream->addMessage(QStringLiteral("assistant"), QStringLiteral("已完成 121 个真实控件的 Qt C++ 移植，"), QString(), QString(), true);
    stream->appendChunk(QStringLiteral("支持共享令牌、主题、语言包与图标。"));
    stream->finishStreaming();
    stream->setFixedHeight(280);

    auto* composer = new ElPromptComposer(QStringLiteral("输入消息，Enter 发送，Shift+Enter 换行"));
    composer->setModels({QStringLiteral("el-plus-4.1"), QStringLiteral("el-plus-mini")});
    composer->setText(QStringLiteral("继续完善 Demo 与截图"));
    composer->setFixedHeight(136);

    page->body()->addWidget(card(QStringLiteral("流式对话 ElChatStream"), column({stream, composer})));
    return page;
}

// ── AI · 推理与工具 ─────────────────────────────────────────────────────
ElWidget* createAiTracePage() {
    auto* page = new DemoPage(QStringLiteral("AI · 推理与工具"),
                              QStringLiteral("ReasoningTrace / ToolCallCard / SuggestionChips / ContextMeter / InlineAiToolbar"));
    auto* trace = new ElReasoningTrace(QStringLiteral("思考过程"));
    trace->addStep(QStringLiteral("理解目标"), QStringLiteral("桌面端控件全覆盖"));
    trace->addStep(QStringLiteral("检查令牌"), QStringLiteral("共享 tokens.json"));
    trace->addStep(QStringLiteral("生成结果"), QStringLiteral("输出验证清单"));
    trace->setExpanded(true);
    auto* tool = new ElToolCallCard(QStringLiteral("run_tests"));
    tool->setArguments(QStringLiteral("{\"target\":\"ElPlusQt\",\"mode\":\"offscreen\"}"));
    tool->setResult(QStringLiteral("3 suites passed, 0 failed"), QStringLiteral("Success"));
    tool->setDurationMs(412);
    tool->setExpanded(true);
    auto* chips = new ElSuggestionChips(QStringLiteral("继续提问"));
    chips->setSuggestions({QStringLiteral("对比 WPF 差异"), QStringLiteral("生成发布说明"),
                           QStringLiteral("检查主题令牌")});
    auto* meter = new ElContextMeter(768, 1024);
    auto* inlineBar = new ElInlineAiToolbar();
    inlineBar->setActions({QStringLiteral("润色"), QStringLiteral("翻译"), QStringLiteral("总结")});

    page->body()->addWidget(card(QStringLiteral("推理与工具"), column({trace, tool, chips})));
    page->body()->addWidget(row({card(QStringLiteral("上下文计量"), meter),
                                 card(QStringLiteral("行内 AI 工具条"), inlineBar)}, 14, 1));
    return page;
}

// ── AI · 卡片 ────────────────────────────────────────────────────────────
ElWidget* createAiCardsPage() {
    auto* page = new DemoPage(QStringLiteral("AI · 卡片"),
                              QStringLiteral("ApprovalCard / DiffView"));
    auto* approval = new ElApprovalCard(QStringLiteral("费用报销审批"));
    approval->setDescription(QStringLiteral("提交 12 月差旅报销，共 3 笔明细。"));
    approval->setRequester(QStringLiteral("张三"));
    approval->setAmount(1280.0);
    approval->setDetails({{QStringLiteral("部门"), QStringLiteral("研发部")},
                          {QStringLiteral("项目"), QStringLiteral("ElPlus Qt")}});

    auto* diff = new ElDiffView();
    diff->setFilename(QStringLiteral("CMakeLists.txt"));
    diff->setDiff({QStringLiteral("add_library(ElPlusQt STATIC ${SOURCES})"),
                   QStringLiteral("target_link_libraries(ElPlusQt PUBLIC Qt6::Widgets)")},
                  {QStringLiteral("add_library(ElPlusQt STATIC ${SOURCES})"),
                   QStringLiteral("target_link_libraries(ElPlusQt PUBLIC Qt6::Widgets Qt6::Svg)")});
    diff->setFixedHeight(220);

    page->body()->addWidget(row({card(QStringLiteral("审批卡 ElApprovalCard"), approval),
                                 card(QStringLiteral("差异对比 ElDiffView"), diff)}, 14, 1));
    return page;
}

// ── AI · 协作 ───────────────────────────────────────────────────────────
ElWidget* createAiAgentPage() {
    auto* page = new DemoPage(QStringLiteral("AI · 协作"),
                              QStringLiteral("ArtifactCard / CitationList / AgentPlan / AgentTree"));
    auto* artifact = new ElArtifactCard();
    artifact->setArtifact(QStringLiteral("验证报告"), QStringLiteral("qtcpp-report.pdf"),
                          QStringLiteral("pdf"), 245760, QStringLiteral("包含 121 控件渲染与 36 个测试函数结果"));
    artifact->setActions({QStringLiteral("打开"), QStringLiteral("下载")});

    auto* citations = new ElCitationList();
    citations->setCitations({
        ElCitation(QStringLiteral("Qt 6 Widgets 文档"), QStringLiteral("Widget 渲染与样式"),
                   QStringLiteral("doc.qt.io"), QStringLiteral("https://doc.qt.io")),
        ElCitation(QStringLiteral("Element Plus"), QStringLiteral("组件行为与属性对齐"),
                   QStringLiteral("element-plus.org"), QStringLiteral("https://element-plus.org"))});

    auto* plan = new ElAgentPlan(QStringLiteral("执行计划"));
    plan->addStep(QStringLiteral("生成页面"), QStringLiteral("构建 24 个 Demo 页面"), QStringLiteral("done"));
    plan->addStep(QStringLiteral("离屏截图"), QStringLiteral("浅色与深色主题"), QStringLiteral("running"));
    plan->addStep(QStringLiteral("验收"), QStringLiteral("检查令牌与守卫"), QStringLiteral("pending"));

    auto* tree = new ElAgentTree(QStringLiteral("Agent 执行树"));
    tree->setTree({ElAgentNode(QStringLiteral("协调者"), QStringLiteral("running"), QString(), 320,
                               {ElAgentNode(QStringLiteral("布局生成"), QStringLiteral("done"), QString(), 120),
                                ElAgentNode(QStringLiteral("截图校验"), QStringLiteral("running"), QString(), 80),
                                ElAgentNode(QStringLiteral("文档整理"), QStringLiteral("pending"))})});
    tree->expandAll();

    page->body()->addWidget(row({
        card(QStringLiteral("产物卡 ElArtifactCard"), artifact),
        card(QStringLiteral("引用来源 ElCitationList"), citations),
        card(QStringLiteral("Agent 计划 / 执行树"), column({plan, tree})),
    }, 14, 2));
    return page;
}

// ── 更多组件 ────────────────────────────────────────────────────────────
ElWidget* createMorePage() {
    auto* page = new DemoPage(QStringLiteral("更多组件"),
                              QStringLiteral("Icon / Link / Paragraph / Space / ButtonGroup / CheckboxButton / RadioButton / SearchBox / SelectV2 / TimeSelect / FormItem / SegmentedItem / SkeletonItem"));
    QList<QWidget*> iconWidgets;
    for (const QString& name : {QStringLiteral("house"), QStringLiteral("document"),
                                QStringLiteral("search"), QStringLiteral("setting"),
                                QStringLiteral("star"), QStringLiteral("warning"),
                                QStringLiteral("info-filled"), QStringLiteral("check")}) {
        auto* icon = new ElIcon(name);
        icon->setIconSize(18);
        iconWidgets.append(icon);
    }
    auto* linkPrimary = new ElLink(QStringLiteral("主要链接"), QStringLiteral("#"));
    linkPrimary->setLinkType(ElLinkType::Primary);
    auto* linkSuccess = new ElLink(QStringLiteral("成功链接"), QStringLiteral("#"));
    linkSuccess->setLinkType(ElLinkType::Success);
    auto* linkDanger = new ElLink(QStringLiteral("危险链接"), QStringLiteral("#"));
    linkDanger->setLinkType(ElLinkType::Danger);
    auto* paragraph = new ElParagraph(QStringLiteral("段落组件承载说明文字，颜色与行距全部来自令牌。"));
    paragraph->setTextType(ElTextType::Info);
    auto* space = new ElSpace();
    space->add(new ElTag(QStringLiteral("间距一")));
    space->add(new ElTag(QStringLiteral("间距二"), ElTagType::Success));
    space->add(new ElButton(QStringLiteral("操作")));
    auto* typographyBody = column({row(iconWidgets, 12), row({linkPrimary, linkSuccess, linkDanger}),
                                   paragraph, space});

    auto* checkButtonA = new ElCheckboxButton(QStringLiteral("复选按钮 A"), true);
    auto* checkButtonB = new ElCheckboxButton(QStringLiteral("复选按钮 B"));
    auto* radioButtonA = new ElRadioButton(QStringLiteral("单选按钮 A"), true);
    auto* radioButtonB = new ElRadioButton(QStringLiteral("单选按钮 B"));
    auto* searchBox = new ElSearchBox(QStringLiteral("搜索"));
    auto* selectV2 = new ElSelectV2();
    selectV2->setOptions({ElSelectOption(QStringLiteral("选项一"), QStringLiteral("one")),
                          ElSelectOption(QStringLiteral("选项二"), QStringLiteral("two"))});
    selectV2->setValue(QStringLiteral("one"));
    auto* timeSelect = new ElTimeSelect(QStringLiteral("09:30"));
    auto* formItem = new ElFormItem(QStringLiteral("note"), QStringLiteral("备注"),
                                    makeInput(QStringLiteral("表单项内容"), QStringLiteral("请输入备注")));
    formItem->setLabelOnTop(true);
    auto* formExtraBody = column({row({checkButtonA, checkButtonB}),
                                  row({radioButtonA, radioButtonB}),
                                  row({searchBox, selectV2}),
                                  row({timeSelect, formItem})});

    auto* buttonGroup = new ElButtonGroup();
    buttonGroup->addButton(new ElButton(QStringLiteral("左")));
    buttonGroup->addButton(new ElButton(QStringLiteral("中")));
    buttonGroup->addButton(new ElButton(QStringLiteral("右")));
    auto* segmentedItemSelected = new ElSegmentedItem(QStringLiteral("选中项"));
    segmentedItemSelected->setSelected(true);
    auto* segmentedItem = new ElSegmentedItem(QStringLiteral("普通项"));
    auto* skeletonButton = new ElSkeletonItem(ElSkeletonItem::Variant::Button);
    auto* skeletonText = new ElSkeletonItem(ElSkeletonItem::Variant::Text);
    auto* skeletonCircle = new ElSkeletonItem(ElSkeletonItem::Variant::Circle);
    auto* itemsBody = column({buttonGroup, row({segmentedItemSelected, segmentedItem}),
                              row({skeletonCircle, skeletonText}), row({skeletonButton})});

    page->body()->addWidget(grid({card(QStringLiteral("排版与图标"), typographyBody),
                                  card(QStringLiteral("表单补充"), formExtraBody),
                                  card(QStringLiteral("按钮组 / 分段项 / 骨架项"), itemsBody)}, 3));
    auto* kbdSmall = new ElKbd(QStringLiteral("Small"));
    kbdSmall->setElSize(ElSize::Small);
    auto* kbdLarge = new ElKbd(QStringLiteral("Large"));
    kbdLarge->setElSize(ElSize::Large);
    auto* kbdRow = row({new ElKbd(QStringLiteral("Ctrl")), new ElKbd(QStringLiteral("Shift")),
                        new ElKbd(QStringLiteral("P")), kbdSmall, kbdLarge});
    auto* noticeInfo = new ElNoticeBar(QStringLiteral("系统将于今晚 22:00 进行例行维护，预计持续 30 分钟。"),
                                       ElAlertType::Info);
    auto* noticeSuccess = new ElNoticeBar(QStringLiteral("版本 v1.4.0 已发布：新增 PinBox / NoticeBar / Kbd 三个组件。"),
                                          ElAlertType::Success);
    noticeSuccess->setClosable(true);
    auto* pinA = new ElPinBox(QStringLiteral("12"), 6);
    auto* pinB = new ElPinBox(QStringLiteral("2026"), 4);
    pinB->setMask(true);
    auto* pinC = new ElPinBox(QString(), 4);
    pinC->setElSize(ElSize::Large);
    auto* newBody = column({kbdRow, noticeInfo, noticeSuccess, row({pinA, pinB, pinC})});
    page->body()->addWidget(card(QStringLiteral("新增组件 · Kbd / NoticeBar / PinBox"), newBody));
    return page;
}

// ── 更多数据组件 ────────────────────────────────────────────────────────
ElWidget* createMoreDataPage() {
    auto* page = new DemoPage(QStringLiteral("更多数据组件"),
                              QStringLiteral("Calendar / TableV2 / TreeV2 / Wizard"));
    auto* calendar = new ElCalendar(QDate(2026, 12, 30));
    calendar->setSelectedDate(QDate(2026, 12, 30));

    auto* tableV2 = new ElTableV2(
        {ElTableColumn(QStringLiteral("组件"), QStringLiteral("name"), -1),
         ElTableColumn(QStringLiteral("状态"), QStringLiteral("status"), 100)},
        {ElTableRow({QStringLiteral("ElAffix"), QStringLiteral("已覆盖")}),
         ElTableRow({QStringLiteral("ElCalendar"), QStringLiteral("已覆盖")}),
         ElTableRow({QStringLiteral("ElWizard"), QStringLiteral("已覆盖")})});
    tableV2->setStripe(true);
    tableV2->setFixedHeight(tableV2->sizeHint().height());

    auto* treeV2 = new ElTreeV2();
    ElTreeNode moreRoot(QStringLiteral("更多组件"), QStringLiteral("more-root"));
    moreRoot.expanded = true;
    moreRoot.children = {ElTreeNode(QStringLiteral("ElCalendar"), QStringLiteral("calendar")),
                         ElTreeNode(QStringLiteral("ElWizard"), QStringLiteral("wizard"))};
    treeV2->setNodes({moreRoot});
    treeV2->setShowCheckbox(true);
    treeV2->setCheckedKeys({QStringLiteral("calendar")});
    treeV2->setFixedHeight(92);

    auto* wizard = new ElWizard();
    wizard->addStep(QStringLiteral("选择模板"), new ElText(QStringLiteral("向导步骤一：选择模板")),
                    QStringLiteral("从预设模板开始"));
    wizard->addStep(QStringLiteral("填写信息"), new ElText(QStringLiteral("向导步骤二：填写信息")),
                    QStringLiteral("配置参数与选项"));
    wizard->addStep(QStringLiteral("完成创建"), new ElText(QStringLiteral("向导步骤三：完成创建")),
                    QStringLiteral("确认并完成"));
    wizard->setCurrent(1);
    wizard->setFixedHeight(176);

    auto* rightColumn = column({card(QStringLiteral("表格 V2 / 树 V2"), column({tableV2, treeV2})),
                                card(QStringLiteral("向导 Wizard"), wizard)}, 13);
    page->body()->addWidget(row({card(QStringLiteral("日历 Calendar"), calendar), rightColumn}, 14, 1));
    return page;
}

// ── 主题 ────────────────────────────────────────────────────────────────
ElWidget* createThemesPage() {
    auto* page = new DemoPage(QStringLiteral("主题与令牌"),
                              QStringLiteral("主题是数据不是代码：写一个 ElThemeSpec 并注册即可换肤"));
    auto* gridWidget = new QWidget();
    auto* layout = new QGridLayout(gridWidget);
    layout->setContentsMargins(0, 0, 0, 0);
    layout->setHorizontalSpacing(14);
    layout->setVerticalSpacing(14);
    const QList<ElThemeSpec> themes = ElBuiltInThemes::all();
    for (int i = 0; i < themes.size(); ++i) {
        const ElThemeSpec theme = themes.at(i);
        auto* cardBody = new QWidget();
        auto* bodyLayout = new QVBoxLayout(cardBody);
        bodyLayout->setContentsMargins(0, 0, 0, 0);
        bodyLayout->setSpacing(8);
        const QString summary = theme.name() == QStringLiteral("Light") ? QStringLiteral("默认浅色主题")
            : theme.name() == QStringLiteral("Dark") ? QStringLiteral("默认深色主题")
            : theme.name() == QStringLiteral("Compact") ? QStringLiteral("紧凑密度")
            : theme.name() == QStringLiteral("Rounded") ? QStringLiteral("圆润圆角")
            : theme.name() == QStringLiteral("HighContrast") ? QStringLiteral("高对比度")
            : theme.name() == QStringLiteral("Ocean") ? QStringLiteral("海蓝主色")
            : theme.name() == QStringLiteral("Violet") ? QStringLiteral("紫罗兰主色")
            : theme.name() == QStringLiteral("Fluent") ? QStringLiteral("Windows 11 风格")
            : theme.name() == QStringLiteral("Midnight") ? QStringLiteral("子夜 · 深蓝夜色")
            : theme.name() == QStringLiteral("Material") ? QStringLiteral("Material 3 · 紫调")
            : theme.name() == QStringLiteral("Carbon") ? QStringLiteral("IBM Carbon · 锐角")
            : theme.name() == QStringLiteral("Nord") ? QStringLiteral("北欧极地 · 冷蓝")
            : theme.name() == QStringLiteral("Catppuccin") ? QStringLiteral("卡布奇诺 · 粉彩")
            : theme.description();
        bodyLayout->addWidget(new ElText(summary));
        bodyLayout->addWidget(row({new ElTag(theme.mode()), new ElTag(theme.primaryColor().toHex())}));
        auto* applyButton = new ElButton(QStringLiteral("应用此主题"));
        applyButton->setButtonType(ElButtonType::Primary);
        applyButton->setElSize(ElSize::Small);
        const QString name = theme.name();
        QObject::connect(applyButton, &ElButton::clicked, cardBody, [name]() {
            ElTheme::apply(name);
        });
        bodyLayout->addWidget(applyButton);
        layout->addWidget(card(theme.name(), cardBody), i / 4, i % 4);
    }
    page->body()->addWidget(gridWidget);

    auto* paletteRow = row({
        new ElTag(QStringLiteral("Primary")),
        [&] { auto* t = new ElTag(QStringLiteral("Success"), ElTagType::Success); return t; }(),
        [&] { auto* t = new ElTag(QStringLiteral("Warning"), ElTagType::Warning); return t; }(),
        [&] { auto* t = new ElTag(QStringLiteral("Danger"), ElTagType::Danger); return t; }(),
        [&] { auto* t = new ElTag(QStringLiteral("Info"), ElTagType::Info); return t; }(),
        new ElButton(QStringLiteral("主按钮")),
    });
    auto* sample = new ElInput(QStringLiteral("主题切换后控件自动刷新"));
    sample->setClearable(true);
    auto* sampleSwitch = new ElSwitch(true);
    page->body()->addWidget(card(QStringLiteral("调色板与控件预览"),
                                 column({paletteRow, row({sample, sampleSwitch}), new ElAlert(QStringLiteral("所有外观来自令牌"), ElAlertType::Info)})));
    return page;
}

} // namespace

namespace DemoPages {

QList<ElWidget*> createPages() {
    QList<ElWidget*> pages = {
        createOverviewPage(),
        createBasicPage(),
        createDisplayPage(),
        createFormPage(),
        createChoicePage(),
        createLayoutPage(),
        createLayoutAuxPage(),
        createDataPage(),
        createDataListPage(),
        createNavigationPage(),
        createNavigationMenuPage(),
        createFeedbackPage(),
        createFeedbackFloatPage(),
        createChartsPage(),
        createIndustrialPage(),
        createDocumentPage(),
        createMediaPage(),
        createAiChatPage(),
        createAiTracePage(),
        createAiCardsPage(),
        createAiAgentPage(),
        createThemesPage(),
        createMorePage(),
        createMoreDataPage(),
    };
    for (ElWidget* page : pages) {
        if (auto* demo = dynamic_cast<DemoPage*>(page)) demo->finish();
    }
    return pages;
}

QStringList pageNames() {
    return {
        QStringLiteral("overview"),
        QStringLiteral("basic"),
        QStringLiteral("display"),
        QStringLiteral("form"),
        QStringLiteral("choice"),
        QStringLiteral("layout"),
        QStringLiteral("layout-aux"),
        QStringLiteral("data"),
        QStringLiteral("data-list"),
        QStringLiteral("navigation"),
        QStringLiteral("navigation-menu"),
        QStringLiteral("feedback"),
        QStringLiteral("feedback-float"),
        QStringLiteral("charts"),
        QStringLiteral("industrial"),
        QStringLiteral("document"),
        QStringLiteral("media"),
        QStringLiteral("ai-chat"),
        QStringLiteral("ai-trace"),
        QStringLiteral("ai-cards"),
        QStringLiteral("ai-agent"),
        QStringLiteral("themes"),
        QStringLiteral("more"),
        QStringLiteral("more-data"),
    };
}

} // namespace DemoPages
