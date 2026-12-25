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
        DoubleBuffered = true;
        BackColor = ElWinThemeManager.Current.Color("BgBase");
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

        var bounds = new RectangleF(0, 0, Width, Height);
        var radius = (float)theme.Scalar(ElTokenKeys.CornerRadiusBase) * (DeviceDpi <= 0 ? 1f : DeviceDpi / 96f);
        var showShadow = Shadow == ElCardShadow.Always || (Shadow == ElCardShadow.Hover && _hovered);
        if (showShadow)
        {
            var shadowRect = new RectangleF(2, 3, Math.Max(0, Width - 4), Math.Max(0, Height - 4));
            ElPainter.FillRounded(g, shadowRect, radius, theme.Color("Fill"));
        }

        ElPainter.FillRounded(g, bounds, radius, theme.Color("BgBase"));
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
        using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeMedium), FontStyle.Bold, scale);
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
        BackColor = ElWinThemeManager.ResolveFor(this).Color("BgBase");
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
