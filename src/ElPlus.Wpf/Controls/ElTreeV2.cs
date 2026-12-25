using System.Windows;

namespace ElPlus;

/// <summary>
/// 虚拟化树 V2 入口，对应 Element Plus 的 <c>el-tree-v2</c>。
/// 用法：<c>&lt;el:ElTreeV2 Data="{Binding Nodes}" /&gt;</c>。
/// <para>
/// 复用 <see cref="ElTree"/> 的虚拟化列表（<c>VirtualizingStackPanel</c> 回收）、勾选级联、过滤、懒加载与拖拽能力，
/// 提供 V2 风格的 <see cref="Data"/> 批量设置入口（内部走 <see cref="ElTree.AddRange"/> 一次性重建可见节点）。
/// </para>
/// </summary>
public class ElTreeV2 : ElTree
{
    /// <summary>节点数据源（对应 Element Plus TreeV2 的 <c>data</c>），默认 null；设置时替换根节点集合。</summary>
    public static readonly DependencyProperty DataProperty = DependencyProperty.Register(
        nameof(Data),
        typeof(IEnumerable<ElTreeNode>),
        typeof(ElTreeV2),
        new FrameworkPropertyMetadata(null, OnDataChanged));

    static ElTreeV2()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElTreeV2), new FrameworkPropertyMetadata(typeof(ElTreeV2)));
    }

    /// <summary>节点数据源（对应 Element Plus TreeV2 的 <c>data</c>），默认 null。</summary>
    public IEnumerable<ElTreeNode>? Data
    {
        get => (IEnumerable<ElTreeNode>?)GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    private static void OnDataChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var tree = (ElTreeV2)d;
        tree.Nodes.Clear();
        if (e.NewValue is IEnumerable<ElTreeNode> nodes)
        {
            tree.AddRange(nodes);
        }
    }
}
