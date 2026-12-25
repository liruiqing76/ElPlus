namespace ElPlus.WinForms;

/// <summary>
/// WinForms 抽屉入口，对应 Element Plus 的 <c>el-drawer</c>。
/// 不直接创建窗体，统一经 <see cref="ElWinOverlayManager"/> 创建与展示。
/// </summary>
public static class ElDrawer
{
    /// <summary>抽屉展开后触发，对齐 WPF ElDrawer.Opened。</summary>
    public static event EventHandler? Opened;

    /// <summary>抽屉关闭后触发，对齐 WPF ElDrawer.Closed。</summary>
    public static event EventHandler? Closed;

    /// <summary>当前是否存在已展开的抽屉，对齐 WPF ElDrawer.IsOpen 的只读语义。</summary>
    [System.ComponentModel.Browsable(false)]
    public static bool IsOpen => ElWinOverlayManager.ActiveDrawerCount > 0;

    /// <summary>显示模态抽屉。</summary>
    /// <param name="owner">父窗口，不能为 null。</param>
    /// <param name="options">抽屉配置，不能为 null。</param>
    /// <returns>确认返回 true，关闭 / Esc / 取消返回 false。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="owner"/> 或 <paramref name="options"/> 为 null。</exception>
    public static bool ShowDialog(Form owner, ElDrawerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        // 把门面级静态事件链到 options 回调上，结束后恢复，避免污染调用方的 options。
        var previousOpened = options.Opened;
        var previousClosed = options.Closed;
        options.Opened = () =>
        {
            previousOpened?.Invoke();
            Opened?.Invoke(null, EventArgs.Empty);
        };
        options.Closed = () =>
        {
            previousClosed?.Invoke();
            Closed?.Invoke(null, EventArgs.Empty);
        };

        try
        {
            return ElWinOverlayManager.ShowDrawer(owner, options);
        }
        finally
        {
            options.Opened = previousOpened;
            options.Closed = previousClosed;
        }
    }

    /// <summary>关闭最上层抽屉。</summary>
    /// <param name="result">关闭结果，默认 false。</param>
    /// <returns>存在可关闭的抽屉返回 true。</returns>
    public static bool Close(bool result = false) => ElWinOverlayManager.CloseTopDrawer(result);

    /// <summary>异步关闭最上层抽屉，对齐 WPF ElDrawer.CloseAsync。</summary>
    /// <returns>存在可关闭的抽屉返回 true，否则 false。</returns>
    public static Task<bool> CloseAsync() => Task.FromResult(Close());
}
