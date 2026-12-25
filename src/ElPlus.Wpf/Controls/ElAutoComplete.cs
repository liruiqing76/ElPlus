using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace ElPlus;

/// <summary>
/// Element Plus 风格自动补全输入框。用法：
/// <c>&lt;el:ElAutoComplete Text="{Binding Keyword}" Suggestions="{Binding Cities}" /&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>el-autocomplete</c>：支持静态 <see cref="Suggestions"/>（按输入过滤）或异步
/// <see cref="FetchSuggestions"/>（带版本号防乱序）、<see cref="TriggerOnFocus"/>、清空、
/// 键盘 Up / Down / Enter / Esc；下拉面板统一经 <see cref="OverlayManager"/> 显示并基于虚拟化列表。
/// </para>
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(Border))]
[TemplatePart(Name = PartTextBox, Type = typeof(TextBox))]
[TemplatePart(Name = PartClear, Type = typeof(Button))]
public class ElAutoComplete : Control, IElFormControl
{
    /// <summary>模板根元素部件名。</summary>
    public const string PartRoot = "PART_Root";

    /// <summary>文本输入框部件名。</summary>
    public const string PartTextBox = "PART_TextBox";

    /// <summary>清除按钮部件名。</summary>
    public const string PartClear = "PART_Clear";

    private static readonly DependencyPropertyKey HasTextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasText),
        typeof(bool),
        typeof(ElAutoComplete),
        new FrameworkPropertyMetadata(false));

    private Border? _root;
    private TextBox? _textBox;
    private Button? _clearButton;
    private OverlayHandle? _handle;
    private Border? _surface;
    private ListBox? _listBox;
    private List<ElSelectOption> _entries = new();
    private int _fetchVersion;
    private bool _syncingText;
    private bool _suppressFocusFetch;
    private bool _suppressDropDownChange;
    private bool _initialCaptured;
    private string? _initialText;
    private DispatcherTimer? _debounceTimer;
    private string _pendingQuery = string.Empty;

    static ElAutoComplete()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElAutoComplete), new FrameworkPropertyMetadata(typeof(ElAutoComplete)));
    }

    /// <summary>初始化自动补全输入框并监听加载 / 卸载事件。</summary>
    public ElAutoComplete()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>异步建议获取器：接收当前输入文本，返回建议项集合；设置后优先于 <see cref="Suggestions"/>。</summary>
    public Func<string, Task<IEnumerable?>>? FetchSuggestions { get; set; }

    /// <summary>输入文本（双向绑定默认开启），默认空字符串。</summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text),
        typeof(string),
        typeof(ElAutoComplete),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnTextChanged));

    /// <summary>静态建议集合；未设置 <see cref="FetchSuggestions"/> 时按输入文本忽略大小写过滤；下拉打开期间变更会立即刷新列表。</summary>
    public static readonly DependencyProperty SuggestionsProperty = DependencyProperty.Register(
        nameof(Suggestions),
        typeof(IEnumerable),
        typeof(ElAutoComplete),
        new FrameworkPropertyMetadata(null, OnSuggestionOptionChanged));

    /// <summary>建议项的显示文本属性路径（如 <c>Name</c>）；为空时使用项自身的 <c>ToString()</c>；下拉打开期间变更会立即刷新列表。</summary>
    public static readonly DependencyProperty DisplayMemberPathProperty = DependencyProperty.Register(
        nameof(DisplayMemberPath),
        typeof(string),
        typeof(ElAutoComplete),
        new FrameworkPropertyMetadata(null, OnSuggestionOptionChanged));

    /// <summary>选中建议项后的原始对象（双向绑定默认开启），默认 null。</summary>
    public static readonly DependencyProperty SelectedItemProperty = DependencyProperty.Register(
        nameof(SelectedItem),
        typeof(object),
        typeof(ElAutoComplete),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    /// <summary>获得焦点时是否自动展示建议，默认 true。</summary>
    public static readonly DependencyProperty TriggerOnFocusProperty = DependencyProperty.Register(
        nameof(TriggerOnFocus),
        typeof(bool),
        typeof(ElAutoComplete),
        new FrameworkPropertyMetadata(true));

    /// <summary>是否可清空，默认 false。</summary>
    public static readonly DependencyProperty ClearableProperty = DependencyProperty.Register(
        nameof(Clearable),
        typeof(bool),
        typeof(ElAutoComplete),
        new FrameworkPropertyMetadata(false));

    /// <summary>占位提示文本，默认 null。</summary>
    public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.Register(
        nameof(Placeholder),
        typeof(string),
        typeof(ElAutoComplete),
        new FrameworkPropertyMetadata(null));

    /// <summary>下拉面板是否打开（双向绑定默认开启），默认 false。</summary>
    public static readonly DependencyProperty IsDropDownOpenProperty = DependencyProperty.Register(
        nameof(IsDropDownOpen),
        typeof(bool),
        typeof(ElAutoComplete),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnDropDownOpenChanged));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElAutoComplete));

    /// <summary>输入防抖延迟（毫秒），默认 0（立即触发）；大于 0 时延后触发建议获取。</summary>
    public static readonly DependencyProperty DebounceProperty = DependencyProperty.Register(
        nameof(Debounce),
        typeof(int),
        typeof(ElAutoComplete),
        new FrameworkPropertyMetadata(0));

    /// <summary>下拉面板首选方位，默认 <see cref="OverlayPlacement.BottomStart"/>。</summary>
    public static readonly DependencyProperty PlacementProperty = DependencyProperty.Register(
        nameof(Placement),
        typeof(OverlayPlacement),
        typeof(ElAutoComplete),
        new FrameworkPropertyMetadata(OverlayPlacement.BottomStart));

    /// <summary>从建议项对象中取值的属性路径（用于 <see cref="SelectedItem"/>）；默认 null 表示使用对象本身。</summary>
    public static readonly DependencyProperty ValueKeyProperty = DependencyProperty.Register(
        nameof(ValueKey),
        typeof(string),
        typeof(ElAutoComplete),
        new FrameworkPropertyMetadata(null));

    /// <summary>下拉打开时是否默认高亮第一项，默认 false。</summary>
    public static readonly DependencyProperty HighlightFirstItemProperty = DependencyProperty.Register(
        nameof(HighlightFirstItem),
        typeof(bool),
        typeof(ElAutoComplete),
        new FrameworkPropertyMetadata(false, OnHighlightFirstItemChanged));

    /// <summary>回车且没有匹配建议时，是否把输入文本作为选中值，默认 false。</summary>
    public static readonly DependencyProperty SelectWhenUnmatchedProperty = DependencyProperty.Register(
        nameof(SelectWhenUnmatched),
        typeof(bool),
        typeof(ElAutoComplete),
        new FrameworkPropertyMetadata(false));

    /// <summary>下拉面板宽度是否与输入框一致，默认 false。</summary>
    public static readonly DependencyProperty FitInputWidthProperty = DependencyProperty.Register(
        nameof(FitInputWidth),
        typeof(bool),
        typeof(ElAutoComplete),
        new FrameworkPropertyMetadata(false));

    /// <summary>自定义建议项模板（数据上下文为 <see cref="ElSelectOption"/>，原始项在 <c>Value</c>），默认 null。</summary>
    public static readonly DependencyProperty SuggestionTemplateProperty = DependencyProperty.Register(
        nameof(SuggestionTemplate),
        typeof(DataTemplate),
        typeof(ElAutoComplete),
        new FrameworkPropertyMetadata(null, OnSuggestionTemplateChanged));

    /// <summary>当前输入是否非空（只读）。</summary>
    public static readonly DependencyProperty HasTextProperty = HasTextPropertyKey.DependencyProperty;

    /// <summary>输入文本，默认空字符串。</summary>
    public string Text
    {
        get => (string?)GetValue(TextProperty) ?? string.Empty;
        set => SetValue(TextProperty, value ?? string.Empty);
    }

    /// <summary>静态建议集合，默认 null。</summary>
    public IEnumerable? Suggestions
    {
        get => (IEnumerable?)GetValue(SuggestionsProperty);
        set => SetValue(SuggestionsProperty, value);
    }

    /// <summary>建议项显示文本属性路径，默认 null。</summary>
    public string? DisplayMemberPath
    {
        get => (string?)GetValue(DisplayMemberPathProperty);
        set => SetValue(DisplayMemberPathProperty, value);
    }

    /// <summary>选中建议项的原始对象，默认 null。</summary>
    public object? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    /// <summary>获得焦点时是否自动展示建议，默认 true。</summary>
    public bool TriggerOnFocus
    {
        get => (bool)GetValue(TriggerOnFocusProperty);
        set => SetValue(TriggerOnFocusProperty, value);
    }

    /// <summary>是否可清空，默认 false。</summary>
    public bool Clearable
    {
        get => (bool)GetValue(ClearableProperty);
        set => SetValue(ClearableProperty, value);
    }

    /// <summary>占位提示文本，默认 null。</summary>
    public string? Placeholder
    {
        get => (string?)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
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

    /// <summary>当前输入是否非空（只读）。</summary>
    public bool HasText => (bool)GetValue(HasTextProperty);

    /// <summary>输入防抖延迟（毫秒），默认 0。</summary>
    public int Debounce
    {
        get => (int)GetValue(DebounceProperty);
        set => SetValue(DebounceProperty, value);
    }

    /// <summary>下拉面板首选方位，默认 <see cref="OverlayPlacement.BottomStart"/>。</summary>
    public OverlayPlacement Placement
    {
        get => (OverlayPlacement)GetValue(PlacementProperty);
        set => SetValue(PlacementProperty, value);
    }

    /// <summary>从建议项对象中取值的属性路径，默认 null。</summary>
    public string? ValueKey
    {
        get => (string?)GetValue(ValueKeyProperty);
        set => SetValue(ValueKeyProperty, value);
    }

    /// <summary>下拉打开时是否默认高亮第一项，默认 false。</summary>
    public bool HighlightFirstItem
    {
        get => (bool)GetValue(HighlightFirstItemProperty);
        set => SetValue(HighlightFirstItemProperty, value);
    }

    /// <summary>回车且没有匹配建议时，是否把输入文本作为选中值，默认 false。</summary>
    public bool SelectWhenUnmatched
    {
        get => (bool)GetValue(SelectWhenUnmatchedProperty);
        set => SetValue(SelectWhenUnmatchedProperty, value);
    }

    /// <summary>下拉面板宽度是否与输入框一致，默认 false。</summary>
    public bool FitInputWidth
    {
        get => (bool)GetValue(FitInputWidthProperty);
        set => SetValue(FitInputWidthProperty, value);
    }

    /// <summary>自定义建议项模板，默认 null。</summary>
    public DataTemplate? SuggestionTemplate
    {
        get => (DataTemplate?)GetValue(SuggestionTemplateProperty);
        set => SetValue(SuggestionTemplateProperty, value);
    }

    /// <summary>输入文本发生变化时触发。</summary>
    public event EventHandler? ValueChanged;

    /// <summary>用户选中某个建议项时触发。</summary>
    public event EventHandler? SuggestionSelected;

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_root is not null)
        {
            _root.PreviewMouseLeftButtonDown -= OnRootPreviewMouseLeftButtonDown;
        }

        if (_textBox is not null)
        {
            _textBox.TextChanged -= OnTextBoxTextChanged;
            _textBox.GotKeyboardFocus -= OnTextBoxGotKeyboardFocus;
            _textBox.PreviewMouseLeftButtonDown -= OnTextBoxPreviewMouseLeftButtonDown;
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
            _textBox.TextChanged += OnTextBoxTextChanged;
            _textBox.GotKeyboardFocus += OnTextBoxGotKeyboardFocus;
            _textBox.PreviewMouseLeftButtonDown += OnTextBoxPreviewMouseLeftButtonDown;
            SyncTextBox();
        }

        if (_clearButton is not null)
        {
            _clearButton.Click += OnClearClick;
        }

        UpdateVisuals();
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
                    _ = FetchAndShowAsync(Text);
                    e.Handled = true;
                }
                else if (_listBox is not null)
                {
                    _listBox.Focus();
                    MoveHighlight(1);
                    e.Handled = true;
                }

                break;
            case Key.Enter:
                if (IsDropDownOpen)
                {
                    if (_listBox?.SelectedItem is ElSelectOption)
                    {
                        PickHighlighted();
                    }
                    else if (SelectWhenUnmatched)
                    {
                        SelectUnmatchedText();
                    }

                    e.Handled = true;
                }
                else if (SelectWhenUnmatched)
                {
                    SelectUnmatchedText();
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
    object? IElFormControl.GetFormValue() => Text;

    /// <inheritdoc />
    void IElFormControl.ResetFormValue()
    {
        if (!_initialCaptured)
        {
            _initialText = Text;
            _initialCaptured = true;
        }

        Text = _initialText ?? string.Empty;
    }

    /// <summary>清除输入文本与选中项，并触发校验变化。</summary>
    public void Clear()
    {
        InvalidatePendingFetch();
        SetCurrentValue(SelectedItemProperty, null);
        SetTextInternal(string.Empty);
        if (IsDropDownOpen)
        {
            IsDropDownOpen = false;
        }

        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
        if (IsLoaded && _textBox is not null)
        {
            _suppressFocusFetch = true;
            try
            {
                _textBox.Focus();
            }
            finally
            {
                _suppressFocusFetch = false;
            }
        }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (!_initialCaptured)
        {
            _initialText = Text;
            _initialCaptured = true;
        }

        UpdateVisuals();
        SyncTextBox();
        if (IsDropDownOpen && _handle is null)
        {
            OpenDropDownInternal();
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        InvalidatePendingFetch();
        if (IsDropDownOpen)
        {
            _suppressDropDownChange = true;
            SetCurrentValue(IsDropDownOpenProperty, false);
            _suppressDropDownChange = false;
        }

        CloseDropDownInternal();
    }

    private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (ElAutoComplete)d;
        control.UpdateVisuals();
        control.SyncTextBox();
        control.ValueChanged?.Invoke(control, EventArgs.Empty);
    }

    private static void OnSuggestionOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElAutoComplete)d).RefreshSuggestionsIfOpen();

    private static void OnHighlightFirstItemChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (ElAutoComplete)d;
        if (control._listBox is not null)
        {
            control.BindEntries();
        }
    }

    private static void OnSuggestionTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElAutoComplete)d).ApplySuggestionTemplate();

    private static void OnDropDownOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (ElAutoComplete)d;
        if (control._suppressDropDownChange)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            control.OpenDropDownInternal();
        }
        else
        {
            control.CloseDropDownInternal();
        }
    }

    private void UpdateVisuals()
    {
        var has = !string.IsNullOrEmpty(Text);
        if (!Equals(HasText, has))
        {
            SetValue(HasTextPropertyKey, has);
        }
    }

    private void SyncTextBox()
    {
        if (_textBox is null)
        {
            return;
        }

        _syncingText = true;
        try
        {
            if (!string.Equals(_textBox.Text, Text, StringComparison.Ordinal))
            {
                _textBox.Text = Text;
            }
        }
        finally
        {
            _syncingText = false;
        }
    }

    private void SetTextInternal(string text)
    {
        _syncingText = true;
        try
        {
            if (_textBox is not null && !string.Equals(_textBox.Text, text, StringComparison.Ordinal))
            {
                _textBox.Text = text;
            }

            SetCurrentValue(TextProperty, text);
        }
        finally
        {
            _syncingText = false;
        }
    }

    private void OnTextBoxTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_syncingText || _textBox is null)
        {
            return;
        }

        var text = _textBox.Text;
        SetCurrentValue(TextProperty, text);
        if (string.IsNullOrEmpty(text))
        {
            InvalidatePendingFetch();
            if (IsDropDownOpen)
            {
                IsDropDownOpen = false;
            }

            return;
        }

        ScheduleFetch(text);
    }

    private void ScheduleFetch(string query)
    {
        StopDebounceTimer();
        _fetchVersion++;
        if (Debounce <= 0)
        {
            _ = FetchAndShowAsync(query);
            return;
        }

        _pendingQuery = query;
        if (_debounceTimer is null)
        {
            _debounceTimer = new DispatcherTimer();
            _debounceTimer.Tick += OnDebounceTick;
        }

        _debounceTimer.Stop();
        _debounceTimer.Interval = TimeSpan.FromMilliseconds(Debounce);
        _debounceTimer.Start();
    }

    private void StopDebounceTimer()
    {
        _debounceTimer?.Stop();
        _pendingQuery = string.Empty;
    }

    private void InvalidatePendingFetch()
    {
        _fetchVersion++;
        StopDebounceTimer();
    }

    private void OnDebounceTick(object? sender, EventArgs e)
    {
        _debounceTimer?.Stop();
        _ = FetchAndShowAsync(_pendingQuery);
    }

    private void OnTextBoxGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (!_suppressFocusFetch && TriggerOnFocus && !IsDropDownOpen)
        {
            ScheduleFetch(Text);
        }
    }

    private void OnTextBoxPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (!_suppressFocusFetch && IsEnabled && TriggerOnFocus && !IsDropDownOpen)
        {
            ScheduleFetch(Text);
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

        if (_textBox is not null && !IsKeyboardFocusWithin)
        {
            _textBox.Focus();
        }
    }

    private void OnClearClick(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        Clear();
    }

    private async Task FetchAndShowAsync(string query)
    {
        var version = ++_fetchVersion;
        var results = new List<ElSelectOption>();
        try
        {
            if (FetchSuggestions is not null)
            {
                var fetched = await FetchSuggestions(query).ConfigureAwait(true);
                if (version != _fetchVersion)
                {
                    return;
                }

                if (fetched is not null)
                {
                    foreach (var item in fetched)
                    {
                        results.Add(CreateEntry(item));
                    }
                }
            }
            else if (Suggestions is not null)
            {
                foreach (var item in Suggestions)
                {
                    var entry = CreateEntry(item);
                    if (string.IsNullOrEmpty(query) || (entry.Label ?? string.Empty).Contains(query, StringComparison.OrdinalIgnoreCase))
                    {
                        results.Add(entry);
                    }
                }
            }
        }
        catch (Exception)
        {
            return;
        }

        if (version != _fetchVersion)
        {
            return;
        }

        _entries = results;
        if (results.Count == 0)
        {
            if (IsDropDownOpen)
            {
                IsDropDownOpen = false;
            }

            return;
        }

        if (_listBox is not null)
        {
            BindEntries();
            return;
        }

        if (IsDropDownOpen)
        {
            OpenDropDownInternal();
        }
        else
        {
            IsDropDownOpen = true;
        }
    }

    private ElSelectOption CreateEntry(object? item)
    {
        string label;
        if (item is null)
        {
            label = string.Empty;
        }
        else if (string.IsNullOrWhiteSpace(DisplayMemberPath))
        {
            label = item.ToString() ?? string.Empty;
        }
        else
        {
            var resolved = ElFormValueHelper.ResolvePath(item, DisplayMemberPath);
            label = ReferenceEquals(resolved, ElFormValueHelper.NotFound)
                ? item.ToString() ?? string.Empty
                : resolved?.ToString() ?? string.Empty;
        }

        return new ElSelectOption { Label = label, Value = item };
    }

    private void OpenDropDownInternal()
    {
        if (_handle is not null || !IsLoaded)
        {
            return;
        }

        _surface = ElDropDown.CreateSurface(this, "ElAutoCompleteDropdownSurface");
        _listBox = ElDropDown.CreateListBox(this, "ElAutoCompletePanel");
        if (TryFindResource("ElAutoCompleteOptionItemStyle") is Style itemStyle)
        {
            _listBox.ItemContainerStyle = itemStyle;
        }

        ApplySuggestionTemplate();

        _listBox.PreviewKeyDown += OnListPreviewKeyDown;
        _listBox.PreviewMouseLeftButtonUp += OnListMouseLeftButtonUp;
        _surface.Child = _listBox;
        _surface.Loaded += OnSurfaceLoaded;

        BindEntries();

        var offset = ElDropDown.ReadDouble(this, "ElAutoCompleteDropdownOffset", 4d);
        var options = new OverlayOptions
        {
            Placement = Placement,
            Offset = offset,
            Flip = true,
            DismissOnClickOutside = true,
            DismissOnEscape = true,
            MatchTargetWidth = FitInputWidth,
        };
        _handle = OverlayManager.Show(this, _surface, options);
        _handle.Closed += OnOverlayClosed;

        if (_surface.IsLoaded)
        {
            _listBox.Focus();
        }
    }

    private void ApplySuggestionTemplate()
    {
        if (_listBox is null)
        {
            return;
        }

        var template = SuggestionTemplate ?? TryFindResource("ElAutoCompleteOptionTemplate") as DataTemplate;
        if (template is not null)
        {
            _listBox.ItemTemplate = template;
        }
    }

    private void RefreshSuggestionsIfOpen()
    {
        if (!IsDropDownOpen && _handle is null)
        {
            return;
        }

        StopDebounceTimer();
        _ = FetchAndShowAsync(Text);
    }

    private void BindEntries()
    {
        if (_listBox is null)
        {
            return;
        }

        _listBox.ItemsSource = _entries;
        var selected = HighlightFirstItem ? _entries.FirstOrDefault() : null;
        _listBox.SelectedItem = selected;
        if (selected is not null)
        {
            _listBox.ScrollIntoView(selected);
        }
    }

    private void CloseDropDownInternal()
    {
        InvalidatePendingFetch();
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
        InvalidatePendingFetch();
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
        _entries = new List<ElSelectOption>();
    }

    private void OnSurfaceLoaded(object sender, RoutedEventArgs e) => _listBox?.Focus();

    private void OnListPreviewKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Enter:
            case Key.Space:
                PickHighlighted();
                e.Handled = true;
                break;
            case Key.Escape:
                IsDropDownOpen = false;
                e.Handled = true;
                break;
            case Key.Up:
                MoveHighlight(-1);
                e.Handled = true;
                break;
            case Key.Down:
                MoveHighlight(1);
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

    private void PickHighlighted()
    {
        if (_listBox?.SelectedItem is ElSelectOption option)
        {
            Pick(option);
        }
    }

    private void SelectUnmatchedText()
    {
        InvalidatePendingFetch();
        SetCurrentValue(SelectedItemProperty, Text);
        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
        SuggestionSelected?.Invoke(this, EventArgs.Empty);
    }

    private object? ResolveSelectedValue(object? item)
    {
        if (item is null || string.IsNullOrWhiteSpace(ValueKey))
        {
            return item;
        }

        var resolved = ElFormValueHelper.ResolvePath(item, ValueKey);
        return ReferenceEquals(resolved, ElFormValueHelper.NotFound) ? item : resolved;
    }

    private void Pick(ElSelectOption option)
    {
        InvalidatePendingFetch();
        SetCurrentValue(SelectedItemProperty, ResolveSelectedValue(option.Value));
        SetTextInternal(option.Label ?? string.Empty);
        IsDropDownOpen = false;
        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
        SuggestionSelected?.Invoke(this, EventArgs.Empty);
        if (IsLoaded && _textBox is not null)
        {
            // 选完建议后把焦点还给输入框，但不应再次因获得焦点而弹出面板
            _suppressFocusFetch = true;
            try
            {
                _textBox.Focus();
            }
            finally
            {
                _suppressFocusFetch = false;
            }
        }
    }

    private void OnListMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        var node = e.OriginalSource as DependencyObject;
        while (node is not null && node is not ListBoxItem)
        {
            node = VisualTreeHelper.GetParent(node);
        }

        if (node is ListBoxItem { DataContext: ElSelectOption option })
        {
            Pick(option);
            e.Handled = true;
        }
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
