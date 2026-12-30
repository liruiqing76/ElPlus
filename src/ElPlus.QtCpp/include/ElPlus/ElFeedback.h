#pragma once

#include "ElEnums.h"
#include "ElOverlay.h"

#include <QPointer>

class QTimer;

namespace ElPlus {

class ElInput;

/** @brief 对话框（对应 ElDialog / el-dialog）：模态遮罩 + 居中面板 + 任意内容控件。 */
class ElDialog : public ElOverlay {
    Q_OBJECT
public:
    explicit ElDialog(const QString& title = QString(), QWidget* parent = nullptr);

    QString title() const { return m_title; }
    void setTitle(const QString& title);
    double dialogWidth() const { return m_width; }
    void setDialogWidth(double width);
    bool fullscreen() const { return m_fullscreen; }
    void setFullscreen(bool fullscreen);
    bool draggable() const { return m_draggable; }
    void setDraggable(bool draggable);
    bool closeOnClickModal() const { return m_closeOnClickModal; }
    void setCloseOnClickModal(bool close);
    bool showClose() const { return m_showClose; }
    void setShowClose(bool show);
    QWidget* contentWidget() const { return m_content; }
    void setContentWidget(QWidget* widget);

    /** @brief 打开对话框（host 为空时覆盖主屏幕可用区域）。 */
    void open(QWidget* host = nullptr);
    QSize sizeHint() const override;

signals:
    /** @brief 对话框打开。 */
    void opened();

protected:
    void paintContent(QPainter* painter) override;
    void mousePressEvent(QMouseEvent* event) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void keyPressEvent(QKeyEvent* event) override;

private:
    QRectF panelRect() const;
    QRectF closeRect() const;
    void syncContent();

    QString m_title;
    double m_width = 420;
    bool m_fullscreen = false;
    bool m_draggable = false;
    bool m_closeOnClickModal = true;
    bool m_showClose = true;
    QPointer<QWidget> m_content;
    QPointer<QWidget> m_hostWindow;
    QPointF m_panelOffset;
    QPointF m_dragStart;
    bool m_dragging = false;
    bool m_pressMoved = false;
};

/** @brief 抽屉（对应 ElDrawer / el-drawer）：从指定方向滑出的面板。 */
class ElDrawer : public ElOverlay {
    Q_OBJECT
public:
    explicit ElDrawer(const QString& title = QString(), QWidget* parent = nullptr);

    QString title() const { return m_title; }
    void setTitle(const QString& title);
    ElDrawerDirection direction() const { return m_direction; }
    void setDirection(ElDrawerDirection direction);
    double drawerSize() const { return m_size; }
    void setDrawerSize(double size);
    bool closeOnClickModal() const { return m_closeOnClickModal; }
    void setCloseOnClickModal(bool close);
    bool showClose() const { return m_showClose; }
    void setShowClose(bool show);
    QWidget* contentWidget() const { return m_content; }
    void setContentWidget(QWidget* widget);

    void open(QWidget* host = nullptr);
    QSize sizeHint() const override;

signals:
    /** @brief 抽屉打开。 */
    void opened();

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;

private:
    QRectF panelRect() const;
    QRectF closeRect() const;
    void syncContent();

    QString m_title;
    ElDrawerDirection m_direction = ElDrawerDirection::Right;
    double m_size = 420;
    bool m_closeOnClickModal = true;
    bool m_showClose = true;
    QPointer<QWidget> m_content;
    QPointer<QWidget> m_hostWindow;
};

/** @brief 全局消息提示（对应 ElMessage / el-message）：顶部居中堆叠，自动关闭。 */
class ElMessage : public ElOverlay {
    Q_OBJECT
public:
    explicit ElMessage(const QString& message, ElMessageType type = ElMessageType::Info,
                       int duration = 3000, QWidget* parent = nullptr);
    QString message() const { return m_message; }
    ElMessageType messageType() const { return m_type; }
    int duration() const { return m_duration; }
    void setDuration(int ms) { m_duration = ms; }
    bool showClose() const { return m_showClose; }
    void setShowClose(bool show) { m_showClose = show; updateGeometry(); }
    void open(QWidget* host = nullptr);
    QSize sizeHint() const override;

    static ElMessage* success(const QString& message, int duration = 3000, QWidget* host = nullptr);
    static ElMessage* warning(const QString& message, int duration = 3000, QWidget* host = nullptr);
    static ElMessage* info(const QString& message, int duration = 3000, QWidget* host = nullptr);
    static ElMessage* error(const QString& message, int duration = 3000, QWidget* host = nullptr);
    static void closeAll(QWidget* host = nullptr);

signals:
    /** @brief 点击消息关闭按钮或主体。 */
    void clicked();

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    QSize bodySizeHint() const override { return sizeHint(); }

private:
    QRectF closeRect() const;
    void relayoutStack();
    static QList<QPointer<ElMessage>>& stack();

    QString m_message;
    ElMessageType m_type = ElMessageType::Info;
    int m_duration = 3000;
    bool m_showClose = true;
    QTimer* m_timer = nullptr;
    QPointer<QWidget> m_host;
};

/** @brief 通知（对应 ElNotification / el-notification）：四角堆叠，带标题与正文。 */
class ElNotification : public ElOverlay {
    Q_OBJECT
public:
    explicit ElNotification(const QString& title = QString(), const QString& message = QString(),
                            ElMessageType type = ElMessageType::Info, int duration = 4500,
                            QWidget* parent = nullptr);
    QString title() const { return m_title; }
    void setTitle(const QString& title) { m_title = title; updateGeometry(); }
    QString message() const { return m_message; }
    void setMessage(const QString& message) { m_message = message; updateGeometry(); }
    ElMessageType notificationType() const { return m_type; }
    void setNotificationType(ElMessageType type) { m_type = type; update(); }
    ElNotificationPosition position() const { return m_position; }
    void setPosition(ElNotificationPosition position);
    int duration() const { return m_duration; }
    void setDuration(int ms) { m_duration = ms; }
    bool showClose() const { return m_showClose; }
    void setShowClose(bool show) { m_showClose = show; update(); }
    void open(QWidget* host = nullptr);
    QSize sizeHint() const override;

    static ElNotification* success(const QString& title, const QString& message = QString(),
                                   QWidget* host = nullptr, int duration = 4500);
    static ElNotification* warning(const QString& title, const QString& message = QString(),
                                   QWidget* host = nullptr, int duration = 4500);
    static ElNotification* info(const QString& title, const QString& message = QString(),
                                QWidget* host = nullptr, int duration = 4500);
    static ElNotification* error(const QString& title, const QString& message = QString(),
                                 QWidget* host = nullptr, int duration = 4500);
    static void closeAll(QWidget* host = nullptr);

signals:
    /** @brief 点击通知主体。 */
    void clicked();

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    QSize bodySizeHint() const override { return sizeHint(); }

private:
    QRectF closeRect() const;
    void relayoutStack();
    static QList<QPointer<ElNotification>>& stack();

    QString m_title;
    QString m_message;
    ElMessageType m_type = ElMessageType::Info;
    ElNotificationPosition m_position = ElNotificationPosition::TopRight;
    int m_duration = 4500;
    bool m_showClose = true;
    QTimer* m_timer = nullptr;
    QPointer<QWidget> m_host;
};

/** @brief 消息框（对应 ElMessageBox / el-message-box）：alert / confirm / prompt。 */
class ElMessageBox : public ElOverlay {
    Q_OBJECT
public:
    explicit ElMessageBox(const QString& title = QString(), const QString& message = QString(),
                          ElMessageType type = ElMessageType::Info, QWidget* parent = nullptr);

    QString title() const { return m_title; }
    void setTitle(const QString& title) { m_title = title; updateGeometry(); update(); }
    QString message() const { return m_message; }
    void setMessage(const QString& message) { m_message = message; updateGeometry(); update(); }
    ElMessageType messageType() const { return m_type; }
    void setMessageType(ElMessageType type) { m_type = type; update(); }
    QString confirmText() const { return m_confirmText; }
    void setConfirmText(const QString& text) { m_confirmText = text; update(); }
    QString cancelText() const { return m_cancelText; }
    void setCancelText(const QString& text) { m_cancelText = text; update(); }
    bool showCancelButton() const { return m_showCancel; }
    void setShowCancelButton(bool show) { m_showCancel = show; updateGeometry(); update(); }
    bool showClose() const { return m_showClose; }
    void setShowClose(bool show) { m_showClose = show; update(); }
    bool closeOnClickModal() const { return m_closeOnClickModal; }
    void setCloseOnClickModal(bool close) { m_closeOnClickModal = close; }
    bool showInput() const { return m_showInput; }
    void setShowInput(bool show);
    QString inputPlaceholder() const { return m_inputPlaceholder; }
    void setInputPlaceholder(const QString& text);
    QString inputValue() const;
    void setInputValue(const QString& value);

    double dialogWidth() const { return m_width; }
    void setDialogWidth(double width) { m_width = width; updateGeometry(); update(); }

    void open(QWidget* host = nullptr);
    QSize sizeHint() const override;

    static ElMessageBox* showAlert(QWidget* host, const QString& title, const QString& message,
                                   ElMessageType type = ElMessageType::Info);
    static ElMessageBox* showConfirm(QWidget* host, const QString& title, const QString& message,
                                     ElMessageType type = ElMessageType::Info);

public slots:
    /** @brief 确认（发出 confirmed，关闭消息框）。 */
    void confirm();
    /** @brief 取消（发出 cancelled，关闭消息框）。 */
    void cancel();

signals:
    /** @brief 确认，携带输入框内容（无输入框时为空字符串）。 */
    void confirmed(const QString& value);
    /** @brief 取消或关闭。 */
    void cancelled();

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void keyPressEvent(QKeyEvent* event) override;

private:
    QRectF panelRect() const;
    QRectF closeRect() const;
    QRectF confirmRect() const;
    QRectF cancelRect() const;
    void syncInput();
    double bodyHeight() const;
    void ensureInput();

    QString m_title;
    QString m_message;
    ElMessageType m_type = ElMessageType::Info;
    QString m_confirmText = QStringLiteral("确定");
    QString m_cancelText = QStringLiteral("取消");
    bool m_showCancel = false;
    bool m_showClose = true;
    bool m_closeOnClickModal = true;
    bool m_showInput = false;
    QString m_inputPlaceholder;
    double m_width = 420;
    QPointer<ElInput> m_input;
    QPointer<QWidget> m_hostWindow;
};

/** @brief 加载遮罩（对应 ElLoading / v-loading）：目标控件上方的旋转指示器 + 文案。 */
class ElLoading : public ElOverlay {
    Q_OBJECT
public:
    explicit ElLoading(QWidget* target = nullptr, const QString& text = QString());
    QWidget* target() const { return m_target; }
    QString text() const { return m_text; }
    void setText(const QString& text) { m_text = text; updateGeometry(); update(); }
    void open();
    void closeLoading();
    QSize sizeHint() const override;

    static ElLoading* showFor(QWidget* target, const QString& text = QString());
    static void hideFor(QWidget* target);
    static void closeAll();

protected:
    void paintContent(QPainter* painter) override;

private:
    static QList<QPointer<ElLoading>>& instances();
    QPointer<QWidget> m_target;
    QString m_text;
    QTimer* m_timer = nullptr;
    double m_angle = 0;
};

} // namespace ElPlus
