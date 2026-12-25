using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>Tooltip 浮层宿主：无边框、不抢激活的 owned Form。</summary>
internal sealed class TooltipForm : Form
{
    private const int WsExNoActivate = 0x08000000;
    private const int WsExToolWindow = 0x00000080;

    private string _text = string.Empty;
    private ElWinTheme _theme = ElWinThemeManager.Current;
    private ElPopupEffect _effect = ElPopupEffect.Dark;
    private float _dpiScale = 1f;

    public TooltipForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = false;
        BackColor = ElWinThemeManager.Current.Color("BgOverlay");
        AccessibleRole = AccessibleRole.ToolTip;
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

    public static Size Measure(string text, ElWinTheme theme, int deviceDpi)
    {
        var scale = deviceDpi <= 0 ? 1f : deviceDpi / 96f;
        using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, scale);
        var measured = TextRenderer.MeasureText(text, font, new Size(320, int.MaxValue), TextFormatFlags.TextBoxControl | TextFormatFlags.WordBreak);
        var padX = (int)Math.Ceiling(10 * scale);
        var padY = (int)Math.Ceiling(7 * scale);
        return new Size(measured.Width + padX * 2, measured.Height + padY * 2);
    }

    public void Apply(string text, ElWinTheme theme, int deviceDpi, ElPopupEffect effect = ElPopupEffect.Dark)
    {
        _text = text;
        _theme = theme;
        _effect = effect;
        _dpiScale = deviceDpi <= 0 ? 1f : deviceDpi / 96f;
        var size = Measure(text, theme, deviceDpi);
        Size = size;
        MinimumSize = size;
        BackColor = SurfaceColor(theme, effect);
    }

    private static Color SurfaceColor(ElWinTheme theme, ElPopupEffect effect) =>
        effect == ElPopupEffect.Dark ? theme.Color("TextPrimary") : theme.Color("BgOverlay");

    private Color ForegroundColor() =>
        _effect == ElPopupEffect.Dark ? _theme.Color("BgBase") : _theme.Color("TextPrimary");

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        var bounds = new RectangleF(0, 0, Width, Height);
        var radius = 4f * _dpiScale;
        ElPainter.FillRounded(g, bounds, radius, SurfaceColor(_theme, _effect));
        ElPainter.DrawRounded(g, bounds, radius, _theme.Color("BorderLight"), 1f);

        var padX = (int)Math.Ceiling(10 * _dpiScale);
        var padY = (int)Math.Ceiling(7 * _dpiScale);
        var textRect = new Rectangle(padX, padY, Math.Max(0, Width - padX * 2), Math.Max(0, Height - padY * 2));
        using var font = _theme.CreateFont((float)_theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, _dpiScale);
        ElPainter.DrawText(
            g,
            _text,
            textRect,
            font,
            ForegroundColor(),
            TextFormatFlags.TextBoxControl | TextFormatFlags.WordBreak | TextFormatFlags.VerticalCenter);
    }
}
