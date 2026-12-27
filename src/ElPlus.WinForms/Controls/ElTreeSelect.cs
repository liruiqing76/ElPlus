using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 树形选择器，对应 Element Plus 的 <c>el-tree-select</c>。
/// 自绘选择框，点击后经 <see cref="ElWinOverlayManager"/> 展开树形下拉浮层；
/// 支持单选 / 多选、勾选框、标签折叠、可清空、过滤、远程搜索、懒加载与允许新建节点。
/// </summary>
public class ElTreeSelect : ElControlBase
{
    private readonly ObservableCollection<ElTreeNode> _nodes = new();
    private ElTreeNode? _selectedNode;
    private string _placeholder = string.Empty;
    private bool _dropdownOpen;
    private ElTree? _activeTree;
    private Dictionary<ElTreeNode, ElTreeNode>? _cloneMap;
    private ElTreeNode? _createNode;

    private bool _multiple;
    private bool _showCheckbox;
    private bool _checkStrictly;
    private bool _accordion;
    private bool _defaultExpandAll;
    private bool _expandOnClickNode = true;
    private bool _filterable;
    private bool _clearable;
    private bool _collapseTags;
    private bool _allowCreate;
    private int _multipleLimit;
    private string _filterText = string.Empty;
    private string _emptyText = string.Empty;
    private IList _selectedValues = new List<object?>();
    private IEnumerable? _itemsSource;
    private ElTreeSelectProps? _props;
    private Func<string, ElTreeNode, bool>? _filterNodeMethod;
    private Func<ElTreeNode, Task<IEnumerable<ElTreeNode>>>? _loadChildren;
    private Func<string, Task<IEnumerable<ElTreeNode>>>? _remoteMethod;
    private int _remoteDebounce;
    private System.Windows.Forms.Timer? _remoteTimer;
    private int _remoteVersion;

    /// <summary>初始化树形选择器。</summary>
    public ElTreeSelect()
    {
        Size = new Size(220, 32);
        AccessibleRole = AccessibleRole.ComboBox;
    }

    /// <summary>根节点集合。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ObservableCollection<ElTreeNode> Nodes => _nodes;

    /// <summary>当前选中节点（单选模式下有效），默认 null；设置时触发 <see cref="SelectedNodeChanged"/>。</summary>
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
            if (!Multiple)
            {
                _selectedValues = new List<object?> { value?.EffectiveValue };
            }

            Invalidate();
            SelectedNodeChanged?.Invoke(this, EventArgs.Empty);
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>当前选中值（单选），未选中时为 null；赋值会按节点值匹配并选中对应节点。</summary>
    [DefaultValue(null)]
    public object? SelectedValue
    {
        get => Multiple
            ? (_selectedValues.Count > 0 ? _selectedValues[0] : null)
            : _selectedNode?.EffectiveValue;
        set
        {
            if (Multiple)
            {
                SelectedValues = value is null ? new List<object?>() : new List<object?> { value };
                return;
            }

            SelectedNode = FindByValue(_nodes, value);
        }
    }

    /// <summary>
    /// 多选模式下的已选值集合，默认空集合。
    /// 赋值后会按值匹配节点并刷新显示文本 / 标签。
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IList? SelectedValues
    {
        get => _selectedValues;
        set
        {
            _selectedValues = value ?? new List<object?>();
            _selectedNode = _selectedValues.Count > 0 ? FindByValue(_nodes, _selectedValues[0]) : null;
            Invalidate();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>选择框显示文本：单选为节点标签，多选为标签拼接（启用 <see cref="CollapseTags"/> 时折叠为“首项 +N”），默认空字符串。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string DisplayText
    {
        get
        {
            if (!Multiple)
            {
                return _selectedNode?.Text ?? string.Empty;
            }

            var labels = SelectedLabels;
            if (labels.Count == 0)
            {
                return string.Empty;
            }

            return string.Join("，", labels);
        }
    }

    /// <summary>当前选中项的标签集合；多选且启用 <see cref="CollapseTags"/> 时折叠为“首项 +N”，默认空集合。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<string> SelectedLabels
    {
        get
        {
            var labels = new List<string>();
            if (!Multiple)
            {
                if (_selectedNode is not null)
                {
                    labels.Add(_selectedNode.Text);
                }

                return labels;
            }

            foreach (var value in _selectedValues)
            {
                var node = FindByValue(_nodes, value);
                labels.Add(node?.Text ?? value?.ToString() ?? string.Empty);
            }

            if (CollapseTags && labels.Count > 1)
            {
                return new List<string> { labels[0], $"+{labels.Count - 1}" };
            }

            return labels;
        }
    }

    /// <summary>当前是否存在选中项，默认 false。</summary>
    [Browsable(false)]
    public bool HasSelection => Multiple ? _selectedValues.Count > 0 : _selectedNode is not null;

    /// <summary>是否多选，默认 false。</summary>
    [DefaultValue(false)]
    public bool Multiple
    {
        get => _multiple;
        set
        {
            if (_multiple == value)
            {
                return;
            }

            _multiple = value;
            if (!value)
            {
                _selectedValues = new List<object?> { _selectedNode?.EffectiveValue };
            }
            else if (_selectedNode is not null)
            {
                _selectedValues = new List<object?> { _selectedNode.EffectiveValue };
            }

            Invalidate();
        }
    }

    /// <summary>多选时是否显示勾选框，默认 false。</summary>
    [DefaultValue(false)]
    public bool ShowCheckbox
    {
        get => _showCheckbox;
        set => _showCheckbox = value;
    }

    /// <summary>勾选时父子是否不级联，默认 false（级联）。</summary>
    [DefaultValue(false)]
    public bool CheckStrictly
    {
        get => _checkStrictly;
        set => _checkStrictly = value;
    }

    /// <summary>多选时最多可选数量，默认 0 表示不限。</summary>
    [DefaultValue(0)]
    public int MultipleLimit
    {
        get => _multipleLimit;
        set => _multipleLimit = Math.Max(0, value);
    }

    /// <summary>多选标签过多时是否折叠为“首项 +N”，默认 false。</summary>
    [DefaultValue(false)]
    public bool CollapseTags
    {
        get => _collapseTags;
        set
        {
            _collapseTags = value;
            Invalidate();
        }
    }

    /// <summary>是否显示清空按钮（有选中项且悬停时），默认 false。</summary>
    [DefaultValue(false)]
    public bool Clearable
    {
        get => _clearable;
        set
        {
            _clearable = value;
            Invalidate();
        }
    }

    /// <summary>下拉树是否启用过滤，默认 false。</summary>
    [DefaultValue(false)]
    public bool Filterable
    {
        get => _filterable;
        set => _filterable = value;
    }

    /// <summary>过滤关键字，默认空字符串；启用 <see cref="Filterable"/> 时下发到下拉树。</summary>
    [DefaultValue("")]
    public string FilterText
    {
        get => _filterText;
        set
        {
            _filterText = value ?? string.Empty;
            if (_activeTree is not null)
            {
                _activeTree.FilterText = _filterText;
            }

            ScheduleRemote();
        }
    }

    /// <summary>过滤判定方法（关键字 + 节点），默认 null（按标签包含关键字匹配）。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<string, ElTreeNode, bool>? FilterNodeMethod
    {
        get => _filterNodeMethod;
        set => _filterNodeMethod = value;
    }

    /// <summary>下拉树的空数据提示，默认取 <see cref="ElWinLocale"/> 对应文案（中文为“无数据”）。</summary>
    [DefaultValue("")]
    public string EmptyText
    {
        get => _emptyText.Length > 0 ? _emptyText : ElWinLocale.Current.NoDataText;
        set => _emptyText = value ?? string.Empty;
    }

    /// <summary>打开下拉时是否展开全部节点，默认 false。</summary>
    [DefaultValue(false)]
    public bool DefaultExpandAll
    {
        get => _defaultExpandAll;
        set => _defaultExpandAll = value;
    }

    /// <summary>下拉树是否为手风琴模式，默认 false。</summary>
    [DefaultValue(false)]
    public bool Accordion
    {
        get => _accordion;
        set => _accordion = value;
    }

    /// <summary>下拉树中点击节点是否展开，默认 true。</summary>
    [DefaultValue(true)]
    public bool ExpandOnClickNode
    {
        get => _expandOnClickNode;
        set => _expandOnClickNode = value;
    }

    /// <summary>允许把过滤关键字作为新节点创建（需配合 <see cref="Filterable"/> 与 <see cref="FilterText"/>），默认 false。</summary>
    [DefaultValue(false)]
    public bool AllowCreate
    {
        get => _allowCreate;
        set => _allowCreate = value;
    }

    /// <summary>字段映射（标签 / 子节点 / 禁用 / 叶子 / 值），默认 null。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ElTreeSelectProps? Props
    {
        get => _props;
        set => _props = value;
    }

    /// <summary>外部数据源；赋值后按 <see cref="Props"/> 映射为树节点，默认 null。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IEnumerable? ItemsSource
    {
        get => _itemsSource;
        set
        {
            _itemsSource = value;
            LoadItemsSource();
        }
    }

    /// <summary>懒加载子节点回调（节点首次展开时调用），默认 null。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<ElTreeNode, Task<IEnumerable<ElTreeNode>>>? LoadChildren
    {
        get => _loadChildren;
        set => _loadChildren = value;
    }

    /// <summary>远程搜索回调（参数为过滤关键字，返回根节点集合），默认 null。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<string, Task<IEnumerable<ElTreeNode>>>? RemoteMethod
    {
        get => _remoteMethod;
        set => _remoteMethod = value;
    }

    /// <summary>远程搜索防抖毫秒数，默认 0（不防抖）。</summary>
    [DefaultValue(0)]
    public int RemoteDebounce
    {
        get => _remoteDebounce;
        set => _remoteDebounce = Math.Max(0, value);
    }

    /// <summary>占位文本，默认取 <see cref="ElWinLocale"/> 对应文案（中文为“请选择”）。</summary>
    [DefaultValue("")]
    public string Placeholder
    {
        get => _placeholder.Length > 0 ? _placeholder : ElWinLocale.Current.SelectPlaceholderText;
        set
        {
            _placeholder = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>下拉浮层是否处于打开状态。</summary>
    [Browsable(false)]
    public bool IsDropdownOpen => _dropdownOpen;

    /// <summary>选中节点变化时触发（兼容既有 API）。</summary>
    public event EventHandler? SelectedNodeChanged;

    /// <summary>选中项变化时触发。</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>清空全部选中项。</summary>
    public void ClearSelection()
    {
        if (!HasSelection)
        {
            return;
        }

        _selectedNode = null;
        _selectedValues = new List<object?>();
        Invalidate();
        SelectedNodeChanged?.Invoke(this, EventArgs.Empty);
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>打开或关闭树形下拉浮层。</summary>
    public void ToggleDropdown()
    {
        if (!Enabled)
        {
            return;
        }

        if (_dropdownOpen)
        {
            ElWinOverlayManager.HideDropdown();
            return;
        }

        if (!IsHandleCreated || FindForm() is null || _nodes.Count == 0)
        {
            return;
        }

        var tree = CreateTree();
        _cloneMap = new Dictionary<ElTreeNode, ElTreeNode>();
        _createNode = null;
        foreach (var node in _nodes)
        {
            tree.Nodes.Add(CloneNode(node));
        }

        if (DefaultExpandAll)
        {
            tree.ExpandAll();
        }
        else if (_selectedNode is not null)
        {
            ExpandTo(tree, _selectedNode);
        }

        tree.NodeSelected += OnTreeNodeSelected;
        tree.CheckedChanged += OnTreeCheckedChanged;
        _activeTree = tree;
        _dropdownOpen = true;
        Invalidate();
        ElWinOverlayManager.ShowDropdown(this, tree, Width, OnDropdownClosed);
    }

    /// <summary>关闭树形下拉浮层（若当前由本控件打开）。</summary>
    public void CloseDropdown()
    {
        if (_dropdownOpen)
        {
            ElWinOverlayManager.HideDropdown();
        }
    }

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Height = ScaleDip((float)Theme.ControlHeight(EffectiveSize));
    }

    /// <inheritdoc />
    protected override void OnControlSizeChanged()
    {
        if (IsHandleCreated && !IsDisposed)
        {
            Height = ScaleDip((float)Theme.ControlHeight(EffectiveSize));
        }
    }

    /// <inheritdoc />
    protected override void OnThemeChanged()
    {
        Invalidate();
        base.OnThemeChanged();
    }

    /// <inheritdoc />
    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        if (!Enabled)
        {
            CloseDropdown();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!Enabled || e.Button != MouseButtons.Left)
        {
            return;
        }

        if (Clearable && HasSelection && IsOnClear(e.X))
        {
            ClearSelection();
            return;
        }

        ToggleDropdown();
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!Enabled)
        {
            return;
        }

        if (e.KeyCode is Keys.Enter or Keys.Space or Keys.Down)
        {
            ToggleDropdown();
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Escape && _dropdownOpen)
        {
            CloseDropdown();
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Delete && Clearable && HasSelection)
        {
            ClearSelection();
            e.Handled = true;
        }
    }

    /// <inheritdoc />
    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Enter or Keys.Space or Keys.Down or Keys.Delete || base.IsInputKey(keyData);

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
        var focused = Focused || _dropdownOpen;
        var background = !Enabled ? theme.Color("DisabledBg") : theme.Color("BgBase");
        var border = !Enabled
            ? theme.Color("DisabledBorder")
            : focused ? theme.Color("Primary") : IsHover ? theme.Color("BorderLight") : theme.Color("Border");
        ElPainter.FillRounded(g, bounds, radius, background);
        ElPainter.DrawRounded(g, bounds, radius, border, focused ? ScaleF(1.5f) : 1f);

        var padding = theme.InputPadding(EffectiveSize);
        var left = bounds.X + ScaleDip((float)padding.Left);
        var arrowWidth = ScaleDip(22);
        var textRight = bounds.Right - arrowWidth;
        if (Clearable && HasSelection && (IsHover || focused))
        {
            textRight -= ScaleDip(18);
        }

        using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        if (HasSelection)
        {
            if (Multiple && !CollapseTags)
            {
                DrawTags(g, theme, font, left, textRight, bounds, radius);
            }
            else
            {
                var textRect = new Rectangle((int)left, (int)bounds.Y, Math.Max(0, (int)(textRight - left)), (int)bounds.Height);
                ElPainter.DrawText(g, DisplayText, textRect, font, theme.Color("TextRegular"), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }
        }
        else if (!string.IsNullOrEmpty(Placeholder))
        {
            var textRect = new Rectangle((int)left, (int)bounds.Y, Math.Max(0, (int)(textRight - left)), (int)bounds.Height);
            ElPainter.DrawText(g, Placeholder, textRect, font, theme.Color("TextPlaceholder"), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }

        if (Clearable && HasSelection && (IsHover || focused))
        {
            DrawClearIcon(g, theme, bounds);
        }

        var arrowRect = new RectangleF(bounds.Right - arrowWidth, bounds.Y, arrowWidth, bounds.Height);
        using var arrowFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        ElPainter.DrawText(
            g,
            _dropdownOpen ? "▴" : "▾",
            Rectangle.Round(arrowRect),
            arrowFont,
            theme.Color("TextSecondary"),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        if (focused && ShowFocusCues && Enabled)
        {
            ElPainter.DrawFocusRing(g, bounds, radius, theme.Color("Primary"), ScaleF(1.5f));
        }
    }

    private void DrawTags(Graphics g, ElWinTheme theme, Font font, float left, float right, RectangleF bounds, float radius)
    {
        var labels = SelectedLabels;
        var chipHeight = Math.Min(bounds.Height - ScaleF(8f), ScaleF(22f));
        var top = bounds.Y + (bounds.Height - chipHeight) / 2f;
        var x = left;
        var padding = ScaleF(6f);
        var gap = ScaleF(4f);
        for (var i = 0; i < labels.Count; i++)
        {
            var label = labels[i];
            var width = ElPainter.MeasureText(label, font).Width + padding * 2;
            var isOverflowChip = label.StartsWith("+", StringComparison.Ordinal);
            if (x + width > right && i > 0)
            {
                var remaining = labels.Count - i;
                var overflow = $"+{remaining}";
                var overflowWidth = ElPainter.MeasureText(overflow, font).Width + padding * 2;
                ElPainter.FillRounded(g, new RectangleF(x, top, Math.Max(0, right - x - gap), chipHeight), radius, theme.Color("FillLight"));
                ElPainter.DrawText(g, overflow, Rectangle.Round(new RectangleF(x, top, Math.Max(0, right - x), chipHeight)), font, theme.Color("TextRegular"), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
                return;
            }

            ElPainter.FillRounded(g, new RectangleF(x, top, width, chipHeight), radius, theme.Color("FillLight"));
            ElPainter.DrawText(g, label, Rectangle.Round(new RectangleF(x + padding, top, width - padding * 2, chipHeight)), font, theme.Color("TextRegular"), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            x += width + gap;
            if (isOverflowChip)
            {
                return;
            }
        }
    }

    private void DrawClearIcon(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var center = new PointF(bounds.Right - ScaleF(30f), bounds.Y + bounds.Height / 2f);
        var r = ScaleF(5f);
        using var pen = new Pen(theme.Color("TextPlaceholder"), Math.Max(1.2f, ScaleF(1.3f)))
        {
            StartCap = System.Drawing.Drawing2D.LineCap.Round,
            EndCap = System.Drawing.Drawing2D.LineCap.Round,
        };
        g.DrawLine(pen, center.X - r, center.Y - r, center.X + r, center.Y + r);
        g.DrawLine(pen, center.X + r, center.Y - r, center.X - r, center.Y + r);
    }

    private bool IsOnClear(int x) => x >= Width - ScaleDip(40) && x <= Width - ScaleDip(22);

    private ElTree CreateTree()
    {
        return new ElTree
        {
            ShowLine = true,
            Checkable = Multiple && ShowCheckbox,
            CheckStrictly = CheckStrictly,
            Accordion = Accordion,
            ExpandOnClickNode = ExpandOnClickNode,
            Filterable = Filterable,
            FilterText = _filterText,
            FilterNodeMethod = _filterNodeMethod,
            EmptyText = EmptyText,
            LoadChildren = _loadChildren,
        };
    }

    private void LoadItemsSource()
    {
        if (_itemsSource is null)
        {
            return;
        }

        var props = new ElTreeProps
        {
            Label = _props?.Label ?? "Label",
            Children = _props?.Children ?? "Children",
            Disabled = _props?.Disabled ?? "IsDisabled",
            IsLeaf = _props?.IsLeaf ?? "IsLeaf",
            Value = _props?.Value ?? "Value",
        };
        _nodes.Clear();
        foreach (var item in _itemsSource)
        {
            if (item is ElTreeNode node)
            {
                _nodes.Add(node);
            }
            else if (item is not null)
            {
                _nodes.Add(ElTree.CreateNode(item, props));
            }
        }

        if (_defaultExpandAll)
        {
            foreach (var node in _nodes)
            {
                ElTree.ExpandRecursivePublic(node);
            }
        }

        Invalidate();
    }

    private void ExpandTo(ElTree tree, ElTreeNode original)
    {
        foreach (var node in ElTree.EnumerateNodes(tree.Nodes))
        {
            if (_cloneMap is not null && _cloneMap.TryGetValue(node, out var source) && ReferenceEquals(source, original))
            {
                node.IsExpanded = true;
                return;
            }
        }
    }

    private void ScheduleRemote()
    {
        if (_remoteMethod is null)
        {
            return;
        }

        if (_remoteTimer is null)
        {
            _remoteTimer = new System.Windows.Forms.Timer();
            _remoteTimer.Tick += OnRemoteTick;
        }

        _remoteTimer.Stop();
        _remoteTimer.Interval = Math.Max(1, _remoteDebounce);
        _remoteTimer.Start();
    }

    private async void OnRemoteTick(object? sender, EventArgs e)
    {
        _remoteTimer?.Stop();
        if (_remoteMethod is null)
        {
            return;
        }

        var version = ++_remoteVersion;
        try
        {
            var result = await _remoteMethod(_filterText).ConfigureAwait(true);
            if (version != _remoteVersion || result is null)
            {
                return;
            }

            _nodes.Clear();
            foreach (var node in result)
            {
                if (node is not null)
                {
                    _nodes.Add(node);
                }
            }

            if (_dropdownOpen)
            {
                CloseDropdown();
                ToggleDropdown();
            }
        }
        catch (Exception)
        {
            // 远程搜索失败时保留上一次结果，交由调用方重试。
        }
    }

    private ElTreeNode CloneNode(ElTreeNode source)
    {
        var clone = new ElTreeNode(source.Text)
        {
            Value = source.Value,
            IsExpanded = source.IsExpanded,
            Disabled = source.Disabled,
            IsChecked = source.IsChecked,
            IsLeaf = source.IsLeaf,
            Data = source,
        };
        foreach (var child in source.Children)
        {
            clone.Children.Add(CloneNode(child));
        }

        _cloneMap![clone] = source;
        return clone;
    }

    private static ElTreeNode? FindByValue(IEnumerable<ElTreeNode> nodes, object? value)
    {
        foreach (var node in nodes)
        {
            if (Equals(node.EffectiveValue, value))
            {
                return node;
            }

            var nested = FindByValue(node.Children, value);
            if (nested is not null)
            {
                return nested;
            }
        }

        return null;
    }

    private void OnTreeNodeSelected(object? sender, ElTreeNodeEventArgs e)
    {
        if (_cloneMap is null || !_cloneMap.TryGetValue(e.Node, out var original))
        {
            return;
        }

        if (AllowCreate && ReferenceEquals(e.Node, _createNode))
        {
            var text = _filterText.Trim();
            var created = new ElTreeNode(text) { Value = text };
            _nodes.Add(created);
            ApplySelection(created);
            ElWinOverlayManager.HideDropdown();
            return;
        }

        if (Multiple && !ShowCheckbox)
        {
            ToggleValue(original);
            return;
        }

        if (!Multiple && !e.Node.HasChildren)
        {
            ApplySelection(original);
            ElWinOverlayManager.HideDropdown();
        }
    }

    private void ApplySelection(ElTreeNode original)
    {
        if (Multiple)
        {
            _selectedValues = new List<object?> { original.EffectiveValue };
            _selectedNode = original;
            Invalidate();
            SelectedNodeChanged?.Invoke(this, EventArgs.Empty);
            SelectionChanged?.Invoke(this, EventArgs.Empty);
            return;
        }

        SelectedNode = original;
    }

    private void ToggleValue(ElTreeNode original)
    {
        var list = new List<object?>(_selectedValues.Cast<object?>());
        var value = original.EffectiveValue;
        var existing = list.FindIndex(v => Equals(v, value));
        if (existing >= 0)
        {
            list.RemoveAt(existing);
        }
        else
        {
            if (MultipleLimit > 0 && list.Count >= MultipleLimit)
            {
                return;
            }

            list.Add(value);
        }

        _selectedValues = list;
        _selectedNode = list.Count > 0 ? FindByValue(_nodes, list[0]) : null;
        Invalidate();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnTreeCheckedChanged(object? sender, EventArgs e)
    {
        if (_activeTree is null)
        {
            return;
        }

        var list = new List<object?>(_activeTree.CheckedValues);
        if (MultipleLimit > 0 && list.Count > MultipleLimit)
        {
            list = list.Take(MultipleLimit).ToList();
        }

        _selectedValues = list;
        _selectedNode = list.Count > 0 ? FindByValue(_nodes, list[0]) : null;
        Invalidate();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnDropdownClosed()
    {
        if (_activeTree is not null)
        {
            _activeTree.NodeSelected -= OnTreeNodeSelected;
            _activeTree.CheckedChanged -= OnTreeCheckedChanged;
            _activeTree = null;
        }

        _cloneMap = null;
        _createNode = null;
        _dropdownOpen = false;
        Invalidate();
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_dropdownOpen)
            {
                CloseDropdown();
            }

            if (_remoteTimer is not null)
            {
                _remoteTimer.Stop();
                _remoteTimer.Tick -= OnRemoteTick;
                _remoteTimer.Dispose();
                _remoteTimer = null;
            }
        }

        base.Dispose(disposing);
    }
}
