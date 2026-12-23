using System.Windows;

namespace ElPlus;

/// <summary>
/// 浮层句柄：<see cref="Close"/> 或 <see cref="Dispose"/> 关闭浮层；<see cref="Closed"/> 在关闭后触发（外部点击、Esc、目标卸载等都会触发）。
/// </summary>
public sealed class OverlayHandle : IDisposable
{
    private readonly OverlayEntry _entry;
    private readonly OverlayLayer _layer;
    private OverlayPlacement _resolvedPlacement;
    private double _arrowOffset;

    internal OverlayHandle(OverlayEntry entry, OverlayLayer layer)
    {
        _entry = entry;
        _layer = layer;
        _resolvedPlacement = entry.Options.Placement;
    }

    /// <summary>浮层当前是否处于打开状态（关闭动画进行中即为 false）。</summary>
    public bool IsOpen => _entry.IsOpen;

    /// <summary>浮层承载的元素。</summary>
    public FrameworkElement Content => _entry.Content;

    /// <summary>生效的配置副本。</summary>
    public OverlayOptions Options => _entry.Options;

    /// <summary>实际生效的方位（翻转后可能不同于 <see cref="OverlayOptions.Placement"/>）。</summary>
    public OverlayPlacement ResolvedPlacement => _resolvedPlacement;

    /// <summary>箭头沿交叉轴相对浮层中心的偏移（DIP），正值向右 / 向下。</summary>
    public double ArrowOffset => _arrowOffset;

    /// <summary>浮层关闭后触发一次（配置了关闭动画时在动画完成后触发）。</summary>
    public event EventHandler? Closed;

    /// <summary>实际方位或箭头偏移变化时触发（定位翻转、窗口缩放等）。</summary>
    public event EventHandler? PlacementChanged;

    /// <summary>关闭浮层（幂等，立即关闭，不询问 <see cref="OverlayOptions.BeforeClose"/>）。</summary>
    public void Close() => _layer.CloseEntry(_entry);

    /// <inheritdoc />
    public void Dispose() => Close();

    internal void RaiseClosed() => Closed?.Invoke(this, EventArgs.Empty);

    internal void UpdatePlacement(OverlayPlacement placement, double arrowOffset)
    {
        if (_resolvedPlacement == placement && Math.Abs(_arrowOffset - arrowOffset) < 0.01)
        {
            return;
        }

        _resolvedPlacement = placement;
        _arrowOffset = arrowOffset;
        PlacementChanged?.Invoke(this, EventArgs.Empty);
    }
}
