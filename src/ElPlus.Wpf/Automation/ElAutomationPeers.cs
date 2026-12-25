using System.Windows.Automation;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;

namespace ElPlus;

/// <summary>轻量元素提供程序：为无独立可视元素的单元格 / 行暴露名称与类型。</summary>
internal sealed class ElSimpleElementProvider : IRawElementProviderSimple
{
    private readonly string _name;
    private readonly AutomationControlType _controlType;

    public ElSimpleElementProvider(string name, AutomationControlType controlType = AutomationControlType.DataItem)
    {
        _name = name;
        _controlType = controlType;
    }

    /// <summary>提供程序选项。</summary>
    public ProviderOptions ProviderOptions => ProviderOptions.ServerSideProvider;

    /// <summary>宿主原始元素提供程序（无独立窗口，返回 null）。</summary>
    public IRawElementProviderSimple? HostRawElementProvider => null;

    /// <summary>不支持任何控件模式。</summary>
    /// <param name="patternId">模式标识。</param>
    public object? GetPatternProvider(int patternId) => null;

    /// <summary>返回名称与控件类型属性。</summary>
    /// <param name="propertyId">自动化属性标识。</param>
    public object? GetPropertyValue(int propertyId) =>
        propertyId switch
        {
            var id when id == AutomationElementIdentifiers.NameProperty.Id => _name,
            var id when id == AutomationElementIdentifiers.ControlTypeProperty.Id => (int)_controlType,
            _ => null,
        };
}

/// <summary>轻量自动化对等体基类：为无独立可视元素的项（菜单项、树节点、表格单元格）提供默认抽象成员实现。</summary>
internal abstract class ElSimpleAutomationPeer : AutomationPeer
{
    /// <inheritdoc />
    protected override string GetAcceleratorKeyCore() => string.Empty;

    /// <inheritdoc />
    protected override string GetAccessKeyCore() => string.Empty;

    /// <inheritdoc />
    protected override string GetAutomationIdCore() => string.Empty;

    /// <inheritdoc />
    protected override Rect GetBoundingRectangleCore() => Rect.Empty;

    /// <inheritdoc />
    protected override List<AutomationPeer>? GetChildrenCore() => null;

    /// <inheritdoc />
    protected override Point GetClickablePointCore() => new(double.NaN, double.NaN);

    /// <inheritdoc />
    protected override string GetHelpTextCore() => string.Empty;

    /// <inheritdoc />
    protected override string GetItemStatusCore() => string.Empty;

    /// <inheritdoc />
    protected override string GetItemTypeCore() => string.Empty;

    /// <inheritdoc />
    protected override AutomationPeer? GetLabeledByCore() => null;

    /// <inheritdoc />
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Custom;

    /// <inheritdoc />
    protected override AutomationOrientation GetOrientationCore() => AutomationOrientation.None;

    /// <inheritdoc />
    protected override string GetClassNameCore() => GetType().Name;

    /// <inheritdoc />
    protected override string GetNameCore() => string.Empty;

    /// <inheritdoc />
    protected override bool HasKeyboardFocusCore() => false;

    /// <inheritdoc />
    protected override bool IsContentElementCore() => true;

    /// <inheritdoc />
    protected override bool IsControlElementCore() => true;

    /// <inheritdoc />
    protected override bool IsEnabledCore() => true;

    /// <inheritdoc />
    protected override bool IsKeyboardFocusableCore() => false;

    /// <inheritdoc />
    protected override bool IsOffscreenCore() => false;

    /// <inheritdoc />
    protected override bool IsPasswordCore() => false;

    /// <inheritdoc />
    protected override bool IsRequiredForFormCore() => false;

    /// <inheritdoc />
    protected override void SetFocusCore()
    {
    }

    /// <inheritdoc />
    public override object? GetPattern(PatternInterface patternInterface) => null;
}

/// <summary><see cref="ElSelect"/> 的 UI 自动化对等体：暴露为组合框，支持展开 / 收起与只读值读取。</summary>
public sealed class ElSelectAutomationPeer : FrameworkElementAutomationPeer, IExpandCollapseProvider, IValueProvider
{
    /// <summary>初始化选择器自动化对等体。</summary>
    /// <param name="owner">所属控件。</param>
    public ElSelectAutomationPeer(ElSelect owner)
        : base(owner)
    {
    }

    private ElSelect Select => (ElSelect)Owner;

    /// <summary>下拉面板当前是否展开。</summary>
    public ExpandCollapseState ExpandCollapseState =>
        Select.IsDropDownOpen ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;

    /// <summary>当前显示文本（只读）。</summary>
    public string Value => Select.DisplayText;

    /// <summary>始终为只读。</summary>
    public bool IsReadOnly => true;

    /// <summary>展开下拉面板。</summary>
    public void Expand() => Select.IsDropDownOpen = true;

    /// <summary>收起下拉面板。</summary>
    public void Collapse() => Select.IsDropDownOpen = false;

    /// <summary>选择器不支持通过自动化写入值。</summary>
    /// <param name="value">要写入的值。</param>
    /// <exception cref="InvalidOperationException">始终抛出。</exception>
    public void SetValue(string value) =>
        throw new InvalidOperationException("选择器不支持通过自动化直接写入值。");

    /// <inheritdoc />
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ComboBox;

    /// <inheritdoc />
    protected override string GetClassNameCore() => nameof(ElSelect);

    /// <inheritdoc />
    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        if (!string.IsNullOrEmpty(name))
        {
            return name;
        }

        return string.IsNullOrEmpty(Select.DisplayText) ? Select.Placeholder ?? string.Empty : Select.DisplayText;
    }

    /// <inheritdoc />
    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface switch
        {
            PatternInterface.ExpandCollapse => this,
            PatternInterface.Value => this,
            _ => base.GetPattern(patternInterface),
        };
}

/// <summary><see cref="ElDatePicker"/> 的 UI 自动化对等体：暴露为组合框，支持展开 / 收起与只读值读取。</summary>
public sealed class ElDatePickerAutomationPeer : FrameworkElementAutomationPeer, IExpandCollapseProvider, IValueProvider
{
    /// <summary>初始化日期选择器自动化对等体。</summary>
    /// <param name="owner">所属控件。</param>
    public ElDatePickerAutomationPeer(ElDatePicker owner)
        : base(owner)
    {
    }

    private ElDatePicker Picker => (ElDatePicker)Owner;

    /// <summary>面板当前是否展开。</summary>
    public ExpandCollapseState ExpandCollapseState =>
        Picker.IsDropDownOpen ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;

    /// <summary>当前显示文本（只读）。</summary>
    public string Value => Picker.ValueText;

    /// <summary>始终为只读。</summary>
    public bool IsReadOnly => true;

    /// <summary>展开面板。</summary>
    public void Expand() => Picker.IsDropDownOpen = true;

    /// <summary>收起面板。</summary>
    public void Collapse() => Picker.IsDropDownOpen = false;

    /// <summary>日期选择器不支持通过自动化直接写入值。</summary>
    /// <param name="value">要写入的值。</param>
    /// <exception cref="InvalidOperationException">始终抛出。</exception>
    public void SetValue(string value) =>
        throw new InvalidOperationException("日期选择器不支持通过自动化直接写入值。");

    /// <inheritdoc />
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ComboBox;

    /// <inheritdoc />
    protected override string GetClassNameCore() => nameof(ElDatePicker);

    /// <inheritdoc />
    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        if (!string.IsNullOrEmpty(name))
        {
            return name;
        }

        return string.IsNullOrEmpty(Picker.ValueText) ? Picker.Placeholder ?? string.Empty : Picker.ValueText;
    }

    /// <inheritdoc />
    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface switch
        {
            PatternInterface.ExpandCollapse => this,
            PatternInterface.Value => this,
            _ => base.GetPattern(patternInterface),
        };
}

/// <summary><see cref="ElTreeSelect"/> 的 UI 自动化对等体：暴露为组合框，支持展开 / 收起与只读值读取。</summary>
public sealed class ElTreeSelectAutomationPeer : FrameworkElementAutomationPeer, IExpandCollapseProvider, IValueProvider
{
    /// <summary>初始化树形选择器自动化对等体。</summary>
    /// <param name="owner">所属控件。</param>
    public ElTreeSelectAutomationPeer(ElTreeSelect owner)
        : base(owner)
    {
    }

    private ElTreeSelect Select => (ElTreeSelect)Owner;

    /// <summary>下拉面板当前是否展开。</summary>
    public ExpandCollapseState ExpandCollapseState =>
        Select.IsDropDownOpen ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;

    /// <summary>当前显示文本（只读）。</summary>
    public string Value => Select.DisplayText;

    /// <summary>始终为只读。</summary>
    public bool IsReadOnly => true;

    /// <summary>展开下拉面板。</summary>
    public void Expand() => Select.IsDropDownOpen = true;

    /// <summary>收起下拉面板。</summary>
    public void Collapse() => Select.IsDropDownOpen = false;

    /// <summary>树形选择器不支持通过自动化直接写入值。</summary>
    /// <param name="value">要写入的值。</param>
    /// <exception cref="InvalidOperationException">始终抛出。</exception>
    public void SetValue(string value) =>
        throw new InvalidOperationException("树形选择器不支持通过自动化直接写入值。");

    /// <inheritdoc />
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ComboBox;

    /// <inheritdoc />
    protected override string GetClassNameCore() => nameof(ElTreeSelect);

    /// <inheritdoc />
    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        if (!string.IsNullOrEmpty(name))
        {
            return name;
        }

        return string.IsNullOrEmpty(Select.DisplayText) ? Select.Placeholder ?? string.Empty : Select.DisplayText;
    }

    /// <inheritdoc />
    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface switch
        {
            PatternInterface.ExpandCollapse => this,
            PatternInterface.Value => this,
            _ => base.GetPattern(patternInterface),
        };
}

/// <summary><see cref="ElCascader"/> 的 UI 自动化对等体：暴露为组合框，支持展开 / 收起与只读值读取。</summary>
public sealed class ElCascaderAutomationPeer : FrameworkElementAutomationPeer, IExpandCollapseProvider, IValueProvider
{
    /// <summary>初始化级联选择器自动化对等体。</summary>
    /// <param name="owner">所属控件。</param>
    public ElCascaderAutomationPeer(ElCascader owner)
        : base(owner)
    {
    }

    private ElCascader Cascader => (ElCascader)Owner;

    /// <summary>下拉面板当前是否展开。</summary>
    public ExpandCollapseState ExpandCollapseState =>
        Cascader.IsDropDownOpen ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;

    /// <summary>当前显示文本（只读）。</summary>
    public string Value => Cascader.DisplayText;

    /// <summary>始终为只读。</summary>
    public bool IsReadOnly => true;

    /// <summary>展开下拉面板。</summary>
    public void Expand() => Cascader.IsDropDownOpen = true;

    /// <summary>收起下拉面板。</summary>
    public void Collapse() => Cascader.IsDropDownOpen = false;

    /// <summary>级联选择器不支持通过自动化直接写入值。</summary>
    /// <param name="value">要写入的值。</param>
    /// <exception cref="InvalidOperationException">始终抛出。</exception>
    public void SetValue(string value) =>
        throw new InvalidOperationException("级联选择器不支持通过自动化直接写入值。");

    /// <inheritdoc />
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ComboBox;

    /// <inheritdoc />
    protected override string GetClassNameCore() => nameof(ElCascader);

    /// <inheritdoc />
    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        if (!string.IsNullOrEmpty(name))
        {
            return name;
        }

        return string.IsNullOrEmpty(Cascader.DisplayText) ? Cascader.Placeholder ?? string.Empty : Cascader.DisplayText;
    }

    /// <inheritdoc />
    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface switch
        {
            PatternInterface.ExpandCollapse => this,
            PatternInterface.Value => this,
            _ => base.GetPattern(patternInterface),
        };
}

/// <summary><see cref="ElMenu"/> 的 UI 自动化对等体：暴露为菜单，并为菜单项 / 子菜单提供子对等体。</summary>
public sealed class ElMenuAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>初始化菜单自动化对等体。</summary>
    /// <param name="owner">所属控件。</param>
    public ElMenuAutomationPeer(ElMenu owner)
        : base(owner)
    {
    }

    /// <inheritdoc />
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Menu;

    /// <inheritdoc />
    protected override string GetClassNameCore() => nameof(ElMenu);

    /// <inheritdoc />
    protected override List<AutomationPeer>? GetChildrenCore()
    {
        var menu = (ElMenu)Owner;
        var peers = new List<AutomationPeer>();
        foreach (var item in menu.Items)
        {
            if (item is not null)
            {
                peers.Add(new ElMenuEntryAutomationPeer(item));
            }
        }

        return peers.Count > 0 ? peers : base.GetChildrenCore();
    }
}

/// <summary>菜单项 / 子菜单的自动化对等体：暴露名称、禁用状态与子菜单子项。</summary>
internal sealed class ElMenuEntryAutomationPeer : ElSimpleAutomationPeer
{
    private readonly object _entry;

    public ElMenuEntryAutomationPeer(object entry)
    {
        _entry = entry;
    }

    /// <inheritdoc />
    protected override string GetNameCore() => _entry switch
    {
        ElMenuItem item => item.Title ?? item.Name ?? string.Empty,
        ElSubMenu subMenu => subMenu.Title ?? subMenu.Name ?? string.Empty,
        _ => _entry.ToString() ?? string.Empty,
    };

    /// <inheritdoc />
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.MenuItem;

    /// <inheritdoc />
    protected override string GetClassNameCore() => _entry is ElSubMenu ? nameof(ElSubMenu) : nameof(ElMenuItem);

    /// <inheritdoc />
    protected override bool IsEnabledCore() => _entry switch
    {
        ElMenuItem item => !item.IsDisabled,
        ElSubMenu subMenu => !subMenu.IsDisabled,
        _ => true,
    };

    /// <inheritdoc />
    protected override List<AutomationPeer>? GetChildrenCore()
    {
        if (_entry is not ElSubMenu subMenu)
        {
            return null;
        }

        var peers = new List<AutomationPeer>();
        foreach (var child in subMenu.Children)
        {
            if (child is not null)
            {
                peers.Add(new ElMenuEntryAutomationPeer(child));
            }
        }

        return peers;
    }
}

/// <summary><see cref="ElDialog"/> 的 UI 自动化对等体：暴露为窗口，并支持 <see cref="IWindowProvider"/> 关闭与状态查询。</summary>
public sealed class ElDialogAutomationPeer : FrameworkElementAutomationPeer, IWindowProvider
{
    /// <summary>初始化对话框自动化对等体。</summary>
    /// <param name="owner">所属控件。</param>
    public ElDialogAutomationPeer(ElDialog owner)
        : base(owner)
    {
    }

    private ElDialog Dialog => (ElDialog)Owner;

    /// <summary>对话框交互状态：打开为 Running，关闭为 Closing。</summary>
    public WindowInteractionState InteractionState =>
        Dialog.IsOpen ? WindowInteractionState.Running : WindowInteractionState.Closing;

    /// <summary>对话框始终是模态的。</summary>
    public bool IsModal => true;

    /// <summary>对话框不是独立顶层窗口，返回 false。</summary>
    public bool IsTopmost => false;

    /// <summary>不支持最大化。</summary>
    public bool Maximizable => false;

    /// <summary>不支持最小化。</summary>
    public bool Minimizable => false;

    /// <summary>可视状态：打开为 Normal，关闭为 Minimized。</summary>
    public WindowVisualState VisualState =>
        Dialog.IsOpen ? WindowVisualState.Normal : WindowVisualState.Minimized;

    /// <summary>关闭对话框（将 <see cref="ElDialog.IsOpen"/> 置为 false）。</summary>
    public void Close() => Dialog.IsOpen = false;

    /// <summary>切换可视状态：Normal 打开对话框，Minimized 关闭对话框，Maximized 不支持。</summary>
    /// <param name="state">目标状态。</param>
    /// <exception cref="InvalidOperationException"><paramref name="state"/> 为 Maximized。</exception>
    public void SetVisualState(WindowVisualState state)
    {
        switch (state)
        {
            case WindowVisualState.Normal:
                Dialog.IsOpen = true;
                break;
            case WindowVisualState.Minimized:
                Dialog.IsOpen = false;
                break;
            default:
                throw new InvalidOperationException("对话框不支持最大化。");
        }
    }

    /// <summary>对话框不阻塞调用线程，直接返回 true。</summary>
    /// <param name="milliseconds">忽略。</param>
    public bool WaitForInputIdle(int milliseconds) => true;

    /// <inheritdoc />
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Window;

    /// <inheritdoc />
    protected override string GetClassNameCore() => nameof(ElDialog);

    /// <inheritdoc />
    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        if (!string.IsNullOrEmpty(name))
        {
            return name;
        }

        return Dialog.Title ?? string.Empty;
    }

    /// <inheritdoc />
    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface == PatternInterface.Window ? this : base.GetPattern(patternInterface);
}

/// <summary><see cref="ElTable"/> 的 UI 自动化对等体：暴露为表格，并支持网格与选择模式。</summary>
public sealed class ElTableAutomationPeer : FrameworkElementAutomationPeer, IGridProvider, ISelectionProvider
{
    /// <summary>初始化表格自动化对等体。</summary>
    /// <param name="owner">所属控件。</param>
    public ElTableAutomationPeer(ElTable owner)
        : base(owner)
    {
    }

    private ElTable Table => (ElTable)Owner;

    /// <summary>当前视图行数。</summary>
    public int RowCount => Table.RowCount;

    /// <summary>当前可见数据列数。</summary>
    public int ColumnCount => Table.Columns.Count(column => column.IsVisible);

    /// <summary>是否支持多选。</summary>
    public bool CanSelectMultiple => Table.ShowSelection;

    /// <summary>是否必须存在选中项。</summary>
    public bool IsSelectionRequired => false;

    /// <summary>读取指定行列的自动化提供程序。</summary>
    /// <param name="row">行索引（从 0 开始）。</param>
    /// <param name="column">可见列索引（从 0 开始）。</param>
    public IRawElementProviderSimple GetItem(int row, int column) =>
        new ElSimpleElementProvider(Table.GetCellText(row, column) ?? string.Empty, AutomationControlType.Text);

    /// <summary>读取当前选中行的自动化提供程序集合。</summary>
    public IRawElementProviderSimple[] GetSelection()
    {
        var indices = Table.GetSelectedViewRowIndices();
        var providers = new IRawElementProviderSimple[indices.Count];
        for (var i = 0; i < indices.Count; i++)
        {
            providers[i] = new ElSimpleElementProvider(Table.GetCellText(indices[i], -1) ?? string.Empty);
        }

        return providers;
    }

    /// <inheritdoc />
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Table;

    /// <inheritdoc />
    protected override string GetClassNameCore() => nameof(ElTable);

    /// <inheritdoc />
    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface switch
        {
            PatternInterface.Grid => this,
            PatternInterface.Selection => this,
            _ => base.GetPattern(patternInterface),
        };
}

/// <summary><see cref="ElTabs"/> 的 UI 自动化对等体：暴露为标签页组。</summary>
public sealed class ElTabsAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>初始化标签页自动化对等体。</summary>
    /// <param name="owner">所属控件。</param>
    public ElTabsAutomationPeer(ElTabs owner)
        : base(owner)
    {
    }

    /// <inheritdoc />
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Tab;

    /// <inheritdoc />
    protected override string GetClassNameCore() => nameof(ElTabs);
}

/// <summary><see cref="ElTree"/> 的 UI 自动化对等体：暴露为树，并为可见节点提供子对等体。</summary>
public sealed class ElTreeAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>初始化树自动化对等体。</summary>
    /// <param name="owner">所属控件。</param>
    public ElTreeAutomationPeer(ElTree owner)
        : base(owner)
    {
    }

    /// <inheritdoc />
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Tree;

    /// <inheritdoc />
    protected override string GetClassNameCore() => nameof(ElTree);

    /// <inheritdoc />
    protected override List<AutomationPeer>? GetChildrenCore()
    {
        var tree = (ElTree)Owner;
        var peers = new List<AutomationPeer>();
        foreach (var node in tree.VisibleNodes)
        {
            peers.Add(new ElTreeItemAutomationPeer(tree, node));
        }

        return peers.Count > 0 ? peers : base.GetChildrenCore();
    }
}

/// <summary>树节点的自动化对等体：暴露名称、展开 / 收起状态与选中状态。</summary>
internal sealed class ElTreeItemAutomationPeer : ElSimpleAutomationPeer, IExpandCollapseProvider, ISelectionItemProvider
{
    private readonly ElTree _tree;
    private readonly ElTreeNode _node;

    public ElTreeItemAutomationPeer(ElTree tree, ElTreeNode node)
    {
        _tree = tree;
        _node = node;
    }

    /// <summary>节点展开状态。</summary>
    public ExpandCollapseState ExpandCollapseState =>
        !_node.HasChildren
            ? ExpandCollapseState.LeafNode
            : _node.IsExpanded ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;

    /// <summary>展开节点。</summary>
    public void Expand()
    {
        if (_node.HasChildren && !_node.IsExpanded)
        {
            _node.IsExpanded = true;
        }
    }

    /// <summary>收起节点。</summary>
    public void Collapse()
    {
        if (_node.IsExpanded)
        {
            _node.IsExpanded = false;
        }
    }

    /// <summary>节点是否选中。</summary>
    public bool IsSelected => _node.IsSelected;

    /// <summary>选择容器为所属树。</summary>
    public IRawElementProviderSimple SelectionContainer =>
        new ElSimpleElementProvider(_tree.Name ?? nameof(ElTree), AutomationControlType.Tree);

    /// <summary>选中节点。</summary>
    public void Select()
    {
        if (!_node.IsDisabled)
        {
            _tree.SelectNode(_node);
        }
    }

    /// <summary>树节点不支持多选，始终抛出。</summary>
    public void AddToSelection() => throw new InvalidOperationException("树节点不支持多选。");

    /// <summary>树节点不支持多选，始终抛出。</summary>
    public void RemoveFromSelection() => throw new InvalidOperationException("树节点不支持多选。");

    /// <inheritdoc />
    protected override string GetNameCore() => _node.Label;

    /// <inheritdoc />
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.TreeItem;

    /// <inheritdoc />
    protected override string GetClassNameCore() => nameof(ElTreeNode);

    /// <inheritdoc />
    protected override bool IsEnabledCore() => !_node.IsDisabled;

    /// <inheritdoc />
    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface switch
        {
            PatternInterface.ExpandCollapse => this,
            PatternInterface.SelectionItem => this,
            _ => base.GetPattern(patternInterface),
        };
}

/// <summary><see cref="ElPagination"/> 的 UI 自动化对等体：暴露为分组。</summary>
public sealed class ElPaginationAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>初始化分页自动化对等体。</summary>
    /// <param name="owner">所属控件。</param>
    public ElPaginationAutomationPeer(ElPagination owner)
        : base(owner)
    {
    }

    /// <inheritdoc />
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;

    /// <inheritdoc />
    protected override string GetClassNameCore() => nameof(ElPagination);
}
