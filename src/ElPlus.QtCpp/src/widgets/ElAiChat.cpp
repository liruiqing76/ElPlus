#include "ElPlus/ElAi.h"
#include "ElPlus/ElIcons.h"
#include "ElPlus/ElPainting.h"
#include "ElPlus/ElTheme.h"

#include <QEvent>
#include <QFontMetricsF>
#include <QKeyEvent>
#include <QMouseEvent>
#include <QPainter>
#include <QPainterPath>
#include <QResizeEvent>
#include <QTextDocument>
#include <QTextEdit>
#include <QTime>
#include <QWheelEvent>

namespace ElPlus {

namespace {

const ElColor kTransparent(0, 0, 0, 0);

double scalar(const ElWidget* w, const QString& key) {
    const ElTokenValue value = w->token(key);
    return value.kind == ElTokenKind::Number ? value.number
         : value.kind == ElTokenKind::Thickness ? value.thickness.left : 0.0;
}

QString formatNumber(double value) {
    if (value >= 1000000.0) return QString::number(value / 1000000.0, 'f', 1) + QStringLiteral("M");
    if (value >= 1000.0) return QString::number(value / 1000.0, 'f', 1) + QStringLiteral("K");
    return QString::number(qRound(value));
}

ElColor statusDotColor(const ElWidget* w, const QString& status) {
    const QString s = status.toLower();
    if (s == QLatin1String("running") || s == QLatin1String("process")) return w->color(QStringLiteral("Primary"));
    if (s == QLatin1String("success") || s == QLatin1String("done") || s == QLatin1String("finish")
        || s == QLatin1String("completed")) return w->color(QStringLiteral("Success"));
    if (s == QLatin1String("error") || s == QLatin1String("failed")) return w->color(QStringLiteral("Danger"));
    return w->color(QStringLiteral("TextPlaceholder"));
}

} // namespace

// ═══════════════════════════════════════════════════════════════════════════
// ElChatStream
// ═══════════════════════════════════════════════════════════════════════════
ElChatStream::ElChatStream(QWidget* parent) : ElWidget(parent) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Expanding);
}

QString ElChatStream::authorName(const ElChatMessage& message) const {
    if (!message.name.isEmpty()) return message.name;
    const QString role = message.role.toLower();
    if (role == QLatin1String("user")) return localeText(QStringLiteral("el.ai.chat.role.user"), QStringLiteral("用户"));
    if (role == QLatin1String("system")) return localeText(QStringLiteral("el.ai.chat.role.system"), QStringLiteral("系统"));
    if (role == QLatin1String("tool")) return localeText(QStringLiteral("el.ai.chat.role.tool"), QStringLiteral("工具"));
    return localeText(QStringLiteral("el.ai.chat.role.assistant"), QStringLiteral("助手"));
}

int ElChatStream::addMessage(const QString& role, const QString& content, const QString& name,
                             const QString& timestamp, bool streaming) {
    QString normalized = role.toLower();
    if (normalized != QLatin1String("user") && normalized != QLatin1String("assistant")
        && normalized != QLatin1String("system") && normalized != QLatin1String("tool")) {
        normalized = QStringLiteral("assistant");
    }
    const QString stamp = timestamp.isEmpty() ? QTime::currentTime().toString(QStringLiteral("HH:mm")) : timestamp;
    m_messages.append(ElChatMessage(normalized, content, name, stamp, streaming));
    m_atBottom = true;
    const int index = m_messages.size() - 1;
    emit messageAdded(index);
    emit changed();
    update();
    return index;
}

void ElChatStream::setMessages(const QList<ElChatMessage>& messages) {
    m_messages = messages;
    m_scroll = 0;
    m_atBottom = true;
    emit changed();
    update();
}

int ElChatStream::appendChunk(const QString& chunk) {
    if (m_messages.isEmpty()) return addMessage(QStringLiteral("assistant"), chunk, QString(), QString(), true);
    if (!m_messages.last().streaming) {
        return addMessage(QStringLiteral("assistant"), chunk, QString(), QString(), true);
    }
    m_messages.last().content += chunk;
    m_atBottom = true;
    emit changed();
    update();
    return m_messages.size() - 1;
}

void ElChatStream::finishStreaming() {
    for (ElChatMessage& message : m_messages) {
        if (message.streaming) message.streaming = false;
    }
    emit changed();
    update();
}

void ElChatStream::clear() {
    m_messages.clear();
    m_scroll = 0;
    m_atBottom = true;
    emit changed();
    update();
}

QSize ElChatStream::sizeHint() const { return QSize(460, 360); }

QList<ElChatStream::BubbleLayout> ElChatStream::layoutBubbles(double* contentHeight, double* viewHeight) const {
    QList<BubbleLayout> result;
    const ElThickness pad = tokenThickness(QStringLiteral("ElChatStreamPadding"));
    const ElThickness msgMargin = tokenThickness(QStringLiteral("ElChatStreamMessageMargin"));
    const ElThickness authorMargin = tokenThickness(QStringLiteral("ElChatStreamAuthorMargin"));
    const ElThickness bubblePad = tokenThickness(QStringLiteral("ElChatStreamBubblePadding"));
    const double maxBubbleW = qMin(scalar(this, QStringLiteral("ElChatStreamBubbleMaxWidth")),
                                   qMax(120.0, (width() - pad.left - pad.right) * 0.86));
    const QFont authorFont = makePixelFont(scalar(this, QStringLiteral("ElChatStreamAuthorFontSize")));
    const QFont textFont = makeFont(QStringLiteral("ElChatStreamTextFontSize"));
    const QFontMetricsF afm(authorFont), tfm(textFont);
    const double innerW = qMax(60.0, width() - pad.left - pad.right);
    double y = pad.top;
    for (const ElChatMessage& message : m_messages) {
        const QString role = message.role.toLower();
        const bool system = role == QLatin1String("system");
        const bool user = role == QLatin1String("user");
        QString content = message.content;
        if (message.streaming) content += QStringLiteral(" ▍");
        if (system) {
            const double textMaxW = innerW;
            const QFontMetricsF fm(textFont);
            const QSizeF bounds = fm.boundingRect(QRectF(0, 0, textMaxW, 10000), Qt::TextWordWrap, content).size();
            BubbleLayout layout;
            layout.system = true;
            layout.rect = QRectF(pad.left + (innerW - bounds.width()) / 2.0, y, bounds.width(), bounds.height());
            layout.textRect = layout.rect;
            result.append(layout);
            y += bounds.height() + msgMargin.bottom;
            continue;
        }
        const double authorH = afm.height() + authorMargin.bottom;
        const double textMaxW = qMax(40.0, maxBubbleW - bubblePad.left - bubblePad.right);
        const QSizeF bounds = tfm.boundingRect(QRectF(0, 0, textMaxW, 10000), Qt::TextWordWrap, content).size();
        const double bubbleW = qMin(maxBubbleW, qMax(40.0, bounds.width()) + bubblePad.left + bubblePad.right);
        const double bubbleH = bounds.height() + bubblePad.top + bubblePad.bottom;
        BubbleLayout layout;
        layout.user = user;
        const double bubbleX = user ? (width() - pad.right - bubbleW) : pad.left;
        layout.authorRect = QRectF(user ? (bubbleX + qMax(0.0, bubbleW - afm.horizontalAdvance(authorName(message)))) : pad.left,
                                   y, qMax(60.0, afm.horizontalAdvance(authorName(message)) + 2), afm.height());
        layout.rect = QRectF(bubbleX, y + authorH, bubbleW, bubbleH);
        layout.textRect = layout.rect.adjusted(bubblePad.left, bubblePad.top, -bubblePad.right, -bubblePad.bottom);
        result.append(layout);
        y += authorH + bubbleH + msgMargin.bottom;
    }
    if (contentHeight != nullptr) *contentHeight = y;
    if (viewHeight != nullptr) *viewHeight = qMax(0.0, height() - pad.top - pad.bottom);
    return result;
}

void ElChatStream::paintContent(QPainter* painter) {
    const QRectF rect(0, 0, width(), height());
    const double radius = scalar(this, QStringLiteral("ElChatStreamRadius"));
    paintSurface(painter, rect.adjusted(0.5, 0.5, -0.5, -0.5), color(QStringLiteral("BgBase")),
                 color(QStringLiteral("BorderLighter")),
                 tokenThickness(QStringLiteral("ElChatStreamBorderWidth")).left, radius,
                 tokenShadow(QStringLiteral("ElCardShadow")),
                 tokenNumber(QStringLiteral("ElHighlightSubtleOpacity")));
    double contentH = 0, viewH = 0;
    const QList<BubbleLayout> layouts = layoutBubbles(&contentH, &viewH);
    const double maxScroll = qMax(0.0, contentH - height());
    if (m_atBottom) m_scroll = maxScroll;
    m_scroll = qBound(0.0, m_scroll, maxScroll);
    const ElThickness pad = tokenThickness(QStringLiteral("ElChatStreamPadding"));
    const QFont authorFont = makePixelFont(scalar(this, QStringLiteral("ElChatStreamAuthorFontSize")));
    const QFont textFont = makeFont(QStringLiteral("ElChatStreamTextFontSize"));
    const double bubbleRadius = scalar(this, QStringLiteral("ElChatStreamBubbleRadius"));
    const double bubbleBorder = tokenThickness(QStringLiteral("ElChatStreamBubbleBorderWidth")).left;
    painter->save();
    painter->setClipPath(roundedPath(rect.adjusted(pad.left, pad.top, -pad.right, -pad.bottom),
                                     qMax(0.0, radius - 1.0)));
    painter->translate(0, -m_scroll);
    for (int i = 0; i < layouts.size() && i < m_messages.size(); ++i) {
        const BubbleLayout& layout = layouts.at(i);
        const ElChatMessage& message = m_messages.at(i);
        if (layout.system) {
            drawText(painter, layout.rect, message.content, textFont, color(QStringLiteral("TextPlaceholder")),
                     int(Qt::AlignCenter | Qt::TextWordWrap), false);
            continue;
        }
        drawText(painter, layout.authorRect, authorName(message) + QStringLiteral("  ") + message.timestamp,
                 authorFont, color(QStringLiteral("TextSecondary")), int(Qt::AlignLeft | Qt::AlignVCenter), true);
        if (layout.user) {
            paintBox(painter, layout.rect, color(QStringLiteral("Primary")), color(QStringLiteral("Primary")),
                     bubbleBorder, bubbleRadius);
            drawText(painter, layout.textRect, message.content + (message.streaming ? QStringLiteral(" ▍") : QString()),
                     textFont, color(QStringLiteral("White")), int(Qt::AlignLeft | Qt::AlignTop | Qt::TextWordWrap), false);
        } else {
            const bool tool = message.role.toLower() == QLatin1String("tool");
            paintBox(painter, layout.rect,
                     tool ? color(QStringLiteral("FillLighter")) : color(QStringLiteral("FillLight")),
                     color(QStringLiteral("BorderLighter")), bubbleBorder, bubbleRadius);
            drawText(painter, layout.textRect, message.content + (message.streaming ? QStringLiteral(" ▍") : QString()),
                     textFont, color(QStringLiteral("TextPrimary")),
                     int(Qt::AlignLeft | Qt::AlignTop | Qt::TextWordWrap), false);
        }
    }
    painter->restore();
    if (m_messages.isEmpty()) {
        drawText(painter, rect, localeText(QStringLiteral("el.common.noData"), QStringLiteral("无数据")),
                 makePixelFont(tokenNumber(QStringLiteral("ElFontSizeBase"))),
                 color(QStringLiteral("TextPlaceholder")), int(Qt::AlignCenter));
    }
}

void ElChatStream::wheelEvent(QWheelEvent* event) {
    double contentH = 0, viewH = 0;
    layoutBubbles(&contentH, &viewH);
    const double maxScroll = qMax(0.0, contentH - height());
    m_scroll = qBound(0.0, m_scroll - event->angleDelta().y() * 0.5, maxScroll);
    m_atBottom = m_scroll >= maxScroll - 1.0;
    update();
    event->accept();
}

// ═══════════════════════════════════════════════════════════════════════════
// ElPromptComposer
// ═══════════════════════════════════════════════════════════════════════════
ElPromptComposer::ElPromptComposer(const QString& placeholder, QWidget* parent)
    : ElWidget(parent), m_placeholder(placeholder) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Preferred);
    setMouseTracking(true);
    m_models = {QStringLiteral("GPT-4o"), QStringLiteral("Claude 3.5 Sonnet"), QStringLiteral("DeepSeek V3")};
    m_model = m_models.first();
    m_editor = new QTextEdit(this);
    m_editor->setFrameShape(QFrame::NoFrame);
    m_editor->setAcceptRichText(false);
    m_editor->setPlaceholderText(m_placeholder);
    m_editor->installEventFilter(this);
    connect(m_editor, &QTextEdit::textChanged, this, [this]() {
        emit textChanged(m_editor->toPlainText());
        update();
    });
    connect(ElTheme::notifier(), &ElThemeNotifier::changed, this, [this]() { applyEditorStyle(); });
    applyEditorStyle();
    layoutEditor();
}

ElPromptComposer::~ElPromptComposer() = default;

QString ElPromptComposer::text() const { return m_editor->toPlainText(); }
void ElPromptComposer::setText(const QString& text) { m_editor->setPlainText(text); }

void ElPromptComposer::setPlaceholder(const QString& placeholder) {
    m_placeholder = placeholder;
    m_editor->setPlaceholderText(placeholder);
}

void ElPromptComposer::setDisabled(bool disabled) {
    m_disabled = disabled;
    m_editor->setEnabled(!disabled);
    m_editor->setReadOnly(disabled);
    update();
}

void ElPromptComposer::setLoading(bool loading) { m_loading = loading; update(); }

void ElPromptComposer::setModel(const QString& model) {
    if (model.isEmpty()) return;
    m_model = model;
    if (!m_models.contains(model)) m_models.append(model);
    emit modelChanged(m_model);
    update();
}

void ElPromptComposer::setModels(const QStringList& models) {
    if (models.isEmpty()) return;
    m_models = models;
    if (!m_models.contains(m_model)) {
        m_model = m_models.first();
        emit modelChanged(m_model);
    }
    update();
}

void ElPromptComposer::clear() { m_editor->clear(); }

QSize ElPromptComposer::sizeHint() const {
    return QSize(480, qRound(scalar(this, QStringLiteral("ElPromptComposerMinHeight"))));
}

QRectF ElPromptComposer::editorRect() const {
    const ElThickness pad = tokenThickness(QStringLiteral("ElPromptComposerPadding"));
    const ElThickness inputPad = tokenThickness(QStringLiteral("ElPromptComposerInputPadding"));
    const ElThickness footerGap = tokenThickness(QStringLiteral("ElPromptComposerFooterGap"));
    const double minH = scalar(this, QStringLiteral("ElPromptComposerInputMinHeight"));
    const double footerH = scalar(this, QStringLiteral("ElPromptComposerActionHeight"));
    const double top = pad.top + inputPad.top;
    const double bottom = pad.bottom + footerH + footerGap.top + inputPad.bottom;
    return QRectF(pad.left + inputPad.left, top, qMax(0.0, width() - pad.left - pad.right - inputPad.left - inputPad.right),
                  qMax(minH, height() - top - bottom));
}

QRectF ElPromptComposer::footerRect() const {
    const ElThickness pad = tokenThickness(QStringLiteral("ElPromptComposerPadding"));
    const double footerH = scalar(this, QStringLiteral("ElPromptComposerActionHeight"));
    return QRectF(pad.left, height() - pad.bottom - footerH, qMax(0.0, width() - pad.left - pad.right), footerH);
}

QRectF ElPromptComposer::modelButtonRect() const {
    const QRectF footer = footerRect();
    const QFont font = makePixelFont(scalar(this, QStringLiteral("ElPromptComposerActionFontSize")));
    const QFontMetricsF fm(font);
    const double arrow = 12.0;
    const double w = fm.horizontalAdvance(m_model) + arrow + 8 + 20;
    return QRectF(footer.left(), footer.top(), qMin(w, footer.width() * 0.55), footer.height());
}

QRectF ElPromptComposer::actionButtonRect() const {
    const QRectF footer = footerRect();
    const QFont font = makePixelFont(scalar(this, QStringLiteral("ElPromptComposerActionFontSize")));
    const QFontMetricsF fm(font);
    const QString label = m_loading ? localeText(QStringLiteral("el.ai.composer.stop"), QStringLiteral("停止"))
                                    : localeText(QStringLiteral("el.ai.composer.send"), QStringLiteral("发送"));
    const ElThickness aPad = tokenThickness(QStringLiteral("ElPromptComposerActionPadding"));
    const double w = qMax(footer.height(), fm.horizontalAdvance(label) + aPad.left + aPad.right + 16);
    return QRectF(footer.right() - w, footer.top(), w, footer.height());
}

void ElPromptComposer::applyEditorStyle() {
    if (m_editor == nullptr) return;
    const QString bg = color(QStringLiteral("BgBase")).toHex();
    const QString fg = color(QStringLiteral("TextRegular")).toHex();
    const QString sel = color(QStringLiteral("PrimaryLight7")).toHex();
    m_editor->setStyleSheet(QStringLiteral(
        "QTextEdit { background-color: transparent; color: %1; border: none; selection-background-color: %2; }"
        "QTextEdit:focus { border: none; }").arg(fg, sel));
    m_editor->setFont(makeFont(QStringLiteral("ElPromptComposerInputFontSize")));
    Q_UNUSED(bg);
}

void ElPromptComposer::layoutEditor() {
    if (m_editor == nullptr) return;
    m_editor->setGeometry(editorRect().toRect());
}

void ElPromptComposer::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    layoutEditor();
}

void ElPromptComposer::onThemeChanged() { applyEditorStyle(); }

void ElPromptComposer::paintContent(QPainter* painter) {
    const QRectF rect(0, 0, width(), height());
    const double radius = scalar(this, QStringLiteral("ElPromptComposerRadius"));
    paintSurface(painter, rect.adjusted(0.5, 0.5, -0.5, -0.5), color(QStringLiteral("BgBase")),
                 color(QStringLiteral("BorderLighter")),
                 tokenThickness(QStringLiteral("ElPromptComposerBorderWidth")).left, radius,
                 tokenShadow(QStringLiteral("ElInputShadow")),
                 tokenNumber(QStringLiteral("ElHighlightSubtleOpacity")));
    const QRectF footer = footerRect();
    const double actionH = scalar(this, QStringLiteral("ElPromptComposerActionHeight"));
    const QFont small = makePixelFont(scalar(this, QStringLiteral("ElPromptComposerActionFontSize")));
    const QFont footerFont = makePixelFont(scalar(this, QStringLiteral("ElPromptComposerFooterFontSize")));
    const QRectF modelRect = modelButtonRect();
    if (m_hoverControl == 1 && !m_disabled) {
        paintBox(painter, modelRect, color(QStringLiteral("FillLight")), kTransparent, 0,
                 scalar(this, QStringLiteral("ElPromptComposerActionRadius")));
    }
    const QFontMetricsF mfm(small);
    drawText(painter, QRectF(modelRect.left() + 4, modelRect.top(), qMax(0.0, modelRect.width() - 20), actionH),
             m_model, small, m_disabled ? color(QStringLiteral("TextDisabled")) : color(QStringLiteral("TextRegular")),
             int(Qt::AlignLeft | Qt::AlignVCenter), true);
    ElIcons::paint(painter, QRectF(modelRect.right() - 16, modelRect.top() + (actionH - 12) / 2.0, 12, 12),
                   QStringLiteral("arrow-down"), color(QStringLiteral("TextSecondary")));
    const double hintX = modelRect.right() + tokenThickness(QStringLiteral("ElPromptComposerHintMargin")).left;
    const QRectF action = actionButtonRect();
    if (action.left() - hintX > 40) {
        const QString hint = localeText(QStringLiteral("el.ai.composer.hint"),
                                        QStringLiteral("Enter 发送 · Shift+Enter 换行"));
        drawText(painter, QRectF(hintX, footer.top(), qMax(0.0, action.left() - hintX - 8), actionH),
                 hint, footerFont, color(QStringLiteral("TextPlaceholder")),
                 int(Qt::AlignLeft | Qt::AlignVCenter), true);
    }
    const bool enabled = !m_disabled && (m_loading || !m_editor->toPlainText().trimmed().isEmpty());
    const ElColor actionBg = m_loading ? color(QStringLiteral("Warning"))
                           : (enabled ? (m_hoverControl == 2 ? color(QStringLiteral("PrimaryLight3"))
                                                             : color(QStringLiteral("Primary")))
                                      : color(QStringLiteral("BorderLight")));
    paintSurface(painter, action, actionBg, actionBg,
                 tokenThickness(QStringLiteral("ElPromptComposerActionBorderWidth")).left,
                 scalar(this, QStringLiteral("ElPromptComposerActionRadius")), ElShadow{}, 0.0);
    if (m_loading) {
        const double size = 10;
        const QRectF stop(action.center().x() - size / 2.0, action.center().y() - size / 2.0, size, size);
        painter->fillPath(roundedPath(stop, 2), color(QStringLiteral("White")).toQColor());
    } else {
        ElIcons::paint(painter, QRectF(action.center().x() - 7, action.center().y() - 7, 14, 14),
                       QStringLiteral("top"), enabled ? color(QStringLiteral("White")) : color(QStringLiteral("TextPlaceholder")));
    }
    Q_UNUSED(mfm);
}

void ElPromptComposer::mouseMoveEvent(QMouseEvent* event) {
    int hover = 0;
    if (actionButtonRect().contains(event->position())) hover = 2;
    else if (modelButtonRect().contains(event->position())) hover = 1;
    if (hover != m_hoverControl) {
        m_hoverControl = hover;
        setCursor(hover != 0 ? Qt::PointingHandCursor : Qt::ArrowCursor);
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void ElPromptComposer::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        if (actionButtonRect().contains(event->position())) {
            if (m_loading) emit stopClicked();
            else submit();
            event->accept();
            return;
        }
        if (modelButtonRect().contains(event->position()) && !m_disabled && m_models.size() > 1) {
            const int current = m_models.indexOf(m_model);
            m_model = m_models.at((current + 1) % m_models.size());
            emit modelChanged(m_model);
            update();
            event->accept();
            return;
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

void ElPromptComposer::leaveEvent(QEvent* event) {
    if (m_hoverControl != 0) { m_hoverControl = 0; update(); }
    ElWidget::leaveEvent(event);
}

bool ElPromptComposer::eventFilter(QObject* watched, QEvent* event) {
    if (watched == m_editor && event->type() == QEvent::KeyPress) {
        auto* key = static_cast<QKeyEvent*>(event);
        if ((key->key() == Qt::Key_Return || key->key() == Qt::Key_Enter)
            && !(key->modifiers() & Qt::ShiftModifier)) {
            submit();
            return true;
        }
    }
    return ElWidget::eventFilter(watched, event);
}

void ElPromptComposer::submit() {
    if (m_disabled || m_loading) return;
    const QString value = m_editor->toPlainText().trimmed();
    if (value.isEmpty()) return;
    emit submitted(value);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElReasoningTrace
// ═══════════════════════════════════════════════════════════════════════════
ElReasoningTrace::ElReasoningTrace(const QString& title, QWidget* parent)
    : ElWidget(parent), m_title(title.isEmpty() ? localeText(QStringLiteral("el.ai.trace.title"), QStringLiteral("思考过程")) : title) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Preferred);
    setMouseTracking(true);
}

int ElReasoningTrace::addStep(const QString& title, const QString& detail) {
    m_steps.append(ElReasoningStep(title, detail, m_streaming ? QStringLiteral("running") : QStringLiteral("done")));
    updateGeometry();
    update();
    return m_steps.size() - 1;
}

void ElReasoningTrace::clear() { m_steps.clear(); updateGeometry(); update(); }

void ElReasoningTrace::setExpanded(bool expanded) {
    if (m_expanded == expanded) return;
    m_expanded = expanded;
    emit toggled(m_expanded);
    updateGeometry();
    update();
}

void ElReasoningTrace::setStreaming(bool streaming) { m_streaming = streaming; update(); }
void ElReasoningTrace::setTitle(const QString& title) { m_title = title; update(); }
void ElReasoningTrace::toggle() { setExpanded(!m_expanded); }

QRectF ElReasoningTrace::headerRect() const {
    const ElThickness pad = tokenThickness(QStringLiteral("ElReasoningTracePadding"));
    const ElThickness hPad = tokenThickness(QStringLiteral("ElReasoningTraceHeaderPadding"));
    const QFont titleFont = makePixelFont(scalar(this, QStringLiteral("ElReasoningTraceTitleFontSize")),
                                          qRound(scalar(this, QStringLiteral("ElReasoningTraceTitleFontWeight"))));
    const double h = QFontMetricsF(titleFont).height() + hPad.top + hPad.bottom;
    return QRectF(pad.left, pad.top, qMax(0.0, width() - pad.left - pad.right), h);
}

double ElReasoningTrace::contentHeight(double width) const {
    const ElThickness pad = tokenThickness(QStringLiteral("ElReasoningTracePadding"));
    const ElThickness hPad = tokenThickness(QStringLiteral("ElReasoningTraceHeaderPadding"));
    const QFont titleFont = makePixelFont(scalar(this, QStringLiteral("ElReasoningTraceTitleFontSize")));
    double h = pad.top + pad.bottom + QFontMetricsF(titleFont).height() + hPad.top + hPad.bottom;
    if (!m_expanded) return h;
    const ElThickness body = tokenThickness(QStringLiteral("ElReasoningTraceBodyMargin"));
    const ElThickness stepMargin = tokenThickness(QStringLiteral("ElReasoningTraceStepMargin"));
    const ElThickness detailGap = tokenThickness(QStringLiteral("ElReasoningTraceStepDetailGap"));
    const QFont stepTitleFont = makePixelFont(scalar(this, QStringLiteral("ElReasoningTraceStepTitleFontSize")));
    const QFont detailFont = makePixelFont(scalar(this, QStringLiteral("ElReasoningTraceStepDetailFontSize")));
    const double dot = scalar(this, QStringLiteral("ElReasoningTraceStepDotSize"));
    const double innerW = qMax(60.0, width - pad.left - pad.right - body.left - body.right
                                   - dot - tokenThickness(QStringLiteral("ElReasoningTraceStepDotMargin")).right);
    h += body.top;
    for (const ElReasoningStep& step : m_steps) {
        double stepH = qMax(dot, QFontMetricsF(stepTitleFont).height());
        if (!step.detail.isEmpty()) {
            const double detailH = QFontMetricsF(detailFont).boundingRect(QRectF(0, 0, innerW, 10000),
                                                                         Qt::TextWordWrap, step.detail).height();
            stepH += detailGap.top + detailH;
        }
        h += stepH + stepMargin.bottom;
    }
    h += body.bottom;
    return h;
}

QSize ElReasoningTrace::sizeHint() const {
    return QSize(460, qRound(contentHeight(460)));
}

void ElReasoningTrace::paintContent(QPainter* painter) {
    const QRectF rect(0, 0, width(), height());
    const double radius = scalar(this, QStringLiteral("ElReasoningTraceRadius"));
    paintSurface(painter, rect.adjusted(0.5, 0.5, -0.5, -0.5), color(QStringLiteral("BgBase")),
                 color(QStringLiteral("BorderLighter")),
                 tokenThickness(QStringLiteral("ElReasoningTraceBorderWidth")).left, radius,
                 tokenShadow(QStringLiteral("ElCardShadow")),
                 tokenNumber(QStringLiteral("ElHighlightSubtleOpacity")));
    const QRectF header = headerRect();
    paintBox(painter, header, m_hoverHeader ? color(QStringLiteral("FillLighter")) : color(QStringLiteral("FillLight")),
             kTransparent, 0, scalar(this, QStringLiteral("ElReasoningTraceHeaderRadius")));
    const ElThickness hPad = tokenThickness(QStringLiteral("ElReasoningTraceHeaderPadding"));
    const double arrow = scalar(this, QStringLiteral("ElReasoningTraceArrowSize"));
    ElIcons::paint(painter, QRectF(header.left() + hPad.left, header.center().y() - arrow / 2.0, arrow, arrow),
                   m_expanded ? QStringLiteral("arrow-down") : QStringLiteral("arrow-right"),
                   color(QStringLiteral("TextSecondary")));
    const QFont titleFont = makePixelFont(scalar(this, QStringLiteral("ElReasoningTraceTitleFontSize")),
                                          qRound(scalar(this, QStringLiteral("ElReasoningTraceTitleFontWeight"))));
    const double titleX = header.left() + hPad.left + arrow + tokenThickness(QStringLiteral("ElReasoningTraceTitleGap")).left;
    const QFont summaryFont = makePixelFont(scalar(this, QStringLiteral("ElReasoningTraceSummaryFontSize")));
    const QString summary = m_streaming
        ? localeText(QStringLiteral("el.ai.trace.thinking"), QStringLiteral("思考中…"))
        : QStringLiteral("%1 %2").arg(m_steps.size()).arg(localeText(QStringLiteral("el.ai.trace.steps"), QStringLiteral("步")));
    const double summaryW = QFontMetricsF(summaryFont).horizontalAdvance(summary) + 14;
    drawText(painter, QRectF(titleX, header.top(), qMax(0.0, header.width() - (titleX - header.left()) - summaryW - hPad.right),
                             header.height()), m_title, titleFont, color(QStringLiteral("TextPrimary")),
             int(Qt::AlignLeft | Qt::AlignVCenter), true);
    if (m_streaming) {
        const double dot = scalar(this, QStringLiteral("ElReasoningTraceRunningDotSize"));
        const ElThickness dm = tokenThickness(QStringLiteral("ElReasoningTraceRunningDotMargin"));
        paintBox(painter, QRectF(header.right() - hPad.right - summaryW + dm.left,
                                 header.center().y() - dot / 2.0, dot, dot),
                 color(QStringLiteral("Primary")), kTransparent, 0, dot / 2.0);
        drawText(painter, QRectF(header.right() - hPad.right - summaryW + dm.left + dot + dm.right, header.top(),
                                 summaryW, header.height()), summary, summaryFont, color(QStringLiteral("Primary")),
                 int(Qt::AlignLeft | Qt::AlignVCenter), true);
    } else {
        drawText(painter, QRectF(header.right() - hPad.right - summaryW, header.top(), summaryW, header.height()),
                 summary, summaryFont, color(QStringLiteral("TextPlaceholder")),
                 int(Qt::AlignRight | Qt::AlignVCenter), true);
    }
    if (!m_expanded) return;
    const ElThickness pad = tokenThickness(QStringLiteral("ElReasoningTracePadding"));
    const ElThickness body = tokenThickness(QStringLiteral("ElReasoningTraceBodyMargin"));
    const ElThickness stepMargin = tokenThickness(QStringLiteral("ElReasoningTraceStepMargin"));
    const ElThickness detailGap = tokenThickness(QStringLiteral("ElReasoningTraceStepDetailGap"));
    const ElThickness dotMargin = tokenThickness(QStringLiteral("ElReasoningTraceStepDotMargin"));
    const double dot = scalar(this, QStringLiteral("ElReasoningTraceStepDotSize"));
    const double dotBorder = tokenThickness(QStringLiteral("ElReasoningTraceStepDotBorderWidth")).left;
    const QFont stepTitleFont = makePixelFont(scalar(this, QStringLiteral("ElReasoningTraceStepTitleFontSize")));
    const QFont detailFont = makePixelFont(scalar(this, QStringLiteral("ElReasoningTraceStepDetailFontSize")));
    const QFont statusFont = makePixelFont(scalar(this, QStringLiteral("ElReasoningTraceStepStatusFontSize")));
    const QFontMetricsF tfm(stepTitleFont);
    double y = header.bottom() + body.top;
    const double innerLeft = pad.left + body.left;
    const double textX = innerLeft + dot + dotMargin.right;
    const double textW = qMax(40.0, width() - pad.right - body.right - textX);
    for (int i = 0; i < m_steps.size(); ++i) {
        const ElReasoningStep& step = m_steps.at(i);
        const QPointF dotCenter(innerLeft + dot / 2.0, y + tfm.height() / 2.0);
        if (i < m_steps.size() - 1) {
            const double nextY = y + qMax(dot, tfm.height()) + stepMargin.bottom;
            const double lineX = dotCenter.x() - dotBorder / 2.0;
            painter->fillRect(QRectF(lineX, dotCenter.y() + dot / 2.0, qMax(1.0, dotBorder),
                                     qMax(0.0, nextY + tfm.height() / 2.0 - (dotCenter.y() + dot / 2.0))),
                              color(QStringLiteral("BorderLighter")).toQColor());
        }
        const ElColor dotCol = statusDotColor(this, step.status);
        const QString status = step.status.toLower();
        const bool filled = status == QLatin1String("done") || status == QLatin1String("success")
                         || status == QLatin1String("running") || status == QLatin1String("error")
                         || status == QLatin1String("failed");
        paintBox(painter, QRectF(dotCenter.x() - dot / 2.0, dotCenter.y() - dot / 2.0, dot, dot),
                 filled ? dotCol : color(QStringLiteral("BgBase")), dotCol, dotBorder, dot / 2.0);
        drawText(painter, QRectF(textX, y, qMax(0.0, textW - 120), tfm.height()), step.title, stepTitleFont,
                 color(QStringLiteral("TextPrimary")), int(Qt::AlignLeft | Qt::AlignVCenter), true);
        double statusRight = width() - pad.right - body.right;
        if (step.durationMs >= 0) {
            const QString duration = QStringLiteral("%1s").arg(step.durationMs / 1000.0, 0, 'f', 2);
            const double durW = QFontMetricsF(statusFont).horizontalAdvance(duration);
            drawText(painter, QRectF(statusRight - durW, y, durW, tfm.height()), duration, statusFont,
                     color(QStringLiteral("TextPlaceholder")), int(Qt::AlignRight | Qt::AlignVCenter));
            statusRight -= durW + tokenThickness(QStringLiteral("ElReasoningTraceStepDurationGap")).left;
        }
        const QString statusText = status == QLatin1String("running") ? localeText(QStringLiteral("el.ai.step.running"), QStringLiteral("进行中"))
                                  : status == QLatin1String("done") || status == QLatin1String("success") ? localeText(QStringLiteral("el.ai.step.success"), QStringLiteral("已完成"))
                                  : status == QLatin1String("error") || status == QLatin1String("failed") ? localeText(QStringLiteral("el.ai.step.error"), QStringLiteral("失败"))
                                  : localeText(QStringLiteral("el.ai.step.pending"), QStringLiteral("等待中"));
        const double stW = QFontMetricsF(statusFont).horizontalAdvance(statusText);
        drawText(painter, QRectF(statusRight - stW, y, stW, tfm.height()), statusText, statusFont,
                 status == QLatin1String("pending") ? color(QStringLiteral("TextPlaceholder")) : dotCol,
                 int(Qt::AlignRight | Qt::AlignVCenter));
        double stepH = tfm.height();
        if (!step.detail.isEmpty()) {
            const double detailH = QFontMetricsF(detailFont).boundingRect(QRectF(0, 0, textW, 10000),
                                                                         Qt::TextWordWrap, step.detail).height();
            drawText(painter, QRectF(textX, y + tfm.height() + detailGap.top, textW, detailH), step.detail,
                     detailFont, color(QStringLiteral("TextSecondary")),
                     int(Qt::AlignLeft | Qt::AlignTop | Qt::TextWordWrap), false);
            stepH += detailGap.top + detailH;
        }
        y += qMax(dot, stepH) + stepMargin.bottom;
    }
}

void ElReasoningTrace::mouseMoveEvent(QMouseEvent* event) {
    const bool hover = headerRect().contains(event->position());
    if (hover != m_hoverHeader) {
        m_hoverHeader = hover;
        setCursor(hover ? Qt::PointingHandCursor : Qt::ArrowCursor);
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void ElReasoningTrace::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && headerRect().contains(event->position())) {
        toggle();
        event->accept();
        return;
    }
    ElWidget::mouseReleaseEvent(event);
}

void ElReasoningTrace::leaveEvent(QEvent* event) {
    if (m_hoverHeader) { m_hoverHeader = false; update(); }
    ElWidget::leaveEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElToolCallCard
// ═══════════════════════════════════════════════════════════════════════════
ElToolCallCard::ElToolCallCard(const QString& name, QWidget* parent)
    : ElWidget(parent), m_name(name) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Preferred);
    setMouseTracking(true);
}

void ElToolCallCard::setName(const QString& name) { m_name = name; update(); }
void ElToolCallCard::setArguments(const QString& arguments) { m_arguments = arguments; updateGeometry(); update(); }
void ElToolCallCard::setResult(const QString& result, const QString& status) {
    m_result = result;
    m_status = status;
    updateGeometry();
    update();
}
void ElToolCallCard::setStatus(const QString& status) { m_status = status; update(); }
void ElToolCallCard::setExpanded(bool expanded) {
    if (m_expanded == expanded) return;
    m_expanded = expanded;
    emit toggled(m_expanded);
    updateGeometry();
    update();
}
void ElToolCallCard::toggle() { setExpanded(!m_expanded); }

QString ElToolCallCard::statusDisplay() const {
    const QString s = m_status.toLower();
    if (s == QLatin1String("running")) return localeText(QStringLiteral("el.ai.step.running"), QStringLiteral("运行中"));
    if (s == QLatin1String("error") || s == QLatin1String("failed")) return localeText(QStringLiteral("el.ai.step.error"), QStringLiteral("失败"));
    if (s == QLatin1String("success") || s == QLatin1String("done")) return localeText(QStringLiteral("el.ai.tool.success"), QStringLiteral("成功"));
    return m_status;
}

double ElToolCallCard::contentHeight(double width) const {
    const ElThickness cardPad = tokenThickness(QStringLiteral("ElToolCallCardCardPadding"));
    const ElThickness hPad = tokenThickness(QStringLiteral("ElToolCallCardHeaderPadding"));
    const QFont nameFont = makePixelFont(scalar(this, QStringLiteral("ElToolCallCardNameFontSize")),
                                         qRound(scalar(this, QStringLiteral("ElToolCallCardNameFontWeight"))));
    double h = cardPad.top + cardPad.bottom + QFontMetricsF(nameFont).height() + hPad.top + hPad.bottom;
    if (!m_expanded) return h;
    const ElThickness body = tokenThickness(QStringLiteral("ElToolCallCardBodyMargin"));
    const ElThickness sectionMargin = tokenThickness(QStringLiteral("ElToolCallCardSectionMargin"));
    const ElThickness labelMargin = tokenThickness(QStringLiteral("ElToolCallCardLabelMargin"));
    const ElThickness codePad = tokenThickness(QStringLiteral("ElToolCallCardCodePadding"));
    const QFont labelFont = makePixelFont(scalar(this, QStringLiteral("ElToolCallCardLabelFontSize")));
    const QFont codeFont = makePixelFont(scalar(this, QStringLiteral("ElToolCallCardCodeFontSize")));
    const double innerW = qMax(80.0, width - cardPad.left - cardPad.right - hPad.left - hPad.right
                                    - body.left - body.right - codePad.left - codePad.right);
    h += body.top;
    auto sectionHeight = [&](const QString& text) {
        if (text.isEmpty()) return 0.0;
        const double codeH = QFontMetricsF(codeFont).boundingRect(QRectF(0, 0, innerW, 10000), Qt::TextWordWrap, text).height()
                           + codePad.top + codePad.bottom;
        return QFontMetricsF(labelFont).height() + labelMargin.bottom + codeH + sectionMargin.bottom;
    };
    h += sectionHeight(m_arguments);
    h += sectionHeight(m_result);
    h += body.bottom;
    return h;
}

QSize ElToolCallCard::sizeHint() const {
    return QSize(440, qRound(contentHeight(440)));
}

void ElToolCallCard::paintContent(QPainter* painter) {
    const QRectF rect(0, 0, width(), height());
    const double radius = scalar(this, QStringLiteral("ElToolCallCardRadius"));
    const double borderW = tokenThickness(QStringLiteral("ElToolCallCardBorderWidth")).left;
    paintSurface(painter, rect.adjusted(0.5, 0.5, -0.5, -0.5), color(QStringLiteral("BgBase")),
                 color(QStringLiteral("BorderLighter")), borderW, radius,
                 tokenShadow(QStringLiteral("ElCardShadow")),
                 tokenNumber(QStringLiteral("ElHighlightSubtleOpacity")));
    const ElThickness cardPad = tokenThickness(QStringLiteral("ElToolCallCardCardPadding"));
    const ElThickness hPad = tokenThickness(QStringLiteral("ElToolCallCardHeaderPadding"));
    const QFont nameFont = makePixelFont(scalar(this, QStringLiteral("ElToolCallCardNameFontSize")),
                                         qRound(scalar(this, QStringLiteral("ElToolCallCardNameFontWeight"))));
    const double headerH = QFontMetricsF(nameFont).height() + hPad.top + hPad.bottom;
    const QRectF header(cardPad.left, cardPad.top, qMax(0.0, width() - cardPad.left - cardPad.right), headerH);
    paintBox(painter, header, m_hoverHeader ? color(QStringLiteral("FillLight")) : color(QStringLiteral("FillLighter")),
             kTransparent, 0, scalar(this, QStringLiteral("ElToolCallCardHeaderRadius")));
    const double dot = scalar(this, QStringLiteral("ElToolCallCardStatusDotSize"));
    const ElColor dotCol = statusDotColor(this, m_status);
    const double dotX = header.left() + hPad.left;
    paintBox(painter, QRectF(dotX, header.center().y() - dot / 2.0, dot, dot), dotCol, kTransparent, 0, dot / 2.0);
    const double nameX = dotX + dot + tokenThickness(QStringLiteral("ElToolCallCardNameGap")).left;
    const double arrow = scalar(this, QStringLiteral("ElToolCallCardArrowSize"));
    const double arrowX = header.right() - hPad.right - arrow;
    const QFont small = makePixelFont(scalar(this, QStringLiteral("ElToolCallCardStatusFontSize")));
    const QString durText = m_durationMs >= 0 ? QStringLiteral("%1 ms").arg(m_durationMs) : QString();
    double rightReserve = arrow + 8;
    if (!durText.isEmpty()) {
        const double dw = QFontMetricsF(small).horizontalAdvance(durText);
        drawText(painter, QRectF(arrowX - dw - tokenThickness(QStringLiteral("ElToolCallCardDurationGap")).left, header.top(),
                                 dw, header.height()), durText, small, color(QStringLiteral("TextPlaceholder")),
                 int(Qt::AlignRight | Qt::AlignVCenter));
        rightReserve += dw + tokenThickness(QStringLiteral("ElToolCallCardDurationGap")).left;
    }
    const QString statusText = statusDisplay();
    const double sw = QFontMetricsF(small).horizontalAdvance(statusText);
    const double statusX = arrowX - rightReserve - sw;
    drawText(painter, QRectF(statusX, header.top(), sw, header.height()), statusText, small, dotCol,
             int(Qt::AlignRight | Qt::AlignVCenter));
    const double statusReserve = sw + tokenThickness(QStringLiteral("ElToolCallCardStatusGap")).left + rightReserve;
    const QFont nameFont2 = nameFont;
    const QFontMetricsF nfm(nameFont2);
    drawText(painter, QRectF(nameX, header.top(), qMax(0.0, arrowX - rightReserve - sw - 8 - nameX), header.height()),
             m_name, nameFont2, color(QStringLiteral("TextPrimary")),
             int(Qt::AlignLeft | Qt::AlignVCenter), true);
    ElIcons::paint(painter, QRectF(arrowX, header.center().y() - arrow / 2.0, arrow, arrow),
                   m_expanded ? QStringLiteral("arrow-down") : QStringLiteral("arrow-right"),
                   color(QStringLiteral("TextSecondary")));
    if (!m_expanded) return;
    const ElThickness body = tokenThickness(QStringLiteral("ElToolCallCardBodyMargin"));
    const ElThickness sectionMargin = tokenThickness(QStringLiteral("ElToolCallCardSectionMargin"));
    const ElThickness labelMargin = tokenThickness(QStringLiteral("ElToolCallCardLabelMargin"));
    const ElThickness codePad = tokenThickness(QStringLiteral("ElToolCallCardCodePadding"));
    const QFont labelFont = makePixelFont(scalar(this, QStringLiteral("ElToolCallCardLabelFontSize")));
    const QFont codeFont = makePixelFont(scalar(this, QStringLiteral("ElToolCallCardCodeFontSize")));
    const double radiusCode = scalar(this, QStringLiteral("ElToolCallCardCodeRadius"));
    const double bodyLeft = cardPad.left + hPad.left + body.left;
    const double bodyW = qMax(60.0, width() - cardPad.right - hPad.right - body.right - bodyLeft);
    double y = header.bottom() + body.top;
    auto drawSection = [&](const QString& label, const QString& text, const ElColor& textColor) {
        if (text.isEmpty()) return;
        const double labelH = QFontMetricsF(labelFont).height();
        drawText(painter, QRectF(bodyLeft, y, bodyW, labelH), label, labelFont,
                 color(QStringLiteral("TextPlaceholder")), int(Qt::AlignLeft | Qt::AlignVCenter));
        y += labelH + labelMargin.bottom;
        const double textW = qMax(40.0, bodyW - codePad.left - codePad.right);
        const double codeH = QFontMetricsF(codeFont).boundingRect(QRectF(0, 0, textW, 10000), Qt::TextWordWrap, text).height()
                           + codePad.top + codePad.bottom;
        const QRectF codeRect(bodyLeft, y, bodyW, codeH);
        paintBox(painter, codeRect, color(QStringLiteral("FillLighter")), color(QStringLiteral("BorderLighter")),
                 borderW, radiusCode);
        drawText(painter, codeRect.adjusted(codePad.left, codePad.top, -codePad.right, -codePad.bottom),
                 text, codeFont, textColor, int(Qt::AlignLeft | Qt::AlignTop | Qt::TextWordWrap), false);
        y += codeH + sectionMargin.bottom;
    };
    drawSection(localeText(QStringLiteral("el.common.arguments"), QStringLiteral("参数")), m_arguments,
                color(QStringLiteral("TextRegular")));
    const bool error = m_status.compare(QLatin1String("Error"), Qt::CaseInsensitive) == 0
                    || m_status.compare(QLatin1String("Failed"), Qt::CaseInsensitive) == 0;
    drawSection(localeText(QStringLiteral("el.common.result"), QStringLiteral("结果")), m_result,
                error ? color(QStringLiteral("Danger")) : color(QStringLiteral("TextRegular")));
    Q_UNUSED(statusReserve); Q_UNUSED(nfm);
}

void ElToolCallCard::mouseMoveEvent(QMouseEvent* event) {
    const ElThickness cardPad = tokenThickness(QStringLiteral("ElToolCallCardCardPadding"));
    const ElThickness hPad = tokenThickness(QStringLiteral("ElToolCallCardHeaderPadding"));
    const double headerH = QFontMetricsF(makePixelFont(scalar(this, QStringLiteral("ElToolCallCardNameFontSize")))).height()
                         + hPad.top + hPad.bottom;
    const bool hover = QRectF(cardPad.left, cardPad.top, width() - cardPad.left - cardPad.right, headerH)
                           .contains(event->position());
    if (hover != m_hoverHeader) {
        m_hoverHeader = hover;
        setCursor(hover ? Qt::PointingHandCursor : Qt::ArrowCursor);
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void ElToolCallCard::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && m_hoverHeader) {
        toggle();
        event->accept();
        return;
    }
    ElWidget::mouseReleaseEvent(event);
}

void ElToolCallCard::leaveEvent(QEvent* event) {
    if (m_hoverHeader) { m_hoverHeader = false; update(); }
    ElWidget::leaveEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElContextMeter
// ═══════════════════════════════════════════════════════════════════════════
ElContextMeter::ElContextMeter(double used, double limit, QWidget* parent)
    : ElWidget(parent), m_used(qMax(0.0, used)), m_limit(qMax(1.0, limit)) {
    setSizePolicy(QSizePolicy::Preferred, QSizePolicy::Fixed);
}

void ElContextMeter::setUsed(double used) { m_used = qMax(0.0, used); update(); }
void ElContextMeter::setLimit(double limit) { m_limit = qMax(1.0, limit); update(); }
double ElContextMeter::ratio() const { return qBound(0.0, m_used / m_limit, 1.0); }
void ElContextMeter::setRatio(double ratio) { m_used = m_limit * qBound(0.0, ratio, 1.0); update(); }

QSize ElContextMeter::sizeHint() const {
    const ElThickness pad = tokenThickness(QStringLiteral("ElContextMeterPadding"));
    const double barH = scalar(this, QStringLiteral("ElContextMeterBarHeight"));
    const double barMargin = tokenThickness(QStringLiteral("ElContextMeterBarMargin")).top;
    const double textH = m_showText ? qMax(scalar(this, QStringLiteral("ElContextMeterTitleFontSize")),
                                           scalar(this, QStringLiteral("ElContextMeterPercentFontSize"))) * 1.4 : 0.0;
    return QSize(320, qRound(pad.top + pad.bottom + textH + (m_showText ? barMargin : 0.0) + barH));
}

void ElContextMeter::paintContent(QPainter* painter) {
    const QRectF rect(0, 0, width(), height());
    const double radius = scalar(this, QStringLiteral("ElContextMeterRadius"));
    paintSurface(painter, rect.adjusted(0.5, 0.5, -0.5, -0.5), color(QStringLiteral("BgBase")),
                 color(QStringLiteral("BorderLighter")),
                 tokenThickness(QStringLiteral("ElContextMeterBorderWidth")).left, radius,
                 tokenShadow(QStringLiteral("ElCardShadow")),
                 tokenNumber(QStringLiteral("ElHighlightSubtleOpacity")));
    const ElThickness pad = tokenThickness(QStringLiteral("ElContextMeterPadding"));
    const double r = ratio();
    const ElColor accent = r >= m_dangerRatio ? color(QStringLiteral("Danger"))
                         : r >= m_warningRatio ? color(QStringLiteral("Warning")) : color(QStringLiteral("Primary"));
    const double innerW = qMax(0.0, width() - pad.left - pad.right);
    double y = pad.top;
    if (m_showText) {
        const QFont titleFont = makePixelFont(scalar(this, QStringLiteral("ElContextMeterTitleFontSize")),
                                              qRound(scalar(this, QStringLiteral("ElContextMeterTitleFontWeight"))));
        const QFont valueFont = makePixelFont(scalar(this, QStringLiteral("ElContextMeterValueFontSize")));
        const QFont pctFont = makePixelFont(scalar(this, QStringLiteral("ElContextMeterPercentFontSize")),
                                            qRound(scalar(this, QStringLiteral("ElContextMeterPercentFontWeight"))));
        const double rowH = qMax(QFontMetricsF(titleFont).height(), QFontMetricsF(pctFont).height());
        drawText(painter, QRectF(pad.left, y, innerW * 0.5, rowH),
                 localeText(QStringLiteral("el.ai.context.title"), QStringLiteral("上下文用量")),
                 titleFont, color(QStringLiteral("TextPrimary")), int(Qt::AlignLeft | Qt::AlignVCenter), true);
        const QString pct = QString::number(qRound(r * 100.0)) + QStringLiteral("%");
        const double pctW = QFontMetricsF(pctFont).horizontalAdvance(pct);
        drawText(painter, QRectF(width() - pad.right - pctW, y, pctW, rowH), pct, pctFont, accent,
                 int(Qt::AlignRight | Qt::AlignVCenter));
        const QString valueText = formatNumber(m_used) + QStringLiteral(" / ") + formatNumber(m_limit);
        const double valW = qMin(QFontMetricsF(valueFont).horizontalAdvance(valueText),
                                 qMax(0.0, innerW - pctW - tokenThickness(QStringLiteral("ElContextMeterPercentGap")).left));
        drawText(painter, QRectF(width() - pad.right - pctW - tokenThickness(QStringLiteral("ElContextMeterPercentGap")).left - valW,
                                 y, valW, rowH), valueText, valueFont, color(QStringLiteral("TextSecondary")),
                 int(Qt::AlignRight | Qt::AlignVCenter), true);
        y += rowH + tokenThickness(QStringLiteral("ElContextMeterBarMargin")).top;
    }
    const double barH = scalar(this, QStringLiteral("ElContextMeterBarHeight"));
    const double barRadius = scalar(this, QStringLiteral("ElContextMeterBarRadius"));
    const QRectF track(pad.left, y, innerW, barH);
    paintBox(painter, track, color(QStringLiteral("FillLight")), kTransparent, 0, barRadius);
    if (r > 0) {
        const QRectF fillRect(track.left(), track.top(), qMax(barH * 0.6, innerW * r), barH);
        paintBox(painter, fillRect, accent, kTransparent, 0, barRadius);
    }
}

// ═══════════════════════════════════════════════════════════════════════════
// ElSuggestionChips
// ═══════════════════════════════════════════════════════════════════════════
ElSuggestionChips::ElSuggestionChips(const QString& title, QWidget* parent)
    : ElWidget(parent), m_title(title) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Preferred);
    setMouseTracking(true);
}

void ElSuggestionChips::setSuggestions(const QStringList& labels) {
    m_suggestions.clear();
    for (const QString& label : labels) m_suggestions.append({label, label});
    updateGeometry();
    update();
}

void ElSuggestionChips::setSuggestions(const QList<QPair<QString, QString>>& suggestions) {
    m_suggestions = suggestions;
    updateGeometry();
    update();
}

void ElSuggestionChips::addSuggestion(const QString& label, const QString& value) {
    m_suggestions.append({label, value.isEmpty() ? label : value});
    updateGeometry();
    update();
}

void ElSuggestionChips::setTitle(const QString& title) { m_title = title; updateGeometry(); update(); }
void ElSuggestionChips::setWrap(bool wrap) { m_wrap = wrap; updateGeometry(); update(); }
void ElSuggestionChips::clear() { m_suggestions.clear(); updateGeometry(); update(); }

double ElSuggestionChips::layoutChips(QList<Chip>* out, double width) const {
    const ElThickness pad = tokenThickness(QStringLiteral("ElSuggestionChipsPadding"));
    const ElThickness headerMargin = tokenThickness(QStringLiteral("ElSuggestionChipsHeaderMargin"));
    const ElThickness itemMargin = tokenThickness(QStringLiteral("ElSuggestionChipsItemMargin"));
    const ElThickness chipPad = tokenThickness(QStringLiteral("ElSuggestionChipsChipPadding"));
    const QFont headerFont = makePixelFont(scalar(this, QStringLiteral("ElSuggestionChipsHeaderFontSize")),
                                           qRound(scalar(this, QStringLiteral("ElSuggestionChipsHeaderFontWeight"))));
    const QFont chipFont = makePixelFont(scalar(this, QStringLiteral("ElSuggestionChipsChipFontSize")));
    const QFontMetricsF cfm(chipFont);
    const double chipH = scalar(this, QStringLiteral("ElSuggestionChipsChipHeight"));
    double y = pad.top;
    if (!m_title.isEmpty()) y += QFontMetricsF(headerFont).height() + headerMargin.bottom;
    double x = pad.left;
    bool any = false;
    for (const auto& item : m_suggestions) {
        const double w = cfm.horizontalAdvance(item.first) + chipPad.left + chipPad.right + 8;
        if (m_wrap && any && x + w > width - pad.right) {
            x = pad.left;
            y += chipH + itemMargin.bottom;
        }
        if (!m_wrap && any && x + w > width - pad.right) break;
        Chip chip;
        chip.label = item.first;
        chip.value = item.second;
        chip.rect = QRectF(x, y, w, chipH);
        if (out != nullptr) out->append(chip);
        x += w + itemMargin.left;
        any = true;
    }
    if (any) y += chipH;
    return y + pad.bottom;
}

int ElSuggestionChips::chipAt(const QPointF& pos) const {
    const QList<Chip> chips = m_lastLayout;
    for (int i = 0; i < chips.size(); ++i) {
        if (chips.at(i).rect.contains(pos)) return i;
    }
    return -1;
}

QSize ElSuggestionChips::sizeHint() const {
    QList<Chip> chips;
    const double h = layoutChips(&chips, 380.0);
    return QSize(380, qRound(h));
}

void ElSuggestionChips::paintContent(QPainter* painter) {
    const ElThickness pad = tokenThickness(QStringLiteral("ElSuggestionChipsPadding"));
    const ElThickness headerMargin = tokenThickness(QStringLiteral("ElSuggestionChipsHeaderMargin"));
    const ElThickness chipPad = tokenThickness(QStringLiteral("ElSuggestionChipsChipPadding"));
    const QFont headerFont = makePixelFont(scalar(this, QStringLiteral("ElSuggestionChipsHeaderFontSize")),
                                           qRound(scalar(this, QStringLiteral("ElSuggestionChipsHeaderFontWeight"))));
    const QFont chipFont = makePixelFont(scalar(this, QStringLiteral("ElSuggestionChipsChipFontSize")));
    double y = pad.top;
    if (!m_title.isEmpty()) {
        const double h = QFontMetricsF(headerFont).height();
        drawText(painter, QRectF(pad.left, y, qMax(0.0, width() - pad.left - pad.right), h), m_title, headerFont,
                 color(QStringLiteral("TextSecondary")), int(Qt::AlignLeft | Qt::AlignVCenter), true);
        y += h + headerMargin.bottom;
    }
    QList<Chip> chips;
    layoutChips(&chips, width());
    m_lastLayout = chips;
    const double radius = scalar(this, QStringLiteral("ElSuggestionChipsChipRadius"));
    const double borderW = tokenThickness(QStringLiteral("ElSuggestionChipsChipBorderWidth")).left;
    for (int i = 0; i < chips.size(); ++i) {
        const Chip& chip = chips.at(i);
        if (chip.rect.bottom() > height() + 1) break;
        const bool hover = i == m_hoverIndex;
        paintBox(painter, chip.rect, hover ? color(QStringLiteral("PrimaryLight9")) : color(QStringLiteral("BgBase")),
                 hover ? color(QStringLiteral("Primary")) : color(QStringLiteral("Border")), borderW, radius);
        drawText(painter, chip.rect.adjusted(chipPad.left, 0, -chipPad.right, 0), chip.label, chipFont,
                 hover ? color(QStringLiteral("Primary")) : color(QStringLiteral("TextRegular")),
                 int(Qt::AlignCenter), true);
    }
    Q_UNUSED(y);
}

void ElSuggestionChips::mouseMoveEvent(QMouseEvent* event) {
    layoutChips(&m_lastLayout, width());
    const int hover = chipAt(event->position());
    if (hover != m_hoverIndex) {
        m_hoverIndex = hover;
        setCursor(hover >= 0 ? Qt::PointingHandCursor : Qt::ArrowCursor);
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void ElSuggestionChips::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        layoutChips(&m_lastLayout, width());
        const int index = chipAt(event->position());
        if (index >= 0 && index < m_lastLayout.size()) {
            const Chip chip = m_lastLayout.at(index);
            emit suggestionClicked(chip.label, chip.value);
            event->accept();
            return;
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

void ElSuggestionChips::leaveEvent(QEvent* event) {
    if (m_hoverIndex != -1) { m_hoverIndex = -1; update(); }
    ElWidget::leaveEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// ElInlineAiToolbar
// ═══════════════════════════════════════════════════════════════════════════
ElInlineAiToolbar::ElInlineAiToolbar(QWidget* parent) : ElWidget(parent) {
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Fixed);
    setMouseTracking(true);
}

void ElInlineAiToolbar::setActions(const QStringList& labels) {
    m_actions.clear();
    for (const QString& label : labels) m_actions.append({label, QString()});
    updateGeometry();
    update();
}

void ElInlineAiToolbar::addAction(const QString& label, const QString& badge) {
    m_actions.append({label, badge});
    updateGeometry();
    update();
}

QList<QRectF> ElInlineAiToolbar::actionRects() const {
    QList<QRectF> rects;
    const ElThickness pad = tokenThickness(QStringLiteral("ElInlineAiToolbarPadding"));
    const double h = scalar(this, QStringLiteral("ElInlineAiToolbarActionHeight"));
    const ElThickness aPad = tokenThickness(QStringLiteral("ElInlineAiToolbarActionPadding"));
    const ElThickness bPad = tokenThickness(QStringLiteral("ElInlineAiToolbarBadgePadding"));
    const ElThickness bMargin = tokenThickness(QStringLiteral("ElInlineAiToolbarBadgeMargin"));
    const QFont actionFont = makePixelFont(scalar(this, QStringLiteral("ElInlineAiToolbarActionFontSize")));
    const QFont badgeFont = makePixelFont(scalar(this, QStringLiteral("ElInlineAiToolbarBadgeFontSize")));
    const QFontMetricsF afm(actionFont), bfm(badgeFont);
    double x = pad.left;
    for (int i = 0; i < m_actions.size(); ++i) {
        double w = afm.horizontalAdvance(m_actions.at(i).first) + aPad.left + aPad.right + 8;
        if (!m_actions.at(i).second.isEmpty()) {
            w += bfm.horizontalAdvance(m_actions.at(i).second) + bPad.left + bPad.right + bMargin.left + bMargin.right;
        }
        rects.append(QRectF(x, pad.top, qMax(h, w), h));
        x += qMax(h, w) + 2;
    }
    return rects;
}

int ElInlineAiToolbar::actionAt(const QPointF& pos) const {
    const QList<QRectF> rects = actionRects();
    for (int i = 0; i < rects.size(); ++i) {
        if (rects.at(i).contains(pos)) return i;
    }
    return -1;
}

QSize ElInlineAiToolbar::sizeHint() const {
    const QList<QRectF> rects = actionRects();
    const ElThickness pad = tokenThickness(QStringLiteral("ElInlineAiToolbarPadding"));
    const double h = scalar(this, QStringLiteral("ElInlineAiToolbarActionHeight"));
    double w = pad.left + pad.right;
    for (const QRectF& r : rects) w += r.width() + 2;
    return QSize(qRound(w), qRound(pad.top + pad.bottom + h));
}

void ElInlineAiToolbar::paintContent(QPainter* painter) {
    const QRectF rect(0, 0, width(), height());
    const double radius = scalar(this, QStringLiteral("ElInlineAiToolbarRadius"));
    paintSurface(painter, rect.adjusted(0.5, 0.5, -0.5, -0.5), color(QStringLiteral("BgOverlay")),
                 color(QStringLiteral("BorderLighter")),
                 tokenThickness(QStringLiteral("ElInlineAiToolbarBorderWidth")).left, radius,
                 tokenShadow(QStringLiteral("ElPopupShadow")),
                 tokenNumber(QStringLiteral("ElHighlightSubtleOpacity")));
    const QList<QRectF> rects = actionRects();
    const ElThickness aPad = tokenThickness(QStringLiteral("ElInlineAiToolbarActionPadding"));
    const ElThickness bPad = tokenThickness(QStringLiteral("ElInlineAiToolbarBadgePadding"));
    const ElThickness bMargin = tokenThickness(QStringLiteral("ElInlineAiToolbarBadgeMargin"));
    const QFont actionFont = makePixelFont(scalar(this, QStringLiteral("ElInlineAiToolbarActionFontSize")));
    const QFont badgeFont = makePixelFont(scalar(this, QStringLiteral("ElInlineAiToolbarBadgeFontSize")),
                                          qRound(scalar(this, QStringLiteral("ElInlineAiToolbarBadgeFontWeight"))));
    const QFontMetricsF bfm(badgeFont);
    const double badgeRadius = scalar(this, QStringLiteral("ElInlineAiToolbarBadgeRadius"));
    for (int i = 0; i < rects.size() && i < m_actions.size(); ++i) {
        const QRectF r = rects.at(i);
        const bool hover = i == m_hoverIndex;
        if (hover) {
            paintBox(painter, r, color(QStringLiteral("PrimaryLight9")), kTransparent, 0,
                     scalar(this, QStringLiteral("ElInlineAiToolbarActionRadius")));
        }
        const auto& action = m_actions.at(i);
        const QString& badge = action.second;
        const double badgeW = badge.isEmpty() ? 0.0
            : bfm.horizontalAdvance(badge) + bPad.left + bPad.right + bMargin.left + bMargin.right;
        const double labelLeft = r.left() + aPad.left;
        const double labelRight = r.right() - aPad.right - badgeW;
        if (hover && badge.isEmpty()) {
            // 已绘制背景
        }
        drawText(painter, QRectF(labelLeft, r.top(), qMax(0.0, labelRight - labelLeft), r.height()),
                 action.first, actionFont, hover ? color(QStringLiteral("Primary")) : color(QStringLiteral("TextRegular")),
                 int(Qt::AlignCenter), true);
        if (!badge.isEmpty()) {
            const double bw = bfm.horizontalAdvance(badge) + bPad.left + bPad.right;
            const double bh = QFontMetricsF(badgeFont).height() + bPad.top + bPad.bottom;
            const QRectF badgeRect(r.right() - aPad.right - bw, r.center().y() - bh / 2.0, bw, bh);
            paintBox(painter, badgeRect, color(QStringLiteral("Primary")), kTransparent, 0, badgeRadius);
            drawText(painter, badgeRect, badge, badgeFont, color(QStringLiteral("White")), int(Qt::AlignCenter), true);
        }
    }
}

void ElInlineAiToolbar::mouseMoveEvent(QMouseEvent* event) {
    const int hover = actionAt(event->position());
    if (hover != m_hoverIndex) {
        m_hoverIndex = hover;
        setCursor(hover >= 0 ? Qt::PointingHandCursor : Qt::ArrowCursor);
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void ElInlineAiToolbar::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        const int index = actionAt(event->position());
        if (index >= 0 && index < m_actions.size()) {
            emit actionTriggered(index, m_actions.at(index).first);
            event->accept();
            return;
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

void ElInlineAiToolbar::leaveEvent(QEvent* event) {
    if (m_hoverIndex != -1) { m_hoverIndex = -1; update(); }
    ElWidget::leaveEvent(event);
}

} // namespace ElPlus
