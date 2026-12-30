#pragma once

#include "ElEnums.h"
#include "ElWidget.h"

#include <QList>
#include <QPair>
#include <QPointer>
#include <QStringList>

class QTextEdit;

namespace ElPlus {

// ═══════════════════════════════════════════════════════════════════════════
// ChatStream
// ═══════════════════════════════════════════════════════════════════════════

/** @brief 对话消息（ElChatStream 数据项）。 */
class ElChatMessage {
public:
    ElChatMessage() = default;
    ElChatMessage(const QString& role, const QString& content, const QString& name = QString(),
                  const QString& timestamp = QString(), bool streaming = false)
        : role(role), content(content), name(name), timestamp(timestamp), streaming(streaming) {}
    QString role;
    QString content;
    QString name;
    QString timestamp;
    bool streaming = false;
};

/** @brief 流式对话消息列表（对应 ElChatStream）：气泡渲染 + 流式追加 + 滚动。 */
class ElChatStream : public ElWidget {
    Q_OBJECT
public:
    explicit ElChatStream(QWidget* parent = nullptr);
    int addMessage(const QString& role, const QString& content, const QString& name = QString(),
                   const QString& timestamp = QString(), bool streaming = false);
    void setMessages(const QList<ElChatMessage>& messages);
    const QList<ElChatMessage>& messages() const { return m_messages; }
    int messageCount() const { return m_messages.size(); }
    int appendChunk(const QString& chunk);
    void finishStreaming();
    void clear();
    QSize sizeHint() const override;

signals:
    /** @brief 新增消息。 */
    void messageAdded(int index);
    /** @brief 消息内容变化。 */
    void changed();

protected:
    void paintContent(QPainter* painter) override;
    void wheelEvent(QWheelEvent* event) override;

private:
    struct BubbleLayout {
        QRectF rect;
        QRectF authorRect;
        QRectF textRect;
        bool user = false;
        bool system = false;
    };
    QList<BubbleLayout> layoutBubbles(double* contentHeight, double* viewHeight) const;
    QString authorName(const ElChatMessage& message) const;

    QList<ElChatMessage> m_messages;
    double m_scroll = 0;
    bool m_atBottom = true;
};

// ═══════════════════════════════════════════════════════════════════════════
// PromptComposer
// ═══════════════════════════════════════════════════════════════════════════

/** @brief AI 提示词输入器（对应 ElPromptComposer）：多行输入 + 模型切换 + 提交 / 停止。 */
class ElPromptComposer : public ElWidget {
    Q_OBJECT
public:
    explicit ElPromptComposer(const QString& placeholder = QString(), QWidget* parent = nullptr);
    ~ElPromptComposer() override;
    QString text() const;
    void setText(const QString& text);
    QString placeholder() const { return m_placeholder; }
    void setPlaceholder(const QString& placeholder);
    bool isDisabled() const { return m_disabled; }
    void setDisabled(bool disabled);
    bool loading() const { return m_loading; }
    void setLoading(bool loading);
    QString model() const { return m_model; }
    void setModel(const QString& model);
    QStringList models() const { return m_models; }
    void setModels(const QStringList& models);
    void clear();
    QTextEdit* editor() const { return m_editor; }
    QSize sizeHint() const override;

signals:
    /** @brief 提交提示词。 */
    void submitted(const QString& text);
    /** @brief 加载中点击停止。 */
    void stopClicked();
    /** @brief 切换模型。 */
    void modelChanged(const QString& model);
    /** @brief 输入文本变化。 */
    void textChanged(const QString& text);

protected:
    void paintContent(QPainter* painter) override;
    void resizeEvent(QResizeEvent* event) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;
    void onThemeChanged() override;
    bool eventFilter(QObject* watched, QEvent* event) override;

private:
    QRectF editorRect() const;
    QRectF footerRect() const;
    QRectF modelButtonRect() const;
    QRectF actionButtonRect() const;
    void applyEditorStyle();
    void layoutEditor();
    void submit();

    QTextEdit* m_editor = nullptr;
    QString m_placeholder;
    QString m_model;
    QStringList m_models;
    bool m_disabled = false;
    bool m_loading = false;
    int m_hoverControl = 0;
};

// ═══════════════════════════════════════════════════════════════════════════
// ReasoningTrace
// ═══════════════════════════════════════════════════════════════════════════

/** @brief 推理步骤（ElReasoningTrace 数据项）。 */
class ElReasoningStep {
public:
    ElReasoningStep() = default;
    ElReasoningStep(const QString& title, const QString& detail = QString(),
                    const QString& status = QStringLiteral("done"), int durationMs = -1)
        : title(title), detail(detail), status(status), durationMs(durationMs) {}
    QString title;
    QString detail;
    QString status;
    int durationMs = -1;
};

/** @brief 思考过程轨迹（对应 ElReasoningTrace）：可折叠步骤 + 流式状态。 */
class ElReasoningTrace : public ElWidget {
    Q_OBJECT
public:
    explicit ElReasoningTrace(const QString& title = QString(), QWidget* parent = nullptr);
    int addStep(const QString& title, const QString& detail = QString());
    void setSteps(const QList<ElReasoningStep>& steps) { m_steps = steps; updateGeometry(); update(); }
    const QList<ElReasoningStep>& steps() const { return m_steps; }
    void clear();
    bool isExpanded() const { return m_expanded; }
    void setExpanded(bool expanded);
    bool streaming() const { return m_streaming; }
    void setStreaming(bool streaming);
    QString title() const { return m_title; }
    void setTitle(const QString& title);
    void toggle();
    QSize sizeHint() const override;

signals:
    /** @brief 展开 / 折叠变化。 */
    void toggled(bool expanded);

protected:
    void paintContent(QPainter* painter) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;

private:
    double contentHeight(double width) const;
    QRectF headerRect() const;

    QList<ElReasoningStep> m_steps;
    QString m_title;
    bool m_expanded = true;
    bool m_streaming = false;
    bool m_hoverHeader = false;
};

// ═══════════════════════════════════════════════════════════════════════════
// ToolCallCard
// ═══════════════════════════════════════════════════════════════════════════

/** @brief 工具调用卡片（对应 ElToolCallCard）：名称 / 状态 / 耗时 / 参数与结果。 */
class ElToolCallCard : public ElWidget {
    Q_OBJECT
public:
    explicit ElToolCallCard(const QString& name = QString(), QWidget* parent = nullptr);
    QString name() const { return m_name; }
    void setName(const QString& name);
    QString arguments() const { return m_arguments; }
    void setArguments(const QString& arguments);
    QString result() const { return m_result; }
    void setResult(const QString& result, const QString& status = QStringLiteral("Success"));
    QString status() const { return m_status; }
    void setStatus(const QString& status);
    int durationMs() const { return m_durationMs; }
    void setDurationMs(int ms) { m_durationMs = ms; updateGeometry(); update(); }
    bool isExpanded() const { return m_expanded; }
    void setExpanded(bool expanded);
    void toggle();
    QSize sizeHint() const override;

signals:
    /** @brief 展开 / 折叠变化。 */
    void toggled(bool expanded);

protected:
    void paintContent(QPainter* painter) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;

private:
    double contentHeight(double width) const;
    QString statusDisplay() const;

    QString m_name;
    QString m_arguments;
    QString m_result;
    QString m_status = QStringLiteral("Success");
    int m_durationMs = -1;
    bool m_expanded = true;
    bool m_hoverHeader = false;
};

// ═══════════════════════════════════════════════════════════════════════════
// ContextMeter
// ═══════════════════════════════════════════════════════════════════════════

/** @brief 上下文用量进度（对应 ElContextMeter）：已用 / 上限 + 告警阈值。 */
class ElContextMeter : public ElWidget {
    Q_OBJECT
public:
    explicit ElContextMeter(double used = 0, double limit = 1000, QWidget* parent = nullptr);
    double used() const { return m_used; }
    void setUsed(double used);
    double limit() const { return m_limit; }
    void setLimit(double limit);
    double ratio() const;
    void setRatio(double ratio);
    double warningRatio() const { return m_warningRatio; }
    void setWarningRatio(double ratio) { m_warningRatio = qBound(0.0, ratio, 1.0); update(); }
    double dangerRatio() const { return m_dangerRatio; }
    void setDangerRatio(double ratio) { m_dangerRatio = qBound(0.0, ratio, 1.0); update(); }
    bool showText() const { return m_showText; }
    void setShowText(bool show) { m_showText = show; updateGeometry(); update(); }
    QSize sizeHint() const override;

protected:
    void paintContent(QPainter* painter) override;

private:
    double m_used = 0;
    double m_limit = 1000;
    double m_warningRatio = 0.7;
    double m_dangerRatio = 0.9;
    bool m_showText = true;
};

// ═══════════════════════════════════════════════════════════════════════════
// SuggestionChips
// ═══════════════════════════════════════════════════════════════════════════

/** @brief 建议提示词标签（对应 ElSuggestionChips）：可换行 / 单行，点击回调。 */
class ElSuggestionChips : public ElWidget {
    Q_OBJECT
public:
    explicit ElSuggestionChips(const QString& title = QString(), QWidget* parent = nullptr);
    void setSuggestions(const QStringList& labels);
    void setSuggestions(const QList<QPair<QString, QString>>& suggestions);
    void addSuggestion(const QString& label, const QString& value = QString());
    QList<QPair<QString, QString>> suggestions() const { return m_suggestions; }
    QString title() const { return m_title; }
    void setTitle(const QString& title);
    bool wrap() const { return m_wrap; }
    void setWrap(bool wrap);
    void clear();
    QSize sizeHint() const override;

signals:
    /** @brief 点击建议标签。 */
    void suggestionClicked(const QString& label, const QString& value);

protected:
    void paintContent(QPainter* painter) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;

private:
    struct Chip { QString label; QString value; QRectF rect; };
    double layoutChips(QList<Chip>* out, double width) const;
    int chipAt(const QPointF& pos) const;

    QList<QPair<QString, QString>> m_suggestions;
    QString m_title;
    bool m_wrap = true;
    int m_hoverIndex = -1;
    mutable QList<Chip> m_lastLayout;
};

// ═══════════════════════════════════════════════════════════════════════════
// InlineAiToolbar
// ═══════════════════════════════════════════════════════════════════════════

/** @brief 内联 AI 操作条（对应 ElInlineAiToolbar）：选中文本后浮出的快捷操作。 */
class ElInlineAiToolbar : public ElWidget {
    Q_OBJECT
public:
    explicit ElInlineAiToolbar(QWidget* parent = nullptr);
    void setActions(const QStringList& labels);
    void addAction(const QString& label, const QString& badge = QString());
    QList<QPair<QString, QString>> actions() const { return m_actions; }
    QSize sizeHint() const override;

signals:
    /** @brief 点击操作。 */
    void actionTriggered(int index, const QString& label);

protected:
    void paintContent(QPainter* painter) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;

private:
    QList<QRectF> actionRects() const;
    int actionAt(const QPointF& pos) const;

    QList<QPair<QString, QString>> m_actions;
    int m_hoverIndex = -1;
};

// ═══════════════════════════════════════════════════════════════════════════
// DiffView
// ═══════════════════════════════════════════════════════════════════════════

/** @brief 代码差异视图（对应 ElDiffView）：LCS 行级 diff、统一 / 并排模式。 */
class ElDiffView : public ElWidget {
    Q_OBJECT
public:
    explicit ElDiffView(QWidget* parent = nullptr);
    void setDiff(const QStringList& oldLines, const QStringList& newLines);
    void setText(const QString& oldText, const QString& newText);
    QString filename() const { return m_filename; }
    void setFilename(const QString& filename);
    QString language() const { return m_language; }
    void setLanguage(const QString& language) { m_language = language; update(); }
    bool unified() const { return m_unified; }
    void setUnified(bool unified);
    int addedCount() const { return m_added; }
    int removedCount() const { return m_removed; }
    QStringList diffLines() const;
    QSize sizeHint() const override;

signals:
    /** @brief 文件名变化。 */
    void filenameChanged(const QString& filename);

protected:
    void paintContent(QPainter* painter) override;
    void wheelEvent(QWheelEvent* event) override;

private:
    struct DiffLine { QChar kind; int oldNo = -1; int newNo = -1; QString text; };
    struct Row { DiffLine left; DiffLine right; bool hasLeft = false; bool hasRight = false; };
    QList<Row> buildRows() const;
    double rowHeight() const;

    QString m_filename;
    QString m_language;
    bool m_unified = true;
    int m_added = 0;
    int m_removed = 0;
    double m_scroll = 0;
    QList<DiffLine> m_diff;
};

// ═══════════════════════════════════════════════════════════════════════════
// CitationList
// ═══════════════════════════════════════════════════════════════════════════

/** @brief 引用条目（ElCitationList 数据项）。 */
class ElCitation {
public:
    ElCitation() = default;
    ElCitation(const QString& title, const QString& snippet = QString(), const QString& domain = QString(),
               const QString& url = QString())
        : title(title), snippet(snippet), domain(domain), url(url) {}
    QString title;
    QString snippet;
    QString domain;
    QString url;
};

/** @brief 引用来源列表（对应 ElCitationList）：编号徽标 + 标题 / 域名 / 摘要。 */
class ElCitationList : public ElWidget {
    Q_OBJECT
public:
    explicit ElCitationList(QWidget* parent = nullptr);
    void setCitations(const QList<ElCitation>& citations);
    void addCitation(const ElCitation& citation);
    const QList<ElCitation>& citations() const { return m_citations; }
    void clear();
    QSize sizeHint() const override;

signals:
    /** @brief 点击引用条目。 */
    void citationClicked(int index, const QString& url);

protected:
    void paintContent(QPainter* painter) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;

private:
    struct ItemLayout { QRectF rect; double height = 0; };
    QList<ItemLayout> layoutItems() const;
    int itemAt(const QPointF& pos) const;

    QList<ElCitation> m_citations;
    int m_hoverIndex = -1;
};

// ═══════════════════════════════════════════════════════════════════════════
// ArtifactCard
// ═══════════════════════════════════════════════════════════════════════════

/** @brief 产物卡片（对应 ElArtifactCard）：文件 / 类型徽标 / 描述 / 操作按钮。 */
class ElArtifactCard : public ElWidget {
    Q_OBJECT
public:
    explicit ElArtifactCard(QWidget* parent = nullptr);
    void setArtifact(const QString& title, const QString& filename = QString(),
                     const QString& artifactType = QString(), qint64 sizeBytes = -1,
                     const QString& description = QString());
    QString title() const { return m_title; }
    void setTitle(const QString& title) { m_title = title; updateGeometry(); update(); }
    QString filename() const { return m_filename; }
    void setFilename(const QString& filename) { m_filename = filename; updateGeometry(); update(); }
    QString artifactType() const { return m_artifactType; }
    void setArtifactType(const QString& type) { m_artifactType = type; update(); }
    qint64 sizeBytes() const { return m_sizeBytes; }
    void setSizeBytes(qint64 bytes) { m_sizeBytes = bytes; update(); }
    QString description() const { return m_description; }
    void setDescription(const QString& description) { m_description = description; updateGeometry(); update(); }
    QStringList actions() const { return m_actions; }
    void setActions(const QStringList& actions) { m_actions = actions; updateGeometry(); update(); }
    QSize sizeHint() const override;

signals:
    /** @brief 点击操作按钮。 */
    void actionTriggered(const QString& action);

protected:
    void paintContent(QPainter* painter) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;

private:
    QList<QRectF> actionRects() const;
    int actionAt(const QPointF& pos) const;

    QString m_title;
    QString m_filename;
    QString m_artifactType;
    qint64 m_sizeBytes = -1;
    QString m_description;
    QStringList m_actions;
    int m_hoverAction = -1;
};

// ═══════════════════════════════════════════════════════════════════════════
// AgentPlan
// ═══════════════════════════════════════════════════════════════════════════

/** @brief 执行计划步骤（ElAgentPlan 数据项）。 */
class ElAgentPlanStep {
public:
    ElAgentPlanStep() = default;
    ElAgentPlanStep(const QString& title, const QString& detail = QString(),
                    const QString& status = QStringLiteral("pending"), int durationMs = -1)
        : title(title), detail(detail), status(status), durationMs(durationMs) {}
    QString title;
    QString detail;
    QString status;
    int durationMs = -1;
};

/** @brief Agent 执行计划（对应 ElAgentPlan）：步骤状态 / 耗时 / 明细。 */
class ElAgentPlan : public ElWidget {
    Q_OBJECT
public:
    explicit ElAgentPlan(const QString& title = QString(), QWidget* parent = nullptr);
    QString title() const { return m_title; }
    void setTitle(const QString& title);
    void setPlan(const QList<ElAgentPlanStep>& steps);
    void addStep(const QString& title, const QString& detail = QString(),
                 const QString& status = QStringLiteral("pending"));
    const QList<ElAgentPlanStep>& steps() const { return m_steps; }
    bool updateStatus(int index, const QString& status);
    void clear();
    QSize sizeHint() const override;

signals:
    /** @brief 步骤状态更新。 */
    void statusChanged(int index, const QString& status);

protected:
    void paintContent(QPainter* painter) override;

private:
    double contentHeight(double width) const;

    QString m_title;
    QList<ElAgentPlanStep> m_steps;
};

// ═══════════════════════════════════════════════════════════════════════════
// ApprovalCard
// ═══════════════════════════════════════════════════════════════════════════

/** @brief 人工审批卡片（对应 ElApprovalCard）：工具调用审批 / 批准 / 拒绝。 */
class ElApprovalCard : public ElWidget {
    Q_OBJECT
public:
    explicit ElApprovalCard(const QString& title = QString(), QWidget* parent = nullptr);
    QString title() const { return m_title; }
    void setTitle(const QString& title) { m_title = title; updateGeometry(); update(); }
    QString description() const { return m_description; }
    void setDescription(const QString& description) { m_description = description; updateGeometry(); update(); }
    QString requester() const { return m_requester; }
    void setRequester(const QString& requester) { m_requester = requester; update(); }
    double amount() const { return m_amount; }
    void setAmount(double amount) { m_amount = amount; updateGeometry(); update(); }
    QString status() const { return m_status; }
    void setStatus(const QString& status);
    QList<QPair<QString, QString>> details() const { return m_details; }
    void setDetails(const QList<QPair<QString, QString>>& details) { m_details = details; updateGeometry(); update(); }
    QString approveText() const { return m_approveText; }
    void setApproveText(const QString& text) { m_approveText = text; update(); }
    QString rejectText() const { return m_rejectText; }
    void setRejectText(const QString& text) { m_rejectText = text; update(); }
    bool readonly() const { return m_readonly; }
    void setReadonly(bool readonly) { m_readonly = readonly; updateGeometry(); update(); }
    QSize sizeHint() const override;

public slots:
    /** @brief 批准（仅 Pending 且非只读时生效）。 */
    void approve();
    /** @brief 拒绝（仅 Pending 且非只读时生效）。 */
    void reject();

signals:
    /** @brief 已批准。 */
    void approved();
    /** @brief 已拒绝。 */
    void rejected();

protected:
    void paintContent(QPainter* painter) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;

private:
    bool actionable() const;
    double contentHeight(double width) const;
    QRectF approveRect() const;
    QRectF rejectRect() const;
    QRectF argumentsRect() const;

    QString m_title;
    QString m_description;
    QString m_requester;
    double m_amount = -1;
    QString m_status = QStringLiteral("Pending");
    QList<QPair<QString, QString>> m_details;
    QString m_approveText;
    QString m_rejectText;
    bool m_readonly = false;
    int m_hoverButton = 0;
};

// ═══════════════════════════════════════════════════════════════════════════
// AgentTree
// ═══════════════════════════════════════════════════════════════════════════

/** @brief Agent 树节点（ElAgentTree 数据项）。 */
class ElAgentNode {
public:
    ElAgentNode() = default;
    ElAgentNode(const QString& title, const QString& status = QStringLiteral("pending"),
                const QString& detail = QString(), int durationMs = -1,
                const QList<ElAgentNode>& children = {})
        : title(title), status(status), detail(detail), durationMs(durationMs), children(children) {}
    QString title;
    QString status;
    QString detail;
    int durationMs = -1;
    bool expanded = true;
    QList<ElAgentNode> children;
};

/** @brief Agent 执行树（对应 ElAgentTree）：层级任务、状态、耗时、选中。 */
class ElAgentTree : public ElWidget {
    Q_OBJECT
public:
    explicit ElAgentTree(const QString& title = QString(), QWidget* parent = nullptr);
    QString title() const { return m_title; }
    void setTitle(const QString& title);
    void setTree(const QList<ElAgentNode>& nodes);
    const QList<ElAgentNode>& agents() const { return m_nodes; }
    void expandAll();
    void collapseAll();
    void togglePath(const QList<int>& path);
    QList<int> selectedAgent() const { return m_selectedPath; }
    const ElAgentNode* selectedNode() const;
    QSize sizeHint() const override;

signals:
    /** @brief 选中 Agent 变化。 */
    void agentSelected(const QList<int>& path);
    /** @brief 展开状态变化。 */
    void toggled(const QList<int>& path);

protected:
    void paintContent(QPainter* painter) override;
    void mouseMoveEvent(QMouseEvent* event) override;
    void mouseReleaseEvent(QMouseEvent* event) override;
    void leaveEvent(QEvent* event) override;

private:
    struct FlatRow { ElAgentNode* node = nullptr; QList<int> path; int depth = 0; double y = 0; double height = 0; QRectF expander; QRectF rowRect; };
    void flatten(QList<ElAgentNode>& nodes, QList<int> path, int depth, double* y, QList<FlatRow>* out) const;
    QRectF expanderRect(const QRectF& row, int depth) const;
    double rowHeight(const ElAgentNode& node, double width, int depth) const;

    QString m_title;
    QList<ElAgentNode> m_nodes;
    QList<int> m_selectedPath;
    int m_hoverRow = -1;
};

} // namespace ElPlus
