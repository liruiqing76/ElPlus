using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 原生自绘徽标，对应 Element Plus 的 <c>el-badge</c>。
/// 支持数字徽标、上限折叠（<see cref="Max"/>）、圆点模式与隐藏。
/// </summary>
public class ElBadge : ElControlBase
{
    private int _value;
    private int _max = 99;
    private ElBadgeType _type = ElBadgeType.Danger;
    private bool _isDot;
    private bool _hidden;
    private bool _showZero = true;
    private Point _offset = Point.Empty;

    /// <summary>初始化徽标。</summary>
    public ElBadge()
    {
        TabStop = false;
        Size = new Size(24, 20);
        AccessibleRole = AccessibleRole.StaticText;
    }

    /// <summary>徽标数值，默认 0。</summary>
    [DefaultValue(0)]
    public int Value
    {
        get => _value;
        set
        {
            _value = value;
            UpdateBadgeSize();
            Invalidate();
        }
    }

    /// <summary>最大值，超过时显示 “{Max}+”，默认 99；小于等于 0 表示不限制。</summary>
    [DefaultValue(99)]
    public int Max
    {
        get => _max;
        set
        {
            _max = value;
            UpdateBadgeSize();
            Invalidate();
        }
    }

    /// <summary>徽标类型，默认 <see cref="ElBadgeType.Danger"/>。</summary>
    [DefaultValue(ElBadgeType.Danger)]
    public ElBadgeType Type
    {
        get => _type;
        set
        {
            _type = value;
            Invalidate();
        }
    }

    /// <summary>是否显示为小圆点，默认 false。</summary>
    [DefaultValue(false)]
    public bool IsDot
    {
        get => _isDot;
        set
        {
            _isDot = value;
            UpdateBadgeSize();
            Invalidate();
        }
    }

    /// <summary>是否隐藏徽标，默认 false。</summary>
    [DefaultValue(false)]
    public bool Hidden
    {
        get => _hidden;
        set
        {
            _hidden = value;
            Invalidate();
        }
    }

    /// <summary>数值为 0 时是否仍显示徽标，默认 true（对齐 Element Plus <c>show-zero</c>）。</summary>
    [DefaultValue(true)]
    public bool ShowZero
    {
        get => _showZero;
        set
        {
            if (_showZero == value)
            {
                return;
            }

            _showZero = value;
            Invalidate();
        }
    }

    /// <summary>
    /// 徽标相对默认位置的偏移（X / Y，DIP），默认 <see cref="Point.Empty"/>。
    /// 对应 Element Plus 的 <c>offset</c>。
    /// </summary>
    [DefaultValue(typeof(Point), "0, 0")]
    public Point Offset
    {
        get => _offset;
        set
        {
            if (_offset == value)
            {
                return;
            }

            _offset = value;
            Invalidate();
        }
    }

    /// <summary>当前展示文本：圆点或隐藏时为空，超过上限时为 “{Max}+”。</summary>
    [Browsable(false)]
    public string DisplayText => Hidden || IsDot
        ? string.Empty
        : Max > 0 && Value > Max ? $"{Max}+" : Value.ToString();

    /// <summary>角标显示值，对齐 WPF ElBadge.DisplayValue（与 <see cref="DisplayText"/> 等价）。</summary>
    [Browsable(false)]
    public string DisplayValue => DisplayText;

    /// <summary>
    /// 角标当前是否可见，对齐 WPF ElBadge.IsBadgeVisible：
    /// 隐藏时不可见；圆点模式恒可见；数字模式在 0 值且 <see cref="ShowZero"/> 为 false 时不可见。
    /// </summary>
    [Browsable(false)]
    public bool IsBadgeVisible => !Hidden && (IsDot || Value != 0 || ShowZero);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        UpdateBadgeSize();
    }

    protected override void OnThemeChanged()
    {
        UpdateBadgeSize();
        base.OnThemeChanged();
    }

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        if (Hidden)
        {
            return;
        }

        var height = bounds.Height;
        var background = theme.Color(Type.ToString());

        // Offset 为 DIP 偏移量，绘制前按 DPI 换算成像素。
        var offset = new SizeF(ScaleF(_offset.X), ScaleF(_offset.Y));
        if (IsDot)
        {
            var d = Math.Min(bounds.Width, height);
            var dot = new RectangleF(
                bounds.X + (bounds.Width - d) / 2f + offset.Width,
                bounds.Y + (bounds.Height - d) / 2f + offset.Height,
                d,
                d);
            ElPainter.FillRounded(g, dot, d / 2f, background);
            return;
        }

        var pill = new RectangleF(bounds.X + offset.Width, bounds.Y + offset.Height, bounds.Width, bounds.Height);
        ElPainter.FillRounded(g, pill, height / 2f, background);
        using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        ElPainter.DrawText(
            g,
            DisplayText,
            Rectangle.Round(pill),
            font,
            theme.Color("White"),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }

    private void UpdateBadgeSize()
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        var theme = Theme;
        var pillHeight = ScaleDip(18);
        var width = ScaleDip(18);
        if (!IsDot && !Hidden)
        {
            using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
            var textWidth = TextRenderer.MeasureText(DisplayText, font).Width;
            width = Math.Max(pillHeight, textWidth + ScaleDip(8));
        }
        else if (IsDot)
        {
            width = ScaleDip(8);
            pillHeight = width;
        }

        Size = new Size(width, pillHeight);
    }
}
