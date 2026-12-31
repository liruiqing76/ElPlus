#pragma once

#include "ElColor.h"

#include <QHash>
#include <QJsonArray>
#include <QJsonObject>
#include <QJsonValue>
#include <QString>
#include <QStringList>
#include <stdexcept>

namespace ElPlus {

/** @brief 令牌 / 主题错误（未知令牌、类型不符、别名环、未知颜色令牌等）。 */
class ElTokenError : public std::runtime_error {
public:
    explicit ElTokenError(const QString& message)
        : std::runtime_error(message.toUtf8().constData()) {}
};

/** @brief 主题定义 / 解析错误。 */
class ElThemeError : public ElTokenError {
public:
    explicit ElThemeError(const QString& message) : ElTokenError(message) {}
};

/** @brief 令牌声明类型（与 tools/elqt_export.py 导出的 type 字段一致）。 */
enum class ElTokenKind {
    Number,      ///< 数值 / 圆角（统一按浮点保存）
    Thickness,   ///< 四边值（left, top, right, bottom）
    FontWeight,  ///< 字重（数值）
    Font,        ///< 字体族字符串
    Shadow       ///< 阴影规格
};

/** @brief 四边数值（内边距 / 边框厚度 / 圆角等）。 */
struct ElThickness {
    double left = 0;
    double top = 0;
    double right = 0;
    double bottom = 0;

    ElThickness() = default;
    explicit ElThickness(double all) : left(all), top(all), right(all), bottom(all) {}
    ElThickness(double l, double t, double r, double b) : left(l), top(t), right(r), bottom(b) {}

    bool operator==(const ElThickness& o) const {
        return left == o.left && top == o.top && right == o.right && bottom == o.bottom;
    }
    bool operator!=(const ElThickness& o) const { return !(*this == o); }
};

/** @brief 阴影令牌规格（对应 WPF DropShadowEffect 的模糊、偏移、方向、透明度与颜色）。 */
struct ElShadow {
    double blur = 0;
    double depth = 0;
    double direction = 270;
    double opacity = 0.12;
    ElColor color;

    bool operator==(const ElShadow& o) const {
        return blur == o.blur && depth == o.depth && direction == o.direction
            && opacity == o.opacity && color == o.color;
    }
};

/** @brief 已归一化的令牌值（标签联合，按 kind 读取对应字段）。 */
struct ElTokenValue {
    ElTokenKind kind = ElTokenKind::Number;
    double number = 0;
    ElThickness thickness;
    ElShadow shadow;
    QString text;

    static ElTokenValue fromNumber(double value);
    static ElTokenValue fromThickness(const ElThickness& value);
    static ElTokenValue fromShadow(const ElShadow& value);
    static ElTokenValue fromFont(const QString& value);
};

/**
 * @brief 令牌键名常量（对应 ElPlus.Core 的 ElTokenKeys 与 tokens.json 的 token_keys）。
 *
 * 常用键以静态常量提供，完整列表见 ElTokens::tokenKeys()。
 */
struct ElTokenKeys {
    static const QString FontFamily;
    static const QString FontFamilyMono;
    static const QString FontSizeExtraSmall;
    static const QString FontSizeSmall;
    static const QString FontSizeBase;
    static const QString FontSizeMedium;
    static const QString FontSizeLarge;
    static const QString FontSizeExtraLarge;
    static const QString ControlHeightSmall;
    static const QString ControlHeightDefault;
    static const QString ControlHeightLarge;
    static const QString CornerRadiusSmall;
    static const QString CornerRadiusBase;
    static const QString CornerRadiusLarge;
    static const QString CornerRadiusRound;
    static const QString SpacingXs;
    static const QString SpacingSm;
    static const QString SpacingMd;
    static const QString SpacingLg;
    static const QString SpacingXl;
    static const QString SpacingXxl;
    static const QString ButtonPaddingSmall;
    static const QString ButtonPaddingDefault;
    static const QString ButtonPaddingLarge;
    static const QString InputPaddingSmall;
    static const QString InputPaddingDefault;
    static const QString InputPaddingLarge;
    static const QString CardPadding;
    static const QString PopupPadding;
};

/**
 * @brief 令牌数据库（第一级 Primitives + 第三级 Component + 阴影令牌）。
 *
 * 数据来自 Qt 资源 `:/elplus/data/tokens.json`（由 tools/elqt_export.py 生成），
 * 与 WPF / WinForms / ElQT Python 版共享同一套设计令牌默认值。
 */
class ElTokens {
public:
    /** @brief 全局单例；首次访问时加载并校验 tokens.json。 */
    static const ElTokens& instance();

    /** @brief 数据生成器标识（仅用于诊断）。 */
    QString generatedBy() const;

    /** @brief 键名映射（如 `CornerRadiusBase` -> `ElCornerRadiusBase`）。 */
    QHash<QString, QString> tokenKeys() const;

    /** @brief 全部令牌默认值（别名尚未展开）。 */
    const QHash<QString, ElTokenValue>& defaults() const { return m_defaults; }

    /** @brief 全部令牌声明类型。 */
    const QHash<QString, ElTokenKind>& kinds() const { return m_kinds; }

    /** @brief 默认别名表（组件令牌默认指向全局令牌）。 */
    const QHash<QString, QString>& defaultAliases() const { return m_defaultAliases; }

    /** @brief 取阴影令牌规格；未知时抛 ElTokenError。 */
    ElShadow shadow(const QString& name) const;

    /** @brief 内置主题原始 JSON 列表（13 套）。 */
    QJsonArray builtinThemesJson() const;

    /** @brief 把任意 JSON 值按令牌类型归一化；未知令牌或类型不符抛 ElTokenError。 */
    ElTokenValue normalizeValue(const QString& key, const QJsonValue& value) const;

    /** @brief 把数值 / 四边值归一化。 */
    static ElTokenValue normalizeNumber(const QString& key, double value);
    static ElThickness normalizeThickness(const QJsonValue& value, const QString& key);

private:
    ElTokens();
    void load();

    QHash<QString, ElTokenValue> m_defaults;
    QHash<QString, QString> m_defaultAliases;
    QHash<QString, ElTokenKind> m_kinds;
    QHash<QString, ElShadow> m_shadows;
    QHash<QString, QString> m_tokenKeys;
    QJsonObject m_doc;
};

} // namespace ElPlus
