using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>
/// 浮层统一入口。所有弹出层组件（Tooltip / Popover / Dropdown / Select 下拉 / Dialog / Drawer / Message …）共用同一套宿主与定位：
/// 不创建新窗口，挂在目标所在窗口的 AdornerLayer 上，自动跟随目标移动、滚动、窗口缩放。
/// </summary>
public static class OverlayManager
{
    private static readonly ConditionalWeakTable<Window, OverlayLayer> Layers = new();

    /// <summary>
    /// 附加属性：浮层实际生效的方位（翻转后），由 <see cref="OverlayLayer"/> 写入浮层内容根元素，供模板 / 代码读取。
    /// 默认 <see cref="OverlayPlacement.Bottom"/>。
    /// </summary>
    public static readonly DependencyProperty ResolvedPlacementProperty = DependencyProperty.RegisterAttached(
        "ResolvedPlacement",
        typeof(OverlayPlacement),
        typeof(OverlayManager),
        new FrameworkPropertyMetadata(OverlayPlacement.Bottom));

    /// <summary>
    /// 附加属性：箭头沿交叉轴相对浮层中心的偏移（DIP），由 <see cref="OverlayLayer"/> 写入浮层内容根元素。
    /// 默认 0。
    /// </summary>
    public static readonly DependencyProperty ArrowOffsetProperty = DependencyProperty.RegisterAttached(
        "ArrowOffset",
        typeof(double),
        typeof(OverlayManager),
        new FrameworkPropertyMetadata(0d));

    /// <summary>读取浮层内容上记录的实际方位。</summary>
    /// <param name="element">浮层内容根元素。</param>
    public static OverlayPlacement GetResolvedPlacement(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (OverlayPlacement)element.GetValue(ResolvedPlacementProperty);
    }

    /// <summary>读取浮层内容上记录的箭头偏移（DIP）。</summary>
    /// <param name="element">浮层内容根元素。</param>
    public static double GetArrowOffset(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(ArrowOffsetProperty);
    }

    /// <summary>
    /// 在 <paramref name="target"/> 旁显示浮层。
    /// </summary>
    /// <param name="target">锚点元素，必须已经位于某个已加载的窗口可视树中。</param>
    /// <param name="content">浮层内容；每次显示请传新实例（已属于其他父级会抛异常），也可用工厂重载。</param>
    /// <param name="options">行为配置；null 使用默认值（bottom、间距 10、可翻转、点外关闭、Esc 关闭）。</param>
#pragma warning disable RS0026 // v1.0 既有内容对象与内容工厂双入口重载，保留以兼容两种浮层调用方式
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
#pragma warning restore RS0026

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

    /// <summary>
    /// 以窗口内容根为锚点显示视口定位浮层（Message / Notification / Dialog / Drawer / Loading 等命令式服务使用）。
    /// </summary>
    internal static OverlayHandle ShowForWindow(Window window, FrameworkElement content, OverlayOptions options)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(content);
        var root = window.Content as FrameworkElement
                   ?? throw new InvalidOperationException("窗口缺少可视内容根元素，无法承载浮层。");
        return ShowCore(root, content, options);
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
