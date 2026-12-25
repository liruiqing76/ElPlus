namespace ElPlus.WinForms;

/// <summary>树节点相对目标节点的放置位置，对应 Element Plus 拖拽放置语义。</summary>
public enum ElTreeDropType
{
    /// <summary>放到目标节点之前（同级）。</summary>
    Before,

    /// <summary>放到目标节点内部（成为其子节点）。</summary>
    Inner,

    /// <summary>放到目标节点之后（同级）。</summary>
    After,
}

/// <summary>树节点拖拽事件参数，供 <see cref="ElTree"/> 的拖拽事件族共用。</summary>
public sealed class ElTreeNodeDragEventArgs : EventArgs
{
    /// <summary>初始化拖拽事件参数。</summary>
    /// <param name="node">被拖拽的源节点。</param>
    /// <param name="target">放置目标节点；离开 / 结束且无目标时为 null。</param>
    /// <param name="dropType">相对目标节点的放置位置。</param>
    public ElTreeNodeDragEventArgs(ElTreeNode node, ElTreeNode? target, ElTreeDropType dropType)
    {
        Node = node;
        Target = target;
        DropType = dropType;
    }

    /// <summary>被拖拽的源节点。</summary>
    public ElTreeNode Node { get; }

    /// <summary>放置目标节点；无目标时为 null。</summary>
    public ElTreeNode? Target { get; }

    /// <summary>相对目标节点的放置位置。</summary>
    public ElTreeDropType DropType { get; }

    /// <summary>是否取消本次拖拽（仅在 <see cref="ElTree.NodeDragStart"/> 中生效），默认 false。</summary>
    public bool Cancel { get; set; }
}

/// <summary>
/// 树字段映射，对应 Element Plus <c>el-tree</c> 的 <c>props</c>：
/// 指定业务数据对象上哪个成员承担标签 / 子节点 / 禁用 / 叶子 / 值，供 <see cref="ElTree.LoadData"/> 使用。
/// </summary>
public sealed class ElTreeProps
{
    /// <summary>标签字段名，默认 <c>Label</c>。</summary>
    public string Label { get; set; } = "Label";

    /// <summary>子节点字段名，默认 <c>Children</c>。</summary>
    public string Children { get; set; } = "Children";

    /// <summary>禁用标志字段名，默认 <c>IsDisabled</c>。</summary>
    public string Disabled { get; set; } = "IsDisabled";

    /// <summary>叶子标志字段名，默认 <c>IsLeaf</c>。</summary>
    public string IsLeaf { get; set; } = "IsLeaf";

    /// <summary>值字段名，默认 <c>Value</c>。</summary>
    public string Value { get; set; } = "Value";
}

/// <summary>
/// 树形选择器字段映射，对应 Element Plus <c>el-tree-select</c> 的 <c>props</c>；
/// 语义与 <see cref="ElTreeProps"/> 一致，独立类型以保持与 WPF 侧同名的 API 形状。
/// </summary>
public sealed class ElTreeSelectProps
{
    /// <summary>标签字段名，默认 <c>Label</c>。</summary>
    public string Label { get; set; } = "Label";

    /// <summary>子节点字段名，默认 <c>Children</c>。</summary>
    public string Children { get; set; } = "Children";

    /// <summary>禁用标志字段名，默认 <c>IsDisabled</c>。</summary>
    public string Disabled { get; set; } = "IsDisabled";

    /// <summary>叶子标志字段名，默认 <c>IsLeaf</c>。</summary>
    public string IsLeaf { get; set; } = "IsLeaf";

    /// <summary>值字段名，默认 <c>Value</c>。</summary>
    public string Value { get; set; } = "Value";
}
