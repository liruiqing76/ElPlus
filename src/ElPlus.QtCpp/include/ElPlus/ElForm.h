#pragma once

#include "ElEnums.h"
#include "ElWidget.h"

#include <QList>
#include <QPointer>
#include <QRegularExpression>
#include <QString>

class QBoxLayout;
class QVBoxLayout;

namespace ElPlus {

/** @brief 表单校验触发时机。 */
enum class ElFormTrigger { Blur, Change };

/** @brief 表单项校验状态。 */
enum class ElValidationState { Idle, Validating, Valid, Error };

/** @brief 表单校验结果。 */
class ElFormValidateResult {
public:
    ElFormValidateResult() = default;
    ElFormValidateResult(bool valid, const QString& message = QString())
        : m_valid(valid), m_message(message) {}
    bool valid() const { return m_valid; }
    QString message() const { return m_message; }
private:
    bool m_valid = true;
    QString m_message;
};

/** @brief 单条表单校验规则。 */
class ElFormRule {
public:
    ElFormRule() = default;

    bool required = false;
    int minLength = -1;
    int maxLength = -1;
    double min = 0;
    bool hasMin = false;
    double max = 0;
    bool hasMax = false;
    QString pattern;
    QString message;
    ElFormTrigger trigger = ElFormTrigger::Blur;

    ElFormRule& setRequired(bool value) { required = value; return *this; }
    ElFormRule& setLength(int minLen, int maxLen = -1) {
        minLength = minLen;
        maxLength = maxLen;
        return *this;
    }
    ElFormRule& setRange(double low, double high) {
        min = low; max = high; hasMin = true; hasMax = true;
        return *this;
    }
    ElFormRule& setPattern(const QString& regex) { pattern = regex; return *this; }
    ElFormRule& setMessage(const QString& text) { message = text; return *this; }
    ElFormRule& setTrigger(ElFormTrigger value) { trigger = value; return *this; }

    /** @brief 检查文本值；通过返回 valid=true。 */
    ElFormValidateResult validate(const QString& value) const;
};

/** @brief 表单项（对应 ElFormItem）：标签 + 字段控件 + 错误提示。 */
class ElFormItem : public ElWidget {
    Q_OBJECT
public:
    explicit ElFormItem(const QString& prop = QString(), const QString& label = QString(),
                        QWidget* field = nullptr, QWidget* parent = nullptr);
    QString prop() const { return m_prop; }
    QString label() const { return m_label; }
    void setLabel(const QString& label);
    QWidget* fieldWidget() const { return m_field; }
    void setFieldWidget(QWidget* field);
    QString errorMessage() const { return m_error; }
    void setErrorMessage(const QString& message);
    ElValidationState validationState() const { return m_state; }
    QList<ElFormRule> rules() const { return m_rules; }
    void setRules(const QList<ElFormRule>& rules) { m_rules = rules; }
    void addRule(const ElFormRule& rule) { m_rules.append(rule); }
    double labelWidth() const { return m_labelWidth; }
    void setLabelWidth(double width);
    bool labelOnTop() const { return m_labelTop; }
    void setLabelOnTop(bool top);
    QString valueText() const;
    ElFormValidateResult validate();
    QSize sizeHint() const override;

signals:
    /** @brief 校验状态变化。 */
    void validateChanged(ElValidationState state);

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;

private:
    void layoutField();

    QString m_prop;
    QString m_label;
    QPointer<QWidget> m_field;
    QList<ElFormRule> m_rules;
    QString m_error;
    ElValidationState m_state = ElValidationState::Idle;
    double m_labelWidth = 80;
    bool m_labelTop = false;
};

/** @brief 表单容器（对应 ElForm）：管理多个 ElFormItem 与整体校验。 */
class ElForm : public ElWidget {
    Q_OBJECT
public:
    explicit ElForm(QWidget* parent = nullptr);
    ElFormItem* addField(const QString& prop, const QString& label, QWidget* field,
                         const QList<ElFormRule>& rules = {});
    ElFormItem* addItem(ElFormItem* item);
    QList<ElFormItem*> items() const;
    ElFormValidateResult validate();
    void clearValidate();
    double labelWidth() const { return m_labelWidth; }
    void setLabelWidth(double width);
    bool labelOnTop() const { return m_labelTop; }
    void setLabelOnTop(bool top);
    QSize sizeHint() const override;

signals:
    /** @brief 任一表单项校验结果变化。 */
    void validateChanged(const QString& prop, bool valid);

protected:
    void paintContent(QPainter* painter) override;

private:
    QVBoxLayout* m_layout = nullptr;
    QList<QPointer<ElFormItem>> m_items;
    double m_labelWidth = 80;
    bool m_labelTop = false;
};

} // namespace ElPlus
