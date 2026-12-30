#pragma once

#include "ElEnums.h"
#include "ElWidget.h"

#include <QPointer>

class QBoxLayout;
class QGridLayout;

namespace ElPlus {

/** @brief 栅格列（24 栅格；span 占列数，offset 左偏移列数）。 */
class ElCol : public ElWidget {
    Q_OBJECT
public:
    explicit ElCol(int span = 24, int offset = 0, QWidget* parent = nullptr);
    int span() const { return m_span; }
    void setSpan(int span);
    int offset() const { return m_offset; }
    void setOffset(int offset);
    QWidget* add(QWidget* widget, int stretch = 0);
    QBoxLayout* bodyLayout() const { return m_layout; }
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;

private:
    int m_span = 24;
    int m_offset = 0;
    QBoxLayout* m_layout = nullptr;
};

/** @brief 栅格行（24 栅格，自动换行，gutter 为列间距）。 */
class ElRow : public ElWidget {
    Q_OBJECT
public:
    explicit ElRow(int gutter = 0, bool wrap = true, QWidget* parent = nullptr);
    int gutter() const { return m_gutter; }
    void setGutter(int gutter);
    bool wrap() const { return m_wrap; }
    ElCol* add(ElCol* col);
    ElCol* addWidget(QWidget* widget, int span = 24, int offset = 0);
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;

private:
    int m_gutter = 0;
    bool m_wrap = true;
    QGridLayout* m_grid = nullptr;
    int m_cursor = 0;
    int m_row = 0;
};

/** @brief 布局容器（对应 ElContainer），横向或纵向排列子元素。 */
class ElContainer : public ElWidget {
    Q_OBJECT
public:
    explicit ElContainer(ElDirection direction = ElDirection::Horizontal,
                         QWidget* parent = nullptr);
    ElDirection direction() const { return m_direction; }
    void setDirection(ElDirection direction);
    QWidget* add(QWidget* widget, int stretch = 0);
    void addStretch(int stretch = 1);
    QBoxLayout* bodyLayout() const { return m_layout; }
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;

private:
    ElDirection m_direction = ElDirection::Horizontal;
    QBoxLayout* m_layout = nullptr;
};

/** @brief 布局头部（固定高度 token ElLayoutHeaderHeight）。 */
class ElHeader : public ElWidget {
    Q_OBJECT
public:
    explicit ElHeader(QWidget* parent = nullptr);
    QWidget* add(QWidget* widget, int stretch = 0);
    QSize sizeHint() const override;
protected:
    void paintContent(QPainter* painter) override;
private:
    QBoxLayout* m_layout = nullptr;
};

/** @brief 布局底部（固定高度 token ElLayoutFooterHeight）。 */
class ElFooter : public ElWidget {
    Q_OBJECT
public:
    explicit ElFooter(QWidget* parent = nullptr);
    QWidget* add(QWidget* widget, int stretch = 0);
    QSize sizeHint() const override;
protected:
    void paintContent(QPainter* painter) override;
private:
    QBoxLayout* m_layout = nullptr;
};

/** @brief 布局侧栏（固定宽度 token ElLayoutAsideWidth）。 */
class ElAside : public ElWidget {
    Q_OBJECT
public:
    explicit ElAside(QWidget* parent = nullptr);
    QWidget* add(QWidget* widget, int stretch = 0);
    QSize sizeHint() const override;
protected:
    void paintContent(QPainter* painter) override;
private:
    QBoxLayout* m_layout = nullptr;
};

/** @brief 布局主区域（内边距 token ElLayoutMainPadding）。 */
class ElMain : public ElWidget {
    Q_OBJECT
public:
    explicit ElMain(QWidget* parent = nullptr);
    QWidget* add(QWidget* widget, int stretch = 0);
    QSize sizeHint() const override;
protected:
    void paintContent(QPainter* painter) override;
private:
    QBoxLayout* m_layout = nullptr;
};

/** @brief 分割面板（Horizontal 左右两栏 / Vertical 上下两栏，可拖拽调整比例）。 */
class ElSplitter : public ElWidget {
    Q_OBJECT
public:
    explicit ElSplitter(ElDirection split = ElDirection::Horizontal, QWidget* parent = nullptr);
    ElDirection split() const { return m_split; }
    void setSplit(ElDirection split);
    QWidget* add(QWidget* widget);
    QList<QWidget*> panels() const;
    double ratio() const { return m_ratio; }
    void setRatio(double ratio);
    QSize sizeHint() const override;

signals:
    /** @brief 拖拽调整比例后触发。 */
    void resized(double ratio);

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;
    void mousePressEvent(QMouseEvent* event) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;

private:
    QRectF dividerRect() const;
    void layoutPanels();
    ElDirection m_split = ElDirection::Horizontal;
    QList<QPointer<QWidget>> m_panels;
    double m_ratio = 0.5;
    bool m_dragging = false;
};

/**
 * @brief 固钉容器（对应 ElAffix）：包裹内容控件并暴露偏移属性。
 *
 * 限制：QtCpp 版不会自动监听滚动容器，需由宿主根据滚动位置调用 `setFixed()`；
 * 固定状态变化会触发 `change(bool)` 信号。
 */
class ElAffix : public ElWidget {
    Q_OBJECT
public:
    explicit ElAffix(QWidget* parent = nullptr);
    void setContent(QWidget* content);
    QWidget* content() const { return m_content; }
    double offsetTop() const { return m_offsetTop; }
    void setOffsetTop(double offset) { m_offsetTop = offset; }
    bool isFixed() const { return m_fixed; }
    void setFixed(bool fixed);
    QSize sizeHint() const override;

signals:
    /** @brief 固定状态变化。 */
    void change(bool fixed);

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;

private:
    QPointer<QWidget> m_content;
    double m_offsetTop = 0;
    bool m_fixed = false;
};

/**
 * @brief 回到顶部按钮（对应 ElBacktop）。
 *
 * 限制：QtCpp 版不绑定滚动容器，`visibilityHeight` 仅保存属性，显隐由宿主控制；
 * 点击时发出 `clicked()`。
 */
class ElBacktop : public ElWidget {
    Q_OBJECT
public:
    explicit ElBacktop(QWidget* parent = nullptr);
    double visibilityHeight() const { return m_visibilityHeight; }
    void setVisibilityHeight(double height) { m_visibilityHeight = height; }
    QSize sizeHint() const override;

signals:
    /** @brief 点击回到顶部。 */
    void clicked();

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;

private:
    double m_visibilityHeight = 200;
};

/** @brief 自定义滚动条（对应 ElScrollbar），支持拖动滑块。 */
class ElScrollbar : public ElWidget {
    Q_OBJECT
public:
    explicit ElScrollbar(Qt::Orientation orientation = Qt::Vertical, QWidget* parent = nullptr);
    Qt::Orientation orientation() const { return m_orientation; }
    void setOrientation(Qt::Orientation orientation);
    int value() const { return m_value; }
    void setValue(int value);
    int maximum() const { return m_maximum; }
    void setMaximum(int maximum);
    int pageStep() const { return m_pageStep; }
    void setPageStep(int step);
    QSize sizeHint() const override;

signals:
    /** @brief 滚动值变化。 */
    void valueChanged(int value);

protected:
    void paintContent(QPainter* painter) override;
    void mousePressEvent(QMouseEvent* event) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;

private:
    QRectF thumbRect() const;
    Qt::Orientation m_orientation = Qt::Vertical;
    int m_value = 0;
    int m_maximum = 100;
    int m_pageStep = 40;
    bool m_dragging = false;
    double m_dragOffset = 0;
};

/** @brief 工具栏（对应 ElToolBar）。 */
class ElToolBar : public ElWidget {
    Q_OBJECT
public:
    explicit ElToolBar(QWidget* parent = nullptr);
    QWidget* add(QWidget* widget, int stretch = 0);
    void addSeparator();
    void addStretch(int stretch = 1);
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;

private:
    QBoxLayout* m_layout = nullptr;
};

/** @brief 状态栏（对应 ElStatusBar）。 */
class ElStatusBar : public ElWidget {
    Q_OBJECT
public:
    explicit ElStatusBar(QWidget* parent = nullptr);
    QWidget* add(QWidget* widget, int stretch = 0);
    void addSeparator();
    void addStretch(int stretch = 1);
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;

private:
    QBoxLayout* m_layout = nullptr;
};

/** @brief 侧边面板（对应 ElSidePanel）：可挂靠到宿主右侧并带标题 / 关闭按钮。 */
class ElSidePanel : public ElWidget {
    Q_OBJECT
public:
    explicit ElSidePanel(const QString& title = QString(), QWidget* parent = nullptr);
    QString title() const { return m_title; }
    void setTitle(const QString& title);
    QWidget* add(QWidget* widget, int stretch = 0);
    void open(QWidget* host);
    void closePanel();
    bool isOpen() const { return m_open; }
    QSize sizeHint() const override;

signals:
    /** @brief 面板关闭。 */
    void closed();

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;

private:
    QRectF closeRect() const;
    QString m_title;
    QBoxLayout* m_bodyLayout = nullptr;
    bool m_open = false;
};

} // namespace ElPlus
