namespace ElPlus;

/// <summary>
/// 树数据字段映射配置，对应 Element Plus <c>el-tree</c> 的 <c>props</c>。
/// 与 <see cref="ElTree.LoadData"/> 配合，把任意业务数据对象映射为 <see cref="ElTreeNode"/>。
/// </summary>
public sealed class ElTreeProps
{
    /// <summary>显示文本字段名，默认 “Label”。</summary>
    public string Label { get; set; } = "Label";

    /// <summary>子节点集合字段名，默认 “Children”。</summary>
    public string Children { get; set; } = "Children";

    /// <summary>禁用标记字段名，默认 “IsDisabled”。</summary>
    public string Disabled { get; set; } = "IsDisabled";

    /// <summary>是否为叶子标记字段名，默认 “IsLeaf”。</summary>
    public string IsLeaf { get; set; } = "IsLeaf";

    /// <summary>节点值字段名，默认 “Value”。</summary>
    public string Value { get; set; } = "Value";
}
