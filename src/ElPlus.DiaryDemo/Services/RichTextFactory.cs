using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace ElPlus.DiaryDemo.Services;

/// <summary>用 FlowDocument 构造示例富文本，并与 <see cref="ElRichText"/> 的 RTF 存取格式保持一致。</summary>
public static class RichTextFactory
{
    /// <summary>生成默认字体样式的 FlowDocument。</summary>
    public static FlowDocument CreateDocument()
    {
        return new FlowDocument
        {
            FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
            FontSize = 14,
            PagePadding = new Thickness(0),
        };
    }

    /// <summary>把 FlowDocument 保存为 RTF 字符串（与 <see cref="ElRichText.GetRtf"/> 相同：RTF 字节按 UTF-8 解码）。</summary>
    public static string ToRtf(FlowDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var range = new TextRange(document.ContentStart, document.ContentEnd);
        using var stream = new MemoryStream();
        range.Save(stream, DataFormats.Rtf);
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    /// <summary>添加一段普通文本。</summary>
    public static Paragraph AddParagraph(FlowDocument document, string text, double? fontSize = null, bool bold = false)
    {
        var paragraph = new Paragraph { Margin = new Thickness(0, 0, 0, 8) };
        var run = new Run(text);
        if (fontSize is not null)
        {
            run.FontSize = fontSize.Value;
        }

        if (bold)
        {
            run.FontWeight = FontWeights.SemiBold;
        }

        paragraph.Inlines.Add(run);
        document.Blocks.Add(paragraph);
        return paragraph;
    }

    /// <summary>添加无序列表。</summary>
    public static void AddBullets(FlowDocument document, params string[] items)
    {
        var list = new List { MarkerStyle = TextMarkerStyle.Disc, Margin = new Thickness(0, 0, 0, 8) };
        foreach (var item in items)
        {
            list.ListItems.Add(new ListItem(new Paragraph(new Run(item)) { Margin = new Thickness(0) }));
        }

        document.Blocks.Add(list);
    }
}
