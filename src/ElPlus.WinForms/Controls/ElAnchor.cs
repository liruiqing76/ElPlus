using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 锚点导航，对应 Element Plus 的 <c>el-anchor</c>。
/// 自绘纵向锚点列表，支持选中项双向同步、点击通知与键盘上下 / 回车导航。
/// </summary>
public class ElAnchor : ElControlBase
{
    private readonly List<ElAnchorItem> _items = new();
    private readonly List<RectangleF> _itemRects = new();
    private string? _selectedKey;
    private int _hoverIndex = -1;
    private double _offset;

    /// <summary>初始化锚点导航。</summary>
    public ElAnchor()
    {
        Size = new Size(180, 160);
        AccessibleRole = AccessibleRole.List;
    }

    /// <summary>锚点条目列表。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IList<ElAnchorItem> Items => _items;

    /// <summary>
    /// 滚动到目标时的顶部偏移（DIP），默认 0。
    /// 对应 Element Plus 的 <c>offset</c>；仅当条目 <see cref="ElAnchorItem.Value"/>
    /// 为可滚动控件内的控件时生效（见 <see cref="ScrollTo"/>）。
    /// </summary>
    [DefaultValue(0d)]
    public double Offset
    {
        get => _offset;
        set
        {
            if (Math.Abs(_offset - value) < double.Epsilon)
            {
                return;
            }

            _offset = value;
        }
    }

    /// <summary>
    /// 把条目 <see cref="ElAnchorItem.Value"/> 指向的控件滚动到可见位置，
    /// 并按 <see cref="Offset"/> 留出顶部间距；目标不可用时返回 false。
    /// </summary>
    /// <param name="item">锚点条目。</param>
    /// <returns>是否执行了滚动。</returns>
    public bool ScrollTo(ElAnchorItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.Value is not Control target || target.Parent is not ScrollableControl parent)
        {
            return false;
        }

        var top = Math.Max(0, target.Top - ScaleDip((float)Offset));
        parent.AutoScrollPosition = new Point(0, top);
        return true;
    }

    /// <summary>当前选中项标识，默认 null；设置时触发 <see cref="SelectionChanged"/>。</summary>
    [DefaultValue(null)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? SelectedKey
    {
        get => _selectedKey;
        set
        {
            var normalized = string.IsNullOrWhiteSpace(value) ? null : value;
            if (string.Equals(_selectedKey, normalized, StringComparison.Ordinal))
            {
                return;
            }

            _selectedKey = normalized;
            Invalidate();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>当前选中条目；未选中时返回 null。</summary>
    [Browsable(false)]
    public ElAnchorItem? SelectedItem =>
        _items.FirstOrDefault(item => string.Equals(item.EffectiveKey, _selectedKey, StringComparison.Ordinal));

    /// <summary>点击锚点条目时触发，参数为被点击条目。</summary>
    public event EventHandler<ElAnchorItem>? ItemClick;

    /// <summary>选中项变化时触发。</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>按标识查找条目。</summary>
    /// <param name="key">条目标识。</param>
    public ElAnchorItem? FindItem(string? key) =>
        _items.FirstOrDefault(item => string.Equals(item.EffectiveKey, key, StringComparison.Ordinal));

    /// <summary>选中指定标识对应的条目（不存在时忽略）。</summary>
    /// <param name="key">条目标识。</param>
    public void Select(string? key)
    {
        var item = FindItem(key);
        if (item is not null)
        {
            SelectedKey = item.EffectiveKey;
        }
    }

    /// <summary>
    /// 导航到指定标识对应的条目，对齐 WPF ElAnchor.NavigateTo：
    /// 命中时选中该项并返回 true，不存在时返回 false 且不改变选中状态。
    /// </summary>
    /// <param name="key">条目标识。</param>
    /// <returns>是否命中并完成导航。</returns>
    public bool NavigateTo(string key)
    {
        var item = FindItem(key);
        if (item is null)
        {
            return false;
        }

        SelectedKey = item.EffectiveKey;
        return true;
    }

    /// <inheritdoc />
    protected override void OnThemeChanged()
    {
        Invalidate();
        base.OnThemeChanged();
    }

    /// <inheritdoc />
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Invalidate();
    }

    /// <inheritdoc />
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

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoverIndex = -1;
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!Enabled || e.Button != MouseButtons.Left)
        {
            return;
        }

        var index = HitTest(e.Y);
        if (index >= 0 && index < _items.Count)
        {
            Activate(_items[index]);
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

        var index = _items.FindIndex(item => string.Equals(item.EffectiveKey, _selectedKey, StringComparison.Ordinal));
        switch (e.KeyCode)
        {
            case Keys.Down:
                Activate(_items[Math.Min(_items.Count - 1, index + 1)]);
                e.Handled = true;
                break;
            case Keys.Up:
                Activate(_items[Math.Max(0, index < 0 ? 0 : index - 1)]);
                e.Handled = true;
                break;
            case Keys.Enter:
            case Keys.Space:
                if (index >= 0)
                {
                    Activate(_items[index]);
                }

                e.Handled = true;
                break;
        }
    }

    /// <inheritdoc />
    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Down or Keys.Up or Keys.Enter or Keys.Space || base.IsInputKey(keyData);

    private void Activate(ElAnchorItem item)
    {
        SelectedKey = item.EffectiveKey;
        ItemClick?.Invoke(this, item);
    }

    private int HitTest(int y)
    {
        for (var i = 0; i < _itemRects.Count; i++)
        {
            if (_itemRects[i].Contains(1, y))
            {
                return i;
            }
        }

        return -1;
    }

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        _itemRects.Clear();
        var rowHeight = ScaleDip(32);
        var pad = ScaleDip(8);
        using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        for (var i = 0; i < _items.Count; i++)
        {
            var rect = new RectangleF(0, i * rowHeight, bounds.Width, rowHeight);
            _itemRects.Add(rect);
            var selected = string.Equals(_items[i].EffectiveKey, _selectedKey, StringComparison.Ordinal);
            if (selected)
            {
                ElPainter.FillRounded(g, new RectangleF(rect.X + 1, rect.Y + 1, rect.Width - 2, rect.Height - 2), ScaleF(4), theme.Color("PrimaryLight9"));
                ElPainter.FillRounded(g, new RectangleF(rect.X + 1, rect.Y + ScaleDip(7), ScaleDip(3), rect.Height - ScaleDip(14)), ScaleF(2), theme.Color("Primary"));
            }
            else if (i == _hoverIndex)
            {
                ElPainter.FillRounded(g, new RectangleF(rect.X + 1, rect.Y + 1, rect.Width - 2, rect.Height - 2), ScaleF(4), theme.Color("FillLight"));
            }

            var foreground = !Enabled ? theme.Color("DisabledText") : selected ? theme.Color("Primary") : theme.Color("TextRegular");
            ElPainter.DrawText(
                g,
                _items[i].Text,
                new Rectangle(pad + ScaleDip(4), (int)rect.Y, Math.Max(0, (int)rect.Width - pad * 2), (int)rect.Height),
                font,
                foreground,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }

        if (Focused && ShowFocusCues && Enabled)
        {
            ElPainter.DrawFocusRing(g, new RectangleF(1, 1, bounds.Width - 2, bounds.Height - 2), ScaleF(4), theme.Color("Primary"), ScaleF(1.5f));
        }
    }
}
