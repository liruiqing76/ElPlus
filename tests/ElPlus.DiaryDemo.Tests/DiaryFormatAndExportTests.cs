using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ElPlus.DiaryDemo.Services;
using DocList = System.Windows.Documents.List;

namespace ElPlus.DiaryDemo.Tests;

/// <summary>富文本 / Markdown 互转与 HTML 导出的单元测试。</summary>
public class DiaryFormatAndExportTests
{
    private const string SampleMarkdown = """
        # 标题一

        段落含**粗体**、*斜体*、~~删除线~~、`code` 与 [链接](https://element-plus.org)。

        ## 列表
        - [x] 已完成
        - [ ] 待办

        ## 带编号
        1. 第一
        2. 第二

        > 引用内容

        ```csharp
        var x = 1;
        ```

        | 名称 | 值 |
        | --- | --- |
        | A | 1 |
        """;

    [Fact]
    public void MarkdownToFlowDocument_ShouldParseBlocksAndInlines_AndRoundTrip()
    {
        Wpf.Run(() =>
        {
            var document = DiaryFormatConverter.ToFlowDocument(SampleMarkdown);
            var blocks = document.Blocks.ToList();

            var heading = Assert.IsType<Paragraph>(blocks[0]);
            Assert.Equal(20d, heading.FontSize);
            Assert.Equal("标题一", new TextRange(heading.ContentStart, heading.ContentEnd).Text.Trim());
            Assert.True(heading.FontWeight.ToOpenTypeWeight() >= FontWeights.SemiBold.ToOpenTypeWeight());

            var richParagraph = blocks.OfType<Paragraph>()
                .Single(p => new TextRange(p.ContentStart, p.ContentEnd).Text.Contains("段落含", StringComparison.Ordinal));
            var hyperlink = richParagraph.Inlines.OfType<Hyperlink>().Single();
            Assert.Equal(new Uri("https://element-plus.org"), hyperlink.NavigateUri);
            Assert.Equal("链接", new TextRange(hyperlink.ContentStart, hyperlink.ContentEnd).Text);
            var runs = richParagraph.Inlines.OfType<Run>().ToList();
            Assert.Contains(runs, r => r.Text == "粗体" && r.FontWeight.ToOpenTypeWeight() >= FontWeights.SemiBold.ToOpenTypeWeight());
            Assert.Contains(runs, r => r.Text == "斜体" && r.FontStyle == FontStyles.Italic);
            Assert.Contains(runs, r => r.Text == "删除线" && r.TextDecorations?.Any(d => d.Location == TextDecorationLocation.Strikethrough) == true);
            Assert.Contains(runs, r => r.Text == "code" && r.FontFamily.Source.StartsWith("Consolas", StringComparison.Ordinal));

            var lists = blocks.OfType<DocList>().ToList();
            var taskList = lists[0];
            Assert.Equal(TextMarkerStyle.Disc, taskList.MarkerStyle);
            Assert.Equal(2, taskList.ListItems.Count);
            Assert.Contains("☑ 已完成", new TextRange(taskList.ListItems.First().ContentStart, taskList.ListItems.First().ContentEnd).Text);
            var ordered = lists[1];
            Assert.Equal(TextMarkerStyle.Decimal, ordered.MarkerStyle);
            Assert.Equal(1, ordered.StartIndex);
            Assert.Equal(2, ordered.ListItems.Count);

            var quote = blocks.OfType<Paragraph>().Single(p => new TextRange(p.ContentStart, p.ContentEnd).Text.Contains("引用内容", StringComparison.Ordinal));
            Assert.StartsWith("│ ", new TextRange(quote.ContentStart, quote.ContentEnd).Text);

            var code = blocks.OfType<Paragraph>().Single(p => new TextRange(p.ContentStart, p.ContentEnd).Text.Trim() == "var x = 1;");
            Assert.Equal("var x = 1;", new TextRange(code.ContentStart, code.ContentEnd).Text.Trim());

            var table = Assert.Single(blocks.OfType<Table>());
            Assert.Equal(2, table.RowGroups.SelectMany(g => g.Rows).Count());

            var markdown = DiaryFormatConverter.ToMarkdown(document);
            Assert.Contains("# 标题一", markdown);
            Assert.Contains("**粗体**", markdown);
            Assert.Contains("*斜体*", markdown);
            Assert.Contains("~~删除线~~", markdown);
            Assert.Contains("`code`", markdown);
            Assert.Contains("[链接](https://element-plus.org/)", markdown);
            Assert.Contains("## 列表", markdown);
            Assert.Contains("- [x] 已完成", markdown);
            Assert.Contains("- [ ] 待办", markdown);
            Assert.Contains("1. 第一", markdown);
            Assert.Contains("2. 第二", markdown);
            Assert.Contains("> 引用内容", markdown);
            Assert.Contains("```", markdown);
            Assert.Contains("var x = 1;", markdown);
            Assert.Contains("| 名称 | 值 |", markdown);
            Assert.Contains("| --- | --- |", markdown);
            Assert.Contains("| A | 1 |", markdown);
        });
    }

    [Fact]
    public void Image_ShouldRoundTripBetweenFlowDocumentAndMarkdown()
    {
        Wpf.Run(() =>
        {
            var path = Path.Combine(Path.GetTempPath(), $"elplus-convert-{Guid.NewGuid():N}.png");
            try
            {
                var source = BitmapSource.Create(4, 4, 96, 96, PixelFormats.Bgra32, null, new byte[4 * 4 * 4], 4 * 4);
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(source));
                using (var stream = File.Create(path))
                {
                    encoder.Save(stream);
                }

                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = new Uri(Path.GetFullPath(path), UriKind.Absolute);
                bitmap.EndInit();
                bitmap.Freeze();

                var document = RichTextFactory.CreateDocument();
                var paragraph = new Paragraph();
                paragraph.Inlines.Add(new Run("图前"));
                paragraph.Inlines.Add(new InlineUIContainer(new Image { Source = bitmap }));
                document.Blocks.Add(paragraph);

                var markdown = DiaryFormatConverter.ToMarkdown(document);
                Assert.Contains("![图片](", markdown);
                Assert.Contains(Path.GetFileName(path), markdown);

                var restored = DiaryFormatConverter.ToFlowDocument(markdown);
                var containers = restored.Blocks.OfType<Paragraph>()
                    .SelectMany(p => p.Inlines.OfType<InlineUIContainer>())
                    .ToList();
                Assert.Single(containers);
                Assert.IsType<Image>(containers[0].Child);
            }
            finally
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        });
    }

    [Fact]
    public void HtmlExporter_ShouldRenderFormattedDocument_AndEscapeHtml()
    {
        Wpf.Run(() =>
        {
            var document = DiaryFormatConverter.ToFlowDocument(SampleMarkdown);
            var html = DiaryHtmlExporter.ToHtml("日记标题 <&>", document);

            Assert.StartsWith("<!DOCTYPE html>", html);
            Assert.Contains("<title>日记标题 &lt;&amp;&gt;</title>", html);
            Assert.Contains("<h2>标题一</h2>", html);
            Assert.Contains("<strong>粗体</strong>", html);
            Assert.Contains("<em>斜体</em>", html);
            Assert.Contains("<del>删除线</del>", html);
            Assert.Contains("<code>code</code>", html);
            Assert.Contains("<a href=\"https://element-plus.org/\">链接</a>", html);
            Assert.Contains("<ul>", html);
            Assert.Contains("<li>☑ 已完成</li>", html);
            Assert.Contains("<li>☐ 待办</li>", html);
            Assert.Contains("<ol>", html);
            Assert.Contains("<table>", html);
            Assert.Contains("<th>名称</th>", html);
            Assert.Contains("<td>A</td>", html);
            Assert.Contains("引用内容", html);
            Assert.Contains("<pre><code>var x = 1;</code></pre>", html);

            var evil = new FlowDocument(new Paragraph(new Run("<script>alert(1)</script>")));
            var escaped = DiaryHtmlExporter.ToHtml("安全", evil);
            Assert.DoesNotContain("<script>", escaped);
            Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", escaped);
        });
    }
}
