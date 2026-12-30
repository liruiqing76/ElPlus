using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 富文本编辑器，对应 WPF 侧 <c>ElRichText</c>。
/// 自绘工具栏 + 原生 <see cref="RichTextBox"/>，支持标题 / 粗体 / 斜体 / 下划线 / 删除线 /
/// 列表 / 对齐 / 撤销重做 / 清除格式与 RTF 序列化。
/// </summary>
public class ElRichText : Control
{
    private const int ToolbarHeightDip = 34;

    private readonly RichTextBox _editor;
    private readonly Label _placeholderLabel;
    private readonly List<(string Key, string Label, RectangleF Rect)> _buttons = new();
    private readonly Dictionary<(string Family, float SizeDip, FontStyle Style, bool Mono, float Dpi), Font> _fonts = new();
    private Font? _editorFont;
    private ElWinTheme _theme;
    private bool _showToolbar = true;
    private string _placeholder = string.Empty;

    /// <summary>初始化富文本编辑器。</summary>
    public ElRichText()
    {
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw,
            true);
        _theme = ElWinThemeManager.Current;
        Size = new Size(480, 220);
        BackColor = _theme.Color("BgBase");
        _editor = new RichTextBox
        {
            BorderStyle = BorderStyle.None,
            ScrollBars = RichTextBoxScrollBars.Vertical,
            DetectUrls = true,
            AcceptsTab = true,
        };
        _editor.TextChanged += (_, _) => OnTextChanged(EventArgs.Empty);
        _editor.TextChanged += (_, _) => SyncPlaceholder();
        _editor.SelectionChanged += (_, _) => SelectionChanged?.Invoke(this, EventArgs.Empty);
        _placeholderLabel = new Label
        {
            AutoSize = true,
            Visible = false,
            UseMnemonic = false,
        };
        // 占位标签不抢焦点：点击时把焦点交还编辑器。
        _placeholderLabel.Click += (_, _) => FocusEditor();
        Controls.Add(_editor);
        Controls.Add(_placeholderLabel);
        ElWinThemeManager.ThemeChanged += HandleThemeChanged;
        ApplyTheme();
    }

    /// <summary>编辑器纯文本内容。</summary>
    [Browsable(true)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public new string Text
    {
        get => _editor.Text;
        set => _editor.Text = value ?? string.Empty;
    }

    /// <summary>是否显示工具栏，默认 true。</summary>
    [DefaultValue(true)]
    public bool ShowToolbar
    {
        get => _showToolbar;
        set
        {
            if (_showToolbar == value)
            {
                return;
            }

            _showToolbar = value;
            LayoutEditor();
            Invalidate();
        }
    }

    /// <summary>是否只读，默认 false。</summary>
    [DefaultValue(false)]
    public bool ReadOnly
    {
        get => _editor.ReadOnly;
        set => _editor.ReadOnly = value;
    }

    /// <summary>是否只读，默认 <see langword="false"/>。等价于 <see cref="ReadOnly"/>，用于与 WPF 侧命名对齐。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsReadOnly
    {
        get => ReadOnly;
        set => ReadOnly = value;
    }

    /// <summary>内容为空时显示的占位提示，默认空字符串。</summary>
    [DefaultValue("")]
    public string Placeholder
    {
        get => _placeholder;
        set
        {
            var next = value ?? string.Empty;
            if (_placeholder == next)
            {
                return;
            }

            _placeholder = next;
            SyncPlaceholder();
            Invalidate();
        }
    }

    /// <summary>当前选区变化时触发。</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>当前选区起始位置（从 0 开始），默认 0。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectionStart
    {
        get => _editor.SelectionStart;
        set => _editor.SelectionStart = ElMath.Clamp(value, 0, _editor.TextLength);
    }

    /// <summary>当前选区字符数，默认 0。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectionLength
    {
        get => _editor.SelectionLength;
        set => _editor.SelectionLength = ElMath.Clamp(value, 0, _editor.TextLength);
    }

    /// <summary>获取当前文档 RTF 文本。</summary>
    public string GetRtf() => _editor.Rtf ?? string.Empty;

    /// <summary>获取当前文档的 XAML 表示。WinForms 侧没有 XAML 文档模型，这里返回 RTF 文本以保持接口可用。</summary>
    public string GetXaml() => GetRtf();

    /// <summary>从 XAML 表示载入文档。WinForms 侧按 RTF 文本处理，为空时忽略。</summary>
    /// <param name="xaml">RTF 文本。</param>
    public void SetXaml(string xaml) => SetRtf(xaml);

    /// <summary>从 RTF 文本载入文档；为空时忽略。</summary>
    /// <param name="rtf">RTF 文本。</param>
    public void SetRtf(string rtf)
    {
        if (!string.IsNullOrEmpty(rtf))
        {
            _editor.Rtf = rtf;
        }
    }

    /// <summary>清除当前选区格式（恢复正文字号、常规字重与默认颜色）。</summary>
    public void ClearFormatting()
    {
        var start = _editor.SelectionStart;
        var length = _editor.SelectionLength;
        _editor.SelectAll();
        _editor.SelectionFont = GetFont((float)_theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular);
        _editor.SelectionColor = _theme.Color("TextRegular");
        _editor.SelectionBackColor = _theme.Color("BgBase");
        _editor.SelectionAlignment = HorizontalAlignment.Left;
        _editor.SelectionBullet = false;
        _editor.SelectionIndent = 0;
        _editor.Select(ElMath.Clamp(start, 0, _editor.TextLength), ElMath.Clamp(length, 0, _editor.TextLength - ElMath.Clamp(start, 0, _editor.TextLength)));
    }

    /// <summary>切换当前选区删除线。</summary>
    public void ToggleStrikethrough() => ToggleStyle(FontStyle.Strikeout);

    /// <summary>在当前选区位置插入超链接：把选区文字替换为 <paramref name="text"/> 并附带 <paramref name="url"/> 的链接样式。</summary>
    /// <param name="text">链接显示文字；为空时使用链接地址。</param>
    /// <param name="url">链接地址。</param>
    public void InsertLink(string text, string url)
    {
        var label = string.IsNullOrEmpty(text) ? url ?? string.Empty : text;
        if (string.IsNullOrEmpty(label))
        {
            return;
        }

        _editor.SelectedText = label;
        var start = _editor.SelectionStart - label.Length;
        if (start < 0)
        {
            return;
        }

        var end = _editor.SelectionStart;
        _editor.Select(start, label.Length);
        _editor.SelectionColor = _theme.Color("Primary");
        _editor.SelectionFont = GetFont(
            (float)_theme.Scalar(ElTokenKeys.FontSizeBase),
            (_editor.SelectionFont ?? GetFont((float)_theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular)).Style | FontStyle.Underline);
        _editor.Select(end, 0);
    }

    /// <summary>在当前选区位置插入图片占位：写入替代文本并以图片色高亮，便于纯文本编辑器表达图文混排。</summary>
    /// <param name="url">图片地址。</param>
    /// <param name="alt">替代文本；为空时使用图片地址。</param>
    public void InsertImage(string url, string alt = "")
    {
        var label = string.IsNullOrEmpty(alt) ? url ?? string.Empty : alt;
        if (string.IsNullOrEmpty(label))
        {
            return;
        }

        var token = ElWinLocale.Current.RichTextImageToken(label);
        _editor.SelectedText = token;
        var start = _editor.SelectionStart - token.Length;
        if (start < 0)
        {
            return;
        }

        var end = _editor.SelectionStart;
        _editor.Select(start, token.Length);
        _editor.SelectionColor = _theme.Color("TextSecondary");
        _editor.SelectionFont = GetFont((float)_theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Italic);
        _editor.Select(end, 0);
    }

    /// <summary>设置当前选区标题级别：0 为正文，1~3 为一级 / 二级 / 三级标题。</summary>
    /// <param name="level">标题级别（0~3）。</param>
    public void SetHeading(int level)
    {
        var sizeToken = ElMath.Clamp(level, 0, 3) switch
        {
            1 => ElTokenKeys.FontSizeExtraLarge,
            2 => ElTokenKeys.FontSizeLarge,
            3 => ElTokenKeys.FontSizeMedium,
            _ => ElTokenKeys.FontSizeBase,
        };
        var style = level > 0 ? FontStyle.Bold : FontStyle.Regular;
        _editor.SelectionFont = GetFont((float)_theme.Scalar(sizeToken), style);
    }

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        LayoutEditor();
    }

    /// <inheritdoc />
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutEditor();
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
        if (e.Button != MouseButtons.Left || !_showToolbar)
        {
            return;
        }

        var key = HitTestButton(e.Location);
        if (key is not null)
        {
            Execute(key);
            FocusEditor();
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
        if (_showToolbar)
        {
            var toolbarHeight = ScaleDip(ToolbarHeightDip);
            var toolbarRect = new RectangleF(1, 1, Math.Max(0, Width - 2), toolbarHeight - 1);
            ElPainter.FillRounded(g, toolbarRect, ScaleDip(3), theme.Color("FillLight"));
            using var borderPen = new Pen(theme.Color("BorderLight"));
            g.DrawLine(borderPen, 1, toolbarHeight, Width - 1, toolbarHeight);

            var font = GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Bold);
            var definitions = new (string Key, string Label)[]
            {
                ("h1", "H1"), ("h2", "H2"), ("p", "P"),
                ("b", "B"), ("i", "I"), ("u", "U"), ("s", "S"),
                ("ul", "•"), ("left", "L"), ("center", "C"), ("right", "R"),
                ("undo", "↶"), ("redo", "↷"), ("clear", "×"),
            };
            var x = ScaleDip(6);
            var size = ScaleDip(26);
            var gap = ScaleDip(2);
            var y = (toolbarHeight - size) / 2f;
            foreach (var (key, label) in definitions)
            {
                var rect = new RectangleF(x, y, size, size);
                _buttons.Add((key, label, rect));
                ElPainter.FillRounded(g, rect, ScaleDip(3), theme.Color("BgBase"));
                ElPainter.DrawRounded(g, rect, ScaleDip(3), theme.Color("BorderLight"), 1f);
                ElPainter.DrawText(
                    g,
                    label,
                    Rectangle.Round(rect),
                    font,
                    theme.Color("TextRegular"),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
                x += size + gap;
            }
        }
    }

    private void ApplyTheme()
    {
        _theme = ElWinThemeManager.ResolveFor(this);
        BackColor = _theme.Color("BgBase");
        _editor.BackColor = _theme.Color("BgBase");
        _editor.ForeColor = _theme.Color("TextRegular");
        _editorFont = GetFont((float)_theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular);
        _editor.Font = _editorFont;
        LayoutEditor();
        Invalidate();
    }

    private void LayoutEditor()
    {
        if (_editor is null || _editor.IsDisposed)
        {
            return;
        }

        var top = _showToolbar ? ScaleDip(ToolbarHeightDip) : 0;
        var pad = ScaleDip(8);
        _editor.Bounds = new Rectangle(pad, top + pad, Math.Max(1, Width - pad * 2), Math.Max(1, Height - top - pad * 2));
        SyncPlaceholder();
    }

    /// <summary>内容为空且设置了占位提示时，在编辑器左上角显示提示文字。</summary>
    private void SyncPlaceholder()
    {
        if (_placeholderLabel is null || _placeholderLabel.IsDisposed || _editor is null || _editor.IsDisposed)
        {
            return;
        }

        var show = !string.IsNullOrEmpty(_placeholder) && _editor.TextLength == 0;
        _placeholderLabel.Visible = show;
        if (!show)
        {
            return;
        }

        _placeholderLabel.Text = _placeholder;
        _placeholderLabel.ForeColor = _theme.Color("TextPlaceholder");
        _placeholderLabel.BackColor = _theme.Color("BgBase");
        _placeholderLabel.Font = GetFont((float)_theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular);
        _placeholderLabel.Location = new Point(_editor.Left + ScaleDip(2), _editor.Top + ScaleDip(2));
        _placeholderLabel.BringToFront();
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

    private void Execute(string key)
    {
        switch (key)
        {
            case "h1":
                SetHeading(1);
                break;
            case "h2":
                SetHeading(2);
                break;
            case "p":
                SetHeading(0);
                break;
            case "b":
                ToggleStyle(FontStyle.Bold);
                break;
            case "i":
                ToggleStyle(FontStyle.Italic);
                break;
            case "u":
                ToggleStyle(FontStyle.Underline);
                break;
            case "s":
                ToggleStrikethrough();
                break;
            case "ul":
                _editor.SelectionBullet = !_editor.SelectionBullet;
                break;
            case "left":
                _editor.SelectionAlignment = HorizontalAlignment.Left;
                break;
            case "center":
                _editor.SelectionAlignment = HorizontalAlignment.Center;
                break;
            case "right":
                _editor.SelectionAlignment = HorizontalAlignment.Right;
                break;
            case "undo":
                if (_editor.CanUndo)
                {
                    _editor.Undo();
                }

                break;
            case "redo":
                if (_editor.CanRedo)
                {
                    _editor.Redo();
                }

                break;
            case "clear":
                ClearFormatting();
                break;
        }
    }

    private void ToggleStyle(FontStyle style)
    {
        var current = _editor.SelectionFont ?? _editor.Font;
        var sizeDip = (float)_theme.Scalar(ElTokenKeys.FontSizeBase);
        var nextStyle = current.Style ^ style;
        _editor.SelectionFont = GetFont(sizeDip, nextStyle);
    }

    private Font GetFont(float sizeDip, FontStyle style, bool mono = false)
    {
        var family = mono ? _theme.ResolvedMonoFontFamily : _theme.ResolvedDefaultFontFamily;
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

    private void FocusEditor()
    {
        if (_editor.CanFocus)
        {
            _editor.Focus();
        }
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
