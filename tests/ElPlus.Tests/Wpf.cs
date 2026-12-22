using System.Threading;
using System.Windows;
using System.Windows.Threading;

namespace ElPlus.Tests;

/// <summary>
/// WPF 单测基础设施：所有依赖 Application / Dispatcher / 窗口的测试都跑在同一个常驻 STA 线程上，
/// 避免 Application.Current 与资源字典的线程亲和性问题。
/// </summary>
internal static class Wpf
{
    private static readonly Lazy<Dispatcher> StaDispatcher = new(StartSta, LazyThreadSafetyMode.ExecutionAndPublication);

    private static Dispatcher StartSta()
    {
        var ready = new ManualResetEventSlim();
        Dispatcher? dispatcher = null;
        var thread = new Thread(() =>
        {
            _ = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            dispatcher = Dispatcher.CurrentDispatcher;
            ready.Set();
            Dispatcher.Run();
        })
        {
            IsBackground = true,
            Name = "ElPlus.Tests.STA",
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        ready.Wait();
        return dispatcher!;
    }

    public static void Run(Action action) => StaDispatcher.Value.Invoke(action);

    public static T Run<T>(Func<T> func) => StaDispatcher.Value.Invoke(func);

    /// <summary>把布局、Loaded 与 Dispatcher 队列跑到空闲（在当前 STA 线程内调用）。</summary>
    public static void DoEvents()
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(
            DispatcherPriority.ApplicationIdle,
            new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    /// <summary>确保主题已装载（幂等），并回到默认浅色 + 默认主色。</summary>
    public static void EnsureTheme()
    {
        Run(() => ElTheme.Apply(Application.Current!, ElThemeMode.Light, ElPalette.DefaultPrimary));
    }

    /// <summary>在当前 STA 线程显示一个屏幕外的无边框窗口（不激活、不抢焦点），返回窗口供测试在 finally 中 Close。</summary>
    public static Window ShowOffscreen(UIElement content, double width = 240, double height = 160)
    {
        var window = new Window
        {
            Content = content,
            Width = width,
            Height = height,
            WindowStyle = WindowStyle.None,
            ShowInTaskbar = false,
            ShowActivated = false,
            Left = -3000,
            Top = -3000,
            WindowStartupLocation = WindowStartupLocation.Manual,
        };
        window.Show();
        DoEvents();
        return window;
    }

    public static string Hex(System.Windows.Media.Color color) => $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}";
}
