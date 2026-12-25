using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ElPlus;

/// <summary>
/// 富文本编辑器，基于 WPF 原生 <see cref="RichTextBox"/> / <see cref="FlowDocument"/> 实现。
/// 用法：<c>&lt;el:ElRichText Height="240" ShowToolbar="True" /&gt;</c>。
/// <para>
/// 工具栏提供粗体 / 斜体 / 下划线 / 删除线 / 项目符号 / 编号 / 对齐 / 撤销 / 重做 / 清除格式；
/// <see cref="Text"/> 为纯文本双向属性，<see cref="GetRtf"/> / <see cref="SetRtf"/> 用于富文本往返；
/// 占位文案走语言包 <c>el.richText.placeholder</c>。
/// </para>
/// </summary>
[TemplatePart(Name = PartEditor, Type = typeof(RichTextBox))]
[TemplatePart(Name = PartToolbar, Type = typeof(Border))]
[TemplatePart(Name = PartBold, Type = typeof(Button))]
[TemplatePart(Name = PartItalic, Type = typeof(Button))]
[TemplatePart(Name = PartUnderline, Type = typeof(Button))]
[TemplatePart(Name = PartStrike, Type = typeof(Button))]
[TemplatePart(Name = PartBullets, Type = typeof(Button))]
[TemplatePart(Name = PartNumbering, Type = typeof(Button))]
[TemplatePart(Name = PartAlignLeft, Type = typeof(Button))]
[TemplatePart(Name = PartAlignCenter, Type = typeof(Button))]
[TemplatePart(Name = PartAlignRight, Type = typeof(Button))]
[TemplatePart(Name = PartUndo, Type = typeof(Button))]
[TemplatePart(Name = PartRedo, Type = typeof(Button))]
[TemplatePart(Name = PartClear, Type = typeof(Button))]
[TemplatePart(Name = PartH1, Type = typeof(Button))]
[TemplatePart(Name = PartH2, Type = typeof(Button))]
[TemplatePart(Name = PartH3, Type = typeof(Button))]
[TemplatePart(Name = PartP, Type = typeof(Button))]
public class ElRichText : Control
{
    /// <summary>内部 RichTextBox 部件名。</summary>
    public const string PartEditor = "PART_Editor";

    /// <summary>工具栏容器部件名。</summary>
    public const string PartToolbar = "PART_Toolbar";

    /// <summary>粗体按钮部件名。</summary>
    public const string PartBold = "PART_Bold";

    /// <summary>斜体按钮部件名。</summary>
    public const string PartItalic = "PART_Italic";

    /// <summary>下划线按钮部件名。</summary>
    public const string PartUnderline = "PART_Underline";

    /// <summary>删除线按钮部件名。</summary>
    public const string PartStrike = "PART_Strike";

    /// <summary>项目符号按钮部件名。</summary>
    public const string PartBullets = "PART_Bullets";

    /// <summary>编号列表按钮部件名。</summary>
    public const string PartNumbering = "PART_Numbering";

    /// <summary>左对齐按钮部件名。</summary>
    public const string PartAlignLeft = "PART_AlignLeft";

    /// <summary>居中对齐按钮部件名。</summary>
    public const string PartAlignCenter = "PART_AlignCenter";

    /// <summary>右对齐按钮部件名。</summary>
    public const string PartAlignRight = "PART_AlignRight";

    /// <summary>撤销按钮部件名。</summary>
    public const string PartUndo = "PART_Undo";

    /// <summary>重做按钮部件名。</summary>
    public const string PartRedo = "PART_Redo";

    /// <summary>清除格式按钮部件名。</summary>
    public const string PartClear = "PART_Clear";

    /// <summary>一级标题按钮部件名。</summary>
    public const string PartH1 = "PART_H1";

    /// <summary>二级标题按钮部件名。</summary>
    public const string PartH2 = "PART_H2";

    /// <summary>三级标题按钮部件名。</summary>
    public const string PartH3 = "PART_H3";

    /// <summary>正文按钮部件名。</summary>
    public const string PartP = "PART_P";

    /// <summary>纯文本内容（双向绑定默认开启），默认空字符串。</summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text),
        typeof(string),
        typeof(ElRichText),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnTextChanged));

    /// <summary>是否只读，默认 false。</summary>
    public static readonly DependencyProperty IsReadOnlyProperty = DependencyProperty.Register(
        nameof(IsReadOnly),
        typeof(bool),
        typeof(ElRichText),
        new FrameworkPropertyMetadata(false));

    /// <summary>是否显示工具栏，默认 true。</summary>
    public static readonly DependencyProperty ShowToolbarProperty = DependencyProperty.Register(
        nameof(ShowToolbar),
        typeof(bool),
        typeof(ElRichText),
        new FrameworkPropertyMetadata(true));

    /// <summary>占位文案；默认使用当前语言包文案。</summary>
    public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.Register(
        nameof(Placeholder),
        typeof(string),
        typeof(ElRichText),
        new FrameworkPropertyMetadata(string.Empty));

    private RichTextBox? _editor;
    private ToggleButton? _strikeToggle;
    private ToggleButton? _boldToggle;
    private ToggleButton? _italicToggle;
    private ToggleButton? _underlineToggle;
    private Button? _clearButton;
    private Button? _h1Button;
    private Button? _h2Button;
    private Button? _h3Button;
    private Button? _pButton;
    private bool _syncingText;

    static ElRichText()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElRichText), new FrameworkPropertyMetadata(typeof(ElRichText)));
    }

    /// <summary>纯文本内容（双向绑定默认开启），默认空字符串。</summary>
    public string Text
    {
        get => (string?)GetValue(TextProperty) ?? string.Empty;
        set => SetValue(TextProperty, value ?? string.Empty);
    }

    /// <summary>是否只读，默认 false。</summary>
    public bool IsReadOnly
    {
        get => (bool)GetValue(IsReadOnlyProperty);
        set => SetValue(IsReadOnlyProperty, value);
    }

    /// <summary>是否显示工具栏，默认 true。</summary>
    public bool ShowToolbar
    {
        get => (bool)GetValue(ShowToolbarProperty);
        set => SetValue(ShowToolbarProperty, value);
    }

    /// <summary>占位文案；默认使用当前语言包文案。</summary>
    public string Placeholder
    {
        get => ElLocale.ReadDefaultText(this, PlaceholderProperty, "el.richText.placeholder");
        set => SetValue(PlaceholderProperty, value);
    }

    /// <summary>编辑器内容变化时触发。</summary>
    public event EventHandler? TextChanged;

    /// <summary>编辑器选区变化时触发。</summary>
    public event EventHandler? SelectionChanged;

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_editor is not null)
        {
            _editor.TextChanged -= OnEditorTextChanged;
            _editor.SelectionChanged -= OnEditorSelectionChanged;
        }

        if (_strikeToggle is not null)
        {
            _strikeToggle.Click -= OnStrikeClick;
        }

        if (_clearButton is not null)
        {
            _clearButton.Click -= OnClearFormattingClick;
        }

        if (_h1Button is not null)
        {
            _h1Button.Click -= OnH1Click;
        }

        if (_h2Button is not null)
        {
            _h2Button.Click -= OnH2Click;
        }

        if (_h3Button is not null)
        {
            _h3Button.Click -= OnH3Click;
        }

        if (_pButton is not null)
        {
            _pButton.Click -= OnPClick;
        }

        base.OnApplyTemplate();
        _strikeToggle = GetTemplateChild(PartStrike) as ToggleButton;
        _boldToggle = GetTemplateChild(PartBold) as ToggleButton;
        _italicToggle = GetTemplateChild(PartItalic) as ToggleButton;
        _underlineToggle = GetTemplateChild(PartUnderline) as ToggleButton;
        _clearButton = GetTemplateChild(PartClear) as Button;
        _h1Button = GetTemplateChild(PartH1) as Button;
        _h2Button = GetTemplateChild(PartH2) as Button;
        _h3Button = GetTemplateChild(PartH3) as Button;
        _pButton = GetTemplateChild(PartP) as Button;
        if (_strikeToggle is not null)
        {
            _strikeToggle.Click += OnStrikeClick;
        }

        if (_clearButton is not null)
        {
            _clearButton.Click += OnClearFormattingClick;
        }

        if (_h1Button is not null)
        {
            _h1Button.Click += OnH1Click;
        }

        if (_h2Button is not null)
        {
            _h2Button.Click += OnH2Click;
        }

        if (_h3Button is not null)
        {
            _h3Button.Click += OnH3Click;
        }

        if (_pButton is not null)
        {
            _pButton.Click += OnPClick;
        }

        _editor = GetTemplateChild(PartEditor) as RichTextBox;
        if (_editor is not null)
        {
            _editor.TextChanged += OnEditorTextChanged;
            _editor.SelectionChanged += OnEditorSelectionChanged;
            ApplyTextToEditor(Text);
            SetCommandTarget(PartBold);
            SetCommandTarget(PartItalic);
            SetCommandTarget(PartUnderline);
            SetCommandTarget(PartBullets);
            SetCommandTarget(PartNumbering);
            SetCommandTarget(PartAlignLeft);
            SetCommandTarget(PartAlignCenter);
            SetCommandTarget(PartAlignRight);
            SetCommandTarget(PartUndo);
            SetCommandTarget(PartRedo);
            SyncSelectionState();
        }
    }

    /// <summary>设置当前选区段落级别：0 为正文，1~3 为一级 / 二级 / 三级标题。</summary>
    /// <param name="level">标题级别（0~3）。</param>
    public void SetHeading(int level)
    {
        if (_editor is null)
        {
            return;
        }

        var sizeToken = Math.Clamp(level, 0, 3) switch
        {
            1 => "ElFontSizeExtraLarge",
            2 => "ElFontSizeLarge",
            3 => "ElFontSizeMedium",
            _ => "ElRichTextContentFontSize",
        };
        var size = TryFindResource(sizeToken) is double value ? value : 14d;
        var range = new TextRange(_editor.Selection.Start, _editor.Selection.End);
        range.ApplyPropertyValue(TextElement.FontSizeProperty, size);
        range.ApplyPropertyValue(TextElement.FontWeightProperty, level > 0 ? FontWeights.SemiBold : FontWeights.Normal);
        SyncTextFromEditor();
    }

    /// <summary>在当前光标所在段落末尾插入超链接。</summary>
    /// <param name="text">链接显示文本；为空时使用 URL。</param>
    /// <param name="url">链接地址。</param>
    public void InsertLink(string text, string url)
    {
        if (_editor is null || string.IsNullOrWhiteSpace(url))
        {
            return;
        }

        var paragraph = _editor.CaretPosition.Paragraph;
        if (paragraph is null)
        {
            paragraph = new Paragraph();
            _editor.Document.Blocks.Add(paragraph);
        }

        var hyperlink = new Hyperlink(new Run(string.IsNullOrWhiteSpace(text) ? url : text));
        if (Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            hyperlink.NavigateUri = uri;
        }

        paragraph.Inlines.Add(hyperlink);
        SyncTextFromEditor();
    }

    /// <summary>在当前光标所在段落末尾插入图片；地址无法加载时忽略。</summary>
    /// <param name="url">图片地址（本地路径或绝对 URI）。</param>
    /// <param name="alt">替代文本（当前仅用于文档注释，不参与渲染）。</param>
    public void InsertImage(string url, string alt = "")
    {
        if (_editor is null || string.IsNullOrWhiteSpace(url))
        {
            return;
        }

        try
        {
            var source = new BitmapImage();
            source.BeginInit();
            source.UriSource = new Uri(url, UriKind.RelativeOrAbsolute);
            source.CacheOption = BitmapCacheOption.OnLoad;
            source.EndInit();
            source.Freeze();
            var image = new Image { Source = source, MaxHeight = 120d };
            var container = new InlineUIContainer(image);
            var paragraph = _editor.CaretPosition.Paragraph ?? new Paragraph();
            if (!_editor.Document.Blocks.Contains(paragraph))
            {
                _editor.Document.Blocks.Add(paragraph);
            }

            paragraph.Inlines.Add(container);
            SyncTextFromEditor();
        }
        catch (Exception)
        {
            // 地址无法解析或图片不可用时忽略插入
        }
    }

    /// <summary>获取当前文档的 XAML 序列化文本（FlowDocument Xaml 格式）。</summary>
    public string GetXaml()
    {
        if (_editor is null)
        {
            return string.Empty;
        }

        var range = new TextRange(_editor.Document.ContentStart, _editor.Document.ContentEnd);
        using var stream = new MemoryStream();
        range.Save(stream, DataFormats.Xaml);
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    /// <summary>从 XAML 序列化文本载入文档；无法解析时保持原内容。</summary>
    /// <param name="xaml">FlowDocument Xaml 文本。</param>
    public void SetXaml(string xaml)
    {
        if (_editor is null || string.IsNullOrEmpty(xaml))
        {
            return;
        }

        try
        {
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(xaml));
            var range = new TextRange(_editor.Document.ContentStart, _editor.Document.ContentEnd);
            range.Load(stream, DataFormats.Xaml);
            SyncTextFromEditor();
        }
        catch (Exception)
        {
            // 非法 XAML 时保持当前文档
        }
    }

    /// <summary>清除当前选区格式。</summary>
    public void ClearFormatting()
    {
        if (_editor is null)
        {
            return;
        }

        var range = new TextRange(_editor.Selection.Start, _editor.Selection.End);
        range.ClearAllProperties();
        SyncTextFromEditor();
    }

    /// <summary>切换当前选区删除线。</summary>
    public void ToggleStrikethrough()
    {
        if (_editor is null)
        {
            return;
        }

        var range = new TextRange(_editor.Selection.Start, _editor.Selection.End);
        var current = range.GetPropertyValue(Inline.TextDecorationsProperty) as TextDecorationCollection;
        var hasStrike = current?.Any(decoration => decoration.Location == TextDecorationLocation.Strikethrough) == true;
        range.ApplyPropertyValue(Inline.TextDecorationsProperty, hasStrike ? null : TextDecorations.Strikethrough);
        SyncTextFromEditor();
    }

    /// <summary>获取当前文档的 RTF 文本。</summary>
    public string GetRtf()
    {
        if (_editor is null)
        {
            return string.Empty;
        }

        var range = new TextRange(_editor.Document.ContentStart, _editor.Document.ContentEnd);
        using var stream = new MemoryStream();
        range.Save(stream, DataFormats.Rtf);
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    /// <summary>从 RTF 文本载入文档；无法解析时保持原内容。</summary>
    /// <param name="rtf">RTF 文本。</param>
    public void SetRtf(string rtf)
    {
        if (_editor is null || string.IsNullOrEmpty(rtf))
        {
            return;
        }

        try
        {
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(rtf));
            var range = new TextRange(_editor.Document.ContentStart, _editor.Document.ContentEnd);
            range.Load(stream, DataFormats.Rtf);
            SyncTextFromEditor();
        }
        catch (Exception)
        {
            // 非法 RTF 时保持当前文档
        }
    }

    private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (ElRichText)d;
        if (control._syncingText)
        {
            return;
        }

        control.ApplyTextToEditor(e.NewValue as string ?? string.Empty);
    }

    private void ApplyTextToEditor(string text)
    {
        if (_editor is null)
        {
            return;
        }

        var current = GetPlainText();
        if (current == text)
        {
            return;
        }

        _syncingText = true;
        try
        {
            var range = new TextRange(_editor.Document.ContentStart, _editor.Document.ContentEnd);
            range.Text = text;
            _editor.CaretPosition = _editor.Document.ContentEnd;
        }
        finally
        {
            _syncingText = false;
        }
    }

    private void OnEditorTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_syncingText)
        {
            return;
        }

        SyncTextFromEditor();
    }

    private void SyncTextFromEditor()
    {
        var text = GetPlainText();
        _syncingText = true;
        try
        {
            SetCurrentValue(TextProperty, text);
        }
        finally
        {
            _syncingText = false;
        }

        TextChanged?.Invoke(this, EventArgs.Empty);
    }

    private string GetPlainText()
    {
        if (_editor is null)
        {
            return string.Empty;
        }

        return new TextRange(_editor.Document.ContentStart, _editor.Document.ContentEnd).Text.TrimEnd('\r', '\n');
    }

    private void SetCommandTarget(string partName)
    {
        if (GetTemplateChild(partName) is ButtonBase button && _editor is not null)
        {
            button.CommandTarget = _editor;
        }
    }

    private void OnEditorSelectionChanged(object sender, RoutedEventArgs e)
    {
        SyncSelectionState();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private void SyncSelectionState()
    {
        if (_editor is null)
        {
            return;
        }

        var selection = _editor.Selection;
        var weight = selection.GetPropertyValue(TextElement.FontWeightProperty);
        var style = selection.GetPropertyValue(TextElement.FontStyleProperty);
        var decorations = selection.GetPropertyValue(Inline.TextDecorationsProperty) as TextDecorationCollection;
        if (_boldToggle is not null)
        {
            _boldToggle.IsChecked = weight is FontWeight fontWeight && fontWeight.ToOpenTypeWeight() >= FontWeights.SemiBold.ToOpenTypeWeight();
        }

        if (_italicToggle is not null)
        {
            _italicToggle.IsChecked = style is FontStyle fontStyle && fontStyle == FontStyles.Italic;
        }

        var hasUnderline = decorations?.Any(decoration => decoration.Location == TextDecorationLocation.Underline) == true;
        var hasStrike = decorations?.Any(decoration => decoration.Location == TextDecorationLocation.Strikethrough) == true;
        if (_underlineToggle is not null)
        {
            _underlineToggle.IsChecked = hasUnderline;
        }

        if (_strikeToggle is not null)
        {
            _strikeToggle.IsChecked = hasStrike;
        }
    }

    private void OnStrikeClick(object sender, RoutedEventArgs e) => ToggleStrikethrough();

    private void OnClearFormattingClick(object sender, RoutedEventArgs e) => ClearFormatting();

    private void OnH1Click(object sender, RoutedEventArgs e) => SetHeading(1);

    private void OnH2Click(object sender, RoutedEventArgs e) => SetHeading(2);

    private void OnH3Click(object sender, RoutedEventArgs e) => SetHeading(3);

    private void OnPClick(object sender, RoutedEventArgs e) => SetHeading(0);
}
