using System.ComponentModel;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ElPlus.WinForms.Tests;

/// <summary>AI 场景 M4：ElApprovalCard / ElTerminalView / ElAgentTree 与 ElMarkdown 流式增强的 WinForms 行为、渲染与主题测试。</summary>
public class ElAiM4ControlsTests
{
    private const uint WmLeftButtonDown = 0x0201;
    private const uint WmLeftButtonUp = 0x0202;
    private const uint WmMouseWheel = 0x020A;

    [DllImport("user32.dll")]
    private static extern bool PostMessageW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [Fact]
    public void Models_ShouldValidateAndNotify()
    {
        Assert.Equal(ElApprovalDecision.Approved, new ElApprovalDecidedEventArgs(ElApprovalDecision.Approved).Decision);
        Assert.Equal(ElApprovalDecision.ApprovedAlways, new ElApprovalDecidedEventArgs(ElApprovalDecision.ApprovedAlways).Decision);
        Assert.Equal(ElApprovalDecision.Rejected, new ElApprovalDecidedEventArgs(ElApprovalDecision.Rejected).Decision);
        Assert.Throws<ArgumentOutOfRangeException>(() => new ElApprovalDecidedEventArgs(ElApprovalDecision.Pending));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ElApprovalDecidedEventArgs((ElApprovalDecision)99));

        Assert.Throws<ArgumentNullException>(() => new ElMarkdownCodeEventArgs(null!));
        var args = new ElMarkdownCodeEventArgs("npm run build", "  bash  ");
        Assert.Equal("npm run build", args.Code);
        Assert.Equal("bash", args.Language);
        Assert.Null(new ElMarkdownCodeEventArgs("x", "   ").Language);
        Assert.Null(new ElMarkdownCodeEventArgs("x").Language);

        var line = new ElTerminalLine();
        Assert.Equal(string.Empty, line.Text);
        Assert.Equal(ElTerminalLineKind.Output, line.Kind);
        var lineChanged = new List<string>();
        ((INotifyPropertyChanged)line).PropertyChanged += (_, e) => lineChanged.Add(e.PropertyName ?? string.Empty);
        line.Text = "构建完成";
        line.Kind = ElTerminalLineKind.Success;
        Assert.Equal("构建完成", line.Text);
        Assert.Equal(ElTerminalLineKind.Success, line.Kind);
        Assert.Contains(nameof(ElTerminalLine.Text), lineChanged);
        Assert.Contains(nameof(ElTerminalLine.Kind), lineChanged);
        line.Text = null!;
        Assert.Equal(string.Empty, line.Text);
        var presetLine = new ElTerminalLine(null, ElTerminalLineKind.Error);
        Assert.Equal(string.Empty, presetLine.Text);
        Assert.Equal(ElTerminalLineKind.Error, presetLine.Kind);

        var node = new ElAgentNode();
        Assert.Equal(string.Empty, node.Title);
        Assert.Null(node.Detail);
        Assert.Equal(ElAgentStepStatus.Pending, node.Status);
        Assert.Null(node.DurationText);
        Assert.True(node.IsExpanded);
        Assert.False(node.HasChildren);
        var nodeChanged = new List<string>();
        ((INotifyPropertyChanged)node).PropertyChanged += (_, e) => nodeChanged.Add(e.PropertyName ?? string.Empty);
        node.Title = "构建 Agent";
        node.Detail = "执行 npm run build";
        node.Status = ElAgentStepStatus.Running;
        node.DurationText = "2.3 秒";
        node.IsExpanded = false;
        Assert.Equal("构建 Agent", node.Title);
        Assert.Equal("执行 npm run build", node.Detail);
        Assert.Equal(ElAgentStepStatus.Running, node.Status);
        Assert.Equal("2.3 秒", node.DurationText);
        Assert.False(node.IsExpanded);
        Assert.Contains(nameof(ElAgentNode.Title), nodeChanged);
        Assert.Contains(nameof(ElAgentNode.Detail), nodeChanged);
        Assert.Contains(nameof(ElAgentNode.Status), nodeChanged);
        Assert.Contains(nameof(ElAgentNode.DurationText), nodeChanged);
        Assert.Contains(nameof(ElAgentNode.IsExpanded), nodeChanged);

        var child = new ElAgentNode("子任务");
        node.Children.Add(child);
        Assert.True(node.HasChildren);
        Assert.Contains(nameof(ElAgentNode.HasChildren), nodeChanged);
        node.Children.Remove(child);
        Assert.False(node.HasChildren);
        Assert.Equal(2, nodeChanged.Count(n => n == nameof(ElAgentNode.HasChildren)));
        node.Title = null!;
        Assert.Equal(string.Empty, node.Title);
        var presetNode = new ElAgentNode("主控", "编排", ElAgentStepStatus.Success, "1.0 秒", isExpanded: false);
        Assert.Equal("主控", presetNode.Title);
        Assert.Equal("编排", presetNode.Detail);
        Assert.Equal(ElAgentStepStatus.Success, presetNode.Status);
        Assert.Equal("1.0 秒", presetNode.DurationText);
        Assert.False(presetNode.IsExpanded);
    }

    [Fact]
    public void ApprovalCard_LayoutClicksAndTheme_ShouldWork()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var theme = ElWinThemeManager.Current;
                using var card = new ElApprovalCard();
                Assert.Equal("操作确认", card.Title);
                Assert.Null(card.ToolName);
                Assert.Null(card.Description);
                Assert.Null(card.Arguments);
                Assert.Equal(ElApprovalRiskLevel.Medium, card.RiskLevel);
                Assert.Equal(ElApprovalDecision.Pending, card.Decision);
                Assert.Equal("允许本次", card.ApproveText);
                Assert.Equal("始终允许", card.AlwaysText);
                Assert.Equal("拒绝", card.RejectText);
                Assert.True(card.AllowAlways);
                Assert.True(card.IsPending);
                Assert.Equal(AccessibleRole.Grouping, card.AccessibleRole);
                Assert.False(card.TabStop);

                var low = ElApprovalCard.GetRiskVisual(theme, ElApprovalRiskLevel.Low);
                Assert.Equal("低风险", low.Label);
                Assert.Equal(theme.Color("SuccessLight9"), low.Background);
                Assert.Equal(theme.Color("Success"), low.Foreground);
                var medium = ElApprovalCard.GetRiskVisual(theme, ElApprovalRiskLevel.Medium);
                Assert.Equal("中风险", medium.Label);
                Assert.Equal(theme.Color("WarningLight9"), medium.Background);
                Assert.Equal(theme.Color("Warning"), medium.Foreground);
                var high = ElApprovalCard.GetRiskVisual(theme, ElApprovalRiskLevel.High);
                Assert.Equal("高风险", high.Label);
                Assert.Equal(theme.Color("DangerLight9"), high.Background);
                Assert.Equal(theme.Color("Danger"), high.Foreground);
                var approvedVisual = ElApprovalCard.GetDecisionVisual(theme, ElApprovalDecision.Approved);
                Assert.Equal("已允许本次", approvedVisual.Label);
                Assert.Equal(theme.Color("SuccessLight9"), approvedVisual.Background);
                Assert.Equal(theme.Color("Success"), approvedVisual.Foreground);
                var alwaysVisual = ElApprovalCard.GetDecisionVisual(theme, ElApprovalDecision.ApprovedAlways);
                Assert.Equal("已始终允许该操作", alwaysVisual.Label);
                Assert.Equal(theme.Color("Success"), alwaysVisual.Foreground);
                var rejectedVisual = ElApprovalCard.GetDecisionVisual(theme, ElApprovalDecision.Rejected);
                Assert.Equal("已拒绝该操作", rejectedVisual.Label);
                Assert.Equal(theme.Color("DangerLight9"), rejectedVisual.Background);
                Assert.Equal(theme.Color("Danger"), rejectedVisual.Foreground);
                var pendingVisual = ElApprovalCard.GetDecisionVisual(theme, ElApprovalDecision.Pending);
                Assert.Equal(string.Empty, pendingVisual.Label);
                Assert.Equal(theme.Color("TextSecondary"), pendingVisual.Foreground);

                var baseHeight = card.Height;
                Assert.True(baseHeight > 0);
                Assert.False(card.GetApproveBounds().IsEmpty);
                Assert.False(card.GetAlwaysBounds().IsEmpty);
                Assert.False(card.GetRejectBounds().IsEmpty);
                card.Width = 378;
                card.ToolName = "run_shell";
                card.Description = "Agent 请求在本地执行构建脚本，将写入 dist/ 目录。";
                card.Arguments = "npm run build -- --mode production";
                card.RiskLevel = ElApprovalRiskLevel.High;
                Assert.Equal("run_shell", card.ToolName);
                Assert.Equal(ElApprovalRiskLevel.High, card.RiskLevel);
                Assert.True(card.Height > baseHeight);
                var fullHeight = card.Height;

                card.ToolName = "   ";
                card.Description = "";
                card.Arguments = "  ";
                Assert.Null(card.ToolName);
                Assert.Null(card.Description);
                Assert.Null(card.Arguments);
                Assert.True(card.Height < fullHeight);
                card.ToolName = "run_shell";
                card.Description = "Agent 请求在本地执行构建脚本，将写入 dist/ 目录。";
                card.Arguments = "npm run build -- --mode production";
                Assert.Equal(fullHeight, card.Height);

                using var form = WinFormsTestHost.ShowOffscreen(card, 460, 360);
                var decided = new List<ElApprovalDecision>();
                card.Decided += (_, e) => decided.Add(e.Decision);
                var approveBounds = card.GetApproveBounds();
                Assert.False(approveBounds.IsEmpty);
                Assert.True(approveBounds.Right <= card.Width + 0.5f);
                Assert.True(approveBounds.Bottom <= card.Height + 0.5f);
                Assert.Equal(ElApprovalDecision.Pending, card.Decision);
                ClickAt(card, Center(approveBounds));
                Assert.Single(decided);
                Assert.Equal(ElApprovalDecision.Approved, decided[0]);
                Assert.Equal(ElApprovalDecision.Approved, card.Decision);
                Assert.False(card.IsPending);
                Assert.True(card.GetApproveBounds().IsEmpty);
                Assert.True(card.GetAlwaysBounds().IsEmpty);
                Assert.True(card.GetRejectBounds().IsEmpty);
                Assert.False(card.Approve());
                Assert.False(card.ApproveAlways());
                Assert.False(card.Reject());
                Assert.Single(decided);

                card.Decision = ElApprovalDecision.Pending;
                var alwaysBounds = card.GetAlwaysBounds();
                Assert.False(alwaysBounds.IsEmpty);
                ClickAt(card, Center(alwaysBounds));
                Assert.Equal(2, decided.Count);
                Assert.Equal(ElApprovalDecision.ApprovedAlways, decided[1]);

                card.Decision = ElApprovalDecision.Pending;
                var rejectBounds = card.GetRejectBounds();
                ClickAt(card, Center(rejectBounds));
                Assert.Equal(3, decided.Count);
                Assert.Equal(ElApprovalDecision.Rejected, decided[2]);

                card.Decision = ElApprovalDecision.Pending;
                card.AllowAlways = false;
                Assert.True(card.GetAlwaysBounds().IsEmpty);
                Assert.False(card.GetApproveBounds().IsEmpty);
                Assert.False(card.GetRejectBounds().IsEmpty);
                card.AllowAlways = true;
                Assert.False(card.GetAlwaysBounds().IsEmpty);

                using (var snapshot = Snapshot(card))
                {
                    Assert.True(HasColor(snapshot, theme.Color("BgBase")));
                    Assert.True(HasColor(snapshot, theme.Color("DangerLight9")));
                }

                card.Enabled = false;
                var disabledBounds = card.GetApproveBounds();
                ClickAt(card, Center(disabledBounds));
                Assert.Equal(3, decided.Count);
                Assert.Equal(ElApprovalDecision.Pending, card.Decision);
                using (var disabledSnapshot = Snapshot(card))
                {
                    Assert.True(HasColor(disabledSnapshot, theme.Color("DisabledBg")));
                }

                card.Enabled = true;
                card.Decision = ElApprovalDecision.Rejected;
                using (var rejectedSnapshot = Snapshot(card))
                {
                    Assert.True(HasColor(rejectedSnapshot, theme.Color("DangerLight9")));
                }

                ElWinThemeManager.Apply("Dark");
                using (var darkSnapshot = Snapshot(card))
                {
                    Assert.True(HasColor(darkSnapshot, ElWinThemeManager.Current.Color("BgBase")));
                    Assert.True(HasColor(darkSnapshot, ElWinThemeManager.Current.Color("DangerLight9")));
                    Assert.NotEqual(theme.Color("BgBase"), ElWinThemeManager.Current.Color("BgBase"));
                }
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void TerminalView_LinesStatusColorsAndKeyboardScroll_ShouldWork()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var theme = ElWinThemeManager.Current;
                using var terminal = new ElTerminalView();
                Assert.Equal("终端", terminal.Title);
                Assert.False(terminal.IsRunning);
                Assert.Null(terminal.ExitCode);
                Assert.True(terminal.AutoScroll);
                Assert.Equal("就绪", terminal.StatusText);
                Assert.False(terminal.IsSuccess);
                Assert.False(terminal.IsError);
                Assert.Empty(terminal.Lines);
                Assert.Equal(AccessibleRole.List, terminal.AccessibleRole);
                Assert.True(terminal.TabStop);

                using var form = WinFormsTestHost.ShowOffscreen(terminal, 460, 260);
                Paint(terminal);
                using (var emptySnapshot = Snapshot(terminal))
                {
                    Assert.True(HasColor(emptySnapshot, theme.Color("BgBase")));
                    Assert.True(HasColor(emptySnapshot, theme.Color("FillLight")));
                }

                terminal.IsRunning = true;
                terminal.ExitCode = 1;
                Assert.Equal("运行中", terminal.StatusText);
                Assert.False(terminal.IsSuccess);
                Assert.False(terminal.IsError);
                terminal.IsRunning = false;
                Assert.Equal("失败 · 退出码 1", terminal.StatusText);
                Assert.True(terminal.IsError);
                Assert.False(terminal.IsSuccess);
                terminal.ExitCode = 0;
                Assert.Equal("已完成 · 退出码 0", terminal.StatusText);
                Assert.True(terminal.IsSuccess);
                Assert.False(terminal.IsError);
                terminal.ExitCode = null;
                Assert.Equal("就绪", terminal.StatusText);

                for (var i = 0; i < 30; i++)
                {
                    terminal.AppendLine($"line {i}", i % 3 == 0 ? ElTerminalLineKind.Info : ElTerminalLineKind.Output);
                }

                Assert.Equal(30, terminal.Lines.Count);
                Assert.Equal(30, terminal.Lines.Count);
                Assert.True(terminal.MaxScrollLines > 0);
                Assert.Equal(terminal.MaxScrollLines, terminal.ScrollOffsetLines);

                terminal.Title = "终端 · 构建";
                Assert.Equal("终端 · 构建", terminal.Title);
                terminal.AppendChunk("chunk-a", ElTerminalLineKind.Command);
                terminal.AppendChunk("chunk-b", ElTerminalLineKind.Command);
                terminal.AppendChunk(null, ElTerminalLineKind.Command);
                terminal.AppendChunk(string.Empty, ElTerminalLineKind.Command);
                Assert.Equal(31, terminal.Lines.Count);
                Assert.Equal("chunk-achunk-b", terminal.Lines[^1].Text);
                Assert.Equal(ElTerminalLineKind.Command, terminal.Lines[^1].Kind);
                terminal.AppendChunk("done", ElTerminalLineKind.Success);
                Assert.Equal(32, terminal.Lines.Count);
                Assert.Equal("done", terminal.Lines[^1].Text);

                terminal.AutoScroll = false;
                terminal.Focus();
                WinFormsTestHost.SendKey(terminal, Keys.Home);
                Assert.Equal(0, terminal.ScrollOffsetLines);
                WinFormsTestHost.SendKey(terminal, Keys.Down);
                Assert.Equal(1, terminal.ScrollOffsetLines);
                WinFormsTestHost.SendKey(terminal, Keys.PageDown);
                Assert.True(terminal.ScrollOffsetLines > 1);
                var pageDown = terminal.ScrollOffsetLines;
                Assert.True(pageDown <= terminal.MaxScrollLines);
                WinFormsTestHost.SendKey(terminal, Keys.End);
                Assert.Equal(terminal.MaxScrollLines, terminal.ScrollOffsetLines);
                WinFormsTestHost.SendKey(terminal, Keys.Up);
                Assert.Equal(terminal.MaxScrollLines - 1, terminal.ScrollOffsetLines);
                var afterUp = terminal.ScrollOffsetLines;
                WinFormsTestHost.SendKey(terminal, Keys.PageUp);
                Assert.True(terminal.ScrollOffsetLines < afterUp);
                Assert.True(terminal.ScrollOffsetLines >= 0);

                terminal.AutoScroll = true;
                Assert.Equal(terminal.MaxScrollLines, terminal.ScrollOffsetLines);
                Paint(terminal);
                using (var runningSnapshot = Snapshot(terminal))
                {
                    Assert.True(HasColor(runningSnapshot, theme.Color("BgBase")));
                    Assert.True(HasColor(runningSnapshot, theme.Color("FillLight")));
                }

                terminal.IsRunning = true;
                using (var runningState = Snapshot(terminal))
                {
                    Assert.True(HasColor(runningState, theme.Color("Primary")));
                }

                terminal.IsRunning = false;
                terminal.ExitCode = 0;
                using (var successState = Snapshot(terminal))
                {
                    Assert.True(HasColor(successState, theme.Color("Success")));
                }

                terminal.ExitCode = 2;
                using (var errorState = Snapshot(terminal))
                {
                    Assert.True(HasColor(errorState, theme.Color("Danger")));
                }

                terminal.Clear();
                Assert.Empty(terminal.Lines);
                Assert.Equal("失败 · 退出码 2", terminal.StatusText);
                Assert.Equal(0, terminal.ScrollOffsetLines);
                Paint(terminal);

                terminal.Size = new Size(440, 90);
                terminal.AutoScroll = false;
                for (var i = 0; i < 20; i++)
                {
                    terminal.AppendLine($"wheel {i}");
                }

                Assert.True(terminal.MaxScrollLines > 0);
                Assert.Equal(0, terminal.ScrollOffsetLines);
                _ = PostMessageW(terminal.Handle, WmMouseWheel, (IntPtr)(unchecked((int)(-120) << 16)), IntPtr.Zero);
                WinFormsTestHost.DoEvents();
                Assert.True(terminal.ScrollOffsetLines > 0);

                ElWinThemeManager.Apply("Dark");
                using (var darkSnapshot = Snapshot(terminal))
                {
                    Assert.True(HasColor(darkSnapshot, ElWinThemeManager.Current.Color("BgBase")));
                    Assert.True(HasColor(darkSnapshot, ElWinThemeManager.Current.Color("FillLight")));
                }
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void AgentTree_VisibleRowsExpandCollapseAndKeyboard_ShouldWork()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var theme = ElWinThemeManager.Current;
                using var tree = new ElAgentTree();
                Assert.Equal("Agent 协作树", tree.Title);
                Assert.Null(tree.Summary);
                Assert.Equal("暂无 Agent 节点", tree.EmptyText);
                Assert.Empty(tree.Items);
                Assert.Equal(AccessibleRole.Outline, tree.AccessibleRole);
                Assert.True(tree.TabStop);
                Assert.Equal(0, tree.VisibleRowCount);
                Assert.Equal(RectangleF.Empty, tree.GetRowBounds(0));
                Assert.Null(tree.GetVisibleNode(0));
                Assert.Null(tree.GetVisibleNode(-1));

                var grandChild = new ElAgentNode("规范守卫", null, ElAgentStepStatus.Pending, null);
                var childA = new ElAgentNode("测试 Agent", "正在运行单元测试", ElAgentStepStatus.Running, "1.1 秒", isExpanded: true);
                childA.Children.Add(grandChild);
                var childB = new ElAgentNode("部署 Agent", "等待测试通过后触发", ElAgentStepStatus.Pending, null);
                var root = new ElAgentNode("主控 Agent", "编排构建、测试与部署", ElAgentStepStatus.Success, "3.4 秒", isExpanded: true);
                root.Children.Add(childA);
                root.Children.Add(childB);
                tree.Items.Add(root);
                Assert.Equal(4, tree.VisibleRowCount);
                Assert.Same(root, tree.GetVisibleNode(0));
                Assert.Same(childA, tree.GetVisibleNode(1));
                Assert.Same(grandChild, tree.GetVisibleNode(2));
                Assert.Same(childB, tree.GetVisibleNode(3));
                Assert.Null(tree.GetVisibleNode(4));

                tree.Width = 380;
                tree.Summary = "主控 + 2 个子 Agent · 1 完成 · 1 运行中";
                using var form = WinFormsTestHost.ShowOffscreen(tree, 420, 420);
                Paint(tree);
                var rowBounds = tree.GetRowBounds(0);
                Assert.False(rowBounds.IsEmpty);
                Assert.True(rowBounds.Right <= tree.Width + 0.5f);
                Assert.True(rowBounds.Bottom <= tree.Height + 0.5f);
                Assert.True(tree.GetRowBounds(1).Y > rowBounds.Y);
                using (var snapshot = Snapshot(tree))
                {
                    Assert.True(HasColor(snapshot, theme.Color("BgBase")));
                    Assert.True(HasColor(snapshot, theme.Color("Success")));
                    Assert.True(HasColor(snapshot, theme.Color("Primary")));
                }

                root.IsExpanded = false;
                Assert.Equal(1, tree.VisibleRowCount);
                Assert.Same(root, tree.GetVisibleNode(0));
                Assert.True(tree.Height < 420);
                root.IsExpanded = true;
                Assert.Equal(4, tree.VisibleRowCount);
                childA.IsExpanded = false;
                Assert.Equal(3, tree.VisibleRowCount);
                Assert.Same(childB, tree.GetVisibleNode(2));
                childA.IsExpanded = true;
                Assert.Equal(4, tree.VisibleRowCount);

                ClickAt(tree, Center(tree.GetRowBounds(0)));
                Assert.False(root.IsExpanded);
                Assert.Equal(1, tree.VisibleRowCount);
                ClickAt(tree, Center(tree.GetRowBounds(0)));
                Assert.True(root.IsExpanded);
                Assert.Equal(4, tree.VisibleRowCount);

                childB.Status = ElAgentStepStatus.Error;
                childA.Detail = null;
                childB.Detail = "";
                using (var errorSnapshot = Snapshot(tree))
                {
                    Assert.True(HasColor(errorSnapshot, theme.Color("Danger")));
                }

                tree.Items.Clear();
                Assert.Equal(0, tree.VisibleRowCount);
                Paint(tree);
                tree.Items.Add(root);
                Assert.Equal(4, tree.VisibleRowCount);

                tree.Focus();
                Assert.Equal(0, tree.ActiveRowIndex);
                WinFormsTestHost.SendKey(tree, Keys.Left);
                Assert.False(root.IsExpanded);
                Assert.Equal(1, tree.VisibleRowCount);
                WinFormsTestHost.SendKey(tree, Keys.Right);
                Assert.True(root.IsExpanded);
                Assert.Equal(4, tree.VisibleRowCount);
                WinFormsTestHost.SendKey(tree, Keys.Down);
                Assert.Equal(1, tree.ActiveRowIndex);
                Assert.Same(childA, tree.GetVisibleNode(tree.ActiveRowIndex));
                WinFormsTestHost.SendKey(tree, Keys.Left);
                Assert.False(childA.IsExpanded);
                Assert.Equal(3, tree.VisibleRowCount);
                WinFormsTestHost.SendKey(tree, Keys.Left);
                Assert.Equal(0, tree.ActiveRowIndex);
                WinFormsTestHost.SendKey(tree, Keys.Down);
                WinFormsTestHost.SendKey(tree, Keys.Right);
                Assert.True(childA.IsExpanded);
                Assert.Equal(4, tree.VisibleRowCount);
                WinFormsTestHost.SendKey(tree, Keys.Right);
                Assert.Equal(2, tree.ActiveRowIndex);
                WinFormsTestHost.SendKey(tree, Keys.Left);
                Assert.Equal(1, tree.ActiveRowIndex);
                WinFormsTestHost.SendKey(tree, Keys.Space);
                Assert.False(childA.IsExpanded);
                Assert.Equal(3, tree.VisibleRowCount);
                WinFormsTestHost.SendKey(tree, Keys.Enter);
                Assert.True(childA.IsExpanded);
                Assert.Equal(4, tree.VisibleRowCount);

                tree.Enabled = false;
                ClickAt(tree, Center(tree.GetRowBounds(0)));
                Assert.True(root.IsExpanded);
                WinFormsTestHost.SendKey(tree, Keys.Space);
                Assert.True(root.IsExpanded);
                using (var disabledSnapshot = Snapshot(tree))
                {
                    Assert.True(HasColor(disabledSnapshot, theme.Color("DisabledBg")));
                }

                tree.Enabled = true;
                root.Status = ElAgentStepStatus.Skipped;
                using (var skippedSnapshot = Snapshot(tree))
                {
                    Assert.True(HasColor(skippedSnapshot, theme.Color("Info")));
                }

                ElWinThemeManager.Apply("Dark");
                using (var darkSnapshot = Snapshot(tree))
                {
                    Assert.True(HasColor(darkSnapshot, ElWinThemeManager.Current.Color("BgBase")));
                    Assert.True(HasColor(darkSnapshot, ElWinThemeManager.Current.Color("Info")));
                }
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void Markdown_StreamingChunksCursorAndCodeCopy_ShouldWork()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                using var markdown = new ElMarkdown
                {
                    Size = new Size(520, 280),
                    Mode = ElMarkdownMode.Preview,
                };
                Assert.False(markdown.IsStreaming);
                var copied = new List<ElMarkdownCodeEventArgs>();
                markdown.CodeCopied += (_, e) => copied.Add(e);
                var changes = 0;
                markdown.SourceChanged += (_, _) => changes++;

                using var form = WinFormsTestHost.ShowOffscreen(markdown, 540, 320);
                Paint(markdown);
                var preview = GetField<RichTextBox>(markdown, "_preview")!;
                markdown.Source = "# 构建计划\n\n```bash\nnpm run build -- --mode production\n```\n";
                Assert.Equal(1, changes);
                Paint(markdown);
                Assert.Contains("构建计划", preview.Text);
                Assert.Contains("bash · 复制", preview.Text);
                Assert.Contains("npm run build -- --mode production", preview.Text);
                Assert.DoesNotContain("▍", preview.Text);

                markdown.IsStreaming = true;
                Paint(markdown);
                Assert.Contains("▍", preview.Text);

                var before = markdown.Source;
                markdown.AppendChunk(null);
                markdown.AppendChunk(string.Empty);
                Assert.Equal(before, markdown.Source);
                markdown.AppendChunk("\n补充说明。\n");
                Assert.Equal(before + "\n补充说明。\n", markdown.Source);
                Assert.Equal(2, changes);
                Paint(markdown);
                Assert.Contains("补充说明", preview.Text);
                Assert.Contains("▍", preview.Text);

                var index = preview.Text.IndexOf("bash", StringComparison.Ordinal);
                Assert.True(index >= 0);
                var position = preview.GetPositionFromCharIndex(index);
                var clickPoint = new Point(position.X + 3, position.Y + 3);
                for (var attempt = 0; attempt < 5 && copied.Count == 0; attempt++)
                {
                    ClickAtHandle(preview, clickPoint);
                }

                var codeArgs = Assert.Single(copied);
                Assert.Equal("npm run build -- --mode production", codeArgs.Code);
                Assert.Equal("bash", codeArgs.Language);
                Assert.Equal("npm run build -- --mode production", ReadClipboardText());

                markdown.IsStreaming = false;
                Paint(markdown);
                Assert.DoesNotContain("▍", preview.Text);

                markdown.Clear();
                Assert.Equal(string.Empty, markdown.Source);
                Assert.Equal(3, changes);
                Paint(markdown);
                Assert.Equal(string.Empty, preview.Text.Trim());

                markdown.IsStreaming = true;
                Paint(markdown);
                Assert.Contains("▍", preview.Text);
                Assert.Contains("▍", preview.Text);
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    private static Bitmap Snapshot(Control control)
    {
        var bitmap = new Bitmap(Math.Max(1, control.Width), Math.Max(1, control.Height));
        control.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
        return bitmap;
    }

    private static void Paint(Control control)
    {
        using var bitmap = new Bitmap(Math.Max(1, control.Width), Math.Max(1, control.Height));
        control.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
    }

    private static Point Center(RectangleF rect) =>
        Point.Round(new PointF(rect.X + rect.Width / 2f, rect.Y + rect.Height / 2f));

    private static string ReadClipboardText()
    {
        for (var attempt = 0; attempt < 20; attempt++)
        {
            try
            {
                var text = Clipboard.GetText();
                if (text.Length > 0)
                {
                    return text;
                }
            }
            catch (Exception)
            {
                // 剪贴板可能被其他进程短暂占用，稍后重试
            }

            Thread.Sleep(25);
        }

        return Clipboard.GetText();
    }

    private static void ClickAt(Control control, Point point) => ClickAtHandle(control, point);

    private static void ClickAtHandle(Control control, Point point)
    {
        if (!control.IsHandleCreated)
        {
            _ = control.Handle;
        }

        var lParam = (IntPtr)((point.Y << 16) | (point.X & 0xFFFF));
        _ = PostMessageW(control.Handle, WmLeftButtonDown, (IntPtr)1, lParam);
        WinFormsTestHost.DoEvents();
        _ = PostMessageW(control.Handle, WmLeftButtonUp, IntPtr.Zero, lParam);
        WinFormsTestHost.DoEvents();
    }

    private static bool HasColor(Bitmap bitmap, Color color)
    {
        var target = color.ToArgb();
        for (var y = 0; y < bitmap.Height; y++)
        {
            for (var x = 0; x < bitmap.Width; x++)
            {
                if (bitmap.GetPixel(x, y).ToArgb() == target)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static T? GetField<T>(object target, string name)
        where T : class
    {
        var type = target.GetType();
        FieldInfo? field = null;
        while (type is not null && field is null)
        {
            field = type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            type = type.BaseType;
        }

        return field?.GetValue(target) as T;
    }
}
