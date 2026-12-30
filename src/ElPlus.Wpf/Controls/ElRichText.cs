using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace ElPlus;

/// <summary>
/// 富文本编辑器，基于 WPF 原生 <see cref="RichTextBox"/> / <see cref="FlowDocument"/> 实现。
/// 用法：<c>&lt;el:ElRichText Height="240" ShowToolbar="True" /&gt;</c>。
/// <para>
/// 工具栏提供标题 / 粗体 / 斜体 / 下划线 / 删除线 / 列表 / 对齐 / 字号增减 / 文字颜色 / 链接 / 图片 /
/// 撤销重做 / 清除格式，所有按钮均带 tooltip 且点击后自动把焦点还给编辑区；
/// <see cref="Text"/> 为纯文本双向属性，<see cref="GetRtf"/> / <see cref="SetRtf"/> 与
/// <see cref="GetXaml"/> / <see cref="SetXaml"/> 用于富文本往返（含图片）；
/// <see cref="AttachmentDirectory"/> 非空时通过工具栏插入的本地图片会自动复制到该目录再引用；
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
[TemplatePart(Name = PartFontSizeDecrease, Type = typeof(Button))]
[TemplatePart(Name = PartFontSizeIncrease, Type = typeof(Button))]
[TemplatePart(Name = PartColorDropdown, Type = typeof(ElDropdown))]
[TemplatePart(Name = PartLink, Type = typeof(Button))]
[TemplatePart(Name = PartImage, Type = typeof(Button))]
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

    /// <summary>减小字号按钮部件名。</summary>
    public const string PartFontSizeDecrease = "PART_FontSizeDecrease";

    /// <summary>增大字号按钮部件名。</summary>
    public const string PartFontSizeIncrease = "PART_FontSizeIncrease";

    /// <summary>文字颜色下拉菜单部件名。</summary>
    public const string PartColorDropdown = "PART_ColorDropdown";

    /// <summary>插入链接按钮部件名。</summary>
    public const string PartLink = "PART_Link";

    /// <summary>插入图片按钮部件名。</summary>
    public const string PartImage = "PART_Image";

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

    /// <summary>本地图片附件目录，默认空字符串；非空时工具栏插入的图片会先复制到该目录再引用。</summary>
    public static readonly DependencyProperty AttachmentDirectoryProperty = DependencyProperty.Register(
        nameof(AttachmentDirectory),
        typeof(string),
        typeof(ElRichText),
        new FrameworkPropertyMetadata(string.Empty));

    private const string EmbeddedXamlMarker = "{\\*\\elplusxaml ";
    private static readonly string[] FontSizeTokenKeys =
    {
        "ElFontSizeExtraSmall", "ElFontSizeSmall", "ElFontSizeBase",
        "ElFontSizeMedium", "ElFontSizeLarge", "ElFontSizeExtraLarge",
    };

    private RichTextBox? _editor;
    private Border? _toolbar;
    private ToggleButton? _strikeToggle;
    private ToggleButton? _boldToggle;
    private ToggleButton? _italicToggle;
    private ToggleButton? _underlineToggle;
    private Button? _clearButton;
    private Button? _h1Button;
    private Button? _h2Button;
    private Button? _h3Button;
    private Button? _pButton;
    private Button? _fontSizeDecreaseButton;
    private Button? _fontSizeIncreaseButton;
    private Button? _linkButton;
    private Button? _imageButton;
    private ElDropdown? _colorDropdown;
    private RoutedEventHandler? _toolbarClickHandler;
    private DataObjectPastingEventHandler? _pastingHandler;
    private bool _syncingText;

    private const long MaxRemoteImageBytes = 10 * 1024 * 1024;
    private static readonly HttpClient ImageHttpClient = CreateImageHttpClient();

    private static HttpClient CreateImageHttpClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("ElPlus/1.0");
        return client;
    }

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

    /// <summary>本地图片附件目录，默认空字符串；非空时通过工具栏或 <see cref="InsertImageFromFile"/> 插入的图片会复制到该目录后引用。</summary>
    public string AttachmentDirectory
    {
        get => (string?)GetValue(AttachmentDirectoryProperty) ?? string.Empty;
        set => SetValue(AttachmentDirectoryProperty, value ?? string.Empty);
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
            if (_pastingHandler is not null)
            {
                DataObject.RemovePastingHandler(_editor, _pastingHandler);
                _pastingHandler = null;
            }
        }

        if (_toolbar is not null && _toolbarClickHandler is not null)
        {
            _toolbar.RemoveHandler(ButtonBase.ClickEvent, _toolbarClickHandler);
            _toolbarClickHandler = null;
        }

        DetachClick(_strikeToggle, OnStrikeClick);
        DetachClick(_clearButton, OnClearFormattingClick);
        DetachClick(_h1Button, OnH1Click);
        DetachClick(_h2Button, OnH2Click);
        DetachClick(_h3Button, OnH3Click);
        DetachClick(_pButton, OnPClick);
        DetachClick(_fontSizeDecreaseButton, OnFontSizeDecreaseClick);
        DetachClick(_fontSizeIncreaseButton, OnFontSizeIncreaseClick);
        DetachClick(_linkButton, OnLinkClick);
        DetachClick(_imageButton, OnImageClick);
        if (_colorDropdown is not null)
        {
            _colorDropdown.Command -= OnColorCommand;
        }

        base.OnApplyTemplate();
        _toolbar = GetTemplateChild(PartToolbar) as Border;
        _strikeToggle = GetTemplateChild(PartStrike) as ToggleButton;
        _boldToggle = GetTemplateChild(PartBold) as ToggleButton;
        _italicToggle = GetTemplateChild(PartItalic) as ToggleButton;
        _underlineToggle = GetTemplateChild(PartUnderline) as ToggleButton;
        _clearButton = GetTemplateChild(PartClear) as Button;
        _h1Button = GetTemplateChild(PartH1) as Button;
        _h2Button = GetTemplateChild(PartH2) as Button;
        _h3Button = GetTemplateChild(PartH3) as Button;
        _pButton = GetTemplateChild(PartP) as Button;
        _fontSizeDecreaseButton = GetTemplateChild(PartFontSizeDecrease) as Button;
        _fontSizeIncreaseButton = GetTemplateChild(PartFontSizeIncrease) as Button;
        _linkButton = GetTemplateChild(PartLink) as Button;
        _imageButton = GetTemplateChild(PartImage) as Button;
        _colorDropdown = GetTemplateChild(PartColorDropdown) as ElDropdown;
        AttachClick(_strikeToggle, OnStrikeClick);
        AttachClick(_clearButton, OnClearFormattingClick);
        AttachClick(_h1Button, OnH1Click);
        AttachClick(_h2Button, OnH2Click);
        AttachClick(_h3Button, OnH3Click);
        AttachClick(_pButton, OnPClick);
        AttachClick(_fontSizeDecreaseButton, OnFontSizeDecreaseClick);
        AttachClick(_fontSizeIncreaseButton, OnFontSizeIncreaseClick);
        AttachClick(_linkButton, OnLinkClick);
        AttachClick(_imageButton, OnImageClick);
        if (_colorDropdown is not null)
        {
            _colorDropdown.ItemsSource = new[]
            {
                new ElDropdownItem { Text = "默认文字", Command = "color:ElBrushTextRegular" },
                new ElDropdownItem { Text = "主色", Command = "color:ElBrushPrimary", Divided = true },
                new ElDropdownItem { Text = "成功", Command = "color:ElBrushSuccess" },
                new ElDropdownItem { Text = "警告", Command = "color:ElBrushWarning" },
                new ElDropdownItem { Text = "危险", Command = "color:ElBrushDanger" },
                new ElDropdownItem { Text = "次要文字", Command = "color:ElBrushTextSecondary", Divided = true },
            };
            _colorDropdown.Command += OnColorCommand;
        }

        if (_toolbar is not null)
        {
            _toolbarClickHandler = OnToolbarButtonClick;
            _toolbar.AddHandler(ButtonBase.ClickEvent, _toolbarClickHandler, handledEventsToo: true);
        }

        _editor = GetTemplateChild(PartEditor) as RichTextBox;
        if (_editor is not null)
        {
            _editor.TextChanged += OnEditorTextChanged;
            _editor.SelectionChanged += OnEditorSelectionChanged;
            _pastingHandler = OnEditorPasting;
            DataObject.AddPastingHandler(_editor, _pastingHandler);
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

    private static void AttachClick(ButtonBase? button, RoutedEventHandler handler)
    {
        if (button is not null)
        {
            button.Click += handler;
        }
    }

    private static void DetachClick(ButtonBase? button, RoutedEventHandler handler)
    {
        if (button is not null)
        {
            button.Click -= handler;
        }
    }

    /// <summary>设置当前选区段落级别：0 为正文，1~3 为一级 / 二级 / 三级标题；只读时不生效。</summary>
    /// <param name="level">标题级别（0~3）。</param>
    public void SetHeading(int level)
    {
        if (_editor is null || IsReadOnly)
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

    /// <summary>在当前光标所在段落末尾插入超链接；只读时不生效。</summary>
    /// <param name="text">链接显示文本；为空时使用 URL。</param>
    /// <param name="url">链接地址。</param>
    public void InsertLink(string text, string url)
    {
        if (_editor is null || IsReadOnly || string.IsNullOrWhiteSpace(url))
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

    /// <summary>设置当前选区字号；只读或非正数时忽略。</summary>
    /// <param name="fontSize">字号（正值，WPF 设备无关像素）。</param>
    public void SetFontSize(double fontSize)
    {
        if (_editor is null || IsReadOnly || double.IsNaN(fontSize) || double.IsInfinity(fontSize) || fontSize <= 0)
        {
            return;
        }

        var range = new TextRange(_editor.Selection.Start, _editor.Selection.End);
        range.ApplyPropertyValue(TextElement.FontSizeProperty, fontSize);
        SyncTextFromEditor();
    }

    /// <summary>设置当前选区文字颜色（支持 <c>#RGB</c> / <c>#RRGGBB</c> / <c>#AARRGGBB</c>）；只读或非法颜色时忽略。</summary>
    /// <param name="colorText">颜色文本；null、空白或无法解析时不生效。</param>
    public void SetTextColor(string? colorText)
    {
        if (_editor is null || IsReadOnly || !ElColorUtil.TryParse(colorText, out _))
        {
            return;
        }

        ApplyForegroundBrush(ElColorUtil.ToBrush(colorText));
    }

    /// <summary>在当前光标所在段落末尾插入图片；地址无法加载或只读时忽略。</summary>
    /// <param name="url">图片地址（本地路径或绝对 URI）。</param>
    /// <param name="alt">替代文本（当前仅用于文档注释，不参与渲染）。</param>
    public void InsertImage(string url, string alt = "")
    {
        if (_editor is null || IsReadOnly || string.IsNullOrWhiteSpace(url))
        {
            return;
        }

        try
        {
            var uri = File.Exists(url)
                ? new Uri(Path.GetFullPath(url), UriKind.Absolute)
                : new Uri(url, UriKind.RelativeOrAbsolute);
            var source = new BitmapImage();
            source.BeginInit();
            source.UriSource = uri;
            source.CacheOption = BitmapCacheOption.OnLoad;
            source.EndInit();
            source.Freeze();
            var maxHeight = TryFindResource("ElRichTextImageMaxHeight") is double value ? value : 120d;
            var image = new Image { Source = source, MaxHeight = maxHeight };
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

    /// <summary>
    /// 从本地文件插入图片；文件不存在、只读或 <see cref="AttachmentDirectory"/> 复制失败时忽略。
    /// <see cref="AttachmentDirectory"/> 非空时先复制到该目录（保持扩展名、生成唯一文件名）再引用副本。
    /// </summary>
    /// <param name="filePath">本地图片文件路径。</param>
    public void InsertImageFromFile(string filePath)
    {
        if (_editor is null || IsReadOnly || string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            return;
        }

        var path = filePath;
        var directory = AttachmentDirectory;
        if (!string.IsNullOrWhiteSpace(directory))
        {
            try
            {
                var fullDirectory = Path.GetFullPath(directory);
                Directory.CreateDirectory(fullDirectory);
                var target = Path.Combine(fullDirectory, Guid.NewGuid().ToString("N") + Path.GetExtension(filePath));
                File.Copy(filePath, target, overwrite: false);
                path = target;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                return;
            }
        }

        InsertImage(path);
    }

    /// <summary>
    /// 插入内存中的位图（例如剪贴板图片）；只读或编码保存失败时忽略。
    /// <see cref="AttachmentDirectory"/> 非空时保存到该目录，否则写入系统临时目录 <c>ElPlusImages</c>；保存为 PNG 后引用本地文件。
    /// </summary>
    /// <param name="source">待插入的位图。</param>
    public void InsertImageFromBitmap(BitmapSource source)
    {
        if (_editor is null || IsReadOnly || source is null)
        {
            return;
        }

        var path = SaveBitmapToFile(source);
        if (path is not null)
        {
            InsertImage(path);
        }
    }

    /// <summary>
    /// 从远程 HTTP / HTTPS 地址下载图片并插入；下载失败、非图片、超过 10 MB 或只读时返回 false 且不修改文档。
    /// 下载成功后保存为 PNG 到 <see cref="AttachmentDirectory"/>（未设置时写入系统临时目录）。
    /// </summary>
    /// <param name="url">图片地址；仅支持 http / https。</param>
    /// <returns>是否成功插入图片。</returns>
    public async Task<bool> InsertImageFromUrlAsync(string url)
    {
        if (_editor is null || IsReadOnly || string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return false;
        }

        var bitmap = await DownloadRemoteImageAsync(uri).ConfigureAwait(false);
        if (bitmap is null)
        {
            return false;
        }

        if (Dispatcher.CheckAccess())
        {
            return InsertRemoteBitmap(bitmap);
        }

        return await Dispatcher.InvokeAsync(() => InsertRemoteBitmap(bitmap));
    }

    private bool InsertRemoteBitmap(BitmapSource bitmap)
    {
        if (_editor is null || IsReadOnly)
        {
            return false;
        }

        var path = SaveBitmapToFile(bitmap);
        if (path is null)
        {
            return false;
        }

        InsertImage(path);
        return true;
    }

    private static async Task<BitmapSource?> DownloadRemoteImageAsync(Uri uri)
    {
        try
        {
            using var response = await ImageHttpClient.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var declaredLength = response.Content.Headers.ContentLength;
            if (declaredLength is > MaxRemoteImageBytes)
            {
                return null;
            }

            var bytes = await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
            if (bytes.Length == 0 || bytes.Length > MaxRemoteImageBytes)
            {
                return null;
            }

            using var stream = new MemoryStream(bytes);
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = stream;
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException
            or UnauthorizedAccessException or InvalidOperationException or NotSupportedException or ArgumentException)
        {
            return null;
        }
    }

    private string? SaveBitmapToFile(BitmapSource source)
    {
        try
        {
            var directory = AttachmentDirectory;
            var targetDirectory = !string.IsNullOrWhiteSpace(directory)
                ? Path.GetFullPath(directory)
                : Path.Combine(Path.GetTempPath(), "ElPlusImages");
            Directory.CreateDirectory(targetDirectory);
            var target = Path.Combine(targetDirectory, Guid.NewGuid().ToString("N") + ".png");
            using (var stream = File.Create(target))
            {
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(source));
                encoder.Save(stream);
            }

            return target;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException
            or NotSupportedException or InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>获取当前文档的 XAML 序列化文本；文档包含图片等内嵌 UI 元素时返回完整 FlowDocument XAML 以保留图片。</summary>
    public string GetXaml()
    {
        if (_editor is null)
        {
            return string.Empty;
        }

        if (HasEmbeddedUi(_editor.Document))
        {
            return XamlWriter.Save(_editor.Document);
        }

        var range = new TextRange(_editor.Document.ContentStart, _editor.Document.ContentEnd);
        using var stream = new MemoryStream();
        range.Save(stream, DataFormats.Xaml);
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    /// <summary>从 XAML 序列化文本载入文档；兼容完整 FlowDocument XAML（含图片）与选区 XAML；无法解析时保持原内容。</summary>
    /// <param name="xaml">FlowDocument 或 Section 的 Xaml 文本。</param>
    public void SetXaml(string xaml)
    {
        if (_editor is null || string.IsNullOrEmpty(xaml))
        {
            return;
        }

        try
        {
            if (xaml.TrimStart().StartsWith("<FlowDocument", StringComparison.Ordinal))
            {
                LoadFullXaml(xaml);
                return;
            }

            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(xaml));
            var range = new TextRange(_editor.Document.ContentStart, _editor.Document.ContentEnd);
            range.Load(stream, DataFormats.Xaml);
            ElTextColorNormalizer.ClearDefaultBlack(_editor.Document);
            SyncTextFromEditor();
        }
        catch (Exception)
        {
            // 非法 XAML 时保持当前文档
        }
    }

    /// <summary>清除当前选区格式；只读时不生效。</summary>
    public void ClearFormatting()
    {
        if (_editor is null || IsReadOnly)
        {
            return;
        }

        var range = new TextRange(_editor.Selection.Start, _editor.Selection.End);
        range.ClearAllProperties();
        SyncTextFromEditor();
    }

    /// <summary>切换当前选区删除线；只读时不生效。</summary>
    public void ToggleStrikethrough()
    {
        if (_editor is null || IsReadOnly)
        {
            return;
        }

        var range = new TextRange(_editor.Selection.Start, _editor.Selection.End);
        var current = range.GetPropertyValue(Inline.TextDecorationsProperty) as TextDecorationCollection;
        var hasStrike = current?.Any(decoration => decoration.Location == TextDecorationLocation.Strikethrough) == true;
        range.ApplyPropertyValue(Inline.TextDecorationsProperty, hasStrike ? null : TextDecorations.Strikethrough);
        SyncTextFromEditor();
    }

    /// <summary>获取当前文档的 RTF 文本；文档含图片时附带 <c>{\*\elplusxaml ...}</c> 扩展组，供 <see cref="SetRtf"/> 还原图片。</summary>
    public string GetRtf()
    {
        if (_editor is null)
        {
            return string.Empty;
        }

        var range = new TextRange(_editor.Document.ContentStart, _editor.Document.ContentEnd);
        using var stream = new MemoryStream();
        range.Save(stream, DataFormats.Rtf);
        var rtf = Encoding.UTF8.GetString(stream.ToArray());
        if (!HasEmbeddedUi(_editor.Document))
        {
            return rtf;
        }

        var fullXaml = XamlWriter.Save(_editor.Document);
        var base64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(fullXaml));
        var marker = EmbeddedXamlMarker + base64 + "}";
        var lastBrace = rtf.LastIndexOf('}');
        return lastBrace >= 0 ? rtf.Insert(lastBrace, marker) : rtf + marker;
    }

    /// <summary>从 RTF 文本载入文档（自动识别并还原由 <see cref="GetRtf"/> 写入的图片扩展组）；无法解析时保持原内容。</summary>
    /// <param name="rtf">RTF 文本。</param>
    public void SetRtf(string rtf)
    {
        if (_editor is null || string.IsNullOrEmpty(rtf))
        {
            return;
        }

        try
        {
            if (TryExtractEmbeddedXaml(rtf, out var embeddedXaml))
            {
                LoadFullXaml(embeddedXaml);
                return;
            }

            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(rtf));
            var range = new TextRange(_editor.Document.ContentStart, _editor.Document.ContentEnd);
            range.Load(stream, DataFormats.Rtf);
            ElTextColorNormalizer.ClearDefaultBlack(_editor.Document);
            SyncTextFromEditor();
        }
        catch (Exception)
        {
            // 非法 RTF 时保持当前文档
        }
    }

    private void LoadFullXaml(string xaml)
    {
        if (_editor is null)
        {
            return;
        }

        if (XamlReader.Parse(xaml) is not FlowDocument document)
        {
            return;
        }

        _editor.Document = document;
        ElTextColorNormalizer.ClearDefaultBlack(document);
        _editor.CaretPosition = document.ContentStart;
        SyncTextFromEditor();
    }

    private static bool TryExtractEmbeddedXaml(string rtf, out string xaml)
    {
        xaml = string.Empty;
        var start = rtf.IndexOf(EmbeddedXamlMarker, StringComparison.Ordinal);
        if (start < 0)
        {
            return false;
        }

        var contentStart = start + EmbeddedXamlMarker.Length;
        var end = rtf.IndexOf('}', contentStart);
        if (end <= contentStart)
        {
            return false;
        }

        try
        {
            xaml = Encoding.UTF8.GetString(Convert.FromBase64String(rtf[contentStart..end].Trim()));
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static bool HasEmbeddedUi(FlowDocument document)
    {
        foreach (var block in document.Blocks)
        {
            if (BlockHasEmbeddedUi(block))
            {
                return true;
            }
        }

        return false;
    }

    private static bool BlockHasEmbeddedUi(Block block)
    {
        switch (block)
        {
            case Paragraph paragraph:
                return paragraph.Inlines.Any(InlineHasEmbeddedUi);
            case Section section:
                return section.Blocks.Any(BlockHasEmbeddedUi);
            case List list:
                return list.ListItems.Any(item => item.Blocks.Any(BlockHasEmbeddedUi));
            case Table table:
                return table.RowGroups.SelectMany(group => group.Rows)
                    .SelectMany(row => row.Cells)
                    .Any(cell => cell.Blocks.Any(BlockHasEmbeddedUi));
            case BlockUIContainer:
                return true;
            default:
                return false;
        }
    }

    private static bool InlineHasEmbeddedUi(Inline inline) => inline switch
    {
        InlineUIContainer => true,
        Span span => span.Inlines.Any(InlineHasEmbeddedUi),
        _ => false,
    };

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

    private void OnFontSizeDecreaseClick(object sender, RoutedEventArgs e) => StepFontSize(-1);

    private void OnFontSizeIncreaseClick(object sender, RoutedEventArgs e) => StepFontSize(1);

    private void StepFontSize(int direction)
    {
        if (_editor is null || IsReadOnly)
        {
            return;
        }

        var current = _editor.Selection.GetPropertyValue(TextElement.FontSizeProperty) is double size && size > 0
            ? size
            : _editor.FontSize;
        var sizes = FontSizeTokenKeys
            .Select(key => TryFindResource(key))
            .OfType<double>()
            .Distinct()
            .OrderBy(value => value)
            .ToList();
        double? target = null;
        if (direction > 0)
        {
            foreach (var candidate in sizes)
            {
                if (candidate > current + 0.01)
                {
                    target = candidate;
                    break;
                }
            }
        }
        else
        {
            for (var i = sizes.Count - 1; i >= 0; i--)
            {
                if (sizes[i] < current - 0.01)
                {
                    target = sizes[i];
                    break;
                }
            }
        }

        if (target is not null)
        {
            SetFontSize(target.Value);
        }
    }

    private void ApplyForegroundBrush(Brush brush)
    {
        if (_editor is null || IsReadOnly || brush is null)
        {
            return;
        }

        var range = new TextRange(_editor.Selection.Start, _editor.Selection.End);
        range.ApplyPropertyValue(TextElement.ForegroundProperty, brush);
        SyncTextFromEditor();
    }

    /// <summary>供测试触发颜色下拉命令，避免反射私有处理器。</summary>
    internal void TriggerColorCommand(ElDropdownItem item) =>
        OnColorCommand(_colorDropdown, new ElDropdownCommandEventArgs(item));

    private void OnColorCommand(object? sender, ElDropdownCommandEventArgs e)
    {
        if (_editor is null || IsReadOnly || string.IsNullOrEmpty(e.Command)
            || !e.Command.StartsWith("color:", StringComparison.Ordinal))
        {
            return;
        }

        if (TryFindResource(e.Command[6..]) is Brush brush)
        {
            ApplyForegroundBrush(brush);
        }

        FocusEditorDeferred();
    }

    private async void OnLinkClick(object sender, RoutedEventArgs e)
    {
        if (_editor is null || IsReadOnly)
        {
            return;
        }

        var selected = _editor.Selection.Text;
        string? url;
        try
        {
            var locale = ElLocale.For(this);
            url = await ElMessageBox.PromptAsync(
                locale.Get("el.richText.linkPrompt"),
                locale.Get("el.richText.linkTitle"));
        }
        catch (Exception)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(url))
        {
            FocusEditorDeferred();
            return;
        }

        var trimmed = url.Trim();
        InsertLink(string.IsNullOrWhiteSpace(selected) ? trimmed : selected.Trim(), trimmed);
        FocusEditorDeferred();
    }

    private void OnImageClick(object sender, RoutedEventArgs e)
    {
        if (_editor is null || IsReadOnly)
        {
            return;
        }

        var dialog = new OpenFileDialog
        {
            Filter = ElLocale.For(this).Get("el.richText.imageFilter"),
            Multiselect = false,
        };
        if (dialog.ShowDialog(Window.GetWindow(this)) == true)
        {
            InsertImageFromFile(dialog.FileName);
        }

        FocusEditorDeferred();
    }

    private void OnEditorPasting(object sender, DataObjectPastingEventArgs e)
    {
        if (_editor is null || IsReadOnly)
        {
            return;
        }

        // 同时带文本与位图时优先按文本粘贴（例如从 Excel 复制单元格）
        if (e.DataObject.GetDataPresent(DataFormats.UnicodeText) || e.DataObject.GetDataPresent(DataFormats.Text))
        {
            return;
        }

        BitmapSource? bitmap = null;
        try
        {
            if (e.DataObject.GetDataPresent(DataFormats.Bitmap))
            {
                bitmap = e.DataObject.GetData(DataFormats.Bitmap) as BitmapSource;
            }

            if (bitmap is null && Clipboard.ContainsImage())
            {
                bitmap = Clipboard.GetImage();
            }
        }
        catch (Exception)
        {
            bitmap = null;
        }

        if (bitmap is null)
        {
            return;
        }

        e.CancelCommand();
        InsertImageFromBitmap(bitmap);
        FocusEditorDeferred();
    }

    private void OnToolbarButtonClick(object sender, RoutedEventArgs e)
    {
        if (_editor is null || IsReadOnly || e.OriginalSource is not DependencyObject source)
        {
            return;
        }

        if (IsFrom(source, _linkButton) || IsFrom(source, _imageButton) || IsFrom(source, _colorDropdown))
        {
            return;
        }

        FocusEditorDeferred();
    }

    private static bool IsFrom(DependencyObject source, UIElement? target)
    {
        if (target is null)
        {
            return false;
        }

        return ReferenceEquals(source, target) || target.IsAncestorOf(source);
    }

    private void FocusEditorDeferred()
    {
        if (_editor is null || IsReadOnly)
        {
            return;
        }

        Dispatcher.BeginInvoke(
            new Action(() =>
            {
                if (_editor is not null && !IsReadOnly)
                {
                    _editor.Focus();
                }
            }),
            System.Windows.Threading.DispatcherPriority.Input);
    }
}
