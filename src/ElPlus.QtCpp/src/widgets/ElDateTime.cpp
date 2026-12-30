#include "ElPlus/ElDateTime.h"
#include "ElPlus/ElIcons.h"
#include "ElPlus/ElOverlay.h"
#include "ElPlus/ElPainting.h"

#include <QDate>
#include <QFontMetricsF>
#include <QMouseEvent>
#include <QPainter>
#include <QTime>
#include <QWheelEvent>

namespace ElPlus {

namespace {

const ElColor kTransparent(0, 0, 0, 0);

double scalar(const ElWidget* w, const QString& key) {
    const ElTokenValue value = w->token(key);
    return value.kind == ElTokenKind::Number ? value.number
         : value.kind == ElTokenKind::Thickness ? value.thickness.left : 0.0;
}

QDate firstDayOfMonth(const QDate& date) { return QDate(date.year(), date.month(), 1); }

// 周一为一周第一天（与 Element Plus 默认一致）
int columnOf(const QDate& date) { return date.dayOfWeek() - 1; }

} // namespace

// ═══════════════════════════════════════════════════════════════════════════
// 日历弹层（ElDatePicker 内部使用）
// ═══════════════════════════════════════════════════════════════════════════
class DatePanelPopup : public ElOverlay {
public:
    QDate displayMonth;
    QDate selectedDate;
    QList<ElDateShortcut> shortcuts;
    std::function<void(const QDate&)> onPick;

    explicit DatePanelPopup(QWidget* parent = nullptr) : ElOverlay(parent) {
        setAttribute(Qt::WA_DeleteOnClose, true);
        setShowArrow(true);
        setPlacement(ElOverlayPlacement::BottomStart);
    }

    QString paddingToken() const override { return QStringLiteral("ElDatePickerDropdownPadding"); }

    double panelWidth() const { return scalar(this, QStringLiteral("ElDatePickerPanelWidth")); }
    double headerHeight() const { return scalar(this, QStringLiteral("ElDatePickerHeaderHeight")); }
    double weekHeight() const { return scalar(this, QStringLiteral("ElDatePickerWeekHeight")); }
    double cellHeight() const { return scalar(this, QStringLiteral("ElDatePickerCellHeight")); }

    double shortcutWidth() const {
        return shortcuts.isEmpty() ? 0.0
            : scalar(this, QStringLiteral("ElDatePickerShortcutWidth"))
              + tokenThickness(QStringLiteral("ElDatePickerShortcutPanelMargin")).right;
    }

    double shortcutRowHeight() const {
        const QFont font = makePixelFont(scalar(this, QStringLiteral("ElDatePickerShortcutFontSize")));
        const ElThickness pad = tokenThickness(QStringLiteral("ElDatePickerShortcutPadding"));
        const ElThickness margin = tokenThickness(QStringLiteral("ElDatePickerShortcutMargin"));
        return QFontMetricsF(font).height() + pad.top + pad.bottom + margin.top + margin.bottom;
    }

    QList<QRectF> shortcutRects() const {
        QList<QRectF> rects;
        if (shortcuts.isEmpty()) {
            return rects;
        }
        const ElThickness panelPad = tokenThickness(QStringLiteral("ElDatePickerShortcutPanelPadding"));
        const double width = scalar(this, QStringLiteral("ElDatePickerShortcutWidth"));
        const double rowH = shortcutRowHeight();
        const double left = rect().left() + tokenThickness(paddingTokenName).left + panelPad.left;
        double y = rect().top() + tokenThickness(paddingTokenName).top + panelPad.top;
        for (int i = 0; i < shortcuts.size(); ++i) {
            rects.append(QRectF(left, y, width, rowH));
            y += rowH;
        }
        return rects;
    }

    QSize bodySizeHint() const override {
        const double width = panelWidth() + shortcutWidth();
        double height = headerHeight() + weekHeight() + cellHeight() * 6;
        if (!shortcuts.isEmpty()) {
            const ElThickness panelPad = tokenThickness(QStringLiteral("ElDatePickerShortcutPanelPadding"));
            height = qMax(height, panelPad.top + panelPad.bottom + shortcuts.size() * shortcutRowHeight());
        }
        return QSize(qRound(width), qRound(height));
    }

    QRectF contentRect() const {
        const ElThickness pad = tokenThickness(paddingTokenName);
        return QRectF(rect()).adjusted(pad.left, pad.top, -pad.right, -pad.bottom);
    }

    QRectF calendarRect() const {
        QRectF content = contentRect();
        content.setLeft(content.left() + shortcutWidth());
        return content;
    }

    QRectF prevRect() const {
        const QRectF content = calendarRect();
        const double btn = scalar(this, QStringLiteral("ElDatePickerHeaderButtonPadding")) + 20;
        return QRectF(content.left(), content.top(), qMin(btn, content.width() / 4.0), headerHeight());
    }

    QRectF nextRect() const {
        const QRectF content = calendarRect();
        const double btn = scalar(this, QStringLiteral("ElDatePickerHeaderButtonPadding")) + 20;
        return QRectF(content.right() - qMin(btn, content.width() / 4.0), content.top(),
                      qMin(btn, content.width() / 4.0), headerHeight());
    }

    QString paddingTokenName = QStringLiteral("ElDatePickerDropdownPadding");

    void paintBody(QPainter* painter, const QRectF& fullContent) override {
        if (!shortcuts.isEmpty()) {
            const ElThickness panelBorder = tokenThickness(QStringLiteral("ElDatePickerShortcutPanelBorderThickness"));
            const double panelRight = fullContent.left()
                + scalar(this, QStringLiteral("ElDatePickerShortcutWidth"))
                + tokenThickness(QStringLiteral("ElDatePickerShortcutPanelMargin")).right / 2.0;
            if (panelBorder.right > 0) {
                painter->fillRect(QRectF(panelRight, fullContent.top(), panelBorder.right, fullContent.height()),
                                  color(QStringLiteral("BorderLight")).toQColor());
            }
            const QFont shortcutFont = makePixelFont(scalar(this, QStringLiteral("ElDatePickerShortcutFontSize")));
            const ElThickness pad = tokenThickness(QStringLiteral("ElDatePickerShortcutPadding"));
            const double radius = scalar(this, QStringLiteral("ElDatePickerShortcutRadius"));
            const QList<QRectF> shortcutBoxes = shortcutRects();
            for (int i = 0; i < shortcutBoxes.size() && i < shortcuts.size(); ++i) {
                const QRectF box = shortcutBoxes.at(i).adjusted(0, pad.top, 0, -pad.bottom);
                paintBox(painter, box, color(QStringLiteral("FillLight")), kTransparent, 0, radius);
                drawText(painter, box, shortcuts.at(i).text, shortcutFont,
                         color(QStringLiteral("TextRegular")), int(Qt::AlignCenter), true);
            }
        }
        const QRectF content = calendarRect();
        const QFont headerFont = makePixelFont(scalar(this, QStringLiteral("ElDatePickerHeaderFontSize")),
                                               qRound(scalar(this, QStringLiteral("ElDatePickerHeaderFontWeight"))));
        const QFont weekFont = makePixelFont(scalar(this, QStringLiteral("ElDatePickerWeekFontSize")));
        const QFont cellFont = makePixelFont(scalar(this, QStringLiteral("ElDatePickerCellFontSize")));
        const QFontMetricsF hm(headerFont), wm(weekFont), cm(cellFont);

        drawText(painter, QRectF(content.left(), content.top(), content.width(), headerHeight()),
                 QStringLiteral("%1 年 %2 月").arg(displayMonth.year()).arg(displayMonth.month()),
                 headerFont, color(QStringLiteral("TextPrimary")), int(Qt::AlignCenter));
        ElIcons::paint(painter, prevRect(), QStringLiteral("arrow-left"), color(QStringLiteral("TextRegular")));
        ElIcons::paint(painter, nextRect(), QStringLiteral("arrow-right"), color(QStringLiteral("TextRegular")));

        const double cellW = content.width() / 7.0;
        double y = content.top() + headerHeight();
        const QStringList weekdays = localeText(QStringLiteral("el.datepicker.weekdays"),
                                                QStringLiteral("一,二,三,四,五,六,日")).split(QLatin1Char(','));
        for (int c = 0; c < 7; ++c) {
            drawText(painter, QRectF(content.left() + c * cellW, y, cellW, weekHeight()),
                     c < weekdays.size() ? weekdays.at(c) : QString::number(c + 1),
                     weekFont, color(QStringLiteral("TextSecondary")), int(Qt::AlignCenter));
        }
        y += weekHeight();
        const QDate first = firstDayOfMonth(displayMonth);
        const int offset = columnOf(first);
        const QDate gridStart = first.addDays(-offset);
        const double cellH = cellHeight();
        const double margin = scalar(this, QStringLiteral("ElDatePickerCellMargin"));
        const double radius = scalar(this, QStringLiteral("ElDatePickerCellRadius"));
        const QDate today = QDate::currentDate();
        for (int row = 0; row < 6; ++row) {
            for (int col = 0; col < 7; ++col) {
                const QDate date = gridStart.addDays(row * 7 + col);
                const QRectF cell(content.left() + col * cellW + margin, y + row * cellH + margin,
                                  cellW - margin * 2, cellH - margin * 2);
                const bool inMonth = date.month() == displayMonth.month();
                const bool selected = date == selectedDate;
                const bool isToday = date == today;
                if (selected) {
                    paintBox(painter, cell, color(QStringLiteral("Primary")), kTransparent, 0, radius);
                } else if (isToday) {
                    paintBorder(painter, cell, color(QStringLiteral("Primary")),
                                tokenThickness(QStringLiteral("ElDatePickerBorderWidth")).left, radius);
                }
                ElColor fg = inMonth ? color(QStringLiteral("TextRegular"))
                                     : color(QStringLiteral("TextPlaceholder"));
                if (selected) fg = color(QStringLiteral("White"));
                else if (isToday) fg = color(QStringLiteral("Primary"));
                drawText(painter, cell, QString::number(date.day()), cellFont, fg, int(Qt::AlignCenter));
            }
        }
        Q_UNUSED(hm); Q_UNUSED(wm); Q_UNUSED(cm);
    }

    void mouseReleaseEvent(QMouseEvent* event) override {
        if (event->button() != Qt::LeftButton) {
            ElOverlay::mouseReleaseEvent(event);
            return;
        }
        const QPointF pos = event->position();
        if (!shortcuts.isEmpty()) {
            const QList<QRectF> shortcutBoxes = shortcutRects();
            for (int i = 0; i < shortcutBoxes.size() && i < shortcuts.size(); ++i) {
                if (shortcutBoxes.at(i).contains(pos)) {
                    if (onPick) onPick(shortcuts.at(i).date);
                    closeOverlay();
                    event->accept();
                    return;
                }
            }
        }
        if (prevRect().contains(pos)) {
            displayMonth = displayMonth.addMonths(-1);
            update();
            event->accept();
            return;
        }
        if (nextRect().contains(pos)) {
            displayMonth = displayMonth.addMonths(1);
            update();
            event->accept();
            return;
        }
        const QRectF content = calendarRect();
        const double cellW = content.width() / 7.0;
        const double cellH = cellHeight();
        const double gridTop = content.top() + headerHeight() + weekHeight();
        if (pos.y() >= gridTop) {
            const int col = int((pos.x() - content.left()) / cellW);
            const int row = int((pos.y() - gridTop) / cellH);
            if (col >= 0 && col < 7 && row >= 0 && row < 6) {
                const QDate first = firstDayOfMonth(displayMonth);
                const QDate date = first.addDays(-columnOf(first) + row * 7 + col);
                if (onPick) onPick(date);
                closeOverlay();
                event->accept();
                return;
            }
        }
        ElOverlay::mouseReleaseEvent(event);
    }
};

// ═══════════════════════════════════════════════════════════════════════════
// ElDatePicker
// ═══════════════════════════════════════════════════════════════════════════
ElDatePicker::ElDatePicker(const QDate& value, QWidget* parent)
    : ElWidget(parent), m_date(value) {
    setCursor(Qt::PointingHandCursor);
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Fixed);
}

void ElDatePicker::setDate(const QDate& date) {
    if (m_date == date) return;
    m_date = date;
    update();
    emit dateChanged(m_date);
}

QString ElDatePicker::valueText() const {
    if (!m_date.isValid()) {
        return QString();
    }
    if (m_type == ElDatePickerType::Year) {
        return m_date.toString(QStringLiteral("yyyy"));
    }
    if (m_type == ElDatePickerType::Month) {
        return m_date.toString(QStringLiteral("yyyy-MM"));
    }
    return m_date.toString(QStringLiteral("yyyy-MM-dd"));
}

void ElDatePicker::setValueText(const QString& textValue) {
    const QString trimmed = textValue.trimmed();
    QDate parsed;
    if (m_type == ElDatePickerType::Year) {
        int year = trimmed.toInt();
        if (year > 0) {
            parsed = QDate(year, 1, 1);
        }
    } else if (m_type == ElDatePickerType::Month) {
        const QStringList parts = trimmed.split(QLatin1Char('-'), Qt::SkipEmptyParts);
        if (parts.size() >= 2) {
            parsed = QDate(parts.at(0).toInt(), parts.at(1).toInt(), 1);
        }
    } else {
        parsed = QDate::fromString(trimmed, QStringLiteral("yyyy-MM-dd"));
    }
    if (parsed.isValid()) setDate(parsed);
}

void ElDatePicker::setPickerType(ElDatePickerType type) { m_type = type; update(); }
void ElDatePicker::setPlaceholder(const QString& placeholder) { m_placeholder = placeholder; update(); }
void ElDatePicker::setClearable(bool clearable) { m_clearable = clearable; update(); }

QSize ElDatePicker::sizeHint() const {
    return QSize(220, qRound(scalar(this, QStringLiteral("ElDatePickerHeight") + sizeVariant())));
}

void ElDatePicker::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const QString suffix = sizeVariant();
    const double radius = scalar(this, QStringLiteral("ElDatePickerRadius"));
    const double borderWidth = scalar(this, QStringLiteral("ElDatePickerBorderWidth"));
    const double height = scalar(this, QStringLiteral("ElDatePickerHeight") + suffix);
    const ElThickness padding = tokenThickness(QStringLiteral("ElDatePickerPadding") + suffix);
    const double icon = scalar(this, QStringLiteral("ElDatePickerIconSize"));
    const double gap = scalar(this, QStringLiteral("ElDatePickerIconGap"));
    const bool disabled = !isEnabled();
    const ElColor border = disabled ? color(QStringLiteral("DisabledBorder"))
        : (m_hovered ? color(QStringLiteral("PrimaryLight5")) : color(QStringLiteral("Border")));
    paintSurface(painter, rect.adjusted(0.5, 0.5, -0.5, -0.5),
                 color(disabled ? QStringLiteral("DisabledBg") : QStringLiteral("BgBase")),
                 border, borderWidth, radius,
                 disabled ? ElShadow{} : tokenShadow(QStringLiteral("ElInputShadow")), 0.0);
    const QRectF iconRect(width() - padding.right - icon, (height - icon) / 2.0, icon, icon);
    m_clearRect = QRectF();
    if (m_clearable && m_date.isValid() && m_hovered && !disabled) {
        const double box = scalar(this, QStringLiteral("ElDatePickerClearBoxSize"));
        m_clearRect = QRectF(iconRect.left() - gap - box, (height - box) / 2.0, box, box);
        ElIcons::paint(painter, m_clearRect, QStringLiteral("circle-close"),
                       color(QStringLiteral("TextPlaceholder")));
    } else {
        ElIcons::paint(painter, iconRect, QStringLiteral("calendar"),
                       color(QStringLiteral("TextPlaceholder")));
    }
    const double right = m_clearRect.isNull() ? iconRect.left() - gap : m_clearRect.left() - gap;
    const QFont font = makeFont(QStringLiteral("ElDatePickerFontSize") + suffix);
    const QString display = m_date.isValid() ? valueText() : m_placeholder;
    drawText(painter, QRectF(padding.left, 0, qMax(0.0, right - padding.left), height), display, font,
             m_date.isValid() ? color(QStringLiteral("TextRegular"))
                              : color(QStringLiteral("TextPlaceholder")),
             int(Qt::AlignLeft | Qt::AlignVCenter), true);
}

void ElDatePicker::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && isEnabled()) {
        if (!m_clearRect.isNull() && m_clearRect.contains(event->position())) {
            m_date = QDate();
            emit cleared();
            update();
            event->accept();
            return;
        }
        if (!m_popup.isNull()) {
            if (auto* old = qobject_cast<ElOverlay*>(m_popup.data())) old->closeOverlay();
            m_popup = nullptr;
        }
        auto* popup = new DatePanelPopup(this);
        popup->displayMonth = m_date.isValid() ? m_date : QDate::currentDate();
        popup->selectedDate = m_date;
        popup->shortcuts = m_shortcuts;
        popup->setOffset(qRound(scalar(this, QStringLiteral("ElDatePickerDropdownOffset"))));
        QPointer<ElDatePicker> self(this);
        popup->onPick = [self](const QDate& date) {
            if (self) {
                self->setDate(date);
            }
        };
        connect(popup, &ElOverlay::closed, this, [this]() { m_popup = nullptr; update(); });
        m_popup = popup;
        popup->showAt(this);
        event->accept();
        return;
    }
    ElWidget::mouseReleaseEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElTimePicker 弹层
// ═══════════════════════════════════════════════════════════════════════════
class TimePanelPopup : public ElOverlay {
public:
    QTime selectedTime;
    bool withSeconds = false;
    std::function<void(const QTime&)> onPick;

    explicit TimePanelPopup(QWidget* parent = nullptr) : ElOverlay(parent) {
        setAttribute(Qt::WA_DeleteOnClose, true);
        setShowArrow(false);
        setPlacement(ElOverlayPlacement::BottomStart);
    }

    QString paddingToken() const override { return QStringLiteral("ElTimePickerDropdownPadding"); }

    int columnCount() const { return withSeconds ? 3 : 2; }
    double columnWidth() const { return scalar(this, QStringLiteral("ElTimePickerColumnWidth")); }
    double columnHeight() const { return scalar(this, QStringLiteral("ElTimePickerColumnHeight")); }
    double itemHeight() const { return scalar(this, QStringLiteral("ElTimePickerItemHeight")); }

    QRectF contentRect() const {
        const ElThickness pad = tokenThickness(QStringLiteral("ElTimePickerDropdownPadding"));
        return QRectF(rect()).adjusted(pad.left, pad.top, -pad.right, -pad.bottom);
    }

    QSize bodySizeHint() const override {
        return QSize(qRound(columnWidth() * columnCount()), qRound(columnHeight()));
    }

    void paintBody(QPainter* painter, const QRectF& content) override {
        const QFont font = makePixelFont(scalar(this, QStringLiteral("ElTimePickerItemFontSize")));
        const double itemH = itemHeight();
        const double radius = scalar(this, QStringLiteral("ElTimePickerItemRadius"));
        const int values[3] = {selectedTime.hour(), selectedTime.minute(), selectedTime.second()};
        const int maxValues[3] = {24, 60, withSeconds ? 60 : 1};
        for (int col = 0; col < columnCount(); ++col) {
            const double x = content.left() + col * columnWidth();
            const int maxValue = maxValues[col];
            const int visible = qMax(1, int(columnHeight() / itemH));
            const int selected = values[col];
            int start = qMax(0, selected - visible / 2);
            if (start + visible > maxValue) start = qMax(0, maxValue - visible);
            for (int i = 0; i < visible; ++i) {
                const int value = start + i;
                if (value >= maxValue) break;
                const QRectF row(x, content.top() + i * itemH, columnWidth(), itemH);
                if (value == selected) {
                    paintBox(painter, row, color(QStringLiteral("PrimaryLight9")), kTransparent, 0, radius);
                }
                const QString text = QString::number(value).rightJustified(2, QLatin1Char('0'));
                drawText(painter, row, text, font,
                         value == selected ? color(QStringLiteral("Primary"))
                                           : color(QStringLiteral("TextRegular")),
                         int(Qt::AlignCenter));
            }
        }
    }

    void mouseReleaseEvent(QMouseEvent* event) override {
        if (event->button() == Qt::LeftButton) {
            const QRectF content = contentRect();
            const double itemH = itemHeight();
            const int col = int((event->position().x() - content.left()) / qMax(1.0, columnWidth()));
            const int row = int((event->position().y() - content.top()) / qMax(1.0, itemH));
            const int maxValues[3] = {24, 60, withSeconds ? 60 : 1};
            if (col >= 0 && col < columnCount() && row >= 0) {
                const int visible = qMax(1, int(columnHeight() / itemH));
                const int values[3] = {selectedTime.hour(), selectedTime.minute(), selectedTime.second()};
                int start = qMax(0, values[col] - visible / 2);
                if (start + visible > maxValues[col]) start = qMax(0, maxValues[col] - visible);
                const int value = start + row;
                if (value < maxValues[col]) {
                    QTime next = selectedTime;
                    if (col == 0) next.setHMS(value, next.minute(), next.second());
                    else if (col == 1) next.setHMS(next.hour(), value, next.second());
                    else next.setHMS(next.hour(), next.minute(), value);
                    selectedTime = next;
                    if (onPick) onPick(next);
                    update();
                }
                event->accept();
                return;
            }
        }
        ElOverlay::mouseReleaseEvent(event);
    }
};

// ═══════════════════════════════════════════════════════════════════════════
// ElTimePicker
// ═══════════════════════════════════════════════════════════════════════════
ElTimePicker::ElTimePicker(const QTime& value, QWidget* parent)
    : ElWidget(parent), m_time(value) {
    setCursor(Qt::PointingHandCursor);
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Fixed);
}

void ElTimePicker::setTime(const QTime& time) {
    if (m_time == time) return;
    m_time = time;
    update();
    emit timeChanged(m_time);
}

QString ElTimePicker::valueText() const {
    return m_time.toString(m_withSeconds ? QStringLiteral("HH:mm:ss") : QStringLiteral("HH:mm"));
}

void ElTimePicker::setValueText(const QString& textValue) {
    const QTime parsed = QTime::fromString(textValue.trimmed(),
                                           m_withSeconds ? QStringLiteral("HH:mm:ss")
                                                         : QStringLiteral("HH:mm"));
    if (parsed.isValid()) setTime(parsed);
}

void ElTimePicker::setPlaceholder(const QString& placeholder) { m_placeholder = placeholder; update(); }
void ElTimePicker::setWithSeconds(bool seconds) { m_withSeconds = seconds; update(); }
void ElTimePicker::setClearable(bool clearable) { m_clearable = clearable; update(); }

QSize ElTimePicker::sizeHint() const {
    return QSize(180, qRound(scalar(this, QStringLiteral("ElTimePickerHeight") + sizeVariant())));
}

void ElTimePicker::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const QString suffix = sizeVariant();
    const double radius = scalar(this, QStringLiteral("ElTimePickerRadius"));
    const double borderWidth = scalar(this, QStringLiteral("ElTimePickerBorderWidth"));
    const double height = scalar(this, QStringLiteral("ElTimePickerHeight") + suffix);
    const ElThickness padding = tokenThickness(QStringLiteral("ElTimePickerPadding") + suffix);
    const double icon = scalar(this, QStringLiteral("ElTimePickerIconSize"));
    const double gap = scalar(this, QStringLiteral("ElTimePickerIconGap"));
    const bool disabled = !isEnabled();
    const ElColor border = disabled ? color(QStringLiteral("DisabledBorder"))
        : (m_hovered ? color(QStringLiteral("PrimaryLight5")) : color(QStringLiteral("Border")));
    paintSurface(painter, rect.adjusted(0.5, 0.5, -0.5, -0.5),
                 color(disabled ? QStringLiteral("DisabledBg") : QStringLiteral("BgBase")),
                 border, borderWidth, radius,
                 disabled ? ElShadow{} : tokenShadow(QStringLiteral("ElInputShadow")), 0.0);
    const QRectF iconRect(width() - padding.right - icon, (height - icon) / 2.0, icon, icon);
    m_clearRect = QRectF();
    if (m_clearable && m_time.isValid() && m_hovered && !disabled) {
        const double box = scalar(this, QStringLiteral("ElTimePickerClearBoxSize"));
        m_clearRect = QRectF(iconRect.left() - gap - box, (height - box) / 2.0, box, box);
        ElIcons::paint(painter, m_clearRect, QStringLiteral("circle-close"),
                       color(QStringLiteral("TextPlaceholder")));
    } else {
        ElIcons::paint(painter, iconRect, QStringLiteral("clock"), color(QStringLiteral("TextPlaceholder")));
    }
    const double right = m_clearRect.isNull() ? iconRect.left() - gap : m_clearRect.left() - gap;
    const QFont font = makeFont(QStringLiteral("ElTimePickerFontSize") + suffix);
    const QString display = m_time.isValid() ? valueText() : m_placeholder;
    drawText(painter, QRectF(padding.left, 0, qMax(0.0, right - padding.left), height),
             display, font,
             m_time.isValid() ? color(QStringLiteral("TextRegular")) : color(QStringLiteral("TextPlaceholder")),
             int(Qt::AlignLeft | Qt::AlignVCenter), true);
}

void ElTimePicker::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && isEnabled()) {
        if (!m_clearRect.isNull() && m_clearRect.contains(event->position())) {
            m_time = QTime();
            emit cleared();
            update();
            event->accept();
            return;
        }
        if (!m_popup.isNull()) {
            if (auto* old = qobject_cast<ElOverlay*>(m_popup.data())) old->closeOverlay();
            m_popup = nullptr;
        }
        auto* popup = new TimePanelPopup(this);
        popup->selectedTime = m_time.isValid() ? m_time : QTime(0, 0);
        popup->withSeconds = m_withSeconds;
        popup->setOffset(qRound(scalar(this, QStringLiteral("ElTimePickerDropdownOffset"))));
        QPointer<ElTimePicker> self(this);
        popup->onPick = [self](const QTime& time) {
            if (self) {
                self->setTime(time);
            }
        };
        connect(popup, &ElOverlay::closed, this, [this]() { m_popup = nullptr; update(); });
        m_popup = popup;
        popup->showAt(this);
        event->accept();
        return;
    }
    ElWidget::mouseReleaseEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElTimeSelect
// ═══════════════════════════════════════════════════════════════════════════
class TimeSelectPopup : public ElOverlay {
public:
    QStringList options;
    QString selected;
    double scroll = 0;
    std::function<void(const QString&)> onSelect;
    int hoverIndex = -1;

    explicit TimeSelectPopup(QWidget* parent = nullptr) : ElOverlay(parent) {
        setAttribute(Qt::WA_DeleteOnClose, true);
        setShowArrow(false);
        setPlacement(ElOverlayPlacement::BottomStart);
        setMouseTracking(true);
    }

    QString paddingToken() const override { return QStringLiteral("ElTimeSelectDropdownPadding"); }

    QRectF contentRect() const {
        const ElThickness pad = tokenThickness(QStringLiteral("ElTimeSelectDropdownPadding"));
        return QRectF(rect()).adjusted(pad.left, pad.top, -pad.right, -pad.bottom);
    }

    QSize bodySizeHint() const override {
        const double height = scalar(this, QStringLiteral("ElTimeSelectOptionHeight"));
        const double maxHeight = scalar(this, QStringLiteral("ElTimeSelectDropdownMaxHeight"));
        return QSize(140, qRound(qMin(height * qMax(1, options.size()), maxHeight > 0 ? maxHeight : 240.0)));
    }

    void paintBody(QPainter* painter, const QRectF& content) override {
        const double itemH = scalar(this, QStringLiteral("ElTimeSelectOptionHeight"));
        const ElThickness padding = tokenThickness(QStringLiteral("ElTimeSelectOptionPadding"));
        const QFont font = makePixelFont(scalar(this, QStringLiteral("ElTimeSelectOptionFontSize")));
        const double radius = scalar(this, QStringLiteral("ElTimeSelectOptionRadius"));
        painter->save();
        painter->setClipRect(content);
        double y = content.top() - scroll;
        for (int i = 0; i < options.size(); ++i) {
            const QRectF row(content.left(), y, content.width(), itemH);
            if (row.bottom() < content.top() || row.top() > content.bottom()) {
                y += itemH;
                continue;
            }
            if (i == hoverIndex || options.at(i) == selected) {
                paintBox(painter, row, options.at(i) == selected ? color(QStringLiteral("PrimaryLight9"))
                                                                 : color(QStringLiteral("FillLight")),
                         kTransparent, 0, radius);
            }
            drawText(painter, QRectF(row.left() + padding.left, row.top(), row.width() - padding.left - padding.right, itemH),
                     options.at(i), font,
                     options.at(i) == selected ? color(QStringLiteral("Primary"))
                                               : color(QStringLiteral("TextRegular")),
                     int(Qt::AlignLeft | Qt::AlignVCenter), true);
            y += itemH;
        }
        painter->restore();
    }

    int rowAt(const QPointF& pos) const {
        const QRectF content = contentRect();
        if (!content.contains(pos)) return -1;
        const double itemH = scalar(this, QStringLiteral("ElTimeSelectOptionHeight"));
        return int((pos.y() - content.top() + scroll) / qMax(1.0, itemH));
    }

    void wheelEvent(QWheelEvent* event) override {
        const double itemH = qMax(1.0, scalar(this, QStringLiteral("ElTimeSelectOptionHeight")));
        const QRectF content = contentRect();
        const double maxScroll = qMax(0.0, itemH * options.size() - content.height());
        scroll = qBound(0.0, scroll - event->angleDelta().y() / 120.0 * itemH * 3.0, maxScroll);
        update();
        event->accept();
    }

    void mouseMoveEvent(QMouseEvent* event) override {
        hoverIndex = rowAt(event->position());
        update();
        ElOverlay::mouseMoveEvent(event);
    }

    void mouseReleaseEvent(QMouseEvent* event) override {
        if (event->button() == Qt::LeftButton) {
            const int row = rowAt(event->position());
            if (row >= 0 && row < options.size()) {
                if (onSelect) onSelect(options.at(row));
                closeOverlay();
            }
            event->accept();
            return;
        }
        ElOverlay::mouseReleaseEvent(event);
    }
};

ElTimeSelect::ElTimeSelect(const QString& value, QWidget* parent)
    : ElWidget(parent), m_value(value) {
    m_options.clear();
    for (int h = 0; h < 24; ++h) {
        for (int m = 0; m < 60; m += 30) {
            m_options.append(QStringLiteral("%1:%2")
                                 .arg(h, 2, 10, QLatin1Char('0'))
                                 .arg(m, 2, 10, QLatin1Char('0')));
        }
    }
    setCursor(Qt::PointingHandCursor);
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Fixed);
}

void ElTimeSelect::setValue(const QString& value) {
    if (m_value == value) return;
    m_value = value;
    update();
    emit valueChanged(value);
}

void ElTimeSelect::setPlaceholder(const QString& placeholder) { m_placeholder = placeholder; update(); }
void ElTimeSelect::setClearable(bool clearable) { m_clearable = clearable; update(); }

QSize ElTimeSelect::sizeHint() const {
    return QSize(180, qRound(scalar(this, QStringLiteral("ElTimeSelectHeight") + sizeVariant())));
}

void ElTimeSelect::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const QString suffix = sizeVariant();
    const double radius = scalar(this, QStringLiteral("ElTimeSelectRadius"));
    const double borderWidth = scalar(this, QStringLiteral("ElTimeSelectBorderWidth"));
    const double height = scalar(this, QStringLiteral("ElTimeSelectHeight") + suffix);
    const ElThickness padding = tokenThickness(QStringLiteral("ElTimeSelectPadding") + suffix);
    const double icon = scalar(this, QStringLiteral("ElTimeSelectIconSize"));
    const double gap = scalar(this, QStringLiteral("ElTimeSelectIconGap"));
    const bool disabled = !isEnabled();
    const ElColor border = disabled ? color(QStringLiteral("DisabledBorder"))
        : (m_hovered ? color(QStringLiteral("PrimaryLight5")) : color(QStringLiteral("Border")));
    paintSurface(painter, rect.adjusted(0.5, 0.5, -0.5, -0.5),
                 color(disabled ? QStringLiteral("DisabledBg") : QStringLiteral("BgBase")),
                 border, borderWidth, radius,
                 disabled ? ElShadow{} : tokenShadow(QStringLiteral("ElInputShadow")), 0.0);
    const QRectF iconRect(width() - padding.right - icon, (height - icon) / 2.0, icon, icon);
    m_clearRect = QRectF();
    if (m_clearable && !m_value.isEmpty() && m_hovered && !disabled) {
        const double box = scalar(this, QStringLiteral("ElTimeSelectClearBoxSize"));
        m_clearRect = QRectF(iconRect.left() - gap - box, (height - box) / 2.0, box, box);
        ElIcons::paint(painter, m_clearRect, QStringLiteral("circle-close"),
                       color(QStringLiteral("TextPlaceholder")));
    } else {
        ElIcons::paint(painter, iconRect, QStringLiteral("clock"), color(QStringLiteral("TextPlaceholder")));
    }
    const double right = m_clearRect.isNull() ? iconRect.left() - gap : m_clearRect.left() - gap;
    const QFont font = makeFont(QStringLiteral("ElTimeSelectFontSize") + suffix);
    drawText(painter, QRectF(padding.left, 0, qMax(0.0, right - padding.left), height),
             m_value.isEmpty() ? m_placeholder : m_value, font,
             m_value.isEmpty() ? color(QStringLiteral("TextPlaceholder")) : color(QStringLiteral("TextRegular")),
             int(Qt::AlignLeft | Qt::AlignVCenter), true);
}

void ElTimeSelect::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && isEnabled()) {
        if (!m_clearRect.isNull() && m_clearRect.contains(event->position())) {
            setValue(QString());
            event->accept();
            return;
        }
        if (!m_popup.isNull()) {
            if (auto* old = qobject_cast<ElOverlay*>(m_popup.data())) old->closeOverlay();
            m_popup = nullptr;
        }
        auto* popup = new TimeSelectPopup(this);
        popup->options = m_options;
        popup->selected = m_value;
        popup->setOffset(qRound(scalar(this, QStringLiteral("ElTimeSelectDropdownOffset"))));
        QPointer<ElTimeSelect> self(this);
        popup->onSelect = [self](const QString& value) {
            if (self) {
                self->setValue(value);
            }
        };
        connect(popup, &ElOverlay::closed, this, [this]() { m_popup = nullptr; update(); });
        m_popup = popup;
        popup->showAt(this);
        event->accept();
        return;
    }
    ElWidget::mouseReleaseEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElCalendar
// ═══════════════════════════════════════════════════════════════════════════
ElCalendar::ElCalendar(const QDate& currentDate, QWidget* parent)
    : ElWidget(parent), m_currentDate(firstDayOfMonth(currentDate)),
      m_selectedDate(currentDate) {
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Fixed);
}

void ElCalendar::setCurrentDate(const QDate& date) {
    m_currentDate = firstDayOfMonth(date);
    updateGeometry();
    update();
    emit monthChanged(m_currentDate.year(), m_currentDate.month());
}

void ElCalendar::setSelectedDate(const QDate& date) {
    m_selectedDate = date;
    update();
    emit dateSelected(date);
}

void ElCalendar::setMonth(int year, int month) {
    const QDate date(year, month, 1);
    if (!date.isValid()) return;
    m_currentDate = date;
    update();
    emit monthChanged(year, month);
}

ElCalendar::GridGeometry ElCalendar::geometry() const {
    GridGeometry g;
    const ElThickness padding = tokenThickness(QStringLiteral("ElCalendarPadding"));
    const double x = padding.left;
    const double y = padding.top;
    const double width = qMax(0.0, this->width() - padding.left - padding.right);
    const double headerH = scalar(this, QStringLiteral("ElCalendarHeaderHeight"));
    g.header = QRectF(x, y, width, headerH);
    const double navSize = scalar(this, QStringLiteral("ElCalendarNavButtonSize"));
    g.prev = QRectF(g.header.left(), g.header.top() + (headerH - navSize) / 2.0, navSize, navSize);
    g.next = QRectF(g.header.right() - navSize, g.header.top() + (headerH - navSize) / 2.0, navSize, navSize);
    g.week = QRectF(x, g.header.bottom(), width, scalar(this, QStringLiteral("ElCalendarWeekHeight")));
    g.cellWidth = width / 7.0;
    g.cellHeight = scalar(this, QStringLiteral("ElCalendarCellHeight"));
    g.gridTop = g.week.bottom();
    return g;
}

QSize ElCalendar::sizeHint() const {
    const ElThickness padding = tokenThickness(QStringLiteral("ElCalendarPadding"));
    const double cellH = scalar(this, QStringLiteral("ElCalendarCellHeight"));
    const double width = padding.left + padding.right + 7 * cellH;
    const double height = padding.top + padding.bottom
        + scalar(this, QStringLiteral("ElCalendarHeaderHeight"))
        + scalar(this, QStringLiteral("ElCalendarWeekHeight")) + 6 * cellH;
    return QSize(qRound(width), qRound(height));
}

void ElCalendar::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const double radius = scalar(this, QStringLiteral("ElCalendarRadius"));
    const double borderWidth = scalar(this, QStringLiteral("ElCalendarBorderWidth"));
    paintSurface(painter, rect.adjusted(0.5, 0.5, -0.5, -0.5), color(QStringLiteral("BgBase")),
                 color(QStringLiteral("BorderLight")), borderWidth, radius,
                 tokenShadow(QStringLiteral("ElCardShadow")),
                 tokenNumber(QStringLiteral("ElHighlightSubtleOpacity")));
    const GridGeometry g = geometry();
    const QFont titleFont = makePixelFont(scalar(this, QStringLiteral("ElCalendarTitleFontSize")),
                                          qRound(scalar(this, QStringLiteral("ElCalendarTitleFontWeight"))));
    const QFont weekFont = makePixelFont(scalar(this, QStringLiteral("ElCalendarWeekFontSize")));
    const QFont cellFont = makePixelFont(scalar(this, QStringLiteral("ElCalendarCellFontSize")));
    const double navSize = scalar(this, QStringLiteral("ElCalendarNavButtonSize"));
    const QRectF prevRect = g.prev;
    const QRectF nextRect = g.next;
    ElIcons::paint(painter, prevRect, QStringLiteral("arrow-left"), color(QStringLiteral("TextRegular")));
    ElIcons::paint(painter, nextRect, QStringLiteral("arrow-right"), color(QStringLiteral("TextRegular")));
    Q_UNUSED(navSize);
    drawText(painter, g.header, QStringLiteral("%1 年 %2 月").arg(m_currentDate.year()).arg(m_currentDate.month()),
             titleFont, color(QStringLiteral("TextPrimary")), int(Qt::AlignCenter));
    const QStringList weekdays = localeText(QStringLiteral("el.datepicker.weekdays"),
                                            QStringLiteral("一,二,三,四,五,六,日")).split(QLatin1Char(','));
    for (int c = 0; c < 7; ++c) {
        drawText(painter, QRectF(g.week.left() + c * g.cellWidth, g.week.top(), g.cellWidth, g.week.height()),
                 c < weekdays.size() ? weekdays.at(c) : QString::number(c + 1),
                 weekFont, color(QStringLiteral("TextSecondary")), int(Qt::AlignCenter));
    }
    const double margin = scalar(this, QStringLiteral("ElCalendarCellMargin"));
    const double cellRadius = scalar(this, QStringLiteral("ElCalendarCellRadius"));
    const QDate first = firstDayOfMonth(m_currentDate);
    const QDate gridStart = first.addDays(-columnOf(first));
    const QDate today = QDate::currentDate();
    for (int row = 0; row < 6; ++row) {
        for (int col = 0; col < 7; ++col) {
            const QDate date = gridStart.addDays(row * 7 + col);
            const QRectF cell(g.week.left() + col * g.cellWidth + margin,
                              g.gridTop + row * g.cellHeight + margin,
                              g.cellWidth - margin * 2, g.cellHeight - margin * 2);
            const bool inMonth = date.month() == m_currentDate.month();
            const bool selected = date == m_selectedDate;
            const bool isToday = date == today;
            if (selected) {
                paintBox(painter, cell, color(QStringLiteral("Primary")), kTransparent, 0, cellRadius);
            } else if (isToday) {
                paintBorder(painter, cell, color(QStringLiteral("Primary")), borderWidth, cellRadius);
            }
            ElColor fg = inMonth ? color(QStringLiteral("TextRegular")) : color(QStringLiteral("TextPlaceholder"));
            if (selected) fg = color(QStringLiteral("White"));
            else if (isToday) fg = color(QStringLiteral("Primary"));
            drawText(painter, cell, QString::number(date.day()), cellFont, fg, int(Qt::AlignCenter));
        }
    }
}

void ElCalendar::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && isEnabled()) {
        const GridGeometry g = geometry();
        const QPointF pos = event->position();
        if (g.prev.contains(pos)) {
            m_currentDate = m_currentDate.addMonths(-1);
            update();
            emit monthChanged(m_currentDate.year(), m_currentDate.month());
            event->accept();
            return;
        }
        if (g.next.contains(pos)) {
            m_currentDate = m_currentDate.addMonths(1);
            update();
            emit monthChanged(m_currentDate.year(), m_currentDate.month());
            event->accept();
            return;
        }
        if (pos.y() >= g.gridTop) {
            const int col = int((pos.x() - g.week.left()) / qMax(1.0, g.cellWidth));
            const int row = int((pos.y() - g.gridTop) / qMax(1.0, g.cellHeight));
            if (col >= 0 && col < 7 && row >= 0 && row < 6) {
                const QDate first = firstDayOfMonth(m_currentDate);
                const QDate date = first.addDays(-columnOf(first) + row * 7 + col);
                setSelectedDate(date);
                event->accept();
                return;
            }
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

} // namespace ElPlus
