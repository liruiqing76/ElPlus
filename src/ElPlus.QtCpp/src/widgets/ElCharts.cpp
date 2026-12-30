#include "ElPlus/ElCharts.h"
#include "ElPlus/ElPainting.h"

#include <QFontMetricsF>
#include <QMouseEvent>
#include <QPainter>
#include <QPainterPath>
#include <QPolygonF>
#include <cmath>
#include <limits>

namespace ElPlus {

namespace {

const ElColor kTransparent(0, 0, 0, 0);

double scalar(const ElWidget* w, const QString& key) {
    const ElTokenValue value = w->token(key);
    return value.kind == ElTokenKind::Number ? value.number
         : value.kind == ElTokenKind::Thickness ? value.thickness.left : 0.0;
}

QStringList seriesPaletteKeys() {
    return {
        QStringLiteral("Primary"), QStringLiteral("Success"), QStringLiteral("Warning"),
        QStringLiteral("Danger"), QStringLiteral("Info"), QStringLiteral("PrimaryDark2"),
        QStringLiteral("SuccessDark2"), QStringLiteral("WarningDark2")
    };
}

QColor resolveSeriesColor(const ElWidget* widget, int index, const QString& spec) {
    if (!spec.isEmpty()) {
        ElColor parsed;
        if (ElColor::tryFromHex(spec, &parsed)) return parsed.toQColor();
        try {
            return widget->color(spec).toQColor();
        } catch (const ElTokenError&) {
            // 未知令牌名时回退到默认系列色
        }
    }
    const QStringList keys = seriesPaletteKeys();
    return widget->color(keys.at(index % keys.size())).toQColor();
}

double niceStep(double raw) {
    if (raw <= 0) return 1.0;
    const double exponent = std::floor(std::log10(raw));
    const double base = std::pow(10.0, exponent);
    const double fraction = raw / base;
    if (fraction <= 1.0) return base;
    if (fraction <= 2.0) return 2.0 * base;
    if (fraction <= 5.0) return 5.0 * base;
    return 10.0 * base;
}

ElColor fromQColor(const QColor& color) {
    return ElColor(color.alpha(), color.red(), color.green(), color.blue());
}

QString formatAxisValue(double value, double step) {
    if (std::abs(value) < 1e-9) return QStringLiteral("0");
    if (step >= 1.0 && std::abs(value - std::round(value)) < 1e-6) {
        return QString::number(qRound(value));
    }
    if (std::abs(value) >= 100) return QString::number(qRound(value));
    return QString::number(value, 'f', 1);
}

} // namespace

// ═══════════════════════════════════════════════════════════════════════════
// ElChart
// ═══════════════════════════════════════════════════════════════════════════
ElChart::ElChart(QWidget* parent) : ElWidget(parent) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Preferred);
    setMouseTracking(true);
}

void ElChart::setChartType(const QString& type) { m_chartType = type; update(); }
void ElChart::setTitle(const QString& title) { m_title = title; updateGeometry(); update(); }
void ElChart::setCategories(const QStringList& categories) { m_categories = categories; update(); }
void ElChart::setSeries(const QList<ElChartSeries>& series) { m_series = series; update(); }
void ElChart::setData(const QStringList& categories, const QList<ElChartSeries>& series) {
    m_categories = categories;
    m_series = series;
    m_hoverIndex = -1;
    updateGeometry();
    update();
}
void ElChart::addSeries(const QString& name, const QList<double>& values, const QString& colorSpec) {
    m_series.append(ElChartSeries(name, values, colorSpec));
    update();
}
void ElChart::clear() { m_series.clear(); m_categories.clear(); m_hoverIndex = -1; update(); }
void ElChart::setShowLegend(bool show) { m_showLegend = show; update(); }
void ElChart::setShowGrid(bool show) { m_showGrid = show; update(); }
void ElChart::setSmooth(bool smooth) { m_smooth = smooth; update(); }
void ElChart::setStack(bool stack) { m_stack = stack; update(); }

QSize ElChart::sizeHint() const {
    return QSize(qRound(qMax(scalar(this, QStringLiteral("ElChartMinWidth")), 380.0)),
                 qRound(qMax(scalar(this, QStringLiteral("ElChartMinHeight")), 240.0)));
}

QRectF ElChart::plotRect(double titleH, double legendH) const {
    const ElThickness pad = tokenThickness(QStringLiteral("ElChartPadding"));
    const double yLabelW = scalar(this, QStringLiteral("ElChartYAxisLabelWidth"));
    const double yLabelGap = scalar(this, QStringLiteral("ElChartYAxisLabelGap"));
    const double axisH = scalar(this, QStringLiteral("ElChartAxisLabelHeight"));
    const double left = pad.left + yLabelW + yLabelGap;
    const double right = width() - pad.right;
    const double top = pad.top + titleH + legendH;
    const double bottom = height() - pad.bottom - axisH;
    return QRectF(left, top, qMax(10.0, right - left), qMax(10.0, bottom - top));
}

QColor ElChart::seriesColor(int index, const ElChartSeries& series) const {
    return resolveSeriesColor(this, index, series.colorSpec);
}

void ElChart::paintContent(QPainter* painter) {
    const QRectF rect(0, 0, width(), height());
    const double radius = scalar(this, QStringLiteral("ElChartRadius"));
    paintSurface(painter, rect.adjusted(0.5, 0.5, -0.5, -0.5), color(QStringLiteral("BgBase")),
                 color(QStringLiteral("BorderLighter")),
                 tokenThickness(QStringLiteral("ElChartBorderWidth")).left, radius,
                 tokenShadow(QStringLiteral("ElCardShadow")),
                 tokenNumber(QStringLiteral("ElHighlightSubtleOpacity")));
    const ElThickness pad = tokenThickness(QStringLiteral("ElChartPadding"));
    const double titleH = m_title.isEmpty() ? 0.0 : scalar(this, QStringLiteral("ElChartTitleHeight"));
    if (!m_title.isEmpty()) {
        const QFont titleFont = makePixelFont(scalar(this, QStringLiteral("ElChartTitleFontSize")),
                                              qRound(scalar(this, QStringLiteral("ElChartTitleFontWeight"))));
        drawText(painter, QRectF(pad.left, pad.top, qMax(0.0, width() - pad.left - pad.right), titleH),
                 m_title, titleFont, color(QStringLiteral("TextPrimary")),
                 int(Qt::AlignLeft | Qt::AlignVCenter), true);
    }
    double legendH = 0.0;
    if (m_showLegend && !m_series.isEmpty()) {
        legendH = scalar(this, QStringLiteral("ElChartLegendHeight")) + 4;
        const QFont font = makePixelFont(scalar(this, QStringLiteral("ElChartLegendFontSize")));
        const QFontMetricsF fm(font);
        const double marker = scalar(this, QStringLiteral("ElChartLegendMarkerSize"));
        const double markerGap = scalar(this, QStringLiteral("ElChartLegendMarkerTextGap"));
        const double itemGap = scalar(this, QStringLiteral("ElChartLegendGap"));
        double x = pad.left;
        const double y = pad.top + titleH;
        for (int i = 0; i < m_series.size(); ++i) {
            const ElChartSeries& s = m_series.at(i);
            const QString name = s.name.isEmpty() ? QStringLiteral("Series %1").arg(i + 1) : s.name;
            const double w = marker + markerGap + fm.horizontalAdvance(name);
            if (x + w > width() - pad.right) break;
            paintBox(painter, QRectF(x, y + (legendH - marker) / 2.0, marker, marker),
                     fromQColor(seriesColor(i, s)), kTransparent, 0, 2);
            drawText(painter, QRectF(x + marker + markerGap, y, fm.horizontalAdvance(name) + 2, legendH),
                     name, font, color(QStringLiteral("TextSecondary")),
                     int(Qt::AlignLeft | Qt::AlignVCenter), false);
            x += w + itemGap;
        }
    }

    const QRectF plot = plotRect(titleH, legendH);
    if (plot.width() <= 4 || plot.height() <= 4) return;

    int count = m_categories.size();
    for (const ElChartSeries& s : m_series) count = qMax(count, s.values.size());
    if (count <= 0) {
        drawText(painter, plot, localeText(QStringLiteral("el.common.noData"), QStringLiteral("无数据")),
                 makePixelFont(scalar(this, QStringLiteral("ElChartLabelFontSize"))),
                 color(QStringLiteral("TextPlaceholder")), int(Qt::AlignCenter));
        return;
    }

    double minV = 0.0, maxV = 0.0;
    if (m_stack) {
        for (int c = 0; c < count; ++c) {
            double sum = 0;
            for (const ElChartSeries& s : m_series) {
                if (c < s.values.size()) sum += s.values.at(c);
            }
            maxV = qMax(maxV, sum);
        }
    } else {
        for (const ElChartSeries& s : m_series) {
            for (double v : s.values) { minV = qMin(minV, v); maxV = qMax(maxV, v); }
        }
    }
    if (qAbs(maxV - minV) < 1e-9) maxV = minV + 1.0;
    const double step = niceStep((maxV - minV) / 4.0);
    const double yMin = std::floor(minV / step) * step;
    const double yMax = std::ceil(maxV / step) * step;
    const double range = qMax(1e-9, yMax - yMin);
    auto mapY = [&](double v) { return plot.bottom() - (v - yMin) / range * plot.height(); };

    const QFont labelFont = makePixelFont(scalar(this, QStringLiteral("ElChartLabelFontSize")));
    const double axisH = scalar(this, QStringLiteral("ElChartAxisLabelHeight"));
    const double yLabelW = scalar(this, QStringLiteral("ElChartYAxisLabelWidth"));
    const double yLabelGap = scalar(this, QStringLiteral("ElChartYAxisLabelGap"));
    if (m_showGrid) {
        int lines = qMax(1, int(std::round(range / step)));
        lines = qBound(1, lines, 8);
        for (int i = 0; i <= lines; ++i) {
            const double value = yMin + (range * i / lines);
            const double y = mapY(value);
            QPen gridPen(color(QStringLiteral("BorderLighter")).toQColor());
            gridPen.setWidthF(qMax(1.0, scalar(this, QStringLiteral("ElChartGridStroke"))));
            painter->save();
            painter->setPen(gridPen);
            painter->drawLine(QPointF(plot.left(), y), QPointF(plot.right(), y));
            painter->restore();
            drawText(painter, QRectF(plot.left() - yLabelGap - yLabelW, y - axisH / 2.0, yLabelW, axisH),
                     formatAxisValue(value, step), labelFont, color(QStringLiteral("TextPlaceholder")),
                     int(Qt::AlignRight | Qt::AlignVCenter), true);
        }
    } else {
        QPen axisPen(color(QStringLiteral("BorderLighter")).toQColor());
        axisPen.setWidthF(qMax(1.0, scalar(this, QStringLiteral("ElChartAxisStroke"))));
        painter->save();
        painter->setPen(axisPen);
        painter->drawLine(plot.bottomLeft(), plot.bottomRight());
        painter->restore();
    }

    const double slotW = plot.width() / count;
    for (int i = 0; i < count; ++i) {
        const QString label = i < m_categories.size() ? m_categories.at(i) : QString::number(i + 1);
        drawText(painter, QRectF(plot.left() + i * slotW, plot.bottom() + 2, slotW, axisH - 2),
                 label, labelFont, color(QStringLiteral("TextSecondary")), int(Qt::AlignCenter), true);
    }

    const bool lineMode = m_chartType.compare(QLatin1String("Line"), Qt::CaseInsensitive) == 0
                       || m_chartType.compare(QLatin1String("Area"), Qt::CaseInsensitive) == 0;
    const bool areaMode = m_chartType.compare(QLatin1String("Area"), Qt::CaseInsensitive) == 0;
    const double lineStroke = scalar(this, QStringLiteral("ElChartLineStroke"));
    const double pointRadius = scalar(this, QStringLiteral("ElChartPointRadius"));
    const double barRadius = scalar(this, QStringLiteral("ElChartBarRadius"));
    const double areaOpacity = scalar(this, QStringLiteral("ElChartAreaOpacity"));
    const double barSpacing = scalar(this, QStringLiteral("ElChartBarSpacing"));
    const double innerGap = scalar(this, QStringLiteral("ElChartBarInnerGapRatio"));
    const double groupW = slotW * 0.62;
    const int seriesCount = qMax(1, m_series.size());
    const double barSlot = groupW / seriesCount;
    const double barW = qMax(2.0, barSlot * (1.0 - innerGap) - barSpacing * 0.15);
    const double baseY = mapY(0.0);

    QVector<double> positiveStack(count, 0.0);
    QVector<double> negativeStack(count, 0.0);
    painter->save();
    painter->setClipRect(plot.adjusted(-1, -1, 1, 1));
    for (int sIndex = 0; sIndex < m_series.size(); ++sIndex) {
        const ElChartSeries& series = m_series.at(sIndex);
        const QColor seriesCol = seriesColor(sIndex, series);
        const bool seriesLine = lineMode || series.kind.compare(QLatin1String("Line"), Qt::CaseInsensitive) == 0
                              || series.kind.compare(QLatin1String("Area"), Qt::CaseInsensitive) == 0;
        const bool seriesArea = areaMode || series.kind.compare(QLatin1String("Area"), Qt::CaseInsensitive) == 0;
        if (!seriesLine) {
            for (int c = 0; c < series.values.size() && c < count; ++c) {
                const double v = series.values.at(c);
                double startValue = 0.0;
                double endValue = v;
                if (m_stack) {
                    if (v >= 0) {
                        startValue = positiveStack[c];
                        endValue = startValue + v;
                        positiveStack[c] = endValue;
                    } else {
                        startValue = negativeStack[c];
                        endValue = startValue + v;
                        negativeStack[c] = endValue;
                    }
                }
                const double y0 = mapY(startValue);
                const double y1 = mapY(endValue);
                const double left = plot.left() + c * slotW + (slotW - groupW) / 2.0
                                  + sIndex * barSlot + (barSlot - barW) / 2.0;
                const QRectF bar(left, qMin(y0, y1), barW, qMax(1.0, qAbs(y1 - y0)));
                const double r = qMin(barRadius, qMin(bar.width() / 2.0, bar.height() / 2.0));
                painter->fillPath(roundedPath(bar, r), seriesCol);
            }
        } else {
            QList<QPointF> points;
            for (int c = 0; c < series.values.size() && c < count; ++c) {
                double v = series.values.at(c);
                if (m_stack) {
                    v += v >= 0 ? positiveStack[c] : negativeStack[c];
                    if (positiveStack[c] == 0.0 && negativeStack[c] == 0.0) {
                        if (v >= 0) positiveStack[c] = v; else negativeStack[c] = v;
                    } else {
                        if (v >= 0) positiveStack[c] += series.values.at(c); else negativeStack[c] += series.values.at(c);
                    }
                }
                points.append(QPointF(plot.left() + (c + 0.5) * slotW, mapY(v)));
            }
            if (points.isEmpty()) continue;
            QPainterPath path;
            path.moveTo(points.first());
            const bool smoothCurve = m_smooth || series.smooth;
            if (smoothCurve && points.size() >= 3) {
                for (int i = 1; i < points.size(); ++i) {
                    const QPointF p0 = points.at(i - 1);
                    const QPointF p1 = points.at(i);
                    const QPointF prev = i >= 2 ? points.at(i - 2) : p0;
                    const QPointF next = i + 1 < points.size() ? points.at(i + 1) : p1;
                    const QPointF c1 = p0 + (p1 - prev) / 6.0;
                    const QPointF c2 = p1 - (next - p0) / 6.0;
                    path.cubicTo(c1, c2, p1);
                }
            } else {
                for (int i = 1; i < points.size(); ++i) path.lineTo(points.at(i));
            }
            if (seriesArea) {
                QPainterPath fill = path;
                fill.lineTo(points.last().x(), baseY);
                fill.lineTo(points.first().x(), baseY);
                fill.closeSubpath();
                QColor fillColor = seriesCol;
                fillColor.setAlphaF(qBound(0.0, fillColor.alphaF() * areaOpacity, 1.0));
                painter->fillPath(fill, fillColor);
            }
            QPen linePen(seriesCol);
            linePen.setWidthF(lineStroke);
            linePen.setCapStyle(Qt::RoundCap);
            linePen.setJoinStyle(Qt::RoundJoin);
            painter->save();
            painter->setRenderHint(QPainter::Antialiasing, true);
            painter->setPen(linePen);
            painter->setBrush(Qt::NoBrush);
            painter->drawPath(path);
            painter->setPen(Qt::NoPen);
            painter->setBrush(seriesCol);
            for (const QPointF& p : points) painter->drawEllipse(p, pointRadius, pointRadius);
            painter->restore();
        }
    }
    painter->restore();

    if (m_hoverIndex >= 0 && m_hoverIndex < count) {
        const double cx = plot.left() + (m_hoverIndex + 0.5) * slotW;
        QPen hoverPen(color(QStringLiteral("Border")).toQColor());
        hoverPen.setDashPattern({4.0, 3.0});
        painter->save();
        painter->setPen(hoverPen);
        painter->drawLine(QPointF(cx, plot.top()), QPointF(cx, plot.bottom()));
        painter->restore();
        const ElThickness tPad = tokenThickness(QStringLiteral("ElChartTooltipPadding"));
        const QFont tFont = makePixelFont(scalar(this, QStringLiteral("ElChartTooltipFontSize")));
        const QFontMetricsF tfm(tFont);
        const double marker = scalar(this, QStringLiteral("ElChartTooltipMarkerSize"));
        const double markerGap = scalar(this, QStringLiteral("ElChartTooltipMarkerGap"));
        const double rowH = scalar(this, QStringLiteral("ElChartTooltipRowHeight"));
        const QString cat = m_hoverIndex < m_categories.size() ? m_categories.at(m_hoverIndex)
                                                               : QString::number(m_hoverIndex + 1);
        double boxW = tfm.horizontalAdvance(cat);
        for (const ElChartSeries& s : m_series) {
            const QString value = m_hoverIndex < s.values.size()
                ? QString::number(s.values.at(m_hoverIndex))
                : QStringLiteral("-");
            boxW = qMax(boxW, marker + markerGap + tfm.horizontalAdvance(s.name + QStringLiteral("  ") + value));
        }
        boxW += tPad.left + tPad.right;
        const double boxH = tPad.top + tPad.bottom + rowH * (m_series.size() + 1);
        const double offset = scalar(this, QStringLiteral("ElChartTooltipOffset"));
        double bx = cx + offset;
        if (bx + boxW > width() - 4) bx = cx - offset - boxW;
        bx = qBound(4.0, bx, qMax(4.0, width() - boxW - 4));
        const double by = plot.top() + 4;
        paintSurface(painter, QRectF(bx, by, boxW, boxH), color(QStringLiteral("BgOverlay")),
                     color(QStringLiteral("BorderLight")),
                     tokenThickness(QStringLiteral("ElChartTooltipBorderWidth")).left,
                     scalar(this, QStringLiteral("ElChartTooltipRadius")), ElShadow{}, 0.0);
        drawText(painter, QRectF(bx + tPad.left, by + tPad.top, boxW - tPad.left - tPad.right, rowH),
                 cat, tFont, color(QStringLiteral("TextPrimary")), int(Qt::AlignLeft | Qt::AlignVCenter), true);
        for (int i = 0; i < m_series.size(); ++i) {
            const ElChartSeries& s = m_series.at(i);
            const double rowY = by + tPad.top + rowH * (i + 1);
            paintBox(painter, QRectF(bx + tPad.left, rowY + (rowH - marker) / 2.0, marker, marker),
                     fromQColor(seriesColor(i, s)), kTransparent, 0, 2);
            const QString value = m_hoverIndex < s.values.size()
                ? QString::number(s.values.at(m_hoverIndex))
                : QStringLiteral("-");
            drawText(painter, QRectF(bx + tPad.left + marker + markerGap, rowY,
                                     boxW - tPad.left - tPad.right - marker - markerGap, rowH),
                     s.name + QStringLiteral("  ") + value, tFont, color(QStringLiteral("TextRegular")),
                     int(Qt::AlignLeft | Qt::AlignVCenter), true);
        }
    }
}

void ElChart::mouseMoveEvent(QMouseEvent* event) {
    const double titleH = m_title.isEmpty() ? 0.0 : scalar(this, QStringLiteral("ElChartTitleHeight"));
    const double legendH = (m_showLegend && !m_series.isEmpty())
        ? scalar(this, QStringLiteral("ElChartLegendHeight")) + 4 : 0.0;
    const QRectF plot = plotRect(titleH, legendH);
    int count = m_categories.size();
    for (const ElChartSeries& s : m_series) count = qMax(count, s.values.size());
    int hover = -1;
    if (count > 0 && plot.contains(event->position())) {
        const double slotW = plot.width() / count;
        hover = qBound(0, int((event->position().x() - plot.left()) / slotW), count - 1);
    }
    if (hover != m_hoverIndex) {
        m_hoverIndex = hover;
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void ElChart::leaveEvent(QEvent* event) {
    if (m_hoverIndex != -1) { m_hoverIndex = -1; update(); }
    ElWidget::leaveEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElPieChart
// ═══════════════════════════════════════════════════════════════════════════
ElPieChart::ElPieChart(QWidget* parent) : ElWidget(parent) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Preferred);
    setMouseTracking(true);
}

void ElPieChart::setData(const QList<ElPieSlice>& slices) { m_slices = slices; m_hoverIndex = -1; update(); }
void ElPieChart::addSlice(const QString& name, double value, const QString& colorSpec) {
    m_slices.append(ElPieSlice(name, value, colorSpec));
    update();
}
void ElPieChart::clear() { m_slices.clear(); m_hoverIndex = -1; update(); }
void ElPieChart::setDonut(bool donut) { m_donut = donut; update(); }
void ElPieChart::setInnerRatio(double ratio) { m_innerRatio = qBound(0.1, ratio, 0.9); update(); }
void ElPieChart::setCenterText(const QString& text) { m_centerText = text; update(); }
void ElPieChart::setTitle(const QString& title) { m_title = title; updateGeometry(); update(); }
void ElPieChart::setShowLegend(bool show) { m_showLegend = show; update(); }

QSize ElPieChart::sizeHint() const { return QSize(380, 260); }

QColor ElPieChart::sliceColor(int index, const ElPieSlice& slice) const {
    return resolveSeriesColor(this, index, slice.colorSpec);
}

QPointF ElPieChart::pieCenter() const {
    const ElThickness pad = tokenThickness(QStringLiteral("ElChartPadding"));
    const double titleH = m_title.isEmpty() ? 0.0 : scalar(this, QStringLiteral("ElChartTitleHeight"));
    const double legendW = (m_showLegend && !m_slices.isEmpty()) ? qMin(150.0, width() * 0.36) : 0.0;
    const double availW = qMax(10.0, width() - pad.left - pad.right - legendW);
    const double top = pad.top + titleH;
    const double availH = qMax(10.0, height() - top - pad.bottom);
    return QPointF(pad.left + availW / 2.0, top + availH / 2.0);
}

double ElPieChart::pieRadius() const {
    const ElThickness pad = tokenThickness(QStringLiteral("ElChartPadding"));
    const double titleH = m_title.isEmpty() ? 0.0 : scalar(this, QStringLiteral("ElChartTitleHeight"));
    const double legendW = (m_showLegend && !m_slices.isEmpty()) ? qMin(150.0, width() * 0.36) : 0.0;
    const double availW = qMax(10.0, width() - pad.left - pad.right - legendW);
    const double availH = qMax(10.0, height() - pad.top - titleH - pad.bottom);
    return qMax(4.0, qMin(availW, availH) / 2.0 - 6.0);
}

void ElPieChart::paintContent(QPainter* painter) {
    const QRectF rect(0, 0, width(), height());
    const double radius = scalar(this, QStringLiteral("ElChartRadius"));
    paintSurface(painter, rect.adjusted(0.5, 0.5, -0.5, -0.5), color(QStringLiteral("BgBase")),
                 color(QStringLiteral("BorderLighter")),
                 tokenThickness(QStringLiteral("ElChartBorderWidth")).left, radius,
                 tokenShadow(QStringLiteral("ElCardShadow")),
                 tokenNumber(QStringLiteral("ElHighlightSubtleOpacity")));
    const ElThickness pad = tokenThickness(QStringLiteral("ElChartPadding"));
    const double titleH = m_title.isEmpty() ? 0.0 : scalar(this, QStringLiteral("ElChartTitleHeight"));
    if (!m_title.isEmpty()) {
        const QFont titleFont = makePixelFont(scalar(this, QStringLiteral("ElChartTitleFontSize")),
                                              qRound(scalar(this, QStringLiteral("ElChartTitleFontWeight"))));
        drawText(painter, QRectF(pad.left, pad.top, qMax(0.0, width() - pad.left - pad.right), titleH),
                 m_title, titleFont, color(QStringLiteral("TextPrimary")),
                 int(Qt::AlignLeft | Qt::AlignVCenter), true);
    }
    double total = 0;
    for (const ElPieSlice& s : m_slices) total += qMax(0.0, s.value);
    if (total <= 0 || m_slices.isEmpty()) {
        drawText(painter, QRectF(pad.left, pad.top + titleH, width() - pad.left - pad.right,
                                 height() - pad.top - pad.bottom - titleH),
                 localeText(QStringLiteral("el.common.noData"), QStringLiteral("无数据")),
                 makePixelFont(scalar(this, QStringLiteral("ElChartLabelFontSize"))),
                 color(QStringLiteral("TextPlaceholder")), int(Qt::AlignCenter));
        return;
    }
    const QPointF center = pieCenter();
    const double outerR = pieRadius();
    const double innerR = m_donut ? outerR * m_innerRatio : 0.0;
    const double gap = scalar(this, QStringLiteral("ElChartPieGap"));
    const double hoverOffset = scalar(this, QStringLiteral("ElChartPieHoverOffset"));
    const double minSweep = scalar(this, QStringLiteral("ElChartPiePercentMinSweep"));
    const QFont pctFont = makePixelFont(scalar(this, QStringLiteral("ElChartPiePercentFontSize")));
    painter->save();
    painter->setRenderHint(QPainter::Antialiasing, true);
    double start = 90.0;
    for (int i = 0; i < m_slices.size(); ++i) {
        const ElPieSlice& slice = m_slices.at(i);
        const double sweep = -360.0 * qMax(0.0, slice.value) / total;
        if (qAbs(sweep) < 0.01) { continue; }
        const double mid = start + sweep / 2.0;
        const double rad = qDegreesToRadians(mid);
        const QPointF shift = i == m_hoverIndex
            ? QPointF(std::cos(rad), -std::sin(rad)) * hoverOffset : QPointF();
        const QPointF c = center + shift;
        QPainterPath path;
        path.setFillRule(Qt::OddEvenFill);
        const QRectF outerRect(c.x() - outerR, c.y() - outerR, outerR * 2, outerR * 2);
        path.moveTo(c);
        path.arcTo(outerRect, start, sweep);
        path.closeSubpath();
        if (innerR > 0) {
            const QRectF innerRect(c.x() - innerR, c.y() - innerR, innerR * 2, innerR * 2);
            path.moveTo(c);
            path.arcTo(innerRect, start, sweep);
            path.closeSubpath();
        }
        const QColor col = sliceColor(i, slice);
        painter->setPen(QPen(color(QStringLiteral("BgBase")).toQColor(), qMax(1.0, gap * 0.6)));
        painter->setBrush(col);
        painter->drawPath(path);
        if (qAbs(sweep) >= minSweep) {
            const double labelR = innerR > 0 ? (outerR + innerR) / 2.0 : outerR * 0.66;
            const QPointF lp(c.x() + std::cos(rad) * labelR, c.y() - std::sin(rad) * labelR);
            const QString pct = QString::number(qRound(qAbs(sweep) / 3.6)) + QStringLiteral("%");
            drawText(painter, QRectF(lp.x() - 26, lp.y() - 8, 52, 16), pct, pctFont,
                     color(QStringLiteral("White")), int(Qt::AlignCenter));
        }
        start += sweep;
    }
    if (m_donut) {
        painter->setPen(Qt::NoPen);
        painter->setBrush(color(QStringLiteral("BgBase")).toQColor());
        painter->drawEllipse(center, innerR, innerR);
        if (!m_centerText.isEmpty()) {
            const QFont centerFont = makePixelFont(scalar(this, QStringLiteral("ElChartTitleFontSize")),
                                                   qRound(scalar(this, QStringLiteral("ElChartTitleFontWeight"))));
            drawText(painter, QRectF(center.x() - innerR, center.y() - 16, innerR * 2, 32), m_centerText,
                     centerFont, color(QStringLiteral("TextPrimary")), int(Qt::AlignCenter), true);
        }
    }
    painter->restore();

    if (m_showLegend && innerR >= 0) {
        const double legendW = qMin(150.0, width() * 0.36);
        const double legendX = width() - pad.right - legendW;
        double y = pad.top + titleH + 4;
        const double rowH = qMax(20.0, scalar(this, QStringLiteral("ElChartLegendHeight")));
        const QFont font = makePixelFont(scalar(this, QStringLiteral("ElChartLegendFontSize")));
        const QFontMetricsF fm(font);
        const double marker = scalar(this, QStringLiteral("ElChartLegendMarkerSize"));
        const double markerGap = scalar(this, QStringLiteral("ElChartLegendMarkerTextGap"));
        for (int i = 0; i < m_slices.size() && y + rowH < height() - pad.bottom; ++i) {
            const ElPieSlice& slice = m_slices.at(i);
            if (i == m_hoverIndex) {
                painter->fillRect(QRectF(legendX, y, legendW, rowH),
                                  color(QStringLiteral("FillLight")).toQColor());
            }
            paintBox(painter, QRectF(legendX + 2, y + (rowH - marker) / 2.0, marker, marker),
                     fromQColor(sliceColor(i, slice)), kTransparent, 0, 2);
            const QString pct = QString::number(qRound(qMax(0.0, slice.value) / total * 100.0)) + QStringLiteral("%");
            drawText(painter, QRectF(legendX + 2 + marker + markerGap, y,
                                     qMax(0.0, legendW - marker - markerGap - fm.horizontalAdvance(pct) - 12), rowH),
                     slice.name, font, color(QStringLiteral("TextRegular")),
                     int(Qt::AlignLeft | Qt::AlignVCenter), true);
            drawText(painter, QRectF(legendX + legendW - fm.horizontalAdvance(pct) - 4, y,
                                     fm.horizontalAdvance(pct) + 2, rowH),
                     pct, font, color(QStringLiteral("TextSecondary")),
                     int(Qt::AlignRight | Qt::AlignVCenter), false);
            y += rowH;
        }
    }
}

void ElPieChart::mouseMoveEvent(QMouseEvent* event) {
    double total = 0;
    for (const ElPieSlice& s : m_slices) total += qMax(0.0, s.value);
    int hover = -1;
    if (total > 0) {
        const QPointF delta = event->position() - pieCenter();
        const double dist = std::hypot(delta.x(), delta.y());
        const double outerR = pieRadius();
        const double innerR = m_donut ? outerR * m_innerRatio : 0.0;
        if (dist <= outerR && dist >= innerR) {
            double angle = qRadiansToDegrees(std::atan2(-delta.y(), delta.x()));
            double clockwise = std::fmod(90.0 - angle + 720.0, 360.0);
            double cursor = 0;
            for (int i = 0; i < m_slices.size(); ++i) {
                const double sweep = 360.0 * qMax(0.0, m_slices.at(i).value) / total;
                if (clockwise >= cursor && clockwise < cursor + sweep) { hover = i; break; }
                cursor += sweep;
            }
        }
    }
    if (hover != m_hoverIndex) { m_hoverIndex = hover; update(); }
    ElWidget::mouseMoveEvent(event);
}

void ElPieChart::leaveEvent(QEvent* event) {
    if (m_hoverIndex != -1) { m_hoverIndex = -1; update(); }
    ElWidget::leaveEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElRadarChart
// ═══════════════════════════════════════════════════════════════════════════
ElRadarChart::ElRadarChart(QWidget* parent) : ElWidget(parent) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Preferred);
}

void ElRadarChart::setIndicators(const QStringList& indicators) { m_indicators = indicators; update(); }
void ElRadarChart::setSeries(const QList<ElRadarSeries>& series) { m_series = series; update(); }
void ElRadarChart::setData(const QStringList& indicators, const QList<ElRadarSeries>& series) {
    m_indicators = indicators;
    m_series = series;
    update();
}
void ElRadarChart::setTitle(const QString& title) { m_title = title; update(); }
void ElRadarChart::setShowLegend(bool show) { m_showLegend = show; update(); }
void ElRadarChart::setLevels(int levels) { m_levels = qMax(1, levels); update(); }
void ElRadarChart::setIndicatorMax(double max) { m_indicatorMax = qMax(1e-6, max); update(); }

QSize ElRadarChart::sizeHint() const { return QSize(380, 300); }

QColor ElRadarChart::seriesColor(int index, const ElRadarSeries& series) const {
    return resolveSeriesColor(this, index, series.colorSpec);
}

void ElRadarChart::paintContent(QPainter* painter) {
    const QRectF rect(0, 0, width(), height());
    const double radius = scalar(this, QStringLiteral("ElChartRadius"));
    paintSurface(painter, rect.adjusted(0.5, 0.5, -0.5, -0.5), color(QStringLiteral("BgBase")),
                 color(QStringLiteral("BorderLighter")),
                 tokenThickness(QStringLiteral("ElChartBorderWidth")).left, radius,
                 tokenShadow(QStringLiteral("ElCardShadow")),
                 tokenNumber(QStringLiteral("ElHighlightSubtleOpacity")));
    const ElThickness pad = tokenThickness(QStringLiteral("ElChartPadding"));
    const double titleH = m_title.isEmpty() ? 0.0 : scalar(this, QStringLiteral("ElChartTitleHeight"));
    if (!m_title.isEmpty()) {
        const QFont titleFont = makePixelFont(scalar(this, QStringLiteral("ElChartTitleFontSize")),
                                              qRound(scalar(this, QStringLiteral("ElChartTitleFontWeight"))));
        drawText(painter, QRectF(pad.left, pad.top, qMax(0.0, width() - pad.left - pad.right), titleH),
                 m_title, titleFont, color(QStringLiteral("TextPrimary")),
                 int(Qt::AlignLeft | Qt::AlignVCenter), true);
    }
    double legendH = 0.0;
    if (m_showLegend && !m_series.isEmpty()) {
        legendH = scalar(this, QStringLiteral("ElChartLegendHeight")) + 4;
        const QFont font = makePixelFont(scalar(this, QStringLiteral("ElChartLegendFontSize")));
        const QFontMetricsF fm(font);
        const double marker = scalar(this, QStringLiteral("ElChartLegendMarkerSize"));
        const double markerGap = scalar(this, QStringLiteral("ElChartLegendMarkerTextGap"));
        const double itemGap = scalar(this, QStringLiteral("ElChartLegendGap"));
        double x = pad.left;
        const double y = pad.top + titleH;
        for (int i = 0; i < m_series.size(); ++i) {
            const QString name = m_series.at(i).name.isEmpty() ? QStringLiteral("Series %1").arg(i + 1) : m_series.at(i).name;
            const double w = marker + markerGap + fm.horizontalAdvance(name);
            if (x + w > width() - pad.right) break;
            paintBox(painter, QRectF(x, y + (legendH - marker) / 2.0, marker, marker),
                     fromQColor(seriesColor(i, m_series.at(i))), kTransparent, 0, 2);
            drawText(painter, QRectF(x + marker + markerGap, y, fm.horizontalAdvance(name) + 2, legendH),
                     name, font, color(QStringLiteral("TextSecondary")),
                     int(Qt::AlignLeft | Qt::AlignVCenter), false);
            x += w + itemGap;
        }
    }
    const int n = m_indicators.size();
    if (n < 3) {
        drawText(painter, QRectF(pad.left, pad.top + titleH + legendH, width() - pad.left - pad.right,
                                 height() - pad.top - pad.bottom - titleH - legendH),
                 localeText(QStringLiteral("el.common.noData"), QStringLiteral("无数据")),
                 makePixelFont(scalar(this, QStringLiteral("ElChartLabelFontSize"))),
                 color(QStringLiteral("TextPlaceholder")), int(Qt::AlignCenter));
        return;
    }
    const double labelOffset = scalar(this, QStringLiteral("ElChartRadarLabelOffset"));
    const double labelW = scalar(this, QStringLiteral("ElChartRadarLabelWidth"));
    const double labelH = scalar(this, QStringLiteral("ElChartRadarLabelHeight"));
    const double top = pad.top + titleH + legendH;
    const double availW = width() - pad.left - pad.right;
    const double availH = height() - top - pad.bottom;
    const QPointF center(pad.left + availW / 2.0, top + availH / 2.0);
    const double radarR = qMax(16.0, qMin(availW / 2.0 - labelW * 0.45, availH / 2.0 - labelOffset - labelH * 0.6));
    QList<QPointF> outer;
    for (int i = 0; i < n; ++i) {
        const double angle = qDegreesToRadians(-90.0 + 360.0 * i / n);
        outer.append(center + QPointF(std::cos(angle), std::sin(angle)) * radarR);
    }
    painter->save();
    painter->setRenderHint(QPainter::Antialiasing, true);
    QPen gridPen(color(QStringLiteral("BorderLighter")).toQColor());
    gridPen.setWidthF(qMax(1.0, scalar(this, QStringLiteral("ElChartGridStroke"))));
    const int levels = qMax(1, m_levels);
    for (int l = 1; l <= levels; ++l) {
        const double ratio = double(l) / levels;
        QPolygonF polygon;
        for (const QPointF& p : outer) polygon << center + (p - center) * ratio;
        painter->setPen(gridPen);
        if (l == levels) painter->setBrush(color(QStringLiteral("FillLighter")).toQColor());
        else painter->setBrush(Qt::NoBrush);
        painter->drawPolygon(polygon);
    }
    painter->setBrush(Qt::NoBrush);
    painter->setPen(gridPen);
    for (const QPointF& p : outer) painter->drawLine(center, p);
    const QFont labelFont = makePixelFont(scalar(this, QStringLiteral("ElChartLabelFontSize")));
    for (int i = 0; i < n; ++i) {
        const QPointF dir = (outer.at(i) - center) / qMax(1e-6, radarR);
        const QPointF labelCenter = outer.at(i) + dir * labelOffset;
        QRectF labelRect(labelCenter.x() - labelW / 2.0, labelCenter.y() - labelH / 2.0, labelW, labelH);
        int align = Qt::AlignCenter;
        if (std::abs(dir.x()) > 0.35) align = dir.x() > 0 ? (Qt::AlignLeft | Qt::AlignVCenter)
                                                          : (Qt::AlignRight | Qt::AlignVCenter);
        else if (dir.y() < 0) align = Qt::AlignHCenter | Qt::AlignBottom;
        else if (dir.y() > 0) align = Qt::AlignHCenter | Qt::AlignTop;
        drawText(painter, labelRect, m_indicators.at(i), labelFont,
                 color(QStringLiteral("TextSecondary")), int(align), true);
    }
    const double fillOpacity = scalar(this, QStringLiteral("ElChartRadarFillOpacity"));
    const double strokeW = scalar(this, QStringLiteral("ElChartRadarStroke"));
    const double pointR = scalar(this, QStringLiteral("ElChartPointRadius"));
    for (int sIndex = 0; sIndex < m_series.size(); ++sIndex) {
        const ElRadarSeries& series = m_series.at(sIndex);
        const QColor col = seriesColor(sIndex, series);
        QPolygonF polygon;
        for (int i = 0; i < n && i < series.values.size(); ++i) {
            const double ratio = qBound(0.0, series.values.at(i) / m_indicatorMax, 1.0);
            polygon << center + (outer.at(i) - center) * ratio;
        }
        if (polygon.size() < 3) continue;
        QColor fill = col;
        fill.setAlphaF(qBound(0.0, fill.alphaF() * fillOpacity, 1.0));
        QPen pen(col);
        pen.setWidthF(strokeW);
        pen.setJoinStyle(Qt::RoundJoin);
        painter->setPen(pen);
        painter->setBrush(fill);
        painter->drawPolygon(polygon);
        painter->setPen(Qt::NoPen);
        painter->setBrush(col);
        for (const QPointF& p : polygon) painter->drawEllipse(p, pointR, pointR);
    }
    painter->restore();
}

// ═══════════════════════════════════════════════════════════════════════════
// ElBattery
// ═══════════════════════════════════════════════════════════════════════════
ElBattery::ElBattery(double level, QWidget* parent) : ElWidget(parent), m_level(qBound(0.0, level, 100.0)) {
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Fixed);
    setFixedSize(sizeHint());
}

void ElBattery::setLevel(double level) { m_level = qBound(0.0, level, 100.0); update(); }
void ElBattery::setWarnThreshold(double threshold) { m_warnThreshold = threshold; update(); }
void ElBattery::setCharging(bool charging) { m_charging = charging; update(); }

QSize ElBattery::sizeHint() const {
    const double w = scalar(this, QStringLiteral("ElBatteryWidth"));
    const double h = scalar(this, QStringLiteral("ElBatteryHeight"));
    const double capW = scalar(this, QStringLiteral("ElBatteryCapWidth"));
    const double capGap = scalar(this, QStringLiteral("ElBatteryCapGap"));
    return QSize(qRound(w + capGap + capW), qRound(h));
}

void ElBattery::paintContent(QPainter* painter) {
    const double capW = scalar(this, QStringLiteral("ElBatteryCapWidth"));
    const double capGap = scalar(this, QStringLiteral("ElBatteryCapGap"));
    const double borderW = scalar(this, QStringLiteral("ElBatteryBorderThickness"));
    const double pad = scalar(this, QStringLiteral("ElBatteryPadding"));
    const double radius = scalar(this, QStringLiteral("ElBatteryRadius"));
    const QRectF body(0.5, 0.5, qMax(1.0, width() - capW - capGap - 1.0), height() - 1.0);
    const ElColor borderColor = color(QStringLiteral("TextSecondary"));
    paintBox(painter, body, color(QStringLiteral("BgBase")), borderColor, borderW, radius);
    const double innerX = body.left() + borderW + pad;
    const double innerY = body.top() + borderW + pad;
    const double innerW = qMax(0.0, body.width() - (borderW + pad) * 2);
    const double innerH = qMax(0.0, body.height() - (borderW + pad) * 2);
    const double fillW = innerW * qBound(0.0, m_level / 100.0, 1.0);
    ElColor fillColor = color(QStringLiteral("Primary"));
    if (m_level <= m_warnThreshold) fillColor = color(QStringLiteral("Danger"));
    else if (m_charging) fillColor = color(QStringLiteral("Success"));
    if (fillW > 0.5 && innerH > 0.5) {
        painter->fillPath(roundedPath(QRectF(innerX, innerY, fillW, innerH), qMax(0.0, radius - borderW)),
                          fillColor.toQColor());
    }
    const QRectF cap(body.right() + capGap, height() / 2.0 - innerH * 0.28, capW, innerH * 0.56);
    paintBox(painter, cap, borderColor, borderColor, 0, qMax(1.0, radius * 0.5));
    const QFont font = makePixelFont(scalar(this, QStringLiteral("ElChartLabelFontSize")));
    const QString pct = QString::number(qRound(m_level)) + QStringLiteral("%");
    drawText(painter, body, pct, font, color(QStringLiteral("TextPrimary")), int(Qt::AlignCenter), true);
    if (m_charging) {
        const double boltW = qMin(10.0, body.width() * 0.22);
        const QRectF bolt(body.center().x() + boltW, body.top() + borderW + 2, boltW, body.height() - borderW * 2 - 4);
        QPolygonF polygon;
        polygon << QPointF(bolt.center().x(), bolt.top())
                << QPointF(bolt.left(), bolt.center().y())
                << QPointF(bolt.center().x() - 1, bolt.center().y())
                << QPointF(bolt.center().x() - 1, bolt.bottom())
                << QPointF(bolt.right(), bolt.center().y())
                << QPointF(bolt.center().x() + 1, bolt.center().y());
        painter->save();
        painter->setRenderHint(QPainter::Antialiasing, true);
        painter->setPen(Qt::NoPen);
        painter->setBrush(color(QStringLiteral("Success")).toQColor());
        painter->drawPolygon(polygon);
        painter->restore();
    }
}

// ═══════════════════════════════════════════════════════════════════════════
// ElSignal
// ═══════════════════════════════════════════════════════════════════════════
ElSignal::ElSignal(int level, QWidget* parent) : ElWidget(parent), m_level(qBound(0, level, 5)) {
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Fixed);
    setFixedSize(sizeHint());
}

void ElSignal::setLevel(int level) { m_level = qBound(0, level, 5); update(); }

QSize ElSignal::sizeHint() const {
    return QSize(qRound(scalar(this, QStringLiteral("ElSignalWidth"))),
                 qRound(scalar(this, QStringLiteral("ElSignalHeight"))));
}

void ElSignal::paintContent(QPainter* painter) {
    const int bars = 5;
    const double barW = scalar(this, QStringLiteral("ElSignalBarWidth"));
    const double gap = scalar(this, QStringLiteral("ElSignalBarGap"));
    const double radius = scalar(this, QStringLiteral("ElSignalBarRadius"));
    const double totalW = bars * barW + (bars - 1) * gap;
    const double startX = (width() - totalW) / 2.0;
    const double fullH = height();
    const double fractions[bars] = {0.32, 0.5, 0.68, 0.84, 1.0};
    for (int i = 0; i < bars; ++i) {
        const double h = qMax(2.0, fullH * fractions[i]);
        const QRectF r(startX + i * (barW + gap), fullH - h, barW, h);
        const bool active = i < m_level;
        paintBox(painter, r, active ? color(QStringLiteral("Primary")) : color(QStringLiteral("Fill")),
                 kTransparent, 0, qMin(radius, barW / 2.0));
    }
}

// ═══════════════════════════════════════════════════════════════════════════
// ElLedLabel
// ═══════════════════════════════════════════════════════════════════════════
ElLedLabel::ElLedLabel(const QString& text, bool on, const QString& colorSpec, QWidget* parent)
    : ElWidget(parent), m_text(text), m_on(on), m_colorSpec(colorSpec) {
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Fixed);
    setFixedHeight(qRound(scalar(this, QStringLiteral("ElLedLabelHeight"))));
}

void ElLedLabel::setOn(bool on) { m_on = on; update(); }
void ElLedLabel::setText(const QString& text) { m_text = text; updateGeometry(); update(); }
void ElLedLabel::setLedColor(const QString& colorSpec) { m_colorSpec = colorSpec; update(); }

QColor ElLedLabel::resolvedLedColor() const {
    if (!m_colorSpec.isEmpty()) {
        ElColor parsed;
        if (ElColor::tryFromHex(m_colorSpec, &parsed)) return parsed.toQColor();
        try {
            return color(m_colorSpec).toQColor();
        } catch (const ElTokenError&) {
        }
    }
    return color(QStringLiteral("Success")).toQColor();
}

QSize ElLedLabel::sizeHint() const {
    const double dot = scalar(this, QStringLiteral("ElLedLabelDotSize"));
    const double gap = scalar(this, QStringLiteral("ElLedLabelDotTextGap"));
    const QFont font = makePixelFont(scalar(this, QStringLiteral("ElLedLabelFontSize")));
    const double textW = m_text.isEmpty() ? 14.0 : QFontMetricsF(font).horizontalAdvance(m_text);
    const double w = qMax(scalar(this, QStringLiteral("ElLedLabelWidth")), dot + gap + textW + 10.0);
    return QSize(qRound(w), qRound(scalar(this, QStringLiteral("ElLedLabelHeight"))));
}

void ElLedLabel::paintContent(QPainter* painter) {
    const double dot = scalar(this, QStringLiteral("ElLedLabelDotSize"));
    const double gap = scalar(this, QStringLiteral("ElLedLabelDotTextGap"));
    const double haloInset = scalar(this, QStringLiteral("ElLedLabelHaloInset"));
    const double haloWidth = scalar(this, QStringLiteral("ElLedLabelHaloWidth"));
    const double haloOpacity = scalar(this, QStringLiteral("ElLedLabelHaloOpacity"));
    const QFont font = makePixelFont(scalar(this, QStringLiteral("ElLedLabelFontSize")));
    const double textW = m_text.isEmpty() ? 0.0 : QFontMetricsF(font).horizontalAdvance(m_text);
    const double totalW = dot + (m_text.isEmpty() ? 0.0 : gap + textW);
    const double x = (width() - totalW) / 2.0;
    const QPointF center(x + dot / 2.0, height() / 2.0);
    const QColor led = resolvedLedColor();
    painter->save();
    painter->setRenderHint(QPainter::Antialiasing, true);
    if (m_on) {
        QColor halo = led;
        halo.setAlphaF(qBound(0.0, haloOpacity, 1.0));
        QPen haloPen(halo);
        haloPen.setWidthF(haloWidth);
        painter->setPen(haloPen);
        painter->setBrush(Qt::NoBrush);
        painter->drawEllipse(center, dot / 2.0 + haloInset, dot / 2.0 + haloInset);
        painter->setPen(Qt::NoPen);
        painter->setBrush(led);
        painter->drawEllipse(center, dot / 2.0, dot / 2.0);
    } else {
        painter->setPen(Qt::NoPen);
        painter->setBrush(color(QStringLiteral("Border")).toQColor());
        painter->drawEllipse(center, dot / 2.0, dot / 2.0);
    }
    painter->restore();
    if (!m_text.isEmpty()) {
        drawText(painter, QRectF(x + dot + gap, 0, qMax(0.0, width() - x - dot - gap), height()),
                 m_text, font, color(QStringLiteral("TextRegular")),
                 int(Qt::AlignLeft | Qt::AlignVCenter), true);
    }
}

// ═══════════════════════════════════════════════════════════════════════════
// ElGauge
// ═══════════════════════════════════════════════════════════════════════════
ElGauge::ElGauge(double value, double max, QWidget* parent)
    : ElWidget(parent), m_value(value), m_max(qMax(1e-6, max)) {}

void ElGauge::setValue(double value) { m_value = qBound(0.0, value, m_max); update(); }
void ElGauge::setMax(double max) { m_max = qMax(1e-6, max); m_value = qBound(0.0, m_value, m_max); update(); }
void ElGauge::setWarnValue(double value) { m_warnValue = value; update(); }
void ElGauge::setTitle(const QString& title) { m_title = title; update(); }
void ElGauge::setUnit(const QString& unit) { m_unit = unit; update(); }

QSize ElGauge::sizeHint() const {
    return QSize(qRound(scalar(this, QStringLiteral("ElGaugeWidth"))),
                 qRound(scalar(this, QStringLiteral("ElGaugeHeight"))));
}

void ElGauge::paintContent(QPainter* painter) {
    const double arcInset = scalar(this, QStringLiteral("ElGaugeArcInset"));
    const double arcTop = scalar(this, QStringLiteral("ElGaugeArcTop"));
    const double stroke = scalar(this, QStringLiteral("ElGaugeStrokeWidth"));
    const double titleH = scalar(this, QStringLiteral("ElGaugeTitleHeight"));
    const double valueH = scalar(this, QStringLiteral("ElGaugeValueHeight"));
    const double valueOffset = scalar(this, QStringLiteral("ElGaugeValueOffset"));
    const double hub = scalar(this, QStringLiteral("ElGaugeHubRadius"));
    const double needleInset = scalar(this, QStringLiteral("ElGaugeNeedleInset"));
    const double needleW = scalar(this, QStringLiteral("ElGaugeNeedleWidth"));
    const double centerY = height() - titleH - 6.0;
    const double radius = qMax(8.0, qMin(width() / 2.0 - arcInset, centerY - arcTop));
    const QPointF center(width() / 2.0, centerY);
    const double ratio = qBound(0.0, m_value / m_max, 1.0);
    const double startAngle = 180.0;
    const double sweep = -180.0 * ratio;
    const bool warned = m_warnValue >= 0 && m_value >= m_warnValue;
    const ElColor accent = warned ? color(QStringLiteral("Danger")) : color(QStringLiteral("Primary"));

    painter->save();
    painter->setRenderHint(QPainter::Antialiasing, true);
    const QRectF arcRect(center.x() - radius, center.y() - radius, radius * 2.0, radius * 2.0);
    QPen track(color(QStringLiteral("BorderLighter")).toQColor());
    track.setWidthF(stroke);
    track.setCapStyle(Qt::RoundCap);
    painter->setPen(track);
    painter->setBrush(Qt::NoBrush);
    painter->drawArc(arcRect, 0, 180 * 16);
    if (ratio > 0) {
        QPen valuePen(accent.toQColor());
        valuePen.setWidthF(stroke);
        valuePen.setCapStyle(Qt::RoundCap);
        painter->setPen(valuePen);
        painter->drawArc(arcRect, int(startAngle * 16), int(sweep * 16));
    }
    const double needleAngle = qDegreesToRadians(startAngle + sweep);
    const QPointF tip = center + QPointF(std::cos(needleAngle), -std::sin(needleAngle)) * qMax(2.0, radius - needleInset);
    QPen needlePen(accent.toQColor());
    needlePen.setWidthF(needleW);
    needlePen.setCapStyle(Qt::RoundCap);
    painter->setPen(needlePen);
    painter->drawLine(center, tip);
    painter->setPen(Qt::NoPen);
    painter->setBrush(accent.toQColor());
    painter->drawEllipse(center, hub, hub);
    painter->restore();

    const QFont valueFont = makePixelFont(scalar(this, QStringLiteral("ElGaugeValueFontSize")),
                                          qRound(scalar(this, QStringLiteral("ElGaugeValueFontWeight"))));
    const QString valueText = QString::number(m_value, 'f', m_value == std::round(m_value) ? 0 : 1) + m_unit;
    drawText(painter, QRectF(0, centerY - hub - valueOffset - valueH, width(), valueH),
             valueText, valueFont, warned ? accent : color(QStringLiteral("TextPrimary")),
             int(Qt::AlignCenter), true);
    if (!m_title.isEmpty()) {
        const QFont titleFont = makePixelFont(scalar(this, QStringLiteral("ElGaugeTitleFontSize")));
        drawText(painter, QRectF(0, height() - titleH, width(), titleH), m_title, titleFont,
                 color(QStringLiteral("TextSecondary")), int(Qt::AlignCenter), true);
    }
}

} // namespace ElPlus
