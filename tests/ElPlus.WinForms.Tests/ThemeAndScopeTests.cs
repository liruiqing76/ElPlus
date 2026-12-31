using System.Drawing;
using System.Windows.Forms;

namespace ElPlus.WinForms.Tests;

public class ThemeAndScopeTests
{
    [Fact]
    public void BuiltInThemes_ShouldExposeAllThirteenThemes()
    {
        Assert.Equal(
            new[] { "Light", "Dark", "Compact", "Rounded", "HighContrast", "Ocean", "Violet", "Fluent", "Midnight", "Material", "Carbon", "Nord", "Catppuccin" },
            ElBuiltInThemes.BuiltIn.Select(t => t.Name).ToArray());
    }

    [Fact]
    public void ApplyThemes_ShouldResolveCoreColors()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Apply("Light");
                Assert.Equal(Color.FromArgb(255, 0x40, 0x9E, 0xFF), ElWinThemeManager.Current.Color("Primary"));
                Assert.Equal(Color.FromArgb(255, 0xF2, 0xF3, 0xF5), ElWinThemeManager.Current.Color("BgPage"));

                ElWinThemeManager.SetMode(ElThemeMode.Dark);
                Assert.Equal(ElThemeMode.Dark, ElWinThemeManager.Current.Mode);
                Assert.Equal(Color.FromArgb(255, 0x0A, 0x0A, 0x0A), ElWinThemeManager.Current.Color("BgPage"));

                ElWinThemeManager.Apply("Ocean");
                Assert.Equal(Color.FromArgb(255, 0x0E, 0x7C, 0x86), ElWinThemeManager.Current.Color("Primary"));

                ElWinThemeManager.Apply("Fluent");
                Assert.Equal(Color.FromArgb(255, 0x00, 0x67, 0xC0), ElWinThemeManager.Current.Color("Primary"));
                Assert.Equal(32d, ElWinThemeManager.Current.ControlHeight(ElSize.Default));
                Assert.Equal("Segoe UI Variable Text, Segoe UI", ElWinThemeManager.Current.DefaultFontFamily);

                ElWinThemeManager.Apply("Midnight");
                Assert.Equal(ElThemeMode.Dark, ElWinThemeManager.Current.Mode);
                Assert.Equal(Color.FromArgb(255, 0x6C, 0x8C, 0xFF), ElWinThemeManager.Current.Color("Primary"));
                Assert.Equal(Color.FromArgb(255, 0x0A, 0x0F, 0x1F), ElWinThemeManager.Current.Color("BgPage"));
                Assert.Equal(Color.FromArgb(255, 0x11, 0x1A, 0x2E), ElWinThemeManager.Current.Color("BgBase"));
                Assert.Equal(34d, ElWinThemeManager.Current.ControlHeight(ElSize.Default));
                Assert.Equal(12d, ElWinThemeManager.Current.Scalar(ElTokenKeys.CornerRadiusLarge));

                ElWinThemeManager.Apply("Material");
                Assert.Equal(ElThemeMode.Light, ElWinThemeManager.Current.Mode);
                Assert.Equal(Color.FromArgb(255, 0x67, 0x50, 0xA4), ElWinThemeManager.Current.Color("Primary"));
                Assert.Equal(Color.FromArgb(255, 0x14, 0x6C, 0x2E), ElWinThemeManager.Current.Color("Success"));
                Assert.Equal(Color.FromArgb(255, 0xF3, 0xED, 0xF7), ElWinThemeManager.Current.Color("BgPage"));
                Assert.Equal(40d, ElWinThemeManager.Current.ControlHeight(ElSize.Default));
                Assert.Equal(16d, ElWinThemeManager.Current.Scalar(ElTokenKeys.CornerRadiusLarge));
                Assert.Equal("Roboto, Segoe UI", ElWinThemeManager.Current.DefaultFontFamily);

                ElWinThemeManager.Apply("Carbon");
                Assert.Equal(ElThemeMode.Light, ElWinThemeManager.Current.Mode);
                Assert.Equal(Color.FromArgb(255, 0x0F, 0x62, 0xFE), ElWinThemeManager.Current.Color("Primary"));
                Assert.Equal(Color.FromArgb(255, 0x19, 0x80, 0x38), ElWinThemeManager.Current.Color("Success"));
                Assert.Equal(Color.FromArgb(255, 0xF4, 0xF4, 0xF4), ElWinThemeManager.Current.Color("BgPage"));
                Assert.Equal(Color.FromArgb(255, 0x16, 0x16, 0x16), ElWinThemeManager.Current.Color("TextPrimary"));
                Assert.Equal(2d, ElWinThemeManager.Current.Scalar(ElTokenKeys.CornerRadiusBase));
                Assert.Equal("IBM Plex Sans, Segoe UI", ElWinThemeManager.Current.DefaultFontFamily);

                ElWinThemeManager.Apply("Nord");
                Assert.Equal(ElThemeMode.Dark, ElWinThemeManager.Current.Mode);
                Assert.Equal(Color.FromArgb(255, 0x5E, 0x81, 0xAC), ElWinThemeManager.Current.Color("Primary"));
                Assert.Equal(Color.FromArgb(255, 0xA3, 0xBE, 0x8C), ElWinThemeManager.Current.Color("Success"));
                Assert.Equal(Color.FromArgb(255, 0x2E, 0x34, 0x40), ElWinThemeManager.Current.Color("BgPage"));
                Assert.Equal(Color.FromArgb(255, 0x3B, 0x42, 0x52), ElWinThemeManager.Current.Color("BgBase"));
                Assert.Equal(34d, ElWinThemeManager.Current.ControlHeight(ElSize.Default));
                Assert.Equal(6d, ElWinThemeManager.Current.Scalar(ElTokenKeys.CornerRadiusBase));

                ElWinThemeManager.Apply("Catppuccin");
                Assert.Equal(ElThemeMode.Dark, ElWinThemeManager.Current.Mode);
                Assert.Equal(Color.FromArgb(255, 0x72, 0x87, 0xFD), ElWinThemeManager.Current.Color("Primary"));
                Assert.Equal(Color.FromArgb(255, 0x40, 0xA0, 0x2B), ElWinThemeManager.Current.Color("Success"));
                Assert.Equal(Color.FromArgb(255, 0x18, 0x18, 0x25), ElWinThemeManager.Current.Color("BgPage"));
                Assert.Equal(Color.FromArgb(255, 0x1E, 0x1E, 0x2E), ElWinThemeManager.Current.Color("BgBase"));
                Assert.Equal(36d, ElWinThemeManager.Current.ControlHeight(ElSize.Default));
                Assert.Equal(14d, ElWinThemeManager.Current.Scalar(ElTokenKeys.CornerRadiusLarge));
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void ThemeChanged_ShouldBeRaisedOnApplyAndModeChange()
    {
        var count = 0;
        void Handler(object? sender, EventArgs e) => count++;
        WinFormsTestHost.Run(() =>
        {
            ElWinThemeManager.ThemeChanged += Handler;
            try
            {
                ElWinThemeManager.Apply("Compact");
                ElWinThemeManager.ToggleMode();
                ElWinThemeManager.Reset();
                Assert.Equal(3, count);
            }
            finally
            {
                ElWinThemeManager.ThemeChanged -= Handler;
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void SizeScope_ShouldInheritFromParentAndAllowOverride()
    {
        WinFormsTestHost.Run(() =>
        {
            using var host = new Panel();
            var button = new ElButton();
            host.Controls.Add(button);

            ElWinSizeScope.SetSize(host, ElSize.Small);
            Assert.Equal(ElSize.Small, button.EffectiveSize);

            button.ControlSize = ElSize.Large;
            Assert.Equal(ElSize.Large, button.EffectiveSize);

            button.ControlSize = null;
            Assert.Equal(ElSize.Small, button.EffectiveSize);

            ElWinSizeScope.SetSize(host, null);
            Assert.Equal(ElSize.Default, button.EffectiveSize);
        });
    }

    [Fact]
    public void LocalThemeScope_ShouldApplyToSubtree()
    {
        WinFormsTestHost.Run(() =>
        {
            ElWinThemeManager.Reset();
            using var host = new Panel();
            var button = new ElButton();
            host.Controls.Add(button);

            ElWinConfigScope.SetTheme(host, ElBuiltInThemes.Dark);
            var resolved = ElWinThemeManager.ResolveFor(button);
            Assert.Equal("Dark", resolved.Name);
            Assert.Equal(Color.FromArgb(255, 0x0A, 0x0A, 0x0A), resolved.Color("BgPage"));
        });
    }

    [Fact]
    public void LocalThemeScope_ShouldInvalidateCacheWhenSpecContentChanges()
    {
        WinFormsTestHost.Run(() =>
        {
            ElWinThemeManager.Reset();
            using var host = new Panel();
            var spec = ElThemeSpec.Create("Local", ElThemeMode.Light)
                .WithToken(ElTokenKeys.FontSizeBase, 12d);
            ElWinConfigScope.SetTheme(host, spec);

            var first = ElWinThemeManager.ResolveFor(host);
            Assert.Equal(12d, first.Scalar(ElTokenKeys.FontSizeBase));

            // ElThemeSpec 可变：原地 WithToken 后局部缓存必须重建，不能停留在旧快照。
            spec.WithToken(ElTokenKeys.FontSizeBase, 18d);
            var second = ElWinThemeManager.ResolveFor(host);
            Assert.NotSame(first, second);
            Assert.Equal(18d, second.Scalar(ElTokenKeys.FontSizeBase));

            // 内容未变时仍应命中缓存。
            Assert.Same(second, ElWinThemeManager.ResolveFor(host));
        });
    }
}
