#pragma once

#include <ElPlus/ElPlus.h>

class QStackedWidget;

/** @brief Demo 主窗口：左侧导航 + 右侧页面栈。 */
class DemoWindow : public ElPlus::ElWidget {
public:
    explicit DemoWindow(QWidget* parent = nullptr);

    void setCurrentPage(int index);
    int currentPage() const;
    int pageCount() const;
    ElPlus::ElWidget* pageAt(int index) const;

protected:
    void paintContent(QPainter* painter) override;

private:
    QStackedWidget* m_stack = nullptr;
    ElPlus::ElMenu* m_menu = nullptr;
    QList<ElPlus::ElWidget*> m_pages;
};
