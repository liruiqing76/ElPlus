namespace ElPlus;

/// <summary>Windows 系统通知图标类型。</summary>
public enum ElSystemNotificationIcon
{
    /// <summary>不显示图标。</summary>
    None,

    /// <summary>信息图标。</summary>
    Information,

    /// <summary>警告图标。</summary>
    Warning,

    /// <summary>错误图标。</summary>
    Error,
}

/// <summary>
/// <see cref="ElSystemNotification"/> 的系统通知配置。
/// </summary>
public sealed class ElSystemNotificationOptions
{
    /// <summary>默认通知显示时长（5 秒）。</summary>
    public static TimeSpan DefaultTimeout { get; } = TimeSpan.FromSeconds(5);

    /// <summary>通知标题，默认空字符串。</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>通知正文，不能为空。</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>通知图标，默认 <see cref="ElSystemNotificationIcon.Information"/>。</summary>
    public ElSystemNotificationIcon Icon { get; set; } = ElSystemNotificationIcon.Information;

    /// <summary>显示时长；默认 <see cref="DefaultTimeout"/>，实际取值会被限制在 1 秒到 30 秒之间。</summary>
    public TimeSpan Timeout { get; set; } = DefaultTimeout;

    /// <summary>托盘图标悬停显示的应用名，默认 <c>"ElPlus"</c>；空白时回落默认值，超过 63 个字符会被截断。</summary>
    public string ApplicationName { get; set; } = "ElPlus";

    /// <summary>托盘图标，默认 null（使用 <see cref="System.Drawing.SystemIcons.Application"/>）；调用方保留所有权，库不会释放传入的图标实例。</summary>
    public System.Drawing.Icon? TrayIcon { get; set; }
}
