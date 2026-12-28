using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ElPlus.WinForms.Tests;

/// <summary>AI 场景 M2：ElChatStream / ElToolCallCard / ElDiffView / ElCitationList 的 WinForms 行为、渲染与主题测试。</summary>
public class ElAiM2ControlsTests
{
    private const uint WmLeftButtonDown = 0x0201;
    private const uint WmLeftButtonUp = 0x0202;

    [DllImport("user32.dll")]
    private static extern bool PostMessageW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [Fact]
    public void Models_ShouldValidateAndNotify()
    {
        var message = new ElChatStreamMessage();
        Assert.Equal(string.Empty, message.Text);
        Assert.Equal(string.Empty, message.Author);
        Assert.False(message.IsUser);
        Assert.False(message.IsStreaming);
        Assert.False(message.IsError);
        Assert.Null(message.ErrorText);
        Assert.Equal(string.Empty, message.DisplayText);

        var changed = new List<string>();
        ((INotifyPropertyChanged)message).PropertyChanged += (_, e) => changed.Add(e.PropertyName ?? string.Empty);
        message.Text = "你好";
        message.IsStreaming = true;
        Assert.Equal("你好▍", message.DisplayText);
        Assert.Contains(nameof(ElChatStreamMessage.Text), changed);
        Assert.Contains(nameof(ElChatStreamMessage.DisplayText), changed);
        message.IsStreaming = false;
        Assert.Equal("你好", message.DisplayText);
        message.Author = "AI";
        message.IsUser = true;
        message.IsError = true;
        message.ErrorText = "超时";
        Assert.Contains(nameof(ElChatStreamMessage.IsStreaming), changed);
        Assert.Contains(nameof(ElChatStreamMessage.Author), changed);
        Assert.Contains(nameof(ElChatStreamMessage.IsUser), changed);
        Assert.Contains(nameof(ElChatStreamMessage.IsError), changed);
        Assert.Contains(nameof(ElChatStreamMessage.ErrorText), changed);

        var preset = new ElChatStreamMessage("正文", isUser: true, author: "你");
        Assert.Equal("正文", preset.Text);
        Assert.True(preset.IsUser);
        Assert.Equal("你", preset.Author);

        var call = new ElToolCall();
        Assert.Equal(string.Empty, call.Name);
        Assert.Equal(string.Empty, call.Summary);
        Assert.Equal(string.Empty, call.Arguments);
        Assert.Null(call.Result);
        Assert.Equal(ElToolCallStatus.Pending, call.Status);
        Assert.Null(call.DurationText);
        Assert.False(call.IsExpanded);
        var callChanged = new List<string>();
        ((INotifyPropertyChanged)call).PropertyChanged += (_, e) => callChanged.Add(e.PropertyName ?? string.Empty);
        call.Name = "search";
        call.Arguments = "{}";
        call.Status = ElToolCallStatus.Running;
        call.DurationText = "0.5 秒";
        call.Result = "ok";
        call.IsExpanded = true;
        call.Summary = "检索";
        Assert.Contains(nameof(ElToolCall.Name), callChanged);
        Assert.Contains(nameof(ElToolCall.Arguments), callChanged);
        Assert.Contains(nameof(ElToolCall.Status), callChanged);
        Assert.Contains(nameof(ElToolCall.DurationText), callChanged);
        Assert.Contains(nameof(ElToolCall.Result), callChanged);
        Assert.Contains(nameof(ElToolCall.IsExpanded), callChanged);
        Assert.Contains(nameof(ElToolCall.Summary), callChanged);
        var presetCall = new ElToolCall("run", "{\"x\":1}", ElToolCallStatus.Success, "1.2 秒", "执行");
        Assert.Equal("run", presetCall.Name);
        Assert.Equal("{\"x\":1}", presetCall.Arguments);
        Assert.Equal(ElToolCallStatus.Success, presetCall.Status);
        Assert.Equal("1.2 秒", presetCall.DurationText);
        Assert.Equal("执行", presetCall.Summary);

        var block = new ElDiffBlock();
        Assert.Equal(string.Empty, block.Title);
        Assert.Equal(ElDiffDecision.Pending, block.Decision);
        Assert.Empty(block.Lines);
        Assert.Equal("+0 -0", block.Summary);
        var blockChanged = new List<string>();
        ((INotifyPropertyChanged)block).PropertyChanged += (_, e) => blockChanged.Add(e.PropertyName ?? string.Empty);
        block.Title = "a.cs";
        block.Decision = ElDiffDecision.Accepted;
        block.Lines.Add(new ElDiffLine(ElDiffLineKind.Context, "ctx"));
        block.Lines.Add(new ElDiffLine(ElDiffLineKind.Added, "new1"));
        block.Lines.Add(new ElDiffLine(ElDiffLineKind.Added, "new2"));
        block.Lines.Add(new ElDiffLine(ElDiffLineKind.Removed, "old"));
        Assert.Equal(2, block.AddedCount);
        Assert.Equal(1, block.RemovedCount);
        Assert.Equal("+2 -1", block.Summary);
        Assert.Contains(nameof(ElDiffBlock.Title), blockChanged);
        Assert.Contains(nameof(ElDiffBlock.Decision), blockChanged);
        Assert.Contains(nameof(ElDiffBlock.AddedCount), blockChanged);
        Assert.Contains(nameof(ElDiffBlock.RemovedCount), blockChanged);
        Assert.Contains(nameof(ElDiffBlock.Summary), blockChanged);

        var citation = new ElCitationItem(1, " 标题 ", " example.com ", " 摘要 ", " https://example.com ");
        Assert.Equal(1, citation.Index);
        Assert.Equal("标题", citation.Title);
        Assert.Equal("example.com", citation.Domain);
        Assert.Equal("摘要", citation.Snippet);
        Assert.Equal("https://example.com", citation.Url);
        var minimal = new ElCitationItem(2, "仅标题", "  ", "", "  ");
        Assert.Null(minimal.Domain);
        Assert.Null(minimal.Snippet);
        Assert.Null(minimal.Url);
        Assert.Throws<ArgumentOutOfRangeException>(() => new ElCitationItem(0, "标题"));
        Assert.Throws<ArgumentException>(() => new ElCitationItem(1, "   "));

        Assert.Throws<ArgumentNullException>(() => new ElChatRetryEventArgs(null!));
        Assert.Throws<ArgumentNullException>(() => new ElDiffDecisionEventArgs(null!, ElDiffDecision.Accepted));
        Assert.Throws<ArgumentNullException>(() => new ElCitationEventArgs(null!));
    }

    [Fact]
    public void ChatStream_AutoFollowScrollClickAndTheme_ShouldWork()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                using var chat = new ElChatStream { Size = new Size(380, 150) };
                Assert.True(chat.AutoFollow);
                Assert.Empty(chat.Messages);
                Assert.Equal(AccessibleRole.List, chat.AccessibleRole);

                for (var i = 0; i < 5; i++)
                {
                    chat.Messages.Add(new ElChatStreamMessage(
                        $"第 {i + 1} 段较长的流式回答，用于让消息列表超出可视高度并验证自动跟随滚动。",
                        author: "ElPlus-AI"));
                }

                var failed = new ElChatStreamMessage("调用模型网关超时。", author: "ElPlus-AI")
                {
                    IsError = true,
                    ErrorText = "错误 504 · 网关超时",
                };
                chat.Messages.Add(failed);
                var retried = new List<ElChatStreamMessage>();
                chat.RetryRequested += (_, e) => retried.Add(e.Message);

                using var form = WinFormsTestHost.ShowOffscreen(chat, 640, 360);
                try
                {
                    Assert.True(chat.MaxScrollOffset > 0);
                    Assert.Equal(chat.MaxScrollOffset, chat.ScrollOffset);
                    using (Snapshot(chat))
                    {
                    }

                    var retryBounds = chat.GetRetryBounds(failed);
                    Assert.False(retryBounds.IsEmpty);
                    Assert.True(retryBounds.Top >= 0f && retryBounds.Bottom <= chat.Height);
                    ClickAt(chat, Point.Round(new PointF(retryBounds.X + retryBounds.Width / 2f, retryBounds.Y + retryBounds.Height / 2f)));
                    Assert.Single(retried);
                    Assert.Same(failed, retried[0]);

                    // 关闭自动跟随后追加消息不改变当前滚动位置，ScrollToEnd 可手动回到底部
                    chat.AutoFollow = false;
                    var before = chat.ScrollOffset;
                    chat.Messages.Add(new ElChatStreamMessage("追加消息", author: "ElPlus-AI"));
                    Assert.Equal(before, chat.ScrollOffset);
                    chat.ScrollToEnd();
                    Assert.True(chat.ScrollOffset > before);
                    Assert.Equal(chat.MaxScrollOffset, chat.ScrollOffset);

                    // 重新开启自动跟随立即回到底部
                    var afterEnd = chat.ScrollOffset;
                    chat.Messages.Add(new ElChatStreamMessage("继续追加", author: "ElPlus-AI"));
                    Assert.Equal(afterEnd, chat.ScrollOffset);
                    Assert.True(chat.MaxScrollOffset > afterEnd);
                    chat.AutoFollow = true;
                    Assert.Equal(chat.MaxScrollOffset, chat.ScrollOffset);

                    // 流式光标与失败消息属性变化可驱动重绘
                    failed.IsError = false;
                    failed.IsStreaming = true;
                    failed.Text = "正在重试…";
                    WinFormsTestHost.DoEvents();
                    using (Snapshot(chat))
                    {
                    }

                    Assert.Equal(chat.MaxScrollOffset, chat.ScrollOffset);
                }
                finally
                {
                    form.Close();
                    form.Dispose();
                }

                // 空消息主题色
                using var empty = new ElChatStream { Size = new Size(360, 160) };
                using var form2 = WinFormsTestHost.ShowOffscreen(empty, 640, 360);
                try
                {
                    var light = RenderPixel(empty, 20, 20);
                    Assert.Equal(ElWinThemeManager.Current.Color("BgBase"), light);
                    ElWinThemeManager.Apply("Dark");
                    var dark = RenderPixel(empty, 20, 20);
                    Assert.NotEqual(light, dark);
                    Assert.Equal(ElWinThemeManager.Current.Color("BgBase"), dark);
                }
                finally
                {
                    form2.Close();
                    form2.Dispose();
                }
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void ToolCallCard_ExpandByClickStatusVisualAndTheme_ShouldWork()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                using var card = new ElToolCallCard { Width = 420 };
                Assert.Empty(card.Items);
                Assert.Equal(AccessibleRole.Grouping, card.AccessibleRole);
                var theme = ElWinThemeManager.Current;
                Assert.Equal(("调用中", theme.Color("Primary")), ElToolCallCard.GetStatusVisual(theme, ElToolCallStatus.Running));
                Assert.Equal(("成功", theme.Color("Success")), ElToolCallCard.GetStatusVisual(theme, ElToolCallStatus.Success));
                Assert.Equal(("失败", theme.Color("Danger")), ElToolCallCard.GetStatusVisual(theme, ElToolCallStatus.Error));
                Assert.Equal(("待调用", theme.Color("TextPlaceholder")), ElToolCallCard.GetStatusVisual(theme, ElToolCallStatus.Pending));
                Assert.True(card.GetHeaderBounds(0).IsEmpty);

                var first = new ElToolCall("search_code", "{\"query\":\"token\"}", ElToolCallStatus.Success, "0.8 秒", "检索令牌")
                {
                    Result = "找到 8 条匹配",
                    IsExpanded = true,
                };
                var second = new ElToolCall("run_build", "{\"command\":\"dotnet test\"}", ElToolCallStatus.Running, "2.1 秒", "执行测试");
                card.Items.Add(first);
                card.Items.Add(second);

                using var form = WinFormsTestHost.ShowOffscreen(card, 640, 480);
                try
                {
                    var expandedHeight = card.Height;
                    Assert.True(expandedHeight > 80);
                    using (var lightBitmap = Snapshot(card))
                    {
                        Assert.True(HasColor(lightBitmap, theme.Color("BgBase")));
                    }

                    var firstHeader = card.GetHeaderBounds(0);
                    Assert.False(firstHeader.IsEmpty);
                    var secondHeader = card.GetHeaderBounds(1);
                    Assert.False(secondHeader.IsEmpty);
                    Assert.True(secondHeader.Top > firstHeader.Top);

                    // 真实鼠标点击头部折叠 / 展开
                    ClickAt(card, Point.Round(new PointF(firstHeader.X + firstHeader.Width / 2f, firstHeader.Y + firstHeader.Height / 2f)));
                    Assert.False(first.IsExpanded);
                    var collapsedHeight = card.Height;
                    Assert.True(collapsedHeight < expandedHeight);
                    using (Snapshot(card))
                    {
                    }

                    ClickAt(card, Point.Round(new PointF(firstHeader.X + firstHeader.Width / 2f, firstHeader.Y + firstHeader.Height / 2f)));
                    Assert.True(first.IsExpanded);
                    Assert.Equal(expandedHeight, card.Height);

                    // 第二项展开、状态变化与失败渲染
                    var secondHeader2 = card.GetHeaderBounds(1);
                    ClickAt(card, Point.Round(new PointF(secondHeader2.X + secondHeader2.Width / 2f, secondHeader2.Y + secondHeader2.Height / 2f)));
                    Assert.True(second.IsExpanded);
                    Assert.True(card.Height > expandedHeight);

                    first.Status = ElToolCallStatus.Error;
                    second.Status = ElToolCallStatus.Pending;
                    second.DurationText = null;
                    WinFormsTestHost.DoEvents();
                    using (Snapshot(card))
                    {
                    }

                    ElWinThemeManager.Apply("Dark");
                    var darkPixel = RenderPixel(card, 7, 12);
                    Assert.Equal(ElWinThemeManager.Current.Color("BgBase"), darkPixel);
                    using (Snapshot(card))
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

    [Fact]
    public void DiffView_AcceptRejectByClickAndTheme_ShouldWork()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                using var view = new ElDiffView { Width = 420 };
                Assert.Empty(view.Blocks);
                Assert.Equal(AccessibleRole.Grouping, view.AccessibleRole);
                Assert.Throws<ArgumentNullException>(() => view.Accept(null!));
                Assert.Throws<ArgumentNullException>(() => view.Reject(null!));
                var theme = ElWinThemeManager.Current;
                Assert.Equal(("待审核", theme.Color("TextSecondary")), ElDiffView.GetDecisionVisual(theme, ElDiffDecision.Pending));
                Assert.Equal(("已接受", theme.Color("Success")), ElDiffView.GetDecisionVisual(theme, ElDiffDecision.Accepted));
                Assert.Equal(("已拒绝", theme.Color("Danger")), ElDiffView.GetDecisionVisual(theme, ElDiffDecision.Rejected));

                var block = new ElDiffBlock("ElComponentTokens.cs", new[]
                {
                    new ElDiffLine(ElDiffLineKind.Context, "// M2"),
                    new ElDiffLine(ElDiffLineKind.Removed, "old"),
                    new ElDiffLine(ElDiffLineKind.Added, "new1"),
                    new ElDiffLine(ElDiffLineKind.Added, "new2"),
                });
                var outside = new ElDiffBlock("outside.cs");
                Assert.False(view.Accept(outside));
                var events = new List<ElDiffDecisionEventArgs>();
                view.DecisionChanged += (_, e) => events.Add(e);
                view.Blocks.Add(block);

                using var form = WinFormsTestHost.ShowOffscreen(view, 640, 460);
                try
                {
                    Assert.True(view.Height > 100);
                    Assert.True(view.GetAcceptBounds(outside).IsEmpty);
                    Assert.True(view.GetRejectBounds(outside).IsEmpty);
                    using (var lightBitmap = Snapshot(view))
                    {
                        Assert.True(HasColor(lightBitmap, theme.Color("SuccessLight9")));
                        Assert.True(HasColor(lightBitmap, theme.Color("DangerLight9")));
                    }

                    // 真实鼠标点击“接受”按钮
                    var accept = view.GetAcceptBounds(block);
                    var reject = view.GetRejectBounds(block);
                    Assert.False(accept.IsEmpty);
                    Assert.False(reject.IsEmpty);
                    Assert.True(accept.Right <= reject.Left);
                    ClickAt(view, Point.Round(new PointF(accept.X + accept.Width / 2f, accept.Y + accept.Height / 2f)));
                    Assert.Equal(ElDiffDecision.Accepted, block.Decision);
                    Assert.Single(events);
                    Assert.Same(block, events[0].Block);
                    Assert.Equal(ElDiffDecision.Accepted, events[0].Decision);
                    Assert.False(view.Accept(block));

                    // 已接受的按钮禁用，再次点击不重复触发
                    ClickAt(view, Point.Round(new PointF(accept.X + accept.Width / 2f, accept.Y + accept.Height / 2f)));
                    Assert.Single(events);
                    using (Snapshot(view))
                    {
                    }

                    // 真实鼠标点击“拒绝”按钮
                    ClickAt(view, Point.Round(new PointF(reject.X + reject.Width / 2f, reject.Y + reject.Height / 2f)));
                    Assert.Equal(ElDiffDecision.Rejected, block.Decision);
                    Assert.Equal(2, events.Count);
                    Assert.Equal(ElDiffDecision.Rejected, events[1].Decision);
                    Assert.False(view.Reject(block));

                    // 方法调用与动态行
                    Assert.True(view.Accept(block));
                    Assert.Equal(3, events.Count);
                    block.Decision = ElDiffDecision.Pending;
                    block.Lines.Add(new ElDiffLine(ElDiffLineKind.Added, "new3"));
                    WinFormsTestHost.DoEvents();
                    using (Snapshot(view))
                    {
                    }

                    ElWinThemeManager.Apply("Dark");
                    using (var darkBitmap = Snapshot(view))
                    {
                        Assert.True(HasColor(darkBitmap, ElWinThemeManager.Current.Color("SuccessLight9")));
                        Assert.True(HasColor(darkBitmap, ElWinThemeManager.Current.Color("DangerLight9")));
                        Assert.False(HasColor(darkBitmap, theme.Color("SuccessLight9")));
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

    [Fact]
    public void CitationList_ClickKeyboardAndTheme_ShouldWork()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                using var list = new ElCitationList { Width = 420 };
                Assert.Empty(list.Items);
                Assert.Equal(AccessibleRole.List, list.AccessibleRole);
                Assert.True(list.TabStop);
                Assert.True(list.GetItemBounds(0).IsEmpty);

                var first = new ElCitationItem(1, "Element Plus · Tokens", "element-plus.org", "令牌三级结构");
                var second = new ElCitationItem(2, "仅标题来源");
                var third = new ElCitationItem(3, "W3C · ARIA", "w3.org", "可访问性建议");
                list.Items.Add(first);
                list.Items.Add(second);
                list.Items.Add(third);
                var clicked = new List<ElCitationItem>();
                list.ItemClicked += (_, e) => clicked.Add(e.Citation);

                using var form = WinFormsTestHost.ShowOffscreen(list, 640, 420);
                try
                {
                    Assert.True(list.Height > 100);
                    var firstBounds = list.GetItemBounds(0);
                    var secondBounds = list.GetItemBounds(1);
                    var thirdBounds = list.GetItemBounds(2);
                    Assert.False(firstBounds.IsEmpty);
                    Assert.True(secondBounds.Top >= firstBounds.Bottom);
                    Assert.True(thirdBounds.Top >= secondBounds.Bottom);
                    Assert.True(list.GetItemBounds(3).IsEmpty);
                    using (var lightBitmap = Snapshot(list))
                    {
                        Assert.True(HasColor(lightBitmap, ElWinThemeManager.Current.Color("PrimaryLight9")));
                    }

                    ClickAt(list, Point.Round(new PointF(secondBounds.X + secondBounds.Width / 2f, secondBounds.Y + secondBounds.Height / 2f)));
                    Assert.Single(clicked);
                    Assert.Same(second, clicked[0]);

                    // 键盘 Down / Up / Enter / Space 激活条目
                    list.Focus();
                    WinFormsTestHost.SendKey(list, Keys.Down);
                    WinFormsTestHost.SendKey(list, Keys.Enter);
                    Assert.Equal(2, clicked.Count);
                    Assert.Same(third, clicked[1]);
                    WinFormsTestHost.SendKey(list, Keys.Up);
                    WinFormsTestHost.SendKey(list, Keys.Space);
                    Assert.Equal(3, clicked.Count);
                    Assert.Same(second, clicked[2]);

                    // 动态增删条目
                    var height = list.Height;
                    list.Items.Remove(second);
                    Assert.True(list.Height < height);
                    list.Items.Add(new ElCitationItem(4, "补充来源", "example.com"));
                    Assert.True(list.Height > 0);

                    ElWinThemeManager.Apply("Dark");
                    using (var darkBitmap = Snapshot(list))
                    {
                        Assert.True(HasColor(darkBitmap, ElWinThemeManager.Current.Color("PrimaryLight9")));
                    }

                    list.Enabled = false;
                    using (Snapshot(list))
                    {
                    }

                    Assert.Equal(3, clicked.Count);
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

    private static Color RenderPixel(Control control, int x, int y)
    {
        using var bitmap = Snapshot(control);
        return bitmap.GetPixel(Math.Max(0, Math.Min(x, bitmap.Width - 1)), Math.Max(0, Math.Min(y, bitmap.Height - 1)));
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
