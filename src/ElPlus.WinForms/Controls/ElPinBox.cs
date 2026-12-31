using System.ComponentModel;
using System.Drawing;
using System.Text;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms PIN / 验证码分格输入框，对应 WPF <c>ElPinBox</c>。
/// 仅接受数字字符，<see cref="Value"/> 自动去非数字并截断到 <see cref="Length"/>；
/// 支持键盘数字输入、退格 / 删除、左右 / Home / End 移动活动格与 <see cref="InputText"/> 多字符输入；
/// 输入满位触发 <see cref="Completed"/>。
/// </summary>
public class ElPinBox : ElControlBase
{
    private int _length = 6;
    private string _value = string.Empty;
    private bool _mask;
    private int _activeIndex;

    /// <summary>初始化 PIN 分格输入框（默认 6 位、空值）。</summary>
    public ElPinBox()
    {
        Size = new Size(260, 32);
        AccessibleRole = AccessibleRole.Text;
    }

    /// <summary>分格数量（1–12），默认 6。</summary>
    [DefaultValue(6)]
    public int Length
    {
        get => _length;
        set
        {
            var normalized = ElMath.Clamp(value, 1, 12);
            if (_length == normalized)
            {
                return;
            }

            _length = normalized;
            if (_value.Length > _length)
            {
                SetValueInternal(_value[.._length], keepActive: false);
            }

            ActiveIndex = Math.Min(ActiveIndex, _length - 1);
            Invalidate();
        }
    }

    /// <summary>当前输入值（仅数字，长度不超过 <see cref="Length"/>），默认空字符串。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Value
    {
        get => _value;
        set => SetValueInternal(Sanitize(value), keepActive: false);
    }

    /// <summary>是否以圆点掩码显示已输入字符，默认 false。</summary>
    [DefaultValue(false)]
    public bool Mask
    {
        get => _mask;
        set
        {
            if (_mask == value)
            {
                return;
            }

            _mask = value;
            Invalidate();
        }
    }

    private int ActiveIndex
    {
        get => _activeIndex;
        set
        {
            var clamped = ElMath.Clamp(value, 0, _length - 1);
            if (_activeIndex != clamped)
            {
                _activeIndex = clamped;
                Invalidate();
            }
        }
    }

    /// <summary>输入值发生变化时触发。</summary>
    public event EventHandler? ValueChanged;

    /// <summary>输入值达到 <see cref="Length"/> 位时触发（仅在长度首次达到满位时触发一次）。</summary>
    public event EventHandler? Completed;

    /// <summary>
    /// 输入一段文本（仅保留数字字符，非数字忽略）；从当前活动格开始覆盖或追加，
    /// 达到 <see cref="Length"/> 位后停止并触发 <see cref="Completed"/>。
    /// </summary>
    /// <param name="text">待输入的文本；为 null、空字符串或不含数字时不做任何修改。</param>
    public void InputText(string? text)
    {
        if (!Enabled || string.IsNullOrEmpty(text))
        {
            return;
        }

        var input = text!;
        var digits = new StringBuilder(input.Length);
        foreach (var ch in input)
        {
            if (char.IsDigit(ch))
            {
                digits.Append(ch);
            }
        }

        if (digits.Length == 0)
        {
            return;
        }

        var chars = new List<char>(_value);
        var position = Math.Min(_activeIndex, chars.Count);
        foreach (var ch in digits.ToString())
        {
            if (position >= _length)
            {
                break;
            }

            if (position < chars.Count)
            {
                chars[position] = ch;
            }
            else
            {
                chars.Add(ch);
            }

            position++;
        }

        SetValueInternal(new string(chars.ToArray()), keepActive: true);
        ActiveIndex = Math.Min(position, _length - 1);
        Invalidate();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyTokenHeight();
    }

    protected override void OnControlSizeChanged()
    {
        base.OnControlSizeChanged();
        ApplyTokenHeight();
    }

    protected override void OnThemeChanged()
    {
        base.OnThemeChanged();
        ApplyTokenHeight();
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        if (Enabled && char.IsDigit(e.KeyChar))
        {
            InputText(e.KeyChar.ToString());
            e.Handled = true;
            return;
        }

        base.OnKeyPress(e);
    }

    /// <summary>
    /// 从系统剪贴板读取文本并按 <see cref="InputText"/> 规则输入（仅保留数字字符）。
    /// 供 Ctrl+V 快捷键与内部测试调用。
    /// </summary>
    internal bool PasteFromClipboard()
    {
        if (!Enabled)
        {
            return false;
        }

        string text;
        try
        {
            if (!System.Windows.Forms.Clipboard.ContainsText())
            {
                return false;
            }

            text = System.Windows.Forms.Clipboard.GetText();
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            return false;
        }

        if (string.IsNullOrEmpty(text))
        {
            return false;
        }

        var before = _value;
        InputText(text);
        return !string.Equals(before, _value, StringComparison.Ordinal);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (!Enabled)
        {
            base.OnKeyDown(e);
            return;
        }

        if (e.Control && e.KeyCode == Keys.V && PasteFromClipboard())
        {
            e.Handled = true;
            return;
        }

        switch (e.KeyCode)
        {
            case Keys.Back:
                Backspace();
                e.Handled = true;
                break;
            case Keys.Delete:
                DeleteAtActive();
                e.Handled = true;
                break;
            case Keys.Left:
                ActiveIndex--;
                e.Handled = true;
                break;
            case Keys.Right:
                ActiveIndex++;
                e.Handled = true;
                break;
            case Keys.Home:
                ActiveIndex = 0;
                e.Handled = true;
                break;
            case Keys.End:
                ActiveIndex = Math.Min(_value.Length, _length - 1);
                e.Handled = true;
                break;
            default:
                base.OnKeyDown(e);
                break;
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || !Enabled)
        {
            return;
        }

        var theme = Theme;
        var cellHeight = Math.Max(1f, Height - 2f);
        var gap = ScaleF((float)theme.Scalar(ElTokenKeys.SpacingXs));
        var cellWidth = cellHeight + gap;
        var index = (int)Math.Floor(e.X / (cellWidth + gap));
        ActiveIndex = ElMath.Clamp(index, 0, _length - 1);
    }

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var disabled = !Enabled;
        var cellHeight = Math.Max(1f, bounds.Height - 2f);
        var gap = ScaleF((float)theme.Scalar(ElTokenKeys.SpacingXs));
        var cellWidth = cellHeight + gap;
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
        var focused = Focused && !disabled;
        var borderWidth = ScaleF(1f);

        var fontSize = EffectiveSize switch
        {
            ElSize.Small => theme.Scalar(ElTokenKeys.FontSizeMedium),
            ElSize.Large => theme.Scalar(ElTokenKeys.FontSizeExtraLarge),
            _ => theme.Scalar(ElTokenKeys.FontSizeLarge),
        };
        var font = theme.GetFont((float)fontSize, FontStyle.Regular, DpiScale);

        for (var i = 0; i < _length; i++)
        {
            var rect = new RectangleF(bounds.X + i * (cellWidth + gap), bounds.Y + 1f, cellWidth, cellHeight);
            var filled = i < _value.Length;
            var active = i == ActiveIndex;
            var background = disabled ? theme.Color("DisabledBg") : theme.Color("BgBase");
            var border = disabled
                ? theme.Color("DisabledBorder")
                : active
                    ? theme.Color("Primary")
                    : filled ? theme.Color("PrimaryLight5") : theme.Color("Border");
            var foreground = disabled ? theme.Color("DisabledText") : theme.Color("TextPrimary");
            ElPainter.FillRounded(g, rect, radius, background);
            if (active && focused)
            {
                ElPainter.DrawRounded(g, rect, radius, border, borderWidth * 2f);
            }
            else
            {
                ElPainter.DrawRounded(g, rect, radius, border, borderWidth);
            }

            if (filled)
            {
                var display = _mask ? "●" : _value[i].ToString();
                ElPainter.DrawText(
                    g,
                    display,
                    Rectangle.Round(rect),
                    font,
                    foreground,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }
        }
    }

    private string Sanitize(string? raw)
    {
        var text = raw ?? string.Empty;
        var builder = new StringBuilder(Math.Min(text.Length, _length));
        foreach (var ch in text)
        {
            if (char.IsDigit(ch))
            {
                builder.Append(ch);
                if (builder.Length >= _length)
                {
                    break;
                }
            }
        }

        return builder.ToString();
    }

    private void SetValueInternal(string next, bool keepActive)
    {
        if (string.Equals(_value, next, StringComparison.Ordinal))
        {
            if (!keepActive)
            {
                ActiveIndex = Math.Min(_value.Length, _length - 1);
            }

            return;
        }

        var previous = _value;
        _value = next;
        if (!keepActive)
        {
            ActiveIndex = Math.Min(_value.Length, _length - 1);
        }

        Invalidate();
        ValueChanged?.Invoke(this, EventArgs.Empty);
        if (_value.Length == _length && previous.Length != _length)
        {
            Completed?.Invoke(this, EventArgs.Empty);
        }
    }

    private void Backspace()
    {
        if (_value.Length == 0)
        {
            return;
        }

        var index = Math.Min(_activeIndex, _value.Length - 1);
        SetValueInternal(_value.Remove(index, 1), keepActive: true);
        ActiveIndex = ElMath.Clamp(index, 0, _length - 1);
    }

    private void DeleteAtActive()
    {
        if (_value.Length == 0)
        {
            return;
        }

        var index = Math.Min(_activeIndex, _value.Length - 1);
        SetValueInternal(_value.Remove(index, 1), keepActive: true);
        ActiveIndex = ElMath.Clamp(index, 0, _length - 1);
    }

    private void ApplyTokenHeight()
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        var pixels = ScaleDip((float)Theme.ControlHeight(EffectiveSize));
        if (Height != pixels)
        {
            Height = pixels;
        }
    }
}
