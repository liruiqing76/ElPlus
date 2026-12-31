using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 键盘按键（键帽），对应 WPF <c>ElKbd</c>。
/// 绘制圆角键帽与底部加厚描边，支持三档尺寸与禁用态；全部配色来自语义令牌。
/// </summary>
public class ElKbd : ElControlBase
{
    private string _text = string.Empty;

    /// <summary>初始化键盘按键控件。</summary>
    public ElKbd()
    {
        TabStop = false;
        AccessibleRole = AccessibleRole.StaticText;
        Size = new Size(28, 22);
    }

    /// <summary>按键文本，默认空字符串。</summary>
    [DefaultValue("")]
    public new string Text
    {
        get => _text;
        set
        {
            var normalized = value ?? string.Empty;
            if (string.Equals(_text, normalized, StringComparison.Ordinal))
            {
                return;
            }

            _text = normalized;
            ApplyMetrics();
            Invalidate();
        }
    }

    /// <summary>返回按文本与尺寸档位计算的推荐尺寸。</summary>
    /// <param name="proposedSize">父容器建议尺寸（本控件按内容自行决定，忽略该值）。</param>
    public override Size GetPreferredSize(Size proposedSize) => MeasureSize(Theme);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyMetrics();
    }

    protected override void OnThemeChanged()
    {
        base.OnThemeChanged();
        ApplyMetrics();
    }

    protected override void OnControlSizeChanged()
    {
        base.OnControlSizeChanged();
        ApplyMetrics();
    }

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var disabled = !Enabled;
        var background = disabled ? theme.Color("DisabledBg") : theme.Color("FillLight");
        var border = disabled ? theme.Color("DisabledBorder") : theme.Color("Border");
        var foreground = disabled ? theme.Color("DisabledText") : theme.Color("TextRegular");
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusSmall));
        ElPainter.FillRounded(g, bounds, radius, background);
        ElPainter.DrawRounded(g, bounds, radius, border, 1f);

        // 底部加厚 2px 描边模拟按键厚度（对应 WPF ElKbdBorderThickness 下边 2px）。
        var depth = ScaleF(2f);
        var bottomPen = new Pen(border, depth);
        try
        {
            g.DrawLine(bottomPen, bounds.X + radius, bounds.Bottom - depth / 2f - 0.5f, bounds.Right - radius, bounds.Bottom - depth / 2f - 0.5f);
        }
        finally
        {
            bottomPen.Dispose();
        }

        var fontSize = EffectiveSize switch
        {
            ElSize.Small => theme.Scalar(ElTokenKeys.FontSizeExtraSmall),
            ElSize.Large => theme.Scalar(ElTokenKeys.FontSizeBase),
            _ => theme.Scalar(ElTokenKeys.FontSizeSmall),
        };
        var font = theme.GetFont((float)fontSize, FontStyle.Regular, DpiScale);
        ElPainter.DrawText(
            g,
            Text,
            Rectangle.Round(bounds),
            font,
            foreground,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }

    private (float HeightDip, float PaddingDip, double FontSizeDip) Metrics()
    {
        var (height, padding, fontSize) = EffectiveSize switch
        {
            ElSize.Small => (18f, 5f, Theme.Scalar(ElTokenKeys.FontSizeExtraSmall)),
            ElSize.Large => (26f, 9f, Theme.Scalar(ElTokenKeys.FontSizeBase)),
            _ => (22f, 7f, Theme.Scalar(ElTokenKeys.FontSizeSmall)),
        };
        return (height, padding, fontSize);
    }

    private Size MeasureSize(ElWinTheme theme)
    {
        var (heightDip, paddingDip, fontSize) = Metrics();
        var font = theme.GetFont((float)fontSize, FontStyle.Regular, DpiScale);
        var textSize = ElPainter.MeasureText(Text, font);
        var width = textSize.Width + ScaleDip(paddingDip * 2f);
        return new Size(Math.Max(ScaleDip(20), width), ScaleDip(heightDip));
    }

    private void ApplyMetrics()
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        var size = MeasureSize(Theme);
        if (Size != size)
        {
            Size = size;
        }
    }
}
