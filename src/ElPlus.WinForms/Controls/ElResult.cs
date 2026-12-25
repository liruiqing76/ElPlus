using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 原生自绘结果页，对应 Element Plus 的 <c>el-result</c>。
/// 由状态图标、标题与副标题组成。
/// </summary>
public class ElResult : ElControlBase
{
    private ElResultStatus _status = ElResultStatus.Info;
    private string _title = string.Empty;
    private string _subTitle = string.Empty;

    /// <summary>初始化结果页。</summary>
    public ElResult()
    {
        TabStop = false;
        Size = new Size(280, 160);
        AccessibleRole = AccessibleRole.StaticText;
    }

    /// <summary>状态类型，默认 <see cref="ElResultStatus.Info"/>；设置后会同步 <see cref="Icon"/> 保持图标与配色一致。</summary>
    [DefaultValue(ElResultStatus.Info)]
    public ElResultStatus Status
    {
        get => _status;
        set
        {
            if (_status == value)
            {
                return;
            }

            _status = value;
            _icon = value switch
            {
                ElResultStatus.Success => ElResultIcon.Success,
                ElResultStatus.Warning => ElResultIcon.Warning,
                ElResultStatus.Error => ElResultIcon.Error,
                _ => ElResultIcon.Info,
            };
            Invalidate();
        }
    }

    /// <summary>标题文本，默认空字符串。</summary>
    [DefaultValue("")]
    public string Title
    {
        get => _title;
        set
        {
            _title = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>副标题文本，默认空字符串。</summary>
    [DefaultValue("")]
    public string SubTitle
    {
        get => _subTitle;
        set
        {
            _subTitle = value ?? string.Empty;
            Invalidate();
        }
    }

    private ElResultIcon _icon = ElResultIcon.Info;
    private Image? _customIcon;

    /// <summary>
    /// 大图标类型，默认 <see cref="ElResultIcon.Info"/>；未设置 <see cref="CustomIcon"/> 时
    /// 由它决定图标符号与语义色。设置该属性会同步刷新 <see cref="Status"/> 以保持配色一致。
    /// </summary>
    [DefaultValue(ElResultIcon.Info)]
    public ElResultIcon Icon
    {
        get => _icon;
        set
        {
            if (_icon == value)
            {
                return;
            }

            _icon = value;
            _status = value switch
            {
                ElResultIcon.Success => ElResultStatus.Success,
                ElResultIcon.Warning => ElResultStatus.Warning,
                ElResultIcon.Error => ElResultStatus.Error,
                _ => ElResultStatus.Info,
            };
            Invalidate();
        }
    }

    /// <summary>
    /// 自定义大图标图片，默认 null；非 null 时代替内置符号绘制在图标区。
    /// 控件不接管该实例的生命周期，调用方负责释放。
    /// </summary>
    [DefaultValue(null)]
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Image? CustomIcon
    {
        get => _customIcon;
        set
        {
            if (ReferenceEquals(_customIcon, value))
            {
                return;
            }

            _customIcon = value;
            Invalidate();
        }
    }

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var token = Status switch
        {
            ElResultStatus.Success => "Success",
            ElResultStatus.Warning => "Warning",
            ElResultStatus.Error => "Danger",
            _ => "Info",
        };
        var iconSize = ScaleF(44);
        var centerX = bounds.X + bounds.Width / 2f;
        var totalHeight = iconSize + ScaleF(14) + (string.IsNullOrEmpty(Title) ? 0 : ScaleF(26)) +
                          (string.IsNullOrEmpty(SubTitle) ? 0 : ScaleF(22));
        var top = bounds.Y + Math.Max(0, (bounds.Height - totalHeight) / 2f);
        var iconRect = new RectangleF(centerX - iconSize / 2f, top, iconSize, iconSize);
        ElPainter.FillRounded(g, iconRect, iconSize / 2f, theme.Color(token + "Light9"));

        if (_customIcon is not null && _customIcon.Width > 0 && _customIcon.Height > 0)
        {
            // 自定义图标按 contain 缩放居中绘制，保留原始宽高比。
            var scale = Math.Min(iconRect.Width / _customIcon.Width, iconRect.Height / _customIcon.Height);
            var width = _customIcon.Width * scale;
            var height = _customIcon.Height * scale;
            g.DrawImage(
                _customIcon,
                new RectangleF(
                    iconRect.X + (iconRect.Width - width) / 2f,
                    iconRect.Y + (iconRect.Height - height) / 2f,
                    width,
                    height));
        }
        else
        {
            using var symbolFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraLarge), FontStyle.Bold, DpiScale);
            var symbol = Icon switch
            {
                ElResultIcon.Success => "✓",
                ElResultIcon.Warning => "!",
                ElResultIcon.Error => "×",
                _ => "i",
            };
            ElPainter.DrawText(
                g,
                symbol,
                Rectangle.Round(iconRect),
                symbolFont,
                theme.Color(token),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }

        var y = iconRect.Bottom + ScaleF(14);
        if (!string.IsNullOrEmpty(Title))
        {
            using var titleFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeMedium), FontStyle.Bold, DpiScale);
            var height = (int)Math.Ceiling(26 * DpiScale);
            ElPainter.DrawText(
                g,
                Title,
                new Rectangle((int)bounds.X, (int)y, (int)bounds.Width, height),
                titleFont,
                theme.Color("TextPrimary"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            y += height;
        }

        if (!string.IsNullOrEmpty(SubTitle))
        {
            using var subFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
            var height = (int)Math.Ceiling(22 * DpiScale);
            ElPainter.DrawText(
                g,
                SubTitle,
                new Rectangle((int)bounds.X, (int)y, (int)bounds.Width, height),
                subFont,
                theme.Color("TextSecondary"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }
}
