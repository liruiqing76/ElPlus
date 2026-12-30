using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>WinForms 渲染层使用的主题快照：把 Core 的 <see cref="ElTokenSnapshot"/> 转成 GDI+ 颜色与标量。</summary>
public sealed class ElWinTheme : IDisposable
{
    private static readonly object FontPoolGate = new();
    private static readonly Dictionary<(string Family, float PixelSize, FontStyle Style), (Font Font, int RefCount)> FontPool = new();
    private static readonly Dictionary<string, string> ResolvedFamilyCache = new(StringComparer.Ordinal);

    private readonly Dictionary<string, Color> _colors = new(StringComparer.Ordinal);
    private readonly Dictionary<(string Family, float PixelSize, FontStyle Style), Font> _fontCache = new();
    private readonly string _resolvedDefaultFontFamily;
    private readonly string _resolvedMonoFontFamily;

    /// <summary>按主题规格创建 WinForms 主题快照。</summary>
    public ElWinTheme(ElThemeSpec spec)
    {
        ElGuard.ThrowIfNull(spec);
        Snapshot = new ElTokenSnapshot(spec);
        foreach (var (token, color) in Snapshot.Colors)
        {
            _colors[token] = System.Drawing.Color.FromArgb(color.A, color.R, color.G, color.B);
        }

        _resolvedDefaultFontFamily = ResolveFamily(DefaultFontFamily);
        _resolvedMonoFontFamily = ResolveFamily(MonoFontFamily);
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

    /// <summary>已解析为字面字体名的默认字体族（GDI+ 不支持逗号回退列表）。</summary>
    internal string ResolvedDefaultFontFamily => _resolvedDefaultFontFamily;

    /// <summary>已解析为字面字体名的等宽字体族（GDI+ 不支持逗号回退列表）。</summary>
    internal string ResolvedMonoFontFamily => _resolvedMonoFontFamily;

    /// <summary>将 DIP 字号与字体族转为 GDI+ 字体（按 DPI 缩放，单位为像素）。</summary>
    /// <remarks>返回新实例，调用方拥有所有权并负责释放；仅需在绘制期间复用的高频路径请改用 <see cref="GetFont"/>。</remarks>
    public Font CreateFont(float dipSize, FontStyle style, float dpiScale, bool mono = false)
    {
        var family = mono ? _resolvedMonoFontFamily : _resolvedDefaultFontFamily;
        var pixel = Math.Max(1f, dipSize * dpiScale);
        return new Font(family, pixel, style, GraphicsUnit.Pixel);
    }

    /// <summary>按（字体族、像素字号、样式）缓存并复用字体实例，避免高频重绘持续创建 / 销毁 GDI 字体。</summary>
    /// <param name="dipSize">DIP 字号（随主题令牌解析）。</param>
    /// <param name="style">字体样式。</param>
    /// <param name="dpiScale">DPI 缩放比例（96 DPI = 1）。</param>
    /// <param name="mono">是否使用等宽字体族。</param>
    /// <returns>由当前 <see cref="ElWinTheme"/> 实例持有的共享字体，调用方不得释放；主题切换后新主题使用自己的缓存。</returns>
    internal Font GetFont(float dipSize, FontStyle style, float dpiScale, bool mono = false)
    {
        var family = mono ? _resolvedMonoFontFamily : _resolvedDefaultFontFamily;
        var pixel = Math.Max(1f, dipSize * dpiScale);
        var key = (family, pixel, style);
        if (_fontCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        // 全局按字体参数引用计数复用：新旧主题若字体参数相同会共享同一实例，
        // 旧主题释放时只递减引用计数，不会释放仍被主题或控件引用的字体（WinForms 控件对等价字体的赋值是空操作）。
        Font font;
        lock (FontPoolGate)
        {
            if (FontPool.TryGetValue(key, out var entry))
            {
                font = entry.Font;
                FontPool[key] = (font, entry.RefCount + 1);
            }
            else
            {
                font = new Font(family, pixel, style, GraphicsUnit.Pixel);
                FontPool[key] = (font, 1);
            }
        }

        _fontCache[key] = font;
        return font;
    }

    /// <summary>释放当前主题缓存的 GDI+ 字体引用；引用计数归零时释放字体。</summary>
    public void Dispose()
    {
        lock (FontPoolGate)
        {
            foreach (var pair in _fontCache)
            {
                if (!FontPool.TryGetValue(pair.Key, out var entry) || !ReferenceEquals(entry.Font, pair.Value))
                {
                    continue;
                }

                if (entry.RefCount <= 1)
                {
                    FontPool.Remove(pair.Key);
                    entry.Font.Dispose();
                }
                else
                {
                    FontPool[pair.Key] = (entry.Font, entry.RefCount - 1);
                }
            }
        }

        _fontCache.Clear();
    }

    /// <summary>解析 <c>FontFamily</c> 令牌中的逗号回退列表，取首个本机已安装的字体族名。</summary>
    private static string ResolveFamily(string requested)
    {
        if (string.IsNullOrWhiteSpace(requested))
        {
            return FontFamily.GenericSansSerif.Name;
        }

        lock (FontPoolGate)
        {
            if (ResolvedFamilyCache.TryGetValue(requested, out var cached))
            {
                return cached;
            }
        }

        var resolved = FontFamily.GenericSansSerif.Name;
        foreach (var candidate in requested.Split(','))
        {
            var name = candidate.Trim();
            if (name.Length == 0)
            {
                continue;
            }

            try
            {
                using var family = new FontFamily(name);
                resolved = family.Name;
                break;
            }
            catch (ArgumentException)
            {
                // 本机未安装该候选字体族，继续尝试回退列表中的下一项。
            }
        }

        lock (FontPoolGate)
        {
            ResolvedFamilyCache[requested] = resolved;
        }

        return resolved;
    }
}
