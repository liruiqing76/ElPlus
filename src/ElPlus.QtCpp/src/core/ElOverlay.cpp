#include "ElPlus/ElOverlay.h"
#include "ElPlus/ElIcons.h"

#include <QCursor>
#include <QEvent>
#include <QFontMetricsF>
#include <QGuiApplication>
#include <QKeyEvent>
#include <QMouseEvent>
#include <QPainter>
#include <QPolygonF>
#include <QScreen>
#include <QTimer>
#include <cmath>

namespace ElPlus {

namespace {

const ElColor kTransparent(0, 0, 0, 0);

double scalar(const ElWidget* w, const QString& key) {
    const ElTokenValue value = w->token(key);
    return value.kind == ElTokenKind::Number ? value.number
         : value.kind == ElTokenKind::Thickness ? value.thickness.left : 0.0;
}

ElOverlayPlacement flipPlacement(ElOverlayPlacement placement) {
    switch (placement) {
    case ElOverlayPlacement::TopStart: return ElOverlayPlacement::BottomStart;
    case ElOverlayPlacement::Top: return ElOverlayPlacement::Bottom;
    case ElOverlayPlacement::TopEnd: return ElOverlayPlacement::BottomEnd;
    case ElOverlayPlacement::BottomStart: return ElOverlayPlacement::TopStart;
    case ElOverlayPlacement::Bottom: return ElOverlayPlacement::Top;
    case ElOverlayPlacement::BottomEnd: return ElOverlayPlacement::TopEnd;
    case ElOverlayPlacement::LeftStart: return ElOverlayPlacement::RightStart;
    case ElOverlayPlacement::Left: return ElOverlayPlacement::Right;
    case ElOverlayPlacement::LeftEnd: return ElOverlayPlacement::RightEnd;
    case ElOverlayPlacement::RightStart: return ElOverlayPlacement::LeftStart;
    case ElOverlayPlacement::Right: return ElOverlayPlacement::Left;
    case ElOverlayPlacement::RightEnd: return ElOverlayPlacement::LeftEnd;
    default: return placement;
    }
}

bool isHorizontalPlacement(ElOverlayPlacement p) {
    return p == ElOverlayPlacement::LeftStart || p == ElOverlayPlacement::Left
        || p == ElOverlayPlacement::LeftEnd || p == ElOverlayPlacement::RightStart
        || p == ElOverlayPlacement::Right || p == ElOverlayPlacement::RightEnd;
}

void alignX(const QRect& anchor, int width, ElOverlayPlacement placement, int* x) {
    if (placement == ElOverlayPlacement::TopStart || placement == ElOverlayPlacement::BottomStart) {
        *x = anchor.x();
    } else if (placement == ElOverlayPlacement::TopEnd || placement == ElOverlayPlacement::BottomEnd) {
        *x = anchor.x() + anchor.width() - width;
    } else {
        *x = anchor.x() + (anchor.width() - width) / 2;
    }
}

void alignY(const QRect& anchor, int height, ElOverlayPlacement placement, int* y) {
    if (placement == ElOverlayPlacement::LeftStart || placement == ElOverlayPlacement::RightStart) {
        *y = anchor.y();
    } else if (placement == ElOverlayPlacement::LeftEnd || placement == ElOverlayPlacement::RightEnd) {
        *y = anchor.y() + anchor.height() - height;
    } else {
        *y = anchor.y() + (anchor.height() - height) / 2;
    }
}

void rawPosition(const QRect& anchor, int width, int height, ElOverlayPlacement placement,
                 int offset, int* x, int* y) {
    switch (placement) {
    case ElOverlayPlacement::TopStart:
    case ElOverlayPlacement::Top:
    case ElOverlayPlacement::TopEnd:
        alignX(anchor, width, placement, x);
        *y = anchor.y() - height - offset;
        break;
    case ElOverlayPlacement::BottomStart:
    case ElOverlayPlacement::Bottom:
    case ElOverlayPlacement::BottomEnd:
        alignX(anchor, width, placement, x);
        *y = anchor.y() + anchor.height() + offset;
        break;
    case ElOverlayPlacement::LeftStart:
    case ElOverlayPlacement::Left:
    case ElOverlayPlacement::LeftEnd:
        *x = anchor.x() - width - offset;
        alignY(anchor, height, placement, y);
        break;
    default:
        *x = anchor.x() + anchor.width() + offset;
        alignY(anchor, height, placement, y);
        break;
    }
}

} // namespace

// ── 方位解析与定位算法 ─────────────────────────────────────────────────────
ElOverlayPlacement parseOverlayPlacement(const QString& placement) {
    QString normalized = placement.trimmed();
    normalized.remove(QLatin1Char('-'));
    normalized.remove(QLatin1Char('_'));
    normalized = normalized.toLower();
    static const QList<QPair<QString, ElOverlayPlacement>> map = {
        {QStringLiteral("topstart"), ElOverlayPlacement::TopStart},
        {QStringLiteral("top"), ElOverlayPlacement::Top},
        {QStringLiteral("topend"), ElOverlayPlacement::TopEnd},
        {QStringLiteral("rightstart"), ElOverlayPlacement::RightStart},
        {QStringLiteral("right"), ElOverlayPlacement::Right},
        {QStringLiteral("rightend"), ElOverlayPlacement::RightEnd},
        {QStringLiteral("bottomstart"), ElOverlayPlacement::BottomStart},
        {QStringLiteral("bottom"), ElOverlayPlacement::Bottom},
        {QStringLiteral("bottomend"), ElOverlayPlacement::BottomEnd},
        {QStringLiteral("leftstart"), ElOverlayPlacement::LeftStart},
        {QStringLiteral("left"), ElOverlayPlacement::Left},
        {QStringLiteral("leftend"), ElOverlayPlacement::LeftEnd},
        {QStringLiteral("viewportcenter"), ElOverlayPlacement::ViewportCenter},
        {QStringLiteral("viewporttop"), ElOverlayPlacement::ViewportTop},
        {QStringLiteral("viewporttopstart"), ElOverlayPlacement::ViewportTopStart},
        {QStringLiteral("viewporttopend"), ElOverlayPlacement::ViewportTopEnd},
        {QStringLiteral("viewportbottom"), ElOverlayPlacement::ViewportBottom},
        {QStringLiteral("viewportbottomstart"), ElOverlayPlacement::ViewportBottomStart},
        {QStringLiteral("viewportbottomend"), ElOverlayPlacement::ViewportBottomEnd},
        {QStringLiteral("viewportleftedge"), ElOverlayPlacement::ViewportLeftEdge},
        {QStringLiteral("viewportrightedge"), ElOverlayPlacement::ViewportRightEdge},
        {QStringLiteral("viewporttopedge"), ElOverlayPlacement::ViewportTopEdge},
        {QStringLiteral("viewportbottomedge"), ElOverlayPlacement::ViewportBottomEdge},
    };
    for (const auto& pair : map) {
        if (pair.first == normalized) {
            return pair.second;
        }
    }
    throw ElTokenError(QStringLiteral("未知的浮层方位: %1").arg(placement));
}

QString overlayPlacementName(ElOverlayPlacement placement) {
    switch (placement) {
    case ElOverlayPlacement::TopStart: return QStringLiteral("TopStart");
    case ElOverlayPlacement::Top: return QStringLiteral("Top");
    case ElOverlayPlacement::TopEnd: return QStringLiteral("TopEnd");
    case ElOverlayPlacement::RightStart: return QStringLiteral("RightStart");
    case ElOverlayPlacement::Right: return QStringLiteral("Right");
    case ElOverlayPlacement::RightEnd: return QStringLiteral("RightEnd");
    case ElOverlayPlacement::BottomStart: return QStringLiteral("BottomStart");
    case ElOverlayPlacement::Bottom: return QStringLiteral("Bottom");
    case ElOverlayPlacement::BottomEnd: return QStringLiteral("BottomEnd");
    case ElOverlayPlacement::LeftStart: return QStringLiteral("LeftStart");
    case ElOverlayPlacement::Left: return QStringLiteral("Left");
    case ElOverlayPlacement::LeftEnd: return QStringLiteral("LeftEnd");
    case ElOverlayPlacement::ViewportCenter: return QStringLiteral("ViewportCenter");
    case ElOverlayPlacement::ViewportTop: return QStringLiteral("ViewportTop");
    case ElOverlayPlacement::ViewportTopStart: return QStringLiteral("ViewportTopStart");
    case ElOverlayPlacement::ViewportTopEnd: return QStringLiteral("ViewportTopEnd");
    case ElOverlayPlacement::ViewportBottom: return QStringLiteral("ViewportBottom");
    case ElOverlayPlacement::ViewportBottomStart: return QStringLiteral("ViewportBottomStart");
    case ElOverlayPlacement::ViewportBottomEnd: return QStringLiteral("ViewportBottomEnd");
    case ElOverlayPlacement::ViewportLeftEdge: return QStringLiteral("ViewportLeftEdge");
    case ElOverlayPlacement::ViewportRightEdge: return QStringLiteral("ViewportRightEdge");
    case ElOverlayPlacement::ViewportTopEdge: return QStringLiteral("ViewportTopEdge");
    case ElOverlayPlacement::ViewportBottomEdge: return QStringLiteral("ViewportBottomEdge");
    }
    return QStringLiteral("Bottom");
}

ElOverlayPosition computeOverlayPosition(const QRect& anchorRect, const QSize& size,
                                         ElOverlayPlacement placement, int offset,
                                         const QRect& viewport) {
    ElOverlayPosition result;
    result.resolvedPlacement = placement;
    const int width = size.width();
    const int height = size.height();
    const QString name = overlayPlacementName(placement);

    if (name.startsWith(QLatin1String("Viewport"))) {
        const QRect vp = viewport.isValid() ? viewport : QRect(0, 0, 1920, 1080);
        int x = vp.x();
        int y = vp.y();
        int w = width;
        int h = height;
        if (name == QLatin1String("ViewportCenter")) {
            x = vp.x() + (vp.width() - w) / 2;
            y = vp.y() + (vp.height() - h) / 2;
        } else if (name == QLatin1String("ViewportTop")) {
            x = vp.x() + (vp.width() - w) / 2;
            y = vp.y() + offset;
        } else if (name == QLatin1String("ViewportTopStart")) {
            x = vp.x() + offset;
            y = vp.y() + offset;
        } else if (name == QLatin1String("ViewportTopEnd")) {
            x = vp.x() + vp.width() - w - offset;
            y = vp.y() + offset;
        } else if (name == QLatin1String("ViewportBottom")) {
            x = vp.x() + (vp.width() - w) / 2;
            y = vp.y() + vp.height() - h - offset;
        } else if (name == QLatin1String("ViewportBottomStart")) {
            x = vp.x() + offset;
            y = vp.y() + vp.height() - h - offset;
        } else if (name == QLatin1String("ViewportBottomEnd")) {
            x = vp.x() + vp.width() - w - offset;
            y = vp.y() + vp.height() - h - offset;
        } else if (name == QLatin1String("ViewportLeftEdge")) {
            x = vp.x();
            y = vp.y();
            h = vp.height();
        } else if (name == QLatin1String("ViewportRightEdge")) {
            x = vp.x() + vp.width() - w;
            y = vp.y();
            h = vp.height();
        } else if (name == QLatin1String("ViewportTopEdge")) {
            x = vp.x();
            y = vp.y();
            w = vp.width();
        } else {
            x = vp.x();
            y = vp.y() + vp.height() - h;
            w = vp.width();
        }
        result.x = x;
        result.y = y;
        result.width = w;
        result.height = h;
        return result;
    }

    int x = 0;
    int y = 0;
    rawPosition(anchorRect, width, height, placement, offset, &x, &y);
    ElOverlayPlacement resolved = placement;
    if (viewport.isValid()) {
        const bool overflowTop = y < viewport.y();
        const bool overflowBottom = y + height > viewport.y() + viewport.height();
        const bool overflowLeft = x < viewport.x();
        const bool overflowRight = x + width > viewport.x() + viewport.width();
        const ElOverlayPlacement flipped = flipPlacement(resolved);
        if (isHorizontalPlacement(resolved)) {
            if ((resolved == ElOverlayPlacement::LeftStart || resolved == ElOverlayPlacement::Left
                 || resolved == ElOverlayPlacement::LeftEnd) && overflowLeft) {
                resolved = flipped;
                rawPosition(anchorRect, width, height, resolved, offset, &x, &y);
            } else if ((resolved == ElOverlayPlacement::RightStart || resolved == ElOverlayPlacement::Right
                        || resolved == ElOverlayPlacement::RightEnd) && overflowRight) {
                resolved = flipped;
                rawPosition(anchorRect, width, height, resolved, offset, &x, &y);
            }
        } else {
            if ((resolved == ElOverlayPlacement::TopStart || resolved == ElOverlayPlacement::Top
                 || resolved == ElOverlayPlacement::TopEnd) && overflowTop) {
                resolved = flipped;
                rawPosition(anchorRect, width, height, resolved, offset, &x, &y);
            } else if ((resolved == ElOverlayPlacement::BottomStart || resolved == ElOverlayPlacement::Bottom
                        || resolved == ElOverlayPlacement::BottomEnd) && overflowBottom) {
                resolved = flipped;
                rawPosition(anchorRect, width, height, resolved, offset, &x, &y);
            }
        }
        const int margin = 8;
        const int maxX = qMax(viewport.x(), viewport.x() + viewport.width() - width - margin);
        const int maxY = qMax(viewport.y(), viewport.y() + viewport.height() - height - margin);
        x = qMin(qMax(x, viewport.x() + margin), maxX);
        y = qMin(qMax(y, viewport.y() + margin), maxY);
    }
    result.x = x;
    result.y = y;
    result.width = width;
    result.height = height;
    result.resolvedPlacement = resolved;
    return result;
}

// ── ElOverlayManager ───────────────────────────────────────────────────────
ElOverlayManager& ElOverlayManager::instance() {
    static ElOverlayManager manager;
    return manager;
}

void ElOverlayManager::registerOverlay(ElOverlay* overlay) {
    if (overlay == nullptr) return;
    for (const auto& existing : m_overlays) {
        if (existing.data() == overlay) return;
    }
    m_overlays.append(overlay);
}

void ElOverlayManager::unregisterOverlay(ElOverlay* overlay) {
    m_overlays.removeAll(QPointer<ElOverlay>(overlay));
}

void ElOverlayManager::closeAll() {
    const auto copy = m_overlays;
    for (const auto& overlay : copy) {
        if (!overlay.isNull()) {
            overlay->closeOverlay();
        }
    }
}

QList<ElOverlay*> ElOverlayManager::activeOverlays() const {
    QList<ElOverlay*> result;
    for (const auto& overlay : m_overlays) {
        if (!overlay.isNull()) result.append(overlay.data());
    }
    return result;
}

// ── ElOverlay ──────────────────────────────────────────────────────────────
ElOverlay::~ElOverlay() {
    ElOverlayManager::instance().unregisterOverlay(this);
}

ElOverlay::ElOverlay(QWidget* parent) : ElWidget(parent) {
    setWindowFlags(Qt::Popup | Qt::FramelessWindowHint | Qt::NoDropShadowWindowHint);
    setAttribute(Qt::WA_TranslucentBackground, true);
    setAttribute(Qt::WA_DeleteOnClose, false);
    m_showTimer = new QTimer(this);
    m_showTimer->setSingleShot(true);
    connect(m_showTimer, &QTimer::timeout, this, [this]() {
        if (!m_isOpen && !m_disabled && !m_anchorWidget.isNull()) {
            showAt(m_anchorWidget);
        }
    });
    m_hideTimer = new QTimer(this);
    m_hideTimer->setSingleShot(true);
    connect(m_hideTimer, &QTimer::timeout, this, [this]() {
        const bool hovered = m_triggerAnchor != nullptr && m_triggerAnchor->underMouse();
        if (!hovered && !underMouse()) {
            closeOverlay();
        }
    });
}

void ElOverlay::setPlacement(ElOverlayPlacement placement) {
    m_placement = placement;
    if (m_isOpen) {
        reposition();
        update();
    }
}

void ElOverlay::setShowArrow(bool show) {
    m_showArrow = show;
    if (m_isOpen) reposition();
    updateGeometry();
}

void ElOverlay::setDisabled(bool disabled) {
    m_disabled = disabled;
    if (m_disabled) closeOverlay();
}

void ElOverlay::bindTrigger(QWidget* anchor, ElOverlayTrigger trigger,
                            int showAfter, int hideAfter) {
    if (m_triggerAnchor != nullptr) {
        m_triggerAnchor->removeEventFilter(this);
    }
    m_anchorWidget = anchor;
    m_triggerAnchor = anchor;
    m_trigger = trigger;
    m_showAfter = qMax(0, showAfter);
    m_hideAfter = qMax(0, hideAfter);
    if (anchor != nullptr) {
        anchor->installEventFilter(this);
    }
}

bool ElOverlay::eventFilter(QObject* watched, QEvent* event) {
    if (watched == m_triggerAnchor && !m_disabled) {
        switch (event->type()) {
        case QEvent::Enter:
            if (m_trigger == ElOverlayTrigger::Hover) {
                m_hideTimer->stop();
                if (!m_isOpen) {
                    if (m_showAfter > 0) m_showTimer->start(m_showAfter);
                    else showAt(m_anchorWidget);
                }
            }
            break;
        case QEvent::Leave:
            if (m_trigger == ElOverlayTrigger::Hover) {
                m_showTimer->stop();
                if (m_isOpen) m_hideTimer->start(m_hideAfter > 0 ? m_hideAfter : 80);
            }
            break;
        case QEvent::MouseButtonRelease:
            if (m_trigger == ElOverlayTrigger::Click) {
                toggle();
                return true;
            }
            break;
        case QEvent::FocusIn:
            if (m_trigger == ElOverlayTrigger::Focus) showAt(m_anchorWidget);
            break;
        case QEvent::FocusOut:
            if (m_trigger == ElOverlayTrigger::Focus) closeOverlay();
            break;
        case QEvent::ContextMenu:
            if (m_trigger == ElOverlayTrigger::ContextMenu) {
                toggle();
                return true;
            }
            break;
        case QEvent::Destroy:
            m_triggerAnchor = nullptr;
            closeOverlay();
            break;
        default:
            break;
        }
    }
    return ElWidget::eventFilter(watched, event);
}

QRect ElOverlay::anchorGlobalRect() const {
    if (!m_anchorWidget.isNull()) {
        return QRect(m_anchorWidget->mapToGlobal(QPoint(0, 0)), m_anchorWidget->size());
    }
    return m_anchorRect;
}

QRect ElOverlay::viewportRect() const {
    const QRect anchor = anchorGlobalRect();
    QScreen* screen = QGuiApplication::screenAt(anchor.center());
    if (screen == nullptr) {
        screen = QGuiApplication::primaryScreen();
    }
    if (screen == nullptr) {
        return QRect(0, 0, 1920, 1080);
    }
    return screen->availableGeometry();
}

QSize ElOverlay::bodySizeHint() const {
    return QSize(0, 0);
}

QSize ElOverlay::sizeHint() const {
    const QSize body = bodySizeHint();
    const ElThickness pad = tokenThickness(paddingToken());
    const double arrow = m_showArrow
        ? scalar(this, QStringLiteral("ElPopupArrowSize"))
              + tokenNumber(QStringLiteral("ElPopupArrowStrokeThickness"))
        : 0.0;
    return QSize(qMax(1, qRound(body.width() + pad.left + pad.right + arrow * 2)),
                 qMax(1, qRound(body.height() + pad.top + pad.bottom + arrow * 2)));
}

void ElOverlay::showAt(QWidget* anchor) {
    if (anchor != nullptr) {
        m_anchorWidget = anchor;
    }
    if (m_anchorWidget.isNull() && !m_anchorRect.isValid()) {
        return;
    }
    m_hideTimer->stop();
    m_showTimer->stop();
    reposition();
    show();
    raise();
    m_isOpen = true;
    ElOverlayManager::instance().registerOverlay(this);
}

void ElOverlay::showAt(const QRect& globalRect) {
    m_anchorRect = globalRect;
    m_anchorWidget = nullptr;
    m_hideTimer->stop();
    m_showTimer->stop();
    reposition();
    show();
    raise();
    m_isOpen = true;
    ElOverlayManager::instance().registerOverlay(this);
}

void ElOverlay::reposition() {
    const QRect anchor = anchorGlobalRect();
    const QSize hint = sizeHint();
    int width = hint.width();
    const int height = hint.height();
    const double desired = desiredWidth();
    if (desired > 0) {
        width = qMax(width, qRound(desired));
    }
    resize(width, height);
    const ElOverlayPosition pos = computeOverlayPosition(
        anchor, QSize(width, height), m_placement, m_offset, viewportRect());
    if (pos.width > 0 && pos.height > 0 && (pos.width != this->width() || pos.height != this->height())) {
        resize(pos.width, pos.height);
    }
    m_resolvedPlacement = pos.resolvedPlacement;
    move(pos.x, pos.y);
}

void ElOverlay::closeOverlay() {
    if (!m_isOpen) {
        return;
    }
    m_isOpen = false;
    m_showTimer->stop();
    m_hideTimer->stop();
    hide();
    ElOverlayManager::instance().unregisterOverlay(this);
    emit closed();
    scheduleDeleteOnClose();
}

void ElOverlay::scheduleDeleteOnClose() {
    if (!testAttribute(Qt::WA_DeleteOnClose) || m_deleteScheduled) {
        return;
    }
    m_deleteScheduled = true;
    deleteLater();
}

void ElOverlay::toggle() {
    if (m_isOpen) closeOverlay();
    else showAt(m_anchorWidget);
}

void ElOverlay::hideEvent(QHideEvent* event) {
    ElWidget::hideEvent(event);
    if (m_isOpen) {
        m_isOpen = false;
        ElOverlayManager::instance().unregisterOverlay(this);
        emit closed();
    }
    scheduleDeleteOnClose();
}

void ElOverlay::keyPressEvent(QKeyEvent* event) {
    if (event->key() == Qt::Key_Escape) {
        closeOverlay();
        event->accept();
        return;
    }
    ElWidget::keyPressEvent(event);
}

ElColor ElOverlay::surfaceBackground() const { return color(QStringLiteral("BgOverlay")); }
ElColor ElOverlay::surfaceBorder() const { return color(QStringLiteral("BorderLight")); }
ElColor ElOverlay::contentForeground() const { return color(QStringLiteral("TextRegular")); }

void ElOverlay::paintContent(QPainter* painter) {
    const QRectF full(rect());
    const double arrowInset = m_showArrow
        ? scalar(this, QStringLiteral("ElPopupArrowSize"))
              + tokenNumber(QStringLiteral("ElPopupArrowStrokeThickness"))
        : 0.0;
    const QRectF surface = full.adjusted(arrowInset, arrowInset, -arrowInset, -arrowInset);
    const double radius = scalar(this, radiusToken());
    const double borderWidth = tokenThickness(QStringLiteral("ElPopupBorderWidth")).left;
    const ElColor bg = surfaceBackground();
    const ElColor border = surfaceBorder();
    paintSurface(painter, surface, bg, border, borderWidth, radius,
                 tokenShadow(shadowToken()),
                 tokenNumber(QStringLiteral("ElHighlightSubtleOpacity")));
    if (m_showArrow) {
        const double arrow = scalar(this, QStringLiteral("ElPopupArrowSize"));
        const QRect anchor = anchorGlobalRect();
        const QPoint origin = mapToGlobal(QPoint(0, 0));
        const QPointF anchorCenter = QRectF(anchor).center() - QPointF(origin);
        painter->save();
        painter->setRenderHint(QPainter::Antialiasing, true);
        painter->setPen(Qt::NoPen);
        painter->setBrush(bg.toQColor());
        QPolygonF polygon;
        const QString name = overlayPlacementName(m_resolvedPlacement);
        if (name.startsWith(QLatin1String("Top"))) {
            const double x = qBound(surface.left() + arrow + radius,
                                    anchorCenter.x(), surface.right() - arrow - radius);
            polygon << QPointF(x - arrow, surface.bottom() - 1)
                    << QPointF(x + arrow, surface.bottom() - 1)
                    << QPointF(x, surface.bottom() + arrow);
        } else if (name.startsWith(QLatin1String("Bottom"))) {
            const double x = qBound(surface.left() + arrow + radius,
                                    anchorCenter.x(), surface.right() - arrow - radius);
            polygon << QPointF(x - arrow, surface.top() + 1)
                    << QPointF(x + arrow, surface.top() + 1)
                    << QPointF(x, surface.top() - arrow);
        } else if (name.startsWith(QLatin1String("Left"))) {
            const double y = qBound(surface.top() + arrow + radius,
                                    anchorCenter.y(), surface.bottom() - arrow - radius);
            polygon << QPointF(surface.right() - 1, y - arrow)
                    << QPointF(surface.right() - 1, y + arrow)
                    << QPointF(surface.right() + arrow, y);
        } else if (name.startsWith(QLatin1String("Right"))) {
            const double y = qBound(surface.top() + arrow + radius,
                                    anchorCenter.y(), surface.bottom() - arrow - radius);
            polygon << QPointF(surface.left() + 1, y - arrow)
                    << QPointF(surface.left() + 1, y + arrow)
                    << QPointF(surface.left() - arrow, y);
        }
        if (!polygon.isEmpty()) {
            painter->drawPolygon(polygon);
        }
        painter->restore();
    }
    const ElThickness pad = tokenThickness(paddingToken());
    const QRectF content(surface.left() + pad.left, surface.top() + pad.top,
                         qMax(0.0, surface.width() - pad.left - pad.right),
                         qMax(0.0, surface.height() - pad.top - pad.bottom));
    paintBody(painter, content);
}

void ElOverlay::paintBody(QPainter* painter, const QRectF& content) {
    Q_UNUSED(painter);
    Q_UNUSED(content);
}

// ── ElTooltip ──────────────────────────────────────────────────────────────
ElTooltip::ElTooltip(const QString& tip, QWidget* parent)
    : ElOverlay(parent), m_tip(tip) {
    m_placement = ElOverlayPlacement::Top;
    m_showArrow = true;
    m_trigger = ElOverlayTrigger::Hover;
    m_offset = qRound(scalar(this, QStringLiteral("ElTooltipOffset")));
}

void ElTooltip::setTip(const QString& tip) {
    m_tip = tip;
    if (m_isOpen) {
        reposition();
        update();
    }
    updateGeometry();
}

void ElTooltip::setEffect(const QString& effect) {
    m_effect = effect;
    update();
}

void ElTooltip::attach(QWidget* anchor) {
    bindTrigger(anchor, ElOverlayTrigger::Hover);
}

ElColor ElTooltip::surfaceBackground() const {
    if (m_effect.compare(QLatin1String("dark"), Qt::CaseInsensitive) == 0) {
        return color(QStringLiteral("TextPrimary"));
    }
    return color(QStringLiteral("BgOverlay"));
}

ElColor ElTooltip::surfaceBorder() const {
    if (m_effect.compare(QLatin1String("dark"), Qt::CaseInsensitive) == 0) {
        return surfaceBackground();
    }
    return color(QStringLiteral("BorderLight"));
}

ElColor ElTooltip::contentForeground() const {
    if (m_effect.compare(QLatin1String("dark"), Qt::CaseInsensitive) == 0) {
        return color(QStringLiteral("BgBase"));
    }
    return color(QStringLiteral("TextRegular"));
}

QSize ElTooltip::bodySizeHint() const {
    const QFont font = makeFont(QStringLiteral("ElTooltipFontSize"));
    const QFontMetricsF metrics(font);
    const QStringList lines = m_tip.split(QLatin1Char('\n'));
    double width = 0;
    for (const QString& line : lines) {
        width = qMax(width, metrics.horizontalAdvance(line));
    }
    return QSize(qRound(width), qRound(metrics.height() * qMax(1, lines.size())));
}

QSize ElTooltip::sizeHint() const {
    const QSize body = bodySizeHint();
    const ElThickness pad = tokenThickness(paddingToken());
    const double arrow = m_showArrow
        ? scalar(this, QStringLiteral("ElPopupArrowSize"))
              + tokenNumber(QStringLiteral("ElPopupArrowStrokeThickness"))
        : 0.0;
    return QSize(qMax(1, qRound(body.width() + pad.left + pad.right + arrow * 2)),
                 qMax(1, qRound(body.height() + pad.top + pad.bottom + arrow * 2)));
}

void ElTooltip::paintBody(QPainter* painter, const QRectF& content) {
    const QFont font = makeFont(QStringLiteral("ElTooltipFontSize"));
    const QFontMetricsF metrics(font);
    const QStringList lines = m_tip.split(QLatin1Char('\n'));
    const ElColor fg = contentForeground();
    for (int i = 0; i < lines.size(); ++i) {
        drawText(painter, QRectF(content.left(), content.top() + i * metrics.height(),
                                 content.width(), metrics.height()),
                 lines.at(i), font, fg, int(Qt::AlignLeft | Qt::AlignVCenter), true);
    }
}

// ── ElPopover ──────────────────────────────────────────────────────────────
ElPopover::ElPopover(const QString& title, const QString& body, QWidget* parent)
    : ElOverlay(parent), m_title(title), m_body(body) {
    m_placement = ElOverlayPlacement::Bottom;
    m_showArrow = true;
    m_trigger = ElOverlayTrigger::Click;
    m_offset = qRound(scalar(this, QStringLiteral("ElPopoverOffset")));
}

void ElPopover::setTitle(const QString& title) {
    m_title = title;
    if (m_isOpen) { reposition(); update(); }
    updateGeometry();
}

void ElPopover::setBody(const QString& body) {
    m_body = body;
    if (m_isOpen) { reposition(); update(); }
    updateGeometry();
}

QSize ElPopover::bodySizeHint() const {
    const QFont titleFont = makePixelFont(tokenNumber(QStringLiteral("ElPopoverTitleFontSize")),
                                         qRound(scalar(this, QStringLiteral("ElPopoverTitleFontWeight"))));
    const QFont bodyFont = makePixelFont(tokenNumber(QStringLiteral("ElPopoverFontSize")));
    const QFontMetricsF tm(titleFont);
    const QFontMetricsF bm(bodyFont);
    const double gap = scalar(this, QStringLiteral("ElPopoverTitleGap"));
    const QStringList lines = m_body.split(QLatin1Char('\n'));
    double width = 0;
    for (const QString& line : lines) width = qMax(width, bm.horizontalAdvance(line));
    if (!m_title.isEmpty()) width = qMax(width, tm.horizontalAdvance(m_title));
    width = qMax(width, scalar(this, QStringLiteral("ElPopoverMinWidth")));
    double height = 0;
    if (!m_title.isEmpty()) height += tm.height() + gap;
    height += bm.height() * qMax(1, lines.size());
    return QSize(qRound(width), qRound(height));
}

void ElPopover::paintBody(QPainter* painter, const QRectF& content) {
    const QFont titleFont = makePixelFont(tokenNumber(QStringLiteral("ElPopoverTitleFontSize")),
                                         qRound(scalar(this, QStringLiteral("ElPopoverTitleFontWeight"))));
    const QFont bodyFont = makePixelFont(tokenNumber(QStringLiteral("ElPopoverFontSize")));
    const QFontMetricsF tm(titleFont);
    const QFontMetricsF bm(bodyFont);
    const double gap = scalar(this, QStringLiteral("ElPopoverTitleGap"));
    double y = content.top();
    if (!m_title.isEmpty()) {
        drawText(painter, QRectF(content.left(), y, content.width(), tm.height()), m_title,
                 titleFont, color(QStringLiteral("TextPrimary")),
                 int(Qt::AlignLeft | Qt::AlignVCenter), true);
        y += tm.height() + gap;
    }
    const QStringList lines = m_body.split(QLatin1Char('\n'));
    for (int i = 0; i < lines.size(); ++i) {
        drawText(painter, QRectF(content.left(), y + i * bm.height(), content.width(), bm.height()),
                 lines.at(i), bodyFont, color(QStringLiteral("TextRegular")),
                 int(Qt::AlignLeft | Qt::AlignVCenter), true);
    }
}

// ── ElDropdown ─────────────────────────────────────────────────────────────
ElDropdown::ElDropdown(const QStringList& items, QWidget* parent) : ElOverlay(parent) {
    m_placement = ElOverlayPlacement::BottomStart;
    m_showArrow = false;
    m_trigger = ElOverlayTrigger::Click;
    m_offset = qRound(scalar(this, QStringLiteral("ElDropdownOffset")));
    setItems(items);
}

void ElDropdown::setItems(const QStringList& items) {
    m_items.clear();
    for (const QString& item : items) {
        if (item == QLatin1String("-")) {
            ElDropdownItem divider;
            divider.divided = true;
            m_items.append(divider);
        } else {
            m_items.append(ElDropdownItem(item));
        }
    }
    if (m_isOpen) { reposition(); update(); }
    updateGeometry();
}

void ElDropdown::setItemList(const QList<ElDropdownItem>& items) {
    m_items = items;
    if (m_isOpen) { reposition(); update(); }
    updateGeometry();
}

QSize ElDropdown::bodySizeHint() const {
    const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElDropdownItemFontSize")));
    const ElThickness padding = tokenThickness(QStringLiteral("ElDropdownItemPadding"));
    const double height = tokenNumber(QStringLiteral("ElDropdownItemHeight"));
    const double dividerH = scalar(this, QStringLiteral("ElDropdownDividerHeight"))
        + scalar(this, QStringLiteral("ElDropdownDividerMargin")) * 2;
    double width = scalar(this, QStringLiteral("ElDropdownMenuMinWidth"));
    double totalH = 0;
    for (const ElDropdownItem& item : m_items) {
        if (item.divided) {
            totalH += dividerH;
        } else {
            width = qMax(width, padding.left + padding.right + textWidth(item.text, font) + 28);
            totalH += height;
        }
    }
    return QSize(qRound(width), qRound(totalH));
}

void ElDropdown::paintBody(QPainter* painter, const QRectF& content) {
    const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElDropdownItemFontSize")));
    const ElThickness padding = tokenThickness(QStringLiteral("ElDropdownItemPadding"));
    const double rowHeight = tokenNumber(QStringLiteral("ElDropdownItemHeight"));
    const double radius = tokenNumber(QStringLiteral("ElDropdownItemRadius"));
    const double dividerH = scalar(this, QStringLiteral("ElDropdownDividerHeight"));
    const double dividerMargin = scalar(this, QStringLiteral("ElDropdownDividerMargin"));
    double y = content.top();
    for (const ElDropdownItem& item : m_items) {
        if (item.divided) {
            y += dividerMargin;
            painter->fillRect(QRectF(content.left(), y, content.width(), dividerH),
                              color(QStringLiteral("BorderLighter")).toQColor());
            y += dividerH + dividerMargin;
            continue;
        }
        const QRectF row(content.left(), y, content.width(), rowHeight);
        if (!item.disabled && row.contains(mapFromGlobal(QCursor::pos()))) {
            paintBox(painter, row, color(QStringLiteral("FillLight")), kTransparent, 0, radius);
        }
        drawText(painter, QRectF(row.left() + padding.left, row.top(),
                                 row.width() - padding.left - padding.right, row.height()),
                 item.text, font,
                 item.disabled ? color(QStringLiteral("TextDisabled"))
                               : color(QStringLiteral("TextRegular")),
                 int(Qt::AlignLeft | Qt::AlignVCenter), true);
        y += rowHeight;
    }
}

QString ElDropdown::itemAt(const QPointF& pos) const {
    const QSize body = bodySizeHint();
    const QRectF full(rect());
    const ElThickness pad = tokenThickness(paddingToken());
    const QRectF content(full.left() + pad.left, full.top() + pad.top,
                         body.width(), body.height());
    const double rowHeight = tokenNumber(QStringLiteral("ElDropdownItemHeight"));
    const double dividerH = scalar(this, QStringLiteral("ElDropdownDividerHeight"));
    const double dividerMargin = scalar(this, QStringLiteral("ElDropdownDividerMargin"));
    double y = content.top();
    for (const ElDropdownItem& item : m_items) {
        if (item.divided) {
            y += dividerMargin + dividerH + dividerMargin;
            continue;
        }
        if (QRectF(content.left(), y, content.width(), rowHeight).contains(pos)) {
            return item.disabled ? QString() : item.command;
        }
        y += rowHeight;
    }
    return QString();
}

void ElDropdown::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        const QString command = itemAt(event->position());
        if (!command.isEmpty()) {
            emit this->command(command);
            closeOverlay();
        }
        event->accept();
        return;
    }
    ElOverlay::mouseReleaseEvent(event);
}

// ── ElPopconfirm ───────────────────────────────────────────────────────────
ElPopconfirm::ElPopconfirm(const QString& title, QWidget* parent)
    : ElOverlay(parent), m_title(title),
      m_confirmText(QStringLiteral("确定")), m_cancelText(QStringLiteral("取消")) {
    m_placement = ElOverlayPlacement::Top;
    m_showArrow = true;
    m_trigger = ElOverlayTrigger::Click;
    m_offset = qRound(scalar(this, QStringLiteral("ElPopoverOffset")));
}

void ElPopconfirm::setTitle(const QString& title) {
    m_title = title;
    if (m_isOpen) { reposition(); update(); }
    updateGeometry();
}

QSize ElPopconfirm::bodySizeHint() const {
    const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElPopoverFontSize")));
    const QFontMetricsF metrics(font);
    const double buttonH = tokenNumber(QStringLiteral("ElButtonHeightSmall"));
    const double buttonGap = scalar(this, QStringLiteral("ElPopconfirmButtonGap"));
    const double buttonGapInner = scalar(this, QStringLiteral("ElButtonIconGap"));
    const ElThickness buttonPad = tokenThickness(QStringLiteral("ElButtonPaddingSmall"));
    const double confirmW = buttonPad.left + buttonPad.right + textWidth(m_confirmText, font);
    const double cancelW = buttonPad.left + buttonPad.right + textWidth(m_cancelText, font);
    const double width = qMax(metrics.horizontalAdvance(m_title),
                              confirmW + cancelW + buttonGap + buttonGapInner) + 8;
    const double height = metrics.height() * 1.4 + tokenThickness(QStringLiteral("ElPopconfirmMessageGap")).bottom
        + buttonH;
    return QSize(qRound(qMax(width, 180.0)), qRound(height));
}

QRectF ElPopconfirm::cancelRect() const {
    const QSize body = bodySizeHint();
    const QRectF full(rect());
    const ElThickness pad = tokenThickness(paddingToken());
    const double buttonH = tokenNumber(QStringLiteral("ElButtonHeightSmall"));
    const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElButtonFontSizeSmall")));
    const ElThickness buttonPad = tokenThickness(QStringLiteral("ElButtonPaddingSmall"));
    const double confirmW = buttonPad.left + buttonPad.right + textWidth(m_confirmText, font);
    const double buttonGap = scalar(this, QStringLiteral("ElPopconfirmButtonGap"));
    const double right = full.left() + pad.left + body.width();
    const double bottom = full.top() + pad.top + body.height();
    return QRectF(right - confirmW - buttonGap - textWidth(m_cancelText, font) - buttonPad.left - buttonPad.right,
                  bottom - buttonH, textWidth(m_cancelText, font) + buttonPad.left + buttonPad.right, buttonH);
}

QRectF ElPopconfirm::confirmRect() const {
    const QSize body = bodySizeHint();
    const QRectF full(rect());
    const ElThickness pad = tokenThickness(paddingToken());
    const double buttonH = tokenNumber(QStringLiteral("ElButtonHeightSmall"));
    const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElButtonFontSizeSmall")));
    const ElThickness buttonPad = tokenThickness(QStringLiteral("ElButtonPaddingSmall"));
    const double confirmW = buttonPad.left + buttonPad.right + textWidth(m_confirmText, font);
    const double right = full.left() + pad.left + body.width();
    const double bottom = full.top() + pad.top + body.height();
    return QRectF(right - confirmW, bottom - buttonH, confirmW, buttonH);
}

void ElPopconfirm::paintBody(QPainter* painter, const QRectF& content) {
    const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElPopoverFontSize")));
    drawText(painter, QRectF(content.left(), content.top(), content.width(),
                             QFontMetricsF(font).height() * 1.4),
             m_title, font, color(QStringLiteral("TextPrimary")),
             int(Qt::AlignLeft | Qt::AlignVCenter), true);
    const double radius = tokenNumber(QStringLiteral("ElButtonRadius"));
    const double highlight = tokenNumber(QStringLiteral("ElHighlightOpacity"));
    paintSurface(painter, cancelRect(), color(QStringLiteral("BgBase")),
                 color(QStringLiteral("Border")),
                 tokenThickness(QStringLiteral("ElButtonBorderWidth")).left, radius,
                 tokenShadow(QStringLiteral("ElButtonShadow")), highlight);
    drawText(painter, cancelRect(), m_cancelText, font, color(QStringLiteral("TextRegular")),
             int(Qt::AlignCenter));
    paintSurface(painter, confirmRect(), color(QStringLiteral("Primary")), color(QStringLiteral("Primary")),
                 tokenThickness(QStringLiteral("ElButtonBorderWidth")).left, radius,
                 tokenShadow(QStringLiteral("ElButtonShadow")), highlight);
    drawText(painter, confirmRect(), m_confirmText, font, color(QStringLiteral("White")),
             int(Qt::AlignCenter));
}

void ElPopconfirm::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        if (confirmRect().contains(event->position())) {
            emit confirmed();
            closeOverlay();
            event->accept();
            return;
        }
        if (cancelRect().contains(event->position())) {
            emit cancelled();
            closeOverlay();
            event->accept();
            return;
        }
    }
    ElOverlay::mouseReleaseEvent(event);
}

} // namespace ElPlus
