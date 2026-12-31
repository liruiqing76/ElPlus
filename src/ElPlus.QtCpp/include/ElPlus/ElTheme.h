#pragma once

#include "ElPalette.h"
#include "ElTokens.h"

#include <QJsonObject>
#include <QObject>
#include <QString>
#include <optional>

namespace ElPlus {

/** @brief 主题模式（对应 Element Plus 的浅色 / html.dark）。 */
enum class ElThemeMode {
    Light,
    Dark
};

/** @brief 模式转字符串（`Light` / `Dark`）。 */
QString themeModeName(ElThemeMode mode);
/** @brief 字符串转主题模式；非法值抛 ElTokenError。 */
ElThemeMode parseThemeMode(const QString& text);

/** @brief 主题引擎变化通知器（信号 changed 在主题成功应用后发出）。 */
class ElThemeNotifier : public QObject {
    Q_OBJECT
public:
    explicit ElThemeNotifier(QObject* parent = nullptr);
signals:
    /** @brief 主题已成功应用（所有自绘控件连接此信号后自动重绘）。 */
    void changed();
};

/**
 * @brief 一套主题的不可变数据描述。
 *
 * 组成：模式、5 个语义种子色、颜色令牌覆盖（可按模式区分）、标量 / 组件令牌覆盖、
 * 可选字体族覆盖。所有 with* 方法返回新实例，原实例不变，便于「基础主题 + 差异化覆盖」派生。
 */
class ElThemeSpec {
public:
    ElThemeSpec() = default;

    /**
     * @brief 创建主题规格。
     * @param name 主题名（不可为空）。
     * @param mode `Light` / `Dark`。
     * @param primary 可选主色。
     * @throws ElTokenError 名称为空或模式 / 颜色非法。
     */
    static ElThemeSpec create(const QString& name,
                              const QString& mode = QStringLiteral("Light"),
                              std::optional<ElColor> primary = std::nullopt);

    QString name() const { return m_name; }
    QString description() const { return m_description; }
    QString mode() const { return m_mode; }
    ElThemeMode modeEnum() const { return parseThemeMode(m_mode); }
    std::optional<ElColor> primary() const { return m_primary; }
    std::optional<ElColor> success() const { return m_success; }
    std::optional<ElColor> warning() const { return m_warning; }
    std::optional<ElColor> danger() const { return m_danger; }
    std::optional<ElColor> info() const { return m_info; }
    QString fontFamily() const { return m_fontFamily; }
    ElColor primaryColor() const;

    /** @brief 覆盖令牌（数值 / 四边值 / 字体）；别名请用 withTokenRef。 */
    ElThemeSpec& setToken(const QString& key, const ElTokenValue& value);
    /** @brief 覆盖令牌为别名引用（对应 ElTokenRef.To）。 */
    ElThemeSpec& setTokenRef(const QString& key, const QString& target);
    /** @brief 清除令牌覆盖。 */
    ElThemeSpec& removeToken(const QString& key);
    /** @brief 覆盖颜色令牌；onlyForMode 非空时只对该模式生效。 */
    ElThemeSpec& setColor(const QString& token, const ElColor& color,
                          const QString& onlyForMode = QString());
    /** @brief 覆盖四边令牌（1 / 2 / 4 个参数形式由 withPadding 系列处理）。 */
    ElThemeSpec& setPadding(const QString& key, double left, double top, double right, double bottom);
    ElThemeSpec& setDescription(const QString& description);
    ElThemeSpec& setFontFamily(const QString& family);
    ElThemeSpec& setSemanticColors(std::optional<ElColor> success,
                                   std::optional<ElColor> warning,
                                   std::optional<ElColor> danger,
                                   std::optional<ElColor> info);

    ElThemeSpec withDescription(const QString& description) const;
    ElThemeSpec withMode(const QString& mode) const;
    ElThemeSpec withMode(ElThemeMode mode) const { return withMode(themeModeName(mode)); }
    ElThemeSpec withPrimary(const ElColor& color) const;
    ElThemeSpec withPrimary(const QString& hex) const;
    ElThemeSpec withSemanticColors(std::optional<ElColor> success,
                                   std::optional<ElColor> warning,
                                   std::optional<ElColor> danger,
                                   std::optional<ElColor> info) const;
    ElThemeSpec withColor(const QString& token, const ElColor& color,
                          const QString& onlyForMode = QString()) const;
    ElThemeSpec withToken(const QString& key, const ElTokenValue& value) const;
    ElThemeSpec withTokenRef(const QString& key, const QString& target) const;
    ElThemeSpec withToken(const QString& key, double value) const;
    ElThemeSpec withPadding(const QString& key, double all) const;
    ElThemeSpec withPadding(const QString& key, double horizontal, double vertical) const;
    ElThemeSpec withPadding(const QString& key, double left, double top, double right, double bottom) const;
    ElThemeSpec withFontFamily(const QString& family) const;
    ElThemeSpec withoutToken(const QString& key) const;

    bool hasTokenOverrides() const { return !m_tokenOverrides.isEmpty(); }
    bool hasColorOverrides() const { return !m_colorOverrides.isEmpty() || !m_modeColorOverrides.isEmpty(); }

    QJsonObject toJson() const;
    static ElThemeSpec fromJson(const QJsonObject& object);

    // 主题解析器访问
    struct TokenOverride {
        bool isRef = false;
        QString ref;
        ElTokenValue value;
    };
    const QHash<QString, TokenOverride>& tokenOverrides() const { return m_tokenOverrides; }
    const QHash<QString, ElColor>& colorOverrides() const { return m_colorOverrides; }
    const QHash<QString, QHash<QString, ElColor>>& modeColorOverrides() const { return m_modeColorOverrides; }

private:
    QString m_name;
    QString m_description;
    QString m_mode = QStringLiteral("Light");
    std::optional<ElColor> m_primary;
    std::optional<ElColor> m_success;
    std::optional<ElColor> m_warning;
    std::optional<ElColor> m_danger;
    std::optional<ElColor> m_info;
    QString m_fontFamily;
    QHash<QString, TokenOverride> m_tokenOverrides;
    QHash<QString, ElColor> m_colorOverrides;
    QHash<QString, QHash<QString, ElColor>> m_modeColorOverrides;
};

/** @brief 主题解析结果：调色板 + 已展开别名的全部令牌 + 原始规格。 */
struct ElResolvedTheme {
    ElPalette palette;
    QHash<QString, ElTokenValue> tokens;
    ElThemeSpec spec;

    const ElTokenValue& token(const QString& key) const;
    ElColor color(const QString& name) const { return palette.color(name); }
};

/**
 * @brief 解析主题规格（展开别名、校验类型与颜色令牌）。
 *
 * 任何未知令牌 / 类型不符 / 别名环 / 未知颜色令牌都会抛 ElTokenError，
 * 不修改任何全局状态，保证失败原子。
 */
ElResolvedTheme resolveTheme(const ElThemeSpec& spec);

/** @brief 内置主题注册表（与 ElPlus.Core ElBuiltInThemes 一致：13 套内置主题）。 */
class ElBuiltInThemes {
public:
    static QList<ElThemeSpec> all();
    static ElThemeSpec find(const QString& name);
    static std::optional<ElThemeSpec> tryFind(const QString& name);
    static void registerTheme(const ElThemeSpec& spec);
};

using ElThemes = ElBuiltInThemes;

/**
 * @brief 全局主题入口（对应 WPF ElTheme / ElQT Python 版 ElTheme）。
 *
 * 所有控件通过本入口读取当前解析后的令牌与调色板；切换主题成功后会发出
 * `ElTheme::notifier()->changed()`，控件自动重绘。
 */
class ElTheme {
public:
    static bool isApplied();
    static ElThemeSpec currentTheme();
    static ElThemeMode mode();
    static ElColor primaryColor();
    static ElPalette palette();
    static QHash<QString, ElTokenValue> tokens();

    /** @brief 取令牌值；未知令牌抛 ElTokenError。 */
    static const ElTokenValue& token(const QString& key);
    static double number(const QString& key);
    static ElThickness thickness(const QString& key);
    static ElShadow shadow(const QString& key);
    static QString font(const QString& key);
    static QColor color(const QString& name);

    static void apply(const ElThemeSpec& spec);
    static void apply(const QString& themeName);
    static void apply(const QString& themeName, const QString& mode, const QString& primaryHex = QString());
    static void applyMode(ElThemeMode mode) { setMode(mode); }
    static void setMode(ElThemeMode mode);
    static void setPrimaryColor(const ElColor& color);
    static void setToken(const QString& key, const ElTokenValue& value);
    static void setToken(const QString& key, double value);
    static void setToken(const QString& key, const ElThickness& value);
    static void clearToken(const QString& key);
    static ElThemeMode toggle();

    static ElThemeNotifier* notifier();

    static QJsonObject serialize(const ElThemeSpec& spec);
    static ElThemeSpec deserialize(const QJsonObject& object);
    static QJsonObject currentSerialized();

private:
    static void applySpec(const ElThemeSpec& spec);
};

} // namespace ElPlus
