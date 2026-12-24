using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ElPlus.Tests;

public class ElDividerTests
{
    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var divider = new ElDivider();
            Assert.Equal(ElDividerDirection.Horizontal, divider.Direction);
            Assert.Equal(ElDividerContentPosition.Center, divider.ContentPosition);
            Assert.Equal(ElDividerBorderStyle.Solid, divider.BorderStyle);
            Assert.Null(divider.Content);
        });
    }

    [Fact]
    public void Template_ShouldLoad_AndExposeParts()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var divider = new ElDivider { Content = "标题" };
            var window = Wpf.ShowOffscreen(divider, 300, 120);
            try
            {
                Assert.NotNull(divider.Template);
                Assert.IsType<Grid>(divider.Template!.FindName(ElDivider.PartRoot, divider));
                var line = Assert.IsType<System.Windows.Shapes.Rectangle>(divider.Template.FindName(ElDivider.PartLine, divider));
                var mask = Assert.IsType<Border>(divider.Template.FindName(ElDivider.PartContentMask, divider));
                var content = Assert.IsType<ContentPresenter>(divider.Template.FindName(ElDivider.PartContent, divider));
                Assert.Equal(1d, line.Height);
                Assert.Equal(Visibility.Visible, mask.Visibility);
                Assert.Equal("标题", content.Content);
                Assert.Equal(ColorOf("ElBrushBorderLight"), ColorOf(line.Fill));
                Assert.Equal(ColorOf("ElBrushBgBase"), ColorOf(mask.Background));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ContentPosition_ShouldMoveTextMask_AndNullContentShouldHideIt()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var divider = new ElDivider { Content = "标题" };
            var window = Wpf.ShowOffscreen(divider, 300, 120);
            try
            {
                var mask = Assert.IsType<Border>(divider.Template!.FindName(ElDivider.PartContentMask, divider));
                Assert.Equal(HorizontalAlignment.Center, mask.HorizontalAlignment);

                divider.ContentPosition = ElDividerContentPosition.Left;
                Wpf.DoEvents();
                Assert.Equal(HorizontalAlignment.Left, mask.HorizontalAlignment);

                divider.ContentPosition = ElDividerContentPosition.Right;
                Wpf.DoEvents();
                Assert.Equal(HorizontalAlignment.Right, mask.HorizontalAlignment);

                divider.Content = null;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, mask.Visibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void VerticalDirection_ShouldTurnLineVertical_AndHideContent()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var divider = new ElDivider { Content = "标题", Direction = ElDividerDirection.Vertical };
            var window = Wpf.ShowOffscreen(divider, 200, 120);
            try
            {
                var root = Assert.IsType<Grid>(divider.Template!.FindName(ElDivider.PartRoot, divider));
                var line = Assert.IsType<System.Windows.Shapes.Rectangle>(divider.Template.FindName(ElDivider.PartLine, divider));
                var mask = Assert.IsType<Border>(divider.Template.FindName(ElDivider.PartContentMask, divider));

                Assert.True(double.IsNaN(line.Height));
                Assert.Equal(1d, line.Width);
                Assert.Equal(1d, root.Width);
                Assert.Equal(Visibility.Collapsed, mask.Visibility);
                Assert.Equal(new Thickness(8, 0, 8, 0), divider.Margin);
                Assert.Equal(HorizontalAlignment.Center, divider.HorizontalAlignment);
                Assert.Equal(VerticalAlignment.Stretch, divider.VerticalAlignment);

                divider.Direction = ElDividerDirection.Horizontal;
                Wpf.DoEvents();
                Assert.Equal(1d, line.Height);
                Assert.Equal(new Thickness(0, 24, 0, 24), divider.Margin);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void LineColor_ShouldFollowThemeSwitch()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var app = Application.Current!;
            var divider = new ElDivider();
            var window = Wpf.ShowOffscreen(divider, 300, 120);
            try
            {
                var line = Assert.IsType<System.Windows.Shapes.Rectangle>(divider.Template!.FindName(ElDivider.PartLine, divider));
                var light = ColorOf(line.Fill);

                ElTheme.SetMode(ElThemeMode.Dark);
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushBorderLight"), ColorOf(line.Fill));
                Assert.NotEqual(light, ColorOf(line.Fill));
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
}
