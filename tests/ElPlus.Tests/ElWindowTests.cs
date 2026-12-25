using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ElPlus.Tests;

public class ElWindowTests
{
    [Fact]
    public void Service_Create_ShouldApplyOptionsAndScopes()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var window = ElWindowService.Create(new ElWindowOptions
            {
                Title = "独立窗口",
                Width = 420,
                Height = 260,
                MinWidth = 320,
                MinHeight = 200,
                ShowInTaskbar = false,
                ResizeMode = ResizeMode.NoResize,
                WindowStartupLocation = WindowStartupLocation.Manual,
                Topmost = true,
                Size = ElSize.Small,
                Locale = ElLocale.EnUS,
                Theme = ElThemes.Compact,
            });

            Assert.IsType<ElWindow>(window);
            Assert.Equal("独立窗口", window.Title);
            Assert.Equal(420, window.Width);
            Assert.Equal(260, window.Height);
            Assert.Equal(320, window.MinWidth);
            Assert.Equal(200, window.MinHeight);
            Assert.False(window.ShowInTaskbar);
            Assert.Equal(ResizeMode.NoResize, window.ResizeMode);
            Assert.True(window.Topmost);
            Assert.Equal(ElSize.Small, ElSizeScope.GetSize(window));
            Assert.Same(ElLocale.EnUS, ElConfigScope.GetLocale(window));
            Assert.Same(ElThemes.Compact, ElConfigScope.GetTheme(window));
        });
    }

    [Fact]
    public void Style_ShouldFollowThemeTokens()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var app = Application.Current!;
            var window = new ElWindow
            {
                Content = new TextBlock { Text = "ElWindow" },
                Width = 240,
                Height = 140,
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
                Assert.Equal(ColorOf(app, "ElBrushBgPage"), ColorOf(window.Background));
                Assert.Equal(ColorOf(app, "ElBrushTextRegular"), ColorOf(window.Foreground));
                Assert.Equal(app.FindResource("ElFontFamily"), window.FontFamily);

                var light = ColorOf(window.Background);
                ElTheme.SetMode(ElThemeMode.Dark);
                Wpf.DoEvents();
                Assert.Equal(ColorOf(app, "ElBrushBgPage"), ColorOf(window.Background));
                Assert.NotEqual(light, ColorOf(window.Background));
            }
            finally
            {
                window.Close();
                ElTheme.Apply(app, ElThemeMode.Light, ElPalette.DefaultPrimary);
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Create_ShouldRejectNullOptions()
    {
        Assert.Throws<ArgumentNullException>(() => ElWindowService.Create(null!));
        Assert.Throws<ArgumentNullException>(() => ElWindowService.Show(null!));
        Assert.Throws<ArgumentNullException>(() => ElWindowService.ShowDialog(null!));
    }

    private static Color ColorOf(Brush? brush) => Assert.IsType<SolidColorBrush>(brush).Color;

    private static Color ColorOf(Application app, string key) => Assert.IsType<SolidColorBrush>(app.FindResource(key)).Color;
}
