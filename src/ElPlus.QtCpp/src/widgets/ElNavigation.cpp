#include "ElPlus/ElNavigation.h"
#include "ElPlus/ElIcons.h"
#include "ElPlus/ElOverlay.h"
#include "ElPlus/ElPainting.h"

#include <QCursor>
#include <QFontMetricsF>
#include <QKeyEvent>
#include <QMouseEvent>
#include <QPainter>
#include <QPainterPath>
#include <QResizeEvent>
#include <algorithm>
#include <functional>
#include <numeric>

namespace ElPlus {

namespace {

const ElColor kTransparent(0, 0, 0, 0);

double scalar(const ElWidget* w, const QString& key) {
    const ElTokenValue value = w->token(key);
    return value.kind == ElTokenKind::Number ? value.number
         : value.kind == ElTokenKind::Thickness ? value.thickness.left : 0.0;
}

double fontSizeOf(const ElWidget* w, const QString& prefix) {
    return scalar(w, prefix + w->sizeVariant());
}

} // namespace

// ═══════════════════════════════════════════════════════════════════════════
// ElTabs
// ═══════════════════════════════════════════════════════════════════════════
ElTabs::ElTabs(QWidget* parent) : ElWidget(parent) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Preferred);
    setMouseTracking(true);
    setFocusPolicy(Qt::TabFocus);
}

QString ElTabs::generatedName() {
    ++m_newCounter;
    return QStringLiteral("tab-%1").arg(m_newCounter);
}

double ElTabs::headerHeight() const {
    return scalar(this, QStringLiteral("ElTabsItemHeight") + sizeVariant());
}

double ElTabs::contentInset() const {
    return tokenThickness(QStringLiteral("ElTabsContentPadding")).top;
}

QSize ElTabs::sizeHint() const {
    return QSize(360, qRound(headerHeight() + 96));
}

ElTabPane* ElTabs::addTab(const QString& label, const QString& name, QWidget* content, bool disabled) {
    ElTabPane pane;
    pane.label = label;
    pane.name = name.isEmpty() ? generatedName() : name;
    pane.content = content;
    pane.disabled = disabled;
    if (content != nullptr) {
        content->setParent(this);
        content->hide();
    }
    m_panes.append(pane);
    if (m_activeIndex < 0) {
        for (int i = 0; i < m_panes.size(); ++i) {
            if (!m_panes.at(i).disabled) {
                m_activeIndex = i;
                break;
            }
        }
    }
    syncContent();
    updateGeometry();
    update();
    return &m_panes.last();
}

void ElTabs::addPane(const ElTabPane& pane) {
    ElTabPane copy = pane;
    if (copy.name.isEmpty()) copy.name = generatedName();
    if (copy.content != nullptr) {
        copy.content->setParent(this);
        copy.content->hide();
    }
    m_panes.append(copy);
    if (m_activeIndex < 0 && !copy.disabled) m_activeIndex = m_panes.size() - 1;
    syncContent();
    updateGeometry();
    update();
}

bool ElTabs::removeTab(int index) {
    if (index < 0 || index >= m_panes.size()) return false;
    const QString name = m_panes.at(index).name;
    if (m_panes.at(index).content != nullptr) m_panes.at(index).content->deleteLater();
    m_panes.removeAt(index);
    if (m_activeIndex >= m_panes.size()) m_activeIndex = m_panes.size() - 1;
    if (m_activeIndex < 0 && !m_panes.isEmpty()) m_activeIndex = 0;
    if (m_activeIndex >= 0) {
        int probe = m_activeIndex;
        if (m_panes.at(probe).disabled) {
            for (int i = 0; i < m_panes.size(); ++i) {
                if (!m_panes.at(i).disabled) { probe = i; break; }
            }
            m_activeIndex = probe;
        }
    }
    syncContent();
    emit tabRemoved(name);
    emit activeIndexChanged(m_activeIndex);
    emit activeNameChanged(activeName());
    updateGeometry();
    update();
    return true;
}

void ElTabs::setTabsType(const QString& type) { m_type = type; updateGeometry(); update(); }
void ElTabs::setStretch(bool stretch) { m_stretch = stretch; update(); }
void ElTabs::setClosable(bool closable) { m_closable = closable; updateGeometry(); update(); }
void ElTabs::setEditable(bool editable) { m_editable = editable; updateGeometry(); update(); }

QString ElTabs::activeName() const {
    return (m_activeIndex >= 0 && m_activeIndex < m_panes.size()) ? m_panes.at(m_activeIndex).name : QString();
}

void ElTabs::setActiveIndex(int index) {
    if (index < 0 || index >= m_panes.size()) return;
    if (m_panes.at(index).disabled) return;
    if (index == m_activeIndex) return;
    activate(index);
}

void ElTabs::setActiveName(const QString& name) {
    for (int i = 0; i < m_panes.size(); ++i) {
        if (m_panes.at(i).name == name) {
            setActiveIndex(i);
            return;
        }
    }
}

void ElTabs::activate(int index) {
    m_activeIndex = index;
    syncContent();
    emit activeIndexChanged(m_activeIndex);
    emit activeNameChanged(activeName());
    update();
}

QRectF ElTabs::contentRect() const {
    const double pad = contentInset();
    const double borderWidth = tokenThickness(QStringLiteral("ElTabsBorderWidth")).left;
    double top = headerHeight();
    if (m_type == QLatin1String("border-card")) top += borderWidth;
    return QRectF(borderWidth + pad, top + pad, qMax(0.0, width() - borderWidth * 2 - pad * 2),
                  qMax(0.0, height() - top - borderWidth - pad * 2));
}

void ElTabs::syncContent() {
    for (int i = 0; i < m_panes.size(); ++i) {
        const ElTabPane& pane = m_panes.at(i);
        if (pane.content == nullptr) continue;
        if (i == m_activeIndex) {
            pane.content->setGeometry(contentRect().toRect());
            pane.content->show();
        } else {
            pane.content->hide();
        }
    }
}

QList<double> ElTabs::tabWidths() const {
    const ElThickness pad = tokenThickness(QStringLiteral("ElTabsItemPadding") + sizeVariant());
    const QFont font = makePixelFont(fontSizeOf(this, QStringLiteral("ElTabsFontSize")));
    const QFontMetricsF fm(font);
    const double gap = tokenThickness(QStringLiteral("ElTabsGap")).left;
    const double closeSize = m_closable ? scalar(this, QStringLiteral("ElTagCloseIconSizeDefault")) + 6.0 : 0.0;
    QList<double> widths;
    double total = 0;
    const double available = qMax(0.0, double(width()));
    for (const ElTabPane& pane : m_panes) {
        double w = pad.left + pad.right + fm.horizontalAdvance(pane.label) + closeSize;
        widths.append(w);
        total += w;
    }
    const int gaps = qMax(0, m_panes.size() - 1);
    total += gaps * gap + (m_editable ? 24.0 : 0.0);
    if (m_stretch && !m_panes.isEmpty() && total < available) {
        const double extra = (available - total) / m_panes.size();
        for (double& w : widths) w += extra;
    }
    return widths;
}

QRectF ElTabs::closeRect(int index) const {
    const QList<double> widths = tabWidths();
    if (index < 0 || index >= widths.size()) return QRectF();
    const double gap = tokenThickness(QStringLiteral("ElTabsGap")).left;
    double x = 0;
    for (int i = 0; i < index; ++i) x += widths.at(i) + gap;
    const double size = scalar(this, QStringLiteral("ElTagCloseIconSizeDefault"));
    const QRectF tab(x, 0, widths.at(index), headerHeight());
    return QRectF(tab.right() - size - 6, (headerHeight() - size) / 2.0, size, size);
}

QRectF ElTabs::addButtonRect() const {
    if (!m_editable) return QRectF();
    const QList<double> widths = tabWidths();
    const double gap = tokenThickness(QStringLiteral("ElTabsGap")).left;
    double x = 0;
    for (double w : widths) x += w + gap;
    return QRectF(x, (headerHeight() - 20) / 2.0, 20, 20);
}

int ElTabs::tabAt(const QPointF& pos) const {
    if (pos.y() < 0 || pos.y() > headerHeight()) return -1;
    const QList<double> widths = tabWidths();
    const double gap = tokenThickness(QStringLiteral("ElTabsGap")).left;
    double x = 0;
    for (int i = 0; i < widths.size(); ++i) {
        if (pos.x() >= x && pos.x() < x + widths.at(i)) return i;
        x += widths.at(i) + gap;
    }
    return -1;
}

int ElTabs::closeAt(const QPointF& pos) const {
    if (!m_closable) return -1;
    const int tab = tabAt(pos);
    if (tab < 0) return -1;
    return closeRect(tab).adjusted(-4, -4, 4, 4).contains(pos) ? tab : -1;
}

void ElTabs::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const double headerH = headerHeight();
    const double borderW = tokenThickness(QStringLiteral("ElTabsBorderWidth")).left;
    const double radius = scalar(this, QStringLiteral("ElTabsRadius"));
    const double barWidth = scalar(this, QStringLiteral("ElTabsBarWidth"));
    const double gap = tokenThickness(QStringLiteral("ElTabsGap")).left;
    const ElThickness pad = tokenThickness(QStringLiteral("ElTabsItemPadding") + sizeVariant());
    const QFont font = makePixelFont(fontSizeOf(this, QStringLiteral("ElTabsFontSize")));
    const QFont activeFont = makePixelFont(fontSizeOf(this, QStringLiteral("ElTabsFontSize")),
                                           600);
    const ElColor lineColor = color(QStringLiteral("BorderLighter"));

    if (m_type == QLatin1String("border-card")) {
        paintBox(painter, rect, color(QStringLiteral("BgBase")), color(QStringLiteral("BorderLighter")),
                 borderW, radius);
        painter->fillRect(QRectF(borderW, borderW, rect.width() - borderW * 2, headerH),
                          color(QStringLiteral("FillLight")).toQColor());
        painter->fillRect(QRectF(borderW, borderW + headerH - 1, rect.width() - borderW * 2, 1),
                          lineColor.toQColor());
    } else {
        painter->fillRect(QRectF(0, headerH - 1, rect.width(), 1), lineColor.toQColor());
    }

    const QList<double> widths = tabWidths();
    double x = 0;
    for (int i = 0; i < m_panes.size() && i < widths.size(); ++i) {
        const ElTabPane& pane = m_panes.at(i);
        const double w = widths.at(i);
        const QRectF tab(x, 0, w, headerH);
        const bool active = i == m_activeIndex;
        const bool hover = i == m_hoverIndex && !pane.disabled;
        const ElColor textColor = pane.disabled ? color(QStringLiteral("TextDisabled"))
                                  : (active || hover) ? color(QStringLiteral("Primary"))
                                                      : color(QStringLiteral("TextRegular"));
        if (m_type == QLatin1String("card")) {
            paintBox(painter, tab.adjusted(0, 4, -gap * 0.0, active ? 0 : 1),
                     active ? color(QStringLiteral("BgBase")) : color(QStringLiteral("BgBase")),
                     active ? color(QStringLiteral("BorderLighter")) : kTransparent,
                     active ? borderW : 0.0, radius);
        }
        if (m_type == QLatin1String("border-card") && active) {
            painter->fillRect(tab.adjusted(0, 0, 0, 0), color(QStringLiteral("BgBase")).toQColor());
        }
        const double closeSize = m_closable ? scalar(this, QStringLiteral("ElTagCloseIconSizeDefault")) + 6.0 : 0.0;
        const QRectF textRect(tab.left() + pad.left, 0, qMax(0.0, w - pad.left - pad.right - closeSize), headerH);
        drawText(painter, textRect, pane.label, active ? activeFont : font, textColor,
                 int(Qt::AlignCenter), true);
        if (m_closable) {
            const QRectF cr = closeRect(i);
            ElIcons::paint(painter, cr, QStringLiteral("close"),
                           m_hoverClose == i ? color(QStringLiteral("Danger"))
                                             : color(QStringLiteral("TextSecondary")));
        }
        if (active && m_type != QLatin1String("card") && m_type != QLatin1String("border-card")) {
            painter->fillRect(QRectF(tab.left() + pad.left, headerH - barWidth,
                                     qMax(0.0, w - pad.left - pad.right), barWidth),
                              color(QStringLiteral("Primary")).toQColor());
        }
        x += w + gap;
    }
    if (m_editable) {
        const QRectF addRect = addButtonRect();
        if (addRect.isValid()) {
            ElIcons::paint(painter, addRect.adjusted(3, 3, -3, -3), QStringLiteral("plus"),
                           m_hoverIndex == -2 ? color(QStringLiteral("Primary"))
                                              : color(QStringLiteral("TextSecondary")));
        }
    }
    if (m_type == QLatin1String("card")) {
        // 底部贯穿分隔线
        const double total = [&]() {
            double sum = 0;
            for (int i = 0; i < widths.size(); ++i) sum += widths.at(i) + (i == widths.size() - 1 ? 0 : gap);
            return sum;
        }();
        painter->fillRect(QRectF(0, headerH - 1, qMin(rect.width(), total), 1), lineColor.toQColor());
    }
}

void ElTabs::mouseMoveEvent(QMouseEvent* event) {
    int hover = tabAt(event->position());
    if (m_editable && addButtonRect().adjusted(-2, -2, 2, 2).contains(event->position())) hover = -2;
    const int hoverClose = closeAt(event->position());
    if (hover != m_hoverIndex || hoverClose != m_hoverClose) {
        m_hoverIndex = hover;
        m_hoverClose = hoverClose;
        setCursor((hover >= 0 || hover == -2) ? Qt::PointingHandCursor : Qt::ArrowCursor);
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void ElTabs::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        if (m_editable && addButtonRect().adjusted(-2, -2, 2, 2).contains(event->position())) {
            addTab(QStringLiteral("New Tab"), generatedName());
            m_activeIndex = m_panes.size() - 1;
            syncContent();
            emit activeIndexChanged(m_activeIndex);
            emit activeNameChanged(activeName());
            updateGeometry();
            update();
            event->accept();
            return;
        }
        const int closeIndex = closeAt(event->position());
        if (closeIndex >= 0) {
            removeTab(closeIndex);
            event->accept();
            return;
        }
        const int tab = tabAt(event->position());
        if (tab >= 0) {
            if (!m_panes.at(tab).disabled) {
                if (tab != m_activeIndex) activate(tab);
                emit tabClicked(tab);
            }
            event->accept();
            return;
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

void ElTabs::keyPressEvent(QKeyEvent* event) {
    if (m_panes.isEmpty() || (event->key() != Qt::Key_Left && event->key() != Qt::Key_Right)) {
        ElWidget::keyPressEvent(event);
        return;
    }
    const int step = event->key() == Qt::Key_Right ? 1 : -1;
    int next = m_activeIndex;
    for (int i = 0; i < m_panes.size(); ++i) {
        next = (next + step + m_panes.size()) % m_panes.size();
        if (!m_panes.at(next).disabled) {
            if (next != m_activeIndex) activate(next);
            break;
        }
    }
    event->accept();
}

void ElTabs::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    syncContent();
}

// ═══════════════════════════════════════════════════════════════════════════
// ElBreadcrumb
// ═══════════════════════════════════════════════════════════════════════════
ElBreadcrumb::ElBreadcrumb(const QString& separator, QWidget* parent)
    : ElWidget(parent), m_separator(separator) {
    setSizePolicy(QSizePolicy::Preferred, QSizePolicy::Fixed);
    setMouseTracking(true);
}

ElBreadcrumbItem* ElBreadcrumb::addItem(const QString& text, const QString& to) {
    m_items.append(ElBreadcrumbItem(text, to));
    updateGeometry();
    update();
    return &m_items.last();
}

void ElBreadcrumb::add(const ElBreadcrumbItem& item) { addItem(item.text, item.to); }
void ElBreadcrumb::setSeparator(const QString& separator) { m_separator = separator; updateGeometry(); update(); }
void ElBreadcrumb::setSeparatorIcon(const QString& icon) { m_separatorIcon = icon; updateGeometry(); update(); }

QSize ElBreadcrumb::sizeHint() const {
    const QFont font = makePixelFont(scalar(this, QStringLiteral("ElBreadcrumbFontSize")));
    const ElThickness pad = tokenThickness(QStringLiteral("ElBreadcrumbItemPadding"));
    return QSize(280, qRound(QFontMetricsF(font).height() + pad.top + pad.bottom));
}

QList<double> ElBreadcrumb::itemWidths() const {
    const QFont font = makePixelFont(scalar(this, QStringLiteral("ElBreadcrumbFontSize")));
    const QFontMetricsF fm(font);
    const double sepMargin = tokenThickness(QStringLiteral("ElBreadcrumbSeparatorMargin")).left
                           + tokenThickness(QStringLiteral("ElBreadcrumbSeparatorMargin")).right;
    const double sepWidth = m_separatorIcon.isEmpty() ? fm.horizontalAdvance(m_separator) + sepMargin : 16.0 + sepMargin;
    QList<double> widths;
    for (int i = 0; i < m_items.size(); ++i) {
        double w = fm.horizontalAdvance(m_items.at(i).text);
        if (i < m_items.size() - 1) w += sepWidth;
        widths.append(w);
    }
    return widths;
}

QList<QRectF> ElBreadcrumb::layoutItems() const {
    const QList<double> widths = itemWidths();
    const QFont font = makePixelFont(scalar(this, QStringLiteral("ElBreadcrumbFontSize")));
    const ElThickness pad = tokenThickness(QStringLiteral("ElBreadcrumbItemPadding"));
    const double itemH = QFontMetricsF(font).height() + pad.top + pad.bottom;
    const double availW = width();
    const double totalW = std::accumulate(widths.begin(), widths.end(), 0.0);
    const double startX = m_align & Qt::AlignHCenter ? qMax(0.0, (availW - totalW) / 2.0)
                         : (m_align & Qt::AlignRight ? qMax(0.0, availW - totalW) : 0.0);
    const double y = qMax(0.0, (height() - itemH) / 2.0);
    QList<QRectF> rects;
    double x = startX;
    for (double w : widths) {
        rects.append(QRectF(x, y, w, itemH));
        x += w;
    }
    return rects;
}

void ElBreadcrumb::paintContent(QPainter* painter) {
    const QFont font = makePixelFont(scalar(this, QStringLiteral("ElBreadcrumbFontSize")));
    const QList<QRectF> rects = layoutItems();
    const QFontMetricsF fm(font);
    for (int i = 0; i < m_items.size() && i < rects.size(); ++i) {
        const ElBreadcrumbItem& item = m_items.at(i);
        const bool last = i == m_items.size() - 1;
        const bool clickable = !item.to.isEmpty();
        const ElColor textColor = clickable
            ? (i == m_hoverIndex ? color(QStringLiteral("Primary")) : color(QStringLiteral("TextRegular")))
            : color(QStringLiteral("TextPrimary"));
        QFont f = font;
        if (last || clickable) f.setWeight(QFont::Weight::DemiBold);
        const double sepExtent = m_separatorIcon.isEmpty()
            ? fm.horizontalAdvance(m_separator) + tokenThickness(QStringLiteral("ElBreadcrumbSeparatorMargin")).left
                                                                     + tokenThickness(QStringLiteral("ElBreadcrumbSeparatorMargin")).right
            : 16.0 + tokenThickness(QStringLiteral("ElBreadcrumbSeparatorMargin")).left
                                                                     + tokenThickness(QStringLiteral("ElBreadcrumbSeparatorMargin")).right;
        const double textW = rects.at(i).width() - (last ? 0.0 : sepExtent);
        drawText(painter, QRectF(rects.at(i).left(), rects.at(i).top(), qMax(0.0, textW), rects.at(i).height()),
                 item.text, f, textColor, int(Qt::AlignLeft | Qt::AlignVCenter), true);
        if (!last) {
            const double sx = rects.at(i).left() + textW + tokenThickness(QStringLiteral("ElBreadcrumbSeparatorMargin")).left;
            if (!m_separatorIcon.isEmpty()) {
                const double gap = tokenThickness(QStringLiteral("ElBreadcrumbIconGap")).right;
                const double iconSize = fm.height() * 0.9;
                ElIcons::paint(painter, QRectF(sx, rects.at(i).center().y() - iconSize / 2.0, iconSize, iconSize),
                               m_separatorIcon, color(QStringLiteral("TextPlaceholder")));
                Q_UNUSED(gap);
            } else {
                drawText(painter, QRectF(sx, rects.at(i).top(), fm.horizontalAdvance(m_separator), rects.at(i).height()),
                         m_separator, font, color(QStringLiteral("TextPlaceholder")),
                         int(Qt::AlignLeft | Qt::AlignVCenter), false);
            }
        }
    }
}

void ElBreadcrumb::mouseMoveEvent(QMouseEvent* event) {
    const QList<QRectF> rects = layoutItems();
    int hover = -1;
    for (int i = 0; i < rects.size(); ++i) {
        if (rects.at(i).contains(event->position()) && !m_items.at(i).to.isEmpty()) { hover = i; break; }
    }
    if (hover != m_hoverIndex) {
        m_hoverIndex = hover;
        setCursor(hover >= 0 ? Qt::PointingHandCursor : Qt::ArrowCursor);
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void ElBreadcrumb::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        const QList<QRectF> rects = layoutItems();
        for (int i = 0; i < rects.size(); ++i) {
            if (rects.at(i).contains(event->position()) && !m_items.at(i).to.isEmpty()) {
                emit itemClicked(m_items.at(i).to, i);
                event->accept();
                return;
            }
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElSteps
// ═══════════════════════════════════════════════════════════════════════════
ElSteps::ElSteps(QWidget* parent) : ElWidget(parent) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Preferred);
}

ElStep* ElSteps::addStep(const QString& title, const QString& description,
                         const QString& icon, const QString& status) {
    m_steps.append(ElStep(title, description, icon, status));
    updateGeometry();
    update();
    return &m_steps.last();
}

void ElSteps::add(const ElStep& step) { addStep(step.title, step.description, step.icon, step.status); }
void ElSteps::setActive(int active) {
    if (active == m_active) return;
    m_active = active;
    emit activeChanged(m_active);
    update();
}
void ElSteps::setDirection(ElDirection direction) { m_direction = direction; updateGeometry(); update(); }
void ElSteps::setProcessStatus(const QString& status) { m_processStatus = status; update(); }
void ElSteps::setFinishStatus(const QString& status) { m_finishStatus = status; update(); }
void ElSteps::setAlignCenter(bool alignCenter) { m_alignCenter = alignCenter; update(); }
void ElSteps::setSimple(bool simple) { m_simple = simple; updateGeometry(); update(); }

QString ElSteps::resolvedStatus(int index) const {
    if (index >= 0 && index < m_steps.size() && !m_steps.at(index).status.isEmpty()) {
        return m_steps.at(index).status;
    }
    if (index < m_active) return m_finishStatus;
    if (index == m_active) return m_processStatus;
    return QStringLiteral("wait");
}

void ElSteps::statusColors(const QString& status, ElColor* accent, ElColor* fill, ElColor* text) const {
    *text = color(QStringLiteral("TextPrimary"));
    if (status == QLatin1String("finish") || status == QLatin1String("success")) {
        *accent = status == QLatin1String("success") ? color(QStringLiteral("Success")) : color(QStringLiteral("Primary"));
        *fill = status == QLatin1String("success") ? *accent : color(QStringLiteral("BgBase"));
        *text = *accent;
    } else if (status == QLatin1String("process")) {
        *accent = color(QStringLiteral("Primary"));
        *fill = *accent;
        *text = *accent;
    } else if (status == QLatin1String("error")) {
        *accent = color(QStringLiteral("Danger"));
        *fill = *accent;
        *text = *accent;
    } else {
        *accent = color(QStringLiteral("Border"));
        *fill = color(QStringLiteral("BgBase"));
        *text = color(QStringLiteral("TextPlaceholder"));
    }
}

QSize ElSteps::sizeHint() const {
    const double circle = scalar(this, QStringLiteral("ElStepsIconSize"));
    const double gap = scalar(this, QStringLiteral("ElStepsVerticalGap"));
    if (m_direction == ElDirection::Vertical) {
        return QSize(280, qRound(qMax(1, m_steps.size()) * (circle + gap)));
    }
    return QSize(qMax(240, m_steps.size() * 160), qRound(circle + 36));
}

void ElSteps::paintContent(QPainter* painter) {
    if (m_steps.isEmpty()) return;
    const double circle = scalar(this, QStringLiteral("ElStepsIconSize"));
    const double iconFontSize = scalar(this, QStringLiteral("ElStepsIconFontSize"));
    const double titleSize = scalar(this, QStringLiteral("ElStepsTitleFontSize"));
    const double descSize = scalar(this, QStringLiteral("ElStepsDescFontSize"));
    const double titleGap = scalar(this, QStringLiteral("ElStepsTitleGap"));
    const double descGap = scalar(this, QStringLiteral("ElStepsDescGap"));
    const double layoutGap = scalar(this, QStringLiteral("ElStepsGap"));
    const double lineWidth = scalar(this, QStringLiteral("ElStepsLineWidth"));
    const double circleGap = scalar(this, QStringLiteral("ElStepsCircleGap"));
    const double borderW = tokenThickness(QStringLiteral("ElInputBorderWidth")).left > 0
                         ? tokenThickness(QStringLiteral("ElInputBorderWidth")).left : 1.0;

    if (m_simple) {
        const QFont font = makePixelFont(titleSize);
        const QFont bold = makePixelFont(titleSize, 600);
        double x = 0;
        const double h = height();
        for (int i = 0; i < m_steps.size(); ++i) {
            const QString status = resolvedStatus(i);
            const bool active = status == QLatin1String("process");
            const bool done = status == QLatin1String("finish") || status == QLatin1String("success");
            const ElColor textCol = active ? color(QStringLiteral("Primary"))
                                    : done ? color(QStringLiteral("TextRegular"))
                                           : color(QStringLiteral("TextPlaceholder"));
            const double w = QFontMetricsF(active ? bold : font).horizontalAdvance(m_steps.at(i).title) + 16;
            drawText(painter, QRectF(x, 0, qMax(0.0, w - 16), h), m_steps.at(i).title, active ? bold : font,
                     textCol, int(Qt::AlignCenter), true);
            x += w;
            if (i < m_steps.size() - 1) {
                ElIcons::paint(painter, QRectF(x, h / 2.0 - 6, 12, 12), QStringLiteral("arrow-right"),
                               color(QStringLiteral("TextPlaceholder")));
                x += 20;
            }
        }
        return;
    }

    if (m_direction == ElDirection::Vertical) {
        const QFont titleFont = makePixelFont(titleSize);
        const QFont descFont = makePixelFont(descSize);
        double y = 0;
        for (int i = 0; i < m_steps.size(); ++i) {
            const ElStep& step = m_steps.at(i);
            const QString status = resolvedStatus(i);
            ElColor accent, fill, textColor;
            statusColors(status, &accent, &fill, &textColor);
            const QRectF circleRect(circleGap, y + 4, circle, circle);
            if (i < m_steps.size() - 1) {
                const double lineX = circleGap + circle / 2.0 - lineWidth / 2.0;
                painter->fillRect(QRectF(lineX, circleRect.bottom() + layoutGap, lineWidth,
                                         circle + layoutGap - layoutGap),
                                  color(QStringLiteral("BorderLighter")).toQColor());
            }
            const bool filled = status == QLatin1String("process") || status == QLatin1String("error")
                             || status == QLatin1String("success");
            paintBox(painter, circleRect, filled ? accent : fill, accent, borderW, circle / 2.0);
            if (status == QLatin1String("finish") || status == QLatin1String("success")) {
                ElIcons::paint(painter, circleRect.adjusted(6, 6, -6, -6), QStringLiteral("check"), accent);
            } else if (status == QLatin1String("error")) {
                ElIcons::paint(painter, circleRect.adjusted(6, 6, -6, -6), QStringLiteral("close"),
                               color(QStringLiteral("White")));
            } else {
                drawText(painter, circleRect, QString::number(i + 1), makePixelFont(iconFontSize),
                         filled ? color(QStringLiteral("White")) : textColor, int(Qt::AlignCenter));
            }
            const double textX = circleRect.right() + layoutGap + 4;
            const double availW = qMax(0.0, width() - textX);
            const QFontMetricsF tf(titleFont);
            const double titleY = y + 2;
            drawText(painter, QRectF(textX, titleY, availW, tf.height()), step.title,
                     status == QLatin1String("process")
                         ? makePixelFont(titleSize, 600)
                         : titleFont,
                     status == QLatin1String("wait") ? color(QStringLiteral("TextSecondary")) : textColor,
                     int(Qt::AlignLeft | Qt::AlignVCenter), true);
            if (!step.description.isEmpty()) {
                drawText(painter, QRectF(textX, titleY + tf.height() + titleGap, availW,
                                         QFontMetricsF(descFont).height()),
                         step.description, descFont, color(QStringLiteral("TextPlaceholder")),
                         int(Qt::AlignLeft | Qt::AlignVCenter), true);
            }
            y += circle + scalar(this, QStringLiteral("ElStepsVerticalGap"));
        }
        return;
    }

    const int n = m_steps.size();
    const double slotW = width() / double(qMax(1, n));
    const double centerY = circle / 2.0 + 4;
    QList<double> circleX;
    for (int i = 0; i < n; ++i) {
        circleX.append(i * slotW + (m_alignCenter ? (slotW - circle) / 2.0 : 0.0));
    }
    const QFont titleFont = makePixelFont(titleSize);
    const QFont titleBold = makePixelFont(titleSize, 600);
    const QFont descFont = makePixelFont(descSize);
    for (int i = 0; i < n; ++i) {
        const ElStep& step = m_steps.at(i);
        const QString status = resolvedStatus(i);
        ElColor accent, fill, textColor;
        statusColors(status, &accent, &fill, &textColor);
        if (i < n - 1) {
            const double lineStart = circleX.at(i) + circle + circleGap;
            const double lineEnd = circleX.at(i + 1) - circleGap;
            painter->fillRect(QRectF(lineStart, centerY - lineWidth / 2.0, qMax(0.0, lineEnd - lineStart), lineWidth),
                              color(QStringLiteral("BorderLighter")).toQColor());
        }
        const QRectF circleRect(circleX.at(i), 4, circle, circle);
        const bool filled = status == QLatin1String("process") || status == QLatin1String("error")
                         || status == QLatin1String("success");
        paintBox(painter, circleRect, filled ? accent : fill, accent, borderW, circle / 2.0);
        if (status == QLatin1String("finish") || status == QLatin1String("success")) {
            ElIcons::paint(painter, circleRect.adjusted(6, 6, -6, -6), QStringLiteral("check"), accent);
        } else if (status == QLatin1String("error")) {
            ElIcons::paint(painter, circleRect.adjusted(6, 6, -6, -6), QStringLiteral("close"),
                           color(QStringLiteral("White")));
        } else {
            drawText(painter, circleRect, QString::number(i + 1), makePixelFont(iconFontSize),
                     filled ? color(QStringLiteral("White")) : textColor, int(Qt::AlignCenter));
        }
        if (m_alignCenter) {
            const double textTop = circleRect.bottom() + titleGap;
            drawText(painter, QRectF(i * slotW, textTop, slotW, QFontMetricsF(titleFont).height()),
                     step.title, status == QLatin1String("process") ? titleBold : titleFont,
                     status == QLatin1String("wait") ? color(QStringLiteral("TextSecondary")) : textColor,
                     int(Qt::AlignHCenter), true);
            if (!step.description.isEmpty()) {
                drawText(painter, QRectF(i * slotW, textTop + QFontMetricsF(titleFont).height() + descGap,
                                         slotW, QFontMetricsF(descFont).height()),
                         step.description, descFont, color(QStringLiteral("TextPlaceholder")),
                         int(Qt::AlignHCenter), true);
            }
        } else {
            const double textX = circleRect.right() + circleGap + 4;
            const double availW = qMax(0.0, slotW - circle - circleGap - 8);
            drawText(painter, QRectF(textX, circleRect.top(), availW, QFontMetricsF(titleFont).height()),
                     step.title, status == QLatin1String("process") ? titleBold : titleFont,
                     status == QLatin1String("wait") ? color(QStringLiteral("TextSecondary")) : textColor,
                     int(Qt::AlignLeft | Qt::AlignVCenter), true);
            if (!step.description.isEmpty()) {
                drawText(painter, QRectF(textX, circleRect.top() + QFontMetricsF(titleFont).height() + descGap,
                                         availW, QFontMetricsF(descFont).height()),
                         step.description, descFont, color(QStringLiteral("TextPlaceholder")),
                         int(Qt::AlignLeft | Qt::AlignVCenter), true);
            }
        }
    }
}

void ElSteps::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && !m_steps.isEmpty() && m_simple) {
        // 简单模式点击不改变步骤；保留默认处理
    }
    ElWidget::mouseReleaseEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElMenu
// ═══════════════════════════════════════════════════════════════════════════
bool ElMenuItem::isSubMenu() const {
    return dynamic_cast<const ElSubMenu*>(this) != nullptr;
}

ElSubMenu::~ElSubMenu() {
    qDeleteAll(m_children);
    m_children.clear();
}

ElMenuItem* ElSubMenu::addItem(const QString& index, const QString& title, const QString& icon, bool disabled) {
    auto* item = new ElMenuItem(index, title, icon, disabled);
    m_children.append(item);
    return item;
}

ElSubMenu* ElSubMenu::addSubmenu(const QString& index, const QString& title, const QString& icon, bool disabled) {
    auto* item = new ElSubMenu(index, title, icon, disabled);
    m_children.append(item);
    return item;
}

namespace {

class MenuPopup : public ElOverlay {
public:
    explicit MenuPopup(QWidget* parent = nullptr) : ElOverlay(parent) {
        setAttribute(Qt::WA_DeleteOnClose, true);
        setPlacement(ElOverlayPlacement::BottomStart);
        setOffset(4);
    }
    struct Entry { ElMenuItem* item = nullptr; int depth = 0; };
    void setEntries(const QList<Entry>& entries) { m_entries = entries; updateGeometry(); update(); }
    std::function<void(ElMenuItem*)> onSelect;
    void setMinimumWidth(double w) { m_minWidth = w; }
    void setItemHeight(double h) { m_itemHeight = h; }
    void setRowPadding(double pad) { m_rowPad = pad; }

protected:
    QSize bodySizeHint() const override {
        double w = m_minWidth;
        const QFont font = makePixelFont(scalar(this, QStringLiteral("ElMenuFontSizeDefault")));
        const QFontMetricsF fm(font);
        for (const Entry& e : m_entries) {
            w = qMax(w, fm.horizontalAdvance(e.item->title) + 48 + e.depth * 16);
        }
        return QSize(qRound(w), qRound(m_entries.size() * m_itemHeight + 8));
    }
    void paintBody(QPainter* painter, const QRectF& content) override {
        const QFont font = makePixelFont(scalar(this, QStringLiteral("ElMenuFontSizeDefault")));
        double y = content.top() + 4;
        for (int i = 0; i < m_entries.size(); ++i) {
            const Entry& e = m_entries.at(i);
            const QRectF row(content.left() + 4, y, content.width() - 8, m_itemHeight);
            const bool hover = row.contains(mapFromGlobal(QCursor::pos()));
            if (hover && !e.item->disabled) {
                paintBox(painter, row, color(QStringLiteral("FillLight")), kTransparent, 0,
                         tokenNumber(QStringLiteral("ElMenuItemRadius")));
            }
            drawText(painter, QRectF(row.left() + 12 + e.depth * 16, row.top(),
                                     qMax(0.0, row.width() - 24 - e.depth * 16), row.height()),
                     e.item->title, font,
                     e.item->disabled ? color(QStringLiteral("TextDisabled"))
                                      : (hover ? color(QStringLiteral("Primary")) : color(QStringLiteral("TextRegular"))),
                     int(Qt::AlignLeft | Qt::AlignVCenter), true);
            y += m_itemHeight;
        }
    }
    void mouseMoveEvent(QMouseEvent* event) override { Q_UNUSED(event); update(); }
    void mouseReleaseEvent(QMouseEvent* event) override {
        if (event->button() != Qt::LeftButton) { ElOverlay::mouseReleaseEvent(event); return; }
        const double top = 4;
        const double left = 4;
        const double pad = paddingTokenValue();
        const int index = int((event->position().y() - pad - top) / qMax(1.0, m_itemHeight));
        Q_UNUSED(left);
        if (index >= 0 && index < m_entries.size() && !m_entries.at(index).item->disabled) {
            ElMenuItem* item = m_entries.at(index).item;
            closeOverlay();
            if (onSelect) onSelect(item);
            event->accept();
            return;
        }
        event->accept();
    }
    double paddingTokenValue() const {
        const ElTokenValue v = token(paddingToken());
        return v.kind == ElTokenKind::Thickness ? v.thickness.top : (v.kind == ElTokenKind::Number ? v.number : 0.0);
    }
    ElColor surfaceBackground() const override { return color(QStringLiteral("BgBase")); }
    ElColor surfaceBorder() const override { return color(QStringLiteral("BorderLighter")); }
    ElColor contentForeground() const override { return color(QStringLiteral("TextRegular")); }
    QString paddingToken() const override { return QStringLiteral("ElMenuPopupPadding"); }
    QString radiusToken() const override { return QStringLiteral("ElMenuPopupRadius"); }

private:
    QList<Entry> m_entries;
    double m_minWidth = 180;
    double m_itemHeight = 36;
    double m_rowPad = 12;
};

} // namespace

ElMenu::ElMenu(QWidget* parent) : ElWidget(parent) {
    setSizePolicy(QSizePolicy::Preferred, QSizePolicy::Preferred);
    setMouseTracking(true);
}

ElMenu::~ElMenu() {
    qDeleteAll(m_roots);
    m_roots.clear();
    if (m_popup != nullptr) {
        if (auto* overlay = qobject_cast<ElOverlay*>(m_popup.data())) overlay->closeOverlay();
        m_popup = nullptr;
    }
}

ElMenuItem* ElMenu::addItem(const QString& index, const QString& title, const QString& icon, bool disabled) {
    auto* item = new ElMenuItem(index, title, icon, disabled);
    m_roots.append(item);
    updateGeometry();
    update();
    return item;
}

ElSubMenu* ElMenu::addSubmenu(const QString& index, const QString& title, const QString& icon, bool disabled) {
    auto* item = new ElSubMenu(index, title, icon, disabled);
    m_roots.append(item);
    updateGeometry();
    update();
    return item;
}

void ElMenu::setMode(const QString& mode) { m_mode = mode; updateGeometry(); update(); }
void ElMenu::setCollapse(bool collapse) { m_collapse = collapse; updateGeometry(); update(); }

void ElMenu::setActiveIndex(const QString& index) {
    if (m_activeIndex == index) return;
    m_activeIndex = index;
    update();
}

bool ElMenu::isHorizontalPopupMode() const {
    return m_mode == QLatin1String("horizontal") || m_collapse;
}

double ElMenu::rowHeight() const {
    return scalar(this, QStringLiteral("ElMenuItemHeight") + sizeVariant());
}

double ElMenu::indentWidth() const {
    return scalar(this, QStringLiteral("ElMenuIndent"));
}

QList<ElMenu::RowInfo> ElMenu::layoutRows() const {
    QList<RowInfo> rows;
    const double rowH = rowHeight();
    const double hPad = tokenThickness(QStringLiteral("ElMenuItemPadding") + sizeVariant()).left;
    const QFont font = makePixelFont(fontSizeOf(this, QStringLiteral("ElMenuFontSize")));
    const QFontMetricsF fm(font);
    const double iconSize = scalar(this, QStringLiteral("ElMenuItemIconSize"));
    const double iconGap = tokenThickness(QStringLiteral("ElMenuItemIconGap")).left;
    const double arrowSize = scalar(this, QStringLiteral("ElMenuItemArrowSize"));
    const double subMargin = tokenThickness(QStringLiteral("ElMenuSubMenuMargin")).left;

    if (m_mode == QLatin1String("horizontal")) {
        double x = 0;
        for (ElMenuItem* item : m_roots) {
            double w = hPad * 2 + fm.horizontalAdvance(item->title);
            if (!item->icon.isEmpty()) w += iconSize + iconGap;
            if (item->isSubMenu()) w += arrowSize + 4;
            w = qBound(48.0, w, 220.0);
            RowInfo info;
            info.item = item;
            info.depth = 0;
            info.rect = QRectF(x, 0, w, rowH);
            rows.append(info);
            x += w;
        }
        return rows;
    }

    std::function<void(ElMenuItem*, int, double&)> walk = [&](ElMenuItem* item, int depth, double& y) {
        RowInfo info;
        info.item = item;
        info.depth = depth;
        info.rect = QRectF(0, y, width(), rowH);
        info.expanded = item->isSubMenu() && m_openedMenus.contains(item->index);
        rows.append(info);
        y += rowH;
        if (auto* sub = dynamic_cast<ElSubMenu*>(item)) {
            if (m_openedMenus.contains(sub->index)) {
                for (ElMenuItem* child : sub->children()) walk(child, depth + 1, y);
            }
        }
    };
    double y = 0;
    for (ElMenuItem* item : m_roots) walk(item, 0, y);
    Q_UNUSED(subMargin);
    return rows;
}

QSize ElMenu::sizeHint() const {
    const double rowH = rowHeight();
    if (m_mode == QLatin1String("horizontal")) {
        QList<RowInfo> rows = layoutRows();
        double w = 0;
        for (const RowInfo& row : rows) w += row.rect.width();
        return QSize(qRound(w), qRound(rowH));
    }
    if (m_collapse) {
        int count = 0;
        std::function<void(const QList<ElMenuItem*>&)> countAll = [&](const QList<ElMenuItem*>& items) {
            for (ElMenuItem* item : items) {
                ++count;
                if (auto* sub = dynamic_cast<ElSubMenu*>(item)) countAll(sub->children());
            }
        };
        countAll(m_roots);
        return QSize(qRound(scalar(this, QStringLiteral("ElMenuCollapsedWidth"))), qRound(count * rowH));
    }
    return QSize(qRound(scalar(this, QStringLiteral("ElMenuWidth"))),
                 qRound(qMax(1, layoutRows().size()) * rowH));
}

void ElMenu::selectItem(ElMenuItem* item) {
    if (item == nullptr || item->disabled) return;
    if (item->isSubMenu()) return;
    m_activeIndex = item->index;
    update();
    emit select(item->index);
}

void ElMenu::toggleSubmenu(ElSubMenu* submenu, const QRectF& rowRect) {
    if (isHorizontalPopupMode()) {
        if (m_popup != nullptr) {
            if (auto* overlay = qobject_cast<ElOverlay*>(m_popup.data())) overlay->closeOverlay();
            m_popup = nullptr;
        }
        auto* popup = new MenuPopup(this);
        QList<MenuPopup::Entry> entries;
        std::function<void(const QList<ElMenuItem*>&, int)> collect = [&](const QList<ElMenuItem*>& items, int depth) {
            for (ElMenuItem* item : items) {
                entries.append({item, depth});
                if (auto* sub = dynamic_cast<ElSubMenu*>(item)) {
                    if (sub->index == m_openPopupIndex) collect(sub->children(), depth + 1);
                }
            }
        };
        collect(submenu->children(), 0);
        popup->setEntries(entries);
        popup->setMinimumWidth(scalar(this, QStringLiteral("ElMenuPopupMinWidth")));
        popup->setItemHeight(rowHeight());
        QPointer<ElMenu> self(this);
        popup->onSelect = [self](ElMenuItem* item) {
            if (self) {
                self->selectItem(item);
            }
        };
        popup->setPlacement(m_mode == QLatin1String("horizontal") ? ElOverlayPlacement::BottomStart
                                                                  : ElOverlayPlacement::RightStart);
        popup->setOffset(4);
        m_openPopupIndex = submenu->index;
        m_popup = popup;
        const QPoint globalTopLeft = mapToGlobal(rowRect.topLeft().toPoint());
        popup->showAt(QRect(globalTopLeft, rowRect.size().toSize()));
        emit open(submenu->index);
        return;
    }
    if (m_openedMenus.contains(submenu->index)) {
        m_openedMenus.remove(submenu->index);
        emit close(submenu->index);
    } else {
        m_openedMenus.insert(submenu->index);
        emit open(submenu->index);
    }
    updateGeometry();
    update();
}

void ElMenu::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const double radius = tokenNumber(QStringLiteral("ElCornerRadiusBase"));
    if (m_mode == QLatin1String("horizontal")) {
        painter->fillRect(rect, color(QStringLiteral("BgBase")).toQColor());
        painter->fillRect(QRectF(0, height() - 1, width(), 1), color(QStringLiteral("BorderLighter")).toQColor());
    } else {
        paintBox(painter, rect, color(QStringLiteral("BgBase")), color(QStringLiteral("BorderLighter")),
                 tokenThickness(QStringLiteral("ElInputBorderWidth")).left, radius);
    }
    const QList<RowInfo> rows = layoutRows();
    const QFont font = makePixelFont(fontSizeOf(this, QStringLiteral("ElMenuFontSize")));
    const double iconSize = scalar(this, QStringLiteral("ElMenuItemIconSize"));
    const double iconGap = tokenThickness(QStringLiteral("ElMenuItemIconGap")).left;
    const double arrowSize = scalar(this, QStringLiteral("ElMenuItemArrowSize"));
    const double arrowGap = tokenThickness(QStringLiteral("ElMenuItemArrowGap")).left;
    const double indent = indentWidth();
    const ElThickness hPad = tokenThickness(QStringLiteral("ElMenuItemPadding") + sizeVariant());
    for (int i = 0; i < rows.size(); ++i) {
        const RowInfo& row = rows.at(i);
        const ElMenuItem* item = row.item;
        const bool active = m_activeIndex == item->index;
        const bool hover = i == m_hoverRow && !item->disabled;
        const bool expanded = row.expanded || (item == nullptr ? false : (item->isSubMenu() && m_openPopupIndex == item->index));
        if (m_mode == QLatin1String("horizontal")) {
            if (active || hover) {
                painter->fillRect(QRectF(row.rect.left(), 0, row.rect.width() - 1, height() - 2),
                                  color(active ? QStringLiteral("PrimaryLight9") : QStringLiteral("FillLight")).toQColor());
            }
            if (active) {
                painter->fillRect(QRectF(row.rect.left() + hPad.left, height() - 2, row.rect.width() - hPad.left - hPad.right, 2),
                                  color(QStringLiteral("Primary")).toQColor());
            }
        } else {
            const QRectF itemRect = row.rect.adjusted(6, 2, -6, -2);
            if (active) {
                paintBox(painter, itemRect, color(QStringLiteral("PrimaryLight9")), kTransparent, 0,
                         tokenNumber(QStringLiteral("ElMenuItemRadius")));
            } else if (hover) {
                paintBox(painter, itemRect, color(QStringLiteral("FillLight")), kTransparent, 0,
                         tokenNumber(QStringLiteral("ElMenuItemRadius")));
            }
        }
        const ElColor textColor = item->disabled ? color(QStringLiteral("TextDisabled"))
                                : (active || hover) ? color(QStringLiteral("Primary"))
                                                    : color(QStringLiteral("TextRegular"));
        const double rowH = row.rect.height();
        const double y = row.rect.top();
        double x = row.rect.left() + hPad.left + row.depth * indent + (m_collapse ? 0 : 0);
        if (m_collapse) {
            const QRectF iconRect(row.rect.center().x() - iconSize / 2.0, y + (rowH - iconSize) / 2.0, iconSize, iconSize);
            if (!item->icon.isEmpty()) {
                ElIcons::paint(painter, iconRect, item->icon, textColor);
            } else {
                drawText(painter, row.rect, item->title.left(1), font, textColor, int(Qt::AlignCenter));
            }
        } else {
            if (!item->icon.isEmpty()) {
                ElIcons::paint(painter, QRectF(x, y + (rowH - iconSize) / 2.0, iconSize, iconSize),
                               item->icon, textColor);
                x += iconSize + iconGap;
            }
            double reserve = 0;
            if (item->isSubMenu()) reserve = arrowSize + arrowGap + 4;
            drawText(painter, QRectF(x, y, qMax(0.0, row.rect.right() - hPad.right - reserve - x), rowH),
                     item->title, font, textColor, int(Qt::AlignLeft | Qt::AlignVCenter), true);
            if (item->isSubMenu()) {
                const QRectF arrowRect(row.rect.right() - hPad.right - arrowSize,
                                       y + (rowH - arrowSize) / 2.0, arrowSize, arrowSize);
                const QString icon = expanded ? QStringLiteral("arrow-down")
                                    : (m_mode == QLatin1String("horizontal") ? QStringLiteral("arrow-down")
                                                                             : QStringLiteral("arrow-right"));
                ElIcons::paint(painter, arrowRect, icon, textColor);
            }
        }
    }
}

void ElMenu::mouseMoveEvent(QMouseEvent* event) {
    const QList<RowInfo> rows = layoutRows();
    int hover = -1;
    for (int i = 0; i < rows.size(); ++i) {
        if (rows.at(i).rect.contains(event->position())) { hover = i; break; }
    }
    if (hover != m_hoverRow) {
        m_hoverRow = hover;
        setCursor(hover >= 0 ? Qt::PointingHandCursor : Qt::ArrowCursor);
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void ElMenu::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        const QList<RowInfo> rows = layoutRows();
        for (const RowInfo& row : rows) {
            if (row.rect.contains(event->position())) {
                if (row.item->disabled) { event->accept(); return; }
                if (auto* sub = dynamic_cast<ElSubMenu*>(row.item)) {
                    toggleSubmenu(sub, row.rect);
                } else {
                    selectItem(row.item);
                }
                event->accept();
                return;
            }
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

void ElMenu::leaveEvent(QEvent* event) {
    if (m_hoverRow >= 0) { m_hoverRow = -1; update(); }
    ElWidget::leaveEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElCollapse
// ═══════════════════════════════════════════════════════════════════════════
ElCollapse::ElCollapse(QWidget* parent) : ElWidget(parent) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Preferred);
    setMouseTracking(true);
}

QString ElCollapse::generatedName() {
    ++m_counter;
    return QStringLiteral("collapse-%1").arg(m_counter);
}

double ElCollapse::headerHeight() const {
    return scalar(this, QStringLiteral("ElCollapseHeaderHeight"));
}

ElCollapseItem* ElCollapse::addItem(const QString& title, const QString& name,
                                    const QString& contentText, QWidget* contentWidget) {
    ElCollapseItem item(title, name.isEmpty() ? generatedName() : name, contentText, contentWidget);
    if (contentWidget != nullptr) {
        contentWidget->setParent(this);
        contentWidget->hide();
    }
    m_items.append(item);
    relayout(false);
    updateGeometry();
    update();
    return &m_items.last();
}

bool ElCollapse::removeItem(const QString& name) {
    for (int i = 0; i < m_items.size(); ++i) {
        if (m_items.at(i).name == name) {
            if (m_items.at(i).contentWidget != nullptr) m_items.at(i).contentWidget->deleteLater();
            m_items.removeAt(i);
            relayout(false);
            updateGeometry();
            update();
            return true;
        }
    }
    return false;
}

void ElCollapse::setAccordion(bool accordion) { m_accordion = accordion; }
QStringList ElCollapse::activeNames() const {
    QStringList names;
    for (const ElCollapseItem& item : m_items) {
        if (item.expanded) names.append(item.name);
    }
    return names;
}

void ElCollapse::setActiveNames(const QStringList& names) {
    QString accordionActive;
    if (m_accordion) {
        for (const ElCollapseItem& item : m_items) {
            if (names.contains(item.name)) {
                accordionActive = item.name;
                break;
            }
        }
    }
    bool changed = false;
    for (ElCollapseItem& item : m_items) {
        const bool next = m_accordion ? (item.name == accordionActive) : names.contains(item.name);
        if (item.expanded != next) { item.expanded = next; changed = true; }
    }
    if (changed) {
        relayout(true);
        updateGeometry();
        update();
    }
}

double ElCollapse::contentHeight(const ElCollapseItem& item, double width) const {
    const ElThickness pad = tokenThickness(QStringLiteral("ElCollapseContentPadding"));
    if (item.contentWidget != nullptr) {
        return item.contentWidget->sizeHint().height() + pad.top + pad.bottom;
    }
    if (item.contentText.isEmpty()) return pad.top + pad.bottom;
    const QFont font = makePixelFont(scalar(this, QStringLiteral("ElCollapseFontSize")));
    const QFontMetricsF fm(font);
    const QRectF bounds = fm.boundingRect(QRectF(0, 0, qMax(1.0, width - pad.left - pad.right), 10000),
                                          Qt::TextWordWrap, item.contentText);
    return bounds.height() + pad.top + pad.bottom;
}

QList<ElCollapse::ItemLayout> ElCollapse::itemLayouts() const {
    QList<ItemLayout> layouts;
    const ElThickness border = tokenThickness(QStringLiteral("ElCollapseBorderWidth"));
    const ElThickness itemBorder = tokenThickness(QStringLiteral("ElCollapseItemBorderWidth"));
    const double rowH = headerHeight();
    const double innerW = qMax(0.0, double(width()) - border.left - border.right);
    double y = border.top;
    for (const ElCollapseItem& item : m_items) {
        ItemLayout layout;
        layout.header = QRectF(border.left, y, innerW, rowH);
        y += rowH;
        if (item.expanded) {
            const double ch = contentHeight(item, innerW);
            layout.content = QRectF(border.left, y, innerW, ch);
            y += ch;
        }
        layouts.append(layout);
        y += itemBorder.bottom;
    }
    return layouts;
}

void ElCollapse::relayout(bool emitChange) {
    const QList<ItemLayout> layouts = itemLayouts();
    for (int i = 0; i < m_items.size() && i < layouts.size(); ++i) {
        ElCollapseItem& item = m_items[i];
        if (item.contentWidget == nullptr) continue;
        if (item.expanded) {
            const ElThickness pad = tokenThickness(QStringLiteral("ElCollapseContentPadding"));
            const QRectF r = layouts.at(i).content.adjusted(pad.left, pad.top, -pad.right, -pad.bottom);
            item.contentWidget->setGeometry(r.toRect());
            item.contentWidget->show();
        } else {
            item.contentWidget->hide();
        }
    }
    if (emitChange) emit change(activeNames());
}

QSize ElCollapse::sizeHint() const {
    const ElThickness border = tokenThickness(QStringLiteral("ElCollapseBorderWidth"));
    const ElThickness itemBorder = tokenThickness(QStringLiteral("ElCollapseItemBorderWidth"));
    double h = border.top + border.bottom;
    const double w = width() > 0 ? width() : 400.0;
    for (const ElCollapseItem& item : m_items) {
        h += headerHeight() + itemBorder.bottom;
        if (item.expanded) h += contentHeight(item, qMax(1.0, w - border.left - border.right));
    }
    return QSize(400, qRound(h));
}

int ElCollapse::headerAt(const QPointF& pos) const {
    const QList<ItemLayout> layouts = itemLayouts();
    for (int i = 0; i < layouts.size(); ++i) {
        if (layouts.at(i).header.contains(pos)) return i;
    }
    return -1;
}

void ElCollapse::toggle(int index) {
    if (index < 0 || index >= m_items.size()) return;
    if (m_accordion) {
        const bool next = !m_items.at(index).expanded;
        for (int i = 0; i < m_items.size(); ++i) m_items[i].expanded = (i == index) ? next : false;
    } else {
        m_items[index].expanded = !m_items.at(index).expanded;
    }
    relayout(true);
    updateGeometry();
    update();
}

void ElCollapse::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const ElThickness border = tokenThickness(QStringLiteral("ElCollapseBorderWidth"));
    const ElThickness itemBorder = tokenThickness(QStringLiteral("ElCollapseItemBorderWidth"));
    const double radius = scalar(this, QStringLiteral("ElCollapseRadius"));
    paintBox(painter, rect, color(QStringLiteral("BgBase")), color(QStringLiteral("BorderLighter")),
             border.left, radius);
    const QList<ItemLayout> layouts = itemLayouts();
    const QFont font = makePixelFont(scalar(this, QStringLiteral("ElCollapseFontSize")),
                                     qRound(scalar(this, QStringLiteral("ElCollapseHeaderFontWeight"))));
    const double iconSize = scalar(this, QStringLiteral("ElCollapseIconSize"));
    const ElThickness hPad = tokenThickness(QStringLiteral("ElCollapseHeaderPadding"));
    const ElThickness cPad = tokenThickness(QStringLiteral("ElCollapseContentPadding"));
    painter->save();
    painter->setClipPath(roundedPath(rect.adjusted(border.left, border.top, -border.right, -border.bottom),
                                     qMax(0.0, radius - border.left)));
    for (int i = 0; i < m_items.size() && i < layouts.size(); ++i) {
        const ElCollapseItem& item = m_items.at(i);
        const ItemLayout& layout = layouts.at(i);
        if (i == m_hoverIndex) {
            painter->fillRect(layout.header, color(QStringLiteral("FillLighter")).toQColor());
        }
        drawText(painter, QRectF(layout.header.left() + hPad.left, layout.header.top(),
                                 layout.header.width() - hPad.left - hPad.right - iconSize - 8,
                                 layout.header.height()),
                 item.title, font, color(QStringLiteral("TextPrimary")),
                 int(Qt::AlignLeft | Qt::AlignVCenter), true);
        const QRectF iconRect(layout.header.right() - hPad.right - iconSize,
                              layout.header.top() + (layout.header.height() - iconSize) / 2.0,
                              iconSize, iconSize);
        ElIcons::paint(painter, iconRect, item.expanded ? QStringLiteral("arrow-down") : QStringLiteral("arrow-right"),
                       color(QStringLiteral("TextSecondary")));
        if (item.expanded && item.contentWidget == nullptr && !item.contentText.isEmpty()) {
            const QFont contentFont = makePixelFont(scalar(this, QStringLiteral("ElCollapseFontSize")));
            drawText(painter, layout.content.adjusted(cPad.left, cPad.top, -cPad.right, -cPad.bottom),
                     item.contentText, contentFont, color(QStringLiteral("TextRegular")),
                     int(Qt::AlignLeft | Qt::AlignTop | Qt::TextWordWrap), false);
        }
        if (i < m_items.size() - 1 || itemBorder.bottom > 0) {
            painter->fillRect(QRectF(layout.header.left(),
                                     item.expanded ? layout.content.bottom() : layout.header.bottom(),
                                     layout.header.width(), qMax(1.0, itemBorder.bottom)),
                              color(QStringLiteral("BorderLighter")).toQColor());
        }
    }
    painter->restore();
}

void ElCollapse::mouseMoveEvent(QMouseEvent* event) {
    const int hover = headerAt(event->position());
    if (hover != m_hoverIndex) {
        m_hoverIndex = hover;
        setCursor(hover >= 0 ? Qt::PointingHandCursor : Qt::ArrowCursor);
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void ElCollapse::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        const int index = headerAt(event->position());
        if (index >= 0) {
            toggle(index);
            event->accept();
            return;
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElPagination
// ═══════════════════════════════════════════════════════════════════════════
ElPagination::ElPagination(int total, int pageSize, QWidget* parent)
    : ElWidget(parent), m_total(qMax(0, total)), m_pageSize(qMax(1, pageSize)) {
    setSizePolicy(QSizePolicy::Preferred, QSizePolicy::Fixed);
    setMouseTracking(true);
}

void ElPagination::setTotal(int total) {
    m_total = qMax(0, total);
    if (m_currentPage > pageCount()) m_currentPage = qMax(1, pageCount());
    updateGeometry();
    update();
}

void ElPagination::setPageSize(int size) {
    size = qMax(1, size);
    if (size == m_pageSize) return;
    m_pageSize = size;
    m_currentPage = 1;
    emit sizeChange(m_pageSize);
    emit currentChange(m_currentPage);
    updateGeometry();
    update();
}

void ElPagination::setCurrentPage(int page) {
    const int next = qBound(1, page, qMax(1, pageCount()));
    if (next == m_currentPage) return;
    m_currentPage = next;
    emit currentChange(m_currentPage);
    update();
}

int ElPagination::pageCount() const {
    return qMax(1, (m_total + m_pageSize - 1) / m_pageSize);
}

void ElPagination::setBackground(bool background) { m_background = background; update(); }

double ElPagination::buttonHeight() const {
    return scalar(this, QStringLiteral("ElPaginationButtonHeight") + sizeVariant());
}

int ElPagination::pagerButtonCount() const {
    const int pages = pageCount();
    if (pages <= 7) return pages;
    const int current = m_currentPage;
    if (current <= 4) return 5;
    if (current >= pages - 3) return 5;
    return 5;
}

QSize ElPagination::sizeHint() const {
    const double h = buttonHeight();
    const double gap = tokenThickness(QStringLiteral("ElPaginationGap")).left;
    const double btn = qMax(scalar(this, QStringLiteral("ElPaginationButtonMinWidth")), h);
    const int count = qMin(pageCount(), 5) + 2 + (pageCount() > 7 ? 2 : 0);
    return QSize(qRound(count * (btn + gap) + 80), qRound(h + 8));
}

QRectF ElPagination::prevRect() const {
    const double h = buttonHeight();
    const double minW = scalar(this, QStringLiteral("ElPaginationButtonMinWidth"));
    return QRectF(0, 4, qMax(minW, h), h);
}

QRectF ElPagination::nextRect() const {
    const double h = buttonHeight();
    const double minW = scalar(this, QStringLiteral("ElPaginationButtonMinWidth"));
    const double gap = tokenThickness(QStringLiteral("ElPaginationGap")).left;
    const QList<PagerItem> items = pagerItems();
    double x = 0;
    if (!items.isEmpty()) x = items.last().rect.right() + gap;
    return QRectF(x, 4, qMax(minW, h), h);
}

QList<ElPagination::PagerItem> ElPagination::pagerItems() const {
    QList<PagerItem> result;
    const int pages = pageCount();
    const int current = m_currentPage;
    QList<int> sequence;
    if (pages <= 7) {
        for (int p = 1; p <= pages; ++p) sequence.append(p);
    } else if (current <= 4) {
        for (int p = 1; p <= 5; ++p) sequence.append(p);
        sequence.append(0);
        sequence.append(pages);
    } else if (current >= pages - 3) {
        sequence.append(1);
        sequence.append(0);
        for (int p = pages - 4; p <= pages; ++p) sequence.append(p);
    } else {
        sequence.append(1);
        sequence.append(0);
        for (int p = current - 1; p <= current + 1; ++p) sequence.append(p);
        sequence.append(0);
        sequence.append(pages);
    }
    const double h = buttonHeight();
    const double minW = scalar(this, QStringLiteral("ElPaginationButtonMinWidth"));
    const double gap = tokenThickness(QStringLiteral("ElPaginationGap")).left;
    const double prevW = qMax(minW, h);
    double x = prevW + gap;
    for (int value : sequence) {
        PagerItem item;
        item.page = value;
        item.more = value == 0;
        const double w = item.more ? 28.0 : prevW;
        item.rect = QRectF(x, 4, w, h);
        result.append(item);
        x += w + gap;
    }
    return result;
}

int ElPagination::pagerAt(const QPointF& pos) const {
    const QList<PagerItem> items = pagerItems();
    for (int i = 0; i < items.size(); ++i) {
        if (items.at(i).rect.contains(pos)) return i;
    }
    return -1;
}

bool ElPagination::prevHit(const QPointF& pos) const { return prevRect().contains(pos); }
bool ElPagination::nextHit(const QPointF& pos) const { return nextRect().contains(pos); }

void ElPagination::paintContent(QPainter* painter) {
    const QFont font = makePixelFont(fontSizeOf(this, QStringLiteral("ElPaginationFontSize")));
    const QFont bold = makePixelFont(fontSizeOf(this, QStringLiteral("ElPaginationFontSize")),
                                     qRound(scalar(this, QStringLiteral("ElPaginationCurrentFontWeight"))));
    const double radius = scalar(this, QStringLiteral("ElPaginationRadius"));
    const double iconSize = scalar(this, QStringLiteral("ElPaginationIconSize"));
    const double borderW = tokenThickness(QStringLiteral("ElPaginationBorderWidth")).left;
    auto drawButton = [&](const QRectF& rect, const QString& text, bool active, bool disabled, bool hover) {
        if (m_background || active) {
            paintBox(painter, rect, active ? color(QStringLiteral("Primary")) : color(QStringLiteral("FillLight")),
                     active ? color(QStringLiteral("Primary")) : kTransparent, active ? borderW : 0.0, radius);
        } else {
            paintBox(painter, rect, hover ? color(QStringLiteral("FillLight")) : kTransparent,
                     kTransparent, 0.0, radius);
        }
        drawText(painter, rect, text, active ? bold : font,
                 active ? color(QStringLiteral("White"))
                        : disabled ? color(QStringLiteral("TextDisabled"))
                                   : (hover ? color(QStringLiteral("Primary")) : color(QStringLiteral("TextRegular"))),
                 int(Qt::AlignCenter));
    };
    const bool prevDisabled = m_currentPage <= 1;
    const bool nextDisabled = m_currentPage >= pageCount();
    drawButton(prevRect(), QString(), false, prevDisabled, m_hoverIndex == -2);
    ElIcons::paint(painter, QRectF(prevRect().center().x() - iconSize / 2.0, prevRect().center().y() - iconSize / 2.0,
                                   iconSize, iconSize),
                   QStringLiteral("arrow-left"),
                   prevDisabled ? color(QStringLiteral("TextDisabled")) : color(QStringLiteral("TextRegular")));
    const QList<PagerItem> items = pagerItems();
    for (int i = 0; i < items.size(); ++i) {
        const PagerItem& item = items.at(i);
        if (item.more) {
            drawText(painter, item.rect, QStringLiteral("..."), font, color(QStringLiteral("TextSecondary")),
                     int(Qt::AlignCenter));
        } else {
            drawButton(item.rect, QString::number(item.page), item.page == m_currentPage, false, i == m_hoverIndex);
        }
    }
    drawButton(nextRect(), QString(), false, nextDisabled, m_hoverIndex == -3);
    ElIcons::paint(painter, QRectF(nextRect().center().x() - iconSize / 2.0, nextRect().center().y() - iconSize / 2.0,
                                   iconSize, iconSize),
                   QStringLiteral("arrow-right"),
                   nextDisabled ? color(QStringLiteral("TextDisabled")) : color(QStringLiteral("TextRegular")));
    drawText(painter, QRectF(nextRect().right() + 12, 4, 120, prevRect().height()),
             QStringLiteral("共 %1 条").arg(m_total), font, color(QStringLiteral("TextSecondary")),
             int(Qt::AlignLeft | Qt::AlignVCenter), true);
}

void ElPagination::mouseMoveEvent(QMouseEvent* event) {
    int hover = pagerAt(event->position());
    if (prevHit(event->position()) && m_currentPage > 1) hover = -2;
    else if (nextHit(event->position()) && m_currentPage < pageCount()) hover = -3;
    if (hover != m_hoverIndex) {
        m_hoverIndex = hover;
        setCursor(hover != -1 ? Qt::PointingHandCursor : Qt::ArrowCursor);
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void ElPagination::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        if (prevHit(event->position())) {
            setCurrentPage(m_currentPage - 1);
            event->accept();
            return;
        }
        if (nextHit(event->position())) {
            setCurrentPage(m_currentPage + 1);
            event->accept();
            return;
        }
        const int index = pagerAt(event->position());
        if (index >= 0) {
            const PagerItem item = pagerItems().at(index);
            if (!item.more) setCurrentPage(item.page);
            event->accept();
            return;
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElAnchor
// ═══════════════════════════════════════════════════════════════════════════
ElAnchor::ElAnchor(QWidget* parent) : ElWidget(parent) {
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Preferred);
    setMouseTracking(true);
    setFixedWidth(qRound(scalar(this, QStringLiteral("ElAnchorWidth"))));
}

ElAnchorLink* ElAnchor::addLink(const QString& title, const QString& href) {
    m_links.append(ElAnchorLink(title, href));
    if (m_activeHref.isEmpty()) m_activeHref = href;
    updateGeometry();
    update();
    return &m_links.last();
}

void ElAnchor::setActiveHref(const QString& href) {
    if (m_activeHref == href) return;
    m_activeHref = href;
    emit activeChanged(href);
    update();
}

QSize ElAnchor::sizeHint() const {
    const double h = scalar(this, QStringLiteral("ElAnchorItemHeight"));
    const ElThickness pad = tokenThickness(QStringLiteral("ElAnchorPadding"));
    return QSize(qRound(scalar(this, QStringLiteral("ElAnchorWidth"))),
                 qRound(m_links.size() * h + pad.top + pad.bottom));
}

QRectF ElAnchor::linkRect(int index) const {
    const ElThickness pad = tokenThickness(QStringLiteral("ElAnchorPadding"));
    const double h = scalar(this, QStringLiteral("ElAnchorItemHeight"));
    return QRectF(pad.left, pad.top + index * h, width() - pad.left - pad.right, h);
}

int ElAnchor::linkAt(const QPointF& pos) const {
    for (int i = 0; i < m_links.size(); ++i) {
        if (linkRect(i).contains(pos)) return i;
    }
    return -1;
}

void ElAnchor::paintContent(QPainter* painter) {
    const ElThickness border = tokenThickness(QStringLiteral("ElAnchorBorderThickness"));
    const double railX = border.left / 2.0;
    painter->fillRect(QRectF(railX, 0, qMax(1.0, border.left), height()),
                      color(QStringLiteral("BorderLighter")).toQColor());
    const QFont font = makePixelFont(scalar(this, QStringLiteral("ElAnchorItemFontSize")));
    const QFont bold = makePixelFont(scalar(this, QStringLiteral("ElAnchorItemFontSize")),
                                     600);
    const ElThickness pad = tokenThickness(QStringLiteral("ElAnchorItemPadding"));
    const double radius = scalar(this, QStringLiteral("ElAnchorItemRadius"));
    const double indicatorW = scalar(this, QStringLiteral("ElAnchorIndicatorWidth"));
    for (int i = 0; i < m_links.size(); ++i) {
        const QRectF r = linkRect(i);
        const bool active = m_links.at(i).href == m_activeHref;
        const bool hover = i == m_hoverIndex;
        if (active) {
            painter->fillRect(QRectF(r.left() - pad.left, r.top(), qMax(1.0, indicatorW), r.height()),
                              color(QStringLiteral("Primary")).toQColor());
        }
        if (active || hover) {
            paintBox(painter, r, active ? color(QStringLiteral("PrimaryLight9")) : color(QStringLiteral("FillLighter")),
                     kTransparent, 0, radius);
        }
        drawText(painter, QRectF(r.left() + pad.left, r.top(), qMax(0.0, r.width() - pad.left - pad.right), r.height()),
                 m_links.at(i).title, active ? bold : font,
                 active ? color(QStringLiteral("Primary"))
                        : hover ? color(QStringLiteral("TextPrimary")) : color(QStringLiteral("TextSecondary")),
                 int(Qt::AlignLeft | Qt::AlignVCenter), true);
    }
}

void ElAnchor::mouseMoveEvent(QMouseEvent* event) {
    const int hover = linkAt(event->position());
    if (hover != m_hoverIndex) {
        m_hoverIndex = hover;
        setCursor(hover >= 0 ? Qt::PointingHandCursor : Qt::ArrowCursor);
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void ElAnchor::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        const int index = linkAt(event->position());
        if (index >= 0) {
            setActiveHref(m_links.at(index).href);
            emit linkClick(m_links.at(index).href);
            event->accept();
            return;
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElNotificationCenter
// ═══════════════════════════════════════════════════════════════════════════
ElNotificationCenter::ElNotificationCenter(QWidget* parent) : ElWidget(parent) {
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Preferred);
    setMouseTracking(true);
    setFixedWidth(qRound(tokenNumber(QStringLiteral("ElNotificationCenterWidth"))));
}

void ElNotificationCenter::addNotification(const ElNotificationItem& item) {
    m_items.append(item);
    updateGeometry();
    update();
}

void ElNotificationCenter::setItems(const QList<ElNotificationItem>& items) {
    m_items = items;
    updateGeometry();
    update();
}

void ElNotificationCenter::clear() {
    if (m_items.isEmpty()) return;
    m_items.clear();
    updateGeometry();
    emit cleared();
    update();
}

void ElNotificationCenter::markAllRead() {
    bool changed = false;
    for (ElNotificationItem& item : m_items) {
        if (!item.read) { item.read = true; changed = true; }
    }
    if (changed) update();
}

int ElNotificationCenter::unreadCount() const {
    int count = 0;
    for (const ElNotificationItem& item : m_items) if (!item.read) ++count;
    return count;
}

double ElNotificationCenter::itemHeight() const {
    return tokenNumber(QStringLiteral("ElNotificationCenterItemHeight"));
}

QSize ElNotificationCenter::sizeHint() const {
    const ElThickness pad = tokenThickness(QStringLiteral("ElNotificationCenterPadding"));
    const double headerH = tokenNumber(QStringLiteral("ElNotificationCenterHeaderHeight"));
    return QSize(qRound(tokenNumber(QStringLiteral("ElNotificationCenterWidth"))),
                 qRound(pad.top + headerH + qMax(1, m_items.size()) * itemHeight() + pad.bottom));
}

int ElNotificationCenter::itemAt(const QPointF& pos) const {
    const ElThickness pad = tokenThickness(QStringLiteral("ElNotificationCenterPadding"));
    const double headerH = tokenNumber(QStringLiteral("ElNotificationCenterHeaderHeight"));
    const double y = pad.top + headerH;
    const int index = int((pos.y() - y) / itemHeight());
    if (index < 0 || index >= m_items.size()) return -1;
    const double xStart = pad.left;
    const double xEnd = width() - pad.right;
    return (pos.x() >= xStart && pos.x() <= xEnd) ? index : -1;
}

void ElNotificationCenter::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const double radius = scalar(this, QStringLiteral("ElNotificationCenterRadius"));
    paintSurface(painter, rect, color(QStringLiteral("BgBase")), color(QStringLiteral("BorderLighter")),
                 tokenThickness(QStringLiteral("ElInputBorderWidth")).left, radius,
                 tokenShadow(QStringLiteral("ElCardShadow")), tokenNumber(QStringLiteral("ElHighlightSubtleOpacity")));
    const ElThickness pad = tokenThickness(QStringLiteral("ElNotificationCenterPadding"));
    const QFont titleFont = makePixelFont(tokenNumber(QStringLiteral("ElFontSizeLarge")),
                                          qRound(scalar(this, QStringLiteral("ElNotificationCenterTitleFontWeight"))));
    const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElFontSizeBase")));
    const QFont small = makePixelFont(tokenNumber(QStringLiteral("ElFontSizeSmall")));
    const double headerH = tokenNumber(QStringLiteral("ElNotificationCenterHeaderHeight"));
    const QString title = m_title.isEmpty() ? localeText(QStringLiteral("el.notification.title"), QStringLiteral("通知")) : m_title;
    const int unread = unreadCount();
    drawText(painter, QRectF(rect.left() + pad.left, rect.top() + pad.top, rect.width() - pad.left - pad.right, headerH),
             unread > 0 ? QStringLiteral("%1 (%2)").arg(title).arg(unread) : title,
             titleFont, color(QStringLiteral("TextPrimary")), int(Qt::AlignLeft | Qt::AlignVCenter), true);
    const double dividerY = rect.top() + pad.top + headerH;
    painter->fillRect(QRectF(rect.left() + pad.left, dividerY, rect.width() - pad.left - pad.right,
                             qMax(1.0, tokenThickness(QStringLiteral("ElNotificationCenterDividerThickness")).bottom)),
                      color(QStringLiteral("BorderLighter")).toQColor());
    if (m_items.isEmpty()) {
        const ElThickness emptyMargin = tokenThickness(QStringLiteral("ElNotificationCenterEmptyMargin"));
        drawText(painter, QRectF(rect.left() + pad.left + emptyMargin.left, dividerY + emptyMargin.top,
                                 rect.width() - pad.left - pad.right - emptyMargin.left - emptyMargin.right,
                                 qMax(48.0, rect.bottom() - dividerY - emptyMargin.top - emptyMargin.bottom)),
                 localeText(QStringLiteral("el.common.noData"), QStringLiteral("无数据")),
                 font, color(QStringLiteral("TextPlaceholder")), int(Qt::AlignCenter));
        return;
    }
    const ElThickness msgMargin = tokenThickness(QStringLiteral("ElNotificationCenterMessageMargin"));
    const ElThickness timeMargin = tokenThickness(QStringLiteral("ElNotificationCenterTimeMargin"));
    const double rowH = itemHeight();
    painter->save();
    painter->setClipPath(roundedPath(rect.adjusted(1, 1, -1, -1), qMax(0.0, radius - 1)));
    for (int i = 0; i < m_items.size(); ++i) {
        const ElNotificationItem& item = m_items.at(i);
        const QRectF row(rect.left() + pad.left, dividerY + i * rowH, rect.width() - pad.left - pad.right, rowH);
        if (i == m_hoverIndex) painter->fillRect(row, color(QStringLiteral("FillLighter")).toQColor());
        const double textLeft = row.left();
        if (!item.read) {
            paintBox(painter, QRectF(row.left(), row.top() + 14, 8, 8), color(QStringLiteral("Danger")),
                     kTransparent, 0, 4);
        }
        const double shift = item.read ? 0.0 : 14.0;
        drawText(painter, QRectF(textLeft + shift, row.top() + 6, row.width() - shift - 4, 20),
                 item.title, makePixelFont(tokenNumber(QStringLiteral("ElFontSizeBase")), 500),
                 color(QStringLiteral("TextPrimary")), int(Qt::AlignLeft | Qt::AlignVCenter), true);
        drawText(painter, QRectF(textLeft + shift, row.top() + 6 + 20 + msgMargin.top, row.width() - shift - 4, 18),
                 item.message, small, color(QStringLiteral("TextSecondary")),
                 int(Qt::AlignLeft | Qt::AlignVCenter), true);
        drawText(painter, QRectF(textLeft + shift, row.top() + 6, row.width() - shift - 4, 20),
                 item.time, small, color(QStringLiteral("TextPlaceholder")),
                 int(Qt::AlignRight | Qt::AlignVCenter), true);
        Q_UNUSED(timeMargin);
        if (i < m_items.size() - 1) {
            painter->fillRect(QRectF(row.left(), row.bottom() - 1, row.width(), 1),
                              color(QStringLiteral("BorderLighter")).toQColor());
        }
    }
    painter->restore();
}

void ElNotificationCenter::mouseMoveEvent(QMouseEvent* event) {
    const int hover = itemAt(event->position());
    if (hover != m_hoverIndex) {
        m_hoverIndex = hover;
        setCursor(hover >= 0 ? Qt::PointingHandCursor : Qt::ArrowCursor);
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void ElNotificationCenter::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        const int index = itemAt(event->position());
        if (index >= 0) {
            m_items[index].read = true;
            emit itemClicked(index);
            update();
            event->accept();
            return;
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

} // namespace ElPlus
