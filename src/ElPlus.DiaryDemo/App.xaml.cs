using System.IO;
using System.Windows;
using System.Windows.Threading;
using ElPlus.DiaryDemo.Services;

namespace ElPlus.DiaryDemo;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // 装载 ElPlus 令牌与默认控件样式，再叠加日记本主题色
        DiaryTheme.Apply(this);

        var shotIndex = Array.IndexOf(e.Args, "--screenshot");
        if (shotIndex >= 0 && shotIndex + 1 < e.Args.Length)
        {
            StartScreenshotMode(e.Args[shotIndex + 1]);
            return;
        }

        var window = new MainWindow();
        MainWindow = window;
        window.Show();
    }

    private void StartScreenshotMode(string outputDirectory)
    {
        var tempDirectory = Path.Combine(Path.GetTempPath(), "ElPlusDiaryDemoShots");
        Directory.CreateDirectory(tempDirectory);
        var dataPath = Path.Combine(tempDirectory, "diary.json");
        if (File.Exists(dataPath))
        {
            File.Delete(dataPath);
        }

        var fixedNow = new DateTime(2026, 12, 30, 21, 0, 0);
        var window = new MainWindow(new DiaryStore(dataPath), seedWhenEmpty: true, nowProvider: () => fixedNow);
        MainWindow = window;
        window.Show();

        Dispatcher.BeginInvoke(new Action(async () =>
        {
            try
            {
                await ScreenshotRunner.CaptureAllAsync(window, outputDirectory);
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
        }), DispatcherPriority.ApplicationIdle);
    }
}
