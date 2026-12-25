using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 原生自绘分割线，对应 Element Plus 的 <c>el-divider</c>。
/// 支持水平 / 垂直方向，以及水平分割线带文字与文字位置。
/// </summary>
public class ElDivider : ElControlBase
{
    private ElDividerDirection _direction = ElDividerDirection.Horizontal;
    private ElDividerContentPosition _contentPosition = ElDividerContentPosition.Center;

    /// <summary>初始化分割线。</summary>
    public ElDivider()
    {
        TabStop = false;
        Size = new Size(240, 24);
        AccessibleRole = AccessibleRole.Separator;
    }

    /// <summary>分割线方向，默认水平。</summary>
    [DefaultValue(ElDividerDirection.Horizontal)]
    public ElDividerDirection Direction
    {
        get => _direction;
        set
        {
            _direction = value;
            Invalidate();
        }
    }

    /// <summary>水平分割线上文字的位置，默认居中。</summary>
    [DefaultValue(ElDividerContentPosition.Center)]
    public ElDividerContentPosition ContentPosition
    {
        get => _contentPosition;
        set
        {
            _contentPosition = value;
            Invalidate();
        }
    }

    /// <summary>分割线线型，默认 <see cref="ElDividerBorderStyle.Solid"/>。</summary>
    [DefaultValue(ElDividerBorderStyle.Solid)]
    public ElDividerBorderStyle BorderStyle
    {
        get => _borderStyle;
        set
        {
            if (_borderStyle == value)
            {
                return;
            }

            _borderStyle = value;
            Invalidate();
        }
    }

    private ElDividerBorderStyle _borderStyle = ElDividerBorderStyle.Solid;

    /// <summary>内容变化时重绘。</summary>
    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        Invalidate();
    }

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var lineColor = theme.Color("Border");
        var thickness = ScaleF(1f);
        using var pen = new Pen(lineColor, thickness);
        if (BorderStyle == ElDividerBorderStyle.Dashed)
        {
            pen.DashStyle = DashStyle.Dash;
        }
        else if (BorderStyle == ElDividerBorderStyle.Dotted)
        {
            pen.DashStyle = DashStyle.Dot;
        }

        if (Direction == ElDividerDirection.Vertical)
        {
            var x = bounds.X + bounds.Width / 2f;
            g.DrawLine(pen, x, bounds.Y, x, bounds.Bottom);
            return;
        }

        var cy = bounds.Y + bounds.Height / 2f;
        if (string.IsNullOrEmpty(Text))
        {
            g.DrawLine(pen, bounds.X, cy, bounds.Right, cy);
            return;
        }

        using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        var textSize = TextRenderer.MeasureText(g, Text, font);
        var gap = ScaleF((float)theme.Scalar(ElTokenKeys.SpacingSm));
        var textWidth = Math.Min(textSize.Width, Math.Max(0, bounds.Width - gap * 2));
        float textLeft;

        switch (ContentPosition)
        {
            case ElDividerContentPosition.Left:
                textLeft = bounds.X + gap * 3;
                break;
            case ElDividerContentPosition.Right:
                textLeft = bounds.Right - gap * 3 - textWidth;
                break;
            default:
                textLeft = bounds.X + (bounds.Width - textWidth) / 2f;
                break;
        }

        var textRect = new RectangleF(textLeft, bounds.Y, textWidth, bounds.Height);
        g.DrawLine(pen, bounds.X, cy, Math.Max(bounds.X, textRect.X - gap), cy);
        g.DrawLine(pen, Math.Min(bounds.Right, textRect.Right + gap), cy, bounds.Right, cy);

        ElPainter.DrawText(
            g,
            Text,
            Rectangle.Round(textRect),
            font,
            theme.Color("TextRegular"),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
    }
}
