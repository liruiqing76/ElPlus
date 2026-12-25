namespace ElPlus;

/// <summary>单条通知的句柄：可手动关闭，关闭后 <see cref="Closed"/> 触发一次。</summary>
public sealed class ElNotificationHandle
{
    private readonly Action<ElNotificationHandle> _closeAction;

    internal ElNotificationHandle(string? title, string message, Action<ElNotificationHandle> closeAction)
    {
        Title = title;
        Message = message;
        _closeAction = closeAction;
    }

    /// <summary>通知标题。</summary>
    public string? Title { get; }

    /// <summary>通知正文。</summary>
    public string Message { get; }

    /// <summary>该条通知是否仍在显示。</summary>
    public bool IsOpen { get; private set; } = true;

    /// <summary>通知关闭后触发一次。</summary>
    public event EventHandler? Closed;

    /// <summary>手动关闭该条通知（幂等）。</summary>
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
