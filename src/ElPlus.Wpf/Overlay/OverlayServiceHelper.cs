using System.Windows;
using System.Windows.Media;

namespace ElPlus;

/// <summary>命令式服务（Message / Notification / MessageBox / Loading）共用的小工具：窗口解析与令牌读取。</summary>
internal static class OverlayServiceHelper
{
    /// <summary>按「显式指定 → 当前活动窗口 → 主窗口 → 任一已加载可见窗口」顺序解析目标窗口。</summary>
    public static Window ResolveOwner(Window? owner)
    {
        if (owner is not null)
        {
            if (!owner.IsLoaded)
            {
                throw new InvalidOperationException("指定的 Owner 窗口尚未完成加载（Loaded），无法显示浮层。");
            }

            return owner;
        }

        var app = Application.Current;
        if (app is null)
        {
            throw new InvalidOperationException("未找到 Application 实例，无法定位浮层宿主窗口。");
        }

        var window = app.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive && w.IsLoaded)
                     ?? (app.MainWindow is { IsLoaded: true } main ? main : null)
                     ?? app.Windows.OfType<Window>().FirstOrDefault(w => w.IsLoaded && w.IsVisible);
        return window ?? throw new InvalidOperationException("找不到可用的宿主窗口（窗口尚未 Loaded），无法显示浮层。");
    }

    /// <summary>读取数值令牌；缺失时返回 <paramref name="fallback"/>。</summary>
    public static double ReadToken(string key, double fallback)
    {
        var value = Application.Current?.TryFindResource(key);
        return value is double number ? number : fallback;
    }

    /// <summary>读取主题画刷令牌；缺失时返回 null。</summary>
    public static Brush? ResolveBrush(string key) => Application.Current?.TryFindResource(key) as Brush;

    /// <summary>读取样式资源；缺失时返回 null。</summary>
    public static Style? ResolveStyle(string key) => Application.Current?.TryFindResource(key) as Style;

    /// <summary>读取模板资源；缺失时返回 null。</summary>
    public static DataTemplate? ResolveTemplate(string key) => Application.Current?.TryFindResource(key) as DataTemplate;
}
