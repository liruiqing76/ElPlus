#include "DiaryModel.h"
#include "DiaryPages.h"
#include "DiarySkin.h"
#include "DiaryWidgets.h"
#include "DiaryWindow.h"

#include <ElPlus/ElTheme.h>

#include <QApplication>
#include <QDir>
#include <QFile>
#include <QSignalSpy>
#include <QTemporaryDir>
#include <QTextEdit>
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
    const QString path = QDir(dir.path()).filePath(QStringLiteral("我的日记本.edf"));
    QVERIFY2(notebook.saveToFile(path, &error), qPrintable(error));
    DiaryNotebook loaded;
    QVERIFY2(DiaryNotebook::loadFromFile(path, &loaded, &error), qPrintable(error));
    QCOMPARE(loaded.entries.size(), notebook.entries.size());

    DiaryNotebook broken;
    QVERIFY(!DiaryNotebook::deserialize(QStringLiteral("not json"), &broken, &error));
    QVERIFY(!error.isEmpty());
    QVERIFY(!DiaryNotebook::loadFromFile(QDir(dir.path()).filePath(QStringLiteral("missing.edf")), &broken, &error));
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
    QCOMPARE(templates.templates().size(), 5);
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
    const QString path = QDir(dir.path()).filePath(QStringLiteral("我的日记本.edf"));

    DiaryWindow window;
    QVERIFY(window.loadNotebook(path, true));
    window.resize(1090, 750);
    window.show();
    QTest::qWait(20);
    qApp->processEvents();

    QCOMPARE(window.notebook().totalCount(), 32);
    QVERIFY(QFile::exists(path));
    QCOMPARE(window.currentPage(), QStringLiteral("diary"));
    QVERIFY(window.titleBar()->windowTitleText().contains(QStringLiteral("我的日记本.edf")));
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
    const QString path = QDir(dir.path()).filePath(QStringLiteral("我的日记本.edf"));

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
    const QString path = QDir(dir.path()).filePath(QStringLiteral("我的日记本.edf"));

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
    window.applySkin(QStringLiteral("Default"));
    QCOMPARE(DiarySkin::currentName(), QStringLiteral("Default"));

    window.setRailVisible(false);
    QCOMPARE(window.sidebar()->x(), 0);
    window.setRailVisible(true);
    QCOMPARE(window.sidebar()->x(), 48);

    window.setAutoSaveEnabled(false);
    QVERIFY(!window.autoSaveEnabled());
    window.setAutoSaveEnabled(true);
    window.setEditorToolbarVisible(true);
    QVERIFY(window.editorToolbarVisible());
    window.close();
}

void TestDiary::windowFormattingTemplatesAndCommands() {
    QTemporaryDir dir;
    QVERIFY(dir.isValid());
    const QString path = QDir(dir.path()).filePath(QStringLiteral("我的日记本.edf"));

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

    window.handleCommand(QStringLiteral("view.toolbar"));
    QVERIFY(window.editorPane()->formatBarVisible());
    QVERIFY(window.editorPane()->formatBar()->isVisible());
    QCOMPARE(window.editorPane()->richText()->y(), 80);
    window.handleCommand(QStringLiteral("view.toolbar"));
    QVERIFY(!window.editorPane()->formatBarVisible());
    QCOMPARE(window.editorPane()->richText()->y(), 54);

    window.handleCommand(QStringLiteral("diary.new"));
    QCOMPARE(window.notebook().totalCount(), before + 2);
    QVERIFY(window.saveNotebook(false));
    window.close();
}

QTEST_MAIN(TestDiary)
#include "test_diary.moc"
