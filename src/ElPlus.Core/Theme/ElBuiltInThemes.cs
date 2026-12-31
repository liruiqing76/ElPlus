namespace ElPlus;

/// <summary>
/// 跨 UI 框架共用的内置主题规格（顺序与 WPF 侧一致：Light、Dark、Compact、Rounded、HighContrast、Ocean、Violet、Fluent、Midnight、Material、Carbon、Nord、Catppuccin）。
/// </summary>
public static class ElBuiltInThemes
{
    private static readonly object Gate = new();
    private static readonly List<ElThemeSpec> Registry = new();

    static ElBuiltInThemes()
    {
        Registry.AddRange(new[] { Light, Dark, Compact, Rounded, HighContrast, Ocean, Violet, Fluent, Midnight, Material, Carbon, Nord, Catppuccin });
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

    /// <summary>Material 主题：Material：Material 3 紫调主色 #6750A4，12px 圆角，控件高度 28 / 40 / 48，柔和分层表面。</summary>
    public static ElThemeSpec Material { get; } = ElThemeSpec
        .Create("Material", ElThemeMode.Light, ElColor.FromHex("#6750A4"))
        .WithDescription("Material：Material 3 紫调主色 #6750A4，12px 圆角，控件高度 28 / 40 / 48，柔和分层表面。")
        .WithSemanticColors(ElColor.FromHex("#146C2E"), ElColor.FromHex("#A15C00"), ElColor.FromHex("#B3261E"), ElColor.FromHex("#0061A4"))
        .WithFontFamily("Roboto, Segoe UI")
        .WithToken(ElTokenKeys.CornerRadiusBase, 12)
        .WithToken(ElTokenKeys.CornerRadiusSmall, 6)
        .WithToken(ElTokenKeys.CornerRadiusLarge, 16)
        .WithToken(ElTokenKeys.ControlHeightSmall, 28)
        .WithToken(ElTokenKeys.ControlHeightDefault, 40)
        .WithToken(ElTokenKeys.ControlHeightLarge, 48)
        .WithPadding(ElTokenKeys.ButtonPaddingSmall, new ElThickness(14, 0))
        .WithPadding(ElTokenKeys.ButtonPaddingDefault, new ElThickness(20, 0))
        .WithPadding(ElTokenKeys.ButtonPaddingLarge, new ElThickness(26, 0))
        .WithPadding(ElTokenKeys.InputPaddingDefault, new ElThickness(14, 0))
        .WithPadding(ElTokenKeys.CardPadding, new ElThickness(24, 22))
        .WithPadding(ElTokenKeys.PopupPadding, new ElThickness(12))
        .WithColor("BgPage", ElColor.FromHex("#F3EDF7"), ElThemeMode.Light)
        .WithColor("BgBase", ElColor.FromHex("#FFFFFF"), ElThemeMode.Light)
        .WithColor("BgOverlay", ElColor.FromHex("#FEF7FF"), ElThemeMode.Light)
        .WithColor("Fill", ElColor.FromHex("#E6E0E9"), ElThemeMode.Light)
        .WithColor("FillLight", ElColor.FromHex("#ECE6F0"), ElThemeMode.Light)
        .WithColor("FillLighter", ElColor.FromHex("#F7F2FA"), ElThemeMode.Light)
        .WithColor("FillExtraLight", ElColor.FromHex("#FCF8FE"), ElThemeMode.Light)
        .WithColor("Border", ElColor.FromHex("#CAC4D0"), ElThemeMode.Light)
        .WithColor("BorderLight", ElColor.FromHex("#D7D0DC"), ElThemeMode.Light)
        .WithColor("BorderLighter", ElColor.FromHex("#E3DCE7"), ElThemeMode.Light)
        .WithColor("BorderExtraLight", ElColor.FromHex("#EEE8F1"), ElThemeMode.Light)
        .WithColor("TextPrimary", ElColor.FromHex("#1D1B20"), ElThemeMode.Light)
        .WithColor("TextRegular", ElColor.FromHex("#49454F"), ElThemeMode.Light)
        .WithColor("TextSecondary", ElColor.FromHex("#625B71"), ElThemeMode.Light)
        .WithColor("TextPlaceholder", ElColor.FromHex("#79747E"), ElThemeMode.Light)
        .WithColor("TextDisabled", ElColor.FromHex("#9A949E"), ElThemeMode.Light)
        .WithColor("DisabledBg", ElColor.FromHex("#E7E0EC"), ElThemeMode.Light)
        .WithColor("DisabledText", ElColor.FromHex("#938F99"), ElThemeMode.Light)
        .WithColor("DisabledBorder", ElColor.FromHex("#CAC4D0"), ElThemeMode.Light);

    /// <summary>Carbon 主题：Carbon：IBM Carbon 风格白底 + 权威蓝 #0F62FE，2px 锐角，IBM Plex Sans 字体，克制中性灰层次。</summary>
    public static ElThemeSpec Carbon { get; } = ElThemeSpec
        .Create("Carbon", ElThemeMode.Light, ElColor.FromHex("#0F62FE"))
        .WithDescription("Carbon：IBM Carbon 风格白底 + 权威蓝 #0F62FE，2px 锐角，IBM Plex Sans 字体，克制中性灰层次。")
        .WithSemanticColors(ElColor.FromHex("#198038"), ElColor.FromHex("#8E6A00"), ElColor.FromHex("#DA1E28"), ElColor.FromHex("#0043CE"))
        .WithFontFamily("IBM Plex Sans, Segoe UI")
        .WithToken(ElTokenKeys.CornerRadiusBase, 2)
        .WithToken(ElTokenKeys.CornerRadiusSmall, 0)
        .WithToken(ElTokenKeys.CornerRadiusLarge, 4)
        .WithPadding(ElTokenKeys.ButtonPaddingSmall, new ElThickness(10, 0))
        .WithPadding(ElTokenKeys.ButtonPaddingDefault, new ElThickness(12, 0))
        .WithPadding(ElTokenKeys.ButtonPaddingLarge, new ElThickness(16, 0))
        .WithPadding(ElTokenKeys.InputPaddingDefault, new ElThickness(12, 0))
        .WithPadding(ElTokenKeys.CardPadding, new ElThickness(20, 18))
        .WithPadding(ElTokenKeys.PopupPadding, new ElThickness(8))
        .WithColor("BgPage", ElColor.FromHex("#F4F4F4"), ElThemeMode.Light)
        .WithColor("BgBase", ElColor.FromHex("#FFFFFF"), ElThemeMode.Light)
        .WithColor("BgOverlay", ElColor.FromHex("#FFFFFF"), ElThemeMode.Light)
        .WithColor("Fill", ElColor.FromHex("#E0E0E0"), ElThemeMode.Light)
        .WithColor("FillLight", ElColor.FromHex("#E8E8E8"), ElThemeMode.Light)
        .WithColor("FillLighter", ElColor.FromHex("#F4F4F4"), ElThemeMode.Light)
        .WithColor("FillExtraLight", ElColor.FromHex("#FAFAFA"), ElThemeMode.Light)
        .WithColor("Border", ElColor.FromHex("#C6C6C6"), ElThemeMode.Light)
        .WithColor("BorderLight", ElColor.FromHex("#D1D1D1"), ElThemeMode.Light)
        .WithColor("BorderLighter", ElColor.FromHex("#E0E0E0"), ElThemeMode.Light)
        .WithColor("BorderExtraLight", ElColor.FromHex("#F0F0F0"), ElThemeMode.Light)
        .WithColor("TextPrimary", ElColor.FromHex("#161616"), ElThemeMode.Light)
        .WithColor("TextRegular", ElColor.FromHex("#262626"), ElThemeMode.Light)
        .WithColor("TextSecondary", ElColor.FromHex("#525252"), ElThemeMode.Light)
        .WithColor("TextPlaceholder", ElColor.FromHex("#6F6F6F"), ElThemeMode.Light)
        .WithColor("TextDisabled", ElColor.FromHex("#A8A8A8"), ElThemeMode.Light)
        .WithColor("DisabledBg", ElColor.FromHex("#F4F4F4"), ElThemeMode.Light)
        .WithColor("DisabledText", ElColor.FromHex("#A8A8A8"), ElThemeMode.Light)
        .WithColor("DisabledBorder", ElColor.FromHex("#E0E0E0"), ElThemeMode.Light);

    /// <summary>Nord 主题：北欧极地：Nord 灰蓝夜色 #2E3440，深蓝主色 #5E81AC，6px 圆角，低饱和冷色层次。</summary>
    public static ElThemeSpec Nord { get; } = ElThemeSpec
        .Create("Nord", ElThemeMode.Dark, ElColor.FromHex("#5E81AC"))
        .WithDescription("北欧极地：Nord 灰蓝夜色 #2E3440，深蓝主色 #5E81AC，6px 圆角，低饱和冷色层次。")
        .WithSemanticColors(ElColor.FromHex("#A3BE8C"), ElColor.FromHex("#EBCB8B"), ElColor.FromHex("#BF616A"), ElColor.FromHex("#81A1C1"))
        .WithToken(ElTokenKeys.CornerRadiusBase, 6)
        .WithToken(ElTokenKeys.CornerRadiusSmall, 3)
        .WithToken(ElTokenKeys.CornerRadiusLarge, 10)
        .WithToken(ElTokenKeys.ControlHeightSmall, 26)
        .WithToken(ElTokenKeys.ControlHeightDefault, 34)
        .WithToken(ElTokenKeys.ControlHeightLarge, 42)
        .WithPadding(ElTokenKeys.ButtonPaddingSmall, new ElThickness(12, 0))
        .WithPadding(ElTokenKeys.ButtonPaddingDefault, new ElThickness(15, 0))
        .WithPadding(ElTokenKeys.ButtonPaddingLarge, new ElThickness(19, 0))
        .WithPadding(ElTokenKeys.InputPaddingDefault, new ElThickness(10, 0))
        .WithPadding(ElTokenKeys.CardPadding, new ElThickness(22, 20))
        .WithPadding(ElTokenKeys.PopupPadding, new ElThickness(10))
        .WithColor("BgPage", ElColor.FromHex("#2E3440"), ElThemeMode.Dark)
        .WithColor("BgBase", ElColor.FromHex("#3B4252"), ElThemeMode.Dark)
        .WithColor("BgOverlay", ElColor.FromHex("#434C5E"), ElThemeMode.Dark)
        .WithColor("Fill", ElColor.FromHex("#434C5E"), ElThemeMode.Dark)
        .WithColor("FillLight", ElColor.FromHex("#3B4252"), ElThemeMode.Dark)
        .WithColor("FillLighter", ElColor.FromHex("#363D4B"), ElThemeMode.Dark)
        .WithColor("FillExtraLight", ElColor.FromHex("#303744"), ElThemeMode.Dark)
        .WithColor("Border", ElColor.FromHex("#4C566A"), ElThemeMode.Dark)
        .WithColor("BorderLight", ElColor.FromHex("#434C5E"), ElThemeMode.Dark)
        .WithColor("BorderLighter", ElColor.FromHex("#3B4252"), ElThemeMode.Dark)
        .WithColor("BorderExtraLight", ElColor.FromHex("#343B48"), ElThemeMode.Dark)
        .WithColor("TextPrimary", ElColor.FromHex("#ECEFF4"), ElThemeMode.Dark)
        .WithColor("TextRegular", ElColor.FromHex("#E5E9F0"), ElThemeMode.Dark)
        .WithColor("TextSecondary", ElColor.FromHex("#D8DEE9"), ElThemeMode.Dark)
        .WithColor("TextPlaceholder", ElColor.FromHex("#9AA5B8"), ElThemeMode.Dark)
        .WithColor("TextDisabled", ElColor.FromHex("#6D7A90"), ElThemeMode.Dark)
        .WithColor("DisabledBg", ElColor.FromHex("#3B4252"), ElThemeMode.Dark)
        .WithColor("DisabledText", ElColor.FromHex("#6D7A90"), ElThemeMode.Dark)
        .WithColor("DisabledBorder", ElColor.FromHex("#434C5E"), ElThemeMode.Dark);

    /// <summary>Catppuccin 主题：卡布奇诺：柔和粉彩暗色底 #1E1E2E，薰衣草蓝 #7287FD 主色，10px 圆角与分层表面。</summary>
    public static ElThemeSpec Catppuccin { get; } = ElThemeSpec
        .Create("Catppuccin", ElThemeMode.Dark, ElColor.FromHex("#7287FD"))
        .WithDescription("卡布奇诺：柔和粉彩暗色底 #1E1E2E，薰衣草蓝 #7287FD 主色，10px 圆角与分层表面。")
        .WithSemanticColors(ElColor.FromHex("#40A02B"), ElColor.FromHex("#DF8E1D"), ElColor.FromHex("#D20F39"), ElColor.FromHex("#209FB5"))
        .WithToken(ElTokenKeys.CornerRadiusBase, 10)
        .WithToken(ElTokenKeys.CornerRadiusSmall, 5)
        .WithToken(ElTokenKeys.CornerRadiusLarge, 14)
        .WithToken(ElTokenKeys.ControlHeightSmall, 28)
        .WithToken(ElTokenKeys.ControlHeightDefault, 36)
        .WithToken(ElTokenKeys.ControlHeightLarge, 44)
        .WithPadding(ElTokenKeys.ButtonPaddingSmall, new ElThickness(13, 0))
        .WithPadding(ElTokenKeys.ButtonPaddingDefault, new ElThickness(18, 0))
        .WithPadding(ElTokenKeys.ButtonPaddingLarge, new ElThickness(24, 0))
        .WithPadding(ElTokenKeys.InputPaddingDefault, new ElThickness(12, 0))
        .WithPadding(ElTokenKeys.CardPadding, new ElThickness(24, 22))
        .WithPadding(ElTokenKeys.PopupPadding, new ElThickness(12))
        .WithColor("BgPage", ElColor.FromHex("#181825"), ElThemeMode.Dark)
        .WithColor("BgBase", ElColor.FromHex("#1E1E2E"), ElThemeMode.Dark)
        .WithColor("BgOverlay", ElColor.FromHex("#313244"), ElThemeMode.Dark)
        .WithColor("Fill", ElColor.FromHex("#45475A"), ElThemeMode.Dark)
        .WithColor("FillLight", ElColor.FromHex("#313244"), ElThemeMode.Dark)
        .WithColor("FillLighter", ElColor.FromHex("#292A3A"), ElThemeMode.Dark)
        .WithColor("FillExtraLight", ElColor.FromHex("#242536"), ElThemeMode.Dark)
        .WithColor("Border", ElColor.FromHex("#585B70"), ElThemeMode.Dark)
        .WithColor("BorderLight", ElColor.FromHex("#45475A"), ElThemeMode.Dark)
        .WithColor("BorderLighter", ElColor.FromHex("#313244"), ElThemeMode.Dark)
        .WithColor("BorderExtraLight", ElColor.FromHex("#292A3A"), ElThemeMode.Dark)
        .WithColor("TextPrimary", ElColor.FromHex("#CDD6F4"), ElThemeMode.Dark)
        .WithColor("TextRegular", ElColor.FromHex("#BAC2DE"), ElThemeMode.Dark)
        .WithColor("TextSecondary", ElColor.FromHex("#A6ADC8"), ElThemeMode.Dark)
        .WithColor("TextPlaceholder", ElColor.FromHex("#7F849C"), ElThemeMode.Dark)
        .WithColor("TextDisabled", ElColor.FromHex("#6C7086"), ElThemeMode.Dark)
        .WithColor("DisabledBg", ElColor.FromHex("#2A2B3C"), ElThemeMode.Dark)
        .WithColor("DisabledText", ElColor.FromHex("#6C7086"), ElThemeMode.Dark)
        .WithColor("DisabledBorder", ElColor.FromHex("#45475A"), ElThemeMode.Dark);

    /// <summary>内置主题列表。</summary>
    public static IReadOnlyList<ElThemeSpec> BuiltIn { get; } = new[] { Light, Dark, Compact, Rounded, HighContrast, Ocean, Violet, Fluent, Midnight, Material, Carbon, Nord, Catppuccin };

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
