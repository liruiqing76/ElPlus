using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>
/// 按钮组，对应 Element Plus 的 <c>el-button-group</c>。
/// 用法：<c>&lt;el:ElButtonGroup&gt;&lt;el:ElButton Content="上一步" /&gt;&lt;el:ElButton Content="下一步" /&gt;&lt;/el:ElButtonGroup&gt;</c>。
/// <para>
/// 纯布局面板（<see cref="Panel"/> 派生）：按 <see cref="Direction"/> 紧密排布子按钮，子按钮通过继承的
/// <see cref="ElSizeScope.SizeProperty"/> 自动获得尺寸档位；不拥有模板与样式（登记在守卫测试白名单）。
/// </para>
/// </summary>
public class ElButtonGroup : Panel
{
    /// <summary>子按钮排布方向，默认 <see cref="ElGroupDirection.Horizontal"/>。</summary>
    public static readonly DependencyProperty DirectionProperty = DependencyProperty.Register(
        nameof(Direction),
        typeof(ElGroupDirection),
        typeof(ElButtonGroup),
        new FrameworkPropertyMetadata(ElGroupDirection.Horizontal, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElButtonGroup), true);

    /// <summary>子按钮排布方向，默认 <see cref="ElGroupDirection.Horizontal"/>。</summary>
    public ElGroupDirection Direction
    {
        get => (ElGroupDirection)GetValue(DirectionProperty);
        set => SetValue(DirectionProperty, value);
    }

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域。</summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        var horizontal = Direction == ElGroupDirection.Horizontal;
        var width = 0d;
        var height = 0d;
        foreach (UIElement child in InternalChildren)
        {
            if (child is null)
            {
                continue;
            }

            child.Measure(availableSize);
            if (horizontal)
            {
                width += child.DesiredSize.Width;
                height = Math.Max(height, child.DesiredSize.Height);
            }
            else
            {
                width = Math.Max(width, child.DesiredSize.Width);
                height += child.DesiredSize.Height;
            }
        }

        return new Size(width, height);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        var horizontal = Direction == ElGroupDirection.Horizontal;
        var offset = 0d;
        foreach (UIElement child in InternalChildren)
        {
            if (child is null)
            {
                continue;
            }

            if (horizontal)
            {
                var width = child.DesiredSize.Width;
                child.Arrange(new Rect(offset, 0, width, finalSize.Height));
                offset += width;
            }
            else
            {
                var height = child.DesiredSize.Height;
                child.Arrange(new Rect(0, offset, finalSize.Width, height));
                offset += height;
            }
        }

        return finalSize;
    }
}
