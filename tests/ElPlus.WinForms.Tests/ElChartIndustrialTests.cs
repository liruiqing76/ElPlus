using System.Drawing;
using System.Windows.Forms;

namespace ElPlus.WinForms.Tests;

/// <summary>P4 超集扩围：图表（ElChart / ElPieChart）与工业仪表小件（ElBattery / ElSignal / ElLedLabel / ElGauge）行为与渲染测试。</summary>
public class ElChartIndustrialTests
{
    [Fact]
    public void ElChart_ShouldRenderMixedSeries_AndInvalidateOnCollectionChange()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var chart = new ElChart
                {
                    Title = "测试图表",
                    Size = new Size(420, 260),
                };
                chart.Categories = new[] { "A", "B", "C" };
                chart.Series.Add(new ElChartSeries("柱", new double[] { 10, 40, 25 }));
                chart.Series.Add(new ElChartSeries("线", new double[] { 20, 30, 35 }) { Kind = ElChartSeriesKind.Line, Smooth = true });
                using var form = WinFormsTestHost.ShowOffscreen(chart);

                Assert.Equal(2, chart.Series.Count);
                Assert.Equal(ElChartSeriesKind.Line, chart.Series[1].Kind);

                using var bitmap = new Bitmap(chart.Width, chart.Height);
                chart.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
                // 渲染不应抛出异常，且画布应非纯白（有图表内容）
                Assert.NotEqual(Color.White.ToArgb(), bitmap.GetPixel(bitmap.Width / 2, bitmap.Height / 2).ToArgb());

                var invalidateCount = 0;
                chart.Invalidated += (_, _) => invalidateCount++;
                chart.Series.Add(new ElChartSeries("追加", new double[] { 5, 5, 5 }));
                Assert.Equal(3, chart.Series.Count);
                Assert.True(invalidateCount >= 1);
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void ElChart_StackedAndAxisBounds_ShouldClampValues()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var chart = new ElChart { Stacked = true, YAxisMin = 0, YAxisMax = 100, Size = new Size(360, 240) };
                chart.Categories = new[] { "X", "Y" };
                chart.Series.Add(new ElChartSeries("S1", new double[] { 60, 80 }));
                chart.Series.Add(new ElChartSeries("S2", new double[] { 50, 40 }));

                Assert.True(chart.YAxisMin <= chart.YAxisMax);
                using var form = WinFormsTestHost.ShowOffscreen(chart);
                using var bitmap = new Bitmap(chart.Width, chart.Height);
                chart.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
                Assert.NotEqual(Color.White.ToArgb(), bitmap.GetPixel(bitmap.Width / 2, bitmap.Height / 2).ToArgb());
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void ElPieChart_ShouldRenderPieAndDonut_WithSlices()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var pie = new ElPieChart { Size = new Size(280, 240), Title = "占比" };
                pie.Slices.Add(new ElPieSlice("甲", 50));
                pie.Slices.Add(new ElPieSlice("乙", 30));
                pie.Slices.Add(new ElPieSlice("丙", 20));
                using var form = WinFormsTestHost.ShowOffscreen(pie);
                using var bitmap = new Bitmap(pie.Width, pie.Height);
                pie.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
                Assert.NotEqual(Color.White.ToArgb(), bitmap.GetPixel(pie.Width / 2, pie.Height / 2).ToArgb());

                pie.InnerRatio = 0.55f;
                pie.Invalidate();
                using var donutBitmap = new Bitmap(pie.Width, pie.Height);
                pie.DrawToBitmap(donutBitmap, new Rectangle(0, 0, donutBitmap.Width, donutBitmap.Height));
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void ElChart_AreaAndScatter_ShouldRenderWithoutException()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var chart = new ElChart { Size = new Size(420, 260) };
                chart.Categories = new[] { "08:00", "10:00", "12:00", "14:00" };
                chart.Series.Add(new ElChartSeries("面积", new double[] { 320, 402, 361, 534 }) { Kind = ElChartSeriesKind.Area, Smooth = true });
                chart.Series.Add(new ElChartSeries("散点", new double[] { 80, 150, 60, 210 }) { Kind = ElChartSeriesKind.Scatter });
                using var form = WinFormsTestHost.ShowOffscreen(chart);
                using var bitmap = new Bitmap(chart.Width, chart.Height);
                chart.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
                Assert.NotEqual(Color.White.ToArgb(), bitmap.GetPixel(chart.Width / 2, chart.Height / 3).ToArgb());
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void ElRadarChart_ShouldRenderIndicatorsAndSeries()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var radar = new ElRadarChart { Size = new Size(320, 280), Title = "评估" };
                radar.Indicators = new[] { "销售", "管理", "技术", "客服", "研发", "市场" };
                radar.Series.Add(new ElRadarSeries("预算", new double[] { 85, 70, 60, 75, 55, 80 }));
                radar.Series.Add(new ElRadarSeries("实际", new double[] { 70, 82, 75, 60, 80, 58 }));
                using var form = WinFormsTestHost.ShowOffscreen(radar);

                Assert.Equal(6, radar.Indicators.Count);
                Assert.Equal(2, radar.Series.Count);
                using var bitmap = new Bitmap(radar.Width, radar.Height);
                radar.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
                // 中心区域应有网格 / 系列内容
                Assert.NotEqual(Color.White.ToArgb(), bitmap.GetPixel(radar.Width / 2, radar.Height / 2).ToArgb());

                // 数值超出量程应被钳制而不抛异常
                radar.Series.Add(new ElRadarSeries("越界", new double[] { 500, -20, 0, 0, 0, 0 }));
                radar.Invalidate();
                using var bitmap2 = new Bitmap(radar.Width, radar.Height);
                radar.DrawToBitmap(bitmap2, new Rectangle(0, 0, bitmap2.Width, bitmap2.Height));
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void IndustrialWidgets_ShouldClampLevels_AndRenderStates()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var battery = new ElBattery { Level = 150 };
                Assert.Equal(100, battery.Level);
                battery.Level = -5;
                Assert.Equal(0, battery.Level);
                battery.Charging = true;

                var signal = new ElSignal { Level = 9 };
                Assert.Equal(5, signal.Level);
                signal.Level = -1;
                Assert.Equal(0, signal.Level);

                var led = new ElLedLabel { Text = "运行中", On = true };
                var gauge = new ElGauge { Value = 250, Max = 100, WarnValue = 85 };
                Assert.Equal(100, gauge.Value);
                gauge.Max = 200;
                Assert.Equal(100, gauge.Value);

                var panel = new FlowLayoutPanel { Size = new Size(600, 200) };
                panel.Controls.Add(battery);
                panel.Controls.Add(signal);
                panel.Controls.Add(led);
                panel.Controls.Add(gauge);
                using var form = WinFormsTestHost.ShowOffscreen(panel);
                using var bitmap = new Bitmap(panel.Width, panel.Height);
                panel.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }
}
