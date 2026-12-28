using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ElPlus.WinForms.Tests;

/// <summary>AI 场景 M3：ElArtifactCard / ElAgentPlan / ElContextMeter / ElModelPicker / ElSuggestionChips / ElInlineAiToolbar 的 WinForms 行为、渲染与主题测试。</summary>
public class ElAiM3ControlsTests
{
    private const uint WmLeftButtonDown = 0x0201;
    private const uint WmLeftButtonUp = 0x0202;

    [DllImport("user32.dll")]
    private static extern bool PostMessageW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [Fact]
    public void Models_ShouldValidateAndNotify()
    {
        var step = new ElAgentStep();
        Assert.Equal(string.Empty, step.Title);
        Assert.Null(step.Detail);
        Assert.Equal(ElAgentStepStatus.Pending, step.Status);
        Assert.Null(step.DurationText);
        Assert.Null(step.DependsOn);
        Assert.False(step.IsRetryEnabled);

        var changed = new List<string>();
        ((INotifyPropertyChanged)step).PropertyChanged += (_, e) => changed.Add(e.PropertyName ?? string.Empty);
        step.Title = "运行测试";
        step.Detail = "2 个用例失败";
        step.Status = ElAgentStepStatus.Error;
        step.DurationText = "1.4 秒";
        step.DependsOn = "拉取代码";
        Assert.Equal("运行测试", step.Title);
        Assert.Equal("2 个用例失败", step.Detail);
        Assert.Equal("1.4 秒", step.DurationText);
        Assert.Equal("拉取代码", step.DependsOn);
        Assert.True(step.IsRetryEnabled);
        Assert.Contains(nameof(ElAgentStep.Title), changed);
        Assert.Contains(nameof(ElAgentStep.Detail), changed);
        Assert.Contains(nameof(ElAgentStep.Status), changed);
        Assert.Contains(nameof(ElAgentStep.IsRetryEnabled), changed);
        Assert.Contains(nameof(ElAgentStep.DurationText), changed);
        Assert.Contains(nameof(ElAgentStep.DependsOn), changed);

        step.Status = ElAgentStepStatus.Skipped;
        Assert.True(step.IsRetryEnabled);
        step.Status = ElAgentStepStatus.Success;
        Assert.False(step.IsRetryEnabled);
        step.Status = ElAgentStepStatus.Running;
        Assert.False(step.IsRetryEnabled);

        var preset = new ElAgentStep("发布", null, ElAgentStepStatus.Success, "0.8 秒", "测试");
        Assert.Equal("发布", preset.Title);
        Assert.Null(preset.Detail);
        Assert.Equal(ElAgentStepStatus.Success, preset.Status);
        Assert.Equal("0.8 秒", preset.DurationText);
        Assert.Equal("测试", preset.DependsOn);
        Assert.Equal(string.Empty, new ElAgentStep(null!).Title);

        var model = new ElModelOption("  ElPlus-Pro  ", "  ElPlus ", " 128K · 推理 ");
        Assert.Equal("ElPlus-Pro", model.Name);
        Assert.Equal("ElPlus", model.Provider);
        Assert.Equal("128K · 推理", model.Detail);
        var minimalModel = new ElModelOption("Gemini", "   ", "");
        Assert.Null(minimalModel.Provider);
        Assert.Null(minimalModel.Detail);
        Assert.Throws<ArgumentException>(() => new ElModelOption("   "));
        Assert.Throws<ArgumentException>(() => new ElModelOption(null!));

        var suggestion = new ElSuggestionItem("  总结这次变更  ", "  按文件归纳  ");
        Assert.Equal("总结这次变更", suggestion.Text);
        Assert.Equal("按文件归纳", suggestion.Hint);
        Assert.Null(new ElSuggestionItem("解释代码", "   ").Hint);
        Assert.Throws<ArgumentException>(() => new ElSuggestionItem("  "));

        var action = new ElInlineAction("  polish  ", "  润色  ");
        Assert.Equal("polish", action.Id);
        Assert.Equal("润色", action.Text);
        Assert.Throws<ArgumentException>(() => new ElInlineAction("", "润色"));
        Assert.Throws<ArgumentException>(() => new ElInlineAction("polish", "  "));

        Assert.Throws<ArgumentNullException>(() => new ElAgentStepEventArgs(null!));
        Assert.Throws<ArgumentNullException>(() => new ElSuggestionEventArgs(null!));
        Assert.Throws<ArgumentNullException>(() => new ElInlineActionEventArgs(null!));
        Assert.Same(step, new ElAgentStepEventArgs(step).Step);
        Assert.Same(suggestion, new ElSuggestionEventArgs(suggestion).Suggestion);
        Assert.Same(action, new ElInlineActionEventArgs(action).Action);
    }

    [Fact]
    public void ArtifactCard_LayoutDownloadAndTheme_ShouldWork()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var theme = ElWinThemeManager.Current;
                using var card = new ElArtifactCard();
                Assert.Equal("未命名产物", card.Title);
                Assert.Equal(ElArtifactKind.File, card.Kind);
                Assert.Null(card.Subtitle);
                Assert.Null(card.Preview);
                Assert.Null(card.SizeText);
                Assert.Equal("下载", card.DownloadText);
                Assert.Equal(AccessibleRole.Grouping, card.AccessibleRole);
                Assert.True(card.TabStop);

                var fileVisual = ElArtifactCard.GetKindVisual(theme, ElArtifactKind.File);
                Assert.Equal("文件", fileVisual.Label);
                Assert.Equal(theme.Color("FillLight"), fileVisual.Background);
                Assert.Equal(theme.Color("TextSecondary"), fileVisual.Foreground);
                var chartVisual = ElArtifactCard.GetKindVisual(theme, ElArtifactKind.Chart);
                Assert.Equal("图表", chartVisual.Label);
                Assert.Equal(theme.Color("PrimaryLight9"), chartVisual.Background);
                Assert.Equal(theme.Color("Primary"), chartVisual.Foreground);
                var codeVisual = ElArtifactCard.GetKindVisual(theme, ElArtifactKind.Code);
                Assert.Equal("代码", codeVisual.Label);
                Assert.Equal(theme.Color("SuccessLight9"), codeVisual.Background);
                Assert.Equal(theme.Color("Success"), codeVisual.Foreground);

                var baseHeight = card.Height;
                Assert.True(baseHeight > 0);
                Assert.False(card.GetDownloadBounds().IsEmpty);
                card.Subtitle = "近 12 个月 · 按季度汇总";
                Assert.True(card.Height > baseHeight);
                card.Preview = "Q1 128  Q2 164  Q3 192  Q4 231  (+22%)";
                Assert.True(card.Height > baseHeight);
                var fullHeight = card.Height;
                card.Kind = ElArtifactKind.Chart;
                card.SizeText = "860 KB";
                card.DownloadText = "导出";
                Assert.Equal("导出", card.DownloadText);
                Assert.Equal(fullHeight, card.Height);

                using var form = WinFormsTestHost.ShowOffscreen(card, 460, 320);
                var buttonBounds = card.GetDownloadBounds();
                Assert.False(buttonBounds.IsEmpty);
                Assert.True(buttonBounds.Right <= card.Width + 0.5f);
                Assert.True(buttonBounds.Bottom <= card.Height + 0.5f);

                var downloads = 0;
                card.DownloadRequested += (_, _) => downloads++;
                ClickAt(card, Point.Round(new PointF(buttonBounds.X + buttonBounds.Width / 2f, buttonBounds.Y + buttonBounds.Height / 2f)));
                Assert.Equal(1, downloads);
                ClickAt(card, new Point(8, 8));
                Assert.Equal(1, downloads);

                card.Focus();
                WinFormsTestHost.SendKey(card, Keys.Enter);
                Assert.Equal(2, downloads);
                WinFormsTestHost.SendKey(card, Keys.Space);
                Assert.Equal(3, downloads);

                using (var chartBitmap = Snapshot(card))
                {
                    Assert.True(HasColor(chartBitmap, theme.Color("BgBase")));
                    Assert.True(HasColor(chartBitmap, theme.Color("PrimaryLight9")));
                    Assert.True(HasColor(chartBitmap, theme.Color("FillLight")));
                }

                card.Kind = ElArtifactKind.Code;
                using (var codeBitmap = Snapshot(card))
                {
                    Assert.True(HasColor(codeBitmap, theme.Color("SuccessLight9")));
                    Assert.True(HasColor(codeBitmap, theme.Color("FillLight")));
                }

                card.Enabled = false;
                ClickAt(card, Point.Round(new PointF(buttonBounds.X + buttonBounds.Width / 2f, buttonBounds.Y + buttonBounds.Height / 2f)));
                Assert.Equal(3, downloads);
                using (Snapshot(card))
                {
                }

                card.Enabled = true;
                card.Subtitle = null;
                card.Preview = null;
                Assert.True(card.Height < fullHeight);

                ElWinThemeManager.Apply("Dark");
                using (var darkBitmap = Snapshot(card))
                {
                    Assert.True(HasColor(darkBitmap, ElWinThemeManager.Current.Color("BgBase")));
                    Assert.True(HasColor(darkBitmap, ElWinThemeManager.Current.Color("SuccessLight9")));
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
    public void AgentPlan_RetryLayoutAndTheme_ShouldWork()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var theme = ElWinThemeManager.Current;
                using var plan = new ElAgentPlan();
                Assert.Equal("任务计划", plan.Title);
                Assert.Equal(string.Empty, plan.Summary);
                Assert.Empty(plan.Items);
                Assert.Equal(AccessibleRole.Grouping, plan.AccessibleRole);

                var pendingVisual = ElAgentPlan.GetStatusVisual(theme, ElAgentStepStatus.Pending);
                Assert.Equal("待执行", pendingVisual.Label);
                Assert.Equal(theme.Color("TextPlaceholder"), pendingVisual.Color);
                Assert.True(pendingVisual.Outlined);
                var runningVisual = ElAgentPlan.GetStatusVisual(theme, ElAgentStepStatus.Running);
                Assert.Equal("执行中", runningVisual.Label);
                Assert.Equal(theme.Color("Primary"), runningVisual.Color);
                Assert.False(runningVisual.Outlined);
                var successVisual = ElAgentPlan.GetStatusVisual(theme, ElAgentStepStatus.Success);
                Assert.Equal("已完成", successVisual.Label);
                Assert.Equal(theme.Color("Success"), successVisual.Color);
                Assert.False(successVisual.Outlined);
                var errorVisual = ElAgentPlan.GetStatusVisual(theme, ElAgentStepStatus.Error);
                Assert.Equal("失败", errorVisual.Label);
                Assert.Equal(theme.Color("Danger"), errorVisual.Color);
                Assert.False(errorVisual.Outlined);
                var skippedVisual = ElAgentPlan.GetStatusVisual(theme, ElAgentStepStatus.Skipped);
                Assert.Equal("已跳过", skippedVisual.Label);
                Assert.Equal(theme.Color("Info"), skippedVisual.Color);
                Assert.False(skippedVisual.Outlined);

                Assert.Throws<ArgumentNullException>(() => plan.Retry(null!));
                var outsider = new ElAgentStep("外部步骤", status: ElAgentStepStatus.Error);
                Assert.False(plan.Retry(outsider));
                Assert.Equal(ElAgentStepStatus.Error, outsider.Status);

                var success = new ElAgentStep("拉取最新代码", status: ElAgentStepStatus.Success, durationText: "0.8 秒");
                var error = new ElAgentStep(
                    "运行单元测试",
                    "2 个用例失败：ElArtifactCard / ElAgentPlan",
                    ElAgentStepStatus.Error,
                    "1.4 秒",
                    "拉取最新代码");
                var skipped = new ElAgentStep("发布预发环境", null, ElAgentStepStatus.Skipped, null, "运行单元测试");
                var pending = new ElAgentStep("等待审批");
                plan.Items.Add(success);
                plan.Items.Add(error);
                plan.Items.Add(skipped);
                plan.Items.Add(pending);
                plan.Summary = "4 步 · 1 完成 · 1 失败";

                var retried = new List<ElAgentStep>();
                plan.StepRetryRequested += (_, e) => retried.Add(e.Step);
                Assert.False(plan.Retry(success));
                Assert.False(plan.Retry(pending));
                Assert.Empty(retried);
                Assert.True(plan.Retry(error));
                Assert.Equal(ElAgentStepStatus.Running, error.Status);
                Assert.Single(retried);
                Assert.Same(error, retried[0]);
                Assert.False(plan.Retry(error));
                error.Status = ElAgentStepStatus.Error;

                Assert.True(plan.GetRetryBounds(-1).IsEmpty);
                Assert.True(plan.GetRetryBounds(4).IsEmpty);
                var heightWithSteps = plan.Height;
                Assert.True(heightWithSteps > 0);

                using var form = WinFormsTestHost.ShowOffscreen(plan, 520, 420);
                var successBounds = plan.GetRetryBounds(0);
                var errorBounds = plan.GetRetryBounds(1);
                Assert.False(successBounds.IsEmpty);
                Assert.False(errorBounds.IsEmpty);
                Assert.True(errorBounds.Top >= successBounds.Bottom - 1f);

                using (var lightBitmap = Snapshot(plan))
                {
                    Assert.True(HasColor(lightBitmap, theme.Color("BgBase")));
                    Assert.True(HasColor(lightBitmap, theme.Color("Danger")));
                    Assert.True(HasColor(lightBitmap, theme.Color("Success")));
                    Assert.True(HasColor(lightBitmap, theme.Color("Info")));
                }

                ClickAt(plan, Point.Round(new PointF(errorBounds.X + errorBounds.Width / 2f, errorBounds.Y + errorBounds.Height / 2f)));
                Assert.Equal(2, retried.Count);
                Assert.Same(error, retried[1]);
                Assert.Equal(ElAgentStepStatus.Running, error.Status);

                // 不可重试步骤的按钮点击不触发
                error.Status = ElAgentStepStatus.Error;
                ClickAt(plan, Point.Round(new PointF(successBounds.X + successBounds.Width / 2f, successBounds.Y + successBounds.Height / 2f)));
                Assert.Equal(2, retried.Count);
                Assert.Equal(ElAgentStepStatus.Success, success.Status);

                // 点击步骤正文区域不触发
                ClickAt(plan, new Point(30, (int)Math.Round(errorBounds.Y + errorBounds.Height / 2f)));
                Assert.Equal(2, retried.Count);

                plan.Enabled = false;
                ClickAt(plan, Point.Round(new PointF(errorBounds.X + errorBounds.Width / 2f, errorBounds.Y + errorBounds.Height / 2f)));
                Assert.Equal(2, retried.Count);
                using (Snapshot(plan))
                {
                }

                plan.Enabled = true;

                // 动态增加长说明步骤、清空说明后高度联动
                var beforeAdd = plan.Height;
                var longStep = new ElAgentStep(
                    "长说明步骤",
                    "这是一段较长的步骤说明文本，用于验证步骤说明换行后计划高度能够自动增长，并在清空后收缩。",
                    ElAgentStepStatus.Success);
                plan.Items.Add(longStep);
                var afterAdd = plan.Height;
                Assert.True(afterAdd > beforeAdd);
                longStep.Detail = null;
                Assert.True(plan.Height < afterAdd);
                plan.Items.Remove(longStep);
                Assert.Equal(beforeAdd, plan.Height);

                using var emptyPlan = new ElAgentPlan();
                Assert.True(emptyPlan.Height > 0);
                using (Snapshot(emptyPlan))
                {
                }

                ElWinThemeManager.Apply("Dark");
                using (var darkBitmap = Snapshot(plan))
                {
                    Assert.True(HasColor(darkBitmap, ElWinThemeManager.Current.Color("BgBase")));
                    Assert.True(HasColor(darkBitmap, ElWinThemeManager.Current.Color("Danger")));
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
    public void ContextMeter_StateBoundariesAndTheme_ShouldWork()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var theme = ElWinThemeManager.Current;
                using var meter = new ElContextMeter();
                Assert.Equal("上下文用量", meter.Title);
                Assert.Equal(0, meter.Used);
                Assert.Equal(0, meter.Limit);
                Assert.Equal(0.75, meter.WarningThreshold);
                Assert.Equal(0.9, meter.DangerThreshold);
                Assert.Equal(0d, meter.Ratio);
                Assert.Equal(ElContextMeterState.Normal, meter.State);
                Assert.Equal("0", meter.DisplayText);
                Assert.Equal("--", meter.PercentText);
                Assert.Equal(AccessibleRole.ProgressBar, meter.AccessibleRole);
                Assert.False(meter.TabStop);

                Assert.Equal(theme.Color("Primary"), ElContextMeter.GetStateVisual(theme, ElContextMeterState.Normal));
                Assert.Equal(theme.Color("Warning"), ElContextMeter.GetStateVisual(theme, ElContextMeterState.Warning));
                Assert.Equal(theme.Color("Danger"), ElContextMeter.GetStateVisual(theme, ElContextMeterState.Danger));

                meter.Used = -5;
                Assert.Equal(0, meter.Used);
                meter.Limit = -10;
                Assert.Equal(0, meter.Limit);

                meter.Used = 50;
                Assert.Equal(0d, meter.Ratio);
                Assert.Equal(ElContextMeterState.Normal, meter.State);
                Assert.Equal("50", meter.DisplayText);
                Assert.Equal("--", meter.PercentText);

                meter.Limit = 100;
                Assert.Equal(0.5d, meter.Ratio, 6);
                Assert.Equal(ElContextMeterState.Normal, meter.State);
                Assert.Equal("50 / 100", meter.DisplayText);
                Assert.Equal("50%", meter.PercentText);

                meter.Used = 74;
                Assert.Equal(ElContextMeterState.Normal, meter.State);
                meter.Used = 75;
                Assert.Equal(0.75d, meter.Ratio, 6);
                Assert.Equal(ElContextMeterState.Warning, meter.State);
                Assert.Equal("75%", meter.PercentText);
                meter.Used = 89;
                Assert.Equal(ElContextMeterState.Warning, meter.State);
                meter.Used = 90;
                Assert.Equal(ElContextMeterState.Danger, meter.State);
                Assert.Equal("90%", meter.PercentText);
                meter.Used = 150;
                Assert.Equal(1d, meter.Ratio, 6);
                Assert.Equal(ElContextMeterState.Danger, meter.State);
                Assert.Equal("150 / 100", meter.DisplayText);
                Assert.Equal("100%", meter.PercentText);

                meter.Limit = 800;
                meter.Used = 100;
                Assert.Equal(0.125d, meter.Ratio, 6);
                Assert.Equal("13%", meter.PercentText);

                meter.Limit = 100;
                meter.WarningThreshold = 0.5;
                meter.DangerThreshold = 0.6;
                meter.Used = 50;
                Assert.Equal(ElContextMeterState.Warning, meter.State);
                meter.Used = 60;
                Assert.Equal(ElContextMeterState.Danger, meter.State);
                meter.WarningThreshold = 0.75;
                meter.DangerThreshold = 0.9;

                meter.Used = 40;
                using var form = WinFormsTestHost.ShowOffscreen(meter, 420, 140);
                using (var normalBitmap = Snapshot(meter))
                {
                    Assert.True(HasColor(normalBitmap, theme.Color("BgBase")));
                    Assert.True(HasColor(normalBitmap, theme.Color("Primary")));
                    Assert.True(HasColor(normalBitmap, theme.Color("FillLighter")));
                }

                meter.Used = 80;
                using (var warningBitmap = Snapshot(meter))
                {
                    Assert.True(HasColor(warningBitmap, theme.Color("Warning")));
                }

                meter.Used = 95;
                using (var dangerBitmap = Snapshot(meter))
                {
                    Assert.True(HasColor(dangerBitmap, theme.Color("Danger")));
                }

                meter.Used = 1;
                meter.Limit = 1000;
                using (Snapshot(meter))
                {
                }

                meter.Limit = 100;
                meter.Used = 80;
                ElWinThemeManager.Apply("Dark");
                using (var darkBitmap = Snapshot(meter))
                {
                    Assert.True(HasColor(darkBitmap, ElWinThemeManager.Current.Color("BgBase")));
                    Assert.True(HasColor(darkBitmap, ElWinThemeManager.Current.Color("Warning")));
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
    public void ModelPicker_SelectionAndDropdown_ShouldWork()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinOverlayManager.CloseAll();
                ElWinThemeManager.Reset();
                var theme = ElWinThemeManager.Current;
                using var picker = new ElModelPicker();
                Assert.Equal("选择模型", picker.Title);
                Assert.Equal("选择模型", picker.Placeholder);
                Assert.Null(picker.SelectedModel);
                Assert.False(picker.HasSelection);
                Assert.Equal(string.Empty, picker.DisplayText);
                Assert.Equal(string.Empty, picker.DisplayDetail);
                Assert.False(picker.IsOpen);
                Assert.Empty(picker.Models);
                Assert.Equal(AccessibleRole.ComboBox, picker.AccessibleRole);
                Assert.True(picker.TabStop);

                var flash = new ElModelOption("ElPlus-Flash", "ElPlus", "32K · 快速");
                var pro = new ElModelOption("ElPlus-Pro", "ElPlus", "128K · 推理增强");
                var deepseek = new ElModelOption("DeepSeek", "DeepSeek");
                var local = new ElModelOption("LocalModel");
                var onlyProvider = new ElModelOption("ProviderOnly", "Prov");
                var onlyDetail = new ElModelOption("DetailOnly", null, "64K");
                picker.Models.Add(flash);
                picker.Models.Add(pro);
                picker.Models.Add(deepseek);
                picker.Models.Add(local);
                picker.Models.Add(onlyProvider);
                picker.Models.Add(onlyDetail);
                Assert.Throws<ArgumentException>(() => picker.SelectedModel = new ElModelOption("外部模型"));
                Assert.Null(picker.SelectedModel);

                var changes = 0;
                picker.SelectionChanged += (_, _) => changes++;
                picker.SelectedModel = pro;
                Assert.True(picker.HasSelection);
                Assert.Equal("ElPlus-Pro", picker.DisplayText);
                Assert.Equal("ElPlus · 128K · 推理增强", picker.DisplayDetail);
                Assert.Equal(1, changes);
                picker.SelectedModel = pro;
                Assert.Equal(1, changes);
                picker.SelectedModel = onlyProvider;
                Assert.Equal("Prov", picker.DisplayDetail);
                picker.SelectedModel = onlyDetail;
                Assert.Equal("64K", picker.DisplayDetail);
                picker.SelectedModel = local;
                Assert.Equal(string.Empty, picker.DisplayDetail);
                picker.SelectedModel = null;
                Assert.False(picker.HasSelection);
                Assert.Equal(string.Empty, picker.DisplayText);
                Assert.Equal(string.Empty, picker.DisplayDetail);
                Assert.Equal(5, changes);

                // 无窗体宿主时无法打开
                picker.Open();
                Assert.False(picker.IsOpen);
                Assert.False(ElWinOverlayManager.IsDropdownVisible);
                Assert.Null(picker.ActiveList);

                var heightWithoutDetail = picker.Height;
                using var form = WinFormsTestHost.ShowOffscreen(picker, 380, 110);
                picker.SelectedModel = pro;
                Assert.Equal(6, changes);
                Assert.True(picker.Height >= heightWithoutDetail);
                using (var lightBitmap = Snapshot(picker))
                {
                    Assert.True(HasColor(lightBitmap, theme.Color("BgBase")));
                }

                picker.Open();
                Assert.True(picker.IsOpen);
                Assert.True(ElWinOverlayManager.IsDropdownVisible);
                var list = picker.ActiveList;
                Assert.NotNull(list);
                Assert.Equal(6, list!.Items.Count);
                Assert.Equal(1, list.HoveredIndex);
                Assert.True(list.Width >= picker.Width - 2);
                Assert.Equal(theme.Color("BgOverlay"), list.BackColor);
                using (var listBitmap = Snapshot(list))
                {
                    Assert.True(HasColor(listBitmap, theme.Color("BgOverlay")));
                    Assert.True(HasColor(listBitmap, theme.Color("Fill")));
                }

                picker.Focus();
                WinFormsTestHost.SendKey(picker, Keys.Down);
                Assert.Equal(2, list.HoveredIndex);
                WinFormsTestHost.SendKey(picker, Keys.Enter);
                Assert.Same(deepseek, picker.SelectedModel);
                Assert.Equal("DeepSeek", picker.DisplayText);
                Assert.Equal("DeepSeek", picker.DisplayDetail);
                Assert.Equal(7, changes);
                Assert.False(picker.IsOpen);
                Assert.False(ElWinOverlayManager.IsDropdownVisible);
                Assert.Null(picker.ActiveList);

                // 鼠标点击控件打开，再点击列表首项提交
                ClickAt(picker, new Point(picker.Width / 2, picker.Height / 2));
                Assert.True(picker.IsOpen);
                Assert.True(ElWinOverlayManager.IsDropdownVisible);
                list = picker.ActiveList;
                Assert.NotNull(list);
                ClickAt(list!, new Point(Math.Min(24, list!.Width - 1), 8));
                Assert.Same(flash, picker.SelectedModel);
                Assert.Equal("ElPlus-Flash", picker.DisplayText);
                Assert.Equal(8, changes);
                Assert.False(picker.IsOpen);
                Assert.False(ElWinOverlayManager.IsDropdownVisible);
                Assert.Null(picker.ActiveList);

                // Escape 关闭
                picker.Focus();
                WinFormsTestHost.SendKey(picker, Keys.Escape);
                Assert.False(picker.IsOpen);
                picker.Open();
                Assert.True(picker.IsOpen);
                picker.Focus();
                WinFormsTestHost.SendKey(picker, Keys.Escape);
                Assert.False(picker.IsOpen);
                Assert.False(ElWinOverlayManager.IsDropdownVisible);
                Assert.Null(picker.ActiveList);

                // 禁用时关闭并拒绝打开
                picker.Open();
                Assert.True(picker.IsOpen);
                picker.Enabled = false;
                Assert.False(picker.IsOpen);
                Assert.False(ElWinOverlayManager.IsDropdownVisible);
                picker.Toggle();
                picker.Open();
                Assert.False(picker.IsOpen);
                picker.Enabled = true;

                // 移除选中模型清空选择
                picker.SelectedModel = pro;
                Assert.True(picker.HasSelection);
                var changesBeforeRemove = changes;
                picker.Models.Remove(pro);
                Assert.Null(picker.SelectedModel);
                Assert.False(picker.HasSelection);
                Assert.Equal(changesBeforeRemove + 1, changes);

                // 打开时清空集合会关闭浮层
                picker.SelectedModel = local;
                picker.Open();
                Assert.True(picker.IsOpen);
                picker.Models.Clear();
                Assert.False(picker.IsOpen);
                Assert.False(ElWinOverlayManager.IsDropdownVisible);
                Assert.Null(picker.ActiveList);
                Assert.False(picker.HasSelection);
                picker.Open();
                Assert.False(picker.IsOpen);

                // 多模型时滚轮滚动候选窗口
                using var wheelPicker = new ElModelPicker { Width = 260 };
                for (var i = 0; i < 24; i++)
                {
                    wheelPicker.Models.Add(new ElModelOption($"Model-{i + 1:00}", "ElPlus", $"{i + 16}K"));
                }

                using var wheelForm = WinFormsTestHost.ShowOffscreen(wheelPicker, 360, 100);
                wheelPicker.Open();
                var wheelList = wheelPicker.ActiveList;
                Assert.NotNull(wheelList);
                var offset = wheelList!.ScrollOffset;
                wheelList.HandleWheel(-120);
                Assert.True(wheelList.ScrollOffset > offset);
                wheelList.HandleWheel(120);
                Assert.Equal(offset, wheelList.ScrollOffset);
                wheelPicker.Close();
                Assert.Null(wheelPicker.ActiveList);
                wheelForm.Close();

                ElWinThemeManager.Apply("Dark");
                using (var darkBitmap = Snapshot(picker))
                {
                    Assert.True(HasColor(darkBitmap, ElWinThemeManager.Current.Color("BgBase")));
                    Assert.NotEqual(theme.Color("BgBase"), ElWinThemeManager.Current.Color("BgBase"));
                }
            }
            finally
            {
                ElWinOverlayManager.CloseAll();
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void SuggestionChips_ClickLayoutAndTheme_ShouldWork()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var theme = ElWinThemeManager.Current;
                using var chips = new ElSuggestionChips();
                Assert.Equal("试试这样问", chips.Header);
                Assert.Empty(chips.Items);
                Assert.Equal(AccessibleRole.List, chips.AccessibleRole);
                Assert.True(chips.TabStop);
                Assert.True(chips.Height > 0);
                Assert.True(chips.GetChipBounds(0).IsEmpty);

                var headerHeight = chips.Height;
                chips.Header = "";
                Assert.True(chips.Height < headerHeight);
                chips.Header = null!;
                Assert.True(chips.Height < headerHeight);
                chips.Header = "试试这样问";
                Assert.Equal(headerHeight, chips.Height);

                var first = new ElSuggestionItem("总结这次变更", "按文件归纳 M3 交付内容");
                var second = new ElSuggestionItem("解释这段代码", "逐行说明实现思路");
                var third = new ElSuggestionItem("生成单元测试", "覆盖边界与异常路径");
                var fourth = new ElSuggestionItem("检查主题令牌", "确认无硬编码颜色");
                var fifth = new ElSuggestionItem("写发布说明", "生成 CHANGELOG 摘要");
                chips.Items.Add(first);
                chips.Items.Add(second);
                chips.Items.Add(third);
                chips.Items.Add(fourth);
                chips.Items.Add(fifth);
                Assert.True(chips.Height > headerHeight);
                Assert.True(chips.GetChipBounds(5).IsEmpty);

                var clicked = new List<ElSuggestionItem>();
                chips.ItemClicked += (_, e) => clicked.Add(e.Suggestion);
                using var form = WinFormsTestHost.ShowOffscreen(chips, 300, 320);
                chips.Width = 240;
                Assert.True(chips.GetChipBounds(4).Y > chips.GetChipBounds(0).Y);
                Assert.True(chips.Height > headerHeight);

                using (var lightBitmap = Snapshot(chips))
                {
                    Assert.True(HasColor(lightBitmap, theme.Color("FillLight")));
                }

                var secondBounds = chips.GetChipBounds(1);
                ClickAt(chips, Point.Round(new PointF(secondBounds.X + secondBounds.Width / 2f, secondBounds.Y + secondBounds.Height / 2f)));
                Assert.Single(clicked);
                Assert.Same(second, clicked[0]);

                chips.Focus();
                WinFormsTestHost.SendKey(chips, Keys.Right);
                WinFormsTestHost.SendKey(chips, Keys.Enter);
                Assert.Equal(2, clicked.Count);
                Assert.Same(third, clicked[1]);
                WinFormsTestHost.SendKey(chips, Keys.Left);
                WinFormsTestHost.SendKey(chips, Keys.Space);
                Assert.Equal(3, clicked.Count);
                Assert.Same(second, clicked[2]);

                var height = chips.Height;
                chips.Items.Remove(fifth);
                Assert.True(chips.Height <= height);
                chips.Items.Add(new ElSuggestionItem("补充一条较长的建议指令用于触发换行"));
                Assert.True(chips.Height >= height);

                chips.Enabled = false;
                var countBeforeDisabled = clicked.Count;
                var disabledBounds = chips.GetChipBounds(0);
                ClickAt(chips, Point.Round(new PointF(disabledBounds.X + disabledBounds.Width / 2f, disabledBounds.Y + disabledBounds.Height / 2f)));
                WinFormsTestHost.SendKey(chips, Keys.Enter);
                Assert.Equal(countBeforeDisabled, clicked.Count);
                using (var disabledBitmap = Snapshot(chips))
                {
                    Assert.True(HasColor(disabledBitmap, theme.Color("DisabledBg")));
                }

                chips.Enabled = true;
                ElWinThemeManager.Apply("Dark");
                using (var darkBitmap = Snapshot(chips))
                {
                    Assert.True(HasColor(darkBitmap, ElWinThemeManager.Current.Color("FillLight")));
                    Assert.NotEqual(theme.Color("FillLight"), ElWinThemeManager.Current.Color("FillLight"));
                }
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void InlineAiToolbar_ClickCollapseAndTheme_ShouldWork()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var theme = ElWinThemeManager.Current;
                using var toolbar = new ElInlineAiToolbar();
                Assert.Equal("AI", toolbar.Label);
                Assert.Empty(toolbar.Actions);
                Assert.Equal(AccessibleRole.Grouping, toolbar.AccessibleRole);
                Assert.True(toolbar.TabStop);
                Assert.True(toolbar.Height > 0);
                Assert.True(toolbar.GetActionBounds(0).IsEmpty);

                var polish = new ElInlineAction("polish", "润色");
                var translate = new ElInlineAction("translate", "翻译");
                var explain = new ElInlineAction("explain", "解释");
                var summarize = new ElInlineAction("summarize", "总结");
                toolbar.Actions.Add(polish);
                toolbar.Actions.Add(translate);
                toolbar.Actions.Add(explain);
                toolbar.Actions.Add(summarize);
                Assert.True(toolbar.GetActionBounds(4).IsEmpty);

                var invoked = new List<ElInlineAction>();
                toolbar.ActionInvoked += (_, e) => invoked.Add(e.Action);
                using var form = WinFormsTestHost.ShowOffscreen(toolbar, 420, 120);
                var firstBounds = toolbar.GetActionBounds(0);
                var lastBounds = toolbar.GetActionBounds(3);
                Assert.False(firstBounds.IsEmpty);
                Assert.False(lastBounds.IsEmpty);
                Assert.True(lastBounds.Left >= firstBounds.Right - 0.5f);

                using (var lightBitmap = Snapshot(toolbar))
                {
                    Assert.True(HasColor(lightBitmap, theme.Color("BgOverlay")));
                    Assert.True(HasColor(lightBitmap, theme.Color("PrimaryLight9")));
                    Assert.True(HasColor(lightBitmap, theme.Color("Primary")));
                }

                var translateBounds = toolbar.GetActionBounds(1);
                ClickAt(toolbar, Point.Round(new PointF(translateBounds.X + translateBounds.Width / 2f, translateBounds.Y + translateBounds.Height / 2f)));
                Assert.Single(invoked);
                Assert.Same(translate, invoked[0]);

                toolbar.Focus();
                WinFormsTestHost.SendKey(toolbar, Keys.Right);
                WinFormsTestHost.SendKey(toolbar, Keys.Enter);
                Assert.Equal(2, invoked.Count);
                Assert.Same(explain, invoked[1]);
                WinFormsTestHost.SendKey(toolbar, Keys.Left);
                WinFormsTestHost.SendKey(toolbar, Keys.Space);
                Assert.Equal(3, invoked.Count);
                Assert.Same(translate, invoked[2]);

                toolbar.Label = "";
                Assert.True(toolbar.Height > 0);
                using (var noBadgeBitmap = Snapshot(toolbar))
                {
                    Assert.False(HasColor(noBadgeBitmap, theme.Color("PrimaryLight9")));
                    Assert.True(HasColor(noBadgeBitmap, theme.Color("BgOverlay")));
                }

                toolbar.Label = null!;
                Assert.True(toolbar.Height > 0);
                toolbar.Label = "Copilot";
                using (var badgeBitmap = Snapshot(toolbar))
                {
                    Assert.True(HasColor(badgeBitmap, theme.Color("PrimaryLight9")));
                }

                toolbar.Actions.Remove(translate);
                Assert.True(toolbar.GetActionBounds(3).IsEmpty);
                Assert.False(toolbar.GetActionBounds(0).IsEmpty);
                Assert.True(toolbar.Height > 0);

                toolbar.Enabled = false;
                var countBeforeDisabled = invoked.Count;
                var disabledBounds = toolbar.GetActionBounds(0);
                ClickAt(toolbar, Point.Round(new PointF(disabledBounds.X + disabledBounds.Width / 2f, disabledBounds.Y + disabledBounds.Height / 2f)));
                WinFormsTestHost.SendKey(toolbar, Keys.Enter);
                Assert.Equal(countBeforeDisabled, invoked.Count);
                using (var disabledBitmap = Snapshot(toolbar))
                {
                    Assert.True(HasColor(disabledBitmap, theme.Color("DisabledBg")));
                }

                toolbar.Enabled = true;
                ElWinThemeManager.Apply("Dark");
                using (var darkBitmap = Snapshot(toolbar))
                {
                    Assert.True(HasColor(darkBitmap, ElWinThemeManager.Current.Color("BgOverlay")));
                    Assert.True(HasColor(darkBitmap, ElWinThemeManager.Current.Color("PrimaryLight9")));
                    Assert.NotEqual(theme.Color("BgOverlay"), ElWinThemeManager.Current.Color("BgOverlay"));
                }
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

    private static void ClickAt(Control control, Point point)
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
}
