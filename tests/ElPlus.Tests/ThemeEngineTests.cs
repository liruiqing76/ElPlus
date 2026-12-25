using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ElPlus.Tests;

public class ThemeEngineTests
{
    [Fact]
    public void BuiltInThemes_AllResolve_AndAreLookupableByName()
    {
        Wpf.Run(() =>
        {
            try
            {
                foreach (var theme in ElThemes.BuiltIn)
                {
                    ElTheme.ApplyTheme(theme.Name);
                    Assert.Equal(theme.Name, ElTheme.CurrentTheme.Name);
                    Assert.Equal(theme.Mode, ElTheme.Mode);
                    Assert.Equal(theme.Primary, ElTheme.PrimaryColor);

                    Assert.True(ElThemes.TryFind(theme.Name.ToUpperInvariant(), out var found));
                    Assert.Same(theme, found);
                }
            }
            finally
            {
                ElTheme.Apply(Application.Current!, ElThemeMode.Light, ElPalette.DefaultPrimary);
            }
        });
    }

    [Fact]
    public void CompactTheme_OverridesShape_AndComponentAliases_TrackGlobalTokens_Live()
    {
        Wpf.Run(() =>
        {
            var app = Application.Current!;
            ElTheme.Apply(ElThemes.Light);
            Assert.Equal("Light", ElTheme.CurrentTheme.Name);

            var border = new Border();
            border.SetResourceReference(FrameworkElement.HeightProperty, "ElButtonHeightDefault");
            border.SetResourceReference(Border.CornerRadiusProperty, "ElButtonRadius");

            var window = NewOffscreenWindow(border);
            window.Show();
            Wpf.DoEvents();
            try
            {
                Assert.Equal(32d, border.Height);
                Assert.Equal(new CornerRadius(4), border.CornerRadius);

                ElTheme.ApplyTheme("compact"); // 名称不区分大小写
                Wpf.DoEvents();

                // 别名链：ElButtonHeightDefault → ElControlHeightDefault(28)，ElButtonRadius → ElCornerRadiusBase(2)
                Assert.Equal(28d, border.Height);
                Assert.Equal(new CornerRadius(2), border.CornerRadius);
                Assert.Equal(new CornerRadius(4), app.TryFindResource("ElCardRadius")); // → ElCornerRadiusLarge，被 Compact 覆盖为 4
                Assert.Equal(new Thickness(11, 0, 11, 0), app.TryFindResource("ElButtonPaddingDefault"));
                Assert.Equal(13d, app.TryFindResource("ElFontSizeBase"));
                Assert.Equal(new CornerRadius(2), app.TryFindResource("ElInputRadius"));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }

            try
            {
                // 切深色 / 换主色：保留当前主题包的形状覆盖
                ElTheme.ApplyTheme("Compact");
                ElTheme.SetMode(ElThemeMode.Dark);
                Assert.Equal("Compact", ElTheme.CurrentTheme.Name);
                Assert.Equal(new CornerRadius(2), app.TryFindResource("ElCornerRadiusBase"));
                Assert.Equal("#FF141414", HexOf(app, "ElBrushBgBase"));

                ElTheme.SetPrimaryColor(ElPalette.FromHex("#722ED1"));
                Assert.Equal("Compact", ElTheme.CurrentTheme.Name);
                Assert.Equal(28d, app.TryFindResource("ElButtonHeightDefault"));
                Assert.Equal("#FF722ED1", HexOf(app, "ElBrushPrimary"));
            }
            finally
            {
                ElTheme.Apply(app, ElThemeMode.Light, ElPalette.DefaultPrimary);
            }

            // Apply(app, mode, primary) 语义：重置回默认主题族
            Assert.Equal("Light", ElTheme.CurrentTheme.Name);
            Assert.Equal(32d, app.TryFindResource("ElButtonHeightDefault"));
            Assert.Equal(ElThemeMode.Light, ElTheme.Mode);
        });
    }

    [Fact]
    public void ComponentTokenOverride_OnlyAffectsThatComponent()
    {
        Wpf.Run(() =>
        {
            var app = Application.Current!;
            try
            {
                ElTheme.Apply(ElThemes.Light.WithToken("ElButtonRadius", 12d)); // double → CornerRadius 自动转换

                Assert.Equal(new CornerRadius(12), app.TryFindResource("ElButtonRadius"));
                Assert.Equal(new CornerRadius(4), app.TryFindResource("ElCornerRadiusBase")); // 全局圆角没被改
                Assert.Equal(new CornerRadius(4), app.TryFindResource("ElInputRadius"));
                Assert.Equal(new CornerRadius(4), app.TryFindResource("ElPopupRadius"));
                Assert.Equal(new CornerRadius(8), app.TryFindResource("ElCardRadius"));
            }
            finally
            {
                ElTheme.Apply(app, ElThemeMode.Light, ElPalette.DefaultPrimary);
            }
        });
    }

    [Fact]
    public void HighContrastTheme_SelectsPerModeColorOverrides()
    {
        Wpf.Run(() =>
        {
            var app = Application.Current!;
            try
            {
                ElTheme.Apply(ElThemes.HighContrast);
                Assert.Equal("#FF000000", HexOf(app, "ElBrushTextPrimary"));
                Assert.Equal("#FFFFFFFF", HexOf(app, "ElBrushBgBase"));
                Assert.Equal("#FF0B57D0", HexOf(app, "ElBrushPrimary"));

                ElTheme.SetMode(ElThemeMode.Dark);
                Assert.Equal("HighContrast", ElTheme.CurrentTheme.Name);
                Assert.Equal("#FFFFFFFF", HexOf(app, "ElBrushTextPrimary"));
                Assert.Equal("#FF000000", HexOf(app, "ElBrushBgBase"));
                // 深色模式下主色色阶仍按深色混色基色推导
                var expected = ElPalette.Mix(ElPalette.DarkMixBase, ElPalette.FromHex("#0B57D0"), 0.9);
                Assert.Equal(Wpf.Hex(expected), HexOf(app, "ElBrushPrimaryLight9"));
            }
            finally
            {
                ElTheme.Apply(app, ElThemeMode.Light, ElPalette.DefaultPrimary);
            }
        });
    }

    [Fact]
    public void RuntimeSetToken_RestoresThroughClearToken_WithAliasFollowing()
    {
        Wpf.Run(() =>
        {
            var app = Application.Current!;
            try
            {
                ElTheme.Apply(ElThemes.Light);
                var events = 0;
                EventHandler handler = (_, _) => events++;
                ElTheme.Changed += handler;
                try
                {
                    ElTheme.SetToken("ElCornerRadiusBase", 10);
                    Assert.Equal(new CornerRadius(10), app.TryFindResource("ElCornerRadiusBase"));
                    Assert.Equal(new CornerRadius(10), app.TryFindResource("ElButtonRadius"));
                    Assert.Equal(new CornerRadius(10), app.TryFindResource("ElInputRadius"));
                    Assert.Equal(1, events);

                    ElTheme.ClearToken("ElCornerRadiusBase");
                    Assert.Equal(new CornerRadius(4), app.TryFindResource("ElCornerRadiusBase"));
                    Assert.Equal(new CornerRadius(4), app.TryFindResource("ElButtonRadius"));
                    Assert.Equal(2, events);

                    ElTheme.ClearToken("ElCornerRadiusBase"); // 没有覆盖时是空操作
                    Assert.Equal(2, events);
                }
                finally
                {
                    ElTheme.Changed -= handler;
                }
            }
            finally
            {
                ElTheme.Apply(app, ElThemeMode.Light, ElPalette.DefaultPrimary);
            }
        });
    }

    [Fact]
    public void InvalidOverrides_Throw_AndLeaveCurrentThemeUntouched()
    {
        Wpf.Run(() =>
        {
            var app = Application.Current!;
            try
            {
                ElTheme.Apply(ElThemes.Compact);
                var before = ElTheme.CurrentTheme;

                var unknown = Assert.Throws<InvalidOperationException>(() => ElTheme.SetToken("ElButtonRadus", 4d));
                Assert.Contains("ElButtonRadus", unknown.Message);
                Assert.Same(before, ElTheme.CurrentTheme);
                Assert.Equal(new CornerRadius(2), app.TryFindResource("ElCornerRadiusBase"));

                Assert.Throws<InvalidOperationException>(() => ElTheme.SetToken("ElCornerRadiusBase", "not-a-radius"));
                Assert.Same(before, ElTheme.CurrentTheme);

                var badColor = ElThemes.Light.WithColor("PrimaryLightX", Colors.Red);
                var colorError = Assert.Throws<KeyNotFoundException>(() => ElTheme.Apply(badColor));
                Assert.Contains("PrimaryLightX", colorError.Message);
                Assert.Same(before, ElTheme.CurrentTheme);
                Assert.Equal("#FF409EFF", HexOf(app, "ElBrushPrimary"));
            }
            finally
            {
                ElTheme.Apply(app, ElThemeMode.Light, ElPalette.DefaultPrimary);
            }
        });
    }

    [Fact]
    public void SemanticSeeds_RecomputeShades_AndColorOverridesApply()
    {
        Wpf.Run(() =>
        {
            var app = Application.Current!;
            try
            {
                var green = ElPalette.FromHex("#00B42A");
                var theme = ElThemes.Light
                    .WithSemanticColors(green, ElPalette.DefaultWarning, ElPalette.DefaultDanger, ElPalette.DefaultInfo)
                    .WithColor("Info", ElPalette.FromHex("#6B7785"));
                ElTheme.Apply(theme);

                Assert.Equal("#FF00B42A", HexOf(app, "ElBrushSuccess"));
                Assert.Equal(Wpf.Hex(ElPalette.Mix(Colors.White, green, 0.9)), HexOf(app, "ElBrushSuccessLight9"));
                Assert.Equal("#FF6B7785", HexOf(app, "ElBrushInfo"));
                Assert.Equal("#FF6B7785", Wpf.Hex(ElTheme.Palette["Info"]));
            }
            finally
            {
                ElTheme.Apply(app, ElThemeMode.Light, ElPalette.DefaultPrimary);
            }
        });
    }

    [Fact]
    public void Registry_RegistersCustomTheme_AndApplyThemeFindsIt()
    {
        Wpf.Run(() =>
        {
            var app = Application.Current!;
            var custom = ElThemeDefinition.Create("BrandViolet", ElThemeMode.Light, ElPalette.FromHex("#722ED1"))
                .WithToken("ElCornerRadiusBase", 10d);
            try
            {
                ElThemes.Register(custom);
                Assert.True(ElThemes.TryFind("brandviolet", out var found));
                Assert.Same(custom, found);
                Assert.Contains(ElThemes.All, t => ReferenceEquals(t, custom));

                ElTheme.ApplyTheme("BrandViolet");
                Assert.Equal("BrandViolet", ElTheme.CurrentTheme.Name);
                Assert.Equal("#FF722ED1", HexOf(app, "ElBrushPrimary"));
                Assert.Equal(new CornerRadius(10), app.TryFindResource("ElButtonRadius"));

                var missing = Assert.Throws<KeyNotFoundException>(() => ElTheme.ApplyTheme("NoSuchTheme"));
                Assert.Contains("NoSuchTheme", missing.Message);
                Assert.Equal("BrandViolet", ElTheme.CurrentTheme.Name);
            }
            finally
            {
                ElTheme.Apply(app, ElThemeMode.Light, ElPalette.DefaultPrimary);
            }
        });
    }

    [Fact]
    public void StyleDictionaries_AreLoadedIntoSlot_AndClearedOnSwitchBack()
    {
        Wpf.Run(() =>
        {
            var app = Application.Current!;
            var uri = new Uri("pack://application:,,,/ElPlus.Wpf;component/Themes/Controls/ElIcon.xaml");
            try
            {
                ElTheme.Apply(ElThemes.Light.WithStyle(uri));
                var slot = Assert.IsType<ResourceDictionary>(ElTheme.StyleSlot);
                var merged = Assert.Single(slot.MergedDictionaries);
                Assert.Equal(uri, merged.Source);

                ElTheme.Apply(ElThemes.Light);
                Assert.Empty(slot.MergedDictionaries);
            }
            finally
            {
                ElTheme.Apply(app, ElThemeMode.Light, ElPalette.DefaultPrimary);
            }
        });
    }

    [Fact]
    public void BuiltInTheme_Overrides_AreAllKnownTokens()
    {
        // Resolve 会校验每个覆盖键是否存在于 Primitive / Component 令牌表，未知键直接抛异常
        Wpf.Run(() =>
        {
            try
            {
                foreach (var theme in ElThemes.BuiltIn)
                {
                    var resolved = ElThemeEngine.Resolve(theme);
                    foreach (var key in theme.TokenOverrides.Keys)
                    {
                        Assert.True(resolved.Tokens.ContainsKey(key), $"{theme.Name} 的覆盖键 {key} 未解析");
                        Assert.NotNull(resolved.Tokens[key]);
                    }
                }
            }
            finally
            {
                ElTheme.Apply(Application.Current!, ElThemeMode.Light, ElPalette.DefaultPrimary);
            }
        });
    }

    [Fact]
    public void ElConfig_DefaultSize_DelegatesWithElSizeScope_AndRaisesChanged()
    {
        Wpf.Run(() =>
        {
            var events = 0;
            EventHandler handler = (_, _) => events++;
            ElConfig.Changed += handler;
            try
            {
                ElConfig.DefaultSize = ElSize.Large;
                Assert.Equal(ElSize.Large, ElSizeScope.Default);
                Assert.Equal(ElSize.Large, ElSizeScope.GetEffectiveSize(new Border()));
                Assert.Equal(1, events);

                ElSizeScope.Default = ElSize.Small;
                Assert.Equal(ElSize.Small, ElConfig.DefaultSize);
                Assert.Equal(2, events);
            }
            finally
            {
                ElConfig.Changed -= handler;
                ElConfig.DefaultSize = ElSize.Default;
            }
        });
    }

    private static Window NewOffscreenWindow(UIElement content) => new()
    {
        Content = content,
        Width = 160,
        Height = 160,
        WindowStyle = WindowStyle.None,
        ShowInTaskbar = false,
        ShowActivated = false,
        Left = -3000,
        Top = -3000,
        WindowStartupLocation = WindowStartupLocation.Manual,
    };

    private static string HexOf(Application app, string key) =>
        Wpf.Hex(Assert.IsType<SolidColorBrush>(app.TryFindResource(key)).Color);
}
