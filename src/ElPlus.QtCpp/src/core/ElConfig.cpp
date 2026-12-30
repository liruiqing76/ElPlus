#include "ElPlus/ElConfig.h"
#include "ElPlus/ElTokens.h"

#include <QVariant>
#include <QWidget>

namespace ElPlus {

QString sizeName(ElSize size) {
    switch (size) {
    case ElSize::Small: return QStringLiteral("Small");
    case ElSize::Large: return QStringLiteral("Large");
    case ElSize::Default:
    default: return QStringLiteral("Default");
    }
}

ElSize parseSize(const QString& text) {
    const QString lowered = text.trimmed().toLower();
    if (lowered == QLatin1String("large")) return ElSize::Large;
    if (lowered == QLatin1String("small")) return ElSize::Small;
    if (lowered == QLatin1String("default")) return ElSize::Default;
    throw ElTokenError(QStringLiteral("未知尺寸档位: %1").arg(text));
}

namespace {
ElSize g_defaultSize = ElSize::Default;
QString g_defaultLocale = QStringLiteral("zh-CN");
const char* kSizeScopeProperty = "el_size_scope";
const char* kLocaleScopeProperty = "el_locale_scope";
const char* kOwnSizeProperty = "el_size";
} // namespace

ElSize ElConfig::defaultSize() { return g_defaultSize; }
void ElConfig::setDefaultSize(ElSize size) { g_defaultSize = size; }
QString ElConfig::defaultLocale() { return g_defaultLocale; }
void ElConfig::setDefaultLocale(const QString& locale) { g_defaultLocale = locale; }
void ElConfig::reset() {
    g_defaultSize = ElSize::Default;
    g_defaultLocale = QStringLiteral("zh-CN");
}

void ElSizeScope::setSize(QWidget* widget, std::optional<ElSize> size) {
    if (widget == nullptr) {
        return;
    }
    if (size.has_value()) {
        widget->setProperty(kSizeScopeProperty, sizeName(*size));
    } else {
        widget->setProperty(kSizeScopeProperty, QVariant());
    }
}

ElSize ElSizeScope::getSize(const QWidget* widget) {
    const QWidget* node = widget;
    while (node != nullptr) {
        const QVariant own = node->property(kOwnSizeProperty);
        if (own.isValid() && !own.toString().isEmpty()) {
            return parseSize(own.toString());
        }
        const QVariant scope = node->property(kSizeScopeProperty);
        if (scope.isValid() && !scope.toString().isEmpty()) {
            return parseSize(scope.toString());
        }
        node = node->parentWidget();
    }
    return g_defaultSize;
}

void ElConfigScope::setLocale(QWidget* widget, const QString& locale) {
    if (widget == nullptr) {
        return;
    }
    if (locale.trimmed().isEmpty()) {
        widget->setProperty(kLocaleScopeProperty, QVariant());
    } else {
        widget->setProperty(kLocaleScopeProperty, locale.trimmed());
    }
}

QString ElConfigScope::resolveLocaleName(const QWidget* widget) {
    const QWidget* node = widget;
    while (node != nullptr) {
        const QVariant scope = node->property(kLocaleScopeProperty);
        if (scope.isValid() && !scope.toString().isEmpty()) {
            return scope.toString();
        }
        node = node->parentWidget();
    }
    return g_defaultLocale;
}

} // namespace ElPlus
