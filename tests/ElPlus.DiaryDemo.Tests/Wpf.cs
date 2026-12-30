using System.Threading;
using System.Windows;
using System.Windows.Threading;

namespace ElPlus.DiaryDemo.Tests;

/// <summary>DiaryDemo 的 WPF 单测基础设施：常驻 STA 线程 + 一次性的主题与样式装载。</summary>
internal static class Wpf
{
    private static readonly Lazy<Dispatcher> StaDispatcher = new(StartSta, LazyThreadSafetyMode.ExecutionAndPublication);

    private static Dispatcher StartSta()
    {
        var ready = new ManualResetEventSlim();
        Dispatcher? dispatcher = null;
        var thread = new Thread(() =>
        {
            var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            var styles = new ResourceDictionary
            {
                Source = new Uri("pack://application:,,,/ElPlus.DiaryDemo;component/Styles/Diary.xaml", UriKind.Absolute),
            };
            application.Resources.MergedDictionaries.Add(styles);
            DiaryTheme.Apply(application);
            dispatcher = Dispatcher.CurrentDispatcher;
            ready.Set();
            Dispatcher.Run();
        })
        {
            IsBackground = true,
            Name = "ElPlus.DiaryDemo.Tests.STA",
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        ready.Wait();
        return dispatcher!;
    }

    public static void Run(Action action) => StaDispatcher.Value.Invoke(action);

    public static void DoEvents()
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(
            DispatcherPriority.ApplicationIdle,
            new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    public static void ResetTheme()
    {
        ElTheme.Apply(Application.Current!, ElThemeMode.Light, ElPalette.DefaultPrimary);
        DiaryTheme.Apply(Application.Current!);
    }
}
