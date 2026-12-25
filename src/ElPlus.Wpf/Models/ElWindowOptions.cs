using System.Windows;

namespace ElPlus;

/// <summary>
/// <see cref="ElWindowService"/> 创建独立窗口时的配置。未设置的尺寸属性使用 WPF <see cref="Window"/> 的默认值。
/// </summary>
public sealed class ElWindowOptions
{
    /// <summary>窗口标题，默认空字符串。</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>窗口内容（可直接是 UIElement、数据对象或字符串）；传 null 表示空内容。</summary>
    public object? Content { get; set; }

    /// <summary>窗口所有者；非 null 时设置 <see cref="Window.Owner"/>，模态打开时由所有者持有。</summary>
    public Window? Owner { get; set; }

    /// <summary>窗口宽度（DIP）；为 null 时使用 WPF 默认值。</summary>
    public double? Width { get; set; }

    /// <summary>窗口高度（DIP）；为 null 时使用 WPF 默认值。</summary>
    public double? Height { get; set; }

    /// <summary>最小宽度（DIP）；为 null 时不设置。</summary>
    public double? MinWidth { get; set; }

    /// <summary>最小高度（DIP）；为 null 时不设置。</summary>
    public double? MinHeight { get; set; }

    /// <summary>是否在任务栏显示，默认 true。</summary>
    public bool ShowInTaskbar { get; set; } = true;

    /// <summary>窗口尺寸调整模式，默认 <see cref="ResizeMode.CanResize"/>。</summary>
    public ResizeMode ResizeMode { get; set; } = ResizeMode.CanResize;

    /// <summary>窗口首次显示位置，默认 <see cref="WindowStartupLocation.CenterOwner"/>（无 Owner 时由 WPF 回退为手动位置）。</summary>
    public WindowStartupLocation WindowStartupLocation { get; set; } = WindowStartupLocation.CenterOwner;

    /// <summary>是否置顶显示，默认 false。</summary>
    public bool Topmost { get; set; }

    /// <summary>窗口局部主题；非 null 时写入窗口资源字典，作用于整个窗口子树。</summary>
    public ElThemeDefinition? Theme { get; set; }

    /// <summary>窗口局部语言包；非 null 时覆盖全局 <see cref="ElConfig.DefaultLocale"/>。</summary>
    public ElLocale? Locale { get; set; }

    /// <summary>窗口局部尺寸档位；非 null 时沿窗口子树继承。</summary>
    public ElSize? Size { get; set; }
}
