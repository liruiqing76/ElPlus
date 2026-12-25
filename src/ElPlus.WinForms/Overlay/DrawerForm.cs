using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>Drawer 浮层宿主 Form，由 <see cref="ElWinOverlayManager"/> 统一创建与定位。</summary>
internal sealed class DrawerForm : Form
{
    private readonly ElDrawerOptions _options;
    private readonly ElWinTheme _theme;
    private readonly float _scale;
    private readonly Control? _content;
    private RectangleF _closeRect;
    private RectangleF _resizeRect;
    private bool _confirmed;
    private bool _resizing;
    private Point _resizeOrigin;
    private int _resizeSizeOrigin;
    private bool _closePending;

    public DrawerForm(ElDrawerOptions options)
    {
        _options = options;
        _theme = ElWinThemeManager.Current;
        _scale = DeviceDpi <= 0 ? 1f : DeviceDpi / 96f;

        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        KeyPreview = true;
        BackColor = _theme.Color("BgOverlay");
        AccessibleRole = AccessibleRole.Pane;
        AccessibleName = options.Title;
        var size = Scale(options.Size);
        Size = options.Direction is ElDrawerDirection.Left or ElDrawerDirection.Right
            ? new Size(size, Math.Max(Scale(200), OwnerHeightFallback()))
            : new Size(Math.Max(Scale(280), OwnerWidthFallback()), size);

        var content = options.ContentFactory?.Invoke() ?? new Panel();
        content.Dock = DockStyle.Fill;
        content.BackColor = _theme.Color("BgOverlay");
        _content = content;

        var headerHeight = options.WithHeader ? Scale(52) : Scale(16);
        var footerHeight = options.Footer is null ? Scale(16) : Scale(60);
        var body = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(Scale(20), headerHeight, Scale(20), footerHeight),
            BackColor = _theme.Color("BgOverlay"),
        };
        body.Controls.Add(content);

        if (options.Footer is { } footer)
        {
            footer.Dock = DockStyle.Bottom;
            footer.Height = Scale(48);
            footer.BackColor = _theme.Color("BgOverlay");
            body.Controls.Add(footer);
        }

        if (options.WithHeader && options.Header is { } header)
        {
            header.Dock = DockStyle.Top;
            header.Height = Scale(40);
            header.BackColor = _theme.Color("BgOverlay");
            body.Controls.Add(header);
        }

        Controls.Add(body);
    }

    /// <summary>是否为模态显示（由管理器在 ShowDialog 前设置）。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsModal { get; set; }

    /// <summary>抽屉是否已打开完成（对应 Element Plus <c>open</c> 之后）。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsOpen { get; private set; }

    /// <summary>内容控件（供测试与外部访问）。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Control? Content => _content;

    /// <summary>关闭抽屉并记录结果；配置了 <see cref="ElDrawerOptions.BeforeClose"/> 时先异步确认。</summary>
    /// <param name="result">确认结果。</param>
    public void CloseWith(bool result)
    {
        if (_options.BeforeClose is { } beforeClose && !_closePending)
        {
            _closePending = true;
            _ = ConfirmThenCloseAsync(beforeClose, result);
            return;
        }

        FinishClose(result);
    }

    private async Task ConfirmThenCloseAsync(Func<Task<bool>> beforeClose, bool result)
    {
        bool allowed;
        try
        {
            allowed = await beforeClose().ConfigureAwait(true);
        }
        catch (Exception)
        {
            allowed = false;
        }

        _closePending = false;
        if (!allowed || IsDisposed)
        {
            return;
        }

        FinishClose(result);
    }

    private void FinishClose(bool result)
    {
        _confirmed = result;
        IsOpen = false;
        if (IsModal)
        {
            DialogResult = result ? DialogResult.OK : DialogResult.Cancel;
        }
        else
        {
            Close();
        }
    }

    internal bool Confirmed => _confirmed;

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (Owner is null)
        {
            return;
        }

        ApplyBounds(Scale(_options.Size));
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (_options.OpenDelay > 0)
        {
            var timer = new System.Windows.Forms.Timer { Interval = (int)Math.Max(1, _options.OpenDelay) };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                timer.Dispose();
                MarkOpened();
            };
            timer.Start();
        }
        else
        {
            MarkOpened();
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        base.OnFormClosed(e);
        IsOpen = false;
        if (_options.DestroyOnClose && _content is { IsDisposed: false })
        {
            _content.Dispose();
        }

        _options.Closed?.Invoke();
    }

    private void MarkOpened()
    {
        IsOpen = true;
        _options.Opened?.Invoke();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Escape && _options.CloseOnPressEscape)
        {
            CloseWith(false);
            e.Handled = true;
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (_options.Resizable && e.Button == MouseButtons.Left && _resizeRect.Contains(e.Location))
        {
            _resizing = true;
            _resizeOrigin = e.Location;
            _resizeSizeOrigin = _options.Direction is ElDrawerDirection.Left or ElDrawerDirection.Right ? Width : Height;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_resizing)
        {
            return;
        }

        var horizontal = _options.Direction is ElDrawerDirection.Left or ElDrawerDirection.Right;
        var delta = horizontal ? e.X - _resizeOrigin.X : e.Y - _resizeOrigin.Y;
        if (_options.Direction is ElDrawerDirection.Right or ElDrawerDirection.Bottom)
        {
            delta = -delta;
        }

        var next = Math.Max(Scale(120), _resizeSizeOrigin + delta);
        ApplyBounds(next);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_resizing)
        {
            _resizing = false;
            return;
        }

        if (_options.ShowClose && _closeRect.Contains(e.Location))
        {
            CloseWith(false);
            return;
        }

        // 点击抽屉之外的区域（遮罩）时按 CloseOnClickModal 关闭。
        if (_options.CloseOnClickModal && !ClientRectangle.Contains(e.Location))
        {
            CloseWith(false);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var bounds = new RectangleF(0, 0, Width, Height);
        ElPainter.FillRounded(g, bounds, ScaleF(4), _theme.Color("BgOverlay"));
        ElPainter.DrawRounded(g, bounds, ScaleF(4), _theme.Color("BorderLight"), 1f);

        if (_options.WithHeader && _options.Header is null)
        {
            using var titleFont = _theme.CreateFont((float)_theme.Scalar(ElTokenKeys.FontSizeMedium), FontStyle.Bold, _scale);
            ElPainter.DrawText(
                g,
                _options.Title,
                new Rectangle(Scale(20), Scale(14), Math.Max(0, Width - Scale(80)), Scale(28)),
                titleFont,
                _theme.Color("TextPrimary"),
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);

            if (_options.ShowClose)
            {
                var closeSize = Scale(24);
                _closeRect = new RectangleF(Width - closeSize - Scale(12), Scale(12), closeSize, closeSize);
                using var closeFont = _theme.CreateFont((float)_theme.Scalar(ElTokenKeys.FontSizeLarge), FontStyle.Regular, _scale);
                ElPainter.DrawText(
                    g,
                    string.IsNullOrEmpty(_options.CloseIcon) ? "×" : _options.CloseIcon,
                    Rectangle.Round(_closeRect),
                    closeFont,
                    _theme.Color("TextSecondary"),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }
        }

        if (_options.Resizable)
        {
            _resizeRect = _options.Direction switch
            {
                ElDrawerDirection.Left => new RectangleF(Width - Scale(6), 0, Scale(6), Height),
                ElDrawerDirection.Top => new RectangleF(0, Height - Scale(6), Width, Scale(6)),
                ElDrawerDirection.Bottom => new RectangleF(0, 0, Width, Scale(6)),
                _ => new RectangleF(0, 0, Scale(6), Height),
            };
            ElPainter.FillRounded(g, _resizeRect, ScaleF(1), _theme.Color("BorderLight"));
        }
    }

    private void ApplyBounds(int size)
    {
        if (Owner is null)
        {
            return;
        }

        Bounds = _options.Direction switch
        {
            ElDrawerDirection.Left => new Rectangle(Owner.Left, Owner.Top, size, Owner.Height),
            ElDrawerDirection.Top => new Rectangle(Owner.Left, Owner.Top, Owner.Width, size),
            ElDrawerDirection.Bottom => new Rectangle(Owner.Left, Owner.Bottom - size, Owner.Width, size),
            _ => new Rectangle(Owner.Right - size, Owner.Top, size, Owner.Height),
        };
    }

    private int OwnerWidthFallback() => Owner?.Width ?? 900;

    private int OwnerHeightFallback() => Owner?.Height ?? 640;

    private int Scale(int dip) => Math.Max(1, (int)Math.Round(dip * _scale));

    private float ScaleF(float dip) => dip * _scale;
}
