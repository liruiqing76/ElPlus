#pragma once

#include "ElEnums.h"
#include "ElWidget.h"

#include <QDate>
#include <QPointer>
#include <QTime>

namespace ElPlus {

/** @brief 日期选择器类型（对应 ElDatePickerType）。 */
enum class ElDatePickerType { Date, DateTime, DateRange, MonthRange, Year, Month };

/** @brief 日期快捷选项（对应 ElDateShortcut）。 */
class ElDateShortcut {
public:
    ElDateShortcut() = default;
    explicit ElDateShortcut(const QString& text, const QDate& date = QDate::currentDate())
        : text(text), date(date) {}
    QString text;
    QDate date;
};

/**
 * @brief 日期选择器（对应 ElDatePicker / el-date-picker）。
 *
 * 限制：QtCpp 版仅提供月历日视图弹层；`ElDatePickerType::Month` / `Year` 会影响
 * `valueText()` 的显示格式，但弹层仍按日选择并回写完整 QDate。
 */
class ElDatePicker : public ElWidget {
    Q_OBJECT
    Q_PROPERTY(QString el_value READ valueText WRITE setValueText)
public:
    explicit ElDatePicker(const QDate& value = QDate::currentDate(), QWidget* parent = nullptr);
    QDate date() const { return m_date; }
    void setDate(const QDate& date);
    QString valueText() const;
    void setValueText(const QString& text);
    ElDatePickerType pickerType() const { return m_type; }
    void setPickerType(ElDatePickerType type);
    QString placeholder() const { return m_placeholder; }
    void setPlaceholder(const QString& placeholder);
    bool isClearable() const { return m_clearable; }
    void setClearable(bool clearable);
    void setShortcuts(const QList<ElDateShortcut>& shortcuts) { m_shortcuts = shortcuts; }
    QList<ElDateShortcut> shortcuts() const { return m_shortcuts; }
    QSize sizeHint() const override;

signals:
    /** @brief 日期变化。 */
    void dateChanged(const QDate& date);
    /** @brief 清除日期。 */
    void cleared();

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;

private:
    QDate m_date;
    ElDatePickerType m_type = ElDatePickerType::Date;
    QString m_placeholder;
    bool m_clearable = true;
    QList<ElDateShortcut> m_shortcuts;
    mutable QPointer<QWidget> m_popup;
    QRectF m_clearRect;
};

/** @brief 时间选择器（对应 ElTimePicker）：时 / 分 / 秒列选择。 */
class ElTimePicker : public ElWidget {
    Q_OBJECT
    Q_PROPERTY(QString el_value READ valueText WRITE setValueText)
public:
    explicit ElTimePicker(const QTime& value = QTime(0, 0), QWidget* parent = nullptr);
    QTime time() const { return m_time; }
    void setTime(const QTime& time);
    QString valueText() const;
    void setValueText(const QString& text);
    QString placeholder() const { return m_placeholder; }
    void setPlaceholder(const QString& placeholder);
    bool withSeconds() const { return m_withSeconds; }
    void setWithSeconds(bool seconds);
    bool isClearable() const { return m_clearable; }
    void setClearable(bool clearable);
    QSize sizeHint() const override;

signals:
    /** @brief 时间变化。 */
    void timeChanged(const QTime& time);
    /** @brief 清除时间。 */
    void cleared();

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;

private:
    QTime m_time;
    QString m_placeholder;
    bool m_withSeconds = false;
    bool m_clearable = true;
    mutable QPointer<QWidget> m_popup;
    QRectF m_clearRect;
};

/** @brief 时间下拉选择器（对应 ElTimeSelect）：从时间列表中选择。 */
class ElTimeSelect : public ElWidget {
    Q_OBJECT
    Q_PROPERTY(QString el_value READ value WRITE setValue)
public:
    explicit ElTimeSelect(const QString& value = QString(), QWidget* parent = nullptr);
    QString value() const { return m_value; }
    void setValue(const QString& value);
    QString placeholder() const { return m_placeholder; }
    void setPlaceholder(const QString& placeholder);
    QStringList options() const { return m_options; }
    void setOptions(const QStringList& options) { m_options = options; }
    bool isClearable() const { return m_clearable; }
    void setClearable(bool clearable);
    QSize sizeHint() const override;

signals:
    /** @brief 选中时间变化。 */
    void valueChanged(const QString& value);

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;

private:
    QString m_value;
    QString m_placeholder;
    QStringList m_options;
    bool m_clearable = true;
    mutable QPointer<QWidget> m_popup;
    QRectF m_clearRect;
};

/** @brief 日历（对应 ElCalendar）：内嵌月视图。 */
class ElCalendar : public ElWidget {
    Q_OBJECT
public:
    explicit ElCalendar(const QDate& currentDate = QDate::currentDate(), QWidget* parent = nullptr);
    QDate currentDate() const { return m_currentDate; }
    void setCurrentDate(const QDate& date);
    QDate selectedDate() const { return m_selectedDate; }
    void setSelectedDate(const QDate& date);
    void setMonth(int year, int month);
    QSize sizeHint() const override;

signals:
    /** @brief 选中日期变化。 */
    void dateSelected(const QDate& date);
    /** @brief 当前显示月份变化。 */
    void monthChanged(int year, int month);

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;

private:
    struct GridGeometry {
        QRectF header;
        QRectF prev;
        QRectF next;
        QRectF week;
        double cellWidth = 0;
        double cellHeight = 0;
        double gridTop = 0;
    };
    GridGeometry geometry() const;

    QDate m_currentDate;
    QDate m_selectedDate;
};

} // namespace ElPlus
