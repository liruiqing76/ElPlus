using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ElPlus.Tests;

public class ElBadgeTests
{
    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var badge = new ElBadge();
            Assert.Equal(ElBadgeType.Danger, badge.Type);
            Assert.Equal(99, badge.Max);
            Assert.True(badge.ShowZero);
            Assert.False(badge.Hidden);
            Assert.False(badge.IsDot);
            Assert.Null(badge.Value);
            Assert.Equal(string.Empty, badge.DisplayValue);
            Assert.False(badge.IsBadgeVisible);
        });
    }

    [Fact]
    public void Value_ShouldFormatWithMax_AndHideZeroOrHidden()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var badge = new ElBadge { Value = 12 };
            var window = Wpf.ShowOffscreen(badge, 160, 100);
            try
            {
                var badgePart = Assert.IsType<Border>(badge.Template!.FindName(ElBadge.PartBadge, badge));
                var valueText = Assert.IsType<TextBlock>(badge.Template.FindName(ElBadge.PartValue, badge));

                Assert.Equal("12", badge.DisplayValue);
                Assert.True(badge.IsBadgeVisible);
                Assert.Equal(Visibility.Visible, badgePart.Visibility);
                Assert.Equal("12", valueText.Text);
                Assert.Equal(ColorOf("ElBrushWhite"), ColorOf(valueText.Foreground));
                Assert.Equal(ColorOf("ElBrushDanger"), ColorOf(badgePart.Background));

                badge.Value = 105;
                Wpf.DoEvents();
                Assert.Equal("99+", badge.DisplayValue);

                badge.Max = 200;
                Wpf.DoEvents();
                Assert.Equal("105", badge.DisplayValue);

                // XAML 写 Value="105" 得到的是字符串，也要按数字处理（99+ / ShowZero）
                badge.Max = 99;
                badge.Value = "105";
                Wpf.DoEvents();
                Assert.Equal("99+", badge.DisplayValue);
                badge.Value = "0";
                badge.ShowZero = false;
                Wpf.DoEvents();
                Assert.False(badge.IsBadgeVisible);
                badge.ShowZero = true;

                badge.Value = "NEW";
                Wpf.DoEvents();
                Assert.Equal("NEW", badge.DisplayValue);

                badge.Value = 0;
                badge.ShowZero = false;
                Wpf.DoEvents();
                Assert.False(badge.IsBadgeVisible);
                Assert.Equal(Visibility.Collapsed, badgePart.Visibility);

                badge.ShowZero = true;
                Wpf.DoEvents();
                Assert.True(badge.IsBadgeVisible);
                Assert.Equal("0", badge.DisplayValue);

                badge.Hidden = true;
                Wpf.DoEvents();
                Assert.False(badge.IsBadgeVisible);

                badge.Hidden = false;
                badge.Value = null;
                Wpf.DoEvents();
                Assert.False(badge.IsBadgeVisible);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Dot_AndType_ShouldChangeShapeAndColor()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var badge = new ElBadge { IsDot = true };
            var window = Wpf.ShowOffscreen(badge, 160, 100);
            try
            {
                var badgePart = Assert.IsType<Border>(badge.Template!.FindName(ElBadge.PartBadge, badge));
                var valueText = Assert.IsType<TextBlock>(badge.Template.FindName(ElBadge.PartValue, badge));
                Assert.True(badge.IsBadgeVisible);
                Assert.Equal(8d, badgePart.Width);
                Assert.Equal(8d, badgePart.Height);
                Assert.Equal(new Thickness(0), badgePart.Padding);
                Assert.Equal(Visibility.Collapsed, valueText.Visibility);

                badge.Type = ElBadgeType.Primary;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushPrimary"), ColorOf(badgePart.Background));

                badge.Type = ElBadgeType.Success;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushSuccess"), ColorOf(badgePart.Background));

                badge.Type = ElBadgeType.Warning;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushWarning"), ColorOf(badgePart.Background));

                badge.Type = ElBadgeType.Info;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushInfo"), ColorOf(badgePart.Background));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Content_ShouldBeWrappedUnderCornerBadge()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var badge = new ElBadge { Value = 3, Content = "消息" };
            var window = Wpf.ShowOffscreen(badge, 160, 100);
            try
            {
                var badgePart = Assert.IsType<Border>(badge.Template!.FindName(ElBadge.PartBadge, badge));
                var content = Assert.IsType<ContentPresenter>(badge.Template.FindName("PART_Content", badge));
                Assert.Equal(HorizontalAlignment.Right, badgePart.HorizontalAlignment);
                Assert.Equal(VerticalAlignment.Top, badgePart.VerticalAlignment);
                Assert.Equal("消息", content.Content);

                badge.Content = null;
                Wpf.DoEvents();
                Assert.Equal(HorizontalAlignment.Center, badgePart.HorizontalAlignment);
                Assert.Equal(VerticalAlignment.Center, badgePart.VerticalAlignment);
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
