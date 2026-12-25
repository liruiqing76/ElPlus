using System.Windows;
using System.Windows.Media;

namespace ElPlus;

/// <summary>全局消息（<see cref="ElMessage"/>）的配置项。</summary>
public sealed class ElMessageOptions
{
    /// <summary>消息文本，默认空字符串。</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>消息类型（决定图标与配色），默认 <see cref="ElMessageType.Info"/>。</summary>
    public ElMessageType Type { get; set; } = ElMessageType.Info;

    /// <summary>自动关闭时长（毫秒），默认 3000；小于等于 0 表示不自动关闭。</summary>
    public double Duration { get; set; } = 3000;

    /// <summary>是否显示手动关闭按钮，默认 false。</summary>
    public bool ShowClose { get; set; }

    /// <summary>
    /// 是否合并相同内容与类型的消息（对应 Element Plus 的 <c>grouping</c>），默认 false；
    /// 为 true 时重复消息只保留一条并在尾部显示计数（如 <c>×2</c>）。
    /// </summary>
    public bool Grouping { get; set; }

    /// <summary>消息距视口顶部的偏移（DIP）；默认 null 使用令牌 <c>ElMessageOffset</c>（16）。同一宿主以第一条消息的偏移为准。</summary>
    public double? Offset { get; set; }

    /// <summary>是否为朴素样式（透明背景，仅保留类型色文字与边框），默认 false。</summary>
    public bool Plain { get; set; }

    /// <summary>自定义图标几何（通常来自 <see cref="ElPlus.Icons.ElIcons"/>）；默认 null 使用类型内置图标。</summary>
    public Geometry? Icon { get; set; }

    /// <summary>附加类名，默认 null；WPF 无 CSS 类，等价写入消息项 <see cref="FrameworkElement.Tag"/>。</summary>
    public string? CustomClass { get; set; }

    /// <summary>点击消息项时触发，默认 null；触发后消息不会自动关闭。</summary>
    public Action<ElMessageHandle>? OnClick { get; set; }

    /// <summary>消息关闭后的回调（手动关闭、自动超时、<see cref="ElMessage.CloseAll"/> 都会触发），默认 null。</summary>
    public Action<ElMessageHandle>? OnClose { get; set; }

    /// <summary>所属窗口；null 时取当前活动窗口，再退回主窗口。多窗口场景可显式指定。</summary>
    public Window? Owner { get; set; }
}
