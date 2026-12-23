using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ElPlus;

/// <summary>
/// Element Plus 风格树控件。用法：
/// <c>&lt;el:ElTree Checkable="True" Filterable="True" Nodes="{Binding Tree}" /&gt;</c>（<see cref="Nodes"/> 也可在 XAML 中直接添加 <see cref="ElTreeNode"/>）。
/// <para>
/// 对应 Element Plus <c>el-tree</c>：展开 / 折叠、懒加载（<see cref="LoadChildren"/> + <see cref="ExpandNodeAsync"/>）、
/// 勾选与半选级联（<see cref="Checkable"/>、<see cref="CheckStrictly"/>、<see cref="CheckedValues"/>）、
/// 关键字过滤（<see cref="FilterText"/>）、节点选中（<see cref="SelectedValue"/>）与自定义节点模板（<see cref="NodeTemplate"/>）；
/// 列表使用 <c>VirtualizingStackPanel</c> 回收容器。
/// </para>
/// </summary>
[TemplatePart(Name = PartFilter, Type = typeof(TextBox))]
[TemplatePart(Name = PartList, Type = typeof(ItemsControl))]
[TemplatePart(Name = PartScrollViewer, Type = typeof(ScrollViewer))]
[TemplatePart(Name = PartEmpty, Type = typeof(TextBlock))]
public class ElTree : Control
{
    /// <summary>过滤输入框部件名。</summary>
    public const string PartFilter = "PART_Filter";

    /// <summary>节点列表部件名。</summary>
    public const string PartList = "PART_List";

    /// <summary>滚动区部件名。</summary>
    public const string PartScrollViewer = "PART_ScrollViewer";

    /// <summary>空态文本部件名。</summary>
    public const string PartEmpty = "PART_Empty";

    private static readonly DependencyPropertyKey SelectedNodePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(SelectedNode), typeof(ElTreeNode), typeof(ElTree), new FrameworkPropertyMetadata(null));

    private static readonly DependencyPropertyKey CheckedValuesPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(CheckedValues), typeof(IReadOnlyList<object?>), typeof(ElTree),
        new FrameworkPropertyMetadata(Array.Empty<object?>()));

    private static readonly DependencyPropertyKey NodeHeightPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(NodeHeight), typeof(double), typeof(ElTree), new FrameworkPropertyMetadata(32d));

    private TextBox? _filterBox;
    private ItemsControl? _list;
    private ScrollViewer? _scrollViewer;
    private TextBlock? _empty;
    private ElTreeNode? _selectedNode;
    private bool _syncingSelection;
    private bool _syncingFilter;
    private bool _defaultExpanded;

    static ElTree()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElTree), new FrameworkPropertyMetadata(typeof(ElTree)));
    }

    /// <summary>初始化树控件并监听节点集合变化。</summary>
    public ElTree()
    {
        Nodes = new ObservableCollection<ElTreeNode>();
        VisibleNodes = new ObservableCollection<ElTreeNode>();
        Nodes.CollectionChanged += OnNodesChanged;
        Loaded += OnLoaded;
    }

    /// <summary>根节点集合。</summary>
    public ObservableCollection<ElTreeNode> Nodes { get; }

    /// <summary>当前扁平化后可见的节点集合（供模板列表绑定）。</summary>
    public ObservableCollection<ElTreeNode> VisibleNodes { get; }

    /// <summary>是否显示勾选框，默认 false。</summary>
    public static readonly DependencyProperty CheckableProperty = DependencyProperty.Register(
        nameof(Checkable), typeof(bool), typeof(ElTree),
        new FrameworkPropertyMetadata(false, OnCheckableChanged));

    /// <summary>是否严格模式（勾选不级联、无半选），默认 false。</summary>
    public static readonly DependencyProperty CheckStrictlyProperty = DependencyProperty.Register(
        nameof(CheckStrictly), typeof(bool), typeof(ElTree), new FrameworkPropertyMetadata(false));

    /// <summary>加载后是否默认展开所有已有子节点的节点，默认 false。</summary>
    public static readonly DependencyProperty DefaultExpandAllProperty = DependencyProperty.Register(
        nameof(DefaultExpandAll), typeof(bool), typeof(ElTree), new FrameworkPropertyMetadata(false));

    /// <summary>是否显示过滤输入框，默认 false。</summary>
    public static readonly DependencyProperty FilterableProperty = DependencyProperty.Register(
        nameof(Filterable), typeof(bool), typeof(ElTree), new FrameworkPropertyMetadata(false));

    /// <summary>过滤关键字，默认空字符串。</summary>
    public static readonly DependencyProperty FilterTextProperty = DependencyProperty.Register(
        nameof(FilterText), typeof(string), typeof(ElTree),
        new FrameworkPropertyMetadata(string.Empty, OnFilterTextChanged));

    /// <summary>当前选中节点的值（双向绑定默认开启），默认 null。</summary>
    public static readonly DependencyProperty SelectedValueProperty = DependencyProperty.Register(
        nameof(SelectedValue), typeof(object), typeof(ElTree),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedValueChanged));

    /// <summary>自定义节点模板，默认 null（使用内置模板）。</summary>
    public static readonly DependencyProperty NodeTemplateProperty = DependencyProperty.Register(
        nameof(NodeTemplate), typeof(DataTemplate), typeof(ElTree), new FrameworkPropertyMetadata(null, OnNodeTemplateChanged));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElTree), OnSizeChanged);

    /// <summary>当前选中节点（只读），默认 null。</summary>
    public static readonly DependencyProperty SelectedNodeProperty = SelectedNodePropertyKey.DependencyProperty;

    /// <summary>当前勾选节点的值集合（只读），默认空集合。</summary>
    public static readonly DependencyProperty CheckedValuesProperty = CheckedValuesPropertyKey.DependencyProperty;

    /// <summary>节点行高（只读，按尺寸档位换算），默认 32。</summary>
    public static readonly DependencyProperty NodeHeightProperty = NodeHeightPropertyKey.DependencyProperty;

    /// <summary>懒加载子节点回调：节点声明为非叶子且无子节点时调用；默认 null。</summary>
    public Func<ElTreeNode, Task<IEnumerable<ElTreeNode>>>? LoadChildren { get; set; }

    /// <summary>是否显示勾选框，默认 false。</summary>
    public bool Checkable
    {
        get => (bool)GetValue(CheckableProperty);
        set => SetValue(CheckableProperty, value);
    }

    /// <summary>是否严格模式（不级联），默认 false。</summary>
    public bool CheckStrictly
    {
        get => (bool)GetValue(CheckStrictlyProperty);
        set => SetValue(CheckStrictlyProperty, value);
    }

    /// <summary>加载后是否默认展开所有已有子节点的节点，默认 false。</summary>
    public bool DefaultExpandAll
    {
        get => (bool)GetValue(DefaultExpandAllProperty);
        set => SetValue(DefaultExpandAllProperty, value);
    }

    /// <summary>是否显示过滤输入框，默认 false。</summary>
    public bool Filterable
    {
        get => (bool)GetValue(FilterableProperty);
        set => SetValue(FilterableProperty, value);
    }

    /// <summary>过滤关键字，默认空字符串。</summary>
    public string FilterText
    {
        get => (string?)GetValue(FilterTextProperty) ?? string.Empty;
        set => SetValue(FilterTextProperty, value);
    }

    /// <summary>当前选中节点的值，默认 null。</summary>
    public object? SelectedValue
    {
        get => GetValue(SelectedValueProperty);
        set => SetValue(SelectedValueProperty, value);
    }

    /// <summary>自定义节点模板，默认 null。</summary>
    public DataTemplate? NodeTemplate
    {
        get => (DataTemplate?)GetValue(NodeTemplateProperty);
        set => SetValue(NodeTemplateProperty, value);
    }

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域。</summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <summary>当前选中节点（只读）。</summary>
    public ElTreeNode? SelectedNode => (ElTreeNode?)GetValue(SelectedNodeProperty);

    /// <summary>当前勾选节点的值集合（只读）。</summary>
    public IReadOnlyList<object?> CheckedValues =>
        (IReadOnlyList<object?>?)GetValue(CheckedValuesProperty) ?? Array.Empty<object?>();

    /// <summary>节点行高（只读）。</summary>
    public double NodeHeight => (double)GetValue(NodeHeightProperty);

    /// <summary>选中节点变化时触发。</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>勾选状态变化时触发。</summary>
    public event EventHandler? CheckedChanged;

    /// <summary>节点展开 / 折叠完成时触发，参数为对应节点。</summary>
    public event EventHandler<ElTreeNode>? NodeToggled;

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_filterBox is not null)
        {
            _filterBox.TextChanged -= OnFilterBoxTextChanged;
        }

        base.OnApplyTemplate();

        _filterBox = GetTemplateChild(PartFilter) as TextBox;
        _list = GetTemplateChild(PartList) as ItemsControl;
        _scrollViewer = GetTemplateChild(PartScrollViewer) as ScrollViewer;
        _empty = GetTemplateChild(PartEmpty) as TextBlock;
        if (_list is not null)
        {
            _list.ItemsSource = VisibleNodes;
        }

        if (_filterBox is not null)
        {
            _filterBox.TextChanged += OnFilterBoxTextChanged;
            SyncFilterBox();
        }

        ApplyNodeTemplate();
        UpdateNodeHeight();
        RebuildVisible();
    }

    /// <summary>选中指定节点（禁用节点会被忽略）。</summary>
    /// <param name="node">目标节点。</param>
    public void SelectNode(ElTreeNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (node.IsDisabled)
        {
            return;
        }

        SelectNodeCore(node, syncSelectedValue: true);
    }

    /// <summary>展开或折叠节点；折叠时立即完成，展开时会按需调用 <see cref="LoadChildren"/> 懒加载子节点。</summary>
    /// <param name="node">目标节点。</param>
    public async Task ExpandNodeAsync(ElTreeNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (node.IsDisabled)
        {
            return;
        }

        if (node.IsExpanded)
        {
            node.IsExpanded = false;
            RebuildVisible();
            NodeToggled?.Invoke(this, node);
            return;
        }

        await ElTreeData.ExpandAsync(node, LoadChildren).ConfigureAwait(true);
        if (Checkable && !CheckStrictly && node.IsChecked)
        {
            foreach (var child in node.Children)
            {
                ElTreeData.SetChecked(child, true, true);
            }

            ElTreeData.RecomputeCheckStates(Nodes);
            UpdateCheckedValues();
        }

        RebuildVisible();
        NodeToggled?.Invoke(this, node);
    }

    /// <summary>切换节点勾选状态（级联模式下会同步后代并重算祖先的半选状态）。</summary>
    /// <param name="node">目标节点。</param>
    public void ToggleCheck(ElTreeNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (node.IsDisabled)
        {
            return;
        }

        if (CheckStrictly)
        {
            node.IsChecked = !node.IsChecked;
            node.IsIndeterminate = false;
        }
        else
        {
            var target = !(node.IsChecked && !node.IsIndeterminate);
            ElTreeData.SetChecked(node, target, true);
            ElTreeData.RecomputeCheckStates(Nodes);
        }

        UpdateCheckedValues();
        CheckedChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonDown(e);
        if (e.Handled)
        {
            return;
        }

        var node = FindNode(e.OriginalSource as DependencyObject, out var part);
        if (node is null || node.IsDisabled)
        {
            return;
        }

        switch (part)
        {
            case TreeHitPart.Checkbox:
                ToggleCheck(node);
                e.Handled = true;
                break;
            case TreeHitPart.Expander:
                e.Handled = true;
                _ = ExpandNodeAsync(node);
                break;
            case TreeHitPart.Row:
                SelectNode(node);
                e.Handled = true;
                break;
        }
    }

    private enum TreeHitPart
    {
        None,
        Row,
        Expander,
        Checkbox,
    }

    private static ElTreeNode? FindNode(DependencyObject? source, out TreeHitPart part)
    {
        part = TreeHitPart.None;
        var node = source;
        while (node is not null)
        {
            if (node is FrameworkElement element)
            {
                if (element.Name == "NodeCheck" || element is System.Windows.Controls.Primitives.ToggleButton)
                {
                    part = TreeHitPart.Checkbox;
                    return element.DataContext as ElTreeNode;
                }

                if (element.Name == "ExpanderHost")
                {
                    part = TreeHitPart.Expander;
                    return element.DataContext as ElTreeNode;
                }

                if (element.Name == "NodeRow")
                {
                    part = TreeHitPart.Row;
                    return element.DataContext as ElTreeNode;
                }
            }

            node = System.Windows.Media.VisualTreeHelper.GetParent(node);
        }

        return null;
    }

    private void SelectNodeCore(ElTreeNode? node, bool syncSelectedValue)
    {
        if (_selectedNode is not null)
        {
            _selectedNode.IsSelected = false;
        }

        _selectedNode = node;
        if (node is not null)
        {
            node.IsSelected = true;
        }

        SetValue(SelectedNodePropertyKey, node);
        if (syncSelectedValue)
        {
            _syncingSelection = true;
            try
            {
                SetCurrentValue(SelectedValueProperty, node?.EffectiveValue);
            }
            finally
            {
                _syncingSelection = false;
            }
        }

        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private void RebuildVisible()
    {
        var indent = TryFindResource("ElTreeIndent") is double value ? value : 16d;
        var flat = ElTreeData.Flatten(Nodes, FilterText, indent);
        VisibleNodes.Clear();
        foreach (var node in flat)
        {
            VisibleNodes.Add(node);
        }

        if (_empty is not null)
        {
            _empty.Visibility = flat.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        if (Checkable)
        {
            UpdateCheckedValues();
        }
    }

    private void UpdateCheckedValues()
    {
        SetValue(CheckedValuesPropertyKey, ElTreeData.GetCheckedValues(Nodes));
    }

    private void UpdateNodeHeight()
    {
        var size = ElSizeScope.GetEffectiveSize(this);
        var key = size switch
        {
            ElSize.Small => "ElTreeNodeHeightSmall",
            ElSize.Large => "ElTreeNodeHeightLarge",
            _ => "ElTreeNodeHeightDefault",
        };
        var height = TryFindResource(key) is double value ? value : 32d;
        SetValue(NodeHeightPropertyKey, height);
    }

    private void ApplyNodeTemplate()
    {
        if (_list is null)
        {
            return;
        }

        var template = NodeTemplate ?? TryFindResource("ElTreeNodeTemplate") as DataTemplate;
        if (template is not null)
        {
            _list.ItemTemplate = template;
        }
    }

    private void SyncFilterBox()
    {
        if (_filterBox is null || _filterBox.Text == FilterText)
        {
            return;
        }

        _syncingFilter = true;
        try
        {
            _filterBox.Text = FilterText;
        }
        finally
        {
            _syncingFilter = false;
        }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DefaultExpandAll && !_defaultExpanded)
        {
            _defaultExpanded = true;
            ExpandAllExisting(Nodes);
            RebuildVisible();
        }
    }

    private static void ExpandAllExisting(IEnumerable<ElTreeNode> nodes)
    {
        foreach (var node in nodes)
        {
            if (node.Children.Count > 0)
            {
                node.IsExpanded = true;
                ExpandAllExisting(node.Children);
            }
        }
    }

    private void OnNodesChanged(object? sender, NotifyCollectionChangedEventArgs e) => RebuildVisible();

    private void OnFilterBoxTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_syncingFilter || _filterBox is null)
        {
            return;
        }

        FilterText = _filterBox.Text;
    }

    private static void OnFilterTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var tree = (ElTree)d;
        tree.SyncFilterBox();
        tree.RebuildVisible();
    }

    private static void OnSelectedValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var tree = (ElTree)d;
        if (tree._syncingSelection)
        {
            return;
        }

        var node = ElTreeData.FindByValue(tree.Nodes, e.NewValue);
        tree.SelectNodeCore(node, syncSelectedValue: false);
    }

    private static void OnCheckableChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var tree = (ElTree)d;
        if (tree.Checkable)
        {
            tree.UpdateCheckedValues();
        }
    }

    private static void OnNodeTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElTree)d).ApplyNodeTemplate();

    private static void OnSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElTree)d).UpdateNodeHeight();
}
