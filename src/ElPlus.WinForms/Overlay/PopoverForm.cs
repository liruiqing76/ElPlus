using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>Popover / Popconfirm 浮层宿主：无边框、不抢激活的 owned Form，由 <see cref="ElWinOverlayManager"/> 统一创建。</summary>
internal sealed class PopoverForm : Form
{
    private const int WsExNoActivate = 0x08000000;
    private const int WsExToolWindow = 0x00000080;

    private readonly ElWinTheme _theme;
    private readonly ElPopupEffect _effect;
    private readonly string? _title;
    private readonly float _scale;
    private readonly Panel _host;
    private readonly Control _content;

    public PopoverForm(ElWinTheme theme, Control content, string? title, int deviceDpi, ElPopupEffect effect = ElPopupEffect.Light)
    {
        _theme = theme;
        _effect = effect;
        _title = title;
        _content = content;
        _scale = deviceDpi <= 0 ? 1f : deviceDpi / 96f;

        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        BackColor = SurfaceColor(theme, effect);

        var pad = (int)Math.Round(12 * _scale);
        var titleHeight = string.IsNullOrWhiteSpace(title) ? 0 : (int)Math.Round(24 * _scale);
        var gap = string.IsNullOrWhiteSpace(title) ? 0 : (int)Math.Round(8 * _scale);
        var contentPreferred = content.PreferredSize;
        var contentWidth = contentPreferred.Width > 0 ? contentPreferred.Width : Math.Max(1, content.Width);
        var contentHeight = contentPreferred.Height > 0 ? contentPreferred.Height : Math.Max(1, content.Height);
        Size = new Size(contentWidth + pad * 2, contentHeight + pad * 2 + titleHeight + gap);

        _host = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            Padding = new Padding(pad, pad + titleHeight + gap, pad, pad),
        };
        content.Dock = DockStyle.Fill;
        _host.Controls.Add(content);
        Controls.Add(_host);
    }

    /// <summary>移除内容控件，确保宿主释放时不连带释放可复用内容。</summary>
    public void DetachContent()
    {
        if (_host.Controls.Contains(_content))
        {
            _host.Controls.Remove(_content);
            _content.Dock = DockStyle.None;
        }
    }

    private static Color SurfaceColor(ElWinTheme theme, ElPopupEffect effect) =>
        effect == ElPopupEffect.Dark ? theme.Color("TextPrimary") : theme.Color("BgOverlay");

    private Color ForegroundColor() =>
        _effect == ElPopupEffect.Dark ? _theme.Color("BgBase") : _theme.Color("TextPrimary");

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= WsExNoActivate | WsExToolWindow;
            return cp;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var bounds = new RectangleF(0, 0, Width, Height);
        var radius = 4f * _scale;
        ElPainter.FillRounded(g, bounds, radius, SurfaceColor(_theme, _effect));
        ElPainter.DrawRounded(g, bounds, radius, _theme.Color("BorderLight"), 1f);

        if (!string.IsNullOrWhiteSpace(_title))
        {
            var pad = (int)Math.Round(12 * _scale);
            using var font = _theme.CreateFont((float)_theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Bold, _scale);
            ElPainter.DrawText(
                g,
                _title,
                new Rectangle(pad, pad, Math.Max(0, Width - pad * 2), (int)Math.Round(24 * _scale)),
                font,
                ForegroundColor(),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }
}
