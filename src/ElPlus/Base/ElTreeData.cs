namespace ElPlus;

/// <summary>
/// 树数据的纯逻辑工具：扁平化（按展开状态或过滤关键字）、查找与懒加载。
/// <see cref="ElTreeSelect"/> 与后续 M5 的 <c>ElTree</c> 共享同一套算法。
/// </summary>
public static class ElTreeData
{
    /// <summary>
    /// 把树节点扁平化为列表。过滤文本非空时忽略展开状态，只返回匹配节点及其祖先链；
    /// 同时写入每个节点的 <see cref="ElTreeNode.Depth"/> 与 <see cref="ElTreeNode.Indent"/>。
    /// </summary>
    /// <param name="nodes">根节点集合。</param>
    /// <param name="filterText">过滤关键字（按 <see cref="ElTreeNode.Label"/> 忽略大小写包含匹配）；null / 空表示不过滤。</param>
    /// <param name="indent">每级缩进（DIP），默认 16。</param>
    public static IReadOnlyList<ElTreeNode> Flatten(IEnumerable<ElTreeNode>? nodes, string? filterText = null, double indent = 16d)
    {
        var result = new List<ElTreeNode>();
        if (nodes is null)
        {
            return result;
        }

        var filter = filterText?.Trim() ?? string.Empty;
        foreach (var node in nodes)
        {
            Visit(node, 0, filter, indent, result);
        }

        return result;
    }

    private static bool Visit(ElTreeNode node, int depth, string filter, double indent, List<ElTreeNode> result)
    {
        node.Depth = depth;
        node.Indent = depth * indent;

        if (filter.Length == 0)
        {
            result.Add(node);
            if (node.IsExpanded)
            {
                foreach (var child in node.Children)
                {
                    Visit(child, depth + 1, filter, indent, result);
                }
            }

            return true;
        }

        var selfMatches = node.Label.Contains(filter, StringComparison.OrdinalIgnoreCase);
        var matchedChildren = new List<ElTreeNode>();
        var anyChildMatches = false;
        foreach (var child in node.Children)
        {
            var childDepth = depth + 1;
            if (ContainsMatch(child, filter))
            {
                anyChildMatches = true;
                Visit(child, childDepth, filter, indent, matchedChildren);
            }
        }

        if (selfMatches || anyChildMatches)
        {
            result.Add(node);
            if (anyChildMatches)
            {
                result.AddRange(matchedChildren);
            }

            return true;
        }

        return false;
    }

    private static bool ContainsMatch(ElTreeNode node, string filter)
    {
        if (node.Label.Contains(filter, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        foreach (var child in node.Children)
        {
            if (ContainsMatch(child, filter))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>按值查找节点（深度优先）。</summary>
    /// <param name="nodes">根节点集合。</param>
    /// <param name="value">目标值（与 <see cref="ElTreeNode.EffectiveValue"/> 比较）。</param>
    public static ElTreeNode? FindByValue(IEnumerable<ElTreeNode>? nodes, object? value)
    {
        if (nodes is null)
        {
            return null;
        }

        foreach (var node in nodes)
        {
            if (Equals(node.EffectiveValue, value))
            {
                return node;
            }

            var found = FindByValue(node.Children, value);
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>查找从根到指定值节点的路径（含该节点本身）；找不到时返回空列表。</summary>
    /// <param name="nodes">根节点集合。</param>
    /// <param name="value">目标值。</param>
    public static IReadOnlyList<ElTreeNode> FindPath(IEnumerable<ElTreeNode>? nodes, object? value)
    {
        var path = new List<ElTreeNode>();
        if (nodes is not null && FindPathCore(nodes, value, path))
        {
            return path;
        }

        path.Clear();
        return path;
    }

    private static bool FindPathCore(IEnumerable<ElTreeNode> nodes, object? value, List<ElTreeNode> path)
    {
        foreach (var node in nodes)
        {
            path.Add(node);
            if (Equals(node.EffectiveValue, value) || FindPathCore(node.Children, value, path))
            {
                return true;
            }

            path.RemoveAt(path.Count - 1);
        }

        return false;
    }

    /// <summary>
    /// 展开指定节点并懒加载其子节点：当节点声明为非叶子（<see cref="ElTreeNode.IsLeaf"/> = false）且当前没有子节点时，
    /// 调用 <paramref name="loader"/> 获取子节点并加入。加载失败时不抛出，保持原状。
    /// </summary>
    /// <param name="node">要展开的节点。</param>
    /// <param name="loader">子节点加载器；null 表示不加载。</param>
    /// <returns>本次是否实际加载了子节点。</returns>
    public static async Task<bool> ExpandAsync(ElTreeNode node, Func<ElTreeNode, Task<IEnumerable<ElTreeNode>>>? loader)
    {
        ArgumentNullException.ThrowIfNull(node);
        node.IsExpanded = true;
        if (node.Children.Count > 0 || node.IsLeaf != false || loader is null || node.IsLoading)
        {
            return false;
        }

        node.IsLoading = true;
        try
        {
            var children = await loader(node).ConfigureAwait(true);
            if (children is null)
            {
                return false;
            }

            var added = false;
            foreach (var child in children)
            {
                node.Children.Add(child);
                added = true;
            }

            return added;
        }
        catch (Exception)
        {
            return false;
        }
        finally
        {
            node.IsLoading = false;
        }
    }

    /// <summary>
    /// 设置节点勾选状态（级联模式）。会同步设置所有后代节点；调用方随后应调用
    /// <see cref="RecomputeCheckStates"/> 重新计算祖先节点的全选 / 半选状态。
    /// </summary>
    /// <param name="node">目标节点。</param>
    /// <param name="isChecked">true 勾选，false 取消。</param>
    /// <param name="cascade">是否级联到所有后代，默认 true。</param>
    public static void SetChecked(ElTreeNode node, bool isChecked, bool cascade = true)
    {
        ArgumentNullException.ThrowIfNull(node);
        node.IsChecked = isChecked;
        node.IsIndeterminate = false;
        if (!cascade)
        {
            return;
        }

        foreach (var child in node.Children)
        {
            SetChecked(child, isChecked, true);
        }
    }

    /// <summary>
    /// 自底向上重新计算整棵树的勾选 / 半选状态：
    /// 叶子保留自身勾选状态；有子节点的节点在所有子节点都勾选时为勾选，部分勾选（或含半选子节点）时为半选，其余为未勾选。
    /// </summary>
    /// <param name="roots">根节点集合。</param>
    public static void RecomputeCheckStates(IEnumerable<ElTreeNode>? roots)
    {
        if (roots is null)
        {
            return;
        }

        foreach (var root in roots)
        {
            RecomputeNode(root);
        }
    }

    private static void RecomputeNode(ElTreeNode node)
    {
        if (node.Children.Count == 0)
        {
            node.IsIndeterminate = false;
            return;
        }

        foreach (var child in node.Children)
        {
            RecomputeNode(child);
        }

        var allChecked = true;
        var noneChecked = true;
        foreach (var child in node.Children)
        {
            if (child.IsIndeterminate)
            {
                allChecked = false;
                noneChecked = false;
                break;
            }

            if (child.IsChecked)
            {
                noneChecked = false;
            }
            else
            {
                allChecked = false;
            }
        }

        if (allChecked)
        {
            node.IsChecked = true;
            node.IsIndeterminate = false;
        }
        else if (noneChecked)
        {
            node.IsChecked = false;
            node.IsIndeterminate = false;
        }
        else
        {
            node.IsChecked = false;
            node.IsIndeterminate = true;
        }
    }

    /// <summary>收集所有处于勾选状态的节点（含全选的父节点，深度优先）。</summary>
    /// <param name="roots">根节点集合。</param>
    public static IReadOnlyList<ElTreeNode> GetCheckedNodes(IEnumerable<ElTreeNode>? roots)
    {
        var result = new List<ElTreeNode>();
        CollectChecked(roots, result);
        return result;
    }

    private static void CollectChecked(IEnumerable<ElTreeNode>? nodes, List<ElTreeNode> result)
    {
        if (nodes is null)
        {
            return;
        }

        foreach (var node in nodes)
        {
            if (node.IsChecked)
            {
                result.Add(node);
            }

            CollectChecked(node.Children, result);
        }
    }

    /// <summary>收集所有处于勾选状态的节点的值（深度优先）。</summary>
    /// <param name="roots">根节点集合。</param>
    public static IReadOnlyList<object?> GetCheckedValues(IEnumerable<ElTreeNode>? roots)
    {
        var result = new List<object?>();
        foreach (var node in GetCheckedNodes(roots))
        {
            result.Add(node.EffectiveValue);
        }

        return result;
    }
}
