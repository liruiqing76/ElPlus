#pragma once

#include "ElEnums.h"
#include "ElWidget.h"

#include <QPointer>
#include <QTimer>
#include <optional>

class QBoxLayout;

namespace ElPlus {

/**
 * @brief 按钮（对应 ElButton / el-button）。
 *
 * 支持 Type / Plain / Round / Circle / Loading / Text / Icon / Size；
 * 禁用沿用 Qt 原生 setEnabled(false)。投影与高光全部来自令牌。
 */
class ElButton : public ElWidget {
    Q_OBJECT
public:
    explicit ElButton(const QString& text = QString(), QWidget* parent = nullptr);

    QString text() const { return m_text; }
    void setText(const QString& text);
    ElButtonType buttonType() const { return m_type; }
    void setButtonType(ElButtonType type);
    bool isPlain() const { return m_plain; }
    void setPlain(bool plain);
    bool isRound() const { return m_round; }
    void setRound(bool round);
    bool isCircle() const { return m_circle; }
    void setCircle(bool circle);
    bool isLoading() const { return m_loading; }
    void setLoading(bool loading);
    bool isTextButton() const { return m_textButton; }
    void setTextButton(bool textButton);
    QString icon() const { return m_icon; }
    void setIcon(const QString& icon);
    bool autoInsertSpace() const { return m_autoInsertSpace; }
    void setAutoInsertSpace(bool autoInsertSpace);

    QSize sizeHint() const override;

signals:
    /** @brief 按钮被点击（禁用 / loading 时不触发）。 */
    void clicked();

protected:
    void paintContent(QPainter* painter) override;
    void mousePressEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void keyPressEvent(QKeyEvent* event) override;
    void enterEvent(QEnterEvent* event) override;
    void leaveEvent(QEvent* event) override;
    void changeEvent(QEvent* event) override;

private:
    QString displayText() const;
    QString sizeSuffix() const { return sizeVariant(); }
    void tickSpin();

    QString m_text;
    ElButtonType m_type = ElButtonType::Default;
    bool m_plain = false;
    bool m_round = false;
    bool m_circle = false;
    bool m_loading = false;
    bool m_textButton = false;
    bool m_autoInsertSpace = false;
    QString m_icon;
    bool m_pressed = false;
    double m_angle = 0;
    QTimer* m_spinTimer = nullptr;
};

/** @brief 按钮组（对应 ElButtonGroup），横向无间距排列多个按钮。 */
class ElButtonGroup : public ElWidget {
    Q_OBJECT
public:
    explicit ElButtonGroup(QWidget* parent = nullptr);
    ElButton* addButton(ElButton* button);
    QList<ElButton*> buttons() const;
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;

private:
    QBoxLayout* m_layout = nullptr;
};

/** @brief 图标控件（对应 ElIcon / el-icon），支持旋转动画。 */
class ElIcon : public ElWidget {
    Q_OBJECT
public:
    explicit ElIcon(const QString& name = QString(), QWidget* parent = nullptr);

    QString name() const { return m_name; }
    void setName(const QString& name);
    double iconSize() const { return m_iconSize; }
    void setIconSize(double size) { m_iconSize = size; updateGeometry(); update(); }
    std::optional<ElColor> customColor() const { return m_color; }
    void setCustomColor(std::optional<ElColor> color) { m_color = color; update(); }
    bool spin() const { return m_spin; }
    void setSpin(bool spin);
    double effectiveIconSize() const;
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;
    void showEvent(QShowEvent* event) override;
    void hideEvent(QHideEvent* event) override;

private:
    void tick();
    void syncTimer();

    QString m_name;
    double m_iconSize = 0;
    std::optional<ElColor> m_color;
    bool m_spin = false;
    double m_angle = 0;
    QTimer* m_timer = nullptr;
};

/** @brief 文本组件（对应 ElText / el-text）。 */
class ElText : public ElWidget {
    Q_OBJECT
public:
    explicit ElText(const QString& text = QString(), QWidget* parent = nullptr);

    QString text() const { return m_text; }
    void setText(const QString& text);
    std::optional<ElTextType> textType() const { return m_type; }
    void setTextType(std::optional<ElTextType> type);
    bool isBold() const { return m_bold; }
    void setBold(bool bold);
    bool isItalic() const { return m_italic; }
    void setItalic(bool italic);
    bool isUnderline() const { return m_underline; }
    void setUnderline(bool underline);
    bool isTruncated() const { return m_truncated; }
    void setTruncated(bool truncated);
    bool isCopyable() const { return m_copyable; }
    void setCopyable(bool copyable);
    /** @brief 复制文本到系统剪贴板并触发 copied。 */
    void copy();
    QSize sizeHint() const override;

signals:
    /** @brief 文本已复制到剪贴板。 */
    void copied();

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;

private:
    QRectF copyIconRect() const;

    QString m_text;
    std::optional<ElTextType> m_type;
    bool m_bold = false;
    bool m_italic = false;
    bool m_underline = false;
    bool m_truncated = false;
    bool m_copyable = false;
    bool m_copiedRecently = false;
    QRectF m_copyRect;
    QTimer* m_copyTimer = nullptr;
};

/** @brief 标题（对应 ElTitle），level 1~6。 */
class ElTitle : public ElWidget {
    Q_OBJECT
public:
    explicit ElTitle(const QString& text = QString(), int level = 1, QWidget* parent = nullptr);
    QString text() const { return m_text; }
    void setText(const QString& text);
    int level() const { return m_level; }
    void setLevel(int level);
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;

private:
    QString m_text;
    int m_level = 1;
};

/** @brief 段落（对应 ElParagraph）。 */
class ElParagraph : public ElWidget {
    Q_OBJECT
public:
    explicit ElParagraph(const QString& text = QString(), QWidget* parent = nullptr);
    QString text() const { return m_text; }
    void setText(const QString& text);
    std::optional<ElTextType> textType() const { return m_type; }
    void setTextType(std::optional<ElTextType> type);
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;

private:
    QString m_text;
    std::optional<ElTextType> m_type;
};

/** @brief 链接（对应 ElLink）。 */
class ElLink : public ElWidget {
    Q_OBJECT
public:
    explicit ElLink(const QString& text = QString(), const QString& href = QString(),
                    QWidget* parent = nullptr);
    QString text() const { return m_text; }
    void setText(const QString& text);
    QString href() const { return m_href; }
    void setHref(const QString& href) { m_href = href; }
    ElLinkType linkType() const { return m_type; }
    void setLinkType(ElLinkType type);
    bool isUnderline() const { return m_underline; }
    void setUnderline(bool underline);
    QSize sizeHint() const override;

signals:
    /** @brief 链接被点击。 */
    void clicked();

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void enterEvent(QEnterEvent* event) override;
    void leaveEvent(QEvent* event) override;

private:
    QString m_text;
    QString m_href;
    ElLinkType m_type = ElLinkType::Primary;
    bool m_underline = false;
};

/** @brief 分割线（对应 ElDivider），支持文字位置与水平 / 垂直方向。 */
class ElDivider : public ElWidget {
    Q_OBJECT
public:
    explicit ElDivider(const QString& content = QString(), QWidget* parent = nullptr);
    QString content() const { return m_content; }
    void setContent(const QString& content);
    ElDirection direction() const { return m_direction; }
    void setDirection(ElDirection direction);
    ElContentPosition contentPosition() const { return m_position; }
    void setContentPosition(ElContentPosition position);
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;

private:
    QString m_content;
    ElDirection m_direction = ElDirection::Horizontal;
    ElContentPosition m_position = ElContentPosition::Center;
};

/** @brief 间距容器（对应 ElSpace），支持横向 / 纵向与自动换行。 */
class ElSpace : public ElWidget {
    Q_OBJECT
public:
    explicit ElSpace(QWidget* parent = nullptr);
    QWidget* add(QWidget* widget);
    QWidget* addWidget(QWidget* widget) { return add(widget); }
    void addStretch(int stretch = 1);
    bool wrap() const { return m_wrap; }
    void setWrap(bool wrap);
    QList<QWidget*> widgets() const;
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;
    void childEvent(QChildEvent* event) override;

private:
    void relayout();
    double gap() const;
    bool m_wrap = true;
    int m_stretchCount = 0;
};

/** @brief 统计数值（对应 ElStatistic）。 */
class ElStatistic : public ElWidget {
    Q_OBJECT
public:
    explicit ElStatistic(double value = 0, int precision = 0, QWidget* parent = nullptr);
    double value() const { return m_value; }
    void setValue(double value);
    int precision() const { return m_precision; }
    void setPrecision(int precision);
    QString title() const { return m_title; }
    void setTitle(const QString& title);
    QString prefix() const { return m_prefix; }
    void setPrefix(const QString& prefix);
    QString suffix() const { return m_suffix; }
    void setSuffix(const QString& suffix);
    QString displayValue() const;
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;

private:
    double m_value = 0;
    int m_precision = 0;
    QString m_title;
    QString m_prefix;
    QString m_suffix;
};

/** @brief 标签（对应 ElTag / el-tag）。 */
class ElTag : public ElWidget {
    Q_OBJECT
public:
    explicit ElTag(const QString& text = QString(), ElTagType type = ElTagType::Primary,
                   QWidget* parent = nullptr);
    QString text() const { return m_text; }
    void setText(const QString& text);
    ElTagType tagType() const { return m_type; }
    void setTagType(ElTagType type);
    ElTagEffect effect() const { return m_effect; }
    void setEffect(ElTagEffect effect);
    bool isClosable() const { return m_closable; }
    void setClosable(bool closable);
    bool isRound() const { return m_round; }
    void setRound(bool round);
    bool isHit() const { return m_hit; }
    void setHit(bool hit);
    QSize sizeHint() const override;

signals:
    /** @brief 点击标签（非关闭区域）。 */
    void clicked();
    /** @brief 点击关闭按钮。 */
    void closed();

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;

private:
    double closeBoxSize() const;
    QRectF closeRect() const;

    QString m_text;
    ElTagType m_type = ElTagType::Primary;
    ElTagEffect m_effect = ElTagEffect::Light;
    bool m_closable = false;
    bool m_round = false;
    bool m_hit = false;
};

/** @brief 徽标（对应 ElBadge），可包裹任意内容控件。 */
class ElBadge : public ElWidget {
    Q_OBJECT
public:
    explicit ElBadge(const QString& value = QString(), QWidget* parent = nullptr);
    void setContent(QWidget* content);
    QWidget* content() const { return m_content; }
    QString value() const { return m_value; }
    void setValue(const QString& value);
    void setValue(int value);
    int maxValue() const { return m_maxValue; }
    void setMaxValue(int max) { m_maxValue = qMax(0, max); update(); }
    bool isDot() const { return m_dot; }
    void setDot(bool dot);
    bool isHidden() const { return m_hidden; }
    void setHidden(bool hidden);
    bool showZero() const { return m_showZero; }
    void setShowZero(bool show) { m_showZero = show; update(); }
    ElBadgeType badgeType() const { return m_type; }
    void setBadgeType(ElBadgeType type);
    QString displayValue() const;
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;

private:
    QString m_value;
    int m_maxValue = 99;
    bool m_dot = false;
    bool m_hidden = false;
    bool m_showZero = false;
    ElBadgeType m_type = ElBadgeType::Danger;
    QPointer<QWidget> m_content;
};

/** @brief 头像（对应 ElAvatar）。 */
class ElAvatar : public ElWidget {
    Q_OBJECT
public:
    explicit ElAvatar(const QString& text = QString(), QWidget* parent = nullptr);
    QString text() const { return m_text; }
    void setText(const QString& text);
    QString icon() const { return m_icon; }
    void setIcon(const QString& icon);
    ElAvatarShape shape() const { return m_shape; }
    void setShape(ElAvatarShape shape);
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;

private:
    QString m_text;
    QString m_icon;
    ElAvatarShape m_shape = ElAvatarShape::Circle;
};

/** @brief 卡片（对应 ElCard）：头部 + 内容区，支持投影策略。 */
class ElCard : public ElWidget {
    Q_OBJECT
public:
    explicit ElCard(const QString& header = QString(), QWidget* parent = nullptr);
    QString header() const { return m_header; }
    void setHeader(const QString& header);
    ElCardShadow shadow() const { return m_shadow; }
    void setShadow(ElCardShadow shadow);
    QWidget* add(QWidget* widget);
    QBoxLayout* bodyLayout() const { return m_layout; }
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;
    void onThemeChanged() override;

private:
    void updateMargins();
    double headerHeight() const;

    QString m_header;
    ElCardShadow m_shadow = ElCardShadow::Always;
    QBoxLayout* m_layout = nullptr;
};

/** @brief 提示条（对应 ElAlert）。 */
class ElAlert : public ElWidget {
    Q_OBJECT
public:
    explicit ElAlert(const QString& title = QString(), ElAlertType type = ElAlertType::Info,
                     QWidget* parent = nullptr);
    QString title() const { return m_title; }
    void setTitle(const QString& title);
    QString description() const { return m_description; }
    void setDescription(const QString& description);
    ElAlertType alertType() const { return m_type; }
    void setAlertType(ElAlertType type);
    ElAlertEffect effect() const { return m_effect; }
    void setEffect(ElAlertEffect effect);
    bool showIcon() const { return m_showIcon; }
    void setShowIcon(bool show);
    bool isClosable() const { return m_closable; }
    void setClosable(bool closable);
    QString closeText() const { return m_closeText; }
    void setCloseText(const QString& text) { m_closeText = text; updateGeometry(); update(); }
    QSize sizeHint() const override;

signals:
    /** @brief 点击关闭按钮。 */
    void closed();

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void enterEvent(QEnterEvent* event) override;
    void leaveEvent(QEvent* event) override;

private:
    QRectF closeRect() const;

    QString m_title;
    QString m_description;
    ElAlertType m_type = ElAlertType::Info;
    ElAlertEffect m_effect = ElAlertEffect::Light;
    bool m_showIcon = false;
    bool m_closable = false;
    QString m_closeText;
};

/** @brief 空态（对应 ElEmpty）。 */
class ElEmpty : public ElWidget {
    Q_OBJECT
public:
    explicit ElEmpty(const QString& description = QString(), QWidget* parent = nullptr);
    QString description() const { return m_description; }
    void setDescription(const QString& description);
    QString imageIcon() const { return m_icon; }
    void setImageIcon(const QString& icon);
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;

private:
    QString m_description;
    QString m_icon;
};

/** @brief 结果页（对应 ElResult）。 */
class ElResult : public ElWidget {
    Q_OBJECT
public:
    explicit ElResult(const QString& title = QString(), QWidget* parent = nullptr);
    QString title() const { return m_title; }
    void setTitle(const QString& title);
    QString subTitle() const { return m_subTitle; }
    void setSubTitle(const QString& text);
    QString icon() const { return m_icon; }
    void setIcon(const QString& icon);
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;

private:
    QString m_title;
    QString m_subTitle;
    QString m_icon = QStringLiteral("success-filled");
};

/** @brief 进度条（对应 ElProgress），支持线形 / 环形 / 仪表盘。 */
class ElProgress : public ElWidget {
    Q_OBJECT
public:
    explicit ElProgress(double percentage = 0, ElProgressType type = ElProgressType::Line,
                        QWidget* parent = nullptr);
    double percentage() const { return m_percentage; }
    void setPercentage(double percentage);
    ElProgressType progressType() const { return m_type; }
    void setProgressType(ElProgressType type);
    double strokeWidth() const { return m_strokeWidth; }
    void setStrokeWidth(double width);
    ElProgressStatus status() const { return m_status; }
    void setStatus(ElProgressStatus status);
    bool showText() const { return m_showText; }
    void setShowText(bool show);
    bool isTextInside() const { return m_textInside; }
    void setTextInside(bool inside);
    bool isIndeterminate() const { return m_indeterminate; }
    void setIndeterminate(bool indeterminate);
    QString displayText() const;
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;

private:
    ElColor valueColor() const;
    double m_percentage = 0;
    ElProgressType m_type = ElProgressType::Line;
    double m_strokeWidth = 6;
    ElProgressStatus m_status = ElProgressStatus::None;
    bool m_showText = true;
    bool m_textInside = false;
    bool m_indeterminate = false;
};

/** @brief 骨架屏条目（对应 ElSkeletonItem）。 */
class ElSkeletonItem : public ElWidget {
    Q_OBJECT
public:
    enum class Variant { P, Text, H1, H3, H5, Caption, Button, Image, Circle, Rect };
    explicit ElSkeletonItem(Variant variant = Variant::Text, QWidget* parent = nullptr);
    Variant variant() const { return m_variant; }
    void setVariant(Variant variant);
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;

private:
    Variant m_variant = Variant::Text;
};

/** @brief 骨架屏（对应 ElSkeleton）。 */
class ElSkeleton : public ElWidget {
    Q_OBJECT
public:
    explicit ElSkeleton(int rows = 3, QWidget* parent = nullptr);
    int rows() const { return m_rows; }
    void setRows(int rows);
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;

private:
    int m_rows = 3;
};

/** @brief 分段控制器条目（对应 ElSegmentedItem）。 */
class ElSegmentedItem : public ElWidget {
    Q_OBJECT
public:
    explicit ElSegmentedItem(const QString& label = QString(), QWidget* parent = nullptr);
    QString label() const { return m_label; }
    void setLabel(const QString& label);
    bool isSelected() const { return m_selected; }
    void setSelected(bool selected);
    bool isItemDisabled() const { return m_itemDisabled; }
    void setItemDisabled(bool disabled);
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;

private:
    QString m_label;
    bool m_selected = false;
    bool m_itemDisabled = false;
};

/** @brief 分段控制器（对应 ElSegmented）。 */
class ElSegmented : public ElWidget {
    Q_OBJECT
public:
    explicit ElSegmented(const QStringList& items = QStringList(), QWidget* parent = nullptr);
    void setItems(const QStringList& items);
    QStringList items() const { return m_items; }
    int selectedIndex() const { return m_selectedIndex; }
    void setSelectedIndex(int index);
    QSize sizeHint() const override;

signals:
    /** @brief 选中项变化。 */
    void selectionChanged(int index);

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void keyPressEvent(QKeyEvent* event) override;

private:
    QList<QRectF> itemRects() const;

    QStringList m_items;
    QList<bool> m_disabled;
    int m_selectedIndex = 0;
};

/** @brief 键盘按键 / 键帽（对应 ElKbd）。 */
class ElKbd : public ElWidget {
    Q_OBJECT
public:
    explicit ElKbd(const QString& text = QString(), QWidget* parent = nullptr);
    QString text() const { return m_text; }
    void setText(const QString& text);
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;

private:
    QString m_text;
};

/** @brief 单行公告条（对应 ElNoticeBar）。 */
class ElNoticeBar : public ElWidget {
    Q_OBJECT
public:
    explicit ElNoticeBar(const QString& text = QString(), ElAlertType type = ElAlertType::Info,
                         QWidget* parent = nullptr);
    QString text() const { return m_text; }
    void setText(const QString& text);
    ElAlertType noticeType() const { return m_type; }
    void setNoticeType(ElAlertType type);
    bool showIcon() const { return m_showIcon; }
    void setShowIcon(bool show);
    bool isClosable() const { return m_closable; }
    void setClosable(bool closable);
    QSize sizeHint() const override;

signals:
    /** @brief 点击关闭按钮（随后隐藏自身）。 */
    void closed();

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;

private:
    QRectF closeRect() const;

    QString m_text;
    ElAlertType m_type = ElAlertType::Info;
    bool m_showIcon = true;
    bool m_closable = false;
};

} // namespace ElPlus
