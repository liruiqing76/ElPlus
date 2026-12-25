using System.Windows;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// ElPlus 调色板：由主色 + 主题模式推导出全部语义颜色令牌。
/// 令牌命名与 Element Plus 的 CSS 变量一一对应（<c>--el-color-primary-light-3</c> → 令牌 <c>PrimaryLight3</c>，
/// 资源键 <c>ElBrushPrimaryLight3</c> / <c>ElColorPrimaryLight3</c>）。
/// </summary>
public sealed class ElPalette
{
    /// <summary>Element Plus 默认主色 #409EFF。</summary>
    public static readonly Color DefaultPrimary = FromHex("#409EFF");

    /// <summary>Element Plus 默认成功色 #67C23A。</summary>
    public static readonly Color DefaultSuccess = FromHex("#67C23A");

    /// <summary>Element Plus 默认警告色 #E6A23C。</summary>
    public static readonly Color DefaultWarning = FromHex("#E6A23C");

    /// <summary>Element Plus 默认危险色 #F56C6C。</summary>
    public static readonly Color DefaultDanger = FromHex("#F56C6C");

    /// <summary>Element Plus 默认信息色 #909399。</summary>
    public static readonly Color DefaultInfo = FromHex("#909399");

    /// <summary>深色主题推导浅色阶（light-3..9）时的混色基色，对应 Element Plus 的 #141414。</summary>
    public static readonly Color DarkMixBase = FromHex("#141414");

    private ElPalette(
        ElThemeMode mode,
        Color primary,
        Color success,
        Color warning,
        Color danger,
        Color info,
        IReadOnlyDictionary<string, Color> colors)
    {
        Mode = mode;
        PrimaryColor = primary;
        SuccessColor = success;
        WarningColor = warning;
        DangerColor = danger;
        InfoColor = info;
        Colors = colors;
    }

    /// <summary>该调色板所属的主题模式。</summary>
    public ElThemeMode Mode { get; }

    /// <summary>本调色板的主色（已按主题推导 light/dark 色阶）。</summary>
    public Color PrimaryColor { get; }

    /// <summary>本调色板的成功色。</summary>
    public Color SuccessColor { get; }

    /// <summary>本调色板的警告色。</summary>
    public Color WarningColor { get; }

    /// <summary>本调色板的危险色。</summary>
    public Color DangerColor { get; }

    /// <summary>本调色板的信息色。</summary>
    public Color InfoColor { get; }

    /// <summary>全部颜色令牌（键为不含前缀的令牌名，如 <c>PrimaryLight3</c>、<c>TextRegular</c>）。</summary>
    public IReadOnlyDictionary<string, Color> Colors { get; }

    /// <summary>按令牌名取色，未知令牌抛 <see cref="KeyNotFoundException"/>。</summary>
    public Color this[string token] =>
        Colors.TryGetValue(token, out var color)
            ? color
            : throw new KeyNotFoundException($"未知的调色板令牌: {token}");

    /// <summary>用默认语义色创建调色板。</summary>
    public static ElPalette Create(Color primary, ElThemeMode mode) =>
        Create(primary, DefaultSuccess, DefaultWarning, DefaultDanger, DefaultInfo, mode);

    /// <summary>用指定语义色创建调色板，并按 Element Plus 的 mix 公式推导浅色阶 / 深色阶。</summary>
    public static ElPalette Create(Color primary, Color success, Color warning, Color danger, Color info, ElThemeMode mode)
    {
        var colors = new Dictionary<string, Color>(StringComparer.Ordinal)
        {
            ["White"] = Color.FromRgb(0xFF, 0xFF, 0xFF),
            ["Black"] = Color.FromRgb(0x00, 0x00, 0x00),
        };

        if (mode == ElThemeMode.Light)
        {
            AddNeutrals(colors,
                textPrimary: "#303133", textRegular: "#606266", textSecondary: "#909399", textPlaceholder: "#A8ABB2", textDisabled: "#C0C4CC",
                border: "#DCDFE6", borderLight: "#E4E7ED", borderLighter: "#EBEEF5", borderExtraLight: "#F2F6FC",
                fill: "#F0F2F5", fillLight: "#F5F7FA", fillLighter: "#FAFAFA", fillExtraLight: "#FAFCFF",
                fillDark: "#EBEDF0",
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
                fillDark: "#424243",
                bgPage: "#0A0A0A", bgBase: "#141414", bgOverlay: "#1D1E1F",
                disabledBg: "#262727", disabledText: "#6C6E72", disabledBorder: "#414243",
                mask: "#CC000000", overlay: "#80000000");
        }

        // Element Plus SCSS：light-i = mix(white, color, i*10%)（浅色）/ mix(#141414, color, i*10%)（深色）；dark-2 = mix(black, color, 20%)（浅色）/ mix(white, color, 20%)（深色）
        var lightMixBase = mode == ElThemeMode.Light ? Colors_White : DarkMixBase;
        var darkMixBase = mode == ElThemeMode.Light ? Colors_Black : Colors_White;

        AddType(colors, "Primary", primary, lightMixBase, darkMixBase);
        AddType(colors, "Success", success, lightMixBase, darkMixBase);
        AddType(colors, "Warning", warning, lightMixBase, darkMixBase);
        AddType(colors, "Danger", danger, lightMixBase, darkMixBase);
        AddType(colors, "Info", info, lightMixBase, darkMixBase);

        return new ElPalette(mode, primary, success, warning, danger, info, colors);
    }

    /// <summary>
    /// 按主题定义生成调色板：先由种子色推导全部色阶，再依次应用主题的颜色覆盖（<see cref="ElThemeDefinition.ColorOverrides"/>）
    /// 与按模式覆盖（<see cref="ElThemeDefinition.ModeColorOverrides"/>）。
    /// </summary>
    public static ElPalette Create(ElThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        var success = theme.Success ?? DefaultSuccess;
        var warning = theme.Warning ?? DefaultWarning;
        var danger = theme.Danger ?? DefaultDanger;
        var info = theme.Info ?? DefaultInfo;
        var palette = Create(theme.Primary, success, warning, danger, info, theme.Mode);
        if (theme.ColorOverrides.Count == 0 && theme.ModeColorOverrides.Count == 0)
        {
            return palette;
        }

        var colors = new Dictionary<string, Color>(palette.Colors, StringComparer.Ordinal);
        ApplyOverrides(colors, theme.ColorOverrides);
        if (theme.ModeColorOverrides.TryGetValue(theme.Mode, out var modeOverrides))
        {
            ApplyOverrides(colors, modeOverrides);
        }

        return new ElPalette(theme.Mode, theme.Primary, success, warning, danger, info, colors);
    }

    private static void ApplyOverrides(Dictionary<string, Color> colors, IReadOnlyDictionary<string, Color> overrides)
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

    private static Color Colors_White => Color.FromRgb(0xFF, 0xFF, 0xFF);

    private static Color Colors_Black => Color.FromRgb(0x00, 0x00, 0x00);

    private static void AddNeutrals(
        Dictionary<string, Color> colors,
        string textPrimary, string textRegular, string textSecondary, string textPlaceholder, string textDisabled,
        string border, string borderLight, string borderLighter, string borderExtraLight,
        string fill, string fillLight, string fillLighter, string fillExtraLight, string fillDark,
        string bgPage, string bgBase, string bgOverlay,
        string disabledBg, string disabledText, string disabledBorder,
        string mask, string overlay)
    {
        colors["TextPrimary"] = FromHex(textPrimary);
        colors["TextRegular"] = FromHex(textRegular);
        colors["TextSecondary"] = FromHex(textSecondary);
        colors["TextPlaceholder"] = FromHex(textPlaceholder);
        colors["TextDisabled"] = FromHex(textDisabled);

        colors["Border"] = FromHex(border);
        colors["BorderLight"] = FromHex(borderLight);
        colors["BorderLighter"] = FromHex(borderLighter);
        colors["BorderExtraLight"] = FromHex(borderExtraLight);

        colors["Fill"] = FromHex(fill);
        colors["FillLight"] = FromHex(fillLight);
        colors["FillLighter"] = FromHex(fillLighter);
        colors["FillExtraLight"] = FromHex(fillExtraLight);
        // 按下态背景：比 Fill 深一档，对应 Element Plus 的 --el-fill-color-dark。
        colors["FillDark"] = FromHex(fillDark);

        colors["BgPage"] = FromHex(bgPage);
        colors["BgBase"] = FromHex(bgBase);
        colors["BgOverlay"] = FromHex(bgOverlay);

        colors["DisabledBg"] = FromHex(disabledBg);
        colors["DisabledText"] = FromHex(disabledText);
        colors["DisabledBorder"] = FromHex(disabledBorder);

        colors["Mask"] = FromHex(mask);
        colors["Overlay"] = FromHex(overlay);
    }

    private static void AddType(Dictionary<string, Color> colors, string name, Color baseColor, Color lightMixBase, Color darkMixBase)
    {
        colors[name] = baseColor;
        foreach (var step in new[] { 3, 5, 7, 8, 9 })
        {
            colors[$"{name}Light{step}"] = Mix(lightMixBase, baseColor, step / 10.0);
        }

        colors[$"{name}Dark2"] = Mix(darkMixBase, baseColor, 0.2);
    }

    /// <summary>
    /// 与 Sass <c>mix($a, $b, $weightOfA)</c> 等价的线性混色：<paramref name="weightOfA"/> 为 <paramref name="a"/> 的占比（0~1），四舍五入取整。
    /// </summary>
    public static Color Mix(Color a, Color b, double weightOfA)
    {
        weightOfA = Math.Clamp(weightOfA, 0, 1);
        static byte Blend(byte ca, byte cb, double wa) =>
            (byte)Math.Round(ca * wa + cb * (1 - wa), MidpointRounding.AwayFromZero);

        return Color.FromArgb(255, Blend(a.R, b.R, weightOfA), Blend(a.G, b.G, weightOfA), Blend(a.B, b.B, weightOfA));
    }

    /// <summary>解析 <c>#RRGGBB</c> 或 <c>#AARRGGBB</c>。</summary>
    public static Color FromHex(string hex)
    {
        if (string.IsNullOrWhiteSpace(hex))
        {
            throw new ArgumentException("颜色字符串不能为空。", nameof(hex));
        }

        var s = hex.Trim().TrimStart('#');
        if (s.Length == 6)
        {
            s = "FF" + s;
        }

        if (s.Length != 8 || !uint.TryParse(s, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out var value))
        {
            throw new FormatException($"无法解析颜色: {hex}");
        }

        return Color.FromArgb((byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value);
    }

    /// <summary>转为可并入 Application.Resources 的语义资源字典（每个令牌产出 <c>ElBrush*</c> 画刷与 <c>ElColor*</c> 颜色）。</summary>
    public ResourceDictionary ToResourceDictionary()
    {
        var dictionary = new ResourceDictionary();
        foreach (var (token, color) in Colors)
        {
            dictionary["ElColor" + token] = color;
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            dictionary["ElBrush" + token] = brush;
        }

        return dictionary;
    }
}
