using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 原生自绘标签，对应 Element Plus 的 <c>el-tag</c>。
/// </summary>
public class ElTag : ElControlBase
{
    private ElTagType _type = ElTagType.Primary;
    private bool _closable;
    private RectangleF _closeRect;

    /// <summary>初始化标签。</summary>
    public ElTag()
    {
        AccessibleRole = AccessibleRole.StaticText;
    }

    /// <summary>标签类型，默认 <see cref="ElTagType.Primary"/>。</summary>
    [DefaultValue(ElTagType.Primary)]
    public ElTagType Type
    {
        get => _type;
        set
        {
            _type = value;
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
            _closable = value;
            Invalidate();
        }
    }

    /// <summary>点击关闭按钮时触发。</summary>
    public event EventHandler? Close;

    /// <summary>鼠标左键点击标签时触发（点击关闭按钮不触发）；对齐 WPF ElTag.Click。</summary>
#pragma warning disable CS0108 // 有意隐藏 Control.Click：排除关闭按钮区域的点击语义。
    public event EventHandler? Click;
#pragma warning restore CS0108

    private ElTagEffect _effect = ElTagEffect.Light;
    private bool _hit;
    private bool _round;

    /// <summary>标签配色方案，默认 <see cref="ElTagEffect.Light"/>。</summary>
    [DefaultValue(ElTagEffect.Light)]
    public ElTagEffect Effect
    {
        get => _effect;
        set
        {
            if (_effect == value)
            {
                return;
            }

            _effect = value;
            Invalidate();
        }
    }

    /// <summary>是否高亮边框（边框取类型色），默认 false。</summary>
    [DefaultValue(false)]
    public bool Hit
    {
        get => _hit;
        set
        {
            if (_hit == value)
            {
                return;
            }

            _hit = value;
            Invalidate();
        }
    }

    /// <summary>是否为胶囊圆角（圆角取高度的一半），默认 false。</summary>
    [DefaultValue(false)]
    public bool Round
    {
        get => _round;
        set
        {
            if (_round == value)
            {
                return;
            }

            _round = value;
            Invalidate();
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyTokenHeight();
    }

    protected override void OnControlSizeChanged()
    {
        ApplyTokenHeight();
    }

    protected override void OnThemeChanged()
    {
        ApplyTokenHeight();
        base.OnThemeChanged();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!Enabled || e.Button != MouseButtons.Left)
        {
            return;
        }

        if (Closable && _closeRect.Contains(e.Location))
        {
            Close?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            Click?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var token = Type.ToString();
        Color background;
        Color border;
        Color foreground;
        if (!Enabled)
        {
            background = theme.Color("DisabledBg");
            border = theme.Color("DisabledBorder");
            foreground = theme.Color("DisabledText");
        }
        else
        {
            // Effect 决定配色层次：Light 浅底深字、Dark 深底浅字、Plain 无底仅描边。
            switch (Effect)
            {
                case ElTagEffect.Dark:
                    background = theme.Color(token);
                    border = background;
                    foreground = theme.Color("White");
                    break;
                case ElTagEffect.Plain:
                    background = Color.Transparent;
                    border = Hit ? theme.Color(token) : theme.Color(token + "Light5");
                    foreground = theme.Color(token);
                    break;
                default:
                    background = theme.Color(token + "Light9");
                    border = Hit ? theme.Color(token) : theme.Color(token + "Light8");
                    foreground = theme.Color(token);
                    break;
            }
        }

        if (!Enabled && Hit)
        {
            border = theme.Color("DisabledBorder");
        }

        var radius = Round
            ? Math.Min(bounds.Width, bounds.Height) / 2f
            : ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusSmall));

        if (background.A > 0)
        {
            ElPainter.FillRounded(g, bounds, radius, background);
        }

        ElPainter.DrawRounded(g, bounds, radius, border, 1f);

        var fontSize = EffectiveSize switch
        {
            ElSize.Small => theme.Scalar(ElTokenKeys.FontSizeExtraSmall),
            ElSize.Large => theme.Scalar(ElTokenKeys.FontSizeBase),
            _ => theme.Scalar(ElTokenKeys.FontSizeSmall),
        };
        using var font = theme.CreateFont((float)fontSize, FontStyle.Regular, DpiScale);

        var closeSize = ScaleDip(14);
        _closeRect = Closable
            ? new RectangleF(bounds.Right - closeSize - ScaleDip(4), bounds.Y + (bounds.Height - closeSize) / 2f, closeSize, closeSize)
            : RectangleF.Empty;

        var textRect = Rectangle.Round(bounds);
        if (Closable)
        {
            textRect = new Rectangle(textRect.X + ScaleDip(2), textRect.Y, Math.Max(0, textRect.Width - closeSize - ScaleDip(4)), textRect.Height);
        }

        ElPainter.DrawText(
            g,
            Text,
            textRect,
            font,
            foreground,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

        if (Closable)
        {
            var closeFontSize = Math.Max(8f, (float)(fontSize - 2));
            using var closeFont = theme.CreateFont(closeFontSize, FontStyle.Regular, DpiScale);
            ElPainter.DrawText(
                g,
                "×",
                Rectangle.Round(_closeRect),
                closeFont,
                foreground,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    private void ApplyTokenHeight()
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        var height = EffectiveSize switch
        {
            ElSize.Small => 20d,
            ElSize.Large => 28d,
            _ => 24d,
        };
        Height = ScaleDip((float)height);
    }
}
