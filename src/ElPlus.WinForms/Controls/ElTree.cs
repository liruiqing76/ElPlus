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
public class ElTree : ElControlBase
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

    /// <summary>空数据提示文本，默认“暂无数据”。</summary>
    [DefaultValue("暂无数据")]
    public string EmptyText
    {
        get => _emptyText;
        set
        {
            _emptyText = value ?? string.Empty;
            Invalidate();
        }
    }

    private string _emptyText = "暂无数据";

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
        ArgumentNullException.ThrowIfNull(nodes);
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
        ArgumentNullException.ThrowIfNull(node);
        SelectedNode = node;
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>展开指定节点；需要懒加载时先异步加载子节点。</summary>
    /// <param name="node">目标节点。</param>
    /// <returns>展开完成的任务。</returns>
    public async Task ExpandNodeAsync(ElTreeNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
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
    }

    /// <summary>设置节点勾选状态（按 <see cref="CheckStrictly"/> 决定是否级联子节点）。</summary>
    /// <param name="node">目标节点。</param>
    /// <param name="isChecked">是否勾选。</param>
    public void SetChecked(ElTreeNode node, bool isChecked)
    {
        ArgumentNullException.ThrowIfNull(node);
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
    }

    /// <summary>按值集合批量设置勾选状态（先全部清除再按值勾选）。</summary>
    /// <param name="keys">要勾选的节点值集合。</param>
    public void SetCheckedKeys(IEnumerable<object?> keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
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
    }

    /// <summary>切换节点勾选状态。</summary>
    /// <param name="node">目标节点。</param>
    public void ToggleCheck(ElTreeNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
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
        ArgumentNullException.ThrowIfNull(node);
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
    }

    /// <summary>展开指定节点。</summary>
    /// <param name="node">节点。</param>
    public void ExpandNode(ElTreeNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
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
        ArgumentNullException.ThrowIfNull(node);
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
        ArgumentNullException.ThrowIfNull(node);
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
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);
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
    }

    /// <inheritdoc />
    protected override void OnThemeChanged()
    {
        Invalidate();
        base.OnThemeChanged();
    }

    /// <inheritdoc />
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        ClampScroll();
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        ScrollBy(e.Delta > 0 ? -3 : 3);
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var index = HitTestRow(e.Y);
        if (_dragging)
        {
            UpdateDragTarget(e.X, e.Y);
            return;
        }

        if (index != _hoverIndex)
        {
            _hoverIndex = index;
            _hoverNode = index >= 0 && index < _visible.Count ? _visible[index].Node : null;
            _hoverOnCheckbox = IsOnCheckbox(e.X, _hoverNode is null ? 0 : _visible[index].Depth);
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoverIndex = -1;
        _hoverNode = null;
        _hoverOnCheckbox = false;
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        Focus();
        RebuildVisible();
        var index = HitTestRow(e.Y);
        if (index < 0 || index >= _visible.Count)
        {
            return;
        }

        var node = _visible[index].Node;
        if (!Draggable || (AllowDrag is not null && !AllowDrag(node)))
        {
            return;
        }

        var args = new ElTreeNodeDragEventArgs(node, null, ElTreeDropType.Inner);
        NodeDragStart?.Invoke(this, args);
        if (args.Cancel)
        {
            return;
        }

        _dragSource = node;
        _dragTarget = null;
        _dragging = true;
        Capture = true;
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        if (_dragging)
        {
            FinishDrag();
            return;
        }

        if (!Enabled)
        {
            return;
        }

        RebuildVisible();
        var index = HitTestRow(e.Y);
        if (index < 0 || index >= _visible.Count)
        {
            return;
        }

        var (node, depth, _) = _visible[index];
        if (IsOnCheckbox(e.X, depth) && Checkable && !node.Disabled)
        {
            ToggleCheck(node);
            return;
        }

        if (IsOnChevron(e.X, depth) && node.HasChildren)
        {
            ToggleNode(node);
            return;
        }

        if (node.Disabled)
        {
            return;
        }

        SelectNode(node);
        if (CheckOnClickNode && Checkable)
        {
            ToggleCheck(node);
        }
        else if (ExpandOnClickNode && node.HasChildren)
        {
            // 点击行只展开不折叠（折叠由箭头负责），与 WPF ElTree 的 ExpandNodeAsync 语义一致。
            ExpandNode(node);
        }
    }

    /// <inheritdoc />
    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        if (!Enabled || e.Button != MouseButtons.Left)
        {
            return;
        }

        RebuildVisible();
        var index = HitTestRow(e.Y);
        if (index >= 0 && index < _visible.Count && _visible[index].Node.HasChildren)
        {
            ToggleNode(_visible[index].Node);
        }
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!Enabled || Nodes.Count == 0)
        {
            return;
        }

        RebuildVisible();
        if (_visible.Count == 0)
        {
            return;
        }

        var currentIndex = _selectedNode is null ? -1 : _visible.FindIndex(v => ReferenceEquals(v.Node, _selectedNode));
        var nextIndex = currentIndex;
        switch (e.KeyCode)
        {
            case Keys.Down:
                nextIndex = Math.Min(_visible.Count - 1, currentIndex + 1);
                break;
            case Keys.Up:
                nextIndex = Math.Max(0, currentIndex - 1);
                break;
            case Keys.Home:
                nextIndex = 0;
                break;
            case Keys.End:
                nextIndex = _visible.Count - 1;
                break;
            case Keys.Space:
                if (Checkable && currentIndex >= 0)
                {
                    ToggleCheck(_visible[currentIndex].Node);
                    e.Handled = true;
                    return;
                }

                break;
            case Keys.Right:
                if (currentIndex >= 0)
                {
                    var (node, _, _) = _visible[currentIndex];
                    if (node.HasChildren && !node.IsExpanded)
                    {
                        ExpandNode(node);
                        e.Handled = true;
                        return;
                    }

                    if (node.IsExpanded && currentIndex + 1 < _visible.Count)
                    {
                        nextIndex = currentIndex + 1;
                    }
                }

                break;
            case Keys.Left:
                if (currentIndex >= 0)
                {
                    var (node, _, parent) = _visible[currentIndex];
                    if (node.HasChildren && node.IsExpanded)
                    {
                        CollapseNode(node);
                        e.Handled = true;
                        return;
                    }

                    if (parent is not null)
                    {
                        nextIndex = _visible.FindIndex(v => ReferenceEquals(v.Node, parent));
                    }
                }

                break;
            default:
                return;
        }

        if (nextIndex >= 0 && nextIndex < _visible.Count && nextIndex != currentIndex)
        {
            var target = _visible[nextIndex].Node;
            if (!target.Disabled)
            {
                SelectedNode = target;
                EnsureVisible(nextIndex);
            }

            e.Handled = true;
        }
        else if (e.KeyCode is Keys.Left or Keys.Right)
        {
            e.Handled = true;
        }
    }

    /// <inheritdoc />
    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Up or Keys.Down or Keys.Left or Keys.Right or Keys.Home or Keys.End or Keys.Space || base.IsInputKey(keyData);

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        g.Clear(theme.Color("BgBase"));
        RebuildVisible();
        var scale = DpiScale;
        var rowHeight = RowHeight;
        using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, scale);
        if (_visible.Count == 0)
        {
            ElPainter.DrawText(
                g,
                EmptyText,
                Rectangle.Round(bounds),
                font,
                theme.Color("TextPlaceholder"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            return;
        }

        var contentHeight = _visible.Count * rowHeight;
        var maxScroll = Math.Max(0, (int)Math.Ceiling((double)contentHeight - bounds.Height));
        _scrollOffset = Math.Clamp(_scrollOffset, 0, maxScroll);
        var state = g.Save();
        g.SetClip(bounds);
        var padLeft = ScaleF(8f);
        var indent = ScaleF(Indent);
        var chevron = ScaleF(18f);
        var gap = ScaleF(4f);
        var checkBox = ScaleF(16f);
        var checkGap = ScaleF(6f);
        using var linePen = new Pen(theme.Color("BorderLight"), 1f);

        if (ShowLine && _visible.Count > 0)
        {
            for (var i = 0; i < _visible.Count; i++)
            {
                var (_, depth, _) = _visible[i];
                if (depth == 0)
                {
                    continue;
                }

                var rowTop = bounds.Y + i * rowHeight - _scrollOffset;
                var x = padLeft + depth * indent - chevron / 2f - gap;
                g.DrawLine(linePen, x, rowTop, x, rowTop + rowHeight);
            }
        }

        for (var i = 0; i < _visible.Count; i++)
        {
            var rowTop = bounds.Y + i * rowHeight - _scrollOffset;
            if (rowTop + rowHeight < bounds.Top || rowTop > bounds.Bottom)
            {
                continue;
            }

            var (node, depth, _) = _visible[i];
            var rowRect = new RectangleF(bounds.X + ScaleF(4f), rowTop + ScaleF(1f), Math.Max(0, bounds.Width - ScaleF(8f)), rowHeight - ScaleF(2f));
            var selected = ReferenceEquals(node, _selectedNode);
            if (selected)
            {
                ElPainter.FillRounded(g, rowRect, ScaleF(3f), theme.Color("PrimaryLight9"));
            }
            else if (i == _hoverIndex)
            {
                ElPainter.FillRounded(g, rowRect, ScaleF(3f), theme.Color("FillLight"));
            }

            var x = padLeft + depth * indent;
            if (node.HasChildren)
            {
                DrawChevron(g, theme, new RectangleF(x + (chevron - ScaleF(10f)) / 2f, rowTop + (rowHeight - ScaleF(10f)) / 2f, ScaleF(10f), ScaleF(10f)), node.IsExpanded, node.Disabled);
            }

            var textLeft = x + chevron + gap;
            if (Checkable)
            {
                var boxRect = new RectangleF(textLeft, rowTop + (rowHeight - checkBox) / 2f, checkBox, checkBox);
                DrawCheckbox(g, theme, boxRect, node);
                textLeft += checkBox + checkGap;
            }

            if (node.IsLoading)
            {
                ElPainter.DrawText(
                    g,
                    "加载中...",
                    Rectangle.Round(new RectangleF(textLeft, rowTop, Math.Max(0, bounds.Right - textLeft - ScaleF(12f)), rowHeight)),
                    font,
                    theme.Color("TextPlaceholder"),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }
            else
            {
                ElPainter.DrawText(
                    g,
                    node.Text,
                    Rectangle.Round(new RectangleF(textLeft, rowTop, Math.Max(0, bounds.Right - textLeft - ScaleF(12f)), rowHeight)),
                    font,
                    node.Disabled
                        ? theme.Color("DisabledText")
                        : selected && HighlightCurrent ? theme.Color("Primary") : theme.Color("TextRegular"),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }

            if (_dragging && ReferenceEquals(node, _dragTarget))
            {
                DrawDropIndicator(g, theme, rowRect, _dragDropType);
            }
        }

        g.Restore(state);
        DrawScrollBar(g, theme, bounds, maxScroll);

        if (Focused && ShowFocusCues && Enabled)
        {
            ElPainter.DrawFocusRing(g, RectangleF.Inflate(bounds, -1, -1), ScaleF(2f), theme.Color("Primary"), ScaleF(1.5f));
        }
    }

    private void DrawChevron(Graphics g, ElWinTheme theme, RectangleF rect, bool expanded, bool disabled)
    {
        using var pen = new Pen(
            disabled ? theme.Color("DisabledText") : theme.Color("TextSecondary"),
            Math.Max(1.5f, ScaleF(1.5f)))
        {
            StartCap = System.Drawing.Drawing2D.LineCap.Round,
            EndCap = System.Drawing.Drawing2D.LineCap.Round,
            LineJoin = System.Drawing.Drawing2D.LineJoin.Round,
        };
        var cx = rect.X + rect.Width / 2f;
        var cy = rect.Y + rect.Height / 2f;
        var hw = rect.Width * 0.32f;
        var hh = rect.Height * 0.32f;
        PointF[] points = expanded
            ? new[] { new PointF(cx - hw, cy - hh * 0.5f), new PointF(cx, cy + hh * 0.6f), new PointF(cx + hw, cy - hh * 0.5f) }
            : new[] { new PointF(cx - hw * 0.5f, cy - hh), new PointF(cx + hw * 0.6f, cy), new PointF(cx - hw * 0.5f, cy + hh) };
        g.DrawLines(pen, points);
    }

    private void DrawCheckbox(Graphics g, ElWinTheme theme, RectangleF rect, ElTreeNode node)
    {
        var radius = ScaleF(2f);
        var active = node.IsChecked || node.IsIndeterminate;
        var background = node.Disabled
            ? theme.Color("DisabledBg")
            : active ? theme.Color("Primary") : theme.Color("BgBase");
        var border = node.Disabled
            ? theme.Color("DisabledBorder")
            : active ? theme.Color("Primary") : theme.Color("Border");
        ElPainter.FillRounded(g, rect, radius, background);
        ElPainter.DrawRounded(g, rect, radius, border, ScaleF(1f));

        var mark = node.Disabled
            ? theme.Color("DisabledText")
            : theme.Color("White");
        if (node.IsChecked)
        {
            using var pen = new Pen(mark, Math.Max(1.5f, ScaleF(1.6f)))
            {
                StartCap = System.Drawing.Drawing2D.LineCap.Round,
                EndCap = System.Drawing.Drawing2D.LineCap.Round,
                LineJoin = System.Drawing.Drawing2D.LineJoin.Round,
            };
            var left = rect.X + rect.Width * 0.24f;
            var midX = rect.X + rect.Width * 0.44f;
            var right = rect.X + rect.Width * 0.76f;
            var midY = rect.Y + rect.Height * 0.55f;
            g.DrawLines(pen, new[]
            {
                new PointF(left, midY),
                new PointF(midX, rect.Y + rect.Height * 0.74f),
                new PointF(right, rect.Y + rect.Height * 0.28f),
            });
        }
        else if (node.IsIndeterminate)
        {
            using var pen = new Pen(mark, Math.Max(1.5f, ScaleF(1.6f)));
            var y = rect.Y + rect.Height / 2f;
            g.DrawLine(pen, rect.X + rect.Width * 0.26f, y, rect.Right - rect.Width * 0.26f, y);
        }
    }

    private void DrawDropIndicator(Graphics g, ElWinTheme theme, RectangleF rowRect, ElTreeDropType dropType)
    {
        using var pen = new Pen(theme.Color("Primary"), Math.Max(2f, ScaleF(2f)));
        switch (dropType)
        {
            case ElTreeDropType.Inner:
                ElPainter.FillRounded(g, rowRect, ScaleF(3f), theme.Color("PrimaryLight9"));
                ElPainter.DrawRounded(g, rowRect, ScaleF(3f), theme.Color("Primary"), ScaleF(1.5f));
                break;
            case ElTreeDropType.Before:
                g.DrawLine(pen, rowRect.Left, rowRect.Top + ScaleF(1f), rowRect.Right, rowRect.Top + ScaleF(1f));
                break;
            default:
                g.DrawLine(pen, rowRect.Left, rowRect.Bottom - ScaleF(1f), rowRect.Right, rowRect.Bottom - ScaleF(1f));
                break;
        }
    }

    private void DrawScrollBar(Graphics g, ElWinTheme theme, RectangleF bounds, int maxScroll)
    {
        if (maxScroll <= 0)
        {
            return;
        }

        var contentHeight = _visible.Count * RowHeight;
        var width = ScaleF(8f);
        var track = new RectangleF(bounds.Right - width - ScaleF(2f), bounds.Y + ScaleF(2f), width, bounds.Height - ScaleF(4f));
        ElPainter.FillRounded(g, track, width / 2f, theme.Color("FillLight"));
        var ratio = Math.Clamp(bounds.Height / contentHeight, 0f, 1f);
        var thumbHeight = Math.Max(ScaleF(24f), track.Height * ratio);
        var maxTop = Math.Max(0, track.Height - thumbHeight);
        var top = track.Y + maxTop * ((float)_scrollOffset / maxScroll);
        ElPainter.FillRounded(g, new RectangleF(track.X, top, width, thumbHeight), width / 2f, theme.Color("Border"));
    }

    private void ScrollBy(int rows)
    {
        var maxScroll = Math.Max(0, (int)Math.Ceiling((double)_visible.Count * RowHeight - Height));
        var next = Math.Clamp(_scrollOffset + rows * RowHeight, 0, maxScroll);
        if (next != _scrollOffset)
        {
            _scrollOffset = next;
            Invalidate();
        }
    }

    private void EnsureVisible(int visibleIndex)
    {
        if (visibleIndex < 0)
        {
            return;
        }

        var rowHeight = RowHeight;
        var top = visibleIndex * rowHeight;
        var bottom = top + rowHeight;
        if (top < _scrollOffset)
        {
            _scrollOffset = top;
        }
        else if (bottom > _scrollOffset + Height)
        {
            _scrollOffset = (int)(bottom - Height);
        }

        ClampScroll();
    }

    private void ClampScroll()
    {
        var maxScroll = Math.Max(0, (int)Math.Ceiling((double)_visible.Count * RowHeight - Height));
        _scrollOffset = Math.Clamp(_scrollOffset, 0, maxScroll);
    }

    private int HitTestRow(int y) => (y + _scrollOffset) / RowHeight;

    private bool IsOnChevron(int x, int depth)
    {
        var padLeft = ScaleF(8f);
        var left = padLeft + depth * ScaleF(Indent);
        return x >= left && x <= left + ScaleF(18f);
    }

    private bool IsOnCheckbox(int x, int depth)
    {
        if (!Checkable)
        {
            return false;
        }

        var left = ScaleF(8f) + depth * ScaleF(Indent) + ScaleF(18f) + ScaleF(4f);
        return x >= left && x <= left + ScaleF(16f);
    }

    private void UpdateDragTarget(int x, int y)
    {
        var index = HitTestRow(y);
        ElTreeNode? target = null;
        var dropType = ElTreeDropType.Inner;
        if (index >= 0 && index < _visible.Count)
        {
            var rowTop = index * RowHeight - _scrollOffset;
            var ratio = RowHeight <= 0 ? 0.5f : (y - rowTop) / (float)RowHeight;
            dropType = ratio < 0.25f
                ? ElTreeDropType.Before
                : ratio > 0.75f ? ElTreeDropType.After : ElTreeDropType.Inner;
            target = _visible[index].Node;
        }

        if (ReferenceEquals(target, _dragTarget) && dropType == _dragDropType)
        {
            if (target is not null && _dragSource is not null)
            {
                NodeDragOver?.Invoke(this, new ElTreeNodeDragEventArgs(_dragSource, target, dropType));
            }

            return;
        }

        if (_dragTarget is not null && _dragSource is not null)
        {
            NodeDragLeave?.Invoke(this, new ElTreeNodeDragEventArgs(_dragSource, _dragTarget, _dragDropType));
        }

        _dragTarget = target;
        _dragDropType = dropType;
        if (target is not null && _dragSource is not null)
        {
            NodeDragEnter?.Invoke(this, new ElTreeNodeDragEventArgs(_dragSource, target, dropType));
            NodeDragOver?.Invoke(this, new ElTreeNodeDragEventArgs(_dragSource, target, dropType));
        }

        Invalidate();
    }

    private void FinishDrag()
    {
        _dragging = false;
        Capture = false;
        var source = _dragSource;
        var target = _dragTarget;
        var dropType = _dragDropType;
        _dragSource = null;
        _dragTarget = null;
        if (source is null)
        {
            return;
        }

        var dropped = false;
        if (target is not null && CanDrop(source, target))
        {
            MoveNodeCore(source, target, dropType);
            NodeDrop?.Invoke(this, new ElTreeNodeDragEventArgs(source, target, dropType));
            dropped = true;
        }

        NodeDragEnd?.Invoke(this, new ElTreeNodeDragEventArgs(source, target, dropType));
        if (dropped)
        {
            RebuildVisible();
        }

        Invalidate();
    }

    private bool CanDrop(ElTreeNode source, ElTreeNode target)
    {
        if (target.Disabled || ReferenceEquals(source, target) || IsInSubtree(source, target))
        {
            return false;
        }

        return AllowNodeDrop is null || AllowNodeDrop(source, target, _dragDropType);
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

    private void MoveNodeCore(ElTreeNode source, ElTreeNode target, ElTreeDropType dropType)
    {
        if (dropType == ElTreeDropType.Inner)
        {
            Detach(source);
            target.Children.Add(source);
            target.IsExpanded = true;
            target.IsLeaf = false;
        }
        else
        {
            var siblings = FindSiblings(target);
            var sourceIndex = siblings.IndexOf(source);
            var targetIndex = siblings.IndexOf(target);
            if (sourceIndex < 0)
            {
                Detach(source);
            }

            if (sourceIndex >= 0 && sourceIndex < targetIndex)
            {
                targetIndex--;
            }

            if (sourceIndex >= 0)
            {
                siblings.Remove(source);
            }

            var insertIndex = dropType == ElTreeDropType.Before ? targetIndex : targetIndex + 1;
            siblings.Insert(Math.Clamp(insertIndex, 0, siblings.Count), source);
        }

        RecomputeCheckStates(Nodes);
        RebuildVisible();
    }

    private List<ElTreeNode> FindSiblings(ElTreeNode node)
    {
        foreach (var root in Nodes)
        {
            var siblings = FindSiblingsIn(root, node);
            if (siblings is not null)
            {
                return siblings;
            }
        }

        return Nodes.ToList();
    }

    private static List<ElTreeNode>? FindSiblingsIn(ElTreeNode root, ElTreeNode node)
    {
        if (root.Children.Contains(node))
        {
            return root.Children;
        }

        foreach (var child in root.Children)
        {
            var siblings = FindSiblingsIn(child, node);
            if (siblings is not null)
            {
                return siblings;
            }
        }

        return null;
    }

    private void Detach(ElTreeNode node)
    {
        if (Nodes.Remove(node))
        {
            return;
        }

        foreach (var root in Nodes)
        {
            if (DetachFrom(root, node))
            {
                return;
            }
        }
    }

    private static bool DetachFrom(ElTreeNode parent, ElTreeNode node)
    {
        if (parent.Children.Remove(node))
        {
            return true;
        }

        foreach (var child in parent.Children)
        {
            if (DetachFrom(child, node))
            {
                return true;
            }
        }

        return false;
    }

    private void CollapseSiblings(ElTreeNode node)
    {
        var siblings = FindSiblings(node);
        foreach (var sibling in siblings)
        {
            if (!ReferenceEquals(sibling, node) && sibling.IsExpanded)
            {
                sibling.IsExpanded = false;
            }
        }
    }

    private async Task LoadChildrenAsync(ElTreeNode node)
    {
        if (node.Children.Count > 0 || node.IsLeaf != false || _loadChildren is null || node.IsLoading)
        {
            return;
        }

        node.IsLoading = true;
        Invalidate();
        try
        {
            var children = await _loadChildren(node).ConfigureAwait(true);
            if (children is null)
            {
                return;
            }

            node.Children.Clear();
            foreach (var child in children)
            {
                if (child is not null)
                {
                    node.Children.Add(child);
                }
            }

            node.IsLeaf = node.Children.Count == 0 ? true : false;
        }
        catch (Exception)
        {
            node.IsLeaf = true;
        }
        finally
        {
            node.IsLoading = false;
        }
    }

    private void RebuildVisible()
    {
        _visible.Clear();
        var filter = _filterable ? _filterText.Trim() : string.Empty;
        if (filter.Length > 0)
        {
            foreach (var node in Nodes)
            {
                CollectFiltered(node, filter, 0, null);
            }
        }
        else
        {
            foreach (var node in Nodes)
            {
                Collect(node, 0, null);
            }
        }

        _visibleNodes.Clear();
        foreach (var entry in _visible)
        {
            entry.Node.Depth = entry.Depth;
            _visibleNodes.Add(entry.Node);
        }

        if (Checkable)
        {
            UpdateCheckedValues();
        }
    }

    private void Collect(ElTreeNode node, int depth, ElTreeNode? parent)
    {
        _visible.Add((node, depth, parent));
        if (!node.IsExpanded)
        {
            return;
        }

        foreach (var child in node.Children)
        {
            Collect(child, depth + 1, node);
        }
    }

    private bool CollectFiltered(ElTreeNode node, string filter, int depth, ElTreeNode? parent)
    {
        var selfMatches = MatchesFilter(node, filter);
        List<(ElTreeNode Node, int Depth, ElTreeNode? Parent)> matchedChildren = new();
        foreach (var child in node.Children)
        {
            if (CollectFiltered(child, filter, depth + 1, node))
            {
                // 该子树匹配，其条目已加入 _visible，移到本地暂存以便前序整体追加。
                matchedChildren.AddRange(_visible);
                _visible.Clear();
            }
        }

        if (!selfMatches && matchedChildren.Count == 0)
        {
            return false;
        }

        // 前序输出：父节点在前，随后是匹配的子孙，与 WPF ElTreeData.Flatten 一致。
        _visible.Add((node, depth, parent));
        _visible.AddRange(matchedChildren);
        if (matchedChildren.Count > 0)
        {
            // 过滤时自动展开命中路径上的祖先，与 Element Plus 行为一致。
            node.IsExpanded = true;
        }

        return true;
    }

    private bool MatchesFilter(ElTreeNode node, string filter)
    {
        if (_filterNodeMethod is not null)
        {
            return _filterNodeMethod(filter, node);
        }

        return node.Text.Contains(filter, StringComparison.OrdinalIgnoreCase);
    }

    private void RecomputeCheckStates(IEnumerable<ElTreeNode> nodes)
    {
        foreach (var node in nodes)
        {
            if (node.Children.Count == 0)
            {
                node.IsIndeterminate = false;
                continue;
            }

            RecomputeCheckStates(node.Children);
            var all = node.Children.All(c => c.IsChecked);
            var none = node.Children.All(c => !c.IsChecked);
            if (all)
            {
                node.IsChecked = true;
                node.IsIndeterminate = false;
            }
            else if (none)
            {
                node.IsChecked = false;
                node.IsIndeterminate = false;
            }
            else
            {
                node.IsChecked = false;
                node.IsIndeterminate = true;
            }
        }
    }

    private static void SetCheckedRecursive(ElTreeNode node, bool isChecked)
    {
        node.IsChecked = isChecked;
        node.IsIndeterminate = false;
        foreach (var child in node.Children)
        {
            SetCheckedRecursive(child, isChecked);
        }
    }

    private void UpdateCheckedValues()
    {
        _checkedValues.Clear();
        foreach (var node in EnumerateNodes(Nodes))
        {
            if (node.IsChecked && !node.Disabled)
            {
                _checkedValues.Add(GetNodeKey(node));
            }
        }
    }

    private object? GetNodeKey(ElTreeNode node)
    {
        if (!string.IsNullOrWhiteSpace(_nodeKey) && node.Data is not null)
        {
            var resolved = ElTable.ResolvePath(node.Data, _nodeKey);
            if (resolved is not null)
            {
                return resolved;
            }
        }

        if (_props is not null && node.Data is not null)
        {
            var resolved = ElTable.ResolvePath(node.Data, _props.Value);
            if (resolved is not null)
            {
                return resolved;
            }
        }

        return node.EffectiveValue;
    }

    private object? GetNodeValue(object key) => key;

    private ElTreeNode? FindNode(object? value)
    {
        if (value is null)
        {
            return null;
        }

        foreach (var node in EnumerateNodes(Nodes))
        {
            if (Equals(GetNodeKey(node), value))
            {
                return node;
            }
        }

        return null;
    }

    private ElTreeNode CreateNode(object item) => CreateNode(item, _props ?? new ElTreeProps());

    /// <summary>按字段映射把任意数据项转换为树节点（供 <see cref="ElTreeSelect"/> 复用）。</summary>
    internal static ElTreeNode CreateNode(object item, ElTreeProps props)
    {
        var label = ElTable.ResolvePath(item, props.Label)?.ToString() ?? string.Empty;
        var node = new ElTreeNode(label)
        {
            Data = item,
            Value = ElTable.ResolvePath(item, props.Value),
        };

        if (ElTable.ResolvePath(item, props.Disabled) is bool disabled)
        {
            node.Disabled = disabled;
        }

        if (ElTable.ResolvePath(item, props.IsLeaf) is bool isLeaf)
        {
            node.IsLeaf = isLeaf;
        }

        if (ElTable.ResolvePath(item, props.Children) is IEnumerable children)
        {
            foreach (var child in children)
            {
                if (child is not null)
                {
                    node.Children.Add(CreateNode(child, props));
                }
            }
        }

        return node;
    }

    internal static IEnumerable<ElTreeNode> EnumerateNodes(IEnumerable<ElTreeNode> nodes)
    {
        foreach (var node in nodes)
        {
            yield return node;
            foreach (var child in EnumerateNodes(node.Children))
            {
                yield return child;
            }
        }
    }

    private static void ExpandRecursive(ElTreeNode node)
    {
        if (!node.HasChildren)
        {
            return;
        }

        node.IsExpanded = true;
        foreach (var child in node.Children)
        {
            ExpandRecursive(child);
        }
    }

    /// <summary>递归展开节点及其所有后代（供 <see cref="ElTreeSelect"/> 复用）。</summary>
    internal static void ExpandRecursivePublic(ElTreeNode node) => ExpandRecursive(node);

    private static void CollapseRecursive(ElTreeNode node)
    {
        node.IsExpanded = false;
        foreach (var child in node.Children)
        {
            CollapseRecursive(child);
        }
    }

    private void OnNodesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        RebuildVisible();
        ApplyPendingDefaults();
        ApplyPendingCurrentNodeKey();
        Invalidate();
    }

    /// <summary>把待应用的 <see cref="DefaultExpandAll"/> / <see cref="DefaultExpandedKeys"/> / <see cref="DefaultCheckedKeys"/>
    /// 落到实际节点（节点尚未加入时保持挂起，由 <see cref="OnNodesChanged"/> 重试）。</summary>
    private void ApplyPendingDefaults()
    {
        if (_defaultExpandAll)
        {
            foreach (var node in EnumerateNodes(Nodes))
            {
                if (node.Children.Count > 0)
                {
                    node.IsExpanded = true;
                }
            }
        }

        if (_defaultExpandedKeys is not null)
        {
            var keys = _defaultExpandedKeys.ToList();
            foreach (var node in EnumerateNodes(Nodes))
            {
                if (keys.Any(k => Equals(k, GetNodeKey(node))))
                {
                    node.IsExpanded = true;
                }
            }
        }

        if (_defaultCheckedKeys is not null)
        {
            var keys = _defaultCheckedKeys.ToList();
            foreach (var node in EnumerateNodes(Nodes))
            {
                if (keys.Any(k => Equals(k, GetNodeKey(node))))
                {
                    SetChecked(node, true);
                }
            }
        }
    }

    private int RowHeight => ScaleDip(30);
}
