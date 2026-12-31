#pragma once

#include "DiaryModel.h"
#include "DiaryPages.h"
#include "DiaryWidgets.h"

#include <QHash>
#include <QPoint>
#include <QString>
#include <QWidget>

class QTimer;

namespace ElPlus {
class ElDropdown;
}

namespace DiaryUi {

/**
 * @brief eDiary 1:1 复刻主窗口。
 *
 * 布局与 eDiary 4.4.4 一致：自绘标题栏 + 菜单栏 + 左侧导航栏 + 左侧搜索 / 日历 / 标签 / 目录树 +
 * 右侧标签栏 / 标尺 / 富文本编辑页 / 附件栏 + 底部状态栏；同时提供首页 / 文档 / 日历 / 同步 / 设置 / 账号页面。
 */
class DiaryWindow : public QWidget {
    Q_OBJECT
public:
    explicit DiaryWindow(QWidget* parent = nullptr);
    ~DiaryWindow() override;

    /** @brief 加载 `.edf` 日记本；不存在时按 createIfMissing 决定是否创建示例数据。 */
    bool loadNotebook(const QString& path, bool createIfMissing = true);
    /** @brief 新建空白日记本并保存到当前路径。 */
    void createNewNotebook();
    /** @brief 保存当前日记本；showMessage 为 true 时显示成功提示。 */
    bool saveNotebook(bool showMessage = false);

    QString dataPath() const { return m_dataPath; }
    DiaryNotebook& notebook() { return m_notebook; }
    const DiaryNotebook& notebook() const { return m_notebook; }
    QString currentEntryId() const { return m_currentId; }
    QString currentPage() const { return m_page; }
    bool isDirty() const { return m_dirty; }
    bool autoSaveEnabled() const { return m_autoSave; }
    bool editorToolbarVisible() const { return m_editorToolbar; }

    DiaryTitleBar* titleBar() const { return m_titleBar; }
    DiaryMenuBar* menuBar() const { return m_menuBar; }
    DiaryNavRail* navRail() const { return m_navRail; }
    DiarySidebar* sidebar() const { return m_sidebar; }
    DiaryEditorPane* editorPane() const { return m_editorPane; }
    DiaryStatusBar* statusBar() const { return m_statusBar; }
    DiaryHomePage* homePage() const { return m_homePage; }
    DiaryDocsPage* docsPage() const { return m_docsPage; }
    DiaryCalendarPage* calendarPage() const { return m_calendarPage; }
    DiarySyncPage* syncPage() const { return m_syncPage; }
    DiarySettingsPage* settingsPage() const { return m_settingsPage; }
    DiaryAccountPage* accountPage() const { return m_accountPage; }

    void openEntry(const QString& id, bool ensureVisible = true);
    QString createEntry(const QDate& date, const QString& title = QString(),
                        const QString& html = QString());
    void setPage(const QString& page);
    void applySkin(const QString& name);
    void handleCommand(const QString& command);
    void setAutoSaveEnabled(bool enabled);
    void setEditorToolbarVisible(bool visible);
    void setRailVisible(bool visible);
    void setAlwaysOnTop(bool on);
    void toggleFullScreen();
    void focusEditor();
    void insertHtmlAtCursor(const QString& html);
    void insertPlainTextAtCursor(const QString& text);
    int searchAndOpen(const QString& keyword);
    bool deleteCurrentEntry();
    bool renameCurrentEntry(const QString& title);
    void updateStatus();

protected:
    void resizeEvent(QResizeEvent* event) override;
    void closeEvent(QCloseEvent* event) override;
    void keyPressEvent(QKeyEvent* event) override;
    bool eventFilter(QObject* watched, QEvent* event) override;

private:
    void layoutChildren();
    void refreshAll();
    void updateWindowTitle();
    void updateAttachBar();
    void onSearchTextChanged(const QString& text);
    void onSearchSubmitted(const QString& text);
    void onDateSelected(const QDate& date);
    void onTagSelected(const QString& tag);
    void onEntryActivated(const QString& entryId);
    void onEntryContextMenu(const QString& entryId, const QPoint& globalPos);
    void onEditorTextChanged();
    void onCursorPositionChanged();
    void onZoomChanged(int percent);
    void onAutoSaveTimeout();
    void onNavPageSelected(const QString& page);
    void onMoreRequested(const QPoint& globalPos);
    void onEntryCommand(const QString& command);
    void onTemplateChosen(int index);
    void onSkinChosen(const QString& name);
    void showEntryContextMenu(const QString& entryId, const QPoint& globalPos);
    void showMoreMenu(const QPoint& globalPos);
    void showTemplateDialog();
    void showSkinDialog();
    void addTagDialog();
    void insertLinkDialog();
    void insertImageDialog();
    void renameEntryDialog(const QString& entryId);
    void deleteEntry(const QString& entryId);
    void exportEntryHtmlDialog(const QString& entryId);
    void setFilterMode(DiaryTreeWidget::Mode mode, const QString& value = QString());
    void navigateDay(int delta);
    void newTodayEntry();
    void insertTodo();
    void insertTable(int rows, int columns);
    void applyFormat(const QString& command);
    void applyTableCommand(const QString& command);
    void applyPaperStyle();
    void showInfo(const QString& title, const QString& message);
    void showError(const QString& message);
    QDate currentEntryDate() const;

    DiaryNotebook m_notebook;
    QString m_dataPath;
    QString m_currentId;
    QString m_page = QStringLiteral("diary");
    QString m_searchText;
    bool m_dirty = false;
    bool m_loading = false;
    bool m_autoSave = true;
    bool m_railVisible = true;
    bool m_showCalendar = true;
    bool m_showTags = true;
    bool m_showTree = true;
    bool m_editorToolbar = false;
    bool m_alwaysOnTop = false;
    bool m_fullscreen = false;
    bool m_warmPaper = false;
    int m_zoom = 100;

    QTimer* m_saveTimer = nullptr;

    DiaryTitleBar* m_titleBar = nullptr;
    DiaryMenuBar* m_menuBar = nullptr;
    DiaryNavRail* m_navRail = nullptr;
    DiarySidebar* m_sidebar = nullptr;
    DiaryEditorPane* m_editorPane = nullptr;
    DiaryStatusBar* m_statusBar = nullptr;

    DiaryHomePage* m_homePage = nullptr;
    DiaryDocsPage* m_docsPage = nullptr;
    DiaryCalendarPage* m_calendarPage = nullptr;
    DiarySyncPage* m_syncPage = nullptr;
    DiarySettingsPage* m_settingsPage = nullptr;
    DiaryAccountPage* m_accountPage = nullptr;

    ElPlus::ElDropdown* m_contextMenu = nullptr;
    ElPlus::ElDropdown* m_moreMenu = nullptr;
    QString m_contextEntryId;
};

} // namespace DiaryUi
