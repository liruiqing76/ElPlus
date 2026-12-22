using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace ElPlus.Tests;

public class ElTagTests
{
    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var tag = new ElTag();
            Assert.Equal(ElTagType.Primary, tag.Type);
            Assert.Equal(ElTagEffect.Light, tag.Effect);
            Assert.False(tag.Closable);
            Assert.False(tag.Round);
            Assert.False(tag.Hit);
            Assert.Null(tag.Size);
            Assert.Equal(ElSize.Default, ElSizeScope.GetEffectiveSize(tag));
        });
    }

    [Fact]
    public void Template_ShouldLoad_AndExposeParts()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var tag = new ElTag { Content = "标签" };
            var window = Wpf.ShowOffscreen(tag);
            try
            {
                Assert.NotNull(tag.Template);
                Assert.IsType<Border>(tag.Template!.FindName(ElTag.PartRoot, tag));
                Assert.IsType<ContentPresenter>(tag.Template.FindName(ElTag.PartContent, tag));
                var close = Assert.IsType<Button>(tag.Template.FindName(ElTag.PartClose, tag));
                Assert.Equal(Visibility.Collapsed, close.Visibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void TypeAndEffect_ShouldMapToSemanticBrushes_AndFollowThemeSwitch()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var app = Application.Current!;
            var tag = new ElTag { Content = "标签" };
            var window = Wpf.ShowOffscreen(tag);
            try
            {
                var root = Assert.IsType<Border>(tag.Template!.FindName(ElTag.PartRoot, tag));

                // 默认 Primary + Light
                Assert.Equal(ColorOf("ElBrushPrimaryLight9"), ColorOf(root.Background));
                Assert.Equal(ColorOf("ElBrushPrimaryLight8"), ColorOf(root.BorderBrush));
                Assert.Equal(ColorOf("ElBrushPrimary"), ColorOf(tag.Foreground));

                tag.Type = ElTagType.Success;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushSuccessLight9"), ColorOf(root.Background));
                Assert.Equal(ColorOf("ElBrushSuccessLight8"), ColorOf(root.BorderBrush));
                Assert.Equal(ColorOf("ElBrushSuccess"), ColorOf(tag.Foreground));

                // Dark：实心彩底白字
                tag.Effect = ElTagEffect.Dark;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushSuccess"), ColorOf(root.Background));
                Assert.Equal(ColorOf("ElBrushSuccess"), ColorOf(root.BorderBrush));
                Assert.Equal(ColorOf("ElBrushWhite"), ColorOf(tag.Foreground));

                // Plain：白底彩字彩边
                tag.Effect = ElTagEffect.Plain;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushBgBase"), ColorOf(root.Background));
                Assert.Equal(ColorOf("ElBrushSuccessLight5"), ColorOf(root.BorderBrush));
                Assert.Equal(ColorOf("ElBrushSuccess"), ColorOf(tag.Foreground));

                // 回到 Primary + Light，切深色主题应实时刷新
                tag.Type = ElTagType.Primary;
                tag.Effect = ElTagEffect.Light;
                Wpf.DoEvents();
                var lightBg = ColorOf(root.Background);

                ElTheme.SetMode(ElThemeMode.Dark);
                Wpf.DoEvents();
                var darkBg = ColorOf(root.Background);
                Assert.Equal(ColorOf("ElBrushPrimaryLight9"), darkBg);
                Assert.Equal(ColorOf("ElBrushPrimaryLight8"), ColorOf(root.BorderBrush));
                Assert.Equal(ColorOf("ElBrushPrimary"), ColorOf(tag.Foreground));
                Assert.NotEqual(lightBg, darkBg);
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
    public void Size_ShouldSwitchHeightPaddingAndCloseMetrics_AcrossThreeTiers()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var tag = new ElTag { Content = "标签" };
            var window = Wpf.ShowOffscreen(tag);
            try
            {
                var close = Assert.IsType<Button>(tag.Template!.FindName(ElTag.PartClose, tag));
                Assert.Equal(24d, tag.ActualHeight);
                Assert.Equal(new Thickness(9, 0, 9, 0), tag.Padding);
                Assert.Equal(14d, close.Width);
                Assert.Equal(14d, close.Height);
                Assert.Equal(new Thickness(6, 0, 0, 0), close.Margin);
                Assert.Equal(12d, close.FontSize);

                tag.Size = ElSize.Small;
                Wpf.DoEvents();
                Assert.Equal(20d, tag.ActualHeight);
                Assert.Equal(new Thickness(7, 0, 7, 0), tag.Padding);
                Assert.Equal(12d, close.Width);
                Assert.Equal(12d, close.Height);
                Assert.Equal(new Thickness(4, 0, 0, 0), close.Margin);
                Assert.Equal(10d, close.FontSize);

                tag.Size = ElSize.Large;
                Wpf.DoEvents();
                Assert.Equal(32d, tag.ActualHeight);
                Assert.Equal(new Thickness(11, 0, 11, 0), tag.Padding);
                Assert.Equal(16d, close.Width);
                Assert.Equal(16d, close.Height);
                Assert.Equal(new Thickness(8, 0, 0, 0), close.Margin);
                Assert.Equal(14d, close.FontSize);

                tag.Size = null;
                Wpf.DoEvents();
                Assert.Equal(24d, tag.ActualHeight);
                Assert.Equal(new Thickness(9, 0, 9, 0), tag.Padding);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Closable_ShouldShowCloseButton_AndUseClosablePaddingPerSize()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var tag = new ElTag { Content = "可关闭" };
            var window = Wpf.ShowOffscreen(tag);
            try
            {
                var close = Assert.IsType<Button>(tag.Template!.FindName(ElTag.PartClose, tag));
                Assert.Equal(Visibility.Collapsed, close.Visibility);

                tag.Closable = true;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, close.Visibility);
                Assert.Equal(new Thickness(9, 0, 5, 0), tag.Padding);

                tag.Size = ElSize.Small;
                Wpf.DoEvents();
                Assert.Equal(new Thickness(7, 0, 3, 0), tag.Padding);

                tag.Size = ElSize.Large;
                Wpf.DoEvents();
                Assert.Equal(new Thickness(11, 0, 7, 0), tag.Padding);

                tag.Closable = false;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, close.Visibility);
                Assert.Equal(new Thickness(11, 0, 11, 0), tag.Padding);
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
            var tag = new ElTag { Content = "继承" };
            var panel = new StackPanel { Children = { tag } };
            var window = Wpf.ShowOffscreen(panel, 240, 200);
            try
            {
                ElSizeScope.SetSize(panel, ElSize.Small);
                Wpf.DoEvents();
                Assert.Equal(ElSize.Small, tag.Size);
                Assert.Equal(20d, tag.ActualHeight);

                tag.Size = ElSize.Large;
                Wpf.DoEvents();
                Assert.Equal(32d, tag.ActualHeight);

                tag.Size = null;
                Wpf.DoEvents();
                Assert.Equal(20d, tag.ActualHeight);

                ElSizeScope.ClearSize(panel);
                Wpf.DoEvents();
                Assert.Null(tag.Size);
                Assert.Equal(24d, tag.ActualHeight);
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
    public void RoundAndHit_ShouldChangeCornerRadiusAndBorderBrush()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var tag = new ElTag { Content = "标签", Type = ElTagType.Success };
            var window = Wpf.ShowOffscreen(tag);
            try
            {
                var root = Assert.IsType<Border>(tag.Template!.FindName(ElTag.PartRoot, tag));
                Assert.Equal(CornerRadiusOf("ElTagRadius"), root.CornerRadius);
                Assert.Equal(ColorOf("ElBrushSuccessLight8"), ColorOf(root.BorderBrush));

                tag.Round = true;
                Wpf.DoEvents();
                Assert.Equal(CornerRadiusOf("ElTagRadiusRound"), root.CornerRadius);

                tag.Hit = true;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushSuccess"), ColorOf(root.BorderBrush));

                tag.Effect = ElTagEffect.Plain;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushSuccess"), ColorOf(root.BorderBrush));

                tag.Hit = false;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushSuccessLight5"), ColorOf(root.BorderBrush));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Close_ShouldRaiseCloseEvent_AndNotClick()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var tag = new ElTag { Content = "可关闭", Closable = true };
            var clicks = 0;
            var closes = 0;
            tag.Click += (_, _) => clicks++;
            tag.Close += (_, _) => closes++;

            var window = Wpf.ShowOffscreen(tag);
            try
            {
                var close = Assert.IsType<Button>(tag.Template!.FindName(ElTag.PartClose, tag));
                close.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Assert.Equal(1, closes);
                Assert.Equal(0, clicks);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Click_ShouldRaiseOnMouseUp_UnlessDisabled()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var tag = new ElTag { Content = "可点击" };
            var clicks = 0;
            tag.Click += (_, _) => clicks++;

            var window = Wpf.ShowOffscreen(tag);
            try
            {
                InvokeMouseUp(tag);
                Assert.Equal(1, clicks);

                tag.IsEnabled = false;
                InvokeMouseUp(tag);
                Assert.Equal(1, clicks);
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

    private static void InvokeMouseUp(ElTag tag)
    {
        var method = typeof(ElTag).GetMethod("OnMouseLeftButtonUp", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(method);
        method!.Invoke(tag, new object[] { new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) });
    }
}
