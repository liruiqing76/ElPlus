using System.Windows;
using System.Windows.Shapes;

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

    public Rect LastRect { get; set; } = Rect.Empty;

    public Size LastSize { get; set; }

    public bool HasMeasured { get; set; }

    public double LastMeasureWidth { get; set; } = double.NaN;

    public double LastMeasureHeight { get; set; }
}
