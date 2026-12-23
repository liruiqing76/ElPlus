using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ElPlus;

/// <summary>
/// Element Plus 风格折叠面板。用法：
/// <c>&lt;el:ElCollapse&gt;&lt;el:ElCollapseItem Header="标题" Name="1"&gt;内容&lt;/el:ElCollapseItem&gt;&lt;/el:ElCollapse&gt;</c>。
/// <para>
/// 对应 Element Plus <c>el-collapse</c>：支持多开与手风琴（<see cref="Accordion"/>）、禁用条目、
/// 展开集合（<see cref="ExpandedNames"/>）与 <see cref="ExpandedChanged"/> 事件。
/// </para>
/// </summary>
public class ElCollapse : ItemsControl
{
    /// <summary>是否手风琴模式（同时只展开一项），默认 false。</summary>
    public static readonly DependencyProperty AccordionProperty = DependencyProperty.Register(
        nameof(Accordion), typeof(bool), typeof(ElCollapse), new FrameworkPropertyMetadata(false));

    private static readonly DependencyPropertyKey ExpandedNamesPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ExpandedNames), typeof(IReadOnlyList<string>), typeof(ElCollapse),
        new FrameworkPropertyMetadata(Array.Empty<string>()));

    /// <summary>当前展开的条目名称集合（只读）。</summary>
    public static readonly DependencyProperty ExpandedNamesProperty = ExpandedNamesPropertyKey.DependencyProperty;

    /// <summary>初始化折叠面板并监听加载事件。</summary>
    public ElCollapse()
    {
        Loaded += (_, _) => SyncExpandedNames();
    }

    /// <summary>是否手风琴模式，默认 false。</summary>
    public bool Accordion
    {
        get => (bool)GetValue(AccordionProperty);
        set => SetValue(AccordionProperty, value);
    }

    /// <summary>当前展开的条目名称集合（只读）。</summary>
    public IReadOnlyList<string> ExpandedNames =>
        (IReadOnlyList<string>?)GetValue(ExpandedNamesProperty) ?? Array.Empty<string>();

    /// <summary>条目展开状态变化时触发。</summary>
    public event EventHandler<ElCollapseExpandedEventArgs>? ExpandedChanged;

    /// <summary>切换指定条目的展开状态。</summary>
    /// <param name="item">要切换的条目。</param>
    public void ToggleItem(ElCollapseItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.IsDisabled)
        {
            return;
        }

        if (item.IsExpanded)
        {
            item.IsExpanded = false;
        }
        else
        {
            if (Accordion)
            {
                foreach (var other in Items.OfType<ElCollapseItem>())
                {
                    if (!ReferenceEquals(other, item))
                    {
                        other.IsExpanded = false;
                    }
                }
            }

            item.IsExpanded = true;
        }

        SyncExpandedNames();
        ExpandedChanged?.Invoke(this, new ElCollapseExpandedEventArgs(item, item.IsExpanded));
    }

    /// <summary>展开指定名称的条目（手风琴模式下会先折叠其它条目）。</summary>
    /// <param name="name">条目名称。</param>
    /// <returns>是否找到并展开。</returns>
    public bool Expand(string name)
    {
        var item = Items.OfType<ElCollapseItem>().FirstOrDefault(i => string.Equals(i.Name, name, StringComparison.Ordinal));
        if (item is null || item.IsDisabled)
        {
            return false;
        }

        if (!item.IsExpanded)
        {
            ToggleItem(item);
        }

        return true;
    }

    /// <summary>折叠指定名称的条目。</summary>
    /// <param name="name">条目名称。</param>
    /// <returns>是否找到并折叠。</returns>
    public bool Collapse(string name)
    {
        var item = Items.OfType<ElCollapseItem>().FirstOrDefault(i => string.Equals(i.Name, name, StringComparison.Ordinal));
        if (item is null || !item.IsExpanded)
        {
            return false;
        }

        ToggleItem(item);
        return true;
    }

    /// <inheritdoc />
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        SyncExpandedNames();
    }

    /// <inheritdoc />
    protected override void OnPreviewMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonUp(e);
        if (e.Handled || !IsEnabled)
        {
            return;
        }

        var item = FindItemFromHeader(e.OriginalSource as DependencyObject);
        if (item is null || item.IsDisabled)
        {
            return;
        }

        ToggleItem(item);
        e.Handled = true;
    }

    private void SyncExpandedNames()
    {
        var names = new List<string>();
        var index = 0;
        foreach (var item in Items.OfType<ElCollapseItem>())
        {
            if (item.IsExpanded)
            {
                names.Add(item.Name ?? index.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }

            index++;
        }

        SetValue(ExpandedNamesPropertyKey, names);
    }

    private static ElCollapseItem? FindItemFromHeader(DependencyObject? source)
    {
        var node = source;
        while (node is not null)
        {
            if (node is FrameworkElement element)
            {
                if (string.Equals(element.Name, "CollapseHeader", StringComparison.Ordinal))
                {
                    return element.DataContext as ElCollapseItem;
                }

                if (element is ContentPresenter && element.DataContext is ElCollapseItem)
                {
                    return null;
                }
            }

            node = System.Windows.Media.VisualTreeHelper.GetParent(node);
        }

        return null;
    }
}
