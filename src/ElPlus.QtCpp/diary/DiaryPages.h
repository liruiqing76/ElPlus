#pragma once

#include "DiaryModel.h"
#include "DiarySkin.h"

#include <ElPlus/ElBasic.h>
#include <ElPlus/ElFeedback.h>
#include <ElPlus/ElSelection.h>
#include <ElPlus/ElWidget.h>

#include <QDate>
#include <QList>
#include <QRectF>
#include <QString>

class QPainter;
class QWheelEvent;

namespace DiaryUi {

/** @brief 首页：日记统计卡片、最近日记、往年今日入口、即将到来的日历备忘。 */
class DiaryHomePage : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryHomePage(QWidget* parent = nullptr);
    void setNotebook(const DiaryNotebook* notebook);
    void setDataPath(const QString& path);

signals:
    void newEntryRequested();
    void entryActivated(const QString& entryId);

protected:
    void paintContent(QPainter* painter) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;

private:
    QList<QPair<QRectF, QString>> entryRects() const;

    const DiaryNotebook* m_notebook = nullptr;
    QString m_dataPath;
    QString m_hoverEntry;
    bool m_hoverNew = false;
};

/** @brief 文档管理：全部条目列表 / 卡片两种展示方式与字数统计。 */
class DiaryDocsPage : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryDocsPage(QWidget* parent = nullptr);
    void setNotebook(const DiaryNotebook* notebook);
    void setCardMode(bool cardMode);
    bool cardMode() const { return m_cardMode; }
    QSize sizeHint() const override { return QSize(900, 600); }

signals:
    void entryActivated(const QString& entryId);

protected:
    void paintContent(QPainter* painter) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;

private:
    QList<QPair<QRectF, QString>> entryRects() const;
    QRectF toggleRect() const;

    const DiaryNotebook* m_notebook = nullptr;
    QString m_hoverEntry;
    bool m_cardMode = false;
    bool m_hoverToggle = false;
};

/** @brief 日历页：大月历 + 每日日记标题 + 备忘数量，支持月切换与备忘入口。 */
class DiaryCalendarPage : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryCalendarPage(QWidget* parent = nullptr);
    void setNotebook(const DiaryNotebook* notebook);
    void setMonth(int year, int month);
    int year() const { return m_year; }
    int month() const { return m_month; }
    void setSelectedDate(const QDate& date);
    QDate selectedDate() const { return m_selectedDate; }

signals:
    void entryActivated(const QString& entryId);
    void memoRequested(const QDate& date);
    void lifeCalendarRequested();

protected:
    void paintContent(QPainter* painter) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void mouseDoubleClickEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;

private:
    QDate dateAt(const QPointF& pos) const;
    QRectF prevRect() const;
    QRectF nextRect() const;
    QRectF todayRect() const;
    QRectF memoRect() const;
    QRectF lifeCalendarRect() const;

    const DiaryNotebook* m_notebook = nullptr;
    int m_year = 2023;
    int m_month = 1;
    QDate m_selectedDate = QDate(2023, 1, 1);
    QDate m_hoverDate;
};

/** @brief 同步页：本地文件夹同步设置说明、同步入口与上次同步状态。 */
class DiarySyncPage : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiarySyncPage(QWidget* parent = nullptr);
    void setDataPath(const QString& path);
    void setSyncFolder(const QString& folder);
    void setLastSync(const QString& text);
    void setAutoSync(bool enabled);
    void setStatus(const QString& text);
    QString syncFolder() const { return m_syncFolder; }
    QString status() const { return m_status; }
    QRectF syncRect() const;

signals:
    void syncRequested();
    void chooseFolderRequested();

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;

private:
    QRectF chooseFolderRect() const;

    QString m_dataPath;
    QString m_syncFolder;
    QString m_lastSync = QStringLiteral("尚未同步");
    QString m_status = QStringLiteral("本地模式 + 可选的文件夹同步（网盘映射目录 / 共享目录）。");
    bool m_autoSync = false;
    bool m_hoverSync = false;
    bool m_hoverChoose = false;
};

/** @brief 设置页：皮肤、编辑 / 安全 / 同步相关开关与密码入口（使用 ElButton / ElSwitch 组件）。 */
class DiarySettingsPage : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiarySettingsPage(QWidget* parent = nullptr);
    void setCurrentSkin(const QString& skin);
    void setAutoSave(bool enabled);
    void setEditorToolbar(bool enabled);
    void setAutoTitle(bool enabled);
    void setDoubleClickRename(bool enabled);
    void setRememberListStyle(bool enabled);
    void setMarkdownPreview(bool enabled);
    void setWarmPaper(bool enabled);
    void setPasswordEnabled(bool enabled);
    void setSyncFolder(const QString& folder);

    bool autoSave() const { return m_autoSaveState; }
    bool editorToolbar() const { return m_editorToolbarState; }
    bool autoTitle() const { return m_autoTitleState; }
    bool doubleClickRename() const { return m_doubleClickRenameState; }
    bool rememberListStyle() const { return m_rememberListStyleState; }
    bool markdownPreview() const { return m_markdownPreviewState; }
    bool warmPaper() const { return m_warmPaperState; }

signals:
    void skinSelected(const QString& skin);
    void autoSaveToggled(bool enabled);
    void toolbarToggled(bool enabled);
    void autoTitleToggled(bool enabled);
    void doubleClickRenameToggled(bool enabled);
    void rememberListStyleToggled(bool enabled);
    void markdownPreviewToggled(bool enabled);
    void warmPaperToggled(bool enabled);
    void passwordRequested();
    void syncFolderRequested();

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;

private:
    QList<ElPlus::ElButton*> m_skinButtons;
    ElPlus::ElSwitch* m_autoSave = nullptr;
    ElPlus::ElSwitch* m_toolbar = nullptr;
    ElPlus::ElSwitch* m_autoTitle = nullptr;
    ElPlus::ElSwitch* m_doubleClickRename = nullptr;
    ElPlus::ElSwitch* m_rememberListStyle = nullptr;
    ElPlus::ElSwitch* m_markdownPreview = nullptr;
    ElPlus::ElSwitch* m_warmPaper = nullptr;
    ElPlus::ElButton* m_passwordButton = nullptr;
    ElPlus::ElButton* m_syncFolderButton = nullptr;
    bool m_autoSaveState = true;
    bool m_editorToolbarState = false;
    bool m_autoTitleState = false;
    bool m_doubleClickRenameState = false;
    bool m_rememberListStyleState = true;
    bool m_markdownPreviewState = true;
    bool m_warmPaperState = false;
    bool m_passwordEnabled = false;
    QString m_syncFolder;
};

/** @brief 账号页：本地账号信息、数据文件路径、大小、加密状态与使用统计。 */
class DiaryAccountPage : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryAccountPage(QWidget* parent = nullptr);
    void setNotebook(const DiaryNotebook* notebook);
    void setDataPath(const QString& path);
    void setEncrypted(bool encrypted);
    void setFileSize(qint64 bytes);

protected:
    void paintContent(QPainter* painter) override;

private:
    const DiaryNotebook* m_notebook = nullptr;
    QString m_dataPath;
    bool m_encrypted = false;
    qint64 m_fileSize = 0;
};

/** @brief 模板选择器内容（放入 ElDialog）：内置 10 个常用模板。 */
class DiaryTemplatePicker : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryTemplatePicker(QWidget* parent = nullptr);
    /** @brief 自定义模板列表（名称, 说明）；为空时使用内置 10 个模板。 */
    void setItems(const QList<QPair<QString, QString>>& items);
    QList<QPair<QString, QString>> items() const;
    QStringList templates() const;
    QSize sizeHint() const override { return QSize(360, 444); }

signals:
    void templateChosen(int index);

protected:
    void paintContent(QPainter* painter) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;
    void wheelEvent(QWheelEvent* event) override;

private:
    QList<QRectF> itemRects() const;
    void clampScroll();
    int m_hover = -1;
    int m_scroll = 0;
    QList<QPair<QString, QString>> m_items;
};

/** @brief 皮肤选择器内容（放入 ElDialog）。 */
class DiarySkinPicker : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiarySkinPicker(QWidget* parent = nullptr);
    QSize sizeHint() const override { return QSize(340, 250); }

signals:
    void skinChosen(const QString& skin);

protected:
    void paintContent(QPainter* painter) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;

private:
    QList<QRectF> itemRects() const;
    int m_hover = -1;
};

/** @brief 内置模板数量。 */
int templateCount();
/** @brief 内置模板 HTML 内容；index 越界返回空白模板。 */
QString templateHtml(int index);
QString templateName(int index);

} // namespace DiaryUi
