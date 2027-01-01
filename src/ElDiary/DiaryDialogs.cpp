#include "DiaryDialogs.h"

#include <ElPlus/ElIcons.h>
#include <ElPlus/ElPainting.h>
#include <ElPlus/ElTheme.h>
#include <ElPlus/ElSyntax.h>

#include <QApplication>
#include <QFileInfo>
#include <QFontMetricsF>
#include <QKeyEvent>
#include <QMouseEvent>
#include <QPainter>
#include <QPainterPath>
#include <QPaintEvent>
#include <QPen>
#include <QPlainTextEdit>
#include <QRegularExpression>
#include <QResizeEvent>
#include <QScrollBar>
#include <QSyntaxHighlighter>
#include <QTextBlockFormat>
#include <QTextCharFormat>
#include <QTextCursor>
#include <QSignalBlocker>
#include <QTextBlock>
#include <QTextDocument>
#include <QTextEdit>
#include <QTextFormat>
#include <QTransform>
#include <QWheelEvent>

using namespace ElPlus;

namespace DiaryUi {

namespace {

QFont dialogFont(double px, int weight = 400, bool italic = false, bool strike = false) {
    return ElPlus::makeFont(ElPlus::ElTheme::font(QStringLiteral("ElFontFamily")), px, weight,
                            italic, false, strike);
}

QString elidedText(const QString& text, const QFont& font, double width) {
    return QFontMetricsF(font).elidedText(text, Qt::ElideRight, qMax(0.0, width));
}

void drawLabel(QPainter* painter, const QRectF& rect, const QString& text, const QFont& font,
               const QColor& color, int flags = int(Qt::AlignLeft | Qt::AlignVCenter), bool elide = false) {
    const QString shown = elide ? elidedText(text, font, rect.width()) : text;
    ElPlus::drawText(painter, rect, shown, font, elColor(color), flags);
}

QString repeatName(int repeat) {
    switch (repeat) {
    case 1: return QStringLiteral("每天");
    case 2: return QStringLiteral("每周");
    case 3: return QStringLiteral("每月");
    case 4: return QStringLiteral("每年");
    default: return QStringLiteral("不重复");
    }
}

QString attachmentKindName(const QString& kind) {
    if (kind == QLatin1String("link")) return QStringLiteral("链接");
    if (kind == QLatin1String("image")) return QStringLiteral("图片");
    if (kind == QLatin1String("comment")) return QStringLiteral("批注");
    return QStringLiteral("文件");
}

} // namespace

// ═══════════════════════════════════════════════════════════════════════════
// DiaryRowList
// ═══════════════════════════════════════════════════════════════════════════

DiaryRowList::DiaryRowList(QWidget* parent) : ElWidget(parent) {
    setMouseTracking(true);
    setFocusPolicy(Qt::StrongFocus);
}

void DiaryRowList::setRows(const QList<DiaryRow>& rows) {
    m_rows = rows;
    if (m_selected >= m_rows.size()) m_selected = m_rows.isEmpty() ? -1 : m_rows.size() - 1;
    clampScroll();
    update();
}

void DiaryRowList::setSelectedIndex(int index) {
    if (m_selected == index) return;
    m_selected = index;
    update();
}

void DiaryRowList::clampScroll() {
    const double content = m_rows.size() * rowHeight() + 8;
    const double maxScroll = qMax(0.0, content - height());
    m_scroll = qBound(0.0, m_scroll, maxScroll);
}

QRectF DiaryRowList::checkboxRect(int index) const {
    return QRectF(14, 4 + index * rowHeight() - m_scroll + (rowHeight() - 16) / 2.0, 16, 16);
}

int DiaryRowList::rowAt(const QPointF& pos) const {
    if (m_rows.isEmpty()) return -1;
    const double contentY = pos.y() + m_scroll - 4;
    if (contentY < 0) return -1;
    const int index = int(contentY / rowHeight());
    return (index >= 0 && index < m_rows.size()) ? index : -1;
}

QSize DiaryRowList::sizeHint() const {
    return QSize(460, 320);
}

void DiaryRowList::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    painter->fillRect(rect(), skin.dialogBg);
    if (m_rows.isEmpty()) {
        drawLabel(painter, rect(), m_emptyText, dialogFont(12), skin.panelMuted, int(Qt::AlignCenter));
        return;
    }
    const QFont titleFont = dialogFont(12, 600);
    const QFont subFont = dialogFont(10);
    painter->save();
    painter->setClipRect(rect());
    for (int i = 0; i < m_rows.size(); ++i) {
        const DiaryRow& row = m_rows.at(i);
        const QRectF r(4, 4 + i * rowHeight() - m_scroll, width() - 8 - 10, rowHeight() - 4);
        if (r.bottom() < 0 || r.top() > height()) continue;
        if (i == m_selected) {
            ElPlus::paintBox(painter, r, elColor(skin.tagSelectedBg), elColor(skin.cardBorder), 1.0, 4.0);
        } else if (i == m_hover) {
            ElPlus::paintBox(painter, r, elColor(skin.cardBg), elColor(skin.cardBorder), 1.0, 4.0);
        }
        double textLeft = r.left() + 12;
        if (row.checkable) {
            const QRectF box = checkboxRect(i);
            ElPlus::paintBox(painter, box, elColor(skin.cardBg), elColor(skin.accent), 1.0, 3.0);
            if (row.checked) {
                drawLabel(painter, box, QStringLiteral("✓"), dialogFont(11, 700), skin.accent, int(Qt::AlignCenter));
            }
            textLeft = box.right() + 8;
        } else if (!row.icon.isEmpty()) {
            drawLabel(painter, QRectF(r.left() + 8, r.top(), 18, r.height()), row.icon, dialogFont(12),
                      skin.accent, int(Qt::AlignCenter));
            textLeft = r.left() + 30;
        }
        const double rightWidth = row.right.isEmpty() ? 0 : 84;
        const double textWidth = qMax(40.0, r.right() - rightWidth - textLeft - 6);
        const QFont titleUse = row.done && m_strikeDone ? dialogFont(12, 600, false, true) : titleFont;
        drawLabel(painter, QRectF(textLeft, r.top() + 5, textWidth, 18), row.title, titleUse,
                  row.done && m_strikeDone ? skin.panelMuted : skin.panelText, int(Qt::AlignLeft | Qt::AlignVCenter), true);
        if (!row.subtitle.isEmpty()) {
            drawLabel(painter, QRectF(textLeft, r.top() + 22, textWidth, 15), row.subtitle, subFont,
                      skin.panelMuted, int(Qt::AlignLeft | Qt::AlignVCenter), true);
        }
        if (!row.right.isEmpty()) {
            drawLabel(painter, QRectF(r.right() - rightWidth - 4, r.top(), rightWidth, r.height()), row.right, subFont,
                      skin.panelMuted, int(Qt::AlignRight | Qt::AlignVCenter), true);
        }
    }
    painter->restore();
    const double content = m_rows.size() * rowHeight() + 8;
    if (content > height()) {
        const double trackX = width() - 8;
        painter->fillRect(QRectF(trackX, 2, 6, height() - 4), skin.scrollTrack);
        const double thumbH = qMax(24.0, (height() - 4) * height() / content);
        const double thumbY = 2 + (height() - 4 - thumbH) * (m_scroll / qMax(1.0, content - height()));
        ElPlus::paintBox(painter, QRectF(trackX, thumbY, 6, thumbH), elColor(skin.scrollThumb),
                         elColor(skin.scrollThumb), 0.0, 3.0);
    }
}

void DiaryRowList::mouseMoveEvent(QMouseEvent* event) {
    const int hover = rowAt(event->position());
    if (hover != m_hover) {
        m_hover = hover;
        update();
    }
    ElWidget::mouseMoveEvent(event);
}

void DiaryRowList::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        const int index = rowAt(event->position());
        if (index >= 0) {
            const DiaryRow& row = m_rows.at(index);
            if (row.checkable && checkboxRect(index).adjusted(-4, -4, 4, 4).contains(event->position())) {
                m_rows[index].checked = !m_rows[index].checked;
                update();
                emit rowCheckToggled(index, m_rows.at(index).checked);
                event->accept();
                return;
            }
            const bool changed = m_selected != index;
            m_selected = index;
            update();
            if (changed) emit selectionChanged(index);
            if (m_activateOnClick) emit rowActivated(index);
            event->accept();
            return;
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

void DiaryRowList::mouseDoubleClickEvent(QMouseEvent* event) {
    const int index = rowAt(event->position());
    if (index >= 0 && event->button() == Qt::LeftButton) {
        emit rowActivated(index);
        event->accept();
        return;
    }
    ElWidget::mouseDoubleClickEvent(event);
}

void DiaryRowList::leaveEvent(QEvent* event) {
    if (m_hover != -1) {
        m_hover = -1;
        update();
    }
    ElWidget::leaveEvent(event);
}

void DiaryRowList::wheelEvent(QWheelEvent* event) {
    const double diff = event->angleDelta().y() > 0 ? -rowHeight() * 2 : rowHeight() * 2;
    m_scroll += diff;
    clampScroll();
    update();
    event->accept();
}

void DiaryRowList::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    clampScroll();
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryInputContent
// ═══════════════════════════════════════════════════════════════════════════

DiaryInputContent::DiaryInputContent(const QString& label, const QString& initial, bool password, QWidget* parent)
    : ElWidget(parent), m_label(label) {
    m_input = new ElInput(initial, this);
    if (password) m_input->setInputType(ElInputType::Password);
    m_ok = new ElButton(QStringLiteral("确定"), this);
    m_ok->setButtonType(ElButtonType::Primary);
    m_cancel = new ElButton(QStringLiteral("取消"), this);
    connect(m_ok, &ElButton::clicked, this, &DiaryInputContent::submit);
    connect(m_cancel, &ElButton::clicked, this, &DiaryInputContent::cancelled);
    connect(m_input, &ElInput::confirmed, this, &DiaryInputContent::submit);
    setMinimumSize(340, 110);
}

void DiaryInputContent::setLabel(const QString& label) {
    m_label = label;
    update();
}

void DiaryInputContent::setPasswordMode(bool password) {
    m_input->setInputType(password ? ElInputType::Password : ElInputType::Text);
}

void DiaryInputContent::setPlaceholder(const QString& text) {
    m_input->setPlaceholder(text);
}

void DiaryInputContent::setConfirmMode(bool confirm) {
    if (m_confirmMode == confirm) return;
    m_confirmMode = confirm;
    if (confirm && m_confirm == nullptr) {
        m_confirm = new ElInput(QString(), this);
        m_confirm->setInputType(ElInputType::Password);
        m_confirm->setPlaceholder(QStringLiteral("再次输入密码"));
        connect(m_confirm, &ElInput::confirmed, this, &DiaryInputContent::submit);
        m_confirm->show();
    } else if (!confirm && m_confirm != nullptr) {
        m_confirm->deleteLater();
        m_confirm = nullptr;
    }
    updateGeometry();
    resizeEvent(nullptr);
    update();
}

QSize DiaryInputContent::sizeHint() const {
    return QSize(380, m_confirmMode ? 156 : 116);
}

QString DiaryInputContent::value() const {
    return m_input->text();
}

void DiaryInputContent::setValue(const QString& text) {
    m_input->setText(text);
    if (m_confirm != nullptr) m_confirm->setText(QString());
}

void DiaryInputContent::submit() {
    if (m_confirmMode && m_confirm != nullptr && m_input->text() != m_confirm->text()) {
        m_label = QStringLiteral("两次输入的密码不一致，请重新输入");
        m_confirm->setText(QString());
        update();
        return;
    }
    emit accepted(m_input->text());
}

void DiaryInputContent::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    painter->fillRect(rect(), skin.dialogBg);
    drawLabel(painter, QRectF(0, 8, width(), 20), m_label, dialogFont(12), skin.panelText);
}

void DiaryInputContent::resizeEvent(QResizeEvent* event) {
    if (event != nullptr) ElWidget::resizeEvent(event);
    const double inputY = 34;
    m_input->setGeometry(0, int(inputY), width(), 30);
    double buttonY = height() - 34;
    if (m_confirmMode && m_confirm != nullptr) {
        m_confirm->setGeometry(0, int(inputY + 38), width(), 30);
        buttonY = height() - 34;
    }
    m_ok->setGeometry(width() - 148, int(buttonY), 70, 28);
    m_cancel->setGeometry(width() - 70, int(buttonY), 70, 28);
    m_input->raise();
    if (m_confirm != nullptr) m_confirm->raise();
    m_ok->raise();
    m_cancel->raise();
}

void DiaryInputContent::keyPressEvent(QKeyEvent* event) {
    if (event->key() == Qt::Key_Return || event->key() == Qt::Key_Enter) {
        submit();
        event->accept();
        return;
    }
    if (event->key() == Qt::Key_Escape) {
        emit cancelled();
        event->accept();
        return;
    }
    ElWidget::keyPressEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryLinkContent
// ═══════════════════════════════════════════════════════════════════════════

DiaryLinkContent::DiaryLinkContent(QWidget* parent) : ElWidget(parent) {
    m_text = new ElInput(QString(), this);
    m_text->setPlaceholder(QStringLiteral("显示文字（留空则显示链接地址）"));
    m_url = new ElInput(QString(), this);
    m_url->setPlaceholder(QStringLiteral("https://example.com"));
    m_ok = new ElButton(QStringLiteral("插入"), this);
    m_ok->setButtonType(ElButtonType::Primary);
    m_cancel = new ElButton(QStringLiteral("取消"), this);
    connect(m_ok, &ElButton::clicked, this, [this]() { emit accepted(text(), url()); });
    connect(m_cancel, &ElButton::clicked, this, &DiaryLinkContent::cancelled);
    connect(m_text, &ElInput::confirmed, this, [this]() { m_url->setFocus(); });
    connect(m_url, &ElInput::confirmed, this, [this]() { emit accepted(text(), url()); });
    setMinimumSize(380, 150);
}

void DiaryLinkContent::setText(const QString& text) { m_text->setText(text); }
void DiaryLinkContent::setUrl(const QString& url) { m_url->setText(url); }
QString DiaryLinkContent::text() const { return m_text->text().trimmed(); }
QString DiaryLinkContent::url() const { return m_url->text().trimmed(); }

void DiaryLinkContent::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    painter->fillRect(rect(), skin.dialogBg);
    drawLabel(painter, QRectF(0, 9, 76, 20), QStringLiteral("显示文字"), dialogFont(12), skin.panelText);
    drawLabel(painter, QRectF(0, 47, 76, 20), QStringLiteral("链接地址"), dialogFont(12), skin.panelText);
}

void DiaryLinkContent::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    const double labelW = 72;
    m_text->setGeometry(int(labelW), 4, width() - int(labelW), 30);
    m_url->setGeometry(int(labelW), 42, width() - int(labelW), 30);
    const double buttonY = height() - 36;
    m_ok->setGeometry(width() - 150, int(buttonY), 72, 28);
    m_cancel->setGeometry(width() - 72, int(buttonY), 72, 28);
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryFindContent
// ═══════════════════════════════════════════════════════════════════════════

DiaryFindContent::DiaryFindContent(QWidget* parent) : ElWidget(parent) {
    m_find = new ElInput(QString(), this);
    m_find->setPlaceholder(QStringLiteral("查找内容"));
    m_replace = new ElInput(QString(), this);
    m_replace->setPlaceholder(QStringLiteral("替换为"));
    m_case = new ElSwitch(false, this);
    m_prevButton = new ElButton(QStringLiteral("查找上一个"), this);
    m_findButton = new ElButton(QStringLiteral("查找下一个"), this);
    m_findButton->setButtonType(ElButtonType::Primary);
    m_replaceButton = new ElButton(QStringLiteral("替换"), this);
    m_replaceAllButton = new ElButton(QStringLiteral("全部替换"), this);
    connect(m_prevButton, &ElButton::clicked, this, [this]() {
        emit findPreviousRequested(findText(), caseSensitive());
    });
    connect(m_findButton, &ElButton::clicked, this, [this]() {
        emit findNextRequested(findText(), caseSensitive());
    });
    connect(m_replaceButton, &ElButton::clicked, this, [this]() {
        emit replaceRequested(findText(), replaceText(), caseSensitive());
    });
    connect(m_replaceAllButton, &ElButton::clicked, this, [this]() {
        emit replaceAllRequested(findText(), replaceText(), caseSensitive());
    });
    connect(m_find, &ElInput::confirmed, m_findButton, &ElButton::clicked);
    setMinimumSize(440, 172);
}

QString DiaryFindContent::findText() const { return m_find->text(); }
QString DiaryFindContent::replaceText() const { return m_replace->text(); }
bool DiaryFindContent::caseSensitive() const { return m_case->isChecked(); }

void DiaryFindContent::setFindText(const QString& text) { m_find->setText(text); }

void DiaryFindContent::setStatus(const QString& text) {
    m_status = text;
    update();
}

QSize DiaryFindContent::sizeHint() const { return QSize(460, 178); }

void DiaryFindContent::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    painter->fillRect(rect(), skin.dialogBg);
    drawLabel(painter, QRectF(0, 8, 80, 20), QStringLiteral("查找"), dialogFont(12), skin.panelText);
    drawLabel(painter, QRectF(0, 46, 80, 20), QStringLiteral("替换为"), dialogFont(12), skin.panelText);
    drawLabel(painter, QRectF(0, 86, 120, 20), QStringLiteral("区分大小写"), dialogFont(12), skin.panelText);
    if (!m_status.isEmpty()) {
        drawLabel(painter, QRectF(0, height() - 26, width(), 18), m_status, dialogFont(11), skin.accent);
    }
}

void DiaryFindContent::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    const double labelW = 70;
    m_find->setGeometry(int(labelW), 4, width() - int(labelW), 30);
    m_replace->setGeometry(int(labelW), 42, width() - int(labelW), 30);
    m_case->setGeometry(int(labelW), 84, 44, 22);
    m_prevButton->setGeometry(0, height() - 38, 86, 30);
    m_findButton->setGeometry(92, height() - 38, 94, 30);
    m_replaceButton->setGeometry(192, height() - 38, 72, 30);
    m_replaceAllButton->setGeometry(270, height() - 38, 86, 30);
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryAttachmentManager
// ═══════════════════════════════════════════════════════════════════════════

DiaryAttachmentManager::DiaryAttachmentManager(QWidget* parent) : ElWidget(parent) {
    m_filter = new ElInput(QString(), this);
    m_filter->setPlaceholder(QStringLiteral("搜索附件名称或内容"));
    m_filter->setClearable(true);
    m_list = new DiaryRowList(this);
    m_list->setActivateOnSingleClick(false);
    m_list->setEmptyText(QStringLiteral("当前日记暂无附件"));
    m_list->setCheckboxesStrike(false);
    m_addFile = new ElButton(QStringLiteral("添加文件"), this);
    m_addLink = new ElButton(QStringLiteral("添加链接"), this);
    m_addComment = new ElButton(QStringLiteral("添加批注"), this);
    m_open = new ElButton(QStringLiteral("打开"), this);
    m_delete = new ElButton(QStringLiteral("删除"), this);
    m_delete->setButtonType(ElButtonType::Danger);
    connect(m_filter, &ElInput::textChanged, this, [this]() { rebuildRows(); });
    connect(m_addFile, &ElButton::clicked, this, &DiaryAttachmentManager::addFileRequested);
    connect(m_addLink, &ElButton::clicked, this, &DiaryAttachmentManager::addLinkRequested);
    connect(m_addComment, &ElButton::clicked, this, &DiaryAttachmentManager::addCommentRequested);
    connect(m_open, &ElButton::clicked, this, [this]() {
        const QString id = selectedAttachmentId();
        if (!id.isEmpty()) emit openRequested(id);
    });
    connect(m_delete, &ElButton::clicked, this, [this]() {
        const QString id = selectedAttachmentId();
        if (!id.isEmpty()) emit deleteRequested(id);
    });
    connect(m_list, &DiaryRowList::rowActivated, this, [this](int) {
        const QString id = selectedAttachmentId();
        if (!id.isEmpty()) emit openRequested(id);
    });
    setMinimumSize(460, 320);
}

void DiaryAttachmentManager::setAttachments(const QList<DiaryAttachment>& attachments) {
    m_attachments = attachments;
    rebuildRows();
}

void DiaryAttachmentManager::setEntryTitle(const QString& title) {
    m_entryTitle = title;
    update();
}

QString DiaryAttachmentManager::selectedAttachmentId() const {
    const int index = m_list->selectedIndex();
    const QList<DiaryRow>& rows = m_list->rows();
    if (index < 0 || index >= rows.size()) return QString();
    return rows.at(index).id;
}

QSize DiaryAttachmentManager::sizeHint() const { return QSize(500, 370); }

void DiaryAttachmentManager::rebuildRows() {
    const QString filter = m_filter->text().trimmed();
    QList<DiaryRow> rows;
    for (const DiaryAttachment& a : m_attachments) {
        if (!filter.isEmpty() && !a.name.contains(filter, Qt::CaseInsensitive)
            && !a.target.contains(filter, Qt::CaseInsensitive) && !a.kind.contains(filter, Qt::CaseInsensitive)) {
            continue;
        }
        DiaryRow row;
        row.id = a.id;
        row.title = QStringLiteral("[%1] %2").arg(attachmentKindName(a.kind), a.name);
        row.subtitle = a.target;
        row.right = a.created.isValid() ? a.created.toString(QStringLiteral("yyyy-MM-dd")) : QString();
        row.icon = a.kind == QLatin1String("link") ? QStringLiteral("↗")
            : (a.kind == QLatin1String("comment") ? QStringLiteral("✎")
               : (a.kind == QLatin1String("image") ? QStringLiteral("▣") : QStringLiteral("▤")));
        rows.append(row);
    }
    m_list->setRows(rows);
    if (!rows.isEmpty() && m_list->selectedIndex() < 0) m_list->setSelectedIndex(0);
}

void DiaryAttachmentManager::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    painter->fillRect(rect(), skin.dialogBg);
    if (!m_entryTitle.isEmpty()) {
        drawLabel(painter, QRectF(0, 0, width(), 18), QStringLiteral("当前日记：%1").arg(m_entryTitle),
                  dialogFont(11), skin.panelMuted, int(Qt::AlignLeft | Qt::AlignVCenter), true);
    }
}

void DiaryAttachmentManager::layoutChildren() {
    m_filter->setGeometry(0, 22, width(), 30);
    const double buttonY = height() - 34;
    m_list->setGeometry(0, 60, width(), int(height() - 60 - 44));
    m_addFile->setGeometry(0, int(buttonY), 84, 30);
    m_addLink->setGeometry(90, int(buttonY), 84, 30);
    m_addComment->setGeometry(180, int(buttonY), 84, 30);
    m_delete->setGeometry(int(width() - 152), int(buttonY), 64, 30);
    m_open->setGeometry(int(width() - 80), int(buttonY), 80, 30);
}

void DiaryAttachmentManager::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    layoutChildren();
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryStatsContent
// ═══════════════════════════════════════════════════════════════════════════

DiaryStatsContent::DiaryStatsContent(QWidget* parent) : ElWidget(parent) {
    m_chart = new ElChart(this);
    m_chart->setChartType(QStringLiteral("Bar"));
    m_chart->setTitle(QStringLiteral("月度字数分布"));
    m_chart->setShowLegend(false);
    m_prevYear = new ElButton(QStringLiteral("上一年"), this);
    m_nextYear = new ElButton(QStringLiteral("下一年"), this);
    connect(m_prevYear, &ElButton::clicked, this, [this]() { setYear(m_year - 1); });
    connect(m_nextYear, &ElButton::clicked, this, [this]() { setYear(m_year + 1); });
    setMinimumSize(520, 400);
}

void DiaryStatsContent::setNotebook(const DiaryNotebook* notebook) {
    m_notebook = notebook;
    if (notebook != nullptr) {
        const QList<int> yearList = notebook->years();
        m_year = yearList.isEmpty() ? QDate::currentDate().year() : yearList.last();
    }
    refresh();
}

void DiaryStatsContent::setYear(int year) {
    m_year = qBound(1970, year, 2100);
    refresh();
}

void DiaryStatsContent::refresh() {
    m_summary.clear();
    if (m_notebook == nullptr) return;
    m_summary << QStringLiteral("日记 %1 篇").arg(m_notebook->totalCount())
              << QStringLiteral("文档 %1 篇").arg(m_notebook->documentEntries().size())
              << QStringLiteral("总字数 %1").arg(m_notebook->totalWordCount())
              << QStringLiteral("写作 %1 天").arg(m_notebook->writingDays())
              << QStringLiteral("当前连续 %1 天").arg(m_notebook->currentStreak())
              << QStringLiteral("最长连续 %1 天").arg(m_notebook->longestStreak())
              << QStringLiteral("%1 年字数 %2").arg(m_year).arg(m_notebook->wordCountForYear(m_year));
    const QList<int> monthly = m_notebook->monthlyWordCounts(m_year);
    QStringList categories;
    for (int month = 1; month <= 12; ++month) categories << QStringLiteral("%1月").arg(month);
    QList<double> values;
    for (const int value : monthly) values.append(double(value));
    m_chart->setTitle(QStringLiteral("%1 年月度字数分布").arg(m_year));
    m_chart->setData(categories, {ElChartSeries(QStringLiteral("字数"), values)});
    update();
}

void DiaryStatsContent::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    painter->fillRect(rect(), skin.dialogBg);
    drawLabel(painter, QRectF(0, 2, 200, 22), QStringLiteral("日记本统计"), dialogFont(13, 600), skin.panelText);
    for (int i = 0; i < m_summary.size(); ++i) {
        const int col = i % 4;
        const int row = i / 4;
        drawLabel(painter, QRectF(col * (width() / 4.0), 30 + row * 22, width() / 4.0 - 6, 20),
                  m_summary.at(i), dialogFont(11), i == 0 ? skin.accent : skin.panelText);
    }
}

void DiaryStatsContent::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    m_chart->setGeometry(0, 90, width(), int(height() - 92));
    m_prevYear->setGeometry(int(width() - 160), 0, 74, 28);
    m_nextYear->setGeometry(int(width() - 80), 0, 74, 28);
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryAiContent
// ═══════════════════════════════════════════════════════════════════════════

DiaryAiContent::DiaryAiContent(QWidget* parent) : ElWidget(parent) {
    m_actions = {
        {QStringLiteral("summary"), QStringLiteral("生成摘要")},
        {QStringLiteral("keywords"), QStringLiteral("提取关键词")},
        {QStringLiteral("suggestions"), QStringLiteral("写作建议")},
        {QStringLiteral("weekly"), QStringLiteral("周总结")},
        {QStringLiteral("monthly"), QStringLiteral("月总结")},
        {QStringLiteral("yearly"), QStringLiteral("年总结")},
    };
    for (const auto& action : m_actions) {
        auto* button = new ElButton(action.second, this);
        const QString key = action.first;
        connect(button, &ElButton::clicked, this, [this, key]() { emit actionRequested(key); });
        m_buttons.append(button);
    }
    m_result = new ElInput(QString(), this);
    m_result->setInputType(ElInputType::TextArea);
    m_result->setRows(10);
    m_result->setReadOnly(true);
    m_result->setPlaceholder(QStringLiteral("点击上方按钮，在本地离线生成摘要、关键词或总结（不联网、不上传日记内容）。"));
    setMinimumSize(460, 380);
}

void DiaryAiContent::setScopeText(const QString& text) {
    m_scopeText = text;
    update();
}

void DiaryAiContent::setResult(const QString& text) {
    m_result->setText(text);
}

void DiaryAiContent::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    painter->fillRect(rect(), skin.dialogBg);
    drawLabel(painter, QRectF(0, 0, width(), 20), m_scopeText, dialogFont(11), skin.panelMuted,
              int(Qt::AlignLeft | Qt::AlignVCenter), true);
}

void DiaryAiContent::layoutChildren() {
    const double gap = 8;
    const double bWidth = (width() - gap * 2) / 3.0;
    for (int i = 0; i < m_buttons.size(); ++i) {
        const int col = i % 3;
        const int row = i / 3;
        m_buttons.at(i)->setGeometry(int(col * (bWidth + gap)), 28 + row * 36, int(bWidth), 30);
    }
    m_result->setGeometry(0, 110, width(), int(height() - 112));
}

void DiaryAiContent::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    layoutChildren();
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryOutlineWidget
// ═══════════════════════════════════════════════════════════════════════════

DiaryOutlineWidget::DiaryOutlineWidget(QWidget* parent) : ElWidget(parent) {
    setMouseTracking(true);
}

void DiaryOutlineWidget::clear() {
    m_items.clear();
    m_scroll = 0;
    update();
}

void DiaryOutlineWidget::setContent(const DiaryEntry* entry) {
    if (entry == nullptr) {
        clear();
        return;
    }
    rebuild(entry->html, entry->markdown);
}

void DiaryOutlineWidget::rebuild(const QString& content, bool markdown) {
    m_items.clear();
    m_scroll = 0;
    if (markdown) {
        const QStringList lines = content.split(QLatin1Char('\n'));
        static const QRegularExpression headingRe(QStringLiteral("^(#{1,6})\\s+(.*)$"));
        for (int i = 0; i < lines.size(); ++i) {
            const QRegularExpressionMatch m = headingRe.match(lines.at(i));
            if (m.hasMatch()) {
                m_items.append({m.captured(2).trimmed(), int(m.captured(1).size()), i + 1, QRectF()});
            }
        }
    } else {
        QTextDocument document;
        document.setHtml(content);
        int index = 0;
        for (QTextBlock block = document.begin(); block.isValid(); block = block.next(), ++index) {
            const QString text = block.text().trimmed();
            if (text.isEmpty()) continue;
            const int heading = block.blockFormat().headingLevel();
            const QTextBlock::iterator firstFragment = block.begin();
            const QTextCharFormat charFormat = !firstFragment.atEnd()
                ? firstFragment.fragment().charFormat() : QTextCharFormat();
            const double points = charFormat.fontPointSize();
            const bool bold = charFormat.fontWeight() >= QFont::Bold;
            int level = 0;
            if (heading > 0) level = heading;
            else if (points >= 15 && bold) level = 1;
            else if (points >= 12.5 && bold) level = 2;
            else if (points >= 11.5 && bold) level = 3;
            if (level > 0) m_items.append({text, level, index, QRectF()});
        }
    }
    update();
}

void DiaryOutlineWidget::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    painter->fillRect(rect(), skin.treeBg);
    drawLabel(painter, QRectF(8, 0, width() - 16, 24), QStringLiteral("文章大纲"), dialogFont(11, 600),
              skin.treeText);
    painter->setPen(QPen(skin.panelBorder, 1.0));
    painter->drawLine(QPointF(0, 24.5), QPointF(width(), 24.5));
    if (m_items.isEmpty()) {
        drawLabel(painter, QRectF(8, 34, width() - 16, 20), QStringLiteral("暂无标题"), dialogFont(10),
                  skin.treeMuted);
        return;
    }
    painter->save();
    painter->setClipRect(QRectF(0, 26, width(), height() - 26));
    const double rowH = 20;
    for (int i = 0; i < m_items.size(); ++i) {
        Item& item = m_items[i];
        const QRectF r(0, 28 + i * rowH - m_scroll, width(), rowH);
        item.rect = r;
        if (i == m_hover) painter->fillRect(r, skin.treeHoverBg);
        const double indent = 8 + (item.level - 1) * 10;
        drawLabel(painter, QRectF(indent, r.top(), width() - indent - 6, rowH), item.text,
                  dialogFont(10), skin.treeText, int(Qt::AlignLeft | Qt::AlignVCenter), true);
    }
    painter->restore();
}

void DiaryOutlineWidget::mouseMoveEvent(QMouseEvent* event) {
    int hover = -1;
    for (int i = 0; i < m_items.size(); ++i) {
        if (m_items.at(i).rect.contains(event->position())) { hover = i; break; }
    }
    if (hover != m_hover) { m_hover = hover; update(); }
    ElWidget::mouseMoveEvent(event);
}

void DiaryOutlineWidget::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        for (int i = 0; i < m_items.size(); ++i) {
            if (m_items.at(i).rect.contains(event->position())) {
                emit headingActivated(m_items.at(i).text, m_items.at(i).line);
                event->accept();
                return;
            }
        }
    }
    ElWidget::mouseReleaseEvent(event);
}

void DiaryOutlineWidget::leaveEvent(QEvent* event) {
    if (m_hover != -1) { m_hover = -1; update(); }
    ElWidget::leaveEvent(event);
}

void DiaryOutlineWidget::wheelEvent(QWheelEvent* event) {
    m_scroll = qBound(0.0, m_scroll + (event->angleDelta().y() > 0 ? -40.0 : 40.0),
                      qMax(0.0, m_items.size() * 20.0 - (height() - 28)));
    update();
    event->accept();
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryMarkdownEditor
// ═══════════════════════════════════════════════════════════════════════════

namespace {

class DiaryLineNumberArea : public QWidget {
public:
    explicit DiaryLineNumberArea(DiaryMarkdownSource* editor) : QWidget(editor), m_editor(editor) {}
    QSize sizeHint() const override { return QSize(m_editor->lineNumberAreaWidth(), 0); }

protected:
    void paintEvent(QPaintEvent* event) override { m_editor->paintLineNumbers(event); }

private:
    DiaryMarkdownSource* m_editor = nullptr;
};

struct DiarySyntaxPalette {
    QColor keyword;
    QColor type;
    QColor string;
    QColor comment;
    QColor number;
    QColor preprocessor;
};

DiarySyntaxPalette diarySyntaxPalette(bool dark) {
    if (dark) {
        return {QColor(0x56, 0x9C, 0xD6), QColor(0x4E, 0xC9, 0xB0), QColor(0xCE, 0x91, 0x78),
                QColor(0x6A, 0x99, 0x55), QColor(0xB5, 0xCE, 0xA8), QColor(0xC5, 0x86, 0xC0)};
    }
    return {QColor(0x00, 0x66, 0xCC), QColor(0x7C, 0x3A, 0xED), QColor(0x0A, 0x7D, 0x32),
            QColor(0x6E, 0x77, 0x81), QColor(0xB4, 0x53, 0x09), QColor(0x9A, 0x67, 0x00)};
}

QTextCharFormat codeTokenFormat(ElSyntaxKind kind, const DiarySyntaxPalette& palette) {
    QTextCharFormat format;
    switch (kind) {
    case ElSyntaxKind::Keyword:
        format.setForeground(palette.keyword);
        format.setFontWeight(QFont::DemiBold);
        break;
    case ElSyntaxKind::Type:
        format.setForeground(palette.type);
        break;
    case ElSyntaxKind::String:
        format.setForeground(palette.string);
        break;
    case ElSyntaxKind::Comment:
        format.setForeground(palette.comment);
        format.setFontItalic(true);
        break;
    case ElSyntaxKind::Number:
        format.setForeground(palette.number);
        break;
    case ElSyntaxKind::Preprocessor:
        format.setForeground(palette.preprocessor);
        format.setFontWeight(QFont::DemiBold);
        break;
    }
    return format;
}

QString fenceSampleAfter(const QTextBlock& block, int maxChars = 2000) {
    QString sample;
    for (QTextBlock next = block.next(); next.isValid(); next = next.next()) {
        const QString line = next.text();
        if (line.trimmed().startsWith(QStringLiteral("```"))) break;
        sample += line;
        sample += QLatin1Char('\n');
        if (sample.size() >= maxChars) break;
    }
    return sample;
}

class DiaryMarkdownHighlighter : public QSyntaxHighlighter {
public:
    explicit DiaryMarkdownHighlighter(QTextDocument* document)
        : QSyntaxHighlighter(document), m_dark(DiarySkin::current().pageBg.lightness() < 128) {}

    void setDarkPalette(bool dark) { m_dark = dark; }

protected:
    void highlightBlock(const QString& text) override {
        const DiarySkinColors skin = DiarySkin::current();
        const int previous = previousBlockState();
        const int previousLang = previous >= 1000 ? previous - 1000 : previous;
        const bool inCode = previous >= 1;
        const bool inContent = previous >= 1000;
        const bool fenceLine = text.trimmed().startsWith(QStringLiteral("```"));
        QTextCharFormat codeBlockFormat;
        codeBlockFormat.setFontFamilies({QStringLiteral("Consolas"), QStringLiteral("Courier New")});
        codeBlockFormat.setForeground(skin.panelText);
        codeBlockFormat.setBackground(QColor(0, 0, 0, 16));
        if (fenceLine) {
            QTextCharFormat fenceFormat = codeBlockFormat;
            fenceFormat.setForeground(skin.rulerText);
            setFormat(0, text.size(), fenceFormat);
            if (inContent) {
                // 结束围栏
                setCurrentBlockState(0);
                return;
            }
            if (inCode) {
                // 开启围栏后紧跟另一个围栏行（空代码块），按结束处理
                setCurrentBlockState(0);
                return;
            }
            const QString tag = text.trimmed().mid(3).trimmed();
            QString canonical = ElPlus::elSyntaxNormalizeLanguage(tag);
            if (canonical.isEmpty()) {
                const QString detected = ElPlus::elSyntaxDetectLanguage(fenceSampleAfter(currentBlock()));
                canonical = detected.isEmpty() ? QStringLiteral("generic") : detected;
            }
            const QStringList languages = ElPlus::elSyntaxLanguages();
            const int index = qMax(0, languages.indexOf(canonical));
            setCurrentBlockState(1 + index);
            return;
        }
        if (inCode) {
            const QStringList languages = ElPlus::elSyntaxLanguages();
            QString language = languages.value(qBound(0, previousLang - 1, languages.size() - 1),
                                               QStringLiteral("generic"));
            if (language == QLatin1String("generic")) {
                // 无语言标记的围栏块：按整块内容自动探测
                QTextBlock opening = currentBlock();
                while (opening.previous().isValid() && opening.previous().userState() >= 1) {
                    opening = opening.previous();
                }
                const QString sample = fenceSampleAfter(opening);
                const QString detected = ElPlus::elSyntaxDetectLanguage(sample);
                if (!detected.isEmpty()) language = detected;
            }
            ElSyntaxState state;
            QStringList previousLines;
            for (QTextBlock prev = currentBlock().previous(); prev.isValid(); prev = prev.previous()) {
                if (prev.userState() >= 1000) previousLines.append(prev.text());
                else break;
            }
            for (int i = previousLines.size() - 1; i >= 0; --i) {
                ElPlus::elSyntaxTokenizeLine(previousLines.at(i), language, &state);
            }
            setFormat(0, text.size(), codeBlockFormat);
            const DiarySyntaxPalette palette = diarySyntaxPalette(m_dark);
            const QList<ElSyntaxToken> tokens = ElPlus::elSyntaxTokenizeLine(text, language, &state);
            for (const ElSyntaxToken& token : tokens) {
                setFormat(token.start, token.length, codeTokenFormat(token.kind, palette));
            }
            setCurrentBlockState(1000 + qBound(1, previousLang, languages.size()));
            return;
        }
        setCurrentBlockState(0);

        auto apply = [this, &text](const QString& pattern, const QTextCharFormat& format) {
            const QRegularExpression re(pattern);
            QRegularExpressionMatchIterator it = re.globalMatch(text);
            while (it.hasNext()) {
                const QRegularExpressionMatch match = it.next();
                setFormat(match.capturedStart(), match.capturedLength(), format);
            }
        };

        QTextCharFormat headingFmt;
        headingFmt.setFontWeight(QFont::Bold);
        headingFmt.setForeground(skin.accent);
        QTextCharFormat quoteFmt;
        quoteFmt.setFontItalic(true);
        quoteFmt.setForeground(skin.panelMuted);
        QTextCharFormat dimFmt;
        dimFmt.setForeground(skin.rulerText);
        QTextCharFormat listFmt;
        listFmt.setForeground(skin.accent);
        listFmt.setFontWeight(QFont::Bold);
        QTextCharFormat linkFmt;
        linkFmt.setForeground(skin.accent);
        linkFmt.setFontUnderline(true);
        QTextCharFormat codeInline;
        codeInline.setFontFamilies({QStringLiteral("Consolas"), QStringLiteral("Courier New")});
        codeInline.setForeground(skin.accent);
        codeInline.setBackground(QColor(0, 0, 0, 14));
        QTextCharFormat boldFmt;
        boldFmt.setFontWeight(QFont::Bold);
        QTextCharFormat italicFmt;
        italicFmt.setFontItalic(true);
        QTextCharFormat strikeFmt;
        strikeFmt.setFontStrikeOut(true);

        apply(QStringLiteral("^#{1,6}\\s+.*$"), headingFmt);
        apply(QStringLiteral("^\\s*>.*$"), quoteFmt);
        apply(QStringLiteral("^\\s*(?:---+|\\*\\*\\*+|___+)\\s*$"), dimFmt);
        apply(QStringLiteral("^\\s*(?:[-*+]\\s+\\[[ xX]\\]|[-*+]|\\d+[.)])\\s"), listFmt);
        apply(QStringLiteral("`[^`\\n]+`"), codeInline);
        apply(QStringLiteral("!\\[[^\\]]*\\]\\([^\\)]+\\)"), linkFmt);
        apply(QStringLiteral("\\[[^\\]]+\\]\\([^\\)]+\\)"), linkFmt);
        apply(QStringLiteral("\\*\\*[^*\\n]+\\*\\*"), boldFmt);
        apply(QStringLiteral("~~[^~\\n]+~~"), strikeFmt);
        apply(QStringLiteral("(?<!\\*)\\*(?!\\*)[^*\\n]+\\*(?!\\*)"), italicFmt);
    }

private:
    bool m_dark = false;
};

} // namespace

DiaryMarkdownSource::DiaryMarkdownSource(QWidget* parent) : QPlainTextEdit(parent) {
    setFrameShape(QFrame::NoFrame);
    setLineWrapMode(QPlainTextEdit::WidgetWidth);
    m_lineArea = new DiaryLineNumberArea(this);
    connect(this, &QPlainTextEdit::blockCountChanged, this, [this]() {
        updateLineNumberAreaGeometry();
    });
    connect(this, &QPlainTextEdit::updateRequest, this, [this](const QRect& rect, int dy) {
        if (dy != 0) m_lineArea->scroll(0, dy);
        else m_lineArea->update(0, rect.y(), m_lineArea->width(), rect.height());
        if (rect.contains(viewport()->rect())) updateLineNumberAreaGeometry();
    });
    connect(this, &QPlainTextEdit::cursorPositionChanged, this, [this]() { m_lineArea->update(); });
    updateLineNumberAreaGeometry();
}

int DiaryMarkdownSource::lineNumberAreaWidth() const {
    int digits = 2;
    int maxNumber = qMax(1, blockCount());
    while (maxNumber >= 100) {
        maxNumber /= 10;
        ++digits;
    }
    return 12 + fontMetrics().horizontalAdvance(QLatin1Char('9')) * qMax(digits, 2);
}

void DiaryMarkdownSource::updateLineNumberAreaGeometry() {
    const int width = lineNumberAreaWidth();
    setViewportMargins(width, 0, 0, 0);
    const QRect cr = contentsRect();
    m_lineArea->setGeometry(QRect(cr.left(), cr.top(), width, cr.height()));
}

void DiaryMarkdownSource::paintLineNumbers(QPaintEvent* event) {
    QPainter painter(m_lineArea);
    const DiarySkinColors skin = DiarySkin::current();
    painter.fillRect(event->rect(), skin.attachBg);
    painter.setPen(QPen(skin.pageBorder, 1.0));
    painter.drawLine(m_lineArea->width() - 1, event->rect().top(),
                     m_lineArea->width() - 1, event->rect().bottom());
    QFont numberFont = font();
    numberFont.setPointSizeF(qMax(7.0, numberFont.pointSizeF() - 1.5));
    painter.setFont(numberFont);
    const QFontMetrics metrics(numberFont);
    QTextBlock block = firstVisibleBlock();
    int blockNumber = block.blockNumber();
    int top = qRound(blockBoundingGeometry(block).translated(contentOffset()).top());
    int bottom = top + qRound(blockBoundingRect(block).height());
    const QTextBlock currentBlock = textCursor().block();
    while (block.isValid() && top <= event->rect().bottom()) {
        if (block.isVisible() && bottom >= event->rect().top()) {
            painter.setPen(block == currentBlock ? skin.accent : skin.treeMuted);
            painter.drawText(0, top, m_lineArea->width() - 6, metrics.height(), Qt::AlignRight,
                             QString::number(blockNumber + 1));
        }
        block = block.next();
        top = bottom;
        bottom = top + qRound(blockBoundingRect(block).height());
        ++blockNumber;
    }
}

void DiaryMarkdownSource::resizeEvent(QResizeEvent* event) {
    QPlainTextEdit::resizeEvent(event);
    updateLineNumberAreaGeometry();
}

DiaryMarkdownEditor::DiaryMarkdownEditor(QWidget* parent) : ElWidget(parent) {
    m_source = new DiaryMarkdownSource(this);
    m_source->setTabStopDistance(QFontMetricsF(dialogFont(13)).averageCharWidth() * 4);
    m_source->setPlaceholderText(QStringLiteral("在这里用 Markdown 书写今天..."));
    m_preview = new ElMarkdown(QString(), this);
    m_preview->setShowToolbar(false);
    m_preview->setMarkdownFontSize(14);
    m_highlighter = new DiaryMarkdownHighlighter(m_source->document());
    connect(m_source, &QPlainTextEdit::textChanged, this, [this]() {
        updatePreview();
        emit textChanged();
    });
    connect(m_source, &QPlainTextEdit::cursorPositionChanged, this, [this]() {
        updateCurrentLineHighlight();
    });
    connect(ElTheme::notifier(), &ElThemeNotifier::changed, this, [this]() {
        applyStyle();
        update();
    });
    applyStyle();
}

void DiaryMarkdownEditor::setMarkdown(const QString& text) {
    if (m_source->toPlainText() == text) {
        updatePreview();
        updateCurrentLineHighlight();
        return;
    }
    QSignalBlocker blocker(m_source);
    m_source->setPlainText(text);
    updatePreview();
    updateCurrentLineHighlight();
}

QString DiaryMarkdownEditor::markdown() const {
    return m_source->toPlainText();
}

void DiaryMarkdownEditor::setPreviewVisible(bool visible) {
    if (m_previewVisible == visible) return;
    m_previewVisible = visible;
    m_preview->setVisible(visible);
    layoutChildren();
    update();
}

void DiaryMarkdownEditor::setZoomPercent(int percent) {
    m_zoom = qBound(50, percent, 200);
    applyStyle();
    emit zoomChanged(m_zoom);
}

void DiaryMarkdownEditor::setWarmPaper(bool warm) {
    m_warmPaper = warm;
    applyStyle();
    update();
}

void DiaryMarkdownEditor::setBaseDirectory(const QString& directory) {
    if (m_baseDirectory == directory) return;
    m_baseDirectory = directory;
    m_preview->setBaseDirectory(directory);
    updatePreview();
}

void DiaryMarkdownEditor::insertText(const QString& text) {
    m_source->insertPlainText(text);
    m_source->setFocus();
}

void DiaryMarkdownEditor::applyStyle() {
    const DiarySkinColors skin = DiarySkin::current();
    const QColor page = m_warmPaper ? QColor(0xFD, 0xF6, 0xE3) : skin.pageBg;
    const int fontPx = qBound(10, qRound(13.0 * m_zoom / 100.0), 28);
    QFont font = dialogFont(fontPx);
    font.setFamily(QStringLiteral("Consolas"));
    m_source->setFont(font);
    m_source->setStyleSheet(QStringLiteral(
        "QPlainTextEdit { background-color: %1; color: %2; border: none; padding: 12px 10px; "
        "selection-background-color: %3; selection-color: %4; }"
        "QScrollBar:vertical { background: %5; width: 14px; margin: 0; }"
        "QScrollBar::handle:vertical { background: %6; border-radius: 6px; min-height: 32px; margin: 2px; }"
        "QScrollBar::add-line:vertical, QScrollBar::sub-line:vertical { height: 0; }")
        .arg(page.name(), skin.editorText.name(), skin.editorSelectionBg.name(),
             skin.editorSelectionText.name(), skin.scrollTrack.name(), skin.scrollThumb.name()));
    m_source->updateLineNumberAreaGeometry();
    m_preview->setBaseDirectory(m_baseDirectory);
    m_preview->setMarkdownFontSize(qBound(10.0, 14.0 * m_zoom / 100.0, 30.0));
    if (m_highlighter != nullptr) {
        if (auto* codeHighlighter = dynamic_cast<DiaryMarkdownHighlighter*>(m_highlighter)) {
            codeHighlighter->setDarkPalette(page.lightness() < 128);
        }
        m_highlighter->rehighlight();
    }
    updateCurrentLineHighlight();
}

void DiaryMarkdownEditor::updatePreview() {
    m_preview->setBaseDirectory(m_baseDirectory);
    m_preview->setMarkdown(m_source->toPlainText());
}

void DiaryMarkdownEditor::updateCurrentLineHighlight() {
    const DiarySkinColors skin = DiarySkin::current();
    QTextEdit::ExtraSelection selection;
    selection.format.setBackground(skin.pageBg.lightness() < 128 ? QColor(255, 255, 255, 18)
                                                                   : QColor(0, 0, 0, 12));
    selection.format.setProperty(QTextFormat::FullWidthSelection, true);
    selection.cursor = m_source->textCursor();
    selection.cursor.clearSelection();
    QList<QTextEdit::ExtraSelection> selections;
    selections.append(selection);
    m_source->setExtraSelections(selections);
}

void DiaryMarkdownEditor::layoutChildren() {
    const double gap = 1;
    const QRectF full = rect().adjusted(0, 0, 0, -1);
    if (m_previewVisible) {
        const double half = (full.width() - gap) / 2.0;
        m_source->setGeometry(int(full.left()), int(full.top()), int(half), int(full.height()));
        m_preview->setGeometry(int(full.left() + half + gap), int(full.top()),
                               int(full.width() - half - gap), int(full.height()));
    } else {
        m_source->setGeometry(full.toRect());
    }
}

void DiaryMarkdownEditor::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    const QColor page = m_warmPaper ? QColor(0xFD, 0xF6, 0xE3) : skin.pageBg;
    painter->fillRect(rect(), page);
    if (m_previewVisible) {
        painter->setPen(QPen(skin.pageBorder, 1.0));
        painter->drawLine(QPointF(width() / 2.0, 0), QPointF(width() / 2.0, height()));
    }
    painter->setPen(QPen(skin.pageBorder, 1.0));
    painter->drawLine(QPointF(0, height() - 0.5), QPointF(width(), height() - 0.5));
}

void DiaryMarkdownEditor::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    layoutChildren();
}

void DiaryMarkdownEditor::onThemeChanged() {
    applyStyle();
    update();
}

void DiaryMarkdownEditor::wheelEvent(QWheelEvent* event) {
    if (event->modifiers() & Qt::ControlModifier) {
        setZoomPercent(m_zoom + (event->angleDelta().y() >= 0 ? 10 : -10));
        event->accept();
        return;
    }
    ElWidget::wheelEvent(event);
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryMemoForm
// ═══════════════════════════════════════════════════════════════════════════

DiaryMemoForm::DiaryMemoForm(QWidget* parent) : ElWidget(parent) {
    m_title = new ElInput(QString(), this);
    m_title->setPlaceholder(QStringLiteral("备忘标题"));
    m_content = new ElInput(QString(), this);
    m_content->setInputType(ElInputType::TextArea);
    m_content->setRows(3);
    m_content->setPlaceholder(QStringLiteral("备忘内容"));
    m_date = new ElInput(QDate::currentDate().toString(QStringLiteral("yyyy-MM-dd")), this);
    m_time = new ElInput(QStringLiteral("09:00"), this);
    m_repeat = new ElSelect(this);
    m_repeat->setOptions({
        ElSelectOption(QStringLiteral("不重复"), QStringLiteral("0")),
        ElSelectOption(QStringLiteral("每天"), QStringLiteral("1")),
        ElSelectOption(QStringLiteral("每周"), QStringLiteral("2")),
        ElSelectOption(QStringLiteral("每月"), QStringLiteral("3")),
        ElSelectOption(QStringLiteral("每年"), QStringLiteral("4")),
    });
    m_repeat->setValue(QStringLiteral("0"));
    m_remind = new ElInput(QStringLiteral("0"), this);
    m_remind->setPlaceholder(QStringLiteral("提前分钟"));
    m_enabled = new ElSwitch(true, this);
    m_save = new ElButton(QStringLiteral("保存"), this);
    m_save->setButtonType(ElButtonType::Primary);
    m_delete = new ElButton(QStringLiteral("删除"), this);
    m_delete->setButtonType(ElButtonType::Danger);
    m_cancel = new ElButton(QStringLiteral("取消"), this);
    connect(m_save, &ElButton::clicked, this, &DiaryMemoForm::saveRequested);
    connect(m_delete, &ElButton::clicked, this, &DiaryMemoForm::deleteRequested);
    connect(m_cancel, &ElButton::clicked, this, &DiaryMemoForm::cancelled);
    setMinimumSize(400, 280);
}

void DiaryMemoForm::reset() {
    m_editing = false;
    m_title->setText(QString());
    m_content->setText(QString());
    m_date->setText(QDate::currentDate().toString(QStringLiteral("yyyy-MM-dd")));
    m_time->setText(QStringLiteral("09:00"));
    m_repeat->setValue(QStringLiteral("0"));
    m_remind->setText(QStringLiteral("0"));
    m_enabled->setChecked(true);
    m_delete->setEnabled(false);
}

void DiaryMemoForm::setDate(const QDate& date) {
    if (date.isValid()) m_date->setText(date.toString(QStringLiteral("yyyy-MM-dd")));
}

void DiaryMemoForm::setMemo(const DiaryMemo& memo) {
    m_editing = true;
    m_title->setText(memo.title);
    m_content->setText(memo.content);
    m_date->setText(memo.when.date().toString(QStringLiteral("yyyy-MM-dd")));
    m_time->setText(memo.when.time().toString(QStringLiteral("HH:mm")));
    m_repeat->setValue(QString::number(memo.repeat));
    m_remind->setText(QString::number(memo.remindMinutes));
    m_enabled->setChecked(memo.enabled);
    m_delete->setEnabled(true);
}

QString DiaryMemoForm::title() const { return m_title->text().trimmed(); }
QString DiaryMemoForm::content() const { return m_content->text().trimmed(); }

QDate DiaryMemoForm::date() const {
    const QDate parsed = QDate::fromString(m_date->text().trimmed(), QStringLiteral("yyyy-MM-dd"));
    return parsed.isValid() ? parsed : QDate::currentDate();
}

QTime DiaryMemoForm::time() const {
    QTime parsed = QTime::fromString(m_time->text().trimmed(), QStringLiteral("HH:mm"));
    if (!parsed.isValid()) parsed = QTime(9, 0);
    return parsed;
}

int DiaryMemoForm::repeat() const { return qMax(0, m_repeat->value().toInt()); }
int DiaryMemoForm::remindMinutes() const { return qMax(0, m_remind->text().trimmed().toInt()); }
bool DiaryMemoForm::enabled() const { return m_enabled->isChecked(); }

void DiaryMemoForm::paintContent(QPainter* painter) {
    const DiarySkinColors skin = DiarySkin::current();
    painter->fillRect(rect(), skin.dialogBg);
    const QFont labelFont = dialogFont(12);
    drawLabel(painter, QRectF(0, 16, 86, 26), QStringLiteral("标题"), labelFont, skin.panelText);
    drawLabel(painter, QRectF(0, 54, 86, 22), QStringLiteral("内容"), labelFont, skin.panelText);
    drawLabel(painter, QRectF(0, 144, 86, 26), QStringLiteral("日期 / 时间"), labelFont, skin.panelText);
    drawLabel(painter, QRectF(0, 182, 86, 26), QStringLiteral("重复"), labelFont, skin.panelText);
    drawLabel(painter, QRectF(224, 182, 70, 26), QStringLiteral("提前(分)"), dialogFont(11), skin.panelText);
    drawLabel(painter, QRectF(0, 218, 86, 22), QStringLiteral("启用提醒"), labelFont, skin.panelText);
}

void DiaryMemoForm::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    const double left = 86;
    m_title->setGeometry(int(left), 14, int(width() - left), 30);
    m_content->setGeometry(int(left), 52, int(width() - left), 78);
    m_date->setGeometry(int(left), 142, 116, 30);
    m_time->setGeometry(int(left + 124), 142, 82, 30);
    m_repeat->setGeometry(int(left), 180, 126, 30);
    m_remind->setGeometry(294, 180, 74, 30);
    m_enabled->setGeometry(int(left), 218, 44, 22);
    const double buttonY = height() - 34;
    m_save->setGeometry(int(width() - 230), int(buttonY), 70, 30);
    m_delete->setGeometry(int(width() - 154), int(buttonY), 70, 30);
    m_cancel->setGeometry(int(width() - 78), int(buttonY), 70, 30);
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryReaderWindow
// ═══════════════════════════════════════════════════════════════════════════

DiaryReaderWindow::DiaryReaderWindow(QWidget* parent) : QWidget(parent, Qt::Window) {
    setWindowTitle(QStringLiteral("独立阅读 - ElDiary"));
    resize(720, 640);
    m_zoomOut = new ElButton(QStringLiteral("缩小"), this);
    m_zoomIn = new ElButton(QStringLiteral("放大"), this);
    m_exportPdf = new ElButton(QStringLiteral("导出 PDF"), this);
    m_richText = new DiaryRichText(this);
    m_richText->setToolbar(false);
    if (m_richText->editor() != nullptr) {
        m_richText->editor()->setReadOnly(true);
        m_richText->editor()->setVerticalScrollBarPolicy(Qt::ScrollBarAsNeeded);
    }
    connect(m_zoomOut, &ElButton::clicked, this, [this]() { setZoomPercent(m_zoom - 10); });
    connect(m_zoomIn, &ElButton::clicked, this, [this]() { setZoomPercent(m_zoom + 10); });
    connect(m_exportPdf, &ElButton::clicked, this, [this]() {
        if (!m_entryId.isEmpty()) emit exportPdfRequested(m_entryId);
    });
    connect(m_richText, &DiaryRichText::zoomChanged, this, [this](int percent) { m_zoom = percent; });
    setStyleSheet(QStringLiteral("QWidget { background-color: #D7E3F4; }"));
}

void DiaryReaderWindow::setEntry(const DiaryEntry& entry) {
    m_entryId = entry.id;
    setWindowTitle(QStringLiteral("独立阅读 - %1").arg(entry.title));
    const QString html = entry.markdown ? DiaryNotebook::markdownToHtml(entry.html) : entry.html;
    m_richText->setBaseDirectory(m_baseDirectory);
    m_richText->setHtml(html);
    m_richText->syncImageResources();
    if (m_richText->editor() != nullptr) {
        m_richText->editor()->setReadOnly(true);
        QTextCursor cursor = m_richText->editor()->textCursor();
        cursor.movePosition(QTextCursor::Start);
        m_richText->editor()->setTextCursor(cursor);
        m_richText->editor()->verticalScrollBar()->setValue(0);
    }
    m_richText->applyPageStyle();
}

void DiaryReaderWindow::setBaseDirectory(const QString& directory) {
    m_baseDirectory = directory;
    m_richText->setBaseDirectory(directory);
}

void DiaryReaderWindow::setZoomPercent(int percent) {
    m_zoom = qBound(50, percent, 200);
    m_richText->setZoomPercent(m_zoom);
}

void DiaryReaderWindow::keyPressEvent(QKeyEvent* event) {
    if (event->key() == Qt::Key_Escape) {
        close();
        event->accept();
        return;
    }
    if (event->modifiers() & Qt::ControlModifier) {
        if (event->key() == Qt::Key_Plus || event->key() == Qt::Key_Equal) {
            setZoomPercent(m_zoom + 10);
            return;
        }
        if (event->key() == Qt::Key_Minus) {
            setZoomPercent(m_zoom - 10);
            return;
        }
    }
    QWidget::keyPressEvent(event);
}

void DiaryReaderWindow::resizeEvent(QResizeEvent* event) {
    QWidget::resizeEvent(event);
    m_zoomOut->setGeometry(12, 8, 64, 28);
    m_zoomIn->setGeometry(84, 8, 64, 28);
    m_exportPdf->setGeometry(156, 8, 88, 28);
    m_richText->setGeometry(0, 44, width(), height() - 44);
}

// ═══════════════════════════════════════════════════════════════════════════
// DiaryImageViewer
// ═══════════════════════════════════════════════════════════════════════════

DiaryImageViewer::DiaryImageViewer(QWidget* parent) : QWidget(parent, Qt::Window) {
    setWindowTitle(QStringLiteral("图片查看 - ElDiary"));
    resize(800, 600);
    setMouseTracking(true);
}

bool DiaryImageViewer::loadImage(const QString& path) {
    QImage image(path);
    if (image.isNull()) return false;
    m_image = image;
    setWindowTitle(QStringLiteral("图片查看 - %1 (%2×%3)").arg(QFileInfo(path).fileName())
                       .arg(image.width()).arg(image.height()));
    update();
    return true;
}

void DiaryImageViewer::setZoomPercent(int percent) {
    m_zoom = qBound(10, percent, 800);
    update();
}

void DiaryImageViewer::rotate(int degrees) {
    m_rotation = (m_rotation + degrees) % 360;
    update();
}

void DiaryImageViewer::paintEvent(QPaintEvent*) {
    QPainter painter(this);
    painter.fillRect(rect(), QColor(32, 34, 38));
    if (m_image.isNull()) {
        painter.setPen(QColor(200, 204, 212));
        painter.drawText(rect(), Qt::AlignCenter, QStringLiteral("没有可显示的图片"));
        return;
    }
    const double scale = m_zoom / 100.0;
    painter.save();
    painter.translate(width() / 2.0, height() / 2.0);
    painter.rotate(m_rotation);
    painter.scale(scale, scale);
    const QRectF target(-m_image.width() / 2.0, -m_image.height() / 2.0, m_image.width(), m_image.height());
    painter.drawImage(target, m_image);
    painter.restore();
}

void DiaryImageViewer::wheelEvent(QWheelEvent* event) {
    const int delta = event->angleDelta().y() >= 0 ? 10 : -10;
    setZoomPercent(m_zoom + delta);
    event->accept();
}

void DiaryImageViewer::keyPressEvent(QKeyEvent* event) {
    switch (event->key()) {
    case Qt::Key_Escape:
        close();
        return;
    case Qt::Key_Plus:
    case Qt::Key_Equal:
        setZoomPercent(m_zoom + 10);
        return;
    case Qt::Key_Minus:
        setZoomPercent(m_zoom - 10);
        return;
    case Qt::Key_0:
        setZoomPercent(100);
        m_rotation = 0;
        update();
        return;
    case Qt::Key_R:
        rotate(90);
        return;
    default:
        QWidget::keyPressEvent(event);
    }
}

} // namespace DiaryUi
