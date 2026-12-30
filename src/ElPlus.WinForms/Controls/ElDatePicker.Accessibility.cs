using System;
using System.Windows.Forms;

namespace ElPlus.WinForms;

public partial class ElDatePicker
{
    /// <inheritdoc />
    protected override AccessibleObject CreateAccessibilityInstance() => new ElDatePickerAccessibleObject(this);

    internal void NotifyAccessibilityValueChanged()
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        AccessibilityNotifyClients(AccessibleEvents.ValueChange, 0);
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

    private sealed class ElDatePickerAccessibleObject : Control.ControlAccessibleObject
    {
        private readonly ElDatePicker _owner;

        public ElDatePickerAccessibleObject(ElDatePicker owner)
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

                return string.IsNullOrWhiteSpace(_owner.EffectivePlaceholder)
                    ? ElWinLocale.Current.Get("el.a11y.datePicker")
                    : _owner.EffectivePlaceholder;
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
                return state;
            }
        }

        public override string? Description => _owner.EffectivePlaceholder;

        public override string? Value
        {
            get => _owner.DisplayText;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    _owner.ClearSelection();
                    return;
                }

                _owner.TrySetText(value);
            }
        }

        public override string? DefaultAction => _owner.IsDropDownOpen ? ElWinLocale.Current.Get("el.a11y.closeCalendar") : ElWinLocale.Current.Get("el.a11y.openCalendar");

        public override void DoDefaultAction()
        {
            if (_owner.Enabled)
            {
                _owner.TogglePanel();
            }
        }
    }
}
