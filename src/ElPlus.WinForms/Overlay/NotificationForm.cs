using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>Notification 浮层宿主：无边框、不抢激活的 owned Form，由 <see cref="ElWinOverlayManager"/> 统一创建与定位。</summary>
internal sealed class NotificationForm : Form
{
    private const int WsExNoActivate = 0x08000000;
    private const int WsExToolWindow = 0x00000080;

    private readonly ElWinTheme _theme;
    private readonly string _title;
    private readonly string _message;
    private readonly ElMessageType _type;
    private readonly bool _showClose;
    private readonly float _scale;
    private System.Windows.Forms.Timer? _timer;
    private RectangleF _closeRect;

    public NotificationForm(
        ElWinTheme theme,
        string title,
        string message,
        ElMessageType type,
        double duration,
        bool showClose,
        int deviceDpi)
    {
        _theme = theme;
        _title = title;
        _message = message;
        _type = type;
        _showClose = showClose;
        _scale = deviceDpi <= 0 ? 1f : deviceDpi / 96f;

        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        BackColor = theme.Color("BgOverlay");
        AccessibleRole = AccessibleRole.Alert;
        Size = Measure(title, message, theme, deviceDpi, showClose);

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

    public static Size Measure(string title, string message, ElWinTheme theme, int deviceDpi, bool showClose)
    {
        var scale = deviceDpi <= 0 ? 1f : deviceDpi / 96f;
        var width = (int)Math.Round(320 * scale);
        var pad = (int)Math.Round(16 * scale);
        var textWidth = width - pad * 2 - (showClose ? (int)Math.Round(20 * scale) : 0);
        var height = pad * 2;
        if (!string.IsNullOrWhiteSpace(title))
        {
            var titleFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Bold, scale);
            var titleSize = TextRenderer.MeasureText(title, titleFont, new Size(Math.Max(1, textWidth), int.MaxValue), TextFormatFlags.WordBreak);
            height += titleSize.Height + (int)Math.Round(6 * scale);
        }

        if (!string.IsNullOrWhiteSpace(message))
        {
            var messageFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, scale);
            var messageSize = TextRenderer.MeasureText(message, messageFont, new Size(Math.Max(1, textWidth), int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
            height += messageSize.Height;
        }

        return new Size(width, Math.Max((int)Math.Round(60 * scale), height));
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
        var pad = (int)Math.Round(16 * _scale);
        var y = pad;
        var titleFont = _theme.GetFont((float)_theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Bold, _scale);
        var messageFont = _theme.GetFont((float)_theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, _scale);
        var textWidth = Math.Max(0, Width - pad * 2 - (_showClose ? (int)Math.Round(20 * _scale) : 0));

        if (!string.IsNullOrWhiteSpace(_title))
        {
            var titleHeight = TextRenderer.MeasureText(_title, titleFont, new Size(Math.Max(1, textWidth), int.MaxValue), TextFormatFlags.WordBreak).Height;
            ElPainter.DrawText(
                g,
                _title,
                new Rectangle(pad, y, textWidth, titleHeight),
                titleFont,
                _theme.Color(token),
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak);
            y += titleHeight + (int)Math.Round(6 * _scale);
        }

        if (!string.IsNullOrWhiteSpace(_message))
        {
            var messageHeight = Math.Max(0, Height - y - pad);
            ElPainter.DrawText(
                g,
                _message,
                new Rectangle(pad, y, textWidth, messageHeight),
                messageFont,
                _theme.Color("TextRegular"),
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
        }

        if (_showClose)
        {
            var closeSize = 20f * _scale;
            _closeRect = new RectangleF(Width - closeSize - 10 * _scale, 12 * _scale, closeSize, closeSize);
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
}
