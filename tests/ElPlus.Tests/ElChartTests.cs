using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ElPlus.Tests;

public class ElChartTests
{
    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var chart = new ElChart();
            Assert.Empty(chart.Categories);
            Assert.Empty(chart.Series);
            Assert.Null(chart.Title);
            Assert.True(chart.ShowLegend);
            Assert.True(chart.ShowGrid);
            Assert.Null(chart.YAxisMin);
            Assert.Null(chart.YAxisMax);
            Assert.False(chart.Stacked);
            Assert.True(chart.ShowTooltip);
            Assert.Equal(-1, chart.HoverIndex);

            var pie = new ElPieChart();
            Assert.Empty(pie.Slices);
            Assert.Null(pie.Title);
            Assert.True(pie.ShowLegend);
            Assert.Equal(0d, pie.InnerRatio);
            Assert.True(pie.ShowPercent);
            Assert.True(pie.ShowTooltip);
            Assert.Equal(-1, pie.HoverIndex);

            var radar = new ElRadarChart();
            Assert.Empty(radar.Indicators);
            Assert.Empty(radar.Series);
            Assert.Null(radar.Title);
            Assert.True(radar.ShowLegend);
            Assert.Equal(100d, radar.Max);
        });
    }

    [Fact]
    public void Chart_ShouldHitTestCategoriesAndRenderInBothThemes()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var chart = new ElChart
            {
                Title = "月度销量",
                Categories = new[] { "一月", "二月", "三月" },
            };
            chart.Series.Add(new ElChartSeries("线上", new double[] { 12, 24, 18 }) { Kind = ElChartSeriesKind.Bar });
            chart.Series.Add(new ElChartSeries("线下", new double[] { 8, 14, 20 }) { Kind = ElChartSeriesKind.Bar });
            chart.Series.Add(new ElChartSeries("趋势", new double[] { 10, 19, 19 }) { Kind = ElChartSeriesKind.Line, Smooth = true });
            chart.Series.Add(new ElChartSeries("面积", new double[] { 6, 12, 16 }) { Kind = ElChartSeriesKind.Area });
            chart.Series.Add(new ElChartSeries("散点", new double[] { 9, 15, 21 }) { Kind = ElChartSeriesKind.Scatter });

            var window = Wpf.ShowOffscreen(chart, 420, 300);
            try
            {
                var plot = chart.ComputePlotBounds();
                Assert.True(plot.Width > 100, $"绘图区宽度应可用，实际 {plot.Width}");
                Assert.True(plot.Height > 50, $"绘图区高度应可用，实际 {plot.Height}");

                var y = plot.Top + plot.Height / 2d;
                Assert.Equal(0, chart.HitTestCategoryIndex(new Point(plot.Left + plot.Width * 0.1, y)));
                Assert.Equal(1, chart.HitTestCategoryIndex(new Point(plot.Left + plot.Width * 0.5, y)));
                Assert.Equal(2, chart.HitTestCategoryIndex(new Point(plot.Left + plot.Width * 0.9, y)));
                Assert.Equal(-1, chart.HitTestCategoryIndex(new Point(1, 1)));

                Assert.True(CountDistinctColors(chart, 420, 300) >= 5, "图表应绘制背景、网格、坐标与系列色");

                chart.Stacked = true;
                chart.ShowGrid = false;
                chart.YAxisMin = 0;
                chart.YAxisMax = 40;
                chart.ShowTooltip = false;
                Assert.Equal(-1, chart.HoverIndex);
                Assert.True(CountDistinctColors(chart, 420, 300) >= 4);

                // 运行时换主题后重绘不抛异常且仍有多色输出
                ElTheme.Apply(Application.Current!, ElThemeMode.Dark, ElPalette.DefaultPrimary);
                Wpf.DoEvents();
                Assert.True(CountDistinctColors(chart, 420, 300) >= 4);
            }
            finally
            {
                ElTheme.Apply(Application.Current!, ElThemeMode.Light, ElPalette.DefaultPrimary);
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void PieChart_ShouldComputeLayoutAndHitTestSlices()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var pie = new ElPieChart { Title = "占比" };
            pie.Slices.Add(new ElPieSlice("A", 30));
            pie.Slices.Add(new ElPieSlice("B", 70));
            var window = Wpf.ShowOffscreen(pie, 360, 300);
            try
            {
                var layout = pie.ComputeLayout();
                Assert.Equal(100d, layout.Total, 3);
                Assert.True(layout.Radius > 20, $"饼图半径应可用，实际 {layout.Radius}");
                Assert.Equal(0d, layout.InnerRadius);

                // 起始角 -90° 顺时针：右侧属于 A（30%），左侧属于 B（70%）
                Assert.Equal(0, pie.HitTestSliceIndex(new Point(layout.Center.X + layout.Radius * 0.6, layout.Center.Y)));
                Assert.Equal(1, pie.HitTestSliceIndex(new Point(layout.Center.X - layout.Radius * 0.6, layout.Center.Y)));
                Assert.Equal(-1, pie.HitTestSliceIndex(new Point(layout.Center.X, layout.Center.Y - layout.Radius * 2)));

                // InnerRatio 钳制到 0–0.9 并参与环形镂空
                pie.InnerRatio = 1.5;
                Assert.Equal(0.9d, pie.InnerRatio);
                pie.InnerRatio = -1;
                Assert.Equal(0d, pie.InnerRatio);
                pie.InnerRatio = 0.6;
                var ring = pie.ComputeLayout();
                Assert.Equal(ring.Radius * 0.6, ring.InnerRadius, 3);
                Assert.Equal(-1, pie.HitTestSliceIndex(ring.Center));

                Assert.True(CountDistinctColors(pie, 360, 300) >= 4, "饼图应绘制扇区与图例文字");

                pie.ShowPercent = false;
                pie.ShowLegend = false;
                Assert.True(CountDistinctColors(pie, 360, 300) >= 3);

                pie.ShowTooltip = false;
                Assert.Equal(-1, pie.HoverIndex);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void PieChart_EmptyAndSingleSlice_ShouldRenderWithoutError()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var pie = new ElPieChart();
            var window = Wpf.ShowOffscreen(pie, 300, 240);
            try
            {
                Assert.Equal(0d, pie.ComputeLayout().Total);
                Assert.Equal(-1, pie.HitTestSliceIndex(new Point(150, 120)));
                Assert.True(CountDistinctColors(pie, 300, 240) >= 2, "空数据也应绘制背景与边框");

                pie.Slices.Add(new ElPieSlice("全部", 10));
                var layout = pie.ComputeLayout();
                Assert.Equal(10d, layout.Total, 3);
                Assert.Equal(0, pie.HitTestSliceIndex(layout.Center));
                Assert.True(CountDistinctColors(pie, 300, 240) >= 3, "单扇区应绘制整圆");
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void RadarChart_ShouldClampMaxAndRenderSeries()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var radar = new ElRadarChart
            {
                Title = "能力评估",
                Indicators = new[] { "性能", "易用", "生态", "文档", "稳定" },
            };
            radar.Series.Add(new ElRadarSeries("当前", new double[] { 80, 70, 60, 90, 75 }));
            radar.Series.Add(new ElRadarSeries("目标", new double[] { 95, 85, 90, 95, 90 }));

            var window = Wpf.ShowOffscreen(radar, 380, 320);
            try
            {
                radar.Max = 0;
                Assert.Equal(1d, radar.Max);
                radar.Max = -10;
                Assert.Equal(1d, radar.Max);
                radar.Max = 100;
                Assert.Equal(100d, radar.Max);

                Assert.True(CountDistinctColors(radar, 380, 320) >= 4, "雷达图应绘制网格、维度文本与系列多边形");

                radar.ShowLegend = false;
                Assert.True(CountDistinctColors(radar, 380, 320) >= 3);

                // 指标不足 3 个时不绘制主体，但仍应绘制背景
                radar.Indicators = new[] { "单轴" };
                Assert.True(CountDistinctColors(radar, 380, 320) >= 2);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ChartPalette_ShouldDeriveDistinctFrozenBrushes()
    {
        var primary = Color.FromRgb(0x40, 0x9E, 0xFF);
        var first = ElChartPalette.Derive(primary, 0);
        var second = ElChartPalette.Derive(primary, 1);
        var third = ElChartPalette.Derive(primary, 2);
        Assert.True(first.IsFrozen);
        Assert.True(second.IsFrozen);
        Assert.Equal(primary, Assert.IsType<SolidColorBrush>(first).Color);
        Assert.NotEqual(
            Assert.IsType<SolidColorBrush>(first).Color,
            Assert.IsType<SolidColorBrush>(second).Color);
        Assert.NotEqual(
            Assert.IsType<SolidColorBrush>(second).Color,
            Assert.IsType<SolidColorBrush>(third).Color);
    }

    private static int CountDistinctColors(FrameworkElement element, int width, int height)
    {
        Wpf.DoEvents();
        element.UpdateLayout();
        Wpf.DoEvents();
        var w = (int)Math.Round(element.ActualWidth > 0 ? element.ActualWidth : width);
        var h = (int)Math.Round(element.ActualHeight > 0 ? element.ActualHeight : height);
        var bitmap = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(element);
        var stride = w * 4;
        var pixels = new byte[stride * h];
        bitmap.CopyPixels(pixels, stride, 0);
        var colors = new HashSet<int>();
        for (var i = 0; i < pixels.Length; i += 4)
        {
            if (pixels[i + 3] == 0)
            {
                continue;
            }

            colors.Add((pixels[i] << 24) | (pixels[i + 1] << 16) | (pixels[i + 2] << 8) | pixels[i + 3]);
        }

        return colors.Count;
    }
}
