#pragma once

#include "ElEnums.h"
#include "ElWidget.h"

#include <QList>
#include <QPixmap>
#include <QStringList>
#include <functional>

class QTimer;
class QWheelEvent;

namespace ElPlus {

/** @brief 表格列定义（对应 ElTableColumn）。 */
class ElTableColumn {
public:
    ElTableColumn() = default;
    explicit ElTableColumn(const QString& label, const QString& prop = QString(),
                           double width = -1, bool sortable = false,
                           Qt::Alignment align = Qt::AlignLeft)
        : label(label), prop(prop), width(width), align(align), sortable(sortable) {}
    QString label;
    QString prop;
    double width = -1;
    double minWidth = 80;
    Qt::Alignment align = Qt::AlignLeft;
    bool sortable = false;
};

/** @brief 表格行数据（对应 ElTableRow）。 */
class ElTableRow {
public:
    ElTableRow() = default;
    explicit ElTableRow(const QStringList& cells) : cells(cells) {}
    QStringList cells;
    QString cell(int index) const { return index >= 0 && index < cells.size() ? cells.at(index) : QString(); }
};

/** @brief 数据表格（对应 ElTable / el-table）。 */
class ElTable : public ElWidget {
    Q_OBJECT
public:
    explicit ElTable(const QList<ElTableColumn>& columns = {},
                     const QList<ElTableRow>& rows = {}, QWidget* parent = nullptr);
    void setColumns(const QList<ElTableColumn>& columns);
    QList<ElTableColumn> columns() const { return m_columns; }
    void setRows(const QList<ElTableRow>& rows);
    void setData(const QList<QStringList>& rows);
    QList<ElTableRow> rows() const { return m_rows; }
    void setBorder(bool border) { m_border = border; update(); }
    bool border() const { return m_border; }
    void setStripe(bool stripe) { m_stripe = stripe; update(); }
    bool stripe() const { return m_stripe; }
    void setShowHeader(bool show) { m_showHeader = show; updateGeometry(); update(); }
    bool showHeader() const { return m_showHeader; }
    int currentRow() const { return m_currentRow; }
    void setCurrentRow(int row);
    /** @brief 当前垂直滚动偏移（像素），默认 0。 */
    double scrollOffset() const { return m_scroll; }
    /** @brief 设置垂直滚动偏移，自动收敛到 [0, maxScroll()] 并重绘。 */
    void setScrollOffset(double offset);
    QSize sizeHint() const override;

signals:
    /** @brief 点击数据行。 */
    void rowClicked(int rowIndex);
    /** @brief 点击表头排序（order: ascending / descending）。 */
    void sortChanged(const QString& prop, const QString& order);
    /** @brief 当前行变化。 */
    void currentRowChanged(int rowIndex);

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void wheelEvent(QWheelEvent* event) override;

private:
    QList<double> columnWidths() const;
    double rowHeight() const;
    double headerHeight() const;
    double cellPadding() const;
    double maxScroll() const;

    QList<ElTableColumn> m_columns;
    QList<ElTableRow> m_rows;
    bool m_border = false;
    bool m_stripe = false;
    bool m_showHeader = true;
    int m_currentRow = -1;
    int m_hoverRow = -1;
    double m_scroll = 0;
    QString m_sortProp;
    QString m_sortOrder;
};

/** @brief 表格 V2（对应 ElTableV2，与 ElTable 同 API）。 */
class ElTableV2 : public ElTable {
    Q_OBJECT
public:
    using ElTable::ElTable;
};

/** @brief 描述列表项（对应 ElDescriptionsItem）。 */
class ElDescriptionsItem {
public:
    ElDescriptionsItem() = default;
    explicit ElDescriptionsItem(const QString& label, const QString& value = QString(), int span = 1)
        : label(label), value(value), span(span) {}
    QString label;
    QString value;
    int span = 1;
};

/** @brief 描述列表（对应 ElDescriptions）。 */
class ElDescriptions : public ElWidget {
    Q_OBJECT
public:
    explicit ElDescriptions(int columns = 3, QWidget* parent = nullptr);
    void addItem(const ElDescriptionsItem& item);
    void addItem(const QString& label, const QString& value, int span = 1);
    void setItems(const QList<ElDescriptionsItem>& items);
    QList<ElDescriptionsItem> items() const { return m_items; }
    int columns() const { return m_columns; }
    void setColumns(int columns);
    void setBorder(bool border) { m_border = border; update(); }
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;

private:
    QList<ElDescriptionsItem> m_items;
    int m_columns = 3;
    bool m_border = true;
};

/** @brief 时间线条目（对应 ElTimelineItem）。 */
class ElTimelineItem {
public:
    ElTimelineItem() = default;
    explicit ElTimelineItem(const QString& content, const QString& timestamp = QString(),
                            bool success = false)
        : content(content), timestamp(timestamp), success(success) {}
    QString content;
    QString timestamp;
    bool success = false;
};

/** @brief 时间线（对应 ElTimeline）。 */
class ElTimeline : public ElWidget {
    Q_OBJECT
public:
    explicit ElTimeline(QWidget* parent = nullptr);
    void addItem(const ElTimelineItem& item);
    void addItem(const QString& content, const QString& timestamp = QString());
    void setItems(const QList<ElTimelineItem>& items);
    QList<ElTimelineItem> items() const { return m_items; }
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;

private:
    QList<ElTimelineItem> m_items;
};

/** @brief 图片（对应 ElImage）：支持本地路径加载、圆角裁切与占位图。 */
class ElImage : public ElWidget {
    Q_OBJECT
public:
    explicit ElImage(const QString& src = QString(), QWidget* parent = nullptr);
    QString src() const { return m_src; }
    void setSrc(const QString& path);
    QString alt() const { return m_alt; }
    void setAlt(const QString& alt);
    ElImageFit fit() const { return m_fit; }
    void setFit(ElImageFit fit);
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;

private:
    QString m_src;
    QString m_alt;
    ElImageFit m_fit = ElImageFit::Cover;
    QPixmap m_pixmap;
};

/** @brief 轮播条目（对应 ElCarouselItem）。 */
class ElCarouselItem {
public:
    ElCarouselItem() = default;
    explicit ElCarouselItem(const QString& text) : text(text) {}
    explicit ElCarouselItem(QWidget* widget) : widget(widget) {}
    QString text;
    QWidget* widget = nullptr;
};

/** @brief 走马灯 / 轮播（对应 ElCarousel）。 */
class ElCarousel : public ElWidget {
    Q_OBJECT
public:
    explicit ElCarousel(QWidget* parent = nullptr);
    int addItem(const QString& text);
    int addItem(QWidget* widget);
    void addItem(const ElCarouselItem& item);
    int count() const { return m_items.size(); }
    int currentIndex() const { return m_index; }
    void setCurrentIndex(int index);
    bool autoplay() const { return m_autoplay; }
    void setAutoplay(bool autoplay);
    void setInterval(int ms);
    QSize sizeHint() const override;

signals:
    /** @brief 当前轮播项变化。 */
    void indexChanged(int index);

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void resizeEvent(QResizeEvent* event) override;

private:
    void updateTimer();
    void syncWidgets();
    QRectF prevRect() const;
    QRectF nextRect() const;
    QList<QRectF> indicatorRects() const;

    QList<ElCarouselItem> m_items;
    int m_index = 0;
    bool m_autoplay = true;
    int m_interval = 3000;
    int m_hoverArrow = -1;
    int m_hoverIndicator = -1;
    QTimer* m_timer = nullptr;
};

/** @brief 树节点（对应 ElTreeNode）。 */
class ElTreeNode {
public:
    ElTreeNode() = default;
    explicit ElTreeNode(const QString& label, const QString& key = QString(),
                        const QList<ElTreeNode>& children = {})
        : label(label), key(key.isEmpty() ? label : key), children(children) {}
    QString label;
    QString key;
    QList<ElTreeNode> children;
    bool disabled = false;
    bool expanded = false;
    bool checked = false;
};

/** @brief 树形控件（对应 ElTree）。 */
class ElTree : public ElWidget {
    Q_OBJECT
public:
    explicit ElTree(const QList<ElTreeNode>& nodes = {}, QWidget* parent = nullptr);
    void setNodes(const QList<ElTreeNode>& nodes);
    QList<ElTreeNode> nodes() const { return m_nodes; }
    void addNode(const ElTreeNode& node);
    void setShowCheckbox(bool show) { m_showCheckbox = show; update(); }
    bool showCheckbox() const { return m_showCheckbox; }
    QStringList checkedKeys() const;
    void setCheckedKeys(const QStringList& keys);
    /** @brief 当前垂直滚动偏移（像素），默认 0。 */
    double scrollOffset() const { return m_scroll; }
    /** @brief 设置垂直滚动偏移，自动收敛到 [0, maxScroll()] 并重绘。 */
    void setScrollOffset(double offset);
    QSize sizeHint() const override;

signals:
    /** @brief 点击节点。 */
    void nodeClicked(const QString& key);
    /** @brief 勾选变化。 */
    void checkedChanged(const QStringList& keys);

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void wheelEvent(QWheelEvent* event) override;

private:
    struct FlatRow { ElTreeNode* node = nullptr; int depth = 0; bool hasChildren = false; };
    void flatten(QList<ElTreeNode>& nodes, int depth, QList<FlatRow>* out);
    void collectChecked(const QList<ElTreeNode>& nodes, QStringList* keys) const;
    double maxScroll() const;
    QList<ElTreeNode> m_nodes;
    bool m_showCheckbox = false;
    double m_scroll = 0;
};

/** @brief 树 V2（对应 ElTreeV2，与 ElTree 同 API）。 */
class ElTreeV2 : public ElTree {
    Q_OBJECT
public:
    using ElTree::ElTree;
};

/** @brief 列表框（对应 ElListBox）：单选 / 多选与键盘交互。 */
class ElListBox : public ElWidget {
    Q_OBJECT
public:
    explicit ElListBox(const QStringList& items = QStringList(), QWidget* parent = nullptr);
    void setItems(const QStringList& items);
    QStringList items() const { return m_items; }
    bool multiple() const { return m_multiple; }
    void setMultiple(bool multiple);
    QStringList value() const;
    void setValue(const QStringList& values);
    int currentIndex() const { return m_currentIndex; }
    void setCurrentIndex(int index);
    QSize sizeHint() const override;

signals:
    /** @brief 选中值集合变化。 */
    void selectionChanged(const QStringList& values);
    /** @brief 点击条目。 */
    void itemClicked(int index);

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void keyPressEvent(QKeyEvent* event) override;

private:
    double rowHeight() const;
    QList<QString> m_values;
    QStringList m_items;
    bool m_multiple = false;
    QList<int> m_selected;
    int m_currentIndex = -1;
    int m_hoverIndex = -1;
};

} // namespace ElPlus
