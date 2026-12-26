using System.Drawing;
using System.Drawing.Drawing2D;

namespace ElPlus.WinForms;

/// <summary>WinForms 自绘工具：圆角路径、填充 / 描边、焦点环与文本绘制。</summary>
public static class ElPainter
{
    /// <summary>创建圆角矩形路径；半径会按短边一半钳制。</summary>
    public static GraphicsPath RoundedRect(RectangleF rect, float radius)
    {
        var path = new GraphicsPath();
        var r = Math.Min(radius, Math.Min(rect.Width, rect.Height) / 2f);
        if (r <= 0.5f)
        {
            path.AddRectangle(rect);
            return path;
        }

        var d = r * 2f;
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    /// <summary>填充圆角矩形。</summary>
    public static void FillRounded(Graphics g, RectangleF rect, float radius, Color color)
    {
        using var path = RoundedRect(rect, radius);
        using var brush = new SolidBrush(color);
        g.FillPath(brush, path);
    }

    /// <summary>描边圆角矩形（线宽为像素，向内收缩半线宽避免裁切）。</summary>
    public static void DrawRounded(Graphics g, RectangleF rect, float radius, Color color, float width = 1f)
    {
        var inset = width / 2f;
        var r = new RectangleF(rect.X + inset, rect.Y + inset, Math.Max(0, rect.Width - width), Math.Max(0, rect.Height - width));
        using var path = RoundedRect(r, Math.Max(0, radius - inset));
        using var pen = new Pen(color, width) { Alignment = PenAlignment.Center };
        g.DrawPath(pen, path);
    }

    /// <summary>绘制键盘焦点环。</summary>
    public static void DrawFocusRing(Graphics g, RectangleF rect, float radius, Color color, float width = 2f)
    {
        var inset = width / 2f;
        var r = new RectangleF(rect.X + inset, rect.Y + inset, Math.Max(0, rect.Width - width), Math.Max(0, rect.Height - width));
        using var path = RoundedRect(r, Math.Max(0, radius - inset));
        using var pen = new Pen(color, width) { Alignment = PenAlignment.Center };
        g.DrawPath(pen, path);
    }

    /// <summary>在矩形区域内绘制单行文本。</summary>
    public static void DrawText(Graphics g, string? text, Rectangle bounds, Font font, Color color, TextFormatFlags flags)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        TextRenderer.DrawText(g, text, font, bounds, color, flags);
    }

    /// <summary>测量单行文本尺寸。</summary>
    public static Size MeasureText(string? text, Font font) =>
        string.IsNullOrEmpty(text) ? Size.Empty : TextRenderer.MeasureText(text, font);

    /// <summary>为颜色附加透明度（0–255）。</summary>
    public static Color WithAlpha(Color color, int alpha) =>
        Color.FromArgb(ElMath.Clamp(alpha, 0, 255), color.R, color.G, color.B);

    /// <summary>在两个主题颜色之间做线性插值，用于动效（如骨架屏脉动）；<paramref name="t"/> 会钳制到 [0,1]。</summary>
    public static Color Blend(Color from, Color to, float t)
    {
        var k = ElMath.Clamp(t, 0f, 1f);
        return Color.FromArgb(
            (int)Math.Round(from.A + (to.A - from.A) * k),
            (int)Math.Round(from.R + (to.R - from.R) * k),
            (int)Math.Round(from.G + (to.G - from.G) * k),
            (int)Math.Round(from.B + (to.B - from.B) * k));
    }
}
