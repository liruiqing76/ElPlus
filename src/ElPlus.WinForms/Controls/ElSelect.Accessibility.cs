using System;
using System.Windows.Forms;

namespace ElPlus.WinForms;

public partial class ElSelect
{
    /// <inheritdoc />
    protected override AccessibleObject CreateAccessibilityInstance() => new ElSelectAccessibleObject(this);

    internal void NotifyAccessibilitySelectionChanged(int index)
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        AccessibilityNotifyClients(AccessibleEvents.Selection, index >= 0 ? index + 1 : 0);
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

    private bool IsOptionSelected(int index)
    {
        if (index < 0 || index >= _items.Count)
        {
            return false;
        }

        return _multiple ? _selectedOptions.Contains(_items[index]) : _selectedIndex == index;
    }

    private sealed class ElSelectAccessibleObject : Control.ControlAccessibleObject
    {
        private readonly ElSelect _owner;

        public ElSelectAccessibleObject(ElSelect owner)
            : base(owner)
        {
            _owner = owner;
        }

        public override string? Name
        {
            get
            {
                var explicitName = _owner.AccessibleName;
                if (!string.IsNullOrWhiteSpace(explicitName))
                {
                    return explicitName;
                }

                return _owner.DisplayText;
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

                state |= _owner.IsDropDownOpen ? AccessibleStates.Expanded : AccessibleStates.Collapsed;
                if (_owner.Multiple)
                {
                    state |= AccessibleStates.MultiSelectable;
                }

                return state;
            }
        }

        public override string? Description => _owner.Placeholder;

        public override string? Value
        {
            get => _owner.Multiple
                ? string.Join(", ", _owner.SelectedLabels)
                : (_owner.SelectedItem is { } selected ? _owner.LabelOf(selected) : string.Empty);
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    _owner.ClearSelection();
                    return;
                }

                for (var i = 0; i < _owner._items.Count; i++)
                {
                    if (string.Equals(_owner.LabelOf(_owner._items[i]), value, StringComparison.OrdinalIgnoreCase))
                    {
                        _owner.CommitSelection(_owner._items[i]);
                        return;
                    }
                }
            }
        }

        public override int GetChildCount() => _owner._items.Count;

        public override AccessibleObject? GetChild(int index) =>
            index >= 0 && index < _owner._items.Count
                ? new OptionAccessibleObject(_owner, this, index)
                : null;

        private sealed class OptionAccessibleObject : AccessibleObject
        {
            private readonly ElSelect _owner;
            private readonly ElSelectAccessibleObject _parent;
            private readonly int _index;

            public OptionAccessibleObject(ElSelect owner, ElSelectAccessibleObject parent, int index)
            {
                _owner = owner;
                _parent = parent;
                _index = index;
            }

            public override string? Name =>
                _index >= 0 && _index < _owner._items.Count ? _owner.LabelOf(_owner._items[_index]) : string.Empty;

            public override AccessibleRole Role => AccessibleRole.ListItem;

            public override AccessibleStates State
            {
                get
                {
                    if (_index < 0 || _index >= _owner._items.Count)
                    {
                        return AccessibleStates.Unavailable;
                    }

                    var state = AccessibleStates.Selectable;
                    if (_owner.IsOptionSelected(_index))
                    {
                        state |= AccessibleStates.Selected;
                    }

                    if (_owner._items[_index].Disabled || !_owner.Enabled)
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

            public override string? DefaultAction =>
                _index >= 0 && _index < _owner._items.Count && !_owner._items[_index].Disabled && _owner.Enabled
                    ? ElWinLocale.Current.Get("el.a11y.selectOption")
                    : null;

            public override AccessibleObject? Parent => _parent;

            public override void DoDefaultAction()
            {
                if (_index >= 0 && _index < _owner._items.Count && !_owner._items[_index].Disabled && _owner.Enabled)
                {
                    _owner.CommitSelection(_owner._items[_index]);
                }
            }
        }
    }
}
