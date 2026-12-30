#include "ElPlus/ElIcons.h"
#include "ElPlus/ElTokens.h"

#include <QFile>
#include <QHash>
#include <QJsonArray>
#include <QJsonDocument>
#include <QJsonObject>
#include <QPainter>
#include <QPixmap>
#include <QRegularExpression>
#include <QSet>
#include <QSvgRenderer>

static void ensureElPlusIconResources() {
    Q_INIT_RESOURCE(elplus_tokens);
    Q_INIT_RESOURCE(elplus_icons);
}

namespace ElPlus {

namespace {

QString pascalToKebab(const QString& name) {
    QString result;
    for (int i = 0; i < name.size(); ++i) {
        const QChar ch = name.at(i);
        if (i > 0 && ch.isUpper()) {
            const QChar prev = name.at(i - 1);
            if (prev.isLower() || prev.isDigit()) {
                result.append(QLatin1Char('-'));
            }
        }
        result.append(ch.toLower());
    }
    return result;
}

struct IconStore {
    QSet<QString> names;
    QHash<QString, QByteArray> svgCache;
    QHash<QString, QPixmap> pixmapCache;
    bool initialized = false;

    void ensureInitialized() {
        if (initialized) {
            return;
        }
        ensureElPlusIconResources();
        QFile file(QStringLiteral(":/elplus/data/icons.json"));
        if (!file.open(QIODevice::ReadOnly)) {
            throw ElTokenError(QStringLiteral("无法打开图标清单 :/elplus/data/icons.json"));
        }
        const QJsonDocument document = QJsonDocument::fromJson(file.readAll());
        const QJsonArray array = document.object().value(QStringLiteral("icons")).toArray();
        for (const QJsonValue& value : array) {
            names.insert(value.toString());
        }
        initialized = true;
    }
};

IconStore& iconStore() {
    static IconStore store;
    return store;
}

} // namespace

QString ElIcons::canonicalName(const QString& name) {
    IconStore& store = iconStore();
    store.ensureInitialized();
    const QString raw = name.trimmed();
    if (raw.isEmpty()) {
        throw ElTokenError(QStringLiteral("图标名不能为空。"));
    }
    const QStringList candidates = {
        raw,
        pascalToKebab(raw),
        raw.toLower().replace(QLatin1Char('_'), QLatin1Char('-'))
    };
    for (const QString& candidate : candidates) {
        if (store.names.contains(candidate)) {
            return candidate;
        }
    }
    throw ElTokenError(QStringLiteral("未知图标: %1").arg(name));
}

bool ElIcons::has(const QString& name) {
    try {
        canonicalName(name);
        return true;
    } catch (const ElTokenError&) {
        return false;
    }
}

QStringList ElIcons::names() {
    IconStore& store = iconStore();
    store.ensureInitialized();
    QStringList list(store.names.cbegin(), store.names.cend());
    list.sort();
    return list;
}

QByteArray ElIcons::svgBytes(const QString& name) {
    IconStore& store = iconStore();
    const QString canonical = canonicalName(name);
    const auto cached = store.svgCache.constFind(canonical);
    if (cached != store.svgCache.constEnd()) {
        return cached.value();
    }
    QFile file(QStringLiteral(":/elplus/icons/%1.svg").arg(canonical));
    if (!file.open(QIODevice::ReadOnly)) {
        throw ElTokenError(QStringLiteral("无法读取图标 SVG: %1").arg(canonical));
    }
    const QByteArray data = file.readAll();
    store.svgCache.insert(canonical, data);
    return data;
}

QPixmap ElIcons::renderPixmap(const QString& name, const ElColor& color, int pixelSize) {
    IconStore& store = iconStore();
    const QString canonical = canonicalName(name);
    const int size = qMax(1, pixelSize);
    const QString key = QStringLiteral("%1|%2|%3").arg(canonical, color.toHex(), QString::number(size));
    const auto cached = store.pixmapCache.constFind(key);
    if (cached != store.pixmapCache.constEnd()) {
        return cached.value();
    }

    QByteArray svg = svgBytes(canonical);
    svg.replace("currentColor", color.toHex().toLatin1());
    QSvgRenderer renderer(svg);
    QPixmap pixmap(size, size);
    pixmap.fill(Qt::transparent);
    QPainter painter(&pixmap);
    painter.setRenderHint(QPainter::Antialiasing, true);
    renderer.render(&painter);
    painter.end();
    store.pixmapCache.insert(key, pixmap);
    return pixmap;
}

void ElIcons::paint(QPainter* painter, const QRectF& rect, const QString& name, const ElColor& color) {
    if (painter == nullptr) {
        return;
    }
    const int pixel = qMax(1, qRound(qMin(rect.width(), rect.height())));
    const QPixmap pixmap = renderPixmap(name, color, pixel);
    QRectF target(0, 0, pixmap.width(), pixmap.height());
    target.moveCenter(rect.center());
    painter->save();
    painter->setRenderHint(QPainter::SmoothPixmapTransform, true);
    painter->drawPixmap(target, pixmap, QRectF(pixmap.rect()));
    painter->restore();
}

void ElIcons::clearCache() {
    IconStore& store = iconStore();
    store.pixmapCache.clear();
}

} // namespace ElPlus
