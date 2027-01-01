#pragma once

#include "DiaryExtras.h"
#include "DiaryModel.h"
#include "DiarySkin.h"

#include <ElPlus/ElBasic.h>
#include <ElPlus/ElDocument.h>
#include <ElPlus/ElInputs.h>
#include <ElPlus/ElOverlay.h>
#include <ElPlus/ElWidget.h>

#include <QDateTime>
#include <QList>
#include <QPair>
#include <QPoint>
#include <QRectF>
#include <QSet>
#include <QString>

class QPainter;
class QSyntaxHighlighter;

namespace DiaryUi {

class DiaryMarkdownEditor;
class DiaryOutlineWidget;
class DiaryPageView;

inline ElPlus::ElColor elColor(const QColor& c) {
    return ElPlus::ElColor(c.alpha(), c.red(), c.green(), c.blue());
}

/** @brief 自绘标题栏：应用图标、标题、最小化 / 最大化 / 关闭按钮与拖动。 */
class DiaryTitleBar : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryTitleBar(QWidget* parent = nullptr);

    void setWindowTitleText(const QString& text);
    QString windowTitleText() const { return m_title; }
    void setDirty(bool dirty);
    bool isDirty() const { return m_dirty; }
    static int barHeight() { return 28; }

signals:
    void minimizeRequested();
    void maximizeRequested();
    void closeRequested();

protected:
    void paintContent(QPainter* painter) override;
    void mousePressEvent(QMouseEvent* event) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void mouseDoubleClickEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;

private:
    QRectF buttonRect(int index) const;
    int buttonAt(const QPointF& pos) const;

    QString m_title = QStringLiteral("eDiary - 我的日记本.db");
    bool m_dirty = false;
    int m_hoverButton = -1;
    bool m_dragging = false;
    QPoint m_dragOffset;
};

/** @brief 自绘菜单栏：文件 / 编辑 / 视图 / 日记 / 插入 / 附件 / 格式 / 表格 / 收藏 / 工具 / 帮助，浮层走 ElDropdown。 */
class DiaryMenuBar : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryMenuBar(QWidget* parent = nullptr);
    ~DiaryMenuBar() override;

    static int barHeight() { return 22; }
    QStringList menuTitles() const;

signals:
    /** @brief 菜单命令（如 `file.save`、`format.bold`）。 */
    void commandTriggered(const QString& command);

protected:
    void paintContent(QPainter* painter) override;
    void mousePressEvent(QMouseEvent* event) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;

private:
    struct MenuEntry {
        QString title;
        QRectF rect;
        ElPlus::ElDropdown* dropdown = nullptr;
    };
    void rebuildMenus();
    int menuAt(const QPointF& pos) const;
    QRectF memberRect() const;

    QList<MenuEntry> m_menus;
    int m_hoverMenu = -1;
    bool m_hoverMember = false;
};

/** @brief 左侧竖向导航栏：账号 / 首页 / 日记 / 文档 / 日历 / 同步 / 设置 / 更多。 */
class DiaryNavRail : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryNavRail(QWidget* parent = nullptr);

    static int railWidth() { return 48; }
    QString selectedPage() const { return m_selected; }
    void setSelectedPage(const QString& id);
    QRectF itemRect(const QString& id) const;

signals:
    void pageSelected(const QString& id);
    void moreRequested(const QPoint& globalPos);

protected:
    void paintContent(QPainter* painter) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;

private:
    struct NavItem {
        QString id;
        QString label;
        QString icon;
        bool bottom = false;
    };
    QList<NavItem> items() const;
    QString itemAt(const QPointF& pos) const;

    QString m_selected = QStringLiteral("diary");
    QString m_hover;
};

/** @brief 左侧迷你日历：月切换、选中日期、有日记的日期加粗。 */
class DiaryCalendarWidget : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryCalendarWidget(QWidget* parent = nullptr);

    void setNotebook(const DiaryNotebook* notebook);
    void setMonth(int year, int month);
    int year() const { return m_year; }
    int month() const { return m_month; }
    void setSelectedDate(const QDate& date);
    QDate selectedDate() const { return m_selectedDate; }
    QDate dateAt(const QPointF& pos) const;
    QSize sizeHint() const override { return QSize(182, 134); }

signals:
    void dateSelected(const QDate& date);
    void monthChanged(int year, int month);

protected:
    void paintContent(QPainter* painter) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;

private:
    struct Geometry {
        QRectF header;
        QRectF prev;
        QRectF next;
        QRectF week;
        QRectF grid;
        double cellWidth = 0;
        double cellHeight = 0;
    };
    Geometry geometry() const;
    QDate firstCellDate() const;

    const DiaryNotebook* m_notebook = nullptr;
    int m_year = 2023;
    int m_month = 1;
    QDate m_selectedDate = QDate(2023, 1, 1);
    QDate m_hoverDate;
};

/** @brief 标签列表：全部日记 + 自定义标签及数量。 */
class DiaryTagListWidget : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryTagListWidget(QWidget* parent = nullptr);

    void setNotebook(const DiaryNotebook* notebook);
    void setSelectedTag(const QString& tag);
    QString selectedTag() const { return m_selectedTag; }
    QSize sizeHint() const override { return QSize(182, 90); }

signals:
    void tagSelected(const QString& tag);

protected:
    void paintContent(QPainter* painter) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;

private:
    struct Row {
        QString tag;
        QString label;
        int count = 0;
        QRectF rect;
    };
    QList<Row> rows() const;
    int rowAt(const QPointF& pos) const;

    const DiaryNotebook* m_notebook = nullptr;
    QString m_selectedTag;
    int m_hoverRow = -1;
};

/** @brief 目录树：按年 / 月 / 日层级展示日记，支持标签 / 搜索 / 回收站视图与右键菜单。 */
class DiaryTreeWidget : public ElPlus::ElWidget {
    Q_OBJECT
public:
    enum class Mode { All, Tag, Search, Recycle };

    explicit DiaryTreeWidget(QWidget* parent = nullptr);

    void setNotebook(const DiaryNotebook* notebook);
    void setMode(Mode mode, const QString& value = QString());
    Mode mode() const { return m_mode; }
    void setCurrentEntry(const QString& entryId);
    QString currentEntry() const { return m_currentEntry; }
    void ensureEntryVisible(const QString& entryId);
    void refresh();
    void expandAll();
    void collapseAll();
    QString entryAt(const QPointF& pos) const;
    int rowCount() const;

signals:
    void entryActivated(const QString& entryId);
    void entryDoubleClicked(const QString& entryId);
    void entryContextMenu(const QString& entryId, const QPoint& globalPos);
    void recycleRequested();
    void filterResetRequested();

protected:
    void paintContent(QPainter* painter) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void mouseDoubleClickEvent(QMouseEvent* event) override;
    void contextMenuEvent(QContextMenuEvent* event) override;
    void wheelEvent(QWheelEvent* event) override;
    void leaveEvent(QEvent* event) override;

private:
    struct Row {
        enum class Type { Root, Year, Month, Entry, Section, Recycle };
        Type type = Type::Root;
        QString key;
        QString text;
        QString entryId;
        int depth = 0;
        int count = 0;
        bool expandable = false;
        bool expanded = false;
        bool document = false;
        bool starred = false;
        QDate date;
    };
    QList<Row> buildRows() const;
    QList<Row> rows() const;
    double rowHeight() const { return 18.0; }
    double totalHeight() const;
    int rowAt(const QPointF& pos) const;
    QRectF rowRect(int index) const;
    QRectF expandRect(const Row& row, const QRectF& rect) const;
    void toggleRow(const Row& row);

    const DiaryNotebook* m_notebook = nullptr;
    Mode m_mode = Mode::All;
    QString m_filterValue;
    QString m_currentEntry;
    QSet<QString> m_expanded;
    int m_hoverRow = -1;
    double m_scroll = 0;
};

/** @brief 编辑区顶部标签栏：显示当前日记标题与“编辑”入口。 */
class DiaryTabBar : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryTabBar(QWidget* parent = nullptr);
    static int barHeight() { return 28; }
    void setEntry(const DiaryEntry* entry);
    void setTitle(const QString& title, const QDate& date);
    QString title() const { return m_title; }
    QRectF editRect() const;

signals:
    void editRequested();

protected:
    void paintContent(QPainter* painter) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;

private:
    QString m_title = QStringLiteral("2023年1月1日 星期日 00:00 欢迎使用 eDiary！");
    QDate m_date = QDate(2023, 1, 1);
    bool m_hoverEdit = false;
};

/** @brief 水平标尺：刻度 1~21cm 与缩进标记。 */
class DiaryRuler : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryRuler(QWidget* parent = nullptr);
    static int rulerHeight() { return 16; }

protected:
    void paintContent(QPainter* painter) override;
};

/** @brief 编辑器：继承 ElRichText 复用富文本能力，仅自绘纯白页面背景与精确边距。 */
class DiaryRichText : public ElPlus::ElRichText {
    Q_OBJECT
public:
    explicit DiaryRichText(QWidget* parent = nullptr);
    void applyPageStyle();
    void setZoomPercent(int percent);
    int zoomPercent() const { return m_zoomPercent; }
    void setWarmPaper(bool warm);
    bool warmPaper() const { return m_warmPaper; }
    /** @brief 设置纸张 / 纸纹（纯色或平铺纹理）。 */
    void setPaper(const DiaryPaperDef& paper);
    DiaryPaperDef paper() const { return m_paper; }
    /** @brief 设置正文图片相对路径解析目录（日记本所在目录）。 */
    void setBaseDirectory(const QString& directory);
    /** @brief 当前图片相对路径解析目录。 */
    QString baseDirectory() const { return m_baseDirectory; }
    /** @brief 重新解析并载入文档中的本地 / 相对图片资源（切换条目或设置基准目录后调用）。 */
    void syncImageResources();
    /** @brief 重新执行富文本代码块语法高亮（切换代码块样式、纸张或皮肤后调用）。 */
    void refreshCodeHighlight();

signals:
    void zoomChanged(int percent);

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;
    void onThemeChanged() override;
    void wheelEvent(QWheelEvent* event) override;
    bool eventFilter(QObject* watched, QEvent* event) override;

private:
    void layoutEditor();

    int m_zoomPercent = 100;
    bool m_warmPaper = false;
    DiaryPaperDef m_paper;
    QString m_baseDirectory;
    QSyntaxHighlighter* m_codeHighlighter = nullptr;
};

/** @brief 编辑器格式工具栏：加粗 / 斜体 / 下划线 / 删除线 / 标题 / 对齐 / 列表 / 清除格式。 */
class DiaryFormatBar : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryFormatBar(QWidget* parent = nullptr);
    static int barHeight() { return 32; }
    QList<QPair<QRectF, QString>> buttonRects() const;
    /** @brief 设置工具栏按顺序显示的按钮命令（来自配置或自定义工具栏对话框）。 */
    void setCommands(const QStringList& commands);
    QStringList commands() const { return m_commands; }
    /** @brief 设置段落样式下拉框选项。 */
    void setStyleNames(const QStringList& names);
    void setCurrentStyle(const QString& name);
    QString currentStyle() const;
    /** @brief 设置 / 获取字体下拉框当前显示名（如 微软雅黑）。 */
    void setCurrentFontFamily(const QString& family);
    QString currentFontFamily() const;
    /** @brief 设置 / 获取字号下拉框当前预设（如 小四）。 */
    void setCurrentFontSize(const QString& name);
    QString currentFontSize() const;
    /** @brief 启用 / 禁用字体与字号下拉框（Markdown 模式禁用）。 */
    void setFontControlsEnabled(bool enabled);
    /** @brief 标记格式刷是否处于激活状态（高亮格式刷按钮）。 */
    void setPainterActive(bool active);
    bool painterActive() const { return m_painterActive; }

signals:
    void commandTriggered(const QString& command);
    void styleSelected(const QString& styleName);
    void fontFamilySelected(const QString& family);
    void fontSizeSelected(const QString& presetName);

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void mouseDoubleClickEvent(QMouseEvent* event) override;
    void wheelEvent(QWheelEvent* event) override;
    void leaveEvent(QEvent* event) override;

private:
    int m_hover = -1;
    int m_scrollOffset = 0;
    bool m_painterActive = false;
    QStringList m_commands;
    ElPlus::ElSelect* m_styleSelect = nullptr;
    ElPlus::ElSelect* m_fontFamilySelect = nullptr;
    ElPlus::ElSelect* m_fontSizeSelect = nullptr;
};

/** @brief 编辑器底部附件 / 标签 / 纸张 / 模板栏。 */
class DiaryAttachBar : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryAttachBar(QWidget* parent = nullptr);
    static int barHeight() { return 22; }

    void setCounts(int links, int comments, int todos, int tags);
    void setTagHint(const QString& hint);

signals:
    void addTagRequested();
    void paperRequested();
    void templateRequested();
    void linkRequested();
    void commentRequested();
    void todoRequested();

protected:
    void paintContent(QPainter* painter) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;

private:
    QList<QRectF> hitRects() const;

    int m_links = 0;
    int m_comments = 0;
    int m_todos = 0;
    int m_tags = 0;
    QString m_tagHint = QStringLiteral("(点击添加标签)");
    int m_hover = -1;
};

/** @brief 状态栏：同步状态、样式、缩放、保存状态、字数、行列。 */
class DiaryStatusBar : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryStatusBar(QWidget* parent = nullptr);
    static int barHeight() { return 28; }

    void setLeftText(const QString& text);
    void setStyleText(const QString& text);
    void setZoomPercent(int percent);
    void setSaveState(const QString& text);
    void setWordCount(int count);
    void setLineColumn(int line, int column);

    QString leftText() const { return m_left; }
    QString saveState() const { return m_saveState; }
    int wordCount() const { return m_wordCount; }
    int zoomPercent() const { return m_zoom; }

protected:
    void paintContent(QPainter* painter) override;

private:
    QString m_left = QStringLiteral("本地模式。(离线存储)");
    QString m_style = QStringLiteral("普通");
    int m_zoom = 100;
    QString m_saveState = QStringLiteral("已保存");
    int m_wordCount = 0;
    int m_line = 1;
    int m_column = 1;
};

/** @brief 右侧编辑区容器：标签栏 + 标尺 + 编辑页 + 附件栏。 */
class DiaryEditorPane : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryEditorPane(QWidget* parent = nullptr);

    DiaryRichText* richText() const { return m_richText; }
    DiaryMarkdownEditor* markdownEditor() const { return m_markdownEditor; }
    DiaryOutlineWidget* outline() const { return m_outline; }
    DiaryTabBar* tabBar() const { return m_tabBar; }
    DiaryAttachBar* attachBar() const { return m_attachBar; }
    DiaryFormatBar* formatBar() const { return m_formatBar; }
    DiaryPageView* pageView() const { return m_pageView; }
    bool formatBarVisible() const { return m_formatBarVisible; }
    bool markdownMode() const { return m_markdownMode; }
    bool outlineVisible() const { return m_outlineVisible; }
    bool pageViewEnabled() const { return m_pageViewEnabled; }
    void setFormatBarVisible(bool visible);
    void setMarkdownMode(bool markdown, const QString& markdownText = QString());
    void setOutlineVisible(bool visible);
    void setWarmPaper(bool warm);
    void setPaper(const DiaryPaperDef& paper);
    void setPageViewEnabled(bool enabled);
    void setPageContent(const QString& html, const QString& baseDirectory, const DiaryPaperDef& paper);
    void setEntry(const DiaryEntry* entry);
    void setZoomPercent(int percent);
    void setAttachCounts(int links, int comments, int todos, int tags);
    void setTagHint(const QString& hint);

signals:
    void editRequested();
    void markdownModeChanged(bool markdown);
    void addTagRequested();
    void paperRequested();
    void templateRequested();
    void linkRequested();
    void commentRequested();
    void todoRequested();

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;

private:
    void layoutContent();

    DiaryTabBar* m_tabBar = nullptr;
    DiaryFormatBar* m_formatBar = nullptr;
    DiaryRuler* m_ruler = nullptr;
    DiaryRichText* m_richText = nullptr;
    DiaryMarkdownEditor* m_markdownEditor = nullptr;
    DiaryOutlineWidget* m_outline = nullptr;
    DiaryAttachBar* m_attachBar = nullptr;
    DiaryPageView* m_pageView = nullptr;
    bool m_formatBarVisible = true;
    bool m_markdownMode = false;
    bool m_outlineVisible = false;
    bool m_pageViewEnabled = false;
};

/** @brief 左侧栏容器：搜索框 + 迷你日历 + 标签 + 快捷条 + 目录树 + 底部滚动条。 */
class DiarySidebar : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiarySidebar(QWidget* parent = nullptr);

    static int sidebarWidth() { return 190; }
    ElPlus::ElSearchBox* searchBox() const { return m_search; }
    DiaryCalendarWidget* calendar() const { return m_calendar; }
    DiaryTagListWidget* tags() const { return m_tags; }
    DiaryTreeWidget* tree() const { return m_tree; }
    void setNotebook(const DiaryNotebook* notebook);
    void setFilterText(const QString& text);
    void setSelectedDate(const QDate& date);
    void setSelectedTag(const QString& tag);
    void setCurrentEntry(const QString& entryId);
    void setTreeMode(DiaryTreeWidget::Mode mode, const QString& value = QString());
    void setSectionsVisible(bool calendar, bool tags, bool tree);
    QRectF prevRect() const;
    QRectF nextRect() const;
    QRectF todayRect() const;

signals:
    void searchTextChanged(const QString& text);
    void searchSubmitted(const QString& text);
    void dateSelected(const QDate& date);
    void tagSelected(const QString& tag);
    void entryActivated(const QString& entryId);
    void entryDoubleClicked(const QString& entryId);
    void entryContextMenu(const QString& entryId, const QPoint& globalPos);
    void prevDayRequested();
    void nextDayRequested();
    void newTodayRequested();
    void recycleRequested();
    void filterResetRequested();

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;

private:
    void layoutChildren();
    QRectF quickBarRect() const;
    QRectF treeRect() const;

    ElPlus::ElSearchBox* m_search = nullptr;
    DiaryCalendarWidget* m_calendar = nullptr;
    DiaryTagListWidget* m_tags = nullptr;
    DiaryTreeWidget* m_tree = nullptr;
    int m_hoverQuick = -1;
    bool m_showCalendar = true;
    bool m_showTags = true;
    bool m_showTree = true;
};

} // namespace DiaryUi
