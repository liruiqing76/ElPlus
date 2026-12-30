#pragma once

#include <QColor>
#include <QString>

namespace ElPlus {

/**
 * @brief 与 UI 框架无关的 ARGB 颜色值。
 *
 * 语义与 ElPlus.Core / ElPlus.Wpf 的 ElColor 一致：内部保存 A/R/G/B 四个 0~255 分量，
 * 调色板推导与主题覆盖全部通过本类型完成；Qt 绘制时再转为 QColor。
 */
struct ElColor {
    int a = 255;
    int r = 0;
    int g = 0;
    int b = 0;

    ElColor() = default;
    ElColor(int alpha, int red, int green, int blue);

    /**
     * @brief 解析 `#RRGGBB` 或 `#AARRGGBB`（允许省略前导 `#`）。
     * @throws std::invalid_argument 颜色为空或格式非法。
     */
    static ElColor fromHex(const QString& value);

    /** @brief 解析十六进制颜色；失败时返回 false 且不修改 out。 */
    static bool tryFromHex(const QString& value, ElColor* out);

    /** @brief 输出 `#RRGGBB`；includeAlpha 为 true 时输出 `#AARRGGBB`。 */
    QString toHex(bool includeAlpha = false) const;

    /** @brief 转为 Qt 颜色。 */
    QColor toQColor() const;

    /** @brief 返回替换透明度后的新颜色。 */
    ElColor withAlpha(int alpha) const;

    /**
     * @brief Sass mix 语义线性混色。
     * @param weightOfFirst 第一个颜色的占比（0~1），超出范围会被钳制。
     */
    static ElColor mix(const ElColor& first, const ElColor& second, double weightOfFirst);

    bool operator==(const ElColor& other) const;
    bool operator!=(const ElColor& other) const { return !(*this == other); }
};

} // namespace ElPlus
