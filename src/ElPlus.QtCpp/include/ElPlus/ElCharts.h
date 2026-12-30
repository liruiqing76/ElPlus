#pragma once

#include "ElEnums.h"
#include "ElWidget.h"

#include <QList>
#include <QStringList>

namespace ElPlus {

// ═══════════════════════════════════════════════════════════════════════════
// Chart
// ═══════════════════════════════════════════════════════════════════════════

/** @brief 直角坐标图表系列（对应 ElChartSeries）。 */
class ElChartSeries {
public:
    ElChartSeries() = default;
    explicit ElChartSeries(const QString& name, const QList<double>& values = {},
                           const QString& colorSpec = QString(),
                           const QString& kind = QString(), bool smooth = false)
        : name(name), values(values), colorSpec(colorSpec), kind(kind), smooth(smooth) {}
    QString name;
    QList<double> values;
    QString colorSpec;
    QString kind;
    bool smooth = false;
};

/** @brief 柱状 / 折线 / 面积图（对应 ElChart / el-chart）。 */
class ElChart : public ElWidget {
    Q_OBJECT
public:
    explicit ElChart(QWidget* parent = nullptr);

    QString chartType() const { return m_chartType; }
    void setChartType(const QString& type);
    QString title() const { return m_title; }
    void setTitle(const QString& title);
    QStringList categories() const { return m_categories; }
    void setCategories(const QStringList& categories);
    QList<ElChartSeries> series() const { return m_series; }
    void setSeries(const QList<ElChartSeries>& series);
    void setData(const QStringList& categories, const QList<ElChartSeries>& series);
    void addSeries(const QString& name, const QList<double>& values, const QString& colorSpec = QString());
    void clear();
    bool showLegend() const { return m_showLegend; }
    void setShowLegend(bool show);
    bool showGrid() const { return m_showGrid; }
    void setShowGrid(bool show);
    bool smooth() const { return m_smooth; }
    void setSmooth(bool smooth);
    bool stack() const { return m_stack; }
    void setStack(bool stack);
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;

private:
    QColor seriesColor(int index, const ElChartSeries& series) const;
    QRectF plotRect(double titleH, double legendH) const;

    QString m_chartType = QStringLiteral("Bar");
    QString m_title;
    QStringList m_categories;
    QList<ElChartSeries> m_series;
    bool m_showLegend = true;
    bool m_showGrid = true;
    bool m_smooth = false;
    bool m_stack = false;
    int m_hoverIndex = -1;
};

/** @brief 饼图 / 环形图扇区（对应 ElPieSlice）。 */
class ElPieSlice {
public:
    ElPieSlice() = default;
    explicit ElPieSlice(const QString& name, double value = 0.0, const QString& colorSpec = QString())
        : name(name), value(value), colorSpec(colorSpec) {}
    QString name;
    double value = 0.0;
    QString colorSpec;
};

/** @brief 饼图 / 环形图（对应 ElPieChart）。 */
class ElPieChart : public ElWidget {
    Q_OBJECT
public:
    explicit ElPieChart(QWidget* parent = nullptr);
    QList<ElPieSlice> data() const { return m_slices; }
    void setData(const QList<ElPieSlice>& slices);
    void addSlice(const QString& name, double value, const QString& colorSpec = QString());
    void clear();
    bool donut() const { return m_donut; }
    void setDonut(bool donut);
    double innerRatio() const { return m_innerRatio; }
    void setInnerRatio(double ratio);
    QString centerText() const { return m_centerText; }
    void setCenterText(const QString& text);
    QString title() const { return m_title; }
    void setTitle(const QString& title);
    bool showLegend() const { return m_showLegend; }
    void setShowLegend(bool show);
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;

private:
    QColor sliceColor(int index, const ElPieSlice& slice) const;
    QPointF pieCenter() const;
    double pieRadius() const;

    QList<ElPieSlice> m_slices;
    bool m_donut = false;
    double m_innerRatio = 0.55;
    QString m_centerText;
    QString m_title;
    bool m_showLegend = true;
    int m_hoverIndex = -1;
};

/** @brief 雷达图系列（对应 ElRadarSeries）。 */
class ElRadarSeries {
public:
    ElRadarSeries() = default;
    explicit ElRadarSeries(const QString& name, const QList<double>& values = {},
                           const QString& colorSpec = QString())
        : name(name), values(values), colorSpec(colorSpec) {}
    QString name;
    QList<double> values;
    QString colorSpec;
};

/** @brief 雷达图（对应 ElRadarChart）。 */
class ElRadarChart : public ElWidget {
    Q_OBJECT
public:
    explicit ElRadarChart(QWidget* parent = nullptr);
    QStringList indicators() const { return m_indicators; }
    void setIndicators(const QStringList& indicators);
    QList<ElRadarSeries> series() const { return m_series; }
    void setSeries(const QList<ElRadarSeries>& series);
    void setData(const QStringList& indicators, const QList<ElRadarSeries>& series);
    QString title() const { return m_title; }
    void setTitle(const QString& title);
    bool showLegend() const { return m_showLegend; }
    void setShowLegend(bool show);
    int levels() const { return m_levels; }
    void setLevels(int levels);
    double indicatorMax() const { return m_indicatorMax; }
    void setIndicatorMax(double max);
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;

private:
    QColor seriesColor(int index, const ElRadarSeries& series) const;

    QStringList m_indicators;
    QList<ElRadarSeries> m_series;
    QString m_title;
    bool m_showLegend = true;
    int m_levels = 4;
    double m_indicatorMax = 100.0;
};

// ═══════════════════════════════════════════════════════════════════════════
// Industrial
// ═══════════════════════════════════════════════════════════════════════════

/** @brief 电池电量（对应 ElBattery）：低电量告警 + 充电状态。 */
class ElBattery : public ElWidget {
    Q_OBJECT
public:
    explicit ElBattery(double level = 80, QWidget* parent = nullptr);
    double level() const { return m_level; }
    void setLevel(double level);
    double warnThreshold() const { return m_warnThreshold; }
    void setWarnThreshold(double threshold);
    bool charging() const { return m_charging; }
    void setCharging(bool charging);
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;

private:
    double m_level = 80;
    double m_warnThreshold = 20;
    bool m_charging = false;
};

/** @brief 信号强度（对应 ElSignal）：5 格信号柱。 */
class ElSignal : public ElWidget {
    Q_OBJECT
public:
    explicit ElSignal(int level = 5, QWidget* parent = nullptr);
    int level() const { return m_level; }
    void setLevel(int level);
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;

private:
    int m_level = 5;
};

/** @brief LED 状态标签（对应 ElLedLabel）：发光圆点 + 文案。 */
class ElLedLabel : public ElWidget {
    Q_OBJECT
public:
    explicit ElLedLabel(const QString& text = QString(), bool on = true,
                        const QString& colorSpec = QString(), QWidget* parent = nullptr);
    bool isOn() const { return m_on; }
    void setOn(bool on);
    QString text() const { return m_text; }
    void setText(const QString& text);
    QString ledColor() const { return m_colorSpec; }
    void setLedColor(const QString& colorSpec);
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;

private:
    QColor resolvedLedColor() const;

    QString m_text;
    bool m_on = true;
    QString m_colorSpec;
};

/** @brief 仪表盘（对应 ElGauge）：半圆刻度 + 指针 + 告警值。 */
class ElGauge : public ElWidget {
    Q_OBJECT
public:
    explicit ElGauge(double value = 0, double max = 100, QWidget* parent = nullptr);
    double value() const { return m_value; }
    void setValue(double value);
    double max() const { return m_max; }
    void setMax(double max);
    double warnValue() const { return m_warnValue; }
    void setWarnValue(double value);
    void clearWarnValue() { m_warnValue = -1; update(); }
    QString title() const { return m_title; }
    void setTitle(const QString& title);
    QString unit() const { return m_unit; }
    void setUnit(const QString& unit);
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;

private:
    double m_value = 0;
    double m_max = 100;
    double m_warnValue = -1;
    QString m_title;
    QString m_unit;
};

} // namespace ElPlus
