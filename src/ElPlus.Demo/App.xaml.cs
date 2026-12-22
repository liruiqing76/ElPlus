using System.Windows;

namespace ElPlus.Demo;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // 唯一必须写的一行：装载设计令牌 + 语义字典（默认浅色），后续可随时切换
        ElTheme.Apply(this);

        var window = new MainWindow();
        MainWindow = window;
        window.Show();

        // 离屏截图验证模式：ElPlus.Demo.exe --screenshot <输出目录>
        var shotIndex = Array.IndexOf(e.Args, "--screenshot");
        if (shotIndex >= 0 && shotIndex + 1 < e.Args.Length)
        {
            var dir = e.Args[shotIndex + 1];
            Dispatcher.BeginInvoke(new Action(async () =>
            {
                try
                {
                    await ScreenshotRunner.CaptureAllAsync(window, dir);
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine(ex);
                    Environment.ExitCode = 1;
                }
                finally
                {
                    Shutdown();
                }
            }), System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        }
    }
}
