#include "DemoPages.h"
#include "DemoWindow.h"

#include <ElPlus/ElPlus.h>

#include <QApplication>
#include <QDir>
#include <QImage>
#include <QPainter>
#include <QTimer>
#include <functional>

using namespace ElPlus;

namespace {

QString screenshotPath(const QString& directory, const QString& file) {
    return QDir(directory).filePath(file);
}

void renderWidgetToPng(QWidget* widget, const QString& path, const QSize& size, const QString& theme) {
    ElTheme::apply(theme);
    qApp->processEvents();
    if (widget->size() != size) {
        widget->resize(size);
    }
    if (!widget->isVisible()) {
        widget->show();
    }
    qApp->processEvents();
    QImage image(size, QImage::Format_ARGB32_Premultiplied);
    image.fill(Qt::transparent);
    {
        QPainter painter(&image);
        painter.setRenderHint(QPainter::Antialiasing, true);
        widget->render(&painter);
        painter.end();
    }
    image.save(path);
}

void renderOverlayShowcase(const QString& directory, const QString& theme) {
    ElTheme::apply(theme);
    qApp->processEvents();
    const QSize canvasSize(1600, 900);
    QImage canvas(canvasSize, QImage::Format_ARGB32_Premultiplied);
    canvas.fill(ElTheme::color(QStringLiteral("BgPage")));
    QPainter painter(&canvas);
    painter.setRenderHint(QPainter::Antialiasing, true);

    auto paste = [&](QWidget* widget, const QPoint& position, const QSize& size, bool open) {
        QWidget host;
        host.resize(size);
        widget->resize(size);
        if (open) {
            if (auto* dialog = qobject_cast<ElDialog*>(widget)) {
                dialog->open(&host);
            } else if (auto* drawer = qobject_cast<ElDrawer*>(widget)) {
                drawer->open(&host);
            } else if (auto* box = qobject_cast<ElMessageBox*>(widget)) {
                box->open(&host);
            } else if (auto* overlay = qobject_cast<ElOverlay*>(widget)) {
                overlay->showAt(QRect(120, 120, 120, 36));
            }
        }
        widget->resize(size);
        qApp->processEvents();
        widget->render(&painter, position);
        if (auto* overlay = qobject_cast<ElOverlay*>(widget)) {
            overlay->closeOverlay();
        }
    };

    auto* dialog = new ElDialog(QStringLiteral("对话框 Dialog"));
    dialog->setContentWidget(new ElText(QStringLiteral("模态面板内容：表单或确认信息。")));
    paste(dialog, QPoint(30, 30), QSize(620, 420), true);
    dialog->deleteLater();

    auto* box = new ElMessageBox(QStringLiteral("确认操作"), QStringLiteral("确定要执行该操作吗？"),
                                 ElMessageType::Warning);
    paste(box, QPoint(680, 30), QSize(560, 420), true);
    box->deleteLater();

    auto* drawer = new ElDrawer(QStringLiteral("抽屉 Drawer"));
    drawer->setContentWidget(new ElText(QStringLiteral("侧边详情面板")));
    paste(drawer, QPoint(1270, 30), QSize(310, 420), true);
    drawer->deleteLater();

    auto* popover = new ElPopover(QStringLiteral("弹出框 Popover"),
                                  QStringLiteral("标题 + 正文，定位在锚点旁。"));
    paste(popover, QPoint(40, 480), QSize(360, 150), true);
    popover->deleteLater();

    auto* popconfirm = new ElPopconfirm(QStringLiteral("确认删除这条记录吗？"));
    paste(popconfirm, QPoint(430, 480), QSize(360, 130), true);
    popconfirm->deleteLater();

    auto* dropdown = new ElDropdown({QStringLiteral("编辑"), QStringLiteral("复制链接"), QStringLiteral("删除")});
    paste(dropdown, QPoint(820, 470), QSize(280, 170), true);
    dropdown->deleteLater();

    auto* tooltip = new ElTooltip(QStringLiteral("这是一条文字提示 Tooltip"));
    paste(tooltip, QPoint(1150, 480), QSize(300, 60), true);
    tooltip->deleteLater();

    auto* notification = new ElNotification(QStringLiteral("通知 Notification"),
                                            QStringLiteral("后台任务已完成，共生成 58 张截图。"),
                                            ElMessageType::Success, 0);
    paste(notification, QPoint(1150, 560), QSize(420, 96), true);
    notification->deleteLater();

    auto* message = new ElMessage(QStringLiteral("保存成功 Message"), ElMessageType::Success, 0);
    paste(message, QPoint(1150, 680), QSize(360, 46), true);
    message->deleteLater();

    painter.end();
    canvas.save(screenshotPath(directory, QStringLiteral("overlay-showcase-%1.png").arg(theme.toLower())));
}

int captureScreenshots(const QString& directory) {
    QDir().mkpath(directory);
    DemoWindow window;
    window.resize(1180, 800);
    window.show();
    qApp->processEvents();

    const QStringList names = DemoPages::pageNames();
    for (int page = 0; page < window.pageCount() && page < names.size(); ++page) {
        window.setCurrentPage(page);
        qApp->processEvents();
        ElWidget* pageWidget = window.pageAt(page);
        window.setCurrentPage(page);
        qApp->processEvents();
        for (const QString& theme : {QStringLiteral("Light"), QStringLiteral("Dark")}) {
            ElTheme::apply(theme);
            qApp->processEvents();
            QImage image(window.size(), QImage::Format_ARGB32_Premultiplied);
            image.fill(Qt::transparent);
            {
                QPainter painter(&image);
                painter.setRenderHint(QPainter::Antialiasing, true);
                window.render(&painter);
                painter.end();
            }
            const QString file = QStringLiteral("%1-%2-%3.png")
                                     .arg(page + 1, 2, 10, QLatin1Char('0'))
                                     .arg(names.at(page), theme.toLower());
            image.save(screenshotPath(directory, file));
            Q_UNUSED(pageWidget);
        }
    }

    // 额外主题验证：紫色与高对比度总览
    window.setCurrentPage(0);
    for (const QString& theme : {QStringLiteral("Violet"), QStringLiteral("HighContrast"),
                                 QStringLiteral("Fluent"), QStringLiteral("Midnight"),
                                 QStringLiteral("Material"), QStringLiteral("Carbon"),
                                 QStringLiteral("Nord"), QStringLiteral("Catppuccin")}) {
        ElTheme::apply(theme);
        qApp->processEvents();
        QImage image(window.size(), QImage::Format_ARGB32_Premultiplied);
        image.fill(Qt::transparent);
        {
            QPainter painter(&image);
            window.render(&painter);
            painter.end();
        }
        image.save(screenshotPath(directory,
                                  QStringLiteral("extra-overview-%1.png").arg(theme.toLower())));
    }

    renderOverlayShowcase(directory, QStringLiteral("Light"));
    renderOverlayShowcase(directory, QStringLiteral("Dark"));
    ElTheme::apply(QStringLiteral("Light"));
    return 0;
}

} // namespace

int main(int argc, char** argv) {
    // 离屏平台（offscreen）没有默认字体目录；指向系统字体目录以正确渲染中英文文本。
    if (qEnvironmentVariableIsEmpty("QT_QPA_FONTDIR")
        && qEnvironmentVariable("QT_QPA_PLATFORM").contains(QStringLiteral("offscreen"), Qt::CaseInsensitive)) {
#ifdef Q_OS_WIN
        const QString fontsDir = QStringLiteral("C:/Windows/Fonts");
        if (QDir(fontsDir).exists()) {
            qputenv("QT_QPA_FONTDIR", fontsDir.toUtf8());
        }
#endif
    }
    QApplication app(argc, argv);
    ElTheme::apply(QStringLiteral("Light"));

    QString screenshotDir;
    const QStringList args = app.arguments();
    for (int i = 1; i < args.size(); ++i) {
        if (args.at(i) == QStringLiteral("--screenshot") && i + 1 < args.size()) {
            screenshotDir = args.at(i + 1);
            break;
        }
    }
    if (!screenshotDir.isEmpty()) {
        return captureScreenshots(screenshotDir);
    }

    DemoWindow window;
    window.resize(1180, 800);
    window.show();
    return app.exec();
}
