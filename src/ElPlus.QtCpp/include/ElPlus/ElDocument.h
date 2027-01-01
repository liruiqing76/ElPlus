#pragma once

#include "ElEnums.h"
#include "ElOverlay.h"
#include "ElWidget.h"

#include <QImage>
#include <QList>
#include <QPointer>
#include <QRectF>
#include <QStringList>

class QLineEdit;
class QSyntaxHighlighter;
class QTextDocument;
class QTextEdit;

namespace ElPlus {

/**
 * @brief 设置文档基准目录并加载文档中引用的相对 / 本地图片资源。
 *
 * baseDirectory 非空时会设置 `QTextDocument::baseUrl`，并把图片片段的相对路径、`file://` 与绝对路径
 * 解析成 `QImage` 注册到 `QTextDocument::ImageResource`（资源键仍为文档里保存的原始名称，便于整体迁移）；
 * 空字符串会清空基准目录。文档资源变化后会触发重新布局。
 */
void elResolveDocumentImages(QTextDocument& document, const QString& baseDirectory);

// ═══════════════════════════════════════════════════════════════════════════
// Markdown
// ═══════════════════════════════════════════════════════════════════════════

/**
 * @brief Markdown 渲染与流式展示（对应 ElMarkdown）。
 *
 * 限制：QtCpp 版为只读预览视图（无源码编辑框 / 分屏模式）；工具栏的复制按钮有效，
 * B / I / H / • / </> 仅保留视觉入口，不修改文档内容。
 */
class ElMarkdown : public ElWidget {
    Q_OBJECT
public:
    explicit ElMarkdown(const QString& text = QString(), QWidget* parent = nullptr);
    ~ElMarkdown() override;

    QString text() const { return m_text; }
    void setText(const QString& text);
    void setMarkdown(const QString& text) { setText(text); }
    void appendText(const QString& chunk);
    void clear();
    bool streaming() const { return m_streaming; }
    void setStreaming(bool streaming);
    bool showToolbar() const { return m_showToolbar; }
    void setShowToolbar(bool show);
    double markdownFontSize() const { return m_fontSize; }
    void setMarkdownFontSize(double size);
    /** @brief Markdown 中相对图片路径的基准目录（通常为日记本所在目录）；空字符串表示不解析相对路径。 */
    QString baseDirectory() const { return m_baseDirectory; }
    /** @brief 设置相对图片路径基准目录并重新构建预览文档。 */
    void setBaseDirectory(const QString& directory);
    QString exportHtml() const;
    void copyMarkdown();
    QSize sizeHint() const override;

signals:
    /** @brief 复制 Markdown 源码到剪贴板。 */
    void copied();

protected:
    void paintContent(QPainter* painter) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;
    void wheelEvent(QWheelEvent* event) override;

private:
    QStringList toolbarActions() const;
    QRectF toolbarRect() const;
    QList<QRectF> toolbarButtonRects() const;
    QString toHtmlFragment() const;
    void rebuildDocument();

    QString m_text;
    bool m_streaming = false;
    bool m_showToolbar = true;
    double m_fontSize = 0;
    QString m_baseDirectory;
    double m_scroll = 0;
    int m_hoverButton = -1;
    QTextDocument* m_document = nullptr;
};

// ═══════════════════════════════════════════════════════════════════════════
// RichText
// ═══════════════════════════════════════════════════════════════════════════

/** @brief 富文本编辑器（对应 ElRichText）：内嵌 QTextEdit + 令牌化工具栏。 */
class ElRichText : public ElWidget {
    Q_OBJECT
public:
    explicit ElRichText(const QString& text = QString(), QWidget* parent = nullptr);
    ~ElRichText() override;

    QString html() const;
    void setHtml(const QString& htmlText);
    QString text() const;
    void setText(const QString& text);
    QString plainText() const { return text(); }
    QString placeholder() const { return m_placeholder; }
    void setPlaceholder(const QString& placeholder);
    bool toolbar() const { return m_toolbar; }
    void setToolbar(bool show);
    void clear();

    void setBold(bool enabled = true);
    void setItalic(bool enabled = true);
    void setUnderline(bool enabled = true);
    void toggleBold() { setBold(!isBoldActive()); }
    void toggleItalic() { setItalic(!isItalicActive()); }
    void toggleUnderline() { setUnderline(!isUnderlineActive()); }
    void setAlignment(Qt::Alignment alignment);
    void toggleHeading();
    void toggleList(const QString& kind = QStringLiteral("ul"));
    void clearFormat();
    bool isBoldActive() const;
    bool isItalicActive() const;
    bool isUnderlineActive() const;
    QTextEdit* editor() const { return m_editor; }
    /** @brief 是否启用代码块语法高亮（默认开启；按 Consolas / Courier New 字体识别代码块并自动探测语言）。 */
    bool codeHighlightEnabled() const { return m_codeHighlight; }
    /** @brief 启用 / 关闭代码块语法高亮并立即刷新格式。 */
    void setCodeHighlightEnabled(bool enabled);
    /** @brief 重新执行代码块语法高亮（切换代码块样式或主题后调用）。 */
    void refreshCodeHighlight();
    /** @brief 文档中相对图片路径的基准目录；空字符串表示不解析相对路径。 */
    QString baseDirectory() const { return m_baseDirectory; }
    /** @brief 设置相对图片路径基准目录并重新加载文档内图片资源（与 ElMarkdown 保持一致）。 */
    void setBaseDirectory(const QString& directory);
    /** @brief 按当前基准目录重新解析文档内相对 / 本地图片资源并刷新视图。 */
    void syncImageResources();
    QSize sizeHint() const override;

signals:
    /** @brief 编辑内容变化。 */
    void textChanged();

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;
    void onThemeChanged() override;

private:
    struct ToolButton { QString id; QString icon; QString tip; };
    QList<ToolButton> buttons() const;
    QRectF toolbarRect() const;
    QList<QRectF> buttonRects() const;
    QRectF editorRect() const;
    void layoutEditor();
    int buttonAt(const QPointF& pos) const;
    void applyEditorStyle();
    void activateTool(const QString& id);

    QTextEdit* m_editor = nullptr;
    QSyntaxHighlighter* m_codeHighlighter = nullptr;
    QString m_placeholder;
    QString m_baseDirectory;
    bool m_toolbar = true;
    bool m_codeHighlight = true;
    int m_hoverButton = -1;
};

// ═══════════════════════════════════════════════════════════════════════════
// ImageCropper
// ═══════════════════════════════════════════════════════════════════════════

/** @brief 图片裁剪（对应 ElImageCropper）：缩放 / 拖动 / 8 向手柄裁剪框。 */
class ElImageCropper : public ElWidget {
    Q_OBJECT
public:
    explicit ElImageCropper(QWidget* parent = nullptr);
    bool loadImage(const QString& path);
    bool setImage(const QImage& image);
    const QImage& image() const { return m_image; }
    bool hasImage() const { return !m_image.isNull(); }
    void clear();

    double aspectRatio() const { return m_aspectRatio; }
    void setAspectRatio(double ratio);
    double minCropWidth() const { return m_minWidth; }
    void setMinCropWidth(double width) { m_minWidth = width; }
    double minCropHeight() const { return m_minHeight; }
    void setMinCropHeight(double height) { m_minHeight = height; }
    double zoom() const { return m_zoom; }
    void setZoom(double zoom);
    void zoomIn();
    void zoomOut();
    double zoomStep() const { return m_zoomStep; }
    void setZoomStep(double step) { m_zoomStep = qMax(1.01, step); }
    QPointF offset() const { return m_offset; }
    void setOffset(const QPointF& offset);
    int outputWidth() const { return m_outputWidth; }
    void setOutputWidth(int width) { m_outputWidth = width; }
    int outputHeight() const { return m_outputHeight; }
    void setOutputHeight(int height) { m_outputHeight = height; }
    QRectF cropRect() const { return m_crop; }
    void setCropRect(const QRectF& rect);
    QImage croppedImage() const;
    void reset();
    QSize sizeHint() const override;

signals:
    /** @brief 裁剪框变化。 */
    void cropChanged(const QRectF& rect);
    /** @brief 缩放或图片偏移变化。 */
    void viewChanged();

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;
    void mousePressEvent(QMouseEvent* event) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void wheelEvent(QWheelEvent* event) override;

private:
    QRectF imageRect() const;
    QRectF defaultCropRect() const;
    QList<QRectF> handleRects() const;
    int handleAt(const QPointF& pos) const;
    void clampCrop();

    QImage m_image;
    double m_aspectRatio = 0;
    double m_zoom = 1.0;
    double m_zoomStep = 1.2;
    double m_minWidth = 0;
    double m_minHeight = 0;
    int m_outputWidth = 0;
    int m_outputHeight = 0;
    QPointF m_offset;
    QRectF m_crop;
    int m_activeHandle = -1;
    QPointF m_dragStart;
    QPointF m_dragOffset;
    QRectF m_dragCrop;
};

// ═══════════════════════════════════════════════════════════════════════════
// TerminalView
// ═══════════════════════════════════════════════════════════════════════════

/** @brief 终端输出视图（对应 ElTerminalView）：按行着色、自动滚动、滚轮回看。 */
class ElTerminalView : public ElWidget {
    Q_OBJECT
public:
    explicit ElTerminalView(const QString& title = QString(), QWidget* parent = nullptr);
    void appendLine(const QString& text, const QString& stream = QStringLiteral("stdout"));
    void appendText(const QString& text, const QString& stream = QStringLiteral("stdout"));
    void setText(const QString& text);
    QString text() const;
    QStringList lines() const;
    void clear();
    QString title() const { return m_title; }
    void setTitle(const QString& title);
    QString prompt() const { return m_prompt; }
    void setPrompt(const QString& prompt);
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;
    void wheelEvent(QWheelEvent* event) override;

private:
    struct Line { QString text; QString stream; };
    QRectF outputRect() const;
    double lineHeight() const;

    QList<Line> m_lines;
    QString m_title;
    QString m_prompt;
    int m_scrollLines = 0;
};

// ═══════════════════════════════════════════════════════════════════════════
// Watermark
// ═══════════════════════════════════════════════════════════════════════════

/** @brief 水印（对应 ElWatermark）：平铺旋转文案 + 可选内容控件。 */
class ElWatermark : public ElWidget {
    Q_OBJECT
public:
    explicit ElWatermark(const QString& text = QString(), QWidget* parent = nullptr);
    QString watermarkText() const { return m_text; }
    void setWatermarkText(const QString& text);
    double fontSize() const { return m_fontSize; }
    void setFontSize(double size) { m_fontSize = size; update(); }
    QString colorSpec() const { return m_colorSpec; }
    void setColorSpec(const QString& spec) { m_colorSpec = spec; update(); }
    double rotate() const { return m_rotate; }
    void setRotate(double degrees) { m_rotate = degrees; update(); }
    double gapX() const { return m_gapX; }
    void setGapX(double gap) { m_gapX = qMax(20.0, gap); update(); }
    double gapY() const { return m_gapY; }
    void setGapY(double gap) { m_gapY = qMax(20.0, gap); update(); }
    double opacity() const { return m_opacity; }
    void setOpacity(double opacity) { m_opacity = qBound(0.0, opacity, 1.0); update(); }
    QWidget* content() const { return m_content; }
    void setContent(QWidget* widget);
    QWidget* add(QWidget* widget) { setContent(widget); return widget; }
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;

private:
    QColor resolvedColor() const;

    QString m_text;
    double m_fontSize = 0;
    QString m_colorSpec;
    double m_rotate = -22;
    double m_gapX = 120;
    double m_gapY = 120;
    double m_opacity = 0.18;
    QPointer<QWidget> m_content;
};

// ═══════════════════════════════════════════════════════════════════════════
// Tour
// ═══════════════════════════════════════════════════════════════════════════

/** @brief 漫游式用户引导（对应 ElTour）：聚光遮罩 + 跟随目标的卡片。 */
class ElTour : public ElOverlay {
    Q_OBJECT
public:
    explicit ElTour(QWidget* parent = nullptr);
    int addStep(QWidget* target, const QString& title, const QString& description = QString(),
                ElOverlayPlacement placement = ElOverlayPlacement::Bottom);
    int stepCount() const { return m_steps.size(); }
    int current() const { return m_current; }
    void setCurrent(int index);
    bool isActive() const { return m_active; }
    void start(QWidget* host = nullptr);
    void next();
    void prev();
    void stop();
    void finish();
    QSize sizeHint() const override;

signals:
    /** @brief 当前步骤变化。 */
    void stepChanged(int index);
    /** @brief 引导完成。 */
    void finished();
    /** @brief 引导中途关闭。 */
    void stopped();

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void keyPressEvent(QKeyEvent* event) override;

private:
    struct Step {
        QPointer<QWidget> target;
        QString title;
        QString description;
        ElOverlayPlacement placement = ElOverlayPlacement::Bottom;
    };
    QRectF targetLocalRect() const;
    QRectF cardRect() const;
    QRectF prevButtonRect() const;
    QRectF nextButtonRect() const;
    int cardHeight(double width) const;

    QList<Step> m_steps;
    int m_current = 0;
    bool m_active = false;
    int m_hoverButton = 0;
    QPointer<QWidget> m_hostWindow;
};

// ═══════════════════════════════════════════════════════════════════════════
// Wizard
// ═══════════════════════════════════════════════════════════════════════════

/** @brief 分步向导（对应 ElWizard）：步骤头 + 内容页 + 底部按钮。 */
class ElWizard : public ElWidget {
    Q_OBJECT
public:
    explicit ElWizard(QWidget* parent = nullptr);
    QString prevText() const { return m_prevText; }
    void setPrevText(const QString& text) { m_prevText = text; update(); }
    QString nextText() const { return m_nextText; }
    void setNextText(const QString& text) { m_nextText = text; update(); }
    QString finishText() const { return m_finishText; }
    void setFinishText(const QString& text) { m_finishText = text; update(); }
    int current() const { return m_current; }
    void setCurrent(int index);
    int addStep(const QString& title, QWidget* pageWidget = nullptr, const QString& description = QString());
    int stepCount() const { return m_steps.size(); }
    void next();
    void prev();
    void finish();
    QSize sizeHint() const override;

signals:
    /** @brief 当前步骤变化。 */
    void currentChanged(int index);
    /** @brief 点击完成。 */
    void finished();

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;

private:
    struct Step {
        QString title;
        QString description;
        QPointer<QWidget> page;
    };
    double headerHeight() const;
    double footerHeight() const;
    QRectF contentRect() const;
    QRectF prevRect() const;
    QRectF nextRect() const;
    QList<QRectF> stepRects() const;
    void syncPages();

    QList<Step> m_steps;
    int m_current = 0;
    QString m_prevText;
    QString m_nextText;
    QString m_finishText;
    int m_hoverButton = 0;
};

// ═══════════════════════════════════════════════════════════════════════════
// CommandPalette
// ═══════════════════════════════════════════════════════════════════════════

/** @brief 命令面板条目（对应 ElCommandPaletteItem）。 */
class ElCommandPaletteItem {
public:
    ElCommandPaletteItem() = default;
    ElCommandPaletteItem(const QString& title, const QString& subtitle = QString(),
                         const QString& category = QString(), const QString& shortcut = QString(),
                         const QStringList& keywords = {})
        : title(title), subtitle(subtitle), category(category), shortcut(shortcut), keywords(keywords) {}
    QString id;
    QString title;
    QString subtitle;
    QString category;
    QString shortcut;
    QStringList keywords;
};

/** @brief 命令面板执行事件参数（对应 ElCommandPaletteExecutedEventArgs）。 */
class ElCommandPaletteExecutedEventArgs {
public:
    ElCommandPaletteExecutedEventArgs() = default;
    explicit ElCommandPaletteExecutedEventArgs(const ElCommandPaletteItem& item)
        : id(item.id), title(item.title) {}
    QString id;
    QString title;
};

/** @brief 命令（ElCommand 的简化数据形态，供命令面板使用）。 */
class ElCommand : public ElCommandPaletteItem {
public:
    using ElCommandPaletteItem::ElCommandPaletteItem;
};

/** @brief 命令分组（对应 ElCommandGroup）。 */
class ElCommandGroup {
public:
    QString name;
    QList<ElCommand> commands;
};

/** @brief 命令面板（对应 ElCommandPalette）：搜索过滤 + 键盘导航 + 执行命令。 */
class ElCommandPalette : public ElOverlay {
    Q_OBJECT
public:
    explicit ElCommandPalette(QWidget* parent = nullptr);
    ~ElCommandPalette() override;
    QString placeholder() const { return m_placeholder; }
    void setPlaceholder(const QString& text);
    int addCommand(const QString& title, const QString& subtitle = QString(),
                   const QString& category = QString(), const QString& shortcut = QString(),
                   const QStringList& keywords = {});
    int addItem(const ElCommandPaletteItem& item);
    void setItems(const QList<ElCommandPaletteItem>& items);
    const QList<ElCommandPaletteItem>& items() const { return m_items; }
    QString filterText() const { return m_filter; }
    void setFilterText(const QString& text);
    QList<ElCommandPaletteItem> visibleCommands() const;
    bool isOpen() const { return m_isOpen; }
    void open(QWidget* host = nullptr);
    void closePalette();
    void toggle(QWidget* host = nullptr);
    QSize sizeHint() const override;

signals:
    /** @brief 执行命令。 */
    void executed(const ElCommandPaletteExecutedEventArgs& args);

protected:
    QSize bodySizeHint() const override { return sizeHint(); }
    void paintContent(QPainter* painter) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void keyPressEvent(QKeyEvent* event) override;
    bool eventFilter(QObject* watched, QEvent* event) override;

private:
    QRectF panelRect() const;
    QRectF inputRect() const;
    struct Row { int itemIndex = -1; QRectF rect; bool header = false; QString category; };
    QList<Row> rows() const;
    int rowAt(const QPointF& pos) const;
    void activate(int visibleIndex);
    void syncInput();
    void applyInputStyle();

    QList<ElCommandPaletteItem> m_items;
    QString m_placeholder;
    QString m_filter;
    QLineEdit* m_filterEdit = nullptr;
    int m_selected = 0;
    int m_hoverRow = -1;
    QPointer<QWidget> m_host;
};

} // namespace ElPlus
