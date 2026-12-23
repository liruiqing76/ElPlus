using System.Collections.ObjectModel;

namespace ElPlus;

/// <summary>
/// 级联选择器选项模型，对应 Element Plus <c>el-cascader</c> 的 <c>options</c> 节点。
/// 支持多级 <see cref="Children"/>、禁用、懒加载（<see cref="IsLeaf"/> = false 且子节点为空时由控件调用加载器）。
/// </summary>
public sealed class ElCascaderOption
{
    /// <summary>显示文本。</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>选项值（未设置时回退为 <see cref="Label"/>）。</summary>
    public object? Value { get; set; }

    /// <summary>子选项集合。</summary>
    public ObservableCollection<ElCascaderOption> Children { get; } = new();

    /// <summary>是否为叶子节点；null 表示按 <see cref="Children"/> 是否为空自动判断，false 表示需要懒加载子节点。</summary>
    public bool? IsLeaf { get; set; }

    /// <summary>是否禁用（禁用节点不可选中，也不能展开）。</summary>
    public bool Disabled { get; set; }

    /// <summary>是否展开（由控件同步，供自定义模板绑定）。</summary>
    public bool IsExpanded { get; set; }

    /// <summary>是否选中（由控件同步，供自定义模板绑定）。</summary>
    public bool IsSelected { get; set; }

    /// <summary>是否正在加载子节点。</summary>
    public bool IsLoading { get; set; }

    /// <summary>节点携带的业务数据。</summary>
    public object? Data { get; set; }

    /// <summary>实际生效的节点值（<see cref="Value"/> 为 null 时回退为 <see cref="Label"/>）。</summary>
    public object EffectiveValue => Value ?? Label;

    /// <summary>是否拥有子节点或声明为非叶子（可展开 / 可懒加载）。</summary>
    public bool HasChildren => Children.Count > 0 || IsLeaf == false;
}
