using System.Windows;
using System.Windows.Threading;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace ElPlus;

/// <summary>
/// Windows 系统通知（任务栏托盘气泡；在 Windows 10 / 11 上由系统显示为通知）。
/// 与库内的 <see cref="ElNotification"/> 分开：前者由操作系统展示、不参与 ElPlus 主题；后者是窗口内浮层。
/// <para>只在 UI 线程调用；内部使用 WinForms <see cref="Forms.NotifyIcon"/> 的托盘气泡能力，不监听系统事件。</para>
/// </summary>
public static class ElSystemNotification
{
    private const string DefaultApplicationName = "ElPlus";
    private const int MaxNotifyTextLength = 63;

    private static Forms.NotifyIcon? _icon;
    private static DispatcherTimer? _timer;
    private static bool _disposing;

    /// <summary>用户点击当前系统通知时触发。</summary>
    public static event EventHandler? Clicked;

    /// <summary>当前系统通知被关闭（超时或用户关闭）时触发。</summary>
    public static event EventHandler? Closed;

    /// <summary>
    /// 显示一条 Windows 系统通知。
    /// </summary>
    /// <param name="message">通知正文，不能为空。</param>
    /// <param name="title">通知标题，默认空字符串。</param>
    /// <param name="icon">通知图标，默认 <see cref="ElSystemNotificationIcon.Information"/>。</param>
    /// <param name="timeout">显示时长；为 null 时使用默认 5 秒，实际取值限制在 1～30 秒。</param>
    /// <exception cref="ArgumentException"><paramref name="message"/> 为 null、空串或仅空白字符。</exception>
    /// <exception cref="InvalidOperationException">未在 UI 线程调用。</exception>
    public static void Show(
        string message,
        string? title = null,
        ElSystemNotificationIcon icon = ElSystemNotificationIcon.Information,
        TimeSpan? timeout = null)
        => Show(new ElSystemNotificationOptions
        {
            Message = message,
            Title = title ?? string.Empty,
            Icon = icon,
            Timeout = timeout ?? ElSystemNotificationOptions.DefaultTimeout,
        });

    /// <summary>
    /// 按配置显示一条 Windows 系统通知；新的通知会复用同一个托盘宿主并替换当前显示内容。
    /// </summary>
    /// <param name="options">通知配置。</param>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> 为 null。</exception>
    /// <exception cref="ArgumentException"><see cref="ElSystemNotificationOptions.Message"/> 为空或仅空白字符。</exception>
    /// <exception cref="InvalidOperationException">未在 UI 线程调用。</exception>
    public static void Show(ElSystemNotificationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (string.IsNullOrWhiteSpace(options.Message))
        {
            throw new ArgumentException("系统通知内容不能为空。", nameof(options));
        }

        EnsureUiThread();

        var timeout = options.Timeout <= TimeSpan.Zero ? ElSystemNotificationOptions.DefaultTimeout : options.Timeout;
        var milliseconds = (int)Math.Clamp(timeout.TotalMilliseconds, 1000, 30000);

        var host = EnsureHost();
        host.Text = NormalizeApplicationName(options.ApplicationName);
        host.Icon = options.TrayIcon ?? Drawing.SystemIcons.Application;
        host.BalloonTipTitle = options.Title ?? string.Empty;
        host.BalloonTipText = options.Message;
        host.BalloonTipIcon = MapIcon(options.Icon);
        host.ShowBalloonTip(milliseconds);

        RestartTimer(milliseconds);
    }

    /// <summary>立即关闭当前系统通知并释放托盘宿主；没有通知时调用无副作用。</summary>
    /// <exception cref="InvalidOperationException">未在 UI 线程调用。</exception>
    public static void Dismiss()
    {
        EnsureUiThread();
        StopTimer();
        DisposeHost();
    }

    private static void EnsureUiThread()
    {
        if (Application.Current?.Dispatcher is { } dispatcher && !dispatcher.CheckAccess())
        {
            throw new InvalidOperationException("ElSystemNotification 只能在 UI 线程调用；后台线程请先 Dispatcher.Invoke。");
        }
    }

    private static string NormalizeApplicationName(string? value)
    {
        var text = string.IsNullOrWhiteSpace(value) ? DefaultApplicationName : value.Trim();
        return text.Length <= MaxNotifyTextLength ? text : text.Substring(0, MaxNotifyTextLength);
    }

    internal static Forms.ToolTipIcon MapIcon(ElSystemNotificationIcon icon) => icon switch
    {
        ElSystemNotificationIcon.Warning => Forms.ToolTipIcon.Warning,
        ElSystemNotificationIcon.Error => Forms.ToolTipIcon.Error,
        ElSystemNotificationIcon.None => Forms.ToolTipIcon.None,
        _ => Forms.ToolTipIcon.Info,
    };

    private static Forms.NotifyIcon EnsureHost()
    {
        if (_icon is not null)
        {
            return _icon;
        }

        _icon = new Forms.NotifyIcon
        {
            Icon = Drawing.SystemIcons.Application,
            Text = DefaultApplicationName,
            Visible = true,
        };
        _icon.BalloonTipClicked += OnClicked;
        _icon.BalloonTipClosed += OnClosed;
        return _icon;
    }

    private static void RestartTimer(int milliseconds)
    {
        StopTimer();
        var dispatcher = System.Windows.Threading.Dispatcher.CurrentDispatcher;
        _timer = new DispatcherTimer(DispatcherPriority.Normal, dispatcher)
        {
            Interval = TimeSpan.FromMilliseconds(milliseconds + 1500),
        };
        _timer.Tick += (_, _) =>
        {
            StopTimer();
            DisposeHost();
        };
        _timer.Start();
    }

    private static void StopTimer()
    {
        if (_timer is null)
        {
            return;
        }

        _timer.Stop();
        _timer = null;
    }

    private static void DisposeHost()
    {
        if (_icon is null || _disposing)
        {
            return;
        }

        _disposing = true;
        try
        {
            _icon.BalloonTipClicked -= OnClicked;
            _icon.BalloonTipClosed -= OnClosed;
            _icon.Visible = false;
            _icon.Dispose();
            _icon = null;
        }
        finally
        {
            _disposing = false;
        }
    }

    private static void OnClicked(object? sender, EventArgs e) => Clicked?.Invoke(null, EventArgs.Empty);

    private static void OnClosed(object? sender, EventArgs e)
    {
        Closed?.Invoke(null, EventArgs.Empty);
        StopTimer();
        DisposeHost();
    }
}
