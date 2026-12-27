using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 下拉选择框，对应 Element Plus 的 <c>el-select</c>。
/// 下拉浮层经 <see cref="ElWinOverlayManager"/> 统一创建，支持同宽对齐、空间不足自动上翻、
/// 点击外部 / Esc 关闭、键盘上下导航与清除。
/// </summary>
public class ElSelect : ElControlBase, IElWinFormControl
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
    private void RaiseSelectionChanged() => SelectedIndexChanged?.Invoke(this, EventArgs.Empty);

    /// <summary>打开或关闭下拉浮层。</summary>
    public void ToggleDropdown()
    {
        if (!Enabled)
        {
            return;
        }

        if (_dropdownOpen)
        {
            ElWinOverlayManager.HideDropdown();
            return;
        }

        if (!IsHandleCreated || FindForm() is null)
        {
            return;
        }

        var visible = EnumerateVisibleItems().ToList();
        var list = new SelectDropdownList(
            visible,
            Theme,
            DpiScale,
            _selectedIndex,
            _multiple,
            _selectedOptions,
            EmptyText,
            HasFilterText ? NoMatchText : EmptyText,
            _loading ? LoadingText : null,
            _defaultFirstOption)
        {
            Width = FitInputWidth ? Width : Math.Max(Width, ScaleDip(180)),
        };
        list.Commit += OnListCommit;
        _activeList = list;
        _dropdownOpen = true;
        if (_filterable && _filterBox is not null)
        {
            _filterBox.Focus();
        }

        Invalidate();
        ElWinOverlayManager.ShowDropdown(this, list, list.Width, OnDropdownClosed);
        VisibleChange?.Invoke(this, true);
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        if (AutomaticDropdown && !_dropdownOpen && Enabled)
        {
            ToggleDropdown();
        }
    }

    /// <summary>关闭下拉浮层（若当前由本控件打开）。</summary>
    public void CloseDropdown()
    {
        if (_dropdownOpen)
        {
            ElWinOverlayManager.HideDropdown();
        }
    }

    object? IElWinFormControl.GetFormValue()
    {
        CaptureInitial();
        return _multiple ? SelectedValues : SelectedValue;
    }

    void IElWinFormControl.ResetFormValue()
    {
        CaptureInitial();
        _selectedOptions.Clear();
        _selectedOptions.AddRange(_initialSelectedOptions);
        SelectedIndex = _initialIndex;
        Invalidate();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        CaptureInitial();
        ApplyTokenHeight();
    }

    protected override void OnControlSizeChanged()
    {
        ApplyTokenHeight();
        LayoutFilterBox();
    }

    protected override void OnThemeChanged()
    {
        ApplyTokenHeight();
        LayoutFilterBox();
        base.OnThemeChanged();
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        if (!Enabled)
        {
            CloseDropdown();
        }

        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutFilterBox();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!Enabled || e.Button != MouseButtons.Left)
        {
            return;
        }

        if (Clearable && (_multiple ? _selectedOptions.Count > 0 : SelectedIndex >= 0) && _clearRect.Contains(e.Location))
        {
            Clear();
            return;
        }

        if (_multiple && _tagRects.Length > 0)
        {
            var tag = HitTag(e.Location);
            if (tag is not null)
            {
                RemoveTag(tag);
                return;
            }
        }

        ToggleDropdown();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!Enabled)
        {
            return;
        }

        // 筛选框持有焦点时，方向键与回车交由下拉列表处理。
        if (_filterBox is not null && _filterBox.Focused && _dropdownOpen)
        {
            switch (e.KeyCode)
            {
                case Keys.Down:
                    _activeList?.MoveHover(1);
                    e.Handled = true;
                    return;
                case Keys.Up:
                    _activeList?.MoveHover(-1);
                    e.Handled = true;
                    return;
                case Keys.Enter:
                    if (_activeList?.HoveredIndex is not >= 0 && AllowCreate)
                    {
                        var created = CreateOptionFromFilter();
                        if (created is not null)
                        {
                            CommitSelection(created);
                            e.Handled = true;
                            return;
                        }
                    }

                    _activeList?.CommitHovered();
                    e.Handled = true;
                    return;
            }
        }

        if (e.KeyCode == Keys.Escape)
        {
            if (_dropdownOpen)
            {
                CloseDropdown();
                e.Handled = true;
            }

            return;
        }

        if (e.KeyCode == Keys.Down && e.Alt)
        {
            ToggleDropdown();
            e.Handled = true;
            return;
        }

        switch (e.KeyCode)
        {
            case Keys.Down:
                if (_dropdownOpen)
                {
                    _activeList?.MoveHover(1);
                }
                else
                {
                    SelectAdjacent(1);
                }

                e.Handled = true;
                break;
            case Keys.Up:
                if (_dropdownOpen)
                {
                    _activeList?.MoveHover(-1);
                }
                else
                {
                    SelectAdjacent(-1);
                }

                e.Handled = true;
                break;
            case Keys.Enter:
            case Keys.Space:
                if (_dropdownOpen)
                {
                    _activeList?.CommitHovered();
                }
                else
                {
                    ToggleDropdown();
                }

                e.Handled = true;
                break;
        }
    }

    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Down or Keys.Up or Keys.Enter or Keys.Space || base.IsInputKey(keyData);

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
        var disabled = !Enabled;
        var focused = Focused || _dropdownOpen;
        var background = disabled ? theme.Color("DisabledBg") : theme.Color("BgBase");
        var borderColor = disabled
            ? theme.Color("DisabledBorder")
            : IsInvalid
                ? theme.Color("Danger")
                : focused ? theme.Color("Primary") : IsHover ? theme.Color("BorderLight") : theme.Color("Border");
        ElPainter.FillRounded(g, bounds, radius, background);
        ElPainter.DrawRounded(g, bounds, radius, borderColor, focused ? ScaleF(1.5f) : 1f);

        var padding = theme.InputPadding(EffectiveSize);
        var left = bounds.X + ScaleDip((float)padding.Left);
        if (!string.IsNullOrEmpty(PrefixIcon))
        {
            var size = ScaleDip(16);
            var rect = new RectangleF(left, bounds.Y + (bounds.Height - size) / 2f, size, size);
            using var iconFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
            ElPainter.DrawText(
                g,
                PrefixIcon,
                Rectangle.Round(rect),
                iconFont,
                disabled ? theme.Color("DisabledText") : theme.Color("TextSecondary"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            left += size + ScaleDip(4);
        }

        var arrowWidth = ScaleDip(22);
        var hasSelection = _multiple ? _selectedOptions.Count > 0 : SelectedIndex >= 0;
        var showClear = Clearable && hasSelection && !disabled && (IsHover || focused);
        var clearWidth = showClear ? ScaleDip(20) : 0;
        var suffixWidth = string.IsNullOrEmpty(SuffixIcon) ? 0 : ScaleDip(20);
        var textRight = bounds.Right - arrowWidth - clearWidth - suffixWidth;

        using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        _tagRects = Array.Empty<RectangleF>();
        if (_multiple && _selectedOptions.Count > 0 && !_filterable)
        {
            DrawTags(g, theme, bounds, left, textRight, disabled);
        }
        else if (!_filterable)
        {
            var text = hasSelection ? DisplayText : Placeholder;
            var color = hasSelection
                ? (disabled ? theme.Color("DisabledText") : theme.Color("TextRegular"))
                : theme.Color("TextPlaceholder");
            if (!string.IsNullOrEmpty(text))
            {
                ElPainter.DrawText(
                    g,
                    text,
                    new Rectangle((int)left, (int)bounds.Y, Math.Max(0, (int)(textRight - left)), (int)bounds.Height),
                    font,
                    color,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }
        }

        if (showClear)
        {
            _clearRect = new RectangleF(bounds.Right - arrowWidth - ScaleDip(18), bounds.Y + (bounds.Height - ScaleDip(18)) / 2f, ScaleDip(18), ScaleDip(18));
            using var clearFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeMedium), FontStyle.Regular, DpiScale);
            ElPainter.DrawText(
                g,
                ClearIcon,
                Rectangle.Round(_clearRect),
                clearFont,
                theme.Color("TextPlaceholder"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
        else
        {
            _clearRect = RectangleF.Empty;
        }

        if (!string.IsNullOrEmpty(SuffixIcon))
        {
            var size = ScaleDip(16);
            var rect = new RectangleF(textRight + ScaleDip(2), bounds.Y + (bounds.Height - size) / 2f, size, size);
            using var iconFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
            ElPainter.DrawText(
                g,
                SuffixIcon,
                Rectangle.Round(rect),
                iconFont,
                disabled ? theme.Color("DisabledText") : theme.Color("TextSecondary"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }

        var arrowRect = new RectangleF(bounds.Right - arrowWidth, bounds.Y, arrowWidth, bounds.Height);
        using var arrowFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        ElPainter.DrawText(
            g,
            _dropdownOpen ? "▴" : "▾",
            Rectangle.Round(arrowRect),
            arrowFont,
            disabled ? theme.Color("DisabledText") : theme.Color("TextSecondary"),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

        if (Focused && ShowFocusCues && Enabled)
        {
            ElPainter.DrawFocusRing(g, RectangleF.Inflate(bounds, -1, -1), Math.Max(0, radius - 1), theme.Color("PrimaryLight5"), ScaleF(1.5f));
        }
    }

    private void SelectAdjacent(int delta)
    {
        if (_items.Count == 0)
        {
            return;
        }

        var index = _selectedIndex;
        for (var i = 0; i < _items.Count; i++)
        {
            index += delta;
            if (index < 0)
            {
                index = _items.Count - 1;
            }
            else if (index >= _items.Count)
            {
                index = 0;
            }

            if (!_items[index].Disabled)
            {
                SelectedIndex = index;
                return;
            }
        }
    }

    /// <summary>清空所有已选（单选与多选）。</summary>
    public void Clear()
    {
        if (_multiple)
        {
            if (_selectedOptions.Count == 0)
            {
                return;
            }

            _selectedOptions.Clear();
            Invalidate();
            RaiseSelectionChanged();
            return;
        }

        SelectedIndex = -1;
    }

    /// <summary>多选模式下移除指定选项的选中状态。</summary>
    /// <param name="option">要取消选中的选项。</param>
    public void RemoveTag(ElOption option)
    {
        ElGuard.ThrowIfNull(option);
        if (!_multiple)
        {
            return;
        }

        if (_selectedOptions.Remove(option))
        {
            Invalidate();
            RaiseSelectionChanged();
        }
    }

    private string LabelOf(ElOption option) => DisplayMemberPath?.Invoke(option) ?? option.Label;

    private void DrawTags(Graphics g, ElWinTheme theme, RectangleF bounds, float left, float right, bool disabled)
    {
        var tagHeight = Math.Max(1, bounds.Height - ScaleDip(10));
        var padX = ScaleDip(6);
        var closeSize = ScaleDip(12);
        var gap = ScaleDip(4);
        var y = bounds.Y + (bounds.Height - tagHeight) / 2f;
        var limit = _collapseTags ? Math.Max(0, _maxCollapseTags) : _selectedOptions.Count;
        var rects = new List<RectangleF>();
        using var tagFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
        using var closeFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);

        for (var i = 0; i < _selectedOptions.Count && i < limit; i++)
        {
            var text = LabelOf(_selectedOptions[i]);
            var textWidth = TextRenderer.MeasureText(g, text, tagFont, Size.Empty, TextFormatFlags.SingleLine).Width;
            var tagWidth = padX * 2 + textWidth + closeSize + gap;
            if (left + tagWidth > right)
            {
                break;
            }

            var tagRect = new RectangleF(left, y, tagWidth, tagHeight);
            rects.Add(tagRect);
            var tagColor = disabled ? theme.Color("DisabledBg") : theme.Color("FillLight");
            ElPainter.FillRounded(g, tagRect, ScaleF(2), tagColor);
            ElPainter.DrawText(
                g,
                text,
                new Rectangle((int)(tagRect.X + padX), (int)tagRect.Y, Math.Max(0, textWidth + 1), (int)tagRect.Height),
                tagFont,
                disabled ? theme.Color("DisabledText") : theme.Color("TextRegular"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            ElPainter.DrawText(
                g,
                "×",
                new Rectangle((int)(tagRect.Right - closeSize - padX / 2), (int)tagRect.Y, closeSize, (int)tagRect.Height),
                closeFont,
                theme.Color("TextPlaceholder"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            left += tagWidth + gap;
        }

        var collapsed = CollapsedTagsText;
        if (!string.IsNullOrEmpty(collapsed) && left + ScaleDip(28) <= right)
        {
            var rect = new RectangleF(left, y, ScaleDip(28), tagHeight);
            ElPainter.FillRounded(g, rect, ScaleF(2), theme.Color("FillLight"));
            ElPainter.DrawText(
                g,
                collapsed,
                Rectangle.Round(rect),
                tagFont,
                theme.Color("TextSecondary"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }

        _tagRects = rects.ToArray();
    }

    private ElOption? HitTag(Point location)
    {
        for (var i = 0; i < _tagRects.Length; i++)
        {
            if (!_tagRects[i].Contains(location))
            {
                continue;
            }

            // 仅右半侧（关闭符号区域）视为删除命中，避免误删整枚标签。
            if (location.X < _tagRects[i].Right - ScaleDip(18))
            {
                return null;
            }

            return i < _selectedOptions.Count ? _selectedOptions[i] : null;
        }

        return null;
    }

    private object? EffectiveValueOf(ElOption option) => ValueMemberPath?.Invoke(option) ?? option.EffectiveValue;

    private void EnsureFilterBox()
    {
        if (_filterBox is not null || !_filterable)
        {
            return;
        }

        _filterBox = new TextBox
        {
            BorderStyle = BorderStyle.None,
            AutoSize = false,
            TabStop = false,
        };
        _filterBox.TextChanged += (_, _) =>
        {
            if (!_suppressRefresh)
            {
                FilterText = _filterBox.Text;
            }
        };
        Controls.Add(_filterBox);
    }

    private void LayoutFilterBox()
    {
        if (_filterBox is null || _filterBox.IsDisposed)
        {
            return;
        }

        if (!_filterable)
        {
            _filterBox.Visible = false;
            return;
        }

        var padding = Theme.InputPadding(EffectiveSize);
        var left = ScaleDip((float)padding.Left);
        _filterBox.Visible = true;
        _filterBox.Font = Theme.CreateFont((float)Theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        _filterBox.Bounds = new Rectangle(left, Math.Max(0, (Height - _filterBox.PreferredHeight) / 2), Math.Max(1, Width - left - ScaleDip(28)), _filterBox.PreferredHeight);
    }

    private async Task FilterTextChangedAsync()
    {
        if (_remote && _remoteMethod is not null)
        {
            _remoteCts?.Cancel();
            _remoteCts?.Dispose();
            var cts = new CancellationTokenSource();
            _remoteCts = cts;
            try
            {
                var result = await _remoteMethod(_filterText, cts.Token).ConfigureAwait(true);
                if (cts.IsCancellationRequested)
                {
                    return;
                }

                _items.Clear();
                _items.AddRange(result);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            finally
            {
                if (!cts.IsCancellationRequested && !IsDisposed)
                {
                    Invalidate();
                }
            }

            return;
        }

        if (!IsDisposed)
        {
            Invalidate();
        }
    }

    private IEnumerable<ElOption> EnumerateVisibleItems()
    {
        if (!HasFilterText)
        {
            return _items;
        }

        return FilterMethod is null
            ? _items.Where(o => LabelOf(o).IndexOf(_filterText, StringComparison.OrdinalIgnoreCase) >= 0)
            : _items.Where(o => FilterMethod(o, _filterText));
    }

    private void CommitSelection(ElOption option)
    {
        if (option.Disabled)
        {
            return;
        }

        if (!_multiple)
        {
            SelectedIndex = _items.IndexOf(option);
            ElWinOverlayManager.HideDropdown();
            if (!IsDisposed)
            {
                Focus();
                Invalidate();
            }

            return;
        }

        var existing = _selectedOptions.IndexOf(option);
        if (existing >= 0)
        {
            _selectedOptions.RemoveAt(existing);
        }
        else
        {
            if (MultipleLimit > 0 && _selectedOptions.Count >= MultipleLimit)
            {
                return;
            }

            _selectedOptions.Add(option);
        }

        Invalidate();
        RaiseSelectionChanged();
        if (!IsDisposed)
        {
            Focus();
        }
    }

    private ElOption? CreateOptionFromFilter()
    {
        if (!AllowCreate || string.IsNullOrWhiteSpace(_filterText))
        {
            return null;
        }

        var option = new ElOption(_filterText.Trim());
        _items.Add(option);
        return option;
    }

    private void OnListCommit(int index)
    {
        if (_activeList is not null && index >= 0 && index < _activeList.Items.Count)
        {
            CommitSelection(_activeList.Items[index]);
            if (_multiple)
            {
                return;
            }
        }

        ElWinOverlayManager.HideDropdown();
        if (!IsDisposed)
        {
            Focus();
            Invalidate();
        }
    }

    private void OnDropdownClosed()
    {
        if (_activeList is not null)
        {
            _activeList.Commit -= OnListCommit;
            _activeList = null;
        }

        _dropdownOpen = false;
        if (_filterBox is not null)
        {
            _filterText = string.Empty;
            _suppressRefresh = true;
            _filterBox.Text = string.Empty;
            _suppressRefresh = false;
        }

        VisibleChange?.Invoke(this, false);
        if (!IsDisposed)
        {
            Invalidate();
        }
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

/// <summary>下拉选项列表：由 <see cref="ElSelect"/> 放入浮层宿主，只负责绘制与命中处理。</summary>
internal sealed class SelectDropdownList : Control
{
    private readonly IReadOnlyList<ElOption> _items;
    private readonly ElWinTheme _theme;
    private readonly float _scale;
    private readonly int _itemHeight;
    private readonly int _pad;
    private readonly int _selectedIndex;
    private int _hoverIndex;
    private readonly bool _multiple;
    private readonly IReadOnlyList<ElOption> _selectedOptions;
    private readonly string _placeholderText;
    private readonly string? _loadingText;
    private readonly bool _defaultFirstOption;

    public SelectDropdownList(
        IReadOnlyList<ElOption> items,
        ElWinTheme theme,
        float scale,
        int selectedIndex,
        bool multiple = false,
        IReadOnlyList<ElOption>? selectedOptions = null,
        string? placeholderText = null,
        string? emptyText = null,
        string? loadingText = null,
        bool defaultFirstOption = false)
    {
        _items = items;
        _theme = theme;
        _scale = scale;
        _selectedIndex = selectedIndex;
        _multiple = multiple;
        _selectedOptions = selectedOptions ?? Array.Empty<ElOption>();
        _placeholderText = emptyText ?? placeholderText ?? ElWinLocale.Current.NoDataText;
        _loadingText = loadingText;
        _defaultFirstOption = defaultFirstOption;
        _itemHeight = Math.Max(1, (int)Math.Round(32 * scale));
        _pad = Math.Max(1, (int)Math.Round(4 * scale));
        _hoverIndex = selectedIndex >= 0 ? selectedIndex : defaultFirstOption && items.Count > 0 && !items[0].Disabled ? 0 : -1;
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw,
            true);
        BackColor = theme.Color("BgOverlay");
    }

    /// <summary>选项被确认（点击或键盘 Enter）时触发，参数为索引。</summary>
    public event Action<int>? Commit;

    /// <summary>当前候选项列表（可能已被筛选）。</summary>
    public IReadOnlyList<ElOption> Items => _items;

    /// <summary>当前悬停项索引；-1 表示无悬停。</summary>
    public int HoveredIndex => _hoverIndex;

    public override Size GetPreferredSize(Size proposedSize)
    {
        var rows = Math.Max(1, _items.Count);
        var height = rows * _itemHeight + _pad * 2;
        return new Size(Math.Max(1, proposedSize.Width > 0 ? proposedSize.Width : 160), height);
    }

    /// <summary>按方向键移动悬停项，跳过禁用项。</summary>
    public void MoveHover(int delta)
    {
        if (_items.Count == 0)
        {
            return;
        }

        var index = _hoverIndex < 0 ? (delta > 0 ? -1 : 0) : _hoverIndex;
        for (var i = 0; i < _items.Count; i++)
        {
            index += delta;
            if (index < 0)
            {
                index = _items.Count - 1;
            }
            else if (index >= _items.Count)
            {
                index = 0;
            }

            if (!_items[index].Disabled)
            {
                _hoverIndex = index;
                Invalidate();
                return;
            }
        }
    }

    /// <summary>确认当前悬停项。</summary>
    public void CommitHovered()
    {
        if (_hoverIndex >= 0 && _hoverIndex < _items.Count && !_items[_hoverIndex].Disabled)
        {
            Commit?.Invoke(_hoverIndex);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var index = HitTest(e.Y);
        if (index != _hoverIndex)
        {
            _hoverIndex = index;
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        var index = HitTest(e.Y);
        if (index >= 0 && !_items[index].Disabled)
        {
            Commit?.Invoke(index);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.Clear(_theme.Color("BgOverlay"));

        using var font = _theme.CreateFont((float)_theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, _scale);
        var padX = (int)Math.Round(12 * _scale);
        if (_items.Count == 0)
        {
            ElPainter.DrawText(
                g,
                _loadingText ?? _placeholderText,
                new Rectangle(padX, _pad, Math.Max(0, Width - padX * 2), _itemHeight),
                font,
                _theme.Color("TextPlaceholder"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            return;
        }

        for (var i = 0; i < _items.Count; i++)
        {
            var row = new Rectangle(1, _pad + i * _itemHeight, Math.Max(0, Width - 2), _itemHeight);
            var item = _items[i];
            if (i == _hoverIndex && !item.Disabled)
            {
                ElPainter.FillRounded(g, new RectangleF(row.X, row.Y + 1, row.Width, row.Height - 2), 3f * _scale, _theme.Color("FillLight"));
            }

            var selected = _multiple ? _selectedOptions.Contains(item) : i == _selectedIndex;
            var color = item.Disabled
                ? _theme.Color("DisabledText")
                : selected ? _theme.Color("Primary") : _theme.Color("TextRegular");
            var textLeft = row.X + padX;
            if (_multiple)
            {
                var boxSize = (int)Math.Round(14 * _scale);
                var box = new RectangleF(row.X + (float)Math.Round(10 * _scale), row.Y + (row.Height - boxSize) / 2f, boxSize, boxSize);
                ElPainter.DrawRounded(g, box, 2f * _scale, item.Disabled ? _theme.Color("DisabledBorder") : _theme.Color("Border"), 1f * _scale);
                if (selected)
                {
                    ElPainter.FillRounded(g, RectangleF.Inflate(box, -2 * _scale, -2 * _scale), 1f * _scale, _theme.Color("Primary"));
                }

                textLeft = row.X + (int)Math.Round(32 * _scale);
            }

            ElPainter.DrawText(
                g,
                item.Label,
                new Rectangle(textLeft, row.Y, Math.Max(0, row.Right - textLeft - padX), row.Height),
                font,
                color,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
    }

    private int HitTest(int y)
    {
        if (_items.Count == 0)
        {
            return -1;
        }

        var index = (y - _pad) / Math.Max(1, _itemHeight);
        return index >= 0 && index < _items.Count ? index : -1;
    }
}
