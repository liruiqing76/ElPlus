using System.Windows;
using ElPlus;

namespace ElPlus.WeChatDemo;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // SDD 实现要点：先装载 ElPlus 令牌与默认控件样式，再叠加微信配色主题。
        ElTheme.Apply(this);
        ElTheme.SetPrimaryColor(ElPalette.FromHex("#07C160"));

        var window = new MainWindow();
        MainWindow = window;
        window.Show();

        // 离屏截图验证模式：ElPlus.WeChatDemo.exe --screenshot <输出目录>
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
