using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace ElPlus.Tests;

/// <summary>AI 场景 M2：ElChatStream / ElToolCallCard / ElDiffView / ElCitationList 的模型、模板、交互与主题测试。</summary>
public class ElAiM2ControlsTests
{
    [Fact]
    public void Models_ShouldValidateAndNotify()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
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
        });
    }

    [Fact]
    public void ChatStream_DefaultsTemplateBubblesAndRetry_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var stream = new ElChatStream();
            Assert.True(stream.AutoFollow);
            Assert.Empty(stream.Messages);

            var user = new ElChatStreamMessage("整理 M2 令牌", isUser: true, author: "你");
            var assistant = new ElChatStreamMessage("正在生成回答…", author: "ElPlus-AI") { IsStreaming = true };
            var failed = new ElChatStreamMessage("调用失败", author: "ElPlus-AI")
            {
                IsError = true,
                ErrorText = "错误 504 · 网关超时",
            };
            stream.Messages.Add(user);
            stream.Messages.Add(assistant);
            stream.Messages.Add(failed);

            var retried = new List<ElChatStreamMessage>();
            stream.RetryRequested += (_, e) => retried.Add(e.Message);
            var window = Wpf.ShowOffscreen(stream, 460, 320);
            try
            {
                Assert.NotNull(stream.Template);
                Assert.IsType<Border>(stream.Template!.FindName(ElChatStream.PartBorder, stream));
                Assert.IsType<ScrollViewer>(stream.Template.FindName(ElChatStream.PartScrollViewer, stream));
                var items = Assert.IsType<ItemsControl>(stream.Template.FindName(ElChatStream.PartMessages, stream));
                Assert.Equal(3, items.Items.Count);

                Assert.Contains(VisualDescendants<TextBlock>(stream), block => block.Text == "正在生成回答…▍");
                assistant.IsStreaming = false;
                assistant.Text = "生成完成";
                Wpf.DoEvents();
                Assert.Contains(VisualDescendants<TextBlock>(stream), block => block.Text == "生成完成");
                Assert.DoesNotContain(VisualDescendants<TextBlock>(stream), block => block.Text == "生成完成▍");

                var userBubble = VisualDescendants<Border>(stream).Single(border => ReferenceEquals(border.DataContext, user) && border.Name == "MessageBubble");
                var assistantBubble = VisualDescendants<Border>(stream).Single(border => ReferenceEquals(border.DataContext, assistant) && border.Name == "MessageBubble");
                var failedBubble = VisualDescendants<Border>(stream).Single(border => ReferenceEquals(border.DataContext, failed) && border.Name == "MessageBubble");
                Assert.Equal(HorizontalAlignment.Right, userBubble.HorizontalAlignment);
                Assert.Equal(HorizontalAlignment.Left, assistantBubble.HorizontalAlignment);
                Assert.Equal(ColorOf("ElBrushPrimary"), ColorOf(userBubble.Background));
                Assert.Equal(ColorOf("ElBrushFillLight"), ColorOf(assistantBubble.Background));
                Assert.Equal(ColorOf("ElBrushDangerLight9"), ColorOf(failedBubble.Background));
                Assert.Equal(ColorOf("ElBrushDangerLight3"), ColorOf(failedBubble.BorderBrush));

                var retry = VisualDescendants<Button>(stream).Single(button => string.Equals(button.Tag as string, "retry") && button.IsVisible);
                Assert.Same(failed, retry.DataContext);
                Assert.True(retry.IsVisible);
                retry.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Assert.Single(retried);
                Assert.Same(failed, retried[0]);

                stream.AutoFollow = false;
                Assert.False(stream.AutoFollow);
                stream.ScrollToEnd();
                stream.AutoFollow = true;
                Wpf.DoEvents();
                Assert.True(stream.AutoFollow);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ChatStream_Colors_ShouldFollowThemeSwitch()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var stream = new ElChatStream();
            stream.Messages.Add(new ElChatStreamMessage("你好", isUser: true, author: "你"));
            var window = Wpf.ShowOffscreen(stream, 420, 240);
            try
            {
                var border = Assert.IsType<Border>(stream.Template!.FindName(ElChatStream.PartBorder, stream));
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
    public void ToolCallCard_ExpansionAndStatusMapping_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var card = new ElToolCallCard();
            Assert.Empty(card.Items);
            var first = new ElToolCall("search_code", "{\"query\":\"token\"}", ElToolCallStatus.Success, "0.8 秒", "检索令牌")
            {
                Result = "找到 8 条匹配",
                IsExpanded = true,
            };
            var second = new ElToolCall("run_build", "{\"command\":\"dotnet test\"}", ElToolCallStatus.Running, "2.1 秒", "执行测试");
            card.Items.Add(first);
            card.Items.Add(second);

            var window = Wpf.ShowOffscreen(card, 460, 340);
            try
            {
                Assert.NotNull(card.Template);
                Assert.IsType<Border>(card.Template!.FindName(ElToolCallCard.PartBorder, card));
                var items = Assert.IsType<ItemsControl>(card.Template.FindName(ElToolCallCard.PartItems, card));
                Assert.Equal(2, items.Items.Count);

                var toggles = VisualDescendants<ToggleButton>(card).ToList();
                Assert.Equal(2, toggles.Count);
                Assert.True(toggles[0].IsChecked);
                Assert.False(toggles[1].IsChecked);
                Assert.Contains(VisualDescendants<TextBlock>(card), block => block.Text == "search_code" && block.IsVisible);
                Assert.Contains(VisualDescendants<TextBlock>(card), block => block.Text == "检索令牌" && block.IsVisible);
                Assert.Contains(VisualDescendants<TextBlock>(card), block => block.Text == "{\"query\":\"token\"}" && block.IsVisible);
                Assert.Contains(VisualDescendants<TextBlock>(card), block => block.Text == "找到 8 条匹配" && block.IsVisible);
                Assert.DoesNotContain(VisualDescendants<TextBlock>(card), block => block.Text == "{\"command\":\"dotnet test\"}" && block.IsVisible);

                var successText = VisualDescendants<TextBlock>(card).Single(block => block.Text == "成功" && block.IsVisible);
                Assert.Equal(ColorOf("ElBrushSuccess"), ColorOf(successText.Foreground));
                var runningText = VisualDescendants<TextBlock>(card).Single(block => block.Text == "调用中" && block.IsVisible);
                Assert.Equal(ColorOf("ElBrushPrimary"), ColorOf(runningText.Foreground));

                toggles[1].IsChecked = true;
                Wpf.DoEvents();
                Assert.True(second.IsExpanded);
                Assert.True(first.IsExpanded);
                first.IsExpanded = false;
                Wpf.DoEvents();
                Assert.False(toggles[0].IsChecked);
                Assert.DoesNotContain(VisualDescendants<TextBlock>(card), block => block.Text == "找到 8 条匹配" && block.IsVisible);
                Assert.Contains(VisualDescendants<TextBlock>(card), block => block.Text == "{\"command\":\"dotnet test\"}" && block.IsVisible);

                first.Status = ElToolCallStatus.Error;
                second.Status = ElToolCallStatus.Pending;
                Wpf.DoEvents();
                var errorText = VisualDescendants<TextBlock>(card).Single(block => block.Text == "失败" && block.IsVisible);
                Assert.Equal(ColorOf("ElBrushDanger"), ColorOf(errorText.Foreground));
                var pendingText = VisualDescendants<TextBlock>(card).Single(block => block.Text == "待调用" && block.IsVisible);
                Assert.Equal(ColorOf("ElBrushTextSecondary"), ColorOf(pendingText.Foreground));

                var cardBorder = VisualDescendants<Border>(card).First(border => ReferenceEquals(border.DataContext, first));
                var light = ColorOf(cardBorder.Background);
                ElTheme.SetMode(ElThemeMode.Dark);
                Wpf.DoEvents();
                Assert.NotEqual(light, ColorOf(cardBorder.Background));
                Assert.Equal(ColorOf("ElBrushBgBase"), ColorOf(cardBorder.Background));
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
    public void DiffView_AcceptRejectAndLineRendering_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var view = new ElDiffView();
            Assert.Empty(view.Blocks);
            Assert.Throws<ArgumentNullException>(() => view.Accept(null!));
            Assert.Throws<ArgumentNullException>(() => view.Reject(null!));

            var block = new ElDiffBlock("ElComponentTokens.cs", new[]
            {
                new ElDiffLine(ElDiffLineKind.Context, "// M2"),
                new ElDiffLine(ElDiffLineKind.Removed, "old"),
                new ElDiffLine(ElDiffLineKind.Added, "new1"),
                new ElDiffLine(ElDiffLineKind.Added, "new2"),
            });
            var events = new List<ElDiffDecisionEventArgs>();
            view.DecisionChanged += (_, e) => events.Add(e);
            var outside = new ElDiffBlock("outside.cs");
            Assert.False(view.Accept(outside));
            view.Blocks.Add(block);

            var window = Wpf.ShowOffscreen(view, 480, 320);
            try
            {
                Assert.NotNull(view.Template);
                Assert.IsType<Border>(view.Template!.FindName(ElDiffView.PartBorder, view));
                var blocks = Assert.IsType<ItemsControl>(view.Template.FindName(ElDiffView.PartBlocks, view));
                Assert.Single(blocks.Items);

                var plusPrefixes = VisualDescendants<TextBlock>(view).Where(t => t.Text == "+" && t.IsVisible).ToList();
                var minusPrefixes = VisualDescendants<TextBlock>(view).Where(t => t.Text == "-" && t.IsVisible).ToList();
                Assert.Equal(2, plusPrefixes.Count);
                Assert.Single(minusPrefixes);
                Assert.All(plusPrefixes, prefix => Assert.Equal(ColorOf("ElBrushSuccess"), ColorOf(prefix.Foreground)));
                Assert.Equal(ColorOf("ElBrushDanger"), ColorOf(minusPrefixes[0].Foreground));
                var pendingText = VisualDescendants<TextBlock>(view).Single(t => t.Text == "待审核" && t.IsVisible);
                Assert.Equal(ColorOf("ElBrushTextSecondary"), ColorOf(pendingText.Foreground));
                Assert.Contains(VisualDescendants<TextBlock>(view), t => t.Text == "+2 -1" && t.IsVisible);

                var accept = VisualDescendants<Button>(view).Single(b => string.Equals(b.Tag as string, "accept"));
                var reject = VisualDescendants<Button>(view).Single(b => string.Equals(b.Tag as string, "reject"));
                accept.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Assert.Equal(ElDiffDecision.Accepted, block.Decision);
                Assert.Single(events);
                Assert.Same(block, events[0].Block);
                Assert.Equal(ElDiffDecision.Accepted, events[0].Decision);
                Wpf.DoEvents();
                Assert.Contains(VisualDescendants<TextBlock>(view), t => t.Text == "已接受" && t.IsVisible && ColorOf(t.Foreground) == ColorOf("ElBrushSuccess"));
                Assert.False(accept.IsEnabled);
                Assert.True(reject.IsEnabled);

                Assert.False(view.Accept(block));
                reject.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Assert.Equal(ElDiffDecision.Rejected, block.Decision);
                Assert.Equal(2, events.Count);
                Wpf.DoEvents();
                Assert.Contains(VisualDescendants<TextBlock>(view), t => t.Text == "已拒绝" && t.IsVisible && ColorOf(t.Foreground) == ColorOf("ElBrushDanger"));
                Assert.True(accept.IsEnabled);
                Assert.False(reject.IsEnabled);
                Assert.False(view.Reject(block));
                Assert.True(view.Accept(block));
                Assert.Equal(3, events.Count);

                block.Lines.Add(new ElDiffLine(ElDiffLineKind.Added, "new3"));
                Wpf.DoEvents();
                Assert.Contains(VisualDescendants<TextBlock>(view), t => t.Text == "+3 -1" && t.IsVisible);
                Assert.Equal(3, VisualDescendants<TextBlock>(view).Count(t => t.Text == "+" && t.IsVisible));

                var blockBorder = VisualDescendants<Border>(view).First(b => ReferenceEquals(b.DataContext, block));
                var rowGrid = VisualDescendants<Grid>(view).First(g => g.Background is not null && ColorOf(g.Background) == ColorOf("ElBrushSuccessLight9"));
                var borderLight = ColorOf(blockBorder.Background);
                var rowLight = ColorOf(rowGrid.Background);
                ElTheme.SetMode(ElThemeMode.Dark);
                Wpf.DoEvents();
                Assert.NotEqual(borderLight, ColorOf(blockBorder.Background));
                Assert.NotEqual(rowLight, ColorOf(rowGrid.Background));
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
    public void CitationList_ClickAndFieldCollapse_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var list = new ElCitationList();
            Assert.Empty(list.Items);
            var first = new ElCitationItem(1, "Element Plus · Tokens", "element-plus.org", "令牌三级结构");
            var second = new ElCitationItem(2, "仅标题来源");
            list.Items.Add(first);
            list.Items.Add(second);

            var clicked = new List<ElCitationItem>();
            list.ItemClicked += (_, e) => clicked.Add(e.Citation);
            var window = Wpf.ShowOffscreen(list, 460, 260);
            try
            {
                Assert.NotNull(list.Template);
                Assert.IsType<Border>(list.Template!.FindName(ElCitationList.PartBorder, list));
                var items = Assert.IsType<ItemsControl>(list.Template.FindName(ElCitationList.PartItems, list));
                Assert.Equal(2, items.Items.Count);

                Assert.Contains(VisualDescendants<TextBlock>(list), t => t.Text == "Element Plus · Tokens" && t.IsVisible);
                Assert.Contains(VisualDescendants<TextBlock>(list), t => t.Text == "element-plus.org" && t.IsVisible);
                Assert.Contains(VisualDescendants<TextBlock>(list), t => t.Text == "令牌三级结构" && t.IsVisible);
                Assert.Contains(VisualDescendants<TextBlock>(list), t => t.Text == "1" && t.IsVisible);
                Assert.Contains(VisualDescendants<TextBlock>(list), t => t.Text == "2" && t.IsVisible);
                Assert.Contains(VisualDescendants<TextBlock>(list), t => t.Text == "仅标题来源" && t.IsVisible);

                var buttons = VisualDescendants<Button>(list).ToList();
                Assert.Equal(2, buttons.Count);
                Assert.Same(first, buttons[0].DataContext);
                buttons[0].RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Assert.Single(clicked);
                Assert.Same(first, clicked[0]);
                buttons[1].RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Assert.Equal(2, clicked.Count);
                Assert.Same(second, clicked[1]);

                var badge = VisualDescendants<Border>(list).First(b => b.Background is not null && ColorOf(b.Background) == ColorOf("ElBrushPrimaryLight9"));
                var light = ColorOf(badge.Background);
                ElTheme.SetMode(ElThemeMode.Dark);
                Wpf.DoEvents();
                Assert.NotEqual(light, ColorOf(badge.Background));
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
