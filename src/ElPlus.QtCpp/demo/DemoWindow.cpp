#include "DemoWindow.h"
#include "DemoPages.h"

#include <QHBoxLayout>
#include <QPainter>
#include <QScrollArea>
#include <QStackedWidget>
#include <QVBoxLayout>

using namespace ElPlus;

namespace {

/** @brief 左侧导航栏：标题 + 菜单 + 主题切换。 */
class DemoSideBar : public ElWidget {
public:
    explicit DemoSideBar(QWidget* parent = nullptr) : ElWidget(parent) {
        setFixedWidth(224);
        setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Expanding);
        auto* layout = new QVBoxLayout(this);
        layout->setContentsMargins(18, 20, 18, 18);
        layout->setSpacing(12);

        auto* title = new ElTitle(QStringLiteral("ElPlus Qt"), 3);
        layout->addWidget(title);
        auto* subtitle = new ElText(QStringLiteral("C++ 组件库 · 121 控件 · 24 页"));
        subtitle->setTextType(ElTextType::Primary);
        subtitle->setBold(true);
        layout->addWidget(subtitle);

        m_menu = new ElMenu();
        m_menu->setMode(QStringLiteral("vertical"));
        const QStringList names = DemoPages::pageNames();
        const QStringList labels = {
            QStringLiteral("总览"), QStringLiteral("基础组件"), QStringLiteral("展示组件"),
            QStringLiteral("表单输入"), QStringLiteral("选择校验"), QStringLiteral("布局容器"),
            QStringLiteral("布局辅助"), QStringLiteral("数据展示"), QStringLiteral("树与列表"),
            QStringLiteral("导航组件"), QStringLiteral("菜单与通知"), QStringLiteral("反馈与浮层"),
            QStringLiteral("浮层与引导"), QStringLiteral("图表"), QStringLiteral("工业组件"),
            QStringLiteral("文档编辑"), QStringLiteral("终端与媒体"), QStringLiteral("AI · 对话"),
            QStringLiteral("AI · 推理与工具"), QStringLiteral("AI · 卡片"), QStringLiteral("AI · 协作"),
            QStringLiteral("主题与令牌"), QStringLiteral("更多组件"), QStringLiteral("更多数据组件")};
        for (int i = 0; i < names.size() && i < labels.size(); ++i) {
            m_menu->addItem(QString::number(i), labels.at(i));
        }
        m_menu->setActiveIndex(QStringLiteral("0"));
        auto* scroll = new QScrollArea();
        scroll->setWidgetResizable(true);
        scroll->setFrameShape(QFrame::NoFrame);
        scroll->setHorizontalScrollBarPolicy(Qt::ScrollBarAlwaysOff);
        scroll->setWidget(m_menu);
        layout->addWidget(scroll, 1);

        auto* themeRow = new QWidget();
        auto* themeLayout = new QHBoxLayout(themeRow);
        themeLayout->setContentsMargins(0, 0, 0, 0);
        themeLayout->setSpacing(8);
        auto* lightButton = new ElButton(QStringLiteral("浅色"));
        auto* darkButton = new ElButton(QStringLiteral("深色"));
        lightButton->setElSize(ElSize::Small);
        darkButton->setElSize(ElSize::Small);
        themeLayout->addWidget(lightButton);
        themeLayout->addWidget(darkButton);
        layout->addWidget(themeRow);

        auto* version = new ElText(QStringLiteral("Qt 6.8 · MinGW 13 · C++17"));
        layout->addWidget(version);

        connect(lightButton, &ElButton::clicked, this, []() { ElTheme::apply(QStringLiteral("Light")); });
        connect(darkButton, &ElButton::clicked, this, []() { ElTheme::apply(QStringLiteral("Dark")); });
    }

    ElMenu* menu() const { return m_menu; }

protected:
    void paintContent(QPainter* painter) override {
        painter->fillRect(rect(), color(QStringLiteral("BgBase")).toQColor());
        const ElColor line = color(QStringLiteral("BorderLighter"));
        painter->fillRect(QRectF(width() - 1, 0, 1, height()), line.toQColor());
    }

private:
    ElMenu* m_menu = nullptr;
};

} // namespace

DemoWindow::DemoWindow(QWidget* parent) : ElWidget(parent) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Expanding);
    auto* layout = new QHBoxLayout(this);
    layout->setContentsMargins(0, 0, 0, 0);
    layout->setSpacing(0);

    auto* sidebar = new DemoSideBar(this);
    m_menu = sidebar->menu();
    layout->addWidget(sidebar);

    m_stack = new QStackedWidget(this);
    m_stack->setFrameShape(QFrame::NoFrame);
    m_stack->setAutoFillBackground(false);
    m_pages = DemoPages::createPages();
    for (ElWidget* page : m_pages) {
        m_stack->addWidget(page);
    }
    layout->addWidget(m_stack, 1);

    connect(m_menu, &ElMenu::select, this, [this](const QString& index) {
        bool ok = false;
        const int page = index.toInt(&ok);
        if (ok) setCurrentPage(page);
    });
    setCurrentPage(0);
}

void DemoWindow::setCurrentPage(int index) {
    if (m_pages.isEmpty()) return;
    const int page = qBound(0, index, m_pages.size() - 1);
    m_stack->setCurrentIndex(page);
    if (m_menu != nullptr) {
        const QSignalBlocker blocker(m_menu);
        m_menu->setActiveIndex(QString::number(page));
    }
    update();
}

int DemoWindow::currentPage() const {
    return m_stack != nullptr ? m_stack->currentIndex() : 0;
}

int DemoWindow::pageCount() const {
    return m_pages.size();
}

ElWidget* DemoWindow::pageAt(int index) const {
    return (index >= 0 && index < m_pages.size()) ? m_pages.at(index) : nullptr;
}

void DemoWindow::paintContent(QPainter* painter) {
    painter->fillRect(rect(), color(QStringLiteral("BgPage")).toQColor());
}
