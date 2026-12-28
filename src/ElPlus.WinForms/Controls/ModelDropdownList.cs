using System.Drawing;
using System.Drawing.Drawing2D;

namespace ElPlus.WinForms;

/// <summary>模型选择器下拉列表：由 <see cref="ElModelPicker"/> 放入浮层宿主，只负责绘制、悬停与确认处理。</summary>
internal sealed class ModelDropdownList : Control
{
    private readonly IReadOnlyList<ElModelOption> _items;
    private readonly ElWinTheme _theme;
    private readonly float _scale;
    private readonly int _itemHeight;
    private readonly int _itemGap;
    private readonly int _pad;
    private readonly int _visibleRows;
    private readonly ElModelOption? _selected;
    private int _hoverIndex;
    private int _offset;

    public ModelDropdownList(
        IReadOnlyList<ElModelOption> items,
        ElModelOption? selected,
        ElWinTheme theme,
        float scale)
    {
        _items = items;
        _selected = selected;
        _theme = theme;
        _scale = scale;
        _pad = Math.Max(1, (int)Math.Round(4 * scale));
        _itemGap = Math.Max(0, (int)Math.Round(2 * scale));
        var nameFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Bold, scale);
        var metaFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, scale);
        var hasMeta = items.Any(item => !string.IsNullOrEmpty(item.Provider) || !string.IsNullOrEmpty(item.Detail));
        var padY = Math.Max(1, (int)Math.Round(8 * scale));
        var contentHeight = nameFont.Height + (hasMeta ? Math.Max(0, (int)Math.Round(2 * scale)) + metaFont.Height : 0);
        _itemHeight = Math.Max(1, padY * 2 + contentHeight + _itemGap);
        var maxHeight = (int)Math.Round(260 * scale);
        var maxRows = Math.Max(1, (maxHeight - _pad * 2) / Math.Max(1, _itemHeight));
        _visibleRows = Math.Min(Math.Max(1, items.Count), maxRows);
        var selectedIndex = selected is null ? -1 : IndexOf(selected);
        _hoverIndex = selectedIndex >= 0 ? selectedIndex : (items.Count > 0 ? 0 : -1);
        EnsureVisible();
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw,
            true);
        BackColor = theme.Color("BgOverlay");
    }

    /// <summary>候选项被确认（点击或键盘 Enter）时触发，参数为索引。</summary>
    public event Action<int>? Commit;

    /// <summary>候选项快照。</summary>
    public IReadOnlyList<ElModelOption> Items => _items;

    /// <summary>当前悬停项索引；-1 表示无悬停。</summary>
    public int HoveredIndex => _hoverIndex;

    /// <summary>当前可见窗口起始索引（供测试与内部诊断）。</summary>
    internal int ScrollOffset => _offset;

    /// <inheritdoc />
    public override Size GetPreferredSize(Size proposedSize)
    {
        var height = _visibleRows * _itemHeight + _pad * 2;
        return new Size(Math.Max(1, proposedSize.Width > 0 ? proposedSize.Width : 200), Math.Max(1, height));
    }

    /// <summary>按方向键移动悬停项（循环）。</summary>
    public void MoveHover(int delta)
    {
        if (_items.Count == 0)
        {
            return;
        }

        var count = _items.Count;
        var next = ((_hoverIndex + delta) % count + count) % count;
        _hoverIndex = next;
        EnsureVisible();
        Invalidate();
    }

    /// <summary>把悬停项移动到指定索引（Home / End）。</summary>
    public void MoveHoverTo(int index)
    {
        if (_items.Count == 0)
        {
            return;
        }

        _hoverIndex = ElMath.Clamp(index, 0, _items.Count - 1);
        EnsureVisible();
        Invalidate();
    }

    /// <summary>确认当前悬停项。</summary>
    public void CommitHovered()
    {
        if (_hoverIndex >= 0 && _hoverIndex < _items.Count)
        {
            Commit?.Invoke(_hoverIndex);
        }
    }

    /// <summary>按滚轮增量滚动可见窗口（由列表自身或 <see cref="ElModelPicker"/> 转发）。</summary>
    public void HandleWheel(int delta)
    {
        if (delta == 0 || _items.Count <= _visibleRows)
        {
            return;
        }

        var lines = Math.Max(1, SystemInformation.MouseWheelScrollLines);
        var maxOffset = Math.Max(0, _items.Count - _visibleRows);
        var next = ElMath.Clamp(_offset + (delta > 0 ? -lines : lines), 0, maxOffset);
        if (next != _offset)
        {
            _offset = next;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var index = HitTest(e.Y);
        if (index >= 0 && index != _hoverIndex)
        {
            _hoverIndex = index;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        var index = HitTest(e.Y);
        if (index >= 0 && index < _items.Count)
        {
            _hoverIndex = index;
            Commit?.Invoke(index);
        }
    }

    /// <inheritdoc />
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        HandleWheel(e.Delta);
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(_theme.Color("BgOverlay"));

        if (_items.Count == 0)
        {
            return;
        }

        var nameFont = _theme.GetFont((float)_theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Bold, _scale);
        var metaFont = _theme.GetFont((float)_theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, _scale);
        var padX = Math.Max(1, (int)Math.Round(10 * _scale));
        var padY = Math.Max(1, (int)Math.Round(8 * _scale));
        var metaGap = Math.Max(1, (int)Math.Round(6 * _scale));
        var metaTopGap = Math.Max(0, (int)Math.Round(2 * _scale));
        var radius = (float)_theme.Scalar(ElTokenKeys.CornerRadiusBase) * _scale;
        var checkSize = Math.Max(1, (int)Math.Round(12 * _scale));
        var checkGap = Math.Max(1, (int)Math.Round(8 * _scale));
        var itemMargin = _itemGap;
        var rows = Math.Min(_visibleRows, Math.Max(0, _items.Count - _offset));

        for (var row = 0; row < rows; row++)
        {
            var i = _offset + row;
            var item = _items[i];
            var rowRect = new RectangleF(
                _pad,
                _pad + row * _itemHeight,
                Math.Max(1, Width - _pad * 2),
                Math.Max(1, _itemHeight - itemMargin));
            var selected = ReferenceEquals(item, _selected);
            var hovered = i == _hoverIndex;
            if (selected)
            {
                ElPainter.FillRounded(g, rowRect, radius, _theme.Color("Fill"));
            }
            else if (hovered)
            {
                ElPainter.FillRounded(g, rowRect, radius, _theme.Color("FillLight"));
            }

            var contentRect = new RectangleF(
                rowRect.X + padX,
                rowRect.Y,
                Math.Max(1f, rowRect.Width - padX * 2f),
                rowRect.Height);
            var checkLeft = contentRect.Right - checkSize;
            if (selected)
            {
                DrawCheck(g, new RectangleF(checkLeft, rowRect.Y + (rowRect.Height - checkSize) / 2f, checkSize, checkSize), _theme.Color("Primary"));
                contentRect.Width = Math.Max(0f, checkLeft - checkGap - contentRect.X);
            }

            if (contentRect.Width <= 0f)
            {
                continue;
            }

            var contentHeight = nameFont.Height + (string.IsNullOrEmpty(item.Provider) && string.IsNullOrEmpty(item.Detail)
                ? 0
                : metaTopGap + metaFont.Height);
            var textTop = rowRect.Y + Math.Max(0f, (rowRect.Height - contentHeight) / 2f);
            ElPainter.DrawText(
                g,
                item.Name,
                new Rectangle((int)Math.Round(contentRect.X), (int)Math.Round(textTop), (int)Math.Ceiling(contentRect.Width), nameFont.Height),
                nameFont,
                selected ? _theme.Color("Primary") : _theme.Color("TextRegular"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            var hasProvider = !string.IsNullOrEmpty(item.Provider);
            var hasDetail = !string.IsNullOrEmpty(item.Detail);
            if (!hasProvider && !hasDetail)
            {
                continue;
            }

            var metaTop = textTop + nameFont.Height + metaTopGap;
            var metaRect = new Rectangle((int)Math.Round(contentRect.X), (int)Math.Round(metaTop), (int)Math.Ceiling(contentRect.Width), metaFont.Height);
            if (hasProvider)
            {
                var providerText = item.Provider!;
                var providerWidth = hasDetail
                    ? Math.Min(metaRect.Width, Math.Max(1, TextRenderer.MeasureText(providerText, metaFont).Width))
                    : metaRect.Width;
                ElPainter.DrawText(
                    g,
                    providerText,
                    new Rectangle(metaRect.X, metaRect.Y, providerWidth, metaRect.Height),
                    metaFont,
                    _theme.Color("TextSecondary"),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                if (hasDetail)
                {
                    var detailLeft = metaRect.X + providerWidth + metaGap;
                    var detailWidth = Math.Max(0, metaRect.Right - detailLeft);
                    if (detailWidth > 0)
                    {
                        ElPainter.DrawText(
                            g,
                            item.Detail!,
                            new Rectangle(detailLeft, metaRect.Y, detailWidth, metaRect.Height),
                            metaFont,
                            _theme.Color("TextPlaceholder"),
                            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                    }
                }
            }
            else
            {
                ElPainter.DrawText(
                    g,
                    item.Detail!,
                    metaRect,
                    metaFont,
                    _theme.Color("TextPlaceholder"),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }
    }

    private void DrawCheck(Graphics g, RectangleF rect, Color color)
    {
        var penWidth = Math.Max(1.5f, 1.5f * _scale);
        using var pen = new Pen(color, penWidth)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round,
        };
        var left = new PointF(rect.X + rect.Width * 0.12f, rect.Y + rect.Height * 0.52f);
        var mid = new PointF(rect.X + rect.Width * 0.42f, rect.Y + rect.Height * 0.82f);
        var right = new PointF(rect.X + rect.Width * 0.90f, rect.Y + rect.Height * 0.20f);
        g.DrawLines(pen, new[] { left, mid, right });
    }

    private int IndexOf(ElModelOption option)
    {
        for (var i = 0; i < _items.Count; i++)
        {
            if (ReferenceEquals(_items[i], option))
            {
                return i;
            }
        }

        return -1;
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
        else if (_hoverIndex >= _offset + _visibleRows)
        {
            _offset = _hoverIndex - _visibleRows + 1;
        }

        _offset = ElMath.Clamp(_offset, 0, Math.Max(0, _items.Count - _visibleRows));
    }

    private int HitTest(int y)
    {
        if (_items.Count == 0)
        {
            return -1;
        }

        var row = (y - _pad) / Math.Max(1, _itemHeight);
        var rows = Math.Min(_visibleRows, _items.Count - _offset);
        return row >= 0 && row < rows ? _offset + row : -1;
    }
}
