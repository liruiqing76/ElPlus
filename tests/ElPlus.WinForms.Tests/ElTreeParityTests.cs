using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace ElPlus.WinForms.Tests;

/// <summary>ElTree / ElTreeSelect 的 Element Plus 语义对齐测试。</summary>
public sealed class ElTreeParityTests
{
    private static ElTreeNode Node(string text, object? value = null) =>
        new(text) { Value = value ?? text };

    [Fact]
    public void ElTree_DefaultProperties_MatchElementPlus()
    {
        WinFormsTestHost.Run(() =>
        {
            using var tree = new ElTree();
            Assert.False(tree.Checkable);
            Assert.False(tree.CheckStrictly);
            Assert.False(tree.DefaultExpandAll);
            Assert.False(tree.Filterable);
            Assert.Equal(string.Empty, tree.FilterText);
            Assert.True(tree.ExpandOnClickNode);
            Assert.False(tree.CheckOnClickNode);
            Assert.False(tree.Accordion);
            Assert.False(tree.HighlightCurrent);
            Assert.Equal(string.Empty, tree.NodeKey);
            Assert.Null(tree.Props);
            Assert.Null(tree.LoadChildren);
            Assert.False(tree.Draggable);
            Assert.Null(tree.AllowDrag);
            Assert.Null(tree.AllowNodeDrop);
            Assert.Equal(16, tree.Indent);
            Assert.Equal("暂无数据", tree.EmptyText);
            Assert.False(tree.ShowLine);
            Assert.Empty(tree.CheckedValues);
        });
    }

    [Fact]
    public void ElTree_AddRangeAndLoadData_PopulateNodes()
    {
        WinFormsTestHost.Run(() =>
        {
            using var tree = new ElTree();
            tree.AddRange(new[] { Node("A"), Node("B") });
            Assert.Equal(2, tree.Nodes.Count);

            tree.LoadData(new[] { new { Label = "C" } });
            Assert.Single(tree.Nodes);
            Assert.Equal("C", tree.Nodes[0].Text);

            var range = ElTree.ComputeVisibleRowRange(2000, 30, 3000, 300f);
            Assert.Equal(99, range.First);
            Assert.Equal(111, range.Last);
            Assert.Equal((0, -1), ElTree.ComputeVisibleRowRange(0, 30, 0, 300f));

            using var large = new ElTree { Size = new Size(320, 220), ShowLine = true };
            var many = Enumerable.Range(0, 2000).Select(i => Node($"节点{i}")).ToArray();
            large.AddRange(many);
            Assert.Equal(2000, large.VisibleNodes.Count);
            using var bitmap = new Bitmap(320, 220);
            large.DrawToBitmap(bitmap, new Rectangle(0, 0, 320, 220));
        });
    }

    [Fact]
    public void ElTree_SelectNode_RaisesSelectionEvents()
    {
        WinFormsTestHost.Run(() =>
        {
            using var tree = new ElTree();
            var a = Node("A");
            tree.Nodes.Add(a);
            ElTreeNode? selected = null;
            var selectionChanged = 0;
            tree.NodeSelected += (_, e) => selected = e.Node;
            tree.SelectionChanged += (_, _) => selectionChanged++;

            tree.SelectNode(a);

            Assert.Same(a, tree.SelectedNode);
            Assert.Same(a, selected);
            Assert.Equal("A", tree.SelectedValue);
            Assert.Equal(1, selectionChanged);
        });
    }

    [Fact]
    public void ElTree_Checkable_PropagatesToChildrenAndUpdatesCheckedValues()
    {
        WinFormsTestHost.Run(() =>
        {
            using var tree = new ElTree { Checkable = true };
            var parent = Node("P", "p");
            parent.Children.Add(Node("C1", "c1"));
            parent.Children.Add(Node("C2", "c2"));
            tree.Nodes.Add(parent);

            tree.SetChecked(parent, true);

            Assert.True(parent.IsChecked);
            Assert.True(parent.Children[0].IsChecked);
            Assert.True(parent.Children[1].IsChecked);
            Assert.Equal(3, tree.CheckedValues.Count);
            Assert.Contains("c1", tree.CheckedValues);
        });
    }

    [Fact]
    public void ElTree_CheckStrictly_DoesNotPropagate()
    {
        WinFormsTestHost.Run(() =>
        {
            using var tree = new ElTree { Checkable = true, CheckStrictly = true };
            var parent = Node("P", "p");
            parent.Children.Add(Node("C", "c"));
            tree.Nodes.Add(parent);

            tree.SetChecked(parent, true);

            Assert.True(parent.IsChecked);
            Assert.False(parent.Children[0].IsChecked);
        });
    }

    [Fact]
    public void ElTree_SetCheckedKeysAndHalfChecked_Work()
    {
        WinFormsTestHost.Run(() =>
        {
            using var tree = new ElTree { Checkable = true };
            var parent = Node("P", "p");
            parent.Children.Add(Node("C1", "c1"));
            parent.Children.Add(Node("C2", "c2"));
            tree.Nodes.Add(parent);

            tree.SetCheckedKeys(new object?[] { "c1" });

            Assert.True(parent.Children[0].IsChecked);
            Assert.False(parent.Children[1].IsChecked);
            Assert.True(parent.IsIndeterminate);
            Assert.Single(tree.GetHalfCheckedNodes());
            Assert.Single(tree.GetHalfCheckedKeys());
        });
    }

    [Fact]
    public void ElTree_ExpandAndCollapse_UpdateVisibleNodes()
    {
        WinFormsTestHost.Run(() =>
        {
            using var tree = new ElTree();
            var parent = Node("P");
            parent.Children.Add(Node("C"));
            tree.Nodes.Add(parent);
            Assert.Single(tree.VisibleNodes);

            var expanded = 0;
            var collapsed = 0;
            tree.NodeExpanded += (_, _) => expanded++;
            tree.NodeCollapsed += (_, _) => collapsed++;

            tree.ExpandNode(parent);
            Assert.True(parent.IsExpanded);
            Assert.Equal(2, tree.VisibleNodes.Count);
            Assert.Equal(1, expanded);

            tree.CollapseNode(parent);
            Assert.False(parent.IsExpanded);
            Assert.Single(tree.VisibleNodes);
            Assert.Equal(1, collapsed);

            tree.ExpandAll();
            Assert.True(parent.IsExpanded);
            tree.CollapseAll();
            Assert.False(parent.IsExpanded);
        });
    }

    [Fact]
    public void ElTree_Accordion_CollapsesSiblings()
    {
        WinFormsTestHost.Run(() =>
        {
            using var tree = new ElTree { Accordion = true };
            var a = Node("A");
            var b = Node("B");
            a.Children.Add(Node("A1"));
            b.Children.Add(Node("B1"));
            tree.Nodes.Add(a);
            tree.Nodes.Add(b);

            tree.ExpandNode(a);
            tree.ExpandNode(b);

            Assert.False(a.IsExpanded);
            Assert.True(b.IsExpanded);
        });
    }

    [Fact]
    public void ElTree_Filter_KeepsAncestorChain()
    {
        WinFormsTestHost.Run(() =>
        {
            using var tree = new ElTree { Filterable = true };
            var root = Node("Root");
            var target = Node("Target");
            root.Children.Add(Node("Other"));
            root.Children.Add(target);
            target.Children.Add(Node("TargetChild"));
            tree.Nodes.Add(root);

            tree.Filter("Target");

            // 过滤保留匹配节点及其祖先链，与 WPF ElTreeData.Flatten 语义一致。
            Assert.Equal(3, tree.VisibleNodes.Count);
            Assert.Same(root, tree.VisibleNodes[0]);
            Assert.Same(target, tree.VisibleNodes[1]);
            Assert.True(root.IsExpanded);
            Assert.Equal("TargetChild", tree.VisibleNodes[2].Text);
        });
    }

    [Fact]
    public void ElTree_DefaultExpandAllAndKeys_ApplyOnLoad()
    {
        WinFormsTestHost.Run(() =>
        {
            using var tree = new ElTree
            {
                DefaultExpandAll = true,
                DefaultCheckedKeys = new object?[] { "c" },
                Checkable = true,
                NodeKey = "Value",
            };
            var parent = Node("P", "p");
            parent.Children.Add(Node("C", "c"));
            tree.Nodes.Add(parent);

            Assert.True(parent.IsExpanded);
            Assert.True(parent.Children[0].IsChecked);
        });
    }

    [Fact]
    public void ElTree_CurrentNodeKey_SelectsMatchingNode()
    {
        WinFormsTestHost.Run(() =>
        {
            using var tree = new ElTree { NodeKey = "Value", CurrentNodeKey = "b" };
            tree.Nodes.Add(Node("A", "a"));
            tree.Nodes.Add(Node("B", "b"));

            Assert.Equal("B", tree.SelectedNode?.Text);
        });
    }

    [Fact]
    public void ElTree_LoadChildren_InvokedOnExpand()
    {
        WinFormsTestHost.Run(() =>
        {
            using var tree = new ElTree();
            var parent = Node("P");
            parent.IsLeaf = false;
            tree.Nodes.Add(parent);
            var calls = 0;
            tree.LoadChildren = node =>
            {
                calls++;
                return Task.FromResult<IEnumerable<ElTreeNode>>(new[] { Node("Child") });
            };

            tree.ExpandNodeAsync(parent).GetAwaiter().GetResult();

            Assert.Equal(1, calls);
            Assert.Single(parent.Children);
            Assert.True(parent.IsExpanded);
        });
    }

    [Fact]
    public void ElTree_MoveNode_MovesAcrossParents()
    {
        WinFormsTestHost.Run(() =>
        {
            using var tree = new ElTree { Draggable = true };
            var a = Node("A");
            var b = Node("B");
            var moved = Node("M");
            a.Children.Add(moved);
            tree.Nodes.Add(a);
            tree.Nodes.Add(b);

            Assert.True(tree.MoveNode(moved, b, ElTreeDropType.Inner));
            Assert.Single(b.Children);
            Assert.Empty(a.Children);
        });
    }

    [Fact]
    public void ElTree_MoveNode_RejectsSelfAndDescendant()
    {
        WinFormsTestHost.Run(() =>
        {
            using var tree = new ElTree { Draggable = true };
            var parent = Node("P");
            var child = Node("C");
            parent.Children.Add(child);
            tree.Nodes.Add(parent);

            Assert.False(tree.MoveNode(parent, parent, ElTreeDropType.Inner));
            Assert.False(tree.MoveNode(parent, child, ElTreeDropType.Inner));
        });
    }

    [Fact]
    public void ElTree_AllowNodeDrop_DenyStopsMove()
    {
        WinFormsTestHost.Run(() =>
        {
            using var tree = new ElTree { Draggable = true, AllowNodeDrop = (_, _, _) => false };
            var a = Node("A");
            var b = Node("B");
            tree.Nodes.Add(a);
            tree.Nodes.Add(b);

            Assert.False(tree.MoveNode(a, b, ElTreeDropType.Inner));
            Assert.Empty(b.Children);
        });
    }

    [Fact]
    public void ElTreeDragEventArgs_CancelDefaultsFalse()
    {
        var args = new ElTreeNodeDragEventArgs(Node("N"), Node("T"), ElTreeDropType.After);
        Assert.False(args.Cancel);
        Assert.Equal(ElTreeDropType.After, args.DropType);
        Assert.Equal("T", args.Target!.Text);
        Assert.Equal("N", args.Node.Text);
    }

    [Fact]
    public void ElTreeProps_Defaults()
    {
        var props = new ElTreeProps();
        Assert.Equal("Label", props.Label);
        Assert.Equal("Children", props.Children);
        Assert.Equal("IsDisabled", props.Disabled);
        Assert.Equal("IsLeaf", props.IsLeaf);
        Assert.Equal("Value", props.Value);

        var selectProps = new ElTreeSelectProps();
        Assert.Equal("Label", selectProps.Label);
        Assert.Equal("Value", selectProps.Value);
    }

    [Fact]
    public void ElTreeNode_AliasProperties_Mirror()
    {
        var node = new ElTreeNode("Text")
        {
            Disabled = true,
            IsLeaf = true,
            Value = 42,
        };
        Assert.Equal("Text", node.Label);
        Assert.True(node.IsDisabled);
        Assert.True(node.IsLeaf);
        Assert.False(node.HasChildren);
        Assert.Equal(42, node.EffectiveValue);

        node.Label = "Renamed";
        Assert.Equal("Renamed", node.Text);
    }

    [Fact]
    public void ElTreeSelect_Defaults()
    {
        WinFormsTestHost.Run(() =>
        {
            using var select = new ElTreeSelect();
            Assert.False(select.Multiple);
            Assert.False(select.ShowCheckbox);
            Assert.False(select.CheckStrictly);
            Assert.Equal(0, select.MultipleLimit);
            Assert.False(select.CollapseTags);
            Assert.False(select.Clearable);
            Assert.False(select.Filterable);
            Assert.Equal(string.Empty, select.FilterText);
            Assert.Equal("无数据", select.EmptyText);
            Assert.False(select.DefaultExpandAll);
            Assert.False(select.Accordion);
            Assert.True(select.ExpandOnClickNode);
            Assert.False(select.AllowCreate);
            Assert.Null(select.Props);
            Assert.Null(select.ItemsSource);
            Assert.Null(select.LoadChildren);
            Assert.Null(select.RemoteMethod);
            Assert.Equal(0, select.RemoteDebounce);
            Assert.Equal("请选择", select.Placeholder);
            Assert.False(select.IsDropdownOpen);
            Assert.False(select.HasSelection);
            Assert.Equal(string.Empty, select.DisplayText);
            Assert.Empty(select.SelectedLabels);
            Assert.Null(select.SelectedValue);
        });
    }

    [Fact]
    public void ElTreeSelect_SelectedValue_FindsNode()
    {
        WinFormsTestHost.Run(() =>
        {
            using var select = new ElTreeSelect();
            select.Nodes.Add(Node("A", "a"));
            select.Nodes.Add(Node("B", "b"));

            select.SelectedValue = "b";

            Assert.Equal("B", select.SelectedNode?.Text);
            Assert.Equal("B", select.DisplayText);
            Assert.True(select.HasSelection);
        });
    }

    [Fact]
    public void ElTreeSelect_ClearSelection_Resets()
    {
        WinFormsTestHost.Run(() =>
        {
            using var select = new ElTreeSelect();
            select.Nodes.Add(Node("A", "a"));
            select.SelectedValue = "a";
            var changed = 0;
            select.SelectionChanged += (_, _) => changed++;

            select.ClearSelection();

            Assert.False(select.HasSelection);
            Assert.Null(select.SelectedNode);
            Assert.Equal(1, changed);
        });
    }

    [Fact]
    public void ElTreeSelect_Multiple_LabelsAndCollapseTags()
    {
        WinFormsTestHost.Run(() =>
        {
            using var select = new ElTreeSelect { Multiple = true };
            select.Nodes.Add(Node("A", "a"));
            select.Nodes.Add(Node("B", "b"));
            select.Nodes.Add(Node("C", "c"));
            select.SelectedValues = new object?[] { "a", "b", "c" };

            Assert.Equal(3, select.SelectedLabels.Count);
            Assert.Equal("A，B，C", select.DisplayText);

            select.CollapseTags = true;
            Assert.Equal(2, select.SelectedLabels.Count);
            Assert.Equal("A", select.SelectedLabels[0]);
            Assert.Equal("+2", select.SelectedLabels[1]);
            Assert.Equal("A，+2", select.DisplayText);
        });
    }

    [Fact]
    public void ElTreeSelect_ItemsSource_MapsWithProps()
    {
        WinFormsTestHost.Run(() =>
        {
            using var select = new ElTreeSelect
            {
                Props = new ElTreeSelectProps { Label = "Name", Value = "Id" },
            };
            select.ItemsSource = new[] { new { Name = "Alpha", Id = 1 } };

            Assert.Single(select.Nodes);
            Assert.Equal("Alpha", select.Nodes[0].Text);
            Assert.Equal(1, select.Nodes[0].EffectiveValue);
        });
    }

    [Fact]
    public void ElTreeSelect_RemoteDebounce_Clamped()
    {
        WinFormsTestHost.Run(() =>
        {
            using var select = new ElTreeSelect { RemoteDebounce = -5, MultipleLimit = -1 };
            Assert.Equal(0, select.RemoteDebounce);
            Assert.Equal(0, select.MultipleLimit);
        });
    }

    [Fact]
    public void ElTreeSelect_FilterText_Propagates()
    {
        WinFormsTestHost.Run(() =>
        {
            using var select = new ElTreeSelect { Filterable = true };
            select.FilterText = "abc";
            Assert.Equal("abc", select.FilterText);
        });
    }

    [Fact]
    public void ElTreeSelect_DefaultExpandAll_ExpandsNodes()
    {
        WinFormsTestHost.Run(() =>
        {
            using var select = new ElTreeSelect { DefaultExpandAll = true };
            var parent = Node("P");
            parent.Children.Add(Node("C"));
            select.ItemsSource = new[] { parent };

            Assert.True(select.Nodes[0].IsExpanded);
        });
    }

    [Fact]
    public void ElTreeSelect_Dispose_IsClean()
    {
        WinFormsTestHost.Run(() =>
        {
            var select = new ElTreeSelect { RemoteMethod = _ => Task.FromResult<IEnumerable<ElTreeNode>>(System.Array.Empty<ElTreeNode>()) };
            select.FilterText = "x";
            select.Dispose();
            Assert.True(select.IsDisposed);
        });
    }

}
