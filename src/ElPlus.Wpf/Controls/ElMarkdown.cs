using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace ElPlus;

/// <summary>Markdown 组件显示模式。</summary>
public enum ElMarkdownMode
{
    /// <summary>仅渲染预览（默认）。</summary>
    Preview,

    /// <summary>仅显示源码编辑框。</summary>
    Edit,

    /// <summary>左右分屏：左侧源码编辑，右侧实时预览。</summary>
    Split,
}

/// <summary>
/// Markdown 编辑与渲染组件，基于 WPF <see cref="FlowDocument"/>。
/// 用法：<c>&lt;el:ElMarkdown Source="{Binding Markdown, Mode=TwoWay}" Mode="Split" /&gt;</c>。
/// <para>
/// 支持标题（# ~ ######）、段落、粗体、斜体、删除线、行内代码、链接、图片链接、无序 / 有序 / 任务列表、
/// 引用、围栏代码块、分隔线与表格；<see cref="Mode"/> 支持预览 / 编辑 / 分屏，
/// 编辑态工具栏可插入常用 Markdown 语法，<see cref="Source"/> 双向绑定默认开启。
/// 流式场景可设置 <see cref="IsStreaming"/> 并用 <see cref="AppendChunk"/> 分块追加，预览末尾会显示光标并自动滚底；
/// 围栏代码块显示语言标签与“复制”链接，复制成功触发 <see cref="CodeCopied"/>。
/// </para>
/// </summary>
[TemplatePart(Name = PartViewer, Type = typeof(FlowDocumentScrollViewer))]
[TemplatePart(Name = PartSource, Type = typeof(TextBox))]
[TemplatePart(Name = PartToolbar, Type = typeof(Border))]
[TemplatePart(Name = PartModePreview, Type = typeof(Button))]
[TemplatePart(Name = PartModeEdit, Type = typeof(Button))]
[TemplatePart(Name = PartModeSplit, Type = typeof(Button))]
[TemplatePart(Name = PartH1, Type = typeof(Button))]
[TemplatePart(Name = PartH2, Type = typeof(Button))]
[TemplatePart(Name = PartBold, Type = typeof(Button))]
[TemplatePart(Name = PartItalic, Type = typeof(Button))]
[TemplatePart(Name = PartCode, Type = typeof(Button))]
[TemplatePart(Name = PartQuote, Type = typeof(Button))]
[TemplatePart(Name = PartList, Type = typeof(Button))]
[TemplatePart(Name = PartLink, Type = typeof(Button))]
public class ElMarkdown : Control
{
    /// <summary>文档查看器部件名。</summary>
    public const string PartViewer = "PART_Viewer";

    /// <summary>源码编辑框部件名。</summary>
    public const string PartSource = "PART_Source";

    /// <summary>工具栏部件名。</summary>
    public const string PartToolbar = "PART_Toolbar";

    /// <summary>预览模式按钮部件名。</summary>
    public const string PartModePreview = "PART_ModePreview";

    /// <summary>编辑模式按钮部件名。</summary>
    public const string PartModeEdit = "PART_ModeEdit";

    /// <summary>分屏模式按钮部件名。</summary>
    public const string PartModeSplit = "PART_ModeSplit";

    /// <summary>一级标题按钮部件名。</summary>
    public const string PartH1 = "PART_H1";

    /// <summary>二级标题按钮部件名。</summary>
    public const string PartH2 = "PART_H2";

    /// <summary>粗体按钮部件名。</summary>
    public const string PartBold = "PART_Bold";

    /// <summary>斜体按钮部件名。</summary>
    public const string PartItalic = "PART_Italic";

    /// <summary>行内代码按钮部件名。</summary>
    public const string PartCode = "PART_Code";

    /// <summary>引用按钮部件名。</summary>
    public const string PartQuote = "PART_Quote";

    /// <summary>列表按钮部件名。</summary>
    public const string PartList = "PART_List";

    /// <summary>链接按钮部件名。</summary>
    public const string PartLink = "PART_Link";

    /// <summary>Markdown 源文本（双向绑定默认开启），默认空字符串。</summary>
    public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
        nameof(Source),
        typeof(string),
        typeof(ElMarkdown),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSourceChanged));

    /// <summary>是否处于流式输出状态，默认 false；为 true 时预览末尾追加光标“▍”，隐藏编辑工具栏的格式插入按钮，并在追加内容时自动滚动到底部。</summary>
    public static readonly DependencyProperty IsStreamingProperty = DependencyProperty.Register(
        nameof(IsStreaming),
        typeof(bool),
        typeof(ElMarkdown),
        new FrameworkPropertyMetadata(false, OnStreamingChanged));

    /// <summary>显示模式，默认 <see cref="ElMarkdownMode.Preview"/>。</summary>
    public static readonly DependencyProperty ModeProperty = DependencyProperty.Register(
        nameof(Mode),
        typeof(ElMarkdownMode),
        typeof(ElMarkdown),
        new FrameworkPropertyMetadata(ElMarkdownMode.Preview));

    /// <summary>源码编辑框是否只读，默认 false。</summary>
    public static readonly DependencyProperty IsReadOnlyProperty = DependencyProperty.Register(
        nameof(IsReadOnly),
        typeof(bool),
        typeof(ElMarkdown),
        new FrameworkPropertyMetadata(false));

    /// <summary>预览模式按钮文案，默认取当前语言包的「预览」。</summary>
    public static readonly DependencyProperty PreviewTextProperty = DependencyProperty.Register(
        nameof(PreviewText),
        typeof(string),
        typeof(ElMarkdown),
        new FrameworkPropertyMetadata(string.Empty));

    /// <summary>编辑模式按钮文案，默认取当前语言包的「编辑」。</summary>
    public static readonly DependencyProperty EditTextProperty = DependencyProperty.Register(
        nameof(EditText),
        typeof(string),
        typeof(ElMarkdown),
        new FrameworkPropertyMetadata(string.Empty));

    /// <summary>分屏模式按钮文案，默认取当前语言包的「分屏」。</summary>
    public static readonly DependencyProperty SplitTextProperty = DependencyProperty.Register(
        nameof(SplitText),
        typeof(string),
        typeof(ElMarkdown),
        new FrameworkPropertyMetadata(string.Empty));

    private FlowDocumentScrollViewer? _viewer;
    private TextBox? _sourceBox;
    private readonly List<(Button Button, RoutedEventHandler Handler)> _handlers = new();

    static ElMarkdown()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElMarkdown), new FrameworkPropertyMetadata(typeof(ElMarkdown)));
    }

    /// <summary>Markdown 源文本（双向绑定默认开启），默认空字符串。</summary>
    public string Source
    {
        get => (string?)GetValue(SourceProperty) ?? string.Empty;
        set => SetValue(SourceProperty, value ?? string.Empty);
    }

    /// <summary>是否处于流式输出状态，默认 false。</summary>
    public bool IsStreaming
    {
        get => (bool)GetValue(IsStreamingProperty);
        set => SetValue(IsStreamingProperty, value);
    }

    /// <summary>显示模式，默认 <see cref="ElMarkdownMode.Preview"/>。</summary>
    public ElMarkdownMode Mode
    {
        get => (ElMarkdownMode)GetValue(ModeProperty);
        set => SetValue(ModeProperty, value);
    }

    /// <summary>源码编辑框是否只读，默认 false。</summary>
    public bool IsReadOnly
    {
        get => (bool)GetValue(IsReadOnlyProperty);
        set => SetValue(IsReadOnlyProperty, value);
    }

    /// <summary>预览模式按钮文案，默认取当前语言包的「预览」。</summary>
    public string PreviewText
    {
        get => ElLocale.ReadDefaultText(this, PreviewTextProperty, "el.markdown.preview");
        set => SetValue(PreviewTextProperty, value);
    }

    /// <summary>编辑模式按钮文案，默认取当前语言包的「编辑」。</summary>
    public string EditText
    {
        get => ElLocale.ReadDefaultText(this, EditTextProperty, "el.markdown.edit");
        set => SetValue(EditTextProperty, value);
    }

    /// <summary>分屏模式按钮文案，默认取当前语言包的「分屏」。</summary>
    public string SplitText
    {
        get => ElLocale.ReadDefaultText(this, SplitTextProperty, "el.markdown.split");
        set => SetValue(SplitTextProperty, value);
    }

    /// <summary>用户点击代码块“复制”链接且剪贴板写入成功时触发，携带被复制的代码与语言标识；剪贴板写入失败时不触发。</summary>
    public event EventHandler<ElMarkdownCodeEventArgs>? CodeCopied;

    /// <summary>分块追加 Markdown 源文本并刷新预览；空或 null 文本忽略，流式状态下自动滚动到底部。</summary>
    /// <param name="chunk">要追加的文本分块。</param>
    public void AppendChunk(string? chunk)
    {
        if (string.IsNullOrEmpty(chunk))
        {
            return;
        }

        SetCurrentValue(SourceProperty, Source + chunk);
        if (IsStreaming)
        {
            ScrollToEnd();
        }
    }

    /// <summary>清空 Markdown 源文本并刷新预览。</summary>
    public void Clear() => SetCurrentValue(SourceProperty, string.Empty);

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        foreach (var (button, handler) in _handlers)
        {
            button.Click -= handler;
        }

        _handlers.Clear();
        base.OnApplyTemplate();
        ElLocale.ApplyDefaultText(this, PreviewTextProperty, "el.markdown.preview");
        ElLocale.ApplyDefaultText(this, EditTextProperty, "el.markdown.edit");
        ElLocale.ApplyDefaultText(this, SplitTextProperty, "el.markdown.split");
        _viewer = GetTemplateChild(PartViewer) as FlowDocumentScrollViewer;
        _sourceBox = GetTemplateChild(PartSource) as TextBox;
        Attach(PartModePreview, (_, _) => Mode = ElMarkdownMode.Preview);
        Attach(PartModeEdit, (_, _) => Mode = ElMarkdownMode.Edit);
        Attach(PartModeSplit, (_, _) => Mode = ElMarkdownMode.Split);
        Attach(PartH1, (_, _) => PrefixLine("# "));
        Attach(PartH2, (_, _) => PrefixLine("## "));
        Attach(PartBold, (_, _) => WrapSelection("**", "**", "粗体"));
        Attach(PartItalic, (_, _) => WrapSelection("*", "*", "斜体"));
        Attach(PartCode, (_, _) => WrapSelection("`", "`", "code"));
        Attach(PartQuote, (_, _) => PrefixLine("> "));
        Attach(PartList, (_, _) => PrefixLine("- "));
        Attach(PartLink, (_, _) => WrapSelection("[", "](https://example.com)", "链接"));
        Render();
    }

    private void Attach(string partName, RoutedEventHandler handler)
    {
        if (GetTemplateChild(partName) is not Button button)
        {
            return;
        }

        button.Click += handler;
        _handlers.Add((button, handler));
    }

    private static void OnSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElMarkdown)d).Render();

    private static void OnStreamingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var markdown = (ElMarkdown)d;
        markdown.Render();
        if (markdown.IsStreaming)
        {
            markdown.ScrollToEnd();
        }
    }

    private void Render()
    {
        if (_viewer is null)
        {
            return;
        }

        _viewer.Document = BuildDocument(Source);
        if (IsStreaming)
        {
            ScrollToEnd();
        }
    }

    private void ScrollToEnd()
    {
        var viewer = _viewer;
        if (viewer is null)
        {
            return;
        }

        viewer.Dispatcher.BeginInvoke(
            new Action(() =>
            {
                if (!IsStreaming)
                {
                    return;
                }

                FindVisualChild<ScrollViewer>(viewer)?.ScrollToEnd();
            }),
            DispatcherPriority.Background);
    }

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

    private void CopyCode(string code, string? language)
    {
        if (ElCopyableText.TryCopy(code))
        {
            CodeCopied?.Invoke(this, new ElMarkdownCodeEventArgs(code, language));
        }
    }

    private void WrapSelection(string prefix, string suffix, string placeholder)
    {
        if (_sourceBox is null)
        {
            return;
        }

        var text = _sourceBox.Text ?? string.Empty;
        var start = Math.Clamp(_sourceBox.SelectionStart, 0, text.Length);
        var length = Math.Clamp(_sourceBox.SelectionLength, 0, text.Length - start);
        var selected = text.Substring(start, length);
        if (selected.Length == 0)
        {
            selected = placeholder;
        }

        var next = text[..start] + prefix + selected + suffix + text[(start + length)..];
        ApplySource(next, start + prefix.Length + selected.Length + suffix.Length);
    }

    private void PrefixLine(string prefix)
    {
        if (_sourceBox is null)
        {
            return;
        }

        var text = _sourceBox.Text ?? string.Empty;
        var caret = Math.Clamp(_sourceBox.CaretIndex, 0, text.Length);
        var lineStart = text.LastIndexOf('\n', Math.Max(0, caret - 1)) + 1;
        var next = text[..lineStart] + prefix + text[lineStart..];
        ApplySource(next, caret + prefix.Length);
    }

    private void ApplySource(string next, int caret)
    {
        if (_sourceBox is null)
        {
            return;
        }

        _sourceBox.Text = next;
        SetCurrentValue(SourceProperty, next);
        _sourceBox.CaretIndex = Math.Clamp(caret, 0, next.Length);
        _sourceBox.Focus();
    }

    private FlowDocument BuildDocument(string markdown)
    {
        var document = new FlowDocument
        {
            PagePadding = new Thickness(0),
            FontSize = ReadFontSize("ElMarkdownFontSize", 14d),
            FontFamily = TryFindResource("ElFontFamily") as FontFamily ?? FontFamily,
        };

        var lines = markdown.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        var index = 0;
        while (index < lines.Length)
        {
            var trimmed = lines[index].Trim();
            if (trimmed.Length == 0)
            {
                index++;
                continue;
            }

            if (trimmed.StartsWith("```", StringComparison.Ordinal))
            {
                var info = trimmed[3..].Trim();
                var language = info.Length == 0
                    ? null
                    : info.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
                var codeLines = new List<string>();
                index++;
                while (index < lines.Length && !lines[index].Trim().StartsWith("```", StringComparison.Ordinal))
                {
                    codeLines.Add(lines[index]);
                    index++;
                }

                index++;
                document.Blocks.Add(BuildCodeBlock(string.Join(Environment.NewLine, codeLines), language));
                continue;
            }

            if (IsHorizontalRule(trimmed))
            {
                var rule = new Paragraph
                {
                    Margin = new Thickness(0, 8, 0, 8),
                    BorderBrush = TryFindResource("ElBrushBorderLighter") as Brush,
                    BorderThickness = new Thickness(0, 0, 0, 1),
                };
                document.Blocks.Add(rule);
                index++;
                continue;
            }

            if (trimmed.StartsWith("|", StringComparison.Ordinal) && index + 1 < lines.Length && IsTableSeparator(lines[index + 1]))
            {
                var header = SplitTableRow(lines[index]);
                var rows = new List<List<string>>();
                index += 2;
                while (index < lines.Length && lines[index].Trim().StartsWith("|", StringComparison.Ordinal))
                {
                    rows.Add(SplitTableRow(lines[index]));
                    index++;
                }

                document.Blocks.Add(BuildTable(header, rows));
                continue;
            }

            if (trimmed.StartsWith("#", StringComparison.Ordinal))
            {
                var level = 0;
                while (level < trimmed.Length && level < 6 && trimmed[level] == '#')
                {
                    level++;
                }

                var text = trimmed[level..].Trim();
                var sizeToken = level switch
                {
                    1 => "ElFontSizeExtraLarge",
                    2 => "ElFontSizeLarge",
                    3 => "ElFontSizeMedium",
                    _ => "ElFontSizeBase",
                };
                var heading = new Paragraph
                {
                    FontSize = ReadFontSize(sizeToken, 16d),
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 8, 0, 4),
                };
                AddInlines(heading.Inlines, text);
                document.Blocks.Add(heading);
                index++;
                continue;
            }

            if (trimmed.StartsWith(">", StringComparison.Ordinal))
            {
                var quote = new Paragraph
                {
                    Margin = new Thickness(12, 4, 0, 8),
                    FontStyle = FontStyles.Italic,
                };
                AddInlines(quote.Inlines, trimmed[1..].Trim());
                document.Blocks.Add(quote);
                index++;
                continue;
            }

            if (IsUnorderedListItem(trimmed))
            {
                var list = new List { MarkerStyle = TextMarkerStyle.Disc, Margin = new Thickness(0, 4, 0, 8) };
                while (index < lines.Length)
                {
                    var itemLine = lines[index].Trim();
                    if (!IsUnorderedListItem(itemLine))
                    {
                        break;
                    }

                    var content = itemLine[2..].Trim();
                    var item = new ListItem(new Paragraph());
                    var paragraph = (Paragraph)item.Blocks.FirstBlock;
                    if (content.StartsWith("[ ] ", StringComparison.Ordinal))
                    {
                        paragraph.Inlines.Add(new Run("☐ "));
                        content = content[4..];
                    }
                    else if (content.StartsWith("[x] ", StringComparison.OrdinalIgnoreCase))
                    {
                        paragraph.Inlines.Add(new Run("☑ "));
                        content = content[4..];
                    }

                    AddInlines(paragraph.Inlines, content);
                    list.ListItems.Add(item);
                    index++;
                }

                document.Blocks.Add(list);
                continue;
            }

            if (trimmed.Length > 2 && char.IsDigit(trimmed[0]) && trimmed[1] == '.' && trimmed[2] == ' ')
            {
                var list = new List { MarkerStyle = TextMarkerStyle.Decimal, Margin = new Thickness(0, 4, 0, 8) };
                while (index < lines.Length)
                {
                    var itemLine = lines[index].Trim();
                    if (itemLine.Length <= 2 || !char.IsDigit(itemLine[0]) || itemLine[1] != '.' || itemLine[2] != ' ')
                    {
                        break;
                    }

                    var item = new ListItem(new Paragraph());
                    AddInlines(((Paragraph)item.Blocks.FirstBlock).Inlines, itemLine[3..].Trim());
                    list.ListItems.Add(item);
                    index++;
                }

                document.Blocks.Add(list);
                continue;
            }

            var paragraphLine = new Paragraph { Margin = new Thickness(0, 0, 0, 8) };
            AddInlines(paragraphLine.Inlines, trimmed);
            document.Blocks.Add(paragraphLine);
            index++;
        }

        if (IsStreaming)
        {
            var cursor = new Run("▍")
            {
                Foreground = TryFindResource("ElBrushPrimary") as Brush,
            };
            if (document.Blocks.LastBlock is Paragraph last)
            {
                last.Inlines.Add(cursor);
            }
            else
            {
                var cursorParagraph = new Paragraph { Margin = new Thickness(0) };
                cursorParagraph.Inlines.Add(cursor);
                document.Blocks.Add(cursorParagraph);
            }
        }

        return document;
    }

    private Paragraph BuildCodeBlock(string code, string? language)
    {
        var mono = TryFindResource("ElFontFamilyMono") as FontFamily ?? FontFamily;
        var codeParagraph = new Paragraph
        {
            FontFamily = mono,
            FontSize = ReadFontSize("ElFontSizeSmall", 13d),
            Margin = new Thickness(0, 4, 0, 8),
        };

        var headerFontSize = ReadFontSize("ElFontSizeExtraSmall", 12d);
        if (!string.IsNullOrEmpty(language))
        {
            codeParagraph.Inlines.Add(new Run(language)
            {
                FontFamily = TryFindResource("ElFontFamily") as FontFamily ?? FontFamily,
                FontSize = headerFontSize,
                Foreground = TryFindResource("ElBrushTextSecondary") as Brush,
                FontWeight = FontWeights.Medium,
            });
            codeParagraph.Inlines.Add(new Run("  "));
        }

        var copyLink = new Hyperlink(new Run("复制"))
        {
            FontFamily = TryFindResource("ElFontFamily") as FontFamily ?? FontFamily,
            FontSize = headerFontSize,
            Foreground = TryFindResource("ElBrushPrimary") as Brush,
            FontWeight = FontWeights.Medium,
            Cursor = Cursors.Hand,
            TextDecorations = null,
        };
        copyLink.Click += (_, _) => CopyCode(code, language);
        codeParagraph.Inlines.Add(copyLink);
        codeParagraph.Inlines.Add(new LineBreak());
        codeParagraph.Inlines.Add(new Run(code));
        return codeParagraph;
    }

    private static bool IsHorizontalRule(string trimmed) =>
        trimmed.Length >= 3 && (trimmed.All(c => c == '-') || trimmed.All(c => c == '*') || trimmed.All(c => c == '_'));

    private static bool IsUnorderedListItem(string trimmed) =>
        trimmed.StartsWith("- ", StringComparison.Ordinal) || trimmed.StartsWith("* ", StringComparison.Ordinal);

    private static bool IsTableSeparator(string line)
    {
        var trimmed = line.Trim().Trim('|');
        if (trimmed.Length == 0)
        {
            return false;
        }

        return trimmed.All(c => c is '-' or ':' or '|' or ' ');
    }

    private static List<string> SplitTableRow(string line) =>
        line.Trim().Trim('|').Split('|').Select(cell => cell.Trim()).ToList();

    private Table BuildTable(List<string> header, List<List<string>> rows)
    {
        var borderBrush = TryFindResource("ElBrushBorderLighter") as Brush;
        var table = new Table
        {
            CellSpacing = 0,
            Margin = new Thickness(0, 4, 0, 8),
            BorderBrush = borderBrush,
            BorderThickness = new Thickness(1),
        };
        var columnCount = Math.Max(header.Count, rows.Count == 0 ? 0 : rows.Max(row => row.Count));
        for (var i = 0; i < columnCount; i++)
        {
            table.Columns.Add(new TableColumn());
        }

        var group = new TableRowGroup();
        table.RowGroups.Add(group);
        group.Rows.Add(BuildTableRow(header, columnCount, borderBrush, true));
        foreach (var row in rows)
        {
            group.Rows.Add(BuildTableRow(row, columnCount, borderBrush, false));
        }

        return table;
    }

    private TableRow BuildTableRow(List<string> cells, int columnCount, Brush? borderBrush, bool header)
    {
        var row = new TableRow();
        for (var i = 0; i < columnCount; i++)
        {
            var paragraph = new Paragraph { Margin = new Thickness(0) };
            if (header)
            {
                paragraph.FontWeight = FontWeights.SemiBold;
            }

            if (i < cells.Count)
            {
                AddInlines(paragraph.Inlines, cells[i]);
            }

            row.Cells.Add(new TableCell(paragraph)
            {
                BorderBrush = borderBrush,
                BorderThickness = new Thickness(0, 0, 1, 1),
                Padding = new Thickness(6, 4, 6, 4),
            });
        }

        return row;
    }

    private void AddInlines(InlineCollection inlines, string text)
    {
        var i = 0;
        while (i < text.Length)
        {
            if (i + 1 < text.Length && text[i] == '*' && text[i + 1] == '*')
            {
                var end = text.IndexOf("**", i + 2, StringComparison.Ordinal);
                if (end > i + 2)
                {
                    inlines.Add(new Run(text[(i + 2)..end]) { FontWeight = FontWeights.Bold });
                    i = end + 2;
                    continue;
                }
            }

            if (i + 1 < text.Length && text[i] == '~' && text[i + 1] == '~')
            {
                var end = text.IndexOf("~~", i + 2, StringComparison.Ordinal);
                if (end > i + 2)
                {
                    inlines.Add(new Run(text[(i + 2)..end]) { TextDecorations = TextDecorations.Strikethrough });
                    i = end + 2;
                    continue;
                }
            }

            if (i + 1 < text.Length && text[i] == '!' && text[i + 1] == '[')
            {
                var close = text.IndexOf(']', i + 2);
                if (close > i + 2 && close + 1 < text.Length && text[close + 1] == '(')
                {
                    var paren = text.IndexOf(')', close + 2);
                    if (paren > close + 2)
                    {
                        var alt = text[(i + 2)..close];
                        var uriText = text[(close + 2)..paren];
                        if (Uri.TryCreate(uriText, UriKind.Absolute, out var uri))
                        {
                            inlines.Add(new Hyperlink(new Run(string.IsNullOrEmpty(alt) ? uriText : alt)) { NavigateUri = uri });
                        }
                        else
                        {
                            inlines.Add(new Run(string.IsNullOrEmpty(alt) ? uriText : alt));
                        }

                        i = paren + 1;
                        continue;
                    }
                }
            }

            if (text[i] == '`')
            {
                var end = text.IndexOf('`', i + 1);
                if (end > i + 1)
                {
                    inlines.Add(new Run(text[(i + 1)..end])
                    {
                        FontFamily = TryFindResource("ElFontFamilyMono") as FontFamily ?? FontFamily,
                    });
                    i = end + 1;
                    continue;
                }
            }

            if (text[i] == '[')
            {
                var close = text.IndexOf(']', i + 1);
                if (close > i + 1 && close + 1 < text.Length && text[close + 1] == '(')
                {
                    var paren = text.IndexOf(')', close + 2);
                    if (paren > close + 2)
                    {
                        var label = text[(i + 1)..close];
                        var uriText = text[(close + 2)..paren];
                        if (Uri.TryCreate(uriText, UriKind.Absolute, out var uri))
                        {
                            inlines.Add(new Hyperlink(new Run(label)) { NavigateUri = uri });
                        }
                        else
                        {
                            inlines.Add(new Run(label));
                        }

                        i = paren + 1;
                        continue;
                    }
                }
            }

            if (text[i] == '*')
            {
                var end = text.IndexOf('*', i + 1);
                if (end > i + 1)
                {
                    inlines.Add(new Run(text[(i + 1)..end]) { FontStyle = FontStyles.Italic });
                    i = end + 1;
                    continue;
                }
            }

            var next = text.IndexOfAny(new[] { '*', '`', '[', '~', '!' }, i + 1);
            var stop = next < 0 ? text.Length : next;
            inlines.Add(new Run(text[i..stop]));
            i = stop;
        }
    }

    private double ReadFontSize(string key, double fallback) =>
        TryFindResource(key) is double value ? value : fallback;
}
