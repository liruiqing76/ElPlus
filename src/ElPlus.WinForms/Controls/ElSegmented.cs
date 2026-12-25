using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 原生自绘分段控制器，对应 Element Plus 的 <c>el-segmented</c>。
/// 支持选项列表、选中项切换、键盘左右方向键与禁用选项。
/// </summary>
public class ElSegmented : ElControlBase
{
    private readonly List<ElOption> _items = new();
    private int _selectedIndex = -1;
    private int _hoverIndex = -1;

    /// <summary>初始化分段控制器。</summary>
    public ElSegmented()
    {
        Size = new Size(240, 32);
        AccessibleRole = AccessibleRole.PageTabList;
    }

    /// <summary>选项列表；增删后宽度与选中态自动刷新。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [Browsable(false)]
    public IList<ElOption> Items => _items;

    /// <summary>当前选中索引，-1 表示未选中，默认 -1；设置越界值会回退为 -1。</summary>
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

    /// <summary>选中索引变化时触发。</summary>
    public event EventHandler? SelectedIndexChanged;

    /// <summary>选中值变化事件（兼容表单联动命名）。</summary>
    public event EventHandler? SelectionChanged
    {
        add => SelectedIndexChanged += value;
        remove => SelectedIndexChanged -= value;
    }

    private bool _block;
    private string? _disabledMemberPath;
    private System.Collections.IEnumerable? _options;

    /// <summary>
    /// 是否撑满可用宽度并让各段等宽，默认 false；为 false 时各段仍按可用宽度均分，
    /// 但控件宽度由调用方决定（不再自动取内容宽度）。
    /// </summary>
    [DefaultValue(false)]
    public bool Block
    {
        get => _block;
        set
        {
            if (_block == value)
            {
                return;
            }

            _block = value;
            Invalidate();
        }
    }

    /// <summary>
    /// 选项对象中表示禁用的属性名，默认 null；读取到 <c>true</c> 时禁用对应分段项。
    /// 仅在通过 <see cref="Options"/> 提供对象集合时生效（对应 Element Plus 的 <c>props.disabled</c>）。
    /// </summary>
    [DefaultValue(null)]
    public string? DisabledMemberPath
    {
        get => _disabledMemberPath;
        set
        {
            if (string.Equals(_disabledMemberPath, value, StringComparison.Ordinal))
            {
                return;
            }

            _disabledMemberPath = value;
            ApplyOptions();
        }
    }

    /// <summary>
    /// 选项集合（对应 Element Plus 的 <c>options</c>），默认 null；设置后同步到 <see cref="Items"/>。
    /// 元素可以是 <see cref="ElOption"/>、字符串，或任意带 <c>Label</c> / <c>Value</c> / 禁用属性的对象。
    /// </summary>
    [DefaultValue(null)]
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public System.Collections.IEnumerable? Options
    {
        get => _options;
        set
        {
            if (ReferenceEquals(_options, value))
            {
                return;
            }

            _options = value;
            ApplyOptions();
        }
    }

    /// <summary>把 <see cref="Options"/> 投影成 <see cref="ElOption"/> 列表。</summary>
    private void ApplyOptions()
    {
        if (_options is null)
        {
            return;
        }

        var previous = _selectedIndex;
        _items.Clear();
        foreach (var entry in _options)
        {
            if (entry is null)
            {
                continue;
            }

            _items.Add(ToOption(entry));
        }

        // 选项重建后保持原选中位置（越界则回退为未选中）。
        _selectedIndex = previous >= 0 && previous < _items.Count ? previous : -1;
        Invalidate();
        SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>把任意选项对象转换为 <see cref="ElOption"/>。</summary>
    private ElOption ToOption(object entry)
    {
        if (entry is ElOption option)
        {
            return option;
        }

        if (entry is string text)
        {
            return new ElOption(text, text);
        }

        var label = ElMemberPathResolver.ResolvePath(entry, "Label", ignoreCase: false, allowFields: false)
            ?? ElMemberPathResolver.ResolvePath(entry, "Text", ignoreCase: false, allowFields: false)
            ?? ElMemberPathResolver.ResolvePath(entry, "Name", ignoreCase: false, allowFields: false);
        var labelText = label?.ToString() ?? entry.ToString() ?? string.Empty;
        var value = ElMemberPathResolver.ResolvePath(entry, "Value", ignoreCase: false, allowFields: false) ?? labelText;
        var disabled = !string.IsNullOrEmpty(_disabledMemberPath)
            && ElMemberPathResolver.ResolvePath(entry, _disabledMemberPath, ignoreCase: false, allowFields: false) is true;

        return new ElOption(labelText, value) { Disabled = disabled };
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyTokenHeight();
    }

    protected override void OnControlSizeChanged() => ApplyTokenHeight();

    protected override void OnThemeChanged()
    {
        ApplyTokenHeight();
        base.OnThemeChanged();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var index = HitTest(e.Location);
        if (index != _hoverIndex)
        {
            _hoverIndex = index;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoverIndex = -1;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left)
        {
            Focus();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Left && Enabled)
        {
            var index = HitTest(e.Location);
            if (index >= 0 && !_items[index].Disabled)
            {
                SelectedIndex = index;
            }
        }
    }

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

        var next = _selectedIndex;
        for (var i = 0; i < _items.Count; i++)
        {
            next = next + delta;
            if (next < 0)
            {
                next = _items.Count - 1;
            }
            else if (next >= _items.Count)
            {
                next = 0;
            }

            if (!_items[next].Disabled)
            {
                SelectedIndex = next;
                e.Handled = true;
                break;
            }
        }
    }

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        if (_items.Count == 0)
        {
            return;
        }

        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
        ElPainter.FillRounded(g, bounds, radius, theme.Color("Fill"));

        var selectedRect = GetItemRect(bounds, _selectedIndex);
        if (_selectedIndex >= 0 && !_items[_selectedIndex].Disabled)
        {
            ElPainter.FillRounded(g, selectedRect, radius, theme.Color("BgBase"));
            ElPainter.DrawRounded(g, selectedRect, radius, theme.Color("BorderLight"), 1f);
        }

        using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        for (var i = 0; i < _items.Count; i++)
        {
            var item = _items[i];
            var rect = GetItemRect(bounds, i);
            var color = !Enabled || item.Disabled
                ? theme.Color("DisabledText")
                : i == _selectedIndex
                    ? theme.Color("TextPrimary")
                    : i == _hoverIndex
                        ? theme.Color("TextRegular")
                        : theme.Color("TextRegular");
            ElPainter.DrawText(
                g,
                item.Label,
                Rectangle.Round(rect),
                font,
                color,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }

        if (Focused && ShowFocusCues && Enabled)
        {
            ElPainter.DrawFocusRing(g, RectangleF.Inflate(bounds, -1, -1), radius, theme.Color("Primary"), ScaleF(1.5f));
        }
    }

    private RectangleF GetItemRect(RectangleF bounds, int index)
    {
        if (index < 0 || _items.Count == 0)
        {
            return RectangleF.Empty;
        }

        var itemWidth = bounds.Width / _items.Count;
        return new RectangleF(bounds.X + itemWidth * index, bounds.Y, itemWidth, bounds.Height);
    }

    private int HitTest(Point location)
    {
        var bounds = new RectangleF(0, 0, Width, Height);
        for (var i = 0; i < _items.Count; i++)
        {
            if (GetItemRect(bounds, i).Contains(location))
            {
                return i;
            }
        }

        return -1;
    }

    private void ApplyTokenHeight()
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        Height = ScaleDip((float)Theme.ControlHeight(EffectiveSize));
    }
}
