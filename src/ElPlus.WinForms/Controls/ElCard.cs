using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// 卡片容器，对应 Element Plus 的 <c>el-card</c>。
/// 支持标题、阴影策略与主题令牌内边距；子控件放入内容区。
/// </summary>
public class ElCard : Panel
{
    private string? _header;
    private ElCardShadow _shadow = ElCardShadow.Hover;
    private bool _hovered;

    /// <summary>初始化卡片。</summary>
    public ElCard()
    {
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.SupportsTransparentBackColor,
            true);
        DoubleBuffered = true;
        BackColor = Color.Transparent;
        Padding = new Padding(20, 18, 20, 18);
        ElWinThemeManager.ThemeChanged += OnGlobalThemeChanged;
    }

    /// <summary>卡片标题；为空串或 null 时不显示标题区，默认 null。</summary>
    [DefaultValue(null)]
    public string? Header
    {
        get => _header;
        set
        {
            _header = value;
            UpdatePadding();
            Invalidate();
        }
    }

    /// <summary>阴影策略，默认 <see cref="ElCardShadow.Hover"/>。</summary>
    [DefaultValue(ElCardShadow.Hover)]
    public ElCardShadow Shadow
    {
        get => _shadow;
        set
        {
            _shadow = value;
            Invalidate();
        }
    }

    /// <summary>卡片内边距（DIP）；默认使用主题卡片内边距令牌。</summary>
    [Browsable(false)]
    public Padding TokenPadding
    {
        get
        {
            var theme = ElWinThemeManager.ResolveFor(this);
            var t = theme.Thickness(ElTokenKeys.CardPadding);
            var scale = DeviceDpi <= 0 ? 1f : DeviceDpi / 96f;
            int S(double v) => Math.Max(0, (int)Math.Round(v * scale));
            return new Padding(S(t.Left), S(t.Top), S(t.Right), S(t.Bottom));
        }
    }

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        UpdatePadding();
        ApplyThemeColors();
    }

    /// <inheritdoc />
    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _hovered = true;
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hovered = false;
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        base.OnPaintBackground(e);
        var theme = ElWinThemeManager.ResolveFor(this);
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        var scale = DeviceDpi <= 0 ? 1f : DeviceDpi / 96f;
        var gap = (float)Math.Round(4 * scale);
        var bounds = new RectangleF(0, 0, Math.Max(0, Width - gap), Math.Max(0, Height - gap));
        if (bounds.Width <= 1 || bounds.Height <= 1)
        {
            return;
        }

        var radius = (float)theme.Scalar(ElTokenKeys.CornerRadiusLarge) * scale;
        var showShadow = Shadow == ElCardShadow.Always || (Shadow == ElCardShadow.Hover && _hovered);
        if (showShadow)
        {
            // 用多层低透明度圆角填充近似柔和投影（对应 WPF ElCardShadow / ElCardShadowHover 的分级阴影）。
            var shadow = theme.Color("Black");
            var alphas = _hovered && Shadow == ElCardShadow.Hover
                ? new[] { 0, 7, 12, 18, 26 }
                : new[] { 0, 5, 8, 13, 20 };
            for (var i = 4; i >= 1; i--)
            {
                var spread = i * 1.15f * scale;
                var shadowRect = new RectangleF(bounds.X + 0.5f, bounds.Y + gap - 1f, bounds.Width - 1f, bounds.Height);
                shadowRect.Inflate(spread, spread);
                ElPainter.FillRounded(g, shadowRect, radius + spread, ElPainter.WithAlpha(shadow, alphas[i]));
            }
        }

        ElPainter.FillRounded(g, bounds, radius, theme.Color("BgBase"));
        var highlightAlpha = theme.Mode == ElThemeMode.Dark ? 24 : 150;
        using var highlight = new Pen(ElPainter.WithAlpha(theme.Color("White"), highlightAlpha), 1f);
        g.DrawLine(highlight, bounds.Left + radius, bounds.Top + 0.5f, bounds.Right - radius, bounds.Top + 0.5f);
        ElPainter.DrawRounded(g, bounds, radius, theme.Color("BorderLight"), 1f);
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (string.IsNullOrEmpty(Header))
        {
            return;
        }

        var theme = ElWinThemeManager.ResolveFor(this);
        var scale = DeviceDpi <= 0 ? 1f : DeviceDpi / 96f;
        var padding = TokenPadding;
        var height = (int)Math.Ceiling(28 * scale);
        var font = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeMedium), FontStyle.Bold, scale);
        ElPainter.DrawText(
            e.Graphics,
            Header,
            new Rectangle(padding.Left, padding.Top, Math.Max(0, Width - padding.Horizontal), height),
            font,
            theme.Color("TextPrimary"),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        using var pen = new Pen(theme.Color("BorderLight"));
        var lineY = padding.Top + height + (int)Math.Round(4 * scale);
        e.Graphics.DrawLine(pen, padding.Left, lineY, Width - padding.Right, lineY);
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ElWinThemeManager.ThemeChanged -= OnGlobalThemeChanged;
        }

        base.Dispose(disposing);
    }

    private void OnGlobalThemeChanged(object? sender, EventArgs e)
    {
        ApplyThemeColors();
        Invalidate();
    }

    private void ApplyThemeColors()
    {
        if (BackColor != Color.Transparent)
        {
            BackColor = Color.Transparent;
        }
    }

    private void UpdatePadding()
    {
        var basePadding = TokenPadding;
        if (string.IsNullOrEmpty(Header))
        {
            Padding = basePadding;
            return;
        }

        var scale = DeviceDpi <= 0 ? 1f : DeviceDpi / 96f;
        var headerHeight = (int)Math.Ceiling((28 + 8) * scale);
        Padding = new Padding(basePadding.Left, basePadding.Top + headerHeight, basePadding.Right, basePadding.Bottom);
    }
}
