using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>侧栏面板容器。</summary>
public class ElSidePanel : ElControlBase
{
    private const float PadXDip = 12f;
    private const float PadTopDip = 44f;
    private const float PadBottomDip = 12f;
    private const float HeaderHeightDip = 40f;
    private const float TitleTopDip = 10f;
    private const float TitleHeightDip = 24f;
    private const float TitleRightReserveDip = 48f;
    private const float CloseRightDip = 32f;
    private const float CloseSizeDip = 20f;

    private readonly Panel _contentHost;
    private Rectangle _closeRect;
    private bool _hoverClose;

    /// <summary>初始化侧栏面板。</summary>
    public ElSidePanel()
    {
        Size = new Size(280, 300);
        _contentHost = new Panel { Dock = DockStyle.Fill };
        Controls.Add(_contentHost);
        ApplyMetrics();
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
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyMetrics();
    }

    /// <inheritdoc />
    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        ApplyMetrics();
    }

    /// <inheritdoc />
    protected override void OnThemeChanged()
    {
        base.OnThemeChanged();
        ApplyMetrics();
    }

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

    /// <summary>关闭按钮当前命中区域（控件坐标），用于测试与诊断。</summary>
    internal Rectangle CloseBounds
    {
        get
        {
            if (!Closable)
            {
                return Rectangle.Empty;
            }

            var size = ScaleDip(CloseSizeDip);
            return new Rectangle(Width - ScaleDip(CloseRightDip), ScaleDip(TitleTopDip), size, size);
        }
    }

    /// <summary>按指定控件坐标尝试触发关闭（按钮有效且命中关闭区域时隐藏并触发 <see cref="Closed"/>）。</summary>
    internal bool TryCloseAt(Point location)
    {
        if (!Closable || !CloseBounds.Contains(location))
        {
            return false;
        }

        Visible = false;
        Closed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <inheritdoc />
    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        TryCloseAt(e.Location);
    }

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        g.Clear(theme.Color("BgBase"));
        using (var pen = new Pen(theme.Color("BorderLight")))
        {
            g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            g.DrawLine(pen, 0, ScaleDip(HeaderHeightDip), Width, ScaleDip(HeaderHeightDip));
        }

        var font = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeMedium), FontStyle.Bold, DpiScale);
        ElPainter.DrawText(
            g,
            Title,
            new Rectangle(
                ScaleDip(PadXDip),
                ScaleDip(TitleTopDip),
                Math.Max(0, Width - ScaleDip(TitleRightReserveDip)),
                ScaleDip(TitleHeightDip)),
            font,
            theme.Color("TextPrimary"),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        if (Closable)
        {
            _closeRect = CloseBounds;
            if (_hoverClose)
            {
                using var b = new SolidBrush(theme.Color("FillLight"));
                g.FillRectangle(b, _closeRect);
            }

            ElPainter.DrawText(
                g,
                "×",
                _closeRect,
                theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeLarge), FontStyle.Regular, DpiScale),
                theme.Color("TextSecondary"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
        else
        {
            _closeRect = Rectangle.Empty;
        }
    }

    private void ApplyMetrics()
    {
        Padding = new Padding(
            ScaleDip(PadXDip),
            ScaleDip(PadTopDip),
            ScaleDip(PadXDip),
            ScaleDip(PadBottomDip));
        _contentHost.BackColor = Theme.Color("BgBase");
    }
}
