#include "ElPlus/ElTheme.h"

#include <QJsonArray>
#include <QJsonValue>
#include <QList>
#include <functional>
#include <QSet>

namespace ElPlus {

QString themeModeName(ElThemeMode mode) {
    return mode == ElThemeMode::Dark ? QStringLiteral("Dark") : QStringLiteral("Light");
}

ElThemeMode parseThemeMode(const QString& text) {
    const QString normalized = ElPalette::normalizeMode(text);
    return normalized == QLatin1String("Dark") ? ElThemeMode::Dark : ElThemeMode::Light;
}

ElThemeNotifier::ElThemeNotifier(QObject* parent) : QObject(parent) {}

namespace {

std::optional<ElColor> parseOptionalColor(const QJsonValue& value, const QString& context) {
    if (value.isUndefined() || value.isNull()) {
        return std::nullopt;
    }
    if (!value.isString() || value.toString().isEmpty()) {
        throw ElTokenError(QStringLiteral("%1: 颜色必须为十六进制字符串").arg(context));
    }
    if (!ElColor::tryFromHex(value.toString(), nullptr)) {
        throw ElTokenError(QStringLiteral("%1: 无法解析颜色 %2").arg(context, value.toString()));
    }
    return ElColor::fromHex(value.toString());
}

ElColor requireColor(const QJsonValue& value, const QString& context) {
    const auto parsed = parseOptionalColor(value, context);
    if (!parsed.has_value()) {
        throw ElTokenError(QStringLiteral("%1: 颜色不能为空").arg(context));
    }
    return *parsed;
}

QJsonValue tokenValueToJson(const ElTokenValue& value) {
    switch (value.kind) {
    case ElTokenKind::Number:
        return QJsonValue(value.number);
    case ElTokenKind::Thickness:
        return QJsonArray{value.thickness.left, value.thickness.top,
                          value.thickness.right, value.thickness.bottom};
    case ElTokenKind::Font:
        return QJsonValue(value.text);
    case ElTokenKind::FontWeight:
        return QJsonValue(value.number);
    case ElTokenKind::Shadow:
        return QJsonObject{
            {QStringLiteral("blur"), value.shadow.blur},
            {QStringLiteral("depth"), value.shadow.depth},
            {QStringLiteral("direction"), value.shadow.direction},
            {QStringLiteral("opacity"), value.shadow.opacity},
            {QStringLiteral("color"), value.shadow.color.toHex(true)},
        };
    }
    return QJsonValue();
}

ElThemeSpec specFromExport(const QJsonObject& data) {
    const QString name = data.value(QStringLiteral("name")).toString();
    const QString mode = data.value(QStringLiteral("mode")).toString(QStringLiteral("Light"));
    ElThemeSpec spec = ElThemeSpec::create(
        name, mode, parseOptionalColor(data.value(QStringLiteral("primary")), name));
    spec.setDescription(data.value(QStringLiteral("description")).toString());
    if (data.contains(QStringLiteral("success")) || data.contains(QStringLiteral("warning"))
        || data.contains(QStringLiteral("danger")) || data.contains(QStringLiteral("info"))) {
        spec.setSemanticColors(parseOptionalColor(data.value(QStringLiteral("success")), name),
                               parseOptionalColor(data.value(QStringLiteral("warning")), name),
                               parseOptionalColor(data.value(QStringLiteral("danger")), name),
                               parseOptionalColor(data.value(QStringLiteral("info")), name));
    }
    const QString fontFamily = data.value(QStringLiteral("font_family")).toString();
    if (!fontFamily.isEmpty()) {
        spec.setFontFamily(fontFamily);
    }
    const auto& tokens = ElTokens::instance();
    const QJsonObject tokenMap = data.value(QStringLiteral("tokens")).toObject();
    for (auto it = tokenMap.begin(); it != tokenMap.end(); ++it) {
        const QJsonValue value = it.value();
        if (value.isObject() && value.toObject().contains(QStringLiteral("$ref"))) {
            spec.setTokenRef(it.key(), value.toObject().value(QStringLiteral("$ref")).toString());
        } else {
            spec.setToken(it.key(), tokens.normalizeValue(it.key(), value));
        }
    }
    const QJsonObject paddings = data.value(QStringLiteral("paddings")).toObject();
    for (auto it = paddings.begin(); it != paddings.end(); ++it) {
        spec.setToken(it.key(), ElTokenValue::fromThickness(
            ElTokens::normalizeThickness(it.value(), it.key())));
    }
    const QJsonObject colors = data.value(QStringLiteral("colors")).toObject();
    for (auto it = colors.begin(); it != colors.end(); ++it) {
        spec.setColor(it.key(), requireColor(it.value(), name));
    }
    const QJsonObject modeColors = data.value(QStringLiteral("mode_colors")).toObject();
    for (auto modeIt = modeColors.begin(); modeIt != modeColors.end(); ++modeIt) {
        const QJsonObject map = modeIt.value().toObject();
        for (auto it = map.begin(); it != map.end(); ++it) {
            spec.setColor(it.key(), requireColor(it.value(), name), modeIt.key());
        }
    }
    return spec;
}

struct ThemeRegistry {
    QList<ElThemeSpec> all;
    QHash<QString, ElThemeSpec> byName;
    bool initialized = false;
};

ThemeRegistry& registry() {
    static ThemeRegistry reg;
    if (!reg.initialized) {
        const QJsonArray themes = ElTokens::instance().builtinThemesJson();
        for (const QJsonValue& value : themes) {
            ElThemeSpec spec = specFromExport(value.toObject());
            const QString key = spec.name().trimmed().toLower();
            reg.byName.insert(key, spec);
            reg.all.append(spec);
        }
        reg.initialized = true;
    }
    return reg;
}

QStringList aliasCyclePath(const QStringList& stack, const QString& key) {
    QStringList parts = stack;
    parts.append(key);
    return parts;
}

struct ThemeState {
    bool initialized = false;
    bool applied = false;
    ElThemeSpec current;
    ElResolvedTheme resolved;
};

ThemeState& themeState() {
    static ThemeState state;
    if (!state.initialized) {
        state.current = ElBuiltInThemes::find(QStringLiteral("Light"));
        state.resolved = resolveTheme(state.current);
        state.initialized = true;
    }
    return state;
}

ElThemeNotifier* notifierInstance() {
    // 常驻单例：Qt 控件析构顺序不确定，通知器生命周期覆盖整个进程。
    static ElThemeNotifier* instance = new ElThemeNotifier();
    return instance;
}

} // namespace

ElThemeSpec ElThemeSpec::create(const QString& name, const QString& mode,
                                std::optional<ElColor> primary) {
    const QString trimmed = name.trimmed();
    if (trimmed.isEmpty()) {
        throw ElTokenError(QStringLiteral("主题名称不能为空。"));
    }
    ElThemeSpec spec;
    spec.m_name = trimmed;
    spec.m_mode = ElPalette::normalizeMode(mode);
    spec.m_primary = primary;
    return spec;
}

ElColor ElThemeSpec::primaryColor() const {
    return m_primary.has_value() ? *m_primary : ElColor::fromHex(QStringLiteral("#409EFF"));
}

ElThemeSpec& ElThemeSpec::setToken(const QString& key, const ElTokenValue& value) {
    TokenOverride entry;
    entry.isRef = false;
    entry.value = value;
    m_tokenOverrides.insert(key, entry);
    return *this;
}

ElThemeSpec& ElThemeSpec::setTokenRef(const QString& key, const QString& target) {
    TokenOverride entry;
    entry.isRef = true;
    entry.ref = target;
    m_tokenOverrides.insert(key, entry);
    return *this;
}

ElThemeSpec& ElThemeSpec::removeToken(const QString& key) {
    m_tokenOverrides.remove(key);
    return *this;
}

ElThemeSpec& ElThemeSpec::setColor(const QString& token, const ElColor& color,
                                   const QString& onlyForMode) {
    if (token.trimmed().isEmpty()) {
        throw ElTokenError(QStringLiteral("颜色令牌名不能为空。"));
    }
    if (onlyForMode.isEmpty()) {
        m_colorOverrides.insert(token, color);
    } else {
        const QString mode = ElPalette::normalizeMode(onlyForMode);
        m_modeColorOverrides[mode].insert(token, color);
    }
    return *this;
}

ElThemeSpec& ElThemeSpec::setPadding(const QString& key, double left, double top,
                                     double right, double bottom) {
    return setToken(key, ElTokenValue::fromThickness(ElThickness(left, top, right, bottom)));
}

ElThemeSpec& ElThemeSpec::setDescription(const QString& description) {
    m_description = description;
    return *this;
}

ElThemeSpec& ElThemeSpec::setFontFamily(const QString& family) {
    m_fontFamily = family;
    return *this;
}

ElThemeSpec& ElThemeSpec::setSemanticColors(std::optional<ElColor> success,
                                            std::optional<ElColor> warning,
                                            std::optional<ElColor> danger,
                                            std::optional<ElColor> info) {
    m_success = success;
    m_warning = warning;
    m_danger = danger;
    m_info = info;
    return *this;
}

ElThemeSpec ElThemeSpec::withDescription(const QString& description) const {
    ElThemeSpec copy = *this;
    copy.m_description = description;
    return copy;
}

ElThemeSpec ElThemeSpec::withMode(const QString& mode) const {
    const QString normalized = ElPalette::normalizeMode(mode);
    if (normalized == m_mode) {
        return *this;
    }
    ElThemeSpec copy = *this;
    copy.m_mode = normalized;
    return copy;
}

ElThemeSpec ElThemeSpec::withPrimary(const ElColor& color) const {
    ElThemeSpec copy = *this;
    copy.m_primary = color;
    return copy;
}

ElThemeSpec ElThemeSpec::withPrimary(const QString& hex) const {
    return withPrimary(ElColor::fromHex(hex));
}

ElThemeSpec ElThemeSpec::withSemanticColors(std::optional<ElColor> success,
                                            std::optional<ElColor> warning,
                                            std::optional<ElColor> danger,
                                            std::optional<ElColor> info) const {
    ElThemeSpec copy = *this;
    copy.m_success = success;
    copy.m_warning = warning;
    copy.m_danger = danger;
    copy.m_info = info;
    return copy;
}

ElThemeSpec ElThemeSpec::withColor(const QString& token, const ElColor& color,
                                   const QString& onlyForMode) const {
    ElThemeSpec copy = *this;
    copy.setColor(token, color, onlyForMode);
    return copy;
}

ElThemeSpec ElThemeSpec::withToken(const QString& key, const ElTokenValue& value) const {
    ElThemeSpec copy = *this;
    copy.setToken(key, value);
    return copy;
}

ElThemeSpec ElThemeSpec::withTokenRef(const QString& key, const QString& target) const {
    ElThemeSpec copy = *this;
    copy.setTokenRef(key, target);
    return copy;
}

ElThemeSpec ElThemeSpec::withToken(const QString& key, double value) const {
    return withToken(key, ElTokenValue::fromNumber(value));
}

ElThemeSpec ElThemeSpec::withPadding(const QString& key, double all) const {
    return withPadding(key, all, all, all, all);
}

ElThemeSpec ElThemeSpec::withPadding(const QString& key, double horizontal, double vertical) const {
    return withPadding(key, horizontal, vertical, horizontal, vertical);
}

ElThemeSpec ElThemeSpec::withPadding(const QString& key, double left, double top,
                                     double right, double bottom) const {
    return withToken(key, ElTokenValue::fromThickness(ElThickness(left, top, right, bottom)));
}

ElThemeSpec ElThemeSpec::withFontFamily(const QString& family) const {
    ElThemeSpec copy = *this;
    copy.m_fontFamily = family;
    return copy;
}

ElThemeSpec ElThemeSpec::withoutToken(const QString& key) const {
    if (!m_tokenOverrides.contains(key)) {
        return *this;
    }
    ElThemeSpec copy = *this;
    copy.m_tokenOverrides.remove(key);
    return copy;
}

QJsonObject ElThemeSpec::toJson() const {
    QJsonObject object;
    object.insert(QStringLiteral("name"), m_name);
    object.insert(QStringLiteral("description"), m_description);
    object.insert(QStringLiteral("mode"), m_mode);
    object.insert(QStringLiteral("primary"), m_primary.has_value() ? QJsonValue(m_primary->toHex(true)) : QJsonValue());
    object.insert(QStringLiteral("success"), m_success.has_value() ? QJsonValue(m_success->toHex(true)) : QJsonValue());
    object.insert(QStringLiteral("warning"), m_warning.has_value() ? QJsonValue(m_warning->toHex(true)) : QJsonValue());
    object.insert(QStringLiteral("danger"), m_danger.has_value() ? QJsonValue(m_danger->toHex(true)) : QJsonValue());
    object.insert(QStringLiteral("info"), m_info.has_value() ? QJsonValue(m_info->toHex(true)) : QJsonValue());
    object.insert(QStringLiteral("fontFamily"), m_fontFamily.isEmpty() ? QJsonValue() : QJsonValue(m_fontFamily));

    QJsonObject tokenOverrides;
    for (auto it = m_tokenOverrides.begin(); it != m_tokenOverrides.end(); ++it) {
        if (it.value().isRef) {
            tokenOverrides.insert(it.key(), QJsonObject{{QStringLiteral("$ref"), it.value().ref}});
        } else {
            tokenOverrides.insert(it.key(), tokenValueToJson(it.value().value));
        }
    }
    object.insert(QStringLiteral("tokenOverrides"), tokenOverrides);

    QJsonObject colorOverrides;
    for (auto it = m_colorOverrides.begin(); it != m_colorOverrides.end(); ++it) {
        colorOverrides.insert(it.key(), it.value().toHex(true));
    }
    object.insert(QStringLiteral("colorOverrides"), colorOverrides);

    QJsonObject modeColors;
    for (auto modeIt = m_modeColorOverrides.begin(); modeIt != m_modeColorOverrides.end(); ++modeIt) {
        QJsonObject map;
        for (auto it = modeIt.value().begin(); it != modeIt.value().end(); ++it) {
            map.insert(it.key(), it.value().toHex(true));
        }
        modeColors.insert(modeIt.key(), map);
    }
    object.insert(QStringLiteral("modeColorOverrides"), modeColors);
    return object;
}

ElThemeSpec ElThemeSpec::fromJson(const QJsonObject& object) {
    const QString name = object.value(QStringLiteral("name")).toString();
    if (name.trimmed().isEmpty()) {
        throw ElTokenError(QStringLiteral("主题 JSON 缺少 name 字段。"));
    }
    ElThemeSpec spec = ElThemeSpec::create(
        name,
        object.value(QStringLiteral("mode")).toString(QStringLiteral("Light")),
        parseOptionalColor(object.value(QStringLiteral("primary")), name));
    spec.setDescription(object.value(QStringLiteral("description")).toString());
    spec.setSemanticColors(parseOptionalColor(object.value(QStringLiteral("success")), name),
                           parseOptionalColor(object.value(QStringLiteral("warning")), name),
                           parseOptionalColor(object.value(QStringLiteral("danger")), name),
                           parseOptionalColor(object.value(QStringLiteral("info")), name));
    const QString font = object.value(QStringLiteral("fontFamily")).toString();
    if (!font.isEmpty()) {
        spec.setFontFamily(font);
    }
    const QJsonObject tokenOverrides = object.value(QStringLiteral("tokenOverrides")).toObject();
    for (auto it = tokenOverrides.begin(); it != tokenOverrides.end(); ++it) {
        const QJsonValue value = it.value();
        if (value.isObject() && value.toObject().contains(QStringLiteral("$ref"))) {
            spec.setTokenRef(it.key(), value.toObject().value(QStringLiteral("$ref")).toString());
        } else {
            spec.setToken(it.key(), ElTokens::instance().normalizeValue(it.key(), value));
        }
    }
    const QJsonObject colors = object.value(QStringLiteral("colorOverrides")).toObject();
    for (auto it = colors.begin(); it != colors.end(); ++it) {
        spec.setColor(it.key(), requireColor(it.value(), name));
    }
    const QJsonObject modeColors = object.value(QStringLiteral("modeColorOverrides")).toObject();
    for (auto modeIt = modeColors.begin(); modeIt != modeColors.end(); ++modeIt) {
        const QJsonObject map = modeIt.value().toObject();
        for (auto it = map.begin(); it != map.end(); ++it) {
            spec.setColor(it.key(), requireColor(it.value(), name), modeIt.key());
        }
    }
    return spec;
}

const ElTokenValue& ElResolvedTheme::token(const QString& key) const {
    const auto it = tokens.constFind(key);
    if (it == tokens.constEnd()) {
        throw ElTokenError(QStringLiteral("未知令牌: %1").arg(key));
    }
    return it.value();
}

ElResolvedTheme resolveTheme(const ElThemeSpec& spec) {
    const auto& store = ElTokens::instance();

    const ElColor primary = spec.primary().has_value()
        ? *spec.primary() : ElColor::fromHex(QStringLiteral("#409EFF"));
    const ElColor success = spec.success().has_value()
        ? *spec.success() : ElColor::fromHex(QStringLiteral("#67C23A"));
    const ElColor warning = spec.warning().has_value()
        ? *spec.warning() : ElColor::fromHex(QStringLiteral("#E6A23C"));
    const ElColor danger = spec.danger().has_value()
        ? *spec.danger() : ElColor::fromHex(QStringLiteral("#F56C6C"));
    const ElColor info = spec.info().has_value()
        ? *spec.info() : ElColor::fromHex(QStringLiteral("#909399"));

    ElPalette palette = ElPalette::create(spec.mode(), primary, success, warning, danger, info);
    for (auto it = spec.colorOverrides().begin(); it != spec.colorOverrides().end(); ++it) {
        palette.setColor(it.key(), it.value());
    }
    const auto modeOverrides = spec.modeColorOverrides().value(spec.mode());
    for (auto it = modeOverrides.begin(); it != modeOverrides.end(); ++it) {
        palette.setColor(it.key(), it.value());
    }

    // 构造源表：默认值 + 默认别名 + 主题覆盖。
    QHash<QString, ElTokenValue> values = store.defaults();
    QHash<QString, QString> refs = store.defaultAliases();

    if (!spec.fontFamily().isEmpty()) {
        values.insert(QStringLiteral("ElFontFamily"), ElTokenValue::fromFont(spec.fontFamily()));
        refs.remove(QStringLiteral("ElFontFamily"));
    }

    for (auto it = spec.tokenOverrides().begin(); it != spec.tokenOverrides().end(); ++it) {
        const QString key = it.key();
        if (!store.kinds().contains(key)) {
            throw ElTokenError(QStringLiteral("未知令牌: %1").arg(key));
        }
        const ElTokenKind expected = store.kinds().value(key);
        const ElThemeSpec::TokenOverride& override = it.value();
        if (override.isRef) {
            if (!store.kinds().contains(override.ref)) {
                throw ElTokenError(QStringLiteral("令牌 %1 的别名目标不存在: %2").arg(key, override.ref));
            }
            if (store.kinds().value(override.ref) != expected) {
                throw ElTokenError(QStringLiteral("令牌 %1 别名类型不匹配: %2").arg(key, override.ref));
            }
            refs.insert(key, override.ref);
            values.remove(key);
        } else {
            ElTokenValue value = override.value;
            if (expected == ElTokenKind::Thickness && value.kind == ElTokenKind::Number) {
                value = ElTokenValue::fromThickness(ElThickness(value.number));
            }
            if (value.kind != expected) {
                throw ElTokenError(QStringLiteral("令牌 %1 类型不符").arg(key));
            }
            values.insert(key, value);
            refs.remove(key);
        }
    }

    QHash<QString, ElTokenValue> resolved;
    std::function<ElTokenValue(const QString&, const QStringList&)> resolveKey;
    resolveKey = [&](const QString& key, const QStringList& stack) -> ElTokenValue {
        const auto cached = resolved.constFind(key);
        if (cached != resolved.constEnd()) {
            return cached.value();
        }
        if (stack.contains(key)) {
            const QStringList cycle = aliasCyclePath(stack, key);
            throw ElTokenError(QStringLiteral("令牌别名环: %1").arg(cycle.join(QStringLiteral(" -> "))));
        }
        ElTokenValue result;
        if (refs.contains(key)) {
            const QString target = refs.value(key);
            if (!store.kinds().contains(target)) {
                throw ElTokenError(QStringLiteral("未知令牌别名: %1 -> %2").arg(key, target));
            }
            if (store.kinds().value(target) != store.kinds().value(key)) {
                throw ElTokenError(QStringLiteral("令牌 %1 别名类型不匹配: %2").arg(key, target));
            }
            result = resolveKey(target, aliasCyclePath(stack, key));
        } else if (values.contains(key)) {
            result = values.value(key);
        } else {
            throw ElTokenError(QStringLiteral("未知令牌: %1").arg(key));
        }
        resolved.insert(key, result);
        return result;
    };

    const QStringList allKeys = store.kinds().keys();
    for (const QString& key : allKeys) {
        resolveKey(key, QStringList());
    }

    ElResolvedTheme theme;
    theme.palette = palette;
    theme.tokens = resolved;
    theme.spec = spec;
    return theme;
}

QList<ElThemeSpec> ElBuiltInThemes::all() {
    return registry().all;
}

ElThemeSpec ElBuiltInThemes::find(const QString& name) {
    const auto found = tryFind(name);
    if (!found.has_value()) {
        throw ElTokenError(QStringLiteral("未找到名为 '%1' 的主题。").arg(name));
    }
    return *found;
}

std::optional<ElThemeSpec> ElBuiltInThemes::tryFind(const QString& name) {
    ThemeRegistry& reg = registry();
    const auto it = reg.byName.constFind(name.trimmed().toLower());
    if (it == reg.byName.constEnd()) {
        return std::nullopt;
    }
    return it.value();
}

void ElBuiltInThemes::registerTheme(const ElThemeSpec& spec) {
    ThemeRegistry& reg = registry();
    const QString key = spec.name().trimmed().toLower();
    const auto existing = reg.byName.constFind(key);
    if (existing != reg.byName.constEnd()) {
        for (int i = 0; i < reg.all.size(); ++i) {
            if (reg.all.at(i).name().trimmed().toLower() == key) {
                reg.all[i] = spec;
                break;
            }
        }
    } else {
        reg.all.append(spec);
    }
    reg.byName.insert(key, spec);
}

bool ElTheme::isApplied() {
    return themeState().applied;
}

ElThemeSpec ElTheme::currentTheme() {
    return themeState().current;
}

ElThemeMode ElTheme::mode() {
    return themeState().resolved.spec.modeEnum();
}

ElColor ElTheme::primaryColor() {
    return themeState().current.primaryColor();
}

ElPalette ElTheme::palette() {
    return themeState().resolved.palette;
}

QHash<QString, ElTokenValue> ElTheme::tokens() {
    return themeState().resolved.tokens;
}

const ElTokenValue& ElTheme::token(const QString& key) {
    return themeState().resolved.token(key);
}

double ElTheme::number(const QString& key) {
    const ElTokenValue& value = token(key);
    if (value.kind == ElTokenKind::Number) {
        return value.number;
    }
    throw ElTokenError(QStringLiteral("令牌 %1 不是数值").arg(key));
}

ElThickness ElTheme::thickness(const QString& key) {
    const ElTokenValue& value = token(key);
    if (value.kind == ElTokenKind::Thickness) {
        return value.thickness;
    }
    throw ElTokenError(QStringLiteral("令牌 %1 不是四边值").arg(key));
}

ElShadow ElTheme::shadow(const QString& key) {
    const ElTokenValue& value = token(key);
    if (value.kind == ElTokenKind::Shadow) {
        return value.shadow;
    }
    throw ElTokenError(QStringLiteral("令牌 %1 不是阴影").arg(key));
}

QString ElTheme::font(const QString& key) {
    const ElTokenValue& value = token(key);
    if (value.kind == ElTokenKind::Font) {
        return value.text;
    }
    throw ElTokenError(QStringLiteral("令牌 %1 不是字体族").arg(key));
}

QColor ElTheme::color(const QString& name) {
    return themeState().resolved.palette.color(name).toQColor();
}

void ElTheme::apply(const ElThemeSpec& spec) {
    applySpec(spec);
}

void ElTheme::apply(const QString& themeName) {
    applySpec(ElBuiltInThemes::find(themeName));
}

void ElTheme::apply(const QString& themeName, const QString& mode, const QString& primaryHex) {
    ElThemeSpec spec = ElBuiltInThemes::find(themeName);
    if (!mode.isEmpty()) {
        spec = spec.withMode(mode);
    }
    if (!primaryHex.isEmpty()) {
        spec = spec.withPrimary(primaryHex);
    }
    applySpec(spec);
}

void ElTheme::setMode(ElThemeMode value) {
    const ElThemeSpec current = themeState().current;
    const ElThemeSpec next = current.withMode(themeModeName(value));
    if (next.mode() == current.mode()) {
        return;
    }
    applySpec(next);
}

void ElTheme::setPrimaryColor(const ElColor& color) {
    const ElThemeSpec current = themeState().current;
    const ElThemeSpec next = current.withPrimary(color);
    if (current.primary().has_value() && *current.primary() == color) {
        return;
    }
    applySpec(next);
}

void ElTheme::setToken(const QString& key, const ElTokenValue& value) {
    applySpec(themeState().current.withToken(key, value));
}

void ElTheme::setToken(const QString& key, double value) {
    applySpec(themeState().current.withToken(key, value));
}

void ElTheme::setToken(const QString& key, const ElThickness& value) {
    applySpec(themeState().current.withToken(key, ElTokenValue::fromThickness(value)));
}

void ElTheme::clearToken(const QString& key) {
    const ElThemeSpec current = themeState().current;
    if (!current.tokenOverrides().contains(key)) {
        return;
    }
    applySpec(current.withoutToken(key));
}

ElThemeMode ElTheme::toggle() {
    const ElThemeMode next = mode() == ElThemeMode::Light ? ElThemeMode::Dark : ElThemeMode::Light;
    setMode(next);
    return next;
}

ElThemeNotifier* ElTheme::notifier() {
    return notifierInstance();
}

QJsonObject ElTheme::serialize(const ElThemeSpec& spec) {
    return spec.toJson();
}

ElThemeSpec ElTheme::deserialize(const QJsonObject& object) {
    return ElThemeSpec::fromJson(object);
}

QJsonObject ElTheme::currentSerialized() {
    return themeState().current.toJson();
}

void ElTheme::applySpec(const ElThemeSpec& spec) {
    // 先完成全部解析校验，成功后再替换全局状态，保证失败原子。
    ElResolvedTheme resolved = resolveTheme(spec);
    ThemeState& state = themeState();
    state.current = spec;
    state.resolved = resolved;
    state.applied = true;
    emit notifierInstance()->changed();
}

} // namespace ElPlus
