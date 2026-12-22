using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ElPlus.Tests;

public class ElThemeTests
{
    [Fact]
    public void Apply_LoadsFoundationAndSemanticTokens()
    {
        Wpf.Run(() =>
        {
            var app = Application.Current!;
            ElTheme.Apply(app, ElThemeMode.Light, ElPalette.DefaultPrimary);

            Assert.True(ElTheme.IsApplied);
            Assert.Equal(ElThemeMode.Light, ElTheme.Mode);
            Assert.Equal(ElPalette.DefaultPrimary, ElTheme.PrimaryColor);

            Assert.Equal("#FF409EFF", Wpf.Hex(Brush(app, "ElBrushPrimary").Color));
            Assert.Equal("#FFFFFFFF", Wpf.Hex(Brush(app, "ElBrushBgBase").Color));
            Assert.Equal("#FF303133", Wpf.Hex(Brush(app, "ElBrushTextPrimary").Color));

            Assert.Equal(14d, Assert.IsType<double>(app.TryFindResource("ElFontSizeBase")));
            Assert.Equal(new CornerRadius(4), Assert.IsType<CornerRadius>(app.TryFindResource("ElCornerRadiusBase")));
            Assert.NotNull(app.TryFindResource("ElShadowLight"));
            Assert.NotNull(app.TryFindResource("ElPopupSurface"));
        });
    }

    [Fact]
    public void SetMode_SwitchesSemanticValues_AndRaisesChangedOncePerRealChange()
    {
        Wpf.Run(() =>
        {
            var app = Application.Current!;
            ElTheme.Apply(app, ElThemeMode.Light, ElPalette.DefaultPrimary);

            var events = 0;
            EventHandler handler = (_, _) => events++;
            ElTheme.Changed += handler;
            try
            {
                ElTheme.SetMode(ElThemeMode.Dark);
                Assert.Equal(ElThemeMode.Dark, ElTheme.Mode);
                Assert.Equal(1, events);
                Assert.Equal("#FF141414", Wpf.Hex(Brush(app, "ElBrushBgBase").Color));
                Assert.Equal("#FF0A0A0A", Wpf.Hex(Brush(app, "ElBrushBgPage").Color));
                Assert.Equal("#FFE5EAF3", Wpf.Hex(Brush(app, "ElBrushTextPrimary").Color));
                Assert.Equal("#FF1D1E1F", Wpf.Hex(Brush(app, "ElBrushBgOverlay").Color));
                Assert.Equal(ElThemeMode.Dark, ElTheme.Palette.Mode);

                ElTheme.SetMode(ElThemeMode.Dark);
                Assert.Equal(1, events);

                ElTheme.SetMode(ElThemeMode.Light);
                Assert.Equal(2, events);
                Assert.Equal("#FFFFFFFF", Wpf.Hex(Brush(app, "ElBrushBgBase").Color));
                Assert.Equal("#FF303133", Wpf.Hex(Brush(app, "ElBrushTextPrimary").Color));

                Assert.Equal(ElThemeMode.Dark, ElTheme.Toggle());
                Assert.Equal(ElThemeMode.Dark, ElTheme.Mode);
            }
            finally
            {
                ElTheme.Changed -= handler;
                ElTheme.SetMode(ElThemeMode.Light);
            }
        });
    }

    [Fact]
    public void SetPrimaryColor_RecalculatesShades_ButKeepsSemanticColors()
    {
        Wpf.Run(() =>
        {
            var app = Application.Current!;
            ElTheme.Apply(app, ElThemeMode.Light, ElPalette.DefaultPrimary);
            try
            {
                var purple = ElPalette.FromHex("#722ED1");
                ElTheme.SetPrimaryColor(purple);

                Assert.Equal(purple, ElTheme.PrimaryColor);
                Assert.Equal("#FF722ED1", Wpf.Hex(Brush(app, "ElBrushPrimary").Color));
                Assert.Equal(Wpf.Hex(ElTheme.Palette["PrimaryLight3"]), Wpf.Hex(Brush(app, "ElBrushPrimaryLight3").Color));
                Assert.Equal(Wpf.Hex(ElTheme.Palette["PrimaryLight9"]), Wpf.Hex(Brush(app, "ElBrushPrimaryLight9").Color));
                Assert.Equal(Wpf.Hex(ElTheme.Palette["PrimaryDark2"]), Wpf.Hex(Brush(app, "ElBrushPrimaryDark2").Color));
                Assert.Equal("#FF67C23A", Wpf.Hex(Brush(app, "ElBrushSuccess").Color));
                Assert.Equal("#FFF56C6C", Wpf.Hex(Brush(app, "ElBrushDanger").Color));
            }
            finally
            {
                ElTheme.SetPrimaryColor(ElPalette.DefaultPrimary);
            }
        });
    }

    [Fact]
    public void Apply_IsIdempotent_DoesNotDuplicateDictionaries()
    {
        Wpf.Run(() =>
        {
            var app = Application.Current!;
            ElTheme.Apply(app, ElThemeMode.Light, ElPalette.DefaultPrimary);
            var count = app.Resources.MergedDictionaries.Count;

            ElTheme.Apply(app);
            Assert.Equal(count, app.Resources.MergedDictionaries.Count);

            ElTheme.Apply(app, ElThemeMode.Dark);
            Assert.Equal(count, app.Resources.MergedDictionaries.Count);
            Assert.Equal(ElThemeMode.Dark, ElTheme.Mode);
            Assert.Equal("#FF141414", Wpf.Hex(Brush(app, "ElBrushBgBase").Color));

            ElTheme.Apply(app, ElThemeMode.Light, ElPalette.DefaultPrimary);
            Assert.Equal(count, app.Resources.MergedDictionaries.Count);
            Assert.Equal(ElThemeMode.Light, ElTheme.Mode);
            Assert.Equal("#FFFFFFFF", Wpf.Hex(Brush(app, "ElBrushBgBase").Color));
        });
    }

    [Fact]
    public void DynamicResource_BoundElements_FollowRuntimeThemeChanges()
    {
        Wpf.Run(() =>
        {
            var app = Application.Current!;
            ElTheme.Apply(app, ElThemeMode.Light, ElPalette.DefaultPrimary);

            var border = new Border { Width = 40, Height = 40 };
            border.SetResourceReference(Border.BackgroundProperty, "ElBrushPrimary");
            border.SetResourceReference(Border.BorderBrushProperty, "ElBrushBgBase");

            var window = new Window
            {
                Content = border,
                Width = 120,
                Height = 120,
                WindowStyle = WindowStyle.None,
                ShowInTaskbar = false,
                ShowActivated = false,
                Left = -3000,
                Top = -3000,
                WindowStartupLocation = WindowStartupLocation.Manual,
            };
            window.Show();
            Wpf.DoEvents();
            try
            {
                Assert.Equal("#FF409EFF", Wpf.Hex(((SolidColorBrush)border.Background).Color));
                Assert.Equal("#FFFFFFFF", Wpf.Hex(((SolidColorBrush)border.BorderBrush).Color));

                ElTheme.SetPrimaryColor(ElPalette.FromHex("#722ED1"));
                Wpf.DoEvents();
                Assert.Equal("#FF722ED1", Wpf.Hex(((SolidColorBrush)border.Background).Color));

                ElTheme.SetMode(ElThemeMode.Dark);
                Wpf.DoEvents();
                Assert.Equal("#FF141414", Wpf.Hex(((SolidColorBrush)border.BorderBrush).Color));
                Assert.Equal("#FF722ED1", Wpf.Hex(((SolidColorBrush)border.Background).Color));
            }
            finally
            {
                ElTheme.SetPrimaryColor(ElPalette.DefaultPrimary);
                ElTheme.SetMode(ElThemeMode.Light);
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    private static SolidColorBrush Brush(Application app, string key) =>
        Assert.IsType<SolidColorBrush>(app.TryFindResource(key));
}
