#pragma once

#include "DiaryDialogs.h"
#include "DiaryExtras.h"

#include <QDate>
#include <QImage>
#include <QList>
#include <QPointer>
#include <QRect>
#include <QRectF>
#include <QString>
#include <QStringList>

class QPainter;
class QTextDocument;

namespace DiaryUi {

/** @brief 人生月历：以 100 年 × 12 个月方格展示已经走过与剩余的人生月份。 */
class DiaryLifeCalendarWidget : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryLifeCalendarWidget(QWidget* parent = nullptr);

    void setBirthDate(const QDate& date);
    QDate birthDate() const { return m_birthDate; }
    /** @brief 设置“今天”（便于测试，默认取系统当前日期）。 */
    void setToday(const QDate& date);
    QDate today() const;
    /** @brief 已经走过的月份数（0–1200，负数截为 0）。 */
    int monthsLived() const;
    /** @brief 剩余月份数（0–1200）。 */
    int remainingMonths() const;
    int totalMonths() const { return 100 * 12; }
    /** @brief 某个月份（0 起，出生后第 N 个月）在控件坐标系中的矩形。 */
    QRectF cellRectForMonth(int monthsSinceBirth) const;
    /** @brief 指定年份（0–99 岁）行顶部的 y 坐标。 */
    double rowY(int age) const;
    QSize sizeHint() const override { return QSize(760, 420); }

protected:
    void paintContent(QPainter* painter) override;
    void wheelEvent(QWheelEvent* event) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;
    void resizeEvent(QResizeEvent* event) override;

private:
    void clampScroll();
    int cellAt(const QPointF& pos) const;

    QDate m_birthDate;
    QDate m_today;
    double m_scroll = 0;
    int m_hover = -1;
};

/** @brief 人生月历面板：出生日期输入 + 人生月历网格（用于对话框内容）。 */
class DiaryLifeCalendarPanel : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryLifeCalendarPanel(QWidget* parent = nullptr);

    void setBirthDate(const QDate& date);
    QDate birthDate() const { return m_birthDate; }
    DiaryLifeCalendarWidget* calendar() const { return m_calendar; }
    ElPlus::ElInput* birthInput() const { return m_birth; }
    void applyInput();
    QSize sizeHint() const override { return QSize(820, 500); }

signals:
    void birthDateChanged(const QDate& date);

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;

private:
    ElPlus::ElInput* m_birth = nullptr;
    ElPlus::ElButton* m_apply = nullptr;
    DiaryLifeCalendarWidget* m_calendar = nullptr;
    QDate m_birthDate;
};

/**
 * @brief 图片编辑器：裁剪选区、自由涂鸦（颜色 / 粗细 / 撤销）、旋转 90°、滚轮缩放与保存。
 *
 * 双击编辑器中的图片或右键「编辑图片」打开；保存后回写原图片并刷新文档资源。
 */
class DiaryImageEditor : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryImageEditor(QWidget* parent = nullptr);

    bool loadImage(const QString& path);
    void setImage(const QImage& image);
    QImage image() const { return m_image; }
    QString filePath() const { return m_path; }
    bool hasImage() const { return !m_image.isNull(); }

    /** @brief 当前工具：`crop`（裁剪选区）或 `pen`（涂鸦画笔）。 */
    void setTool(const QString& tool);
    QString tool() const { return m_tool; }
    void setBrushColor(const QColor& color);
    QColor brushColor() const { return m_brushColor; }
    void setBrushWidth(int width);
    int brushWidth() const { return m_brushWidth; }

    /** @brief 设置图片像素坐标系的裁剪选区（自动裁剪到图片范围）。 */
    void setCropRect(const QRect& rect);
    QRect cropRect() const { return m_cropRect; }
    bool hasCropSelection() const;
    /** @brief 按当前选区裁剪图片；返回是否裁剪成功（可撤销）。 */
    bool cropToSelection();

    /** @brief 画笔：以图片像素坐标绘制一段自由涂鸦（用于鼠标交互与自动化测试）。 */
    void beginStroke(const QPointF& imagePoint);
    void addStrokePoint(const QPointF& imagePoint);
    void endStroke();
    bool isDrawing() const { return m_drawing; }

    bool undo();
    bool canUndo() const { return !m_undo.isEmpty(); }
    void rotate90();
    bool saveToFile(const QString& path = QString());
    int zoomPercent() const { return m_zoom; }
    void setZoomPercent(int percent);
    void resetZoomToFit();

    QSize sizeHint() const override { return QSize(760, 520); }

signals:
    void saved(const QString& path);
    void cancelled();

protected:
    void paintContent(QPainter* painter) override;
    void mousePressEvent(QMouseEvent* event) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void mouseDoubleClickEvent(QMouseEvent* event) override;
    void wheelEvent(QWheelEvent* event) override;
    void keyPressEvent(QKeyEvent* event) override;
    void resizeEvent(QResizeEvent* event) override;

private:
    struct ToolButton {
        QRectF rect;
        QString id;
        QString label;
    };
    QList<ToolButton> toolButtons() const;
    QColor swatchColor(int index) const;
    QList<QRectF> swatchRects() const;
    QRectF canvasRect() const;
    QRectF imageDrawRect() const;
    QPointF viewToImage(const QPointF& viewPoint) const;
    void drawSegment(const QPointF& from, const QPointF& to);
    void updateStatus();

    QString m_path;
    QImage m_image;
    QList<QImage> m_undo;
    QString m_tool = QStringLiteral("crop");
    QColor m_brushColor;
    int m_brushWidth = 3;
    QRect m_cropRect;
    bool m_hasCrop = false;
    bool m_cropDragging = false;
    QPointF m_cropStart;
    bool m_drawing = false;
    QPointF m_lastPoint;
    int m_zoom = 100;
    bool m_fit = true;
    QString m_status;
};

/**
 * @brief Word 风格分页视图：按 A4 纸张尺寸分页渲染当前文章，支持缩放与翻页滚动。
 *
 * 只读页面模式；双击页面回到编辑。页面背景使用当前纸张 / 纸纹。
 */
class DiaryPageView : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryPageView(QWidget* parent = nullptr);
    ~DiaryPageView() override;

    void setHtml(const QString& html, const QString& baseDirectory, const DiaryPaperDef& paper);
    void setPaper(const DiaryPaperDef& paper);
    DiaryPaperDef paper() const { return m_paper; }
    void setZoomPercent(int percent);
    int zoomPercent() const { return m_zoom; }
    int pageCount() const { return m_pageCount; }
    int currentPage() const;
    void setCurrentPage(int page);
    double scrollOffset() const { return m_scroll; }
    void setScrollOffset(double y);
    QImage renderPage(int page, double scale = 1.0) const;
    double pageWidth() const { return 794.0; }
    double pageHeight() const { return 1123.0; }
    double contentWidth() const { return 666.0; }
    double contentHeight() const { return 995.0; }
    QSize sizeHint() const override { return QSize(720, 480); }

signals:
    void pageChanged(int page, int count);
    void editRequested();

protected:
    void paintContent(QPainter* painter) override;
    void wheelEvent(QWheelEvent* event) override;
    void mouseDoubleClickEvent(QMouseEvent* event) override;
    void keyPressEvent(QKeyEvent* event) override;
    void resizeEvent(QResizeEvent* event) override;

private:
    void relayout();
    double pageGap() const { return 16.0; }
    double contentTotalHeight() const;
    void clampScroll();

    QTextDocument* m_document = nullptr;
    DiaryPaperDef m_paper;
    QString m_baseDirectory;
    int m_pageCount = 1;
    int m_zoom = 100;
    double m_scroll = 0;
    int m_lastPage = -1;
};

/** @brief 模板管理器：内置 / 自定义模板列表 + 名称 / 说明 / 内容编辑 + 新建 / 保存 / 删除 / 插入 / 设为默认。 */
class DiaryTemplateManager : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryTemplateManager(QWidget* parent = nullptr);

    void setTemplates(const QList<DiaryTemplateDef>& templates, const QString& defaultName = QString());
    void selectTemplate(const QString& name);
    QString selectedName() const;
    QString nameText() const;
    QString descriptionText() const;
    QString contentText() const;
    QStringList templateNames() const;
    DiaryRowList* list() const { return m_list; }
    QSize sizeHint() const override { return QSize(760, 460); }

signals:
    void saveRequested(const QString& name, const QString& description, const QString& content);
    void deleteRequested(const QString& name);
    void applyRequested(const QString& name);
    void defaultRequested(const QString& name);
    void newRequested();

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;

private:
    void showTemplate(const QString& name);
    void layoutChildren();

    DiaryRowList* m_list = nullptr;
    ElPlus::ElInput* m_name = nullptr;
    ElPlus::ElInput* m_desc = nullptr;
    ElPlus::ElInput* m_content = nullptr;
    ElPlus::ElButton* m_new = nullptr;
    ElPlus::ElButton* m_save = nullptr;
    ElPlus::ElButton* m_delete = nullptr;
    ElPlus::ElButton* m_apply = nullptr;
    ElPlus::ElButton* m_default = nullptr;
    QList<DiaryTemplateDef> m_templates;
    QString m_defaultName;
    QString m_selected;
};

/** @brief 纸张预览小部件：平铺显示纸张底色与纸纹。 */
class DiaryPaperPreview : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryPaperPreview(QWidget* parent = nullptr);
    void setPaper(const DiaryPaperDef& paper);
    DiaryPaperDef paper() const { return m_paper; }
    QSize sizeHint() const override { return QSize(260, 170); }

protected:
    void paintContent(QPainter* painter) override;

private:
    DiaryPaperDef m_paper;
};

/** @brief 纸张 / 纸纹管理器：选择、预览、应用、设为默认，新建 / 保存 / 删除自定义纸纹。 */
class DiaryPaperManager : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryPaperManager(QWidget* parent = nullptr);

    void setPapers(const QList<DiaryPaperDef>& papers, const QString& defaultName = QString());
    void selectPaper(const QString& name);
    QString selectedName() const;
    QStringList paperNames() const;
    DiaryPaperDef currentDef() const;
    DiaryRowList* list() const { return m_list; }
    DiaryPaperPreview* preview() const { return m_preview; }
    QSize sizeHint() const override { return QSize(760, 440); }

signals:
    void saveRequested(const DiaryPaperDef& paper);
    void deleteRequested(const QString& name);
    void applyRequested(const QString& name);
    void defaultRequested(const QString& name);

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;

private:
    void showPaper(const QString& name);
    void layoutChildren();

    DiaryRowList* m_list = nullptr;
    DiaryPaperPreview* m_preview = nullptr;
    ElPlus::ElInput* m_name = nullptr;
    ElPlus::ElSelect* m_kind = nullptr;
    ElPlus::ElInput* m_spacing = nullptr;
    ElPlus::ElColorPicker* m_baseColor = nullptr;
    ElPlus::ElColorPicker* m_lineColor = nullptr;
    ElPlus::ElButton* m_save = nullptr;
    ElPlus::ElButton* m_delete = nullptr;
    ElPlus::ElButton* m_apply = nullptr;
    ElPlus::ElButton* m_default = nullptr;
    QList<DiaryPaperDef> m_papers;
    QString m_defaultName;
    QString m_selected;
};

/** @brief 样式管理器：查看 / 新建 / 编辑 / 删除自定义段落样式。 */
class DiaryStyleManager : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryStyleManager(QWidget* parent = nullptr);

    void setStyles(const QList<DiaryStyleDef>& styles);
    void selectStyle(const QString& name);
    DiaryStyleDef currentDef() const;
    QString selectedName() const;
    QStringList styleNames() const;
    DiaryRowList* list() const { return m_list; }
    QSize sizeHint() const override { return QSize(700, 420); }

signals:
    void saveRequested(const DiaryStyleDef& style);
    void deleteRequested(const QString& name);

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;

private:
    void showStyle(const QString& name);
    void layoutChildren();

    DiaryRowList* m_list = nullptr;
    ElPlus::ElInput* m_name = nullptr;
    ElPlus::ElSelect* m_level = nullptr;
    ElPlus::ElInput* m_scale = nullptr;
    ElPlus::ElInput* m_lineHeight = nullptr;
    ElPlus::ElSelect* m_align = nullptr;
    ElPlus::ElSwitch* m_bold = nullptr;
    ElPlus::ElSwitch* m_italic = nullptr;
    ElPlus::ElSwitch* m_underline = nullptr;
    ElPlus::ElButton* m_save = nullptr;
    ElPlus::ElButton* m_delete = nullptr;
    QList<DiaryStyleDef> m_styles;
    QString m_selected;
};

/** @brief 自定义工具栏对话框内容：勾选需要显示的按钮。 */
class DiaryToolbarCustomize : public ElPlus::ElWidget {
    Q_OBJECT
public:
    explicit DiaryToolbarCustomize(QWidget* parent = nullptr);

    void setCommands(const QStringList& commands);
    QStringList commands() const;
    DiaryRowList* list() const { return m_list; }
    QSize sizeHint() const override { return QSize(460, 480); }

signals:
    void applied(const QStringList& commands);

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;

private:
    DiaryRowList* m_list = nullptr;
    ElPlus::ElButton* m_reset = nullptr;
    ElPlus::ElButton* m_apply = nullptr;
};

} // namespace DiaryUi
