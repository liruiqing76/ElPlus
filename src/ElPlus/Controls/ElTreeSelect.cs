using System.Collections;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace ElPlus;

/// <summary>
/// Element Plus 风格树形选择器。用法：
/// <c>&lt;el:ElTreeSelect SelectedValue="{Binding Dept}"&gt;&lt;el:ElTreeSelect.Nodes&gt;…&lt;/el:ElTreeSelect.Nodes&gt;&lt;/el:ElTreeSelect&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>el-tree-select</c>：复用 <see cref="ElTreeNode"/> 与 <see cref="ElTreeData"/>
/// （扁平化 / 过滤 / 懒加载），支持单选 / 多选、展开折叠、过滤（面板顶部搜索框）、<see cref="LoadChildren"/> 懒加载、
/// 清空与键盘操作；下拉面板统一经 <see cref="OverlayManager"/> 显示并基于 <see cref="VirtualizingStackPanel"/> 虚拟化。
/// </para>
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(Border))]
[TemplatePart(Name = PartClear, Type = typeof(Button))]
public class ElTreeSelect : Control, IElFormControl
{
    /// <summary>模板根元素部件名。</summary>
    public const string PartRoot = "PART_Root";

    /// <summary>清除按钮部件名。</summary>
    public const string PartClear = "PART_Clear";

    private static readonly DependencyPropertyKey DisplayTextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(DisplayText),
        typeof(string),
        typeof(ElTreeSelect),
        new FrameworkPropertyMetadata(string.Empty));

    private static readonly DependencyPropertyKey SelectedLabelsPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(SelectedLabels),
        typeof(IReadOnlyList<string>),
        typeof(ElTreeSelect),
        new FrameworkPropertyMetadata(Array.Empty<string>()));

    private static readonly DependencyPropertyKey HasSelectionPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasSelection),
        typeof(bool),
        typeof(ElTreeSelect),
        new FrameworkPropertyMetadata(false));

    private Border? _root;
    private Button? _clearButton;
    private OverlayHandle? _handle;
    private Border? _surface;
    private ListBox? _listBox;
    private TextBox? _filterBox;
    private bool _suppressDropDownChange;
    private bool _syncingFilterText;
    private bool _initialCaptured;
    private object? _initialValue;
    private IList? _initialValues;
    private DispatcherTimer? _remoteTimer;
    private int _remoteVersion;

    private sealed class CreateNodeMarker
    {
        public string Text { get; init; } = string.Empty;
    }

    static ElTreeSelect()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElTreeSelect), new FrameworkPropertyMetadata(typeof(ElTreeSelect)));
    }

    /// <summary>初始化树形选择器并监听加载 / 卸载事件。</summary>
    public ElTreeSelect()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>根节点集合。</summary>
    public ObservableCollection<ElTreeNode> Nodes { get; } = new();

    /// <summary>懒加载回调：展开声明为非叶子（<see cref="ElTreeNode.IsLeaf"/> = false）且子节点为空的节点时调用，返回其子节点。</summary>
    public Func<ElTreeNode, Task<IEnumerable<ElTreeNode>>>? LoadChildren { get; set; }

    /// <summary>单选时的选中值（双向绑定默认开启），默认 null。</summary>
    public static readonly DependencyProperty SelectedValueProperty = DependencyProperty.Register(
        nameof(SelectedValue),
        typeof(object),
        typeof(ElTreeSelect),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectionPropertyChanged));

    /// <summary>多选时的选中值集合（双向绑定默认开启），默认 null 视为空集合。</summary>
    public static readonly DependencyProperty SelectedValuesProperty = DependencyProperty.Register(
        nameof(SelectedValues),
        typeof(IList),
        typeof(ElTreeSelect),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectionPropertyChanged));

    /// <summary>是否多选，默认 false。</summary>
    public static readonly DependencyProperty MultipleProperty = DependencyProperty.Register(
        nameof(Multiple),
        typeof(bool),
        typeof(ElTreeSelect),
        new FrameworkPropertyMetadata(false, OnVisualOptionChanged));

    /// <summary>是否可过滤（面板顶部显示搜索框），默认 false。</summary>
    public static readonly DependencyProperty FilterableProperty = DependencyProperty.Register(
        nameof(Filterable),
        typeof(bool),
        typeof(ElTreeSelect),
        new FrameworkPropertyMetadata(false));

    /// <summary>过滤文本（面板顶部搜索框同步），默认空字符串。</summary>
    public static readonly DependencyProperty FilterTextProperty = DependencyProperty.Register(
        nameof(FilterText),
        typeof(string),
        typeof(ElTreeSelect),
        new FrameworkPropertyMetadata(string.Empty, OnFilterTextChanged));

    /// <summary>是否可清空，默认 false。</summary>
    public static readonly DependencyProperty ClearableProperty = DependencyProperty.Register(
        nameof(Clearable),
        typeof(bool),
        typeof(ElTreeSelect),
        new FrameworkPropertyMetadata(false));

    /// <summary>占位提示文本，默认 null。</summary>
    public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.Register(
        nameof(Placeholder),
        typeof(string),
        typeof(ElTreeSelect),
        new FrameworkPropertyMetadata(null));

    /// <summary>下拉面板是否打开（双向绑定默认开启），默认 false。</summary>
    public static readonly DependencyProperty IsDropDownOpenProperty = DependencyProperty.Register(
        nameof(IsDropDownOpen),
        typeof(bool),
        typeof(ElTreeSelect),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnDropDownOpenChanged));

    /// <summary>打开面板时是否展开全部有子节点的节点，默认 false。</summary>
    public static readonly DependencyProperty DefaultExpandAllProperty = DependencyProperty.Register(
        nameof(DefaultExpandAll),
        typeof(bool),
        typeof(ElTreeSelect),
        new FrameworkPropertyMetadata(false));

    /// <summary>无节点时显示的文本，默认“无数据”。</summary>
    public static readonly DependencyProperty EmptyTextProperty = DependencyProperty.Register(
        nameof(EmptyText),
        typeof(string),
        typeof(ElTreeSelect),
        new FrameworkPropertyMetadata("无数据"));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElTreeSelect));

    /// <summary>字段映射（配合 <see cref="ItemsSource"/> 把普通数据对象转换为树节点），默认 null。</summary>
    public static readonly DependencyProperty PropsProperty = DependencyProperty.Register(
        nameof(Props),
        typeof(ElTreeSelectProps),
        typeof(ElTreeSelect),
        new FrameworkPropertyMetadata(null, OnItemsSourceChanged));

    /// <summary>数据源集合；设置后按 <see cref="Props"/> 映射重建 <see cref="Nodes"/>，默认 null。</summary>
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
        nameof(ItemsSource),
        typeof(IEnumerable),
        typeof(ElTreeSelect),
        new FrameworkPropertyMetadata(null, OnItemsSourceChanged));

    /// <summary>是否显示复选框，默认 false。</summary>
    public static readonly DependencyProperty ShowCheckboxProperty = DependencyProperty.Register(
        nameof(ShowCheckbox),
        typeof(bool),
        typeof(ElTreeSelect),
        new FrameworkPropertyMetadata(false, OnPanelOptionChanged));

    /// <summary>是否取消父子级联勾选，默认 false。</summary>
    public static readonly DependencyProperty CheckStrictlyProperty = DependencyProperty.Register(
        nameof(CheckStrictly),
        typeof(bool),
        typeof(ElTreeSelect),
        new FrameworkPropertyMetadata(false, OnPanelOptionChanged));

    /// <summary>是否手风琴模式（同级只展开一个节点），默认 false。</summary>
    public static readonly DependencyProperty AccordionProperty = DependencyProperty.Register(
        nameof(Accordion),
        typeof(bool),
        typeof(ElTreeSelect),
        new FrameworkPropertyMetadata(false));

    /// <summary>点击节点时是否展开 / 折叠（有子节点时），默认 true。</summary>
    public static readonly DependencyProperty ExpandOnClickNodeProperty = DependencyProperty.Register(
        nameof(ExpandOnClickNode),
        typeof(bool),
        typeof(ElTreeSelect),
        new FrameworkPropertyMetadata(true));

    /// <summary>多选最多可选数量；0 表示不限制，默认 0。</summary>
    public static readonly DependencyProperty MultipleLimitProperty = DependencyProperty.Register(
        nameof(MultipleLimit),
        typeof(int),
        typeof(ElTreeSelect),
        new FrameworkPropertyMetadata(0));

    /// <summary>多选标签是否折叠为「首个标签 + 数量」，默认 false。</summary>
    public static readonly DependencyProperty CollapseTagsProperty = DependencyProperty.Register(
        nameof(CollapseTags),
        typeof(bool),
        typeof(ElTreeSelect),
        new FrameworkPropertyMetadata(false, OnVisualOptionChanged));

    /// <summary>远程搜索回调：接收过滤文本，返回树节点集合；设置后在输入时调用并替换节点，默认 null。</summary>
    public Func<string, Task<IEnumerable<ElTreeNode>>>? RemoteMethod { get; set; }

    /// <summary>远程搜索防抖延迟（毫秒），默认 0（立即触发）。</summary>
    public int RemoteDebounce { get; set; }

    /// <summary>是否允许在过滤文本没有匹配时创建新节点，默认 false。</summary>
    public static readonly DependencyProperty AllowCreateProperty = DependencyProperty.Register(
        nameof(AllowCreate),
        typeof(bool),
        typeof(ElTreeSelect),
        new FrameworkPropertyMetadata(false, OnPanelOptionChanged));

    /// <summary>自定义过滤匹配回调（参数为过滤文本与节点，返回 true 表示匹配），默认 null。</summary>
    public static readonly DependencyProperty FilterNodeMethodProperty = DependencyProperty.Register(
        nameof(FilterNodeMethod),
        typeof(Func<string, ElTreeNode, bool>),
        typeof(ElTreeSelect),
        new FrameworkPropertyMetadata(null, OnPanelOptionChanged));

    /// <summary>单选显示文本（只读），未选中时为空字符串。</summary>
    public static readonly DependencyProperty DisplayTextProperty = DisplayTextPropertyKey.DependencyProperty;

    /// <summary>多选时各选中项的标签（只读）。</summary>
    public static readonly DependencyProperty SelectedLabelsProperty = SelectedLabelsPropertyKey.DependencyProperty;

    /// <summary>当前是否存在选中值（只读）。</summary>
    public static readonly DependencyProperty HasSelectionProperty = HasSelectionPropertyKey.DependencyProperty;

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

    /// <summary>是否可过滤，默认 false。</summary>
    public bool Filterable
    {
        get => (bool)GetValue(FilterableProperty);
        set => SetValue(FilterableProperty, value);
    }

    /// <summary>过滤文本，默认空字符串。</summary>
    public string FilterText
    {
        get => (string?)GetValue(FilterTextProperty) ?? string.Empty;
        set => SetValue(FilterTextProperty, value);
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

    /// <summary>打开面板时是否展开全部有子节点的节点，默认 false。</summary>
    public bool DefaultExpandAll
    {
        get => (bool)GetValue(DefaultExpandAllProperty);
        set => SetValue(DefaultExpandAllProperty, value);
    }

    /// <summary>无节点时显示的文本，默认“无数据”。</summary>
    public string EmptyText
    {
        get => ElLocale.ReadDefaultText(this, EmptyTextProperty, "el.common.noData");
        set => SetValue(EmptyTextProperty, value);
    }

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域。</summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <summary>字段映射，默认 null。</summary>
    public ElTreeSelectProps? Props
    {
        get => (ElTreeSelectProps?)GetValue(PropsProperty);
        set => SetValue(PropsProperty, value);
    }

    /// <summary>数据源集合，默认 null。</summary>
    public IEnumerable? ItemsSource
    {
        get => (IEnumerable?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    /// <summary>是否显示复选框，默认 false。</summary>
    public bool ShowCheckbox
    {
        get => (bool)GetValue(ShowCheckboxProperty);
        set => SetValue(ShowCheckboxProperty, value);
    }

    /// <summary>是否取消父子级联勾选，默认 false。</summary>
    public bool CheckStrictly
    {
        get => (bool)GetValue(CheckStrictlyProperty);
        set => SetValue(CheckStrictlyProperty, value);
    }

    /// <summary>是否手风琴模式，默认 false。</summary>
    public bool Accordion
    {
        get => (bool)GetValue(AccordionProperty);
        set => SetValue(AccordionProperty, value);
    }

    /// <summary>点击节点时是否展开 / 折叠，默认 true。</summary>
    public bool ExpandOnClickNode
    {
        get => (bool)GetValue(ExpandOnClickNodeProperty);
        set => SetValue(ExpandOnClickNodeProperty, value);
    }

    /// <summary>多选最多可选数量，0 表示不限制，默认 0。</summary>
    public int MultipleLimit
    {
        get => (int)GetValue(MultipleLimitProperty);
        set => SetValue(MultipleLimitProperty, value);
    }

    /// <summary>多选标签是否折叠，默认 false。</summary>
    public bool CollapseTags
    {
        get => (bool)GetValue(CollapseTagsProperty);
        set => SetValue(CollapseTagsProperty, value);
    }

    /// <summary>是否允许根据过滤文本创建新节点，默认 false。</summary>
    public bool AllowCreate
    {
        get => (bool)GetValue(AllowCreateProperty);
        set => SetValue(AllowCreateProperty, value);
    }

    /// <summary>自定义过滤匹配回调，默认 null。</summary>
    public Func<string, ElTreeNode, bool>? FilterNodeMethod
    {
        get => (Func<string, ElTreeNode, bool>?)GetValue(FilterNodeMethodProperty);
        set => SetValue(FilterNodeMethodProperty, value);
    }

    /// <summary>单选显示文本（只读）。</summary>
    public string DisplayText => (string?)GetValue(DisplayTextProperty) ?? string.Empty;

    /// <summary>多选时各选中项标签（只读）。</summary>
    public IReadOnlyList<string> SelectedLabels => (IReadOnlyList<string>?)GetValue(SelectedLabelsProperty) ?? Array.Empty<string>();

    /// <summary>当前是否存在选中值（只读）。</summary>
    public bool HasSelection => (bool)GetValue(HasSelectionProperty);

    /// <summary>选中值发生变化时触发。</summary>
    public event EventHandler? SelectionChanged;

    /// <inheritdoc />
    protected override System.Windows.Automation.Peers.AutomationPeer OnCreateAutomationPeer() =>
        new ElTreeSelectAutomationPeer(this);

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

        ElLocale.ApplyDefaultText(this, EmptyTextProperty, "el.common.noData");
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
        ((ElTreeSelect)d).UpdateSelectionVisuals();

    private static void OnSelectionPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var treeSelect = (ElTreeSelect)d;
        treeSelect.UpdateSelectionVisuals();
        if (treeSelect._listBox is not null)
        {
            treeSelect.RebuildPanel();
        }

        treeSelect.SelectionChanged?.Invoke(treeSelect, EventArgs.Empty);
    }

    private static void OnFilterTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var treeSelect = (ElTreeSelect)d;
        treeSelect.SyncFilterBox();
        if (treeSelect._listBox is null)
        {
            return;
        }

        if (treeSelect.RemoteMethod is not null)
        {
            treeSelect.ScheduleRemoteSearch(treeSelect.FilterText.Trim());
            return;
        }

        treeSelect.RebuildPanel();
    }

    private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElTreeSelect)d).RebuildNodesFromItemsSource();

    private static void OnPanelOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var treeSelect = (ElTreeSelect)d;
        if (treeSelect._listBox is not null)
        {
            treeSelect.CloseDropDownInternal();
            treeSelect.OpenDropDownInternal();
        }
    }

    private void RebuildNodesFromItemsSource()
    {
        var props = Props ?? new ElTreeSelectProps();
        Nodes.Clear();
        if (ItemsSource is not null)
        {
            foreach (var item in ItemsSource)
            {
                if (item is ElTreeNode existing)
                {
                    Nodes.Add(existing);
                }
                else if (item is not null)
                {
                    Nodes.Add(ConvertNode(item, props));
                }
            }
        }

        UpdateSelectionVisuals();
        if (_listBox is not null)
        {
            RebuildPanel();
        }
    }

    private static ElTreeNode ConvertNode(object item, ElTreeSelectProps props)
    {
        var label = Resolve(item, props.Label)?.ToString() ?? item.ToString() ?? string.Empty;
        var value = Resolve(item, props.Value);
        var node = new ElTreeNode
        {
            Label = label,
            Value = value ?? label,
            IsDisabled = Resolve(item, props.Disabled) is true,
            Data = string.IsNullOrWhiteSpace(props.Data) ? item : Resolve(item, props.Data) ?? item,
        };

        if (Resolve(item, props.Leaf) is bool leaf)
        {
            node.IsLeaf = leaf;
        }

        if (Resolve(item, props.Children) is IEnumerable children && children is not string)
        {
            foreach (var child in children)
            {
                if (child is ElTreeNode existing)
                {
                    node.Children.Add(existing);
                }
                else if (child is not null)
                {
                    node.Children.Add(ConvertNode(child, props));
                }
            }
        }

        return node;
    }

    private static object? Resolve(object item, string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        var resolved = ElFormValueHelper.ResolvePath(item, path);
        return ReferenceEquals(resolved, ElFormValueHelper.NotFound) ? null : resolved;
    }

    private List<ElTreeNode>? _remoteBaseNodes;

    private void ScheduleRemoteSearch(string query)
    {
        if (RemoteDebounce <= 0)
        {
            _ = RunRemoteSearchAsync(query);
            return;
        }

        if (_remoteTimer is null)
        {
            _remoteTimer = new DispatcherTimer();
            _remoteTimer.Tick += OnRemoteTimerTick;
        }

        _remoteTimer.Stop();
        _remoteTimer.Interval = TimeSpan.FromMilliseconds(RemoteDebounce);
        _remoteTimer.Start();
    }

    private void OnRemoteTimerTick(object? sender, EventArgs e)
    {
        _remoteTimer?.Stop();
        _ = RunRemoteSearchAsync(FilterText.Trim());
    }

    private async Task RunRemoteSearchAsync(string query)
    {
        if (RemoteMethod is null)
        {
            return;
        }

        var version = ++_remoteVersion;
        try
        {
            if (string.IsNullOrEmpty(query))
            {
                if (_remoteBaseNodes is not null)
                {
                    Nodes.Clear();
                    foreach (var node in _remoteBaseNodes)
                    {
                        Nodes.Add(node);
                    }

                    _remoteBaseNodes = null;
                }
            }
            else if (_remoteBaseNodes is null)
            {
                _remoteBaseNodes = Nodes.ToList();
            }

            var results = await RemoteMethod(query).ConfigureAwait(true);
            if (version != _remoteVersion)
            {
                return;
            }

            if (string.IsNullOrEmpty(query))
            {
                UpdateSelectionVisuals();
                if (_listBox is not null)
                {
                    RebuildPanel();
                }

                return;
            }

            Nodes.Clear();
            if (results is not null)
            {
                foreach (var node in results)
                {
                    Nodes.Add(node);
                }
            }

            UpdateSelectionVisuals();
            if (_listBox is not null)
            {
                RebuildPanel();
            }
        }
        catch (Exception)
        {
            // 远程搜索失败保持现有节点
        }
    }

    private static void OnDropDownOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var treeSelect = (ElTreeSelect)d;
        if (treeSelect._suppressDropDownChange)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            treeSelect.OpenDropDownInternal();
        }
        else
        {
            treeSelect.CloseDropDownInternal();
        }
    }

    private void UpdateSelectionVisuals()
    {
        var labels = new List<string>();
        var display = string.Empty;
        var hasSelection = false;

        if (Multiple)
        {
            if (SelectedValues is not null)
            {
                foreach (var value in SelectedValues)
                {
                    var node = ElTreeData.FindByValue(Nodes, value);
                    labels.Add(node?.Label ?? value?.ToString() ?? string.Empty);
                }
            }

            hasSelection = labels.Count > 0;
            if (CollapseTags && labels.Count > 1)
            {
                labels = new List<string> { labels[0], $"+{labels.Count - 1}" };
            }
        }
        else
        {
            var value = SelectedValue;
            if (!ElFormValueHelper.IsEmpty(value))
            {
                hasSelection = true;
                var node = ElTreeData.FindByValue(Nodes, value);
                display = node?.Label ?? value?.ToString() ?? string.Empty;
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

        Focus();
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
        if (IsLoaded)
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

        if (DefaultExpandAll)
        {
            ExpandAll(Nodes);
        }

        _surface = ElDropDown.CreateSurface(this, "ElTreeSelectDropdownSurface");
        var dock = new DockPanel();

        if (Filterable)
        {
            _filterBox = new TextBox();
            if (TryFindResource("ElTreeSelectFilterBoxStyle") is Style filterStyle)
            {
                _filterBox.Style = filterStyle;
            }

            _filterBox.SetResourceReference(FrameworkElement.MarginProperty, "ElTreeSelectFilterMargin");
            _filterBox.TextChanged += OnFilterBoxTextChanged;
            _filterBox.PreviewKeyDown += OnFilterPreviewKeyDown;
            DockPanel.SetDock(_filterBox, Dock.Top);
            dock.Children.Add(_filterBox);
            SyncFilterBox();
        }

        _listBox = ElDropDown.CreateListBox(this, "ElTreeSelectPanel");
        if (TryFindResource("ElTreeSelectNodeItemStyle") is Style itemStyle)
        {
            _listBox.ItemContainerStyle = itemStyle;
        }

        var templateKey = ShowCheckbox ? "ElTreeSelectCheckboxNodeTemplate" : "ElTreeSelectNodeTemplate";
        if (TryFindResource(templateKey) is DataTemplate template)
        {
            _listBox.ItemTemplate = template;
        }

        _listBox.PreviewKeyDown += OnListPreviewKeyDown;
        _listBox.MouseUp += OnListMouseLeftButtonUp;
        dock.Children.Add(_listBox);

        _surface.Child = dock;
        _surface.Loaded += OnSurfaceLoaded;

        RebuildPanel();

        var offset = ElDropDown.ReadDouble(this, "ElTreeSelectDropdownOffset", 4d);
        _handle = ElDropDown.Show(this, _surface, offset);
        _handle.Closed += OnOverlayClosed;

        if (_surface.IsLoaded)
        {
            FocusPanel();
        }
    }

    private static void ExpandAll(IEnumerable<ElTreeNode> nodes)
    {
        foreach (var node in nodes)
        {
            if (node.HasChildren)
            {
                node.IsExpanded = true;
                ExpandAll(node.Children);
            }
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
        _remoteTimer?.Stop();
        _remoteVersion++;
        if (_remoteBaseNodes is not null)
        {
            Nodes.Clear();
            foreach (var node in _remoteBaseNodes)
            {
                Nodes.Add(node);
            }

            _remoteBaseNodes = null;
        }
        if (_listBox is not null)
        {
            _listBox.PreviewKeyDown -= OnListPreviewKeyDown;
            _listBox.MouseUp -= OnListMouseLeftButtonUp;
        }

        if (_filterBox is not null)
        {
            _filterBox.TextChanged -= OnFilterBoxTextChanged;
            _filterBox.PreviewKeyDown -= OnFilterPreviewKeyDown;
        }

        if (_surface is not null)
        {
            _surface.Loaded -= OnSurfaceLoaded;
        }

        _listBox = null;
        _filterBox = null;
        _surface = null;

        if (Filterable && FilterText.Length > 0)
        {
            FilterText = string.Empty;
        }

        FocusSelf();
    }

    private void OnSurfaceLoaded(object sender, RoutedEventArgs e) => FocusPanel();

    private void FocusPanel()
    {
        if (Filterable && _filterBox is not null)
        {
            _filterBox.Focus();
        }
        else
        {
            _listBox?.Focus();
        }
    }

    private void RebuildPanel()
    {
        if (_listBox is null)
        {
            return;
        }

        var indent = ElDropDown.ReadDouble(this, "ElTreeSelectIndent", 16d);
        var filter = FilterText.Trim();
        IReadOnlyList<ElTreeNode> nodes;
        var useRemoteResults = RemoteMethod is not null && _remoteBaseNodes is not null && filter.Length > 0;
        if (useRemoteResults)
        {
            nodes = ElTreeData.Flatten(Nodes, null, indent);
        }
        else if (filter.Length > 0 && FilterNodeMethod is not null)
        {
            nodes = FlattenWithPredicate(Nodes, filter, FilterNodeMethod, indent);
        }
        else
        {
            nodes = ElTreeData.Flatten(Nodes, filter.Length > 0 ? filter : null, indent);
        }

        var entries = new List<ElTreeNode>(nodes.Count);
        foreach (var node in nodes)
        {
            node.IsSelected = IsValueSelected(node.EffectiveValue);
            entries.Add(node);
        }

        if (ShowCheckbox)
        {
            foreach (var node in AllNodes(Nodes))
            {
                node.IsChecked = IsValueSelected(node.EffectiveValue);
                node.IsIndeterminate = false;
            }

            if (!CheckStrictly)
            {
                ElTreeData.RecomputeCheckStates(Nodes);
            }
        }

        if (AllowCreate && filter.Length > 0 && RemoteMethod is null
            && !entries.Any(n => string.Equals(n.Label, filter, StringComparison.OrdinalIgnoreCase)))
        {
            entries.Add(new ElTreeNode
            {
                Label = filter,
                Value = filter,
                IsLeaf = true,
                Depth = 0,
                Indent = 0,
                Data = new CreateNodeMarker { Text = filter },
            });
        }

        if (entries.Count == 0)
        {
            entries.Add(new ElTreeNode { Label = EmptyText, IsDisabled = true, Depth = 0, Indent = 0 });
        }

        _listBox.ItemsSource = entries;
        var selected = entries.FirstOrDefault(n => n.IsSelected) ?? entries.FirstOrDefault(n => !n.IsDisabled);
        _listBox.SelectedItem = selected;
        if (selected is not null)
        {
            _listBox.ScrollIntoView(selected);
        }
    }

    private static IEnumerable<ElTreeNode> AllNodes(IEnumerable<ElTreeNode> nodes)
    {
        foreach (var node in nodes)
        {
            yield return node;
            foreach (var child in AllNodes(node.Children))
            {
                yield return child;
            }
        }
    }

    private static IReadOnlyList<ElTreeNode> FlattenWithPredicate(
        IEnumerable<ElTreeNode> nodes,
        string filter,
        Func<string, ElTreeNode, bool> predicate,
        double indent)
    {
        var result = new List<ElTreeNode>();
        void Walk(IEnumerable<ElTreeNode> source, int depth)
        {
            foreach (var node in source)
            {
                var selfMatch = predicate(filter, node);
                var childMatches = new List<ElTreeNode>();
                var hasMatchChild = CollectMatchingChildren(node, filter, predicate, childMatches);
                if (!selfMatch && !hasMatchChild)
                {
                    continue;
                }

                node.Depth = depth;
                node.Indent = depth * indent;
                result.Add(node);
                foreach (var child in node.Children)
                {
                    var matches = predicate(filter, child) || CollectMatchingChildren(child, filter, predicate, new List<ElTreeNode>());
                    if (matches)
                    {
                        AddMatched(child, depth + 1);
                    }
                }
            }

            void AddMatched(ElTreeNode node, int depth)
            {
                node.Depth = depth;
                node.Indent = depth * indent;
                result.Add(node);
                foreach (var child in node.Children)
                {
                    if (predicate(filter, child) || CollectMatchingChildren(child, filter, predicate, new List<ElTreeNode>()))
                    {
                        AddMatched(child, depth + 1);
                    }
                }
            }
        }

        Walk(nodes, 0);
        return result;
    }

    private static bool CollectMatchingChildren(
        ElTreeNode node,
        string filter,
        Func<string, ElTreeNode, bool> predicate,
        List<ElTreeNode> matched)
    {
        var found = false;
        foreach (var child in node.Children)
        {
            if (predicate(filter, child) || CollectMatchingChildren(child, filter, predicate, matched))
            {
                matched.Add(child);
                found = true;
            }
        }

        return found;
    }

    private void OnFilterPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Down && _listBox is not null)
        {
            _listBox.Focus();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            IsDropDownOpen = false;
            e.Handled = true;
        }
    }

    private void OnListMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        var source = e.OriginalSource as DependencyObject;
        var node = FindNode(source);
        if (node is null)
        {
            return;
        }

        if (FindNamedAncestor(source, "Expander", node) is not null)
        {
            _ = ToggleExpandAsync(node);
            e.Handled = true;
            return;
        }

        if (ShowCheckbox)
        {
            ToggleCheck(node);
            e.Handled = true;
            return;
        }

        if (ExpandOnClickNode && node.HasChildren)
        {
            _ = ToggleExpandAsync(node);
            e.Handled = true;
            return;
        }

        _ = ActivateNodeAsync(node);
        e.Handled = true;
    }

    private void ToggleCheck(ElTreeNode node)
    {
        if (node.IsDisabled)
        {
            return;
        }

        if (node.Data is CreateNodeMarker)
        {
            if (!Multiple)
            {
                var value = node.EffectiveValue;
                SetCurrentValue(SelectedValueProperty, Equals(SelectedValue, value) ? null : value);
                ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
                if (_listBox is not null)
                {
                    RebuildPanel();
                }

                return;
            }

            var created = new List<object?>();
            if (SelectedValues is not null)
            {
                foreach (var selected in SelectedValues)
                {
                    created.Add(selected);
                }
            }
            if (created.Any(v => Equals(v, node.EffectiveValue)))
            {
                created.RemoveAll(v => Equals(v, node.EffectiveValue));
            }
            else
            {
                if (MultipleLimit > 0 && created.Count >= MultipleLimit)
                {
                    return;
                }

                created.Add(node.EffectiveValue);
            }

            SetCurrentValue(SelectedValuesProperty, created);
            ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
            if (_listBox is not null)
            {
                RebuildPanel();
            }

            return;
        }

        if (!Multiple)
        {
            var value = node.EffectiveValue;
            SetCurrentValue(SelectedValueProperty, Equals(SelectedValue, value) ? null : value);
            ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
            if (_listBox is not null)
            {
                RebuildPanel();
            }

            return;
        }

        var list = new List<object?>();
        if (SelectedValues is not null)
        {
            foreach (var item in SelectedValues)
            {
                list.Add(item);
            }
        }

        if (CheckStrictly)
        {
            bool removed;
            if (list.Any(v => Equals(v, node.EffectiveValue)))
            {
                list.RemoveAll(v => Equals(v, node.EffectiveValue));
                removed = true;
            }
            else
            {
                removed = false;
                if (MultipleLimit > 0 && list.Count >= MultipleLimit)
                {
                    return;
                }

                list.Add(node.EffectiveValue);
            }

            node.IsChecked = !removed;
        }
        else
        {
            var next = !node.IsChecked;
            var previous = new List<object?>(list);
            ElTreeData.SetChecked(node, next, cascade: true);
            ElTreeData.RecomputeCheckStates(Nodes);
            list = ElTreeData.GetCheckedValues(Nodes).Where(v => v is not null).ToList();
            if (MultipleLimit > 0 && next && list.Count > MultipleLimit)
            {
                ElTreeData.SetChecked(node, false, cascade: true);
                ElTreeData.RecomputeCheckStates(Nodes);
                list = previous;
            }
        }

        SetCurrentValue(SelectedValuesProperty, list);
        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
        if (_listBox is not null)
        {
            RebuildPanel();
        }
    }

    private void OnListPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (_listBox?.SelectedItem is not ElTreeNode node)
        {
            if (e.Key == Key.Escape)
            {
                IsDropDownOpen = false;
                e.Handled = true;
            }

            return;
        }

        switch (e.Key)
        {
            case Key.Enter:
            case Key.Space:
                if (ShowCheckbox)
                {
                    ToggleCheck(node);
                }
                else
                {
                    _ = ActivateNodeAsync(node);
                }

                e.Handled = true;
                break;
            case Key.Right:
                if (node.HasChildren && !node.IsExpanded)
                {
                    _ = ToggleExpandAsync(node);
                }

                e.Handled = true;
                break;
            case Key.Left:
                if (node.HasChildren && node.IsExpanded)
                {
                    _ = ToggleExpandAsync(node);
                }

                e.Handled = true;
                break;
            case Key.Escape:
                IsDropDownOpen = false;
                e.Handled = true;
                break;
        }
    }

    private async Task ToggleExpandAsync(ElTreeNode node)
    {
        if (!node.HasChildren)
        {
            return;
        }

        if (node.IsExpanded)
        {
            node.IsExpanded = false;
        }
        else
        {
            if (Accordion)
            {
                var siblings = FindSiblingCollection(Nodes, node);
                if (siblings is not null)
                {
                    foreach (var sibling in siblings)
                    {
                        if (!ReferenceEquals(sibling, node))
                        {
                            sibling.IsExpanded = false;
                        }
                    }
                }
            }

            await ElTreeData.ExpandAsync(node, LoadChildren).ConfigureAwait(true);
        }

        if (_listBox is not null)
        {
            RebuildPanel();
        }
    }

    private static IList<ElTreeNode>? FindSiblingCollection(IEnumerable<ElTreeNode> nodes, ElTreeNode target)
    {
        if (nodes is IList<ElTreeNode> list && list.Contains(target))
        {
            return list;
        }

        foreach (var node in nodes)
        {
            if (node.Children.Contains(target))
            {
                return node.Children;
            }

            var nested = FindSiblingCollection(node.Children, target);
            if (nested is not null)
            {
                return nested;
            }
        }

        return null;
    }

    private async Task ActivateNodeAsync(ElTreeNode node)
    {
        if (node.IsDisabled)
        {
            return;
        }

        if (node.Data is CreateNodeMarker)
        {
            if (Multiple)
            {
                ToggleMultiple(node.EffectiveValue);
                if (_listBox is not null)
                {
                    RebuildPanel();
                }

                return;
            }

            SetCurrentValue(SelectedValueProperty, node.EffectiveValue);
            ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
            IsDropDownOpen = false;
            await Task.CompletedTask;
            return;
        }

        if (Multiple)
        {
            ToggleMultiple(node.EffectiveValue);
            if (_listBox is not null)
            {
                RebuildPanel();
            }

            return;
        }

        SetCurrentValue(SelectedValueProperty, node.EffectiveValue);
        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
        IsDropDownOpen = false;
        await Task.CompletedTask;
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
            if (MultipleLimit > 0 && list.Count >= MultipleLimit)
            {
                return;
            }

            list.Add(value);
        }

        SetCurrentValue(SelectedValuesProperty, list);
        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
    }

    private static ElTreeNode? FindNode(DependencyObject? source)
    {
        var node = source;
        while (node is not null && node is not ListBoxItem)
        {
            node = VisualTreeHelper.GetParent(node);
        }

        return node is ListBoxItem { DataContext: ElTreeNode treeNode } ? treeNode : null;
    }

    private static FrameworkElement? FindNamedAncestor(DependencyObject? source, string name, ElTreeNode stopAtNode)
    {
        var node = source;
        while (node is not null)
        {
            if (node is FrameworkElement element && string.Equals(element.Name, name, StringComparison.Ordinal))
            {
                return element;
            }

            if (node is ListBoxItem { DataContext: ElTreeNode current } && ReferenceEquals(current, stopAtNode))
            {
                return null;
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
