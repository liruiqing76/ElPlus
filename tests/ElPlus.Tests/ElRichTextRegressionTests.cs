using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace ElPlus.Tests;

/// <summary>ElRichText 占位文案与主题前景色的回归测试。</summary>
public class ElRichTextRegressionTests
{
    private static string BuildRtf(Action<FlowDocument>? configure = null)
    {
        var document = new FlowDocument();
        configure?.Invoke(document);
        var range = new TextRange(document.ContentStart, document.ContentEnd);
        using var stream = new MemoryStream();
        range.Save(stream, DataFormats.Rtf);
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    private static IEnumerable<Run> EnumerateRuns(DependencyObject root)
    {
        foreach (var child in LogicalTreeHelper.GetChildren(root))
        {
            if (child is Run run)
            {
                yield return run;
            }
            else if (child is TextElement element)
            {
                foreach (var nested in EnumerateRuns(element))
                {
                    yield return nested;
                }
            }
        }
    }

    [Fact]
    public void Placeholder_ShouldHideWhenTextPresent_AndShowWhenEmpty()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var editor = new ElRichText { Width = 400, Height = 200 };
            var window = Wpf.ShowOffscreen(editor, 440, 240);
            try
            {
                Wpf.DoEvents();
                var placeholder = Assert.IsType<TextBlock>(editor.Template!.FindName("PART_Placeholder", editor));
                Assert.Equal(Visibility.Visible, placeholder.Visibility);

                editor.Text = "已有正文";
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, placeholder.Visibility);

                editor.Text = string.Empty;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, placeholder.Visibility);

                editor.SetRtf(BuildRtf(doc => doc.Blocks.Add(new Paragraph(new Run("RTF 正文")))));
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, placeholder.Visibility);

                ElTheme.SetMode(ElThemeMode.Dark);
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, placeholder.Visibility);
            }
            finally
            {
                ElTheme.SetMode(ElThemeMode.Light);
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void LoadedRtf_DefaultBlackText_ShouldFollowTheme_ButKeepExplicitColor()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var editor = new ElRichText { Width = 400, Height = 200 };
            var window = Wpf.ShowOffscreen(editor, 440, 240);
            try
            {
                Wpf.DoEvents();
                var rtf = BuildRtf(doc =>
                {
                    var paragraph = new Paragraph();
                    paragraph.Inlines.Add(new Run("自动文字"));
                    paragraph.Inlines.Add(new Run("蓝色文字") { Foreground = Brushes.Blue });
                    doc.Blocks.Add(paragraph);
                });
                editor.SetRtf(rtf);
                Wpf.DoEvents();

                var rich = Assert.IsType<RichTextBox>(editor.Template!.FindName(ElRichText.PartEditor, editor));
                var runs = EnumerateRuns(rich.Document).ToList();
                Assert.Equal(2, runs.Count);
                var autoRun = runs.Single(r => r.Text == "自动文字");
                var blueRun = runs.Single(r => r.Text == "蓝色文字");

                // 显式蓝色保留；默认黑色清掉本地值，继承控件主题前景色
                var lightForeground = Assert.IsAssignableFrom<SolidColorBrush>(editor.Foreground).Color;
                var autoRange = new TextRange(autoRun.ContentStart, autoRun.ContentEnd);
                var blueRange = new TextRange(blueRun.ContentStart, blueRun.ContentEnd);
                Assert.Equal(DependencyProperty.UnsetValue, autoRun.ReadLocalValue(TextElement.ForegroundProperty));
                Assert.Equal(Colors.Blue, Assert.IsType<SolidColorBrush>(blueRange.GetPropertyValue(TextElement.ForegroundProperty)).Color);
                Assert.Equal(lightForeground, Assert.IsType<SolidColorBrush>(autoRange.GetPropertyValue(TextElement.ForegroundProperty)).Color);

                ElTheme.SetMode(ElThemeMode.Dark);
                Wpf.DoEvents();
                var darkForeground = Assert.IsAssignableFrom<SolidColorBrush>(editor.Foreground).Color;
                Assert.NotEqual(lightForeground, darkForeground);
                Assert.Equal(darkForeground, Assert.IsType<SolidColorBrush>(autoRange.GetPropertyValue(TextElement.ForegroundProperty)).Color);
                Assert.Equal(Colors.Blue, Assert.IsType<SolidColorBrush>(blueRange.GetPropertyValue(TextElement.ForegroundProperty)).Color);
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
