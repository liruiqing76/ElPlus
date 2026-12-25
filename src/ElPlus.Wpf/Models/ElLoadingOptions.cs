using System.Windows;
using System.Windows.Media;

namespace ElPlus;

/// <summary>加载遮罩（<see cref="ElLoading"/>）的配置项。</summary>
public sealed class ElLoadingOptions
{
    /// <summary>加载提示文字，默认 null（只显示旋转图标）。</summary>
    public string? Text { get; set; }

    /// <summary>遮罩背景画刷，默认 null 表示使用令牌 <c>ElBrushBgOverlay</c>（跟随当前主题）。</summary>
    public Brush? Background { get; set; }

    /// <summary>附加类名，默认 null；WPF 无 CSS 类，等价写入遮罩表面 <see cref="FrameworkElement.Tag"/>。</summary>
    public string? CustomClass { get; set; }

    /// <summary>自定义旋转图标几何（通常来自 <see cref="ElPlus.Icons.ElIcons"/>）；默认 null 使用内置加载图标。</summary>
    public Geometry? Spinner { get; set; }

    /// <summary>服务式 <see cref="ElLoading.Show(Window?, string?, ElLoadingOptions?)"/> 显示期间是否锁定窗口滚动（屏蔽鼠标滚轮），默认 true；附加属性用法只锁目标所在滚动容器。</summary>
    public bool LockScroll { get; set; } = true;

    /// <summary>所属窗口；null 时取当前活动窗口，再退回主窗口。</summary>
    public Window? Owner { get; set; }
}
