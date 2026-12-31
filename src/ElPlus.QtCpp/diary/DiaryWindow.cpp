#include "DiaryWindow.h"

#include <ElPlus/ElFeedback.h>
#include <ElPlus/ElOverlay.h>
#include <ElPlus/ElTheme.h>

#include <QCloseEvent>
#include <QDateTime>
#include <QDir>
#include <QFile>
#include <QFileDialog>
#include <QFileInfo>
#include <QImage>
#include <QKeyEvent>
#include <QRegularExpression>
#include <QResizeEvent>
#include <QSaveFile>
#include <QTextBlockFormat>
#include <QTextCharFormat>
#include <QTextCursor>
#include <QTextDocument>
#include <QTextEdit>
#include <QTextFrameFormat>
#include <QTextImageFormat>
#include <QTextListFormat>
#include <QTextTable>
#include <QTextTableFormat>
#include <QTimer>
#include <QUrl>

using namespace ElPlus;

namespace DiaryUi {

namespace {

QString escapeHtml(const QString& text) {
    return text.toHtmlEscaped();
}

QString readTextFile(const QString& path) {
    QFile file(path);
    if (!file.open(QIODevice::ReadOnly)) return QString();
    return QString::fromUtf8(file.readAll());
}

bool writeTextFile(const QString& path, const QString& text, QString* error) {
    QSaveFile file(path);
    if (!file.open(QIODevice::WriteOnly)) {
        if (error) *error = file.errorString();
        return false;
    }
    file.write(text.toUtf8());
    if (!file.commit()) {
        if (error) *error = file.errorString();
        return false;
    }
    return true;
}

} // namespace

DiaryWindow::DiaryWindow(QWidget* parent) : QWidget(parent) {
    setWindowFlags(Qt::Window | Qt::FramelessWindowHint);
    setMinimumSize(960, 640);
    resize(1090, 750);
    setWindowTitle(QStringLiteral("eDiary - 我的日记本.edf"));
    setAttribute(Qt::WA_DeleteOnClose, false);

    m_titleBar = new DiaryTitleBar(this);
    m_menuBar = new DiaryMenuBar(this);
    m_navRail = new DiaryNavRail(this);
    m_sidebar = new DiarySidebar(this);
    m_editorPane = new DiaryEditorPane(this);
    m_statusBar = new DiaryStatusBar(this);

    m_homePage = new DiaryHomePage(this);
    m_docsPage = new DiaryDocsPage(this);
    m_calendarPage = new DiaryCalendarPage(this);
    m_syncPage = new DiarySyncPage(this);
    m_settingsPage = new DiarySettingsPage(this);
    m_accountPage = new DiaryAccountPage(this);

    m_contextMenu = new ElDropdown(QStringList(), this);
    m_moreMenu = new ElDropdown(QStringList(), this);
    m_moreMenu->setItemList({
        ElDropdownItem(QStringLiteral("待办汇总"), QStringLiteral("tools.todoSummary")),
        ElDropdownItem(QStringLiteral("模板管理"), QStringLiteral("tools.templates")),
        ElDropdownItem(QStringLiteral("皮肤与主题"), QStringLiteral("tools.skins")),
        ElDropdownItem(QStringLiteral("设置"), QStringLiteral("tools.settings")),
        ElDropdownItem(QStringLiteral("关于 eDiary"), QStringLiteral("help.about")),
    });

    m_saveTimer = new QTimer(this);
    m_saveTimer->setSingleShot(true);
    m_saveTimer->setInterval(1000);
    connect(m_saveTimer, &QTimer::timeout, this, &DiaryWindow::onAutoSaveTimeout);

    connect(m_titleBar, &DiaryTitleBar::minimizeRequested, this, &QWidget::showMinimized);
    connect(m_titleBar, &DiaryTitleBar::maximizeRequested, this, [this]() {
        if (isMaximized()) showNormal();
        else showMaximized();
    });
    connect(m_titleBar, &DiaryTitleBar::closeRequested, this, &QWidget::close);

    connect(m_menuBar, &DiaryMenuBar::commandTriggered, this, &DiaryWindow::handleCommand);
    connect(m_navRail, &DiaryNavRail::pageSelected, this, &DiaryWindow::onNavPageSelected);
    connect(m_navRail, &DiaryNavRail::moreRequested, this, &DiaryWindow::onMoreRequested);

    connect(m_sidebar, &DiarySidebar::searchTextChanged, this, &DiaryWindow::onSearchTextChanged);
    connect(m_sidebar, &DiarySidebar::searchSubmitted, this, &DiaryWindow::onSearchSubmitted);
    connect(m_sidebar, &DiarySidebar::dateSelected, this, &DiaryWindow::onDateSelected);
    connect(m_sidebar, &DiarySidebar::tagSelected, this, &DiaryWindow::onTagSelected);
    connect(m_sidebar, &DiarySidebar::entryActivated, this, &DiaryWindow::onEntryActivated);
    connect(m_sidebar, &DiarySidebar::entryContextMenu, this, &DiaryWindow::onEntryContextMenu);
    connect(m_sidebar, &DiarySidebar::prevDayRequested, this, [this]() { navigateDay(-1); });
    connect(m_sidebar, &DiarySidebar::nextDayRequested, this, [this]() { navigateDay(1); });
    connect(m_sidebar, &DiarySidebar::newTodayRequested, this, &DiaryWindow::newTodayEntry);
    connect(m_sidebar, &DiarySidebar::recycleRequested, this, [this]() { setFilterMode(DiaryTreeWidget::Mode::Recycle); });
    connect(m_sidebar, &DiarySidebar::filterResetRequested, this, [this]() { setFilterMode(DiaryTreeWidget::Mode::All); });

    connect(m_editorPane, &DiaryEditorPane::editRequested, this, &DiaryWindow::focusEditor);
    connect(m_editorPane, &DiaryEditorPane::addTagRequested, this, &DiaryWindow::addTagDialog);
    connect(m_editorPane, &DiaryEditorPane::paperRequested, this, [this]() {
        m_warmPaper = !m_warmPaper;
        m_editorPane->richText()->setWarmPaper(m_warmPaper);
        ElMessage::info(m_warmPaper ? QStringLiteral("已切换为护眼纸张") : QStringLiteral("已切换为白色纸张"),
                        1200, this);
    });
    connect(m_editorPane, &DiaryEditorPane::templateRequested, this, &DiaryWindow::showTemplateDialog);
    connect(m_editorPane, &DiaryEditorPane::linkRequested, this, &DiaryWindow::insertLinkDialog);
    connect(m_editorPane, &DiaryEditorPane::todoRequested, this, &DiaryWindow::insertTodo);
    connect(m_editorPane->formatBar(), &DiaryFormatBar::commandTriggered, this, &DiaryWindow::handleCommand);

    DiaryRichText* rich = m_editorPane->richText();
    connect(rich, &ElRichText::textChanged, this, &DiaryWindow::onEditorTextChanged);
    connect(rich, &DiaryRichText::zoomChanged, this, &DiaryWindow::onZoomChanged);
    if (rich->editor() != nullptr) {
        connect(rich->editor(), &QTextEdit::cursorPositionChanged, this, &DiaryWindow::onCursorPositionChanged);
        rich->editor()->installEventFilter(this);
        rich->editor()->viewport()->installEventFilter(this);
    }

    connect(m_homePage, &DiaryHomePage::newEntryRequested, this, &DiaryWindow::newTodayEntry);
    connect(m_homePage, &DiaryHomePage::entryActivated, this, [this](const QString& id) { openEntry(id, true); });
    connect(m_docsPage, &DiaryDocsPage::entryActivated, this, [this](const QString& id) { openEntry(id, true); });
    connect(m_calendarPage, &DiaryCalendarPage::entryActivated, this, [this](const QString& id) { openEntry(id, true); });
    connect(m_syncPage, &DiarySyncPage::syncRequested, this, [this]() {
        ElMessage::info(QStringLiteral("当前为本地模式，数据已保存在本地 .edf 文件。"), 2000, this);
    });
    connect(m_settingsPage, &DiarySettingsPage::skinSelected, this, &DiaryWindow::applySkin);
    connect(m_settingsPage, &DiarySettingsPage::autoSaveToggled, this, &DiaryWindow::setAutoSaveEnabled);
    connect(m_settingsPage, &DiarySettingsPage::toolbarToggled, this, &DiaryWindow::setEditorToolbarVisible);

    connect(m_contextMenu, &ElDropdown::command, this, &DiaryWindow::onEntryCommand);
    connect(m_moreMenu, &ElDropdown::command, this, &DiaryWindow::handleCommand);

    DiarySkin::apply(DiarySkin::currentName());
    m_settingsPage->setCurrentSkin(DiarySkin::currentName());
    m_settingsPage->setAutoSave(m_autoSave);
    m_settingsPage->setEditorToolbar(m_editorToolbar);
    setPage(QStringLiteral("diary"));
    layoutChildren();
}

DiaryWindow::~DiaryWindow() = default;

bool DiaryWindow::loadNotebook(const QString& path, bool createIfMissing) {
    const QFileInfo info(path);
    if (!info.absolutePath().isEmpty()) QDir().mkpath(info.absolutePath());
    m_dataPath = path;
    QString error;
    if (info.exists()) {
        if (!DiaryNotebook::loadFromFile(path, &m_notebook, &error)) {
            showError(error);
            return false;
        }
    } else if (createIfMissing) {
        m_notebook = DiaryNotebook::createSample();
        if (!m_notebook.saveToFile(path, &error)) {
            showError(error);
            return false;
        }
    } else {
        showError(QStringLiteral("未找到日记本文件：%1").arg(path));
        return false;
    }
    m_notebook.filePath = path;
    if (m_notebook.entries.isEmpty()) {
        m_notebook.addEntry(QDate::currentDate(), QStringLiteral("欢迎使用 eDiary！"),
                            QStringLiteral("<p style=\"font-size:13px;\">开始记录今天吧。</p>"));
    }
    m_dirty = false;
    m_currentId.clear();
    m_zoom = 100;
    m_editorPane->richText()->setZoomPercent(100);
    m_sidebar->setFilterText(QString());
    m_searchText.clear();
    setFilterMode(DiaryTreeWidget::Mode::All);
    refreshAll();
    QString initialId;
    for (const DiaryEntry& entry : m_notebook.entries) {
        if (!entry.deleted && entry.title.contains(QStringLiteral("欢迎使用"))) {
            initialId = entry.id;
            break;
        }
    }
    if (initialId.isEmpty()) {
        const QList<const DiaryEntry*> sorted = m_notebook.sortedDiaryEntries();
        if (!sorted.isEmpty()) initialId = sorted.first()->id;
    }
    if (!initialId.isEmpty()) openEntry(initialId, true);
    m_statusBar->setLeftText(QStringLiteral("本地模式。(离线存储)"));
    m_statusBar->setSaveState(QStringLiteral("已保存"));
    setPage(QStringLiteral("diary"));
    updateWindowTitle();
    focusEditor();
    return true;
}

void DiaryWindow::createNewNotebook() {
    if (m_dataPath.isEmpty()) return;
    m_notebook = DiaryNotebook();
    const QString id = m_notebook.addEntry(
        QDate::currentDate(), QStringLiteral("欢迎使用 eDiary！"),
        QStringLiteral("<p style=\"font-size:13px;\">这是一个新的日记本，开始记录今天吧。</p>"));
    m_notebook.filePath = m_dataPath;
    m_notebook.saveToFile(m_dataPath);
    m_currentId.clear();
    m_dirty = false;
    refreshAll();
    openEntry(id, true);
    m_statusBar->setSaveState(QStringLiteral("已保存"));
    updateWindowTitle();
}

bool DiaryWindow::saveNotebook(bool showMessage) {
    if (m_dataPath.isEmpty()) return false;
    if (DiaryEntry* entry = m_notebook.findEntry(m_currentId)) {
        if (!entry->deleted && !entry->document && m_editorPane->richText()->editor() != nullptr) {
            entry->html = m_editorPane->richText()->html();
            entry->updated = QDateTime::currentDateTime();
        }
    }
    QString error;
    if (!m_notebook.saveToFile(m_dataPath, &error)) {
        showError(error);
        return false;
    }
    m_dirty = false;
    m_titleBar->setDirty(false);
    m_statusBar->setSaveState(QStringLiteral("已保存"));
    updateWindowTitle();
    updateAttachBar();
    if (showMessage) ElMessage::success(QStringLiteral("已保存"), 1400, this);
    return true;
}

void DiaryWindow::layoutChildren() {
    const int w = width();
    const int h = height();
    m_titleBar->setGeometry(0, 0, w, DiaryTitleBar::barHeight());
    m_menuBar->setGeometry(0, DiaryTitleBar::barHeight(), w, DiaryMenuBar::barHeight());
    const int bodyTop = DiaryTitleBar::barHeight() + DiaryMenuBar::barHeight();
    const int bodyH = qMax(80, h - bodyTop - DiaryStatusBar::barHeight());
    m_navRail->setGeometry(0, bodyTop, DiaryNavRail::railWidth(), bodyH);
    m_navRail->setVisible(m_railVisible);
    m_statusBar->setGeometry(0, h - DiaryStatusBar::barHeight(), w, DiaryStatusBar::barHeight());
    const int x = m_railVisible ? DiaryNavRail::railWidth() : 0;
    const bool diaryPage = m_page == QLatin1String("diary");
    m_sidebar->setVisible(diaryPage);
    m_editorPane->setVisible(diaryPage);
    m_sidebar->setGeometry(x, bodyTop, DiarySidebar::sidebarWidth(), bodyH);
    m_editorPane->setGeometry(x + DiarySidebar::sidebarWidth(), bodyTop,
                              qMax(100, w - x - DiarySidebar::sidebarWidth()), bodyH);

    const QList<QPair<QString, QWidget*>> pages = {
        {QStringLiteral("home"), m_homePage},
        {QStringLiteral("docs"), m_docsPage},
        {QStringLiteral("calendar"), m_calendarPage},
        {QStringLiteral("sync"), m_syncPage},
        {QStringLiteral("settings"), m_settingsPage},
        {QStringLiteral("account"), m_accountPage},
    };
    for (const auto& item : pages) {
        QWidget* page = item.second;
        page->setGeometry(x, bodyTop, qMax(100, w - x), bodyH);
        page->setVisible(!diaryPage && item.first == m_page);
    }
}

void DiaryWindow::resizeEvent(QResizeEvent* event) {
    QWidget::resizeEvent(event);
    layoutChildren();
}

void DiaryWindow::closeEvent(QCloseEvent* event) {
    if (m_dirty) saveNotebook(false);
    event->accept();
}

void DiaryWindow::refreshAll() {
    m_sidebar->setNotebook(&m_notebook);
    m_sidebar->tree()->refresh();
    m_sidebar->tags()->update();
    m_sidebar->calendar()->update();
    m_homePage->setNotebook(&m_notebook);
    m_homePage->setDataPath(m_dataPath);
    m_docsPage->setNotebook(&m_notebook);
    m_calendarPage->setNotebook(&m_notebook);
    m_syncPage->setDataPath(m_dataPath);
    m_accountPage->setNotebook(&m_notebook);
    m_accountPage->setDataPath(m_dataPath);
    m_settingsPage->setCurrentSkin(DiarySkin::currentName());
    updateAttachBar();
    updateStatus();
    m_titleBar->update();
    m_menuBar->update();
    m_navRail->update();
    m_sidebar->update();
    m_editorPane->update();
    m_statusBar->update();
}

void DiaryWindow::updateWindowTitle() {
    const QString file = m_dataPath.isEmpty() ? QStringLiteral("我的日记本.edf") : QFileInfo(m_dataPath).fileName();
    const QString title = QStringLiteral("eDiary - %1").arg(file);
    m_titleBar->setWindowTitleText(title);
    m_titleBar->setDirty(m_dirty);
    setWindowTitle(title);
}

void DiaryWindow::updateAttachBar() {
    const DiaryEntry* entry = m_notebook.findEntry(m_currentId);
    if (entry == nullptr) {
        m_editorPane->setAttachCounts(0, 0, 0, 0);
        m_editorPane->setTagHint(QStringLiteral("(点击添加标签)"));
        return;
    }
    const QString html = entry->html;
    const int links = 0;
    int todos = 0;
    for (const QString& line : DiaryNotebook::plainText(html).split(QLatin1Char('\n'))) {
        const QString trimmed = line.trimmed();
        if (trimmed.startsWith(QStringLiteral("☐")) || trimmed.startsWith(QStringLiteral("□"))
            || trimmed.startsWith(QStringLiteral("- [ ]"))) {
            ++todos;
        }
    }
    m_editorPane->setAttachCounts(links, 0, todos, entry->tags.size());
    m_editorPane->setTagHint(entry->tags.isEmpty() ? QStringLiteral("(点击添加标签)")
                                                   : entry->tags.join(QStringLiteral(" / ")));
}

void DiaryWindow::updateStatus() {
    if (m_editorPane == nullptr || m_editorPane->richText() == nullptr) return;
    QTextEdit* editor = m_editorPane->richText()->editor();
    if (editor == nullptr) return;
    const int words = DiaryNotebook::wordCount(editor->toHtml());
    m_statusBar->setWordCount(words);
    const QTextCursor cursor = editor->textCursor();
    m_statusBar->setLineColumn(cursor.blockNumber() + 1, cursor.positionInBlock() + 1);
    m_statusBar->setZoomPercent(m_zoom);
    m_statusBar->update();
}

void DiaryWindow::openEntry(const QString& id, bool ensureVisible) {
    const DiaryEntry* entry = m_notebook.findEntry(id);
    if (entry == nullptr) return;
    if (!m_currentId.isEmpty() && m_currentId != id && m_dirty) saveNotebook(false);
    if (m_page != QLatin1String("diary")) setPage(QStringLiteral("diary"));
    m_currentId = id;
    m_loading = true;
    m_editorPane->setEntry(entry);
    if (m_editorPane->richText()->editor() != nullptr) {
        m_editorPane->richText()->editor()->setReadOnly(entry->deleted);
    }
    m_loading = false;
    m_sidebar->setCurrentEntry(id);
    if (ensureVisible) {
        m_sidebar->calendar()->setMonth(entry->date().year(), entry->date().month());
        m_sidebar->setSelectedDate(entry->date());
        m_sidebar->tree()->ensureEntryVisible(id);
    }
    m_dirty = false;
    m_titleBar->setDirty(false);
    m_statusBar->setSaveState(entry->deleted ? QStringLiteral("已删除") : QStringLiteral("已保存"));
    updateAttachBar();
    updateStatus();
    updateWindowTitle();
}

QString DiaryWindow::createEntry(const QDate& date, const QString& title, const QString& html) {
    if (m_dirty) saveNotebook(false);
    const QString id = m_notebook.addEntry(date, title.isEmpty() ? QStringLiteral("无标题") : title, html);
    setFilterMode(DiaryTreeWidget::Mode::All);
    refreshAll();
    openEntry(id, true);
    saveNotebook(false);
    return id;
}

QDate DiaryWindow::currentEntryDate() const {
    const DiaryEntry* entry = m_notebook.findEntry(m_currentId);
    return entry != nullptr ? entry->date() : QDate::currentDate();
}

void DiaryWindow::setPage(const QString& page) {
    static const QStringList pages = {QStringLiteral("diary"), QStringLiteral("home"), QStringLiteral("docs"),
                                      QStringLiteral("calendar"), QStringLiteral("sync"), QStringLiteral("settings"),
                                      QStringLiteral("account")};
    if (!pages.contains(page)) return;
    if (m_page == QLatin1String("diary") && page != QLatin1String("diary") && m_dirty) saveNotebook(false);
    m_page = page;
    m_navRail->setSelectedPage(page);
    if (page == QLatin1String("calendar")) {
        const QDate date = currentEntryDate();
        m_calendarPage->setMonth(date.year(), date.month());
    }
    if (page == QLatin1String("settings")) {
        m_settingsPage->setCurrentSkin(DiarySkin::currentName());
        m_settingsPage->setAutoSave(m_autoSave);
        m_settingsPage->setEditorToolbar(m_editorToolbar);
    }
    layoutChildren();
    update();
}

void DiaryWindow::applySkin(const QString& name) {
    DiarySkin::apply(name);
    m_settingsPage->setCurrentSkin(DiarySkin::currentName());
    m_editorPane->richText()->setWarmPaper(m_warmPaper);
    refreshAll();
    updateWindowTitle();
}

void DiaryWindow::setAutoSaveEnabled(bool enabled) {
    m_autoSave = enabled;
    if (!enabled) m_saveTimer->stop();
    m_settingsPage->setAutoSave(enabled);
}

void DiaryWindow::setEditorToolbarVisible(bool visible) {
    m_editorToolbar = visible;
    m_editorPane->setFormatBarVisible(visible);
    m_settingsPage->setEditorToolbar(visible);
}

void DiaryWindow::setRailVisible(bool visible) {
    m_railVisible = visible;
    layoutChildren();
}

void DiaryWindow::setAlwaysOnTop(bool on) {
    m_alwaysOnTop = on;
    const bool wasVisible = isVisible();
    setWindowFlag(Qt::WindowStaysOnTopHint, on);
    if (wasVisible) show();
}

void DiaryWindow::toggleFullScreen() {
    m_fullscreen = !m_fullscreen;
    if (m_fullscreen) showFullScreen();
    else showNormal();
    layoutChildren();
}

void DiaryWindow::focusEditor() {
    if (m_editorPane == nullptr || m_editorPane->richText() == nullptr) return;
    QTextEdit* editor = m_editorPane->richText()->editor();
    if (editor == nullptr) return;
    const DiaryEntry* entry = m_notebook.findEntry(m_currentId);
    if (entry != nullptr && entry->deleted) return;
    editor->setFocus();
}

void DiaryWindow::insertHtmlAtCursor(const QString& html) {
    QTextEdit* editor = m_editorPane->richText()->editor();
    if (editor == nullptr) return;
    QTextCursor cursor = editor->textCursor();
    cursor.insertHtml(html);
    editor->setTextCursor(cursor);
    editor->setFocus();
}

void DiaryWindow::insertPlainTextAtCursor(const QString& text) {
    QTextEdit* editor = m_editorPane->richText()->editor();
    if (editor == nullptr) return;
    QTextCursor cursor = editor->textCursor();
    cursor.insertText(text);
    editor->setTextCursor(cursor);
    editor->setFocus();
}

int DiaryWindow::searchAndOpen(const QString& keyword) {
    m_searchText = keyword;
    m_sidebar->setFilterText(keyword);
    const QString trimmed = keyword.trimmed();
    if (trimmed.isEmpty()) {
        setFilterMode(DiaryTreeWidget::Mode::All);
        return 0;
    }
    setFilterMode(DiaryTreeWidget::Mode::Search, trimmed);
    const QList<const DiaryEntry*> result = m_notebook.search(trimmed);
    if (!result.isEmpty()) openEntry(result.first()->id, true);
    return result.size();
}

bool DiaryWindow::deleteCurrentEntry() {
    if (m_currentId.isEmpty()) return false;
    const QString id = m_currentId;
    if (!m_notebook.removeEntry(id)) return false;
    const QList<const DiaryEntry*> remaining = m_notebook.sortedDiaryEntries();
    refreshAll();
    if (!remaining.isEmpty()) openEntry(remaining.first()->id, true);
    else {
        m_currentId.clear();
        m_editorPane->setEntry(nullptr);
    }
    saveNotebook(false);
    return true;
}

bool DiaryWindow::renameCurrentEntry(const QString& title) {
    DiaryEntry* entry = m_notebook.findEntry(m_currentId);
    if (entry == nullptr) return false;
    const QString html = (m_editorPane->richText()->editor() != nullptr)
        ? m_editorPane->richText()->html() : entry->html;
    if (!m_notebook.updateEntry(entry->id, title, html, entry->tags, entry->starred)) return false;
    entry = m_notebook.findEntry(m_currentId);
    m_editorPane->tabBar()->setEntry(entry);
    refreshAll();
    saveNotebook(false);
    return true;
}

void DiaryWindow::onSearchTextChanged(const QString& text) {
    m_searchText = text;
    const QString trimmed = text.trimmed();
    if (trimmed.isEmpty()) setFilterMode(DiaryTreeWidget::Mode::All);
    else setFilterMode(DiaryTreeWidget::Mode::Search, trimmed);
}

void DiaryWindow::onSearchSubmitted(const QString& text) {
    m_searchText = text;
    const QString trimmed = text.trimmed();
    if (trimmed.isEmpty()) {
        setFilterMode(DiaryTreeWidget::Mode::All);
        return;
    }
    setFilterMode(DiaryTreeWidget::Mode::Search, trimmed);
    const QList<const DiaryEntry*> result = m_notebook.search(trimmed);
    if (!result.isEmpty()) openEntry(result.first()->id, true);
    else ElMessage::info(QStringLiteral("未找到匹配的日记"), 1600, this);
}

void DiaryWindow::onDateSelected(const QDate& date) {
    m_sidebar->setSelectedDate(date);
    const QList<const DiaryEntry*> entries = m_notebook.entriesForDate(date);
    if (!entries.isEmpty()) openEntry(entries.first()->id, false);
    else m_statusBar->setLeftText(QStringLiteral("该日期还没有日记"));
}

void DiaryWindow::onTagSelected(const QString& tag) {
    if (tag.isEmpty()) setFilterMode(DiaryTreeWidget::Mode::All);
    else setFilterMode(DiaryTreeWidget::Mode::Tag, tag);
}

void DiaryWindow::onEntryActivated(const QString& entryId) {
    openEntry(entryId, true);
}

void DiaryWindow::onEntryContextMenu(const QString& entryId, const QPoint& globalPos) {
    showEntryContextMenu(entryId, globalPos);
}

void DiaryWindow::onEditorTextChanged() {
    if (m_loading) return;
    const DiaryEntry* entry = m_notebook.findEntry(m_currentId);
    if (entry != nullptr && entry->deleted) return;
    m_dirty = true;
    m_titleBar->setDirty(true);
    m_statusBar->setSaveState(QStringLiteral("正在编辑..."));
    updateStatus();
    updateAttachBar();
    if (m_autoSave) m_saveTimer->start();
}

void DiaryWindow::onCursorPositionChanged() {
    updateStatus();
}

void DiaryWindow::onZoomChanged(int percent) {
    m_zoom = percent;
    m_statusBar->setZoomPercent(percent);
    updateStatus();
}

void DiaryWindow::onAutoSaveTimeout() {
    if (m_dirty) saveNotebook(false);
}

void DiaryWindow::onNavPageSelected(const QString& page) {
    setPage(page);
}

void DiaryWindow::onMoreRequested(const QPoint& globalPos) {
    showMoreMenu(globalPos);
}

void DiaryWindow::showMoreMenu(const QPoint& globalPos) {
    ElOverlayManager::instance().closeAll();
    m_moreMenu->showAt(QRect(globalPos, QSize(1, 1)));
}

void DiaryWindow::showEntryContextMenu(const QString& entryId, const QPoint& globalPos) {
    const DiaryEntry* entry = m_notebook.findEntry(entryId);
    if (entry == nullptr) return;
    m_contextEntryId = entryId;
    QList<ElDropdownItem> items;
    if (entry->deleted) {
        items.append(ElDropdownItem(QStringLiteral("恢复"), QStringLiteral("entry.restore")));
        items.append(ElDropdownItem(QStringLiteral("彻底删除"), QStringLiteral("entry.purge")));
        ElDropdownItem divider;
        divider.divided = true;
        items.append(divider);
        items.append(ElDropdownItem(QStringLiteral("导出为 HTML..."), QStringLiteral("entry.export")));
    } else {
        items.append(ElDropdownItem(QStringLiteral("打开"), QStringLiteral("entry.open")));
        items.append(ElDropdownItem(QStringLiteral("克隆文章"), QStringLiteral("entry.clone")));
        items.append(ElDropdownItem(entry->starred ? QStringLiteral("取消收藏") : QStringLiteral("收藏"),
                                    QStringLiteral("entry.star")));
        items.append(ElDropdownItem(QStringLiteral("重命名"), QStringLiteral("entry.rename")));
        items.append(ElDropdownItem(QStringLiteral("添加标签"), QStringLiteral("entry.tag")));
        items.append(ElDropdownItem(QStringLiteral("导出为 HTML..."), QStringLiteral("entry.export")));
        ElDropdownItem divider;
        divider.divided = true;
        items.append(divider);
        items.append(ElDropdownItem(QStringLiteral("删除"), QStringLiteral("entry.delete")));
    }
    ElOverlayManager::instance().closeAll();
    m_contextMenu->setItemList(items);
    m_contextMenu->showAt(QRect(globalPos, QSize(1, 1)));
}

void DiaryWindow::onEntryCommand(const QString& command) {
    const QString id = m_contextEntryId;
    if (id.isEmpty()) return;
    DiaryEntry* entry = m_notebook.findEntry(id);
    if (entry == nullptr) return;
    if (command == QLatin1String("entry.open")) {
        openEntry(id, true);
    } else if (command == QLatin1String("entry.clone")) {
        const QString cloneId = m_notebook.cloneEntry(id);
        refreshAll();
        openEntry(cloneId, true);
        saveNotebook(false);
    } else if (command == QLatin1String("entry.star")) {
        m_notebook.toggleStar(id);
        refreshAll();
        if (id == m_currentId) saveNotebook(false);
    } else if (command == QLatin1String("entry.rename")) {
        renameEntryDialog(id);
    } else if (command == QLatin1String("entry.tag")) {
        if (id != m_currentId) openEntry(id, true);
        addTagDialog();
    } else if (command == QLatin1String("entry.export")) {
        exportEntryHtmlDialog(id);
    } else if (command == QLatin1String("entry.delete")) {
        deleteEntry(id);
    } else if (command == QLatin1String("entry.restore")) {
        if (m_notebook.restoreEntry(id)) {
            setFilterMode(DiaryTreeWidget::Mode::All);
            refreshAll();
            openEntry(id, true);
            saveNotebook(false);
        }
    } else if (command == QLatin1String("entry.purge")) {
        auto* box = ElMessageBox::showConfirm(this, QStringLiteral("彻底删除"),
                                              QStringLiteral("彻底删除后无法恢复，确定继续吗？"),
                                              ElMessageType::Warning);
        connect(box, &ElMessageBox::confirmed, this, [this, id]() {
            if (m_notebook.purgeEntry(id)) {
                const QList<const DiaryEntry*> remaining = m_notebook.sortedDiaryEntries();
                refreshAll();
                if (m_currentId == id) {
                    if (!remaining.isEmpty()) openEntry(remaining.first()->id, true);
                    else {
                        m_currentId.clear();
                        m_editorPane->setEntry(nullptr);
                    }
                }
                saveNotebook(false);
            }
        });
    }
}

void DiaryWindow::deleteEntry(const QString& entryId) {
    auto* box = ElMessageBox::showConfirm(this, QStringLiteral("删除日记"),
                                          QStringLiteral("确定要将这篇日记移入回收站吗？"),
                                          ElMessageType::Warning);
    connect(box, &ElMessageBox::confirmed, this, [this, entryId]() {
        if (entryId == m_currentId) {
            deleteCurrentEntry();
        } else if (m_notebook.removeEntry(entryId)) {
            refreshAll();
            saveNotebook(false);
        }
    });
}

void DiaryWindow::renameEntryDialog(const QString& entryId) {
    DiaryEntry* entry = m_notebook.findEntry(entryId);
    if (entry == nullptr) return;
    auto* box = new ElMessageBox(QStringLiteral("重命名"), QStringLiteral("请输入新的标题："),
                                 ElMessageType::Info, this);
    box->setShowInput(true);
    box->setInputValue(entry->title);
    box->setShowCancelButton(true);
    box->setConfirmText(QStringLiteral("确定"));
    box->setCancelText(QStringLiteral("取消"));
    connect(box, &ElMessageBox::confirmed, this, [this, entryId](const QString& value) {
        const QString title = value.trimmed();
        if (title.isEmpty()) return;
        if (entryId == m_currentId) {
            renameCurrentEntry(title);
            return;
        }
        DiaryEntry* target = m_notebook.findEntry(entryId);
        if (target != nullptr && m_notebook.updateEntry(entryId, title, target->html, target->tags, target->starred)) {
            refreshAll();
            saveNotebook(false);
        }
    });
    connect(box, &ElOverlay::closed, box, &QObject::deleteLater);
    box->open(this);
}

void DiaryWindow::addTagDialog() {
    if (m_currentId.isEmpty()) return;
    auto* box = new ElMessageBox(QStringLiteral("添加标签"), QStringLiteral("输入标签名称："),
                                 ElMessageType::Info, this);
    box->setShowInput(true);
    box->setInputPlaceholder(QStringLiteral("例如：生活杂记"));
    box->setShowCancelButton(true);
    box->setConfirmText(QStringLiteral("添加"));
    box->setCancelText(QStringLiteral("取消"));
    connect(box, &ElMessageBox::confirmed, this, [this](const QString& value) {
        const QString tag = value.trimmed();
        if (tag.isEmpty() || m_currentId.isEmpty()) return;
        if (m_notebook.addTag(m_currentId, tag)) {
            if (DiaryEntry* entry = m_notebook.findEntry(m_currentId)) {
                entry->html = m_editorPane->richText()->html();
            }
            refreshAll();
            saveNotebook(false);
        }
    });
    connect(box, &ElOverlay::closed, box, &QObject::deleteLater);
    box->open(this);
}

void DiaryWindow::insertLinkDialog() {
    auto* box = new ElMessageBox(QStringLiteral("插入超链接"), QStringLiteral("输入链接地址："),
                                 ElMessageType::Info, this);
    box->setShowInput(true);
    box->setInputPlaceholder(QStringLiteral("https://"));
    box->setShowCancelButton(true);
    box->setConfirmText(QStringLiteral("插入"));
    box->setCancelText(QStringLiteral("取消"));
    connect(box, &ElMessageBox::confirmed, this, [this](const QString& value) {
        const QString url = value.trimmed();
        if (url.isEmpty()) return;
        QTextEdit* editor = m_editorPane->richText()->editor();
        if (editor == nullptr) return;
        QString text = editor->textCursor().selectedText();
        if (text.isEmpty()) text = url;
        insertHtmlAtCursor(QStringLiteral("<a href=\"%1\">%2</a>").arg(escapeHtml(url), escapeHtml(text)));
    });
    connect(box, &ElOverlay::closed, box, &QObject::deleteLater);
    box->open(this);
}

void DiaryWindow::insertImageDialog() {
    const QString dir = QFileInfo(m_dataPath).absolutePath();
    const QString path = QFileDialog::getOpenFileName(this, QStringLiteral("插入图片"), dir,
                                                      QStringLiteral("图片 (*.png *.jpg *.jpeg *.bmp *.gif)"));
    if (path.isEmpty()) return;
    const QImage image(path);
    if (image.isNull()) {
        showError(QStringLiteral("无法读取图片文件"));
        return;
    }
    QTextEdit* editor = m_editorPane->richText()->editor();
    if (editor == nullptr) return;
    const QUrl url = QUrl::fromLocalFile(path);
    editor->document()->addResource(QTextDocument::ImageResource, url, image);
    QTextImageFormat format;
    format.setName(url.toString());
    if (image.width() > 480) format.setWidth(480);
    QTextCursor cursor = editor->textCursor();
    cursor.insertImage(format);
    editor->setTextCursor(cursor);
    editor->setFocus();
}

void DiaryWindow::exportEntryHtmlDialog(const QString& entryId) {
    const DiaryEntry* entry = m_notebook.findEntry(entryId);
    if (entry == nullptr) return;
    QString safeTitle = entry->title;
    safeTitle.replace(QRegularExpression(QStringLiteral("[\\\\/:*?\"<>|]")), QStringLiteral("_"));
    const QString defaultPath = QDir(QFileInfo(m_dataPath).absolutePath()).filePath(safeTitle + QStringLiteral(".html"));
    const QString path = QFileDialog::getSaveFileName(this, QStringLiteral("导出为 HTML"), defaultPath,
                                                      QStringLiteral("HTML 文件 (*.html)"));
    if (path.isEmpty()) return;
    QString error;
    if (m_notebook.exportEntryHtml(entryId, path, &error)) ElMessage::success(QStringLiteral("导出成功"), 1600, this);
    else showError(error);
}

void DiaryWindow::showTemplateDialog() {
    auto* dialog = new ElDialog(QStringLiteral("选择模板"), this);
    dialog->setDialogWidth(380);
    auto* picker = new DiaryTemplatePicker();
    dialog->setContentWidget(picker);
    connect(picker, &DiaryTemplatePicker::templateChosen, this, [this, dialog](int index) {
        dialog->closeOverlay();
        const QString html = templateHtml(index);
        if (m_currentId.isEmpty()) {
            createEntry(QDate::currentDate(), templateName(index), html);
        } else {
            insertHtmlAtCursor(html);
        }
    });
    connect(dialog, &ElOverlay::closed, dialog, &QObject::deleteLater);
    dialog->open(this);
}

void DiaryWindow::showSkinDialog() {
    auto* dialog = new ElDialog(QStringLiteral("皮肤与主题"), this);
    dialog->setDialogWidth(380);
    auto* picker = new DiarySkinPicker();
    dialog->setContentWidget(picker);
    connect(picker, &DiarySkinPicker::skinChosen, this, [this, dialog](const QString& name) {
        dialog->closeOverlay();
        applySkin(name);
    });
    connect(dialog, &ElOverlay::closed, dialog, &QObject::deleteLater);
    dialog->open(this);
}

void DiaryWindow::setFilterMode(DiaryTreeWidget::Mode mode, const QString& value) {
    m_sidebar->setTreeMode(mode, value);
    m_sidebar->setSelectedTag(mode == DiaryTreeWidget::Mode::Tag ? value : QString());
    if (!m_currentId.isEmpty()) {
        m_sidebar->setCurrentEntry(m_currentId);
        if (mode == DiaryTreeWidget::Mode::All) m_sidebar->tree()->ensureEntryVisible(m_currentId);
    }
    m_sidebar->tree()->refresh();
}

void DiaryWindow::navigateDay(int delta) {
    const QDate target = currentEntryDate().addDays(delta);
    const QList<const DiaryEntry*> entries = m_notebook.entriesForDate(target);
    if (!entries.isEmpty()) openEntry(entries.first()->id, true);
    else createEntry(target, QStringLiteral("无标题"), QStringLiteral("<p> </p>"));
}

void DiaryWindow::newTodayEntry() {
    const QDate today = QDate::currentDate();
    const QList<const DiaryEntry*> existing = m_notebook.entriesForDate(today);
    if (!existing.isEmpty()) {
        openEntry(existing.first()->id, true);
        return;
    }
    createEntry(today, QStringLiteral("无标题"), QStringLiteral("<p> </p>"));
    focusEditor();
}

void DiaryWindow::insertTodo() {
    insertPlainTextAtCursor(QStringLiteral("☐ "));
}

void DiaryWindow::insertTable(int rows, int columns) {
    QTextEdit* editor = m_editorPane->richText()->editor();
    if (editor == nullptr) return;
    QTextCursor cursor = editor->textCursor();
    QTextTableFormat format;
    format.setBorder(0.5);
    format.setBorderStyle(QTextFrameFormat::BorderStyle_Solid);
    format.setCellPadding(4);
    format.setCellSpacing(0);
    format.setWidth(QTextLength(QTextLength::PercentageLength, 100));
    cursor.insertTable(rows, columns, format);
    editor->setTextCursor(cursor);
    editor->setFocus();
}

void DiaryWindow::applyFormat(const QString& command) {
    QTextEdit* editor = m_editorPane->richText()->editor();
    if (editor == nullptr) return;
    const DiaryEntry* entry = m_notebook.findEntry(m_currentId);
    if (entry != nullptr && entry->deleted) return;
    if (command == QLatin1String("format.bold")) {
        QTextCharFormat format = editor->currentCharFormat();
        format.setFontWeight(format.fontWeight() >= QFont::Bold ? QFont::Normal : QFont::Bold);
        editor->mergeCurrentCharFormat(format);
    } else if (command == QLatin1String("format.italic")) {
        QTextCharFormat format = editor->currentCharFormat();
        format.setFontItalic(!format.fontItalic());
        editor->mergeCurrentCharFormat(format);
    } else if (command == QLatin1String("format.underline")) {
        QTextCharFormat format = editor->currentCharFormat();
        format.setFontUnderline(!format.fontUnderline());
        editor->mergeCurrentCharFormat(format);
    } else if (command == QLatin1String("format.strike")) {
        QTextCharFormat format = editor->currentCharFormat();
        format.setFontStrikeOut(!format.fontStrikeOut());
        editor->mergeCurrentCharFormat(format);
    } else if (command == QLatin1String("format.h1") || command == QLatin1String("format.h2")
               || command == QLatin1String("format.h3") || command == QLatin1String("format.body")) {
        const int size = command == QLatin1String("format.h1") ? 20
            : (command == QLatin1String("format.h2") ? 17 : (command == QLatin1String("format.h3") ? 15 : 13));
        const int weight = command == QLatin1String("format.body") ? QFont::Normal : QFont::Bold;
        QTextCursor cursor = editor->textCursor();
        cursor.select(QTextCursor::BlockUnderCursor);
        QTextCharFormat charFormat;
        charFormat.setFontPointSize(size * 0.75);
        charFormat.setFontWeight(weight);
        cursor.mergeCharFormat(charFormat);
        QTextBlockFormat blockFormat;
        blockFormat.setTopMargin(command == QLatin1String("format.body") ? 0 : 8);
        blockFormat.setBottomMargin(command == QLatin1String("format.body") ? 0 : 4);
        cursor.mergeBlockFormat(blockFormat);
        editor->setTextCursor(cursor);
    } else if (command == QLatin1String("format.alignLeft")) {
        editor->setAlignment(Qt::AlignLeft);
    } else if (command == QLatin1String("format.alignCenter")) {
        editor->setAlignment(Qt::AlignHCenter);
    } else if (command == QLatin1String("format.alignRight")) {
        editor->setAlignment(Qt::AlignRight);
    } else if (command == QLatin1String("format.ul") || command == QLatin1String("format.ol")) {
        QTextCursor cursor = editor->textCursor();
        QTextListFormat list;
        list.setStyle(command == QLatin1String("format.ul") ? QTextListFormat::ListDisc : QTextListFormat::ListDecimal);
        cursor.createList(list);
    } else if (command == QLatin1String("format.clear")) {
        QTextCursor cursor = editor->textCursor();
        if (cursor.hasSelection()) cursor.setCharFormat(QTextCharFormat());
        else editor->setCurrentCharFormat(QTextCharFormat());
    }
    editor->setFocus();
}

void DiaryWindow::applyTableCommand(const QString& command) {
    QTextEdit* editor = m_editorPane->richText()->editor();
    if (editor == nullptr) return;
    QTextCursor cursor = editor->textCursor();
    QTextTable* table = cursor.currentTable();
    if (table == nullptr) {
        if (command == QLatin1String("table.insert")) insertTable(3, 3);
        return;
    }
    const QTextTableCell cell = table->cellAt(cursor);
    if (!cell.isValid()) return;
    const int row = cell.row();
    const int column = cell.column();
    if (command == QLatin1String("table.rowBefore")) table->insertRows(row, 1);
    else if (command == QLatin1String("table.rowAfter")) table->insertRows(row + 1, 1);
    else if (command == QLatin1String("table.rowDelete")) table->removeRows(row, 1);
    else if (command == QLatin1String("table.colBefore")) table->insertColumns(column, 1);
    else if (command == QLatin1String("table.colAfter")) table->insertColumns(column + 1, 1);
    else if (command == QLatin1String("table.colDelete")) table->removeColumns(column, 1);
    editor->setFocus();
}

void DiaryWindow::applyPaperStyle() {
    m_editorPane->richText()->setWarmPaper(m_warmPaper);
}

void DiaryWindow::showInfo(const QString& title, const QString& message) {
    ElMessageBox::showAlert(this, title, message, ElMessageType::Info);
}

void DiaryWindow::showError(const QString& message) {
    ElMessage::error(message, 3000, this);
}

void DiaryWindow::handleCommand(const QString& command) {
    QTextEdit* editor = m_editorPane->richText()->editor();
    const QString dir = QFileInfo(m_dataPath).absolutePath();
    if (command == QLatin1String("file.save")) {
        saveNotebook(true);
    } else if (command == QLatin1String("file.saveAs")) {
        const QString path = QFileDialog::getSaveFileName(this, QStringLiteral("另存为"), m_dataPath,
                                                          QStringLiteral("eDiary 日记本 (*.edf)"));
        if (!path.isEmpty()) {
            const QString old = m_dataPath;
            m_dataPath = path;
            if (saveNotebook(true)) updateWindowTitle();
            else m_dataPath = old;
        }
    } else if (command == QLatin1String("file.open")) {
        const QString path = QFileDialog::getOpenFileName(this, QStringLiteral("打开日记本"), dir,
                                                          QStringLiteral("eDiary 日记本 (*.edf)"));
        if (!path.isEmpty()) loadNotebook(path, false);
    } else if (command == QLatin1String("file.newNotebook")) {
        createNewNotebook();
    } else if (command == QLatin1String("file.import")) {
        const QString path = QFileDialog::getOpenFileName(this, QStringLiteral("导入"), dir,
                                                          QStringLiteral("文本 / HTML (*.txt *.md *.html *.htm)"));
        if (path.isEmpty()) return;
        const QString text = readTextFile(path);
        const QString suffix = QFileInfo(path).suffix().toLower();
        const QString html = (suffix == QLatin1String("html") || suffix == QLatin1String("htm"))
            ? text
            : QStringLiteral("<p style=\"font-size:13px;\">%1</p>").arg(escapeHtml(text).replace(QLatin1Char('\n'), QStringLiteral("<br/>")));
        createEntry(QDate::currentDate(), QFileInfo(path).completeBaseName(), html);
    } else if (command == QLatin1String("file.exportHtml") || command == QLatin1String("file.exportTxt")) {
        const bool html = command == QLatin1String("file.exportHtml");
        const QString path = QFileDialog::getSaveFileName(
            this, html ? QStringLiteral("导出为 HTML") : QStringLiteral("导出为纯文本"),
            QDir(dir).filePath(m_notebook.name + (html ? QStringLiteral(".html") : QStringLiteral(".txt"))),
            html ? QStringLiteral("HTML 文件 (*.html)") : QStringLiteral("文本文件 (*.txt)"));
        if (path.isEmpty()) return;
        QString error;
        if (writeTextFile(path, html ? m_notebook.exportHtml() : m_notebook.exportTxt(), &error)) {
            ElMessage::success(QStringLiteral("导出成功"), 1600, this);
        } else {
            showError(error);
        }
    } else if (command == QLatin1String("file.exit")) {
        close();
    } else if (command.startsWith(QLatin1String("edit."))) {
        if (editor == nullptr) return;
        if (command == QLatin1String("edit.undo")) editor->undo();
        else if (command == QLatin1String("edit.redo")) editor->redo();
        else if (command == QLatin1String("edit.cut")) editor->cut();
        else if (command == QLatin1String("edit.copy")) editor->copy();
        else if (command == QLatin1String("edit.paste")) editor->paste();
        else if (command == QLatin1String("edit.selectAll")) editor->selectAll();
        else if (command == QLatin1String("edit.delete")) {
            QTextCursor cursor = editor->textCursor();
            if (cursor.hasSelection()) cursor.removeSelectedText();
            else cursor.deleteChar();
            editor->setTextCursor(cursor);
        } else if (command == QLatin1String("edit.find")) {
            auto* box = new ElMessageBox(QStringLiteral("查找"), QStringLiteral("输入要查找的内容："),
                                         ElMessageType::Info, this);
            box->setShowInput(true);
            box->setShowCancelButton(true);
            box->setConfirmText(QStringLiteral("查找"));
            box->setCancelText(QStringLiteral("取消"));
            connect(box, &ElMessageBox::confirmed, this, [this](const QString& value) {
                QTextEdit* ed = m_editorPane->richText()->editor();
                if (ed == nullptr || value.isEmpty()) return;
                if (!ed->find(value)) ElMessage::info(QStringLiteral("未找到：%1").arg(value), 1500, this);
            });
            connect(box, &ElOverlay::closed, box, &QObject::deleteLater);
            box->open(this);
        }
    } else if (command == QLatin1String("view.rail")) {
        setRailVisible(!m_railVisible);
    } else if (command == QLatin1String("view.calendar")) {
        m_showCalendar = !m_showCalendar;
        m_sidebar->setSectionsVisible(m_showCalendar, m_showTags, m_showTree);
    } else if (command == QLatin1String("view.tags")) {
        m_showTags = !m_showTags;
        m_sidebar->setSectionsVisible(m_showCalendar, m_showTags, m_showTree);
    } else if (command == QLatin1String("view.tree")) {
        m_showTree = !m_showTree;
        m_sidebar->setSectionsVisible(m_showCalendar, m_showTags, m_showTree);
    } else if (command == QLatin1String("view.toolbar")) {
        setEditorToolbarVisible(!m_editorToolbar);
    } else if (command == QLatin1String("view.fullscreen")) {
        toggleFullScreen();
    } else if (command == QLatin1String("view.top")) {
        setAlwaysOnTop(!m_alwaysOnTop);
    } else if (command == QLatin1String("view.dark")) {
        applySkin(DiarySkin::currentName() == QLatin1String("Dark") ? QStringLiteral("Default") : QStringLiteral("Dark"));
    } else if (command == QLatin1String("diary.new")) {
        createEntry(QDate::currentDate(), QStringLiteral("无标题"), QStringLiteral("<p> </p>"));
        focusEditor();
    } else if (command == QLatin1String("diary.today")) {
        newTodayEntry();
    } else if (command == QLatin1String("diary.clone")) {
        if (m_currentId.isEmpty()) return;
        if (m_dirty) saveNotebook(false);
        const QString id = m_notebook.cloneEntry(m_currentId);
        refreshAll();
        openEntry(id, true);
        saveNotebook(false);
    } else if (command == QLatin1String("diary.delete")) {
        if (!m_currentId.isEmpty()) deleteEntry(m_currentId);
    } else if (command == QLatin1String("diary.timeline")) {
        QString text;
        for (int year : m_notebook.years()) {
            text += QStringLiteral("%1年（%2 篇）\n").arg(year).arg(m_notebook.countForYear(year));
            for (int month : m_notebook.months(year)) {
                const QList<const DiaryEntry*> entries = m_notebook.entriesForMonth(year, month);
                text += QStringLiteral("  %1月：%2 篇\n").arg(month).arg(entries.size());
            }
        }
        showInfo(QStringLiteral("日记时光轴"), text.isEmpty() ? QStringLiteral("暂无日记") : text);
    } else if (command == QLatin1String("diary.pastToday")) {
        const QDate today = QDate::currentDate();
        QString text;
        for (const DiaryEntry* entry : m_notebook.sortedDiaryEntries()) {
            if (entry->date().month() == today.month() && entry->date().day() == today.day()
                && entry->date().year() != today.year()) {
                text += QStringLiteral("%1  %2\n").arg(entry->date().toString(QStringLiteral("yyyy年MM月dd日")), entry->title);
            }
        }
        showInfo(QStringLiteral("往年今日"), text.isEmpty() ? QStringLiteral("往年今天还没有日记。") : text);
    } else if (command == QLatin1String("insert.datetime")) {
        insertPlainTextAtCursor(QDateTime::currentDateTime().toString(QStringLiteral("yyyy-MM-dd HH:mm")));
    } else if (command == QLatin1String("insert.image")) {
        insertImageDialog();
    } else if (command == QLatin1String("insert.link")) {
        insertLinkDialog();
    } else if (command == QLatin1String("insert.todo")) {
        insertTodo();
    } else if (command == QLatin1String("insert.divider")) {
        insertHtmlAtCursor(QStringLiteral("<hr/>"));
    } else if (command == QLatin1String("insert.table")) {
        insertTable(3, 3);
    } else if (command == QLatin1String("attach.add")) {
        const QString path = QFileDialog::getOpenFileName(this, QStringLiteral("插入附件"), dir);
        if (!path.isEmpty()) insertPlainTextAtCursor(QStringLiteral(" [附件] %1 ").arg(QFileInfo(path).fileName()));
    } else if (command == QLatin1String("attach.manage")) {
        showInfo(QStringLiteral("附件管理"), QStringLiteral("当前日记暂无附件。\n可通过“附件 -> 插入附件”添加。"));
    } else if (command.startsWith(QLatin1String("format."))) {
        applyFormat(command);
    } else if (command.startsWith(QLatin1String("table."))) {
        applyTableCommand(command);
    } else if (command == QLatin1String("fav.toggle")) {
        if (m_currentId.isEmpty()) return;
        m_notebook.toggleStar(m_currentId);
        refreshAll();
        saveNotebook(false);
    } else if (command == QLatin1String("fav.list")) {
        QString text;
        for (const DiaryEntry* entry : m_notebook.starredEntries()) {
            text += QStringLiteral("%1  %2\n").arg(entry->date().toString(QStringLiteral("yyyy-MM-dd")), entry->title);
        }
        showInfo(QStringLiteral("收藏"), text.isEmpty() ? QStringLiteral("暂无收藏日记。") : text);
    } else if (command == QLatin1String("tools.wordCount")) {
        if (editor == nullptr) return;
        const QString plain = editor->toPlainText();
        const int words = DiaryNotebook::wordCount(editor->toHtml());
        const int paragraphs = editor->document()->blockCount();
        showInfo(QStringLiteral("字数统计"),
                 QStringLiteral("字数：%1\n字符数（含标点）：%2\n段落数：%3")
                     .arg(words).arg(plain.size()).arg(paragraphs));
    } else if (command == QLatin1String("tools.todoSummary")) {
        QString text;
        int count = 0;
        for (const DiaryEntry* entry : m_notebook.sortedDiaryEntries()) {
            for (const QString& line : DiaryNotebook::plainText(entry->html).split(QLatin1Char('\n'))) {
                const QString trimmed = line.trimmed();
                if (trimmed.startsWith(QStringLiteral("☐")) || trimmed.startsWith(QStringLiteral("□"))
                    || trimmed.startsWith(QStringLiteral("- [ ]"))) {
                    text += QStringLiteral("%1  %2\n").arg(entry->date().toString(QStringLiteral("yyyy-MM-dd")), trimmed);
                    ++count;
                }
            }
        }
        showInfo(QStringLiteral("待办汇总"), text.isEmpty() ? QStringLiteral("暂无待办事项。") : text);
    } else if (command == QLatin1String("tools.templates")) {
        showTemplateDialog();
    } else if (command == QLatin1String("tools.skins")) {
        showSkinDialog();
    } else if (command == QLatin1String("tools.settings")) {
        setPage(QStringLiteral("settings"));
    } else if (command == QLatin1String("help.help")) {
        showInfo(QStringLiteral("使用帮助"),
                 QStringLiteral("ElDiary 复刻 eDiary 4.4.4 的主要操作：\n"
                                "• 左侧目录树按年 / 月 / 日浏览日记，右键可重命名、删除、克隆、收藏。\n"
                                "• 日历显示有日记的日期，点击可跳转；标签可筛选日记。\n"
                                "• 编辑区支持富文本格式、待办、表格、图片与超链接。\n"
                                "• Ctrl+S 保存，Ctrl+N 新建，Ctrl+B / I / U 设置格式，F11 全屏。"));
    } else if (command == QLatin1String("help.about")) {
        showInfo(QStringLiteral("关于 eDiary"),
                 QStringLiteral("ElDiary 1.0\n基于 ElPlus.QtCpp（Qt 6 / C++17）构建\n"
                                "1:1 复刻 eDiary 4.4.4 界面与核心功能\n本地存储优先，数据文件：我的日记本.edf"));
    } else if (command == QLatin1String("member")) {
        showInfo(QStringLiteral("会员服务"), QStringLiteral("本地版无需会员，所有数据保存在本地 .edf 文件。"));
    }
}

void DiaryWindow::keyPressEvent(QKeyEvent* event) {
    if (event->key() == Qt::Key_F11) {
        toggleFullScreen();
        event->accept();
        return;
    }
    if (event->key() == Qt::Key_Escape && m_fullscreen) {
        toggleFullScreen();
        event->accept();
        return;
    }
    QWidget::keyPressEvent(event);
}

bool DiaryWindow::eventFilter(QObject* watched, QEvent* event) {
    if (event->type() == QEvent::KeyPress) {
        auto* key = static_cast<QKeyEvent*>(event);
        const bool editorTarget = m_editorPane != nullptr && m_editorPane->richText() != nullptr
            && m_editorPane->richText()->editor() != nullptr
            && (watched == m_editorPane->richText()->editor()
                || watched == m_editorPane->richText()->editor()->viewport());
        if (key->modifiers() & Qt::ControlModifier) {
            if (key->key() == Qt::Key_S) { handleCommand(QStringLiteral("file.save")); return true; }
            if (key->key() == Qt::Key_N) { handleCommand(QStringLiteral("diary.new")); return true; }
            if (key->key() == Qt::Key_F) {
                m_sidebar->searchBox()->setFocus();
                return true;
            }
            if (editorTarget) {
                if (key->key() == Qt::Key_B) { applyFormat(QStringLiteral("format.bold")); return true; }
                if (key->key() == Qt::Key_I) { applyFormat(QStringLiteral("format.italic")); return true; }
                if (key->key() == Qt::Key_U) { applyFormat(QStringLiteral("format.underline")); return true; }
            }
        }
        if (key->key() == Qt::Key_F11) { toggleFullScreen(); return true; }
        if (key->key() == Qt::Key_Escape && m_fullscreen) { toggleFullScreen(); return true; }
    }
    return QWidget::eventFilter(watched, event);
}

} // namespace DiaryUi
