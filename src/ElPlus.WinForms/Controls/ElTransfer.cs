using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Drawing;
using System.Reflection;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 穿梭框，对应 Element Plus 的 <c>el-transfer</c>。
/// 左右两栏分别显示未选与已选项，勾选后通过中间按钮双向移动；支持数据源映射、筛选、格式化、目标排序、禁用项与事件通知。
/// </summary>
public class ElTransfer : ElControlBase
{
    private const int HeaderDip = 34;
    private const int FilterRowDip = 28;
    private const int RowDip = 32;
    private const int ButtonAreaDip = 68;
    private const int PadDip = 8;

    private readonly List<ElOption> _items = new();
    private readonly ObservableCollection<object?> _targetKeys = new();
    private readonly HashSet<object?> _leftSelected = new();
    private readonly HashSet<object?> _rightSelected = new();
    private readonly List<RectangleF> _leftRowRects = new();
    private readonly List<RectangleF> _rightRowRects = new();
    private readonly List<ElOption> _leftVisible = new();
    private readonly List<ElOption> _rightVisible = new();
    private readonly RectangleF[] _buttonRects = new RectangleF[4];
    private RectangleF _leftButtonRect;
    private RectangleF _rightButtonRect;
    private RectangleF _leftFilterRect;
    private RectangleF _rightFilterRect;
    private RectangleF _leftPanelRect;
    private RectangleF _rightPanelRect;
    private int _leftRowStart;
    private int _rightRowStart;
    private float _leftScrollOffset;
    private float _rightScrollOffset;
    private string _titleLeft = string.Empty;
    private string _titleRight = string.Empty;
    private string _filterPlaceholder = string.Empty;
    private string _leftFilterText = string.Empty;
    private string _rightFilterText = string.Empty;
    private IEnumerable? _itemsSource;
    private IList? _targetValues;
    private INotifyCollectionChanged? _observedItemsSource;
    private INotifyCollectionChanged? _observedTargetValues;
    private ElTransferTargetOrder _targetOrder = ElTransferTargetOrder.Original;
    private bool _filterable;
    private int _hoverButton = -1;
    private int _activeFilterSide = -1;
    private bool _syncingTargets;
    private bool _syncingExternal;

    /// <summary>初始化穿梭框。</summary>
    public ElTransfer()
    {
        Size = new Size(640, 280);
        AccessibleRole = AccessibleRole.List;
        _targetKeys.CollectionChanged += OnTargetKeysChanged;
    }

    /// <summary>全部可选条目；当设置 <see cref="ItemsSource"/> 时自动由数据源同步生成。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IList<ElOption> Items => _items;

    /// <summary>数据源集合，支持 <see cref="INotifyCollectionChanged"/>；默认 null，此时可直接编辑 <see cref="Items"/>。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IEnumerable? ItemsSource
    {
        get => _itemsSource;
        set
        {
            if (ReferenceEquals(_itemsSource, value))
            {
                return;
            }

            if (_observedItemsSource is not null)
            {
                _observedItemsSource.CollectionChanged -= OnItemsSourceChanged;
                _observedItemsSource = null;
            }

            _itemsSource = value;
            if (value is INotifyCollectionChanged notifier)
            {
                _observedItemsSource = notifier;
                notifier.CollectionChanged += OnItemsSourceChanged;
            }

            RebuildItemsFromSource();
        }
    }

    /// <summary>数据源显示文本的成员路径（支持点号路径与字典键）；默认 null 时回退到对象ToString()。</summary>
    [DefaultValue(null)]
    public string? DisplayMemberPath { get; set; }

    /// <summary>数据源唯一键的成员路径（支持点号路径与字典键）；默认 null 时以对象自身作为键。</summary>
    [DefaultValue(null)]
    public string? ValueMemberPath { get; set; }

    /// <summary>数据源禁用状态的成员路径（解析为 true 时禁用）；默认 null。</summary>
    [DefaultValue(null)]
    public string? DisabledMemberPath { get; set; }

    /// <summary>右侧面板中的条目值集合（与 <see cref="ElOption.EffectiveValue"/> 对应）。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ObservableCollection<object?> TargetKeys => _targetKeys;

    /// <summary>右侧目标值集合，对齐 WPF ElTransfer.TargetValues；默认 null（使用 <see cref="TargetKeys"/>）。设置后原地同步宿主列表。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IList? TargetValues
    {
        get => _targetValues;
        set
        {
            if (ReferenceEquals(_targetValues, value))
            {
                return;
            }

            if (_observedTargetValues is not null)
            {
                _observedTargetValues.CollectionChanged -= OnExternalTargetsChanged;
                _observedTargetValues = null;
            }

            _targetValues = value;
            if (value is INotifyCollectionChanged notifier)
            {
                _observedTargetValues = notifier;
                notifier.CollectionChanged += OnExternalTargetsChanged;
            }

            SyncTargetsFromValues();
            RefreshControl();
            TargetKeysChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>左侧面板条目（不在目标值中的项），对齐 WPF ElTransfer.LeftItems。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<ElOption> LeftItems =>
        _items.Where(option => !_targetKeys.Contains(option.EffectiveValue)).ToList();

    /// <summary>右侧面板条目（按 <see cref="TargetOrder"/> 排序），对齐 WPF ElTransfer.RightItems。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<ElOption> RightItems => GetOrderedRightItems();

    /// <summary>左侧计数文字 <c>已选/总数</c>，对齐 WPF ElTransfer.LeftCountText。</summary>
    [Browsable(false)]
    public string LeftCountText => $"{LeftItems.Count}/{_items.Count}";

    /// <summary>右侧计数文字 <c>已选/总数</c>，对齐 WPF ElTransfer.RightCountText。</summary>
    [Browsable(false)]
    public string RightCountText => $"{RightItems.Count}/{_items.Count}";

    /// <summary>左侧标题，默认取 <see cref="ElWinLocale"/> 对应文案（中文为“列表 1”）；与 <see cref="TitleLeft"/> 双向同步。</summary>
    [DefaultValue("")]
    public string LeftTitle
    {
        get => _titleLeft.Length > 0 ? _titleLeft : ElWinLocale.Current.TransferLeftTitleText;
        set
        {
            _titleLeft = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>右侧标题，默认取 <see cref="ElWinLocale"/> 对应文案（中文为“列表 2”）；与 <see cref="RightTitle"/> 双向同步。</summary>
    [DefaultValue("")]
    public string RightTitle
    {
        get => _titleRight.Length > 0 ? _titleRight : ElWinLocale.Current.TransferRightTitleText;
        set
        {
            _titleRight = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>左侧标题，默认取 <see cref="ElWinLocale"/> 对应文案（中文为“列表 1”）；保留兼容别名，等价于 <see cref="LeftTitle"/>。</summary>
    [DefaultValue("")]
    public string TitleLeft
    {
        get => LeftTitle;
        set => LeftTitle = value;
    }

    /// <summary>右侧标题，默认取 <see cref="ElWinLocale"/> 对应文案（中文为“列表 2”）；保留兼容别名，等价于 <see cref="RightTitle"/>。</summary>
    [DefaultValue("")]
    public string TitleRight
    {
        get => RightTitle;
        set => RightTitle = value;
    }

    /// <summary>是否显示左右筛选输入框，默认 false。</summary>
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
            if (!value)
            {
                _leftFilterText = string.Empty;
                _rightFilterText = string.Empty;
                _activeFilterSide = -1;
            }

            Invalidate();
        }
    }

    /// <summary>筛选输入框占位提示，默认取 <see cref="ElWinLocale"/> 对应文案（中文为“请输入搜索内容”）。</summary>
    [DefaultValue("")]
    public string FilterPlaceholder
    {
        get => _filterPlaceholder.Length > 0 ? _filterPlaceholder : ElWinLocale.Current.TransferFilterPlaceholderText;
        set
        {
            _filterPlaceholder = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>自定义筛选回调（条目、筛选文本），默认 null 时按显示文本不区分大小写包含匹配。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<ElOption, string, bool>? FilterMethod { get; set; }

    /// <summary>自定义显示文本格式化回调，默认 null 时使用 <see cref="ElOption.Label"/>。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<ElOption, string>? Format { get; set; }

    /// <summary>四个移动按钮文字（顺序：向右、全部向右、向左、全部向左）；默认 null 使用箭头图标。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IList<string>? ButtonTexts { get; set; }

    /// <summary>右侧条目排序方式，默认 <see cref="ElTransferTargetOrder.Original"/>。</summary>
    [DefaultValue(ElTransferTargetOrder.Original)]
    public ElTransferTargetOrder TargetOrder
    {
        get => _targetOrder;
        set
        {
            _targetOrder = value;
            Refresh();
        }
    }

    /// <summary>左侧当前勾选的值（只读快照）。</summary>
    [Browsable(false)]
    public IReadOnlyCollection<object?> SelectedLeftKeys => _leftSelected.ToList();

    /// <summary>右侧当前勾选的值（只读快照）。</summary>
    [Browsable(false)]
    public IReadOnlyCollection<object?> SelectedRightKeys => _rightSelected.ToList();

    /// <summary>右侧列表内容变化时触发。</summary>
    public event EventHandler? TargetKeysChanged;

    /// <summary>左右两侧勾选状态变化时触发。</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>设置左右筛选文本（仅 <see cref="Filterable"/> 为 true 时生效），供程序化筛选与键盘输入复用。</summary>
    /// <param name="leftFilter">左侧筛选文本；传 null 保持原文本。</param>
    /// <param name="rightFilter">右侧筛选文本；传 null 保持原文本。</param>
    public void ApplyFilter(string? leftFilter, string? rightFilter)
    {
        if (!_filterable)
        {
            return;
        }

        if (leftFilter is not null)
        {
            _leftFilterText = leftFilter;
        }

        if (rightFilter is not null)
        {
            _rightFilterText = rightFilter;
        }

        RefreshControl();
    }

    /// <summary>把左侧已勾选条目移动到右侧。</summary>
    public void MoveToRight()
    {
        var keys = _leftSelected.Where(key => !_targetKeys.Contains(key)).ToList();
        MoveKeys(keys, toRight: true);
    }

    /// <summary>把左侧所有可用条目移动到右侧。</summary>
    public void MoveAllToRight()
    {
        var keys = GetOrderedLeftItems().Where(option => !option.Disabled).Select(option => option.EffectiveValue).ToList();
        MoveKeys(keys, toRight: true);
    }

    /// <summary>把右侧已勾选条目移回左侧。</summary>
    public void MoveToLeft()
    {
        var keys = _rightSelected.Where(key => _targetKeys.Contains(key)).ToList();
        MoveKeys(keys, toRight: false);
    }

    /// <summary>把右侧所有可用条目移回左侧。</summary>
    public void MoveAllToLeft()
    {
        var keys = GetOrderedRightItems().Where(option => !option.Disabled).Select(option => option.EffectiveValue).ToList();
        MoveKeys(keys, toRight: false);
    }

    /// <summary>清空左右两侧的勾选状态。</summary>
    public void ClearSelection()
    {
        if (_leftSelected.Count == 0 && _rightSelected.Count == 0)
        {
            return;
        }

        _leftSelected.Clear();
        _rightSelected.Clear();
        Invalidate();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (!Enabled)
        {
            return;
        }

        var step = -e.Delta / 120f * ScaleF(RowDip) * 2f;
        if (_leftPanelRect.Contains(e.Location))
        {
            _leftScrollOffset = ClampScroll(_leftScrollOffset + step, _leftVisible.Count, _leftPanelRect);
            Invalidate();
        }
        else if (_rightPanelRect.Contains(e.Location))
        {
            _rightScrollOffset = ClampScroll(_rightScrollOffset + step, _rightVisible.Count, _rightPanelRect);
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var hover = -1;
        for (var i = 0; i < _buttonRects.Length; i++)
        {
            if (!_buttonRects[i].IsEmpty && _buttonRects[i].Contains(e.Location))
            {
                hover = i;
                break;
            }
        }

        if (hover != _hoverButton)
        {
            _hoverButton = hover;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverButton != -1)
        {
            _hoverButton = -1;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!Enabled || e.Button != MouseButtons.Left)
        {
            return;
        }

        SyncTargetsFromValues();
        for (var i = 0; i < _buttonRects.Length; i++)
        {
            if (!_buttonRects[i].IsEmpty && _buttonRects[i].Contains(e.Location))
            {
                InvokeButton(i);
                return;
            }
        }

        if (_filterable)
        {
            if (!_leftFilterRect.IsEmpty && _leftFilterRect.Contains(e.Location))
            {
                _activeFilterSide = 0;
                Focus();
                Invalidate();
                return;
            }

            if (!_rightFilterRect.IsEmpty && _rightFilterRect.Contains(e.Location))
            {
                _activeFilterSide = 1;
                Focus();
                Invalidate();
                return;
            }
        }

        for (var i = 0; i < _leftRowRects.Count; i++)
        {
            var optionIndex = _leftRowStart + i;
            if (optionIndex >= _leftVisible.Count)
            {
                break;
            }

            if (!_leftRowRects[i].IsEmpty && _leftRowRects[i].Contains(e.Location))
            {
                ToggleSelection(_leftVisible[optionIndex], _leftSelected);
                return;
            }
        }

        for (var i = 0; i < _rightRowRects.Count; i++)
        {
            var optionIndex = _rightRowStart + i;
            if (optionIndex >= _rightVisible.Count)
            {
                break;
            }

            if (!_rightRowRects[i].IsEmpty && _rightRowRects[i].Contains(e.Location))
            {
                ToggleSelection(_rightVisible[optionIndex], _rightSelected);
                return;
            }
        }
    }

    /// <inheritdoc />
    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);
        if (!_filterable || _activeFilterSide < 0 || char.IsControl(e.KeyChar))
        {
            return;
        }

        var current = _activeFilterSide == 0 ? _leftFilterText : _rightFilterText;
        var updated = current + e.KeyChar;
        ApplyFilter(_activeFilterSide == 0 ? updated : null, _activeFilterSide == 1 ? updated : null);
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!_filterable || _activeFilterSide < 0)
        {
            return;
        }

        var current = _activeFilterSide == 0 ? _leftFilterText : _rightFilterText;
        string? updated = null;
        if (e.KeyCode == Keys.Back && current.Length > 0)
        {
            updated = current[..^1];
        }
        else if (e.KeyCode == Keys.Escape || e.KeyCode == Keys.Delete)
        {
            updated = string.Empty;
        }

        if (updated is not null)
        {
            ApplyFilter(_activeFilterSide == 0 ? updated : null, _activeFilterSide == 1 ? updated : null);
            e.Handled = true;
        }
    }

    /// <inheritdoc />
    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Back or Keys.Escape or Keys.Delete || base.IsInputKey(keyData);

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var disabled = !Enabled;
        var buttonArea = ScaleF(ButtonAreaDip);
        var panelWidth = Math.Max(ScaleF(80), (bounds.Width - buttonArea) / 2f);
        var leftRect = new RectangleF(bounds.X, bounds.Y, panelWidth, bounds.Height);
        var rightRect = new RectangleF(bounds.Right - panelWidth, bounds.Y, panelWidth, bounds.Height);
        _leftPanelRect = leftRect;
        _rightPanelRect = rightRect;

        SyncTargetsFromValues();
        var leftOrdered = GetOrderedLeftItems();
        var rightOrdered = GetOrderedRightItems();
        _leftVisible.Clear();
        _rightVisible.Clear();
        foreach (var option in leftOrdered)
        {
            if (MatchesFilter(option, _leftFilterText))
            {
                _leftVisible.Add(option);
            }
        }

        foreach (var option in rightOrdered)
        {
            if (MatchesFilter(option, _rightFilterText))
            {
                _rightVisible.Add(option);
            }
        }

        DrawPanel(
            g,
            theme,
            leftRect,
            LeftTitle,
            _leftVisible,
            leftOrdered.Count,
            _leftSelected,
            _leftFilterText,
            _activeFilterSide == 0,
            disabled,
            _leftRowRects,
            ref _leftScrollOffset,
            out _leftFilterRect,
            out _leftRowStart);

        DrawPanel(
            g,
            theme,
            rightRect,
            RightTitle,
            _rightVisible,
            rightOrdered.Count,
            _rightSelected,
            _rightFilterText,
            _activeFilterSide == 1,
            disabled,
            _rightRowRects,
            ref _rightScrollOffset,
            out _rightFilterRect,
            out _rightRowStart);

        var buttonWidth = ScaleF(40);
        var buttonHeight = ScaleF(30);
        var gap = ScaleF(4);
        var centerX = bounds.X + panelWidth + (bounds.Width - panelWidth * 2 - buttonWidth) / 2f;
        var centerY = bounds.Y + bounds.Height / 2f;
        var top = centerY - (buttonHeight * 2 + gap * 1.5f);
        _buttonRects[0] = new RectangleF(centerX, top, buttonWidth, buttonHeight);
        _buttonRects[1] = new RectangleF(centerX, top + buttonHeight + gap, buttonWidth, buttonHeight);
        _buttonRects[2] = new RectangleF(centerX, top + (buttonHeight + gap) * 2, buttonWidth, buttonHeight);
        _buttonRects[3] = new RectangleF(centerX, top + (buttonHeight + gap) * 3, buttonWidth, buttonHeight);
        _leftButtonRect = _buttonRects[1];
        _rightButtonRect = _buttonRects[2];

        var canRight = Enabled && _leftVisible.Any(option => !option.Disabled && _leftSelected.Contains(option.EffectiveValue));
        var canAllRight = Enabled && _leftVisible.Any(option => !option.Disabled);
        var canLeft = Enabled && _rightVisible.Any(option => !option.Disabled && _rightSelected.Contains(option.EffectiveValue));
        var canAllLeft = Enabled && _rightVisible.Any(option => !option.Disabled);
        var states = new[] { canAllRight, canRight, canLeft, canAllLeft };
        for (var i = 0; i < _buttonRects.Length; i++)
        {
            DrawActionButton(g, theme, _buttonRects[i], i < 2, states[i], _hoverButton == i && states[i], i);
        }
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _targetKeys.CollectionChanged -= OnTargetKeysChanged;
            if (_observedItemsSource is not null)
            {
                _observedItemsSource.CollectionChanged -= OnItemsSourceChanged;
                _observedItemsSource = null;
            }

            if (_observedTargetValues is not null)
            {
                _observedTargetValues.CollectionChanged -= OnExternalTargetsChanged;
                _observedTargetValues = null;
            }
        }

        base.Dispose(disposing);
    }

    private void RefreshControl()
    {
        if (!IsDisposed)
        {
            Invalidate();
        }
    }

    private void InvokeButton(int index)
    {
        switch (index)
        {
            case 0:
                MoveAllToRight();
                break;
            case 1:
                MoveToRight();
                break;
            case 2:
                MoveToLeft();
                break;
            case 3:
                MoveAllToLeft();
                break;
        }
    }

    private IReadOnlyList<ElOption> GetOrderedLeftItems() =>
        _items.Where(option => !_targetKeys.Contains(option.EffectiveValue)).ToList();

    private IReadOnlyList<ElOption> GetOrderedRightItems()
    {
        if (_targetOrder == ElTransferTargetOrder.Original)
        {
            return _items.Where(option => _targetKeys.Contains(option.EffectiveValue)).ToList();
        }

        var byKey = new Dictionary<object, ElOption>();
        foreach (var option in _items)
        {
            if (!byKey.ContainsKey(option.EffectiveValue))
            {
                byKey.Add(option.EffectiveValue, option);
            }
        }

        var ordered = new List<ElOption>();
        var keys = _targetOrder == ElTransferTargetOrder.Unshift ? _targetKeys.Reverse() : _targetKeys;
        foreach (var key in keys)
        {
            if (key is not null && byKey.TryGetValue(key, out var option) && !ordered.Contains(option))
            {
                ordered.Add(option);
            }
        }

        return ordered;
    }

    private string GetDisplayLabel(ElOption option) =>
        Format is null ? option.Label : Format(option) ?? string.Empty;

    private bool MatchesFilter(ElOption option, string filter)
    {
        var keyword = filter.Trim();
        if (keyword.Length == 0)
        {
            return true;
        }

        return FilterMethod is not null
            ? FilterMethod(option, keyword)
            : GetDisplayLabel(option).IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private void RebuildItemsFromSource()
    {
        _items.Clear();
        if (_itemsSource is not null)
        {
            foreach (var item in _itemsSource)
            {
                if (item is null)
                {
                    continue;
                }

                if (item is ElOption option)
                {
                    option.Data ??= item;
                    _items.Add(option);
                }
                else
                {
                    var key = string.IsNullOrWhiteSpace(ValueMemberPath)
                        ? item
                        : TryResolvePath(item, ValueMemberPath!, out var resolvedKey) ? resolvedKey : item;
                    var label = string.IsNullOrWhiteSpace(DisplayMemberPath)
                        ? item.ToString() ?? string.Empty
                        : TryResolvePath(item, DisplayMemberPath!, out var resolvedLabel)
                            ? resolvedLabel?.ToString() ?? string.Empty
                            : item.ToString() ?? string.Empty;
                    var disabled = !string.IsNullOrWhiteSpace(DisabledMemberPath)
                        && TryResolvePath(item, DisabledMemberPath!, out var resolvedDisabled)
                        && resolvedDisabled is true;
                    _items.Add(new ElOption(label, key) { Disabled = disabled, Data = item });
                }
            }
        }

        _leftSelected.Clear();
        _rightSelected.Clear();
        PruneSelection();
        RefreshControl();
    }

    private static bool TryResolvePath(object model, string path, out object? result)
    {
        var current = model;
        foreach (var segment in path.Split('.'))
        {
            if (current is null)
            {
                result = null;
                return false;
            }

            if (!ElMemberPathResolver.TryResolvePath(current, segment, out var next, ignoreCase: true, allowFields: true))
            {
                result = null;
                return false;
            }

            current = next;
        }

        result = current;
        return true;
    }

    private void MoveKeys(IEnumerable<object?> keys, bool toRight)
    {
        var keyList = keys.Where(key => key is not null).Distinct().ToList();
        if (keyList.Count == 0)
        {
            return;
        }

        foreach (var key in keyList)
        {
            _leftSelected.Remove(key);
            _rightSelected.Remove(key);
        }

        if (_targetValues is not null)
        {
            if (!_targetValues.IsReadOnly && !_targetValues.IsFixedSize)
            {
                _syncingExternal = true;
                try
                {
                    if (toRight)
                    {
                        foreach (var key in keyList)
                        {
                            if (!_targetValues.Cast<object?>().Any(k => Equals(k, key)))
                            {
                                _targetValues.Add(key);
                            }
                        }
                    }
                    else
                    {
                        for (var i = _targetValues.Count - 1; i >= 0; i--)
                        {
                            if (keyList.Any(key => Equals(key, _targetValues[i])))
                            {
                                _targetValues.RemoveAt(i);
                            }
                        }
                    }
                }
                finally
                {
                    _syncingExternal = false;
                }
            }
            else
            {
                var next = new List<object?>(_targetValues.Cast<object?>());
                ApplyMoveToKeys(next, keyList, toRight);
                _syncingExternal = true;
                try
                {
                    if (_observedTargetValues is not null)
                    {
                        _observedTargetValues.CollectionChanged -= OnExternalTargetsChanged;
                        _observedTargetValues = null;
                    }

                    _targetValues = next;
                    if (_targetValues is INotifyCollectionChanged notifier)
                    {
                        _observedTargetValues = notifier;
                        notifier.CollectionChanged += OnExternalTargetsChanged;
                    }
                }
                finally
                {
                    _syncingExternal = false;
                }
            }

            SyncTargetsFromValues();
        }
        else
        {
            _syncingTargets = true;
            try
            {
                ApplyMoveToKeys(_targetKeys, keyList, toRight);
            }
            finally
            {
                _syncingTargets = false;
            }
        }

        PruneSelection();
        RefreshControl();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
        TargetKeysChanged?.Invoke(this, EventArgs.Empty);
    }

    private static void ApplyMoveToKeys(IList target, List<object?> keys, bool toRight)
    {
        if (toRight)
        {
            foreach (var key in keys)
            {
                if (!target.Cast<object?>().Any(k => Equals(k, key)))
                {
                    target.Add(key);
                }
            }
        }
        else
        {
            for (var i = target.Count - 1; i >= 0; i--)
            {
                if (keys.Any(key => Equals(key, target[i])))
                {
                    target.RemoveAt(i);
                }
            }
        }
    }

    private void SyncTargetsFromValues()
    {
        if (_targetValues is null)
        {
            return;
        }

        _syncingTargets = true;
        try
        {
            _targetKeys.Clear();
            foreach (var value in _targetValues)
            {
                _targetKeys.Add(value);
            }
        }
        finally
        {
            _syncingTargets = false;
        }

        PruneSelection();
    }

    private void PruneSelection()
    {
        _leftSelected.RemoveWhere(key => _targetKeys.Contains(key));
        _rightSelected.RemoveWhere(key => !_targetKeys.Contains(key));
    }

    private void DrawPanel(
        Graphics g,
        ElWinTheme theme,
        RectangleF rect,
        string title,
        List<ElOption> options,
        int totalOptions,
        HashSet<object?> selected,
        string filterText,
        bool filterFocused,
        bool disabled,
        List<RectangleF> rowRects,
        ref float scrollOffset,
        out RectangleF filterRect,
        out int rowStart)
    {
        rowRects.Clear();
        filterRect = RectangleF.Empty;
        rowStart = 0;
        if (rect.Width <= 0 || rect.Height <= 0)
        {
            return;
        }

        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
        ElPainter.FillRounded(g, rect, radius, disabled ? theme.Color("DisabledBg") : theme.Color("BgBase"));
        ElPainter.DrawRounded(g, rect, radius, theme.Color("Border"), 1f);

        var headerH = ScaleF(HeaderDip);
        var filterH = _filterable ? ScaleF(FilterRowDip) : 0f;
        var titleColor = disabled ? theme.Color("DisabledText") : theme.Color("TextPrimary");
        var titleFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Bold, DpiScale);
        var smallFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        ElPainter.DrawText(
            g,
            title,
            new Rectangle((int)(rect.X + ScaleF(PadDip) + ScaleF(4)), (int)rect.Y, Math.Max(0, (int)(rect.Width - ScaleF(60))), (int)headerH),
            titleFont,
            titleColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

        var checkedCount = options.Count(option => selected.Contains(option.EffectiveValue));
        ElPainter.DrawText(
            g,
            $"{checkedCount}/{totalOptions}",
            new Rectangle((int)rect.X, (int)rect.Y, Math.Max(0, (int)(rect.Width - ScaleF(PadDip))), (int)headerH),
            smallFont,
            theme.Color("TextSecondary"),
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

        using var line = new Pen(theme.Color("BorderLight"), 1f);
        g.DrawLine(line, rect.X + 1, rect.Y + headerH, rect.Right - 1, rect.Y + headerH);

        if (_filterable)
        {
            filterRect = new RectangleF(
                rect.X + ScaleF(PadDip),
                rect.Y + headerH + ScaleF(4),
                Math.Max(0, rect.Width - ScaleF(PadDip) * 2),
                Math.Max(0, filterH - ScaleF(8)));
            ElPainter.FillRounded(g, filterRect, ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusSmall)), theme.Color("BgBase"));
            ElPainter.DrawRounded(
                g,
                filterRect,
                ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusSmall)),
                filterFocused ? theme.Color("Primary") : theme.Color("Border"),
                1f);
            var placeholder = filterText.Length == 0 ? FilterPlaceholder : filterText;
            ElPainter.DrawText(
                g,
                placeholder,
                Rectangle.Round(filterRect),
                smallFont,
                filterText.Length == 0 ? theme.Color("TextSecondary") : theme.Color("TextPrimary"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            g.DrawLine(line, rect.X + 1, rect.Y + headerH + filterH, rect.Right - 1, rect.Y + headerH + filterH);
        }

        var rowHeight = ScaleF(RowDip);
        var startY = rect.Y + headerH + filterH;
        var viewportH = Math.Max(0f, rect.Height - headerH - filterH);
        scrollOffset = ClampScroll(scrollOffset, options.Count, rect);
        var contentH = options.Count * rowHeight;
        var scrollable = contentH > viewportH + 0.5f;
        var scrollReserve = scrollable ? ScaleF(10) : 0f;
        var font = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        var (firstRow, lastRow) = ComputeVisibleRowRange(options.Count, rowHeight, scrollOffset, viewportH);
        rowStart = firstRow;
        var state = g.Save();
        try
        {
            g.SetClip(new RectangleF(rect.X + 1, startY, Math.Max(0, rect.Width - 2), viewportH));
            for (var i = firstRow; i <= lastRow; i++)
            {
                var option = options[i];
                var rowTop = startY + i * rowHeight - scrollOffset;
                var rowRect = new RectangleF(rect.X + 1, rowTop, Math.Max(0, rect.Width - 2 - scrollReserve), rowHeight);
                var hitTop = Math.Max(rowTop, startY);
                var hitBottom = Math.Min(rowTop + rowHeight, startY + viewportH);
                if (hitBottom <= hitTop + 0.5f)
                {
                    rowRects.Add(RectangleF.Empty);
                    continue;
                }

                rowRects.Add(new RectangleF(rowRect.X, hitTop, rowRect.Width, Math.Max(0, hitBottom - hitTop)));

                var isChecked = selected.Contains(option.EffectiveValue);
                var itemDisabled = disabled || option.Disabled;
                if (isChecked && !itemDisabled)
                {
                    ElPainter.FillRounded(g, RectangleF.Inflate(rowRect, -ScaleF(2), -ScaleF(1)), ScaleF(3), theme.Color("FillLight"));
                }

                var boxSize = ScaleF(14);
                var box = new RectangleF(rowRect.X + ScaleF(10), rowRect.Y + (rowRect.Height - boxSize) / 2f, boxSize, boxSize);
                if (isChecked)
                {
                    ElPainter.FillRounded(g, box, ScaleF(2), itemDisabled ? theme.Color("DisabledBorder") : theme.Color("Primary"));
                    using var checkPen = new Pen(theme.Color("White"), Math.Max(1f, 1.6f * DpiScale))
                    {
                        StartCap = System.Drawing.Drawing2D.LineCap.Round,
                        EndCap = System.Drawing.Drawing2D.LineCap.Round,
                    };
                    g.DrawLines(checkPen, new[]
                    {
                        new PointF(box.X + boxSize * 0.22f, box.Y + boxSize * 0.52f),
                        new PointF(box.X + boxSize * 0.43f, box.Y + boxSize * 0.72f),
                        new PointF(box.X + boxSize * 0.78f, box.Y + boxSize * 0.28f),
                    });
                }
                else
                {
                    ElPainter.FillRounded(g, box, ScaleF(2), itemDisabled ? theme.Color("DisabledBg") : theme.Color("BgBase"));
                    ElPainter.DrawRounded(g, box, ScaleF(2), itemDisabled ? theme.Color("DisabledBorder") : theme.Color("Border"), 1f);
                }

                var textLeft = box.Right + ScaleF(8);
                ElPainter.DrawText(
                    g,
                    GetDisplayLabel(option),
                    new Rectangle((int)textLeft, (int)rowRect.Y, Math.Max(0, (int)(rowRect.Right - textLeft - ScaleF(6))), (int)rowRect.Height),
                    font,
                    itemDisabled ? theme.Color("DisabledText") : theme.Color("TextRegular"),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }
        }
        finally
        {
            g.Restore(state);
        }

        if (scrollable && viewportH > 0)
        {
            var trackWidth = ScaleF(3);
            var trackRect = new RectangleF(rect.Right - ScaleF(8), startY + ScaleF(4), trackWidth, Math.Max(0, viewportH - ScaleF(8)));
            var thumbRadius = trackWidth / 2f;
            ElPainter.FillRounded(g, trackRect, thumbRadius, theme.Color("FillLight"));
            var maxScroll = Math.Max(0f, contentH - viewportH);
            var thumbHeight = Math.Min(trackRect.Height, Math.Max(ScaleF(20), trackRect.Height * viewportH / Math.Max(1f, contentH)));
            var thumbY = trackRect.Y + (trackRect.Height - thumbHeight) * (maxScroll > 0 ? scrollOffset / maxScroll : 0f);
            ElPainter.FillRounded(g, new RectangleF(trackRect.X, thumbY, trackWidth, thumbHeight), thumbRadius, theme.Color("TextPlaceholder"));
        }
    }

    /// <summary>
    /// 计算当前视口内需要绘制的行区间（含上下各 1 行缓冲），避免大列表逐行空转。
    /// </summary>
    internal static (int First, int Last) ComputeVisibleRowRange(int count, float rowHeight, float scrollOffset, float viewportHeight)
    {
        if (count <= 0 || rowHeight <= 0f || viewportHeight <= 0f)
        {
            return (0, -1);
        }

        var first = Math.Max(0, (int)Math.Floor(scrollOffset / rowHeight) - 1);
        var last = Math.Min(count - 1, (int)Math.Floor((scrollOffset + viewportHeight) / rowHeight) + 1);
        return (first, last);
    }

    private float ClampScroll(float offset, int count, RectangleF panelRect)
    {
        if (panelRect.Width <= 0 || panelRect.Height <= 0)
        {
            return 0f;
        }

        var rowHeight = ScaleF(RowDip);
        var viewport = panelRect.Height - ScaleF(HeaderDip) - (_filterable ? ScaleF(FilterRowDip) : 0f);
        var max = Math.Max(0f, count * rowHeight - viewport);
        return Math.Max(0f, Math.Min(max, offset));
    }

    private void DrawActionButton(Graphics g, ElWinTheme theme, RectangleF rect, bool pointRight, bool enabled, bool hover, int index)
    {
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
        var background = !enabled ? theme.Color("DisabledBg") : hover ? theme.Color("PrimaryLight9") : theme.Color("BgBase");
        var border = !enabled ? theme.Color("DisabledBorder") : hover ? theme.Color("Primary") : theme.Color("Border");
        var color = !enabled ? theme.Color("DisabledText") : hover ? theme.Color("Primary") : theme.Color("TextRegular");
        ElPainter.FillRounded(g, rect, radius, background);
        ElPainter.DrawRounded(g, rect, radius, border, 1f);

        var customText = ButtonTexts is not null && index < ButtonTexts.Count ? ButtonTexts[index] : null;
        if (customText is not null)
        {
            var textFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
            ElPainter.DrawText(
                g,
                customText,
                Rectangle.Round(rect),
                textFont,
                color,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            return;
        }

        var cx = rect.X + rect.Width / 2f;
        var cy = rect.Y + rect.Height / 2f;
        var halfW = ScaleF(4.5f);
        var halfH = ScaleF(4);
        var direction = pointRight ? 1 : -1;
        using var pen = new Pen(color, Math.Max(1f, 1.4f * DpiScale))
        {
            StartCap = System.Drawing.Drawing2D.LineCap.Round,
            EndCap = System.Drawing.Drawing2D.LineCap.Round,
        };
        var all = index is 0 or 3;
        var offset = all ? ScaleF(6f) : 0f;
        for (var pass = 0; pass < (all ? 2 : 1); pass++)
        {
            var shift = pass == 0 ? -offset / 2f : offset / 2f;
            g.DrawLines(pen, new[]
            {
                new PointF(cx + shift - direction * halfW, cy - halfH),
                new PointF(cx + shift + direction * halfW, cy),
                new PointF(cx + shift - direction * halfW, cy + halfH),
            });
        }
    }

    private void ToggleSelection(ElOption option, HashSet<object?> own)
    {
        if (!Enabled || option.Disabled)
        {
            return;
        }

        var key = option.EffectiveValue;
        if (!own.Remove(key))
        {
            own.Add(key);
        }

        Invalidate();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnItemsSourceChanged(object? sender, NotifyCollectionChangedEventArgs e) => RebuildItemsFromSource();

    private void OnExternalTargetsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (_syncingExternal)
        {
            return;
        }

        SyncTargetsFromValues();
        RefreshControl();
        TargetKeysChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnTargetKeysChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (_syncingTargets)
        {
            return;
        }

        if (_targetValues is not null && !_targetValues.IsReadOnly && !_targetValues.IsFixedSize)
        {
            _syncingExternal = true;
            try
            {
                _targetValues.Clear();
                foreach (var key in _targetKeys)
                {
                    _targetValues.Add(key);
                }
            }
            finally
            {
                _syncingExternal = false;
            }
        }

        PruneSelection();
        if (!IsDisposed)
        {
            Invalidate();
        }

        TargetKeysChanged?.Invoke(this, EventArgs.Empty);
    }
}
