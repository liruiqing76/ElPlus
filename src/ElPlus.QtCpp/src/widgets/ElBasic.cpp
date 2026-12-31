#include "ElPlus/ElBasic.h"
#include "ElPlus/ElIcons.h"

#include <QBoxLayout>
#include <QClipboard>
#include <QFontMetricsF>
#include <QGuiApplication>
#include <QKeyEvent>
#include <QMouseEvent>
#include <QPainter>
#include <QPainterPath>
#include <QTimer>
#include <cmath>

namespace ElPlus {

namespace {

const ElColor kTransparent(0, 0, 0, 0);

double scalarToken(const ElWidget* widget, const QString& key) {
    const ElTokenValue value = widget->token(key);
    if (value.kind == ElTokenKind::Number) {
        return value.number;
    }
    if (value.kind == ElTokenKind::Thickness) {
        return value.thickness.left;
    }
    return 0.0;
}

bool isCjk(QChar ch) {
    const ushort code = ch.unicode();
    return (code >= 0x2E80 && code <= 0x9FFF) || (code >= 0xF900 && code <= 0xFAFF);
}

struct TypeSurface {
    ElColor bg;
    ElColor border;
    ElColor fg;
};

TypeSurface buttonSurface(const ElWidget* w, ElButtonType type, bool plain, bool hover,
                          bool pressed) {
    const QString prefix = semanticToken(type);
    if (prefix.isEmpty()) {
        if (hover) {
            return {w->color(QStringLiteral("PrimaryLight9")),
                    w->color(QStringLiteral("PrimaryLight7")),
                    w->color(QStringLiteral("Primary"))};
        }
        if (pressed) {
            return {w->color(QStringLiteral("PrimaryLight9")),
                    w->color(QStringLiteral("PrimaryDark2")),
                    w->color(QStringLiteral("PrimaryDark2"))};
        }
        return {w->color(QStringLiteral("BgBase")), w->color(QStringLiteral("Border")),
                w->color(QStringLiteral("TextRegular"))};
    }
    if (plain) {
        if (pressed) {
            return {w->color(prefix + QStringLiteral("Dark2")),
                    w->color(prefix + QStringLiteral("Dark2")), w->color(QStringLiteral("White"))};
        }
        if (hover) {
            return {w->color(prefix), w->color(prefix), w->color(QStringLiteral("White"))};
        }
        return {w->color(prefix + QStringLiteral("Light9")),
                w->color(prefix + QStringLiteral("Light5")), w->color(prefix)};
    }
    if (pressed) {
        return {w->color(prefix + QStringLiteral("Dark2")),
                w->color(prefix + QStringLiteral("Dark2")), w->color(QStringLiteral("White"))};
    }
    if (hover) {
        return {w->color(prefix + QStringLiteral("Light3")),
                w->color(prefix + QStringLiteral("Light3")), w->color(QStringLiteral("White"))};
    }
    return {w->color(prefix), w->color(prefix), w->color(QStringLiteral("White"))};
}

} // namespace

// ═══════════════════════════════════════════════════════════════════════════
// ElButton
// ═══════════════════════════════════════════════════════════════════════════
ElButton::ElButton(const QString& text, QWidget* parent) : ElWidget(parent), m_text(text) {
    setFocusPolicy(Qt::TabFocus);
    m_spinTimer = new QTimer(this);
    m_spinTimer->setInterval(16);
    connect(m_spinTimer, &QTimer::timeout, this, &ElButton::tickSpin);
    setCursor(Qt::PointingHandCursor);
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Fixed);
}

void ElButton::setText(const QString& text) {
    m_text = text;
    updateGeometry();
    update();
}

void ElButton::setButtonType(ElButtonType type) { m_type = type; update(); }
void ElButton::setPlain(bool plain) { m_plain = plain; update(); }
void ElButton::setRound(bool round) { m_round = round; update(); }
void ElButton::setCircle(bool circle) { m_circle = circle; updateGeometry(); update(); }

void ElButton::setLoading(bool loading) {
    if (m_loading == loading) {
        return;
    }
    m_loading = loading;
    if (loading) {
        m_spinTimer->start();
    } else {
        m_spinTimer->stop();
        m_angle = 0;
    }
    setCursor(loading || !isEnabled() ? Qt::ArrowCursor : Qt::PointingHandCursor);
    updateGeometry();
    update();
}

void ElButton::setTextButton(bool textButton) { m_textButton = textButton; update(); }
void ElButton::setIcon(const QString& icon) { m_icon = icon; updateGeometry(); update(); }
void ElButton::setAutoInsertSpace(bool autoInsertSpace) {
    m_autoInsertSpace = autoInsertSpace;
    updateGeometry();
    update();
}

QString ElButton::displayText() const {
    if (m_autoInsertSpace && m_text.size() == 2 && isCjk(m_text.at(0)) && isCjk(m_text.at(1))) {
        return QStringLiteral("%1 %2").arg(m_text.at(0)).arg(m_text.at(1));
    }
    return m_text;
}

void ElButton::tickSpin() {
    const double duration = qMax(1.0, tokenNumber(QStringLiteral("ElIconSpinDuration")));
    m_angle = std::fmod(m_angle + 360.0 * 16.0 / duration, 360.0);
    update();
}

QSize ElButton::sizeHint() const {
    const QString suffix = sizeSuffix();
    const double height = tokenNumber(QStringLiteral("ElButtonHeight%1").arg(suffix));
    if (m_circle) {
        const int side = qMax(1, qRound(height));
        return QSize(side, side);
    }
    const ElThickness padding = tokenThickness(QStringLiteral("ElButtonPadding%1").arg(suffix));
    const int weight = qRound(scalarToken(this, QStringLiteral("ElButtonFontWeight")));
    const QFont font = makeFont(QStringLiteral("ElButtonFontSize%1").arg(suffix), weight);
    double width = padding.left + padding.right + textWidth(displayText(), font);
    if (m_loading || !m_icon.isEmpty()) {
        const double iconSize = font.pixelSize();
        const double gap = !m_icon.isEmpty() && !m_loading
            ? tokenThickness(QStringLiteral("ElButtonIconGap")).right : 0.0;
        width += iconSize + gap;
    }
    return QSize(qMax(1, qRound(width)), qMax(1, qRound(height)));
}

void ElButton::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect()).adjusted(0.5, 0.5, -0.5, -0.5);
    const QString suffix = sizeSuffix();
    const bool disabled = !isEnabled();
    const bool hover = m_hovered && !disabled && !m_loading;
    const bool pressed = m_pressed && !disabled && !m_loading;
    const double radius = m_circle
        ? tokenNumber(QStringLiteral("ElButtonRadiusCircle"))
        : (m_round ? tokenNumber(QStringLiteral("ElButtonRadiusRound"))
                   : tokenNumber(QStringLiteral("ElButtonRadius")));
    const double borderWidth = tokenThickness(QStringLiteral("ElButtonBorderWidth")).left;
    const double highlight = tokenNumber(QStringLiteral("ElHighlightOpacity"));

    TypeSurface surface = buttonSurface(this, m_type, m_plain, hover, pressed);
    if (disabled) {
        surface = {color(QStringLiteral("DisabledBg")), color(QStringLiteral("DisabledBorder")),
                   color(QStringLiteral("DisabledText"))};
    }
    if (m_textButton && !disabled) {
        const QString prefix = semanticToken(m_type);
        surface = {hover ? color(QStringLiteral("FillLight")) : kTransparent, kTransparent,
                   prefix.isEmpty() ? color(QStringLiteral("TextRegular"))
                                    : (hover ? color(prefix + QStringLiteral("Light3")) : color(prefix))};
    }

    ElShadow shadow;
    bool withShadow = !disabled && !m_textButton;
    if (withShadow) {
        shadow = pressed ? tokenShadow(QStringLiteral("ElButtonShadowActive"))
                         : (hover ? tokenShadow(QStringLiteral("ElButtonShadowHover"))
                                  : tokenShadow(QStringLiteral("ElButtonShadow")));
    }
    paintSurface(painter, rect, surface.bg, surface.border, borderWidth, radius, shadow,
                 (disabled || m_textButton) ? 0.0 : highlight, pressed);

    const int weight = qRound(scalarToken(this, QStringLiteral("ElButtonFontWeight")));
    const QFont font = makeFont(QStringLiteral("ElButtonFontSize%1").arg(suffix), weight);
    const double iconSize = font.pixelSize();
    const bool hasVisualIcon = m_loading || !m_icon.isEmpty();

    if (m_circle) {
        const QRectF centerRect = rect.center().isNull()
            ? rect : QRectF(rect.center().x() - iconSize / 2.0, rect.center().y() - iconSize / 2.0,
                            iconSize, iconSize);
        if (m_loading) {
            painter->save();
            painter->translate(centerRect.center());
            painter->rotate(m_angle);
            QPen pen(surface.fg.toQColor());
            pen.setWidthF(qMax(1.5, iconSize / 8.0));
            pen.setCapStyle(Qt::RoundCap);
            painter->setPen(pen);
            painter->setBrush(Qt::NoBrush);
            const double r = iconSize / 2.0 - 1;
            painter->drawArc(QRectF(-r, -r, 2 * r, 2 * r), 0, 270 * 16);
            painter->restore();
        } else if (!m_icon.isEmpty()) {
            ElIcons::paint(painter, centerRect, m_icon, surface.fg);
        }
        return;
    }

    double contentWidth = textWidth(displayText(), font);
    if (hasVisualIcon) {
        contentWidth += iconSize;
        if (!displayText().isEmpty()) {
            contentWidth += tokenThickness(QStringLiteral("ElButtonIconGap")).right;
        }
    }
    const QRectF content = QRectF(rect.center().x() - contentWidth / 2.0,
                                  rect.top(), contentWidth, rect.height());
    double x = content.left();
    if (hasVisualIcon) {
        const QRectF iconRect(x, content.center().y() - iconSize / 2.0, iconSize, iconSize);
        if (m_loading) {
            painter->save();
            painter->translate(iconRect.center());
            painter->rotate(m_angle);
            QPen pen(surface.fg.toQColor());
            pen.setWidthF(qMax(1.5, iconSize / 8.0));
            pen.setCapStyle(Qt::RoundCap);
            painter->setPen(pen);
            painter->setBrush(Qt::NoBrush);
            const double r = iconSize / 2.0 - 1;
            painter->drawArc(QRectF(-r, -r, 2 * r, 2 * r), 0, 270 * 16);
            painter->restore();
        } else {
            ElIcons::paint(painter, iconRect, m_icon, surface.fg);
        }
        x += iconSize;
        if (!displayText().isEmpty()) {
            x += tokenThickness(QStringLiteral("ElButtonIconGap")).right;
        }
    }
    if (!displayText().isEmpty()) {
        drawText(painter, QRectF(x, rect.top(), rect.right() - x, rect.height()), displayText(),
                 font, surface.fg, int(Qt::AlignLeft | Qt::AlignVCenter));
    }
    paintFocusRing(painter, rect, radius);
}

void ElButton::mousePressEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && isEnabled() && !m_loading) {
        m_pressed = true;
        update();
        event->accept();
        return;
    }
    event->accept();
}

void ElButton::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        const bool wasPressed = m_pressed;
        m_pressed = false;
        update();
        if (wasPressed && isEnabled() && !m_loading && rect().contains(event->position().toPoint())) {
            emit clicked();
        }
        event->accept();
        return;
    }
    ElWidget::mouseReleaseEvent(event);
}

void ElButton::keyPressEvent(QKeyEvent* event) {
    if ((event->key() == Qt::Key_Space || event->key() == Qt::Key_Return
         || event->key() == Qt::Key_Enter) && isEnabled() && !m_loading) {
        emit clicked();
        event->accept();
        return;
    }
    ElWidget::keyPressEvent(event);
}

void ElButton::enterEvent(QEnterEvent* event) {
    ElWidget::enterEvent(event);
    setCursor(m_loading || !isEnabled() ? Qt::ArrowCursor : Qt::PointingHandCursor);
}

void ElButton::leaveEvent(QEvent* event) {
    m_pressed = false;
    ElWidget::leaveEvent(event);
}

void ElButton::changeEvent(QEvent* event) {
    ElWidget::changeEvent(event);
    setCursor(m_loading || !isEnabled() ? Qt::ArrowCursor : Qt::PointingHandCursor);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElButtonGroup
// ═══════════════════════════════════════════════════════════════════════════
ElButtonGroup::ElButtonGroup(QWidget* parent) : ElWidget(parent) {
    auto* layout = new QHBoxLayout(this);
    layout->setContentsMargins(0, 0, 0, 0);
    layout->setSpacing(0);
    m_layout = layout;
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Fixed);
}

ElButton* ElButtonGroup::addButton(ElButton* button) {
    if (button == nullptr) {
        return nullptr;
    }
    m_layout->addWidget(button);
    updateGeometry();
    return button;
}

QList<ElButton*> ElButtonGroup::buttons() const {
    return findChildren<ElButton*>(QString(), Qt::FindDirectChildrenOnly);
}

QSize ElButtonGroup::sizeHint() const {
    const QSize layoutHint = m_layout != nullptr ? m_layout->sizeHint() : QSize();
    return layoutHint.isValid() ? layoutHint : QSize(0, 0);
}

void ElButtonGroup::paintContent(QPainter* painter) { Q_UNUSED(painter); }

// ═══════════════════════════════════════════════════════════════════════════
// ElIcon
// ═══════════════════════════════════════════════════════════════════════════
ElIcon::ElIcon(const QString& name, QWidget* parent) : ElWidget(parent) {
    if (!name.isEmpty()) {
        m_name = ElIcons::canonicalName(name);
    }
    m_timer = new QTimer(this);
    m_timer->setInterval(16);
    connect(m_timer, &QTimer::timeout, this, &ElIcon::tick);
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Fixed);
}

void ElIcon::setName(const QString& name) {
    m_name = name.isEmpty() ? QString() : ElIcons::canonicalName(name);
    updateGeometry();
    update();
}

void ElIcon::setSpin(bool spin) {
    m_spin = spin;
    syncTimer();
    update();
}

void ElIcon::syncTimer() {
    if (m_spin && isVisible()) {
        if (!m_timer->isActive()) {
            m_timer->start();
        }
    } else {
        m_timer->stop();
        m_angle = 0;
    }
}

void ElIcon::showEvent(QShowEvent* event) { ElWidget::showEvent(event); syncTimer(); }
void ElIcon::hideEvent(QHideEvent* event) { ElWidget::hideEvent(event); m_timer->stop(); }

void ElIcon::tick() {
    const double duration = qMax(1.0, tokenNumber(QStringLiteral("ElIconSpinDuration")));
    m_angle = std::fmod(m_angle + 360.0 * 16.0 / duration, 360.0);
    update();
}

double ElIcon::effectiveIconSize() const {
    if (m_iconSize > 0) {
        return m_iconSize;
    }
    return tokenNumber(QStringLiteral("ElIconSize%1").arg(sizeVariant()));
}

QSize ElIcon::sizeHint() const {
    const int side = qMax(1, qRound(effectiveIconSize()));
    return QSize(side, side);
}

void ElIcon::paintContent(QPainter* painter) {
    if (m_name.isEmpty()) {
        return;
    }
    const double size = effectiveIconSize();
    ElColor fg = m_color.has_value() ? *m_color : color(QStringLiteral("TextRegular"));
    if (!isEnabled()) {
        fg = color(QStringLiteral("TextDisabled"));
    }
    QRectF target(0, 0, size, size);
    target.moveCenter(QRectF(rect()).center());
    if (m_spin && m_angle != 0) {
        painter->save();
        painter->translate(target.center());
        painter->rotate(m_angle);
        ElIcons::paint(painter, QRectF(-size / 2.0, -size / 2.0, size, size), m_name, fg);
        painter->restore();
    } else {
        ElIcons::paint(painter, target, m_name, fg);
    }
}

// ═══════════════════════════════════════════════════════════════════════════
// ElText
// ═══════════════════════════════════════════════════════════════════════════
ElText::ElText(const QString& text, QWidget* parent) : ElWidget(parent), m_text(text) {
    setSizePolicy(QSizePolicy::Preferred, QSizePolicy::Fixed);
    m_copyTimer = new QTimer(this);
    m_copyTimer->setSingleShot(true);
    m_copyTimer->setInterval(1200);
    connect(m_copyTimer, &QTimer::timeout, this, [this]() {
        m_copiedRecently = false;
        update();
    });
}

void ElText::setText(const QString& text) { m_text = text; updateGeometry(); update(); }
void ElText::setTextType(std::optional<ElTextType> type) { m_type = type; update(); }
void ElText::setBold(bool bold) { m_bold = bold; updateGeometry(); update(); }
void ElText::setItalic(bool italic) { m_italic = italic; updateGeometry(); update(); }
void ElText::setUnderline(bool underline) { m_underline = underline; updateGeometry(); update(); }
void ElText::setTruncated(bool truncated) { m_truncated = truncated; updateGeometry(); update(); }
void ElText::setCopyable(bool copyable) {
    m_copyable = copyable;
    setCursor(copyable ? Qt::PointingHandCursor : Qt::ArrowCursor);
    updateGeometry();
    update();
}

void ElText::copy() {
    if (QClipboard* clipboard = QGuiApplication::clipboard()) {
        clipboard->setText(m_text);
    }
    m_copiedRecently = true;
    m_copyTimer->start();
    emit copied();
    update();
}

QRectF ElText::copyIconRect() const {
    const QFont font = makeFont(QStringLiteral("ElTextFontSize%1").arg(sizeVariant()),
                                m_bold ? 700 : 400);
    const double iconSize = font.pixelSize();
    return QRectF(width() - iconSize - 2, (height() - iconSize) / 2.0, iconSize, iconSize);
}

QSize ElText::sizeHint() const {
    const QFont font = makeFont(QStringLiteral("ElTextFontSize%1").arg(sizeVariant()),
                                m_bold ? 700 : 400, m_italic, m_underline);
    const QFontMetricsF metrics(font);
    double width = metrics.horizontalAdvance(m_text);
    if (m_copyable) {
        width += font.pixelSize() + 4;
    }
    return QSize(qMax(1, qRound(width) + 2), qMax(1, qRound(metrics.height())));
}

void ElText::paintContent(QPainter* painter) {
    const QFont font = makeFont(QStringLiteral("ElTextFontSize%1").arg(sizeVariant()),
                                m_bold ? 700 : 400, m_italic, m_underline);
    ElColor fg = color(QStringLiteral("TextRegular"));
    if (!isEnabled()) {
        fg = color(QStringLiteral("TextDisabled"));
    } else if (m_type.has_value()) {
        fg = color(semanticToken(*m_type));
    }
    QRectF target = QRectF(rect());
    if (m_copyable) {
        m_copyRect = copyIconRect();
        target.setWidth(qMax(0.0, m_copyRect.left() - 4));
        ElIcons::paint(painter, m_copyRect, m_copiedRecently ? QStringLiteral("check")
                                                             : QStringLiteral("copy-document"),
                       m_copiedRecently ? color(QStringLiteral("Success")) : fg);
    }
    drawText(painter, target, m_text, font, fg, int(Qt::AlignLeft | Qt::AlignVCenter),
             m_truncated);
}

void ElText::mouseReleaseEvent(QMouseEvent* event) {
    if (m_copyable && event->button() == Qt::LeftButton && m_copyRect.contains(event->position())) {
        copy();
        event->accept();
        return;
    }
    ElWidget::mouseReleaseEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElTitle / ElParagraph / ElLink / ElDivider
// ═══════════════════════════════════════════════════════════════════════════
ElTitle::ElTitle(const QString& text, int level, QWidget* parent)
    : ElWidget(parent), m_text(text), m_level(qBound(1, level, 6)) {
    setSizePolicy(QSizePolicy::Preferred, QSizePolicy::Fixed);
}

void ElTitle::setText(const QString& text) { m_text = text; updateGeometry(); update(); }
void ElTitle::setLevel(int level) {
    m_level = qBound(1, level, 6);
    updateGeometry();
    update();
}

QSize ElTitle::sizeHint() const {
    const QFont font = makeFont(QStringLiteral("ElTitleFontSize%1").arg(m_level),
                                qRound(scalarToken(this, QStringLiteral("ElTitleFontWeight"))), false, false, false);
    const QFontMetricsF metrics(font);
    return QSize(qMax(1, qRound(metrics.horizontalAdvance(m_text))), qMax(1, qRound(metrics.height())));
}

void ElTitle::paintContent(QPainter* painter) {
    const QFont font = makeFont(QStringLiteral("ElTitleFontSize%1").arg(m_level),
                                qRound(scalarToken(this, QStringLiteral("ElTitleFontWeight"))));
    drawText(painter, QRectF(rect()), m_text, font, color(QStringLiteral("TextPrimary")),
             int(Qt::AlignLeft | Qt::AlignVCenter), true);
}

ElParagraph::ElParagraph(const QString& text, QWidget* parent) : ElWidget(parent), m_text(text) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Preferred);
}

void ElParagraph::setText(const QString& text) { m_text = text; updateGeometry(); update(); }
void ElParagraph::setTextType(std::optional<ElTextType> type) { m_type = type; update(); }

QSize ElParagraph::sizeHint() const {
    const QFont font = makeFont(QStringLiteral("ElParagraphFontSize%1").arg(sizeVariant()));
    const QFontMetricsF metrics(font);
    return QSize(qMax(1, qRound(metrics.horizontalAdvance(m_text))), qMax(1, qRound(metrics.height())));
}

void ElParagraph::paintContent(QPainter* painter) {
    const QFont font = makeFont(QStringLiteral("ElParagraphFontSize%1").arg(sizeVariant()));
    ElColor fg = color(QStringLiteral("TextRegular"));
    if (!isEnabled()) {
        fg = color(QStringLiteral("TextDisabled"));
    } else if (m_type.has_value()) {
        fg = color(semanticToken(*m_type));
    }
    drawText(painter, QRectF(rect()), m_text, font, fg, int(Qt::AlignLeft | Qt::AlignVCenter), true);
}

ElLink::ElLink(const QString& text, const QString& href, QWidget* parent)
    : ElWidget(parent), m_text(text), m_href(href) {
    setCursor(Qt::PointingHandCursor);
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Fixed);
}

void ElLink::setText(const QString& text) { m_text = text; updateGeometry(); update(); }
void ElLink::setLinkType(ElLinkType type) { m_type = type; update(); }

void ElLink::setUnderline(bool underline) {
    m_underline = underline;
    updateGeometry();
    update();
}

QSize ElLink::sizeHint() const {
    const QFont font = makeFont(QStringLiteral("ElLinkFontSize%1").arg(sizeVariant()),
                                qRound(scalarToken(this, QStringLiteral("ElLinkFontWeight"))));
    const QFontMetricsF metrics(font);
    return QSize(qMax(1, qRound(metrics.horizontalAdvance(m_text)) + 2),
                 qMax(1, qRound(metrics.height()) + 3));
}

void ElLink::paintContent(QPainter* painter) {
    const QFont font = makeFont(QStringLiteral("ElLinkFontSize%1").arg(sizeVariant()),
                                qRound(scalarToken(this, QStringLiteral("ElLinkFontWeight"))));
    const QString prefix = semanticToken(m_type);
    ElColor fg = prefix.isEmpty() ? color(QStringLiteral("TextRegular")) : color(prefix);
    if (!isEnabled()) {
        fg = color(QStringLiteral("TextDisabled"));
    } else if (m_hovered) {
        fg = prefix.isEmpty() ? color(QStringLiteral("Primary")) : color(prefix + QStringLiteral("Light3"));
    }
    const QRectF rect = QRectF(this->rect());
    drawText(painter, rect, m_text, font, fg, int(Qt::AlignLeft | Qt::AlignVCenter), true);
    if (m_underline || m_hovered) {
        const double lineHeight = scalarToken(this, QStringLiteral("ElLinkUnderlineHeight"));
        const double margin = scalarToken(this, QStringLiteral("ElLinkUnderlineMargin"));
        const double lineY = rect.bottom() - lineHeight - margin;
        const double width = qMin(rect.width(), textWidth(m_text, font));
        painter->fillRect(QRectF(rect.left(), lineY, width, lineHeight), fg.toQColor());
    }
}

void ElLink::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && isEnabled()
        && rect().contains(event->position().toPoint())) {
        emit clicked();
        event->accept();
        return;
    }
    ElWidget::mouseReleaseEvent(event);
}

void ElLink::enterEvent(QEnterEvent* event) {
    ElWidget::enterEvent(event);
    setCursor(isEnabled() ? Qt::PointingHandCursor : Qt::ArrowCursor);
}

void ElLink::leaveEvent(QEvent* event) { ElWidget::leaveEvent(event); }

ElDivider::ElDivider(const QString& content, QWidget* parent)
    : ElWidget(parent), m_content(content) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Fixed);
}

void ElDivider::setContent(const QString& content) { m_content = content; updateGeometry(); update(); }
void ElDivider::setDirection(ElDirection direction) {
    m_direction = direction;
    updateGeometry();
    update();
}
void ElDivider::setContentPosition(ElContentPosition position) { m_position = position; update(); }

QSize ElDivider::sizeHint() const {
    if (m_direction == ElDirection::Vertical) {
        const double width = scalarToken(this, QStringLiteral("ElDividerVerticalWidth"));
        return QSize(qMax(1, qRound(width)), 24);
    }
    const double thickness = tokenNumber(QStringLiteral("ElDividerBorderWidth"));
    if (m_content.isEmpty()) {
        return QSize(200, qMax(1, qRound(thickness)));
    }
    const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElDividerFontSize")));
    const QFontMetricsF metrics(font);
    return QSize(200, qMax(1, qRound(metrics.height() + 4)));
}

void ElDivider::paintContent(QPainter* painter) {
    const ElColor lineColor = color(QStringLiteral("BorderLighter"));
    const double thickness = tokenNumber(QStringLiteral("ElDividerBorderWidth"));
    const QRectF rect = QRectF(this->rect());
    if (m_direction == ElDirection::Vertical) {
        const ElThickness margin = tokenThickness(QStringLiteral("ElDividerVerticalMargin"));
        const double x = rect.center().x();
        painter->fillRect(QRectF(x - thickness / 2.0, rect.top() + margin.top,
                                 thickness, qMax(0.0, rect.height() - margin.top - margin.bottom)),
                          lineColor.toQColor());
        return;
    }
    const ElThickness margin = tokenThickness(QStringLiteral("ElDividerHorizontalMargin"));
    const double y = rect.center().y();
    if (m_content.isEmpty()) {
        painter->fillRect(QRectF(rect.left() + margin.left, y - thickness / 2.0,
                                 qMax(0.0, rect.width() - margin.left - margin.right), thickness),
                          lineColor.toQColor());
        return;
    }
    const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElDividerFontSize")));
    const double textW = textWidth(m_content, font);
    const double gap = tokenThickness(QStringLiteral("ElDividerContentPadding")).left;
    double leftEnd = rect.left() + margin.left;
    double rightStart = rect.right() - margin.right;
    double textLeft = rect.center().x() - textW / 2.0;
    if (m_position == ElContentPosition::Left) {
        textLeft = leftEnd + gap;
    } else if (m_position == ElContentPosition::Right) {
        textLeft = rightStart - gap - textW;
    }
    const QRectF textRect(textLeft, rect.top(), textW + 2, rect.height());
    if (m_position != ElContentPosition::Left) {
        painter->fillRect(QRectF(leftEnd, y - thickness / 2.0, qMax(0.0, textRect.left() - gap - leftEnd),
                                 thickness), lineColor.toQColor());
    }
    if (m_position != ElContentPosition::Right) {
        const double start = textRect.right() + gap;
        painter->fillRect(QRectF(start, y - thickness / 2.0, qMax(0.0, rightStart - start), thickness),
                          lineColor.toQColor());
    }
    drawText(painter, textRect, m_content, font, color(QStringLiteral("TextRegular")),
             int(Qt::AlignCenter));
}

// ═══════════════════════════════════════════════════════════════════════════
// ElSpace
// ═══════════════════════════════════════════════════════════════════════════
ElSpace::ElSpace(QWidget* parent) : ElWidget(parent) {
    setSizePolicy(QSizePolicy::Preferred, QSizePolicy::Preferred);
}

QWidget* ElSpace::add(QWidget* widget) {
    if (widget == nullptr) {
        return nullptr;
    }
    widget->setParent(this);
    widget->show();
    relayout();
    return widget;
}

void ElSpace::addStretch(int stretch) { m_stretchCount += qMax(0, stretch); }

void ElSpace::setWrap(bool wrap) { m_wrap = wrap; relayout(); }

QList<QWidget*> ElSpace::widgets() const {
    QList<QWidget*> result;
    for (QObject* child : children()) {
        if (auto* widget = qobject_cast<QWidget*>(child)) {
            if (!widget->isWindow()) {
                result.append(widget);
            }
        }
    }
    return result;
}

double ElSpace::gap() const {
    const QString key = QStringLiteral("ElSpaceGap%1").arg(sizeVariant());
    return scalarToken(this, key);
}

QSize ElSpace::sizeHint() const {
    const QList<QWidget*> items = widgets();
    if (items.isEmpty()) {
        return QSize(0, 0);
    }
    const double spacing = gap();
    const double available = width() > 0 ? width() : 9999;
    double x = 0, y = 0, rowHeight = 0, maxWidth = 0;
    for (QWidget* item : items) {
        const QSize hint = item->sizeHint();
        if (m_wrap && x > 0 && x + hint.width() > available) {
            maxWidth = qMax(maxWidth, x - spacing);
            x = 0;
            y += rowHeight + spacing;
            rowHeight = 0;
        }
        x += hint.width() + spacing;
        rowHeight = qMax(rowHeight, double(hint.height()));
    }
    maxWidth = qMax(maxWidth, x - spacing);
    const double height = y + rowHeight;
    return QSize(qMax(0, qRound(maxWidth)), qMax(0, qRound(height)));
}

void ElSpace::relayout() {
    const QList<QWidget*> items = widgets();
    if (items.isEmpty()) {
        return;
    }
    const double spacing = gap();
    const double available = width() > 0 ? width() : 9999;
    double x = 0, y = 0, rowHeight = 0;
    for (QWidget* item : items) {
        const QSize hint = item->sizeHint();
        const int w = hint.width();
        const int h = hint.height();
        if (m_wrap && x > 0 && x + w > available) {
            x = 0;
            y += rowHeight + spacing;
            rowHeight = 0;
        }
        item->setGeometry(qRound(x), qRound(y), w, h);
        x += w + spacing;
        rowHeight = qMax(rowHeight, double(h));
    }
    if (height() < qRound(y + rowHeight)) {
        updateGeometry();
    }
}

void ElSpace::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    relayout();
}

void ElSpace::childEvent(QChildEvent* event) {
    QWidget::childEvent(event);
    if (event->type() == QEvent::ChildAdded && event->child()->isWidgetType()) {
        relayout();
    }
}

void ElSpace::paintContent(QPainter* painter) { Q_UNUSED(painter); }

// ═══════════════════════════════════════════════════════════════════════════
// ElStatistic
// ═══════════════════════════════════════════════════════════════════════════
ElStatistic::ElStatistic(double value, int precision, QWidget* parent)
    : ElWidget(parent), m_value(value), m_precision(qMax(0, precision)) {}

void ElStatistic::setValue(double value) { m_value = value; update(); }
void ElStatistic::setPrecision(int precision) { m_precision = qMax(0, precision); updateGeometry(); update(); }
void ElStatistic::setTitle(const QString& title) { m_title = title; updateGeometry(); update(); }
void ElStatistic::setPrefix(const QString& prefix) { m_prefix = prefix; updateGeometry(); update(); }
void ElStatistic::setSuffix(const QString& suffix) { m_suffix = suffix; updateGeometry(); update(); }

QString ElStatistic::displayValue() const {
    return QString::number(m_value, 'f', m_precision);
}

QSize ElStatistic::sizeHint() const {
    const QFont valueFont = makePixelFont(tokenNumber(QStringLiteral("ElStatisticValueFontSize")),
                                         qRound(scalarToken(this, QStringLiteral("ElStatisticFontWeight"))));
    const QFont titleFont = makePixelFont(tokenNumber(QStringLiteral("ElStatisticTitleFontSize")));
    const QFontMetricsF valueMetrics(valueFont);
    const QFontMetricsF titleMetrics(titleFont);
    const QString valueText = m_prefix + displayValue() + m_suffix;
    double width = valueMetrics.horizontalAdvance(valueText);
    if (!m_title.isEmpty()) {
        width = qMax(width, titleMetrics.horizontalAdvance(m_title));
    }
    const double titleGap = scalarToken(this, QStringLiteral("ElStatisticTitleGap"));
    const double height = valueMetrics.height() + (m_title.isEmpty() ? 0 : titleMetrics.height() + titleGap);
    return QSize(qMax(1, qRound(width)), qMax(1, qRound(height)));
}

void ElStatistic::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const int weight = qRound(scalarToken(this, QStringLiteral("ElStatisticFontWeight")));
    const QFont valueFont = makePixelFont(tokenNumber(QStringLiteral("ElStatisticValueFontSize")), weight);
    const QFont titleFont = makePixelFont(tokenNumber(QStringLiteral("ElStatisticTitleFontSize")));
    const QFontMetricsF valueMetrics(valueFont);
    const QFontMetricsF titleMetrics(titleFont);
    const double titleGap = scalarToken(this, QStringLiteral("ElStatisticTitleGap"));
    double y = rect.top();
    if (!m_title.isEmpty()) {
        drawText(painter, QRectF(rect.left(), y, rect.width(), titleMetrics.height()), m_title,
                 titleFont, color(QStringLiteral("TextSecondary")));
        y += titleMetrics.height() + titleGap;
    }
    const QFont prefixFont = makePixelFont(tokenNumber(QStringLiteral("ElStatisticSuffixFontSize")), weight);
    const QFont suffixFont = makePixelFont(tokenNumber(QStringLiteral("ElStatisticSuffixFontSize")), weight);
    double x = rect.left();
    const ElColor valueColor = color(QStringLiteral("TextPrimary"));
    if (!m_prefix.isEmpty()) {
        const double w = textWidth(m_prefix, prefixFont);
        drawText(painter, QRectF(x, y + valueMetrics.ascent() - QFontMetricsF(prefixFont).ascent(),
                                 w + 2, valueMetrics.height()),
                 m_prefix, prefixFont, valueColor);
        x += w + scalarToken(this, QStringLiteral("ElStatisticPrefixGap"));
    }
    const QString valueText = displayValue();
    const double valueW = textWidth(valueText, valueFont);
    drawText(painter, QRectF(x, y, valueW + 2, valueMetrics.height()), valueText, valueFont, valueColor);
    x += valueW;
    if (!m_suffix.isEmpty()) {
        x += scalarToken(this, QStringLiteral("ElStatisticSuffixGap"));
        drawText(painter, QRectF(x, y + valueMetrics.ascent() - QFontMetricsF(suffixFont).ascent(),
                                 rect.right() - x, valueMetrics.height()),
                 m_suffix, suffixFont, color(QStringLiteral("TextRegular")));
    }
}

// ═══════════════════════════════════════════════════════════════════════════
// ElTag
// ═══════════════════════════════════════════════════════════════════════════
ElTag::ElTag(const QString& text, ElTagType type, QWidget* parent)
    : ElWidget(parent), m_text(text), m_type(type) {
    setCursor(Qt::PointingHandCursor);
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Fixed);
}

void ElTag::setText(const QString& text) { m_text = text; updateGeometry(); update(); }
void ElTag::setTagType(ElTagType type) { m_type = type; update(); }
void ElTag::setEffect(ElTagEffect effect) { m_effect = effect; update(); }
void ElTag::setClosable(bool closable) { m_closable = closable; updateGeometry(); update(); }
void ElTag::setRound(bool round) { m_round = round; update(); }
void ElTag::setHit(bool hit) { m_hit = hit; update(); }

double ElTag::closeBoxSize() const {
    return tokenNumber(QStringLiteral("ElTagCloseBoxSize%1").arg(sizeVariant()));
}

QSize ElTag::sizeHint() const {
    const QString suffix = sizeVariant();
    const double height = tokenNumber(QStringLiteral("ElTagHeight%1").arg(suffix));
    const ElThickness padding = tokenThickness(
        m_closable ? QStringLiteral("ElTagClosablePadding%1").arg(suffix)
                   : QStringLiteral("ElTagPadding%1").arg(suffix));
    const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElTagFontSize")));
    double width = padding.left + padding.right + textWidth(m_text, font);
    if (m_closable) {
        width += tokenThickness(QStringLiteral("ElTagCloseGap%1").arg(suffix)).left + closeBoxSize();
    }
    return QSize(qMax(1, qRound(width)), qMax(1, qRound(height)));
}

QRectF ElTag::closeRect() const {
    const QString suffix = sizeVariant();
    const ElThickness padding = tokenThickness(QStringLiteral("ElTagClosablePadding%1").arg(suffix));
    const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElTagFontSize")));
    const double textW = textWidth(m_text, font);
    const double gap = tokenThickness(QStringLiteral("ElTagCloseGap%1").arg(suffix)).left;
    const double box = closeBoxSize();
    const double x = padding.left + textW + gap;
    return QRectF(x, (height() - box) / 2.0, box, box);
}

void ElTag::paintContent(QPainter* painter) {
    const QString suffix = sizeVariant();
    const QString prefix = semanticToken(m_type);
    ElColor bg, border, fg;
    if (m_effect == ElTagEffect::Dark) {
        bg = color(prefix);
        border = bg;
        fg = color(QStringLiteral("White"));
    } else if (m_effect == ElTagEffect::Plain) {
        bg = color(QStringLiteral("BgBase"));
        border = color(prefix + QStringLiteral("Light5"));
        fg = color(prefix);
    } else {
        bg = color(prefix + QStringLiteral("Light9"));
        border = color(prefix + QStringLiteral("Light8"));
        fg = color(prefix);
    }
    if (m_hit && m_hovered && isEnabled()) {
        border = fg;
    }
    if (!isEnabled()) {
        bg = color(QStringLiteral("DisabledBg"));
        border = color(QStringLiteral("DisabledBorder"));
        fg = color(QStringLiteral("DisabledText"));
    }
    const double radius = tokenNumber(m_round ? QStringLiteral("ElTagRadiusRound")
                                              : QStringLiteral("ElTagRadius"));
    const double borderWidth = tokenThickness(QStringLiteral("ElTagBorderWidth")).left;
    paintBox(painter, QRectF(rect()), bg, border, borderWidth, radius);

    const ElThickness padding = tokenThickness(
        m_closable ? QStringLiteral("ElTagClosablePadding%1").arg(suffix)
                   : QStringLiteral("ElTagPadding%1").arg(suffix));
    const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElTagFontSize")));
    const double x = padding.left;
    drawText(painter, QRectF(x, 0, textWidth(m_text, font) + 2, height()), m_text, font, fg,
             int(Qt::AlignLeft | Qt::AlignVCenter));
    if (m_closable) {
        const QRectF box = closeRect();
        const double iconSize = tokenNumber(QStringLiteral("ElTagCloseIconSize%1").arg(suffix));
        const QPointF center = box.center();
        const double half = iconSize / 2.0;
        QPen pen(fg.toQColor());
        pen.setWidthF(1.4);
        pen.setCapStyle(Qt::RoundCap);
        painter->save();
        painter->setPen(pen);
        painter->setClipRect(box);
        painter->drawLine(QPointF(center.x() - half, center.y() - half),
                          QPointF(center.x() + half, center.y() + half));
        painter->drawLine(QPointF(center.x() + half, center.y() - half),
                          QPointF(center.x() - half, center.y() + half));
        painter->restore();
    }
}

void ElTag::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && isEnabled()
        && rect().contains(event->position().toPoint())) {
        if (m_closable && closeRect().contains(event->position())) {
            emit closed();
        } else {
            emit clicked();
        }
        event->accept();
        return;
    }
    ElWidget::mouseReleaseEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElBadge
// ═══════════════════════════════════════════════════════════════════════════
ElBadge::ElBadge(const QString& value, QWidget* parent) : ElWidget(parent), m_value(value) {
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Fixed);
}

void ElBadge::setContent(QWidget* content) {
    if (m_content != nullptr) {
        m_content->setParent(nullptr);
    }
    m_content = content;
    if (content != nullptr) {
        content->setParent(this);
        content->show();
        resizeEvent(nullptr);
    }
    updateGeometry();
    update();
}

void ElBadge::setValue(const QString& value) { m_value = value; updateGeometry(); update(); }
void ElBadge::setValue(int value) { m_value = QString::number(value); updateGeometry(); update(); }
void ElBadge::setDot(bool dot) { m_dot = dot; updateGeometry(); update(); }
void ElBadge::setHidden(bool hidden) { m_hidden = hidden; update(); }
void ElBadge::setBadgeType(ElBadgeType type) { m_type = type; update(); }

QString ElBadge::displayValue() const {
    if (m_dot || m_hidden) {
        return QString();
    }
    if (m_value.isEmpty()) {
        return QString();
    }
    bool ok = false;
    const int numeric = m_value.toInt(&ok);
    if (ok) {
        if (numeric == 0 && !m_showZero) {
            return QString();
        }
        if (numeric > m_maxValue) {
            return QStringLiteral("%1+").arg(m_maxValue);
        }
    }
    return m_value;
}

QSize ElBadge::sizeHint() const {
    const double margin = scalarToken(this, QStringLiteral("ElBadgeOverlayMargin"));
    if (m_content != nullptr) {
        const QSize child = m_content->sizeHint();
        return QSize(child.width() + qRound(margin), child.height() + qRound(margin));
    }
    if (m_dot) {
        const int dot = qRound(tokenNumber(QStringLiteral("ElBadgeDotSize")));
        return QSize(dot, dot);
    }
    const QString text = displayValue();
    if (text.isEmpty()) {
        return QSize(0, 0);
    }
    const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElBadgeFontSize")));
    const ElThickness padding = tokenThickness(QStringLiteral("ElBadgePadding"));
    const double height = tokenNumber(QStringLiteral("ElBadgeHeight"));
    const double width = qMax(tokenNumber(QStringLiteral("ElBadgeMinWidth")),
                              padding.left + padding.right + textWidth(text, font));
    return QSize(qRound(width), qRound(height));
}

void ElBadge::resizeEvent(QResizeEvent* event) {
    if (event != nullptr) {
        ElWidget::resizeEvent(event);
    }
    if (m_content != nullptr) {
        const QSize hint = m_content->sizeHint();
        m_content->setGeometry(0, 0, qMin(hint.width(), width()), qMin(hint.height(), height()));
    }
}

void ElBadge::paintContent(QPainter* painter) {
    if (m_hidden) {
        return;
    }
    const double margin = scalarToken(this, QStringLiteral("ElBadgeOverlayMargin"));
    const double baseHeight = m_dot ? tokenNumber(QStringLiteral("ElBadgeDotSize"))
                                    : tokenNumber(QStringLiteral("ElBadgeHeight"));
    const QString text = displayValue();
    if (!m_dot && text.isEmpty()) {
        return;
    }
    QFont font = makePixelFont(tokenNumber(QStringLiteral("ElBadgeFontSize")));
    const ElThickness padding = tokenThickness(QStringLiteral("ElBadgePadding"));
    double badgeW = m_dot ? baseHeight
                          : qMax(tokenNumber(QStringLiteral("ElBadgeMinWidth")),
                                 padding.left + padding.right + textWidth(text, font));
    double badgeH = baseHeight;
    double x, y;
    if (m_content != nullptr) {
        const QRect geom = m_content->geometry();
        x = geom.right() - badgeW / 2.0;
        y = geom.top() - badgeH / 2.0 + margin;
    } else {
        x = width() - badgeW;
        y = 0;
    }
    x = qBound(0.0, x, qMax(0.0, width() - badgeW));
    y = qBound(0.0, y, qMax(0.0, height() - badgeH));
    const QRectF badgeRect(x, y, badgeW, badgeH);
    const double radius = tokenNumber(QStringLiteral("ElBadgeRadius"));
    const QString prefix = semanticToken(m_type);
    const ElColor bg = color(prefix);
    paintBox(painter, badgeRect, bg, kTransparent, 0, radius);
    if (!m_dot) {
        drawText(painter, badgeRect, text, font, color(QStringLiteral("White")),
                 int(Qt::AlignCenter));
    }
}

// ═══════════════════════════════════════════════════════════════════════════
// ElAvatar
// ═══════════════════════════════════════════════════════════════════════════
ElAvatar::ElAvatar(const QString& text, QWidget* parent) : ElWidget(parent), m_text(text) {
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Fixed);
}

void ElAvatar::setText(const QString& text) { m_text = text; updateGeometry(); update(); }
void ElAvatar::setIcon(const QString& icon) { m_icon = icon; updateGeometry(); update(); }
void ElAvatar::setShape(ElAvatarShape shape) { m_shape = shape; update(); }

QSize ElAvatar::sizeHint() const {
    const int side = qRound(tokenNumber(QStringLiteral("ElAvatarSize%1").arg(sizeVariant())));
    return QSize(side, side);
}

void ElAvatar::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const double radius = tokenNumber(m_shape == ElAvatarShape::Circle
        ? QStringLiteral("ElAvatarRadiusCircle") : QStringLiteral("ElAvatarRadiusSquare"));
    paintBox(painter, rect, color(QStringLiteral("Fill")), kTransparent, 0, radius);
    if (!m_icon.isEmpty()) {
        const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElAvatarFontSize%1").arg(sizeVariant())));
        const double iconSize = qMin(rect.width(), rect.height()) * 0.55;
        QRectF iconRect(0, 0, iconSize, iconSize);
        iconRect.moveCenter(rect.center());
        ElIcons::paint(painter, iconRect, m_icon, color(QStringLiteral("TextSecondary")));
    } else if (!m_text.isEmpty()) {
        const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElAvatarFontSize%1").arg(sizeVariant())));
        drawText(painter, rect, m_text, font, color(QStringLiteral("TextRegular")),
                 int(Qt::AlignCenter), true);
    }
}

// ═══════════════════════════════════════════════════════════════════════════
// ElCard
// ═══════════════════════════════════════════════════════════════════════════
ElCard::ElCard(const QString& header, QWidget* parent) : ElWidget(parent), m_header(header) {
    m_layout = new QVBoxLayout(this);
    m_layout->setSpacing(8);
    updateMargins();
    setSizePolicy(QSizePolicy::Preferred, QSizePolicy::Preferred);
}

void ElCard::setHeader(const QString& header) {
    m_header = header;
    updateMargins();
    updateGeometry();
    update();
}

void ElCard::setShadow(ElCardShadow shadow) { m_shadow = shadow; update(); }

QWidget* ElCard::add(QWidget* widget) {
    if (widget != nullptr) {
        m_layout->addWidget(widget);
    }
    return widget;
}

double ElCard::headerHeight() const {
    if (m_header.isEmpty()) {
        return 0;
    }
    const ElThickness padding = tokenThickness(QStringLiteral("ElCardHeaderPadding"));
    const int weight = qRound(scalarToken(this, QStringLiteral("ElCardHeaderFontWeight")));
    const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElCardHeaderFontSize")), weight);
    const QFontMetricsF metrics(font);
    const double bottom = tokenThickness(QStringLiteral("ElCardHeaderBorderThickness")).bottom;
    return metrics.height() + padding.top + padding.bottom + bottom;
}

void ElCard::updateMargins() {
    if (m_layout == nullptr) {
        return;
    }
    const ElThickness padding = tokenThickness(QStringLiteral("ElCardPadding"));
    const double header = headerHeight();
    m_layout->setContentsMargins(qRound(padding.left),
                                 qRound(header > 0 ? header : padding.top),
                                 qRound(padding.right), qRound(padding.bottom));
}

QSize ElCard::sizeHint() const {
    const QSize layoutHint = m_layout != nullptr ? m_layout->sizeHint() : QSize();
    return QSize(qMax(120, layoutHint.width()), qMax(qRound(headerHeight()) + 20, layoutHint.height()));
}

void ElCard::onThemeChanged() { updateMargins(); }

void ElCard::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    updateMargins();
}

void ElCard::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const double radius = tokenNumber(QStringLiteral("ElCardRadius"));
    const double borderWidth = tokenThickness(QStringLiteral("ElCardBorderWidth")).left;
    const double highlight = tokenNumber(QStringLiteral("ElHighlightSubtleOpacity"));
    ElShadow shadow;
    if (m_shadow == ElCardShadow::Always || (m_shadow == ElCardShadow::Hover && m_hovered)) {
        shadow = tokenShadow(m_shadow == ElCardShadow::Hover
                                 ? QStringLiteral("ElCardShadowHover")
                                 : QStringLiteral("ElCardShadow"));
    }
    paintSurface(painter, rect, color(QStringLiteral("BgBase")), color(QStringLiteral("BorderLight")),
                 borderWidth, radius, shadow, highlight);
    if (!m_header.isEmpty()) {
        const double headerH = headerHeight();
        const QRectF headerRect(rect.left() + borderWidth, rect.top() + borderWidth,
                                rect.width() - borderWidth * 2, headerH - borderWidth);
        painter->save();
        QPainterPath clip = roundedPath(rect.adjusted(borderWidth, borderWidth, -borderWidth, -borderWidth),
                                        qMax(0.0, radius - borderWidth));
        painter->setClipPath(clip);
        painter->fillRect(headerRect, color(QStringLiteral("FillLighter")).toQColor());
        painter->restore();

        const ElThickness padding = tokenThickness(QStringLiteral("ElCardHeaderPadding"));
        const int weight = qRound(scalarToken(this, QStringLiteral("ElCardHeaderFontWeight")));
        const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElCardHeaderFontSize")), weight);
        const QFontMetricsF metrics(font);
        drawText(painter,
                 QRectF(padding.left, padding.top, rect.width() - padding.left - padding.right,
                        metrics.height()),
                 m_header, font, color(QStringLiteral("TextPrimary")),
                 int(Qt::AlignLeft | Qt::AlignVCenter), true);
        const double bottom = tokenThickness(QStringLiteral("ElCardHeaderBorderThickness")).bottom;
        if (bottom > 0) {
            const double y = headerH + borderWidth / 2.0 - bottom / 2.0;
            painter->fillRect(QRectF(rect.left() + borderWidth, y,
                                     rect.width() - borderWidth * 2, bottom),
                              color(QStringLiteral("BorderLight")).toQColor());
        }
    }
}

// ═══════════════════════════════════════════════════════════════════════════
// ElAlert
// ═══════════════════════════════════════════════════════════════════════════
ElAlert::ElAlert(const QString& title, ElAlertType type, QWidget* parent)
    : ElWidget(parent), m_title(title), m_type(type) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Preferred);
}

void ElAlert::setTitle(const QString& title) { m_title = title; updateGeometry(); update(); }
void ElAlert::setDescription(const QString& description) { m_description = description; updateGeometry(); update(); }
void ElAlert::setAlertType(ElAlertType type) { m_type = type; update(); }
void ElAlert::setEffect(ElAlertEffect effect) { m_effect = effect; update(); }
void ElAlert::setShowIcon(bool show) { m_showIcon = show; updateGeometry(); update(); }
void ElAlert::setClosable(bool closable) { m_closable = closable; updateGeometry(); update(); }

QRectF ElAlert::closeRect() const {
    const ElThickness padding = tokenThickness(QStringLiteral("ElAlertPadding"));
    const double size = tokenNumber(QStringLiteral("ElAlertCloseSize"));
    const ElThickness gap = tokenThickness(QStringLiteral("ElAlertCloseGap"));
    return QRectF(width() - padding.right - size - gap.left, padding.top, size, size);
}

QSize ElAlert::sizeHint() const {
    const ElThickness padding = tokenThickness(QStringLiteral("ElAlertPadding"));
    const QFont titleFont = makePixelFont(tokenNumber(QStringLiteral("ElAlertFontSize")));
    const QFont descFont = makePixelFont(tokenNumber(QStringLiteral("ElAlertDescriptionFontSize")));
    const QFontMetricsF tm(titleFont);
    const QFontMetricsF dm(descFont);
    const double gap = scalarToken(this, QStringLiteral("ElAlertDescriptionGap"));
    double height = padding.top + padding.bottom + tm.height();
    if (!m_description.isEmpty()) {
        height += gap + dm.height();
    }
    const double iconSize = m_showIcon ? tokenNumber(QStringLiteral("ElAlertIconSize")) : 0;
    const double iconGap = m_showIcon ? tokenThickness(QStringLiteral("ElAlertIconGap")).right : 0;
    const double closeW = m_closable ? tokenNumber(QStringLiteral("ElAlertCloseSize"))
                                          + tokenThickness(QStringLiteral("ElAlertCloseGap")).left
                                     : 0;
    const double textW = qMax(textWidth(m_title, titleFont), textWidth(m_description, descFont));
    const double width = padding.left + padding.right + iconSize + iconGap + closeW + textW;
    return QSize(qBound(200, qRound(width), 520), qMax(1, qRound(height)));
}

void ElAlert::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const QString prefix = semanticToken(m_type);
    ElColor bg, fg;
    if (m_effect == ElAlertEffect::Dark) {
        bg = color(prefix);
        fg = color(QStringLiteral("White"));
    } else {
        bg = color(prefix + QStringLiteral("Light9"));
        fg = color(prefix);
    }
    if (!isEnabled()) {
        bg = color(QStringLiteral("DisabledBg"));
        fg = color(QStringLiteral("DisabledText"));
    }
    const double radius = tokenNumber(QStringLiteral("ElAlertRadius"));
    paintBox(painter, rect, bg, kTransparent, 0, radius);

    const ElThickness padding = tokenThickness(QStringLiteral("ElAlertPadding"));
    double x = padding.left;
    if (m_showIcon) {
        const double iconSize = tokenNumber(QStringLiteral("ElAlertIconSize"));
        const double gap = tokenThickness(QStringLiteral("ElAlertIconGap")).right;
        QString iconName = QStringLiteral("info-filled");
        if (m_type == ElAlertType::Success) iconName = QStringLiteral("success-filled");
        else if (m_type == ElAlertType::Warning) iconName = QStringLiteral("warning-filled");
        else if (m_type == ElAlertType::Error) iconName = QStringLiteral("circle-close-filled");
        const QFont titleFont = makePixelFont(tokenNumber(QStringLiteral("ElAlertFontSize")));
        const QFontMetricsF tm(titleFont);
        const QRectF iconRect(x, padding.top + (tm.height() - iconSize) / 2.0, iconSize, iconSize);
        ElIcons::paint(painter, iconRect, iconName, fg);
        x += iconSize + gap;
    }
    const double closeW = m_closable
        ? tokenNumber(QStringLiteral("ElAlertCloseSize"))
              + tokenThickness(QStringLiteral("ElAlertCloseGap")).left
        : 0;
    const double right = rect.right() - padding.right - closeW;
    const QFont titleFont = makePixelFont(tokenNumber(QStringLiteral("ElAlertFontSize")));
    const QFont descFont = makePixelFont(tokenNumber(QStringLiteral("ElAlertDescriptionFontSize")));
    const QFontMetricsF tm(titleFont);
    const QFontMetricsF dm(descFont);
    drawText(painter, QRectF(x, padding.top, qMax(0.0, right - x), tm.height()), m_title,
             titleFont, fg, int(Qt::AlignLeft | Qt::AlignVCenter), true);
    if (!m_description.isEmpty()) {
        const double y = padding.top + tm.height() + scalarToken(this, QStringLiteral("ElAlertDescriptionGap"));
        drawText(painter, QRectF(x, y, qMax(0.0, right - x), dm.height()), m_description,
                 descFont, fg, int(Qt::AlignLeft | Qt::AlignVCenter), true);
    }
    if (m_closable) {
        const QRectF close = closeRect();
        ElIcons::paint(painter, close, QStringLiteral("close"), fg);
    }
}

void ElAlert::mouseReleaseEvent(QMouseEvent* event) {
    if (m_closable && event->button() == Qt::LeftButton && closeRect().contains(event->position())) {
        emit closed();
        hide();
        event->accept();
        return;
    }
    ElWidget::mouseReleaseEvent(event);
}

void ElAlert::enterEvent(QEnterEvent* event) { ElWidget::enterEvent(event); }
void ElAlert::leaveEvent(QEvent* event) { ElWidget::leaveEvent(event); }

// ═══════════════════════════════════════════════════════════════════════════
// ElEmpty / ElResult
// ═══════════════════════════════════════════════════════════════════════════
ElEmpty::ElEmpty(const QString& description, QWidget* parent)
    : ElWidget(parent), m_description(description) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Preferred);
}

void ElEmpty::setDescription(const QString& description) { m_description = description; updateGeometry(); update(); }
void ElEmpty::setImageIcon(const QString& icon) { m_icon = icon; update(); }

QSize ElEmpty::sizeHint() const {
    const ElThickness padding = tokenThickness(QStringLiteral("ElEmptyPadding"));
    const double image = scalarToken(this, QStringLiteral("ElEmptyImageSize"));
    const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElEmptyDescriptionFontSize")));
    const double gap = scalarToken(this, QStringLiteral("ElEmptyDescriptionGap"));
    const QFontMetricsF metrics(font);
    const double width = qMax(image, metrics.horizontalAdvance(m_description)) + padding.left + padding.right;
    const double height = padding.top + image + (m_description.isEmpty() ? 0 : gap + metrics.height()) + padding.bottom;
    return QSize(qRound(qMax(160.0, width)), qRound(height));
}

void ElEmpty::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const ElThickness padding = tokenThickness(QStringLiteral("ElEmptyPadding"));
    const double image = scalarToken(this, QStringLiteral("ElEmptyImageSize"));
    const double cx = rect.center().x();
    const QRectF art(rect.left() + (rect.width() - image) / 2.0, rect.top() + padding.top, image, image);
    paintBox(painter, art, color(QStringLiteral("FillLight")), color(QStringLiteral("BorderLighter")),
             tokenThickness(QStringLiteral("ElTagBorderWidth")).left, image / 2.0);
    QString iconName = m_icon.isEmpty() ? QStringLiteral("folder-delete") : m_icon;
    if (!ElIcons::has(iconName)) {
        iconName = QStringLiteral("file");
    }
    const double iconSize = scalarToken(this, QStringLiteral("ElEmptyIllustrationIconSize"));
    QRectF iconRect(0, 0, iconSize > 0 ? iconSize : image * 0.42, iconSize > 0 ? iconSize : image * 0.42);
    iconRect.moveCenter(art.center());
    ElIcons::paint(painter, iconRect, iconName, color(QStringLiteral("TextPlaceholder")));
    if (!m_description.isEmpty()) {
        const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElEmptyDescriptionFontSize")));
        const QFontMetricsF metrics(font);
        const double gap = scalarToken(this, QStringLiteral("ElEmptyDescriptionGap"));
        const double y = art.bottom() + gap;
        drawText(painter, QRectF(rect.left() + padding.left, y, rect.width() - padding.left - padding.right,
                                 metrics.height()),
                 m_description, font, color(QStringLiteral("TextSecondary")),
                 int(Qt::AlignHCenter | Qt::AlignVCenter), true);
    }
    Q_UNUSED(cx);
}

ElResult::ElResult(const QString& title, QWidget* parent) : ElWidget(parent), m_title(title) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Preferred);
}

void ElResult::setTitle(const QString& title) { m_title = title; updateGeometry(); update(); }
void ElResult::setSubTitle(const QString& text) { m_subTitle = text; updateGeometry(); update(); }
void ElResult::setIcon(const QString& icon) { m_icon = icon; update(); }

QSize ElResult::sizeHint() const {
    const ElThickness padding = tokenThickness(QStringLiteral("ElResultPadding"));
    const double iconSize = tokenNumber(QStringLiteral("ElResultIconSize"));
    const QFont titleFont = makePixelFont(tokenNumber(QStringLiteral("ElResultTitleFontSize")));
    const QFont subFont = makePixelFont(tokenNumber(QStringLiteral("ElResultSubtitleFontSize")));
    const QFontMetricsF tm(titleFont);
    const QFontMetricsF sm(subFont);
    double height = padding.top + iconSize + padding.bottom;
    if (!m_title.isEmpty()) height += scalarToken(this, QStringLiteral("ElResultTitleGap")) + tm.height();
    if (!m_subTitle.isEmpty()) height += scalarToken(this, QStringLiteral("ElResultSubtitleGap")) + sm.height();
    const double width = qMax(qMax(iconSize, tm.horizontalAdvance(m_title)),
                              qMax(sm.horizontalAdvance(m_subTitle), 180.0))
        + padding.left + padding.right;
    return QSize(qMax(200, qRound(width)), qRound(height));
}

void ElResult::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const ElThickness padding = tokenThickness(QStringLiteral("ElResultPadding"));
    const double iconSize = tokenNumber(QStringLiteral("ElResultIconSize"));
    const QFont titleFont = makePixelFont(tokenNumber(QStringLiteral("ElResultTitleFontSize")));
    const QFont subFont = makePixelFont(tokenNumber(QStringLiteral("ElResultSubtitleFontSize")));
    const QFontMetricsF tm(titleFont);
    const QFontMetricsF sm(subFont);
    double y = rect.top() + padding.top;
    QRectF iconRect(rect.center().x() - iconSize / 2.0, y, iconSize, iconSize);
    ElIcons::paint(painter, iconRect, m_icon.isEmpty() ? QStringLiteral("success-filled") : m_icon,
                   color(QStringLiteral("Success")));
    y += iconSize;
    if (!m_title.isEmpty()) {
        y += scalarToken(this, QStringLiteral("ElResultTitleGap"));
        drawText(painter, QRectF(rect.left() + padding.left, y,
                                 rect.width() - padding.left - padding.right, tm.height()),
                 m_title, titleFont, color(QStringLiteral("TextPrimary")),
                 int(Qt::AlignHCenter | Qt::AlignVCenter), true);
        y += tm.height();
    }
    if (!m_subTitle.isEmpty()) {
        y += scalarToken(this, QStringLiteral("ElResultSubtitleGap"));
        drawText(painter, QRectF(rect.left() + padding.left, y,
                                 rect.width() - padding.left - padding.right, sm.height()),
                 m_subTitle, subFont, color(QStringLiteral("TextSecondary")),
                 int(Qt::AlignHCenter | Qt::AlignVCenter), true);
    }
}

// ═══════════════════════════════════════════════════════════════════════════
// ElProgress
// ═══════════════════════════════════════════════════════════════════════════
ElProgress::ElProgress(double percentage, ElProgressType type, QWidget* parent)
    : ElWidget(parent), m_percentage(qBound(0.0, percentage, 100.0)), m_type(type) {
    setSizePolicy(type == ElProgressType::Line ? QSizePolicy::Expanding : QSizePolicy::Fixed,
                  QSizePolicy::Fixed);
}

void ElProgress::setPercentage(double percentage) {
    m_percentage = qBound(0.0, percentage, 100.0);
    update();
}

void ElProgress::setProgressType(ElProgressType type) {
    m_type = type;
    setSizePolicy(type == ElProgressType::Line ? QSizePolicy::Expanding : QSizePolicy::Fixed,
                  QSizePolicy::Fixed);
    updateGeometry();
    update();
}

void ElProgress::setStrokeWidth(double width) { m_strokeWidth = qMax(1.0, width); updateGeometry(); update(); }
void ElProgress::setStatus(ElProgressStatus status) { m_status = status; update(); }
void ElProgress::setShowText(bool show) { m_showText = show; updateGeometry(); update(); }
void ElProgress::setTextInside(bool inside) { m_textInside = inside; updateGeometry(); update(); }
void ElProgress::setIndeterminate(bool indeterminate) { m_indeterminate = indeterminate; update(); }

ElColor ElProgress::valueColor() const {
    if (m_status == ElProgressStatus::Success) return color(QStringLiteral("Success"));
    if (m_status == ElProgressStatus::Warning) return color(QStringLiteral("Warning"));
    if (m_status == ElProgressStatus::Exception) return color(QStringLiteral("Danger"));
    return color(QStringLiteral("Primary"));
}

QString ElProgress::displayText() const {
    return QStringLiteral("%1%").arg(qRound(m_percentage));
}

QSize ElProgress::sizeHint() const {
    if (m_type == ElProgressType::Line) {
        const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElProgressFontSize")));
        const QFontMetricsF metrics(font);
        return QSize(m_showText && !m_textInside ? 240 : 200,
                     qMax(qRound(m_strokeWidth), qRound(metrics.height())));
    }
    const double size = scalarToken(this, QStringLiteral("ElProgressCircleSize"));
    return QSize(qRound(size), qRound(size));
}

void ElProgress::paintContent(QPainter* painter) {
    const ElColor fg = valueColor();
    const QRectF rect = QRectF(this->rect());
    if (m_type == ElProgressType::Line) {
        const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElProgressFontSize")));
        const QFontMetricsF metrics(font);
        const double lineH = qMax(m_strokeWidth, metrics.height());
        painter->setRenderHint(QPainter::Antialiasing, true);
        const auto textMargin = tokenThickness(QStringLiteral("ElProgressTextMargin"));
        const double textW = m_showText && !m_textInside
            ? qMax(tokenNumber(QStringLiteral("ElProgressTextMinWidth")),
                   textWidth(displayText(), font) + textMargin.left + textMargin.right)
            : 0;
        const QRectF trackRect(rect.left(), rect.center().y() - m_strokeWidth / 2.0,
                               qMax(0.0, rect.width() - textW), m_strokeWidth);
        const double radius = tokenNumber(QStringLiteral("ElProgressRadius"));
        paintBox(painter, trackRect, color(QStringLiteral("Fill")), kTransparent, 0, radius);
        const double fillW = trackRect.width() * m_percentage / 100.0;
        if (m_indeterminate) {
            const double segW = qMax(radius * 2.0, trackRect.width() * 0.3);
            const double segX = trackRect.left() + (trackRect.width() - segW) / 2.0;
            paintBox(painter, QRectF(segX, trackRect.top(), segW, trackRect.height()),
                     fg, kTransparent, 0, radius);
        } else if (fillW > 0) {
            paintBox(painter, QRectF(trackRect.left(), trackRect.top(), fillW, trackRect.height()),
                     fg, kTransparent, 0, radius);
        }
        if (m_showText && !m_indeterminate) {
            if (m_textInside) {
                drawText(painter, trackRect, displayText(), font, color(QStringLiteral("White")),
                         int(Qt::AlignCenter));
            } else {
                drawText(painter, QRectF(trackRect.right() + textMargin.left,
                                         rect.center().y() - metrics.height() / 2.0,
                                         qMax(0.0, textW - textMargin.left - textMargin.right), metrics.height()),
                         displayText(), font, color(QStringLiteral("TextRegular")),
                         int(Qt::AlignRight | Qt::AlignVCenter));
            }
        }
        Q_UNUSED(lineH);
        return;
    }
    const double size = qMin(rect.width(), rect.height());
    const QRectF circleRect(rect.center().x() - size / 2.0, rect.center().y() - size / 2.0, size, size);
    const double radius = size / 2.0;
    QPen trackPen(color(QStringLiteral("Fill")).toQColor());
    trackPen.setWidthF(m_strokeWidth);
    trackPen.setCapStyle(Qt::RoundCap);
    const double startAngle = m_type == ElProgressType::Dashboard ? 225.0 : 90.0;
    const double spanAngle = m_type == ElProgressType::Dashboard ? -270.0 : -360.0;
    QRectF arcRect = circleRect.adjusted(m_strokeWidth / 2.0, m_strokeWidth / 2.0,
                                         -m_strokeWidth / 2.0, -m_strokeWidth / 2.0);
    painter->setPen(trackPen);
    painter->setBrush(Qt::NoBrush);
    painter->drawArc(arcRect, qRound(startAngle * 16), qRound(spanAngle * 16));
    QPen valuePen(fg.toQColor());
    valuePen.setWidthF(m_strokeWidth);
    valuePen.setCapStyle(Qt::RoundCap);
    painter->setPen(valuePen);
    if (m_indeterminate) {
        painter->drawArc(arcRect, qRound((startAngle + spanAngle * 0.375) * 16),
                         qRound(spanAngle * 0.25 * 16));
    } else {
        painter->drawArc(arcRect, qRound(startAngle * 16), qRound(spanAngle * m_percentage / 100.0 * 16));
    }
    if (m_showText && !m_indeterminate) {
        const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElProgressCircleFontSize")));
        drawText(painter, circleRect, displayText(), font, color(QStringLiteral("TextPrimary")),
                 int(Qt::AlignCenter));
    }
    Q_UNUSED(radius);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElSkeleton / ElSkeletonItem
// ═══════════════════════════════════════════════════════════════════════════
ElSkeletonItem::ElSkeletonItem(Variant variant, QWidget* parent)
    : ElWidget(parent), m_variant(variant) {
    setSizePolicy(QSizePolicy::Preferred, QSizePolicy::Fixed);
}

void ElSkeletonItem::setVariant(Variant variant) { m_variant = variant; updateGeometry(); update(); }

QSize ElSkeletonItem::sizeHint() const {
    auto h = [this](const char* key) { return scalarToken(this, QString::fromLatin1(key)); };
    switch (m_variant) {
    case Variant::Button:
        return QSize(qRound(h("ElSkeletonButtonWidth")), qRound(h("ElSkeletonButtonHeight")));
    case Variant::Image:
        return QSize(120, 80);
    case Variant::Circle:
        return QSize(qRound(h("ElSkeletonCircleSize")), qRound(h("ElSkeletonCircleSize")));
    case Variant::Rect:
        return QSize(120, 24);
    case Variant::H1:
        return QSize(160, qRound(h("ElSkeletonH1Height")));
    case Variant::H3:
        return QSize(140, qRound(h("ElSkeletonH3Height")));
    case Variant::H5:
        return QSize(120, qRound(h("ElSkeletonH5Height")));
    case Variant::Caption:
        return QSize(100, qRound(h("ElSkeletonCaptionHeight")));
    case Variant::Text:
        return QSize(160, qRound(h("ElSkeletonTextHeight")));
    case Variant::P:
    default:
        return QSize(200, qRound(h("ElSkeletonLineHeight")));
    }
}

void ElSkeletonItem::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    double radius = tokenNumber(QStringLiteral("ElSkeletonRadius"));
    if (m_variant == Variant::Circle) radius = tokenNumber(QStringLiteral("ElSkeletonCircleRadius"));
    else if (m_variant == Variant::Button) radius = tokenNumber(QStringLiteral("ElSkeletonButtonRadius"));
    else if (m_variant == Variant::Image) radius = tokenNumber(QStringLiteral("ElSkeletonImageRadius"));
    paintBox(painter, rect, color(QStringLiteral("Fill")), kTransparent, 0, radius);
    if (m_variant == Variant::Image) {
        const double iconSize = tokenNumber(QStringLiteral("ElSkeletonImageIconSize"));
        QRectF iconRect(0, 0, iconSize, iconSize);
        iconRect.moveCenter(rect.center());
        ElIcons::paint(painter, iconRect, QStringLiteral("picture"), color(QStringLiteral("TextPlaceholder")));
    }
}

ElSkeleton::ElSkeleton(int rows, QWidget* parent) : ElWidget(parent), m_rows(qMax(1, rows)) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Fixed);
}

void ElSkeleton::setRows(int rows) { m_rows = qMax(1, rows); updateGeometry(); update(); }

QSize ElSkeleton::sizeHint() const {
    const double line = scalarToken(this, QStringLiteral("ElSkeletonLineHeight"));
    const double margin = scalarToken(this, QStringLiteral("ElSkeletonLineMargin"));
    return QSize(220, qRound(m_rows * line + (m_rows - 1) * margin));
}

void ElSkeleton::paintContent(QPainter* painter) {
    const double line = scalarToken(this, QStringLiteral("ElSkeletonLineHeight"));
    const double margin = scalarToken(this, QStringLiteral("ElSkeletonLineMargin"));
    const double radius = tokenNumber(QStringLiteral("ElSkeletonRadius"));
    const ElColor fill = color(QStringLiteral("Fill"));
    for (int i = 0; i < m_rows; ++i) {
        const double ratio = (i == m_rows - 1 && m_rows > 1) ? 0.65 : 1.0;
        const QRectF row(0, i * (line + margin), width() * ratio, line);
        paintBox(painter, row, fill, kTransparent, 0, radius);
    }
}

// ═══════════════════════════════════════════════════════════════════════════
// ElSegmentedItem / ElSegmented
// ═══════════════════════════════════════════════════════════════════════════
ElSegmentedItem::ElSegmentedItem(const QString& label, QWidget* parent)
    : ElWidget(parent), m_label(label) {
    setSizePolicy(QSizePolicy::Preferred, QSizePolicy::Fixed);
}

void ElSegmentedItem::setLabel(const QString& label) { m_label = label; updateGeometry(); update(); }
void ElSegmentedItem::setSelected(bool selected) { m_selected = selected; update(); }
void ElSegmentedItem::setItemDisabled(bool disabled) { m_itemDisabled = disabled; update(); }

QSize ElSegmentedItem::sizeHint() const {
    const QString suffix = sizeVariant();
    const double height = tokenNumber(QStringLiteral("ElSegmentedHeight%1").arg(suffix));
    const ElThickness padding = tokenThickness(QStringLiteral("ElSegmentedItemPadding%1").arg(suffix));
    const QFont font = makeFont(QStringLiteral("ElSegmentedFontSize%1").arg(suffix));
    return QSize(qRound(padding.left + padding.right + textWidth(m_label, font)),
                 qRound(height));
}

void ElSegmentedItem::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const bool disabled = m_itemDisabled || !isEnabled();
    const double radius = tokenNumber(QStringLiteral("ElSegmentedItemRadius"));
    const double borderWidth = tokenThickness(QStringLiteral("ElSegmentedBorderWidth")).left;
    ElColor bg = kTransparent;
    ElColor fg = color(QStringLiteral("TextRegular"));
    if (m_selected) {
        if (disabled) {
            bg = color(QStringLiteral("PrimaryLight5"));
            fg = color(QStringLiteral("White"));
        } else {
            bg = color(QStringLiteral("Primary"));
            fg = color(QStringLiteral("White"));
            paintSurface(painter, rect, bg, kTransparent, borderWidth, radius,
                         tokenShadow(QStringLiteral("ElSegmentedItemShadowSelected")),
                         tokenNumber(QStringLiteral("ElHighlightOpacity")));
        }
    } else if (disabled) {
        fg = color(QStringLiteral("TextDisabled"));
    }
    if (!m_selected || disabled) {
        paintBox(painter, rect, bg, kTransparent, 0, radius);
    }
    const QFont font = makeFont(QStringLiteral("ElSegmentedFontSize%1").arg(sizeVariant()));
    drawText(painter, rect, m_label, font, fg, int(Qt::AlignCenter), true);
}

ElSegmented::ElSegmented(const QStringList& items, QWidget* parent)
    : ElWidget(parent), m_items(items) {
    for (int i = 0; i < m_items.size(); ++i) m_disabled.append(false);
    setSizePolicy(QSizePolicy::Preferred, QSizePolicy::Fixed);
    setFocusPolicy(Qt::TabFocus);
}

void ElSegmented::setItems(const QStringList& items) {
    m_items = items;
    m_disabled = QList<bool>(items.size(), false);
    m_selectedIndex = m_items.isEmpty() ? -1 : qBound(0, m_selectedIndex, m_items.size() - 1);
    updateGeometry();
    update();
}

void ElSegmented::setSelectedIndex(int index) {
    if (m_items.isEmpty() || index < 0 || index >= m_items.size() || m_disabled.value(index)) {
        return;
    }
    if (m_selectedIndex == index) {
        return;
    }
    m_selectedIndex = index;
    emit selectionChanged(index);
    update();
}

QSize ElSegmented::sizeHint() const {
    const QString suffix = sizeVariant();
    const double height = tokenNumber(QStringLiteral("ElSegmentedHeight%1").arg(suffix));
    const ElThickness padding = tokenThickness(QStringLiteral("ElSegmentedItemPadding%1").arg(suffix));
    const QFont font = makeFont(QStringLiteral("ElSegmentedFontSize%1").arg(suffix));
    double width = tokenThickness(QStringLiteral("ElSegmentedPadding")).left * 2;
    for (const QString& item : m_items) {
        width += padding.left + padding.right + textWidth(item, font);
    }
    return QSize(qMax(1, qRound(width)), qRound(height));
}

QList<QRectF> ElSegmented::itemRects() const {
    QList<QRectF> result;
    if (m_items.isEmpty()) {
        return result;
    }
    const QRectF rect = QRectF(this->rect());
    const double border = tokenThickness(QStringLiteral("ElSegmentedBorderWidth")).left;
    const double pad = tokenThickness(QStringLiteral("ElSegmentedPadding")).left;
    const QRectF inner = rect.adjusted(border + pad, border + pad, -border - pad, -border - pad);
    const double itemW = inner.width() / m_items.size();
    for (int i = 0; i < m_items.size(); ++i) {
        result.append(QRectF(inner.left() + i * itemW, inner.top(), itemW, inner.height()));
    }
    return result;
}

void ElSegmented::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const double radius = tokenNumber(QStringLiteral("ElSegmentedRadius"));
    const double borderWidth = tokenThickness(QStringLiteral("ElSegmentedBorderWidth")).left;
    const double itemRadius = tokenNumber(QStringLiteral("ElSegmentedItemRadius"));
    paintBox(painter, rect, color(QStringLiteral("Fill")), color(QStringLiteral("BorderLighter")),
             borderWidth, radius);
    const QList<QRectF> rects = itemRects();
    const QFont font = makeFont(QStringLiteral("ElSegmentedFontSize%1").arg(sizeVariant()));
    for (int i = 0; i < rects.size(); ++i) {
        const bool selected = i == m_selectedIndex;
        const bool disabled = m_disabled.value(i);
        const QRectF itemRect = rects.at(i);
        ElColor fg = color(QStringLiteral("TextRegular"));
        if (selected) {
            const ElColor bg = disabled ? color(QStringLiteral("PrimaryLight5"))
                                        : color(QStringLiteral("Primary"));
            if (disabled) {
                paintBox(painter, itemRect, bg, kTransparent, 0, itemRadius);
            } else {
                paintSurface(painter, itemRect, bg, kTransparent, borderWidth, itemRadius,
                             tokenShadow(QStringLiteral("ElSegmentedItemShadowSelected")),
                             tokenNumber(QStringLiteral("ElHighlightOpacity")));
            }
            fg = color(QStringLiteral("White"));
        } else if (disabled) {
            fg = color(QStringLiteral("TextDisabled"));
        }
        drawText(painter, itemRect, m_items.at(i), font, fg, int(Qt::AlignCenter), true);
    }
    paintFocusRing(painter, rect, radius);
}

void ElSegmented::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && isEnabled()) {
        const QList<QRectF> rects = itemRects();
        for (int i = 0; i < rects.size(); ++i) {
            if (rects.at(i).contains(event->position())) {
                setSelectedIndex(i);
                break;
            }
        }
        event->accept();
        return;
    }
    ElWidget::mouseReleaseEvent(event);
}

void ElSegmented::keyPressEvent(QKeyEvent* event) {
    if ((event->key() == Qt::Key_Left || event->key() == Qt::Key_Right)
        && event->key() == Qt::Key_Left) {
        for (int i = m_selectedIndex - 1; i >= 0; --i) {
            if (!m_disabled.value(i)) {
                setSelectedIndex(i);
                break;
            }
        }
        event->accept();
        return;
    }
    if (event->key() == Qt::Key_Right) {
        for (int i = m_selectedIndex + 1; i < m_items.size(); ++i) {
            if (!m_disabled.value(i)) {
                setSelectedIndex(i);
                break;
            }
        }
        event->accept();
        return;
    }
    ElWidget::keyPressEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElKbd
// ═══════════════════════════════════════════════════════════════════════════
ElKbd::ElKbd(const QString& text, QWidget* parent) : ElWidget(parent), m_text(text) {
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Fixed);
}

void ElKbd::setText(const QString& text) {
    m_text = text;
    updateGeometry();
    update();
}

QSize ElKbd::sizeHint() const {
    const QString suffix = sizeVariant();
    const double height = tokenNumber(QStringLiteral("ElKbdHeight%1").arg(suffix));
    const ElThickness padding = tokenThickness(QStringLiteral("ElKbdPadding%1").arg(suffix));
    const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElKbdFontSize%1").arg(suffix)), 500);
    const double width = qMax(20.0, padding.left + padding.right + textWidth(m_text, font));
    return QSize(qRound(width), qRound(height));
}

void ElKbd::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const QString suffix = sizeVariant();
    const double radius = tokenNumber(QStringLiteral("ElKbdRadius"));
    const ElThickness border = tokenThickness(QStringLiteral("ElKbdBorderThickness"));
    const bool disabled = !isEnabled();
    const ElColor bg = disabled ? color(QStringLiteral("DisabledBg")) : color(QStringLiteral("FillLight"));
    const ElColor borderColor = disabled ? color(QStringLiteral("DisabledBorder")) : color(QStringLiteral("Border"));
    const ElColor fg = disabled ? color(QStringLiteral("DisabledText")) : color(QStringLiteral("TextRegular"));
    paintBox(painter, rect, bg, borderColor, border.top, radius);
    if (border.bottom > border.top) {
        QPen pen(borderColor.toQColor());
        pen.setWidthF(border.bottom);
        painter->setPen(pen);
        const double y = rect.bottom() - border.bottom / 2.0;
        painter->drawLine(QPointF(rect.left() + radius, y), QPointF(rect.right() - radius, y));
    }
    const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElKbdFontSize%1").arg(suffix)), 500);
    drawText(painter, rect, m_text, font, fg, int(Qt::AlignCenter));
}

// ═══════════════════════════════════════════════════════════════════════════
// ElNoticeBar
// ═══════════════════════════════════════════════════════════════════════════
ElNoticeBar::ElNoticeBar(const QString& text, ElAlertType type, QWidget* parent)
    : ElWidget(parent), m_text(text), m_type(type) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Fixed);
}

void ElNoticeBar::setText(const QString& text) { m_text = text; updateGeometry(); update(); }
void ElNoticeBar::setNoticeType(ElAlertType type) { m_type = type; update(); }
void ElNoticeBar::setShowIcon(bool show) { m_showIcon = show; updateGeometry(); update(); }
void ElNoticeBar::setClosable(bool closable) { m_closable = closable; updateGeometry(); update(); }

QRectF ElNoticeBar::closeRect() const {
    const QString suffix = sizeVariant();
    const ElThickness padding = tokenThickness(QStringLiteral("ElNoticeBarPadding%1").arg(suffix));
    const double size = tokenNumber(QStringLiteral("ElNoticeBarCloseSize"));
    const double gap = tokenThickness(QStringLiteral("ElNoticeBarCloseGap")).left;
    const double height = tokenNumber(QStringLiteral("ElNoticeBarHeight%1").arg(suffix));
    return QRectF(width() - padding.right - size - gap, (height - size) / 2.0, size, size);
}

QSize ElNoticeBar::sizeHint() const {
    const QString suffix = sizeVariant();
    const double height = tokenNumber(QStringLiteral("ElNoticeBarHeight%1").arg(suffix));
    const ElThickness padding = tokenThickness(QStringLiteral("ElNoticeBarPadding%1").arg(suffix));
    const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElNoticeBarFontSize%1").arg(suffix)));
    const double iconSize = m_showIcon ? tokenNumber(QStringLiteral("ElNoticeBarIconSize")) : 0.0;
    const double iconGap = m_showIcon ? tokenThickness(QStringLiteral("ElNoticeBarIconGap")).right : 0.0;
    const double closeW = m_closable
        ? tokenNumber(QStringLiteral("ElNoticeBarCloseSize"))
              + tokenThickness(QStringLiteral("ElNoticeBarCloseGap")).left
        : 0.0;
    const double width = padding.left + padding.right + iconSize + iconGap + closeW
        + textWidth(m_text, font);
    return QSize(qRound(qMax(48.0, width)), qRound(height));
}

void ElNoticeBar::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const QString suffix = sizeVariant();
    const QString prefix = semanticToken(m_type);
    const bool disabled = !isEnabled();
    const ElColor bg = disabled ? color(QStringLiteral("DisabledBg"))
                                : color(prefix + QStringLiteral("Light9"));
    const ElColor border = disabled ? color(QStringLiteral("DisabledBorder"))
                                    : color(prefix + QStringLiteral("Light8"));
    const ElColor fg = disabled ? color(QStringLiteral("DisabledText")) : color(prefix);
    const ElColor textFg = disabled ? color(QStringLiteral("DisabledText"))
                                    : color(QStringLiteral("TextRegular"));
    const double radius = tokenNumber(QStringLiteral("ElNoticeBarRadius"));
    const double borderWidth = tokenThickness(QStringLiteral("ElNoticeBarBorderWidth")).left;
    paintBox(painter, rect, bg, border, borderWidth, radius);

    const ElThickness padding = tokenThickness(QStringLiteral("ElNoticeBarPadding%1").arg(suffix));
    double x = padding.left;
    const double centerY = rect.center().y();
    if (m_showIcon) {
        const double iconSize = tokenNumber(QStringLiteral("ElNoticeBarIconSize"));
        const double gap = tokenThickness(QStringLiteral("ElNoticeBarIconGap")).right;
        QString iconName = QStringLiteral("info-filled");
        if (m_type == ElAlertType::Success) iconName = QStringLiteral("success-filled");
        else if (m_type == ElAlertType::Warning) iconName = QStringLiteral("warning-filled");
        else if (m_type == ElAlertType::Error) iconName = QStringLiteral("circle-close-filled");
        ElIcons::paint(painter, QRectF(x, centerY - iconSize / 2.0, iconSize, iconSize),
                       iconName, fg);
        x += iconSize + gap;
    }
    double right = rect.right() - padding.right;
    if (m_closable) {
        const QRectF close = closeRect();
        const double iconSize = tokenNumber(QStringLiteral("ElNoticeBarCloseIconSize"));
        ElIcons::paint(painter, QRectF(close.center().x() - iconSize / 2.0,
                                      close.center().y() - iconSize / 2.0, iconSize, iconSize),
                       QStringLiteral("close"), fg);
        right -= tokenNumber(QStringLiteral("ElNoticeBarCloseSize"))
            + tokenThickness(QStringLiteral("ElNoticeBarCloseGap")).left;
    }
    const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElNoticeBarFontSize%1").arg(suffix)));
    drawText(painter, QRectF(x, 0, qMax(0.0, right - x), rect.height()), m_text, font, textFg,
             int(Qt::AlignLeft | Qt::AlignVCenter), true);
}

void ElNoticeBar::mouseReleaseEvent(QMouseEvent* event) {
    if (m_closable && isEnabled() && event->button() == Qt::LeftButton
        && closeRect().contains(event->position())) {
        emit closed();
        hide();
        event->accept();
        return;
    }
    ElWidget::mouseReleaseEvent(event);
}

} // namespace ElPlus
