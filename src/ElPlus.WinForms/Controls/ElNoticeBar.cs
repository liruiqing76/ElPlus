using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 公告条，对应 WPF <c>ElNoticeBar</c>。
/// 单行公告条：按 <see cref="Type"/> 映射语义配色与图标，支持 <see cref="ShowIcon"/>、
/// <see cref="Closable"/> 与三档高度；点击关闭按钮触发 <see cref="Close"/> 并隐藏自身。
/// </summary>
public class ElNoticeBar : ElControlBase
{
    private string? _text;
    private ElAlertType _type = ElAlertType.Info;
    private bool _showIcon = true;
    private bool _closable;
    private RectangleF _closeRect;

    /// <summary>初始化公告条。</summary>
    public ElNoticeBar()
    {
        Size = new Size(360, 32);
        AccessibleRole = AccessibleRole.StaticText;
    }

    /// <summary>公告文本，默认 null。</summary>
    [DefaultValue(null)]
    public new string? Text
    {
        get => _text;
        set
        {
            if (string.Equals(_text, value, StringComparison.Ordinal))
            {
                return;
            }

            _text = value;
            Invalidate();
        }
    }

    /// <summary>公告类型（配色与图标），默认 <see cref="ElAlertType.Info"/>。</summary>
    [DefaultValue(ElAlertType.Info)]
    public ElAlertType Type
    {
        get => _type;
        set
        {
            if (_type == value)
            {
                return;
            }

            _type = value;
            Invalidate();
        }
    }

    /// <summary>是否显示类型图标，默认 true。</summary>
    [DefaultValue(true)]
    public bool ShowIcon
    {
        get => _showIcon;
        set
        {
            if (_showIcon == value)
            {
                return;
            }

            _showIcon = value;
            Invalidate();
        }
    }

    /// <summary>是否显示关闭按钮，默认 false。</summary>
    [DefaultValue(false)]
    public bool Closable
    {
        get => _closable;
        set
        {
            if (_closable == value)
            {
                return;
            }

            _closable = value;
            Invalidate();
        }
    }

    /// <summary>点击关闭按钮时触发；事件触发后公告条隐藏自身（Visible=false）。</summary>
    public event EventHandler? Close;

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyTokenHeight();
    }

    protected override void OnControlSizeChanged()
    {
        base.OnControlSizeChanged();
        ApplyTokenHeight();
    }

    protected override void OnThemeChanged()
    {
        base.OnThemeChanged();
        ApplyTokenHeight();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (Closable && Enabled && _closeRect.Contains(e.Location))
        {
            Close?.Invoke(this, EventArgs.Empty);
            Visible = false;
        }
    }

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var token = ResolveToken();
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
        var disabled = !Enabled;
        var background = disabled ? theme.Color("DisabledBg") : theme.Color(token + "Light9");
        var border = disabled ? theme.Color("DisabledBorder") : theme.Color(token + "Light8");
        var iconColor = disabled ? theme.Color("DisabledText") : theme.Color(token);
        var textColor = disabled ? theme.Color("DisabledText") : theme.Color("TextRegular");
        var closeColor = disabled ? theme.Color("DisabledText") : theme.Color("TextSecondary");
        ElPainter.FillRounded(g, bounds, radius, background);
        ElPainter.DrawRounded(g, bounds, radius, border, 1f);

        var padX = ScaleDip(EffectiveSize == ElSize.Small ? 10f : EffectiveSize == ElSize.Large ? 18f : 14f);
        var left = bounds.X + padX;
        if (ShowIcon)
        {
            var iconSize = ScaleDip(16f);
            var iconRect = new RectangleF(left, bounds.Y + (bounds.Height - iconSize) / 2f, iconSize, iconSize);
            DrawIcon(g, theme, iconRect, token, iconColor);
            left += iconSize + ScaleDip(8f);
        }

        var right = bounds.Right - padX;
        if (Closable)
        {
            var closeSize = ScaleDip(18f);
            _closeRect = new RectangleF(right - closeSize, bounds.Y + (bounds.Height - closeSize) / 2f, closeSize, closeSize);
            var closeFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeMedium), FontStyle.Regular, DpiScale);
            ElPainter.DrawText(
                g,
                "×",
                Rectangle.Round(_closeRect),
                closeFont,
                closeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            right -= closeSize + ScaleDip(6f);
        }
        else
        {
            _closeRect = RectangleF.Empty;
        }

        var fontSize = EffectiveSize switch
        {
            ElSize.Small => theme.Scalar(ElTokenKeys.FontSizeSmall),
            ElSize.Large => theme.Scalar(ElTokenKeys.FontSizeMedium),
            _ => theme.Scalar(ElTokenKeys.FontSizeBase),
        };
        var font = theme.GetFont((float)fontSize, FontStyle.Regular, DpiScale);
        var textLeft = (int)Math.Round(left);
        var width = Math.Max(0, (int)Math.Round(right) - textLeft);
        ElPainter.DrawText(
            g,
            Text,
            new Rectangle(textLeft, Rectangle.Round(bounds).Y, width, Rectangle.Round(bounds).Height),
            font,
            textColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
    }

    private static void DrawIcon(Graphics g, ElWinTheme theme, RectangleF rect, string token, Color color)
    {
        ElPainter.FillRounded(g, rect, rect.Width / 2f, color);
        var font = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Bold, rect.Width / 20f);
        var symbol = token switch
        {
            "Success" => "✓",
            "Warning" => "!",
            "Danger" => "×",
            _ => "i",
        };
        ElPainter.DrawText(
            g,
            symbol,
            Rectangle.Round(rect),
            font,
            theme.Color("White"),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }

    private string ResolveToken() => Type switch
    {
        ElAlertType.Success => "Success",
        ElAlertType.Warning => "Warning",
        ElAlertType.Error => "Danger",
        _ => "Info",
    };

    private void ApplyTokenHeight()
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        var pixels = ScaleDip((float)Theme.ControlHeight(EffectiveSize));
        if (Height != pixels)
        {
            Height = pixels;
        }
    }
}
