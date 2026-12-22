using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ElPlus.Icons;

namespace ElPlus.Tests;

public class ElLinkTests
{
    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var link = new ElLink();
            Assert.Equal(ElLinkType.Default, link.Type);
            Assert.Equal(ElLinkUnderline.Hover, link.Underline);
            Assert.Null(link.Icon);
            Assert.Null(link.Href);
            Assert.Null(link.Size);
            Assert.Equal(ElSize.Default, ElSizeScope.GetEffectiveSize(link));
        });
    }

    [Fact]
    public void Template_ShouldLoad_AndExposeParts()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var link = new ElLink { Content = "链接" };
            var window = Wpf.ShowOffscreen(link);
            try
            {
                Assert.NotNull(link.Template);
                Assert.IsType<Grid>(link.Template!.FindName(ElLink.PartRoot, link));
                Assert.IsType<ContentPresenter>(link.Template.FindName(ElLink.PartContent, link));
                var underline = Assert.IsType<Border>(link.Template.FindName(ElLink.PartUnderline, link));
                var icon = Assert.IsType<ElIcon>(link.Template.FindName("IconElem", link));

                Assert.Equal(Visibility.Collapsed, underline.Visibility);
                Assert.Equal(Visibility.Collapsed, icon.Visibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Type_ShouldMapToSemanticBrushes_AndFollowThemeSwitch()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var app = Application.Current!;
            var link = new ElLink { Content = "链接" };
            var window = Wpf.ShowOffscreen(link);
            try
            {
                Assert.Equal(ColorOf("ElBrushTextRegular"), ColorOf(link.Foreground));

                var cases = new (ElLinkType Type, string Token)[]
                {
                    (ElLinkType.Primary, "ElBrushPrimary"),
                    (ElLinkType.Success, "ElBrushSuccess"),
                    (ElLinkType.Warning, "ElBrushWarning"),
                    (ElLinkType.Danger, "ElBrushDanger"),
                    (ElLinkType.Info, "ElBrushInfo"),
                };

                foreach (var (type, token) in cases)
                {
                    link.Type = type;
                    Wpf.DoEvents();
                    Assert.Equal(ColorOf(token), ColorOf(link.Foreground));
                }

                // 下划线颜色跟随 Foreground（TemplateBinding）
                link.Type = ElLinkType.Default;
                link.Underline = ElLinkUnderline.Always;
                Wpf.DoEvents();
                var underline = Assert.IsType<Border>(link.Template!.FindName(ElLink.PartUnderline, link));
                Assert.Equal(ColorOf("ElBrushTextRegular"), ColorOf(underline.Background));

                // 切深色主题应实时刷新（主色语义色在明暗间不变，这里用随主题变化的常规文字色验证）
                var lightColor = ColorOf(link.Foreground);
                ElTheme.SetMode(ElThemeMode.Dark);
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushTextRegular"), ColorOf(link.Foreground));
                Assert.NotEqual(lightColor, ColorOf(link.Foreground));
                Assert.Equal(ColorOf("ElBrushTextRegular"), ColorOf(underline.Background));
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
    public void Underline_ShouldFollowModeAndDisabled()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var link = new ElLink { Content = "链接" };
            var window = Wpf.ShowOffscreen(link);
            try
            {
                var underline = Assert.IsType<Border>(link.Template!.FindName(ElLink.PartUnderline, link));

                // 默认 Hover 且未悬停：不显示
                Assert.Equal(Visibility.Collapsed, underline.Visibility);

                link.Underline = ElLinkUnderline.Always;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, underline.Visibility);

                link.Underline = ElLinkUnderline.Never;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, underline.Visibility);

                // 禁用时 Always 也不显示
                link.Underline = ElLinkUnderline.Always;
                link.IsEnabled = false;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, underline.Visibility);

                link.IsEnabled = true;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, underline.Visibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Size_ShouldSwitchFontSize_AcrossThreeTiers()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var link = new ElLink { Content = "链接", Icon = ElIcons.Link };
            var window = Wpf.ShowOffscreen(link);
            try
            {
                var icon = Assert.IsType<ElIcon>(link.Template!.FindName("IconElem", link));

                Assert.Equal(14d, link.FontSize);
                Assert.Equal(14d, icon.IconSize);

                link.Size = ElSize.Small;
                Wpf.DoEvents();
                Assert.Equal(12d, link.FontSize);
                Assert.Equal(12d, icon.IconSize);

                link.Size = ElSize.Large;
                Wpf.DoEvents();
                Assert.Equal(16d, link.FontSize);
                Assert.Equal(16d, icon.IconSize);

                link.Size = null;
                Wpf.DoEvents();
                Assert.Equal(14d, link.FontSize);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Size_ShouldInheritFromElSizeScope_AndLocalSizeOverrides()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var link = new ElLink { Content = "继承" };
            var panel = new StackPanel { Children = { link } };
            var window = Wpf.ShowOffscreen(panel, 240, 200);
            try
            {
                ElSizeScope.SetSize(panel, ElSize.Small);
                Wpf.DoEvents();
                Assert.Equal(ElSize.Small, link.Size);
                Assert.Equal(12d, link.FontSize);

                link.Size = ElSize.Large;
                Wpf.DoEvents();
                Assert.Equal(16d, link.FontSize);

                link.Size = null;
                Wpf.DoEvents();
                Assert.Equal(12d, link.FontSize);

                ElSizeScope.ClearSize(panel);
                Wpf.DoEvents();
                Assert.Null(link.Size);
                Assert.Equal(14d, link.FontSize);
            }
            finally
            {
                ElSizeScope.ClearSize(panel);
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Disabled_ShouldUsePlaceholderOrLight5_AndSuppressClick()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var link = new ElLink { Content = "禁用", Href = "https://example.com" };
            var clicks = 0;
            var navigations = 0;
            link.Click += (_, _) => clicks++;
            link.RequestNavigate += (_, _) => navigations++;

            var window = Wpf.ShowOffscreen(link);
            try
            {
                link.IsEnabled = false;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushTextPlaceholder"), ColorOf(link.Foreground));
                Assert.Same(Cursors.Arrow, link.Cursor);

                InvokeOnClick(link);
                Assert.Equal(0, clicks);
                Assert.Equal(0, navigations);

                link.Type = ElLinkType.Primary;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushPrimaryLight5"), ColorOf(link.Foreground));

                link.Type = ElLinkType.Danger;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushDangerLight5"), ColorOf(link.Foreground));

                link.IsEnabled = true;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushDanger"), ColorOf(link.Foreground));
                Assert.Same(Cursors.Hand, link.Cursor);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Icon_ShouldShowWhenSet()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var link = new ElLink { Content = "链接" };
            var window = Wpf.ShowOffscreen(link);
            try
            {
                var icon = Assert.IsType<ElIcon>(link.Template!.FindName("IconElem", link));
                Assert.Equal(Visibility.Collapsed, icon.Visibility);

                link.Icon = ElIcons.Search;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, icon.Visibility);
                Assert.Same(ElIcons.Search, icon.Data);
                Assert.Equal(link.FontSize, icon.IconSize);

                link.Icon = null;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, icon.Visibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Click_ShouldRaiseRequestNavigate_OnlyWhenHrefSet()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var link = new ElLink { Content = "链接", Href = "https://example.com" };
            var clicks = 0;
            var navigations = 0;
            link.Click += (_, _) => clicks++;
            link.RequestNavigate += (_, _) => navigations++;

            var window = Wpf.ShowOffscreen(link);
            try
            {
                InvokeOnClick(link);
                Assert.Equal(1, clicks);
                Assert.Equal(1, navigations);

                link.Href = null;
                InvokeOnClick(link);
                Assert.Equal(2, clicks);
                Assert.Equal(1, navigations);

                link.Href = "   ";
                InvokeOnClick(link);
                Assert.Equal(3, clicks);
                Assert.Equal(1, navigations);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    private static Color ColorOf(string tokenKey) =>
        ColorOf(Assert.IsType<SolidColorBrush>(Application.Current!.TryFindResource(tokenKey)));

    private static Color ColorOf(Brush brush) =>
        Assert.IsType<SolidColorBrush>(brush).Color;

    private static void InvokeOnClick(ElLink link)
    {
        var method = typeof(ElLink).GetMethod("OnClick", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(method);
        method!.Invoke(link, null);
    }
}
