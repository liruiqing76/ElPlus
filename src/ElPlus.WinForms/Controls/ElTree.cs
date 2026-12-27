using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Drawing;
using System.Reflection;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 原生自绘树形控件，对应 Element Plus 的 <c>el-tree</c>。
/// 支持节点展开 / 收起、点击选择、禁用节点、勾选（级联 / 父子独立）、节点过滤、
/// 懒加载、拖拽排序与滚轮 / 键盘导航，空数据时显示占位文本。
/// </summary>
public partial class ElTree : ElControlBase
{
    private readonly List<(ElTreeNode Node, int Depth, ElTreeNode? Parent)> _visible = new();
    private readonly ObservableCollection<ElTreeNode> _visibleNodes = new();
    private readonly List<object?> _checkedValues = new();
    private ElTreeNode? _selectedNode;
    private int _scrollOffset;
    private int _hoverIndex = -1;
    private bool _showLine;
    private bool _checkable;
    private bool _checkStrictly;
    private bool _defaultExpandAll;
    private bool _filterable;
    private bool _expandOnClickNode = true;
    private bool _checkOnClickNode;
    private bool _accordion;
    private bool _highlightCurrent;
    private bool _draggable;
    private string _filterText = string.Empty;
    private string _nodeKey = string.Empty;
    private ElTreeProps? _props;
    private Func<string, ElTreeNode, bool>? _filterNodeMethod;
    private Func<ElTreeNode, Task<IEnumerable<ElTreeNode>>>? _loadChildren;
    private Func<ElTreeNode, bool>? _allowDrag;
    private Func<ElTreeNode, ElTreeNode, ElTreeDropType, bool>? _allowNodeDrop;

    private ElTreeNode? _dragSource;
    private ElTreeNode? _dragTarget;
    private ElTreeDropType _dragDropType = ElTreeDropType.Inner;
    private bool _dragging;

    private ElTreeNode? _hoverNode;
    private bool _hoverOnCheckbox;

    /// <summary>初始化树形控件。</summary>
    public ElTree()
    {
        Size = new Size(360, 260);
        AccessibleRole = AccessibleRole.Outline;
        Nodes.CollectionChanged += OnNodesChanged;
    }

    /// <summary>根节点集合。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ObservableCollection<ElTreeNode> Nodes { get; } = new();

    /// <summary>当前可见（过滤 + 展开后）的节点集合，只读；过滤生效时为匹配节点及其祖先链。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ObservableCollection<ElTreeNode> VisibleNodes => _visibleNodes;

    /// <summary>当前选中节点，默认 null；设置后触发 <see cref="NodeSelected"/>。</summary>
    [DefaultValue(null)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ElTreeNode? SelectedNode
    {
        get => _selectedNode;
        set
        {
            if (ReferenceEquals(_selectedNode, value))
            {
                return;
            }

            _selectedNode = value;
            if (value is not null)
            {
                value.IsSelected = true;
            }

            Invalidate();
            NotifyAccessibilitySelectionChanged();
            if (value is not null)
            {
                NodeSelected?.Invoke(this, new ElTreeNodeEventArgs(value));
            }
        }
    }

    /// <summary>
    /// 当前选中节点的键值，默认 null。
    /// 赋值时按 <see cref="NodeKey"/> / <see cref="Props"/> 的值字段匹配并选中对应节点。
    /// </summary>
    [DefaultValue(null)]
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? SelectedValue
    {
        get => _selectedNode is null ? null : GetNodeKey(_selectedNode);
        set
        {
            if (value is null)
            {
                SelectedNode = null;
                return;
            }

            SelectedNode = FindNode(GetNodeValue(value));
        }
    }

    /// <summary>每层缩进（DIP），默认 16。</summary>
    [DefaultValue(16)]
    public int Indent { get; set; } = 16;

    /// <summary>空数据提示文本，默认取 <see cref="ElWinLocale"/> 对应文案（中文为“暂无数据”）。</summary>
    [DefaultValue("")]
    public string EmptyText
    {
        get => _emptyText.Length > 0 ? _emptyText : ElWinLocale.Current.EmptyText;
        set
        {
            _emptyText = value ?? string.Empty;
            Invalidate();
        }
    }

    private string _emptyText = string.Empty;

    /// <summary>是否显示层级连接线，默认 false。</summary>
    [DefaultValue(false)]
    public bool ShowLine
    {
        get => _showLine;
        set
        {
            _showLine = value;
            Invalidate();
        }
    }

    /// <summary>是否显示勾选框，默认 false。</summary>
    [DefaultValue(false)]
    public bool Checkable
    {
        get => _checkable;
        set
        {
            if (_checkable == value)
            {
                return;
            }

            _checkable = value;
            if (value)
            {
                RecomputeCheckStates(Nodes);
            }

            Invalidate();
        }
    }

    /// <summary>勾选时父子是否不级联（各自独立），默认 false（即级联）。</summary>
    [DefaultValue(false)]
    public bool CheckStrictly
    {
        get => _checkStrictly;
        set
        {
            _checkStrictly = value;
            RecomputeCheckStates(Nodes);
            Invalidate();
        }
    }

    /// <summary>装载节点后是否自动展开全部，默认 false。</summary>
    [DefaultValue(false)]
    public bool DefaultExpandAll
    {
        get => _defaultExpandAll;
        set
        {
            _defaultExpandAll = value;
            if (value)
            {
                ExpandAll();
            }
        }
    }

    /// <summary>是否启用节点过滤（配合 <see cref="FilterText"/> / <see cref="Filter"/>），默认 false。</summary>
    [DefaultValue(false)]
    public bool Filterable
    {
        get => _filterable;
        set
        {
            _filterable = value;
            RebuildVisible();
            Invalidate();
            NotifyAccessibilityStateChanged();
        }
    }

    /// <summary>过滤关键字，默认空字符串；非空且 <see cref="Filterable"/> 为 true 时过滤可见节点。</summary>
    [DefaultValue("")]
    public string FilterText
    {
        get => _filterText;
        set
        {
            _filterText = value ?? string.Empty;
            RebuildVisible();
            Invalidate();
            NotifyAccessibilityStateChanged();
        }
    }

    /// <summary>过滤判定方法（参数为关键字与节点），默认 null（按标签包含关键字匹配）。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<string, ElTreeNode, bool>? FilterNodeMethod
    {
        get => _filterNodeMethod;
        set
        {
            _filterNodeMethod = value;
            RebuildVisible();
            Invalidate();
            NotifyAccessibilityStateChanged();
        }
    }

    /// <summary>点击节点时是否展开 / 收起（仅对非叶子节点生效），默认 true。</summary>
    [DefaultValue(true)]
    public bool ExpandOnClickNode
    {
        get => _expandOnClickNode;
        set => _expandOnClickNode = value;
    }

    /// <summary>点击节点时是否切换勾选状态，默认 false。</summary>
    [DefaultValue(false)]
    public bool CheckOnClickNode
    {
        get => _checkOnClickNode;
        set => _checkOnClickNode = value;
    }

    /// <summary>手风琴模式：展开某节点时自动收起其它同级已展开节点，默认 false。</summary>
    [DefaultValue(false)]
    public bool Accordion
    {
        get => _accordion;
        set => _accordion = value;
    }

    /// <summary>是否高亮当前节点（选中行使用主色文字），默认 false。</summary>
    [DefaultValue(false)]
    public bool HighlightCurrent
    {
        get => _highlightCurrent;
        set
        {
            _highlightCurrent = value;
            Invalidate();
        }
    }

    /// <summary>节点键字段名，用于 <see cref="DefaultCheckedKeys"/> / <see cref="CurrentNodeKey"/> 等按值定位，默认空字符串。</summary>
    [DefaultValue("")]
    public string NodeKey
    {
        get => _nodeKey;
        set => _nodeKey = value ?? string.Empty;
    }

    /// <summary>字段映射（标签 / 子节点 / 禁用 / 叶子 / 值），默认 null（使用节点自带成员）。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ElTreeProps? Props
    {
        get => _props;
        set => _props = value;
    }

    /// <summary>默认勾选的值集合，默认 null；设置后立即应用到当前节点。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IEnumerable<object?>? DefaultCheckedKeys
    {
        get => _defaultCheckedKeys;
        set
        {
            _defaultCheckedKeys = value;
            if (value is not null)
            {
                SetCheckedKeys(value);
            }
        }
    }

    private IEnumerable<object?>? _defaultCheckedKeys;

    /// <summary>默认展开的值集合，默认 null；设置后立即展开匹配节点。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IEnumerable<object?>? DefaultExpandedKeys
    {
        get => _defaultExpandedKeys;
        set
        {
            _defaultExpandedKeys = value;
            if (value is null)
            {
                return;
            }

            var keys = value.ToList();
            foreach (var node in EnumerateNodes(Nodes))
            {
                if (keys.Any(k => Equals(k, GetNodeKey(node))))
                {
                    node.IsExpanded = true;
                }
            }

            RebuildVisible();
            Invalidate();
            NotifyAccessibilityStateChanged();
        }
    }

    private IEnumerable<object?>? _defaultExpandedKeys;

    /// <summary>最近一次通过 <see cref="CurrentNodeKey"/> 请求的键值；节点集合变化后据此延迟选中。</summary>
    private object? _appliedCurrentNodeKey;

    /// <summary>把待应用的 <see cref="CurrentNodeKey"/> 落到实际节点（节点尚未加入时保持挂起）。</summary>
    private void ApplyPendingCurrentNodeKey()
    {
        if (_appliedCurrentNodeKey is null)
        {
            return;
        }

        var node = FindNode(_appliedCurrentNodeKey);
        if (node is null)
        {
            return;
        }

        SelectedNode = node;
    }

    /// <summary>当前节点键值，默认 null；赋值后选中并滚动到匹配节点。</summary>
    [DefaultValue(null)]
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? CurrentNodeKey
    {
        get => _selectedNode is null ? null : GetNodeKey(_selectedNode);
        set
        {
            if (value is null)
            {
                SelectedNode = null;
                _appliedCurrentNodeKey = null;
                return;
            }

            _appliedCurrentNodeKey = value;
            ApplyPendingCurrentNodeKey();
        }
    }

    /// <summary>懒加载子节点回调（节点首次展开时调用），默认 null 表示不懒加载。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<ElTreeNode, Task<IEnumerable<ElTreeNode>>>? LoadChildren
    {
        get => _loadChildren;
        set => _loadChildren = value;
    }

    /// <summary>是否允许拖拽节点，默认 false。</summary>
    [DefaultValue(false)]
    public bool Draggable
    {
        get => _draggable;
        set => _draggable = value;
    }

    /// <summary>节点是否可被拖起的判定回调，默认 null（全部可拖）。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<ElTreeNode, bool>? AllowDrag
    {
        get => _allowDrag;
        set => _allowDrag = value;
    }

    /// <summary>节点是否可放置的判定回调（源节点 / 目标节点 / 放置位置），默认 null（全部允许）。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<ElTreeNode, ElTreeNode, ElTreeDropType, bool>? AllowNodeDrop
    {
        get => _allowNodeDrop;
        set => _allowNodeDrop = value;
    }

    /// <summary>当前全部勾选节点的值集合（只读）。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<object?> CheckedValues => _checkedValues;

    /// <summary>节点被选中时触发。</summary>
    public event EventHandler<ElTreeNodeEventArgs>? NodeSelected;

    /// <summary>节点展开时触发。</summary>
    public event EventHandler<ElTreeNodeEventArgs>? NodeExpanded;

    /// <summary>节点收起时触发。</summary>
    public event EventHandler<ElTreeNodeEventArgs>? NodeCollapsed;

    /// <summary>节点展开 / 收起状态切换时触发。</summary>
    public event EventHandler<ElTreeNodeEventArgs>? NodeToggled;

    /// <summary>选中节点变化时触发。</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>勾选状态变化时触发。</summary>
    public event EventHandler? CheckedChanged;

    /// <summary>节点开始被拖拽时触发；可通过事件参数的 <see cref="ElTreeNodeDragEventArgs.Cancel"/> 取消。</summary>
    public event EventHandler<ElTreeNodeDragEventArgs>? NodeDragStart;

    /// <summary>拖拽进入某节点时触发。</summary>
    public event EventHandler<ElTreeNodeDragEventArgs>? NodeDragEnter;

    /// <summary>拖拽在节点上方移动时触发。</summary>
    public event EventHandler<ElTreeNodeDragEventArgs>? NodeDragOver;

    /// <summary>拖拽离开某节点时触发。</summary>
    public event EventHandler<ElTreeNodeDragEventArgs>? NodeDragLeave;

    /// <summary>节点被拖放完成时触发（放置已生效后）。</summary>
    public event EventHandler<ElTreeNodeDragEventArgs>? NodeDrop;

    /// <summary>拖拽结束时触发（无论是否放置成功）。</summary>
    public event EventHandler<ElTreeNodeDragEventArgs>? NodeDragEnd;

    /// <summary>批量追加节点。</summary>
    /// <param name="nodes">待追加的节点集合。</param>
    public void AddRange(IEnumerable<ElTreeNode> nodes)
    {
        ElGuard.ThrowIfNull(nodes);
        foreach (var node in nodes)
        {
            if (node is not null)
            {
                Nodes.Add(node);
            }
        }
    }

    /// <summary>按业务数据集合装载节点；已设置 <see cref="Props"/> 时按其字段映射读取成员。</summary>
    /// <param name="data">业务数据集合（每项映射为一个节点）。</param>
    public void LoadData(IEnumerable? data)
    {
        if (data is null)
        {
            return;
        }

        Nodes.Clear();
        foreach (var item in data)
        {
            if (item is ElTreeNode node)
            {
                Nodes.Add(node);
                continue;
            }

            if (item is null)
            {
                continue;
            }

            Nodes.Add(CreateNode(item));
        }

        if (DefaultExpandAll)
        {
            ExpandAll();
        }
    }

    /// <summary>选中指定节点。</summary>
    /// <param name="node">目标节点。</param>
    public void SelectNode(ElTreeNode node)
    {
        ElGuard.ThrowIfNull(node);
        SelectedNode = node;
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>展开指定节点；需要懒加载时先异步加载子节点。</summary>
    /// <param name="node">目标节点。</param>
    /// <returns>展开完成的任务。</returns>
    public async Task ExpandNodeAsync(ElTreeNode node)
    {
        ElGuard.ThrowIfNull(node);
        if (node.Disabled)
        {
            return;
        }

        if (node.IsExpanded)
        {
            node.IsExpanded = false;
            RebuildVisible();
            NodeToggled?.Invoke(this, new ElTreeNodeEventArgs(node));
            NodeCollapsed?.Invoke(this, new ElTreeNodeEventArgs(node));
            Invalidate();
            NotifyAccessibilityStateChanged();
            return;
        }

        if (Accordion)
        {
            CollapseSiblings(node);
        }

        await LoadChildrenAsync(node).ConfigureAwait(true);
        node.IsExpanded = true;
        if (Checkable && !CheckStrictly && node.IsChecked)
        {
            foreach (var child in node.Children)
            {
                SetCheckedRecursive(child, true);
            }
        }

        RecomputeCheckStates(Nodes);
        RebuildVisible();
        NodeToggled?.Invoke(this, new ElTreeNodeEventArgs(node));
        NodeExpanded?.Invoke(this, new ElTreeNodeEventArgs(node));
        Invalidate();
        NotifyAccessibilityStateChanged();
    }

    /// <summary>设置节点勾选状态（按 <see cref="CheckStrictly"/> 决定是否级联子节点）。</summary>
    /// <param name="node">目标节点。</param>
    /// <param name="isChecked">是否勾选。</param>
    public void SetChecked(ElTreeNode node, bool isChecked)
    {
        ElGuard.ThrowIfNull(node);
        if (node.Disabled)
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
            SetCheckedRecursive(node, isChecked);
            RecomputeCheckStates(Nodes);
        }

        UpdateCheckedValues();
        CheckedChanged?.Invoke(this, EventArgs.Empty);
        Invalidate();
        NotifyAccessibilityStateChanged();
    }

    /// <summary>按值集合批量设置勾选状态（先全部清除再按值勾选）。</summary>
    /// <param name="keys">要勾选的节点值集合。</param>
    public void SetCheckedKeys(IEnumerable<object?> keys)
    {
        ElGuard.ThrowIfNull(keys);
        var keySet = keys.Where(k => k is not null).ToList();
        foreach (var node in EnumerateNodes(Nodes))
        {
            node.IsChecked = false;
            node.IsIndeterminate = false;
        }

        foreach (var node in EnumerateNodes(Nodes))
        {
            if (!node.Disabled && keySet.Any(k => Equals(k, GetNodeKey(node))))
            {
                SetCheckedRecursive(node, true);
            }
        }

        if (!CheckStrictly)
        {
            RecomputeCheckStates(Nodes);
        }

        UpdateCheckedValues();
        CheckedChanged?.Invoke(this, EventArgs.Empty);
        Invalidate();
        NotifyAccessibilityStateChanged();
    }

    /// <summary>切换节点勾选状态。</summary>
    /// <param name="node">目标节点。</param>
    public void ToggleCheck(ElTreeNode node)
    {
        ElGuard.ThrowIfNull(node);
        SetChecked(node, !node.IsChecked);
    }

    /// <summary>获取当前全部勾选节点。</summary>
    /// <returns>勾选节点集合。</returns>
    public List<ElTreeNode> GetCheckedNodes() =>
        EnumerateNodes(Nodes).Where(n => n.IsChecked && !n.Disabled).ToList();

    /// <summary>获取当前全部半选节点。</summary>
    /// <returns>半选节点集合。</returns>
    public List<ElTreeNode> GetHalfCheckedNodes() =>
        EnumerateNodes(Nodes).Where(n => n.IsIndeterminate && !n.Disabled).ToList();

    /// <summary>获取当前全部半选节点的键值。</summary>
    /// <returns>半选节点的键值集合。</returns>
    public List<object?> GetHalfCheckedKeys() =>
        GetHalfCheckedNodes().Select(GetNodeKey).ToList();

    /// <summary>设置节点展开状态（受 <see cref="Accordion"/> 约束）。</summary>
    /// <param name="node">目标节点。</param>
    /// <param name="expanded">是否展开。</param>
    public void SetExpanded(ElTreeNode node, bool expanded)
    {
        ElGuard.ThrowIfNull(node);
        if (node.Disabled || node.IsExpanded == expanded)
        {
            return;
        }

        if (expanded && Accordion)
        {
            CollapseSiblings(node);
        }

        node.IsExpanded = expanded;
        RebuildVisible();
        NodeToggled?.Invoke(this, new ElTreeNodeEventArgs(node));
        if (expanded)
        {
            NodeExpanded?.Invoke(this, new ElTreeNodeEventArgs(node));
        }
        else
        {
            NodeCollapsed?.Invoke(this, new ElTreeNodeEventArgs(node));
        }

        Invalidate();
        NotifyAccessibilityStateChanged();
    }

    /// <summary>展开指定节点。</summary>
    /// <param name="node">节点。</param>
    public void ExpandNode(ElTreeNode node)
    {
        ElGuard.ThrowIfNull(node);
        if (!node.HasChildren || node.IsExpanded)
        {
            return;
        }

        SetExpanded(node, true);
    }

    /// <summary>收起指定节点。</summary>
    /// <param name="node">节点。</param>
    public void CollapseNode(ElTreeNode node)
    {
        ElGuard.ThrowIfNull(node);
        if (!node.IsExpanded)
        {
            return;
        }

        SetExpanded(node, false);
    }

    /// <summary>切换指定节点的展开状态。</summary>
    /// <param name="node">节点。</param>
    public void ToggleNode(ElTreeNode node)
    {
        ElGuard.ThrowIfNull(node);
        if (!node.HasChildren)
        {
            return;
        }

        SetExpanded(node, !node.IsExpanded);
    }

    /// <summary>递归展开全部节点。</summary>
    public void ExpandAll()
    {
        foreach (var node in Nodes)
        {
            ExpandRecursive(node);
        }

        RebuildVisible();
        Invalidate();
        NotifyAccessibilityStateChanged();
    }

    /// <summary>递归收起全部节点。</summary>
    public void CollapseAll()
    {
        foreach (var node in Nodes)
        {
            CollapseRecursive(node);
        }

        RebuildVisible();
        Invalidate();
        NotifyAccessibilityStateChanged();
    }

    /// <summary>按关键字过滤可见节点（等价于设置 <see cref="FilterText"/>）。</summary>
    /// <param name="text">过滤关键字；null 或空白表示取消过滤。</param>
    public void Filter(string? text) => FilterText = text ?? string.Empty;

    /// <summary>把源节点移动到目标节点的指定位置。</summary>
    /// <param name="source">被移动的节点。</param>
    /// <param name="target">目标节点。</param>
    /// <param name="dropType">放置位置。</param>
    /// <returns>是否移动成功。</returns>
    public bool MoveNode(ElTreeNode source, ElTreeNode target, ElTreeDropType dropType)
    {
        ElGuard.ThrowIfNull(source);
        ElGuard.ThrowIfNull(target);
        if (!CanDrop(source, target))
        {
            return false;
        }

        MoveNodeCore(source, target, dropType);
        return true;
    }

    /// <summary>重新构建可见节点列表（节点数据被外部修改后调用）。</summary>
    public void RefreshView()
    {
        RebuildVisible();
        Invalidate();
        NotifyAccessibilityStateChanged();
    }

}
