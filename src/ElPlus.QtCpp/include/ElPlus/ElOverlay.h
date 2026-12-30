#pragma once

#include "ElEnums.h"
#include "ElWidget.h"

#include <QList>
#include <QPointer>
#include <QRect>
#include <QSize>

class QTimer;

namespace ElPlus {

class ElOverlay;

/** @brief 浮层定位结果：屏幕坐标 + 实际生效方位（自动翻转 / 收敛之后）。 */
struct ElOverlayPosition {
    int x = 0;
    int y = 0;
    int width = 0;
    int height = 0;
    ElOverlayPlacement resolvedPlacement = ElOverlayPlacement::Bottom;
};

/** @brief 解析方位名称（支持 PascalCase 与 kebab-case，如 `BottomStart` / `bottom-start`）。 */
ElOverlayPlacement parseOverlayPlacement(const QString& placement);
/** @brief 方位枚举转标准名（如 `BottomStart`）。 */
QString overlayPlacementName(ElOverlayPlacement placement);

/**
 * @brief 计算浮层左上角坐标与实际方位（12 方位 + 自动翻转 + 视口收敛 + 视口定位）。
 * @param anchorRect 锚点屏幕矩形；@param size 浮层尺寸；@param offset 与锚点间距。
 * @param viewport 视口矩形（通常为屏幕可用区域）。
 */
ElOverlayPosition computeOverlayPosition(const QRect& anchorRect, const QSize& size,
                                         ElOverlayPlacement placement, int offset = 0,
                                         const QRect& viewport = QRect());

/** @brief 浮层管理器：统一登记 / 关闭所有弹出浮层（对应 WPF OverlayManager）。 */
class ElOverlayManager {
public:
    static ElOverlayManager& instance();
    void registerOverlay(ElOverlay* overlay);
    void unregisterOverlay(ElOverlay* overlay);
    void closeAll();
    QList<ElOverlay*> activeOverlays() const;
private:
    QList<QPointer<ElOverlay>> m_overlays;
};

/**
 * @brief 弹出浮层基类（圆角表面 + 可选箭头 + 定位 / 关闭生命周期）。
 *
 * 使用 Qt::Popup 顶层窗口机制（点击外部自动关闭、跨窗口绘制），
 * 所有浮层通过 ElOverlayManager 登记与关闭。
 */
class ElOverlay : public ElWidget {
    Q_OBJECT
public:
    explicit ElOverlay(QWidget* parent = nullptr);
    ~ElOverlay() override;

    bool isOpen() const { return m_isOpen; }
    ElOverlayPlacement placement() const { return m_placement; }
    void setPlacement(ElOverlayPlacement placement);
    int offset() const { return m_offset; }
    void setOffset(int offset) { m_offset = offset; }
    bool showArrow() const { return m_showArrow; }
    void setShowArrow(bool show);
    bool isDisabled() const { return m_disabled; }
    void setDisabled(bool disabled);
    ElOverlayPlacement resolvedPlacement() const { return m_resolvedPlacement; }

    /** @brief 绑定触发锚点（Hover / Click / Focus / ContextMenu）。 */
    void bindTrigger(QWidget* anchor, ElOverlayTrigger trigger = ElOverlayTrigger::Hover,
                     int showAfter = 0, int hideAfter = 0);
    /** @brief 在锚点控件旁显示浮层。 */
    void showAt(QWidget* anchor);
    /** @brief 在全局矩形旁显示浮层（例如以按钮 rect 的全局坐标）。 */
    void showAt(const QRect& globalRect);
    void closeOverlay();
    void toggle();
    QSize sizeHint() const override;

signals:
    /** @brief 浮层关闭。 */
    void closed();

protected:
    virtual QSize bodySizeHint() const;
    virtual void paintBody(QPainter* painter, const QRectF& content);
    virtual ElColor surfaceBackground() const;
    virtual ElColor surfaceBorder() const;
    virtual ElColor contentForeground() const;
    virtual QString paddingToken() const { return QStringLiteral("ElPopupPadding"); }
    virtual QString radiusToken() const { return QStringLiteral("ElPopupRadius"); }
    virtual QString shadowToken() const { return QStringLiteral("ElPopupShadow"); }
    virtual double desiredWidth() const { return 0; }

    QRect anchorGlobalRect() const;
    QRect viewportRect() const;
    void reposition();

    void paintContent(QPainter* painter) override;
    void keyPressEvent(QKeyEvent* event) override;
    void hideEvent(QHideEvent* event) override;
    bool eventFilter(QObject* watched, QEvent* event) override;

    QPointer<QWidget> m_anchorWidget;
    QRect m_anchorRect;
    QPointer<QWidget> m_triggerAnchor;
    ElOverlayTrigger m_trigger = ElOverlayTrigger::Hover;
    ElOverlayPlacement m_placement = ElOverlayPlacement::Bottom;
    ElOverlayPlacement m_resolvedPlacement = ElOverlayPlacement::Bottom;
    int m_offset = 0;
    bool m_showArrow = false;
    bool m_disabled = false;
    bool m_isOpen = false;
    int m_showAfter = 0;
    int m_hideAfter = 0;
    QTimer* m_showTimer = nullptr;
    QTimer* m_hideTimer = nullptr;
    bool m_deleteScheduled = false;

    void scheduleDeleteOnClose();
};

/** @brief 文字提示（对应 ElTooltip）。 */
class ElTooltip : public ElOverlay {
    Q_OBJECT
public:
    explicit ElTooltip(const QString& tip = QString(), QWidget* parent = nullptr);
    QString tip() const { return m_tip; }
    void setTip(const QString& tip);
    QString effect() const { return m_effect; }
    void setEffect(const QString& effect);
    /** @brief 便捷绑定：在 anchor 上悬停显示本提示。 */
    void attach(QWidget* anchor);
    QSize sizeHint() const override;

protected:
    QSize bodySizeHint() const override;
    void paintBody(QPainter* painter, const QRectF& content) override;
    ElColor surfaceBackground() const override;
    ElColor surfaceBorder() const override;
    ElColor contentForeground() const override;
    QString paddingToken() const override { return QStringLiteral("ElTooltipPadding"); }
    QString radiusToken() const override { return QStringLiteral("ElTooltipRadius"); }

private:
    QString m_tip;
    QString m_effect = QStringLiteral("Dark");
};

/** @brief 文字弹出框（对应 ElPopover）。 */
class ElPopover : public ElOverlay {
    Q_OBJECT
public:
    explicit ElPopover(const QString& title = QString(), const QString& body = QString(),
                       QWidget* parent = nullptr);
    QString title() const { return m_title; }
    void setTitle(const QString& title);
    QString body() const { return m_body; }
    void setBody(const QString& body);
    void setPreferredWidth(double width) { m_width = width; }

protected:
    QSize bodySizeHint() const override;
    double desiredWidth() const override { return m_width; }
    void paintBody(QPainter* painter, const QRectF& content) override;
    QString paddingToken() const override { return QStringLiteral("ElPopoverPadding"); }
    QString radiusToken() const override { return QStringLiteral("ElPopoverRadius"); }

private:
    QString m_title;
    QString m_body;
    double m_width = 0;
};

/** @brief 下拉菜单条目（对应 ElDropdownItem）。 */
class ElDropdownItem {
public:
    ElDropdownItem() = default;
    explicit ElDropdownItem(const QString& text, const QString& command = QString())
        : text(text), command(command.isEmpty() ? text : command) {}
    QString text;
    QString command;
    bool disabled = false;
    bool divided = false;
};

/** @brief 下拉菜单（对应 ElDropdown），绑定锚点点击展开，条目选择后发出 command。 */
class ElDropdown : public ElOverlay {
    Q_OBJECT
public:
    explicit ElDropdown(const QStringList& items = QStringList(), QWidget* parent = nullptr);
    void setItems(const QStringList& items);
    void setItemList(const QList<ElDropdownItem>& items);
    QList<ElDropdownItem> items() const { return m_items; }

signals:
    /** @brief 选中条目命令。 */
    void command(const QString& command);

protected:
    QSize bodySizeHint() const override;
    void paintBody(QPainter* painter, const QRectF& content) override;
    QString paddingToken() const override { return QStringLiteral("ElDropdownMenuPadding"); }
    QString radiusToken() const override { return QStringLiteral("ElPopupRadius"); }
    void mouseReleaseEvent(QMouseEvent* event) override;

private:
    QString itemAt(const QPointF& pos) const;
    QList<ElDropdownItem> m_items;
};

/** @brief 气泡确认框（对应 ElPopconfirm）。 */
class ElPopconfirm : public ElOverlay {
    Q_OBJECT
public:
    explicit ElPopconfirm(const QString& title = QString(), QWidget* parent = nullptr);
    QString title() const { return m_title; }
    void setTitle(const QString& title);
    QString confirmText() const { return m_confirmText; }
    void setConfirmText(const QString& text) { m_confirmText = text; update(); }
    QString cancelText() const { return m_cancelText; }
    void setCancelText(const QString& text) { m_cancelText = text; update(); }

signals:
    /** @brief 点击确认按钮。 */
    void confirmed();
    /** @brief 点击取消按钮。 */
    void cancelled();

protected:
    QSize bodySizeHint() const override;
    void paintBody(QPainter* painter, const QRectF& content) override;
    void mouseReleaseEvent(QMouseEvent* event) override;

private:
    QRectF confirmRect() const;
    QRectF cancelRect() const;
    QString m_title;
    QString m_confirmText;
    QString m_cancelText;
};

} // namespace ElPlus
