using System.Windows.Controls;

namespace ElPlus.Demo.Pages;

public partial class ChartPage : UserControl
{
    public ChartPage()
    {
        InitializeComponent();
        BuildMixedChart();
        BuildStackedChart();
        BuildPieCharts();
        BuildRadarChart();
    }

    private void BuildMixedChart()
    {
        DemoMixed.Categories = new[] { "1 月", "2 月", "3 月", "4 月", "5 月", "6 月" };
        DemoMixed.Series.Add(new ElChartSeries("线上", new double[] { 120, 156, 142, 188, 205, 232 })
        {
            Kind = ElChartSeriesKind.Bar,
        });
        DemoMixed.Series.Add(new ElChartSeries("线下", new double[] { 80, 92, 105, 98, 112, 126 })
        {
            Kind = ElChartSeriesKind.Bar,
        });
        DemoMixed.Series.Add(new ElChartSeries("增长趋势", new double[] { 100, 130, 150, 170, 195, 215 })
        {
            Kind = ElChartSeriesKind.Line,
            Smooth = true,
        });
        DemoMixed.Series.Add(new ElChartSeries("新增", new double[] { 60, 72, 68, 84, 90, 102 })
        {
            Kind = ElChartSeriesKind.Area,
            Smooth = true,
        });
        DemoMixed.Series.Add(new ElChartSeries("峰值", new double[] { 135, 165, 170, 200, 220, 245 })
        {
            Kind = ElChartSeriesKind.Scatter,
        });
    }

    private void BuildStackedChart()
    {
        DemoStacked.Categories = new[] { "Q1", "Q2", "Q3", "Q4" };
        DemoStacked.Series.Add(new ElChartSeries("华东", new double[] { 62, 74, 80, 92 }) { Kind = ElChartSeriesKind.Bar });
        DemoStacked.Series.Add(new ElChartSeries("华南", new double[] { 48, 56, 64, 70 }) { Kind = ElChartSeriesKind.Bar });
        DemoStacked.Series.Add(new ElChartSeries("华北", new double[] { 36, 42, 45, 52 }) { Kind = ElChartSeriesKind.Bar });
        DemoStacked.Series.Add(new ElChartSeries("其他", new double[] { 20, 24, 30, 34 }) { Kind = ElChartSeriesKind.Bar });
    }

    private void BuildPieCharts()
    {
        DemoPie.Slices.Add(new ElPieSlice("微信", 42));
        DemoPie.Slices.Add(new ElPieSlice("邮件", 26));
        DemoPie.Slices.Add(new ElPieSlice("短信", 18));
        DemoPie.Slices.Add(new ElPieSlice("其他", 14));

        DemoDonut.Slices.Add(new ElPieSlice("桌面端", 58));
        DemoDonut.Slices.Add(new ElPieSlice("移动端", 30));
        DemoDonut.Slices.Add(new ElPieSlice("平板", 12));
    }

    private void BuildRadarChart()
    {
        DemoRadar.Indicators = new[] { "性能", "易用性", "生态", "文档", "稳定性", "扩展性" };
        DemoRadar.Series.Add(new ElRadarSeries("当前版本", new double[] { 82, 76, 68, 88, 90, 72 }));
        DemoRadar.Series.Add(new ElRadarSeries("目标版本", new double[] { 94, 90, 86, 95, 96, 88 }));
    }

    /// <summary>滚动到工业小件展示区（供离屏截图步骤使用）。</summary>
    public void ScrollToIndustrial()
    {
        IndustrialSection.BringIntoView();
    }

    private void OnToggleStacked(object sender, System.Windows.RoutedEventArgs e) =>
        DemoStacked.Stacked = !DemoStacked.Stacked;

    private void OnToggleGrid(object sender, System.Windows.RoutedEventArgs e) =>
        DemoStacked.ShowGrid = !DemoStacked.ShowGrid;
}
