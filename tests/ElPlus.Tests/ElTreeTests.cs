using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ElPlus.Tests;

public class ElTreeTests
{
    private static ElTreeNode Node(string label, params ElTreeNode[] children)
    {
        var node = new ElTreeNode { Label = label, Value = label };
        foreach (var child in children)
        {
            node.Children.Add(child);
        }

        return node;
    }

    private static (ElTreeNode RootA, ElTreeNode RootB, ElTree Tree) CreateTree()
    {
        var a1 = Node("A1");
        var a2 = Node("A2");
        var b1 = Node("B1");
        var rootA = Node("A", a1, a2);
        var rootB = Node("B", b1);
        var tree = new ElTree { Checkable = true, Filterable = true };
        tree.Nodes.Add(rootA);
        tree.Nodes.Add(rootB);
        return (rootA, rootB, tree);
    }

    [Fact]
    public void Data_CheckCascade_ShouldComputeHalfState()
    {
        var a1 = Node("A1");
        var a2 = Node("A2");
        var root = Node("A", a1, a2);
        var roots = new[] { root };

        ElTreeData.SetChecked(a1, true, true);
        ElTreeData.RecomputeCheckStates(roots);
        Assert.True(a1.IsChecked);
        Assert.False(root.IsChecked);
        Assert.True(root.IsIndeterminate);

        ElTreeData.SetChecked(a2, true, true);
        ElTreeData.RecomputeCheckStates(roots);
        Assert.True(root.IsChecked);
        Assert.False(root.IsIndeterminate);

        ElTreeData.SetChecked(root, false, true);
        ElTreeData.RecomputeCheckStates(roots);
        Assert.False(root.IsChecked);
        Assert.False(root.IsIndeterminate);
        Assert.False(a1.IsChecked);
        Assert.False(a2.IsChecked);
    }

    [Fact]
    public void Data_GetCheckedValues_ShouldReturnCheckedNodes()
    {
        var a1 = Node("A1");
        var a2 = Node("A2");
        var root = Node("A", a1, a2);
        var roots = new[] { root };
        ElTreeData.SetChecked(root, true, true);
        ElTreeData.RecomputeCheckStates(roots);

        var values = ElTreeData.GetCheckedValues(roots);
        Assert.Equal(new object?[] { "A", "A1", "A2" }, values);
    }

    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var tree = new ElTree();
            Assert.False(tree.Checkable);
            Assert.False(tree.CheckStrictly);
            Assert.False(tree.Filterable);
            Assert.False(tree.DefaultExpandAll);
            Assert.Equal(string.Empty, tree.FilterText);
            Assert.Null(tree.SelectedValue);
            Assert.Equal(32, tree.NodeHeight);
        });
    }

    [Fact]
    public void Template_ShouldLoadParts_AndShowEmptyState()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var tree = new ElTree();
            var window = Wpf.ShowOffscreen(tree, 300, 200);
            try
            {
                Wpf.DoEvents();
                Assert.NotNull(tree.Template.FindName(ElTree.PartFilter, tree));
                Assert.NotNull(tree.Template.FindName(ElTree.PartList, tree));
                var empty = Assert.IsType<TextBlock>(tree.Template.FindName(ElTree.PartEmpty, tree));
                Assert.Equal(Visibility.Visible, empty.Visibility);

                tree.Nodes.Add(Node("根"));
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, empty.Visibility);
                Assert.Single(tree.VisibleNodes);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ExpandNode_ShouldToggleExpandedAndVisibleNodes()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (rootA, _, tree) = CreateTree();
            var window = Wpf.ShowOffscreen(tree, 300, 200);
            try
            {
                Assert.Equal(2, tree.VisibleNodes.Count);
                tree.ExpandNodeAsync(rootA).GetAwaiter().GetResult();
                Assert.True(rootA.IsExpanded);
                Assert.Equal(4, tree.VisibleNodes.Count);
                tree.ExpandNodeAsync(rootA).GetAwaiter().GetResult();
                Assert.False(rootA.IsExpanded);
                Assert.Equal(2, tree.VisibleNodes.Count);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void LazyLoad_ShouldLoadChildrenOnExpand()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var tree = new ElTree();
            var lazy = new ElTreeNode { Label = "Lazy", IsLeaf = false };
            tree.Nodes.Add(lazy);
            tree.LoadChildren = node =>
            {
                Assert.Same(lazy, node);
                return Task.FromResult<IEnumerable<ElTreeNode>>(new[]
                {
                    new ElTreeNode { Label = "Child1", IsLeaf = true },
                    new ElTreeNode { Label = "Child2", IsLeaf = true },
                });
            };
            var window = Wpf.ShowOffscreen(tree, 300, 200);
            try
            {
                Assert.True(lazy.HasChildren);
                tree.ExpandNodeAsync(lazy).GetAwaiter().GetResult();
                Assert.True(lazy.IsExpanded);
                Assert.Equal(2, lazy.Children.Count);
                Assert.Equal(3, tree.VisibleNodes.Count);
                Assert.False(lazy.IsLoading);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ToggleCheck_ShouldCascadeAndUpdateCheckedValues()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (rootA, _, tree) = CreateTree();
            var events = 0;
            tree.CheckedChanged += (_, _) => events++;
            var window = Wpf.ShowOffscreen(tree, 300, 200);
            try
            {
                tree.ToggleCheck(rootA);
                Assert.True(rootA.IsChecked);
                Assert.All(rootA.Children, c => Assert.True(c.IsChecked));
                Assert.Contains("A", tree.CheckedValues);
                Assert.Contains("A1", tree.CheckedValues);
                Assert.Equal(1, events);

                var a1 = rootA.Children[0];
                tree.ToggleCheck(a1);
                Assert.False(a1.IsChecked);
                Assert.True(rootA.IsIndeterminate);
                Assert.False(rootA.IsChecked);
                Assert.DoesNotContain("A", tree.CheckedValues);
                Assert.DoesNotContain("A1", tree.CheckedValues);
                Assert.Contains("A2", tree.CheckedValues);
                Assert.Equal(2, events);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void CheckStrictly_ShouldNotCascade()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (rootA, _, tree) = CreateTree();
            tree.CheckStrictly = true;
            var window = Wpf.ShowOffscreen(tree, 300, 200);
            try
            {
                tree.ToggleCheck(rootA);
                Assert.True(rootA.IsChecked);
                Assert.All(rootA.Children, c => Assert.False(c.IsChecked));
                Assert.False(rootA.IsIndeterminate);
                Assert.Equal(new object?[] { "A" }, tree.CheckedValues);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void FilterText_ShouldShowMatchesAndAncestors()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (_, _, tree) = CreateTree();
            var window = Wpf.ShowOffscreen(tree, 300, 200);
            try
            {
                tree.FilterText = "A1";
                Assert.Equal(new[] { "A", "A1" }, tree.VisibleNodes.Select(n => n.Label));
                tree.FilterText = "B";
                Assert.Equal(new[] { "B", "B1" }, tree.VisibleNodes.Select(n => n.Label));
                tree.FilterText = "missing";
                Assert.Empty(tree.VisibleNodes);
                tree.FilterText = string.Empty;
                Assert.Equal(new[] { "A", "B" }, tree.VisibleNodes.Select(n => n.Label));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void SelectNode_AndSelectedValue_ShouldSync()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (rootA, rootB, tree) = CreateTree();
            var events = 0;
            tree.SelectionChanged += (_, _) => events++;
            var window = Wpf.ShowOffscreen(tree, 300, 200);
            try
            {
                tree.SelectNode(rootA);
                Assert.Same(rootA, tree.SelectedNode);
                Assert.Equal("A", tree.SelectedValue);
                Assert.True(rootA.IsSelected);
                Assert.Equal(1, events);

                tree.SelectedValue = "B";
                Assert.Same(rootB, tree.SelectedNode);
                Assert.False(rootA.IsSelected);
                Assert.True(rootB.IsSelected);
                Assert.Equal(2, events);

                tree.SelectNode(new ElTreeNode { Label = "Disabled", IsDisabled = true });
                Assert.Same(rootB, tree.SelectedNode);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void DisabledNode_ShouldIgnoreCheckAndSelect()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var tree = new ElTree { Checkable = true };
            var disabled = new ElTreeNode { Label = "D", IsDisabled = true };
            tree.Nodes.Add(disabled);
            var window = Wpf.ShowOffscreen(tree, 300, 200);
            try
            {
                tree.ToggleCheck(disabled);
                Assert.False(disabled.IsChecked);
                tree.SelectNode(disabled);
                Assert.Null(tree.SelectedNode);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Virtualization_ShouldBeEnabledAndRecycling()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var tree = new ElTree();
            for (var i = 0; i < 2000; i++)
            {
                tree.Nodes.Add(new ElTreeNode { Label = $"节点 {i}" });
            }

            var window = Wpf.ShowOffscreen(tree, 300, 200);
            try
            {
                Wpf.DoEvents();
                var list = Assert.IsType<ItemsControl>(tree.Template.FindName(ElTree.PartList, tree));
                Assert.True(VirtualizingPanel.GetIsVirtualizing(list));
                Assert.Equal(VirtualizationMode.Recycling, VirtualizingPanel.GetVirtualizationMode(list));
                var panel = M4TestUtil.FindDescendant<VirtualizingStackPanel>(list);
                Assert.NotNull(panel);
                var realized = VisualTreeHelper.GetChildrenCount(panel!);
                Assert.True(realized < 60, $"只应实例化可视区域附近节点，实际 {realized}");
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Size_ShouldUpdateNodeHeight()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var tree = new ElTree { Size = ElSize.Small };
            var window = Wpf.ShowOffscreen(tree, 300, 200);
            try
            {
                Assert.Equal(26, tree.NodeHeight);
                tree.Size = ElSize.Large;
                Assert.Equal(38, tree.NodeHeight);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void DefaultExpandAll_ShouldExpandExistingChildren()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (rootA, _, tree) = CreateTree();
            tree.DefaultExpandAll = true;
            var window = Wpf.ShowOffscreen(tree, 300, 200);
            try
            {
                Wpf.DoEvents();
                Assert.True(rootA.IsExpanded);
                Assert.Equal(5, tree.VisibleNodes.Count);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }
}
