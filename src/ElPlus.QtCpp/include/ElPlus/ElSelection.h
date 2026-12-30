#pragma once

#include "ElEnums.h"
#include "ElWidget.h"

#include <QPointer>
#include <QStringList>

class QBoxLayout;
class QLineEdit;

namespace ElPlus {

/** @brief 复选框（对应 ElCheckbox）。 */
class ElCheckbox : public ElWidget {
    Q_OBJECT
public:
    explicit ElCheckbox(const QString& text = QString(), bool checked = false,
                        QWidget* parent = nullptr);
    QString text() const { return m_text; }
    void setText(const QString& text);
    QString value() const { return m_value; }
    void setValue(const QString& value) { m_value = value; }
    bool isChecked() const { return m_checked; }
    void setChecked(bool checked);
    bool isIndeterminate() const { return m_indeterminate; }
    void setIndeterminate(bool indeterminate);
    QSize sizeHint() const override;

signals:
    /** @brief 勾选状态变化。 */
    void toggled(bool checked);

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void keyPressEvent(QKeyEvent* event) override;

    void toggle();

    QString m_text;
    QString m_value;
    bool m_checked = false;
    bool m_indeterminate = false;
};

/** @brief 复选框按钮（对应 ElCheckboxButton）。 */
class ElCheckboxButton : public ElCheckbox {
    Q_OBJECT
public:
    explicit ElCheckboxButton(const QString& text = QString(), bool checked = false,
                              QWidget* parent = nullptr);
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;
};

/** @brief 复选框组（对应 ElCheckboxGroup）。 */
class ElCheckboxGroup : public ElWidget {
    Q_OBJECT
public:
    explicit ElCheckboxGroup(ElDirection direction = ElDirection::Horizontal,
                             QWidget* parent = nullptr);
    ElCheckbox* add(ElCheckbox* checkbox);
    QList<ElCheckbox*> checkboxes() const;
    QStringList value() const;
    void setValue(const QStringList& values);
    ElDirection direction() const { return m_direction; }
    void setDirection(ElDirection direction);
    QSize sizeHint() const override;

signals:
    /** @brief 选中值集合变化。 */
    void valueChanged(const QStringList& values);

protected:
    void paintContent(QPainter* painter) override;

private:
    void onChildToggled(ElCheckbox* checkbox, bool checked);

    ElDirection m_direction = ElDirection::Horizontal;
    QBoxLayout* m_layout = nullptr;
    QList<QPointer<ElCheckbox>> m_items;
};

/** @brief 单选框（对应 ElRadio）。 */
class ElRadio : public ElWidget {
    Q_OBJECT
public:
    explicit ElRadio(const QString& text = QString(), bool checked = false,
                     QWidget* parent = nullptr);
    QString text() const { return m_text; }
    void setText(const QString& text);
    QString value() const { return m_value; }
    void setValue(const QString& value) { m_value = value; }
    bool isChecked() const { return m_checked; }
    void setChecked(bool checked);
    QSize sizeHint() const override;

signals:
    /** @brief 选中状态变化。 */
    void toggled(bool checked);

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void keyPressEvent(QKeyEvent* event) override;
    void toggle();

    QString m_text;
    QString m_value;
    bool m_checked = false;
};

/** @brief 单选框按钮（对应 ElRadioButton）。 */
class ElRadioButton : public ElRadio {
    Q_OBJECT
public:
    explicit ElRadioButton(const QString& text = QString(), bool checked = false,
                           QWidget* parent = nullptr);
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;
};

/** @brief 单选框组（对应 ElRadioGroup），同组互斥。 */
class ElRadioGroup : public ElWidget {
    Q_OBJECT
public:
    explicit ElRadioGroup(ElDirection direction = ElDirection::Horizontal,
                          QWidget* parent = nullptr);
    ElRadio* add(ElRadio* radio);
    QList<ElRadio*> radios() const;
    QString value() const { return m_value; }
    void setValue(const QString& value);
    ElDirection direction() const { return m_direction; }
    void setDirection(ElDirection direction);
    QSize sizeHint() const override;

signals:
    /** @brief 选中值变化。 */
    void valueChanged(const QString& value);

protected:
    void paintContent(QPainter* painter) override;

private:
    void onChildToggled(ElRadio* radio, bool checked);

    ElDirection m_direction = ElDirection::Horizontal;
    QBoxLayout* m_layout = nullptr;
    QList<QPointer<ElRadio>> m_items;
    QString m_value;
};

/** @brief 开关（对应 ElSwitch）。 */
class ElSwitch : public ElWidget {
    Q_OBJECT
public:
    explicit ElSwitch(bool checked = false, QWidget* parent = nullptr);
    bool isChecked() const { return m_checked; }
    void setChecked(bool checked);
    QString activeText() const { return m_activeText; }
    void setActiveText(const QString& text);
    QString inactiveText() const { return m_inactiveText; }
    void setInactiveText(const QString& text);
    QSize sizeHint() const override;

signals:
    /** @brief 开关状态变化。 */
    void toggled(bool checked);

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void keyPressEvent(QKeyEvent* event) override;

private:
    bool m_checked = false;
    QString m_activeText;
    QString m_inactiveText;
};

/** @brief 滑块（对应 ElSlider）。 */
class ElSlider : public ElWidget {
    Q_OBJECT
public:
    explicit ElSlider(int value = 0, int minimum = 0, int maximum = 100, QWidget* parent = nullptr);
    int value() const { return m_value; }
    void setValue(int value);
    int minimum() const { return m_minimum; }
    void setMinimum(int minimum);
    int maximum() const { return m_maximum; }
    void setMaximum(int maximum);
    int step() const { return m_step; }
    void setStep(int step);
    bool showInput() const { return m_showInput; }
    void setShowInput(bool show);
    QSize sizeHint() const override;

signals:
    /** @brief 滑动值变化。 */
    void valueChanged(int value);

protected:
    void paintContent(QPainter* painter) override;
    void mousePressEvent(QMouseEvent* event) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void resizeEvent(QResizeEvent* event) override;
    void onThemeChanged() override;

private:
    QRectF trackRect() const;
    double ratio() const;
    void setValueFromPosition(double x);
    void syncInput();
    void layoutInput();
    void commitInput();

    int m_value = 0;
    int m_minimum = 0;
    int m_maximum = 100;
    int m_step = 1;
    bool m_showInput = false;
    bool m_dragging = false;
    QPointer<QLineEdit> m_input;
};

/** @brief 评分（对应 ElRate）。 */
class ElRate : public ElWidget {
    Q_OBJECT
public:
    explicit ElRate(int max = 5, QWidget* parent = nullptr);
    double value() const { return m_value; }
    void setValue(double value);
    int max() const { return m_max; }
    void setMax(int max);
    bool allowHalf() const { return m_allowHalf; }
    void setAllowHalf(bool allow);
    bool showText() const { return m_showText; }
    void setShowText(bool show);
    QStringList texts() const { return m_texts; }
    void setTexts(const QStringList& texts);
    QSize sizeHint() const override;

signals:
    /** @brief 评分变化。 */
    void valueChanged(double value);

protected:
    void paintContent(QPainter* painter) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;

private:
    double starSize() const;
    double hitValue(const QPointF& pos) const;
    int m_max = 5;
    double m_value = 0;
    double m_hoverValue = -1;
    bool m_allowHalf = false;
    bool m_showText = false;
    QStringList m_texts;
};

} // namespace ElPlus
