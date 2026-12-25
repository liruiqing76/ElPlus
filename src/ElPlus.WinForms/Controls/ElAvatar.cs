using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 原生自绘头像，对应 Element Plus 的 <c>el-avatar</c>。
/// 支持图片地址、文字头像（<see cref="Control.Text"/>）与三档尺寸、圆形 / 方形。
/// </summary>
public class ElAvatar : ElControlBase
{
    private string? _src;
    private ElAvatarShape _shape = ElAvatarShape.Circle;
    private Image? _image;

    /// <summary>初始化头像。</summary>
    public ElAvatar()
    {
        TabStop = false;
        Size = new Size(40, 40);
        AccessibleRole = AccessibleRole.Graphic;
    }

    /// <summary>图片路径；加载失败或为空时显示文字头像，默认 null。</summary>
    [DefaultValue(null)]
    public string? Src
    {
        get => _src;
        set
        {
            _src = value;
            LoadImage();
            Invalidate();
        }
    }

    /// <summary>头像形状，默认 <see cref="ElAvatarShape.Circle"/>。</summary>
    [DefaultValue(ElAvatarShape.Circle)]
    public ElAvatarShape Shape
    {
        get => _shape;
        set
        {
            _shape = value;
            Invalidate();
        }
    }

    /// <summary>头像边长（DIP）；小于等于 0 时按 <see cref="ElControlBase.ControlSize"/> 取 24 / 40 / 56。</summary>
    [DefaultValue(0)]
    public int SizeDip
    {
        get => _sizeDip;
        set
        {
            _sizeDip = Math.Max(0, value);
            ApplyTokenSize();
        }
    }

    private int _sizeDip;

    private string? _alt;
    private ElImageFit _fit = ElImageFit.Cover;
    private string? _icon;
    private Image? _source;

    /// <summary>
    /// 图片替代文本，默认 null；非空时写入控件的无障碍名称，
    /// 供屏幕阅读器朗读（对应 Element Plus 的 <c>alt</c>）。
    /// </summary>
    [DefaultValue(null)]
    public string? Alt
    {
        get => _alt;
        set
        {
            if (string.Equals(_alt, value, StringComparison.Ordinal))
            {
                return;
            }

            _alt = value;
            AccessibleName = string.IsNullOrWhiteSpace(value) ? null : value;
            Invalidate();
        }
    }

    /// <summary>
    /// 图片填充方式，默认 <see cref="ElImageFit.Cover"/>（等比裁剪填满）。
    /// 仅影响位图绘制方式，不影响文字头像。
    /// </summary>
    [DefaultValue(ElImageFit.Cover)]
    public ElImageFit Fit
    {
        get => _fit;
        set
        {
            if (_fit == value)
            {
                return;
            }

            _fit = value;
            Invalidate();
        }
    }

    /// <summary>
    /// 图标字符，默认 null；未设置 <see cref="Source"/> / <see cref="Src"/> 且
    /// <see cref="Control.Text"/> 为空时，以该字符作为头像内容（对应 Element Plus 的 <c>icon</c>）。
    /// </summary>
    [DefaultValue(null)]
    public string? Icon
    {
        get => _icon;
        set
        {
            var normalized = string.IsNullOrEmpty(value) ? null : value;
            if (string.Equals(_icon, normalized, StringComparison.Ordinal))
            {
                return;
            }

            _icon = normalized;
            Invalidate();
        }
    }

    /// <summary>
    /// 图片对象，默认 null；非 null 时优先于 <see cref="Src"/> 使用（对应 Element Plus 的 <c>src</c> 直传图片）。
    /// 控件不接管该实例的生命周期，调用方负责释放。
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
            Invalidate();
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyTokenSize();
    }

    protected override void OnControlSizeChanged() => ApplyTokenSize();

    protected override void OnThemeChanged()
    {
        ApplyTokenSize();
        base.OnThemeChanged();
    }

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var shape = new RectangleF(0, 0, bounds.Width, bounds.Height);
        var radius = Shape == ElAvatarShape.Circle
            ? Math.Min(shape.Width, shape.Height) / 2f
            : ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
        using (var clip = ElPainter.RoundedRect(shape, radius))
        {
            var state = g.Save();
            g.SetClip(clip);
            var picture = _source ?? _image;
            if (picture is not null)
            {
                DrawImageFitted(g, picture, shape);
            }
            else
            {
                using var brush = new SolidBrush(theme.Color("Fill"));
                g.FillRectangle(brush, shape);
                var fontSize = Math.Max(theme.Scalar(ElTokenKeys.FontSizeExtraSmall), bounds.Height / (DpiScale * 3f));
                var content = string.IsNullOrEmpty(Text) ? _icon : Text;
                using var font = theme.CreateFont((float)fontSize, FontStyle.Regular, DpiScale);
                ElPainter.DrawText(
                    g,
                    content,
                    Rectangle.Round(shape),
                    font,
                    theme.Color("TextSecondary"),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }

            g.Restore(state);
        }
    }

    /// <summary>按 <see cref="Fit"/> 把图片画进头像区域。</summary>
    private void DrawImageFitted(Graphics g, Image image, RectangleF shape)
    {
        if (image.Width <= 0 || image.Height <= 0)
        {
            return;
        }

        switch (Fit)
        {
            case ElImageFit.Fill:
                g.DrawImage(image, shape);
                return;
            case ElImageFit.None:
                var naturalWidth = Math.Min(shape.Width, image.Width);
                var naturalHeight = Math.Min(shape.Height, image.Height);
                g.DrawImage(
                    image,
                    new RectangleF(
                        shape.X + (shape.Width - naturalWidth) / 2f,
                        shape.Y + (shape.Height - naturalHeight) / 2f,
                        naturalWidth,
                        naturalHeight));
                return;
            case ElImageFit.Cover:
            case ElImageFit.ScaleDown:
            case ElImageFit.Contain:
            default:
                var scale = Math.Min(shape.Width / image.Width, shape.Height / image.Height);
                if (Fit == ElImageFit.Cover)
                {
                    scale = Math.Max(shape.Width / image.Width, shape.Height / image.Height);
                }
                else if (Fit == ElImageFit.ScaleDown)
                {
                    scale = Math.Min(1f, scale);
                }

                var width = image.Width * scale;
                var height = image.Height * scale;
                g.DrawImage(
                    image,
                    new RectangleF(
                        shape.X + (shape.Width - width) / 2f,
                        shape.Y + (shape.Height - height) / 2f,
                        width,
                        height));
                return;
        }
    }

    private void LoadImage()
    {
        _image?.Dispose();
        _image = null;
        if (string.IsNullOrWhiteSpace(_src) || !File.Exists(_src))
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
        }
    }

    private void ApplyTokenSize()
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        var dip = _sizeDip > 0
            ? _sizeDip
            : EffectiveSize switch
            {
                ElSize.Small => 24,
                ElSize.Large => 56,
                _ => 40,
            };
        var pixels = ScaleDip(dip);
        if (Width != pixels || Height != pixels)
        {
            Size = new Size(pixels, pixels);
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
