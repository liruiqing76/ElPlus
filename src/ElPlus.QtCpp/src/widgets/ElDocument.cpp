#include "ElPlus/ElDocument.h"
#include "ElPlus/ElIcons.h"
#include "ElPlus/ElPainting.h"
#include "ElPlus/ElTheme.h"
#include "ElPlus/ElSyntax.h"

#include <QClipboard>
#include <QColor>
#include <QCursor>
#include <QDir>
#include <QEvent>
#include <QFileInfo>
#include <QFontMetricsF>
#include <QGuiApplication>
#include <QImage>
#include <QKeyEvent>
#include <QLineEdit>
#include <QMouseEvent>
#include <QPainter>
#include <QPainterPath>
#include <QResizeEvent>
#include <QScreen>
#include <QSignalBlocker>
#include <QSyntaxHighlighter>
#include <QTextBlock>
#include <QTextBlockFormat>
#include <QTextCharFormat>
#include <QTextCursor>
#include <QTextDocument>
#include <QTextEdit>
#include <QTextFragment>
#include <QTextList>
#include <QTextListFormat>
#include <QUrl>
#include <QWheelEvent>
#include <cmath>
#include <functional>

namespace ElPlus {

namespace {

const ElColor kTransparent(0, 0, 0, 0);

double scalar(const ElWidget* w, const QString& key) {
    const ElTokenValue value = w->token(key);
    return value.kind == ElTokenKind::Number ? value.number
         : value.kind == ElTokenKind::Thickness ? value.thickness.left : 0.0;
}

QRect hostArea(QWidget* host) {
    QRect area;
    if (host != nullptr) {
        QWidget* win = host->window();
        if (win != nullptr) area = QRect(win->mapToGlobal(QPoint(0, 0)), win->size());
    }
    if (!area.isValid() || area.isEmpty()) {
        QScreen* screen = QGuiApplication::primaryScreen();
        area = screen != nullptr ? screen->availableGeometry() : QRect(0, 0, 1280, 800);
    }
    return area;
}

void showHostOverlay(ElOverlay* overlay, QWidget* host) {
    overlay->setGeometry(hostArea(host));
    overlay->show();
    overlay->raise();
}

QString escapeHtml(const QString& input) {
    QString out;
    out.reserve(input.size() + 8);
    for (const QChar ch : input) {
        if (ch == QLatin1Char('&')) out += QStringLiteral("&amp;");
        else if (ch == QLatin1Char('<')) out += QStringLiteral("&lt;");
        else if (ch == QLatin1Char('>')) out += QStringLiteral("&gt;");
        else if (ch == QLatin1Char('"')) out += QStringLiteral("&quot;");
        else out += ch;
    }
    return out;
}

QString inlineMarkdown(const QString& text, const QString& codeBg, const QString& codeColor) {
    QString out;
    int i = 0;
    const int n = text.size();
    while (i < n) {
        const QChar ch = text.at(i);
        if (ch == QLatin1Char('`')) {
            const int end = text.indexOf(QLatin1Char('`'), i + 1);
            if (end > i + 1) {
                out += QStringLiteral("<code style=\"background-color:%1;color:%2;padding:1px 3px;\">%3</code>")
                           .arg(codeBg, codeColor, escapeHtml(text.mid(i + 1, end - i - 1)));
                i = end + 1;
                continue;
            }
        }
        if (ch == QLatin1Char('*') && i + 1 < n && text.at(i + 1) == QLatin1Char('*')) {
            const int end = text.indexOf(QStringLiteral("**"), i + 2);
            if (end > i + 2) {
                out += QStringLiteral("<b>%1</b>").arg(escapeHtml(text.mid(i + 2, end - i - 2)));
                i = end + 2;
                continue;
            }
        }
        if (ch == QLatin1Char('*')) {
            const int end = text.indexOf(QLatin1Char('*'), i + 1);
            if (end > i + 1) {
                out += QStringLiteral("<i>%1</i>").arg(escapeHtml(text.mid(i + 1, end - i - 1)));
                i = end + 1;
                continue;
            }
        }
        if (ch == QLatin1Char('~') && i + 1 < n && text.at(i + 1) == QLatin1Char('~')) {
            const int end = text.indexOf(QStringLiteral("~~"), i + 2);
            if (end > i + 2) {
                out += QStringLiteral("<s>%1</s>").arg(escapeHtml(text.mid(i + 2, end - i - 2)));
                i = end + 2;
                continue;
            }
        }
        if (ch == QLatin1Char('!') && i + 1 < n && text.at(i + 1) == QLatin1Char('[')) {
            const int closeBracket = text.indexOf(QLatin1Char(']'), i + 2);
            if (closeBracket > i + 1 && closeBracket + 1 < n && text.at(closeBracket + 1) == QLatin1Char('(')) {
                const int closeParen = text.indexOf(QLatin1Char(')'), closeBracket + 2);
                if (closeParen > closeBracket + 1) {
                    const QString alt = text.mid(i + 2, closeBracket - i - 2);
                    const QString url = text.mid(closeBracket + 2, closeParen - closeBracket - 2).trimmed();
                    if (!url.isEmpty()) {
                        out += QStringLiteral("<img src=\"%1\" alt=\"%2\" />")
                                   .arg(escapeHtml(url), escapeHtml(alt));
                    }
                    i = closeParen + 1;
                    continue;
                }
            }
        }
        if (ch == QLatin1Char('[')) {
            const int closeBracket = text.indexOf(QLatin1Char(']'), i + 1);
            if (closeBracket > i && closeBracket + 1 < n && text.at(closeBracket + 1) == QLatin1Char('(')) {
                const int closeParen = text.indexOf(QLatin1Char(')'), closeBracket + 2);
                if (closeParen > closeBracket + 1) {
                    const QString label = text.mid(i + 1, closeBracket - i - 1);
                    const QString url = text.mid(closeBracket + 2, closeParen - closeBracket - 2);
                    out += QStringLiteral("<a href=\"%1\">%2</a>").arg(escapeHtml(url), escapeHtml(label));
                    i = closeParen + 1;
                    continue;
                }
            }
        }
        int special = i + 1;
        while (special < n && text.at(special) != QLatin1Char('`') && text.at(special) != QLatin1Char('*')
               && text.at(special) != QLatin1Char('[')) {
            ++special;
        }
        out += escapeHtml(text.mid(i, special - i));
        i = special;
    }
    return out;
}

bool richIsCodeBlock(const QTextBlock& block) {
    if (!block.isValid()) return false;
    const QTextBlock::iterator first = block.begin();
    if (first.atEnd()) return false;
    const QTextCharFormat format = first.fragment().charFormat();
    const QStringList families = format.fontFamilies().toStringList();
    return families.contains(QStringLiteral("Consolas")) || families.contains(QStringLiteral("Courier New"));
}

QString richCodeBlockLanguage(const QTextBlock& block) {
    QTextBlock start = block;
    while (start.previous().isValid() && richIsCodeBlock(start.previous())) start = start.previous();
    QString sample;
    int count = 0;
    for (QTextBlock current = start; current.isValid() && richIsCodeBlock(current) && count < 30;
         current = current.next(), ++count) {
        sample += current.text();
        sample += QLatin1Char('\n');
    }
    const QString detected = elSyntaxDetectLanguage(sample);
    return detected.isEmpty() ? QStringLiteral("generic") : detected;
}

class ElRichCodeHighlighter : public QSyntaxHighlighter {
public:
    ElRichCodeHighlighter(QTextDocument* document, std::function<bool()> enabled,
                          std::function<ElSyntaxColors()> colors)
        : QSyntaxHighlighter(document), m_enabled(std::move(enabled)), m_colors(std::move(colors)) {}

protected:
    void highlightBlock(const QString& text) override {
        if (m_enabled && !m_enabled()) return;
        const QTextBlock block = currentBlock();
        if (!richIsCodeBlock(block)) return;
        const QString language = richCodeBlockLanguage(block);
        ElSyntaxState state;
        QStringList previousLines;
        for (QTextBlock prev = block.previous(); prev.isValid() && richIsCodeBlock(prev); prev = prev.previous()) {
            previousLines.append(prev.text());
        }
        for (int i = previousLines.size() - 1; i >= 0; --i) {
            elSyntaxTokenizeLine(previousLines.at(i), language, &state);
        }
        const QList<ElSyntaxToken> tokens = elSyntaxTokenizeLine(text, language, &state);
        const ElSyntaxColors colors = m_colors ? m_colors() : ElSyntaxColors();
        for (const ElSyntaxToken& token : tokens) {
            QString colorHex;
            switch (token.kind) {
            case ElSyntaxKind::Keyword: colorHex = colors.keyword; break;
            case ElSyntaxKind::Type: colorHex = colors.type; break;
            case ElSyntaxKind::String: colorHex = colors.string; break;
            case ElSyntaxKind::Comment: colorHex = colors.comment; break;
            case ElSyntaxKind::Number: colorHex = colors.number; break;
            case ElSyntaxKind::Preprocessor: colorHex = colors.preprocessor; break;
            }
            QTextCharFormat format;
            if (!colorHex.isEmpty()) format.setForeground(QColor(colorHex));
            if (token.kind == ElSyntaxKind::Keyword || token.kind == ElSyntaxKind::Preprocessor) {
                format.setFontWeight(QFont::DemiBold);
            } else if (token.kind == ElSyntaxKind::Comment) {
                format.setFontItalic(true);
            }
            setFormat(token.start, token.length, format);
        }
    }

private:
    std::function<bool()> m_enabled;
    std::function<ElSyntaxColors()> m_colors;
};

} // namespace

void elResolveDocumentImages(QTextDocument& document, const QString& baseDirectory) {
    document.setBaseUrl(baseDirectory.isEmpty()
                            ? QUrl()
                            : QUrl::fromLocalFile(QDir(baseDirectory).absolutePath() + QLatin1Char('/')));
    if (baseDirectory.isEmpty()) return;
    for (QTextBlock block = document.begin(); block.isValid(); block = block.next()) {
        for (QTextBlock::iterator it = block.begin(); !it.atEnd(); ++it) {
            const QTextFragment fragment = it.fragment();
            if (!fragment.isValid() || !fragment.charFormat().isImageFormat()) continue;
            const QString name = fragment.charFormat().toImageFormat().name();
            if (name.trimmed().isEmpty() || name.startsWith(QStringLiteral("data:"), Qt::CaseInsensitive)) continue;
            const QString normalized = QDir::fromNativeSeparators(name);
            QString path;
            if (name.startsWith(QStringLiteral("file:"), Qt::CaseInsensitive)) {
                path = QUrl(name).toLocalFile();
            } else if (name.startsWith(QStringLiteral("http:"), Qt::CaseInsensitive)
                       || name.startsWith(QStringLiteral("https:"), Qt::CaseInsensitive)) {
                continue;
            } else if (QDir::isAbsolutePath(normalized)) {
                path = normalized;
            } else {
                path = QDir(baseDirectory).filePath(normalized);
            }
            if (path.isEmpty() || !QFileInfo::exists(path)) continue;
            const QImage image(path);
            if (!image.isNull()) {
                document.addResource(QTextDocument::ImageResource, QUrl(name), image);
            }
        }
    }
    document.markContentsDirty(0, document.characterCount());
}

// ═══════════════════════════════════════════════════════════════════════════
// ElMarkdown
// ═══════════════════════════════════════════════════════════════════════════
ElMarkdown::ElMarkdown(const QString& text, QWidget* parent)
    : ElWidget(parent), m_text(text) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Preferred);
    setMouseTracking(true);
    m_document = new QTextDocument(this);
    connect(ElTheme::notifier(), &ElThemeNotifier::changed, this, [this]() {
        rebuildDocument();
        update();
    });
    rebuildDocument();
}

ElMarkdown::~ElMarkdown() = default;

void ElMarkdown::setText(const QString& text) {
    m_text = text;
    rebuildDocument();
    updateGeometry();
    update();
}

void ElMarkdown::appendText(const QString& chunk) {
    m_text += chunk;
    rebuildDocument();
    update();
}

void ElMarkdown::clear() {
    m_text.clear();
    rebuildDocument();
    update();
}

void ElMarkdown::setStreaming(bool streaming) {
    m_streaming = streaming;
    rebuildDocument();
    update();
}

void ElMarkdown::setShowToolbar(bool show) {
    m_showToolbar = show;
    rebuildDocument();
    updateGeometry();
    update();
}

void ElMarkdown::setMarkdownFontSize(double size) {
    m_fontSize = size;
    rebuildDocument();
    updateGeometry();
    update();
}

void ElMarkdown::setBaseDirectory(const QString& directory) {
    if (m_baseDirectory == directory) return;
    m_baseDirectory = directory;
    rebuildDocument();
    update();
}

QSize ElMarkdown::sizeHint() const {
    const ElThickness pad = tokenThickness(QStringLiteral("ElMarkdownPadding"));
    const double toolbarH = m_showToolbar
        ? tokenThickness(QStringLiteral("ElMarkdownToolbarButtonPadding")).top * 2
          + QFontMetricsF(makePixelFont(tokenNumber(QStringLiteral("ElFontSizeBase")))).height()
          + tokenThickness(QStringLiteral("ElMarkdownToolbarBorderThickness")).bottom + 4
        : 0.0;
    return QSize(480, qRound(qMax(160.0, pad.top + pad.bottom + toolbarH + 120.0)));
}

QStringList ElMarkdown::toolbarActions() const {
    return {QStringLiteral("B"), QStringLiteral("I"), QStringLiteral("H"),
            QStringLiteral("•"), QStringLiteral("</>"), QStringLiteral("复制")};
}

QRectF ElMarkdown::toolbarRect() const {
    if (!m_showToolbar) return QRectF();
    const ElThickness pad = tokenThickness(QStringLiteral("ElMarkdownPadding"));
    const ElThickness bPad = tokenThickness(QStringLiteral("ElMarkdownToolbarButtonPadding"));
    const double h = QFontMetricsF(makePixelFont(tokenNumber(QStringLiteral("ElFontSizeBase")))).height()
                   + bPad.top + bPad.bottom + 4;
    return QRectF(pad.left, pad.top, qMax(0.0, width() - pad.left - pad.right), h);
}

QList<QRectF> ElMarkdown::toolbarButtonRects() const {
    QList<QRectF> rects;
    if (!m_showToolbar) return rects;
    const QRectF bar = toolbarRect();
    const ElThickness bPad = tokenThickness(QStringLiteral("ElMarkdownToolbarButtonPadding"));
    const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElFontSizeSmall")));
    const QFontMetricsF fm(font);
    double x = bar.left();
    for (const QString& action : toolbarActions()) {
        double w = fm.horizontalAdvance(action) + bPad.left + bPad.right + 8;
        if (action == QLatin1String("B") || action == QLatin1String("I")) w = qMax(26.0, w);
        rects.append(QRectF(x, bar.top() + 1, w, bar.height() - 2));
        x += w + 2;
    }
    return rects;
}

QString ElMarkdown::toHtmlFragment() const {
    const double basePx = m_fontSize > 0 ? m_fontSize : tokenNumber(QStringLiteral("ElMarkdownFontSize"));
    const QString textColor = color(QStringLiteral("TextRegular")).toHex();
    const QString headColor = color(QStringLiteral("TextPrimary")).toHex();
    const QString muted = color(QStringLiteral("TextSecondary")).toHex();
    const QString codeBg = color(QStringLiteral("FillLight")).toHex();
    const QString codeColor = color(QStringLiteral("Danger")).toHex();
    const QString preBg = color(QStringLiteral("FillLighter")).toHex();
    const QString border = color(QStringLiteral("BorderLighter")).toHex();
    const QString accent = color(QStringLiteral("Primary")).toHex();
    ElSyntaxColors syntaxColors;
    syntaxColors.keyword = accent;
    syntaxColors.type = color(QStringLiteral("Info")).toHex();
    syntaxColors.string = color(QStringLiteral("Success")).toHex();
    syntaxColors.comment = color(QStringLiteral("TextPlaceholder")).toHex();
    syntaxColors.number = color(QStringLiteral("Warning")).toHex();
    syntaxColors.preprocessor = color(QStringLiteral("Danger")).toHex();
    auto px = [](double value) { return QString::number(value * 0.75, 'f', 1) + QStringLiteral("pt"); };

    QString html;
    html += QStringLiteral("<div style=\"color:%1;font-size:%2;\">").arg(textColor, px(basePx));
    const QStringList lines = m_text.split(QLatin1Char('\n'));
    bool inCode = false;
    QString codeLang;
    QString codeBuffer;
    QString paragraph;
    QStringList listItems;
    QString listKind;
    auto flushParagraph = [&]() {
        if (!paragraph.isEmpty()) {
            html += QStringLiteral("<p style=\"margin:4px 0;\">%1</p>")
                        .arg(inlineMarkdown(paragraph, codeBg, codeColor));
            paragraph.clear();
        }
    };
    auto flushList = [&]() {
        if (!listItems.isEmpty()) {
            const QString tag = listKind == QLatin1String("ol") ? QStringLiteral("ol") : QStringLiteral("ul");
            html += QStringLiteral("<%1 style=\"margin:4px 0;\">").arg(tag);
            for (const QString& item : listItems) {
                html += QStringLiteral("<li>%1</li>").arg(inlineMarkdown(item, codeBg, codeColor));
            }
            html += QStringLiteral("</%1>").arg(tag);
            listItems.clear();
            listKind.clear();
        }
    };
    for (const QString& rawLine : lines) {
        const QString line = rawLine;
        const QString trimmed = line.trimmed();
        if (trimmed.startsWith(QStringLiteral("```"))) {
            flushParagraph();
            flushList();
            if (inCode) {
                const QString label = codeLang.trimmed();
                const QString labelHtml = label.isEmpty() ? QString()
                    : QStringLiteral("<div style=\"font-size:11px;color:%1;margin-bottom:4px;\">%2</div>")
                          .arg(muted, escapeHtml(label));
                html += QStringLiteral("<pre style=\"background-color:%1;color:%2;padding:8px;margin:6px 0;border:1px solid %3;font-family:'Consolas','Courier New',monospace;\">")
                    + labelHtml
                    + QStringLiteral("<code style=\"font-family:'Consolas','Courier New',monospace;\">")
                    + elSyntaxToHtml(codeBuffer, label, syntaxColors)
                    + QStringLiteral("</code></pre>");
                codeBuffer.clear();
                codeLang.clear();
            } else {
                codeLang = trimmed.mid(3).trimmed();
            }
            inCode = !inCode;
            continue;
        }
        if (inCode) {
            if (!codeBuffer.isEmpty()) codeBuffer += QLatin1Char('\n');
            codeBuffer += line;
            continue;
        }
        if (trimmed.isEmpty()) {
            flushParagraph();
            flushList();
            continue;
        }
        int headingLevel = 0;
        while (headingLevel < 6 && headingLevel < line.size() && line.at(headingLevel) == QLatin1Char('#')) {
            ++headingLevel;
        }
        if (headingLevel > 0 && headingLevel < line.size() && line.at(headingLevel) == QLatin1Char(' ')) {
            flushParagraph();
            flushList();
            const QString content = line.mid(headingLevel + 1).trimmed();
            const double scale = headingLevel == 1 ? 1.6 : (headingLevel == 2 ? 1.35 : 1.15);
            html += QStringLiteral("<p style=\"font-size:%1;font-weight:600;color:%2;margin:10px 0 6px 0;\">%3</p>")
                        .arg(px(basePx * scale), headColor, escapeHtml(content));
            continue;
        }
        if (trimmed == QStringLiteral("---") || trimmed == QStringLiteral("***")) {
            flushParagraph();
            flushList();
            html += QStringLiteral("<hr style=\"color:%1;\" />").arg(border);
            continue;
        }
        if (trimmed.startsWith(QStringLiteral("- ")) || trimmed.startsWith(QStringLiteral("* "))
            || trimmed.startsWith(QStringLiteral("+ "))) {
            flushParagraph();
            if (listKind != QLatin1String("ul")) flushList();
            listKind = QStringLiteral("ul");
            listItems.append(trimmed.mid(2));
            continue;
        }
        // 有序列表
        int digits = 0;
        while (digits < trimmed.size() && trimmed.at(digits).isDigit()) ++digits;
        if (digits > 0 && digits + 1 < trimmed.size() && trimmed.at(digits) == QLatin1Char('.')
            && trimmed.at(digits + 1) == QLatin1Char(' ')) {
            flushParagraph();
            if (listKind != QLatin1String("ol")) flushList();
            listKind = QStringLiteral("ol");
            listItems.append(trimmed.mid(digits + 2));
            continue;
        }
        if (trimmed.startsWith(QStringLiteral("> "))) {
            flushParagraph();
            flushList();
            html += QStringLiteral("<p style=\"color:%1;border-left:3px solid %2;padding-left:8px;margin:6px 0;\">%3</p>")
                        .arg(muted, accent, inlineMarkdown(trimmed.mid(2), codeBg, codeColor));
            continue;
        }
        flushList();
        if (!paragraph.isEmpty()) paragraph += QLatin1Char('\n');
        paragraph += line;
    }
    if (inCode) {
        const QString label = codeLang.trimmed();
        const QString labelHtml = label.isEmpty() ? QString()
            : QStringLiteral("<div style=\"font-size:11px;color:%1;margin-bottom:4px;\">%2</div>")
                  .arg(muted, escapeHtml(label));
        html += QStringLiteral("<pre style=\"background-color:%1;color:%2;padding:8px;margin:6px 0;border:1px solid %3;font-family:'Consolas','Courier New',monospace;\">")
            + labelHtml
            + QStringLiteral("<code style=\"font-family:'Consolas','Courier New',monospace;\">")
            + elSyntaxToHtml(codeBuffer, label, syntaxColors)
            + QStringLiteral("</code></pre>");
    }
    flushParagraph();
    flushList();
    if (m_streaming) {
        html += QStringLiteral("<span style=\"color:%1;\">▍</span>").arg(accent);
    }
    html += QStringLiteral("</div>");
    return html;
}

void ElMarkdown::rebuildDocument() {
    const double basePx = m_fontSize > 0 ? m_fontSize : tokenNumber(QStringLiteral("ElMarkdownFontSize"));
    m_document->setDefaultFont(makePixelFont(basePx));
    m_document->setDocumentMargin(0);
    m_document->setHtml(toHtmlFragment());
    elResolveDocumentImages(*m_document, m_baseDirectory);
    const ElThickness pad = tokenThickness(QStringLiteral("ElMarkdownPadding"));
    const double bodyW = qMax(80.0, width() - pad.left - pad.right);
    m_document->setTextWidth(bodyW);
}

QString ElMarkdown::exportHtml() const {
    return toHtmlFragment();
}

void ElMarkdown::copyMarkdown() {
    if (QClipboard* clipboard = QGuiApplication::clipboard()) {
        clipboard->setText(m_text);
    }
    emit copied();
}

void ElMarkdown::paintContent(QPainter* painter) {
    const QRectF rect(0, 0, width(), height());
    const ElThickness pad = tokenThickness(QStringLiteral("ElMarkdownPadding"));
    const double borderW = tokenThickness(QStringLiteral("ElMarkdownBorderWidth")).left;
    paintSurface(painter, rect.adjusted(0.5, 0.5, -0.5, -0.5), color(QStringLiteral("BgBase")),
                 color(QStringLiteral("BorderLighter")), borderW,
                 tokenNumber(QStringLiteral("ElCornerRadiusBase")),
                 tokenShadow(QStringLiteral("ElCardShadow")),
                 tokenNumber(QStringLiteral("ElHighlightSubtleOpacity")));
    if (m_showToolbar) {
        const QRectF bar = toolbarRect();
        const QList<QRectF> buttons = toolbarButtonRects();
        const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElFontSizeSmall")));
        const QStringList actions = toolbarActions();
        for (int i = 0; i < buttons.size() && i < actions.size(); ++i) {
            const QRectF r = buttons.at(i);
            if (i == m_hoverButton) {
                paintBox(painter, r, color(QStringLiteral("FillLight")), kTransparent, 0,
                         tokenNumber(QStringLiteral("ElCornerRadiusSmall")));
            }
            QFont f = font;
            if (actions.at(i) == QLatin1String("B")) f.setBold(true);
            else if (actions.at(i) == QLatin1String("I")) f.setItalic(true);
            drawText(painter, r, actions.at(i), f,
                     i == m_hoverButton ? color(QStringLiteral("Primary")) : color(QStringLiteral("TextSecondary")),
                     int(Qt::AlignCenter), false);
        }
        const double lineY = bar.bottom();
        painter->fillRect(QRectF(pad.left, lineY, qMax(0.0, width() - pad.left - pad.right),
                                 qMax(1.0, tokenThickness(QStringLiteral("ElMarkdownToolbarBorderThickness")).bottom)),
                          color(QStringLiteral("BorderLighter")).toQColor());
    }
    QRectF body(pad.left, pad.top, qMax(10.0, width() - pad.left - pad.right),
                qMax(10.0, height() - pad.top - pad.bottom));
    if (m_showToolbar) {
        body.setTop(toolbarRect().bottom() + tokenThickness(QStringLiteral("ElMarkdownToolbarBorderThickness")).bottom + 6);
    }
    const double bodyW = qMax(80.0, body.width());
    if (std::abs(m_document->textWidth() - bodyW) > 0.5) {
        m_document->setTextWidth(bodyW);
    }
    const double docH = m_document->size().height();
    const double maxScroll = qMax(0.0, docH - body.height());
    if (m_streaming) m_scroll = maxScroll;
    m_scroll = qBound(0.0, m_scroll, maxScroll);
    painter->save();
    painter->setClipRect(body);
    painter->translate(body.topLeft());
    m_document->drawContents(painter, QRectF(0, m_scroll, body.width(), body.height()));
    painter->restore();
}

void ElMarkdown::mouseMoveEvent(QMouseEvent* event) {
    int hover = -1;
    const QList<QRectF> buttons = toolbarButtonRects();
    for (int i = 0; i < buttons.size(); ++i) {
        if (buttons.at(i).contains(event->position())) { hover = i; break; }
    }
    if (hover != m_hoverButton) {
        m_hoverButton = hover;
        setCursor(hover >= 0 ? Qt::PointingHandCursor : Qt::ArrowCursor);
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void ElMarkdown::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        const QList<QRectF> buttons = toolbarButtonRects();
        for (int i = 0; i < buttons.size(); ++i) {
            if (buttons.at(i).contains(event->position())) {
                if (toolbarActions().value(i) == QStringLiteral("复制")) copyMarkdown();
                event->accept();
                return;
            }
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

void ElMarkdown::leaveEvent(QEvent* event) {
    if (m_hoverButton != -1) { m_hoverButton = -1; update(); }
    ElWidget::leaveEvent(event);
}

void ElMarkdown::wheelEvent(QWheelEvent* event) {
    const ElThickness pad = tokenThickness(QStringLiteral("ElMarkdownPadding"));
    const double bodyH = height() - pad.top - pad.bottom - (m_showToolbar ? toolbarRect().height() + 8 : 0.0);
    const double maxScroll = qMax(0.0, m_document->size().height() - qMax(10.0, bodyH));
    m_scroll = qBound(0.0, m_scroll - event->angleDelta().y() * 0.4, maxScroll);
    update();
    event->accept();
}

// ═══════════════════════════════════════════════════════════════════════════
// ElRichText
// ═══════════════════════════════════════════════════════════════════════════
ElRichText::ElRichText(const QString& text, QWidget* parent) : ElWidget(parent) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Preferred);
    setMouseTracking(true);
    m_editor = new QTextEdit(this);
    m_editor->setFrameShape(QFrame::NoFrame);
    m_editor->setAcceptRichText(true);
    m_editor->setPlaceholderText(m_placeholder);
    if (!text.isEmpty()) m_editor->setPlainText(text);
    m_codeHighlighter = new ElRichCodeHighlighter(
        m_editor->document(),
        [this]() { return m_codeHighlight; },
        [this]() {
            ElSyntaxColors colors;
            colors.keyword = color(QStringLiteral("Primary")).toHex();
            colors.type = color(QStringLiteral("Info")).toHex();
            colors.string = color(QStringLiteral("Success")).toHex();
            colors.comment = color(QStringLiteral("TextPlaceholder")).toHex();
            colors.number = color(QStringLiteral("Warning")).toHex();
            colors.preprocessor = color(QStringLiteral("Danger")).toHex();
            return colors;
        });
    connect(m_editor, &QTextEdit::textChanged, this, &ElRichText::textChanged);
    connect(ElTheme::notifier(), &ElThemeNotifier::changed, this, [this]() {
        applyEditorStyle();
        refreshCodeHighlight();
    });
    applyEditorStyle();
    layoutEditor();
}

ElRichText::~ElRichText() = default;

QString ElRichText::html() const { return m_editor->toHtml(); }
void ElRichText::setHtml(const QString& htmlText) {
    m_editor->setHtml(htmlText);
    if (!m_baseDirectory.isEmpty()) syncImageResources();
}
QString ElRichText::text() const { return m_editor->toPlainText(); }
void ElRichText::setText(const QString& value) { m_editor->setPlainText(value); }
void ElRichText::clear() { m_editor->clear(); }

void ElRichText::setCodeHighlightEnabled(bool enabled) {
    if (m_codeHighlight == enabled) return;
    m_codeHighlight = enabled;
    refreshCodeHighlight();
}

void ElRichText::refreshCodeHighlight() {
    if (m_codeHighlighter != nullptr) m_codeHighlighter->rehighlight();
}

void ElRichText::setBaseDirectory(const QString& directory) {
    m_baseDirectory = directory;
    syncImageResources();
}

void ElRichText::syncImageResources() {
    if (m_editor == nullptr || m_editor->document() == nullptr) return;
    elResolveDocumentImages(*m_editor->document(), m_baseDirectory);
    m_editor->viewport()->update();
}

void ElRichText::setPlaceholder(const QString& placeholder) {
    m_placeholder = placeholder;
    m_editor->setPlaceholderText(placeholder);
}

void ElRichText::setToolbar(bool show) {
    m_toolbar = show;
    layoutEditor();
    updateGeometry();
    update();
}

QSize ElRichText::sizeHint() const {
    const double minH = tokenNumber(QStringLiteral("ElRichTextMinHeight"));
    const double toolbarH = m_toolbar ? toolbarRect().height() + 6 : 0.0;
    return QSize(480, qRound(qMax(minH, toolbarH + 120.0)));
}

QList<ElRichText::ToolButton> ElRichText::buttons() const {
    return {
        {QStringLiteral("bold"), QStringLiteral("B"), QStringLiteral("加粗")},
        {QStringLiteral("italic"), QStringLiteral("I"), QStringLiteral("斜体")},
        {QStringLiteral("underline"), QStringLiteral("U"), QStringLiteral("下划线")},
        {QStringLiteral("heading"), QStringLiteral("H"), QStringLiteral("标题")},
        {QStringLiteral("ul"), QStringLiteral("•"), QStringLiteral("无序列表")},
        {QStringLiteral("ol"), QStringLiteral("1."), QStringLiteral("有序列表")},
        {QStringLiteral("align-left"), QStringLiteral("左"), QStringLiteral("左对齐")},
        {QStringLiteral("align-center"), QStringLiteral("中"), QStringLiteral("居中")},
        {QStringLiteral("align-right"), QStringLiteral("右"), QStringLiteral("右对齐")},
        {QStringLiteral("clear"), QStringLiteral("清"), QStringLiteral("清除格式")},
    };
}

QRectF ElRichText::toolbarRect() const {
    if (!m_toolbar) return QRectF();
    const double borderW = tokenThickness(QStringLiteral("ElRichTextBorderWidth")).left;
    const ElThickness pad = tokenThickness(QStringLiteral("ElRichTextToolbarPadding"));
    const double buttonSize = scalar(this, QStringLiteral("ElRichTextToolbarButtonSize"));
    return QRectF(borderW, borderW, qMax(0.0, width() - borderW * 2), buttonSize + pad.top + pad.bottom);
}

QList<QRectF> ElRichText::buttonRects() const {
    QList<QRectF> rects;
    if (!m_toolbar) return rects;
    const QRectF bar = toolbarRect();
    const ElThickness bMargin = tokenThickness(QStringLiteral("ElRichTextToolbarButtonMargin"));
    const double buttonSize = scalar(this, QStringLiteral("ElRichTextToolbarButtonSize"));
    double x = bar.left() + tokenThickness(QStringLiteral("ElRichTextToolbarPadding")).left;
    const double y = bar.top() + (bar.height() - buttonSize) / 2.0;
    for (int i = 0; i < buttons().size(); ++i) {
        rects.append(QRectF(x, y, buttonSize, buttonSize));
        x += buttonSize + bMargin.left + bMargin.right;
    }
    return rects;
}

QRectF ElRichText::editorRect() const {
    const double borderW = tokenThickness(QStringLiteral("ElRichTextBorderWidth")).left;
    const ElThickness contentPad = tokenThickness(QStringLiteral("ElRichTextContentPadding"));
    double top = borderW;
    if (m_toolbar) {
        top += toolbarRect().height() + tokenThickness(QStringLiteral("ElRichTextToolbarBorderThickness")).bottom;
    }
    return QRectF(borderW + contentPad.left, top + contentPad.top,
                  qMax(0.0, width() - borderW * 2 - contentPad.left - contentPad.right),
                  qMax(0.0, height() - top - borderW - contentPad.top - contentPad.bottom));
}

int ElRichText::buttonAt(const QPointF& pos) const {
    const QList<QRectF> rects = buttonRects();
    for (int i = 0; i < rects.size(); ++i) {
        if (rects.at(i).contains(pos)) return i;
    }
    return -1;
}

void ElRichText::applyEditorStyle() {
    if (m_editor == nullptr) return;
    const QString bg = color(QStringLiteral("BgBase")).toHex();
    const QString fg = color(QStringLiteral("TextRegular")).toHex();
    const QString selBg = color(QStringLiteral("PrimaryLight7")).toHex();
    const QString selFg = color(QStringLiteral("TextPrimary")).toHex();
    m_editor->setStyleSheet(QStringLiteral(
        "QTextEdit { background-color: %1; color: %2; border: none; selection-background-color: %3; selection-color: %4; }")
        .arg(bg, fg, selBg, selFg));
    m_editor->setFont(makeFont(QStringLiteral("ElRichTextContentFontSize")));
}

void ElRichText::layoutEditor() {
    if (m_editor == nullptr) return;
    m_editor->setGeometry(editorRect().toRect());
}

void ElRichText::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    layoutEditor();
}

void ElRichText::onThemeChanged() {
    applyEditorStyle();
    refreshCodeHighlight();
}

void ElRichText::paintContent(QPainter* painter) {
    const QRectF rect(0, 0, width(), height());
    const double borderW = tokenThickness(QStringLiteral("ElRichTextBorderWidth")).left;
    paintSurface(painter, rect.adjusted(0.5, 0.5, -0.5, -0.5), color(QStringLiteral("BgBase")),
                 color(QStringLiteral("BorderLighter")), borderW,
                 tokenNumber(QStringLiteral("ElCornerRadiusBase")),
                 tokenShadow(QStringLiteral("ElInputShadow")),
                 tokenNumber(QStringLiteral("ElHighlightSubtleOpacity")));
    if (!m_toolbar) return;
    const QRectF bar = toolbarRect();
    const QList<QRectF> rects = buttonRects();
    const QList<ToolButton> tools = buttons();
    const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElFontSizeSmall")));
    const QFont boldFont = makePixelFont(tokenNumber(QStringLiteral("ElFontSizeBase")), QFont::Bold);
    for (int i = 0; i < rects.size() && i < tools.size(); ++i) {
        const QRectF r = rects.at(i);
        const bool active = (tools.at(i).id == QLatin1String("bold") && isBoldActive())
                         || (tools.at(i).id == QLatin1String("italic") && isItalicActive())
                         || (tools.at(i).id == QLatin1String("underline") && isUnderlineActive());
        if (active || i == m_hoverButton) {
            paintBox(painter, r, active ? color(QStringLiteral("PrimaryLight9")) : color(QStringLiteral("FillLight")),
                     kTransparent, 0, scalar(this, QStringLiteral("ElRichTextToolbarButtonRadius")));
        }
        QFont f = font;
        if (tools.at(i).id == QLatin1String("bold")) f = boldFont;
        else if (tools.at(i).id == QLatin1String("italic")) f.setItalic(true);
        else if (tools.at(i).id == QLatin1String("underline")) f.setUnderline(true);
        drawText(painter, r, tools.at(i).icon, f,
                 active || i == m_hoverButton ? color(QStringLiteral("Primary")) : color(QStringLiteral("TextSecondary")),
                 int(Qt::AlignCenter), false);
    }
    const double lineY = bar.bottom();
    painter->fillRect(QRectF(borderW, lineY, qMax(0.0, width() - borderW * 2),
                             qMax(1.0, tokenThickness(QStringLiteral("ElRichTextToolbarBorderThickness")).bottom)),
                      color(QStringLiteral("BorderLighter")).toQColor());
}

void ElRichText::mouseMoveEvent(QMouseEvent* event) {
    const int hover = buttonAt(event->position());
    if (hover != m_hoverButton) {
        m_hoverButton = hover;
        setCursor(hover >= 0 ? Qt::PointingHandCursor : Qt::ArrowCursor);
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void ElRichText::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        const int index = buttonAt(event->position());
        if (index >= 0) {
            activateTool(buttons().at(index).id);
            event->accept();
            return;
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

void ElRichText::leaveEvent(QEvent* event) {
    if (m_hoverButton != -1) { m_hoverButton = -1; update(); }
    ElWidget::leaveEvent(event);
}

bool ElRichText::isBoldActive() const {
    return m_editor->textCursor().charFormat().fontWeight() >= QFont::Bold;
}

bool ElRichText::isItalicActive() const {
    return m_editor->textCursor().charFormat().fontItalic();
}

bool ElRichText::isUnderlineActive() const {
    return m_editor->textCursor().charFormat().fontUnderline();
}

void ElRichText::setBold(bool enabled) {
    QTextCharFormat fmt;
    fmt.setFontWeight(enabled ? QFont::Bold : QFont::Normal);
    m_editor->mergeCurrentCharFormat(fmt);
    update();
}

void ElRichText::setItalic(bool enabled) {
    QTextCharFormat fmt;
    fmt.setFontItalic(enabled);
    m_editor->mergeCurrentCharFormat(fmt);
    update();
}

void ElRichText::setUnderline(bool enabled) {
    QTextCharFormat fmt;
    fmt.setFontUnderline(enabled);
    m_editor->mergeCurrentCharFormat(fmt);
    update();
}

void ElRichText::setAlignment(Qt::Alignment alignment) {
    m_editor->setAlignment(alignment);
    update();
}

void ElRichText::toggleHeading() {
    QTextCursor cursor = m_editor->textCursor();
    QTextBlockFormat block = cursor.blockFormat();
    const int current = block.headingLevel();
    block.setHeadingLevel(current > 0 ? 0 : 1);
    cursor.mergeBlockFormat(block);
    update();
}

void ElRichText::toggleList(const QString& kind) {
    QTextCursor cursor = m_editor->textCursor();
    if (cursor.currentList() != nullptr) {
        QTextBlockFormat block = cursor.blockFormat();
        block.setObjectIndex(-1);
        block.setIndent(0);
        cursor.mergeBlockFormat(block);
    } else {
        QTextListFormat fmt;
        fmt.setStyle(kind == QLatin1String("ol") ? QTextListFormat::ListDecimal : QTextListFormat::ListDisc);
        cursor.createList(fmt);
    }
    update();
}

void ElRichText::clearFormat() {
    QTextCursor cursor = m_editor->textCursor();
    if (cursor.hasSelection()) {
        QTextCharFormat fmt;
        fmt.setFontWeight(QFont::Normal);
        fmt.setFontItalic(false);
        fmt.setFontUnderline(false);
        cursor.setCharFormat(fmt);
    } else {
        m_editor->setCurrentCharFormat(QTextCharFormat());
    }
    QTextBlockFormat block = cursor.blockFormat();
    block.setHeadingLevel(0);
    block.setObjectIndex(-1);
    block.setIndent(0);
    cursor.mergeBlockFormat(block);
    m_editor->setAlignment(Qt::AlignLeft);
    update();
}

void ElRichText::activateTool(const QString& id) {
    if (id == QLatin1String("bold")) toggleBold();
    else if (id == QLatin1String("italic")) toggleItalic();
    else if (id == QLatin1String("underline")) toggleUnderline();
    else if (id == QLatin1String("heading")) toggleHeading();
    else if (id == QLatin1String("ul")) toggleList(QStringLiteral("ul"));
    else if (id == QLatin1String("ol")) toggleList(QStringLiteral("ol"));
    else if (id == QLatin1String("align-left")) setAlignment(Qt::AlignLeft);
    else if (id == QLatin1String("align-center")) setAlignment(Qt::AlignHCenter);
    else if (id == QLatin1String("align-right")) setAlignment(Qt::AlignRight);
    else if (id == QLatin1String("clear")) clearFormat();
    m_editor->setFocus();
}

// ═══════════════════════════════════════════════════════════════════════════
// ElImageCropper
// ═══════════════════════════════════════════════════════════════════════════
ElImageCropper::ElImageCropper(QWidget* parent) : ElWidget(parent) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Preferred);
    setMouseTracking(true);
    setMinimumSize(200, 160);
}

bool ElImageCropper::loadImage(const QString& path) {
    QImage loaded(path);
    if (loaded.isNull()) return false;
    return setImage(loaded);
}

bool ElImageCropper::setImage(const QImage& image) {
    if (image.isNull()) return false;
    m_image = image;
    m_zoom = 1.0;
    m_offset = QPointF();
    m_crop = defaultCropRect();
    clampCrop();
    update();
    emit viewChanged();
    emit cropChanged(m_crop);
    return true;
}

void ElImageCropper::clear() {
    m_image = QImage();
    m_crop = QRectF();
    m_offset = QPointF();
    m_zoom = 1.0;
    update();
}

void ElImageCropper::setAspectRatio(double ratio) {
    m_aspectRatio = qMax(0.0, ratio);
    if (m_aspectRatio > 0 && !m_crop.isEmpty()) {
        const QPointF center = m_crop.center();
        double w = m_crop.width();
        double h = w / m_aspectRatio;
        m_crop = QRectF(center.x() - w / 2.0, center.y() - h / 2.0, w, h);
    }
    clampCrop();
    update();
    emit cropChanged(m_crop);
}

void ElImageCropper::setZoom(double zoom) {
    m_zoom = qBound(0.2, zoom, 8.0);
    update();
    emit viewChanged();
}

void ElImageCropper::zoomIn() { setZoom(m_zoom * m_zoomStep); }
void ElImageCropper::zoomOut() { setZoom(m_zoom / m_zoomStep); }

void ElImageCropper::setOffset(const QPointF& offset) {
    m_offset = offset;
    update();
    emit viewChanged();
}

void ElImageCropper::setCropRect(const QRectF& rect) {
    m_crop = rect;
    clampCrop();
    update();
    emit cropChanged(m_crop);
}

void ElImageCropper::clampCrop() {
    if (m_crop.isEmpty()) return;
    const double handleMin = scalar(this, QStringLiteral("ElImageCropperHandleSize"));
    double minW = m_minWidth > 0 ? m_minWidth : qMax(handleMin * 2.0, scalar(this, QStringLiteral("ElImageCropperMinSize")));
    double minH = m_minHeight > 0 ? m_minHeight : qMax(handleMin * 2.0, scalar(this, QStringLiteral("ElImageCropperMinSize")));
    if (m_crop.width() < minW) m_crop.setWidth(minW);
    if (m_crop.height() < minH) m_crop.setHeight(minH);
    if (m_aspectRatio > 0) {
        if (m_crop.width() / m_aspectRatio < minH) m_crop.setHeight(minH);
        m_crop.setHeight(m_crop.width() / m_aspectRatio);
    }
    if (m_crop.left() < 0) m_crop.moveLeft(0);
    if (m_crop.top() < 0) m_crop.moveTop(0);
    if (m_crop.right() > width()) m_crop.moveRight(width());
    if (m_crop.bottom() > height()) m_crop.moveBottom(height());
    if (m_crop.width() > width()) m_crop.setWidth(width());
    if (m_crop.height() > height()) m_crop.setHeight(height());
}

QRectF ElImageCropper::defaultCropRect() const {
    const double w = qMax(1.0, double(width()));
    const double h = qMax(1.0, double(height()));
    double cw = w * 0.6;
    double ch = h * 0.6;
    if (m_aspectRatio > 0) {
        ch = cw / m_aspectRatio;
        if (ch > h * 0.8) { ch = h * 0.8; cw = ch * m_aspectRatio; }
    }
    return QRectF((w - cw) / 2.0, (h - ch) / 2.0, cw, ch);
}

QRectF ElImageCropper::imageRect() const {
    if (m_image.isNull()) return QRectF();
    const QRectF avail = QRectF(rect()).adjusted(8, 8, -8, -8);
    if (avail.width() <= 0 || avail.height() <= 0) return QRectF();
    const double scale = qMin(avail.width() / m_image.width(), avail.height() / m_image.height()) * m_zoom;
    const double w = m_image.width() * scale;
    const double h = m_image.height() * scale;
    QRectF result(0, 0, w, h);
    result.moveCenter(QRectF(rect()).center() + m_offset);
    return result;
}

QList<QRectF> ElImageCropper::handleRects() const {
    const double size = scalar(this, QStringLiteral("ElImageCropperHandleSize"));
    const double half = size / 2.0;
    const QPointF pts[8] = {
        m_crop.topLeft(), QPointF(m_crop.center().x(), m_crop.top()), m_crop.topRight(),
        QPointF(m_crop.right(), m_crop.center().y()), m_crop.bottomRight(),
        QPointF(m_crop.center().x(), m_crop.bottom()), m_crop.bottomLeft(),
        QPointF(m_crop.left(), m_crop.center().y())
    };
    QList<QRectF> rects;
    for (const QPointF& p : pts) rects.append(QRectF(p.x() - half, p.y() - half, size, size));
    return rects;
}

int ElImageCropper::handleAt(const QPointF& pos) const {
    const QList<QRectF> rects = handleRects();
    for (int i = 0; i < rects.size(); ++i) {
        if (rects.at(i).adjusted(-2, -2, 2, 2).contains(pos)) return i;
    }
    return -1;
}

void ElImageCropper::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    if (m_crop.isEmpty() && !m_image.isNull()) m_crop = defaultCropRect();
    clampCrop();
}

void ElImageCropper::paintContent(QPainter* painter) {
    const QRectF full(0, 0, width(), height());
    painter->fillRect(full, color(QStringLiteral("FillLight")).toQColor());
    if (m_image.isNull()) {
        const double iconSize = 40;
        ElIcons::paint(painter, QRectF((width() - iconSize) / 2.0, height() / 2.0 - iconSize - 4, iconSize, iconSize),
                       QStringLiteral("picture"), color(QStringLiteral("TextPlaceholder")));
        const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElFontSizeBase")));
        drawText(painter, QRectF(0, height() / 2.0, width(), 24),
                 localeText(QStringLiteral("el.imageCropper.empty"), QStringLiteral("未选择图片")),
                 font, color(QStringLiteral("TextPlaceholder")), int(Qt::AlignCenter));
        return;
    }
    const QRectF img = imageRect();
    painter->save();
    painter->setRenderHint(QPainter::SmoothPixmapTransform, true);
    painter->drawImage(img, m_image);
    const double maskOpacity = scalar(this, QStringLiteral("ElImageCropperMaskOpacity"));
    QPainterPath mask;
    mask.setFillRule(Qt::OddEvenFill);
    mask.addRect(full);
    mask.addRect(m_crop);
    QColor maskColor = color(QStringLiteral("Black")).toQColor();
    maskColor.setAlphaF(qBound(0.0, maskOpacity, 1.0));
    painter->fillPath(mask, maskColor);
    const double borderW = tokenThickness(QStringLiteral("ElInputBorderWidth")).left > 0
                         ? tokenThickness(QStringLiteral("ElInputBorderWidth")).left : 1.0;
    QPen borderPen(color(QStringLiteral("Primary")).toQColor());
    borderPen.setWidthF(qMax(1.5, borderW * 1.5));
    painter->setPen(borderPen);
    painter->setBrush(Qt::NoBrush);
    painter->drawRect(m_crop);
    for (const QRectF& handle : handleRects()) {
        paintBox(painter, handle, color(QStringLiteral("BgBase")), color(QStringLiteral("Primary")),
                 borderW, 2);
    }
    painter->restore();
    const double maskSize = 12;
    for (const QRectF& h : handleRects()) {
        const QPointF c = h.center();
        painter->fillRect(QRectF(c.x() - maskSize / 2.0, c.y() - 0.5, maskSize, 1), color(QStringLiteral("Primary")).toQColor());
        painter->fillRect(QRectF(c.x() - 0.5, c.y() - maskSize / 2.0, 1, maskSize), color(QStringLiteral("Primary")).toQColor());
    }
}

void ElImageCropper::mousePressEvent(QMouseEvent* event) {
    if (event->button() != Qt::LeftButton || m_image.isNull()) {
        ElWidget::mousePressEvent(event);
        return;
    }
    m_dragStart = event->position();
    m_dragCrop = m_crop;
    m_dragOffset = m_offset;
    const int handle = handleAt(event->position());
    if (handle >= 0) m_activeHandle = handle;
    else if (m_crop.contains(event->position())) m_activeHandle = 8;
    else if (imageRect().contains(event->position())) m_activeHandle = 9;
    else m_activeHandle = -1;
    event->accept();
}

void ElImageCropper::mouseMoveEvent(QMouseEvent* event) {
    const QPointF pos = event->position();
    if (m_activeHandle < 0) {
        const int handle = handleAt(pos);
        if (handle >= 0) {
            static const Qt::CursorShape shapes[8] = {
                Qt::SizeFDiagCursor, Qt::SizeVerCursor, Qt::SizeBDiagCursor, Qt::SizeHorCursor,
                Qt::SizeFDiagCursor, Qt::SizeVerCursor, Qt::SizeBDiagCursor, Qt::SizeHorCursor
            };
            setCursor(shapes[handle]);
        } else if (m_crop.contains(pos)) {
            setCursor(Qt::SizeAllCursor);
        } else if (!m_image.isNull()) {
            setCursor(Qt::OpenHandCursor);
        } else {
            unsetCursor();
        }
        ElWidget::mouseMoveEvent(event);
        return;
    }
    const QPointF delta = pos - m_dragStart;
    if (m_activeHandle == 9) {
        m_offset = m_dragOffset + delta;
        emit viewChanged();
        update();
        return;
    }
    if (m_activeHandle == 8) {
        m_crop = m_dragCrop.translated(delta);
        clampCrop();
        emit cropChanged(m_crop);
        update();
        return;
    }
    QRectF r = m_dragCrop;
    const int h = m_activeHandle;
    if (h == 0 || h == 6 || h == 7) r.setLeft(m_dragCrop.left() + delta.x());
    if (h == 2 || h == 3 || h == 4) r.setRight(m_dragCrop.right() + delta.x());
    if (h == 0 || h == 1 || h == 2) r.setTop(m_dragCrop.top() + delta.y());
    if (h == 4 || h == 5 || h == 6) r.setBottom(m_dragCrop.bottom() + delta.y());
    if (r.width() < 1) r.setWidth(1);
    if (r.height() < 1) r.setHeight(1);
    if (m_aspectRatio > 0) {
        const bool horizontalDominant = h == 3 || h == 7 || h == 1 || h == 5;
        if (horizontalDominant || h == 0 || h == 2) {
            double newH = r.width() / m_aspectRatio;
            if (h == 0 || h == 7 || h == 6) r.setTop(r.bottom() - newH);
            else r.setBottom(r.top() + newH);
        } else {
            double newW = r.height() * m_aspectRatio;
            if (h == 3 || h == 2 || h == 4) r.setLeft(r.right() - newW);
            else r.setRight(r.left() + newW);
        }
    }
    m_crop = r;
    clampCrop();
    emit cropChanged(m_crop);
    update();
}

void ElImageCropper::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        m_activeHandle = -1;
        unsetCursor();
    }
    ElWidget::mouseReleaseEvent(event);
}

void ElImageCropper::wheelEvent(QWheelEvent* event) {
    if (m_image.isNull()) {
        ElWidget::wheelEvent(event);
        return;
    }
    if (event->angleDelta().y() > 0) zoomIn();
    else if (event->angleDelta().y() < 0) zoomOut();
    event->accept();
}

void ElImageCropper::reset() {
    m_zoom = 1.0;
    m_offset = QPointF();
    m_crop = defaultCropRect();
    clampCrop();
    update();
    emit viewChanged();
    emit cropChanged(m_crop);
}

QImage ElImageCropper::croppedImage() const {
    if (m_image.isNull() || m_crop.isEmpty()) return QImage();
    const QRectF img = imageRect();
    if (img.width() <= 0 || img.height() <= 0) return QImage();
    const double scaleX = img.width() / m_image.width();
    const double scaleY = img.height() / m_image.height();
    const int sx = qBound(0, qRound((m_crop.left() - img.left()) / scaleX), m_image.width() - 1);
    const int sy = qBound(0, qRound((m_crop.top() - img.top()) / scaleY), m_image.height() - 1);
    const int sw = qBound(1, qRound(m_crop.width() / scaleX), m_image.width() - sx);
    const int sh = qBound(1, qRound(m_crop.height() / scaleY), m_image.height() - sy);
    QImage result = m_image.copy(sx, sy, sw, sh);
    if (m_outputWidth > 0 || m_outputHeight > 0) {
        const int targetW = m_outputWidth > 0 ? m_outputWidth
            : qMax(1, qRound(result.width() * double(m_outputHeight) / qMax(1, result.height())));
        const int targetH = m_outputHeight > 0 ? m_outputHeight
            : qMax(1, qRound(result.height() * double(m_outputWidth) / qMax(1, result.width())));
        result = result.scaled(targetW, targetH, Qt::IgnoreAspectRatio, Qt::SmoothTransformation);
    }
    return result;
}

QSize ElImageCropper::sizeHint() const { return QSize(420, 280); }

// ═══════════════════════════════════════════════════════════════════════════
// ElTerminalView
// ═══════════════════════════════════════════════════════════════════════════
ElTerminalView::ElTerminalView(const QString& title, QWidget* parent)
    : ElWidget(parent), m_title(title) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Preferred);
}

void ElTerminalView::appendLine(const QString& text, const QString& stream) {
    m_lines.append({text, stream});
    if (m_scrollLines == 0) { /* 保持在底部 */ }
    updateGeometry();
    update();
}

void ElTerminalView::appendText(const QString& text, const QString& stream) {
    if (m_lines.isEmpty()) {
        m_lines.append({text, stream});
    } else {
        m_lines.last().text += text;
    }
    updateGeometry();
    update();
}

void ElTerminalView::setText(const QString& text) {
    m_lines.clear();
    for (const QString& line : text.split(QLatin1Char('\n'))) {
        m_lines.append({line, QStringLiteral("stdout")});
    }
    m_scrollLines = 0;
    updateGeometry();
    update();
}

QString ElTerminalView::text() const {
    QStringList result;
    for (const Line& line : m_lines) result.append(line.text);
    return result.join(QLatin1Char('\n'));
}

QStringList ElTerminalView::lines() const {
    QStringList result;
    for (const Line& line : m_lines) result.append(line.text);
    return result;
}

void ElTerminalView::clear() {
    m_lines.clear();
    m_scrollLines = 0;
    updateGeometry();
    update();
}

void ElTerminalView::setTitle(const QString& title) { m_title = title; update(); }
void ElTerminalView::setPrompt(const QString& prompt) { m_prompt = prompt; update(); }

double ElTerminalView::lineHeight() const {
    const double fontSize = scalar(this, QStringLiteral("ElTerminalViewFontSize"));
    const QFont font = makePixelFont(fontSize);
    return QFontMetricsF(font).height() + tokenThickness(QStringLiteral("ElTerminalViewLineMargin")).bottom;
}

QRectF ElTerminalView::outputRect() const {
    const ElThickness pad = tokenThickness(QStringLiteral("ElTerminalViewPadding"));
    const double titleH = scalar(this, QStringLiteral("ElTerminalViewTitleFontSize")) * 1.4
                        + tokenThickness(QStringLiteral("ElTerminalViewHeaderMargin")).bottom;
    return QRectF(pad.left, pad.top + titleH, qMax(0.0, width() - pad.left - pad.right),
                  qMax(0.0, height() - pad.top - pad.bottom - titleH));
}

QSize ElTerminalView::sizeHint() const {
    const double minH = scalar(this, QStringLiteral("ElTerminalViewMinHeight"));
    const double maxH = scalar(this, QStringLiteral("ElTerminalViewMaxHeight"));
    const double h = qBound(minH, 60.0 + m_lines.size() * lineHeight(), maxH);
    return QSize(520, qRound(h));
}

void ElTerminalView::paintContent(QPainter* painter) {
    const QRectF rect(0, 0, width(), height());
    const double radius = scalar(this, QStringLiteral("ElTerminalViewRadius"));
    const double borderW = tokenThickness(QStringLiteral("ElTerminalViewBorderWidth")).left;
    paintSurface(painter, rect.adjusted(0.5, 0.5, -0.5, -0.5), color(QStringLiteral("BgBase")),
                 color(QStringLiteral("BorderLighter")), borderW, radius,
                 tokenShadow(QStringLiteral("ElCardShadow")),
                 tokenNumber(QStringLiteral("ElHighlightSubtleOpacity")));
    const ElThickness pad = tokenThickness(QStringLiteral("ElTerminalViewPadding"));
    const QFont titleFont = makePixelFont(scalar(this, QStringLiteral("ElTerminalViewTitleFontSize")),
                                          qRound(scalar(this, QStringLiteral("ElTerminalViewTitleFontWeight"))));
    const double titleH = scalar(this, QStringLiteral("ElTerminalViewTitleFontSize")) * 1.4;
    const double iconSize = QFontMetricsF(titleFont).height();
    ElIcons::paint(painter, QRectF(pad.left, pad.top + (titleH - iconSize) / 2.0, iconSize, iconSize),
                   QStringLiteral("data-line"), color(QStringLiteral("Primary")));
    const QString titleText = m_title.isEmpty() ? QStringLiteral("Terminal") : m_title;
    drawText(painter, QRectF(pad.left + iconSize + 6, pad.top, qMax(0.0, width() - pad.left - pad.right - iconSize - 90),
                             titleH), titleText, titleFont, color(QStringLiteral("TextPrimary")),
             int(Qt::AlignLeft | Qt::AlignVCenter), true);
    const QFont statusFont = makePixelFont(scalar(this, QStringLiteral("ElTerminalViewStatusFontSize")));
    drawText(painter, QRectF(width() - pad.right - 88, pad.top, 88, titleH),
             m_lines.isEmpty() ? localeText(QStringLiteral("el.ai.terminal.ready"), QStringLiteral("就绪"))
                               : localeText(QStringLiteral("el.ai.step.running"), QStringLiteral("输出中")),
             statusFont, color(QStringLiteral("TextPlaceholder")), int(Qt::AlignRight | Qt::AlignVCenter));
    const QRectF out = outputRect();
    if (out.width() <= 4 || out.height() <= 4) return;
    const double outRadius = scalar(this, QStringLiteral("ElTerminalViewOutputRadius"));
    paintBox(painter, out, color(QStringLiteral("FillLighter")), color(QStringLiteral("BorderLighter")),
             borderW, outRadius);
    const ElThickness outPad = tokenThickness(QStringLiteral("ElTerminalViewOutputPadding"));
    const QRectF inner = out.adjusted(outPad.left, outPad.top, -outPad.right, -outPad.bottom);
    if (m_lines.isEmpty()) {
        const QFont emptyFont = makePixelFont(scalar(this, QStringLiteral("ElTerminalViewEmptyFontSize")));
        drawText(painter, inner, localeText(QStringLiteral("el.ai.terminal.empty"), QStringLiteral("暂无输出")),
                 emptyFont, color(QStringLiteral("TextPlaceholder")), int(Qt::AlignCenter));
        return;
    }
    const QFont font = makePixelFont(scalar(this, QStringLiteral("ElTerminalViewFontSize")));
    const double lh = lineHeight();
    const int visible = qMax(1, int(inner.height() / qMax(1.0, lh)));
    const int maxScroll = qMax(0, m_lines.size() - 1);
    m_scrollLines = qBound(0, m_scrollLines, maxScroll);
    const int end = m_lines.size() - m_scrollLines;
    const int start = qMax(0, end - visible);
    painter->save();
    painter->setClipRect(inner);
    double y = inner.top();
    for (int i = start; i < end && i < m_lines.size(); ++i) {
        const Line& line = m_lines.at(i);
        const ElColor textColor = line.stream == QLatin1String("stderr") ? color(QStringLiteral("Danger"))
                                : line.stream == QLatin1String("input") ? color(QStringLiteral("Primary"))
                                : line.stream == QLatin1String("system") ? color(QStringLiteral("TextSecondary"))
                                : color(QStringLiteral("TextRegular"));
        const QString text = line.text;
        drawText(painter, QRectF(inner.left(), y, inner.width(), lh), text, font, textColor,
                 int(Qt::AlignLeft | Qt::AlignVCenter), true);
        y += lh;
    }
    painter->restore();
}

void ElTerminalView::wheelEvent(QWheelEvent* event) {
    const int maxScroll = qMax(0, m_lines.size() - 1);
    if (event->angleDelta().y() > 0) m_scrollLines = qMin(maxScroll, m_scrollLines + 3);
    else if (event->angleDelta().y() < 0) m_scrollLines = qMax(0, m_scrollLines - 3);
    update();
    event->accept();
}

// ═══════════════════════════════════════════════════════════════════════════
// ElWatermark
// ═══════════════════════════════════════════════════════════════════════════
ElWatermark::ElWatermark(const QString& text, QWidget* parent)
    : ElWidget(parent), m_text(text) {
    m_gapX = tokenNumber(QStringLiteral("ElWatermarkTileWidth"));
    m_gapY = tokenNumber(QStringLiteral("ElWatermarkTileHeight"));
}

void ElWatermark::setWatermarkText(const QString& text) { m_text = text; update(); }

QSize ElWatermark::sizeHint() const {
    if (m_content != nullptr) return m_content->sizeHint();
    return QSize(360, 200);
}

void ElWatermark::setContent(QWidget* widget) {
    if (m_content == widget) return;
    if (m_content != nullptr) m_content->hide();
    m_content = widget;
    if (m_content != nullptr) {
        m_content->setParent(this);
        m_content->setGeometry(rect());
        m_content->show();
    }
    updateGeometry();
    update();
}

void ElWatermark::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    if (m_content != nullptr) m_content->setGeometry(rect());
}

QColor ElWatermark::resolvedColor() const {
    if (!m_colorSpec.isEmpty()) {
        ElColor parsed;
        if (ElColor::tryFromHex(m_colorSpec, &parsed)) return parsed.toQColor();
        try {
            return color(m_colorSpec).toQColor();
        } catch (const ElTokenError&) {
        }
    }
    return color(QStringLiteral("TextPlaceholder")).toQColor();
}

void ElWatermark::paintContent(QPainter* painter) {
    if (m_text.isEmpty()) return;
    const double fontPx = m_fontSize > 0 ? m_fontSize : tokenNumber(QStringLiteral("ElWatermarkFontSize"));
    const QFont font = makePixelFont(fontPx);
    const QFontMetricsF fm(font);
    const QStringList lines = m_text.split(QLatin1Char('\n'));
    double maxW = 0;
    for (const QString& line : lines) maxW = qMax(maxW, fm.horizontalAdvance(line));
    const double blockW = qMax(maxW, 1.0);
    const double blockH = qMax(1.0, lines.size() * fm.height());
    const double stepX = qMax(m_gapX, blockW + 16.0);
    const double stepY = qMax(m_gapY, blockH + 16.0);
    QColor col = resolvedColor();
    const double baseAlpha = col.alphaF();
    col.setAlphaF(qBound(0.0, baseAlpha * m_opacity, 1.0));
    painter->save();
    painter->setClipRect(rect());
    painter->setRenderHint(QPainter::Antialiasing, true);
    painter->setPen(col);
    painter->setFont(font);
    int row = 0;
    for (double y = -stepY + blockH / 2.0; y < height() + stepY; y += stepY, ++row) {
        const double offsetX = (row % 2 == 0) ? 0.0 : stepX / 2.0;
        for (double x = -stepX + blockW / 2.0 + offsetX; x < width() + stepX; x += stepX) {
            painter->save();
            painter->translate(x, y);
            painter->rotate(m_rotate);
            for (int i = 0; i < lines.size(); ++i) {
                const double lw = fm.horizontalAdvance(lines.at(i));
                painter->drawText(QPointF(-lw / 2.0, -blockH / 2.0 + (i + 1) * fm.height() - fm.descent()), lines.at(i));
            }
            painter->restore();
        }
    }
    painter->restore();
}

// ═══════════════════════════════════════════════════════════════════════════
// ElTour
// ═══════════════════════════════════════════════════════════════════════════
ElTour::ElTour(QWidget* parent) : ElOverlay(parent) {
    setShowArrow(false);
    setMouseTracking(true);
    connect(this, &ElOverlay::closed, this, [this]() {
        if (m_active) {
            m_active = false;
            emit stopped();
        }
    });
}

int ElTour::addStep(QWidget* target, const QString& title, const QString& description,
                    ElOverlayPlacement placement) {
    Step step;
    step.target = target;
    step.title = title;
    step.description = description;
    step.placement = placement;
    m_steps.append(step);
    return m_steps.size() - 1;
}

void ElTour::setCurrent(int index) {
    if (m_steps.isEmpty()) return;
    const int next = qBound(0, index, m_steps.size() - 1);
    if (next == m_current) return;
    m_current = next;
    emit stepChanged(m_current);
    update();
}

void ElTour::start(QWidget* host) {
    if (m_steps.isEmpty()) return;
    m_hostWindow = host != nullptr ? host->window() : nullptr;
    m_current = 0;
    m_active = true;
    showHostOverlay(this, host);
    m_isOpen = true;
    ElOverlayManager::instance().registerOverlay(this);
    emit stepChanged(m_current);
    update();
}

void ElTour::next() {
    if (m_steps.isEmpty()) return;
    if (m_current >= m_steps.size() - 1) {
        finish();
        return;
    }
    setCurrent(m_current + 1);
}

void ElTour::prev() {
    if (m_current > 0) setCurrent(m_current - 1);
}

void ElTour::stop() {
    if (!m_active) return;
    m_active = false;
    closeOverlay();
    emit stopped();
}

void ElTour::finish() {
    if (!m_active) return;
    m_active = false;
    closeOverlay();
    emit finished();
}

QRectF ElTour::targetLocalRect() const {
    if (m_current < 0 || m_current >= m_steps.size()) return QRectF();
    QWidget* target = m_steps.at(m_current).target.data();
    if (target == nullptr) return QRectF();
    const QPoint origin = mapToGlobal(QPoint(0, 0));
    const QPoint topLeft = target->mapToGlobal(QPoint(0, 0)) - origin;
    return QRectF(topLeft, target->size());
}

int ElTour::cardHeight(double width) const {
    if (m_current < 0 || m_current >= m_steps.size()) return 0;
    const Step& step = m_steps.at(m_current);
    const ElThickness pad = tokenThickness(QStringLiteral("ElTourPadding"));
    const QFont titleFont = makePixelFont(scalar(this, QStringLiteral("ElTourTitleFontSize")),
                                          600);
    const QFont bodyFont = makePixelFont(scalar(this, QStringLiteral("ElTourBodyFontSize")));
    const QFontMetricsF tf(titleFont), bf(bodyFont);
    double h = pad.top + pad.bottom + tf.height();
    if (!step.description.isEmpty()) {
        h += 6 + bf.boundingRect(QRectF(0, 0, qMax(40.0, width - pad.left - pad.right), 1000),
                                 Qt::TextWordWrap, step.description).height();
    }
    h += 14 + scalar(this, QStringLiteral("ElButtonHeightSmall"));
    return qRound(h);
}

QRectF ElTour::cardRect() const {
    const double cardW = scalar(this, QStringLiteral("ElTourCardWidth"));
    const double cardH = cardHeight(cardW);
    const QRectF target = targetLocalRect();
    const int offset = qRound(scalar(this, QStringLiteral("ElTourOffset")));
    if (target.isValid() && m_current >= 0 && m_current < m_steps.size()) {
        const ElOverlayPosition pos = computeOverlayPosition(
            target.toRect(), QSize(qRound(cardW), cardH), m_steps.at(m_current).placement,
            offset, QRect(0, 0, width(), height()));
        return QRectF(pos.x, pos.y, cardW, cardH);
    }
    return QRectF((width() - cardW) / 2.0, (height() - cardH) / 2.0, cardW, cardH);
}

QRectF ElTour::prevButtonRect() const {
    const QRectF card = cardRect();
    const ElThickness pad = tokenThickness(QStringLiteral("ElTourPadding"));
    const double btnH = scalar(this, QStringLiteral("ElButtonHeightSmall"));
    const ElThickness btnPad = tokenThickness(QStringLiteral("ElButtonPaddingSmall"));
    const QFontMetricsF fm(makePixelFont(tokenNumber(QStringLiteral("ElFontSizeSmall"))));
    const double nextW = qMax(64.0, fm.horizontalAdvance(QStringLiteral("下一步")) + btnPad.left + btnPad.right + 16);
    const double prevW = qMax(64.0, fm.horizontalAdvance(QStringLiteral("上一步")) + btnPad.left + btnPad.right + 16);
    const double prevX = card.right() - pad.right - nextW - scalar(this, QStringLiteral("ElTourButtonGap")) - prevW;
    return QRectF(prevX, card.bottom() - pad.bottom - btnH, prevW, btnH);
}

QRectF ElTour::nextButtonRect() const {
    const QRectF card = cardRect();
    const ElThickness pad = tokenThickness(QStringLiteral("ElTourPadding"));
    const double btnH = scalar(this, QStringLiteral("ElButtonHeightSmall"));
    const ElThickness btnPad = tokenThickness(QStringLiteral("ElButtonPaddingSmall"));
    const QFontMetricsF fm(makePixelFont(tokenNumber(QStringLiteral("ElFontSizeSmall"))));
    const double nextW = qMax(64.0, fm.horizontalAdvance(QStringLiteral("下一步")) + btnPad.left + btnPad.right + 16);
    return QRectF(card.right() - pad.right - nextW, card.bottom() - pad.bottom - btnH, nextW, btnH);
}

QSize ElTour::sizeHint() const {
    return QSize(qRound(scalar(this, QStringLiteral("ElTourCardWidth"))), 200);
}

void ElTour::paintContent(QPainter* painter) {
    if (m_steps.isEmpty()) return;
    const QRectF full(0, 0, width(), height());
    const QRectF target = targetLocalRect();
    QPainterPath mask;
    mask.setFillRule(Qt::OddEvenFill);
    mask.addRect(full);
    if (target.isValid()) mask.addRoundedRect(target, tokenNumber(QStringLiteral("ElCornerRadiusBase")),
                                              tokenNumber(QStringLiteral("ElCornerRadiusBase")));
    painter->fillPath(mask, color(QStringLiteral("Overlay")).toQColor());
    if (target.isValid()) {
        QPen pen(color(QStringLiteral("Primary")).toQColor());
        pen.setWidthF(2.0);
        painter->setPen(pen);
        painter->setBrush(Qt::NoBrush);
        painter->drawRoundedRect(target, tokenNumber(QStringLiteral("ElCornerRadiusBase")),
                                 tokenNumber(QStringLiteral("ElCornerRadiusBase")));
    }
    const QRectF card = cardRect();
    const double radius = scalar(this, QStringLiteral("ElTourRadius"));
    paintSurface(painter, card, color(QStringLiteral("BgOverlay")), color(QStringLiteral("BorderLight")),
                 tokenThickness(QStringLiteral("ElPopupBorderWidth")).left, radius,
                 tokenShadow(QStringLiteral("ElPopupShadow")),
                 tokenNumber(QStringLiteral("ElHighlightSubtleOpacity")));
    const ElThickness pad = tokenThickness(QStringLiteral("ElTourPadding"));
    const Step& step = m_steps.at(m_current);
    const QFont titleFont = makePixelFont(scalar(this, QStringLiteral("ElTourTitleFontSize")),
                                          600);
    const QFont bodyFont = makePixelFont(scalar(this, QStringLiteral("ElTourBodyFontSize")));
    const double titleH = QFontMetricsF(titleFont).height();
    drawText(painter, QRectF(card.left() + pad.left, card.top() + pad.top,
                             qMax(0.0, card.width() - pad.left - pad.right - 44), titleH),
             step.title, titleFont, color(QStringLiteral("TextPrimary")),
             int(Qt::AlignLeft | Qt::AlignVCenter), true);
    drawText(painter, QRectF(card.right() - pad.right - 40, card.top() + pad.top, 40, titleH),
             QStringLiteral("%1/%2").arg(m_current + 1).arg(m_steps.size()),
             bodyFont, color(QStringLiteral("TextPlaceholder")), int(Qt::AlignRight | Qt::AlignVCenter));
    double y = card.top() + pad.top + titleH + 6;
    if (!step.description.isEmpty()) {
        const QFontMetricsF bf(bodyFont);
        const double descH = bf.boundingRect(QRectF(0, 0, qMax(40.0, card.width() - pad.left - pad.right), 1000),
                                             Qt::TextWordWrap, step.description).height();
        drawText(painter, QRectF(card.left() + pad.left, y, qMax(0.0, card.width() - pad.left - pad.right), descH),
                 step.description, bodyFont, color(QStringLiteral("TextSecondary")),
                 int(Qt::AlignLeft | Qt::AlignTop | Qt::TextWordWrap), false);
        y += descH;
    }
    const QFont btnFont = makePixelFont(tokenNumber(QStringLiteral("ElFontSizeSmall")));
    const double btnH = scalar(this, QStringLiteral("ElButtonHeightSmall"));
    const double btnRadius = tokenNumber(QStringLiteral("ElButtonRadius"));
    if (m_current > 0) {
        const QRectF prev = prevButtonRect();
        paintBox(painter, prev, m_hoverButton == 1 ? color(QStringLiteral("FillLight")) : color(QStringLiteral("BgBase")),
                 color(QStringLiteral("Border")), tokenThickness(QStringLiteral("ElButtonBorderWidth")).left, btnRadius);
        drawText(painter, prev, QStringLiteral("上一步"), btnFont, color(QStringLiteral("TextRegular")),
                 int(Qt::AlignCenter));
    }
    const QRectF next = nextButtonRect();
    paintSurface(painter, next, color(QStringLiteral("Primary")), color(QStringLiteral("Primary")),
                 tokenThickness(QStringLiteral("ElButtonBorderWidth")).left, btnRadius,
                 tokenShadow(QStringLiteral("ElButtonShadow")), 0.0);
    drawText(painter, next, m_current >= m_steps.size() - 1 ? QStringLiteral("完成") : QStringLiteral("下一步"),
             btnFont, color(QStringLiteral("White")), int(Qt::AlignCenter));
    Q_UNUSED(btnH); Q_UNUSED(y);
}

void ElTour::mouseMoveEvent(QMouseEvent* event) {
    int hover = 0;
    if (nextButtonRect().contains(event->position())) hover = 2;
    else if (m_current > 0 && prevButtonRect().contains(event->position())) hover = 1;
    if (hover != m_hoverButton) {
        m_hoverButton = hover;
        setCursor(hover != 0 ? Qt::PointingHandCursor : Qt::ArrowCursor);
        update();
    }
    ElOverlay::mouseMoveEvent(event);
}

void ElTour::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        if (nextButtonRect().contains(event->position())) {
            next();
            event->accept();
            return;
        }
        if (m_current > 0 && prevButtonRect().contains(event->position())) {
            prev();
            event->accept();
            return;
        }
    }
    ElOverlay::mouseReleaseEvent(event);
}

void ElTour::keyPressEvent(QKeyEvent* event) {
    if (event->key() == Qt::Key_Escape) {
        stop();
        event->accept();
        return;
    }
    if (event->key() == Qt::Key_Right || event->key() == Qt::Key_Return || event->key() == Qt::Key_Enter) {
        next();
        event->accept();
        return;
    }
    if (event->key() == Qt::Key_Left) {
        prev();
        event->accept();
        return;
    }
    ElOverlay::keyPressEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElWizard
// ═══════════════════════════════════════════════════════════════════════════
ElWizard::ElWizard(QWidget* parent) : ElWidget(parent) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Preferred);
    setMouseTracking(true);
    m_prevText = localeText(QStringLiteral("el.step.prev"), QStringLiteral("上一步"));
    m_nextText = localeText(QStringLiteral("el.step.next"), QStringLiteral("下一步"));
    m_finishText = localeText(QStringLiteral("el.step.finish"), QStringLiteral("完成"));
}

int ElWizard::addStep(const QString& title, QWidget* pageWidget, const QString& description) {
    Step step;
    step.title = title;
    step.description = description;
    step.page = pageWidget;
    if (pageWidget != nullptr) {
        pageWidget->setParent(this);
        pageWidget->hide();
    }
    m_steps.append(step);
    if (m_current == 0) syncPages();
    updateGeometry();
    update();
    return m_steps.size() - 1;
}

void ElWizard::setCurrent(int index) {
    if (m_steps.isEmpty()) return;
    const int next = qBound(0, index, m_steps.size() - 1);
    if (next == m_current) return;
    m_current = next;
    syncPages();
    emit currentChanged(m_current);
    update();
}

void ElWizard::next() {
    if (m_steps.isEmpty()) return;
    if (m_current >= m_steps.size() - 1) {
        finish();
        return;
    }
    setCurrent(m_current + 1);
}

void ElWizard::prev() {
    if (m_current > 0) setCurrent(m_current - 1);
}

void ElWizard::finish() {
    emit finished();
}

double ElWizard::headerHeight() const {
    const ElThickness pad = tokenThickness(QStringLiteral("ElWizardHeaderPadding"));
    return pad.top + pad.bottom + qMax(scalar(this, QStringLiteral("ElStepsIconSize")), 32.0);
}

double ElWizard::footerHeight() const {
    const ElThickness pad = tokenThickness(QStringLiteral("ElWizardFooterPadding"));
    return pad.top + pad.bottom + scalar(this, QStringLiteral("ElButtonHeightDefault"));
}

QRectF ElWizard::contentRect() const {
    const ElThickness margin = tokenThickness(QStringLiteral("ElWizardContentMargin"));
    const double top = headerHeight() + tokenThickness(QStringLiteral("ElWizardDividerThickness")).bottom;
    const double bottom = height() - footerHeight() - tokenThickness(QStringLiteral("ElWizardFooterDividerThickness")).bottom;
    return QRectF(margin.left, top + margin.top, qMax(0.0, width() - margin.left - margin.right),
                  qMax(0.0, bottom - top - margin.top - margin.bottom));
}

QRectF ElWizard::prevRect() const {
    const ElThickness pad = tokenThickness(QStringLiteral("ElWizardFooterPadding"));
    const double btnH = scalar(this, QStringLiteral("ElButtonHeightDefault"));
    const ElThickness btnPad = tokenThickness(QStringLiteral("ElButtonPaddingDefault"));
    const QFontMetricsF fm(makePixelFont(tokenNumber(QStringLiteral("ElFontSizeBase"))));
    const double nextW = qMax(76.0, fm.horizontalAdvance(m_nextText) + btnPad.left + btnPad.right + 20);
    const double prevW = qMax(76.0, fm.horizontalAdvance(m_prevText) + btnPad.left + btnPad.right + 20);
    const double nextX = width() - pad.right - nextW;
    const double prevX = nextX - tokenThickness(QStringLiteral("ElWizardPrevMargin")).left - prevW;
    return QRectF(prevX, height() - footerHeight() + pad.top, prevW, btnH);
}

QRectF ElWizard::nextRect() const {
    const ElThickness pad = tokenThickness(QStringLiteral("ElWizardFooterPadding"));
    const double btnH = scalar(this, QStringLiteral("ElButtonHeightDefault"));
    const ElThickness btnPad = tokenThickness(QStringLiteral("ElButtonPaddingDefault"));
    const QFontMetricsF fm(makePixelFont(tokenNumber(QStringLiteral("ElFontSizeBase"))));
    const QString label = m_current >= m_steps.size() - 1 ? m_finishText : m_nextText;
    const double nextW = qMax(76.0, fm.horizontalAdvance(label) + btnPad.left + btnPad.right + 20);
    return QRectF(width() - pad.right - nextW, height() - footerHeight() + pad.top, nextW, btnH);
}

QList<QRectF> ElWizard::stepRects() const {
    QList<QRectF> rects;
    if (m_steps.isEmpty()) return rects;
    const ElThickness pad = tokenThickness(QStringLiteral("ElWizardHeaderPadding"));
    const double innerW = qMax(0.0, width() - pad.left - pad.right);
    const double slot = innerW / m_steps.size();
    for (int i = 0; i < m_steps.size(); ++i) {
        rects.append(QRectF(pad.left + i * slot, pad.top, slot, headerHeight() - pad.top - pad.bottom));
    }
    return rects;
}

void ElWizard::syncPages() {
    for (int i = 0; i < m_steps.size(); ++i) {
        QWidget* page = m_steps.at(i).page.data();
        if (page == nullptr) continue;
        if (i == m_current) {
            page->setGeometry(contentRect().toRect());
            page->show();
        } else {
            page->hide();
        }
    }
}

QSize ElWizard::sizeHint() const {
    return QSize(540, 340);
}

void ElWizard::paintContent(QPainter* painter) {
    const QRectF rect(0, 0, width(), height());
    paintSurface(painter, rect.adjusted(0.5, 0.5, -0.5, -0.5), color(QStringLiteral("BgBase")),
                 color(QStringLiteral("BorderLighter")), tokenThickness(QStringLiteral("ElInputBorderWidth")).left,
                 tokenNumber(QStringLiteral("ElCornerRadiusBase")),
                 tokenShadow(QStringLiteral("ElCardShadow")),
                 tokenNumber(QStringLiteral("ElHighlightSubtleOpacity")));
    const ElThickness pad = tokenThickness(QStringLiteral("ElWizardHeaderPadding"));
    const double circle = scalar(this, QStringLiteral("ElStepsIconSize"));
    const double radius = circle / 2.0;
    const QList<QRectF> stepSlots = stepRects();
    const QFont titleFont = makePixelFont(tokenNumber(QStringLiteral("ElFontSizeSmall")));
    const QFont titleActiveFont = makePixelFont(tokenNumber(QStringLiteral("ElFontSizeSmall")), QFont::DemiBold);
    const double centerY = pad.top + (headerHeight() - pad.top - pad.bottom) / 2.0;
    for (int i = 0; i < stepSlots.size(); ++i) {
        const QRectF slot = stepSlots.at(i);
        const QPointF center(slot.left() + radius + 4, centerY);
        if (i < stepSlots.size() - 1) {
            const QPointF nextCenter(stepSlots.at(i + 1).left() + radius + 4, centerY);
            const ElColor lineColor = i < m_current ? color(QStringLiteral("Primary")) : color(QStringLiteral("BorderLighter"));
            const double lineY = center.y() - tokenThickness(QStringLiteral("ElInputBorderWidth")).left / 2.0;
            painter->fillRect(QRectF(center.x() + radius + 8, lineY,
                                     qMax(0.0, nextCenter.x() - radius - 8 - center.x() - radius - 8), 1.5),
                              lineColor.toQColor());
        }
        const bool done = i < m_current;
        const bool active = i == m_current;
        const ElColor accent = done || active ? color(QStringLiteral("Primary")) : color(QStringLiteral("Border"));
        paintBox(painter, QRectF(center.x() - radius, center.y() - radius, circle, circle),
                 active ? color(QStringLiteral("Primary")) : (done ? color(QStringLiteral("PrimaryLight9")) : color(QStringLiteral("BgBase"))),
                 accent, tokenThickness(QStringLiteral("ElInputBorderWidth")).left, radius);
        if (done) {
            ElIcons::paint(painter, QRectF(center.x() - radius + 7, center.y() - radius + 7, circle - 14, circle - 14),
                           QStringLiteral("check"), color(QStringLiteral("Primary")));
        } else {
            drawText(painter, QRectF(center.x() - radius, center.y() - radius, circle, circle),
                     QString::number(i + 1), makePixelFont(tokenNumber(QStringLiteral("ElFontSizeSmall")), QFont::DemiBold),
                     active ? color(QStringLiteral("White")) : color(QStringLiteral("TextPlaceholder")),
                     int(Qt::AlignCenter));
        }
        drawText(painter, QRectF(center.x() + radius + 8, center.y() - 10,
                                 qMax(0.0, slot.right() - (center.x() + radius + 8) - 8), 20),
                 m_steps.at(i).title, active ? titleActiveFont : titleFont,
                 active ? color(QStringLiteral("TextPrimary"))
                        : (done ? color(QStringLiteral("TextRegular")) : color(QStringLiteral("TextSecondary"))),
                 int(Qt::AlignLeft | Qt::AlignVCenter), true);
    }
    const double divY = headerHeight();
    painter->fillRect(QRectF(0, divY, width(), qMax(1.0, tokenThickness(QStringLiteral("ElWizardDividerThickness")).bottom)),
                      color(QStringLiteral("BorderLighter")).toQColor());
    const double fDivY = height() - footerHeight() - tokenThickness(QStringLiteral("ElWizardFooterDividerThickness")).bottom;
    painter->fillRect(QRectF(0, fDivY, width(), qMax(1.0, tokenThickness(QStringLiteral("ElWizardFooterDividerThickness")).bottom)),
                      color(QStringLiteral("BorderLighter")).toQColor());
    if (!m_steps.isEmpty()) {
        const Step& step = m_steps.at(m_current);
        if (step.page.isNull() && !step.description.isEmpty()) {
            drawText(painter, contentRect(), step.description, makePixelFont(tokenNumber(QStringLiteral("ElFontSizeBase"))),
                     color(QStringLiteral("TextRegular")), int(Qt::AlignLeft | Qt::AlignTop | Qt::TextWordWrap), false);
        }
    }
    const QFont btnFont = makePixelFont(tokenNumber(QStringLiteral("ElFontSizeBase")));
    const double btnRadius = tokenNumber(QStringLiteral("ElButtonRadius"));
    const double borderW = tokenThickness(QStringLiteral("ElButtonBorderWidth")).left;
    if (m_current > 0) {
        const QRectF prev = prevRect();
        paintBox(painter, prev, m_hoverButton == 1 ? color(QStringLiteral("FillLight")) : color(QStringLiteral("BgBase")),
                 color(QStringLiteral("Border")), borderW, btnRadius);
        drawText(painter, prev, m_prevText, btnFont, color(QStringLiteral("TextRegular")), int(Qt::AlignCenter));
    }
    const QRectF next = nextRect();
    paintSurface(painter, next, m_hoverButton == 2 ? color(QStringLiteral("PrimaryLight3")) : color(QStringLiteral("Primary")),
                 color(QStringLiteral("Primary")), borderW, btnRadius,
                 tokenShadow(QStringLiteral("ElButtonShadow")), 0.0);
    drawText(painter, next, m_current >= m_steps.size() - 1 ? m_finishText : m_nextText, btnFont,
             color(QStringLiteral("White")), int(Qt::AlignCenter));
}

void ElWizard::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    syncPages();
}

void ElWizard::mouseMoveEvent(QMouseEvent* event) {
    int hover = 0;
    if (nextRect().contains(event->position())) hover = 2;
    else if (m_current > 0 && prevRect().contains(event->position())) hover = 1;
    if (hover != m_hoverButton) {
        m_hoverButton = hover;
        setCursor(hover != 0 ? Qt::PointingHandCursor : Qt::ArrowCursor);
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void ElWizard::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        if (nextRect().contains(event->position())) {
            next();
            event->accept();
            return;
        }
        if (m_current > 0 && prevRect().contains(event->position())) {
            prev();
            event->accept();
            return;
        }
        const QList<QRectF> stepSlots = stepRects();
        for (int i = 0; i < stepSlots.size(); ++i) {
            if (stepSlots.at(i).contains(event->position())) {
                setCurrent(i);
                event->accept();
                return;
            }
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElCommandPalette
// ═══════════════════════════════════════════════════════════════════════════
ElCommandPalette::ElCommandPalette(QWidget* parent) : ElOverlay(parent) {
    setShowArrow(false);
    setMouseTracking(true);
    m_placeholder = localeText(QStringLiteral("el.ai.command.placeholder"), QStringLiteral("搜索命令…"));
    m_filterEdit = new QLineEdit(this);
    m_filterEdit->installEventFilter(this);
    connect(m_filterEdit, &QLineEdit::textChanged, this, [this](const QString& text) { setFilterText(text); });
    connect(ElTheme::notifier(), &ElThemeNotifier::changed, this, [this]() {
        applyInputStyle();
        update();
    });
    applyInputStyle();
}

void ElCommandPalette::applyInputStyle() {
    if (m_filterEdit == nullptr) return;
    const QString bg = color(QStringLiteral("FillLight")).toHex();
    const QString fg = color(QStringLiteral("TextPrimary")).toHex();
    const QString border = color(QStringLiteral("Border")).toHex();
    const double radius = scalar(this, QStringLiteral("ElCommandPaletteRadius"));
    m_filterEdit->setStyleSheet(QStringLiteral(
        "QLineEdit { background-color: %1; color: %2; border: 1px solid %3; border-radius: %4px; padding: 0 10px; }"
        "QLineEdit { selection-background-color: %5; }")
        .arg(bg, fg, border).arg(radius).arg(color(QStringLiteral("PrimaryLight7")).toHex()));
    m_filterEdit->setFont(makeFont(QStringLiteral("ElFontSizeBase")));
    m_filterEdit->setPlaceholderText(m_placeholder);
}

ElCommandPalette::~ElCommandPalette() = default;

void ElCommandPalette::setPlaceholder(const QString& text) {
    m_placeholder = text;
    if (m_filterEdit != nullptr) m_filterEdit->setPlaceholderText(text);
}

int ElCommandPalette::addCommand(const QString& title, const QString& subtitle, const QString& category,
                                 const QString& shortcut, const QStringList& keywords) {
    ElCommandPaletteItem item(title, subtitle, category, shortcut, keywords);
    item.id = QStringLiteral("cmd-%1").arg(m_items.size() + 1);
    return addItem(item);
}

int ElCommandPalette::addItem(const ElCommandPaletteItem& item) {
    ElCommandPaletteItem copy = item;
    if (copy.id.isEmpty()) copy.id = QStringLiteral("cmd-%1").arg(m_items.size() + 1);
    m_items.append(copy);
    update();
    return m_items.size() - 1;
}

void ElCommandPalette::setItems(const QList<ElCommandPaletteItem>& items) {
    m_items = items;
    for (int i = 0; i < m_items.size(); ++i) {
        if (m_items.at(i).id.isEmpty()) m_items[i].id = QStringLiteral("cmd-%1").arg(i + 1);
    }
    m_selected = 0;
    update();
}

QList<ElCommandPaletteItem> ElCommandPalette::visibleCommands() const {
    if (m_filter.trimmed().isEmpty()) return m_items;
    const QString needle = m_filter.trimmed();
    QList<ElCommandPaletteItem> result;
    for (const ElCommandPaletteItem& item : m_items) {
        const bool hit = item.title.contains(needle, Qt::CaseInsensitive)
                      || item.subtitle.contains(needle, Qt::CaseInsensitive)
                      || item.category.contains(needle, Qt::CaseInsensitive)
                      || item.keywords.join(QLatin1Char(' ')).contains(needle, Qt::CaseInsensitive);
        if (hit) result.append(item);
    }
    return result;
}

void ElCommandPalette::setFilterText(const QString& text) {
    m_filter = text;
    if (m_filterEdit != nullptr && m_filterEdit->text() != text) {
        const QSignalBlocker blocker(m_filterEdit);
        m_filterEdit->setText(text);
    }
    m_selected = 0;
    update();
}

QRectF ElCommandPalette::panelRect() const {
    const double w = qMin(560.0, qMax(240.0, width() - 32.0));
    const double h = qMin(440.0, qMax(180.0, height() - 96.0));
    return QRectF((width() - w) / 2.0, 56, w, h);
}

QRectF ElCommandPalette::inputRect() const {
    const QRectF panel = panelRect();
    const ElThickness pad = tokenThickness(QStringLiteral("ElCommandPalettePadding"));
    return QRectF(panel.left() + pad.left, panel.top() + pad.top,
                  qMax(0.0, panel.width() - pad.left - pad.right), 36);
}

void ElCommandPalette::syncInput() {
    if (m_filterEdit != nullptr) m_filterEdit->setGeometry(inputRect().toRect());
}

QList<ElCommandPalette::Row> ElCommandPalette::rows() const {
    QList<Row> result;
    const QRectF panel = panelRect();
    const ElThickness pad = tokenThickness(QStringLiteral("ElCommandPalettePadding"));
    const ElThickness itemPad = tokenThickness(QStringLiteral("ElCommandPaletteItemPadding"));
    const ElThickness groupPad = tokenThickness(QStringLiteral("ElCommandPaletteGroupPadding"));
    const double groupFontSize = scalar(this, QStringLiteral("ElCommandPaletteGroupFontSize"));
    const QFont titleFont = makePixelFont(tokenNumber(QStringLiteral("ElFontSizeBase")));
    const double itemH = QFontMetricsF(titleFont).height() + 4 + itemPad.top + itemPad.bottom + 4;
    const double groupH = QFontMetricsF(makePixelFont(groupFontSize)).height() + groupPad.top + groupPad.bottom;
    const QList<ElCommandPaletteItem> visible = visibleCommands();
    double y = inputRect().bottom() + tokenThickness(QStringLiteral("ElCommandPaletteListMargin")).top;
    QString lastCategory;
    for (int i = 0; i < visible.size(); ++i) {
        const ElCommandPaletteItem& item = visible.at(i);
        if (!item.category.isEmpty() && item.category != lastCategory) {
            Row header;
            header.header = true;
            header.category = item.category;
            header.rect = QRectF(panel.left() + pad.left, y, qMax(0.0, panel.width() - pad.left - pad.right), groupH);
            result.append(header);
            y += groupH;
            lastCategory = item.category;
        }
        if (y + itemH > panel.bottom() - pad.bottom) break;
        Row row;
        row.itemIndex = i;
        row.rect = QRectF(panel.left() + pad.left, y, qMax(0.0, panel.width() - pad.left - pad.right), itemH);
        result.append(row);
        y += itemH;
    }
    return result;
}

int ElCommandPalette::rowAt(const QPointF& pos) const {
    const QList<Row> list = rows();
    for (const Row& row : list) {
        if (!row.header && row.rect.contains(pos)) return row.itemIndex;
    }
    return -1;
}

void ElCommandPalette::activate(int visibleIndex) {
    const QList<ElCommandPaletteItem> visible = visibleCommands();
    if (visibleIndex < 0 || visibleIndex >= visible.size()) return;
    const ElCommandPaletteItem item = visible.at(visibleIndex);
    emit executed(ElCommandPaletteExecutedEventArgs(item));
    closeOverlay();
}

void ElCommandPalette::open(QWidget* host) {
    m_host = host;
    if (m_isOpen) { raise(); return; }
    showHostOverlay(this, host);
    syncInput();
    m_isOpen = true;
    ElOverlayManager::instance().registerOverlay(this);
    if (m_filterEdit != nullptr) {
        m_filterEdit->show();
        m_filterEdit->setFocus(Qt::PopupFocusReason);
    }
    update();
}

void ElCommandPalette::closePalette() { closeOverlay(); }

void ElCommandPalette::toggle(QWidget* host) {
    if (m_isOpen) closePalette();
    else open(host);
}

QSize ElCommandPalette::sizeHint() const { return QSize(560, 440); }

void ElCommandPalette::paintContent(QPainter* painter) {
    const QRectF full(0, 0, width(), height());
    painter->fillRect(full, color(QStringLiteral("Overlay")).toQColor());
    const QRectF panel = panelRect();
    const double radius = scalar(this, QStringLiteral("ElCommandPaletteRadius"));
    paintSurface(painter, panel, color(QStringLiteral("BgOverlay")), color(QStringLiteral("BorderLight")),
                 tokenThickness(QStringLiteral("ElPopupBorderWidth")).left, radius,
                 tokenShadow(QStringLiteral("ElDialogShadow")),
                 tokenNumber(QStringLiteral("ElHighlightSubtleOpacity")));
    const QList<Row> list = rows();
    const QList<ElCommandPaletteItem> visible = visibleCommands();
    const ElThickness itemPad = tokenThickness(QStringLiteral("ElCommandPaletteItemPadding"));
    const ElThickness groupPad = tokenThickness(QStringLiteral("ElCommandPaletteGroupPadding"));
    const QFont titleFont = makePixelFont(tokenNumber(QStringLiteral("ElFontSizeBase")));
    const QFont subFont = makePixelFont(tokenNumber(QStringLiteral("ElFontSizeSmall")));
    const QFont groupFont = makePixelFont(scalar(this, QStringLiteral("ElCommandPaletteGroupFontSize")),
                                          qRound(scalar(this, QStringLiteral("ElCommandPaletteGroupFontWeight"))));
    const QFontMetricsF tfm(titleFont), sfm(subFont);
    for (const Row& row : list) {
        if (row.header) {
            drawText(painter, row.rect.adjusted(groupPad.left, 0, -groupPad.right, 0), row.category, groupFont,
                     color(QStringLiteral("TextPlaceholder")), int(Qt::AlignLeft | Qt::AlignVCenter), true);
            continue;
        }
        if (row.itemIndex < 0 || row.itemIndex >= visible.size()) continue;
        const ElCommandPaletteItem& item = visible.at(row.itemIndex);
        const bool selected = row.itemIndex == m_selected || row.itemIndex == m_hoverRow;
        if (selected) {
            paintBox(painter, row.rect, color(QStringLiteral("PrimaryLight9")), kTransparent, 0,
                     tokenNumber(QStringLiteral("ElCornerRadiusSmall")));
        }
        double rightReserve = 0;
        if (!item.shortcut.isEmpty()) {
            const double sw = sfm.horizontalAdvance(item.shortcut) + 12;
            const QRectF badge(row.rect.right() - sw - 4, row.rect.top() + (row.rect.height() - 20) / 2.0, sw, 20);
            paintBox(painter, badge, color(QStringLiteral("FillLight")), color(QStringLiteral("BorderLighter")),
                     tokenThickness(QStringLiteral("ElPopupBorderWidth")).left, 4);
            drawText(painter, badge, item.shortcut, subFont, color(QStringLiteral("TextSecondary")),
                     int(Qt::AlignCenter));
            rightReserve = sw + 12;
        }
        const QRectF textRect = row.rect.adjusted(itemPad.left, 0, -itemPad.right - rightReserve, 0);
        if (item.subtitle.isEmpty()) {
            drawText(painter, textRect, item.title, titleFont,
                     selected ? color(QStringLiteral("Primary")) : color(QStringLiteral("TextPrimary")),
                     int(Qt::AlignLeft | Qt::AlignVCenter), true);
        } else {
            const double titleH = tfm.height();
            const double subH = sfm.height();
            const double totalH = titleH + subH + 2;
            const double top = row.rect.top() + (row.rect.height() - totalH) / 2.0;
            drawText(painter, QRectF(textRect.left(), top, textRect.width(), titleH), item.title, titleFont,
                     selected ? color(QStringLiteral("Primary")) : color(QStringLiteral("TextPrimary")),
                     int(Qt::AlignLeft | Qt::AlignVCenter), true);
            drawText(painter, QRectF(textRect.left(), top + titleH + 2, textRect.width(), subH),
                     item.subtitle, subFont, color(QStringLiteral("TextSecondary")),
                     int(Qt::AlignLeft | Qt::AlignVCenter), true);
        }
    }
    if (visible.isEmpty()) {
        const ElThickness emptyPad = tokenThickness(QStringLiteral("ElCommandPaletteEmptyPadding"));
        const QFont emptyFont = makePixelFont(scalar(this, QStringLiteral("ElCommandPaletteEmptyFontSize")));
        drawText(painter, panel.adjusted(emptyPad.left, emptyPad.top, -emptyPad.right, -emptyPad.bottom),
                 localeText(QStringLiteral("el.common.noData"), QStringLiteral("无数据")),
                 emptyFont, color(QStringLiteral("TextPlaceholder")), int(Qt::AlignCenter));
    }
}

void ElCommandPalette::mouseMoveEvent(QMouseEvent* event) {
    const int hover = rowAt(event->position());
    if (hover != m_hoverRow) {
        m_hoverRow = hover;
        setCursor(hover >= 0 ? Qt::PointingHandCursor : Qt::ArrowCursor);
        update();
    }
    ElOverlay::mouseMoveEvent(event);
}

void ElCommandPalette::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        const QRectF panel = panelRect();
        if (!panel.contains(event->position())) {
            closeOverlay();
            event->accept();
            return;
        }
        const int index = rowAt(event->position());
        if (index >= 0) {
            activate(index);
            event->accept();
            return;
        }
    }
    ElOverlay::mouseReleaseEvent(event);
}

void ElCommandPalette::keyPressEvent(QKeyEvent* event) {
    if (event->key() == Qt::Key_Escape) {
        closeOverlay();
        event->accept();
        return;
    }
    const QList<ElCommandPaletteItem> visible = visibleCommands();
    if (event->key() == Qt::Key_Down) {
        m_selected = qMin(qMax(0, visible.size() - 1), m_selected + 1);
        update();
        event->accept();
        return;
    }
    if (event->key() == Qt::Key_Up) {
        m_selected = qMax(0, m_selected - 1);
        update();
        event->accept();
        return;
    }
    if (event->key() == Qt::Key_Return || event->key() == Qt::Key_Enter) {
        activate(m_selected);
        event->accept();
        return;
    }
    ElOverlay::keyPressEvent(event);
}

bool ElCommandPalette::eventFilter(QObject* watched, QEvent* event) {
    if (watched == m_filterEdit && event->type() == QEvent::KeyPress) {
        auto* key = static_cast<QKeyEvent*>(event);
        if (key->key() == Qt::Key_Down || key->key() == Qt::Key_Up
            || key->key() == Qt::Key_Return || key->key() == Qt::Key_Enter || key->key() == Qt::Key_Escape) {
            keyPressEvent(key);
            return true;
        }
    }
    return ElOverlay::eventFilter(watched, event);
}

} // namespace ElPlus
