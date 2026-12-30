#pragma once

#include <QString>
#include <optional>

class QWidget;

namespace ElPlus {

/** @brief 控件尺寸档位，对应 Element Plus 的 size="large | default | small"。 */
enum class ElSize {
    Small,
    Default,
    Large
};

/** @brief 尺寸档位转后缀字符串（`Small` / `Default` / `Large`）。 */
QString sizeName(ElSize size);
/** @brief 字符串转尺寸档位；非法值抛 ElTokenError。 */
ElSize parseSize(const QString& text);
/** @brief 控件令牌后缀：`Small` / `Default` / `Large`。 */
inline QString sizeVariantName(ElSize size) { return sizeName(size); }

/** @brief 全局配置（对应 ElConfig）。 */
class ElConfig {
public:
    static ElSize defaultSize();
    static void setDefaultSize(ElSize size);
    static QString defaultLocale();
    static void setDefaultLocale(const QString& locale);
    /** @brief 恢复默认配置（defaultSize=Default、defaultLocale=zh-CN）。 */
    static void reset();
};

/** @brief 在任意控件（及其后代）上挂尺寸作用域（对应 WPF ElSizeScope.AddOwner）。 */
class ElSizeScope {
public:
    /** @brief 设置控件的作用域尺寸；传 nullopt 清除。 */
    static void setSize(QWidget* widget, std::optional<ElSize> size);
    /** @brief 解析控件生效的尺寸档位：自身覆盖 → 祖先作用域 → 全局默认。 */
    static ElSize getSize(const QWidget* widget);
};

/** @brief 在任意控件（及其后代）上挂语言作用域（对应 WPF ElConfigScope.Locale）。 */
class ElConfigScope {
public:
    /** @brief 设置控件子树的语言标识；传空字符串清除。 */
    static void setLocale(QWidget* widget, const QString& locale);
    /** @brief 解析控件生效的语言标识（自身作用域 → 祖先作用域 → 全局默认）。 */
    static QString resolveLocaleName(const QWidget* widget);
};

} // namespace ElPlus
