using System.Windows;
using System.Windows.Controls;

namespace ElPlus.Demo.Pages;

public partial class AiPage : UserControl
{
    private int _stepIndex;
    private int _attachmentIndex;

    public AiPage()
    {
        InitializeComponent();
        ComposerDemo.Text = "请把设置页拆成 ElPromptComposer，并补上推理轨迹展示。";
        ComposerDemo.AddAttachment("设计稿.png", "1.2 MB");
        ComposerDemo.AddAttachment("接口说明.md", "8 KB");
        ResetTrace();
        TraceDemo.ExpandedChanged += (_, _) =>
            TraceEventText.Text = TraceDemo.IsExpanded ? "ExpandedChanged：已展开" : "ExpandedChanged：已折叠";
    }

    private void OnComposerTextChanged(object? sender, EventArgs e)
    {
        ComposerEventText.Text = $"TextChanged · {ComposerDemo.Text.Length} 字 · CanSubmit={ComposerDemo.CanSubmit}";
    }

    private void OnSendRequested(object? sender, EventArgs e)
    {
        ComposerDemo.IsStreaming = true;
        ComposerDemo.StatusText = "正在生成回答…";
        ComposerEventText.Text = $"SendRequested：{ComposerDemo.Text.Trim()}";
    }

    private void OnStopRequested(object? sender, EventArgs e)
    {
        ComposerDemo.IsStreaming = false;
        ComposerDemo.StatusText = "已停止 · 可继续编辑";
        ComposerEventText.Text = "StopRequested：已停止生成";
    }

    private void OnAddAttachment(object sender, RoutedEventArgs e)
    {
        _attachmentIndex++;
        ComposerDemo.AddAttachment($"补充材料-{_attachmentIndex}.pdf", "256 KB");
        ComposerEventText.Text = $"AddAttachment：{ComposerDemo.Attachments.Count} 个附件";
    }

    private void OnClearComposer(object sender, RoutedEventArgs e)
    {
        ComposerDemo.Clear();
        ComposerDemo.StatusText = "已清空 · 等待输入";
        ComposerEventText.Text = "Clear：文本与附件已清空";
    }

    private void OnToggleStreaming(object sender, RoutedEventArgs e)
    {
        ComposerDemo.IsStreaming = !ComposerDemo.IsStreaming;
        ComposerDemo.StatusText = ComposerDemo.IsStreaming ? "正在生成回答…" : "就绪 · Enter 发送 / Shift+Enter 换行";
        ComposerEventText.Text = ComposerDemo.IsStreaming
            ? $"IsStreaming=True · ActionText={ComposerDemo.ActionText}"
            : $"IsStreaming=False · ActionText={ComposerDemo.ActionText}";
    }

    private void OnAdvanceStep(object sender, RoutedEventArgs e)
    {
        var items = TraceDemo.Items;
        if (items.Count == 0)
        {
            return;
        }

        if (_stepIndex < items.Count)
        {
            items[_stepIndex].Status = ElReasoningStepStatus.Success;
            _stepIndex++;
            if (_stepIndex < items.Count)
            {
                items[_stepIndex].Status = ElReasoningStepStatus.Running;
                TraceEventText.Text = $"步骤 {_stepIndex} 进行中：{items[_stepIndex].Title}";
            }
            else
            {
                TraceDemo.IsRunning = false;
                TraceDemo.Summary = "共 5 步 · 全部完成";
                TraceEventText.Text = "全部步骤已完成";
            }
        }
    }

    private void OnResetTrace(object sender, RoutedEventArgs e)
    {
        ResetTrace();
        TraceEventText.Text = "已重置轨迹";
    }

    private void ResetTrace()
    {
        _stepIndex = 0;
        TraceDemo.IsRunning = true;
        TraceDemo.Summary = "共 5 步 · 2.6 秒";
        TraceDemo.Items.Clear();
        TraceDemo.Items.Add(new ElReasoningStep(
            "解析用户意图",
            "识别目标组件、交互约束与交付范围",
            ElReasoningStepStatus.Success,
            "0.3 秒"));
        TraceDemo.Items.Add(new ElReasoningStep(
            "检索项目上下文",
            "读取 ElInputTag / ElMention 模板约定与组件令牌清单",
            ElReasoningStepStatus.Success,
            "0.9 秒"));
        TraceDemo.Items.Add(new ElReasoningStep(
            "校验外部文档",
            "未配置联网检索工具，按策略跳过",
            ElReasoningStepStatus.Skipped,
            "0.0 秒"));
        TraceDemo.Items.Add(new ElReasoningStep(
            "文档索引回退失败",
            "远程索引不可用，已切换到本地令牌表继续",
            ElReasoningStepStatus.Error,
            "0.2 秒"));
        TraceDemo.Items.Add(new ElReasoningStep(
            "生成实现方案",
            "正在对照 WPF 与 WinForms 两侧模板 / 自绘规则输出改动",
            ElReasoningStepStatus.Running,
            "1.2 秒"));

        CollapsedTraceDemo.Items.Clear();
        CollapsedTraceDemo.Items.Add(new ElReasoningStep(
            "读取本地令牌表",
            "成功载入 120 项组件令牌",
            ElReasoningStepStatus.Success,
            "0.1 秒"));
    }
}
