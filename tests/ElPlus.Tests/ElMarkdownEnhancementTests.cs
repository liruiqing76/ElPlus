using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace ElPlus.Tests;

/// <summary>ElMarkdown 解析增强（多行段落 / 多位有序列表 / 嵌套列表 / 标题层级）与滚动行为测试。</summary>
public class ElMarkdownEnhancementTests
{
    private static T? FindVisualChild<T>(DependencyObject node) where T : DependencyObject
    {
        var count = VisualTreeHelper.GetChildrenCount(node);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(node, i);
            if (child is T match)
            {
                return match;
            }

            var nested = FindVisualChild<T>(child);
            if (nested is not null)
            {
                return nested;
            }
        }

        return null;
    }

    private static string DocumentText(FlowDocument document) =>
        new TextRange(document.ContentStart, document.ContentEnd).Text;

    private static string BuildLongMarkdown()
    {
        var builder = new StringBuilder();
        for (var i = 0; i < 60; i++)
        {
            builder.Append("## 小节 ").Append(i).Append("\n\n");
            builder.Append("这是第 ").Append(i).Append(" 段正文，用来撑开预览与源码的滚动区域。\n\n");
        }

        return builder.ToString();
    }

    [Fact]
    public void MultilineParagraph_ShouldMergeConsecutiveLines()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var markdown = new ElMarkdown
            {
                Width = 460,
                Height = 260,
                Source = "第一行\n第二行\n\nFirst line\nSecond line\n\n# 标题",
            };
            var window = Wpf.ShowOffscreen(markdown, 500, 300);
            try
            {
                Wpf.DoEvents();
                var viewer = Assert.IsType<FlowDocumentScrollViewer>(markdown.Template!.FindName(ElMarkdown.PartViewer, markdown));
                var paragraphs = viewer.Document!.Blocks.OfType<Paragraph>().ToList();
                Assert.Equal(3, paragraphs.Count);
                Assert.Equal("第一行第二行", new TextRange(paragraphs[0].ContentStart, paragraphs[0].ContentEnd).Text.Trim());
                Assert.Equal("First line Second line", new TextRange(paragraphs[1].ContentStart, paragraphs[1].ContentEnd).Text.Trim());
                Assert.Equal("标题", new TextRange(paragraphs[2].ContentStart, paragraphs[2].ContentEnd).Text.Trim());
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void OrderedList_MultiDigit_AndNestedLists_ShouldBuild()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var markdown = new ElMarkdown
            {
                Width = 460,
                Height = 280,
                Source = "8. 第八\n9. 第九\n10. 第十\n    - 子项 A\n    - 子项 B\n11. 第十一",
            };
            var window = Wpf.ShowOffscreen(markdown, 500, 320);
            try
            {
                Wpf.DoEvents();
                var viewer = Assert.IsType<FlowDocumentScrollViewer>(markdown.Template!.FindName(ElMarkdown.PartViewer, markdown));
                var list = Assert.Single(viewer.Document!.Blocks.OfType<List>());
                Assert.Equal(TextMarkerStyle.Decimal, list.MarkerStyle);
                Assert.Equal(8, list.StartIndex);
                Assert.Equal(4, list.ListItems.Count);
                var text = DocumentText(viewer.Document);
                Assert.Contains("第八", text);
                Assert.Contains("第十", text);
                Assert.Contains("第十一", text);
                Assert.Contains("子项 A", text);
                Assert.Contains("子项 B", text);

                var nested = Assert.Single(list.ListItems.ElementAt(2).Blocks.OfType<List>());
                Assert.Equal(TextMarkerStyle.Disc, nested.MarkerStyle);
                Assert.Equal(2, nested.ListItems.Count);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void HeadingLevels_4To6_ShouldScaleDown()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var markdown = new ElMarkdown
            {
                Width = 460,
                Height = 300,
                Source = "# 一\n## 二\n### 三\n#### 四\n##### 五\n###### 六",
            };
            var window = Wpf.ShowOffscreen(markdown, 500, 340);
            try
            {
                Wpf.DoEvents();
                var viewer = Assert.IsType<FlowDocumentScrollViewer>(markdown.Template!.FindName(ElMarkdown.PartViewer, markdown));
                var headings = viewer.Document!.Blocks.OfType<Paragraph>().ToList();
                Assert.Equal(6, headings.Count);
                for (var i = 1; i < headings.Count; i++)
                {
                    Assert.True(headings[i - 1].FontSize > headings[i].FontSize,
                        $"H{i} 字号应大于 H{i + 1}：{headings[i - 1].FontSize} vs {headings[i].FontSize}");
                }

                Assert.All(headings, p => Assert.Equal(FontWeights.SemiBold, p.FontWeight));
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void SplitMode_SourceScroll_ShouldSyncPreview_AndPreservePreviewOnEdit()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var markdown = new ElMarkdown
            {
                Width = 520,
                Height = 320,
                Mode = ElMarkdownMode.Split,
                Source = BuildLongMarkdown(),
            };
            var window = Wpf.ShowOffscreen(markdown, 560, 360);
            try
            {
                Wpf.DoEvents();
                var viewer = Assert.IsType<FlowDocumentScrollViewer>(markdown.Template!.FindName(ElMarkdown.PartViewer, markdown));
                var source = Assert.IsType<TextBox>(markdown.Template!.FindName(ElMarkdown.PartSource, markdown));
                var previewScroll = FindVisualChild<ScrollViewer>(viewer);
                Assert.NotNull(previewScroll);
                Assert.True(source.ExtentHeight > source.ViewportHeight);

                // 源码滚到底部时，预览按比例同步滚动
                source.ScrollToEnd();
                Wpf.DoEvents();
                Assert.True(previewScroll!.ScrollableHeight > 0);
                Assert.True(previewScroll.VerticalOffset > 0, "源码滚动后预览应同步滚动");

                // 预览滚动后修改源码，重建文档时应保留预览滚动位置
                previewScroll.ScrollToVerticalOffset(120);
                Wpf.DoEvents();
                var before = previewScroll.VerticalOffset;
                Assert.True(before > 60);

                markdown.Source += "\n新增一段尾部内容。";
                Wpf.DoEvents();
                var after = FindVisualChild<ScrollViewer>(viewer);
                Assert.NotNull(after);
                Assert.True(after!.VerticalOffset > 60 && Math.Abs(after.VerticalOffset - before) < 5,
                    $"重建文档后应保持预览滚动位置，期望约 {before}，实际 {after.VerticalOffset}");
            }
            finally
            {
                window.Close();
            }
        });
    }
}
