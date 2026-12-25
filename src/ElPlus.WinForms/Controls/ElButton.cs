using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 原生自绘按钮，对应 Element Plus 的 <c>el-button</c>。
/// 支持 Default / Primary / Success / Warning / Info / Danger 类型、三档尺寸、悬停 / 按下 / 禁用 / 焦点态，
/// 以及 <c>plain</c> / <c>round</c> / <c>circle</c> / <c>text</c> / <c>loading</c> / <c>icon</c> 语义。
/// </summary>
public class ElButton : ElControlBase
{
    private bool _pressedInside;
    private ElButtonType _type = ElButtonType.Default;
    private bool _plain;
    private bool _round;
    private bool _circle;
    private bool _text;
    private bool _loading;
    private Image? _icon;
    private bool _autoInsertSpace = true;

    /// <summary>初始化默认按钮。</summary>
    public ElButton()
    {
        Size = new Size(96, 32);
        AccessibleRole = AccessibleRole.PushButton;
    }

    /// <summary>按钮类型，默认 <see cref="ElButtonType.Default"/>。</summary>
    [DefaultValue(ElButtonType.Default)]
    public ElButtonType Type
    {
        get => _type;
        set
        {
            _type = value;
            Invalidate();
        }
    }

    /// <summary>
    /// 是否朴素按钮（浅色底 + 同色描边 + 同色文字），默认 false。
    /// 对齐 Element Plus <c>plain</c> 属性；与 <see cref="Type"/> 组合生效。
    /// </summary>
    [DefaultValue(false)]
    public bool Plain
    {
        get => _plain;
        set
        {
            _plain = value;
            Invalidate();
        }
    }

    /// <summary>是否圆角按钮（胶囊形，圆角取 <c>ElCornerRadiusRound</c> 令牌），默认 false。</summary>
    [DefaultValue(false)]
    public bool Round
    {
        get => _round;
        set
        {
            _round = value;
            Invalidate();
        }
    }

    /// <summary>是否圆形按钮（圆角取宽高较小值的一半），默认 false。</summary>
    [DefaultValue(false)]
    public bool Circle
    {
        get => _circle;
        set
        {
            _circle = value;
            Invalidate();
        }
    }

    /// <summary>
    /// 是否文字按钮（无底色与边框，悬停时显示浅色底），默认 false。
    /// 对齐 Element Plus 的 <c>text</c> 属性；优先级高于 <see cref="Plain"/>。
    /// 说明：WinForms 的 <see cref="Control.Text"/> 已被基类占用为按钮文字（string），
    /// 因此该布尔语义改名为 <c>TextButton</c>，避免隐藏基类成员导致 <c>Text = "确定"</c> 赋值失效。
    /// </summary>
    [DefaultValue(false)]
    public bool TextButton
    {
        get => _text;
        set
        {
            _text = value;
            Invalidate();
        }
    }

    /// <summary>
    /// 是否处于加载中，默认 false。为 true 时忽略用户点击与 <see cref="PerformClick"/>，
    /// 并在文字前绘制旋转指示器；对齐 Element Plus <c>loading</c> 属性。
    /// </summary>
    [DefaultValue(false)]
    public bool Loading
    {
        get => _loading;
        set
        {
            _loading = value;
            Invalidate();
        }
    }

    /// <summary>
    /// 按钮前置图标，默认 null。对齐 Element Plus <c>icon</c> 属性；
    /// WPF 侧使用 <c>Geometry</c>，WinForms 侧用 <see cref="Image"/> 承载图标资源。
    /// </summary>
    [DefaultValue(null)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Image? Icon
    {
        get => _icon;
        set
        {
            if (ReferenceEquals(_icon, value))
            {
                return;
            }

            _icon = value;
            Invalidate();
        }
    }

    /// <summary>
    /// 是否在「两个汉字」按钮文字之间自动插入空格，默认 true。
    /// 对齐 Element Plus <c>auto-insert-space</c>；实际渲染文本见 <see cref="DisplayContent"/>。
    /// </summary>
    [DefaultValue(true)]
    public bool AutoInsertSpace
    {
        get => _autoInsertSpace;
        set
        {
            if (_autoInsertSpace == value)
            {
                return;
            }

            _autoInsertSpace = value;
            Invalidate();
        }
    }

    /// <summary>
    /// 实际用于渲染的按钮文本：当 <see cref="AutoInsertSpace"/> 为 true 且文字恰为两个汉字时，
    /// 两字之间插入一个空格（Element Plus 的视觉对齐规则）；其余情况等同 <see cref="Control.Text"/>。
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string DisplayContent
    {
        get
        {
            var text = Text;
            if (_autoInsertSpace && text.Length == 2 && IsCjk(text[0]) && IsCjk(text[1]))
            {
                return string.Concat(text[0], " ", text[1]);
            }

            return text;
        }
    }

    /// <summary>程序化触发一次点击（等同用户点击）；<see cref="Loading"/> 为 true 时不触发。</summary>
    public void PerformClick()
    {
        if (Enabled && !_loading)
        {
            OnClick(EventArgs.Empty);
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyTokenHeight();
    }

    protected override void OnControlSizeChanged()
    {
        ApplyTokenHeight();
    }

    protected override void OnThemeChanged()
    {
        ApplyTokenHeight();
        base.OnThemeChanged();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        _pressedInside = e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location);
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        var click = _pressedInside && e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location);
        _pressedInside = false;
        base.OnMouseUp(e);
        if (click)
        {
            PerformClick();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Space or Keys.Enter)
        {
            PerformClick();
            e.Handled = true;
        }
    }

    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Space or Keys.Enter || base.IsInputKey(keyData);

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var radius = ResolveRadius(theme, bounds);
        var disabled = !Enabled || _loading;
        Color background;
        Color border;
        Color foreground;

        if (disabled)
        {
            background = theme.Color("DisabledBg");
            border = theme.Color("DisabledBorder");
            foreground = theme.Color("DisabledText");
        }
        else if (_text)
        {
            // 文字按钮：常态无底无框，悬停 / 按下给浅色底。
            background = IsPressed ? theme.Color("Fill") : IsHover ? theme.Color("FillLight") : theme.Color("BgBase");
            border = IsPressed || IsHover ? theme.Color("FillLight") : background;
            foreground = Type == ElButtonType.Default ? theme.Color("TextRegular") : theme.Color(Type.ToString());
        }
        else if (_plain)
        {
            // 朴素按钮：浅底 + 同色描边 + 同色文字。
            var token = Type == ElButtonType.Default ? "Primary" : Type.ToString();
            background = IsPressed ? theme.Color(token + "Light7") : IsHover ? theme.Color(token + "Light5") : theme.Color(token + "Light9");
            border = IsHover || IsPressed ? theme.Color(token + "Light5") : theme.Color(token + "Light5");
            foreground = theme.Color(token);
        }
        else if (Type == ElButtonType.Default)
        {
            background = IsPressed ? theme.Color("Fill") : IsHover ? theme.Color("FillLight") : theme.Color("BgBase");
            border = IsHover || IsPressed ? theme.Color("PrimaryLight5") : theme.Color("Border");
            foreground = IsHover || IsPressed ? theme.Color("Primary") : theme.Color("TextRegular");
        }
        else
        {
            var token = Type.ToString();
            background = IsPressed ? theme.Color(token + "Dark2") : IsHover ? theme.Color(token + "Light3") : theme.Color(token);
            border = background;
            foreground = theme.Color("White");
        }

        ElPainter.FillRounded(g, bounds, radius, background);
        ElPainter.DrawRounded(g, bounds, radius, border, 1f);

        using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        DrawContent(g, theme, bounds, font, foreground, disabled);

        if (Focused && ShowFocusCues && Enabled)
        {
            var ring = new RectangleF(bounds.X + 2, bounds.Y + 2, Math.Max(0, bounds.Width - 4), Math.Max(0, bounds.Height - 4));
            ElPainter.DrawFocusRing(g, ring, Math.Max(0, radius - 2), theme.Color("Primary"), ScaleF(1.5f));
        }
    }

    private void DrawContent(Graphics g, ElWinTheme theme, RectangleF bounds, Font font, Color foreground, bool disabled)
    {
        var gap = ScaleF(6f);
        var iconSize = _icon is null ? 0f : ScaleF(16f);
        var spinnerSize = _loading ? ScaleF(14f) : 0f;
        var leading = (iconSize > 0 ? iconSize + gap : 0f) + (spinnerSize > 0 ? spinnerSize + gap : 0f);
        var text = DisplayContent;
        var textSize = ElPainter.MeasureText(text, font);
        var totalWidth = leading + textSize.Width;
        var startX = bounds.X + Math.Max(0f, (bounds.Width - totalWidth) / 2f);
        var centerY = bounds.Y + bounds.Height / 2f;

        var cursor = startX;
        if (_icon is not null)
        {
            var iconRect = new RectangleF(cursor, centerY - iconSize / 2f, iconSize, iconSize);
            g.DrawImage(_icon, iconRect);
            cursor += iconSize + gap;
        }

        if (_loading)
        {
            var spinnerRect = new RectangleF(cursor, centerY - spinnerSize / 2f, spinnerSize, spinnerSize);
            var color = disabled ? theme.Color("DisabledText") : foreground;
            using var pen = new Pen(color, Math.Max(1f, ScaleF(2f)));
            g.DrawArc(pen, spinnerRect, 45f, 270f);
            cursor += spinnerSize + gap;
        }

        var textRect = new RectangleF(cursor, bounds.Y, Math.Max(0f, bounds.Right - cursor), bounds.Height);
        ElPainter.DrawText(
            g,
            text,
            Rectangle.Round(textRect),
            font,
            foreground,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
    }

    private float ResolveRadius(ElWinTheme theme, RectangleF bounds)
    {
        if (_circle)
        {
            return Math.Min(bounds.Width, bounds.Height) / 2f;
        }

        return _round
            ? ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusRound))
            : ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
    }

    private static bool IsCjk(char c) => c >= 0x4E00 && c <= 0x9FFF;

    private void ApplyTokenHeight()
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        Height = ScaleDip((float)Theme.ControlHeight(EffectiveSize));
    }
}
