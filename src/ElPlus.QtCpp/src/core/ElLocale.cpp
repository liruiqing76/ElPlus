#include "ElPlus/ElLocale.h"
#include "ElPlus/ElConfig.h"
#include "ElPlus/ElTokens.h"

#include <QFile>
#include <QJsonDocument>
#include <QJsonObject>

static void ensureElPlusLocaleResources() {
    Q_INIT_RESOURCE(elplus_tokens);
}

namespace ElPlus {

namespace {

const QStringList kNames = {
    QStringLiteral("zh-CN"), QStringLiteral("en-US"), QStringLiteral("zh-TW"),
    QStringLiteral("ja-JP"), QStringLiteral("ko-KR"), QStringLiteral("fr-FR"),
    QStringLiteral("de-DE"), QStringLiteral("es-ES")
};

QHash<QString, QHash<QString, QString>>& localeData() {
    static QHash<QString, QHash<QString, QString>> data;
    if (data.isEmpty()) {
        ensureElPlusLocaleResources();
        QFile file(QStringLiteral(":/elplus/data/locales.json"));
        if (!file.open(QIODevice::ReadOnly)) {
            throw ElTokenError(QStringLiteral("无法打开内置语言数据 :/elplus/data/locales.json"));
        }
        const QJsonDocument document = QJsonDocument::fromJson(file.readAll());
        const QJsonObject root = document.object();
        for (auto langIt = root.begin(); langIt != root.end(); ++langIt) {
            QHash<QString, QString> map;
            const QJsonObject entries = langIt.value().toObject();
            for (auto it = entries.begin(); it != entries.end(); ++it) {
                map.insert(it.key(), it.value().toString());
            }
            data.insert(langIt.key(), map);
        }
    }
    return data;
}

QHash<QString, ElLocale>& localeCache() {
    static QHash<QString, ElLocale> cache;
    return cache;
}

QString resolveBuiltinKey(const QString& name) {
    const QString normalized = name.trimmed();
    if (normalized.isEmpty()) {
        return QStringLiteral("zh-CN");
    }
    const QString lowered = normalized.toLower();
    if (lowered.startsWith(QLatin1String("zh"))) {
        if (lowered.contains(QLatin1String("tw")) || lowered.contains(QLatin1String("hk"))
            || lowered.contains(QLatin1String("hant"))) {
            return QStringLiteral("zh-TW");
        }
        return QStringLiteral("zh-CN");
    }
    const QList<QPair<QString, QString>> mapping = {
        {QStringLiteral("en"), QStringLiteral("en-US")},
        {QStringLiteral("ja"), QStringLiteral("ja-JP")},
        {QStringLiteral("ko"), QStringLiteral("ko-KR")},
        {QStringLiteral("fr"), QStringLiteral("fr-FR")},
        {QStringLiteral("de"), QStringLiteral("de-DE")},
        {QStringLiteral("es"), QStringLiteral("es-ES")},
    };
    for (const auto& pair : mapping) {
        if (lowered.startsWith(pair.first)) {
            return pair.second;
        }
    }
    return QStringLiteral("zh-CN");
}

} // namespace

ElLocale::ElLocale(const QString& name, const QHash<QString, QString>& data)
    : m_name(name), m_data(data) {}

QString ElLocale::text(const QString& key, const QString& fallback) const {
    const auto it = m_data.constFind(key);
    if (it != m_data.constEnd()) {
        return it.value();
    }
    return fallback.isEmpty() ? key : fallback;
}

ElLocale ElLocale::with(const QHash<QString, QString>& overrides, const QString& name) const {
    QHash<QString, QString> merged = m_data;
    for (auto it = overrides.begin(); it != overrides.end(); ++it) {
        merged.insert(it.key(), it.value());
    }
    return ElLocale(name.isEmpty() ? m_name : name, merged);
}

QStringList ElLocale::names() {
    return kNames;
}

ElLocale ElLocale::fromName(const QString& name) {
    const QString code = resolveBuiltinKey(name);
    auto& cache = localeCache();
    const auto it = cache.constFind(code);
    if (it != cache.constEnd()) {
        return it.value();
    }
    auto& data = localeData();
    ElLocale locale(code, data.value(code));
    cache.insert(code, locale);
    return locale;
}

ElLocale ElLocale::current() {
    return fromName(ElConfig::defaultLocale());
}

} // namespace ElPlus
