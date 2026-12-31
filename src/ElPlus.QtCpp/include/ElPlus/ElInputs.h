#pragma once

#include "ElEnums.h"
#include "ElWidget.h"

#include <QColor>
#include <QList>
#include <QPointer>
#include <QSet>
#include <QStringList>

class QDragEnterEvent;
class QDragMoveEvent;
class QDropEvent;
class QLineEdit;
class QFocusEvent;
class QMouseEvent;
class QPlainTextEdit;

namespace ElPlus {

/**
 * @brief 输入框（对应 ElInput）：支持密码、文本域、清除、字数统计与前后缀图标。
 *
 * 内部嵌入透明 QLineEdit / QPlainTextEdit 负责文本编辑与输入法，
 * 外壳与景深由本控件自绘（阴影 / 顶部内阴影 / 高光全部来自令牌）。
 */
class ElInput : public ElWidget {
    Q_OBJECT
    Q_PROPERTY(QString el_value READ text WRITE setText)
public:
    explicit ElInput(const QString& text = QString(), QWidget* parent = nullptr);
    ~ElInput() override;

    QString text() const;
    void setText(const QString& text);
    QString placeholder() const { return m_placeholder; }
    void setPlaceholder(const QString& placeholder);
    ElInputType inputType() const { return m_inputType; }
    void setInputType(ElInputType type);
    bool isClearable() const { return m_clearable; }
    void setClearable(bool clearable);
    bool showPassword() const { return m_showPassword; }
    void setShowPassword(bool show);
    int maxLength() const { return m_maxLength; }
    void setMaxLength(int maxLength);
    bool showWordLimit() const { return m_showWordLimit; }
    void setShowWordLimit(bool show);
    QString prefixIcon() const { return m_prefixIcon; }
    void setPrefixIcon(const QString& icon);
    QString suffixIcon() const { return m_suffixIcon; }
    void setSuffixIcon(const QString& icon);
    bool isReadOnly() const { return m_readOnly; }
    void setReadOnly(bool readOnly);
    int rows() const { return m_rows; }
    void setRows(int rows);
    bool isFocused() const { return m_focused; }
    QWidget* editorWidget() const { return m_editor; }
    QSize sizeHint() const override;

signals:
    /** @brief 文本变化。 */
    void textChanged(const QString& text);
    /** @brief 点击清除按钮清空文本。 */
    void cleared();
    /** @brief 单行输入框按回车确认。 */
    void confirmed();
    /** @brief 聚焦状态变化。 */
    void focusChanged(bool focused);

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void changeEvent(QEvent* event) override;
    bool eventFilter(QObject* watched, QEvent* event) override;
    void onThemeChanged() override;
    QRectF prefixRect() const;

private:
    void createEditor(const QString& initialText);
    void destroyEditor();
    void applyEditorStyle();
    void layoutEditor();
    void onEditorTextChanged();
    QRectF clearRect() const;
    QRectF eyeRect() const;
    QRectF suffixRect() const;

    QWidget* m_editor = nullptr;
    QLineEdit* m_lineEditor = nullptr;
    QPlainTextEdit* m_textEditor = nullptr;
    QString m_placeholder;
    ElInputType m_inputType = ElInputType::Text;
    bool m_clearable = false;
    bool m_showPassword = false;
    int m_maxLength = -1;
    bool m_showWordLimit = false;
    QString m_prefixIcon;
    QString m_suffixIcon;
    bool m_readOnly = false;
    int m_rows = 2;
    bool m_passwordVisible = false;
    bool m_focused = false;
    bool m_syncing = false;
};

/** @brief 数字输入框（对应 ElInputNumber）。 */
class ElInputNumber : public ElWidget {
    Q_OBJECT
    Q_PROPERTY(QString el_value READ valueText WRITE setValueText)
public:
    explicit ElInputNumber(double value = 0, QWidget* parent = nullptr);
    ~ElInputNumber() override;

    double value() const { return m_value; }
    void setValue(double value);
    QString valueText() const;
    void setValueText(const QString& text);
    double minimum() const { return m_minimum; }
    void setMinimum(double minimum);
    double maximum() const { return m_maximum; }
    void setMaximum(double maximum);
    double step() const { return m_step; }
    void setStep(double step);
    int precision() const { return m_precision; }
    void setPrecision(int precision);
    void increment();
    void decrement();
    bool isFocused() const { return m_focused; }
    QSize sizeHint() const override;

signals:
    /** @brief 数值变化。 */
    void valueChanged(double value);

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    bool eventFilter(QObject* watched, QEvent* event) override;
    void onThemeChanged() override;

private:
    void syncEditor();
    void commitEditor();
    void applyEditorStyle();
    QRectF decreaseRect() const;
    QRectF increaseRect() const;

    double m_value = 0;
    double m_minimum = -1e308;
    double m_maximum = 1e308;
    double m_step = 1;
    int m_precision = 0;
    bool m_focused = false;
    bool m_syncing = false;
    QLineEdit* m_editor = nullptr;
};

/** @brief 下拉选项（对应 ElSelectOption）。 */
class ElSelectOption {
public:
    ElSelectOption() = default;
    explicit ElSelectOption(const QString& label, const QString& value = QString(),
                            bool disabled = false)
        : label(label), value(value.isEmpty() ? label : value), disabled(disabled) {}
    QString label;
    QString value;
    bool disabled = false;
};

/** @brief 下拉选择器（对应 ElSelect / el-select）。 */
class ElSelect : public ElWidget {
    Q_OBJECT
    Q_PROPERTY(QString el_value READ value WRITE setValue)
public:
    explicit ElSelect(QWidget* parent = nullptr);

    void setOptions(const QList<ElSelectOption>& options);
    void setOptions(const QStringList& labels);
    QList<ElSelectOption> options() const { return m_options; }
    QString value() const { return m_value; }
    void setValue(const QString& value);
    QString placeholder() const { return m_placeholder; }
    void setPlaceholder(const QString& placeholder);
    bool isClearable() const { return m_clearable; }
    void setClearable(bool clearable);
    bool isPopupOpen() const;
    void openPopup();
    void closePopup();
    QString selectedLabel() const;
    QSize sizeHint() const override;

signals:
    /** @brief 选中值变化。 */
    void valueChanged(const QString& value);
    /** @brief 清除选中。 */
    void cleared();

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void enterEvent(QEnterEvent* event) override;
    void leaveEvent(QEvent* event) override;

protected:
    virtual QString heightToken() const { return QStringLiteral("ElSelectHeight"); }
    virtual QString fontSizeToken() const { return QStringLiteral("ElSelectFontSize"); }
    virtual QString paddingToken() const { return QStringLiteral("ElSelectPadding"); }
    virtual QString radiusToken() const { return QStringLiteral("ElSelectRadius"); }
    virtual QString borderWidthToken() const { return QStringLiteral("ElSelectBorderWidth"); }
    virtual QString iconSizeToken() const { return QStringLiteral("ElSelectIconSize"); }
    virtual QString iconGapToken() const { return QStringLiteral("ElSelectIconGap"); }
    virtual QString clearBoxToken() const { return QStringLiteral("ElSelectClearBoxSize"); }
    virtual QString optionHeightToken() const { return QStringLiteral("ElSelectOptionHeight"); }
    virtual QString optionPaddingToken() const { return QStringLiteral("ElSelectOptionPadding"); }
    virtual QString optionFontToken() const { return QStringLiteral("ElSelectOptionFontSize"); }
    virtual QString optionRadiusToken() const { return QStringLiteral("ElSelectOptionRadius"); }
    virtual QString emptyFontToken() const { return QStringLiteral("ElSelectEmptyFontSize"); }
    virtual QString dropdownPaddingToken() const { return QStringLiteral("ElSelectDropdownPadding"); }
    virtual QString dropdownOffsetToken() const { return QStringLiteral("ElSelectDropdownOffset"); }
    virtual QString dropdownMaxHeightToken() const { return QStringLiteral("ElSelectDropdownMaxHeight"); }

    mutable QPointer<QWidget> m_popup;
    QList<ElSelectOption> m_options;
    QString m_value;
    QString m_placeholder;
    bool m_clearable = false;
    QRectF m_clearRect;
};

/**
 * @brief 新版下拉选择器（对应 ElSelectV2）。
 *
 * 限制：`filterable` 当前仅保存开关状态；ElSelectV2 复用 ElSelect 的下拉列表，
 * 尚未提供输入过滤框（与 Element Plus 的 filterable 行为存在差异）。
 */
class ElSelectV2 : public ElSelect {
    Q_OBJECT
public:
    explicit ElSelectV2(QWidget* parent = nullptr);
    bool filterable() const { return m_filterable; }
    void setFilterable(bool filterable) { m_filterable = filterable; }

protected:
    QString heightToken() const override { return QStringLiteral("ElSelectHeight"); }
    // ElSelectV2 复用 ElSelect 的令牌族；过滤开关保留独立语义。

private:
    bool m_filterable = false;
};

/** @brief 自动补全输入框（对应 ElAutoComplete）。 */
class ElAutoComplete : public ElWidget {
    Q_OBJECT
    Q_PROPERTY(QString el_value READ text WRITE setText)
public:
    explicit ElAutoComplete(const QStringList& suggestions = QStringList(),
                            QWidget* parent = nullptr);
    ~ElAutoComplete() override;
    QString text() const;
    void setText(const QString& text);
    QString placeholder() const { return m_placeholder; }
    void setPlaceholder(const QString& placeholder);
    void setSuggestions(const QStringList& suggestions);
    QStringList suggestions() const { return m_suggestions; }
    QSize sizeHint() const override;

signals:
    /** @brief 文本变化。 */
    void textChanged(const QString& text);
    /** @brief 从建议列表选择一项。 */
    void selected(const QString& value);

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    bool eventFilter(QObject* watched, QEvent* event) override;
    void onThemeChanged() override;

private:
    void applyEditorStyle();
    void layoutEditor();
    void showSuggestions();
    QLineEdit* m_editor = nullptr;
    QString m_placeholder;
    QStringList m_suggestions;
    bool m_focused = false;
    bool m_syncing = false;
    mutable QPointer<QWidget> m_popup;
    QRectF m_clearRect;
};

/** @brief 级联选择器选项。 */
class ElCascaderOption {
public:
    ElCascaderOption() = default;
    explicit ElCascaderOption(const QString& label, const QString& value = QString())
        : label(label), value(value.isEmpty() ? label : value) {}
    QString label;
    QString value;
    bool disabled = false;
    QList<ElCascaderOption> children;
};

/** @brief 级联选择器（对应 ElCascader）。 */
class ElCascader : public ElWidget {
    Q_OBJECT
    Q_PROPERTY(QString el_value READ value WRITE setValue)
public:
    explicit ElCascader(QWidget* parent = nullptr);
    void setOptions(const QList<ElCascaderOption>& options);
    QList<ElCascaderOption> options() const { return m_options; }
    QString value() const { return m_value; }
    void setValue(const QString& value);
    QStringList valuePath() const { return m_valuePath; }
    void setValuePath(const QStringList& path);
    QString placeholder() const { return m_placeholder; }
    void setPlaceholder(const QString& placeholder);
    QSize sizeHint() const override;

signals:
    /** @brief 选中路径变化。 */
    void valueChanged(const QStringList& path);

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;

private:
    struct FlatEntry { QString label; QStringList path; bool disabled = false; };
    void flatten(const QList<ElCascaderOption>& options, const QStringList& prefix,
                 const QStringList& labels, QList<FlatEntry>* out) const;
    QStringList resolvePath(const QString& value) const;
    bool findPath(const QList<ElCascaderOption>& options, const QString& value,
                  QStringList* prefix, QStringList* out) const;
    QString displayText() const;
    QList<ElCascaderOption> m_options;
    QString m_value;
    QStringList m_valuePath;
    QString m_placeholder;
    mutable QPointer<QWidget> m_popup;
};

/** @brief 树形选择节点。 */
class ElTreeSelectNode {
public:
    ElTreeSelectNode() = default;
    explicit ElTreeSelectNode(const QString& label, const QString& value = QString())
        : label(label), value(value.isEmpty() ? label : value) {}
    QString label;
    QString value;
    bool disabled = false;
    QList<ElTreeSelectNode> children;
};

/** @brief 树形下拉选择器（对应 ElTreeSelect）。 */
class ElTreeSelect : public ElWidget {
    Q_OBJECT
    Q_PROPERTY(QString el_value READ value WRITE setValue)
public:
    explicit ElTreeSelect(QWidget* parent = nullptr);
    void setNodes(const QList<ElTreeSelectNode>& nodes);
    QList<ElTreeSelectNode> nodes() const { return m_nodes; }
    QString value() const { return m_value; }
    void setValue(const QString& value);
    QString placeholder() const { return m_placeholder; }
    void setPlaceholder(const QString& placeholder);
    QSize sizeHint() const override;

signals:
    /** @brief 选中值变化。 */
    void valueChanged(const QString& value);

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;

private:
    struct FlatNode { QString label; QString value; int depth = 0; bool disabled = false; };
    void flatten(const QList<ElTreeSelectNode>& nodes, int depth, QList<FlatNode>* out) const;
    QString selectedLabel() const;
    QList<ElTreeSelectNode> m_nodes;
    QString m_value;
    QString m_placeholder;
    mutable QPointer<QWidget> m_popup;
};

/** @brief 颜色选择器（对应 ElColorPicker）。 */
class ElColorPicker : public ElWidget {
    Q_OBJECT
    Q_PROPERTY(QString el_value READ colorHex WRITE setColor)
public:
    using ElWidget::color;
    explicit ElColorPicker(const QString& color = QStringLiteral("#409EFF"),
                           QWidget* parent = nullptr);
    QString color() const { return m_color; }
    QString colorHex() const { return m_color; }
    void setColor(const QString& hex);
    void setPresets(const QStringList& presets) { m_presets = presets; }
    QStringList presets() const { return m_presets; }
    bool isClearable() const { return m_clearable; }
    void setClearable(bool clearable) { m_clearable = clearable; update(); }
    QSize sizeHint() const override;

signals:
    /** @brief 颜色变化。 */
    void colorChanged(const QString& hex);
    /** @brief 清除颜色。 */
    void cleared();

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;

private:
    QString m_color;
    QStringList m_presets;
    bool m_clearable = true;
    mutable QPointer<QWidget> m_popup;
    QRectF m_clearRect;
};

/** @brief 输入标签控件（对应 ElInputTag）：在输入框内管理多个标签。 */
class ElInputTag : public ElWidget {
    Q_OBJECT
public:
    explicit ElInputTag(const QStringList& tags = QStringList(), QWidget* parent = nullptr);
    ~ElInputTag() override;
    void setTags(const QStringList& tags);
    QStringList tags() const { return m_tags; }
    void addTag(const QString& tag);
    void removeTag(const QString& tag);
    QSize sizeHint() const override;

signals:
    /** @brief 标签列表变化。 */
    void tagsChanged(const QStringList& tags);

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;
    bool eventFilter(QObject* watched, QEvent* event) override;
    void onThemeChanged() override;

private:
    void layoutEditor();
    QStringList m_tags;
    QLineEdit* m_editor = nullptr;
    QRectF m_editorRect;
};

/** @brief 穿梭框条目。 */
class ElTransferItem {
public:
    ElTransferItem() = default;
    explicit ElTransferItem(const QString& key, const QString& label = QString())
        : key(key), label(label.isEmpty() ? key : label) {}
    QString key;
    QString label;
    bool disabled = false;
};

/** @brief 穿梭框（对应 ElTransfer）。 */
class ElTransfer : public ElWidget {
    Q_OBJECT
public:
    explicit ElTransfer(const QList<ElTransferItem>& items = {}, QWidget* parent = nullptr);
    void setItems(const QList<ElTransferItem>& items);
    QList<ElTransferItem> items() const { return m_items; }
    QStringList value() const { return m_rightKeys; }
    void setValue(const QStringList& keys);
    QSize sizeHint() const override;

signals:
    /** @brief 右侧（已选）键集合变化。 */
    void valueChanged(const QStringList& keys);

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;

private:
    QRectF leftListRect() const;
    QRectF rightListRect() const;
    QRectF toRightRect() const;
    QRectF toLeftRect() const;
    QList<ElTransferItem> leftItems() const;
    QList<ElTransferItem> rightItems() const;

    QList<ElTransferItem> m_items;
    QStringList m_rightKeys;
    QSet<QString> m_checked;
};

/** @brief 上传文件条目（对应 ElUploadFile）。 */
class ElUploadFile {
public:
    ElUploadFile() = default;
    explicit ElUploadFile(const QString& name, qint64 size = 0)
        : name(name), size(size) {}
    QString name;
    qint64 size = 0;
    QString status = QStringLiteral("ready"); // ready / uploading / success / fail
    double percentage = 0;
};

/** @brief 上传控件（对应 ElUpload）：拖拽区域 + 文件列表。 */
class ElUpload : public ElWidget {
    Q_OBJECT
public:
    explicit ElUpload(const QString& accept = QString(), QWidget* parent = nullptr);
    void setAccept(const QString& accept) { m_accept = accept; update(); }
    QString accept() const { return m_accept; }
    void setMultiple(bool multiple) { m_multiple = multiple; }
    bool isMultiple() const { return m_multiple; }
    void addFile(const ElUploadFile& file);
    void removeFile(const QString& name);
    QList<ElUploadFile> files() const { return m_files; }
    QSize sizeHint() const override;

signals:
    /** @brief 新增文件。 */
    void fileAdded(const ElUploadFile& file);
    /** @brief 移除文件。 */
    void fileRemoved(const QString& name);
    /** @brief 点击上传区域。 */
    void clicked();

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void dragEnterEvent(QDragEnterEvent* event) override;
    void dragMoveEvent(QDragMoveEvent* event) override;
    void dropEvent(QDropEvent* event) override;

private:
    bool matchesAccept(const QString& fileName) const;
    QString m_accept;
    bool m_multiple = false;
    QList<ElUploadFile> m_files;
};

/** @brief 提及选项（对应 ElMentionOption）。 */
class ElMentionOption {
public:
    ElMentionOption() = default;
    explicit ElMentionOption(const QString& label, const QString& value = QString())
        : label(label), value(value.isEmpty() ? label : value) {}
    QString label;
    QString value;
};

/** @brief 提及输入（对应 ElMention）：输入 `@` 触发选项弹层。 */
class ElMention : public ElWidget {
    Q_OBJECT
    Q_PROPERTY(QString el_value READ text WRITE setText)
public:
    explicit ElMention(const QList<ElMentionOption>& options = {}, QWidget* parent = nullptr);
    ~ElMention() override;
    QString text() const;
    void setText(const QString& text);
    QString placeholder() const { return m_placeholder; }
    void setPlaceholder(const QString& placeholder);
    void setOptions(const QList<ElMentionOption>& options);
    QList<ElMentionOption> options() const { return m_options; }
    QSize sizeHint() const override;

signals:
    /** @brief 文本变化。 */
    void textChanged(const QString& text);

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;
    bool eventFilter(QObject* watched, QEvent* event) override;
    void onThemeChanged() override;

private:
    void applyEditorStyle();
    void layoutEditor();
    void maybeShowPopup();
    QLineEdit* m_editor = nullptr;
    QString m_placeholder;
    QList<ElMentionOption> m_options;
    bool m_syncing = false;
    mutable QPointer<QWidget> m_popup;
};

/** @brief 路径选择输入框（对应 ElPathPicker）。 */
class ElPathPicker : public ElWidget {
    Q_OBJECT
    Q_PROPERTY(QString el_value READ path WRITE setPath)
public:
    explicit ElPathPicker(const QString& path = QString(), QWidget* parent = nullptr);
    ~ElPathPicker() override;
    QString path() const;
    void setPath(const QString& path);
    QString placeholder() const { return m_placeholder; }
    void setPlaceholder(const QString& placeholder);
    QString buttonText() const { return m_buttonText; }
    void setButtonText(const QString& text) { m_buttonText = text; update(); }
    QSize sizeHint() const override;

signals:
    /** @brief 路径变化。 */
    void pathChanged(const QString& path);
    /** @brief 点击选择按钮。 */
    void browseClicked();

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    bool eventFilter(QObject* watched, QEvent* event) override;
    void onThemeChanged() override;

private:
    QRectF buttonRect() const;
    void applyEditorStyle();
    void layoutEditor();
    QLineEdit* m_editor = nullptr;
    QString m_placeholder;
    QString m_buttonText;
    bool m_syncing = false;
};

/** @brief 搜索框（对应 ElSearchBox）：带搜索图标与回车 / 点击搜索信号。 */
class ElSearchBox : public ElInput {
    Q_OBJECT
public:
    explicit ElSearchBox(const QString& text = QString(), QWidget* parent = nullptr);
    QString searchText() const { return text(); }
    void setSearchText(const QString& value) { setText(value); }

signals:
    /** @brief 用户触发搜索（回车或点击搜索图标）。 */
    void search(const QString& keyword);

protected:
    void mouseReleaseEvent(QMouseEvent* event) override;
};

/** @brief 模型条目（用于 ElModelPicker）。 */
class ElModelPickerItem {
public:
    ElModelPickerItem() = default;
    explicit ElModelPickerItem(const QString& name, const QString& meta = QString())
        : name(name), meta(meta) {}
    QString name;
    QString meta;
};

/** @brief 模型选择器（对应 ElModelPicker）。 */
class ElModelPicker : public ElWidget {
    Q_OBJECT
public:
    explicit ElModelPicker(const QList<ElModelPickerItem>& models = {},
                           QWidget* parent = nullptr);
    void setModels(const QList<ElModelPickerItem>& models);
    QList<ElModelPickerItem> models() const { return m_models; }
    int currentIndex() const { return m_currentIndex; }
    void setCurrentIndex(int index);
    QString currentModel() const;
    QSize sizeHint() const override;

signals:
    /** @brief 选中模型变化。 */
    void modelChanged(const QString& name);

protected:
    void paintContent(QPainter* painter) override;
    void mouseReleaseEvent(QMouseEvent* event) override;

private:
    QList<ElModelPickerItem> m_models;
    int m_currentIndex = 0;
    mutable QPointer<QWidget> m_popup;
};

/** @brief PIN / 验证码分格输入框（对应 ElPinBox）。 */
class ElPinBox : public ElWidget {
    Q_OBJECT
public:
    explicit ElPinBox(const QString& value = QString(), int length = 6, QWidget* parent = nullptr);
    int length() const { return m_length; }
    void setLength(int length);
    QString value() const { return m_value; }
    void setValue(const QString& value);
    bool isMask() const { return m_mask; }
    void setMask(bool mask);
    void inputText(const QString& text);
    /** @brief 从系统剪贴板读取文本并按 inputText 规则输入（仅保留数字）；返回值是否发生变化。 */
    bool paste();
    QSize sizeHint() const override;

signals:
    /** @brief 输入值变化。 */
    void valueChanged(const QString& value);
    /** @brief 输入值达到 length 位。 */
    void completed(const QString& value);

protected:
    void paintContent(QPainter* painter) override;
    void keyPressEvent(QKeyEvent* event) override;
    void mousePressEvent(QMouseEvent* event) override;
    void focusInEvent(QFocusEvent* event) override;
    void focusOutEvent(QFocusEvent* event) override;

private:
    QString sanitize(const QString& raw) const;
    void setValueInternal(const QString& next, bool keepActive);
    double cellWidth() const;
    double cellHeight() const;
    double cellGap() const;

    int m_length = 6;
    QString m_value;
    bool m_mask = false;
    int m_activeIndex = 0;
};

} // namespace ElPlus
