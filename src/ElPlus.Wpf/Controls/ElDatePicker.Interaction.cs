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

/// <summary>ElDatePicker 的面板交互、快捷项与键盘选择逻辑（partial 拆分）。</summary>
public partial class ElDatePicker
{
    private void OnSurfaceLoaded(object sender, RoutedEventArgs e) => FocusPanel();

    private void FocusPanel() => _cellList?.Focus();

    private void OnPrevClick(object sender, RoutedEventArgs e)
    {
        _panel.Navigate(-1);
        _activeDate = _panel.View switch
        {
            ElDatePanelView.Year => new DateTime(ElDateEngine.StartOfDecade(_panel.ViewDate.Year), 1, 1),
            ElDatePanelView.Month => new DateTime(_panel.ViewDate.Year, 1, 1),
            _ => ElDateEngine.StartOfMonth(_panel.ViewDate),
        };
        RebuildPanel();
    }

    private void OnNextClick(object sender, RoutedEventArgs e)
    {
        _panel.Navigate(1);
        _activeDate = _panel.View switch
        {
            ElDatePanelView.Year => new DateTime(ElDateEngine.StartOfDecade(_panel.ViewDate.Year), 1, 1),
            ElDatePanelView.Month => new DateTime(_panel.ViewDate.Year, 1, 1),
            _ => ElDateEngine.StartOfMonth(_panel.ViewDate),
        };
        RebuildPanel();
    }

    private void OnYearClick(object sender, RoutedEventArgs e)
    {
        if (IsYearsMode || IsMonthRangeMode)
        {
            return;
        }

        if (_panel.View == ElDatePanelView.Date)
        {
            _panel.View = ElDatePanelView.Year;
            _activeDate = new DateTime(ElDateEngine.StartOfDecade(_panel.ViewDate.Year), 1, 1);
            RebuildPanel();
        }
        else if (_panel.View == ElDatePanelView.Month)
        {
            _panel.View = ElDatePanelView.Year;
            _activeDate = new DateTime(ElDateEngine.StartOfDecade(_panel.ViewDate.Year), 1, 1);
            RebuildPanel();
        }
    }

    private void OnMonthClick(object sender, RoutedEventArgs e)
    {
        if (_panel.View == ElDatePanelView.Date)
        {
            _panel.View = ElDatePanelView.Month;
            _activeDate = new DateTime(_panel.ViewDate.Year, 1, 1);
            RebuildPanel();
        }
    }

    private void OnTodayClick(object sender, RoutedEventArgs e)
    {
        var today = ElClock.Today;
        _panel.GoToToday();
        _activeDate = today;
        if (IsMultipleMode)
        {
            _panel.ViewDate = today;
            RebuildPanel();
            return;
        }

        if (!IsRange && !IsWeekMode && !IsMonthRangeMode && Type is ElDatePickerType.Date or ElDatePickerType.DateTime && !ElDateEngine.IsDisabled(today, DisabledDate))
        {
            var time = GetDefaultTime(isEnd: false, fallback: _panel.HasTime && Value is not null ? Value.Value.TimeOfDay : TimeSpan.Zero);
            ApplyValue(today + time, null, close: true);
            return;
        }

        _panel.View = ResolvePanelView();
        RebuildPanel();
    }

    private void OnConfirmClick(object sender, RoutedEventArgs e)
    {
        if (IsMultipleMode)
        {
            IsDropDownOpen = false;
            return;
        }

        CommitTimeBoxes(isEnd: false);
        CommitTimeBoxes(isEnd: true);
        if (IsWeekMode)
        {
            if (Value is not null)
            {
                IsDropDownOpen = false;
            }

            return;
        }

        if (IsMonthRangeMode)
        {
            IsDropDownOpen = false;
            return;
        }

        if (_panel.SelectedStart is not null)
        {
            ApplyValue(_panel.SelectedStart, IsRange ? _panel.SelectedEnd : null, close: true);
        }
        else
        {
            IsDropDownOpen = false;
        }
    }

    private void OnShortcutClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: ElDateShortcut shortcut } || shortcut.Resolver is null)
        {
            return;
        }

        var (start, end) = shortcut.Resolver(ElClock.Today);
        if (IsRange)
        {
            ApplyValue(start, end ?? start, close: true);
        }
        else
        {
            ApplyValue(start, null, close: true);
        }
    }

    private void OnCellMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        var cell = FindCell(e.OriginalSource as DependencyObject);
        if (cell is not null)
        {
            SelectCell(cell);
            e.Handled = true;
        }
    }

    private void OnCellPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (_panel.View == ElDatePanelView.Date)
        {
            var delta = e.Key switch
            {
                Key.Left => -1,
                Key.Right => 1,
                Key.Up => -7,
                Key.Down => 7,
                _ => 0,
            };
            if (delta != 0)
            {
                MoveActive(_activeDate.AddDays(delta));
                e.Handled = true;
                return;
            }

            if (e.Key == Key.PageUp)
            {
                MoveActive(_activeDate.AddMonths(-1));
                e.Handled = true;
                return;
            }

            if (e.Key == Key.PageDown)
            {
                MoveActive(_activeDate.AddMonths(1));
                e.Handled = true;
                return;
            }
        }
        else if (_panel.View == ElDatePanelView.Month)
        {
            var delta = e.Key switch
            {
                Key.Left => -1,
                Key.Right => 1,
                Key.Up => -3,
                Key.Down => 3,
                _ => 0,
            };
            if (delta != 0)
            {
                MoveActive(_activeDate.AddMonths(delta));
                e.Handled = true;
                return;
            }
        }
        else
        {
            var delta = e.Key switch
            {
                Key.Left => -1,
                Key.Right => 1,
                Key.Up => -5,
                Key.Down => 5,
                _ => 0,
            };
            if (delta != 0)
            {
                MoveActive(_activeDate.AddYears(delta));
                e.Handled = true;
                return;
            }
        }

        switch (e.Key)
        {
            case Key.Enter:
            case Key.Space:
                if (_cellList?.SelectedItem is ElDateCell cell)
                {
                    SelectCell(cell);
                }
                else
                {
                    SelectCellDate(_activeDate);
                }

                e.Handled = true;
                break;
            case Key.Escape:
                IsDropDownOpen = false;
                e.Handled = true;
                break;
            case Key.Home:
                MoveActive(ElClock.Today);
                e.Handled = true;
                break;
        }
    }

    private void MoveActive(DateTime date)
    {
        if (_panel.View == ElDatePanelView.Date)
        {
            if (date.Year != _panel.ViewDate.Year || date.Month != _panel.ViewDate.Month)
            {
                _panel.ViewDate = date;
            }
        }
        else if (_panel.View == ElDatePanelView.Month)
        {
            if (date.Year != _panel.ViewDate.Year)
            {
                _panel.ViewDate = date;
            }
        }
        else
        {
            if (ElDateEngine.StartOfDecade(date.Year) != ElDateEngine.StartOfDecade(_panel.ViewDate.Year))
            {
                _panel.ViewDate = date;
            }
        }

        _activeDate = date;
        RebuildPanel();
    }

    private void SelectCell(ElDateCell cell) => SelectCell(cell, null);

    private void SelectCell(ElDateCell cell, ElDatePanel? sourcePanel)
    {
        if (cell.IsDisabled)
        {
            return;
        }

        if (sourcePanel is not null && !ReferenceEquals(sourcePanel, _panel))
        {
            SelectCellFromSecondary(cell, sourcePanel);
            return;
        }

        SelectCellDate(cell.Date);
    }

    private void SelectCellFromSecondary(ElDateCell cell, ElDatePanel panel)
    {
        _panel.ViewDate = panel.ViewDate;
        SelectCellDate(cell.Date);
    }

    private void SelectCellDate(DateTime date)
    {
        if (ElDateEngine.IsDisabled(date, DisabledDate))
        {
            return;
        }

        if (IsDatesMode)
        {
            ToggleMultipleDate(date.Date);
            return;
        }

        if (IsYearsMode)
        {
            ToggleMultipleDate(new DateTime(date.Year, 1, 1));
            return;
        }

        if (IsWeekMode)
        {
            SelectWeek(date, close: true);
            return;
        }

        if (IsMonthRangeMode)
        {
            SelectMonthRange(date);
            return;
        }

        if (_panel.View == ElDatePanelView.Date)
        {
            _panel.ViewDate = date;
        }

        var completed = _panel.Select(date);
        _activeDate = date;
        if (!completed)
        {
            if (_panel.IsRange && _panel.SelectedStart is not null && _panel.SelectedEnd is null && _panel.HasTime)
            {
                _panel.ApplyStartTime(GetDefaultTime(isEnd: false, fallback: TimeSpan.Zero));
            }

            // 视图下钻或范围选择等待终点：刷新高亮并保持面板打开
            UpdateSelectionVisuals();
            RebuildPanel();
            return;
        }

        var value = _panel.SelectedStart;
        var end = IsRange ? _panel.SelectedEnd : null;
        if (_panel.HasTime)
        {
            if (value is not null)
            {
                value = value.Value.Date + GetDefaultTime(isEnd: false, fallback: value.Value.TimeOfDay);
            }

            if (end is not null)
            {
                end = end.Value.Date + GetDefaultTime(isEnd: true, fallback: end.Value.TimeOfDay);
            }
        }

        var shouldClose = !_panel.HasTime;
        ApplyValue(value, end, close: shouldClose);
        if (!shouldClose)
        {
            RebuildPanel();
        }
    }

    private TimeSpan GetDefaultTime(bool isEnd, TimeSpan fallback)
    {
        var configured = isEnd ? EndDefaultTime ?? DefaultTime : DefaultTime;
        return configured ?? fallback;
    }

    private void ToggleMultipleDate(DateTime date)
    {
        _suppressCollectionChange = true;
        try
        {
            var existing = SelectedDates.FirstOrDefault(d => IsYearsMode ? d.Year == date.Year : d.Date == date.Date);
            if (existing != default(DateTime) || SelectedDates.Any(d => IsYearsMode ? d.Year == date.Year : d.Date == date.Date))
            {
                SelectedDates.Remove(existing);
            }
            else
            {
                SelectedDates.Add(date);
            }
        }
        finally
        {
            _suppressCollectionChange = false;
        }

        var first = SelectedDates.Count > 0 ? SelectedDates.Min() : (DateTime?)null;
        if (Value != first)
        {
            _syncingFromPanel = true;
            try
            {
                SetCurrentValue(ValueProperty, first);
            }
            finally
            {
                _syncingFromPanel = false;
            }
        }
        else
        {
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }

        UpdateSelectionVisuals();
        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
        RebuildPanel();
    }

    private static DateTime StartOfWeek(DateTime date, DayOfWeek firstDayOfWeek) =>
        date.Date.AddDays(-(((int)date.DayOfWeek - (int)firstDayOfWeek + 7) % 7));

    private void SelectWeek(DateTime date, bool close)
    {
        var start = StartOfWeek(date, FirstDayOfWeek);
        var end = start.AddDays(6);
        if (_panel.HasTime)
        {
            start += GetDefaultTime(isEnd: false, fallback: TimeSpan.Zero);
            end += GetDefaultTime(isEnd: true, fallback: TimeSpan.Zero);
        }

        ApplyValue(start, end, close: close);
        if (!close)
        {
            RebuildPanel();
        }
    }

    private void SelectMonthRange(DateTime date)
    {
        var month = ElDateEngine.StartOfMonth(date);
        if (Value is null || EndValue is not null)
        {
            ApplyValue(month, null, close: false);
            return;
        }

        var (start, end) = ElDateEngine.NormalizeRange(Value.Value, month);
        ApplyValue(start, end, close: true);
    }

    private void OnTimeBoxPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (sender is not TextBox { Tag: TimeBoxTag tag } box)
        {
            return;
        }

        if (e.Key is Key.Up or Key.Down)
        {
            var delta = e.Key == Key.Up ? 1 : -1;
            var max = tag.Index == 0 ? 23 : 59;
            var current = int.TryParse(box.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0;
            var next = Math.Clamp(current + delta, 0, max);
            box.Text = next.ToString("00", CultureInfo.InvariantCulture);
            CommitTimeBoxes(tag.IsEnd);
            e.Handled = true;
        }
        else if (e.Key == Key.Enter)
        {
            CommitTimeBoxes(tag.IsEnd);
            if (_panel.SelectedStart is not null)
            {
                ApplyValue(_panel.SelectedStart, IsRange ? _panel.SelectedEnd : null, close: true);
            }
            else
            {
                IsDropDownOpen = false;
            }

            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            IsDropDownOpen = false;
            e.Handled = true;
        }
    }

    private void OnTimeBoxLostFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (sender is TextBox { Tag: TimeBoxTag tag })
        {
            CommitTimeBoxes(tag.IsEnd);
        }
    }

    private void CommitTimeBoxes(bool isEnd)
    {
        var boxes = isEnd ? _endTimeBoxes : _startTimeBoxes;
        if (boxes is null)
        {
            return;
        }

        if (_panel.SelectedStart is null && _panel.SelectedEnd is null)
        {
            SyncTimeBoxes();
            return;
        }

        if (!TryReadTimeBoxes(boxes, out var time))
        {
            SyncTimeBoxes();
            return;
        }

        if (isEnd)
        {
            _panel.SetEndTime(time);
        }
        else
        {
            _panel.SetStartTime(time);
        }

        if (_panel.IsRange && _panel.SelectedEnd is not null && _panel.SelectedEnd.Value < _panel.SelectedStart)
        {
            SyncTimeBoxes();
            return;
        }

        _syncingFromPanel = true;
        try
        {
            if (Value != _panel.SelectedStart)
            {
                SetCurrentValue(ValueProperty, _panel.SelectedStart);
            }

            if (IsRange && EndValue != _panel.SelectedEnd)
            {
                SetCurrentValue(EndValueProperty, _panel.SelectedEnd);
            }
        }
        finally
        {
            _syncingFromPanel = false;
        }

        UpdateSelectionVisuals();
        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
    }

    private static bool TryReadTimeBoxes(TextBox[] boxes, out TimeSpan time)
    {
        time = default;
        if (!TryReadPart(boxes[0].Text, 23, out var hour) ||
            !TryReadPart(boxes[1].Text, 59, out var minute) ||
            !TryReadPart(boxes[2].Text, 59, out var second))
        {
            return false;
        }

        time = new TimeSpan(hour, minute, second);
        return true;
    }

    private static bool TryReadPart(string text, int max, out int value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text) || !int.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
        {
            return false;
        }

        return value >= 0 && value <= max;
    }

    private void CloseDropDownInternal()
    {
        var handle = _handle;
        _handle = null;
        if (handle is not null)
        {
            handle.Closed -= OnOverlayClosed;
            handle.Close();
        }

        CleanupAfterClose();
    }

    private void OnOverlayClosed(object? sender, EventArgs e)
    {
        _handle = null;
        if (IsDropDownOpen)
        {
            _suppressDropDownChange = true;
            try
            {
                SetCurrentValue(IsDropDownOpenProperty, false);
            }
            finally
            {
                _suppressDropDownChange = false;
            }
        }

        CleanupAfterClose();
    }

    private void CleanupAfterClose()
    {
        if (_cellList is not null)
        {
            _cellList.PreviewMouseLeftButtonUp -= OnCellMouseLeftButtonUp;
            _cellList.PreviewKeyDown -= OnCellPreviewKeyDown;
        }

        if (_secondaryList is not null)
        {
            _secondaryList.PreviewMouseLeftButtonUp -= OnSecondaryCellMouseLeftButtonUp;
        }

        if (_secondaryPrev is not null)
        {
            _secondaryPrev.Click -= OnSecondaryPrevClick;
        }

        if (_secondaryNext is not null)
        {
            _secondaryNext.Click -= OnSecondaryNextClick;
        }

        if (_secondaryYear is not null)
        {
            _secondaryYear.Click -= OnSecondaryYearClick;
        }

        if (_prevButton is not null)
        {
            _prevButton.Click -= OnPrevClick;
        }

        if (_nextButton is not null)
        {
            _nextButton.Click -= OnNextClick;
        }

        if (_yearButton is not null)
        {
            _yearButton.Click -= OnYearClick;
        }

        if (_monthButton is not null)
        {
            _monthButton.Click -= OnMonthClick;
        }

        if (_todayButton is not null)
        {
            _todayButton.Click -= OnTodayClick;
        }

        if (_confirmButton is not null)
        {
            _confirmButton.Click -= OnConfirmClick;
        }

        if (_timePanel is not null)
        {
            foreach (var boxes in new[] { _startTimeBoxes, _endTimeBoxes })
            {
                if (boxes is null)
                {
                    continue;
                }

                foreach (var box in boxes)
                {
                    box.PreviewKeyDown -= OnTimeBoxPreviewKeyDown;
                    box.LostKeyboardFocus -= OnTimeBoxLostFocus;
                }
            }
        }

        if (_surface is not null)
        {
            _surface.Loaded -= OnSurfaceLoaded;
        }

        _surface = null;
        _cellList = null;
        _secondaryList = null;
        _secondaryPanel = null;
        _secondaryPrev = null;
        _secondaryNext = null;
        _secondaryYear = null;
        _secondaryMonth = null;
        _secondaryWeekHeader = null;
        _weekHeader = null;
        _timePanel = null;
        _startTimeBoxes = null;
        _endTimeBoxes = null;
        _prevButton = null;
        _nextButton = null;
        _yearButton = null;
        _monthButton = null;
        _todayButton = null;
        _confirmButton = null;
        FocusInput();
    }

    private static ElDateCell? FindCell(DependencyObject? node)
    {
        while (node is not null)
        {
            if (node is ListBoxItem { DataContext: ElDateCell cell })
            {
                return cell;
            }

            node = VisualTreeHelper.GetParent(node);
        }

        return null;
    }

    private static bool IsDescendant(DependencyObject? node, DependencyObject ancestor)
    {
        while (node is not null)
        {
            if (ReferenceEquals(node, ancestor))
            {
                return true;
            }

            node = VisualTreeHelper.GetParent(node);
        }

        return false;
    }

    private readonly record struct TimeBoxTag(bool IsEnd, int Index);
}
