using System.Collections.Generic;
using System.Windows.Forms;

namespace ElPlus.WinForms;

public sealed partial class ElTable
{
    /// <inheritdoc />
    protected override AccessibleObject CreateAccessibilityInstance() => new ElTableAccessibleObject(this);

    internal void NotifyAccessibilitySelectionChanged(int rowIndex)
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        AccessibilityNotifyClients(AccessibleEvents.Selection, rowIndex >= 0 ? rowIndex + 1 : 0);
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

    private sealed class ElTableAccessibleObject : Control.ControlAccessibleObject
    {
        private readonly ElTable _owner;

        public ElTableAccessibleObject(ElTable owner)
            : base(owner)
        {
            _owner = owner;
        }

        public override string? Name
        {
            get
            {
                var explicitName = _owner.AccessibleName;
                return string.IsNullOrWhiteSpace(explicitName) ? ElWinLocale.Current.Get("el.a11y.table") : explicitName;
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

                if (_owner._showSelection)
                {
                    state |= AccessibleStates.MultiSelectable;
                }

                return state;
            }
        }

        public override string? Description
        {
            get
            {
                _owner.RebuildViewIfNeeded();
                return $"共 {_owner._view.Count} 行";
            }
        }

        public override int GetChildCount()
        {
            _owner.RebuildViewIfNeeded();
            return _owner._view.Count;
        }

        public override AccessibleObject? GetChild(int index)
        {
            _owner.RebuildViewIfNeeded();
            if (index < 0 || index >= _owner._view.Count || _owner._view[index] is not { } item)
            {
                return null;
            }

            return new RowAccessibleObject(_owner, this, item);
        }
    }

    private sealed class RowAccessibleObject : AccessibleObject
    {
        private readonly ElTable _owner;
        private readonly ElTableAccessibleObject _parent;
        private readonly object _item;

        public RowAccessibleObject(ElTable owner, ElTableAccessibleObject parent, object item)
        {
            _owner = owner;
            _parent = parent;
            _item = item;
        }

        public override string? Name
        {
            get
            {
                var texts = new List<string>();
                foreach (var column in _owner.GetVisibleColumns())
                {
                    var text = _owner.GetCellValue(_item, column);
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        texts.Add(text!);
                    }
                }

                if (texts.Count > 0)
                {
                    return string.Join("，", texts);
                }

                var index = Index;
                return index >= 0 ? $"第 {index + 1} 行" : "行";
            }
        }

        public override AccessibleRole Role => AccessibleRole.Row;

        public override AccessibleStates State
        {
            get
            {
                var state = AccessibleStates.Selectable;
                if (_owner._selected.Contains(_item))
                {
                    state |= AccessibleStates.Selected;
                }

                if (ReferenceEquals(_owner._currentRow, _item))
                {
                    state |= AccessibleStates.Focused;
                }

                if (!_owner.Enabled || Index < 0)
                {
                    state |= AccessibleStates.Unavailable;
                }

                return state;
            }
        }

        public override AccessibleObject? Parent => _parent;

        public override int GetChildCount() => _owner.GetVisibleColumns().Count;

        public override AccessibleObject? GetChild(int index)
        {
            var columns = _owner.GetVisibleColumns();
            return index >= 0 && index < columns.Count
                ? new CellAccessibleObject(_owner, this, _item, columns[index])
                : null;
        }

        private int Index
        {
            get
            {
                for (var i = 0; i < _owner._view.Count; i++)
                {
                    if (ReferenceEquals(_owner._view[i], _item))
                    {
                        return i;
                    }
                }

                return -1;
            }
        }

        private sealed class CellAccessibleObject : AccessibleObject
        {
            private readonly ElTable _owner;
            private readonly RowAccessibleObject _parent;
            private readonly object _item;
            private readonly ElTableColumn _column;

            public CellAccessibleObject(ElTable owner, RowAccessibleObject parent, object item, ElTableColumn column)
            {
                _owner = owner;
                _parent = parent;
                _item = item;
                _column = column;
            }

            public override string? Name => _owner.GetCellValue(_item, _column) ?? string.Empty;

            public override AccessibleRole Role => AccessibleRole.Cell;

            public override AccessibleStates State
            {
                get
                {
                    var state = AccessibleStates.ReadOnly;
                    if (_owner._selected.Contains(_item))
                    {
                        state |= AccessibleStates.Selected;
                    }

                    if (!_owner.Enabled)
                    {
                        state |= AccessibleStates.Unavailable;
                    }

                    return state;
                }
            }

            public override string? Description => _column.Header;

            public override string? Value
            {
                get => Name;
                set { }
            }

            public override AccessibleObject? Parent => _parent;
        }
    }
}
