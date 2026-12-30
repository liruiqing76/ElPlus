using System.Net;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ElPlus.DiaryDemo.Services;

/// <summary>把日记 FlowDocument 导出为带内联样式的独立 HTML 文档。</summary>
public static class DiaryHtmlExporter
{
    /// <summary>生成完整 HTML 文档字符串。</summary>
    /// <param name="title">文档标题（写入 &lt;title&gt; 与文内标题）。</param>
    /// <param name="document">日记正文文档。</param>
    /// <returns>UTF-8 编码的完整 HTML。</returns>
    public static string ToHtml(string? title, FlowDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var safeTitle = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(title) ? "ElPlus 日记" : title.Trim());
        var body = new StringBuilder();
        AppendBlocks(body, document.Blocks);

        return $$"""
            <!DOCTYPE html>
            <html lang="zh-CN">
            <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>{{safeTitle}}</title>
            <style>
            body{font-family:"Microsoft YaHei UI","Segoe UI",sans-serif;max-width:820px;margin:40px auto;padding:0 20px;line-height:1.75;color:#303133;background:#ffffff}
            h1,h2,h3{margin:1.1em 0 .5em;line-height:1.35}
            p{margin:0 0 .9em}
            blockquote{border-left:4px solid #dcdfe6;margin:1em 0;padding:.2em 1em;color:#606266}
            code{background:#f5f7fa;padding:.1em .35em;border-radius:3px;font-family:Consolas,"Courier New",monospace}
            pre{background:#f5f7fa;padding:12px 14px;border-radius:6px;overflow:auto}
            pre code{background:transparent;padding:0}
            table{border-collapse:collapse;margin:1em 0}
            th,td{border:1px solid #dcdfe6;padding:6px 10px;text-align:left;vertical-align:top}
            th{background:#f5f7fa;font-weight:600}
            img{max-width:100%;height:auto}
            a{color:#409eff}
            .title{font-size:1.8em;font-weight:700;margin:0 0 .8em}
            </style>
            </head>
            <body>
            <article>
            <h1 class="title">{{safeTitle}}</h1>
            {{body}}
            </article>
            </body>
            </html>
            """;
    }

    private static void AppendBlocks(StringBuilder builder, BlockCollection blocks)
    {
        foreach (var block in blocks)
        {
            switch (block)
            {
                case Paragraph paragraph:
                    if (IsCodeParagraph(paragraph))
                    {
                        var code = string.Concat(paragraph.Inlines.OfType<Run>().Select(r => r.Text));
                        builder.Append("<pre><code>")
                            .Append(WebUtility.HtmlEncode(code))
                            .Append("</code></pre>\n");
                        break;
                    }

                    var tag = ParagraphTag(paragraph);
                    builder.Append('<').Append(tag).Append('>');
                    AppendInlines(builder, paragraph.Inlines);
                    builder.Append("</").Append(tag).Append('>').Append('\n');
                    break;
                case List list:
                    AppendList(builder, list);
                    break;
                case Section section:
                    AppendBlocks(builder, section.Blocks);
                    break;
                case Table table:
                    AppendTable(builder, table);
                    break;
                case BlockUIContainer { Child: Image image }:
                    builder.Append("<p><img src=\"").Append(WebUtility.HtmlEncode(ImageSource(image))).Append("\" alt=\"图片\"></p>\n");
                    break;
            }
        }
    }

    private static string ParagraphTag(Paragraph paragraph)
    {
        var size = paragraph.FontSize;
        foreach (var run in paragraph.Inlines.OfType<Run>())
        {
            if (!double.IsNaN(run.FontSize) && run.FontSize > size)
            {
                size = run.FontSize;
            }
        }

        return size >= 18 ? "h2" : size >= 16 ? "h3" : "p";
    }

    private static void AppendInlines(
        StringBuilder builder,
        InlineCollection inlines,
        bool inheritedBold = false,
        bool inheritedItalic = false,
        bool inheritedUnderline = false,
        bool inheritedStrike = false)
    {
        foreach (var inline in inlines)
        {
            switch (inline)
            {
                case LineBreak:
                    builder.Append("<br>\n");
                    break;
                case Run run:
                    AppendRun(builder, run, inheritedBold, inheritedItalic, inheritedUnderline, inheritedStrike);
                    break;
                case Hyperlink link:
                    builder.Append("<a href=\"")
                        .Append(WebUtility.HtmlEncode(link.NavigateUri?.ToString() ?? string.Empty))
                        .Append("\">");
                    AppendInlines(builder, link.Inlines, inheritedBold, inheritedItalic, inheritedUnderline, inheritedStrike);
                    builder.Append("</a>");
                    break;
                case Span span:
                    AppendInlines(
                        builder,
                        span.Inlines,
                        IsLocalBold(span) || inheritedBold,
                        IsLocalItalic(span) || inheritedItalic,
                        HasLocalDecoration(span, TextDecorationLocation.Underline) || inheritedUnderline,
                        HasLocalDecoration(span, TextDecorationLocation.Strikethrough) || inheritedStrike);
                    break;
                case InlineUIContainer { Child: Image image }:
                    builder.Append("<img src=\"")
                        .Append(WebUtility.HtmlEncode(ImageSource(image)))
                        .Append("\" alt=\"图片\">");
                    break;
            }
        }
    }

    private static bool IsCodeParagraph(Paragraph paragraph)
    {
        var runs = paragraph.Inlines.OfType<Run>().Where(r => !string.IsNullOrEmpty(r.Text)).ToList();
        return runs.Count > 0
            && runs.All(r => r.FontFamily?.Source.StartsWith("Consolas", StringComparison.OrdinalIgnoreCase) == true);
    }

    private static bool IsLocalBold(TextElement element)
    {
        var local = element.ReadLocalValue(TextElement.FontWeightProperty);
        return local is FontWeight weight && weight.ToOpenTypeWeight() >= FontWeights.SemiBold.ToOpenTypeWeight();
    }

    private static bool IsLocalItalic(TextElement element) =>
        element.ReadLocalValue(TextElement.FontStyleProperty) is FontStyle style && style == FontStyles.Italic;

    private static bool HasLocalDecoration(TextElement element, TextDecorationLocation location)
    {
        var local = element.ReadLocalValue(Inline.TextDecorationsProperty);
        return local is TextDecorationCollection decorations
            && decorations.Any(d => d.Location == location);
    }

    private static void AppendRun(
        StringBuilder builder,
        Run run,
        bool inheritedBold,
        bool inheritedItalic,
        bool inheritedUnderline,
        bool inheritedStrike)
    {
        var text = WebUtility.HtmlEncode(run.Text);
        if (text.Length == 0)
        {
            return;
        }

        text = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\n", "<br>\n", StringComparison.Ordinal);
        var isCode = run.FontFamily?.Source.StartsWith("Consolas", StringComparison.OrdinalIgnoreCase) == true;
        var isBold = inheritedBold || IsLocalBold(run);
        var isItalic = inheritedItalic || IsLocalItalic(run);
        var hasUnderline = inheritedUnderline || HasLocalDecoration(run, TextDecorationLocation.Underline);
        var hasStrike = inheritedStrike || HasLocalDecoration(run, TextDecorationLocation.Strikethrough);

        if (isCode)
        {
            builder.Append("<code>");
        }

        if (isBold)
        {
            builder.Append("<strong>");
        }

        if (isItalic)
        {
            builder.Append("<em>");
        }

        if (hasUnderline)
        {
            builder.Append("<u>");
        }

        if (hasStrike)
        {
            builder.Append("<del>");
        }

        builder.Append(text);

        if (hasStrike)
        {
            builder.Append("</del>");
        }

        if (hasUnderline)
        {
            builder.Append("</u>");
        }

        if (isItalic)
        {
            builder.Append("</em>");
        }

        if (isBold)
        {
            builder.Append("</strong>");
        }

        if (isCode)
        {
            builder.Append("</code>");
        }
    }

    private static void AppendList(StringBuilder builder, List list)
    {
        var ordered = list.MarkerStyle == TextMarkerStyle.Decimal;
        builder.Append(ordered ? "<ol>" : "<ul>").Append('\n');
        foreach (var item in list.ListItems)
        {
            builder.Append("<li>");
            var first = true;
            foreach (var block in item.Blocks)
            {
                switch (block)
                {
                    case Paragraph paragraph:
                        if (first)
                        {
                            AppendInlines(builder, paragraph.Inlines);
                        }
                        else
                        {
                            builder.Append("<p>");
                            AppendInlines(builder, paragraph.Inlines);
                            builder.Append("</p>");
                        }

                        first = false;
                        break;
                    case List nested:
                        builder.Append('\n');
                        AppendList(builder, nested);
                        break;
                }
            }

            builder.Append("</li>\n");
        }

        builder.Append(ordered ? "</ol>\n" : "</ul>\n");
    }

    private static void AppendTable(StringBuilder builder, Table table)
    {
        var rows = new List<List<TableCell>>();
        foreach (var group in table.RowGroups)
        {
            foreach (var row in group.Rows)
            {
                rows.Add(row.Cells.ToList());
            }
        }

        if (rows.Count == 0)
        {
            return;
        }

        builder.Append("<table>\n");
        for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            builder.Append("<tr>");
            var tag = rowIndex == 0 ? "th" : "td";
            foreach (var cell in rows[rowIndex])
            {
                builder.Append('<').Append(tag).Append('>');
                var paragraphs = cell.Blocks.OfType<Paragraph>().ToList();
                for (var i = 0; i < paragraphs.Count; i++)
                {
                    if (i > 0)
                    {
                        builder.Append("<br>");
                    }

                    AppendInlines(builder, paragraphs[i].Inlines);
                }

                builder.Append("</").Append(tag).Append('>');
            }

            builder.Append("</tr>\n");
        }

        builder.Append("</table>\n");
    }

    private static string ImageSource(Image image)
    {
        var uri = (image.Source as BitmapImage)?.UriSource ?? (image.Source as BitmapFrame)?.BaseUri;
        return uri?.AbsoluteUri ?? string.Empty;
    }
}
