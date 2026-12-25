using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>间距方向，对应 Element Plus <c>el-space</c> 的 <c>direction</c>。</summary>
public enum ElSpaceDirection
{
    /// <summary>水平排列（默认）。</summary>
    Horizontal,

    /// <summary>垂直排列。</summary>
    Vertical,
}

/// <summary>子元素在交叉轴上的对齐方式，对应 Element Plus <c>el-space</c> 的 <c>alignment</c>。</summary>
public enum ElSpaceAlignment
{
    /// <summary>交叉轴居中（默认）。</summary>
    Center,

    /// <summary>交叉轴起始对齐（水平排列时靠上、垂直排列时靠左）。</summary>
    Start,

    /// <summary>交叉轴末端对齐（水平排列时靠下、垂直排列时靠右）。</summary>
    End,

    /// <summary>交叉轴拉伸填满所在行 / 列。</summary>
    Stretch,

    /// <summary>按首行文字基线对齐（仅对 <see cref="TextBlock"/> 子元素生效，其余按末端对齐处理）。</summary>
    Baseline,
}

/// <summary>
/// Element Plus 风格间距容器。用法：<c>&lt;el:ElSpace Wrap="True"&gt; ... &lt;/el:ElSpace&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>direction</c> / <c>size</c> / <c>alignment</c> / <c>wrap</c>：
/// 子元素直接作为 <see cref="Panel.Children"/> 添加（XAML 直接写子元素即可），无需包一层 Item。
/// 间距由 <c>ElSpaceGapSmall / Default / Large</c> 令牌决定（默认 8 / 12 / 16），
/// 尺寸档位走 <see cref="Size"/> 或祖先 <see cref="ElSizeScope.SizeProperty"/>，切换档位时自动重新布局。
/// </para>
/// <para>
/// 这是纯布局面板（<see cref="Panel"/> 派生），不拥有模板与样式，因此登记在守卫测试的 <c>noTemplateControls</c> 白名单中。
/// Element Plus 的 <c>spacer</c> 插槽在 WPF 里用 <c>Grid</c> + <c>ColumnDefinition Width="*"</c> 表达，不单独复刻。
/// </para>
/// </summary>
public class ElSpace : Panel
{
    /// <summary>间距方向，默认 <see cref="ElSpaceDirection.Horizontal"/>。</summary>
    public static readonly DependencyProperty DirectionProperty = DependencyProperty.Register(
        nameof(Direction),
        typeof(ElSpaceDirection),
        typeof(ElSpace),
        new FrameworkPropertyMetadata(ElSpaceDirection.Horizontal, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>交叉轴对齐方式，默认 <see cref="ElSpaceAlignment.Center"/>。</summary>
    public static readonly DependencyProperty AlignmentProperty = DependencyProperty.Register(
        nameof(Alignment),
        typeof(ElSpaceAlignment),
        typeof(ElSpace),
        new FrameworkPropertyMetadata(ElSpaceAlignment.Center, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>水平排列时是否在宽度不足时换行，默认 false。</summary>
    public static readonly DependencyProperty WrapProperty = DependencyProperty.Register(
        nameof(Wrap),
        typeof(bool),
        typeof(ElSpace),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>
    /// 控件尺寸；与 <see cref="ElSizeScope.SizeProperty"/> 是同一个依赖属性（可继承），
    /// 这里附加了 <c>AffectsMeasure</c>，档位变化会让间距重新计算。
    /// </summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElSpace), affectsMeasure: true);

    /// <summary>初始化 <see cref="ElSpace"/>。</summary>
    public ElSpace()
    {
        SnapsToDevicePixels = true;
        UseLayoutRounding = true;
    }

    /// <summary>间距方向，默认 <see cref="ElSpaceDirection.Horizontal"/>。</summary>
    public ElSpaceDirection Direction
    {
        get => (ElSpaceDirection)GetValue(DirectionProperty);
        set => SetValue(DirectionProperty, value);
    }

    /// <summary>交叉轴对齐方式，默认 <see cref="ElSpaceAlignment.Center"/>。</summary>
    public ElSpaceAlignment Alignment
    {
        get => (ElSpaceAlignment)GetValue(AlignmentProperty);
        set => SetValue(AlignmentProperty, value);
    }

    /// <summary>水平排列时是否换行，默认 false；垂直排列下忽略。</summary>
    public bool Wrap
    {
        get => (bool)GetValue(WrapProperty);
        set => SetValue(WrapProperty, value);
    }

    /// <summary>
    /// 控件尺寸（决定间距档位：Small 8 / Default 12 / Large 16）；null 表示继承 <see cref="ElSizeScope"/> 作用域，
    /// 最终回退到 <see cref="ElSize.Default"/>。
    /// </summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        var children = VisibleChildren();
        if (children.Count == 0)
        {
            return default;
        }

        var gap = ResolveGap();
        if (Direction == ElSpaceDirection.Vertical)
        {
            double maxWidth = 0, totalHeight = 0;
            foreach (var child in children)
            {
                child.Measure(new Size(availableSize.Width, double.PositiveInfinity));
                maxWidth = Math.Max(maxWidth, child.DesiredSize.Width);
                totalHeight += child.DesiredSize.Height;
            }

            totalHeight += gap * (children.Count - 1);
            return new Size(maxWidth, totalHeight);
        }

        if (Wrap)
        {
            var maxWidth = availableSize.Width;
            double x = 0, rowHeight = 0, totalHeight = 0, widestRow = 0;
            foreach (var child in children)
            {
                child.Measure(new Size(maxWidth, double.PositiveInfinity));
                var childWidth = child.DesiredSize.Width;
                var childHeight = child.DesiredSize.Height;
                if (x > 0 && x + childWidth > maxWidth)
                {
                    widestRow = Math.Max(widestRow, x - gap);
                    totalHeight += rowHeight + gap;
                    x = 0;
                    rowHeight = 0;
                }

                x += childWidth + gap;
                rowHeight = Math.Max(rowHeight, childHeight);
            }

            widestRow = Math.Max(widestRow, x - gap);
            totalHeight += rowHeight;
            return new Size(double.IsInfinity(maxWidth) ? widestRow : Math.Min(widestRow, maxWidth), totalHeight);
        }

        double width = 0, maxHeight = 0;
        foreach (var child in children)
        {
            child.Measure(new Size(double.PositiveInfinity, availableSize.Height));
            width += child.DesiredSize.Width;
            maxHeight = Math.Max(maxHeight, child.DesiredSize.Height);
        }

        width += gap * (children.Count - 1);
        return new Size(width, maxHeight);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        var children = VisibleChildren();
        if (children.Count == 0)
        {
            return finalSize;
        }

        var gap = ResolveGap();
        var alignment = Alignment;

        if (Direction == ElSpaceDirection.Vertical)
        {
            double y = 0;
            foreach (var child in children)
            {
                var width = child.DesiredSize.Width;
                var x = HorizontalOffset(alignment, width, finalSize.Width);
                if (alignment == ElSpaceAlignment.Stretch)
                {
                    width = double.IsInfinity(finalSize.Width) ? width : Math.Max(width, finalSize.Width);
                }

                var height = child.DesiredSize.Height;
                child.Arrange(new Rect(x, y, width, height));
                y += height + gap;
            }

            return finalSize;
        }

        if (Wrap)
        {
            double x = 0, y = 0;
            var rows = new List<List<UIElement>>();
            var currentRow = new List<UIElement>();
            foreach (var child in children)
            {
                if (x > 0 && x + child.DesiredSize.Width > finalSize.Width)
                {
                    rows.Add(currentRow);
                    currentRow = new List<UIElement>();
                    x = 0;
                }

                currentRow.Add(child);
                x += child.DesiredSize.Width + gap;
            }

            rows.Add(currentRow);

            foreach (var row in rows)
            {
                var rowHeight = row.Max(c => c.DesiredSize.Height);
                x = 0;
                var baseline = row.Max(c => BaselineOf(c));
                foreach (var child in row)
                {
                    var childWidth = child.DesiredSize.Width;
                    var childHeight = child.DesiredSize.Height;
                    var offsetY = VerticalOffset(alignment, childHeight, rowHeight, baseline, child);
                    if (alignment == ElSpaceAlignment.Stretch)
                    {
                        childHeight = rowHeight;
                    }

                    child.Arrange(new Rect(x, y + offsetY, childWidth, childHeight));
                    x += childWidth + gap;
                }

                y += rowHeight + gap;
            }

            return finalSize;
        }

        {
            var rowHeight = finalSize.Height;
            if (double.IsInfinity(rowHeight))
            {
                rowHeight = children.Max(c => c.DesiredSize.Height);
            }

            var baseline = children.Max(BaselineOf);
            double cursor = 0;
            foreach (var child in children)
            {
                var childWidth = child.DesiredSize.Width;
                var childHeight = child.DesiredSize.Height;
                var offsetY = VerticalOffset(alignment, childHeight, rowHeight, baseline, child);
                if (alignment == ElSpaceAlignment.Stretch)
                {
                    childHeight = rowHeight;
                }

                child.Arrange(new Rect(cursor, offsetY, childWidth, childHeight));
                cursor += childWidth + gap;
            }
        }

        return finalSize;
    }

    private List<UIElement> VisibleChildren()
    {
        var list = new List<UIElement>(InternalChildren.Count);
        foreach (UIElement child in InternalChildren)
        {
            if (child.Visibility == Visibility.Visible)
            {
                list.Add(child);
            }
        }

        return list;
    }

    private double ResolveGap()
    {
        var key = ElSizeScope.GetEffectiveSize(this) switch
        {
            ElSize.Small => "ElSpaceGapSmall",
            ElSize.Large => "ElSpaceGapLarge",
            _ => "ElSpaceGapDefault",
        };

        return TryFindResource(key) is double gap ? gap : 12d;
    }

    private static double BaselineOf(UIElement child) =>
        child is TextBlock text ? text.BaselineOffset : child.DesiredSize.Height;

    private static double VerticalOffset(ElSpaceAlignment alignment, double childHeight, double rowHeight, double baseline, UIElement child) =>
        alignment switch
        {
            ElSpaceAlignment.Start or ElSpaceAlignment.Stretch => 0,
            ElSpaceAlignment.End => Math.Max(0, rowHeight - childHeight),
            ElSpaceAlignment.Baseline => child is TextBlock text
                ? Math.Max(0, baseline - text.BaselineOffset)
                : Math.Max(0, baseline - childHeight),
            _ => Math.Max(0, (rowHeight - childHeight) / 2),
        };

    private static double HorizontalOffset(ElSpaceAlignment alignment, double childWidth, double finalWidth) =>
        alignment switch
        {
            ElSpaceAlignment.Start or ElSpaceAlignment.Baseline or ElSpaceAlignment.Stretch => 0,
            ElSpaceAlignment.End => double.IsInfinity(finalWidth) ? 0 : Math.Max(0, finalWidth - childWidth),
            _ => double.IsInfinity(finalWidth) ? 0 : Math.Max(0, (finalWidth - childWidth) / 2),
        };
}
