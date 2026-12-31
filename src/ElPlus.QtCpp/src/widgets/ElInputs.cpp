#include "ElPlus/ElInputs.h"
#include "ElPlus/ElIcons.h"
#include "ElPlus/ElOverlay.h"
#include "ElPlus/ElPainting.h"

#include <QClipboard>
#include <QCursor>
#include <QDragEnterEvent>
#include <QGuiApplication>
#include <QDropEvent>
#include <QEvent>
#include <QFileInfo>
#include <QFocusEvent>
#include <QFontMetricsF>
#include <QMimeData>
#include <QUrl>
#include <QFrame>
#include <QKeyEvent>
#include <QLineEdit>
#include <QMouseEvent>
#include <QPainter>
#include <QPlainTextEdit>
#include <QSignalBlocker>
#include <functional>

namespace ElPlus {

namespace {

const ElColor kTransparent(0, 0, 0, 0);

double scalar(const ElWidget* w, const QString& key) {
    const ElTokenValue value = w->token(key);
    return value.kind == ElTokenKind::Number ? value.number
         : value.kind == ElTokenKind::Thickness ? value.thickness.left : 0.0;
}

void applyEditorPalette(QWidget* editor, const ElWidget* owner, bool disabled) {
    if (editor == nullptr) return;
    QPalette pal = editor->palette();
    pal.setColor(QPalette::Base, QColor(0, 0, 0, 0));
    pal.setColor(QPalette::Window, QColor(0, 0, 0, 0));
    pal.setColor(QPalette::Text, owner->color(disabled ? QStringLiteral("DisabledText")
                                                       : QStringLiteral("TextRegular")).toQColor());
    pal.setColor(QPalette::PlaceholderText, owner->color(QStringLiteral("TextPlaceholder")).toQColor());
    pal.setColor(QPalette::Highlight, owner->color(QStringLiteral("Primary")).toQColor());
    pal.setColor(QPalette::HighlightedText, owner->color(QStringLiteral("White")).toQColor());
    editor->setPalette(pal);
    if (auto* line = qobject_cast<QLineEdit*>(editor)) {
        line->setFrame(false);
        line->setAttribute(Qt::WA_MacShowFocusRect, false);
    } else if (auto* plain = qobject_cast<QPlainTextEdit*>(editor)) {
        plain->setFrameShape(QFrame::NoFrame);
        plain->viewport()->setAutoFillBackground(false);
    }
}

/**
 * 通用列表弹层：Select / AutoComplete / Cascader / TreeSelect / ColorPicker /
 * Mention / ModelPicker 共用，通过令牌名配置外观。
 */
class SimpleListPopup : public ElOverlay {
public:
    struct Entry {
        QString text;
        QString value;
        bool disabled = false;
        bool selected = false;
        bool hasSwatch = false;
        ElColor swatch;
    };

    QList<Entry> entries;
    QString itemHeightToken;
    QString optionPaddingToken;
    QString optionFontToken;
    QString optionRadiusToken;
    QString emptyFontToken;
    QString paddingTokenName = QStringLiteral("ElPopupPadding");
    QString maxHeightToken;
    double widthOverride = 0;
    double scroll = 0;
    std::function<void(const Entry&)> onSelect;
    int hoverIndex = -1;

    explicit SimpleListPopup(QWidget* parent = nullptr) : ElOverlay(parent) {
        setAttribute(Qt::WA_DeleteOnClose, true);
        setShowArrow(false);
        setMouseTracking(true);
    }

    QString paddingToken() const override { return paddingTokenName; }

    QSize bodySizeHint() const override {
        const double itemHeight = scalar(this, itemHeightToken);
        const ElThickness padding = tokenThickness(optionPaddingToken);
        const QFont font = makePixelFont(tokenNumber(optionFontToken));
        const QFontMetricsF metrics(font);
        double height = 0;
        double width = widthOverride;
        if (entries.isEmpty()) {
            const QFont emptyFont = makePixelFont(tokenNumber(emptyFontToken));
            height = QFontMetricsF(emptyFont).height();
            width = qMax(width, 120.0);
        } else {
            height = itemHeight * entries.size();
            for (const Entry& entry : entries) {
                double rowWidth = padding.left + padding.right + metrics.horizontalAdvance(entry.text);
                if (entry.hasSwatch) {
                    rowWidth += scalar(this, QStringLiteral("ElColorPickerSwatchSize")) + 8;
                }
                width = qMax(width, rowWidth);
            }
        }
        if (!maxHeightToken.isEmpty()) {
            const double maxHeight = scalar(this, maxHeightToken);
            if (maxHeight > 0) {
                height = qMin(height, maxHeight);
            }
        }
        return QSize(qRound(width), qRound(height));
    }

    void paintBody(QPainter* painter, const QRectF& content) override {
        if (entries.isEmpty()) {
            const QFont emptyFont = makePixelFont(tokenNumber(emptyFontToken));
            drawText(painter, content, localeText(QStringLiteral("el.common.noData"),
                                                  QStringLiteral("无数据")),
                     emptyFont, color(QStringLiteral("TextPlaceholder")),
                     int(Qt::AlignCenter), true);
            return;
        }
        const double itemHeight = scalar(this, itemHeightToken);
        const ElThickness padding = tokenThickness(optionPaddingToken);
        const QFont font = makePixelFont(tokenNumber(optionFontToken));
        const double radius = scalar(this, optionRadiusToken);
        painter->save();
        painter->setClipRect(content);
        double y = content.top() - scroll;
        for (int i = 0; i < entries.size(); ++i) {
            const Entry& entry = entries.at(i);
            const QRectF row(content.left(), y, content.width(), itemHeight);
            if (row.bottom() < content.top() || row.top() > content.bottom()) {
                y += itemHeight;
                continue;
            }
            if (i == hoverIndex && !entry.disabled) {
                paintBox(painter, row, color(QStringLiteral("FillLight")), kTransparent, 0, radius);
            }
            double textX = row.left() + padding.left;
            if (entry.hasSwatch) {
                const double swatch = scalar(this, QStringLiteral("ElColorPickerSwatchSize"));
                const double swatchRadius = scalar(this, QStringLiteral("ElColorPickerSwatchRadius"));
                const QRectF swatchRect(textX, row.center().y() - swatch / 2.0, swatch, swatch);
                paintBox(painter, swatchRect, entry.swatch, color(QStringLiteral("Border")),
                         tokenThickness(QStringLiteral("ElColorPickerBorderWidth")).left, swatchRadius);
                textX = swatchRect.right() + 8;
            }
            ElColor fg = color(QStringLiteral("TextRegular"));
            if (entry.disabled) fg = color(QStringLiteral("TextDisabled"));
            else if (entry.selected) fg = color(QStringLiteral("Primary"));
            drawText(painter, QRectF(textX, row.top(), row.right() - padding.right - textX, row.height()),
                     entry.text, font, fg, int(Qt::AlignLeft | Qt::AlignVCenter), true);
            y += itemHeight;
        }
        painter->restore();
    }

    void mouseMoveEvent(QMouseEvent* event) override {
        hoverIndex = rowAt(event->position());
        update();
        ElOverlay::mouseMoveEvent(event);
    }

    void wheelEvent(QWheelEvent* event) override {
        const double itemHeight = scalar(this, itemHeightToken);
        if (itemHeight <= 0) {
            ElOverlay::wheelEvent(event);
            return;
        }
        const ElThickness pad = tokenThickness(paddingTokenName);
        const double viewHeight = qMax(0.0, height() - pad.top - pad.bottom);
        const double contentHeight = itemHeight * entries.size();
        const double maxScroll = qMax(0.0, contentHeight - viewHeight);
        const double delta = event->angleDelta().y() / 120.0 * itemHeight * 3.0;
        scroll = qBound(0.0, scroll - delta, maxScroll);
        update();
        event->accept();
    }

    void mouseReleaseEvent(QMouseEvent* event) override {
        if (event->button() == Qt::LeftButton) {
            const int row = rowAt(event->position());
            if (row >= 0 && row < entries.size() && !entries.at(row).disabled) {
                const Entry entry = entries.at(row);
                if (onSelect) {
                    onSelect(entry);
                }
                closeOverlay();
            }
            event->accept();
            return;
        }
        ElOverlay::mouseReleaseEvent(event);
    }

private:
    int rowAt(const QPointF& pos) const {
        const ElThickness pad = tokenThickness(paddingTokenName);
        const QRectF full(rect());
        const QRectF content(full.left() + pad.left, full.top() + pad.top,
                             full.width() - pad.left - pad.right,
                             full.height() - pad.top - pad.bottom);
        if (!content.contains(pos)) return -1;
        const double itemHeight = scalar(this, itemHeightToken);
        if (itemHeight <= 0) return -1;
        return int((pos.y() - content.top() + scroll) / itemHeight);
    }
};

} // namespace

// ═══════════════════════════════════════════════════════════════════════════
// ElInput
// ═══════════════════════════════════════════════════════════════════════════
ElInput::ElInput(const QString& text, QWidget* parent) : ElWidget(parent) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Fixed);
    createEditor(text);
    applyEditorStyle();
}

ElInput::~ElInput() { destroyEditor(); }

void ElInput::createEditor(const QString& initialText) {
    if (m_inputType == ElInputType::TextArea) {
        m_textEditor = new QPlainTextEdit(this);
        m_textEditor->setTabChangesFocus(true);
        m_textEditor->setPlainText(initialText);
        m_textEditor->installEventFilter(this);
        connect(m_textEditor, &QPlainTextEdit::textChanged, this, &ElInput::onEditorTextChanged);
        m_editor = m_textEditor;
    } else {
        m_lineEditor = new QLineEdit(this);
        m_lineEditor->setText(initialText);
        if (m_inputType == ElInputType::Password && !m_passwordVisible) {
            m_lineEditor->setEchoMode(QLineEdit::Password);
        }
        m_lineEditor->installEventFilter(this);
        connect(m_lineEditor, &QLineEdit::textChanged, this, &ElInput::onEditorTextChanged);
        connect(m_lineEditor, &QLineEdit::returnPressed, this, &ElInput::confirmed);
        m_editor = m_lineEditor;
    }
    if (m_lineEditor != nullptr) m_lineEditor->setPlaceholderText(m_placeholder);
    if (m_textEditor != nullptr) m_textEditor->setPlaceholderText(m_placeholder);
    m_editor->setEnabled(true);
    applyEditorStyle();
    layoutEditor();
    update();
}

void ElInput::destroyEditor() {
    if (m_lineEditor != nullptr) {
        m_lineEditor->removeEventFilter(this);
        m_lineEditor->deleteLater();
        m_lineEditor = nullptr;
    }
    if (m_textEditor != nullptr) {
        m_textEditor->removeEventFilter(this);
        m_textEditor->deleteLater();
        m_textEditor = nullptr;
    }
    m_editor = nullptr;
}

void ElInput::applyEditorStyle() {
    if (m_editor == nullptr) return;
    const QString suffix = sizeVariant();
    const QFont font = makeFont(QStringLiteral("ElInputFontSize%1").arg(suffix));
    m_editor->setFont(font);
    applyEditorPalette(m_editor, this, !isEnabled());
    if (m_lineEditor != nullptr) {
        m_lineEditor->setReadOnly(m_readOnly);
        m_lineEditor->setMaxLength(m_maxLength);
        if (m_inputType == ElInputType::Password) {
            m_lineEditor->setEchoMode(m_passwordVisible ? QLineEdit::Normal : QLineEdit::Password);
        }
    }
    if (m_textEditor != nullptr) {
        m_textEditor->setReadOnly(m_readOnly);
    }
}

QString ElInput::text() const {
    if (m_lineEditor != nullptr) return m_lineEditor->text();
    if (m_textEditor != nullptr) return m_textEditor->toPlainText();
    return QString();
}

void ElInput::setText(const QString& textValue) {
    QString value = textValue;
    if (m_maxLength >= 0 && value.size() > m_maxLength) {
        value = value.left(m_maxLength);
    }
    if (value == text()) return;
    m_syncing = true;
    if (m_lineEditor != nullptr) {
        const QSignalBlocker blocker(m_lineEditor);
        m_lineEditor->setText(value);
    } else if (m_textEditor != nullptr) {
        const QSignalBlocker blocker(m_textEditor);
        m_textEditor->setPlainText(value);
    }
    m_syncing = false;
    layoutEditor();
    update();
    emit textChanged(value);
}

void ElInput::setPlaceholder(const QString& placeholder) {
    m_placeholder = placeholder;
    if (m_editor != nullptr) m_editor->setProperty("placeholderText", placeholder);
    if (m_lineEditor != nullptr) m_lineEditor->setPlaceholderText(placeholder);
    if (m_textEditor != nullptr) m_textEditor->setPlaceholderText(placeholder);
    update();
}

void ElInput::setInputType(ElInputType type) {
    if (m_inputType == type) return;
    const QString current = text();
    m_inputType = type;
    destroyEditor();
    createEditor(current);
    updateGeometry();
}

void ElInput::setClearable(bool clearable) { m_clearable = clearable; layoutEditor(); update(); }

void ElInput::setShowPassword(bool show) {
    m_showPassword = show;
    applyEditorStyle();
    layoutEditor();
    update();
}

void ElInput::setMaxLength(int maxLength) {
    m_maxLength = maxLength;
    if (m_lineEditor != nullptr) m_lineEditor->setMaxLength(maxLength);
    if (maxLength >= 0 && text().size() > maxLength) {
        setText(text().left(maxLength));
    }
    layoutEditor();
    update();
}

void ElInput::setShowWordLimit(bool show) { m_showWordLimit = show; layoutEditor(); update(); }

void ElInput::setPrefixIcon(const QString& icon) {
    m_prefixIcon = icon.isEmpty() ? QString() : ElIcons::canonicalName(icon);
    layoutEditor();
    update();
}

void ElInput::setSuffixIcon(const QString& icon) {
    m_suffixIcon = icon.isEmpty() ? QString() : ElIcons::canonicalName(icon);
    layoutEditor();
    update();
}

void ElInput::setReadOnly(bool readOnly) { m_readOnly = readOnly; applyEditorStyle(); update(); }

void ElInput::setRows(int rows) {
    m_rows = qMax(1, rows);
    updateGeometry();
    layoutEditor();
}

QSize ElInput::sizeHint() const {
    const QString suffix = sizeVariant();
    const double height = m_inputType == ElInputType::TextArea
        ? qMax(tokenNumber(QStringLiteral("ElInputTextAreaMinHeight%1").arg(suffix)),
               m_rows * (tokenNumber(QStringLiteral("ElInputFontSize%1").arg(suffix)) * 1.57 + 12))
        : tokenNumber(QStringLiteral("ElInputHeight%1").arg(suffix));
    return QSize(220, qRound(height));
}

QRectF ElInput::prefixRect() const {
    if (m_prefixIcon.isEmpty()) return QRectF();
    const QString suffix = sizeVariant();
    const ElThickness pad = tokenThickness(m_inputType == ElInputType::TextArea
        ? QStringLiteral("ElInputTextAreaPadding") : QStringLiteral("ElInputPadding%1").arg(suffix));
    const double icon = tokenNumber(QStringLiteral("ElInputIconSize"));
    return QRectF(pad.left, pad.top + (tokenNumber(QStringLiteral("ElInputHeight%1").arg(suffix)) - pad.top - pad.bottom - icon) / 2.0, icon, icon);
}

QRectF ElInput::suffixRect() const {
    if (m_suffixIcon.isEmpty()) return QRectF();
    const QString suffix = sizeVariant();
    const ElThickness pad = tokenThickness(QStringLiteral("ElInputPadding%1").arg(suffix));
    const double icon = tokenNumber(QStringLiteral("ElInputIconSize"));
    const double height = tokenNumber(QStringLiteral("ElInputHeight%1").arg(suffix));
    return QRectF(width() - pad.right - icon, pad.top + (height - pad.top - pad.bottom - icon) / 2.0, icon, icon);
}

QRectF ElInput::clearRect() const {
    if (!m_clearable || text().isEmpty() || m_readOnly || !isEnabled()) return QRectF();
    const QString suffix = sizeVariant();
    const ElThickness pad = tokenThickness(QStringLiteral("ElInputPadding%1").arg(suffix));
    const ElThickness gap = tokenThickness(QStringLiteral("ElInputIconGap"));
    const double box = tokenNumber(QStringLiteral("ElInputClearBoxSize"));
    const double height = tokenNumber(QStringLiteral("ElInputHeight%1").arg(suffix));
    double right = width() - pad.right;
    if (!m_suffixIcon.isEmpty()) {
        right -= tokenNumber(QStringLiteral("ElInputIconSize")) + gap.left;
    }
    return QRectF(right - box, pad.top + (height - box) / 2.0, box, box);
}

QRectF ElInput::eyeRect() const {
    if (!m_showPassword || m_inputType != ElInputType::Password || !isEnabled()) return QRectF();
    const QString suffix = sizeVariant();
    const ElThickness pad = tokenThickness(QStringLiteral("ElInputPadding%1").arg(suffix));
    const ElThickness gap = tokenThickness(QStringLiteral("ElInputIconGap"));
    const double icon = tokenNumber(QStringLiteral("ElInputIconSize"));
    const double height = tokenNumber(QStringLiteral("ElInputHeight%1").arg(suffix));
    double right = width() - pad.right;
    if (!m_suffixIcon.isEmpty()) right -= icon + gap.left;
    const QRectF clear = clearRect();
    if (!clear.isNull()) right = clear.left() - gap.left;
    return QRectF(right - icon, pad.top + (height - icon) / 2.0, icon, icon);
}

void ElInput::layoutEditor() {
    if (m_editor == nullptr) return;
    const QString suffix = sizeVariant();
    const bool textArea = m_inputType == ElInputType::TextArea;
    const ElThickness pad = textArea
        ? tokenThickness(QStringLiteral("ElInputTextAreaPadding"))
        : tokenThickness(QStringLiteral("ElInputPadding%1").arg(suffix));
    const double iconGap = tokenThickness(QStringLiteral("ElInputIconGap")).left;
    double left = pad.left;
    double right = width() - pad.right;
    if (!m_prefixIcon.isEmpty()) {
        left += tokenNumber(QStringLiteral("ElInputIconSize")) + iconGap;
    }
    if (!m_suffixIcon.isEmpty()) {
        right -= tokenNumber(QStringLiteral("ElInputIconSize")) + iconGap;
    }
    const QRectF clear = clearRect();
    if (!clear.isNull()) right = qMin(right, clear.left() - iconGap);
    const QRectF eye = eyeRect();
    if (!eye.isNull()) right = qMin(right, eye.left() - iconGap);
    if (m_showWordLimit) {
        const double font = tokenNumber(QStringLiteral("ElInputWordLimitFontSize"));
        const QFontMetricsF metrics(makePixelFont(font));
        right -= metrics.horizontalAdvance(QStringLiteral("0000/0000"))
            + tokenThickness(QStringLiteral("ElInputWordLimitGap")).left;
    }
    const double top = pad.top;
    const double bottom = pad.bottom;
    m_editor->setGeometry(qRound(left), qRound(top),
                          qMax(0, qRound(right - left)),
                          qMax(0, qRound(height() - top - bottom)));
    if (m_lineEditor != nullptr) {
        const double h = tokenNumber(QStringLiteral("ElInputHeight%1").arg(suffix)) - pad.top - pad.bottom;
        m_lineEditor->setFixedHeight(qMax(1, qRound(h)));
        m_lineEditor->move(qRound(left), qRound(pad.top + qMax(0.0, (height() - pad.top - pad.bottom - h) / 2.0)));
    }
}

void ElInput::onEditorTextChanged() {
    if (m_syncing) return;
    layoutEditor();
    update();
    emit textChanged(text());
}

void ElInput::onThemeChanged() {
    applyEditorStyle();
    layoutEditor();
}

void ElInput::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    layoutEditor();
}

void ElInput::changeEvent(QEvent* event) {
    ElWidget::changeEvent(event);
    applyEditorStyle();
}

bool ElInput::eventFilter(QObject* watched, QEvent* event) {
    if (watched == m_editor) {
        if (event->type() == QEvent::FocusIn) {
            m_focused = true;
            emit focusChanged(true);
            update();
        } else if (event->type() == QEvent::FocusOut) {
            m_focused = false;
            emit focusChanged(false);
            update();
        }
    }
    return ElWidget::eventFilter(watched, event);
}

void ElInput::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const QString suffix = sizeVariant();
    const bool textArea = m_inputType == ElInputType::TextArea;
    const double radius = tokenNumber(QStringLiteral("ElInputRadius"));
    const double borderWidth = tokenThickness(QStringLiteral("ElInputBorderWidth")).left;
    const bool disabled = !isEnabled();
    ElColor bg = color(disabled ? QStringLiteral("DisabledBg") : QStringLiteral("BgBase"));
    ElColor border = color(QStringLiteral("Border"));
    if (disabled) border = color(QStringLiteral("DisabledBorder"));
    else if (m_focused) border = color(QStringLiteral("Primary"));
    else if (m_hovered) border = color(QStringLiteral("PrimaryLight5"));
    ElShadow shadow;
    if (!disabled) {
        shadow = tokenShadow(m_focused ? QStringLiteral("ElInputShadowFocus")
                                       : QStringLiteral("ElInputShadow"));
    }
    paintSurface(painter, rect.adjusted(0.5, 0.5, -0.5, -0.5), bg, border, borderWidth, radius,
                 shadow, 0.0);
    if (!disabled) {
        const ElThickness inset = tokenThickness(QStringLiteral("ElInputInsetThickness"));
        if (inset.top > 0) {
            const double opacity = tokenNumber(QStringLiteral("ElInsetShadowOpacity"));
            painter->fillRect(QRectF(radius, 0.5, qMax(0.0, rect.width() - radius * 2), inset.top),
                              color(QStringLiteral("Black")).withAlpha(qRound(255 * opacity)).toQColor());
        }
    }
    painter->fillRect(rect, Qt::NoBrush);
    if (!m_prefixIcon.isEmpty()) {
        ElIcons::paint(painter, prefixRect(), m_prefixIcon, color(QStringLiteral("TextPlaceholder")));
    }
    if (!m_suffixIcon.isEmpty()) {
        ElIcons::paint(painter, suffixRect(), m_suffixIcon, color(QStringLiteral("TextPlaceholder")));
    }
    const QRectF clear = clearRect();
    if (!clear.isNull()) {
        ElIcons::paint(painter, clear, QStringLiteral("circle-close"),
                       m_hovered ? color(QStringLiteral("TextSecondary"))
                                 : color(QStringLiteral("TextPlaceholder")));
    }
    const QRectF eye = eyeRect();
    if (!eye.isNull()) {
        QString iconName = m_passwordVisible ? QStringLiteral("hide") : QStringLiteral("view");
        if (!ElIcons::has(iconName)) iconName = QStringLiteral("view");
        ElIcons::paint(painter, eye, iconName, color(QStringLiteral("TextPlaceholder")));
    }
    if (m_showWordLimit) {
        const QString countText = m_maxLength >= 0
            ? QStringLiteral("%1/%2").arg(text().size()).arg(m_maxLength)
            : QString::number(text().size());
        const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElInputWordLimitFontSize")));
        const ElThickness pad = textArea ? tokenThickness(QStringLiteral("ElInputTextAreaPadding"))
                                         : tokenThickness(QStringLiteral("ElInputPadding%1").arg(suffix));
        const QFontMetricsF metrics(font);
        drawText(painter, QRectF(width() - pad.right - metrics.horizontalAdvance(countText) - 4,
                                 height() - pad.bottom - metrics.height(),
                                 metrics.horizontalAdvance(countText) + 4, metrics.height()),
                 countText, font, color(QStringLiteral("TextPlaceholder")),
                 int(Qt::AlignRight | Qt::AlignVCenter));
    }
    if (!textArea) {
        paintFocusRing(painter, rect, radius);
    }
}

void ElInput::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && isEnabled()) {
        if (clearRect().contains(event->position())) {
            setText(QString());
            emit cleared();
            event->accept();
            return;
        }
        if (eyeRect().contains(event->position())) {
            m_passwordVisible = !m_passwordVisible;
            applyEditorStyle();
            update();
            event->accept();
            return;
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElInputNumber
// ═══════════════════════════════════════════════════════════════════════════
ElInputNumber::ElInputNumber(double value, QWidget* parent) : ElWidget(parent) {
    m_editor = new QLineEdit(this);
    m_editor->installEventFilter(this);
    connect(m_editor, &QLineEdit::editingFinished, this, &ElInputNumber::commitEditor);
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Fixed);
    setValue(value);
    applyEditorStyle();
}

ElInputNumber::~ElInputNumber() { }

QString ElInputNumber::valueText() const {
    if (m_precision >= 0) {
        return QString::number(m_value, 'f', m_precision);
    }
    return QString::number(m_value, 'g', 15);
}

void ElInputNumber::setValueText(const QString& text) {
    bool ok = false;
    const double parsed = text.trimmed().toDouble(&ok);
    if (ok) setValue(parsed);
    else syncEditor();
}

void ElInputNumber::setValue(double value) {
    const double clamped = qBound(m_minimum, value, m_maximum);
    if (qFuzzyCompare(clamped + 1.0, m_value + 1.0)) {
        syncEditor();
        return;
    }
    m_value = clamped;
    syncEditor();
    update();
    emit valueChanged(m_value);
}

void ElInputNumber::setMinimum(double minimum) {
    m_minimum = minimum;
    if (m_maximum < m_minimum) m_maximum = m_minimum;
    setValue(qMax(m_value, m_minimum));
}

void ElInputNumber::setMaximum(double maximum) {
    m_maximum = qMax(m_minimum, maximum);
    setValue(qMin(m_value, m_maximum));
}

void ElInputNumber::setStep(double step) { m_step = step > 0 ? step : 1; }

void ElInputNumber::setPrecision(int precision) {
    m_precision = precision;
    syncEditor();
    updateGeometry();
    update();
}

void ElInputNumber::increment() { setValue(m_value + m_step); }
void ElInputNumber::decrement() { setValue(m_value - m_step); }

QSize ElInputNumber::sizeHint() const {
    const double height = scalar(this, QStringLiteral("ElInputNumberHeight%1").arg(sizeVariant()));
    return QSize(160, qRound(height));
}

void ElInputNumber::syncEditor() {
    if (m_editor == nullptr) return;
    const QSignalBlocker blocker(m_editor);
    m_editor->setText(valueText());
}

void ElInputNumber::commitEditor() {
    bool ok = false;
    const double parsed = m_editor->text().trimmed().toDouble(&ok);
    if (!ok) {
        syncEditor();
        return;
    }
    setValue(parsed);
}

void ElInputNumber::applyEditorStyle() {
    if (m_editor == nullptr) return;
    m_editor->setFont(makeFont(QStringLiteral("ElInputNumberFontSize%1").arg(sizeVariant())));
    applyEditorPalette(m_editor, this, !isEnabled());
    m_editor->setAlignment(Qt::AlignCenter);
}

QRectF ElInputNumber::decreaseRect() const {
    const double width = tokenNumber(QStringLiteral("ElInputNumberButtonWidth"));
    return QRectF(1, 1, width, height() - 2);
}

QRectF ElInputNumber::increaseRect() const {
    const double width = tokenNumber(QStringLiteral("ElInputNumberButtonWidth"));
    return QRectF(this->width() - width - 1, 1, width, height() - 2);
}

void ElInputNumber::onThemeChanged() {
    applyEditorStyle();
}

void ElInputNumber::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    if (m_editor != nullptr) {
        const double button = tokenNumber(QStringLiteral("ElInputNumberButtonWidth"));
        m_editor->setGeometry(qRound(button + 2), 2, qMax(0, width() - qRound(button * 2) - 4),
                              qMax(0, height() - 4));
    }
}

bool ElInputNumber::eventFilter(QObject* watched, QEvent* event) {
    if (watched == m_editor) {
        if (event->type() == QEvent::FocusIn) {
            m_focused = true;
            update();
        } else if (event->type() == QEvent::FocusOut) {
            m_focused = false;
            update();
        } else if (event->type() == QEvent::KeyPress) {
            auto* keyEvent = static_cast<QKeyEvent*>(event);
            if (keyEvent->key() == Qt::Key_Up) {
                increment();
                return true;
            }
            if (keyEvent->key() == Qt::Key_Down) {
                decrement();
                return true;
            }
        }
    }
    return ElWidget::eventFilter(watched, event);
}

void ElInputNumber::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const QString suffix = sizeVariant();
    const double radius = tokenNumber(QStringLiteral("ElInputNumberRadius"));
    const double borderWidth = tokenThickness(QStringLiteral("ElInputNumberBorderWidth")).left;
    const bool disabled = !isEnabled();
    ElColor bg = color(disabled ? QStringLiteral("DisabledBg") : QStringLiteral("BgBase"));
    ElColor border = disabled ? color(QStringLiteral("DisabledBorder"))
                              : (m_focused ? color(QStringLiteral("Primary"))
                                           : (m_hovered ? color(QStringLiteral("PrimaryLight5"))
                                                        : color(QStringLiteral("Border"))));
    ElShadow shadow = disabled ? ElShadow{}
        : tokenShadow(m_focused ? QStringLiteral("ElInputShadowFocus") : QStringLiteral("ElInputShadow"));
    paintSurface(painter, rect.adjusted(0.5, 0.5, -0.5, -0.5), bg, border, borderWidth, radius,
                 shadow, 0.0);
    const double icon = tokenNumber(QStringLiteral("ElInputNumberButtonFontSize"));
    const ElColor iconColor = disabled ? color(QStringLiteral("DisabledText"))
                                       : color(QStringLiteral("TextPlaceholder"));
    auto drawSide = [&](const QRectF& area, const QString& iconName) {
        if (area.contains(mapFromGlobal(QCursor::pos())) && !disabled) {
            paintBox(painter, area.adjusted(2, 2, -2, -2), color(QStringLiteral("FillLight")),
                     kTransparent, 0, radius - 2);
        }
        const double size = qMin(icon, qMin(area.width(), area.height()) - 6);
        QRectF iconRect(0, 0, size, size);
        iconRect.moveCenter(area.center());
        ElIcons::paint(painter, iconRect, iconName, iconColor);
    };
    drawSide(decreaseRect(), QStringLiteral("minus"));
    drawSide(increaseRect(), QStringLiteral("plus"));
    paintFocusRing(painter, rect, radius);
    Q_UNUSED(suffix);
}

void ElInputNumber::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && isEnabled()) {
        if (decreaseRect().contains(event->position())) {
            decrement();
            event->accept();
            return;
        }
        if (increaseRect().contains(event->position())) {
            increment();
            event->accept();
            return;
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElSelect
// ═══════════════════════════════════════════════════════════════════════════
ElSelect::ElSelect(QWidget* parent) : ElWidget(parent) {
    setCursor(Qt::PointingHandCursor);
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Fixed);
    setFocusPolicy(Qt::TabFocus);
}

void ElSelect::setOptions(const QList<ElSelectOption>& options) {
    m_options = options;
    if (!m_value.isEmpty()) {
        bool found = false;
        for (const ElSelectOption& option : m_options) {
            if (option.value == m_value) { found = true; break; }
        }
        if (!found) m_value.clear();
    }
    if (m_popup != nullptr) closePopup();
    update();
}

void ElSelect::setOptions(const QStringList& labels) {
    QList<ElSelectOption> options;
    for (const QString& label : labels) options.append(ElSelectOption(label));
    setOptions(options);
}

void ElSelect::setValue(const QString& value) {
    if (m_value == value) return;
    m_value = value;
    update();
    emit valueChanged(value);
}

void ElSelect::setPlaceholder(const QString& placeholder) { m_placeholder = placeholder; update(); }
void ElSelect::setClearable(bool clearable) { m_clearable = clearable; update(); }

bool ElSelect::isPopupOpen() const { return m_popup != nullptr && !m_popup.isNull() && m_popup->isVisible(); }

QString ElSelect::selectedLabel() const {
    for (const ElSelectOption& option : m_options) {
        if (option.value == m_value || option.label == m_value) return option.label;
    }
    return m_value;
}

QSize ElSelect::sizeHint() const {
    return QSize(220, qRound(scalar(this, heightToken() + sizeVariant())));
}

void ElSelect::openPopup() {
    if (isPopupOpen()) return;
    if (!m_popup.isNull()) {
        if (auto* old = qobject_cast<ElOverlay*>(m_popup.data())) old->closeOverlay();
        m_popup = nullptr;
    }
    auto* popup = new SimpleListPopup(this);
    popup->maxHeightToken = dropdownMaxHeightToken();
    popup->itemHeightToken = optionHeightToken();
    popup->optionPaddingToken = optionPaddingToken();
    popup->optionFontToken = optionFontToken();
    popup->optionRadiusToken = optionRadiusToken();
    popup->emptyFontToken = emptyFontToken();
    popup->paddingTokenName = dropdownPaddingToken();
    popup->widthOverride = width();
    popup->setPlacement(ElOverlayPlacement::BottomStart);
    popup->setOffset(qRound(scalar(this, dropdownOffsetToken())));
    for (const ElSelectOption& option : m_options) {
        SimpleListPopup::Entry entry;
        entry.text = option.label;
        entry.value = option.value;
        entry.disabled = option.disabled;
        entry.selected = (option.value == m_value);
        popup->entries.append(entry);
    }
    QPointer<ElSelect> self(this);
    popup->onSelect = [self](const SimpleListPopup::Entry& entry) {
        if (self) {
            self->setValue(entry.value);
        }
    };
    connect(popup, &ElOverlay::closed, this, [this]() { m_popup = nullptr; update(); });
    m_popup = popup;
    popup->showAt(this);
    update();
}

void ElSelect::closePopup() {
    if (!m_popup.isNull()) {
        if (auto* overlay = qobject_cast<ElOverlay*>(m_popup.data())) {
            overlay->closeOverlay();
        }
    }
    m_popup = nullptr;
    update();
}

void ElSelect::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const QString suffix = sizeVariant();
    const double radius = scalar(this, radiusToken());
    const double borderWidth = scalar(this, borderWidthToken());
    const double height = scalar(this, heightToken() + suffix);
    const ElThickness padding = tokenThickness(paddingToken() + suffix);
    const bool disabled = !isEnabled();
    ElColor bg = color(disabled ? QStringLiteral("DisabledBg") : QStringLiteral("BgBase"));
    ElColor border = disabled ? color(QStringLiteral("DisabledBorder"))
                              : (isPopupOpen() ? color(QStringLiteral("Primary"))
                                               : (m_hovered ? color(QStringLiteral("PrimaryLight5"))
                                                            : color(QStringLiteral("Border"))));
    paintSurface(painter, rect.adjusted(0.5, 0.5, -0.5, -0.5), bg, border, borderWidth, radius,
                 disabled ? ElShadow{} : tokenShadow(QStringLiteral("ElInputShadow")), 0.0);
    const double icon = scalar(this, iconSizeToken());
    const double gap = scalar(this, iconGapToken());
    const QRectF arrowRect(width() - padding.right - icon,
                           (height - icon) / 2.0, icon, icon);
    m_clearRect = QRectF();
    if (m_clearable && !m_value.isEmpty() && m_hovered && !disabled) {
        const double box = scalar(this, clearBoxToken());
        m_clearRect = QRectF(arrowRect.left() - gap - box, (height - box) / 2.0, box, box);
        ElIcons::paint(painter, m_clearRect, QStringLiteral("circle-close"),
                       color(QStringLiteral("TextPlaceholder")));
    } else {
        ElIcons::paint(painter, arrowRect, QStringLiteral("arrow-down"),
                       disabled ? color(QStringLiteral("TextDisabled"))
                                : color(QStringLiteral("TextPlaceholder")));
    }
    const double right = m_clearRect.isNull() ? arrowRect.left() - gap : m_clearRect.left() - gap;
    const QFont font = makeFont(fontSizeToken() + suffix);
    const QString display = m_value.isEmpty() ? m_placeholder : selectedLabel();
    drawText(painter, QRectF(padding.left, 0, qMax(0.0, right - padding.left), height),
             display, font,
             m_value.isEmpty() ? color(QStringLiteral("TextPlaceholder"))
                               : color(QStringLiteral("TextRegular")),
             int(Qt::AlignLeft | Qt::AlignVCenter), true);
    paintFocusRing(painter, rect, radius);
}

void ElSelect::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && isEnabled()) {
        if (!m_clearRect.isNull() && m_clearRect.contains(event->position())) {
            setValue(QString());
            emit cleared();
            event->accept();
            return;
        }
        if (isPopupOpen()) closePopup();
        else openPopup();
        event->accept();
        return;
    }
    ElWidget::mouseReleaseEvent(event);
}

void ElSelect::enterEvent(QEnterEvent* event) { ElWidget::enterEvent(event); }
void ElSelect::leaveEvent(QEvent* event) { ElWidget::leaveEvent(event); }

// ── ElSelectV2 ─────────────────────────────────────────────────────────────
ElSelectV2::ElSelectV2(QWidget* parent) : ElSelect(parent) {}

// ═══════════════════════════════════════════════════════════════════════════
// ElAutoComplete
// ═══════════════════════════════════════════════════════════════════════════
ElAutoComplete::ElAutoComplete(const QStringList& suggestions, QWidget* parent)
    : ElWidget(parent), m_suggestions(suggestions) {
    m_editor = new QLineEdit(this);
    m_editor->installEventFilter(this);
    connect(m_editor, &QLineEdit::textChanged, this, [this](const QString& text) {
        if (m_syncing) return;
        updateGeometry();
        update();
        emit textChanged(text);
        showSuggestions();
    });
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Fixed);
    applyEditorStyle();
}

ElAutoComplete::~ElAutoComplete() {}

QString ElAutoComplete::text() const { return m_editor != nullptr ? m_editor->text() : QString(); }

void ElAutoComplete::setText(const QString& value) {
    if (m_editor == nullptr || m_editor->text() == value) return;
    m_syncing = true;
    const QSignalBlocker blocker(m_editor);
    m_editor->setText(value);
    m_syncing = false;
    update();
    emit textChanged(value);
}

void ElAutoComplete::setPlaceholder(const QString& placeholder) {
    m_placeholder = placeholder;
    if (m_editor != nullptr) m_editor->setPlaceholderText(placeholder);
}

void ElAutoComplete::setSuggestions(const QStringList& suggestions) {
    m_suggestions = suggestions;
    if (m_popup != nullptr) {
        if (auto* overlay = qobject_cast<ElOverlay*>(m_popup.data())) overlay->closeOverlay();
        m_popup = nullptr;
    }
    update();
}

QSize ElAutoComplete::sizeHint() const {
    return QSize(220, qRound(scalar(this, QStringLiteral("ElAutoCompleteHeight") + sizeVariant())));
}

void ElAutoComplete::applyEditorStyle() {
    if (m_editor == nullptr) return;
    m_editor->setFont(makeFont(QStringLiteral("ElAutoCompleteFontSize") + sizeVariant()));
    applyEditorPalette(m_editor, this, !isEnabled());
}

void ElAutoComplete::layoutEditor() {
    if (m_editor == nullptr) return;
    const QString suffix = sizeVariant();
    const ElThickness padding = tokenThickness(QStringLiteral("ElAutoCompletePadding") + suffix);
    double right = width() - padding.right;
    if (!m_clearRect.isNull()) right = qMin(right, m_clearRect.left() - 4);
    m_editor->setGeometry(qRound(padding.left), qRound(padding.top),
                          qMax(0, qRound(right - padding.left)),
                          qMax(0, qRound(height() - padding.top - padding.bottom)));
}

void ElAutoComplete::showSuggestions() {
    if (!isVisible() || !m_focused) return;
    const QString current = text();
    QStringList filtered;
    for (const QString& item : m_suggestions) {
        if (current.isEmpty() || item.contains(current, Qt::CaseInsensitive)) filtered.append(item);
    }
    if (filtered.isEmpty()) {
        if (m_popup != nullptr) {
            if (auto* overlay = qobject_cast<ElOverlay*>(m_popup.data())) overlay->closeOverlay();
            m_popup = nullptr;
        }
        return;
    }
    if (!m_popup.isNull()) {
        if (auto* old = qobject_cast<ElOverlay*>(m_popup.data())) old->closeOverlay();
        m_popup = nullptr;
    }
    auto* popup = new SimpleListPopup(this);
    popup->maxHeightToken = QStringLiteral("ElAutoCompleteDropdownMaxHeight");
    popup->itemHeightToken = QStringLiteral("ElAutoCompleteOptionHeight");
    popup->optionPaddingToken = QStringLiteral("ElAutoCompleteOptionPadding");
    popup->optionFontToken = QStringLiteral("ElAutoCompleteOptionFontSize");
    popup->optionRadiusToken = QStringLiteral("ElAutoCompleteOptionRadius");
    popup->emptyFontToken = QStringLiteral("ElAutoCompleteEmptyFontSize");
    popup->paddingTokenName = QStringLiteral("ElAutoCompleteDropdownPadding");
    popup->widthOverride = width();
    popup->setPlacement(ElOverlayPlacement::BottomStart);
    popup->setOffset(qRound(scalar(this, QStringLiteral("ElAutoCompleteDropdownOffset"))));
    for (const QString& item : filtered) {
        SimpleListPopup::Entry entry;
        entry.text = item;
        entry.value = item;
        popup->entries.append(entry);
    }
    QPointer<ElAutoComplete> self(this);
    popup->onSelect = [self](const SimpleListPopup::Entry& entry) {
        if (!self) {
            return;
        }
        self->setText(entry.value);
        emit self->selected(entry.value);
        if (self->m_editor != nullptr) {
            self->m_editor->setFocus();
        }
    };
    connect(popup, &ElOverlay::closed, this, [this]() { m_popup = nullptr; });
    m_popup = popup;
    popup->showAt(this);
}

void ElAutoComplete::onThemeChanged() {
    applyEditorStyle();
    layoutEditor();
}

void ElAutoComplete::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    layoutEditor();
}

bool ElAutoComplete::eventFilter(QObject* watched, QEvent* event) {
    if (watched == m_editor) {
        if (event->type() == QEvent::FocusIn) {
            m_focused = true;
            update();
        } else if (event->type() == QEvent::FocusOut) {
            m_focused = false;
            update();
        } else if (event->type() == QEvent::KeyPress) {
            if (static_cast<QKeyEvent*>(event)->key() == Qt::Key_Escape) {
                if (m_popup != nullptr) {
                    if (auto* overlay = qobject_cast<ElOverlay*>(m_popup.data())) overlay->closeOverlay();
                    m_popup = nullptr;
                }
            }
        }
    }
    return ElWidget::eventFilter(watched, event);
}

void ElAutoComplete::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const QString suffix = sizeVariant();
    const double radius = scalar(this, QStringLiteral("ElAutoCompleteRadius"));
    const double borderWidth = scalar(this, QStringLiteral("ElAutoCompleteBorderWidth"));
    const ElThickness padding = tokenThickness(QStringLiteral("ElAutoCompletePadding") + suffix);
    const bool disabled = !isEnabled();
    const ElColor border = disabled ? color(QStringLiteral("DisabledBorder"))
        : (m_focused ? color(QStringLiteral("Primary"))
                     : (m_hovered ? color(QStringLiteral("PrimaryLight5")) : color(QStringLiteral("Border"))));
    paintSurface(painter, rect.adjusted(0.5, 0.5, -0.5, -0.5),
                 color(disabled ? QStringLiteral("DisabledBg") : QStringLiteral("BgBase")),
                 border, borderWidth, radius,
                 disabled ? ElShadow{} : tokenShadow(m_focused ? QStringLiteral("ElInputShadowFocus")
                                                               : QStringLiteral("ElInputShadow")),
                 0.0);
    m_clearRect = QRectF();
    if (!text().isEmpty() && !disabled) {
        const double box = scalar(this, QStringLiteral("ElAutoCompleteClearBoxSize"));
        const double h = height();
        m_clearRect = QRectF(width() - padding.right - box, (h - box) / 2.0, box, box);
        ElIcons::paint(painter, m_clearRect, QStringLiteral("circle-close"),
                       color(QStringLiteral("TextPlaceholder")));
    }
    paintFocusRing(painter, rect, radius);
}

void ElAutoComplete::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && isEnabled() && !m_clearRect.isNull()
        && m_clearRect.contains(event->position())) {
        setText(QString());
        event->accept();
        return;
    }
    ElWidget::mouseReleaseEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElCascader
// ═══════════════════════════════════════════════════════════════════════════
ElCascader::ElCascader(QWidget* parent) : ElWidget(parent) {
    setCursor(Qt::PointingHandCursor);
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Fixed);
}

void ElCascader::setOptions(const QList<ElCascaderOption>& options) {
    m_options = options;
    if (!m_value.isEmpty()) {
        m_valuePath = resolvePath(m_value);
    }
    update();
}

void ElCascader::setValue(const QString& value) {
    m_value = value;
    m_valuePath = resolvePath(value);
    update();
}

bool ElCascader::findPath(const QList<ElCascaderOption>& options, const QString& value,
                          QStringList* prefix, QStringList* out) const {
    for (const ElCascaderOption& option : options) {
        QStringList path = *prefix;
        path.append(option.value);
        if (option.value == value && option.children.isEmpty()) {
            *out = path;
            return true;
        }
        if (!option.children.isEmpty()) {
            *prefix = path;
            const bool found = findPath(option.children, value, prefix, out);
            prefix->removeLast();
            if (found) {
                return true;
            }
        }
    }
    return false;
}

QStringList ElCascader::resolvePath(const QString& value) const {
    if (value.isEmpty()) {
        return QStringList();
    }
    QStringList prefix;
    QStringList out;
    if (findPath(m_options, value, &prefix, &out)) {
        return out;
    }
    return QStringList();
}

void ElCascader::setValuePath(const QStringList& path) {
    m_valuePath = path;
    m_value = path.isEmpty() ? QString() : path.last();
    update();
}

void ElCascader::setPlaceholder(const QString& placeholder) { m_placeholder = placeholder; update(); }

void ElCascader::flatten(const QList<ElCascaderOption>& options, const QStringList& prefix,
                         const QStringList& labels, QList<FlatEntry>* out) const {
    for (const ElCascaderOption& option : options) {
        QStringList path = prefix;
        path.append(option.value);
        QStringList labelList = labels;
        labelList.append(option.label);
        if (option.children.isEmpty()) {
            FlatEntry entry;
            entry.label = labelList.join(QStringLiteral(" / "));
            entry.path = path;
            entry.disabled = option.disabled;
            out->append(entry);
        } else {
            flatten(option.children, path, labelList, out);
        }
    }
}

QString ElCascader::displayText() const {
    if (m_valuePath.isEmpty()) return m_value.isEmpty() ? m_placeholder : m_value;
    QList<FlatEntry> entries;
    flatten(m_options, QStringList(), QStringList(), &entries);
    for (const FlatEntry& entry : entries) {
        if (entry.path == m_valuePath) return entry.label;
    }
    return m_valuePath.join(QStringLiteral(" / "));
}

QSize ElCascader::sizeHint() const {
    return QSize(220, qRound(scalar(this, QStringLiteral("ElCascaderHeight") + sizeVariant())));
}

void ElCascader::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const QString suffix = sizeVariant();
    const double radius = scalar(this, QStringLiteral("ElCascaderRadius"));
    const double borderWidth = scalar(this, QStringLiteral("ElCascaderBorderWidth"));
    const ElThickness padding = tokenThickness(QStringLiteral("ElCascaderPadding") + suffix);
    const double height = scalar(this, QStringLiteral("ElCascaderHeight") + suffix);
    const double icon = scalar(this, QStringLiteral("ElCascaderIconSize"));
    const double gap = scalar(this, QStringLiteral("ElCascaderIconGap"));
    const bool disabled = !isEnabled();
    const ElColor border = disabled ? color(QStringLiteral("DisabledBorder"))
        : (m_hovered ? color(QStringLiteral("PrimaryLight5")) : color(QStringLiteral("Border")));
    paintSurface(painter, rect.adjusted(0.5, 0.5, -0.5, -0.5),
                 color(disabled ? QStringLiteral("DisabledBg") : QStringLiteral("BgBase")),
                 border, borderWidth, radius,
                 disabled ? ElShadow{} : tokenShadow(QStringLiteral("ElInputShadow")), 0.0);
    const QRectF iconRect(width() - padding.right - icon, (height - icon) / 2.0, icon, icon);
    ElIcons::paint(painter, iconRect, QStringLiteral("arrow-down"),
                   color(QStringLiteral("TextPlaceholder")));
    const QFont font = makeFont(QStringLiteral("ElCascaderFontSize") + suffix);
    drawText(painter, QRectF(padding.left, 0, qMax(0.0, iconRect.left() - gap - padding.left), height),
             displayText(), font,
             m_valuePath.isEmpty() ? color(QStringLiteral("TextPlaceholder"))
                                   : color(QStringLiteral("TextRegular")),
             int(Qt::AlignLeft | Qt::AlignVCenter), true);
    paintFocusRing(painter, rect, radius);
}

void ElCascader::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && isEnabled()) {
        QList<FlatEntry> entries;
        flatten(m_options, QStringList(), QStringList(), &entries);
        if (!m_popup.isNull()) {
            if (auto* old = qobject_cast<ElOverlay*>(m_popup.data())) old->closeOverlay();
            m_popup = nullptr;
        }
        auto* popup = new SimpleListPopup(this);
        popup->maxHeightToken = QStringLiteral("ElCascaderDropdownMaxHeight");
        popup->itemHeightToken = QStringLiteral("ElCascaderOptionHeight");
        popup->optionPaddingToken = QStringLiteral("ElCascaderOptionPadding");
        popup->optionFontToken = QStringLiteral("ElCascaderOptionFontSize");
        popup->optionRadiusToken = QStringLiteral("ElCascaderOptionRadius");
        popup->emptyFontToken = QStringLiteral("ElCascaderEmptyFontSize");
        popup->paddingTokenName = QStringLiteral("ElCascaderDropdownPadding");
        popup->widthOverride = qMax(double(width()), scalar(this, QStringLiteral("ElCascaderMenuMinWidth")));
        popup->setPlacement(ElOverlayPlacement::BottomStart);
        popup->setOffset(qRound(scalar(this, QStringLiteral("ElCascaderDropdownOffset"))));
        for (const FlatEntry& item : entries) {
            SimpleListPopup::Entry entry;
            entry.text = item.label;
            entry.value = item.path.join(QStringLiteral("/"));
            entry.disabled = item.disabled;
            entry.selected = item.path == m_valuePath;
            popup->entries.append(entry);
        }
        QPointer<ElCascader> self(this);
        popup->onSelect = [self, entries](const SimpleListPopup::Entry& selected) {
            if (!self) {
                return;
            }
            for (const FlatEntry& item : entries) {
                if (item.path.join(QStringLiteral("/")) == selected.value) {
                    self->setValuePath(item.path);
                    emit self->valueChanged(item.path);
                    break;
                }
            }
        };
        connect(popup, &ElOverlay::closed, this, [this]() { m_popup = nullptr; update(); });
        m_popup = popup;
        popup->showAt(this);
        event->accept();
        return;
    }
    ElWidget::mouseReleaseEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElTreeSelect
// ═══════════════════════════════════════════════════════════════════════════
ElTreeSelect::ElTreeSelect(QWidget* parent) : ElWidget(parent) {
    setCursor(Qt::PointingHandCursor);
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Fixed);
}

void ElTreeSelect::setNodes(const QList<ElTreeSelectNode>& nodes) { m_nodes = nodes; update(); }

void ElTreeSelect::setValue(const QString& value) { m_value = value; update(); }
void ElTreeSelect::setPlaceholder(const QString& placeholder) { m_placeholder = placeholder; update(); }

void ElTreeSelect::flatten(const QList<ElTreeSelectNode>& nodes, int depth, QList<FlatNode>* out) const {
    for (const ElTreeSelectNode& node : nodes) {
        FlatNode flat;
        flat.label = node.label;
        flat.value = node.value;
        flat.depth = depth;
        flat.disabled = node.disabled;
        out->append(flat);
        flatten(node.children, depth + 1, out);
    }
}

QString ElTreeSelect::selectedLabel() const {
    QList<FlatNode> flat;
    flatten(m_nodes, 0, &flat);
    for (const FlatNode& node : flat) {
        if (node.value == m_value) return node.label;
    }
    return m_value;
}

QSize ElTreeSelect::sizeHint() const {
    return QSize(220, qRound(scalar(this, QStringLiteral("ElTreeSelectHeight") + sizeVariant())));
}

void ElTreeSelect::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const QString suffix = sizeVariant();
    const double radius = scalar(this, QStringLiteral("ElTreeSelectRadius"));
    const double borderWidth = scalar(this, QStringLiteral("ElTreeSelectBorderWidth"));
    const ElThickness padding = tokenThickness(QStringLiteral("ElTreeSelectPadding") + suffix);
    const double height = scalar(this, QStringLiteral("ElTreeSelectHeight") + suffix);
    const double icon = scalar(this, QStringLiteral("ElTreeSelectIconSize"));
    const double gap = scalar(this, QStringLiteral("ElTreeSelectIconGap"));
    const bool disabled = !isEnabled();
    const ElColor border = disabled ? color(QStringLiteral("DisabledBorder"))
        : (m_hovered ? color(QStringLiteral("PrimaryLight5")) : color(QStringLiteral("Border")));
    paintSurface(painter, rect.adjusted(0.5, 0.5, -0.5, -0.5),
                 color(disabled ? QStringLiteral("DisabledBg") : QStringLiteral("BgBase")),
                 border, borderWidth, radius,
                 disabled ? ElShadow{} : tokenShadow(QStringLiteral("ElInputShadow")), 0.0);
    const QRectF iconRect(width() - padding.right - icon, (height - icon) / 2.0, icon, icon);
    ElIcons::paint(painter, iconRect, QStringLiteral("arrow-down"),
                   color(QStringLiteral("TextPlaceholder")));
    const QFont font = makeFont(QStringLiteral("ElTreeSelectFontSize") + suffix);
    drawText(painter, QRectF(padding.left, 0, qMax(0.0, iconRect.left() - gap - padding.left), height),
             m_value.isEmpty() ? m_placeholder : selectedLabel(), font,
             m_value.isEmpty() ? color(QStringLiteral("TextPlaceholder")) : color(QStringLiteral("TextRegular")),
             int(Qt::AlignLeft | Qt::AlignVCenter), true);
}

void ElTreeSelect::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && isEnabled()) {
        QList<FlatNode> flat;
        flatten(m_nodes, 0, &flat);
        if (!m_popup.isNull()) {
            if (auto* old = qobject_cast<ElOverlay*>(m_popup.data())) old->closeOverlay();
            m_popup = nullptr;
        }
        auto* popup = new SimpleListPopup(this);
        popup->maxHeightToken = QStringLiteral("ElTreeSelectDropdownMaxHeight");
        popup->itemHeightToken = QStringLiteral("ElTreeSelectNodeHeight");
        popup->optionPaddingToken = QStringLiteral("ElTreeSelectNodePadding");
        popup->optionFontToken = QStringLiteral("ElTreeSelectNodeFontSize");
        popup->optionRadiusToken = QStringLiteral("ElTreeSelectNodeRadius");
        popup->emptyFontToken = QStringLiteral("ElTreeSelectEmptyFontSize");
        popup->paddingTokenName = QStringLiteral("ElTreeSelectDropdownPadding");
        popup->widthOverride = width();
        popup->setPlacement(ElOverlayPlacement::BottomStart);
        popup->setOffset(qRound(scalar(this, QStringLiteral("ElTreeSelectDropdownOffset"))));
        for (const FlatNode& node : flat) {
            SimpleListPopup::Entry entry;
            entry.text = QString(node.depth * 2, QLatin1Char(' ')) + node.label;
            entry.value = node.value;
            entry.disabled = node.disabled;
            entry.selected = node.value == m_value;
            popup->entries.append(entry);
        }
        QPointer<ElTreeSelect> self(this);
        popup->onSelect = [self](const SimpleListPopup::Entry& entry) {
            if (!self || self->value() == entry.value) {
                return;
            }
            self->setValue(entry.value);
            emit self->valueChanged(entry.value);
        };
        connect(popup, &ElOverlay::closed, this, [this]() { m_popup = nullptr; update(); });
        m_popup = popup;
        popup->showAt(this);
        event->accept();
        return;
    }
    ElWidget::mouseReleaseEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElColorPicker
// ═══════════════════════════════════════════════════════════════════════════
ElColorPicker::ElColorPicker(const QString& colorValue, QWidget* parent)
    : ElWidget(parent), m_color(colorValue) {
    m_presets = {
        ElTheme::palette().color(QStringLiteral("Primary")).toHex(),
        ElTheme::palette().color(QStringLiteral("Success")).toHex(),
        ElTheme::palette().color(QStringLiteral("Warning")).toHex(),
        ElTheme::palette().color(QStringLiteral("Danger")).toHex(),
        ElTheme::palette().color(QStringLiteral("Info")).toHex(),
        ElTheme::palette().color(QStringLiteral("Border")).toHex(),
        ElTheme::palette().color(QStringLiteral("TextPrimary")).toHex(),
        ElTheme::palette().color(QStringLiteral("BgBase")).toHex(),
    };
    setCursor(Qt::PointingHandCursor);
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Fixed);
}

void ElColorPicker::setColor(const QString& hex) {
    if (m_color == hex) return;
    m_color = hex;
    update();
    emit colorChanged(hex);
}

QSize ElColorPicker::sizeHint() const {
    return QSize(160, qRound(scalar(this, QStringLiteral("ElColorPickerHeight") + sizeVariant())));
}

void ElColorPicker::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const QString suffix = sizeVariant();
    const double radius = scalar(this, QStringLiteral("ElColorPickerRadius"));
    const double borderWidth = scalar(this, QStringLiteral("ElColorPickerBorderWidth"));
    const ElThickness padding = tokenThickness(QStringLiteral("ElColorPickerPadding") + suffix);
    const double height = scalar(this, QStringLiteral("ElColorPickerHeight") + suffix);
    const double swatch = scalar(this, QStringLiteral("ElColorPickerSwatchSize"));
    const double swatchRadius = scalar(this, QStringLiteral("ElColorPickerSwatchRadius"));
    const double swatchMargin = scalar(this, QStringLiteral("ElColorPickerSwatchMargin"));
    const double icon = scalar(this, QStringLiteral("ElColorPickerIconSize"));
    const double gap = scalar(this, QStringLiteral("ElColorPickerIconGap"));
    const bool disabled = !isEnabled();
    const ElColor border = disabled ? color(QStringLiteral("DisabledBorder"))
        : (m_hovered ? color(QStringLiteral("PrimaryLight5")) : color(QStringLiteral("Border")));
    paintSurface(painter, rect.adjusted(0.5, 0.5, -0.5, -0.5),
                 color(disabled ? QStringLiteral("DisabledBg") : QStringLiteral("BgBase")),
                 border, borderWidth, radius,
                 disabled ? ElShadow{} : tokenShadow(QStringLiteral("ElInputShadow")), 0.0);
    const QRectF swatchRect(padding.left + swatchMargin, (height - swatch) / 2.0, swatch, swatch);
    ElColor swatchColor(0, 0, 0, 0);
    if (!m_color.isEmpty()) ElColor::tryFromHex(m_color, &swatchColor);
    paintBox(painter, swatchRect, swatchColor, color(QStringLiteral("Border")),
             tokenThickness(QStringLiteral("ElInputBorderWidth")).left, swatchRadius);

    m_clearRect = QRectF();
    if (m_clearable && !m_color.isEmpty() && m_hovered && !disabled) {
        const double box = scalar(this, QStringLiteral("ElColorPickerClearBoxSize"));
        m_clearRect = QRectF(width() - padding.right - box, (height - box) / 2.0, box, box);
        ElIcons::paint(painter, m_clearRect, QStringLiteral("circle-close"),
                       color(QStringLiteral("TextPlaceholder")));
    } else {
        const double iconLeft = width() - padding.right - icon;
        ElIcons::paint(painter, QRectF(iconLeft, (height - icon) / 2.0, icon, icon),
                       QStringLiteral("arrow-down"), color(QStringLiteral("TextPlaceholder")));
    }
    const QFont font = makeFont(QStringLiteral("ElColorPickerFontSize") + suffix);
    drawText(painter, QRectF(swatchRect.right() + gap, 0,
                             qMax(0.0, width() - swatchRect.right() - gap - padding.right - icon - gap), height),
             m_color.isEmpty() ? localeText(QStringLiteral("el.colorpicker.select"), QStringLiteral("选择颜色"))
                               : m_color.toUpper(),
             font, color(QStringLiteral("TextRegular")), int(Qt::AlignLeft | Qt::AlignVCenter), true);
}

void ElColorPicker::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && isEnabled()) {
        if (!m_clearRect.isNull() && m_clearRect.contains(event->position())) {
            setColor(QString());
            emit cleared();
            event->accept();
            return;
        }
        if (!m_popup.isNull()) {
            if (auto* old = qobject_cast<ElOverlay*>(m_popup.data())) old->closeOverlay();
            m_popup = nullptr;
        }
        auto* popup = new SimpleListPopup(this);
        popup->itemHeightToken = QStringLiteral("ElColorPickerInputHeight");
        popup->optionPaddingToken = QStringLiteral("ElColorPickerInputPadding");
        popup->optionFontToken = QStringLiteral("ElColorPickerInputFontSize");
        popup->optionRadiusToken = QStringLiteral("ElColorPickerInputRadius");
        popup->emptyFontToken = QStringLiteral("ElColorPickerLabelFontSize");
        popup->paddingTokenName = QStringLiteral("ElColorPickerDropdownPadding");
        popup->widthOverride = scalar(this, QStringLiteral("ElColorPickerPanelWidth"));
        popup->setPlacement(ElOverlayPlacement::BottomStart);
        popup->setOffset(qRound(scalar(this, QStringLiteral("ElColorPickerDropdownOffset"))));
        const double itemH = scalar(this, QStringLiteral("ElColorPickerInputHeight"));
        const double maxH = scalar(this, QStringLiteral("ElColorPickerPanelWidth"));
        Q_UNUSED(maxH);
        for (const QString& preset : m_presets) {
            SimpleListPopup::Entry entry;
            entry.text = preset.toUpper();
            entry.value = preset;
            entry.hasSwatch = true;
            ElColor parsed;
            if (ElColor::tryFromHex(preset, &parsed)) entry.swatch = parsed;
            entry.selected = preset.compare(m_color, Qt::CaseInsensitive) == 0;
            popup->entries.append(entry);
        }
        Q_UNUSED(itemH);
        QPointer<ElColorPicker> self(this);
        popup->onSelect = [self](const SimpleListPopup::Entry& entry) {
            if (self) {
                self->setColor(entry.value);
            }
        };
        connect(popup, &ElOverlay::closed, this, [this]() { m_popup = nullptr; update(); });
        m_popup = popup;
        popup->showAt(this);
        event->accept();
        return;
    }
    ElWidget::mouseReleaseEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElInputTag
// ═══════════════════════════════════════════════════════════════════════════
ElInputTag::ElInputTag(const QStringList& tags, QWidget* parent)
    : ElWidget(parent), m_tags(tags) {
    m_editor = new QLineEdit(this);
    m_editor->installEventFilter(this);
    applyEditorPalette(m_editor, this, false);
    m_editor->setFont(makeFont(QStringLiteral("ElInputTagFontSize")));
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Fixed);
}

ElInputTag::~ElInputTag() {}

void ElInputTag::setTags(const QStringList& tags) {
    m_tags = tags;
    updateGeometry();
    layoutEditor();
    update();
    emit tagsChanged(m_tags);
}

void ElInputTag::addTag(const QString& tag) {
    const QString trimmed = tag.trimmed();
    if (trimmed.isEmpty() || m_tags.contains(trimmed)) return;
    m_tags.append(trimmed);
    updateGeometry();
    layoutEditor();
    update();
    emit tagsChanged(m_tags);
}

void ElInputTag::removeTag(const QString& tag) {
    if (!m_tags.removeOne(tag)) return;
    updateGeometry();
    layoutEditor();
    update();
    emit tagsChanged(m_tags);
}

QSize ElInputTag::sizeHint() const {
    const double height = scalar(this, QStringLiteral("ElInputTagHeight") + sizeVariant());
    return QSize(240, qRound(height));
}

void ElInputTag::layoutEditor() {
    if (m_editor == nullptr) return;
    const ElThickness padding = tokenThickness(QStringLiteral("ElInputTagPadding"));
    const QFont font = makeFont(QStringLiteral("ElInputTagFontSize"));
    const QFontMetricsF metrics(font);
    const double gap = scalar(this, QStringLiteral("ElInputTagGap"));
    double x = padding.left;
    for (const QString& tag : m_tags) {
        x += metrics.horizontalAdvance(tag) + padding.left + padding.right + gap;
    }
    const double minWidth = scalar(this, QStringLiteral("ElInputTagInputMinWidth"));
    const double height = qMax(scalar(this, QStringLiteral("ElInputTagHeight") + sizeVariant()), 24.0);
    const double room = qMax(minWidth, width() - x - padding.right);
    m_editorRect = QRectF(x, padding.top, room, height - padding.top - padding.bottom);
    m_editor->setGeometry(qRound(m_editorRect.x()), qRound(m_editorRect.y()),
                          qRound(qMin(m_editorRect.width(), qMax(minWidth, width() - x - padding.right))),
                          qRound(m_editorRect.height()));
}

void ElInputTag::onThemeChanged() {
    applyEditorPalette(m_editor, this, !isEnabled());
    m_editor->setFont(makeFont(QStringLiteral("ElInputTagFontSize")));
    layoutEditor();
}

void ElInputTag::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    layoutEditor();
}

bool ElInputTag::eventFilter(QObject* watched, QEvent* event) {
    if (watched == m_editor && event->type() == QEvent::KeyPress) {
        auto* keyEvent = static_cast<QKeyEvent*>(event);
        if (keyEvent->key() == Qt::Key_Return || keyEvent->key() == Qt::Key_Enter) {
            const QString text = m_editor->text().trimmed();
            if (!text.isEmpty()) {
                addTag(text);
                m_editor->clear();
            }
            return true;
        }
        if (keyEvent->key() == Qt::Key_Backspace && m_editor->text().isEmpty() && !m_tags.isEmpty()) {
            QStringList next = m_tags;
            next.removeLast();
            setTags(next);
            return true;
        }
    }
    return ElWidget::eventFilter(watched, event);
}

void ElInputTag::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const QString suffix = sizeVariant();
    const double radius = scalar(this, QStringLiteral("ElInputTagRadius"));
    const double borderWidth = scalar(this, QStringLiteral("ElInputTagBorderWidth"));
    const ElThickness padding = tokenThickness(QStringLiteral("ElInputTagPadding"));
    const double height = qMax(scalar(this, QStringLiteral("ElInputTagHeight") + suffix), 24.0);
    const bool disabled = !isEnabled();
    paintSurface(painter, rect.adjusted(0.5, 0.5, -0.5, -0.5),
                 color(disabled ? QStringLiteral("DisabledBg") : QStringLiteral("BgBase")),
                 disabled ? color(QStringLiteral("DisabledBorder"))
                          : (m_hovered ? color(QStringLiteral("PrimaryLight5")) : color(QStringLiteral("Border"))),
                 borderWidth, radius,
                 disabled ? ElShadow{} : tokenShadow(QStringLiteral("ElInputShadow")), 0.0);
    const QFont font = makeFont(QStringLiteral("ElInputTagFontSize"));
    const QFontMetricsF metrics(font);
    const double gap = scalar(this, QStringLiteral("ElInputTagGap"));
    double x = padding.left;
    const double tagH = height - padding.top - padding.bottom;
    for (const QString& tag : m_tags) {
        const double w = metrics.horizontalAdvance(tag) + padding.left + padding.right;
        const QRectF tagRect(x, padding.top, w, tagH);
        paintBox(painter, tagRect, color(QStringLiteral("FillLight")), color(QStringLiteral("BorderLight")),
                 borderWidth, tokenNumber(QStringLiteral("ElCornerRadiusBase")));
        drawText(painter, tagRect, tag, font, color(QStringLiteral("TextRegular")), int(Qt::AlignCenter), true);
        x += w + gap;
    }
    paintFocusRing(painter, rect, radius);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElTransfer
// ═══════════════════════════════════════════════════════════════════════════
ElTransfer::ElTransfer(const QList<ElTransferItem>& items, QWidget* parent)
    : ElWidget(parent), m_items(items) {
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Fixed);
}

void ElTransfer::setItems(const QList<ElTransferItem>& items) {
    m_items = items;
    for (const QString& key : m_checked) {
        bool exists = false;
        for (const ElTransferItem& item : m_items) {
            if (item.key == key) { exists = true; break; }
        }
        if (!exists) m_checked.remove(key);
    }
    update();
}

void ElTransfer::setValue(const QStringList& keys) {
    m_rightKeys = keys;
    update();
    emit valueChanged(m_rightKeys);
}

QSize ElTransfer::sizeHint() const {
    const double listW = scalar(this, QStringLiteral("ElTransferListWidth"));
    const double listH = scalar(this, QStringLiteral("ElTransferListHeight"));
    const double gap = scalar(this, QStringLiteral("ElTransferGap"));
    const double buttonW = scalar(this, QStringLiteral("ElTransferButtonWidth"));
    return QSize(qRound(listW * 2 + buttonW + gap * 2), qRound(listH));
}

QList<ElTransferItem> ElTransfer::leftItems() const {
    QList<ElTransferItem> result;
    for (const ElTransferItem& item : m_items) {
        if (!m_rightKeys.contains(item.key)) result.append(item);
    }
    return result;
}

QList<ElTransferItem> ElTransfer::rightItems() const {
    QList<ElTransferItem> result;
    for (const ElTransferItem& item : m_items) {
        if (m_rightKeys.contains(item.key)) result.append(item);
    }
    return result;
}

QRectF ElTransfer::leftListRect() const {
    const double listW = scalar(this, QStringLiteral("ElTransferListWidth"));
    const double listH = scalar(this, QStringLiteral("ElTransferListHeight"));
    return QRectF(0, 0, listW, listH);
}

QRectF ElTransfer::rightListRect() const {
    const double listW = scalar(this, QStringLiteral("ElTransferListWidth"));
    const double listH = scalar(this, QStringLiteral("ElTransferListHeight"));
    const double gap = scalar(this, QStringLiteral("ElTransferGap"));
    const double buttonW = scalar(this, QStringLiteral("ElTransferButtonWidth"));
    return QRectF(listW + buttonW + gap * 2, 0, listW, listH);
}

QRectF ElTransfer::toRightRect() const {
    const double listW = scalar(this, QStringLiteral("ElTransferListWidth"));
    const double gap = scalar(this, QStringLiteral("ElTransferGap"));
    const double buttonW = scalar(this, QStringLiteral("ElTransferButtonWidth"));
    const double buttonH = scalar(this, QStringLiteral("ElTransferButtonHeight"));
    return QRectF(listW + gap, height() / 2.0 - buttonH - 2, buttonW, buttonH);
}

QRectF ElTransfer::toLeftRect() const {
    const double listW = scalar(this, QStringLiteral("ElTransferListWidth"));
    const double gap = scalar(this, QStringLiteral("ElTransferGap"));
    const double buttonW = scalar(this, QStringLiteral("ElTransferButtonWidth"));
    const double buttonH = scalar(this, QStringLiteral("ElTransferButtonHeight"));
    return QRectF(listW + gap, height() / 2.0 + 2, buttonW, buttonH);
}

void ElTransfer::paintContent(QPainter* painter) {
    const QString suffix = sizeVariant();
    const double radius = scalar(this, QStringLiteral("ElTransferRadius"));
    const double borderWidth = scalar(this, QStringLiteral("ElTransferBorderWidth"));
    const double headerH = scalar(this, QStringLiteral("ElTransferHeaderHeight"));
    const double itemH = scalar(this, QStringLiteral("ElTransferItemHeight"));
    const ElThickness headerPad = tokenThickness(QStringLiteral("ElTransferHeaderPadding"));
    const ElThickness itemPad = tokenThickness(QStringLiteral("ElTransferItemPadding"));
    const QFont headerFont = makeFont(QStringLiteral("ElTransferHeaderFontSize"),
                                      qRound(scalar(this, QStringLiteral("ElTransferHeaderFontWeight"))));
    const QFont itemFont = makeFont(QStringLiteral("ElTransferItemFontSize"));
    const ElColor border = color(QStringLiteral("Border"));
    const ElColor bg = color(QStringLiteral("BgBase"));
    auto drawList = [&](const QRectF& listRect, const QList<ElTransferItem>& items, const QString& title) {
        paintBox(painter, listRect, bg, border, borderWidth, radius);
        painter->fillRect(QRectF(listRect.left() + borderWidth, listRect.top() + borderWidth,
                                 listRect.width() - borderWidth * 2, headerH - borderWidth),
                          color(QStringLiteral("FillLight")).toQColor());
        drawText(painter, QRectF(listRect.left() + headerPad.left, listRect.top(),
                                 listRect.width() - headerPad.left - headerPad.right, headerH),
                 QStringLiteral("%1 (%2)").arg(title).arg(items.size()), headerFont,
                 color(QStringLiteral("TextPrimary")), int(Qt::AlignLeft | Qt::AlignVCenter));
        double y = listRect.top() + headerH;
        for (const ElTransferItem& item : items) {
            if (y + itemH > listRect.bottom()) break;
            const QRectF row(listRect.left() + borderWidth, y, listRect.width() - borderWidth * 2, itemH);
            paintBox(painter, row, color(QStringLiteral("BgBase")), kTransparent, 0, 0);
            const bool checked = m_checked.contains(item.key);
            const double box = itemFont.pixelSize() * 0.9;
            const QRectF checkRect(row.left() + itemPad.left, row.center().y() - box / 2.0, box, box);
            paintBox(painter, checkRect, checked ? color(QStringLiteral("Primary")) : color(QStringLiteral("BgBase")),
                     checked ? color(QStringLiteral("Primary")) : color(QStringLiteral("Border")),
                     borderWidth, tokenNumber(QStringLiteral("ElCheckboxRadius")));
            if (checked) {
                ElIcons::paint(painter, checkRect.adjusted(1, 1, -1, -1), QStringLiteral("check"),
                               color(QStringLiteral("White")));
            }
            drawText(painter, QRectF(checkRect.right() + 6, row.top(), row.width(), row.height()),
                     item.label, itemFont,
                     item.disabled ? color(QStringLiteral("TextDisabled")) : color(QStringLiteral("TextRegular")),
                     int(Qt::AlignLeft | Qt::AlignVCenter), true);
            painter->fillRect(QRectF(row.left(), row.bottom() - 1, row.width(), 1),
                              color(QStringLiteral("BorderLighter")).toQColor());
            y += itemH;
        }
    };
    drawList(leftListRect(), leftItems(), localeText(QStringLiteral("el.transfer.leftTitle"), QStringLiteral("列表")));
    drawList(rightListRect(), rightItems(), localeText(QStringLiteral("el.transfer.rightTitle"), QStringLiteral("已选")));
    auto drawButton = [&](const QRectF& rect, const QString& icon, bool enabled) {
        paintSurface(painter, rect.adjusted(0.5, 0.5, -0.5, -0.5),
                     enabled ? color(QStringLiteral("Primary")) : color(QStringLiteral("DisabledBg")),
                     enabled ? color(QStringLiteral("Primary")) : color(QStringLiteral("DisabledBorder")),
                     borderWidth, tokenNumber(QStringLiteral("ElButtonRadius")),
                     ElShadow{}, 0.0);
        const double iconSize = rect.width() * 0.42;
        QRectF iconRect(0, 0, iconSize, iconSize);
        iconRect.moveCenter(rect.center());
        ElIcons::paint(painter, iconRect, icon,
                       enabled ? color(QStringLiteral("White")) : color(QStringLiteral("DisabledText")));
    };
    drawButton(toRightRect(), QStringLiteral("arrow-right"), !m_checked.isEmpty());
    drawButton(toLeftRect(), QStringLiteral("arrow-left"), !m_checked.isEmpty());
    Q_UNUSED(suffix);
}

void ElTransfer::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && isEnabled()) {
        const QPointF pos = event->position();
        if (toRightRect().contains(pos)) {
            const QList<ElTransferItem> left = leftItems();
            for (const ElTransferItem& item : left) {
                if (m_checked.contains(item.key) && !item.disabled && !m_rightKeys.contains(item.key)) {
                    m_rightKeys.append(item.key);
                }
            }
            m_checked.clear();
            update();
            emit valueChanged(m_rightKeys);
            event->accept();
            return;
        }
        if (toLeftRect().contains(pos)) {
            const QList<ElTransferItem> right = rightItems();
            for (const ElTransferItem& item : right) {
                if (m_checked.contains(item.key) && !item.disabled) {
                    m_rightKeys.removeAll(item.key);
                }
            }
            m_checked.clear();
            update();
            emit valueChanged(m_rightKeys);
            event->accept();
            return;
        }
        const double headerH = scalar(this, QStringLiteral("ElTransferHeaderHeight"));
        const double itemH = scalar(this, QStringLiteral("ElTransferItemHeight"));
        auto hitList = [&](const QRectF& listRect, const QList<ElTransferItem>& items) {
            if (!listRect.contains(pos)) return false;
            const int index = int((pos.y() - listRect.top() - headerH) / qMax(1.0, itemH));
            if (index < 0 || index >= items.size()) return false;
            if (pos.y() < listRect.top() + headerH) return false;
            const QString key = items.at(index).key;
            if (m_checked.contains(key)) m_checked.remove(key);
            else m_checked.insert(key);
            update();
            return true;
        };
        if (hitList(leftListRect(), leftItems()) || hitList(rightListRect(), rightItems())) {
            event->accept();
            return;
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElUpload
// ═══════════════════════════════════════════════════════════════════════════
ElUpload::ElUpload(const QString& accept, QWidget* parent) : ElWidget(parent), m_accept(accept) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Preferred);
    setCursor(Qt::PointingHandCursor);
    setAcceptDrops(true);
}

bool ElUpload::matchesAccept(const QString& fileName) const {
    if (m_accept.trimmed().isEmpty()) {
        return true;
    }
    const QString suffix = QFileInfo(fileName).suffix().toLower();
    const QStringList tokens = m_accept.split(QLatin1Char(','), Qt::SkipEmptyParts);
    for (const QString& raw : tokens) {
        const QString token = raw.trimmed().toLower();
        if (token.isEmpty() || token == QLatin1String("*") || token == QLatin1String("*/*")) {
            return true;
        }
        if (token.startsWith(QLatin1String("*."))) {
            if (suffix == token.mid(2)) {
                return true;
            }
        } else if (token.startsWith(QLatin1Char('.'))) {
            if (QLatin1Char('.') + suffix == token) {
                return true;
            }
        } else if (suffix == token) {
            return true;
        }
    }
    return false;
}

void ElUpload::dragEnterEvent(QDragEnterEvent* event) {
    if (isEnabled() && event->mimeData() != nullptr && event->mimeData()->hasUrls()) {
        event->acceptProposedAction();
        return;
    }
    ElWidget::dragEnterEvent(event);
}

void ElUpload::dragMoveEvent(QDragMoveEvent* event) {
    if (isEnabled() && event->mimeData() != nullptr && event->mimeData()->hasUrls()) {
        event->acceptProposedAction();
        return;
    }
    ElWidget::dragMoveEvent(event);
}

void ElUpload::dropEvent(QDropEvent* event) {
    if (!isEnabled() || event->mimeData() == nullptr || !event->mimeData()->hasUrls()) {
        ElWidget::dropEvent(event);
        return;
    }
    for (const QUrl& url : event->mimeData()->urls()) {
        if (!url.isLocalFile()) {
            continue;
        }
        const QString path = url.toLocalFile();
        if (!matchesAccept(path)) {
            continue;
        }
        ElUploadFile file(QFileInfo(path).fileName(), QFileInfo(path).size());
        addFile(file);
        if (!m_multiple) {
            break;
        }
    }
    event->acceptProposedAction();
}

void ElUpload::addFile(const ElUploadFile& file) {
    m_files.append(file);
    updateGeometry();
    update();
    emit fileAdded(file);
}

void ElUpload::removeFile(const QString& name) {
    for (int i = 0; i < m_files.size(); ++i) {
        if (m_files.at(i).name == name) {
            m_files.removeAt(i);
            updateGeometry();
            update();
            emit fileRemoved(name);
            return;
        }
    }
}

QSize ElUpload::sizeHint() const {
    const double dragPad = tokenThickness(QStringLiteral("ElUploadDragPadding")).top;
    const double icon = scalar(this, QStringLiteral("ElUploadIconSize"));
    const double font = scalar(this, QStringLiteral("ElUploadTextFontSize"));
    const double hint = scalar(this, QStringLiteral("ElUploadHintFontSize"));
    const double itemH = scalar(this, QStringLiteral("ElUploadItemHeight"));
    const double gap = scalar(this, QStringLiteral("ElUploadDragGap"));
    const double itemGap = scalar(this, QStringLiteral("ElUploadListGap"));
    double height = dragPad * 2 + icon + gap + font + gap + hint;
    if (!m_files.isEmpty()) height += itemGap + m_files.size() * (itemH + itemGap);
    return QSize(320, qRound(height));
}

void ElUpload::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const double radius = scalar(this, QStringLiteral("ElUploadRadius"));
    const double borderWidth = scalar(this, QStringLiteral("ElUploadBorderWidth"));
    const ElThickness dragPad = tokenThickness(QStringLiteral("ElUploadDragPadding"));
    const double icon = scalar(this, QStringLiteral("ElUploadIconSize"));
    const double gap = scalar(this, QStringLiteral("ElUploadDragGap"));
    const double textFontSize = scalar(this, QStringLiteral("ElUploadTextFontSize"));
    const double hintFontSize = scalar(this, QStringLiteral("ElUploadHintFontSize"));
    const double itemH = scalar(this, QStringLiteral("ElUploadItemHeight"));
    const double itemGap = scalar(this, QStringLiteral("ElUploadListGap"));
    const double removeSize = scalar(this, QStringLiteral("ElUploadRemoveSize"));
    const double dragHeight = dragPad.top + icon + gap + textFontSize + gap + hintFontSize + dragPad.bottom;
    const QRectF dragRect(rect.left(), rect.top(), rect.width(), dragHeight);
    paintBox(painter, dragRect, color(QStringLiteral("BgBase")), color(QStringLiteral("Border")),
             borderWidth, radius);
    QPen dashed = painter->pen();
    Q_UNUSED(dashed);
    paintBorder(painter, dragRect, color(QStringLiteral("Border")), borderWidth, radius, true);

    const double cx = dragRect.center().x();
    double y = dragRect.top() + dragPad.top;
    const QRectF iconRect(cx - icon / 2.0, y, icon, icon);
    ElIcons::paint(painter, iconRect, QStringLiteral("upload-filled"), color(QStringLiteral("TextPlaceholder")));
    y += icon + gap;
    const QFont textFont = makePixelFont(textFontSize);
    const QFont hintFont = makePixelFont(hintFontSize);
    const QFontMetricsF tm(textFont), hm(hintFont);
    drawText(painter, QRectF(dragRect.left(), y, dragRect.width(), tm.height()),
             localeText(QStringLiteral("el.upload.dragText"), QStringLiteral("点击或拖拽文件到此处上传")),
             textFont, color(QStringLiteral("TextRegular")), int(Qt::AlignHCenter | Qt::AlignVCenter), true);
    y += tm.height() + gap - 2;
    const QString hintText = m_accept.isEmpty()
        ? localeText(QStringLiteral("el.upload.multipleHint"), QStringLiteral("支持单个或批量上传"))
        : QStringLiteral("%1: %2").arg(localeText(QStringLiteral("el.upload.multipleHint"), QStringLiteral("支持单个或批量上传"))).arg(m_accept);
    drawText(painter, QRectF(dragRect.left(), y, dragRect.width(), hm.height()),
             hintText, hintFont, color(QStringLiteral("TextSecondary")),
             int(Qt::AlignHCenter | Qt::AlignVCenter), true);

    double listY = dragRect.bottom() + itemGap;
    const QFont itemFont = makePixelFont(scalar(this, QStringLiteral("ElUploadItemFontSize")));
    for (int i = 0; i < m_files.size(); ++i) {
        const ElUploadFile& file = m_files.at(i);
        const QRectF itemRect(rect.left(), listY, rect.width(), itemH);
        paintBox(painter, itemRect, color(QStringLiteral("FillLight")), color(QStringLiteral("BorderLighter")),
                 borderWidth, tokenNumber(QStringLiteral("ElUploadItemRadius")));
        drawText(painter, QRectF(itemRect.left() + dragPad.left, itemRect.top(),
                                 itemRect.width() - removeSize - dragPad.left - dragPad.right, itemRect.height()),
                 file.name, itemFont,
                 file.status == QLatin1String("fail") ? color(QStringLiteral("Danger"))
                                                      : color(QStringLiteral("TextRegular")),
                 int(Qt::AlignLeft | Qt::AlignVCenter), true);
        const QRectF removeRect(itemRect.right() - removeSize - dragPad.right,
                                itemRect.center().y() - removeSize / 2.0, removeSize, removeSize);
        ElIcons::paint(painter, removeRect, QStringLiteral("close"), color(QStringLiteral("TextPlaceholder")));
        if (file.status == QLatin1String("uploading") || file.percentage > 0) {
            const double barH = scalar(this, QStringLiteral("ElUploadProgressHeight"));
            const QRectF track(itemRect.left() + dragPad.left, itemRect.bottom() - dragPad.bottom / 2.0 - barH,
                               itemRect.width() - dragPad.left - dragPad.right, barH);
            paintBox(painter, track, color(QStringLiteral("Fill")), kTransparent, 0,
                     scalar(this, QStringLiteral("ElUploadProgressRadius")));
            paintBox(painter, QRectF(track.left(), track.top(), track.width() * file.percentage / 100.0, barH),
                     color(QStringLiteral("Primary")), kTransparent, 0,
                     scalar(this, QStringLiteral("ElUploadProgressRadius")));
        }
        listY += itemH + itemGap;
    }
    paintFocusRing(painter, dragRect, radius);
}

void ElUpload::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && isEnabled()) {
        const double dragPad = tokenThickness(QStringLiteral("ElUploadDragPadding")).top;
        const double icon = scalar(this, QStringLiteral("ElUploadIconSize"));
        const double gap = scalar(this, QStringLiteral("ElUploadDragGap"));
        const double textFontSize = scalar(this, QStringLiteral("ElUploadTextFontSize"));
        const double hintFontSize = scalar(this, QStringLiteral("ElUploadHintFontSize"));
        const double itemH = scalar(this, QStringLiteral("ElUploadItemHeight"));
        const double itemGap = scalar(this, QStringLiteral("ElUploadListGap"));
        const double removeSize = scalar(this, QStringLiteral("ElUploadRemoveSize"));
        const double dragHeight = dragPad + icon + gap + textFontSize + gap + hintFontSize + dragPad;
        double listY = dragHeight + itemGap;
        for (int i = 0; i < m_files.size(); ++i) {
            const QRectF itemRect(0, listY, width(), itemH);
            const QRectF removeRect(itemRect.right() - removeSize - dragPad,
                                    itemRect.center().y() - removeSize / 2.0, removeSize, removeSize);
            if (removeRect.contains(event->position())) {
                removeFile(m_files.at(i).name);
                event->accept();
                return;
            }
            listY += itemH + itemGap;
        }
        emit clicked();
        event->accept();
        return;
    }
    ElWidget::mouseReleaseEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElMention
// ═══════════════════════════════════════════════════════════════════════════
ElMention::ElMention(const QList<ElMentionOption>& options, QWidget* parent)
    : ElWidget(parent), m_options(options) {
    m_editor = new QLineEdit(this);
    m_editor->installEventFilter(this);
    connect(m_editor, &QLineEdit::textChanged, this, [this](const QString& text) {
        if (m_syncing) return;
        updateGeometry();
        update();
        emit textChanged(text);
        maybeShowPopup();
    });
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Fixed);
    applyEditorStyle();
}

ElMention::~ElMention() {}

QString ElMention::text() const { return m_editor != nullptr ? m_editor->text() : QString(); }

void ElMention::setText(const QString& value) {
    if (m_editor == nullptr || m_editor->text() == value) return;
    m_syncing = true;
    const QSignalBlocker blocker(m_editor);
    m_editor->setText(value);
    m_syncing = false;
    update();
}

void ElMention::setPlaceholder(const QString& placeholder) {
    m_placeholder = placeholder;
    if (m_editor != nullptr) m_editor->setPlaceholderText(placeholder);
}

void ElMention::setOptions(const QList<ElMentionOption>& options) {
    m_options = options;
    update();
}

QSize ElMention::sizeHint() const {
    return QSize(220, qRound(scalar(this, QStringLiteral("ElMentionHeight") + sizeVariant())));
}

void ElMention::applyEditorStyle() {
    if (m_editor == nullptr) return;
    m_editor->setFont(makeFont(QStringLiteral("ElMentionFontSize") + sizeVariant()));
    applyEditorPalette(m_editor, this, !isEnabled());
}

void ElMention::layoutEditor() {
    if (m_editor == nullptr) return;
    const ElThickness padding = tokenThickness(QStringLiteral("ElMentionPadding") + sizeVariant());
    m_editor->setGeometry(qRound(padding.left), qRound(padding.top),
                          qMax(0, width() - qRound(padding.left + padding.right)),
                          qMax(0, height() - qRound(padding.top + padding.bottom)));
}

void ElMention::maybeShowPopup() {
    const QString current = text();
    const int at = current.lastIndexOf(QLatin1Char('@'));
    if (at < 0 || current.mid(at).contains(QLatin1Char(' '))) {
        if (m_popup != nullptr) {
            if (auto* overlay = qobject_cast<ElOverlay*>(m_popup.data())) overlay->closeOverlay();
            m_popup = nullptr;
        }
        return;
    }
    const QString query = current.mid(at + 1);
    QList<ElMentionOption> filtered;
    for (const ElMentionOption& option : m_options) {
        if (query.isEmpty() || option.label.contains(query, Qt::CaseInsensitive)) {
            filtered.append(option);
        }
    }
    if (filtered.isEmpty()) return;
    if (!m_popup.isNull()) {
        if (auto* old = qobject_cast<ElOverlay*>(m_popup.data())) old->closeOverlay();
        m_popup = nullptr;
    }
    auto* popup = new SimpleListPopup(this);
    popup->maxHeightToken = QStringLiteral("ElMentionPopupMaxHeight");
    popup->itemHeightToken = QStringLiteral("ElMentionItemHeight");
    popup->optionPaddingToken = QStringLiteral("ElMentionItemPadding");
    popup->optionFontToken = QStringLiteral("ElMentionItemFontSize");
    popup->optionRadiusToken = QStringLiteral("ElMentionItemRadius");
    popup->emptyFontToken = QStringLiteral("ElMentionItemFontSize");
    popup->paddingTokenName = QStringLiteral("ElMentionPopupPadding");
    popup->widthOverride = qMax(double(width()), scalar(this, QStringLiteral("ElMentionPopupMinWidth")));
    popup->setPlacement(ElOverlayPlacement::BottomStart);
    popup->setOffset(qRound(scalar(this, QStringLiteral("ElMentionPopupOffset"))));
    for (const ElMentionOption& option : filtered) {
        SimpleListPopup::Entry entry;
        entry.text = option.label;
        entry.value = option.value;
        popup->entries.append(entry);
    }
    QPointer<ElMention> self(this);
    popup->onSelect = [self](const SimpleListPopup::Entry& entry) {
        if (!self) {
            return;
        }
        const QString currentText = self->text();
        const int index = currentText.lastIndexOf(QLatin1Char('@'));
        const QString replaced = currentText.left(index) + QLatin1Char('@') + entry.value + QLatin1Char(' ');
        self->setText(replaced);
        if (self->m_editor != nullptr) {
            self->m_editor->setFocus();
        }
    };
    connect(popup, &ElOverlay::closed, this, [this]() { m_popup = nullptr; });
    m_popup = popup;
    popup->showAt(this);
}

void ElMention::onThemeChanged() {
    applyEditorStyle();
    layoutEditor();
}

void ElMention::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    layoutEditor();
}

bool ElMention::eventFilter(QObject* watched, QEvent* event) {
    if (watched == m_editor && event->type() == QEvent::KeyPress) {
        auto* keyEvent = static_cast<QKeyEvent*>(event);
        if (keyEvent->key() == Qt::Key_Escape && m_popup != nullptr) {
            if (auto* overlay = qobject_cast<ElOverlay*>(m_popup.data())) overlay->closeOverlay();
            m_popup = nullptr;
            return true;
        }
    }
    return ElWidget::eventFilter(watched, event);
}

void ElMention::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const double radius = scalar(this, QStringLiteral("ElMentionRadius"));
    const double borderWidth = scalar(this, QStringLiteral("ElMentionBorderWidth"));
    const bool disabled = !isEnabled();
    const ElColor border = disabled ? color(QStringLiteral("DisabledBorder"))
        : (m_hovered ? color(QStringLiteral("PrimaryLight5")) : color(QStringLiteral("Border")));
    paintSurface(painter, rect.adjusted(0.5, 0.5, -0.5, -0.5),
                 color(disabled ? QStringLiteral("DisabledBg") : QStringLiteral("BgBase")),
                 border, borderWidth, radius,
                 disabled ? ElShadow{} : tokenShadow(QStringLiteral("ElInputShadow")), 0.0);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElPathPicker
// ═══════════════════════════════════════════════════════════════════════════
ElPathPicker::ElPathPicker(const QString& pathValue, QWidget* parent)
    : ElWidget(parent), m_buttonText(localeText(QStringLiteral("el.a11y.selectOption"), QStringLiteral("选择"))) {
    m_editor = new QLineEdit(pathValue, this);
    m_editor->installEventFilter(this);
    connect(m_editor, &QLineEdit::textChanged, this, [this](const QString& value) {
        if (m_syncing) return;
        emit pathChanged(value);
    });
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Fixed);
    applyEditorStyle();
}

ElPathPicker::~ElPathPicker() {}

QString ElPathPicker::path() const { return m_editor != nullptr ? m_editor->text() : QString(); }

void ElPathPicker::setPath(const QString& value) {
    if (m_editor == nullptr || m_editor->text() == value) return;
    m_syncing = true;
    const QSignalBlocker blocker(m_editor);
    m_editor->setText(value);
    m_syncing = false;
    emit pathChanged(value);
}

void ElPathPicker::setPlaceholder(const QString& placeholder) {
    m_placeholder = placeholder;
    if (m_editor != nullptr) m_editor->setPlaceholderText(placeholder);
}

QSize ElPathPicker::sizeHint() const {
    return QSize(260, qRound(tokenNumber(QStringLiteral("ElInputHeight") + sizeVariant())));
}

void ElPathPicker::applyEditorStyle() {
    if (m_editor == nullptr) return;
    m_editor->setFont(makeFont(QStringLiteral("ElInputFontSize") + sizeVariant()));
    applyEditorPalette(m_editor, this, !isEnabled());
}

QRectF ElPathPicker::buttonRect() const {
    const double margin = scalar(this, QStringLiteral("ElPathPickerButtonMargin"));
    const double height = tokenNumber(QStringLiteral("ElInputHeight") + sizeVariant());
    const QFont font = makeFont(QStringLiteral("ElInputFontSize") + sizeVariant());
    const double width = qMax(64.0, textWidth(m_buttonText, font) + 24);
    return QRectF(this->width() - margin - width, margin, width, height - margin * 2);
}

void ElPathPicker::layoutEditor() {
    if (m_editor == nullptr) return;
    const ElThickness padding = tokenThickness(QStringLiteral("ElInputPadding") + sizeVariant());
    const QRectF button = buttonRect();
    m_editor->setGeometry(qRound(padding.left), qRound(padding.top),
                          qMax(0, qRound(button.left() - 8 - padding.left)),
                          qMax(0, qRound(height() - padding.top - padding.bottom)));
}

void ElPathPicker::onThemeChanged() {
    applyEditorStyle();
    layoutEditor();
}

void ElPathPicker::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    layoutEditor();
}

bool ElPathPicker::eventFilter(QObject* watched, QEvent* event) {
    if (watched == m_editor && (event->type() == QEvent::FocusIn || event->type() == QEvent::FocusOut)) {
        update();
    }
    return ElWidget::eventFilter(watched, event);
}

void ElPathPicker::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const QString suffix = sizeVariant();
    const double radius = tokenNumber(QStringLiteral("ElInputRadius"));
    const double borderWidth = tokenThickness(QStringLiteral("ElInputBorderWidth")).left;
    const bool disabled = !isEnabled();
    paintSurface(painter, rect.adjusted(0.5, 0.5, -0.5, -0.5),
                 color(disabled ? QStringLiteral("DisabledBg") : QStringLiteral("BgBase")),
                 disabled ? color(QStringLiteral("DisabledBorder"))
                          : (m_hovered ? color(QStringLiteral("PrimaryLight5")) : color(QStringLiteral("Border"))),
                 borderWidth, radius,
                 disabled ? ElShadow{} : tokenShadow(QStringLiteral("ElInputShadow")), 0.0);
    const QRectF button = buttonRect();
    paintBox(painter, button, color(QStringLiteral("FillLight")), color(QStringLiteral("Border")),
             borderWidth, tokenNumber(QStringLiteral("ElCornerRadiusBase")));
    const QFont font = makeFont(QStringLiteral("ElInputFontSize") + suffix);
    drawText(painter, button, m_buttonText, font,
             disabled ? color(QStringLiteral("DisabledText")) : color(QStringLiteral("TextRegular")),
             int(Qt::AlignCenter), true);
    Q_UNUSED(suffix);
}

void ElPathPicker::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && isEnabled() && buttonRect().contains(event->position())) {
        emit browseClicked();
        event->accept();
        return;
    }
    ElWidget::mouseReleaseEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElSearchBox
// ═══════════════════════════════════════════════════════════════════════════
ElSearchBox::ElSearchBox(const QString& textValue, QWidget* parent) : ElInput(textValue, parent) {
    setPrefixIcon(QStringLiteral("search"));
    setClearable(true);
    connect(this, &ElInput::confirmed, this, [this]() { emit search(text()); });
}

void ElSearchBox::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && isEnabled() && prefixRect().contains(event->position())) {
        emit search(text());
        event->accept();
        return;
    }
    ElInput::mouseReleaseEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElModelPicker
// ═══════════════════════════════════════════════════════════════════════════
ElModelPicker::ElModelPicker(const QList<ElModelPickerItem>& models, QWidget* parent)
    : ElWidget(parent), m_models(models) {
    setCursor(Qt::PointingHandCursor);
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Fixed);
}

void ElModelPicker::setModels(const QList<ElModelPickerItem>& models) {
    m_models = models;
    m_currentIndex = m_models.isEmpty() ? -1 : qBound(0, m_currentIndex, m_models.size() - 1);
    update();
}

void ElModelPicker::setCurrentIndex(int index) {
    if (index < 0 || index >= m_models.size() || index == m_currentIndex) return;
    m_currentIndex = index;
    update();
    emit modelChanged(currentModel());
}

QString ElModelPicker::currentModel() const {
    return (m_currentIndex >= 0 && m_currentIndex < m_models.size())
        ? m_models.at(m_currentIndex).name : QString();
}

QSize ElModelPicker::sizeHint() const {
    const ElThickness padding = tokenThickness(QStringLiteral("ElModelPickerPadding"));
    const QFont nameFont = makePixelFont(scalar(this, QStringLiteral("ElModelPickerTextFontSize")));
    const QFont detailFont = makePixelFont(scalar(this, QStringLiteral("ElModelPickerDetailFontSize")));
    const double detailMargin = tokenThickness(QStringLiteral("ElModelPickerDetailMargin")).top;
    const double contentHeight = QFontMetricsF(nameFont).height() + detailMargin
        + QFontMetricsF(detailFont).height();
    const double height = qMax(scalar(this, QStringLiteral("ElModelPickerMinHeight")),
                               padding.top + padding.bottom + contentHeight);
    return QSize(qMax(200, qRound(padding.left + padding.right + 180)), qRound(height));
}

void ElModelPicker::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const double radius = scalar(this, QStringLiteral("ElModelPickerRadius"));
    const double borderWidth = scalar(this, QStringLiteral("ElModelPickerBorderWidth"));
    const ElThickness padding = tokenThickness(QStringLiteral("ElModelPickerPadding"));
    const double highlight = tokenNumber(QStringLiteral("ElHighlightSubtleOpacity"));
    paintSurface(painter, rect.adjusted(0.5, 0.5, -0.5, -0.5), color(QStringLiteral("BgBase")),
                 m_hovered ? color(QStringLiteral("PrimaryLight5")) : color(QStringLiteral("Border")),
                 borderWidth, radius, tokenShadow(QStringLiteral("ElPopupShadow")), highlight);
    const double caret = scalar(this, QStringLiteral("ElModelPickerCaretSize"));
    const double caretMargin = scalar(this, QStringLiteral("ElModelPickerCaretMargin"));
    const QRectF caretRect(rect.right() - padding.right - caret,
                           rect.center().y() - caret / 2.0, caret, caret);
    ElIcons::paint(painter, caretRect, QStringLiteral("arrow-down"), color(QStringLiteral("TextPlaceholder")));
    const QFont nameFont = makePixelFont(scalar(this, QStringLiteral("ElModelPickerTextFontSize")));
    const QFont detailFont = makePixelFont(scalar(this, QStringLiteral("ElModelPickerDetailFontSize")));
    const double right = caretRect.left() - caretMargin;
    if (m_currentIndex >= 0 && m_currentIndex < m_models.size()) {
        const ElModelPickerItem& item = m_models.at(m_currentIndex);
        drawText(painter, QRectF(padding.left, padding.top,
                                 qMax(0.0, right - padding.left),
                                 QFontMetricsF(nameFont).height()),
                 item.name, nameFont, color(QStringLiteral("TextPrimary")),
                 int(Qt::AlignLeft | Qt::AlignVCenter), true);
        const double detailMargin = tokenThickness(QStringLiteral("ElModelPickerDetailMargin")).top;
        drawText(painter, QRectF(padding.left, padding.top + QFontMetricsF(nameFont).height() + detailMargin,
                                 qMax(0.0, right - padding.left),
                                 QFontMetricsF(detailFont).height()),
                 item.meta, detailFont, color(QStringLiteral("TextSecondary")),
                 int(Qt::AlignLeft | Qt::AlignVCenter), true);
    } else {
        drawText(painter, rect.adjusted(padding.left, 0, -padding.right, 0),
                 localeText(QStringLiteral("el.ai.model.placeholder"), QStringLiteral("选择模型")),
                 nameFont, color(QStringLiteral("TextPlaceholder")), int(Qt::AlignLeft | Qt::AlignVCenter));
    }
}

void ElModelPicker::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && isEnabled()) {
        if (!m_popup.isNull()) {
            if (auto* old = qobject_cast<ElOverlay*>(m_popup.data())) old->closeOverlay();
            m_popup = nullptr;
        }
        auto* popup = new SimpleListPopup(this);
        popup->maxHeightToken = QStringLiteral("ElModelPickerPopupMaxHeight");
        popup->itemHeightToken = QStringLiteral("ElModelPickerMinHeight");
        popup->optionPaddingToken = QStringLiteral("ElModelPickerItemPadding");
        popup->optionFontToken = QStringLiteral("ElModelPickerItemNameFontSize");
        popup->optionRadiusToken = QStringLiteral("ElModelPickerItemRadius");
        popup->emptyFontToken = QStringLiteral("ElModelPickerPopupFontSize");
        popup->paddingTokenName = QStringLiteral("ElModelPickerPopupPadding");
        popup->widthOverride = qMax(double(width()),
                                    scalar(this, QStringLiteral("ElModelPickerPopupMinWidth")));
        popup->setPlacement(ElOverlayPlacement::BottomStart);
        popup->setOffset(qRound(scalar(this, QStringLiteral("ElModelPickerPopupOffset"))));
        for (int i = 0; i < m_models.size(); ++i) {
            SimpleListPopup::Entry entry;
            entry.text = m_models.at(i).meta.isEmpty()
                ? m_models.at(i).name
                : QStringLiteral("%1  %2").arg(m_models.at(i).name, m_models.at(i).meta);
            entry.value = QString::number(i);
            entry.selected = i == m_currentIndex;
            popup->entries.append(entry);
        }
        QPointer<ElModelPicker> self(this);
        popup->onSelect = [self](const SimpleListPopup::Entry& entry) {
            if (self) {
                self->setCurrentIndex(entry.value.toInt());
            }
        };
        connect(popup, &ElOverlay::closed, this, [this]() { m_popup = nullptr; update(); });
        m_popup = popup;
        popup->showAt(this);
        event->accept();
        return;
    }
    ElWidget::mouseReleaseEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElPinBox
// ═══════════════════════════════════════════════════════════════════════════
ElPinBox::ElPinBox(const QString& value, int length, QWidget* parent) : ElWidget(parent) {
    m_length = qBound(1, length, 12);
    setFocusPolicy(Qt::StrongFocus);
    setCursor(Qt::IBeamCursor);
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Fixed);
    if (!value.isEmpty()) {
        setValue(value);
    }
}

double ElPinBox::cellWidth() const {
    return tokenNumber(QStringLiteral("ElPinBoxCellWidth%1").arg(sizeVariant()));
}

double ElPinBox::cellHeight() const {
    return tokenNumber(QStringLiteral("ElPinBoxCellHeight%1").arg(sizeVariant()));
}

double ElPinBox::cellGap() const {
    return tokenThickness(QStringLiteral("ElPinBoxCellGap%1").arg(sizeVariant())).right;
}

QString ElPinBox::sanitize(const QString& raw) const {
    QString digits;
    digits.reserve(raw.size());
    for (const QChar ch : raw) {
        if (ch.isDigit()) {
            digits.append(ch);
            if (digits.size() >= m_length) {
                break;
            }
        }
    }
    return digits;
}

void ElPinBox::setLength(int length) {
    const int normalized = qBound(1, length, 12);
    if (normalized == m_length) {
        return;
    }
    m_length = normalized;
    if (m_value.size() > m_length) {
        setValueInternal(m_value.left(m_length), false);
    }
    m_activeIndex = qMin(m_activeIndex, m_length - 1);
    updateGeometry();
    update();
}

void ElPinBox::setValue(const QString& value) {
    setValueInternal(sanitize(value), false);
}

void ElPinBox::setMask(bool mask) {
    m_mask = mask;
    update();
}

void ElPinBox::setValueInternal(const QString& next, bool keepActive) {
    if (next == m_value) {
        if (!keepActive) {
            m_activeIndex = qMin(m_value.size(), m_length - 1);
            update();
        }
        return;
    }
    const QString previous = m_value;
    m_value = next;
    if (!keepActive) {
        m_activeIndex = qMin(m_value.size(), m_length - 1);
    }
    update();
    emit valueChanged(m_value);
    if (m_value.size() == m_length && previous.size() != m_length) {
        emit completed(m_value);
    }
}

void ElPinBox::inputText(const QString& text) {
    if (!isEnabled() || text.isEmpty()) {
        return;
    }
    QString digits;
    for (const QChar ch : text) {
        if (ch.isDigit()) {
            digits.append(ch);
        }
    }
    if (digits.isEmpty()) {
        return;
    }
    QString chars = m_value;
    int position = qMin(m_activeIndex, chars.size());
    for (const QChar ch : digits) {
        if (position >= m_length) {
            break;
        }
        if (position < chars.size()) {
            chars[position] = ch;
        } else {
            chars.append(ch);
        }
        position++;
    }
    const QString next = chars.left(m_length);
    setValueInternal(next, true);
    m_activeIndex = qBound(0, position, m_length - 1);
    update();
}

QSize ElPinBox::sizeHint() const {
    const double width = m_length * cellWidth() + qMax(0, m_length - 1) * cellGap();
    return QSize(qRound(width), qRound(cellHeight()));
}

void ElPinBox::paintContent(QPainter* painter) {
    const double cw = cellWidth();
    const double ch = cellHeight();
    const double gap = cellGap();
    const double top = (height() - ch) / 2.0;
    const double radius = tokenNumber(QStringLiteral("ElPinBoxRadius"));
    const double borderWidth = tokenThickness(QStringLiteral("ElPinBoxBorderWidth")).left;
    const double activeWidth = tokenThickness(QStringLiteral("ElPinBoxActiveBorderWidth")).left;
    const QFont font = makePixelFont(tokenNumber(QStringLiteral("ElPinBoxFontSize%1").arg(sizeVariant())), 500);
    const bool disabled = !isEnabled();
    const bool focused = hasFocus() && !disabled;
    for (int i = 0; i < m_length; ++i) {
        const QRectF cell(i * (cw + gap), top, cw, ch);
        const bool filled = i < m_value.size();
        const bool active = i == m_activeIndex;
        const ElColor bg = disabled ? color(QStringLiteral("DisabledBg")) : color(QStringLiteral("BgBase"));
        ElColor border = color(QStringLiteral("Border"));
        if (disabled) {
            border = color(QStringLiteral("DisabledBorder"));
        } else if (active) {
            border = color(QStringLiteral("Primary"));
        } else if (filled) {
            border = color(QStringLiteral("PrimaryLight5"));
        }
        const ElColor fg = disabled ? color(QStringLiteral("DisabledText")) : color(QStringLiteral("TextPrimary"));
        paintBox(painter, cell, bg, border, (active && focused) ? activeWidth : borderWidth, radius);
        if (filled) {
            const QString display = m_mask ? QStringLiteral("●") : QString(m_value.at(i));
            drawText(painter, cell, display, font, fg, int(Qt::AlignCenter));
        }
    }
}

bool ElPinBox::paste() {
    if (!isEnabled()) {
        return false;
    }
    QClipboard* clipboard = QGuiApplication::clipboard();
    const QString text = clipboard ? clipboard->text() : QString();
    if (text.isEmpty()) {
        return false;
    }
    const QString before = m_value;
    inputText(text);
    return m_value != before;
}

void ElPinBox::keyPressEvent(QKeyEvent* event) {
    if (!isEnabled()) {
        ElWidget::keyPressEvent(event);
        return;
    }
    if (event->key() == Qt::Key_V && (event->modifiers() & Qt::ControlModifier) != 0) {
        if (paste()) {
            event->accept();
            return;
        }
    }
    switch (event->key()) {
    case Qt::Key_Backspace:
        if (!m_value.isEmpty()) {
            const int index = qMin(m_activeIndex, m_value.size() - 1);
            QString next = m_value;
            next.remove(index, 1);
            setValueInternal(next, true);
            m_activeIndex = qBound(0, index, m_length - 1);
            update();
        }
        event->accept();
        return;
    case Qt::Key_Delete:
        if (!m_value.isEmpty()) {
            const int index = qMin(m_activeIndex, m_value.size() - 1);
            QString next = m_value;
            next.remove(index, 1);
            setValueInternal(next, true);
            m_activeIndex = qBound(0, index, m_length - 1);
            update();
        }
        event->accept();
        return;
    case Qt::Key_Left:
        m_activeIndex = qMax(0, m_activeIndex - 1);
        update();
        event->accept();
        return;
    case Qt::Key_Right:
        m_activeIndex = qMin(m_length - 1, m_activeIndex + 1);
        update();
        event->accept();
        return;
    case Qt::Key_Home:
        m_activeIndex = 0;
        update();
        event->accept();
        return;
    case Qt::Key_End:
        m_activeIndex = qMin(m_value.size(), m_length - 1);
        update();
        event->accept();
        return;
    default:
        break;
    }
    const QString text = event->text();
    if (!text.isEmpty()) {
        bool hasDigit = false;
        for (const QChar ch : text) {
            if (ch.isDigit()) {
                hasDigit = true;
                break;
            }
        }
        if (hasDigit) {
            inputText(text);
            event->accept();
            return;
        }
    }
    ElWidget::keyPressEvent(event);
}

void ElPinBox::mousePressEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && isEnabled()) {
        setFocus();
        const double step = cellWidth() + cellGap();
        const int index = step > 0 ? int(event->position().x() / step) : 0;
        m_activeIndex = qBound(0, index, m_length - 1);
        update();
        event->accept();
        return;
    }
    ElWidget::mousePressEvent(event);
}

void ElPinBox::focusInEvent(QFocusEvent* event) {
    ElWidget::focusInEvent(event);
    update();
}

void ElPinBox::focusOutEvent(QFocusEvent* event) {
    ElWidget::focusOutEvent(event);
    update();
}

} // namespace ElPlus
