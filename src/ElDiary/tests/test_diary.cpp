#include "DiaryChinese.h"
#include "DiaryDialogs.h"
#include "DiaryExtras.h"
#include "DiaryLunar.h"
#include "DiaryModel.h"
#include "DiaryPages.h"
#include "DiarySkin.h"
#include "DiaryTools.h"
#include "DiaryWidgets.h"
#include "DiaryWindow.h"

#include <ElPlus/ElOverlay.h>
#include <ElPlus/ElTheme.h>

#include <QApplication>
#include <QClipboard>
#include <QDir>
#include <QDirIterator>
#include <QFile>
#include <QFileInfo>
#include <QImage>
#include <QJsonArray>
#include <QJsonDocument>
#include <QJsonObject>
#include <QProcess>
#include <QPlainTextEdit>
#include <QSignalSpy>
#include <QTemporaryDir>
#include <QTextBlock>
#include <QTextBlockFormat>
#include <QTextCharFormat>
#include <QTextEdit>
#include <QTextFragment>
#include <QTextLayout>
#include <QTextTable>
#include <QtTest>

using namespace DiaryUi;

class TestDiary : public QObject {
    Q_OBJECT
private slots:
    void initTestCase();
    void init();
    void sampleNotebookCounts();
    void serializeAndFileRoundTrip();
    void entryCrudAndRecycleBin();
    void searchTagsAndExports();
    void skinPaletteAndThemeMapping();
    void calendarAndTreeWidgets();
    void dialogPickers();
    void windowLoadsSampleAndLayout();
    void windowEntryOperationsAndSave();
    void windowSearchPagesAndSkins();
    void windowFormattingTemplatesAndCommands();
    void modelEncryptionAndPassword();
    void modelAttachmentsAndMemos();
    void modelMarkdownAndStats();
    void modelBackupMergeSplitImportExport();
    void secondaryDialogs();
    void windowAdvancedFeatures();
    void windowEditorPowerFeatures();
    void editorCommercialFeatures();
    void lunarChineseAndWidgets();
    void windowExtrasPersistenceAndTools();
    void mcpServerReadsAndWritesEdf();
};

void TestDiary::initTestCase() {
    QVERIFY(qApp != nullptr);
}

void TestDiary::init() {
    DiarySkin::apply(QStringLiteral("Default"));
}

void TestDiary::sampleNotebookCounts() {
    const DiaryNotebook notebook = DiaryNotebook::createSample();
    QCOMPARE(notebook.totalCount(), 32);
    const QList<int> expectedYears = {2023, 2024, 2025, 2026};
    QCOMPARE(notebook.years(), expectedYears);
    QCOMPARE(notebook.countForYear(2023), 19);
    QCOMPARE(notebook.countForYear(2024), 4);
    QCOMPARE(notebook.countForYear(2025), 7);
    QCOMPARE(notebook.countForYear(2026), 2);
    const QList<int> expectedMonths = {1, 7, 8, 9, 10};
    QCOMPARE(notebook.months(2023), expectedMonths);
    QCOMPARE(notebook.tagCount(QStringLiteral("生活杂记")), 1);
    QCOMPARE(notebook.tagCount(QStringLiteral("工作笔记")), 0);
    QCOMPARE(notebook.deletedCount(), 0);
    QVERIFY(!notebook.starredEntries().isEmpty());

    const DiaryEntry* welcome = nullptr;
    for (const DiaryEntry& entry : notebook.entries) {
        if (entry.title == QStringLiteral("欢迎使用 eDiary！")) welcome = &entry;
    }
    QVERIFY(welcome != nullptr);
    QCOMPARE(welcome->date(), QDate(2023, 1, 1));
    QVERIFY(welcome->html.contains(QStringLiteral("软件特点")));
    QVERIFY(notebook.countForDate(QDate(2023, 1, 1)) == 1);
    QCOMPARE(notebook.entriesForDate(QDate(2023, 1, 1)).size(), 1);
}

void TestDiary::serializeAndFileRoundTrip() {
    DiaryNotebook notebook = DiaryNotebook::createSample();
    notebook.name = QStringLiteral("测试日记本");
    const QString serialized = DiaryNotebook::serialize(notebook);
    QVERIFY(serialized.startsWith(QStringLiteral("ELDIARY-EDF 1\n")));

    DiaryNotebook parsed;
    QString error;
    QVERIFY2(DiaryNotebook::deserialize(serialized, &parsed, &error), qPrintable(error));
    QCOMPARE(parsed.name, notebook.name);
    QCOMPARE(parsed.entries.size(), notebook.entries.size());
    QCOMPARE(parsed.entries.first().title, notebook.entries.first().title);
    QCOMPARE(parsed.entries.first().html, notebook.entries.first().html);
    QCOMPARE(parsed.tagDefinitions, notebook.tagDefinitions);

    QTemporaryDir dir;
    QVERIFY(dir.isValid());
    const QString path = QDir(dir.path()).filePath(QStringLiteral("我的日记本.db"));
    QVERIFY2(notebook.saveToFile(path, &error), qPrintable(error));
    {
        QFile databaseFile(path);
        QVERIFY(databaseFile.open(QIODevice::ReadOnly));
        QVERIFY(databaseFile.read(16).startsWith("SQLite format 3"));
    }
    DiaryNotebook loaded;
    QVERIFY2(DiaryNotebook::loadFromFile(path, &loaded, &error), qPrintable(error));
    QCOMPARE(loaded.entries.size(), notebook.entries.size());
    QCOMPARE(loaded.entries.first().title, notebook.entries.first().title);
    QCOMPARE(loaded.entries.first().tags, notebook.entries.first().tags);

    // 兼容读取旧版 ELDIARY-EDF 文本格式。
    const QString legacyPath = QDir(dir.path()).filePath(QStringLiteral("legacy.edf"));
    {
        QFile legacyFile(legacyPath);
        QVERIFY(legacyFile.open(QIODevice::WriteOnly));
        legacyFile.write(DiaryNotebook::serialize(notebook).toUtf8());
    }
    DiaryNotebook legacyLoaded;
    QVERIFY2(DiaryNotebook::loadFromFile(legacyPath, &legacyLoaded, &error), qPrintable(error));
    QCOMPARE(legacyLoaded.entries.size(), notebook.entries.size());

    DiaryNotebook broken;
    QVERIFY(!DiaryNotebook::deserialize(QStringLiteral("not json"), &broken, &error));
    QVERIFY(!error.isEmpty());
    QVERIFY(!DiaryNotebook::loadFromFile(QDir(dir.path()).filePath(QStringLiteral("missing.db")), &broken, &error));
}

void TestDiary::entryCrudAndRecycleBin() {
    DiaryNotebook notebook;
    const QString id = notebook.addEntry(QDate(2025, 6, 1), QStringLiteral("第一篇"),
                                         QStringLiteral("<p>正文 alpha</p>"));
    QCOMPARE(notebook.totalCount(), 1);
    QCOMPARE(notebook.findEntry(id)->title, QStringLiteral("第一篇"));

    QVERIFY(notebook.updateEntry(id, QStringLiteral("改名"), QStringLiteral("<p>正文 beta</p>"),
                                 {QStringLiteral("工作笔记")}, true));
    QCOMPARE(notebook.findEntry(id)->title, QStringLiteral("改名"));
    QCOMPARE(notebook.tagCount(QStringLiteral("工作笔记")), 1);
    QVERIFY(notebook.findEntry(id)->starred);
    QVERIFY(notebook.addTag(id, QStringLiteral("新标签")));
    QCOMPARE(notebook.findEntry(id)->tags.size(), 2);
    QVERIFY(notebook.tagDefinitions.contains(QStringLiteral("新标签")));

    const QString cloneId = notebook.cloneEntry(id);
    QVERIFY(!cloneId.isEmpty());
    QCOMPARE(notebook.totalCount(), 2);
    QVERIFY(notebook.findEntry(cloneId)->title.endsWith(QStringLiteral(" - 副本")));
    QVERIFY(!notebook.findEntry(cloneId)->starred);

    QVERIFY(notebook.toggleStar(id));
    QVERIFY(!notebook.findEntry(id)->starred);

    QVERIFY(notebook.removeEntry(id));
    QCOMPARE(notebook.deletedCount(), 1);
    QCOMPARE(notebook.totalCount(), 1);
    QVERIFY(!notebook.removeEntry(id));
    QVERIFY(notebook.restoreEntry(id));
    QCOMPARE(notebook.deletedCount(), 0);
    QVERIFY(notebook.purgeEntry(cloneId));
    QCOMPARE(notebook.totalCount(), 1);
    QVERIFY(!notebook.purgeEntry(QStringLiteral("missing")));
}

void TestDiary::searchTagsAndExports() {
    DiaryNotebook notebook;
    const QString a = notebook.addEntry(QDate(2024, 1, 2), QStringLiteral("Alpha 日记"),
                                        QStringLiteral("<p>hello beta</p>"));
    const QString b = notebook.addEntry(QDate(2024, 2, 3), QStringLiteral("Gamma 笔记"),
                                        QStringLiteral("<p>delta</p>"));
    QVERIFY(notebook.addTag(b, QStringLiteral("工作笔记")));
    Q_UNUSED(a);

    QCOMPARE(notebook.search(QStringLiteral("alpha")).size(), 1);
    QCOMPARE(notebook.search(QStringLiteral("alpha beta")).size(), 1);
    QCOMPARE(notebook.search(QStringLiteral("alpha delta")).size(), 0);
    QCOMPARE(notebook.search(QStringLiteral("alpha | gamma")).size(), 2);
    QCOMPARE(notebook.search(QStringLiteral("工作笔记")).size(), 1);
    QCOMPARE(notebook.entriesForTag(QStringLiteral("工作笔记")).size(), 1);
    QCOMPARE(notebook.entriesForTag(QStringLiteral("不存在")).size(), 0);

    QCOMPARE(DiaryNotebook::plainText(QStringLiteral("<p>你好<b>世界</b></p>")), QStringLiteral("你好世界"));
    QCOMPARE(DiaryNotebook::wordCount(QStringLiteral("<p>你好 world</p>")), 3);
    QVERIFY(notebook.exportHtml().contains(QStringLiteral("Alpha 日记")));
    QVERIFY(notebook.exportTxt().contains(QStringLiteral("Gamma 笔记")));

    QTemporaryDir dir;
    QVERIFY(dir.isValid());
    const QString path = QDir(dir.path()).filePath(QStringLiteral("entry.html"));
    QString error;
    QVERIFY2(notebook.exportEntryHtml(a, path, &error), qPrintable(error));
    QFile file(path);
    QVERIFY(file.open(QIODevice::ReadOnly));
    QVERIFY(QString::fromUtf8(file.readAll()).contains(QStringLiteral("Alpha 日记")));
}

void TestDiary::skinPaletteAndThemeMapping() {
    QCOMPARE(DiarySkin::names().size(), 6);
    const DiarySkinColors defaults = DiarySkin::colors(QStringLiteral("Default"));
    QCOMPARE(defaults.titleTop, QColor(0xA4, 0xB1, 0xEF));
    QCOMPARE(defaults.railBg, QColor(0x00, 0x66, 0x99));
    QCOMPARE(defaults.panelBg, QColor(0xD7, 0xE3, 0xF4));
    QVERIFY(DiarySkin::colors(QStringLiteral("Dark")).pageBg != defaults.pageBg);
    QVERIFY(DiarySkin::colors(QStringLiteral("Warm")).panelBg != defaults.panelBg);
    QVERIFY(DiarySkin::colors(QStringLiteral("Win98")).titleTop != defaults.titleTop);
    QCOMPARE(DiarySkin::colors(QStringLiteral("Unknown")).titleTop, defaults.titleTop);

    DiarySkin::apply(QStringLiteral("Dark"));
    QCOMPARE(DiarySkin::currentName(), QStringLiteral("Dark"));
    QCOMPARE(ElPlus::ElTheme::mode(), ElPlus::ElThemeMode::Dark);
    DiarySkin::apply(QStringLiteral("Warm"));
    QCOMPARE(DiarySkin::currentName(), QStringLiteral("Warm"));
    QCOMPARE(ElPlus::ElTheme::mode(), ElPlus::ElThemeMode::Light);
    DiarySkin::apply(QStringLiteral("Default"));
    QCOMPARE(DiarySkin::currentName(), QStringLiteral("Default"));
    for (const QString& name : DiarySkin::names()) {
        QVERIFY(!DiarySkin::mappedTheme(name).isEmpty());
        QVERIFY(!DiarySkin::displayName(name).isEmpty());
    }
}

void TestDiary::calendarAndTreeWidgets() {
    DiaryNotebook notebook = DiaryNotebook::createSample();

    DiaryCalendarWidget calendar;
    calendar.setNotebook(&notebook);
    calendar.resize(182, 134);
    calendar.setMonth(2023, 1);
    calendar.setSelectedDate(QDate(2023, 1, 1));
    QSignalSpy dateSpy(&calendar, &DiaryCalendarWidget::dateSelected);
    QSignalSpy monthSpy(&calendar, &DiaryCalendarWidget::monthChanged);
    // 2023-01-01 为周日，位于第一行第一列。
    QTest::mouseClick(&calendar, Qt::LeftButton, Qt::NoModifier, QPoint(13, 46));
    QCOMPARE(dateSpy.count(), 1);
    QCOMPARE(dateSpy.first().at(0).toDate(), QDate(2023, 1, 1));
    QTest::mouseClick(&calendar, Qt::LeftButton, Qt::NoModifier, QPoint(170, 10));
    QCOMPARE(monthSpy.count(), 1);
    QCOMPARE(monthSpy.first().at(0).toInt(), 2023);
    QCOMPARE(monthSpy.first().at(1).toInt(), 2);
    QCOMPARE(calendar.month(), 2);
    QVERIFY(calendar.dateAt(QPoint(13, 46)).isValid());

    DiaryTagListWidget tags;
    tags.setNotebook(&notebook);
    tags.resize(182, 90);
    QSignalSpy tagSpy(&tags, &DiaryTagListWidget::tagSelected);
    QTest::mouseClick(&tags, Qt::LeftButton, Qt::NoModifier, QPoint(60, 63));
    QCOMPARE(tagSpy.count(), 1);
    QCOMPARE(tagSpy.first().at(0).toString(), QStringLiteral("生活杂记"));
    QTest::mouseClick(&tags, Qt::LeftButton, Qt::NoModifier, QPoint(60, 27));
    QCOMPARE(tagSpy.count(), 2);
    QCOMPARE(tagSpy.at(1).at(0).toString(), QString());

    DiaryTreeWidget tree;
    tree.setNotebook(&notebook);
    tree.resize(182, 364);
    QString welcomeId;
    for (const DiaryEntry& entry : notebook.entries) {
        if (entry.title == QStringLiteral("欢迎使用 eDiary！")) welcomeId = entry.id;
    }
    QVERIFY(!welcomeId.isEmpty());
    tree.setMode(DiaryTreeWidget::Mode::All);
    tree.ensureEntryVisible(welcomeId);
    QVERIFY(tree.rowCount() >= 10);
    QCOMPARE(tree.entryAt(QPoint(80, 3 * 18 + 5)), welcomeId);
    QSignalSpy entrySpy(&tree, &DiaryTreeWidget::entryActivated);
    QTest::mouseClick(&tree, Qt::LeftButton, Qt::NoModifier, QPoint(80, 3 * 18 + 5));
    QCOMPARE(entrySpy.count(), 1);
    QCOMPARE(entrySpy.first().at(0).toString(), welcomeId);

    tree.setMode(DiaryTreeWidget::Mode::Search, QStringLiteral("项目"));
    QVERIFY(tree.rowCount() >= 2);
    tree.setMode(DiaryTreeWidget::Mode::Tag, QStringLiteral("生活杂记"));
    QVERIFY(tree.entryAt(QPoint(80, 2 * 18 + 5)).size() > 0);
    tree.setMode(DiaryTreeWidget::Mode::Recycle);
    QCOMPARE(tree.rowCount(), 3);
}

void TestDiary::dialogPickers() {
    DiaryTemplatePicker templates;
    templates.resize(340, 240);
    QCOMPARE(templates.templates().size(), 10);
    QSignalSpy templateSpy(&templates, &DiaryTemplatePicker::templateChosen);
    QTest::mouseClick(&templates, Qt::LeftButton, Qt::NoModifier, QPoint(60, 8 + 42 + 19));
    QCOMPARE(templateSpy.count(), 1);
    QCOMPARE(templateSpy.first().at(0).toInt(), 1);
    QVERIFY(templateHtml(1).contains(QStringLiteral("工作日志")));
    QCOMPARE(templateName(2), QStringLiteral("旅行日记"));

    DiarySkinPicker skins;
    skins.resize(340, 250);
    QSignalSpy skinSpy(&skins, &DiarySkinPicker::skinChosen);
    QTest::mouseClick(&skins, Qt::LeftButton, Qt::NoModifier, QPoint(60, 8 + 2 * 38 + 17));
    QCOMPARE(skinSpy.count(), 1);
    QCOMPARE(skinSpy.first().at(0).toString(), QStringLiteral("Warm"));
}

void TestDiary::windowLoadsSampleAndLayout() {
    QTemporaryDir dir;
    QVERIFY(dir.isValid());
    const QString path = QDir(dir.path()).filePath(QStringLiteral("我的日记本.db"));

    DiaryWindow window;
    QVERIFY(window.loadNotebook(path, true));
    window.resize(1090, 750);
    window.show();
    QTest::qWait(20);
    qApp->processEvents();

    QCOMPARE(window.notebook().totalCount(), 32);
    QVERIFY(QFile::exists(path));
    QCOMPARE(window.currentPage(), QStringLiteral("diary"));
    QVERIFY(window.titleBar()->windowTitleText().contains(QStringLiteral("我的日记本.db")));
    QVERIFY(!window.currentEntryId().isEmpty());
    const DiaryEntry* current = window.notebook().findEntry(window.currentEntryId());
    QVERIFY(current != nullptr);
    QCOMPARE(current->title, QStringLiteral("欢迎使用 eDiary！"));
    QVERIFY(window.statusBar()->wordCount() > 300);
    QCOMPARE(window.sidebar()->calendar()->year(), 2023);
    QCOMPARE(window.sidebar()->calendar()->month(), 1);
    QVERIFY(window.sidebar()->tree()->rowCount() >= 10);
    QVERIFY(window.editorPane()->richText()->html().contains(QStringLiteral("欢迎使用 eDiary")));

    QCOMPARE(window.titleBar()->height(), 28);
    QCOMPARE(window.menuBar()->y(), 28);
    QCOMPARE(window.menuBar()->height(), 22);
    QCOMPARE(window.navRail()->x(), 0);
    QCOMPARE(window.navRail()->width(), 48);
    QCOMPARE(window.sidebar()->x(), 48);
    QCOMPARE(window.sidebar()->width(), 190);
    QCOMPARE(window.editorPane()->x(), 238);
    QCOMPARE(window.statusBar()->y(), 722);
    QCOMPARE(window.statusBar()->height(), 28);
    QCOMPARE(window.menuBar()->menuTitles().size(), 11);
    window.close();
}

void TestDiary::windowEntryOperationsAndSave() {
    QTemporaryDir dir;
    QVERIFY(dir.isValid());
    const QString path = QDir(dir.path()).filePath(QStringLiteral("我的日记本.db"));

    DiaryWindow window;
    QVERIFY(window.loadNotebook(path, true));
    window.resize(1090, 750);
    window.show();
    QTest::qWait(20);
    qApp->processEvents();

    const QString newId = window.createEntry(QDate(2024, 6, 1), QStringLiteral("测试日记"),
                                             QStringLiteral("<p>hello</p>"));
    QVERIFY(!newId.isEmpty());
    QCOMPARE(window.notebook().totalCount(), 33);
    QCOMPARE(window.currentEntryId(), newId);
    QVERIFY(window.editorPane()->richText()->html().contains(QStringLiteral("hello")));

    QTextEdit* editor = window.editorPane()->richText()->editor();
    QVERIFY(editor != nullptr);
    QTextCursor cursor = editor->textCursor();
    cursor.movePosition(QTextCursor::End);
    cursor.insertText(QStringLiteral(" 追加内容"));
    editor->setTextCursor(cursor);
    QTest::qWait(10);
    QVERIFY(window.isDirty());
    QVERIFY(window.saveNotebook(false));
    QVERIFY(!window.isDirty());

    DiaryNotebook reloaded;
    QString error;
    QVERIFY2(DiaryNotebook::loadFromFile(path, &reloaded, &error), qPrintable(error));
    const DiaryEntry* saved = reloaded.findEntry(newId);
    QVERIFY(saved != nullptr);
    QVERIFY(saved->html.contains(QStringLiteral("追加内容")));

    QVERIFY(window.renameCurrentEntry(QStringLiteral("新的标题")));
    QCOMPARE(window.notebook().findEntry(newId)->title, QStringLiteral("新的标题"));
    QVERIFY(window.deleteCurrentEntry());
    QCOMPARE(window.notebook().deletedCount(), 1);
    QCOMPARE(window.notebook().totalCount(), 32);
    QVERIFY(window.currentEntryId() != newId);
    QVERIFY(!window.currentEntryId().isEmpty());
    window.close();
}

void TestDiary::windowSearchPagesAndSkins() {
    QTemporaryDir dir;
    QVERIFY(dir.isValid());
    const QString path = QDir(dir.path()).filePath(QStringLiteral("我的日记本.db"));

    DiaryWindow window;
    QVERIFY(window.loadNotebook(path, true));
    window.resize(1090, 750);
    window.show();
    QTest::qWait(20);
    qApp->processEvents();

    QVERIFY(window.searchAndOpen(QStringLiteral("项目")) >= 1);
    QCOMPARE(window.sidebar()->tree()->mode(), DiaryTreeWidget::Mode::Search);
    QVERIFY(window.notebook().findEntry(window.currentEntryId())->title.contains(QStringLiteral("项目")));
    QVERIFY(window.searchAndOpen(QStringLiteral("项目 | 中秋")) >= 2);
    QCOMPARE(window.searchAndOpen(QString()), 0);
    QCOMPARE(window.sidebar()->tree()->mode(), DiaryTreeWidget::Mode::All);

    window.setPage(QStringLiteral("home"));
    QCOMPARE(window.currentPage(), QStringLiteral("home"));
    QVERIFY(window.homePage()->isVisible());
    QVERIFY(!window.sidebar()->isVisible());
    window.setPage(QStringLiteral("settings"));
    QVERIFY(window.settingsPage()->isVisible());
    window.setPage(QStringLiteral("calendar"));
    QVERIFY(window.calendarPage()->isVisible());
    window.setPage(QStringLiteral("diary"));
    QVERIFY(window.sidebar()->isVisible());

    window.applySkin(QStringLiteral("Dark"));
    QCOMPARE(DiarySkin::currentName(), QStringLiteral("Dark"));
    QCOMPARE(ElPlus::ElTheme::mode(), ElPlus::ElThemeMode::Dark);
    QVERIFY(window.editorPane()->richText()->editor()->styleSheet().contains(QStringLiteral("#1f232b"),
                                                                           Qt::CaseInsensitive));
    window.applySkin(QStringLiteral("Default"));
    QCOMPARE(DiarySkin::currentName(), QStringLiteral("Default"));

    window.setRailVisible(false);
    QCOMPARE(window.sidebar()->x(), 0);
    window.setRailVisible(true);
    QCOMPARE(window.sidebar()->x(), 48);

    window.setAutoSaveEnabled(false);
    QVERIFY(!window.autoSaveEnabled());
    window.setAutoSaveEnabled(true);
    QVERIFY(window.editorToolbarVisible());
    QVERIFY(window.editorPane()->formatBarVisible());
    QVERIFY(window.editorPane()->formatBar()->isVisible());
    window.setEditorToolbarVisible(false);
    QVERIFY(!window.editorToolbarVisible());
    window.setEditorToolbarVisible(true);
    QVERIFY(window.editorToolbarVisible());
    window.close();
}

void TestDiary::windowFormattingTemplatesAndCommands() {
    QTemporaryDir dir;
    QVERIFY(dir.isValid());
    const QString path = QDir(dir.path()).filePath(QStringLiteral("我的日记本.db"));

    DiaryWindow window;
    QVERIFY(window.loadNotebook(path, true));
    window.resize(1090, 750);
    window.show();
    QTest::qWait(20);
    qApp->processEvents();

    QTextEdit* editor = window.editorPane()->richText()->editor();
    QVERIFY(editor != nullptr);
    window.focusEditor();
    window.insertHtmlAtCursor(templateHtml(3));
    QVERIFY(editor->toPlainText().contains(QStringLiteral("感恩日记")));
    window.insertPlainTextAtCursor(QStringLiteral("☐ 待办一"));
    QVERIFY(editor->toPlainText().contains(QStringLiteral("☐ 待办一")));

    window.handleCommand(QStringLiteral("format.bold"));
    window.handleCommand(QStringLiteral("format.italic"));
    window.handleCommand(QStringLiteral("format.underline"));
    window.handleCommand(QStringLiteral("format.h1"));
    window.handleCommand(QStringLiteral("format.body"));
    window.handleCommand(QStringLiteral("insert.todo"));
    window.handleCommand(QStringLiteral("insert.divider"));
    window.handleCommand(QStringLiteral("insert.table"));
    QVERIFY(editor->toPlainText().contains(QStringLiteral("☐")));

    const int before = window.notebook().totalCount();
    window.handleCommand(QStringLiteral("diary.clone"));
    QCOMPARE(window.notebook().totalCount(), before + 1);
    QVERIFY(window.notebook().findEntry(window.currentEntryId())->title.endsWith(QStringLiteral(" - 副本")));

    const bool starBefore = window.notebook().findEntry(window.currentEntryId())->starred;
    window.handleCommand(QStringLiteral("fav.toggle"));
    QCOMPARE(window.notebook().findEntry(window.currentEntryId())->starred, !starBefore);

    window.handleCommand(QStringLiteral("view.dark"));
    QCOMPARE(DiarySkin::currentName(), QStringLiteral("Dark"));
    window.handleCommand(QStringLiteral("view.dark"));
    QCOMPARE(DiarySkin::currentName(), QStringLiteral("Default"));

    // 编辑器格式工具栏默认可见（与 eDiary 一致）。
    QVERIFY(window.editorToolbarVisible());
    QVERIFY(window.editorPane()->formatBarVisible());
    QVERIFY(window.editorPane()->formatBar()->isVisible());
    QCOMPARE(window.editorPane()->richText()->y(), 84);
    window.handleCommand(QStringLiteral("view.toolbar"));
    QVERIFY(!window.editorPane()->formatBarVisible());
    QCOMPARE(window.editorPane()->richText()->y(), 54);
    window.handleCommand(QStringLiteral("view.toolbar"));
    QVERIFY(window.editorPane()->formatBarVisible());
    QCOMPARE(window.editorPane()->richText()->y(), 84);

    // 字体 / 字号下拉框与 A+ / A- 字号调节。
    DiaryFormatBar* formatBar = window.editorPane()->formatBar();
    QCOMPARE(formatBar->currentFontFamily(), QStringLiteral("微软雅黑"));
    QCOMPARE(formatBar->currentFontSize(), QStringLiteral("小四"));
    editor->setPlainText(QStringLiteral("字体字号测试"));
    QTextCursor selectAll(editor->document());
    selectAll.select(QTextCursor::Document);
    editor->setTextCursor(selectAll);
    QVERIFY(window.setEditorFontFamily(QStringLiteral("宋体")));
    QVERIFY(window.setEditorFontSizePreset(QStringLiteral("三号")));
    QTextCursor fontProbe(editor->document());
    fontProbe.setPosition(1);
    QVERIFY(fontProbe.charFormat().fontFamilies().toStringList().contains(QStringLiteral("SimSun")));
    QCOMPARE(fontProbe.charFormat().fontPointSize(), 16.0);
    QCOMPARE(formatBar->currentFontFamily(), QStringLiteral("宋体"));
    QCOMPARE(formatBar->currentFontSize(), QStringLiteral("三号"));
    QVERIFY(window.adjustEditorFontSize(1));
    fontProbe.setPosition(1);
    QCOMPARE(fontProbe.charFormat().fontPointSize(), 18.0);
    QCOMPARE(formatBar->currentFontSize(), QStringLiteral("小二"));
    QVERIFY(window.adjustEditorFontSize(-1));
    fontProbe.setPosition(1);
    QCOMPARE(fontProbe.charFormat().fontPointSize(), 16.0);
    QCOMPARE(formatBar->currentFontSize(), QStringLiteral("三号"));
    QVERIFY(window.toggleMarkdownMode());
    QVERIFY(!window.setEditorFontFamily(QStringLiteral("黑体")));
    QVERIFY(!window.setEditorFontSizePreset(QStringLiteral("小四")));
    QVERIFY(!window.adjustEditorFontSize(1));
    QVERIFY(!window.toggleMarkdownMode());

    window.handleCommand(QStringLiteral("diary.new"));
    QCOMPARE(window.notebook().totalCount(), before + 2);
    QVERIFY(window.saveNotebook(false));
    window.close();
}

void TestDiary::modelEncryptionAndPassword() {
    QTemporaryDir dir;
    QVERIFY(dir.isValid());
    const QString plainPath = QDir(dir.path()).filePath(QStringLiteral("plain.db"));
    const QString encPath = QDir(dir.path()).filePath(QStringLiteral("enc.db"));
    DiaryNotebook notebook = DiaryNotebook::createSample();
    QVERIFY(notebook.saveToFile(plainPath));
    {
        QFile plainFile(plainPath);
        QVERIFY(plainFile.open(QIODevice::ReadOnly));
        const QByteArray bytes = plainFile.readAll();
        QVERIFY(bytes.startsWith("SQLite format 3"));
        QVERIFY(bytes.contains("CREATE TABLE entries"));
        QVERIFY(bytes.contains("欢迎使用 eDiary"));
    }
    QVERIFY(!DiaryNotebook::isEncryptedFile(plainPath));
    QVERIFY(!DiaryNotebook::needsPassword(plainPath));

    QString error;
    QVERIFY2(notebook.saveToFile(encPath, &error, QStringLiteral("secret-123")), qPrintable(error));
    QVERIFY(error.isEmpty());
    QVERIFY(DiaryNotebook::isEncryptedFile(encPath));
    QVERIFY(DiaryNotebook::needsPassword(encPath));
    {
        QFile encryptedFile(encPath);
        QVERIFY(encryptedFile.open(QIODevice::ReadOnly));
        const QByteArray bytes = encryptedFile.readAll();
        QVERIFY(bytes.startsWith("SQLite format 3"));
        QVERIFY(!bytes.contains("欢迎使用 eDiary"));
        QVERIFY(!bytes.contains("软件特点"));
    }

    DiaryNotebook loaded;
    error.clear();
    QVERIFY(!DiaryNotebook::loadFromFile(encPath, &loaded, &error));
    QVERIFY(error.contains(QStringLiteral("密码")));
    error.clear();
    QVERIFY(!DiaryNotebook::loadFromFile(encPath, &loaded, &error, QStringLiteral("wrong")));
    QVERIFY(error.contains(QStringLiteral("密码")) || error.contains(QStringLiteral("损坏")));
    error.clear();
    QVERIFY2(DiaryNotebook::loadFromFile(encPath, &loaded, &error, QStringLiteral("secret-123")), qPrintable(error));
    QCOMPARE(loaded.totalCount(), 32);
    QCOMPARE(loaded.memos.size(), 1);

    QVERIFY2(loaded.saveToFile(encPath, &error, QString()), qPrintable(error));
    QVERIFY(!DiaryNotebook::isEncryptedFile(encPath));
    DiaryNotebook again;
    QVERIFY(DiaryNotebook::loadFromFile(encPath, &again));
    QCOMPARE(again.totalCount(), 32);
}

void TestDiary::modelAttachmentsAndMemos() {
    DiaryNotebook notebook = DiaryNotebook::createSample();
    const QString firstId = notebook.entries.first().id;
    const QString linkId = notebook.addAttachment(firstId, QStringLiteral("link"), QStringLiteral("官网"),
                                                 QStringLiteral("https://element-plus.org"));
    QVERIFY(!linkId.isEmpty());
    const QString commentId = notebook.addAttachment(firstId, QStringLiteral("comment"), QStringLiteral("批注"),
                                                    QStringLiteral("注意备份"));
    QVERIFY(notebook.hasAttachment(firstId, linkId));
    QCOMPARE(notebook.findEntry(firstId)->attachments.size(), 2);
    QVERIFY(notebook.removeAttachment(firstId, commentId));
    QVERIFY(!notebook.hasAttachment(firstId, commentId));
    QCOMPARE(notebook.findEntry(firstId)->attachments.size(), 1);

    const QDateTime when(QDate(2026, 3, 10), QTime(9, 0));
    DiaryMemo memo;
    memo.when = when;
    memo.repeat = 0;
    QVERIFY(memo.occursOn(QDate(2026, 3, 10)));
    QVERIFY(!memo.occursOn(QDate(2026, 3, 11)));
    memo.repeat = 1;
    QVERIFY(memo.occursOn(QDate(2026, 3, 10)));
    QVERIFY(memo.occursOn(QDate(2026, 3, 11)));
    QVERIFY(!memo.occursOn(QDate(2026, 3, 9)));
    memo.repeat = 2;
    QVERIFY(memo.occursOn(QDate(2026, 3, 17)));
    QVERIFY(!memo.occursOn(QDate(2026, 3, 11)));
    memo.repeat = 3;
    QVERIFY(memo.occursOn(QDate(2026, 4, 10)));
    QVERIFY(!memo.occursOn(QDate(2026, 3, 11)));
    memo.repeat = 4;
    QVERIFY(memo.occursOn(QDate(2027, 3, 10)));
    QVERIFY(!memo.occursOn(QDate(2027, 3, 11)));

    const int before = notebook.memos.size();
    const QString memoId = notebook.addMemo(QStringLiteral("体检"), QStringLiteral("上午空腹"), when, 4, 30);
    QCOMPARE(notebook.memos.size(), before + 1);
    QVERIFY(notebook.memosForDate(QDate(2026, 3, 10)).size() >= 1);
    QVERIFY(notebook.memosForDate(QDate(2027, 3, 10)).size() >= 1);
    QVERIFY(notebook.memosForMonth(2026, 3).size() >= 1);
    QCOMPARE(notebook.searchMemos(QStringLiteral("体检")).size(), 1);
    QVERIFY(notebook.updateMemo(memoId, QStringLiteral("体检改期"), QStringLiteral("下午"),
                                when.addDays(1), 0, 60, false));
    QCOMPARE(notebook.findMemo(memoId)->title, QStringLiteral("体检改期"));
    QVERIFY(!notebook.findMemo(memoId)->enabled);
    QVERIFY(notebook.removeMemo(memoId));
    QVERIFY(notebook.findMemo(memoId) == nullptr);
}

void TestDiary::modelMarkdownAndStats() {
    const QString md = QStringLiteral(
        "# 标题\n\n这是**加粗**与*斜体*。\n\n- [ ] 待办一\n- [x] 待办二\n\n"
        "> 引用一行\n\n| A | B |\n| --- | --- |\n| 1 | 2 |\n\n```cpp\nint x = 1;\n```\n\n"
        "![图片](a.png)\n\n[[双链]]\n");
    const QString html = DiaryNotebook::markdownToHtml(md);
    QVERIFY(html.contains(QStringLiteral("<h1")));
    QVERIFY(html.contains(QStringLiteral("<b>加粗</b>")));
    QVERIFY(html.contains(QStringLiteral("<i>斜体</i>")));
    QVERIFY(html.contains(QStringLiteral("<blockquote")));
    QVERIFY(html.contains(QStringLiteral("<table")));
    QVERIFY(html.contains(QStringLiteral("<pre")));
    QVERIFY(html.contains(QStringLiteral("☐")));
    QVERIFY(html.contains(QStringLiteral("☑")));
    QVERIFY(html.contains(QStringLiteral("<img")));
    QVERIFY(html.contains(QStringLiteral("双链")));

    const QString back = DiaryNotebook::htmlToMarkdown(html);
    QVERIFY(back.contains(QStringLiteral("标题")));
    QVERIFY(back.contains(QStringLiteral("加粗")));

    DiaryEntry markdownEntry;
    markdownEntry.markdown = true;
    markdownEntry.html = md;
    const QString plain = DiaryNotebook::entryPlainText(markdownEntry);
    QVERIFY(plain.contains(QStringLiteral("标题")));
    QVERIFY(plain.contains(QStringLiteral("加粗")));
    QVERIFY(DiaryNotebook::entryWordCount(markdownEntry) > 0);

    DiaryNotebook notebook = DiaryNotebook::createSample();
    QVERIFY(notebook.totalWordCount() > 1000);
    QCOMPARE(notebook.monthlyWordCounts(2023).size(), 12);
    QVERIFY(notebook.wordCountForYear(2023) > 0);
    QVERIFY(notebook.writingDays() >= 20);
    QVERIFY(notebook.longestStreak() >= 1);
    QVERIFY(notebook.currentStreak(QDate(2023, 1, 1)) >= 1);
}

void TestDiary::modelBackupMergeSplitImportExport() {
    QTemporaryDir dir;
    QVERIFY(dir.isValid());
    DiaryNotebook notebook = DiaryNotebook::createSample();
    QString error;
    const QString path = QDir(dir.path()).filePath(QStringLiteral("book.db"));
    QVERIFY2(notebook.saveToFile(path, &error), qPrintable(error));

    const QString firstBackup = DiaryNotebook::createBackup(path);
    QVERIFY(!firstBackup.isEmpty());
    QVERIFY(QFile::exists(path + QStringLiteral(".bak")));
    QVERIFY(notebook.saveToFile(path, &error));
    QVERIFY(!DiaryNotebook::createBackup(path).isEmpty());
    QVERIFY(QFile::exists(path + QStringLiteral(".bak1")));

    const QString addedId = notebook.addEntry(QDate(2026, 12, 30), QStringLiteral("恢复前新增"),
                                              QStringLiteral("<p>临时</p>"));
    QVERIFY(!addedId.isEmpty());
    QVERIFY2(notebook.saveToFile(path, &error), qPrintable(error));
    QString restoreError;
    QVERIFY2(DiaryNotebook::restoreBackup(path + QStringLiteral(".bak"), path, &restoreError),
             qPrintable(restoreError));
    QVERIFY(QFile::exists(path + QStringLiteral(".before-restore")));
    DiaryNotebook restored;
    QVERIFY(DiaryNotebook::loadFromFile(path, &restored));
    QCOMPARE(restored.totalCount(), 32);
    notebook = restored;

    DiaryNotebook other;
    other.addEntry(QDate(2026, 12, 31), QStringLiteral("新条目"), QStringLiteral("<p>来自另一本</p>"));
    QCOMPARE(notebook.mergeFrom(other), 1);
    QCOMPARE(notebook.totalCount(), 33);
    QCOMPARE(notebook.mergeFrom(other), 0);

    const QString splitDir = QDir(dir.path()).filePath(QStringLiteral("split"));
    QDir().mkpath(splitDir);
    error.clear();
    const QStringList parts = notebook.splitByYear(splitDir, &error);
    QVERIFY2(error.isEmpty(), qPrintable(error));
    QCOMPARE(parts.size(), 4);
    for (const QString& part : parts) QVERIFY(QFile::exists(part));

    const QByteArray dayOne = QByteArray(
        "[{\"uuid\":\"d1\",\"creationDate\":\"2026-01-02T08:00:00Z\",\"text\":\"DayOne 第一条\","
        "\"starred\":true,\"tags\":[\"导入\"]}]");
    QString importError;
    QCOMPARE(notebook.importDayOne(dayOne, &importError), 1);
    QVERIFY2(importError.isEmpty(), qPrintable(importError));
    QVERIFY(notebook.search(QStringLiteral("DayOne")).size() >= 1);

    const QString textId = notebook.importTextContent(QStringLiteral("2026-02-03 日志"),
                                                      QByteArray("第一行\n第二行"), QStringLiteral("txt"));
    QVERIFY(!textId.isEmpty());
    QVERIFY(notebook.findEntry(textId)->title.contains(QStringLiteral("日志")));

    const QString pdfPath = QDir(dir.path()).filePath(QStringLiteral("book.pdf"));
    QVERIFY2(notebook.exportPdf(pdfPath, QString(), &error), qPrintable(error));
    QVERIFY(QFileInfo(pdfPath).size() > 500);
    QVERIFY(notebook.exportEntryHtml(notebook.entries.first().id,
                                     QDir(dir.path()).filePath(QStringLiteral("one.html"))));
    QVERIFY(notebook.exportMarkdown().contains(QStringLiteral("欢迎使用 eDiary")));

    const QList<DiarySearchHit> hits = notebook.searchWithSnippets(QStringLiteral("项目"));
    QVERIFY(!hits.isEmpty());
    QVERIFY(!hits.first().snippet.isEmpty());
    const QList<const DiaryEntry*> past = notebook.pastTodayEntries(QDate(2025, 1, 1));
    QVERIFY(past.size() >= 1);

    notebook.addEntry(QDate(2026, 12, 31), QStringLiteral("待办测试"),
                      QStringLiteral("<p>☐ 买牛奶</p><p>☑ 完成报告</p><p>- [ ] Markdown 风格</p>"));
    const QList<DiaryTodoItem> todos = notebook.todos();
    bool foundTodo = false;
    bool foundDone = false;
    for (const DiaryTodoItem& item : todos) {
        if (item.text == QStringLiteral("买牛奶") && !item.done) foundTodo = true;
        if (item.text == QStringLiteral("完成报告") && item.done) foundDone = true;
    }
    QVERIFY(foundTodo);
    QVERIFY(foundDone);

    const QString lastId = notebook.entries.last().id;
    QVERIFY(notebook.toggleDocument(lastId));
    QVERIFY(notebook.findEntry(lastId)->document);
    QVERIFY(notebook.documentEntries().size() >= 1);
    QVERIFY(notebook.toggleDocument(lastId));
    QVERIFY(!notebook.findEntry(lastId)->document);
}

void TestDiary::secondaryDialogs() {
    DiaryRowList list;
    QList<DiaryRow> rows;
    for (int i = 0; i < 3; ++i) {
        DiaryRow row;
        row.id = QString::number(i);
        row.title = QStringLiteral("行%1").arg(i);
        row.subtitle = QStringLiteral("sub");
        rows.append(row);
    }
    list.setRows(rows);
    list.resize(400, 300);
    QCOMPARE(list.rows().size(), 3);
    QSignalSpy rowSpy(&list, &DiaryRowList::rowActivated);
    QTest::mouseClick(&list, Qt::LeftButton, Qt::NoModifier, QPoint(60, 10));
    QCOMPARE(rowSpy.count(), 1);
    QCOMPARE(rowSpy.first().at(0).toInt(), 0);

    DiaryMemoForm form;
    form.reset();
    QVERIFY(form.enabled());
    form.setDate(QDate(2026, 5, 1));
    QCOMPARE(form.date(), QDate(2026, 5, 1));
    DiaryMemo memo;
    memo.title = QStringLiteral("m");
    memo.content = QStringLiteral("c");
    memo.when = QDateTime(QDate(2026, 5, 2), QTime(10, 30));
    memo.repeat = 2;
    memo.remindMinutes = 15;
    memo.enabled = false;
    form.setMemo(memo);
    QCOMPARE(form.title(), QStringLiteral("m"));
    QCOMPARE(form.time(), QTime(10, 30));
    QCOMPARE(form.repeat(), 2);
    QCOMPARE(form.remindMinutes(), 15);
    QVERIFY(!form.enabled());

    DiaryOutlineWidget outline;
    outline.setContent(nullptr);
    QCOMPARE(outline.itemCount(), 0);
    DiaryEntry markdownEntry;
    markdownEntry.markdown = true;
    markdownEntry.html = QStringLiteral("# 大标题\n\n正文\n\n## 小标题\n- 列表");
    outline.setContent(&markdownEntry);
    QVERIFY(outline.itemCount() >= 2);

    DiaryMarkdownEditor markdownEditor;
    markdownEditor.resize(800, 500);
    markdownEditor.setMarkdown(QStringLiteral("# 标题\n\n**粗体**"));
    QVERIFY(markdownEditor.markdown().contains(QStringLiteral("**粗体**")));
    QVERIFY(markdownEditor.preview() != nullptr);
    markdownEditor.setPreviewVisible(false);
    QVERIFY(!markdownEditor.previewVisible());
    markdownEditor.setZoomPercent(120);

    DiaryNotebook notebook = DiaryNotebook::createSample();
    DiaryStatsContent stats;
    stats.setNotebook(&notebook);
    stats.setYear(2024);
    QCOMPARE(stats.year(), 2024);
    QVERIFY(stats.chart() != nullptr);

    DiaryAiContent ai;
    ai.setScopeText(QStringLiteral("scope"));
    ai.setResult(QStringLiteral("结果"));
    QVERIFY(ai.resultView() != nullptr);
    QCOMPARE(ai.resultView()->text(), QStringLiteral("结果"));

    DiaryAttachmentManager manager;
    QList<DiaryAttachment> attachments;
    DiaryAttachment attachment;
    attachment.id = QStringLiteral("a1");
    attachment.kind = QStringLiteral("link");
    attachment.name = QStringLiteral("官网");
    attachment.target = QStringLiteral("https://element-plus.org");
    attachments.append(attachment);
    manager.setAttachments(attachments);
    manager.setEntryTitle(QStringLiteral("标题"));
    QVERIFY(manager.sizeHint().width() > 0);

    DiaryInputContent input(QStringLiteral("输入密码"), QString(), true);
    input.setConfirmMode(true);
    input.setPlaceholder(QStringLiteral("密码"));
    input.setValue(QStringLiteral("abc"));
    QCOMPARE(input.value(), QStringLiteral("abc"));
    QVERIFY(input.input() != nullptr);
    QVERIFY(input.confirmInput() != nullptr);

    DiaryFindContent find;
    find.setFindText(QStringLiteral("项目"));
    QCOMPARE(find.findText(), QStringLiteral("项目"));
    find.setStatus(QStringLiteral("已找到"));
}

void TestDiary::windowAdvancedFeatures() {
    QTemporaryDir dir;
    QVERIFY(dir.isValid());
    const QString path = QDir(dir.path()).filePath(QStringLiteral("我的日记本.db"));
    DiaryWindow window;
    QVERIFY(window.loadNotebook(path, true));
    window.resize(1090, 750);
    window.show();
    QTest::qWait(20);
    qApp->processEvents();

    QTextEdit* rich = window.editorPane()->richText()->editor();
    QVERIFY(rich != nullptr);
    window.editorPane()->richText()->setHtml(QStringLiteral("<h1>标题</h1><p>正文内容</p>"));
    QVERIFY(!window.isMarkdownMode());
    QVERIFY(window.toggleMarkdownMode());
    QVERIFY(window.isMarkdownMode());
    QVERIFY(window.editorPane()->markdownEditor()->markdown().contains(QStringLiteral("标题")));
    QPlainTextEdit* source = window.editorPane()->markdownEditor()->source();
    QVERIFY(source != nullptr);
    source->setPlainText(QStringLiteral("# 标题\n\n正文**加粗**\n"));
    QVERIFY(!window.toggleMarkdownMode());
    QVERIFY(!window.isMarkdownMode());
    QVERIFY(rich->toHtml().contains(QStringLiteral("标题")));
    QVERIFY(rich->toHtml().contains(QStringLiteral("加粗")));

    window.setOutlineVisible(true);
    QVERIFY(window.outlineVisible());
    window.setOutlineVisible(false);
    QVERIFY(!window.outlineVisible());

    const QString linkId = window.addLinkAttachment(QStringLiteral("官网"), QStringLiteral("https://element-plus.org"));
    QVERIFY(!linkId.isEmpty());
    const QString commentId = window.addCommentAttachment(QStringLiteral("记得复盘"));
    QVERIFY(!commentId.isEmpty());
    const QString sampleFile = QDir(dir.path()).filePath(QStringLiteral("sample.txt"));
    {
        QFile file(sampleFile);
        QVERIFY(file.open(QIODevice::WriteOnly));
        file.write("attachment-data");
    }
    const QString relative = window.attachFileToEntry(sampleFile);
    QVERIFY(!relative.isEmpty());
    QVERIFY(QFile::exists(QDir(dir.path()).filePath(relative)));
    QVERIFY(window.notebook().findEntry(window.currentEntryId())->attachments.size() >= 3);

    const QString memoId = window.addMemo(QStringLiteral("演示备忘"), QStringLiteral("内容"),
                                          QDateTime(QDate(2026, 12, 31), QTime(9, 0)), 0, 10);
    QVERIFY(!memoId.isEmpty());
    window.setPage(QStringLiteral("calendar"));
    QCOMPARE(window.currentPage(), QStringLiteral("calendar"));
    window.setPage(QStringLiteral("diary"));

    const QString entryId = window.currentEntryId();
    QVERIFY(window.toggleDocumentMode());
    QVERIFY(window.notebook().findEntry(entryId)->document);
    QVERIFY(!window.toggleDocumentMode());
    QVERIFY(!window.notebook().findEntry(entryId)->document);

    const QString backup = window.backupNow();
    QVERIFY(!backup.isEmpty());
    QVERIFY(QFile::exists(backup));

    DiaryNotebook other;
    other.addEntry(QDate(2026, 12, 30), QStringLiteral("外部条目"), QStringLiteral("<p>外部内容</p>"));
    const QString otherPath = QDir(dir.path()).filePath(QStringLiteral("other.db"));
    QVERIFY(other.saveToFile(otherPath));
    const int totalBefore = window.notebook().totalCount();
    QCOMPARE(window.mergeNotebookFile(otherPath), 1);
    QCOMPARE(window.notebook().totalCount(), totalBefore + 1);

    const QString splitDir = QDir(dir.path()).filePath(QStringLiteral("split"));
    QDir().mkpath(splitDir);
    QVERIFY(window.splitNotebook(splitDir).size() >= 4);

    const QByteArray dayOne = QByteArray(
        "[{\"uuid\":\"d2\",\"creationDate\":\"2026-02-14T10:00:00Z\",\"text\":\"DayOne 窗口导入\","
        "\"tags\":[\"导入\"]}]");
    const QString dayOnePath = QDir(dir.path()).filePath(QStringLiteral("dayone.json"));
    {
        QFile file(dayOnePath);
        QVERIFY(file.open(QIODevice::WriteOnly));
        file.write(dayOne);
    }
    QCOMPARE(window.importDayOneFile(dayOnePath), 1);
    const QString txtPath = QDir(dir.path()).filePath(QStringLiteral("2026-03-01 批量.txt"));
    {
        QFile file(txtPath);
        QVERIFY(file.open(QIODevice::WriteOnly));
        file.write("批量导入内容");
    }
    const int batchBefore = window.notebook().totalCount();
    QCOMPARE(window.importBatchFiles(QStringList{txtPath}), 1);
    QCOMPARE(window.notebook().totalCount(), batchBefore + 1);

    const QString syncDir = QDir(dir.path()).filePath(QStringLiteral("sync"));
    QDir().mkpath(syncDir);
    window.setSyncFolder(syncDir);
    QCOMPARE(window.syncFolder(), syncDir);
    QCOMPARE(window.syncToFolder(), 0);
    const QString remotePath = QDir(syncDir).filePath(QStringLiteral("我的日记本.db"));
    QVERIFY(QFile::exists(remotePath));
    QVERIFY(window.lastSyncText() != QStringLiteral("尚未同步"));
    DiaryNotebook remote;
    QVERIFY(DiaryNotebook::loadFromFile(remotePath, &remote));
    remote.addEntry(QDate(2026, 12, 29), QStringLiteral("远端新增"), QStringLiteral("<p>远端内容</p>"));
    QString remoteError;
    QVERIFY2(remote.saveToFile(remotePath, &remoteError), qPrintable(remoteError));
    QVERIFY(window.syncToFolder() >= 1);
    QVERIFY(window.notebook().search(QStringLiteral("远端新增")).size() >= 1);

    QVERIFY(window.exportMarkdownFile(QDir(dir.path()).filePath(QStringLiteral("all.md"))));
    QVERIFY(QFileInfo(QDir(dir.path()).filePath(QStringLiteral("all.md"))).size() > 100);
    const QString pdfPath = QDir(dir.path()).filePath(QStringLiteral("entry.pdf"));
    QVERIFY(window.exportPdfFile(pdfPath));
    QVERIFY(QFileInfo(pdfPath).size() > 500);

    QVERIFY(window.searchAndOpen(QStringLiteral("项目")) >= 1);
    QVERIFY(!window.currentEntryId().isEmpty());

    window.showEditorContextMenu(QPoint(200, 200));
    qApp->processEvents();
    ElPlus::ElOverlayManager::instance().closeAll();

    window.handleCommand(QStringLiteral("view.markdown"));
    QVERIFY(window.isMarkdownMode());
    window.handleCommand(QStringLiteral("view.markdown"));
    QVERIFY(!window.isMarkdownMode());
    window.handleCommand(QStringLiteral("view.outline"));
    QVERIFY(window.outlineVisible());
    window.handleCommand(QStringLiteral("view.outline"));
    window.handleCommand(QStringLiteral("view.warmPaper"));
    QVERIFY(window.settingsPage()->warmPaper());
    window.handleCommand(QStringLiteral("view.warmPaper"));
    QVERIFY(!window.settingsPage()->warmPaper());

    window.setAutoSaveEnabled(false);
    QVERIFY(window.saveNotebook(false));
    const int finalCount = window.notebook().totalCount();

    QString pwdError;
    QVERIFY2(window.setNotebookPassword(QStringLiteral("qa-pass-2026"), &pwdError), qPrintable(pwdError));
    QVERIFY(window.isEncrypted());
    QVERIFY(DiaryNotebook::isEncryptedFile(path));
    QVERIFY(window.saveNotebook(false));
    window.close();

    DiaryWindow reloaded;
    QVERIFY(!reloaded.loadNotebook(path, false));
    ElPlus::ElOverlayManager::instance().closeAll();
    QVERIFY(!reloaded.loadNotebook(path, false, QStringLiteral("wrong")));
    ElPlus::ElOverlayManager::instance().closeAll();
    QVERIFY2(reloaded.loadNotebook(path, false, QStringLiteral("qa-pass-2026")), "load encrypted notebook");
    QVERIFY(reloaded.isEncrypted());
    QCOMPARE(reloaded.notebook().totalCount(), finalCount);
    QCOMPARE(reloaded.syncFolder(), syncDir);
    QVERIFY(!reloaded.autoSaveEnabled());
    QVERIFY(reloaded.setNotebookPassword(QString()));
    QVERIFY(!DiaryNotebook::isEncryptedFile(path));
    QVERIFY(!reloaded.isEncrypted());
    reloaded.close();
}

void TestDiary::windowEditorPowerFeatures() {
    QTemporaryDir dir;
    QVERIFY(dir.isValid());
    const QString path = QDir(dir.path()).filePath(QStringLiteral("editor.db"));
    DiaryWindow window;
    QVERIFY(window.loadNotebook(path, true));
    window.resize(1090, 750);
    window.show();
    QTest::qWait(20);
    qApp->processEvents();

    QTextEdit* rich = window.editorPane()->richText()->editor();
    QVERIFY(rich != nullptr);
    rich->setPlainText(QStringLiteral("测试文本"));

    QTextCursor cursor(rich->document());
    cursor.select(QTextCursor::Document);
    rich->setTextCursor(cursor);
    QFont font(QStringLiteral("Arial"));
    font.setPointSize(16);
    font.setBold(true);
    window.applyFont(font);
    QVERIFY(rich->toHtml().contains(QStringLiteral("Arial"), Qt::CaseInsensitive)
            || rich->toHtml().contains(QStringLiteral("font-size:16"), Qt::CaseInsensitive));
    window.applyTextColor(QColor(QStringLiteral("#ff0000")));
    QVERIFY(rich->toHtml().contains(QStringLiteral("#ff0000"), Qt::CaseInsensitive));
    window.applyBackgroundColor(QColor(QStringLiteral("#ffff00")));
    QVERIFY(rich->toHtml().contains(QStringLiteral("#ffff00"), Qt::CaseInsensitive));

    rich->clear();
    rich->setPlainText(QStringLiteral("段落一\n段落二"));
    QTextCursor blockCursor(rich->document()->firstBlock());
    blockCursor.select(QTextCursor::BlockUnderCursor);
    rich->setTextCursor(blockCursor);
    window.handleCommand(QStringLiteral("format.superscript"));
    QVERIFY(rich->toHtml().contains(QStringLiteral("vertical-align:super")));
    rich->setTextCursor(blockCursor);
    window.handleCommand(QStringLiteral("format.indent"));
    QCOMPARE(rich->document()->firstBlock().blockFormat().leftMargin(), 24.0);
    window.handleCommand(QStringLiteral("format.lineHeight150"));
    QCOMPARE(rich->document()->firstBlock().blockFormat().lineHeight(), 150.0);
    window.handleCommand(QStringLiteral("format.firstLineIndent"));
    QVERIFY(rich->document()->firstBlock().blockFormat().textIndent() > 0.0);
    window.handleCommand(QStringLiteral("format.outdent"));
    QCOMPARE(rich->document()->firstBlock().blockFormat().leftMargin(), 0.0);
    window.handleCommand(QStringLiteral("format.clear"));
    QCOMPARE(rich->document()->firstBlock().blockFormat().headingLevel(), 0);

    QTextCursor endCursor = rich->textCursor();
    endCursor.movePosition(QTextCursor::End);
    rich->setTextCursor(endCursor);
    window.handleCommand(QStringLiteral("insert.date"));
    QVERIFY(rich->toPlainText().contains(QDate::currentDate().toString(QStringLiteral("yyyy-MM-dd"))));
    window.handleCommand(QStringLiteral("insert.time"));
    QVERIFY(rich->toPlainText().contains(QTime::currentTime().toString(QStringLiteral("HH:mm"))));
    window.handleCommand(QStringLiteral("insert.codeBlock"));
    QVERIFY(!rich->currentCharFormat().fontFamilies().toStringList().isEmpty());

    QApplication::clipboard()->setText(QStringLiteral("粘贴纯文本<b>不解析</b>"));
    window.handleCommand(QStringLiteral("edit.pastePlain"));
    QVERIFY(rich->toPlainText().contains(QStringLiteral("粘贴纯文本<b>不解析</b>")));

    const QString pngPath = QDir(dir.path()).filePath(QStringLiteral("entry.png"));
    QVERIFY(window.exportEntryImage(pngPath));
    QVERIFY(QFileInfo(pngPath).size() > 500);

    bool ok = false;
    QCOMPARE(window.evaluateExpression(QStringLiteral("(12 + 8) * 3 / 5"), &ok), 12.0);
    QVERIFY(ok);
    QCOMPARE(window.evaluateExpression(QStringLiteral("（2+3）×4÷2"), &ok), 10.0);
    QVERIFY(ok);
    window.evaluateExpression(QStringLiteral("1 +"), &ok);
    QVERIFY(!ok);

    QVERIFY(window.toggleMarkdownMode());
    QPlainTextEdit* source = window.editorPane()->markdownEditor()->source();
    QVERIFY(source != nullptr);
    source->setPlainText(QStringLiteral("- 第一项"));
    QTextCursor markdownCursor = source->textCursor();
    markdownCursor.movePosition(QTextCursor::End);
    source->setTextCursor(markdownCursor);
    source->setFocus();
    QTest::keyClick(source, Qt::Key_Return);
    QVERIFY(source->toPlainText().endsWith(QStringLiteral("- 第一项\n- ")));
    QTest::keyClick(source, Qt::Key_Return);
    QCOMPARE(source->toPlainText(), QStringLiteral("- 第一项\n"));

    source->setPlainText(QStringLiteral("1. 第一项"));
    markdownCursor = source->textCursor();
    markdownCursor.movePosition(QTextCursor::End);
    source->setTextCursor(markdownCursor);
    QTest::keyClick(source, Qt::Key_Return);
    QVERIFY(source->toPlainText().contains(QStringLiteral("2. ")));

    source->setPlainText(QStringLiteral("abc"));
    QTextCursor selectAll(source->document());
    selectAll.select(QTextCursor::Document);
    source->setTextCursor(selectAll);
    QTest::keyClick(source, Qt::Key_Tab);
    QCOMPARE(source->toPlainText(), QStringLiteral("    abc"));
    QTest::keyClick(source, Qt::Key_Backtab);
    QCOMPARE(source->toPlainText(), QStringLiteral("abc"));
    window.close();
}

void TestDiary::editorCommercialFeatures() {
    QTemporaryDir dir;
    QVERIFY(dir.isValid());
    const QString path = QDir(dir.path()).filePath(QStringLiteral("我的日记本.db"));
    DiaryWindow window;
    QVERIFY(window.loadNotebook(path, true));
    window.resize(1090, 750);
    window.show();
    QTest::qWait(20);
    qApp->processEvents();

    QTextEdit* rich = window.editorPane()->richText()->editor();
    QVERIFY(rich != nullptr);
    const QString entryId = window.currentEntryId();
    QVERIFY(!entryId.isEmpty());

    // 1. 行距 / 首行缩进在切换条目后保留（不得被打开逻辑覆盖）。
    rich->setPlainText(QStringLiteral("第一段\n第二段"));
    QTextCursor first(rich->document()->firstBlock());
    rich->setTextCursor(first);
    window.handleCommand(QStringLiteral("format.lineHeight150"));
    window.handleCommand(QStringLiteral("format.firstLineIndent"));
    QCOMPARE(rich->document()->firstBlock().blockFormat().lineHeight(), 150.0);
    QVERIFY(rich->document()->firstBlock().blockFormat().textIndent() > 0.0);
    QVERIFY(window.saveNotebook(false));
    const QString otherId = window.createEntry(QDate(2026, 1, 2), QStringLiteral("另一篇"),
                                               QStringLiteral("<p>其他</p>"));
    QVERIFY(!otherId.isEmpty());
    window.openEntry(entryId);
    QTest::qWait(10);
    QCOMPARE(rich->document()->firstBlock().blockFormat().lineHeight(), 150.0);
    QVERIFY(rich->document()->firstBlock().blockFormat().textIndent() > 0.0);

    // 2. 标题作用于全部选中段落，并支持再次点击切换回正文。
    rich->setPlainText(QStringLiteral("甲\n乙"));
    QTextCursor all(rich->document());
    all.select(QTextCursor::Document);
    rich->setTextCursor(all);
    window.handleCommand(QStringLiteral("format.h1"));
    QCOMPARE(rich->document()->findBlockByNumber(0).blockFormat().headingLevel(), 1);
    QCOMPARE(rich->document()->findBlockByNumber(1).blockFormat().headingLevel(), 1);
    window.handleCommand(QStringLiteral("format.h1"));
    QCOMPARE(rich->document()->findBlockByNumber(0).blockFormat().headingLevel(), 0);
    QCOMPARE(rich->document()->findBlockByNumber(1).blockFormat().headingLevel(), 0);

    // 3. 列表 / 对齐整段生效与切换。
    rich->setPlainText(QStringLiteral("项一\n项二"));
    QTextCursor listSel(rich->document());
    listSel.select(QTextCursor::Document);
    rich->setTextCursor(listSel);
    window.handleCommand(QStringLiteral("format.ul"));
    QVERIFY(rich->document()->findBlockByNumber(0).textList() != nullptr);
    QVERIFY(rich->document()->findBlockByNumber(1).textList() != nullptr);
    window.handleCommand(QStringLiteral("format.ul"));
    QVERIFY(rich->document()->findBlockByNumber(0).textList() == nullptr);
    QTextCursor alignSel(rich->document());
    alignSel.select(QTextCursor::Document);
    rich->setTextCursor(alignSel);
    window.handleCommand(QStringLiteral("format.alignCenter"));
    QCOMPARE(rich->document()->findBlockByNumber(0).blockFormat().alignment() & Qt::AlignHorizontal_Mask,
             Qt::AlignHCenter);
    QCOMPARE(rich->document()->findBlockByNumber(1).blockFormat().alignment() & Qt::AlignHorizontal_Mask,
             Qt::AlignHCenter);

    // 4. 查找 / 替换：区分大小写、回绕、反向、全部替换可撤销。
    rich->setPlainText(QStringLiteral("Alpha alpha ALPHA"));
    bool wrapped = false;
    QVERIFY(window.findNextInEditor(QStringLiteral("alpha"), true, false, &wrapped));
    QCOMPARE(rich->textCursor().selectedText(), QStringLiteral("alpha"));
    QVERIFY(!wrapped);
    QVERIFY(window.findNextInEditor(QStringLiteral("alpha"), true, false, &wrapped));
    QCOMPARE(rich->textCursor().selectedText(), QStringLiteral("alpha"));
    QVERIFY(wrapped);
    QVERIFY(!window.findNextInEditor(QStringLiteral("zzz"), false, false, &wrapped));
    QVERIFY(!wrapped);
    QCOMPARE(window.replaceAllInEditor(QStringLiteral("alpha"), QStringLiteral("beta"), false), 3);
    QCOMPARE(rich->toPlainText(), QStringLiteral("beta beta beta"));
    rich->undo();
    QCOMPARE(rich->toPlainText(), QStringLiteral("Alpha alpha ALPHA"));
    rich->setPlainText(QStringLiteral("one two one"));
    QTextCursor endCursor(rich->document());
    endCursor.movePosition(QTextCursor::End);
    rich->setTextCursor(endCursor);
    QVERIFY(window.findNextInEditor(QStringLiteral("one"), false, true));
    QCOMPARE(rich->textCursor().selectionStart(), 8);

    // 5. 表格 Tab 切换单元格，末尾 Tab 自动加行。
    rich->setPlainText(QStringLiteral("表格前"));
    QTextCursor tablePos(rich->document());
    tablePos.movePosition(QTextCursor::End);
    rich->setTextCursor(tablePos);
    window.handleCommand(QStringLiteral("insert.table"));
    QTextTable* table = rich->textCursor().currentTable();
    QVERIFY(table != nullptr);
    const int rowsBefore = table->rows();
    QTextCursor cell0 = table->cellAt(0, 0).firstCursorPosition();
    rich->setTextCursor(cell0);
    rich->setFocus();
    QTest::keyClick(rich, Qt::Key_Tab);
    QTextTableCell movedCell = rich->textCursor().currentTable()->cellAt(rich->textCursor());
    QCOMPARE(movedCell.row(), 0);
    QCOMPARE(movedCell.column(), 1);
    QTextTable* table2 = rich->textCursor().currentTable();
    QTextCursor lastCell = table2->cellAt(table2->rows() - 1, table2->columns() - 1).firstCursorPosition();
    rich->setTextCursor(lastCell);
    QTest::keyClick(rich, Qt::Key_Tab);
    QCOMPARE(rich->textCursor().currentTable()->rows(), rowsBefore + 1);

    // 6. 图片相对路径、附件只登记一次、宽度可调、HTML 导出内嵌图片，随日记本迁移后仍可显示与导出。
    const QString imageEntryId = window.createEntry(QDate(2026, 1, 4), QStringLiteral("图片测试"),
                                                    QStringLiteral("<p></p>"));
    QVERIFY(!imageEntryId.isEmpty());
    rich->clear();
    QImage img(160, 90, QImage::Format_ARGB32);
    img.fill(QColor(220, 80, 60));
    const QString imgPath = QDir(dir.path()).filePath(QStringLiteral("photo.png"));
    QVERIFY(img.save(imgPath));
    const int attachmentsBefore = window.notebook().findEntry(imageEntryId)->attachments.size();
    QVERIFY(window.insertImageFile(imgPath));
    QCOMPARE(window.imageCountInEditor(), 1);
    QCOMPARE(window.notebook().findEntry(imageEntryId)->attachments.size(), attachmentsBefore + 1);
    QVERIFY(window.resizeImageAtCursor(200));
    QVERIFY(window.saveNotebook(false));
    const QString imageHtml = window.notebook().findEntry(imageEntryId)->html;
    QVERIFY(imageHtml.contains(QStringLiteral(".attachments/"), Qt::CaseInsensitive));
    QVERIFY(!imageHtml.contains(QStringLiteral("file://")));
    QVERIFY(imageHtml.contains(QStringLiteral("width=\"200\""), Qt::CaseInsensitive)
            || imageHtml.contains(QStringLiteral("width:200"), Qt::CaseInsensitive));
    const QString exportedHtml = QDir(dir.path()).filePath(QStringLiteral("with-image.html"));
    QVERIFY(window.notebook().exportEntryHtml(imageEntryId, exportedHtml));
    {
        QFile htmlFile(exportedHtml);
        QVERIFY(htmlFile.open(QIODevice::ReadOnly));
        const QByteArray htmlBytes = htmlFile.readAll();
        QVERIFY(htmlBytes.contains("data:image/png;base64,"));
    }

    // 7. Markdown 模式：加粗按钮光标落点、切换、行号、语法高亮与图片预览。
    const QString markdownEntryId = window.createEntry(QDate(2026, 1, 5), QStringLiteral("Markdown 测试"),
                                                       QStringLiteral("<p></p>"));
    QVERIFY(!markdownEntryId.isEmpty());
    QVERIFY(window.toggleMarkdownMode());
    DiaryMarkdownSource* markdownSource =
        static_cast<DiaryMarkdownSource*>(window.editorPane()->markdownEditor()->source());
    QVERIFY(markdownSource != nullptr);
    QVERIFY(markdownSource->lineNumberAreaWidth() > 0);
    markdownSource->setPlainText(QString());
    QTextCursor mdCursor(markdownSource->document());
    mdCursor.movePosition(QTextCursor::Start);
    markdownSource->setTextCursor(mdCursor);
    window.handleCommand(QStringLiteral("format.bold"));
    QCOMPARE(markdownSource->toPlainText(), QStringLiteral("****"));
    QCOMPARE(markdownSource->textCursor().position(), 2);
    markdownSource->insertPlainText(QStringLiteral("重点"));
    QCOMPARE(markdownSource->toPlainText(), QStringLiteral("**重点**"));
    QTextCursor mdAll(markdownSource->document());
    mdAll.select(QTextCursor::Document);
    markdownSource->setTextCursor(mdAll);
    window.handleCommand(QStringLiteral("format.bold"));
    QCOMPARE(markdownSource->toPlainText(), QStringLiteral("重点"));
    markdownSource->setPlainText(QStringLiteral("甲\n乙"));
    mdAll = QTextCursor(markdownSource->document());
    mdAll.select(QTextCursor::Document);
    markdownSource->setTextCursor(mdAll);
    window.handleCommand(QStringLiteral("format.ol"));
    QCOMPARE(markdownSource->toPlainText(), QStringLiteral("1. 甲\n2. 乙"));
    window.handleCommand(QStringLiteral("format.ol"));
    QCOMPARE(markdownSource->toPlainText(), QStringLiteral("甲\n乙"));
    markdownSource->setPlainText(QStringLiteral("# 标题\n\n**粗体** 与 `代码`"));
    QTest::qWait(20);
    QVERIFY(!markdownSource->document()->firstBlock().layout()->formats().isEmpty());
    QVERIFY(window.editorPane()->markdownEditor()->preview()->exportHtml().contains(QStringLiteral("<b>粗体</b>")));
    // 代码块语法高亮：显式语言、无语言自动探测、跨行块注释与预览 HTML。
    markdownSource->setPlainText(QStringLiteral("```cpp\nint main() {\n  /* 跨行\n     注释 */\n  return 0;\n}\n```"));
    QTest::qWait(20);
    const QTextBlock mdCodeLine = markdownSource->document()->findBlockByNumber(1);
    QVERIFY(!mdCodeLine.layout()->formats().isEmpty());
    bool mdKeyword = false;
    for (const QTextLayout::FormatRange& range : mdCodeLine.layout()->formats()) {
        if (range.start == 0 && range.length == 3 && range.format.foreground().style() != Qt::NoBrush) {
            mdKeyword = true;
        }
    }
    QVERIFY(mdKeyword);
    bool mdBlockComment = false;
    for (const QTextLayout::FormatRange& range : markdownSource->document()->findBlockByNumber(3).layout()->formats()) {
        if (range.format.fontItalic()) mdBlockComment = true;
    }
    QVERIFY(mdBlockComment);
    markdownSource->setPlainText(QStringLiteral("```\ndef run():\n    return 42\n```"));
    QTest::qWait(20);
    bool mdDetectedKeyword = false;
    for (const QTextLayout::FormatRange& range : markdownSource->document()->findBlockByNumber(1).layout()->formats()) {
        if (range.start == 0 && range.length == 3 && range.format.fontWeight() >= QFont::DemiBold) {
            mdDetectedKeyword = true;
        }
    }
    QVERIFY(mdDetectedKeyword);
    const QString codePreviewHtml = window.editorPane()->markdownEditor()->preview()->exportHtml();
    QVERIFY(codePreviewHtml.contains(QStringLiteral("font-weight:600")));
    QVERIFY(codePreviewHtml.contains(QStringLiteral("Consolas")));
    // Markdown -> 富文本 -> Markdown 往返保留围栏代码块与探测语言。
    const QString roundTrip = DiaryNotebook::htmlToMarkdown(
        DiaryNotebook::markdownToHtml(QStringLiteral("```cpp\nint main() { return 0; }\n```\n")));
    QVERIFY(roundTrip.contains(QStringLiteral("```cpp")));
    QVERIFY(roundTrip.contains(QStringLiteral("return 0")));

    // 富文本代码块语法高亮（动态附加格式，不写入文档内容）。
    QVERIFY(!window.toggleMarkdownMode());
    rich->setPlainText(QStringLiteral("int main() {\n  // 注释\n  return 0;\n}"));
    QTextCursor codeSel(rich->document());
    codeSel.select(QTextCursor::Document);
    rich->setTextCursor(codeSel);
    window.handleCommand(QStringLiteral("format.code"));
    const QTextBlock richCodeLine = rich->document()->findBlockByNumber(0);
    QVERIFY(!richCodeLine.layout()->formats().isEmpty());
    bool richKeyword = false;
    for (const QTextLayout::FormatRange& range : richCodeLine.layout()->formats()) {
        if (range.start == 0 && range.length == 3 && range.format.foreground().style() != Qt::NoBrush) {
            richKeyword = true;
        }
    }
    QVERIFY(richKeyword);
    bool richComment = false;
    for (const QTextLayout::FormatRange& range : rich->document()->findBlockByNumber(1).layout()->formats()) {
        if (range.format.fontItalic()) richComment = true;
    }
    QVERIFY(richComment);
    rich->setTextCursor(codeSel);
    window.handleCommand(QStringLiteral("format.code"));
    QVERIFY(rich->document()->findBlockByNumber(0).layout()->formats().isEmpty());
    markdownSource->setPlainText(QStringLiteral("![图片](我的日记本.attachments/%1/photo.png)").arg(imageEntryId));
    QTest::qWait(20);
    QVERIFY(window.editorPane()->markdownEditor()->preview()->exportHtml().contains(QStringLiteral("<img")));

    // 迁移数据库与附件目录到新位置后，仍能解析图片资源并导出 PDF / 图片。
    QVERIFY(window.saveNotebook(false));
    QTemporaryDir movedDir;
    QVERIFY(movedDir.isValid());
    const QString movedDb = QDir(movedDir.path()).filePath(QStringLiteral("我的日记本.db"));
    QVERIFY(QFile::copy(path, movedDb));
    const QString srcRoot = QDir(dir.path()).filePath(QStringLiteral("我的日记本.attachments"));
    const QString dstRoot = QDir(movedDir.path()).filePath(QStringLiteral("我的日记本.attachments"));
    QDirIterator it(srcRoot, QDir::Files, QDirIterator::Subdirectories);
    while (it.hasNext()) {
        const QString sourcePath = it.next();
        const QString targetPath = QDir(dstRoot).filePath(QDir(srcRoot).relativeFilePath(sourcePath));
        QDir().mkpath(QFileInfo(targetPath).absolutePath());
        QVERIFY(QFile::copy(sourcePath, targetPath));
    }
    DiaryWindow moved;
    QVERIFY(moved.loadNotebook(movedDb, false));
    moved.resize(1090, 750);
    moved.show();
    moved.openEntry(imageEntryId);
    QTest::qWait(20);
    QCOMPARE(moved.imageCountInEditor(), 1);
    QTextEdit* movedRich = moved.editorPane()->richText()->editor();
    QVERIFY(movedRich != nullptr);
    bool hasImageResource = false;
    for (QTextBlock block = movedRich->document()->begin(); block.isValid(); block = block.next()) {
        for (QTextBlock::iterator fit = block.begin(); !fit.atEnd(); ++fit) {
            if (!fit.fragment().isValid() || !fit.fragment().charFormat().isImageFormat()) continue;
            const QString name = fit.fragment().charFormat().toImageFormat().name();
            const QVariant resource = movedRich->document()->resource(QTextDocument::ImageResource, QUrl(name));
            if (!resource.isNull() && !resource.value<QImage>().isNull()) hasImageResource = true;
        }
    }
    QVERIFY(hasImageResource);
    const QString movedPdf = QDir(movedDir.path()).filePath(QStringLiteral("moved.pdf"));
    QVERIFY(moved.exportPdfFile(movedPdf, imageEntryId));
    QVERIFY(QFileInfo(movedPdf).size() > 1000);
    const QString movedPng = QDir(movedDir.path()).filePath(QStringLiteral("moved.png"));
    QVERIFY(moved.exportEntryImage(movedPng, imageEntryId));
    QVERIFY(QFileInfo(movedPng).size() > 500);

    // 8. 光标位置记忆与自动保存。
    moved.openEntry(imageEntryId);
    movedRich->setPlainText(QStringLiteral("光标记忆与自动保存"));
    QTextCursor place(movedRich->document());
    place.setPosition(4);
    movedRich->setTextCursor(place);
    const QString cursorEntry = moved.currentEntryId();
    const QString anotherId = moved.createEntry(QDate(2026, 1, 3), QStringLiteral("切换目标"),
                                                QStringLiteral("<p>切走</p>"));
    QVERIFY(!anotherId.isEmpty());
    moved.openEntry(cursorEntry);
    QTest::qWait(20);
    QCOMPARE(movedRich->textCursor().position(), 4);
    movedRich->setPlainText(QStringLiteral("自动保存验证"));
    QTest::qWait(1700);
    qApp->processEvents();
    DiaryNotebook autoSaved;
    QVERIFY(DiaryNotebook::loadFromFile(movedDb, &autoSaved));
    QVERIFY(autoSaved.findEntry(cursorEntry)->html.contains(QStringLiteral("自动保存验证")));
    moved.close();
    window.close();
    ElPlus::ElOverlayManager::instance().closeAll();
}


void TestDiary::lunarChineseAndWidgets() {
    // 农历转换：已知春节、除夕、闰月与日期范围。
    QVERIFY(!DiaryLunar::isSupported(QDate(1900, 1, 1)));
    QVERIFY(DiaryLunar::isSupported(QDate(1900, 1, 31)));
    QVERIFY(DiaryLunar::isSupported(QDate(2100, 12, 31)));
    QVERIFY(!DiaryLunar::isSupported(QDate(2101, 1, 1)));
    const DiaryLunar::Date cny2024 = DiaryLunar::fromSolar(QDate(2024, 2, 10));
    QCOMPARE(cny2024.year, 2024);
    QCOMPARE(cny2024.month, 1);
    QCOMPARE(cny2024.day, 1);
    QVERIFY(!cny2024.leap);
    QCOMPARE(DiaryLunar::toSolar(2024, 1, 1), QDate(2024, 2, 10));
    QCOMPARE(DiaryLunar::festival(QDate(2024, 2, 10)), QStringLiteral("春节"));
    QCOMPARE(DiaryLunar::festival(QDate(2024, 2, 9)), QStringLiteral("除夕"));
    QCOMPARE(DiaryLunar::shortDayText(QDate(2024, 2, 10)), QStringLiteral("春节"));
    QCOMPARE(DiaryLunar::shortDayText(QDate(2026, 10, 1)), QStringLiteral("国庆节"));
    QCOMPARE(DiaryLunar::ganzhiYear(2024), QStringLiteral("甲辰"));
    QCOMPARE(DiaryLunar::zodiac(2024), QStringLiteral("龙"));
    QCOMPARE(DiaryLunar::fullText(QDate(2024, 2, 10)), QStringLiteral("农历甲辰年正月初一"));
    QVERIFY(DiaryLunar::fullText(QDate(2026, 12, 31)).startsWith(QStringLiteral("农历丙午年")));
    const DiaryLunar::Date leap2023 = DiaryLunar::fromSolar(DiaryLunar::toSolar(2023, 2, 1, true));
    QCOMPARE(leap2023.year, 2023);
    QCOMPARE(leap2023.month, 2);
    QCOMPARE(leap2023.day, 1);
    QVERIFY(leap2023.leap);
    QCOMPARE(DiaryLunar::ageMonths(QDate(2000, 1, 15), QDate(2026, 12, 31)), 323);
    QCOMPARE(DiaryLunar::ageMonths(QDate(2000, 1, 15), QDate(2026, 12, 14)), 322);
    QCOMPARE(DiaryLunar::ageMonths(QDate(2026, 12, 31), QDate(2026, 12, 31)), 0);

    // 简繁转换：选区与整段。
    QCOMPARE(DiaryChinese::toTraditional(QStringLiteral("汉语测试 software")),
             QStringLiteral("漢語測試 software"));
    QCOMPARE(DiaryChinese::toSimplified(QStringLiteral("漢語測試 software")),
             QStringLiteral("汉语测试 software"));
    QCOMPARE(DiaryChinese::convert(QStringLiteral("路过后"), true), QStringLiteral("路過後"));
    QCOMPARE(DiaryChinese::convert(QStringLiteral("路過後"), false), QStringLiteral("路过后"));

    // 模板宏展开（含中文别名与未知宏保留）。
    DiaryTemplateContext context;
    context.notebookName = QStringLiteral("测试日记本");
    context.title = QStringLiteral("测试标题");
    context.tags = QStringLiteral("生活 / 工作");
    context.weather = QStringLiteral("晴");
    context.date = QDate(2024, 2, 10);
    context.now = QDateTime(QDate(2024, 2, 10), QTime(9, 5));
    const QString expanded = expandTemplateMacros(
        QStringLiteral("{{date}} {{time}} {{year}} {{month}} {{day}} {{weekday}} {{lunar}} {{lunarDate}} "
                       "{{ganzhi}} {{zodiac}} {{notebook}} {{title}} {{tags}} {{weather}} {{quote}} "
                       "{{日期}} {{时间}} {{星期}} {{农历}} {{日记本名称}} {{标题}} {{标签名}} {{天气}} {{每日一句}} {{unknown}}"),
        context);
    QVERIFY(expanded.contains(QStringLiteral("2024-02-10")));
    QVERIFY(expanded.contains(QStringLiteral("09:05")));
    QVERIFY(expanded.contains(QStringLiteral("2024")));
    QVERIFY(expanded.contains(QStringLiteral("02")));
    QVERIFY(expanded.contains(QStringLiteral("星期六")));
    QVERIFY(expanded.contains(QStringLiteral("农历甲辰年正月初一")));
    QVERIFY(expanded.contains(QStringLiteral("正月初一")));
    QVERIFY(expanded.contains(QStringLiteral("甲辰")));
    QVERIFY(expanded.contains(QStringLiteral("龙")));
    QVERIFY(expanded.contains(QStringLiteral("测试日记本")));
    QVERIFY(expanded.contains(QStringLiteral("测试标题")));
    QVERIFY(expanded.contains(QStringLiteral("生活 / 工作")));
    QVERIFY(expanded.contains(quoteForDate(context.date)));
    QVERIFY(expanded.contains(QStringLiteral("{{unknown}}")));

    // 内置数据数量。
    QCOMPARE(defaultTemplates().size(), 10);
    QCOMPARE(defaultPapers().size(), 6);
    QCOMPARE(defaultStyles().size(), 7);
    QCOMPARE(defaultToolbarCommands().size(), 27);
    QCOMPARE(allToolbarCommands().size(), 38);
    QVERIFY(defaultToolbarCommands().contains(QStringLiteral("edit.undo")));
    QVERIFY(defaultToolbarCommands().contains(QStringLiteral("format.fontIncrease")));
    QVERIFY(defaultToolbarCommands().contains(QStringLiteral("insert.todo")));
    QCOMPARE(toolbarCommandLabel(QStringLiteral("insert.lunarDate")), QStringLiteral("农历"));
    QCOMPARE(findPaper(defaultPapers(), QStringLiteral("横线纸"))->kind, QStringLiteral("lines"));
    QCOMPARE(findStyle(defaultStyles(), QStringLiteral("标题 1"))->headingLevel, 1);
    QVERIFY(findTemplate(defaultTemplates(), QStringLiteral("工作日志"))->content.contains(QStringLiteral("{{lunar}}")));

    // 人生月历：323 个月、剩余与单元格坐标。
    DiaryLifeCalendarWidget life;
    life.resize(760, 420);
    life.setBirthDate(QDate(2000, 1, 15));
    life.setToday(QDate(2026, 12, 31));
    QCOMPARE(life.monthsLived(), 323);
    QCOMPARE(life.remainingMonths(), 877);
    QCOMPARE(life.totalMonths(), 1200);
    QVERIFY(life.cellRectForMonth(0).isValid());
    QVERIFY(life.cellRectForMonth(1199).isValid());
    QVERIFY(!life.cellRectForMonth(1200).isValid());
    QVERIFY(life.rowY(0) >= 0);

    DiaryLifeCalendarPanel lifePanel;
    lifePanel.resize(820, 500);
    lifePanel.setBirthDate(QDate(1990, 6, 20));
    QCOMPARE(lifePanel.birthDate(), QDate(1990, 6, 20));
    QCOMPARE(lifePanel.calendar()->birthDate(), QDate(1990, 6, 20));
    QSignalSpy lifeDateSpy(&lifePanel, &DiaryLifeCalendarPanel::birthDateChanged);
    lifePanel.birthInput()->setText(QStringLiteral("2000-01-15"));
    lifePanel.applyInput();
    QCOMPARE(lifePanel.birthDate(), QDate(2000, 1, 15));
    QCOMPARE(lifeDateSpy.count(), 1);

    // 日历页「人生月历」按钮请求信号。
    DiaryCalendarPage calendarPage;
    calendarPage.resize(800, 520);
    calendarPage.show();
    QSignalSpy lifeSpy(&calendarPage, &DiaryCalendarPage::lifeCalendarRequested);
    QTest::mouseClick(&calendarPage, Qt::LeftButton, Qt::NoModifier, QPoint(800 - 412 + 52, 24 + 13));
    QCOMPARE(lifeSpy.count(), 1);

    // 管理器 / 自定义工具栏部件。
    DiaryTemplateManager templateManager;
    templateManager.resize(760, 460);
    templateManager.setTemplates(defaultTemplates(), QStringLiteral("空白日记"));
    QCOMPARE(templateManager.templateNames().size(), 10);
    templateManager.selectTemplate(QStringLiteral("工作日志"));
    QCOMPARE(templateManager.selectedName(), QStringLiteral("工作日志"));
    QCOMPARE(templateManager.nameText(), QStringLiteral("工作日志"));
    QVERIFY(templateManager.contentText().contains(QStringLiteral("今日完成")));

    DiaryPaperManager paperManager;
    paperManager.resize(760, 440);
    paperManager.setPapers(defaultPapers(), QStringLiteral("白色"));
    QCOMPARE(paperManager.paperNames().size(), 6);
    paperManager.selectPaper(QStringLiteral("方格纸"));
    QCOMPARE(paperManager.selectedName(), QStringLiteral("方格纸"));
    QCOMPARE(paperManager.currentDef().kind, QStringLiteral("grid"));
    QVERIFY(paperManager.preview() != nullptr);

    DiaryStyleManager styleManager;
    styleManager.resize(700, 420);
    styleManager.setStyles(defaultStyles());
    QCOMPARE(styleManager.styleNames().size(), 7);
    styleManager.selectStyle(QStringLiteral("引用"));
    QCOMPARE(styleManager.selectedName(), QStringLiteral("引用"));
    QVERIFY(styleManager.currentDef().quote);
    QVERIFY(styleManager.currentDef().italic);

    DiaryToolbarCustomize customize;
    customize.resize(460, 480);
    customize.setCommands(defaultToolbarCommands());
    QCOMPARE(customize.commands().size(), 27);
    customize.setCommands({QStringLiteral("format.bold"), QStringLiteral("insert.date")});
    QCOMPARE(customize.commands(), QStringList({QStringLiteral("format.bold"), QStringLiteral("insert.date")}));

    // 图片编辑器：裁剪、涂鸦、撤销、旋转与保存。
    QTemporaryDir dir;
    QVERIFY(dir.isValid());
    const QString imagePath = QDir(dir.path()).filePath(QStringLiteral("edit.png"));
    QImage sourceImage(200, 120, QImage::Format_ARGB32);
    sourceImage.fill(QColor(200, 60, 40));
    QVERIFY(sourceImage.save(imagePath));
    DiaryImageEditor imageEditor;
    imageEditor.resize(760, 520);
    QVERIFY(imageEditor.loadImage(imagePath));
    QVERIFY(imageEditor.hasImage());
    imageEditor.setTool(QStringLiteral("crop"));
    imageEditor.setCropRect(QRect(20, 10, 100, 60));
    QVERIFY(imageEditor.hasCropSelection());
    QCOMPARE(imageEditor.cropRect(), QRect(20, 10, 100, 60));
    QVERIFY(imageEditor.cropToSelection());
    QCOMPARE(imageEditor.image().size(), QSize(100, 60));
    QVERIFY(imageEditor.canUndo());
    imageEditor.setTool(QStringLiteral("pen"));
    imageEditor.setBrushColor(QColor(0, 255, 0));
    imageEditor.setBrushWidth(6);
    imageEditor.beginStroke(QPointF(12, 12));
    imageEditor.addStrokePoint(QPointF(50, 30));
    imageEditor.endStroke();
    const QColor painted = imageEditor.image().pixelColor(50, 30);
    QVERIFY(painted.green() > painted.red());
    imageEditor.rotate90();
    QCOMPARE(imageEditor.image().size(), QSize(60, 100));
    QVERIFY(imageEditor.undo());
    QCOMPARE(imageEditor.image().size(), QSize(100, 60));
    QVERIFY(imageEditor.saveToFile());
    QImage reloaded(imagePath);
    QCOMPARE(reloaded.size(), QSize(100, 60));
    imageEditor.setZoomPercent(150);
    QCOMPARE(imageEditor.zoomPercent(), 150);
    imageEditor.resetZoomToFit();
}

void TestDiary::windowExtrasPersistenceAndTools() {
    QTemporaryDir dir;
    QVERIFY(dir.isValid());
    const QString path = QDir(dir.path()).filePath(QStringLiteral("我的日记本.db"));
    DiaryWindow window;
    QVERIFY(window.loadNotebook(path, true));
    window.resize(1090, 750);
    window.show();
    QTest::qWait(20);
    qApp->processEvents();

    QTextEdit* editor = window.editorPane()->richText()->editor();
    QVERIFY(editor != nullptr);

    // 1. 模板：内置不可覆盖、自定义新增 / 应用 / 删除、宏展开插入。
    QCOMPARE(window.templateNames().size(), 10);
    QVERIFY(window.templateNames().contains(QStringLiteral("空白日记")));
    QString error;
    QVERIFY(!window.saveTemplate(QStringLiteral("空白日记"), QStringLiteral("x"), QStringLiteral("x"), &error));
    QVERIFY(!error.isEmpty());
    QVERIFY(window.saveTemplate(QStringLiteral("我的模板"), QStringLiteral("自定义说明"),
                                QStringLiteral("<p>{{title}} · {{weather}} · {{lunar}}</p>")));
    QVERIFY(window.templateNames().contains(QStringLiteral("我的模板")));
    QVERIFY(window.setDefaultTemplate(QStringLiteral("我的模板")));
    QCOMPARE(window.defaultTemplateName(), QStringLiteral("我的模板"));

    const QString templateEntry = window.createEntry(QDate(2026, 1, 5), QStringLiteral("模板插入"),
                                                     QStringLiteral("<p>前文</p>"));
    QVERIFY(!templateEntry.isEmpty());
    window.openEntry(templateEntry);
    QTextCursor endCursor(editor->document());
    endCursor.movePosition(QTextCursor::End);
    editor->setTextCursor(endCursor);
    QVERIFY(window.insertTemplate(QStringLiteral("我的模板")));
    QVERIFY(editor->toPlainText().contains(QStringLiteral("模板插入")));
    QVERIFY(editor->toPlainText().contains(QStringLiteral("晴")));
    QVERIFY(editor->toPlainText().contains(QStringLiteral("农历")));
    QVERIFY(!window.insertTemplate(QStringLiteral("不存在的模板")));
    QVERIFY(!window.removeTemplate(QStringLiteral("空白日记")));

    // 2. 纸张 / 纸纹：保存自定义、应用写入条目、设置默认与内置保护。
    QCOMPARE(window.paperNames().size(), 6);
    QVERIFY(window.paperNames().contains(QStringLiteral("横线纸")));
    DiaryPaperDef customPaper;
    customPaper.name = QStringLiteral("持久纸");
    customPaper.kind = QStringLiteral("dots");
    customPaper.baseColor = QStringLiteral("#FAFAFF");
    customPaper.lineColor = QStringLiteral("#CCCCDD");
    customPaper.spacing = 20;
    QVERIFY(window.savePaper(customPaper));
    QVERIFY(window.paperNames().contains(QStringLiteral("持久纸")));
    DiaryPaperDef builtInPaper = *findPaper(defaultPapers(), QStringLiteral("白色"));
    QVERIFY(!window.savePaper(builtInPaper, &error));
    QVERIFY(window.applyPaper(QStringLiteral("我的模板")) == false);
    QVERIFY(window.applyPaper(QStringLiteral("持久纸")));
    QCOMPARE(window.currentPaperName(), QStringLiteral("持久纸"));
    QCOMPARE(window.notebook().findEntry(window.currentEntryId())->paper, QStringLiteral("持久纸"));
    QCOMPARE(window.editorPane()->richText()->paper().name, QStringLiteral("持久纸"));
    QCOMPARE(window.editorPane()->richText()->paper().kind, QStringLiteral("dots"));
    QVERIFY(window.applyPaper(QStringLiteral("横线纸")));
    QCOMPARE(window.editorPane()->richText()->paper().kind, QStringLiteral("lines"));
    QVERIFY(window.setDefaultPaper(QStringLiteral("持久纸")));
    QCOMPARE(window.defaultPaperName(), QStringLiteral("持久纸"));
    QVERIFY(!window.removePaper(QStringLiteral("白色")));
    QVERIFY(window.applyPaper(QStringLiteral("横线纸")));

    // 3. 样式：保存自定义、应用整段重置、Markdown 映射、删除保护。
    QCOMPARE(window.styleNames().size(), 7);
    DiaryStyleDef customStyle;
    customStyle.name = QStringLiteral("持久样式");
    customStyle.headingLevel = 2;
    customStyle.fontScale = 1.4;
    customStyle.bold = true;
    customStyle.italic = true;
    customStyle.color = QStringLiteral("#112233");
    customStyle.lineHeight = 150;
    QVERIFY(window.saveStyle(customStyle));
    QVERIFY(window.styleNames().contains(QStringLiteral("持久样式")));
    DiaryStyleDef builtInStyle = *findStyle(defaultStyles(), QStringLiteral("正文"));
    QVERIFY(!window.saveStyle(builtInStyle, &error));
    editor->setPlainText(QStringLiteral("第一段\n第二段"));
    QTextCursor blockSelection(editor->document());
    blockSelection.select(QTextCursor::Document);
    editor->setTextCursor(blockSelection);
    window.applyParagraphStyle(QStringLiteral("标题 1"));
    QCOMPARE(window.currentStyleName(), QStringLiteral("标题 1"));
    QCOMPARE(editor->document()->findBlockByNumber(0).blockFormat().headingLevel(), 1);
    QCOMPARE(editor->document()->findBlockByNumber(1).blockFormat().headingLevel(), 1);
    QVERIFY(editor->document()->findBlockByNumber(0).begin().fragment().charFormat().fontWeight() == QFont::Bold);
    QVERIFY(editor->document()->findBlockByNumber(1).begin().fragment().charFormat().fontWeight() == QFont::Bold);
    window.applyParagraphStyle(QStringLiteral("持久样式"));
    QCOMPARE(window.currentStyleName(), QStringLiteral("标题 2"));
    QCOMPARE(editor->document()->findBlockByNumber(0).blockFormat().headingLevel(), 2);
    QVERIFY(editor->document()->findBlockByNumber(0).begin().fragment().charFormat().fontItalic());
    QCOMPARE(editor->document()->findBlockByNumber(0).begin().fragment().charFormat().foreground().color(),
             QColor(0x11, 0x22, 0x33));
    window.applyParagraphStyle(QStringLiteral("正文"));
    QCOMPARE(editor->document()->findBlockByNumber(0).blockFormat().headingLevel(), 0);
    QVERIFY(!window.removeStyle(QStringLiteral("正文")));

    // 4. 自定义工具栏：命令白名单过滤、持久化与空列表回退默认。
    QCOMPARE(window.toolbarCommands().size(), 27);
    QCOMPARE(window.availableToolbarCommands().size(), 38);
    window.setToolbarCommands({QStringLiteral("format.bold"), QStringLiteral("insert.lunarDate"),
                               QStringLiteral("unknown.command"), QStringLiteral("format.bold")});
    QCOMPARE(window.toolbarCommands(),
             QStringList({QStringLiteral("format.bold"), QStringLiteral("insert.lunarDate")}));
    QCOMPARE(window.editorPane()->formatBar()->commands(),
             QStringList({QStringLiteral("format.bold"), QStringLiteral("insert.lunarDate")}));
    window.setToolbarCommands(QStringList({QStringLiteral("bad.only")}));
    QCOMPARE(window.toolbarCommands().size(), 27);

    // 5. 格式刷：单次与连续模式。
    editor->setPlainText(QStringLiteral("红色文本 目标文本"));
    QTextCursor sourceSelection(editor->document());
    sourceSelection.setPosition(0);
    sourceSelection.setPosition(4, QTextCursor::KeepAnchor);
    QTextCharFormat sourceFormat;
    sourceFormat.setFontWeight(QFont::Bold);
    sourceFormat.setFontItalic(true);
    sourceFormat.setForeground(QColor(0xCC, 0x00, 0x00));
    sourceSelection.mergeCharFormat(sourceFormat);
    editor->setTextCursor(sourceSelection);
    QTextCursor sourceCaret(editor->document());
    sourceCaret.setPosition(1);
    editor->setTextCursor(sourceCaret);
    QVERIFY(window.startFormatPainter(false));
    QVERIFY(window.formatPainterActive());
    QVERIFY(!window.formatPainterContinuous());
    QVERIFY(window.editorPane()->formatBar()->painterActive());
    QTextCursor targetSelection(editor->document());
    targetSelection.setPosition(5);
    targetSelection.setPosition(7, QTextCursor::KeepAnchor);
    editor->setTextCursor(targetSelection);
    QVERIFY(window.applyFormatPainterToSelection());
    QVERIFY(!window.formatPainterActive());
    QTextCursor probe(editor->document());
    probe.setPosition(7);
    const QTextCharFormat painted = probe.charFormat();
    QVERIFY(painted.fontWeight() == QFont::Bold);
    QVERIFY(painted.fontItalic());
    QCOMPARE(painted.foreground().color(), QColor(0xCC, 0x00, 0x00));
    // 连续模式保持激活，直到 Esc / cancel。
    QVERIFY(window.startFormatPainter(true));
    QVERIFY(window.formatPainterContinuous());
    QTextCursor target2(editor->document());
    target2.setPosition(7);
    target2.setPosition(9, QTextCursor::KeepAnchor);
    editor->setTextCursor(target2);
    QVERIFY(window.applyFormatPainterToSelection());
    QVERIFY(window.formatPainterActive());
    QVERIFY(window.formatPainterContinuous());
    window.cancelFormatPainter();
    QVERIFY(!window.formatPainterActive());
    QVERIFY(!window.editorPane()->formatBar()->painterActive());

    // 6. 简繁转换：选区转换与还原、整篇转换、Markdown 模式。
    editor->setPlainText(QStringLiteral("汉语测试"));
    QTextCursor convertSelection(editor->document());
    convertSelection.setPosition(0);
    convertSelection.setPosition(2, QTextCursor::KeepAnchor);
    editor->setTextCursor(convertSelection);
    QVERIFY(window.convertEditorText(true) > 0);
    QCOMPARE(editor->toPlainText(), QStringLiteral("漢語测试"));
    QVERIFY(window.convertEditorText(false) > 0);
    QCOMPARE(editor->toPlainText(), QStringLiteral("汉语测试"));
    editor->setPlainText(QStringLiteral("汉语测试"));
    window.convertEditorText(true);
    QCOMPARE(editor->toPlainText(), QStringLiteral("漢語測試"));
    window.convertEditorText(false);
    QCOMPARE(editor->toPlainText(), QStringLiteral("汉语测试"));

    // 7. 插入农历日期命令。
    editor->setPlainText(QString());
    window.handleCommand(QStringLiteral("insert.lunarDate"));
    QVERIFY(editor->toPlainText().startsWith(QStringLiteral("农历")));

    // 8. Word 分页视图：长文多页渲染、翻页 / 缩放 / 滚动、退出恢复编辑。
    QString longText;
    for (int i = 0; i < 120; ++i) {
        longText += QStringLiteral("第 %1 段：这是用于测试分页视图的长文本内容，需要足够长才能产生多页显示效果。\n").arg(i + 1);
    }
    editor->setPlainText(longText);
    window.setPageViewEnabled(true);
    QVERIFY(window.pageViewEnabled());
    QVERIFY(window.editorPane()->pageViewEnabled());
    QVERIFY(window.pageCount() >= 2);
    QVERIFY(window.editorPane()->pageView()->isVisible());
    QVERIFY(!window.editorPane()->richText()->isVisible());
    const QImage pageImage = window.pageView()->renderPage(0, 1.0);
    QVERIFY(!pageImage.isNull());
    QCOMPARE(pageImage.size(), QSize(794, 1123));
    const QImage previewImage = window.pageView()->renderPage(1, 0.5);
    QCOMPARE(previewImage.size(), QSize(397, 562));
    window.pageView()->setCurrentPage(1);
    QCOMPARE(window.pageView()->currentPage(), 1);
    window.pageView()->setZoomPercent(80);
    QCOMPARE(window.pageView()->zoomPercent(), 80);
    window.pageView()->setScrollOffset(500);
    QVERIFY(window.pageView()->scrollOffset() >= 0);
    window.handleCommand(QStringLiteral("view.pageView"));
    QVERIFY(!window.pageViewEnabled());
    QVERIFY(window.editorPane()->richText()->isVisible());

    // Markdown 模式简繁转换与样式映射。
    QVERIFY(window.toggleMarkdownMode());
    QVERIFY(window.isMarkdownMode());
    QPlainTextEdit* markdownSource = window.editorPane()->markdownEditor()->source();
    QVERIFY(markdownSource != nullptr);
    markdownSource->setPlainText(QStringLiteral("汉语测试"));
    QVERIFY(window.convertEditorText(true) > 0);
    QCOMPARE(markdownSource->toPlainText(), QStringLiteral("漢語測試"));
    QVERIFY(window.convertEditorText(false) > 0);
    QCOMPARE(markdownSource->toPlainText(), QStringLiteral("汉语测试"));
    markdownSource->setPlainText(QStringLiteral("正文\n第二行"));
    QTextCursor mdCursor(markdownSource->document()->firstBlock());
    markdownSource->setTextCursor(mdCursor);
    window.applyParagraphStyle(QStringLiteral("标题 1"));
    QVERIFY(markdownSource->toPlainText().startsWith(QStringLiteral("# ")));
    window.applyParagraphStyle(QStringLiteral("正文"));
    QVERIFY(!markdownSource->toPlainText().startsWith(QStringLiteral("# ")));
    QVERIFY(!window.toggleMarkdownMode());
    QVERIFY(!window.isMarkdownMode());

    // 9. 配置与条目纸张持久化到磁盘，并在重新打开时恢复。
    QVERIFY(window.saveTemplate(QStringLiteral("持久模板"), QStringLiteral("描述"),
                                QStringLiteral("<p>{{date}}</p>")));
    QVERIFY(window.setDefaultTemplate(QStringLiteral("持久模板")));
    QVERIFY(window.setDefaultPaper(QStringLiteral("持久纸")));
    QVERIFY(window.applyPaper(QStringLiteral("横线纸")));
    window.setToolbarCommands({QStringLiteral("format.bold"), QStringLiteral("insert.lunarDate")});
    window.setBirthDate(QDate(1992, 3, 14));
    QVERIFY(window.saveNotebook(false));
    window.close();

    DiaryWindow reopened;
    QVERIFY(reopened.loadNotebook(path, false));
    QVERIFY(reopened.templateNames().contains(QStringLiteral("持久模板")));
    QCOMPARE(reopened.defaultTemplateName(), QStringLiteral("持久模板"));
    QVERIFY(reopened.paperNames().contains(QStringLiteral("持久纸")));
    QCOMPARE(reopened.defaultPaperName(), QStringLiteral("持久纸"));
    QVERIFY(reopened.styleNames().contains(QStringLiteral("持久样式")));
    QCOMPARE(reopened.toolbarCommands(),
             QStringList({QStringLiteral("format.bold"), QStringLiteral("insert.lunarDate")}));
    QCOMPARE(reopened.birthDate(), QDate(1992, 3, 14));
    QCOMPARE(reopened.notebook().findEntry(templateEntry)->paper, QStringLiteral("横线纸"));
    reopened.openEntry(templateEntry);
    QCOMPARE(reopened.currentPaperName(), QStringLiteral("横线纸"));
    QCOMPARE(reopened.editorPane()->richText()->paper().kind, QStringLiteral("lines"));
    QVERIFY(reopened.removeStyle(QStringLiteral("持久样式")));
    QVERIFY(reopened.removePaper(QStringLiteral("持久纸")));
    QVERIFY(reopened.removeTemplate(QStringLiteral("持久模板")));
    reopened.close();

    // 10. v1 旧配置迁移：旧的 editorToolbar=false 与旧版 21 命令列表升级为默认可见 + 新工具栏。
    QFile legacyFile(QDir(dir.path()).filePath(QStringLiteral("eldiary-config.json")));
    QVERIFY(legacyFile.open(QIODevice::WriteOnly | QIODevice::Truncate));
    legacyFile.write("{\"skin\":\"Default\",\"editorToolbar\":false,"
                     "\"toolbarCommands\":[\"format.bold\",\"insert.date\"]}");
    legacyFile.close();
    DiaryWindow migrated;
    QVERIFY(migrated.loadNotebook(path, false));
    QVERIFY(migrated.editorToolbarVisible());
    QVERIFY(migrated.editorPane()->formatBarVisible());
    QCOMPARE(migrated.toolbarCommands().size(), 27);
    QVERIFY(migrated.toolbarCommands().contains(QStringLiteral("edit.undo")));
    QVERIFY(migrated.toolbarCommands().contains(QStringLiteral("format.fontIncrease")));
    QVERIFY(migrated.toolbarCommands().contains(QStringLiteral("insert.todo")));
    migrated.close();
}

void TestDiary::mcpServerReadsAndWritesEdf() {
    QTemporaryDir dir;
    QVERIFY(dir.isValid());
    const QString path = QDir(dir.path()).filePath(QStringLiteral("mcp.db"));
    DiaryNotebook notebook = DiaryNotebook::createSample();
    QString error;
    QVERIFY2(notebook.saveToFile(path, &error), qPrintable(error));

    QString exe = QCoreApplication::applicationDirPath() + QStringLiteral("/../ElDiaryMcp");
#ifdef Q_OS_WIN
    exe += QStringLiteral(".exe");
#endif
    if (!QFileInfo::exists(exe)) {
        exe = QCoreApplication::applicationDirPath() + QStringLiteral("/../diary/ElDiaryMcp");
#ifdef Q_OS_WIN
        exe += QStringLiteral(".exe");
#endif
    }
    QVERIFY2(QFileInfo::exists(exe), qPrintable(exe));
    QProcess process;
    process.start(exe, QStringList());
    QVERIFY(process.waitForStarted(5000));

    auto send = [&process](const QJsonObject& request) -> QJsonObject {
        process.write(QJsonDocument(request).toJson(QJsonDocument::Compact) + QByteArray("\n"));
        process.waitForBytesWritten(3000);
        QByteArray line;
        while (line.trimmed().isEmpty()) {
            if (!process.waitForReadyRead(5000)) break;
            line = process.readLine();
        }
        return QJsonDocument::fromJson(line).object();
    };
    auto makeRequest = [](const QString& method, const QJsonValue& params, int id) {
        QJsonObject request;
        request.insert(QStringLiteral("jsonrpc"), QStringLiteral("2.0"));
        request.insert(QStringLiteral("id"), id);
        request.insert(QStringLiteral("method"), method);
        if (!params.isUndefined()) request.insert(QStringLiteral("params"), params);
        return request;
    };
    auto callTool = [&](const QString& name, const QJsonObject& arguments, int id) {
        QJsonObject params;
        params.insert(QStringLiteral("name"), name);
        params.insert(QStringLiteral("arguments"), arguments);
        return send(makeRequest(QStringLiteral("tools/call"), params, id));
    };
    auto toolJson = [](const QJsonObject& response) {
        const QJsonObject result = response.value(QStringLiteral("result")).toObject();
        const QJsonArray content = result.value(QStringLiteral("content")).toArray();
        if (content.isEmpty()) return QJsonObject();
        return QJsonDocument::fromJson(content.first().toObject().value(QStringLiteral("text")).toString().toUtf8()).object();
    };

    const QJsonObject init = send(makeRequest(QStringLiteral("initialize"), QJsonObject(), 1));
    QCOMPARE(init.value(QStringLiteral("result")).toObject().value(QStringLiteral("serverInfo")).toObject()
                 .value(QStringLiteral("name")).toString(), QStringLiteral("eldiary-mcp"));
    const QJsonObject tools = send(makeRequest(QStringLiteral("tools/list"), QJsonObject(), 2));
    QVERIFY(tools.value(QStringLiteral("result")).toObject().value(QStringLiteral("tools")).toArray().size() >= 10);

    const QJsonObject listResult = callTool(QStringLiteral("list_entries"),
                                            QJsonObject{{QStringLiteral("path"), path}}, 3);
    QCOMPARE(toolJson(listResult).value(QStringLiteral("count")).toInt(), 32);

    const QJsonObject createResult = callTool(
        QStringLiteral("create_entry"),
        QJsonObject{{QStringLiteral("path"), path}, {QStringLiteral("title"), QStringLiteral("MCP 新建")},
                    {QStringLiteral("content"), QStringLiteral("你好，MCP")}}, 4);
    const QString newId = toolJson(createResult).value(QStringLiteral("id")).toString();
    QVERIFY(!newId.isEmpty());

    const QJsonObject readResult = callTool(
        QStringLiteral("read_entry"), QJsonObject{{QStringLiteral("path"), path}, {QStringLiteral("id"), newId}}, 5);
    QCOMPARE(toolJson(readResult).value(QStringLiteral("title")).toString(), QStringLiteral("MCP 新建"));
    QVERIFY(toolJson(readResult).value(QStringLiteral("content")).toString().contains(QStringLiteral("你好，MCP")));

    const QJsonObject searchResult = callTool(
        QStringLiteral("search_entries"), QJsonObject{{QStringLiteral("path"), path}, {QStringLiteral("keyword"), QStringLiteral("MCP")}}, 6);
    QVERIFY(toolJson(searchResult).value(QStringLiteral("hits")).toArray().size() >= 1);

    const QJsonObject updateResult = callTool(
        QStringLiteral("update_entry"),
        QJsonObject{{QStringLiteral("path"), path}, {QStringLiteral("id"), newId},
                    {QStringLiteral("title"), QStringLiteral("MCP 修改")},
                    {QStringLiteral("tags"), QJsonArray{QStringLiteral("工作笔记")}},
                    {QStringLiteral("starred"), true}}, 7);
    QCOMPARE(toolJson(updateResult).value(QStringLiteral("title")).toString(), QStringLiteral("MCP 修改"));
    QVERIFY(toolJson(updateResult).value(QStringLiteral("starred")).toBool());

    const QJsonObject deleteResult = callTool(
        QStringLiteral("delete_entry"), QJsonObject{{QStringLiteral("path"), path}, {QStringLiteral("id"), newId}}, 8);
    QCOMPARE(toolJson(deleteResult).value(QStringLiteral("ok")).toBool(), true);

    const QJsonObject statsResult = callTool(QStringLiteral("stats"), QJsonObject{{QStringLiteral("path"), path}}, 9);
    QVERIFY(toolJson(statsResult).value(QStringLiteral("writingDays")).toInt() >= 20);

    process.write("{\"jsonrpc\":\"2.0\",\"id\":10,\"method\":\"unknown\"}\n");
    process.waitForBytesWritten(3000);
    QByteArray errorLine;
    while (errorLine.trimmed().isEmpty()) {
        if (!process.waitForReadyRead(5000)) break;
        errorLine = process.readLine();
    }
    QCOMPARE(QJsonDocument::fromJson(errorLine).object().value(QStringLiteral("error")).toObject()
                 .value(QStringLiteral("code")).toInt(), -32601);

    process.closeWriteChannel();
    process.waitForFinished(5000);
    if (process.state() != QProcess::NotRunning) {
        process.kill();
        process.waitForFinished(2000);
    }

    DiaryNotebook reloaded;
    QVERIFY(DiaryNotebook::loadFromFile(path, &reloaded));
    const DiaryEntry* deletedEntry = reloaded.findEntry(newId);
    QVERIFY(deletedEntry != nullptr);
    QVERIFY(deletedEntry->deleted);
    QCOMPARE(deletedEntry->title, QStringLiteral("MCP 修改"));

    const QString encPath = QDir(dir.path()).filePath(QStringLiteral("mcp-enc.db"));
    QVERIFY2(notebook.saveToFile(encPath, &error, QStringLiteral("mcp-pass")), qPrintable(error));
    QProcess encProcess;
    encProcess.start(exe, QStringList());
    QVERIFY(encProcess.waitForStarted(5000));
    auto sendTo = [](QProcess& proc, const QJsonObject& request) -> QJsonObject {
        proc.write(QJsonDocument(request).toJson(QJsonDocument::Compact) + QByteArray("\n"));
        proc.waitForBytesWritten(3000);
        QByteArray line;
        while (line.trimmed().isEmpty()) {
            if (!proc.waitForReadyRead(5000)) break;
            line = proc.readLine();
        }
        return QJsonDocument::fromJson(line).object();
    };
    QJsonObject params;
    params.insert(QStringLiteral("name"), QStringLiteral("list_entries"));
    params.insert(QStringLiteral("arguments"), QJsonObject{{QStringLiteral("path"), encPath}});
    const QJsonObject denied = sendTo(encProcess, makeRequest(QStringLiteral("tools/call"), params, 1));
    QCOMPARE(denied.value(QStringLiteral("result")).toObject().value(QStringLiteral("isError")).toBool(), true);
    params.insert(QStringLiteral("arguments"),
                  QJsonObject{{QStringLiteral("path"), encPath}, {QStringLiteral("password"), QStringLiteral("mcp-pass")}});
    const QJsonObject allowed = sendTo(encProcess, makeRequest(QStringLiteral("tools/call"), params, 2));
    QCOMPARE(allowed.value(QStringLiteral("result")).toObject().value(QStringLiteral("isError")).toBool(), false);
    encProcess.closeWriteChannel();
    encProcess.waitForFinished(5000);
    if (encProcess.state() != QProcess::NotRunning) {
        encProcess.kill();
        encProcess.waitForFinished(2000);
    }
}

QTEST_MAIN(TestDiary)
#include "test_diary.moc"
