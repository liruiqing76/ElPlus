namespace ElPlus;

/// <summary>单条全局消息的句柄：可手动关闭，关闭后 <see cref="Closed"/> 触发一次。</summary>
public sealed class ElMessageHandle
{
    private readonly Action<ElMessageHandle> _closeAction;

    internal ElMessageHandle(string text, Action<ElMessageHandle> closeAction)
    {
        Text = text;
        _closeAction = closeAction;
    }

    /// <summary>消息文本。</summary>
    public string Text { get; }

    /// <summary>该条消息是否仍在显示。</summary>
    public bool IsOpen { get; private set; } = true;

    /// <summary>消息关闭后触发一次（手动关闭、自动超时或 <see cref="ElMessage.CloseAll"/> 都会触发）。</summary>
    public event EventHandler? Closed;

    /// <summary>手动关闭该条消息（幂等）。</summary>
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
