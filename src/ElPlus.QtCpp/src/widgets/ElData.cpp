#include "ElPlus/ElData.h"
#include "ElPlus/ElIcons.h"
#include "ElPlus/ElPainting.h"

#include <QCursor>
#include <QFontMetricsF>
#include <QKeyEvent>
#include <QMouseEvent>
#include <QPainter>
#include <QPainterPath>
#include <QResizeEvent>
#include <QTimer>
#include <QWheelEvent>
#include <algorithm>
#include <numeric>

namespace ElPlus {

namespace {

const ElColor kTransparent(0, 0, 0, 0);

double scalar(const ElWidget* w, const QString& key) {
    const ElTokenValue value = w->token(key);
    return value.kind == ElTokenKind::Number ? value.number
         : value.kind == ElTokenKind::Thickness ? value.thickness.left : 0.0;
}

} // namespace

// ═══════════════════════════════════════════════════════════════════════════
// ElTable
// ═══════════════════════════════════════════════════════════════════════════
ElTable::ElTable(const QList<ElTableColumn>& columns, const QList<ElTableRow>& rows,
                 QWidget* parent)
    : ElWidget(parent), m_columns(columns), m_rows(rows) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Preferred);
    setMouseTracking(true);
}

void ElTable::setColumns(const QList<ElTableColumn>& columns) {
    m_columns = columns;
    m_scroll = 0;
    updateGeometry();
    update();
}

void ElTable::setRows(const QList<ElTableRow>& rows) {
    m_rows = rows;
    m_currentRow = -1;
    m_hoverRow = -1;
    m_scroll = 0;
    updateGeometry();
    update();
}

void ElTable::setData(const QList<QStringList>& rows) {
    QList<ElTableRow> converted;
    for (const QStringList& cells : rows) converted.append(ElTableRow(cells));
    setRows(converted);
}

void ElTable::setCurrentRow(int row) {
    const int next = (row >= 0 && row < m_rows.size()) ? row : -1;
    if (next == m_currentRow) return;
    m_currentRow = next;
    emit currentRowChanged(m_currentRow);
    update();
}

void ElTable::setScrollOffset(double offset) {
    const double clamped = qBound(0.0, offset, maxScroll());
    if (qFuzzyCompare(clamped + 1.0, m_scroll + 1.0)) return;
    m_scroll = clamped;
    update();
}

double ElTable::maxScroll() const {
    const double borderWidth = tokenThickness(QStringLiteral("ElTableBorderWidth")).left;
    const double viewportH = height() - borderWidth * 2 - (m_showHeader ? headerHeight() : 0.0);
    const double contentH = m_rows.size() * rowHeight();
    return qMax(0.0, contentH - qMax(0.0, viewportH));
}

double ElTable::rowHeight() const {
    return scalar(this, QStringLiteral("ElTableRowHeight") + sizeVariant());
}

double ElTable::headerHeight() const {
    return scalar(this, QStringLiteral("ElTableHeaderHeight"));
}

double ElTable::cellPadding() const {
    return scalar(this, QStringLiteral("ElTableCellPadding") + sizeVariant());
}

QList<double> ElTable::columnWidths() const {
    QList<double> widths;
    const double borderWidth = tokenThickness(QStringLiteral("ElTableBorderWidth")).left;
    const double available = qMax(1.0, width() - borderWidth * 2);
    double fixedSum = 0;
    int autoCount = 0;
    for (const ElTableColumn& column : m_columns) {
        if (column.width > 0) {
            widths.append(column.width);
            fixedSum += column.width;
        } else {
            widths.append(-1);
            ++autoCount;
        }
    }
    if (autoCount > 0) {
        double minSum = 0;
        for (int i = 0; i < m_columns.size(); ++i) {
            if (widths.at(i) < 0) minSum += qMax(40.0, m_columns.at(i).minWidth);
        }
        const double autoWidth = qMax(minSum / autoCount, (available - fixedSum) / autoCount);
        for (double& w : widths) {
            if (w < 0) w = autoWidth;
        }
    }
    const double total = std::accumulate(widths.begin(), widths.end(), 0.0);
    if (total > 0 && total != available) {
        const double scale = available / total;
        for (double& w : widths) w *= scale;
    }
    return widths;
}

QSize ElTable::sizeHint() const {
    const double borderWidth = tokenThickness(QStringLiteral("ElTableBorderWidth")).left;
    const double height = borderWidth * 2 + (m_showHeader ? headerHeight() : 0.0)
        + (m_rows.isEmpty() ? rowHeight() : m_rows.size() * rowHeight());
    return QSize(520, qRound(height));
}

void ElTable::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const double radius = scalar(this, QStringLiteral("ElTableRadius"));
    const double borderWidth = tokenThickness(QStringLiteral("ElTableBorderWidth")).left;
    const double highlight = tokenNumber(QStringLiteral("ElHighlightSubtleOpacity"));
    paintSurface(painter, rect.adjusted(0.5, 0.5, -0.5, -0.5), color(QStringLiteral("BgBase")),
                 color(QStringLiteral("BorderLighter")), borderWidth, radius,
                 tokenShadow(QStringLiteral("ElCardShadow")), highlight);

    const QList<double> widths = columnWidths();
    const QFont headerFont = makePixelFont(tokenNumber(QStringLiteral("ElFontSizeBase")),
                                           qRound(scalar(this, QStringLiteral("ElTableHeaderFontWeight"))));
    const QFont cellFont = makeFont(QStringLiteral("ElTableFontSize") + sizeVariant());
    const QFontMetricsF hm(headerFont), cm(cellFont);
    const double headerH = headerHeight();
    const double rowH = rowHeight();
    const double pad = cellPadding();
    const ElThickness cellBorder = tokenThickness(QStringLiteral("ElTableCellBorderThickness"));
    const ElThickness rowBorder = tokenThickness(QStringLiteral("ElTableRowBorderThickness"));
    const ElColor lineColor = color(QStringLiteral("BorderLighter"));
    const double left = rect.left() + borderWidth;
    const double right = rect.right() - borderWidth;
    const double top = rect.top() + borderWidth;

    painter->save();
    painter->setClipPath(roundedPath(rect.adjusted(borderWidth, borderWidth, -borderWidth, -borderWidth),
                                     qMax(0.0, radius - borderWidth)));
    if (m_showHeader) {
        painter->fillRect(QRectF(left, top, right - left, headerH),
                          color(QStringLiteral("FillLight")).toQColor());
        double x = left;
        for (int col = 0; col < m_columns.size() && col < widths.size(); ++col) {
            const ElTableColumn& column = m_columns.at(col);
            const double w = widths.at(col);
            const bool sorted = !m_sortProp.isEmpty() && m_sortProp == column.prop;
            double textRight = x + w - pad;
            if (column.sortable) {
                const double icon = scalar(this, QStringLiteral("ElTableSortIconSize"));
                const QRectF arrowRect(x + w - pad - icon, top + (headerH - icon) / 2.0, icon, icon);
                ElIcons::paint(painter, arrowRect, sorted && m_sortOrder == QLatin1String("descending")
                                                       ? QStringLiteral("caret-bottom")
                                                       : QStringLiteral("caret-top"),
                               sorted ? color(QStringLiteral("Primary")) : color(QStringLiteral("TextPlaceholder")));
                textRight -= icon + 2;
            }
            drawText(painter, QRectF(x + pad, top, qMax(0.0, textRight - x - pad), headerH),
                     column.label, headerFont, color(QStringLiteral("TextPrimary")),
                     int(column.align | Qt::AlignVCenter), true);
            if (m_border && col > 0) {
                painter->fillRect(QRectF(x, top, cellBorder.left > 0 ? cellBorder.left : 1.0, headerH),
                                  lineColor.toQColor());
            }
            x += w;
        }
        if (rowBorder.bottom > 0) {
            painter->fillRect(QRectF(left, top + headerH - rowBorder.bottom, right - left, rowBorder.bottom),
                              lineColor.toQColor());
        }
    }
    const double rowsTop = top + (m_showHeader ? headerH : 0.0);
    const double rowsBottom = rect.bottom() - borderWidth;
    const double scroll = qBound(0.0, m_scroll, maxScroll());
    const QRectF rowsViewport(left, rowsTop, right - left, qMax(0.0, rowsBottom - rowsTop));
    if (m_rows.isEmpty()) {
        drawText(painter, rowsViewport,
                 localeText(QStringLiteral("el.common.noData"), QStringLiteral("无数据")),
                 cellFont, color(QStringLiteral("TextPlaceholder")), int(Qt::AlignCenter));
    } else {
        painter->save();
        painter->setClipRect(rowsViewport, Qt::IntersectClip);
        double y = rowsTop - scroll;
        for (int row = 0; row < m_rows.size(); ++row) {
            if (y + rowH <= rowsTop || y >= rowsBottom) {
                y += rowH;
                continue;
            }
            if (row == m_currentRow) {
                painter->fillRect(QRectF(left, y, right - left, rowH),
                                  color(QStringLiteral("PrimaryLight9")).toQColor());
            } else if (row == m_hoverRow) {
                painter->fillRect(QRectF(left, y, right - left, rowH),
                                  color(QStringLiteral("FillLight")).toQColor());
            } else if (m_stripe && row % 2 == 1) {
                painter->fillRect(QRectF(left, y, right - left, rowH),
                                  color(QStringLiteral("FillLighter")).toQColor());
            }
            double x = left;
            for (int col = 0; col < m_columns.size() && col < widths.size(); ++col) {
                const double w = widths.at(col);
                const QString text = m_rows.at(row).cell(col);
                drawText(painter, QRectF(x + pad, y, qMax(0.0, w - pad * 2), rowH), text, cellFont,
                         color(QStringLiteral("TextRegular")),
                         int(m_columns.at(col).align | Qt::AlignVCenter), true);
                if (m_border && col > 0) {
                    painter->fillRect(QRectF(x, y, cellBorder.left > 0 ? cellBorder.left : 1.0, rowH),
                                      lineColor.toQColor());
                }
                x += w;
            }
            if (rowBorder.bottom > 0 && row < m_rows.size() - 1) {
                painter->fillRect(QRectF(left, y + rowH - rowBorder.bottom, right - left, rowBorder.bottom),
                                  lineColor.toQColor());
            }
            y += rowH;
        }
        painter->restore();
    }
    painter->restore();
    Q_UNUSED(hm); Q_UNUSED(cm);
}

void ElTable::wheelEvent(QWheelEvent* event) {
    const double maxS = maxScroll();
    if (maxS <= 0) {
        ElWidget::wheelEvent(event);
        return;
    }
    const double step = rowHeight();
    m_scroll = qBound(0.0, m_scroll - event->angleDelta().y() / 120.0 * step * 3.0, maxS);
    update();
    event->accept();
}

void ElTable::mouseMoveEvent(QMouseEvent* event) {
    const double headerH = m_showHeader ? headerHeight() : 0.0;
    const double rowH = rowHeight();
    const double borderWidth = tokenThickness(QStringLiteral("ElTableBorderWidth")).left;
    const double rowsTop = borderWidth + headerH;
    const double rowsBottom = height() - borderWidth;
    const double scroll = qBound(0.0, m_scroll, maxScroll());
    const QPointF pos = event->position();
    int row = -1;
    if (pos.y() >= rowsTop && pos.y() <= rowsBottom) {
        row = int((pos.y() - rowsTop + scroll) / qMax(1.0, rowH));
    }
    m_hoverRow = (row >= 0 && row < m_rows.size()) ? row : -1;
    update();
    ElWidget::mouseMoveEvent(event);
}

void ElTable::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        const double borderWidth = tokenThickness(QStringLiteral("ElTableBorderWidth")).left;
        const double headerH = m_showHeader ? headerHeight() : 0.0;
        const QPointF pos = event->position();
        if (m_showHeader && pos.y() >= borderWidth && pos.y() < borderWidth + headerH) {
            const QList<double> widths = columnWidths();
            double x = borderWidth;
            for (int col = 0; col < m_columns.size() && col < widths.size(); ++col) {
                if (pos.x() >= x && pos.x() < x + widths.at(col)) {
                    ElTableColumn& column = m_columns[col];
                    if (column.sortable) {
                        if (m_sortProp == column.prop && m_sortOrder == QLatin1String("ascending")) {
                            m_sortOrder = QStringLiteral("descending");
                        } else {
                            m_sortProp = column.prop;
                            m_sortOrder = QStringLiteral("ascending");
                        }
                        const bool ascending = m_sortOrder == QLatin1String("ascending");
                        std::stable_sort(m_rows.begin(), m_rows.end(), [col, ascending](const ElTableRow& a, const ElTableRow& b) {
                            const int cmp = QString::localeAwareCompare(a.cell(col), b.cell(col));
                            return ascending ? cmp < 0 : cmp > 0;
                        });
                        emit sortChanged(m_sortProp, m_sortOrder);
                        update();
                    }
                    break;
                }
                x += widths.at(col);
            }
            event->accept();
            return;
        }
        const double rowH = rowHeight();
        const double rowsTop = borderWidth + headerH;
        const double rowsBottom = height() - borderWidth;
        const double scroll = qBound(0.0, m_scroll, maxScroll());
        const int row = (pos.y() >= rowsTop && pos.y() <= rowsBottom)
            ? int((pos.y() - rowsTop + scroll) / qMax(1.0, rowH)) : -1;
        if (row >= 0 && row < m_rows.size()) {
            setCurrentRow(row);
            emit rowClicked(row);
            event->accept();
            return;
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElDescriptions
// ═══════════════════════════════════════════════════════════════════════════
ElDescriptions::ElDescriptions(int columns, QWidget* parent)
    : ElWidget(parent), m_columns(qMax(1, columns)) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Preferred);
}

void ElDescriptions::addItem(const ElDescriptionsItem& item) {
    m_items.append(item);
    updateGeometry();
    update();
}

void ElDescriptions::addItem(const QString& label, const QString& value, int span) {
    addItem(ElDescriptionsItem(label, value, span));
}

void ElDescriptions::setItems(const QList<ElDescriptionsItem>& items) {
    m_items = items;
    updateGeometry();
    update();
}

void ElDescriptions::setColumns(int columns) { m_columns = qMax(1, columns); updateGeometry(); update(); }

QSize ElDescriptions::sizeHint() const {
    const double padding = scalar(this, QStringLiteral("ElDescriptionsCellPadding") + sizeVariant());
    const QFont font = makeFont(QStringLiteral("ElDescriptionsFontSize") + sizeVariant());
    const double rowH = QFontMetricsF(font).height() + padding * 2;
    const int rows = (m_items.size() + m_columns - 1) / qMax(1, m_columns);
    return QSize(520, qRound(rows * rowH + scalar(this, QStringLiteral("ElDescriptionsBorderWidth")) * 2));
}

void ElDescriptions::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const double radius = scalar(this, QStringLiteral("ElDescriptionsRadius"));
    const double borderWidth = tokenThickness(QStringLiteral("ElDescriptionsBorderWidth")).left;
    paintBox(painter, rect, color(QStringLiteral("BgBase")), color(QStringLiteral("BorderLighter")),
             borderWidth, radius);
    if (m_items.isEmpty()) return;

    const QFont font = makeFont(QStringLiteral("ElDescriptionsFontSize") + sizeVariant());
    const QFont labelFont = makeFont(QStringLiteral("ElDescriptionsFontSize") + sizeVariant(),
                                     qRound(scalar(this, QStringLiteral("ElDescriptionsLabelFontWeight"))));
    const QFontMetricsF metrics(font);
    const double padding = scalar(this, QStringLiteral("ElDescriptionsCellPadding") + sizeVariant());
    const double rowH = metrics.height() + padding * 2;
    const double left = rect.left() + borderWidth;
    const double top = rect.top() + borderWidth;
    const double availW = rect.width() - borderWidth * 2;
    const double colW = availW / m_columns;
    const double labelRatio = 0.34;
    const ElColor lineColor = color(QStringLiteral("BorderLighter"));

    painter->save();
    painter->setClipPath(roundedPath(rect.adjusted(borderWidth, borderWidth, -borderWidth, -borderWidth),
                                     qMax(0.0, radius - borderWidth)));
    int index = 0;
    int row = 0;
    int cursor = 0;
    while (index < m_items.size()) {
        const ElDescriptionsItem& item = m_items.at(index);
        const int span = qBound(1, item.span, m_columns - cursor);
        const double cellLeft = left + cursor * colW;
        const double cellW = colW * span;
        const double y = top + row * rowH;
        const double labelW = span == 1 ? cellW * labelRatio : qMin(colW * labelRatio, cellW * 0.4);
        if (m_border) {
            painter->fillRect(QRectF(cellLeft, y, labelW, rowH), color(QStringLiteral("FillLight")).toQColor());
            painter->fillRect(QRectF(cellLeft + labelW, y, cellW - labelW, rowH),
                              color(QStringLiteral("BgBase")).toQColor());
            if (cursor > 0) {
                painter->fillRect(QRectF(cellLeft, y, 1, rowH), lineColor.toQColor());
            }
            if (row > 0) {
                painter->fillRect(QRectF(cellLeft, y, cellW, 1), lineColor.toQColor());
            }
            painter->fillRect(QRectF(cellLeft + labelW, y, 1, rowH), lineColor.toQColor());
        }
        drawText(painter, QRectF(cellLeft + padding, y, qMax(0.0, labelW - padding * 2), rowH),
                 item.label, labelFont, color(QStringLiteral("TextSecondary")),
                 int(Qt::AlignLeft | Qt::AlignVCenter), true);
        drawText(painter, QRectF(cellLeft + labelW + padding, y, qMax(0.0, cellW - labelW - padding * 2), rowH),
                 item.value, font, color(QStringLiteral("TextPrimary")),
                 int(Qt::AlignLeft | Qt::AlignVCenter), true);
        cursor += span;
        ++index;
        if (cursor >= m_columns) {
            cursor = 0;
            ++row;
        }
    }
    painter->restore();
    Q_UNUSED(availW);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElTimeline
// ═══════════════════════════════════════════════════════════════════════════
ElTimeline::ElTimeline(QWidget* parent) : ElWidget(parent) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Preferred);
}

void ElTimeline::addItem(const ElTimelineItem& item) {
    m_items.append(item);
    updateGeometry();
    update();
}

void ElTimeline::addItem(const QString& content, const QString& timestamp) {
    addItem(ElTimelineItem(content, timestamp));
}

void ElTimeline::setItems(const QList<ElTimelineItem>& items) {
    m_items = items;
    updateGeometry();
    update();
}

QSize ElTimeline::sizeHint() const {
    const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElTimelineFontSize")));
    const QFontMetricsF metrics(font);
    const double itemMargin = tokenThickness(QStringLiteral("ElTimelineItemMargin")).bottom;
    const double itemH = qMax(metrics.height(), scalar(this, QStringLiteral("ElTimelineNodeSize"))) + itemMargin;
    return QSize(360, qRound(qMax(1, m_items.size()) * itemH));
}

void ElTimeline::paintContent(QPainter* painter) {
    const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElTimelineFontSize")));
    const QFont tsFont = makePixelFont(tokenNumber(QStringLiteral("ElTimelineTimestampFontSize")));
    const QFontMetricsF fm(font), tm(tsFont);
    const double nodeSize = scalar(this, QStringLiteral("ElTimelineNodeSize"));
    const double nodeBorder = tokenNumber(QStringLiteral("ElTimelineNodeBorderWidth"));
    const double lineWidth = scalar(this, QStringLiteral("ElTimelineLineWidth"));
    const double contentGap = scalar(this, QStringLiteral("ElTimelineContentGap"));
    const double timestampW = scalar(this, QStringLiteral("ElTimelineTimestampWidth"));
    const double timestampGap = scalar(this, QStringLiteral("ElTimelineTimestampGap"));
    const double itemMargin = tokenThickness(QStringLiteral("ElTimelineItemMargin")).bottom;
    const double lineMargin = scalar(this, QStringLiteral("ElTimelineLineMargin"));
    const double contentPad = scalar(this, QStringLiteral("ElTimelineContentPadding"));
    const ElColor lineColor = color(QStringLiteral("BorderLighter"));
    const double nodeX = timestampW > 0 ? timestampW + timestampGap : contentPad;
    const double contentX = nodeX + nodeSize + contentGap;
    double y = 0;
    for (int i = 0; i < m_items.size(); ++i) {
        const ElTimelineItem& item = m_items.at(i);
        const double contentH = fm.height();
        const double itemH = qMax(contentH, nodeSize) + itemMargin;
        const double centerY = y + qMax(contentH, nodeSize) / 2.0;
        if (i < m_items.size() - 1) {
            painter->fillRect(QRectF(nodeX + nodeSize / 2.0 - lineWidth / 2.0,
                                     centerY + nodeSize / 2.0 - lineMargin,
                                     lineWidth, itemH - nodeSize / 2.0 + lineMargin + itemMargin / 2.0),
                              lineColor.toQColor());
        }
        const QRectF nodeRect(nodeX + nodeSize / 2.0 - nodeSize / 2.0, centerY - nodeSize / 2.0,
                              nodeSize, nodeSize);
        const ElColor accent = item.success ? color(QStringLiteral("Success"))
                                            : color(QStringLiteral("Primary"));
        paintBox(painter, nodeRect, item.success ? accent : color(QStringLiteral("BgBase")),
                 accent, nodeBorder, nodeSize / 2.0);
        drawText(painter, QRectF(contentX, centerY - contentH / 2.0,
                                 qMax(0.0, width() - contentX - contentPad), contentH),
                 item.content, font, color(QStringLiteral("TextRegular")),
                 int(Qt::AlignLeft | Qt::AlignVCenter), true);
        if (!item.timestamp.isEmpty()) {
            drawText(painter, QRectF(0, centerY - tm.height() / 2.0, timestampW - 4, tm.height()),
                     item.timestamp, tsFont, color(QStringLiteral("TextSecondary")),
                     int(Qt::AlignRight | Qt::AlignVCenter), true);
        }
        y += itemH;
    }
}

// ═══════════════════════════════════════════════════════════════════════════
// ElImage
// ═══════════════════════════════════════════════════════════════════════════
ElImage::ElImage(const QString& src, QWidget* parent) : ElWidget(parent) {
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Fixed);
    setSrc(src);
}

void ElImage::setSrc(const QString& path) {
    m_src = path;
    m_pixmap = QPixmap();
    if (!path.isEmpty()) m_pixmap.load(path);
    updateGeometry();
    update();
}

void ElImage::setAlt(const QString& alt) { m_alt = alt; update(); }
void ElImage::setFit(ElImageFit fit) { m_fit = fit; update(); }

QSize ElImage::sizeHint() const {
    if (!m_pixmap.isNull()) {
        return QSize(qMin(320, m_pixmap.width()), qMin(240, m_pixmap.height()));
    }
    return QSize(180, 120);
}

void ElImage::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const double radius = scalar(this, QStringLiteral("ElImageRadius"));
    painter->save();
    painter->setClipPath(roundedPath(rect, radius));
    if (!m_pixmap.isNull()) {
        painter->fillRect(rect, color(QStringLiteral("FillLight")).toQColor());
        const QSizeF targetSize = rect.size();
        const QSizeF pixSize = m_pixmap.size();
        QSizeF drawSize = targetSize;
        if (m_fit == ElImageFit::Contain) {
            const double scale = qMin(targetSize.width() / pixSize.width(), targetSize.height() / pixSize.height());
            drawSize = pixSize * scale;
        } else if (m_fit == ElImageFit::Cover) {
            const double scale = qMax(targetSize.width() / pixSize.width(), targetSize.height() / pixSize.height());
            drawSize = pixSize * scale;
        } else if (m_fit == ElImageFit::ScaleDown) {
            const double scale = qMin(1.0, qMin(targetSize.width() / pixSize.width(), targetSize.height() / pixSize.height()));
            drawSize = pixSize * scale;
        }
        QRectF target(0, 0, drawSize.width(), drawSize.height());
        target.moveCenter(rect.center());
        painter->drawPixmap(target, m_pixmap, QRectF(m_pixmap.rect()));
    } else {
        paintBox(painter, rect, color(QStringLiteral("FillLight")), color(QStringLiteral("BorderLighter")),
                 tokenThickness(QStringLiteral("ElInputBorderWidth")).left > 0
                     ? tokenThickness(QStringLiteral("ElInputBorderWidth")).left : 1.0,
                 radius);
        const double iconSize = scalar(this, QStringLiteral("ElImagePlaceholderIconSize"));
        QRectF iconRect(0, 0, iconSize, iconSize);
        iconRect.moveCenter(QPointF(rect.center().x(), rect.center().y() - 8));
        ElIcons::paint(painter, iconRect, QStringLiteral("picture"), color(QStringLiteral("TextPlaceholder")));
        if (!m_alt.isEmpty()) {
            const QFont font = makePixelFont(scalar(this, QStringLiteral("ElImageErrorFontSize")));
            drawText(painter, QRectF(rect.left(), iconRect.bottom() + 4, rect.width(), QFontMetricsF(font).height()),
                     m_alt, font, color(QStringLiteral("TextSecondary")), int(Qt::AlignCenter), true);
        }
    }
    painter->restore();
}

// ═══════════════════════════════════════════════════════════════════════════
// ElCarousel
// ═══════════════════════════════════════════════════════════════════════════
ElCarousel::ElCarousel(QWidget* parent) : ElWidget(parent) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Fixed);
    setMouseTracking(true);
    setFixedHeight(qRound(tokenNumber(QStringLiteral("ElCarouselHeight"))));
    m_timer = new QTimer(this);
    m_timer->setInterval(m_interval);
    connect(m_timer, &QTimer::timeout, this, [this]() {
        if (!m_items.isEmpty()) {
            setCurrentIndex((m_index + 1) % m_items.size());
        }
    });
    updateTimer();
}

int ElCarousel::addItem(const QString& text) {
    ElCarouselItem item;
    item.text = text;
    m_items.append(item);
    if (m_items.size() == 1) m_index = 0;
    syncWidgets();
    updateTimer();
    updateGeometry();
    update();
    return m_items.size() - 1;
}

int ElCarousel::addItem(QWidget* widget) {
    if (widget == nullptr) return -1;
    ElCarouselItem item(widget);
    widget->setParent(this);
    m_items.append(item);
    if (m_items.size() == 1) m_index = 0;
    syncWidgets();
    updateTimer();
    updateGeometry();
    update();
    return m_items.size() - 1;
}

void ElCarousel::addItem(const ElCarouselItem& item) {
    m_items.append(item);
    if (item.widget != nullptr) {
        item.widget->setParent(this);
    }
    if (m_items.size() == 1) m_index = 0;
    syncWidgets();
    updateTimer();
    updateGeometry();
    update();
}

void ElCarousel::setCurrentIndex(int index) {
    if (m_items.isEmpty()) return;
    const int next = (index % m_items.size() + m_items.size()) % m_items.size();
    if (next == m_index) return;
    m_index = next;
    syncWidgets();
    emit indexChanged(m_index);
    update();
}

void ElCarousel::setAutoplay(bool autoplay) { m_autoplay = autoplay; updateTimer(); }
void ElCarousel::setInterval(int ms) { m_interval = qMax(1, ms); m_timer->setInterval(m_interval); }

void ElCarousel::updateTimer() {
    if (m_autoplay && m_items.size() > 1) {
        if (!m_timer->isActive()) m_timer->start();
    } else {
        m_timer->stop();
    }
}

void ElCarousel::syncWidgets() {
    for (int i = 0; i < m_items.size(); ++i) {
        const ElCarouselItem& item = m_items.at(i);
        if (item.widget != nullptr) {
            item.widget->setVisible(i == m_index);
            if (i == m_index) item.widget->setGeometry(rect());
        }
    }
}

QRectF ElCarousel::prevRect() const {
    const double size = scalar(this, QStringLiteral("ElCarouselArrowSize"));
    const double margin = scalar(this, QStringLiteral("ElCarouselArrowMargin"));
    return QRectF(margin, (height() - size) / 2.0, size, size);
}

QRectF ElCarousel::nextRect() const {
    const double size = scalar(this, QStringLiteral("ElCarouselArrowSize"));
    const double margin = scalar(this, QStringLiteral("ElCarouselArrowMargin"));
    return QRectF(width() - margin - size, (height() - size) / 2.0, size, size);
}

QList<QRectF> ElCarousel::indicatorRects() const {
    QList<QRectF> result;
    const double size = scalar(this, QStringLiteral("ElCarouselIndicatorSize"));
    const double activeW = scalar(this, QStringLiteral("ElCarouselIndicatorActiveWidth"));
    const double gap = scalar(this, QStringLiteral("ElCarouselIndicatorGap"));
    const double margin = scalar(this, QStringLiteral("ElCarouselIndicatorMargin"));
    double total = 0;
    for (int i = 0; i < m_items.size(); ++i) total += (i == m_index ? activeW : size);
    total += gap * qMax(0, m_items.size() - 1);
    double x = (width() - total) / 2.0;
    const double y = height() - margin - size;
    for (int i = 0; i < m_items.size(); ++i) {
        const double w = i == m_index ? activeW : size;
        result.append(QRectF(x, y, w, size));
        x += w + gap;
    }
    return result;
}

QSize ElCarousel::sizeHint() const {
    return QSize(400, qRound(tokenNumber(QStringLiteral("ElCarouselHeight"))));
}

void ElCarousel::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    syncWidgets();
}

void ElCarousel::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const double radius = scalar(this, QStringLiteral("ElCarouselRadius"));
    paintBox(painter, rect, color(QStringLiteral("FillLight")), color(QStringLiteral("BorderLighter")),
             tokenThickness(QStringLiteral("ElInputBorderWidth")).left, radius);
    painter->save();
    painter->setClipPath(roundedPath(rect, radius));
    if (!m_items.isEmpty() && m_index >= 0 && m_index < m_items.size()) {
        const ElCarouselItem& item = m_items.at(m_index);
        if (item.widget == nullptr) {
            const QFont font = makePixelFont(24);
            drawText(painter, rect, item.text, font, color(QStringLiteral("TextPrimary")),
                     int(Qt::AlignCenter), true);
        }
    }
    painter->restore();
    if (m_items.size() > 1) {
        auto drawArrow = [&](const QRectF& r, const QString& icon, bool hovered) {
            paintSurface(painter, r, hovered ? color(QStringLiteral("Primary")) : color(QStringLiteral("BgBase")),
                         color(QStringLiteral("BorderLighter")),
                         tokenThickness(QStringLiteral("ElInputBorderWidth")).left,
                         scalar(this, QStringLiteral("ElCarouselArrowRadius")), ElShadow{}, 0.0);
            const double iconSize = scalar(this, QStringLiteral("ElCarouselArrowIconSize"));
            QRectF iconRect(0, 0, iconSize, iconSize);
            iconRect.moveCenter(r.center());
            ElIcons::paint(painter, iconRect, icon,
                           hovered ? color(QStringLiteral("White")) : color(QStringLiteral("TextRegular")));
        };
        drawArrow(prevRect(), QStringLiteral("arrow-left"), m_hoverArrow == 0);
        drawArrow(nextRect(), QStringLiteral("arrow-right"), m_hoverArrow == 1);
        const QList<QRectF> indicators = indicatorRects();
        for (int i = 0; i < indicators.size(); ++i) {
            const QRectF r = indicators.at(i);
            paintBox(painter, r, i == m_index ? color(QStringLiteral("Primary"))
                                              : color(QStringLiteral("Border")),
                     kTransparent, 0, scalar(this, QStringLiteral("ElCarouselIndicatorRadius")));
        }
    }
}

void ElCarousel::mouseMoveEvent(QMouseEvent* event) {
    int hoverArrow = -1;
    if (prevRect().contains(event->position())) hoverArrow = 0;
    else if (nextRect().contains(event->position())) hoverArrow = 1;
    if (hoverArrow != m_hoverArrow) {
        m_hoverArrow = hoverArrow;
        setCursor(hoverArrow >= 0 ? Qt::PointingHandCursor : Qt::ArrowCursor);
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void ElCarousel::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && !m_items.isEmpty()) {
        if (prevRect().contains(event->position())) {
            setCurrentIndex(m_index - 1);
            event->accept();
            return;
        }
        if (nextRect().contains(event->position())) {
            setCurrentIndex(m_index + 1);
            event->accept();
            return;
        }
        const QList<QRectF> indicators = indicatorRects();
        for (int i = 0; i < indicators.size(); ++i) {
            if (indicators.at(i).contains(event->position())) {
                setCurrentIndex(i);
                event->accept();
                return;
            }
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElTree
// ═══════════════════════════════════════════════════════════════════════════
ElTree::ElTree(const QList<ElTreeNode>& nodes, QWidget* parent)
    : ElWidget(parent), m_nodes(nodes) {
    setSizePolicy(QSizePolicy::Preferred, QSizePolicy::Preferred);
}

void ElTree::setNodes(const QList<ElTreeNode>& nodes) { m_nodes = nodes; m_scroll = 0; updateGeometry(); update(); }
void ElTree::addNode(const ElTreeNode& node) { m_nodes.append(node); updateGeometry(); update(); }

void ElTree::setScrollOffset(double offset) {
    const double clamped = qBound(0.0, offset, maxScroll());
    if (qFuzzyCompare(clamped + 1.0, m_scroll + 1.0)) return;
    m_scroll = clamped;
    update();
}

double ElTree::maxScroll() const {
    QList<FlatRow> rows;
    const_cast<ElTree*>(this)->flatten(const_cast<QList<ElTreeNode>&>(m_nodes), 0, &rows);
    const double rowH = scalar(this, QStringLiteral("ElTreeNodeHeight") + sizeVariant());
    const double borderWidth = tokenThickness(QStringLiteral("ElTreeBorderWidth")).left;
    const double viewportH = qMax(0.0, height() - borderWidth * 2);
    return qMax(0.0, rows.size() * rowH - viewportH);
}

void ElTree::collectChecked(const QList<ElTreeNode>& nodes, QStringList* keys) const {
    for (const ElTreeNode& node : nodes) {
        if (node.checked) keys->append(node.key);
        collectChecked(node.children, keys);
    }
}

QStringList ElTree::checkedKeys() const {
    QStringList keys;
    collectChecked(m_nodes, &keys);
    return keys;
}

void ElTree::setCheckedKeys(const QStringList& keys) {
    std::function<void(QList<ElTreeNode>&)> walk = [&](QList<ElTreeNode>& nodes) {
        for (ElTreeNode& node : nodes) {
            node.checked = keys.contains(node.key);
            walk(node.children);
        }
    };
    walk(m_nodes);
    update();
}

void ElTree::flatten(QList<ElTreeNode>& nodes, int depth, QList<FlatRow>* out) {
    for (ElTreeNode& node : nodes) {
        FlatRow row;
        row.node = &node;
        row.depth = depth;
        row.hasChildren = !node.children.isEmpty();
        out->append(row);
        if (node.expanded) {
            flatten(node.children, depth + 1, out);
        }
    }
}

QSize ElTree::sizeHint() const {
    QList<FlatRow> rows;
    const_cast<ElTree*>(this)->flatten(const_cast<QList<ElTreeNode>&>(m_nodes), 0, &rows);
    const double rowH = scalar(this, QStringLiteral("ElTreeNodeHeight") + sizeVariant());
    return QSize(260, qRound(qMax(1, rows.size()) * rowH + 8));
}

void ElTree::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const double radius = scalar(this, QStringLiteral("ElTreeRadius"));
    const double borderWidth = tokenThickness(QStringLiteral("ElTreeBorderWidth")).left;
    paintBox(painter, rect, color(QStringLiteral("BgBase")), color(QStringLiteral("BorderLighter")),
             borderWidth, radius);
    QList<FlatRow> rows;
    const_cast<ElTree*>(this)->flatten(const_cast<QList<ElTreeNode>&>(m_nodes), 0, &rows);
    if (rows.isEmpty()) {
        const QFont font = makePixelFont(scalar(this, QStringLiteral("ElTreeEmptyFontSize")));
        drawText(painter, rect, localeText(QStringLiteral("el.common.noData"), QStringLiteral("无数据")),
                 font, color(QStringLiteral("TextPlaceholder")), int(Qt::AlignCenter));
        return;
    }
    const double rowH = scalar(this, QStringLiteral("ElTreeNodeHeight") + sizeVariant());
    const double indent = scalar(this, QStringLiteral("ElTreeIndent"));
    const double expander = scalar(this, QStringLiteral("ElTreeExpanderSize"));
    const double expanderGap = scalar(this, QStringLiteral("ElTreeExpanderGap"));
    const double checkbox = scalar(this, QStringLiteral("ElTreeCheckboxSize"));
    const double checkboxGap = scalar(this, QStringLiteral("ElTreeCheckboxGap"));
    const ElThickness nodePad = tokenThickness(QStringLiteral("ElTreeNodePadding"));
    const QFont font = makeFont(QStringLiteral("ElTreeFontSize") + sizeVariant());
    const QFontMetricsF fm(font);
    const double scroll = qBound(0.0, m_scroll, maxScroll());
    const QRectF rowsViewport(rect.left() + borderWidth, rect.top() + borderWidth,
                              qMax(0.0, rect.width() - borderWidth * 2),
                              qMax(0.0, rect.height() - borderWidth * 2));
    double y = rowsViewport.top() - scroll;
    painter->save();
    painter->setClipPath(roundedPath(rect.adjusted(borderWidth, borderWidth, -borderWidth, -borderWidth),
                                     qMax(0.0, radius - borderWidth)));
    painter->setClipRect(rowsViewport, Qt::IntersectClip);
    for (int i = 0; i < rows.size(); ++i) {
        if (y + rowH <= rowsViewport.top() || y >= rowsViewport.bottom()) {
            y += rowH;
            continue;
        }
        const FlatRow& row = rows.at(i);
        const QRectF rowRect(rowsViewport.left(), y, rowsViewport.width(), rowH);
        if (rowRect.contains(mapFromGlobal(QCursor::pos()))) {
            paintBox(painter, rowRect, color(QStringLiteral("FillLight")), kTransparent, 0,
                     scalar(this, QStringLiteral("ElTreeNodeRadius")));
        }
        double x = rowRect.left() + nodePad.left + row.depth * indent;
        const QRectF expanderRect(x, y + (rowH - expander) / 2.0, expander, expander);
        if (row.hasChildren) {
            ElIcons::paint(painter, expanderRect,
                           row.node->expanded ? QStringLiteral("arrow-down") : QStringLiteral("arrow-right"),
                           color(QStringLiteral("TextPlaceholder")));
        }
        x += expander + expanderGap;
        if (m_showCheckbox) {
            const QRectF box(x, y + (rowH - checkbox) / 2.0, checkbox, checkbox);
            paintBox(painter, box,
                     row.node->checked && !row.node->disabled ? color(QStringLiteral("Primary"))
                                                              : color(QStringLiteral("BgBase")),
                     row.node->checked && !row.node->disabled ? color(QStringLiteral("Primary"))
                                                              : color(QStringLiteral("Border")),
                     borderWidth > 0 ? borderWidth : 1.0, tokenNumber(QStringLiteral("ElCheckboxRadius")));
            if (row.node->checked) {
                ElIcons::paint(painter, box.adjusted(1, 1, -1, -1), QStringLiteral("check"),
                               color(QStringLiteral("White")));
            }
            x += checkbox + checkboxGap;
        }
        drawText(painter, QRectF(x, y, qMax(0.0, rowRect.right() - nodePad.right - x), rowH),
                 row.node->label, font,
                 row.node->disabled ? color(QStringLiteral("TextDisabled")) : color(QStringLiteral("TextRegular")),
                 int(Qt::AlignLeft | Qt::AlignVCenter), true);
        y += rowH;
    }
    painter->restore();
    Q_UNUSED(fm);
}

void ElTree::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && isEnabled()) {
        QList<FlatRow> rows;
        flatten(m_nodes, 0, &rows);
        const double rowH = scalar(this, QStringLiteral("ElTreeNodeHeight") + sizeVariant());
        const double indent = scalar(this, QStringLiteral("ElTreeIndent"));
        const double expander = scalar(this, QStringLiteral("ElTreeExpanderSize"));
        const double expanderGap = scalar(this, QStringLiteral("ElTreeExpanderGap"));
        const double checkbox = scalar(this, QStringLiteral("ElTreeCheckboxSize"));
        const double checkboxGap = scalar(this, QStringLiteral("ElTreeCheckboxGap"));
        const ElThickness nodePad = tokenThickness(QStringLiteral("ElTreeNodePadding"));
        const double borderWidth = tokenThickness(QStringLiteral("ElTreeBorderWidth")).left;
        const double scroll = qBound(0.0, m_scroll, maxScroll());
        const QPointF pos = event->position();
        const double rowsTop = borderWidth;
        const double rowsBottom = height() - borderWidth;
        const int index = (pos.y() >= rowsTop && pos.y() <= rowsBottom)
            ? int((pos.y() - rowsTop + scroll) / qMax(1.0, rowH)) : -1;
        if (index >= 0 && index < rows.size()) {
            FlatRow& row = rows[index];
            const double x = nodePad.left + row.depth * indent;
            const double rowTop = rowsTop + index * rowH - scroll;
            const QRectF expanderRect(x, rowTop + (rowH - expander) / 2.0, expander, expander);
            if (row.hasChildren && expanderRect.contains(pos)) {
                row.node->expanded = !row.node->expanded;
                updateGeometry();
                update();
                event->accept();
                return;
            }
            if (m_showCheckbox) {
                const QRectF box(x + expander + expanderGap,
                                 rowTop + (rowH - checkbox) / 2.0, checkbox, checkbox);
                if (box.contains(pos) && !row.node->disabled) {
                    const bool next = !row.node->checked;
                    std::function<void(ElTreeNode&)> setChecked = [&](ElTreeNode& node) {
                        node.checked = next;
                        for (ElTreeNode& child : node.children) setChecked(child);
                    };
                    setChecked(*row.node);
                    update();
                    emit checkedChanged(checkedKeys());
                    event->accept();
                    return;
                }
                Q_UNUSED(checkboxGap);
            }
            if (!row.node->disabled) {
                if (row.hasChildren) {
                    row.node->expanded = !row.node->expanded;
                    updateGeometry();
                    update();
                }
                emit nodeClicked(row.node->key);
                event->accept();
                return;
            }
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

void ElTree::wheelEvent(QWheelEvent* event) {
    const double maxS = maxScroll();
    if (maxS <= 0) {
        ElWidget::wheelEvent(event);
        return;
    }
    const double step = scalar(this, QStringLiteral("ElTreeNodeHeight") + sizeVariant());
    m_scroll = qBound(0.0, m_scroll - event->angleDelta().y() / 120.0 * step * 3.0, maxS);
    update();
    event->accept();
}

// ═══════════════════════════════════════════════════════════════════════════
// ElListBox
// ═══════════════════════════════════════════════════════════════════════════
ElListBox::ElListBox(const QStringList& items, QWidget* parent)
    : ElWidget(parent), m_items(items) {
    for (const QString& item : m_items) m_values.append(item);
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Preferred);
    setMouseTracking(true);
    setFocusPolicy(Qt::TabFocus);
}

void ElListBox::setItems(const QStringList& items) {
    m_items = items;
    m_values.clear();
    for (const QString& item : m_items) m_values.append(item);
    m_selected.clear();
    m_currentIndex = -1;
    updateGeometry();
    update();
}

void ElListBox::setMultiple(bool multiple) {
    m_multiple = multiple;
    if (!m_multiple && m_selected.size() > 1) {
        const int first = m_selected.first();
        m_selected = {first};
    }
    update();
}

QStringList ElListBox::value() const {
    QStringList values;
    for (int index : m_selected) {
        if (index >= 0 && index < m_values.size()) values.append(m_values.at(index));
    }
    return values;
}

void ElListBox::setValue(const QStringList& values) {
    m_selected.clear();
    for (int i = 0; i < m_values.size(); ++i) {
        if (values.contains(m_values.at(i))) {
            m_selected.append(i);
            if (!m_multiple) break;
        }
    }
    update();
}

void ElListBox::setCurrentIndex(int index) {
    m_currentIndex = (index >= 0 && index < m_items.size()) ? index : -1;
    update();
}

double ElListBox::rowHeight() const {
    const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElFontSizeBase")));
    const ElThickness padding = tokenThickness(QStringLiteral("ElListBoxItemPadding"));
    return QFontMetricsF(font).height() + padding.top + padding.bottom;
}

QSize ElListBox::sizeHint() const {
    return QSize(240, qRound(qMax(1, m_items.size()) * rowHeight() + 8));
}

void ElListBox::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const double borderWidth = tokenThickness(QStringLiteral("ElInputBorderWidth")).left;
    const double radius = tokenNumber(QStringLiteral("ElCornerRadiusBase"));
    paintBox(painter, rect, color(QStringLiteral("BgBase")), color(QStringLiteral("BorderLighter")),
             borderWidth, radius);
    if (m_items.isEmpty()) {
        const double margin = tokenThickness(QStringLiteral("ElListBoxEmptyMargin")).top;
        const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElFontSizeBase")));
        drawText(painter, rect.adjusted(margin, margin, -margin, -margin),
                 localeText(QStringLiteral("el.common.noData"), QStringLiteral("无数据")),
                 font, color(QStringLiteral("TextPlaceholder")), int(Qt::AlignCenter));
        return;
    }
    const double rowH = rowHeight();
    const ElThickness padding = tokenThickness(QStringLiteral("ElListBoxItemPadding"));
    const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElFontSizeBase")));
    double y = borderWidth;
    painter->save();
    painter->setClipPath(roundedPath(rect.adjusted(borderWidth, borderWidth, -borderWidth, -borderWidth),
                                     qMax(0.0, radius - borderWidth)));
    for (int i = 0; i < m_items.size(); ++i) {
        if (y + rowH > rect.bottom()) break;
        const QRectF row(rect.left() + borderWidth, y, rect.width() - borderWidth * 2, rowH);
        const bool selected = m_selected.contains(i);
        if (selected) {
            painter->fillRect(row, color(QStringLiteral("PrimaryLight9")).toQColor());
        } else if (i == m_hoverIndex) {
            painter->fillRect(row, color(QStringLiteral("FillLight")).toQColor());
        }
        drawText(painter, row.adjusted(padding.left, 0, -padding.right, 0),
                 m_items.at(i), font,
                 selected ? color(QStringLiteral("Primary"))
                          : (isEnabled() ? color(QStringLiteral("TextRegular"))
                                         : color(QStringLiteral("TextDisabled"))),
                 int(Qt::AlignLeft | Qt::AlignVCenter), true);
        y += rowH;
    }
    painter->restore();
}

void ElListBox::mouseMoveEvent(QMouseEvent* event) {
    const double borderWidth = tokenThickness(QStringLiteral("ElInputBorderWidth")).left;
    const int index = int((event->position().y() - borderWidth) / qMax(1.0, rowHeight()));
    m_hoverIndex = (index >= 0 && index < m_items.size()) ? index : -1;
    update();
    ElWidget::mouseMoveEvent(event);
}

void ElListBox::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && isEnabled()) {
        const double borderWidth = tokenThickness(QStringLiteral("ElInputBorderWidth")).left;
        const int index = int((event->position().y() - borderWidth) / qMax(1.0, rowHeight()));
        if (index >= 0 && index < m_items.size()) {
            m_currentIndex = index;
            if (m_multiple) {
                if (m_selected.contains(index)) m_selected.removeAll(index);
                else m_selected.append(index);
            } else {
                m_selected = {index};
            }
            update();
            emit itemClicked(index);
            emit selectionChanged(value());
            event->accept();
            return;
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

void ElListBox::keyPressEvent(QKeyEvent* event) {
    if (m_items.isEmpty()) {
        ElWidget::keyPressEvent(event);
        return;
    }
    if (event->key() == Qt::Key_Down || event->key() == Qt::Key_Up) {
        int next = m_currentIndex + (event->key() == Qt::Key_Down ? 1 : -1);
        if (next < 0) next = 0;
        if (next >= m_items.size()) next = m_items.size() - 1;
        m_currentIndex = next;
        if (!m_multiple) m_selected = {next};
        update();
        emit selectionChanged(value());
        event->accept();
        return;
    }
    ElWidget::keyPressEvent(event);
}

} // namespace ElPlus
