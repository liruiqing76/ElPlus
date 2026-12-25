using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 标签输入框，对应 Element Plus 的 <c>el-input-tag</c>。
/// 内部使用原生 <see cref="TextBox"/>：Enter 确认新增标签，空输入时 Backspace 删除最后一个标签，点击标签上的 × 删除。
/// </summary>
public class ElInputTag : ElControlBase, IElWinFormControl
{
    private readonly List<string> _tags = new();
    private readonly TextBox _textBox;
    private Font? _editorFont;
    private string _placeholder = string.Empty;
    private bool _invalid;
    private readonly List<RectangleF> _tagRects = new();
    private readonly List<RectangleF> _closeRects = new();
    private bool _initialCaptured;
    private string[] _initialTags = Array.Empty<string>();
    private bool _closable = true;
    private string _delimiter = ",";
    private int _maxCount;

    /// <summary>初始化标签输入框。</summary>
    public ElInputTag()
    {
        Size = new Size(260, 32);
        AccessibleRole = AccessibleRole.Text;
        _textBox = new TextBox
        {
            BorderStyle = BorderStyle.None,
            AutoSize = false,
            TabStop = true,
        };
        _textBox.KeyDown += OnEditorKeyDown;
        _textBox.GotFocus += (_, _) => Invalidate();
        _textBox.LostFocus += (_, _) =>
        {
            AddPendingText();
            Invalidate();
        };
        _textBox.TextChanged += (_, _) =>
        {
            if (!string.IsNullOrEmpty(_delimiter) && _textBox.Text.EndsWith(_delimiter, StringComparison.Ordinal))
            {
                var pending = _textBox.Text[..^_delimiter.Length];
                _textBox.Text = string.Empty;
                AddTag(pending);
            }

            LayoutEditor();
            Invalidate();
        };
        Controls.Add(_textBox);
    }

    /// <summary>已确认标签列表（只读视图）。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<string> Tags => _tags;

    /// <summary>占位文本，默认空字符串。</summary>
    [DefaultValue("")]
    public string Placeholder
    {
        get => _placeholder;
        set
        {
            _placeholder = value ?? string.Empty;
            _textBox.PlaceholderText = _placeholder;
        }
    }

    /// <summary>是否显示校验错误边框，默认 false。</summary>
    [DefaultValue(false)]
    public bool IsInvalid
    {
        get => _invalid;
        set
        {
            _invalid = value;
            Invalidate();
        }
    }

    /// <summary>标签是否显示关闭按钮，默认 true；对齐 WPF ElInputTag.Closable。</summary>
    [DefaultValue(true)]
    public bool Closable
    {
        get => _closable;
        set
        {
            _closable = value;
            Invalidate();
        }
    }

    /// <summary>分隔符字符串，默认逗号「,」；输入分隔符或回车均会生成标签；对齐 WPF ElInputTag.Delimiter。</summary>
    [DefaultValue(",")]
    public string Delimiter
    {
        get => _delimiter;
        set => _delimiter = value ?? string.Empty;
    }

    /// <summary>最多标签数；0 表示不限制，默认 0；对齐 WPF ElInputTag.MaxCount。</summary>
    [DefaultValue(0)]
    public int MaxCount
    {
        get => _maxCount;
        set => _maxCount = value < 0 ? throw new ArgumentOutOfRangeException(nameof(value), "最多标签数不能为负数。") : value;
    }

    /// <summary>标签集合变化时触发。</summary>
    public event EventHandler? ValueChanged;

    /// <summary>添加一个标签后触发；对齐 WPF ElInputTag.TagAdded。</summary>
    public event EventHandler<ElTagChangedEventArgs>? TagAdded;

    /// <summary>移除一个标签后触发；对齐 WPF ElInputTag.TagRemoved。</summary>
    public event EventHandler<ElTagChangedEventArgs>? TagRemoved;

    /// <summary>内部原生文本编辑器（供测试与集成使用）。</summary>
    internal TextBox Editor => _textBox;

    /// <summary>添加一个标签；空白文本忽略，重复项忽略。</summary>
    /// <param name="tag">标签文本。</param>
    public void AddTag(string tag)
    {
        var value = tag?.Trim() ?? string.Empty;
        if (value.Length == 0 || _tags.Contains(value) || (_maxCount > 0 && _tags.Count >= _maxCount))
        {
            return;
        }

        _tags.Add(value);
        LayoutEditor();
        Invalidate();
        ValueChanged?.Invoke(this, EventArgs.Empty);
        TagAdded?.Invoke(this, new ElTagChangedEventArgs(value, _tags.Count - 1));
    }

    /// <summary>移除指定标签。</summary>
    /// <param name="tag">标签文本。</param>
    /// <returns>是否移除成功。</returns>
    public bool RemoveTag(string tag)
    {
        var index = _tags.IndexOf(tag);
        if (index < 0)
        {
            return false;
        }

        if (!_tags.Remove(tag))
        {
            return false;
        }

        LayoutEditor();
        Invalidate();
        ValueChanged?.Invoke(this, EventArgs.Empty);
        TagRemoved?.Invoke(this, new ElTagChangedEventArgs(tag, index));
        return true;
    }

    /// <summary>清空全部标签。</summary>
    public void ClearTags()
    {
        if (_tags.Count == 0)
        {
            return;
        }

        _tags.Clear();
        LayoutEditor();
        Invalidate();
        ValueChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>按下标移除标签，对齐 WPF ElInputTag.RemoveAt。</summary>
    /// <param name="index">标签下标。</param>
    /// <returns>下标合法并移除返回 true；越界返回 false。</returns>
    public bool RemoveAt(int index)
    {
        if (index < 0 || index >= _tags.Count)
        {
            return false;
        }

        var value = _tags[index];
        _tags.RemoveAt(index);
        LayoutEditor();
        Invalidate();
        ValueChanged?.Invoke(this, EventArgs.Empty);
        TagRemoved?.Invoke(this, new ElTagChangedEventArgs(value, index));
        return true;
    }

    object? IElWinFormControl.GetFormValue()
    {
        CaptureInitial();
        return _tags.ToArray();
    }

    void IElWinFormControl.ResetFormValue()
    {
        CaptureInitial();
        _tags.Clear();
        _tags.AddRange(_initialTags);
        LayoutEditor();
        Invalidate();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        CaptureInitial();
        ApplyTokenMetrics();
    }

    protected override void OnControlSizeChanged() => ApplyTokenMetrics();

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

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        _textBox.Focus();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!Enabled || e.Button != MouseButtons.Left)
        {
            return;
        }

        for (var i = 0; i < _closeRects.Count && i < _tags.Count; i++)
        {
            if (!_closeRects[i].IsEmpty && _closeRects[i].Contains(e.Location))
            {
                RemoveTag(_tags[i]);
                return;
            }
        }
    }

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
        var disabled = !Enabled;
        var focused = _textBox.Focused || Focused;
        var background = disabled ? theme.Color("DisabledBg") : theme.Color("BgBase");
        var borderColor = disabled
            ? theme.Color("DisabledBorder")
            : IsInvalid
                ? theme.Color("Danger")
                : focused ? theme.Color("Primary") : IsHover ? theme.Color("BorderLight") : theme.Color("Border");
        ElPainter.FillRounded(g, bounds, radius, background);
        ElPainter.DrawRounded(g, bounds, radius, borderColor, focused ? ScaleF(1.5f) : 1f);

        _tagRects.Clear();
        _closeRects.Clear();
        var padX = ScaleDip(6);
        var gap = ScaleDip(4);
        var x = bounds.X + padX;
        var tagHeight = ScaleF(22);
        var tagY = bounds.Y + (bounds.Height - tagHeight) / 2f;
        using var tagFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        using var closeFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);

        foreach (var tag in _tags)
        {
            var textWidth = TextRenderer.MeasureText(g, tag, tagFont).Width;
            var closeSize = ScaleF(14);
            var tagWidth = textWidth + (_closable ? closeSize : 0) + ScaleDip(14);
            if (x + tagWidth > bounds.Right - padX)
            {
                break;
            }

            var tagRect = new RectangleF(x, tagY, tagWidth, tagHeight);
            _tagRects.Add(tagRect);
            var closeRect = _closable
                ? new RectangleF(tagRect.Right - closeSize - ScaleDip(3), tagY + (tagHeight - closeSize) / 2f, closeSize, closeSize)
                : RectangleF.Empty;
            _closeRects.Add(closeRect);
            ElPainter.FillRounded(g, tagRect, ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusSmall)), theme.Color("Fill"));
            ElPainter.DrawText(
                g,
                tag,
                new Rectangle((int)(tagRect.X + ScaleDip(6)), (int)tagRect.Y, textWidth, (int)tagHeight),
                tagFont,
                theme.Color("TextRegular"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            if (_closable)
            {
                ElPainter.DrawText(
                    g,
                    "×",
                    Rectangle.Round(closeRect),
                    closeFont,
                    theme.Color("TextSecondary"),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }
            x += tagWidth + gap;
        }

        _textBox.ForeColor = disabled ? theme.Color("DisabledText") : theme.Color("TextRegular");
        _textBox.BackColor = background;
        var editorLeft = _tags.Count == 0 ? ScaleDip(10) : Math.Min(x, (int)bounds.Right);
        if (_textBox.Left != editorLeft)
        {
            LayoutEditor();
        }
    }

    private void OnEditorKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            AddPendingText();
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
        else if (e.KeyCode == Keys.Back && _textBox.Text.Length == 0 && _tags.Count > 0)
        {
            RemoveTag(_tags[^1]);
            e.Handled = true;
        }
    }

    private void AddPendingText()
    {
        var text = _textBox.Text.Trim();
        if (text.Length == 0)
        {
            return;
        }

        _textBox.Text = string.Empty;
        AddTag(text);
    }

    private void ApplyTokenMetrics()
    {
        if (IsDisposed)
        {
            return;
        }

        var theme = Theme;
        var height = ScaleDip((float)theme.ControlHeight(EffectiveSize));
        if (Height != height)
        {
            Height = height;
        }

        var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        _textBox.Font = font;
        _editorFont?.Dispose();
        _editorFont = font;
        _textBox.PlaceholderText = _placeholder;
        LayoutEditor();
    }

    private void LayoutEditor()
    {
        if (_textBox is null || _textBox.IsDisposed)
        {
            return;
        }

        var theme = Theme;
        var padX = ScaleDip(8);
        var left = padX;
        if (_tags.Count > 0)
        {
            using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
            var width = 0;
            foreach (var tag in _tags)
            {
                width += TextRenderer.MeasureText(tag, font).Width + ScaleDip(14 + 14 + 4);
            }

            left = Math.Min(Width - ScaleDip(24), padX + width);
        }

        var editorHeight = Math.Max(1, _textBox.PreferredHeight);
        var y = Math.Max(0, (Height - editorHeight) / 2);
        var widthAvail = Math.Max(0, Width - left - padX);
        _textBox.Bounds = new Rectangle(left, y, widthAvail, editorHeight);
    }

    private void CaptureInitial()
    {
        if (_initialCaptured)
        {
            return;
        }

        _initialCaptured = true;
        _initialTags = _tags.ToArray();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _editorFont?.Dispose();
            _editorFont = null;
        }

        base.Dispose(disposing);
    }
}
