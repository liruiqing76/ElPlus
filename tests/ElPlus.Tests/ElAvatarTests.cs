using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ElPlus.Icons;

namespace ElPlus.Tests;

public class ElAvatarTests
{
    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var avatar = new ElAvatar();
            Assert.Equal(ElAvatarShape.Circle, avatar.Shape);
            Assert.Null(avatar.Icon);
            Assert.Null(avatar.Source);
            Assert.Null(avatar.Size);
            Assert.Equal(ElSize.Default, ElSizeScope.GetEffectiveSize(avatar));
        });
    }

    [Fact]
    public void Template_ShouldLoad_AndExposeParts()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var avatar = new ElAvatar { Content = "张" };
            var window = Wpf.ShowOffscreen(avatar, 160, 120);
            try
            {
                Assert.NotNull(avatar.Template);
                var root = Assert.IsType<Border>(avatar.Template!.FindName(ElAvatar.PartRoot, avatar));
                Assert.IsType<Border>(avatar.Template.FindName(ElAvatar.PartImage, avatar));
                var content = Assert.IsType<ContentPresenter>(avatar.Template.FindName(ElAvatar.PartContent, avatar));
                Assert.Equal("张", content.Content);
                Assert.Equal(CornerRadiusOf("ElAvatarRadiusCircle"), root.CornerRadius);
                Assert.Equal(ColorOf("ElBrushFill"), ColorOf(root.Background));
                Assert.Equal(40d, avatar.ActualWidth);
                Assert.Equal(40d, avatar.ActualHeight);
                Assert.Equal(18d, avatar.FontSize);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Size_ShouldSwitchBoxAndFontSize_AcrossThreeTiers()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var avatar = new ElAvatar { Content = "张" };
            var window = Wpf.ShowOffscreen(avatar, 160, 120);
            try
            {
                avatar.Size = ElSize.Small;
                Wpf.DoEvents();
                Assert.Equal(24d, avatar.ActualWidth);
                Assert.Equal(24d, avatar.ActualHeight);
                Assert.Equal(12d, avatar.FontSize);

                avatar.Size = ElSize.Large;
                Wpf.DoEvents();
                Assert.Equal(56d, avatar.ActualWidth);
                Assert.Equal(56d, avatar.ActualHeight);
                Assert.Equal(24d, avatar.FontSize);

                avatar.Size = null;
                Wpf.DoEvents();
                Assert.Equal(40d, avatar.ActualHeight);
                Assert.Equal(18d, avatar.FontSize);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Shape_Square_ShouldUseSmallCornerRadiusOnRootAndImage()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var avatar = new ElAvatar { Shape = ElAvatarShape.Square };
            var window = Wpf.ShowOffscreen(avatar, 160, 120);
            try
            {
                var root = Assert.IsType<Border>(avatar.Template!.FindName(ElAvatar.PartRoot, avatar));
                var image = Assert.IsType<Border>(avatar.Template.FindName(ElAvatar.PartImage, avatar));
                Assert.Equal(CornerRadiusOf("ElAvatarRadiusSquare"), root.CornerRadius);
                Assert.Equal(CornerRadiusOf("ElAvatarRadiusSquare"), image.CornerRadius);

                avatar.Shape = ElAvatarShape.Circle;
                Wpf.DoEvents();
                Assert.Equal(CornerRadiusOf("ElAvatarRadiusCircle"), root.CornerRadius);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void IconAndSource_ShouldFillAvatar()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var avatar = new ElAvatar { Icon = ElIcons.UserFilled };
            var window = Wpf.ShowOffscreen(avatar, 160, 120);
            try
            {
                var image = Assert.IsType<Border>(avatar.Template!.FindName(ElAvatar.PartImage, avatar));
                Assert.Null(avatar.Content);
                Assert.Equal(ElIcons.UserFilled, avatar.Icon);
                Assert.IsType<ImageBrush>(image.Background);

                var source = new DrawingImage();
                avatar.Source = source;
                Wpf.DoEvents();
                var brush = Assert.IsType<ImageBrush>(image.Background);
                Assert.Same(source, brush.ImageSource);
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

    private static CornerRadius CornerRadiusOf(string tokenKey) =>
        Assert.IsType<CornerRadius>(Application.Current!.TryFindResource(tokenKey));
}
