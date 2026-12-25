using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>标签页面板，对应 Element Plus 的 <c>el-tab-pane</c>；业务控件添加到本面板的 <see cref="Control.Controls"/>。</summary>
public class ElTabPane : Panel
{
    private string _header = string.Empty;
    private bool _disabled;
    private bool _hasLoaded;

    /// <summary>初始化标签页面板。</summary>
    public ElTabPane()
    {
        BackColor = Color.Transparent;
    }

    /// <summary>标签标题文本，默认空字符串。</summary>
    [DefaultValue("")]
    public string Header
    {
        get => _header;
        set => _header = value ?? string.Empty;
    }

    /// <summary>是否禁用该标签，默认 false。</summary>
    [DefaultValue(false)]
    public bool Disabled
    {
        get => _disabled;
        set => _disabled = value;
    }

    /// <summary>面板内容是否已完成首次展示（<see cref="ElTabs.Lazy"/> 延迟加载标记），默认 false；由 <see cref="ElTabs"/> 维护。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool HasLoaded
    {
        get => _hasLoaded;
        set => _hasLoaded = value;
    }
}

/// <summary>
/// 标签页容器，对应 Element Plus 的 <c>el-tabs</c>。
/// 通过 <see cref="Items"/> 添加 <see cref="ElTabPane"/>，支持默认 / 卡片风格、四个标签位置、禁用项、可关闭、可编辑、延迟加载与键盘切换。
/// </summary>
public class ElTabs : ElControlBase
{
    private readonly ObservableCollection<ElTabPane> _items = new();
    private readonly List<RectangleF> _tabRects = new();
    private readonly List<RectangleF> _closeRects = new();
    private ElTabPane? _selectedPane;
    private ElTabsType _type = ElTabsType.Default;
    private ElTabsPosition _tabPosition = ElTabsPosition.Top;
    private bool _closable;
    private bool _addable;
    private bool _editable;
    private bool _lazy;
    private bool _stretch;
    private int _hoverIndex = -1;
    private bool _hoverAddButton;
    private RectangleF _addButtonRect;

    /// <summary>初始化标签页容器。</summary>
    public ElTabs()
    {
        TabStop = true;
        Size = new Size(440, 240);
        AccessibleRole = AccessibleRole.PageTabList;
        _items.CollectionChanged += OnItemsCollectionChanged;
    }

    /// <summary>标签页面板集合；增删自动同步到控件树。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ObservableCollection<ElTabPane> Items => _items;

    /// <summary>当前选中的面板；未选中时为 null。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ElTabPane? SelectedPane
    {
        get => _selectedPane;
        set => SelectPane(value ?? (Items.Count > 0 ? Items[0] : null), true);
    }

    /// <summary>当前选中面板的 <see cref="Control.Name"/>；设置时按名称选中对应面板，未选中时为 null。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? SelectedName
    {
        get => _selectedPane?.Name;
        set
        {
            var pane = _items.FirstOrDefault(p => string.Equals(p.Name, value, StringComparison.Ordinal));
            if (pane is not null && !pane.Disabled)
            {
                SelectPane(pane, true);
            }
        }
    }

    /// <summary>标签页风格，默认 <see cref="ElTabsType.Default"/>。</summary>
    [DefaultValue(ElTabsType.Default)]
    public ElTabsType Type
    {
        get => _type;
        set
        {
            _type = value;
            Invalidate();
        }
    }

    /// <summary>标签页位置，默认 <see cref="ElTabsPosition.Top"/>。</summary>
    [DefaultValue(ElTabsPosition.Top)]
    public ElTabsPosition TabPosition
    {
        get => _tabPosition;
        set
        {
            _tabPosition = value;
            PerformLayout();
            Invalidate();
        }
    }

    /// <summary>是否显示每个标签的关闭按钮，默认 false。</summary>
    [DefaultValue(false)]
    public bool Closable
    {
        get => _closable;
        set
        {
            _closable = value;
            PerformLayout();
            Invalidate();
        }
    }

    /// <summary>是否允许新增标签（模板显示新增按钮），默认 false。</summary>
    [DefaultValue(false)]
    public bool Addable
    {
        get => _addable;
        set
        {
            if (_addable == value)
            {
                return;
            }

            _addable = value;
            Invalidate();
        }
    }

    /// <summary>是否启用可编辑模式（同时允许新增与关闭标签），默认 false。</summary>
    [DefaultValue(false)]
    public bool Editable
    {
        get => _editable;
        set
        {
            if (_editable == value)
            {
                return;
            }

            _editable = value;
            PerformLayout();
            Invalidate();
        }
    }

    /// <summary>是否延迟渲染未访问过的面板内容（未访问面板的 <see cref="ElTabPane.HasLoaded"/> 保持 false），默认 false。</summary>
    [DefaultValue(false)]
    public bool Lazy
    {
        get => _lazy;
        set
        {
            if (_lazy == value)
            {
                return;
            }

            _lazy = value;
            if (!value)
            {
                foreach (var pane in _items)
                {
                    pane.HasLoaded = true;
                }
            }

            PerformLayout();
            Invalidate();
        }
    }

    /// <summary>是否等宽拉伸标签以填满标签栏，默认 false。</summary>
    [DefaultValue(false)]
    public bool Stretch
    {
        get => _stretch;
        set
        {
            _stretch = value;
            PerformLayout();
            Invalidate();
        }
    }

    /// <summary>切换离开当前面板前的拦截回调（参数依次为待进入面板、当前面板）；返回 false 阻止切换，默认 null。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<ElTabPane, ElTabPane, bool>? BeforeLeave { get; set; }

    /// <summary>是否显示新增按钮，对齐 WPF ElTabs.CanAdd（<see cref="Addable"/> 或 <see cref="Editable"/>）。</summary>
    [Browsable(false)]
    public bool CanAdd => _addable || _editable;

    /// <summary>是否显示关闭按钮，对齐 WPF ElTabs.CanClose（<see cref="Closable"/> 或 <see cref="Editable"/>）。</summary>
    [Browsable(false)]
    public bool CanClose => _closable || _editable;

    /// <summary>标签项高度（DIP），默认 40；对齐 WPF ElTabs.ItemHeight。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int ItemHeight => HeaderHeight;

    /// <summary>标签项水平内边距（左右对称，DIP），默认 16；对齐 WPF ElTabs.ItemPadding。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int ItemPadding => ScaleDip(16);

    /// <summary>标签切换时触发。</summary>
    public event EventHandler<ElTabChangeEventArgs>? TabChange;

    /// <summary>选中项变化时触发，对齐 WPF ElTabs.SelectionChanged；与 <see cref="TabChange"/> 同时触发。</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>点击标签标题时触发（在切换选中项之前），对齐 WPF ElTabs.TabClick。</summary>
    public event EventHandler<ElTabPane>? TabClick;

    /// <summary>点击关闭按钮或在 <see cref="TabRemove"/> 未取消时移除面板后触发，对齐 WPF ElTabs.TabRemove。</summary>
    public event EventHandler<ElTabRemoveEventArgs>? TabRemove;

    /// <summary>通过新增按钮或 <see cref="AddPane()"/> 新增面板时触发，对齐 WPF ElTabs.TabAdd。</summary>
    public event EventHandler<ElTabPane>? TabAdd;

    /// <summary>选中指定面板，对齐 WPF ElTabs.SelectPane：禁用或不属于本容器的面板忽略。</summary>
    /// <param name="pane">目标面板。</param>
    /// <exception cref="ArgumentNullException">pane 为 null。</exception>
    public void SelectPane(ElTabPane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        if (pane.Disabled || !Items.Contains(pane))
        {
            return;
        }

        SelectPane(pane, true);
    }

    /// <summary>新增并返回一个自动命名（<c>tab-N</c>）的标签页面板并选中，触发 <see cref="TabAdd"/>。</summary>
    /// <returns>新建的面板。</returns>
    public ElTabPane AddPane()
    {
        var index = Items.Count + 1;
        var name = $"tab-{index}";
        while (Items.Any(p => string.Equals(p.Name, name, StringComparison.Ordinal)))
        {
            index++;
            name = $"tab-{index}";
        }

        var pane = new ElTabPane { Name = name, Header = "新标签" };
        Items.Add(pane);
        SelectPane(pane, true);
        TabAdd?.Invoke(this, pane);
        return pane;
    }

    /// <summary>新增并返回一个标签页面板。</summary>
    /// <param name="header">标签标题。</param>
    /// <param name="name">面板名称（可选）。</param>
    public ElTabPane AddPane(string header, string? name = null)
    {
        var pane = new ElTabPane { Header = header, Name = name ?? string.Empty };
        Items.Add(pane);
        return pane;
    }

    /// <summary>按索引选中标签页；越界忽略。</summary>
    /// <param name="index">标签索引。</param>
    public void Select(int index)
    {
        if (index >= 0 && index < Items.Count && !Items[index].Disabled)
        {
            SelectPane(Items[index], true);
        }
    }

    /// <summary>按名称选中标签页；不存在时忽略。</summary>
    /// <param name="name">面板名称。</param>
    public void Select(string name)
    {
        var pane = Items.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.Ordinal));
        if (pane is not null && !pane.Disabled)
        {
            SelectPane(pane, true);
        }
    }

    /// <summary>关闭（移除）指定面板；<see cref="TabRemove"/> 可设置取消以阻止关闭。</summary>
    /// <param name="pane">待关闭的面板。</param>
    /// <exception cref="ArgumentNullException">pane 为 null。</exception>
    public void ClosePane(ElTabPane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        if (!Items.Contains(pane))
        {
            return;
        }

        var args = new ElTabRemoveEventArgs(pane);
        TabRemove?.Invoke(this, args);
        if (args.Cancel)
        {
            return;
        }

        Items.Remove(pane);
    }

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (_selectedPane is null && _items.Count > 0)
        {
            SelectPane(FirstEnabledPane(), false);
        }
    }

    /// <inheritdoc />
    protected override void OnThemeChanged()
    {
        Invalidate(true);
        base.OnThemeChanged();
    }

    /// <inheritdoc />
    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (!_lazy)
        {
            foreach (var pane in _items)
            {
                pane.HasLoaded = true;
            }
        }

        var content = ContentRect;
        foreach (var pane in _items)
        {
            var visible = ReferenceEquals(pane, _selectedPane)
                && !pane.Disabled
                && (!_lazy || pane.HasLoaded);
            pane.Visible = visible;
            if (visible)
            {
                pane.SetBounds(content.X, content.Y, Math.Max(0, content.Width), Math.Max(0, content.Height));
            }
        }

        RecalculateTabRects();
    }

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        g.Clear(theme.Color("BgBase"));
        var header = HeaderRect;
        var isVertical = TabPosition is ElTabsPosition.Left or ElTabsPosition.Right;
        var headerThickness = HeaderHeight;

        using var background = new SolidBrush(theme.Color("FillLight"));
        using var pen = new Pen(theme.Color("BorderLight"), 1f);
        if (Type == ElTabsType.Card)
        {
            g.FillRectangle(background, header.X, header.Y, header.Width, header.Height);
        }

        switch (TabPosition)
        {
            case ElTabsPosition.Top:
                g.DrawLine(pen, 0, headerThickness - 1, Width, headerThickness - 1);
                break;
            case ElTabsPosition.Bottom:
                g.DrawLine(pen, 0, header.Y, Width, header.Y);
                break;
            case ElTabsPosition.Left:
                g.DrawLine(pen, header.Right - 1, 0, header.Right - 1, Height);
                break;
            case ElTabsPosition.Right:
                g.DrawLine(pen, header.X, 0, header.X, Height);
                break;
        }

        RecalculateTabRects();
        using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        using var closeFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeMedium), FontStyle.Regular, DpiScale);
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));

        for (var i = 0; i < _items.Count && i < _tabRects.Count; i++)
        {
            var pane = _items[i];
            var rect = _tabRects[i];
            var selected = ReferenceEquals(pane, _selectedPane);
            var textColor = pane.Disabled
                ? theme.Color("DisabledText")
                : selected || i == _hoverIndex
                    ? theme.Color("Primary")
                    : theme.Color("TextRegular");

            if (selected)
            {
                if (Type == ElTabsType.Card)
                {
                    ElPainter.FillRounded(g, rect, radius, theme.Color("BgBase"));
                    ElPainter.DrawRounded(g, rect, radius, theme.Color("BorderLight"), 1f);
                    using var cover = new SolidBrush(theme.Color("BgBase"));
                    switch (TabPosition)
                    {
                        case ElTabsPosition.Top:
                            g.FillRectangle(cover, rect.X + 1, rect.Bottom - ScaleF(2), rect.Width - 2, ScaleF(3));
                            break;
                        case ElTabsPosition.Bottom:
                            g.FillRectangle(cover, rect.X + 1, rect.Y - ScaleF(1), rect.Width - 2, ScaleF(3));
                            break;
                        case ElTabsPosition.Left:
                            g.FillRectangle(cover, rect.Right - ScaleF(2), rect.Y + 1, ScaleF(3), rect.Height - 2);
                            break;
                        case ElTabsPosition.Right:
                            g.FillRectangle(cover, rect.X - ScaleF(1), rect.Y + 1, ScaleF(3), rect.Height - 2);
                            break;
                    }
                }
                else
                {
                    var underlineThickness = ScaleF(2f);
                    using var underline = new SolidBrush(theme.Color("Primary"));
                    if (isVertical)
                    {
                        var ux = TabPosition == ElTabsPosition.Left ? rect.Right - underlineThickness - ScaleF(2) : rect.X + ScaleF(2);
                        g.FillRectangle(underline, ux, rect.Y + ScaleF(4), underlineThickness, Math.Max(0, rect.Height - ScaleF(8)));
                    }
                    else
                    {
                        var uy = TabPosition == ElTabsPosition.Top ? rect.Bottom - underlineThickness - ScaleF(4) : rect.Y + ScaleF(4);
                        g.FillRectangle(underline, rect.X + ScaleF(8), uy, Math.Max(0, rect.Width - ScaleF(16)), underlineThickness);
                    }
                }
            }

            if (Type == ElTabsType.Card && !selected)
            {
                ElPainter.FillRounded(g, rect, radius, theme.Color("FillLight"));
            }

            var textRect = CanClose
                ? new RectangleF(rect.X, rect.Y, Math.Max(0, rect.Width - ScaleF(22f)), rect.Height)
                : rect;
            ElPainter.DrawText(
                g,
                pane.Header,
                Rectangle.Round(textRect),
                font,
                textColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

            if (CanClose && i < _closeRects.Count)
            {
                ElPainter.DrawText(
                    g,
                    "×",
                    Rectangle.Round(_closeRects[i]),
                    closeFont,
                    i == _hoverIndex ? theme.Color("TextPrimary") : theme.Color("TextSecondary"),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }
        }

        if (CanAdd && !_addButtonRect.IsEmpty)
        {
            ElPainter.DrawText(
                g,
                "+",
                Rectangle.Round(_addButtonRect),
                closeFont,
                _hoverAddButton ? theme.Color("Primary") : theme.Color("TextSecondary"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }

        if (Focused && ShowFocusCues && Enabled)
        {
            ElPainter.DrawFocusRing(g, RectangleF.Inflate(bounds, -1, -1), ScaleF(2f), theme.Color("Primary"), ScaleF(1.5f));
        }
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var index = HitTestTab(e.Location);
        var hoverAdd = CanAdd && !_addButtonRect.IsEmpty && _addButtonRect.Contains(e.Location);
        if (index != _hoverIndex || hoverAdd != _hoverAddButton)
        {
            _hoverIndex = index;
            _hoverAddButton = hoverAdd;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoverIndex = -1;
        _hoverAddButton = false;
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left || !Enabled)
        {
            return;
        }

        if (CanAdd && !_addButtonRect.IsEmpty && _addButtonRect.Contains(e.Location))
        {
            AddPane();
            return;
        }

        var index = HitTestTab(e.Location);
        if (index < 0)
        {
            return;
        }

        var pane = _items[index];
        if (CanClose && index < _closeRects.Count && _closeRects[index].Contains(e.Location))
        {
            ClosePane(pane);
            return;
        }

        if (!pane.Disabled)
        {
            TabClick?.Invoke(this, pane);
            SelectPane(pane, true);
        }
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!Enabled || _items.Count == 0)
        {
            return;
        }

        var delta = e.KeyCode switch
        {
            Keys.Left or Keys.Up => -1,
            Keys.Right or Keys.Down => 1,
            _ => 0,
        };
        if (delta == 0)
        {
            return;
        }

        var index = _selectedPane is null ? -1 : _items.IndexOf(_selectedPane);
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
                SelectPane(_items[index], true);
                e.Handled = true;
                break;
            }
        }
    }

    /// <inheritdoc />
    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Left or Keys.Right or Keys.Up or Keys.Down || base.IsInputKey(keyData);

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _items.CollectionChanged -= OnItemsCollectionChanged;
        }

        base.Dispose(disposing);
    }

    private int HeaderHeight => ScaleDip(40);

    private int HeaderLength => ScaleDip(96);

    private bool IsVertical => TabPosition is ElTabsPosition.Left or ElTabsPosition.Right;

    private Rectangle HeaderRect => TabPosition switch
    {
        ElTabsPosition.Top => new Rectangle(0, 0, Math.Max(0, Width), HeaderHeight),
        ElTabsPosition.Bottom => new Rectangle(0, Math.Max(0, Height - HeaderHeight), Math.Max(0, Width), HeaderHeight),
        ElTabsPosition.Left => new Rectangle(0, 0, HeaderLength, Math.Max(0, Height)),
        ElTabsPosition.Right => new Rectangle(Math.Max(0, Width - HeaderLength), 0, HeaderLength, Math.Max(0, Height)),
        _ => new Rectangle(0, 0, Math.Max(0, Width), HeaderHeight),
    };

    private Rectangle ContentRect => TabPosition switch
    {
        ElTabsPosition.Top => new Rectangle(0, HeaderHeight, Math.Max(0, Width), Math.Max(0, Height - HeaderHeight)),
        ElTabsPosition.Bottom => new Rectangle(0, 0, Math.Max(0, Width), Math.Max(0, Height - HeaderHeight)),
        ElTabsPosition.Left => new Rectangle(HeaderLength, 0, Math.Max(0, Width - HeaderLength), Math.Max(0, Height)),
        ElTabsPosition.Right => new Rectangle(0, 0, Math.Max(0, Width - HeaderLength), Math.Max(0, Height)),
        _ => new Rectangle(0, HeaderHeight, Math.Max(0, Width), Math.Max(0, Height - HeaderHeight)),
    };

    private ElTabPane? FirstEnabledPane() => _items.FirstOrDefault(p => !p.Disabled);

    private void OnItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems is not null)
        {
            foreach (ElTabPane pane in e.OldItems)
            {
                pane.BackColor = Color.Transparent;
                if (Controls.Contains(pane))
                {
                    Controls.Remove(pane);
                }
            }
        }

        if (e.NewItems is not null)
        {
            foreach (ElTabPane pane in e.NewItems)
            {
                pane.BackColor = Color.Transparent;
                if (!Controls.Contains(pane))
                {
                    Controls.Add(pane);
                }

                pane.Visible = false;
            }
        }

        if (_selectedPane is not null && !_items.Contains(_selectedPane))
        {
            _selectedPane = null;
        }

        if (_selectedPane is null)
        {
            var next = e.NewItems is not null && e.NewItems.Count > 0 ? e.NewItems[0] as ElTabPane : FirstEnabledPane();
            SelectPane(next is not null && !next.Disabled ? next : FirstEnabledPane(), false);
        }

        PerformLayout();
        Invalidate();
    }

    private void SelectPane(ElTabPane? pane, bool raiseEvent)
    {
        if (ReferenceEquals(_selectedPane, pane) || (pane is not null && pane.Disabled))
        {
            return;
        }

        if (pane is not null && _selectedPane is not null && BeforeLeave is not null && !BeforeLeave(pane, _selectedPane))
        {
            return;
        }

        var old = _selectedPane;
        _selectedPane = pane;
        if (pane is not null)
        {
            pane.HasLoaded = true;
            if (!_items.Contains(pane))
            {
                _items.Add(pane);
            }
        }

        PerformLayout();
        Invalidate();
        if (raiseEvent)
        {
            TabChange?.Invoke(this, new ElTabChangeEventArgs(old, pane));
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void RecalculateTabRects()
    {
        _tabRects.Clear();
        _closeRects.Clear();
        _addButtonRect = RectangleF.Empty;
        if (_items.Count == 0)
        {
            return;
        }

        var header = HeaderRect;
        var scale = DpiScale;
        var padX = ScaleF(16f);
        var gap = ScaleF(4f);
        var closeSize = ScaleF(18f);
        var addSize = ScaleF(28f);
        using var font = Theme.CreateFont((float)Theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, scale);

        if (IsVertical)
        {
            var tabHeight = Math.Max(HeaderHeight, ScaleF(40f));
            var available = header.Height;
            if (_stretch)
            {
                tabHeight = Math.Max(ScaleF(24f), (available - addSize - gap * _items.Count) / _items.Count);
            }

            var y = (float)header.Y;
            for (var i = 0; i < _items.Count; i++)
            {
                var rect = new RectangleF(header.X, y, header.Width, Math.Min(tabHeight, Math.Max(0, header.Bottom - y)));
                if (rect.Height < ScaleF(8f))
                {
                    break;
                }

                _tabRects.Add(rect);
                if (CanClose)
                {
                    _closeRects.Add(new RectangleF(rect.Right - closeSize - ScaleF(8f), rect.Y + (rect.Height - closeSize) / 2f, closeSize, closeSize));
                }

                y = rect.Bottom + gap;
            }

            if (CanAdd)
            {
                var addY = Math.Min(y, header.Bottom - addSize);
                if (addY >= header.Y)
                {
                    _addButtonRect = new RectangleF(header.X, addY, header.Width, addSize);
                }
            }

            return;
        }

        var widths = new float[_items.Count];
        for (var i = 0; i < _items.Count; i++)
        {
            var textSize = TextRenderer.MeasureText(_items[i].Header, font);
            widths[i] = Math.Max(ScaleF(52f), textSize.Width + padX * 2 + (CanClose ? closeSize + ScaleF(4f) : 0));
        }

        var addReserve = CanAdd ? addSize + gap : 0f;
        if (_stretch)
        {
            var total = widths.Sum();
            var available = Math.Max(0f, header.Width - addReserve - gap * Math.Max(0, _items.Count - 1));
            if (total > 0 && available > 0)
            {
                for (var i = 0; i < widths.Length; i++)
                {
                    widths[i] = available * widths[i] / total;
                }
            }
            else
            {
                for (var i = 0; i < widths.Length; i++)
                {
                    widths[i] = Math.Max(0f, (header.Width - addReserve) / _items.Count);
                }
            }
        }

        var x = (float)header.X;
        var maxRight = header.Right;
        for (var i = 0; i < _items.Count; i++)
        {
            var width = widths[i];
            if (x + width > maxRight - addReserve && i > 0)
            {
                break;
            }

            var rect = new RectangleF(x, header.Y, width, header.Height);
            _tabRects.Add(rect);
            if (CanClose)
            {
                _closeRects.Add(new RectangleF(rect.Right - closeSize - ScaleF(8f), rect.Y + (rect.Height - closeSize) / 2f, closeSize, closeSize));
            }

            x = rect.Right + gap;
        }

        if (CanAdd)
        {
            var addX = Math.Min(x, maxRight - addSize);
            if (addX >= header.X)
            {
                _addButtonRect = new RectangleF(addX, header.Y, addSize, header.Height);
            }
        }
    }

    private int HitTestTab(Point location)
    {
        RecalculateTabRects();
        for (var i = 0; i < _tabRects.Count; i++)
        {
            if (_tabRects[i].Contains(location))
            {
                return i;
            }
        }

        return -1;
    }
}
