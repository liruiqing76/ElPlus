using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 下拉选择框，对应 Element Plus 的 <c>el-select</c>。
/// 下拉浮层经 <see cref="ElWinOverlayManager"/> 统一创建，支持同宽对齐、空间不足自动上翻、
/// 点击外部 / Esc 关闭、键盘上下导航与清除。
/// </summary>
public partial class ElSelect : ElControlBase, IElWinFormControl
{
    private readonly List<ElOption> _items = new();
    private int _selectedIndex = -1;
    private string _placeholder = string.Empty;
    private bool _clearable;
    private bool _invalid;
    private bool _dropdownOpen;
    private SelectDropdownList? _activeList;
    private RectangleF _clearRect;
    private bool _initialCaptured;
    private int _initialIndex = -1;
    private readonly List<ElOption> _initialSelectedOptions = new();
    private bool _multiple;
    private readonly List<ElOption> _selectedOptions = new();
    private int _multipleLimit;
    private bool _filterable;
    private string _filterText = string.Empty;
    private string _emptyText = string.Empty;
    private string _noMatchText = string.Empty;
    private string _loadingText = string.Empty;
    private bool _loading;
    private bool _remote;
    private Func<string, CancellationToken, Task<IReadOnlyList<ElOption>>>? _remoteMethod;
    private bool _allowCreate;
    private bool _collapseTags;
    private int _maxCollapseTags;
    private bool _persistent;
    private bool _automaticDropdown = true;
    private bool _defaultFirstOption;
    private bool _fitInputWidth = true;
    private string _prefixIcon = string.Empty;
    private string _suffixIcon = string.Empty;
    private Func<ElOption, string>? _displayMemberPath;
    private Func<ElOption, object?>? _valueMemberPath;
    private string _tagType = "Info";
    private RectangleF[] _tagRects = Array.Empty<RectangleF>();
    private bool _suppressRefresh;
    private CancellationTokenSource? _remoteCts;
    private string _selectedDisplayText = string.Empty;
    private TextBox? _filterBox;
    private string _clearIcon = "×";
    private bool _reserveKeyword;
    private Func<ElOption, object?>? _valueKey;

    /// <summary>初始化下拉选择框。</summary>
    public ElSelect()
    {
        Size = new Size(220, 32);
        AccessibleRole = AccessibleRole.ComboBox;
        MouseWheel += OnSelectMouseWheel;
    }

    /// <summary>选项列表。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IList<ElOption> Items => _items;

    /// <summary>直接配置的选项集合，与 <see cref="Items"/> 等价；对齐 WPF ElSelect.Options。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IList<ElOption> Options => _items;

    /// <summary>当前选中索引，-1 表示未选中，默认 -1；越界值按 -1 处理。</summary>
    [DefaultValue(-1)]
    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            var normalized = value >= 0 && value < _items.Count ? value : -1;
            if (_selectedIndex == normalized)
            {
                return;
            }

            _selectedIndex = normalized;
            Invalidate();
            NotifyAccessibilitySelectionChanged(normalized);
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>当前选中项；未选中时为 null。</summary>
    [Browsable(false)]
    public ElOption? SelectedItem => _selectedIndex >= 0 && _selectedIndex < _items.Count ? _items[_selectedIndex] : null;

    /// <summary>当前选中值；未选中时为 null。赋值会选中匹配的选项，匹配不到时清空选择。</summary>
    [DefaultValue(null)]
    public object? SelectedValue
    {
        get => SelectedItem?.EffectiveValue;
        set
        {
            var index = -1;
            for (var i = 0; i < _items.Count; i++)
            {
                if (Equals(_items[i].EffectiveValue, value))
                {
                    index = i;
                    break;
                }
            }

            SelectedIndex = index;
        }
    }

    /// <summary>是否多选，默认 false。</summary>
    [DefaultValue(false)]
    public bool Multiple
    {
        get => _multiple;
        set
        {
            if (_multiple == value)
            {
                return;
            }

            _multiple = value;
            if (value)
            {
                // 单选 → 多选：把当前单选结果迁移进多选集合，否则选中项会凭空消失。
                if (_selectedOptions.Count == 0 && _selectedIndex >= 0 && _selectedIndex < _items.Count)
                {
                    _selectedOptions.Add(_items[_selectedIndex]);
                }
            }
            else if (_selectedOptions.Count > 1)
            {
                var keep = _selectedOptions[0];
                _selectedOptions.Clear();
                _selectedOptions.Add(keep);
            }

            // 多选 → 单选：保留第一个选中项，同时把单选索引同步过去，让两个视图口径一致。
            if (!value && _selectedOptions.Count == 1)
            {
                _selectedIndex = _items.IndexOf(_selectedOptions[0]);
            }

            AccessibleRole = value ? AccessibleRole.List : AccessibleRole.ComboBox;
            Invalidate();
            RaiseSelectionChanged();
        }
    }

    /// <summary>多选时已选中的选项集合（按选中顺序）。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<ElOption> SelectedOptions => _selectedOptions;

    /// <summary>选中一个选项：单选时替换当前选择，多选时追加（已选则取消）。</summary>
    /// <param name="option">要选中的选项。</param>
    public void Select(ElOption option)
    {
        ElGuard.ThrowIfNull(option);
        if (!_items.Contains(option))
        {
            _items.Add(option);
        }

        CommitSelection(option);
    }

    /// <summary>按索引选中（单选语义），等价于设置 <see cref="SelectedIndex"/>。</summary>
    /// <param name="index">选项索引。</param>
    public void Select(int index) => SelectedIndex = index;

    /// <summary>批量选中（多选语义）。</summary>
    /// <param name="options">要选中的选项集合。</param>
    public void SelectRange(IEnumerable<ElOption> options)
    {
        ElGuard.ThrowIfNull(options);
        foreach (var option in options)
        {
            if (option is null || option.Disabled || _selectedOptions.Contains(option))
            {
                continue;
            }

            if (MultipleLimit > 0 && _selectedOptions.Count >= MultipleLimit)
            {
                break;
            }

            if (!_items.Contains(option))
            {
                _items.Add(option);
            }

            _selectedOptions.Add(option);
        }

        Invalidate();
        RaiseSelectionChanged();
    }

    /// <summary>多选时已选中的值集合。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<object?> SelectedValues =>
        _selectedOptions.Select(o => EffectiveValueOf(o)).ToList();

    /// <summary>多选时允许选中的最大数量；0 表示不限制，默认 0。</summary>
    [DefaultValue(0)]
    public int MultipleLimit
    {
        get => _multipleLimit;
        set
        {
            _multipleLimit = Math.Max(0, value);
            Invalidate();
        }
    }

    /// <summary>是否开启输入筛选，默认 false。</summary>
    [DefaultValue(false)]
    public bool Filterable
    {
        get => _filterable;
        set
        {
            if (_filterable == value)
            {
                return;
            }

            _filterable = value;
            EnsureFilterBox();
            LayoutFilterBox();
            Invalidate();
        }
    }

    /// <summary>当前筛选文本；设置后按 <see cref="FilterMethod"/> 或默认包含匹配过滤选项。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string FilterText
    {
        get => _filterText;
        set
        {
            var next = value ?? string.Empty;
            if (_filterText == next)
            {
                return;
            }

            _filterText = next;
            if (_filterBox is not null && _filterBox.Text != next)
            {
                _suppressRefresh = true;
                _filterBox.Text = next;
                _suppressRefresh = false;
            }

            _ = FilterTextChangedAsync();
        }
    }

    /// <summary>当前筛选是否非空。</summary>
    [Browsable(false)]
    public bool HasFilterText => !string.IsNullOrEmpty(_filterText);

    /// <summary>自定义筛选项方法；为 null 时使用不区分大小写的包含匹配。</summary>
    [Browsable(false)]
    [DefaultValue(null)]
    public Func<ElOption, string, bool>? FilterMethod { get; set; }

    /// <summary>无选项时的占位文本，默认取 <see cref="ElWinLocale"/> 对应文案（中文为“无数据”）。</summary>
    [DefaultValue("")]
    public string EmptyText
    {
        get => _emptyText.Length > 0 ? _emptyText : ElWinLocale.Current.NoDataText;
        set
        {
            _emptyText = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>筛选无结果时的占位文本，默认取 <see cref="ElWinLocale"/> 对应文案（中文为“无匹配数据”）。</summary>
    [DefaultValue("")]
    public string NoMatchText
    {
        get => _noMatchText.Length > 0 ? _noMatchText : ElWinLocale.Current.NoMatchText;
        set
        {
            _noMatchText = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>加载中的占位文本，默认取 <see cref="ElWinLocale"/> 对应文案（中文为“加载中”）。</summary>
    [DefaultValue("")]
    public string LoadingText
    {
        get => _loadingText.Length > 0 ? _loadingText : ElWinLocale.Current.LoadingText;
        set
        {
            _loadingText = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>是否处于加载状态，默认 false。</summary>
    [DefaultValue(false)]
    public bool Loading
    {
        get => _loading;
        set
        {
            _loading = value;
            Invalidate();
        }
    }

    /// <summary>是否远程搜索，默认 false；开启后筛选会调用 <see cref="RemoteMethod"/>。</summary>
    [DefaultValue(false)]
    public bool Remote
    {
        get => _remote;
        set => _remote = value;
    }

    /// <summary>远程搜索方法：参数为关键字，返回候选选项列表。</summary>
    [Browsable(false)]
    [DefaultValue(null)]
    public Func<string, CancellationToken, Task<IReadOnlyList<ElOption>>>? RemoteMethod
    {
        get => _remoteMethod;
        set => _remoteMethod = value;
    }

    /// <summary>是否允许创建新选项（筛选无匹配时回车创建），默认 false。</summary>
    [DefaultValue(false)]
    public bool AllowCreate
    {
        get => _allowCreate;
        set => _allowCreate = value;
    }

    /// <summary>多选时是否折叠超出的标签，默认 false。</summary>
    [DefaultValue(false)]
    public bool CollapseTags
    {
        get => _collapseTags;
        set
        {
            _collapseTags = value;
            Invalidate();
        }
    }

    /// <summary>折叠前最多显示的标签数量；0 表示全部折叠，默认 0。</summary>
    [DefaultValue(0)]
    public int MaxCollapseTags
    {
        get => _maxCollapseTags;
        set
        {
            _maxCollapseTags = Math.Max(0, value);
            Invalidate();
        }
    }

    /// <summary>下拉浮层是否常驻（关闭时不销毁），默认 false。</summary>
    [DefaultValue(false)]
    public bool Persistent
    {
        get => _persistent;
        set => _persistent = value;
    }

    /// <summary>是否在获得焦点时自动展开下拉，默认 true。</summary>
    [DefaultValue(true)]
    public bool AutomaticDropdown
    {
        get => _automaticDropdown;
        set => _automaticDropdown = value;
    }

    /// <summary>筛选无匹配时是否默认高亮第一个候选，默认 false。</summary>
    [DefaultValue(false)]
    public bool DefaultFirstOption
    {
        get => _defaultFirstOption;
        set => _defaultFirstOption = value;
    }

    /// <summary>下拉浮层宽度是否与控件同宽，默认 true。</summary>
    [DefaultValue(true)]
    public bool FitInputWidth
    {
        get => _fitInputWidth;
        set => _fitInputWidth = value;
    }

    /// <summary>前缀图标字形，默认空字符串。</summary>
    [DefaultValue("")]
    public string PrefixIcon
    {
        get => _prefixIcon;
        set
        {
            _prefixIcon = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>后缀图标字形，默认空字符串。</summary>
    [DefaultValue("")]
    public string SuffixIcon
    {
        get => _suffixIcon;
        set
        {
            _suffixIcon = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>选项显示文本投影；为 null 时使用 <see cref="ElOption.Label"/>。</summary>
    [Browsable(false)]
    [DefaultValue(null)]
    public Func<ElOption, string>? DisplayMemberPath
    {
        get => _displayMemberPath;
        set
        {
            _displayMemberPath = value;
            Invalidate();
        }
    }

    /// <summary>选项值投影；为 null 时使用 <see cref="ElOption.EffectiveValue"/>。</summary>
    [Browsable(false)]
    [DefaultValue(null)]
    public Func<ElOption, object?>? ValueMemberPath
    {
        get => _valueMemberPath;
        set
        {
            _valueMemberPath = value;
            Invalidate();
        }
    }

    /// <summary>多选标签的语义类型令牌名，默认“Info”。</summary>
    [DefaultValue("Info")]
    public string TagType
    {
        get => _tagType;
        set
        {
            _tagType = value ?? "Info";
            Invalidate();
        }
    }

    /// <summary>当前展示文本：单选为选中项标签，多选为已选标签拼接，未选中为占位文本。</summary>
    [Browsable(false)]
    public string DisplayText
    {
        get
        {
            if (_multiple)
            {
                return _selectedOptions.Count == 0
                    ? Placeholder
                    : string.Join(", ", _selectedOptions.Select(LabelOf));
            }

            var selected = SelectedItem;
            return selected is null ? Placeholder : LabelOf(selected);
        }
    }

    /// <summary>折叠标签时显示的省略文本，形如“+2”。</summary>
    [Browsable(false)]
    public string CollapsedTagsText
    {
        get
        {
            if (!_multiple || !_collapseTags)
            {
                return string.Empty;
            }

            var shown = _maxCollapseTags <= 0 ? 0 : Math.Min(_maxCollapseTags, _selectedOptions.Count);
            var hidden = _selectedOptions.Count - shown;
            return hidden > 0 ? $"+{hidden}" : string.Empty;
        }
    }

    /// <summary>是否存在被折叠的标签。</summary>
    [Browsable(false)]
    public bool HasCollapsedTags => !string.IsNullOrEmpty(CollapsedTagsText);

    /// <summary>折叠标签提示的可见性（只读），对齐 WPF ElSelect.CollapsedTagsVisibility。</summary>
    [Browsable(false)]
    public ElVisibility CollapsedTagsVisibility => HasCollapsedTags ? ElVisibility.Visible : ElVisibility.Collapsed;

    /// <summary>清除当前选中值（单选置 -1，多选清空已选集合），并触发 <see cref="SelectedIndexChanged"/>；对齐 WPF ElSelect.ClearSelection。</summary>
    public void ClearSelection()
    {
        var changed = _selectedIndex >= 0 || _selectedOptions.Count > 0;
        _selectedIndex = -1;
        _selectedOptions.Clear();
        _filterText = string.Empty;
        _selectedDisplayText = string.Empty;
        Invalidate();
        if (changed)
        {
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
            NotifyAccessibilitySelectionChanged(-1);
        }
    }

    /// <summary>清除按钮图标字形，默认“×”。</summary>
    [DefaultValue("×")]
    public string ClearIcon
    {
        get => _clearIcon;
        set
        {
            _clearIcon = string.IsNullOrEmpty(value) ? "×" : value;
            Invalidate();
        }
    }

    /// <summary>下拉浮层是否展开；赋值可编程控制展开 / 收起。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsDropDownOpen
    {
        get => _dropdownOpen;
        set
        {
            if (_dropdownOpen == value)
            {
                return;
            }

            if (value)
            {
                ToggleDropdown();
            }
            else
            {
                CloseDropdown();
            }
        }
    }

    /// <summary>是否已有选中项。</summary>
    [Browsable(false)]
    public bool HasSelection => _multiple ? _selectedOptions.Count > 0 : _selectedIndex >= 0;

    /// <summary>选项集合的绑定入口；设置后替换 <see cref="Items"/> 内容。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IEnumerable<ElOption>? ItemsSource
    {
        get => _items;
        set
        {
            _items.Clear();
            if (value is not null)
            {
                _items.AddRange(value);
            }

            _selectedOptions.RemoveAll(o => !_items.Contains(o));
            if (_selectedIndex >= _items.Count)
            {
                _selectedIndex = -1;
            }

            Invalidate();
        }
    }

    /// <summary>单选当前值；未选中为 null。赋值等价于设置 <see cref="SelectedValue"/>。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? Value
    {
        get => SelectedValue;
        set => SelectedValue = value;
    }

    /// <summary>多选时已选标签的显示文本集合。</summary>
    [Browsable(false)]
    public IReadOnlyList<string> SelectedLabels =>
        _selectedOptions.Select(LabelOf).ToList();

    /// <summary>当前可见（通过筛选）的标签文本集合。</summary>
    [Browsable(false)]
    public IReadOnlyList<string> VisibleLabels =>
        EnumerateVisibleItems().Select(LabelOf).ToList();

    /// <summary>筛选时是否保留关键字（多选场景下选中后仍保留输入），默认 false。</summary>
    [DefaultValue(false)]
    public bool ReserveKeyword
    {
        get => _reserveKeyword;
        set => _reserveKeyword = value;
    }

    /// <summary>选项值去重键的取值函数；为 null 时按 <see cref="ElOption.EffectiveValue"/> 去重。</summary>
    [Browsable(false)]
    [DefaultValue(null)]
    public Func<ElOption, object?>? ValueKey
    {
        get => _valueKey;
        set => _valueKey = value;
    }

    /// <summary>下拉浮层展开状态变化时触发，参数为是否展开。</summary>
    public event EventHandler<bool>? VisibleChange;

    /// <summary>占位文本，默认取 <see cref="ElWinLocale"/> 对应文案（中文为“请选择”）。</summary>
    [DefaultValue("")]
    public string Placeholder
    {
        get => _placeholder.Length > 0 ? _placeholder : ElWinLocale.Current.SelectPlaceholderText;
        set
        {
            _placeholder = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>是否可清除，默认 false。</summary>
    [DefaultValue(false)]
    public bool Clearable
    {
        get => _clearable;
        set
        {
            _clearable = value;
            Invalidate();
        }
    }

    /// <summary>是否显示校验错误边框，默认 false。</summary>
    [DefaultValue(false)]
    public bool IsInvalid
    {
        get => _invalid;
        set
        {
            _invalid = value;
            Invalidate();
        }
    }

    /// <summary>选中索引变化时触发。</summary>
    public event EventHandler? SelectedIndexChanged;

    /// <summary>选中项变化事件（与 <see cref="SelectedIndexChanged"/> 同源）。</summary>
    public event EventHandler? SelectionChanged
    {
        add => SelectedIndexChanged += value;
        remove => SelectedIndexChanged -= value;
    }

    /// <summary>触发选中变化事件（多选路径下 <see cref="SelectedIndex"/> 不变，需显式通知）。</summary>
    private void RaiseSelectionChanged()
    {
        SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        var index = _selectedIndex;
        if (_multiple && _selectedOptions.Count > 0)
        {
            index = _items.IndexOf(_selectedOptions[0]);
        }

        NotifyAccessibilitySelectionChanged(index);
    }
    private void ApplyTokenHeight()
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        Height = ScaleDip((float)Theme.ControlHeight(EffectiveSize));
    }

    private void CaptureInitial()
    {
        if (_initialCaptured)
        {
            return;
        }

        _initialCaptured = true;
        _initialIndex = _selectedIndex;
        _initialSelectedOptions.Clear();
        _initialSelectedOptions.AddRange(_selectedOptions);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && _dropdownOpen)
        {
            CloseDropdown();
        }

        base.Dispose(disposing);
    }
}
