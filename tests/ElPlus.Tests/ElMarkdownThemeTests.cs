using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace ElPlus.Tests;

/// <summary>ElMarkdown 在主题切换后应使用新的主题画刷重建预览。</summary>
public class ElMarkdownThemeTests
{
    [Fact]
    public void TableBorder_ShouldFollowThemeChange()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var markdown = new ElMarkdown
            {
                Width = 460,
                Height = 260,
                Source = "| 组件 | 用途 |\n| --- | --- |\n| ElTree | 日记树 |\n\n```\ncode\n```",
            };
            var window = Wpf.ShowOffscreen(markdown, 500, 300);
            try
            {
                Wpf.DoEvents();
                var viewer = Assert.IsType<FlowDocumentScrollViewer>(markdown.Template!.FindName(ElMarkdown.PartViewer, markdown));
                var table = Assert.Single(viewer.Document!.Blocks.OfType<Table>());
                var lightBorder = Assert.IsType<SolidColorBrush>(table.BorderBrush).Color;
                var expectedLight = Assert.IsType<SolidColorBrush>(Application.Current!.FindResource("ElBrushBorderLighter")).Color;
                Assert.Equal(expectedLight, lightBorder);

                ElTheme.SetMode(ElThemeMode.Dark);
                Wpf.DoEvents();
                table = Assert.Single(viewer.Document!.Blocks.OfType<Table>());
                var darkBorder = Assert.IsType<SolidColorBrush>(table.BorderBrush).Color;
                var expectedDark = Assert.IsType<SolidColorBrush>(Application.Current!.FindResource("ElBrushBorderLighter")).Color;
                Assert.NotEqual(lightBorder, darkBorder);
                Assert.Equal(expectedDark, darkBorder);
            }
            finally
            {
                ElTheme.SetMode(ElThemeMode.Light);
                window.Close();
                Wpf.DoEvents();
            }
        });
    }
}
