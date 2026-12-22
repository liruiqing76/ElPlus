using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>
/// 分段控制器的子项（<see cref="ElSegmented"/> 的默认容器）。用法：
/// <c>&lt;el:ElSegmentedItem Content="日报" /&gt;</c>，禁用项加 <c>IsEnabled="False"</c>。
/// <para>
/// 对应 Element Plus <c>el-segmented</c> 的单个 option：选中时填充主色 + 白字，悬停显示主色文字与浅底色，
/// 禁用时文字变占位色。<see cref="ElSegmented.Size"/> 通过 <see cref="ElSizeScope"/> 继承到子项，
/// <see cref="Direction"/> 由 <see cref="ElSegmented"/> 在准备容器时同步，子项无需重复设置。
/// </para>
/// </summary>
public class ElSegmentedItem : ListBoxItem
{
    static ElSegmentedItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElSegmentedItem), new FrameworkPropertyMetadata(typeof(ElSegmentedItem)));
    }

    /// <summary>控件尺寸（继承自 <see cref="ElSegmented"/>，决定字号与内边距）。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElSegmentedItem));

    /// <summary>排列方向（由 <see cref="ElSegmented"/> 同步，垂直时改用竖向内边距）。</summary>
    public static readonly DependencyProperty DirectionProperty = DependencyProperty.Register(
        nameof(Direction),
        typeof(ElSegmentedDirection),
        typeof(ElSegmentedItem),
        new FrameworkPropertyMetadata(ElSegmentedDirection.Horizontal, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>控件尺寸；null 表示继承祖先作用域。</summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <summary>排列方向，默认 <see cref="ElSegmentedDirection.Horizontal"/>。</summary>
    public ElSegmentedDirection Direction
    {
        get => (ElSegmentedDirection)GetValue(DirectionProperty);
        set => SetValue(DirectionProperty, value);
    }
}
