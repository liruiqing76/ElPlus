namespace ElPlus.WinForms;

/// <summary>浮层外观主题（Tooltip / Popover 共用），对应 Element Plus 的 <c>effect</c>。</summary>
public enum ElPopupEffect
{
    /// <summary>深色底浅色字（Tooltip 默认）。</summary>
    Dark,

    /// <summary>浅色底深色字（Popover 默认）。</summary>
    Light,
}

/// <summary>元素可见性语义，对齐 WPF <c>Visibility</c>（WinForms 无原生同名枚举）。</summary>
public enum ElVisibility
{
    /// <summary>可见并占位。</summary>
    Visible,

    /// <summary>不可见但仍占位。</summary>
    Hidden,

    /// <summary>不可见且不占位。</summary>
    Collapsed,
}

/// <summary>消息 / 通知语义类型，对应 Element Plus 的 Success / Warning / Info / Error。</summary>
public enum ElMessageType
{
    /// <summary>成功。</summary>
    Success,

    /// <summary>警告。</summary>
    Warning,

    /// <summary>信息（默认）。</summary>
    Info,

    /// <summary>错误。</summary>
    Error,
}

/// <summary>浮层触发方式，对应 Element Plus 的 <c>trigger</c>。</summary>
public enum ElOverlayTrigger
{
    /// <summary>悬停触发。</summary>
    Hover,

    /// <summary>点击触发（默认）。</summary>
    Click,

    /// <summary>右键触发。</summary>
    ContextMenu,

    /// <summary>获得焦点触发。</summary>
    Focus,
}

/// <summary>消息句柄：用于关闭单条 <see cref="ElMessage"/>。</summary>
public sealed class ElMessageHandle
{
    private readonly Action? _close;

    internal ElMessageHandle(Action? close)
    {
        _close = close;
    }

    /// <summary>是否已关闭。</summary>
    public bool IsClosed { get; private set; }

    /// <summary>关闭当前消息；未绑定宿主或已关闭时无操作。</summary>
    public void Close()
    {
        if (IsClosed)
        {
            return;
        }

        IsClosed = true;
        _close?.Invoke();
    }
}

/// <summary>通知句柄：用于关闭单条 <see cref="ElNotification"/>。</summary>
public sealed class ElNotificationHandle
{
    private readonly Action? _close;

    internal ElNotificationHandle(Action? close)
    {
        _close = close;
    }

    /// <summary>是否已关闭。</summary>
    public bool IsClosed { get; private set; }

    /// <summary>关闭当前通知；未绑定宿主或已关闭时无操作。</summary>
    public void Close()
    {
        if (IsClosed)
        {
            return;
        }

        IsClosed = true;
        _close?.Invoke();
    }
}

/// <summary>下拉菜单项，用于 <see cref="ElDropdown"/>。</summary>
public sealed class ElDropdownItem
{
    /// <summary>初始化菜单项。</summary>
    public ElDropdownItem()
    {
    }

    /// <summary>初始化菜单项。</summary>
    /// <param name="label">显示文本。</param>
    /// <param name="command">命令值。</param>
    public ElDropdownItem(string label, object? command = null)
    {
        Label = label;
        Command = command;
    }

    /// <summary>显示文本，默认空字符串。</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>命令值，默认 null。</summary>
    public object? Command { get; set; }

    /// <summary>是否禁用，默认 false。</summary>
    public bool Disabled { get; set; }

    /// <summary>是否在菜单项上方显示分割线，默认 false。</summary>
    public bool Divided { get; set; }

    /// <summary>返回显示文本。</summary>
    public override string ToString() => Label;
}

/// <summary><see cref="ElDropdown.Command"/> 事件参数。</summary>
public sealed class ElDropdownCommandEventArgs : EventArgs
{
    /// <summary>初始化事件参数。</summary>
    /// <param name="item">被点击的菜单项。</param>
    public ElDropdownCommandEventArgs(ElDropdownItem item)
    {
        Item = item ?? throw new ArgumentNullException(nameof(item));
    }

    /// <summary>被点击的菜单项。</summary>
    public ElDropdownItem Item { get; }

    /// <summary>被点击菜单项的命令值。</summary>
    public object? Command => Item.Command;
}

/// <summary>标签页风格，对应 Element Plus <c>el-tabs</c> 的 <c>type</c>。</summary>
public enum ElTabsType
{
    /// <summary>默认下划线风格。</summary>
    Default,

    /// <summary>卡片风格。</summary>
    Card,
}

/// <summary>标签页位置，对应 Element Plus <c>el-tabs</c> 的 <c>tab-position</c>。</summary>
public enum ElTabsPosition
{
    /// <summary>顶部（默认）。</summary>
    Top,

    /// <summary>右侧。</summary>
    Right,

    /// <summary>底部。</summary>
    Bottom,

    /// <summary>左侧。</summary>
    Left,
}

/// <summary><see cref="ElTabs.TabChange"/> 事件参数。</summary>
public sealed class ElTabChangeEventArgs : EventArgs
{
    /// <summary>初始化事件参数。</summary>
    /// <param name="oldPane">切换前的面板（可能为 null）。</param>
    /// <param name="newPane">切换后的面板（可能为 null）。</param>
    public ElTabChangeEventArgs(ElTabPane? oldPane, ElTabPane? newPane)
    {
        OldPane = oldPane;
        NewPane = newPane;
    }

    /// <summary>切换前的面板。</summary>
    public ElTabPane? OldPane { get; }

    /// <summary>切换后的面板。</summary>
    public ElTabPane? NewPane { get; }
}

/// <summary><see cref="ElTabs.TabRemove"/> 事件参数；设置 <see cref="Cancel"/> 可阻止关闭。</summary>
public sealed class ElTabRemoveEventArgs : EventArgs
{
    /// <summary>初始化事件参数。</summary>
    /// <param name="pane">待关闭的面板。</param>
    public ElTabRemoveEventArgs(ElTabPane pane)
    {
        Pane = pane ?? throw new ArgumentNullException(nameof(pane));
    }

    /// <summary>待关闭的面板。</summary>
    public ElTabPane Pane { get; }

    /// <summary>是否取消本次关闭，默认 false。</summary>
    public bool Cancel { get; set; }
}

/// <summary><see cref="ElCollapse.ExpandedChanged"/> 事件参数。</summary>
public sealed class ElCollapseExpandedEventArgs : EventArgs
{
    /// <summary>初始化事件参数。</summary>
    /// <param name="item">发生变化的折叠项。</param>
    public ElCollapseExpandedEventArgs(ElCollapseItem item)
    {
        Item = item ?? throw new ArgumentNullException(nameof(item));
    }

    /// <summary>发生变化的折叠项。</summary>
    public ElCollapseItem Item { get; }

    /// <summary>该项当前是否展开。</summary>
    public bool IsExpanded => Item.IsExpanded;
}

/// <summary>标签增删事件参数（用于 <see cref="ElInputTag.TagAdded"/> / <see cref="ElInputTag.TagRemoved"/>）。</summary>
public sealed class ElTagChangedEventArgs : EventArgs
{
    /// <summary>创建事件参数。</summary>
    /// <param name="value">发生变化的标签文本。</param>
    /// <param name="index">标签在集合中的位置；添加时为添加后的下标，移除时为移除前的下标。</param>
    public ElTagChangedEventArgs(string value, int index)
    {
        Value = value;
        Index = index;
    }

    /// <summary>发生变化的标签文本。</summary>
    public string Value { get; }

    /// <summary>标签在集合中的位置；添加时为添加后的下标，移除时为移除前的下标。</summary>
    public int Index { get; }
}

/// <summary>提及选择事件参数。</summary>
public sealed class ElMentionSelectEventArgs : EventArgs
{
    /// <summary>初始化提及选择事件参数。</summary>
    /// <param name="value">被选中的候选项文本。</param>
    /// <param name="index">候选项在过滤结果中的索引（从 0 开始）。</param>
    public ElMentionSelectEventArgs(string value, int index)
    {
        Value = value;
        Index = index;
    }

    /// <summary>被选中的候选项文本。</summary>
    public string Value { get; }

    /// <summary>候选项在过滤结果中的索引（从 0 开始）。</summary>
    public int Index { get; }
}

/// <summary>加载遮罩的旋转指示器样式，对应 Element Plus <c>el-loading</c> 的 <c>spinner</c>。</summary>
public enum ElLoadingSpinner
{
    /// <summary>默认旋转圆弧。</summary>
    Default,

    /// <summary>三点循环跳动。</summary>
    Dots,

    /// <summary>双环旋转。</summary>
    Rings,
}
