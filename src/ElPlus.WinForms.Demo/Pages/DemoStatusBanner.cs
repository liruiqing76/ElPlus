using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace ElPlus.WinForms.Demo.Pages;

/// <summary>Demo 页面顶部的统一状态横幅：圆角浅色底、语义图标与主色强调，替代原始的裸文本 Label。</summary>
internal sealed class DemoStatusBanner : Control
{
    private readonly Font _font;
    private string _text;

    public DemoStatusBanner(string text)
    {
        _text = text;
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.SupportsTransparentBackColor,
            true);
        BackColor = Color.Transparent;
        Height = 42;
        Margin = new Padding(0, 0, 0, 14);
        TabStop = false;
        AccessibleRole = AccessibleRole.StatusBar;
        _font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
    }

    [AllowNull]
    public override string Text
    {
        get => _text;
        set
        {
            var next = value ?? string.Empty;
            if (string.Equals(_text, next, StringComparison.Ordinal))
            {
                return;
            }

            _text = next;
            AccessibleName = next;
            Invalidate();
        }
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        // 透明底：由父容器（页面 BgPage）提供背景，避免 GDI+ 矩形底与卡片投影之间出现色块。
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var theme = ElWinThemeManager.ResolveFor(this);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(theme.Color("BgPage"));

        var bounds = new RectangleF(0.5f, 0.5f, Math.Max(0, Width - 1f), Math.Max(0, Height - 1f));
        var radius = (float)theme.Scalar(ElTokenKeys.CornerRadiusBase) + 2f;
        ElPainter.FillRounded(g, bounds, radius, theme.Color("PrimaryLight9"));
        ElPainter.DrawRounded(g, bounds, radius, theme.Color("PrimaryLight7"), 1f);

        var iconRect = new RectangleF(14f, (Height - 16f) / 2f, 16f, 16f);
        ElIcon.DrawIcon(g, "info-filled", iconRect, theme.Color("Primary"));

        var textRect = new Rectangle(38, 0, Math.Max(0, Width - 52), Height);
        ElPainter.DrawText(
            g,
            _text,
            textRect,
            _font,
            theme.Color("TextPrimary"),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _font.Dispose();
        }

        base.Dispose(disposing);
    }
}
