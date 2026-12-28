using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace ElPlus.Tests;

/// <summary>AI 场景 M3：ElArtifactCard / ElAgentPlan / ElContextMeter / ElModelPicker / ElSuggestionChips / ElInlineAiToolbar 的模型、模板、交互与主题测试。</summary>
public class ElAiM3ControlsTests
{
    [Fact]
    public void Models_ShouldValidateAndNotify()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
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
        });
    }

    [Fact]
    public void ArtifactCard_TemplateKindCollapseAndDownload_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var card = new ElArtifactCard();
            Assert.Equal("未命名产物", card.Title);
            Assert.Equal(ElArtifactKind.File, card.Kind);
            Assert.Null(card.Subtitle);
            Assert.Null(card.Preview);
            Assert.Null(card.SizeText);
            Assert.Equal("下载", card.DownloadText);

            var window = Wpf.ShowOffscreen(card, 380, 260);
            try
            {
                Wpf.DoEvents();
                Assert.NotNull(card.Template);
                Assert.IsType<Border>(card.Template!.FindName(ElArtifactCard.PartBorder, card));
                var button = Assert.IsType<Button>(card.Template.FindName(ElArtifactCard.PartActionButton, card));
                Assert.Equal("下载", button.Content);

                var badge = VisualDescendants<Border>(card).Single(b => b.Name == "KindBadge");
                var kindText = VisualDescendants<TextBlock>(card).Single(t => t.Name == "KindText");
                var subtitleText = VisualDescendants<TextBlock>(card).Single(t => t.Name == "SubtitleText");
                var previewBox = VisualDescendants<Border>(card).Single(b => b.Name == "PreviewBox");
                var sizeText = VisualDescendants<TextBlock>(card).Single(t => t.Name == "SizeTextBlock");
                Assert.Equal(ColorOf("ElBrushFillLight"), ColorOf(badge.Background));
                Assert.Equal("文件", kindText.Text);
                Assert.Equal(ColorOf("ElBrushTextSecondary"), ColorOf(kindText.Foreground));
                Assert.Equal(Visibility.Collapsed, subtitleText.Visibility);
                Assert.Equal(Visibility.Collapsed, previewBox.Visibility);
                Assert.Equal(Visibility.Collapsed, sizeText.Visibility);

                card.Title = "发布说明.md";
                card.Subtitle = "由变更记录自动生成";
                card.Preview = "## M3\n- 产物卡片";
                card.SizeText = "4.2 KB";
                card.DownloadText = "导出";
                Wpf.DoEvents();
                Assert.Contains(VisualDescendants<TextBlock>(card), t => t.Text == "发布说明.md" && t.IsVisible);
                Assert.Equal("由变更记录自动生成", subtitleText.Text);
                Assert.Equal(Visibility.Visible, subtitleText.Visibility);
                Assert.Equal(Visibility.Visible, previewBox.Visibility);
                Assert.Equal("4.2 KB", sizeText.Text);
                Assert.Equal(Visibility.Visible, sizeText.Visibility);
                Assert.Equal("导出", button.Content);

                card.Kind = ElArtifactKind.Chart;
                Wpf.DoEvents();
                Assert.Equal("图表", kindText.Text);
                Assert.Equal(ColorOf("ElBrushPrimaryLight9"), ColorOf(badge.Background));
                Assert.Equal(ColorOf("ElBrushPrimary"), ColorOf(kindText.Foreground));

                card.Kind = ElArtifactKind.Code;
                Wpf.DoEvents();
                Assert.Equal("代码", kindText.Text);
                Assert.Equal(ColorOf("ElBrushSuccessLight9"), ColorOf(badge.Background));
                Assert.Equal(ColorOf("ElBrushSuccess"), ColorOf(kindText.Foreground));

                card.Kind = ElArtifactKind.File;
                Wpf.DoEvents();
                Assert.Equal("文件", kindText.Text);
                Assert.Equal(ColorOf("ElBrushFillLight"), ColorOf(badge.Background));

                card.Subtitle = "";
                card.Preview = null;
                card.SizeText = "";
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, subtitleText.Visibility);
                Assert.Equal(Visibility.Collapsed, previewBox.Visibility);
                Assert.Equal(Visibility.Collapsed, sizeText.Visibility);

                var downloads = 0;
                card.DownloadRequested += (_, _) => downloads++;
                M4TestUtil.Click(button);
                Assert.Equal(1, downloads);
                M4TestUtil.Click(button);
                Assert.Equal(2, downloads);

                var border = Assert.IsType<Border>(card.Template.FindName(ElArtifactCard.PartBorder, card));
                var light = ColorOf(border.Background);
                ElTheme.SetMode(ElThemeMode.Dark);
                Wpf.DoEvents();
                Assert.NotEqual(light, ColorOf(border.Background));
                Assert.Equal(ColorOf("ElBrushBgBase"), ColorOf(border.Background));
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
    public void AgentPlan_RetryStatusCollapseAndTheme_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var plan = new ElAgentPlan();
            Assert.Equal("任务计划", plan.Title);
            Assert.Equal(string.Empty, plan.Summary);
            Assert.Empty(plan.Items);

            var pending = new ElAgentStep("待执行步骤");
            var running = new ElAgentStep("执行中步骤", status: ElAgentStepStatus.Running);
            var success = new ElAgentStep("已完成步骤", status: ElAgentStepStatus.Success);
            var error = new ElAgentStep("失败步骤", "2 个用例失败", ElAgentStepStatus.Error, "1.4 秒", "已完成步骤");
            var skipped = new ElAgentStep("已跳过步骤", null, ElAgentStepStatus.Skipped, null, "失败步骤");
            plan.Items.Add(pending);
            plan.Items.Add(running);
            plan.Items.Add(success);
            plan.Items.Add(error);
            plan.Items.Add(skipped);

            var retried = new List<ElAgentStep>();
            plan.StepRetryRequested += (_, e) => retried.Add(e.Step);
            Assert.Throws<ArgumentNullException>(() => plan.Retry(null!));
            var outsider = new ElAgentStep("外部步骤", status: ElAgentStepStatus.Error);
            Assert.False(plan.Retry(outsider));
            Assert.Equal(ElAgentStepStatus.Error, outsider.Status);
            Assert.False(plan.Retry(pending));
            Assert.False(plan.Retry(running));
            Assert.False(plan.Retry(success));
            Assert.Empty(retried);

            Assert.True(plan.Retry(error));
            Assert.Equal(ElAgentStepStatus.Running, error.Status);
            Assert.Single(retried);
            Assert.Same(error, retried[0]);
            Assert.False(plan.Retry(error));
            Assert.True(plan.Retry(skipped));
            Assert.Equal(ElAgentStepStatus.Running, skipped.Status);
            Assert.Equal(2, retried.Count);
            Assert.Same(skipped, retried[1]);

            // 复位步骤状态以检查模板渲染
            running.Status = ElAgentStepStatus.Running;
            error.Status = ElAgentStepStatus.Error;
            skipped.Status = ElAgentStepStatus.Skipped;
            plan.Summary = "5 步 · 1 完成 · 1 失败";

            var window = Wpf.ShowOffscreen(plan, 520, 460);
            try
            {
                Wpf.DoEvents();
                Assert.NotNull(plan.Template);
                Assert.IsType<Border>(plan.Template!.FindName(ElAgentPlan.PartBorder, plan));
                var items = Assert.IsType<ItemsControl>(plan.Template.FindName(ElAgentPlan.PartItems, plan));
                Assert.Equal(5, items.Items.Count);
                Assert.Contains(VisualDescendants<TextBlock>(plan), t => t.Text == "5 步 · 1 完成 · 1 失败" && t.IsVisible);

                TextBlock StatusOf(ElAgentStep step) =>
                    VisualDescendants<TextBlock>(plan).Single(t => t.Name == "StatusText" && ReferenceEquals(t.DataContext, step));

                Assert.Equal("待执行", StatusOf(pending).Text);
                Assert.Equal(ColorOf("ElBrushTextPlaceholder"), ColorOf(StatusOf(pending).Foreground));
                Assert.Equal("执行中", StatusOf(running).Text);
                Assert.Equal(ColorOf("ElBrushPrimary"), ColorOf(StatusOf(running).Foreground));
                Assert.Equal("已完成", StatusOf(success).Text);
                Assert.Equal(ColorOf("ElBrushSuccess"), ColorOf(StatusOf(success).Foreground));
                Assert.Equal("失败", StatusOf(error).Text);
                Assert.Equal(ColorOf("ElBrushDanger"), ColorOf(StatusOf(error).Foreground));
                Assert.Equal("已跳过", StatusOf(skipped).Text);
                Assert.Equal(ColorOf("ElBrushInfo"), ColorOf(StatusOf(skipped).Foreground));

                Assert.Contains(VisualDescendants<TextBlock>(plan), t => t.Text == "2 个用例失败" && t.IsVisible);
                Assert.Contains(VisualDescendants<TextBlock>(plan), t => t.Text == "已完成步骤" && t.IsVisible);
                Assert.Contains(VisualDescendants<TextBlock>(plan), t => t.Text == "1.4 秒" && t.IsVisible);

                var buttons = VisualDescendants<Button>(plan)
                    .Where(b => string.Equals(b.Tag as string, "retry"))
                    .ToList();
                Assert.Equal(5, buttons.Count);
                Assert.False(buttons.Single(b => ReferenceEquals(b.DataContext, pending)).IsEnabled);
                Assert.False(buttons.Single(b => ReferenceEquals(b.DataContext, success)).IsEnabled);
                Assert.True(buttons.Single(b => ReferenceEquals(b.DataContext, error)).IsEnabled);
                Assert.True(buttons.Single(b => ReferenceEquals(b.DataContext, skipped)).IsEnabled);

                var errorButton = buttons.Single(b => ReferenceEquals(b.DataContext, error));
                M4TestUtil.Click(errorButton);
                Wpf.DoEvents();
                Assert.Equal(ElAgentStepStatus.Running, error.Status);
                Assert.Equal(3, retried.Count);
                Assert.Same(error, retried[2]);
                Assert.Equal("执行中", StatusOf(error).Text);
                Assert.False(errorButton.IsEnabled);

                // 步骤属性变化驱动模板刷新与折叠
                var detailText = VisualDescendants<TextBlock>(plan).Single(t => t.Name == "DetailText" && ReferenceEquals(t.DataContext, error));
                Assert.Equal(Visibility.Visible, detailText.Visibility);
                error.Detail = null;
                error.DependsOn = null;
                error.DurationText = null;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, detailText.Visibility);
                var dependsText = VisualDescendants<StackPanel>(plan).Single(p => p.Name == "DependsPanel" && ReferenceEquals(p.DataContext, skipped));
                Assert.Equal(Visibility.Visible, dependsText.Visibility);
                skipped.DependsOn = "";
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, dependsText.Visibility);

                plan.Summary = "";
                Wpf.DoEvents();
                var summaryText = VisualDescendants<TextBlock>(plan).Single(t => t.Name == "SummaryText");
                Assert.Equal(Visibility.Collapsed, summaryText.Visibility);

                var border = Assert.IsType<Border>(plan.Template.FindName(ElAgentPlan.PartBorder, plan));
                var light = ColorOf(border.Background);
                ElTheme.SetMode(ElThemeMode.Dark);
                Wpf.DoEvents();
                Assert.NotEqual(light, ColorOf(border.Background));
                Assert.Equal(ColorOf("ElBrushBgBase"), ColorOf(border.Background));
                error.Status = ElAgentStepStatus.Error;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushDanger"), ColorOf(StatusOf(error).Foreground));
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
    public void ContextMeter_DerivedStateAndTemplate_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var meter = new ElContextMeter();
            Assert.Equal("上下文用量", meter.Title);
            Assert.Equal(0, meter.Used);
            Assert.Equal(0, meter.Limit);
            Assert.Equal(0.75, meter.WarningThreshold);
            Assert.Equal(0.9, meter.DangerThreshold);
            Assert.Equal(0d, meter.Ratio);
            Assert.Equal(ElContextMeterState.Normal, meter.State);
            Assert.Equal("0", meter.DisplayText);
            Assert.Equal("--", meter.PercentText);
            Assert.Throws<ArgumentException>(() => meter.Used = -1);
            Assert.Throws<ArgumentException>(() => meter.Limit = -1);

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

            // 12.5% 按 AwayFromZero 舍入为 13%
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

            // 默认阈值恢复后检查模板绑定与三态颜色
            meter.WarningThreshold = 0.75;
            meter.DangerThreshold = 0.9;
            meter.Used = 80;
            var window = Wpf.ShowOffscreen(meter, 380, 120);
            try
            {
                Wpf.DoEvents();
                Assert.NotNull(meter.Template);
                var border = Assert.IsType<Border>(meter.Template!.FindName(ElContextMeter.PartBorder, meter));
                var progress = Assert.IsType<ProgressBar>(meter.Template.FindName(ElContextMeter.PartProgress, meter));
                var percent = VisualDescendants<TextBlock>(meter).Single(t => t.Name == "PercentText");
                Assert.Equal(0.8d, progress.Value, 6);
                Assert.Equal("80%", percent.Text);
                Assert.Equal(ColorOf("ElBrushWarning"), ColorOf(progress.Foreground));
                Assert.Equal(ColorOf("ElBrushWarning"), ColorOf(percent.Foreground));
                Assert.Contains(VisualDescendants<TextBlock>(meter), t => t.Text == "80 / 100" && t.IsVisible);

                meter.Used = 40;
                Wpf.DoEvents();
                Assert.Equal(0.4d, progress.Value, 6);
                Assert.Equal(ColorOf("ElBrushPrimary"), ColorOf(progress.Foreground));
                Assert.Equal(ColorOf("ElBrushPrimary"), ColorOf(percent.Foreground));

                meter.Used = 95;
                Wpf.DoEvents();
                Assert.Equal(0.95d, progress.Value, 6);
                Assert.Equal(ColorOf("ElBrushDanger"), ColorOf(progress.Foreground));
                Assert.Equal(ColorOf("ElBrushDanger"), ColorOf(percent.Foreground));

                meter.Limit = 0;
                Wpf.DoEvents();
                Assert.Equal(0d, progress.Value, 6);
                Assert.Equal("--", percent.Text);

                meter.Limit = 100;
                meter.Used = 80;
                Wpf.DoEvents();
                var light = ColorOf(border.Background);
                ElTheme.SetMode(ElThemeMode.Dark);
                Wpf.DoEvents();
                Assert.NotEqual(light, ColorOf(border.Background));
                Assert.Equal(ColorOf("ElBrushBgBase"), ColorOf(border.Background));
                Assert.Equal(ColorOf("ElBrushWarning"), ColorOf(progress.Foreground));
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
    public void ModelPicker_OpenSelectCloseAndTheme_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var picker = new ElModelPicker();
            Assert.Equal("选择模型", picker.Title);
            Assert.Equal("选择模型", picker.Placeholder);
            Assert.Null(picker.SelectedModel);
            Assert.False(picker.HasSelection);
            Assert.Equal(string.Empty, picker.DisplayText);
            Assert.Equal(string.Empty, picker.DisplayDetail);
            Assert.False(picker.IsOpen);
            Assert.Empty(picker.Models);

            var flash = new ElModelOption("ElPlus-Flash", "ElPlus", "32K · 快速");
            var pro = new ElModelOption("ElPlus-Pro", "ElPlus", "128K · 推理增强");
            var deepseek = new ElModelOption("DeepSeek", "DeepSeek");
            var local = new ElModelOption("LocalModel");
            picker.Models.Add(flash);
            picker.Models.Add(pro);
            picker.Models.Add(deepseek);
            picker.Models.Add(local);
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
            picker.SelectedModel = deepseek;
            Assert.Equal("DeepSeek", picker.DisplayText);
            Assert.Equal("DeepSeek", picker.DisplayDetail);
            picker.SelectedModel = local;
            Assert.Equal(string.Empty, picker.DisplayDetail);
            picker.SelectedModel = null;
            Assert.False(picker.HasSelection);
            Assert.Equal(string.Empty, picker.DisplayText);
            Assert.Equal(string.Empty, picker.DisplayDetail);
            Assert.Equal(4, changes);

            // 未加载时打开会在 Loaded 后自动弹出浮层
            picker.Open();
            Assert.True(picker.IsOpen);
            var window = Wpf.ShowOffscreen(picker, 340, 90);
            try
            {
                Wpf.DoEvents();
                Assert.NotNull(picker.Template);
                Assert.IsType<Border>(picker.Template!.FindName(ElModelPicker.PartBorder, picker));
                var toggle = Assert.IsType<Button>(picker.Template.FindName(ElModelPicker.PartToggle, picker));
                var placeholder = VisualDescendants<TextBlock>(picker).Single(t => t.Name == "PlaceholderText");
                var displayText = VisualDescendants<TextBlock>(picker).Single(t => t.Name == "DisplayTextBlock");
                var detailText = VisualDescendants<TextBlock>(picker).Single(t => t.Name == "DetailTextBlock");
                Assert.Equal(Visibility.Visible, placeholder.Visibility);
                Assert.Equal("选择模型", placeholder.Text);
                Assert.Equal(Visibility.Collapsed, detailText.Visibility);

                Assert.Equal(1, OverlayManager.GetOpenCount(window));
                var listBox = M4TestUtil.FindDescendant<ListBox>(window);
                Assert.NotNull(listBox);
                Assert.Equal(4, listBox!.Items.Count);

                listBox.SelectedItem = picker.Models[1];
                M4TestUtil.RaiseKey(listBox, Key.Enter);
                Wpf.DoEvents();
                Assert.Same(pro, picker.SelectedModel);
                Assert.Equal("ElPlus-Pro", picker.DisplayText);
                Assert.Equal("ElPlus · 128K · 推理增强", picker.DisplayDetail);
                Assert.Equal(Visibility.Collapsed, placeholder.Visibility);
                Assert.Equal("ElPlus-Pro", displayText.Text);
                Assert.Equal("ElPlus · 128K · 推理增强", detailText.Text);
                Assert.Equal(Visibility.Visible, detailText.Visibility);
                Assert.False(picker.IsOpen);
                Assert.Equal(0, OverlayManager.GetOpenCount(window));
                Assert.Equal(5, changes);

                // 点击触发按钮打开 / 再点关闭
                M4TestUtil.Click(toggle);
                Wpf.DoEvents();
                Assert.True(picker.IsOpen);
                Assert.Equal(1, OverlayManager.GetOpenCount(window));
                M4TestUtil.Click(toggle);
                Wpf.DoEvents();
                Assert.False(picker.IsOpen);
                Assert.Equal(0, OverlayManager.GetOpenCount(window));

                // Space 提交
                picker.Open();
                Wpf.DoEvents();
                Assert.Equal(1, OverlayManager.GetOpenCount(window));
                var listBox2 = M4TestUtil.FindDescendant<ListBox>(window);
                Assert.NotNull(listBox2);
                listBox2!.SelectedItem = picker.Models[2];
                M4TestUtil.RaiseKey(listBox2, Key.Space);
                Wpf.DoEvents();
                Assert.Same(deepseek, picker.SelectedModel);
                Assert.Equal("DeepSeek", picker.DisplayDetail);
                Assert.False(picker.IsOpen);
                Assert.Equal(0, OverlayManager.GetOpenCount(window));

                // Escape 关闭
                picker.Open();
                Wpf.DoEvents();
                Assert.Equal(1, OverlayManager.GetOpenCount(window));
                var listBox3 = M4TestUtil.FindDescendant<ListBox>(window);
                Assert.NotNull(listBox3);
                M4TestUtil.RaiseKey(listBox3!, Key.Escape);
                Wpf.DoEvents();
                Assert.False(picker.IsOpen);
                Assert.Equal(0, OverlayManager.GetOpenCount(window));

                // 移除选中模型会清空选择并通知
                picker.Models.Remove(deepseek);
                Wpf.DoEvents();
                Assert.Null(picker.SelectedModel);
                Assert.False(picker.HasSelection);
                Assert.Equal(Visibility.Visible, placeholder.Visibility);
                Assert.Equal(7, changes);

                // 清空集合时关闭已打开浮层
                picker.SelectedModel = local;
                picker.Open();
                Wpf.DoEvents();
                Assert.True(picker.IsOpen);
                Assert.Equal(1, OverlayManager.GetOpenCount(window));
                picker.Models.Clear();
                Wpf.DoEvents();
                Assert.False(picker.IsOpen);
                Assert.Equal(0, OverlayManager.GetOpenCount(window));
                Assert.False(picker.HasSelection);

                // 空集合无法打开
                picker.Open();
                Wpf.DoEvents();
                Assert.False(picker.IsOpen);
                Assert.Equal(0, OverlayManager.GetOpenCount(window));

                var border = Assert.IsType<Border>(picker.Template.FindName(ElModelPicker.PartBorder, picker));
                var light = ColorOf(border.Background);
                ElTheme.SetMode(ElThemeMode.Dark);
                Wpf.DoEvents();
                Assert.NotEqual(light, ColorOf(border.Background));
                Assert.Equal(ColorOf("ElBrushBgBase"), ColorOf(border.Background));
            }
            finally
            {
                picker.Close();
                window.Close();
                ElTheme.Apply(Application.Current!, ElThemeMode.Light, ElPalette.DefaultPrimary);
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void SuggestionChips_ClickCollapseAndTheme_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var chips = new ElSuggestionChips();
            Assert.Equal("试试这样问", chips.Header);
            Assert.Empty(chips.Items);
            var first = new ElSuggestionItem("总结这次变更", "按文件归纳");
            var second = new ElSuggestionItem("解释这段代码");
            var third = new ElSuggestionItem("生成单元测试", "覆盖边界");
            chips.Items.Add(first);
            chips.Items.Add(second);
            chips.Items.Add(third);

            var clicked = new List<ElSuggestionItem>();
            chips.ItemClicked += (_, e) => clicked.Add(e.Suggestion);
            var window = Wpf.ShowOffscreen(chips, 480, 220);
            try
            {
                Wpf.DoEvents();
                Assert.NotNull(chips.Template);
                Assert.IsType<Border>(chips.Template!.FindName(ElSuggestionChips.PartBorder, chips));
                var items = Assert.IsType<ItemsControl>(chips.Template.FindName(ElSuggestionChips.PartItems, chips));
                Assert.Equal(3, items.Items.Count);
                var header = VisualDescendants<TextBlock>(chips).Single(t => t.Name == "HeaderText");
                Assert.Equal("试试这样问", header.Text);
                Assert.Equal(Visibility.Visible, header.Visibility);

                var buttons = VisualDescendants<Button>(chips)
                    .Where(b => string.Equals(b.Tag as string, "suggestion"))
                    .OrderBy(b => b.DataContext is ElSuggestionItem item ? chips.Items.IndexOf(item) : -1)
                    .ToList();
                Assert.Equal(3, buttons.Count);
                Assert.Equal("总结这次变更", buttons[0].Content);
                Assert.Equal("按文件归纳", buttons[0].ToolTip);
                Assert.Null(buttons[1].ToolTip);
                Assert.Equal("解释这段代码", buttons[1].Content);
                Assert.Equal("生成单元测试", buttons[2].Content);
                Assert.All(buttons, b => Assert.True(b.IsVisible));

                M4TestUtil.Click(buttons[1]);
                Assert.Single(clicked);
                Assert.Same(second, clicked[0]);
                M4TestUtil.Click(buttons[2]);
                Assert.Equal(2, clicked.Count);
                Assert.Same(third, clicked[1]);

                chips.Header = "";
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, header.Visibility);
                chips.Header = null!;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, header.Visibility);
                chips.Header = "快捷指令";
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, header.Visibility);
                Assert.Equal("快捷指令", header.Text);

                chips.Items.Remove(second);
                Wpf.DoEvents();
                Assert.Equal(2, chips.Items.Count);
                Assert.Equal(2, VisualDescendants<Button>(chips).Count(b => string.Equals(b.Tag as string, "suggestion") && b.IsVisible));

                var light = ColorOf(buttons[0].Background);
                Assert.Equal(ColorOf("ElBrushFillLight"), light);
                ElTheme.SetMode(ElThemeMode.Dark);
                Wpf.DoEvents();
                Assert.NotEqual(light, ColorOf(buttons[0].Background));
                Assert.Equal(ColorOf("ElBrushFillLight"), ColorOf(buttons[0].Background));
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
    public void InlineAiToolbar_ClickCollapseAndTheme_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var toolbar = new ElInlineAiToolbar();
            Assert.Equal("AI", toolbar.Label);
            Assert.Empty(toolbar.Actions);
            var polish = new ElInlineAction("polish", "润色");
            var translate = new ElInlineAction("translate", "翻译");
            var explain = new ElInlineAction("explain", "解释");
            toolbar.Actions.Add(polish);
            toolbar.Actions.Add(translate);
            toolbar.Actions.Add(explain);

            var invoked = new List<ElInlineAction>();
            toolbar.ActionInvoked += (_, e) => invoked.Add(e.Action);
            var window = Wpf.ShowOffscreen(toolbar, 420, 100);
            try
            {
                Wpf.DoEvents();
                Assert.NotNull(toolbar.Template);
                Assert.IsType<Border>(toolbar.Template!.FindName(ElInlineAiToolbar.PartBorder, toolbar));
                var items = Assert.IsType<ItemsControl>(toolbar.Template.FindName(ElInlineAiToolbar.PartActions, toolbar));
                Assert.Equal(3, items.Items.Count);
                var badge = VisualDescendants<Border>(toolbar).Single(b => b.Name == "LabelBadge");
                Assert.Equal(Visibility.Visible, badge.Visibility);
                Assert.Contains(VisualDescendants<TextBlock>(badge), t => t.Text == "AI" && t.IsVisible);

                var buttons = VisualDescendants<Button>(toolbar)
                    .Where(b => string.Equals(b.Tag as string, "action"))
                    .OrderBy(b => b.DataContext is ElInlineAction action ? toolbar.Actions.IndexOf(action) : -1)
                    .ToList();
                Assert.Equal(3, buttons.Count);
                Assert.Equal("润色", buttons[0].Content);
                Assert.Equal("翻译", buttons[1].Content);
                Assert.Equal("解释", buttons[2].Content);
                Assert.All(buttons, b => Assert.True(b.IsVisible));

                M4TestUtil.Click(buttons[1]);
                Assert.Single(invoked);
                Assert.Same(translate, invoked[0]);
                M4TestUtil.Click(buttons[2]);
                Assert.Equal(2, invoked.Count);
                Assert.Same(explain, invoked[1]);

                toolbar.Label = "";
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, badge.Visibility);
                toolbar.Label = null!;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, badge.Visibility);
                toolbar.Label = "Copilot";
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, badge.Visibility);
                Assert.Contains(VisualDescendants<TextBlock>(badge), t => t.Text == "Copilot" && t.IsVisible);

                toolbar.Actions.Remove(translate);
                Wpf.DoEvents();
                Assert.Equal(2, toolbar.Actions.Count);
                Assert.Equal(2, VisualDescendants<Button>(toolbar).Count(b => string.Equals(b.Tag as string, "action") && b.IsVisible));

                var border = Assert.IsType<Border>(toolbar.Template.FindName(ElInlineAiToolbar.PartBorder, toolbar));
                var light = ColorOf(border.Background);
                Assert.Equal(ColorOf("ElBrushBgOverlay"), light);
                ElTheme.SetMode(ElThemeMode.Dark);
                Wpf.DoEvents();
                Assert.NotEqual(light, ColorOf(border.Background));
                Assert.Equal(ColorOf("ElBrushBgOverlay"), ColorOf(border.Background));
                Assert.Equal(ColorOf("ElBrushPrimaryLight9"), ColorOf(badge.Background));
            }
            finally
            {
                window.Close();
                ElTheme.Apply(Application.Current!, ElThemeMode.Light, ElPalette.DefaultPrimary);
                Wpf.DoEvents();
            }
        });
    }

    private static Color ColorOf(string tokenKey) =>
        ColorOf(Assert.IsType<SolidColorBrush>(Application.Current!.TryFindResource(tokenKey)));

    private static Color ColorOf(Brush brush) =>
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
