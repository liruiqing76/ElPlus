using System.Windows;
using System.Windows.Input;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace ElPlus;

internal sealed class OverlayEntry
{
    public OverlayEntry(FrameworkElement target, FrameworkElement content, OverlayOptions options)
    {
        Target = target;
        Content = content;
        Options = options;
    }

    public FrameworkElement Target { get; }

    public FrameworkElement Content { get; }

    public OverlayOptions Options { get; }

    public OverlayHandle? Handle { get; set; }

    public Rectangle? Mask { get; set; }

    public bool IsOpen { get; set; } = true;

    public bool Finished { get; set; }

    public DispatcherTimer? CloseTimer { get; set; }

    public bool ClosingPending { get; set; }

    public Rect LastRect { get; set; } = Rect.Empty;

    public Size LastSize { get; set; }

    public bool HasMeasured { get; set; }

    public double LastMeasureWidth { get; set; } = double.NaN;

    public double LastMeasureHeight { get; set; }

    /// <summary>启用焦点陷阱时记录打开前的焦点元素，关闭后回还。</summary>
    public IInputElement? PreviousFocus { get; set; }

    /// <summary>焦点陷阱是否已把焦点移入浮层。</summary>
    public bool FocusEntered { get; set; }
}
