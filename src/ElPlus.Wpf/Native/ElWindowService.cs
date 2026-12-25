using System.Windows;

namespace ElPlus;

/// <summary>
/// 独立窗口（<see cref="ElWindow"/>）的创建与打开服务，按 <see cref="ElWindowOptions"/> 配置标题、尺寸、Owner、
/// 局部主题 / 语言 / 尺寸档位，并提供普通显示与模态显示两个入口。
/// </summary>
public static class ElWindowService
{
    /// <summary>
    /// 按配置创建窗口但不显示（适合需要先挂事件或修改属性再显示的调用方）。
    /// </summary>
    /// <param name="options">窗口配置。</param>
    /// <returns>已按配置初始化的 <see cref="ElWindow"/>。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> 为 null。</exception>
    public static ElWindow Create(ElWindowOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var window = new ElWindow
        {
            Title = options.Title ?? string.Empty,
            Content = options.Content,
            ShowInTaskbar = options.ShowInTaskbar,
            ResizeMode = options.ResizeMode,
            WindowStartupLocation = options.WindowStartupLocation,
            Topmost = options.Topmost,
        };

        if (options.Width is { } width)
        {
            window.Width = width;
        }

        if (options.Height is { } height)
        {
            window.Height = height;
        }

        if (options.MinWidth is { } minWidth)
        {
            window.MinWidth = minWidth;
        }

        if (options.MinHeight is { } minHeight)
        {
            window.MinHeight = minHeight;
        }

        if (options.Owner is not null)
        {
            window.Owner = options.Owner;
        }

        if (options.Theme is not null)
        {
            ElConfigScope.SetTheme(window, options.Theme);
        }

        if (options.Locale is not null)
        {
            ElConfigScope.SetLocale(window, options.Locale);
        }

        if (options.Size is { } size)
        {
            ElSizeScope.SetSize(window, size);
        }

        return window;
    }

    /// <summary>按配置创建并以非模态方式显示窗口。</summary>
    /// <param name="options">窗口配置。</param>
    /// <returns>已显示的窗口实例。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> 为 null。</exception>
    public static ElWindow Show(ElWindowOptions options)
    {
        var window = Create(options);
        window.Show();
        return window;
    }

    /// <summary>按配置创建并以模态方式显示窗口，直到窗口关闭后返回。</summary>
    /// <param name="options">窗口配置。</param>
    /// <returns>模态窗口的 <see cref="Window.DialogResult"/>；未设置结果时返回 null。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> 为 null。</exception>
    public static bool? ShowDialog(ElWindowOptions options)
    {
        var window = Create(options);
        return window.ShowDialog();
    }
}
