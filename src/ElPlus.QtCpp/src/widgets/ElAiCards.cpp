#include "ElPlus/ElAi.h"
#include "ElPlus/ElIcons.h"
#include "ElPlus/ElPainting.h"
#include "ElPlus/ElTheme.h"

#include <QFontMetricsF>
#include <QMouseEvent>
#include <QPainter>
#include <QPainterPath>
#include <QWheelEvent>
#include <algorithm>

namespace ElPlus {

namespace {

const ElColor kTransparent(0, 0, 0, 0);

double scalar(const ElWidget* w, const QString& key) {
    const ElTokenValue value = w->token(key);
    return value.kind == ElTokenKind::Number ? value.number
         : value.kind == ElTokenKind::Thickness ? value.thickness.left : 0.0;
}

ElColor statusDot(const ElWidget* w, const QString& status) {
    const QString s = status.toLower();
    if (s == QLatin1String("running") || s == QLatin1String("process")) return w->color(QStringLiteral("Primary"));
    if (s == QLatin1String("success") || s == QLatin1String("done") || s == QLatin1String("finish")
        || s == QLatin1String("completed") || s == QLatin1String("approved")) return w->color(QStringLiteral("Success"));
    if (s == QLatin1String("error") || s == QLatin1String("failed") || s == QLatin1String("rejected")) return w->color(QStringLiteral("Danger"));
    if (s == QLatin1String("pending") || s == QLatin1String("wait")) return w->color(QStringLiteral("TextPlaceholder"));
    return w->color(QStringLiteral("TextPlaceholder"));
}

QString keyLightBg(const QString& key) {
    return key + QStringLiteral("Light9");
}

QString statusLabel(const QString& status) {
    const QString s = status.toLower();
    if (s == QLatin1String("running") || s == QLatin1String("process")) return QStringLiteral("进行中");
    if (s == QLatin1String("done") || s == QLatin1String("success") || s == QLatin1String("finish")
        || s == QLatin1String("completed")) return QStringLiteral("已完成");
    if (s == QLatin1String("error") || s == QLatin1String("failed")) return QStringLiteral("失败");
    if (s == QLatin1String("pending") || s == QLatin1String("wait")) return QStringLiteral("等待中");
    return status;
}

QString formatBytes(qint64 bytes) {
    if (bytes < 0) return QString();
    if (bytes < 1024) return QStringLiteral("%1 B").arg(bytes);
    if (bytes < 1024 * 1024) return QString::number(bytes / 1024.0, 'f', 1) + QStringLiteral(" KB");
    if (bytes < 1024LL * 1024 * 1024) return QString::number(bytes / (1024.0 * 1024.0), 'f', 1) + QStringLiteral(" MB");
    return QString::number(bytes / (1024.0 * 1024.0 * 1024.0), 'f', 1) + QStringLiteral(" GB");
}

} // namespace

// ═══════════════════════════════════════════════════════════════════════════
// ElDiffView
// ═══════════════════════════════════════════════════════════════════════════
ElDiffView::ElDiffView(QWidget* parent) : ElWidget(parent) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Preferred);
}

void ElDiffView::setDiff(const QStringList& oldLines, const QStringList& newLines) {
    m_diff.clear();
    m_added = 0;
    m_removed = 0;
    const int n = oldLines.size();
    const int m = newLines.size();
    QVector<QVector<int>> dp(n + 1, QVector<int>(m + 1, 0));
    for (int i = n - 1; i >= 0; --i) {
        for (int j = m - 1; j >= 0; --j) {
            dp[i][j] = oldLines.at(i) == newLines.at(j) ? dp[i + 1][j + 1] + 1
                                                         : qMax(dp[i + 1][j], dp[i][j + 1]);
        }
    }
    int i = 0, j = 0;
    int oldNo = 1, newNo = 1;
    while (i < n && j < m) {
        if (oldLines.at(i) == newLines.at(j)) {
            m_diff.append({QLatin1Char(' '), oldNo++, newNo++, oldLines.at(i)});
            ++i;
            ++j;
        } else if (dp[i + 1][j] >= dp[i][j + 1]) {
            m_diff.append({QLatin1Char('-'), oldNo++, -1, oldLines.at(i)});
            ++m_removed;
            ++i;
        } else {
            m_diff.append({QLatin1Char('+'), -1, newNo++, newLines.at(j)});
            ++m_added;
            ++j;
        }
    }
    while (i < n) {
        m_diff.append({QLatin1Char('-'), oldNo++, -1, oldLines.at(i++)});
        ++m_removed;
    }
    while (j < m) {
        m_diff.append({QLatin1Char('+'), -1, newNo++, newLines.at(j++)});
        ++m_added;
    }
    m_scroll = 0;
    updateGeometry();
    update();
}

void ElDiffView::setText(const QString& oldText, const QString& newText) {
    setDiff(oldText.split(QLatin1Char('\n')), newText.split(QLatin1Char('\n')));
}

void ElDiffView::setFilename(const QString& filename) {
    m_filename = filename;
    emit filenameChanged(m_filename);
    update();
}

void ElDiffView::setUnified(bool unified) { m_unified = unified; updateGeometry(); update(); }

QStringList ElDiffView::diffLines() const {
    QStringList result;
    for (const DiffLine& line : m_diff) {
        result.append(QStringLiteral("%1 %2").arg(line.kind).arg(line.text));
    }
    return result;
}

QList<ElDiffView::Row> ElDiffView::buildRows() const {
    QList<Row> rows;
    if (m_unified) {
        for (const DiffLine& line : m_diff) {
            Row row;
            row.left = line;
            row.hasLeft = true;
            rows.append(row);
        }
        return rows;
    }
    int i = 0;
    while (i < m_diff.size()) {
        if (m_diff.at(i).kind == QLatin1Char(' ')) {
            Row row;
            row.left = m_diff.at(i);
            row.right = m_diff.at(i);
            row.hasLeft = row.hasRight = true;
            rows.append(row);
            ++i;
            continue;
        }
        QList<DiffLine> removed, added;
        while (i < m_diff.size() && m_diff.at(i).kind == QLatin1Char('-')) removed.append(m_diff.at(i++));
        while (i < m_diff.size() && m_diff.at(i).kind == QLatin1Char('+')) added.append(m_diff.at(i++));
        const int count = qMax(removed.size(), added.size());
        for (int k = 0; k < count; ++k) {
            Row row;
            if (k < removed.size()) { row.left = removed.at(k); row.hasLeft = true; }
            if (k < added.size()) { row.right = added.at(k); row.hasRight = true; }
            rows.append(row);
        }
        if (removed.isEmpty() && added.isEmpty()) ++i;
    }
    return rows;
}

double ElDiffView::rowHeight() const {
    const QFont font = makePixelFont(scalar(this, QStringLiteral("ElDiffViewLineFontSize")));
    return QFontMetricsF(font).height() + 4.0;
}

QSize ElDiffView::sizeHint() const {
    const int rows = m_unified ? m_diff.size() : qMax(1, buildRows().size());
    const double headerH = QFontMetricsF(makePixelFont(scalar(this, QStringLiteral("ElDiffViewTitleFontSize")))).height() + 16;
    return QSize(440, qRound(qBound(140.0, headerH + rows * rowHeight() + 16, 460.0)));
}

void ElDiffView::paintContent(QPainter* painter) {
    const QRectF rect(0, 0, width(), height());
    const double radius = scalar(this, QStringLiteral("ElDiffViewBlockRadius"));
    paintSurface(painter, rect.adjusted(0.5, 0.5, -0.5, -0.5), color(QStringLiteral("BgBase")),
                 color(QStringLiteral("BorderLighter")),
                 tokenThickness(QStringLiteral("ElDiffViewBlockBorderWidth")).left, radius,
                 tokenShadow(QStringLiteral("ElCardShadow")),
                 tokenNumber(QStringLiteral("ElHighlightSubtleOpacity")));
    const ElThickness hPad = tokenThickness(QStringLiteral("ElDiffViewHeaderPadding"));
    const QFont titleFont = makePixelFont(scalar(this, QStringLiteral("ElDiffViewTitleFontSize")),
                                          qRound(scalar(this, QStringLiteral("ElDiffViewTitleFontWeight"))));
    const QFont small = makePixelFont(scalar(this, QStringLiteral("ElDiffViewSummaryFontSize")));
    const double headerH = qMax(QFontMetricsF(titleFont).height(), QFontMetricsF(small).height()) + hPad.top + hPad.bottom;
    const QRectF header(0, 0, width(), headerH);
    painter->fillRect(header, color(QStringLiteral("FillLight")).toQColor());
    painter->fillRect(QRectF(0, headerH - 1, width(), 1), color(QStringLiteral("BorderLighter")).toQColor());
    const double titleH = QFontMetricsF(titleFont).height();
    drawText(painter, QRectF(hPad.left, hPad.top, qMax(0.0, width() - hPad.left - hPad.right - 140), titleH),
             m_filename.isEmpty() ? QStringLiteral("diff") : m_filename, titleFont, color(QStringLiteral("TextPrimary")),
             int(Qt::AlignLeft | Qt::AlignVCenter), true);
    const QString addedText = QStringLiteral("+%1").arg(m_added);
    const QString removedText = QStringLiteral("-%1").arg(m_removed);
    const QFontMetricsF sfm(small);
    const double removedW = sfm.horizontalAdvance(removedText);
    const double addedW = sfm.horizontalAdvance(addedText);
    const double right = width() - hPad.right;
    drawText(painter, QRectF(right - removedW, hPad.top, removedW, titleH), removedText, small,
             color(QStringLiteral("Danger")), int(Qt::AlignRight | Qt::AlignVCenter));
    drawText(painter, QRectF(right - removedW - tokenThickness(QStringLiteral("ElDiffViewSummaryGap")).left - addedW,
                             hPad.top, addedW, titleH), addedText, small, color(QStringLiteral("Success")),
             int(Qt::AlignRight | Qt::AlignVCenter));
    const QRectF body(0, headerH, width(), qMax(0.0, height() - headerH));
    const QList<Row> rows = buildRows();
    const double rh = rowHeight();
    const double maxScroll = qMax(0.0, rows.size() * rh - body.height());
    m_scroll = qBound(0.0, m_scroll, maxScroll);
    const QFont lineFont = makePixelFont(scalar(this, QStringLiteral("ElDiffViewLineFontSize")));
    const double prefixW = scalar(this, QStringLiteral("ElDiffViewPrefixWidth"));
    const double noW = 28.0;
    painter->save();
    painter->setClipRect(body);
    painter->translate(0, -m_scroll);
    auto drawLine = [&](const DiffLine& line, double x, double y, double widthHalf) {
        const bool add = line.kind == QLatin1Char('+');
        const bool del = line.kind == QLatin1Char('-');
        if (add) {
            painter->fillRect(QRectF(x, y, widthHalf, rh), color(QStringLiteral("SuccessLight9")).toQColor());
        } else if (del) {
            painter->fillRect(QRectF(x, y, widthHalf, rh), color(QStringLiteral("DangerLight9")).toQColor());
        }
        const ElColor fg = add ? color(QStringLiteral("Success"))
                         : del ? color(QStringLiteral("Danger")) : color(QStringLiteral("TextRegular"));
        double cx = x + 4;
        drawText(painter, QRectF(cx, y, noW, rh), line.oldNo > 0 ? QString::number(line.oldNo) : QString(),
                 lineFont, color(QStringLiteral("TextPlaceholder")), int(Qt::AlignRight | Qt::AlignVCenter));
        cx += noW + 4;
        drawText(painter, QRectF(cx, y, noW, rh), line.newNo > 0 ? QString::number(line.newNo) : QString(),
                 lineFont, color(QStringLiteral("TextPlaceholder")), int(Qt::AlignRight | Qt::AlignVCenter));
        cx += noW + 4;
        drawText(painter, QRectF(cx, y, prefixW, rh), QString(line.kind),
                 lineFont, fg, int(Qt::AlignCenter));
        cx += prefixW;
        drawText(painter, QRectF(cx, y, qMax(0.0, x + widthHalf - cx - 6), rh), line.text, lineFont, fg,
                 int(Qt::AlignLeft | Qt::AlignVCenter), false);
    };
    double y = body.top();
    if (m_unified) {
        for (const Row& row : rows) {
            if (row.hasLeft) drawLine(row.left, 0, y, width());
            y += rh;
        }
    } else {
        const double halfW = width() / 2.0;
        painter->fillRect(QRectF(halfW, body.top() + m_scroll, 1, body.height()), color(QStringLiteral("BorderLighter")).toQColor());
        for (const Row& row : rows) {
            if (row.hasLeft) drawLine(row.left, 0, y, halfW);
            if (row.hasRight) drawLine(row.right, halfW, y, halfW);
            y += rh;
        }
    }
    painter->restore();
}

void ElDiffView::wheelEvent(QWheelEvent* event) {
    const int rows = m_unified ? m_diff.size() : buildRows().size();
    const double headerH = QFontMetricsF(makePixelFont(scalar(this, QStringLiteral("ElDiffViewTitleFontSize")))).height() + 16;
    const double maxScroll = qMax(0.0, rows * rowHeight() - qMax(0.0, height() - headerH));
    m_scroll = qBound(0.0, m_scroll - event->angleDelta().y() * 0.4, maxScroll);
    update();
    event->accept();
}

// ═══════════════════════════════════════════════════════════════════════════
// ElCitationList
// ═══════════════════════════════════════════════════════════════════════════
ElCitationList::ElCitationList(QWidget* parent) : ElWidget(parent) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Preferred);
    setMouseTracking(true);
}

void ElCitationList::setCitations(const QList<ElCitation>& citations) {
    m_citations = citations;
    updateGeometry();
    update();
}

void ElCitationList::addCitation(const ElCitation& citation) {
    m_citations.append(citation);
    updateGeometry();
    update();
}

void ElCitationList::clear() { m_citations.clear(); updateGeometry(); update(); }

QList<ElCitationList::ItemLayout> ElCitationList::layoutItems() const {
    QList<ItemLayout> result;
    const ElThickness pad = tokenThickness(QStringLiteral("ElCitationListPadding"));
    const ElThickness itemPad = tokenThickness(QStringLiteral("ElCitationListItemPadding"));
    const ElThickness itemMargin = tokenThickness(QStringLiteral("ElCitationListItemMargin"));
    const ElThickness snippetMargin = tokenThickness(QStringLiteral("ElCitationSnippetMargin"));
    const double badge = scalar(this, QStringLiteral("ElCitationBadgeSize"));
    const double badgeMargin = tokenThickness(QStringLiteral("ElCitationBadgeMargin")).right;
    const QFont titleFont = makePixelFont(scalar(this, QStringLiteral("ElCitationTitleFontSize")),
                                          qRound(scalar(this, QStringLiteral("ElCitationTitleFontWeight"))));
    const QFont snippetFont = makePixelFont(scalar(this, QStringLiteral("ElCitationSnippetFontSize")));
    const QFontMetricsF tfm(titleFont), sfm(snippetFont);
    const double innerW = qMax(80.0, width() - pad.left - pad.right);
    const double textW = qMax(40.0, innerW - itemPad.left - itemPad.right - badge - badgeMargin - 16);
    double y = pad.top;
    for (const ElCitation& citation : m_citations) {
        const double row1 = qMax(badge, tfm.height());
        double h = itemPad.top + itemPad.bottom + row1;
        if (!citation.snippet.isEmpty()) {
            h += snippetMargin.top
               + sfm.boundingRect(QRectF(0, 0, textW, 10000), Qt::TextWordWrap, citation.snippet).height();
        }
        ItemLayout layout;
        layout.rect = QRectF(pad.left, y, innerW, h);
        layout.height = h;
        result.append(layout);
        y += h + itemMargin.bottom;
    }
    return result;
}

int ElCitationList::itemAt(const QPointF& pos) const {
    const QList<ItemLayout> items = layoutItems();
    for (int i = 0; i < items.size(); ++i) {
        if (items.at(i).rect.contains(pos)) return i;
    }
    return -1;
}

QSize ElCitationList::sizeHint() const {
    const QList<ItemLayout> items = layoutItems();
    double h = tokenThickness(QStringLiteral("ElCitationListPadding")).bottom;
    for (const ItemLayout& item : items) h = item.rect.bottom() + item.height - item.rect.height();
    const QList<ItemLayout> layouts = layoutItems();
    h = layouts.isEmpty() ? 40.0 : layouts.last().rect.bottom() + tokenThickness(QStringLiteral("ElCitationListPadding")).bottom;
    return QSize(420, qRound(h));
}

void ElCitationList::paintContent(QPainter* painter) {
    const ElThickness pad = tokenThickness(QStringLiteral("ElCitationListPadding"));
    const ElThickness itemPad = tokenThickness(QStringLiteral("ElCitationListItemPadding"));
    const ElThickness snippetMargin = tokenThickness(QStringLiteral("ElCitationSnippetMargin"));
    const double badge = scalar(this, QStringLiteral("ElCitationBadgeSize"));
    const double badgeMargin = tokenThickness(QStringLiteral("ElCitationBadgeMargin")).right;
    const double radius = scalar(this, QStringLiteral("ElCitationListItemRadius"));
    const QFont titleFont = makePixelFont(scalar(this, QStringLiteral("ElCitationTitleFontSize")),
                                          qRound(scalar(this, QStringLiteral("ElCitationTitleFontWeight"))));
    const QFont smallFont = makePixelFont(scalar(this, QStringLiteral("ElCitationDomainFontSize")));
    const QFont snippetFont = makePixelFont(scalar(this, QStringLiteral("ElCitationSnippetFontSize")));
    const QFontMetricsF tfm(titleFont), sfm(snippetFont);
    const QList<ItemLayout> items = layoutItems();
    if (m_citations.isEmpty()) {
        drawText(painter, QRectF(pad.left, pad.top, width() - pad.left - pad.right, 40),
                 localeText(QStringLiteral("el.common.noData"), QStringLiteral("无数据")),
                 makePixelFont(tokenNumber(QStringLiteral("ElFontSizeSmall"))),
                 color(QStringLiteral("TextPlaceholder")), int(Qt::AlignCenter));
        return;
    }
    for (int i = 0; i < m_citations.size() && i < items.size(); ++i) {
        const ElCitation& citation = m_citations.at(i);
        const QRectF r = items.at(i).rect;
        if (r.top() > height()) break;
        const bool hover = i == m_hoverIndex;
        paintBox(painter, r, hover ? color(QStringLiteral("FillLight")) : color(QStringLiteral("BgBase")),
                 color(QStringLiteral("BorderLighter")),
                 tokenThickness(QStringLiteral("ElInputBorderWidth")).left, radius);
        const QRectF badgeRect(r.left() + itemPad.left, r.top() + itemPad.top, badge, badge);
        paintBox(painter, badgeRect, color(QStringLiteral("PrimaryLight9")), kTransparent, 0,
                 scalar(this, QStringLiteral("ElCitationBadgeRadius")));
        drawText(painter, badgeRect, QString::number(i + 1),
                 makePixelFont(scalar(this, QStringLiteral("ElCitationBadgeFontSize"))),
                 color(QStringLiteral("Primary")), int(Qt::AlignCenter));
        const double textX = badgeRect.right() + badgeMargin;
        const double arrowW = citation.url.isEmpty() ? 0.0 : 16.0;
        const double textW = qMax(40.0, r.right() - itemPad.right - arrowW - textX);
        const double titleH = tfm.height();
        const QRectF titleRect(textX, r.top() + itemPad.top, textW, qMax(badge, titleH));
        drawText(painter, titleRect, citation.title, titleFont,
                 hover ? color(QStringLiteral("Primary")) : color(QStringLiteral("TextPrimary")),
                 int(Qt::AlignLeft | Qt::AlignVCenter), true);
        if (!citation.domain.isEmpty()) {
            const double domainW = QFontMetricsF(smallFont).horizontalAdvance(citation.domain);
            const double domainX = textX + textW - domainW;
            if (domainX > textX + 60) {
                drawText(painter, QRectF(domainX, titleRect.top(), domainW, titleRect.height()), citation.domain,
                         smallFont, color(QStringLiteral("TextPlaceholder")),
                         int(Qt::AlignRight | Qt::AlignVCenter), true);
            }
        }
        if (!citation.url.isEmpty()) {
            const double arrow = 12.0;
            ElIcons::paint(painter, QRectF(r.right() - itemPad.right - arrow,
                                           titleRect.center().y() - arrow / 2.0, arrow, arrow),
                           QStringLiteral("arrow-right"), color(QStringLiteral("TextPlaceholder")));
        }
        if (!citation.snippet.isEmpty()) {
            const double snippetTop = r.top() + itemPad.top + qMax(badge, titleH) + snippetMargin.top;
            drawText(painter, QRectF(textX, snippetTop, textW, r.bottom() - itemPad.bottom - snippetTop),
                     citation.snippet, snippetFont, color(QStringLiteral("TextSecondary")),
                     int(Qt::AlignLeft | Qt::AlignTop | Qt::TextWordWrap), false);
        }
    }
    Q_UNUSED(pad);
}

void ElCitationList::mouseMoveEvent(QMouseEvent* event) {
    const int hover = itemAt(event->position());
    if (hover != m_hoverIndex) {
        m_hoverIndex = hover;
        setCursor(hover >= 0 ? Qt::PointingHandCursor : Qt::ArrowCursor);
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void ElCitationList::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        const int index = itemAt(event->position());
        if (index >= 0) {
            emit citationClicked(index, m_citations.at(index).url);
            event->accept();
            return;
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

void ElCitationList::leaveEvent(QEvent* event) {
    if (m_hoverIndex != -1) { m_hoverIndex = -1; update(); }
    ElWidget::leaveEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElArtifactCard
// ═══════════════════════════════════════════════════════════════════════════
ElArtifactCard::ElArtifactCard(QWidget* parent) : ElWidget(parent) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Preferred);
    setMouseTracking(true);
}

void ElArtifactCard::setArtifact(const QString& title, const QString& filename, const QString& artifactType,
                                 qint64 sizeBytes, const QString& description) {
    m_title = title;
    m_filename = filename;
    m_artifactType = artifactType;
    m_sizeBytes = sizeBytes;
    m_description = description;
    updateGeometry();
    update();
}

QList<QRectF> ElArtifactCard::actionRects() const {
    QList<QRectF> rects;
    if (m_actions.isEmpty()) return rects;
    const ElThickness pad = tokenThickness(QStringLiteral("ElArtifactCardPadding"));
    const ElThickness aPad = tokenThickness(QStringLiteral("ElArtifactCardActionPadding"));
    const double h = scalar(this, QStringLiteral("ElArtifactCardActionHeight"));
    const QFont font = makePixelFont(scalar(this, QStringLiteral("ElArtifactCardActionFontSize")));
    const QFontMetricsF fm(font);
    QList<double> widths;
    double total = 0;
    for (const QString& action : m_actions) {
        const double w = qMax(48.0, fm.horizontalAdvance(action) + aPad.left + aPad.right + 8);
        widths.append(w);
        total += w + 6;
    }
    total -= 6;
    double x = width() - pad.right - total;
    const double y = height() - pad.bottom - h;
    for (double w : widths) {
        rects.append(QRectF(x, y, w, h));
        x += w + 6;
    }
    return rects;
}

int ElArtifactCard::actionAt(const QPointF& pos) const {
    const QList<QRectF> rects = actionRects();
    for (int i = 0; i < rects.size(); ++i) {
        if (rects.at(i).contains(pos)) return i;
    }
    return -1;
}

QSize ElArtifactCard::sizeHint() const {
    const ElThickness pad = tokenThickness(QStringLiteral("ElArtifactCardPadding"));
    const QFont titleFont = makePixelFont(scalar(this, QStringLiteral("ElArtifactCardTitleFontSize")),
                                          qRound(scalar(this, QStringLiteral("ElArtifactCardTitleFontWeight"))));
    const QFont subFont = makePixelFont(scalar(this, QStringLiteral("ElArtifactCardSubtitleFontSize")));
    const QFont descFont = makePixelFont(scalar(this, QStringLiteral("ElArtifactCardPreviewFontSize")));
    double h = pad.top + pad.bottom + qMax(scalar(this, QStringLiteral("ElArtifactCardBadgeHeight")),
                                           QFontMetricsF(titleFont).height());
    h += tokenThickness(QStringLiteral("ElArtifactCardSubtitleMargin")).top + QFontMetricsF(subFont).height();
    if (!m_description.isEmpty()) {
        h += tokenThickness(QStringLiteral("ElArtifactCardPreviewMargin")).top
           + QFontMetricsF(descFont).boundingRect(QRectF(0, 0, 380, 10000), Qt::TextWordWrap, m_description).height();
    }
    if (!m_actions.isEmpty()) {
        h += tokenThickness(QStringLiteral("ElArtifactCardFooterMargin")).top
           + scalar(this, QStringLiteral("ElArtifactCardActionHeight"));
    }
    return QSize(420, qRound(h));
}

void ElArtifactCard::paintContent(QPainter* painter) {
    const QRectF rect(0, 0, width(), height());
    const double radius = scalar(this, QStringLiteral("ElArtifactCardRadius"));
    const double borderW = tokenThickness(QStringLiteral("ElArtifactCardBorderWidth")).left;
    paintSurface(painter, rect.adjusted(0.5, 0.5, -0.5, -0.5), color(QStringLiteral("BgBase")),
                 color(QStringLiteral("BorderLighter")), borderW, radius,
                 tokenShadow(QStringLiteral("ElCardShadow")),
                 tokenNumber(QStringLiteral("ElHighlightSubtleOpacity")));
    const ElThickness pad = tokenThickness(QStringLiteral("ElArtifactCardPadding"));
    const QFont titleFont = makePixelFont(scalar(this, QStringLiteral("ElArtifactCardTitleFontSize")),
                                          qRound(scalar(this, QStringLiteral("ElArtifactCardTitleFontWeight"))));
    const QFont subFont = makePixelFont(scalar(this, QStringLiteral("ElArtifactCardSubtitleFontSize")));
    const QFont descFont = makePixelFont(scalar(this, QStringLiteral("ElArtifactCardPreviewFontSize")));
    const QFontMetricsF tfm(titleFont), sfm(subFont), dfm(descFont);
    double x = pad.left;
    const double row1H = qMax(scalar(this, QStringLiteral("ElArtifactCardBadgeHeight")), tfm.height());
    if (!m_artifactType.isEmpty()) {
        const ElThickness bPad = tokenThickness(QStringLiteral("ElArtifactCardBadgePadding"));
        const QFont badgeFont = makePixelFont(scalar(this, QStringLiteral("ElArtifactCardBadgeFontSize")),
                                              qRound(scalar(this, QStringLiteral("ElArtifactCardBadgeFontWeight"))));
        const double bw = QFontMetricsF(badgeFont).horizontalAdvance(m_artifactType) + bPad.left + bPad.right + 6;
        const double bh = scalar(this, QStringLiteral("ElArtifactCardBadgeHeight"));
        const QRectF badgeRect(x, pad.top + (row1H - bh) / 2.0, bw, bh);
        paintBox(painter, badgeRect, color(QStringLiteral("PrimaryLight9")), kTransparent, 0,
                 scalar(this, QStringLiteral("ElArtifactCardBadgeRadius")));
        drawText(painter, badgeRect, m_artifactType, badgeFont, color(QStringLiteral("Primary")),
                 int(Qt::AlignCenter), false);
        x += bw + tokenThickness(QStringLiteral("ElArtifactCardTitleMargin")).left + 6;
    }
    drawText(painter, QRectF(x, pad.top, qMax(0.0, width() - pad.right - x), row1H),
             m_title, titleFont, color(QStringLiteral("TextPrimary")),
             int(Qt::AlignLeft | Qt::AlignVCenter), true);
    double y = pad.top + row1H + tokenThickness(QStringLiteral("ElArtifactCardSubtitleMargin")).top;
    QString sub = m_filename;
    const QString sizeText = formatBytes(m_sizeBytes);
    if (!sizeText.isEmpty()) sub += (sub.isEmpty() ? QString() : QStringLiteral("  ·  ")) + sizeText;
    drawText(painter, QRectF(pad.left, y, qMax(0.0, width() - pad.left - pad.right), sfm.height()), sub,
             subFont, color(QStringLiteral("TextSecondary")), int(Qt::AlignLeft | Qt::AlignVCenter), true);
    y += sfm.height();
    if (!m_description.isEmpty()) {
        y += tokenThickness(QStringLiteral("ElArtifactCardPreviewMargin")).top;
        const double footerReserve = m_actions.isEmpty() ? 0.0
            : tokenThickness(QStringLiteral("ElArtifactCardFooterMargin")).top
              + scalar(this, QStringLiteral("ElArtifactCardActionHeight"));
        const double descH = qMax(0.0, height() - pad.bottom - footerReserve - y);
        drawText(painter, QRectF(pad.left, y, qMax(0.0, width() - pad.left - pad.right), descH),
                 m_description, descFont, color(QStringLiteral("TextSecondary")),
                 int(Qt::AlignLeft | Qt::AlignTop | Qt::TextWordWrap), false);
    }
    const QList<QRectF> rects = actionRects();
    const QFont actionFont = makePixelFont(scalar(this, QStringLiteral("ElArtifactCardActionFontSize")));
    for (int i = 0; i < rects.size() && i < m_actions.size(); ++i) {
        const QRectF r = rects.at(i);
        const bool hover = i == m_hoverAction;
        paintBox(painter, r, hover ? color(QStringLiteral("PrimaryLight9")) : color(QStringLiteral("BgBase")),
                 hover ? color(QStringLiteral("Primary")) : color(QStringLiteral("Border")),
                 tokenThickness(QStringLiteral("ElArtifactCardActionBorderWidth")).left,
                 scalar(this, QStringLiteral("ElArtifactCardActionRadius")));
        drawText(painter, r, m_actions.at(i), actionFont,
                 hover ? color(QStringLiteral("Primary")) : color(QStringLiteral("TextRegular")),
                 int(Qt::AlignCenter), true);
    }
    Q_UNUSED(dfm);
}

void ElArtifactCard::mouseMoveEvent(QMouseEvent* event) {
    const int hover = actionAt(event->position());
    if (hover != m_hoverAction) {
        m_hoverAction = hover;
        setCursor(hover >= 0 ? Qt::PointingHandCursor : Qt::ArrowCursor);
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void ElArtifactCard::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        const int index = actionAt(event->position());
        if (index >= 0 && index < m_actions.size()) {
            emit actionTriggered(m_actions.at(index));
            event->accept();
            return;
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

void ElArtifactCard::leaveEvent(QEvent* event) {
    if (m_hoverAction != -1) { m_hoverAction = -1; update(); }
    ElWidget::leaveEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElAgentPlan
// ═══════════════════════════════════════════════════════════════════════════
ElAgentPlan::ElAgentPlan(const QString& title, QWidget* parent)
    : ElWidget(parent), m_title(title.isEmpty() ? QStringLiteral("执行计划") : title) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Preferred);
}

void ElAgentPlan::setTitle(const QString& title) { m_title = title; update(); }
void ElAgentPlan::setPlan(const QList<ElAgentPlanStep>& steps) { m_steps = steps; updateGeometry(); update(); }

void ElAgentPlan::addStep(const QString& title, const QString& detail, const QString& status) {
    m_steps.append(ElAgentPlanStep(title, detail, status));
    updateGeometry();
    update();
}

bool ElAgentPlan::updateStatus(int index, const QString& status) {
    if (index < 0 || index >= m_steps.size()) return false;
    m_steps[index].status = status;
    emit statusChanged(index, status);
    update();
    return true;
}

void ElAgentPlan::clear() { m_steps.clear(); updateGeometry(); update(); }

double ElAgentPlan::contentHeight(double width) const {
    const ElThickness pad = tokenThickness(QStringLiteral("ElAgentPlanPadding"));
    const QFont titleFont = makePixelFont(scalar(this, QStringLiteral("ElAgentPlanTitleFontSize")),
                                          qRound(scalar(this, QStringLiteral("ElAgentPlanTitleFontWeight"))));
    const QFont stepFont = makePixelFont(scalar(this, QStringLiteral("ElAgentPlanStepTitleFontSize")));
    const QFont detailFont = makePixelFont(scalar(this, QStringLiteral("ElAgentPlanDetailFontSize")));
    const ElThickness stepMargin = tokenThickness(QStringLiteral("ElAgentPlanStepMargin"));
    const ElThickness detailMargin = tokenThickness(QStringLiteral("ElAgentPlanDetailMargin"));
    const double dot = scalar(this, QStringLiteral("ElAgentPlanStatusDotSize"));
    const double innerW = qMax(80.0, width - pad.left - pad.right - dot
                                    - tokenThickness(QStringLiteral("ElAgentPlanStatusDotMargin")).right);
    double h = pad.top + pad.bottom + QFontMetricsF(titleFont).height()
             + tokenThickness(QStringLiteral("ElAgentPlanItemsMargin")).top;
    for (const ElAgentPlanStep& step : m_steps) {
        h += qMax(dot, QFontMetricsF(stepFont).height());
        if (!step.detail.isEmpty()) {
            h += detailMargin.top + QFontMetricsF(detailFont).boundingRect(QRectF(0, 0, innerW, 10000),
                                                                          Qt::TextWordWrap, step.detail).height();
        }
        h += stepMargin.bottom;
    }
    return h;
}

QSize ElAgentPlan::sizeHint() const { return QSize(440, qRound(contentHeight(440))); }

void ElAgentPlan::paintContent(QPainter* painter) {
    const QRectF rect(0, 0, width(), height());
    const double radius = scalar(this, QStringLiteral("ElAgentPlanRadius"));
    paintSurface(painter, rect.adjusted(0.5, 0.5, -0.5, -0.5), color(QStringLiteral("BgBase")),
                 color(QStringLiteral("BorderLighter")),
                 tokenThickness(QStringLiteral("ElAgentPlanBorderWidth")).left, radius,
                 tokenShadow(QStringLiteral("ElCardShadow")),
                 tokenNumber(QStringLiteral("ElHighlightSubtleOpacity")));
    const ElThickness pad = tokenThickness(QStringLiteral("ElAgentPlanPadding"));
    const QFont titleFont = makePixelFont(scalar(this, QStringLiteral("ElAgentPlanTitleFontSize")),
                                          qRound(scalar(this, QStringLiteral("ElAgentPlanTitleFontWeight"))));
    const QFont summaryFont = makePixelFont(scalar(this, QStringLiteral("ElAgentPlanSummaryFontSize")));
    const double titleH = QFontMetricsF(titleFont).height();
    drawText(painter, QRectF(pad.left, pad.top, qMax(0.0, width() - pad.left - pad.right - 110), titleH),
             m_title, titleFont, color(QStringLiteral("TextPrimary")), int(Qt::AlignLeft | Qt::AlignVCenter), true);
    int done = 0;
    for (const ElAgentPlanStep& s : m_steps) {
        if (statusDot(this, s.status) == color(QStringLiteral("Success"))) ++done;
    }
    const QString summary = QStringLiteral("%1/%2 已完成").arg(done).arg(m_steps.size());
    drawText(painter, QRectF(width() - pad.right - 110, pad.top, 110, titleH), summary, summaryFont,
             done == m_steps.size() && !m_steps.isEmpty() ? color(QStringLiteral("Success"))
                                                          : color(QStringLiteral("TextPlaceholder")),
             int(Qt::AlignRight | Qt::AlignVCenter));
    const ElThickness stepMargin = tokenThickness(QStringLiteral("ElAgentPlanStepMargin"));
    const ElThickness detailMargin = tokenThickness(QStringLiteral("ElAgentPlanDetailMargin"));
    const ElThickness dotMargin = tokenThickness(QStringLiteral("ElAgentPlanStatusDotMargin"));
    const double dot = scalar(this, QStringLiteral("ElAgentPlanStatusDotSize"));
    const double dotBorder = scalar(this, QStringLiteral("ElAgentPlanStatusDotBorderWidth"));
    const QFont stepFont = makePixelFont(scalar(this, QStringLiteral("ElAgentPlanStepTitleFontSize")),
                                         qRound(scalar(this, QStringLiteral("ElAgentPlanStepTitleFontWeight"))));
    const QFont small = makePixelFont(scalar(this, QStringLiteral("ElAgentPlanStatusFontSize")));
    const QFont detailFont = makePixelFont(scalar(this, QStringLiteral("ElAgentPlanDetailFontSize")));
    const QFontMetricsF sfm(stepFont);
    const double innerLeft = pad.left;
    const double textX = innerLeft + dot + dotMargin.right;
    const double textW = qMax(60.0, width() - pad.right - textX);
    double y = pad.top + titleH + tokenThickness(QStringLiteral("ElAgentPlanItemsMargin")).top;
    for (const ElAgentPlanStep& step : m_steps) {
        const QPointF center(innerLeft + dot / 2.0, y + sfm.height() / 2.0);
        const ElColor col = statusDot(this, step.status);
        paintBox(painter, QRectF(center.x() - dot / 2.0, center.y() - dot / 2.0, dot, dot),
                 col, col, dotBorder, dot / 2.0);
        drawText(painter, QRectF(textX, y, qMax(0.0, textW - 150), sfm.height()), step.title, stepFont,
                 color(QStringLiteral("TextPrimary")), int(Qt::AlignLeft | Qt::AlignVCenter), true);
        double right = width() - pad.right;
        if (step.durationMs >= 0) {
            const QString duration = QStringLiteral("%1 ms").arg(step.durationMs);
            const double dw = QFontMetricsF(small).horizontalAdvance(duration);
            drawText(painter, QRectF(right - dw, y, dw, sfm.height()), duration, small,
                     color(QStringLiteral("TextPlaceholder")), int(Qt::AlignRight | Qt::AlignVCenter));
            right -= dw + tokenThickness(QStringLiteral("ElAgentPlanDurationGap")).left;
        }
        const QString statusText = statusLabel(step.status);
        const double sw = QFontMetricsF(small).horizontalAdvance(statusText);
        drawText(painter, QRectF(right - sw, y, sw, sfm.height()), statusText, small,
                 step.status.toLower() == QLatin1String("pending") ? color(QStringLiteral("TextPlaceholder")) : col,
                 int(Qt::AlignRight | Qt::AlignVCenter));
        double stepH = sfm.height();
        if (!step.detail.isEmpty()) {
            const double dh = QFontMetricsF(detailFont).boundingRect(QRectF(0, 0, textW, 10000),
                                                                     Qt::TextWordWrap, step.detail).height();
            drawText(painter, QRectF(textX, y + sfm.height() + detailMargin.top, textW, dh), step.detail,
                     detailFont, color(QStringLiteral("TextSecondary")),
                     int(Qt::AlignLeft | Qt::AlignTop | Qt::TextWordWrap), false);
            stepH += detailMargin.top + dh;
        }
        y += qMax(dot, stepH) + stepMargin.bottom;
    }
}

// ═══════════════════════════════════════════════════════════════════════════
// ElApprovalCard
// ═══════════════════════════════════════════════════════════════════════════
ElApprovalCard::ElApprovalCard(const QString& title, QWidget* parent)
    : ElWidget(parent), m_title(title) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Preferred);
    setMouseTracking(true);
    m_approveText = localeText(QStringLiteral("el.ai.approval.approve"), QStringLiteral("批准"));
    m_rejectText = localeText(QStringLiteral("el.ai.approval.reject"), QStringLiteral("拒绝"));
}

void ElApprovalCard::setStatus(const QString& status) { m_status = status; updateGeometry(); update(); }

bool ElApprovalCard::actionable() const {
    if (m_readonly) return false;
    return m_status.compare(QLatin1String("Pending"), Qt::CaseInsensitive) == 0
        || m_status.isEmpty();
}

void ElApprovalCard::approve() {
    if (!actionable()) return;
    m_status = QStringLiteral("Approved");
    updateGeometry();
    update();
    emit approved();
}

void ElApprovalCard::reject() {
    if (!actionable()) return;
    m_status = QStringLiteral("Rejected");
    updateGeometry();
    update();
    emit rejected();
}

double ElApprovalCard::contentHeight(double width) const {
    const ElThickness pad = tokenThickness(QStringLiteral("ElApprovalCardPadding"));
    const QFont titleFont = makePixelFont(scalar(this, QStringLiteral("ElApprovalCardTitleFontSize")),
                                          qRound(scalar(this, QStringLiteral("ElApprovalCardTitleFontWeight"))));
    const QFont descFont = makePixelFont(scalar(this, QStringLiteral("ElApprovalCardDescriptionFontSize")));
    const QFont toolFont = makePixelFont(scalar(this, QStringLiteral("ElApprovalCardToolFontSize")));
    const double innerW = qMax(80.0, width - pad.left - pad.right);
    double h = pad.top + pad.bottom + qMax(QFontMetricsF(titleFont).height(),
                                           scalar(this, QStringLiteral("ElApprovalCardBadgeHeight")));
    if (!m_description.isEmpty()) {
        h += tokenThickness(QStringLiteral("ElApprovalCardDescriptionMargin")).top
           + QFontMetricsF(descFont).boundingRect(QRectF(0, 0, innerW, 10000), Qt::TextWordWrap, m_description).height();
    }
    if (!m_requester.isEmpty() || m_amount >= 0) {
        h += tokenThickness(QStringLiteral("ElApprovalCardToolMargin")).top + QFontMetricsF(toolFont).height();
    }
    const int detailCount = m_details.size() + (m_amount >= 0 ? 1 : 0);
    if (detailCount > 0) {
        const ElThickness aPad = tokenThickness(QStringLiteral("ElApprovalCardArgumentsPadding"));
        const QFont argFont = makePixelFont(scalar(this, QStringLiteral("ElApprovalCardArgumentsFontSize")));
        h += tokenThickness(QStringLiteral("ElApprovalCardArgumentsMargin")).top
           + aPad.top + aPad.bottom + detailCount * (QFontMetricsF(argFont).height() + 4);
    }
    if (actionable()) {
        h += tokenThickness(QStringLiteral("ElApprovalCardActionsMargin")).top
           + scalar(this, QStringLiteral("ElApprovalCardButtonHeight"));
    } else {
        h += tokenThickness(QStringLiteral("ElApprovalCardResultMargin")).top
           + tokenThickness(QStringLiteral("ElApprovalCardResultPadding")).top
           + tokenThickness(QStringLiteral("ElApprovalCardResultPadding")).bottom
           + QFontMetricsF(makePixelFont(scalar(this, QStringLiteral("ElApprovalCardResultFontSize")))).height();
    }
    return h;
}

QRectF ElApprovalCard::argumentsRect() const {
    const ElThickness pad = tokenThickness(QStringLiteral("ElApprovalCardPadding"));
    const QFont titleFont = makePixelFont(scalar(this, QStringLiteral("ElApprovalCardTitleFontSize")),
                                          qRound(scalar(this, QStringLiteral("ElApprovalCardTitleFontWeight"))));
    const QFont descFont = makePixelFont(scalar(this, QStringLiteral("ElApprovalCardDescriptionFontSize")));
    const QFont toolFont = makePixelFont(scalar(this, QStringLiteral("ElApprovalCardToolFontSize")));
    const double innerW = qMax(80.0, width() - pad.left - pad.right);
    double y = pad.top + qMax(QFontMetricsF(titleFont).height(), scalar(this, QStringLiteral("ElApprovalCardBadgeHeight")));
    if (!m_description.isEmpty()) {
        y += tokenThickness(QStringLiteral("ElApprovalCardDescriptionMargin")).top
           + QFontMetricsF(descFont).boundingRect(QRectF(0, 0, innerW, 10000), Qt::TextWordWrap, m_description).height();
    }
    if (!m_requester.isEmpty() || m_amount >= 0) {
        y += tokenThickness(QStringLiteral("ElApprovalCardToolMargin")).top + QFontMetricsF(toolFont).height();
    }
    const int detailCount = m_details.size() + (m_amount >= 0 ? 1 : 0);
    if (detailCount <= 0) return QRectF();
    y += tokenThickness(QStringLiteral("ElApprovalCardArgumentsMargin")).top;
    const ElThickness aPad = tokenThickness(QStringLiteral("ElApprovalCardArgumentsPadding"));
    const QFont argFont = makePixelFont(scalar(this, QStringLiteral("ElApprovalCardArgumentsFontSize")));
    const double h = aPad.top + aPad.bottom + detailCount * (QFontMetricsF(argFont).height() + 4);
    return QRectF(pad.left, y, innerW, h);
}

QRectF ElApprovalCard::approveRect() const {
    if (!actionable()) return QRectF();
    const ElThickness pad = tokenThickness(QStringLiteral("ElApprovalCardPadding"));
    const ElThickness bPad = tokenThickness(QStringLiteral("ElApprovalCardButtonPadding"));
    const double h = scalar(this, QStringLiteral("ElApprovalCardButtonHeight"));
    const QFont font = makePixelFont(scalar(this, QStringLiteral("ElApprovalCardButtonFontSize")));
    const double w = qMax(64.0, QFontMetricsF(font).horizontalAdvance(m_approveText) + bPad.left + bPad.right + 16);
    return QRectF(width() - pad.right - w, height() - pad.bottom - h, w, h);
}

QRectF ElApprovalCard::rejectRect() const {
    if (!actionable()) return QRectF();
    const QRectF approve = approveRect();
    const ElThickness bPad = tokenThickness(QStringLiteral("ElApprovalCardButtonPadding"));
    const double h = scalar(this, QStringLiteral("ElApprovalCardButtonHeight"));
    const QFont font = makePixelFont(scalar(this, QStringLiteral("ElApprovalCardButtonFontSize")));
    const double w = qMax(64.0, QFontMetricsF(font).horizontalAdvance(m_rejectText) + bPad.left + bPad.right + 16);
    return QRectF(approve.left() - tokenThickness(QStringLiteral("ElApprovalCardButtonGap")).left - w,
                  approve.top(), w, h);
}

QSize ElApprovalCard::sizeHint() const { return QSize(460, qRound(contentHeight(460))); }

void ElApprovalCard::paintContent(QPainter* painter) {
    const QRectF rect(0, 0, width(), height());
    const double radius = scalar(this, QStringLiteral("ElApprovalCardRadius"));
    paintSurface(painter, rect.adjusted(0.5, 0.5, -0.5, -0.5), color(QStringLiteral("BgBase")),
                 color(QStringLiteral("BorderLighter")),
                 tokenThickness(QStringLiteral("ElApprovalCardBorderWidth")).left, radius,
                 tokenShadow(QStringLiteral("ElCardShadow")),
                 tokenNumber(QStringLiteral("ElHighlightSubtleOpacity")));
    const ElThickness pad = tokenThickness(QStringLiteral("ElApprovalCardPadding"));
    const QFont titleFont = makePixelFont(scalar(this, QStringLiteral("ElApprovalCardTitleFontSize")),
                                          qRound(scalar(this, QStringLiteral("ElApprovalCardTitleFontWeight"))));
    const QFont descFont = makePixelFont(scalar(this, QStringLiteral("ElApprovalCardDescriptionFontSize")));
    const QFont toolFont = makePixelFont(scalar(this, QStringLiteral("ElApprovalCardToolFontSize")));
    const double innerW = qMax(80.0, width() - pad.left - pad.right);
    const double row1H = qMax(QFontMetricsF(titleFont).height(), scalar(this, QStringLiteral("ElApprovalCardBadgeHeight")));
    drawText(painter, QRectF(pad.left, pad.top, qMax(0.0, innerW - 90), row1H), m_title, titleFont,
             color(QStringLiteral("TextPrimary")), int(Qt::AlignLeft | Qt::AlignVCenter), true);
    const QString statusKey = m_status.compare(QLatin1String("Approved"), Qt::CaseInsensitive) == 0 ? QStringLiteral("Success")
                            : m_status.compare(QLatin1String("Rejected"), Qt::CaseInsensitive) == 0 ? QStringLiteral("Danger")
                            : QStringLiteral("Warning");
    const QString badgeText = m_status.compare(QLatin1String("Approved"), Qt::CaseInsensitive) == 0 ? localeText(QStringLiteral("el.ai.decision.approved"), QStringLiteral("已批准"))
                            : m_status.compare(QLatin1String("Rejected"), Qt::CaseInsensitive) == 0 ? localeText(QStringLiteral("el.ai.decision.rejected"), QStringLiteral("已拒绝"))
                            : localeText(QStringLiteral("el.ai.diff.pending"), QStringLiteral("待审批"));
    const ElThickness bPad = tokenThickness(QStringLiteral("ElApprovalCardBadgePadding"));
    const QFont badgeFont = makePixelFont(scalar(this, QStringLiteral("ElApprovalCardBadgeFontSize")),
                                          qRound(scalar(this, QStringLiteral("ElApprovalCardBadgeFontWeight"))));
    const double bw = QFontMetricsF(badgeFont).horizontalAdvance(badgeText) + bPad.left + bPad.right + 8;
    const double bh = scalar(this, QStringLiteral("ElApprovalCardBadgeHeight"));
    const QRectF badgeRect(width() - pad.right - bw, pad.top + (row1H - bh) / 2.0, bw, bh);
    paintBox(painter, badgeRect, color(keyLightBg(statusKey)), kTransparent, 0,
             scalar(this, QStringLiteral("ElApprovalCardBadgeRadius")));
    drawText(painter, badgeRect, badgeText, badgeFont, color(statusKey), int(Qt::AlignCenter), true);
    double y = pad.top + row1H;
    if (!m_description.isEmpty()) {
        const double descH = QFontMetricsF(descFont).boundingRect(QRectF(0, 0, innerW, 10000), Qt::TextWordWrap, m_description).height();
        y += tokenThickness(QStringLiteral("ElApprovalCardDescriptionMargin")).top;
        drawText(painter, QRectF(pad.left, y, innerW, descH), m_description, descFont,
                 color(QStringLiteral("TextSecondary")), int(Qt::AlignLeft | Qt::AlignTop | Qt::TextWordWrap), false);
        y += descH;
    }
    if (!m_requester.isEmpty() || m_amount >= 0) {
        y += tokenThickness(QStringLiteral("ElApprovalCardToolMargin")).top;
        QStringList parts;
        if (!m_requester.isEmpty()) parts.append(QStringLiteral("申请人：%1").arg(m_requester));
        if (m_amount >= 0) parts.append(QStringLiteral("金额：¥%1").arg(QString::number(m_amount, 'f', 2)));
        const double toolH = QFontMetricsF(toolFont).height();
        drawText(painter, QRectF(pad.left, y, innerW, toolH), parts.join(QStringLiteral("    ")), toolFont,
                 color(QStringLiteral("TextPlaceholder")), int(Qt::AlignLeft | Qt::AlignVCenter), true);
        y += toolH;
    }
    const QRectF args = argumentsRect();
    if (args.isValid()) {
        const double argsRadius = scalar(this, QStringLiteral("ElApprovalCardArgumentsRadius"));
        paintBox(painter, args, color(QStringLiteral("FillLighter")), color(QStringLiteral("BorderLighter")),
                 tokenThickness(QStringLiteral("ElInputBorderWidth")).left, argsRadius);
        const ElThickness aPad = tokenThickness(QStringLiteral("ElApprovalCardArgumentsPadding"));
        const QFont argFont = makePixelFont(scalar(this, QStringLiteral("ElApprovalCardArgumentsFontSize")));
        const double argH = QFontMetricsF(argFont).height() + 4;
        double ry = args.top() + aPad.top;
        auto drawRow = [&](const QString& key, const QString& value) {
            const double kw = qMin(innerW * 0.34, QFontMetricsF(argFont).horizontalAdvance(key) + 10);
            drawText(painter, QRectF(args.left() + aPad.left, ry, kw, argH), key, argFont,
                     color(QStringLiteral("TextPlaceholder")), int(Qt::AlignLeft | Qt::AlignVCenter), true);
            drawText(painter, QRectF(args.left() + aPad.left + kw, ry,
                                     qMax(0.0, args.width() - aPad.left - aPad.right - kw), argH),
                     value, argFont, color(QStringLiteral("TextRegular")),
                     int(Qt::AlignRight | Qt::AlignVCenter), true);
            ry += argH;
        };
        for (const auto& item : m_details) drawRow(item.first, item.second);
        if (m_amount >= 0) drawRow(QStringLiteral("金额"), QStringLiteral("¥%1").arg(QString::number(m_amount, 'f', 2)));
    }
    if (actionable()) {
        const QFont btnFont = makePixelFont(scalar(this, QStringLiteral("ElApprovalCardButtonFontSize")));
        const double btnW = tokenThickness(QStringLiteral("ElApprovalCardButtonBorderWidth")).left;
        const double btnRadius = scalar(this, QStringLiteral("ElApprovalCardButtonRadius"));
        const QRectF reject = rejectRect();
        paintBox(painter, reject, m_hoverButton == 2 ? color(QStringLiteral("FillLight")) : color(QStringLiteral("BgBase")),
                 color(QStringLiteral("Border")), btnW, btnRadius);
        drawText(painter, reject, m_rejectText, btnFont, color(QStringLiteral("TextRegular")), int(Qt::AlignCenter));
        const QRectF approve = approveRect();
        paintSurface(painter, approve,
                     m_hoverButton == 1 ? color(QStringLiteral("PrimaryLight3")) : color(QStringLiteral("Primary")),
                     color(QStringLiteral("Primary")), btnW, btnRadius, ElShadow{}, 0.0);
        drawText(painter, approve, m_approveText, btnFont, color(QStringLiteral("White")), int(Qt::AlignCenter));
    } else {
        y += tokenThickness(QStringLiteral("ElApprovalCardResultMargin")).top;
        const ElThickness rPad = tokenThickness(QStringLiteral("ElApprovalCardResultPadding"));
        const QFont resultFont = makePixelFont(scalar(this, QStringLiteral("ElApprovalCardResultFontSize")));
        const double rh = rPad.top + rPad.bottom + QFontMetricsF(resultFont).height();
        const QRectF resultRect(pad.left, y, innerW, rh);
        const QString resultText = m_status.compare(QLatin1String("Approved"), Qt::CaseInsensitive) == 0
            ? localeText(QStringLiteral("el.ai.decision.approved"), QStringLiteral("已批准该操作"))
            : m_status.compare(QLatin1String("Rejected"), Qt::CaseInsensitive) == 0
              ? localeText(QStringLiteral("el.ai.decision.rejected"), QStringLiteral("已拒绝该操作"))
              : localeText(QStringLiteral("el.ai.approval.readonly"), QStringLiteral("只读状态"));
        paintBox(painter, resultRect, color(keyLightBg(statusKey)), kTransparent, 0,
                 scalar(this, QStringLiteral("ElApprovalCardResultRadius")));
        drawText(painter, resultRect.adjusted(rPad.left, 0, -rPad.right, 0), resultText, resultFont,
                 color(statusKey), int(Qt::AlignLeft | Qt::AlignVCenter), true);
    }
}

void ElApprovalCard::mouseMoveEvent(QMouseEvent* event) {
    int hover = 0;
    if (actionable()) {
        if (approveRect().contains(event->position())) hover = 1;
        else if (rejectRect().contains(event->position())) hover = 2;
    }
    if (hover != m_hoverButton) {
        m_hoverButton = hover;
        setCursor(hover != 0 ? Qt::PointingHandCursor : Qt::ArrowCursor);
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void ElApprovalCard::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && actionable()) {
        if (approveRect().contains(event->position())) {
            approve();
            event->accept();
            return;
        }
        if (rejectRect().contains(event->position())) {
            reject();
            event->accept();
            return;
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

void ElApprovalCard::leaveEvent(QEvent* event) {
    if (m_hoverButton != 0) { m_hoverButton = 0; update(); }
    ElWidget::leaveEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElAgentTree
// ═══════════════════════════════════════════════════════════════════════════
ElAgentTree::ElAgentTree(const QString& title, QWidget* parent)
    : ElWidget(parent), m_title(title) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Preferred);
    setMouseTracking(true);
}

void ElAgentTree::setTitle(const QString& title) { m_title = title; update(); }

void ElAgentTree::setTree(const QList<ElAgentNode>& nodes) {
    m_nodes = nodes;
    m_selectedPath.clear();
    m_hoverRow = -1;
    updateGeometry();
    update();
}

void ElAgentTree::expandAll() {
    std::function<void(QList<ElAgentNode>&)> walk = [&](QList<ElAgentNode>& nodes) {
        for (ElAgentNode& node : nodes) { node.expanded = true; walk(node.children); }
    };
    walk(m_nodes);
    updateGeometry();
    update();
}

void ElAgentTree::collapseAll() {
    std::function<void(QList<ElAgentNode>&)> walk = [&](QList<ElAgentNode>& nodes) {
        for (ElAgentNode& node : nodes) { node.expanded = false; walk(node.children); }
    };
    walk(m_nodes);
    updateGeometry();
    update();
}

void ElAgentTree::togglePath(const QList<int>& path) {
    QList<ElAgentNode>* list = &m_nodes;
    ElAgentNode* target = nullptr;
    for (int index : path) {
        if (index < 0 || index >= list->size()) return;
        target = &(*list)[index];
        list = &target->children;
    }
    if (target == nullptr) return;
    target->expanded = !target->expanded;
    emit toggled(path);
    updateGeometry();
    update();
}

const ElAgentNode* ElAgentTree::selectedNode() const {
    const QList<ElAgentNode>* list = &m_nodes;
    const ElAgentNode* target = nullptr;
    for (int index : m_selectedPath) {
        if (index < 0 || index >= list->size()) return nullptr;
        target = &list->at(index);
        list = &target->children;
    }
    return target;
}

QRectF ElAgentTree::expanderRect(const QRectF& row, int depth) const {
    const ElThickness pad = tokenThickness(QStringLiteral("ElAgentTreePadding"));
    const ElThickness indent = tokenThickness(QStringLiteral("ElAgentTreeIndent"));
    const ElThickness rPad = tokenThickness(QStringLiteral("ElAgentTreeRowPadding"));
    const double size = scalar(this, QStringLiteral("ElAgentTreeExpanderSize"));
    const double x = pad.left + rPad.left + depth * indent.left;
    return QRectF(x, row.top() + rPad.top, size, size);
}

double ElAgentTree::rowHeight(const ElAgentNode& node, double width, int depth) const {
    const ElThickness pad = tokenThickness(QStringLiteral("ElAgentTreePadding"));
    const ElThickness rPad = tokenThickness(QStringLiteral("ElAgentTreeRowPadding"));
    const ElThickness indent = tokenThickness(QStringLiteral("ElAgentTreeIndent"));
    const ElThickness detailMargin = tokenThickness(QStringLiteral("ElAgentTreeDetailMargin"));
    const QFont detailFont = makePixelFont(scalar(this, QStringLiteral("ElAgentTreeDetailFontSize")));
    const double base = qMax(scalar(this, QStringLiteral("ElAgentTreeExpanderSize")),
                             scalar(this, QStringLiteral("ElAgentTreeNodeTitleFontSize")) * 1.4);
    double h = rPad.top + rPad.bottom + base;
    if (!node.detail.isEmpty()) {
        const double x = pad.left + rPad.left + depth * indent.left
                       + scalar(this, QStringLiteral("ElAgentTreeExpanderSize"))
                       + tokenThickness(QStringLiteral("ElAgentTreeExpanderMargin")).right;
        const double availW = qMax(60.0, width - x - pad.right - rPad.right);
        h += detailMargin.top
           + QFontMetricsF(detailFont).boundingRect(QRectF(0, 0, availW, 10000), Qt::TextWordWrap, node.detail).height();
    }
    return h;
}

void ElAgentTree::flatten(QList<ElAgentNode>& nodes, QList<int> path, int depth, double* y, QList<FlatRow>* out) const {
    const ElThickness pad = tokenThickness(QStringLiteral("ElAgentTreePadding"));
    const double innerLeft = pad.left;
    const double innerW = qMax(0.0, width() - pad.left - pad.right);
    for (int i = 0; i < nodes.size(); ++i) {
        ElAgentNode& node = nodes[i];
        FlatRow row;
        row.node = &node;
        row.path = path;
        row.path.append(i);
        row.depth = depth;
        row.height = rowHeight(node, width(), depth);
        row.rowRect = QRectF(innerLeft, *y, innerW, row.height);
        row.expander = expanderRect(row.rowRect, depth);
        out->append(row);
        *y += row.height;
        if (node.expanded && !node.children.isEmpty()) {
            flatten(node.children, row.path, depth + 1, y, out);
        }
    }
}

QSize ElAgentTree::sizeHint() const {
    const ElThickness pad = tokenThickness(QStringLiteral("ElAgentTreePadding"));
    const double headerH = QFontMetricsF(makePixelFont(scalar(this, QStringLiteral("ElAgentTreeTitleFontSize")))).height();
    double y = pad.top + headerH + tokenThickness(QStringLiteral("ElAgentTreeHeaderMargin")).bottom;
    QList<FlatRow> rows;
    flatten(const_cast<QList<ElAgentNode>&>(m_nodes), {}, 0, &y, &rows);
    const double h = rows.isEmpty() ? pad.top + headerH + tokenThickness(QStringLiteral("ElAgentTreeEmptyMargin")).top + 40
                                    : y + pad.bottom;
    return QSize(380, qRound(h));
}

void ElAgentTree::paintContent(QPainter* painter) {
    const QRectF rect(0, 0, width(), height());
    const double radius = scalar(this, QStringLiteral("ElAgentTreeRadius"));
    paintSurface(painter, rect.adjusted(0.5, 0.5, -0.5, -0.5), color(QStringLiteral("BgBase")),
                 color(QStringLiteral("BorderLighter")),
                 tokenThickness(QStringLiteral("ElAgentTreeBorderWidth")).left, radius,
                 tokenShadow(QStringLiteral("ElCardShadow")),
                 tokenNumber(QStringLiteral("ElHighlightSubtleOpacity")));
    const ElThickness pad = tokenThickness(QStringLiteral("ElAgentTreePadding"));
    const QFont titleFont = makePixelFont(scalar(this, QStringLiteral("ElAgentTreeTitleFontSize")),
                                          qRound(scalar(this, QStringLiteral("ElAgentTreeTitleFontWeight"))));
    const QFont summaryFont = makePixelFont(scalar(this, QStringLiteral("ElAgentTreeSummaryFontSize")));
    const double titleH = QFontMetricsF(titleFont).height();
    drawText(painter, QRectF(pad.left, pad.top, qMax(0.0, width() - pad.left - pad.right - 90), titleH),
             m_title, titleFont, color(QStringLiteral("TextPrimary")), int(Qt::AlignLeft | Qt::AlignVCenter), true);
    double y = pad.top + titleH + tokenThickness(QStringLiteral("ElAgentTreeHeaderMargin")).bottom;
    QList<FlatRow> rows;
    flatten(m_nodes, {}, 0, &y, &rows);
    int total = 0, done = 0;
    std::function<void(const QList<ElAgentNode>&)> count = [&](const QList<ElAgentNode>& list) {
        for (const ElAgentNode& node : list) {
            ++total;
            if (statusDot(this, node.status) == color(QStringLiteral("Success"))) ++done;
            count(node.children);
        }
    };
    count(m_nodes);
    drawText(painter, QRectF(width() - pad.right - 90, pad.top, 90, titleH),
             QStringLiteral("%1/%2").arg(done).arg(total), summaryFont, color(QStringLiteral("TextPlaceholder")),
             int(Qt::AlignRight | Qt::AlignVCenter));
    const ElThickness emptyMargin = tokenThickness(QStringLiteral("ElAgentTreeEmptyMargin"));
    if (rows.isEmpty()) {
        drawText(painter, QRectF(pad.left + emptyMargin.left, pad.top + titleH + emptyMargin.top,
                                 qMax(0.0, width() - pad.left - pad.right - emptyMargin.left - emptyMargin.right), 40),
                 localeText(QStringLiteral("el.common.noData"), QStringLiteral("无数据")),
                 makePixelFont(scalar(this, QStringLiteral("ElAgentTreeEmptyFontSize"))),
                 color(QStringLiteral("TextPlaceholder")), int(Qt::AlignCenter));
        return;
    }
    const ElThickness rPad = tokenThickness(QStringLiteral("ElAgentTreeRowPadding"));
    const double rowRadius = scalar(this, QStringLiteral("ElAgentTreeRowRadius"));
    const double arrowSize = scalar(this, QStringLiteral("ElAgentTreeArrowSize"));
    const double arrowRadius = scalar(this, QStringLiteral("ElAgentTreeExpanderRadius"));
    const ElThickness expanderMargin = tokenThickness(QStringLiteral("ElAgentTreeExpanderMargin"));
    const double dotSize = scalar(this, QStringLiteral("ElAgentTreeStatusDotSize"));
    const ElThickness dotMargin = tokenThickness(QStringLiteral("ElAgentTreeStatusGap"));
    const QFont nodeFont = makePixelFont(scalar(this, QStringLiteral("ElAgentTreeNodeTitleFontSize")),
                                         qRound(scalar(this, QStringLiteral("ElAgentTreeNodeTitleFontWeight"))));
    const QFont small = makePixelFont(scalar(this, QStringLiteral("ElAgentTreeStatusFontSize")));
    const QFont detailFont = makePixelFont(scalar(this, QStringLiteral("ElAgentTreeDetailFontSize")));
    const ElThickness detailMargin = tokenThickness(QStringLiteral("ElAgentTreeDetailMargin"));
    const ElThickness indent = tokenThickness(QStringLiteral("ElAgentTreeIndent"));
    const QFontMetricsF nfm(nodeFont);
    for (int i = 0; i < rows.size(); ++i) {
        const FlatRow& row = rows.at(i);
        if (row.rowRect.top() > height()) break;
        const bool selected = row.path == m_selectedPath;
        const bool hover = i == m_hoverRow;
        if (selected || hover) {
            paintBox(painter, row.rowRect, selected ? color(QStringLiteral("PrimaryLight9")) : color(QStringLiteral("FillLight")),
                     kTransparent, 0, rowRadius);
        }
        if (!row.node->children.isEmpty()) {
            paintBox(painter, row.expander, color(QStringLiteral("FillLight")), color(QStringLiteral("BorderLighter")),
                     tokenThickness(QStringLiteral("ElInputBorderWidth")).left, arrowRadius);
            ElIcons::paint(painter, row.expander.adjusted(3, 3, -3, -3),
                           row.node->expanded ? QStringLiteral("arrow-down") : QStringLiteral("arrow-right"),
                           color(QStringLiteral("TextSecondary")));
        }
        const double titleX = row.expander.right() + expanderMargin.right + 2;
        const double titleY = row.rowRect.top() + rPad.top;
        const double titleHrow = qMax(dotSize, nfm.height());
        const QPointF dotCenter(row.expander.right() + expanderMargin.right + 2 + dotSize / 2.0,
                                titleY + titleHrow / 2.0);
        const ElColor dotCol = statusDot(this, row.node->status);
        paintBox(painter, QRectF(dotCenter.x() - dotSize / 2.0, dotCenter.y() - dotSize / 2.0, dotSize, dotSize),
                 dotCol, kTransparent, 0, dotSize / 2.0);
        const double textX = titleX + dotSize + dotMargin.right + 2;
        double right = row.rowRect.right() - rPad.right;
        if (row.node->durationMs >= 0) {
            const QString duration = QStringLiteral("%1 ms").arg(row.node->durationMs);
            const double dw = QFontMetricsF(small).horizontalAdvance(duration);
            drawText(painter, QRectF(right - dw, titleY, dw, titleHrow), duration, small,
                     color(QStringLiteral("TextPlaceholder")), int(Qt::AlignRight | Qt::AlignVCenter));
            right -= dw + tokenThickness(QStringLiteral("ElAgentTreeDurationGap")).left;
        }
        const QString statusText = statusLabel(row.node->status);
        const double sw = QFontMetricsF(small).horizontalAdvance(statusText);
        drawText(painter, QRectF(right - sw, titleY, sw, titleHrow), statusText, small,
                 row.node->status.toLower() == QLatin1String("pending") ? color(QStringLiteral("TextPlaceholder")) : dotCol,
                 int(Qt::AlignRight | Qt::AlignVCenter));
        drawText(painter, QRectF(textX, titleY, qMax(0.0, right - sw - 8 - textX), titleHrow), row.node->title,
                 nodeFont, selected ? color(QStringLiteral("Primary")) : color(QStringLiteral("TextPrimary")),
                 int(Qt::AlignLeft | Qt::AlignVCenter), true);
        if (!row.node->detail.isEmpty()) {
            const double detailY = titleY + titleHrow + detailMargin.top;
            const double detailW = qMax(40.0, row.rowRect.right() - rPad.right - textX);
            drawText(painter, QRectF(textX, detailY, detailW, row.rowRect.bottom() - rPad.bottom - detailY),
                     row.node->detail, detailFont, color(QStringLiteral("TextSecondary")),
                     int(Qt::AlignLeft | Qt::AlignTop | Qt::TextWordWrap), false);
        }
        Q_UNUSED(indent); Q_UNUSED(arrowSize);
    }
}

void ElAgentTree::mouseMoveEvent(QMouseEvent* event) {
    const ElThickness pad = tokenThickness(QStringLiteral("ElAgentTreePadding"));
    const double headerH = QFontMetricsF(makePixelFont(scalar(this, QStringLiteral("ElAgentTreeTitleFontSize")))).height();
    double y = pad.top + headerH + tokenThickness(QStringLiteral("ElAgentTreeHeaderMargin")).bottom;
    QList<FlatRow> rows;
    flatten(m_nodes, {}, 0, &y, &rows);
    int hover = -1;
    for (int i = 0; i < rows.size(); ++i) {
        if (rows.at(i).rowRect.contains(event->position())) { hover = i; break; }
    }
    if (hover != m_hoverRow) {
        m_hoverRow = hover;
        setCursor(hover >= 0 ? Qt::PointingHandCursor : Qt::ArrowCursor);
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void ElAgentTree::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        const ElThickness pad = tokenThickness(QStringLiteral("ElAgentTreePadding"));
        const double headerH = QFontMetricsF(makePixelFont(scalar(this, QStringLiteral("ElAgentTreeTitleFontSize")))).height();
        double y = pad.top + headerH + tokenThickness(QStringLiteral("ElAgentTreeHeaderMargin")).bottom;
        QList<FlatRow> rows;
        flatten(m_nodes, {}, 0, &y, &rows);
        for (const FlatRow& row : rows) {
            if (row.rowRect.contains(event->position())) {
                if (row.expander.adjusted(-2, -2, 2, 2).contains(event->position()) && !row.node->children.isEmpty()) {
                    togglePath(row.path);
                } else {
                    m_selectedPath = row.path;
                    emit agentSelected(m_selectedPath);
                    update();
                }
                event->accept();
                return;
            }
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

void ElAgentTree::leaveEvent(QEvent* event) {
    if (m_hoverRow != -1) { m_hoverRow = -1; update(); }
    ElWidget::leaveEvent(event);
}

} // namespace ElPlus
