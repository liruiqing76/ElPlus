using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// Element Plus 风格时间选择器。用法：<c>&lt;el:ElTimePicker Value="{Binding Time}" Format="HH:mm:ss" /&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>el-time-picker</c>：支持手工输入（HH:mm 或 HH:mm:ss，Enter 提交、非法文本回退）、
/// 时 / 分 / 秒三列下拉面板（统一经 <see cref="OverlayManager"/> 显示）、清空与「此刻 / 确定」快捷操作。
/// 纯键盘可完成输入：Tab 聚焦输入框 → 输入时间 → Enter 提交；或按 Down 打开面板用方向键选择。
/// </para>
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(Border))]
[TemplatePart(Name = PartTextBox, Type = typeof(TextBox))]
[TemplatePart(Name = PartClear, Type = typeof(Button))]
public class ElTimePicker : Control, IElFormControl
{
    /// <summary>模板根元素部件名。</summary>
    public const string PartRoot = "PART_Root";

    /// <summary>时间输入框部件名。</summary>
    public const string PartTextBox = "PART_TextBox";

    /// <summary>清除按钮部件名。</summary>
    public const string PartClear = "PART_Clear";

    private static readonly DependencyPropertyKey DisplayTextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(DisplayText),
        typeof(string),
        typeof(ElTimePicker),
        new FrameworkPropertyMetadata(string.Empty));

    private static readonly DependencyPropertyKey HasSelectionPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasSelection),
        typeof(bool),
        typeof(ElTimePicker),
        new FrameworkPropertyMetadata(false));

    private Border? _root;
    private TextBox? _textBox;
    private Button? _clearButton;
    private OverlayHandle? _handle;
    private Border? _surface;
    private ListBox? _hourList;
    private ListBox? _minuteList;
    private ListBox? _secondList;
    private bool _syncingColumns;
    private bool _suppressDropDownChange;
    private bool _initialCaptured;
    private TimeSpan? _initialValue;

    static ElTimePicker()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElTimePicker), new FrameworkPropertyMetadata(typeof(ElTimePicker)));
    }

    /// <summary>初始化时间选择器并监听加载 / 卸载事件。</summary>
    public ElTimePicker()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>选中时间（双向绑定默认开启），默认 null。</summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(TimeSpan?),
        typeof(ElTimePicker),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValueChanged));

    /// <summary>时间显示 / 解析格式，默认 <c>HH:mm:ss</c>。</summary>
    public static readonly DependencyProperty FormatProperty = DependencyProperty.Register(
        nameof(Format),
        typeof(string),
        typeof(ElTimePicker),
        new FrameworkPropertyMetadata(ElTimeEngine.DefaultFormat, OnFormatChanged));

    /// <summary>占位提示文本，默认 null。</summary>
    public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.Register(
        nameof(Placeholder),
        typeof(string),
        typeof(ElTimePicker),
        new FrameworkPropertyMetadata(null));

    /// <summary>是否允许手工输入，默认 true；false 时输入框只读、只能通过面板选择。</summary>
    public static readonly DependencyProperty EditableProperty = DependencyProperty.Register(
        nameof(Editable),
        typeof(bool),
        typeof(ElTimePicker),
        new FrameworkPropertyMetadata(true));

    /// <summary>是否可清空，默认 false。</summary>
    public static readonly DependencyProperty ClearableProperty = DependencyProperty.Register(
        nameof(Clearable),
        typeof(bool),
        typeof(ElTimePicker),
        new FrameworkPropertyMetadata(false));

    /// <summary>下拉面板是否打开（双向绑定默认开启），默认 false。</summary>
    public static readonly DependencyProperty IsDropDownOpenProperty = DependencyProperty.Register(
        nameof(IsDropDownOpen),
        typeof(bool),
        typeof(ElTimePicker),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnDropDownOpenChanged));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElTimePicker));

    /// <summary>当前显示文本（只读），未选中时为空字符串。</summary>
    public static readonly DependencyProperty DisplayTextProperty = DisplayTextPropertyKey.DependencyProperty;

    /// <summary>当前是否存在选中值（只读）。</summary>
    public static readonly DependencyProperty HasSelectionProperty = HasSelectionPropertyKey.DependencyProperty;

    /// <summary>选中时间，默认 null。</summary>
    public TimeSpan? Value
    {
        get => (TimeSpan?)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>时间显示 / 解析格式，默认 <c>HH:mm:ss</c>。</summary>
    public string Format
    {
        get => (string?)GetValue(FormatProperty) ?? ElTimeEngine.DefaultFormat;
        set => SetValue(FormatProperty, value);
    }

    /// <summary>占位提示文本，默认 null。</summary>
    public string? Placeholder
    {
        get => (string?)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    /// <summary>是否允许手工输入，默认 true。</summary>
    public bool Editable
    {
        get => (bool)GetValue(EditableProperty);
        set => SetValue(EditableProperty, value);
    }

    /// <summary>是否可清空，默认 false。</summary>
    public bool Clearable
    {
        get => (bool)GetValue(ClearableProperty);
        set => SetValue(ClearableProperty, value);
    }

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

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_root is not null)
        {
            _root.PreviewMouseLeftButtonDown -= OnRootPreviewMouseLeftButtonDown;
        }

        if (_textBox is not null)
        {
            _textBox.PreviewMouseLeftButtonDown -= OnTextBoxPreviewMouseLeftButtonDown;
            _textBox.LostKeyboardFocus -= OnTextBoxLostKeyboardFocus;
        }

        if (_clearButton is not null)
        {
            _clearButton.Click -= OnClearClick;
        }

        base.OnApplyTemplate();

        _root = GetTemplateChild(PartRoot) as Border;
        _textBox = GetTemplateChild(PartTextBox) as TextBox;
        _clearButton = GetTemplateChild(PartClear) as Button;

        if (_root is not null)
        {
            _root.PreviewMouseLeftButtonDown += OnRootPreviewMouseLeftButtonDown;
        }

        if (_textBox is not null)
        {
            _textBox.PreviewMouseLeftButtonDown += OnTextBoxPreviewMouseLeftButtonDown;
            _textBox.LostKeyboardFocus += OnTextBoxLostKeyboardFocus;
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
                if (!IsDropDownOpen)
                {
                    IsDropDownOpen = true;
                    e.Handled = true;
                }

                break;
            case Key.Enter:
                if (Editable)
                {
                    CommitText();
                    if (IsDropDownOpen)
                    {
                        IsDropDownOpen = false;
                    }
                }
                else if (!IsDropDownOpen)
                {
                    IsDropDownOpen = true;
                }

                e.Handled = true;
                break;
            case Key.Escape:
                if (IsDropDownOpen)
                {
                    IsDropDownOpen = false;
                    e.Handled = true;
                }
                else if (Editable)
                {
                    RestoreText();
                    e.Handled = true;
                }

                break;
            case Key.Space:
                if (!Editable && !IsDropDownOpen)
                {
                    IsDropDownOpen = true;
                    e.Handled = true;
                }

                break;
        }
    }

    /// <inheritdoc />
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        if (!IsKeyboardFocusWithin && !IsDropDownOpen)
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

    /// <summary>清除选中时间并触发校验变化。</summary>
    public void ClearSelection()
    {
        SetCurrentValue(ValueProperty, null);
        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
        FocusInput();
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
        var picker = (ElTimePicker)d;
        picker.UpdateSelectionVisuals();
        picker.SyncColumns();
        picker.ValueChanged?.Invoke(picker, EventArgs.Empty);
    }

    private static void OnFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElTimePicker)d).UpdateSelectionVisuals();

    private static void OnDropDownOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (ElTimePicker)d;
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
        var value = Value;
        var text = value is null ? string.Empty : ElTimeEngine.Format(value.Value, Format);
        if (!string.Equals(DisplayText, text, StringComparison.Ordinal))
        {
            SetValue(DisplayTextPropertyKey, text);
        }

        var has = value is not null;
        if (!Equals(HasSelection, has))
        {
            SetValue(HasSelectionPropertyKey, has);
        }

        if (_textBox is not null && !string.Equals(_textBox.Text, text, StringComparison.Ordinal))
        {
            _textBox.Text = text;
        }
    }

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
            if (Value is not null)
            {
                SetCurrentValue(ValueProperty, null);
                ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
            }

            return;
        }

        if (ElTimeEngine.TryParse(raw, out var parsed))
        {
            if (Value != parsed)
            {
                SetCurrentValue(ValueProperty, parsed);
                ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
            }
            else
            {
                UpdateSelectionVisuals();
            }
        }
        else
        {
            RestoreText();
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

        _surface = ElDropDown.CreateSurface(this, "ElTimePickerDropdownSurface");
        var root = new StackPanel();
        var columns = new StackPanel { Orientation = Orientation.Horizontal };
        _hourList = CreateColumn(Enumerable.Range(0, 24));
        _minuteList = CreateColumn(Enumerable.Range(0, 60));
        _secondList = CreateColumn(Enumerable.Range(0, 60));
        columns.Children.Add(_hourList);
        columns.Children.Add(_minuteList);
        columns.Children.Add(_secondList);
        root.Children.Add(columns);

        var footer = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        if (TryFindResource("ElTimePickerFooterButtonStyle") is Style footerButtonStyle)
        {
            var nowButton = new Button { Content = "此刻", Style = footerButtonStyle };
            nowButton.Click += OnNowClick;
            var confirmButton = new Button { Content = "确定", Style = footerButtonStyle, Margin = new Thickness(6, 0, 0, 0) };
            confirmButton.Click += OnConfirmClick;
            footer.Children.Add(nowButton);
            footer.Children.Add(confirmButton);
        }

        footer.SetResourceReference(FrameworkElement.MarginProperty, "ElTimePickerFooterPadding");
        root.Children.Add(footer);

        _surface.Child = root;
        _surface.Loaded += OnSurfaceLoaded;
        SyncColumns();

        var offset = ElDropDown.ReadDouble(this, "ElTimePickerDropdownOffset", 4d);
        _handle = ElDropDown.Show(this, _surface, offset);
        _handle.Closed += OnOverlayClosed;

        if (_surface.IsLoaded)
        {
            FocusDropDown();
        }
    }

    private ListBox CreateColumn(IEnumerable<int> values)
    {
        var listBox = new ListBox();
        if (TryFindResource("ElTimePickerColumnStyle") is Style columnStyle)
        {
            listBox.Style = columnStyle;
        }

        if (TryFindResource("ElTimePickerItemStyle") is Style itemStyle)
        {
            listBox.ItemContainerStyle = itemStyle;
        }

        if (TryFindResource("ElTimePickerItemTemplate") is DataTemplate template)
        {
            listBox.ItemTemplate = template;
        }

        listBox.ItemsSource = values.Select(v => new ElSelectOption
        {
            Label = v.ToString("00"),
            Value = v,
        }).ToList();
        listBox.SelectionChanged += OnColumnSelectionChanged;
        listBox.PreviewKeyDown += OnColumnPreviewKeyDown;
        return listBox;
    }

    private void OnSurfaceLoaded(object sender, RoutedEventArgs e) => FocusDropDown();

    private void FocusDropDown() => _hourList?.Focus();

    private void OnColumnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.Enter)
        {
            IsDropDownOpen = false;
            e.Handled = true;
        }
        else if (e.Key is Key.Escape)
        {
            IsDropDownOpen = false;
            e.Handled = true;
        }
    }

    private void OnColumnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_syncingColumns)
        {
            return;
        }

        UpdateColumnFlags();
        var time = new TimeSpan(
            ReadColumn(_hourList),
            ReadColumn(_minuteList),
            ReadColumn(_secondList));
        if (Value != time)
        {
            SetCurrentValue(ValueProperty, time);
            ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
        }
    }

    private static int ReadColumn(ListBox? listBox) =>
        listBox?.SelectedItem is ElSelectOption { Value: int value } ? value : 0;

    private void SyncColumns()
    {
        if (_hourList is null || _minuteList is null || _secondList is null)
        {
            return;
        }

        var time = Value ?? TimeSpan.Zero;
        _syncingColumns = true;
        try
        {
            SelectColumn(_hourList, time.Hours);
            SelectColumn(_minuteList, time.Minutes);
            SelectColumn(_secondList, time.Seconds);
        }
        finally
        {
            _syncingColumns = false;
        }
    }

    private static void SelectColumn(ListBox listBox, int value)
    {
        if (listBox.ItemsSource is not IEnumerable<ElSelectOption> options)
        {
            return;
        }

        ElSelectOption? target = null;
        foreach (var option in options)
        {
            var selected = Equals(option.Value, value);
            option.IsSelected = selected;
            if (selected)
            {
                target = option;
            }
        }

        if (target is null)
        {
            return;
        }

        listBox.SelectedItem = target;
        listBox.ScrollIntoView(target);
    }

    private void UpdateColumnFlags()
    {
        foreach (var listBox in new[] { _hourList, _minuteList, _secondList })
        {
            if (listBox?.ItemsSource is not IEnumerable<ElSelectOption> options)
            {
                continue;
            }

            var selected = listBox.SelectedItem;
            foreach (var option in options)
            {
                option.IsSelected = ReferenceEquals(option, selected);
            }
        }
    }

    private void OnNowClick(object sender, RoutedEventArgs e)
    {
        var now = ElClock.Now;
        SetCurrentValue(ValueProperty, new TimeSpan(now.Hour, now.Minute, now.Second));
        SyncColumns();
        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
    }

    private void OnConfirmClick(object sender, RoutedEventArgs e) => IsDropDownOpen = false;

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
        foreach (var listBox in new[] { _hourList, _minuteList, _secondList })
        {
            if (listBox is not null)
            {
                listBox.SelectionChanged -= OnColumnSelectionChanged;
                listBox.PreviewKeyDown -= OnColumnPreviewKeyDown;
            }
        }

        if (_surface is not null)
        {
            _surface.Loaded -= OnSurfaceLoaded;
        }

        _hourList = null;
        _minuteList = null;
        _secondList = null;
        _surface = null;
        FocusInput();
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
}
