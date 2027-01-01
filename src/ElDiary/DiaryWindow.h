#pragma once

#include "DiaryModel.h"
#include "DiaryPages.h"
#include "DiaryWidgets.h"

#include <QColor>
#include <QDate>
#include <QFont>
#include <QHash>
#include <QPoint>
#include <QString>
#include <QStringList>
#include <QTextBlockFormat>
#include <QTextCharFormat>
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
 * 右侧标签栏 / 标尺 / 富文本或 Markdown 编辑页 / 大纲 / 附件栏 + 底部状态栏；同时提供首页 /
 * 文档 / 日历 / 同步 / 设置 / 账号页面。
 */
class DiaryWindow : public QWidget {
    Q_OBJECT
public:
    explicit DiaryWindow(QWidget* parent = nullptr);
    ~DiaryWindow() override;

    /** @brief 加载 SQLite 日记本（`.db`，兼容读取旧版 `.edf` 文本格式）；加密文件需传 password。不存在时按 createIfMissing 决定是否创建示例数据。 */
    bool loadNotebook(const QString& path, bool createIfMissing = true,
                      const QString& password = QString());
    /** @brief 新建空白日记本并保存到当前路径。 */
    void createNewNotebook();
    /** @brief 保存当前日记本；showMessage 为 true 时显示成功提示。 */
    bool saveNotebook(bool showMessage = false);
    /** @brief 设置 / 修改 / 清除当前日记本密码（newPassword 为空表示清除加密并保存为明文）。 */
    bool setNotebookPassword(const QString& newPassword, QString* error = nullptr);

    QString dataPath() const { return m_dataPath; }
    DiaryNotebook& notebook() { return m_notebook; }
    const DiaryNotebook& notebook() const { return m_notebook; }
    QString currentEntryId() const { return m_currentId; }
    QString currentPage() const { return m_page; }
    bool isDirty() const { return m_dirty; }
    bool autoSaveEnabled() const { return m_autoSave; }
    bool editorToolbarVisible() const { return m_editorToolbar; }
    bool isEncrypted() const { return !m_password.isEmpty(); }
    bool isMarkdownMode() const;
    bool outlineVisible() const;
    bool autoTitleEnabled() const { return m_autoTitle; }
    bool doubleClickRenameEnabled() const { return m_doubleClickRename; }
    QString syncFolder() const { return m_syncFolder; }
    QString lastSyncText() const { return m_lastSync; }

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
    void setOutlineVisible(bool visible);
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

    /** @brief 切换当前条目的富文本 / Markdown 模式并转换内容；返回切换后的模式。 */
    bool toggleMarkdownMode();
    /** @brief 切换当前条目的日记 / 文档类型。 */
    bool toggleDocumentMode();
    /** @brief 导出当前条目（或整本）为 PDF。 */
    bool exportPdfFile(const QString& path, const QString& entryId = QString());
    /** @brief 导出整本为 Markdown。 */
    bool exportMarkdownFile(const QString& path);
    /** @brief 导出当前（或指定）条目为一张长图片。 */
    bool exportEntryImage(const QString& path, const QString& entryId = QString());

    /** @brief 对当前富文本编辑器选区 / 插入点应用字体（字体族、字号、粗斜下划线）。 */
    void applyFont(const QFont& font);
    /** @brief 对当前富文本编辑器选区 / 插入点应用文字颜色。 */
    void applyTextColor(const QColor& color);
    /** @brief 对当前富文本编辑器选区 / 插入点应用文字背景色。 */
    void applyBackgroundColor(const QColor& color);
    /** @brief 把本地图片复制到当前条目附件目录并插入到正文插入点（返回是否成功；图片保存为相对路径便于迁移）。 */
    bool insertImageFile(const QString& path);
    /** @brief 当前富文本编辑器正文中包含的图片数量。 */
    int imageCountInEditor() const;
    /** @brief 设置光标所在图片的显示宽度（像素，40–2000；传 0 恢复原始尺寸）。 */
    bool resizeImageAtCursor(int width);
    /** @brief 在当前编辑器中查找文本（支持区分大小写与向前 / 向后）；wrapped 指示是否发生循环回绕。 */
    bool findNextInEditor(const QString& text, bool caseSensitive = false, bool backwards = false,
                          bool* wrapped = nullptr);
    /** @brief 在当前编辑器中全部替换文本；返回替换次数。 */
    int replaceAllInEditor(const QString& find, const QString& replace, bool caseSensitive = false);
    /** @brief 设置编辑器缩放百分比（50–200），同步富文本与 Markdown 两种模式。 */
    void setEditorZoom(int percent);
    /** @brief 当前编辑器缩放百分比。 */
    int editorZoom() const { return m_zoom; }
    /** @brief 计算数学表达式（+ - * / % 括号，支持全角括号与 × ÷）；ok 指示是否有效。 */
    double evaluateExpression(const QString& expression, bool* ok = nullptr) const;

    /** @brief 设置 / 获取人生月历使用的出生日期（持久化到配置）。 */
    void setBirthDate(const QDate& date);
    QDate birthDate() const { return m_birthDate; }

    /** @brief 全部模板名称（内置 10 个 + 自定义）。 */
    QStringList templateNames() const;
    /** @brief 新增或更新自定义模板（内置模板不可覆盖）；返回是否成功。 */
    bool saveTemplate(const QString& name, const QString& description, const QString& content,
                      QString* error = nullptr);
    /** @brief 删除自定义模板；返回是否成功。 */
    bool removeTemplate(const QString& name);
    /** @brief 设置默认模板；返回是否成功。 */
    bool setDefaultTemplate(const QString& name);
    /** @brief 按名称应用模板（展开宏；空条目时新建，否则插入当前光标）。返回是否成功。 */
    bool insertTemplate(const QString& name);
    QString defaultTemplateName() const { return m_defaultTemplate; }

    /** @brief 全部纸张 / 纸纹名称（内置 + 自定义）。 */
    QStringList paperNames() const;
    /** @brief 新增或更新自定义纸纹。 */
    bool savePaper(const DiaryPaperDef& paper, QString* error = nullptr);
    /** @brief 删除自定义纸纹。 */
    bool removePaper(const QString& name);
    /** @brief 设置默认纸张。 */
    bool setDefaultPaper(const QString& name);
    QString defaultPaperName() const { return m_defaultPaper; }
    /** @brief 应用纸张到当前条目（写入条目并持久化）。 */
    bool applyPaper(const QString& name);
    /** @brief 当前条目实际使用的纸张名称。 */
    QString currentPaperName() const;

    /** @brief 全部段落样式名称。 */
    QStringList styleNames() const;
    /** @brief 新增或更新自定义段落样式。 */
    bool saveStyle(const DiaryStyleDef& style, QString* error = nullptr);
    /** @brief 删除自定义段落样式。 */
    bool removeStyle(const QString& name);
    /** @brief 应用段落样式到当前选区 / 段落（富文本整段重置应用，Markdown 映射标题 / 引用）。 */
    void applyParagraphStyle(const QString& name);
    QString currentStyleName() const { return m_currentStyle; }

    /** @brief 设置编辑器工具栏显示的按钮命令并持久化。 */
    void setToolbarCommands(const QStringList& commands);
    QStringList toolbarCommands() const { return m_toolbarCommands; }
    /** @brief 全部可选的工具栏命令与标签。 */
    QList<QPair<QString, QString>> availableToolbarCommands() const;

    /** @brief 启动格式刷：捕获当前选区 / 插入点的字符与段落格式；continuous 为 true 时连续使用。 */
    bool startFormatPainter(bool continuous = false);
    /** @brief 把格式刷捕获的格式应用到当前选区（或光标所在词组 / 段落）。 */
    bool applyFormatPainterToSelection();
    void cancelFormatPainter();
    bool formatPainterActive() const { return m_painterActive; }
    bool formatPainterContinuous() const { return m_painterContinuous; }

    /** @brief 把当前编辑器选中文本（无选区时整篇正文）转换为繁体 / 简体；返回处理的文本长度。 */
    int convertEditorText(bool toTraditional);

    /** @brief 设置当前选区 / 光标处的字体族（接受 微软雅黑 / 宋体 / SimSun 等）；Markdown 模式返回 false。 */
    bool setEditorFontFamily(const QString& family);
    /** @brief 设置当前选区 / 光标处的字号预设（初号…小四…八号）；Markdown 模式返回 false。 */
    bool setEditorFontSizePreset(const QString& presetName);
    /** @brief 增大 / 减小当前选区或光标处的字号（deltaPoints 正为增大、负为减小）；Markdown 模式返回 false。 */
    bool adjustEditorFontSize(int deltaPoints);

    /** @brief 开关 Word 风格分页视图（只读，双层渲染 A4 页面）。 */
    void setPageViewEnabled(bool enabled);
    bool pageViewEnabled() const;
    DiaryPageView* pageView() const;
    int pageCount() const;

    /** @brief 为当前条目添加链接附件（写入附件列表与正文链接）。 */
    QString addLinkAttachment(const QString& name, const QString& target);
    /** @brief 为当前条目添加批注。 */
    QString addCommentAttachment(const QString& text);
    /** @brief 复制文件到日记本附件目录并登记到当前条目；返回相对路径。 */
    QString attachFileToEntry(const QString& filePath);
    /** @brief 添加日历备忘并刷新页面；返回备忘 id。 */
    QString addMemo(const QString& title, const QString& content, const QDateTime& when,
                    int repeat = 0, int remindMinutes = 0);
    /** @brief 备份当前日记本；返回备份路径。 */
    QString backupNow();
    /** @brief 合并另一个 SQLite 日记本文件（`.db`）到当前日记本。 */
    int mergeNotebookFile(const QString& path, const QString& password = QString());
    /** @brief 按年份导出分卷到目录；返回生成文件列表。 */
    QStringList splitNotebook(const QString& directory);
    /** @brief 从 DayOne JSON 文件导入；返回导入条数。 */
    int importDayOneFile(const QString& path);
    /** @brief 批量导入 txt / md / html 文件；返回导入条数。 */
    int importBatchFiles(const QStringList& paths);
    /** @brief 同步到配置的同步文件夹；返回合并条目数（失败返回 -1）。 */
    int syncToFolder();

    /** @brief 设置同步文件夹并保存配置。 */
    void setSyncFolder(const QString& folder);
    /** @brief 触发一次编辑器右键菜单（供测试 / 键盘调用）。 */
    void showEditorContextMenu(const QPoint& globalPos);

protected:
    void resizeEvent(QResizeEvent* event) override;
    void closeEvent(QCloseEvent* event) override;
    void keyPressEvent(QKeyEvent* event) override;
    bool eventFilter(QObject* watched, QEvent* event) override;

private:
    void layoutChildren();
    void refreshAll();
    void refreshPages();
    void updateWindowTitle();
    void updateAttachBar();
    void updateCursorStatus();
    void flushEditorUpdates();
    void saveEntryViewState(const QString& id);
    void restoreEntryViewState(const QString& id);
    void syncCurrentEntryFromEditor();
    QString currentEditorContent() const;
    void setEditorContent(const QString& content);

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
    void onOutlineHeadingActivated(const QString& text, int line);
    void onMemoRequested(const QDate& date);

    void showEntryContextMenu(const QString& entryId, const QPoint& globalPos);
    void showMoreMenu(const QPoint& globalPos);
    void showTemplateDialog();
    void showTemplateManager();
    void showPaperManager();
    void showStyleManager();
    void showToolbarCustomizeDialog();
    void showLifeCalendarDialog();
    void showImageEditor(const QString& path);
    void refreshPageView();
    void showSkinDialog();
    void showTimelineDialog();
    void showPastTodayDialog();
    void showFavoritesDialog();
    void showTodoSummaryDialog();
    void showStatsDialog();
    void showAttachmentDialog();
    void showSearchDialog();
    void showAiDialog();
    void showMemoDialog(const DiaryMemo* memo, const QDate& presetDate);
    void showBackupDialog();
    void showSplitMergeDialog();
    void showFindDialog();
    void showHelpDialog();
    void showAboutDialog();
    void showReaderWindow(const QString& entryId);
    void showImageViewer(const QString& path);
    void addTagDialog();
    void insertLinkDialog();
    void insertImageDialog();
    void attachFileDialog();
    void addCommentDialog();
    void renameEntryDialog(const QString& entryId);
    void deleteEntry(const QString& entryId);
    void exportEntryHtmlDialog(const QString& entryId);
    void exportEntryPdfDialog(const QString& entryId);
    void passwordDialog();
    void chooseSyncFolderDialog();
    void importFilesDialog();
    void importDayOneDialog();
    void exportAllDialog(const QString& kind);
    void setFilterMode(DiaryTreeWidget::Mode mode, const QString& value = QString());
    void navigateDay(int delta);
    void newTodayEntry();
    void insertTodo();
    void insertTable(int rows, int columns);
    void applyFormat(const QString& command);
    void applyTableCommand(const QString& command);
    void showFontDialog();
    void showColorDialog(bool background);
    void showSymbolDialog();
    void showCalculatorDialog();
    void printEntry(bool preview);
    void insertCodeBlock();
    void indentMarkdown(bool outdent);
    bool handleMarkdownReturn();
    void applyPaperStyle();
    DiaryPaperDef currentPaperDef() const;
    void applyPaperToEntry(DiaryEntry* entry) const;
    DiaryTemplateContext templateContext() const;
    void insertImageFromClipboard();
    void showImageSizeDialog();
    void readAloud(const QString& text);
    void toggleMarkdownPreview();
    void checkDueMemos();
    void showInfo(const QString& title, const QString& message);
    void showError(const QString& message);
    QDate currentEntryDate() const;

    void loadConfig();
    void saveConfig() const;
    QString configPath() const;
    QString attachmentsRoot() const;
    void showDialog(const QString& title, QWidget* content, int width);

    DiaryNotebook m_notebook;
    QString m_dataPath;
    QString m_password;
    QString m_currentId;
    QString m_page = QStringLiteral("diary");
    QString m_searchText;
    QString m_syncFolder;
    QString m_lastSync = QStringLiteral("尚未同步");
    bool m_dirty = false;
    bool m_loading = false;
    bool m_autoSave = true;
    bool m_railVisible = true;
    bool m_showCalendar = true;
    bool m_showTags = true;
    bool m_showTree = true;
    bool m_editorToolbar = true;
    bool m_alwaysOnTop = false;
    bool m_fullscreen = false;
    bool m_warmPaper = false;
    bool m_autoTitle = false;
    bool m_doubleClickRename = false;
    bool m_rememberListStyle = true;
    bool m_markdownPreview = true;
    bool m_outlineVisible = false;
    bool m_syncingZoom = false;
    bool m_painterActive = false;
    bool m_painterContinuous = false;
    bool m_painterHasBlock = false;
    QTextCharFormat m_painterCharFormat;
    QTextBlockFormat m_painterBlockFormat;
    int m_zoom = 100;
    QDateTime m_lastBackupTime;
    QString m_lastFindText;
    bool m_lastFindCase = false;
    int m_contextImagePosition = -1;
    QHash<QString, int> m_cursorMemory;
    QHash<QString, int> m_scrollMemory;
    QList<DiaryTemplateDef> m_templates = defaultTemplates();
    QList<DiaryPaperDef> m_papers = defaultPapers();
    QList<DiaryStyleDef> m_styles = defaultStyles();
    QStringList m_toolbarCommands = defaultToolbarCommands();
    QString m_defaultTemplate = QStringLiteral("空白日记");
    QString m_defaultPaper = QStringLiteral("白色");
    QString m_currentPaperName;
    QString m_currentStyle = QStringLiteral("正文");
    QString m_weatherText = QStringLiteral("晴");
    QDate m_birthDate;

    QTimer* m_saveTimer = nullptr;
    QTimer* m_forceSaveTimer = nullptr;
    QTimer* m_syncTimer = nullptr;
    QTimer* m_editorIdleTimer = nullptr;
    QTimer* m_memoTimer = nullptr;
    QList<QString> m_notifiedMemos;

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
    ElPlus::ElDropdown* m_editorMenu = nullptr;
    ElPlus::ElDropdown* m_imageMenu = nullptr;
    QString m_contextEntryId;
    QString m_contextImagePath;
    QString m_contextLinkUrl;
};

} // namespace DiaryUi
