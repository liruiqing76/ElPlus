using System.Windows;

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

    /// <summary>所属窗口；null 时取当前活动窗口，再退回主窗口。多窗口场景可显式指定。</summary>
    public Window? Owner { get; set; }
}
