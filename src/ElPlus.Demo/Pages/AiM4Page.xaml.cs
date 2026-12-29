using System.Windows;
using System.Windows.Controls;
using ElPlus;

namespace ElPlus.Demo.Pages;

public partial class AiM4Page : UserControl
{
    private const string InitialMarkdown =
        "### 构建计划\n" +
        "1. 安装依赖并执行构建脚本\n" +
        "2. 运行单元测试并汇总结果\n\n" +
        "```bash\nnpm run build -- --mode production\n```\n";

    private const string ChunkMarkdown =
        "\n构建已完成，产物位于 `dist/`。\n\n" +
        "```ts\nexport const ready = true;\n```\n";

    private readonly string[] _extraLogs =
    {
        "vite build --mode production",
        "transforming 248 modules...",
        "✓ built in 2.31s",
    };

    private int _logIndex;
    private int _stage;
    private ElAgentNode _root = null!;
    private ElAgentNode _buildAgent = null!;
    private ElAgentNode _testAgent = null!;
    private ElAgentNode _deployAgent = null!;

    public AiM4Page()
    {
        InitializeComponent();
        SeedApproval();
        SeedTerminal();
        SeedTree();
        SeedStream();
    }

    /// <summary>滚动到页面底部（供截图脚本捕获用法区块）。</summary>
    public void ScrollToEnd() => RootScroll.ScrollToEnd();

    private void SeedApproval()
    {
        ApprovalDemo.Title = "操作确认";
        ApprovalDemo.ToolName = "run_shell";
        ApprovalDemo.Description = "Agent 请求在本地执行构建脚本，将写入 dist/ 目录。";
        ApprovalDemo.Arguments = "npm run build -- --mode production";
        ApprovalDemo.RiskLevel = ElApprovalRiskLevel.High;
        ApprovalDemo.Decision = ElApprovalDecision.Pending;
        ApprovalEventText.Text = "等待审批：允许本次 / 始终允许 / 拒绝";
    }

    private void SeedTerminal()
    {
        TerminalDemo.Title = "终端 · 构建输出";
        TerminalDemo.IsRunning = true;
        TerminalDemo.ExitCode = null;
        TerminalDemo.Lines.Clear();
        TerminalDemo.AppendLine("$ npm run build", ElTerminalLineKind.Command);
        TerminalDemo.AppendLine("vite v5.4.0 building for production...", ElTerminalLineKind.Info);
        TerminalDemo.AppendChunk("transforming", ElTerminalLineKind.Output);
        TerminalDemo.AppendChunk(" 248 modules...", ElTerminalLineKind.Output);
        _logIndex = 0;
        TerminalEventText.Text = $"状态：{TerminalDemo.StatusText}";
    }

    private void SeedTree()
    {
        _buildAgent = new ElAgentNode("构建 Agent", "已生成 dist/ 产物", ElAgentStepStatus.Success, "2.3 秒", isExpanded: true);
        _buildAgent.Children.Add(new ElAgentNode("解析依赖", "锁定 248 个模块", ElAgentStepStatus.Success, "0.4 秒"));
        _buildAgent.Children.Add(new ElAgentNode("打包产物", "生成 main.js / style.css", ElAgentStepStatus.Success, "1.9 秒"));

        _testAgent = new ElAgentNode("测试 Agent", "正在运行单元测试", ElAgentStepStatus.Running, "1.1 秒", isExpanded: false);
        _testAgent.Children.Add(new ElAgentNode("单元测试", "WPF + WinForms 双端", ElAgentStepStatus.Running, "1.1 秒"));
        _testAgent.Children.Add(new ElAgentNode("规范守卫", null, ElAgentStepStatus.Pending, null));

        _deployAgent = new ElAgentNode("部署 Agent", "等待测试通过后触发", ElAgentStepStatus.Pending, null);

        _root = new ElAgentNode("主控 Agent", "编排构建、测试与部署", ElAgentStepStatus.Running, "3.4 秒", isExpanded: true);
        _root.Children.Add(_buildAgent);
        _root.Children.Add(_testAgent);
        _root.Children.Add(_deployAgent);

        TreeDemo.Title = "Agent 协作树";
        TreeDemo.Summary = "主控 + 3 个子 Agent · 2 完成 · 1 运行中";
        TreeDemo.Items.Clear();
        TreeDemo.Items.Add(_root);
        _stage = 0;
        TreeEventText.Text = "展开 / 折叠 / 推进状态";
    }

    private void SeedStream()
    {
        StreamDemo.IsStreaming = true;
        StreamDemo.Source = InitialMarkdown;
        StreamEventText.Text = "IsStreaming = True";
    }

    private void OnApprovalDecided(object? sender, ElApprovalDecidedEventArgs e)
    {
        ApprovalEventText.Text = $"Decided：{e.Decision} · 结果条已切换";
    }

    private void OnResetApproval(object sender, RoutedEventArgs e)
    {
        ApprovalDemo.Decision = ElApprovalDecision.Pending;
        ApprovalEventText.Text = "Decision 已重置为 Pending";
    }

    private void OnAppendLog(object sender, RoutedEventArgs e)
    {
        var line = _extraLogs[_logIndex % _extraLogs.Length];
        _logIndex++;
        TerminalDemo.AppendLine(line, ElTerminalLineKind.Output);
        TerminalEventText.Text = $"行数 = {TerminalDemo.Lines.Count}";
    }

    private void OnRunSuccess(object sender, RoutedEventArgs e)
    {
        TerminalDemo.AppendLine("✓ built in 2.31s", ElTerminalLineKind.Success);
        TerminalDemo.IsRunning = false;
        TerminalDemo.ExitCode = 0;
        TerminalEventText.Text = "ExitCode = " + TerminalDemo.ExitCode;
    }

    private void OnRunFailed(object sender, RoutedEventArgs e)
    {
        TerminalDemo.AppendLine("error: test failed (exit code 1)", ElTerminalLineKind.Error);
        TerminalDemo.IsRunning = false;
        TerminalDemo.ExitCode = 1;
        TerminalEventText.Text = "ExitCode = " + TerminalDemo.ExitCode;
    }

    private void OnClearTerminal(object sender, RoutedEventArgs e)
    {
        TerminalDemo.Clear();
        TerminalEventText.Text = "已清空（状态保持）";
    }

    private void OnExpandAll(object sender, RoutedEventArgs e)
    {
        SetExpanded(_root, true);
        TreeEventText.Text = "全部展开";
    }

    private void OnCollapseAll(object sender, RoutedEventArgs e)
    {
        SetExpanded(_root, false);
        TreeEventText.Text = "全部折叠";
    }

    private void OnAdvanceTree(object sender, RoutedEventArgs e)
    {
        _stage = (_stage + 1) % 3;
        if (_stage == 0)
        {
            _testAgent.Status = ElAgentStepStatus.Running;
            _testAgent.Detail = "正在运行单元测试";
            _testAgent.DurationText = "1.1 秒";
            _deployAgent.Status = ElAgentStepStatus.Pending;
            _deployAgent.Detail = "等待测试通过后触发";
            TreeEventText.Text = "阶段 1：测试运行中";
        }
        else if (_stage == 1)
        {
            _testAgent.Status = ElAgentStepStatus.Success;
            _testAgent.Detail = "12 个用例全部通过";
            _testAgent.DurationText = "1.8 秒";
            _deployAgent.Status = ElAgentStepStatus.Running;
            _deployAgent.Detail = "正在部署预发环境";
            _deployAgent.DurationText = "0.6 秒";
            TreeEventText.Text = "阶段 2：部署启动";
        }
        else
        {
            _deployAgent.Status = ElAgentStepStatus.Success;
            _deployAgent.Detail = "预发环境发布完成";
            _deployAgent.DurationText = "2.1 秒";
            _root.Status = ElAgentStepStatus.Success;
            _root.Detail = "全部子任务完成";
            _root.DurationText = "5.2 秒";
            TreeEventText.Text = "阶段 3：全部完成";
        }
    }

    private void OnMarkdownCodeCopied(object? sender, ElMarkdownCodeEventArgs e)
    {
        StreamEventText.Text = $"已复制 {e.Language ?? "text"}（{e.Code.Length}）";
    }

    private void OnAppendChunk(object sender, RoutedEventArgs e)
    {
        StreamDemo.AppendChunk(ChunkMarkdown);
        StreamEventText.Text = $"Source.Length = {StreamDemo.Source.Length}";
    }

    private void OnFinishStreaming(object sender, RoutedEventArgs e)
    {
        StreamDemo.IsStreaming = false;
        StreamEventText.Text = "IsStreaming = False";
    }

    private void OnResetStream(object sender, RoutedEventArgs e)
    {
        StreamDemo.IsStreaming = true;
        StreamDemo.Source = InitialMarkdown;
        StreamEventText.Text = "已重置";
    }

    private static void SetExpanded(ElAgentNode node, bool expanded)
    {
        node.IsExpanded = expanded;
        foreach (var child in node.Children)
        {
            SetExpanded(child, expanded);
        }
    }
}
