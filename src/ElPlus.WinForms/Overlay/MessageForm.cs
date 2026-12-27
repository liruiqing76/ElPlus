using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>Message 浮层宿主：无边框、不抢激活的 owned Form，由 <see cref="ElWinOverlayManager"/> 统一创建与定位。</summary>
internal sealed class MessageForm : Form
{
    private const int WsExNoActivate = 0x08000000;
    private const int WsExToolWindow = 0x00000080;

    private readonly ElWinTheme _theme;
    private readonly ElMessageType _type;
    private readonly string _text;
    private readonly bool _showClose;
    private readonly float _scale;
    private System.Windows.Forms.Timer? _timer;
    private RectangleF _closeRect;

    public MessageForm(ElWinTheme theme, string text, ElMessageType type, double duration, bool showClose, int deviceDpi)
    {
        _theme = theme;
        _text = text;
        _type = type;
        _showClose = showClose;
        _scale = deviceDpi <= 0 ? 1f : deviceDpi / 96f;

        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        BackColor = theme.Color("BgOverlay");
        AccessibleRole = AccessibleRole.Alert;
        Size = Measure(text, theme, deviceDpi, showClose);

        if (duration > 0)
        {
            _timer = new System.Windows.Forms.Timer { Interval = Math.Max(50, (int)duration) };
            _timer.Tick += (_, _) =>
            {
                _timer?.Stop();
                CloseRequested?.Invoke(this, EventArgs.Empty);
            };
            _timer.Start();
        }
    }

    /// <summary>用户点击关闭按钮、超时或调用 Close 时请求管理器关闭。</summary>
    public event EventHandler? CloseRequested;

    public static Size Measure(string text, ElWinTheme theme, int deviceDpi, bool showClose)
    {
        var scale = deviceDpi <= 0 ? 1f : deviceDpi / 96f;
        var font = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, scale);
        var maxTextWidth = (int)Math.Round(300 * scale);
        var measured = TextRenderer.MeasureText(
            string.IsNullOrEmpty(text) ? " " : text,
            font,
            new Size(maxTextWidth, int.MaxValue),
            TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
        var icon = (int)Math.Round(24 * scale);
        var padX = (int)Math.Round(14 * scale);
        var padY = (int)Math.Round(12 * scale);
        var close = showClose ? (int)Math.Round(20 * scale) : 0;
        var width = padX * 2 + icon + (int)Math.Round(8 * scale) + measured.Width + close;
        var height = Math.Max((int)Math.Round(44 * scale), padY * 2 + Math.Max(icon, measured.Height));
        return new Size(Math.Max((int)Math.Round(120 * scale), width), height);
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

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        base.OnFormClosed(e);
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Left && _showClose && _closeRect.Contains(e.Location))
        {
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var bounds = new RectangleF(0, 0, Width, Height);
        var radius = 4f * _scale;
        ElPainter.FillRounded(g, bounds, radius, _theme.Color("BgOverlay"));
        ElPainter.DrawRounded(g, bounds, radius, _theme.Color("BorderLight"), 1f);

        var token = ResolveToken();
        var iconSize = 24f * _scale;
        var iconRect = new RectangleF(14 * _scale, (Height - iconSize) / 2f, iconSize, iconSize);
        ElPainter.FillRounded(g, iconRect, iconSize / 2f, _theme.Color(token));
        var symbolFont = _theme.GetFont((float)_theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Bold, _scale);
        var symbol = ResolveSymbol();
        ElPainter.DrawText(
            g,
            symbol,
            Rectangle.Round(iconRect),
            symbolFont,
            _theme.Color("White"),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

        var textLeft = (int)Math.Round(iconRect.Right + 8 * _scale);
        var rightReserve = _showClose ? (int)Math.Round(26 * _scale) : (int)Math.Round(12 * _scale);
        var textRect = new Rectangle(textLeft, 0, Math.Max(0, Width - textLeft - rightReserve), Height);
        var font = _theme.GetFont((float)_theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, _scale);
        ElPainter.DrawText(
            g,
            _text,
            textRect,
            font,
            _theme.Color("TextPrimary"),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);

        if (_showClose)
        {
            var closeSize = 20f * _scale;
            _closeRect = new RectangleF(Width - closeSize - 8 * _scale, (Height - closeSize) / 2f, closeSize, closeSize);
            var closeFont = _theme.GetFont((float)_theme.Scalar(ElTokenKeys.FontSizeMedium), FontStyle.Regular, _scale);
            ElPainter.DrawText(
                g,
                "×",
                Rectangle.Round(_closeRect),
                closeFont,
                _theme.Color("TextSecondary"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer?.Stop();
            _timer?.Dispose();
            _timer = null;
        }

        base.Dispose(disposing);
    }

    private string ResolveToken() => _type switch
    {
        ElMessageType.Success => "Success",
        ElMessageType.Warning => "Warning",
        ElMessageType.Error => "Danger",
        _ => "Info",
    };

    private string ResolveSymbol() => _type switch
    {
        ElMessageType.Success => "✓",
        ElMessageType.Warning => "!",
        ElMessageType.Error => "×",
        _ => "i",
    };
}
