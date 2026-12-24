using System.Collections;
using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>分段控制器排列方向，对应 Element Plus <c>el-segmented</c> 的 <c>direction</c>。</summary>
public enum ElSegmentedDirection
{
    /// <summary>水平排列（默认）。</summary>
    Horizontal,

    /// <summary>垂直排列。</summary>
    Vertical,
}

/// <summary>
/// Element Plus 风格分段控制器。用法：<c>&lt;el:ElSegmented SelectedIndex="0"&gt; ... &lt;/el:ElSegmented&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>options</c> / <c>modelValue</c> / <c>size</c> / <c>block</c> / <c>direction</c> / <c>disabled</c>：
/// 继承 <see cref="ListBox"/>，因此天然支持 <c>ItemsSource</c>、
/// <c>SelectedItem</c> / <c>SelectedIndex</c> / <c>SelectedValue</c> 与 <c>SelectionChanged</c>（对应 <c>change</c> 事件），
/// 也支持键盘方向键切换。子项可以是字符串 / 任意对象（自动生成 <see cref="ElSegmentedItem"/> 容器），
/// 也可以直接写 <c>&lt;el:ElSegmentedItem Content="日报" /&gt;</c> 并用 <c>IsEnabled="False"</c> 表示禁用项。
/// </para>
/// </summary>
public class ElSegmented : ListBox
{
    static ElSegmented()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElSegmented), new FrameworkPropertyMetadata(typeof(ElSegmented)));
    }

    /// <summary>
    /// 控件尺寸（决定最小高度、字号与子项内边距）；与 <see cref="ElSizeScope.SizeProperty"/> 是同一个可继承依赖属性，
    /// 子项 <see cref="ElSegmentedItem"/> 会继承该值。
    /// </summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElSegmented));

    /// <summary>是否撑满可用宽度并让各段等宽，默认 false。</summary>
    public static readonly DependencyProperty BlockProperty = DependencyProperty.Register(
        nameof(Block),
        typeof(bool),
        typeof(ElSegmented),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>排列方向（由 <see cref="ElSegmented"/> 同步到每个 <see cref="ElSegmentedItem"/>，用于切换水平 / 垂直内边距），默认水平。</summary>
    public static readonly DependencyProperty DirectionProperty = DependencyProperty.Register(
        nameof(Direction),
        typeof(ElSegmentedDirection),
        typeof(ElSegmented),
        new FrameworkPropertyMetadata(
            ElSegmentedDirection.Horizontal,
            FrameworkPropertyMetadataOptions.AffectsMeasure,
            OnDirectionChanged));

    /// <summary>选项集合（对应 Element Plus 的 <c>options</c>），默认 null；设置后等价于设置 <see cref="ItemsControl.ItemsSource"/>。</summary>
    public static readonly DependencyProperty OptionsProperty = DependencyProperty.Register(
        nameof(Options),
        typeof(IEnumerable),
        typeof(ElSegmented),
        new FrameworkPropertyMetadata(null, OnOptionsChanged));

    /// <summary>选项对象中表示禁用的属性名，默认 null；读取到 true 时禁用对应分段项。</summary>
    public static readonly DependencyProperty DisabledMemberPathProperty = DependencyProperty.Register(
        nameof(DisabledMemberPath),
        typeof(string),
        typeof(ElSegmented),
        new FrameworkPropertyMetadata(null, OnDisabledMemberPathChanged));

    /// <summary>
    /// 控件尺寸（决定最小高度、字号与子项内边距）；null 表示继承 <see cref="ElSizeScope"/> 作用域，
    /// 最终回退到 <see cref="ElSize.Default"/>。
    /// </summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <summary>是否撑满可用宽度并让各段等宽，默认 false。</summary>
    public bool Block
    {
        get => (bool)GetValue(BlockProperty);
        set => SetValue(BlockProperty, value);
    }

    /// <summary>排列方向，默认 <see cref="ElSegmentedDirection.Horizontal"/>。</summary>
    public ElSegmentedDirection Direction
    {
        get => (ElSegmentedDirection)GetValue(DirectionProperty);
        set => SetValue(DirectionProperty, value);
    }

    /// <summary>选项集合（对应 Element Plus 的 <c>options</c>），默认 null；设置后同步到 <see cref="ItemsControl.ItemsSource"/>。</summary>
    public IEnumerable? Options
    {
        get => (IEnumerable?)GetValue(OptionsProperty);
        set => SetValue(OptionsProperty, value);
    }

    /// <summary>选项对象中表示禁用的属性名，默认 null；读取到 true 时禁用对应分段项。</summary>
    public string? DisabledMemberPath
    {
        get => (string?)GetValue(DisabledMemberPathProperty);
        set => SetValue(DisabledMemberPathProperty, value);
    }

    /// <inheritdoc />
    protected override DependencyObject GetContainerForItemOverride() => new ElSegmentedItem();

    /// <inheritdoc />
    protected override bool IsItemItsOwnContainerOverride(object item) => item is ElSegmentedItem;

    /// <inheritdoc />
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is ElSegmentedItem container)
        {
            container.Direction = Direction;
            if (item is not ElSegmentedItem)
            {
                if (!string.IsNullOrEmpty(DisabledMemberPath))
                {
                    var value = item.GetType().GetProperty(DisabledMemberPath!)?.GetValue(item);
                    container.IsEnabled = value is not true;
                }
                else
                {
                    container.IsEnabled = true;
                }
            }
        }
    }

    private static void OnOptionsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElSegmented)d).ItemsSource = e.NewValue as IEnumerable;

    private static void OnDisabledMemberPathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var segmented = (ElSegmented)d;
        foreach (var item in segmented.Items)
        {
            if (segmented.ItemContainerGenerator.ContainerFromItem(item) is ElSegmentedItem container &&
                item is not ElSegmentedItem)
            {
                if (string.IsNullOrEmpty(segmented.DisabledMemberPath))
                {
                    container.IsEnabled = true;
                }
                else
                {
                    var value = item.GetType().GetProperty(segmented.DisabledMemberPath!)?.GetValue(item);
                    container.IsEnabled = value is not true;
                }
            }
        }
    }

    private static void OnDirectionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var segmented = (ElSegmented)d;
        var direction = (ElSegmentedDirection)e.NewValue;
        foreach (var item in segmented.Items)
        {
            if (item is ElSegmentedItem own)
            {
                own.Direction = direction;
            }
            else if (segmented.ItemContainerGenerator.ContainerFromItem(item) is ElSegmentedItem container)
            {
                container.Direction = direction;
            }
        }
    }
}
