#include "ElPlus/ElForm.h"
#include "ElPlus/ElSelection.h"

#include <QBoxLayout>
#include <QFontMetricsF>
#include <QPainter>
#include <QVariant>
#include <QVBoxLayout>

namespace ElPlus {

namespace {
double scalar(const ElWidget* w, const QString& key) {
    const ElTokenValue value = w->token(key);
    return value.kind == ElTokenKind::Number ? value.number
         : value.kind == ElTokenKind::Thickness ? value.thickness.left : 0.0;
}
} // namespace

ElFormValidateResult ElFormRule::validate(const QString& value) const {
    const QString trimmed = value.trimmed();
    if (required && trimmed.isEmpty()) {
        return {false, message.isEmpty() ? QStringLiteral("该字段不能为空") : message};
    }
    if (minLength >= 0 && trimmed.size() < minLength) {
        return {false, message.isEmpty() ? QStringLiteral("长度不能少于 %1 个字符").arg(minLength) : message};
    }
    if (maxLength >= 0 && trimmed.size() > maxLength) {
        return {false, message.isEmpty() ? QStringLiteral("长度不能超过 %1 个字符").arg(maxLength) : message};
    }
    if ((hasMin || hasMax) && !trimmed.isEmpty()) {
        bool ok = false;
        const double number = trimmed.toDouble(&ok);
        if (!ok) {
            return {false, message.isEmpty() ? QStringLiteral("必须为数字") : message};
        }
        if (hasMin && number < min) {
            return {false, message.isEmpty() ? QStringLiteral("不能小于 %1").arg(min) : message};
        }
        if (hasMax && number > max) {
            return {false, message.isEmpty() ? QStringLiteral("不能大于 %1").arg(max) : message};
        }
    }
    if (!pattern.isEmpty()) {
        const QRegularExpression re(pattern);
        if (re.isValid() && !re.match(trimmed).hasMatch()) {
            return {false, message.isEmpty() ? QStringLiteral("格式不正确") : message};
        }
    }
    return {true, QString()};
}

// ── ElFormItem ─────────────────────────────────────────────────────────────
ElFormItem::ElFormItem(const QString& prop, const QString& label, QWidget* field, QWidget* parent)
    : ElWidget(parent), m_prop(prop), m_label(label) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Fixed);
    if (field != nullptr) {
        setFieldWidget(field);
    }
}

void ElFormItem::setLabel(const QString& label) { m_label = label; updateGeometry(); update(); }

void ElFormItem::setFieldWidget(QWidget* field) {
    if (m_field != nullptr && m_field != field) {
        m_field->setParent(nullptr);
    }
    m_field = field;
    if (field != nullptr) {
        field->setParent(this);
        field->show();
        layoutField();
    }
    updateGeometry();
    update();
}

void ElFormItem::setErrorMessage(const QString& message) {
    const ElValidationState nextState = message.isEmpty() ? ElValidationState::Idle
                                                          : ElValidationState::Error;
    if (m_error == message && m_state == nextState) return;
    m_error = message;
    m_state = nextState;
    emit validateChanged(m_state);
    updateGeometry();
    layoutField();
    update();
}

void ElFormItem::setLabelWidth(double width) {
    m_labelWidth = qMax(0.0, width);
    layoutField();
    updateGeometry();
    update();
}

void ElFormItem::setLabelOnTop(bool top) {
    m_labelTop = top;
    layoutField();
    updateGeometry();
    update();
}

QString ElFormItem::valueText() const {
    if (m_field.isNull()) {
        return QString();
    }
    const QVariant value = m_field->property("el_value");
    return value.isValid() ? value.toString() : QString();
}

ElFormValidateResult ElFormItem::validate() {
    ElFormValidateResult result;
    const QString value = valueText();
    for (const ElFormRule& rule : m_rules) {
        result = rule.validate(value);
        if (!result.valid()) {
            break;
        }
    }
    m_error = result.valid() ? QString() : result.message();
    m_state = result.valid() ? ElValidationState::Valid : ElValidationState::Error;
    emit validateChanged(m_state);
    updateGeometry();
    layoutField();
    update();
    return result;
}

void ElFormItem::layoutField() {
    if (m_field.isNull()) return;
    const QFont labelFont = makeFont(QStringLiteral("ElFormLabelFontSize"),
                                     qRound(scalar(this, QStringLiteral("ElFormLabelFontWeight"))));
    const QFontMetricsF lm(labelFont);
    const QFont errorFont = makePixelFont(tokenNumber(QStringLiteral("ElFormItemErrorFontSize")));
    const QFontMetricsF em(errorFont);
    const ElThickness labelMargin = tokenThickness(QStringLiteral("ElFormItemLabelMargin"));
    const double errorMargin = tokenThickness(QStringLiteral("ElFormItemErrorMargin")).top;
    const double labelH = m_labelTop ? lm.height() + tokenThickness(QStringLiteral("ElFormItemTopLabelMargin")).top : 0;
    const double fieldHeight = qMax(m_field->sizeHint().height(), 24);
    const double fieldX = m_labelTop ? 0.0 : m_labelWidth + labelMargin.left;
    const double fieldW = qMax(0.0, width() - fieldX);
    m_field->setGeometry(qRound(fieldX), qRound(labelH), qRound(fieldW), qRound(fieldHeight));
}

QSize ElFormItem::sizeHint() const {
    const QFont labelFont = makeFont(QStringLiteral("ElFormLabelFontSize"),
                                     qRound(scalar(this, QStringLiteral("ElFormLabelFontWeight"))));
    const QFontMetricsF lm(labelFont);
    const QFont errorFont = makePixelFont(tokenNumber(QStringLiteral("ElFormItemErrorFontSize")));
    const QFontMetricsF em(errorFont);
    const ElThickness labelMargin = tokenThickness(QStringLiteral("ElFormItemLabelMargin"));
    const double errorMargin = tokenThickness(QStringLiteral("ElFormItemErrorMargin")).top;
    const double fieldHeight = m_field.isNull() ? 32 : qMax(m_field->sizeHint().height(), 24);
    const double fieldWidth = m_field.isNull() ? 200 : m_field->sizeHint().width();
    if (m_labelTop) {
        const double topMargin = tokenThickness(QStringLiteral("ElFormItemTopLabelMargin")).top;
        double h = lm.height() + topMargin + fieldHeight;
        if (!m_error.isEmpty()) h += errorMargin + em.height();
        return QSize(qRound(qMax(fieldWidth, lm.horizontalAdvance(m_label))), qRound(h));
    }
    double h = qMax(fieldHeight, lm.height());
    if (!m_error.isEmpty()) h = fieldHeight + errorMargin + em.height();
    return QSize(qRound(m_labelWidth + labelMargin.left + fieldWidth), qRound(h));
}

void ElFormItem::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    layoutField();
}

void ElFormItem::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const QFont labelFont = makeFont(QStringLiteral("ElFormLabelFontSize"),
                                     qRound(scalar(this, QStringLiteral("ElFormLabelFontWeight"))));
    const QFontMetricsF lm(labelFont);
    const QFont errorFont = makePixelFont(tokenNumber(QStringLiteral("ElFormItemErrorFontSize")));
    const ElThickness labelMargin = tokenThickness(QStringLiteral("ElFormItemLabelMargin"));
    const double errorMargin = tokenThickness(QStringLiteral("ElFormItemErrorMargin")).top;
    const double fieldHeight = m_field.isNull() ? 32 : qMax(m_field->sizeHint().height(), 24);
    const double labelH = m_labelTop ? lm.height() : fieldHeight;

    if (!m_label.isEmpty()) {
        QString labelText = m_label;
        double x = 0;
        if (!m_labelTop && !m_rules.isEmpty() && m_rules.first().required) {
            const double gap = scalar(this, QStringLiteral("ElFormItemRequiredGap"));
            const QFontMetricsF starMetrics(lm);
            Q_UNUSED(starMetrics);
            labelText = QStringLiteral("* %1").arg(m_label);
            Q_UNUSED(gap);
        }
        const int align = m_labelTop
            ? int(Qt::AlignLeft | Qt::AlignVCenter)
            : int(Qt::AlignRight | Qt::AlignVCenter);
        const double labelW = m_labelTop ? rect.width() : m_labelWidth;
        if (!m_labelTop) {
            x = 0;
        }
        drawText(painter, QRectF(x, 0, labelW, labelH), labelText, labelFont,
                 m_rules.isEmpty() || !m_rules.first().required
                     ? color(QStringLiteral("TextRegular"))
                     : color(QStringLiteral("TextRegular")),
                 align, true);
        if (!m_labelTop && !m_rules.isEmpty() && m_rules.first().required) {
            // 必填星号用 Danger 色单独绘制在标签末尾更精确；当前文本已经包含星号。
        }
    }
    if (!m_error.isEmpty()) {
        const double y = (m_labelTop ? lm.height() + tokenThickness(QStringLiteral("ElFormItemTopLabelMargin")).top : 0)
            + fieldHeight + errorMargin;
        drawText(painter, QRectF(m_labelTop ? 0 : m_labelWidth + labelMargin.left, y,
                                 rect.width(), QFontMetricsF(errorFont).height()),
                 m_error, errorFont, color(QStringLiteral("Danger")),
                 int(Qt::AlignLeft | Qt::AlignVCenter), true);
    }
}

// ── ElForm ─────────────────────────────────────────────────────────────────
ElForm::ElForm(QWidget* parent) : ElWidget(parent) {
    auto* layout = new QVBoxLayout(this);
    const ElThickness margin = tokenThickness(QStringLiteral("ElFormItemMargin"));
    layout->setContentsMargins(0, 0, 0, 0);
    layout->setSpacing(qRound(margin.bottom));
    m_layout = layout;
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Preferred);
}

ElFormItem* ElForm::addField(const QString& prop, const QString& label, QWidget* field,
                             const QList<ElFormRule>& rules) {
    auto* item = new ElFormItem(prop, label, field, this);
    item->setRules(rules);
    return addItem(item);
}

ElFormItem* ElForm::addItem(ElFormItem* item) {
    if (item == nullptr) return nullptr;
    item->setParent(this);
    item->setLabelWidth(m_labelWidth);
    item->setLabelOnTop(m_labelTop);
    m_items.append(item);
    m_layout->addWidget(item);
    connect(item, &ElFormItem::validateChanged, this, [this, item](ElValidationState state) {
        emit validateChanged(item->prop(), state != ElValidationState::Error);
    });
    updateGeometry();
    return item;
}

QList<ElFormItem*> ElForm::items() const {
    QList<ElFormItem*> result;
    for (const auto& item : m_items) {
        if (!item.isNull()) result.append(item.data());
    }
    return result;
}

ElFormValidateResult ElForm::validate() {
    ElFormValidateResult overall(true, QString());
    for (const auto& item : m_items) {
        if (item.isNull()) continue;
        const ElFormValidateResult result = item->validate();
        if (!result.valid() && overall.valid()) {
            overall = result;
        }
    }
    return overall;
}

void ElForm::clearValidate() {
    for (const auto& item : m_items) {
        if (!item.isNull()) {
            item->setErrorMessage(QString());
        }
    }
}

void ElForm::setLabelWidth(double width) {
    m_labelWidth = qMax(0.0, width);
    for (const auto& item : m_items) {
        if (!item.isNull()) item->setLabelWidth(m_labelWidth);
    }
    updateGeometry();
}

void ElForm::setLabelOnTop(bool top) {
    m_labelTop = top;
    for (const auto& item : m_items) {
        if (!item.isNull()) item->setLabelOnTop(top);
    }
    updateGeometry();
    update();
}

QSize ElForm::sizeHint() const {
    const QSize hint = m_layout != nullptr ? m_layout->sizeHint() : QSize();
    return hint.isValid() ? hint : QSize(300, 120);
}

void ElForm::paintContent(QPainter* painter) { Q_UNUSED(painter); }

} // namespace ElPlus
