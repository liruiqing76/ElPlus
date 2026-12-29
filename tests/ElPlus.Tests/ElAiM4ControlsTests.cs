using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;

namespace ElPlus.Tests;

/// <summary>AI 场景 M4：ElApprovalCard / ElTerminalView / ElAgentTree 与 ElMarkdown 流式增强的模型、模板、交互与主题测试。</summary>
public class ElAiM4ControlsTests
{
    [Fact]
    public void Models_ShouldValidateAndNotify()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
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
        });
    }

    [Fact]
    public void ApprovalCard_TemplateRiskDecisionAndCollapse_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var card = new ElApprovalCard();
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

            var decided = new List<ElApprovalDecision>();
            card.Decided += (_, e) => decided.Add(e.Decision);
            var window = Wpf.ShowOffscreen(card, 420, 320);
            try
            {
                Wpf.DoEvents();
                Assert.NotNull(card.Template);
                Assert.IsType<Border>(card.Template!.FindName(ElApprovalCard.PartBorder, card));
                var approveButton = Assert.IsType<Button>(card.Template.FindName(ElApprovalCard.PartApproveButton, card));
                var alwaysButton = Assert.IsType<Button>(card.Template.FindName(ElApprovalCard.PartAlwaysButton, card));
                var rejectButton = Assert.IsType<Button>(card.Template.FindName(ElApprovalCard.PartRejectButton, card));
                Assert.Equal("允许本次", approveButton.Content);
                Assert.Equal("始终允许", alwaysButton.Content);
                Assert.Equal("拒绝", rejectButton.Content);

                var riskBadge = VisualDescendants<Border>(card).Single(b => b.Name == "RiskBadge");
                var riskText = VisualDescendants<TextBlock>(card).Single(t => t.Name == "RiskText");
                var actionsPanel = VisualDescendants<StackPanel>(card).Single(p => p.Name == "ActionsPanel");
                var resultBar = VisualDescendants<Border>(card).Single(b => b.Name == "ResultBar");
                var resultText = VisualDescendants<TextBlock>(card).Single(t => t.Name == "ResultText");
                var toolPanel = VisualDescendants<StackPanel>(card).Single(p => p.Name == "ToolPanel");
                var descriptionText = VisualDescendants<TextBlock>(card).Single(t => t.Name == "DescriptionText");
                var argumentsBox = VisualDescendants<Border>(card).Single(b => b.Name == "ArgumentsBox");

                Assert.Equal("中风险", riskText.Text);
                Assert.Equal(ColorOf("ElBrushWarningLight9"), ColorOf(riskBadge.Background));
                Assert.Equal(ColorOf("ElBrushWarning"), ColorOf(riskText.Foreground));
                Assert.Equal(Visibility.Collapsed, toolPanel.Visibility);
                Assert.Equal(Visibility.Collapsed, descriptionText.Visibility);
                Assert.Equal(Visibility.Collapsed, argumentsBox.Visibility);
                Assert.Equal(Visibility.Visible, actionsPanel.Visibility);
                Assert.Equal(Visibility.Collapsed, resultBar.Visibility);

                card.ToolName = "run_shell";
                card.Description = "执行构建脚本";
                card.Arguments = "npm run build";
                Wpf.DoEvents();
                Assert.Equal("run_shell", card.ToolName);
                Assert.Equal(Visibility.Visible, toolPanel.Visibility);
                Assert.Equal(Visibility.Visible, descriptionText.Visibility);
                Assert.Equal(Visibility.Visible, argumentsBox.Visibility);
                Assert.Equal("执行构建脚本", descriptionText.Text);
                Assert.Contains(VisualDescendants<TextBlock>(argumentsBox), t => t.Text == "npm run build");

                card.ToolName = "   ";
                card.Description = "";
                card.Arguments = "  ";
                Wpf.DoEvents();
                Assert.Null(card.ToolName);
                Assert.Null(card.Description);
                Assert.Null(card.Arguments);
                Assert.Equal(Visibility.Collapsed, toolPanel.Visibility);
                Assert.Equal(Visibility.Collapsed, descriptionText.Visibility);
                Assert.Equal(Visibility.Collapsed, argumentsBox.Visibility);

                card.RiskLevel = ElApprovalRiskLevel.Low;
                Wpf.DoEvents();
                Assert.Equal("低风险", riskText.Text);
                Assert.Equal(ColorOf("ElBrushSuccessLight9"), ColorOf(riskBadge.Background));
                Assert.Equal(ColorOf("ElBrushSuccess"), ColorOf(riskText.Foreground));
                card.RiskLevel = ElApprovalRiskLevel.High;
                Wpf.DoEvents();
                Assert.Equal("高风险", riskText.Text);
                Assert.Equal(ColorOf("ElBrushDangerLight9"), ColorOf(riskBadge.Background));
                Assert.Equal(ColorOf("ElBrushDanger"), ColorOf(riskText.Foreground));
                card.RiskLevel = ElApprovalRiskLevel.Medium;
                Wpf.DoEvents();
                Assert.Equal("中风险", riskText.Text);

                card.AllowAlways = false;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, alwaysButton.Visibility);
                card.AllowAlways = true;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, alwaysButton.Visibility);

                M4TestUtil.Click(approveButton);
                Assert.Single(decided);
                Assert.Equal(ElApprovalDecision.Approved, decided[0]);
                Assert.Equal(ElApprovalDecision.Approved, card.Decision);
                Assert.False(card.IsPending);
                Assert.False(card.Approve());
                Assert.False(card.ApproveAlways());
                Assert.False(card.Reject());
                Assert.Single(decided);
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, actionsPanel.Visibility);
                Assert.Equal(Visibility.Visible, resultBar.Visibility);
                Assert.Equal("已允许本次", resultText.Text);
                Assert.Equal(ColorOf("ElBrushSuccessLight9"), ColorOf(resultBar.Background));
                Assert.Equal(ColorOf("ElBrushSuccess"), ColorOf(resultText.Foreground));

                card.Decision = ElApprovalDecision.Pending;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, actionsPanel.Visibility);
                Assert.Equal(Visibility.Collapsed, resultBar.Visibility);
                M4TestUtil.Click(alwaysButton);
                Assert.Equal(2, decided.Count);
                Assert.Equal(ElApprovalDecision.ApprovedAlways, decided[1]);
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, resultBar.Visibility);
                Assert.Equal("已始终允许该操作", resultText.Text);
                Assert.Equal(ColorOf("ElBrushSuccess"), ColorOf(resultText.Foreground));

                card.Decision = ElApprovalDecision.Pending;
                Wpf.DoEvents();
                M4TestUtil.Click(rejectButton);
                Assert.Equal(3, decided.Count);
                Assert.Equal(ElApprovalDecision.Rejected, decided[2]);
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, resultBar.Visibility);
                Assert.Equal("已拒绝该操作", resultText.Text);
                Assert.Equal(ColorOf("ElBrushDangerLight9"), ColorOf(resultBar.Background));
                Assert.Equal(ColorOf("ElBrushDanger"), ColorOf(resultText.Foreground));

                ElTheme.SetMode(ElThemeMode.Dark);
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushDangerLight9"), ColorOf(resultBar.Background));
                Assert.Equal(ColorOf("ElBrushBgBase"), ColorOf(VisualDescendants<Border>(card).Single(b => b.Name == "PART_Border").Background));
            }
            finally
            {
                window.Close();
                ElTheme.Apply(Application.Current!, ElThemeMode.Light, ElPalette.DefaultPrimary);
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void TerminalView_LinesStatusColorsAndEmptyState_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var terminal = new ElTerminalView();
            Assert.Equal("终端", terminal.Title);
            Assert.False(terminal.IsRunning);
            Assert.Null(terminal.ExitCode);
            Assert.True(terminal.AutoScroll);
            Assert.Equal("就绪", terminal.StatusText);
            Assert.False(terminal.IsSuccess);
            Assert.False(terminal.IsError);
            Assert.Empty(terminal.Lines);

            var window = Wpf.ShowOffscreen(terminal, 480, 240);
            try
            {
                Wpf.DoEvents();
                Assert.NotNull(terminal.Template);
                Assert.IsType<Border>(terminal.Template!.FindName(ElTerminalView.PartBorder, terminal));
                Assert.IsType<ScrollViewer>(terminal.Template.FindName(ElTerminalView.PartScroll, terminal));
                Assert.IsType<ItemsControl>(terminal.Template.FindName(ElTerminalView.PartItems, terminal));
                var statusLabel = VisualDescendants<TextBlock>(terminal).Single(t => t.Name == "StatusLabel");
                var emptyText = VisualDescendants<TextBlock>(terminal).Single(t => t.Name == "EmptyText");
                Assert.Equal("就绪", statusLabel.Text);
                Assert.Equal(ColorOf("ElBrushTextSecondary"), ColorOf(statusLabel.Foreground));
                Assert.Equal(Visibility.Visible, emptyText.Visibility);
                Assert.Equal("暂无输出", emptyText.Text);

                terminal.AppendLine("$ npm run build", ElTerminalLineKind.Command);
                terminal.AppendLine("vite building...", ElTerminalLineKind.Info);
                terminal.AppendLine("warn", ElTerminalLineKind.Output);
                terminal.AppendChunk("cont", ElTerminalLineKind.Output);
                terminal.AppendChunk("inued", ElTerminalLineKind.Output);
                terminal.AppendChunk(null, ElTerminalLineKind.Output);
                terminal.AppendChunk(string.Empty, ElTerminalLineKind.Output);
                terminal.AppendChunk("err?", ElTerminalLineKind.Error);
                terminal.AppendLine(null);
                terminal.AppendLine("done", ElTerminalLineKind.Success);
                Assert.Equal(6, terminal.Lines.Count);
                Assert.Equal("warncontinued", terminal.Lines[2].Text);
                Assert.Equal(ElTerminalLineKind.Output, terminal.Lines[2].Kind);
                Assert.Equal("err?", terminal.Lines[3].Text);
                Assert.Equal(string.Empty, terminal.Lines[4].Text);
                Assert.Equal("done", terminal.Lines[5].Text);

                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, emptyText.Visibility);
                var lineBlocks = VisualDescendants<TextBlock>(terminal).Where(t => t.Name == "LineText").ToList();
                Assert.Equal(6, lineBlocks.Count);
                var command = lineBlocks.Single(t => t.Text == "$ npm run build");
                Assert.Equal(ColorOf("ElBrushPrimary"), ColorOf(command.Foreground));
                Assert.Equal(FontWeights.Medium, command.FontWeight);
                Assert.Equal(ColorOf("ElBrushTextSecondary"), ColorOf(lineBlocks.Single(t => t.Text == "vite building...").Foreground));
                Assert.Equal(ColorOf("ElBrushTextRegular"), ColorOf(lineBlocks.Single(t => t.Text == "warncontinued").Foreground));
                Assert.Equal(ColorOf("ElBrushDanger"), ColorOf(lineBlocks.Single(t => t.Text == "err?").Foreground));
                Assert.Equal(ColorOf("ElBrushSuccess"), ColorOf(lineBlocks.Single(t => t.Text == "done").Foreground));

                terminal.IsRunning = true;
                terminal.ExitCode = 1;
                Wpf.DoEvents();
                Assert.Equal("运行中", terminal.StatusText);
                Assert.False(terminal.IsSuccess);
                Assert.False(terminal.IsError);
                Assert.Equal("运行中", statusLabel.Text);
                Assert.Equal(ColorOf("ElBrushPrimary"), ColorOf(statusLabel.Foreground));

                terminal.IsRunning = false;
                Wpf.DoEvents();
                Assert.Equal("失败 · 退出码 1", terminal.StatusText);
                Assert.True(terminal.IsError);
                Assert.False(terminal.IsSuccess);
                Assert.Equal(ColorOf("ElBrushDanger"), ColorOf(statusLabel.Foreground));

                terminal.ExitCode = 0;
                Wpf.DoEvents();
                Assert.Equal("已完成 · 退出码 0", terminal.StatusText);
                Assert.True(terminal.IsSuccess);
                Assert.False(terminal.IsError);
                Assert.Equal(ColorOf("ElBrushSuccess"), ColorOf(statusLabel.Foreground));

                terminal.Clear();
                Wpf.DoEvents();
                Assert.Empty(terminal.Lines);
                Assert.Equal("已完成 · 退出码 0", terminal.StatusText);
                Assert.Equal(Visibility.Visible, emptyText.Visibility);
                Assert.Equal("终端 · 构建", SetTitle(terminal));
            }
            finally
            {
                window.Close();
                ElTheme.Apply(Application.Current!, ElThemeMode.Light, ElPalette.DefaultPrimary);
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void TerminalView_AutoScroll_ShouldScrollToLatestLines()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var terminal = new ElTerminalView { MaxHeight = 120, Title = "终端" };
            var window = Wpf.ShowOffscreen(terminal, 420, 140);
            try
            {
                Wpf.DoEvents();
                for (var i = 0; i < 30; i++)
                {
                    terminal.AppendLine($"line {i}");
                }

                Wpf.DoEvents();
                Wpf.DoEvents();
                var scroll = Assert.IsType<ScrollViewer>(terminal.Template!.FindName(ElTerminalView.PartScroll, terminal));
                Assert.True(scroll.ScrollableHeight > 0);
                Assert.True(scroll.VerticalOffset > 0);
                Assert.Equal(0, scroll.HorizontalOffset);
            }
            finally
            {
                window.Close();
                ElTheme.Apply(Application.Current!, ElThemeMode.Light, ElPalette.DefaultPrimary);
                Wpf.DoEvents();
            }
        });
    }

    private static string SetTitle(ElTerminalView terminal)
    {
        terminal.Title = "终端 · 构建";
        Assert.Equal("终端 · 构建", terminal.Title);
        return terminal.Title;
    }

    [Fact]
    public void AgentTree_HierarchyExpandAndStatuses_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var tree = new ElAgentTree();
            Assert.Equal("Agent 协作树", tree.Title);
            Assert.Null(tree.Summary);
            Assert.Equal("暂无 Agent 节点", tree.EmptyText);
            Assert.Empty(tree.Items);

            var childPending = new ElAgentNode("规范守卫", null, ElAgentStepStatus.Pending, null);
            var childRunning = new ElAgentNode("单元测试", "双端运行中", ElAgentStepStatus.Running, "1.1 秒");
            var running = new ElAgentNode("测试 Agent", "正在运行单元测试", ElAgentStepStatus.Running, "1.1 秒", isExpanded: true);
            running.Children.Add(childPending);
            running.Children.Add(childRunning);
            tree.Items.Add(running);

            var window = Wpf.ShowOffscreen(tree, 440, 280);
            try
            {
                Wpf.DoEvents();
                tree.UpdateLayout();
                Wpf.DoEvents();
                Assert.NotNull(tree.Template);
                Assert.IsType<Border>(tree.Template!.FindName(ElAgentTree.PartBorder, tree));
                var treeView = Assert.IsType<TreeView>(tree.Template.FindName(ElAgentTree.PartTree, tree));
                var summaryText = VisualDescendants<TextBlock>(tree).Single(t => t.Name == "SummaryText");
                var emptyText = VisualDescendants<TextBlock>(tree).Single(t => t.Name == "EmptyTextBlock");
                Assert.Equal(Visibility.Collapsed, summaryText.Visibility);
                Assert.Equal(Visibility.Collapsed, emptyText.Visibility);
                Assert.Single(treeView.Items);

                tree.Summary = "主控 + 2 个子 Agent";
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, summaryText.Visibility);
                Assert.Equal("主控 + 2 个子 Agent", summaryText.Text);
                tree.Summary = "   ";
                Assert.Null(tree.Summary);
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, summaryText.Visibility);

                var rootItem = Assert.IsType<TreeViewItem>(treeView.ItemContainerGenerator.ContainerFromIndex(0));
                Assert.True(rootItem.IsExpanded);
                var itemsHost = Assert.IsType<ItemsPresenter>(rootItem.Template.FindName("ItemsHost", rootItem));
                Assert.Equal(Visibility.Visible, itemsHost.Visibility);

                var expander = VisualDescendants<ToggleButton>(rootItem).First(t => t.Name == "Expander" && ReferenceEquals(t.DataContext, running));
                Assert.True(expander.IsChecked);
                expander.IsChecked = false;
                Wpf.DoEvents();
                Assert.False(running.IsExpanded);
                Assert.False(rootItem.IsExpanded);
                Assert.Equal(Visibility.Collapsed, itemsHost.Visibility);

                running.IsExpanded = true;
                Wpf.DoEvents();
                Assert.True(rootItem.IsExpanded);
                Assert.True(expander.IsChecked);
                Assert.Equal(Visibility.Visible, itemsHost.Visibility);

                var rootStatus = FindRowText(rootItem, running, "StatusText");
                var rootDot = FindRowElement<System.Windows.Shapes.Ellipse>(rootItem, running, "StatusDot");
                Assert.Equal("执行中", rootStatus.Text);
                Assert.Equal(ColorOf("ElBrushPrimary"), ColorOf(rootStatus.Foreground));
                Assert.Equal(ColorOf("ElBrushPrimary"), ColorOf(rootDot.Fill));
                Assert.Equal(Visibility.Visible, FindRowText(rootItem, running, "DetailText").Visibility);
                Assert.Equal(Visibility.Visible, FindRowText(rootItem, running, "DurationText").Visibility);

                var pendingStatus = FindRowText(rootItem, childPending, "StatusText");
                Assert.Equal("待执行", pendingStatus.Text);
                Assert.Equal(ColorOf("ElBrushTextPlaceholder"), ColorOf(pendingStatus.Foreground));
                Assert.Equal(Visibility.Collapsed, FindRowText(rootItem, childPending, "DetailText").Visibility);
                Assert.Equal(Visibility.Collapsed, FindRowText(rootItem, childPending, "DurationText").Visibility);

                var runningStatus = FindRowText(rootItem, childRunning, "StatusText");
                Assert.Equal("执行中", runningStatus.Text);
                Assert.Equal(ColorOf("ElBrushPrimary"), ColorOf(runningStatus.Foreground));
                childRunning.Status = ElAgentStepStatus.Success;
                Wpf.DoEvents();
                Assert.Equal("已完成", runningStatus.Text);
                Assert.Equal(ColorOf("ElBrushSuccess"), ColorOf(runningStatus.Foreground));
                Assert.Equal(ColorOf("ElBrushSuccess"), ColorOf(FindRowElement<System.Windows.Shapes.Ellipse>(rootItem, childRunning, "StatusDot").Fill));
                childRunning.Status = ElAgentStepStatus.Error;
                Wpf.DoEvents();
                Assert.Equal("失败", runningStatus.Text);
                Assert.Equal(ColorOf("ElBrushDanger"), ColorOf(runningStatus.Foreground));
                childRunning.Status = ElAgentStepStatus.Skipped;
                Wpf.DoEvents();
                Assert.Equal("已跳过", runningStatus.Text);
                Assert.Equal(ColorOf("ElBrushInfo"), ColorOf(runningStatus.Foreground));

                childRunning.Detail = "";
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, FindRowText(rootItem, childRunning, "DetailText").Visibility);

                tree.Items.Clear();
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, emptyText.Visibility);
            }
            finally
            {
                window.Close();
                ElTheme.Apply(Application.Current!, ElThemeMode.Light, ElPalette.DefaultPrimary);
                Wpf.DoEvents();
            }
        });
    }

    private static TextBlock FindRowText(DependencyObject root, ElAgentNode node, string name) =>
        FindRowElement<TextBlock>(root, node, name);

    private static T FindRowElement<T>(DependencyObject root, ElAgentNode node, string name)
        where T : DependencyObject =>
        VisualDescendants<T>(root).Single(e =>
            ReferenceEquals((e as FrameworkElement)?.DataContext, node) &&
            (e as FrameworkElement)?.Name == name);

    [Fact]
    public void Markdown_StreamingCursorChunksAndCodeCopy_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var markdown = new ElMarkdown
            {
                Mode = ElMarkdownMode.Split,
                Source = "# 构建计划\n\n```bash\nnpm run build -- --mode production\n```\n",
            };
            Assert.False(markdown.IsStreaming);
            var copied = new List<ElMarkdownCodeEventArgs>();
            markdown.CodeCopied += (_, e) => copied.Add(e);
            var window = Wpf.ShowOffscreen(markdown, 520, 320);
            try
            {
                Wpf.DoEvents();
                var viewer = Assert.IsType<FlowDocumentScrollViewer>(markdown.Template!.FindName(ElMarkdown.PartViewer, markdown));
                var text = DocumentText(viewer.Document);
                Assert.Contains("构建计划", text);
                Assert.Contains("bash", text);
                Assert.Contains("复制", text);
                Assert.Contains("npm run build -- --mode production", text);
                Assert.DoesNotContain("▍", text);

                var link = viewer.Document.Blocks.OfType<Paragraph>()
                    .SelectMany(p => p.Inlines.OfType<Hyperlink>())
                    .Single();
                for (var attempt = 0; attempt < 5 && copied.Count == 0; attempt++)
                {
                    link.RaiseEvent(new RoutedEventArgs(Hyperlink.ClickEvent));
                    Wpf.DoEvents();
                    if (copied.Count == 0)
                    {
                        Thread.Sleep(30);
                    }
                }

                var codeArgs = Assert.Single(copied);
                Assert.Equal("npm run build -- --mode production", codeArgs.Code);
                Assert.Equal("bash", codeArgs.Language);
                Assert.Equal("npm run build -- --mode production", ReadClipboardText());

                markdown.IsStreaming = true;
                Wpf.DoEvents();
                Assert.Contains("▍", DocumentText(viewer.Document));
                Assert.Equal(Visibility.Collapsed, VisualDescendants<Border>(markdown).Single(b => b.Name == "PART_FormatTools").Visibility);

                var before = markdown.Source;
                markdown.AppendChunk(null);
                markdown.AppendChunk(string.Empty);
                Assert.Equal(before, markdown.Source);
                markdown.AppendChunk("\n补充说明。\n");
                Assert.Equal(before + "\n补充说明。\n", markdown.Source);
                Wpf.DoEvents();
                Assert.Contains("补充说明", DocumentText(viewer.Document));
                Assert.Contains("▍", DocumentText(viewer.Document));

                markdown.IsStreaming = false;
                Wpf.DoEvents();
                Assert.DoesNotContain("▍", DocumentText(viewer.Document));
                Assert.Equal(Visibility.Visible, VisualDescendants<Border>(markdown).Single(b => b.Name == "PART_FormatTools").Visibility);

                markdown.Clear();
                Assert.Equal(string.Empty, markdown.Source);
                Wpf.DoEvents();
                Assert.Equal(string.Empty, DocumentText(viewer.Document).Trim());

                markdown.IsStreaming = true;
                Wpf.DoEvents();
                Assert.Contains("▍", DocumentText(viewer.Document));
                Assert.Equal(Visibility.Collapsed, VisualDescendants<Border>(markdown).Single(b => b.Name == "PART_FormatTools").Visibility);
            }
            finally
            {
                window.Close();
                ElTheme.Apply(Application.Current!, ElThemeMode.Light, ElPalette.DefaultPrimary);
                Wpf.DoEvents();
            }
        });
    }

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

    private static string DocumentText(FlowDocument document) =>
        new TextRange(document.ContentStart, document.ContentEnd).Text;

    private static Color ColorOf(string tokenKey) =>
        ColorOf(Assert.IsType<SolidColorBrush>(Application.Current!.TryFindResource(tokenKey)));

    private static Color ColorOf(Brush? brush) =>
        Assert.IsType<SolidColorBrush>(brush).Color;

    private static IEnumerable<T> VisualDescendants<T>(DependencyObject root) where T : DependencyObject
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match)
            {
                yield return match;
            }

            foreach (var descendant in VisualDescendants<T>(child))
            {
                yield return descendant;
            }
        }
    }
}
