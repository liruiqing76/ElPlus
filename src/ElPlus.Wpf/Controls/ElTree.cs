using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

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
    private readonly HashSet<ElTreeNode> _observedNodes = new();
    private readonly HashSet<ElTreeNode> _expandedKeysApplied = new();
    private readonly HashSet<ElTreeNode> _checkedKeysApplied = new();
    private readonly HashSet<ElTreeNode> _autoExpandedNodes = new();
    private ElTreeNode? _selectedNode;
    private bool _syncingSelection;
    private bool _syncingFilter;
    private bool _applyingDefaults;
    private bool _hasAppliedCurrentNodeKey;
    private bool _suppressNodeCollectionHandling;
    private object? _appliedCurrentNodeKey;
    private ElTreeNode? _dragCandidate;
    private Point _dragStartPoint;
    private ElTreeNode? _dragNode;
    private ElTreeNode? _dropTarget;
    private ElTreeDropType _dropType;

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

    /// <summary>
    /// 批量追加根节点：期间只重建一次可见节点列表，避免逐条 <c>Nodes.Add</c> 造成 O(n²) 刷新。
    /// </summary>
    /// <param name="nodes">要追加的节点集合，空集合不产生变化。</param>
    public void AddRange(IEnumerable<ElTreeNode> nodes)
    {
        ArgumentNullException.ThrowIfNull(nodes);
        var list = nodes.Where(node => node is not null).ToList();
        if (list.Count == 0)
        {
            return;
        }

        _suppressNodeCollectionHandling = true;
        try
        {
            foreach (var node in list)
            {
                Nodes.Add(node);
            }
        }
        finally
        {
            _suppressNodeCollectionHandling = false;
        }

        ObserveNodes(list);
        RebuildVisible();
        if (!_applyingDefaults)
        {
            ApplyDefaultExpandAll();
            ApplyDefaults();
        }
    }

    /// <summary>是否显示勾选框，默认 false。</summary>
    public static readonly DependencyProperty CheckableProperty = DependencyProperty.Register(
        nameof(Checkable), typeof(bool), typeof(ElTree),
        new FrameworkPropertyMetadata(false, OnCheckableChanged));

    /// <summary>是否严格模式（勾选不级联、无半选），默认 false。</summary>
    public static readonly DependencyProperty CheckStrictlyProperty = DependencyProperty.Register(
        nameof(CheckStrictly), typeof(bool), typeof(ElTree), new FrameworkPropertyMetadata(false));

    /// <summary>是否默认展开所有已有子节点的节点（后续新增的带子节点节点同样展开），默认 false。</summary>
    public static readonly DependencyProperty DefaultExpandAllProperty = DependencyProperty.Register(
        nameof(DefaultExpandAll), typeof(bool), typeof(ElTree),
        new FrameworkPropertyMetadata(false, OnDefaultExpandAllChanged));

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

    /// <summary>默认勾选的节点键集合（只对尚未应用过默认规则的节点生效），默认 null。</summary>
    public static readonly DependencyProperty DefaultCheckedKeysProperty = DependencyProperty.Register(
        nameof(DefaultCheckedKeys), typeof(System.Collections.IEnumerable), typeof(ElTree),
        new FrameworkPropertyMetadata(null, OnDefaultCheckedKeysChanged));

    /// <summary>默认展开的节点键集合（只对尚未应用过默认规则的节点生效），默认 null。</summary>
    public static readonly DependencyProperty DefaultExpandedKeysProperty = DependencyProperty.Register(
        nameof(DefaultExpandedKeys), typeof(System.Collections.IEnumerable), typeof(ElTree),
        new FrameworkPropertyMetadata(null, OnDefaultExpandedKeysChanged));

    /// <summary>当前节点键（高亮并选中对应节点），默认 null。</summary>
    public static readonly DependencyProperty CurrentNodeKeyProperty = DependencyProperty.Register(
        nameof(CurrentNodeKey), typeof(object), typeof(ElTree),
        new FrameworkPropertyMetadata(null, OnCurrentNodeKeyChanged));

    /// <summary>节点数据字段映射（配合 <see cref="LoadData"/> 与节点取值使用），默认 null（使用内置映射）。</summary>
    public static readonly DependencyProperty PropsProperty = DependencyProperty.Register(
        nameof(Props), typeof(ElTreeProps), typeof(ElTree),
        new FrameworkPropertyMetadata(null, OnNodeKeyOptionChanged));

    /// <summary>节点键属性路径（用于 DefaultCheckedKeys / DefaultExpandedKeys / CurrentNodeKey / SelectedValue 匹配，默认 null 表示使用 <see cref="Props"/> 的 Value 映射或 <see cref="ElTreeNode.EffectiveValue"/>）。</summary>
    public static readonly DependencyProperty NodeKeyProperty = DependencyProperty.Register(
        nameof(NodeKey), typeof(string), typeof(ElTree),
        new FrameworkPropertyMetadata(null, OnNodeKeyOptionChanged));

    /// <summary>点击节点行时是否同时展开 / 折叠，默认 true。</summary>
    public static readonly DependencyProperty ExpandOnClickNodeProperty = DependencyProperty.Register(
        nameof(ExpandOnClickNode), typeof(bool), typeof(ElTree), new FrameworkPropertyMetadata(true));

    /// <summary>点击节点行时是否同时切换勾选，默认 false。</summary>
    public static readonly DependencyProperty CheckOnClickNodeProperty = DependencyProperty.Register(
        nameof(CheckOnClickNode), typeof(bool), typeof(ElTree), new FrameworkPropertyMetadata(false));

    /// <summary>是否手风琴模式（同级只展开一个节点），默认 false。</summary>
    public static readonly DependencyProperty AccordionProperty = DependencyProperty.Register(
        nameof(Accordion), typeof(bool), typeof(ElTree), new FrameworkPropertyMetadata(false, OnAccordionChanged));

    /// <summary>是否高亮当前选中节点，默认 false。</summary>
    public static readonly DependencyProperty HighlightCurrentProperty = DependencyProperty.Register(
        nameof(HighlightCurrent), typeof(bool), typeof(ElTree), new FrameworkPropertyMetadata(false));

    /// <summary>每级缩进（DIP）；<see cref="double.NaN"/> 表示使用主题令牌 <c>ElTreeIndent</c>，默认 <see cref="double.NaN"/>。</summary>
    public static readonly DependencyProperty IndentProperty = DependencyProperty.Register(
        nameof(Indent), typeof(double), typeof(ElTree),
        new FrameworkPropertyMetadata(double.NaN, OnIndentChanged));

    /// <summary>无数据时的占位文案，默认 “暂无数据”。</summary>
    public static readonly DependencyProperty EmptyTextProperty = DependencyProperty.Register(
        nameof(EmptyText), typeof(string), typeof(ElTree), new FrameworkPropertyMetadata("暂无数据"));

    /// <summary>自定义过滤判定委托（参数：过滤关键字、节点），返回 true 表示该节点匹配；默认 null（按 <see cref="ElTreeNode.Label"/> 包含匹配）。</summary>
    public static readonly DependencyProperty FilterNodeMethodProperty = DependencyProperty.Register(
        nameof(FilterNodeMethod), typeof(Func<string, ElTreeNode, bool>), typeof(ElTree),
        new FrameworkPropertyMetadata(null, OnFilterTextChanged));

    /// <summary>是否允许拖拽节点调整层级 / 顺序，默认 false。</summary>
    public static readonly DependencyProperty DraggableProperty = DependencyProperty.Register(
        nameof(Draggable), typeof(bool), typeof(ElTree), new FrameworkPropertyMetadata(false));

    /// <summary>判定指定节点是否允许被拖拽的委托；默认 null（禁用节点以外均可拖拽）。</summary>
    public static readonly DependencyProperty AllowDragProperty = DependencyProperty.Register(
        nameof(AllowDrag), typeof(Func<ElTreeNode, bool>), typeof(ElTree), new FrameworkPropertyMetadata(null));

    /// <summary>判定源节点能否放置到目标节点指定位置的委托；默认 null（禁止拖入自身、自身后代与禁用节点）。</summary>
    public static readonly DependencyProperty AllowNodeDropProperty = DependencyProperty.Register(
        nameof(AllowNodeDrop), typeof(Func<ElTreeNode, ElTreeNode, ElTreeDropType, bool>), typeof(ElTree),
        new FrameworkPropertyMetadata(null));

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

    /// <summary>默认勾选的节点键集合，默认 null。</summary>
    public System.Collections.IEnumerable? DefaultCheckedKeys
    {
        get => (System.Collections.IEnumerable?)GetValue(DefaultCheckedKeysProperty);
        set => SetValue(DefaultCheckedKeysProperty, value);
    }

    /// <summary>默认展开的节点键集合，默认 null。</summary>
    public System.Collections.IEnumerable? DefaultExpandedKeys
    {
        get => (System.Collections.IEnumerable?)GetValue(DefaultExpandedKeysProperty);
        set => SetValue(DefaultExpandedKeysProperty, value);
    }

    /// <summary>当前节点键，默认 null。</summary>
    public object? CurrentNodeKey
    {
        get => GetValue(CurrentNodeKeyProperty);
        set => SetValue(CurrentNodeKeyProperty, value);
    }

    /// <summary>节点数据字段映射，默认 null。</summary>
    public ElTreeProps? Props
    {
        get => (ElTreeProps?)GetValue(PropsProperty);
        set => SetValue(PropsProperty, value);
    }

    /// <summary>节点键属性路径，默认 null。</summary>
    public string? NodeKey
    {
        get => (string?)GetValue(NodeKeyProperty);
        set => SetValue(NodeKeyProperty, value);
    }

    /// <summary>点击节点行时是否同时展开 / 折叠，默认 true。</summary>
    public bool ExpandOnClickNode
    {
        get => (bool)GetValue(ExpandOnClickNodeProperty);
        set => SetValue(ExpandOnClickNodeProperty, value);
    }

    /// <summary>点击节点行时是否同时切换勾选，默认 false。</summary>
    public bool CheckOnClickNode
    {
        get => (bool)GetValue(CheckOnClickNodeProperty);
        set => SetValue(CheckOnClickNodeProperty, value);
    }

    /// <summary>是否手风琴模式，默认 false。</summary>
    public bool Accordion
    {
        get => (bool)GetValue(AccordionProperty);
        set => SetValue(AccordionProperty, value);
    }

    /// <summary>是否高亮当前选中节点，默认 false。</summary>
    public bool HighlightCurrent
    {
        get => (bool)GetValue(HighlightCurrentProperty);
        set => SetValue(HighlightCurrentProperty, value);
    }

    /// <summary>每级缩进（DIP），默认 <see cref="double.NaN"/>。</summary>
    public double Indent
    {
        get => (double)GetValue(IndentProperty);
        set => SetValue(IndentProperty, value);
    }

    /// <summary>无数据时的占位文案，默认 “暂无数据”。</summary>
    public string EmptyText
    {
        get => ElLocale.ReadDefaultText(this, EmptyTextProperty, "el.common.empty");
        set => SetValue(EmptyTextProperty, value);
    }

    /// <summary>自定义过滤判定委托，默认 null。</summary>
    public Func<string, ElTreeNode, bool>? FilterNodeMethod
    {
        get => (Func<string, ElTreeNode, bool>?)GetValue(FilterNodeMethodProperty);
        set => SetValue(FilterNodeMethodProperty, value);
    }

    /// <summary>是否允许拖拽节点调整层级 / 顺序，默认 false。</summary>
    public bool Draggable
    {
        get => (bool)GetValue(DraggableProperty);
        set => SetValue(DraggableProperty, value);
    }

    /// <summary>判定指定节点是否允许被拖拽的委托；默认 null（禁用节点以外均可拖拽）。</summary>
    public Func<ElTreeNode, bool>? AllowDrag
    {
        get => (Func<ElTreeNode, bool>?)GetValue(AllowDragProperty);
        set => SetValue(AllowDragProperty, value);
    }

    /// <summary>判定源节点能否放置到目标节点指定位置的委托；默认 null（禁止拖入自身、自身后代与禁用节点）。</summary>
    public Func<ElTreeNode, ElTreeNode, ElTreeDropType, bool>? AllowNodeDrop
    {
        get => (Func<ElTreeNode, ElTreeNode, ElTreeDropType, bool>?)GetValue(AllowNodeDropProperty);
        set => SetValue(AllowNodeDropProperty, value);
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

    /// <summary>节点展开时触发，参数为对应节点。</summary>
    public event EventHandler<ElTreeNode>? NodeExpanded;

    /// <summary>节点折叠时触发，参数为对应节点。</summary>
    public event EventHandler<ElTreeNode>? NodeCollapsed;

    /// <summary>节点拖拽开始时触发。</summary>
    public event EventHandler<ElTreeNodeDragEventArgs>? NodeDragStart;

    /// <summary>拖拽进入新的目标节点时触发。</summary>
    public event EventHandler<ElTreeNodeDragEventArgs>? NodeDragEnter;

    /// <summary>拖拽经过目标节点时触发。</summary>
    public event EventHandler<ElTreeNodeDragEventArgs>? NodeDragOver;

    /// <summary>拖拽离开目标节点时触发。</summary>
    public event EventHandler<ElTreeNodeDragEventArgs>? NodeDragLeave;

    /// <summary>节点成功放置时触发（参数包含源节点、目标节点与放置位置）。</summary>
    public event EventHandler<ElTreeNodeDragEventArgs>? NodeDrop;

    /// <summary>节点拖拽结束时触发（无论是否成功放置）。</summary>
    public event EventHandler<ElTreeNodeDragEventArgs>? NodeDragEnd;

    /// <inheritdoc />
    protected override System.Windows.Automation.Peers.AutomationPeer OnCreateAutomationPeer() =>
        new ElTreeAutomationPeer(this);

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_filterBox is not null)
        {
            _filterBox.TextChanged -= OnFilterBoxTextChanged;
        }

        base.OnApplyTemplate();

        ElLocale.ApplyDefaultText(this, EmptyTextProperty, "el.common.empty");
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

    /// <summary>
    /// 按 <see cref="Props"/> 映射把业务数据加载为节点树（会清空原有 <see cref="Nodes"/>）。
    /// </summary>
    /// <param name="source">业务数据集合；null 表示清空。</param>
    public void LoadData(System.Collections.IEnumerable? source)
    {
        _applyingDefaults = true;
        try
        {
            Nodes.Clear();
            if (source is not null)
            {
                var props = Props ?? new ElTreeProps();
                foreach (var item in source)
                {
                    if (item is null)
                    {
                        continue;
                    }

                    var node = BuildNode(item, props);
                    if (node is not null)
                    {
                        Nodes.Add(node);
                    }
                }
            }
        }
        finally
        {
            _applyingDefaults = false;
        }

        ObserveNodes(Nodes);
        ApplyDefaultExpandAll();
        ApplyDefaults();
    }

    private static ElTreeNode? BuildNode(object item, ElTreeProps props)
    {
        var label = ResolveValue(item, props.Label)?.ToString() ?? string.Empty;
        var value = ResolveValue(item, props.Value);
        var node = new ElTreeNode
        {
            Label = label,
            Data = item,
        };
        if (value is not null)
        {
            node.Value = value;
        }

        if (ResolveValue(item, props.Disabled) is bool disabled)
        {
            node.IsDisabled = disabled;
        }

        if (ResolveValue(item, props.IsLeaf) is bool isLeaf)
        {
            node.IsLeaf = isLeaf;
        }

        var children = ResolveValue(item, props.Children) as System.Collections.IEnumerable;
        if (children is not null && children is not string)
        {
            foreach (var child in children)
            {
                if (child is not null)
                {
                    var childNode = BuildNode(child, props);
                    if (childNode is not null)
                    {
                        node.Children.Add(childNode);
                    }
                }
            }
        }

        return node;
    }

    private static object? ResolveValue(object item, string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        var resolved = ElFormValueHelper.ResolvePath(item, path);
        return ReferenceEquals(resolved, ElFormValueHelper.NotFound) ? null : resolved;
    }

    private object? GetNodeKey(ElTreeNode node)
    {
        if (!string.IsNullOrEmpty(NodeKey))
        {
            var resolved = node.Data is not null ? ResolveValue(node.Data, NodeKey) : null;
            resolved ??= ResolveValue(node, NodeKey);
            if (resolved is not null)
            {
                return resolved;
            }
        }

        if (Props is not null && !string.IsNullOrWhiteSpace(Props.Value) && node.Data is not null)
        {
            var resolved = ResolveValue(node.Data, Props.Value);
            if (resolved is not null)
            {
                return resolved;
            }
        }

        return node.EffectiveValue;
    }

    private void ApplyDefaults()
    {
        if (_applyingDefaults)
        {
            return;
        }

        _applyingDefaults = true;
        var checkedChanged = false;
        try
        {
            var expandedKeys = DefaultExpandedKeys?.Cast<object?>().ToList();
            if (expandedKeys is not null)
            {
                foreach (var node in AllNodes(Nodes))
                {
                    if (_expandedKeysApplied.Add(node) && expandedKeys.Any(key => Equals(key, GetNodeKey(node))))
                    {
                        node.IsExpanded = true;
                    }
                }
            }

            if (DefaultCheckedKeys is not null && Checkable)
            {
                var keys = DefaultCheckedKeys.Cast<object?>().ToList();
                foreach (var node in AllNodes(Nodes))
                {
                    if (_checkedKeysApplied.Add(node) && keys.Any(key => Equals(key, GetNodeKey(node))))
                    {
                        ElTreeData.SetChecked(node, true, !CheckStrictly);
                        checkedChanged = true;
                    }
                }

                if (checkedChanged)
                {
                    if (!CheckStrictly)
                    {
                        ElTreeData.RecomputeCheckStates(Nodes);
                    }

                    UpdateCheckedValues();
                }
            }

            if (CurrentNodeKey is not null && (!_hasAppliedCurrentNodeKey || !Equals(_appliedCurrentNodeKey, CurrentNodeKey)))
            {
                var current = FindNodeByKey(CurrentNodeKey);
                if (current is not null)
                {
                    _hasAppliedCurrentNodeKey = true;
                    _appliedCurrentNodeKey = CurrentNodeKey;
                    SelectNodeCore(current, syncSelectedValue: true);
                }
            }
        }
        finally
        {
            _applyingDefaults = false;
        }

        RebuildVisible();
    }

    private void ApplyDefaultExpandAll()
    {
        if (!DefaultExpandAll)
        {
            return;
        }

        var changed = false;
        foreach (var node in AllNodes(Nodes))
        {
            if (node.Children.Count > 0 && _autoExpandedNodes.Add(node))
            {
                node.IsExpanded = true;
                changed = true;
            }
        }

        if (changed)
        {
            RebuildVisible();
        }
    }

    private void ObserveNodes(IEnumerable<ElTreeNode> nodes)
    {
        foreach (var node in nodes)
        {
            if (_observedNodes.Add(node))
            {
                node.Children.CollectionChanged += OnNodeChildrenChanged;
                node.PropertyChanged += OnNodePropertyChanged;
            }

            ObserveNodes(node.Children);
        }
    }

    private void ObserveNewNodes(System.Collections.IList? newItems)
    {
        if (newItems is null)
        {
            return;
        }

        foreach (var item in newItems)
        {
            if (item is ElTreeNode node)
            {
                ObserveNodes(new[] { node });
            }
        }
    }

    private void OnNodePropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (sender is not ElTreeNode node || e.PropertyName != nameof(ElTreeNode.IsExpanded))
        {
            return;
        }

        if (Accordion && node.IsExpanded)
        {
            foreach (var other in _observedNodes)
            {
                if (!ReferenceEquals(other, node) && other.IsExpanded)
                {
                    other.IsExpanded = false;
                }
            }
        }

        RebuildVisible();
    }

    private static void OnAccordionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var tree = (ElTree)d;
        if (!tree.Accordion)
        {
            return;
        }

        var first = true;
        foreach (var node in tree._observedNodes)
        {
            if (!node.IsExpanded)
            {
                continue;
            }

            if (first)
            {
                first = false;
            }
            else
            {
                node.IsExpanded = false;
            }
        }

        tree.RebuildVisible();
    }

    private void OnNodeChildrenChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        ObserveNodes(Nodes);
        if (_applyingDefaults)
        {
            RebuildVisible();
            return;
        }

        ApplyDefaultExpandAll();
        ApplyDefaults();
    }

    private ElTreeNode? FindNodeByValue(object? value) =>
        value is null
            ? null
            : AllNodes(Nodes).FirstOrDefault(node => Equals(GetNodeKey(node), value) || Equals(node.EffectiveValue, value));

    private ElTreeNode? FindNodeByKey(object? key)
    {
        if (key is null)
        {
            return null;
        }

        return AllNodes(Nodes).FirstOrDefault(node => Equals(GetNodeKey(node), key));
    }

    private static IEnumerable<ElTreeNode> AllNodes(IEnumerable<ElTreeNode> nodes)
    {
        foreach (var node in nodes)
        {
            yield return node;
            foreach (var child in AllNodes(node.Children))
            {
                yield return child;
            }
        }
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
            NodeCollapsed?.Invoke(this, node);
            return;
        }

        if (Accordion)
        {
            CollapseSiblings(node);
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
        NodeExpanded?.Invoke(this, node);
    }

    /// <summary>设置节点勾选状态（级联模式下会同步后代并重算祖先的半选状态），并触发 <see cref="CheckedChanged"/>。</summary>
    /// <param name="node">目标节点。</param>
    /// <param name="isChecked">true 勾选，false 取消勾选。</param>
    public void SetChecked(ElTreeNode node, bool isChecked)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (node.IsDisabled)
        {
            return;
        }

        if (CheckStrictly)
        {
            node.IsChecked = isChecked;
            node.IsIndeterminate = false;
        }
        else
        {
            ElTreeData.SetChecked(node, isChecked, true);
            ElTreeData.RecomputeCheckStates(Nodes);
        }

        UpdateCheckedValues();
        CheckedChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>按节点键批量设置勾选状态（先清空其它勾选，再勾选给定键集合），仅触发一次 <see cref="CheckedChanged"/>。</summary>
    /// <param name="keys">要勾选的节点键集合（与 <see cref="DefaultCheckedKeys"/> 相同的键语义）。</param>
    public void SetCheckedKeys(IEnumerable<object?> keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        var keySet = keys.ToList();
        foreach (var node in AllNodes(Nodes))
        {
            node.IsChecked = false;
            node.IsIndeterminate = false;
        }

        foreach (var node in AllNodes(Nodes))
        {
            if (!node.IsDisabled && keySet.Any(key => Equals(key, GetNodeKey(node))))
            {
                ElTreeData.SetChecked(node, true, !CheckStrictly);
            }
        }

        if (!CheckStrictly)
        {
            ElTreeData.RecomputeCheckStates(Nodes);
        }

        UpdateCheckedValues();
        CheckedChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>获取当前已勾选节点列表。</summary>
    /// <returns>已勾选的节点。</returns>
    public IReadOnlyList<ElTreeNode> GetCheckedNodes() =>
        AllNodes(Nodes).Where(node => node.IsChecked).ToList();

    /// <summary>获取当前半选（不确定）节点列表。</summary>
    /// <returns>半选节点。</returns>
    public IReadOnlyList<ElTreeNode> GetHalfCheckedNodes() =>
        AllNodes(Nodes).Where(node => node.IsIndeterminate).ToList();

    /// <summary>获取当前半选节点的键列表。</summary>
    /// <returns>半选节点的键。</returns>
    public IReadOnlyList<object?> GetHalfCheckedKeys() =>
        GetHalfCheckedNodes().Select(GetNodeKey).ToList();

    /// <summary>设置节点展开状态并刷新可见节点，触发 <see cref="NodeToggled"/> 与展开 / 折叠事件。</summary>
    /// <param name="node">目标节点。</param>
    /// <param name="expanded">true 展开，false 折叠。</param>
    public void SetExpanded(ElTreeNode node, bool expanded)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (node.IsDisabled || node.IsExpanded == expanded)
        {
            return;
        }

        if (expanded && Accordion)
        {
            CollapseSiblings(node);
        }

        node.IsExpanded = expanded;
        RebuildVisible();
        NodeToggled?.Invoke(this, node);
        if (expanded)
        {
            NodeExpanded?.Invoke(this, node);
        }
        else
        {
            NodeCollapsed?.Invoke(this, node);
        }
    }

    /// <summary>展开全部有子节点的节点并刷新可见节点。</summary>
    public void ExpandAll()
    {
        foreach (var node in AllNodes(Nodes))
        {
            if (node.Children.Count > 0 && !node.IsDisabled)
            {
                node.IsExpanded = true;
            }
        }

        RebuildVisible();
    }

    /// <summary>折叠全部节点并刷新可见节点。</summary>
    public void CollapseAll()
    {
        foreach (var node in AllNodes(Nodes))
        {
            node.IsExpanded = false;
        }

        RebuildVisible();
    }

    /// <summary>按关键字过滤节点（等价于设置 <see cref="FilterText"/>）。</summary>
    /// <param name="text">过滤关键字；null 或空字符串表示清除过滤。</param>
    public void Filter(string? text) => FilterText = text ?? string.Empty;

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

        if (Draggable && part == TreeHitPart.Row && (AllowDrag?.Invoke(node) ?? true))
        {
            _dragCandidate = node;
            _dragStartPoint = e.GetPosition(this);
        }
        else
        {
            _dragCandidate = null;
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
                if (CheckOnClickNode && Checkable)
                {
                    ToggleCheck(node);
                }

                if (ExpandOnClickNode && node.HasChildren)
                {
                    _ = ExpandNodeAsync(node);
                }

                e.Handled = true;
                break;
        }
    }

    /// <inheritdoc />
    protected override void OnPreviewMouseMove(MouseEventArgs e)
    {
        base.OnPreviewMouseMove(e);
        if (e.LeftButton != MouseButtonState.Pressed)
        {
            if (_dragNode is null)
            {
                _dragCandidate = null;
            }

            return;
        }

        if (_dragNode is null)
        {
            if (_dragCandidate is null)
            {
                return;
            }

            var position = e.GetPosition(this);
            if (Math.Abs(position.X - _dragStartPoint.X) < SystemParameters.MinimumHorizontalDragDistance
                && Math.Abs(position.Y - _dragStartPoint.Y) < SystemParameters.MinimumVerticalDragDistance)
            {
                return;
            }

            var source = _dragCandidate;
            _dragCandidate = null;
            var startArgs = new ElTreeNodeDragEventArgs(source, null, ElTreeDropType.Inner);
            NodeDragStart?.Invoke(this, startArgs);
            if (startArgs.Cancel || !CanDrag(source))
            {
                return;
            }

            _dragNode = source;
            CaptureMouse();
        }

        UpdateDragTarget(e.GetPosition(this));
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnPreviewMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonUp(e);
        if (_dragNode is null)
        {
            _dragCandidate = null;
            return;
        }

        var source = _dragNode;
        var target = _dropTarget;
        var dropType = _dropType;
        _dragNode = null;
        _dragCandidate = null;
        _dropTarget = null;
        if (IsMouseCaptured)
        {
            ReleaseMouseCapture();
        }

        var dropped = target is not null
            && CanDrop(source, target, dropType)
            && MoveNodeCore(source, target, dropType);
        if (dropped)
        {
            var dropArgs = new ElTreeNodeDragEventArgs(source, target, dropType);
            NodeDrop?.Invoke(this, dropArgs);
        }

        NodeDragEnd?.Invoke(this, new ElTreeNodeDragEventArgs(source, target, dropType));
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        if (_dragNode is null)
        {
            return;
        }

        var source = _dragNode;
        var target = _dropTarget;
        var dropType = _dropType;
        _dragNode = null;
        _dragCandidate = null;
        _dropTarget = null;
        NodeDragEnd?.Invoke(this, new ElTreeNodeDragEventArgs(source, target, dropType));
    }

    private bool CanDrag(ElTreeNode node) =>
        Draggable && !node.IsDisabled && (AllowDrag?.Invoke(node) ?? true);

    private bool CanDrop(ElTreeNode source, ElTreeNode target, ElTreeDropType dropType)
    {
        if (target.IsDisabled || ReferenceEquals(source, target) || IsInSubtree(source, target))
        {
            return false;
        }

        return AllowNodeDrop?.Invoke(source, target, dropType) ?? true;
    }

    private static bool IsInSubtree(ElTreeNode root, ElTreeNode candidate)
    {
        foreach (var child in root.Children)
        {
            if (ReferenceEquals(child, candidate) || IsInSubtree(child, candidate))
            {
                return true;
            }
        }

        return false;
    }

    private void UpdateDragTarget(Point point)
    {
        var hit = VisualTreeHelper.HitTest(this, point)?.VisualHit as DependencyObject;
        var row = FindNodeRow(hit);
        var target = row?.DataContext as ElTreeNode;
        if (target is null || target.IsDisabled || ReferenceEquals(target, _dragNode) || IsInSubtree(_dragNode!, target))
        {
            target = null;
        }

        ElTreeDropType dropType = ElTreeDropType.Inner;
        if (target is not null && row is not null)
        {
            var topLeft = row.TranslatePoint(new Point(0, 0), this);
            var height = Math.Max(1d, row.ActualHeight);
            var ratio = (point.Y - topLeft.Y) / height;
            dropType = ratio < 0.25d
                ? ElTreeDropType.Before
                : ratio > 0.75d
                    ? ElTreeDropType.After
                    : ElTreeDropType.Inner;
            if (!CanDrop(_dragNode!, target, dropType))
            {
                target = null;
            }
        }

        if (!ReferenceEquals(target, _dropTarget))
        {
            if (_dropTarget is not null)
            {
                NodeDragLeave?.Invoke(this, new ElTreeNodeDragEventArgs(_dragNode!, _dropTarget, _dropType));
            }

            _dropTarget = target;
            _dropType = dropType;
            if (target is not null)
            {
                NodeDragEnter?.Invoke(this, new ElTreeNodeDragEventArgs(_dragNode!, target, dropType));
            }
        }
        else
        {
            _dropType = dropType;
        }

        if (target is not null)
        {
            NodeDragOver?.Invoke(this, new ElTreeNodeDragEventArgs(_dragNode!, target, dropType));
        }
    }

    private static FrameworkElement? FindNodeRow(DependencyObject? source)
    {
        var node = source;
        while (node is not null)
        {
            if (node is FrameworkElement element && element.Name == "NodeRow")
            {
                return element;
            }

            node = VisualTreeHelper.GetParent(node);
        }

        return null;
    }

    /// <summary>把源节点移动到目标节点的指定位置（拖拽放置的内部实现，同时作为命令式 API 暴露）。</summary>
    /// <param name="source">要移动的节点。</param>
    /// <param name="target">目标节点。</param>
    /// <param name="dropType">相对目标节点的放置位置。</param>
    /// <returns>移动成功返回 true；被 <see cref="AllowNodeDrop"/> 拒绝、目标非法或节点不在树中时返回 false。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> 或 <paramref name="target"/> 为 null。</exception>
    public bool MoveNode(ElTreeNode source, ElTreeNode target, ElTreeDropType dropType)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);
        return CanDrop(source, target, dropType) && MoveNodeCore(source, target, dropType);
    }

    private bool MoveNodeCore(ElTreeNode source, ElTreeNode target, ElTreeDropType dropType)
    {
        if (!FindParentCollection(Nodes, source, out var sourceParent, out var sourceIndex))
        {
            return false;
        }

        if (dropType == ElTreeDropType.Inner)
        {
            sourceParent.RemoveAt(sourceIndex);
            target.Children.Add(source);
            target.IsExpanded = true;
        }
        else
        {
            if (!FindParentCollection(Nodes, target, out var targetParent, out var targetIndex))
            {
                return false;
            }

            sourceParent.RemoveAt(sourceIndex);
            if (ReferenceEquals(sourceParent, targetParent) && sourceIndex < targetIndex)
            {
                targetIndex--;
            }

            var insertIndex = dropType == ElTreeDropType.Before ? targetIndex : targetIndex + 1;
            targetParent.Insert(Math.Clamp(insertIndex, 0, targetParent.Count), source);
        }

        if (Checkable && !CheckStrictly)
        {
            ElTreeData.RecomputeCheckStates(Nodes);
            UpdateCheckedValues();
        }

        ObserveNodes(Nodes);
        RebuildVisible();
        return true;
    }

    private static bool FindParentCollection(
        IEnumerable<ElTreeNode> nodes,
        ElTreeNode target,
        out IList<ElTreeNode> parent,
        out int index)
    {
        if (nodes is IList<ElTreeNode> list)
        {
            var found = list.IndexOf(target);
            if (found >= 0)
            {
                parent = list;
                index = found;
                return true;
            }
        }

        foreach (var node in nodes)
        {
            if (FindParentCollection(node.Children, target, out parent, out index))
            {
                return true;
            }
        }

        parent = Array.Empty<ElTreeNode>();
        index = -1;
        return false;
    }

    private void CollapseSiblings(ElTreeNode target)
    {
        if (!FindSiblings(Nodes, target, out var siblings))
        {
            return;
        }

        foreach (var sibling in siblings)
        {
            if (!ReferenceEquals(sibling, target))
            {
                sibling.IsExpanded = false;
            }
        }
    }

    private static bool FindSiblings(IEnumerable<ElTreeNode> nodes, ElTreeNode target, out IEnumerable<ElTreeNode> siblings)
    {
        var list = nodes as IList<ElTreeNode> ?? nodes.ToList();
        if (list.Contains(target))
        {
            siblings = list;
            return true;
        }

        foreach (var node in list)
        {
            if (FindSiblings(node.Children, target, out siblings))
            {
                return true;
            }
        }

        siblings = Array.Empty<ElTreeNode>();
        return false;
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
                SetCurrentValue(SelectedValueProperty, node is null ? null : GetNodeKey(node));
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
        var indent = !double.IsNaN(Indent)
            ? Indent
            : TryFindResource("ElTreeIndent") is double value ? value : 16d;
        var filter = FilterText?.Trim() ?? string.Empty;
        IReadOnlyList<ElTreeNode> flat;
        if (filter.Length > 0 && FilterNodeMethod is not null)
        {
            var custom = new List<ElTreeNode>();
            foreach (var node in Nodes)
            {
                if (MatchesCustomFilter(node, filter))
                {
                    VisitCustomFilter(node, 0, indent, filter, custom);
                }
            }

            flat = custom;
        }
        else
        {
            flat = ElTreeData.Flatten(Nodes, FilterText, indent);
        }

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

    private bool MatchesCustomFilter(ElTreeNode node, string filter)
    {
        if (FilterNodeMethod is not null && FilterNodeMethod(filter, node))
        {
            return true;
        }

        foreach (var child in node.Children)
        {
            if (MatchesCustomFilter(child, filter))
            {
                return true;
            }
        }

        return false;
    }

    private void VisitCustomFilter(ElTreeNode node, int depth, double indent, string filter, List<ElTreeNode> result)
    {
        node.Depth = depth;
        node.Indent = depth * indent;
        result.Add(node);
        foreach (var child in node.Children)
        {
            if (MatchesCustomFilter(child, filter))
            {
                VisitCustomFilter(child, depth + 1, indent, filter, result);
            }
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
        ObserveNodes(Nodes);
        ApplyDefaultExpandAll();
        ApplyDefaults();
    }

    private void OnNodesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (_suppressNodeCollectionHandling)
        {
            return;
        }

        RebuildVisible();
        if (_applyingDefaults)
        {
            return;
        }

        ObserveNewNodes(e.NewItems);
        ApplyDefaultExpandAll();
        ApplyDefaults();
    }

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

        var node = tree.FindNodeByValue(e.NewValue);
        tree.SelectNodeCore(node, syncSelectedValue: false);
    }

    private static void OnCheckableChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var tree = (ElTree)d;
        if (tree.Checkable)
        {
            tree.UpdateCheckedValues();
            tree.ApplyDefaults();
        }
    }

    private static void OnNodeTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElTree)d).ApplyNodeTemplate();

    private static void OnSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElTree)d).UpdateNodeHeight();

    private static void OnDefaultExpandedKeysChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var tree = (ElTree)d;
        tree._expandedKeysApplied.Clear();
        tree.ApplyDefaults();
    }

    private static void OnDefaultCheckedKeysChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var tree = (ElTree)d;
        tree._checkedKeysApplied.Clear();
        tree.ApplyDefaults();
    }

    private static void OnDefaultExpandAllChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var tree = (ElTree)d;
        tree.ApplyDefaultExpandAll();
        tree.ApplyDefaults();
    }

    private static void OnNodeKeyOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var tree = (ElTree)d;
        tree._expandedKeysApplied.Clear();
        tree._checkedKeysApplied.Clear();
        tree._hasAppliedCurrentNodeKey = false;
        tree._appliedCurrentNodeKey = null;
        tree.ApplyDefaults();
    }

    private static void OnCurrentNodeKeyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var tree = (ElTree)d;
        tree._hasAppliedCurrentNodeKey = false;
        tree._appliedCurrentNodeKey = null;
        if (tree.CurrentNodeKey is not null)
        {
            var node = tree.FindNodeByKey(tree.CurrentNodeKey);
            if (node is not null)
            {
                tree._hasAppliedCurrentNodeKey = true;
                tree._appliedCurrentNodeKey = tree.CurrentNodeKey;
                tree.SelectNodeCore(node, syncSelectedValue: true);
            }
        }
    }

    private static void OnIndentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElTree)d).RebuildVisible();
}
