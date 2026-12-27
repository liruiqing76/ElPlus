using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 原生自绘输入框：自绘外框 + 内部无边框原生 <see cref="TextBox"/>，
/// 保留 IME、选区、剪贴板、快捷键与键盘导航能力。
/// </summary>
public class ElInput : ElControlBase, IElWinFormControl
{
    private readonly TextBox _textBox;
    private string _placeholder = string.Empty;
    private bool _initialCaptured;
    private string _initialText = string.Empty;
    private readonly ElTrackedFont _editorFontTracker = new();
    private ElInputType _inputType = ElInputType.Text;
    private bool _readonly;
    private bool _isInvalid;
    private bool _clearable;
    private RectangleF _clearRect;
    private string _prefixIcon = string.Empty;
    private string _suffixIcon = string.Empty;
    private string _clearIcon = "×";
    private int _minLength;
    private int _maxLength;
    private bool _showWordLimit;
    private bool _autofocus;
    private int _rows = 2;
    private bool _autosize;
    private int _maxLines;
    private bool _showPassword;
    private Func<string, string>? _formatter;
    private Func<string, string>? _parser;
    private bool _suppressFormatting;
    private string _lastRawText = string.Empty;
    private RectangleF _togglePasswordRect;
    private RectangleF _prefixRect;
    private RectangleF _suffixRect;
    private bool _passwordVisible;
    private ElInputResize _resize = ElInputResize.Vertical;
    private HorizontalAlignment _textAlignment = HorizontalAlignment.Left;

    /// <summary>初始化输入框并创建内部文本编辑器。</summary>
    public ElInput()
    {
        AccessibleRole = AccessibleRole.Text;
        Size = new Size(220, 32);
        _textBox = new TextBox
        {
            BorderStyle = BorderStyle.None,
            AutoSize = false,
            TabStop = true,
        };
        _textBox.TextChanged += (_, _) =>
        {
            ApplyFormatting();
            OnTextChanged(EventArgs.Empty);
            LayoutEditor();
            Invalidate();
        };
        _textBox.GotFocus += (_, _) => Invalidate();
        _textBox.LostFocus += (_, _) => Invalidate();
        Controls.Add(_textBox);
    }

    /// <summary>输入框文本。</summary>
    [Browsable(true)]
    [DefaultValue("")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public new string Text
    {
        get => _textBox.Text;
        set => _textBox.Text = value ?? string.Empty;
    }

    /// <summary>占位文本。</summary>
    [DefaultValue("")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Placeholder
    {
        get => _placeholder;
        set
        {
            _placeholder = value ?? string.Empty;
            ElTextBoxHelper.SetPlaceholder(_textBox, _placeholder);
        }
    }

    /// <summary>输入框类型，默认 <see cref="ElInputType.Text"/>。</summary>
    [DefaultValue(ElInputType.Text)]
    public ElInputType InputType
    {
        get => _inputType;
        set
        {
            _inputType = value;
            ApplyInputType();
            LayoutEditor();
            Invalidate();
        }
    }

    /// <summary>是否只读。</summary>
    [DefaultValue(false)]
    public bool Readonly
    {
        get => _readonly;
        set
        {
            _readonly = value;
            _textBox.ReadOnly = value;
            Invalidate();
        }
    }

    /// <summary>是否显示校验错误边框。</summary>
    [DefaultValue(false)]
    public bool IsInvalid
    {
        get => _isInvalid;
        set
        {
            _isInvalid = value;
            Invalidate();
        }
    }

    /// <summary>是否在文本非空且可用时显示清除按钮。</summary>
    [DefaultValue(false)]
    public bool Clearable
    {
        get => _clearable;
        set
        {
            _clearable = value;
            LayoutEditor();
            Invalidate();
        }
    }

    /// <summary>前缀图标字形（Unicode 字符或短文本），默认空字符串表示不显示。</summary>
    [DefaultValue("")]
    public string PrefixIcon
    {
        get => _prefixIcon;
        set
        {
            _prefixIcon = value ?? string.Empty;
            LayoutEditor();
            Invalidate();
        }
    }

    /// <summary>后缀图标字形，默认空字符串表示不显示。</summary>
    [DefaultValue("")]
    public string SuffixIcon
    {
        get => _suffixIcon;
        set
        {
            _suffixIcon = value ?? string.Empty;
            LayoutEditor();
            Invalidate();
        }
    }

    /// <summary>清除按钮图标字形，默认“×”。</summary>
    [DefaultValue("×")]
    public string ClearIcon
    {
        get => _clearIcon;
        set
        {
            _clearIcon = string.IsNullOrEmpty(value) ? "×" : value;
            Invalidate();
        }
    }

    /// <summary>最小字符数；大于 0 且文本非空但长度不足时显示校验错误边框，默认 0 表示不校验。</summary>
    [DefaultValue(0)]
    public int MinLength
    {
        get => _minLength;
        set
        {
            _minLength = Math.Max(0, value);
            Invalidate();
        }
    }

    /// <summary>最大字符数；大于 0 时限制输入长度，默认 0 表示不限制。</summary>
    [DefaultValue(0)]
    public int MaxLength
    {
        get => _maxLength;
        set
        {
            _maxLength = Math.Max(0, value);
            _textBox.MaxLength = _maxLength;
            UpdateWordLimitText();
            Invalidate();
        }
    }

    /// <summary>是否在输入框右下角显示字数统计（配合 <see cref="MaxLength"/> 使用），默认 false。</summary>
    [DefaultValue(false)]
    public bool ShowWordLimit
    {
        get => _showWordLimit;
        set
        {
            _showWordLimit = value;
            UpdateWordLimitText();
            Invalidate();
        }
    }

    /// <summary>是否在创建后自动获得焦点，默认 false。</summary>
    [DefaultValue(false)]
    public bool Autofocus
    {
        get => _autofocus;
        set => _autofocus = value;
    }

    /// <summary>多行文本域的显示行数，默认 2；仅在 <see cref="InputType"/> 为 TextArea 时生效。</summary>
    [DefaultValue(2)]
    public int Rows
    {
        get => _rows;
        set
        {
            _rows = Math.Max(1, value);
            LayoutEditor();
            Invalidate();
        }
    }

    /// <summary>是否随内容自动调整多行文本域高度，默认 false。</summary>
    [DefaultValue(false)]
    public bool Autosize
    {
        get => _autosize;
        set
        {
            _autosize = value;
            LayoutEditor();
            Invalidate();
        }
    }

    /// <summary>自动增高时的最大行数；0 表示不限制，默认 0。</summary>
    [DefaultValue(0)]
    public int MaxLines
    {
        get => _maxLines;
        set
        {
            _maxLines = Math.Max(0, value);
            LayoutEditor();
            Invalidate();
        }
    }

    /// <summary>是否显示密码可见性切换按钮（仅密码类型有效），默认 false。</summary>
    [DefaultValue(false)]
    public bool ShowPassword
    {
        get => _showPassword;
        set
        {
            _showPassword = value;
            ApplyInputType();
            LayoutEditor();
            Invalidate();
        }
    }

    /// <summary>格式化函数：把原始输入转为展示文本；为 null 时不格式化。</summary>
    [Browsable(false)]
    [DefaultValue(null)]
    public Func<string, string>? Formatter
    {
        get => _formatter;
        set => _formatter = value;
    }

    /// <summary>解析函数：把展示文本还原为原始值；为 null 时不解析。</summary>
    [Browsable(false)]
    [DefaultValue(null)]
    public Func<string, string>? Parser
    {
        get => _parser;
        set => _parser = value;
    }

    /// <summary>当前文本是否非空。</summary>
    [Browsable(false)]
    public bool HasText => !string.IsNullOrEmpty(_textBox.Text);

    /// <summary>字数统计文本，形如“3 / 100”；未启用 <see cref="ShowWordLimit"/> 或未设置 <see cref="MaxLength"/> 时为空。</summary>
    [Browsable(false)]
    public string WordLimitText =>
        ShowWordLimit && MaxLength > 0 ? $"{_textBox.Text.Length} / {MaxLength}" : string.Empty;

    /// <summary>当前是否因长度不足而处于校验失败状态。</summary>
    [Browsable(false)]
    public bool HasMinLengthError =>
        MinLength > 0 && !string.IsNullOrEmpty(_textBox.Text) && _textBox.Text.Length < MinLength;

    /// <summary>密码当前是否以明文显示。</summary>
    [Browsable(false)]
    public bool PasswordVisible => _passwordVisible;

    /// <summary>文本变化时触发。</summary>
    public event EventHandler? ValueChanged
    {
        add => TextChanged += value;
        remove => TextChanged -= value;
    }

    /// <summary>清空输入框文本并保持焦点。</summary>
    public void Clear()
    {
        Text = string.Empty;
        if (IsHandleCreated && !IsDisposed)
        {
            _textBox.Focus();
        }
    }

    /// <summary>多行文本域的缩放策略，默认 <see cref="ElInputResize.Vertical"/>。</summary>
    [DefaultValue(ElInputResize.Vertical)]
    public ElInputResize ResizeMode
    {
        get => _resize;
        set
        {
            _resize = value;
            Invalidate();
        }
    }

    /// <summary>
    /// 文本域可调整尺寸方向，默认 <see cref="ElInputResize.Vertical"/>；
    /// 对齐 WPF ElInput.Resize，是 <see cref="ResizeMode"/> 的别名。
    /// 注意：有意隐藏基类事件 <see cref="Control.Resize"/>（本控件用属性表达「可调整方向」，不使用该事件）。
    /// </summary>
    [DefaultValue(ElInputResize.Vertical)]
    public new ElInputResize Resize
    {
        get => ResizeMode;
        set => ResizeMode = value;
    }

    /// <summary>
    /// 输入框类型，默认 <see cref="ElInputType.Text"/>；
    /// 对齐 WPF ElInput.Type，是 <see cref="InputType"/> 的别名。
    /// </summary>
    [DefaultValue(ElInputType.Text)]
    public ElInputType Type
    {
        get => InputType;
        set => InputType = value;
    }

    /// <summary>编辑器内文本对齐方式，默认 <see cref="HorizontalAlignment.Left"/>。</summary>
    [DefaultValue(HorizontalAlignment.Left)]
    public HorizontalAlignment TextAlignment
    {
        get => _textAlignment;
        set
        {
            _textAlignment = value;
            _textBox.TextAlign = value switch
            {
                HorizontalAlignment.Center => System.Windows.Forms.HorizontalAlignment.Center,
                HorizontalAlignment.Right => System.Windows.Forms.HorizontalAlignment.Right,
                _ => System.Windows.Forms.HorizontalAlignment.Left,
            };
            Invalidate();
        }
    }

    internal TextBox Editor => _textBox;

    object? IElWinFormControl.GetFormValue()
    {
        CaptureInitial();
        return Text;
    }

    void IElWinFormControl.ResetFormValue()
    {
        CaptureInitial();
        Text = _initialText;
    }

    private void CaptureInitial()
    {
        if (_initialCaptured)
        {
            return;
        }

        _initialCaptured = true;
        _initialText = _textBox.Text;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyTokenMetrics();
        CaptureInitial();
        if (Autofocus)
        {
            _textBox.Focus();
        }
    }

    protected override void OnControlSizeChanged()
    {
        ApplyTokenMetrics();
    }

    protected override void OnThemeChanged()
    {
        ApplyTokenMetrics();
        base.OnThemeChanged();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutEditor();
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        LayoutEditor();
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        _textBox.Enabled = Enabled;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!Enabled)
        {
            return;
        }

        if (Clearable && !string.IsNullOrEmpty(Text) && _clearRect.Contains(e.Location))
        {
            Text = string.Empty;
            _textBox.Focus();
            return;
        }

        if (ShowPassword && _togglePasswordRect.Contains(e.Location))
        {
            _passwordVisible = !_passwordVisible;
            ApplyInputType();
            LayoutEditor();
            Invalidate();
            _textBox.Focus();
        }
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        _textBox.Focus();
    }

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
        var disabled = !Enabled;
        var focused = _textBox.Focused || Focused;
        var background = disabled ? theme.Color("DisabledBg") : Readonly ? theme.Color("FillLight") : theme.Color("BgBase");
        var invalid = IsInvalid || HasMinLengthError;
        var borderColor = disabled
            ? theme.Color("DisabledBorder")
            : invalid
                ? theme.Color("Danger")
                : focused
                    ? theme.Color("Primary")
                    : IsHover ? theme.Color("BorderLight") : theme.Color("Border");
        var foreground = disabled ? theme.Color("DisabledText") : theme.Color("TextRegular");

        ElPainter.FillRounded(g, bounds, radius, background);
        ElPainter.DrawRounded(g, bounds, radius, borderColor, focused ? ScaleF(1.5f) : 1f);

        DrawAffixIcons(g, theme, bounds, disabled);
        DrawClearButton(g, theme, bounds);
        DrawPasswordToggle(g, theme, bounds, disabled);
        DrawWordLimit(g, theme, bounds, disabled);

        _textBox.ForeColor = foreground;
        _textBox.BackColor = background;
    }

    private void DrawAffixIcons(Graphics g, ElWinTheme theme, RectangleF bounds, bool disabled)
    {
        var size = ScaleDip(16);
        var iconColor = disabled ? theme.Color("DisabledText") : theme.Color("TextSecondary");
        _prefixRect = RectangleF.Empty;
        _suffixRect = RectangleF.Empty;
        if (string.IsNullOrEmpty(PrefixIcon) && string.IsNullOrEmpty(SuffixIcon))
        {
            return;
        }

        using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        if (!string.IsNullOrEmpty(PrefixIcon))
        {
            _prefixRect = new RectangleF(bounds.X + ScaleDip(6), bounds.Y + (bounds.Height - size) / 2f, size, size);
            ElPainter.DrawText(
                g,
                PrefixIcon,
                Rectangle.Round(_prefixRect),
                font,
                iconColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }

        if (!string.IsNullOrEmpty(SuffixIcon))
        {
            var rightEdge = bounds.Right - ScaleDip(6);
            if (ShowPassword && _inputType == ElInputType.Password)
            {
                rightEdge -= size + ScaleDip(4);
            }

            _suffixRect = new RectangleF(rightEdge - size, bounds.Y + (bounds.Height - size) / 2f, size, size);
            ElPainter.DrawText(
                g,
                SuffixIcon,
                Rectangle.Round(_suffixRect),
                font,
                iconColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    private void DrawClearButton(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var showClear = Clearable && Enabled && !string.IsNullOrEmpty(Text);
        if (!showClear)
        {
            _clearRect = RectangleF.Empty;
            return;
        }

        var size = ScaleDip(18);
        var rightEdge = bounds.Right - ScaleDip(6);
        if (ShowPassword && _inputType == ElInputType.Password)
        {
            rightEdge -= size + ScaleDip(4);
        }

        _clearRect = new RectangleF(rightEdge - size, bounds.Y + (bounds.Height - size) / 2f, size, size);
        using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeMedium), FontStyle.Regular, DpiScale);
        ElPainter.DrawText(
            g,
            ClearIcon,
            Rectangle.Round(_clearRect),
            font,
            theme.Color("TextPlaceholder"),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }

    private void DrawPasswordToggle(Graphics g, ElWinTheme theme, RectangleF bounds, bool disabled)
    {
        _togglePasswordRect = RectangleF.Empty;
        if (!ShowPassword || _inputType != ElInputType.Password)
        {
            return;
        }

        var size = ScaleDip(18);
        _togglePasswordRect = new RectangleF(
            bounds.Right - ScaleDip(6) - size,
            bounds.Y + (bounds.Height - size) / 2f,
            size,
            size);
        using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
        ElPainter.DrawText(
            g,
            _passwordVisible ? "◉" : "◎",
            Rectangle.Round(_togglePasswordRect),
            font,
            disabled ? theme.Color("DisabledText") : theme.Color("TextSecondary"),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }

    private void DrawWordLimit(Graphics g, ElWinTheme theme, RectangleF bounds, bool disabled)
    {
        if (!ShowWordLimit || MaxLength <= 0)
        {
            return;
        }

        using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        var text = WordLimitText;
        var height = (int)font.GetHeight(g);
        var rect = _inputType == ElInputType.TextArea
            ? new Rectangle((int)bounds.X + ScaleDip(6), (int)bounds.Bottom - height - ScaleDip(4), (int)bounds.Width - ScaleDip(12), height)
            : new Rectangle((int)bounds.X, (int)bounds.Bottom + ScaleDip(2), (int)bounds.Width, height);
        ElPainter.DrawText(
            g,
            text,
            rect,
            font,
            disabled ? theme.Color("DisabledText") : theme.Color("TextPlaceholder"),
            TextFormatFlags.Right | TextFormatFlags.SingleLine);
    }

    private void ApplyTokenMetrics()
    {
        if (IsDisposed)
        {
            return;
        }

        var theme = Theme;
        var height = ScaleDip((float)theme.ControlHeight(EffectiveSize));
        if (_inputType != ElInputType.TextArea && Height != height)
        {
            Height = height;
        }

        var editorFont = _editorFontTracker.Get(theme, (float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        _textBox.Font = editorFont;
        _textBox.MaxLength = _maxLength;
        ApplyInputType();
        LayoutEditor();
    }

    private void ApplyInputType()
    {
        _textBox.UseSystemPasswordChar = _inputType == ElInputType.Password && !_passwordVisible;
        _textBox.Multiline = _inputType == ElInputType.TextArea;
        _textBox.ScrollBars = _inputType == ElInputType.TextArea && !Autosize ? ScrollBars.Vertical : ScrollBars.None;
        _textBox.AcceptsTab = _inputType == ElInputType.TextArea;
        // 切换类型会改变 Multiline，占位机制随之变化（net48 单行 cue banner / 多行自绘），需重新挂载。
        ElTextBoxHelper.SetPlaceholder(_textBox, _placeholder);
    }

    private void LayoutEditor()
    {
        if (_textBox is null || _textBox.IsDisposed)
        {
            return;
        }

        var theme = Theme;
        var padding = theme.InputPadding(EffectiveSize);
        var left = ScaleDip((float)padding.Left) + (string.IsNullOrEmpty(PrefixIcon) ? 0 : ScaleDip(20));
        var top = _inputType == ElInputType.TextArea ? ScaleDip(6) : 0;
        var right = ScaleDip((float)padding.Right);
        if (Clearable && !string.IsNullOrEmpty(Text))
        {
            right += ScaleDip(22);
        }

        if (!string.IsNullOrEmpty(SuffixIcon))
        {
            right += ScaleDip(20);
        }

        if (ShowPassword && _inputType == ElInputType.Password)
        {
            right += ScaleDip(22);
        }

        if (_inputType == ElInputType.TextArea)
        {
            EnsureTextAreaHeight();
        }

        var height = _inputType == ElInputType.TextArea ? Math.Max(0, Height - ScaleDip(12)) : Height;
        var editorHeight = _inputType == ElInputType.TextArea ? height : Math.Max(1, _textBox.PreferredHeight);
        var y = _inputType == ElInputType.TextArea ? top : Math.Max(0, (Height - editorHeight) / 2);
        _textBox.Bounds = new Rectangle(left, y, Math.Max(0, Width - left - right), editorHeight);
    }

    private void EnsureTextAreaHeight()
    {
        if (!Autosize || !IsHandleCreated)
        {
            return;
        }

        var lineHeight = Math.Max(1, _textBox.Font.Height);
        var lines = _textBox.GetLineFromCharIndex(_textBox.TextLength) + 1;
        var visible = Math.Max(Rows, lines);
        if (MaxLines > 0)
        {
            visible = Math.Min(visible, MaxLines);
        }

        var target = ScaleDip(12) + visible * lineHeight;
        if (Height != target)
        {
            Height = target;
        }
    }

    private void ApplyFormatting()
    {
        if (_suppressFormatting || Formatter is null)
        {
            _lastRawText = _textBox.Text;
            return;
        }

        _suppressFormatting = true;
        try
        {
            var caret = _textBox.SelectionStart;
            var formatted = Formatter(_textBox.Text);
            if (formatted != _textBox.Text)
            {
                _textBox.Text = formatted;
                _textBox.SelectionStart = Math.Min(caret, formatted.Length);
            }

            _lastRawText = Parser?.Invoke(formatted) ?? formatted;
        }
        finally
        {
            _suppressFormatting = false;
        }
    }

    private void UpdateWordLimitText()
    {
        if (!IsDisposed)
        {
            Invalidate();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _editorFontTracker.Dispose();
        }

        base.Dispose(disposing);
    }
}
