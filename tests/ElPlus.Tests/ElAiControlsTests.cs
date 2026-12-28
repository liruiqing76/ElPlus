using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace ElPlus.Tests;

/// <summary>AI 场景 M1：ElPromptComposer 与 ElReasoningTrace 的模板装载、行为、状态映射与主题切换测试。</summary>
public class ElAiControlsTests
{
    [Fact]
    public void Models_ShouldValidateAndNotify()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            Assert.Throws<ArgumentException>(() => new ElPromptAttachment("   "));
            var attachment = new ElPromptAttachment(" 设计稿.png ", " 1.2 MB ");
            Assert.Equal("设计稿.png", attachment.Name);
            Assert.Equal("1.2 MB", attachment.Detail);
            Assert.Null(new ElPromptAttachment("a.md").Detail);

            var step = new ElReasoningStep();
            Assert.Equal(string.Empty, step.Title);
            Assert.Equal(ElReasoningStepStatus.Pending, step.Status);
            var changed = new List<string>();
            ((INotifyPropertyChanged)step).PropertyChanged += (_, e) => changed.Add(e.PropertyName ?? string.Empty);
            step.Title = "检索";
            step.Status = ElReasoningStepStatus.Running;
            step.Detail = "读取上下文";
            step.DurationText = "0.4 秒";
            Assert.Contains(nameof(ElReasoningStep.Title), changed);
            Assert.Contains(nameof(ElReasoningStep.Status), changed);
            Assert.Contains(nameof(ElReasoningStep.Detail), changed);
            Assert.Contains(nameof(ElReasoningStep.DurationText), changed);
            var copy = new ElReasoningStep("生成", "说明", ElReasoningStepStatus.Success, "1.0 秒");
            Assert.Equal("生成", copy.Title);
            Assert.Equal(ElReasoningStepStatus.Success, copy.Status);
            Assert.Equal("1.0 秒", copy.DurationText);
        });
    }

    [Fact]
    public void PromptComposer_Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var composer = new ElPromptComposer();
            Assert.Equal(string.Empty, composer.Text);
            Assert.Equal(string.Empty, composer.Placeholder);
            Assert.Equal(string.Empty, composer.ModelName);
            Assert.Equal(string.Empty, composer.StatusText);
            Assert.False(composer.IsStreaming);
            Assert.True(composer.SubmitOnEnter);
            Assert.Equal("发送", composer.SendText);
            Assert.Equal("停止", composer.StopText);
            Assert.Equal("发送", composer.ActionText);
            Assert.False(composer.CanSubmit);
            Assert.False(composer.IsActionEnabled);
            Assert.Empty(composer.Attachments);
        });
    }

    [Fact]
    public void PromptComposer_TemplateAndSubmitFlow_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var composer = new ElPromptComposer
            {
                Placeholder = "描述任务",
                ModelName = "ElPlus-AI",
                StatusText = "就绪",
            };
            var sent = 0;
            var stopped = 0;
            var textChanges = 0;
            composer.SendRequested += (_, _) => sent++;
            composer.StopRequested += (_, _) => stopped++;
            composer.TextChanged += (_, _) => textChanges++;
            var window = Wpf.ShowOffscreen(composer, 520, 220);
            try
            {
                Assert.NotNull(composer.Template);
                var border = Assert.IsType<Border>(composer.Template!.FindName(ElPromptComposer.PartBorder, composer));
                var input = Assert.IsType<TextBox>(composer.Template.FindName(ElPromptComposer.PartInput, composer));
                var placeholder = Assert.IsType<TextBlock>(composer.Template.FindName(ElPromptComposer.PartPlaceholder, composer));
                var attachments = Assert.IsType<ItemsControl>(composer.Template.FindName(ElPromptComposer.PartAttachments, composer));
                var dot = Assert.IsType<System.Windows.Shapes.Ellipse>(composer.Template.FindName(ElPromptComposer.PartStatusDot, composer));
                var action = Assert.IsType<Button>(composer.Template.FindName(ElPromptComposer.PartActionButton, composer));
                Assert.NotNull(border);
                Assert.Equal("描述任务", placeholder.Text);
                Assert.Equal(Visibility.Visible, placeholder.Visibility);
                Assert.Equal(ColorOf("ElBrushBorder"), ColorOf(border.BorderBrush));

                // 空文本不能提交
                composer.Submit();
                Assert.Equal(0, sent);

                composer.Text = "帮我重构设置页";
                Wpf.DoEvents();
                Assert.Equal("帮我重构设置页", input.Text);
                Assert.Equal(1, textChanges);
                Assert.True(composer.CanSubmit);
                Assert.True(composer.IsActionEnabled);
                Assert.Equal(Visibility.Collapsed, placeholder.Visibility);

                // 按钮点击发送
                action.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Assert.Equal(1, sent);

                // Enter 提交语义（SubmitOnEnter 关闭时不提交）
                composer.SubmitOnEnter = false;
                composer.Submit();
                Assert.Equal(2, sent);
                composer.SubmitOnEnter = true;

                // 附件增删与空白校验
                var first = composer.AddAttachment("设计稿.png", "1.2 MB");
                Assert.NotNull(first);
                Wpf.DoEvents();
                Assert.Single(attachments.Items);
                Assert.Contains(VisualDescendants<TextBlock>(composer), block => block.Text == "设计稿.png");
                Assert.Null(composer.AddAttachment("   "));
                Assert.True(composer.RemoveAttachment(first));
                Assert.Empty(composer.Attachments);
                Assert.False(composer.RemoveAttachment(first));

                // 流式状态：按钮切换为停止并触发 StopRequested
                composer.IsStreaming = true;
                Wpf.DoEvents();
                Assert.False(composer.CanSubmit);
                Assert.True(composer.IsActionEnabled);
                Assert.Equal("停止", composer.ActionText);
                Assert.Equal("停止", action.Content);
                Assert.Equal(ColorOf("ElBrushPrimary"), ColorOf(dot.Fill));
                action.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Assert.Equal(1, stopped);

                composer.SendText = "提交";
                composer.StopText = "中止";
                composer.IsStreaming = false;
                Wpf.DoEvents();
                Assert.Equal("提交", composer.ActionText);
                composer.IsStreaming = true;
                Wpf.DoEvents();
                Assert.Equal("中止", composer.ActionText);
                composer.IsStreaming = false;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushTextPlaceholder"), ColorOf(dot.Fill));

                // Clear 清空文本与附件
                composer.AddAttachment("a.pdf");
                composer.Clear();
                Assert.Equal(string.Empty, composer.Text);
                Assert.Empty(composer.Attachments);
                Assert.False(composer.CanSubmit);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void PromptComposer_Colors_ShouldFollowThemeSwitch()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var app = Application.Current!;
            var composer = new ElPromptComposer { Text = "主题切换" };
            var window = Wpf.ShowOffscreen(composer, 520, 220);
            try
            {
                var border = Assert.IsType<Border>(composer.Template!.FindName(ElPromptComposer.PartBorder, composer));
                var light = ColorOf(border.Background);
                ElTheme.SetMode(ElThemeMode.Dark);
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushBgBase"), ColorOf(border.Background));
                Assert.NotEqual(light, ColorOf(border.Background));
            }
            finally
            {
                window.Close();
                ElTheme.Apply(app, ElThemeMode.Light, ElPalette.DefaultPrimary);
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ReasoningTrace_DefaultsAndToggle_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var trace = new ElReasoningTrace();
            Assert.Equal("思考过程", trace.Title);
            Assert.Equal(string.Empty, trace.Summary);
            Assert.False(trace.IsExpanded);
            Assert.False(trace.IsRunning);
            Assert.Empty(trace.Items);

            var expandedChanges = 0;
            trace.ExpandedChanged += (_, _) => expandedChanges++;
            var window = Wpf.ShowOffscreen(trace, 520, 260);
            try
            {
                Assert.NotNull(trace.Template);
                Assert.IsType<Border>(trace.Template!.FindName(ElReasoningTrace.PartBorder, trace));
                var toggle = Assert.IsType<ToggleButton>(trace.Template.FindName(ElReasoningTrace.PartHeaderToggle, trace));
                var body = Assert.IsType<Border>(trace.Template.FindName(ElReasoningTrace.PartBody, trace));
                var steps = Assert.IsType<ItemsControl>(trace.Template.FindName(ElReasoningTrace.PartSteps, trace));
                var runningDot = Assert.IsType<System.Windows.Shapes.Ellipse>(trace.Template.FindName("RunningDot", trace));
                Assert.Equal(Visibility.Collapsed, body.Visibility);
                Assert.Equal(Visibility.Collapsed, runningDot.Visibility);

                trace.IsExpanded = true;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, body.Visibility);
                Assert.Equal(1, expandedChanges);

                toggle.SetCurrentValue(ToggleButton.IsCheckedProperty, false);
                Wpf.DoEvents();
                Assert.False(trace.IsExpanded);
                Assert.Equal(Visibility.Collapsed, body.Visibility);
                Assert.Equal(2, expandedChanges);

                trace.IsRunning = true;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, runningDot.Visibility);
                Assert.Equal(ColorOf("ElBrushPrimary"), ColorOf(runningDot.Fill));

                trace.Items.Add(new ElReasoningStep("检索上下文", "读取令牌表", ElReasoningStepStatus.Success, "0.9 秒"));
                Wpf.DoEvents();
                Assert.Single(steps.Items);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ReasoningTrace_StepStatuses_ShouldMapToSemanticLabelsAndColors()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var trace = new ElReasoningTrace { IsExpanded = true, IsRunning = true, Summary = "共 5 步" };
            trace.Items.Add(new ElReasoningStep("解析意图", "识别目标", ElReasoningStepStatus.Success, "0.3 秒"));
            trace.Items.Add(new ElReasoningStep("生成方案", "输出改动", ElReasoningStepStatus.Running, "1.2 秒"));
            trace.Items.Add(new ElReasoningStep("外部检索", null, ElReasoningStepStatus.Skipped));
            trace.Items.Add(new ElReasoningStep("索引回退", "远程不可用", ElReasoningStepStatus.Error, "0.2 秒"));
            trace.Items.Add(new ElReasoningStep("收尾", "等待中", ElReasoningStepStatus.Pending));
            var window = Wpf.ShowOffscreen(trace, 560, 420);
            try
            {
                Wpf.DoEvents();
                var texts = VisualDescendants<TextBlock>(trace).Select(block => block.Text).ToList();
                Assert.Contains("已完成", texts);
                Assert.Contains("进行中", texts);
                Assert.Contains("已跳过", texts);
                Assert.Contains("失败", texts);
                Assert.Contains("待处理", texts);
                Assert.Contains("生成方案", texts);
                Assert.Contains("共 5 步", texts);

                // 模型属性变化应驱动模板刷新
                trace.Items[1].Status = ElReasoningStepStatus.Error;
                Wpf.DoEvents();
                var updated = VisualDescendants<TextBlock>(trace).Select(block => block.Text).ToList();
                Assert.Equal(2, updated.Count(text => text == "失败"));

                // 主题切换后渲染令牌仍随时间变化
                var app = Application.Current!;
                ElTheme.SetMode(ElThemeMode.Dark);
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushBgBase"), ColorOf(Assert.IsType<Border>(trace.Template!.FindName(ElReasoningTrace.PartBorder, trace)).Background));
                ElTheme.Apply(app, ElThemeMode.Light, ElPalette.DefaultPrimary);
                Wpf.DoEvents();
            }
            finally
            {
                window.Close();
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
