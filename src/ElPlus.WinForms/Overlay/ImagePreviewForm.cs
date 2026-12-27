using System.Drawing;
using System.Drawing.Drawing2D;

namespace ElPlus.WinForms;

/// <summary>
/// 图片预览浮层宿主：铺满所属窗口的无边框 Form，由 <see cref="ElWinOverlayManager"/> 统一创建与关闭。
/// 对应 Element Plus <c>el-image</c> 的 preview 层：支持缩放、拖动平移、多图翻页与 Esc / 遮罩关闭。
/// </summary>
internal sealed class ImagePreviewForm : Form
{
    private const int WsExNoActivate = 0x08000000;

    private readonly ElWinTheme _theme;
    private readonly List<string> _sources = new();
    private readonly bool _infinite;
    private readonly double _zoomRate;
    private readonly double _minScale;
    private readonly double _maxScale;
    private readonly bool _hideOnClickModal;
    private readonly float _scale;
    private readonly Font _captionFont;

    private Image? _image;
    private int _index;
    private bool _loadFailed;
    private double _zoom = 1d;
    private PointF _offset;
    private bool _dragging;
    private Point _dragOrigin;
    private PointF _dragOffsetOrigin;
    private RectangleF _closeRect;
    private RectangleF _prevRect;
    private RectangleF _nextRect;

    public ImagePreviewForm(string source, IList<string>? sources, int initialIndex, bool infinite, double zoomRate, double minScale, double maxScale, bool hideOnClickModal, int deviceDpi)
    {
        _infinite = infinite;
        _zoomRate = zoomRate <= 1d ? 1.2d : zoomRate;
        _minScale = minScale <= 0d ? 1d : minScale;
        _maxScale = Math.Max(_minScale, maxScale);
        _hideOnClickModal = hideOnClickModal;
        _scale = deviceDpi <= 0 ? 1f : deviceDpi / 96f;
        _theme = ElWinThemeManager.Current;
        _captionFont = _theme.CreateFont((float)_theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, _scale);

        if (sources is { Count: > 0 })
        {
            _sources.AddRange(sources.Where(s => !string.IsNullOrWhiteSpace(s)));
        }

        if (_sources.Count == 0)
        {
            _sources.Add(source);
        }

        _index = ElMath.Clamp(initialIndex, 0, _sources.Count - 1);

        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        BackColor = _theme.Color("BgOverlay");
        AccessibleRole = AccessibleRole.Graphic;
        KeyPreview = true;
        DoubleBuffered = true;
        LoadCurrent();
    }

    /// <summary>用户请求关闭（Esc / 关闭按钮 / 点击遮罩）时通知管理器。</summary>
    public event EventHandler? CloseRequested;

    /// <summary>当前显示的图片索引。</summary>
    public int Index => _index;

    /// <summary>当前缩放比例。</summary>
    public double Zoom => _zoom;

    /// <summary>是否已加载失败。</summary>
    public bool HasError => _loadFailed;

    /// <summary>图片组总数。</summary>
    public int Count => _sources.Count;

    /// <summary>放大一档。</summary>
    public void ZoomIn() => SetZoom(_zoom * _zoomRate);

    /// <summary>缩小一档。</summary>
    public void ZoomOut() => SetZoom(_zoom / _zoomRate);

    /// <summary>翻到下一张（受 <see cref="ElImage.Infinite"/> 约束）。</summary>
    public void Next()
    {
        if (_sources.Count <= 1)
        {
            return;
        }

        if (_index >= _sources.Count - 1 && !_infinite)
        {
            return;
        }

        _index = (_index + 1) % _sources.Count;
        ResetView();
        LoadCurrent();
        Invalidate();
    }

    /// <summary>翻到上一张（受 <see cref="ElImage.Infinite"/> 约束）。</summary>
    public void Previous()
    {
        if (_sources.Count <= 1)
        {
            return;
        }

        if (_index <= 0 && !_infinite)
        {
            return;
        }

        _index = (_index - 1 + _sources.Count) % _sources.Count;
        ResetView();
        LoadCurrent();
        Invalidate();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (Owner is { } owner)
        {
            Bounds = owner.Bounds;
        }

        Activate();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        switch (e.KeyCode)
        {
            case Keys.Escape:
                CloseRequested?.Invoke(this, EventArgs.Empty);
                e.Handled = true;
                break;
            case Keys.Add:
            case Keys.Oemplus:
                ZoomIn();
                e.Handled = true;
                break;
            case Keys.Subtract:
            case Keys.OemMinus:
                ZoomOut();
                e.Handled = true;
                break;
            case Keys.Left:
                Previous();
                e.Handled = true;
                break;
            case Keys.Right:
                Next();
                e.Handled = true;
                break;
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        if (_zoom > 1d)
        {
            _dragging = true;
            _dragOrigin = e.Location;
            _dragOffsetOrigin = _offset;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_dragging)
        {
            return;
        }

        _offset = new PointF(
            _dragOffsetOrigin.X + (e.X - _dragOrigin.X),
            _dragOffsetOrigin.Y + (e.Y - _dragOrigin.Y));
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        if (_dragging)
        {
            _dragging = false;
            return;
        }

        if (_closeRect.Contains(e.Location))
        {
            CloseRequested?.Invoke(this, EventArgs.Empty);
            return;
        }

        if (_sources.Count > 1 && _prevRect.Contains(e.Location))
        {
            Previous();
            return;
        }

        if (_sources.Count > 1 && _nextRect.Contains(e.Location))
        {
            Next();
            return;
        }

        if (_hideOnClickModal)
        {
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (e.Delta > 0)
        {
            ZoomIn();
        }
        else if (e.Delta < 0)
        {
            ZoomOut();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(_theme.Color("BgOverlay"));

        var bounds = new RectangleF(0, 0, Width, Height);
        if (_image is null || _loadFailed)
        {
            using var errorFont = _theme.CreateFont((float)_theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, _scale);
            ElPainter.DrawText(
                g,
                _loadFailed ? ElWinLocale.Current.ImageErrorText : ElWinLocale.Current.ImageLoadingText,
                Rectangle.Round(bounds),
                errorFont,
                _theme.Color("TextPlaceholder"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            return;
        }

        var target = ComputeTargetRect(bounds);
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.DrawImage(_image, target);

        if (_sources.Count > 1)
        {
            DrawCaption(g);
        }

        DrawCloseButton(g);
        DrawNavButtons(g);
    }

    private RectangleF ComputeTargetRect(RectangleF bounds)
    {
        var imageWidth = _image!.Width;
        var imageHeight = _image.Height;
        var padding = (int)Math.Round(48 * _scale);
        var boxWidth = Math.Max(1, bounds.Width - padding * 2);
        var boxHeight = Math.Max(1, bounds.Height - padding * 2);
        var fit = Math.Min(boxWidth / imageWidth, boxHeight / imageHeight);
        var width = imageWidth * fit * (float)_zoom;
        var height = imageHeight * fit * (float)_zoom;
        return new RectangleF(
            (bounds.Width - width) / 2f + _offset.X,
            (bounds.Height - height) / 2f + _offset.Y,
            width,
            height);
    }

    private void DrawCaption(Graphics g)
    {
        var text = $"{_index + 1} / {_sources.Count}";
        var size = ElPainter.MeasureText(text, _captionFont);
        var rect = new Rectangle(
            (Width - size.Width) / 2,
            (int)Math.Round(20 * _scale),
            size.Width,
            size.Height);
        ElPainter.DrawText(g, text, rect, _captionFont, _theme.Color("TextSecondary"), TextFormatFlags.SingleLine | TextFormatFlags.HorizontalCenter);
    }

    private void DrawCloseButton(Graphics g)
    {
        var size = (int)Math.Round(32 * _scale);
        _closeRect = new RectangleF(Width - size - 16 * _scale, 16 * _scale, size, size);
        ElPainter.DrawText(
            g,
            "×",
            Rectangle.Round(_closeRect),
            _captionFont,
            _theme.Color("TextPrimary"),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }

    private void DrawNavButtons(Graphics g)
    {
        if (_sources.Count <= 1)
        {
            _prevRect = RectangleF.Empty;
            _nextRect = RectangleF.Empty;
            return;
        }

        var size = (int)Math.Round(40 * _scale);
        var top = (Height - size) / 2f;
        _prevRect = new RectangleF(16 * _scale, top, size, size);
        _nextRect = new RectangleF(Width - size - 16 * _scale, top, size, size);

        using var arrowFont = _theme.CreateFont((float)_theme.Scalar(ElTokenKeys.FontSizeLarge), FontStyle.Regular, _scale);
        ElPainter.DrawText(
            g,
            "‹",
            Rectangle.Round(_prevRect),
            arrowFont,
            _theme.Color("TextPrimary"),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        ElPainter.DrawText(
            g,
            "›",
            Rectangle.Round(_nextRect),
            arrowFont,
            _theme.Color("TextPrimary"),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }

    private void SetZoom(double value)
    {
        _zoom = ElMath.Clamp(value, _minScale, _maxScale);
        if (_zoom <= 1d)
        {
            _offset = PointF.Empty;
        }

        Invalidate();
    }

    private void ResetView()
    {
        _zoom = 1d;
        _offset = PointF.Empty;
        _dragging = false;
    }

    private void LoadCurrent()
    {
        _image?.Dispose();
        _image = null;
        _loadFailed = false;
        try
        {
            using var stream = File.OpenRead(_sources[_index]);
            using var loaded = Image.FromStream(stream);
            _image = new Bitmap(loaded);
        }
        catch (Exception)
        {
            _loadFailed = true;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _image?.Dispose();
            _image = null;
            _captionFont.Dispose();
        }

        base.Dispose(disposing);
    }
}
