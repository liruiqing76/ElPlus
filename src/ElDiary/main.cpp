#include "DiaryMemory.h"
#include "DiarySkin.h"
#include "DiaryWindow.h"

#include <ElPlus/ElTheme.h>

#include <QApplication>
#include <QCoreApplication>
#include <QDir>
#include <QImage>
#include <QPainter>
#include <QTemporaryDir>
#include <QTextStream>

#include <cstdio>

using namespace DiaryUi;

namespace {

void renderWindowToPng(DiaryWindow& window, const QString& path, const QSize& size) {
    if (window.size() != size) window.resize(size);
    qApp->processEvents();
    QImage image(size, QImage::Format_ARGB32_Premultiplied);
    image.fill(Qt::transparent);
    {
        QPainter painter(&image);
        painter.setRenderHint(QPainter::Antialiasing, true);
        window.render(&painter);
        painter.end();
    }
    image.save(path);
}

int captureScreenshots(const QString& directory) {
    QDir().mkpath(directory);
    QTemporaryDir temp;
    const QString dataPath = QDir(temp.path()).filePath(QStringLiteral("我的日记本.db"));

    DiaryWindow window;
    if (!window.loadNotebook(dataPath, true)) return 1;
    window.resize(1090, 750);
    window.show();
    qApp->processEvents();

    const QStringList skins = DiarySkin::names();
    for (const QString& skin : skins) {
        window.applySkin(skin);
        qApp->processEvents();
        renderWindowToPng(window, QDir(directory).filePath(
                                       QStringLiteral("main-%1.png").arg(skin.toLower())),
                          QSize(1090, 750));
    }

    window.applySkin(QStringLiteral("Default"));
    const QStringList pages = {QStringLiteral("home"), QStringLiteral("docs"), QStringLiteral("calendar"),
                               QStringLiteral("sync"), QStringLiteral("settings"), QStringLiteral("account")};
    for (const QString& page : pages) {
        window.setPage(page);
        qApp->processEvents();
        renderWindowToPng(window, QDir(directory).filePath(
                                       QStringLiteral("page-%1.png").arg(page)),
                          QSize(1090, 750));
    }
    window.setPage(QStringLiteral("diary"));
    window.applySkin(QStringLiteral("Default"));
    window.setEditorToolbarVisible(true);
    qApp->processEvents();
    renderWindowToPng(window, QDir(directory).filePath(QStringLiteral("main-toolbar.png")),
                      QSize(1090, 750));
    window.setEditorToolbarVisible(false);
    return 0;
}

} // namespace

int main(int argc, char** argv) {
    if (qEnvironmentVariableIsEmpty("QT_QPA_FONTDIR")
        && qEnvironmentVariable("QT_QPA_PLATFORM").contains(QStringLiteral("offscreen"), Qt::CaseInsensitive)) {
#ifdef Q_OS_WIN
        const QString fontsDir = QStringLiteral("C:/Windows/Fonts");
        if (QDir(fontsDir).exists()) qputenv("QT_QPA_FONTDIR", fontsDir.toUtf8());
#endif
    }
    QApplication app(argc, argv);
    app.setApplicationName(QStringLiteral("ElDiary"));
    app.setApplicationDisplayName(QStringLiteral("eDiary"));
    DiarySkin::apply(QStringLiteral("Default"));

    QString screenshotDir;
    QString dataPath;
    QString skinName;
    int memoryLimitMb = 0;
    const QString memoryPrefix = QStringLiteral("--memory-limit-mb=");
    const QStringList args = app.arguments();
    for (int i = 1; i < args.size(); ++i) {
        if (args.at(i) == QStringLiteral("--screenshot") && i + 1 < args.size()) {
            screenshotDir = args.at(++i);
        } else if (args.at(i) == QStringLiteral("--data") && i + 1 < args.size()) {
            dataPath = args.at(++i);
        } else if (args.at(i) == QStringLiteral("--skin") && i + 1 < args.size()) {
            skinName = args.at(++i);
        } else if (args.at(i) == QStringLiteral("--memory-limit-mb") && i + 1 < args.size()) {
            memoryLimitMb = args.at(++i).toInt();
        } else if (args.at(i).startsWith(memoryPrefix)) {
            memoryLimitMb = args.at(i).mid(memoryPrefix.size()).toInt();
        }
    }
    if (memoryLimitMb <= 0) memoryLimitMb = memoryLimitFromEnvironment();
    configureMemoryBudget();
    if (memoryLimitMb > 0 && !limitProcessMemoryMb(memoryLimitMb)) {
        QTextStream(stderr) << "ElDiary: unable to apply " << memoryLimitMb
                            << " MB process memory limit" << Qt::endl;
    }

    if (!screenshotDir.isEmpty()) return captureScreenshots(screenshotDir);

    if (!skinName.isEmpty()) DiarySkin::apply(skinName);
    if (dataPath.isEmpty()) {
        dataPath = QDir(QCoreApplication::applicationDirPath()).filePath(QStringLiteral("data/我的日记本.db"));
    }
    DiaryWindow window;
    if (!window.loadNotebook(dataPath, true)) return 1;
    window.resize(1090, 750);
    window.show();
    return app.exec();
}
