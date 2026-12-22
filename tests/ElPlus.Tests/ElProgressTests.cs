using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ElPlus.Icons;
using Path = System.Windows.Shapes.Path;

namespace ElPlus.Tests;

public class ElProgressTests
{
    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var progress = new ElProgress();
            Assert.Equal(0d, progress.Percentage);
            Assert.Equal(ElProgressType.Line, progress.Type);
            Assert.Equal(ElProgressStatus.None, progress.Status);
            Assert.Equal(6d, progress.StrokeWidth);
            Assert.False(progress.TextInside);
            Assert.True(progress.ShowText);
            Assert.Equal("0%", progress.DisplayText);
            Assert.Null(progress.Content);
        });
    }

    [Fact]
    public void Percentage_ShouldCoerceAndFormatDisplayText()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var progress = new ElProgress();
            var window = Wpf.ShowOffscreen(progress, 300, 80);
            try
            {
                var percent = Assert.IsType<TextBlock>(progress.Template!.FindName(ElProgress.PartPercent, progress));
                Assert.Equal("0%", percent.Text);

                progress.Percentage = 150;
                Assert.Equal(100d, progress.Percentage);
                Assert.Equal("100%", progress.DisplayText);
                Assert.Equal("100%", percent.Text);

                progress.Percentage = -10;
                Assert.Equal(0d, progress.Percentage);
                Assert.Equal("0%", progress.DisplayText);

                progress.Percentage = 33.5;
                Assert.Equal("33.5%", progress.DisplayText);
                Assert.Equal("33.5%", percent.Text);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Line_ShouldFillProportionallyToPercentage()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var progress = new ElProgress { Percentage = 50 };
            var window = Wpf.ShowOffscreen(progress, 300, 80);
            try
            {
                var bar = Assert.IsType<Grid>(progress.Template!.FindName(ElProgress.PartBar, progress));
                var fill = Assert.IsType<Border>(progress.Template.FindName(ElProgress.PartFill, progress));
                var reserve = Assert.IsType<Border>(progress.Template.FindName(ElProgress.PartTextReserve, progress));
                Wpf.DoEvents();

                var barWidth = bar.ActualWidth;
                Assert.True(barWidth > 100, $"直线轨道应有可用宽度，实际 {barWidth}");
                Assert.Equal(50d, reserve.MinWidth);
                Assert.InRange(fill.Width, barWidth * 0.5 - 0.5, barWidth * 0.5 + 0.5);
                Assert.Equal(ColorOf("ElBrushPrimary"), ColorOf(fill.Background));

                progress.Percentage = 100;
                Wpf.DoEvents();
                Assert.InRange(fill.Width, barWidth - 0.5, barWidth + 0.5);

                progress.Percentage = 0;
                Wpf.DoEvents();
                Assert.Equal(0d, fill.Width);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void TextInside_ShouldMoveTextIntoBar_AndShowTextFalseHidesAll()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var progress = new ElProgress { Percentage = 40, TextInside = true };
            var window = Wpf.ShowOffscreen(progress, 300, 80);
            try
            {
                var text = Assert.IsType<Grid>(progress.Template!.FindName(ElProgress.PartText, progress));
                var reserve = Assert.IsType<Border>(progress.Template.FindName(ElProgress.PartTextReserve, progress));
                var inner = Assert.IsType<TextBlock>(progress.Template.FindName(ElProgress.PartInnerText, progress));

                Assert.Equal(Visibility.Collapsed, text.Visibility);
                Assert.Equal(Visibility.Collapsed, reserve.Visibility);
                Assert.Equal(Visibility.Visible, inner.Visibility);
                Assert.Equal("40%", inner.Text);
                Assert.Equal(ColorOf("ElBrushWhite"), ColorOf(inner.Foreground));

                progress.TextInside = false;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, text.Visibility);
                Assert.Equal(Visibility.Collapsed, inner.Visibility);

                progress.ShowText = false;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, text.Visibility);
                Assert.Equal(Visibility.Collapsed, inner.Visibility);
                Assert.Equal(Visibility.Collapsed, reserve.Visibility);

                progress.TextInside = true;
                progress.ShowText = true;
                progress.Type = ElProgressType.Circle;
                Wpf.DoEvents();
                var line = Assert.IsType<Grid>(progress.Template!.FindName(ElProgress.PartLine, progress));
                Assert.Equal(Visibility.Collapsed, line.Visibility);
                Assert.Equal(Visibility.Visible, text.Visibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Status_ShouldSwitchFillColorAndIcon_AndFollowThemeSwitch()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var app = Application.Current!;
            var progress = new ElProgress { Percentage = 70, Status = ElProgressStatus.Success };
            var window = Wpf.ShowOffscreen(progress, 300, 80);
            try
            {
                var fill = Assert.IsType<Border>(progress.Template!.FindName(ElProgress.PartFill, progress));
                var percent = Assert.IsType<TextBlock>(progress.Template.FindName(ElProgress.PartPercent, progress));
                var icon = Assert.IsType<ElIcon>(progress.Template.FindName(ElProgress.PartStatusIcon, progress));

                Assert.Equal(ColorOf("ElBrushSuccess"), ColorOf(fill.Background));
                Assert.Equal(Visibility.Collapsed, percent.Visibility);
                Assert.Equal(Visibility.Visible, icon.Visibility);
                Assert.Equal(ElIcons.CircleCheckFilled, icon.Data);
                Assert.Equal(ColorOf("ElBrushSuccess"), ColorOf(icon.Foreground));

                var lightSuccess = ColorOf(fill.Background);
                var track = Assert.IsType<Border>(progress.Template.FindName(ElProgress.PartTrack, progress));
                var lightTrack = ColorOf(track.Background);
                Assert.Equal(ColorOf("ElBrushBorderLighter"), lightTrack);
                ElTheme.SetMode(ElThemeMode.Dark);
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushSuccess"), ColorOf(fill.Background));
                Assert.Equal(ColorOf("ElBrushBorderLighter"), ColorOf(track.Background));
                Assert.NotEqual(lightTrack, ColorOf(track.Background));
                ElTheme.SetMode(ElThemeMode.Light);
                Wpf.DoEvents();

                progress.Status = ElProgressStatus.Warning;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushWarning"), ColorOf(fill.Background));
                Assert.Equal(ElIcons.WarningFilled, icon.Data);

                progress.Status = ElProgressStatus.Exception;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushDanger"), ColorOf(fill.Background));
                Assert.Equal(ElIcons.CircleCloseFilled, icon.Data);

                progress.Status = ElProgressStatus.None;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushPrimary"), ColorOf(fill.Background));
                Assert.Equal(Visibility.Visible, percent.Visibility);
                Assert.Equal(Visibility.Collapsed, icon.Visibility);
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
    public void CustomContent_ShouldReplacePercentageText()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var progress = new ElProgress { Percentage = 25 };
            var window = Wpf.ShowOffscreen(progress, 300, 80);
            try
            {
                var percent = Assert.IsType<TextBlock>(progress.Template!.FindName(ElProgress.PartPercent, progress));
                var custom = Assert.IsType<ContentPresenter>(progress.Template.FindName(ElProgress.PartCustomText, progress));
                var icon = Assert.IsType<ElIcon>(progress.Template.FindName(ElProgress.PartStatusIcon, progress));

                Assert.Equal(Visibility.Collapsed, custom.Visibility);

                progress.Content = "同步中";
                progress.Status = ElProgressStatus.Success;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, custom.Visibility);
                Assert.Equal("同步中", custom.Content);
                Assert.Equal(Visibility.Collapsed, percent.Visibility);
                Assert.Equal(Visibility.Collapsed, icon.Visibility);

                progress.Content = null;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, custom.Visibility);
                Assert.Equal(Visibility.Visible, icon.Visibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void CircleAndDashboard_ShouldBuildArcGeometry_AndFollowStrokeWidth()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var progress = new ElProgress { Type = ElProgressType.Circle, Percentage = 50, StrokeWidth = 6 };
            var window = Wpf.ShowOffscreen(progress, 200, 200);
            try
            {
                var track = Assert.IsType<Path>(progress.Template!.FindName(ElProgress.PartTrackPath, progress));
                var fill = Assert.IsType<Path>(progress.Template.FindName(ElProgress.PartFillPath, progress));
                var line = Assert.IsType<Grid>(progress.Template.FindName(ElProgress.PartLine, progress));
                var circle = Assert.IsType<Grid>(progress.Template.FindName(ElProgress.PartCircle, progress));
                Wpf.DoEvents();

                Assert.Equal(Visibility.Collapsed, line.Visibility);
                Assert.Equal(Visibility.Visible, circle.Visibility);
                Assert.NotNull(track.Data);
                Assert.NotNull(fill.Data);
                Assert.False(track.Data!.Bounds.IsEmpty);
                Assert.False(fill.Data!.Bounds.IsEmpty);

                // 圆环半径 = (126 - 6) / 2 = 60，外接矩形 120 × 120
                Assert.InRange(track.Data.Bounds.Width, 119, 121);
                Assert.InRange(track.Data.Bounds.Height, 119, 121);
                // 50% 圆弧只占半圈，外接矩形比满圈窄
                Assert.True(fill.Data.Bounds.Width < track.Data.Bounds.Width);
                Assert.Equal(ColorOf("ElBrushBorderLighter"), ColorOf(track.Stroke));
                Assert.Equal(ColorOf("ElBrushPrimary"), ColorOf(fill.Stroke));
                Assert.Equal(6d, track.StrokeThickness);
                Assert.Equal(6d, fill.StrokeThickness);

                var circleTrackHeight = track.Data.Bounds.Height;

                // 加粗到 10：半径 = (126 - 10) / 2 = 58，外接矩形 116 × 116
                progress.StrokeWidth = 10;
                Wpf.DoEvents();
                Assert.Equal(10d, track.StrokeThickness);
                Assert.InRange(track.Data!.Bounds.Width, 115, 117);

                // 仪表盘 100%：270° 圆弧，高度小于满圈（底部缺口 90°）
                progress.Type = ElProgressType.Dashboard;
                progress.Percentage = 100;
                Wpf.DoEvents();
                Assert.InRange(track.Data!.Bounds.Width, 115, 117);
                Assert.True(track.Data.Bounds.Height < circleTrackHeight - 10, $"仪表盘高度 {track.Data.Bounds.Height} 应明显小于满圈 {circleTrackHeight}");
                Assert.False(fill.Data!.Bounds.IsEmpty);

                // 0% 时填充圆弧为空
                progress.Percentage = 0;
                Wpf.DoEvents();
                Assert.True(fill.Data == Geometry.Empty || fill.Data.Bounds.IsEmpty);

                progress.Type = ElProgressType.Line;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, line.Visibility);
                Assert.Equal(Visibility.Collapsed, circle.Visibility);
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

    private static Color ColorOf(Brush? brush) =>
        Assert.IsType<SolidColorBrush>(brush).Color;
}
