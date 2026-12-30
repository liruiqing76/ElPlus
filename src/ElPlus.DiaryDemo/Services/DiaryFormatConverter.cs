using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ElPlus.DiaryDemo.Services;

/// <summary>
/// 富文本 <see cref="FlowDocument"/> 与 Markdown 源码之间的轻量互转。
/// 覆盖标题、段落、粗体 / 斜体 / 删除线 / 行内代码、链接、列表（含任务列表与嵌套）、引用、代码块、表格与本地图片。
/// </summary>
public static class DiaryFormatConverter
{
    private static readonly Regex HeadingRegex = new(@"^(#{1,6})\s+(.*)$", RegexOptions.Compiled);
    private static readonly Regex OrderedListRegex = new(@"^(\d+)\.\s+(.*)$", RegexOptions.Compiled);

    private readonly record struct ListItemLine(int Indent, bool Ordered, int Number, string Content);

    /// <summary>把富文本文档转换为 Markdown 源码。</summary>
    /// <param name="document">待转换的 FlowDocument。</param>
    /// <returns>Markdown 文本；空文档返回空字符串。</returns>
    public static string ToMarkdown(FlowDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var chunks = new List<string>();
        AppendBlocks(document.Blocks, chunks);
        return chunks.Count == 0 ? string.Empty : string.Join("\n\n", chunks).TrimEnd() + "\n";
    }

    /// <summary>把 Markdown 源码转换为富文本文档（使用与示例日记一致的默认字体样式）。</summary>
    /// <param name="markdown">Markdown 文本；null 或空白返回空文档。</param>
    /// <returns>转换后的 FlowDocument。</returns>
    public static FlowDocument ToFlowDocument(string? markdown)
    {
        var document = RichTextFactory.CreateDocument();
        if (string.IsNullOrWhiteSpace(markdown))
        {
            return document;
        }

        var lines = markdown.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n');
        var index = 0;
        while (index < lines.Length)
        {
            var line = lines[index];
            var trimmed = line.Trim();
            if (trimmed.Length == 0)
            {
                index++;
                continue;
            }

            if (trimmed.StartsWith("```", StringComparison.Ordinal))
            {
                index++;
                var code = new List<string>();
                while (index < lines.Length && !lines[index].TrimStart().StartsWith("```", StringComparison.Ordinal))
                {
                    code.Add(lines[index]);
                    index++;
                }

                if (index < lines.Length)
                {
                    index++;
                }

                var paragraph = new Paragraph { Margin = new Thickness(0, 0, 0, 8) };
                paragraph.Inlines.Add(new Run(string.Join("\n", code))
                {
                    FontFamily = new FontFamily("Consolas, Microsoft YaHei UI"),
                    FontSize = 13,
                });
                document.Blocks.Add(paragraph);
                continue;
            }

            var heading = HeadingRegex.Match(trimmed);
            if (heading.Success)
            {
                var level = heading.Groups[1].Value.Length;
                var size = level switch
                {
                    1 => 20d,
                    2 => 18d,
                    3 => 16d,
                    4 => 14d,
                    5 => 13d,
                    _ => 12d,
                };
                var paragraph = new Paragraph
                {
                    Margin = new Thickness(0, 4, 0, 8),
                    FontSize = size,
                    FontWeight = FontWeights.SemiBold,
                };
                AddInlines(paragraph.Inlines, heading.Groups[2].Value);
                document.Blocks.Add(paragraph);
                index++;
                continue;
            }

            if (IsHorizontalRule(trimmed))
            {
                index++;
                continue;
            }

            if (trimmed.StartsWith(">", StringComparison.Ordinal))
            {
                var quoted = new List<string>();
                while (index < lines.Length && lines[index].TrimStart().StartsWith(">", StringComparison.Ordinal))
                {
                    var content = lines[index].TrimStart()[1..];
                    quoted.Add(content.StartsWith(' ') ? content[1..] : content);
                    index++;
                }

                var paragraph = new Paragraph { Margin = new Thickness(12, 0, 0, 8) };
                paragraph.Inlines.Add(new Run("│ "));
                AddInlines(paragraph.Inlines, JoinParagraphLines(quoted));
                document.Blocks.Add(paragraph);
                continue;
            }

            if (TryParseListItem(line, out _))
            {
                var items = new List<ListItemLine>();
                while (index < lines.Length && TryParseListItem(lines[index], out var item))
                {
                    items.Add(item);
                    index++;
                }

                var itemIndex = 0;
                while (itemIndex < items.Count)
                {
                    document.Blocks.Add(BuildList(items, ref itemIndex));
                }

                continue;
            }

            if (IsTableStart(lines, index))
            {
                document.Blocks.Add(BuildTable(lines, ref index));
                continue;
            }

            var paragraphLines = new List<string> { trimmed };
            index++;
            while (index < lines.Length && !string.IsNullOrWhiteSpace(lines[index]) && !IsBlockStart(lines, index))
            {
                paragraphLines.Add(lines[index].Trim());
                index++;
            }

            var body = new Paragraph { Margin = new Thickness(0, 0, 0, 8) };
            AddInlines(body.Inlines, JoinParagraphLines(paragraphLines));
            document.Blocks.Add(body);
        }

        return document;
    }

    private static void AppendBlocks(BlockCollection blocks, List<string> chunks)
    {
        foreach (var block in blocks)
        {
            switch (block)
            {
                case Paragraph paragraph:
                    if (IsCodeParagraph(paragraph))
                    {
                        var rawCode = string.Concat(paragraph.Inlines.OfType<Run>().Select(r => r.Text));
                        if (!string.IsNullOrWhiteSpace(rawCode))
                        {
                            chunks.Add("```\n" + rawCode + "\n```");
                        }

                        break;
                    }

                    var text = InlinesToMarkdown(paragraph.Inlines).Trim();
                    if (text.Length == 0)
                    {
                        break;
                    }

                    if (text.StartsWith("│ ", StringComparison.Ordinal))
                    {
                        chunks.Add("> " + text[2..]);
                    }
                    else
                    {
                        chunks.Add(HeadingPrefix(paragraph) + text);
                    }

                    break;
                case List list:
                    var listText = ListToMarkdown(list, 0);
                    if (listText.Length > 0)
                    {
                        chunks.Add(listText);
                    }

                    break;
                case Section section:
                    AppendBlocks(section.Blocks, chunks);
                    break;
                case Table table:
                    var tableText = TableToMarkdown(table);
                    if (tableText.Length > 0)
                    {
                        chunks.Add(tableText);
                    }

                    break;
                case BlockUIContainer { Child: System.Windows.Controls.Image image }:
                    chunks.Add(ImageToMarkdown(image, string.Empty));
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

    private static string HeadingPrefix(Paragraph paragraph)
    {
        var size = paragraph.FontSize;
        foreach (var run in paragraph.Inlines.OfType<Run>())
        {
            if (!double.IsNaN(run.FontSize) && run.FontSize > size)
            {
                size = run.FontSize;
            }
        }

        return size >= 20 ? "# " : size >= 18 ? "## " : size >= 16 ? "### " : string.Empty;
    }

    private static string InlinesToMarkdown(
        InlineCollection inlines,
        bool inheritedBold = false,
        bool inheritedItalic = false,
        bool inheritedStrike = false)
    {
        var builder = new StringBuilder();
        foreach (var inline in inlines)
        {
            AppendInlineMarkdown(builder, inline, inheritedBold, inheritedItalic, inheritedStrike);
        }

        return builder.ToString();
    }

    private static void AppendInlineMarkdown(
        StringBuilder builder,
        Inline inline,
        bool inheritedBold = false,
        bool inheritedItalic = false,
        bool inheritedStrike = false)
    {
        switch (inline)
        {
            case LineBreak:
                builder.Append('\n');
                break;
            case Run run:
                var text = run.Text;
                if (text.Length == 0)
                {
                    break;
                }

                var formatted = text;
                if (run.FontFamily?.Source.StartsWith("Consolas", StringComparison.OrdinalIgnoreCase) == true)
                {
                    formatted = "`" + formatted + "`";
                }
                else if (!string.IsNullOrWhiteSpace(text))
                {
                    if (inheritedStrike || HasLocalDecoration(run, TextDecorationLocation.Strikethrough))
                    {
                        formatted = "~~" + formatted + "~~";
                    }

                    if (inheritedItalic || IsLocalItalic(run))
                    {
                        formatted = "*" + formatted + "*";
                    }

                    if (inheritedBold || IsLocalBold(run))
                    {
                        formatted = "**" + formatted + "**";
                    }
                }

                builder.Append(formatted);
                break;
            case Hyperlink link:
                var label = InlinesToMarkdown(link.Inlines, inheritedBold, inheritedItalic, inheritedStrike);
                var uri = link.NavigateUri?.ToString() ?? string.Empty;
                builder.Append('[').Append(label).Append("](").Append(uri).Append(')');
                break;
            case Span span:
                var spanBold = inheritedBold || IsLocalBold(span);
                var spanItalic = inheritedItalic || IsLocalItalic(span);
                var spanStrike = inheritedStrike || HasLocalDecoration(span, TextDecorationLocation.Strikethrough);
                foreach (var child in span.Inlines)
                {
                    AppendInlineMarkdown(builder, child, spanBold, spanItalic, spanStrike);
                }

                break;
            case InlineUIContainer { Child: System.Windows.Controls.Image image }:
                builder.Append(ImageToMarkdown(image, string.Empty));
                break;
        }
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

    private static string ImageToMarkdown(System.Windows.Controls.Image image, string alt)
    {
        var uri = (image.Source as System.Windows.Media.Imaging.BitmapImage)?.UriSource
            ?? (image.Source as System.Windows.Media.Imaging.BitmapFrame)?.BaseUri;
        var label = string.IsNullOrWhiteSpace(alt) ? "图片" : alt;
        return $"![{label}]({uri?.ToString() ?? string.Empty})";
    }

    private static string ListToMarkdown(List list, int indent)
    {
        var builder = new StringBuilder();
        var ordered = list.MarkerStyle == TextMarkerStyle.Decimal;
        var number = Math.Max(1, list.StartIndex);
        var indentText = new string(' ', indent * 2);
        foreach (var item in list.ListItems)
        {
            var first = true;
            foreach (var block in item.Blocks)
            {
                switch (block)
                {
                    case Paragraph paragraph:
                        var text = InlinesToMarkdown(paragraph.Inlines).Trim();
                        if (first && !ordered)
                        {
                            if (text.StartsWith("☐ ", StringComparison.Ordinal))
                            {
                                builder.Append(indentText).Append("- [ ] ").Append(text[2..]).Append('\n');
                            }
                            else if (text.StartsWith("☑ ", StringComparison.Ordinal))
                            {
                                builder.Append(indentText).Append("- [x] ").Append(text[2..]).Append('\n');
                            }
                            else
                            {
                                builder.Append(indentText).Append("- ").Append(text).Append('\n');
                            }
                        }
                        else if (first)
                        {
                            builder.Append(indentText).Append(number++).Append(". ").Append(text).Append('\n');
                        }
                        else
                        {
                            builder.Append(indentText).Append("  ").Append(text).Append('\n');
                        }

                        first = false;
                        break;
                    case List nested:
                        builder.Append(ListToMarkdown(nested, indent + 1));
                        break;
                }
            }
        }

        return builder.ToString().TrimEnd('\n');
    }

    private static string TableToMarkdown(Table table)
    {
        var rows = new List<List<string>>();
        foreach (var group in table.RowGroups)
        {
            foreach (var row in group.Rows)
            {
                var cells = row.Cells
                    .Select(cell => string.Join(" ", cell.Blocks.OfType<Paragraph>().Select(p => InlinesToMarkdown(p.Inlines).Trim())))
                    .Select(text => text.Replace("|", "\\|", StringComparison.Ordinal))
                    .ToList();
                rows.Add(cells);
            }
        }

        if (rows.Count == 0)
        {
            return string.Empty;
        }

        var columns = rows.Max(row => row.Count);
        var builder = new StringBuilder();
        for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            var row = rows[rowIndex];
            builder.Append("| ");
            for (var column = 0; column < columns; column++)
            {
                builder.Append(column < row.Count ? row[column] : string.Empty);
                builder.Append(column < columns - 1 ? " | " : " |");
            }

            builder.Append('\n');
            if (rowIndex == 0)
            {
                builder.Append('|');
                for (var column = 0; column < columns; column++)
                {
                    builder.Append(" --- |");
                }

                builder.Append('\n');
            }
        }

        return builder.ToString().TrimEnd('\n');
    }

    private static bool IsHorizontalRule(string trimmed) =>
        trimmed == "---" || trimmed == "***" || trimmed == "___" || trimmed == "————";

    private static bool IsBlockStart(string[] lines, int index)
    {
        var trimmed = lines[index].Trim();
        return trimmed.StartsWith("```", StringComparison.Ordinal)
            || IsHorizontalRule(trimmed)
            || HeadingRegex.IsMatch(trimmed)
            || trimmed.StartsWith(">", StringComparison.Ordinal)
            || TryParseListItem(lines[index], out _)
            || IsTableStart(lines, index);
    }

    private static bool IsTableStart(string[] lines, int index) =>
        index + 1 < lines.Length
        && lines[index].Contains('|')
        && IsTableSeparator(lines[index + 1]);

    private static bool IsTableSeparator(string line)
    {
        var trimmed = line.Trim();
        if (!trimmed.StartsWith('|') || !trimmed.EndsWith('|'))
        {
            return false;
        }

        var cells = SplitTableRow(trimmed);
        return cells.Count > 0 && cells.All(cell =>
        {
            var value = cell.Trim();
            if (value.StartsWith(':') || value.EndsWith(':'))
            {
                value = value.Trim(':');
            }

            return value.Length >= 3 && value.All(ch => ch == '-');
        });
    }

    private static List<string> SplitTableRow(string line)
    {
        var trimmed = line.Trim();
        if (trimmed.StartsWith('|'))
        {
            trimmed = trimmed[1..];
        }

        if (trimmed.EndsWith('|'))
        {
            trimmed = trimmed[..^1];
        }

        return trimmed.Split('|').Select(cell => cell.Trim()).ToList();
    }

    private static Table BuildTable(string[] lines, ref int index)
    {
        var rows = new List<List<string>> { SplitTableRow(lines[index]) };
        index += 2;
        while (index < lines.Length && !string.IsNullOrWhiteSpace(lines[index]) && lines[index].Contains('|'))
        {
            rows.Add(SplitTableRow(lines[index]));
            index++;
        }

        var columns = Math.Max(1, rows.Max(row => row.Count));
        var table = new Table { CellSpacing = 0, Margin = new Thickness(0, 0, 0, 8) };
        for (var column = 0; column < columns; column++)
        {
            table.Columns.Add(new TableColumn());
        }

        var group = new TableRowGroup();
        for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            var tableRow = new TableRow();
            for (var column = 0; column < columns; column++)
            {
                var text = column < rows[rowIndex].Count ? rows[rowIndex][column] : string.Empty;
                var paragraph = new Paragraph { Margin = new Thickness(4, 2, 4, 2) };
                if (rowIndex == 0)
                {
                    paragraph.FontWeight = FontWeights.SemiBold;
                }

                AddInlines(paragraph.Inlines, text);
                tableRow.Cells.Add(new TableCell(paragraph));
            }

            group.Rows.Add(tableRow);
        }

        table.RowGroups.Add(group);
        return table;
    }

    private static bool TryParseListItem(string line, out ListItemLine item)
    {
        item = default;
        if (string.IsNullOrWhiteSpace(line))
        {
            return false;
        }

        var indent = 0;
        var position = 0;
        while (position < line.Length && (line[position] == ' ' || line[position] == '\t'))
        {
            indent += line[position] == '\t' ? 4 : 1;
            position++;
        }

        var rest = line[position..];
        if (rest.StartsWith("- ", StringComparison.Ordinal) || rest.StartsWith("* ", StringComparison.Ordinal) || rest.StartsWith("+ ", StringComparison.Ordinal))
        {
            var content = rest[2..].Trim();
            if (content.StartsWith("[ ] ", StringComparison.Ordinal))
            {
                content = "☐ " + content[4..];
            }
            else if (content.StartsWith("[x] ", StringComparison.OrdinalIgnoreCase))
            {
                content = "☑ " + content[4..];
            }

            item = new ListItemLine(indent, false, 1, content);
            return true;
        }

        var match = OrderedListRegex.Match(rest);
        if (match.Success && int.TryParse(match.Groups[1].Value, out var number))
        {
            item = new ListItemLine(indent, true, number, match.Groups[2].Value.Trim());
            return true;
        }

        return false;
    }

    private static List BuildList(List<ListItemLine> items, ref int index)
    {
        var first = items[index];
        var list = new List
        {
            MarkerStyle = first.Ordered ? TextMarkerStyle.Decimal : TextMarkerStyle.Disc,
            StartIndex = first.Ordered ? Math.Max(1, first.Number) : 1,
            Margin = new Thickness(0, 0, 0, 8),
        };

        while (index < items.Count)
        {
            var current = items[index];
            if (current.Indent < first.Indent)
            {
                break;
            }

            if (current.Indent > first.Indent)
            {
                break;
            }

            if (current.Ordered != first.Ordered)
            {
                break;
            }

            index++;
            var paragraph = new Paragraph { Margin = new Thickness(0) };
            AddInlines(paragraph.Inlines, current.Content);
            var listItem = new ListItem(paragraph);
            while (index < items.Count && items[index].Indent > current.Indent)
            {
                listItem.Blocks.Add(BuildList(items, ref index));
            }

            list.ListItems.Add(listItem);
        }

        return list;
    }

    private static string JoinParagraphLines(IEnumerable<string> lines)
    {
        var builder = new StringBuilder();
        foreach (var line in lines)
        {
            if (builder.Length > 0)
            {
                var previous = builder[^1];
                var next = line.Length > 0 ? line[0] : '\0';
                if (!IsCjk(previous) && !IsCjk(next))
                {
                    builder.Append(' ');
                }
            }

            builder.Append(line);
        }

        return builder.ToString();
    }

    private static bool IsCjk(char ch) =>
        ch is >= '\u2E80' and <= '\u9FFF'
            or >= '\uF900' and <= '\uFAFF'
            or >= '\uFF00' and <= '\uFFEF';

    private static Inline? TryCreateImageInline(string alt, string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || !uri.IsFile || !File.Exists(uri.LocalPath))
        {
            return null;
        }

        try
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.UriSource = uri;
            bitmap.EndInit();
            bitmap.Freeze();
            return new InlineUIContainer(new System.Windows.Controls.Image { Source = bitmap, MaxHeight = 120 });
        }
        catch (Exception ex) when (ex is IOException or NotSupportedException or FormatException or UnauthorizedAccessException or ArgumentException)
        {
            return null;
        }
    }

    private static void AddInlines(InlineCollection target, string text)
    {
        AddInlines(target, text, bold: false, italic: false, strike: false);
    }

    private static void AddInlines(InlineCollection target, string text, bool bold, bool italic, bool strike)
    {
        var buffer = new StringBuilder();
        var index = 0;

        void Flush()
        {
            if (buffer.Length == 0)
            {
                return;
            }

            var run = new Run(buffer.ToString());
            if (bold)
            {
                run.FontWeight = FontWeights.SemiBold;
            }

            if (italic)
            {
                run.FontStyle = FontStyles.Italic;
            }

            if (strike)
            {
                run.TextDecorations = TextDecorations.Strikethrough;
            }

            target.Add(run);
            buffer.Clear();
        }

        while (index < text.Length)
        {
            if (text[index] == '`')
            {
                var end = text.IndexOf('`', index + 1);
                if (end > index + 1)
                {
                    Flush();
                    var code = new Run(text[(index + 1)..end])
                    {
                        FontFamily = new FontFamily("Consolas, Microsoft YaHei UI"),
                    };
                    if (bold)
                    {
                        code.FontWeight = FontWeights.SemiBold;
                    }

                    if (italic)
                    {
                        code.FontStyle = FontStyles.Italic;
                    }

                    if (strike)
                    {
                        code.TextDecorations = TextDecorations.Strikethrough;
                    }

                    target.Add(code);
                    index = end + 1;
                    continue;
                }
            }

            if (index + 1 < text.Length && text[index] == '*' && text[index + 1] == '*')
            {
                var end = text.IndexOf("**", index + 2, StringComparison.Ordinal);
                if (end > index + 2)
                {
                    Flush();
                    AddInlines(target, text[(index + 2)..end], bold: true, italic, strike);
                    index = end + 2;
                    continue;
                }
            }

            if (index + 1 < text.Length && text[index] == '~' && text[index + 1] == '~')
            {
                var end = text.IndexOf("~~", index + 2, StringComparison.Ordinal);
                if (end > index + 2)
                {
                    Flush();
                    AddInlines(target, text[(index + 2)..end], bold, italic, strike: true);
                    index = end + 2;
                    continue;
                }
            }

            if (text[index] == '*')
            {
                var end = text.IndexOf('*', index + 1);
                if (end > index + 1 && !(end + 1 < text.Length && text[end + 1] == '*'))
                {
                    Flush();
                    AddInlines(target, text[(index + 1)..end], bold, italic: true, strike);
                    index = end + 1;
                    continue;
                }
            }

            if (text[index] == '!' && index + 1 < text.Length && text[index + 1] == '[')
            {
                var imageClose = text.IndexOf(']', index + 2);
                if (imageClose > index + 1 && imageClose + 1 < text.Length && text[imageClose + 1] == '(')
                {
                    var imageEnd = text.IndexOf(')', imageClose + 2);
                    if (imageEnd > imageClose + 1)
                    {
                        Flush();
                        var alt = text[(index + 2)..imageClose];
                        var url = text[(imageClose + 2)..imageEnd].Trim();
                        var imageInline = TryCreateImageInline(alt, url);
                        if (imageInline is not null)
                        {
                            target.Add(imageInline);
                        }
                        else if (alt.Length > 0)
                        {
                            target.Add(new Run(alt));
                        }

                        index = imageEnd + 1;
                        continue;
                    }
                }
            }

            if (text[index] == '[')
            {
                var close = text.IndexOf(']', index + 1);
                if (close > index + 1 && close + 1 < text.Length && text[close + 1] == '(')
                {
                    var end = text.IndexOf(')', close + 2);
                    if (end > close + 1)
                    {
                        Flush();
                        var link = new Hyperlink();
                        AddInlines(link.Inlines, text[(index + 1)..close], bold, italic, strike);
                        var url = text[(close + 2)..end].Trim();
                        if (Uri.TryCreate(url, UriKind.Absolute, out var uri))
                        {
                            link.NavigateUri = uri;
                        }

                        target.Add(link);
                        index = end + 1;
                        continue;
                    }
                }
            }

            buffer.Append(text[index]);
            index++;
        }

        Flush();
    }
}
