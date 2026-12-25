using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>布局容器方向，对应 Element Plus <c>el-container</c> 的横向 / 纵向排列。</summary>
public enum ElLayoutDirection
{
    /// <summary>横向排列（默认）。</summary>
    Horizontal,

    /// <summary>纵向排列。</summary>
    Vertical,
}

/// <summary>
/// 24 栅格行容器，对应 Element Plus 的 <c>el-row</c>。用法：
/// <c>&lt;el:ElRow Gutter="12"&gt;&lt;el:ElCol Span="12"&gt;…&lt;/el:ElCol&gt;…&lt;/el:ElRow&gt;</c>。
/// <para>按 24 列等分可用宽度，根据子 <see cref="ElCol"/> 的 <see cref="ElCol.Span"/> / <see cref="ElCol.Offset"/> 自动换行排布；
/// <see cref="Gutter"/> 为列间距（DIP），跨行时同时作为行间距。</para>
/// </summary>
public class ElRow : Panel
{
    /// <summary>列间距（DIP），默认 0。</summary>
    public static readonly DependencyProperty GutterProperty = DependencyProperty.Register(
        nameof(Gutter),
        typeof(double),
        typeof(ElRow),
        new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsArrange));

    /// <summary>列间距（DIP），默认 0。</summary>
    public double Gutter
    {
        get => (double)GetValue(GutterProperty);
        set => SetValue(GutterProperty, value);
    }

    private readonly List<(UIElement Child, int Row, double X, double Width, double Height)> _layout = new();

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        _layout.Clear();
        var gutter = Math.Max(0d, Gutter);
        var finiteWidth = !double.IsInfinity(availableSize.Width);
        var colWidth = finiteWidth ? availableSize.Width / 24d : 0d;
        var y = 0d;
        var used = 0;
        var rowHeight = 0d;
        var row = 0;
        var desiredWidth = 0d;
        var desiredHeight = 0d;

        foreach (UIElement child in InternalChildren)
        {
            var span = child is ElCol col ? Math.Clamp(col.Span, 1, 24) : 24;
            var offset = child is ElCol offsetCol ? Math.Clamp(offsetCol.Offset, 0, 23) : 0;
            if (used > 0 && used + offset + span > 24)
            {
                y += rowHeight + gutter;
                used = 0;
                row++;
                rowHeight = 0d;
            }

            used += offset;
            var width = finiteWidth ? Math.Max(0d, span * colWidth - gutter) : double.PositiveInfinity;
            child.Measure(new Size(width, availableSize.Height));
            var height = child.DesiredSize.Height;
            if (!finiteWidth)
            {
                width = child.DesiredSize.Width;
            }

            var x = finiteWidth ? used * colWidth + gutter / 2d : 0d;
            _layout.Add((child, row, x, width, height));
            used += span;
            rowHeight = Math.Max(rowHeight, height);
            desiredWidth = Math.Max(desiredWidth, x + width);
        }

        desiredHeight = y + rowHeight;
        return new Size(finiteWidth ? availableSize.Width : desiredWidth, desiredHeight);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        var gutter = Math.Max(0d, Gutter);
        var colWidth = finalSize.Width / 24d;
        var rowOffsets = new Dictionary<int, double>();
        var y = 0d;
        var currentRow = -1;
        var rowHeight = 0d;
        foreach (var entry in _layout)
        {
            if (entry.Row != currentRow)
            {
                if (currentRow >= 0)
                {
                    y += rowHeight + gutter;
                }

                currentRow = entry.Row;
                rowHeight = 0d;
                rowOffsets[entry.Row] = y;
            }

            rowHeight = Math.Max(rowHeight, entry.Height);
        }

        foreach (var entry in _layout)
        {
            var x = Math.Max(0d, entry.X - gutter / 2d);
            var width = Math.Max(0d, entry.Width);
            entry.Child.Arrange(new Rect(x, rowOffsets[entry.Row], width, entry.Height));
        }

        return finalSize;
    }
}

/// <summary>
/// 24 栅格列容器，对应 Element Plus 的 <c>el-col</c>。用法：
/// <c>&lt;el:ElCol Span="12" Offset="2"&gt;内容&lt;/el:ElCol&gt;</c>。
/// 派生自 <see cref="Border"/>，保留原生背景 / 边框 / 内边距 / 圆角能力。
/// </summary>
public class ElCol : Border
{
    /// <summary>占据列数（1~24），默认 24。</summary>
    public static readonly DependencyProperty SpanProperty = DependencyProperty.Register(
        nameof(Span),
        typeof(int),
        typeof(ElCol),
        new FrameworkPropertyMetadata(24, FrameworkPropertyMetadataOptions.AffectsParentMeasure | FrameworkPropertyMetadataOptions.AffectsParentArrange));

    /// <summary>左侧偏移列数（0~23），默认 0。</summary>
    public static readonly DependencyProperty OffsetProperty = DependencyProperty.Register(
        nameof(Offset),
        typeof(int),
        typeof(ElCol),
        new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsParentMeasure | FrameworkPropertyMetadataOptions.AffectsParentArrange));

    /// <summary>占据列数（1~24），默认 24。</summary>
    public int Span
    {
        get => (int)GetValue(SpanProperty);
        set => SetValue(SpanProperty, value);
    }

    /// <summary>左侧偏移列数（0~23），默认 0。</summary>
    public int Offset
    {
        get => (int)GetValue(OffsetProperty);
        set => SetValue(OffsetProperty, value);
    }
}

/// <summary>
/// 布局容器，对应 Element Plus 的 <c>el-container</c>。用法：
/// <c>&lt;el:ElContainer&gt;&lt;el:ElHeader&gt;头部&lt;/el:ElHeader&gt;&lt;el:ElMain&gt;主体&lt;/el:ElMain&gt;&lt;/el:ElContainer&gt;</c>。
/// <para>包含 <see cref="ElHeader"/> / <see cref="ElFooter"/> 时自动纵向排列，包含 <see cref="ElAside"/> 时横向排列；
/// 也可通过 <see cref="Direction"/> 显式指定。</para>
/// </summary>
public class ElContainer : Panel
{
    /// <summary>排列方向，默认 <see cref="ElLayoutDirection.Horizontal"/>（含头部 / 尾部子元素时自动纵向）。</summary>
    public static readonly DependencyProperty DirectionProperty = DependencyProperty.Register(
        nameof(Direction),
        typeof(ElLayoutDirection),
        typeof(ElContainer),
        new FrameworkPropertyMetadata(ElLayoutDirection.Horizontal, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsArrange));

    /// <summary>排列方向，默认 <see cref="ElLayoutDirection.Horizontal"/>。</summary>
    public ElLayoutDirection Direction
    {
        get => (ElLayoutDirection)GetValue(DirectionProperty);
        set => SetValue(DirectionProperty, value);
    }

    private bool ResolveVertical()
    {
        if (Direction == ElLayoutDirection.Vertical)
        {
            return true;
        }

        foreach (UIElement child in InternalChildren)
        {
            if (child is ElHeader or ElFooter)
            {
                return true;
            }
        }

        return false;
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        var vertical = ResolveVertical();
        var width = 0d;
        var height = 0d;
        foreach (UIElement child in InternalChildren)
        {
            child.Measure(availableSize);
            if (vertical)
            {
                width = Math.Max(width, child.DesiredSize.Width);
                height += child.DesiredSize.Height;
            }
            else
            {
                width += child.DesiredSize.Width;
                height = Math.Max(height, child.DesiredSize.Height);
            }
        }

        return new Size(
            double.IsInfinity(availableSize.Width) ? width : Math.Max(width, 0d),
            double.IsInfinity(availableSize.Height) ? height : Math.Max(height, 0d));
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        var vertical = ResolveVertical();
        if (vertical)
        {
            var fixedHeight = 0d;
            ElMain? main = null;
            foreach (UIElement child in InternalChildren)
            {
                if (child is ElMain candidate)
                {
                    main = candidate;
                }
                else
                {
                    fixedHeight += child.DesiredSize.Height;
                }
            }

            var y = 0d;
            foreach (UIElement child in InternalChildren)
            {
                var height = child is ElMain
                    ? Math.Max(child.DesiredSize.Height, finalSize.Height - fixedHeight)
                    : child.DesiredSize.Height;
                child.Arrange(new Rect(0, y, finalSize.Width, height));
                y += height;
            }

            return finalSize;
        }

        var fixedWidth = 0d;
        var flexibleCount = 0;
        foreach (UIElement child in InternalChildren)
        {
            if (child is ElAside)
            {
                fixedWidth += child.DesiredSize.Width;
            }
            else
            {
                flexibleCount++;
            }
        }

        var flexibleWidth = flexibleCount > 0 ? Math.Max(0d, finalSize.Width - fixedWidth) / flexibleCount : 0d;
        var x = 0d;
        foreach (UIElement child in InternalChildren)
        {
            var width = child is ElAside ? child.DesiredSize.Width : flexibleWidth;
            child.Arrange(new Rect(x, 0, width, finalSize.Height));
            x += width;
        }

        return finalSize;
    }
}

/// <summary>布局头部，对应 Element Plus 的 <c>el-header</c>；默认高度取 <c>ElLayoutHeaderHeight</c> 令牌。</summary>
public class ElHeader : Border
{
}

/// <summary>布局侧边栏，对应 Element Plus 的 <c>el-aside</c>；默认宽度取 <c>ElLayoutAsideWidth</c> 令牌。</summary>
public class ElAside : Border
{
}

/// <summary>布局主体，对应 Element Plus 的 <c>el-main</c>；默认内边距取 <c>ElLayoutMainPadding</c> 令牌。</summary>
public class ElMain : Border
{
}

/// <summary>布局尾部，对应 Element Plus 的 <c>el-footer</c>；默认高度取 <c>ElLayoutFooterHeight</c> 令牌。</summary>
public class ElFooter : Border
{
}
