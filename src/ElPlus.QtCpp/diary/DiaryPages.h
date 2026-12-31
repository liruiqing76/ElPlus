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

namespace DiaryUi {

/** @brief 首页：日记统计卡片、最近日记、往年今日入口。 */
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

/** @brief 文档管理：全部条目列表与字数统计。 */
class DiaryDocsPage : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryDocsPage(QWidget* parent = nullptr);
    void setNotebook(const DiaryNotebook* notebook);

signals:
    void entryActivated(const QString& entryId);

protected:
    void paintContent(QPainter* painter) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;

private:
    QList<QPair<QRectF, QString>> entryRects() const;

    const DiaryNotebook* m_notebook = nullptr;
    QString m_hoverEntry;
};

/** @brief 日历页：大月历 + 每日日记标题，支持月切换。 */
class DiaryCalendarPage : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryCalendarPage(QWidget* parent = nullptr);
    void setNotebook(const DiaryNotebook* notebook);
    void setMonth(int year, int month);
    int year() const { return m_year; }
    int month() const { return m_month; }

signals:
    void entryActivated(const QString& entryId);

protected:
    void paintContent(QPainter* painter) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;

private:
    QDate dateAt(const QPointF& pos) const;
    QRectF prevRect() const;
    QRectF nextRect() const;
    QRectF todayRect() const;

    const DiaryNotebook* m_notebook = nullptr;
    int m_year = 2023;
    int m_month = 1;
    QDate m_selectedDate = QDate(2023, 1, 1);
    QDate m_hoverDate;
};

/** @brief 同步页：本地模式说明与同步入口。 */
class DiarySyncPage : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiarySyncPage(QWidget* parent = nullptr);
    void setDataPath(const QString& path);

signals:
    void syncRequested();

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;

private:
    QRectF syncRect() const;

    QString m_dataPath;
    bool m_hoverSync = false;
};

/** @brief 设置页：皮肤选择、自动保存、编辑器工具栏开关（使用 ElButton / ElSwitch 组件）。 */
class DiarySettingsPage : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiarySettingsPage(QWidget* parent = nullptr);
    void setCurrentSkin(const QString& skin);
    void setAutoSave(bool enabled);
    void setEditorToolbar(bool enabled);

signals:
    void skinSelected(const QString& skin);
    void autoSaveToggled(bool enabled);
    void toolbarToggled(bool enabled);

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;

private:
    QList<ElPlus::ElButton*> m_skinButtons;
    ElPlus::ElSwitch* m_autoSave = nullptr;
    ElPlus::ElSwitch* m_toolbar = nullptr;
};

/** @brief 账号页：本地账号信息、数据文件路径与使用统计。 */
class DiaryAccountPage : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryAccountPage(QWidget* parent = nullptr);
    void setNotebook(const DiaryNotebook* notebook);
    void setDataPath(const QString& path);

protected:
    void paintContent(QPainter* painter) override;

private:
    const DiaryNotebook* m_notebook = nullptr;
    QString m_dataPath;
};

/** @brief 模板选择器内容（放入 ElDialog）：空白 / 工作日志 / 旅行日记 / 感恩日记 / 学习笔记。 */
class DiaryTemplatePicker : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryTemplatePicker(QWidget* parent = nullptr);
    QStringList templates() const;
    QSize sizeHint() const override { return QSize(340, 240); }

signals:
    void templateChosen(int index);

protected:
    void paintContent(QPainter* painter) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;

private:
    QList<QRectF> itemRects() const;
    int m_hover = -1;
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

/** @brief 内置模板 HTML 内容；index 越界返回空白模板。 */
QString templateHtml(int index);
QString templateName(int index);

} // namespace DiaryUi
