#include "ElPlus/ElFeedback.h"
#include "ElPlus/ElIcons.h"
#include "ElPlus/ElInputs.h"
#include "ElPlus/ElPainting.h"

#include <QCursor>
#include <QFontMetricsF>
#include <QGuiApplication>
#include <QKeyEvent>
#include <QMouseEvent>
#include <QPainter>
#include <QPainterPath>
#include <QScreen>
#include <QTimer>
#include <cmath>

namespace ElPlus {

namespace {

double scalar(const ElWidget* w, const QString& key) {
    const ElTokenValue value = w->token(key);
    return value.kind == ElTokenKind::Number ? value.number
         : value.kind == ElTokenKind::Thickness ? value.thickness.left : 0.0;
}

double tokenScalar(const ElWidget* w, const QString& key) {
    const ElTokenValue value = w->token(key);
    if (value.kind == ElTokenKind::Number) return value.number;
    if (value.kind == ElTokenKind::Thickness) return value.thickness.left;
    return 0.0;
}

QString typeIcon(ElMessageType type) {
    switch (type) {
    case ElMessageType::Success: return QStringLiteral("success-filled");
    case ElMessageType::Warning: return QStringLiteral("warning-filled");
    case ElMessageType::Error: return QStringLiteral("circle-close-filled");
    case ElMessageType::Info:
    default: return QStringLiteral("info-filled");
    }
}

QString typeColorKey(ElMessageType type) {
    switch (type) {
    case ElMessageType::Success: return QStringLiteral("Success");
    case ElMessageType::Warning: return QStringLiteral("Warning");
    case ElMessageType::Error: return QStringLiteral("Danger");
    case ElMessageType::Info:
    default: return QStringLiteral("Info");
    }
}

QRect hostGlobalArea(QWidget* host) {
    QScreen* screen = nullptr;
    if (host != nullptr) {
        QWidget* win = host->window();
        if (win != nullptr) screen = QGuiApplication::screenAt(win->mapToGlobal(win->rect().center()));
    }
    if (screen == nullptr) screen = QGuiApplication::primaryScreen();
    return screen != nullptr ? screen->availableGeometry() : QRect(0, 0, 1280, 800);
}

void showHostOverlay(ElOverlay* overlay, QWidget* host) {
    QRect area;
    if (host != nullptr) {
        QWidget* win = host->window();
        if (win != nullptr) {
            area = QRect(win->mapToGlobal(QPoint(0, 0)), win->size());
        }
    }
    if (!area.isValid() || area.isEmpty()) area = hostGlobalArea(host);
    overlay->setGeometry(area);
    overlay->show();
    overlay->raise();
}

} // namespace

// ═══════════════════════════════════════════════════════════════════════════
// ElDialog
// ═══════════════════════════════════════════════════════════════════════════
ElDialog::ElDialog(const QString& title, QWidget* parent)
    : ElOverlay(parent), m_title(title) {
    m_width = scalar(this, QStringLiteral("ElDialogDefaultWidth"));
    setShowArrow(false);
    setPlacement(ElOverlayPlacement::ViewportCenter);
    setMouseTracking(true);
}

void ElDialog::setTitle(const QString& title) { m_title = title; update(); }
void ElDialog::setDialogWidth(double width) { m_width = qMax(160.0, width); updateGeometry(); update(); }
void ElDialog::setFullscreen(bool fullscreen) { m_fullscreen = fullscreen; syncContent(); update(); }
void ElDialog::setDraggable(bool draggable) { m_draggable = draggable; }
void ElDialog::setCloseOnClickModal(bool close) { m_closeOnClickModal = close; }
void ElDialog::setShowClose(bool show) { m_showClose = show; update(); }

void ElDialog::setContentWidget(QWidget* widget) {
    if (m_content == widget) return;
    if (m_content != nullptr) m_content->hide();
    m_content = widget;
    if (m_content != nullptr) {
        m_content->setParent(this);
        m_content->show();
    }
    syncContent();
    updateGeometry();
    update();
}

QRectF ElDialog::panelRect() const {
    const QRectF full(rect());
    if (m_fullscreen) return full;
    const ElThickness hPad = tokenThickness(QStringLiteral("ElDialogHeaderPadding"));
    const ElThickness bPad = tokenThickness(QStringLiteral("ElDialogBodyPadding"));
    const QFont titleFont = makePixelFont(scalar(this, QStringLiteral("ElDialogTitleFontSize")),
                                          qRound(scalar(this, QStringLiteral("ElDialogTitleFontWeight"))));
    const double closeSize = scalar(this, QStringLiteral("ElDialogCloseSize"));
    const double headerH = qMax(QFontMetricsF(titleFont).height(), closeSize) + hPad.top + hPad.bottom;
    const double minBodyH = tokenNumber(QStringLiteral("ElDialogMinBodyHeight"));
    const double contentMinH = tokenNumber(QStringLiteral("ElDialogContentMinHeight"));
    double bodyH = minBodyH;
    if (m_content != nullptr) bodyH = qMax(contentMinH, double(m_content->sizeHint().height()));
    const double w = qMin(m_width, qMax(tokenNumber(QStringLiteral("ElDialogMinWidth")),
                                        full.width() - tokenNumber(QStringLiteral("ElDialogViewportMargin"))));
    const double h = headerH + bodyH + bPad.top + bPad.bottom;
    const double x = (full.width() - w) / 2.0 + m_panelOffset.x();
    const double y = (full.height() - h) / 2.0 + m_panelOffset.y();
    return QRectF(x, y, w, h);
}

QRectF ElDialog::closeRect() const {
    if (!m_showClose) return QRectF();
    const QRectF panel = panelRect();
    const ElThickness hPad = tokenThickness(QStringLiteral("ElDialogHeaderPadding"));
    const ElThickness bPad = tokenThickness(QStringLiteral("ElDialogBodyPadding"));
    const double minBodyH = tokenNumber(QStringLiteral("ElDialogMinBodyHeight"));
    const double contentMinH = tokenNumber(QStringLiteral("ElDialogContentMinHeight"));
    const double headerH = panel.height()
        - (m_content != nullptr ? qMax(contentMinH, double(m_content->sizeHint().height())) : minBodyH)
        - bPad.top - bPad.bottom;
    const double size = scalar(this, QStringLiteral("ElDialogCloseSize"));
    return QRectF(panel.right() - hPad.right - size, panel.top() + (headerH - size) / 2.0, size, size);
}

void ElDialog::syncContent() {
    if (m_content == nullptr) return;
    const QRectF panel = panelRect();
    const ElThickness hPad = tokenThickness(QStringLiteral("ElDialogHeaderPadding"));
    const ElThickness bPad = tokenThickness(QStringLiteral("ElDialogBodyPadding"));
    const QFont titleFont = makePixelFont(scalar(this, QStringLiteral("ElDialogTitleFontSize")),
                                          qRound(scalar(this, QStringLiteral("ElDialogTitleFontWeight"))));
    const double closeSize = scalar(this, QStringLiteral("ElDialogCloseSize"));
    const double headerH = qMax(QFontMetricsF(titleFont).height(), closeSize) + hPad.top + hPad.bottom;
    const QRectF body(panel.left() + bPad.left, panel.top() + headerH + bPad.top,
                      panel.width() - bPad.left - bPad.right,
                      panel.height() - headerH - bPad.top - bPad.bottom);
    m_content->setGeometry(body.toRect());
}

QSize ElDialog::sizeHint() const {
    const ElThickness hPad = tokenThickness(QStringLiteral("ElDialogHeaderPadding"));
    const ElThickness bPad = tokenThickness(QStringLiteral("ElDialogBodyPadding"));
    const QFont titleFont = makePixelFont(scalar(this, QStringLiteral("ElDialogTitleFontSize")),
                                          qRound(scalar(this, QStringLiteral("ElDialogTitleFontWeight"))));
    const double headerH = qMax(QFontMetricsF(titleFont).height(), scalar(this, QStringLiteral("ElDialogCloseSize")))
                         + hPad.top + hPad.bottom;
    const double minBodyH = tokenNumber(QStringLiteral("ElDialogMinBodyHeight"));
    const double contentMinH = tokenNumber(QStringLiteral("ElDialogContentMinHeight"));
    double bodyH = minBodyH;
    if (m_content != nullptr) bodyH = qMax(contentMinH, double(m_content->sizeHint().height()));
    return QSize(qRound(qMin(m_width, 800.0)), qRound(headerH + bodyH + bPad.top + bPad.bottom));
}

void ElDialog::open(QWidget* host) {
    m_hostWindow = host != nullptr ? host->window() : nullptr;
    m_panelOffset = QPointF();
    if (m_isOpen) {
        raise();
        return;
    }
    showHostOverlay(this, host);
    syncContent();
    m_isOpen = true;
    ElOverlayManager::instance().registerOverlay(this);
    emit opened();
    update();
}

void ElDialog::paintContent(QPainter* painter) {
    const QRectF full(rect());
    painter->fillRect(full, color(QStringLiteral("Overlay")).toQColor());
    const QRectF panel = panelRect();
    const double radius = scalar(this, QStringLiteral("ElDialogRadius"));
    const double borderW = tokenThickness(QStringLiteral("ElDialogBorderWidth")).left;
    paintSurface(painter, panel, color(QStringLiteral("BgOverlay")), color(QStringLiteral("BorderLighter")),
                 borderW, radius, tokenShadow(QStringLiteral("ElDialogShadow")),
                 tokenNumber(QStringLiteral("ElHighlightSubtleOpacity")));
    const ElThickness hPad = tokenThickness(QStringLiteral("ElDialogHeaderPadding"));
    const QFont titleFont = makePixelFont(scalar(this, QStringLiteral("ElDialogTitleFontSize")),
                                          qRound(scalar(this, QStringLiteral("ElDialogTitleFontWeight"))));
    const double closeSize = scalar(this, QStringLiteral("ElDialogCloseSize"));
    const double headerH = (panel.height() - (m_content != nullptr
                                                 ? qMax(tokenNumber(QStringLiteral("ElDialogContentMinHeight")),
                                                        double(m_content->sizeHint().height()))
                                                 : tokenNumber(QStringLiteral("ElDialogMinBodyHeight")))
                            - tokenThickness(QStringLiteral("ElDialogBodyPadding")).top
                            - tokenThickness(QStringLiteral("ElDialogBodyPadding")).bottom);
    const double reserve = m_showClose ? closeSize + tokenThickness(QStringLiteral("ElDialogCloseGap")).left : 0.0;
    drawText(painter, QRectF(panel.left() + hPad.left, panel.top() + hPad.top,
                             qMax(0.0, panel.width() - hPad.left - hPad.right - reserve),
                             qMax(QFontMetricsF(titleFont).height(), headerH - hPad.top - hPad.bottom)),
             m_title, titleFont, color(QStringLiteral("TextPrimary")),
             int(Qt::AlignLeft | Qt::AlignVCenter), true);
    if (m_showClose) {
        ElIcons::paint(painter, closeRect(), QStringLiteral("close"), color(QStringLiteral("TextSecondary")));
    }
}

void ElDialog::mousePressEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        m_pressMoved = false;
        m_dragging = m_draggable && panelRect().contains(event->position());
        if (m_dragging) {
            m_dragStart = event->globalPosition() - m_panelOffset;
        }
    }
    ElOverlay::mousePressEvent(event);
}

void ElDialog::mouseMoveEvent(QMouseEvent* event) {
    if (m_dragging && (event->buttons() & Qt::LeftButton)) {
        m_panelOffset = event->globalPosition() - m_dragStart;
        m_pressMoved = true;
        syncContent();
        update();
    }
    ElOverlay::mouseMoveEvent(event);
}

void ElDialog::mouseReleaseEvent(QMouseEvent* event) {
    const bool wasDragging = m_dragging;
    m_dragging = false;
    if (event->button() == Qt::LeftButton && !m_pressMoved) {
        if (m_showClose && closeRect().adjusted(-4, -4, 4, 4).contains(event->position())) {
            closeOverlay();
            event->accept();
            return;
        }
        if (m_closeOnClickModal && !panelRect().contains(event->position())) {
            closeOverlay();
            event->accept();
            return;
        }
        if (wasDragging) {
            event->accept();
            return;
        }
    }
    ElOverlay::mouseReleaseEvent(event);
}

void ElDialog::keyPressEvent(QKeyEvent* event) {
    if (event->key() == Qt::Key_Escape) {
        closeOverlay();
        event->accept();
        return;
    }
    ElOverlay::keyPressEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElDrawer
// ═══════════════════════════════════════════════════════════════════════════
ElDrawer::ElDrawer(const QString& title, QWidget* parent)
    : ElOverlay(parent), m_title(title) {
    m_size = scalar(this, QStringLiteral("ElDrawerDefaultSize"));
    setShowArrow(false);
    setMouseTracking(true);
}

void ElDrawer::setTitle(const QString& title) { m_title = title; update(); }
void ElDrawer::setDirection(ElDrawerDirection direction) { m_direction = direction; syncContent(); update(); }
void ElDrawer::setDrawerSize(double size) { m_size = qMax(120.0, size); syncContent(); updateGeometry(); update(); }
void ElDrawer::setCloseOnClickModal(bool close) { m_closeOnClickModal = close; }
void ElDrawer::setShowClose(bool show) { m_showClose = show; update(); }

void ElDrawer::setContentWidget(QWidget* widget) {
    if (m_content == widget) return;
    if (m_content != nullptr) m_content->hide();
    m_content = widget;
    if (m_content != nullptr) {
        m_content->setParent(this);
        m_content->show();
    }
    syncContent();
    updateGeometry();
    update();
}

QRectF ElDrawer::panelRect() const {
    const QRectF full(rect());
    const double headerH = qMax(QFontMetricsF(makePixelFont(scalar(this, QStringLiteral("ElDrawerTitleFontSize")),
                                                            qRound(scalar(this, QStringLiteral("ElDrawerTitleFontWeight"))))).height(),
                                scalar(this, QStringLiteral("ElDrawerCloseSize")))
                         + tokenThickness(QStringLiteral("ElDrawerHeaderPadding")).top
                         + tokenThickness(QStringLiteral("ElDrawerHeaderPadding")).bottom;
    const double minBodyH = tokenNumber(QStringLiteral("ElDialogMinBodyHeight"));
    const double contentMinH = tokenNumber(QStringLiteral("ElDialogContentMinHeight"));
    double bodyH = minBodyH;
    if (m_content != nullptr) bodyH = qMax(contentMinH, double(m_content->sizeHint().height()));
    const double bodyFull = headerH + bodyH + tokenThickness(QStringLiteral("ElDrawerBodyPadding")).top
                          + tokenThickness(QStringLiteral("ElDrawerBodyPadding")).bottom;
    switch (m_direction) {
    case ElDrawerDirection::Left:
        return QRectF(0, 0, qMin(m_size, full.width()), full.height());
    case ElDrawerDirection::Right:
        return QRectF(full.width() - qMin(m_size, full.width()), 0, qMin(m_size, full.width()), full.height());
    case ElDrawerDirection::Top:
        return QRectF(0, 0, full.width(), qMin(m_size, bodyFull));
    case ElDrawerDirection::Bottom:
    default:
        return QRectF(0, full.height() - qMin(m_size, bodyFull), full.width(), qMin(m_size, bodyFull));
    }
}

QRectF ElDrawer::closeRect() const {
    if (!m_showClose) return QRectF();
    const QRectF panel = panelRect();
    const ElThickness hPad = tokenThickness(QStringLiteral("ElDrawerHeaderPadding"));
    const double closeSize = scalar(this, QStringLiteral("ElDrawerCloseSize"));
    const double headerH = qMax(QFontMetricsF(makePixelFont(scalar(this, QStringLiteral("ElDrawerTitleFontSize")))).height(),
                                closeSize) + hPad.top + hPad.bottom;
    return QRectF(panel.right() - hPad.right - closeSize, panel.top() + (headerH - closeSize) / 2.0,
                  closeSize, closeSize);
}

void ElDrawer::syncContent() {
    if (m_content == nullptr) return;
    const QRectF panel = panelRect();
    const ElThickness hPad = tokenThickness(QStringLiteral("ElDrawerHeaderPadding"));
    const ElThickness bPad = tokenThickness(QStringLiteral("ElDrawerBodyPadding"));
    const double headerH = qMax(QFontMetricsF(makePixelFont(scalar(this, QStringLiteral("ElDrawerTitleFontSize")),
                                                            qRound(scalar(this, QStringLiteral("ElDrawerTitleFontWeight"))))).height(),
                                scalar(this, QStringLiteral("ElDrawerCloseSize")))
                         + hPad.top + hPad.bottom;
    m_content->setGeometry(QRectF(panel.left() + bPad.left, panel.top() + headerH + bPad.top,
                                  panel.width() - bPad.left - bPad.right,
                                  panel.height() - headerH - bPad.top - bPad.bottom).toRect());
}

QSize ElDrawer::sizeHint() const {
    const QRectF panel = panelRect();
    return QSize(qRound(panel.width()), qRound(panel.height()));
}

void ElDrawer::open(QWidget* host) {
    m_hostWindow = host != nullptr ? host->window() : nullptr;
    if (m_isOpen) { raise(); return; }
    showHostOverlay(this, host);
    syncContent();
    m_isOpen = true;
    ElOverlayManager::instance().registerOverlay(this);
    emit opened();
    update();
}

void ElDrawer::paintContent(QPainter* painter) {
    const QRectF full(rect());
    painter->fillRect(full, color(QStringLiteral("Overlay")).toQColor());
    const QRectF panel = panelRect();
    const double radius = tokenNumber(QStringLiteral("ElDrawerRadius"));
    const double borderW = tokenThickness(QStringLiteral("ElPopupBorderWidth")).left;
    paintSurface(painter, panel, color(QStringLiteral("BgOverlay")), color(QStringLiteral("BorderLighter")),
                 borderW, radius, tokenShadow(QStringLiteral("ElDrawerShadow")),
                 tokenNumber(QStringLiteral("ElHighlightSubtleOpacity")));
    const ElThickness hPad = tokenThickness(QStringLiteral("ElDrawerHeaderPadding"));
    const QFont titleFont = makePixelFont(scalar(this, QStringLiteral("ElDrawerTitleFontSize")),
                                          qRound(scalar(this, QStringLiteral("ElDrawerTitleFontWeight"))));
    const double closeSize = scalar(this, QStringLiteral("ElDrawerCloseSize"));
    const double headerH = qMax(QFontMetricsF(titleFont).height(), closeSize) + hPad.top + hPad.bottom;
    const double reserve = m_showClose ? closeSize + tokenThickness(QStringLiteral("ElDrawerCloseGap")).left : 0.0;
    drawText(painter, QRectF(panel.left() + hPad.left, panel.top() + hPad.top,
                             qMax(0.0, panel.width() - hPad.left - hPad.right - reserve),
                             qMax(QFontMetricsF(titleFont).height(), headerH - hPad.top - hPad.bottom)),
             m_title, titleFont, color(QStringLiteral("TextPrimary")),
             int(Qt::AlignLeft | Qt::AlignVCenter), true);
    if (m_showClose) {
        ElIcons::paint(painter, closeRect(), QStringLiteral("close"), color(QStringLiteral("TextSecondary")));
    }
}

void ElDrawer::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        if (m_showClose && closeRect().adjusted(-4, -4, 4, 4).contains(event->position())) {
            closeOverlay();
            event->accept();
            return;
        }
        if (m_closeOnClickModal && !panelRect().contains(event->position())) {
            closeOverlay();
            event->accept();
            return;
        }
    }
    ElOverlay::mouseReleaseEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElMessage
// ═══════════════════════════════════════════════════════════════════════════
QList<QPointer<ElMessage>>& ElMessage::stack() {
    static QList<QPointer<ElMessage>> list;
    return list;
}

ElMessage::ElMessage(const QString& message, ElMessageType type, int duration, QWidget* parent)
    : ElOverlay(parent), m_message(message), m_type(type), m_duration(duration) {
    setShowArrow(false);
    m_timer = new QTimer(this);
    m_timer->setSingleShot(true);
    connect(m_timer, &QTimer::timeout, this, [this]() { closeOverlay(); });
    connect(this, &ElOverlay::closed, this, [this]() {
        stack().removeAll(QPointer<ElMessage>(this));
        relayoutStack();
    });
}

QSize ElMessage::sizeHint() const {
    const ElThickness pad = tokenThickness(QStringLiteral("ElMessagePadding"));
    const double iconSize = tokenNumber(QStringLiteral("ElMessageIconSize"));
    const double iconGap = tokenThickness(QStringLiteral("ElMessageIconGap")).left;
    const QFont font = makePixelFont(scalar(this, QStringLiteral("ElMessageFontSize")));
    const QFontMetricsF fm(font);
    const double closeSize = scalar(this, QStringLiteral("ElMessageCloseSize"));
    const double closeGap = tokenThickness(QStringLiteral("ElMessageCloseGap")).left;
    const double textW = fm.horizontalAdvance(m_message);
    const double minW = scalar(this, QStringLiteral("ElMessageMinWidth"));
    const double w = qMax(minW, pad.left + pad.right + iconSize + iconGap + textW
                                  + (m_showClose ? closeGap + closeSize : 0.0));
    const double h = pad.top + pad.bottom + qMax(iconSize, fm.height());
    return QSize(qRound(w), qRound(h));
}

QRectF ElMessage::closeRect() const {
    const ElThickness pad = tokenThickness(QStringLiteral("ElMessagePadding"));
    const double size = scalar(this, QStringLiteral("ElMessageCloseSize"));
    return QRectF(width() - pad.right - size, (height() - size) / 2.0, size, size);
}

void ElMessage::relayoutStack() {
    const double gap = tokenScalar(this, QStringLiteral("ElMessageGap"));
    const double offset = scalar(this, QStringLiteral("ElMessageOffset"));
    int index = 0;
    for (const QPointer<ElMessage>& pointer : stack()) {
        ElMessage* message = pointer.data();
        if (message == nullptr) continue;
        const QSize hint = message->sizeHint();
        const QRect area = hostGlobalArea(message->m_host);
        const int x = area.left() + (area.width() - hint.width()) / 2;
        const int y = area.top() + qRound(offset + index * (hint.height() + gap));
        message->resize(hint);
        message->move(x, y);
        ++index;
    }
}

void ElMessage::open(QWidget* host) {
    m_host = host;
    if (!stack().contains(this)) stack().append(this);
    relayoutStack();
    show();
    raise();
    m_isOpen = true;
    ElOverlayManager::instance().registerOverlay(this);
    if (m_duration > 0) m_timer->start(m_duration);
    update();
}

void ElMessage::paintContent(QPainter* painter) {
    const QRectF rect(0, 0, width(), height());
    const double radius = scalar(this, QStringLiteral("ElMessageRadius"));
    const double borderW = tokenThickness(QStringLiteral("ElMessageBorderWidth")).left;
    paintSurface(painter, rect, color(QStringLiteral("BgOverlay")), color(QStringLiteral("BorderLighter")),
                 borderW, radius, tokenShadow(QStringLiteral("ElMessageShadow")),
                 tokenNumber(QStringLiteral("ElHighlightSubtleOpacity")));
    const ElThickness pad = tokenThickness(QStringLiteral("ElMessagePadding"));
    const double iconSize = scalar(this, QStringLiteral("ElMessageIconSize"));
    const double iconGap = tokenThickness(QStringLiteral("ElMessageIconGap")).left;
    const QString accentKey = typeColorKey(m_type);
    ElIcons::paint(painter, QRectF(pad.left, (height() - iconSize) / 2.0, iconSize, iconSize),
                   typeIcon(m_type), color(accentKey));
    const QFont font = makePixelFont(scalar(this, QStringLiteral("ElMessageFontSize")));
    const double closeSize = scalar(this, QStringLiteral("ElMessageCloseSize"));
    const double closeGap = tokenThickness(QStringLiteral("ElMessageCloseGap")).left;
    const double textLeft = pad.left + iconSize + iconGap;
    const double textRight = width() - pad.right - (m_showClose ? closeSize + closeGap : 0.0);
    drawText(painter, QRectF(textLeft, 0, qMax(0.0, textRight - textLeft), height()),
             m_message, font, color(QStringLiteral("TextPrimary")),
             int(Qt::AlignLeft | Qt::AlignVCenter), true);
    if (m_showClose) {
        ElIcons::paint(painter, closeRect(), QStringLiteral("close"), color(QStringLiteral("TextPlaceholder")));
    }
}

void ElMessage::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        if (m_showClose && closeRect().adjusted(-4, -4, 4, 4).contains(event->position())) {
            closeOverlay();
            event->accept();
            return;
        }
        emit clicked();
        event->accept();
        return;
    }
    ElOverlay::mouseReleaseEvent(event);
}

ElMessage* ElMessage::success(const QString& message, int duration, QWidget* host) {
    auto* item = new ElMessage(message, ElMessageType::Success, duration, host);
    connect(item, &ElOverlay::closed, item, &QObject::deleteLater);
    item->open(host);
    return item;
}

ElMessage* ElMessage::warning(const QString& message, int duration, QWidget* host) {
    auto* item = new ElMessage(message, ElMessageType::Warning, duration, host);
    connect(item, &ElOverlay::closed, item, &QObject::deleteLater);
    item->open(host);
    return item;
}

ElMessage* ElMessage::info(const QString& message, int duration, QWidget* host) {
    auto* item = new ElMessage(message, ElMessageType::Info, duration, host);
    connect(item, &ElOverlay::closed, item, &QObject::deleteLater);
    item->open(host);
    return item;
}

ElMessage* ElMessage::error(const QString& message, int duration, QWidget* host) {
    auto* item = new ElMessage(message, ElMessageType::Error, duration, host);
    connect(item, &ElOverlay::closed, item, &QObject::deleteLater);
    item->open(host);
    return item;
}

void ElMessage::closeAll(QWidget* host) {
    const auto copy = stack();
    for (const QPointer<ElMessage>& pointer : copy) {
        if (pointer.isNull()) continue;
        if (host == nullptr || pointer->m_host == host) pointer->closeOverlay();
    }
}

// ═══════════════════════════════════════════════════════════════════════════
// ElNotification
// ═══════════════════════════════════════════════════════════════════════════
QList<QPointer<ElNotification>>& ElNotification::stack() {
    static QList<QPointer<ElNotification>> list;
    return list;
}

ElNotification::ElNotification(const QString& title, const QString& message, ElMessageType type,
                               int duration, QWidget* parent)
    : ElOverlay(parent), m_title(title), m_message(message), m_type(type), m_duration(duration) {
    setShowArrow(false);
    m_timer = new QTimer(this);
    m_timer->setSingleShot(true);
    connect(m_timer, &QTimer::timeout, this, [this]() { closeOverlay(); });
    connect(this, &ElOverlay::closed, this, [this]() {
        stack().removeAll(QPointer<ElNotification>(this));
        relayoutStack();
    });
}

void ElNotification::setPosition(ElNotificationPosition position) {
    m_position = position;
    relayoutStack();
    update();
}

QSize ElNotification::sizeHint() const {
    const ElThickness pad = tokenThickness(QStringLiteral("ElNotificationPadding"));
    const double iconSize = tokenNumber(QStringLiteral("ElNotificationIconSize"));
    const double iconGap = tokenThickness(QStringLiteral("ElNotificationIconGap")).left;
    const double closeSize = scalar(this, QStringLiteral("ElNotificationCloseSize"));
    const double closeGap = tokenThickness(QStringLiteral("ElNotificationCloseGap")).left;
    const double w = scalar(this, QStringLiteral("ElNotificationWidth"));
    const QFont titleFont = makePixelFont(scalar(this, QStringLiteral("ElNotificationTitleFontSize")),
                                          qRound(scalar(this, QStringLiteral("ElNotificationTitleFontWeight"))));
    const QFont msgFont = makePixelFont(scalar(this, QStringLiteral("ElNotificationFontSize")));
    const double textW = qMax(40.0, w - pad.left - pad.right - iconSize - iconGap
                                    - (m_showClose ? closeSize + closeGap : 0.0));
    double titleH = 0;
    if (!m_title.isEmpty()) {
        titleH = QFontMetricsF(titleFont).height();
        if (!m_message.isEmpty()) titleH += tokenThickness(QStringLiteral("ElNotificationTitleGap")).bottom;
    }
    double messageH = 0;
    if (!m_message.isEmpty()) {
        const QFontMetricsF fm(msgFont);
        messageH = fm.boundingRect(QRectF(0, 0, textW, 1000), Qt::TextWordWrap, m_message).height();
        messageH = qMax(messageH, fm.height());
    }
    const double contentH = qMax(iconSize, titleH + messageH);
    return QSize(qRound(w), qRound(qMax(56.0, pad.top + pad.bottom + contentH)));
}

QRectF ElNotification::closeRect() const {
    const ElThickness pad = tokenThickness(QStringLiteral("ElNotificationPadding"));
    const double size = scalar(this, QStringLiteral("ElNotificationCloseSize"));
    return QRectF(width() - pad.right - size, pad.top, size, size);
}

void ElNotification::relayoutStack() {
    const double gap = tokenScalar(this, QStringLiteral("ElNotificationGap"));
    const double offset = scalar(this, QStringLiteral("ElNotificationOffset"));
    const QList<ElNotificationPosition> positions = {
        ElNotificationPosition::TopRight, ElNotificationPosition::TopLeft,
        ElNotificationPosition::BottomRight, ElNotificationPosition::BottomLeft
    };
    for (ElNotificationPosition position : positions) {
        int index = 0;
        for (const QPointer<ElNotification>& pointer : stack()) {
            ElNotification* item = pointer.data();
            if (item == nullptr || item->m_position != position) continue;
            const QSize hint = item->sizeHint();
            const QRect area = hostGlobalArea(item->m_host);
            const bool right = position == ElNotificationPosition::TopRight
                            || position == ElNotificationPosition::BottomRight;
            const bool bottom = position == ElNotificationPosition::BottomRight
                             || position == ElNotificationPosition::BottomLeft;
            const int x = right ? area.right() + 1 - qRound(offset) - hint.width()
                                : area.left() + qRound(offset);
            const int y = bottom ? area.bottom() + 1 - qRound(offset) - hint.height() - qRound(index * (hint.height() + gap))
                                 : area.top() + qRound(offset + index * (hint.height() + gap));
            item->resize(hint);
            item->move(x, y);
            ++index;
        }
    }
}

void ElNotification::open(QWidget* host) {
    m_host = host;
    if (!stack().contains(this)) stack().append(this);
    relayoutStack();
    show();
    raise();
    m_isOpen = true;
    ElOverlayManager::instance().registerOverlay(this);
    if (m_duration > 0) m_timer->start(m_duration);
    update();
}

void ElNotification::paintContent(QPainter* painter) {
    const QRectF rect(0, 0, width(), height());
    const double radius = scalar(this, QStringLiteral("ElNotificationRadius"));
    const double borderW = tokenThickness(QStringLiteral("ElNotificationBorderWidth")).left;
    paintSurface(painter, rect, color(QStringLiteral("BgOverlay")), color(QStringLiteral("BorderLighter")),
                 borderW, radius, tokenShadow(QStringLiteral("ElNotificationShadow")),
                 tokenNumber(QStringLiteral("ElHighlightSubtleOpacity")));
    const ElThickness pad = tokenThickness(QStringLiteral("ElNotificationPadding"));
    const double iconSize = scalar(this, QStringLiteral("ElNotificationIconSize"));
    const double iconGap = tokenThickness(QStringLiteral("ElNotificationIconGap")).left;
    const double closeSize = scalar(this, QStringLiteral("ElNotificationCloseSize"));
    const double closeGap = tokenThickness(QStringLiteral("ElNotificationCloseGap")).left;
    ElIcons::paint(painter, QRectF(pad.left, pad.top, iconSize, iconSize), typeIcon(m_type),
                   color(typeColorKey(m_type)));
    const double textLeft = pad.left + iconSize + iconGap;
    const double textRight = width() - pad.right - (m_showClose ? closeSize + closeGap : 0.0);
    const double textW = qMax(0.0, textRight - textLeft);
    const QFont titleFont = makePixelFont(scalar(this, QStringLiteral("ElNotificationTitleFontSize")),
                                          qRound(scalar(this, QStringLiteral("ElNotificationTitleFontWeight"))));
    const QFont msgFont = makePixelFont(scalar(this, QStringLiteral("ElNotificationFontSize")));
    double y = pad.top;
    if (!m_title.isEmpty()) {
        const double titleH = QFontMetricsF(titleFont).height();
        drawText(painter, QRectF(textLeft, y, textW, titleH), m_title, titleFont,
                 color(QStringLiteral("TextPrimary")), int(Qt::AlignLeft | Qt::AlignVCenter), true);
        y += titleH;
        if (!m_message.isEmpty()) y += tokenThickness(QStringLiteral("ElNotificationTitleGap")).bottom;
    }
    if (!m_message.isEmpty()) {
        drawText(painter, QRectF(textLeft, y, textW, qMax(0.0, height() - pad.bottom - y)),
                 m_message, msgFont, color(QStringLiteral("TextSecondary")),
                 int(Qt::AlignLeft | Qt::AlignTop | Qt::TextWordWrap), false);
    }
    if (m_showClose) {
        ElIcons::paint(painter, closeRect(), QStringLiteral("close"), color(QStringLiteral("TextPlaceholder")));
    }
}

void ElNotification::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        if (m_showClose && closeRect().adjusted(-4, -4, 4, 4).contains(event->position())) {
            closeOverlay();
            event->accept();
            return;
        }
        emit clicked();
        event->accept();
        return;
    }
    ElOverlay::mouseReleaseEvent(event);
}

ElNotification* ElNotification::success(const QString& title, const QString& message, QWidget* host, int duration) {
    auto* item = new ElNotification(title, message, ElMessageType::Success, duration, host);
    connect(item, &ElOverlay::closed, item, &QObject::deleteLater);
    item->open(host);
    return item;
}

ElNotification* ElNotification::warning(const QString& title, const QString& message, QWidget* host, int duration) {
    auto* item = new ElNotification(title, message, ElMessageType::Warning, duration, host);
    connect(item, &ElOverlay::closed, item, &QObject::deleteLater);
    item->open(host);
    return item;
}

ElNotification* ElNotification::info(const QString& title, const QString& message, QWidget* host, int duration) {
    auto* item = new ElNotification(title, message, ElMessageType::Info, duration, host);
    connect(item, &ElOverlay::closed, item, &QObject::deleteLater);
    item->open(host);
    return item;
}

ElNotification* ElNotification::error(const QString& title, const QString& message, QWidget* host, int duration) {
    auto* item = new ElNotification(title, message, ElMessageType::Error, duration, host);
    connect(item, &ElOverlay::closed, item, &QObject::deleteLater);
    item->open(host);
    return item;
}

void ElNotification::closeAll(QWidget* host) {
    const auto copy = stack();
    for (const QPointer<ElNotification>& pointer : copy) {
        if (pointer.isNull()) continue;
        if (host == nullptr || pointer->m_host == host) pointer->closeOverlay();
    }
}

// ═══════════════════════════════════════════════════════════════════════════
// ElMessageBox
// ═══════════════════════════════════════════════════════════════════════════
ElMessageBox::ElMessageBox(const QString& title, const QString& message, ElMessageType type, QWidget* parent)
    : ElOverlay(parent), m_title(title), m_message(message), m_type(type) {
    m_width = scalar(this, QStringLiteral("ElMessageBoxWidth"));
    m_confirmText = localeText(QStringLiteral("el.common.confirm"), QStringLiteral("确定"));
    m_cancelText = localeText(QStringLiteral("el.common.cancel"), QStringLiteral("取消"));
    setShowArrow(false);
    setMouseTracking(true);
}

void ElMessageBox::setShowInput(bool show) {
    m_showInput = show;
    ensureInput();
    if (m_input != nullptr) m_input->setVisible(show);
    syncInput();
    updateGeometry();
    update();
}

void ElMessageBox::setInputPlaceholder(const QString& text) {
    m_inputPlaceholder = text;
    ensureInput();
    if (m_input != nullptr) m_input->setPlaceholder(text);
}

void ElMessageBox::ensureInput() {
    if (m_input != nullptr) return;
    m_input = new ElInput(QString(), this);
    m_input->setPlaceholder(m_inputPlaceholder);
    m_input->setVisible(m_showInput);
    connect(m_input, &ElInput::confirmed, this, [this]() { confirm(); });
}

QString ElMessageBox::inputValue() const {
    return m_input != nullptr ? m_input->text() : QString();
}

void ElMessageBox::setInputValue(const QString& value) {
    ensureInput();
    m_input->setText(value);
}

double ElMessageBox::bodyHeight() const {
    const ElThickness pad = tokenThickness(QStringLiteral("ElMessageBoxPadding"));
    const double innerW = qMax(80.0, m_width - pad.left - pad.right);
    const QFont titleFont = makePixelFont(scalar(this, QStringLiteral("ElMessageBoxTitleFontSize")),
                                          qRound(scalar(this, QStringLiteral("ElMessageBoxTitleFontWeight"))));
    const double titleH = qMax(QFontMetricsF(titleFont).height(), scalar(this, QStringLiteral("ElMessageBoxIconSize")));
    const QFont font = makePixelFont(scalar(this, QStringLiteral("ElMessageBoxFontSize")));
    const QFontMetricsF fm(font);
    const double messageH = fm.boundingRect(QRectF(0, 0, innerW, 1000), Qt::TextWordWrap, m_message).height();
    const double inputH = m_showInput
        ? tokenThickness(QStringLiteral("ElMessageBoxInputMargin")).top + 32.0 : 0.0;
    const double buttonH = scalar(this, QStringLiteral("ElButtonHeightDefault"));
    const double footerH = tokenThickness(QStringLiteral("ElMessageBoxFooterGap")).top + buttonH;
    return pad.top + pad.bottom + titleH + tokenThickness(QStringLiteral("ElMessageBoxTitleGap")).bottom
         + qMax(messageH, fm.height()) + inputH + footerH;
}

QRectF ElMessageBox::panelRect() const {
    const QRectF full(rect());
    const double w = qMin(m_width, qMax(240.0, full.width() - 48.0));
    const double h = bodyHeight();
    return QRectF((full.width() - w) / 2.0, (full.height() - h) / 2.0, w, h);
}

QRectF ElMessageBox::closeRect() const {
    if (!m_showClose) return QRectF();
    const QRectF panel = panelRect();
    const ElThickness pad = tokenThickness(QStringLiteral("ElMessageBoxPadding"));
    const double size = scalar(this, QStringLiteral("ElMessageBoxCloseSize"));
    const double titleH = qMax(QFontMetricsF(makePixelFont(scalar(this, QStringLiteral("ElMessageBoxTitleFontSize")))).height(),
                               scalar(this, QStringLiteral("ElMessageBoxIconSize")));
    return QRectF(panel.right() - pad.right - size, panel.top() + pad.top + (titleH - size) / 2.0, size, size);
}

QRectF ElMessageBox::confirmRect() const {
    const QRectF panel = panelRect();
    const ElThickness pad = tokenThickness(QStringLiteral("ElMessageBoxPadding"));
    const double btnH = scalar(this, QStringLiteral("ElButtonHeightDefault"));
    const ElThickness btnPad = tokenThickness(QStringLiteral("ElButtonPaddingDefault"));
    const QFont font = makePixelFont(scalar(this, QStringLiteral("ElMessageBoxFontSize")));
    const double w = qMax(72.0, QFontMetricsF(font).horizontalAdvance(m_confirmText) + btnPad.left + btnPad.right + 16.0);
    return QRectF(panel.right() - pad.right - w, panel.bottom() - pad.bottom - btnH, w, btnH);
}

QRectF ElMessageBox::cancelRect() const {
    if (!m_showCancel) return QRectF();
    const QRectF confirm = confirmRect();
    const double btnH = scalar(this, QStringLiteral("ElButtonHeightDefault"));
    const ElThickness btnPad = tokenThickness(QStringLiteral("ElButtonPaddingDefault"));
    const QFont font = makePixelFont(scalar(this, QStringLiteral("ElMessageBoxFontSize")));
    const double w = qMax(72.0, QFontMetricsF(font).horizontalAdvance(m_cancelText) + btnPad.left + btnPad.right + 16.0);
    return QRectF(confirm.left() - tokenThickness(QStringLiteral("ElMessageBoxButtonGap")).left - w,
                  confirm.top(), w, btnH);
}

void ElMessageBox::syncInput() {
    if (m_input == nullptr) return;
    const QRectF panel = panelRect();
    const ElThickness pad = tokenThickness(QStringLiteral("ElMessageBoxPadding"));
    const ElThickness titleGap = tokenThickness(QStringLiteral("ElMessageBoxTitleGap"));
    const QFont titleFont = makePixelFont(scalar(this, QStringLiteral("ElMessageBoxTitleFontSize")),
                                          qRound(scalar(this, QStringLiteral("ElMessageBoxTitleFontWeight"))));
    const double titleH = qMax(QFontMetricsF(titleFont).height(), scalar(this, QStringLiteral("ElMessageBoxIconSize")));
    const QFont font = makePixelFont(scalar(this, QStringLiteral("ElMessageBoxFontSize")));
    const double innerW = qMax(40.0, panel.width() - pad.left - pad.right);
    const double messageH = QFontMetricsF(font).boundingRect(QRectF(0, 0, innerW, 1000), Qt::TextWordWrap, m_message).height();
    const double y = panel.top() + pad.top + titleH + titleGap.bottom + qMax(messageH, QFontMetricsF(font).height())
                   + tokenThickness(QStringLiteral("ElMessageBoxInputMargin")).top;
    m_input->setGeometry(QRectF(panel.left() + pad.left, y, innerW, 32).toRect());
}

QSize ElMessageBox::sizeHint() const {
    return QSize(qRound(m_width), qRound(bodyHeight()));
}

void ElMessageBox::open(QWidget* host) {
    m_hostWindow = host != nullptr ? host->window() : nullptr;
    if (m_isOpen) { raise(); return; }
    showHostOverlay(this, host);
    syncInput();
    m_isOpen = true;
    ElOverlayManager::instance().registerOverlay(this);
    if (m_input != nullptr && m_showInput) m_input->show();
    update();
}

void ElMessageBox::paintContent(QPainter* painter) {
    const QRectF full(rect());
    painter->fillRect(full, color(QStringLiteral("Overlay")).toQColor());
    const QRectF panel = panelRect();
    const double radius = scalar(this, QStringLiteral("ElMessageBoxRadius"));
    paintSurface(painter, panel, color(QStringLiteral("BgOverlay")), color(QStringLiteral("BorderLighter")),
                 tokenThickness(QStringLiteral("ElPopupBorderWidth")).left, radius,
                 tokenShadow(QStringLiteral("ElDialogShadow")),
                 tokenNumber(QStringLiteral("ElHighlightSubtleOpacity")));
    const ElThickness pad = tokenThickness(QStringLiteral("ElMessageBoxPadding"));
    const double iconSize = scalar(this, QStringLiteral("ElMessageBoxIconSize"));
    const double iconGap = tokenThickness(QStringLiteral("ElMessageBoxIconGap")).right;
    const QFont titleFont = makePixelFont(scalar(this, QStringLiteral("ElMessageBoxTitleFontSize")),
                                          qRound(scalar(this, QStringLiteral("ElMessageBoxTitleFontWeight"))));
    const double titleH = qMax(QFontMetricsF(titleFont).height(), iconSize);
    ElIcons::paint(painter, QRectF(panel.left() + pad.left, panel.top() + pad.top + (titleH - iconSize) / 2.0,
                                   iconSize, iconSize),
                   typeIcon(m_type), color(typeColorKey(m_type)));
    const double closeSize = scalar(this, QStringLiteral("ElMessageBoxCloseSize"));
    const double closeReserve = m_showClose ? closeSize + tokenThickness(QStringLiteral("ElMessageBoxCloseGap")).left : 0.0;
    drawText(painter, QRectF(panel.left() + pad.left + iconSize + iconGap, panel.top() + pad.top,
                             qMax(0.0, panel.width() - pad.left - pad.right - iconSize - iconGap - closeReserve),
                             titleH),
             m_title, titleFont, color(QStringLiteral("TextPrimary")),
             int(Qt::AlignLeft | Qt::AlignVCenter), true);
    if (m_showClose) {
        ElIcons::paint(painter, closeRect(), QStringLiteral("close"), color(QStringLiteral("TextSecondary")));
    }
    const QFont font = makePixelFont(scalar(this, QStringLiteral("ElMessageBoxFontSize")));
    const double innerW = qMax(40.0, panel.width() - pad.left - pad.right);
    const double messageTop = panel.top() + pad.top + titleH + tokenThickness(QStringLiteral("ElMessageBoxTitleGap")).bottom;
    const double inputReserve = m_showInput
        ? tokenThickness(QStringLiteral("ElMessageBoxInputMargin")).top + 32.0 : 0.0;
    const double footerReserve = tokenThickness(QStringLiteral("ElMessageBoxFooterGap")).top
                               + scalar(this, QStringLiteral("ElButtonHeightDefault"));
    drawText(painter, QRectF(panel.left() + pad.left, messageTop, innerW,
                             qMax(0.0, panel.height() - pad.bottom - footerReserve - inputReserve - (messageTop - panel.top()))),
             m_message, font, color(QStringLiteral("TextRegular")),
             int(Qt::AlignLeft | Qt::AlignTop | Qt::TextWordWrap), false);

    const double btnRadius = tokenNumber(QStringLiteral("ElButtonRadius"));
    const QRectF confirm = confirmRect();
    paintSurface(painter, confirm, color(QStringLiteral("Primary")), color(QStringLiteral("Primary")),
                 tokenThickness(QStringLiteral("ElButtonBorderWidth")).left, btnRadius, ElShadow{}, 0.0);
    drawText(painter, confirm, m_confirmText, font, color(QStringLiteral("White")), int(Qt::AlignCenter));
    if (m_showCancel) {
        const QRectF cancel = cancelRect();
        paintSurface(painter, cancel, color(QStringLiteral("BgBase")), color(QStringLiteral("Border")),
                     tokenThickness(QStringLiteral("ElButtonBorderWidth")).left, btnRadius, ElShadow{}, 0.0);
        drawText(painter, cancel, m_cancelText, font, color(QStringLiteral("TextRegular")), int(Qt::AlignCenter));
    }
}

void ElMessageBox::confirm() {
    const QString value = m_showInput ? inputValue() : QString();
    emit confirmed(value);
    closeOverlay();
}

void ElMessageBox::cancel() {
    emit cancelled();
    closeOverlay();
}

void ElMessageBox::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        if (m_showClose && closeRect().adjusted(-4, -4, 4, 4).contains(event->position())) {
            cancel();
            event->accept();
            return;
        }
        if (confirmRect().contains(event->position())) {
            confirm();
            event->accept();
            return;
        }
        if (m_showCancel && cancelRect().contains(event->position())) {
            cancel();
            event->accept();
            return;
        }
        if (m_closeOnClickModal && !panelRect().contains(event->position())) {
            cancel();
            event->accept();
            return;
        }
    }
    ElOverlay::mouseReleaseEvent(event);
}

void ElMessageBox::keyPressEvent(QKeyEvent* event) {
    if (event->key() == Qt::Key_Escape) {
        cancel();
        event->accept();
        return;
    }
    if (event->key() == Qt::Key_Return || event->key() == Qt::Key_Enter) {
        confirm();
        event->accept();
        return;
    }
    ElOverlay::keyPressEvent(event);
}

ElMessageBox* ElMessageBox::showAlert(QWidget* host, const QString& title, const QString& message, ElMessageType type) {
    auto* box = new ElMessageBox(title, message, type, host);
    connect(box, &ElOverlay::closed, box, &QObject::deleteLater);
    box->open(host);
    return box;
}

ElMessageBox* ElMessageBox::showConfirm(QWidget* host, const QString& title, const QString& message, ElMessageType type) {
    auto* box = new ElMessageBox(title, message, type, host);
    box->setShowCancelButton(true);
    connect(box, &ElOverlay::closed, box, &QObject::deleteLater);
    box->open(host);
    return box;
}

// ═══════════════════════════════════════════════════════════════════════════
// ElLoading
// ═══════════════════════════════════════════════════════════════════════════
QList<QPointer<ElLoading>>& ElLoading::instances() {
    static QList<QPointer<ElLoading>> list;
    return list;
}

ElLoading::ElLoading(QWidget* target, const QString& text)
    : ElOverlay(target != nullptr ? target->window() : nullptr), m_target(target), m_text(text) {
    setShowArrow(false);
    m_timer = new QTimer(this);
    m_timer->setInterval(50);
    connect(m_timer, &QTimer::timeout, this, [this]() {
        m_angle = std::fmod(m_angle + 30.0, 360.0);
        update();
    });
    connect(this, &ElOverlay::closed, this, [this]() {
        m_timer->stop();
        instances().removeAll(QPointer<ElLoading>(this));
    });
}

void ElLoading::open() {
    if (m_target.isNull()) return;
    const QPoint topLeft = m_target->mapToGlobal(QPoint(0, 0));
    const QSize targetSize = m_target->size();
    resize(qMax(1, targetSize.width()), qMax(1, targetSize.height()));
    move(topLeft);
    m_timer->start();
    show();
    raise();
    m_isOpen = true;
    ElOverlayManager::instance().registerOverlay(this);
    update();
}

void ElLoading::closeLoading() {
    m_timer->stop();
    closeOverlay();
}

QSize ElLoading::sizeHint() const {
    if (!m_target.isNull()) return m_target->size();
    return QSize(160, 120);
}

void ElLoading::paintContent(QPainter* painter) {
    const QRectF rect(0, 0, width(), height());
    const double radius = tokenNumber(QStringLiteral("ElCornerRadiusBase"));
    paintBox(painter, rect, color(QStringLiteral("Mask")), color(QStringLiteral("Mask")), 0, radius);
    const ElThickness pad = tokenThickness(QStringLiteral("ElLoadingPadding"));
    const double iconSize = scalar(this, QStringLiteral("ElLoadingIconSize"));
    const QFont font = makePixelFont(scalar(this, QStringLiteral("ElLoadingFontSize")));
    const double textH = m_text.isEmpty() ? 0.0
        : tokenThickness(QStringLiteral("ElLoadingTextGap")).top + QFontMetricsF(font).height();
    const double totalH = iconSize + textH;
    const double top = qMax(pad.top, (height() - totalH) / 2.0);
    const QRectF spinnerRect((width() - iconSize) / 2.0, top, iconSize, iconSize);
    painter->save();
    painter->setRenderHint(QPainter::Antialiasing, true);
    QPen track(color(QStringLiteral("BorderLighter")).toQColor());
    track.setWidthF(3.0);
    track.setCapStyle(Qt::RoundCap);
    painter->setPen(track);
    painter->setBrush(Qt::NoBrush);
    painter->drawArc(spinnerRect.adjusted(1.5, 1.5, -1.5, -1.5), 0, 360 * 16);
    QPen pen(color(QStringLiteral("Primary")).toQColor());
    pen.setWidthF(3.0);
    pen.setCapStyle(Qt::RoundCap);
    painter->setPen(pen);
    painter->drawArc(spinnerRect.adjusted(1.5, 1.5, -1.5, -1.5), int(-m_angle * 16), 270 * 16);
    painter->restore();
    if (!m_text.isEmpty()) {
        drawText(painter, QRectF(pad.left, top + iconSize + tokenThickness(QStringLiteral("ElLoadingTextGap")).top,
                                 qMax(0.0, width() - pad.left - pad.right), QFontMetricsF(font).height()),
                 m_text, font, color(QStringLiteral("TextRegular")), int(Qt::AlignCenter), true);
    }
}

ElLoading* ElLoading::showFor(QWidget* target, const QString& text) {
    if (target == nullptr) return nullptr;
    for (const QPointer<ElLoading>& pointer : instances()) {
        if (!pointer.isNull() && pointer->m_target == target) {
            if (!text.isEmpty()) pointer->setText(text);
            if (!pointer->isOpen()) pointer->open();
            return pointer.data();
        }
    }
    auto* loading = new ElLoading(target, text);
    connect(loading, &ElOverlay::closed, loading, &QObject::deleteLater);
    instances().append(loading);
    loading->open();
    return loading;
}

void ElLoading::hideFor(QWidget* target) {
    const auto copy = instances();
    for (const QPointer<ElLoading>& pointer : copy) {
        if (!pointer.isNull() && pointer->m_target == target) pointer->closeLoading();
    }
}

void ElLoading::closeAll() {
    const auto copy = instances();
    for (const QPointer<ElLoading>& pointer : copy) {
        if (!pointer.isNull()) pointer->closeLoading();
    }
}

} // namespace ElPlus
