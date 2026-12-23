namespace ElPlus.Tests;

[Collection("M4")]
public class ElTreeDataTests
{
    private static List<ElTreeNode> CreateTree() => new()
    {
        new ElTreeNode
        {
            Label = "浙江",
            Value = "zj",
            IsExpanded = true,
            Children =
            {
                new ElTreeNode { Label = "杭州", Value = "hz" },
                new ElTreeNode { Label = "宁波", Value = "nb" },
            },
        },
        new ElTreeNode
        {
            Label = "江苏",
            Value = "js",
            Children =
            {
                new ElTreeNode { Label = "南京", Value = "nj" },
            },
        },
    };

    [Fact]
    public void Flatten_ShouldRespectExpandedState_AndSetDepthAndIndent()
    {
        var nodes = CreateTree();
        var visible = ElTreeData.Flatten(nodes, null, 20d);
        Assert.Equal(4, visible.Count);
        Assert.Equal("浙江", visible[0].Label);
        Assert.Equal("杭州", visible[1].Label);
        Assert.Equal("宁波", visible[2].Label);
        Assert.Equal("江苏", visible[3].Label);
        Assert.Equal(0, visible[3].Depth);
        Assert.Equal(0, visible[0].Depth);
        Assert.Equal(1, visible[1].Depth);
        Assert.Equal(20d, visible[1].Indent);
        Assert.Equal(new System.Windows.Thickness(20, 0, 0, 0), visible[1].IndentMargin);

        nodes[0].IsExpanded = false;
        var collapsed = ElTreeData.Flatten(nodes);
        Assert.Equal(2, collapsed.Count);
        Assert.Equal("浙江", collapsed[0].Label);
        Assert.Equal("江苏", collapsed[1].Label);
    }

    [Fact]
    public void Flatten_Filter_ShouldIncludeMatchesAndAncestors_IgnoringCollapsedState()
    {
        var nodes = CreateTree();
        var filtered = ElTreeData.Flatten(nodes, "宁");
        Assert.Equal(new[] { "浙江", "宁波" }, filtered.Select(n => n.Label).ToArray());
        Assert.Equal(0, filtered[0].Depth);
        Assert.Equal(1, filtered[1].Depth);
    }

    [Fact]
    public void Flatten_Filter_ShouldBeCaseInsensitive_AndReturnEmptyWhenNoMatch()
    {
        var nodes = new List<ElTreeNode> { new() { Label = "Alpha" }, new() { Label = "Beta" } };
        Assert.Single(ElTreeData.Flatten(nodes, "alp"));
        Assert.Empty(ElTreeData.Flatten(nodes, "zzz"));
    }

    [Fact]
    public void Flatten_NullOrEmpty_ShouldReturnEmpty()
    {
        Assert.Empty(ElTreeData.Flatten(null));
        Assert.Empty(ElTreeData.Flatten(Array.Empty<ElTreeNode>()));
    }

    [Fact]
    public void FindByValue_ShouldSearchNestedNodes()
    {
        var nodes = CreateTree();
        var found = ElTreeData.FindByValue(nodes, "nb");
        Assert.NotNull(found);
        Assert.Equal("宁波", found!.Label);
        Assert.Null(ElTreeData.FindByValue(nodes, "missing"));
        Assert.Null(ElTreeData.FindByValue(null, "zj"));
    }

    [Fact]
    public void FindPath_ShouldReturnRootToLeafPath()
    {
        var nodes = CreateTree();
        var path = ElTreeData.FindPath(nodes, "nb");
        Assert.Equal(new[] { "浙江", "宁波" }, path.Select(n => n.Label).ToArray());
        Assert.Empty(ElTreeData.FindPath(nodes, "missing"));
    }

    [Fact]
    public void NodeEffectiveValue_ShouldFallbackToLabel()
    {
        var node = new ElTreeNode { Label = "叶子" };
        Assert.Equal("叶子", node.EffectiveValue);
        node.Value = 42;
        Assert.Equal(42, node.EffectiveValue);
        Assert.False(node.HasChildren);
        node.IsLeaf = false;
        Assert.True(node.HasChildren);
    }

    [Fact]
    public async Task ExpandAsync_ShouldLoadChildren_WhenNonLeafAndEmpty()
    {
        var node = new ElTreeNode { Label = "懒加载", IsLeaf = false };
        var calls = 0;
        var loaded = await ElTreeData.ExpandAsync(node, _ =>
        {
            calls++;
            return Task.FromResult<IEnumerable<ElTreeNode>>(new[] { new ElTreeNode { Label = "子 1" }, new ElTreeNode { Label = "子 2" } });
        });

        Assert.True(loaded);
        Assert.True(node.IsExpanded);
        Assert.Equal(1, calls);
        Assert.Equal(2, node.Children.Count);
        Assert.False(node.IsLoading);
    }

    [Fact]
    public async Task ExpandAsync_ShouldNotLoad_WhenLeafOrHasChildrenOrNoLoader()
    {
        var leaf = new ElTreeNode { Label = "叶子" };
        Assert.False(await ElTreeData.ExpandAsync(leaf, _ => throw new InvalidOperationException()));

        var withChildren = new ElTreeNode { Label = "有子节点" };
        withChildren.Children.Add(new ElTreeNode { Label = "子" });
        Assert.False(await ElTreeData.ExpandAsync(withChildren, _ => throw new InvalidOperationException()));

        var noLoader = new ElTreeNode { Label = "无加载器", IsLeaf = false };
        Assert.False(await ElTreeData.ExpandAsync(noLoader, null));
        Assert.True(noLoader.IsExpanded);
    }

    [Fact]
    public async Task ExpandAsync_ShouldSwallowLoaderException()
    {
        var node = new ElTreeNode { Label = "失败", IsLeaf = false };
        var loaded = await ElTreeData.ExpandAsync(node, _ => Task.FromException<IEnumerable<ElTreeNode>>(new InvalidOperationException("boom")));
        Assert.False(loaded);
        Assert.Empty(node.Children);
        Assert.False(node.IsLoading);
    }
}
