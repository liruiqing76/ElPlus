#pragma once

#include "ElColor.h"

#include <QHash>
#include <QPixmap>
#include <QString>
#include <QStringList>

class QPainter;
class QRectF;

namespace ElPlus {

/**
 * @brief Element Plus 官方图标集合门面（293 个，来自 assets/icons 的 SVG）。
 *
 * 图标按当前前景色着色渲染，并按 (图标, 颜色, 尺寸) 缓存。SVG 资源由 CMake
 * 编译进 `:/elplus/icons/<kebab>.svg`。
 */
class ElIcons {
public:
    /** @brief 把 PascalCase / kebab-case / snake_case 归一化为 kebab-case 文件名。 */
    static QString canonicalName(const QString& name);
    /** @brief 是否存在该图标。 */
    static bool has(const QString& name);
    /** @brief 全部图标名（kebab-case，已排序）。 */
    static QStringList names();
    /** @brief 原始 SVG 字节；未知图标抛 ElTokenError。 */
    static QByteArray svgBytes(const QString& name);
    /** @brief 按指定前景色渲染为 QPixmap（带缓存，线程内单 UI 线程使用）。 */
    static QPixmap renderPixmap(const QString& name, const ElColor& color, int pixelSize);
    /** @brief 在 rect 内居中绘制图标。 */
    static void paint(QPainter* painter, const QRectF& rect, const QString& name, const ElColor& color);
    static void clearCache();
};

} // namespace ElPlus
