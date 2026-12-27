using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 原生自绘图片，对应 Element Plus 的 <c>el-image</c>。
/// 支持本地文件、填充模式（<see cref="ElImageFit"/>）、圆角与加载失败占位。
/// </summary>
public class ElImage : ElControlBase
{
    private string? _src;
    private Image? _source;
    private ElImageFit _fit = ElImageFit.Contain;
    private Image? _image;
    private bool _loadFailed;
    private int _cornerRadius;
    private string? _previewSource;
    private bool _previewable;
    private string _alt = string.Empty;
    private string _errorText = string.Empty;
    private IList<string>? _previewSourceList;
    private int _initialIndex;
    private bool _infinite = true;
    private double _zoomRate = 1.2;
    private double _minScale = 1;
    private double _maxScale = 4;
    private bool _hideOnClickModal = true;
    private bool _lazy;
    private bool _lazyLoaded;
    private bool _loading;

    /// <summary>初始化图片控件。</summary>
    public ElImage()
    {
        TabStop = false;
        Size = new Size(160, 100);
        AccessibleRole = AccessibleRole.Graphic;
    }

    /// <summary>图片文件路径，默认 null；为空或加载失败时显示占位内容。</summary>
    [DefaultValue(null)]
    public string? Src
    {
        get => _src;
        set
        {
            if (string.Equals(_src, value, StringComparison.Ordinal))
            {
                return;
            }

            _src = value;
            _lazyLoaded = false;
            _loading = !_lazy && !string.IsNullOrWhiteSpace(value);
            if (!_lazy)
            {
                LoadImage();
            }

            _loading = false;
            Invalidate();
        }
    }

    /// <summary>
    /// 图片对象，默认 null；设置后优先于 <see cref="Src"/> 的文件路径直接绘制。
    /// 对齐 WPF ElImage.Source（WPF 用 <c>ImageSource</c>，WinForms 对应 <see cref="Image"/>）。
    /// 图片的生命周期由调用方负责，控件不释放它。
    /// </summary>
    [DefaultValue(null)]
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Image? Source
    {
        get => _source;
        set
        {
            if (ReferenceEquals(_source, value))
            {
                return;
            }

            _source = value;
            _loadFailed = false;
            Invalidate();
        }
    }

    /// <summary>填充模式，默认 <see cref="ElImageFit.Contain"/>。</summary>
    [DefaultValue(ElImageFit.Contain)]
    public ElImageFit Fit
    {
        get => _fit;
        set
        {
            _fit = value;
            Invalidate();
        }
    }

    /// <summary>圆角（DIP），默认 0。</summary>
    [DefaultValue(0)]
    public int CornerRadius
    {
        get => _cornerRadius;
        set
        {
            _cornerRadius = Math.Max(0, value);
            Invalidate();
        }
    }

    /// <summary>预览用的图片路径；为空时预览 <see cref="Src"/>，默认 null。</summary>
    [DefaultValue(null)]
    public string? PreviewSource
    {
        get => _previewSource;
        set
        {
            _previewSource = value;
            Invalidate();
        }
    }

    /// <summary>是否允许点击放大预览，默认 false。</summary>
    [DefaultValue(false)]
    public bool Previewable
    {
        get => _previewable;
        set
        {
            _previewable = value;
            Cursor = value ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    /// <summary>替代文本（加载失败时显示，也用于无障碍名称），默认空字符串；赋 null 视作空字符串。</summary>
    [DefaultValue("")]
    public string Alt
    {
        get => _alt;
        set
        {
            _alt = value ?? string.Empty;
            AccessibleName = _alt;
            Invalidate();
        }
    }

    /// <summary>加载失败时显示的提示文字，默认取 <see cref="ElWinLocale"/> 对应文案（中文为“图片加载失败”）。</summary>
    [DefaultValue("")]
    public string ErrorText
    {
        get => _errorText.Length > 0 ? _errorText : ElWinLocale.Current.ImageErrorText;
        set
        {
            _errorText = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>当前是否处于加载失败状态。</summary>
    [Browsable(false)]
    public bool HasError => _loadFailed;

    /// <summary>预览图片组（多图轮播），默认 null。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IList<string>? PreviewSourceList
    {
        get => _previewSourceList;
        set
        {
            _previewSourceList = value;
            Invalidate();
        }
    }

    /// <summary>预览组默认显示的索引，默认 0。</summary>
    [DefaultValue(0)]
    public int InitialIndex
    {
        get => _initialIndex;
        set
        {
            _initialIndex = Math.Max(0, value);
            Invalidate();
        }
    }

    /// <summary>预览组是否循环翻页，默认 true。</summary>
    [DefaultValue(true)]
    public bool Infinite
    {
        get => _infinite;
        set
        {
            _infinite = value;
            Invalidate();
        }
    }

    /// <summary>预览每次缩放的倍率，默认 1.2。</summary>
    [DefaultValue(1.2d)]
    public double ZoomRate
    {
        get => _zoomRate;
        set
        {
            _zoomRate = Math.Max(1.01, value);
            Invalidate();
        }
    }

    /// <summary>预览最小缩放比例，默认 1。</summary>
    [DefaultValue(1d)]
    public double MinScale
    {
        get => _minScale;
        set
        {
            _minScale = Math.Max(0.01, value);
            Invalidate();
        }
    }

    /// <summary>预览最大缩放比例，默认 4。</summary>
    [DefaultValue(4d)]
    public double MaxScale
    {
        get => _maxScale;
        set
        {
            _maxScale = Math.Max(_minScale, value);
            Invalidate();
        }
    }

    /// <summary>点击遮罩是否关闭预览，默认 true。</summary>
    [DefaultValue(true)]
    public bool HideOnClickModal
    {
        get => _hideOnClickModal;
        set => _hideOnClickModal = value;
    }

    /// <summary>是否延迟加载（进入可视区域后才读取文件），默认 false。</summary>
    [DefaultValue(false)]
    public bool Lazy
    {
        get => _lazy;
        set
        {
            _lazy = value;
            Invalidate();
        }
    }

    /// <summary>在浮层中打开大图预览（经 <see cref="ElWinOverlayManager"/>）。</summary>
    public void Preview()
    {
        var path = _previewSource ?? _src;
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        ElWinOverlayManager.ShowImagePreview(this, path!, _previewSourceList, _initialIndex, _infinite, _zoomRate, _minScale, _maxScale, _hideOnClickModal);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Left && _previewable)
        {
            Preview();
        }
    }

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        if (_lazy && !_lazyLoaded)
        {
            // 延迟加载：仅当自身矩形与父容器可视区相交时才真正读盘。
            var visible = Parent is { } parent && parent.ClientRectangle.IntersectsWith(Bounds);
            if (visible)
            {
                _lazyLoaded = true;
                LoadImage();
            }
        }

        if (_lazy && !_lazyLoaded)
        {
            ElPainter.FillRounded(g, bounds, ScaleF(CornerRadius), theme.Color("FillLight"));
            ElPainter.DrawRounded(g, bounds, ScaleF(CornerRadius), theme.Color("BorderLight"), 1f);
            return;
        }

        using var clip = ElPainter.RoundedRect(bounds, ScaleF(CornerRadius));
        var state = g.Save();
        g.SetClip(clip);

        var picture = _source ?? _image;
        if (picture is null || _loadFailed)
        {
            ElPainter.FillRounded(g, bounds, ScaleF(CornerRadius), theme.Color("FillLight"));
            ElPainter.DrawRounded(g, bounds, ScaleF(CornerRadius), theme.Color("BorderLight"), 1f);
            var placeholder = string.IsNullOrEmpty(_errorText) ? (string.IsNullOrEmpty(_alt) ? ElWinLocale.Current.ImageErrorText : _alt) : _errorText;
            using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
            ElPainter.DrawText(
                g,
                placeholder,
                Rectangle.Round(bounds),
                font,
                theme.Color("TextPlaceholder"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            g.Restore(state);
            return;
        }

        var target = ComputeTargetRect(bounds, picture.Width, picture.Height);
        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        g.DrawImage(picture, target);

        g.Restore(state);
    }

    private RectangleF ComputeTargetRect(RectangleF bounds, int imageWidth, int imageHeight)
    {
        if (imageWidth <= 0 || imageHeight <= 0)
        {
            return bounds;
        }

        var imageRatio = (float)imageWidth / imageHeight;
        var boxRatio = bounds.Width / Math.Max(1f, bounds.Height);
        switch (Fit)
        {
            case ElImageFit.Fill:
                return bounds;
            case ElImageFit.Cover:
            {
                if (imageRatio > boxRatio)
                {
                    var width = bounds.Height * imageRatio;
                    return new RectangleF(bounds.X - (width - bounds.Width) / 2f, bounds.Y, width, bounds.Height);
                }

                var height = bounds.Width / imageRatio;
                return new RectangleF(bounds.X, bounds.Y - (height - bounds.Height) / 2f, bounds.Width, height);
            }
            case ElImageFit.None:
            {
                var width = Math.Min(imageWidth, bounds.Width);
                var height = imageHeight;
                return new RectangleF(bounds.X + (bounds.Width - width) / 2f, bounds.Y + (bounds.Height - height) / 2f, width, height);
            }
            case ElImageFit.ScaleDown:
            case ElImageFit.Contain:
            default:
            {
                float scale;
                if (Fit == ElImageFit.ScaleDown)
                {
                    scale = Math.Min(1f, Math.Min(bounds.Width / imageWidth, bounds.Height / imageHeight));
                }
                else
                {
                    scale = Math.Min(bounds.Width / imageWidth, bounds.Height / imageHeight);
                }

                var width = imageWidth * scale;
                var height = imageHeight * scale;
                return new RectangleF(bounds.X + (bounds.Width - width) / 2f, bounds.Y + (bounds.Height - height) / 2f, width, height);
            }
        }
    }

    private void LoadImage()
    {
        _image?.Dispose();
        _image = null;
        _loadFailed = false;
        if (string.IsNullOrWhiteSpace(_src))
        {
            return;
        }

        try
        {
            using var stream = File.OpenRead(_src);
            using var loaded = Image.FromStream(stream);
            _image = new Bitmap(loaded);
        }
        catch (Exception)
        {
            _image = null;
            _loadFailed = true;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _image?.Dispose();
            _image = null;
        }

        base.Dispose(disposing);
    }
}
