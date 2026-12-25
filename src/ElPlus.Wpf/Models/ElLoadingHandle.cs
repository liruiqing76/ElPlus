namespace ElPlus;

/// <summary>加载遮罩（<see cref="ElLoading"/>）的句柄：<see cref="Close"/> 关闭遮罩。</summary>
public sealed class ElLoadingHandle
{
    private readonly Action<ElLoadingHandle> _closeAction;

    internal ElLoadingHandle(Action<ElLoadingHandle> closeAction)
    {
        _closeAction = closeAction;
    }

    /// <summary>加载遮罩是否仍在显示。</summary>
    public bool IsOpen { get; private set; } = true;

    /// <summary>遮罩关闭后触发一次。</summary>
    public event EventHandler? Closed;

    /// <summary>关闭遮罩（幂等）。</summary>
    public void Close() => _closeAction(this);

    internal void MarkClosed()
    {
        if (!IsOpen)
        {
            return;
        }

        IsOpen = false;
        Closed?.Invoke(this, EventArgs.Empty);
    }
}
