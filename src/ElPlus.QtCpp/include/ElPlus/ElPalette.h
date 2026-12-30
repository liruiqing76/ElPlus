#pragma once

#include "ElColor.h"
#include "ElTokens.h"

#include <QHash>
#include <QString>

namespace ElPlus {

/**
 * @brief 语义调色板：由主色 / 语义种子色与主题模式推导全部颜色令牌。
 *
 * 推导公式与 ElPlus.Core 的 ElTokenPalette / WPF ElPalette / ElQT Python 版完全一致：
 * 每个语义色生成主色、Light3/5/7/8/9、Dark2；深浅模式分别使用对应的中性色表。
 */
class ElPalette {
public:
    ElPalette() = default;

    /**
     * @brief 按种子色与模式推导全部颜色令牌。
     * @param mode `Light` 或 `Dark`（大小写不敏感）。
     * @throws ElTokenError mode 非法或种子色格式非法。
     */
    static ElPalette create(const QString& mode,
                            const ElColor& primary = ElColor::fromHex("#409EFF"),
                            const ElColor& success = ElColor::fromHex("#67C23A"),
                            const ElColor& warning = ElColor::fromHex("#E6A23C"),
                            const ElColor& danger = ElColor::fromHex("#F56C6C"),
                            const ElColor& info = ElColor::fromHex("#909399"));

    /** @brief 原始颜色字符串解析失败时抛 ElTokenError。 */
    static ElPalette createFromStrings(const QString& mode,
                                       const QString& primary,
                                       const QString& success,
                                       const QString& warning,
                                       const QString& danger,
                                       const QString& info);

    /** @brief 取颜色令牌；未知令牌抛 ElTokenError。 */
    ElColor color(const QString& token) const;
    bool contains(const QString& token) const { return m_colors.contains(token); }
    /** @brief 全部颜色令牌。 */
    const QHash<QString, ElColor>& colors() const { return m_colors; }

    /** @brief 覆盖单个颜色令牌；未知令牌抛 ElTokenError。 */
    void setColor(const QString& token, const ElColor& value);

    QString mode() const { return m_mode; }
    ElColor primary() const { return m_primary; }
    ElColor success() const { return m_success; }
    ElColor warning() const { return m_warning; }
    ElColor danger() const { return m_danger; }
    ElColor info() const { return m_info; }

    static QString normalizeMode(const QString& mode);

private:
    QString m_mode = QStringLiteral("Light");
    ElColor m_primary;
    ElColor m_success;
    ElColor m_warning;
    ElColor m_danger;
    ElColor m_info;
    QHash<QString, ElColor> m_colors;
};

} // namespace ElPlus
