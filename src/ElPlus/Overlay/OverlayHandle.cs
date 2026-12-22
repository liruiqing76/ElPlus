using System.Windows;

namespace ElPlus;

/// <summary>
/// 浮层句柄：<see cref="Close"/> 或 <see cref="Dispose"/> 关闭浮层；<see cref="Closed"/> 在关闭后触发（外部点击、Esc、目标卸载等都会触发）。
/// </summary>
public sealed class OverlayHandle : IDisposable
{
    private readonly OverlayEntry _entry;
    private readonly OverlayLayer _layer;

    internal OverlayHandle(OverlayEntry entry, OverlayLayer layer)
    {
        _entry = entry;
        _layer = layer;
    }

    /// <summary>浮层当前是否处于打开状态。</summary>
    public bool IsOpen => _entry.IsOpen;

    /// <summary>浮层承载的元素。</summary>
    public FrameworkElement Content => _entry.Content;

    /// <summary>生效的配置副本。</summary>
    public OverlayOptions Options => _entry.Options;

    /// <summary>浮层关闭后触发一次。</summary>
    public event EventHandler? Closed;

    /// <summary>关闭浮层（幂等）。</summary>
    public void Close() => _layer.CloseEntry(_entry);

    /// <inheritdoc />
    public void Dispose() => Close();

    internal void RaiseClosed() => Closed?.Invoke(this, EventArgs.Empty);
}
