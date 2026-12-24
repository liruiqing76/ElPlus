using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// Element Plus 风格时间下拉选择器（固定步长的下拉列表）。用法：
/// <c>&lt;el:ElTimeSelect Value="{Binding Time}" Start="09:00" End="18:00" Step="00:30" /&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>el-time-select</c>：按 <see cref="Start"/> / <see cref="End"/> / <see cref="Step"/>
/// 生成时间选项，下拉面板统一经 <see cref="OverlayManager"/> 显示并支持虚拟化、键盘 Up / Down / Enter / Esc、
/// 点击外部关闭与清空。
/// </para>
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(Border))]
[TemplatePart(Name = PartClear, Type = typeof(Button))]
public class ElTimeSelect : Control, IElFormControl
{
    /// <summary>模板根元素部件名。</summary>
    public const string PartRoot = "PART_Root";

    /// <summary>清除按钮部件名。</summary>
    public const string PartClear = "PART_Clear";

    private static readonly DependencyPropertyKey DisplayTextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(DisplayText),
        typeof(string),
        typeof(ElTimeSelect),
        new FrameworkPropertyMetadata(string.Empty));

    private static readonly DependencyPropertyKey HasSelectionPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasSelection),
        typeof(bool),
        typeof(ElTimeSelect),
        new FrameworkPropertyMetadata(false));

    private static readonly DependencyPropertyKey FormattedValuePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(FormattedValue),
        typeof(string),
        typeof(ElTimeSelect),
        new FrameworkPropertyMetadata(string.Empty));

    private Border? _root;
    private Button? _clearButton;
    private OverlayHandle? _handle;
    private Border? _surface;
    private ListBox? _listBox;
    private List<ElSelectOption> _entries = new();
    private bool _suppressDropDownChange;
    private bool _initialCaptured;
    private TimeSpan? _initialValue;

    static ElTimeSelect()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElTimeSelect), new FrameworkPropertyMetadata(typeof(ElTimeSelect)));
    }

    /// <summary>初始化时间下拉选择器并监听加载 / 卸载事件。</summary>
    public ElTimeSelect()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>选中时间（双向绑定默认开启），默认 null。</summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(TimeSpan?),
        typeof(ElTimeSelect),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValueChanged));

    /// <summary>可选时间范围的起点，默认 09:00。</summary>
    public static readonly DependencyProperty StartProperty = DependencyProperty.Register(
        nameof(Start),
        typeof(TimeSpan),
        typeof(ElTimeSelect),
        new FrameworkPropertyMetadata(new TimeSpan(9, 0, 0), OnOptionsChanged));

    /// <summary>可选时间范围的终点，默认 18:00。</summary>
    public static readonly DependencyProperty EndProperty = DependencyProperty.Register(
        nameof(End),
        typeof(TimeSpan),
        typeof(ElTimeSelect),
        new FrameworkPropertyMetadata(new TimeSpan(18, 0, 0), OnOptionsChanged));

    /// <summary>选项步长，默认 30 分钟；必须大于 0。</summary>
    public static readonly DependencyProperty StepProperty = DependencyProperty.Register(
        nameof(Step),
        typeof(TimeSpan),
        typeof(ElTimeSelect),
        new FrameworkPropertyMetadata(new TimeSpan(0, 30, 0), OnOptionsChanged));

    /// <summary>时间显示格式，默认 <c>HH:mm</c>。</summary>
    public static readonly DependencyProperty FormatProperty = DependencyProperty.Register(
        nameof(Format),
        typeof(string),
        typeof(ElTimeSelect),
        new FrameworkPropertyMetadata("HH:mm", OnOptionsChanged));

    /// <summary>可选时间下限（含），格式 <c>HH:mm</c> 或 <c>HH:mm:ss</c>；null 表示不限制，默认 null。</summary>
    public static readonly DependencyProperty MinTimeProperty = DependencyProperty.Register(
        nameof(MinTime),
        typeof(string),
        typeof(ElTimeSelect),
        new FrameworkPropertyMetadata(null, OnOptionsChanged));

    /// <summary>可选时间上限（含），格式 <c>HH:mm</c> 或 <c>HH:mm:ss</c>；null 表示不限制，默认 null。</summary>
    public static readonly DependencyProperty MaxTimeProperty = DependencyProperty.Register(
        nameof(MaxTime),
        typeof(string),
        typeof(ElTimeSelect),
        new FrameworkPropertyMetadata(null, OnOptionsChanged));

    /// <summary>占位提示文本，默认 null。</summary>
    public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.Register(
        nameof(Placeholder),
        typeof(string),
        typeof(ElTimeSelect),
        new FrameworkPropertyMetadata(null));

    /// <summary>是否可清空，默认 false。</summary>
    public static readonly DependencyProperty ClearableProperty = DependencyProperty.Register(
        nameof(Clearable),
        typeof(bool),
        typeof(ElTimeSelect),
        new FrameworkPropertyMetadata(false));

    /// <summary>是否允许手工编辑，默认 true；WPF 端选择器不支持直接键入，保留 API 用于对齐 Element Plus。</summary>
    public static readonly DependencyProperty EditableProperty = DependencyProperty.Register(
        nameof(Editable),
        typeof(bool),
        typeof(ElTimeSelect),
        new FrameworkPropertyMetadata(true));

    /// <summary>绑定值格式化字符串；设置后 <see cref="FormattedValue"/> 按它输出，默认 null。</summary>
    public static readonly DependencyProperty ValueFormatProperty = DependencyProperty.Register(
        nameof(ValueFormat),
        typeof(string),
        typeof(ElTimeSelect),
        new FrameworkPropertyMetadata(null, OnOptionsChanged));

    /// <summary>下拉面板附加类名，默认 null；WPF 无 CSS 类，等价写入面板表面 <see cref="FrameworkElement.Tag"/>。</summary>
    public static readonly DependencyProperty PopperClassProperty = DependencyProperty.Register(
        nameof(PopperClass),
        typeof(string),
        typeof(ElTimeSelect),
        new FrameworkPropertyMetadata(null, OnPopperClassChanged));

    /// <summary>下拉面板是否打开（双向绑定默认开启），默认 false。</summary>
    public static readonly DependencyProperty IsDropDownOpenProperty = DependencyProperty.Register(
        nameof(IsDropDownOpen),
        typeof(bool),
        typeof(ElTimeSelect),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnDropDownOpenChanged));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElTimeSelect));

    /// <summary>当前显示的文本（只读），未选中时为空字符串。</summary>
    public static readonly DependencyProperty DisplayTextProperty = DisplayTextPropertyKey.DependencyProperty;

    /// <summary>当前是否存在选中值（只读）。</summary>
    public static readonly DependencyProperty HasSelectionProperty = HasSelectionPropertyKey.DependencyProperty;

    /// <summary>按 <see cref="ValueFormat"/>（未设置时按 <see cref="Format"/>）格式化后的值文本（只读）。</summary>
    public static readonly DependencyProperty FormattedValueProperty = FormattedValuePropertyKey.DependencyProperty;

    /// <summary>可选时间下限（含），默认 null。</summary>
    public string? MinTime
    {
        get => (string?)GetValue(MinTimeProperty);
        set => SetValue(MinTimeProperty, value);
    }

    /// <summary>可选时间上限（含），默认 null。</summary>
    public string? MaxTime
    {
        get => (string?)GetValue(MaxTimeProperty);
        set => SetValue(MaxTimeProperty, value);
    }

    /// <summary>选中时间，默认 null。</summary>
    public TimeSpan? Value
    {
        get => (TimeSpan?)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>可选时间范围起点，默认 09:00。</summary>
    public TimeSpan Start
    {
        get => (TimeSpan)GetValue(StartProperty);
        set => SetValue(StartProperty, value);
    }

    /// <summary>可选时间范围终点，默认 18:00。</summary>
    public TimeSpan End
    {
        get => (TimeSpan)GetValue(EndProperty);
        set => SetValue(EndProperty, value);
    }

    /// <summary>选项步长，默认 30 分钟。</summary>
    public TimeSpan Step
    {
        get => (TimeSpan)GetValue(StepProperty);
        set => SetValue(StepProperty, value);
    }

    /// <summary>时间显示格式，默认 <c>HH:mm</c>。</summary>
    public string Format
    {
        get => (string?)GetValue(FormatProperty) ?? "HH:mm";
        set => SetValue(FormatProperty, value);
    }

    /// <summary>占位提示文本，默认 null。</summary>
    public string? Placeholder
    {
        get => (string?)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    /// <summary>是否可清空，默认 false。</summary>
    public bool Clearable
    {
        get => (bool)GetValue(ClearableProperty);
        set => SetValue(ClearableProperty, value);
    }

    /// <summary>是否允许手工编辑，默认 true。</summary>
    public bool Editable
    {
        get => (bool)GetValue(EditableProperty);
        set => SetValue(EditableProperty, value);
    }

    /// <summary>绑定值格式化字符串，默认 null。</summary>
    public string? ValueFormat
    {
        get => (string?)GetValue(ValueFormatProperty);
        set => SetValue(ValueFormatProperty, value);
    }

    /// <summary>下拉面板附加类名，默认 null。</summary>
    public string? PopperClass
    {
        get => (string?)GetValue(PopperClassProperty);
        set => SetValue(PopperClassProperty, value);
    }

    /// <summary>按 <see cref="ValueFormat"/>（未设置时按 <see cref="Format"/>）格式化后的值文本（只读）。</summary>
    public string FormattedValue => (string?)GetValue(FormattedValueProperty) ?? string.Empty;

    /// <summary>下拉面板是否打开，默认 false。</summary>
    public bool IsDropDownOpen
    {
        get => (bool)GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域。</summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <summary>当前显示文本（只读）。</summary>
    public string DisplayText => (string?)GetValue(DisplayTextProperty) ?? string.Empty;

    /// <summary>当前是否存在选中值（只读）。</summary>
    public bool HasSelection => (bool)GetValue(HasSelectionProperty);

    /// <summary>选中值发生变化时触发。</summary>
    public event EventHandler? ValueChanged;

    /// <summary>按当前起点 / 终点 / 步长生成时间选项列表（元素类型为 <see cref="ElSelectOption"/>，Value 为 <see cref="TimeSpan"/>）。</summary>
    public IReadOnlyList<ElSelectOption> BuildOptions()
    {
        var options = new List<ElSelectOption>();
        if (Step <= TimeSpan.Zero || End < Start)
        {
            return options;
        }

        TimeSpan? min = ElTimeEngine.TryParse(MinTime, out var parsedMin) ? parsedMin : null;
        TimeSpan? max = ElTimeEngine.TryParse(MaxTime, out var parsedMax) ? parsedMax : null;
        var guard = 0;
        for (var time = Start; time <= End && guard < 10000; time += Step, guard++)
        {
            if ((min is not null && time < min.Value) || (max is not null && time > max.Value))
            {
                continue;
            }

            options.Add(new ElSelectOption
            {
                Label = ElTimeEngine.Format(time, Format),
                Value = time,
            });
        }

        return options;
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_root is not null)
        {
            _root.MouseLeftButtonDown -= OnRootMouseLeftButtonDown;
        }

        if (_clearButton is not null)
        {
            _clearButton.Click -= OnClearClick;
        }

        base.OnApplyTemplate();

        _root = GetTemplateChild(PartRoot) as Border;
        _clearButton = GetTemplateChild(PartClear) as Button;

        if (_root is not null)
        {
            _root.MouseLeftButtonDown += OnRootMouseLeftButtonDown;
        }

        if (_clearButton is not null)
        {
            _clearButton.Click += OnClearClick;
        }

        UpdateSelectionVisuals();
    }

    /// <inheritdoc />
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.Handled || !IsEnabled)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.Down:
            case Key.Up:
                if (!IsDropDownOpen)
                {
                    IsDropDownOpen = true;
                    e.Handled = true;
                }

                break;
            case Key.Enter:
            case Key.Space:
                if (!IsDropDownOpen)
                {
                    IsDropDownOpen = true;
                    e.Handled = true;
                }

                break;
            case Key.Escape:
                if (IsDropDownOpen)
                {
                    IsDropDownOpen = false;
                    e.Handled = true;
                }

                break;
        }
    }

    /// <inheritdoc />
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        if (!IsDropDownOpen && !IsKeyboardFocusWithin)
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

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (!_initialCaptured)
        {
            _initialValue = Value;
            _initialCaptured = true;
        }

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

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var select = (ElTimeSelect)d;
        select.UpdateSelectionVisuals();
        select.ValueChanged?.Invoke(select, EventArgs.Empty);
    }

    private static void OnOptionsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var select = (ElTimeSelect)d;
        select.UpdateSelectionVisuals();
        if (select._listBox is not null)
        {
            select.RebuildEntries();
        }
    }

    private static void OnPopperClassChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var select = (ElTimeSelect)d;
        if (select._surface is not null)
        {
            select._surface.Tag = select.PopperClass;
        }
    }

    private static void OnDropDownOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var select = (ElTimeSelect)d;
        if (select._suppressDropDownChange)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            select.OpenDropDownInternal();
        }
        else
        {
            select.CloseDropDownInternal();
        }
    }

    private void UpdateSelectionVisuals()
    {
        var value = Value;
        var text = value is null ? string.Empty : ElTimeEngine.Format(value.Value, Format);
        if (!string.Equals(DisplayText, text, StringComparison.Ordinal))
        {
            SetValue(DisplayTextPropertyKey, text);
        }

        var formatted = value is null ? string.Empty : ElTimeEngine.Format(value.Value, ValueFormat ?? Format);
        if (!string.Equals(FormattedValue, formatted, StringComparison.Ordinal))
        {
            SetValue(FormattedValuePropertyKey, formatted);
        }

        var has = value is not null;
        if (!Equals(HasSelection, has))
        {
            SetValue(HasSelectionPropertyKey, has);
        }
    }

    private void OpenDropDownInternal()
    {
        if (_handle is not null || !IsLoaded)
        {
            return;
        }

        _surface = ElDropDown.CreateSurface(this, "ElTimeSelectDropdownSurface");
        _surface.Tag = PopperClass;
        _listBox = ElDropDown.CreateListBox(this, "ElTimeSelectPanel");
        if (TryFindResource("ElTimeSelectOptionItemStyle") is Style itemStyle)
        {
            _listBox.ItemContainerStyle = itemStyle;
        }

        if (TryFindResource("ElTimeSelectOptionTemplate") is DataTemplate template)
        {
            _listBox.ItemTemplate = template;
        }

        _listBox.PreviewKeyDown += OnListPreviewKeyDown;
        _listBox.PreviewMouseLeftButtonUp += OnListMouseLeftButtonUp;
        _surface.Child = _listBox;
        _surface.Loaded += OnSurfaceLoaded;

        RebuildEntries();
        var offset = ElDropDown.ReadDouble(this, "ElTimeSelectDropdownOffset", 4d);
        _handle = ElDropDown.Show(this, _surface, offset);
        _handle.Closed += OnOverlayClosed;

        if (_surface.IsLoaded)
        {
            FocusDropDown();
        }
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
        if (_listBox is not null)
        {
            _listBox.PreviewKeyDown -= OnListPreviewKeyDown;
            _listBox.PreviewMouseLeftButtonUp -= OnListMouseLeftButtonUp;
        }

        if (_surface is not null)
        {
            _surface.Loaded -= OnSurfaceLoaded;
        }

        _listBox = null;
        _surface = null;
        FocusSelf();
    }

    private void OnSurfaceLoaded(object sender, RoutedEventArgs e)
    {
        if (_listBox?.SelectedItem is not null)
        {
            _listBox.ScrollIntoView(_listBox.SelectedItem);
        }

        FocusDropDown();
    }

    private void FocusDropDown() => _listBox?.Focus();

    private void FocusSelf()
    {
        if (IsLoaded)
        {
            Focus();
        }
    }

    private void RebuildEntries()
    {
        _entries = BuildOptions().ToList();
        foreach (var entry in _entries)
        {
            entry.IsSelected = Value is not null && Equals(entry.Value, Value.Value);
        }

        if (_listBox is not null)
        {
            _listBox.ItemsSource = _entries;
            var target = _entries.FirstOrDefault(o => o.IsSelected) ?? _entries.FirstOrDefault();
            _listBox.SelectedItem = target;
            if (target is not null)
            {
                _listBox.ScrollIntoView(target);
            }
        }
    }

    private void OnRootMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (!IsEnabled)
        {
            return;
        }

        Focus();
        IsDropDownOpen = !IsDropDownOpen;
        e.Handled = true;
    }

    private void OnClearClick(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        ClearSelection();
    }

    /// <summary>清除选中时间并触发校验变化。</summary>
    public void ClearSelection()
    {
        SetCurrentValue(ValueProperty, null);
        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
        FocusSelf();
    }

    private void OnListPreviewKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Enter:
            case Key.Space:
                CommitHighlighted();
                e.Handled = true;
                break;
            case Key.Escape:
                IsDropDownOpen = false;
                e.Handled = true;
                break;
            case Key.Down:
                MoveHighlight(1);
                e.Handled = true;
                break;
            case Key.Up:
                MoveHighlight(-1);
                e.Handled = true;
                break;
            case Key.Home:
                if (_listBox is not null && _entries.Count > 0)
                {
                    _listBox.SelectedItem = _entries[0];
                    _listBox.ScrollIntoView(_entries[0]);
                }

                e.Handled = true;
                break;
            case Key.End:
                if (_listBox is not null && _entries.Count > 0)
                {
                    _listBox.SelectedItem = _entries[^1];
                    _listBox.ScrollIntoView(_entries[^1]);
                }

                e.Handled = true;
                break;
        }
    }

    private void MoveHighlight(int delta)
    {
        if (_listBox is null || _entries.Count == 0)
        {
            return;
        }

        var current = _listBox.SelectedItem as ElSelectOption;
        var index = current is null ? (delta > 0 ? -1 : _entries.Count) : _entries.IndexOf(current);
        var next = Math.Clamp(index + delta, 0, _entries.Count - 1);
        _listBox.SelectedItem = _entries[next];
        _listBox.ScrollIntoView(_entries[next]);
    }

    private void CommitHighlighted()
    {
        if (_listBox?.SelectedItem is ElSelectOption option && option.Value is TimeSpan time)
        {
            SetCurrentValue(ValueProperty, time);
            IsDropDownOpen = false;
            ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
        }
    }

    private void OnListMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        var node = e.OriginalSource as DependencyObject;
        while (node is not null && node is not ListBoxItem)
        {
            node = VisualTreeHelper.GetParent(node);
        }

        if (node is ListBoxItem { DataContext: ElSelectOption option } && option.Value is TimeSpan time)
        {
            SetCurrentValue(ValueProperty, time);
            IsDropDownOpen = false;
            ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
            e.Handled = true;
        }
    }
}
