using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 原生自绘链接，对应 Element Plus 的 <c>el-link</c>。
/// 支持类型、下划线、禁用态与键盘触发（Space / Enter）。
/// </summary>
public class ElLink : ElControlBase
{
    private ElLinkType _type = ElLinkType.Default;
    private bool _underline;
    private string? _href;
    private string? _target;
    private bool _pressedInside;

    /// <summary>初始化链接。</summary>
    public ElLink()
    {
        TabStop = false;
        Size = new Size(64, 22);
        AccessibleRole = AccessibleRole.Link;
    }

    /// <summary>链接类型，默认 <see cref="ElLinkType.Default"/>。</summary>
    [DefaultValue(ElLinkType.Default)]
    public ElLinkType Type
    {
        get => _type;
        set
        {
            _type = value;
            Invalidate();
        }
    }

    /// <summary>是否始终显示下划线（悬停时始终显示），默认 false。</summary>
    [DefaultValue(false)]
    public bool Underline
    {
        get => _underline;
        set
        {
            _underline = value;
            Invalidate();
        }
    }

    /// <summary>链接地址（仅作信息展示，不会自动打开浏览器），默认 null。</summary>
    [DefaultValue(null)]
    public string? Href
    {
        get => _href;
        set => _href = value;
    }

    /// <summary>
    /// 链接打开目标（如 <c>_blank</c>），默认 null；仅随 <see cref="RequestNavigate"/> 交给宿主处理，
    /// 控件本身不负责打开地址。
    /// </summary>
    [DefaultValue(null)]
    public string? Target
    {
        get => _target;
        set => _target = value;
    }

    /// <summary>
    /// 点击链接（且 <see cref="Href"/> 非空）时触发，对齐 WPF ElLink.RequestNavigate；
    /// 由宿主决定如何打开地址，库内不调用浏览器 / 进程 API。
    /// </summary>
    public event EventHandler? RequestNavigate;

    /// <summary>程序化触发一次点击（等同用户点击）。</summary>
    public void PerformClick()
    {
        if (Enabled)
        {
            OnClick(EventArgs.Empty);
            RaiseRequestNavigate();
        }
    }

    private string? _icon;

    /// <summary>
    /// 文字前的图标字符，默认 null；非空时在文本左侧绘制，文本整体右移
    /// （对应 Element Plus 的 <c>icon</c>）。
    /// </summary>
    [DefaultValue(null)]
    public string? Icon
    {
        get => _icon;
        set
        {
            var normalized = string.IsNullOrEmpty(value) ? null : value;
            if (string.Equals(_icon, normalized, StringComparison.Ordinal))
            {
                return;
            }

            _icon = normalized;
            Invalidate();
        }
    }

    private void RaiseRequestNavigate()
    {
        if (!string.IsNullOrWhiteSpace(_href))
        {
            RequestNavigate?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        Cursor = Enabled ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        Cursor = Enabled ? Cursors.Hand : Cursors.Default;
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
            OnClick(EventArgs.Empty);
            RaiseRequestNavigate();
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

    protected override bool IsInputKey(Keys keyData) => base.IsInputKey(keyData);

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var color = !Enabled
            ? theme.Color("TextDisabled")
            : Type == ElLinkType.Default
                ? theme.Color("TextRegular")
                : theme.Color(Type.ToString());
        if (IsPressed && Enabled)
        {
            color = Type == ElLinkType.Default ? theme.Color("TextPrimary") : theme.Color(Type + "Dark2");
        }

        using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        var flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;

        var textBounds = bounds;
        if (!string.IsNullOrEmpty(_icon))
        {
            // 图标固定占一行的宽度，文本整体右移，下划线也随之对齐文本。
            var iconWidth = ScaleF(18f);
            var iconRect = new RectangleF(bounds.X, bounds.Y, iconWidth, bounds.Height);
            ElPainter.DrawText(g, _icon, Rectangle.Round(iconRect), font, color, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            textBounds = new RectangleF(bounds.X + iconWidth, bounds.Y, Math.Max(0, bounds.Width - iconWidth), bounds.Height);
        }

        ElPainter.DrawText(g, Text, Rectangle.Round(textBounds), font, color, flags);

        if ((Underline || IsHover) && !string.IsNullOrEmpty(Text))
        {
            var width = Math.Min(textBounds.Width, TextRenderer.MeasureText(g, Text, font).Width);
            var underlineColor = color;
            using var pen = new Pen(underlineColor, ScaleF(1f));
            var y = bounds.Y + bounds.Height - ScaleF(3f);
            g.DrawLine(pen, textBounds.X, y, textBounds.X + width, y);
        }

        if (Focused && ShowFocusCues && Enabled)
        {
            var inner = RectangleF.Inflate(bounds, -1, -1);
            ElPainter.DrawFocusRing(g, inner, ScaleF(2f), theme.Color("Primary"), ScaleF(1.5f));
        }
    }
}
