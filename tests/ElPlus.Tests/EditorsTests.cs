using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace ElPlus.Tests;

/// <summary>富文本与 Markdown 组件测试。</summary>
public class EditorsTests
{
    [Fact]
    public void RichText_ShouldSyncTextAndExposeToolbar()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var editor = new ElRichText { Width = 420, Height = 200 };
            var window = Wpf.ShowOffscreen(editor, 460, 240);
            try
            {
                Wpf.DoEvents();
                Assert.NotNull(editor.Template);
                var rich = Assert.IsType<RichTextBox>(editor.Template!.FindName(ElRichText.PartEditor, editor));
                var toolbar = Assert.IsType<Border>(editor.Template!.FindName(ElRichText.PartToolbar, editor));
                Assert.Equal(Visibility.Visible, toolbar.Visibility);

                editor.Text = "你好 ElPlus";
                Wpf.DoEvents();
                Assert.Contains("你好 ElPlus", new TextRange(rich.Document.ContentStart, rich.Document.ContentEnd).Text);

                var changes = 0;
                editor.TextChanged += (_, _) => changes++;
                rich.CaretPosition = rich.Document.ContentEnd;
                rich.Selection.Select(rich.Document.ContentStart, rich.Document.ContentEnd);
                rich.Selection.Text = "更新后的内容";
                Wpf.DoEvents();
                Assert.Equal("更新后的内容", editor.Text);
                Assert.True(changes > 0);

                editor.ShowToolbar = false;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, toolbar.Visibility);

                editor.IsReadOnly = true;
                Wpf.DoEvents();
                Assert.True(rich.IsReadOnly);

                var rtf = editor.GetRtf();
                Assert.False(string.IsNullOrWhiteSpace(rtf));
                editor.Text = "临时";
                Wpf.DoEvents();
                editor.SetRtf(rtf);
                Wpf.DoEvents();
                Assert.Contains("更新后的内容", editor.Text);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void Markdown_ShouldRenderBlocksAndInlineFormatting()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var markdown = new ElMarkdown
            {
                Width = 460,
                Height = 260,
                Source = """
                    # 标题一

                    这是 **粗体**、*斜体*、`代码` 与 [链接](https://example.com) 段落。

                    - 项目一
                    - 项目二

                    > 引用内容

                    ```
                    var x = 1;
                    ```
                    """,
            };
            var window = Wpf.ShowOffscreen(markdown, 500, 300);
            try
            {
                Wpf.DoEvents();
                Assert.NotNull(markdown.Template);
                var viewer = Assert.IsType<FlowDocumentScrollViewer>(markdown.Template!.FindName(ElMarkdown.PartViewer, markdown));
                Assert.NotNull(viewer.Document);
                Assert.True(viewer.Document!.Blocks.Count >= 4);
                var text = new TextRange(viewer.Document.ContentStart, viewer.Document.ContentEnd).Text;
                Assert.Contains("标题一", text);
                Assert.Contains("粗体", text);
                Assert.Contains("项目一", text);
                Assert.Contains("引用内容", text);
                Assert.Contains("var x = 1;", text);

                markdown.Source = "普通段落";
                Wpf.DoEvents();
                Assert.Single(viewer.Document.Blocks);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void RichText_HeadingLinkAndXaml_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var editor = new ElRichText { Width = 420, Height = 200 };
            var window = Wpf.ShowOffscreen(editor, 460, 240);
            try
            {
                Wpf.DoEvents();
                editor.Text = "标题内容";
                Wpf.DoEvents();
                var rich = Assert.IsType<RichTextBox>(editor.Template!.FindName(ElRichText.PartEditor, editor));
                rich.Selection.Select(rich.Document.ContentStart, rich.Document.ContentEnd);
                editor.SetHeading(1);
                Wpf.DoEvents();
                var weight = rich.Selection.GetPropertyValue(TextElement.FontWeightProperty);
                Assert.IsType<System.Windows.FontWeight>(weight);
                Assert.True(((System.Windows.FontWeight)weight).ToOpenTypeWeight() >= System.Windows.FontWeights.SemiBold.ToOpenTypeWeight());

                editor.InsertLink("Element Plus", "https://element-plus.org");
                Wpf.DoEvents();
                Assert.Contains("Element Plus", editor.Text);

                var xaml = editor.GetXaml();
                Assert.False(string.IsNullOrWhiteSpace(xaml));
                editor.Text = "临时";
                Wpf.DoEvents();
                editor.SetXaml(xaml);
                Wpf.DoEvents();
                Assert.Contains("Element Plus", editor.Text);

                var h1 = Assert.IsType<Button>(editor.Template.FindName(ElRichText.PartH1, editor));
                var toggle = Assert.IsType<System.Windows.Controls.Primitives.ToggleButton>(editor.Template.FindName(ElRichText.PartBold, editor));
                Assert.NotNull(h1);
                Assert.NotNull(toggle);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void Markdown_ModeEditAndSplit_ShouldExposeSourceAndInsertSyntax()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var markdown = new ElMarkdown
            {
                Width = 520,
                Height = 280,
                Mode = ElMarkdownMode.Split,
                Source = "正文",
            };
            var window = Wpf.ShowOffscreen(markdown, 560, 320);
            try
            {
                Wpf.DoEvents();
                var source = Assert.IsType<TextBox>(markdown.Template!.FindName(ElMarkdown.PartSource, markdown));
                var viewer = Assert.IsType<FlowDocumentScrollViewer>(markdown.Template.FindName(ElMarkdown.PartViewer, markdown));
                Assert.Equal(Visibility.Visible, source.Visibility);
                Assert.Equal("正文", source.Text);
                Assert.Equal("预览", markdown.PreviewText);
                Assert.Equal("编辑", markdown.EditText);
                Assert.Equal("分屏", markdown.SplitText);
                var modePreview = Assert.IsType<Button>(markdown.Template.FindName(ElMarkdown.PartModePreview, markdown));
                var modeEdit = Assert.IsType<Button>(markdown.Template.FindName(ElMarkdown.PartModeEdit, markdown));
                var modeSplit = Assert.IsType<Button>(markdown.Template.FindName(ElMarkdown.PartModeSplit, markdown));
                Assert.Equal("预览", modePreview.Content);
                Assert.Equal("编辑", modeEdit.Content);
                Assert.Equal("分屏", modeSplit.Content);

                source.Focus();
                source.CaretIndex = source.Text.Length;
                var bold = Assert.IsType<Button>(markdown.Template.FindName(ElMarkdown.PartBold, markdown));
                bold.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, bold));
                Wpf.DoEvents();
                Assert.Contains("**粗体**", markdown.Source);
                Assert.Contains("**粗体**", source.Text);

                markdown.Mode = ElMarkdownMode.Edit;
                Wpf.DoEvents();
                var host = Assert.IsType<Border>(markdown.Template.FindName("PART_ViewerHost", markdown));
                Assert.Equal(Visibility.Collapsed, host.Visibility);

                markdown.Mode = ElMarkdownMode.Preview;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, source.Visibility);
                Assert.Equal(Visibility.Visible, host.Visibility);
                Assert.NotNull(viewer.Document);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void Markdown_ShouldRenderTableStrikeTaskListAndRule()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var markdown = new ElMarkdown
            {
                Width = 520,
                Height = 320,
                Source = """
                    | 名称 | 状态 |
                    | --- | --- |
                    | ElPlus | **可用** |

                    ~~删除线~~

                    - [ ] 待办
                    - [x] 已完成

                    ---
                    """,
            };
            var window = Wpf.ShowOffscreen(markdown, 560, 360);
            try
            {
                Wpf.DoEvents();
                var viewer = Assert.IsType<FlowDocumentScrollViewer>(markdown.Template!.FindName(ElMarkdown.PartViewer, markdown));
                var document = viewer.Document!;
                Assert.Contains(document.Blocks, block => block is Table);
                var table = document.Blocks.OfType<Table>().Single();
                var tableText = new TextRange(table.ContentStart, table.ContentEnd).Text;
                Assert.Contains("名称", tableText);
                Assert.Contains("ElPlus", tableText);
                var text = new TextRange(document.ContentStart, document.ContentEnd).Text;
                Assert.Contains("删除线", text);
                Assert.Contains("☐ 待办", text);
                Assert.Contains("☑ 已完成", text);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void RichText_ReadOnly_ShouldDisableToolbarAndIgnoreFormattingCommands()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var editor = new ElRichText { Width = 420, Height = 200, Text = "只读正文" };
            var window = Wpf.ShowOffscreen(editor, 460, 240);
            try
            {
                Wpf.DoEvents();
                var rich = Assert.IsType<RichTextBox>(editor.Template!.FindName(ElRichText.PartEditor, editor));
                var toolbar = Assert.IsType<Border>(editor.Template!.FindName(ElRichText.PartToolbar, editor));

                editor.IsReadOnly = true;
                Wpf.DoEvents();
                Assert.True(rich.IsReadOnly);
                Assert.False(toolbar.IsEnabled);

                rich.Selection.Select(rich.Document.ContentStart, rich.Document.ContentEnd);
                var before = editor.GetRtf();
                editor.SetHeading(1);
                editor.ToggleStrikethrough();
                editor.ClearFormatting();
                editor.InsertLink("链接", "https://example.com");
                editor.InsertImage("https://example.com/a.png");
                Wpf.DoEvents();

                Assert.Equal("只读正文", editor.Text);
                Assert.Equal(before, editor.GetRtf());

                editor.IsReadOnly = false;
                Wpf.DoEvents();
                Assert.True(toolbar.IsEnabled);
                editor.SetHeading(1);
                Wpf.DoEvents();
                Assert.NotEqual(before, editor.GetRtf());
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void Markdown_ReadOnly_ShouldDisableFormatToolsAndIgnoreSyntaxInsertion()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var markdown = new ElMarkdown { Width = 480, Height = 260, Mode = ElMarkdownMode.Split, Source = "正文" };
            var window = Wpf.ShowOffscreen(markdown, 520, 300);
            try
            {
                Wpf.DoEvents();
                markdown.IsReadOnly = true;
                Wpf.DoEvents();
                var source = Assert.IsType<TextBox>(markdown.Template!.FindName(ElMarkdown.PartSource, markdown));
                var formatTools = Assert.IsType<Border>(markdown.Template!.FindName("PART_FormatTools", markdown));
                Assert.True(source.IsReadOnly);
                Assert.False(formatTools.IsEnabled);

                source.CaretIndex = source.Text.Length;
                foreach (var part in new[] { ElMarkdown.PartH1, ElMarkdown.PartH2, ElMarkdown.PartBold, ElMarkdown.PartItalic, ElMarkdown.PartCode, ElMarkdown.PartQuote, ElMarkdown.PartList, ElMarkdown.PartLink })
                {
                    var button = Assert.IsType<Button>(markdown.Template!.FindName(part, markdown));
                    button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, button));
                }

                Wpf.DoEvents();
                Assert.Equal("正文", markdown.Source);
                Assert.Equal("正文", source.Text);

                markdown.IsReadOnly = false;
                Wpf.DoEvents();
                Assert.True(formatTools.IsEnabled);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void RichText_Placeholder_ShouldFollowLocale()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            Assert.Equal("请输入内容", ElLocale.ZhCN.RichTextPlaceholder);
            Assert.Equal("Please enter content", ElLocale.EnUS.RichTextPlaceholder);
            Assert.Equal("内容を入力してください", ElLocale.JaJP.RichTextPlaceholder);
            var previous = ElConfig.DefaultLocale;
            try
            {
                ElConfig.DefaultLocale = null;
                var editor = new ElRichText();
                Assert.Equal(ElLocale.ZhCN.RichTextPlaceholder, editor.Placeholder);
                editor.Placeholder = "自定义占位";
                Assert.Equal("自定义占位", editor.Placeholder);
            }
            finally
            {
                ElConfig.DefaultLocale = previous;
            }
        });
    }
}
