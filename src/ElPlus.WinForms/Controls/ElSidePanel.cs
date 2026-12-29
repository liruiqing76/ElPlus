using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>侧栏面板容器。</summary>
public class ElSidePanel : ElControlBase
{
    private readonly Panel _contentHost;
    private Rectangle _closeRect;
    private bool _hoverClose;

    /// <summary>初始化侧栏面板。</summary>
    public ElSidePanel()
    {
        Size = new Size(280, 300);
        _contentHost = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        Controls.Add(_contentHost);
        Padding = new Padding(12, 44, 12, 12);
    }

    /// <summary>标题。</summary>
    [DefaultValue("")]
    public string Title { get; set; } = string.Empty;

    /// <summary>是否显示关闭按钮。</summary>
    [DefaultValue(true)]
    public bool Closable { get; set; } = true;

    /// <summary>关闭事件。</summary>
    public event EventHandler? Closed;

    /// <summary>内容面板。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public Panel ContentHost => _contentHost;

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var hover = Closable && _closeRect.Contains(e.Location);
        if (hover != _hoverClose) { _hoverClose = hover; Invalidate(); }
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverClose) { _hoverClose = false; Invalidate(); }
    }

    /// <inheritdoc />
    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (Closable && _closeRect.Contains(e.Location))
        {
            Visible = false;
            Closed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        g.Clear(theme.Color("BgBase"));
        using (var pen = new Pen(theme.Color("BorderLight")))
        {
            g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            g.DrawLine(pen, 0, 40, Width, 40);
        }
        var font = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeMedium), FontStyle.Bold, DpiScale);
        ElPainter.DrawText(g, Title, new Rectangle(12, 10, Width - 48, 24), font, theme.Color("TextPrimary"), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        if (Closable)
        {
            _closeRect = new Rectangle(Width - 32, 10, 20, 20);
            if (_hoverClose)
            {
                using var b = new SolidBrush(theme.Color("FillLight"));
                g.FillRectangle(b, _closeRect);
            }
            ElPainter.DrawText(g, "×", _closeRect, theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeLarge), FontStyle.Regular, DpiScale), theme.Color("TextSecondary"), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
        else
        {
            _closeRect = Rectangle.Empty;
        }
    }
}
