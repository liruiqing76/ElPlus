using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace ElPlus.Tests;

public class ElCardTests
{
    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var card = new ElCard();
            Assert.Equal(ElCardShadow.Always, card.Shadow);
            Assert.Null(card.Header);
            Assert.Null(card.HeaderTemplate);
        });
    }

    [Fact]
    public void Template_ShouldLoad_HeaderCollapsesWhenNull_AndShowsWhenSet()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var card = new ElCard { Content = "正文" };
            var window = Wpf.ShowOffscreen(card, 320, 200);
            try
            {
                Assert.NotNull(card.Template);
                Assert.IsType<Grid>(card.Template!.FindName(ElCard.PartRoot, card));
                var shadow = Assert.IsType<Border>(card.Template.FindName(ElCard.PartShadow, card));
                var surface = Assert.IsType<Border>(card.Template.FindName(ElCard.PartSurface, card));
                var header = Assert.IsType<Border>(card.Template.FindName(ElCard.PartHeader, card));
                var headerContent = Assert.IsType<ContentPresenter>(card.Template.FindName("PART_HeaderContent", card));
                var body = Assert.IsType<ContentPresenter>(card.Template.FindName(ElCard.PartBody, card));

                Assert.Equal(Visibility.Collapsed, header.Visibility);
                Assert.Equal("正文", body.Content);
                Assert.NotNull(shadow.Effect);
                Assert.Equal(CornerRadiusOf("ElCardRadius"), surface.CornerRadius);
                Assert.Equal(ColorOf("ElBrushBgBase"), ColorOf(surface.Background));
                Assert.Equal(ColorOf("ElBrushBorderLight"), ColorOf(surface.BorderBrush));
                Assert.Equal(PaddingOf("ElCardPadding"), card.Padding);

                card.Header = "卡片标题";
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, header.Visibility);
                Assert.Equal("卡片标题", headerContent.Content);
                Assert.Equal(PaddingOf("ElCardHeaderPadding"), header.Padding);
                Assert.Equal(16d, TextElement.GetFontSize(headerContent));

                card.Header = null;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, header.Visibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Shadow_ShouldFollowPolicy()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var card = new ElCard();
            var window = Wpf.ShowOffscreen(card, 320, 200);
            try
            {
                var shadow = Assert.IsType<Border>(card.Template!.FindName(ElCard.PartShadow, card));
                Assert.NotNull(shadow.Effect);

                card.Shadow = ElCardShadow.Hover;
                Wpf.DoEvents();
                Assert.Null(shadow.Effect);

                card.Shadow = ElCardShadow.Never;
                Wpf.DoEvents();
                Assert.Null(shadow.Effect);

                card.Shadow = ElCardShadow.Always;
                Wpf.DoEvents();
                Assert.NotNull(shadow.Effect);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Colors_ShouldFollowThemeSwitch()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var app = Application.Current!;
            var card = new ElCard { Content = "正文" };
            var window = Wpf.ShowOffscreen(card, 320, 200);
            try
            {
                var surface = Assert.IsType<Border>(card.Template!.FindName(ElCard.PartSurface, card));
                var light = ColorOf(surface.Background);
                ElTheme.SetMode(ElThemeMode.Dark);
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushBgBase"), ColorOf(surface.Background));
                Assert.NotEqual(light, ColorOf(surface.Background));
            }
            finally
            {
                window.Close();
                ElTheme.Apply(app, ElThemeMode.Light, ElPalette.DefaultPrimary);
                Wpf.DoEvents();
            }
        });
    }

    private static Color ColorOf(string tokenKey) =>
        ColorOf(Assert.IsType<SolidColorBrush>(Application.Current!.TryFindResource(tokenKey)));

    private static Color ColorOf(Brush brush) =>
        Assert.IsType<SolidColorBrush>(brush).Color;

    private static CornerRadius CornerRadiusOf(string tokenKey) =>
        Assert.IsType<CornerRadius>(Application.Current!.TryFindResource(tokenKey));

    private static Thickness PaddingOf(string tokenKey) =>
        Assert.IsType<Thickness>(Application.Current!.TryFindResource(tokenKey));
}
