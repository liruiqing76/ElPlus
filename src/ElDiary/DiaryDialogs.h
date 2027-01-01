#pragma once

#include "DiaryModel.h"
#include "DiarySkin.h"
#include "DiaryWidgets.h"

#include <ElPlus/ElBasic.h>
#include <ElPlus/ElCharts.h>
#include <ElPlus/ElDocument.h>
#include <ElPlus/ElFeedback.h>
#include <ElPlus/ElInputs.h>
#include <ElPlus/ElSelection.h>
#include <ElPlus/ElWidget.h>

#include <QDate>
#include <QDateTime>
#include <QImage>
#include <QList>
#include <QPair>
#include <QPixmap>
#include <QPlainTextEdit>
#include <QPoint>
#include <QRectF>
#include <QString>
#include <QStringList>

class QPainter;
class QPaintEvent;
class QSyntaxHighlighter;

namespace DiaryUi {

/** @brief 通用列表行（供时间轴 / 往年今日 / 收藏 / 搜索 / 待办 / 附件等列表复用）。 */
struct DiaryRow {
    QString id;
    QString title;
    QString subtitle;
    QString right;
    QString icon;
    bool checkable = false;
    bool checked = false;
    bool done = false;
};

/** @brief 自绘可滚动行列表：单击选中 / 激活，支持复选与空状态文案。 */
class DiaryRowList : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryRowList(QWidget* parent = nullptr);

    void setRows(const QList<DiaryRow>& rows);
    const QList<DiaryRow>& rows() const { return m_rows; }
    void setSelectedIndex(int index);
    int selectedIndex() const { return m_selected; }
    void setEmptyText(const QString& text) { m_emptyText = text; update(); }
    void setCheckboxesStrike(bool strike) { m_strikeDone = strike; update(); }
    void setActivateOnSingleClick(bool on) { m_activateOnClick = on; }
    QSize sizeHint() const override;

signals:
    void rowActivated(int index);
    void rowCheckToggled(int index, bool checked);
    void selectionChanged(int index);

protected:
    void paintContent(QPainter* painter) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void mouseDoubleClickEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;
    void wheelEvent(QWheelEvent* event) override;
    void resizeEvent(QResizeEvent* event) override;

private:
    static double rowHeight() { return 44.0; }
    QRectF checkboxRect(int index) const;
    int rowAt(const QPointF& pos) const;
    void clampScroll();

    QList<DiaryRow> m_rows;
    QString m_emptyText = QStringLiteral("暂无内容");
    int m_selected = -1;
    int m_hover = -1;
    double m_scroll = 0;
    bool m_strikeDone = true;
    bool m_activateOnClick = true;
};

/** @brief 单行 / 多行输入对话框内容：用于密码输入、导出文件名等；支持密码模式。 */
class DiaryInputContent : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryInputContent(const QString& label, const QString& initial = QString(),
                               bool password = false, QWidget* parent = nullptr);

    void setLabel(const QString& label);
    void setPasswordMode(bool password);
    void setPlaceholder(const QString& text);
    void setConfirmMode(bool confirm);
    QString value() const;
    void setValue(const QString& text);
    ElPlus::ElInput* input() const { return m_input; }
    ElPlus::ElInput* confirmInput() const { return m_confirm; }
    QSize sizeHint() const override;

signals:
    void accepted(const QString& value);
    void cancelled();

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;
    void keyPressEvent(QKeyEvent* event) override;

private:
    void submit();

    QString m_label;
    ElPlus::ElInput* m_input = nullptr;
    ElPlus::ElInput* m_confirm = nullptr;
    ElPlus::ElButton* m_ok = nullptr;
    ElPlus::ElButton* m_cancel = nullptr;
    bool m_confirmMode = false;
};

/** @brief 插入 / 编辑超链接表单：显示文字与链接地址。 */
class DiaryLinkContent : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryLinkContent(QWidget* parent = nullptr);

    void setText(const QString& text);
    void setUrl(const QString& url);
    QString text() const;
    QString url() const;
    QSize sizeHint() const override { return QSize(440, 154); }

signals:
    void accepted(const QString& text, const QString& url);
    void cancelled();

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;

private:
    ElPlus::ElInput* m_text = nullptr;
    ElPlus::ElInput* m_url = nullptr;
    ElPlus::ElButton* m_ok = nullptr;
    ElPlus::ElButton* m_cancel = nullptr;
};

/** @brief 查找与替换对话框内容。 */
class DiaryFindContent : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryFindContent(QWidget* parent = nullptr);

    QString findText() const;
    QString replaceText() const;
    bool caseSensitive() const;
    void setFindText(const QString& text);
    void setStatus(const QString& text);
    QSize sizeHint() const override;

signals:
    void findPreviousRequested(const QString& text, bool caseSensitive);
    void findNextRequested(const QString& text, bool caseSensitive);
    void replaceRequested(const QString& find, const QString& replace, bool caseSensitive);
    void replaceAllRequested(const QString& find, const QString& replace, bool caseSensitive);

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;

private:
    ElPlus::ElInput* m_find = nullptr;
    ElPlus::ElInput* m_replace = nullptr;
    ElPlus::ElSwitch* m_case = nullptr;
    ElPlus::ElButton* m_prevButton = nullptr;
    ElPlus::ElButton* m_findButton = nullptr;
    ElPlus::ElButton* m_replaceButton = nullptr;
    ElPlus::ElButton* m_replaceAllButton = nullptr;
    QString m_status;
};

/** @brief 附件管理对话框内容：过滤框 + 附件列表 + 添加 / 打开 / 删除。 */
class DiaryAttachmentManager : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryAttachmentManager(QWidget* parent = nullptr);

    void setAttachments(const QList<DiaryAttachment>& attachments);
    void setEntryTitle(const QString& title);
    QString selectedAttachmentId() const;
    QSize sizeHint() const override;

signals:
    void addFileRequested();
    void addLinkRequested();
    void addCommentRequested();
    void openRequested(const QString& attachmentId);
    void deleteRequested(const QString& attachmentId);

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;

private:
    void rebuildRows();
    void layoutChildren();

    QList<DiaryAttachment> m_attachments;
    QString m_entryTitle;
    ElPlus::ElInput* m_filter = nullptr;
    DiaryRowList* m_list = nullptr;
    ElPlus::ElButton* m_addFile = nullptr;
    ElPlus::ElButton* m_addLink = nullptr;
    ElPlus::ElButton* m_addComment = nullptr;
    ElPlus::ElButton* m_open = nullptr;
    ElPlus::ElButton* m_delete = nullptr;
};

/** @brief 统计对话框内容：总量卡片 + 年度月度字数柱状图（ElChart）。 */
class DiaryStatsContent : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryStatsContent(QWidget* parent = nullptr);

    void setNotebook(const DiaryNotebook* notebook);
    void setYear(int year);
    int year() const { return m_year; }
    ElPlus::ElChart* chart() const { return m_chart; }
    QSize sizeHint() const override { return QSize(560, 430); }

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;

private:
    void refresh();

    const DiaryNotebook* m_notebook = nullptr;
    int m_year = 2026;
    ElPlus::ElChart* m_chart = nullptr;
    ElPlus::ElButton* m_prevYear = nullptr;
    ElPlus::ElButton* m_nextYear = nullptr;
    QStringList m_summary;
};

/** @brief 本地写作助手内容（离线：摘要 / 关键词 / 写作建议 / 周月年总结）。 */
class DiaryAiContent : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryAiContent(QWidget* parent = nullptr);

    void setScopeText(const QString& text);
    void setResult(const QString& text);
    ElPlus::ElInput* resultView() const { return m_result; }
    QSize sizeHint() const override { return QSize(520, 420); }

signals:
    void actionRequested(const QString& action);

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;

private:
    void layoutChildren();

    QString m_scopeText;
    QList<QPair<QString, QString>> m_actions;
    QList<ElPlus::ElButton*> m_buttons;
    ElPlus::ElInput* m_result = nullptr;
};

/** @brief 编辑区大纲面板：提取富文本 / Markdown 标题，点击跳转。 */
class DiaryOutlineWidget : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryOutlineWidget(QWidget* parent = nullptr);

    void setContent(const DiaryEntry* entry);
    void clear();
    int itemCount() const { return m_items.size(); }
    QSize sizeHint() const override { return QSize(170, 320); }

signals:
    /** @brief 点击标题：text 为标题文字，line 为 Markdown 行号 / 富文本块序号。 */
    void headingActivated(const QString& text, int line);

protected:
    void paintContent(QPainter* painter) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;
    void wheelEvent(QWheelEvent* event) override;

private:
    struct Item {
        QString text;
        int level = 1;
        int line = 0;
        QRectF rect;
    };
    void rebuild(const QString& content, bool markdown);

    QList<Item> m_items;
    int m_hover = -1;
    double m_scroll = 0;
};

/** @brief Markdown 源码编辑器（QPlainTextEdit 子类）：左侧行号区 + 当前行高亮。 */
class DiaryMarkdownSource : public QPlainTextEdit {
    Q_OBJECT
public:
    explicit DiaryMarkdownSource(QWidget* parent = nullptr);

    int lineNumberAreaWidth() const;
    void paintLineNumbers(QPaintEvent* event);
    void updateLineNumberAreaGeometry();

protected:
    void resizeEvent(QResizeEvent* event) override;

private:
    QWidget* m_lineArea = nullptr;
};

/** @brief Markdown 编辑模式：左侧源码（带行号与语法高亮）+ 右侧实时预览（ElMarkdown）。 */
class DiaryMarkdownEditor : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryMarkdownEditor(QWidget* parent = nullptr);

    void setMarkdown(const QString& text);
    QString markdown() const;
    DiaryMarkdownSource* source() const { return m_source; }
    ElPlus::ElMarkdown* preview() const { return m_preview; }
    void setPreviewVisible(bool visible);
    bool previewVisible() const { return m_previewVisible; }
    void setZoomPercent(int percent);
    void setWarmPaper(bool warm);
    /** @brief 设置 Markdown 图片相对路径解析目录；同时作用于源码预览与图片加载。 */
    void setBaseDirectory(const QString& directory);
    QString baseDirectory() const { return m_baseDirectory; }
    void insertText(const QString& text);
    void applyStyle();
    QSize sizeHint() const override { return QSize(640, 420); }

signals:
    void textChanged();
    void zoomChanged(int percent);

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;
    void onThemeChanged() override;
    void wheelEvent(QWheelEvent* event) override;

private:
    void layoutChildren();
    void updatePreview();
    void updateCurrentLineHighlight();

    DiaryMarkdownSource* m_source = nullptr;
    ElPlus::ElMarkdown* m_preview = nullptr;
    QSyntaxHighlighter* m_highlighter = nullptr;
    bool m_previewVisible = true;
    bool m_warmPaper = false;
    int m_zoom = 100;
    QString m_baseDirectory;
};

/** @brief 日历备忘编辑表单：标题 / 内容 / 日期 / 时间 / 重复 / 提前提醒 / 启用。 */
class DiaryMemoForm : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryMemoForm(QWidget* parent = nullptr);

    void reset();
    void setMemo(const DiaryMemo& memo);
    void setDate(const QDate& date);
    QString title() const;
    QString content() const;
    QDate date() const;
    QTime time() const;
    int repeat() const;
    int remindMinutes() const;
    bool enabled() const;
    QSize sizeHint() const override { return QSize(420, 286); }

signals:
    void saveRequested();
    void deleteRequested();
    void cancelled();

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;

private:
    ElPlus::ElInput* m_title = nullptr;
    ElPlus::ElInput* m_content = nullptr;
    ElPlus::ElInput* m_date = nullptr;
    ElPlus::ElInput* m_time = nullptr;
    ElPlus::ElSelect* m_repeat = nullptr;
    ElPlus::ElInput* m_remind = nullptr;
    ElPlus::ElSwitch* m_enabled = nullptr;
    ElPlus::ElButton* m_save = nullptr;
    ElPlus::ElButton* m_delete = nullptr;
    ElPlus::ElButton* m_cancel = nullptr;
    bool m_editing = false;
};

/** @brief 独立阅读窗口（富文本渲染 + 缩放 + 导出 PDF）。 */
class DiaryReaderWindow : public QWidget {
    Q_OBJECT
public:
    explicit DiaryReaderWindow(QWidget* parent = nullptr);

    void setEntry(const DiaryEntry& entry);
    void setZoomPercent(int percent);
    int zoomPercent() const { return m_zoom; }
    DiaryRichText* richText() const { return m_richText; }
    /** @brief 设置正文图片相对路径解析目录（日记本所在目录）。 */
    void setBaseDirectory(const QString& directory);

signals:
    void exportPdfRequested(const QString& entryId);

protected:
    void keyPressEvent(QKeyEvent* event) override;
    void resizeEvent(QResizeEvent* event) override;

private:
    DiaryRichText* m_richText = nullptr;
    ElPlus::ElButton* m_zoomOut = nullptr;
    ElPlus::ElButton* m_zoomIn = nullptr;
    ElPlus::ElButton* m_exportPdf = nullptr;
    QString m_entryId;
    QString m_baseDirectory;
    int m_zoom = 100;
};

/** @brief 图片查看窗口：滚轮缩放、左右旋转、适应窗口。 */
class DiaryImageViewer : public QWidget {
    Q_OBJECT
public:
    explicit DiaryImageViewer(QWidget* parent = nullptr);

    bool loadImage(const QString& path);
    QImage image() const { return m_image; }
    int zoomPercent() const { return m_zoom; }
    void setZoomPercent(int percent);
    void rotate(int degrees);

protected:
    void paintEvent(QPaintEvent* event) override;
    void wheelEvent(QWheelEvent* event) override;
    void keyPressEvent(QKeyEvent* event) override;

private:
    QImage m_image;
    int m_zoom = 100;
    int m_rotation = 0;
};

} // namespace DiaryUi
