using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>时间线条目布局面板：纵向堆叠，并在所属 <see cref="ElTimeline"/> 开启倒序时反向排列。</summary>
public class TimelinePanel : Panel
{
    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        var width = 0d;
        var height = 0d;
        foreach (UIElement child in InternalChildren)
        {
            child.Measure(new Size(availableSize.Width, double.PositiveInfinity));
            width = Math.Max(width, child.DesiredSize.Width);
            height += child.DesiredSize.Height;
        }

        return new Size(width, height);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        var reverse = ItemsControl.GetItemsOwner(this) is ElTimeline { Reverse: true };
        var y = 0d;
        if (reverse)
        {
            for (var i = InternalChildren.Count - 1; i >= 0; i--)
            {
                var child = InternalChildren[i];
                child.Arrange(new Rect(0, y, finalSize.Width, child.DesiredSize.Height));
                y += child.DesiredSize.Height;
            }
        }
        else
        {
            foreach (UIElement child in InternalChildren)
            {
                child.Arrange(new Rect(0, y, finalSize.Width, child.DesiredSize.Height));
                y += child.DesiredSize.Height;
            }
        }

        return finalSize;
    }
}
