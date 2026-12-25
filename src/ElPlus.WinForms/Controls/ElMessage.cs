namespace ElPlus.WinForms;

/// <summary>
/// 全局轻提示服务，对应 Element Plus 的 <c>ElMessage</c>。
/// 所有实例均经 <see cref="ElWinOverlayManager"/> 创建与定位（宿主窗口顶部居中、自动堆叠、超时关闭）。
/// </summary>
public static class ElMessage
{
    /// <summary>显示一条轻提示。</summary>
    /// <param name="owner">宿主上下文（窗体或其内部任意控件）；为 null 时使用当前激活窗体。</param>
    /// <param name="text">提示文本；为空时不显示。</param>
    /// <param name="type">语义类型，默认 <see cref="ElMessageType.Info"/>。</param>
    /// <param name="duration">自动关闭毫秒数，默认 3000；小于等于 0 表示不自动关闭。</param>
    /// <param name="showClose">是否显示关闭按钮，默认 false。</param>
    /// <param name="onClose">关闭后的回调（超时 / 点击关闭 / 句柄关闭 / CloseAll 均会触发）。</param>
    public static ElMessageHandle Show(
        Control? owner,
        string text,
        ElMessageType type = ElMessageType.Info,
        double duration = 3000,
        bool showClose = false,
        Action? onClose = null) =>
        ElWinOverlayManager.ShowMessage(owner, text, type, duration, showClose, onClose);

    /// <summary>显示成功提示。</summary>
    public static ElMessageHandle Success(Control? owner, string text, double duration = 3000, bool showClose = false) =>
        Show(owner, text, ElMessageType.Success, duration, showClose);

    /// <summary>显示警告提示。</summary>
    public static ElMessageHandle Warning(Control? owner, string text, double duration = 3000, bool showClose = false) =>
        Show(owner, text, ElMessageType.Warning, duration, showClose);

    /// <summary>显示信息提示。</summary>
    public static ElMessageHandle Info(Control? owner, string text, double duration = 3000, bool showClose = false) =>
        Show(owner, text, ElMessageType.Info, duration, showClose);

    /// <summary>显示错误提示。</summary>
    public static ElMessageHandle Error(Control? owner, string text, double duration = 3000, bool showClose = false) =>
        Show(owner, text, ElMessageType.Error, duration, showClose);

    /// <summary>关闭全部轻提示；传入宿主控件时只关闭该宿主窗口下的提示。</summary>
    /// <param name="owner">宿主上下文；为 null 关闭全部。</param>
    public static void CloseAll(Control? owner = null)
    {
        var form = owner as Form ?? owner?.FindForm();
        ElWinOverlayManager.CloseMessages(owner is null ? null : form);
    }
}
