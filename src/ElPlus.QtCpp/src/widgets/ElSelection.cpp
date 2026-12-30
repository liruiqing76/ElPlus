#include "ElPlus/ElSelection.h"
#include "ElPlus/ElIcons.h"
#include "ElPlus/ElPainting.h"

#include <QBoxLayout>
#include <QKeyEvent>
#include <QLineEdit>
#include <QMouseEvent>
#include <QPainter>
#include <QSignalBlocker>
#include <cmath>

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
// ElCheckbox
// ═══════════════════════════════════════════════════════════════════════════
ElCheckbox::ElCheckbox(const QString& text, bool checked, QWidget* parent)
    : ElWidget(parent), m_text(text), m_value(text), m_checked(checked) {
    setFocusPolicy(Qt::StrongFocus);
    setCursor(Qt::PointingHandCursor);
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Fixed);
}

void ElCheckbox::setText(const QString& text) { m_text = text; updateGeometry(); update(); }
void ElCheckbox::setChecked(bool checked) {
    if (m_checked == checked) return;
    m_checked = checked;
    if (checked) m_indeterminate = false;
    emit toggled(m_checked);
    update();
}
void ElCheckbox::setIndeterminate(bool indeterminate) {
    m_indeterminate = indeterminate;
    update();
}

QSize ElCheckbox::sizeHint() const {
    const QString suffix = sizeVariant();
    const QFont font = makeFont(QStringLiteral("ElCheckboxFontSize%1").arg(suffix));
    const double box = tokenNumber(QStringLiteral("ElCheckboxSize%1").arg(suffix));
    const double gap = m_text.isEmpty() ? 0.0
        : tokenThickness(QStringLiteral("ElCheckboxGap")).left;
    return QSize(qRound(box + gap + textWidth(m_text, font)),
                 qRound(qMax(tokenNumber(QStringLiteral("ElCheckboxHeight%1").arg(suffix)), box)));
}

void ElCheckbox::toggle() {
    if (!isEnabled()) return;
    setChecked(!m_checked);
}

void ElCheckbox::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const QString suffix = sizeVariant();
    const double box = tokenNumber(QStringLiteral("ElCheckboxSize%1").arg(suffix));
    const double radius = tokenNumber(QStringLiteral("ElCheckboxRadius"));
    const double borderWidth = tokenThickness(QStringLiteral("ElCheckboxBorderWidth")).left;
    const bool disabled = !isEnabled();
    ElColor bg = color(QStringLiteral("BgBase"));
    ElColor border = color(QStringLiteral("Border"));
    ElColor fg = color(QStringLiteral("TextRegular"));
    if (disabled) {
        fg = color(QStringLiteral("TextDisabled"));
        if (m_checked || m_indeterminate) {
            bg = color(QStringLiteral("PrimaryLight5"));
            border = bg;
        } else {
            bg = color(QStringLiteral("FillLight"));
            border = color(QStringLiteral("BorderLight"));
        }
    } else if (m_checked || m_indeterminate) {
        bg = m_hovered ? color(QStringLiteral("PrimaryLight3")) : color(QStringLiteral("Primary"));
        border = color(QStringLiteral("Primary"));
    } else if (m_hovered) {
        border = color(QStringLiteral("Primary"));
    }
    const QRectF boxRect(rect.left(), rect.center().y() - box / 2.0, box, box);
    paintBox(painter, boxRect, bg, border, borderWidth, radius);
    if (m_indeterminate) {
        const double barW = box * 0.55;
        const double barH = qMax(1.5, box * 0.12);
        painter->fillRect(QRectF(boxRect.center().x() - barW / 2.0,
                                 boxRect.center().y() - barH / 2.0, barW, barH),
                          color(QStringLiteral("White")).toQColor());
    } else if (m_checked) {
        const double iconSize = scalar(this, QStringLiteral("ElCheckboxIconSize%1").arg(suffix));
        QRectF iconRect(0, 0, iconSize, iconSize);
        iconRect.moveCenter(boxRect.center());
        ElIcons::paint(painter, iconRect, QStringLiteral("check"), color(QStringLiteral("White")));
    }
    if (!m_text.isEmpty()) {
        const QFont font = makeFont(QStringLiteral("ElCheckboxFontSize%1").arg(suffix));
        const double gap = tokenThickness(QStringLiteral("ElCheckboxGap")).left;
        drawText(painter, QRectF(boxRect.right() + gap, rect.top(),
                                 rect.right() - boxRect.right() - gap, rect.height()),
                 m_text, font, fg, int(Qt::AlignLeft | Qt::AlignVCenter), true);
    }
    paintFocusRing(painter, boxRect, radius);
}

void ElCheckbox::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && isEnabled()
        && rect().contains(event->position().toPoint())) {
        toggle();
        event->accept();
        return;
    }
    ElWidget::mouseReleaseEvent(event);
}

void ElCheckbox::keyPressEvent(QKeyEvent* event) {
    if (event->key() == Qt::Key_Space) {
        toggle();
        event->accept();
        return;
    }
    ElWidget::keyPressEvent(event);
}

// ── ElCheckboxButton ───────────────────────────────────────────────────────
ElCheckboxButton::ElCheckboxButton(const QString& text, bool checked, QWidget* parent)
    : ElCheckbox(text, checked, parent) {
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Fixed);
}

QSize ElCheckboxButton::sizeHint() const {
    const QString suffix = sizeVariant();
    const double height = tokenNumber(QStringLiteral("ElCheckboxHeight%1").arg(suffix));
    const ElThickness padding = tokenThickness(QStringLiteral("ElCheckboxButtonPadding%1").arg(suffix));
    const QFont font = makeFont(QStringLiteral("ElCheckboxFontSize%1").arg(suffix));
    return QSize(qRound(padding.left + padding.right + textWidth(m_text, font)), qRound(height));
}

void ElCheckboxButton::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const QString suffix = sizeVariant();
    const double radius = tokenNumber(QStringLiteral("ElCheckboxButtonRadius"));
    const double borderWidth = tokenThickness(QStringLiteral("ElCheckboxBorderWidth")).left;
    const bool disabled = !isEnabled();
    ElColor bg = color(QStringLiteral("BgBase"));
    ElColor border = color(QStringLiteral("Border"));
    ElColor fg = color(QStringLiteral("TextRegular"));
    if (m_checked) {
        bg = disabled ? color(QStringLiteral("PrimaryLight5")) : color(QStringLiteral("Primary"));
        border = bg;
        fg = color(QStringLiteral("White"));
    } else if (disabled) {
        bg = color(QStringLiteral("FillLight"));
        border = color(QStringLiteral("BorderLight"));
        fg = color(QStringLiteral("TextDisabled"));
    } else if (m_hovered) {
        border = color(QStringLiteral("Primary"));
        fg = color(QStringLiteral("Primary"));
    }
    paintBox(painter, rect, bg, border, borderWidth, radius);
    const QFont font = makeFont(QStringLiteral("ElCheckboxFontSize%1").arg(suffix));
    drawText(painter, rect, m_text, font, fg, int(Qt::AlignCenter), true);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElCheckboxGroup
// ═══════════════════════════════════════════════════════════════════════════
ElCheckboxGroup::ElCheckboxGroup(ElDirection direction, QWidget* parent)
    : ElWidget(parent), m_direction(direction) {
    auto* layout = new QBoxLayout(direction == ElDirection::Horizontal ? QBoxLayout::LeftToRight
                                                                       : QBoxLayout::TopToBottom, this);
    layout->setContentsMargins(0, 0, 0, 0);
    layout->setSpacing(qRound(scalar(this, QStringLiteral("ElCheckboxGroupGap"))));
    m_layout = layout;
    setSizePolicy(QSizePolicy::Preferred, QSizePolicy::Preferred);
}

ElCheckbox* ElCheckboxGroup::add(ElCheckbox* checkbox) {
    if (checkbox == nullptr) return nullptr;
    m_items.append(checkbox);
    m_layout->addWidget(checkbox);
    connect(checkbox, &ElCheckbox::toggled, this, [this, checkbox](bool checked) {
        onChildToggled(checkbox, checked);
    });
    updateGeometry();
    return checkbox;
}

QList<ElCheckbox*> ElCheckboxGroup::checkboxes() const {
    QList<ElCheckbox*> result;
    for (const auto& item : m_items) {
        if (!item.isNull()) result.append(item.data());
    }
    return result;
}

QStringList ElCheckboxGroup::value() const {
    QStringList values;
    for (const auto& item : m_items) {
        if (!item.isNull() && item->isChecked()) {
            values.append(item->value());
        }
    }
    return values;
}

void ElCheckboxGroup::setValue(const QStringList& values) {
    for (const auto& item : m_items) {
        if (item.isNull()) continue;
        const QSignalBlocker blocker(item.data());
        item->setChecked(values.contains(item->value()));
    }
    update();
}

void ElCheckboxGroup::setDirection(ElDirection direction) {
    m_direction = direction;
    m_layout->setDirection(direction == ElDirection::Horizontal ? QBoxLayout::LeftToRight
                                                               : QBoxLayout::TopToBottom);
}

QSize ElCheckboxGroup::sizeHint() const {
    const QSize hint = m_layout != nullptr ? m_layout->sizeHint() : QSize();
    return hint.isValid() ? hint : QSize(0, 0);
}

void ElCheckboxGroup::paintContent(QPainter* painter) { Q_UNUSED(painter); }

void ElCheckboxGroup::onChildToggled(ElCheckbox* checkbox, bool checked) {
    Q_UNUSED(checkbox);
    Q_UNUSED(checked);
    emit valueChanged(value());
}

// ═══════════════════════════════════════════════════════════════════════════
// ElRadio
// ═══════════════════════════════════════════════════════════════════════════
ElRadio::ElRadio(const QString& text, bool checked, QWidget* parent)
    : ElWidget(parent), m_text(text), m_value(text), m_checked(checked) {
    setFocusPolicy(Qt::StrongFocus);
    setCursor(Qt::PointingHandCursor);
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Fixed);
}

void ElRadio::setText(const QString& text) { m_text = text; updateGeometry(); update(); }
void ElRadio::setChecked(bool checked) {
    if (m_checked == checked) return;
    m_checked = checked;
    emit toggled(m_checked);
    update();
}

QSize ElRadio::sizeHint() const {
    const QString suffix = sizeVariant();
    const QFont font = makeFont(QStringLiteral("ElRadioFontSize%1").arg(suffix));
    const double box = tokenNumber(QStringLiteral("ElRadioSize%1").arg(suffix));
    const double gap = m_text.isEmpty() ? 0.0 : tokenThickness(QStringLiteral("ElRadioGap")).left;
    return QSize(qRound(box + gap + textWidth(m_text, font)),
                 qRound(qMax(tokenNumber(QStringLiteral("ElRadioHeight%1").arg(suffix)), box)));
}

void ElRadio::toggle() {
    if (!isEnabled()) return;
    setChecked(true);
}

void ElRadio::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const QString suffix = sizeVariant();
    const double box = tokenNumber(QStringLiteral("ElRadioSize%1").arg(suffix));
    const double borderWidth = tokenThickness(QStringLiteral("ElRadioBorderWidth")).left;
    const bool disabled = !isEnabled();
    ElColor bg = color(QStringLiteral("BgBase"));
    ElColor border = color(QStringLiteral("Border"));
    ElColor fg = color(QStringLiteral("TextRegular"));
    if (disabled) {
        fg = color(QStringLiteral("TextDisabled"));
        bg = m_checked ? color(QStringLiteral("PrimaryLight5")) : color(QStringLiteral("FillLight"));
        border = m_checked ? color(QStringLiteral("PrimaryLight5")) : color(QStringLiteral("BorderLight"));
    } else if (m_checked) {
        bg = color(QStringLiteral("Primary"));
        border = color(QStringLiteral("Primary"));
    } else if (m_hovered) {
        border = color(QStringLiteral("Primary"));
    }
    const QRectF circle(rect.left(), rect.center().y() - box / 2.0, box, box);
    paintBox(painter, circle, bg, border, borderWidth, box / 2.0);
    if (m_checked) {
        const double inner = scalar(this, QStringLiteral("ElRadioInnerSize"));
        const double diameter = inner > 0 ? inner : box * 0.4;
        QRectF dot(0, 0, diameter, diameter);
        dot.moveCenter(circle.center());
        painter->setPen(Qt::NoPen);
        painter->setBrush(color(QStringLiteral("White")).toQColor());
        painter->drawEllipse(dot);
    }
    if (!m_text.isEmpty()) {
        const QFont font = makeFont(QStringLiteral("ElRadioFontSize%1").arg(suffix));
        const double gap = tokenThickness(QStringLiteral("ElRadioGap")).left;
        drawText(painter, QRectF(circle.right() + gap, rect.top(),
                                 rect.right() - circle.right() - gap, rect.height()),
                 m_text, font, fg, int(Qt::AlignLeft | Qt::AlignVCenter), true);
    }
    paintFocusRing(painter, circle, box / 2.0);
}

void ElRadio::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && isEnabled()
        && rect().contains(event->position().toPoint())) {
        toggle();
        event->accept();
        return;
    }
    ElWidget::mouseReleaseEvent(event);
}

void ElRadio::keyPressEvent(QKeyEvent* event) {
    if (event->key() == Qt::Key_Space) {
        toggle();
        event->accept();
        return;
    }
    ElWidget::keyPressEvent(event);
}

// ── ElRadioButton ──────────────────────────────────────────────────────────
ElRadioButton::ElRadioButton(const QString& text, bool checked, QWidget* parent)
    : ElRadio(text, checked, parent) {}

QSize ElRadioButton::sizeHint() const {
    const QString suffix = sizeVariant();
    const double height = tokenNumber(QStringLiteral("ElRadioHeight%1").arg(suffix));
    const ElThickness padding = tokenThickness(QStringLiteral("ElRadioButtonPadding%1").arg(suffix));
    const QFont font = makeFont(QStringLiteral("ElRadioFontSize%1").arg(suffix));
    return QSize(qRound(padding.left + padding.right + textWidth(m_text, font)), qRound(height));
}

void ElRadioButton::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const QString suffix = sizeVariant();
    const double radius = tokenNumber(QStringLiteral("ElRadioButtonRadius"));
    const double borderWidth = tokenThickness(QStringLiteral("ElRadioBorderWidth")).left;
    const bool disabled = !isEnabled();
    ElColor bg = color(QStringLiteral("BgBase"));
    ElColor border = color(QStringLiteral("Border"));
    ElColor fg = color(QStringLiteral("TextRegular"));
    if (m_checked) {
        bg = disabled ? color(QStringLiteral("PrimaryLight5")) : color(QStringLiteral("Primary"));
        border = bg;
        fg = color(QStringLiteral("White"));
    } else if (disabled) {
        bg = color(QStringLiteral("FillLight"));
        border = color(QStringLiteral("BorderLight"));
        fg = color(QStringLiteral("TextDisabled"));
    } else if (m_hovered) {
        border = color(QStringLiteral("Primary"));
        fg = color(QStringLiteral("Primary"));
    }
    paintBox(painter, rect, bg, border, borderWidth, radius);
    const QFont font = makeFont(QStringLiteral("ElRadioFontSize%1").arg(suffix));
    drawText(painter, rect, m_text, font, fg, int(Qt::AlignCenter), true);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElRadioGroup
// ═══════════════════════════════════════════════════════════════════════════
ElRadioGroup::ElRadioGroup(ElDirection direction, QWidget* parent)
    : ElWidget(parent), m_direction(direction) {
    auto* layout = new QBoxLayout(direction == ElDirection::Horizontal ? QBoxLayout::LeftToRight
                                                                       : QBoxLayout::TopToBottom, this);
    layout->setContentsMargins(0, 0, 0, 0);
    layout->setSpacing(qRound(scalar(this, QStringLiteral("ElRadioGroupGap"))));
    m_layout = layout;
    setSizePolicy(QSizePolicy::Preferred, QSizePolicy::Preferred);
}

ElRadio* ElRadioGroup::add(ElRadio* radio) {
    if (radio == nullptr) return nullptr;
    m_items.append(radio);
    m_layout->addWidget(radio);
    connect(radio, &ElRadio::toggled, this, [this, radio](bool checked) {
        onChildToggled(radio, checked);
    });
    if (radio->isChecked() && m_value.isEmpty()) {
        m_value = radio->value();
    }
    updateGeometry();
    return radio;
}

QList<ElRadio*> ElRadioGroup::radios() const {
    QList<ElRadio*> result;
    for (const auto& item : m_items) {
        if (!item.isNull()) result.append(item.data());
    }
    return result;
}

void ElRadioGroup::setValue(const QString& value) {
    m_value = value;
    for (const auto& item : m_items) {
        if (item.isNull()) continue;
        const QSignalBlocker blocker(item.data());
        item->setChecked(item->value() == value);
    }
    update();
}

void ElRadioGroup::setDirection(ElDirection direction) {
    m_direction = direction;
    m_layout->setDirection(direction == ElDirection::Horizontal ? QBoxLayout::LeftToRight
                                                               : QBoxLayout::TopToBottom);
}

QSize ElRadioGroup::sizeHint() const {
    const QSize hint = m_layout != nullptr ? m_layout->sizeHint() : QSize();
    return hint.isValid() ? hint : QSize(0, 0);
}

void ElRadioGroup::paintContent(QPainter* painter) { Q_UNUSED(painter); }

void ElRadioGroup::onChildToggled(ElRadio* radio, bool checked) {
    if (!checked) {
        return;
    }
    m_value = radio->value();
    for (const auto& item : m_items) {
        if (item.isNull() || item.data() == radio) continue;
        const QSignalBlocker blocker(item.data());
        item->setChecked(false);
    }
    emit valueChanged(m_value);
    update();
}

// ═══════════════════════════════════════════════════════════════════════════
// ElSwitch
// ═══════════════════════════════════════════════════════════════════════════
ElSwitch::ElSwitch(bool checked, QWidget* parent) : ElWidget(parent), m_checked(checked) {
    setFocusPolicy(Qt::StrongFocus);
    setCursor(Qt::PointingHandCursor);
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Fixed);
}

void ElSwitch::setChecked(bool checked) {
    if (m_checked == checked) return;
    m_checked = checked;
    emit toggled(m_checked);
    update();
}

void ElSwitch::setActiveText(const QString& text) { m_activeText = text; updateGeometry(); update(); }
void ElSwitch::setInactiveText(const QString& text) { m_inactiveText = text; updateGeometry(); update(); }

QSize ElSwitch::sizeHint() const {
    const QString suffix = sizeVariant();
    const double width = tokenNumber(QStringLiteral("ElSwitchWidth%1").arg(suffix));
    const double height = tokenNumber(QStringLiteral("ElSwitchHeight%1").arg(suffix));
    double extra = 0;
    const QFont font = makeFont(QStringLiteral("ElSwitchFontSize%1").arg(suffix));
    const double gap = scalar(this, QStringLiteral("ElSwitchTextGap"));
    if (!m_activeText.isEmpty()) extra = qMax(extra, textWidth(m_activeText, font) + gap);
    if (!m_inactiveText.isEmpty()) extra = qMax(extra, textWidth(m_inactiveText, font) + gap);
    return QSize(qRound(width + extra), qRound(height));
}

void ElSwitch::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const QString suffix = sizeVariant();
    const double width = tokenNumber(QStringLiteral("ElSwitchWidth%1").arg(suffix));
    const double height = tokenNumber(QStringLiteral("ElSwitchHeight%1").arg(suffix));
    const double thumb = tokenNumber(QStringLiteral("ElSwitchThumbSize%1").arg(suffix));
    const double margin = scalar(this, QStringLiteral("ElSwitchThumbMargin"));
    const double radius = tokenNumber(QStringLiteral("ElSwitchRadius"));
    const bool disabled = !isEnabled();
    const QFont font = makeFont(QStringLiteral("ElSwitchFontSize%1").arg(suffix));
    const double gap = scalar(this, QStringLiteral("ElSwitchTextGap"));

    const double trackHeight = qMin(height, tokenNumber(QStringLiteral("ElSwitchHeight%1").arg(suffix)));
    const QRectF track(0, (height - trackHeight) / 2.0, width, trackHeight);
    ElColor trackColor = m_checked ? color(QStringLiteral("Primary")) : color(QStringLiteral("Border"));
    if (disabled) {
        trackColor = m_checked ? color(QStringLiteral("PrimaryLight5")) : color(QStringLiteral("Fill"));
    } else if (m_hovered) {
        trackColor = m_checked ? color(QStringLiteral("PrimaryLight3"))
                               : color(QStringLiteral("TextPlaceholder"));
    }
    paintBox(painter, track, trackColor, kTransparent, 0, radius);
    const double thumbX = m_checked ? track.right() - thumb - margin : track.left() + margin;
    const double thumbY = track.center().y() - thumb / 2.0;
    const QRectF thumbRect(thumbX, thumbY, thumb, thumb);
    paintSurface(painter, thumbRect, color(QStringLiteral("White")), kTransparent, 0, thumb / 2.0,
                 ElShadow{}, 0.0);
    const QString& text = m_checked ? m_activeText : m_inactiveText;
    if (!text.isEmpty()) {
        const double textX = track.right() + gap;
        const QRectF textRect(textX, 0, qMax(0.0, rect.right() - textX), height);
        drawText(painter, textRect, text, font,
                 disabled ? color(QStringLiteral("TextDisabled")) : color(QStringLiteral("TextRegular")),
                 int(Qt::AlignLeft | Qt::AlignVCenter), true);
    }
    paintFocusRing(painter, track, radius);
}

void ElSwitch::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && isEnabled()
        && rect().contains(event->position().toPoint())) {
        setChecked(!m_checked);
        event->accept();
        return;
    }
    ElWidget::mouseReleaseEvent(event);
}

void ElSwitch::keyPressEvent(QKeyEvent* event) {
    if (event->key() == Qt::Key_Space) {
        setChecked(!m_checked);
        event->accept();
        return;
    }
    ElWidget::keyPressEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElSlider
// ═══════════════════════════════════════════════════════════════════════════
ElSlider::ElSlider(int value, int minimum, int maximum, QWidget* parent)
    : ElWidget(parent), m_minimum(minimum), m_maximum(qMax(minimum, maximum)) {
    m_value = qBound(m_minimum, value, m_maximum);
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Fixed);
    setCursor(Qt::PointingHandCursor);
    setFocusPolicy(Qt::TabFocus);
}

void ElSlider::setValue(int value) {
    const int clamped = qBound(m_minimum, value, m_maximum);
    if (clamped == m_value) return;
    m_value = clamped;
    syncInput();
    emit valueChanged(m_value);
    update();
}

void ElSlider::setMinimum(int minimum) {
    m_minimum = minimum;
    if (m_maximum < m_minimum) m_maximum = m_minimum;
    setValue(qMax(m_value, m_minimum));
    updateGeometry();
    update();
}

void ElSlider::setMaximum(int maximum) {
    m_maximum = qMax(m_minimum, maximum);
    setValue(qMin(m_value, m_maximum));
    updateGeometry();
    update();
}

void ElSlider::setStep(int step) { m_step = qMax(1, step); }

void ElSlider::setShowInput(bool show) {
    if (m_showInput == show) return;
    m_showInput = show;
    if (m_showInput && m_input == nullptr) {
        m_input = new QLineEdit(this);
        m_input->setAlignment(Qt::AlignCenter);
        m_input->setFrame(false);
        m_input->setObjectName(QStringLiteral("ElSliderInput"));
        connect(m_input, &QLineEdit::editingFinished, this, [this]() { commitInput(); });
        connect(m_input, &QLineEdit::returnPressed, this, [this]() { commitInput(); });
    }
    if (m_input != nullptr) {
        if (m_showInput) {
            m_input->show();
            syncInput();
            layoutInput();
        } else {
            m_input->hide();
        }
    }
    updateGeometry();
    update();
}

void ElSlider::syncInput() {
    if (m_input == nullptr) return;
    const QSignalBlocker blocker(m_input);
    m_input->setText(QString::number(m_value));
    m_input->setFont(makeFont(QStringLiteral("ElFontSizeSmall")));
    QPalette pal = m_input->palette();
    pal.setColor(QPalette::Base, color(QStringLiteral("BgBase")).toQColor());
    pal.setColor(QPalette::Text, color(isEnabled() ? QStringLiteral("TextRegular")
                                                   : QStringLiteral("TextDisabled")).toQColor());
    pal.setColor(QPalette::Highlight, color(QStringLiteral("Primary")).toQColor());
    pal.setColor(QPalette::HighlightedText, color(QStringLiteral("White")).toQColor());
    m_input->setPalette(pal);
}

void ElSlider::layoutInput() {
    if (m_input == nullptr || !m_showInput) return;
    const double inputW = tokenNumber(QStringLiteral("ElSliderInputWidth"));
    const double inputH = qMin(double(height()), tokenNumber(QStringLiteral("ElControlHeightSmall")));
    m_input->setGeometry(qRound(width() - inputW), qRound((height() - inputH) / 2.0),
                         qRound(inputW), qRound(inputH));
}

void ElSlider::commitInput() {
    if (m_input == nullptr) return;
    bool ok = false;
    const int parsed = m_input->text().trimmed().toInt(&ok);
    if (ok) {
        setValue(parsed);
    }
    syncInput();
}

QSize ElSlider::sizeHint() const {
    const double height = scalar(this, QStringLiteral("ElSliderHeight%1").arg(sizeVariant()));
    const double extra = m_showInput
        ? tokenNumber(QStringLiteral("ElSliderInputWidth"))
          + tokenThickness(QStringLiteral("ElSliderInputGap")).left
        : 0.0;
    return QSize(qRound(240.0 + extra), qRound(height));
}

double ElSlider::ratio() const {
    return m_maximum <= m_minimum ? 0.0 : double(m_value - m_minimum) / (m_maximum - m_minimum);
}

QRectF ElSlider::trackRect() const {
    const QRectF rect = QRectF(this->rect());
    const double trackH = scalar(this, QStringLiteral("ElSliderTrackHeight%1").arg(sizeVariant()));
    const double thumb = scalar(this, QStringLiteral("ElSliderThumbSize%1").arg(sizeVariant()));
    const double inputExtra = m_showInput
        ? tokenNumber(QStringLiteral("ElSliderInputWidth"))
          + tokenThickness(QStringLiteral("ElSliderInputGap")).left
        : 0.0;
    return QRectF(rect.left() + thumb / 2.0, rect.center().y() - trackH / 2.0,
                  qMax(0.0, rect.width() - thumb - inputExtra), trackH);
}

void ElSlider::setValueFromPosition(double x) {
    const QRectF track = trackRect();
    const double r = qBound(0.0, (x - track.left()) / qMax(1.0, track.width()), 1.0);
    const int raw = m_minimum + qRound(r * (m_maximum - m_minimum));
    const int snapped = m_minimum + qRound(double(raw - m_minimum) / m_step) * m_step;
    setValue(qBound(m_minimum, snapped, m_maximum));
}

void ElSlider::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const QString suffix = sizeVariant();
    const double trackH = scalar(this, QStringLiteral("ElSliderTrackHeight%1").arg(suffix));
    const double thumb = scalar(this, QStringLiteral("ElSliderThumbSize%1").arg(suffix));
    const double radius = tokenNumber(QStringLiteral("ElSliderRadius"));
    const double thumbRadius = tokenNumber(QStringLiteral("ElSliderThumbRadius"));
    const double borderWidth = tokenThickness(QStringLiteral("ElSliderThumbBorderWidth")).left;
    const QRectF track = trackRect();
    paintBox(painter, track, color(QStringLiteral("Fill")), kTransparent, 0, radius);
    const double fillW = track.width() * ratio();
    if (fillW > 0) {
        paintBox(painter, QRectF(track.left(), track.top(), fillW, trackH),
                 color(QStringLiteral("Primary")), kTransparent, 0, radius);
    }
    const QRectF thumbRect(track.left() + fillW - thumb / 2.0,
                           rect.center().y() - thumb / 2.0, thumb, thumb);
    paintSurface(painter, thumbRect, color(QStringLiteral("BgBase")),
                 color(QStringLiteral("Primary")), borderWidth, thumbRadius,
                 ElShadow{}, 0.0);
    paintFocusRing(painter, thumbRect, thumbRadius);
    painter->setPen(Qt::NoPen);
    painter->setBrush(color(QStringLiteral("BgBase")).toQColor());
    Q_UNUSED(borderWidth);
}

void ElSlider::mousePressEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && isEnabled()) {
        m_dragging = true;
        setValueFromPosition(event->position().x());
        event->accept();
        return;
    }
    ElWidget::mousePressEvent(event);
}

void ElSlider::mouseMoveEvent(QMouseEvent* event) {
    if (m_dragging) {
        setValueFromPosition(event->position().x());
        event->accept();
        return;
    }
    ElWidget::mouseMoveEvent(event);
}

void ElSlider::mouseReleaseEvent(QMouseEvent* event) {
    m_dragging = false;
    ElWidget::mouseReleaseEvent(event);
}

void ElSlider::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    layoutInput();
}

void ElSlider::onThemeChanged() {
    if (m_input != nullptr) {
        syncInput();
    }
    layoutInput();
}

// ═══════════════════════════════════════════════════════════════════════════
// ElRate
// ═══════════════════════════════════════════════════════════════════════════
ElRate::ElRate(int max, QWidget* parent) : ElWidget(parent), m_max(qMax(1, max)) {
    setMouseTracking(true);
    setCursor(Qt::PointingHandCursor);
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Fixed);
}

void ElRate::setValue(double value) {
    const double clamped = qBound(0.0, value, double(m_max));
    if (qFuzzyCompare(clamped, m_value)) return;
    m_value = clamped;
    emit valueChanged(m_value);
    update();
}

void ElRate::setMax(int max) { m_max = qMax(1, max); setValue(qMin(m_value, double(m_max))); updateGeometry(); }
void ElRate::setAllowHalf(bool allow) { m_allowHalf = allow; update(); }
void ElRate::setShowText(bool show) { m_showText = show; updateGeometry(); update(); }
void ElRate::setTexts(const QStringList& texts) { m_texts = texts; updateGeometry(); update(); }

double ElRate::starSize() const {
    return scalar(this, QStringLiteral("ElRateStarSize%1").arg(sizeVariant()));
}

QSize ElRate::sizeHint() const {
    const double star = starSize();
    const double gap = scalar(this, QStringLiteral("ElRateGap"));
    const double scoreGap = scalar(this, QStringLiteral("ElRateScoreGap"));
    double width = m_max * star + (m_max - 1) * gap;
    if (m_showText) {
        const QFont font = makeFont(QStringLiteral("ElRateFontSize%1").arg(sizeVariant()));
        width += scoreGap + textWidth(QString::number(m_value, 'g', 2), font);
    }
    return QSize(qRound(width), qRound(star));
}

double ElRate::hitValue(const QPointF& pos) const {
    const double star = starSize();
    const double gap = scalar(this, QStringLiteral("ElRateGap"));
    if (pos.x() < 0) return 0;
    const double stride = star + gap;
    const int index = qBound(0, int(pos.x() / qMax(1.0, stride)), m_max - 1);
    const double within = pos.x() - index * stride;
    if (within > star) {
        return double(index);
    }
    double value = index + 1;
    if (m_allowHalf && within < star / 2.0) {
        value = index + 0.5;
    }
    return qBound(0.0, value, double(m_max));
}

void ElRate::paintContent(QPainter* painter) {
    const double star = starSize();
    const double gap = scalar(this, QStringLiteral("ElRateGap"));
    const double scoreGap = scalar(this, QStringLiteral("ElRateScoreGap"));
    const double displayValue = m_hoverValue >= 0 ? m_hoverValue : m_value;
    const ElColor active = color(QStringLiteral("Warning"));
    const ElColor inactive = color(QStringLiteral("BorderLight"));
    const int fullStars = int(std::floor(displayValue + 1e-6));
    const bool half = m_allowHalf && (displayValue - fullStars) >= 0.5;
    for (int i = 0; i < m_max; ++i) {
        const QRectF starRect(i * (star + gap), (height() - star) / 2.0, star, star);
        ElIcons::paint(painter, starRect, QStringLiteral("star-filled"), inactive);
        if (i < fullStars) {
            ElIcons::paint(painter, starRect, QStringLiteral("star-filled"), active);
        } else if (i == fullStars && half) {
            painter->save();
            painter->setClipRect(QRectF(starRect.left(), starRect.top(), starRect.width() / 2.0, starRect.height()));
            ElIcons::paint(painter, starRect, QStringLiteral("star-filled"), active);
            painter->restore();
        }
    }
    if (m_showText) {
        const QFont font = makeFont(QStringLiteral("ElRateFontSize%1").arg(sizeVariant()));
        const double x = m_max * star + (m_max - 1) * gap + scoreGap;
        QString text = QString::number(displayValue, 'g', 2);
        const int textIndex = qRound(displayValue) - 1;
        if (displayValue > 0 && textIndex >= 0 && textIndex < m_texts.size()) {
            text = m_texts.at(textIndex);
        }
        drawText(painter, QRectF(x, 0, width() - x, height()), text, font,
                 color(QStringLiteral("TextSecondary")), int(Qt::AlignLeft | Qt::AlignVCenter));
    }
}

void ElRate::mouseMoveEvent(QMouseEvent* event) {
    if (isEnabled()) {
        m_hoverValue = hitValue(event->position());
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void ElRate::leaveEvent(QEvent* event) {
    m_hoverValue = -1;
    ElWidget::leaveEvent(event);
    update();
}

void ElRate::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && isEnabled()) {
        setValue(hitValue(event->position()));
        event->accept();
        return;
    }
    ElWidget::mouseReleaseEvent(event);
}

} // namespace ElPlus
