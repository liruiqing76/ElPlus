using System.Collections;
using System.ComponentModel;
using System.Drawing;
using System.Reflection;
using System.Text;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 级联选择器，对应 Element Plus 的 <c>el-cascader</c>。
/// 浮层经 <see cref="ElWinOverlayManager"/> 统一创建，按列展开多级选项，
/// 支持单选 / 多选、任意层级选择、搜索过滤、悬停或点击展开、懒加载子级。
/// </summary>
public class ElCascader : ElControlBase, IElWinFormControl
{
    private readonly List<ElCascaderOption> _options = new();
    private readonly List<List<ElCascaderOption>> _selectedPaths = new();
    private readonly StringBuilder _input = new();
    private string _placeholder = string.Empty;
    private string _separator = " / ";
    private string _emptyText = string.Empty;
    private string _filterText = string.Empty;
    private bool _clearable = true;
    private bool _invalid;
    private bool _multiple;
    private bool _checkStrictly;
    private bool _showAllLevels = true;
    private bool _collapseTags;
    private bool _filterable;
    private int _debounce;
    private ElCascaderExpandTrigger _expandTrigger = ElCascaderExpandTrigger.Click;
    private ElCascaderProps? _props;
    private IEnumerable? _itemsSource;
    private Func<string, bool>? _beforeFilter;
    private Func<ElCascaderOption, string, bool>? _filterMethod;
    private Func<ElCascaderOption, Task<IEnumerable<ElCascaderOption>>>? _lazyLoad;
    private System.Windows.Forms.Timer? _filterTimer;
    private CascaderPanel? _panel;
    private bool _popupOpen;
    private RectangleF _clearRect;
    private bool _initialCaptured;
    private List<List<ElCascaderOption>> _initialPaths = new();

    /// <summary>初始化级联选择器。</summary>
    public ElCascader()
    {
        Size = new Size(240, 32);
        AccessibleRole = AccessibleRole.ComboBox;
    }

    /// <summary>根选项列表。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IList<ElCascaderOption> Options => _options;

    /// <summary>字段映射（配合 <see cref="ItemsSource"/> 把普通数据对象转换为级联节点），默认 null。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ElCascaderProps? Props
    {
        get => _props;
        set
        {
            _props = value;
            RebuildFromItemsSource();
        }
    }

    /// <summary>数据源集合；设置后按 <see cref="Props"/> 映射重建 <see cref="Options"/>，默认 null。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IEnumerable? ItemsSource
    {
        get => _itemsSource;
        set
        {
            _itemsSource = value;
            RebuildFromItemsSource();
        }
    }

    /// <summary>子级懒加载回调；节点无子项时按需调用，返回该节点的子级集合，默认 null。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<ElCascaderOption, Task<IEnumerable<ElCascaderOption>>>? LazyLoad
    {
        get => _lazyLoad;
        set
        {
            _lazyLoad = value;
            _panel?.RefreshOptions();
        }
    }

    /// <summary>是否多选，默认 false。多选时 <see cref="SelectedValues"/> 依次列出各条路径的叶子值。</summary>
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
            if (!value && _selectedPaths.Count > 1)
            {
                var first = _selectedPaths[0];
                _selectedPaths.Clear();
                _selectedPaths.Add(first);
            }

            _panel?.SetSelectedPaths(_selectedPaths);
            Invalidate();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>是否允许选中任意层级节点（不限于叶子），默认 false。</summary>
    [DefaultValue(false)]
    public bool CheckStrictly
    {
        get => _checkStrictly;
        set
        {
            _checkStrictly = value;
            Invalidate();
        }
    }

    /// <summary>单选回显是否展示完整路径，默认 true；false 时只展示最后一级标签。</summary>
    [DefaultValue(true)]
    public bool ShowAllLevels
    {
        get => _showAllLevels;
        set
        {
            _showAllLevels = value;
            Invalidate();
        }
    }

    /// <summary>多选标签是否折叠为「首个标签 + 数量」，默认 false。</summary>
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

    /// <summary>是否可搜索筛选，默认 false。</summary>
    [DefaultValue(false)]
    public bool Filterable
    {
        get => _filterable;
        set
        {
            _filterable = value;
            if (!value)
            {
                FilterText = string.Empty;
            }

            Invalidate();
        }
    }

    /// <summary>搜索文本（<see cref="Filterable"/> 为 true 时生效），默认空字符串。</summary>
    [DefaultValue("")]
    public string FilterText
    {
        get => _filterText;
        set
        {
            var text = value ?? string.Empty;
            if (_filterText == text)
            {
                return;
            }

            _filterText = text;
            ScheduleFilter();
            Invalidate();
        }
    }

    /// <summary>搜索输入防抖延迟（毫秒），默认 0（立即过滤）。</summary>
    [DefaultValue(0)]
    public int Debounce
    {
        get => _debounce;
        set
        {
            _debounce = Math.Max(0, value);
            ScheduleFilter();
        }
    }

    /// <summary>搜索过滤前的拦截回调：返回 false 时本次不执行过滤，默认 null。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<string, bool>? BeforeFilter
    {
        get => _beforeFilter;
        set => _beforeFilter = value;
    }

    /// <summary>自定义搜索匹配回调（参数为节点与关键字，返回 true 表示匹配），默认 null。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<ElCascaderOption, string, bool>? FilterMethod
    {
        get => _filterMethod;
        set
        {
            _filterMethod = value;
            ScheduleFilter();
        }
    }

    /// <summary>无匹配结果时显示的文本，默认取 <see cref="ElWinLocale"/> 对应文案（中文为“无数据”）。</summary>
    [DefaultValue("")]
    public string EmptyText
    {
        get => _emptyText.Length > 0 ? _emptyText : ElWinLocale.Current.NoDataText;
        set
        {
            _emptyText = value ?? string.Empty;
            _panel?.Invalidate();
        }
    }

    /// <summary>展开子级的触发方式，默认 <see cref="ElCascaderExpandTrigger.Click"/>。</summary>
    [DefaultValue(ElCascaderExpandTrigger.Click)]
    public ElCascaderExpandTrigger ExpandTrigger
    {
        get => _expandTrigger;
        set
        {
            _expandTrigger = value;
            if (_panel is not null)
            {
                _panel.ExpandTrigger = value;
            }
        }
    }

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

    /// <summary>路径分隔符，默认“ / ”。</summary>
    [DefaultValue(" / ")]
    public string Separator
    {
        get => _separator;
        set
        {
            _separator = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>是否可清除，默认 true。</summary>
    [DefaultValue(true)]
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

    /// <summary>单选时的选中值（叶子节点的值）；未选择时为 null。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? SelectedValue
    {
        get
        {
            if (_selectedPaths.Count == 0)
            {
                return null;
            }

            var path = _selectedPaths[0];
            return path.Count == 0 ? null : path[^1].EffectiveValue;
        }
        set
        {
            if (value is null)
            {
                ClearSelection();
                return;
            }

            SelectPath(new[] { value });
        }
    }

    /// <summary>当前选中的完整路径（根 → 叶子）；多选时为第一条路径，未选择时为空列表。</summary>
    [Browsable(false)]
    public IReadOnlyList<ElCascaderOption> SelectedPath => _selectedPaths.Count == 0 ? Array.Empty<ElCascaderOption>() : _selectedPaths[0];

    /// <summary>当前选中的全部路径（多选时多于一条）；未选择时为空列表。</summary>
    [Browsable(false)]
    public IReadOnlyList<IReadOnlyList<ElCascaderOption>> SelectedPaths => _selectedPaths;

    /// <summary>当前选中路径的值数组（多选时按路径顺序依次列出各条路径的叶子值）；未选择时为空数组。</summary>
    [Browsable(false)]
    public object?[] SelectedValues => _selectedPaths
        .Where(path => path.Count > 0)
        .Select(path => (object?)path[^1].EffectiveValue)
        .ToArray();

    /// <summary>当前选中路径的标签数组（每项为该路径各级标签以分隔符拼接后的文本）。</summary>
    [Browsable(false)]
    public IReadOnlyList<string> SelectedLabels => _selectedPaths
        .Where(path => path.Count > 0)
        .Select(path => string.Join(_separator, path.Select(option => option.Label)))
        .ToArray();

    /// <summary>当前是否存在选中值，只读。</summary>
    [Browsable(false)]
    public bool HasSelection => _selectedPaths.Count > 0;

    /// <summary>级联浮层当前是否打开；赋值等价于调用 <see cref="OpenPanel"/> / <see cref="ClosePanel"/>，默认 false。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsDropDownOpen
    {
        get => _popupOpen;
        set
        {
            if (value)
            {
                OpenPanel();
            }
            else
            {
                ClosePanel();
            }
        }
    }

    /// <summary>当前显示文本：已选时为标签（多选折叠时为首个标签 + 数量），未选时为空字符串。</summary>
    [Browsable(false)]
    public string DisplayText
    {
        get
        {
            if (_selectedPaths.Count == 0 || _selectedPaths[0].Count == 0)
            {
                return string.Empty;
            }

            if (_multiple && _collapseTags)
            {
                var first = _selectedPaths[0];
                var head = _showAllLevels
                    ? string.Join(_separator, first.Select(option => option.Label))
                    : first[^1].Label;
                return _selectedPaths.Count > 1 ? head + " +" + (_selectedPaths.Count - 1).ToString() : head;
            }

            if (_multiple)
            {
                return string.Join(_separator, SelectedLabels);
            }

            var path = _selectedPaths[0];
            return _showAllLevels
                ? string.Join(_separator, path.Select(option => option.Label))
                : path[^1].Label;
        }
    }

    /// <summary>选中路径变化时触发（单选与多选都会触发）。</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>选中路径变化时触发（与 <see cref="SelectionChanged"/> 同义，保留既有命名）。</summary>
    public event EventHandler? ValueChanged
    {
        add => SelectionChanged += value;
        remove => SelectionChanged -= value;
    }

    /// <summary>清空当前选择（Element Plus <c>clear</c>）。</summary>
    public void Clear() => ClearSelection();

    /// <summary>清空当前选择，含全部已选路径与搜索文本。</summary>
    public void ClearSelection()
    {
        _input.Clear();
        _filterText = string.Empty;
        if (_selectedPaths.Count == 0)
        {
            return;
        }

        _selectedPaths.Clear();
        _panel?.SetSelectedPaths(_selectedPaths);
        _panel?.RefreshOptions();
        Invalidate();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>按值数组查找并选中一条完整路径（默认最后一个值必须对应叶子节点）。</summary>
    /// <param name="values">从根到叶子的值序列。</param>
    /// <returns>找到并选中返回 true；否则保持原值并返回 false。</returns>
    public bool SelectPath(IEnumerable<object?> values)
    {
        ElGuard.ThrowIfNull(values);
        var path = ResolvePath(values.ToList());
        if (path is null)
        {
            return false;
        }

        if (_multiple)
        {
            if (!_selectedPaths.Any(existing => existing.SequenceEqual(path)))
            {
                _selectedPaths.Add(path);
            }
        }
        else
        {
            _selectedPaths.Clear();
            _selectedPaths.Add(path);
        }

        _panel?.SetSelectedPaths(_selectedPaths);
        Invalidate();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>打开级联浮层。</summary>
    public void OpenPanel()
    {
        if (_popupOpen || !Enabled || !IsHandleCreated || FindForm() is null)
        {
            return;
        }

        var panel = new CascaderPanel(Theme, DpiScale, _options.ToList(), _selectedPaths, _multiple, _checkStrictly)
        {
            ExpandTrigger = _expandTrigger,
            EmptyText = EmptyText,
            LazyLoad = _lazyLoad,
        };
        panel.Commit += OnPanelCommit;
        panel.MultiCommit += OnPanelMultiCommit;
        panel.LoadFailed += OnPanelLoadFailed;
        _panel = panel;
        _popupOpen = true;
        ApplyFilter();
        Invalidate();
        ElWinOverlayManager.ShowPopover(this, panel, null, OverlayPlacement.BottomStart, OnPanelClosed);
    }

    /// <summary>关闭级联浮层（若当前由本控件打开）。</summary>
    public void ClosePanel()
    {
        if (_popupOpen)
        {
            ElWinOverlayManager.HidePopover();
        }
    }

    /// <summary>切换级联浮层打开 / 关闭。</summary>
    public void TogglePanel()
    {
        if (_popupOpen)
        {
            ClosePanel();
        }
        else
        {
            OpenPanel();
        }
    }

    object? IElWinFormControl.GetFormValue()
    {
        CaptureInitial();
        return SelectedValues;
    }

    void IElWinFormControl.ResetFormValue()
    {
        CaptureInitial();
        _selectedPaths.Clear();
        _selectedPaths.AddRange(_initialPaths.Select(path => path.ToList()));
        _panel?.SetSelectedPaths(_selectedPaths);
        Invalidate();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        CaptureInitial();
        ApplyTokenHeight();
    }

    protected override void OnControlSizeChanged() => ApplyTokenHeight();

    protected override void OnThemeChanged()
    {
        ApplyTokenHeight();
        base.OnThemeChanged();
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        if (!Enabled)
        {
            ClosePanel();
        }

        base.OnEnabledChanged(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!Enabled || e.Button != MouseButtons.Left)
        {
            return;
        }

        if (_clearable && HasSelection && !_clearRect.IsEmpty && _clearRect.Contains(e.Location))
        {
            ClearSelection();
            return;
        }

        TogglePanel();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!Enabled)
        {
            return;
        }

        if (e.KeyCode == Keys.Escape)
        {
            if (_input.Length > 0)
            {
                _input.Clear();
                _filterText = string.Empty;
                ApplyFilter();
                Invalidate();
                e.Handled = true;
                return;
            }

            if (_popupOpen)
            {
                ClosePanel();
                e.Handled = true;
                return;
            }
        }

        if (e.KeyCode == Keys.Down && e.Alt)
        {
            TogglePanel();
            e.Handled = true;
            return;
        }

        if (!_filterable)
        {
            return;
        }

        if (e.KeyCode == Keys.Back && _input.Length > 0)
        {
            _input.Length--;
            _filterText = _input.ToString();
            ScheduleFilter();
            Invalidate();
            e.Handled = true;
            return;
        }

        if (e.KeyCode == Keys.Enter)
        {
            e.Handled = true;
            return;
        }

        var character = KeyToChar(e.KeyCode, e.Shift);
        if (character != '\0')
        {
            _input.Append(character);
            _filterText = _input.ToString();
            ScheduleFilter();
            Invalidate();
            e.Handled = true;
        }
    }

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
        var disabled = !Enabled;
        var focused = Focused || _popupOpen;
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
        var arrowWidth = ScaleDip(24);
        var showClear = Clearable && HasSelection && !disabled && (IsHover || focused);
        var clearWidth = showClear ? ScaleDip(20) : 0;
        var textRight = bounds.Right - arrowWidth - clearWidth;
        var text = _filterable && _input.Length > 0 ? _input.ToString() : DisplayText;
        using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        var textRect = new Rectangle((int)left, (int)bounds.Y, Math.Max(0, (int)(textRight - left)), (int)bounds.Height);
        if (text.Length > 0)
        {
            ElPainter.DrawText(
                g,
                text,
                textRect,
                font,
                disabled ? theme.Color("DisabledText") : theme.Color("TextRegular"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
        else
        {
            ElPainter.DrawText(
                g,
                Placeholder,
                textRect,
                font,
                theme.Color("TextPlaceholder"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }

        if (showClear)
        {
            _clearRect = new RectangleF(bounds.Right - arrowWidth - ScaleDip(18), bounds.Y + (bounds.Height - ScaleDip(18)) / 2f, ScaleDip(18), ScaleDip(18));
            using var clearFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeMedium), FontStyle.Regular, DpiScale);
            ElPainter.DrawText(
                g,
                "×",
                Rectangle.Round(_clearRect),
                clearFont,
                theme.Color("TextPlaceholder"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
        else
        {
            _clearRect = RectangleF.Empty;
        }

        var arrowRect = new RectangleF(bounds.Right - arrowWidth, bounds.Y, arrowWidth, bounds.Height);
        using var arrowFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        ElPainter.DrawText(
            g,
            _popupOpen ? "▴" : "▾",
            Rectangle.Round(arrowRect),
            arrowFont,
            disabled ? theme.Color("DisabledText") : theme.Color("TextSecondary"),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

        if (Focused && ShowFocusCues && Enabled)
        {
            ElPainter.DrawFocusRing(g, RectangleF.Inflate(bounds, -1, -1), Math.Max(0, radius - 1), theme.Color("PrimaryLight5"), ScaleF(1.5f));
        }
    }

    private void OnPanelCommit(IReadOnlyList<ElCascaderOption> path)
    {
        var list = path.ToList();
        if (_multiple)
        {
            OnPanelMultiCommit(new[] { list });
            return;
        }

        SetPaths(new[] { list });
        ElWinOverlayManager.HidePopover();
    }

    private void OnPanelMultiCommit(IReadOnlyList<IReadOnlyList<ElCascaderOption>> paths)
    {
        SetPaths(paths.Select(path => path.ToList()));
    }

    private void OnPanelLoadFailed(string message)
    {
        // 懒加载失败时不改变选择，仅由面板恢复为空态。
        _panel?.RefreshOptions();
    }

    private void SetPaths(IEnumerable<List<ElCascaderOption>> paths)
    {
        var next = paths.ToList();
        if (_selectedPaths.Count == next.Count
            && _selectedPaths.Zip(next, (first, second) => (first, second)).All(pair => pair.first.SequenceEqual(pair.second)))
        {
            return;
        }

        _selectedPaths.Clear();
        _selectedPaths.AddRange(next);
        _panel?.SetSelectedPaths(_selectedPaths);
        Invalidate();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private List<ElCascaderOption>? ResolvePath(IReadOnlyList<object?> values)
    {
        if (values.Count == 0)
        {
            return null;
        }

        var path = new List<ElCascaderOption>();
        IReadOnlyList<ElCascaderOption> current = _options;
        foreach (var value in values)
        {
            var match = current.FirstOrDefault(option => !option.Disabled && Equals(option.EffectiveValue, value));
            if (match is null)
            {
                return null;
            }

            path.Add(match);
            current = match.Children;
        }

        if (!_checkStrictly && path[^1].HasChildren)
        {
            return null;
        }

        return path;
    }

    private void ScheduleFilter()
    {
        if (_panel is null)
        {
            return;
        }

        if (_debounce <= 0)
        {
            ApplyFilter();
            return;
        }

        _filterTimer ??= new System.Windows.Forms.Timer();
        _filterTimer.Stop();
        _filterTimer.Interval = _debounce;
        _filterTimer.Tick -= OnFilterTimerTick;
        _filterTimer.Tick += OnFilterTimerTick;
        _filterTimer.Start();
    }

    private void OnFilterTimerTick(object? sender, EventArgs e)
    {
        _filterTimer?.Stop();
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        if (_panel is null)
        {
            return;
        }

        var keyword = _filterText;
        if (_beforeFilter is not null && !_beforeFilter(keyword))
        {
            return;
        }

        _panel.ApplyFilter(_filterable ? keyword : string.Empty, _filterMethod);
    }

    private void RebuildFromItemsSource()
    {
        if (_itemsSource is null)
        {
            return;
        }

        _options.Clear();
        var props = _props ?? new ElCascaderProps();
        foreach (var item in _itemsSource)
        {
            var option = MapOption(item, props);
            if (option is not null)
            {
                _options.Add(option);
            }
        }

        _panel?.RefreshOptions();
        Invalidate();
    }

    private static ElCascaderOption? MapOption(object? item, ElCascaderProps props)
    {
        if (item is null)
        {
            return null;
        }

        if (item is ElCascaderOption native)
        {
            return native;
        }

        var option = new ElCascaderOption(
            ReadString(item, props.Label) ?? item.ToString() ?? string.Empty,
            ReadMember(item, props.Value))
        {
            Disabled = ReadMember(item, props.Disabled) is bool disabled && disabled,
        };

        if (ReadMember(item, props.Children) is IEnumerable children)
        {
            foreach (var child in children)
            {
                var mapped = MapOption(child, props);
                if (mapped is not null)
                {
                    option.Children.Add(mapped);
                }
            }
        }

        return option;
    }

    private static string? ReadString(object item, string? member) => ReadMember(item, member)?.ToString();

    private static object? ReadMember(object item, string? member) =>
        ElMemberPathResolver.ResolvePath(item, member, ignoreCase: false, allowFields: false);

    private static char KeyToChar(Keys key, bool shift)
    {
        if (key is >= Keys.A and <= Keys.Z)
        {
            var letter = (char)('a' + (key - Keys.A));
            return shift ? char.ToUpperInvariant(letter) : letter;
        }

        if (key is >= Keys.D0 and <= Keys.D9)
        {
            return (char)('0' + (key - Keys.D0));
        }

        if (key is >= Keys.NumPad0 and <= Keys.NumPad9)
        {
            return (char)('0' + (key - Keys.NumPad0));
        }

        return key switch
        {
            Keys.Space => ' ',
            Keys.OemMinus or Keys.Subtract => '-',
            _ => '\0',
        };
    }

    private void OnPanelClosed()
    {
        if (_panel is not null)
        {
            _panel.Commit -= OnPanelCommit;
            _panel.MultiCommit -= OnPanelMultiCommit;
            _panel.LoadFailed -= OnPanelLoadFailed;
            _panel.Dispose();
            _panel = null;
        }

        _popupOpen = false;
        if (!IsDisposed)
        {
            Focus();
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
        _initialPaths = _selectedPaths.Select(path => path.ToList()).ToList();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _filterTimer?.Dispose();
            _filterTimer = null;
            if (_popupOpen)
            {
                ClosePanel();
            }
        }

        base.Dispose(disposing);
    }
}

/// <summary>
/// 级联选择浮层：按列展示层级选项，按 <see cref="ExpandTrigger"/> 悬停或点击展开下一列，
/// 单选时点击叶子（或 `checkStrictly` 为真时的任意节点）提交路径，多选时切换勾选。
/// </summary>
internal sealed class CascaderPanel : Control
{
    private const int ColumnDip = 176;
    private const int RowDip = 32;
    private const int PadDip = 6;
    private const int FilterRowDip = 34;

    private readonly ElWinTheme _theme;
    private readonly float _scale;
    private readonly bool _multiple;
    private readonly bool _checkStrictly;
    private List<ElCascaderOption> _options;
    private List<ElCascaderOption> _path;
    private List<List<ElCascaderOption>> _columns;
    private List<FilterHit> _filterHits = new();
    private string _filter = string.Empty;
    private int _hoverCol = -1;
    private int _hoverRow = -1;

    public CascaderPanel(
        ElWinTheme theme,
        float scale,
        List<ElCascaderOption> options,
        IReadOnlyList<IReadOnlyList<ElCascaderOption>> selectedPaths,
        bool multiple = false,
        bool checkStrictly = false)
    {
        _theme = theme;
        _scale = scale <= 0 ? 1f : scale;
        _options = options;
        _multiple = multiple;
        _checkStrictly = checkStrictly;
        var first = selectedPaths.Count > 0 ? selectedPaths[0].ToList() : new List<ElCascaderOption>();
        _path = first.Take(Math.Max(0, first.Count - (first.Count > 0 ? 1 : 0))).Where(option => option.HasChildren).ToList();
        _selectedPaths = selectedPaths.Select(path => path.ToList()).ToList();
        _columns = BuildColumns();
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw,
            true);
        BackColor = theme.Color("BgOverlay");
        TabStop = true;
        Size = GetPreferredSize(Size.Empty);
    }

    private readonly List<List<ElCascaderOption>> _selectedPaths;

    /// <summary>点击叶子节点（或确认路径）时触发（单选）。</summary>
    public event Action<IReadOnlyList<ElCascaderOption>>? Commit;

    /// <summary>多选勾选变化后确认时触发，参数为全部已选路径。</summary>
    public event Action<IReadOnlyList<IReadOnlyList<ElCascaderOption>>>? MultiCommit;

    /// <summary>懒加载失败时触发，参数为错误说明。</summary>
    public event Action<string>? LoadFailed;

    /// <summary>展开子级的触发方式，默认 <see cref="ElCascaderExpandTrigger.Click"/>。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ElCascaderExpandTrigger ExpandTrigger { get; set; } = ElCascaderExpandTrigger.Click;

    /// <summary>无匹配结果时显示的文本，默认取 <see cref="ElWinLocale"/> 对应文案（中文为“无数据”）。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string EmptyText { get; set; } = string.Empty;

    /// <summary>子级懒加载回调，默认 null。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<ElCascaderOption, Task<IEnumerable<ElCascaderOption>>>? LazyLoad { get; set; }

    /// <summary>当前展示的列（每列对应层级的一组选项）。</summary>
    public IReadOnlyList<IReadOnlyList<ElCascaderOption>> Columns => _columns;

    /// <summary>当前生效的搜索关键字，空字符串表示未过滤。</summary>
    public string Filter => _filter;

    /// <summary>当前过滤命中的结果（过滤模式下列表按此渲染）。</summary>
    public IReadOnlyList<IReadOnlyList<ElCascaderOption>> FilterHits => _filterHits.Select(hit => (IReadOnlyList<ElCascaderOption>)hit.Path).ToArray();

    public override Size GetPreferredSize(Size proposedSize)
    {
        if (_filter.Length > 0)
        {
            var rows = Math.Max(1, _filterHits.Count);
            return new Size(Px(PadDip * 2 + ColumnDip * 2), Px(PadDip * 2 + RowDip * rows));
        }

        var maxRows = 1;
        foreach (var column in _columns)
        {
            maxRows = Math.Max(maxRows, column.Count);
        }

        var width = PadDip * 2 + ColumnDip * _columns.Count;
        var height = PadDip * 2 + RowDip * maxRows;
        return new Size(Px(width), Px(height));
    }

    /// <summary>更新选中路径高亮。</summary>
    public void SetSelectedPath(IReadOnlyList<ElCascaderOption> path)
    {
        SetSelectedPaths(new[] { path });
    }

    /// <summary>更新全部选中路径高亮。</summary>
    public void SetSelectedPaths(IReadOnlyList<IReadOnlyList<ElCascaderOption>> paths)
    {
        _selectedPaths.Clear();
        _selectedPaths.AddRange(paths.Select(path => path.ToList()));
        Invalidate();
    }

    /// <summary>选项集合变化后刷新列（含懒加载结果）。</summary>
    public void RefreshOptions()
    {
        _columns = BuildColumns();
        UpdateSize();
        Invalidate();
    }

    /// <summary>应用搜索关键字：空关键字回到分层列模式，非空关键字展开为命中路径列表。</summary>
    /// <param name="keyword">搜索关键字。</param>
    /// <param name="matcher">自定义匹配回调；null 时按标签包含关键字匹配。</param>
    public void ApplyFilter(string? keyword, Func<ElCascaderOption, string, bool>? matcher = null)
    {
        _filter = keyword ?? string.Empty;
        _filterHits = new List<FilterHit>();
        if (_filter.Length > 0)
        {
            foreach (var option in _options)
            {
                CollectHits(option, new List<ElCascaderOption>(), matcher);
            }
        }

        UpdateSize();
        Invalidate();
    }

    /// <summary>按列 / 行激活一个选项：非叶子展开下一列，叶子提交路径（多选时切换勾选）。</summary>
    public void Activate(int column, int row)
    {
        if (_filter.Length > 0)
        {
            if (row < 0 || row >= _filterHits.Count)
            {
                return;
            }

            CommitPath(_filterHits[row].Path.ToList());
            return;
        }

        if (column < 0 || column >= _columns.Count || row < 0 || row >= _columns[column].Count)
        {
            return;
        }

        var option = _columns[column][row];
        if (option.Disabled)
        {
            return;
        }

        var isExpandable = option.HasChildren || LazyLoad is not null;
        if (isExpandable && !(_checkStrictly && _multiple))
        {
            Expand(column, option);
            if (!option.HasChildren && LazyLoad is not null)
            {
                _ = LoadChildrenAsync(option);
            }

            return;
        }

        var committed = _path.Take(column).ToList();
        committed.Add(option);
        CommitPath(committed);
    }

    private void CommitPath(List<ElCascaderOption> path)
    {
        if (_multiple)
        {
            var existing = _selectedPaths.FindIndex(item => item.SequenceEqual(path));
            if (existing >= 0)
            {
                _selectedPaths.RemoveAt(existing);
            }
            else
            {
                _selectedPaths.Add(path);
            }

            Invalidate();
            MultiCommit?.Invoke(_selectedPaths);
            return;
        }

        Commit?.Invoke(path);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.Clear(_theme.Color("BgOverlay"));

        var pad = PxF(PadDip);
        using var font = _theme.CreateFont((float)_theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, _scale);
        if (_filter.Length > 0)
        {
            PaintFilterList(g, font, pad);
            return;
        }

        var colWidth = PxF(ColumnDip);
        var rowHeight = PxF(RowDip);
        using var divider = new Pen(_theme.Color("BorderLight"), 1f);

        for (var col = 0; col < _columns.Count; col++)
        {
            var x = pad + col * colWidth;
            if (col > 0)
            {
                g.DrawLine(divider, x, pad, x, Height - pad);
            }

            var options = _columns[col];
            for (var row = 0; row < options.Count; row++)
            {
                var option = options[row];
                var rect = new RectangleF(x, pad + row * rowHeight, colWidth, rowHeight);
                var inner = RectangleF.Inflate(rect, -PxF(2), -PxF(1));
                var isSelected = col < _path.Count && ReferenceEquals(_path[col], option);
                var isHover = col == _hoverCol && row == _hoverRow && !option.Disabled;
                if (isSelected)
                {
                    ElPainter.FillRounded(g, inner, PxF(4), _theme.Color("PrimaryLight9"));
                }
                else if (isHover)
                {
                    ElPainter.FillRounded(g, inner, PxF(4), _theme.Color("Fill"));
                }

                var textColor = option.Disabled
                    ? _theme.Color("DisabledText")
                    : isSelected ? _theme.Color("Primary") : _theme.Color("TextRegular");
                var textLeft = (int)rect.X + Px(10);
                if (_multiple)
                {
                    DrawCheck(g, rect, IsPathChecked(option));
                    textLeft += Px(18);
                }

                var textRect = new Rectangle(textLeft, (int)rect.Y, Math.Max(0, (int)rect.Width - Px(30) - (textLeft - (int)rect.X)), (int)rect.Height);
                ElPainter.DrawText(
                    g,
                    option.Label,
                    textRect,
                    font,
                    textColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

                if (option.HasChildren || LazyLoad is not null)
                {
                    DrawChevron(g, rect, option.Disabled ? _theme.Color("DisabledText") : _theme.Color("TextSecondary"));
                }
            }
        }
    }

    private void PaintFilterList(Graphics g, Font font, float pad)
    {
        var rowHeight = PxF(RowDip);
        var width = Width - pad * 2;
        if (_filterHits.Count == 0)
        {
            ElPainter.DrawText(
                g,
                EmptyText,
                new Rectangle((int)pad, (int)pad, Math.Max(0, (int)width), (int)rowHeight),
                font,
                _theme.Color("TextPlaceholder"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            return;
        }

        for (var row = 0; row < _filterHits.Count; row++)
        {
            var hit = _filterHits[row];
            var rect = new RectangleF(pad, pad + row * rowHeight, width, rowHeight);
            var inner = RectangleF.Inflate(rect, -PxF(2), -PxF(1));
            var isChecked = IsHitChecked(hit);
            if (isChecked)
            {
                ElPainter.FillRounded(g, inner, PxF(4), _theme.Color("PrimaryLight9"));
            }
            else if (row == _hoverRow && _hoverCol == 0)
            {
                ElPainter.FillRounded(g, inner, PxF(4), _theme.Color("Fill"));
            }

            var textLeft = (int)rect.X + Px(10);
            if (_multiple)
            {
                DrawCheck(g, rect, isChecked);
                textLeft += Px(18);
            }

            ElPainter.DrawText(
                g,
                string.Join(" / ", hit.Path.Select(option => option.Label)),
                new Rectangle(textLeft, (int)rect.Y, Math.Max(0, (int)rect.Right - textLeft - Px(8)), (int)rect.Height),
                font,
                isChecked ? _theme.Color("Primary") : _theme.Color("TextRegular"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var (col, row) = HitTest(e.Location);
        if (col == _hoverCol && row == _hoverRow)
        {
            return;
        }

        _hoverCol = col;
        _hoverRow = row;
        if (ExpandTrigger == ElCascaderExpandTrigger.Hover && _filter.Length == 0
            && col >= 0 && col < _columns.Count && row >= 0 && row < _columns[col].Count)
        {
            var option = _columns[col][row];
            if (!option.Disabled)
            {
                if (option.HasChildren || LazyLoad is not null)
                {
                    if (col >= _path.Count || !ReferenceEquals(_path[col], option))
                    {
                        Expand(col, option);
                        if (!option.HasChildren && LazyLoad is not null)
                        {
                            _ = LoadChildrenAsync(option);
                        }

                        return;
                    }
                }
                else if (_path.Count > col)
                {
                    _path = _path.Take(col).ToList();
                    _columns = BuildColumns();
                    _hoverCol = col;
                    _hoverRow = row;
                    UpdateSize();
                    Invalidate();
                    return;
                }
            }
        }

        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverCol != -1 || _hoverRow != -1)
        {
            _hoverCol = -1;
            _hoverRow = -1;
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

        var (col, row) = HitTest(e.Location);
        if (col >= 0 && row >= 0)
        {
            Activate(col, row);
        }
    }

    private async Task LoadChildrenAsync(ElCascaderOption option)
    {
        if (LazyLoad is null || option.HasChildren)
        {
            return;
        }

        try
        {
            var children = await LazyLoad(option).ConfigureAwait(true);
            foreach (var child in children ?? Array.Empty<ElCascaderOption>())
            {
                option.Children.Add(child);
            }
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            LoadFailed?.Invoke(ex.Message);
        }

        if (!IsDisposed)
        {
            RefreshOptions();
        }
    }

    private void CollectHits(ElCascaderOption option, List<ElCascaderOption> trail, Func<ElCascaderOption, string, bool>? matcher)
    {
        trail.Add(option);
        var matched = matcher is not null
            ? matcher(option, _filter)
            : option.Label.IndexOf(_filter, StringComparison.OrdinalIgnoreCase) >= 0;
        if (matched)
        {
            _filterHits.Add(new FilterHit(trail.ToList()));
        }

        if (option.HasChildren)
        {
            foreach (var child in option.Children)
            {
                CollectHits(child, trail, matcher);
            }
        }

        trail.RemoveAt(trail.Count - 1);
    }

    private bool IsPathChecked(ElCascaderOption option)
    {
        if (!_multiple)
        {
            return false;
        }

        return _selectedPaths.Any(path => path.Contains(option));
    }

    private bool IsHitChecked(FilterHit hit) =>
        _multiple && _selectedPaths.Any(path => path.SequenceEqual(hit.Path));

    private void DrawCheck(Graphics g, RectangleF rect, bool isChecked)
    {
        var size = PxF(14);
        var box = new RectangleF(rect.X + PxF(8), rect.Y + (rect.Height - size) / 2f, size, size);
        var border = isChecked ? _theme.Color("Primary") : _theme.Color("Border");
        ElPainter.DrawRounded(g, box, PxF(2), border, Math.Max(1f, _scale));
        if (!isChecked)
        {
            return;
        }

        ElPainter.FillRounded(g, box, PxF(2), _theme.Color("Primary"));
        using var pen = new Pen(_theme.Color("BgBase"), Math.Max(1f, 1.4f * _scale))
        {
            StartCap = System.Drawing.Drawing2D.LineCap.Round,
            EndCap = System.Drawing.Drawing2D.LineCap.Round,
        };
        g.DrawLines(pen, new[]
        {
            new PointF(box.X + size * 0.22f, box.Y + size * 0.52f),
            new PointF(box.X + size * 0.43f, box.Y + size * 0.73f),
            new PointF(box.X + size * 0.78f, box.Y + size * 0.3f),
        });
    }

    private void Expand(int column, ElCascaderOption option)
    {
        var next = _path.Take(column).ToList();
        next.Add(option);
        _path = next;
        _columns = BuildColumns();
        _hoverCol = column;
        if (column + 1 < _columns.Count)
        {
            _hoverRow = -1;
        }

        UpdateSize();
        Invalidate();
    }

    private List<List<ElCascaderOption>> BuildColumns()
    {
        var columns = new List<List<ElCascaderOption>> { _options };
        foreach (var option in _path)
        {
            if (!option.HasChildren)
            {
                break;
            }

            columns.Add(option.Children);
        }

        return columns;
    }

    private void UpdateSize()
    {
        var preferred = GetPreferredSize(Size.Empty);
        if (Parent is Form form && !form.IsDisposed)
        {
            var pad = Px(12);
            form.Size = new Size(preferred.Width + pad * 2, preferred.Height + pad * 2);
        }
        else
        {
            Size = preferred;
        }
    }

    private void DrawChevron(Graphics g, RectangleF rect, Color color)
    {
        var cx = rect.Right - Px(14);
        var cy = rect.Y + rect.Height / 2f;
        var halfW = PxF(3.5f);
        var halfH = PxF(4);
        using var pen = new Pen(color, Math.Max(1f, 1.3f * _scale))
        {
            StartCap = System.Drawing.Drawing2D.LineCap.Round,
            EndCap = System.Drawing.Drawing2D.LineCap.Round,
        };
        g.DrawLines(pen, new[]
        {
            new PointF(cx - halfW, cy - halfH),
            new PointF(cx + halfW, cy),
            new PointF(cx - halfW, cy + halfH),
        });
    }

    private (int Column, int Row) HitTest(Point point)
    {
        var pad = Px(PadDip);
        var x = point.X - pad;
        var y = point.Y - pad;
        if (x < 0 || y < 0)
        {
            return (-1, -1);
        }

        var row = y / Px(RowDip);
        if (_filter.Length > 0)
        {
            return row < _filterHits.Count ? (0, row) : (-1, -1);
        }

        var col = x / Px(ColumnDip);
        if (col < 0 || col >= _columns.Count || row < 0 || row >= _columns[col].Count)
        {
            return (-1, -1);
        }

        return (col, row);
    }

    private int Px(float dip) => Math.Max(1, (int)Math.Round(dip * _scale));

    private float PxF(float dip) => dip * _scale;

    private readonly struct FilterHit
    {
        public FilterHit(List<ElCascaderOption> path) => Path = path;

        public List<ElCascaderOption> Path { get; }
    }
}
