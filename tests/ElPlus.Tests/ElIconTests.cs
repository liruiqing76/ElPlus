using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using ElPlus.Icons;

namespace ElPlus.Tests;

public class ElIconTests
{
    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var icon = new ElIcon();
            Assert.Null(icon.Data);
            Assert.True(double.IsNaN(icon.IconSize));
            Assert.Null(icon.Size);
            Assert.False(icon.Spin);
            Assert.Equal(ElSize.Default, ElSizeScope.GetEffectiveSize(icon));
        });
    }

    [Fact]
    public void Size_ShouldFollowThreeTiers()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var icon = new ElIcon { Data = ElIcons.Edit };
            var window = Wpf.ShowOffscreen(icon, 80, 80);
            try
            {
                Assert.Equal(16d, icon.EffectiveSize);
                Assert.Equal(16d, icon.ActualWidth, 0.5);

                icon.Size = ElSize.Small;
                Wpf.DoEvents();
                Assert.Equal(14d, icon.EffectiveSize);
                Assert.Equal(14d, icon.ActualWidth, 0.5);

                icon.Size = ElSize.Large;
                Wpf.DoEvents();
                Assert.Equal(18d, icon.EffectiveSize);
                Assert.Equal(18d, icon.ActualHeight, 0.5);

                icon.ClearValue(ElIcon.SizeProperty);
                Wpf.DoEvents();
                Assert.Equal(16d, icon.ActualWidth, 0.5);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void SizeScope_ShouldInheritToIcon()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var icon = new ElIcon { Data = ElIcons.Edit };
            var scope = new StackPanel();
            scope.Children.Add(icon);
            ElSizeScope.SetSize(scope, ElSize.Large);
            var window = Wpf.ShowOffscreen(scope, 120, 80);
            try
            {
                Assert.Equal(ElSize.Large, icon.Size);
                Assert.Equal(18d, icon.ActualWidth, 0.5);

                ElSizeScope.SetSize(scope, ElSize.Small);
                Wpf.DoEvents();
                Assert.Equal(14d, icon.ActualWidth, 0.5);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void IconSize_ShouldOverrideTier()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var icon = new ElIcon { Data = ElIcons.Edit, Size = ElSize.Small, IconSize = 24 };
            var window = Wpf.ShowOffscreen(icon, 80, 80);
            try
            {
                Assert.Equal(24d, icon.EffectiveSize);
                Assert.Equal(24d, icon.ActualWidth, 0.5);

                // 清除显式像素后回到档位令牌
                icon.ClearValue(ElIcon.IconSizeProperty);
                Wpf.DoEvents();
                Assert.Equal(14d, icon.ActualWidth, 0.5);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ButtonIcon_ShouldFollowHostFontSize()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var button = new ElButton { Icon = ElIcons.Search, Content = "搜索" };
            var window = Wpf.ShowOffscreen(button, 200, 80);
            try
            {
                var icon = Assert.IsType<ElIcon>(button.Template!.FindName("IconElem", button));
                Assert.Equal(button.FontSize, icon.ActualWidth, 0.5);

                button.Size = ElSize.Small;
                Wpf.DoEvents();
                Assert.Equal(button.FontSize, icon.ActualWidth, 0.5);

                button.Size = ElSize.Large;
                Wpf.DoEvents();
                Assert.Equal(button.FontSize, icon.ActualWidth, 0.5);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Spin_ShouldAnimateOnlyWhenVisible()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var icon = new ElIcon { Data = ElIcons.Loading, Spin = true };
            var window = Wpf.ShowOffscreen(icon, 80, 80);
            try
            {
                var transform = Assert.IsType<RotateTransform>(icon.Template!.FindName(ElIcon.PartSpinTransform, icon));
                Assert.True(transform.HasAnimatedProperties);

                // 不可见即停表并复位角度
                icon.Visibility = Visibility.Collapsed;
                Wpf.DoEvents();
                Assert.False(transform.HasAnimatedProperties);
                Assert.Equal(0d, transform.Angle);

                // 重新可见时恢复旋转
                icon.Visibility = Visibility.Visible;
                Wpf.DoEvents();
                Assert.True(transform.HasAnimatedProperties);

                // 关闭 Spin 也停表
                icon.Spin = false;
                Wpf.DoEvents();
                Assert.False(transform.HasAnimatedProperties);
                Assert.Equal(0d, transform.Angle);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Foreground_ShouldBeTokenized_AndSwitchWithTheme()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var icon = new ElIcon { Data = ElIcons.Edit };
            var window = Wpf.ShowOffscreen(icon, 80, 80);
            try
            {
                var path = Assert.IsType<Path>(icon.Template!.FindName(ElIcon.PartPath, icon));
                var light = ColorOf(path.Fill);
                Assert.Equal(ColorOf(Application.Current!.FindResource("ElBrushTextRegular") as Brush), light);

                ElTheme.SetMode(ElThemeMode.Dark);
                Wpf.DoEvents();
                var dark = ColorOf(path.Fill);
                Assert.Equal(ColorOf(Application.Current!.FindResource("ElBrushTextRegular") as Brush), dark);
                Assert.NotEqual(light, dark);

                ElTheme.SetMode(ElThemeMode.Light);
                Wpf.DoEvents();
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    private static Color ColorOf(Brush? brush) =>
        Assert.IsType<SolidColorBrush>(brush).Color;
}
