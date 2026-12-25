using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>下拉浮层宿主：无边框、不抢激活的 owned Form，由 <see cref="ElWinOverlayManager"/> 统一创建。</summary>
internal sealed class DropdownForm : Form
{
    private const int WsExNoActivate = 0x08000000;
    private const int WsExToolWindow = 0x00000080;

    private readonly ElWinTheme _theme;

    public DropdownForm(ElWinTheme theme)
    {
        _theme = theme;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        BackColor = theme.Color("BgOverlay");
        Padding = new Padding(1);
    }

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
        var radius = 4f * (DeviceDpi <= 0 ? 1f : DeviceDpi / 96f);
        ElPainter.FillRounded(g, bounds, radius, _theme.Color("BgOverlay"));
        ElPainter.DrawRounded(g, bounds, radius, _theme.Color("BorderLight"), 1f);
    }
}
