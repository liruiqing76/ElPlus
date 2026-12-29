using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ElPlus.Tests;

public class ElIndustrialTests
{
    [Fact]
    public void DefaultsAndCoercion_ShouldBeExpected()
    {
        Wpf.Run(() =>
        {
            var battery = new ElBattery();
            Assert.Equal(0d, battery.Level);
            Assert.Equal(20d, battery.WarnThreshold);
            Assert.False(battery.Charging);
            battery.Level = 150d;
            Assert.Equal(100d, battery.Level);
            battery.Level = -5d;
            Assert.Equal(0d, battery.Level);
            battery.Level = double.NaN;
            Assert.Equal(0d, battery.Level);
            battery.WarnThreshold = 0d;
            Assert.Equal(1d, battery.WarnThreshold);
            battery.WarnThreshold = 200d;
            Assert.Equal(100d, battery.WarnThreshold);
            battery.WarnThreshold = double.NaN;
            Assert.Equal(20d, battery.WarnThreshold);
            battery.Charging = true;
            Assert.True(battery.Charging);

            var signal = new ElSignal();
            Assert.Equal(5, signal.Level);
            signal.Level = -3;
            Assert.Equal(0, signal.Level);
            signal.Level = 99;
            Assert.Equal(5, signal.Level);
            signal.Level = 2;
            Assert.Equal(2, signal.Level);

            var led = new ElLedLabel();
            Assert.True(led.On);
            Assert.Equal(string.Empty, led.Text);
            Assert.Null(led.LedColor);
            led.Text = null!;
            Assert.Equal(string.Empty, led.Text);
            led.On = false;
            Assert.False(led.On);
            led.LedColor = Colors.OrangeRed;
            Assert.Equal(Colors.OrangeRed, led.LedColor);

            var gauge = new ElGauge();
            Assert.Equal(0d, gauge.Value);
            Assert.Equal(100d, gauge.Max);
            Assert.Null(gauge.WarnValue);
            Assert.Null(gauge.Title);
            Assert.Null(gauge.Unit);
            gauge.Max = 0d;
            Assert.Equal(1d, gauge.Max);
            gauge.Max = double.NaN;
            Assert.Equal(100d, gauge.Max);
            gauge.Max = 50d;
            gauge.Value = 80d;
            Assert.Equal(50d, gauge.Value);
            gauge.Value = -10d;
            Assert.Equal(0d, gauge.Value);
            gauge.Value = double.NaN;
            Assert.Equal(0d, gauge.Value);
            gauge.Max = 20d;
            gauge.Value = 15d;
            Assert.Equal(15d, gauge.Value);
            gauge.WarnValue = 12d;
            gauge.Title = "负载";
            gauge.Unit = "%";
            Assert.Equal(12d, gauge.WarnValue);
            Assert.Equal("负载", gauge.Title);
            Assert.Equal("%", gauge.Unit);
        });
    }

    [Fact]
    public void StylesAndDefaultSizes_ShouldLoad()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var battery = new ElBattery { Visibility = Visibility.Visible };
            var signal = new ElSignal { Visibility = Visibility.Visible };
            var led = new ElLedLabel { Text = "运行", Visibility = Visibility.Visible };
            var gauge = new ElGauge { Value = 60, Title = "负载", Unit = "%", Visibility = Visibility.Visible };
            var panel = new StackPanel { Orientation = Orientation.Vertical };
            panel.Children.Add(battery);
            panel.Children.Add(signal);
            panel.Children.Add(led);
            panel.Children.Add(gauge);
            var window = Wpf.ShowOffscreen(panel, 320, 320);
            try
            {
                Wpf.DoEvents();
                foreach (Control control in panel.Children)
                {
                    control.ApplyTemplate();
                }

                Wpf.DoEvents();
                Assert.NotNull(battery.Template);
                Assert.NotNull(signal.Template);
                Assert.NotNull(led.Template);
                Assert.NotNull(gauge.Template);
                Assert.NotNull(battery.Template!.FindName("PART_Root", battery));
                Assert.NotNull(signal.Template!.FindName("PART_Root", signal));
                Assert.NotNull(led.Template!.FindName("PART_Root", led));
                Assert.NotNull(gauge.Template!.FindName("PART_Root", gauge));

                Assert.Equal(64d, battery.Width);
                Assert.Equal(30d, battery.Height);
                Assert.Equal(60d, signal.Width);
                Assert.Equal(26d, signal.Height);
                Assert.Equal(90d, led.Width);
                Assert.Equal(24d, led.Height);
                Assert.Equal(180d, gauge.Width);
                Assert.Equal(120d, gauge.Height);
                Assert.Equal(64d, battery.ActualWidth, 1);
                Assert.Equal(30d, battery.ActualHeight, 1);
                Assert.Equal(60d, signal.ActualWidth, 1);
                Assert.Equal(26d, signal.ActualHeight, 1);
                Assert.Equal(90d, led.ActualWidth, 1);
                Assert.Equal(24d, led.ActualHeight, 1);
                Assert.Equal(180d, gauge.ActualWidth, 1);
                Assert.Equal(120d, gauge.ActualHeight, 1);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Render_ShouldDrawInBothThemes()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var battery = new ElBattery { Level = 60, Visibility = Visibility.Visible };
            var signal = new ElSignal { Level = 3, Visibility = Visibility.Visible };
            var led = new ElLedLabel { Text = "运行", Visibility = Visibility.Visible };
            var gauge = new ElGauge { Value = 70, WarnValue = 80, Title = "负载", Unit = "%", Visibility = Visibility.Visible };
            battery.HorizontalAlignment = HorizontalAlignment.Left;
            battery.VerticalAlignment = VerticalAlignment.Top;
            signal.HorizontalAlignment = HorizontalAlignment.Left;
            signal.VerticalAlignment = VerticalAlignment.Top;
            led.HorizontalAlignment = HorizontalAlignment.Left;
            led.VerticalAlignment = VerticalAlignment.Top;
            gauge.HorizontalAlignment = HorizontalAlignment.Left;
            gauge.VerticalAlignment = VerticalAlignment.Top;
            var panel = new StackPanel { Orientation = Orientation.Vertical };
            panel.Children.Add(battery);
            panel.Children.Add(signal);
            panel.Children.Add(led);
            panel.Children.Add(gauge);
            var window = Wpf.ShowOffscreen(panel, 320, 320);
            try
            {
                Wpf.DoEvents();
                var batteryColors = CountDistinctColors(battery, 64, 30);
                var signalColors = CountDistinctColors(signal, 60, 26);
                var ledColors = CountDistinctColors(led, 90, 24);
                var gaugeColors = CountDistinctColors(gauge, 180, 120);
                Assert.True(batteryColors >= 3, $"电量条应绘制边框、填充与透明背景，实际 {batteryColors}");
                Assert.True(signalColors >= 3, $"信号条应绘制点亮与熄灭档位，实际 {signalColors}");
                Assert.True(ledColors >= 3, $"LED 标签应绘制圆点、光晕与文本，实际 {ledColors}");
                Assert.True(gaugeColors >= 4, $"仪表盘应绘制轨道、高亮弧、指针与文本，实际 {gaugeColors}");

                // 充电 + 告警状态渲染
                battery.Charging = true;
                battery.Level = 10;
                gauge.Value = 95;
                Wpf.DoEvents();
                Assert.True(CountDistinctColors(battery, 64, 30) >= 4, "充电态应叠加闪电标记与填充");
                Assert.True(CountDistinctColors(gauge, 180, 120) >= 4, "告警态应使用警告色重绘");

                // 临界值不抛异常
                battery.Level = 0;
                signal.Level = 0;
                led.On = false;
                gauge.Value = 0;
                Wpf.DoEvents();
                Assert.True(CountDistinctColors(battery, 64, 30) >= 2);
                Assert.True(CountDistinctColors(signal, 60, 26) >= 2);
                Assert.True(CountDistinctColors(led, 90, 24) >= 2);
                Assert.True(CountDistinctColors(gauge, 180, 120) >= 3);

                ElTheme.Apply(Application.Current!, ElThemeMode.Dark, ElPalette.DefaultPrimary);
                Wpf.DoEvents();
                try
                {
                    led.On = true;
                    gauge.Value = 50;
                    Wpf.DoEvents();
                    Assert.True(CountDistinctColors(battery, 64, 30) >= 2);
                    Assert.True(CountDistinctColors(signal, 60, 26) >= 2);
                    Assert.True(CountDistinctColors(led, 90, 24) >= 3);
                    Assert.True(CountDistinctColors(gauge, 180, 120) >= 4);
                }
                finally
                {
                    ElTheme.Apply(Application.Current!, ElThemeMode.Light, ElPalette.DefaultPrimary);
                    Wpf.DoEvents();
                }
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    private static int CountDistinctColors(FrameworkElement element, int width, int height)
    {
        Wpf.DoEvents();
        element.UpdateLayout();
        Wpf.DoEvents();
        var w = (int)Math.Round(element.ActualWidth > 0 ? element.ActualWidth : width);
        var h = (int)Math.Round(element.ActualHeight > 0 ? element.ActualHeight : height);
        var bitmap = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(new VisualBrush(element), null, new Rect(0, 0, w, h));
        }

        bitmap.Render(visual);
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
