using System.Drawing;
using System.Windows.Forms;

namespace ElPlus.WinForms.Demo.Pages;

/// <summary>AI 场景展示页：ElApprovalCard / ElTerminalView / ElAgentTree / ElMarkdown 流式增强（M4 Agent 工作台）。</summary>
internal sealed class AiM4Page : PageBase
{
    private const string InitialMarkdown =
        "### 构建计划\r\n" +
        "1. 安装依赖并执行构建脚本\r\n" +
        "2. 运行单元测试并汇总结果\r\n\r\n" +
        "```bash\r\n" +
        "npm run build -- --mode production\r\n" +
        "```\r\n";

    private const string ChunkMarkdown =
        "\r\n构建已完成，产物位于 `dist/`。\r\n\r\n" +
        "```ts\r\n" +
        "export const ready = true;\r\n" +
        "```\r\n";

    private readonly ElApprovalCard _approval;
    private readonly ElTerminalView _terminal;
    private readonly ElAgentTree _tree;
    private readonly ElMarkdown _markdown;
    private readonly Label _approvalStatus;
    private readonly Label _terminalStatus;
    private readonly Label _treeStatus;
    private readonly Label _markdownStatus;
    private readonly ElAgentNode _root;
    private readonly ElAgentNode _testAgent;
    private readonly ElAgentNode _deployAgent;
    private readonly string[] _extraLogs =
    {
        "vite build --mode production",
        "transforming 248 modules...",
        "✓ built in 2.31s",
    };
    private int _logIndex;
    private int _stage;

    public AiM4Page()
        : base(
            "AI 场景 · 审批 / 终端 / 协作树 / 流式 Markdown",
            "ElApprovalCard、ElTerminalView、ElAgentTree 与流式 ElMarkdown 交互示例。")
    {
        _approvalStatus = CreateStatusLabel("等待审批：允许本次 / 始终允许 / 拒绝");
        _approval = new ElApprovalCard
        {
            Width = 378,
            Title = "操作确认",
            ToolName = "run_shell",
            Description = "Agent 请求在本地执行构建脚本，将写入 dist/ 目录。",
            Arguments = "npm run build -- --mode production",
            RiskLevel = ElApprovalRiskLevel.High,
            Margin = new Padding(0, 0, 0, 4),
        };
        _approval.Decided += (_, e) =>
        {
            _approvalStatus.Text = $"Decided：{e.Decision} · 结果条已切换";
        };

        _terminalStatus = CreateStatusLabel("StatusText = 运行中");
        _terminal = new ElTerminalView
        {
            Size = new Size(378, 146),
            Title = "终端 · 构建输出",
            IsRunning = true,
            Margin = new Padding(0, 0, 0, 4),
        };
        _terminal.AppendLine("$ npm run build", ElTerminalLineKind.Command);
        _terminal.AppendLine("vite v5.4.0 building for production...", ElTerminalLineKind.Info);
        _terminal.AppendChunk("transforming", ElTerminalLineKind.Output);
        _terminal.AppendChunk(" 248 modules...", ElTerminalLineKind.Output);

        _root = new ElAgentNode("主控 Agent", "编排构建、测试与部署", ElAgentStepStatus.Running, "3.4 秒", isExpanded: true);
        var buildAgent = new ElAgentNode("构建 Agent", "已生成 dist/ 产物", ElAgentStepStatus.Success, "2.3 秒", isExpanded: true);
        buildAgent.Children.Add(new ElAgentNode("解析依赖", "锁定 248 个模块", ElAgentStepStatus.Success, "0.4 秒"));
        buildAgent.Children.Add(new ElAgentNode("打包产物", "生成 main.js / style.css", ElAgentStepStatus.Success, "1.9 秒"));
        _testAgent = new ElAgentNode("测试 Agent", "正在运行单元测试", ElAgentStepStatus.Running, "1.1 秒", isExpanded: false);
        _testAgent.Children.Add(new ElAgentNode("单元测试", "WPF + WinForms 双端", ElAgentStepStatus.Running, "1.1 秒"));
        _testAgent.Children.Add(new ElAgentNode("规范守卫", null, ElAgentStepStatus.Pending, null));
        _deployAgent = new ElAgentNode("部署 Agent", "等待测试通过后触发", ElAgentStepStatus.Pending, null);
        _root.Children.Add(buildAgent);
        _root.Children.Add(_testAgent);
        _root.Children.Add(_deployAgent);

        _treeStatus = CreateStatusLabel("展开 / 折叠 / 推进状态");
        _treeStatus.Margin = new Padding(8, 0, 0, 0);
        _tree = new ElAgentTree
        {
            Width = 378,
            Title = "Agent 协作树",
            Summary = "主控 + 3 个子 Agent · 2 完成 · 1 运行中",
            Margin = new Padding(0, 0, 0, 4),
        };
        _tree.Items.Add(_root);

        _markdownStatus = CreateStatusLabel("IsStreaming = True · 点击“复制”触发 CodeCopied");
        _markdown = new ElMarkdown
        {
            Size = new Size(378, 162),
            IsStreaming = true,
            Source = InitialMarkdown,
            Margin = new Padding(0, 0, 0, 4),
        };
        _markdown.CodeCopied += (_, e) =>
        {
            _markdownStatus.Text = $"CodeCopied：{e.Language ?? "text"} · {e.Code.Length} 字符";
        };

        BuildLayout();
    }

    private void BuildLayout()
    {
        var row = new FlowLayoutPanel
        {
            Width = 852,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0, 0, 0, 12),
        };
        var left = new FlowLayoutPanel
        {
            Width = 410,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0, 0, 12, 0),
        };
        var right = new FlowLayoutPanel
        {
            Width = 410,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0),
        };

        BuildApprovalCard(left);
        BuildMarkdownCard(left);
        BuildTerminalCard(right);
        BuildTreeCard(right);

        row.Controls.Add(left);
        row.Controls.Add(right);
        Body.Controls.Add(row);
        Body.SetFlowBreak(row, true);

        BuildUsageCard();
    }

    private void BuildApprovalCard(FlowLayoutPanel column)
    {
        var content = CreateNarrowCard(column, "ElApprovalCard · 人工审批", "风险徽标、工具与参数、允许本次 / 始终允许 / 拒绝。");
        content.Controls.Add(_approval);
        var actions = CreateToolbar();
        var resetButton = new ElButton { Text = "重置审批", Width = 84, Margin = new Padding(0, 0, 6, 0) };
        resetButton.Click += (_, _) =>
        {
            _approval.Decision = ElApprovalDecision.Pending;
            _approvalStatus.Text = "Decision 已重置为 Pending";
        };
        actions.Controls.Add(resetButton);
        actions.Controls.Add(_approvalStatus);
        content.Controls.Add(actions);
    }

    private void BuildMarkdownCard(FlowLayoutPanel column)
    {
        var content = CreateNarrowCard(column, "ElMarkdown · 流式输出与代码块复制", "流式光标与代码块复制（语言标签 + 复制按钮）。");
        content.Controls.Add(_markdown);
        var actions = CreateToolbar();
        var chunkButton = new ElButton { Text = "追加片段", Width = 84, Margin = new Padding(0, 0, 6, 0) };
        chunkButton.Click += (_, _) =>
        {
            _markdown.AppendChunk(ChunkMarkdown);
            _markdownStatus.Text = $"已追加片段 · Source.Length = {_markdown.Source.Length}";
        };
        var finishButton = new ElButton { Text = "完成流式", Width = 84, Margin = new Padding(0, 0, 6, 0) };
        finishButton.Click += (_, _) =>
        {
            _markdown.IsStreaming = false;
            _markdownStatus.Text = "IsStreaming = False · 光标已隐藏";
        };
        var resetButton = new ElButton { Text = "重置", Width = 62, Margin = new Padding(0, 0, 6, 0) };
        resetButton.Click += (_, _) =>
        {
            _markdown.IsStreaming = true;
            _markdown.Source = InitialMarkdown;
            _markdownStatus.Text = "已重置为流式初始状态";
        };
        actions.Controls.Add(chunkButton);
        actions.Controls.Add(finishButton);
        actions.Controls.Add(resetButton);
        content.Controls.Add(actions);
        content.Controls.Add(_markdownStatus);
    }

    private void BuildTerminalCard(FlowLayoutPanel column)
    {
        var content = CreateNarrowCard(column, "ElTerminalView · 终端输出", "运行中 / 成功 / 失败三态；AppendChunk 合并同行。");
        content.Controls.Add(_terminal);
        var actions = CreateToolbar();
        var logButton = new ElButton { Text = "追加日志", Width = 84, Margin = new Padding(0, 0, 6, 0) };
        logButton.Click += (_, _) =>
        {
            var line = _extraLogs[_logIndex % _extraLogs.Length];
            _logIndex++;
            _terminal.AppendLine(line, ElTerminalLineKind.Output);
            _terminalStatus.Text = $"Lines.Count = {_terminal.Lines.Count}";
        };
        var okButton = new ElButton { Text = "运行成功", Width = 84, Margin = new Padding(0, 0, 6, 0) };
        okButton.Click += (_, _) =>
        {
            _terminal.AppendLine("✓ built in 2.31s", ElTerminalLineKind.Success);
            _terminal.IsRunning = false;
            _terminal.ExitCode = 0;
            _terminalStatus.Text = "StatusText = " + _terminal.StatusText;
        };
        var failButton = new ElButton { Text = "运行失败", Width = 84, Margin = new Padding(0, 0, 6, 0) };
        failButton.Click += (_, _) =>
        {
            _terminal.AppendLine("error: test failed (exit code 1)", ElTerminalLineKind.Error);
            _terminal.IsRunning = false;
            _terminal.ExitCode = 1;
            _terminalStatus.Text = "StatusText = " + _terminal.StatusText;
        };
        var clearButton = new ElButton { Text = "清空", Width = 62, Margin = new Padding(0, 0, 0, 0) };
        clearButton.Click += (_, _) =>
        {
            _terminal.Clear();
            _terminalStatus.Text = $"Lines.Count = {_terminal.Lines.Count} · 状态保持 {_terminal.StatusText}";
        };
        actions.Controls.Add(logButton);
        actions.Controls.Add(okButton);
        actions.Controls.Add(failButton);
        actions.Controls.Add(clearButton);
        content.Controls.Add(actions);
        content.Controls.Add(_terminalStatus);
    }

    private void BuildTreeCard(FlowLayoutPanel column)
    {
        var content = CreateNarrowCard(column, "ElAgentTree · Agent 协作树", "多 Agent 层级；五态状态点；IsExpanded 双向绑定。");
        content.Controls.Add(_tree);
        var actions = CreateToolbar();
        var expandButton = new ElButton { Text = "全部展开", Width = 74, Margin = new Padding(0, 0, 6, 0) };
        expandButton.Click += (_, _) =>
        {
            SetExpanded(_root, true);
            _treeStatus.Text = "全部展开";
        };
        var collapseButton = new ElButton { Text = "全部折叠", Width = 74, Margin = new Padding(0, 0, 6, 0) };
        collapseButton.Click += (_, _) =>
        {
            SetExpanded(_root, false);
            _treeStatus.Text = "全部折叠";
        };
        var advanceButton = new ElButton { Text = "推进状态", Width = 74, Margin = new Padding(0, 0, 0, 0) };
        advanceButton.Click += (_, _) => AdvanceTree();
        actions.Controls.Add(expandButton);
        actions.Controls.Add(collapseButton);
        actions.Controls.Add(advanceButton);
        actions.Controls.Add(_treeStatus);
        content.Controls.Add(actions);
    }

    private void AdvanceTree()
    {
        _stage = (_stage + 1) % 3;
        if (_stage == 0)
        {
            _testAgent.Status = ElAgentStepStatus.Running;
            _testAgent.Detail = "正在运行单元测试";
            _testAgent.DurationText = "1.1 秒";
            _deployAgent.Status = ElAgentStepStatus.Pending;
            _deployAgent.Detail = "等待测试通过后触发";
            _treeStatus.Text = "阶段 1：测试运行中";
        }
        else if (_stage == 1)
        {
            _testAgent.Status = ElAgentStepStatus.Success;
            _testAgent.Detail = "12 个用例全部通过";
            _testAgent.DurationText = "1.8 秒";
            _deployAgent.Status = ElAgentStepStatus.Running;
            _deployAgent.Detail = "正在部署预发环境";
            _deployAgent.DurationText = "0.6 秒";
            _treeStatus.Text = "阶段 2：部署启动";
        }
        else
        {
            _deployAgent.Status = ElAgentStepStatus.Success;
            _deployAgent.Detail = "预发环境发布完成";
            _deployAgent.DurationText = "2.1 秒";
            _root.Status = ElAgentStepStatus.Success;
            _root.Detail = "全部子任务完成";
            _root.DurationText = "5.2 秒";
            _treeStatus.Text = "阶段 3：全部完成";
        }
    }

    private static void SetExpanded(ElAgentNode node, bool expanded)
    {
        node.IsExpanded = expanded;
        foreach (var child in node.Children)
        {
            SetExpanded(child, expanded);
        }
    }

    private void BuildUsageCard()
    {
        var card = new FlowLayoutPanel
        {
            Width = 836,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(14, 12, 14, 14),
            Margin = new Padding(0),
            BackColor = ElWinThemeManager.Current.Color("BgBase"),
        };
        var heading = new Label
        {
            Text = "原生用法",
            AutoSize = true,
            Font = new Font("Microsoft YaHei UI", 11.5f, FontStyle.Bold),
            Margin = new Padding(0, 0, 0, 8),
        };
        card.Controls.Add(heading);
        OnTheme(theme =>
        {
            card.BackColor = theme.Color("BgBase");
            heading.ForeColor = theme.Color("TextPrimary");
            card.Invalidate();
        });
        card.Paint += (_, e) =>
        {
            var theme = ElWinThemeManager.ResolveFor(card);
            using var pen = new Pen(theme.Color("BorderLight"));
            e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
        };
        var code = new Label
        {
            AutoSize = true,
            Font = new Font("Consolas", 9f),
            Margin = new Padding(0),
            Text = "var approval = new ElApprovalCard { ToolName = \"run_shell\", Arguments = \"npm run build\", RiskLevel = ElApprovalRiskLevel.High };\r\napproval.Decided += (_, e) => Log(e.Decision);\r\nvar terminal = new ElTerminalView { Title = \"终端\" }; terminal.AppendChunk(\"transforming\"); terminal.ExitCode = 0;\r\nvar tree = new ElAgentTree(); tree.Items.Add(new ElAgentNode(\"主控 Agent\", status: ElAgentStepStatus.Running));\r\nvar markdown = new ElMarkdown { IsStreaming = true, Source = \"### 构建计划\" }; markdown.AppendChunk(\"…\");",
        };
        OnTheme(theme => code.ForeColor = theme.Color("TextRegular"));
        card.Controls.Add(code);
        Body.Controls.Add(card);
        Body.SetFlowBreak(card, true);
    }

    private FlowLayoutPanel CreateNarrowCard(FlowLayoutPanel column, string heading, string description)
    {
        var card = new FlowLayoutPanel
        {
            Width = 410,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(14, 10, 14, 10),
            Margin = new Padding(0, 0, 0, 8),
            BackColor = ElWinThemeManager.Current.Color("BgBase"),
        };
        var headingLabel = new Label
        {
            Text = heading,
            AutoSize = true,
            Font = new Font("Microsoft YaHei UI", 11.5f, FontStyle.Bold),
            Margin = new Padding(0, 0, 0, 2),
        };
        var descLabel = new Label
        {
            Text = description,
            AutoSize = true,
            MaximumSize = new Size(370, 0),
            Font = new Font("Microsoft YaHei UI", 9f),
            Margin = new Padding(0, 0, 0, 6),
        };
        var content = new FlowLayoutPanel
        {
            Width = 378,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0),
        };
        card.Controls.Add(headingLabel);
        card.Controls.Add(descLabel);
        card.Controls.Add(content);
        OnTheme(theme =>
        {
            card.BackColor = theme.Color("BgBase");
            headingLabel.ForeColor = theme.Color("TextPrimary");
            descLabel.ForeColor = theme.Color("TextSecondary");
            card.Invalidate();
        });
        card.Paint += (_, e) =>
        {
            var theme = ElWinThemeManager.ResolveFor(card);
            using var pen = new Pen(theme.Color("BorderLight"));
            e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
        };
        column.Controls.Add(card);
        return content;
    }

    private static FlowLayoutPanel CreateToolbar() => new()
    {
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        FlowDirection = FlowDirection.LeftToRight,
        WrapContents = false,
        BackColor = Color.Transparent,
        Margin = new Padding(0),
    };

    private Label CreateStatusLabel(string text)
    {
        var label = new Label
        {
            Text = text,
            AutoSize = true,
            MaximumSize = new Size(360, 0),
            Font = new Font("Microsoft YaHei UI", 9f),
            Margin = new Padding(0, 4, 0, 0),
        };
        OnTheme(theme => label.ForeColor = theme.Color("TextSecondary"));
        return label;
    }
}
