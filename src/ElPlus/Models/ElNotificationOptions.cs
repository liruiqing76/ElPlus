using System.Windows;
using System.Windows.Media;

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

    /// <summary>通知距视口边缘的偏移（DIP）；默认 null 使用令牌 <c>ElNotificationOffset</c>（16）。同一宿主以第一条通知的偏移为准。</summary>
    public double? Offset { get; set; }

    /// <summary>自定义图标几何（通常来自 <see cref="ElPlus.Icons.ElIcons"/>）；默认 null 使用类型内置图标。</summary>
    public Geometry? Icon { get; set; }

    /// <summary>附加类名，默认 null；WPF 无 CSS 类，等价写入通知项 <see cref="FrameworkElement.Tag"/>。</summary>
    public string? CustomClass { get; set; }

    /// <summary>点击通知项时触发，默认 null；触发后通知不会自动关闭。</summary>
    public Action<ElNotificationHandle>? OnClick { get; set; }

    /// <summary>通知关闭后的回调（手动关闭、自动超时、<see cref="ElNotification.CloseAll"/> 都会触发），默认 null。</summary>
    public Action<ElNotificationHandle>? OnClose { get; set; }

    /// <summary>所属窗口；null 时取当前活动窗口，再退回主窗口。</summary>
    public Window? Owner { get; set; }
}
