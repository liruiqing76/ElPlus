#include "ElPlus/ElTokens.h"

#include <QFile>
#include <QJsonArray>
#include <QJsonDocument>
#include <QJsonObject>
#include <QSet>

// 静态库资源需要显式初始化，确保链接器保留 qrc 生成对象。
static void ensureElPlusResources() {
    Q_INIT_RESOURCE(elplus_tokens);
    Q_INIT_RESOURCE(elplus_icons);
}

namespace ElPlus {

const QString ElTokenKeys::FontFamily = QStringLiteral("ElFontFamily");
const QString ElTokenKeys::FontFamilyMono = QStringLiteral("ElFontFamilyMono");
const QString ElTokenKeys::FontSizeExtraSmall = QStringLiteral("ElFontSizeExtraSmall");
const QString ElTokenKeys::FontSizeSmall = QStringLiteral("ElFontSizeSmall");
const QString ElTokenKeys::FontSizeBase = QStringLiteral("ElFontSizeBase");
const QString ElTokenKeys::FontSizeMedium = QStringLiteral("ElFontSizeMedium");
const QString ElTokenKeys::FontSizeLarge = QStringLiteral("ElFontSizeLarge");
const QString ElTokenKeys::FontSizeExtraLarge = QStringLiteral("ElFontSizeExtraLarge");
const QString ElTokenKeys::ControlHeightSmall = QStringLiteral("ElControlHeightSmall");
const QString ElTokenKeys::ControlHeightDefault = QStringLiteral("ElControlHeightDefault");
const QString ElTokenKeys::ControlHeightLarge = QStringLiteral("ElControlHeightLarge");
const QString ElTokenKeys::CornerRadiusSmall = QStringLiteral("ElCornerRadiusSmall");
const QString ElTokenKeys::CornerRadiusBase = QStringLiteral("ElCornerRadiusBase");
const QString ElTokenKeys::CornerRadiusLarge = QStringLiteral("ElCornerRadiusLarge");
const QString ElTokenKeys::CornerRadiusRound = QStringLiteral("ElCornerRadiusRound");
const QString ElTokenKeys::SpacingXs = QStringLiteral("ElSpacingXs");
const QString ElTokenKeys::SpacingSm = QStringLiteral("ElSpacingSm");
const QString ElTokenKeys::SpacingMd = QStringLiteral("ElSpacingMd");
const QString ElTokenKeys::SpacingLg = QStringLiteral("ElSpacingLg");
const QString ElTokenKeys::SpacingXl = QStringLiteral("ElSpacingXl");
const QString ElTokenKeys::SpacingXxl = QStringLiteral("ElSpacingXxl");
const QString ElTokenKeys::ButtonPaddingSmall = QStringLiteral("ElButtonPaddingSmall");
const QString ElTokenKeys::ButtonPaddingDefault = QStringLiteral("ElButtonPaddingDefault");
const QString ElTokenKeys::ButtonPaddingLarge = QStringLiteral("ElButtonPaddingLarge");
const QString ElTokenKeys::InputPaddingSmall = QStringLiteral("ElInputPaddingSmall");
const QString ElTokenKeys::InputPaddingDefault = QStringLiteral("ElInputPaddingDefault");
const QString ElTokenKeys::InputPaddingLarge = QStringLiteral("ElInputPaddingLarge");
const QString ElTokenKeys::CardPadding = QStringLiteral("ElCardPadding");
const QString ElTokenKeys::PopupPadding = QStringLiteral("ElPopupPadding");

ElTokenValue ElTokenValue::fromNumber(double value) {
    ElTokenValue result;
    result.kind = ElTokenKind::Number;
    result.number = value;
    return result;
}

ElTokenValue ElTokenValue::fromThickness(const ElThickness& value) {
    ElTokenValue result;
    result.kind = ElTokenKind::Thickness;
    result.thickness = value;
    return result;
}

ElTokenValue ElTokenValue::fromShadow(const ElShadow& value) {
    ElTokenValue result;
    result.kind = ElTokenKind::Shadow;
    result.shadow = value;
    return result;
}

ElTokenValue ElTokenValue::fromFont(const QString& value) {
    ElTokenValue result;
    result.kind = ElTokenKind::Font;
    result.text = value;
    return result;
}

namespace {

ElTokenKind parseKind(const QString& type, const QString& key) {
    if (type == QLatin1String("number") || type == QLatin1String("radius")
        || type == QLatin1String("fontweight")) {
        return ElTokenKind::Number;
    }
    if (type == QLatin1String("thickness")) {
        return ElTokenKind::Thickness;
    }
    if (type == QLatin1String("font")) {
        return ElTokenKind::Font;
    }
    if (type == QLatin1String("shadow")) {
        return ElTokenKind::Shadow;
    }
    throw ElTokenError(QStringLiteral("令牌 %1 声明了未知类型: %2").arg(key, type));
}

ElColor parseShadowColor(const QJsonValue& value) {
    if (value.isString()) {
        const QString text = value.toString();
        if (text.compare(QLatin1String("black"), Qt::CaseInsensitive) == 0) {
            return ElColor(255, 0, 0, 0);
        }
        if (text.compare(QLatin1String("white"), Qt::CaseInsensitive) == 0) {
            return ElColor(255, 255, 255, 255);
        }
        if (!ElColor::tryFromHex(text, nullptr)) {
            throw ElTokenError(QStringLiteral("阴影颜色格式非法: %1").arg(text));
        }
        return ElColor::fromHex(text);
    }
    return ElColor(255, 0, 0, 0);
}

ElShadow parseShadowSpec(const QJsonObject& rule) {
    ElShadow spec;
    spec.blur = rule.value(QStringLiteral("blur")).toDouble(0);
    spec.depth = rule.value(QStringLiteral("depth")).toDouble(0);
    spec.direction = rule.value(QStringLiteral("direction")).toDouble(270);
    spec.opacity = rule.value(QStringLiteral("opacity")).toDouble(0.12);
    spec.color = parseShadowColor(rule.value(QStringLiteral("color")));
    return spec;
}

int fontWeightFromName(const QString& name) {
    const QString lowered = name.trimmed().toLower();
    if (lowered == QLatin1String("light")) return 300;
    if (lowered == QLatin1String("normal") || lowered == QLatin1String("regular")) return 400;
    if (lowered == QLatin1String("medium")) return 500;
    if (lowered == QLatin1String("semibold") || lowered == QLatin1String("semi-bold")) return 600;
    if (lowered == QLatin1String("bold")) return 700;
    return -1;
}

} // namespace

ElThickness ElTokens::normalizeThickness(const QJsonValue& value, const QString& key) {
    auto readNumber = [&key](const QJsonValue& item) -> double {
        if (!item.isDouble()) {
            throw ElTokenError(QStringLiteral("令牌 %1 的四边值必须为数值").arg(key));
        }
        return item.toDouble();
    };
    if (value.isDouble()) {
        return ElThickness(value.toDouble());
    }
    if (value.isArray()) {
        const QJsonArray array = value.toArray();
        if (array.size() == 1) {
            return ElThickness(readNumber(array.at(0)));
        }
        if (array.size() == 2) {
            const double horizontal = readNumber(array.at(0));
            const double vertical = readNumber(array.at(1));
            return ElThickness(horizontal, vertical, horizontal, vertical);
        }
        if (array.size() == 4) {
            return ElThickness(readNumber(array.at(0)), readNumber(array.at(1)),
                               readNumber(array.at(2)), readNumber(array.at(3)));
        }
    }
    throw ElTokenError(QStringLiteral("令牌 %1 需要四边值（1 / 2 / 4 个数值）").arg(key));
}

ElTokenValue ElTokens::normalizeValue(const QString& key, const QJsonValue& value) const {
    if (!m_kinds.contains(key)) {
        throw ElTokenError(QStringLiteral("未知令牌: %1。可覆盖的令牌见 Primitives 与 ElComponentTokens。").arg(key));
    }
    const ElTokenKind kind = m_kinds.value(key);
    switch (kind) {
    case ElTokenKind::Number: {
        if (value.isString()) {
            const int weight = fontWeightFromName(value.toString());
            if (weight >= 0) {
                return ElTokenValue::fromNumber(weight);
            }
            throw ElTokenError(QStringLiteral("令牌 %1 收到未知字重: %2").arg(key, value.toString()));
        }
        if (!value.isDouble()) {
            throw ElTokenError(QStringLiteral("令牌 %1 需要数值").arg(key));
        }
        return ElTokenValue::fromNumber(value.toDouble());
    }
    case ElTokenKind::Thickness:
        return ElTokenValue::fromThickness(normalizeThickness(value, key));
    case ElTokenKind::Font:
        if (!value.isString()) {
            throw ElTokenError(QStringLiteral("令牌 %1 需要字体族字符串").arg(key));
        }
        return ElTokenValue::fromFont(value.toString());
    case ElTokenKind::FontWeight: {
        if (value.isString()) {
            const int weight = fontWeightFromName(value.toString());
            if (weight >= 0) {
                return ElTokenValue::fromNumber(weight);
            }
            throw ElTokenError(QStringLiteral("令牌 %1 收到未知字重: %2").arg(key, value.toString()));
        }
        if (!value.isDouble()) {
            throw ElTokenError(QStringLiteral("令牌 %1 需要字重数值").arg(key));
        }
        return ElTokenValue::fromNumber(value.toDouble());
    }
    case ElTokenKind::Shadow: {
        if (value.isString()) {
            return ElTokenValue::fromShadow(shadow(value.toString()));
        }
        if (!value.isObject()) {
            throw ElTokenError(QStringLiteral("令牌 %1 需要阴影规格").arg(key));
        }
        return ElTokenValue::fromShadow(parseShadowSpec(value.toObject()));
    }
    }
    throw ElTokenError(QStringLiteral("未知令牌类型: %1").arg(key));
}

ElTokenValue ElTokens::normalizeNumber(const QString& key, double value) {
    if (!instance().m_kinds.contains(key)) {
        throw ElTokenError(QStringLiteral("未知令牌: %1").arg(key));
    }
    return ElTokenValue::fromNumber(value);
}

ElTokens::ElTokens() {
    load();
}

const ElTokens& ElTokens::instance() {
    static const ElTokens tokens;
    return tokens;
}

void ElTokens::load() {
    ensureElPlusResources();
    QFile file(QStringLiteral(":/elplus/data/tokens.json"));
    if (!file.open(QIODevice::ReadOnly)) {
        throw ElTokenError(QStringLiteral("无法打开内置令牌数据 :/elplus/data/tokens.json"));
    }
    QJsonParseError error{};
    const QJsonDocument document = QJsonDocument::fromJson(file.readAll(), &error);
    if (error.error != QJsonParseError::NoError || !document.isObject()) {
        throw ElTokenError(QStringLiteral("解析 tokens.json 失败: %1").arg(error.errorString()));
    }
    m_doc = document.object();

    const QJsonObject keys = m_doc.value(QStringLiteral("token_keys")).toObject();
    for (auto it = keys.begin(); it != keys.end(); ++it) {
        m_tokenKeys.insert(it.key(), it.value().toString());
    }

    const QJsonObject primitives = m_doc.value(QStringLiteral("primitives")).toObject();
    for (auto it = primitives.begin(); it != primitives.end(); ++it) {
        const QJsonObject rule = it.value().toObject();
        const ElTokenKind kind = parseKind(rule.value(QStringLiteral("type")).toString(), it.key());
        m_kinds.insert(it.key(), kind);
        m_defaults.insert(it.key(), normalizeValue(it.key(), rule.value(QStringLiteral("value"))));
    }

    const QJsonObject shadows = m_doc.value(QStringLiteral("shadows")).toObject();
    for (auto it = shadows.begin(); it != shadows.end(); ++it) {
        const ElShadow spec = parseShadowSpec(it.value().toObject());
        m_shadows.insert(it.key(), spec);
        m_kinds.insert(it.key(), ElTokenKind::Shadow);
        m_defaults.insert(it.key(), ElTokenValue::fromShadow(spec));
    }

    const QJsonObject components = m_doc.value(QStringLiteral("components")).toObject();
    // 先记录原始声明类型 / 别名，再沿别名链解析最终类型。
    QHash<QString, QString> aliasOf;
    QHash<QString, QString> rawKind;
    for (auto it = components.begin(); it != components.end(); ++it) {
        const QJsonObject rule = it.value().toObject();
        if (rule.contains(QStringLiteral("ref"))) {
            aliasOf.insert(it.key(), rule.value(QStringLiteral("ref")).toString());
            rawKind.insert(it.key(), QString());
        } else {
            const ElTokenKind kind = parseKind(rule.value(QStringLiteral("type")).toString(), it.key());
            rawKind.insert(it.key(), rule.value(QStringLiteral("type")).toString());
            m_kinds.insert(it.key(), kind);
            m_defaults.insert(it.key(), normalizeValue(it.key(), rule.value(QStringLiteral("value"))));
        }
    }
    m_defaultAliases = aliasOf;
    for (auto it = aliasOf.begin(); it != aliasOf.end(); ++it) {
        const QString key = it.key();
        const QString target = it.value();
        if (!rawKind.contains(target) && !m_kinds.contains(target)) {
            throw ElTokenError(QStringLiteral("令牌 %1 的别名目标不存在: %2").arg(key, target));
        }
        QString cursor = target;
        QSet<QString> visited{key};
        while (aliasOf.contains(cursor)) {
            if (visited.contains(cursor)) {
                throw ElTokenError(QStringLiteral("令牌别名环: %1 -> %2").arg(key, cursor));
            }
            visited.insert(cursor);
            cursor = aliasOf.value(cursor);
        }
        if (!m_kinds.contains(cursor)) {
            throw ElTokenError(QStringLiteral("令牌 %1 的别名目标不存在: %2").arg(key, cursor));
        }
        m_kinds.insert(key, m_kinds.value(cursor));
    }
}

QString ElTokens::generatedBy() const {
    return m_doc.value(QStringLiteral("generated_by")).toString();
}

QHash<QString, QString> ElTokens::tokenKeys() const {
    return m_tokenKeys;
}

ElShadow ElTokens::shadow(const QString& name) const {
    const auto it = m_shadows.constFind(name);
    if (it == m_shadows.constEnd()) {
        throw ElTokenError(QStringLiteral("未知阴影令牌: %1").arg(name));
    }
    return it.value();
}

QJsonArray ElTokens::builtinThemesJson() const {
    return m_doc.value(QStringLiteral("themes")).toArray();
}

} // namespace ElPlus
