using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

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
/// WinForms Markdown 编辑与渲染组件，对应 WPF 侧 <c>ElMarkdown</c>。
/// 自绘工具栏 + 原生 <see cref="TextBox"/> 源码编辑 + <see cref="RichTextBox"/> 预览，
/// 支持标题、粗体、斜体、删除线、行内代码、链接、列表、引用与代码块。
/// </summary>
public class ElMarkdown : Control
{
    private const int ToolbarHeightDip = 34;

    private readonly TextBox _source;
    private readonly RichTextBox _preview;
    private readonly List<(string Key, string Label, RectangleF Rect)> _buttons = new();
    private readonly Dictionary<(string Family, float SizeDip, FontStyle Style, bool Mono, float Dpi), Font> _fonts = new();
    private ElWinTheme _theme;
    private ElMarkdownMode _mode = ElMarkdownMode.Preview;
    private bool _suppress;
    private bool _readOnly;
    private RectangleF _dividerRect;
    private string _editText = string.Empty;
    private string _previewText = string.Empty;
    private string _splitText = string.Empty;

    /// <summary>初始化 Markdown 组件。</summary>
    public ElMarkdown()
    {
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw,
            true);
        _theme = ElWinThemeManager.Current;
        Size = new Size(520, 260);
        BackColor = _theme.Color("BgBase");
        _source = new TextBox
        {
            Multiline = true,
            AcceptsReturn = true,
            AcceptsTab = true,
            ScrollBars = ScrollBars.Vertical,
            BorderStyle = BorderStyle.None,
            Visible = false,
        };
        _preview = new RichTextBox
        {
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            ScrollBars = RichTextBoxScrollBars.Vertical,
            DetectUrls = true,
        };
        _source.TextChanged += OnSourceTextChanged;
        Controls.Add(_source);
        Controls.Add(_preview);
        ElWinThemeManager.ThemeChanged += HandleThemeChanged;
        ApplyTheme();
        RenderPreview();
    }

    /// <summary>Markdown 源文本，默认空字符串。</summary>
    [Browsable(true)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Source
    {
        get => _source.Text;
        set
        {
            var next = value ?? string.Empty;
            if (string.Equals(_source.Text, next, StringComparison.Ordinal))
            {
                RenderPreview();
                return;
            }

            _suppress = true;
            try
            {
                _source.Text = next;
            }
            finally
            {
                _suppress = false;
            }

            RenderPreview();
            SourceChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>显示模式，默认 <see cref="ElMarkdownMode.Preview"/>。</summary>
    [DefaultValue(ElMarkdownMode.Preview)]
    public ElMarkdownMode Mode
    {
        get => _mode;
        set
        {
            if (_mode == value)
            {
                return;
            }

            _mode = value;
            LayoutPanes();
            Invalidate();
        }
    }

    /// <summary>源码编辑框是否只读，默认 false。</summary>
    [DefaultValue(false)]
    public bool ReadOnly
    {
        get => _readOnly;
        set
        {
            _readOnly = value;
            _source.ReadOnly = value;
        }
    }

    /// <summary>源码编辑框是否只读，默认 false；<see cref="ReadOnly"/> 的 WPF 对齐别名。</summary>
    [DefaultValue(false)]
    public bool IsReadOnly
    {
        get => ReadOnly;
        set => ReadOnly = value;
    }

    /// <summary>编辑模式按钮文案，默认「编辑」；对齐 WPF ElMarkdown.EditText。</summary>
    [DefaultValue("")]
    public string EditText
    {
        get => _editText.Length > 0 ? _editText : ElWinLocale.Current.MarkdownEditText;
        set
        {
            _editText = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>预览模式按钮文案，默认「预览」；对齐 WPF ElMarkdown.PreviewText。</summary>
    [DefaultValue("")]
    public string PreviewText
    {
        get => _previewText.Length > 0 ? _previewText : ElWinLocale.Current.MarkdownPreviewText;
        set
        {
            _previewText = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>分屏模式按钮文案，默认「分屏」；对齐 WPF ElMarkdown.SplitText。</summary>
    [DefaultValue("")]
    public string SplitText
    {
        get => _splitText.Length > 0 ? _splitText : ElWinLocale.Current.MarkdownSplitText;
        set
        {
            _splitText = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>源文本变化时触发。</summary>
    public event EventHandler? SourceChanged;

    /// <summary>在源码选区包裹指定前缀 / 后缀（用于工具栏插入语法）。</summary>
    /// <param name="prefix">前缀。</param>
    /// <param name="suffix">后缀。</param>
    /// <param name="placeholder">未选中文本时插入的占位内容。</param>
    public void WrapSelection(string prefix, string suffix, string placeholder)
    {
        var text = _source.Text;
        var start = ElMath.Clamp(_source.SelectionStart, 0, text.Length);
        var length = ElMath.Clamp(_source.SelectionLength, 0, text.Length - start);
        var selected = text.Substring(start, length);
        if (selected.Length == 0)
        {
            selected = placeholder;
        }

        var next = text[..start] + prefix + selected + suffix + text[(start + length)..];
        ApplySource(next, start + prefix.Length + selected.Length + suffix.Length);
    }

    /// <summary>在当前行首插入指定前缀。</summary>
    /// <param name="prefix">行首前缀。</param>
    public void PrefixLine(string prefix)
    {
        var text = _source.Text;
        var caret = ElMath.Clamp(_source.SelectionStart, 0, text.Length);
        var lineStart = text.LastIndexOf('\n', Math.Max(0, caret - 1)) + 1;
        var next = text[..lineStart] + prefix + text[lineStart..];
        ApplySource(next, caret + prefix.Length);
    }

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        LayoutPanes();
    }

    /// <inheritdoc />
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutPanes();
    }

    private void HandleThemeChanged(object? sender, EventArgs e) => ApplyTheme();

    private int ScaleDip(float dip) => Math.Max(1, (int)Math.Round(dip * (DeviceDpi <= 0 ? 1f : DeviceDpi / 96f)));

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (IsHandleCreated)
        {
            Cursor = HitTestButton(e.Location) is not null ? Cursors.Hand : Cursors.Default;
        }
    }

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        var key = HitTestButton(e.Location);
        if (key is null)
        {
            return;
        }

        switch (key)
        {
            case "preview":
                Mode = ElMarkdownMode.Preview;
                break;
            case "edit":
                Mode = ElMarkdownMode.Edit;
                break;
            case "split":
                Mode = ElMarkdownMode.Split;
                break;
            case "h1":
                PrefixLine("# ");
                break;
            case "h2":
                PrefixLine("## ");
                break;
            case "b":
                WrapSelection("**", "**", ElWinLocale.Current.MarkdownBoldText);
                break;
            case "i":
                WrapSelection("*", "*", ElWinLocale.Current.MarkdownItalicText);
                break;
            case "code":
                WrapSelection("`", "`", "code");
                break;
            case "quote":
                PrefixLine("> ");
                break;
            case "list":
                PrefixLine("- ");
                break;
            case "link":
                WrapSelection("[", "](https://example.com)", ElWinLocale.Current.MarkdownLinkText);
                break;
        }
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var theme = ElWinThemeManager.ResolveFor(this);
        var bounds = new RectangleF(0, 0, Width, Height);
        ElPainter.FillRounded(g, bounds, ScaleDip(4), theme.Color("BgBase"));
        ElPainter.DrawRounded(g, bounds, ScaleDip(4), theme.Color("Border"), 1f);

        _buttons.Clear();
        var toolbarHeight = ScaleDip(ToolbarHeightDip);
        var toolbarRect = new RectangleF(1, 1, Math.Max(0, Width - 2), toolbarHeight - 1);
        ElPainter.FillRounded(g, toolbarRect, ScaleDip(3), theme.Color("FillLight"));
        using var borderPen = new Pen(theme.Color("BorderLight"));
        g.DrawLine(borderPen, 1, toolbarHeight, Width - 1, toolbarHeight);

        var font = GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular);
        var definitions = new (string Key, string Label)[]
        {
            ("preview", PreviewText), ("edit", EditText), ("split", SplitText),
            ("h1", "H1"), ("h2", "H2"), ("b", "B"), ("i", "I"),
            ("code", "</>"), ("quote", ">"), ("list", "•"), ("link", "Link"),
        };
        var x = ScaleDip(6);
        var height = ScaleDip(24);
        var y = (toolbarHeight - height) / 2f;
        foreach (var (key, label) in definitions)
        {
            var width = Math.Max(ScaleDip(26), TextRenderer.MeasureText(label, font).Width + ScaleDip(8));
            var rect = new RectangleF(x, y, width, height);
            _buttons.Add((key, label, rect));
            var active = (key == "preview" && _mode == ElMarkdownMode.Preview)
                || (key == "edit" && _mode == ElMarkdownMode.Edit)
                || (key == "split" && _mode == ElMarkdownMode.Split);
            if (active)
            {
                ElPainter.FillRounded(g, rect, ScaleDip(3), theme.Color("PrimaryLight9"));
            }
            else
            {
                ElPainter.FillRounded(g, rect, ScaleDip(3), theme.Color("BgBase"));
                ElPainter.DrawRounded(g, rect, ScaleDip(3), theme.Color("BorderLight"), 1f);
            }

            ElPainter.DrawText(
                g,
                label,
                Rectangle.Round(rect),
                font,
                active ? theme.Color("Primary") : theme.Color("TextRegular"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            x += width + ScaleDip(2);
        }
    }

    private void OnSourceTextChanged(object? sender, EventArgs e)
    {
        if (_suppress)
        {
            return;
        }

        RenderPreview();
        SourceChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ApplyTheme()
    {
        _theme = ElWinThemeManager.ResolveFor(this);
        BackColor = _theme.Color("BgBase");
        _source.BackColor = _theme.Color("BgBase");
        _source.ForeColor = _theme.Color("TextRegular");
        _source.Font = GetFont((float)_theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, true);
        _preview.BackColor = _theme.Color("BgBase");
        _preview.ForeColor = _theme.Color("TextRegular");
        _preview.Font = GetFont((float)_theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular);
        LayoutPanes();
        RenderPreview();
        Invalidate();
    }

    private void LayoutPanes()
    {
        if (_source is null || _preview is null || _source.IsDisposed || _preview.IsDisposed)
        {
            return;
        }

        var top = ScaleDip(ToolbarHeightDip);
        var pad = ScaleDip(8);
        var content = new Rectangle(pad, top + pad, Math.Max(1, Width - pad * 2), Math.Max(1, Height - top - pad * 2));
        _source.Visible = _mode is ElMarkdownMode.Edit or ElMarkdownMode.Split;
        _preview.Visible = _mode is ElMarkdownMode.Preview or ElMarkdownMode.Split;
        if (_mode == ElMarkdownMode.Preview)
        {
            _preview.Bounds = content;
        }
        else if (_mode == ElMarkdownMode.Edit)
        {
            _source.Bounds = content;
        }
        else
        {
            var half = Math.Max(1, (content.Width - pad) / 2);
            _source.Bounds = new Rectangle(content.X, content.Y, half, content.Height);
            _dividerRect = new RectangleF(content.X + half + pad / 2f, content.Y, Math.Max(1, pad), content.Height);
            _preview.Bounds = new Rectangle(content.X + half + pad, content.Y, Math.Max(1, content.Width - half - pad), content.Height);
        }
    }

    private void ApplySource(string next, int caret)
    {
        _suppress = true;
        try
        {
            _source.Text = next;
            _source.SelectionStart = ElMath.Clamp(caret, 0, next.Length);
            _source.SelectionLength = 0;
        }
        finally
        {
            _suppress = false;
        }

        RenderPreview();
        SourceChanged?.Invoke(this, EventArgs.Empty);
        if (_source.CanFocus)
        {
            _source.Focus();
        }
    }

    private string? HitTestButton(Point point)
    {
        foreach (var (key, _, rect) in _buttons)
        {
            if (rect.Contains(point))
            {
                return key;
            }
        }

        return null;
    }

    private void RenderPreview()
    {
        if (_preview is null || _preview.IsDisposed)
        {
            return;
        }

        _preview.Clear();
        var lines = _source.Text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        var inCode = false;
        var baseSize = (float)_theme.Scalar(ElTokenKeys.FontSizeBase);
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            var trimmed = line.Trim();
            if (trimmed.StartsWith("```", StringComparison.Ordinal))
            {
                inCode = !inCode;
                continue;
            }

            if (inCode)
            {
                AppendRun(line + "\n", baseSize - 1, FontStyle.Regular, _theme.Color("TextRegular"), true, false);
                continue;
            }

            if (trimmed.Length == 0)
            {
                AppendRun("\n", baseSize, FontStyle.Regular, _theme.Color("TextRegular"), false, false);
                continue;
            }

            if (trimmed.StartsWith("#", StringComparison.Ordinal))
            {
                var level = 0;
                while (level < trimmed.Length && level < 6 && trimmed[level] == '#')
                {
                    level++;
                }

                var size = level == 1
                    ? (float)_theme.Scalar(ElTokenKeys.FontSizeExtraLarge)
                    : level == 2
                        ? (float)_theme.Scalar(ElTokenKeys.FontSizeLarge)
                        : level == 3 ? (float)_theme.Scalar(ElTokenKeys.FontSizeMedium) : baseSize;
                AppendInline(trimmed[level..].Trim(), size, FontStyle.Bold, _theme.Color("TextPrimary"));
                AppendRun("\n", baseSize, FontStyle.Regular, _theme.Color("TextRegular"), false, false);
                continue;
            }

            if (trimmed is "---" or "***" or "___")
            {
                AppendRun("────────\n", baseSize, FontStyle.Regular, _theme.Color("BorderLight"), false, false);
                continue;
            }

            if (trimmed.StartsWith("|", StringComparison.Ordinal))
            {
                if (trimmed.Trim('|').All(c => c is '-' or ':' or '|' or ' '))
                {
                    continue;
                }

                AppendRun(trimmed.Replace("|", "  "), baseSize, FontStyle.Regular, _theme.Color("TextRegular"), true, false);
                AppendRun("\n", baseSize, FontStyle.Regular, _theme.Color("TextRegular"), false, false);
                continue;
            }

            if (trimmed.StartsWith(">", StringComparison.Ordinal))
            {
                AppendInline(trimmed[1..].Trim(), baseSize, FontStyle.Italic, _theme.Color("TextSecondary"));
                AppendRun("\n", baseSize, FontStyle.Regular, _theme.Color("TextRegular"), false, false);
                continue;
            }

            if (trimmed.StartsWith("- ", StringComparison.Ordinal) || trimmed.StartsWith("* ", StringComparison.Ordinal))
            {
                var content = trimmed[2..].Trim();
                var marker = "• ";
                if (content.StartsWith("[ ] ", StringComparison.Ordinal))
                {
                    marker = "☐ ";
                    content = content[4..];
                }
                else if (content.StartsWith("[x] ", StringComparison.OrdinalIgnoreCase))
                {
                    marker = "☑ ";
                    content = content[4..];
                }

                AppendRun("  " + marker, baseSize, FontStyle.Regular, _theme.Color("TextRegular"), false, false);
                AppendInline(content, baseSize, FontStyle.Regular, _theme.Color("TextRegular"));
                AppendRun("\n", baseSize, FontStyle.Regular, _theme.Color("TextRegular"), false, false);
                continue;
            }

            AppendInline(trimmed, baseSize, FontStyle.Regular, _theme.Color("TextRegular"));
            AppendRun("\n", baseSize, FontStyle.Regular, _theme.Color("TextRegular"), false, false);
        }
    }

    private void AppendInline(string text, float size, FontStyle style, Color color)
    {
        var i = 0;
        while (i < text.Length)
        {
            if (i + 1 < text.Length && text[i] == '*' && text[i + 1] == '*')
            {
                var end = text.IndexOf("**", i + 2, StringComparison.Ordinal);
                if (end > i + 2)
                {
                    AppendRun(text[(i + 2)..end], size, style | FontStyle.Bold, color, false, false);
                    i = end + 2;
                    continue;
                }
            }

            if (i + 1 < text.Length && text[i] == '~' && text[i + 1] == '~')
            {
                var end = text.IndexOf("~~", i + 2, StringComparison.Ordinal);
                if (end > i + 2)
                {
                    AppendRun(text[(i + 2)..end], size, style | FontStyle.Strikeout, color, false, false);
                    i = end + 2;
                    continue;
                }
            }

            if (text[i] == '`')
            {
                var end = text.IndexOf('`', i + 1);
                if (end > i + 1)
                {
                    AppendRun(text[(i + 1)..end], size - 1, style, _theme.Color("TextRegular"), true, false);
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
                        AppendRun(text[(i + 1)..close], size, style | FontStyle.Underline, _theme.Color("Primary"), false, false);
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
                    AppendRun(text[(i + 1)..end], size, style | FontStyle.Italic, color, false, false);
                    i = end + 1;
                    continue;
                }
            }

            var next = text.IndexOfAny(new[] { '*', '`', '[', '~' }, i + 1);
            var stop = next < 0 ? text.Length : next;
            AppendRun(text[i..stop], size, style, color, false, false);
            i = stop;
        }
    }

    private void AppendRun(string text, float size, FontStyle style, Color color, bool mono, bool underline)
    {
        _preview.Select(_preview.TextLength, 0);
        _preview.SelectionFont = GetFont(size, underline ? style | FontStyle.Underline : style, mono);
        _preview.SelectionColor = color;
        _preview.SelectionBackColor = _theme.Color("BgBase");
        _preview.SelectedText = text;
    }

    private Font GetFont(float sizeDip, FontStyle style, bool mono = false)
    {
        var family = mono ? _theme.MonoFontFamily : _theme.DefaultFontFamily;
        var dpi = DeviceDpi <= 0 ? 1f : DeviceDpi / 96f;
        var key = (family, sizeDip, style, mono, dpi);
        if (!_fonts.TryGetValue(key, out var font))
        {
            font = _theme.CreateFont(sizeDip, style, dpi, mono);
            _fonts[key] = font;
        }

        return font;
    }

    /// <inheritdoc />
    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        ApplyTheme();
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ElWinThemeManager.ThemeChanged -= HandleThemeChanged;
            foreach (var font in _fonts.Values)
            {
                font.Dispose();
            }

            _fonts.Clear();
        }

        base.Dispose(disposing);
    }
}
