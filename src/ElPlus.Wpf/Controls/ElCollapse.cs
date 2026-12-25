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
        nameof(Accordion), typeof(bool), typeof(ElCollapse), new FrameworkPropertyMetadata(false, OnAccordionChanged));

    /// <summary>展开图标位置，默认 <see cref="ElCollapseIconPosition.Left"/>。</summary>
    public static readonly DependencyProperty ExpandIconPositionProperty = DependencyProperty.Register(
        nameof(ExpandIconPosition), typeof(ElCollapseIconPosition), typeof(ElCollapse),
        new FrameworkPropertyMetadata(ElCollapseIconPosition.Left));

    /// <summary>折叠 / 展开前的拦截委托，返回 false 取消本次切换；默认 null。</summary>
    public static readonly DependencyProperty BeforeCollapseProperty = DependencyProperty.Register(
        nameof(BeforeCollapse), typeof(Func<ElCollapseItem, bool>), typeof(ElCollapse),
        new FrameworkPropertyMetadata(null));

    /// <summary>条目标题模板（DataContext 为 <see cref="ElCollapseItem"/>），默认 null。</summary>
    public static readonly DependencyProperty HeaderTemplateProperty = DependencyProperty.Register(
        nameof(HeaderTemplate), typeof(DataTemplate), typeof(ElCollapse),
        new FrameworkPropertyMetadata(null, OnTemplateChanged));

    /// <summary>展开图标模板（DataContext 为 <see cref="ElCollapseItem"/>），默认 null（显示内置箭头）。</summary>
    public static readonly DependencyProperty IconTemplateProperty = DependencyProperty.Register(
        nameof(IconTemplate), typeof(DataTemplate), typeof(ElCollapse),
        new FrameworkPropertyMetadata(null, OnTemplateChanged));

    private static readonly DependencyPropertyKey HasIconTemplatePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasIconTemplate), typeof(bool), typeof(ElCollapse), new FrameworkPropertyMetadata(false));

    private bool _syncingExpandedNames;
    private bool _handlingItemChange;
    private readonly HashSet<ElCollapseItem> _observedItems = new();

    private static void OnAccordionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var collapse = (ElCollapse)d;
        if (!collapse.Accordion)
        {
            return;
        }

        var first = true;
        collapse._handlingItemChange = true;
        try
        {
            foreach (var item in collapse.Items.OfType<ElCollapseItem>())
            {
                if (!item.IsExpanded)
                {
                    continue;
                }

                if (first)
                {
                    first = false;
                }
                else
                {
                    item.IsExpanded = false;
                }
            }
        }
        finally
        {
            collapse._handlingItemChange = false;
        }

        collapse.SyncExpandedNames();
    }

    private void OnItemIsExpandedChanged(object? sender, EventArgs e)
    {
        if (_handlingItemChange || sender is not ElCollapseItem item)
        {
            return;
        }

        if (Accordion && item.IsExpanded)
        {
            _handlingItemChange = true;
            try
            {
                foreach (var other in Items.OfType<ElCollapseItem>())
                {
                    if (!ReferenceEquals(other, item))
                    {
                        other.IsExpanded = false;
                    }
                }
            }
            finally
            {
                _handlingItemChange = false;
            }
        }

        SyncExpandedNames();
        ExpandedChanged?.Invoke(this, new ElCollapseExpandedEventArgs(item, item.IsExpanded));
    }

    private void ObserveItems()
    {
        foreach (var item in Items.OfType<ElCollapseItem>())
        {
            if (_observedItems.Add(item))
            {
                item.IsExpandedChanged += OnItemIsExpandedChanged;
            }
        }
    }

    private static void OnExpandedNamesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var collapse = (ElCollapse)d;
        if (collapse._syncingExpandedNames)
        {
            return;
        }

        var names = collapse.ExpandedNames;
        var index = 0;
        var expandedOne = false;
        collapse._handlingItemChange = true;
        try
        {
            foreach (var item in collapse.Items.OfType<ElCollapseItem>())
            {
                var name = item.Name ?? index.ToString(System.Globalization.CultureInfo.InvariantCulture);
                var shouldExpand = names.Contains(name, StringComparer.Ordinal);
                if (collapse.Accordion && shouldExpand)
                {
                    if (expandedOne)
                    {
                        shouldExpand = false;
                    }
                    else
                    {
                        expandedOne = true;
                    }
                }

                if (item.IsExpanded != shouldExpand)
                {
                    item.IsExpanded = shouldExpand;
                }

                index++;
            }
        }
        finally
        {
            collapse._handlingItemChange = false;
        }

        collapse.SyncExpandedNames();
    }

    /// <summary>是否设置了自定义图标模板（只读），默认 false。</summary>
    public static readonly DependencyProperty HasIconTemplateProperty = HasIconTemplatePropertyKey.DependencyProperty;

    /// <summary>当前展开的条目名称集合（双向绑定），默认空集合；外部赋值会同步各条目展开状态。</summary>
    public static readonly DependencyProperty ExpandedNamesProperty = DependencyProperty.Register(
        nameof(ExpandedNames),
        typeof(IReadOnlyList<string>),
        typeof(ElCollapse),
        new FrameworkPropertyMetadata(Array.Empty<string>(), FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnExpandedNamesChanged));

    /// <summary>初始化折叠面板并监听加载事件。</summary>
    public ElCollapse()
    {
        Loaded += (_, _) =>
        {
            ObserveItems();
            SyncExpandedNames();
        };
    }

    /// <summary>是否手风琴模式，默认 false。</summary>
    public bool Accordion
    {
        get => (bool)GetValue(AccordionProperty);
        set => SetValue(AccordionProperty, value);
    }

    /// <summary>展开图标位置，默认 <see cref="ElCollapseIconPosition.Left"/>。</summary>
    public ElCollapseIconPosition ExpandIconPosition
    {
        get => (ElCollapseIconPosition)GetValue(ExpandIconPositionProperty);
        set => SetValue(ExpandIconPositionProperty, value);
    }

    /// <summary>折叠 / 展开前的拦截委托，返回 false 取消切换；默认 null。</summary>
    public Func<ElCollapseItem, bool>? BeforeCollapse
    {
        get => (Func<ElCollapseItem, bool>?)GetValue(BeforeCollapseProperty);
        set => SetValue(BeforeCollapseProperty, value);
    }

    /// <summary>条目标题模板，默认 null。</summary>
    public DataTemplate? HeaderTemplate
    {
        get => (DataTemplate?)GetValue(HeaderTemplateProperty);
        set => SetValue(HeaderTemplateProperty, value);
    }

    /// <summary>展开图标模板，默认 null。</summary>
    public DataTemplate? IconTemplate
    {
        get => (DataTemplate?)GetValue(IconTemplateProperty);
        set => SetValue(IconTemplateProperty, value);
    }

    /// <summary>是否设置了自定义图标模板（只读）。</summary>
    public bool HasIconTemplate => (bool)GetValue(HasIconTemplateProperty);

    /// <summary>当前展开的条目名称集合（双向绑定），默认空集合。</summary>
    public IReadOnlyList<string> ExpandedNames
    {
        get => (IReadOnlyList<string>?)GetValue(ExpandedNamesProperty) ?? Array.Empty<string>();
        set => SetValue(ExpandedNamesProperty, value ?? Array.Empty<string>());
    }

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

        if (BeforeCollapse is not null && !BeforeCollapse(item))
        {
            return;
        }

        _handlingItemChange = true;
        try
        {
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
        }
        finally
        {
            _handlingItemChange = false;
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
        if (e.OldItems is not null)
        {
            foreach (ElCollapseItem item in e.OldItems)
            {
                if (_observedItems.Remove(item))
                {
                    item.IsExpandedChanged -= OnItemIsExpandedChanged;
                }
            }
        }

        ObserveItems();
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

        _syncingExpandedNames = true;
        try
        {
            SetCurrentValue(ExpandedNamesProperty, names);
        }
        finally
        {
            _syncingExpandedNames = false;
        }
    }

    private static void OnTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var collapse = (ElCollapse)d;
        if (e.Property == IconTemplateProperty)
        {
            collapse.SetValue(HasIconTemplatePropertyKey, collapse.IconTemplate is not null);
        }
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

                if (element is ContentPresenter && element.DataContext is ElCollapseItem presenterItem)
                {
                    return presenterItem;
                }
            }

            node = System.Windows.Media.VisualTreeHelper.GetParent(node);
        }

        return null;
    }
}
