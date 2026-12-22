using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ElPlus.Icons;

namespace ElPlus.Tests;

public class ElButtonTests
{
    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var button = new ElButton();
            Assert.Equal(ElButtonType.Default, button.Type);
            Assert.False(button.Plain);
            Assert.False(button.Round);
            Assert.False(button.Circle);
            Assert.False(button.Loading);
            Assert.Null(button.Icon);
            Assert.Null(button.Size);
            Assert.Equal(ElSize.Default, ElSizeScope.GetEffectiveSize(button));
            Assert.True(button.IsEnabled);
        });
    }

    [Fact]
    public void Template_ShouldLoad_AndExposeParts()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var button = new ElButton { Content = "确定" };
            var window = Wpf.ShowOffscreen(button);
            try
            {
                Assert.NotNull(button.Template);
                Assert.IsType<Border>(button.Template!.FindName(ElButton.PartRoot, button));
                Assert.IsType<ContentPresenter>(button.Template.FindName(ElButton.PartContent, button));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Size_ShouldSwitchHeightPaddingFontSize_AcrossThreeTiers()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var button = new ElButton { Content = "按钮" };
            var window = Wpf.ShowOffscreen(button);
            try
            {
                Assert.Equal(32d, button.ActualHeight);
                Assert.Equal(14d, button.FontSize);
                Assert.Equal(new Thickness(15, 8, 15, 8), button.Padding);

                button.Size = ElSize.Small;
                Wpf.DoEvents();
                Assert.Equal(24d, button.ActualHeight);
                Assert.Equal(12d, button.FontSize);
                Assert.Equal(new Thickness(11, 5, 11, 5), button.Padding);

                button.Size = ElSize.Large;
                Wpf.DoEvents();
                Assert.Equal(40d, button.ActualHeight);
                Assert.Equal(16d, button.FontSize);
                Assert.Equal(new Thickness(19, 12, 19, 12), button.Padding);

                button.Size = null;
                Wpf.DoEvents();
                Assert.Equal(32d, button.ActualHeight);
                Assert.Equal(14d, button.FontSize);
                Assert.Equal(new Thickness(15, 8, 15, 8), button.Padding);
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
            var button = new ElButton { Content = "继承" };
            var panel = new StackPanel { Children = { button } };
            var window = Wpf.ShowOffscreen(panel, 240, 200);
            try
            {
                ElSizeScope.SetSize(panel, ElSize.Small);
                Wpf.DoEvents();
                Assert.Equal(ElSize.Small, button.Size);
                Assert.Equal(24d, button.ActualHeight);

                button.Size = ElSize.Large;
                Wpf.DoEvents();
                Assert.Equal(40d, button.ActualHeight);

                button.Size = null;
                Wpf.DoEvents();
                Assert.Equal(24d, button.ActualHeight);

                ElSizeScope.ClearSize(panel);
                Wpf.DoEvents();
                Assert.Equal(32d, button.ActualHeight);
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
    public void GlobalDefaultSize_ShouldPropagateToOpenAndNewWindows_WithoutOverridingExplicitWindowSize()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var first = new ElButton { Content = "全局默认" };
            var firstWindow = Wpf.ShowOffscreen(first);
            try
            {
                Assert.Equal(32d, first.ActualHeight);
                Assert.Null(ElSizeScope.GetSize(firstWindow));

                ElConfig.DefaultSize = ElSize.Small;
                Wpf.DoEvents();
                Assert.Equal(24d, first.ActualHeight);
                Assert.Equal(ElSize.Small, ElSizeScope.GetSize(firstWindow));

                ElConfig.DefaultSize = ElSize.Large;
                Wpf.DoEvents();
                Assert.Equal(40d, first.ActualHeight);

                // 显式给窗口设置尺寸后，全局默认不再覆盖它
                ElSizeScope.SetSize(firstWindow, ElSize.Default);
                Wpf.DoEvents();
                Assert.Equal(32d, first.ActualHeight);

                ElConfig.DefaultSize = ElSize.Small;
                Wpf.DoEvents();
                Assert.Equal(32d, first.ActualHeight);
                Assert.Equal(ElSize.Default, ElSizeScope.GetSize(firstWindow));

                // 新窗口在加载时应用当前全局默认（Small）
                var second = new ElButton { Content = "新窗口" };
                var secondWindow = Wpf.ShowOffscreen(second);
                try
                {
                    Assert.Equal(24d, second.ActualHeight);
                }
                finally
                {
                    secondWindow.Close();
                    Wpf.DoEvents();
                }
            }
            finally
            {
                ElConfig.DefaultSize = ElSize.Default;
                firstWindow.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void TypeAndPlain_ShouldMapToSemanticBrushes_AndFollowThemeSwitch()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var app = Application.Current!;
            var button = new ElButton { Content = "提交" };
            var window = Wpf.ShowOffscreen(button);
            try
            {
                var root = Assert.IsType<Border>(button.Template!.FindName(ElButton.PartRoot, button));
                Assert.Equal(ColorOf("ElBrushBgBase"), ColorOf(button.Background));
                Assert.Equal(ColorOf("ElBrushBorder"), ColorOf(button.BorderBrush));
                Assert.Equal(ColorOf("ElBrushTextRegular"), ColorOf(button.Foreground));
                Assert.Equal(ColorOf("ElBrushBgBase"), ColorOf(root.Background));

                button.Type = ElButtonType.Primary;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushPrimary"), ColorOf(button.Background));
                Assert.Equal(ColorOf("ElBrushPrimary"), ColorOf(button.BorderBrush));
                Assert.Equal(ColorOf("ElBrushWhite"), ColorOf(button.Foreground));

                button.Plain = true;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushPrimaryLight9"), ColorOf(button.Background));
                Assert.Equal(ColorOf("ElBrushPrimaryLight5"), ColorOf(button.BorderBrush));
                Assert.Equal(ColorOf("ElBrushPrimary"), ColorOf(button.Foreground));
                Assert.Equal(ColorOf("ElBrushPrimaryLight9"), ColorOf(root.Background));

                // 回到默认类型，切深色：模板里的 DynamicResource 实时刷新
                button.Plain = false;
                button.Type = ElButtonType.Default;
                Wpf.DoEvents();
                var lightBg = ColorOf(button.Background);
                var lightFg = ColorOf(button.Foreground);

                ElTheme.SetMode(ElThemeMode.Dark);
                Wpf.DoEvents();
                var darkBg = ColorOf(button.Background);
                Assert.Equal(ColorOf("ElBrushBgBase"), darkBg);
                Assert.Equal(ColorOf("ElBrushTextRegular"), ColorOf(button.Foreground));
                Assert.Equal(darkBg, ColorOf(root.Background));
                Assert.NotEqual(lightBg, darkBg);
                Assert.NotEqual(lightFg, ColorOf(button.Foreground));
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
    public void Disabled_ShouldUseDisabledTokens_ForDefaultAndPrimary()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var button = new ElButton { Content = "禁用" };
            var window = Wpf.ShowOffscreen(button);
            try
            {
                button.IsEnabled = false;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushDisabledBg"), ColorOf(button.Background));
                Assert.Equal(ColorOf("ElBrushDisabledBorder"), ColorOf(button.BorderBrush));
                Assert.Equal(ColorOf("ElBrushDisabledText"), ColorOf(button.Foreground));
                Assert.Equal(Cursors.Arrow, button.Cursor);

                button.IsEnabled = true;
                button.Type = ElButtonType.Primary;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushPrimary"), ColorOf(button.Background));

                button.IsEnabled = false;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushPrimaryLight5"), ColorOf(button.Background));
                Assert.Equal(ColorOf("ElBrushPrimaryLight5"), ColorOf(button.BorderBrush));
                Assert.Equal(ColorOf("ElBrushWhite"), ColorOf(button.Foreground));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void RoundAndCircle_ShouldSwitchRadius_AndKeepSquareWidthPerSize()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var button = new ElButton { Content = "圆" };
            var window = Wpf.ShowOffscreen(button);
            try
            {
                var root = Assert.IsType<Border>(button.Template!.FindName(ElButton.PartRoot, button));
                Assert.Equal(CornerRadiusOf("ElButtonRadius"), root.CornerRadius);

                button.Round = true;
                Wpf.DoEvents();
                Assert.Equal(CornerRadiusOf("ElButtonRadiusRound"), root.CornerRadius);

                button.Circle = true;
                Wpf.DoEvents();
                Assert.Equal(CornerRadiusOf("ElButtonRadiusCircle"), root.CornerRadius);
                Assert.Equal(32d, button.ActualWidth);
                Assert.Equal(32d, button.ActualHeight);
                Assert.Equal(new Thickness(0), button.Padding);

                button.Size = ElSize.Small;
                Wpf.DoEvents();
                Assert.Equal(24d, button.ActualWidth);
                Assert.Equal(24d, button.ActualHeight);

                button.Size = ElSize.Large;
                Wpf.DoEvents();
                Assert.Equal(40d, button.ActualWidth);
                Assert.Equal(40d, button.ActualHeight);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Loading_ShouldShowSpinner_AndSuppressClick()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var button = new ElButton { Content = "提交" };
            var clicks = 0;
            button.Click += (_, _) => clicks++;

            var window = Wpf.ShowOffscreen(button);
            try
            {
                var loadingIcon = Assert.IsAssignableFrom<FrameworkElement>(button.Template!.FindName("LoadingIcon", button));
                Assert.Equal(Visibility.Collapsed, loadingIcon.Visibility);

                InvokeOnClick(button);
                Assert.Equal(1, clicks);

                button.Loading = true;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, loadingIcon.Visibility);
                InvokeOnClick(button);
                Assert.Equal(1, clicks);

                button.Loading = false;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, loadingIcon.Visibility);
                InvokeOnClick(button);
                Assert.Equal(2, clicks);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Icon_ShouldShowWhenSet_AndHideWhenNullOrLoading()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var button = new ElButton { Content = "编辑" };
            var window = Wpf.ShowOffscreen(button);
            try
            {
                var iconElement = Assert.IsAssignableFrom<FrameworkElement>(button.Template!.FindName("IconElem", button));
                var loadingIcon = Assert.IsAssignableFrom<FrameworkElement>(button.Template.FindName("LoadingIcon", button));
                Assert.Equal(Visibility.Collapsed, iconElement.Visibility);

                button.Icon = ElIcons.Edit;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, iconElement.Visibility);
                var icon = Assert.IsType<ElIcon>(iconElement);
                Assert.Same(ElIcons.Edit, icon.Data);
                Assert.Equal(14d, icon.IconSize);

                button.Size = ElSize.Large;
                Wpf.DoEvents();
                Assert.Equal(16d, icon.IconSize);

                button.Loading = true;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, iconElement.Visibility);
                Assert.Equal(Visibility.Visible, loadingIcon.Visibility);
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

    private static void InvokeOnClick(ElButton button)
    {
        var method = typeof(ElButton).GetMethod("OnClick", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(method);
        method!.Invoke(button, null);
    }
}
