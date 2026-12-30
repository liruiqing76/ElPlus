#pragma once

#include "ElEnums.h"
#include "ElWidget.h"

#include <QPointer>
#include <QSet>
#include <QStringList>

class QVariantAnimation;

namespace ElPlus {

class ElOverlay;
class ElSubMenu;

// ═══════════════════════════════════════════════════════════════════════════
// Tabs
// ═══════════════════════════════════════════════════════════════════════════

/** @brief 标签页条目（对应 ElTabPane）。 */
class ElTabPane {
public:
    ElTabPane() = default;
    explicit ElTabPane(const QString& label, const QString& name = QString(),
                       QWidget* content = nullptr, bool disabled = false)
        : label(label), name(name), content(content), disabled(disabled) {}
    QString label;
    QString name;
    QPointer<QWidget> content;
    bool disabled = false;
};

/** @brief 标签页（对应 ElTabs / el-tabs）。 */
class ElTabs : public ElWidget {
    Q_OBJECT
public:
    explicit ElTabs(QWidget* parent = nullptr);

    ElTabPane* addTab(const QString& label, const QString& name = QString(),
                      QWidget* content = nullptr, bool disabled = false);
    void addPane(const ElTabPane& pane);
    bool removeTab(int index);
    const QList<ElTabPane>& panes() const { return m_panes; }

    QString tabsType() const { return m_type; }
    void setTabsType(const QString& type);
    bool stretch() const { return m_stretch; }
    void setStretch(bool stretch);
    bool closable() const { return m_closable; }
    void setClosable(bool closable);
    bool editable() const { return m_editable; }
    void setEditable(bool editable);

    int activeIndex() const { return m_activeIndex; }
    void setActiveIndex(int index);
    QString activeName() const;
    void setActiveName(const QString& name);

    QSize sizeHint() const override;

signals:
    /** @brief 点击某个标签头。 */
    void tabClicked(int index);
    /** @brief 激活标签变化（索引）。 */
    void activeIndexChanged(int index);
    /** @brief 激活标签变化（名称）。 */
    void activeNameChanged(const QString& name);
    /** @brief 关闭标签。 */
    void tabRemoved(const QString& name);

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void keyPressEvent(QKeyEvent* event) override;
    void resizeEvent(QResizeEvent* event) override;

private:
    QString generatedName();
    void syncContent();
    double headerHeight() const;
    double contentInset() const;
    QList<double> tabWidths() const;
    QRectF contentRect() const;
    QRectF closeRect(int index) const;
    QRectF addButtonRect() const;
    int tabAt(const QPointF& pos) const;
    int closeAt(const QPointF& pos) const;
    void activate(int index);

    QList<ElTabPane> m_panes;
    QString m_type = QStringLiteral("default");
    bool m_stretch = false;
    bool m_closable = false;
    bool m_editable = false;
    int m_activeIndex = -1;
    int m_hoverIndex = -1;
    int m_hoverClose = -1;
    int m_newCounter = 0;
};

// ═══════════════════════════════════════════════════════════════════════════
// Breadcrumb
// ═══════════════════════════════════════════════════════════════════════════

/** @brief 面包屑条目（对应 ElBreadcrumbItem）。 */
class ElBreadcrumbItem {
public:
    ElBreadcrumbItem() = default;
    explicit ElBreadcrumbItem(const QString& text, const QString& to = QString())
        : text(text), to(to) {}
    QString text;
    QString to;
};

/** @brief 面包屑（对应 ElBreadcrumb）。 */
class ElBreadcrumb : public ElWidget {
    Q_OBJECT
public:
    explicit ElBreadcrumb(const QString& separator = QStringLiteral("/"), QWidget* parent = nullptr);
    ElBreadcrumbItem* addItem(const QString& text, const QString& to = QString());
    void add(const ElBreadcrumbItem& item);
    const QList<ElBreadcrumbItem>& items() const { return m_items; }
    QString separator() const { return m_separator; }
    void setSeparator(const QString& separator);
    QString separatorIcon() const { return m_separatorIcon; }
    void setSeparatorIcon(const QString& icon);
    Qt::Alignment alignment() const { return m_align; }
    void setAlignment(Qt::Alignment align) { m_align = align; update(); }
    QSize sizeHint() const override;

signals:
    /** @brief 点击可跳转条目。 */
    void itemClicked(const QString& to, int index);

protected:
    void paintContent(QPainter* painter) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;

private:
    QList<QRectF> layoutItems() const;
    QList<double> itemWidths() const;

    QList<ElBreadcrumbItem> m_items;
    QString m_separator = QStringLiteral("/");
    QString m_separatorIcon;
    Qt::Alignment m_align = Qt::AlignLeft;
    int m_hoverIndex = -1;
};

// ═══════════════════════════════════════════════════════════════════════════
// Steps
// ═══════════════════════════════════════════════════════════════════════════

/** @brief 步骤条目（对应 ElStep）。 */
class ElStep {
public:
    ElStep() = default;
    explicit ElStep(const QString& title, const QString& description = QString(),
                    const QString& icon = QString(), const QString& status = QString())
        : title(title), description(description), icon(icon), status(status) {}
    QString title;
    QString description;
    QString icon;
    QString status;
};

/** @brief 步骤条（对应 ElSteps）。 */
class ElSteps : public ElWidget {
    Q_OBJECT
public:
    explicit ElSteps(QWidget* parent = nullptr);
    ElStep* addStep(const QString& title, const QString& description = QString(),
                    const QString& icon = QString(), const QString& status = QString());
    void add(const ElStep& step);
    const QList<ElStep>& steps() const { return m_steps; }
    int active() const { return m_active; }
    void setActive(int active);
    ElDirection direction() const { return m_direction; }
    void setDirection(ElDirection direction);
    QString processStatus() const { return m_processStatus; }
    void setProcessStatus(const QString& status);
    QString finishStatus() const { return m_finishStatus; }
    void setFinishStatus(const QString& status);
    bool alignCenter() const { return m_alignCenter; }
    void setAlignCenter(bool alignCenter);
    bool simple() const { return m_simple; }
    void setSimple(bool simple);
    QSize sizeHint() const override;

signals:
    /** @brief 激活步骤变化。 */
    void activeChanged(int active);

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;

private:
    QString resolvedStatus(int index) const;
    void statusColors(const QString& status, ElColor* accent, ElColor* fill, ElColor* text) const;

    QList<ElStep> m_steps;
    int m_active = 0;
    ElDirection m_direction = ElDirection::Horizontal;
    QString m_processStatus = QStringLiteral("process");
    QString m_finishStatus = QStringLiteral("finish");
    bool m_alignCenter = false;
    bool m_simple = false;
};

// ═══════════════════════════════════════════════════════════════════════════
// Menu
// ═══════════════════════════════════════════════════════════════════════════

/** @brief 菜单项（对应 ElMenuItem）。 */
class ElMenuItem {
public:
    ElMenuItem() = default;
    ElMenuItem(const QString& index, const QString& title, const QString& icon = QString(),
               bool disabled = false)
        : index(index), title(title), icon(icon), disabled(disabled) {}
    virtual ~ElMenuItem() = default;
    QString index;
    QString title;
    QString icon;
    bool disabled = false;
    bool isSubMenu() const;
};

class ElSubMenu;

/** @brief 子菜单（对应 ElSubMenu）。 */
class ElSubMenu : public ElMenuItem {
public:
    ElSubMenu() = default;
    ElSubMenu(const QString& index, const QString& title, const QString& icon = QString(),
              bool disabled = false)
        : ElMenuItem(index, title, icon, disabled) {}
    ~ElSubMenu() override;
    ElMenuItem* addItem(const QString& index, const QString& title, const QString& icon = QString(),
                        bool disabled = false);
    ElSubMenu* addSubmenu(const QString& index, const QString& title, const QString& icon = QString(),
                          bool disabled = false);
    QList<ElMenuItem*> children() const { return m_children; }

private:
    QList<ElMenuItem*> m_children;
};

/** @brief 导航菜单（对应 ElMenu）。 */
class ElMenu : public ElWidget {
    Q_OBJECT
public:
    explicit ElMenu(QWidget* parent = nullptr);
    ~ElMenu() override;
    ElMenuItem* addItem(const QString& index, const QString& title, const QString& icon = QString(),
                        bool disabled = false);
    ElSubMenu* addSubmenu(const QString& index, const QString& title, const QString& icon = QString(),
                          bool disabled = false);
    QList<ElMenuItem*> items() const { return m_roots; }

    QString mode() const { return m_mode; }
    void setMode(const QString& mode);
    bool collapse() const { return m_collapse; }
    void setCollapse(bool collapse);
    QString activeIndex() const { return m_activeIndex; }
    void setActiveIndex(const QString& index);
    QSize sizeHint() const override;

signals:
    /** @brief 选中叶子菜单项。 */
    void select(const QString& index);
    /** @brief 展开子菜单。 */
    void open(const QString& index);
    /** @brief 收起子菜单。 */
    void close(const QString& index);

protected:
    void paintContent(QPainter* painter) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;

private:
    struct RowInfo {
        ElMenuItem* item = nullptr;
        int depth = 0;
        QRectF rect;
        bool expanded = false;
    };
    QList<RowInfo> layoutRows() const;
    double rowHeight() const;
    double indentWidth() const;
    void toggleSubmenu(ElSubMenu* submenu, const QRectF& rowRect);
    void selectItem(ElMenuItem* item);
    bool isHorizontalPopupMode() const;

    QList<ElMenuItem*> m_roots;
    QString m_mode = QStringLiteral("vertical");
    bool m_collapse = false;
    QString m_activeIndex;
    QString m_openPopupIndex;
    QSet<QString> m_openedMenus;
    QPointer<QWidget> m_popup;
    int m_hoverRow = -1;
};

// ═══════════════════════════════════════════════════════════════════════════
// Collapse
// ═══════════════════════════════════════════════════════════════════════════

/** @brief 折叠面板条目（对应 ElCollapseItem）。 */
class ElCollapseItem {
public:
    ElCollapseItem() = default;
    ElCollapseItem(const QString& title, const QString& name = QString(),
                   const QString& contentText = QString(), QWidget* contentWidget = nullptr)
        : title(title), name(name), contentText(contentText), contentWidget(contentWidget) {}
    QString title;
    QString name;
    QString contentText;
    QPointer<QWidget> contentWidget;
    bool expanded = false;
};

/** @brief 折叠面板（对应 ElCollapse）。 */
class ElCollapse : public ElWidget {
    Q_OBJECT
public:
    explicit ElCollapse(QWidget* parent = nullptr);
    ElCollapseItem* addItem(const QString& title, const QString& name = QString(),
                            const QString& contentText = QString(), QWidget* contentWidget = nullptr);
    bool removeItem(const QString& name);
    QList<ElCollapseItem>& items() { return m_items; }
    const QList<ElCollapseItem>& items() const { return m_items; }
    bool accordion() const { return m_accordion; }
    void setAccordion(bool accordion);
    QStringList activeNames() const;
    void setActiveNames(const QStringList& names);
    QSize sizeHint() const override;

signals:
    /** @brief 展开项集合变化。 */
    void change(const QStringList& names);

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void mouseMoveEvent(QMouseEvent* event) override;

private:
    struct ItemLayout {
        QRectF header;
        QRectF content;
    };
    double headerHeight() const;
    double contentHeight(const ElCollapseItem& item, double width) const;
    QString generatedName();
    void relayout(bool emitChange);
    QList<ItemLayout> itemLayouts() const;
    int headerAt(const QPointF& pos) const;
    void toggle(int index);

    QList<ElCollapseItem> m_items;
    bool m_accordion = false;
    int m_hoverIndex = -1;
    int m_counter = 0;
};

// ═══════════════════════════════════════════════════════════════════════════
// Pagination
// ═══════════════════════════════════════════════════════════════════════════

/** @brief 分页（对应 ElPagination）。 */
class ElPagination : public ElWidget {
    Q_OBJECT
public:
    explicit ElPagination(int total = 0, int pageSize = 10, QWidget* parent = nullptr);
    int total() const { return m_total; }
    void setTotal(int total);
    int pageSize() const { return m_pageSize; }
    void setPageSize(int size);
    QList<int> pageSizes() const { return m_pageSizes; }
    void setPageSizes(const QList<int>& sizes) { m_pageSizes = sizes; update(); }
    int currentPage() const { return m_currentPage; }
    void setCurrentPage(int page);
    int pageCount() const;
    bool background() const { return m_background; }
    void setBackground(bool background);
    QSize sizeHint() const override;

signals:
    /** @brief 当前页变化。 */
    void currentChange(int page);
    /** @brief 每页条数变化。 */
    void sizeChange(int size);

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void mouseMoveEvent(QMouseEvent* event) override;

private:
    struct PagerItem { int page = -1; bool more = false; QRectF rect; };
    QList<PagerItem> pagerItems() const;
    QRectF prevRect() const;
    QRectF nextRect() const;
    double buttonHeight() const;
    int pagerButtonCount() const;
    int pagerAt(const QPointF& pos) const;
    bool prevHit(const QPointF& pos) const;
    bool nextHit(const QPointF& pos) const;

    int m_total = 0;
    int m_pageSize = 10;
    int m_currentPage = 1;
    QList<int> m_pageSizes = {10, 20, 30, 40, 50, 100};
    bool m_background = false;
    int m_hoverIndex = -1;
};

// ═══════════════════════════════════════════════════════════════════════════
// Anchor
// ═══════════════════════════════════════════════════════════════════════════

/** @brief 锚点链接（对应 ElAnchorLink）。 */
class ElAnchorLink {
public:
    ElAnchorLink() = default;
    explicit ElAnchorLink(const QString& title, const QString& href)
        : title(title), href(href) {}
    QString title;
    QString href;
};

/** @brief 锚点目录（对应 ElAnchor）。 */
class ElAnchor : public ElWidget {
    Q_OBJECT
public:
    explicit ElAnchor(QWidget* parent = nullptr);
    ElAnchorLink* addLink(const QString& title, const QString& href);
    const QList<ElAnchorLink>& links() const { return m_links; }
    QString activeHref() const { return m_activeHref; }
    void setActiveHref(const QString& href);
    QSize sizeHint() const override;

signals:
    /** @brief 点击锚点链接。 */
    void linkClick(const QString& href);
    /** @brief 当前激活锚点变化。 */
    void activeChanged(const QString& href);

protected:
    void paintContent(QPainter* painter) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;

private:
    QRectF linkRect(int index) const;
    int linkAt(const QPointF& pos) const;

    QList<ElAnchorLink> m_links;
    QString m_activeHref;
    int m_hoverIndex = -1;
};

// ═══════════════════════════════════════════════════════════════════════════
// NotificationCenter
// ═══════════════════════════════════════════════════════════════════════════

/** @brief 通知中心条目（对应 ElNotificationItem）。 */
class ElNotificationItem {
public:
    ElNotificationItem() = default;
    ElNotificationItem(const QString& title, const QString& message = QString(),
                       const QString& time = QString(), bool read = false)
        : title(title), message(message), time(time), read(read) {}
    QString title;
    QString message;
    QString time;
    bool read = false;
};

/** @brief 通知中心（对应 ElNotificationCenter）。 */
class ElNotificationCenter : public ElWidget {
    Q_OBJECT
public:
    explicit ElNotificationCenter(QWidget* parent = nullptr);
    void addNotification(const ElNotificationItem& item);
    void setItems(const QList<ElNotificationItem>& items);
    QList<ElNotificationItem> items() const { return m_items; }
    void clear();
    void markAllRead();
    int unreadCount() const;
    QSize sizeHint() const override;

signals:
    /** @brief 点击通知条目。 */
    void itemClicked(int index);
    /** @brief 清空。 */
    void cleared();

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void mouseMoveEvent(QMouseEvent* event) override;

private:
    double itemHeight() const;
    int itemAt(const QPointF& pos) const;

    QList<ElNotificationItem> m_items;
    QString m_title;
    int m_hoverIndex = -1;
};

} // namespace ElPlus
