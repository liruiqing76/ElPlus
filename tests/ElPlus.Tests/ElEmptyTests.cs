using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ElPlus.Icons;

namespace ElPlus.Tests;

public class ElEmptyTests
{
    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var empty = new ElEmpty();
            Assert.Equal("暂无数据", empty.Description);
            Assert.Null(empty.Image);
            Assert.Null(empty.Content);
        });
    }

    [Fact]
    public void Template_ShouldShowIllustration_AndCollapseExtraWhenNoContent()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var empty = new ElEmpty();
            var window = Wpf.ShowOffscreen(empty, 320, 260);
            try
            {
                Assert.NotNull(empty.Template);
                Assert.IsType<Border>(empty.Template!.FindName(ElEmpty.PartRoot, empty));
                var illustration = Assert.IsType<Border>(empty.Template.FindName(ElEmpty.PartIllustration, empty));
                var customImage = Assert.IsType<Image>(empty.Template.FindName(ElEmpty.PartCustomImage, empty));
                var description = Assert.IsType<TextBlock>(empty.Template.FindName(ElEmpty.PartDescription, empty));
                var extra = Assert.IsType<Border>(empty.Template.FindName(ElEmpty.PartExtra, empty));

                Assert.Equal(Visibility.Visible, illustration.Visibility);
                Assert.Equal(Visibility.Collapsed, customImage.Visibility);
                Assert.Equal(Visibility.Collapsed, extra.Visibility);
                Assert.Equal("暂无数据", description.Text);
                Assert.Equal(ColorOf("ElBrushFillLight"), ColorOf(illustration.Background));
                Assert.Equal(ColorOf("ElBrushTextSecondary"), ColorOf(description.Foreground));
                Assert.Equal(14d, description.FontSize);

                var icon = FindDescendant<ElIcon>(illustration);
                Assert.Equal(ElIcons.Box, icon.Data);

                empty.Content = "操作按钮";
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, extra.Visibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Image_ShouldSwapIllustrationWithCustomImage()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var empty = new ElEmpty();
            var window = Wpf.ShowOffscreen(empty, 320, 260);
            try
            {
                var illustration = Assert.IsType<Border>(empty.Template!.FindName(ElEmpty.PartIllustration, empty));
                var customImage = Assert.IsType<Image>(empty.Template.FindName(ElEmpty.PartCustomImage, empty));

                var source = new DrawingImage();
                empty.Image = source;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, illustration.Visibility);
                Assert.Equal(Visibility.Visible, customImage.Visibility);
                Assert.Same(source, customImage.Source);

                empty.Image = null;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, illustration.Visibility);
                Assert.Equal(Visibility.Collapsed, customImage.Visibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    private static T FindDescendant<T>(DependencyObject parent) where T : DependencyObject
    {
        var count = VisualTreeHelper.GetChildrenCount(parent);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T match)
            {
                return match;
            }

            try
            {
                return FindDescendant<T>(child);
            }
            catch (InvalidOperationException)
            {
                // 当前分支没有目标，继续下一分支
            }
        }

        throw new InvalidOperationException($"找不到 {typeof(T).Name}");
    }

    private static Color ColorOf(string tokenKey) =>
        ColorOf(Assert.IsType<SolidColorBrush>(Application.Current!.TryFindResource(tokenKey)));

    private static Color ColorOf(Brush brush) =>
        Assert.IsType<SolidColorBrush>(brush).Color;
}
