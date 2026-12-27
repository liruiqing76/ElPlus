using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>下拉选项列表：由 <see cref="ElSelect"/> 放入浮层宿主，只负责绘制与命中处理。</summary>
internal sealed class SelectDropdownList : Control
{
    /// <summary>下拉列表最多同时显示的行数，超出部分滚动查看（对齐 <c>AutoCompleteList</c>）。</summary>
    private const int MaxVisibleRows = 8;

    private readonly IReadOnlyList<ElOption> _items;
    private readonly ElWinTheme _theme;
    private readonly float _scale;
    private readonly int _itemHeight;
    private readonly int _pad;
    private readonly int _selectedIndex;
    private int _hoverIndex;
    private int _offset;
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
        EnsureVisible();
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

    /// <summary>当前可见窗口的起始索引（供测试与内部诊断）。</summary>
    internal int ScrollOffset => _offset;

    public override Size GetPreferredSize(Size proposedSize)
    {
        var rows = Math.Min(Math.Max(1, _items.Count), MaxVisibleRows);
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
                EnsureVisible();
                Invalidate();
                return;
            }
        }
    }

    /// <summary>
    /// 把悬停项移动到指定索引（Home / End）；目标为禁用项时按 <paramref name="direction"/> 方向就近寻找可用项。
    /// </summary>
    public void MoveHoverTo(int index, int direction)
    {
        if (_items.Count == 0)
        {
            return;
        }

        index = ElMath.Clamp(index, 0, _items.Count - 1);
        for (var i = 0; i < _items.Count; i++)
        {
            if (!_items[index].Disabled)
            {
                _hoverIndex = index;
                EnsureVisible();
                Invalidate();
                return;
            }

            index += direction >= 0 ? 1 : -1;
            if (index < 0)
            {
                index = _items.Count - 1;
            }
            else if (index >= _items.Count)
            {
                index = 0;
            }
        }
    }

    /// <summary>按一页（可见行数）移动悬停项，跳过禁用项（PageUp / PageDown）。</summary>
    public void MoveHoverPage(int delta)
    {
        if (_items.Count == 0)
        {
            return;
        }

        var from = _hoverIndex < 0 ? (delta > 0 ? -1 : _items.Count) : _hoverIndex;
        MoveHoverTo(from + delta * MaxVisibleRows, delta);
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

        var font = _theme.GetFont((float)_theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, _scale);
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

        var visibleRows = Math.Min(MaxVisibleRows, Math.Max(0, _items.Count - _offset));
        for (var row = 0; row < visibleRows; row++)
        {
            var i = _offset + row;
            var rect = new Rectangle(1, _pad + row * _itemHeight, Math.Max(0, Width - 2), _itemHeight);
            var item = _items[i];
            if (i == _hoverIndex && !item.Disabled)
            {
                ElPainter.FillRounded(g, new RectangleF(rect.X, rect.Y + 1, rect.Width, rect.Height - 2), 3f * _scale, _theme.Color("FillLight"));
            }

            var selected = _multiple ? _selectedOptions.Contains(item) : i == _selectedIndex;
            var color = item.Disabled
                ? _theme.Color("DisabledText")
                : selected ? _theme.Color("Primary") : _theme.Color("TextRegular");
            var textLeft = rect.X + padX;
            if (_multiple)
            {
                var boxSize = (int)Math.Round(14 * _scale);
                var box = new RectangleF(rect.X + (float)Math.Round(10 * _scale), rect.Y + (rect.Height - boxSize) / 2f, boxSize, boxSize);
                ElPainter.DrawRounded(g, box, 2f * _scale, item.Disabled ? _theme.Color("DisabledBorder") : _theme.Color("Border"), 1f * _scale);
                if (selected)
                {
                    ElPainter.FillRounded(g, RectangleF.Inflate(box, -2 * _scale, -2 * _scale), 1f * _scale, _theme.Color("Primary"));
                }

                textLeft = rect.X + (int)Math.Round(32 * _scale);
            }

            ElPainter.DrawText(
                g,
                item.Label,
                new Rectangle(textLeft, rect.Y, Math.Max(0, rect.Right - textLeft - padX), rect.Height),
                font,
                color,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }

    /// <summary>按滚轮增量滚动可见窗口（由列表自身、<see cref="ElSelect"/> 或筛选框转发）。</summary>
    /// <param name="delta">滚轮增量（正数向上）。</param>
    public void HandleWheel(int delta)
    {
        if (delta == 0)
        {
            return;
        }

        var lines = Math.Max(1, SystemInformation.MouseWheelScrollLines);
        var maxOffset = Math.Max(0, _items.Count - MaxVisibleRows);
        var next = ElMath.Clamp(_offset + (delta > 0 ? -lines : lines), 0, maxOffset);
        if (next != _offset)
        {
            _offset = next;
            Invalidate();
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        HandleWheel(e.Delta);
    }

    /// <summary>把悬停项滚动进可见窗口。</summary>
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

        var row = (y - _pad) / Math.Max(1, _itemHeight);
        var visibleRows = Math.Min(MaxVisibleRows, _items.Count - _offset);
        return row >= 0 && row < visibleRows ? _offset + row : -1;
    }
}
