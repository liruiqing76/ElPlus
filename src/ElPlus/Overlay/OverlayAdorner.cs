using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// 浮层 Adorner：挂在窗口内容根的 AdornerLayer 上，不创建新的 HWND（规避 WPF Popup 的空域/裁剪/继承问题），
/// 内部两层：下层遮罩 Canvas（模态）、上层浮层面板（每个浮层按计算好的矩形 Arrange）。
/// 根节点不绘制任何像素且无背景，所以非遮罩区域对下层控件保持点击穿透。
/// </summary>
internal sealed class OverlayAdorner : Adorner
{
    private readonly Grid _root = new();
    private readonly OverlayLayerPanel _popupPanel;

    public OverlayAdorner(FrameworkElement adornedElement)
        : base(adornedElement)
    {
        // 留白由 OverlayLayer 按每个浮层的 OverlayOptions.Padding 在测量约束与定位中处理（全屏 / 贴边抽屉需要 0 留白）
        _popupPanel = new OverlayLayerPanel { Padding = 0 };
        _root.Children.Add(MaskCanvas);
        _root.Children.Add(_popupPanel);
        AddVisualChild(_root);
        AddLogicalChild(_root);
    }

    /// <summary>模态遮罩所在画布（位于浮层内容之下）。</summary>
    public Canvas MaskCanvas { get; } = new();

    /// <summary>浮层内容所在面板。</summary>
    public OverlayLayerPanel PopupPanel => _popupPanel;

    /// <summary>设置浮层内容的最终矩形（由定位算法算出）。</summary>
    public static void SetSlotRect(UIElement element, Rect rect) => element.SetValue(OverlayLayerPanel.SlotRectProperty, rect);

    protected override int VisualChildrenCount => 1;

    protected override Visual GetVisualChild(int index) => _root;

    protected override Size MeasureOverride(Size constraint)
    {
        var size = constraint;
        if (double.IsInfinity(size.Width) || double.IsInfinity(size.Height))
        {
            var renderSize = AdornedElement.RenderSize;
            size = new Size(
                double.IsInfinity(size.Width) ? renderSize.Width : size.Width,
                double.IsInfinity(size.Height) ? renderSize.Height : size.Height);
        }

        _root.Measure(size);
        return size;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        _root.Arrange(new Rect(finalSize));
        return finalSize;
    }
}

/// <summary>
/// 浮层面板：只做两件事——用「视口减去内边距」作为约束测量子元素；按定位算法写入的 SlotRect 排列子元素。
/// 最终尺寸与可视大小以 Panel 为准，不修改子元素自身的 Width/Height（避免破坏用户设置的显式宽高）。
/// </summary>
internal sealed class OverlayLayerPanel : Panel
{
    public static readonly DependencyProperty SlotRectProperty = DependencyProperty.RegisterAttached(
        "SlotRect",
        typeof(Rect),
        typeof(OverlayLayerPanel),
        new FrameworkPropertyMetadata(Rect.Empty));

    /// <summary>与目标同宽时写入的测量宽度（DIP）；NaN 表示使用面板默认约束。避免测量约束来回切换导致布局死循环。</summary>
    public static readonly DependencyProperty MeasureWidthProperty = DependencyProperty.RegisterAttached(
        "MeasureWidth",
        typeof(double),
        typeof(OverlayLayerPanel),
        new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>视口四周留白（与定位算法的 padding 保持一致）。</summary>
    public double Padding { get; set; } = 4;

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsInfinity(availableSize.Width) ? 0 : availableSize.Width;
        var height = double.IsInfinity(availableSize.Height) ? 0 : availableSize.Height;
        var constraint = new Size(Math.Max(0, width - 2 * Padding), Math.Max(0, height - 2 * Padding));
        foreach (UIElement child in InternalChildren)
        {
            var measureWidth = (double)child.GetValue(MeasureWidthProperty);
            var childConstraint = double.IsNaN(measureWidth)
                ? constraint
                : new Size(Math.Min(Math.Max(0, measureWidth), constraint.Width), constraint.Height);
            child.Measure(childConstraint);
        }

        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (UIElement child in InternalChildren)
        {
            var rect = (Rect)child.GetValue(SlotRectProperty);
            if (rect.IsEmpty || rect.Width <= 0 || rect.Height <= 0)
            {
                // 首次布局尚未写入矩形时给一个安全兜底位置
                rect = new Rect(
                    0,
                    0,
                    Math.Min(child.DesiredSize.Width, Math.Max(0, finalSize.Width - 2 * Padding)),
                    Math.Min(child.DesiredSize.Height, Math.Max(0, finalSize.Height - 2 * Padding)));
            }

            child.Arrange(rect);
        }

        return finalSize;
    }
}
