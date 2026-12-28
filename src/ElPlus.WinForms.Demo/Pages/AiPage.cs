using System.Drawing;
using System.Windows.Forms;

namespace ElPlus.WinForms.Demo.Pages;

/// <summary>AI 场景展示页：ElPromptComposer 与 ElReasoningTrace（M1）。</summary>
internal sealed class AiPage : PageBase
{
    private readonly ElPromptComposer _composer;
    private readonly ElReasoningTrace _trace;
    private readonly Label _composerStatus;
    private readonly Label _traceStatus;
    private int _stepIndex;
    private int _attachmentIndex;

    public AiPage()
        : base(
            "AI 场景 · 提示词输入与推理轨迹",
            "ElPromptComposer（多行输入 / 附件 chip / 模型与状态 / 流式停止）与 ElReasoningTrace（可折叠步骤、状态语义色、自动高度）；原生自绘并随深浅主题即时刷新。")
    {
        _composer = new ElPromptComposer
        {
            Size = new Size(790, 170),
            Placeholder = "描述你希望 AI 完成的任务…",
            ModelName = "ElPlus-AI · 预览模型",
            StatusText = "就绪 · Enter 发送 / Shift+Enter 换行",
            Margin = new Padding(0, 0, 0, 8),
        };
        _composerStatus = CreateLabel("就绪");
        _composer.AddAttachment("设计稿.png", "1.2 MB");
        _composer.AddAttachment("接口说明.md", "8 KB");
        _composer.Text = "请把设置页拆成 ElPromptComposer，并补上推理轨迹展示。";
        _composer.SendRequested += (_, _) =>
        {
            _composer.IsStreaming = true;
            _composer.StatusText = "正在生成回答…";
            _composerStatus.Text = $"SendRequested：{_composer.Text.Trim()}";
        };
        _composer.StopRequested += (_, _) =>
        {
            _composer.IsStreaming = false;
            _composer.StatusText = "已停止 · 可继续编辑";
            _composerStatus.Text = "StopRequested：已停止生成";
        };

        BuildComposerCard();

        _trace = new ElReasoningTrace
        {
            Width = 790,
            Margin = new Padding(0, 0, 0, 8),
        };
        _traceStatus = CreateLabel("点击头部或按 Space / Enter 切换展开");
        _trace.ExpandedChanged += (_, _) =>
        {
            _traceStatus.Text = _trace.IsExpanded ? "ExpandedChanged：已展开" : "ExpandedChanged：已折叠";
        };
        ResetTrace();

        BuildTraceCard();
    }

    private void BuildComposerCard()
    {
        var content = FitCard(CreateCard(
            "ElPromptComposer · AI 提示词输入器",
            "内部多行原生 TextBox 保留 IME / 选区 / 剪贴板；Enter 提交、Shift+Enter 换行，组合输入中的 Enter 不误触发送；IsStreaming=True 时动作按钮切换为停止。"));

        content.Controls.Add(_composer);
        content.SetFlowBreak(_composer, true);

        var actions = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0),
        };
        var addButton = new ElButton { Text = "添加附件", Width = 104, Margin = new Padding(0, 0, 8, 0) };
        addButton.Click += (_, _) =>
        {
            _attachmentIndex++;
            _composer.AddAttachment($"补充材料-{_attachmentIndex}.pdf", "256 KB");
            _composerStatus.Text = $"AddAttachment：{_composer.Attachments.Count} 个附件";
        };
        var clearButton = new ElButton { Text = "清空", Width = 88, Margin = new Padding(0, 0, 8, 0) };
        clearButton.Click += (_, _) =>
        {
            _composer.Clear();
            _composer.StatusText = "已清空 · 等待输入";
            _composerStatus.Text = "Clear：文本与附件已清空";
        };
        var streamButton = new ElButton { Text = "切换流式状态", Width = 128, Margin = new Padding(0, 0, 8, 0) };
        streamButton.Click += (_, _) =>
        {
            _composer.IsStreaming = !_composer.IsStreaming;
            _composer.StatusText = _composer.IsStreaming ? "正在生成回答…" : "就绪 · Enter 发送 / Shift+Enter 换行";
            _composerStatus.Text = $"IsStreaming={_composer.IsStreaming} · ActionText={_composer.ActionText}";
        };
        actions.Controls.Add(addButton);
        actions.Controls.Add(clearButton);
        actions.Controls.Add(streamButton);
        actions.Controls.Add(_composerStatus);
        content.Controls.Add(actions);
        content.SetFlowBreak(actions, true);
    }

    private void BuildTraceCard()
    {
        var content = FitCard(CreateCard(
            "ElReasoningTrace · 思考 / 执行轨迹",
            "默认折叠的头部（标题 / 摘要 / 运行中圆点）与可展开步骤；步骤状态映射到主题语义色，模型属性变化通过 INotifyPropertyChanged 实时重算高度并重绘。"));

        content.Controls.Add(_trace);
        content.SetFlowBreak(_trace, true);

        var actions = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0),
        };
        var advanceButton = new ElButton { Text = "模拟下一步", Width = 112, Margin = new Padding(0, 0, 8, 0) };
        advanceButton.Click += (_, _) => AdvanceStep();
        var resetButton = new ElButton { Text = "重置轨迹", Width = 100, Margin = new Padding(0, 0, 8, 0) };
        resetButton.Click += (_, _) =>
        {
            ResetTrace();
            _traceStatus.Text = "已重置轨迹";
        };
        actions.Controls.Add(advanceButton);
        actions.Controls.Add(resetButton);
        actions.Controls.Add(_traceStatus);
        content.Controls.Add(actions);
        content.SetFlowBreak(actions, true);
    }

    private static FlowLayoutPanel FitCard(FlowLayoutPanel content)
    {
        content.Width = 790;
        if (content.Parent is Control card)
        {
            card.Width = 830;
        }

        return content;
    }

    private void AdvanceStep()
    {
        if (_stepIndex >= _trace.Items.Count)
        {
            return;
        }

        _trace.Items[_stepIndex].Status = ElReasoningStepStatus.Success;
        _stepIndex++;
        if (_stepIndex < _trace.Items.Count)
        {
            _trace.Items[_stepIndex].Status = ElReasoningStepStatus.Running;
            _traceStatus.Text = $"步骤 {_stepIndex} 进行中：{_trace.Items[_stepIndex].Title}";
        }
        else
        {
            _trace.IsRunning = false;
            _trace.Summary = "共 5 步 · 全部完成";
            _traceStatus.Text = "全部步骤已完成";
        }
    }

    private void ResetTrace()
    {
        _stepIndex = 0;
        _trace.Items.Clear();
        _trace.Items.Add(new ElReasoningStep(
            "解析用户意图",
            "识别目标组件、交互约束与交付范围",
            ElReasoningStepStatus.Success,
            "0.3 秒"));
        _trace.Items.Add(new ElReasoningStep(
            "检索项目上下文",
            "读取 ElInputTag / ElMention 原生自绘约定与令牌清单",
            ElReasoningStepStatus.Success,
            "0.9 秒"));
        _trace.Items.Add(new ElReasoningStep(
            "校验外部文档",
            "未配置联网检索工具，按策略跳过",
            ElReasoningStepStatus.Skipped,
            "0.0 秒"));
        _trace.Items.Add(new ElReasoningStep(
            "文档索引回退失败",
            "远程索引不可用，已切换到本地令牌表继续",
            ElReasoningStepStatus.Error,
            "0.2 秒"));
        _trace.Items.Add(new ElReasoningStep(
            "生成实现方案",
            "正在对照 WPF 与 WinForms 两侧模板 / 自绘规则输出改动",
            ElReasoningStepStatus.Running,
            "1.2 秒"));
        _trace.Summary = "共 5 步 · 2.6 秒";
        _trace.IsRunning = true;
        _trace.IsExpanded = true;
    }
}
