using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// Element Plus 风格标签页。用法：
/// <c>&lt;el:ElTabs SelectedName="a"&gt;&lt;el:ElTabPane Name="a" Header="用户"&gt;内容&lt;/el:ElTabPane&gt;…&lt;/el:ElTabs&gt;</c>。
/// <para>
/// 对应 Element Plus <c>el-tabs</c>：受控 / 非受控激活项（<see cref="SelectedName"/>）、禁用面板、
/// 默认与卡片风格（<see cref="Type"/>）、四个标签位置（<see cref="TabPosition"/>）与三档尺寸。
/// </para>
/// </summary>
[ContentProperty(nameof(Items))]
[TemplatePart(Name = PartHeaders, Type = typeof(ItemsControl))]
[TemplatePart(Name = PartContent, Type = typeof(ContentPresenter))]
public class ElTabs : Control
{
    /// <summary>标签头列表部件名。</summary>
    public const string PartHeaders = "PART_Headers";

    /// <summary>内容区部件名。</summary>
    public const string PartContent = "PART_Content";

    private static readonly DependencyPropertyKey ItemHeightPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ItemHeight), typeof(double), typeof(ElTabs), new FrameworkPropertyMetadata(40d));

    private static readonly DependencyPropertyKey ItemPaddingPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ItemPadding), typeof(Thickness), typeof(ElTabs), new FrameworkPropertyMetadata(new Thickness(16, 0, 16, 0)));

    private static readonly DependencyPropertyKey SelectedPanePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(SelectedPane), typeof(ElTabPane), typeof(ElTabs), new FrameworkPropertyMetadata(null));

    private ItemsControl? _headers;
    private ContentPresenter? _content;
    private bool _syncingSelection;

    static ElTabs()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElTabs), new FrameworkPropertyMetadata(typeof(ElTabs)));
    }

    /// <summary>初始化标签页并监听面板集合变化。</summary>
    public ElTabs()
    {
        Items = new ObservableCollection<ElTabPane>();
        Items.CollectionChanged += OnItemsChanged;
        Loaded += (_, _) => EnsureSelection();
    }

    /// <summary>标签面板集合。</summary>
    public ObservableCollection<ElTabPane> Items { get; }

    /// <summary>当前激活面板名称（双向绑定默认开启），默认 null。</summary>
    public static readonly DependencyProperty SelectedNameProperty = DependencyProperty.Register(
        nameof(SelectedName), typeof(string), typeof(ElTabs),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedNameChanged));

    /// <summary>标签页风格，默认 <see cref="ElTabsType.Default"/>。</summary>
    public static readonly DependencyProperty TypeProperty = DependencyProperty.Register(
        nameof(Type), typeof(ElTabsType), typeof(ElTabs), new FrameworkPropertyMetadata(ElTabsType.Default));

    /// <summary>标签位置，默认 <see cref="ElTabsPosition.Top"/>。</summary>
    public static readonly DependencyProperty TabPositionProperty = DependencyProperty.Register(
        nameof(TabPosition), typeof(ElTabsPosition), typeof(ElTabs), new FrameworkPropertyMetadata(ElTabsPosition.Top));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElTabs), OnSizeChanged);

    /// <summary>标签项高度（只读，按尺寸档位换算），默认 40。</summary>
    public static readonly DependencyProperty ItemHeightProperty = ItemHeightPropertyKey.DependencyProperty;

    /// <summary>标签项内边距（只读，按尺寸档位换算）。</summary>
    public static readonly DependencyProperty ItemPaddingProperty = ItemPaddingPropertyKey.DependencyProperty;

    /// <summary>当前激活面板（只读），默认 null。</summary>
    public static readonly DependencyProperty SelectedPaneProperty = SelectedPanePropertyKey.DependencyProperty;

    /// <summary>当前激活面板名称，默认 null。</summary>
    public string? SelectedName
    {
        get => (string?)GetValue(SelectedNameProperty);
        set => SetValue(SelectedNameProperty, value);
    }

    /// <summary>标签页风格，默认 <see cref="ElTabsType.Default"/>。</summary>
    public ElTabsType Type
    {
        get => (ElTabsType)GetValue(TypeProperty);
        set => SetValue(TypeProperty, value);
    }

    /// <summary>标签位置，默认 <see cref="ElTabsPosition.Top"/>。</summary>
    public ElTabsPosition TabPosition
    {
        get => (ElTabsPosition)GetValue(TabPositionProperty);
        set => SetValue(TabPositionProperty, value);
    }

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域。</summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <summary>标签项高度（只读）。</summary>
    public double ItemHeight => (double)GetValue(ItemHeightProperty);

    /// <summary>标签项内边距（只读）。</summary>
    public Thickness ItemPadding => (Thickness)GetValue(ItemPaddingProperty);

    /// <summary>当前激活面板（只读）。</summary>
    public ElTabPane? SelectedPane => (ElTabPane?)GetValue(SelectedPaneProperty);

    /// <summary>激活面板变化时触发。</summary>
    public event EventHandler? SelectionChanged;

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_headers is not null)
        {
            _headers.PreviewMouseLeftButtonDown -= OnHeadersMouseDown;
        }

        base.OnApplyTemplate();

        _headers = GetTemplateChild(PartHeaders) as ItemsControl;
        _content = GetTemplateChild(PartContent) as ContentPresenter;
        if (_headers is not null)
        {
            _headers.ItemsSource = Items;
            _headers.PreviewMouseLeftButtonDown += OnHeadersMouseDown;
        }

        UpdateItemHeight();
        EnsureSelection();
        UpdateContent();
    }

    /// <summary>激活指定面板（禁用面板会被忽略）。</summary>
    /// <param name="pane">目标面板。</param>
    public void SelectPane(ElTabPane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        if (pane.IsDisabled || !Items.Contains(pane))
        {
            return;
        }

        SelectPaneCore(pane, syncSelectedName: true);
    }

    private void SelectPaneCore(ElTabPane pane, bool syncSelectedName)
    {
        var previous = SelectedPane;
        if (ReferenceEquals(previous, pane))
        {
            UpdateContent();
            return;
        }

        foreach (var item in Items)
        {
            item.IsSelected = ReferenceEquals(item, pane);
        }

        SetValue(SelectedPanePropertyKey, pane);
        if (syncSelectedName)
        {
            _syncingSelection = true;
            try
            {
                SetCurrentValue(SelectedNameProperty, pane.Name);
            }
            finally
            {
                _syncingSelection = false;
            }
        }

        UpdateContent();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private void EnsureSelection()
    {
        if (SelectedPane is not null && Items.Contains(SelectedPane))
        {
            UpdateContent();
            return;
        }

        var named = string.IsNullOrEmpty(SelectedName)
            ? null
            : Items.FirstOrDefault(p => string.Equals(p.Name, SelectedName, StringComparison.Ordinal));
        var target = named ?? Items.FirstOrDefault(p => !p.IsDisabled);
        if (target is not null)
        {
            SelectPaneCore(target, syncSelectedName: true);
        }
        else
        {
            UpdateContent();
        }
    }

    private void UpdateContent()
    {
        if (_content is not null)
        {
            _content.Content = SelectedPane?.Content;
        }
    }

    private void UpdateItemHeight()
    {
        var size = ElSizeScope.GetEffectiveSize(this);
        var key = size switch
        {
            ElSize.Small => "ElTabsItemHeightSmall",
            ElSize.Large => "ElTabsItemHeightLarge",
            _ => "ElTabsItemHeightDefault",
        };
        var paddingKey = size switch
        {
            ElSize.Small => "ElTabsItemPaddingSmall",
            ElSize.Large => "ElTabsItemPaddingLarge",
            _ => "ElTabsItemPaddingDefault",
        };
        SetValue(ItemHeightPropertyKey, TryFindResource(key) is double value ? value : 40d);
        SetValue(ItemPaddingPropertyKey, TryFindResource(paddingKey) is Thickness padding ? padding : new Thickness(16, 0, 16, 0));
    }

    private void OnHeadersMouseDown(object sender, MouseButtonEventArgs e)
    {
        var node = e.OriginalSource as DependencyObject;
        while (node is not null)
        {
            if (node is FrameworkElement element)
            {
                if (element.Name == "TabHeader")
                {
                    if (element.DataContext is ElTabPane pane && !pane.IsDisabled)
                    {
                        SelectPane(pane);
                        e.Handled = true;
                    }

                    return;
                }

                if (element is ContentPresenter && element.DataContext is ElTabPane)
                {
                    return;
                }
            }

            node = VisualTreeHelper.GetParent(node);
        }
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        EnsureSelection();
    }

    private static void OnSelectedNameChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var tabs = (ElTabs)d;
        if (tabs._syncingSelection)
        {
            return;
        }

        var name = e.NewValue as string;
        var pane = string.IsNullOrEmpty(name)
            ? null
            : tabs.Items.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.Ordinal));
        if (pane is not null)
        {
            tabs.SelectPaneCore(pane, syncSelectedName: false);
        }
    }

    private static void OnSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElTabs)d).UpdateItemHeight();
}
