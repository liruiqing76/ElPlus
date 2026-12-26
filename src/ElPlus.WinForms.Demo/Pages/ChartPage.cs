using System.Drawing;

namespace ElPlus.WinForms.Demo.Pages;

/// <summary>图表与工业仪表展示页（P4 超集扩围）：ElChart / ElPieChart 与 ElBattery / ElSignal / ElLedLabel / ElGauge。</summary>
internal sealed class ChartPage : PageBase
{
    public ChartPage()
        : base(
            "图表与工业仪表 · P4 扩围",
            "ElChart（柱状 / 折线混排、堆叠）/ ElPieChart（饼 / 环形）与 ElBattery / ElSignal / ElLedLabel / ElGauge；颜色走主题派生色板，深浅主题即时重绘。")
    {
        BuildSeriesCard();
        BuildStackedCard();
        BuildPieCard();
        BuildIndustrialCard();
    }

    private void BuildSeriesCard()
    {
        var content = CreateCard("柱状 / 折线混排", "多系列可混排；图例水平居中，网格与坐标轴取主题中性色，系列色按主题主色派生。");
        var chart = new ElChart
        {
            Title = "季度经营概览",
            Size = new Size(640, 300),
            Margin = new Padding(0, 0, 0, 12),
        };
        chart.Categories = new[] { "第一季度", "第二季度", "第三季度", "第四季度" };
        chart.Series.Add(new ElChartSeries("营收", new double[] { 120, 200, 150, 180 }));
        chart.Series.Add(new ElChartSeries("成本", new double[] { 80, 120, 90, 110 }));
        chart.Series.Add(new ElChartSeries("利润率", new double[] { 30, 45, 38, 52 }) { Kind = ElChartSeriesKind.Line, Smooth = true });
        content.Controls.Add(chart);
        content.SetFlowBreak(chart, true);
        Body.Controls.Add(content);
    }

    private void BuildStackedCard()
    {
        var content = CreateCard("堆叠柱状图", "Stacked = true：同一类目的柱状系列纵向累加，适合构成对比。");
        var chart = new ElChart
        {
            Title = "渠道转化（堆叠）",
            Stacked = true,
            ShowGrid = true,
            Size = new Size(640, 280),
            Margin = new Padding(0, 0, 0, 12),
        };
        chart.Categories = new[] { "一月", "二月", "三月", "四月", "五月" };
        chart.Series.Add(new ElChartSeries("线上", new double[] { 320, 302, 341, 374, 390 }));
        chart.Series.Add(new ElChartSeries("门店", new double[] { 120, 132, 101, 134, 90 }));
        chart.Series.Add(new ElChartSeries("分销", new double[] { 150, 232, 201, 154, 190 }));
        content.Controls.Add(chart);
        content.SetFlowBreak(chart, true);
        Body.Controls.Add(content);
    }

    private void BuildPieCard()
    {
        var content = CreateCard("饼图 / 环形图", "ElPieChart：InnerRatio = 0 为实心饼，大于 0 为环形；扇区百分比自动标注。");
        var pie = new ElPieChart
        {
            Title = "渠道占比",
            Size = new Size(310, 250),
            Margin = new Padding(0, 0, 12, 12),
        };
        pie.Slices.Add(new ElPieSlice("搜索引擎", 420));
        pie.Slices.Add(new ElPieSlice("直接访问", 310));
        pie.Slices.Add(new ElPieSlice("社交媒体", 230));
        pie.Slices.Add(new ElPieSlice("邮件营销", 150));

        var donut = new ElPieChart
        {
            Title = "资源类型",
            InnerRatio = 0.55f,
            Size = new Size(310, 250),
            Margin = new Padding(0, 0, 0, 12),
        };
        donut.Slices.Add(new ElPieSlice("图片", 260));
        donut.Slices.Add(new ElPieSlice("视频", 180));
        donut.Slices.Add(new ElPieSlice("文档", 120));
        donut.Slices.Add(new ElPieSlice("其它", 60));
        content.Controls.Add(pie);
        content.Controls.Add(donut);
        content.SetFlowBreak(donut, true);
        Body.Controls.Add(content);
    }

    private void BuildIndustrialCard()
    {
        var content = CreateCard("工业仪表小件", "ElBattery / ElSignal / ElLedLabel / ElGauge：状态色走语义令牌，告警阈值即时换色。");

        var battery = new ElBattery { Level = 76, Size = new Size(72, 32), Margin = new Padding(0, 0, 16, 12) };
        var batteryWarn = new ElBattery { Level = 12, Size = new Size(72, 32), Margin = new Padding(0, 0, 16, 12) };
        var batteryCharge = new ElBattery { Level = 45, Charging = true, Size = new Size(72, 32), Margin = new Padding(0, 0, 16, 12) };
        content.Controls.Add(battery);
        content.Controls.Add(batteryWarn);
        content.Controls.Add(batteryCharge);

        var signal = new ElSignal { Level = 4, Size = new Size(64, 30), Margin = new Padding(0, 0, 16, 12) };
        var signalLow = new ElSignal { Level = 1, Size = new Size(64, 30), Margin = new Padding(0, 0, 16, 12) };
        content.Controls.Add(signal);
        content.Controls.Add(signalLow);

        var ledOn = new ElLedLabel { Text = "服务运行中", Size = new Size(150, 28), Margin = new Padding(0, 0, 16, 12) };
        var ledOff = new ElLedLabel { Text = "备份完成", On = false, Size = new Size(150, 28), Margin = new Padding(0, 0, 0, 12) };
        content.Controls.Add(ledOn);
        content.Controls.Add(ledOff);
        content.SetFlowBreak(ledOff, true);

        var gauge = new ElGauge { Value = 62, Title = "CPU 占用", Unit = "%", WarnValue = 85, Size = new Size(220, 160), Margin = new Padding(0, 0, 16, 12) };
        var gaugeWarn = new ElGauge { Value = 92, Title = "内存占用", Unit = "%", WarnValue = 85, Size = new Size(220, 160), Margin = new Padding(0, 0, 16, 12) };
        var gaugeHalf = new ElGauge { Value = 35, Max = 200, Title = "当日产量", Unit = "件", Size = new Size(220, 160), Margin = new Padding(0, 0, 0, 12) };
        content.Controls.Add(gauge);
        content.Controls.Add(gaugeWarn);
        content.Controls.Add(gaugeHalf);
        content.SetFlowBreak(gaugeHalf, true);
        Body.Controls.Add(content);
    }
}
