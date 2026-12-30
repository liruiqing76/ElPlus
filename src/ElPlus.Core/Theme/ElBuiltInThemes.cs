namespace ElPlus;

/// <summary>
/// 跨 UI 框架共用的内置主题规格（顺序与 WPF 侧一致：Light、Dark、Compact、Rounded、HighContrast、Ocean、Violet、Fluent、Midnight）。
/// </summary>
public static class ElBuiltInThemes
{
    private static readonly object Gate = new();
    private static readonly List<ElThemeSpec> Registry = new();

    static ElBuiltInThemes()
    {
        Registry.AddRange(new[] { Light, Dark, Compact, Rounded, HighContrast, Ocean, Violet, Fluent, Midnight });
    }

    /// <summary>默认浅色主题。</summary>
    public static ElThemeSpec Light { get; } = ElThemeSpec
        .Create("Light", ElThemeMode.Light)
        .WithDescription("Element Plus 默认浅色：主色 #409EFF，4px 圆角，控件高度 24 / 32 / 40。");

    /// <summary>默认深色主题。</summary>
    public static ElThemeSpec Dark { get; } = ElThemeSpec
        .Create("Dark", ElThemeMode.Dark)
        .WithDescription("Element Plus 默认深色。");

    /// <summary>紧凑主题。</summary>
    public static ElThemeSpec Compact { get; } = ElThemeSpec
        .Create("Compact", ElThemeMode.Light)
        .WithDescription("紧凑：控件高度 22 / 28 / 32，圆角 2px，字阶整体下调一档，间距收紧。")
        .WithToken(ElTokenKeys.ControlHeightSmall, 22)
        .WithToken(ElTokenKeys.ControlHeightDefault, 28)
        .WithToken(ElTokenKeys.ControlHeightLarge, 32)
        .WithToken(ElTokenKeys.FontSizeExtraLarge, 18)
        .WithToken(ElTokenKeys.FontSizeLarge, 16)
        .WithToken(ElTokenKeys.FontSizeMedium, 15)
        .WithToken(ElTokenKeys.FontSizeBase, 13)
        .WithToken(ElTokenKeys.FontSizeSmall, 12)
        .WithToken(ElTokenKeys.FontSizeExtraSmall, 11)
        .WithToken(ElTokenKeys.CornerRadiusBase, 2)
        .WithToken(ElTokenKeys.CornerRadiusSmall, 1)
        .WithToken(ElTokenKeys.CornerRadiusLarge, 4)
        .WithToken(ElTokenKeys.CornerRadiusRound, 12)
        .WithToken(ElTokenKeys.SpacingSm, 6)
        .WithToken(ElTokenKeys.SpacingMd, 8)
        .WithToken(ElTokenKeys.SpacingLg, 12)
        .WithToken(ElTokenKeys.SpacingXl, 16)
        .WithToken(ElTokenKeys.SpacingXxl, 20)
        .WithPadding(ElTokenKeys.ButtonPaddingSmall, new ElThickness(9, 0))
        .WithPadding(ElTokenKeys.ButtonPaddingDefault, new ElThickness(11, 0))
        .WithPadding(ElTokenKeys.ButtonPaddingLarge, new ElThickness(15, 0))
        .WithPadding(ElTokenKeys.InputPaddingDefault, new ElThickness(9, 0))
        .WithPadding(ElTokenKeys.CardPadding, new ElThickness(14, 12))
        .WithPadding(ElTokenKeys.PopupPadding, new ElThickness(8));

    /// <summary>圆润主题。</summary>
    public static ElThemeSpec Rounded { get; } = ElThemeSpec
        .Create("Rounded", ElThemeMode.Light)
        .WithDescription("圆润：8px 圆角、控件高度 28 / 36 / 44。")
        .WithToken(ElTokenKeys.CornerRadiusBase, 8)
        .WithToken(ElTokenKeys.CornerRadiusSmall, 4)
        .WithToken(ElTokenKeys.CornerRadiusLarge, 12)
        .WithToken(ElTokenKeys.ControlHeightSmall, 28)
        .WithToken(ElTokenKeys.ControlHeightDefault, 36)
        .WithToken(ElTokenKeys.ControlHeightLarge, 44)
        .WithPadding(ElTokenKeys.ButtonPaddingSmall, new ElThickness(12, 0))
        .WithPadding(ElTokenKeys.ButtonPaddingDefault, new ElThickness(18, 0))
        .WithPadding(ElTokenKeys.ButtonPaddingLarge, new ElThickness(22, 0))
        .WithPadding(ElTokenKeys.InputPaddingDefault, new ElThickness(12, 0))
        .WithPadding(ElTokenKeys.CardPadding, new ElThickness(22, 20));

    /// <summary>高对比主题。</summary>
    public static ElThemeSpec HighContrast { get; } = ElThemeSpec
        .Create("HighContrast", ElThemeMode.Light, ElColor.FromHex("#0B57D0"))
        .WithDescription("高对比：文字 / 边框 / 主色对比度更高。")
        .WithColor("TextPrimary", ElColor.FromHex("#000000"), ElThemeMode.Light)
        .WithColor("TextRegular", ElColor.FromHex("#1A1A1A"), ElThemeMode.Light)
        .WithColor("TextSecondary", ElColor.FromHex("#333333"), ElThemeMode.Light)
        .WithColor("TextPlaceholder", ElColor.FromHex("#4D4D4D"), ElThemeMode.Light)
        .WithColor("TextDisabled", ElColor.FromHex("#666666"), ElThemeMode.Light)
        .WithColor("Border", ElColor.FromHex("#767676"), ElThemeMode.Light)
        .WithColor("BorderLight", ElColor.FromHex("#767676"), ElThemeMode.Light)
        .WithColor("BorderLighter", ElColor.FromHex("#8C8C8C"), ElThemeMode.Light)
        .WithColor("BorderExtraLight", ElColor.FromHex("#A6A6A6"), ElThemeMode.Light)
        .WithColor("Fill", ElColor.FromHex("#E6E6E6"), ElThemeMode.Light)
        .WithColor("FillLight", ElColor.FromHex("#F0F0F0"), ElThemeMode.Light)
        .WithColor("FillLighter", ElColor.FromHex("#F7F7F7"), ElThemeMode.Light)
        .WithColor("FillExtraLight", ElColor.FromHex("#FCFCFC"), ElThemeMode.Light)
        .WithColor("BgPage", ElColor.FromHex("#FFFFFF"), ElThemeMode.Light)
        .WithColor("BgBase", ElColor.FromHex("#FFFFFF"), ElThemeMode.Light)
        .WithColor("BgOverlay", ElColor.FromHex("#FFFFFF"), ElThemeMode.Light)
        .WithColor("DisabledBg", ElColor.FromHex("#EDEDED"), ElThemeMode.Light)
        .WithColor("DisabledText", ElColor.FromHex("#666666"), ElThemeMode.Light)
        .WithColor("DisabledBorder", ElColor.FromHex("#8C8C8C"), ElThemeMode.Light)
        .WithColor("TextPrimary", ElColor.FromHex("#FFFFFF"), ElThemeMode.Dark)
        .WithColor("TextRegular", ElColor.FromHex("#F5F5F5"), ElThemeMode.Dark)
        .WithColor("TextSecondary", ElColor.FromHex("#E0E0E0"), ElThemeMode.Dark)
        .WithColor("TextPlaceholder", ElColor.FromHex("#CCCCCC"), ElThemeMode.Dark)
        .WithColor("TextDisabled", ElColor.FromHex("#A6A6A6"), ElThemeMode.Dark)
        .WithColor("Border", ElColor.FromHex("#B3B3B3"), ElThemeMode.Dark)
        .WithColor("BorderLight", ElColor.FromHex("#A6A6A6"), ElThemeMode.Dark)
        .WithColor("BorderLighter", ElColor.FromHex("#999999"), ElThemeMode.Dark)
        .WithColor("BorderExtraLight", ElColor.FromHex("#8C8C8C"), ElThemeMode.Dark)
        .WithColor("Fill", ElColor.FromHex("#333333"), ElThemeMode.Dark)
        .WithColor("FillLight", ElColor.FromHex("#262626"), ElThemeMode.Dark)
        .WithColor("FillLighter", ElColor.FromHex("#1F1F1F"), ElThemeMode.Dark)
        .WithColor("FillExtraLight", ElColor.FromHex("#1A1A1A"), ElThemeMode.Dark)
        .WithColor("BgPage", ElColor.FromHex("#000000"), ElThemeMode.Dark)
        .WithColor("BgBase", ElColor.FromHex("#000000"), ElThemeMode.Dark)
        .WithColor("BgOverlay", ElColor.FromHex("#141414"), ElThemeMode.Dark)
        .WithColor("DisabledBg", ElColor.FromHex("#262626"), ElThemeMode.Dark)
        .WithColor("DisabledText", ElColor.FromHex("#A6A6A6"), ElThemeMode.Dark)
        .WithColor("DisabledBorder", ElColor.FromHex("#999999"), ElThemeMode.Dark);

    /// <summary>海蓝主题。</summary>
    public static ElThemeSpec Ocean { get; } = ElThemeSpec
        .Create("Ocean", ElThemeMode.Light, ElColor.FromHex("#0E7C86"))
        .WithDescription("海蓝：青蓝主色 #0E7C86，6px 圆角，控件高度 26 / 34 / 42。")
        .WithToken(ElTokenKeys.CornerRadiusBase, 6)
        .WithToken(ElTokenKeys.CornerRadiusSmall, 3)
        .WithToken(ElTokenKeys.CornerRadiusLarge, 10)
        .WithToken(ElTokenKeys.ControlHeightSmall, 26)
        .WithToken(ElTokenKeys.ControlHeightDefault, 34)
        .WithToken(ElTokenKeys.ControlHeightLarge, 42)
        .WithPadding(ElTokenKeys.InputPaddingDefault, new ElThickness(10, 0))
        .WithColor("TextPrimary", ElColor.FromHex("#0F2A33"));

    /// <summary>紫罗兰主题。</summary>
    public static ElThemeSpec Violet { get; } = ElThemeSpec
        .Create("Violet", ElThemeMode.Light, ElColor.FromHex("#722ED1"))
        .WithDescription("紫罗兰：品牌紫 #722ED1，10px 圆角，更宽的按钮内边距。")
        .WithToken(ElTokenKeys.CornerRadiusBase, 10)
        .WithToken(ElTokenKeys.CornerRadiusSmall, 5)
        .WithToken(ElTokenKeys.CornerRadiusLarge, 14)
        .WithPadding(ElTokenKeys.ButtonPaddingSmall, new ElThickness(13, 0))
        .WithPadding(ElTokenKeys.ButtonPaddingDefault, new ElThickness(18, 0))
        .WithPadding(ElTokenKeys.ButtonPaddingLarge, new ElThickness(24, 0))
        .WithColor("TextPrimary", ElColor.FromHex("#1F1335"));

    /// <summary>Fluent 主题。</summary>
    public static ElThemeSpec Fluent { get; } = ElThemeSpec
        .Create("Fluent", ElThemeMode.Light, ElColor.FromHex("#0067C0"))
        .WithDescription("Fluent：Windows 11 风格主色 #0067C0，Segoe UI Variable 字体，4px 圆角，控件高度 26 / 32 / 40。")
        .WithFontFamily("Segoe UI Variable Text, Segoe UI")
        .WithToken(ElTokenKeys.ControlHeightSmall, 26)
        .WithToken(ElTokenKeys.ControlHeightDefault, 32)
        .WithToken(ElTokenKeys.ControlHeightLarge, 40)
        .WithToken(ElTokenKeys.CornerRadiusBase, 4)
        .WithToken(ElTokenKeys.CornerRadiusSmall, 2)
        .WithToken(ElTokenKeys.CornerRadiusLarge, 6);

    /// <summary>子夜主题：深蓝夜色背景 #0A0F1F、靛蓝主色 #6C8CFF、8px 圆角与柔和分层表面。</summary>
    public static ElThemeSpec Midnight { get; } = ElThemeSpec
        .Create("Midnight", ElThemeMode.Dark, ElColor.FromHex("#6C8CFF"))
        .WithDescription("子夜：深蓝夜色背景 #0A0F1F，靛蓝主色 #6C8CFF，8px 圆角，柔和分层表面。")
        .WithToken(ElTokenKeys.CornerRadiusBase, 8)
        .WithToken(ElTokenKeys.CornerRadiusSmall, 4)
        .WithToken(ElTokenKeys.CornerRadiusLarge, 12)
        .WithToken(ElTokenKeys.ControlHeightSmall, 26)
        .WithToken(ElTokenKeys.ControlHeightDefault, 34)
        .WithToken(ElTokenKeys.ControlHeightLarge, 42)
        .WithPadding(ElTokenKeys.ButtonPaddingSmall, new ElThickness(12, 0))
        .WithPadding(ElTokenKeys.ButtonPaddingDefault, new ElThickness(16, 0))
        .WithPadding(ElTokenKeys.ButtonPaddingLarge, new ElThickness(20, 0))
        .WithPadding(ElTokenKeys.InputPaddingDefault, new ElThickness(10, 0))
        .WithPadding(ElTokenKeys.CardPadding, new ElThickness(22, 20))
        .WithColor("BgPage", ElColor.FromHex("#0A0F1F"), ElThemeMode.Dark)
        .WithColor("BgBase", ElColor.FromHex("#111A2E"), ElThemeMode.Dark)
        .WithColor("BgOverlay", ElColor.FromHex("#18233B"), ElThemeMode.Dark)
        .WithColor("Fill", ElColor.FromHex("#263654"), ElThemeMode.Dark)
        .WithColor("FillLight", ElColor.FromHex("#1D2A44"), ElThemeMode.Dark)
        .WithColor("FillLighter", ElColor.FromHex("#172338"), ElThemeMode.Dark)
        .WithColor("FillExtraLight", ElColor.FromHex("#131D30"), ElThemeMode.Dark)
        .WithColor("Border", ElColor.FromHex("#3E5275"), ElThemeMode.Dark)
        .WithColor("BorderLight", ElColor.FromHex("#334668"), ElThemeMode.Dark)
        .WithColor("BorderLighter", ElColor.FromHex("#2B3C5B"), ElThemeMode.Dark)
        .WithColor("BorderExtraLight", ElColor.FromHex("#23324E"), ElThemeMode.Dark)
        .WithColor("TextPrimary", ElColor.FromHex("#F2F6FF"), ElThemeMode.Dark)
        .WithColor("TextRegular", ElColor.FromHex("#D7E1F5"), ElThemeMode.Dark)
        .WithColor("TextSecondary", ElColor.FromHex("#A3B4D2"), ElThemeMode.Dark)
        .WithColor("TextPlaceholder", ElColor.FromHex("#7A8DB0"), ElThemeMode.Dark)
        .WithColor("TextDisabled", ElColor.FromHex("#59698A"), ElThemeMode.Dark)
        .WithColor("DisabledBg", ElColor.FromHex("#172136"), ElThemeMode.Dark)
        .WithColor("DisabledText", ElColor.FromHex("#68799A"), ElThemeMode.Dark)
        .WithColor("DisabledBorder", ElColor.FromHex("#2B3A57"), ElThemeMode.Dark);

    /// <summary>内置主题列表。</summary>
    public static IReadOnlyList<ElThemeSpec> BuiltIn { get; } = new[] { Light, Dark, Compact, Rounded, HighContrast, Ocean, Violet, Fluent, Midnight };

    /// <summary>按名称查找主题（不区分大小写）；找不到抛 <see cref="KeyNotFoundException"/>。</summary>
    public static ElThemeSpec Find(string name)
    {
        if (TryFind(name, out var theme))
        {
            return theme;
        }

        throw new KeyNotFoundException($"未找到名为 '{name}' 的主题。");
    }

    /// <summary>按名称查找主题（不区分大小写）。</summary>
    public static bool TryFind(string name, out ElThemeSpec theme)
    {
        if (!string.IsNullOrWhiteSpace(name))
        {
            lock (Gate)
            {
                foreach (var candidate in Registry)
                {
                    if (string.Equals(candidate.Name, name, StringComparison.OrdinalIgnoreCase))
                    {
                        theme = candidate;
                        return true;
                    }
                }
            }
        }

        theme = null!;
        return false;
    }

    /// <summary>注册或按同名替换自定义主题。</summary>
    public static void Register(ElThemeSpec theme)
    {
        ElGuard.ThrowIfNull(theme);
        lock (Gate)
        {
            var index = Registry.FindIndex(t => string.Equals(t.Name, theme.Name, StringComparison.OrdinalIgnoreCase));
            if (index >= 0)
            {
                Registry[index] = theme;
            }
            else
            {
                Registry.Add(theme);
            }
        }
    }

    /// <summary>全部已注册主题快照。</summary>
    public static IReadOnlyList<ElThemeSpec> All
    {
        get
        {
            lock (Gate)
            {
                return Registry.ToArray();
            }
        }
    }
}
