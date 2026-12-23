using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// Element Plus 风格级联选择器。用法：
/// <c>&lt;el:ElCascader SelectedValue="{Binding Area}"&gt;&lt;el:ElCascader.Options&gt;…&lt;/el:ElCascader.Options&gt;&lt;/el:ElCascader&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>el-cascader</c>：多级列表面板（每列基于 <see cref="VirtualizingStackPanel"/>）、
/// 单选 / 多选、<see cref="LazyLoad"/> 懒加载、<see cref="Filterable"/> 搜索、清空、禁用项；
/// 面板统一经 <see cref="OverlayManager"/> 显示并支持键盘上下 / 回车 / 左右 / Esc。
/// </para>
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(Border))]
[TemplatePart(Name = PartFilter, Type = typeof(TextBox))]
[TemplatePart(Name = PartClear, Type = typeof(Button))]
public class ElCascader : Control, IElFormControl
{
    /// <summary>模板根元素部件名。</summary>
    public const string PartRoot = "PART_Root";

    /// <summary>搜索输入框部件名（<see cref="Filterable"/> 为 true 时显示）。</summary>
    public const string PartFilter = "PART_Filter";

    /// <summary>清除按钮部件名。</summary>
    public const string PartClear = "PART_Clear";

    private static readonly DependencyPropertyKey DisplayTextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(DisplayText),
        typeof(string),
        typeof(ElCascader),
        new FrameworkPropertyMetadata(string.Empty));

    private static readonly DependencyPropertyKey SelectedLabelsPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(SelectedLabels),
        typeof(IReadOnlyList<string>),
        typeof(ElCascader),
        new FrameworkPropertyMetadata(Array.Empty<string>()));

    private static readonly DependencyPropertyKey SelectedPathPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(SelectedPath),
        typeof(IReadOnlyList<object?>),
        typeof(ElCascader),
        new FrameworkPropertyMetadata(Array.Empty<object?>()));

    private static readonly DependencyPropertyKey HasSelectionPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasSelection),
        typeof(bool),
        typeof(ElCascader),
        new FrameworkPropertyMetadata(false));

    private readonly List<ElCascaderOption> _expandedPath = new();
    private readonly List<ListBox> _panelLists = new();
    private Border? _root;
    private TextBox? _filterBox;
    private Button? _clearButton;
    private OverlayHandle? _handle;
    private Border? _surface;
    private StackPanel? _panelHost;
    private bool _suppressDropDownChange;
    private bool _syncingFilterText;
    private bool _initialCaptured;
    private object? _initialValue;
    private IList? _initialValues;

    static ElCascader()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElCascader), new FrameworkPropertyMetadata(typeof(ElCascader)));
    }

    /// <summary>初始化级联选择器并监听加载 / 卸载事件。</summary>
    public ElCascader()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>级联选项集合；支持多级 <see cref="ElCascaderOption.Children"/>。</summary>
    public System.Collections.ObjectModel.ObservableCollection<ElCascaderOption> Options { get; } = new();

    /// <summary>懒加载回调：展开声明为 <see cref="ElCascaderOption.IsLeaf"/> = false 且子节点为空的节点时调用，返回其子选项。</summary>
    public Func<ElCascaderOption, Task<IEnumerable<ElCascaderOption>>>? LazyLoad { get; set; }

    /// <summary>是否多选，默认 false。</summary>
    public static readonly DependencyProperty MultipleProperty = DependencyProperty.Register(
        nameof(Multiple),
        typeof(bool),
        typeof(ElCascader),
        new FrameworkPropertyMetadata(false, OnVisualOptionChanged));

    /// <summary>单选时的选中值（叶子节点的值，双向绑定默认开启），默认 null。</summary>
    public static readonly DependencyProperty SelectedValueProperty = DependencyProperty.Register(
        nameof(SelectedValue),
        typeof(object),
        typeof(ElCascader),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectionPropertyChanged));

    /// <summary>多选时的选中值集合（叶子节点的值，双向绑定默认开启），默认 null 视为空集合。</summary>
    public static readonly DependencyProperty SelectedValuesProperty = DependencyProperty.Register(
        nameof(SelectedValues),
        typeof(IList),
        typeof(ElCascader),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectionPropertyChanged));

    /// <summary>路径分隔符，默认 <c> / </c>。</summary>
    public static readonly DependencyProperty SeparatorProperty = DependencyProperty.Register(
        nameof(Separator),
        typeof(string),
        typeof(ElCascader),
        new FrameworkPropertyMetadata(" / ", OnVisualOptionChanged));

    /// <summary>占位提示文本，默认 null。</summary>
    public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.Register(
        nameof(Placeholder),
        typeof(string),
        typeof(ElCascader),
        new FrameworkPropertyMetadata(null));

    /// <summary>是否可清空，默认 false。</summary>
    public static readonly DependencyProperty ClearableProperty = DependencyProperty.Register(
        nameof(Clearable),
        typeof(bool),
        typeof(ElCascader),
        new FrameworkPropertyMetadata(false));

    /// <summary>是否可搜索筛选，默认 false。</summary>
    public static readonly DependencyProperty FilterableProperty = DependencyProperty.Register(
        nameof(Filterable),
        typeof(bool),
        typeof(ElCascader),
        new FrameworkPropertyMetadata(false, OnVisualOptionChanged));

    /// <summary>搜索文本（<see cref="Filterable"/> 为 true 时生效），默认空字符串。</summary>
    public static readonly DependencyProperty FilterTextProperty = DependencyProperty.Register(
        nameof(FilterText),
        typeof(string),
        typeof(ElCascader),
        new FrameworkPropertyMetadata(string.Empty, OnFilterTextChanged));

    /// <summary>下拉面板是否打开（双向绑定默认开启），默认 false。</summary>
    public static readonly DependencyProperty IsDropDownOpenProperty = DependencyProperty.Register(
        nameof(IsDropDownOpen),
        typeof(bool),
        typeof(ElCascader),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnDropDownOpenChanged));

    /// <summary>无匹配结果时显示的文本，默认“无数据”。</summary>
    public static readonly DependencyProperty EmptyTextProperty = DependencyProperty.Register(
        nameof(EmptyText),
        typeof(string),
        typeof(ElCascader),
        new FrameworkPropertyMetadata("无数据"));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElCascader));

    /// <summary>单选显示文本（只读），为选中路径的标签以分隔符拼接。</summary>
    public static readonly DependencyProperty DisplayTextProperty = DisplayTextPropertyKey.DependencyProperty;

    /// <summary>多选时各选中项的标签（只读，叶子节点标签）。</summary>
    public static readonly DependencyProperty SelectedLabelsProperty = SelectedLabelsPropertyKey.DependencyProperty;

    /// <summary>单选选中路径的值（从根到叶子，只读）。</summary>
    public static readonly DependencyProperty SelectedPathProperty = SelectedPathPropertyKey.DependencyProperty;

    /// <summary>当前是否存在选中值（只读）。</summary>
    public static readonly DependencyProperty HasSelectionProperty = HasSelectionPropertyKey.DependencyProperty;

    /// <summary>是否多选，默认 false。</summary>
    public bool Multiple
    {
        get => (bool)GetValue(MultipleProperty);
        set => SetValue(MultipleProperty, value);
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

    /// <summary>路径分隔符，默认 <c> / </c>。</summary>
    public string Separator
    {
        get => (string?)GetValue(SeparatorProperty) ?? " / ";
        set => SetValue(SeparatorProperty, value);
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

    /// <summary>是否可搜索筛选，默认 false。</summary>
    public bool Filterable
    {
        get => (bool)GetValue(FilterableProperty);
        set => SetValue(FilterableProperty, value);
    }

    /// <summary>搜索文本，默认空字符串。</summary>
    public string FilterText
    {
        get => (string?)GetValue(FilterTextProperty) ?? string.Empty;
        set => SetValue(FilterTextProperty, value);
    }

    /// <summary>下拉面板是否打开，默认 false。</summary>
    public bool IsDropDownOpen
    {
        get => (bool)GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

    /// <summary>无匹配结果时显示的文本，默认“无数据”。</summary>
    public string EmptyText
    {
        get => (string?)GetValue(EmptyTextProperty) ?? "无数据";
        set => SetValue(EmptyTextProperty, value);
    }

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域。</summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <summary>单选显示文本（只读）。</summary>
    public string DisplayText => (string?)GetValue(DisplayTextProperty) ?? string.Empty;

    /// <summary>多选时各选中项标签（只读）。</summary>
    public IReadOnlyList<string> SelectedLabels => (IReadOnlyList<string>?)GetValue(SelectedLabelsProperty) ?? Array.Empty<string>();

    /// <summary>单选选中路径的值（只读）。</summary>
    public IReadOnlyList<object?> SelectedPath => (IReadOnlyList<object?>?)GetValue(SelectedPathProperty) ?? Array.Empty<object?>();

    /// <summary>当前是否存在选中值（只读）。</summary>
    public bool HasSelection => (bool)GetValue(HasSelectionProperty);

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

    /// <summary>清除选中值（单选置 null，多选置空集合）并触发校验变化。</summary>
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
        FocusSelf();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (!_initialCaptured)
        {
            _initialValue = SelectedValue;
            _initialValues = CloneList(SelectedValues);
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

    private static void OnVisualOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElCascader)d).UpdateSelectionVisuals();

    private static void OnSelectionPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var cascader = (ElCascader)d;
        cascader.UpdateSelectionVisuals();
        if (cascader._panelHost is not null)
        {
            cascader.RebuildPanel();
        }

        cascader.SelectionChanged?.Invoke(cascader, EventArgs.Empty);
    }

    private static void OnFilterTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var cascader = (ElCascader)d;
        cascader.SyncFilterBox();
        if (!cascader.Filterable)
        {
            return;
        }

        if (cascader.FilterText.Length > 0 && !cascader.IsDropDownOpen && cascader.IsLoaded)
        {
            cascader.IsDropDownOpen = true;
        }
        else if (cascader._panelHost is not null)
        {
            cascader.RebuildPanel();
        }
    }

    private static void OnDropDownOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var cascader = (ElCascader)d;
        if (cascader._suppressDropDownChange)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            cascader.OpenDropDownInternal();
        }
        else
        {
            cascader.CloseDropDownInternal();
        }
    }

    private void UpdateSelectionVisuals()
    {
        var labels = new List<string>();
        var pathValues = new List<object?>();
        var display = string.Empty;
        var hasSelection = false;

        if (Multiple)
        {
            if (SelectedValues is not null)
            {
                foreach (var value in SelectedValues)
                {
                    var path = FindPath(Options, value);
                    if (path.Count > 0)
                    {
                        labels.Add(path[^1].Label);
                    }
                    else
                    {
                        labels.Add(value?.ToString() ?? string.Empty);
                    }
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
                var path = FindPath(Options, value);
                if (path.Count > 0)
                {
                    foreach (var option in path)
                    {
                        pathValues.Add(option.EffectiveValue);
                    }

                    display = string.Join(Separator, path.Select(o => o.Label));
                }
                else
                {
                    display = value?.ToString() ?? string.Empty;
                }
            }
        }

        if (!string.Equals(DisplayText, display, StringComparison.Ordinal))
        {
            SetValue(DisplayTextPropertyKey, display);
        }

        if (!ListEqual(SelectedLabels, labels))
        {
            SetValue(SelectedLabelsPropertyKey, labels);
        }

        if (!PathEqual(SelectedPath, pathValues))
        {
            SetValue(SelectedPathPropertyKey, pathValues);
        }

        if (!Equals(HasSelection, hasSelection))
        {
            SetValue(HasSelectionPropertyKey, hasSelection);
        }
    }

    private static bool ListEqual(IReadOnlyList<string> a, List<string> b)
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

    private static bool PathEqual(IReadOnlyList<object?> a, List<object?> b)
    {
        if (a.Count != b.Count)
        {
            return false;
        }

        for (var i = 0; i < a.Count; i++)
        {
            if (!Equals(a[i], b[i]))
            {
                return false;
            }
        }

        return true;
    }

    private static List<ElCascaderOption> FindPath(IEnumerable<ElCascaderOption> nodes, object? value)
    {
        var path = new List<ElCascaderOption>();
        foreach (var node in nodes)
        {
            path.Add(node);
            if (Equals(node.EffectiveValue, value))
            {
                return path;
            }

            if (node.Children.Count > 0)
            {
                var childPath = FindPath(node.Children, value);
                if (childPath.Count > 0)
                {
                    path.AddRange(childPath);
                    return path;
                }
            }

            path.RemoveAt(path.Count - 1);
        }

        return path;
    }

    private static bool IsLeaf(ElCascaderOption option) => !option.HasChildren;

    private bool IsValueSelected(object? value)
    {
        if (Multiple)
        {
            if (SelectedValues is null)
            {
                return false;
            }

            foreach (var item in SelectedValues)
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

    private void OnFilterBoxTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_syncingFilterText || _filterBox is null)
        {
            return;
        }

        SetCurrentValue(FilterTextProperty, _filterBox.Text);
    }

    private void OnRootMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (!IsEnabled)
        {
            return;
        }

        var source = e.OriginalSource as DependencyObject;
        if (_filterBox is not null && (ReferenceEquals(source, _filterBox) || IsDescendant(source, _filterBox)))
        {
            if (!IsDropDownOpen)
            {
                IsDropDownOpen = true;
            }

            _filterBox.Focus();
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

    private void OnClearClick(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        ClearSelection();
    }

    private void FocusSelf()
    {
        if (!IsLoaded)
        {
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
    }

    private void OpenDropDownInternal()
    {
        if (_handle is not null || !IsLoaded)
        {
            return;
        }

        _expandedPath.Clear();
        if (!Multiple && SelectedValue is not null)
        {
            var path = FindPath(Options, SelectedValue);
            for (var i = 0; i < path.Count - 1; i++)
            {
                path[i].IsExpanded = true;
                _expandedPath.Add(path[i]);
            }
        }

        _surface = ElDropDown.CreateSurface(this, "ElCascaderDropdownSurface");
        _panelHost = new StackPanel();
        _surface.Child = _panelHost;
        _surface.Loaded += OnSurfaceLoaded;
        _surface.MinWidth = ActualWidth;

        RebuildPanel();

        var offset = ElDropDown.ReadDouble(this, "ElCascaderDropdownOffset", 4d);
        _handle = ElDropDown.Show(this, _surface, offset, matchTargetWidth: false);
        _handle.Closed += OnOverlayClosed;

        if (_surface.IsLoaded)
        {
            FocusPanel();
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
        DetachPanelLists();
        if (_surface is not null)
        {
            _surface.Loaded -= OnSurfaceLoaded;
        }

        _panelHost = null;
        _surface = null;
        _expandedPath.Clear();

        if (Filterable)
        {
            if (FilterText.Length > 0)
            {
                FilterText = string.Empty;
            }
        }

        FocusSelf();
    }

    private void OnSurfaceLoaded(object sender, RoutedEventArgs e) => FocusPanel();

    private void FocusPanel()
    {
        if (_panelLists.Count > 0)
        {
            _panelLists[^1].Focus();
        }
    }

    private void DetachPanelLists()
    {
        foreach (var listBox in _panelLists)
        {
            listBox.PreviewKeyDown -= OnListPreviewKeyDown;
            listBox.PreviewMouseLeftButtonUp -= OnListMouseLeftButtonUp;
        }

        _panelLists.Clear();
    }

    private void RebuildPanel()
    {
        if (_panelHost is null)
        {
            return;
        }

        DetachPanelLists();
        _panelHost.Children.Clear();

        if (Filterable && FilterText.Trim().Length > 0)
        {
            _panelHost.Orientation = Orientation.Vertical;
            _panelHost.Children.Add(BuildSearchPanel());
            return;
        }

        _panelHost.Orientation = Orientation.Horizontal;
        var level = 0;
        while (true)
        {
            IEnumerable<ElCascaderOption> source = level == 0
                ? Options
                : level - 1 < _expandedPath.Count ? _expandedPath[level - 1].Children : Enumerable.Empty<ElCascaderOption>();
            var items = source.ToList();
            if (items.Count == 0)
            {
                break;
            }

            if (level > 0)
            {
                var divider = new Border();
                divider.SetResourceReference(FrameworkElement.WidthProperty, "ElCascaderMenuDividerWidth");
                divider.SetResourceReference(Border.BackgroundProperty, "ElBrushBorderLighter");
                _panelHost.Children.Add(divider);
            }

            var listBox = CreatePanelList("ElCascaderMenuPanel", items, level);
            _panelHost.Children.Add(listBox);
            if (level >= _expandedPath.Count)
            {
                break;
            }

            level++;
        }

        if (_panelHost.Children.Count == 0)
        {
            _panelHost.Children.Add(CreateEmptyText());
        }
    }

    private FrameworkElement BuildSearchPanel()
    {
        var results = new List<ElCascaderOption>();
        CollectSearchResults(Options, new List<string>(), FilterText.Trim(), results);
        if (results.Count == 0)
        {
            results.Add(new ElCascaderOption { Label = EmptyText, Disabled = true });
        }

        var listBox = CreatePanelList("ElCascaderSearchPanel", results, 0);
        return listBox;
    }

    private void CollectSearchResults(IEnumerable<ElCascaderOption> nodes, List<string> ancestors, string filter, List<ElCascaderOption> results)
    {
        foreach (var node in nodes)
        {
            ancestors.Add(node.Label);
            if (node.Children.Count > 0)
            {
                CollectSearchResults(node.Children, ancestors, filter, results);
            }
            else
            {
                var full = string.Join(Separator, ancestors);
                if (full.Contains(filter, StringComparison.OrdinalIgnoreCase))
                {
                    results.Add(new ElCascaderOption
                    {
                        Label = full,
                        Value = node.EffectiveValue,
                        Data = node,
                        Disabled = node.Disabled,
                        IsSelected = IsValueSelected(node.EffectiveValue),
                    });
                }
            }

            ancestors.RemoveAt(ancestors.Count - 1);
        }
    }

    private TextBlock CreateEmptyText()
    {
        var text = new TextBlock { Text = EmptyText, HorizontalAlignment = HorizontalAlignment.Center };
        text.SetResourceReference(TextBlock.FontSizeProperty, "ElCascaderEmptyFontSize");
        text.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextSecondary");
        text.SetResourceReference(FrameworkElement.MarginProperty, "ElDatePickerShortcutPanelPadding");
        return text;
    }

    private ListBox CreatePanelList(string styleKey, IReadOnlyList<ElCascaderOption> items, int level)
    {
        var listBox = new ListBox();
        if (TryFindResource(styleKey) is Style style)
        {
            listBox.Style = style;
        }

        if (TryFindResource("ElCascaderOptionItemStyle") is Style itemStyle)
        {
            listBox.ItemContainerStyle = itemStyle;
        }

        if (TryFindResource("ElCascaderOptionTemplate") is DataTemplate template)
        {
            listBox.ItemTemplate = template;
        }

        foreach (var item in items)
        {
            item.IsSelected = item.Data is ElCascaderOption leaf
                ? IsValueSelected(leaf.EffectiveValue)
                : IsValueSelected(item.EffectiveValue);
        }

        listBox.Tag = level;
        listBox.ItemsSource = items;
        var selected = items.FirstOrDefault(o => o.IsSelected && !o.HasChildren) ?? items.FirstOrDefault(o => !o.Disabled);
        listBox.SelectedItem = selected;
        if (selected is not null)
        {
            listBox.ScrollIntoView(selected);
        }

        listBox.PreviewKeyDown += OnListPreviewKeyDown;
        listBox.PreviewMouseLeftButtonUp += OnListMouseLeftButtonUp;
        _panelLists.Add(listBox);
        return listBox;
    }

    private void OnListMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is not ListBox { Tag: int level } listBox)
        {
            return;
        }

        var node = e.OriginalSource as DependencyObject;
        while (node is not null && node is not ListBoxItem)
        {
            node = VisualTreeHelper.GetParent(node);
        }

        if (node is ListBoxItem { DataContext: ElCascaderOption option })
        {
            _ = ActivateOptionAsync(option, level);
            e.Handled = true;
        }
    }

    private void OnListPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (sender is not ListBox { Tag: int level } listBox)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.Enter:
            case Key.Space:
                if (listBox.SelectedItem is ElCascaderOption option)
                {
                    _ = ActivateOptionAsync(option, level);
                }

                e.Handled = true;
                break;
            case Key.Right:
                if (listBox.SelectedItem is ElCascaderOption rightOption && rightOption.HasChildren)
                {
                    _ = ActivateOptionAsync(rightOption, level);
                }

                e.Handled = true;
                break;
            case Key.Left:
                if (_expandedPath.Count > 0)
                {
                    _expandedPath.RemoveAt(_expandedPath.Count - 1);
                    RebuildPanel();
                    FocusPanel();
                }

                e.Handled = true;
                break;
            case Key.Escape:
                IsDropDownOpen = false;
                e.Handled = true;
                break;
        }
    }

    private async Task ActivateOptionAsync(ElCascaderOption option, int level)
    {
        if (option.Disabled)
        {
            return;
        }

        if (option.HasChildren)
        {
            while (_expandedPath.Count > level)
            {
                _expandedPath.RemoveAt(_expandedPath.Count - 1);
            }

            option.IsExpanded = true;
            _expandedPath.Add(option);

            if (option.Children.Count == 0 && option.IsLeaf == false && LazyLoad is not null && !option.IsLoading)
            {
                option.IsLoading = true;
                try
                {
                    var children = await LazyLoad(option).ConfigureAwait(true);
                    if (children is not null)
                    {
                        foreach (var child in children)
                        {
                            option.Children.Add(child);
                        }
                    }
                }
                catch (Exception)
                {
                    // 懒加载失败保持原状
                }
                finally
                {
                    option.IsLoading = false;
                }
            }

            if (_panelHost is not null)
            {
                RebuildPanel();
                FocusPanel();
            }

            return;
        }

        var leaf = option.Data as ElCascaderOption ?? option;
        if (Multiple)
        {
            ToggleMultiple(leaf.EffectiveValue);
            if (_panelHost is not null)
            {
                RebuildPanel();
            }

            return;
        }

        SetCurrentValue(SelectedValueProperty, leaf.EffectiveValue);
        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
        IsDropDownOpen = false;
    }

    private void ToggleMultiple(object? value)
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
        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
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
