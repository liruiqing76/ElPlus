using System;
using System.Windows.Forms;

namespace ElPlus.WinForms;

public partial class ElTree
{
    /// <inheritdoc />
    protected override AccessibleObject CreateAccessibilityInstance() => new ElTreeAccessibleObject(this);

    internal void NotifyAccessibilitySelectionChanged()
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        AccessibilityNotifyClients(AccessibleEvents.Selection, 0);
        AccessibilityNotifyClients(AccessibleEvents.StateChange, 0);
    }

    internal void NotifyAccessibilityStateChanged()
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        AccessibilityNotifyClients(AccessibleEvents.StateChange, 0);
    }

    private static string GetAccessibleNodeText(ElTreeNode node)
    {
        if (!string.IsNullOrWhiteSpace(node.Text))
        {
            return node.Text;
        }

        return node.EffectiveValue?.ToString() ?? string.Empty;
    }

    private sealed class ElTreeAccessibleObject : Control.ControlAccessibleObject
    {
        private readonly ElTree _owner;

        public ElTreeAccessibleObject(ElTree owner)
            : base(owner)
        {
            _owner = owner;
        }

        public override string? Name
        {
            get
            {
                var explicitName = _owner.AccessibleName;
                return string.IsNullOrWhiteSpace(explicitName) ? ElWinLocale.Current.Get("el.a11y.tree") : explicitName;
            }
            set => _owner.AccessibleName = value;
        }

        public override AccessibleRole Role => _owner.AccessibleRole;

        public override AccessibleStates State
        {
            get
            {
                var state = AccessibleStates.None;
                if (!_owner.Enabled)
                {
                    state |= AccessibleStates.Unavailable;
                }

                if (_owner.Focused)
                {
                    state |= AccessibleStates.Focused;
                }

                return state;
            }
        }

        public override string? Value
        {
            get => _owner._selectedNode is { } node ? GetAccessibleNodeText(node) : string.Empty;
            set
            {
                if (string.IsNullOrEmpty(value))
                {
                    _owner.SelectedNode = null;
                    return;
                }

                foreach (var node in EnumerateNodes(_owner.Nodes))
                {
                    if (string.Equals(GetAccessibleNodeText(node), value, StringComparison.Ordinal))
                    {
                        _owner.SelectedNode = node;
                        return;
                    }
                }
            }
        }

        public override int GetChildCount() => _owner.Nodes.Count;

        public override AccessibleObject? GetChild(int index) =>
            index >= 0 && index < _owner.Nodes.Count
                ? new NodeAccessibleObject(_owner, this, _owner.Nodes[index])
                : null;

        private sealed class NodeAccessibleObject : AccessibleObject
        {
            private readonly ElTree _owner;
            private readonly AccessibleObject _parent;
            private readonly ElTreeNode _node;

            public NodeAccessibleObject(ElTree owner, AccessibleObject parent, ElTreeNode node)
            {
                _owner = owner;
                _parent = parent;
                _node = node;
            }

            public override string? Name => GetAccessibleNodeText(_node);

            public override AccessibleRole Role => AccessibleRole.OutlineItem;

            public override AccessibleStates State
            {
                get
                {
                    var state = AccessibleStates.Selectable;
                    if (ReferenceEquals(_owner._selectedNode, _node) ||
                        (_owner._selectedNode is null && _node.IsSelected))
                    {
                        state |= AccessibleStates.Selected;
                    }

                    if (_owner.Checkable && _node.IsChecked)
                    {
                        state |= AccessibleStates.Checked;
                    }

                    if (_owner.Checkable && _node.IsIndeterminate)
                    {
                        state |= AccessibleStates.Indeterminate;
                    }

                    if (_node.HasChildren)
                    {
                        state |= _node.IsExpanded ? AccessibleStates.Expanded : AccessibleStates.Collapsed;
                    }

                    if (_node.IsLoading)
                    {
                        state |= AccessibleStates.Busy;
                    }

                    if (_node.Disabled || !_owner.Enabled)
                    {
                        state |= AccessibleStates.Unavailable;
                    }

                    return state;
                }
            }

            public override string? Value
            {
                get => Name;
                set { }
            }

            public override string? DefaultAction => _node.Disabled || !_owner.Enabled ? null : "选择";

            public override AccessibleObject? Parent => _parent;

            public override int GetChildCount() => _node.Children.Count;

            public override AccessibleObject? GetChild(int index) =>
                index >= 0 && index < _node.Children.Count
                    ? new NodeAccessibleObject(_owner, this, _node.Children[index])
                    : null;

            public override void DoDefaultAction()
            {
                if (!_node.Disabled && _owner.Enabled)
                {
                    _owner.SelectNode(_node);
                }
            }
        }
    }
}
