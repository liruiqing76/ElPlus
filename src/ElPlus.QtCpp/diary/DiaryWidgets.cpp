#include "DiaryWidgets.h"
#include "DiaryDialogs.h"
#include "DiaryTools.h"
#include "DiaryExtras.h"
#include "DiaryLunar.h"

#include <ElPlus/ElIcons.h>
#include <ElPlus/ElPainting.h>
#include <ElPlus/ElTheme.h>
#include <ElPlus/ElSyntax.h>

#include <QApplication>
#include <QContextMenuEvent>
#include <QDir>
#include <QFontMetricsF>
#include <QLinearGradient>
#include <QLocale>
#include <QMouseEvent>
#include <QPainter>
#include <QPalette>
#include <QPen>
#include <QPolygonF>
#include <QResizeEvent>
#include <QScrollBar>
#include <QSignalBlocker>
#include <QSyntaxHighlighter>
#include <QTextBlock>
#include <QTextBlockFormat>
#include <QTextCursor>
#include <QTextDocument>
#include <QTextEdit>
#include <QTextList>
#include <QUrl>
#include <QWheelEvent>

using namespace ElPlus;

namespace DiaryUi {

namespace {

QFont diaryFont(double px, int weight = 400, bool italic = false,
                bool underline = false, bool strikeOut = false) {
    return ElPlus::makeFont(ElPlus::ElTheme::font(QStringLiteral("ElFontFamily")), px, weight,
                            italic, underline, strikeOut);
}

void paintIcon(QPainter* painter, const QRectF& rect, const QString& name, const QColor& color) {
    ElPlus::ElIcons::paint(painter, rect, name, elColor(color));
}

QString elided(const QString& text, const QFont& font, double width) {
    return QFontMetricsF(font).elidedText(text, Qt::ElideRight, qMax(0.0, width));
}

QString weekdayName(const QDate& date) {
    return QLocale(QLocale::Chinese, QLocale::China).toString(date, QStringLiteral("dddd"));
}

QString toolbarIconName(const QString& command) {
    static const QHash<QString, QString> icons = {
        {QStringLiteral("edit.undo"), QStringLiteral("RefreshLeft")},
        {QStringLiteral("edit.redo"), QStringLiteral("RefreshRight")},
        {QStringLiteral("edit.cut"), QStringLiteral("Scissor")},
        {QStringLiteral("edit.copy"), QStringLiteral("CopyDocument")},
        {QStringLiteral("edit.paste"), QStringLiteral("DocumentCopy")},
        {QStringLiteral("insert.image"), QStringLiteral("Picture")},
        {QStringLiteral("insert.symbol"), QStringLiteral("Star")},
        {QStringLiteral("insert.todo"), QStringLiteral("CircleCheck")},
        {QStringLiteral("insert.link"), QStringLiteral("Link")},
        {QStringLiteral("insert.table"), QStringLiteral("Grid")},
        {QStringLiteral("format.painter"), QStringLiteral("Brush")},
    };
    return icons.value(command);
}

bool diaryIsCodeBlock(const QTextBlock& block) {
    if (!block.isValid()) return false;
    const QTextBlock::iterator first = block.begin();
    if (first.atEnd()) return false;
    const QTextCharFormat format = first.fragment().charFormat();
    const QStringList families = format.fontFamilies().toStringList();
    return families.contains(QStringLiteral("Consolas")) || families.contains(QStringLiteral("Courier New"));
}

QString diaryCodeBlockLanguage(const QTextBlock& block) {
    QTextBlock start = block;
    while (start.previous().isValid() && diaryIsCodeBlock(start.previous())) start = start.previous();
    QString sample;
    int count = 0;
    for (QTextBlock current = start; current.isValid() && diaryIsCodeBlock(current) && count < 30;
         current = current.next(), ++count) {
        sample += current.text();
        sample += QLatin1Char('\n');
    }
    const QString detected = ElPlus::elSyntaxDetectLanguage(sample);
    return detected.isEmpty() ? QStringLiteral("generic") : detected;
}

struct DiaryRichSyntaxPalette {
    QColor keyword;
    QColor type;
    QColor string;
    QColor comment;
    QColor number;
    QColor preprocessor;
};

DiaryRichSyntaxPalette diaryRichSyntaxPalette(bool dark) {
    if (dark) {
        return {QColor(0x56, 0x9C, 0xD6), QColor(0x4E, 0xC9, 0xB0), QColor(0xCE, 0x91, 0x78),
                QColor(0x6A, 0x99, 0x55), QColor(0xB5, 0xCE, 0xA8), QColor(0xC5, 0x86, 0xC0)};
    }
    return {QColor(0x00, 0x66, 0xCC), QColor(0x7C, 0x3A, 0xED), QColor(0x0A, 0x7D, 0x32),
            QColor(0x6E, 0x77, 0x81), QColor(0xB4, 0x53, 0x09), QColor(0x9A, 0x67, 0x00)};
}

QTextCharFormat diaryRichTokenFormat(ElSyntaxKind kind, const DiaryRichSyntaxPalette& palette) {
    QTextCharFormat format;
    switch (kind) {
    case ElSyntaxKind::Keyword:
        format.setForeground(palette.keyword);
        format.setFontWeight(QFont::DemiBold);
        break;
    case ElSyntaxKind::Type:
        format.setForeground(palette.type);
        break;
    case ElSyntaxKind::String:
        format.setForeground(palette.string);
        break;
    case ElSyntaxKind::Comment:
        format.setForeground(palette.comment);
        format.setFontItalic(true);
        break;
    case ElSyntaxKind::Number:
        format.setForeground(palette.number);
        break;
    case ElSyntaxKind::Preprocessor:
        format.setForeground(palette.preprocessor);
        format.setFontWeight(QFont::DemiBold);
        break;
    }
    return format;
}

class DiaryRichCodeHighlighter : public QSyntaxHighlighter {
public:
    DiaryRichCodeHighlighter(QTextEdit* editor, QTextDocument* document)
        : QSyntaxHighlighter(document), m_editor(editor) {}

protected:
    void highlightBlock(const QString& text) override {
        const QTextBlock block = currentBlock();
        if (!diaryIsCodeBlock(block)) return;
        const QString language = diaryCodeBlockLanguage(block);
        ElSyntaxState state;
        QStringList previousLines;
        for (QTextBlock prev = block.previous(); prev.isValid() && diaryIsCodeBlock(prev); prev = prev.previous()) {
            previousLines.append(prev.text());
        }
        for (int i = previousLines.size() - 1; i >= 0; --i) {
            ElPlus::elSyntaxTokenizeLine(previousLines.at(i), language, &state);
        }
        const QList<ElSyntaxToken> tokens = ElPlus::elSyntaxTokenizeLine(text, language, &state);
        bool darkPalette = false;
        if (m_editor != nullptr) {
            // 浅色纸张使用深色正文，对应浅色语法配色；深色纸张使用深色调色板。
            darkPalette = m_editor->palette().color(QPalette::Text).lightness() >= 128;
        }
        const DiaryRichSyntaxPalette palette = diaryRichSyntaxPalette(darkPalette);
        for (const ElSyntaxToken& token : tokens) {
            setFormat(token.start, token.length, diaryRichTokenFormat(token.kind, palette));
        }
    }

private:
    QTextEdit* m_editor = nullptr;
};

} // namespace

// ═══════════════════════════════════════════════════════════════════════════
// DiaryTitleBar
// ═══════════════════════════════════════════════════════════════════════════

DiaryTitleBar::DiaryTitleBar(QWidget* parent) : ElWidget(parent) {
    setMouseTracking(true);
    setFixedHeight(barHeight());
}

void DiaryTitleBar::setWindowTitleText(const QString& text) {
    m_title = text;
    update();
}

void DiaryTitleBar::setDirty(bool dirty) {
    if (m_dirty == dirty) return;
    m_dirty = dirty;
    update();
}

QRectF DiaryTitleBar::buttonRect(int index) const {
    const double w = 26;
    const double h = 20;
    const double right = width() - 6;
    const double x = right - (3 - index) * (w + 2);
    return QRectF(x, (height() - h) / 2.0, w, h);
}

int DiaryTitleBar::buttonAt(const QPointF& pos) const {
    for (int i = 0; i < 3; ++i) {
        if (buttonRect(i).contains(pos)) return i;
    }
    return -1;
}

void DiaryTitleBar::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    QLinearGradient gradient(0, 0, 0, height());
    gradient.setColorAt(0, skin.titleTop);
    gradient.setColorAt(1, skin.titleBottom);
    painter->fillRect(rect(), gradient);

    // 应用图标：橙色圆角方块 + 白色 e。
    const QRectF iconRect(8, (height() - 16) / 2.0, 16, 16);
    ElPlus::paintBox(painter, iconRect, elColor(QColor(0xE8, 0x7A, 0x1E)), elColor(QColor(0xB8, 0x5A, 0x10)),
                     1.0, 3.0);
    ElPlus::drawText(painter, iconRect, QStringLiteral("e"), diaryFont(12, 700), elColor(QColor(0xFF, 0xFF, 0xFF)),
                     int(Qt::AlignCenter));

    const QString title = m_dirty ? m_title + QStringLiteral(" *") : m_title;
    ElPlus::drawText(painter, QRectF(30, 0, width() - 130, height()), title, diaryFont(12),
                     elColor(skin.titleText), int(Qt::AlignLeft | Qt::AlignVCenter), true);

    for (int i = 0; i < 3; ++i) {
        const QRectF r = buttonRect(i);
        if (i == m_hoverButton) {
            const QColor bg = i == 2 ? skin.titleCloseHover : skin.titleButtonHover;
            ElPlus::paintBox(painter, r, elColor(bg), elColor(QColor(0, 0, 0, 0)), 0, 3.0);
        }
        const QColor glyph = i == 2 && i == m_hoverButton ? QColor(0xFF, 0xFF, 0xFF) : skin.titleText;
        QPen pen(glyph, 1.2);
        painter->setPen(pen);
        painter->setBrush(Qt::NoBrush);
        const QPointF c = r.center();
        if (i == 0) {
            painter->drawLine(QPointF(c.x() - 4, c.y() + 3), QPointF(c.x() + 4, c.y() + 3));
        } else if (i == 1) {
            painter->drawRect(QRectF(c.x() - 4, c.y() - 4, 8, 8));
        } else {
            painter->drawLine(QPointF(c.x() - 4, c.y() - 4), QPointF(c.x() + 4, c.y() + 4));
            painter->drawLine(QPointF(c.x() + 4, c.y() - 4), QPointF(c.x() - 4, c.y() + 4));
        }
    }
}

void DiaryTitleBar::mousePressEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        m_hoverButton = buttonAt(event->position());
        if (m_hoverButton < 0 && window() != nullptr) {
            m_dragging = true;
            m_dragOffset = event->globalPosition().toPoint() - window()->frameGeometry().topLeft();
        }
        event->accept();
        return;
    }
    ElWidget::mousePressEvent(event);
}

void DiaryTitleBar::mouseMoveEvent(QMouseEvent* event) {
    if (m_dragging && (event->buttons() & Qt::LeftButton) && window() != nullptr) {
        if (!window()->isMaximized()) {
            window()->move(event->globalPosition().toPoint() - m_dragOffset);
        }
        event->accept();
        return;
    }
    const int hover = buttonAt(event->position());
    if (hover != m_hoverButton) {
        m_hoverButton = hover;
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void DiaryTitleBar::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        const int button = buttonAt(event->position());
        m_dragging = false;
        if (button == 0) emit minimizeRequested();
        else if (button == 1) emit maximizeRequested();
        else if (button == 2) emit closeRequested();
        event->accept();
        return;
    }
    ElWidget::mouseReleaseEvent(event);
}

void DiaryTitleBar::mouseDoubleClickEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && buttonAt(event->position()) < 0) {
        emit maximizeRequested();
        event->accept();
        return;
    }
    ElWidget::mouseDoubleClickEvent(event);
}

void DiaryTitleBar::leaveEvent(QEvent* event) {
    if (m_hoverButton != -1) {
        m_hoverButton = -1;
        update();
    }
    ElWidget::leaveEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryMenuBar
// ═══════════════════════════════════════════════════════════════════════════

namespace {

QList<QList<ElPlus::ElDropdownItem>> buildMenuItems() {
    auto item = [](const QString& text, const QString& command) {
        return ElPlus::ElDropdownItem(text, command);
    };
    auto divider = []() {
        ElPlus::ElDropdownItem d;
        d.divided = true;
        return d;
    };
    QList<QList<ElPlus::ElDropdownItem>> menus;
    menus.append({
        item(QStringLiteral("新建日记本"), QStringLiteral("file.newNotebook")),
        item(QStringLiteral("打开日记本..."), QStringLiteral("file.open")),
        item(QStringLiteral("保存"), QStringLiteral("file.save")),
        item(QStringLiteral("另存为..."), QStringLiteral("file.saveAs")),
        divider(),
        item(QStringLiteral("导入文本文件..."), QStringLiteral("file.import")),
        item(QStringLiteral("从 DayOne 导入..."), QStringLiteral("file.importDayOne")),
        divider(),
        item(QStringLiteral("导出为 HTML..."), QStringLiteral("file.exportHtml")),
        item(QStringLiteral("导出为纯文本..."), QStringLiteral("file.exportTxt")),
        item(QStringLiteral("导出为 Markdown..."), QStringLiteral("file.exportMd")),
        item(QStringLiteral("导出为 PDF..."), QStringLiteral("file.exportPdf")),
        item(QStringLiteral("导出为图片..."), QStringLiteral("file.exportPng")),
        divider(),
        item(QStringLiteral("打印..."), QStringLiteral("file.print")),
        item(QStringLiteral("打印预览..."), QStringLiteral("file.printPreview")),
        divider(),
        item(QStringLiteral("备份与恢复..."), QStringLiteral("file.backup")),
        item(QStringLiteral("拆分与合并..."), QStringLiteral("file.splitMerge")),
        divider(),
        item(QStringLiteral("退出"), QStringLiteral("file.exit")),
    });
    menus.append({
        item(QStringLiteral("撤销"), QStringLiteral("edit.undo")),
        item(QStringLiteral("重做"), QStringLiteral("edit.redo")),
        divider(),
        item(QStringLiteral("剪切"), QStringLiteral("edit.cut")),
        item(QStringLiteral("复制"), QStringLiteral("edit.copy")),
        item(QStringLiteral("粘贴"), QStringLiteral("edit.paste")),
        item(QStringLiteral("粘贴为纯文本"), QStringLiteral("edit.pastePlain")),
        item(QStringLiteral("删除"), QStringLiteral("edit.delete")),
        item(QStringLiteral("全选"), QStringLiteral("edit.selectAll")),
        divider(),
        item(QStringLiteral("查找与替换..."), QStringLiteral("edit.find")),
        item(QStringLiteral("全局搜索..."), QStringLiteral("edit.search")),
    });
    menus.append({
        item(QStringLiteral("显示导航栏"), QStringLiteral("view.rail")),
        item(QStringLiteral("显示日历"), QStringLiteral("view.calendar")),
        item(QStringLiteral("显示标签"), QStringLiteral("view.tags")),
        item(QStringLiteral("显示目录树"), QStringLiteral("view.tree")),
        divider(),
        item(QStringLiteral("编辑器工具栏"), QStringLiteral("view.toolbar")),
        item(QStringLiteral("大纲"), QStringLiteral("view.outline")),
        item(QStringLiteral("Word 分页视图"), QStringLiteral("view.pageView")),
        item(QStringLiteral("自定义工具栏..."), QStringLiteral("view.customizeToolbar")),
        item(QStringLiteral("Markdown 实时预览"), QStringLiteral("view.markdownPreview")),
        item(QStringLiteral("护眼纸张"), QStringLiteral("view.warmPaper")),
        item(QStringLiteral("切换 Markdown 模式"), QStringLiteral("view.markdown")),
        divider(),
        item(QStringLiteral("全屏"), QStringLiteral("view.fullscreen")),
        item(QStringLiteral("窗口置顶"), QStringLiteral("view.top")),
        divider(),
        item(QStringLiteral("夜间模式"), QStringLiteral("view.dark")),
    });
    menus.append({
        item(QStringLiteral("新建日记"), QStringLiteral("diary.new")),
        item(QStringLiteral("写今天的日记"), QStringLiteral("diary.today")),
        divider(),
        item(QStringLiteral("克隆文章"), QStringLiteral("diary.clone")),
        item(QStringLiteral("移动到文档 / 移回日记"), QStringLiteral("diary.toggleDocument")),
        item(QStringLiteral("删除日记"), QStringLiteral("diary.delete")),
        divider(),
        item(QStringLiteral("日记时光轴"), QStringLiteral("diary.timeline")),
        item(QStringLiteral("往年今日"), QStringLiteral("diary.pastToday")),
    });
    menus.append({
        item(QStringLiteral("日期时间"), QStringLiteral("insert.datetime")),
        item(QStringLiteral("日期"), QStringLiteral("insert.date")),
        item(QStringLiteral("时间"), QStringLiteral("insert.time")),
        item(QStringLiteral("农历日期"), QStringLiteral("insert.lunarDate")),
        item(QStringLiteral("代码块"), QStringLiteral("insert.codeBlock")),
        item(QStringLiteral("符号 / 表情..."), QStringLiteral("insert.symbol")),
        item(QStringLiteral("图片..."), QStringLiteral("insert.image")),
        item(QStringLiteral("超链接..."), QStringLiteral("insert.link")),
        item(QStringLiteral("待办列表"), QStringLiteral("insert.todo")),
        item(QStringLiteral("分割线"), QStringLiteral("insert.divider")),
        item(QStringLiteral("表格"), QStringLiteral("insert.table")),
    });
    menus.append({
        item(QStringLiteral("插入附件..."), QStringLiteral("attach.add")),
        item(QStringLiteral("添加链接附件..."), QStringLiteral("attach.addLink")),
        item(QStringLiteral("添加批注..."), QStringLiteral("attach.addComment")),
        item(QStringLiteral("附件管理..."), QStringLiteral("attach.manage")),
    });
    menus.append({
        item(QStringLiteral("加粗"), QStringLiteral("format.bold")),
        item(QStringLiteral("斜体"), QStringLiteral("format.italic")),
        item(QStringLiteral("下划线"), QStringLiteral("format.underline")),
        item(QStringLiteral("删除线"), QStringLiteral("format.strike")),
        item(QStringLiteral("上标"), QStringLiteral("format.superscript")),
        item(QStringLiteral("下标"), QStringLiteral("format.subscript")),
        divider(),
        item(QStringLiteral("标题 1"), QStringLiteral("format.h1")),
        item(QStringLiteral("标题 2"), QStringLiteral("format.h2")),
        item(QStringLiteral("标题 3"), QStringLiteral("format.h3")),
        item(QStringLiteral("标题 4"), QStringLiteral("format.h4")),
        item(QStringLiteral("正文"), QStringLiteral("format.body")),
        item(QStringLiteral("引用"), QStringLiteral("format.quote")),
        item(QStringLiteral("代码块"), QStringLiteral("format.code")),
        divider(),
        item(QStringLiteral("字体..."), QStringLiteral("format.font")),
        item(QStringLiteral("文字颜色..."), QStringLiteral("format.color")),
        item(QStringLiteral("文字背景色..."), QStringLiteral("format.highlight")),
        divider(),
        item(QStringLiteral("左对齐"), QStringLiteral("format.alignLeft")),
        item(QStringLiteral("居中对齐"), QStringLiteral("format.alignCenter")),
        item(QStringLiteral("右对齐"), QStringLiteral("format.alignRight")),
        divider(),
        item(QStringLiteral("无序列表"), QStringLiteral("format.ul")),
        item(QStringLiteral("有序列表"), QStringLiteral("format.ol")),
        item(QStringLiteral("首行缩进"), QStringLiteral("format.firstLineIndent")),
        item(QStringLiteral("增加缩进"), QStringLiteral("format.indent")),
        item(QStringLiteral("减少缩进"), QStringLiteral("format.outdent")),
        divider(),
        item(QStringLiteral("单倍行距"), QStringLiteral("format.lineHeight100")),
        item(QStringLiteral("1.5 倍行距"), QStringLiteral("format.lineHeight150")),
        item(QStringLiteral("2 倍行距"), QStringLiteral("format.lineHeight200")),
        divider(),
        item(QStringLiteral("格式刷"), QStringLiteral("format.painter")),
        item(QStringLiteral("连续使用格式刷"), QStringLiteral("format.painterContinuous")),
        item(QStringLiteral("转为繁体"), QStringLiteral("format.toTraditional")),
        item(QStringLiteral("转为简体"), QStringLiteral("format.toSimplified")),
        divider(),
        item(QStringLiteral("清除格式"), QStringLiteral("format.clear")),
    });
    menus.append({
        item(QStringLiteral("插入表格"), QStringLiteral("table.insert")),
        item(QStringLiteral("在上方插入行"), QStringLiteral("table.rowBefore")),
        item(QStringLiteral("在下方插入行"), QStringLiteral("table.rowAfter")),
        item(QStringLiteral("删除行"), QStringLiteral("table.rowDelete")),
        divider(),
        item(QStringLiteral("在左侧插入列"), QStringLiteral("table.colBefore")),
        item(QStringLiteral("在右侧插入列"), QStringLiteral("table.colAfter")),
        item(QStringLiteral("删除列"), QStringLiteral("table.colDelete")),
    });
    menus.append({
        item(QStringLiteral("收藏 / 取消收藏"), QStringLiteral("fav.toggle")),
        item(QStringLiteral("查看收藏"), QStringLiteral("fav.list")),
    });
    menus.append({
        item(QStringLiteral("字数统计"), QStringLiteral("tools.wordCount")),
        item(QStringLiteral("待办汇总"), QStringLiteral("tools.todoSummary")),
        item(QStringLiteral("AI 写作助手"), QStringLiteral("tools.ai")),
        item(QStringLiteral("数学表达式计算..."), QStringLiteral("tools.calculator")),
        item(QStringLiteral("模板管理"), QStringLiteral("tools.templates")),
        item(QStringLiteral("纸张管理"), QStringLiteral("tools.papers")),
        item(QStringLiteral("样式管理"), QStringLiteral("tools.styles")),
        item(QStringLiteral("人生月历"), QStringLiteral("tools.lifeCalendar")),
        item(QStringLiteral("自定义工具栏"), QStringLiteral("view.customizeToolbar")),
        item(QStringLiteral("皮肤与主题"), QStringLiteral("tools.skins")),
        item(QStringLiteral("设置"), QStringLiteral("tools.settings")),
    });
    menus.append({
        item(QStringLiteral("使用帮助"), QStringLiteral("help.help")),
        item(QStringLiteral("关于 eDiary"), QStringLiteral("help.about")),
    });
    return menus;
}

QStringList menuTitlesList() {
    return {QStringLiteral("文件(F)"), QStringLiteral("编辑(E)"), QStringLiteral("视图(V)"),
            QStringLiteral("日记(D)"), QStringLiteral("插入(I)"), QStringLiteral("附件(A)"),
            QStringLiteral("格式(O)"), QStringLiteral("表格(B)"), QStringLiteral("收藏(C)"),
            QStringLiteral("工具(T)"), QStringLiteral("帮助(H)")};
}

} // namespace

DiaryMenuBar::DiaryMenuBar(QWidget* parent) : ElWidget(parent) {
    setMouseTracking(true);
    setFixedHeight(barHeight());
    rebuildMenus();
}

DiaryMenuBar::~DiaryMenuBar() = default;

QStringList DiaryMenuBar::menuTitles() const {
    return menuTitlesList();
}

void DiaryMenuBar::rebuildMenus() {
    const QStringList titles = menuTitlesList();
    const QList<QList<ElDropdownItem>> items = buildMenuItems();
    for (int i = 0; i < titles.size(); ++i) {
        MenuEntry entry;
        entry.title = titles.at(i);
        entry.dropdown = new ElDropdown(QStringList(), this);
        if (i < items.size()) entry.dropdown->setItemList(items.at(i));
        connect(entry.dropdown, &ElDropdown::command, this, [this](const QString& command) {
            emit commandTriggered(command);
        });
        m_menus.append(entry);
    }
}

int DiaryMenuBar::menuAt(const QPointF& pos) const {
    for (int i = 0; i < m_menus.size(); ++i) {
        if (m_menus.at(i).rect.contains(pos)) return i;
    }
    return -1;
}

QRectF DiaryMenuBar::memberRect() const {
    const QFont font = diaryFont(11);
    const double w = QFontMetricsF(font).horizontalAdvance(QStringLiteral("会员服务")) + 18;
    return QRectF(width() - w - 6, 0, w, height());
}

void DiaryMenuBar::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    painter->fillRect(rect(), skin.menuBg);
    const QFont font = diaryFont(11);
    double x = 6;
    for (int i = 0; i < m_menus.size(); ++i) {
        MenuEntry& entry = m_menus[i];
        const double w = QFontMetricsF(font).horizontalAdvance(entry.title) + 12;
        entry.rect = QRectF(x, 0, w, height());
        if (i == m_hoverMenu) {
            painter->fillRect(entry.rect, skin.menuHoverBg);
        }
        ElPlus::drawText(painter, entry.rect, entry.title, font,
                         elColor(i == m_hoverMenu ? skin.menuTextHover : skin.menuText),
                         int(Qt::AlignCenter));
        x += w;
    }
    const QRectF member = memberRect();
    if (m_hoverMember) {
        ElPlus::paintBox(painter, member.adjusted(2, 2, -2, -2), elColor(skin.menuHoverBg),
                         elColor(QColor(0, 0, 0, 0)), 0, 3.0);
    }
    ElPlus::drawText(painter, member, QStringLiteral("会员服务"), font, elColor(skin.accent),
                     int(Qt::AlignCenter));
}

void DiaryMenuBar::mousePressEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        if (memberRect().contains(event->position())) {
            emit commandTriggered(QStringLiteral("member"));
            event->accept();
            return;
        }
        const int index = menuAt(event->position());
        if (index >= 0 && index < m_menus.size()) {
            m_hoverMenu = index;
            update();
            ElOverlayManager::instance().closeAll();
            const QRectF r = m_menus.at(index).rect;
            const QPoint global = mapToGlobal(QPoint(qRound(r.left()), qRound(r.bottom())));
            m_menus.at(index).dropdown->showAt(QRect(global, QSize(1, 1)));
            event->accept();
            return;
        }
    }
    ElWidget::mousePressEvent(event);
}

void DiaryMenuBar::mouseMoveEvent(QMouseEvent* event) {
    const int menu = menuAt(event->position());
    const bool member = memberRect().contains(event->position());
    if (menu != m_hoverMenu || member != m_hoverMember) {
        m_hoverMenu = menu;
        m_hoverMember = member;
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void DiaryMenuBar::mouseReleaseEvent(QMouseEvent* event) {
    ElWidget::mouseReleaseEvent(event);
}

void DiaryMenuBar::leaveEvent(QEvent* event) {
    if (m_hoverMenu != -1 || m_hoverMember) {
        m_hoverMenu = -1;
        m_hoverMember = false;
        update();
    }
    ElWidget::leaveEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryNavRail
// ═══════════════════════════════════════════════════════════════════════════

DiaryNavRail::DiaryNavRail(QWidget* parent) : ElWidget(parent) {
    setMouseTracking(true);
}

QList<DiaryNavRail::NavItem> DiaryNavRail::items() const {
    return {
        {QStringLiteral("account"), QStringLiteral("账号"), QStringLiteral("user"), false},
        {QStringLiteral("home"), QStringLiteral("首页"), QStringLiteral("home-filled"), false},
        {QStringLiteral("diary"), QStringLiteral("日记"), QStringLiteral("notebook"), false},
        {QStringLiteral("docs"), QStringLiteral("文档"), QStringLiteral("document"), false},
        {QStringLiteral("calendar"), QStringLiteral("日历"), QStringLiteral("calendar"), false},
        {QStringLiteral("sync"), QStringLiteral("同步"), QStringLiteral("refresh"), true},
        {QStringLiteral("settings"), QStringLiteral("设置"), QStringLiteral("setting"), true},
        {QStringLiteral("more"), QStringLiteral("更多"), QStringLiteral("menu"), true},
    };
}

QRectF DiaryNavRail::itemRect(const QString& id) const {
    const QList<NavItem> list = items();
    int topIndex = 0;
    int bottomIndex = 0;
    for (const NavItem& item : list) {
        if (item.bottom) {
            const double y = height() - 194 + bottomIndex * 52;
            if (item.id == id) return QRectF(0, y, width(), 46);
            ++bottomIndex;
        } else {
            const double y = 2 + topIndex * 48;
            if (item.id == id) return QRectF(0, y, width(), 46);
            ++topIndex;
        }
    }
    return QRectF();
}

QString DiaryNavRail::itemAt(const QPointF& pos) const {
    for (const NavItem& item : items()) {
        if (itemRect(item.id).contains(pos)) return item.id;
    }
    return QString();
}

void DiaryNavRail::setSelectedPage(const QString& id) {
    if (m_selected == id) return;
    m_selected = id;
    update();
}

void DiaryNavRail::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    painter->fillRect(rect(), skin.railBg);
    const QFont labelFont = diaryFont(10);
    for (const NavItem& item : items()) {
        const QRectF r = itemRect(item.id);
        const bool selected = item.id == m_selected;
        if (selected) {
            ElPlus::paintBox(painter, r.adjusted(5, 2, -5, -2), elColor(skin.railSelectedBg),
                             elColor(QColor(255, 255, 255, 40)), 1.0, 6.0);
        } else if (item.id == m_hover) {
            ElPlus::paintBox(painter, r.adjusted(5, 2, -5, -2), elColor(QColor(255, 255, 255, 22)),
                             elColor(QColor(0, 0, 0, 0)), 0, 6.0);
        }
        const QColor fg = selected ? skin.railSelectedText : skin.railText;
        paintIcon(painter, QRectF(r.center().x() - 9, r.top() + 8, 18, 18), item.icon, fg);
        ElPlus::drawText(painter, QRectF(r.left(), r.top() + 28, r.width(), 16), item.label,
                         labelFont, elColor(fg), int(Qt::AlignCenter));
    }
}

void DiaryNavRail::mouseMoveEvent(QMouseEvent* event) {
    const QString hover = itemAt(event->position());
    if (hover != m_hover) {
        m_hover = hover;
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void DiaryNavRail::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        const QString id = itemAt(event->position());
        if (!id.isEmpty()) {
            if (id == QLatin1String("more")) {
                emit moreRequested(mapToGlobal(event->position().toPoint()));
            } else {
                setSelectedPage(id);
                emit pageSelected(id);
            }
            event->accept();
            return;
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

void DiaryNavRail::leaveEvent(QEvent* event) {
    if (!m_hover.isEmpty()) {
        m_hover.clear();
        update();
    }
    ElWidget::leaveEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryCalendarWidget
// ═══════════════════════════════════════════════════════════════════════════

DiaryCalendarWidget::DiaryCalendarWidget(QWidget* parent) : ElWidget(parent) {
    setMouseTracking(true);
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Fixed);
}

void DiaryCalendarWidget::setNotebook(const DiaryNotebook* notebook) {
    m_notebook = notebook;
    update();
}

void DiaryCalendarWidget::setMonth(int year, int month) {
    const int clampedMonth = qBound(1, month, 12);
    if (m_year == year && m_month == clampedMonth) return;
    m_year = year;
    m_month = clampedMonth;
    update();
}

void DiaryCalendarWidget::setSelectedDate(const QDate& date) {
    if (!date.isValid()) return;
    m_selectedDate = date;
    update();
}

DiaryCalendarWidget::Geometry DiaryCalendarWidget::geometry() const {
    Geometry g;
    g.header = QRectF(0, 0, width(), 20);
    g.prev = QRectF(4, 2, 16, 16);
    g.next = QRectF(width() - 20, 2, 16, 16);
    g.week = QRectF(0, 20, width(), 18);
    g.grid = QRectF(0, 38, width(), qMax(0.0, double(height()) - 38));
    g.cellWidth = width() / 7.0;
    g.cellHeight = g.grid.height() / 6.0;
    return g;
}

QDate DiaryCalendarWidget::firstCellDate() const {
    const QDate first(m_year, m_month, 1);
    const int offset = first.dayOfWeek() % 7; // 周日为 0
    return first.addDays(-offset);
}

QDate DiaryCalendarWidget::dateAt(const QPointF& pos) const {
    const Geometry g = geometry();
    if (!g.grid.contains(pos)) return QDate();
    const int col = qBound(0, int((pos.x() - g.grid.left()) / g.cellWidth), 6);
    const int row = qBound(0, int((pos.y() - g.grid.top()) / g.cellHeight), 5);
    return firstCellDate().addDays(row * 7 + col);
}

void DiaryCalendarWidget::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    const Geometry g = geometry();
    painter->fillRect(rect(), skin.calendarDayBg);

    painter->fillRect(g.header, skin.calendarHeaderBg);
    ElPlus::drawText(painter, g.header, QStringLiteral("%1年 %2月").arg(m_year).arg(m_month),
                     diaryFont(12, 600), elColor(skin.calendarHeaderText), int(Qt::AlignCenter));
    painter->setPen(Qt::NoPen);
    painter->setBrush(skin.calendarHeaderText);
    QPolygonF leftArrow;
    leftArrow << QPointF(g.prev.center().x() + 3, g.prev.center().y() - 4)
              << QPointF(g.prev.center().x() + 3, g.prev.center().y() + 4)
              << QPointF(g.prev.center().x() - 3, g.prev.center().y());
    painter->drawPolygon(leftArrow);
    QPolygonF rightArrow;
    rightArrow << QPointF(g.next.center().x() - 3, g.next.center().y() - 4)
               << QPointF(g.next.center().x() - 3, g.next.center().y() + 4)
               << QPointF(g.next.center().x() + 3, g.next.center().y());
    painter->drawPolygon(rightArrow);

    painter->fillRect(g.week, skin.calendarWeekBg);
    const QStringList weekdays = {QStringLiteral("日"), QStringLiteral("一"), QStringLiteral("二"),
                                  QStringLiteral("三"), QStringLiteral("四"), QStringLiteral("五"),
                                  QStringLiteral("六")};
    for (int col = 0; col < 7; ++col) {
        const QRectF cell(g.grid.left() + col * g.cellWidth, g.week.top(), g.cellWidth, g.week.height());
        ElPlus::drawText(painter, cell, weekdays.at(col), diaryFont(11), elColor(skin.calendarWeekText),
                         int(Qt::AlignCenter));
    }

    const QDate start = firstCellDate();
    for (int row = 0; row < 6; ++row) {
        for (int col = 0; col < 7; ++col) {
            const QDate date = start.addDays(row * 7 + col);
            const bool inMonth = date.month() == m_month && date.year() == m_year;
            const QRectF cell(g.grid.left() + col * g.cellWidth, g.grid.top() + row * g.cellHeight,
                              g.cellWidth, g.cellHeight);
            painter->fillRect(cell, inMonth ? skin.calendarDayBg : skin.calendarOtherBg);
            const bool selected = date == m_selectedDate;
            const bool hovered = date == m_hoverDate;
            if (hovered) {
                ElPlus::paintBox(painter, cell.adjusted(1, 0, -1, 0), elColor(skin.tagSelectedBg),
                                 elColor(QColor(0, 0, 0, 0)), 0, 0.0);
            }
            const bool marked = m_notebook != nullptr && m_notebook->countForDate(date) > 0;
            QFont font = diaryFont(11, (marked || selected) ? 700 : 400);
            QColor color = inMonth ? skin.calendarDayText : skin.calendarOtherText;
            if (marked) color = skin.calendarMarkedText;
            if (selected) color = skin.calendarMarkedText;
            ElPlus::drawText(painter, QRectF(cell.left(), cell.top() + 1, cell.width(), 11),
                             QString::number(date.day()), font, elColor(color),
                             int(Qt::AlignCenter));
            const QString lunarDay = DiaryLunar::shortDayText(date);
            if (!lunarDay.isEmpty() && cell.height() >= 14) {
                ElPlus::drawText(painter, QRectF(cell.left(), cell.top() + 10, cell.width(), 8), lunarDay,
                                 diaryFont(7), elColor(skin.calendarOtherText), int(Qt::AlignCenter), true);
            }
            if (m_notebook != nullptr && !m_notebook->memosForDate(date).isEmpty()) {
                painter->setPen(Qt::NoPen);
                painter->setBrush(skin.accent);
                painter->drawEllipse(QRectF(cell.right() - 6, cell.top() + 2, 3.5, 3.5));
            }
        }
    }
}

void DiaryCalendarWidget::mouseMoveEvent(QMouseEvent* event) {
    const QDate date = dateAt(event->position());
    if (date != m_hoverDate) {
        m_hoverDate = date;
        setToolTip(date.isValid() ? QStringLiteral("%1 · %2").arg(date.toString(QStringLiteral("yyyy-MM-dd")),
                                                          DiaryLunar::fullText(date)) : QString());
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void DiaryCalendarWidget::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        const Geometry g = geometry();
        if (g.prev.contains(event->position()) || g.next.contains(event->position())) {
            int year = m_year;
            int month = m_month + (g.prev.contains(event->position()) ? -1 : 1);
            if (month < 1) { month = 12; --year; }
            if (month > 12) { month = 1; ++year; }
            m_year = year;
            m_month = month;
            update();
            emit monthChanged(year, month);
            event->accept();
            return;
        }
        const QDate date = dateAt(event->position());
        if (date.isValid()) {
            m_selectedDate = date;
            if (date.month() != m_month || date.year() != m_year) {
                m_year = date.year();
                m_month = date.month();
                emit monthChanged(m_year, m_month);
            }
            update();
            emit dateSelected(date);
            event->accept();
            return;
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

void DiaryCalendarWidget::leaveEvent(QEvent* event) {
    if (m_hoverDate.isValid()) {
        m_hoverDate = QDate();
        update();
    }
    ElWidget::leaveEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryTagListWidget
// ═══════════════════════════════════════════════════════════════════════════

DiaryTagListWidget::DiaryTagListWidget(QWidget* parent) : ElWidget(parent) {
    setMouseTracking(true);
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Fixed);
}

void DiaryTagListWidget::setNotebook(const DiaryNotebook* notebook) {
    m_notebook = notebook;
    update();
}

void DiaryTagListWidget::setSelectedTag(const QString& tag) {
    m_selectedTag = tag;
    update();
}

QList<DiaryTagListWidget::Row> DiaryTagListWidget::rows() const {
    QList<Row> result;
    const int total = m_notebook != nullptr ? m_notebook->totalCount() : 0;
    result.append({QString(), QStringLiteral("(全部日记)"), total, QRectF(0, 18, width(), 18)});
    if (m_notebook != nullptr) {
        double y = 36;
        for (const QString& tag : m_notebook->tagDefinitions) {
            result.append({tag, tag, m_notebook->tagCount(tag), QRectF(0, y, width(), 18)});
            y += 18;
        }
    }
    return result;
}

int DiaryTagListWidget::rowAt(const QPointF& pos) const {
    const QList<Row> list = rows();
    for (int i = 0; i < list.size(); ++i) {
        if (list.at(i).rect.contains(pos)) return i;
    }
    return -1;
}

void DiaryTagListWidget::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    painter->fillRect(rect(), skin.tagsBg);
    const QRectF header(0, 0, width(), 18);
    painter->fillRect(header, skin.tagsHeaderBg);
    ElPlus::drawText(painter, QRectF(6, 0, 80, 18), QStringLiteral("标签:"), diaryFont(11, 600),
                     elColor(skin.calendarHeaderText), int(Qt::AlignLeft | Qt::AlignVCenter));
    // 右侧折叠箭头与菜单图标
    painter->setPen(QPen(skin.calendarHeaderText, 1.0));
    const double cx = width() - 42;
    painter->drawLine(QPointF(cx - 3, 7), QPointF(cx, 11));
    painter->drawLine(QPointF(cx, 11), QPointF(cx + 3, 7));
    for (int i = 0; i < 3; ++i) {
        painter->drawLine(QPointF(width() - 22, 6 + i * 3), QPointF(width() - 12, 6 + i * 3));
    }

    const QFont font = diaryFont(12);
    const QList<Row> list = rows();
    painter->save();
    painter->setClipRect(rect());
    for (int i = 0; i < list.size(); ++i) {
        const Row& row = list.at(i);
        if (row.rect.top() >= height()) break;
        const bool selected = row.tag == m_selectedTag;
        if (selected) {
            painter->fillRect(row.rect, skin.tagSelectedBg);
        } else if (i == m_hoverRow) {
            painter->fillRect(row.rect, skin.tagSelectedBg);
        }
        paintIcon(painter, QRectF(8, row.rect.top() + 3, 12, 12), QStringLiteral("collection-tag"),
                  skin.tagText);
        ElPlus::drawText(painter, QRectF(24, row.rect.top(), width() - 60, 18), row.label, font,
                         elColor(skin.tagText), int(Qt::AlignLeft | Qt::AlignVCenter), true);
        ElPlus::drawText(painter, QRectF(width() - 40, row.rect.top(), 34, 18),
                         QStringLiteral("(%1)").arg(row.count), font, elColor(skin.tagText),
                         int(Qt::AlignRight | Qt::AlignVCenter));
    }
    painter->restore();
}

void DiaryTagListWidget::mouseMoveEvent(QMouseEvent* event) {
    const int hover = rowAt(event->position());
    if (hover != m_hoverRow) {
        m_hoverRow = hover;
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void DiaryTagListWidget::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        const int index = rowAt(event->position());
        const QList<Row> list = rows();
        if (index >= 0 && index < list.size()) {
            m_selectedTag = list.at(index).tag;
            update();
            emit tagSelected(m_selectedTag);
            event->accept();
            return;
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

void DiaryTagListWidget::leaveEvent(QEvent* event) {
    if (m_hoverRow != -1) {
        m_hoverRow = -1;
        update();
    }
    ElWidget::leaveEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryTreeWidget
// ═══════════════════════════════════════════════════════════════════════════

DiaryTreeWidget::DiaryTreeWidget(QWidget* parent) : ElWidget(parent) {
    setMouseTracking(true);
    setFocusPolicy(Qt::ClickFocus);
    m_expanded.insert(QStringLiteral("y:2023"));
    m_expanded.insert(QStringLiteral("m:2023-1"));
}

void DiaryTreeWidget::setNotebook(const DiaryNotebook* notebook) {
    m_notebook = notebook;
    update();
}

void DiaryTreeWidget::setMode(Mode mode, const QString& value) {
    m_mode = mode;
    m_filterValue = value;
    m_scroll = 0;
    update();
}

void DiaryTreeWidget::setCurrentEntry(const QString& entryId) {
    m_currentEntry = entryId;
    update();
}

void DiaryTreeWidget::ensureEntryVisible(const QString& entryId) {
    if (m_notebook == nullptr) return;
    const DiaryEntry* entry = m_notebook->findEntry(entryId);
    if (entry == nullptr) return;
    if (!entry->deleted && !entry->document) {
        const QString yearKey = QStringLiteral("y:%1").arg(entry->date().year());
        const QString monthKey = QStringLiteral("m:%1-%2").arg(entry->date().year()).arg(entry->date().month());
        m_expanded.insert(yearKey);
        m_expanded.insert(monthKey);
    }
    m_currentEntry = entryId;
    const QList<Row> list = rows();
    for (int i = 0; i < list.size(); ++i) {
        if (list.at(i).type == Row::Type::Entry && list.at(i).entryId == entryId) {
            const double top = i * rowHeight();
            if (height() > rowHeight() * 6) {
                if (top < m_scroll) m_scroll = top;
                if (top + rowHeight() > m_scroll + height()) m_scroll = top + rowHeight() - height();
            } else {
                m_scroll = 0;
            }
            break;
        }
    }
    m_scroll = qBound(0.0, m_scroll, qMax(0.0, totalHeight() - height()));
    update();
}

void DiaryTreeWidget::refresh() {
    update();
}

void DiaryTreeWidget::expandAll() {
    if (m_notebook != nullptr) {
        for (int year : m_notebook->years()) {
            m_expanded.insert(QStringLiteral("y:%1").arg(year));
            for (int month : m_notebook->months(year)) {
                m_expanded.insert(QStringLiteral("m:%1-%2").arg(year).arg(month));
            }
        }
    }
    update();
}

void DiaryTreeWidget::collapseAll() {
    m_expanded.clear();
    m_scroll = 0;
    update();
}

QList<DiaryTreeWidget::Row> DiaryTreeWidget::buildRows() const {
    QList<Row> result;
    const int total = m_notebook != nullptr ? m_notebook->totalCount() : 0;
    Row root;
    root.type = Row::Type::Root;
    root.key = QStringLiteral("root");
    root.text = QStringLiteral("我的日记 (%1)").arg(total);
    root.count = total;
    result.append(root);
    if (m_notebook == nullptr) return result;

    auto appendEntry = [&](const DiaryEntry* entry, int depth, bool flat) {
        Row row;
        row.type = Row::Type::Entry;
        row.key = QStringLiteral("e:%1").arg(entry->id);
        row.entryId = entry->id;
        row.date = entry->date();
        row.depth = depth;
        row.document = entry->document;
        row.starred = entry->starred;
        row.text = flat
            ? QStringLiteral("%1 - %2").arg(entry->date().toString(QStringLiteral("yyyy-MM-dd")), entry->title)
            : QStringLiteral("%1日 - %2").arg(entry->date().day(), 2, 10, QLatin1Char('0')).arg(entry->title);
        result.append(row);
    };

    if (m_mode == Mode::All) {
        for (int year : m_notebook->years()) {
            Row yearRow;
            yearRow.type = Row::Type::Year;
            yearRow.key = QStringLiteral("y:%1").arg(year);
            yearRow.text = QStringLiteral("%1年 (%2)").arg(year).arg(m_notebook->countForYear(year));
            yearRow.count = m_notebook->countForYear(year);
            yearRow.expandable = true;
            yearRow.expanded = m_expanded.contains(yearRow.key);
            result.append(yearRow);
            if (!yearRow.expanded) continue;
            for (int month : m_notebook->months(year)) {
                Row monthRow;
                monthRow.type = Row::Type::Month;
                monthRow.key = QStringLiteral("m:%1-%2").arg(year).arg(month);
                monthRow.text = QStringLiteral("%1月").arg(month);
                monthRow.depth = 1;
                monthRow.count = m_notebook->countForMonth(year, month);
                monthRow.expandable = true;
                monthRow.expanded = m_expanded.contains(monthRow.key);
                result.append(monthRow);
                if (!monthRow.expanded) continue;
                for (const DiaryEntry* entry : m_notebook->entriesForMonth(year, month)) {
                    appendEntry(entry, 2, false);
                }
            }
        }
    } else if (m_mode == Mode::Tag) {
        Row section;
        section.type = Row::Type::Section;
        section.key = QStringLiteral("section");
        section.text = QStringLiteral("标签：%1 (%2)").arg(m_filterValue).arg(m_notebook->entriesForTag(m_filterValue).size());
        result.append(section);
        for (const DiaryEntry* entry : m_notebook->entriesForTag(m_filterValue)) {
            appendEntry(entry, 1, true);
        }
    } else if (m_mode == Mode::Search) {
        Row section;
        section.type = Row::Type::Section;
        section.key = QStringLiteral("section");
        section.text = QStringLiteral("搜索：%1 (%2)").arg(m_filterValue).arg(m_notebook->search(m_filterValue).size());
        result.append(section);
        for (const DiaryEntry* entry : m_notebook->search(m_filterValue)) {
            appendEntry(entry, 1, true);
        }
    } else if (m_mode == Mode::Recycle) {
        Row section;
        section.type = Row::Type::Section;
        section.key = QStringLiteral("section");
        section.text = QStringLiteral("回收站 (%1)").arg(m_notebook->deletedCount());
        result.append(section);
        for (const DiaryEntry* entry : m_notebook->deletedEntries()) {
            appendEntry(entry, 1, true);
        }
    }

    Row recycle;
    recycle.type = Row::Type::Recycle;
    recycle.key = QStringLiteral("recycle");
    recycle.text = QStringLiteral("回收站 (%1)").arg(m_notebook->deletedCount());
    recycle.count = m_notebook->deletedCount();
    result.append(recycle);
    return result;
}

QList<DiaryTreeWidget::Row> DiaryTreeWidget::rows() const {
    return buildRows();
}

int DiaryTreeWidget::rowCount() const {
    return rows().size();
}

double DiaryTreeWidget::totalHeight() const {
    return rows().size() * rowHeight();
}

QRectF DiaryTreeWidget::rowRect(int index) const {
    return QRectF(0, index * rowHeight() - m_scroll, width(), rowHeight());
}

int DiaryTreeWidget::rowAt(const QPointF& pos) const {
    const double y = pos.y() + m_scroll;
    if (y < 0) return -1;
    const int index = int(y / rowHeight());
    if (index < 0 || index >= rowCount()) return -1;
    return index;
}

QRectF DiaryTreeWidget::expandRect(const Row& row, const QRectF& rect) const {
    const double x = rect.left() + 8 + row.depth * 11;
    return QRectF(x, rect.top() + 4.5, 9, 9);
}

void DiaryTreeWidget::toggleRow(const Row& row) {
    if (!row.expandable) return;
    if (m_expanded.contains(row.key)) m_expanded.remove(row.key);
    else m_expanded.insert(row.key);
    m_scroll = qBound(0.0, m_scroll, qMax(0.0, totalHeight() - height()));
    update();
}

QString DiaryTreeWidget::entryAt(const QPointF& pos) const {
    const int index = rowAt(pos);
    const QList<Row> list = rows();
    if (index >= 0 && index < list.size() && list.at(index).type == Row::Type::Entry) {
        return list.at(index).entryId;
    }
    return QString();
}

void DiaryTreeWidget::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    painter->fillRect(rect(), skin.treeBg);
    const QList<Row> list = rows();
    const QFont font = diaryFont(12);
    const QFont boldFont = diaryFont(12, 600);
    const int first = qMax(0, int(m_scroll / rowHeight()));
    const int last = qMin(list.size() - 1, int((m_scroll + height()) / rowHeight()));
    painter->save();
    painter->setClipRect(rect());
    for (int i = first; i <= last; ++i) {
        const Row& row = list.at(i);
        const QRectF rect = rowRect(i);
        const bool selected = row.type == Row::Type::Entry && row.entryId == m_currentEntry;
        if (selected) {
            painter->fillRect(rect.adjusted(6, 0, -2, 0), skin.treeSelectedBg);
        } else if (i == m_hoverRow) {
            painter->fillRect(rect.adjusted(6, 0, -2, 0), skin.treeHoverBg);
        }
        const QColor textColor = selected ? skin.treeSelectedText : skin.treeText;
        switch (row.type) {
        case Row::Type::Root: {
            paintIcon(painter, QRectF(6, rect.top() + 3, 13, 13), QStringLiteral("folder"), skin.treeText);
            ElPlus::drawText(painter, QRectF(23, rect.top(), width() - 28, rect.height()), row.text,
                             boldFont, elColor(textColor), int(Qt::AlignLeft | Qt::AlignVCenter), true);
            break;
        }
        case Row::Type::Year:
        case Row::Type::Month: {
            const QRectF box = expandRect(row, rect);
            painter->setPen(QPen(skin.treeLine, 1.0));
            painter->setBrush(skin.treeBg);
            painter->drawRect(box);
            painter->drawLine(QPointF(box.left() + 2, box.center().y()), QPointF(box.right() - 2, box.center().y()));
            if (!row.expanded) {
                painter->drawLine(QPointF(box.center().x(), box.top() + 2),
                                  QPointF(box.center().x(), box.bottom() - 2));
            }
            ElPlus::drawText(painter, QRectF(box.right() + 5, rect.top(), width() - box.right() - 8, rect.height()),
                             row.text, row.type == Row::Type::Year ? boldFont : font, elColor(textColor),
                             int(Qt::AlignLeft | Qt::AlignVCenter), true);
            break;
        }
        case Row::Type::Entry: {
            const double iconX = 24 + (row.depth == 1 ? -10 : 0);
            paintIcon(painter, QRectF(iconX, rect.top() + 3, 12, 12),
                      row.document ? QStringLiteral("notebook") : QStringLiteral("document"),
                      selected ? skin.treeSelectedText : skin.treeText);
            const QString rowText = row.starred ? row.text + QStringLiteral(" ★") : row.text;
            ElPlus::drawText(painter, QRectF(iconX + 16, rect.top(), width() - iconX - 20, rect.height()),
                             rowText, font, elColor(textColor), int(Qt::AlignLeft | Qt::AlignVCenter), true);
            break;
        }
        case Row::Type::Section: {
            ElPlus::drawText(painter, QRectF(10, rect.top(), width() - 16, rect.height()), row.text,
                             boldFont, elColor(skin.treeText), int(Qt::AlignLeft | Qt::AlignVCenter), true);
            break;
        }
        case Row::Type::Recycle: {
            paintIcon(painter, QRectF(6, rect.top() + 3, 13, 13), QStringLiteral("delete"),
                      skin.treeMuted);
            ElPlus::drawText(painter, QRectF(23, rect.top(), width() - 28, rect.height()), row.text,
                             font, elColor(skin.treeMuted), int(Qt::AlignLeft | Qt::AlignVCenter), true);
            break;
        }
        }
    }
    painter->restore();

    const double total = totalHeight();
    if (total > height()) {
        const double trackX = width() - 6;
        const double thumbH = qMax(24.0, height() * height() / total);
        const double thumbY = (height() - thumbH) * (m_scroll / qMax(1.0, total - height()));
        painter->fillRect(QRectF(trackX, 0, 4, height()), skin.scrollTrack);
        painter->fillRect(QRectF(trackX, thumbY, 4, thumbH), skin.scrollThumb);
    }
}

void DiaryTreeWidget::mouseMoveEvent(QMouseEvent* event) {
    const int hover = rowAt(event->position());
    if (hover != m_hoverRow) {
        m_hoverRow = hover;
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void DiaryTreeWidget::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        const int index = rowAt(event->position());
        const QList<Row> list = rows();
        if (index >= 0 && index < list.size()) {
            const Row& row = list.at(index);
            if (row.expandable && expandRect(row, rowRect(index)).contains(event->position())) {
                toggleRow(row);
                event->accept();
                return;
            }
            if (row.type == Row::Type::Root) {
                emit filterResetRequested();
            } else if (row.type == Row::Type::Recycle) {
                emit recycleRequested();
            } else if (row.type == Row::Type::Year || row.type == Row::Type::Month) {
                toggleRow(row);
            } else if (row.type == Row::Type::Entry) {
                m_currentEntry = row.entryId;
                update();
                emit entryActivated(row.entryId);
            }
            event->accept();
            return;
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

void DiaryTreeWidget::mouseDoubleClickEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        const int index = rowAt(event->position());
        const QList<Row> list = rows();
        if (index >= 0 && index < list.size() && list.at(index).type == Row::Type::Entry) {
            emit entryActivated(list.at(index).entryId);
            emit entryDoubleClicked(list.at(index).entryId);
            event->accept();
            return;
        }
    }
    ElWidget::mouseDoubleClickEvent(event);
}

void DiaryTreeWidget::contextMenuEvent(QContextMenuEvent* event) {
    const int index = rowAt(event->pos());
    const QList<Row> list = rows();
    if (index >= 0 && index < list.size() && list.at(index).type == Row::Type::Entry) {
        m_currentEntry = list.at(index).entryId;
        update();
        emit entryContextMenu(list.at(index).entryId, event->globalPos());
        event->accept();
        return;
    }
    ElWidget::contextMenuEvent(event);
}

void DiaryTreeWidget::wheelEvent(QWheelEvent* event) {
    const double step = (event->angleDelta().y() > 0 ? -3 : 3) * rowHeight();
    m_scroll = qBound(0.0, m_scroll + step, qMax(0.0, totalHeight() - height()));
    update();
    event->accept();
}

void DiaryTreeWidget::leaveEvent(QEvent* event) {
    if (m_hoverRow != -1) {
        m_hoverRow = -1;
        update();
    }
    ElWidget::leaveEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryTabBar
// ═══════════════════════════════════════════════════════════════════════════

DiaryTabBar::DiaryTabBar(QWidget* parent) : ElWidget(parent) {
    setMouseTracking(true);
    setFixedHeight(barHeight());
}

QRectF DiaryTabBar::editRect() const {
    return QRectF(width() - 58, 0, 58, height());
}

void DiaryTabBar::setEntry(const DiaryEntry* entry) {
    if (entry == nullptr) {
        m_title.clear();
        m_date = QDate();
    } else {
        m_date = entry->date();
        m_title = QStringLiteral("%1 %2 %3 %4")
                      .arg(entry->created.toString(QStringLiteral("yyyy年M月d日")),
                           weekdayName(entry->date()),
                           entry->created.toString(QStringLiteral("HH:mm")),
                           entry->title);
    }
    update();
}

void DiaryTabBar::setTitle(const QString& title, const QDate& date) {
    m_title = title;
    m_date = date;
    update();
}

void DiaryTabBar::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    painter->fillRect(rect(), skin.tabBarBg);
    const QFont font = diaryFont(12);
    paintIcon(painter, QRectF(10, (height() - 13) / 2.0, 13, 13), QStringLiteral("calendar"), skin.tabIcon);
    ElPlus::drawText(painter, QRectF(29, 0, width() - 94, height()), m_title, font,
                     elColor(skin.tabText), int(Qt::AlignLeft | Qt::AlignVCenter), true);
    const QRectF edit = editRect();
    if (m_hoverEdit) {
        ElPlus::paintBox(painter, edit.adjusted(2, 3, -2, -3), elColor(skin.tabActiveBg),
                         elColor(QColor(0, 0, 0, 0)), 0, 3.0);
    }
    paintIcon(painter, QRectF(edit.left() + 8, (height() - 12) / 2.0, 12, 12),
              QStringLiteral("edit-pen"), skin.tabIcon);
    ElPlus::drawText(painter, QRectF(edit.left() + 23, 0, edit.width() - 24, height()),
                     QStringLiteral("编辑"), font, elColor(skin.tabIcon),
                     int(Qt::AlignLeft | Qt::AlignVCenter));
}

void DiaryTabBar::mouseMoveEvent(QMouseEvent* event) {
    const bool hover = editRect().contains(event->position());
    if (hover != m_hoverEdit) {
        m_hoverEdit = hover;
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void DiaryTabBar::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && editRect().contains(event->position())) {
        emit editRequested();
        event->accept();
        return;
    }
    ElWidget::mouseReleaseEvent(event);
}

void DiaryTabBar::leaveEvent(QEvent* event) {
    if (m_hoverEdit) {
        m_hoverEdit = false;
        update();
    }
    ElWidget::leaveEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryRuler
// ═══════════════════════════════════════════════════════════════════════════

DiaryRuler::DiaryRuler(QWidget* parent) : ElWidget(parent) {
    setFixedHeight(rulerHeight());
}

void DiaryRuler::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    painter->fillRect(rect(), skin.rulerBg);
    const double cm = 38.0;
    const double startX = 44.0;
    const double baseline = height() - 3.0;
    const QFont font = diaryFont(9);
    painter->setPen(QPen(skin.rulerMark, 1.0));
    painter->drawLine(QPointF(0, baseline), QPointF(width(), baseline));
    for (int i = 0; i <= 21; ++i) {
        const double x = startX + i * cm;
        if (x > width() - 4) break;
        const double h = i == 0 ? 5 : 7;
        painter->drawLine(QPointF(x, baseline), QPointF(x, baseline - h));
        painter->drawLine(QPointF(x + cm / 2.0, baseline), QPointF(x + cm / 2.0, baseline - 4));
        if (i > 0) {
            ElPlus::drawText(painter, QRectF(x - 8, 1, 16, 10), QString::number(i), font,
                             elColor(skin.rulerText), int(Qt::AlignCenter));
        }
    }
    // 左右缩进标记
    painter->setBrush(skin.tabIcon);
    painter->setPen(Qt::NoPen);
    QPolygonF leftMarker;
    leftMarker << QPointF(startX - 6, baseline - 8) << QPointF(startX - 1, baseline - 12)
               << QPointF(startX - 1, baseline - 4);
    painter->drawPolygon(leftMarker);
    QPolygonF rightMarker;
    rightMarker << QPointF(startX + 6, baseline - 8) << QPointF(startX + 1, baseline - 12)
                << QPointF(startX + 1, baseline - 4);
    painter->drawPolygon(rightMarker);
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryRichText
// ═══════════════════════════════════════════════════════════════════════════

DiaryRichText::DiaryRichText(QWidget* parent) : ElRichText(QString(), parent) {
    setToolbar(false);
    setPlaceholder(QStringLiteral("在这里写下今天的心情..."));
    if (editor() != nullptr) {
        editor()->setAcceptRichText(true);
        editor()->setVerticalScrollBarPolicy(Qt::ScrollBarAlwaysOn);
        editor()->viewport()->installEventFilter(this);
        editor()->setContextMenuPolicy(Qt::NoContextMenu);
        m_codeHighlighter = new DiaryRichCodeHighlighter(editor(), editor()->document());
    }
    m_paper = defaultPapers().first();
    applyPageStyle();
    connect(ElTheme::notifier(), &ElThemeNotifier::changed, this, [this]() {
        applyPageStyle();
        update();
    });
}

void DiaryRichText::setWarmPaper(bool warm) {
    if (m_warmPaper == warm) return;
    m_warmPaper = warm;
    const QList<DiaryPaperDef> papers = defaultPapers();
    for (const DiaryPaperDef& paper : papers) {
        if (paper.name == (warm ? QStringLiteral("护眼暖纸") : QStringLiteral("白色"))) {
            m_paper = paper;
            break;
        }
    }
    applyPageStyle();
    update();
}

void DiaryRichText::setPaper(const DiaryPaperDef& paper) {
    m_paper = paper;
    m_warmPaper = paper.name == QStringLiteral("护眼暖纸");
    applyPageStyle();
    update();
}

void DiaryRichText::setBaseDirectory(const QString& directory) {
    m_baseDirectory = directory;
    applyPageStyle();
    syncImageResources();
}

void DiaryRichText::syncImageResources() {
    if (editor() == nullptr || editor()->document() == nullptr) return;
    DiaryNotebook::prepareDocumentImages(*editor()->document(), m_baseDirectory);
    editor()->document()->markContentsDirty(0, editor()->document()->characterCount());
    editor()->viewport()->update();
}

void DiaryRichText::refreshCodeHighlight() {
    if (auto* highlighter = dynamic_cast<DiaryRichCodeHighlighter*>(m_codeHighlighter)) {
        highlighter->rehighlight();
    }
}

void DiaryRichText::applyPageStyle() {
    if (editor() == nullptr) return;
    const DiarySkinColors skin = DiarySkin::current();
    const QColor page = paperBaseColor(m_paper);
    // 浅色纸张（白纸 / 暖纸等）在任何皮肤下都使用深色正文，避免暗色皮肤里白底浅字看不清。
    const bool lightPage = page.lightness() > 160;
    const QColor textColor = lightPage ? QColor(0x1F, 0x23, 0x2B) : skin.editorText;
    const QColor selectionBg = lightPage ? QColor(0xB5, 0xD5, 0xFF) : skin.editorSelectionBg;
    const QColor selectionText = lightPage ? QColor(0x00, 0x00, 0x00) : skin.editorSelectionText;
    const QColor linkColor = lightPage ? QColor(0x00, 0x66, 0xCC) : skin.linkColor;
    editor()->setStyleSheet(QStringLiteral(
        "QTextEdit { color: %1; border: none; "
        "selection-background-color: %2; selection-color: %3; padding: 12px 18px 12px 44px; }"
        "QScrollBar:vertical { background: %4; width: 14px; margin: 0; }"
        "QScrollBar::handle:vertical { background: %5; border-radius: 6px; min-height: 32px; margin: 2px; }"
        "QScrollBar::add-line:vertical, QScrollBar::sub-line:vertical { height: 0; }"
        "QScrollBar::add-page:vertical, QScrollBar::sub-page:vertical { background: %4; }")
        .arg(textColor.name(), selectionBg.name(),
             selectionText.name(), skin.scrollTrack.name(), skin.scrollThumb.name()));
    QFont font = diaryFont(16);
    editor()->document()->setDefaultFont(font);
    editor()->setFont(font);
    QPalette palette = editor()->palette();
    palette.setColor(QPalette::Text, textColor);
    if (m_paper.kind == QLatin1String("plain")) {
        palette.setColor(QPalette::Base, page);
    } else {
        palette.setBrush(QPalette::Base, QBrush(renderPaperTile(m_paper, qBound(12, m_paper.spacing, 64))));
    }
    palette.setColor(QPalette::Link, linkColor);
    editor()->setPalette(palette);
    editor()->viewport()->setPalette(palette);
    editor()->viewport()->setAutoFillBackground(true);
    editor()->document()->setDocumentMargin(0);
    editor()->document()->setBaseUrl(m_baseDirectory.isEmpty()
                                         ? QUrl()
                                         : QUrl::fromLocalFile(QDir(m_baseDirectory).absolutePath() + QLatin1Char('/')));
    refreshCodeHighlight();
}

void DiaryRichText::layoutEditor() {
    if (editor() != nullptr) editor()->setGeometry(rect());
}

void DiaryRichText::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    painter->fillRect(rect(), paperBaseColor(m_paper));
    painter->setPen(QPen(skin.pageBorder, 1.0));
    painter->drawLine(QPointF(0, height() - 0.5), QPointF(width(), height() - 0.5));
}

void DiaryRichText::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    layoutEditor();
}

void DiaryRichText::onThemeChanged() {
    applyPageStyle();
    update();
}

void DiaryRichText::setZoomPercent(int percent) {
    const int clamped = qBound(50, percent, 200);
    if (clamped == m_zoomPercent) return;
    if (editor() != nullptr) {
        const int newPoints = qRound(clamped / 10.0);
        const int oldPoints = qRound(m_zoomPercent / 10.0);
        if (newPoints != oldPoints) editor()->zoomIn(newPoints - oldPoints);
    }
    m_zoomPercent = clamped;
    emit zoomChanged(m_zoomPercent);
}

void DiaryRichText::wheelEvent(QWheelEvent* event) {
    ElWidget::wheelEvent(event);
}

bool DiaryRichText::eventFilter(QObject* watched, QEvent* event) {
    if (event->type() == QEvent::Wheel && editor() != nullptr && watched == editor()->viewport()) {
        auto* wheel = static_cast<QWheelEvent*>(event);
        if (wheel->modifiers() & Qt::ControlModifier) {
            const int delta = wheel->angleDelta().y() >= 0 ? 10 : -10;
            setZoomPercent(m_zoomPercent + delta);
            wheel->accept();
            return true;
        }
    }
    return ElRichText::eventFilter(watched, event);
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryFormatBar
// ═══════════════════════════════════════════════════════════════════════════

DiaryFormatBar::DiaryFormatBar(QWidget* parent) : ElWidget(parent) {
    setMouseTracking(true);
    setFixedHeight(barHeight());
    m_commands = defaultToolbarCommands();
    m_styleSelect = new ElSelect(this);
    m_styleSelect->setOptions(styleNames(defaultStyles()));
    m_styleSelect->setValue(QStringLiteral("正文"));
    connect(m_styleSelect, &ElSelect::valueChanged, this, [this](const QString& value) {
        if (!value.isEmpty()) emit styleSelected(value);
    });
    m_fontFamilySelect = new ElSelect(this);
    m_fontFamilySelect->setOptions(fontFamilyPresets());
    m_fontFamilySelect->setValue(QStringLiteral("微软雅黑"));
    connect(m_fontFamilySelect, &ElSelect::valueChanged, this, [this](const QString& value) {
        if (!value.isEmpty()) emit fontFamilySelected(value);
    });
    m_fontSizeSelect = new ElSelect(this);
    m_fontSizeSelect->setOptions(fontSizePresetNames());
    m_fontSizeSelect->setValue(QStringLiteral("小四"));
    connect(m_fontSizeSelect, &ElSelect::valueChanged, this, [this](const QString& value) {
        if (!value.isEmpty()) emit fontSizeSelected(value);
    });
}

void DiaryFormatBar::setCommands(const QStringList& commands) {
    m_commands = commands;
    m_scrollOffset = 0;
    update();
}

void DiaryFormatBar::setStyleNames(const QStringList& names) {
    if (m_styleSelect == nullptr) return;
    QSignalBlocker blocker(m_styleSelect);
    m_styleSelect->setOptions(names);
}

void DiaryFormatBar::setCurrentStyle(const QString& name) {
    if (m_styleSelect == nullptr) return;
    QSignalBlocker blocker(m_styleSelect);
    m_styleSelect->setValue(name);
}

QString DiaryFormatBar::currentStyle() const {
    return m_styleSelect != nullptr ? m_styleSelect->value() : QString();
}

void DiaryFormatBar::setCurrentFontFamily(const QString& family) {
    if (m_fontFamilySelect == nullptr) return;
    QSignalBlocker blocker(m_fontFamilySelect);
    m_fontFamilySelect->setValue(family);
}

QString DiaryFormatBar::currentFontFamily() const {
    return m_fontFamilySelect != nullptr ? m_fontFamilySelect->value() : QString();
}

void DiaryFormatBar::setCurrentFontSize(const QString& name) {
    if (m_fontSizeSelect == nullptr) return;
    QSignalBlocker blocker(m_fontSizeSelect);
    m_fontSizeSelect->setValue(name);
}

QString DiaryFormatBar::currentFontSize() const {
    return m_fontSizeSelect != nullptr ? m_fontSizeSelect->value() : QString();
}

void DiaryFormatBar::setFontControlsEnabled(bool enabled) {
    if (m_fontFamilySelect != nullptr) m_fontFamilySelect->setEnabled(enabled);
    if (m_fontSizeSelect != nullptr) m_fontSizeSelect->setEnabled(enabled);
}

void DiaryFormatBar::setPainterActive(bool active) {
    if (m_painterActive == active) return;
    m_painterActive = active;
    update();
}

QList<QPair<QRectF, QString>> DiaryFormatBar::buttonRects() const {
    const QFont font = diaryFont(11);
    const QFontMetricsF metrics(font);
    QList<QPair<QRectF, QString>> result;
    const double controlsWidth = 292.0;
    double x = controlsWidth + 4.0 - m_scrollOffset;
    for (const QString& command : m_commands) {
        const QString icon = toolbarIconName(command);
        const bool hasIcon = !icon.isEmpty() && ElPlus::ElIcons::has(icon);
        const double w = hasIcon ? 30.0 : metrics.horizontalAdvance(toolbarCommandLabel(command)) + 16.0;
        result.append({QRectF(x, 4, w, height() - 8), command});
        x += w + 2.0;
    }
    return result;
}

void DiaryFormatBar::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    painter->fillRect(rect(), skin.attachBg);
    painter->setPen(QPen(skin.pageBorder, 1.0));
    painter->drawLine(QPointF(0, height() - 0.5), QPointF(width(), height() - 0.5));
    const QList<QPair<QRectF, QString>> rects = buttonRects();
    const QColor normalColor = skin.attachText;
    for (int i = 0; i < rects.size(); ++i) {
        const QRectF r = rects.at(i).first;
        if (r.right() < 292 || r.left() > width()) continue;
        const QString command = rects.at(i).second;
        const bool painterActive = command == QLatin1String("format.painter") && m_painterActive;
        if (i == m_hover || painterActive) {
            ElPlus::paintBox(painter, r, elColor(painterActive ? skin.accent : skin.tagSelectedBg),
                             elColor(QColor(0, 0, 0, 0)), 0, 3.0);
        }
        const QColor fg = painterActive ? QColor(255, 255, 255) : normalColor;
        const QString icon = toolbarIconName(command);
        if (!icon.isEmpty() && ElPlus::ElIcons::has(icon)) {
            const double side = 16.0;
            paintIcon(painter, QRectF(r.center().x() - side / 2.0, r.center().y() - side / 2.0, side, side),
                      icon, fg);
            continue;
        }
        QFont font = diaryFont(11);
        if (command == QLatin1String("format.bold")) font.setBold(true);
        else if (command == QLatin1String("format.italic")) font.setItalic(true);
        else if (command == QLatin1String("format.underline")) font.setUnderline(true);
        else if (command == QLatin1String("format.strike")) font.setStrikeOut(true);
        ElPlus::drawText(painter, r, toolbarCommandLabel(command), font, elColor(fg),
                         int(Qt::AlignCenter));
    }
}

void DiaryFormatBar::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    if (m_styleSelect != nullptr) m_styleSelect->setGeometry(6, 0, 84, height());
    if (m_fontFamilySelect != nullptr) m_fontFamilySelect->setGeometry(94, 0, 108, height());
    if (m_fontSizeSelect != nullptr) m_fontSizeSelect->setGeometry(206, 0, 80, height());
}

void DiaryFormatBar::mouseMoveEvent(QMouseEvent* event) {
    int hover = -1;
    const QList<QPair<QRectF, QString>> rects = buttonRects();
    for (int i = 0; i < rects.size(); ++i) {
        const QRectF r = rects.at(i).first;
        if (r.right() >= 292 && r.left() <= width() && r.contains(event->position())) {
            hover = i;
            break;
        }
    }
    if (hover != m_hover) {
        m_hover = hover;
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void DiaryFormatBar::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        const QList<QPair<QRectF, QString>> rects = buttonRects();
        for (int i = 0; i < rects.size(); ++i) {
            const QRectF r = rects.at(i).first;
            if (r.right() < 292 || r.left() > width()) continue;
            if (r.contains(event->position())) {
                emit commandTriggered(rects.at(i).second);
                event->accept();
                return;
            }
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

void DiaryFormatBar::mouseDoubleClickEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        const QList<QPair<QRectF, QString>> rects = buttonRects();
        for (const auto& item : rects) {
            if (item.second == QLatin1String("format.painter") && item.first.contains(event->position())) {
                emit commandTriggered(QStringLiteral("format.painterContinuous"));
                event->accept();
                return;
            }
        }
    }
    ElWidget::mouseDoubleClickEvent(event);
}

void DiaryFormatBar::wheelEvent(QWheelEvent* event) {
    const double totalWidth = buttonRects().isEmpty()
        ? 0.0 : buttonRects().last().first.right() - m_scrollOffset + 8.0;
    const double maxScroll = qMax(0.0, totalWidth - width());
    m_scrollOffset = qBound(0, m_scrollOffset + (event->angleDelta().y() >= 0 ? -30 : 30), int(maxScroll));
    update();
    event->accept();
}

void DiaryFormatBar::leaveEvent(QEvent* event) {
    if (m_hover != -1) {
        m_hover = -1;
        update();
    }
    ElWidget::leaveEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryAttachBar
// ═══════════════════════════════════════════════════════════════════════════

DiaryAttachBar::DiaryAttachBar(QWidget* parent) : ElWidget(parent) {
    setMouseTracking(true);
    setFixedHeight(barHeight());
}

void DiaryAttachBar::setCounts(int links, int comments, int todos, int tags) {
    m_links = links;
    m_comments = comments;
    m_todos = todos;
    m_tags = tags;
    update();
}

void DiaryAttachBar::setTagHint(const QString& hint) {
    m_tagHint = hint;
    update();
}

QList<QRectF> DiaryAttachBar::hitRects() const {
    const double h = height();
    QList<QRectF> rects;
    rects << QRectF(6, 0, 36, h) << QRectF(42, 0, 36, h) << QRectF(78, 0, 36, h)
          << QRectF(114, 0, 36, h) << QRectF(150, 0, qMax(60.0, double(width()) - 150 - 112), h)
          << QRectF(width() - 112, 0, 52, h) << QRectF(width() - 58, 0, 54, h);
    return rects;
}

void DiaryAttachBar::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    painter->fillRect(rect(), skin.attachBg);
    const QList<QRectF> rects = hitRects();
    if (m_hover >= 0 && m_hover < rects.size()) {
        painter->fillRect(rects.at(m_hover), skin.attachHoverBg);
    }
    const QFont font = diaryFont(11);
    const QStringList icons = {QStringLiteral("link"), QStringLiteral("chat-dot-round"),
                               QStringLiteral("check"), QStringLiteral("collection-tag")};
    const QStringList counts = {QStringLiteral("(%1)").arg(m_links), QStringLiteral("(%1)").arg(m_comments),
                                QStringLiteral("(%1)").arg(m_todos), QStringLiteral("(%1)").arg(m_tags)};
    for (int i = 0; i < 4; ++i) {
        const QRectF r = rects.at(i);
        paintIcon(painter, QRectF(r.left() + 5, (height() - 12) / 2.0, 12, 12), icons.at(i), skin.attachText);
        ElPlus::drawText(painter, QRectF(r.left() + 19, 0, r.width() - 19, height()), counts.at(i),
                         font, elColor(skin.attachText), int(Qt::AlignLeft | Qt::AlignVCenter));
    }
    ElPlus::drawText(painter, rects.at(4).adjusted(4, 0, -2, 0), m_tagHint, font,
                     elColor(skin.attachMuted), int(Qt::AlignLeft | Qt::AlignVCenter), true);
    paintIcon(painter, QRectF(rects.at(5).left() + 4, (height() - 12) / 2.0, 12, 12),
              QStringLiteral("document"), skin.attachText);
    ElPlus::drawText(painter, QRectF(rects.at(5).left() + 19, 0, rects.at(5).width() - 19, height()),
                     QStringLiteral("纸张"), font, elColor(skin.attachText),
                     int(Qt::AlignLeft | Qt::AlignVCenter));
    paintIcon(painter, QRectF(rects.at(6).left() + 4, (height() - 12) / 2.0, 12, 12),
              QStringLiteral("notebook"), skin.attachText);
    ElPlus::drawText(painter, QRectF(rects.at(6).left() + 19, 0, rects.at(6).width() - 19, height()),
                     QStringLiteral("模板"), font, elColor(skin.attachText),
                     int(Qt::AlignLeft | Qt::AlignVCenter));
}

void DiaryAttachBar::mouseMoveEvent(QMouseEvent* event) {
    const QList<QRectF> rects = hitRects();
    int hover = -1;
    for (int i = 0; i < rects.size(); ++i) {
        if (rects.at(i).contains(event->position())) { hover = i; break; }
    }
    if (hover != m_hover) {
        m_hover = hover;
        setCursor(hover >= 0 ? Qt::PointingHandCursor : Qt::ArrowCursor);
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void DiaryAttachBar::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        const QList<QRectF> rects = hitRects();
        for (int i = 0; i < rects.size(); ++i) {
            if (!rects.at(i).contains(event->position())) continue;
            if (i == 4) emit addTagRequested();
            else if (i == 5) emit paperRequested();
            else if (i == 6) emit templateRequested();
            else if (i == 0) emit linkRequested();
            else if (i == 1) emit commentRequested();
            else if (i == 2) emit todoRequested();
            event->accept();
            return;
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

void DiaryAttachBar::leaveEvent(QEvent* event) {
    if (m_hover != -1) {
        m_hover = -1;
        setCursor(Qt::ArrowCursor);
        update();
    }
    ElWidget::leaveEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryStatusBar
// ═══════════════════════════════════════════════════════════════════════════

DiaryStatusBar::DiaryStatusBar(QWidget* parent) : ElWidget(parent) {
    setFixedHeight(barHeight());
}

void DiaryStatusBar::setLeftText(const QString& text) { m_left = text; update(); }
void DiaryStatusBar::setStyleText(const QString& text) { m_style = text; update(); }
void DiaryStatusBar::setZoomPercent(int percent) { m_zoom = percent; update(); }
void DiaryStatusBar::setSaveState(const QString& text) { m_saveState = text; update(); }
void DiaryStatusBar::setWordCount(int count) { m_wordCount = count; update(); }
void DiaryStatusBar::setLineColumn(int line, int column) {
    m_line = line;
    m_column = column;
    update();
}

void DiaryStatusBar::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    QLinearGradient gradient(0, 0, 0, height());
    gradient.setColorAt(0, skin.statusBg);
    gradient.setColorAt(1, skin.statusBgBottom);
    painter->fillRect(rect(), gradient);
    painter->setPen(QPen(QColor(0, 0, 0, 40), 1.0));
    painter->drawLine(QPointF(0, 0.5), QPointF(width(), 0.5));

    const QFont font = diaryFont(11);
    ElPlus::drawText(painter, QRectF(10, 0, width() * 0.5, height()), m_left, font,
                     elColor(skin.statusText), int(Qt::AlignLeft | Qt::AlignVCenter), true);

    const QStringList segments = {
        m_style,
        QStringLiteral("%1%").arg(m_zoom),
        m_saveState,
        QStringLiteral("字数: %1").arg(m_wordCount),
        QStringLiteral("行: %1 列: %2").arg(m_line).arg(m_column),
    };
    const QFontMetricsF metrics(font);
    const double pad = 26.0;
    double total = 0;
    QList<double> widths;
    for (const QString& segment : segments) {
        const double w = metrics.horizontalAdvance(segment) + pad * 2;
        widths.append(w);
        total += w;
    }
    double x = qMax(width() * 0.55, width() - total - 8);
    for (int i = 0; i < segments.size(); ++i) {
        const QRectF r(x, 0, widths.at(i), height());
        ElPlus::drawText(painter, r, segments.at(i), font, elColor(skin.statusText),
                         int(Qt::AlignCenter));
        x += widths.at(i);
        if (i + 1 < segments.size()) {
            painter->setPen(QPen(skin.statusBgBottom.darker(115), 1.0));
            painter->drawLine(QPointF(x, 6), QPointF(x, height() - 6));
        }
    }
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryEditorPane
// ═══════════════════════════════════════════════════════════════════════════

DiaryEditorPane::DiaryEditorPane(QWidget* parent) : ElWidget(parent) {
    m_tabBar = new DiaryTabBar(this);
    m_formatBar = new DiaryFormatBar(this);
    m_formatBar->setVisible(true);
    m_ruler = new DiaryRuler(this);
    m_richText = new DiaryRichText(this);
    m_markdownEditor = new DiaryMarkdownEditor(this);
    m_markdownEditor->setVisible(false);
    m_outline = new DiaryOutlineWidget(this);
    m_outline->setVisible(false);
    m_pageView = new DiaryPageView(this);
    m_pageView->setVisible(false);
    m_attachBar = new DiaryAttachBar(this);
    connect(m_tabBar, &DiaryTabBar::editRequested, this, &DiaryEditorPane::editRequested);
    connect(m_attachBar, &DiaryAttachBar::addTagRequested, this, &DiaryEditorPane::addTagRequested);
    connect(m_attachBar, &DiaryAttachBar::paperRequested, this, &DiaryEditorPane::paperRequested);
    connect(m_attachBar, &DiaryAttachBar::templateRequested, this, &DiaryEditorPane::templateRequested);
    connect(m_attachBar, &DiaryAttachBar::linkRequested, this, &DiaryEditorPane::linkRequested);
    connect(m_attachBar, &DiaryAttachBar::commentRequested, this, &DiaryEditorPane::commentRequested);
    connect(m_attachBar, &DiaryAttachBar::todoRequested, this, &DiaryEditorPane::todoRequested);
}

void DiaryEditorPane::paintContent(QPainter* painter) {
    painter->fillRect(rect(), DiarySkin::current().editorBackdrop);
}

void DiaryEditorPane::layoutContent() {
    const int w = width();
    const int h = height();
    m_tabBar->setGeometry(0, 0, w, DiaryTabBar::barHeight());
    m_formatBar->setVisible(m_formatBarVisible);
    if (m_formatBarVisible) m_formatBar->setGeometry(0, 30, w, DiaryFormatBar::barHeight());
    const int rulerY = m_formatBarVisible ? 30 + DiaryFormatBar::barHeight() + 2 : 34;
    m_ruler->setGeometry(0, rulerY, w, DiaryRuler::rulerHeight());
    const int pageTop = rulerY + 20;
    const int pageBottom = h - DiaryAttachBar::barHeight();
    const int outlineW = m_outlineVisible ? 170 : 0;
    const int contentW = qMax(40, w - outlineW);
    const int contentH = qMax(10, pageBottom - pageTop);
    const bool pageView = m_pageViewEnabled;
    m_richText->setVisible(!m_markdownMode && !pageView);
    m_markdownEditor->setVisible(m_markdownMode && !pageView);
    m_pageView->setVisible(pageView);
    m_richText->setGeometry(0, pageTop, contentW, contentH);
    m_markdownEditor->setGeometry(0, pageTop, contentW, contentH);
    m_pageView->setGeometry(0, pageTop, contentW, contentH);
    m_outline->setVisible(m_outlineVisible);
    if (m_outlineVisible) m_outline->setGeometry(contentW, pageTop, outlineW, contentH);
    m_attachBar->setGeometry(0, pageBottom, w, DiaryAttachBar::barHeight());
}

void DiaryEditorPane::setFormatBarVisible(bool visible) {
    if (m_formatBarVisible == visible) return;
    m_formatBarVisible = visible;
    layoutContent();
}

void DiaryEditorPane::setMarkdownMode(bool markdown, const QString& markdownText) {
    if (m_markdownMode == markdown) {
        if (markdown && !markdownText.isNull()) m_markdownEditor->setMarkdown(markdownText);
        return;
    }
    m_markdownMode = markdown;
    if (markdown && !markdownText.isNull()) m_markdownEditor->setMarkdown(markdownText);
    layoutContent();
    emit markdownModeChanged(markdown);
}

void DiaryEditorPane::setOutlineVisible(bool visible) {
    if (m_outlineVisible == visible) return;
    m_outlineVisible = visible;
    layoutContent();
}

void DiaryEditorPane::setWarmPaper(bool warm) {
    m_richText->setWarmPaper(warm);
    m_markdownEditor->setWarmPaper(warm);
}

void DiaryEditorPane::setPaper(const DiaryPaperDef& paper) {
    m_richText->setPaper(paper);
    m_markdownEditor->setWarmPaper(paper.kind != QLatin1String("plain")
                                   || paperBaseColor(paper) != QColor(255, 255, 255));
    if (m_pageView != nullptr) m_pageView->setPaper(paper);
}

void DiaryEditorPane::setPageViewEnabled(bool enabled) {
    if (m_pageViewEnabled == enabled) return;
    m_pageViewEnabled = enabled;
    layoutContent();
}

void DiaryEditorPane::setPageContent(const QString& html, const QString& baseDirectory, const DiaryPaperDef& paper) {
    m_pageView->setHtml(html, baseDirectory, paper);
}

void DiaryEditorPane::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    layoutContent();
}

void DiaryEditorPane::setEntry(const DiaryEntry* entry) {
    m_tabBar->setEntry(entry);
    m_markdownMode = entry != nullptr && entry->markdown;
    if (m_markdownMode) {
        m_markdownEditor->setMarkdown(entry != nullptr ? entry->html : QString());
    } else {
        QSignalBlocker blocker(m_richText);
        m_richText->setHtml(entry != nullptr ? entry->html : QString());
        if (m_richText->editor() != nullptr) {
            QTextDocument* document = m_richText->editor()->document();
            // 只为从未设置过行距的旧内容补默认段落间距；用户保存过的行距 / 缩进必须原样保留。
            bool hasExplicitSpacing = false;
            for (QTextBlock block = document->begin(); block.isValid(); block = block.next()) {
                if (block.blockFormat().lineHeight() > 0) {
                    hasExplicitSpacing = true;
                    break;
                }
            }
            if (!hasExplicitSpacing) {
                QTextCursor edit(document);
                edit.beginEditBlock();
                for (QTextBlock block = document->begin(); block.isValid(); block = block.next()) {
                    QTextCursor cursor(block);
                    QTextBlockFormat format = block.blockFormat();
                    const bool heading = block.begin().atEnd()
                        ? false : block.begin().fragment().charFormat().fontPointSize() >= 13.0;
                    format.setLineHeight(heading ? 105.0 : 135.0, QTextBlockFormat::ProportionalHeight);
                    format.setTopMargin(0);
                    format.setBottomMargin(heading ? 6 : 0);
                    cursor.setBlockFormat(format);
                }
                edit.endEditBlock();
            }
            m_richText->syncImageResources();
            QTextCursor cursor(document);
            cursor.movePosition(QTextCursor::Start);
            m_richText->editor()->setTextCursor(cursor);
            m_richText->editor()->verticalScrollBar()->setValue(0);
        }
    }
    m_outline->setContent(entry);
    layoutContent();
}

void DiaryEditorPane::setZoomPercent(int percent) {
    m_richText->setZoomPercent(percent);
    m_markdownEditor->setZoomPercent(percent);
    if (m_pageView != nullptr) m_pageView->setZoomPercent(percent);
}

void DiaryEditorPane::setAttachCounts(int links, int comments, int todos, int tags) {
    m_attachBar->setCounts(links, comments, todos, tags);
}

void DiaryEditorPane::setTagHint(const QString& hint) {
    m_attachBar->setTagHint(hint);
}

// ═══════════════════════════════════════════════════════════════════════════
// DiarySidebar
// ═══════════════════════════════════════════════════════════════════════════

DiarySidebar::DiarySidebar(QWidget* parent) : ElWidget(parent) {
    setMouseTracking(true);
    m_search = new ElSearchBox(QString(), this);
    m_search->setPlaceholder(QStringLiteral("搜索"));
    m_search->setElSize(ElSize::Small);
    m_calendar = new DiaryCalendarWidget(this);
    m_tags = new DiaryTagListWidget(this);
    m_tree = new DiaryTreeWidget(this);

    connect(m_search, &ElInput::textChanged, this, &DiarySidebar::searchTextChanged);
    connect(m_search, &ElSearchBox::search, this, &DiarySidebar::searchSubmitted);
    connect(m_calendar, &DiaryCalendarWidget::dateSelected, this, &DiarySidebar::dateSelected);
    connect(m_tags, &DiaryTagListWidget::tagSelected, this, &DiarySidebar::tagSelected);
    connect(m_tree, &DiaryTreeWidget::entryActivated, this, &DiarySidebar::entryActivated);
    connect(m_tree, &DiaryTreeWidget::entryContextMenu, this, &DiarySidebar::entryContextMenu);
    connect(m_tree, &DiaryTreeWidget::recycleRequested, this, &DiarySidebar::recycleRequested);
    connect(m_tree, &DiaryTreeWidget::filterResetRequested, this, &DiarySidebar::filterResetRequested);
}

void DiarySidebar::setNotebook(const DiaryNotebook* notebook) {
    m_calendar->setNotebook(notebook);
    m_tags->setNotebook(notebook);
    m_tree->setNotebook(notebook);
}

void DiarySidebar::setFilterText(const QString& text) {
    QSignalBlocker blocker(m_search);
    m_search->setText(text);
}

void DiarySidebar::setSelectedDate(const QDate& date) {
    m_calendar->setSelectedDate(date);
}

void DiarySidebar::setSelectedTag(const QString& tag) {
    m_tags->setSelectedTag(tag);
}

void DiarySidebar::setCurrentEntry(const QString& entryId) {
    m_tree->setCurrentEntry(entryId);
}

void DiarySidebar::setTreeMode(DiaryTreeWidget::Mode mode, const QString& value) {
    m_tree->setMode(mode, value);
}

void DiarySidebar::setSectionsVisible(bool calendar, bool tags, bool tree) {
    m_showCalendar = calendar;
    m_showTags = tags;
    m_showTree = tree;
    m_calendar->setVisible(calendar);
    m_tags->setVisible(tags);
    m_tree->setVisible(tree);
    layoutChildren();
    update();
}

QRectF DiarySidebar::quickBarRect() const {
    double y = 36;
    if (m_showCalendar) y += 138;
    if (m_showTags) y += 94;
    return QRectF(4, y + 4, width() - 8, 22);
}

QRectF DiarySidebar::treeRect() const {
    const QRectF quick = quickBarRect();
    const double top = quick.bottom() + 2;
    return QRectF(4, top, width() - 8, qMax(20.0, double(height()) - top - 20));
}

QRectF DiarySidebar::prevRect() const {
    const QRectF quick = quickBarRect();
    return QRectF(8, quick.top() + 2, 16, 18);
}

QRectF DiarySidebar::nextRect() const {
    const QRectF quick = quickBarRect();
    return QRectF(26, quick.top() + 2, 16, 18);
}

QRectF DiarySidebar::todayRect() const {
    const QRectF quick = quickBarRect();
    return QRectF(46, quick.top(), qMax(40.0, width() - 54.0), 22);
}

void DiarySidebar::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    painter->fillRect(rect(), skin.panelBg);

    const QRectF quick = quickBarRect();
    painter->fillRect(quick, skin.quickBarBg);
    painter->setPen(QPen(skin.quickBarText, 1.3));
    const QPointF p1 = prevRect().center();
    painter->drawLine(QPointF(p1.x() + 3, p1.y() - 4), QPointF(p1.x() - 2, p1.y()));
    painter->drawLine(QPointF(p1.x() - 2, p1.y()), QPointF(p1.x() + 3, p1.y() + 4));
    const QPointF p2 = nextRect().center();
    painter->drawLine(QPointF(p2.x() - 3, p2.y() - 4), QPointF(p2.x() + 2, p2.y()));
    painter->drawLine(QPointF(p2.x() + 2, p2.y()), QPointF(p2.x() - 3, p2.y() + 4));
    if (m_hoverQuick == 2) {
        ElPlus::paintBox(painter, todayRect().adjusted(1, 1, -1, -1), elColor(skin.tagSelectedBg),
                         elColor(QColor(0, 0, 0, 0)), 0, 3.0);
    }
    ElPlus::drawText(painter, todayRect(), QStringLiteral("写今天的日记"), diaryFont(11),
                     elColor(skin.quickBarText), int(Qt::AlignCenter));

    // 底部横向滚动条装饰
    const QRectF strip(0, height() - 20, width(), 20);
    painter->fillRect(strip, skin.panelAltBg);
    painter->fillRect(QRectF(18, height() - 17, width() - 36, 14), skin.scrollTrack);
    ElPlus::paintBox(painter, QRectF(22, height() - 16, width() - 70, 12), elColor(skin.scrollThumb),
                     elColor(QColor(0, 0, 0, 0)), 0, 2.0);
    painter->setPen(QPen(skin.scrollThumb.darker(130), 1.0));
    const double cy = height() - 10;
    painter->drawLine(QPointF(6, cy - 3), QPointF(10, cy));
    painter->drawLine(QPointF(10, cy), QPointF(6, cy + 3));
    painter->drawLine(QPointF(width() - 6, cy - 3), QPointF(width() - 10, cy));
    painter->drawLine(QPointF(width() - 10, cy), QPointF(width() - 6, cy + 3));
}

void DiarySidebar::layoutChildren() {
    const int w = width();
    const int h = height();
    m_search->setGeometry(8, 6, w - 16, 24);
    double y = 36;
    if (m_showCalendar) {
        m_calendar->setGeometry(4, qRound(y), w - 8, 134);
        y += 138;
    }
    if (m_showTags) {
        m_tags->setGeometry(4, qRound(y), w - 8, 90);
        y += 94;
    }
    if (m_showTree) {
        const QRectF tree = treeRect();
        m_tree->setGeometry(qRound(tree.left()), qRound(tree.top()), qRound(tree.width()),
                            qRound(tree.height()));
    }
    Q_UNUSED(h);
}

void DiarySidebar::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    layoutChildren();
}

void DiarySidebar::mouseMoveEvent(QMouseEvent* event) {
    int hover = -1;
    if (prevRect().contains(event->position())) hover = 0;
    else if (nextRect().contains(event->position())) hover = 1;
    else if (todayRect().contains(event->position())) hover = 2;
    if (hover != m_hoverQuick) {
        m_hoverQuick = hover;
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void DiarySidebar::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        if (prevRect().contains(event->position())) {
            emit prevDayRequested();
            event->accept();
            return;
        }
        if (nextRect().contains(event->position())) {
            emit nextDayRequested();
            event->accept();
            return;
        }
        if (todayRect().contains(event->position())) {
            emit newTodayRequested();
            event->accept();
            return;
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

void DiarySidebar::leaveEvent(QEvent* event) {
    if (m_hoverQuick != -1) {
        m_hoverQuick = -1;
        update();
    }
    ElWidget::leaveEvent(event);
}

} // namespace DiaryUi
