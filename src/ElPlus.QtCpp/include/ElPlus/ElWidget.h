#pragma once

#include "ElPlus/ElColor.h"
#include "ElPlus/ElConfig.h"
#include "ElPlus/ElLocale.h"
#include "ElPlus/ElPainting.h"
#include "ElPlus/ElTheme.h"

#include <QWidget>
#include <optional>

namespace ElPlus {

/**
 * @brief 所有 ElPlus Qt 自绘控件的基类。
 *
 * 职责：
 * - 主题联动：连接 ElTheme::notifier()->changed，主题切换后自动重绘；
 * - 令牌 / 配色 / 字体 / 文案访问（只引用令牌，不写死颜色与尺寸）；
 * - 尺寸档位解析（自身 ElSize → 祖先作用域 → 全局默认）；
 * - 悬停状态跟踪（enterEvent / leaveEvent）与统一抗锯齿绘制入口。
 */
class ElWidget : public QWidget {
    Q_OBJECT
public:
    explicit ElWidget(QWidget* parent = nullptr);

    /** @brief 本控件的尺寸档位覆盖；nullopt 表示继承父级 / 全局默认。 */
    std::optional<ElSize> elSize() const;
    void setElSize(std::optional<ElSize> size);
    void setElSize(ElSize size) { setElSize(std::optional<ElSize>(size)); }
    /** @brief 解析生效的尺寸档位。 */
    ElSize resolvedSize() const { return ElSizeScope::getSize(this); }
    /** @brief 生效尺寸的后缀字符串：`Small` / `Default` / `Large`。 */
    QString sizeVariant() const { return sizeName(resolvedSize()); }

    /** @brief 取令牌值（未知令牌抛 ElTokenError）。 */
    ElTokenValue token(const QString& key) const;
    double tokenNumber(const QString& key) const;
    ElThickness tokenThickness(const QString& key) const;
    ElShadow tokenShadow(const QString& key) const;
    QString tokenFont(const QString& key) const;
    /** @brief 取调色板颜色令牌（未知令牌抛 ElTokenError）。 */
    ElColor color(const QString& name) const;
    /** @brief 按字号令牌与字重构造字体。 */
    QFont makeFont(const QString& sizeToken = QStringLiteral("ElFontSizeBase"),
                   int weight = 400,
                   bool italic = false,
                   bool underline = false,
                   bool strikeOut = false) const;
    /** @brief 按像素字号与字重构造字体。 */
    QFont makePixelFont(double sizePx, int weight = 400,
                        bool italic = false,
                        bool underline = false,
                        bool strikeOut = false) const;
    /** @brief 当前控件作用域生效的语言包。 */
    ElLocale locale() const;
    /** @brief 取本地化文案；缺省时返回 fallback 或键名本身。 */
    QString localeText(const QString& key, const QString& fallback = QString()) const;

    /** @brief 鼠标是否悬停在控件上（自绘控件悬停态依据）。 */
    bool isHovered() const { return m_hovered; }

    QSize sizeHint() const override {
        return QSize(qRound(tokenNumber(QStringLiteral("ElWidgetDefaultWidth"))),
                     qRound(tokenNumber(QStringLiteral("ElWidgetDefaultHeight"))));
    }

protected:
    /** @brief 子类实现：在控件完整矩形内绘制内容。 */
    virtual void paintContent(QPainter* painter) = 0;
    /** @brief 主题变化回调（基类会触发 updateGeometry / update，子类可重写）。 */
    virtual void onThemeChanged();
    void paintEvent(QPaintEvent* event) override;
    void enterEvent(QEnterEvent* event) override;
    void leaveEvent(QEvent* event) override;
    void changeEvent(QEvent* event) override;

    /** @brief 统一的交互辅助：在 rect 内绘制文本/图标时使用的焦点环。 */
    void paintFocusRing(QPainter* painter, const QRectF& rect, double radius) const;

    bool m_hovered = false;
};

} // namespace ElPlus
