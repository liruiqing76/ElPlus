using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ElPlus.WinForms.Tests;

/// <summary>AI 场景 M1：ElPromptComposer 与 ElReasoningTrace 的 WinForms 行为、主题与渲染测试。</summary>
public class ElAiControlsTests
{
    private const uint WmLeftButtonDown = 0x0201;
    private const uint WmLeftButtonUp = 0x0202;

    [DllImport("user32.dll")]
    private static extern bool PostMessageW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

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

    [Fact]
    public void Models_ShouldValidateAndNotify()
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
    }

    [Fact]
    public void PromptComposer_Defaults_ShouldBeExpected()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                using var composer = new ElPromptComposer();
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
                Assert.Equal(AccessibleRole.Grouping, composer.AccessibleRole);
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void PromptComposer_ShouldSubmitManageAttachmentsAndRender()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var composer = new ElPromptComposer
                {
                    Placeholder = "描述任务",
                    ModelName = "ElPlus-AI",
                    StatusText = "就绪",
                    Size = new Size(520, 200),
                };
                var sent = 0;
                var stopped = 0;
                var textChanges = 0;
                composer.SendRequested += (_, _) => sent++;
                composer.StopRequested += (_, _) => stopped++;
                composer.TextChanged += (_, _) => textChanges++;
                using var form = WinFormsTestHost.ShowOffscreen(composer, 640, 360);
                try
                {
                    var input = Assert.IsAssignableFrom<TextBox>(Assert.Single(composer.Controls));
                    Assert.True(input.Multiline);
                    Assert.True(input.AcceptsReturn);
                    Assert.Equal("描述任务", ElTextBoxHelper.GetPlaceholder(input));
                    Assert.True(input.Bounds.Width > 0 && input.Bounds.Height > 0);
                    Assert.True(input.Bottom < composer.Height);
                    using (Snapshot(composer))
                    {
                    }

                    // 空文本不能提交
                    composer.Submit();
                    Assert.Equal(0, sent);

                    composer.Text = "帮我重构设置页";
                    Assert.Equal("帮我重构设置页", input.Text);
                    Assert.Equal(1, textChanges);
                    Assert.True(composer.CanSubmit);
                    Assert.True(composer.IsActionEnabled);
                    composer.Submit();
                    Assert.Equal(1, sent);

                    // 鼠标点击动作按钮
                    var actionRect = composer.ActionBounds;
                    ClickAt(composer, Point.Round(new PointF(actionRect.X + actionRect.Width / 2f, actionRect.Y + actionRect.Height / 2f)));
                    Assert.Equal(2, sent);

                    // 附件增删与空白校验
                    var first = composer.AddAttachment("设计稿.png", "1.2 MB");
                    Assert.NotNull(first);
                    Assert.Null(composer.AddAttachment("   "));
                    Assert.Single(composer.Attachments);
                    using (Snapshot(composer))
                    {
                    }

                    Assert.True(composer.RemoveAttachment(first));
                    Assert.Empty(composer.Attachments);
                    Assert.False(composer.RemoveAttachment(first));

                    // 流式状态：按钮切换为停止并触发 StopRequested
                    composer.IsStreaming = true;
                    Assert.False(composer.CanSubmit);
                    Assert.True(composer.IsActionEnabled);
                    Assert.Equal("停止", composer.ActionText);
                    composer.Submit();
                    Assert.Equal(1, stopped);

                    composer.SendText = "提交";
                    composer.StopText = "中止";
                    Assert.Equal("中止", composer.ActionText);
                    composer.IsStreaming = false;
                    Assert.Equal("提交", composer.ActionText);

                    // Clear 清空文本与附件
                    composer.AddAttachment("a.pdf");
                    composer.Clear();
                    Assert.Equal(string.Empty, composer.Text);
                    Assert.Empty(composer.Attachments);
                    Assert.False(composer.CanSubmit);
                }
                finally
                {
                    form.Close();
                    form.Dispose();
                }
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void PromptComposer_ShouldSwitchThemeColors()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var composer = new ElPromptComposer { Size = new Size(420, 180) };
                using (var form = WinFormsTestHost.ShowOffscreen(composer, 640, 360))
                {
                    try
                    {
                        var light = RenderPixel(composer, composer.Width / 2, 6);
                        ElWinThemeManager.Apply("Dark");
                        var dark = RenderPixel(composer, composer.Width / 2, 6);
                        Assert.NotEqual(light, dark);
                        Assert.Equal(ElWinThemeManager.Current.Color("BgBase"), dark);
                    }
                    finally
                    {
                        form.Close();
                        form.Dispose();
                    }
                }
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void ReasoningTrace_DefaultsExpandAndRender_ShouldWork()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var trace = new ElReasoningTrace();
                Assert.Equal("思考过程", trace.Title);
                Assert.Equal(string.Empty, trace.Summary);
                Assert.False(trace.IsExpanded);
                Assert.False(trace.IsRunning);
                Assert.Empty(trace.Items);
                Assert.Equal(AccessibleRole.Grouping, trace.AccessibleRole);

                var expandedChanges = 0;
                trace.ExpandedChanged += (_, _) => expandedChanges++;
                using var form = WinFormsTestHost.ShowOffscreen(trace, 640, 360);
                try
                {
                    var collapsedHeight = trace.Height;
                    using (Snapshot(trace))
                    {
                    }

                    trace.Items.Add(new ElReasoningStep("检索上下文", "读取令牌表", ElReasoningStepStatus.Success, "0.9 秒"));
                    trace.Items.Add(new ElReasoningStep("生成方案", "输出改动", ElReasoningStepStatus.Running, "1.2 秒"));
                    trace.Items.Add(new ElReasoningStep("外部检索", null, ElReasoningStepStatus.Skipped));
                    Assert.Equal(collapsedHeight, trace.Height);

                    trace.IsExpanded = true;
                    Assert.Equal(1, expandedChanges);
                    Assert.True(trace.Height > collapsedHeight);
                    var expandedHeight = trace.Height;
                    using (Snapshot(trace))
                    {
                    }

                    // 步骤属性变化驱动重算
                    trace.Items[0].Detail = "第一行\n第二行\n第三行";
                    Assert.True(trace.Height >= expandedHeight);

                    // 键盘 Space / Enter 切换展开
                    trace.Focus();
                    WinFormsTestHost.SendKey(trace, Keys.Enter);
                    Assert.False(trace.IsExpanded);
                    Assert.Equal(2, expandedChanges);
                    Assert.Equal(collapsedHeight, trace.Height);
                    WinFormsTestHost.SendKey(trace, Keys.Enter);
                    Assert.True(trace.IsExpanded);
                    Assert.Equal(3, expandedChanges);

                    // 点击头部切换展开
                    ClickAt(trace, new Point(60, 16));
                    Assert.False(trace.IsExpanded);

                    // 运行指示与主题切换后仍可渲染
                    trace.IsRunning = true;
                    using (Snapshot(trace))
                    {
                    }

                    ElWinThemeManager.Apply("Dark");
                    using (Snapshot(trace))
                    {
                    }

                    Assert.True(trace.Height > 0);
                }
                finally
                {
                    form.Close();
                    form.Dispose();
                    trace.Dispose();
                }
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void ReasoningTrace_StepStatuses_ShouldMapToSemanticLabelsAndColors()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var trace = new ElReasoningTrace { Width = 520 };
                var theme = ElWinThemeManager.Current;
                Assert.Equal(("进行中", theme.Color("Primary"), false), ElReasoningTrace.GetStatusVisual(theme, ElReasoningStepStatus.Running));
                Assert.Equal(("已完成", theme.Color("Success"), false), ElReasoningTrace.GetStatusVisual(theme, ElReasoningStepStatus.Success));
                Assert.Equal(("失败", theme.Color("Danger"), false), ElReasoningTrace.GetStatusVisual(theme, ElReasoningStepStatus.Error));
                Assert.Equal(("已跳过", theme.Color("Info"), false), ElReasoningTrace.GetStatusVisual(theme, ElReasoningStepStatus.Skipped));
                Assert.Equal(("待处理", theme.Color("TextPlaceholder"), true), ElReasoningTrace.GetStatusVisual(theme, ElReasoningStepStatus.Pending));

                trace.IsExpanded = true;
                trace.Items.Add(new ElReasoningStep("解析意图", "识别目标", ElReasoningStepStatus.Success, "0.3 秒"));
                trace.Items.Add(new ElReasoningStep("生成方案", "输出改动", ElReasoningStepStatus.Running, "1.2 秒"));
                trace.Items.Add(new ElReasoningStep("外部检索", null, ElReasoningStepStatus.Skipped));
                using var form = WinFormsTestHost.ShowOffscreen(trace, 640, 360);
                try
                {
                    using (Snapshot(trace))
                    {
                    }

                    Assert.True(trace.Height > 100);
                    trace.Items[0].Detail = null;
                    trace.Items[0].DurationText = "0.4 秒";
                    using (Snapshot(trace))
                    {
                    }
                }
                finally
                {
                    form.Close();
                    form.Dispose();
                }
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    private static Color RenderPixel(Control control, int x, int y)
    {
        using var bitmap = Snapshot(control);
        return bitmap.GetPixel(Math.Max(0, Math.Min(x, bitmap.Width - 1)), Math.Max(0, Math.Min(y, bitmap.Height - 1)));
    }
}
