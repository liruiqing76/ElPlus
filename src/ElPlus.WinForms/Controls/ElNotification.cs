namespace ElPlus.WinForms;

/// <summary>
/// 全局通知服务，对应 Element Plus 的 <c>ElNotification</c>。
/// 所有实例均经 <see cref="ElWinOverlayManager"/> 创建与定位（宿主窗口右上角、自动堆叠、超时关闭）。
/// </summary>
public static class ElNotification
{
    /// <summary>显示一条通知。</summary>
    /// <param name="owner">宿主上下文（窗体或其内部任意控件）；为 null 时使用当前激活窗体。</param>
    /// <param name="title">通知标题。</param>
    /// <param name="message">通知正文；标题与正文均为空时不显示。</param>
    /// <param name="type">语义类型，默认 <see cref="ElMessageType.Info"/>。</param>
    /// <param name="duration">自动关闭毫秒数，默认 4500；小于等于 0 表示不自动关闭。</param>
    /// <param name="showClose">是否显示关闭按钮，默认 true。</param>
    /// <param name="onClose">关闭后的回调。</param>
    public static ElNotificationHandle Show(
        Control? owner,
        string title,
        string message,
        ElMessageType type = ElMessageType.Info,
        double duration = 4500,
        bool showClose = true,
        Action? onClose = null) =>
        ElWinOverlayManager.ShowNotification(owner, title, message, type, duration, showClose, onClose);

    /// <summary>显示成功通知。</summary>
    public static ElNotificationHandle Success(Control? owner, string title, string message, double duration = 4500, bool showClose = true) =>
        Show(owner, title, message, ElMessageType.Success, duration, showClose);

    /// <summary>显示警告通知。</summary>
    public static ElNotificationHandle Warning(Control? owner, string title, string message, double duration = 4500, bool showClose = true) =>
        Show(owner, title, message, ElMessageType.Warning, duration, showClose);

    /// <summary>显示信息通知。</summary>
    public static ElNotificationHandle Info(Control? owner, string title, string message, double duration = 4500, bool showClose = true) =>
        Show(owner, title, message, ElMessageType.Info, duration, showClose);

    /// <summary>显示错误通知。</summary>
    public static ElNotificationHandle Error(Control? owner, string title, string message, double duration = 4500, bool showClose = true) =>
        Show(owner, title, message, ElMessageType.Error, duration, showClose);

    /// <summary>关闭全部通知；传入宿主控件时只关闭该宿主窗口下的通知。</summary>
    /// <param name="owner">宿主上下文；为 null 关闭全部。</param>
    public static void CloseAll(Control? owner = null)
    {
        var form = owner as Form ?? owner?.FindForm();
        ElWinOverlayManager.CloseNotifications(owner is null ? null : form);
    }
}
