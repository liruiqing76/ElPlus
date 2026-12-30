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

/// <summary>ElDatePicker 的日期 / 月 / 年面板构建逻辑（partial 拆分）。</summary>
public partial class ElDatePicker
{
    private Border CreateShortcutsPanel()
    {
        var panel = new Border();
        if (TryFindResource("ElDatePickerShortcutPanelStyle") is Style panelStyle)
        {
            panel.Style = panelStyle;
        }

        var stack = new StackPanel();
        foreach (var shortcut in Shortcuts)
        {
            var button = new Button { Content = shortcut.Label, Tag = shortcut };
            if (TryFindResource("ElDatePickerShortcutButtonStyle") is Style buttonStyle)
            {
                button.Style = buttonStyle;
            }

            button.Click += OnShortcutClick;
            stack.Children.Add(button);
        }

        panel.Child = stack;
        return panel;
    }

    private Grid CreateHeader()
    {
        var header = new Grid();
        header.SetResourceReference(FrameworkElement.HeightProperty, "ElDatePickerHeaderHeight");
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        _prevButton = new Button { Content = CreateIcon(ElIcons.ArrowLeft, "ElBrushTextRegular") };
        if (TryFindResource("ElDatePickerNavButtonStyle") is Style navStyle)
        {
            _prevButton.Style = navStyle;
        }

        _prevButton.Click += OnPrevClick;
        Grid.SetColumn(_prevButton, 0);
        header.Children.Add(_prevButton);

        var center = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _yearButton = new Button();
        if (TryFindResource("ElDatePickerHeaderButtonStyle") is Style headerStyle)
        {
            _yearButton.Style = headerStyle;
        }

        _yearButton.Click += OnYearClick;
        _monthButton = new Button();
        if (TryFindResource("ElDatePickerHeaderButtonStyle") is Style headerStyle2)
        {
            _monthButton.Style = headerStyle2;
        }

        _monthButton.Click += OnMonthClick;
        _monthButton.SetResourceReference(FrameworkElement.MarginProperty, "ElDatePickerHeaderGap");
        center.Children.Add(_yearButton);
        center.Children.Add(_monthButton);
        Grid.SetColumn(center, 1);
        header.Children.Add(center);

        _nextButton = new Button { Content = CreateIcon(ElIcons.ArrowRight, "ElBrushTextRegular") };
        if (TryFindResource("ElDatePickerNavButtonStyle") is Style navStyle2)
        {
            _nextButton.Style = navStyle2;
        }

        _nextButton.Click += OnNextClick;
        Grid.SetColumn(_nextButton, 2);
        header.Children.Add(_nextButton);
        return header;
    }

    private UniformGrid CreateWeekHeader()
    {
        var grid = new UniformGrid { Columns = 7, Rows = 1 };
        grid.SetResourceReference(FrameworkElement.HeightProperty, "ElDatePickerWeekHeight");
        var labels = ElLocale.For(this).WeekDayNames;
        for (var i = 0; i < 7; i++)
        {
            var text = new TextBlock
            {
                Text = labels[((int)FirstDayOfWeek + i) % 7],
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            };
            text.SetResourceReference(TextBlock.FontSizeProperty, "ElDatePickerWeekFontSize");
            text.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextSecondary");
            grid.Children.Add(text);
        }

        return grid;
    }

    private ListBox CreateCellList(bool isSecondary = false)
    {
        var listBox = new ListBox();
        if (TryFindResource("ElDatePickerCellListStyle") is Style listStyle)
        {
            listBox.Style = listStyle;
        }

        if (TryFindResource("ElDatePickerCellItemStyle") is Style itemStyle)
        {
            listBox.ItemContainerStyle = itemStyle;
        }

        var template = CellTemplate ?? TryFindResource("ElDatePickerCellTemplate") as DataTemplate;
        if (template is not null)
        {
            listBox.ItemTemplate = template;
        }

        if (isSecondary)
        {
            listBox.PreviewMouseLeftButtonUp += OnSecondaryCellMouseLeftButtonUp;
        }
        else
        {
            listBox.PreviewMouseLeftButtonUp += OnCellMouseLeftButtonUp;
            listBox.PreviewKeyDown += OnCellPreviewKeyDown;
        }

        listBox.SetResourceReference(
            FrameworkElement.WidthProperty,
            IsRange && !UnlinkPanels ? "ElDatePickerPanelWidthRange" : "ElDatePickerPanelWidth");
        return listBox;
    }

    private StackPanel CreateSecondaryColumn()
    {
        var column = new StackPanel();
        var header = new Grid();
        header.SetResourceReference(FrameworkElement.HeightProperty, "ElDatePickerHeaderHeight");
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        _secondaryPrev = new Button { Content = CreateIcon(ElIcons.ArrowLeft, "ElBrushTextRegular") };
        if (TryFindResource("ElDatePickerNavButtonStyle") is Style navStyle)
        {
            _secondaryPrev.Style = navStyle;
        }

        _secondaryPrev.Click += OnSecondaryPrevClick;
        Grid.SetColumn(_secondaryPrev, 0);
        header.Children.Add(_secondaryPrev);

        var center = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _secondaryYear = new Button();
        if (TryFindResource("ElDatePickerHeaderButtonStyle") is Style headerStyle)
        {
            _secondaryYear.Style = headerStyle;
        }

        _secondaryYear.Click += OnSecondaryYearClick;
        _secondaryMonth = new Button();
        if (TryFindResource("ElDatePickerHeaderButtonStyle") is Style headerStyle2)
        {
            _secondaryMonth.Style = headerStyle2;
        }

        _secondaryMonth.SetResourceReference(FrameworkElement.MarginProperty, "ElDatePickerHeaderGap");
        center.Children.Add(_secondaryYear);
        center.Children.Add(_secondaryMonth);
        Grid.SetColumn(center, 1);
        header.Children.Add(center);

        _secondaryNext = new Button { Content = CreateIcon(ElIcons.ArrowRight, "ElBrushTextRegular") };
        if (TryFindResource("ElDatePickerNavButtonStyle") is Style navStyle2)
        {
            _secondaryNext.Style = navStyle2;
        }

        _secondaryNext.Click += OnSecondaryNextClick;
        Grid.SetColumn(_secondaryNext, 2);
        header.Children.Add(_secondaryNext);

        column.Children.Add(header);
        _secondaryWeekHeader = CreateWeekHeader();
        column.Children.Add(_secondaryWeekHeader);
        if (_secondaryList is not null)
        {
            column.Children.Add(_secondaryList);
        }

        return column;
    }

    private void OnSecondaryPrevClick(object sender, RoutedEventArgs e)
    {
        if (_secondaryPanel is null)
        {
            return;
        }

        _secondaryPanel.Navigate(-1);
        RebuildPanel();
    }

    private void OnSecondaryNextClick(object sender, RoutedEventArgs e)
    {
        if (_secondaryPanel is null)
        {
            return;
        }

        _secondaryPanel.Navigate(1);
        RebuildPanel();
    }

    private void OnSecondaryYearClick(object sender, RoutedEventArgs e)
    {
        if (_secondaryPanel is null || _secondaryPanel.View != ElDatePanelView.Date)
        {
            return;
        }

        _secondaryPanel.View = ElDatePanelView.Year;
        RebuildPanel();
    }

    private void OnSecondaryCellMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        var cell = FindCell(e.OriginalSource as DependencyObject);
        if (cell is not null)
        {
            SelectCell(cell, _secondaryPanel);
            e.Handled = true;
        }
    }

    private StackPanel CreateTimePanel()
    {
        var panel = new StackPanel();
        panel.SetResourceReference(FrameworkElement.MarginProperty, "ElDatePickerTimeSectionMargin");
        var locale = ElLocale.For(this);
        _startTimeBoxes = CreateTimeRow(panel, IsRange ? locale.DateStartLabel : locale.DateTimeLabel, isEnd: false);
        if (IsRange)
        {
            _endTimeBoxes = CreateTimeRow(panel, locale.DateEndLabel, isEnd: true);
        }

        return panel;
    }

    private TextBox[] CreateTimeRow(StackPanel parent, string label, bool isEnd)
    {
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
        };
        row.SetResourceReference(FrameworkElement.MarginProperty, "ElDatePickerTimeRowMargin");
        var labelBlock = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center };
        labelBlock.SetResourceReference(TextBlock.FontSizeProperty, "ElDatePickerFooterFontSize");
        labelBlock.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextSecondary");
        labelBlock.SetResourceReference(FrameworkElement.MarginProperty, "ElDatePickerTimeLabelMargin");
        row.Children.Add(labelBlock);

        var boxes = new TextBox[3];
        for (var i = 0; i < 3; i++)
        {
            var box = new TextBox
            {
                MaxLength = 2,
                TextAlignment = TextAlignment.Center,
                Tag = new TimeBoxTag(isEnd, i),
            };
            if (TryFindResource("ElDatePickerTimeInputStyle") is Style style)
            {
                box.Style = style;
            }

            if (i > 0)
            {
                box.SetResourceReference(FrameworkElement.MarginProperty, "ElDatePickerTimeInputGap");
            }

            box.PreviewKeyDown += OnTimeBoxPreviewKeyDown;
            box.LostKeyboardFocus += OnTimeBoxLostFocus;
            row.Children.Add(box);
            boxes[i] = box;
        }

        parent.Children.Add(row);
        return boxes;
    }

    private StackPanel CreateFooter()
    {
        var footer = new Grid();
        footer.SetResourceReference(FrameworkElement.MarginProperty, "ElDatePickerFooterPadding");
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        _todayButton = new Button { Content = ElLocale.For(this).TodayText };
        if (TryFindResource("ElDatePickerFooterButtonStyle") is Style footerStyle)
        {
            _todayButton.Style = footerStyle;
        }

        _todayButton.Click += OnTodayClick;
        Grid.SetColumn(_todayButton, 0);
        footer.Children.Add(_todayButton);

        _confirmButton = new Button { Content = ElLocale.For(this).ConfirmText };
        if (TryFindResource("ElDatePickerFooterButtonStyle") is Style footerStyle2)
        {
            _confirmButton.Style = footerStyle2;
        }

        _confirmButton.Click += OnConfirmClick;
        Grid.SetColumn(_confirmButton, 2);
        footer.Children.Add(_confirmButton);

        var host = new StackPanel();
        host.Children.Add(footer);
        return host;
    }

    private Path CreateIcon(Geometry geometry, string fillToken)
    {
        var path = new Path
        {
            Data = geometry,
            Stretch = Stretch.Uniform,
        };
        path.SetResourceReference(FrameworkElement.WidthProperty, "ElDatePickerIconSize");
        path.SetResourceReference(FrameworkElement.HeightProperty, "ElDatePickerIconSize");
        path.SetResourceReference(Shape.FillProperty, fillToken);
        return path;
    }

    private void RebuildPanel()
    {
        if (_cellList is null)
        {
            return;
        }

        if (_yearButton is not null)
        {
            _yearButton.Content = _panel.YearText;
        }

        if (_monthButton is not null)
        {
            _monthButton.Content = _panel.MonthText;
            _monthButton.Visibility = _panel.View == ElDatePanelView.Date ? Visibility.Visible : Visibility.Collapsed;
        }

        if (_weekHeader is not null)
        {
            _weekHeader.Visibility = _panel.View == ElDatePanelView.Date ? Visibility.Visible : Visibility.Collapsed;
        }

        var columns = _panel.View switch
        {
            ElDatePanelView.Month => 3,
            ElDatePanelView.Year => 5,
            _ => 7,
        };
        var factory = new FrameworkElementFactory(typeof(UniformGrid));
        factory.SetValue(UniformGrid.ColumnsProperty, columns);
        _cellList.ItemsPanel = new ItemsPanelTemplate(factory);

        var cells = BuildCellsFor(_panel);
        _cellList.ItemsSource = cells;
        _cellList.ItemTemplate = CellTemplate ?? TryFindResource("ElDatePickerCellTemplate") as DataTemplate;
        var active = cells.FirstOrDefault(c => c.Date.Date == _activeDate.Date && c.View == _panel.View)
                     ?? cells.FirstOrDefault(c => c.IsCurrent)
                     ?? cells.FirstOrDefault();
        if (active is not null)
        {
            _activeDate = active.Date;
            _cellList.SelectedItem = active;
            _cellList.ScrollIntoView(active);
        }

        RebuildSecondaryPanel();

        if (_timePanel is not null)
        {
            _timePanel.Visibility = _panel.HasTime ? Visibility.Visible : Visibility.Collapsed;
        }

        if (_confirmButton is not null)
        {
            _confirmButton.Visibility = _panel.HasTime ? Visibility.Visible : Visibility.Collapsed;
        }

        SyncTimeBoxes();
    }

    private void RebuildSecondaryPanel()
    {
        if (_secondaryPanel is null || _secondaryList is null)
        {
            return;
        }

        if (_secondaryYear is not null)
        {
            _secondaryYear.Content = _secondaryPanel.YearText;
        }

        if (_secondaryMonth is not null)
        {
            _secondaryMonth.Content = _secondaryPanel.MonthText;
            _secondaryMonth.Visibility = _secondaryPanel.View == ElDatePanelView.Date ? Visibility.Visible : Visibility.Collapsed;
        }

        if (_secondaryWeekHeader is not null)
        {
            _secondaryWeekHeader.Visibility = _secondaryPanel.View == ElDatePanelView.Date ? Visibility.Visible : Visibility.Collapsed;
        }

        var columns = _secondaryPanel.View switch
        {
            ElDatePanelView.Month => 3,
            ElDatePanelView.Year => 5,
            _ => 7,
        };
        var factory = new FrameworkElementFactory(typeof(UniformGrid));
        factory.SetValue(UniformGrid.ColumnsProperty, columns);
        _secondaryList.ItemsPanel = new ItemsPanelTemplate(factory);
        _secondaryList.ItemTemplate = CellTemplate ?? TryFindResource("ElDatePickerCellTemplate") as DataTemplate;
        _secondaryList.ItemsSource = BuildCellsFor(_secondaryPanel);
    }

    private IReadOnlyList<ElDateCell> BuildCellsFor(ElDatePanel panel)
    {
        var cells = panel.BuildCells(month => ElLocale.For(this).Format("el.calendar.month", month));
        if (!UsesExtendedPanel)
        {
            return cells;
        }

        var result = new List<ElDateCell>(cells.Count);
        foreach (var cell in cells)
        {
            var isSelected = cell.IsSelected;
            var isStart = cell.IsRangeStart;
            var isEnd = cell.IsRangeEnd;
            var isInRange = cell.IsInRange;
            if (IsDatesMode)
            {
                isSelected = SelectedDates.Any(d => d.Date == cell.Date.Date);
            }
            else if (IsYearsMode)
            {
                isSelected = SelectedDates.Any(d => d.Year == cell.Date.Year);
            }
            else if (IsWeekMode)
            {
                if (Value is not null && EndValue is not null)
                {
                    var start = Value.Value.Date;
                    var end = EndValue.Value.Date;
                    isStart = cell.Date.Date == start;
                    isEnd = cell.Date.Date == end;
                    isInRange = cell.Date.Date > start && cell.Date.Date < end;
                    isSelected = isStart || isEnd;
                }
                else
                {
                    isSelected = Value is not null && cell.Date.Date == Value.Value.Date;
                    isInRange = false;
                    isStart = false;
                    isEnd = false;
                }
            }
            else if (IsMonthRangeMode)
            {
                var date = cell.Date;
                var start = Value is null ? (DateTime?)null : ElDateEngine.StartOfMonth(Value.Value);
                var end = EndValue is null ? (DateTime?)null : ElDateEngine.StartOfMonth(EndValue.Value);
                if (start is not null && end is not null && end < start)
                {
                    (start, end) = (end, start);
                }

                isStart = start is not null && date == start;
                isEnd = end is not null && date == end;
                isSelected = isStart || isEnd || (start is not null && end is null && date == start);
                isInRange = start is not null && end is not null && date > start && date < end;
            }

            result.Add(new ElDateCell
            {
                Date = cell.Date,
                Label = cell.Label,
                View = cell.View,
                IsCurrent = cell.IsCurrent,
                IsToday = cell.IsToday,
                IsSelected = isSelected,
                IsInRange = isInRange,
                IsRangeStart = isStart,
                IsRangeEnd = isEnd,
                IsDisabled = cell.IsDisabled,
                ClassName = CellClassName?.Invoke(cell.Date) ?? string.Empty,
            });
        }

        return result;
    }

    private void SyncTimeBoxes()
    {
        var start = _panel.SelectedStart ?? _panel.SelectedEnd ?? ElClock.Today;
        var end = _panel.SelectedEnd ?? start;
        WriteTimeBoxes(_startTimeBoxes, start.TimeOfDay);
        WriteTimeBoxes(_endTimeBoxes, end.TimeOfDay);
    }

    private static void WriteTimeBoxes(TextBox[]? boxes, TimeSpan time)
    {
        if (boxes is null)
        {
            return;
        }

        boxes[0].Text = time.Hours.ToString("00", CultureInfo.InvariantCulture);
        boxes[1].Text = time.Minutes.ToString("00", CultureInfo.InvariantCulture);
        boxes[2].Text = time.Seconds.ToString("00", CultureInfo.InvariantCulture);
    }

}
