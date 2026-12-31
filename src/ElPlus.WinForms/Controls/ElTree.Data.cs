using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Drawing;
using System.Reflection;

namespace ElPlus.WinForms;

public partial class ElTree
{

    private void RebuildVisible()
    {
        _visible.Clear();
        var filter = _filterable ? _filterText.Trim() : string.Empty;
        if (filter.Length > 0)
        {
            foreach (var node in Nodes)
            {
                CollectFiltered(node, filter, 0, null);
            }
        }
        else
        {
            foreach (var node in Nodes)
            {
                Collect(node, 0, null);
            }
        }

        var visibleChanged = _visibleNodes.Count != _visible.Count;
        if (!visibleChanged)
        {
            for (var i = 0; i < _visible.Count; i++)
            {
                if (!ReferenceEquals(_visibleNodes[i], _visible[i].Node))
                {
                    visibleChanged = true;
                    break;
                }
            }
        }

        foreach (var entry in _visible)
        {
            entry.Node.Depth = entry.Depth;
        }

        if (visibleChanged)
        {
            _visibleNodes.Clear();
            foreach (var entry in _visible)
            {
                _visibleNodes.Add(entry.Node);
            }
        }

        if (Checkable)
        {
            UpdateCheckedValues();
        }
    }

    private void Collect(ElTreeNode node, int depth, ElTreeNode? parent)
    {
        _visible.Add((node, depth, parent));
        if (!node.IsExpanded)
        {
            return;
        }

        foreach (var child in node.Children)
        {
            Collect(child, depth + 1, node);
        }
    }

    private bool CollectFiltered(ElTreeNode node, string filter, int depth, ElTreeNode? parent)
    {
        var selfMatches = MatchesFilter(node, filter);
        List<(ElTreeNode Node, int Depth, ElTreeNode? Parent)> matchedChildren = new();
        foreach (var child in node.Children)
        {
            if (CollectFiltered(child, filter, depth + 1, node))
            {
                // 该子树匹配，其条目已加入 _visible，移到本地暂存以便前序整体追加。
                matchedChildren.AddRange(_visible);
                _visible.Clear();
            }
        }

        if (!selfMatches && matchedChildren.Count == 0)
        {
            return false;
        }

        // 前序输出：父节点在前，随后是匹配的子孙，与 WPF ElTreeData.Flatten 一致。
        _visible.Add((node, depth, parent));
        _visible.AddRange(matchedChildren);
        if (matchedChildren.Count > 0)
        {
            // 过滤时自动展开命中路径上的祖先，与 Element Plus 行为一致。
            node.IsExpanded = true;
        }

        return true;
    }

    private bool MatchesFilter(ElTreeNode node, string filter)
    {
        if (_filterNodeMethod is not null)
        {
            return _filterNodeMethod(filter, node);
        }

        return node.Text.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private void RecomputeCheckStates(IEnumerable<ElTreeNode> nodes)
    {
        foreach (var node in nodes)
        {
            if (node.Children.Count == 0)
            {
                node.IsIndeterminate = false;
                continue;
            }

            RecomputeCheckStates(node.Children);
            var all = node.Children.All(c => c.IsChecked);
            var none = node.Children.All(c => !c.IsChecked);
            if (all)
            {
                node.IsChecked = true;
                node.IsIndeterminate = false;
            }
            else if (none)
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
    }

    private static void SetCheckedRecursive(ElTreeNode node, bool isChecked)
    {
        node.IsChecked = isChecked;
        node.IsIndeterminate = false;
        foreach (var child in node.Children)
        {
            SetCheckedRecursive(child, isChecked);
        }
    }

    private void UpdateCheckedValues()
    {
        _checkedValues.Clear();
        foreach (var node in EnumerateNodes(Nodes))
        {
            if (node.IsChecked && !node.Disabled)
            {
                _checkedValues.Add(GetNodeKey(node));
            }
        }
    }

    private object? GetNodeKey(ElTreeNode node)
    {
        if (!string.IsNullOrWhiteSpace(_nodeKey) && node.Data is not null)
        {
            var resolved = ElTable.ResolvePath(node.Data, _nodeKey);
            if (resolved is not null)
            {
                return resolved;
            }
        }

        if (_props is not null && node.Data is not null)
        {
            var resolved = ElTable.ResolvePath(node.Data, _props.Value);
            if (resolved is not null)
            {
                return resolved;
            }
        }

        return node.EffectiveValue;
    }

    private object? GetNodeValue(object key) => key;

    private ElTreeNode? FindNode(object? value)
    {
        if (value is null)
        {
            return null;
        }

        foreach (var node in EnumerateNodes(Nodes))
        {
            if (Equals(GetNodeKey(node), value))
            {
                return node;
            }
        }

        return null;
    }

    private ElTreeNode CreateNode(object item) => CreateNode(item, _props ?? new ElTreeProps());

    /// <summary>按字段映射把任意数据项转换为树节点（供 <see cref="ElTreeSelect"/> 复用）。</summary>
    internal static ElTreeNode CreateNode(object item, ElTreeProps props)
    {
        var label = ElTable.ResolvePath(item, props.Label)?.ToString() ?? string.Empty;
        var node = new ElTreeNode(label)
        {
            Data = item,
            Value = ElTable.ResolvePath(item, props.Value),
        };

        if (ElTable.ResolvePath(item, props.Disabled) is bool disabled)
        {
            node.Disabled = disabled;
        }

        if (ElTable.ResolvePath(item, props.IsLeaf) is bool isLeaf)
        {
            node.IsLeaf = isLeaf;
        }

        if (ElTable.ResolvePath(item, props.Children) is IEnumerable children)
        {
            foreach (var child in children)
            {
                if (child is not null)
                {
                    node.Children.Add(CreateNode(child, props));
                }
            }
        }

        return node;
    }

    internal static IEnumerable<ElTreeNode> EnumerateNodes(IEnumerable<ElTreeNode> nodes)
    {
        foreach (var node in nodes)
        {
            yield return node;
            foreach (var child in EnumerateNodes(node.Children))
            {
                yield return child;
            }
        }
    }

    private static void ExpandRecursive(ElTreeNode node)
    {
        if (!node.HasChildren)
        {
            return;
        }

        node.IsExpanded = true;
        foreach (var child in node.Children)
        {
            ExpandRecursive(child);
        }
    }

    /// <summary>递归展开节点及其所有后代（供 <see cref="ElTreeSelect"/> 复用）。</summary>
    internal static void ExpandRecursivePublic(ElTreeNode node) => ExpandRecursive(node);

    private static void CollapseRecursive(ElTreeNode node)
    {
        node.IsExpanded = false;
        foreach (var child in node.Children)
        {
            CollapseRecursive(child);
        }
    }

    private void OnNodesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        RebuildVisible();
        ApplyPendingDefaults();
        ApplyPendingCurrentNodeKey();
        Invalidate();
        NotifyAccessibilityStateChanged();
    }

    /// <summary>把待应用的 <see cref="DefaultExpandAll"/> / <see cref="DefaultExpandedKeys"/> / <see cref="DefaultCheckedKeys"/>
    /// 落到实际节点（节点尚未加入时保持挂起，由 <see cref="OnNodesChanged"/> 重试）。</summary>
    private void ApplyPendingDefaults()
    {
        if (_defaultExpandAll)
        {
            foreach (var node in EnumerateNodes(Nodes))
            {
                if (node.Children.Count > 0)
                {
                    node.IsExpanded = true;
                }
            }
        }

        if (_defaultExpandedKeys is not null)
        {
            var keys = _defaultExpandedKeys.ToList();
            foreach (var node in EnumerateNodes(Nodes))
            {
                if (keys.Any(k => Equals(k, GetNodeKey(node))))
                {
                    node.IsExpanded = true;
                }
            }
        }

        if (_defaultCheckedKeys is not null)
        {
            var keys = _defaultCheckedKeys.ToList();
            foreach (var node in EnumerateNodes(Nodes))
            {
                if (keys.Any(k => Equals(k, GetNodeKey(node))))
                {
                    SetChecked(node, true);
                }
            }
        }
    }

    private int RowHeight => ScaleDip(30);
}
