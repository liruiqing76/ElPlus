using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ElPlus.Icons;

namespace ElPlus.Tests;

public class ElResultTests
{
    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var result = new ElResult();
            Assert.Equal(ElResultIcon.Info, result.Icon);
            Assert.Null(result.Title);
            Assert.Null(result.SubTitle);
            Assert.Null(result.Content);
        });
    }

    [Fact]
    public void Template_ShouldLoad_AndHideEmptyRows()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var result = new ElResult();
            var window = Wpf.ShowOffscreen(result, 360, 280);
            try
            {
                Assert.NotNull(result.Template);
                Assert.IsType<Border>(result.Template!.FindName(ElResult.PartRoot, result));
                var icon = Assert.IsType<ElIcon>(result.Template.FindName(ElResult.PartIcon, result));
                var title = Assert.IsType<TextBlock>(result.Template.FindName(ElResult.PartTitle, result));
                var subtitle = Assert.IsType<TextBlock>(result.Template.FindName(ElResult.PartSubTitle, result));
                var extra = Assert.IsType<Border>(result.Template.FindName(ElResult.PartExtra, result));

                Assert.Equal(ElIcons.InfoFilled, icon.Data);
                Assert.Equal(ColorOf("ElBrushInfo"), ColorOf(icon.Foreground));
                Assert.Equal(Visibility.Collapsed, title.Visibility);
                Assert.Equal(Visibility.Collapsed, subtitle.Visibility);
                Assert.Equal(Visibility.Collapsed, extra.Visibility);

                result.Title = "提交成功";
                result.SubTitle = "订单已创建";
                result.Content = "操作区";
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, title.Visibility);
                Assert.Equal("提交成功", title.Text);
                Assert.Equal(20d, title.FontSize);
                Assert.Equal(Visibility.Visible, subtitle.Visibility);
                Assert.Equal("订单已创建", subtitle.Text);
                Assert.Equal(14d, subtitle.FontSize);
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
    public void Icon_ShouldSwitchGlyphAndSemanticColor()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var result = new ElResult { Title = "标题" };
            var window = Wpf.ShowOffscreen(result, 360, 280);
            try
            {
                var icon = Assert.IsType<ElIcon>(result.Template!.FindName(ElResult.PartIcon, result));

                result.Icon = ElResultIcon.Success;
                Wpf.DoEvents();
                Assert.Equal(ElIcons.CircleCheckFilled, icon.Data);
                Assert.Equal(ColorOf("ElBrushSuccess"), ColorOf(icon.Foreground));

                result.Icon = ElResultIcon.Warning;
                Wpf.DoEvents();
                Assert.Equal(ElIcons.WarningFilled, icon.Data);
                Assert.Equal(ColorOf("ElBrushWarning"), ColorOf(icon.Foreground));

                result.Icon = ElResultIcon.Error;
                Wpf.DoEvents();
                Assert.Equal(ElIcons.CircleCloseFilled, icon.Data);
                Assert.Equal(ColorOf("ElBrushDanger"), ColorOf(icon.Foreground));

                result.Icon = ElResultIcon.Info;
                Wpf.DoEvents();
                Assert.Equal(ElIcons.InfoFilled, icon.Data);
                Assert.Equal(ColorOf("ElBrushInfo"), ColorOf(icon.Foreground));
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
}
