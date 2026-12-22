using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using ElPlus.Icons;

namespace ElPlus.Tests;

public class ElAlertTests
{
    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var alert = new ElAlert();
            Assert.Equal(ElAlertType.Info, alert.Type);
            Assert.Equal(ElAlertEffect.Light, alert.Effect);
            Assert.Null(alert.Description);
            Assert.False(alert.Closable);
            Assert.False(alert.ShowIcon);
            Assert.False(alert.Center);
        });
    }

    [Fact]
    public void TypeAndEffect_ShouldMapToSemanticBrushes_AndFollowThemeSwitch()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var app = Application.Current!;
            var alert = new ElAlert { Content = "提示" };
            var window = Wpf.ShowOffscreen(alert, 320, 100);
            try
            {
                var root = Assert.IsType<Border>(alert.Template!.FindName(ElAlert.PartRoot, alert));
                Assert.Equal(ColorOf("ElBrushInfoLight9"), ColorOf(root.Background));
                Assert.Equal(ColorOf("ElBrushInfo"), ColorOf(alert.Foreground));

                alert.Type = ElAlertType.Success;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushSuccessLight9"), ColorOf(root.Background));
                Assert.Equal(ColorOf("ElBrushSuccess"), ColorOf(alert.Foreground));

                alert.Effect = ElAlertEffect.Dark;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushSuccess"), ColorOf(root.Background));
                Assert.Equal(ColorOf("ElBrushWhite"), ColorOf(alert.Foreground));

                alert.Type = ElAlertType.Error;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushDanger"), ColorOf(root.Background));
                Assert.Equal(ColorOf("ElBrushWhite"), ColorOf(alert.Foreground));

                alert.Type = ElAlertType.Warning;
                alert.Effect = ElAlertEffect.Light;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushWarningLight9"), ColorOf(root.Background));

                var light = ColorOf(root.Background);
                ElTheme.SetMode(ElThemeMode.Dark);
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushWarningLight9"), ColorOf(root.Background));
                Assert.NotEqual(light, ColorOf(root.Background));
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
    public void IconAndDescription_ShouldToggleByProperty()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var alert = new ElAlert { Content = "标题" };
            var window = Wpf.ShowOffscreen(alert, 320, 120);
            try
            {
                var icon = Assert.IsType<ElIcon>(alert.Template!.FindName("PART_Icon", alert));
                var description = Assert.IsType<TextBlock>(alert.Template.FindName(ElAlert.PartDescription, alert));
                Assert.Equal(Visibility.Collapsed, icon.Visibility);
                Assert.Equal(Visibility.Collapsed, description.Visibility);
                Assert.Equal(ElIcons.InfoFilled, icon.Data);

                alert.ShowIcon = true;
                alert.Type = ElAlertType.Success;
                alert.Description = "保存成功";
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, icon.Visibility);
                Assert.Equal(ElIcons.SuccessFilled, icon.Data);
                Assert.Equal(Visibility.Visible, description.Visibility);
                Assert.Equal("保存成功", description.Text);

                alert.Type = ElAlertType.Error;
                Wpf.DoEvents();
                Assert.Equal(ElIcons.CircleCloseFilled, icon.Data);

                alert.Type = ElAlertType.Warning;
                Wpf.DoEvents();
                Assert.Equal(ElIcons.WarningFilled, icon.Data);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Center_ShouldCenterTitleAndDescription()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var alert = new ElAlert { Content = "标题", Description = "说明", Center = true };
            var window = Wpf.ShowOffscreen(alert, 320, 120);
            try
            {
                var content = Assert.IsType<ContentPresenter>(alert.Template!.FindName(ElAlert.PartContent, alert));
                var description = Assert.IsType<TextBlock>(alert.Template.FindName(ElAlert.PartDescription, alert));
                Assert.Equal(HorizontalAlignment.Center, content.HorizontalAlignment);
                Assert.Equal(HorizontalAlignment.Center, description.HorizontalAlignment);
                Assert.Equal(TextAlignment.Center, description.TextAlignment);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Close_ShouldRaiseEvent_AndCollapseSelf()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var alert = new ElAlert { Content = "可关闭", Closable = true };
            var closes = 0;
            alert.Close += (_, _) => closes++;
            var window = Wpf.ShowOffscreen(alert, 320, 100);
            try
            {
                var close = Assert.IsType<Button>(alert.Template!.FindName(ElAlert.PartClose, alert));
                Assert.Equal(Visibility.Visible, close.Visibility);

                // 关闭图标必须真的能看见：底色层的 Opacity=0 不能包住图标（否则整棵子树一起隐形）
                var closeIcon = Assert.IsType<ElIcon>(FindDescendant<ElIcon>(close));
                Assert.True(closeIcon.ActualWidth > 0d, "关闭图标必须有实际尺寸");
                for (DependencyObject? node = closeIcon; node is not null && !ReferenceEquals(node, close); node = VisualTreeHelper.GetParent(node))
                {
                    Assert.False(node is UIElement { Opacity: <= 0d }, "关闭图标不能被 Opacity=0 的底色层包住");
                }

                close.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Assert.Equal(1, closes);
                Assert.Equal(Visibility.Collapsed, alert.Visibility);

                alert.Closable = false;
                alert.Visibility = Visibility.Visible;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, close.Visibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    private static T? FindDescendant<T>(DependencyObject root) where T : DependencyObject
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match)
            {
                return match;
            }

            if (FindDescendant<T>(child) is { } nested)
            {
                return nested;
            }
        }

        return null;
    }

    private static Color ColorOf(string tokenKey) =>
        ColorOf(Assert.IsType<SolidColorBrush>(Application.Current!.TryFindResource(tokenKey)));

    private static Color ColorOf(Brush brush) =>
        Assert.IsType<SolidColorBrush>(brush).Color;
}
