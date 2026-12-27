using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Drawing;
using System.Reflection;

namespace ElPlus.WinForms;

public partial class ElTree
{
    /// <inheritdoc />
    protected override void OnThemeChanged()
    {
        Invalidate();
        base.OnThemeChanged();
    }

    /// <inheritdoc />
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        ClampScroll();
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        ScrollBy(e.Delta > 0 ? -3 : 3);
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var index = HitTestRow(e.Y);
        if (_dragging)
        {
            UpdateDragTarget(e.X, e.Y);
            return;
        }

        if (index != _hoverIndex)
        {
            _hoverIndex = index;
            _hoverNode = index >= 0 && index < _visible.Count ? _visible[index].Node : null;
            _hoverOnCheckbox = IsOnCheckbox(e.X, _hoverNode is null ? 0 : _visible[index].Depth);
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoverIndex = -1;
        _hoverNode = null;
        _hoverOnCheckbox = false;
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        Focus();
        RebuildVisible();
        var index = HitTestRow(e.Y);
        if (index < 0 || index >= _visible.Count)
        {
            return;
        }

        var node = _visible[index].Node;
        if (!Draggable || (AllowDrag is not null && !AllowDrag(node)))
        {
            return;
        }

        var args = new ElTreeNodeDragEventArgs(node, null, ElTreeDropType.Inner);
        NodeDragStart?.Invoke(this, args);
        if (args.Cancel)
        {
            return;
        }

        _dragSource = node;
        _dragTarget = null;
        _dragging = true;
        Capture = true;
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        if (_dragging)
        {
            FinishDrag();
            return;
        }

        if (!Enabled)
        {
            return;
        }

        RebuildVisible();
        var index = HitTestRow(e.Y);
        if (index < 0 || index >= _visible.Count)
        {
            return;
        }

        var (node, depth, _) = _visible[index];
        if (IsOnCheckbox(e.X, depth) && Checkable && !node.Disabled)
        {
            ToggleCheck(node);
            return;
        }

        if (IsOnChevron(e.X, depth) && node.HasChildren)
        {
            ToggleNode(node);
            return;
        }

        if (node.Disabled)
        {
            return;
        }

        SelectNode(node);
        if (CheckOnClickNode && Checkable)
        {
            ToggleCheck(node);
        }
        else if (ExpandOnClickNode && node.HasChildren)
        {
            // 点击行只展开不折叠（折叠由箭头负责），与 WPF ElTree 的 ExpandNodeAsync 语义一致。
            ExpandNode(node);
        }
    }

    /// <inheritdoc />
    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        if (!Enabled || e.Button != MouseButtons.Left)
        {
            return;
        }

        RebuildVisible();
        var index = HitTestRow(e.Y);
        if (index >= 0 && index < _visible.Count && _visible[index].Node.HasChildren)
        {
            ToggleNode(_visible[index].Node);
        }
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!Enabled || Nodes.Count == 0)
        {
            return;
        }

        RebuildVisible();
        if (_visible.Count == 0)
        {
            return;
        }

        var currentIndex = _selectedNode is null ? -1 : _visible.FindIndex(v => ReferenceEquals(v.Node, _selectedNode));
        var nextIndex = currentIndex;
        switch (e.KeyCode)
        {
            case Keys.Down:
                nextIndex = Math.Min(_visible.Count - 1, currentIndex + 1);
                break;
            case Keys.Up:
                nextIndex = Math.Max(0, currentIndex - 1);
                break;
            case Keys.Home:
                nextIndex = 0;
                break;
            case Keys.End:
                nextIndex = _visible.Count - 1;
                break;
            case Keys.Space:
                if (Checkable && currentIndex >= 0)
                {
                    ToggleCheck(_visible[currentIndex].Node);
                    e.Handled = true;
                    return;
                }

                break;
            case Keys.Right:
                if (currentIndex >= 0)
                {
                    var (node, _, _) = _visible[currentIndex];
                    if (node.HasChildren && !node.IsExpanded)
                    {
                        ExpandNode(node);
                        e.Handled = true;
                        return;
                    }

                    if (node.IsExpanded && currentIndex + 1 < _visible.Count)
                    {
                        nextIndex = currentIndex + 1;
                    }
                }

                break;
            case Keys.Left:
                if (currentIndex >= 0)
                {
                    var (node, _, parent) = _visible[currentIndex];
                    if (node.HasChildren && node.IsExpanded)
                    {
                        CollapseNode(node);
                        e.Handled = true;
                        return;
                    }

                    if (parent is not null)
                    {
                        nextIndex = _visible.FindIndex(v => ReferenceEquals(v.Node, parent));
                    }
                }

                break;
            default:
                return;
        }

        if (nextIndex >= 0 && nextIndex < _visible.Count && nextIndex != currentIndex)
        {
            var target = _visible[nextIndex].Node;
            if (!target.Disabled)
            {
                SelectedNode = target;
                EnsureVisible(nextIndex);
            }

            e.Handled = true;
        }
        else if (e.KeyCode is Keys.Left or Keys.Right)
        {
            e.Handled = true;
        }
    }

    /// <inheritdoc />
    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Up or Keys.Down or Keys.Left or Keys.Right or Keys.Home or Keys.End or Keys.Space || base.IsInputKey(keyData);

    private void ScrollBy(int rows)
    {
        var maxScroll = Math.Max(0, (int)Math.Ceiling((double)_visible.Count * RowHeight - Height));
        var next = ElMath.Clamp(_scrollOffset + rows * RowHeight, 0, maxScroll);
        if (next != _scrollOffset)
        {
            _scrollOffset = next;
            Invalidate();
        }
    }

    private void EnsureVisible(int visibleIndex)
    {
        if (visibleIndex < 0)
        {
            return;
        }

        var rowHeight = RowHeight;
        var top = visibleIndex * rowHeight;
        var bottom = top + rowHeight;
        if (top < _scrollOffset)
        {
            _scrollOffset = top;
        }
        else if (bottom > _scrollOffset + Height)
        {
            _scrollOffset = (int)(bottom - Height);
        }

        ClampScroll();
    }

    private void ClampScroll()
    {
        var maxScroll = Math.Max(0, (int)Math.Ceiling((double)_visible.Count * RowHeight - Height));
        _scrollOffset = ElMath.Clamp(_scrollOffset, 0, maxScroll);
    }

    private int HitTestRow(int y) => (y + _scrollOffset) / RowHeight;

    private bool IsOnChevron(int x, int depth)
    {
        var padLeft = ScaleF(8f);
        var left = padLeft + depth * ScaleF(Indent);
        return x >= left && x <= left + ScaleF(18f);
    }

    private bool IsOnCheckbox(int x, int depth)
    {
        if (!Checkable)
        {
            return false;
        }

        var left = ScaleF(8f) + depth * ScaleF(Indent) + ScaleF(18f) + ScaleF(4f);
        return x >= left && x <= left + ScaleF(16f);
    }

    private void UpdateDragTarget(int x, int y)
    {
        var index = HitTestRow(y);
        ElTreeNode? target = null;
        var dropType = ElTreeDropType.Inner;
        if (index >= 0 && index < _visible.Count)
        {
            var rowTop = index * RowHeight - _scrollOffset;
            var ratio = RowHeight <= 0 ? 0.5f : (y - rowTop) / (float)RowHeight;
            dropType = ratio < 0.25f
                ? ElTreeDropType.Before
                : ratio > 0.75f ? ElTreeDropType.After : ElTreeDropType.Inner;
            target = _visible[index].Node;
        }

        if (ReferenceEquals(target, _dragTarget) && dropType == _dragDropType)
        {
            if (target is not null && _dragSource is not null)
            {
                NodeDragOver?.Invoke(this, new ElTreeNodeDragEventArgs(_dragSource, target, dropType));
            }

            return;
        }

        if (_dragTarget is not null && _dragSource is not null)
        {
            NodeDragLeave?.Invoke(this, new ElTreeNodeDragEventArgs(_dragSource, _dragTarget, _dragDropType));
        }

        _dragTarget = target;
        _dragDropType = dropType;
        if (target is not null && _dragSource is not null)
        {
            NodeDragEnter?.Invoke(this, new ElTreeNodeDragEventArgs(_dragSource, target, dropType));
            NodeDragOver?.Invoke(this, new ElTreeNodeDragEventArgs(_dragSource, target, dropType));
        }

        Invalidate();
    }

    private void FinishDrag()
    {
        _dragging = false;
        Capture = false;
        var source = _dragSource;
        var target = _dragTarget;
        var dropType = _dragDropType;
        _dragSource = null;
        _dragTarget = null;
        if (source is null)
        {
            return;
        }

        var dropped = false;
        if (target is not null && CanDrop(source, target))
        {
            MoveNodeCore(source, target, dropType);
            NodeDrop?.Invoke(this, new ElTreeNodeDragEventArgs(source, target, dropType));
            dropped = true;
        }

        NodeDragEnd?.Invoke(this, new ElTreeNodeDragEventArgs(source, target, dropType));
        if (dropped)
        {
            RebuildVisible();
        }

        Invalidate();
    }

    private bool CanDrop(ElTreeNode source, ElTreeNode target)
    {
        if (target.Disabled || ReferenceEquals(source, target) || IsInSubtree(source, target))
        {
            return false;
        }

        return AllowNodeDrop is null || AllowNodeDrop(source, target, _dragDropType);
    }

    private static bool IsInSubtree(ElTreeNode root, ElTreeNode candidate)
    {
        foreach (var child in root.Children)
        {
            if (ReferenceEquals(child, candidate) || IsInSubtree(child, candidate))
            {
                return true;
            }
        }

        return false;
    }

    private void MoveNodeCore(ElTreeNode source, ElTreeNode target, ElTreeDropType dropType)
    {
        if (dropType == ElTreeDropType.Inner)
        {
            Detach(source);
            target.Children.Add(source);
            target.IsExpanded = true;
            target.IsLeaf = false;
        }
        else
        {
            var siblings = FindSiblings(target);
            var sourceIndex = siblings.IndexOf(source);
            var targetIndex = siblings.IndexOf(target);
            if (sourceIndex < 0)
            {
                Detach(source);
            }

            if (sourceIndex >= 0 && sourceIndex < targetIndex)
            {
                targetIndex--;
            }

            if (sourceIndex >= 0)
            {
                siblings.Remove(source);
            }

            var insertIndex = dropType == ElTreeDropType.Before ? targetIndex : targetIndex + 1;
            siblings.Insert(ElMath.Clamp(insertIndex, 0, siblings.Count), source);
        }

        RecomputeCheckStates(Nodes);
        RebuildVisible();
    }

    private List<ElTreeNode> FindSiblings(ElTreeNode node)
    {
        foreach (var root in Nodes)
        {
            var siblings = FindSiblingsIn(root, node);
            if (siblings is not null)
            {
                return siblings;
            }
        }

        return Nodes.ToList();
    }

    private static List<ElTreeNode>? FindSiblingsIn(ElTreeNode root, ElTreeNode node)
    {
        if (root.Children.Contains(node))
        {
            return root.Children;
        }

        foreach (var child in root.Children)
        {
            var siblings = FindSiblingsIn(child, node);
            if (siblings is not null)
            {
                return siblings;
            }
        }

        return null;
    }

    private void Detach(ElTreeNode node)
    {
        if (Nodes.Remove(node))
        {
            return;
        }

        foreach (var root in Nodes)
        {
            if (DetachFrom(root, node))
            {
                return;
            }
        }
    }

    private static bool DetachFrom(ElTreeNode parent, ElTreeNode node)
    {
        if (parent.Children.Remove(node))
        {
            return true;
        }

        foreach (var child in parent.Children)
        {
            if (DetachFrom(child, node))
            {
                return true;
            }
        }

        return false;
    }

    private void CollapseSiblings(ElTreeNode node)
    {
        var siblings = FindSiblings(node);
        foreach (var sibling in siblings)
        {
            if (!ReferenceEquals(sibling, node) && sibling.IsExpanded)
            {
                sibling.IsExpanded = false;
            }
        }
    }

    private async Task LoadChildrenAsync(ElTreeNode node)
    {
        if (node.Children.Count > 0 || node.IsLeaf != false || _loadChildren is null || node.IsLoading)
        {
            return;
        }

        node.IsLoading = true;
        Invalidate();
        try
        {
            var children = await _loadChildren(node).ConfigureAwait(true);
            if (children is null)
            {
                return;
            }

            node.Children.Clear();
            foreach (var child in children)
            {
                if (child is not null)
                {
                    node.Children.Add(child);
                }
            }

            node.IsLeaf = node.Children.Count == 0 ? true : false;
        }
        catch (Exception)
        {
            node.IsLeaf = true;
        }
        finally
        {
            node.IsLoading = false;
        }
    }
}
