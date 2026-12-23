using System.Windows.Controls;

namespace ElPlus.Demo.Pages;

public partial class TreePage : UserControl
{
    public TreePage()
    {
        InitializeComponent();
        BuildDemoTree();
        BuildLazyTree();
        BuildStrictTrees();
    }

    /// <summary>截图准备：勾选部分节点以展示半选状态，并选中一个节点。</summary>
    public void PrepareTreeDemo()
    {
        var design = DemoTree.Nodes.FirstOrDefault(n => n.Label == "设计部");
        if (design is not null && design.Children.Count >= 2)
        {
            DemoTree.ToggleCheck(design.Children[0]);
        }

        var front = DemoTree.Nodes.FirstOrDefault(n => n.Label == "前端组");
        if (front is not null)
        {
            DemoTree.SelectNode(front);
        }
    }

    private void BuildDemoTree()
    {
        DemoTree.Nodes.Add(Build("研发中心",
            Build("前端组", Leaf("组件库"), Leaf("主题系统"), Leaf("Demo 应用")),
            Build("后端组", Leaf("构建工具"), Leaf("图标管线"))));
        DemoTree.Nodes.Add(Build("设计部",
            Leaf("交互设计"),
            Leaf("视觉规范")));
        DemoTree.Nodes.Add(Build("产品部",
            Leaf("需求管理"),
            Leaf("路线图")));
    }

    private void BuildLazyTree()
    {
        var root = new ElTreeNode { Label = "远程数据源", IsLeaf = false };
        LazyTree.Nodes.Add(root);
        LazyTree.LoadChildren = async node =>
        {
            await Task.Delay(300);
            return new[]
            {
                new ElTreeNode { Label = $"{node.Label} · 子节点 1", IsLeaf = true },
                new ElTreeNode { Label = $"{node.Label} · 子节点 2", IsLeaf = false },
            };
        };
    }

    private void BuildStrictTrees()
    {
        foreach (var tree in new[] { StrictTree, LargeTree })
        {
            tree.Nodes.Add(Build("根节点",
                Leaf("子节点 A"),
                Leaf("子节点 B"),
                Leaf("子节点 C")));
        }

        StrictTree.Nodes[0].IsExpanded = true;
        LargeTree.Nodes[0].IsExpanded = true;
    }

    private static ElTreeNode Build(string label, params ElTreeNode[] children)
    {
        var node = new ElTreeNode { Label = label, Value = label };
        foreach (var child in children)
        {
            node.Children.Add(child);
        }

        return node;
    }

    private static ElTreeNode Leaf(string label) => new() { Label = label, Value = label, IsLeaf = true };

    private void OnCheckedChanged(object? sender, EventArgs e)
    {
        TreeStatusText.Text = DemoTree.CheckedValues.Count == 0
            ? "勾选：—"
            : $"勾选（{DemoTree.CheckedValues.Count}）：{string.Join(" / ", DemoTree.CheckedValues)}";
    }

    private void OnSelectionChanged(object? sender, EventArgs e)
    {
        if (DemoTree.SelectedNode is not null)
        {
            TreeStatusText.Text = $"当前选中：{DemoTree.SelectedNode.Label} · {TreeStatusText.Text}";
        }
    }
}
