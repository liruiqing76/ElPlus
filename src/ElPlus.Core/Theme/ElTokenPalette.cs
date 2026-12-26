namespace ElPlus;

/// <summary>
/// 跨 UI 框架共用的调色板：由主色 / 语义色与主题模式推导全部语义颜色令牌。
/// 令牌命名与 Element Plus 的 CSS 变量以及 WPF 侧 <c>ElPalette</c> 保持一致。
/// </summary>
public sealed class ElTokenPalette
{
    /// <summary>Element Plus 默认主色 #409EFF。</summary>
    public static readonly ElColor DefaultPrimary = ElColor.FromHex("#409EFF");

    /// <summary>默认成功色。</summary>
    public static readonly ElColor DefaultSuccess = ElColor.FromHex("#67C23A");

    /// <summary>默认警告色。</summary>
    public static readonly ElColor DefaultWarning = ElColor.FromHex("#E6A23C");

    /// <summary>默认危险色。</summary>
    public static readonly ElColor DefaultDanger = ElColor.FromHex("#F56C6C");

    /// <summary>默认信息色。</summary>
    public static readonly ElColor DefaultInfo = ElColor.FromHex("#909399");

    /// <summary>深色模式混色基色。</summary>
    public static readonly ElColor DarkMixBase = ElColor.FromHex("#141414");

    private ElTokenPalette(
        ElThemeMode mode,
        ElColor primary,
        ElColor success,
        ElColor warning,
        ElColor danger,
        ElColor info,
        IReadOnlyDictionary<string, ElColor> colors)
    {
        Mode = mode;
        Primary = primary;
        Success = success;
        Warning = warning;
        Danger = danger;
        Info = info;
        Colors = colors;
    }

    /// <summary>主题模式。</summary>
    public ElThemeMode Mode { get; }

    /// <summary>主色。</summary>
    public ElColor Primary { get; }

    /// <summary>成功色。</summary>
    public ElColor Success { get; }

    /// <summary>警告色。</summary>
    public ElColor Warning { get; }

    /// <summary>危险色。</summary>
    public ElColor Danger { get; }

    /// <summary>信息色。</summary>
    public ElColor Info { get; }

    /// <summary>全部颜色令牌（键为不含前缀的令牌名）。</summary>
    public IReadOnlyDictionary<string, ElColor> Colors { get; }

    /// <summary>按令牌名取色，未知令牌抛 <see cref="KeyNotFoundException"/>。</summary>
    public ElColor this[string token] =>
        Colors.TryGetValue(token, out var color)
            ? color
            : throw new KeyNotFoundException($"未知的调色板令牌: {token}");

    /// <summary>用默认语义色创建调色板。</summary>
    public static ElTokenPalette Create(ElColor primary, ElThemeMode mode) =>
        Create(primary, DefaultSuccess, DefaultWarning, DefaultDanger, DefaultInfo, mode);

    /// <summary>用指定语义色创建调色板，并按 Element Plus 的 mix 公式推导浅色阶 / 深色阶。</summary>
    public static ElTokenPalette Create(ElColor primary, ElColor success, ElColor warning, ElColor danger, ElColor info, ElThemeMode mode)
    {
        var colors = new Dictionary<string, ElColor>(StringComparer.Ordinal)
        {
            ["White"] = new ElColor(255, 255, 255, 255),
            ["Black"] = new ElColor(255, 0, 0, 0),
        };

        if (mode == ElThemeMode.Light)
        {
            AddNeutrals(colors,
                textPrimary: "#303133", textRegular: "#606266", textSecondary: "#909399", textPlaceholder: "#A8ABB2", textDisabled: "#C0C4CC",
                border: "#DCDFE6", borderLight: "#E4E7ED", borderLighter: "#EBEEF5", borderExtraLight: "#F2F6FC",
                fill: "#F0F2F5", fillLight: "#F5F7FA", fillLighter: "#FAFAFA", fillExtraLight: "#FAFCFF",
                bgPage: "#F2F3F5", bgBase: "#FFFFFF", bgOverlay: "#FFFFFF",
                disabledBg: "#F5F7FA", disabledText: "#A8ABB2", disabledBorder: "#E4E7ED",
                mask: "#E6FFFFFF", overlay: "#80000000");
        }
        else
        {
            AddNeutrals(colors,
                textPrimary: "#E5EAF3", textRegular: "#CFD3DC", textSecondary: "#A3A6AD", textPlaceholder: "#8D9095", textDisabled: "#6C6E72",
                border: "#4C4D4F", borderLight: "#414243", borderLighter: "#363637", borderExtraLight: "#2B2B2C",
                fill: "#303030", fillLight: "#262727", fillLighter: "#1D1D1D", fillExtraLight: "#191919",
                bgPage: "#0A0A0A", bgBase: "#141414", bgOverlay: "#1D1E1F",
                disabledBg: "#262727", disabledText: "#6C6E72", disabledBorder: "#414243",
                mask: "#CC000000", overlay: "#80000000");
        }

        var lightMixBase = mode == ElThemeMode.Light ? colors["White"] : DarkMixBase;
        var darkMixBase = mode == ElThemeMode.Light ? colors["Black"] : colors["White"];
        AddType(colors, "Primary", primary, lightMixBase, darkMixBase);
        AddType(colors, "Success", success, lightMixBase, darkMixBase);
        AddType(colors, "Warning", warning, lightMixBase, darkMixBase);
        AddType(colors, "Danger", danger, lightMixBase, darkMixBase);
        AddType(colors, "Info", info, lightMixBase, darkMixBase);

        return new ElTokenPalette(mode, primary, success, warning, danger, info, colors);
    }

    /// <summary>按主题规格生成调色板并应用颜色覆盖。</summary>
    /// <param name="theme">主题规格。</param>
    public static ElTokenPalette Create(ElThemeSpec theme)
    {
        ElGuard.ThrowIfNull(theme);
        var palette = Create(
            theme.Primary ?? DefaultPrimary,
            theme.Success ?? DefaultSuccess,
            theme.Warning ?? DefaultWarning,
            theme.Danger ?? DefaultDanger,
            theme.Info ?? DefaultInfo,
            theme.Mode);

        if (theme.ColorOverrides.Count == 0 && theme.ModeColorOverrides.Count == 0)
        {
            return palette;
        }

        var colors = new Dictionary<string, ElColor>(StringComparer.Ordinal);
        foreach (var pair in palette.Colors)
        {
            colors.Add(pair.Key, pair.Value);
        }
        ApplyOverrides(colors, theme.ColorOverrides);
        if (theme.ModeColorOverrides.TryGetValue(theme.Mode, out var modeOverrides))
        {
            ApplyOverrides(colors, modeOverrides);
        }

        return new ElTokenPalette(
            theme.Mode,
            theme.Primary ?? DefaultPrimary,
            theme.Success ?? DefaultSuccess,
            theme.Warning ?? DefaultWarning,
            theme.Danger ?? DefaultDanger,
            theme.Info ?? DefaultInfo,
            colors);
    }

    private static void ApplyOverrides(Dictionary<string, ElColor> colors, IReadOnlyDictionary<string, ElColor> overrides)
    {
        foreach (var (token, color) in overrides)
        {
            if (!colors.ContainsKey(token))
            {
                throw new KeyNotFoundException($"未知的颜色令牌: {token}");
            }

            colors[token] = color;
        }
    }

    private static void AddNeutrals(
        Dictionary<string, ElColor> colors,
        string textPrimary, string textRegular, string textSecondary, string textPlaceholder, string textDisabled,
        string border, string borderLight, string borderLighter, string borderExtraLight,
        string fill, string fillLight, string fillLighter, string fillExtraLight,
        string bgPage, string bgBase, string bgOverlay,
        string disabledBg, string disabledText, string disabledBorder,
        string mask, string overlay)
    {
        colors["TextPrimary"] = ElColor.FromHex(textPrimary);
        colors["TextRegular"] = ElColor.FromHex(textRegular);
        colors["TextSecondary"] = ElColor.FromHex(textSecondary);
        colors["TextPlaceholder"] = ElColor.FromHex(textPlaceholder);
        colors["TextDisabled"] = ElColor.FromHex(textDisabled);

        colors["Border"] = ElColor.FromHex(border);
        colors["BorderLight"] = ElColor.FromHex(borderLight);
        colors["BorderLighter"] = ElColor.FromHex(borderLighter);
        colors["BorderExtraLight"] = ElColor.FromHex(borderExtraLight);

        colors["Fill"] = ElColor.FromHex(fill);
        colors["FillLight"] = ElColor.FromHex(fillLight);
        colors["FillLighter"] = ElColor.FromHex(fillLighter);
        colors["FillExtraLight"] = ElColor.FromHex(fillExtraLight);

        colors["BgPage"] = ElColor.FromHex(bgPage);
        colors["BgBase"] = ElColor.FromHex(bgBase);
        colors["BgOverlay"] = ElColor.FromHex(bgOverlay);

        colors["DisabledBg"] = ElColor.FromHex(disabledBg);
        colors["DisabledText"] = ElColor.FromHex(disabledText);
        colors["DisabledBorder"] = ElColor.FromHex(disabledBorder);

        colors["Mask"] = ElColor.FromHex(mask);
        colors["Overlay"] = ElColor.FromHex(overlay);
    }

    private static void AddType(Dictionary<string, ElColor> colors, string name, ElColor baseColor, ElColor lightMixBase, ElColor darkMixBase)
    {
        colors[name] = baseColor;
        foreach (var step in new[] { 3, 5, 7, 8, 9 })
        {
            colors[$"{name}Light{step}"] = ElColor.Mix(lightMixBase, baseColor, step / 10.0);
        }

        colors[$"{name}Dark2"] = ElColor.Mix(darkMixBase, baseColor, 0.2);
    }
}
