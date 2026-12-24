using System.Windows;
using System.Windows.Markup;

namespace ElPlus;

/// <summary>描述列表方向，对应 Element Plus <c>el-descriptions</c> 的 <c>direction</c>。</summary>
public enum ElDescriptionsDirection
{
    /// <summary>标签在左、内容在右（默认）。</summary>
    Horizontal,

    /// <summary>标签在上、内容在下。</summary>
    Vertical,
}

/// <summary>描述列表条目模型，对应 Element Plus <c>el-descriptions-item</c>。</summary>
[ContentProperty(nameof(Content))]
public class ElDescriptionsItem : DependencyObject
{
    /// <summary>标签内容，默认 null。</summary>
    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
        nameof(Label), typeof(object), typeof(ElDescriptionsItem), new FrameworkPropertyMetadata(null));

    /// <summary>内容，默认 null。</summary>
    public static readonly DependencyProperty ContentProperty = DependencyProperty.Register(
        nameof(Content), typeof(object), typeof(ElDescriptionsItem), new FrameworkPropertyMetadata(null));

    /// <summary>占据的列数（至少 1），默认 1。</summary>
    public static readonly DependencyProperty SpanProperty = DependencyProperty.Register(
        nameof(Span), typeof(int), typeof(ElDescriptionsItem), new FrameworkPropertyMetadata(1, OnSpanChanged));

    /// <summary>布局相关属性变化时触发。</summary>
    public event EventHandler? LayoutChanged;

    private static void OnSpanChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElDescriptionsItem)d).LayoutChanged?.Invoke(d, EventArgs.Empty);

    /// <summary>标签内容，默认 null。</summary>
    public object? Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    /// <summary>内容，默认 null。</summary>
    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    /// <summary>占据的列数（至少 1），默认 1。</summary>
    public int Span
    {
        get => (int)GetValue(SpanProperty);
        set => SetValue(SpanProperty, value);
    }
}
