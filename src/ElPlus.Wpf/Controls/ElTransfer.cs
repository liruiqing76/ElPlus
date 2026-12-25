using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>
/// Element Plus 风格穿梭框。用法：
/// <c>&lt;el:ElTransfer ItemsSource="{Binding People}" TargetValues="{Binding Selected}" DisplayMemberPath="Name" ValueMemberPath="Id" /&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>el-transfer</c>：左右两个列表（各自基于 <see cref="VirtualizingStackPanel"/> 虚拟化）、
/// 勾选后通过中间四个按钮单条 / 全部移动、可选过滤（<see cref="Filterable"/>）、禁用项、
/// 标题与计数（<see cref="LeftTitle"/> / <see cref="RightTitle"/> / <see cref="LeftCountText"/> / <see cref="RightCountText"/>）、
/// 双向 <see cref="TargetValues"/> 与 <see cref="Change"/> 事件。
/// </para>
/// </summary>
[TemplatePart(Name = PartLeftList, Type = typeof(ListBox))]
[TemplatePart(Name = PartRightList, Type = typeof(ListBox))]
[TemplatePart(Name = PartToRight, Type = typeof(Button))]
[TemplatePart(Name = PartAllRight, Type = typeof(Button))]
[TemplatePart(Name = PartToLeft, Type = typeof(Button))]
[TemplatePart(Name = PartAllLeft, Type = typeof(Button))]
[TemplatePart(Name = PartLeftFilter, Type = typeof(TextBox))]
[TemplatePart(Name = PartRightFilter, Type = typeof(TextBox))]
public class ElTransfer : Control
{
    /// <summary>左侧列表部件名。</summary>
    public const string PartLeftList = "PART_LeftList";

    /// <summary>右侧列表部件名。</summary>
    public const string PartRightList = "PART_RightList";

    /// <summary>「移到右侧」按钮部件名。</summary>
    public const string PartToRight = "PART_ToRight";

    /// <summary>「全部移到右侧」按钮部件名。</summary>
    public const string PartAllRight = "PART_AllRight";

    /// <summary>「移到左侧」按钮部件名。</summary>
    public const string PartToLeft = "PART_ToLeft";

    /// <summary>「全部移到左侧」按钮部件名。</summary>
    public const string PartAllLeft = "PART_AllLeft";

    /// <summary>左侧过滤输入框部件名。</summary>
    public const string PartLeftFilter = "PART_LeftFilter";

    /// <summary>右侧过滤输入框部件名。</summary>
    public const string PartRightFilter = "PART_RightFilter";

    private static readonly DependencyPropertyKey LeftCountTextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(LeftCountText),
        typeof(string),
        typeof(ElTransfer),
        new FrameworkPropertyMetadata("0/0"));

    private static readonly DependencyPropertyKey RightCountTextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(RightCountText),
        typeof(string),
        typeof(ElTransfer),
        new FrameworkPropertyMetadata("0/0"));

    private readonly List<ElTransferItem> _allEntries = new();
    private readonly HashSet<ElTransferItem> _hookedEntries = new();
    private INotifyCollectionChanged? _observedSource;
    private ListBox? _leftList;
    private ListBox? _rightList;
    private Button? _toRight;
    private Button? _allRight;
    private Button? _toLeft;
    private Button? _allLeft;
    private TextBox? _leftFilter;
    private TextBox? _rightFilter;
    private string _leftFilterText = string.Empty;
    private string _rightFilterText = string.Empty;
    private bool _suppressTargetRebuild;

    static ElTransfer()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElTransfer), new FrameworkPropertyMetadata(typeof(ElTransfer)));
    }

    /// <summary>初始化穿梭框。</summary>
    public ElTransfer()
    {
        LeftItems.CollectionChanged += OnVisibleItemsChanged;
        RightItems.CollectionChanged += OnVisibleItemsChanged;
    }

    /// <summary>左侧当前显示的条目集合（已应用目标筛选与过滤）。</summary>
    public ObservableCollection<ElTransferItem> LeftItems { get; } = new();

    /// <summary>右侧当前显示的条目集合（已应用目标筛选与过滤）。</summary>
    public ObservableCollection<ElTransferItem> RightItems { get; } = new();

    /// <summary>源数据集合（元素可以是 <see cref="ElTransferItem"/>，也可以是配合 <see cref="DisplayMemberPath"/> / <see cref="ValueMemberPath"/> 的任意对象）；实现 <see cref="INotifyCollectionChanged"/> 时自动监听增删并刷新。</summary>
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
        nameof(ItemsSource),
        typeof(IEnumerable),
        typeof(ElTransfer),
        new FrameworkPropertyMetadata(null, OnItemsSourceChanged));

    /// <summary>条目显示文本的属性路径（源数据为普通对象时使用），默认 null。</summary>
    public static readonly DependencyProperty DisplayMemberPathProperty = DependencyProperty.Register(
        nameof(DisplayMemberPath),
        typeof(string),
        typeof(ElTransfer),
        new FrameworkPropertyMetadata(null, OnSourceChanged));

    /// <summary>条目唯一键的属性路径（源数据为普通对象时使用），默认 null（以对象本身为键）。</summary>
    public static readonly DependencyProperty ValueMemberPathProperty = DependencyProperty.Register(
        nameof(ValueMemberPath),
        typeof(string),
        typeof(ElTransfer),
        new FrameworkPropertyMetadata(null, OnSourceChanged));

    /// <summary>条目禁用状态的属性路径（源数据为普通对象时使用），默认 null（不禁用）。</summary>
    public static readonly DependencyProperty DisabledMemberPathProperty = DependencyProperty.Register(
        nameof(DisabledMemberPath),
        typeof(string),
        typeof(ElTransfer),
        new FrameworkPropertyMetadata(null, OnSourceChanged));

    /// <summary>右侧（目标）条目的键集合（双向绑定默认开启），默认 null 视为空集合。</summary>
    public static readonly DependencyProperty TargetValuesProperty = DependencyProperty.Register(
        nameof(TargetValues),
        typeof(IList),
        typeof(ElTransfer),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnTargetValuesChanged));

    /// <summary>左侧标题，默认“列表 1”。</summary>
    public static readonly DependencyProperty LeftTitleProperty = DependencyProperty.Register(
        nameof(LeftTitle),
        typeof(string),
        typeof(ElTransfer),
        new FrameworkPropertyMetadata("列表 1"));

    /// <summary>右侧标题，默认“列表 2”。</summary>
    public static readonly DependencyProperty RightTitleProperty = DependencyProperty.Register(
        nameof(RightTitle),
        typeof(string),
        typeof(ElTransfer),
        new FrameworkPropertyMetadata("列表 2"));

    /// <summary>是否显示左右过滤输入框，默认 false。</summary>
    public static readonly DependencyProperty FilterableProperty = DependencyProperty.Register(
        nameof(Filterable),
        typeof(bool),
        typeof(ElTransfer),
        new FrameworkPropertyMetadata(false));

    /// <summary>过滤输入框占位文本，默认“请输入搜索内容”。</summary>
    public static readonly DependencyProperty FilterPlaceholderProperty = DependencyProperty.Register(
        nameof(FilterPlaceholder),
        typeof(string),
        typeof(ElTransfer),
        new FrameworkPropertyMetadata("请输入搜索内容"));

    /// <summary>自定义过滤回调（参数为条目与过滤文本，返回 true 表示匹配），默认 null。</summary>
    public static readonly DependencyProperty FilterMethodProperty = DependencyProperty.Register(
        nameof(FilterMethod),
        typeof(Func<ElTransferItem, string, bool>),
        typeof(ElTransfer),
        new FrameworkPropertyMetadata(null, OnSourceChanged));

    /// <summary>四个移动按钮的文本（顺序：移入右、全部移入右、移入左、全部移入左），默认 null（使用内置文本）。</summary>
    public static readonly DependencyProperty ButtonTextsProperty = DependencyProperty.Register(
        nameof(ButtonTexts),
        typeof(IList<string>),
        typeof(ElTransfer),
        new FrameworkPropertyMetadata(null, OnButtonTextsChanged));

    /// <summary>条目显示文本格式化回调（参数为条目，返回显示文本），默认 null。</summary>
    public static readonly DependencyProperty FormatProperty = DependencyProperty.Register(
        nameof(Format),
        typeof(Func<ElTransferItem, string>),
        typeof(ElTransfer),
        new FrameworkPropertyMetadata(null, OnSourceChanged));

    /// <summary>右侧（目标）条目排序方式，默认 <see cref="ElTransferTargetOrder.Original"/>。</summary>
    public static readonly DependencyProperty TargetOrderProperty = DependencyProperty.Register(
        nameof(TargetOrder),
        typeof(ElTransferTargetOrder),
        typeof(ElTransfer),
        new FrameworkPropertyMetadata(ElTransferTargetOrder.Original, OnSourceChanged));

    /// <summary>自定义条目模板（数据上下文为 <see cref="ElTransferItem"/>），默认 null。</summary>
    public static readonly DependencyProperty ItemTemplateProperty = DependencyProperty.Register(
        nameof(ItemTemplate),
        typeof(DataTemplate),
        typeof(ElTransfer),
        new FrameworkPropertyMetadata(null, OnItemTemplateChanged));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElTransfer), OnSizeChanged);

    /// <summary>左侧计数文本（如 “3/5”，只读）。</summary>
    public static readonly DependencyProperty LeftCountTextProperty = LeftCountTextPropertyKey.DependencyProperty;

    /// <summary>右侧计数文本（只读）。</summary>
    public static readonly DependencyProperty RightCountTextProperty = RightCountTextPropertyKey.DependencyProperty;

    /// <summary>源数据集合；实现 <see cref="INotifyCollectionChanged"/> 时自动监听增删并刷新，默认 null。</summary>
    public IEnumerable? ItemsSource
    {
        get => (IEnumerable?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    /// <summary>条目显示文本属性路径，默认 null。</summary>
    public string? DisplayMemberPath
    {
        get => (string?)GetValue(DisplayMemberPathProperty);
        set => SetValue(DisplayMemberPathProperty, value);
    }

    /// <summary>条目唯一键属性路径，默认 null。</summary>
    public string? ValueMemberPath
    {
        get => (string?)GetValue(ValueMemberPathProperty);
        set => SetValue(ValueMemberPathProperty, value);
    }

    /// <summary>条目禁用状态属性路径（源数据为普通对象时使用），默认 null。</summary>
    public string? DisabledMemberPath
    {
        get => (string?)GetValue(DisabledMemberPathProperty);
        set => SetValue(DisabledMemberPathProperty, value);
    }

    /// <summary>右侧条目的键集合，默认 null。</summary>
    public IList? TargetValues
    {
        get => (IList?)GetValue(TargetValuesProperty);
        set => SetValue(TargetValuesProperty, value);
    }

    /// <summary>左侧标题，默认“列表 1”。</summary>
    public string LeftTitle
    {
        get => ElLocale.ReadDefaultText(this, LeftTitleProperty, "el.transfer.leftTitle");
        set => SetValue(LeftTitleProperty, value);
    }

    /// <summary>右侧标题，默认“列表 2”。</summary>
    public string RightTitle
    {
        get => ElLocale.ReadDefaultText(this, RightTitleProperty, "el.transfer.rightTitle");
        set => SetValue(RightTitleProperty, value);
    }

    /// <summary>是否显示过滤输入框，默认 false。</summary>
    public bool Filterable
    {
        get => (bool)GetValue(FilterableProperty);
        set => SetValue(FilterableProperty, value);
    }

    /// <summary>过滤输入框占位文本，默认“请输入搜索内容”。</summary>
    public string FilterPlaceholder
    {
        get => ElLocale.ReadDefaultText(this, FilterPlaceholderProperty, "el.transfer.filterPlaceholder");
        set => SetValue(FilterPlaceholderProperty, value);
    }

    /// <summary>自定义过滤回调，默认 null。</summary>
    public Func<ElTransferItem, string, bool>? FilterMethod
    {
        get => (Func<ElTransferItem, string, bool>?)GetValue(FilterMethodProperty);
        set => SetValue(FilterMethodProperty, value);
    }

    /// <summary>四个移动按钮的文本（移入右、全部移入右、移入左、全部移入左），默认 null。</summary>
    public IList<string>? ButtonTexts
    {
        get => (IList<string>?)GetValue(ButtonTextsProperty);
        set => SetValue(ButtonTextsProperty, value);
    }

    /// <summary>条目显示文本格式化回调，默认 null。</summary>
    public Func<ElTransferItem, string>? Format
    {
        get => (Func<ElTransferItem, string>?)GetValue(FormatProperty);
        set => SetValue(FormatProperty, value);
    }

    /// <summary>右侧条目排序方式，默认按源数据顺序。</summary>
    public ElTransferTargetOrder TargetOrder
    {
        get => (ElTransferTargetOrder)GetValue(TargetOrderProperty);
        set => SetValue(TargetOrderProperty, value);
    }

    /// <summary>自定义条目模板，默认 null。</summary>
    public DataTemplate? ItemTemplate
    {
        get => (DataTemplate?)GetValue(ItemTemplateProperty);
        set => SetValue(ItemTemplateProperty, value);
    }

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域。</summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <summary>左侧计数文本（只读）。</summary>
    public string LeftCountText => (string?)GetValue(LeftCountTextProperty) ?? "0/0";

    /// <summary>右侧计数文本（只读）。</summary>
    public string RightCountText => (string?)GetValue(RightCountTextProperty) ?? "0/0";

    /// <summary>用户通过按钮移动条目后触发。</summary>
    public event EventHandler? Change;

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        DetachParts();
        base.OnApplyTemplate();
        ElLocale.ApplyDefaultText(this, LeftTitleProperty, "el.transfer.leftTitle");
        ElLocale.ApplyDefaultText(this, RightTitleProperty, "el.transfer.rightTitle");
        ElLocale.ApplyDefaultText(this, FilterPlaceholderProperty, "el.transfer.filterPlaceholder");

        _leftList = GetTemplateChild(PartLeftList) as ListBox;
        _rightList = GetTemplateChild(PartRightList) as ListBox;
        _toRight = GetTemplateChild(PartToRight) as Button;
        _allRight = GetTemplateChild(PartAllRight) as Button;
        _toLeft = GetTemplateChild(PartToLeft) as Button;
        _allLeft = GetTemplateChild(PartAllLeft) as Button;
        _leftFilter = GetTemplateChild(PartLeftFilter) as TextBox;
        _rightFilter = GetTemplateChild(PartRightFilter) as TextBox;

        if (_toRight is not null)
        {
            _toRight.Click += OnToRightClick;
        }

        if (_allRight is not null)
        {
            _allRight.Click += OnAllRightClick;
        }

        if (_toLeft is not null)
        {
            _toLeft.Click += OnToLeftClick;
        }

        if (_allLeft is not null)
        {
            _allLeft.Click += OnAllLeftClick;
        }

        if (_leftFilter is not null)
        {
            _leftFilter.TextChanged += OnLeftFilterTextChanged;
        }

        if (_rightFilter is not null)
        {
            _rightFilter.TextChanged += OnRightFilterTextChanged;
        }

        ApplyButtonTexts();
        ApplyItemTemplates();
        ApplySize();
        RebuildEntries();
        RebuildLists();
    }

    private static void OnButtonTextsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElTransfer)d).ApplyButtonTexts();

    private static void OnItemTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElTransfer)d).ApplyItemTemplates();

    private void ApplyButtonTexts()
    {
        var defaults = new[] { ">", ">>", "<", "<<" };
        var texts = ButtonTexts;
        SetButtonText(_toRight, texts is not null && texts.Count > 0 ? texts[0] : defaults[0]);
        SetButtonText(_allRight, texts is not null && texts.Count > 1 ? texts[1] : defaults[1]);
        SetButtonText(_toLeft, texts is not null && texts.Count > 2 ? texts[2] : defaults[2]);
        SetButtonText(_allLeft, texts is not null && texts.Count > 3 ? texts[3] : defaults[3]);
    }

    private static void SetButtonText(Button? button, string text)
    {
        if (button is not null)
        {
            button.Content = text;
        }
    }

    private void ApplyItemTemplates()
    {
        var template = ItemTemplate ?? TryFindResource("ElTransferItemTemplate") as DataTemplate;
        if (_leftList is not null)
        {
            _leftList.ItemTemplate = template;
        }

        if (_rightList is not null)
        {
            _rightList.ItemTemplate = template;
        }
    }

    private static void OnSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElTransfer)d).ApplySize();

    private void ApplySize()
    {
        var size = ElSizeScope.GetEffectiveSize(this);
        var key = size switch
        {
            ElSize.Small => "ElFontSizeExtraSmall",
            ElSize.Large => "ElFontSizeMedium",
            _ => "ElTransferItemFontSize",
        };
        if (TryFindResource(key) is double fontSize)
        {
            if (_leftList is not null)
            {
                _leftList.FontSize = fontSize;
            }

            if (_rightList is not null)
            {
                _rightList.FontSize = fontSize;
            }
        }
    }

    /// <inheritdoc />
    protected override void OnInitialized(EventArgs e)
    {
        base.OnInitialized(e);
        RebuildEntries();
    }

    private void DetachParts()
    {
        if (_toRight is not null)
        {
            _toRight.Click -= OnToRightClick;
        }

        if (_allRight is not null)
        {
            _allRight.Click -= OnAllRightClick;
        }

        if (_toLeft is not null)
        {
            _toLeft.Click -= OnToLeftClick;
        }

        if (_allLeft is not null)
        {
            _allLeft.Click -= OnAllLeftClick;
        }

        if (_leftFilter is not null)
        {
            _leftFilter.TextChanged -= OnLeftFilterTextChanged;
        }

        if (_rightFilter is not null)
        {
            _rightFilter.TextChanged -= OnRightFilterTextChanged;
        }
    }

    private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var transfer = (ElTransfer)d;
        transfer.ObserveSource(e.NewValue);
        transfer.RebuildEntries();
        transfer.RebuildLists();
    }

    private static void OnSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var transfer = (ElTransfer)d;
        transfer.RebuildEntries();
        transfer.RebuildLists();
    }

    private void ObserveSource(object? value)
    {
        if (_observedSource is not null)
        {
            _observedSource.CollectionChanged -= OnSourceCollectionChanged;
            _observedSource = null;
        }

        if (value is INotifyCollectionChanged observable)
        {
            _observedSource = observable;
            observable.CollectionChanged += OnSourceCollectionChanged;
        }
    }

    private void OnSourceCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        RebuildEntries();
        RebuildLists();
    }

    private static void OnTargetValuesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var transfer = (ElTransfer)d;
        if (transfer._suppressTargetRebuild)
        {
            return;
        }

        transfer.RebuildLists();
    }

    private void RebuildEntries()
    {
        foreach (var entry in _hookedEntries)
        {
            entry.PropertyChanged -= OnEntryPropertyChanged;
        }

        _hookedEntries.Clear();
        _allEntries.Clear();

        if (ItemsSource is not null)
        {
            foreach (var item in ItemsSource)
            {
                if (item is null)
                {
                    continue;
                }

                ElTransferItem entry;
                if (item is ElTransferItem existing)
                {
                    entry = existing;
                    entry.Key ??= entry.Label;
                }
                else
                {
                    var resolvedKey = string.IsNullOrWhiteSpace(ValueMemberPath)
                        ? ElFormValueHelper.NotFound
                        : ElFormValueHelper.ResolvePath(item, ValueMemberPath);
                    var resolvedLabel = string.IsNullOrWhiteSpace(DisplayMemberPath)
                        ? ElFormValueHelper.NotFound
                        : ElFormValueHelper.ResolvePath(item, DisplayMemberPath);
                    var resolvedDisabled = string.IsNullOrWhiteSpace(DisabledMemberPath)
                        ? ElFormValueHelper.NotFound
                        : ElFormValueHelper.ResolvePath(item, DisabledMemberPath);
                    entry = new ElTransferItem
                    {
                        Key = ReferenceEquals(resolvedKey, ElFormValueHelper.NotFound) ? item : resolvedKey,
                        Label = ReferenceEquals(resolvedLabel, ElFormValueHelper.NotFound)
                            ? item.ToString() ?? string.Empty
                            : resolvedLabel?.ToString() ?? string.Empty,
                        Disabled = resolvedDisabled is true,
                        Data = item,
                    };
                }

                entry.PropertyChanged += OnEntryPropertyChanged;
                _hookedEntries.Add(entry);
                _allEntries.Add(entry);
            }
        }

        RebuildLists();
    }

    private void OnEntryPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ElTransferItem.IsChecked))
        {
            UpdateButtonStates();
        }
    }

    private void RebuildLists()
    {
        var targetKeys = new List<object?>();
        if (TargetValues is not null)
        {
            foreach (var value in TargetValues)
            {
                targetKeys.Add(value);
            }
        }

        foreach (var entry in _allEntries)
        {
            entry.DisplayLabel = Format is null ? entry.Label : Format(entry);
        }

        var leftFilter = _leftFilterText.Trim();
        var rightFilter = _rightFilterText.Trim();
        LeftItems.Clear();
        RightItems.Clear();
        var leftTotal = 0;
        var rightTotal = 0;
        var entryByKey = new Dictionary<object, ElTransferItem>();
        foreach (var entry in _allEntries)
        {
            if (entry.Key is not null && !entryByKey.ContainsKey(entry.Key))
            {
                entryByKey.Add(entry.Key, entry);
            }
        }

        var orderedRight = new List<ElTransferItem>();
        if (TargetOrder == ElTransferTargetOrder.Original)
        {
            foreach (var entry in _allEntries)
            {
                if (targetKeys.Any(k => Equals(k, entry.Key)))
                {
                    orderedRight.Add(entry);
                }
            }
        }
        else
        {
            var keys = TargetOrder == ElTransferTargetOrder.Unshift ? targetKeys.AsEnumerable().Reverse() : targetKeys;
            foreach (var key in keys)
            {
                if (key is not null && entryByKey.TryGetValue(key, out var entry) && !orderedRight.Contains(entry))
                {
                    orderedRight.Add(entry);
                }
            }
        }

        foreach (var entry in orderedRight)
        {
            rightTotal++;
            var matched = rightFilter.Length == 0
                || (FilterMethod is not null
                    ? FilterMethod(entry, rightFilter)
                    : entry.DisplayLabel.Contains(rightFilter, StringComparison.OrdinalIgnoreCase));
            if (matched)
            {
                RightItems.Add(entry);
            }
        }

        foreach (var entry in _allEntries)
        {
            if (orderedRight.Contains(entry))
            {
                continue;
            }

            leftTotal++;
            var matched = leftFilter.Length == 0
                || (FilterMethod is not null
                    ? FilterMethod(entry, leftFilter)
                    : entry.DisplayLabel.Contains(leftFilter, StringComparison.OrdinalIgnoreCase));
            if (matched)
            {
                LeftItems.Add(entry);
            }
        }

        var total = _allEntries.Count;
        SetValue(LeftCountTextPropertyKey, $"{leftTotal}/{total}");
        SetValue(RightCountTextPropertyKey, $"{rightTotal}/{total}");
        UpdateButtonStates();
    }

    private void UpdateButtonStates()
    {
        if (_toRight is not null)
        {
            _toRight.IsEnabled = LeftItems.Any(i => i.IsChecked && !i.Disabled);
        }

        if (_allRight is not null)
        {
            _allRight.IsEnabled = LeftItems.Any(i => !i.Disabled);
        }

        if (_toLeft is not null)
        {
            _toLeft.IsEnabled = RightItems.Any(i => i.IsChecked && !i.Disabled);
        }

        if (_allLeft is not null)
        {
            _allLeft.IsEnabled = RightItems.Any(i => !i.Disabled);
        }
    }

    private void OnLeftFilterTextChanged(object sender, TextChangedEventArgs e)
    {
        _leftFilterText = _leftFilter?.Text ?? string.Empty;
        RebuildLists();
    }

    private void OnRightFilterTextChanged(object sender, TextChangedEventArgs e)
    {
        _rightFilterText = _rightFilter?.Text ?? string.Empty;
        RebuildLists();
    }

    private void OnToRightClick(object sender, RoutedEventArgs e) =>
        Move(LeftItems.Where(i => i.IsChecked && !i.Disabled).Select(i => i.Key), toRight: true, all: false);

    private void OnAllRightClick(object sender, RoutedEventArgs e) =>
        Move(LeftItems.Where(i => !i.Disabled).Select(i => i.Key), toRight: true, all: true);

    private void OnToLeftClick(object sender, RoutedEventArgs e) =>
        Move(RightItems.Where(i => i.IsChecked && !i.Disabled).Select(i => i.Key), toRight: false, all: false);

    private void OnAllLeftClick(object sender, RoutedEventArgs e) =>
        Move(RightItems.Where(i => !i.Disabled).Select(i => i.Key), toRight: false, all: true);

    private void Move(IEnumerable<object?> keys, bool toRight, bool all)
    {
        var keyList = keys.ToList();
        if (keyList.Count == 0)
        {
            return;
        }

        foreach (var entry in _allEntries)
        {
            if (keyList.Any(key => Equals(key, entry.Key)))
            {
                entry.IsChecked = false;
            }
        }

        if (TargetValues is { } current && !current.IsReadOnly && !current.IsFixedSize)
        {
            // 原地修改宿主提供的受控列表，保持引用不变（TwoWay 绑定与持有引用的调用方都能感知）
            if (toRight)
            {
                foreach (var key in keyList)
                {
                    if (!current.Cast<object?>().Any(k => Equals(k, key)))
                    {
                        current.Add(key);
                    }
                }
            }
            else
            {
                for (var i = current.Count - 1; i >= 0; i--)
                {
                    if (keyList.Any(key => Equals(key, current[i])))
                    {
                        current.RemoveAt(i);
                    }
                }
            }
        }
        else
        {
            var target = new List<object?>();
            if (TargetValues is not null)
            {
                foreach (var value in TargetValues)
                {
                    target.Add(value);
                }
            }

            if (toRight)
            {
                foreach (var key in keyList)
                {
                    if (!target.Any(k => Equals(k, key)))
                    {
                        target.Add(key);
                    }
                }
            }
            else
            {
                target.RemoveAll(k => keyList.Any(key => Equals(key, k)));
            }

            _suppressTargetRebuild = true;
            try
            {
                SetCurrentValue(TargetValuesProperty, target);
            }
            finally
            {
                _suppressTargetRebuild = false;
            }
        }

        RebuildLists();
        Change?.Invoke(this, EventArgs.Empty);
    }

    private void OnVisibleItemsChanged(object? sender, NotifyCollectionChangedEventArgs e) => UpdateButtonStates();
}
