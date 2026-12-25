using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// 锚点导航，对应 Element Plus 的 <c>el-anchor</c>。
/// 用法：<c>&lt;el:ElAnchor Offset="12"&gt;&lt;el:ElAnchorItem Key="a" Title="基础" Target="secA" /&gt;&lt;/el:ElAnchor&gt;</c>。
/// <para>
/// 点击条目后按 <see cref="ElAnchorItem.Target"/> 在所属窗口内查找同名元素并滚动到顶部（考虑 <see cref="Offset"/>）；
/// <see cref="SelectedKey"/> 双向同步当前选中项。
/// </para>
/// </summary>
[TemplatePart(Name = PartList, Type = typeof(ListBox))]
public class ElAnchor : Control
{
    /// <summary>模板条目列表部件名。</summary>
    public const string PartList = "PART_List";

    /// <summary>当前选中项键，默认 null。</summary>
    public static readonly DependencyProperty SelectedKeyProperty = DependencyProperty.Register(
        nameof(SelectedKey),
        typeof(string),
        typeof(ElAnchor),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedKeyChanged));

    /// <summary>滚动到目标时的顶部偏移（DIP），默认 0。</summary>
    public static readonly DependencyProperty OffsetProperty = DependencyProperty.Register(
        nameof(Offset),
        typeof(double),
        typeof(ElAnchor),
        new FrameworkPropertyMetadata(0d));

    private ListBox? _list;
    private bool _syncing;

    static ElAnchor()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElAnchor), new FrameworkPropertyMetadata(typeof(ElAnchor)));
    }

    /// <summary>锚点条目集合。</summary>
    public ObservableCollection<ElAnchorItem> Items { get; } = new();

    /// <summary>当前选中项键，默认 null；双向同步 <see cref="ElAnchorItem.Key"/>。</summary>
    public string? SelectedKey
    {
        get => (string?)GetValue(SelectedKeyProperty);
        set => SetValue(SelectedKeyProperty, value);
    }

    /// <summary>滚动到目标时的顶部偏移（DIP），默认 0。</summary>
    public double Offset
    {
        get => (double)GetValue(OffsetProperty);
        set => SetValue(OffsetProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_list is not null)
        {
            _list.SelectionChanged -= OnSelectionChanged;
        }

        base.OnApplyTemplate();
        _list = GetTemplateChild(PartList) as ListBox;
        if (_list is not null)
        {
            _list.SelectionChanged += OnSelectionChanged;
        }

        SyncSelection();
    }

    /// <summary>滚动到指定键对应的目标元素并选中该项。</summary>
    /// <param name="key">锚点项键。</param>
    /// <returns>找到目标并滚动返回 true；未找到对应项返回 false。</returns>
    public bool NavigateTo(string key)
    {
        var item = Items.FirstOrDefault(x => string.Equals(x.Key, key, StringComparison.Ordinal));
        if (item is null)
        {
            return false;
        }

        SelectedKey = key;
        ScrollToTarget(item);
        return true;
    }

    private static void OnSelectedKeyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ElAnchor anchor && !anchor._syncing)
        {
            anchor.SyncSelection();
        }
    }

    private void SyncSelection()
    {
        if (_list is null)
        {
            return;
        }

        _syncing = true;
        try
        {
            _list.SelectedValuePath = "Key";
            _list.SelectedValue = SelectedKey;
        }
        finally
        {
            _syncing = false;
        }
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_list?.SelectedItem is not ElAnchorItem item)
        {
            return;
        }

        _syncing = true;
        try
        {
            SelectedKey = item.Key;
        }
        finally
        {
            _syncing = false;
        }

        ScrollToTarget(item);
    }

    private void ScrollToTarget(ElAnchorItem item)
    {
        var window = Window.GetWindow(this);
        var target = FindNamedElement(window, item.Target);
        if (target is null)
        {
            return;
        }

        if (FindScrollViewer(target) is { } scrollViewer)
        {
            var position = target.TranslatePoint(new Point(0, 0), scrollViewer);
            var offset = scrollViewer.VerticalOffset + position.Y - Offset;
            scrollViewer.ScrollToVerticalOffset(Math.Max(0, offset));
            return;
        }

        target.BringIntoView();
    }

    private static FrameworkElement? FindNamedElement(DependencyObject? root, string name)
    {
        if (root is null || string.IsNullOrEmpty(name))
        {
            return null;
        }

        if (root is FrameworkElement { Name: var elementName } element && elementName == name)
        {
            return element;
        }

        if (root is Window window && window.FindName(name) is FrameworkElement named)
        {
            return named;
        }

        if (root is Visual or System.Windows.Media.Media3D.Visual3D)
        {
            var childCount = VisualTreeHelper.GetChildrenCount(root);
            for (var i = 0; i < childCount; i++)
            {
                if (FindNamedElement(VisualTreeHelper.GetChild(root, i), name) is { } found)
                {
                    return found;
                }
            }
        }

        foreach (var child in LogicalTreeHelper.GetChildren(root))
        {
            if (child is DependencyObject dependency && FindNamedElement(dependency, name) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    private static ScrollViewer? FindScrollViewer(DependencyObject element)
    {
        DependencyObject? current = element;
        while (current is not null)
        {
            if (current is ScrollViewer scrollViewer)
            {
                return scrollViewer;
            }

            current = VisualTreeHelper.GetParent(current) ?? LogicalTreeHelper.GetParent(current);
        }

        return null;
    }
}
