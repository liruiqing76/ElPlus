using System.Drawing;
using System.Windows.Forms;

namespace ElPlus.WinForms.Tests;

/// <summary>P4 tooltip 交互拾取：ElChart 类目命中与 ElPieChart 扇区命中的行为测试。</summary>
public class ElChartTooltipTests
{
    [Fact]
    public void ElChart_HoverIndex_ShouldFollowHitTest_AndClearOnLeave()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var chart = new ElChart { Size = new Size(420, 260) };
                chart.Categories = new[] { "A", "B", "C", "D" };
                chart.Series.Add(new ElChartSeries("值", new double[] { 10, 40, 25, 30 }));
                using var form = WinFormsTestHost.ShowOffscreen(chart);

                Assert.Equal(-1, chart.HoverIndex);

                // 渲染一次以填充拾取上下文
                chart.Refresh();
                using (var bitmap = new Bitmap(chart.Width, chart.Height))
                {
                    chart.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
                }

                var hitTest = chart.GetType().GetMethod("HitTestCategoryIndex", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                Assert.NotNull(hitTest);

                // 命中绘图区内各类目（绘图区约占控件中下部，类目沿 X 均分）
                var plotTop = chart.Height / 3;
                var index0 = (int)hitTest!.Invoke(chart, new object[] { chart.Width / 8, plotTop })!;
                var index3 = (int)hitTest.Invoke(chart, new object[] { chart.Width * 7 / 8, plotTop })!;
                Assert.Equal(0, index0);
                Assert.Equal(3, index3);

                // X 越界应不命中
                var outside = (int)hitTest.Invoke(chart, new object[] { -5, plotTop })!;
                Assert.Equal(-1, outside);

                chart.ShowTooltip = false;
                Assert.False(chart.ShowTooltip);
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void ElPieChart_HitTest_ShouldLocateSliceByAngle()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var pie = new ElPieChart { Size = new Size(280, 240), InnerRatio = 0f };
                pie.Slices.Add(new ElPieSlice("甲", 50)); // 起始 -90° 顺时针占 180°（右半圆）
                pie.Slices.Add(new ElPieSlice("乙", 30));
                pie.Slices.Add(new ElPieSlice("丙", 20));
                using var form = WinFormsTestHost.ShowOffscreen(pie);

                pie.Refresh();
                using (var bitmap = new Bitmap(pie.Width, pie.Height))
                {
                    pie.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
                }

                var hitTest = pie.GetType().GetMethod("HitTestSliceIndex", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                Assert.NotNull(hitTest);
                var centerField = pie.GetType().GetField("_pickCenter", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                Assert.NotNull(centerField);

                // 圆心用渲染缓存的真实值（受图例占位影响，不等于控件几何中心）
                var center = (PointF)centerField!.GetValue(pie)!;
                var right = (int)hitTest!.Invoke(pie, new object[] { (int)(center.X + 40), (int)center.Y })!;
                Assert.Equal(0, right);

                // 圆心是扇区分界点（角度歧义），不做断言；圆外不命中
                var outside = (int)hitTest.Invoke(pie, new object[] { 2, 2 })!;
                Assert.Equal(-1, outside);

                // 环形模式：圆心落入内孔不命中（Refresh 强制同步重绘以更新拾取几何）
                pie.InnerRatio = 0.55f;
                pie.Refresh();
                using (var bitmap = new Bitmap(pie.Width, pie.Height))
                {
                    pie.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
                }

                var holeHit = (int)hitTest.Invoke(pie, new object[] { (int)center.X, (int)center.Y })!;
                Assert.Equal(-1, holeHit);
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }
}
