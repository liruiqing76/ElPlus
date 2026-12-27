using System.ComponentModel;
using System.Drawing;
using System.Runtime.CompilerServices;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 导航菜单，对应 Element Plus 的 <c>el-menu</c>。
/// 垂直模式内联展开子菜单，水平模式以经 <see cref="ElWinOverlayManager"/> 创建的浮层展示子项；
/// 支持选中项（<see cref="SelectedName"/>）、禁用项、唯一展开与键盘导航。
/// </summary>
public class ElMenu : ElControlBase
{
    /// <summary>水平模式折叠溢出项的显示文本。</summary>
    private static string OverflowLabel => ElWinLocale.Current.MoreText;

    /// <summary>水平模式折叠溢出项的内部名称。</summary>
    private const string OverflowName = "__el_menu_overflow__";

    private readonly List<ElMenuItem> _items = new();
    private readonly HashSet<ElMenuItem> _expanded = new();
    private readonly List<string> _defaultOpeneds = new();
    private readonly List<MenuRow> _rows = new();
    private ElMenuMode _mode = ElMenuMode.Vertical;
    private string? _selectedName;
    private bool _uniqueOpened;
    private MenuPopupPanel? _popupPanel;
    private ElMenuItem? _popupParent;
    private bool _popupOpen;
    private int _hoverRow = -1;
    private int _keyboardRow = -1;
    private bool _collapse;
    private bool _collapseTransition = true;
    private bool _ellipsis;
    private bool _closeOnClickOutside = true;
    private double _popperOffset;
    private ElMenuItem? _overflowItem;
    private static readonly ConditionalWeakTable<Control, MenuMetrics> MetricOverrides = new();

    /// <summary>菜单项度量覆盖（对应 WPF 的附加属性 <c>MenuItemHeight</c> / <c>MenuItemPadding</c>）。</summary>
    private sealed class MenuMetrics
    {
        public double? Height;

        public Padding? Padding;
    }

    /// <summary>初始化菜单。</summary>
    public ElMenu()
    {
        Size = new Size(220, 240);
        AccessibleRole = AccessibleRole.MenuBar;
    }

    /// <summary>根菜单项列表。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IList<ElMenuItem> Items => _items;

    /// <summary>默认展开的子菜单名称列表（在控件句柄创建时应用）。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IList<string> DefaultOpeneds => _defaultOpeneds;

    /// <summary>菜单排列方向，默认 <see cref="ElMenuMode.Vertical"/>。</summary>
    [DefaultValue(ElMenuMode.Vertical)]
    public ElMenuMode Mode
    {
        get => _mode;
        set
        {
            if (_mode == value)
            {
                return;
            }

            ClosePopup();
            _mode = value;
            _keyboardRow = -1;
            Invalidate();
        }
    }

    /// <summary>当前选中项名称；null 表示未选中，默认 null。变化时触发 <see cref="SelectionChanged"/>。</summary>
    [DefaultValue(null)]
    public string? SelectedName
    {
        get => _selectedName;
        set
        {
            var normalized = string.IsNullOrWhiteSpace(value) ? null : value;
            if (string.Equals(_selectedName, normalized, StringComparison.Ordinal))
            {
                return;
            }

            _selectedName = normalized;
            ClosePopup();
            Invalidate();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>当前选中项；未选中或找不到时为 null。</summary>
    [Browsable(false)]
    public ElMenuItem? SelectedItem => string.IsNullOrEmpty(_selectedName) ? null : FindLeaf(_selectedName!);

    /// <summary>展开一个子菜单时是否自动收起其他子菜单，默认 false。</summary>
    [DefaultValue(false)]
    public bool UniqueOpened
    {
        get => _uniqueOpened;
        set => _uniqueOpened = value;
    }

    /// <summary>
    /// 是否折叠菜单（仅垂直模式有效），默认 false。折叠后宽度收窄到 64 DIP，
    /// 只显示顶层项并以首字代替文字，子菜单改为浮层展开；对齐 Element Plus <c>collapse</c>。
    /// </summary>
    [DefaultValue(false)]
    public bool Collapse
    {
        get => _collapse;
        set
        {
            if (_collapse == value)
            {
                return;
            }

            _collapse = value;
            ClosePopup();
            _keyboardRow = -1;
            _rows.Clear();
            Invalidate();
        }
    }

    /// <summary>
    /// 是否启用折叠过渡动画，默认 true。WinForms 侧没有过渡动画，该属性仅用于 API 对齐
    /// （与 WPF 侧同样透传）；改变它不会影响布局。
    /// </summary>
    [DefaultValue(true)]
    public bool CollapseTransition
    {
        get => _collapseTransition;
        set => _collapseTransition = value;
    }

    /// <summary>
    /// 水平模式下是否把超出可用宽度的顶层项折叠进「更多」浮层，默认 false。
    /// 对齐 Element Plus <c>ellipsis</c>；垂直模式下无效。
    /// </summary>
    [DefaultValue(false)]
    public bool Ellipsis
    {
        get => _ellipsis;
        set
        {
            if (_ellipsis == value)
            {
                return;
            }

            _ellipsis = value;
            _overflowItem = null;
            _rows.Clear();
            Invalidate();
        }
    }

    /// <summary>
    /// 子菜单浮层点击外部是否关闭，默认 true。对齐 Element Plus <c>close-on-click-outside</c>。
    /// </summary>
    [DefaultValue(true)]
    public bool CloseOnClickOutside
    {
        get => _closeOnClickOutside;
        set => _closeOnClickOutside = value;
    }

    /// <summary>
    /// 子菜单浮层相对默认位置的偏移（DIP），默认 0。对齐 Element Plus <c>popper-offset</c>；
    /// 正值把浮层沿首选方位再推开一段距离。
    /// </summary>
    [DefaultValue(0d)]
    public double PopperOffset
    {
        get => _popperOffset;
        set => _popperOffset = value;
    }

    /// <summary>菜单项高度（DIP，只读）：垂直模式顶层 42、嵌套 38，水平模式 40。</summary>
    [Browsable(false)]
    public double ItemHeight => _mode == ElMenuMode.Horizontal ? 40 : 42;

    /// <summary>菜单项内边距（DIP，只读），默认左右 12、上下 0。</summary>
    [Browsable(false)]
    public Padding ItemPadding => new(12, 0, 12, 0);

    /// <summary>当前可见行对应的菜单项（垂直为展开后的可见行，水平为顶层项）。</summary>
    [Browsable(false)]
    public IReadOnlyList<ElMenuItem> VisibleItems
    {
        get
        {
            var result = new List<ElMenuItem>();
            CollectVisible(_items, 0, result);
            return result;
        }
    }

    /// <summary>选中项变化时触发。</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>
    /// 选中的菜单项配置了 <see cref="ElMenuItem.Route"/> 时触发，供宿主执行导航。
    /// 对齐 Element Plus 菜单与路由库配合的用法。
    /// </summary>
    public event EventHandler<ElMenuItem>? RouteSelected;

    /// <summary>
    /// 读取指定控件生效的菜单项高度（DIP）：优先该控件自身的覆盖值，其次沿父级链继承最近菜单的
    /// <see cref="ItemHeight"/>，都没有时返回 40。对应 WPF 的 <c>GetMenuItemHeight</c> 附加属性。
    /// </summary>
    /// <param name="element">目标控件。</param>
    /// <returns>生效的菜单项高度（DIP）。</returns>
    public static double GetMenuItemHeight(Control element)
    {
        ElGuard.ThrowIfNull(element);
        for (Control? current = element; current is not null; current = current.Parent)
        {
            if (MetricOverrides.TryGetValue(current, out var metrics) && metrics.Height is { } own)
            {
                return own;
            }

            if (current is ElMenu menu)
            {
                return menu.ItemHeight;
            }
        }

        return 40;
    }

    /// <summary>
    /// 为指定控件覆盖菜单项高度（DIP）。对应 WPF 的 <c>SetMenuItemHeight</c> 附加属性；
    /// 传 <see cref="double.NaN"/> 表示清除覆盖、恢复继承。
    /// </summary>
    /// <param name="element">目标控件。</param>
    /// <param name="value">高度（DIP）；NaN 表示清除。</param>
    public static void SetMenuItemHeight(Control element, double value)
    {
        ElGuard.ThrowIfNull(element);
        var metrics = MetricOverrides.GetOrCreateValue(element);
        metrics.Height = double.IsNaN(value) || value <= 0 ? null : value;
        (element as ElMenu)?.Invalidate();
    }

    /// <summary>
    /// 读取指定控件生效的菜单项内边距（DIP）：优先该控件自身的覆盖值，其次沿父级链继承最近菜单的
    /// <see cref="ItemPadding"/>，都没有时返回左右 12。对应 WPF 的 <c>GetMenuItemPadding</c> 附加属性。
    /// </summary>
    /// <param name="element">目标控件。</param>
    /// <returns>生效的菜单项内边距（DIP）。</returns>
    public static Padding GetMenuItemPadding(Control element)
    {
        ElGuard.ThrowIfNull(element);
        for (Control? current = element; current is not null; current = current.Parent)
        {
            if (MetricOverrides.TryGetValue(current, out var metrics) && metrics.Padding is { } own)
            {
                return own;
            }

            if (current is ElMenu menu)
            {
                return menu.ItemPadding;
            }
        }

        return new Padding(12, 0, 12, 0);
    }

    /// <summary>
    /// 为指定控件覆盖菜单项内边距（DIP）。对应 WPF 的 <c>SetMenuItemPadding</c> 附加属性；
    /// 传 <see cref="Padding.Empty"/> 表示清除覆盖、恢复继承。
    /// </summary>
    /// <param name="element">目标控件。</param>
    /// <param name="value">内边距（DIP）；空内边距表示清除。</param>
    public static void SetMenuItemPadding(Control element, Padding value)
    {
        ElGuard.ThrowIfNull(element);
        var metrics = MetricOverrides.GetOrCreateValue(element);
        metrics.Padding = value == Padding.Empty ? null : value;
        (element as ElMenu)?.Invalidate();
    }

    /// <summary>
    /// 按路由地址选中匹配的菜单项。对齐 Element Plus 的路由联动选中。
    /// </summary>
    /// <param name="route">路由地址；null 或空白时返回 false。</param>
    /// <returns>是否找到并选中了菜单项。</returns>
    public bool SelectByRoute(string? route)
    {
        if (string.IsNullOrEmpty(route))
        {
            return false;
        }

        var item = FindItemByRoute(_items, route ?? string.Empty);
        if (item is null)
        {
            return false;
        }

        SelectItem(item);
        return true;
    }

    private static ElMenuItem? FindItemByRoute(IEnumerable<ElMenuItem> items, string route)
    {
        foreach (var item in items)
        {
            if (string.Equals(item.Route, route, StringComparison.Ordinal))
            {
                return item;
            }

            var nested = FindItemByRoute(item.Children, route);
            if (nested is not null)
            {
                return nested;
            }
        }

        return null;
    }

    /// <summary>按名称查找菜单项（含嵌套子项）。</summary>
    /// <param name="name">菜单项名称。</param>
    public ElMenuItem? FindItem(string? name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return null;
        }

        return FindItem(_items, name ?? string.Empty);
    }

    /// <summary>选中一个叶子菜单项；禁用项或含子项的菜单项会被忽略。</summary>
    /// <param name="item">待选中的菜单项。</param>
    public void SelectItem(ElMenuItem item)
    {
        ElGuard.ThrowIfNull(item);
        if (item.Disabled || item.HasChildren)
        {
            return;
        }

        SelectedName = item.EffectiveName;
        ClosePopup();
        Invalidate();

        // 配置了路由的项额外通知宿主做导航（对齐 WPF 的 RouteSelected）。
        if (!string.IsNullOrEmpty(item.Route))
        {
            RouteSelected?.Invoke(this, item);
        }
    }

    /// <summary>切换子菜单的展开 / 收起状态；垂直模式内联切换，水平模式打开或关闭浮层。</summary>
    /// <param name="subMenu">含子项的菜单项。</param>
    public void ToggleSubMenu(ElMenuItem subMenu)
    {
        ElGuard.ThrowIfNull(subMenu);
        if (subMenu.Disabled || !subMenu.HasChildren || !Enabled || !IsHandleCreated)
        {
            return;
        }

        // 水平模式与折叠模式都用浮层展开子菜单。
        if (_mode == ElMenuMode.Horizontal || _collapse)
        {
            if (_popupOpen && ReferenceEquals(_popupParent, subMenu))
            {
                ClosePopup();
                return;
            }

            OpenPopup(subMenu);
            return;
        }

        if (!_expanded.Remove(subMenu))
        {
            if (UniqueOpened)
            {
                _expanded.Clear();
            }

            _expanded.Add(subMenu);
        }

        _rows.Clear();
        Invalidate();
    }

    /// <summary>某个子菜单当前是否展开。</summary>
    /// <param name="subMenu">子菜单项。</param>
    public bool IsExpanded(ElMenuItem subMenu) => _expanded.Contains(subMenu);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (_collapse)
        {
            // 折叠模式只显示顶层项，默认展开项无意义。
            return;
        }

        foreach (var name in _defaultOpeneds)
        {
            var item = FindItem(name);
            if (item is not null && item.HasChildren)
            {
                _expanded.Add(item);
            }
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        EnsureRows();
        var row = HitRow(e.Location);
        if (row != _hoverRow)
        {
            _hoverRow = row;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverRow != -1)
        {
            _hoverRow = -1;
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!Enabled || e.Button != MouseButtons.Left)
        {
            return;
        }

        EnsureRows();
        var rowIndex = HitRow(e.Location);
        if (rowIndex < 0 || rowIndex >= _rows.Count)
        {
            return;
        }

        _keyboardRow = rowIndex;
        ActivateRow(_rows[rowIndex].Item);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!Enabled)
        {
            return;
        }

        if (e.KeyCode == Keys.Escape && _popupOpen)
        {
            ClosePopup();
            e.Handled = true;
            return;
        }

        EnsureRows();
        if (_rows.Count == 0)
        {
            return;
        }

        switch (e.KeyCode)
        {
            case Keys.Down:
                MoveKeyboard(1);
                e.Handled = true;
                break;
            case Keys.Up:
                MoveKeyboard(-1);
                e.Handled = true;
                break;
            case Keys.Right:
                if (_keyboardRow >= 0 && _keyboardRow < _rows.Count)
                {
                    var item = _rows[_keyboardRow].Item;
                    if (item.HasChildren && !IsExpanded(item))
                    {
                        ToggleSubMenu(item);
                    }
                }

                e.Handled = true;
                break;
            case Keys.Left:
                if (_keyboardRow >= 0 && _keyboardRow < _rows.Count)
                {
                    var item = _rows[_keyboardRow].Item;
                    if (item.HasChildren && IsExpanded(item))
                    {
                        ToggleSubMenu(item);
                    }
                }

                e.Handled = true;
                break;
            case Keys.Enter:
            case Keys.Space:
                if (_keyboardRow >= 0 && _keyboardRow < _rows.Count)
                {
                    ActivateRow(_rows[_keyboardRow].Item);
                }

                e.Handled = true;
                break;
        }
    }

    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Up or Keys.Down or Keys.Left or Keys.Right or Keys.Enter or Keys.Space or Keys.Escape || base.IsInputKey(keyData);

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        EnsureRows();
        var disabled = !Enabled;
        using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        using var boldFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Bold, DpiScale);
        if (_mode == ElMenuMode.Vertical)
        {
            for (var i = 0; i < _rows.Count; i++)
            {
                var row = _rows[i];
                if (row.Rect.Bottom > bounds.Bottom + 1)
                {
                    break;
                }

                var item = row.Item;
                var itemDisabled = disabled || item.Disabled;
                var selected = !item.HasChildren && string.Equals(_selectedName, item.EffectiveName, StringComparison.Ordinal);
                var active = i == _hoverRow || i == _keyboardRow || (_popupOpen && ReferenceEquals(_popupParent, item));
                var radius = ScaleF(4);
                if (selected)
                {
                    ElPainter.FillRounded(g, RectangleF.Inflate(row.Rect, -ScaleF(4), -ScaleF(2)), radius, theme.Color("PrimaryLight9"));
                }
                else if (active && !itemDisabled)
                {
                    ElPainter.FillRounded(g, RectangleF.Inflate(row.Rect, -ScaleF(4), -ScaleF(2)), radius, theme.Color("FillLight"));
                }

                var textColor = itemDisabled
                    ? theme.Color("DisabledText")
                    : selected ? theme.Color("Primary") : theme.Color("TextRegular");
                if (_collapse)
                {
                    // 折叠模式：只显示首字居中代替完整文字，子菜单靠浮层展开。
                    ElPainter.DrawText(
                        g,
                        CollapsedLabel(item),
                        Rectangle.Round(row.Rect),
                        selected ? boldFont : font,
                        textColor,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
                }
                else
                {
                    var left = row.Rect.X + ScaleF(14 + row.Depth * 16);
                    var rightReserve = item.HasChildren ? ScaleF(28) : ScaleF(10);
                    ElPainter.DrawText(
                        g,
                        item.Label,
                        Rectangle.Round(new RectangleF(left, row.Rect.Y, Math.Max(0, row.Rect.Width - (left - row.Rect.X) - rightReserve), row.Rect.Height)),
                        selected ? boldFont : font,
                        textColor,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

                    if (item.HasChildren)
                    {
                        DrawChevron(g, theme, row.Rect, itemDisabled, IsExpanded(item) ? 1 : 0);
                    }
                }
            }
        }
        else
        {
            for (var i = 0; i < _rows.Count; i++)
            {
                var row = _rows[i];
                var item = row.Item;
                var itemDisabled = disabled || item.Disabled;
                var selected = !item.HasChildren && string.Equals(_selectedName, item.EffectiveName, StringComparison.Ordinal);
                var active = i == _hoverRow || i == _keyboardRow || (_popupOpen && ReferenceEquals(_popupParent, item));
                if (active && !itemDisabled)
                {
                    ElPainter.FillRounded(g, RectangleF.Inflate(row.Rect, -ScaleF(2), -ScaleF(6)), ScaleF(4), theme.Color("FillLight"));
                }

                var textColor = itemDisabled
                    ? theme.Color("DisabledText")
                    : selected ? theme.Color("Primary") : theme.Color("TextRegular");
                var labelRect = new RectangleF(row.Rect.X, row.Rect.Y, row.Rect.Width - (item.HasChildren ? ScaleF(14) : 0), row.Rect.Height);
                ElPainter.DrawText(
                    g,
                    item.Label,
                    Rectangle.Round(labelRect),
                    selected ? boldFont : font,
                    textColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
                if (item.HasChildren)
                {
                    DrawChevron(g, theme, row.Rect, itemDisabled, 2);
                }

                if (selected)
                {
                    var bar = new RectangleF(row.Rect.X + ScaleF(10), row.Rect.Bottom - ScaleF(3), Math.Max(0, row.Rect.Width - ScaleF(20)), ScaleF(2));
                    ElPainter.FillRounded(g, bar, ScaleF(1), theme.Color("Primary"));
                }
            }
        }
    }

    private void EnsureRows()
    {
        _rows.Clear();
        if (_mode == ElMenuMode.Vertical)
        {
            var cursor = ScaleF(2);
            if (_collapse)
            {
                // 折叠模式：只排顶层项，子菜单改用浮层展开。
                BuildCollapsedRows(_items, ref cursor);
            }
            else
            {
                BuildVerticalRows(_items, 0, cursor, ref cursor);
            }
        }
        else
        {
            using var font = Theme.CreateFont((float)Theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Bold, DpiScale);
            var x = ScaleF(4);
            var limit = Width - ScaleF(8);
            var overflowWidth = _ellipsis
                ? ElPainter.MeasureText(OverflowLabel, font).Width + ScaleF(32)
                : 0f;
            var overflowed = new List<ElMenuItem>();
            foreach (var item in _items)
            {
                var width = ElPainter.MeasureText(item.Label, font).Width + ScaleF(32);
                if (_ellipsis && x + width > limit - overflowWidth)
                {
                    // 超出可用宽度的顶层项折叠进「更多」。
                    overflowed.Add(item);
                    continue;
                }

                _rows.Add(new MenuRow(item, 0, new RectangleF(x, 0, width, Height)));
                x += width;
            }

            if (overflowed.Count == 0)
            {
                _overflowItem = null;
                return;
            }

            _overflowItem ??= new ElMenuItem(OverflowLabel, OverflowName);
            _overflowItem.Label = OverflowLabel;
            _overflowItem.Children.Clear();
            _overflowItem.Children.AddRange(overflowed);
            var overflowItemWidth = Math.Min(overflowWidth, Math.Max(0, limit - x));
            _rows.Add(new MenuRow(_overflowItem, 0, new RectangleF(x, 0, overflowItemWidth, Height)));
        }
    }

    private void BuildCollapsedRows(IReadOnlyList<ElMenuItem> items, ref float cursor)
    {
        var height = ScaleF((float)ItemHeight);
        foreach (var item in items)
        {
            _rows.Add(new MenuRow(item, 0, new RectangleF(0, cursor, Width, height)));
            cursor += height;
        }
    }

    /// <summary>折叠模式下用于显示的短标签：取文字首字，空文本时退化为「?」。</summary>
    private static string CollapsedLabel(ElMenuItem item)
    {
        var label = item.Label;
        return string.IsNullOrWhiteSpace(label) ? "?" : label.Trim()[..1];
    }

    private void BuildVerticalRows(IReadOnlyList<ElMenuItem> items, int depth, float y, ref float cursor)
    {
        var height = depth == 0 ? ScaleF(42) : ScaleF(38);
        foreach (var item in items)
        {
            _rows.Add(new MenuRow(item, depth, new RectangleF(0, cursor, Width, height)));
            cursor += height;
            if (item.HasChildren && IsExpanded(item))
            {
                BuildVerticalRows(item.Children, depth + 1, y, ref cursor);
            }
        }
    }

    private void DrawChevron(Graphics g, ElWinTheme theme, RectangleF row, bool disabled, int direction)
    {
        var color = disabled ? theme.Color("DisabledText") : direction == 1 ? theme.Color("Primary") : theme.Color("TextSecondary");
        using var pen = new Pen(color, Math.Max(1f, 1.3f * DpiScale))
        {
            StartCap = System.Drawing.Drawing2D.LineCap.Round,
            EndCap = System.Drawing.Drawing2D.LineCap.Round,
        };
        if (direction == 1)
        {
            // 向下的折叠箭头（已展开）
            var cx = row.Right - ScaleF(17);
            var cy = row.Y + row.Height / 2f;
            var halfW = ScaleF(4);
            var halfH = ScaleF(2.2f);
            g.DrawLines(pen, new[]
            {
                new PointF(cx - halfW, cy - halfH),
                new PointF(cx, cy + halfH),
                new PointF(cx + halfW, cy - halfH),
            });
        }
        else if (direction == 2)
        {
            // 水平菜单：小型向下箭头
            var cx = row.Right - ScaleF(12);
            var cy = row.Y + row.Height / 2f + ScaleF(1);
            var halfW = ScaleF(3.2f);
            var halfH = ScaleF(2);
            g.DrawLines(pen, new[]
            {
                new PointF(cx - halfW, cy - halfH),
                new PointF(cx, cy + halfH),
                new PointF(cx + halfW, cy - halfH),
            });
        }
        else
        {
            // 向右箭头（未展开）
            var cx = row.Right - ScaleF(15);
            var cy = row.Y + row.Height / 2f;
            var halfW = ScaleF(3);
            var halfH = ScaleF(4);
            g.DrawLines(pen, new[]
            {
                new PointF(cx - halfW, cy - halfH),
                new PointF(cx + halfW, cy),
                new PointF(cx - halfW, cy + halfH),
            });
        }
    }

    private void ActivateRow(ElMenuItem item)
    {
        if (item.Disabled)
        {
            return;
        }

        if (item.HasChildren)
        {
            ToggleSubMenu(item);
        }
        else
        {
            SelectItem(item);
        }
    }

    private void MoveKeyboard(int delta)
    {
        var index = _keyboardRow;
        for (var i = 0; i < _rows.Count; i++)
        {
            index = index < 0 ? (delta > 0 ? 0 : _rows.Count - 1) : (index + delta + _rows.Count) % _rows.Count;
            if (index >= 0 && index < _rows.Count && !_rows[index].Item.Disabled)
            {
                _keyboardRow = index;
                Invalidate();
                return;
            }
        }
    }

    private int HitRow(Point point)
    {
        for (var i = 0; i < _rows.Count; i++)
        {
            if (_rows[i].Rect.Contains(point))
            {
                return i;
            }
        }

        return -1;
    }

    private void CollectVisible(IEnumerable<ElMenuItem> items, int depth, List<ElMenuItem> result)
    {
        foreach (var item in items)
        {
            result.Add(item);
            if (item.HasChildren && IsExpanded(item))
            {
                CollectVisible(item.Children, depth + 1, result);
            }
        }
    }

    private static ElMenuItem? FindItem(IEnumerable<ElMenuItem> items, string name)
    {
        foreach (var item in items)
        {
            if (string.Equals(item.EffectiveName, name, StringComparison.Ordinal))
            {
                return item;
            }

            var nested = FindItem(item.Children, name);
            if (nested is not null)
            {
                return nested;
            }
        }

        return null;
    }

    private ElMenuItem? FindLeaf(string name)
    {
        var item = FindItem(name);
        return item is not null && !item.HasChildren ? item : null;
    }

    private void OpenPopup(ElMenuItem subMenu)
    {
        ClosePopup();
        var panel = new MenuPopupPanel(Theme, DpiScale, subMenu.Children, _selectedName);
        panel.Commit += OnPopupCommit;
        _popupPanel = panel;
        _popupParent = subMenu;
        _popupOpen = true;
        Invalidate();

        // 折叠模式子菜单从右侧展开，与 Element Plus 的折叠菜单一致。
        var placement = _collapse ? OverlayPlacement.RightStart : OverlayPlacement.BottomStart;
        ElWinOverlayManager.ShowPopover(this, panel, null, placement, OnPopupClosed, _closeOnClickOutside);
        ApplyPopperOffset(placement);
    }

    /// <summary>
    /// 把浮层沿首选方位再推开 <see cref="PopperOffset"/> 个 DIP。
    /// <see cref="ElWinOverlayManager.ShowPopover"/> 只接受固定方位，偏移在此后修正。
    /// </summary>
    private void ApplyPopperOffset(OverlayPlacement placement)
    {
        if (Math.Abs(_popperOffset) < double.Epsilon)
        {
            return;
        }

        var form = ElWinOverlayManager.ActivePopover;
        if (form is null)
        {
            return;
        }

        var delta = (int)Math.Round(_popperOffset * DpiScale);
        var location = form.Location;
        switch (placement)
        {
            case OverlayPlacement.RightStart:
            case OverlayPlacement.Right:
            case OverlayPlacement.RightEnd:
                location.Offset(delta, 0);
                break;
            case OverlayPlacement.LeftStart:
            case OverlayPlacement.Left:
            case OverlayPlacement.LeftEnd:
                location.Offset(-delta, 0);
                break;
            case OverlayPlacement.TopStart:
            case OverlayPlacement.Top:
            case OverlayPlacement.TopEnd:
                location.Offset(0, -delta);
                break;
            default:
                location.Offset(0, delta);
                break;
        }

        form.Location = location;
    }

    private void OnPopupCommit(ElMenuItem item)
    {
        ElWinOverlayManager.HidePopover();
        SelectItem(item);
    }

    private void OnPopupClosed()
    {
        if (_popupPanel is not null)
        {
            _popupPanel.Commit -= OnPopupCommit;
            _popupPanel.Dispose();
            _popupPanel = null;
        }

        _popupParent = null;
        _popupOpen = false;
        if (!IsDisposed)
        {
            Invalidate();
        }
    }

    private void ClosePopup()
    {
        if (_popupOpen)
        {
            ElWinOverlayManager.HidePopover();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && _popupOpen)
        {
            ClosePopup();
        }

        base.Dispose(disposing);
    }

    private sealed class MenuRow
    {
        public MenuRow(ElMenuItem item, int depth, RectangleF rect)
        {
            Item = item;
            Depth = depth;
            Rect = rect;
        }

        public ElMenuItem Item { get; }

        public int Depth { get; }

        public RectangleF Rect { get; }
    }
}

/// <summary>水平菜单的子菜单浮层内容：把子菜单项按层级缩进平铺为可点击行。</summary>
internal sealed class MenuPopupPanel : Control
{
    private readonly ElWinTheme _theme;
    private readonly float _scale;
    private readonly List<RowInfo> _rows = new();
    private readonly List<RectangleF> _rowRects = new();
    private int _hoverIndex = -1;

    public MenuPopupPanel(ElWinTheme theme, float scale, IEnumerable<ElMenuItem> children, string? selectedName)
    {
        _theme = theme;
        _scale = scale <= 0 ? 1f : scale;
        SelectedName = selectedName;
        Flatten(children, 0);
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

    /// <summary>当前选中项名称（用于高亮）。</summary>
    public string? SelectedName { get; }

    /// <summary>菜单项被点击时触发。</summary>
    public event Action<ElMenuItem>? Commit;

    public override Size GetPreferredSize(Size proposedSize)
    {
        return new Size(Px(176), Math.Max(1, _rows.Count) * Px(36) + Px(8));
    }

    /// <summary>激活指定索引的菜单行（非叶子或禁用项忽略）。</summary>
    public void ActivateRow(int index)
    {
        if (index < 0 || index >= _rows.Count)
        {
            return;
        }

        var item = _rows[index].Item;
        if (item.Disabled || item.HasChildren)
        {
            return;
        }

        Commit?.Invoke(item);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.Clear(_theme.Color("BgOverlay"));
        _rowRects.Clear();
        var pad = PxF(4);
        var rowHeight = PxF(36);
        using var font = _theme.CreateFont((float)_theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, _scale);
        using var boldFont = _theme.CreateFont((float)_theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Bold, _scale);
        for (var i = 0; i < _rows.Count; i++)
        {
            var row = _rows[i];
            var rect = new RectangleF(pad, pad + i * rowHeight, Width - pad * 2, rowHeight);
            _rowRects.Add(rect);
            var selected = !row.Item.HasChildren && string.Equals(SelectedName, row.Item.EffectiveName, StringComparison.Ordinal);
            if (selected)
            {
                ElPainter.FillRounded(g, RectangleF.Inflate(rect, -PxF(2), -PxF(1)), PxF(4), _theme.Color("PrimaryLight9"));
            }
            else if (i == _hoverIndex && !row.Item.Disabled && !row.Item.HasChildren)
            {
                ElPainter.FillRounded(g, RectangleF.Inflate(rect, -PxF(2), -PxF(1)), PxF(4), _theme.Color("FillLight"));
            }

            var color = row.Item.Disabled
                ? _theme.Color("DisabledText")
                : selected ? _theme.Color("Primary") : row.Item.HasChildren ? _theme.Color("TextSecondary") : _theme.Color("TextRegular");
            var left = rect.X + PxF(10 + row.Depth * 14);
            ElPainter.DrawText(
                g,
                row.Item.Label,
                Rectangle.Round(new RectangleF(left, rect.Y, Math.Max(0, rect.Right - left - PxF(8)), rect.Height)),
                selected ? boldFont : font,
                color,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var index = HitRow(e.Location);
        if (index != _hoverIndex)
        {
            _hoverIndex = index;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverIndex != -1)
        {
            _hoverIndex = -1;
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

        ActivateRow(HitRow(e.Location));
    }

    private void Flatten(IEnumerable<ElMenuItem> items, int depth)
    {
        foreach (var item in items)
        {
            _rows.Add(new RowInfo(item, depth));
            if (item.HasChildren)
            {
                Flatten(item.Children, depth + 1);
            }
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

    private int Px(float dip) => Math.Max(1, (int)Math.Round(dip * _scale));

    private float PxF(float dip) => dip * _scale;

    private sealed class RowInfo
    {
        public RowInfo(ElMenuItem item, int depth)
        {
            Item = item;
            Depth = depth;
        }

        public ElMenuItem Item { get; }

        public int Depth { get; }
    }
}
