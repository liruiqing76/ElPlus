using System.Drawing;

namespace ElPlus.WinForms.Tests;

/// <summary>2026-12-30 审核整改回归：主题原子性、未知令牌校验与主题字体缓存释放。</summary>
public class AuditFixTests
{
    [Fact]
    public void ThemeApply_WhenSpecInvalid_ShouldKeepPreviousSpecAndCurrentTheme()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var beforeSpec = ElWinThemeManager.CurrentSpec;
                var beforeTheme = ElWinThemeManager.Current;

                var invalid = ElThemeSpec.Create("Invalid", ElThemeMode.Light)
                    .WithToken("ElNotADefinedToken", 12d);

                Assert.Throws<InvalidOperationException>(() => ElWinThemeManager.Apply(invalid));
                Assert.Same(beforeSpec, ElWinThemeManager.CurrentSpec);
                Assert.Same(beforeTheme, ElWinThemeManager.Current);

                // 失败后继续切换主题仍应基于有效规格工作
                ElWinThemeManager.Apply("Dark");
                Assert.Equal(ElThemeMode.Dark, ElWinThemeManager.Current.Mode);
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void Snapshot_UnknownScalarOrPaddingToken_ShouldThrow()
    {
        var badScalar = ElThemeSpec.Create("BadScalar", ElThemeMode.Light)
            .WithToken("ElNotADefinedToken", 1d);
        var scalarError = Assert.Throws<InvalidOperationException>(() => new ElTokenSnapshot(badScalar));
        Assert.Contains("ElNotADefinedToken", scalarError.Message, StringComparison.Ordinal);

        var badPadding = ElThemeSpec.Create("BadPadding", ElThemeMode.Light)
            .WithPadding("ElNotADefinedPadding", new ElThickness(1));
        var paddingError = Assert.Throws<InvalidOperationException>(() => new ElTokenSnapshot(badPadding));
        Assert.Contains("ElNotADefinedPadding", paddingError.Message, StringComparison.Ordinal);

        // 合法标量 / 内边距仍正常解析
        var valid = ElThemeSpec.Create("Valid", ElThemeMode.Light)
            .WithToken(ElTokenKeys.FontSizeBase, 15d)
            .WithPadding(ElTokenKeys.CardPadding, new ElThickness(18, 16));
        var snapshot = new ElTokenSnapshot(valid);
        Assert.Equal(15d, snapshot.Scalar(ElTokenKeys.FontSizeBase));
        Assert.Equal(new ElThickness(18, 16), snapshot.Thickness(ElTokenKeys.CardPadding));
    }

    [Fact]
    public void ElWinTheme_Dispose_ShouldReleaseCachedFontsAndAllowFreshCreation()
    {
        var theme = new ElWinTheme(ElBuiltInThemes.Light);
        var first = theme.GetFont(37.5f, FontStyle.Regular, 1f);
        theme.Dispose();

        var second = theme.GetFont(37.5f, FontStyle.Regular, 1f);
        try
        {
            Assert.NotSame(first, second);
        }
        finally
        {
            theme.Dispose();
        }
    }

    [Fact]
    public void AiAndClientControls_Defaults_ShouldFollowWinLocale()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinLocale.Reset();
                using var approval = new ElApprovalCard();
                using var plan = new ElAgentPlan();
                using var terminal = new ElTerminalView();
                using var card = new ElToolCallCard();
                using var tree = new ElAgentTree();
                using var trace = new ElReasoningTrace();
                using var chips = new ElSuggestionChips();
                using var composer = new ElPromptComposer();
                using var artifact = new ElArtifactCard();
                using var meter = new ElContextMeter();
                using var citations = new ElCitationList();
                var theme = ElWinThemeManager.Current;

                Assert.Equal("操作确认", approval.Title);
                Assert.Equal("允许本次", approval.ApproveText);
                Assert.Equal("低风险", ElApprovalCard.GetRiskVisual(theme, ElApprovalRiskLevel.Low).Label);
                Assert.Equal("任务计划", plan.Title);
                Assert.Equal("待执行", ElAgentPlan.GetStatusVisual(theme, ElAgentStepStatus.Pending).Label);
                Assert.Equal("终端", terminal.Title);
                Assert.Equal("就绪", terminal.StatusText);
                Assert.Equal("待调用", ElToolCallCard.GetStatusVisual(theme, ElToolCallStatus.Pending).Label);
                Assert.Equal("调用中", ElToolCallCard.GetStatusVisual(theme, ElToolCallStatus.Running).Label);
                Assert.Equal("Agent 协作树", tree.Title);
                Assert.Equal("思考过程", trace.Title);
                Assert.Equal("待处理", ElReasoningTrace.GetStatusVisual(theme, ElReasoningStepStatus.Pending).Label);
                Assert.Equal("试试这样问", chips.Header);
                Assert.Equal("发送", composer.SendText);
                Assert.Equal("停止", composer.StopText);
                Assert.Equal("未命名产物", artifact.Title);
                Assert.Equal("下载", artifact.DownloadText);
                Assert.Equal("上下文用量", meter.Title);
                Assert.Equal("暂无引用", ElWinLocale.Current.Get("el.ai.citation.empty"));

                ElWinLocale.Apply(ElWinLocale.EnUS);
                Assert.Equal("Confirm action", approval.Title);
                Assert.Equal("Allow once", approval.ApproveText);
                Assert.Equal("Low risk", ElApprovalCard.GetRiskVisual(theme, ElApprovalRiskLevel.Low).Label);
                Assert.Equal("Task plan", plan.Title);
                Assert.Equal("Pending", ElAgentPlan.GetStatusVisual(theme, ElAgentStepStatus.Pending).Label);
                Assert.Equal("Terminal", terminal.Title);
                Assert.Equal("Ready", terminal.StatusText);
                Assert.Equal("Calling", ElToolCallCard.GetStatusVisual(theme, ElToolCallStatus.Running).Label);
                Assert.Equal("Agent tree", tree.Title);
                Assert.Equal("Reasoning", trace.Title);
                Assert.Equal("Try asking", chips.Header);
                Assert.Equal("Send", composer.SendText);
                Assert.Equal("Stop", composer.StopText);
                Assert.Equal("Untitled artifact", artifact.Title);
                Assert.Equal("Download", artifact.DownloadText);
                Assert.Equal("Context usage", meter.Title);
                using var picker = new ElModelPicker();
                Assert.Equal("Select model", picker.Title);
            }
            finally
            {
                ElWinLocale.Reset();
            }
        });
    }

    [Fact]
    public void AiControls_Dispose_ShouldUnsubscribeModelEvents()
    {
        WinFormsTestHost.Run(() =>
        {
            var chat = new ElChatStream();
            chat.Messages.Add(new ElChatStreamMessage());
            Assert.Equal(1, chat.SubscribedModelCount);
            chat.Dispose();
            Assert.Equal(0, chat.SubscribedModelCount);

            var plan = new ElAgentPlan();
            plan.Items.Add(new ElAgentStep("步骤"));
            Assert.Equal(1, plan.SubscribedModelCount);
            plan.Dispose();
            Assert.Equal(0, plan.SubscribedModelCount);

            var diff = new ElDiffView();
            diff.Blocks.Add(new ElDiffBlock());
            Assert.Equal(1, diff.SubscribedModelCount);
            diff.Dispose();
            Assert.Equal(0, diff.SubscribedModelCount);

            var tool = new ElToolCallCard();
            tool.Items.Add(new ElToolCall());
            Assert.Equal(1, tool.SubscribedModelCount);
            tool.Dispose();
            Assert.Equal(0, tool.SubscribedModelCount);

            var trace = new ElReasoningTrace();
            trace.Items.Add(new ElReasoningStep());
            Assert.Equal(1, trace.SubscribedModelCount);
            trace.Dispose();
            Assert.Equal(0, trace.SubscribedModelCount);

            var tree = new ElAgentTree();
            tree.Items.Add(new ElAgentNode("节点"));
            Assert.Equal(1, tree.SubscribedModelCount);
            tree.Dispose();
            Assert.Equal(0, tree.SubscribedModelCount);

            var terminal = new ElTerminalView();
            terminal.Lines.Add(new ElTerminalLine());
            Assert.Equal(1, terminal.SubscribedModelCount);
            terminal.Dispose();
            Assert.Equal(0, terminal.SubscribedModelCount);
        });
    }
}
