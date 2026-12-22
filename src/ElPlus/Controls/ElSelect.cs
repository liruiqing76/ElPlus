using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// Element Plus 风格选择器。用法：
/// <c>&lt;el:ElSelect SelectedValue="{Binding City}"&gt;&lt;el:ElSelectOption Label="北京" Value="bj" /&gt;&lt;/el:ElSelect&gt;</c>，
/// 或使用 <c>ItemsSource</c> + <c>DisplayMemberPath</c> / <c>ValueMemberPath</c>。
/// <para>
/// 对应 Element Plus 的 <c>v-model</c>（单选 <see cref="SelectedValue"/> / 多选 <see cref="SelectedValues"/>）、
/// <c>multiple</c>、<c>filterable</c>、<c>remote</c> + <c>remote-method</c>、分组（选项 <c>Group</c>）、
/// <c>clearable</c>、<c>disabled</c>、自定义选项模板 <see cref="OptionTemplate"/>。
/// 下拉面板统一经 <see cref="OverlayManager"/> 显示：宽度匹配目标、自动上下翻转、点击外部 / Esc 关闭、
/// 键盘 Up / Down / Enter / Esc 操作，关闭后焦点回到选择器。
/// </para>
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(Border))]
[TemplatePart(Name = PartFilter, Type = typeof(TextBox))]
[TemplatePart(Name = PartClear, Type = typeof(Button))]
public class ElSelect : Control, IElFormControl
{
    /// <summary>模板根元素部件名。</summary>
    public const string PartRoot = "PART_Root";

    /// <summary>可搜索模式的筛选文本框部件名。</summary>
    public const string PartFilter = "PART_Filter";

    /// <summary>清除按钮部件名。</summary>
    public const string PartClear = "PART_Clear";

    private static readonly DependencyPropertyKey DisplayTextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(DisplayText),
        typeof(string),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(string.Empty));

    private static readonly DependencyPropertyKey SelectedLabelsPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(SelectedLabels),
        typeof(IReadOnlyList<string>),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(Array.Empty<string>()));

    private static readonly DependencyPropertyKey HasSelectionPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasSelection),
        typeof(bool),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(false));

    private static readonly DependencyPropertyKey HasFilterTextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasFilterText),
        typeof(bool),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(false));

    private readonly List<ElSelectOption> _entries = new();
    private readonly List<ElSelectOption> _allOptions = new();
    private Border? _root;
    private TextBox? _filterBox;
    private Button? _clearButton;
    private OverlayHandle? _handle;
    private ListBox? _listBox;
    private Border? _dropdown;
    private IList<object?>? _remoteItems;
    private int _remoteVersion;
    private bool _suppressDropDownChange;
    private bool _syncingFilterText;
    private bool _initialCaptured;
    private object? _initialValue;
    private IList? _initialValues;

    static ElSelect()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElSelect), new FrameworkPropertyMetadata(typeof(ElSelect)));
    }

    /// <summary>初始化选择器并监听加载 / 卸载事件。</summary>
    public ElSelect()
    {
        Options.CollectionChanged += OnOptionsChanged;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>直接写在 XAML 中的选项集合；与 <see cref="ItemsSource"/> 同时设置时优先使用 <see cref="ItemsSource"/>。</summary>
    public ObservableCollection<ElSelectOption> Options { get; } = new();

    /// <summary>选项数据源（普通对象或 <see cref="ElSelectOption"/>），默认 null。</summary>
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
        nameof(ItemsSource),
        typeof(IEnumerable),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(null, OnItemsSourceChanged));

    /// <summary>从数据源对象读取显示文本的属性路径，默认 null（使用对象的 <c>ToString()</c>）。</summary>
    public static readonly DependencyProperty DisplayMemberPathProperty = DependencyProperty.Register(
        nameof(DisplayMemberPath),
        typeof(string),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(null, OnItemsSourceChanged));

    /// <summary>从数据源对象读取值的属性路径，默认 null（使用对象本身作为值）。</summary>
    public static readonly DependencyProperty ValueMemberPathProperty = DependencyProperty.Register(
        nameof(ValueMemberPath),
        typeof(string),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(null, OnItemsSourceChanged));

    /// <summary>单选时的选中值（双向绑定默认开启），默认 null。</summary>
    public static readonly DependencyProperty SelectedValueProperty = DependencyProperty.Register(
        nameof(SelectedValue),
        typeof(object),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedValueChanged));

    /// <summary>多选时的选中值集合（双向绑定默认开启），默认 null 视为空集合。</summary>
    public static readonly DependencyProperty SelectedValuesProperty = DependencyProperty.Register(
        nameof(SelectedValues),
        typeof(IList),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedValuesChanged));

    /// <summary>是否多选，默认 false。</summary>
    public static readonly DependencyProperty MultipleProperty = DependencyProperty.Register(
        nameof(Multiple),
        typeof(bool),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(false, OnVisualOptionChanged));

    /// <summary>是否可搜索筛选，默认 false。</summary>
    public static readonly DependencyProperty FilterableProperty = DependencyProperty.Register(
        nameof(Filterable),
        typeof(bool),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(false, OnVisualOptionChanged));

    /// <summary>是否远程搜索（配合 <see cref="RemoteMethod"/> 与 <see cref="Filterable"/>），默认 false。</summary>
    public static readonly DependencyProperty RemoteProperty = DependencyProperty.Register(
        nameof(Remote),
        typeof(bool),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(false));

    /// <summary>是否可清空（有选中值时显示清除按钮），默认 false。</summary>
    public static readonly DependencyProperty ClearableProperty = DependencyProperty.Register(
        nameof(Clearable),
        typeof(bool),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(false));

    /// <summary>占位提示文本，默认 null。</summary>
    public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.Register(
        nameof(Placeholder),
        typeof(string),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(null));

    /// <summary>自定义选项模板，DataContext 为 <see cref="ElSelectOption"/>；默认 null 使用内置模板。</summary>
    public static readonly DependencyProperty OptionTemplateProperty = DependencyProperty.Register(
        nameof(OptionTemplate),
        typeof(DataTemplate),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(null));

    /// <summary>无匹配选项时显示的文本，默认“无数据”。</summary>
    public static readonly DependencyProperty EmptyTextProperty = DependencyProperty.Register(
        nameof(EmptyText),
        typeof(string),
        typeof(ElSelect),
        new FrameworkPropertyMetadata("无数据"));

    /// <summary>下拉面板是否打开（双向绑定默认开启），默认 false。</summary>
    public static readonly DependencyProperty IsDropDownOpenProperty = DependencyProperty.Register(
        nameof(IsDropDownOpen),
        typeof(bool),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnDropDownOpenChanged));

    /// <summary>筛选文本（<see cref="Filterable"/> 为 true 时生效），默认空字符串。</summary>
    public static readonly DependencyProperty FilterTextProperty = DependencyProperty.Register(
        nameof(FilterText),
        typeof(string),
        typeof(ElSelect),
        new FrameworkPropertyMetadata(string.Empty, OnFilterTextChanged));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElSelect));

    /// <summary>单选时显示的文本（只读），未选中时为空字符串。</summary>
    public static readonly DependencyProperty DisplayTextProperty = DisplayTextPropertyKey.DependencyProperty;

    /// <summary>多选时各选中项的显示文本（只读）。</summary>
    public static readonly DependencyProperty SelectedLabelsProperty = SelectedLabelsPropertyKey.DependencyProperty;

    /// <summary>当前是否存在选中值（只读）。</summary>
    public static readonly DependencyProperty HasSelectionProperty = HasSelectionPropertyKey.DependencyProperty;

    /// <summary>当前筛选文本是否非空（只读）。</summary>
    public static readonly DependencyProperty HasFilterTextProperty = HasFilterTextPropertyKey.DependencyProperty;

    /// <summary>远程搜索回调：输入筛选文本后调用，返回新的选项集合；<see cref="Remote"/> 为 true 时生效。</summary>
    public Func<string, Task<IEnumerable?>>? RemoteMethod { get; set; }

    /// <summary>选项数据源，默认 null。</summary>
    public IEnumerable? ItemsSource
    {
        get => (IEnumerable?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    /// <summary>显示文本属性路径，默认 null。</summary>
    public string? DisplayMemberPath
    {
        get => (string?)GetValue(DisplayMemberPathProperty);
        set => SetValue(DisplayMemberPathProperty, value);
    }

    /// <summary>值属性路径，默认 null。</summary>
    public string? ValueMemberPath
    {
        get => (string?)GetValue(ValueMemberPathProperty);
        set => SetValue(ValueMemberPathProperty, value);
    }

    /// <summary>单选选中值，默认 null。</summary>
    public object? SelectedValue
    {
        get => GetValue(SelectedValueProperty);
        set => SetValue(SelectedValueProperty, value);
    }

    /// <summary>多选选中值集合，默认 null。</summary>
    public IList? SelectedValues
    {
        get => (IList?)GetValue(SelectedValuesProperty);
        set => SetValue(SelectedValuesProperty, value);
    }

    /// <summary>是否多选，默认 false。</summary>
    public bool Multiple
    {
        get => (bool)GetValue(MultipleProperty);
        set => SetValue(MultipleProperty, value);
    }

    /// <summary>是否可搜索筛选，默认 false。</summary>
    public bool Filterable
    {
        get => (bool)GetValue(FilterableProperty);
        set => SetValue(FilterableProperty, value);
    }

    /// <summary>是否远程搜索，默认 false。</summary>
    public bool Remote
    {
        get => (bool)GetValue(RemoteProperty);
        set => SetValue(RemoteProperty, value);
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

    /// <summary>自定义选项模板，默认 null。</summary>
    public DataTemplate? OptionTemplate
    {
        get => (DataTemplate?)GetValue(OptionTemplateProperty);
        set => SetValue(OptionTemplateProperty, value);
    }

    /// <summary>无选项时显示的文本，默认“无数据”。</summary>
    public string EmptyText
    {
        get => (string?)GetValue(EmptyTextProperty) ?? "无数据";
        set => SetValue(EmptyTextProperty, value);
    }

    /// <summary>下拉面板是否打开，默认 false。</summary>
    public bool IsDropDownOpen
    {
        get => (bool)GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

    /// <summary>筛选文本，默认空字符串。</summary>
    public string FilterText
    {
        get => (string?)GetValue(FilterTextProperty) ?? string.Empty;
        set => SetValue(FilterTextProperty, value);
    }

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域。</summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <summary>单选显示文本（只读）。</summary>
    public string DisplayText => (string?)GetValue(DisplayTextProperty) ?? string.Empty;

    /// <summary>多选各选中项显示文本（只读）。</summary>
    public IReadOnlyList<string> SelectedLabels => (IReadOnlyList<string>?)GetValue(SelectedLabelsProperty) ?? Array.Empty<string>();

    /// <summary>是否存在选中值（只读）。</summary>
    public bool HasSelection => (bool)GetValue(HasSelectionProperty);

    /// <summary>筛选文本是否非空（只读）。</summary>
    public bool HasFilterText => (bool)GetValue(HasFilterTextProperty);

    /// <summary>选中值发生变化时触发。</summary>
    public event EventHandler? SelectionChanged;

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_root is not null)
        {
            _root.MouseLeftButtonDown -= OnRootMouseLeftButtonDown;
        }

        if (_filterBox is not null)
        {
            _filterBox.TextChanged -= OnFilterBoxTextChanged;
        }

        if (_clearButton is not null)
        {
            _clearButton.Click -= OnClearClick;
        }

        base.OnApplyTemplate();

        _root = GetTemplateChild(PartRoot) as Border;
        _filterBox = GetTemplateChild(PartFilter) as TextBox;
        _clearButton = GetTemplateChild(PartClear) as Button;

        if (_root is not null)
        {
            _root.MouseLeftButtonDown += OnRootMouseLeftButtonDown;
        }

        if (_filterBox is not null)
        {
            _filterBox.TextChanged += OnFilterBoxTextChanged;
            SyncFilterBox();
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
                }
                else
                {
                    MoveHighlight(1);
                }

                e.Handled = true;
                break;
            case Key.Up:
                if (!IsDropDownOpen)
                {
                    IsDropDownOpen = true;
                }
                else
                {
                    MoveHighlight(-1);
                }

                e.Handled = true;
                break;
            case Key.Enter:
                if (IsDropDownOpen)
                {
                    CommitHighlighted();
                }
                else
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

                break;
            case Key.Space:
                if (!Filterable && !IsDropDownOpen)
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
        if (!IsDropDownOpen && !IsKeyboardFocusWithin)
        {
            ElValidate.RaiseValidateRequested(this, ElFormTrigger.Blur);
        }
    }

    /// <inheritdoc />
    object? IElFormControl.GetFormValue() => Multiple ? SelectedValues : SelectedValue;

    /// <inheritdoc />
    void IElFormControl.ResetFormValue()
    {
        if (!_initialCaptured)
        {
            _initialValue = SelectedValue;
            _initialValues = CloneList(SelectedValues);
            _initialCaptured = true;
        }

        SelectedValue = _initialValue;
        SelectedValues = CloneList(_initialValues);
        FilterText = string.Empty;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (!_initialCaptured)
        {
            _initialValue = SelectedValue;
            _initialValues = CloneList(SelectedValues);
            _initialCaptured = true;
        }

        RebuildEntries();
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

    private void OnOptionsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (!IsLoaded)
        {
            return;
        }

        RebuildEntries();
        UpdateSelectionVisuals();
    }

    private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var select = (ElSelect)d;
        if (select.IsLoaded)
        {
            select.RebuildEntries();
            select.UpdateSelectionVisuals();
        }
    }

    private static void OnVisualOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var select = (ElSelect)d;
        select.UpdateSelectionVisuals();
    }

    private static void OnSelectedValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var select = (ElSelect)d;
        select.UpdateSelectionVisuals();
        select.SelectionChanged?.Invoke(select, EventArgs.Empty);
    }

    private static void OnSelectedValuesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var select = (ElSelect)d;
        select.UpdateSelectionVisuals();
        select.SelectionChanged?.Invoke(select, EventArgs.Empty);
    }

    private static void OnDropDownOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var select = (ElSelect)d;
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

    private static void OnFilterTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var select = (ElSelect)d;
        var text = select.FilterText;
        var hasText = text.Length > 0;
        if (!Equals(select.HasFilterText, hasText))
        {
            select.SetValue(HasFilterTextPropertyKey, hasText);
        }

        select.SyncFilterBox();
        if (!select.Filterable)
        {
            return;
        }

        if (select.Remote && select.RemoteMethod is not null && text.Length > 0)
        {
            select.RunRemoteSearch(text);
            return;
        }

        if (select.Remote && text.Length == 0)
        {
            select._remoteItems = null;
        }

        select.RebuildEntries();
    }

    private void OpenDropDownInternal()
    {
        if (_handle is not null || !IsLoaded)
        {
            return;
        }

        RebuildEntries();

        _dropdown = new Border();
        if (TryFindResource("ElSelectDropdownSurface") is Style surfaceStyle)
        {
            _dropdown.Style = surfaceStyle;
        }

        _listBox = new ListBox();
        if (TryFindResource("ElSelectPanel") is Style panelStyle)
        {
            _listBox.Style = panelStyle;
        }

        if (OptionTemplate is not null)
        {
            _listBox.ItemTemplate = OptionTemplate;
        }
        else if (TryFindResource("ElSelectOptionTemplate") is DataTemplate template)
        {
            _listBox.ItemTemplate = template;
        }

        _listBox.ItemsSource = _entries;
        _listBox.PreviewKeyDown += OnListBoxPreviewKeyDown;
        _listBox.PreviewMouseLeftButtonUp += OnListBoxPreviewMouseLeftButtonUp;
        _listBox.SelectionChanged += OnListBoxSelectionChanged;
        _dropdown.Child = _listBox;
        _dropdown.Loaded += OnDropdownLoaded;

        var offset = TryFindResource("ElSelectDropdownOffset") is double value ? value : 4d;
        var options = new OverlayOptions
        {
            Placement = OverlayPlacement.BottomStart,
            Offset = offset,
            Flip = true,
            DismissOnClickOutside = true,
            DismissOnEscape = true,
            MatchTargetWidth = true,
        };

        _handle = OverlayManager.Show(this, _dropdown, options);
        _handle.Closed += OnOverlayClosed;

        HighlightInitial();
        if (_dropdown.IsLoaded)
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
            _listBox.PreviewKeyDown -= OnListBoxPreviewKeyDown;
            _listBox.PreviewMouseLeftButtonUp -= OnListBoxPreviewMouseLeftButtonUp;
            _listBox.SelectionChanged -= OnListBoxSelectionChanged;
        }

        if (_dropdown is not null)
        {
            _dropdown.Loaded -= OnDropdownLoaded;
        }

        _listBox = null;
        _dropdown = null;

        if (Filterable)
        {
            _remoteItems = null;
            _remoteVersion++;
            if (FilterText.Length > 0)
            {
                FilterText = string.Empty;
            }
            else
            {
                RebuildEntries();
            }
        }

        FocusSelect();
    }

    private void OnDropdownLoaded(object sender, RoutedEventArgs e)
    {
        if (_listBox is not null && _listBox.SelectedItem is not null)
        {
            _listBox.ScrollIntoView(_listBox.SelectedItem);
        }

        FocusDropDown();
    }

    private void FocusDropDown()
    {
        if (Filterable && _filterBox is not null)
        {
            _filterBox.Focus();
            return;
        }

        _listBox?.Focus();
    }

    private void FocusSelect()
    {
        if (!IsLoaded)
        {
            return;
        }

        if (Filterable && _filterBox is not null)
        {
            _filterBox.Focus();
            return;
        }

        Focus();
    }

    private void OnRootMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (!IsEnabled)
        {
            return;
        }

        var source = e.OriginalSource as DependencyObject;
        var insideFilter = _filterBox is not null && (ReferenceEquals(source, _filterBox) || IsDescendant(source, _filterBox));
        if (insideFilter)
        {
            if (!IsDropDownOpen)
            {
                IsDropDownOpen = true;
            }

            _filterBox!.Focus();
            return;
        }

        if (Filterable && _filterBox is not null)
        {
            _filterBox.Focus();
        }
        else
        {
            Focus();
        }

        IsDropDownOpen = !IsDropDownOpen;
        e.Handled = true;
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

    private void OnClearClick(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        ClearSelection();
    }

    /// <summary>清除当前选中值（单选置 null，多选置空集合），并触发校验变化。</summary>
    public void ClearSelection()
    {
        if (Multiple)
        {
            SetCurrentValue(SelectedValuesProperty, new List<object?>());
        }
        else
        {
            SetCurrentValue(SelectedValueProperty, null);
        }

        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
        FocusSelect();
    }

    private void OnFilterBoxTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_syncingFilterText || _filterBox is null)
        {
            return;
        }

        SetCurrentValue(FilterTextProperty, _filterBox.Text);
        if (Filterable && _filterBox.Text.Length > 0 && !IsDropDownOpen)
        {
            IsDropDownOpen = true;
        }
    }

    private void SyncFilterBox()
    {
        if (_filterBox is null)
        {
            return;
        }

        _syncingFilterText = true;
        try
        {
            var text = FilterText;
            if (!string.Equals(_filterBox.Text, text, StringComparison.Ordinal))
            {
                _filterBox.Text = text;
            }
        }
        finally
        {
            _syncingFilterText = false;
        }
    }

    private async void RunRemoteSearch(string text)
    {
        var version = ++_remoteVersion;
        try
        {
            var result = await RemoteMethod!(text);
            if (version != _remoteVersion)
            {
                return;
            }

            _remoteItems = new List<object?>();
            if (result is not null)
            {
                foreach (var item in result)
                {
                    _remoteItems.Add(item);
                }
            }

            RebuildEntries();
            if (IsDropDownOpen && _listBox is not null)
            {
                _listBox.ItemsSource = _entries;
                HighlightInitial();
            }
        }
        catch (Exception)
        {
            if (version == _remoteVersion)
            {
                _remoteItems = new List<object?>();
                RebuildEntries();
            }
        }
    }

    private void RebuildEntries()
    {
        _entries.Clear();
        _allOptions.Clear();

        IEnumerable source;
        if (Remote && _remoteItems is not null && FilterText.Length > 0)
        {
            source = _remoteItems;
        }
        else if (ItemsSource is not null)
        {
            source = ItemsSource;
        }
        else
        {
            source = Options;
        }

        var options = new List<ElSelectOption>();
        foreach (var item in source)
        {
            if (item is null)
            {
                continue;
            }

            options.Add(ToOption(item));
        }

        var filter = FilterText.Trim();
        if (!Remote && filter.Length > 0)
        {
            options = options.Where(o => (o.Label ?? string.Empty).Contains(filter, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        _allOptions.AddRange(options);

        var hasGroups = options.Any(o => !string.IsNullOrEmpty(o.Group));
        if (hasGroups)
        {
            var groupOrder = new List<string>();
            foreach (var option in options)
            {
                var group = option.Group ?? string.Empty;
                if (!groupOrder.Contains(group, StringComparer.Ordinal))
                {
                    groupOrder.Add(group);
                }
            }

            foreach (var group in groupOrder)
            {
                if (group.Length > 0)
                {
                    _entries.Add(new ElSelectOption { Label = group, Group = group, IsGroupHeader = true });
                }

                _entries.AddRange(options.Where(o => string.Equals(o.Group ?? string.Empty, group, StringComparison.Ordinal)));
            }
        }
        else
        {
            _entries.AddRange(options);
        }

        if (_entries.Count == 0)
        {
            _entries.Add(new ElSelectOption { Label = EmptyText, IsPlaceholder = true, Disabled = true });
        }

        UpdateEntriesSelection();

        if (_listBox is not null)
        {
            _listBox.ItemsSource = null;
            _listBox.ItemsSource = _entries;
            HighlightInitial();
        }
    }

    private ElSelectOption ToOption(object item)
    {
        if (item is ElSelectOption option)
        {
            if (string.IsNullOrEmpty(option.Label))
            {
                option.Label = option.Value?.ToString() ?? string.Empty;
            }

            return option;
        }

        object? label = !string.IsNullOrEmpty(DisplayMemberPath)
            ? ResolveMember(item, DisplayMemberPath)
            : item.ToString();
        object? value = !string.IsNullOrEmpty(ValueMemberPath)
            ? ResolveMember(item, ValueMemberPath)
            : item;

        if (ReferenceEquals(label, ElFormValueHelper.NotFound))
        {
            label = item.ToString();
        }

        if (ReferenceEquals(value, ElFormValueHelper.NotFound))
        {
            value = item;
        }

        return new ElSelectOption
        {
            Label = Convert.ToString(label, CultureInfo.InvariantCulture) ?? string.Empty,
            Value = value,
        };
    }

    private static object? ResolveMember(object item, string path)
    {
        var resolved = ElFormValueHelper.ResolvePath(item, path);
        return resolved;
    }

    private void UpdateEntriesSelection()
    {
        foreach (var entry in _entries)
        {
            if (entry.IsGroupHeader || entry.IsPlaceholder)
            {
                entry.IsSelected = false;
                continue;
            }

            entry.IsSelected = IsValueSelected(entry.Value ?? entry.Label);
        }
    }

    private void UpdateSelectionVisuals()
    {
        UpdateEntriesSelection();

        var labels = new List<string>();
        var hasSelection = false;
        var display = string.Empty;

        if (Multiple)
        {
            var values = SelectedValues;
            if (values is not null)
            {
                foreach (var value in values)
                {
                    labels.Add(FindLabel(value) ?? value?.ToString() ?? string.Empty);
                }
            }

            hasSelection = labels.Count > 0;
        }
        else
        {
            var value = SelectedValue;
            if (!ElFormValueHelper.IsEmpty(value))
            {
                hasSelection = true;
                display = FindLabel(value) ?? value?.ToString() ?? string.Empty;
            }
        }

        if (!string.Equals(DisplayText, display, StringComparison.Ordinal))
        {
            SetValue(DisplayTextPropertyKey, display);
        }

        if (!LabelsEqual(SelectedLabels, labels))
        {
            SetValue(SelectedLabelsPropertyKey, labels);
        }

        if (!Equals(HasSelection, hasSelection))
        {
            SetValue(HasSelectionPropertyKey, hasSelection);
        }
    }

    private string? FindLabel(object? value)
    {
        foreach (var option in _allOptions)
        {
            if (Equals(option.Value ?? option.Label, value))
            {
                return option.Label;
            }
        }

        foreach (var option in Options)
        {
            if (Equals(option.Value ?? option.Label, value))
            {
                return option.Label;
            }
        }

        return null;
    }

    private static bool LabelsEqual(IReadOnlyList<string> a, List<string> b)
    {
        if (a.Count != b.Count)
        {
            return false;
        }

        for (var i = 0; i < a.Count; i++)
        {
            if (!string.Equals(a[i], b[i], StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    private bool IsValueSelected(object? value)
    {
        if (Multiple)
        {
            var values = SelectedValues;
            if (values is null)
            {
                return false;
            }

            foreach (var item in values)
            {
                if (Equals(item, value))
                {
                    return true;
                }
            }

            return false;
        }

        return SelectedValue is not null && Equals(SelectedValue, value);
    }

    private void HighlightInitial()
    {
        if (_listBox is null)
        {
            return;
        }

        ElSelectOption? target = null;
        if (Multiple)
        {
            target = _entries.FirstOrDefault(e => !e.IsGroupHeader && !e.IsPlaceholder && e.IsSelected);
        }
        else if (SelectedValue is not null)
        {
            target = _entries.FirstOrDefault(e => !e.IsGroupHeader && !e.IsPlaceholder && Equals(e.Value ?? e.Label, SelectedValue));
        }

        target ??= _entries.FirstOrDefault(IsSelectable);
        _listBox.SelectedItem = target;
    }

    private void MoveHighlight(int delta)
    {
        if (_listBox is null || _entries.Count == 0)
        {
            return;
        }

        var currentIndex = _listBox.SelectedItem is ElSelectOption current
            ? _entries.IndexOf(current)
            : (delta > 0 ? -1 : _entries.Count);
        var index = currentIndex;
        for (var step = 0; step < _entries.Count; step++)
        {
            index += delta;
            if (index < 0 || index >= _entries.Count)
            {
                return;
            }

            if (IsSelectable(_entries[index]))
            {
                _listBox.SelectedItem = _entries[index];
                _listBox.ScrollIntoView(_entries[index]);
                return;
            }
        }
    }

    private void CommitHighlighted()
    {
        if (_listBox?.SelectedItem is ElSelectOption option && IsSelectable(option))
        {
            SelectEntry(option);
        }
    }

    private void OnListBoxPreviewKeyDown(object sender, KeyEventArgs e)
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
                _listBox!.SelectedItem = null;
                MoveHighlight(1);
                e.Handled = true;
                break;
            case Key.End:
                _listBox!.SelectedItem = null;
                MoveHighlight(-1);
                e.Handled = true;
                break;
        }
    }

    private void OnListBoxSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_listBox?.SelectedItem is ElSelectOption option && !IsSelectable(option))
        {
            // 分组标题 / 占位 / 禁用项不可成为当前项：直接清空选择，避免误提交
            _listBox.SelectedItem = null;
        }
    }

    private void OnListBoxPreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        var source = e.OriginalSource as DependencyObject;
        var container = FindAncestor<ListBoxItem>(source);
        if (container?.DataContext is ElSelectOption option && IsSelectable(option))
        {
            SelectEntry(option);
            e.Handled = true;
        }
    }

    private void SelectEntry(ElSelectOption option)
    {
        var value = option.Value ?? option.Label;
        if (Multiple)
        {
            var list = new List<object?>();
            if (SelectedValues is not null)
            {
                foreach (var item in SelectedValues)
                {
                    list.Add(item);
                }
            }

            if (list.Any(v => Equals(v, value)))
            {
                list.RemoveAll(v => Equals(v, value));
            }
            else
            {
                list.Add(value);
            }

            SetCurrentValue(SelectedValuesProperty, list);
            UpdateEntriesSelection();
        }
        else
        {
            SetCurrentValue(SelectedValueProperty, value);
            UpdateEntriesSelection();
            IsDropDownOpen = false;
        }

        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
    }

    private static bool IsSelectable(ElSelectOption option) =>
        !option.IsGroupHeader && !option.IsPlaceholder && !option.Disabled;

    private static T? FindAncestor<T>(DependencyObject? node) where T : DependencyObject
    {
        while (node is not null)
        {
            if (node is T match)
            {
                return match;
            }

            node = VisualTreeHelper.GetParent(node);
        }

        return null;
    }

    private static IList? CloneList(IList? source)
    {
        if (source is null)
        {
            return null;
        }

        var list = new List<object?>();
        foreach (var item in source)
        {
            list.Add(item);
        }

        return list;
    }
}
