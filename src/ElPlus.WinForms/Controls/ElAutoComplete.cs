using System.Collections;
using System.ComponentModel;
using System.Drawing;
using System.Reflection;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 自动补全输入框，对应 Element Plus 的 <c>el-autocomplete</c>。
/// 复用 <see cref="ElInput"/> 的原生文本编辑能力，支持本地候选与 <see cref="FetchSuggestions"/> 异步远程建议、
/// 防抖、属性路径显示、首项高亮、未匹配选择等 Element Plus 语义；浮层统一经 <see cref="ElWinOverlayManager"/> 创建。
/// </summary>
public class ElAutoComplete : ElInput
{
    private static readonly object PathNotFound = new();

    private readonly List<ElOption> _suggestions = new();
    private readonly System.Windows.Forms.Timer _debounceTimer = new();
    private ElOption? _selectedItem;
    private AutoCompleteList? _activeList;
    private bool _popupOpen;
    private bool _suppress;
    private bool _triggerOnFocus;
    private bool _filterSuggestions = true;
    private Func<string, Task<IEnumerable?>>? _fetchSuggestions;
    private string? _displayMemberPath;
    private string? _valueKey;
    private int _debounce;
    private int _fetchVersion;
    private string _pendingQuery = string.Empty;
    private OverlayPlacement _placement = OverlayPlacement.BottomStart;
    private bool _highlightFirstItem;
    private bool _selectWhenUnmatched;
    private bool _fitInputWidth;

    /// <summary>初始化自动补全输入框并挂接编辑器按键事件。</summary>
    public ElAutoComplete()
    {
        Editor.PreviewKeyDown += OnEditorPreviewKeyDown;
        Editor.KeyDown += OnEditorKeyDown;
        Editor.GotFocus += OnEditorGotFocus;
        _debounceTimer.Tick += OnDebounceTick;
        base.ValueChanged += (_, _) => ValueChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>候选数据源；默认按当前文本做包含过滤后展示。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IList<ElOption> Suggestions => _suggestions;

    /// <summary>最近一次从候选中选中的项；未选中时为 null。</summary>
    [Browsable(false)]
    public ElOption? SelectedItem => _selectedItem;

    /// <summary>按 <see cref="ValueKey"/> 从最近选中项提取的值；未设置 <see cref="ValueKey"/> 时返回选项的 <see cref="ElOption.Value"/>。</summary>
    [Browsable(false)]
    public object? SelectedValue => _selectedItem is null ? null : ResolveSelectedValue(_selectedItem);

    /// <summary>获得焦点且文本为空时是否也展开全部候选，默认 false。</summary>
    [DefaultValue(false)]
    public bool TriggerOnFocus
    {
        get => _triggerOnFocus;
        set => _triggerOnFocus = value;
    }

    /// <summary>是否按当前文本过滤候选（不区分大小写的包含匹配），默认 true；关闭后直接展示全部候选。</summary>
    [DefaultValue(true)]
    public bool FilterSuggestions
    {
        get => _filterSuggestions;
        set => _filterSuggestions = value;
    }

    /// <summary>是否在文本非空时显示清除按钮，默认 false；与 <see cref="ElInput.Clearable"/> 同源。</summary>
    [DefaultValue(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public new bool Clearable
    {
        get => base.Clearable;
        set => base.Clearable = value;
    }

    /// <summary>占位文本，默认 null 表示不显示；与 <see cref="ElInput.Placeholder"/> 同源。</summary>
    [DefaultValue(null)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public new string? Placeholder
    {
        get => base.Placeholder.Length == 0 ? null : base.Placeholder;
        set => base.Placeholder = value ?? string.Empty;
    }

    /// <summary>当前文本是否非空（只读）。</summary>
    [Browsable(false)]
    public new bool HasText => !string.IsNullOrEmpty(Text);

    /// <summary>输入防抖延迟（毫秒），默认 0 表示立即触发建议获取；大于 0 时延后拉取建议。</summary>
    [DefaultValue(0)]
    public int Debounce
    {
        get => _debounce;
        set => _debounce = Math.Max(0, value);
    }

    /// <summary>下拉浮层首选方位，默认 <see cref="OverlayPlacement.BottomStart"/>。</summary>
    [DefaultValue(OverlayPlacement.BottomStart)]
    public OverlayPlacement Placement
    {
        get => _placement;
        set => _placement = value;
    }

    /// <summary>从建议对象读取显示文本的属性路径（支持点分路径），默认 null 表示使用 <see cref="ElOption.Label"/> 或对象字符串。</summary>
    [DefaultValue(null)]
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? DisplayMemberPath
    {
        get => _displayMemberPath;
        set
        {
            _displayMemberPath = value;
            if (_popupOpen)
            {
                OpenSuggestions(TriggerOnFocus);
            }
        }
    }

    /// <summary>从未匹配输入或建议项提取选中值的属性路径，默认 null 表示使用输入文本或选项的 <see cref="ElOption.Value"/>。</summary>
    [DefaultValue(null)]
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? ValueKey
    {
        get => _valueKey;
        set => _valueKey = value;
    }

    /// <summary>展开候选时是否默认高亮第一项，默认 false。</summary>
    [DefaultValue(false)]
    public bool HighlightFirstItem
    {
        get => _highlightFirstItem;
        set
        {
            _highlightFirstItem = value;
            _activeList?.SetHighlightFirst(value);
        }
    }

    /// <summary>回车且没有匹配建议时是否把输入文本作为选中值，默认 false。</summary>
    [DefaultValue(false)]
    public bool SelectWhenUnmatched
    {
        get => _selectWhenUnmatched;
        set => _selectWhenUnmatched = value;
    }

    /// <summary>候选浮层宽度是否与输入框一致，默认 false。</summary>
    [DefaultValue(false)]
    public bool FitInputWidth
    {
        get => _fitInputWidth;
        set => _fitInputWidth = value;
    }

    /// <summary>异步建议获取委托；非 null 时优先于 <see cref="Suggestions"/>，默认 null。</summary>
    [Browsable(false)]
    [DefaultValue(null)]
    public Func<string, Task<IEnumerable?>>? FetchSuggestions
    {
        get => _fetchSuggestions;
        set
        {
            _fetchSuggestions = value;
            if (_popupOpen)
            {
                OpenSuggestions(TriggerOnFocus);
            }
        }
    }

    /// <summary>候选浮层是否打开；赋值 true 触发建议获取，赋值 false 关闭浮层（只读状态默认 false）。</summary>
    [Browsable(false)]
    [DefaultValue(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsDropDownOpen
    {
        get => _popupOpen;
        set
        {
            if (value)
            {
                OpenSuggestions(TriggerOnFocus);
            }
            else
            {
                CloseSuggestions();
            }
        }
    }

#pragma warning disable CS0108 // 有意隐藏基类 ElInput.ValueChanged，使事件文档与 WPF ElAutoComplete.ValueChanged 对齐（同源触发）
    /// <summary>文本变化时触发；与基类 <see cref="ElInput.ValueChanged"/> 同源。</summary>
    public event EventHandler? ValueChanged;
#pragma warning restore CS0108

    /// <summary>从候选中确认某一项时触发。</summary>
    public event EventHandler<ElOption>? SuggestionSelected;

    /// <summary>清空输入文本、选中项并关闭浮层。</summary>
    public new void Clear()
    {
        StopDebounceTimer();
        _fetchVersion++;
        _selectedItem = null;
        Text = string.Empty;
        CloseSuggestions();
    }

    /// <summary>打开或刷新候选浮层（按当前文本与 <see cref="FilterSuggestions"/> 计算候选）。</summary>
    /// <param name="allowEmptyText">文本为空时是否仍展开（用于 <see cref="TriggerOnFocus"/>）。</param>
    public void OpenSuggestions(bool allowEmptyText = false)
    {
        StopDebounceTimer();
        FetchAndShow(Text, allowEmptyText);
    }

    /// <summary>关闭候选浮层（若当前已打开）并取消等待中的防抖或异步获取。</summary>
    public void CloseSuggestions()
    {
        StopDebounceTimer();
        if (!_popupOpen)
        {
            return;
        }

        ElWinOverlayManager.HideDropdown();
        ElWinOverlayManager.HidePopover();
    }

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        if (_suppress)
        {
            return;
        }

        _selectedItem = null;
        if (string.IsNullOrEmpty(Text))
        {
            StopDebounceTimer();
            _fetchVersion++;
            CloseSuggestions();
            return;
        }

        if (Debounce > 0)
        {
            ScheduleFetch(Text);
        }
        else
        {
            OpenSuggestions(TriggerOnFocus);
        }
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        if (!Enabled)
        {
            CloseSuggestions();
        }
    }

    private void OnEditorPreviewKeyDown(object? sender, PreviewKeyDownEventArgs e)
    {
        if (e.KeyCode is Keys.Down or Keys.Up or Keys.Enter)
        {
            e.IsInputKey = true;
        }
    }

    private void OnEditorGotFocus(object? sender, EventArgs e)
    {
        if (TriggerOnFocus)
        {
            OpenSuggestions(true);
        }
    }

    private void OnEditorKeyDown(object? sender, KeyEventArgs e)
    {
        if (!Enabled)
        {
            return;
        }

        switch (e.KeyCode)
        {
            case Keys.Down:
                if (_popupOpen)
                {
                    _activeList?.MoveHover(1);
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
                else if (_suggestions.Count > 0 || FetchSuggestions is not null)
                {
                    OpenSuggestions(TriggerOnFocus);
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }

                break;
            case Keys.Up:
                if (_popupOpen)
                {
                    _activeList?.MoveHover(-1);
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }

                break;
            case Keys.Enter:
                if (_popupOpen && _activeList is not null)
                {
                    if (_activeList.HasHover)
                    {
                        _activeList.CommitHovered();
                    }
                    else if (SelectWhenUnmatched)
                    {
                        SelectUnmatchedText();
                    }

                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
                else if (SelectWhenUnmatched)
                {
                    SelectUnmatchedText();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }

                break;
            case Keys.Escape:
                if (_popupOpen)
                {
                    CloseSuggestions();
                    e.Handled = true;
                }

                break;
        }
    }

    private void OnDebounceTick(object? sender, EventArgs e)
    {
        _debounceTimer.Stop();
        var query = _pendingQuery;
        _pendingQuery = string.Empty;
        FetchAndShow(query, TriggerOnFocus);
    }

    private void ScheduleFetch(string query)
    {
        StopDebounceTimer();
        _fetchVersion++;
        _pendingQuery = query;
        _debounceTimer.Interval = Math.Max(1, Debounce);
        _debounceTimer.Start();
    }

    private void StopDebounceTimer()
    {
        _debounceTimer.Stop();
        _pendingQuery = string.Empty;
    }

    private void FetchAndShow(string query, bool allowEmptyText)
    {
        var version = ++_fetchVersion;
        if (FetchSuggestions is not null)
        {
            Task<IEnumerable?> task;
            try
            {
                task = FetchSuggestions(query);
            }
            catch (Exception)
            {
                return;
            }

            if (task is null)
            {
                return;
            }

            if (!task.IsCompleted)
            {
                TaskScheduler scheduler;
                try
                {
                    scheduler = TaskScheduler.FromCurrentSynchronizationContext();
                }
                catch (InvalidOperationException)
                {
                    scheduler = TaskScheduler.Default;
                }

                _ = task.ContinueWith(
                    completed => ApplyFetched(version, completed),
                    CancellationToken.None,
                    TaskContinuationOptions.None,
                    scheduler);
                return;
            }

            ApplyFetched(version, task);
            return;
        }

        ShowOptions(BuildLocalOptions(query, allowEmptyText));
    }

    private void ApplyFetched(int version, Task<IEnumerable?> task)
    {
        if (version != _fetchVersion || IsDisposed || task.IsFaulted || task.IsCanceled)
        {
            return;
        }

        ShowOptions(BuildFetchedOptions(task.Result));
    }

    private IReadOnlyList<ElOption> BuildLocalOptions(string query, bool allowEmptyText)
    {
        if (string.IsNullOrEmpty(query) && !allowEmptyText)
        {
            return Array.Empty<ElOption>();
        }

        var items = new List<ElOption>();
        foreach (var option in _suggestions)
        {
            var label = ResolveLabel(option);
            if (FilterSuggestions && !string.IsNullOrEmpty(query) &&
                !label.Contains(query, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            items.Add(new ElOption(label, option.Value));
        }

        return items;
    }

    private IReadOnlyList<ElOption> BuildFetchedOptions(IEnumerable? items)
    {
        var result = new List<ElOption>();
        if (items is null)
        {
            return result;
        }

        foreach (var item in items)
        {
            if (item is ElOption option)
            {
                result.Add(new ElOption(ResolveLabel(option), option.Value));
            }
            else
            {
                result.Add(new ElOption(ResolveLabel(item), item));
            }
        }

        return result;
    }

    private void ShowOptions(IReadOnlyList<ElOption> items)
    {
        if (IsDisposed || !Enabled || !IsHandleCreated || FindForm() is null || items.Count == 0)
        {
            CloseSuggestions();
            return;
        }

        CloseSuggestions();
        var list = new AutoCompleteList(items, Theme, DpiScale, HighlightFirstItem)
        {
            Width = FitInputWidth ? Width : Math.Max(Width, ScaleDip(220)),
        };
        list.Commit += OnListCommit;
        _activeList = list;
        _popupOpen = true;
        if (Placement == OverlayPlacement.BottomStart)
        {
            ElWinOverlayManager.ShowDropdown(this, list, list.Width, OnDropdownClosed);
        }
        else
        {
            list.Height = list.GetPreferredSize(Size.Empty).Height;
            ElWinOverlayManager.ShowPopover(this, list, null, Placement, OnDropdownClosed);
        }

        Invalidate();
    }

    private string ResolveLabel(ElOption option)
    {
        if (string.IsNullOrWhiteSpace(DisplayMemberPath))
        {
            return option.Label;
        }

        var source = option.Value ?? (object)option;
        var resolved = ResolvePath(source, DisplayMemberPath);
        return ReferenceEquals(resolved, PathNotFound) ? option.Label : resolved?.ToString() ?? option.Label;
    }

    private string ResolveLabel(object? item)
    {
        if (item is null)
        {
            return string.Empty;
        }

        if (string.IsNullOrWhiteSpace(DisplayMemberPath))
        {
            return item.ToString() ?? string.Empty;
        }

        var resolved = ResolvePath(item, DisplayMemberPath);
        return ReferenceEquals(resolved, PathNotFound) ? item.ToString() ?? string.Empty : resolved?.ToString() ?? string.Empty;
    }

    private object? ResolveSelectedValue(ElOption option)
    {
        var source = option.Value ?? (object)option;
        if (string.IsNullOrWhiteSpace(ValueKey))
        {
            return source;
        }

        var resolved = ResolvePath(source, ValueKey);
        return ReferenceEquals(resolved, PathNotFound) ? source : resolved;
    }

    private static object? ResolvePath(object? source, string path)
    {
        if (source is null || string.IsNullOrWhiteSpace(path))
        {
            return PathNotFound;
        }

        object? current = source;
        foreach (var part in path.Split('.'))
        {
            if (string.IsNullOrWhiteSpace(part))
            {
                return PathNotFound;
            }

            if (current is IDictionary dictionary)
            {
                if (!dictionary.Contains(part))
                {
                    return PathNotFound;
                }

                current = dictionary[part];
                continue;
            }

            var property = current?.GetType().GetProperty(part, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (property is null || !property.CanRead)
            {
                return PathNotFound;
            }

            current = property.GetValue(current);
        }

        return current;
    }

    private void SelectUnmatchedText()
    {
        StopDebounceTimer();
        _fetchVersion++;
        CloseSuggestions();
        var unmatched = new ElOption(Text, ResolveUnmatchedValue(Text));
        _selectedItem = unmatched;
        Invalidate();
        SuggestionSelected?.Invoke(this, unmatched);
    }

    private object? ResolveUnmatchedValue(string text)
    {
        if (string.IsNullOrWhiteSpace(ValueKey))
        {
            return text;
        }

        var resolved = ResolvePath(text, ValueKey);
        return ReferenceEquals(resolved, PathNotFound) ? text : resolved;
    }

    private void OnListCommit(ElOption option)
    {
        CloseSuggestions();
        CommitSuggestion(option);
    }

    private void CommitSuggestion(ElOption option)
    {
        _suppress = true;
        try
        {
            _selectedItem = option;
            Text = option.Label;
        }
        finally
        {
            _suppress = false;
        }

        if (IsHandleCreated && !Editor.IsDisposed)
        {
            Editor.SelectionStart = Editor.TextLength;
        }

        Invalidate();
        SuggestionSelected?.Invoke(this, option);
    }

    private void OnDropdownClosed()
    {
        if (_activeList is not null)
        {
            _activeList.Commit -= OnListCommit;
            _activeList = null;
        }

        _popupOpen = false;
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _fetchVersion++;
            _debounceTimer.Tick -= OnDebounceTick;
            _debounceTimer.Dispose();
            if (_popupOpen)
            {
                CloseSuggestions();
            }
        }

        base.Dispose(disposing);
    }
}

/// <summary>自动补全候选列表：最多同时显示 8 行，支持悬停与滚轮滚动。</summary>
internal sealed class AutoCompleteList : Control
{
    private const int RowDip = 32;
    private const int PadDip = 4;
    private const int MaxVisibleRows = 8;

    private readonly IReadOnlyList<ElOption> _items;
    private readonly ElWinTheme _theme;
    private readonly float _scale;
    private readonly int _itemHeight;
    private readonly int _pad;
    private readonly List<RectangleF> _rowRects = new();
    private int _hoverIndex = -1;
    private int _offset;

    public AutoCompleteList(IReadOnlyList<ElOption> items, ElWinTheme theme, float scale, bool highlightFirst = false)
    {
        _items = items;
        _theme = theme;
        _scale = scale <= 0 ? 1f : scale;
        _itemHeight = Math.Max(1, (int)Math.Round(RowDip * _scale));
        _pad = Math.Max(1, (int)Math.Round(PadDip * _scale));
        if (highlightFirst && _items.Count > 0)
        {
            _hoverIndex = 0;
        }

        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw,
            true);
        BackColor = theme.Color("BgOverlay");
    }

    /// <summary>候选被确认时触发。</summary>
    public event Action<ElOption>? Commit;

    /// <summary>当前是否有高亮项。</summary>
    public bool HasHover => _hoverIndex >= 0 && _hoverIndex < _items.Count;

    public override Size GetPreferredSize(Size proposedSize)
    {
        var rows = Math.Min(Math.Max(1, _items.Count), MaxVisibleRows);
        var width = proposedSize.Width > 0 ? proposedSize.Width : 180;
        return new Size(Math.Max(1, width), rows * _itemHeight + _pad * 2);
    }

    /// <summary>按方向键移动悬停项（循环）。</summary>
    public void MoveHover(int delta)
    {
        if (_items.Count == 0)
        {
            return;
        }

        var index = _hoverIndex < 0 ? (delta > 0 ? -1 : 0) : _hoverIndex;
        index = (index + delta + _items.Count) % _items.Count;
        _hoverIndex = index;
        EnsureVisible();
        Invalidate();
    }

    /// <summary>设置是否高亮首项（用于 <see cref="ElAutoComplete.HighlightFirstItem"/> 变更）。</summary>
    public void SetHighlightFirst(bool enabled)
    {
        _hoverIndex = enabled && _items.Count > 0 ? 0 : -1;
        _offset = 0;
        EnsureVisible();
        Invalidate();
    }

    /// <summary>确认当前悬停项。</summary>
    public void CommitHovered()
    {
        if (_hoverIndex >= 0 && _hoverIndex < _items.Count)
        {
            Commit?.Invoke(_items[_hoverIndex]);
        }
    }

    /// <summary>按索引确认候选项（供测试与程序化调用）。</summary>
    public void Activate(int index)
    {
        if (index >= 0 && index < _items.Count)
        {
            Commit?.Invoke(_items[index]);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.Clear(_theme.Color("BgOverlay"));
        _rowRects.Clear();
        using var font = _theme.CreateFont((float)_theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, _scale);
        var visibleRows = Math.Min(MaxVisibleRows, Math.Max(0, _items.Count - _offset));
        for (var row = 0; row < visibleRows; row++)
        {
            var index = _offset + row;
            var rect = new RectangleF(_pad, _pad + row * _itemHeight, Math.Max(1, Width - _pad * 2), _itemHeight);
            _rowRects.Add(rect);
            if (index == _hoverIndex)
            {
                ElPainter.FillRounded(g, RectangleF.Inflate(rect, 0, -PxF(1)), PxF(4), _theme.Color("FillLight"));
            }

            ElPainter.DrawText(
                g,
                _items[index].Label,
                Rectangle.Round(rect),
                font,
                _theme.Color("TextRegular"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var index = HitRow(e.Location);
        if (index >= 0 && index != _hoverIndex)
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

        var row = HitRow(e.Location);
        if (row >= 0)
        {
            Activate(_offset + row);
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        var maxOffset = Math.Max(0, _items.Count - MaxVisibleRows);
        var next = Math.Clamp(_offset + (e.Delta > 0 ? -1 : 1), 0, maxOffset);
        if (next != _offset)
        {
            _offset = next;
            Invalidate();
        }
    }

    private void EnsureVisible()
    {
        if (_hoverIndex < 0)
        {
            return;
        }

        if (_hoverIndex < _offset)
        {
            _offset = _hoverIndex;
        }
        else if (_hoverIndex >= _offset + MaxVisibleRows)
        {
            _offset = _hoverIndex - MaxVisibleRows + 1;
        }
    }

    private int HitRow(Point point)
    {
        for (var i = 0; i < _rowRects.Count; i++)
        {
            if (_rowRects[i].Contains(point))
            {
                return i;
            }
        }

        return -1;
    }

    private float PxF(float dip) => dip * _scale;
}
