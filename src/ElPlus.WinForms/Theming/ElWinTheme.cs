using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>WinForms 渲染层使用的主题快照：把 Core 的 <see cref="ElTokenSnapshot"/> 转成 GDI+ 颜色与标量。</summary>
public sealed class ElWinTheme
{
    private readonly Dictionary<string, Color> _colors = new(StringComparer.Ordinal);

    /// <summary>按主题规格创建 WinForms 主题快照。</summary>
    public ElWinTheme(ElThemeSpec spec)
    {
        ArgumentNullException.ThrowIfNull(spec);
        Snapshot = new ElTokenSnapshot(spec);
        foreach (var (token, color) in Snapshot.Colors)
        {
            _colors[token] = System.Drawing.Color.FromArgb(color.A, color.R, color.G, color.B);
        }
    }

    /// <summary>Core 解析后的令牌快照。</summary>
    public ElTokenSnapshot Snapshot { get; }

    /// <summary>主题名。</summary>
    public string Name => Snapshot.Spec.Name;

    /// <summary>主题模式。</summary>
    public ElThemeMode Mode => Snapshot.Spec.Mode;

    /// <summary>按令牌名取颜色；未知令牌抛 <see cref="KeyNotFoundException"/>。</summary>
    public Color Color(string token) =>
        _colors.TryGetValue(token, out var color)
            ? color
            : throw new KeyNotFoundException($"未知的 WinForms 颜色令牌: {token}");

    /// <summary>取标量令牌（DIP）。</summary>
    public double Scalar(string key, double fallback = 0) => Snapshot.Scalar(key, fallback);

    /// <summary>取四边内边距令牌（DIP）。</summary>
    public ElThickness Thickness(string key, ElThickness? fallback = null) => Snapshot.Thickness(key, fallback);

    /// <summary>取指定档位的控件高度（DIP）。</summary>
    public double ControlHeight(ElSize size) => Snapshot.ControlHeight(size);

    /// <summary>取指定档位的按钮内边距（DIP）。</summary>
    public ElThickness ButtonPadding(ElSize size) => Snapshot.ButtonPadding(size);

    /// <summary>取指定档位的输入框内边距（DIP）。</summary>
    public ElThickness InputPadding(ElSize size) => Snapshot.InputPadding(size);

    /// <summary>取基础字体族。</summary>
    public string DefaultFontFamily => Snapshot.DefaultFontFamily;

    /// <summary>取等宽字体族。</summary>
    public string MonoFontFamily => Snapshot.MonoFontFamily;

    /// <summary>将 DIP 字号与字体族转为 GDI+ 字体（按 DPI 缩放，单位为像素）。</summary>
    public Font CreateFont(float dipSize, FontStyle style, float dpiScale, bool mono = false)
    {
        var family = mono ? MonoFontFamily : DefaultFontFamily;
        var pixel = Math.Max(1f, dipSize * dpiScale);
        return new Font(family, pixel, style, GraphicsUnit.Pixel);
    }
}
