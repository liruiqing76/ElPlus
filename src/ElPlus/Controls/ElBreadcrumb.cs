using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// Element Plus 风格面包屑。用法：
/// <c>&lt;el:ElBreadcrumb&gt;&lt;el:ElBreadcrumbItem&gt;首页&lt;/el:ElBreadcrumbItem&gt;&lt;el:ElBreadcrumbItem&gt;列表&lt;/el:ElBreadcrumbItem&gt;&lt;/el:ElBreadcrumb&gt;</c>。
/// <para>
/// 对应 Element Plus <c>el-breadcrumb</c>：全局分隔符（<see cref="Separator"/>）与条目级覆盖、末项隐藏分隔符、
/// 点击条目触发 <see cref="ItemClick"/>（通过 <see cref="ElBreadcrumbItem.To"/> 透传跳转目标）。
/// </para>
/// </summary>
public class ElBreadcrumb : ItemsControl
{
    /// <summary>分隔符文本，默认 “/”。</summary>
    public static readonly DependencyProperty SeparatorProperty = DependencyProperty.Register(
        nameof(Separator), typeof(string), typeof(ElBreadcrumb),
        new FrameworkPropertyMetadata("/", OnSeparatorChanged));

    static ElBreadcrumb()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElBreadcrumb), new FrameworkPropertyMetadata(typeof(ElBreadcrumb)));
    }

    /// <summary>分隔符文本，默认 “/”。</summary>
    public string Separator
    {
        get => (string?)GetValue(SeparatorProperty) ?? "/";
        set => SetValue(SeparatorProperty, value);
    }

    /// <summary>点击面包屑条目时触发。</summary>
    public event EventHandler<ElBreadcrumbItem>? ItemClick;

    /// <inheritdoc />
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        SyncItems();
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseButtonEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Handled || !IsEnabled || e.ChangedButton != MouseButton.Left)
        {
            return;
        }

        var node = e.OriginalSource as DependencyObject;
        while (node is not null)
        {
            if (node is FrameworkElement element && element.Name == "BreadcrumbItem" && element.DataContext is ElBreadcrumbItem item)
            {
                ItemClick?.Invoke(this, item);
                e.Handled = true;
                return;
            }

            if (node is ContentPresenter { DataContext: ElBreadcrumbItem })
            {
                return;
            }

            node = VisualTreeHelper.GetParent(node);
        }
    }

    private void SyncItems()
    {
        var items = Items.OfType<ElBreadcrumbItem>().ToList();
        for (var i = 0; i < items.Count; i++)
        {
            items[i].IsLast = i == items.Count - 1;
            items[i].EffectiveSeparator = items[i].Separator ?? Separator;
        }
    }

    private static void OnSeparatorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElBreadcrumb)d).SyncItems();
}
