using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace ElPlus.WinForms.Tests;

public class Phase7ControlTests
{
    private static void Paint(Control control)
    {
        using var bitmap = new Bitmap(Math.Max(1, control.Width), Math.Max(1, control.Height));
        control.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
    }

    private static object? InvokeNonPublic(object target, string method, params object?[] args)
    {
        var type = target.GetType();
        MethodInfo? info = null;
        while (type is not null && info is null)
        {
            info = type.GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            type = type.BaseType;
        }

        return info!.Invoke(target, args);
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

    private static void LeftClick(Control target, int x, int y) =>
        InvokeNonPublic(target, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, x, y, 0));

    [Fact]
    public void Phase7_AllControls_ShouldHostTogether()
    {
        WinFormsTestHost.Run(() =>
        {
            var host = new Panel { Width = 900, Height = 600, AutoScroll = true };
            var rich = new ElRichText { Width = 400, Height = 120, Top = 10 };
            rich.Text = "组合测试";
            var markdown = new ElMarkdown { Width = 400, Height = 140, Top = 140, Mode = ElMarkdownMode.Split, Source = "# 标题\n\n**粗体**" };
            var carousel = new ElCarousel { Width = 300, Height = 100, Top = 290 };
            carousel.Items.Add("一");
            carousel.Items.Add("二");
            var splitter = new ElSplitter { Width = 300, Height = 100, Top = 400 };
            splitter.First = new Panel();
            splitter.Second = new Panel();
            var backtop = new ElBacktop { Target = host };
            host.Controls.AddRange(new Control[] { rich, markdown, carousel, splitter, backtop });
            using var form = WinFormsTestHost.ShowOffscreen(host, 920, 620);
            Paint(host);
            Assert.Contains("组合测试", rich.Text);
            Assert.Contains("标题", markdown.Source);
        });
    }

    [Fact]
    public void ButtonGroup_ShouldShowInFlowLayoutPanel()
    {
        WinFormsTestHost.Run(() =>
        {
            var panel = new FlowLayoutPanel { Width = 600, Height = 100, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
            var card = new FlowLayoutPanel { Width = 500, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, FlowDirection = FlowDirection.TopDown, WrapContents = false };
            var content = new FlowLayoutPanel { Width = 450, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
            var group = new ElButtonGroup { Width = 252, Height = 32, Spacing = 4, Margin = new Padding(0, 0, 20, 10) };
            group.Controls.Add(new ElButton { Text = "按钮 1", Width = 80, Height = 32 });
            group.Controls.Add(new ElButton { Text = "按钮 2", Width = 80, Height = 32 });
            group.Controls.Add(new ElButton { Text = "按钮 3", Width = 80, Height = 32 });
            content.Controls.Add(group);
            content.Controls.Add(new ElAnchor { Width = 170, Height = 100, Margin = new Padding(0, 0, 20, 10) });
            card.Controls.Add(content);
            panel.Controls.Add(card);
            using var form = WinFormsTestHost.ShowOffscreen(panel, 620, 140);
            Assert.True(group.IsHandleCreated);
            Assert.Equal(0, group.Controls[0].Left);
        });
    }

    [Fact]
    public void Phase7_PageBaseLayout_WithButtonGroup_ShouldShow()
    {
        WinFormsTestHost.Run(() =>
        {
            var page = new UserControl { AutoScroll = true, Width = 900, Height = 780 };
            var body = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(24, 20, 24, 24),
            };
            FlowLayoutPanel NewCard(out FlowLayoutPanel content)
            {
                var card = new FlowLayoutPanel
                {
                    Width = 920,
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    FlowDirection = FlowDirection.TopDown,
                    WrapContents = false,
                    Padding = new Padding(20, 18, 20, 20),
                    Margin = new Padding(0, 0, 0, 16),
                };
                content = new FlowLayoutPanel
                {
                    Width = 870,
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    FlowDirection = FlowDirection.LeftToRight,
                    WrapContents = true,
                    Margin = new Padding(0),
                };
                card.Controls.Add(content);
                body.Controls.Add(card);
                return content;
            }

            var editors = NewCard(out _);
            var rich = new ElRichText { Width = 850, Height = 170, Margin = new Padding(0, 0, 0, 12) };
            rich.Text = "组合测试";
            editors.Controls.Add(rich);

            var nav = NewCard(out _);
            var group = new ElButtonGroup { Width = 252, Height = 32, Spacing = 4, Margin = new Padding(0, 0, 20, 10) };
            group.Controls.Add(new ElButton { Text = "按钮 1", Width = 80, Height = 32 });
            group.Controls.Add(new ElButton { Text = "按钮 2", Width = 80, Height = 32 });
            nav.Controls.Add(group);
            nav.Controls.Add(new ElAnchor { Width = 170, Height = 108, Margin = new Padding(0, 0, 20, 10) });
            var mention = new ElMention { Width = 240, Height = 32, Margin = new Padding(0, 0, 20, 10) };
            mention.Options.Add(new ElOption("Alice", "alice"));
            nav.Controls.Add(mention);
            var treeSelect = new ElTreeSelect { Width = 240, Height = 32, Margin = new Padding(0, 0, 20, 10) };
            treeSelect.Nodes.Add(new ElTreeNode("研发部"));
            nav.Controls.Add(treeSelect);
            nav.Controls.Add(new ElBacktop { Target = page, Margin = new Padding(0, 0, 0, 10) });
            page.Controls.Add(body);
            using var form = WinFormsTestHost.ShowOffscreen(page, 900, 840);
            form.Refresh();
            Assert.True(group.IsHandleCreated);
        });
    }

    [Fact]
    public void Phase7_RichTextAndButtonGroup_ShouldShowTogether()
    {
        WinFormsTestHost.Run(() =>
        {
            var host = new Panel { Width = 900, Height = 600, AutoScroll = true };
            var rich = new ElRichText { Width = 800, Height = 180, Top = 10, Left = 10 };
            rich.Text = "组合";
            var group = new ElButtonGroup { Width = 252, Height = 32, Spacing = 4, Top = 220, Left = 10 };
            group.Controls.Add(new ElButton { Text = "按钮 1", Width = 80, Height = 32 });
            group.Controls.Add(new ElButton { Text = "按钮 2", Width = 80, Height = 32 });
            host.Controls.Add(rich);
            host.Controls.Add(group);
            using var form = WinFormsTestHost.ShowOffscreen(host, 920, 620);
            form.Refresh();
            Assert.True(rich.IsHandleCreated);
            Assert.True(group.IsHandleCreated);
            Paint(host);
        });
    }

    [Fact]
    public void ButtonGroup_ShouldArrangeChildrenHorizontallyAndVertically()
    {
        WinFormsTestHost.Run(() =>
        {
            var group = new ElButtonGroup { Width = 400, Height = 80 };
            var first = new ElButton { Width = 80, Height = 32 };
            var second = new ElButton { Width = 90, Height = 32 };
            var third = new ElButton { Width = 70, Height = 32 };
            group.Controls.AddRange(new Control[] { first, second, third });
            group.PerformLayout();
            Assert.Equal(0, first.Left);
            Assert.Equal(80, second.Left);
            Assert.Equal(170, third.Left);

            group.Vertical = true;
            group.Spacing = 4;
            group.PerformLayout();
            Assert.Equal(0, first.Top);
            Assert.Equal(36, second.Top);
            Assert.Equal(72, third.Top);
            Paint(group);
        });
    }

    [Fact]
    public void Backtop_ShouldRaiseClickAndScrollTarget()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                var panel = new Panel { AutoScroll = true, Width = 200, Height = 120 };
                var tall = new Panel { Width = 180, Height = 600 };
                panel.Controls.Add(tall);
                using var form = WinFormsTestHost.ShowOffscreen(panel, 220, 140);
                panel.AutoScrollPosition = new Point(0, 200);
                Assert.True(panel.AutoScrollPosition.Y < 0);

                var backtop = new ElBacktop { Target = panel };
                var clicks = 0;
                backtop.Click += (_, _) => clicks++;
                backtop.PerformClick();
                Assert.Equal(1, clicks);
                Assert.Equal(0, panel.AutoScrollPosition.Y);
                Paint(backtop);
            }
            finally
            {
                ElWinOverlayManager.CloseAll();
            }
        });
    }

    [Fact]
    public void Anchor_ShouldSelectByClickAndKeyboard()
    {
        WinFormsTestHost.Run(() =>
        {
            var anchor = new ElAnchor { Width = 180, Height = 160 };
            anchor.Items.Add(new ElAnchorItem("基础", "basic"));
            anchor.Items.Add(new ElAnchorItem("表单", "form"));
            anchor.Items.Add(new ElAnchorItem("数据", "data"));
            var clicked = 0;
            anchor.ItemClick += (_, _) => clicked++;
            using var form = WinFormsTestHost.ShowOffscreen(anchor, 200, 180);
            Paint(anchor);

            LeftClick(anchor, 20, 20);
            Assert.Equal("basic", anchor.SelectedKey);
            Assert.Equal("基础", anchor.SelectedItem?.Text);
            Assert.Equal(1, clicked);

            InvokeNonPublic(anchor, "OnKeyDown", new KeyEventArgs(Keys.Down));
            Assert.Equal("form", anchor.SelectedKey);
            InvokeNonPublic(anchor, "OnKeyDown", new KeyEventArgs(Keys.Up));
            Assert.Equal("basic", anchor.SelectedKey);

            anchor.Select("data");
            Assert.Equal("data", anchor.SelectedKey);
            anchor.Select("missing");
            Assert.Equal("data", anchor.SelectedKey);
        });
    }

    [Fact]
    public void Carousel_ShouldNavigateAndSelectIndicator()
    {
        WinFormsTestHost.Run(() =>
        {
            var carousel = new ElCarousel { Width = 480, Height = 180 };
            carousel.Items.Add("第一页");
            carousel.Items.Add("第二页");
            carousel.Items.Add("第三页");
            var changes = 0;
            carousel.IndexChanged += (_, _) => changes++;
            using var form = WinFormsTestHost.ShowOffscreen(carousel, 500, 200);
            Paint(carousel);

            carousel.Next();
            Assert.Equal(1, carousel.SelectedIndex);
            carousel.Previous();
            Assert.Equal(0, carousel.SelectedIndex);
            carousel.GoTo(2);
            Assert.Equal(2, carousel.SelectedIndex);
            InvokeNonPublic(carousel, "OnKeyDown", new KeyEventArgs(Keys.Right));
            Assert.Equal(0, carousel.SelectedIndex);
            InvokeNonPublic(carousel, "OnKeyDown", new KeyEventArgs(Keys.Left));
            Assert.Equal(2, carousel.SelectedIndex);
            Assert.True(changes >= 5);
            Paint(carousel);
        });
    }

    [Fact]
    public void Splitter_ShouldLayoutPanesAndUpdateRatio()
    {
        WinFormsTestHost.Run(() =>
        {
            var splitter = new ElSplitter { Width = 320, Height = 140 };
            var first = new Panel();
            var second = new Panel();
            splitter.First = first;
            splitter.Second = second;
            using var form = WinFormsTestHost.ShowOffscreen(splitter, 340, 160);
            Paint(splitter);
            Assert.Equal(157, first.Width);
            Assert.Equal(157, second.Width);
            Assert.Equal(163, second.Left);

            splitter.Ratio = 0.25;
            Assert.True(first.Width < second.Width);

            InvokeNonPublic(splitter, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 1, first.Width + 3, 20, 0));
            InvokeNonPublic(splitter, "OnMouseMove", new MouseEventArgs(MouseButtons.Left, 1, 200, 20, 0));
            InvokeNonPublic(splitter, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, 200, 20, 0));
            Assert.True(splitter.Ratio > 0.5);

            splitter.Orientation = ElSplitterOrientation.Vertical;
            splitter.Ratio = 0.5;
            Assert.True(first.Height > 0);
            Assert.True(second.Top > first.Top);
        });
    }

    [Fact]
    public void Mention_ShouldOpenAndCommitOption()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinOverlayManager.CloseAll();
                var mention = new ElMention { Width = 260, Height = 32 };
                mention.Options.Add(new ElOption("Alice", "alice"));
                mention.Options.Add(new ElOption("Bob", "bob"));
                var selected = 0;
                mention.OptionSelected += (_, _) => selected++;
                using var form = WinFormsTestHost.ShowOffscreen(mention, 300, 80);
                mention.Text = "hello @";
                var editor = GetField<TextBox>(mention, "_textBox")!;
                editor.SelectionStart = editor.TextLength;
                InvokeNonPublic(mention, "RefreshPopup");
                WinFormsTestHost.DoEvents();
                Assert.True(mention.IsPopupOpen);
                Assert.True(ElWinOverlayManager.IsDropdownVisible);

                var option = new ElOption("Alice", "alice");
                InvokeNonPublic(mention, "CommitOption", option);
                Assert.Equal("hello @Alice ", mention.Text);
                Assert.Equal(1, selected);
                Paint(mention);
            }
            finally
            {
                ElWinOverlayManager.CloseAll();
            }
        });
    }

    [Fact]
    public void TreeSelect_ShouldOpenAndCommitLeafNode()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinOverlayManager.CloseAll();
                var select = new ElTreeSelect { Width = 240, Height = 32 };
                var root = new ElTreeNode("研发部") { Value = "dev" };
                var leaf = new ElTreeNode("前端组") { Value = "fe" };
                root.Children.Add(leaf);
                select.Nodes.Add(root);
                var changes = 0;
                select.SelectedNodeChanged += (_, _) => changes++;
                using var form = WinFormsTestHost.ShowOffscreen(select, 280, 80);
                Paint(select);
                select.ToggleDropdown();
                WinFormsTestHost.DoEvents();
                Assert.True(select.IsDropdownOpen);
                Assert.True(ElWinOverlayManager.IsDropdownVisible);

                var tree = GetField<ElTree>(select, "_activeTree")!;
                tree.SelectedNode = tree.Nodes[0].Children[0];
                WinFormsTestHost.DoEvents();
                Assert.Same(leaf, select.SelectedNode);
                Assert.Equal("fe", select.SelectedValue);
                Assert.Equal(1, changes);
                Assert.False(select.IsDropdownOpen);

                select.SelectedValue = "dev";
                Assert.Same(root, select.SelectedNode);
            }
            finally
            {
                ElWinOverlayManager.CloseAll();
            }
        });
    }

    [Fact]
    public void RichText_ShouldFormatAndRoundTripRtf()
    {
        WinFormsTestHost.Run(() =>
        {
            var editor = new ElRichText { Width = 480, Height = 220 };
            using var form = WinFormsTestHost.ShowOffscreen(editor, 500, 240);
            editor.Text = "ElPlus 富文本";
            Paint(editor);
            var rich = GetField<RichTextBox>(editor, "_editor")!;
            rich.SelectAll();
            editor.SetHeading(1);
            Assert.Contains("\\b", editor.GetRtf());
            Assert.Contains("\\fs", editor.GetRtf());
            editor.ToggleStrikethrough();
            Assert.Contains("\\strike", editor.GetRtf());
            editor.ClearFormatting();
            Assert.DoesNotContain("\\strike", editor.GetRtf());

            var rtf = editor.GetRtf();
            Assert.StartsWith("{\\rtf", rtf);
            editor.Text = "临时";
            editor.SetRtf(rtf);
            Assert.Contains("ElPlus 富文本", editor.Text);

            editor.ShowToolbar = false;
            Assert.False(editor.ShowToolbar);
            editor.ReadOnly = true;
            Assert.True(editor.ReadOnly);
            Paint(editor);
        });
    }

    [Fact]
    public void Markdown_ShouldRenderAndEditSource()
    {
        WinFormsTestHost.Run(() =>
        {
            var markdown = new ElMarkdown
            {
                Width = 520,
                Height = 280,
                Mode = ElMarkdownMode.Split,
                Source = """
                    # 标题

                    支持 **粗体**、~~删除线~~、`代码` 与 [链接](https://example.com)。

                    - [ ] 待办
                    - [x] 已完成

                    > 引用

                    ```
                    var x = 1;
                    ```
                    """,
            };
            var changes = 0;
            markdown.SourceChanged += (_, _) => changes++;
            using var form = WinFormsTestHost.ShowOffscreen(markdown, 540, 300);
            Paint(markdown);
            var preview = GetField<RichTextBox>(markdown, "_preview")!;
            var source = GetField<TextBox>(markdown, "_source")!;
            Assert.True(preview.Visible);
            Assert.True(source.Visible);
            Assert.Contains("标题", preview.Text);
            Assert.Contains("粗体", preview.Text);
            Assert.Contains("删除线", preview.Text);
            Assert.Contains("☐ 待办", preview.Text);
            Assert.Contains("☑ 已完成", preview.Text);
            Assert.Contains("var x = 1;", preview.Text);

            markdown.Mode = ElMarkdownMode.Edit;
            Assert.False(preview.Visible);
            Assert.True(source.Visible);
            markdown.Source = "hello ";
            source.SelectionStart = source.TextLength;
            markdown.WrapSelection("**", "**", "粗体");
            Assert.Contains("**粗体**", markdown.Source);
            markdown.PrefixLine("# ");
            Assert.StartsWith("# ", markdown.Source);
            Assert.True(changes >= 3);

            markdown.Mode = ElMarkdownMode.Preview;
            Assert.True(preview.Visible);
            Assert.False(source.Visible);
            Paint(markdown);
        });
    }
}
