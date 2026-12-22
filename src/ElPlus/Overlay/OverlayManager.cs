using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>
/// 浮层统一入口。所有弹出层组件（Tooltip / Popover / Dropdown / Select 下拉 / Dialog …）共用同一套宿主与定位：
/// 不创建新窗口，挂在目标所在窗口的 AdornerLayer 上，自动跟随目标移动、滚动、窗口缩放。
/// </summary>
public static class OverlayManager
{
    private static readonly ConditionalWeakTable<Window, OverlayLayer> Layers = new();

    /// <summary>
    /// 在 <paramref name="target"/> 旁显示浮层。
    /// </summary>
    /// <param name="target">锚点元素，必须已经位于某个已加载的窗口可视树中。</param>
    /// <param name="content">浮层内容；每次显示请传新实例（已属于其他父级会抛异常），也可用工厂重载。</param>
    /// <param name="options">行为配置；null 使用默认值（bottom、间距 10、可翻转、点外关闭、Esc 关闭）。</param>
    public static OverlayHandle Show(FrameworkElement target, object content, OverlayOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(content);
        var element = content as FrameworkElement ?? new ContentPresenter { Content = content };
        return ShowCore(target, element, options);
    }

    /// <summary>
    /// 用工厂创建浮层内容并在 <paramref name="target"/> 旁显示（适合一次性内容，无需复用元素）。
    /// </summary>
    public static OverlayHandle Show(FrameworkElement target, Func<FrameworkElement> contentFactory, OverlayOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(contentFactory);
        var element = contentFactory() ?? throw new InvalidOperationException("contentFactory 返回了 null。");
        return ShowCore(target, element, options);
    }

    /// <summary>关闭指定窗口上全部已打开的浮层。</summary>
    public static void CloseAll(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        if (Layers.TryGetValue(window, out var layer))
        {
            layer.CloseAll();
        }
    }

    /// <summary>查询指定窗口上当前打开的浮层数量。</summary>
    public static int GetOpenCount(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        return Layers.TryGetValue(window, out var layer) ? layer.Count : 0;
    }

    private static OverlayHandle ShowCore(FrameworkElement target, FrameworkElement content, OverlayOptions? options)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(content);

        var window = Window.GetWindow(target)
                     ?? throw new InvalidOperationException("目标元素不在任何窗口的可视树中，无法显示浮层。");
        if (!window.IsLoaded)
        {
            throw new InvalidOperationException("窗口尚未完成加载（Loaded），此时无法显示浮层；请在 Loaded 之后调用。");
        }

        var layer = Layers.GetValue(window, static w => new OverlayLayer(w));
        return layer.Add(target, content, options ?? new OverlayOptions());
    }
}
