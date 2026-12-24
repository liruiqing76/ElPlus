using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;

namespace ElPlus;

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

/// <summary><see cref="ElMenu"/> 的 UI 自动化对等体：暴露为菜单。</summary>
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

/// <summary><see cref="ElTable"/> 的 UI 自动化对等体：暴露为表格。</summary>
public sealed class ElTableAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>初始化表格自动化对等体。</summary>
    /// <param name="owner">所属控件。</param>
    public ElTableAutomationPeer(ElTable owner)
        : base(owner)
    {
    }

    /// <inheritdoc />
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Table;

    /// <inheritdoc />
    protected override string GetClassNameCore() => nameof(ElTable);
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

/// <summary><see cref="ElTree"/> 的 UI 自动化对等体：暴露为树。</summary>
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
