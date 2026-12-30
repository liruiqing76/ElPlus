using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace ElPlus;

/// <summary>
/// Element Plus 风格日历（内嵌月视图）。用法：<c>&lt;el:ElCalendar Value="{Binding Date}" /&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>el-calendar</c>：展示当前月份的 6×7 日期网格，支持上 / 下月切换、回到今天、
/// 禁用日期（<see cref="DisabledDate"/>）、键盘方向键移动选择与 <see cref="DateSelected"/> 事件。
/// 日期计算全部走 <see cref="ElDateEngine"/>，「今天」来自可注入的 <see cref="ElClock"/>。
/// </para>
/// </summary>
[TemplatePart(Name = PartPrev, Type = typeof(Button))]
[TemplatePart(Name = PartNext, Type = typeof(Button))]
[TemplatePart(Name = PartToday, Type = typeof(Button))]
[TemplatePart(Name = PartTitle, Type = typeof(TextBlock))]
[TemplatePart(Name = PartList, Type = typeof(ListBox))]
public class ElCalendar : Control, IElFormControl
{
    /// <summary>上个月按钮部件名。</summary>
    public const string PartPrev = "PART_Prev";

    /// <summary>下个月按钮部件名。</summary>
    public const string PartNext = "PART_Next";

    /// <summary>回到今天按钮部件名。</summary>
    public const string PartToday = "PART_Today";

    /// <summary>标题文本部件名。</summary>
    public const string PartTitle = "PART_Title";

    /// <summary>日期网格列表部件名。</summary>
    public const string PartList = "PART_List";

    /// <summary>星期表头部件名。</summary>
    public const string PartWeekHeader = "PART_WeekHeader";

    private static readonly DependencyPropertyKey CellsPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(Cells),
        typeof(IReadOnlyList<ElDateCell>),
        typeof(ElCalendar),
        new FrameworkPropertyMetadata(Array.Empty<ElDateCell>()));

    private static readonly DependencyPropertyKey HeaderTextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HeaderText),
        typeof(string),
        typeof(ElCalendar),
        new FrameworkPropertyMetadata(string.Empty));

    private static readonly DependencyPropertyKey WeekDaysPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(WeekDays),
        typeof(IReadOnlyList<string>),
        typeof(ElCalendar),
        new FrameworkPropertyMetadata(Array.Empty<string>()));

    private static readonly DependencyPropertyKey ViewDatePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ViewDate),
        typeof(DateTime),
        typeof(ElCalendar),
        new FrameworkPropertyMetadata(default(DateTime)));

    /// <summary>当前视图级别，默认 <see cref="ElCalendarView.Month"/>。</summary>
    public static readonly DependencyProperty ViewProperty = DependencyProperty.Register(
        nameof(View),
        typeof(ElCalendarView),
        typeof(ElCalendar),
        new FrameworkPropertyMetadata(ElCalendarView.Month, OnLayoutOptionChanged));

    /// <summary>是否开启范围选择；为 true 时 <see cref="Value"/> 为起点、<see cref="EndValue"/> 为终点，默认 false。</summary>
    public static readonly DependencyProperty RangeProperty = DependencyProperty.Register(
        nameof(Range),
        typeof(bool),
        typeof(ElCalendar),
        new FrameworkPropertyMetadata(false, OnLayoutOptionChanged));

    /// <summary>范围选择的结束日期（仅 <see cref="Range"/> 为 true 时使用，双向绑定默认开启），默认 null。</summary>
    public static readonly DependencyProperty EndValueProperty = DependencyProperty.Register(
        nameof(EndValue),
        typeof(DateTime?),
        typeof(ElCalendar),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnLayoutOptionChanged));

    /// <summary>自定义日期单元格模板（数据上下文为 <see cref="ElDateCell"/>），默认 null（使用内置模板）。</summary>
    public static readonly DependencyProperty DateCellTemplateProperty = DependencyProperty.Register(
        nameof(DateCellTemplate),
        typeof(DataTemplate),
        typeof(ElCalendar),
        new FrameworkPropertyMetadata(null, OnDateCellTemplateChanged));

    /// <summary>日期单元格附加类名回调（参数为单元格日期，返回类名；写入 <see cref="ElDateCell.ClassName"/>），默认 null。</summary>
    public static readonly DependencyProperty CellClassNameProperty = DependencyProperty.Register(
        nameof(CellClassName),
        typeof(Func<DateTime, string>),
        typeof(ElCalendar),
        new FrameworkPropertyMetadata(null, OnLayoutOptionChanged));

    private Button? _prev;
    private Button? _next;
    private Button? _today;
    private TextBlock? _title;
    private ListBox? _list;
    private ItemsControl? _weekHeader;
    private DateTime _viewDate;
    private bool _initialCaptured;
    private DateTime _initialValue;
    private DateTime? _initialEndValue;
    private bool _rangeSelecting;
    private bool _syncingRange;

    static ElCalendar()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElCalendar), new FrameworkPropertyMetadata(typeof(ElCalendar)));
    }

    /// <summary>初始化日历，默认选中今天（来自 <see cref="ElClock.Today"/>）。</summary>
    public ElCalendar()
    {
        _viewDate = ElClock.Today;
        SetCurrentValue(ValueProperty, _viewDate);
    }

    /// <summary>当前选中的日期（双向绑定默认开启），默认今天。</summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(DateTime),
        typeof(ElCalendar),
        new FrameworkPropertyMetadata(default(DateTime), FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValueChanged));

    /// <summary>禁用日期判定；返回 true 的日期不可选择，默认 null。</summary>
    public static readonly DependencyProperty DisabledDateProperty = DependencyProperty.Register(
        nameof(DisabledDate),
        typeof(Func<DateTime, bool>),
        typeof(ElCalendar),
        new FrameworkPropertyMetadata(null, OnLayoutOptionChanged));

    /// <summary>一周起始日，默认周一（与 Element Plus 一致）。</summary>
    public static readonly DependencyProperty FirstDayOfWeekProperty = DependencyProperty.Register(
        nameof(FirstDayOfWeek),
        typeof(DayOfWeek),
        typeof(ElCalendar),
        new FrameworkPropertyMetadata(DayOfWeek.Monday, OnLayoutOptionChanged));

    /// <summary>当前展示的日期网格（42 格，只读）。</summary>
    public static readonly DependencyProperty CellsProperty = CellsPropertyKey.DependencyProperty;

    /// <summary>标题文本（如“2026 年 3 月”，只读）。</summary>
    public static readonly DependencyProperty HeaderTextProperty = HeaderTextPropertyKey.DependencyProperty;

    /// <summary>星期表头文本列表（按 <see cref="FirstDayOfWeek"/> 排序，只读）。</summary>
    public static readonly DependencyProperty WeekDaysProperty = WeekDaysPropertyKey.DependencyProperty;

    /// <summary>当前展示月份中的任意一天（只读）。</summary>
    public static readonly DependencyProperty ViewDateProperty = ViewDatePropertyKey.DependencyProperty;

    /// <summary>当前选中的日期，默认今天。</summary>
    public DateTime Value
    {
        get => (DateTime)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>禁用日期判定，默认 null。</summary>
    public Func<DateTime, bool>? DisabledDate
    {
        get => (Func<DateTime, bool>?)GetValue(DisabledDateProperty);
        set => SetValue(DisabledDateProperty, value);
    }

    /// <summary>一周起始日，默认周一。</summary>
    public DayOfWeek FirstDayOfWeek
    {
        get => (DayOfWeek)GetValue(FirstDayOfWeekProperty);
        set => SetValue(FirstDayOfWeekProperty, value);
    }

    /// <summary>当前展示的日期网格（只读）。</summary>
    public IReadOnlyList<ElDateCell> Cells => (IReadOnlyList<ElDateCell>?)GetValue(CellsProperty) ?? Array.Empty<ElDateCell>();

    /// <summary>标题文本（只读）。</summary>
    public string HeaderText => (string?)GetValue(HeaderTextProperty) ?? string.Empty;

    /// <summary>星期表头文本列表（只读）。</summary>
    public IReadOnlyList<string> WeekDays => (IReadOnlyList<string>?)GetValue(WeekDaysProperty) ?? Array.Empty<string>();

    /// <summary>当前展示月份中的任意一天（只读）。</summary>
    public DateTime ViewDate => (DateTime)GetValue(ViewDateProperty);

    /// <summary>当前视图级别（月 / 年 / 十年），默认月视图。</summary>
    public ElCalendarView View
    {
        get => (ElCalendarView)GetValue(ViewProperty);
        set => SetValue(ViewProperty, value);
    }

    /// <summary>是否开启范围选择，默认 false。</summary>
    public bool Range
    {
        get => (bool)GetValue(RangeProperty);
        set => SetValue(RangeProperty, value);
    }

    /// <summary>范围选择的结束日期，默认 null。</summary>
    public DateTime? EndValue
    {
        get => (DateTime?)GetValue(EndValueProperty);
        set => SetValue(EndValueProperty, value);
    }

    /// <summary>自定义日期单元格模板，默认 null。</summary>
    public DataTemplate? DateCellTemplate
    {
        get => (DataTemplate?)GetValue(DateCellTemplateProperty);
        set => SetValue(DateCellTemplateProperty, value);
    }

    /// <summary>日期单元格附加类名回调，默认 null。</summary>
    public Func<DateTime, string>? CellClassName
    {
        get => (Func<DateTime, string>?)GetValue(CellClassNameProperty);
        set => SetValue(CellClassNameProperty, value);
    }

    /// <summary>用户通过点击 / 键盘选中某个日期时触发。</summary>
    public event EventHandler? DateSelected;

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_prev is not null)
        {
            _prev.Click -= OnPrevClick;
        }

        if (_next is not null)
        {
            _next.Click -= OnNextClick;
        }

        if (_today is not null)
        {
            _today.Click -= OnTodayClick;
        }

        if (_list is not null)
        {
            _list.PreviewMouseLeftButtonUp -= OnListMouseLeftButtonUp;
            _list.PreviewKeyDown -= OnListPreviewKeyDown;
        }

        if (_title is not null)
        {
            _title.PreviewMouseLeftButtonUp -= OnTitleMouseLeftButtonUp;
        }

        base.OnApplyTemplate();

        _prev = GetTemplateChild(PartPrev) as Button;
        _next = GetTemplateChild(PartNext) as Button;
        _today = GetTemplateChild(PartToday) as Button;
        if (_today is not null)
        {
            _today.Content = ElLocale.For(this).TodayText;
        }

        _title = GetTemplateChild(PartTitle) as TextBlock;
        _list = GetTemplateChild(PartList) as ListBox;
        _weekHeader = GetTemplateChild(PartWeekHeader) as ItemsControl;

        if (_prev is not null)
        {
            _prev.Click += OnPrevClick;
        }

        if (_next is not null)
        {
            _next.Click += OnNextClick;
        }

        if (_today is not null)
        {
            _today.Click += OnTodayClick;
        }

        if (_title is not null)
        {
            _title.Cursor = Cursors.Hand;
            _title.PreviewMouseLeftButtonUp += OnTitleMouseLeftButtonUp;
        }

        if (_list is not null)
        {
            _list.PreviewMouseLeftButtonUp += OnListMouseLeftButtonUp;
            _list.PreviewKeyDown += OnListPreviewKeyDown;
        }

        Rebuild();
    }

    /// <inheritdoc />
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        if (!IsKeyboardFocusWithin)
        {
            ElValidate.RaiseValidateRequested(this, ElFormTrigger.Blur);
        }
    }

    /// <inheritdoc />
    object? IElFormControl.GetFormValue() => Value;

    /// <inheritdoc />
    void IElFormControl.ResetFormValue()
    {
        if (!_initialCaptured)
        {
            _initialValue = Value;
            _initialEndValue = EndValue;
            _initialCaptured = true;
        }

        Value = _initialValue;
        EndValue = _initialEndValue;
    }

    /// <summary>切换到上一页（月视图减 1 月，年视图减 1 年，十年视图减 10 年）。</summary>
    public void PreviousMonth()
    {
        _viewDate = NormalizeViewDate(_viewDate);
        _viewDate = View switch
        {
            ElCalendarView.Year => _viewDate.AddYears(-1),
            ElCalendarView.Decade => _viewDate.AddYears(-10),
            _ => _viewDate.AddMonths(-1),
        };
        Rebuild();
    }

    /// <summary>切换到下一页（月视图加 1 月，年视图加 1 年，十年视图加 10 年）。</summary>
    public void NextMonth()
    {
        _viewDate = NormalizeViewDate(_viewDate);
        _viewDate = View switch
        {
            ElCalendarView.Year => _viewDate.AddYears(1),
            ElCalendarView.Decade => _viewDate.AddYears(10),
            _ => _viewDate.AddMonths(1),
        };
        Rebuild();
    }

    /// <summary>
    /// 把无效的展示日期（默认值 / 公元 1 年，常见于绑定在 DataContext 就绪前的占位写入）回退到今天，
    /// 避免 <see cref="ElDateEngine.BuildDateCells"/> 计算前后月补位时日期下溢。
    /// </summary>
    private static DateTime NormalizeViewDate(DateTime value) =>
        value == default || value.Year < 2 ? ElClock.Today : value;

    /// <summary>回到今天所在月份并切回月视图（不改变选中值）。</summary>
    public void GoToToday()
    {
        _viewDate = ElClock.Today;
        if (View != ElCalendarView.Month)
        {
            SetCurrentValue(ViewProperty, ElCalendarView.Month);
            return;
        }

        Rebuild();
    }

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var calendar = (ElCalendar)d;
        if (!calendar._syncingRange)
        {
            calendar._rangeSelecting = false;
        }

        calendar._viewDate = NormalizeViewDate(calendar.Value);
        calendar.Rebuild();
    }

    private static void OnLayoutOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var calendar = (ElCalendar)d;
        if (!calendar.Range)
        {
            calendar._rangeSelecting = false;
        }

        calendar.Rebuild();
    }

    private static void OnDateCellTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var calendar = (ElCalendar)d;
        if (calendar._list is not null)
        {
            calendar._list.ItemTemplate = calendar.DateCellTemplate
                ?? calendar.TryFindResource("ElCalendarCellTemplate") as DataTemplate;
        }
    }

    private void Rebuild()
    {
        if (!_initialCaptured)
        {
            _initialValue = Value;
            _initialEndValue = EndValue;
            _initialCaptured = true;
        }

        var today = ElClock.Today;
        var viewDate = NormalizeViewDate(_viewDate);
        var locale = ElLocale.For(this);
        IReadOnlyList<ElDateCell> cells;
        string header;
        switch (View)
        {
            case ElCalendarView.Year:
                cells = ElDateEngine.BuildMonthCells(viewDate.Year, Value, DisabledDate, today, month => locale.Format("el.calendar.month", month));
                header = locale.CalendarYear(viewDate.Year);
                break;
            case ElCalendarView.Decade:
            {
                var decadeStart = viewDate.Year - (viewDate.Year % 10);
                cells = ElDateEngine.BuildYearCells(decadeStart, Value, DisabledDate, today);
                header = $"{decadeStart} - {decadeStart + 9}";
                break;
            }
            default:
                cells = ElDateEngine.BuildDateCells(
                    viewDate,
                    FirstDayOfWeek,
                    Value,
                    Range ? EndValue : null,
                    DisabledDate,
                    today);
                header = locale.CalendarYearMonth(viewDate.Year, viewDate.Month);
                break;
        }

        if (CellClassName is not null)
        {
            cells = cells.Select(cell => new ElDateCell
            {
                Date = cell.Date,
                Label = cell.Label,
                View = cell.View,
                IsCurrent = cell.IsCurrent,
                IsToday = cell.IsToday,
                IsSelected = cell.IsSelected,
                IsInRange = cell.IsInRange,
                IsRangeStart = cell.IsRangeStart,
                IsRangeEnd = cell.IsRangeEnd,
                IsDisabled = cell.IsDisabled,
                ClassName = CellClassName(cell.Date) ?? string.Empty,
            }).ToList();
        }

        SetValue(CellsPropertyKey, cells);
        SetValue(ViewDatePropertyKey, viewDate);
        if (!string.Equals(HeaderText, header, StringComparison.Ordinal))
        {
            SetValue(HeaderTextPropertyKey, header);
        }

        if (_list is not null)
        {
            _list.ItemTemplate = DateCellTemplate ?? TryFindResource("ElCalendarCellTemplate") as DataTemplate;
            var columns = View switch
            {
                ElCalendarView.Year => 4,
                ElCalendarView.Decade => 5,
                _ => 7,
            };
            var factory = new FrameworkElementFactory(typeof(UniformGrid));
            factory.SetValue(UniformGrid.ColumnsProperty, columns);
            _list.ItemsPanel = new ItemsPanelTemplate(factory);
        }

        if (_weekHeader is not null)
        {
            _weekHeader.Visibility = View == ElCalendarView.Month ? Visibility.Visible : Visibility.Collapsed;
        }

        var weekLabels = locale.WeekDayNames;
        var ordered = new List<string>(7);
        if (View == ElCalendarView.Month)
        {
            for (var i = 0; i < 7; i++)
            {
                ordered.Add(weekLabels[((int)FirstDayOfWeek + i) % 7]);
            }
        }

        if (WeekDays.Count != ordered.Count || !WeekDays.SequenceEqual(ordered))
        {
            SetValue(WeekDaysPropertyKey, ordered);
        }
    }

    private void OnPrevClick(object sender, RoutedEventArgs e) => PreviousMonth();

    private void OnNextClick(object sender, RoutedEventArgs e) => NextMonth();

    private void OnTodayClick(object sender, RoutedEventArgs e) => GoToToday();

    private void OnTitleMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (View == ElCalendarView.Month)
        {
            SetCurrentValue(ViewProperty, ElCalendarView.Year);
            e.Handled = true;
        }
        else if (View == ElCalendarView.Year)
        {
            SetCurrentValue(ViewProperty, ElCalendarView.Decade);
            e.Handled = true;
        }
    }

    private void OnListMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        var cell = FindCell(e.OriginalSource as DependencyObject);
        if (cell is not null)
        {
            SelectCell(cell);
            e.Handled = true;
        }
    }

    private void OnListPreviewKeyDown(object sender, KeyEventArgs e)
    {
        var current = Value.Date;
        switch (e.Key)
        {
            case Key.Left:
                TrySelectDate(current.AddDays(-1));
                e.Handled = true;
                break;
            case Key.Right:
                TrySelectDate(current.AddDays(1));
                e.Handled = true;
                break;
            case Key.Up:
                TrySelectDate(current.AddDays(-7));
                e.Handled = true;
                break;
            case Key.Down:
                TrySelectDate(current.AddDays(7));
                e.Handled = true;
                break;
            case Key.PageUp:
                TrySelectDate(current.AddMonths(-1));
                e.Handled = true;
                break;
            case Key.PageDown:
                TrySelectDate(current.AddMonths(1));
                e.Handled = true;
                break;
            case Key.Enter:
            case Key.Space:
                if (_list?.SelectedItem is ElDateCell cell)
                {
                    SelectCell(cell);
                }
                else
                {
                    TrySelectDate(current);
                }

                e.Handled = true;
                break;
        }
    }

    private void TrySelectDate(DateTime date)
    {
        if (ElDateEngine.IsDisabled(date, DisabledDate))
        {
            return;
        }

        SelectValue(date.Date);
    }

    private void SelectCell(ElDateCell cell)
    {
        if (cell.IsDisabled)
        {
            return;
        }

        if (View == ElCalendarView.Decade)
        {
            _viewDate = new DateTime(cell.Date.Year, _viewDate.Month, 1);
            SetCurrentValue(ViewProperty, ElCalendarView.Year);
            return;
        }

        if (View == ElCalendarView.Year)
        {
            _viewDate = new DateTime(_viewDate.Year, cell.Date.Month, 1);
            SetCurrentValue(ViewProperty, ElCalendarView.Month);
            return;
        }

        if (Range)
        {
            SelectRange(cell.Date.Date);
            return;
        }

        SelectValue(cell.Date.Date);
    }

    private void SelectRange(DateTime date)
    {
        if (!_rangeSelecting)
        {
            _syncingRange = true;
            try
            {
                if (EndValue is not null)
                {
                    SetCurrentValue(EndValueProperty, null);
                }

                SetCurrentValue(ValueProperty, date);
            }
            finally
            {
                _syncingRange = false;
            }

            _rangeSelecting = true;
        }
        else
        {
            var (start, end) = ElDateEngine.NormalizeRange(Value.Date, date);
            _syncingRange = true;
            try
            {
                SetCurrentValue(ValueProperty, start);
                SetCurrentValue(EndValueProperty, end);
            }
            finally
            {
                _syncingRange = false;
            }

            _rangeSelecting = false;
        }

        DateSelected?.Invoke(this, EventArgs.Empty);
        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
    }

    private void SelectValue(DateTime date)
    {
        if (Value.Date != date)
        {
            SetCurrentValue(ValueProperty, date);
        }
        else if (_viewDate.Year != date.Year || _viewDate.Month != date.Month)
        {
            _viewDate = date;
            Rebuild();
        }

        DateSelected?.Invoke(this, EventArgs.Empty);
        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
    }

    private static ElDateCell? FindCell(DependencyObject? node)
    {
        while (node is not null)
        {
            if (node is FrameworkElement { DataContext: ElDateCell cell })
            {
                return cell;
            }

            node = System.Windows.Media.VisualTreeHelper.GetParent(node);
        }

        return null;
    }
}
