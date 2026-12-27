using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 原生自绘空状态，对应 Element Plus 的 <c>el-empty</c>。
/// 由简化插画与说明文字组成。
/// </summary>
public class ElEmpty : ElControlBase
{
    private string _description = string.Empty;
    private int _imageSize = 72;

    /// <summary>初始化空状态。</summary>
    public ElEmpty()
    {
        TabStop = false;
        Size = new Size(220, 140);
        AccessibleRole = AccessibleRole.StaticText;
    }

    /// <summary>描述文字，默认取 <see cref="ElWinLocale"/> 对应文案（中文为“暂无数据”）。</summary>
    [DefaultValue("")]
    public string Description
    {
        get => _description.Length > 0 ? _description : ElWinLocale.Current.EmptyText;
        set
        {
            _description = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>插画边长（DIP），默认 72。</summary>
    [DefaultValue(72)]
    public int ImageSize
    {
        get => _imageSize;
        set
        {
            _imageSize = Math.Max(16, value);
            Invalidate();
        }
    }

    private Image? _image;
    private ElStretch _imageStretch = ElStretch.Uniform;

    /// <summary>
    /// 自定义空状态插画，默认 null；非 null 时代替内置简化插画。
    /// 控件不接管该实例的生命周期，调用方负责释放。
    /// </summary>
    [DefaultValue(null)]
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Image? Image
    {
        get => _image;
        set
        {
            if (ReferenceEquals(_image, value))
            {
                return;
            }

            _image = value;
            Invalidate();
        }
    }

    /// <summary>
    /// 自定义插画的拉伸方式，默认 <see cref="ElStretch.Uniform"/>（等比缩放完整可见并居中留白）。
    /// 仅在设置了 <see cref="Image"/> 时生效。
    /// </summary>
    [DefaultValue(ElStretch.Uniform)]
    public ElStretch ImageStretch
    {
        get => _imageStretch;
        set
        {
            if (_imageStretch == value)
            {
                return;
            }

            _imageStretch = value;
            Invalidate();
        }
    }

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var size = ScaleF(ImageSize);
        var centerX = bounds.X + bounds.Width / 2f;
        var top = bounds.Y + Math.Max(0, (bounds.Height - size - ScaleF(30)) / 2f);
        var imageRect = new RectangleF(centerX - size / 2f, top, size, size);

        ElPainter.FillRounded(g, imageRect, size * 0.14f, theme.Color("FillLight"));
        ElPainter.DrawRounded(g, imageRect, size * 0.14f, theme.Color("Border"), 1f);
        if (_image is not null && _image.Width > 0 && _image.Height > 0)
        {
            DrawImage(g, imageRect);
        }
        else
        {
            using (var pen = new Pen(theme.Color("BorderLight"), Math.Max(1f, size * 0.03f)))
            {
                var cx = imageRect.X + imageRect.Width / 2f;
                var bottom = imageRect.Bottom - imageRect.Height * 0.18f;
                g.DrawLine(pen, imageRect.X + imageRect.Width * 0.24f, bottom, cx, imageRect.Y + imageRect.Height * 0.44f);
                g.DrawLine(pen, cx, imageRect.Y + imageRect.Height * 0.44f, imageRect.Right - imageRect.Width * 0.24f, bottom);
            }
        }

        if (!string.IsNullOrEmpty(Description))
        {
            using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
            var textTop = imageRect.Bottom + ScaleF(10);
            var textRect = new Rectangle((int)bounds.X, (int)textTop, (int)bounds.Width, (int)Math.Max(0, bounds.Bottom - textTop));
            ElPainter.DrawText(
                g,
                Description,
                textRect,
                font,
                theme.Color("TextSecondary"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }

    /// <summary>按 <see cref="ImageStretch"/> 把自定义插画绘制到插画区域。</summary>
    private void DrawImage(Graphics g, RectangleF target)
    {
        var image = _image!;
        switch (ImageStretch)
        {
            case ElStretch.Fill:
                g.DrawImage(image, target);
                return;
            case ElStretch.None:
                var naturalWidth = Math.Min(target.Width, image.Width);
                var naturalHeight = Math.Min(target.Height, image.Height);
                g.DrawImage(
                    image,
                    new RectangleF(
                        target.X + (target.Width - naturalWidth) / 2f,
                        target.Y + (target.Height - naturalHeight) / 2f,
                        naturalWidth,
                        naturalHeight));
                return;
            default:
                var scale = ImageStretch == ElStretch.UniformToFill
                    ? Math.Max(target.Width / image.Width, target.Height / image.Height)
                    : Math.Min(target.Width / image.Width, target.Height / image.Height);
                var width = image.Width * scale;
                var height = image.Height * scale;
                var state = g.Save();
                if (ImageStretch == ElStretch.UniformToFill)
                {
                    using var clip = ElPainter.RoundedRect(target, target.Width * 0.14f);
                    g.SetClip(clip);
                }

                g.DrawImage(
                    image,
                    new RectangleF(
                        target.X + (target.Width - width) / 2f,
                        target.Y + (target.Height - height) / 2f,
                        width,
                        height));
                g.Restore(state);
                return;
        }
    }
}
