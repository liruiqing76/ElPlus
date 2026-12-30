#include "ElPlus/ElPainting.h"
#include "ElPlus/ElTheme.h"

#include <QFontMetricsF>
#include <QPainter>
#include <QPainterPath>
#include <algorithm>

namespace ElPlus {

QPainterPath roundedPath(const QRectF& rect, double radius) {
    const double limit = qMin(rect.width(), rect.height()) / 2.0;
    const double r = std::max(0.0, std::min(radius, limit));
    QPainterPath path;
    if (r <= 0.0) {
        path.addRect(rect);
    } else {
        path.addRoundedRect(rect, r, r);
    }
    return path;
}

void paintBox(QPainter* painter,
              const QRectF& rect,
              const ElColor& bg,
              const ElColor& border,
              double borderWidth,
              double radius) {
    if (painter == nullptr) {
        return;
    }
    painter->save();
    painter->setRenderHint(QPainter::Antialiasing, true);
    if (bg.a > 0) {
        painter->fillPath(roundedPath(rect, radius), bg.toQColor());
    }
    if (border.a > 0 && borderWidth > 0) {
        const double half = borderWidth / 2.0;
        const QRectF inner = rect.adjusted(half, half, -half, -half);
        if (inner.width() > 0 && inner.height() > 0) {
            QPen pen(border.toQColor());
            pen.setWidthF(borderWidth);
            painter->setPen(pen);
            painter->setBrush(Qt::NoBrush);
            painter->drawPath(roundedPath(inner, std::max(0.0, radius - half)));
        }
    }
    painter->restore();
}

void paintBorder(QPainter* painter,
                 const QRectF& rect,
                 const ElColor& border,
                 double borderWidth,
                 double radius,
                 bool dashed) {
    if (painter == nullptr || border.a <= 0 || borderWidth <= 0) {
        return;
    }
    const double half = borderWidth / 2.0;
    const QRectF inner = rect.adjusted(half, half, -half, -half);
    if (inner.width() <= 0 || inner.height() <= 0) {
        return;
    }
    painter->save();
    painter->setRenderHint(QPainter::Antialiasing, true);
    QPen pen(border.toQColor());
    pen.setWidthF(borderWidth);
    if (dashed) {
        pen.setStyle(Qt::DashLine);
    }
    painter->setPen(pen);
    painter->setBrush(Qt::NoBrush);
    painter->drawPath(roundedPath(inner, std::max(0.0, radius - half)));
    painter->restore();
}

QFont makeFont(const QString& familyStack, double sizePx, int weight,
               bool italic, bool underline, bool strikeOut) {
    QFont font;
    const QStringList parts = familyStack.split(QLatin1Char(','), Qt::SkipEmptyParts);
    QStringList families;
    for (const QString& part : parts) {
        const QString trimmed = part.trimmed();
        if (!trimmed.isEmpty()) {
            families.append(trimmed);
        }
    }
    if (!families.isEmpty()) {
        font.setFamilies(families);
    }
    font.setPixelSize(std::max(1, qRound(sizePx)));
    font.setWeight(QFont::Weight(std::max(100, std::min(900, weight))));
    font.setItalic(italic);
    font.setUnderline(underline);
    font.setStrikeOut(strikeOut);
    return font;
}

double textWidth(const QString& text, const QFont& font) {
    return QFontMetricsF(font).horizontalAdvance(text);
}

void drawText(QPainter* painter,
              const QRectF& rect,
              const QString& text,
              const QFont& font,
              const ElColor& color,
              int align,
              bool elide,
              double margin) {
    if (painter == nullptr) {
        return;
    }
    QRectF target = rect;
    if (margin != 0.0) {
        target.adjust(margin, 0, -margin, 0);
    }
    QString output = text;
    if (elide && !output.isEmpty()) {
        output = QFontMetricsF(font).elidedText(output, Qt::ElideRight, target.width());
    }
    const Qt::Alignment alignment = align < 0
        ? (Qt::AlignLeft | Qt::AlignVCenter) : Qt::Alignment(align);
    painter->save();
    painter->setFont(font);
    painter->setPen(color.toQColor());
    painter->drawText(target, static_cast<int>(alignment), output);
    painter->restore();
}

void paintSurface(QPainter* painter,
                  const QRectF& rect,
                  const ElColor& bg,
                  const ElColor& border,
                  double borderWidth,
                  double radius,
                  const ElShadow& shadow,
                  double highlightOpacity,
                  bool pressed) {
    if (painter == nullptr) {
        return;
    }
    painter->save();
    painter->setRenderHint(QPainter::Antialiasing, true);

    if (shadow.blur > 0 && shadow.opacity > 0) {
        // 用多层半透明圆角矩形近似高斯投影：越外层偏移越大、透明度越低。
        const double depth = pressed ? 0.0 : shadow.depth;
        const int layers = 6;
        for (int i = layers; i >= 1; --i) {
            const double t = static_cast<double>(i) / layers;
            const double spread = shadow.blur * 0.5 * t;
            QRectF layer = rect.adjusted(-spread, -spread + depth, spread, spread + depth);
            QPainterPath path = roundedPath(layer, radius + spread);
            QColor layerColor = shadow.color.toQColor();
            const double alpha = shadow.opacity * (1.0 - t * 0.7) / layers * 2.2;
            layerColor.setAlphaF(std::max(0.0, std::min(1.0, shadow.color.a / 255.0 * alpha)));
            painter->fillPath(path, layerColor);
        }
    }

    paintBox(painter, rect, bg, border, borderWidth, radius);

    if (highlightOpacity > 0.0 && borderWidth > 0) {
        // 内沿高光：白色（White 令牌）内描边按透明度叠加
        const ElColor white = ElTheme::palette().color(QStringLiteral("White"));
        paintBorder(painter, rect, white.withAlpha(
                        static_cast<int>(qRound(255 * highlightOpacity))),
                    borderWidth, radius);
    }
    painter->restore();
}

ElShadow shadowToken(const QString& name) {
    try {
        return ElTheme::shadow(name);
    } catch (const ElTokenError&) {
        return ElShadow{};
    }
}

} // namespace ElPlus
