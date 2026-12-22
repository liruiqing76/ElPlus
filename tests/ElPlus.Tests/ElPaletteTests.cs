using System.Windows.Media;

namespace ElPlus.Tests;

public class ElPaletteTests
{
    [Theory]
    [InlineData("Primary", "#FF409EFF")]
    [InlineData("PrimaryLight3", "#FF79BBFF")]
    [InlineData("PrimaryLight5", "#FFA0CFFF")]
    [InlineData("PrimaryLight7", "#FFC6E2FF")]
    [InlineData("PrimaryLight8", "#FFD9ECFF")]
    [InlineData("PrimaryLight9", "#FFECF5FF")]
    [InlineData("PrimaryDark2", "#FF337ECC")]
    public void Light_PrimaryShades_MatchElementPlusDocumentedHex(string token, string expected)
    {
        var palette = ElPalette.Create(ElPalette.DefaultPrimary, ElThemeMode.Light);
        Assert.Equal(expected, Wpf.Hex(palette[token]));
    }

    [Theory]
    [InlineData("Primary", "#FF409EFF")]
    [InlineData("PrimaryDark2", "#FF66B1FF")]
    [InlineData("PrimaryLight3", "#FF3375B9")]
    [InlineData("PrimaryLight9", "#FF18222B")]
    public void Dark_PrimaryShades_AreMixedWithDarkBaseAndWhite(string token, string expected)
    {
        var palette = ElPalette.Create(ElPalette.DefaultPrimary, ElThemeMode.Dark);
        Assert.Equal(expected, Wpf.Hex(palette[token]));
    }

    [Theory]
    [InlineData("Success", "#FF67C23A")]
    [InlineData("SuccessLight9", "#FFF0F9EB")]
    [InlineData("Warning", "#FFE6A23C")]
    [InlineData("WarningLight9", "#FFFDF6EC")]
    [InlineData("Danger", "#FFF56C6C")]
    [InlineData("DangerLight9", "#FFFEF0F0")]
    [InlineData("Info", "#FF909399")]
    [InlineData("InfoLight9", "#FFF4F4F5")]
    public void Light_SemanticShades_MatchElementPlus(string token, string expected)
    {
        var palette = ElPalette.Create(ElPalette.DefaultPrimary, ElThemeMode.Light);
        Assert.Equal(expected, Wpf.Hex(palette[token]));
    }

    [Fact]
    public void Light_Neutrals_MatchElementPlus()
    {
        var p = ElPalette.Create(ElPalette.DefaultPrimary, ElThemeMode.Light);
        Assert.Equal("#FF303133", Wpf.Hex(p["TextPrimary"]));
        Assert.Equal("#FF606266", Wpf.Hex(p["TextRegular"]));
        Assert.Equal("#FF909399", Wpf.Hex(p["TextSecondary"]));
        Assert.Equal("#FFA8ABB2", Wpf.Hex(p["TextPlaceholder"]));
        Assert.Equal("#FFC0C4CC", Wpf.Hex(p["TextDisabled"]));
        Assert.Equal("#FFDCDFE6", Wpf.Hex(p["Border"]));
        Assert.Equal("#FFE4E7ED", Wpf.Hex(p["BorderLight"]));
        Assert.Equal("#FFEBEEF5", Wpf.Hex(p["BorderLighter"]));
        Assert.Equal("#FFF2F6FC", Wpf.Hex(p["BorderExtraLight"]));
        Assert.Equal("#FFF0F2F5", Wpf.Hex(p["Fill"]));
        Assert.Equal("#FFF5F7FA", Wpf.Hex(p["FillLight"]));
        Assert.Equal("#FFFAFAFA", Wpf.Hex(p["FillLighter"]));
        Assert.Equal("#FFFAFCFF", Wpf.Hex(p["FillExtraLight"]));
        Assert.Equal("#FFF2F3F5", Wpf.Hex(p["BgPage"]));
        Assert.Equal("#FFFFFFFF", Wpf.Hex(p["BgBase"]));
        Assert.Equal("#FFFFFFFF", Wpf.Hex(p["BgOverlay"]));
        Assert.Equal("#FFF5F7FA", Wpf.Hex(p["DisabledBg"]));
        Assert.Equal("#FFA8ABB2", Wpf.Hex(p["DisabledText"]));
        Assert.Equal("#FFE4E7ED", Wpf.Hex(p["DisabledBorder"]));
        Assert.Equal("#E6FFFFFF", Wpf.Hex(p["Mask"]));
        Assert.Equal("#80000000", Wpf.Hex(p["Overlay"]));
    }

    [Fact]
    public void Dark_Neutrals_MatchElementPlus()
    {
        var p = ElPalette.Create(ElPalette.DefaultPrimary, ElThemeMode.Dark);
        Assert.Equal("#FFE5EAF3", Wpf.Hex(p["TextPrimary"]));
        Assert.Equal("#FFCFD3DC", Wpf.Hex(p["TextRegular"]));
        Assert.Equal("#FFA3A6AD", Wpf.Hex(p["TextSecondary"]));
        Assert.Equal("#FF8D9095", Wpf.Hex(p["TextPlaceholder"]));
        Assert.Equal("#FF6C6E72", Wpf.Hex(p["TextDisabled"]));
        Assert.Equal("#FF4C4D4F", Wpf.Hex(p["Border"]));
        Assert.Equal("#FF414243", Wpf.Hex(p["BorderLight"]));
        Assert.Equal("#FF363637", Wpf.Hex(p["BorderLighter"]));
        Assert.Equal("#FF2B2B2C", Wpf.Hex(p["BorderExtraLight"]));
        Assert.Equal("#FF303030", Wpf.Hex(p["Fill"]));
        Assert.Equal("#FF262727", Wpf.Hex(p["FillLight"]));
        Assert.Equal("#FF1D1D1D", Wpf.Hex(p["FillLighter"]));
        Assert.Equal("#FF191919", Wpf.Hex(p["FillExtraLight"]));
        Assert.Equal("#FF0A0A0A", Wpf.Hex(p["BgPage"]));
        Assert.Equal("#FF141414", Wpf.Hex(p["BgBase"]));
        Assert.Equal("#FF1D1E1F", Wpf.Hex(p["BgOverlay"]));
        Assert.Equal("#FF262727", Wpf.Hex(p["DisabledBg"]));
        Assert.Equal("#FF6C6E72", Wpf.Hex(p["DisabledText"]));
        Assert.Equal("#FF414243", Wpf.Hex(p["DisabledBorder"]));
        Assert.Equal("#CC000000", Wpf.Hex(p["Mask"]));
        Assert.Equal("#80000000", Wpf.Hex(p["Overlay"]));
    }

    [Fact]
    public void LightAndDark_ShareTypeBases_ButNotNeutrals()
    {
        var light = ElPalette.Create(ElPalette.DefaultPrimary, ElThemeMode.Light);
        var dark = ElPalette.Create(ElPalette.DefaultPrimary, ElThemeMode.Dark);
        Assert.Equal(light["Primary"], dark["Primary"]);
        Assert.Equal(light["Success"], dark["Success"]);
        Assert.NotEqual(light["BgBase"], dark["BgBase"]);
        Assert.NotEqual(light["TextPrimary"], dark["TextPrimary"]);
    }

    [Fact]
    public void CustomPrimary_RecomputesShades_AndKeepsSemanticColors()
    {
        var p = ElPalette.Create(ElPalette.FromHex("#722ED1"), ElThemeMode.Light);
        Assert.Equal("#FF722ED1", Wpf.Hex(p["Primary"]));
        var expectedLight3 = ElPalette.Mix(Colors.White, ElPalette.FromHex("#722ED1"), 0.3);
        Assert.Equal(expectedLight3, p["PrimaryLight3"]);
        Assert.Equal(ElPalette.DefaultSuccess, p["Success"]);
        Assert.Equal(ElPalette.DefaultDanger, p["Danger"]);
    }

    [Fact]
    public void Mix_FollowsSassFormula_WithAwayFromZeroRounding()
    {
        Assert.Equal(Color.FromRgb(0x79, 0xBB, 0xFF), ElPalette.Mix(Colors.White, ElPalette.DefaultPrimary, 0.3));
        Assert.Equal(Colors.White, ElPalette.Mix(Colors.White, Colors.Black, 1.0));
        Assert.Equal(Colors.Black, ElPalette.Mix(Colors.White, Colors.Black, 0.0));
        // 0.5 权重：G 通道 206.5 应四舍五入为 207
        Assert.Equal(Color.FromRgb(0xA0, 0xCF, 0xFF), ElPalette.Mix(Colors.White, ElPalette.DefaultPrimary, 0.5));
    }

    [Theory]
    [InlineData("#409EFF", "#FF409EFF")]
    [InlineData("409eff", "#FF409EFF")]
    [InlineData("#80409EFF", "#80409EFF")]
    public void FromHex_ParsesRgbAndArgb(string input, string expected)
    {
        Assert.Equal(expected, Wpf.Hex(ElPalette.FromHex(input)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("#12")]
    [InlineData("#GGGGGG")]
    public void FromHex_RejectsInvalidInput(string input)
    {
        Assert.ThrowsAny<Exception>(() => ElPalette.FromHex(input));
    }

    [Fact]
    public void ToResourceDictionary_EmitsBrushAndColorForEveryToken()
    {
        var palette = ElPalette.Create(ElPalette.DefaultPrimary, ElThemeMode.Light);
        var dict = palette.ToResourceDictionary();

        Assert.Equal(palette.Colors.Count * 2, dict.Count);
        foreach (var (token, color) in palette.Colors)
        {
            Assert.Equal(color, Assert.IsType<Color>(dict["ElColor" + token]));
            var brush = Assert.IsType<SolidColorBrush>(dict["ElBrush" + token]);
            Assert.True(brush.IsFrozen);
            Assert.Equal(color, brush.Color);
        }
    }
}
