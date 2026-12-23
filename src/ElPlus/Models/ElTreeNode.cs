using System.Collections.ObjectModel;
using System.Windows;

namespace ElPlus;

/// <summary>
/// 树节点模型（<see cref="ElTreeSelect"/> 使用，后续 M5 的 <c>ElTree</c> 共享）。
/// 支持层级 <see cref="Children"/>、懒加载（<see cref="IsLeaf"/> = false 且子节点为空时触发加载）、
/// 禁用与展开 / 选中状态。
/// </summary>
public sealed class ElTreeNode
{
    /// <summary>显示文本。</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>节点值（未设置时回退为 <see cref="Label"/>）。</summary>
    public object? Value { get; set; }

    /// <summary>子节点集合。</summary>
    public ObservableCollection<ElTreeNode> Children { get; } = new();

    /// <summary>是否禁用（禁用节点不可选中）。</summary>
    public bool IsDisabled { get; set; }

    /// <summary>是否为叶子节点；null 表示按 <see cref="Children"/> 是否为空自动判断，false 表示需要懒加载子节点。</summary>
    public bool? IsLeaf { get; set; }

    /// <summary>是否展开。</summary>
    public bool IsExpanded { get; set; }

    /// <summary>是否选中。</summary>
    public bool IsSelected { get; set; }

    /// <summary>是否正在加载子节点。</summary>
    public bool IsLoading { get; set; }

    /// <summary>节点携带的业务数据。</summary>
    public object? Data { get; set; }

    /// <summary>节点在扁平化列表中的深度（由 <see cref="ElTreeData.Flatten"/> 写入，根节点为 0）。</summary>
    public int Depth { get; set; }

    /// <summary>节点左侧缩进（DIP），由 <see cref="ElTreeData.Flatten"/> 按缩进步长写入。</summary>
    public double Indent { get; set; }

    /// <summary>供列表项模板绑定的左侧缩进边距。</summary>
    public Thickness IndentMargin => new(Indent, 0, 0, 0);

    /// <summary>实际生效的节点值（<see cref="Value"/> 为 null 时回退为 <see cref="Label"/>）。</summary>
    public object EffectiveValue => Value ?? Label;

    /// <summary>是否拥有子节点或声明为非叶子（可展开 / 可懒加载）。</summary>
    public bool HasChildren => Children.Count > 0 || IsLeaf == false;
}
