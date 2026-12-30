#include "ElPlus/ElLayout.h"
#include "ElPlus/ElIcons.h"

#include <QBoxLayout>
#include <QGridLayout>
#include <QMouseEvent>
#include <QPainter>

namespace ElPlus {

namespace {
const ElColor kTransparent(0, 0, 0, 0);

double scalar(const ElWidget* w, const QString& key) {
    const ElTokenValue value = w->token(key);
    return value.kind == ElTokenKind::Number ? value.number
         : value.kind == ElTokenKind::Thickness ? value.thickness.left : 0.0;
}
} // namespace

// ── ElCol ──────────────────────────────────────────────────────────────────
ElCol::ElCol(int span, int offset, QWidget* parent)
    : ElWidget(parent), m_span(qBound(0, span, 24)), m_offset(qBound(0, offset, 24)) {
    auto* layout = new QVBoxLayout(this);
    layout->setContentsMargins(0, 0, 0, 0);
    layout->setSpacing(0);
    m_layout = layout;
    setSizePolicy(QSizePolicy::Preferred, QSizePolicy::Preferred);
}

void ElCol::setSpan(int span) { m_span = qBound(0, span, 24); updateGeometry(); }
void ElCol::setOffset(int offset) { m_offset = qBound(0, offset, 24); updateGeometry(); }

QWidget* ElCol::add(QWidget* widget, int stretch) {
    if (widget != nullptr) {
        m_layout->addWidget(widget, stretch);
    }
    return widget;
}

QSize ElCol::sizeHint() const {
    const QSize hint = m_layout != nullptr ? m_layout->sizeHint() : QSize();
    return hint.isValid() ? hint : QSize(0, 0);
}

void ElCol::paintContent(QPainter* painter) { Q_UNUSED(painter); }

// ── ElRow ──────────────────────────────────────────────────────────────────
ElRow::ElRow(int gutter, bool wrap, QWidget* parent)
    : ElWidget(parent), m_gutter(qMax(0, gutter)), m_wrap(wrap) {
    m_grid = new QGridLayout(this);
    m_grid->setContentsMargins(0, 0, 0, 0);
    m_grid->setHorizontalSpacing(m_gutter);
    m_grid->setVerticalSpacing(m_gutter);
    for (int column = 0; column < 24; ++column) {
        m_grid->setColumnStretch(column, 1);
    }
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Preferred);
}

void ElRow::setGutter(int gutter) {
    m_gutter = qMax(0, gutter);
    m_grid->setHorizontalSpacing(m_gutter);
    m_grid->setVerticalSpacing(m_gutter);
}

ElCol* ElRow::add(ElCol* col) {
    if (col == nullptr) {
        return nullptr;
    }
    const int span = qMax(1, col->span());
    if (m_wrap && m_cursor + col->offset() + span > 24 && m_cursor > 0) {
        m_row += 1;
        m_cursor = 0;
    }
    m_grid->addWidget(col, m_row, m_cursor + col->offset(), 1, span);
    m_cursor += col->offset() + span;
    if (m_cursor >= 24) {
        m_row += 1;
        m_cursor = 0;
    }
    return col;
}

ElCol* ElRow::addWidget(QWidget* widget, int span, int offset) {
    auto* col = new ElCol(span, offset, this);
    col->add(widget);
    return add(col);
}

QSize ElRow::sizeHint() const {
    const QSize hint = m_grid != nullptr ? m_grid->sizeHint() : QSize();
    return hint.isValid() ? hint : QSize(0, 0);
}

void ElRow::paintContent(QPainter* painter) { Q_UNUSED(painter); }

// ── ElContainer ────────────────────────────────────────────────────────────
ElContainer::ElContainer(ElDirection direction, QWidget* parent)
    : ElWidget(parent), m_direction(direction) {
    auto* layout = new QBoxLayout(
        direction == ElDirection::Horizontal ? QBoxLayout::LeftToRight : QBoxLayout::TopToBottom, this);
    layout->setContentsMargins(0, 0, 0, 0);
    layout->setSpacing(0);
    m_layout = layout;
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Expanding);
}

void ElContainer::setDirection(ElDirection direction) {
    if (m_direction == direction) {
        return;
    }
    m_direction = direction;
    m_layout->setDirection(direction == ElDirection::Horizontal ? QBoxLayout::LeftToRight
                                                                : QBoxLayout::TopToBottom);
}

QWidget* ElContainer::add(QWidget* widget, int stretch) {
    if (widget != nullptr) {
        m_layout->addWidget(widget, stretch);
    }
    return widget;
}

void ElContainer::addStretch(int stretch) { m_layout->addStretch(stretch); }

QSize ElContainer::sizeHint() const {
    const QSize hint = m_layout != nullptr ? m_layout->sizeHint() : QSize();
    return hint.isValid() ? hint : QSize(120, 40);
}

void ElContainer::paintContent(QPainter* painter) { Q_UNUSED(painter); }

// ── Header / Footer / Aside / Main ─────────────────────────────────────────
ElHeader::ElHeader(QWidget* parent) : ElWidget(parent) {
    auto* layout = new QHBoxLayout(this);
    layout->setContentsMargins(0, 0, 0, 0);
    const ElThickness padding = tokenThickness(QStringLiteral("ElLayoutHeaderPadding"));
    layout->setContentsMargins(qRound(padding.left), qRound(padding.top),
                               qRound(padding.right), qRound(padding.bottom));
    m_layout = layout;
    setFixedHeight(qRound(tokenNumber(QStringLiteral("ElLayoutHeaderHeight"))));
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Fixed);
}

QWidget* ElHeader::add(QWidget* widget, int stretch) {
    if (widget != nullptr) m_layout->addWidget(widget, stretch);
    return widget;
}

QSize ElHeader::sizeHint() const {
    return QSize(400, qRound(tokenNumber(QStringLiteral("ElLayoutHeaderHeight"))));
}

void ElHeader::paintContent(QPainter* painter) {
    painter->fillRect(rect(), color(QStringLiteral("BgBase")).toQColor());
}

ElFooter::ElFooter(QWidget* parent) : ElWidget(parent) {
    auto* layout = new QHBoxLayout(this);
    const ElThickness padding = tokenThickness(QStringLiteral("ElLayoutFooterPadding"));
    layout->setContentsMargins(qRound(padding.left), qRound(padding.top),
                               qRound(padding.right), qRound(padding.bottom));
    m_layout = layout;
    setFixedHeight(qRound(tokenNumber(QStringLiteral("ElLayoutFooterHeight"))));
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Fixed);
}

QWidget* ElFooter::add(QWidget* widget, int stretch) {
    if (widget != nullptr) m_layout->addWidget(widget, stretch);
    return widget;
}

QSize ElFooter::sizeHint() const {
    return QSize(400, qRound(tokenNumber(QStringLiteral("ElLayoutFooterHeight"))));
}

void ElFooter::paintContent(QPainter* painter) {
    painter->fillRect(rect(), color(QStringLiteral("BgBase")).toQColor());
}

ElAside::ElAside(QWidget* parent) : ElWidget(parent) {
    auto* layout = new QVBoxLayout(this);
    const ElThickness padding = tokenThickness(QStringLiteral("ElLayoutAsidePadding"));
    layout->setContentsMargins(qRound(padding.left), qRound(padding.top),
                               qRound(padding.right), qRound(padding.bottom));
    m_layout = layout;
    setFixedWidth(qRound(tokenNumber(QStringLiteral("ElLayoutAsideWidth"))));
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Expanding);
}

QWidget* ElAside::add(QWidget* widget, int stretch) {
    if (widget != nullptr) m_layout->addWidget(widget, stretch);
    return widget;
}

QSize ElAside::sizeHint() const {
    return QSize(qRound(tokenNumber(QStringLiteral("ElLayoutAsideWidth"))), 400);
}

void ElAside::paintContent(QPainter* painter) {
    painter->fillRect(rect(), color(QStringLiteral("BgBase")).toQColor());
}

ElMain::ElMain(QWidget* parent) : ElWidget(parent) {
    auto* layout = new QVBoxLayout(this);
    const ElThickness padding = tokenThickness(QStringLiteral("ElLayoutMainPadding"));
    layout->setContentsMargins(qRound(padding.left), qRound(padding.top),
                               qRound(padding.right), qRound(padding.bottom));
    m_layout = layout;
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Expanding);
}

QWidget* ElMain::add(QWidget* widget, int stretch) {
    if (widget != nullptr) m_layout->addWidget(widget, stretch);
    return widget;
}

QSize ElMain::sizeHint() const {
    const QSize hint = m_layout != nullptr ? m_layout->sizeHint() : QSize();
    return hint.isValid() ? hint : QSize(300, 200);
}

void ElMain::paintContent(QPainter* painter) {
    painter->fillRect(rect(), color(QStringLiteral("BgPage")).toQColor());
}

// ── ElSplitter ─────────────────────────────────────────────────────────────
ElSplitter::ElSplitter(ElDirection split, QWidget* parent)
    : ElWidget(parent), m_split(split) {
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Expanding);
    setMouseTracking(true);
}

void ElSplitter::setSplit(ElDirection split) {
    if (m_split == split) return;
    m_split = split;
    layoutPanels();
    update();
}

QWidget* ElSplitter::add(QWidget* widget) {
    if (widget == nullptr) {
        return nullptr;
    }
    widget->setParent(this);
    widget->show();
    m_panels.append(widget);
    layoutPanels();
    updateGeometry();
    return widget;
}

QList<QWidget*> ElSplitter::panels() const {
    QList<QWidget*> result;
    for (const auto& panel : m_panels) {
        if (!panel.isNull()) result.append(panel.data());
    }
    return result;
}

void ElSplitter::setRatio(double ratio) {
    const double clamped = qBound(0.0, ratio, 1.0);
    if (qFuzzyCompare(clamped, m_ratio)) return;
    m_ratio = clamped;
    layoutPanels();
    emit resized(m_ratio);
    update();
}

QSize ElSplitter::sizeHint() const {
    return QSize(320, 220);
}

QRectF ElSplitter::dividerRect() const {
    const double size = tokenNumber(QStringLiteral("ElSplitterDividerSize"));
    const QRectF full(rect());
    if (m_split == ElDirection::Horizontal) {
        const double x = full.left() + (full.width() - size) * m_ratio;
        return QRectF(x, full.top(), size, full.height());
    }
    const double y = full.top() + (full.height() - size) * m_ratio;
    return QRectF(full.left(), y, full.width(), size);
}

void ElSplitter::layoutPanels() {
    const QList<QWidget*> items = panels();
    if (items.isEmpty()) return;
    const QRectF full(rect());
    const double divider = tokenNumber(QStringLiteral("ElSplitterDividerSize"));
    if (m_split == ElDirection::Horizontal) {
        const double usable = qMax(0.0, full.width() - divider);
        const double first = usable * m_ratio;
        items.at(0)->setGeometry(qRound(full.left()), qRound(full.top()),
                                 qRound(first), qRound(full.height()));
        if (items.size() > 1) {
            items.at(1)->setGeometry(qRound(full.left() + first + divider), qRound(full.top()),
                                     qRound(usable - first), qRound(full.height()));
        }
    } else {
        const double usable = qMax(0.0, full.height() - divider);
        const double first = usable * m_ratio;
        items.at(0)->setGeometry(qRound(full.left()), qRound(full.top()),
                                 qRound(full.width()), qRound(first));
        if (items.size() > 1) {
            items.at(1)->setGeometry(qRound(full.left()), qRound(full.top() + first + divider),
                                     qRound(full.width()), qRound(usable - first));
        }
    }
}

void ElSplitter::resizeEvent(QResizeEvent* event) {
    ElWidget::resizeEvent(event);
    layoutPanels();
}

void ElSplitter::paintContent(QPainter* painter) {
    painter->fillRect(rect(), color(QStringLiteral("BgBase")).toQColor());
    const QRectF divider = dividerRect();
    const double radius = tokenNumber(QStringLiteral("ElSplitterDividerRadius"));
    paintBox(painter, divider, color(QStringLiteral("BorderLight")), kTransparent, 0, radius);
}

void ElSplitter::mousePressEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && dividerRect().contains(event->position())) {
        m_dragging = true;
        event->accept();
        return;
    }
    ElWidget::mousePressEvent(event);
}

void ElSplitter::mouseMoveEvent(QMouseEvent* event) {
    if (m_dragging) {
        const QPointF pos = event->position();
        double ratio;
        if (m_split == ElDirection::Horizontal) {
            ratio = (pos.x() - tokenNumber(QStringLiteral("ElSplitterDividerSize")) / 2.0) / qMax(1.0, double(width()));
        } else {
            ratio = (pos.y() - tokenNumber(QStringLiteral("ElSplitterDividerSize")) / 2.0) / qMax(1.0, double(height()));
        }
        setRatio(ratio);
        event->accept();
        return;
    }
    setCursor(m_split == ElDirection::Horizontal ? Qt::SplitHCursor : Qt::SplitVCursor);
    ElWidget::mouseMoveEvent(event);
}

void ElSplitter::mouseReleaseEvent(QMouseEvent* event) {
    m_dragging = false;
    ElWidget::mouseReleaseEvent(event);
}

// ── ElAffix ────────────────────────────────────────────────────────────────
ElAffix::ElAffix(QWidget* parent) : ElWidget(parent) {
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Fixed);
}

void ElAffix::setContent(QWidget* content) {
    if (m_content != nullptr && m_content != content) {
        m_content->setParent(nullptr);
    }
    m_content = content;
    if (content != nullptr) {
        content->setParent(this);
        content->show();
        resizeEvent(nullptr);
    }
    updateGeometry();
    update();
}

void ElAffix::setFixed(bool fixed) {
    if (m_fixed == fixed) return;
    m_fixed = fixed;
    update();
    emit change(m_fixed);
}

QSize ElAffix::sizeHint() const {
    return m_content != nullptr ? m_content->sizeHint() : QSize(80, 32);
}

void ElAffix::resizeEvent(QResizeEvent* event) {
    if (event != nullptr) ElWidget::resizeEvent(event);
    if (m_content != nullptr) {
        m_content->setGeometry(0, 0, width(), height());
    }
}

void ElAffix::paintContent(QPainter* painter) {
    if (m_fixed) {
        paintSurface(painter, QRectF(rect()), color(QStringLiteral("BgBase")),
                     color(QStringLiteral("BorderLight")),
                     tokenThickness(QStringLiteral("ElButtonBorderWidth")).left,
                     tokenNumber(QStringLiteral("ElCornerRadiusBase")),
                     tokenShadow(QStringLiteral("ElPopupShadow")), 0.0);
    }
}

// ── ElBacktop ──────────────────────────────────────────────────────────────
ElBacktop::ElBacktop(QWidget* parent) : ElWidget(parent) {
    setCursor(Qt::PointingHandCursor);
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Fixed);
}

QSize ElBacktop::sizeHint() const {
    const int side = qRound(tokenNumber(QStringLiteral("ElBacktopSize")));
    return QSize(side, side);
}

void ElBacktop::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    const double radius = tokenNumber(QStringLiteral("ElBacktopRadius"));
    const double highlight = tokenNumber(QStringLiteral("ElHighlightOpacity"));
    paintSurface(painter, rect, color(QStringLiteral("Primary")), kTransparent, 0, radius,
                 tokenShadow(QStringLiteral("ElBacktopShadow")),
                 m_hovered ? highlight : highlight * 0.5);
    const double iconSize = tokenNumber(QStringLiteral("ElBacktopIconSize"));
    QRectF iconRect(0, 0, iconSize, iconSize);
    iconRect.moveCenter(rect.center());
    ElIcons::paint(painter, iconRect, QStringLiteral("caret-top"), color(QStringLiteral("White")));
}

void ElBacktop::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && rect().contains(event->position().toPoint())) {
        emit clicked();
        event->accept();
        return;
    }
    ElWidget::mouseReleaseEvent(event);
}

// ── ElScrollbar ────────────────────────────────────────────────────────────
ElScrollbar::ElScrollbar(Qt::Orientation orientation, QWidget* parent)
    : ElWidget(parent), m_orientation(orientation) {
    setSizePolicy(orientation == Qt::Vertical ? QSizePolicy::Fixed : QSizePolicy::Expanding,
                  orientation == Qt::Vertical ? QSizePolicy::Expanding : QSizePolicy::Fixed);
}

void ElScrollbar::setOrientation(Qt::Orientation orientation) {
    m_orientation = orientation;
    updateGeometry();
    update();
}

void ElScrollbar::setValue(int value) {
    const int clamped = qBound(0, value, qMax(0, m_maximum - m_pageStep));
    if (clamped == m_value) return;
    m_value = clamped;
    emit valueChanged(m_value);
    update();
}

void ElScrollbar::setMaximum(int maximum) { m_maximum = qMax(0, maximum); update(); }
void ElScrollbar::setPageStep(int step) { m_pageStep = qMax(1, step); update(); }

QSize ElScrollbar::sizeHint() const {
    const int thickness = qRound(tokenNumber(QStringLiteral("ElSpacingSm")));
    return m_orientation == Qt::Vertical ? QSize(thickness, 180) : QSize(180, thickness);
}

QRectF ElScrollbar::thumbRect() const {
    const QRectF full(rect());
    const int range = qMax(1, m_maximum);
    const double ratio = qMin(1.0, double(m_pageStep) / range);
    const double maxOffset = qMax(1, m_maximum - m_pageStep);
    const double start = qBound(0.0, double(m_value) / maxOffset, 1.0);
    if (m_orientation == Qt::Vertical) {
        const double thumbH = qMax(20.0, full.height() * ratio);
        const double travel = qMax(0.0, full.height() - thumbH);
        return QRectF(full.left(), full.top() + travel * start, full.width(), thumbH);
    }
    const double thumbW = qMax(20.0, full.width() * ratio);
    const double travel = qMax(0.0, full.width() - thumbW);
    return QRectF(full.left() + travel * start, full.top(), thumbW, full.height());
}

void ElScrollbar::paintContent(QPainter* painter) {
    const double radius = tokenNumber(QStringLiteral("ElCornerRadiusBase"));
    paintBox(painter, QRectF(rect()), color(QStringLiteral("FillLight")), kTransparent, 0, radius);
    paintBox(painter, thumbRect(), m_dragging ? color(QStringLiteral("TextSecondary"))
                                              : color(QStringLiteral("Border")),
             kTransparent, 0, radius);
}

void ElScrollbar::mousePressEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton) {
        const QRectF thumb = thumbRect();
        if (thumb.contains(event->position())) {
            m_dragging = true;
            m_dragOffset = m_orientation == Qt::Vertical
                ? event->position().y() - thumb.top() : event->position().x() - thumb.left();
        } else {
            setValue(m_value + (m_orientation == Qt::Vertical
                                    ? (event->position().y() < thumb.top() ? -m_pageStep : m_pageStep)
                                    : (event->position().x() < thumb.left() ? -m_pageStep : m_pageStep)));
        }
        event->accept();
        return;
    }
    ElWidget::mousePressEvent(event);
}

void ElScrollbar::mouseMoveEvent(QMouseEvent* event) {
    if (m_dragging) {
        const QRectF thumb = thumbRect();
        const double travel = m_orientation == Qt::Vertical
            ? height() - thumb.height() : width() - thumb.width();
        if (travel > 0) {
            const double position = m_orientation == Qt::Vertical
                ? event->position().y() - m_dragOffset
                : event->position().x() - m_dragOffset;
            const double ratio = qBound(0.0, position / travel, 1.0);
            setValue(qRound(ratio * (m_maximum - m_pageStep)));
        }
        event->accept();
        return;
    }
    ElWidget::mouseMoveEvent(event);
}

void ElScrollbar::mouseReleaseEvent(QMouseEvent* event) {
    m_dragging = false;
    update();
    ElWidget::mouseReleaseEvent(event);
}

// ── ElToolBar / ElStatusBar ─────────────────────────────────────────────────
ElToolBar::ElToolBar(QWidget* parent) : ElWidget(parent) {
    auto* layout = new QHBoxLayout(this);
    const ElThickness padding = tokenThickness(QStringLiteral("ElToolBarPadding"));
    layout->setContentsMargins(qRound(padding.left), qRound(padding.top),
                               qRound(padding.right), qRound(padding.bottom));
    layout->setSpacing(8);
    m_layout = layout;
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Fixed);
}

QWidget* ElToolBar::add(QWidget* widget, int stretch) {
    if (widget != nullptr) m_layout->addWidget(widget, stretch);
    return widget;
}

void ElToolBar::addSeparator() {
    class Separator : public ElWidget {
    public:
        explicit Separator(QWidget* parent) : ElWidget(parent) {}
    protected:
        void paintContent(QPainter* painter) override {
            painter->fillRect(rect(), color(QStringLiteral("BorderLighter")).toQColor());
        }
    };
    auto* separator = new Separator(this);
    const double thickness = tokenThickness(QStringLiteral("ElToolBarDividerThickness")).left;
    separator->setFixedWidth(qMax(1, qRound(thickness)));
    separator->setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Expanding);
    m_layout->addWidget(separator);
}

void ElToolBar::addStretch(int stretch) { m_layout->addStretch(stretch); }

QSize ElToolBar::sizeHint() const {
    const QSize hint = m_layout != nullptr ? m_layout->sizeHint() : QSize();
    return hint.isValid() ? hint : QSize(300, 40);
}

void ElToolBar::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    paintBox(painter, rect, color(QStringLiteral("BgBase")), color(QStringLiteral("BorderLighter")),
             tokenThickness(QStringLiteral("ElToolBarDividerThickness")).left,
             tokenNumber(QStringLiteral("ElCornerRadiusBase")));
}

ElStatusBar::ElStatusBar(QWidget* parent) : ElWidget(parent) {
    auto* layout = new QHBoxLayout(this);
    const ElThickness padding = tokenThickness(QStringLiteral("ElStatusBarPadding"));
    layout->setContentsMargins(qRound(padding.left), qRound(padding.top),
                               qRound(padding.right), qRound(padding.bottom));
    layout->setSpacing(8);
    m_layout = layout;
    setSizePolicy(QSizePolicy::Expanding, QSizePolicy::Fixed);
}

QWidget* ElStatusBar::add(QWidget* widget, int stretch) {
    if (widget != nullptr) m_layout->addWidget(widget, stretch);
    return widget;
}

void ElStatusBar::addSeparator() {
    class Separator : public ElWidget {
    public:
        explicit Separator(QWidget* parent) : ElWidget(parent) {}
    protected:
        void paintContent(QPainter* painter) override {
            painter->fillRect(rect(), color(QStringLiteral("BorderLighter")).toQColor());
        }
    };
    auto* separator = new Separator(this);
    const double thickness = tokenThickness(QStringLiteral("ElStatusBarDividerThickness")).left;
    separator->setFixedWidth(qMax(1, qRound(thickness)));
    separator->setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Expanding);
    m_layout->addWidget(separator);
}

void ElStatusBar::addStretch(int stretch) { m_layout->addStretch(stretch); }

QSize ElStatusBar::sizeHint() const {
    const QSize hint = m_layout != nullptr ? m_layout->sizeHint() : QSize();
    return hint.isValid() ? hint : QSize(320, 26);
}

void ElStatusBar::paintContent(QPainter* painter) {
    painter->fillRect(rect(), color(QStringLiteral("FillLight")).toQColor());
    const double thickness = tokenThickness(QStringLiteral("ElStatusBarDividerThickness")).left;
    painter->fillRect(QRectF(0, 0, width(), thickness), color(QStringLiteral("BorderLighter")).toQColor());
}

// ── ElSidePanel ────────────────────────────────────────────────────────────
ElSidePanel::ElSidePanel(const QString& title, QWidget* parent)
    : ElWidget(parent), m_title(title) {
    m_bodyLayout = new QVBoxLayout(this);
    const ElThickness padding = tokenThickness(QStringLiteral("ElSidePanelPadding"));
    const ElThickness headerPad = tokenThickness(QStringLiteral("ElSidePanelHeaderPadding"));
    m_bodyLayout->setContentsMargins(qRound(padding.left),
                                     qRound(padding.top + headerPad.top + 24),
                                     qRound(padding.right), qRound(padding.bottom));
    m_bodyLayout->setSpacing(8);
    setSizePolicy(QSizePolicy::Fixed, QSizePolicy::Expanding);
    hide();
}

void ElSidePanel::setTitle(const QString& title) { m_title = title; update(); }

QWidget* ElSidePanel::add(QWidget* widget, int stretch) {
    if (widget != nullptr) m_bodyLayout->addWidget(widget, stretch);
    return widget;
}

void ElSidePanel::open(QWidget* host) {
    if (host != nullptr) {
        setParent(host);
        const int panelW = qRound(tokenNumber(QStringLiteral("ElDrawerDefaultSize")));
        setGeometry(host->width() - panelW, 0, panelW, host->height());
    }
    show();
    raise();
    m_open = true;
    update();
}

void ElSidePanel::closePanel() {
    if (!m_open) return;
    m_open = false;
    hide();
    emit closed();
}

QSize ElSidePanel::sizeHint() const {
    return QSize(qRound(tokenNumber(QStringLiteral("ElDrawerDefaultSize"))), 400);
}

QRectF ElSidePanel::closeRect() const {
    const double margin = tokenThickness(QStringLiteral("ElSidePanelCloseMargin")).left;
    const double size = 18;
    return QRectF(width() - margin - size, margin, size, size);
}

void ElSidePanel::paintContent(QPainter* painter) {
    const QRectF rect = QRectF(this->rect());
    paintSurface(painter, rect, color(QStringLiteral("BgOverlay")), color(QStringLiteral("BorderLight")),
                 tokenThickness(QStringLiteral("ElPopupBorderWidth")).left,
                 tokenNumber(QStringLiteral("ElDrawerRadius")),
                 tokenShadow(QStringLiteral("ElDrawerShadow")),
                 tokenNumber(QStringLiteral("ElHighlightSubtleOpacity")));
    const ElThickness headerPad = tokenThickness(QStringLiteral("ElSidePanelHeaderPadding"));
    const int weight = qRound(scalar(this, QStringLiteral("ElSidePanelTitleFontWeight")));
    const QFont font = makeFont(QStringLiteral("ElDrawerTitleFontSize"), weight);
    const QFontMetricsF metrics(font);
    drawText(painter, QRectF(headerPad.left, headerPad.top,
                             width() - headerPad.left - headerPad.right - 24, metrics.height()),
             m_title, font, color(QStringLiteral("TextPrimary")),
             int(Qt::AlignLeft | Qt::AlignVCenter), true);
    ElIcons::paint(painter, closeRect(), QStringLiteral("close"), color(QStringLiteral("TextSecondary")));
}

void ElSidePanel::mouseReleaseEvent(QMouseEvent* event) {
    if (event->button() == Qt::LeftButton && closeRect().contains(event->position())) {
        closePanel();
        event->accept();
        return;
    }
    ElWidget::mouseReleaseEvent(event);
}

} // namespace ElPlus
