#include "ElPlus/ElWidget.h"

#include <QEvent>
#include <QPainter>
#include <QVariant>

namespace ElPlus {

ElWidget::ElWidget(QWidget* parent) : QWidget(parent) {
    setAttribute(Qt::WA_TranslucentBackground, true);
    setAutoFillBackground(false);
    connect(ElTheme::notifier(), &ElThemeNotifier::changed, this, [this]() {
        onThemeChanged();
        updateGeometry();
        update();
    });
}

std::optional<ElSize> ElWidget::elSize() const {
    const QVariant value = property("el_size");
    if (!value.isValid() || value.toString().isEmpty()) {
        return std::nullopt;
    }
    return parseSize(value.toString());
}

void ElWidget::setElSize(std::optional<ElSize> size) {
    if (size.has_value()) {
        setProperty("el_size", sizeName(*size));
    } else {
        setProperty("el_size", QVariant());
    }
    updateGeometry();
    update();
}

ElTokenValue ElWidget::token(const QString& key) const {
    return ElTheme::token(key);
}

double ElWidget::tokenNumber(const QString& key) const {
    return ElTheme::number(key);
}

ElThickness ElWidget::tokenThickness(const QString& key) const {
    return ElTheme::thickness(key);
}

ElShadow ElWidget::tokenShadow(const QString& key) const {
    return ElTheme::shadow(key);
}

QString ElWidget::tokenFont(const QString& key) const {
    return ElTheme::font(key);
}

ElColor ElWidget::color(const QString& name) const {
    return ElTheme::palette().color(name);
}

QFont ElWidget::makeFont(const QString& sizeToken, int weight,
                         bool italic, bool underline, bool strikeOut) const {
    const QString family = tokenFont(QStringLiteral("ElFontFamily"));
    const double size = tokenNumber(sizeToken);
    return ElPlus::makeFont(family, size, weight, italic, underline, strikeOut);
}

QFont ElWidget::makePixelFont(double sizePx, int weight,
                              bool italic, bool underline, bool strikeOut) const {
    const QString family = tokenFont(QStringLiteral("ElFontFamily"));
    return ElPlus::makeFont(family, sizePx, weight, italic, underline, strikeOut);
}

ElLocale ElWidget::locale() const {
    return ElLocale::fromName(ElConfigScope::resolveLocaleName(this));
}

QString ElWidget::localeText(const QString& key, const QString& fallback) const {
    return locale().text(key, fallback);
}

void ElWidget::onThemeChanged() {}

void ElWidget::paintEvent(QPaintEvent* event) {
    Q_UNUSED(event);
    QPainter painter(this);
    painter.setRenderHint(QPainter::Antialiasing, true);
    painter.setRenderHint(QPainter::TextAntialiasing, true);
    paintContent(&painter);
}

void ElWidget::enterEvent(QEnterEvent* event) {
    m_hovered = true;
    update();
    QWidget::enterEvent(event);
}

void ElWidget::leaveEvent(QEvent* event) {
    m_hovered = false;
    update();
    QWidget::leaveEvent(event);
}

void ElWidget::changeEvent(QEvent* event) {
    QWidget::changeEvent(event);
    if (event->type() == QEvent::EnabledChange) {
        update();
    }
}

void ElWidget::paintFocusRing(QPainter* painter, const QRectF& rect, double radius) const {
    if (!hasFocus()) {
        return;
    }
    const ElColor primary = color(QStringLiteral("Primary"));
    const double width = tokenThickness(QStringLiteral("ElFocusRingThickness")).left;
    if (width <= 0) {
        return;
    }
    const double margin = tokenThickness(QStringLiteral("ElFocusRingMargin")).left;
    const int alpha = qRound(tokenNumber(QStringLiteral("ElFocusRingAlpha")));
    paintBorder(painter, rect.adjusted(margin, margin, -margin, -margin),
                primary.withAlpha(alpha), width, radius - margin);
}

} // namespace ElPlus
