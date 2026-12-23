using System.Windows;

namespace ElPlus;

/// <summary>通知（<see cref="ElNotification"/>）的显示位置。</summary>
public enum ElNotificationPosition
{
    /// <summary>右上角（默认）。</summary>
    TopRight,

    /// <summary>左上角。</summary>
    TopLeft,

    /// <summary>右下角。</summary>
    BottomRight,

    /// <summary>左下角。</summary>
    BottomLeft,
}

/// <summary>全局通知（<see cref="ElNotification"/>）的配置项。</summary>
public sealed class ElNotificationOptions
{
    /// <summary>通知标题，默认 null（不显示标题）。</summary>
    public string? Title { get; set; }

    /// <summary>通知正文，默认空字符串。</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>通知类型（决定图标与配色），默认 <see cref="ElMessageType.Info"/>。</summary>
    public ElMessageType Type { get; set; } = ElMessageType.Info;

    /// <summary>显示位置，默认 <see cref="ElNotificationPosition.TopRight"/>。</summary>
    public ElNotificationPosition Position { get; set; } = ElNotificationPosition.TopRight;

    /// <summary>自动关闭时长（毫秒），默认 4500；小于等于 0 表示不自动关闭。</summary>
    public double Duration { get; set; } = 4500;

    /// <summary>是否显示手动关闭按钮，默认 true。</summary>
    public bool ShowClose { get; set; } = true;

    /// <summary>所属窗口；null 时取当前活动窗口，再退回主窗口。</summary>
    public Window? Owner { get; set; }
}
