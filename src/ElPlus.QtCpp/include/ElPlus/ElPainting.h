#pragma once

#include "ElColor.h"
#include "ElTokens.h"

#include <QFont>
#include <QPainterPath>
#include <QRectF>
#include <QString>

class QPainter;

namespace ElPlus {

/** @brief 构造圆角矩形路径（半径自动钳制到短边一半）。 */
QPainterPath roundedPath(const QRectF& rect, double radius);

/**
 * @brief 绘制圆角背景与内描边（边框完整落在 rect 内，对齐 WPF Border 行为）。
 * @param radius 圆角半径，自动钳制。
 */
void paintBox(QPainter* painter,
              const QRectF& rect,
              const ElColor& bg,
              const ElColor& border = ElColor(0, 0, 0, 0),
              double borderWidth = 1.0,
              double radius = 0.0);

/**
 * @brief 仅绘制描边（可选虚线）。
 */
void paintBorder(QPainter* painter,
                 const QRectF& rect,
                 const ElColor& border,
                 double borderWidth,
                 double radius,
                 bool dashed = false);

/**
 * @brief 按字体族栈与像素字号构造 QFont（weight 为 100~900 数值）。
 */
QFont makeFont(const QString& familyStack, double sizePx, int weight = 400,
               bool italic = false, bool underline = false, bool strikeOut = false);

/** @brief 文本宽度（像素）。 */
double textWidth(const QString& text, const QFont& font);

/**
 * @brief 在矩形内绘制单行文本。
 * @param align 默认左对齐垂直居中；elide 为 true 时右侧省略号截断。
 */
void drawText(QPainter* painter,
              const QRectF& rect,
              const QString& text,
              const QFont& font,
              const ElColor& color,
              int align = -1,
              bool elide = false,
              double margin = 0.0);

/**
 * @brief 绘制带景深的圆角表面：底层投影 + 表面 + 内沿高光。
 *
 * 投影规格来自组件阴影令牌（如 ElButtonShadow），通过分层半透明圆角矩形近似模糊，
 * 颜色只使用令牌内的阴影颜色与透明度，不写死颜色字面量。
 */
void paintSurface(QPainter* painter,
                  const QRectF& rect,
                  const ElColor& bg,
                  const ElColor& border,
                  double borderWidth,
                  double radius,
                  const ElShadow& shadow,
                  double highlightOpacity = 0.0,
                  bool pressed = false);

/** @brief 读取当前主题中的阴影令牌，失败时返回零阴影（不抛异常）。 */
ElShadow shadowToken(const QString& name);

} // namespace ElPlus
