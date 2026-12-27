using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using ElPlus.Icons;
using Path = System.Windows.Shapes.Path;

namespace ElPlus;

/// <summary>ElDatePicker 的文本输入、校验与缓冲提交逻辑（partial 拆分）。</summary>
public partial class ElDatePicker
{
    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        CaptureInitial();
        UpdateSelectionVisuals();
        if (IsDropDownOpen && _handle is null)
        {
            OpenDropDownInternal();
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (IsDropDownOpen)
        {
            _suppressDropDownChange = true;
            SetCurrentValue(IsDropDownOpenProperty, false);
            _suppressDropDownChange = false;
        }

        CloseDropDownInternal();
    }

    private void CaptureInitial()
    {
        if (_initialCaptured)
        {
            return;
        }

        _initialValue = Value;
        _initialEndValue = EndValue;
        _initialCaptured = true;
    }

    private static void OnTypeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (ElDatePicker)d;
        picker._panel.Type = picker.IsMonthRangeMode ? ElDatePickerType.DateRange : picker.Type;
        picker.UpdateSelectionVisuals();
        if (picker._cellList is not null)
        {
            picker._panel.View = picker.ResolvePanelView();
            picker.RebuildPanel();
        }
    }

    private static void OnModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (ElDatePicker)d;
        picker.UpdateSelectionVisuals();
        if (picker.IsDropDownOpen && picker._handle is not null)
        {
            picker.CloseDropDownInternal();
            picker.OpenDropDownInternal();
            return;
        }

        if (picker._cellList is not null)
        {
            picker._panel.View = picker.ResolvePanelView();
            picker.RebuildPanel();
        }
    }

    private static void OnUnlinkPanelsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (ElDatePicker)d;
        if (picker.IsDropDownOpen && picker._handle is not null)
        {
            picker.CloseDropDownInternal();
            picker.OpenDropDownInternal();
        }
    }

    private static void OnCellTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (ElDatePicker)d;
        if (picker._cellList is not null)
        {
            picker.RebuildPanel();
        }
    }

    private void OnSelectedDatesChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        if (_suppressCollectionChange)
        {
            return;
        }

        UpdateSelectionVisuals();
        if (_cellList is not null)
        {
            RebuildPanel();
        }

        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
        ValueChanged?.Invoke(this, EventArgs.Empty);
    }

    private ElDatePanelView ResolvePanelView()
    {
        if (IsMonthRangeMode)
        {
            return ElDatePanelView.Month;
        }

        if (IsYearsMode)
        {
            return ElDatePanelView.Year;
        }

        if (IsDatesMode || IsWeekMode)
        {
            return ElDatePanelView.Date;
        }

        return Type switch
        {
            ElDatePickerType.Month => ElDatePanelView.Month,
            ElDatePickerType.Year => ElDatePanelView.Year,
            _ => ElDatePanelView.Date,
        };
    }

    private void ConfigurePanel(ElDatePanel panel)
    {
        panel.Type = IsMonthRangeMode ? ElDatePickerType.DateRange : Type;
        panel.Today = ElClock.Today;
        panel.DisabledDate = DisabledDate;
        panel.FirstDayOfWeek = FirstDayOfWeek;
        panel.SetSelection(Value, IsRange || IsWeekMode ? EndValue : null);
        panel.View = ResolvePanelView();
    }

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (ElDatePicker)d;
        picker.UpdateSelectionVisuals();
        if (!picker._syncingFromPanel)
        {
            picker._panel.SetSelection(picker.Value, picker.EndValue);
            if (picker._cellList is not null)
            {
                picker._activeDate = picker.Value?.Date ?? ElClock.Today;
                picker.RebuildPanel();
            }
        }

        picker.ValueChanged?.Invoke(picker, EventArgs.Empty);
    }

    private static void OnFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElDatePicker)d).UpdateSelectionVisuals();

    private static void OnPopperClassChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (ElDatePicker)d;
        if (picker._surface is not null)
        {
            picker._surface.Tag = picker.PopperClass;
        }
    }

    private static void OnOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (ElDatePicker)d;
        picker._panel.DisabledDate = picker.DisabledDate;
        picker._panel.FirstDayOfWeek = picker.FirstDayOfWeek;
        if (picker._secondaryPanel is not null)
        {
            picker._secondaryPanel.DisabledDate = picker.DisabledDate;
            picker._secondaryPanel.FirstDayOfWeek = picker.FirstDayOfWeek;
        }

        if (picker._cellList is not null)
        {
            picker.RebuildPanel();
        }
    }

    private static void OnDropDownOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (ElDatePicker)d;
        if (picker._suppressDropDownChange)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            picker.OpenDropDownInternal();
        }
        else
        {
            picker.CloseDropDownInternal();
        }
    }

    private void UpdateSelectionVisuals()
    {
        UpdateEffectivePlaceholder();
        var text = BuildValueText();
        if (!string.Equals(ValueText, text, StringComparison.Ordinal))
        {
            SetValue(ValueTextPropertyKey, text);
        }

        var has = Value is not null || (IsMultipleMode && SelectedDates.Count > 0);
        if (!Equals(HasSelection, has))
        {
            SetValue(HasSelectionPropertyKey, has);
        }

        if (_textBox is not null && !string.Equals(_textBox.Text, text, StringComparison.Ordinal))
        {
            _textBox.Text = text;
        }
    }

    private void UpdateEffectivePlaceholder()
    {
        string text;
        if (!IsRange)
        {
            text = Placeholder ?? string.Empty;
        }
        else if (StartPlaceholder is null && EndPlaceholder is null)
        {
            text = Placeholder ?? string.Empty;
        }
        else
        {
            text = (StartPlaceholder ?? Placeholder ?? string.Empty)
                   + Separator
                   + (EndPlaceholder ?? Placeholder ?? string.Empty);
        }

        if (!string.Equals(EffectivePlaceholder, text, StringComparison.Ordinal))
        {
            SetValue(EffectivePlaceholderPropertyKey, text);
        }
    }

    private string BuildValueText()
    {
        var format = EffectiveFormat;
        if (IsMultipleMode)
        {
            return string.Join(Separator, SelectedDates.OrderBy(d => d).Select(FormatMultipleItem));
        }

        if (Value is null)
        {
            return string.Empty;
        }

        if (IsWeekMode)
        {
            if (!string.IsNullOrWhiteSpace(format))
            {
                return Value.Value.ToString(format, CultureInfo.InvariantCulture);
            }

            var week = ISOWeek.GetWeekOfYear(Value.Value);
            var isoYear = ISOWeek.GetYear(Value.Value);
            return ElLocale.For(this).DateWeek(isoYear, week);
        }

        if (IsMonthRangeMode)
        {
            var startText = ElDateEngine.Format(Value.Value, ElDatePickerType.Month, format);
            return EndValue is null ? startText : startText + Separator + ElDateEngine.Format(EndValue.Value, ElDatePickerType.Month, format);
        }

        if (IsRange)
        {
            var start = ElDateEngine.Format(Value.Value, Type, format);
            return EndValue is null ? start : start + Separator + ElDateEngine.Format(EndValue.Value, Type, format);
        }

        return ElDateEngine.Format(Value.Value, Type, format);
    }

    private string FormatMultipleItem(DateTime value) =>
        IsYearsMode
            ? value.Year.ToString(CultureInfo.InvariantCulture)
            : value.ToString(EffectiveFormat ?? "yyyy-MM-dd", CultureInfo.InvariantCulture);

    private void RestoreText() => UpdateSelectionVisuals();

    private void CommitText()
    {
        if (_textBox is null)
        {
            return;
        }

        var raw = _textBox.Text;
        if (string.IsNullOrWhiteSpace(raw))
        {
            if (Value is not null || EndValue is not null)
            {
                SetCurrentValue(ValueProperty, null);
                if (IsRange)
                {
                    SetCurrentValue(EndValueProperty, null);
                }

                ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
            }

            return;
        }

        if (IsMultipleMode)
        {
            var parts = raw.Split(new[] { Separator, ",", "，" }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var parsedDates = new List<DateTime>();
            foreach (var part in parts)
            {
                if (IsYearsMode)
                {
                    if (!int.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture, out var year) || year is < 1 or > 9999)
                    {
                        RestoreText();
                        return;
                    }

                    parsedDates.Add(new DateTime(year, 1, 1));
                }
                else if (ElDateEngine.TryParse(part, ElDatePickerType.Date, EffectiveFormat, out var date))
                {
                    parsedDates.Add(date.Date);
                }
                else
                {
                    RestoreText();
                    return;
                }
            }

            _suppressCollectionChange = true;
            try
            {
                SelectedDates.Clear();
                foreach (var date in parsedDates.Distinct().OrderBy(d => d))
                {
                    SelectedDates.Add(date);
                }
            }
            finally
            {
                _suppressCollectionChange = false;
            }

            SetCurrentValue(ValueProperty, parsedDates.Count > 0 ? parsedDates.Min() : null);
            UpdateSelectionVisuals();
            ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
            return;
        }

        if (IsWeekMode)
        {
            if (ElDateEngine.TryParse(raw, ElDatePickerType.Date, EffectiveFormat, out var weekDate))
            {
                SelectWeek(weekDate, close: false);
            }
            else
            {
                RestoreText();
            }

            return;
        }

        if (IsMonthRangeMode)
        {
            var split = raw.Contains(Separator, StringComparison.Ordinal) ? Separator : "-";
            var monthParts = raw.Split(split, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (monthParts.Length == 2
                && ElDateEngine.TryParse(monthParts[0], ElDatePickerType.Month, EffectiveFormat, out var startMonth)
                && ElDateEngine.TryParse(monthParts[1], ElDatePickerType.Month, EffectiveFormat, out var endMonth))
            {
                var (s, e) = ElDateEngine.NormalizeRange(startMonth, endMonth);
                ApplyValue(s, e, close: false);
            }
            else
            {
                RestoreText();
            }

            return;
        }

        if (IsRange)
        {
            if (TryParseRangeWithSeparator(raw, out var start, out var end))
            {
                ApplyValue(start, end, close: false);
            }
            else
            {
                RestoreText();
            }

            return;
        }

        if (ElDateEngine.TryParse(raw, Type, EffectiveFormat, out var parsed))
        {
            ApplyValue(parsed, null, close: false);
        }
        else
        {
            RestoreText();
        }
    }

    private bool TryParseRangeWithSeparator(string raw, out DateTime start, out DateTime end)
    {
        var separator = string.IsNullOrEmpty(RangeSeparator) ? ElDateEngine.RangeSeparator : RangeSeparator;
        if (!string.Equals(separator, ElDateEngine.RangeSeparator, StringComparison.Ordinal))
        {
            var parts = raw.Split(separator, StringSplitOptions.TrimEntries);
            if (parts.Length == 2
                && ElDateEngine.TryParse(parts[0], Type, EffectiveFormat, out start)
                && ElDateEngine.TryParse(parts[1], Type, EffectiveFormat, out end))
            {
                (start, end) = ElDateEngine.NormalizeRange(start, end);
                return true;
            }

            start = default;
            end = default;
            return false;
        }

        return ElDateEngine.TryParseRange(raw, Type, EffectiveFormat, out start, out end);
    }

    private bool _suppressCollectionChange;

    private void ApplyValue(DateTime? value, DateTime? endValue, bool close)
    {
        _syncingFromPanel = true;
        try
        {
            if (Value != value)
            {
                SetCurrentValue(ValueProperty, value);
            }

            if ((IsRange || IsWeekMode) && EndValue != endValue)
            {
                SetCurrentValue(EndValueProperty, endValue);
            }
            else if (!IsRange && !IsWeekMode && EndValue is not null)
            {
                SetCurrentValue(EndValueProperty, null);
            }
        }
        finally
        {
            _syncingFromPanel = false;
        }

        _panel.SetSelection(Value, EndValue);
        _secondaryPanel?.SetSelection(Value, EndValue);
        UpdateSelectionVisuals();
        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
        if (close)
        {
            IsDropDownOpen = false;
        }
        else if (_cellList is not null)
        {
            _activeDate = Value?.Date ?? _activeDate;
            RebuildPanel();
        }
    }

    private void OnRootPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (!IsEnabled)
        {
            return;
        }

        var source = e.OriginalSource as DependencyObject;
        if (_clearButton is not null && (ReferenceEquals(source, _clearButton) || IsDescendant(source, _clearButton)))
        {
            return;
        }

        if (Editable && _textBox is not null && (ReferenceEquals(source, _textBox) || IsDescendant(source, _textBox)))
        {
            if (!IsDropDownOpen)
            {
                IsDropDownOpen = true;
            }

            return;
        }

        if (Editable && _textBox is not null)
        {
            _textBox.Focus();
            IsDropDownOpen = true;
            return;
        }

        Focus();
        IsDropDownOpen = !IsDropDownOpen;
        e.Handled = true;
    }

    private void OnTextBoxPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (!IsEnabled || !Editable)
        {
            return;
        }

        if (!IsDropDownOpen)
        {
            IsDropDownOpen = true;
        }
    }

    private void OnTextBoxLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (!IsKeyboardFocusWithin && !IsDropDownOpen && Editable)
        {
            CommitText();
        }
    }

    private void OnClearClick(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        ClearSelection();
    }

    private void FocusInput()
    {
        if (!IsLoaded)
        {
            return;
        }

        if (Editable && _textBox is not null)
        {
            _textBox.Focus();
        }
        else
        {
            Focus();
        }
    }

    private void OpenDropDownInternal()
    {
        if (_handle is not null || !IsLoaded)
        {
            return;
        }

        var today = ElClock.Today;
        ConfigurePanel(_panel);
        if (Value is null && EndValue is null)
        {
            _panel.ViewDate = today;
        }

        _activeDate = Value?.Date ?? today;

        _surface = ElDropDown.CreateSurface(this, "ElDatePickerDropdownSurface");
        _surface.Tag = PopperClass;
        var root = new Grid();
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var column = 0;
        if (Shortcuts.Count > 0)
        {
            var shortcutsPanel = CreateShortcutsPanel();
            Grid.SetColumn(shortcutsPanel, column++);
            root.Children.Add(shortcutsPanel);
        }

        var main = new StackPanel();
        main.Children.Add(CreateHeader());
        _weekHeader = CreateWeekHeader();
        main.Children.Add(_weekHeader);

        var useDual = UnlinkPanels && (IsRange || IsWeekMode) && ResolvePanelView() != ElDatePanelView.Year;
        if (useDual)
        {
            var panelsHost = new StackPanel { Orientation = Orientation.Horizontal };
            _cellList = CreateCellList();
            panelsHost.Children.Add(_cellList);
            _secondaryPanel = new ElDatePanel();
            ConfigurePanel(_secondaryPanel);
            _secondaryPanel.Type = IsMonthRangeMode ? ElDatePickerType.DateRange : Type;
            _secondaryPanel.View = ResolvePanelView();
            _secondaryPanel.ViewDate = IsMonthRangeMode
                ? _panel.ViewDate.AddYears(1)
                : _panel.ViewDate.AddMonths(1);
            _secondaryList = CreateCellList(isSecondary: true);
            panelsHost.Children.Add(CreateSecondaryColumn());
            main.Children.Add(panelsHost);
        }
        else
        {
            _cellList = CreateCellList();
            main.Children.Add(_cellList);
        }

        _timePanel = CreateTimePanel();
        main.Children.Add(_timePanel);
        main.Children.Add(CreateFooter());
        Grid.SetColumn(main, column);
        root.Children.Add(main);

        _surface.Child = root;
        _surface.Loaded += OnSurfaceLoaded;

        RebuildPanel();

        var offset = ElDropDown.ReadDouble(this, "ElDatePickerDropdownOffset", 4d);
        _handle = ElDropDown.Show(this, _surface, offset, matchTargetWidth: false);
        _handle.Closed += OnOverlayClosed;

        if (_surface.IsLoaded)
        {
            FocusPanel();
        }
    }

}
