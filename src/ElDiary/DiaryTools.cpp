#include "DiaryTools.h"
#include "DiaryLunar.h"

#include <ElPlus/ElIcons.h>
#include <ElPlus/ElPainting.h>
#include <ElPlus/ElTheme.h>

#include <QDir>
#include <QFileInfo>
#include <QPainterPath>
#include <QTransform>
#include <QFontMetricsF>
#include <QKeyEvent>
#include <QMouseEvent>
#include <QPainter>
#include <QPaintEvent>
#include <QPen>
#include <QResizeEvent>
#include <QSignalBlocker>
#include <QTextDocument>
#include <QUrl>
#include <QWheelEvent>

using namespace ElPlus;

namespace DiaryUi {

namespace {

QFont toolFont(double px, int weight = 400) {
    return ElPlus::makeFont(ElPlus::ElTheme::font(QStringLiteral("ElFontFamily")), px, weight);
}

const int kToolbarHeight = 38;
const int kStatusHeight = 24;
const int kPageMarginX = 64;
const int kPageMarginY = 64;

void drawToolButton(QPainter* painter, const QRectF& rect, const QString& label, bool active,
                    const DiarySkinColors& skin, bool enabled = true) {
    const QColor bg = active ? skin.accent : skin.cardBg;
    const QColor border = active ? skin.accent : skin.cardBorder;
    const QColor fg = active ? QColor(255, 255, 255) : (enabled ? skin.panelText : skin.panelMuted);
    ElPlus::paintBox(painter, rect, elColor(bg), elColor(border), 1.0, 4.0);
    ElPlus::drawText(painter, rect, label, toolFont(12), elColor(fg), int(Qt::AlignCenter));
}

} // namespace

// ═══════════════════════════════════════════════════════════════════════════
// DiaryLifeCalendarWidget
// ═══════════════════════════════════════════════════════════════════════════

DiaryLifeCalendarWidget::DiaryLifeCalendarWidget(QWidget* parent) : ElWidget(parent) {
    setMouseTracking(true);
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Expanding);
}

void DiaryLifeCalendarWidget::setBirthDate(const QDate& date) {
    m_birthDate = date;
    clampScroll();
    update();
}

void DiaryLifeCalendarWidget::setToday(const QDate& date) {
    m_today = date;
    clampScroll();
    update();
}

QDate DiaryLifeCalendarWidget::today() const {
    return m_today.isValid() ? m_today : QDate::currentDate();
}

int DiaryLifeCalendarWidget::monthsLived() const {
    if (!m_birthDate.isValid()) return 0;
    return qBound(0, DiaryLunar::ageMonths(m_birthDate, today()), totalMonths());
}

int DiaryLifeCalendarWidget::remainingMonths() const {
    return qMax(0, totalMonths() - monthsLived());
}

double DiaryLifeCalendarWidget::rowY(int age) const {
    return 54.0 + age * 16.0 - m_scroll;
}

QRectF DiaryLifeCalendarWidget::cellRectForMonth(int monthsSinceBirth) const {
    if (monthsSinceBirth < 0 || monthsSinceBirth >= totalMonths()) return QRectF();
    const int age = monthsSinceBirth / 12;
    const int month = monthsSinceBirth % 12;
    const double gridLeft = 48.0;
    const double gridWidth = qMax(120.0, double(width()) - gridLeft - 12.0);
    const double gap = 2.0;
    const double cellW = (gridWidth - gap * 11.0) / 12.0;
    const double y = rowY(age);
    return QRectF(gridLeft + month * (cellW + gap), y, cellW, 12.0);
}

int DiaryLifeCalendarWidget::cellAt(const QPointF& pos) const {
    if (pos.y() < 54.0) return -1;
    for (int age = 0; age < 100; ++age) {
        for (int month = 0; month < 12; ++month) {
            const int index = age * 12 + month;
            if (cellRectForMonth(index).contains(pos)) return index;
        }
    }
    return -1;
}

void DiaryLifeCalendarWidget::clampScroll() {
    const double contentHeight = 54.0 + 100 * 16.0 + 12.0;
    const double maxScroll = qMax(0.0, contentHeight - height());
    m_scroll = qBound(0.0, m_scroll, maxScroll);
}

void DiaryLifeCalendarWidget::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    clampScroll();
}

void DiaryLifeCalendarWidget::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    painter->fillRect(rect(), skin.dialogBg);
    ElPlus::drawText(painter, QRectF(12, 6, width() - 24, 20),
                     QStringLiteral("人生月历 · 100 年 = 1200 个月"), toolFont(14, 700),
                     elColor(skin.panelText), int(Qt::AlignLeft | Qt::AlignVCenter));
    const int lived = monthsLived();
    const int remaining = remainingMonths();
    QString summary;
    if (!m_birthDate.isValid()) {
        summary = QStringLiteral("请先填写出生日期（yyyy-MM-dd），然后点击「更新月历」");
    } else {
        summary = QStringLiteral("生日 %1 · 已走过 %2 个月（%3 年 %4 个月） · 剩余 %5 个月 · 完成 %6%")
                      .arg(m_birthDate.toString(QStringLiteral("yyyy-MM-dd")))
                      .arg(lived).arg(lived / 12).arg(lived % 12).arg(remaining)
                      .arg(int(remaining > 0 ? lived * 100.0 / totalMonths() : 100.0));
    }
    ElPlus::drawText(painter, QRectF(12, 28, width() - 24, 18), summary, toolFont(11),
                     elColor(skin.panelMuted), int(Qt::AlignLeft | Qt::AlignVCenter), true);
    painter->setPen(QPen(skin.cardBorder, 1.0));
    painter->drawLine(QPointF(0, 53.5), QPointF(width(), 53.5));

    painter->save();
    painter->setClipRect(QRectF(0, 54, width(), height() - 54));
    const int currentIndex = m_birthDate.isValid() ? lived : -1;
    for (int age = 0; age < 100; ++age) {
        const double y = rowY(age);
        if (y + 16 < 54 || y > height()) continue;
        if (age % 10 == 0) {
            ElPlus::drawText(painter, QRectF(2, y - 2, 42, 16), QStringLiteral("%1岁").arg(age),
                             toolFont(10, age % 10 == 0 ? 600 : 400), elColor(skin.panelMuted),
                             int(Qt::AlignRight | Qt::AlignVCenter));
        } else {
            ElPlus::drawText(painter, QRectF(2, y - 2, 42, 16), QString::number(age),
                             toolFont(9), elColor(skin.panelMuted),
                             int(Qt::AlignRight | Qt::AlignVCenter));
        }
        for (int month = 0; month < 12; ++month) {
            const int index = age * 12 + month;
            const QRectF cell = cellRectForMonth(index);
            QColor fill;
            QColor border = skin.cardBorder;
            if (index < lived) fill = skin.accent;
            else if (index == currentIndex) fill = skin.accent.lighter(135);
            else fill = skin.panelAltBg;
            if (index == currentIndex) border = skin.accent.darker(125);
            if (index == m_hover) border = skin.panelText;
            ElPlus::paintBox(painter, cell, elColor(fill), elColor(border), 1.0, 2.0);
        }
    }
    painter->restore();

    if (m_birthDate.isValid() && m_hover >= 0) {
        const QDate start = m_birthDate.addMonths(m_hover);
        const QDate end = start.addMonths(1).addDays(-1);
        const QString info = QStringLiteral("第 %1 岁 %2 月 · %3 至 %4 · %5")
                                 .arg(m_hover / 12).arg(m_hover % 12 + 1)
                                 .arg(start.toString(QStringLiteral("yyyy-MM-dd")),
                                      end.toString(QStringLiteral("yyyy-MM-dd")),
                                      m_hover < lived ? QStringLiteral("已走过")
                                                      : (m_hover == lived ? QStringLiteral("当前月份")
                                                                          : QStringLiteral("未来")));
        ElPlus::drawText(painter, QRectF(width() - 360, 6, 348, 18), info, toolFont(10),
                         elColor(skin.accent), int(Qt::AlignRight | Qt::AlignVCenter), true);
    }
}

void DiaryLifeCalendarWidget::wheelEvent(QWheelEvent* event) {
    const int steps = event->angleDelta().y() >= 0 ? -3 : 3;
    m_scroll += steps * 16.0;
    clampScroll();
    update();
    event->accept();
}

void DiaryLifeCalendarWidget::mouseMoveEvent(QMouseEvent* event) {
    const int hover = cellAt(event->position());
    if (hover != m_hover) {
        m_hover = hover;
        if (hover >= 0 && m_birthDate.isValid()) {
            const QDate start = m_birthDate.addMonths(hover);
            setToolTip(QStringLiteral("%1 ~ %2").arg(start.toString(QStringLiteral("yyyy-MM-dd")),
                                                     start.addMonths(1).addDays(-1).toString(QStringLiteral("yyyy-MM-dd"))));
        } else {
            setToolTip(QString());
        }
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void DiaryLifeCalendarWidget::leaveEvent(QEvent* event) {
    if (m_hover != -1) {
        m_hover = -1;
        update();
    }
    ElWidget::leaveEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryLifeCalendarPanel
// ═══════════════════════════════════════════════════════════════════════════

DiaryLifeCalendarPanel::DiaryLifeCalendarPanel(QWidget* parent) : ElWidget(parent) {
    m_birth = new ElInput(QString(), this);
    m_birth->setPlaceholder(QStringLiteral("出生日期 yyyy-MM-dd，如 1995-06-18"));
    m_apply = new ElButton(QStringLiteral("更新月历"), this);
    m_apply->setButtonType(ElButtonType::Primary);
    m_calendar = new DiaryLifeCalendarWidget(this);
    connect(m_apply, &ElButton::clicked, this, &DiaryLifeCalendarPanel::applyInput);
    connect(m_birth, &ElInput::confirmed, this, &DiaryLifeCalendarPanel::applyInput);
}

void DiaryLifeCalendarPanel::setBirthDate(const QDate& date) {
    m_birthDate = date;
    QSignalBlocker blocker(m_birth);
    if (date.isValid()) m_birth->setText(date.toString(QStringLiteral("yyyy-MM-dd")));
    else m_birth->setText(QString());
    m_calendar->setBirthDate(date);
}

void DiaryLifeCalendarPanel::applyInput() {
    const QString text = m_birth->text().trimmed();
    QDate date = QDate::fromString(text, QStringLiteral("yyyy-MM-dd"));
    if (!date.isValid()) date = QDate::fromString(text, QStringLiteral("yyyy/M/d"));
    if (!date.isValid()) date = QDate::fromString(text, Qt::ISODate);
    if (!date.isValid() || date > QDate::currentDate()) return;
    m_birthDate = date;
    m_calendar->setBirthDate(date);
    emit birthDateChanged(date);
}

void DiaryLifeCalendarPanel::paintContent(QPainter* painter) {
    painter->fillRect(rect(), DiarySkin::current().dialogBg);
}

void DiaryLifeCalendarPanel::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    m_birth->setGeometry(14, 10, 240, 30);
    m_apply->setGeometry(264, 10, 96, 30);
    m_calendar->setGeometry(0, 50, width(), qMax(80, height() - 50));
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryImageEditor
// ═══════════════════════════════════════════════════════════════════════════

DiaryImageEditor::DiaryImageEditor(QWidget* parent) : ElWidget(parent) {
    setMouseTracking(true);
    setFocusPolicy(Qt::StrongFocus);
    m_brushColor = QColor(0xE5, 0x39, 0x35);
    updateStatus();
}

bool DiaryImageEditor::loadImage(const QString& path) {
    QImage image(path);
    if (image.isNull()) return false;
    m_path = path;
    m_image = image;
    m_undo.clear();
    m_tool = QStringLiteral("crop");
    m_hasCrop = false;
    m_cropRect = QRect();
    m_fit = true;
    m_zoom = 100;
    setWindowTitle(QStringLiteral("图片编辑 - %1 (%2×%3)").arg(QFileInfo(path).fileName())
                       .arg(image.width()).arg(image.height()));
    updateStatus();
    return true;
}

void DiaryImageEditor::setImage(const QImage& image) {
    m_image = image;
    m_path.clear();
    m_undo.clear();
    m_hasCrop = false;
    m_cropRect = QRect();
    m_fit = true;
    m_zoom = 100;
    updateStatus();
}

void DiaryImageEditor::setTool(const QString& tool) {
    m_tool = tool == QLatin1String("pen") ? QStringLiteral("pen") : QStringLiteral("crop");
    updateStatus();
}

void DiaryImageEditor::setBrushColor(const QColor& color) {
    if (color.isValid()) m_brushColor = color;
}

void DiaryImageEditor::setBrushWidth(int width) {
    m_brushWidth = qBound(1, width, 40);
    updateStatus();
}

void DiaryImageEditor::setCropRect(const QRect& rect) {
    const QRect bounds = m_image.rect();
    m_cropRect = rect.normalized().intersected(bounds);
    m_hasCrop = !m_cropRect.isEmpty() && m_cropRect.width() > 1 && m_cropRect.height() > 1;
    updateStatus();
}

bool DiaryImageEditor::hasCropSelection() const {
    return m_hasCrop && !m_cropRect.isEmpty();
}

bool DiaryImageEditor::cropToSelection() {
    if (m_image.isNull() || !hasCropSelection()) return false;
    const QRect rect = m_cropRect.intersected(m_image.rect());
    if (rect.width() < 2 || rect.height() < 2) return false;
    m_undo.append(m_image);
    if (m_undo.size() > 20) m_undo.removeFirst();
    m_image = m_image.copy(rect);
    m_cropRect = QRect();
    m_hasCrop = false;
    m_fit = true;
    updateStatus();
    return true;
}

void DiaryImageEditor::beginStroke(const QPointF& imagePoint) {
    if (m_image.isNull()) return;
    m_undo.append(m_image);
    if (m_undo.size() > 20) m_undo.removeFirst();
    m_drawing = true;
    m_lastPoint = QPointF(qBound(0.0, imagePoint.x(), double(m_image.width() - 1)),
                          qBound(0.0, imagePoint.y(), double(m_image.height() - 1)));
    drawSegment(m_lastPoint, m_lastPoint);
}

void DiaryImageEditor::addStrokePoint(const QPointF& imagePoint) {
    if (!m_drawing || m_image.isNull()) return;
    const QPointF point(qBound(0.0, imagePoint.x(), double(m_image.width() - 1)),
                        qBound(0.0, imagePoint.y(), double(m_image.height() - 1)));
    drawSegment(m_lastPoint, point);
    m_lastPoint = point;
}

void DiaryImageEditor::endStroke() {
    if (!m_drawing) return;
    m_drawing = false;
    updateStatus();
}

void DiaryImageEditor::drawSegment(const QPointF& from, const QPointF& to) {
    QPainter painter(&m_image);
    painter.setRenderHint(QPainter::Antialiasing, true);
    QPen pen(m_brushColor, m_brushWidth, Qt::SolidLine, Qt::RoundCap, Qt::RoundJoin);
    painter.setPen(pen);
    if (from == to) painter.drawPoint(from);
    else painter.drawLine(from, to);
    painter.end();
    update();
}

bool DiaryImageEditor::undo() {
    if (m_undo.isEmpty()) return false;
    m_image = m_undo.takeLast();
    m_cropRect = QRect();
    m_hasCrop = false;
    updateStatus();
    return true;
}

void DiaryImageEditor::rotate90() {
    if (m_image.isNull()) return;
    m_undo.append(m_image);
    if (m_undo.size() > 20) m_undo.removeFirst();
    QTransform transform;
    transform.rotate(90);
    m_image = m_image.transformed(transform);
    m_cropRect = QRect();
    m_hasCrop = false;
    m_fit = true;
    updateStatus();
}

bool DiaryImageEditor::saveToFile(const QString& path) {
    if (m_image.isNull()) return false;
    const QString target = path.isEmpty() ? m_path : path;
    if (target.isEmpty()) return false;
    if (!m_image.save(target)) return false;
    m_path = target;
    updateStatus();
    emit saved(target);
    return true;
}

void DiaryImageEditor::setZoomPercent(int percent) {
    m_zoom = qBound(10, percent, 800);
    m_fit = false;
    updateStatus();
}

void DiaryImageEditor::resetZoomToFit() {
    m_fit = true;
    updateStatus();
}

QList<DiaryImageEditor::ToolButton> DiaryImageEditor::toolButtons() const {
    QList<ToolButton> result;
    const QFont font = toolFont(12);
    const QFontMetricsF metrics(font);
    double x = 8.0;
    auto add = [&](const QString& id, const QString& label) {
        const double w = metrics.horizontalAdvance(label) + 18.0;
        result.append({QRectF(x, 7, w, 24), id, label});
        x += w + 4.0;
    };
    add(QStringLiteral("toolCrop"), QStringLiteral("裁剪"));
    add(QStringLiteral("applyCrop"), QStringLiteral("应用"));
    add(QStringLiteral("pen"), QStringLiteral("画笔"));
    add(QStringLiteral("width"), QStringLiteral("粗细 %1").arg(m_brushWidth));
    add(QStringLiteral("undo"), QStringLiteral("撤销"));
    add(QStringLiteral("rotate"), QStringLiteral("旋转"));
    double right = width() - 8.0;
    auto addRight = [&](const QString& id, const QString& label) {
        const double w = metrics.horizontalAdvance(label) + 18.0;
        right -= w;
        result.append({QRectF(right, 7, w, 24), id, label});
        right -= 4.0;
    };
    addRight(QStringLiteral("cancel"), QStringLiteral("取消"));
    addRight(QStringLiteral("save"), QStringLiteral("保存"));
    return result;
}

QColor DiaryImageEditor::swatchColor(int index) const {
    switch (index) {
    case 0: return QColor(0xE5, 0x39, 0x35);
    case 1: return QColor(0x40, 0x9E, 0xFF);
    case 2: return QColor(0x1F, 0x9E, 0x5A);
    case 3: return QColor(0x30, 0x34, 0x3A);
    default: return QColor(0xE5, 0x39, 0x35);
    }
}

QList<QRectF> DiaryImageEditor::swatchRects() const {
    QList<QRectF> result;
    const double total = 4 * 18.0 + 3 * 6.0;
    double x = width() - 138.0 - 10.0 - total;
    for (int i = 0; i < 4; ++i) {
        result.append(QRectF(x, 10, 18, 18));
        x += 24.0;
    }
    return result;
}

QRectF DiaryImageEditor::canvasRect() const {
    return QRectF(0, kToolbarHeight, width(), qMax(0, height() - kToolbarHeight - kStatusHeight));
}

QRectF DiaryImageEditor::imageDrawRect() const {
    if (m_image.isNull()) return QRectF();
    const QRectF canvas = canvasRect().adjusted(12, 12, -12, -12);
    double scale = 1.0;
    if (m_fit) {
        scale = qMin(canvas.width() / double(m_image.width()), canvas.height() / double(m_image.height()));
        scale = qMax(0.02, scale);
    } else {
        scale = m_zoom / 100.0;
    }
    const double w = m_image.width() * scale;
    const double h = m_image.height() * scale;
    return QRectF(canvas.center().x() - w / 2.0, canvas.center().y() - h / 2.0, w, h);
}

QPointF DiaryImageEditor::viewToImage(const QPointF& viewPoint) const {
    const QRectF target = imageDrawRect();
    if (m_image.isNull() || target.isEmpty()) return QPointF();
    const double x = (viewPoint.x() - target.left()) / target.width() * m_image.width();
    const double y = (viewPoint.y() - target.top()) / target.height() * m_image.height();
    return QPointF(qBound(0.0, x, double(m_image.width() - 1)),
                   qBound(0.0, y, double(m_image.height() - 1)));
}

void DiaryImageEditor::updateStatus() {
    if (m_image.isNull()) {
        m_status = QStringLiteral("没有可编辑的图片");
    } else {
        const qint64 bytes = qint64(m_image.width()) * m_image.height() * 4;
        m_status = QStringLiteral("%1×%2 · 约 %3 KB · 缩放 %4% · 工具：%5")
                       .arg(m_image.width()).arg(m_image.height()).arg(qMax<qint64>(1, bytes / 1024))
                       .arg(m_fit ? 100 : m_zoom)
                       .arg(m_tool == QLatin1String("pen") ? QStringLiteral("涂鸦画笔") : QStringLiteral("裁剪选区"));
        if (hasCropSelection()) {
            m_status += QStringLiteral(" · 选区 %1×%2").arg(m_cropRect.width()).arg(m_cropRect.height());
        }
    }
    update();
}

void DiaryImageEditor::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    painter->fillRect(rect(), skin.dialogBg);
    const QRectF toolbar(0, 0, width(), kToolbarHeight);
    painter->fillRect(toolbar, skin.attachBg);
    painter->setPen(QPen(skin.pageBorder, 1.0));
    painter->drawLine(QPointF(0, kToolbarHeight - 0.5), QPointF(width(), kToolbarHeight - 0.5));
    for (const ToolButton& button : toolButtons()) {
        bool active = false;
        bool enabled = true;
        if (button.id == QLatin1String("toolCrop")) active = m_tool == QLatin1String("crop");
        else if (button.id == QLatin1String("pen")) active = m_tool == QLatin1String("pen");
        else if (button.id == QLatin1String("undo")) enabled = canUndo();
        else if (button.id == QLatin1String("applyCrop") || button.id == QLatin1String("save"))
            enabled = !m_image.isNull();
        drawToolButton(painter, button.rect, button.label, active, skin, enabled);
    }
    const QList<QRectF> swatches = swatchRects();
    for (int i = 0; i < swatches.size(); ++i) {
        const QColor color = swatchColor(i);
        const bool selected = color == m_brushColor;
        ElPlus::paintBox(painter, swatches.at(i), elColor(color),
                         elColor(selected ? skin.accent : skin.cardBorder), selected ? 2.0 : 1.0, 3.0);
    }

    painter->fillRect(canvasRect(), skin.editorBackdrop);
    if (m_image.isNull()) {
        ElPlus::drawText(painter, canvasRect(), QStringLiteral("没有可显示的图片"), toolFont(14),
                         elColor(skin.panelMuted), int(Qt::AlignCenter));
    } else {
        const QRectF target = imageDrawRect();
        ElPlus::paintBox(painter, target.adjusted(-4, -4, 4, 4), elColor(QColor(0, 0, 0, 0)),
                         elColor(skin.cardBorder), 1.0, 2.0);
        painter->drawImage(target, m_image);
        if (m_tool == QLatin1String("crop") && hasCropSelection()) {
            const QRectF viewRect(target.left() + m_cropRect.left() / double(m_image.width()) * target.width(),
                                  target.top() + m_cropRect.top() / double(m_image.height()) * target.height(),
                                  m_cropRect.width() / double(m_image.width()) * target.width(),
                                  m_cropRect.height() / double(m_image.height()) * target.height());
            QPainterPath outer;
            outer.addRect(target);
            QPainterPath inner;
            inner.addRect(viewRect);
            painter->fillPath(outer.subtracted(inner), QColor(0, 0, 0, 110));
            painter->setPen(QPen(skin.accent, 1.5, Qt::DashLine));
            painter->setBrush(Qt::NoBrush);
            painter->drawRect(viewRect);
        }
    }

    const QRectF status(0, height() - kStatusHeight, width(), kStatusHeight);
    painter->fillRect(status, skin.attachBg);
    painter->setPen(QPen(skin.pageBorder, 1.0));
    painter->drawLine(QPointF(0, status.top() + 0.5), QPointF(width(), status.top() + 0.5));
    ElPlus::drawText(painter, status.adjusted(10, 0, -10, 0), m_status, toolFont(11),
                     elColor(skin.attachText), int(Qt::AlignLeft | Qt::AlignVCenter), true);
}

void DiaryImageEditor::mousePressEvent(QMouseEvent* event) {
    if (event->button() != Qt::LeftButton) {
        ElWidget::mousePressEvent(event);
        return;
    }
    const QPointF pos = event->position();
    if (pos.y() < kToolbarHeight) {
        const QList<QRectF> swatches = swatchRects();
        for (int i = 0; i < swatches.size(); ++i) {
            if (swatches.at(i).contains(pos)) {
                setBrushColor(swatchColor(i));
                update();
                event->accept();
                return;
            }
        }
        for (const ToolButton& button : toolButtons()) {
            if (!button.rect.contains(pos)) continue;
            if (button.id == QLatin1String("toolCrop")) {
                setTool(QStringLiteral("crop"));
            } else if (button.id == QLatin1String("pen")) {
                setTool(QStringLiteral("pen"));
            } else if (button.id == QLatin1String("applyCrop")) {
                cropToSelection();
            } else if (button.id == QLatin1String("width")) {
                static const int widths[] = {1, 2, 3, 5, 8, 12};
                int next = widths[0];
                for (int i = 0; i < 6; ++i) {
                    if (widths[i] == m_brushWidth) { next = widths[(i + 1) % 6]; break; }
                }
                setBrushWidth(next);
            } else if (button.id == QLatin1String("undo")) {
                undo();
            } else if (button.id == QLatin1String("rotate")) {
                rotate90();
            } else if (button.id == QLatin1String("save")) {
                saveToFile();
            } else if (button.id == QLatin1String("cancel")) {
                emit cancelled();
            }
            event->accept();
            return;
        }
        return;
    }
    if (m_image.isNull() || !canvasRect().contains(pos)) return;
    const QPointF imagePoint = viewToImage(pos);
    if (m_tool == QLatin1String("crop")) {
        m_cropDragging = true;
        m_cropStart = imagePoint;
        m_cropRect = QRect();
        m_hasCrop = false;
    } else {
        beginStroke(imagePoint);
    }
    event->accept();
}

void DiaryImageEditor::mouseMoveEvent(QMouseEvent* event) {
    if (m_image.isNull()) return;
    if (m_tool == QLatin1String("crop") && m_cropDragging) {
        const QPointF current = viewToImage(event->position());
        const QPointF topLeft(qMin(m_cropStart.x(), current.x()), qMin(m_cropStart.y(), current.y()));
        const QPointF bottomRight(qMax(m_cropStart.x(), current.x()), qMax(m_cropStart.y(), current.y()));
        m_cropRect = QRectF(topLeft, bottomRight).toAlignedRect().intersected(m_image.rect());
        m_hasCrop = m_cropRect.width() > 1 && m_cropRect.height() > 1;
        updateStatus();
        event->accept();
        return;
    }
    if (m_tool == QLatin1String("pen") && m_drawing) {
        addStrokePoint(viewToImage(event->position()));
        event->accept();
        return;
    }
    ElWidget::mouseMoveEvent(event);
}

void DiaryImageEditor::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() != Qt::LeftButton) {
        ElWidget::mouseReleaseEvent(event);
        return;
    }
    if (m_cropDragging) {
        m_cropDragging = false;
        if (m_cropRect.width() > 1 && m_cropRect.height() > 1) m_hasCrop = true;
        updateStatus();
        event->accept();
        return;
    }
    if (m_drawing) {
        endStroke();
        event->accept();
        return;
    }
    ElWidget::mouseReleaseEvent(event);
}

void DiaryImageEditor::mouseDoubleClickEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && canvasRect().contains(event->position())) {
        if (m_tool == QLatin1String("crop")) cropToSelection();
        else setBrushWidth(m_brushWidth >= 12 ? 1 : m_brushWidth + 1);
        event->accept();
        return;
    }
    ElWidget::mouseDoubleClickEvent(event);
}

void DiaryImageEditor::wheelEvent(QWheelEvent* event) {
    if (m_image.isNull()) return;
    const int delta = event->angleDelta().y() >= 0 ? 10 : -10;
    const int current = m_fit ? qRound(imageDrawRect().width() / qMax(1, m_image.width()) * 100.0) : m_zoom;
    setZoomPercent(current + delta);
    event->accept();
}

void DiaryImageEditor::keyPressEvent(QKeyEvent* event) {
    if (event->key() == Qt::Key_Escape) {
        emit cancelled();
        return;
    }
    if (event->modifiers() & Qt::ControlModifier) {
        if (event->key() == Qt::Key_Z) {
            undo();
            return;
        }
        if (event->key() == Qt::Key_S) {
            saveToFile();
            return;
        }
        if (event->key() == Qt::Key_Plus || event->key() == Qt::Key_Equal) {
            setZoomPercent(m_zoom + 10);
            return;
        }
        if (event->key() == Qt::Key_Minus) {
            setZoomPercent(m_zoom - 10);
            return;
        }
    }
    if (event->key() == Qt::Key_Return || event->key() == Qt::Key_Enter) {
        if (m_tool == QLatin1String("crop")) cropToSelection();
        return;
    }
    if (event->key() == Qt::Key_R) {
        rotate90();
        return;
    }
    ElWidget::keyPressEvent(event);
}

void DiaryImageEditor::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    updateStatus();
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryPageView
// ═══════════════════════════════════════════════════════════════════════════

DiaryPageView::DiaryPageView(QWidget* parent) : ElWidget(parent) {
    setFocusPolicy(Qt::StrongFocus);
    setMouseTracking(true);
    m_document = new QTextDocument(this);
    m_document->setDefaultFont(toolFont(14));
    m_document->setDocumentMargin(0);
    m_paper = defaultPapers().first();
}

DiaryPageView::~DiaryPageView() {
    delete m_document;
    m_document = nullptr;
}

void DiaryPageView::setHtml(const QString& html, const QString& baseDirectory, const DiaryPaperDef& paper) {
    m_paper = paper;
    m_baseDirectory = baseDirectory;
    m_document->setBaseUrl(baseDirectory.isEmpty()
                               ? QUrl()
                               : QUrl::fromLocalFile(QDir(baseDirectory).absolutePath() + QLatin1Char('/')));
    m_document->setHtml(html);
    DiaryNotebook::prepareDocumentImages(*m_document, baseDirectory);
    m_scroll = 0;
    m_lastPage = -1;
    relayout();
}

void DiaryPageView::setPaper(const DiaryPaperDef& paper) {
    m_paper = paper;
    update();
}

void DiaryPageView::setZoomPercent(int percent) {
    m_zoom = qBound(50, percent, 200);
    clampScroll();
    update();
}

void DiaryPageView::relayout() {
    m_document->setPageSize(QSizeF(contentWidth(), contentHeight()));
    const int count = qMax(1, m_document->pageCount());
    if (count != m_pageCount) {
        m_pageCount = count;
        emit pageChanged(currentPage(), m_pageCount);
    }
    clampScroll();
    update();
}

double DiaryPageView::contentTotalHeight() const {
    return m_pageCount * contentHeight();
}

void DiaryPageView::clampScroll() {
    const double pageH = pageHeight() * m_zoom / 100.0;
    const double step = pageH + pageGap();
    const double totalHeight = 24.0 + m_pageCount * step;
    const double maxScroll = qMax(0.0, totalHeight - height());
    m_scroll = qBound(0.0, m_scroll, maxScroll);
}

int DiaryPageView::currentPage() const {
    const double step = pageHeight() * m_zoom / 100.0 + pageGap();
    if (step <= 0.0) return 0;
    return qBound(0, int((m_scroll + step * 0.35) / step), m_pageCount - 1);
}

void DiaryPageView::setCurrentPage(int page) {
    const int target = qBound(0, page, m_pageCount - 1);
    const double step = pageHeight() * m_zoom / 100.0 + pageGap();
    m_scroll = target * step;
    clampScroll();
    update();
    if (target != m_lastPage) {
        m_lastPage = target;
        emit pageChanged(target, m_pageCount);
    }
}

void DiaryPageView::setScrollOffset(double y) {
    m_scroll = y;
    clampScroll();
    const int page = currentPage();
    update();
    if (page != m_lastPage) {
        m_lastPage = page;
        emit pageChanged(page, m_pageCount);
    }
}

QImage DiaryPageView::renderPage(int page, double scale) const {
    const double pageW = pageWidth();
    const double pageH = pageHeight();
    const int pixelW = qMax(1, qRound(pageW * scale));
    const int pixelH = qMax(1, qRound(pageH * scale));
    QImage image(pixelW, pixelH, QImage::Format_ARGB32_Premultiplied);
    const QColor base = paperBaseColor(m_paper);
    image.fill(base);
    QPainter painter(&image);
    painter.setRenderHint(QPainter::Antialiasing, true);
    painter.setRenderHint(QPainter::TextAntialiasing, true);
    const QColor line(m_paper.lineColor);
    const QColor lineColor = line.isValid() ? line : QColor(0xD6, 0xE0, 0xEA);
    const double spacing = qBound(8, m_paper.spacing, 64) * scale;
    if (m_paper.kind == QLatin1String("lines") || m_paper.kind == QLatin1String("letter")) {
        painter.setPen(QPen(lineColor, 1.0));
        for (double y = spacing; y < pixelH; y += spacing) {
            painter.drawLine(QPointF(0, y), QPointF(pixelW, y));
        }
        if (m_paper.kind == QLatin1String("letter")) {
            painter.setPen(QPen(QColor(0xD9, 0x8C, 0x8C), 1.0));
            const double marginX = kPageMarginX * scale - 20.0 * scale;
            painter.drawLine(QPointF(marginX, 0), QPointF(marginX, pixelH));
        }
    } else if (m_paper.kind == QLatin1String("grid")) {
        painter.setPen(QPen(lineColor, 1.0));
        for (double y = spacing; y < pixelH; y += spacing) painter.drawLine(QPointF(0, y), QPointF(pixelW, y));
        for (double x = spacing; x < pixelW; x += spacing) painter.drawLine(QPointF(x, 0), QPointF(x, pixelH));
    } else if (m_paper.kind == QLatin1String("dots")) {
        painter.setPen(Qt::NoPen);
        painter.setBrush(lineColor);
        for (double y = spacing / 2.0; y < pixelH; y += spacing) {
            for (double x = spacing / 2.0; x < pixelW; x += spacing) {
                painter.drawEllipse(QPointF(x, y), 1.1 * scale, 1.1 * scale);
            }
        }
    }

    const QRectF clip(kPageMarginX * scale,
                      kPageMarginY * scale,
                      contentWidth() * scale,
                      contentHeight() * scale);
    painter.save();
    painter.setClipRect(clip);
    painter.translate(kPageMarginX * scale, kPageMarginY * scale - page * contentHeight() * scale);
    painter.scale(scale, scale);
    m_document->drawContents(&painter);
    painter.restore();

    painter.setPen(QColor(0x8A, 0x8F, 0x98));
    painter.setFont(toolFont(9 * scale));
    painter.drawText(QRectF(0, pixelH - 28.0 * scale, pixelW, 22.0 * scale), Qt::AlignCenter,
                     QStringLiteral("第 %1 页 / 共 %2 页").arg(page + 1).arg(m_pageCount));
    painter.end();
    return image;
}

void DiaryPageView::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    painter->fillRect(rect(), skin.editorBackdrop);
    const double zoom = m_zoom / 100.0;
    const double pageW = pageWidth() * zoom;
    const double pageH = pageHeight() * zoom;
    const double step = pageH + pageGap();
    const double x = qMax(12.0, (width() - pageW) / 2.0);
    for (int page = 0; page < m_pageCount; ++page) {
        const double y = 12.0 + page * step - m_scroll;
        if (y + pageH < 0 || y > height()) continue;
        ElPlus::paintBox(painter, QRectF(x - 1, y - 1, pageW + 2, pageH + 2), elColor(skin.pageBg),
                         elColor(skin.pageBorder), 1.0, 2.0);
        const QImage rendered = renderPage(page, zoom);
        painter->drawImage(QPointF(x, y), rendered);
    }
    // 右侧滚动条
    const double total = 24.0 + m_pageCount * step;
    const double maxScroll = qMax(1.0, total - height());
    const double thumbH = qMax(30.0, height() * height() / total);
    const double thumbY = (height() - thumbH) * qBound(0.0, m_scroll / maxScroll, 1.0);
    painter->setPen(Qt::NoPen);
    painter->setBrush(skin.scrollTrack);
    painter->drawRoundedRect(QRectF(width() - 10, 0, 6, height()), 3, 3);
    painter->setBrush(skin.scrollThumb);
    painter->drawRoundedRect(QRectF(width() - 10, thumbY, 6, thumbH), 3, 3);
}

void DiaryPageView::wheelEvent(QWheelEvent* event) {
    if (event->modifiers() & Qt::ControlModifier) {
        setZoomPercent(m_zoom + (event->angleDelta().y() >= 0 ? 10 : -10));
        event->accept();
        return;
    }
    const int delta = event->angleDelta().y();
    const double stepPixels = event->pixelDelta().y() != 0 ? -event->pixelDelta().y() : (delta >= 0 ? -120.0 : 120.0);
    setScrollOffset(m_scroll + stepPixels);
    event->accept();
}

void DiaryPageView::mouseDoubleClickEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        emit editRequested();
        event->accept();
        return;
    }
    ElWidget::mouseDoubleClickEvent(event);
}

void DiaryPageView::keyPressEvent(QKeyEvent* event) {
    const double step = pageHeight() * m_zoom / 100.0 + pageGap();
    switch (event->key()) {
    case Qt::Key_PageDown:
    case Qt::Key_Space:
        setScrollOffset(m_scroll + step);
        return;
    case Qt::Key_PageUp:
        setScrollOffset(m_scroll - step);
        return;
    case Qt::Key_Home:
        setScrollOffset(0);
        return;
    case Qt::Key_End:
        setScrollOffset(1e9);
        return;
    default:
        ElWidget::keyPressEvent(event);
    }
}

void DiaryPageView::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    clampScroll();
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryTemplateManager
// ═══════════════════════════════════════════════════════════════════════════

DiaryTemplateManager::DiaryTemplateManager(QWidget* parent) : ElWidget(parent) {
    m_list = new DiaryRowList(this);
    m_list->setEmptyText(QStringLiteral("暂无模板"));
    m_name = new ElInput(QString(), this);
    m_name->setPlaceholder(QStringLiteral("模板名称"));
    m_desc = new ElInput(QString(), this);
    m_desc->setPlaceholder(QStringLiteral("模板说明"));
    m_content = new ElInput(QString(), this);
    m_content->setInputType(ElInputType::TextArea);
    m_content->setRows(8);
    m_content->setPlaceholder(QStringLiteral("模板 HTML 内容，支持 {{date}}、{{lunar}}、{{quote}}、{{notebook}} 等宏"));
    m_new = new ElButton(QStringLiteral("新建"), this);
    m_save = new ElButton(QStringLiteral("保存"), this);
    m_save->setButtonType(ElButtonType::Primary);
    m_delete = new ElButton(QStringLiteral("删除"), this);
    m_apply = new ElButton(QStringLiteral("插入到当前"), this);
    m_default = new ElButton(QStringLiteral("设为默认"), this);
    connect(m_list, &DiaryRowList::rowActivated, this, [this](int index) {
        if (index < 0 || index >= m_templates.size()) return;
        const QString name = m_templates.at(index).name;
        m_selected = name;
        showTemplate(name);
    });
    connect(m_new, &ElButton::clicked, this, [this]() {
        m_selected.clear();
        m_name->setText(QString());
        m_desc->setText(QString());
        m_content->setText(QStringLiteral("<p>{{date}} {{weekday}}</p><p> </p>"));
        emit newRequested();
    });
    connect(m_save, &ElButton::clicked, this, [this]() {
        emit saveRequested(m_name->text().trimmed(), m_desc->text().trimmed(), m_content->text());
    });
    connect(m_delete, &ElButton::clicked, this, [this]() {
        if (!m_selected.isEmpty()) emit deleteRequested(m_selected);
    });
    connect(m_apply, &ElButton::clicked, this, [this]() {
        if (!m_selected.isEmpty()) emit applyRequested(m_selected);
    });
    connect(m_default, &ElButton::clicked, this, [this]() {
        if (!m_selected.isEmpty()) emit defaultRequested(m_selected);
    });
}

void DiaryTemplateManager::setTemplates(const QList<DiaryTemplateDef>& templates, const QString& defaultName) {
    m_templates = templates;
    m_defaultName = defaultName;
    QList<DiaryRow> rows;
    for (const DiaryTemplateDef& def : templates) {
        DiaryRow row;
        row.id = def.name;
        row.title = def.name;
        row.subtitle = def.description;
        row.right = def.name == defaultName ? QStringLiteral("默认") : (def.builtIn ? QStringLiteral("内置") : QStringLiteral("自定义"));
        rows.append(row);
    }
    m_list->setRows(rows);
    if (!templates.isEmpty()) {
        QString keep = m_selected;
        if (keep.isEmpty() || !findTemplate(templates, keep)) keep = templates.first().name;
        selectTemplate(keep);
    } else {
        m_selected.clear();
    }
}

void DiaryTemplateManager::selectTemplate(const QString& name) {
    const DiaryTemplateDef* def = findTemplate(m_templates, name);
    if (def == nullptr) return;
    m_selected = def->name;
    for (int i = 0; i < m_templates.size(); ++i) {
        if (m_templates.at(i).name == m_selected) {
            m_list->setSelectedIndex(i);
            break;
        }
    }
    showTemplate(m_selected);
}

void DiaryTemplateManager::showTemplate(const QString& name) {
    const DiaryTemplateDef* def = findTemplate(m_templates, name);
    if (def == nullptr) return;
    QSignalBlocker b1(m_name);
    QSignalBlocker b2(m_desc);
    QSignalBlocker b3(m_content);
    m_name->setText(def->name);
    m_desc->setText(def->description);
    m_content->setText(def->content);
    update();
}

QString DiaryTemplateManager::selectedName() const { return m_selected; }
QString DiaryTemplateManager::nameText() const { return m_name->text(); }
QString DiaryTemplateManager::descriptionText() const { return m_desc->text(); }
QString DiaryTemplateManager::contentText() const { return m_content->text(); }

QStringList DiaryTemplateManager::templateNames() const {
    QStringList names;
    for (const DiaryTemplateDef& def : m_templates) names.append(def.name);
    return names;
}

void DiaryTemplateManager::paintContent(QPainter* painter) {
    painter->fillRect(rect(), DiarySkin::current().dialogBg);
}

void DiaryTemplateManager::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    layoutChildren();
}

void DiaryTemplateManager::layoutChildren() {
    const int w = width();
    const int h = height();
    const int listW = qMin(230, w / 3);
    m_list->setGeometry(10, 10, listW, h - 20);
    const int left = listW + 20;
    const int fieldW = qMax(120, w - left - 12);
    m_name->setGeometry(left, 10, fieldW, 30);
    m_desc->setGeometry(left, 46, fieldW, 30);
    m_content->setGeometry(left, 82, fieldW, qMax(80, h - 82 - 48));
    const int y = h - 38;
    int x = left;
    for (ElButton* button : {m_new, m_save, m_delete, m_apply, m_default}) {
        button->setGeometry(x, y, 78, 28);
        x += 84;
    }
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryPaperPreview
// ═══════════════════════════════════════════════════════════════════════════

DiaryPaperPreview::DiaryPaperPreview(QWidget* parent) : ElWidget(parent) {
    m_paper = defaultPapers().first();
}

void DiaryPaperPreview::setPaper(const DiaryPaperDef& paper) {
    m_paper = paper;
    update();
}

void DiaryPaperPreview::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    const QRectF r = rect().adjusted(1, 1, -1, -1);
    painter->fillRect(rect(), skin.dialogBg);
    const QPixmap tile = renderPaperTile(m_paper, qBound(12, m_paper.spacing, 40));
    painter->drawTiledPixmap(r.toRect(), tile);
    painter->setPen(QPen(skin.cardBorder, 1.0));
    painter->setBrush(Qt::NoBrush);
    painter->drawRect(r);
    ElPlus::drawText(painter, QRectF(8, 8, r.width() - 16, 20),
                     QStringLiteral("%1 · %2").arg(m_paper.name, m_paper.description()), toolFont(11, 600),
                     elColor(skin.panelText), int(Qt::AlignLeft | Qt::AlignVCenter), true);
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryPaperManager
// ═══════════════════════════════════════════════════════════════════════════

DiaryPaperManager::DiaryPaperManager(QWidget* parent) : ElWidget(parent) {
    m_list = new DiaryRowList(this);
    m_list->setEmptyText(QStringLiteral("暂无纸张"));
    m_preview = new DiaryPaperPreview(this);
    m_name = new ElInput(QString(), this);
    m_name->setPlaceholder(QStringLiteral("纸张名称"));
    m_kind = new ElSelect(this);
    m_kind->setOptions(QStringList{QStringLiteral("纯色"), QStringLiteral("横线纸"), QStringLiteral("方格纸"),
                                   QStringLiteral("点阵纸"), QStringLiteral("信纸")});
    m_spacing = new ElInput(QStringLiteral("28"), this);
    m_spacing->setPlaceholder(QStringLiteral("行距 / 点距（8–64）"));
    m_baseColor = new ElColorPicker(QStringLiteral("#FFFFFF"), this);
    m_baseColor->setClearable(false);
    m_lineColor = new ElColorPicker(QStringLiteral("#D9E2EC"), this);
    m_lineColor->setClearable(false);
    m_save = new ElButton(QStringLiteral("保存"), this);
    m_save->setButtonType(ElButtonType::Primary);
    m_delete = new ElButton(QStringLiteral("删除"), this);
    m_apply = new ElButton(QStringLiteral("应用纸张"), this);
    m_default = new ElButton(QStringLiteral("设为默认"), this);
    connect(m_list, &DiaryRowList::rowActivated, this, [this](int index) {
        if (index < 0 || index >= m_papers.size()) return;
        selectPaper(m_papers.at(index).name);
    });
    connect(m_kind, &ElSelect::valueChanged, this, [this](const QString&) {
        if (!m_selected.isEmpty()) {
            const DiaryPaperDef def = currentDef();
            m_preview->setPaper(def);
        }
    });
    connect(m_name, &ElInput::textChanged, this, [this](const QString&) {
        if (!m_selected.isEmpty()) m_preview->setPaper(currentDef());
    });
    connect(m_save, &ElButton::clicked, this, [this]() { emit saveRequested(currentDef()); });
    connect(m_delete, &ElButton::clicked, this, [this]() {
        if (!m_selected.isEmpty()) emit deleteRequested(m_selected);
    });
    connect(m_apply, &ElButton::clicked, this, [this]() {
        if (!m_selected.isEmpty()) emit applyRequested(m_selected);
    });
    connect(m_default, &ElButton::clicked, this, [this]() {
        if (!m_selected.isEmpty()) emit defaultRequested(m_selected);
    });
}

void DiaryPaperManager::setPapers(const QList<DiaryPaperDef>& papers, const QString& defaultName) {
    m_papers = papers;
    m_defaultName = defaultName;
    QList<DiaryRow> rows;
    for (const DiaryPaperDef& paper : papers) {
        DiaryRow row;
        row.id = paper.name;
        row.title = paper.name;
        row.subtitle = paper.description();
        row.right = paper.name == defaultName ? QStringLiteral("默认") : (paper.builtIn ? QStringLiteral("内置") : QStringLiteral("自定义"));
        rows.append(row);
    }
    m_list->setRows(rows);
    if (!papers.isEmpty()) {
        QString keep = m_selected;
        if (keep.isEmpty() || !findPaper(papers, keep)) keep = papers.first().name;
        selectPaper(keep);
    } else {
        m_selected.clear();
    }
}

void DiaryPaperManager::selectPaper(const QString& name) {
    const DiaryPaperDef* paper = findPaper(m_papers, name);
    if (paper == nullptr) return;
    m_selected = paper->name;
    for (int i = 0; i < m_papers.size(); ++i) {
        if (m_papers.at(i).name == m_selected) {
            m_list->setSelectedIndex(i);
            break;
        }
    }
    showPaper(m_selected);
}

void DiaryPaperManager::showPaper(const QString& name) {
    const DiaryPaperDef* paper = findPaper(m_papers, name);
    if (paper == nullptr) return;
    QSignalBlocker b1(m_name);
    QSignalBlocker b2(m_kind);
    QSignalBlocker b3(m_spacing);
    QSignalBlocker b4(m_baseColor);
    QSignalBlocker b5(m_lineColor);
    m_name->setText(paper->name);
    const QString kindLabel = paper->kind == QLatin1String("lines") ? QStringLiteral("横线纸")
        : (paper->kind == QLatin1String("grid") ? QStringLiteral("方格纸")
        : (paper->kind == QLatin1String("dots") ? QStringLiteral("点阵纸")
        : (paper->kind == QLatin1String("letter") ? QStringLiteral("信纸") : QStringLiteral("纯色"))));
    m_kind->setValue(kindLabel);
    m_spacing->setText(QString::number(paper->spacing));
    m_baseColor->setColor(paper->baseColor);
    m_lineColor->setColor(paper->lineColor);
    m_preview->setPaper(*paper);
    update();
}

DiaryPaperDef DiaryPaperManager::currentDef() const {
    DiaryPaperDef def;
    def.name = m_name->text().trimmed();
    const QString kind = m_kind->value();
    def.kind = kind == QStringLiteral("横线纸") ? QStringLiteral("lines")
        : (kind == QStringLiteral("方格纸") ? QStringLiteral("grid")
        : (kind == QStringLiteral("点阵纸") ? QStringLiteral("dots")
        : (kind == QStringLiteral("信纸") ? QStringLiteral("letter") : QStringLiteral("plain"))));
    const int spacing = m_spacing->text().trimmed().toInt();
    def.spacing = qBound(8, spacing > 0 ? spacing : 28, 64);
    def.baseColor = m_baseColor->color();
    def.lineColor = m_lineColor->color();
    def.builtIn = false;
    return def;
}

QString DiaryPaperManager::selectedName() const { return m_selected; }

QStringList DiaryPaperManager::paperNames() const {
    QStringList names;
    for (const DiaryPaperDef& paper : m_papers) names.append(paper.name);
    return names;
}

void DiaryPaperManager::paintContent(QPainter* painter) {
    painter->fillRect(rect(), DiarySkin::current().dialogBg);
}

void DiaryPaperManager::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    layoutChildren();
}

void DiaryPaperManager::layoutChildren() {
    const int w = width();
    const int h = height();
    const int listW = qMin(220, w / 3);
    m_list->setGeometry(10, 10, listW, h - 20);
    const int left = listW + 20;
    const int fieldW = qMax(120, w - left - 12);
    m_preview->setGeometry(left, 10, qMin(280, fieldW), 146);
    const int x2 = left + qMin(280, fieldW) + 12;
    const int rightW = qMax(100, w - x2 - 12);
    m_name->setGeometry(x2, 10, rightW, 30);
    m_kind->setGeometry(x2, 46, 120, 30);
    m_spacing->setGeometry(x2 + 128, 46, qMax(60, rightW - 128), 30);
    m_baseColor->setGeometry(x2, 82, 84, 30);
    m_lineColor->setGeometry(x2 + 92, 82, 84, 30);
    const int y = h - 38;
    int x = left;
    for (ElButton* button : {m_save, m_delete, m_apply, m_default}) {
        button->setGeometry(x, y, 84, 28);
        x += 90;
    }
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryStyleManager
// ═══════════════════════════════════════════════════════════════════════════

DiaryStyleManager::DiaryStyleManager(QWidget* parent) : ElWidget(parent) {
    m_list = new DiaryRowList(this);
    m_list->setEmptyText(QStringLiteral("暂无样式"));
    m_name = new ElInput(QString(), this);
    m_name->setPlaceholder(QStringLiteral("样式名称"));
    m_level = new ElSelect(this);
    m_level->setOptions(QStringList{QStringLiteral("正文"), QStringLiteral("标题 1"), QStringLiteral("标题 2"),
                                    QStringLiteral("标题 3"), QStringLiteral("标题 4")});
    m_scale = new ElInput(QStringLiteral("1.0"), this);
    m_lineHeight = new ElInput(QStringLiteral("135"), this);
    m_align = new ElSelect(this);
    m_align->setOptions(QStringList{QStringLiteral("左对齐"), QStringLiteral("居中"), QStringLiteral("右对齐")});
    m_bold = new ElSwitch(false, this);
    m_italic = new ElSwitch(false, this);
    m_underline = new ElSwitch(false, this);
    m_save = new ElButton(QStringLiteral("保存样式"), this);
    m_save->setButtonType(ElButtonType::Primary);
    m_delete = new ElButton(QStringLiteral("删除"), this);
    connect(m_list, &DiaryRowList::rowActivated, this, [this](int index) {
        if (index < 0 || index >= m_styles.size()) return;
        selectStyle(m_styles.at(index).name);
    });
    connect(m_save, &ElButton::clicked, this, [this]() { emit saveRequested(currentDef()); });
    connect(m_delete, &ElButton::clicked, this, [this]() {
        if (!m_selected.isEmpty()) emit deleteRequested(m_selected);
    });
}

void DiaryStyleManager::setStyles(const QList<DiaryStyleDef>& styles) {
    m_styles = styles;
    QList<DiaryRow> rows;
    for (const DiaryStyleDef& style : styles) {
        DiaryRow row;
        row.id = style.name;
        row.title = style.name;
        row.subtitle = QStringLiteral("字号 %1× · 行距 %2% · %3")
                           .arg(style.fontScale, 0, 'f', 2).arg(style.lineHeight, 0, 'f', 0)
                           .arg(style.bold ? QStringLiteral("粗体") : QStringLiteral("常规"));
        row.right = style.builtIn ? QStringLiteral("内置") : QStringLiteral("自定义");
        rows.append(row);
    }
    m_list->setRows(rows);
    if (!styles.isEmpty()) {
        QString keep = m_selected;
        if (keep.isEmpty() || !findStyle(styles, keep)) keep = styles.first().name;
        selectStyle(keep);
    }
}

void DiaryStyleManager::selectStyle(const QString& name) {
    const DiaryStyleDef* style = findStyle(m_styles, name);
    if (style == nullptr) return;
    m_selected = style->name;
    for (int i = 0; i < m_styles.size(); ++i) {
        if (m_styles.at(i).name == m_selected) {
            m_list->setSelectedIndex(i);
            break;
        }
    }
    showStyle(m_selected);
}

void DiaryStyleManager::showStyle(const QString& name) {
    const DiaryStyleDef* style = findStyle(m_styles, name);
    if (style == nullptr) return;
    QSignalBlocker b1(m_name);
    QSignalBlocker b2(m_level);
    QSignalBlocker b3(m_scale);
    QSignalBlocker b4(m_lineHeight);
    QSignalBlocker b5(m_align);
    QSignalBlocker b6(m_bold);
    QSignalBlocker b7(m_italic);
    QSignalBlocker b8(m_underline);
    m_name->setText(style->name);
    m_level->setValue(style->headingLevel == 0 ? QStringLiteral("正文")
                                               : QStringLiteral("标题 %1").arg(style->headingLevel));
    m_scale->setText(QString::number(style->fontScale, 'f', 2));
    m_lineHeight->setText(QString::number(style->lineHeight, 'f', 0));
    m_align->setValue(style->alignment == 1 ? QStringLiteral("居中")
                                            : (style->alignment == 2 ? QStringLiteral("右对齐") : QStringLiteral("左对齐")));
    m_bold->setChecked(style->bold);
    m_italic->setChecked(style->italic);
    m_underline->setChecked(style->underline);
}

DiaryStyleDef DiaryStyleManager::currentDef() const {
    DiaryStyleDef style;
    if (const DiaryStyleDef* base = findStyle(m_styles, m_selected)) {
        style = *base;
        style.builtIn = false;
    }
    style.name = m_name->text().trimmed();
    const QString level = m_level->value();
    style.headingLevel = level == QStringLiteral("标题 1") ? 1
        : (level == QStringLiteral("标题 2") ? 2
        : (level == QStringLiteral("标题 3") ? 3
        : (level == QStringLiteral("标题 4") ? 4 : 0)));
    const double scale = m_scale->text().trimmed().toDouble();
    style.fontScale = qBound(0.6, scale > 0 ? scale : 1.0, 3.0);
    const double lineHeight = m_lineHeight->text().trimmed().toDouble();
    style.lineHeight = qBound(80.0, lineHeight > 0 ? lineHeight : 135.0, 300.0);
    const QString align = m_align->value();
    style.alignment = align == QStringLiteral("居中") ? 1 : (align == QStringLiteral("右对齐") ? 2 : 0);
    style.bold = m_bold->isChecked();
    style.italic = m_italic->isChecked();
    style.underline = m_underline->isChecked();
    style.builtIn = false;
    return style;
}

QString DiaryStyleManager::selectedName() const { return m_selected; }

QStringList DiaryStyleManager::styleNames() const {
    QStringList names;
    for (const DiaryStyleDef& style : m_styles) names.append(style.name);
    return names;
}

void DiaryStyleManager::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    painter->fillRect(rect(), skin.dialogBg);
    const int listW = qMin(210, width() / 3);
    const int left = listW + 20;
    ElPlus::drawText(painter, QRectF(left, 10, 80, 30), QStringLiteral("名称"), toolFont(12),
                     elColor(skin.panelText), int(Qt::AlignLeft | Qt::AlignVCenter));
    ElPlus::drawText(painter, QRectF(left, 82, 80, 30), QStringLiteral("级别"), toolFont(12),
                     elColor(skin.panelText), int(Qt::AlignLeft | Qt::AlignVCenter));
    ElPlus::drawText(painter, QRectF(left, 118, 80, 30), QStringLiteral("字号倍率"), toolFont(12),
                     elColor(skin.panelText), int(Qt::AlignLeft | Qt::AlignVCenter));
    ElPlus::drawText(painter, QRectF(left, 154, 80, 30), QStringLiteral("行距 %"), toolFont(12),
                     elColor(skin.panelText), int(Qt::AlignLeft | Qt::AlignVCenter));
    ElPlus::drawText(painter, QRectF(left, 190, 80, 30), QStringLiteral("对齐"), toolFont(12),
                     elColor(skin.panelText), int(Qt::AlignLeft | Qt::AlignVCenter));
    ElPlus::drawText(painter, QRectF(left, 226, 80, 24), QStringLiteral("字形"), toolFont(12),
                     elColor(skin.panelText), int(Qt::AlignLeft | Qt::AlignVCenter));
}

void DiaryStyleManager::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    layoutChildren();
}

void DiaryStyleManager::layoutChildren() {
    const int w = width();
    const int h = height();
    const int listW = qMin(210, w / 3);
    const int left = listW + 20;
    m_list->setGeometry(10, 10, listW, h - 20);
    const int fieldW = qMax(100, w - left - 90);
    m_name->setGeometry(left + 74, 10, fieldW, 30);
    m_level->setGeometry(left + 74, 82, 122, 30);
    m_scale->setGeometry(left + 74, 118, 90, 30);
    m_lineHeight->setGeometry(left + 74, 154, 90, 30);
    m_align->setGeometry(left + 74, 190, 122, 30);
    m_bold->setGeometry(left + 74, 228, 44, 22);
    m_italic->setGeometry(left + 130, 228, 44, 22);
    m_underline->setGeometry(left + 186, 228, 44, 22);
    m_save->setGeometry(left + 74, h - 38, 92, 28);
    m_delete->setGeometry(left + 174, h - 38, 78, 28);
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryToolbarCustomize
// ═══════════════════════════════════════════════════════════════════════════

DiaryToolbarCustomize::DiaryToolbarCustomize(QWidget* parent) : ElWidget(parent) {
    m_list = new DiaryRowList(this);
    m_list->setCheckboxesStrike(false);
    const QList<QPair<QString, QString>> all = allToolbarCommands();
    QList<DiaryRow> rows;
    for (const auto& item : all) {
        DiaryRow row;
        row.id = item.first;
        row.title = item.second;
        row.subtitle = item.first;
        row.checkable = true;
        rows.append(row);
    }
    m_list->setRows(rows);
    m_reset = new ElButton(QStringLiteral("恢复默认"), this);
    m_apply = new ElButton(QStringLiteral("应用"), this);
    m_apply->setButtonType(ElButtonType::Primary);
    connect(m_reset, &ElButton::clicked, this, [this]() {
        setCommands(defaultToolbarCommands());
    });
    connect(m_apply, &ElButton::clicked, this, [this]() {
        emit applied(commands());
    });
}

void DiaryToolbarCustomize::setCommands(const QStringList& commands) {
    QList<DiaryRow> rows = m_list->rows();
    for (DiaryRow& row : rows) row.checked = commands.contains(row.id);
    m_list->setRows(rows);
}

QStringList DiaryToolbarCustomize::commands() const {
    QStringList result;
    for (const DiaryRow& row : m_list->rows()) {
        if (row.checked && !row.id.isEmpty()) result.append(row.id);
    }
    return result;
}

void DiaryToolbarCustomize::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    painter->fillRect(rect(), skin.dialogBg);
    ElPlus::drawText(painter, QRectF(14, 8, width() - 28, 20),
                     QStringLiteral("勾选需要显示在编辑器工具栏上的按钮"), toolFont(11),
                     elColor(skin.panelMuted), int(Qt::AlignLeft | Qt::AlignVCenter), true);
}

void DiaryToolbarCustomize::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    m_list->setGeometry(10, 34, qMax(100, width() - 20), qMax(60, height() - 34 - 44));
    m_apply->setGeometry(width() - 94, height() - 36, 80, 28);
    m_reset->setGeometry(width() - 182, height() - 36, 80, 28);
}

} // namespace DiaryUi
