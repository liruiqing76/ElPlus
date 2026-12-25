using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// 水印容器，对应 Element Plus 的 <c>el-watermark</c>。
/// 在背景上平铺倾斜文字水印，子控件绘制在其上。
/// </summary>
public class ElWatermark : Panel
{
    private string _watermarkText = "ElPlus";
    private float _rotate = -22f;
    private int _fontSize = 14;
    private int _gap = 100;
    private bool _enabled = true;

    /// <summary>初始化水印容器。</summary>
    public ElWatermark()
    {
        DoubleBuffered = true;
        BackColor = ElWinThemeManager.Current.Color("BgBase");
        ElWinThemeManager.ThemeChanged += OnGlobalThemeChanged;
    }

    /// <summary>水印文字，默认 “ElPlus”。等价于 Element Plus 的 <c>content</c>。</summary>
    [DefaultValue("ElPlus")]
    public string WatermarkText
    {
        get => _watermarkText;
        set
        {
            _watermarkText = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>水印文字（对齐 WPF ElWatermark 的 Text），与 <see cref="WatermarkText"/> 同义，默认 “ElPlus”。</summary>
    [DefaultValue("ElPlus")]
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public new string Text
    {
        get => WatermarkText;
        set => WatermarkText = value;
    }

    /// <summary>旋转角度（度），默认 -22。</summary>
    [DefaultValue(-22f)]
    public float Rotate
    {
        get => _rotate;
        set
        {
            _rotate = value;
            Invalidate();
        }
    }

    /// <summary>水印字号（DIP），默认 14。</summary>
    [DefaultValue(14)]
    public int FontSize
    {
        get => _fontSize;
        set
        {
            _fontSize = Math.Max(6, value);
            Invalidate();
        }
    }

    /// <summary>水印间距（DIP），默认 100。</summary>
    [DefaultValue(100)]
    public int Gap
    {
        get => _gap;
        set
        {
            _gap = Math.Max(24, value);
            Invalidate();
        }
    }

    /// <summary>是否显示水印，默认 true。</summary>
    [DefaultValue(true)]
    public bool WatermarkEnabled
    {
        get => _enabled;
        set
        {
            _enabled = value;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        base.OnPaintBackground(e);
        if (!WatermarkEnabled || string.IsNullOrEmpty(WatermarkText))
        {
            return;
        }

        var theme = ElWinThemeManager.ResolveFor(this);
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var scale = DeviceDpi <= 0 ? 1f : DeviceDpi / 96f;
        using var font = theme.CreateFont(FontSize, FontStyle.Regular, scale);
        using var brush = new SolidBrush(ElPainter.WithAlpha(theme.Color("TextSecondary"), 28));
        var step = (int)Math.Ceiling(Gap * scale);
        var state = g.Save();
        g.RotateTransform(Rotate);
        for (var y = -Height; y < Height * 2; y += step)
        {
            for (var x = -Width; x < Width * 2; x += step)
            {
                g.DrawString(WatermarkText, font, brush, x, y);
            }
        }

        g.Restore(state);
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
        BackColor = ElWinThemeManager.ResolveFor(this).Color("BgBase");
        Invalidate();
    }
}
