using System.Windows;
using System.Windows.Controls;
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

    private Button? _prev;
    private Button? _next;
    private Button? _today;
    private ListBox? _list;
    private DateTime _viewDate;
    private bool _initialCaptured;
    private DateTime _initialValue;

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

        base.OnApplyTemplate();

        _prev = GetTemplateChild(PartPrev) as Button;
        _next = GetTemplateChild(PartNext) as Button;
        _today = GetTemplateChild(PartToday) as Button;
        _list = GetTemplateChild(PartList) as ListBox;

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
            _initialCaptured = true;
        }

        Value = _initialValue;
    }

    /// <summary>切换到上个月。</summary>
    public void PreviousMonth()
    {
        _viewDate = _viewDate.AddMonths(-1);
        Rebuild();
    }

    /// <summary>切换到下个月。</summary>
    public void NextMonth()
    {
        _viewDate = _viewDate.AddMonths(1);
        Rebuild();
    }

    /// <summary>回到今天所在月份（不改变选中值）。</summary>
    public void GoToToday()
    {
        _viewDate = ElClock.Today;
        Rebuild();
    }

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var calendar = (ElCalendar)d;
        calendar._viewDate = calendar.Value;
        calendar.Rebuild();
    }

    private static void OnLayoutOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ElCalendar)d).Rebuild();
    }

    private void Rebuild()
    {
        if (!_initialCaptured)
        {
            _initialValue = Value;
            _initialCaptured = true;
        }

        var today = ElClock.Today;
        var cells = ElDateEngine.BuildDateCells(_viewDate, FirstDayOfWeek, Value, null, DisabledDate, today);
        SetValue(CellsPropertyKey, cells);
        SetValue(ViewDatePropertyKey, _viewDate);
        var header = $"{_viewDate.Year} 年 {_viewDate.Month} 月";
        if (!string.Equals(HeaderText, header, StringComparison.Ordinal))
        {
            SetValue(HeaderTextPropertyKey, header);
        }

        var weekLabels = new[] { "日", "一", "二", "三", "四", "五", "六" };
        var ordered = new List<string>(7);
        for (var i = 0; i < 7; i++)
        {
            ordered.Add(weekLabels[((int)FirstDayOfWeek + i) % 7]);
        }

        if (WeekDays.Count != 7 || !WeekDays.SequenceEqual(ordered))
        {
            SetValue(WeekDaysPropertyKey, ordered);
        }
    }

    private void OnPrevClick(object sender, RoutedEventArgs e) => PreviousMonth();

    private void OnNextClick(object sender, RoutedEventArgs e) => NextMonth();

    private void OnTodayClick(object sender, RoutedEventArgs e) => GoToToday();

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

        SelectValue(cell.Date.Date);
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
