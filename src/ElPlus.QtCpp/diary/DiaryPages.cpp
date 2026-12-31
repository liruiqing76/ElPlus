#include "DiaryPages.h"
#include "DiaryWidgets.h"

#include <ElPlus/ElEnums.h>
#include <ElPlus/ElIcons.h>
#include <ElPlus/ElPainting.h>
#include <ElPlus/ElSelection.h>
#include <ElPlus/ElTheme.h>

#include <QFontMetricsF>
#include <QMouseEvent>
#include <QPainter>
#include <QResizeEvent>
#include <QSignalBlocker>

using namespace ElPlus;

namespace DiaryUi {

namespace {

QFont pageFont(double px, int weight = 400) {
    return ElPlus::makeFont(ElPlus::ElTheme::font(QStringLiteral("ElFontFamily")), px, weight);
}

void pageIcon(QPainter* painter, const QRectF& rect, const QString& name, const QColor& color) {
    ElPlus::ElIcons::paint(painter, rect, name, ElColor(color.alpha(), color.red(), color.green(), color.blue()));
}

QString templateListName(int index) {
    switch (index) {
    case 0: return QStringLiteral("空白日记");
    case 1: return QStringLiteral("工作日志");
    case 2: return QStringLiteral("旅行日记");
    case 3: return QStringLiteral("感恩日记");
    case 4: return QStringLiteral("学习笔记");
    default: return QStringLiteral("空白日记");
    }
}

QString templateListDesc(int index) {
    switch (index) {
    case 0: return QStringLiteral("从一张白纸开始记录");
    case 1: return QStringLiteral("今日完成 / 进行中 / 明日计划");
    case 2: return QStringLiteral("地点、同行人与沿途见闻");
    case 3: return QStringLiteral("今天值得感谢的三件小事");
    case 4: return QStringLiteral("知识点、疑问与复盘");
    default: return QString();
    }
}

} // namespace

QString templateName(int index) {
    return templateListName(index);
}

QString templateHtml(int index) {
    switch (index) {
    case 1:
        return QStringLiteral("<h2>工作日志</h2><p><b>日期：</b></p><p><b>今日完成</b></p><ul><li> </li></ul>"
                              "<p><b>进行中</b></p><ul><li> </li></ul><p><b>明日计划</b></p><ul><li> </li></ul>");
    case 2:
        return QStringLiteral("<h2>旅行日记</h2><p><b>地点：</b></p><p><b>天气：</b></p><p><b>同行：</b></p>"
                              "<p>今天的见闻：</p><p> </p>");
    case 3:
        return QStringLiteral("<h2>感恩日记</h2><p>今天值得感谢的三件小事：</p><ol><li> </li><li> </li><li> </li></ol>");
    case 4:
        return QStringLiteral("<h2>学习笔记</h2><p><b>知识点</b></p><p> </p><p><b>疑问</b></p><p> </p>"
                              "<p><b>复盘</b></p><p> </p>");
    default:
        return QStringLiteral("<p> </p>");
    }
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryHomePage
// ═══════════════════════════════════════════════════════════════════════════

DiaryHomePage::DiaryHomePage(QWidget* parent) : ElWidget(parent) {
    setMouseTracking(true);
}

void DiaryHomePage::setNotebook(const DiaryNotebook* notebook) {
    m_notebook = notebook;
    update();
}

void DiaryHomePage::setDataPath(const QString& path) {
    m_dataPath = path;
    update();
}

QList<QPair<QRectF, QString>> DiaryHomePage::entryRects() const {
    QList<QPair<QRectF, QString>> result;
    if (m_notebook == nullptr) return result;
    const QList<const DiaryEntry*> entries = m_notebook->sortedDiaryEntries();
    double y = 214;
    for (int i = 0; i < entries.size() && i < 6; ++i) {
        result.append({QRectF(28, y, qMax(100.0, width() - 56.0), 34), entries.at(i)->id});
        y += 38;
    }
    return result;
}

void DiaryHomePage::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    painter->fillRect(rect(), skin.panelBg);
    const double w = width();
    ElPlus::drawText(painter, QRectF(28, 20, w - 120, 30), QStringLiteral("首页"), pageFont(20, 700),
                     elColor(skin.panelText), int(Qt::AlignLeft | Qt::AlignVCenter));
    ElPlus::drawText(painter, QRectF(28, 48, w - 56, 18),
                     QStringLiteral("以时间为主线，以文字为载体，记录您的心路历程。"), pageFont(11),
                     elColor(skin.panelMuted), int(Qt::AlignLeft | Qt::AlignVCenter));

    const QRectF newButton(w - 158, 24, 130, 32);
    ElPlus::paintBox(painter, newButton, elColor(m_hoverNew ? skin.accent.lighter(110) : skin.accent),
                     elColor(QColor(0, 0, 0, 0)), 0, 4.0);
    pageIcon(painter, QRectF(newButton.left() + 12, newButton.top() + 8, 16, 16),
             QStringLiteral("edit-pen"), QColor(255, 255, 255));
    ElPlus::drawText(painter, QRectF(newButton.left() + 34, newButton.top(), 90, newButton.height()),
                     QStringLiteral("写今天的日记"), pageFont(12, 600), elColor(QColor(255, 255, 255)),
                     int(Qt::AlignLeft | Qt::AlignVCenter));

    const QList<const DiaryEntry*> entries = m_notebook != nullptr ? m_notebook->sortedDiaryEntries() : QList<const DiaryEntry*>();
    const int thisMonth = m_notebook != nullptr
        ? m_notebook->countForMonth(QDate::currentDate().year(), QDate::currentDate().month()) : 0;
    const int starred = m_notebook != nullptr ? m_notebook->starredEntries().size() : 0;
    const int deleted = m_notebook != nullptr ? m_notebook->deletedCount() : 0;
    const QStringList titles = {QStringLiteral("日记总数"), QStringLiteral("本月日记"), QStringLiteral("收藏"),
                                QStringLiteral("回收站")};
    const QStringList values = {QString::number(entries.size()), QString::number(thisMonth),
                                QString::number(starred), QString::number(deleted)};
    const double gap = 14;
    const double cardW = (w - 56 - gap * 3) / 4.0;
    for (int i = 0; i < 4; ++i) {
        const QRectF card(28 + i * (cardW + gap), 78, cardW, 78);
        ElPlus::paintBox(painter, card, elColor(skin.cardBg), elColor(skin.cardBorder), 1.0, 6.0);
        ElPlus::drawText(painter, QRectF(card.left() + 14, card.top() + 10, card.width() - 28, 18),
                         titles.at(i), pageFont(11), elColor(skin.panelMuted), int(Qt::AlignLeft | Qt::AlignVCenter));
        ElPlus::drawText(painter, QRectF(card.left() + 14, card.top() + 32, card.width() - 28, 34),
                         values.at(i), pageFont(22, 700), elColor(skin.accent), int(Qt::AlignLeft | Qt::AlignVCenter));
    }

    ElPlus::drawText(painter, QRectF(28, 180, w - 56, 24), QStringLiteral("最近日记"), pageFont(14, 600),
                     elColor(skin.panelText), int(Qt::AlignLeft | Qt::AlignVCenter));
    const QList<QPair<QRectF, QString>> rects = entryRects();
    for (int i = 0; i < rects.size(); ++i) {
        const QRectF r = rects.at(i).first;
        const DiaryEntry* entry = m_notebook != nullptr ? m_notebook->findEntry(rects.at(i).second) : nullptr;
        if (entry == nullptr) continue;
        const bool hover = entry->id == m_hoverEntry;
        ElPlus::paintBox(painter, r, elColor(hover ? skin.tagSelectedBg : skin.cardBg),
                         elColor(skin.cardBorder), 1.0, 4.0);
        ElPlus::drawText(painter, QRectF(r.left() + 12, r.top(), 104, r.height()),
                         entry->created.toString(QStringLiteral("yyyy-MM-dd HH:mm")), pageFont(11),
                         elColor(skin.panelMuted), int(Qt::AlignLeft | Qt::AlignVCenter));
        ElPlus::drawText(painter, QRectF(r.left() + 124, r.top(), r.width() - 136, r.height()),
                         entry->title, pageFont(12, 600), elColor(skin.panelText),
                         int(Qt::AlignLeft | Qt::AlignVCenter), true);
    }

    const double y = 214 + 6 * 38 + 18;
    const QRectF pastCard(28, y, w - 56, qMax(80.0, height() - y - 24));
    if (pastCard.height() > 40) {
        ElPlus::paintBox(painter, pastCard, elColor(skin.cardBg), elColor(skin.cardBorder), 1.0, 6.0);
        ElPlus::drawText(painter, QRectF(pastCard.left() + 16, pastCard.top() + 12, pastCard.width() - 32, 22),
                         QStringLiteral("往年今日"), pageFont(14, 600), elColor(skin.panelText),
                         int(Qt::AlignLeft | Qt::AlignVCenter));
        const QDate today = QDate::currentDate();
        QStringList lines;
        if (m_notebook != nullptr) {
            for (const DiaryEntry* entry : m_notebook->sortedDiaryEntries()) {
                if (entry->date().month() == today.month() && entry->date().day() == today.day()
                    && entry->date().year() != today.year()) {
                    lines.append(QStringLiteral("%1  %2").arg(entry->date().toString(QStringLiteral("yyyy年")), entry->title));
                }
            }
        }
        if (lines.isEmpty()) {
            ElPlus::drawText(painter, QRectF(pastCard.left() + 16, pastCard.top() + 42, pastCard.width() - 32, 20),
                             QStringLiteral("今天还没有往年的记录，明年此时再来看看。"), pageFont(12),
                             elColor(skin.panelMuted), int(Qt::AlignLeft | Qt::AlignVCenter));
        } else {
            for (int i = 0; i < lines.size() && i < 4; ++i) {
                ElPlus::drawText(painter, QRectF(pastCard.left() + 16, pastCard.top() + 42 + i * 22,
                                                 pastCard.width() - 32, 20),
                                 lines.at(i), pageFont(12), elColor(skin.panelText),
                                 int(Qt::AlignLeft | Qt::AlignVCenter), true);
            }
        }
    }
}

void DiaryHomePage::mouseMoveEvent(QMouseEvent* event) {
    QString hover;
    for (const auto& item : entryRects()) {
        if (item.first.contains(event->position())) { hover = item.second; break; }
    }
    const bool hoverNew = QRectF(width() - 158, 24, 130, 32).contains(event->position());
    if (hover != m_hoverEntry || hoverNew != m_hoverNew) {
        m_hoverEntry = hover;
        m_hoverNew = hoverNew;
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void DiaryHomePage::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        if (QRectF(width() - 158, 24, 130, 32).contains(event->position())) {
            emit newEntryRequested();
            event->accept();
            return;
        }
        for (const auto& item : entryRects()) {
            if (item.first.contains(event->position())) {
                emit entryActivated(item.second);
                event->accept();
                return;
            }
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

void DiaryHomePage::leaveEvent(QEvent* event) {
    if (!m_hoverEntry.isEmpty() || m_hoverNew) {
        m_hoverEntry.clear();
        m_hoverNew = false;
        update();
    }
    ElWidget::leaveEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryDocsPage
// ═══════════════════════════════════════════════════════════════════════════

DiaryDocsPage::DiaryDocsPage(QWidget* parent) : ElWidget(parent) {
    setMouseTracking(true);
}

void DiaryDocsPage::setNotebook(const DiaryNotebook* notebook) {
    m_notebook = notebook;
    update();
}

QList<QPair<QRectF, QString>> DiaryDocsPage::entryRects() const {
    QList<QPair<QRectF, QString>> result;
    if (m_notebook == nullptr) return result;
    const QList<const DiaryEntry*> entries = m_notebook->sortedDiaryEntries();
    double y = 92;
    for (const DiaryEntry* entry : entries) {
        result.append({QRectF(28, y, qMax(100.0, width() - 56.0), 38), entry->id});
        y += 42;
    }
    return result;
}

void DiaryDocsPage::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    painter->fillRect(rect(), skin.panelBg);
    ElPlus::drawText(painter, QRectF(28, 20, width() - 56, 30), QStringLiteral("文档管理"), pageFont(20, 700),
                     elColor(skin.panelText), int(Qt::AlignLeft | Qt::AlignVCenter));
    ElPlus::drawText(painter, QRectF(28, 48, width() - 56, 18),
                     QStringLiteral("简洁合理的文档管理，为您梳理日常信息。"), pageFont(11),
                     elColor(skin.panelMuted), int(Qt::AlignLeft | Qt::AlignVCenter));
    const QList<QPair<QRectF, QString>> rects = entryRects();
    painter->save();
    painter->setClipRect(rect());
    for (const auto& item : rects) {
        const QRectF r = item.first;
        if (r.top() > height()) break;
        const DiaryEntry* entry = m_notebook != nullptr ? m_notebook->findEntry(item.second) : nullptr;
        if (entry == nullptr) continue;
        const bool hover = entry->id == m_hoverEntry;
        ElPlus::paintBox(painter, r, elColor(hover ? skin.tagSelectedBg : skin.cardBg),
                         elColor(skin.cardBorder), 1.0, 4.0);
        pageIcon(painter, QRectF(r.left() + 12, r.top() + 11, 16, 16), QStringLiteral("document"),
                 skin.accent);
        ElPlus::drawText(painter, QRectF(r.left() + 36, r.top(), 110, r.height()),
                         entry->created.toString(QStringLiteral("yyyy-MM-dd")), pageFont(11),
                         elColor(skin.panelMuted), int(Qt::AlignLeft | Qt::AlignVCenter));
        ElPlus::drawText(painter, QRectF(r.left() + 152, r.top(), r.width() - 300, r.height()),
                         entry->title, pageFont(12, 600), elColor(skin.panelText),
                         int(Qt::AlignLeft | Qt::AlignVCenter), true);
        const QString tags = entry->tags.isEmpty() ? QStringLiteral("未分类") : entry->tags.join(QStringLiteral(" / "));
        ElPlus::drawText(painter, QRectF(r.right() - 220, r.top(), 120, r.height()), tags, pageFont(11),
                         elColor(skin.panelMuted), int(Qt::AlignLeft | Qt::AlignVCenter), true);
        ElPlus::drawText(painter, QRectF(r.right() - 92, r.top(), 80, r.height()),
                         QStringLiteral("%1 字").arg(DiaryNotebook::wordCount(entry->html)), pageFont(11),
                         elColor(skin.panelMuted), int(Qt::AlignRight | Qt::AlignVCenter));
    }
    painter->restore();
}

void DiaryDocsPage::mouseMoveEvent(QMouseEvent* event) {
    QString hover;
    for (const auto& item : entryRects()) {
        if (item.first.contains(event->position())) { hover = item.second; break; }
    }
    if (hover != m_hoverEntry) {
        m_hoverEntry = hover;
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void DiaryDocsPage::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        for (const auto& item : entryRects()) {
            if (item.first.contains(event->position())) {
                emit entryActivated(item.second);
                event->accept();
                return;
            }
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

void DiaryDocsPage::leaveEvent(QEvent* event) {
    if (!m_hoverEntry.isEmpty()) {
        m_hoverEntry.clear();
        update();
    }
    ElWidget::leaveEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryCalendarPage
// ═══════════════════════════════════════════════════════════════════════════

DiaryCalendarPage::DiaryCalendarPage(QWidget* parent) : ElWidget(parent) {
    setMouseTracking(true);
}

void DiaryCalendarPage::setNotebook(const DiaryNotebook* notebook) {
    m_notebook = notebook;
    update();
}

void DiaryCalendarPage::setMonth(int year, int month) {
    m_year = year;
    m_month = qBound(1, month, 12);
    update();
}

QRectF DiaryCalendarPage::prevRect() const {
    return QRectF(width() - 160, 24, 30, 26);
}

QRectF DiaryCalendarPage::nextRect() const {
    return QRectF(width() - 92, 24, 30, 26);
}

QRectF DiaryCalendarPage::todayRect() const {
    return QRectF(width() - 58, 24, 30, 26);
}

QDate DiaryCalendarPage::dateAt(const QPointF& pos) const {
    const double gridLeft = 28;
    const double gridTop = 92;
    const double gridW = width() - 56;
    const double gridH = height() - gridTop - 28;
    if (pos.x() < gridLeft || pos.y() < gridTop || pos.x() > gridLeft + gridW || pos.y() > gridTop + gridH) {
        return QDate();
    }
    const int col = qBound(0, int((pos.x() - gridLeft) / (gridW / 7.0)), 6);
    const int row = qBound(0, int((pos.y() - gridTop) / (gridH / 6.0)), 5);
    const QDate first(m_year, m_month, 1);
    return first.addDays(-(first.dayOfWeek() % 7) + row * 7 + col);
}

void DiaryCalendarPage::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    painter->fillRect(rect(), skin.panelBg);
    ElPlus::drawText(painter, QRectF(28, 20, 300, 30), QStringLiteral("日历"), pageFont(20, 700),
                     elColor(skin.panelText), int(Qt::AlignLeft | Qt::AlignVCenter));
    ElPlus::drawText(painter, QRectF(28, 48, width() - 240, 18),
                     QStringLiteral("%1年 %2月").arg(m_year).arg(m_month), pageFont(12, 600),
                     elColor(skin.accent), int(Qt::AlignLeft | Qt::AlignVCenter));

    auto drawNav = [&](const QRectF& r, const QString& text) {
        ElPlus::paintBox(painter, r, elColor(skin.cardBg), elColor(skin.cardBorder), 1.0, 4.0);
        ElPlus::drawText(painter, r, text, pageFont(12), elColor(skin.panelText), int(Qt::AlignCenter));
    };
    drawNav(prevRect(), QStringLiteral("‹"));
    drawNav(nextRect(), QStringLiteral("›"));
    drawNav(todayRect(), QStringLiteral("今"));

    const double gridLeft = 28;
    const double gridTop = 92;
    const double gridW = width() - 56;
    const double gridH = height() - gridTop - 28;
    const double cellW = gridW / 7.0;
    const double cellH = gridH / 6.0;
    const QStringList weekdays = {QStringLiteral("日"), QStringLiteral("一"), QStringLiteral("二"),
                                  QStringLiteral("三"), QStringLiteral("四"), QStringLiteral("五"),
                                  QStringLiteral("六")};
    for (int col = 0; col < 7; ++col) {
        ElPlus::drawText(painter, QRectF(gridLeft + col * cellW, gridTop - 22, cellW, 18),
                         weekdays.at(col), pageFont(11, 600), elColor(skin.panelText), int(Qt::AlignCenter));
    }
    const QDate start = QDate(m_year, m_month, 1).addDays(-(QDate(m_year, m_month, 1).dayOfWeek() % 7));
    for (int row = 0; row < 6; ++row) {
        for (int col = 0; col < 7; ++col) {
            const QDate date = start.addDays(row * 7 + col);
            const bool inMonth = date.month() == m_month && date.year() == m_year;
            const QRectF cell(gridLeft + col * cellW, gridTop + row * cellH, cellW, cellH);
            const QColor bg = date == m_selectedDate ? skin.calendarSelectedBg
                : (inMonth ? skin.cardBg : skin.panelAltBg);
            ElPlus::paintBox(painter, cell.adjusted(1, 1, -1, -1), elColor(bg), elColor(skin.cardBorder), 1.0, 3.0);
            if (date == m_hoverDate) {
                QColor hoverFill = skin.tagSelectedBg;
                hoverFill.setAlpha(120);
                ElPlus::paintBox(painter, cell.adjusted(1, 1, -1, -1), elColor(hoverFill),
                                 elColor(skin.accent), 1.0, 3.0);
            }
            ElPlus::drawText(painter, QRectF(cell.left() + 6, cell.top() + 4, 40, 16),
                             QString::number(date.day()), pageFont(11, inMonth ? 600 : 400),
                             elColor(inMonth ? skin.panelText : skin.panelMuted),
                             int(Qt::AlignLeft | Qt::AlignVCenter));
            if (m_notebook != nullptr && inMonth) {
                const QList<const DiaryEntry*> entries = m_notebook->entriesForDate(date);
                for (int i = 0; i < entries.size() && i < 2; ++i) {
                    const QRectF line(cell.left() + 6, cell.top() + 22 + i * 16, cell.width() - 12, 15);
                    ElPlus::drawText(painter, line, entries.at(i)->title, pageFont(10),
                                     elColor(date == m_selectedDate ? skin.calendarSelectedText : skin.accent),
                                     int(Qt::AlignLeft | Qt::AlignVCenter), true);
                }
            }
        }
    }
}

void DiaryCalendarPage::mouseMoveEvent(QMouseEvent* event) {
    const QDate date = dateAt(event->position());
    if (date != m_hoverDate) {
        m_hoverDate = date;
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void DiaryCalendarPage::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        if (prevRect().contains(event->position()) || nextRect().contains(event->position())) {
            int month = m_month + (prevRect().contains(event->position()) ? -1 : 1);
            int year = m_year;
            if (month < 1) { month = 12; --year; }
            if (month > 12) { month = 1; ++year; }
            m_year = year;
            m_month = month;
            update();
            event->accept();
            return;
        }
        if (todayRect().contains(event->position())) {
            const QDate today = QDate::currentDate();
            m_year = today.year();
            m_month = today.month();
            m_selectedDate = today;
            update();
            event->accept();
            return;
        }
        const QDate date = dateAt(event->position());
        if (date.isValid()) {
            m_selectedDate = date;
            update();
            if (m_notebook != nullptr) {
                const QList<const DiaryEntry*> entries = m_notebook->entriesForDate(date);
                if (!entries.isEmpty()) emit entryActivated(entries.first()->id);
            }
            event->accept();
            return;
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

void DiaryCalendarPage::leaveEvent(QEvent* event) {
    if (m_hoverDate.isValid()) {
        m_hoverDate = QDate();
        update();
    }
    ElWidget::leaveEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// DiarySyncPage
// ═══════════════════════════════════════════════════════════════════════════

DiarySyncPage::DiarySyncPage(QWidget* parent) : ElWidget(parent) {
    setMouseTracking(true);
}

void DiarySyncPage::setDataPath(const QString& path) {
    m_dataPath = path;
    update();
}

QRectF DiarySyncPage::syncRect() const {
    return QRectF(28, 312, 140, 34);
}

void DiarySyncPage::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    painter->fillRect(rect(), skin.panelBg);
    ElPlus::drawText(painter, QRectF(28, 20, width() - 56, 30), QStringLiteral("同步"), pageFont(20, 700),
                     elColor(skin.panelText), int(Qt::AlignLeft | Qt::AlignVCenter));
    const QRectF card(28, 68, qMin(width() - 56.0, 620.0), 230);
    ElPlus::paintBox(painter, card, elColor(skin.cardBg), elColor(skin.cardBorder), 1.0, 6.0);
    ElPlus::drawText(painter, QRectF(card.left() + 20, card.top() + 18, card.width() - 40, 24),
                     QStringLiteral("本地模式"), pageFont(15, 600), elColor(skin.panelText),
                     int(Qt::AlignLeft | Qt::AlignVCenter));
    ElPlus::drawText(painter, QRectF(card.left() + 20, card.top() + 50, card.width() - 40, 20),
                     QStringLiteral("数据仅保存在本地 .edf 文件，不依赖云端服务，离线也能正常使用。"),
                     pageFont(12), elColor(skin.panelMuted), int(Qt::AlignLeft | Qt::AlignVCenter), true);
    ElPlus::drawText(painter, QRectF(card.left() + 20, card.top() + 84, card.width() - 40, 20),
                     QStringLiteral("数据文件：%1").arg(m_dataPath), pageFont(11),
                     elColor(skin.panelText), int(Qt::AlignLeft | Qt::AlignVCenter), true);
    const QStringList steps = {
        QStringLiteral("1. 本地写入：编辑时自动保存到当前日记本"),
        QStringLiteral("2. 数据文件：每个日记本对应一个单独的 .edf 文件"),
        QStringLiteral("3. 云同步：可在设置中接入 WebDAV / S3 / FTP（当前版本仅本地）"),
    };
    for (int i = 0; i < steps.size(); ++i) {
        ElPlus::drawText(painter, QRectF(card.left() + 20, card.top() + 118 + i * 22, card.width() - 40, 20),
                         steps.at(i), pageFont(12), elColor(skin.panelText),
                         int(Qt::AlignLeft | Qt::AlignVCenter), true);
    }
    const QRectF button = syncRect();
    ElPlus::paintBox(painter, button, elColor(m_hoverSync ? skin.accent.lighter(110) : skin.accent),
                     elColor(QColor(0, 0, 0, 0)), 0, 4.0);
    ElPlus::drawText(painter, button, QStringLiteral("立即同步"), pageFont(12, 600),
                     elColor(QColor(255, 255, 255)), int(Qt::AlignCenter));
}

void DiarySyncPage::mouseMoveEvent(QMouseEvent* event) {
    const bool hover = syncRect().contains(event->position());
    if (hover != m_hoverSync) {
        m_hoverSync = hover;
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void DiarySyncPage::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && syncRect().contains(event->position())) {
        emit syncRequested();
        event->accept();
        return;
    }
    ElWidget::mouseReleaseEvent(event);
}

void DiarySyncPage::leaveEvent(QEvent* event) {
    if (m_hoverSync) {
        m_hoverSync = false;
        update();
    }
    ElWidget::leaveEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// DiarySettingsPage
// ═══════════════════════════════════════════════════════════════════════════

DiarySettingsPage::DiarySettingsPage(QWidget* parent) : ElWidget(parent) {
    const QStringList names = DiarySkin::names();
    for (const QString& name : names) {
        auto* button = new ElButton(DiarySkin::displayName(name), this);
        connect(button, &ElButton::clicked, this, [this, name]() { emit skinSelected(name); });
        m_skinButtons.append(button);
    }
    m_autoSave = new ElSwitch(true, this);
    connect(m_autoSave, &ElSwitch::toggled, this, &DiarySettingsPage::autoSaveToggled);
    m_toolbar = new ElSwitch(false, this);
    connect(m_toolbar, &ElSwitch::toggled, this, &DiarySettingsPage::toolbarToggled);
}

void DiarySettingsPage::setCurrentSkin(const QString& skin) {
    const QStringList names = DiarySkin::names();
    for (int i = 0; i < m_skinButtons.size() && i < names.size(); ++i) {
        m_skinButtons.at(i)->setButtonType(names.at(i) == skin ? ElButtonType::Primary : ElButtonType::Default);
    }
    update();
}

void DiarySettingsPage::setAutoSave(bool enabled) {
    QSignalBlocker blocker(m_autoSave);
    m_autoSave->setChecked(enabled);
}

void DiarySettingsPage::setEditorToolbar(bool enabled) {
    QSignalBlocker blocker(m_toolbar);
    m_toolbar->setChecked(enabled);
}

void DiarySettingsPage::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    painter->fillRect(rect(), skin.panelBg);
    ElPlus::drawText(painter, QRectF(28, 20, width() - 56, 30), QStringLiteral("设置"), pageFont(20, 700),
                     elColor(skin.panelText), int(Qt::AlignLeft | Qt::AlignVCenter));

    ElPlus::drawText(painter, QRectF(28, 72, width() - 56, 22), QStringLiteral("皮肤与主题"), pageFont(14, 600),
                     elColor(skin.panelText), int(Qt::AlignLeft | Qt::AlignVCenter));
    ElPlus::drawText(painter, QRectF(28, 96, width() - 56, 18),
                     QStringLiteral("对应 eDiary 的 6 套皮肤，切换后立即生效。"), pageFont(11),
                     elColor(skin.panelMuted), int(Qt::AlignLeft | Qt::AlignVCenter));

    const double rowY = 224;
    ElPlus::drawText(painter, QRectF(28, rowY, width() - 56, 22), QStringLiteral("编辑"), pageFont(14, 600),
                     elColor(skin.panelText), int(Qt::AlignLeft | Qt::AlignVCenter));
    ElPlus::drawText(painter, QRectF(110, rowY + 34, 300, 22), QStringLiteral("自动保存（编辑后 1 秒写入本地文件）"),
                     pageFont(12), elColor(skin.panelText), int(Qt::AlignLeft | Qt::AlignVCenter));
    ElPlus::drawText(painter, QRectF(110, rowY + 74, 300, 22), QStringLiteral("显示编辑器工具栏"),
                     pageFont(12), elColor(skin.panelText), int(Qt::AlignLeft | Qt::AlignVCenter));
    ElPlus::drawText(painter, QRectF(28, rowY + 124, width() - 56, 20),
                     QStringLiteral("提示：编辑器支持 Ctrl+鼠标滚轮缩放，Ctrl+S 保存，Ctrl+B / I / U 设置格式。"),
                     pageFont(11), elColor(skin.panelMuted), int(Qt::AlignLeft | Qt::AlignVCenter), true);
}

void DiarySettingsPage::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    const int cols = 3;
    const double startX = 28;
    const double startY = 122;
    const double gapX = 12;
    const double gapY = 10;
    const double btnW = (qMin(width() - 56.0, 620.0) - gapX * (cols - 1)) / cols;
    for (int i = 0; i < m_skinButtons.size(); ++i) {
        const int col = i % cols;
        const int row = i / cols;
        m_skinButtons.at(i)->setGeometry(qRound(startX + col * (btnW + gapX)),
                                         qRound(startY + row * (32 + gapY)),
                                         qRound(btnW), 32);
    }
    m_autoSave->setGeometry(28, 260, 56, 28);
    m_toolbar->setGeometry(28, 300, 56, 28);
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryAccountPage
// ═══════════════════════════════════════════════════════════════════════════

DiaryAccountPage::DiaryAccountPage(QWidget* parent) : ElWidget(parent) {}

void DiaryAccountPage::setNotebook(const DiaryNotebook* notebook) {
    m_notebook = notebook;
    update();
}

void DiaryAccountPage::setDataPath(const QString& path) {
    m_dataPath = path;
    update();
}

void DiaryAccountPage::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    painter->fillRect(rect(), skin.panelBg);
    ElPlus::drawText(painter, QRectF(28, 20, width() - 56, 30), QStringLiteral("账号"), pageFont(20, 700),
                     elColor(skin.panelText), int(Qt::AlignLeft | Qt::AlignVCenter));
    const QRectF card(28, 68, qMin(width() - 56.0, 620.0), 280);
    ElPlus::paintBox(painter, card, elColor(skin.cardBg), elColor(skin.cardBorder), 1.0, 6.0);
    const QRectF avatar(card.left() + 24, card.top() + 24, 56, 56);
    ElPlus::paintBox(painter, avatar, elColor(skin.accent), elColor(QColor(0, 0, 0, 0)), 0, 28.0);
    pageIcon(painter, QRectF(avatar.left() + 16, avatar.top() + 16, 24, 24), QStringLiteral("user"),
             QColor(255, 255, 255));
    ElPlus::drawText(painter, QRectF(card.left() + 96, card.top() + 28, 300, 24),
                     QStringLiteral("本地用户"), pageFont(16, 600), elColor(skin.panelText),
                     int(Qt::AlignLeft | Qt::AlignVCenter));
    ElPlus::drawText(painter, QRectF(card.left() + 96, card.top() + 54, 400, 20),
                     QStringLiteral("本地存储优先，无需登录即可使用"), pageFont(11),
                     elColor(skin.panelMuted), int(Qt::AlignLeft | Qt::AlignVCenter));

    const int total = m_notebook != nullptr ? m_notebook->totalCount() : 0;
    const int starred = m_notebook != nullptr ? m_notebook->starredEntries().size() : 0;
    const int deleted = m_notebook != nullptr ? m_notebook->deletedCount() : 0;
    const QStringList labels = {QStringLiteral("日记总数"), QStringLiteral("收藏"), QStringLiteral("回收站"),
                                QStringLiteral("数据文件")};
    const QStringList values = {QString::number(total), QString::number(starred), QString::number(deleted),
                                m_dataPath};
    for (int i = 0; i < labels.size(); ++i) {
        const double y = card.top() + 106 + i * 36;
        ElPlus::drawText(painter, QRectF(card.left() + 24, y, 100, 24), labels.at(i), pageFont(12, 600),
                         elColor(skin.panelText), int(Qt::AlignLeft | Qt::AlignVCenter));
        ElPlus::drawText(painter, QRectF(card.left() + 132, y, card.width() - 156, 24), values.at(i),
                         pageFont(12), elColor(skin.panelMuted), int(Qt::AlignLeft | Qt::AlignVCenter), true);
    }
    ElPlus::drawText(painter, QRectF(28, 370, width() - 56, 20),
                     QStringLiteral("ElDiary 1.0 · 基于 ElPlus.QtCpp（Qt 6 / C++17）构建"), pageFont(11),
                     elColor(skin.panelMuted), int(Qt::AlignLeft | Qt::AlignVCenter));
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryTemplatePicker
// ═══════════════════════════════════════════════════════════════════════════

DiaryTemplatePicker::DiaryTemplatePicker(QWidget* parent) : ElWidget(parent) {
    setMouseTracking(true);
    setMinimumSize(320, 220);
}

QStringList DiaryTemplatePicker::templates() const {
    return {templateListName(0), templateListName(1), templateListName(2),
            templateListName(3), templateListName(4)};
}

QList<QRectF> DiaryTemplatePicker::itemRects() const {
    QList<QRectF> rects;
    for (int i = 0; i < 5; ++i) {
        rects.append(QRectF(8, 8 + i * 42, width() - 16, 38));
    }
    return rects;
}

void DiaryTemplatePicker::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    painter->fillRect(rect(), skin.dialogBg);
    const QList<QRectF> rects = itemRects();
    for (int i = 0; i < rects.size(); ++i) {
        const QRectF r = rects.at(i);
        const bool hover = i == m_hover;
        ElPlus::paintBox(painter, r, elColor(hover ? skin.tagSelectedBg : skin.cardBg),
                         elColor(skin.cardBorder), 1.0, 4.0);
        pageIcon(painter, QRectF(r.left() + 10, r.top() + 11, 16, 16), QStringLiteral("document"), skin.accent);
        ElPlus::drawText(painter, QRectF(r.left() + 34, r.top() + 3, r.width() - 44, 18),
                         templateListName(i), pageFont(12, 600), elColor(skin.panelText),
                         int(Qt::AlignLeft | Qt::AlignVCenter));
        ElPlus::drawText(painter, QRectF(r.left() + 34, r.top() + 19, r.width() - 44, 16),
                         templateListDesc(i), pageFont(10), elColor(skin.panelMuted),
                         int(Qt::AlignLeft | Qt::AlignVCenter), true);
    }
}

void DiaryTemplatePicker::mouseMoveEvent(QMouseEvent* event) {
    int hover = -1;
    const QList<QRectF> rects = itemRects();
    for (int i = 0; i < rects.size(); ++i) {
        if (rects.at(i).contains(event->position())) { hover = i; break; }
    }
    if (hover != m_hover) {
        m_hover = hover;
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void DiaryTemplatePicker::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        const QList<QRectF> rects = itemRects();
        for (int i = 0; i < rects.size(); ++i) {
            if (rects.at(i).contains(event->position())) {
                emit templateChosen(i);
                event->accept();
                return;
            }
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

void DiaryTemplatePicker::leaveEvent(QEvent* event) {
    if (m_hover != -1) {
        m_hover = -1;
        update();
    }
    ElWidget::leaveEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// DiarySkinPicker
// ═══════════════════════════════════════════════════════════════════════════

DiarySkinPicker::DiarySkinPicker(QWidget* parent) : ElWidget(parent) {
    setMouseTracking(true);
    setMinimumSize(320, 230);
}

QList<QRectF> DiarySkinPicker::itemRects() const {
    QList<QRectF> rects;
    const int count = DiarySkin::names().size();
    for (int i = 0; i < count; ++i) {
        rects.append(QRectF(8, 8 + i * 38, width() - 16, 34));
    }
    return rects;
}

void DiarySkinPicker::paintContent(QPainter* painter) {
    const DiarySkinColors current = DiarySkin::current();
    painter->fillRect(rect(), current.dialogBg);
    const QStringList names = DiarySkin::names();
    const QList<QRectF> rects = itemRects();
    for (int i = 0; i < rects.size() && i < names.size(); ++i) {
        const QRectF r = rects.at(i);
        const DiarySkinColors colors = DiarySkin::colors(names.at(i));
        const bool hover = i == m_hover;
        ElPlus::paintBox(painter, r, elColor(hover ? current.tagSelectedBg : current.cardBg),
                         elColor(current.cardBorder), 1.0, 4.0);
        const QRectF swatch(r.left() + 10, r.top() + 7, 54, 20);
        ElPlus::paintBox(painter, swatch, elColor(colors.titleTop), elColor(colors.railBg), 1.0, 3.0);
        painter->fillRect(QRectF(swatch.left() + 20, swatch.top() + 1, 16, swatch.height() - 2), colors.railBg);
        painter->fillRect(QRectF(swatch.left() + 36, swatch.top() + 1, 17, swatch.height() - 2), colors.panelBg);
        ElPlus::drawText(painter, QRectF(r.left() + 76, r.top(), r.width() - 90, r.height()),
                         DiarySkin::displayName(names.at(i)), pageFont(12),
                         elColor(current.panelText), int(Qt::AlignLeft | Qt::AlignVCenter));
        if (names.at(i) == DiarySkin::currentName()) {
            ElPlus::drawText(painter, QRectF(r.right() - 40, r.top(), 32, r.height()), QStringLiteral("当前"),
                             pageFont(10, 600), elColor(current.accent), int(Qt::AlignRight | Qt::AlignVCenter));
        }
    }
}

void DiarySkinPicker::mouseMoveEvent(QMouseEvent* event) {
    int hover = -1;
    const QList<QRectF> rects = itemRects();
    for (int i = 0; i < rects.size(); ++i) {
        if (rects.at(i).contains(event->position())) { hover = i; break; }
    }
    if (hover != m_hover) {
        m_hover = hover;
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void DiarySkinPicker::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        const QList<QRectF> rects = itemRects();
        const QStringList names = DiarySkin::names();
        for (int i = 0; i < rects.size() && i < names.size(); ++i) {
            if (rects.at(i).contains(event->position())) {
                emit skinChosen(names.at(i));
                event->accept();
                return;
            }
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

void DiarySkinPicker::leaveEvent(QEvent* event) {
    if (m_hover != -1) {
        m_hover = -1;
        update();
    }
    ElWidget::leaveEvent(event);
}

} // namespace DiaryUi
