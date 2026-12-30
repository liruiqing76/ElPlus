namespace ElPlus;

/// <summary>
/// 解析后的主题令牌快照：包含调色板、字体族、字号、控件高度、圆角、间距与内边距。
/// UI 层读取本快照并缓存为自己的画刷 / 字体 / 画笔对象。
/// </summary>
public sealed class ElTokenSnapshot
{
    private static readonly Dictionary<string, double> DefaultScalars = new(StringComparer.Ordinal)
    {
        [ElTokenKeys.FontSizeExtraLarge] = 20,
        [ElTokenKeys.FontSizeLarge] = 18,
        [ElTokenKeys.FontSizeMedium] = 16,
        [ElTokenKeys.FontSizeBase] = 14,
        [ElTokenKeys.FontSizeSmall] = 13,
        [ElTokenKeys.FontSizeExtraSmall] = 12,
        [ElTokenKeys.ControlHeightSmall] = 24,
        [ElTokenKeys.ControlHeightDefault] = 32,
        [ElTokenKeys.ControlHeightLarge] = 40,
        [ElTokenKeys.CornerRadiusSmall] = 2,
        [ElTokenKeys.CornerRadiusBase] = 4,
        [ElTokenKeys.CornerRadiusLarge] = 8,
        [ElTokenKeys.CornerRadiusRound] = 20,
        [ElTokenKeys.SpacingXs] = 4,
        [ElTokenKeys.SpacingSm] = 8,
        [ElTokenKeys.SpacingMd] = 12,
        [ElTokenKeys.SpacingLg] = 16,
        [ElTokenKeys.SpacingXl] = 20,
        [ElTokenKeys.SpacingXxl] = 24,
        [ElTokenKeys.IconSizeSmall] = 14,
        [ElTokenKeys.IconSizeDefault] = 16,
        [ElTokenKeys.IconSizeLarge] = 18,
        [ElTokenKeys.IconSpinDuration] = 1000,
    };

    private static readonly Dictionary<string, ElThickness> DefaultThicknesses = new(StringComparer.Ordinal)
    {
        [ElTokenKeys.ButtonPaddingSmall] = new ElThickness(11, 0),
        [ElTokenKeys.ButtonPaddingDefault] = new ElThickness(15, 0),
        [ElTokenKeys.ButtonPaddingLarge] = new ElThickness(19, 0),
        [ElTokenKeys.InputPaddingSmall] = new ElThickness(7, 0),
        [ElTokenKeys.InputPaddingDefault] = new ElThickness(11, 0),
        [ElTokenKeys.InputPaddingLarge] = new ElThickness(15, 0),
        [ElTokenKeys.CardPadding] = new ElThickness(20, 18),
        [ElTokenKeys.PopupPadding] = new ElThickness(12),
    };

    /// <summary>按主题规格生成令牌快照。</summary>
    /// <param name="spec">主题规格。</param>
    /// <exception cref="ArgumentNullException"><paramref name="spec"/> 为 null。</exception>
    /// <exception cref="InvalidOperationException">规格包含未定义的标量令牌或内边距令牌键，或颜色覆盖非法。</exception>
    public ElTokenSnapshot(ElThemeSpec spec)
    {
        Spec = spec ?? throw new ArgumentNullException(nameof(spec));
        foreach (var key in spec.ScalarOverrides.Keys)
        {
            if (!DefaultScalars.ContainsKey(key))
            {
                throw new InvalidOperationException($"未知的标量令牌: {key}（请使用 ElTokenKeys 中已定义的令牌键）");
            }
        }

        foreach (var key in spec.ThicknessOverrides.Keys)
        {
            if (!DefaultThicknesses.ContainsKey(key))
            {
                throw new InvalidOperationException($"未知的内边距令牌: {key}（请使用 ElTokenKeys 中已定义的令牌键）");
            }
        }

        Palette = ElTokenPalette.Create(spec);
    }

    /// <summary>来源主题规格。</summary>
    public ElThemeSpec Spec { get; }

    /// <summary>解析后的调色板。</summary>
    public ElTokenPalette Palette { get; }

    /// <summary>颜色令牌字典。</summary>
    public IReadOnlyDictionary<string, ElColor> Colors => Palette.Colors;

    /// <summary>默认字体族。</summary>
    public string DefaultFontFamily => Spec.FontFamily ?? "Microsoft YaHei UI, Segoe UI, Arial";

    /// <summary>等宽字体族。</summary>
    public string MonoFontFamily => "Cascadia Mono, Consolas, Microsoft YaHei UI";

    /// <summary>取颜色令牌；未知令牌抛 <see cref="KeyNotFoundException"/>。</summary>
    public ElColor Color(string token) => Palette[token];

    /// <summary>取标量令牌，不存在时返回 <paramref name="fallback"/>。</summary>
    public double Scalar(string key, double fallback = 0) =>
        Spec.ScalarOverrides.TryGetValue(key, out var value)
            ? value
            : DefaultScalars.TryGetValue(key, out var defaultValue) ? defaultValue : fallback;

    /// <summary>取四边内边距令牌，不存在时返回默认表或 <paramref name="fallback"/>。</summary>
    public ElThickness Thickness(string key, ElThickness? fallback = null) =>
        Spec.ThicknessOverrides.TryGetValue(key, out var value)
            ? value
            : DefaultThicknesses.TryGetValue(key, out var defaultValue) ? defaultValue : fallback ?? new ElThickness(0);

    /// <summary>取指定尺寸档位的控件高度。</summary>
    public double ControlHeight(ElSize size) => size switch
    {
        ElSize.Small => Scalar(ElTokenKeys.ControlHeightSmall),
        ElSize.Large => Scalar(ElTokenKeys.ControlHeightLarge),
        _ => Scalar(ElTokenKeys.ControlHeightDefault),
    };

    /// <summary>取指定尺寸档位的按钮内边距。</summary>
    public ElThickness ButtonPadding(ElSize size) => size switch
    {
        ElSize.Small => Thickness(ElTokenKeys.ButtonPaddingSmall),
        ElSize.Large => Thickness(ElTokenKeys.ButtonPaddingLarge),
        _ => Thickness(ElTokenKeys.ButtonPaddingDefault),
    };

    /// <summary>取指定尺寸档位的输入框内边距。</summary>
    public ElThickness InputPadding(ElSize size) => size switch
    {
        ElSize.Small => Thickness(ElTokenKeys.InputPaddingSmall),
        ElSize.Large => Thickness(ElTokenKeys.InputPaddingLarge),
        _ => Thickness(ElTokenKeys.InputPaddingDefault),
    };
}
