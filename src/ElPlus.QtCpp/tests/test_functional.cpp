#include "DiaryDialogs.h"
#include "DiaryMemory.h"
#include "DiaryModel.h"
#include "DiarySkin.h"
#include "DiaryWidgets.h"
#include "DiaryWindow.h"

#include <ElPlus/ElTheme.h>

#include <QApplication>
#include <QDate>
#include <QDir>
#include <QFile>
#include <QFileInfo>
#include <QFont>
#include <QImage>
#include <QLineEdit>
#include <QPixmapCache>
#include <QPlainTextEdit>
#include <QTemporaryDir>
#include <QTextBlock>
#include <QTextCursor>
#include <QTextDocument>
#include <QTextEdit>
#include <QTextFragment>
#include <QtTest>

using namespace DiaryUi;

namespace {

bool openFunctionalWindow(DiaryWindow& window, const QString& path, bool createIfMissing = true) {
    if (!window.loadNotebook(path, createIfMissing)) return false;
    window.resize(1090, 750);
    window.show();
    QTest::qWait(25);
    qApp->processEvents();
    return true;
}

bool clickFormatCommand(DiaryWindow& window, const QString& command) {
    DiaryFormatBar* bar = window.editorPane()->formatBar();
    if (bar == nullptr || !bar->isVisible()) return false;
    const QList<QPair<QRectF, QString>> rects = bar->buttonRects();
    for (const QPair<QRectF, QString>& item : rects) {
        if (item.second != command) continue;
        const QRectF rect = item.first;
        if (rect.right() < 292.0 || rect.left() > bar->width()) return false;
        const QPoint point = rect.center().toPoint();
        QTest::mouseMove(bar, point);
        QTest::mouseClick(bar, Qt::LeftButton, Qt::NoModifier, point);
        qApp->processEvents();
        return true;
    }
    return false;
}

bool hasBoldTextInRange(QTextDocument* document, int start, int end) {
    if (document == nullptr) return false;
    for (QTextBlock block = document->findBlock(start); block.isValid() && block.position() < end;
         block = block.next()) {
        for (QTextBlock::iterator it = block.begin(); !it.atEnd(); ++it) {
            const QTextFragment fragment = it.fragment();
            if (!fragment.isValid()) continue;
            const int fragmentStart = fragment.position();
            const int fragmentEnd = fragmentStart + fragment.length();
            if (fragmentEnd <= start || fragmentStart >= end) continue;
            if (fragment.text().trimmed().isEmpty()) continue;
            if (fragment.charFormat().fontWeight() >= QFont::Bold) return true;
        }
    }
    return false;
}

bool hasExplicitPointSizeInRange(QTextDocument* document, int start, int end) {
    if (document == nullptr) return false;
    for (QTextBlock block = document->findBlock(start); block.isValid() && block.position() < end;
         block = block.next()) {
        for (QTextBlock::iterator it = block.begin(); !it.atEnd(); ++it) {
            const QTextFragment fragment = it.fragment();
            if (!fragment.isValid()) continue;
            const int fragmentStart = fragment.position();
            const int fragmentEnd = fragmentStart + fragment.length();
            if (fragmentEnd <= start || fragmentStart >= end) continue;
            if (fragment.text().trimmed().isEmpty()) continue;
            if (fragment.charFormat().fontPointSize() > 0.0) return true;
        }
    }
    return false;
}

struct TreeEntryHit {
    QString id;
    QPoint point;
};

TreeEntryHit firstTreeEntry(DiaryWindow& window) {
    TreeEntryHit hit;
    DiaryTreeWidget* tree = window.sidebar()->tree();
    if (tree == nullptr) return hit;
    for (int y = 5; y < tree->height(); y += 18) {
        const QString id = tree->entryAt(QPoint(80, y));
        if (!id.isEmpty()) {
            hit.id = id;
            hit.point = QPoint(80, y);
            break;
        }
    }
    return hit;
}

} // namespace

class TestFunctional : public QObject {
    Q_OBJECT
private slots:
    void initTestCase();
    void init();
    void navigationWritingAndToolbarFlow();
    void searchSaveAndReopenFlow();
    void markdownPreviewAndPageViewFlow();
    void memoryStaysUnder100Mb();
};

void TestFunctional::initTestCase() {
    QVERIFY(qApp != nullptr);
    configureMemoryBudget();
    QCOMPARE(QPixmapCache::cacheLimit(), 16 * 1024);
    // 在支持 Job Object 的平台（Windows）上把功能测试进程硬限制在 100 MB 内；
    // 嵌套 Job 受限时跳过硬限制，后面的用例仍会断言实际内存用量。
    const bool limited = limitProcessMemoryMb(100);
#ifdef Q_OS_WIN
    QVERIFY2(limited, "Windows Job Object 100 MB 内存硬限制设置失败");
#else
    QVERIFY(!limited);
#endif
    if (limited) QCOMPARE(processMemoryLimitMb(), 100);
}

void TestFunctional::init() {
    DiarySkin::apply(QStringLiteral("Default"));
}

void TestFunctional::navigationWritingAndToolbarFlow() {
    QTemporaryDir dir;
    QVERIFY(dir.isValid());
    const QString path = QDir(dir.path()).filePath(QStringLiteral("navigation.db"));

    DiaryWindow window;
    QVERIFY(openFunctionalWindow(window, path));
    QCOMPARE(window.notebook().totalCount(), 32);

    // 鼠标点击左侧导航栏：首页 → 日历 → 日记。
    DiaryNavRail* rail = window.navRail();
    QVERIFY(rail != nullptr);
    const QStringList pages = {QStringLiteral("home"), QStringLiteral("calendar"),
                               QStringLiteral("diary")};
    for (const QString& page : pages) {
        const QRectF rect = rail->itemRect(page);
        QVERIFY2(rect.isValid(), qPrintable(page));
        QTest::mouseClick(rail, Qt::LeftButton, Qt::NoModifier, rect.center().toPoint());
        QTest::qWait(20);
        qApp->processEvents();
        QCOMPARE(window.currentPage(), page);
    }

    // 点击侧栏「写今天的日记」新建今日条目。
    DiarySidebar* sidebar = window.sidebar();
    QVERIFY(sidebar != nullptr);
    QVERIFY(sidebar->todayRect().isValid());
    QTest::mouseClick(sidebar, Qt::LeftButton, Qt::NoModifier,
                      sidebar->todayRect().center().toPoint());
    QTest::qWait(30);
    qApp->processEvents();
    QVERIFY(!window.currentEntryId().isEmpty());
    const DiaryEntry* todayEntry = window.notebook().findEntry(window.currentEntryId());
    QVERIFY(todayEntry != nullptr);
    QCOMPARE(todayEntry->date(), QDate::currentDate());
    QVERIFY(window.notebook().countForDate(QDate::currentDate()) >= 1);

    // 真实键盘输入到富文本编辑器。
    QTextEdit* rich = window.editorPane()->richText()->editor();
    QVERIFY(rich != nullptr);
    rich->setFocus();
    QTest::qWait(10);
    QTest::keyClicks(rich, QStringLiteral("functional flow typing 123"));
    QTest::qWait(20);
    qApp->processEvents();
    QVERIFY(rich->toPlainText().contains(QStringLiteral("functional flow typing 123")));

    // Ctrl+A 全选 → 鼠标点击格式工具栏加粗按钮 → 点击 A+ 放大字号。
    QTest::keyClick(rich, Qt::Key_A, Qt::ControlModifier);
    QVERIFY(rich->textCursor().hasSelection());
    QVERIFY(rich->textCursor().selectedText().contains(QStringLiteral("functional flow typing")));
    DiaryFormatBar* formatBar = window.editorPane()->formatBar();
    QVERIFY(formatBar != nullptr);
    QVERIFY(formatBar->isVisible());
    QVERIFY(clickFormatCommand(window, QStringLiteral("format.bold")));
    const int selStart = rich->textCursor().selectionStart();
    const int selEnd = rich->textCursor().selectionEnd();
    QVERIFY(hasBoldTextInRange(rich->document(), selStart, selEnd));
    const QString presetBefore = formatBar->currentFontSize();
    QVERIFY(clickFormatCommand(window, QStringLiteral("format.fontIncrease")));
    QVERIFY(!presetBefore.isEmpty());
    QVERIFY(formatBar->currentFontSize() != presetBefore);
    QVERIFY(hasExplicitPointSizeInRange(rich->document(), selStart, selEnd));

    // Ctrl+= 放大到 110%，Ctrl+0 还原 100%。
    QTest::keyClick(rich, Qt::Key_Equal, Qt::ControlModifier);
    qApp->processEvents();
    QCOMPARE(window.editorZoom(), 110);
    QCOMPARE(window.statusBar()->zoomPercent(), 110);
    QTest::keyClick(rich, Qt::Key_0, Qt::ControlModifier);
    qApp->processEvents();
    QCOMPARE(window.editorZoom(), 100);
    QCOMPARE(window.statusBar()->zoomPercent(), 100);
    window.close();
}

void TestFunctional::searchSaveAndReopenFlow() {
    QTemporaryDir dir;
    QVERIFY(dir.isValid());
    const QString path = QDir(dir.path()).filePath(QStringLiteral("search.db"));
    const QString marker = QStringLiteral("functionalsearchmarker");
    QString savedEntryId;

    {
        DiaryWindow window;
        QVERIFY(openFunctionalWindow(window, path));
        const int beforeCount = window.notebook().totalCount();
        QTextEdit* rich = window.editorPane()->richText()->editor();
        QVERIFY(rich != nullptr);
        rich->setFocus();

        // Ctrl+N 新建条目。
        QTest::keyClick(rich, Qt::Key_N, Qt::ControlModifier);
        QTest::qWait(30);
        qApp->processEvents();
        QCOMPARE(window.notebook().totalCount(), beforeCount + 1);
        savedEntryId = window.currentEntryId();
        QVERIFY(!savedEntryId.isEmpty());

        QTest::keyClicks(rich, marker + QStringLiteral("2027"));
        QTest::qWait(20);
        qApp->processEvents();
        QVERIFY(rich->toPlainText().contains(marker));

        // Ctrl+S 保存：脏标记清除，数据库文件已写入。
        QTest::keyClick(rich, Qt::Key_S, Qt::ControlModifier);
        QTest::qWait(30);
        qApp->processEvents();
        QVERIFY(!window.isDirty());
        QVERIFY(QFileInfo(path).size() > 0);

        // 侧栏搜索框键盘输入关键字：目录树切到搜索模式并命中新条目。
        QLineEdit* searchEdit = qobject_cast<QLineEdit*>(window.sidebar()->searchBox()->editorWidget());
        QVERIFY(searchEdit != nullptr);
        searchEdit->setFocus();
        searchEdit->clear();
        QTest::keyClicks(searchEdit, marker);
        QTest::qWait(40);
        qApp->processEvents();
        QCOMPARE(window.sidebar()->tree()->mode(), DiaryTreeWidget::Mode::Search);
        QVERIFY(window.sidebar()->tree()->rowCount() >= 1);
        const TreeEntryHit hit = firstTreeEntry(window);
        QVERIFY(!hit.id.isEmpty());
        QCOMPARE(hit.id, savedEntryId);

        // 鼠标点击搜索结果打开条目。
        QTest::mouseClick(window.sidebar()->tree(), Qt::LeftButton, Qt::NoModifier, hit.point);
        QTest::qWait(30);
        qApp->processEvents();
        QCOMPARE(window.currentEntryId(), savedEntryId);
        QVERIFY(window.editorPane()->richText()->editor()->toPlainText().contains(marker));

        // 清空搜索框恢复全部目录。
        searchEdit->clear();
        QTest::qWait(20);
        qApp->processEvents();
        QCOMPARE(window.sidebar()->tree()->mode(), DiaryTreeWidget::Mode::All);
        window.close();
        qApp->processEvents();
    }

    // 关闭后重新打开日记本，确认内容与新增条目已持久化。
    DiaryWindow reopened;
    QVERIFY(openFunctionalWindow(reopened, path, false));
    QCOMPARE(reopened.notebook().totalCount(), 33);
    reopened.openEntry(savedEntryId);
    QTest::qWait(20);
    qApp->processEvents();
    QTextEdit* reopenedEditor = reopened.editorPane()->richText()->editor();
    QVERIFY(reopenedEditor != nullptr);
    QVERIFY(reopenedEditor->toPlainText().contains(marker));
    reopened.close();
}

void TestFunctional::markdownPreviewAndPageViewFlow() {
    QTemporaryDir dir;
    QVERIFY(dir.isValid());
    const QString path = QDir(dir.path()).filePath(QStringLiteral("markdown.db"));

    DiaryWindow window;
    QVERIFY(openFunctionalWindow(window, path));
    QTextEdit* rich = window.editorPane()->richText()->editor();
    QVERIFY(rich != nullptr);
    rich->setFocus();
    QTest::keyClick(rich, Qt::Key_N, Qt::ControlModifier);
    QTest::qWait(20);
    qApp->processEvents();

    // 菜单命令切换到 Markdown 模式。
    window.handleCommand(QStringLiteral("view.markdown"));
    QTest::qWait(20);
    qApp->processEvents();
    QVERIFY(window.isMarkdownMode());
    QVERIFY(window.editorPane()->markdownMode());
    QPlainTextEdit* source = window.editorPane()->markdownEditor()->source();
    QVERIFY(source != nullptr);

    // 真实键盘输入 Markdown 源码。
    source->setFocus();
    QTest::keyClick(source, Qt::Key_A, Qt::ControlModifier);
    QTest::keyClicks(source, QStringLiteral("# Functional Markdown"));
    QTest::keyClick(source, Qt::Key_Return);
    QTest::keyClicks(source, QStringLiteral("plain **bold** tail"));
    QTest::qWait(30);
    qApp->processEvents();
    QVERIFY(source->toPlainText().contains(QStringLiteral("# Functional Markdown")));
    QVERIFY(source->toPlainText().contains(QStringLiteral("**bold**")));

    const QString previewHtml = window.editorPane()->markdownEditor()->preview()->exportHtml();
    QVERIFY(previewHtml.contains(QStringLiteral("Functional Markdown")));
    QVERIFY(previewHtml.contains(QStringLiteral("<b>bold</b>")));

    // Markdown 模式下点击格式工具栏斜体按钮，为选中文本包裹 * *。
    const QString currentText = source->toPlainText();
    const int plainIndex = currentText.indexOf(QStringLiteral("plain"));
    QVERIFY(plainIndex >= 0);
    QTextCursor selection(source->document());
    selection.setPosition(plainIndex);
    selection.setPosition(plainIndex + 5, QTextCursor::KeepAnchor);
    source->setTextCursor(selection);
    QVERIFY(clickFormatCommand(window, QStringLiteral("format.italic")));
    QVERIFY(source->toPlainText().contains(QStringLiteral("*plain*")));

    // Ctrl+Shift+P 切换 Word 风格分页视图（只读）。
    QTest::keyClick(source, Qt::Key_P, Qt::ControlModifier | Qt::ShiftModifier);
    QTest::qWait(25);
    qApp->processEvents();
    QVERIFY(window.pageViewEnabled());
    QVERIFY(window.editorPane()->pageViewEnabled());
    QTest::keyClick(source, Qt::Key_P, Qt::ControlModifier | Qt::ShiftModifier);
    QTest::qWait(25);
    qApp->processEvents();
    QVERIFY(!window.pageViewEnabled());
    QVERIFY(!window.editorPane()->pageViewEnabled());

    // 切回富文本，确认 Markdown 内容转换回富文本；导出 Markdown 与图片。
    window.handleCommand(QStringLiteral("view.markdown"));
    QTest::qWait(25);
    qApp->processEvents();
    QVERIFY(!window.isMarkdownMode());
    QTextEdit* richAfter = window.editorPane()->richText()->editor();
    QVERIFY(richAfter != nullptr);
    QVERIFY(richAfter->toPlainText().contains(QStringLiteral("Functional Markdown")));
    QVERIFY(richAfter->toPlainText().contains(QStringLiteral("bold")));

    const QString mdPath = QDir(dir.path()).filePath(QStringLiteral("functional.md"));
    QVERIFY(window.exportMarkdownFile(mdPath));
    QFile mdFile(mdPath);
    QVERIFY(mdFile.open(QIODevice::ReadOnly | QIODevice::Text));
    const QString exported = QString::fromUtf8(mdFile.readAll());
    mdFile.close();
    QVERIFY(exported.contains(QStringLiteral("Functional Markdown")));

    const QString pngPath = QDir(dir.path()).filePath(QStringLiteral("functional.png"));
    QVERIFY(window.exportEntryImage(pngPath));
    QVERIFY(QFileInfo(pngPath).size() > 0);
    const QImage exportedImage(pngPath);
    QVERIFY(!exportedImage.isNull());
    window.close();
}

void TestFunctional::memoryStaysUnder100Mb() {
    // 环境变量内存上限约定与像素缓存预算。
    const QByteArray previousLimit = qgetenv("ELDIARY_MEMORY_LIMIT_MB");
    qputenv("ELDIARY_MEMORY_LIMIT_MB", "64");
    QCOMPARE(memoryLimitFromEnvironment(), 64);
    if (previousLimit.isEmpty()) qunsetenv("ELDIARY_MEMORY_LIMIT_MB");
    else qputenv("ELDIARY_MEMORY_LIMIT_MB", previousLimit);

    configureMemoryBudget();
    QCOMPARE(QPixmapCache::cacheLimit(), 16 * 1024);
    const bool limited = limitProcessMemoryMb(100);
    if (limited) QCOMPARE(processMemoryLimitMb(), 100);

    QTemporaryDir dir;
    QVERIFY(dir.isValid());
    const QString path = QDir(dir.path()).filePath(QStringLiteral("memory.db"));

    DiaryWindow window;
    QVERIFY(openFunctionalWindow(window, path));

    // 连续新建 / 输入 / 切换主题 / 导出，覆盖典型使用路径的内存峰值。
    for (int i = 0; i < 4; ++i) {
        window.handleCommand(QStringLiteral("diary.new"));
        QTest::qWait(10);
        QTextEdit* editor = window.editorPane()->richText()->editor();
        QVERIFY(editor != nullptr);
        QTest::keyClicks(editor, QStringLiteral("memory budget flow %1").arg(i));
        window.handleCommand(i % 2 == 0 ? QStringLiteral("view.dark") : QStringLiteral("view.warmPaper"));
        qApp->processEvents();
    }
    window.applySkin(QStringLiteral("Default"));
    QTest::qWait(30);
    qApp->processEvents();

    const QString mdPath = QDir(dir.path()).filePath(QStringLiteral("memory-export.md"));
    QVERIFY(window.exportMarkdownFile(mdPath));
    QVERIFY(QFileInfo(mdPath).size() > 0);
    const QString pngPath = QDir(dir.path()).filePath(QStringLiteral("memory-export.png"));
    QVERIFY(window.exportEntryImage(pngPath));
    QVERIFY(QFileInfo(pngPath).size() > 0);

    const DiaryMemoryStats stats = currentProcessMemory();
    if (stats.workingSetMb > 0.0) {
        QVERIFY2(stats.workingSetMb <= 100.0,
                 qPrintable(QStringLiteral("工作集 %1 MB 超过 100 MB").arg(stats.workingSetMb, 0, 'f', 1)));
        QVERIFY2(stats.privateMb <= 100.0,
                 qPrintable(QStringLiteral("私有内存 %1 MB 超过 100 MB").arg(stats.privateMb, 0, 'f', 1)));
        QVERIFY2(stats.peakWorkingSetMb <= 100.0,
                 qPrintable(QStringLiteral("峰值工作集 %1 MB 超过 100 MB").arg(stats.peakWorkingSetMb, 0, 'f', 1)));
    }
    QVERIFY(!formatMemoryStats(stats).isEmpty());
    window.close();
}

QTEST_MAIN(TestFunctional)
#include "test_functional.moc"
