using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace ElPlus;

/// <summary>
/// 内置主题与主题注册表。所有主题都是 <see cref="ElThemeDefinition"/> 数据，可整体应用于 <see cref="ElTheme"/>，
/// 也可作为基础再派生（<c>ElThemes.Light.WithPrimary(...)</c>）。用 <see cref="Register"/> 注册自定义主题，
/// 之后可用 <c>ElTheme.ApplyTheme("名称")</c> 切换。
/// </summary>
public static class ElThemes
{
    private static readonly object Gate = new();
    private static readonly List<ElThemeDefinition> Registry = new();

    static ElThemes()
    {
        // 静态字段初始化按文本顺序执行：这里在 Light / Dark / … 初始化完成之后再装注册表
        Registry.AddRange(new[] { Light, Dark, Compact, Rounded, HighContrast, Ocean, Violet, Fluent, Midnight, Material, Carbon, Nord, Catppuccin });
    }

    /// <summary>默认浅色主题（Element Plus 原版）。</summary>
    public static ElThemeDefinition Light { get; } = ElThemeDefinition
        .Create("Light", ElThemeMode.Light)
        .WithDescription("Element Plus 默认浅色：主色 #409EFF，4px 圆角，控件高度 24 / 32 / 40。");

    /// <summary>默认深色主题（Element Plus dark，对应 html.dark）。</summary>
    public static ElThemeDefinition Dark { get; } = ElThemeDefinition
        .Create("Dark", ElThemeMode.Dark)
        .WithDescription("Element Plus 默认深色：中性色切换为深色一套，主色与语义色不变。");

    /// <summary>紧凑主题：整体降低控件高度、圆角与字阶，适合信息密度高的后台表格 / 表单。</summary>
    public static ElThemeDefinition Compact { get; } = ElThemeDefinition
        .Create("Compact", ElThemeMode.Light)
        .WithDescription("紧凑：控件高度 22 / 28 / 32，圆角 2px，字阶整体下调一档，间距收紧。")
        .WithToken("ElControlHeightSmall", 22d)
        .WithToken("ElControlHeightDefault", 28d)
        .WithToken("ElControlHeightLarge", 32d)
        .WithToken("ElFontSizeExtraLarge", 18d)
        .WithToken("ElFontSizeLarge", 16d)
        .WithToken("ElFontSizeMedium", 15d)
        .WithToken("ElFontSizeBase", 13d)
        .WithToken("ElFontSizeSmall", 12d)
        .WithToken("ElFontSizeExtraSmall", 11d)
        .WithToken("ElCornerRadiusBase", 2d)
        .WithToken("ElCornerRadiusSmall", 1d)
        .WithToken("ElCornerRadiusLarge", 4d)
        .WithToken("ElCornerRadiusRound", 12d)
        .WithToken("ElSpacingSm", 6d)
        .WithToken("ElSpacingMd", 8d)
        .WithToken("ElSpacingLg", 12d)
        .WithToken("ElSpacingXl", 16d)
        .WithToken("ElSpacingXxl", 20d)
        .WithToken("ElButtonPaddingSmall", new Thickness(9, 0, 9, 0))
        .WithToken("ElButtonPaddingDefault", new Thickness(11, 0, 11, 0))
        .WithToken("ElButtonPaddingLarge", new Thickness(15, 0, 15, 0))
        .WithToken("ElInputPadding", new Thickness(9, 0, 9, 0))
        .WithToken("ElCardPadding", new Thickness(14, 12, 14, 12))
        .WithToken("ElPopupPadding", new Thickness(8));

    /// <summary>圆润主题：大圆角、更高的控件与更柔和的投影。</summary>
    public static ElThemeDefinition Rounded { get; } = ElThemeDefinition
        .Create("Rounded", ElThemeMode.Light)
        .WithDescription("圆润：8px 圆角、控件高度 28 / 36 / 44、更柔和的投影。")
        .WithToken("ElCornerRadiusBase", 8d)
        .WithToken("ElCornerRadiusSmall", 4d)
        .WithToken("ElCornerRadiusLarge", 12d)
        .WithToken("ElControlHeightSmall", 28d)
        .WithToken("ElControlHeightDefault", 36d)
        .WithToken("ElControlHeightLarge", 44d)
        .WithToken("ElButtonPaddingSmall", new Thickness(12, 0, 12, 0))
        .WithToken("ElButtonPaddingDefault", new Thickness(18, 0, 18, 0))
        .WithToken("ElButtonPaddingLarge", new Thickness(22, 0, 22, 0))
        .WithToken("ElInputPadding", new Thickness(12, 0, 12, 0))
        .WithToken("ElCardPadding", new Thickness(22, 20, 22, 20))
        .WithToken("ElShadowLight", Shadow(20, 2, 0.10))
        .WithToken("ElShadowBase", Shadow(24, 4, 0.10))
        .WithToken("ElShadowDark", Shadow(40, 8, 0.16));

    /// <summary>高对比主题：中性色提到接近纯黑 / 纯白，边框与主色满足更高的对比度；浅色 / 深色各有一套覆盖。</summary>
    public static ElThemeDefinition HighContrast { get; } = ElThemeDefinition
        .Create("HighContrast", ElThemeMode.Light, ElPalette.FromHex("#0B57D0"))
        .WithDescription("高对比：文字 / 边框 / 主色对比度更高，浅色与深色各有一套中性色覆盖。")
        .WithColor("TextPrimary", ElPalette.FromHex("#000000"), ElThemeMode.Light)
        .WithColor("TextRegular", ElPalette.FromHex("#1A1A1A"), ElThemeMode.Light)
        .WithColor("TextSecondary", ElPalette.FromHex("#333333"), ElThemeMode.Light)
        .WithColor("TextPlaceholder", ElPalette.FromHex("#4D4D4D"), ElThemeMode.Light)
        .WithColor("TextDisabled", ElPalette.FromHex("#666666"), ElThemeMode.Light)
        .WithColor("Border", ElPalette.FromHex("#767676"), ElThemeMode.Light)
        .WithColor("BorderLight", ElPalette.FromHex("#767676"), ElThemeMode.Light)
        .WithColor("BorderLighter", ElPalette.FromHex("#8C8C8C"), ElThemeMode.Light)
        .WithColor("BorderExtraLight", ElPalette.FromHex("#A6A6A6"), ElThemeMode.Light)
        .WithColor("Fill", ElPalette.FromHex("#E6E6E6"), ElThemeMode.Light)
        .WithColor("FillLight", ElPalette.FromHex("#F0F0F0"), ElThemeMode.Light)
        .WithColor("FillLighter", ElPalette.FromHex("#F7F7F7"), ElThemeMode.Light)
        .WithColor("FillExtraLight", ElPalette.FromHex("#FCFCFC"), ElThemeMode.Light)
        .WithColor("BgPage", ElPalette.FromHex("#FFFFFF"), ElThemeMode.Light)
        .WithColor("BgBase", ElPalette.FromHex("#FFFFFF"), ElThemeMode.Light)
        .WithColor("BgOverlay", ElPalette.FromHex("#FFFFFF"), ElThemeMode.Light)
        .WithColor("DisabledBg", ElPalette.FromHex("#EDEDED"), ElThemeMode.Light)
        .WithColor("DisabledText", ElPalette.FromHex("#666666"), ElThemeMode.Light)
        .WithColor("DisabledBorder", ElPalette.FromHex("#8C8C8C"), ElThemeMode.Light)
        .WithColor("TextPrimary", ElPalette.FromHex("#FFFFFF"), ElThemeMode.Dark)
        .WithColor("TextRegular", ElPalette.FromHex("#F5F5F5"), ElThemeMode.Dark)
        .WithColor("TextSecondary", ElPalette.FromHex("#E0E0E0"), ElThemeMode.Dark)
        .WithColor("TextPlaceholder", ElPalette.FromHex("#CCCCCC"), ElThemeMode.Dark)
        .WithColor("TextDisabled", ElPalette.FromHex("#A6A6A6"), ElThemeMode.Dark)
        .WithColor("Border", ElPalette.FromHex("#B3B3B3"), ElThemeMode.Dark)
        .WithColor("BorderLight", ElPalette.FromHex("#A6A6A6"), ElThemeMode.Dark)
        .WithColor("BorderLighter", ElPalette.FromHex("#999999"), ElThemeMode.Dark)
        .WithColor("BorderExtraLight", ElPalette.FromHex("#8C8C8C"), ElThemeMode.Dark)
        .WithColor("Fill", ElPalette.FromHex("#333333"), ElThemeMode.Dark)
        .WithColor("FillLight", ElPalette.FromHex("#262626"), ElThemeMode.Dark)
        .WithColor("FillLighter", ElPalette.FromHex("#1F1F1F"), ElThemeMode.Dark)
        .WithColor("FillExtraLight", ElPalette.FromHex("#1A1A1A"), ElThemeMode.Dark)
        .WithColor("BgPage", ElPalette.FromHex("#000000"), ElThemeMode.Dark)
        .WithColor("BgBase", ElPalette.FromHex("#000000"), ElThemeMode.Dark)
        .WithColor("BgOverlay", ElPalette.FromHex("#141414"), ElThemeMode.Dark)
        .WithColor("DisabledBg", ElPalette.FromHex("#262626"), ElThemeMode.Dark)
        .WithColor("DisabledText", ElPalette.FromHex("#A6A6A6"), ElThemeMode.Dark)
        .WithColor("DisabledBorder", ElPalette.FromHex("#999999"), ElThemeMode.Dark);

    /// <summary>海蓝主题：青蓝主色、6px 圆角、略高的控件，适合数据看板类后台。</summary>
    public static ElThemeDefinition Ocean { get; } = ElThemeDefinition
        .Create("Ocean", ElThemeMode.Light, ElPalette.FromHex("#0E7C86"))
        .WithDescription("海蓝：青蓝主色 #0E7C86，6px 圆角，控件高度 26 / 34 / 42。")
        .WithToken("ElCornerRadiusBase", 6d)
        .WithToken("ElCornerRadiusSmall", 3d)
        .WithToken("ElCornerRadiusLarge", 10d)
        .WithToken("ElControlHeightSmall", 26d)
        .WithToken("ElControlHeightDefault", 34d)
        .WithToken("ElControlHeightLarge", 42d)
        .WithToken("ElInputPadding", new Thickness(10, 0, 10, 0))
        .WithColor("TextPrimary", ElPalette.FromHex("#0F2A33"));

    /// <summary>紫罗兰主题：紫色主色、大圆角，适合品牌化站点。</summary>
    public static ElThemeDefinition Violet { get; } = ElThemeDefinition
        .Create("Violet", ElThemeMode.Light, ElPalette.FromHex("#722ED1"))
        .WithDescription("紫罗兰：品牌紫 #722ED1，10px 圆角，更宽的按钮内边距。")
        .WithToken("ElCornerRadiusBase", 10d)
        .WithToken("ElCornerRadiusSmall", 5d)
        .WithToken("ElCornerRadiusLarge", 14d)
        .WithToken("ElButtonPaddingSmall", new Thickness(13, 0, 13, 0))
        .WithToken("ElButtonPaddingDefault", new Thickness(18, 0, 18, 0))
        .WithToken("ElButtonPaddingLarge", new Thickness(24, 0, 24, 0))
        .WithColor("TextPrimary", ElPalette.FromHex("#1F1335"));

    /// <summary>Fluent 主题：Windows 11 风格蓝色主色 #0067C0，采用 Segoe UI Variable 字体族，4px 圆角。</summary>
    public static ElThemeDefinition Fluent { get; } = ElThemeDefinition
        .Create("Fluent", ElThemeMode.Light, ElPalette.FromHex("#0067C0"))
        .WithDescription("Fluent：Windows 11 风格主色 #0067C0，Segoe UI Variable 字体，4px 圆角，控件高度 26 / 32 / 40。")
        .WithToken("ElFontFamily", new System.Windows.Media.FontFamily("Segoe UI Variable Text, Segoe UI"))
        .WithToken("ElControlHeightSmall", 26d)
        .WithToken("ElControlHeightDefault", 32d)
        .WithToken("ElControlHeightLarge", 40d)
        .WithToken("ElCornerRadiusBase", 4d)
        .WithToken("ElCornerRadiusSmall", 2d)
        .WithToken("ElCornerRadiusLarge", 6d);

    /// <summary>子夜主题：深蓝夜色背景 #0A0F1F、靛蓝主色 #6C8CFF、8px 圆角与柔和分层表面。</summary>
    public static ElThemeDefinition Midnight { get; } = ElThemeDefinition
        .Create("Midnight", ElThemeMode.Dark, ElPalette.FromHex("#6C8CFF"))
        .WithDescription("子夜：深蓝夜色背景 #0A0F1F，靛蓝主色 #6C8CFF，8px 圆角，柔和分层表面。")
        .WithToken("ElCornerRadiusBase", 8d)
        .WithToken("ElCornerRadiusSmall", 4d)
        .WithToken("ElCornerRadiusLarge", 12d)
        .WithToken("ElControlHeightSmall", 26d)
        .WithToken("ElControlHeightDefault", 34d)
        .WithToken("ElControlHeightLarge", 42d)
        .WithToken("ElButtonPaddingSmall", new Thickness(12, 0, 12, 0))
        .WithToken("ElButtonPaddingDefault", new Thickness(16, 0, 16, 0))
        .WithToken("ElButtonPaddingLarge", new Thickness(20, 0, 20, 0))
        .WithToken("ElInputPadding", new Thickness(10, 0, 10, 0))
        .WithToken("ElCardPadding", new Thickness(22, 20, 22, 20))
        .WithColor("BgPage", ElPalette.FromHex("#0A0F1F"), ElThemeMode.Dark)
        .WithColor("BgBase", ElPalette.FromHex("#111A2E"), ElThemeMode.Dark)
        .WithColor("BgOverlay", ElPalette.FromHex("#18233B"), ElThemeMode.Dark)
        .WithColor("Fill", ElPalette.FromHex("#263654"), ElThemeMode.Dark)
        .WithColor("FillLight", ElPalette.FromHex("#1D2A44"), ElThemeMode.Dark)
        .WithColor("FillLighter", ElPalette.FromHex("#172338"), ElThemeMode.Dark)
        .WithColor("FillExtraLight", ElPalette.FromHex("#131D30"), ElThemeMode.Dark)
        .WithColor("Border", ElPalette.FromHex("#3E5275"), ElThemeMode.Dark)
        .WithColor("BorderLight", ElPalette.FromHex("#334668"), ElThemeMode.Dark)
        .WithColor("BorderLighter", ElPalette.FromHex("#2B3C5B"), ElThemeMode.Dark)
        .WithColor("BorderExtraLight", ElPalette.FromHex("#23324E"), ElThemeMode.Dark)
        .WithColor("TextPrimary", ElPalette.FromHex("#F2F6FF"), ElThemeMode.Dark)
        .WithColor("TextRegular", ElPalette.FromHex("#D7E1F5"), ElThemeMode.Dark)
        .WithColor("TextSecondary", ElPalette.FromHex("#A3B4D2"), ElThemeMode.Dark)
        .WithColor("TextPlaceholder", ElPalette.FromHex("#7A8DB0"), ElThemeMode.Dark)
        .WithColor("TextDisabled", ElPalette.FromHex("#59698A"), ElThemeMode.Dark)
        .WithColor("DisabledBg", ElPalette.FromHex("#172136"), ElThemeMode.Dark)
        .WithColor("DisabledText", ElPalette.FromHex("#68799A"), ElThemeMode.Dark)
        .WithColor("DisabledBorder", ElPalette.FromHex("#2B3A57"), ElThemeMode.Dark);

    /// <summary>Material 主题：Material：Material 3 紫调主色 #6750A4，12px 圆角，控件高度 28 / 40 / 48，柔和分层表面。</summary>
    public static ElThemeDefinition Material { get; } = ElThemeDefinition
        .Create("Material", ElThemeMode.Light, ElPalette.FromHex("#6750A4"))
        .WithDescription("Material：Material 3 紫调主色 #6750A4，12px 圆角，控件高度 28 / 40 / 48，柔和分层表面。")
        .WithSemanticColors(ElPalette.FromHex("#146C2E"), ElPalette.FromHex("#A15C00"), ElPalette.FromHex("#B3261E"), ElPalette.FromHex("#0061A4"))
        .WithToken("ElFontFamily", new System.Windows.Media.FontFamily("Roboto, Segoe UI"))
        .WithToken("ElCornerRadiusBase", 12d)
        .WithToken("ElCornerRadiusSmall", 6d)
        .WithToken("ElCornerRadiusLarge", 16d)
        .WithToken("ElControlHeightSmall", 28d)
        .WithToken("ElControlHeightDefault", 40d)
        .WithToken("ElControlHeightLarge", 48d)
        .WithToken("ElButtonPaddingSmall", new Thickness(14, 0, 0, 0))
        .WithToken("ElButtonPaddingDefault", new Thickness(20, 0, 0, 0))
        .WithToken("ElButtonPaddingLarge", new Thickness(26, 0, 0, 0))
        .WithToken("ElInputPadding", new Thickness(14, 0, 0, 0))
        .WithToken("ElCardPadding", new Thickness(24, 0, 22, 0))
        .WithToken("ElPopupPadding", new Thickness(12))
        .WithToken("ElShadowLight", Shadow(18, 3, 0.10))
        .WithToken("ElShadowBase", Shadow(26, 6, 0.12))
        .WithToken("ElShadowDark", Shadow(40, 10, 0.18))
        .WithColor("BgPage", ElPalette.FromHex("#F3EDF7"), ElThemeMode.Light)
        .WithColor("BgBase", ElPalette.FromHex("#FFFFFF"), ElThemeMode.Light)
        .WithColor("BgOverlay", ElPalette.FromHex("#FEF7FF"), ElThemeMode.Light)
        .WithColor("Fill", ElPalette.FromHex("#E6E0E9"), ElThemeMode.Light)
        .WithColor("FillLight", ElPalette.FromHex("#ECE6F0"), ElThemeMode.Light)
        .WithColor("FillLighter", ElPalette.FromHex("#F7F2FA"), ElThemeMode.Light)
        .WithColor("FillExtraLight", ElPalette.FromHex("#FCF8FE"), ElThemeMode.Light)
        .WithColor("Border", ElPalette.FromHex("#CAC4D0"), ElThemeMode.Light)
        .WithColor("BorderLight", ElPalette.FromHex("#D7D0DC"), ElThemeMode.Light)
        .WithColor("BorderLighter", ElPalette.FromHex("#E3DCE7"), ElThemeMode.Light)
        .WithColor("BorderExtraLight", ElPalette.FromHex("#EEE8F1"), ElThemeMode.Light)
        .WithColor("TextPrimary", ElPalette.FromHex("#1D1B20"), ElThemeMode.Light)
        .WithColor("TextRegular", ElPalette.FromHex("#49454F"), ElThemeMode.Light)
        .WithColor("TextSecondary", ElPalette.FromHex("#625B71"), ElThemeMode.Light)
        .WithColor("TextPlaceholder", ElPalette.FromHex("#79747E"), ElThemeMode.Light)
        .WithColor("TextDisabled", ElPalette.FromHex("#9A949E"), ElThemeMode.Light)
        .WithColor("DisabledBg", ElPalette.FromHex("#E7E0EC"), ElThemeMode.Light)
        .WithColor("DisabledText", ElPalette.FromHex("#938F99"), ElThemeMode.Light)
        .WithColor("DisabledBorder", ElPalette.FromHex("#CAC4D0"), ElThemeMode.Light);

    /// <summary>Carbon 主题：Carbon：IBM Carbon 风格白底 + 权威蓝 #0F62FE，2px 锐角，IBM Plex Sans 字体，克制中性灰层次。</summary>
    public static ElThemeDefinition Carbon { get; } = ElThemeDefinition
        .Create("Carbon", ElThemeMode.Light, ElPalette.FromHex("#0F62FE"))
        .WithDescription("Carbon：IBM Carbon 风格白底 + 权威蓝 #0F62FE，2px 锐角，IBM Plex Sans 字体，克制中性灰层次。")
        .WithSemanticColors(ElPalette.FromHex("#198038"), ElPalette.FromHex("#8E6A00"), ElPalette.FromHex("#DA1E28"), ElPalette.FromHex("#0043CE"))
        .WithToken("ElFontFamily", new System.Windows.Media.FontFamily("IBM Plex Sans, Segoe UI"))
        .WithToken("ElCornerRadiusBase", 2d)
        .WithToken("ElCornerRadiusSmall", 0d)
        .WithToken("ElCornerRadiusLarge", 4d)
        .WithToken("ElButtonPaddingSmall", new Thickness(10, 0, 0, 0))
        .WithToken("ElButtonPaddingDefault", new Thickness(12, 0, 0, 0))
        .WithToken("ElButtonPaddingLarge", new Thickness(16, 0, 0, 0))
        .WithToken("ElInputPadding", new Thickness(12, 0, 0, 0))
        .WithToken("ElCardPadding", new Thickness(20, 0, 18, 0))
        .WithToken("ElPopupPadding", new Thickness(8))
        .WithToken("ElShadowLight", Shadow(10, 2, 0.08))
        .WithToken("ElShadowBase", Shadow(18, 3, 0.10))
        .WithToken("ElShadowDark", Shadow(30, 6, 0.16))
        .WithColor("BgPage", ElPalette.FromHex("#F4F4F4"), ElThemeMode.Light)
        .WithColor("BgBase", ElPalette.FromHex("#FFFFFF"), ElThemeMode.Light)
        .WithColor("BgOverlay", ElPalette.FromHex("#FFFFFF"), ElThemeMode.Light)
        .WithColor("Fill", ElPalette.FromHex("#E0E0E0"), ElThemeMode.Light)
        .WithColor("FillLight", ElPalette.FromHex("#E8E8E8"), ElThemeMode.Light)
        .WithColor("FillLighter", ElPalette.FromHex("#F4F4F4"), ElThemeMode.Light)
        .WithColor("FillExtraLight", ElPalette.FromHex("#FAFAFA"), ElThemeMode.Light)
        .WithColor("Border", ElPalette.FromHex("#C6C6C6"), ElThemeMode.Light)
        .WithColor("BorderLight", ElPalette.FromHex("#D1D1D1"), ElThemeMode.Light)
        .WithColor("BorderLighter", ElPalette.FromHex("#E0E0E0"), ElThemeMode.Light)
        .WithColor("BorderExtraLight", ElPalette.FromHex("#F0F0F0"), ElThemeMode.Light)
        .WithColor("TextPrimary", ElPalette.FromHex("#161616"), ElThemeMode.Light)
        .WithColor("TextRegular", ElPalette.FromHex("#262626"), ElThemeMode.Light)
        .WithColor("TextSecondary", ElPalette.FromHex("#525252"), ElThemeMode.Light)
        .WithColor("TextPlaceholder", ElPalette.FromHex("#6F6F6F"), ElThemeMode.Light)
        .WithColor("TextDisabled", ElPalette.FromHex("#A8A8A8"), ElThemeMode.Light)
        .WithColor("DisabledBg", ElPalette.FromHex("#F4F4F4"), ElThemeMode.Light)
        .WithColor("DisabledText", ElPalette.FromHex("#A8A8A8"), ElThemeMode.Light)
        .WithColor("DisabledBorder", ElPalette.FromHex("#E0E0E0"), ElThemeMode.Light);

    /// <summary>Nord 主题：北欧极地：Nord 灰蓝夜色 #2E3440，深蓝主色 #5E81AC，6px 圆角，低饱和冷色层次。</summary>
    public static ElThemeDefinition Nord { get; } = ElThemeDefinition
        .Create("Nord", ElThemeMode.Dark, ElPalette.FromHex("#5E81AC"))
        .WithDescription("北欧极地：Nord 灰蓝夜色 #2E3440，深蓝主色 #5E81AC，6px 圆角，低饱和冷色层次。")
        .WithSemanticColors(ElPalette.FromHex("#A3BE8C"), ElPalette.FromHex("#EBCB8B"), ElPalette.FromHex("#BF616A"), ElPalette.FromHex("#81A1C1"))
        .WithToken("ElCornerRadiusBase", 6d)
        .WithToken("ElCornerRadiusSmall", 3d)
        .WithToken("ElCornerRadiusLarge", 10d)
        .WithToken("ElControlHeightSmall", 26d)
        .WithToken("ElControlHeightDefault", 34d)
        .WithToken("ElControlHeightLarge", 42d)
        .WithToken("ElButtonPaddingSmall", new Thickness(12, 0, 0, 0))
        .WithToken("ElButtonPaddingDefault", new Thickness(15, 0, 0, 0))
        .WithToken("ElButtonPaddingLarge", new Thickness(19, 0, 0, 0))
        .WithToken("ElInputPadding", new Thickness(10, 0, 0, 0))
        .WithToken("ElCardPadding", new Thickness(22, 0, 20, 0))
        .WithToken("ElPopupPadding", new Thickness(10))
        .WithColor("BgPage", ElPalette.FromHex("#2E3440"), ElThemeMode.Dark)
        .WithColor("BgBase", ElPalette.FromHex("#3B4252"), ElThemeMode.Dark)
        .WithColor("BgOverlay", ElPalette.FromHex("#434C5E"), ElThemeMode.Dark)
        .WithColor("Fill", ElPalette.FromHex("#434C5E"), ElThemeMode.Dark)
        .WithColor("FillLight", ElPalette.FromHex("#3B4252"), ElThemeMode.Dark)
        .WithColor("FillLighter", ElPalette.FromHex("#363D4B"), ElThemeMode.Dark)
        .WithColor("FillExtraLight", ElPalette.FromHex("#303744"), ElThemeMode.Dark)
        .WithColor("Border", ElPalette.FromHex("#4C566A"), ElThemeMode.Dark)
        .WithColor("BorderLight", ElPalette.FromHex("#434C5E"), ElThemeMode.Dark)
        .WithColor("BorderLighter", ElPalette.FromHex("#3B4252"), ElThemeMode.Dark)
        .WithColor("BorderExtraLight", ElPalette.FromHex("#343B48"), ElThemeMode.Dark)
        .WithColor("TextPrimary", ElPalette.FromHex("#ECEFF4"), ElThemeMode.Dark)
        .WithColor("TextRegular", ElPalette.FromHex("#E5E9F0"), ElThemeMode.Dark)
        .WithColor("TextSecondary", ElPalette.FromHex("#D8DEE9"), ElThemeMode.Dark)
        .WithColor("TextPlaceholder", ElPalette.FromHex("#9AA5B8"), ElThemeMode.Dark)
        .WithColor("TextDisabled", ElPalette.FromHex("#6D7A90"), ElThemeMode.Dark)
        .WithColor("DisabledBg", ElPalette.FromHex("#3B4252"), ElThemeMode.Dark)
        .WithColor("DisabledText", ElPalette.FromHex("#6D7A90"), ElThemeMode.Dark)
        .WithColor("DisabledBorder", ElPalette.FromHex("#434C5E"), ElThemeMode.Dark);

    /// <summary>Catppuccin 主题：卡布奇诺：柔和粉彩暗色底 #1E1E2E，薰衣草蓝 #7287FD 主色，10px 圆角与分层表面。</summary>
    public static ElThemeDefinition Catppuccin { get; } = ElThemeDefinition
        .Create("Catppuccin", ElThemeMode.Dark, ElPalette.FromHex("#7287FD"))
        .WithDescription("卡布奇诺：柔和粉彩暗色底 #1E1E2E，薰衣草蓝 #7287FD 主色，10px 圆角与分层表面。")
        .WithSemanticColors(ElPalette.FromHex("#40A02B"), ElPalette.FromHex("#DF8E1D"), ElPalette.FromHex("#D20F39"), ElPalette.FromHex("#209FB5"))
        .WithToken("ElCornerRadiusBase", 10d)
        .WithToken("ElCornerRadiusSmall", 5d)
        .WithToken("ElCornerRadiusLarge", 14d)
        .WithToken("ElControlHeightSmall", 28d)
        .WithToken("ElControlHeightDefault", 36d)
        .WithToken("ElControlHeightLarge", 44d)
        .WithToken("ElButtonPaddingSmall", new Thickness(13, 0, 0, 0))
        .WithToken("ElButtonPaddingDefault", new Thickness(18, 0, 0, 0))
        .WithToken("ElButtonPaddingLarge", new Thickness(24, 0, 0, 0))
        .WithToken("ElInputPadding", new Thickness(12, 0, 0, 0))
        .WithToken("ElCardPadding", new Thickness(24, 0, 22, 0))
        .WithToken("ElPopupPadding", new Thickness(12))
        .WithColor("BgPage", ElPalette.FromHex("#181825"), ElThemeMode.Dark)
        .WithColor("BgBase", ElPalette.FromHex("#1E1E2E"), ElThemeMode.Dark)
        .WithColor("BgOverlay", ElPalette.FromHex("#313244"), ElThemeMode.Dark)
        .WithColor("Fill", ElPalette.FromHex("#45475A"), ElThemeMode.Dark)
        .WithColor("FillLight", ElPalette.FromHex("#313244"), ElThemeMode.Dark)
        .WithColor("FillLighter", ElPalette.FromHex("#292A3A"), ElThemeMode.Dark)
        .WithColor("FillExtraLight", ElPalette.FromHex("#242536"), ElThemeMode.Dark)
        .WithColor("Border", ElPalette.FromHex("#585B70"), ElThemeMode.Dark)
        .WithColor("BorderLight", ElPalette.FromHex("#45475A"), ElThemeMode.Dark)
        .WithColor("BorderLighter", ElPalette.FromHex("#313244"), ElThemeMode.Dark)
        .WithColor("BorderExtraLight", ElPalette.FromHex("#292A3A"), ElThemeMode.Dark)
        .WithColor("TextPrimary", ElPalette.FromHex("#CDD6F4"), ElThemeMode.Dark)
        .WithColor("TextRegular", ElPalette.FromHex("#BAC2DE"), ElThemeMode.Dark)
        .WithColor("TextSecondary", ElPalette.FromHex("#A6ADC8"), ElThemeMode.Dark)
        .WithColor("TextPlaceholder", ElPalette.FromHex("#7F849C"), ElThemeMode.Dark)
        .WithColor("TextDisabled", ElPalette.FromHex("#6C7086"), ElThemeMode.Dark)
        .WithColor("DisabledBg", ElPalette.FromHex("#2A2B3C"), ElThemeMode.Dark)
        .WithColor("DisabledText", ElPalette.FromHex("#6C7086"), ElThemeMode.Dark)
        .WithColor("DisabledBorder", ElPalette.FromHex("#45475A"), ElThemeMode.Dark);

    /// <summary>内置主题（固定顺序：Light、Dark、Compact、Rounded、HighContrast、Ocean、Violet、Fluent、Midnight、Material、Carbon、Nord、Catppuccin）。</summary>
    public static IReadOnlyList<ElThemeDefinition> BuiltIn { get; } = new[] { Light, Dark, Compact, Rounded, HighContrast, Ocean, Violet, Fluent, Midnight, Material, Carbon, Nord, Catppuccin };

    /// <summary>当前已注册的全部主题（内置 + 自定义）的快照。</summary>
    public static IReadOnlyList<ElThemeDefinition> All
    {
        get
        {
            lock (Gate)
            {
                return Registry.ToArray();
            }
        }
    }

    /// <summary>注册（或按同名替换）一个自定义主题。</summary>
    public static void Register(ElThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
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

    /// <summary>按名称查找主题（不区分大小写）；找不到抛 <see cref="KeyNotFoundException"/>。</summary>
    public static ElThemeDefinition Find(string name)
    {
        if (TryFind(name, out var theme))
        {
            return theme;
        }

        throw new KeyNotFoundException($"未找到名为 '{name}' 的主题。已注册主题：{string.Join("、", All.Select(t => t.Name))}");
    }

    /// <summary>按名称查找主题（不区分大小写）。</summary>
    public static bool TryFind(string name, out ElThemeDefinition theme)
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

    private static DropShadowEffect Shadow(double blur, double depth, double opacity)
    {
        var shadow = new DropShadowEffect
        {
            BlurRadius = blur,
            ShadowDepth = depth,
            Direction = 270,
            Opacity = opacity,
            Color = Colors.Black,
        };
        shadow.Freeze();
        return shadow;
    }
}
