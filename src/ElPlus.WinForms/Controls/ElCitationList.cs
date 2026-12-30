using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 版引用来源列表：自绘编号徽标、标题 / 域名、摘要与跳转指示。
/// <para>
/// 条目不自行打开链接；鼠标点击或键盘 Enter / 空格激活条目时触发 <see cref="ItemClicked"/>。
/// 集合变化后自动重算高度并重绘，支持纵向滚动查看超出可视区的条目。
/// </para>
/// </summary>
public class ElCitationList : ElControlBase
{
    private const float ItemGapDip = 6f;
    private const float ItemPaddingXDip = 8f;
    private const float ItemPaddingYDip = 6f;
    private const float BadgeSizeDip = 20f;
    private const float BadgeGapDip = 8f;
    private const float DomainGapDip = 8f;
    private const float SnippetGapDip = 3f;
    private const float ArrowGapDip = 8f;
    private const float MinHeightDip = 44f;

    private readonly ObservableCollection<ElCitationItem> _items = new();
    private int _hoverIndex = -1;
    private int _pressedIndex = -1;
    private int _selectedIndex = -1;
    private int _scrollOffset;
    private bool _updatingHeight;

    /// <summary>初始化引用来源列表。</summary>
    public ElCitationList()
    {
        AccessibleRole = AccessibleRole.List;
        TabStop = true;
        Size = new Size(460, 44);
        _items.CollectionChanged += OnItemsChanged;
        UpdatePreferredHeight();
    }

    /// <summary>引用来源条目集合（按顺序展示）。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ObservableCollection<ElCitationItem> Items => _items;

    /// <summary>点击或键盘激活某条引用时触发；事件参数提供被点击的条目。</summary>
    public event EventHandler<ElCitationEventArgs>? ItemClicked;

    /// <summary>取指定索引条目的点击区域（控件坐标），用于测试与诊断；索引越界时返回空矩形。</summary>
    internal RectangleF GetItemBounds(int index)
    {
        if (index < 0 || index >= _items.Count)
        {
            return RectangleF.Empty;
        }

        var layouts = BuildLayouts(Theme);
        return index < layouts.Count ? layouts[index].ItemRect : RectangleF.Empty;
    }

    /// <inheritdoc />
    protected override bool IsInputKey(Keys keyData) => (keyData & Keys.KeyCode) switch
    {
        Keys.Up or Keys.Down or Keys.Enter or Keys.Space => true,
        _ => base.IsInputKey(keyData),
    };

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        UpdatePreferredHeight();
    }

    /// <inheritdoc />
    protected override void OnControlSizeChanged()
    {
        UpdatePreferredHeight();
    }

    /// <inheritdoc />
    protected override void OnThemeChanged()
    {
        base.OnThemeChanged();
        UpdatePreferredHeight();
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnLocaleChanged()
    {
        base.OnLocaleChanged();
        UpdatePreferredHeight();
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (!_updatingHeight)
        {
            UpdatePreferredHeight();
        }
    }

    /// <inheritdoc />
    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        _hoverIndex = -1;
        _pressedIndex = -1;
        Cursor = Cursors.Default;
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var index = Enabled ? HitIndex(e.Location) : -1;
        if (index != _hoverIndex)
        {
            _hoverIndex = index;
            Cursor = index >= 0 ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverIndex >= 0 || _pressedIndex >= 0)
        {
            _hoverIndex = -1;
            _pressedIndex = -1;
            Cursor = Cursors.Default;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (!Enabled || e.Button != MouseButtons.Left)
        {
            return;
        }

        Focus();
        var index = HitIndex(e.Location);
        _pressedIndex = index;
        if (index >= 0)
        {
            _selectedIndex = index;
        }

        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        var pressedIndex = _pressedIndex;
        _pressedIndex = -1;
        base.OnMouseUp(e);
        if (pressedIndex < 0 || !Enabled || e.Button != MouseButtons.Left)
        {
            Invalidate();
            return;
        }

        var index = HitIndex(e.Location);
        if (index == pressedIndex && index >= 0 && index < _items.Count)
        {
            RaiseItemClicked(_items[index]);
        }

        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (e.Delta == 0)
        {
            return;
        }

        var max = MaxScrollOffset();
        if (max <= 0)
        {
            return;
        }

        var step = Math.Max(1, (int)Math.Round(ScaleF(40f)));
        var delta = e.Delta > 0 ? -step : step;
        var next = Math.Max(0, Math.Min(max, _scrollOffset + delta));
        if (next != _scrollOffset)
        {
            _scrollOffset = next;
            Invalidate();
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

        switch (e.KeyCode)
        {
            case Keys.Up:
                SetSelectedIndex(_selectedIndex <= 0 ? 0 : _selectedIndex - 1);
                e.Handled = true;
                break;
            case Keys.Down:
                SetSelectedIndex(_selectedIndex < 0 ? 0 : Math.Min(_items.Count - 1, _selectedIndex + 1));
                e.Handled = true;
                break;
            case Keys.Enter:
            case Keys.Space:
                if (_selectedIndex >= 0 && _selectedIndex < _items.Count)
                {
                    RaiseItemClicked(_items[_selectedIndex]);
                    e.Handled = true;
                }

                break;
        }
    }

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (_items.Count == 0)
        {
            var emptyFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
            ElPainter.DrawText(
                g,
                ElWinLocale.Current.Get("el.ai.citation.empty"),
                Rectangle.Round(bounds),
                emptyFont,
                theme.Color("TextPlaceholder"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            return;
        }

        var layouts = BuildLayouts(theme);
        var titleFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Bold, DpiScale);
        var smallFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        var badgeFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
        var badgeRadius = ScaleF(BadgeSizeDip) / 2f;
        var offset = _scrollOffset;

        var state = g.Save();
        g.SetClip(bounds);
        try
        {
            foreach (var layout in layouts)
            {
                var itemRect = OffsetRect(layout.ItemRect, -offset);
                if (itemRect.Bottom < bounds.Top || itemRect.Top > bounds.Bottom)
                {
                    continue;
                }

                var pressed = Enabled && layout.Index == _pressedIndex;
                var hovered = Enabled && layout.Index == _hoverIndex;
                var selected = Focused && layout.Index == _selectedIndex;
                if (pressed)
                {
                    ElPainter.FillRounded(g, itemRect, radius, theme.Color("Fill"));
                }
                else if (hovered || selected)
                {
                    ElPainter.FillRounded(g, itemRect, radius, theme.Color("FillLight"));
                }

                var badgeRect = OffsetRect(layout.BadgeRect, -offset);
                ElPainter.FillRounded(g, badgeRect, badgeRadius, theme.Color("PrimaryLight9"));
                ElPainter.DrawText(
                    g,
                    layout.Item.Index.ToString(),
                    Rectangle.Round(badgeRect),
                    badgeFont,
                    Enabled ? theme.Color("Primary") : theme.Color("DisabledText"),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

                var titleRect = OffsetRect(layout.TitleRect, -offset);
                ElPainter.DrawText(
                    g,
                    layout.Item.Title,
                    Rectangle.Round(titleRect),
                    titleFont,
                    Enabled ? theme.Color("TextPrimary") : theme.Color("DisabledText"),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                if (layout.DomainRect.Width > 0f && !string.IsNullOrEmpty(layout.Item.Domain))
                {
                    var domainRect = OffsetRect(layout.DomainRect, -offset);
                    ElPainter.DrawText(
                        g,
                        layout.Item.Domain,
                        Rectangle.Round(domainRect),
                        smallFont,
                        theme.Color("TextSecondary"),
                        TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                }

                if (layout.SnippetRect.Height > 0f && !string.IsNullOrEmpty(layout.Item.Snippet))
                {
                    var snippetRect = OffsetRect(layout.SnippetRect, -offset);
                    ElPainter.DrawText(
                        g,
                        layout.Item.Snippet,
                        Rectangle.Round(snippetRect),
                        smallFont,
                        theme.Color("TextSecondary"),
                        TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                }

                var arrowRect = OffsetRect(layout.ArrowRect, -offset);
                ElPainter.DrawText(
                    g,
                    "↗",
                    Rectangle.Round(arrowRect),
                    smallFont,
                    theme.Color("TextPlaceholder"),
                    TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
        }
        finally
        {
            g.Restore(state);
        }

        var max = MaxScrollOffset();
        if (max > 0 && Width > 0)
        {
            var trackHeight = Math.Max(1f, bounds.Height);
            var thumbHeight = Math.Max(ScaleF(24f), trackHeight * (trackHeight / (trackHeight + max)));
            var thumbTop = max <= 0 ? 0f : (trackHeight - thumbHeight) * (_scrollOffset / (float)max);
            var thumbRect = new RectangleF(bounds.Right - ScaleF(4f), bounds.Top + thumbTop, ScaleF(3f), thumbHeight);
            ElPainter.FillRounded(g, thumbRect, ScaleF(1.5f), theme.Color("Fill"));
        }
    }

    private static RectangleF OffsetRect(RectangleF rect, float dy) =>
        new(rect.X, rect.Y + dy, rect.Width, rect.Height);

    private void SetSelectedIndex(int index)
    {
        if (index == _selectedIndex)
        {
            return;
        }

        _selectedIndex = index;
        EnsureVisible(index);
        Invalidate();
    }

    private void EnsureVisible(int index)
    {
        if (index < 0 || index >= _items.Count || Height <= 0)
        {
            return;
        }

        var layouts = BuildLayouts(Theme);
        if (index >= layouts.Count)
        {
            return;
        }

        var rect = layouts[index].ItemRect;
        var max = MaxScrollOffset();
        if (rect.Top - _scrollOffset < 0)
        {
            _scrollOffset = Math.Max(0, Math.Min(max, (int)Math.Floor(rect.Top)));
        }
        else if (rect.Bottom - _scrollOffset > Height)
        {
            _scrollOffset = Math.Max(0, Math.Min(max, (int)Math.Ceiling(rect.Bottom - Height)));
        }
    }

    private int HitIndex(Point location)
    {
        if (_items.Count == 0)
        {
            return -1;
        }

        var layouts = BuildLayouts(Theme);
        var point = new PointF(location.X, location.Y + _scrollOffset);
        for (var i = layouts.Count - 1; i >= 0; i--)
        {
            if (layouts[i].ItemRect.Contains(point))
            {
                return layouts[i].Index;
            }
        }

        return -1;
    }

    private int MaxScrollOffset()
    {
        if (_items.Count == 0)
        {
            return 0;
        }

        var layouts = BuildLayouts(Theme);
        var contentHeight = layouts.Count == 0 ? 0f : layouts[layouts.Count - 1].ItemRect.Bottom;
        return Math.Max(0, (int)Math.Ceiling(contentHeight - Height));
    }

    private void RaiseItemClicked(ElCitationItem item)
    {
        ItemClicked?.Invoke(this, new ElCitationEventArgs(item));
    }

    private List<ItemLayout> BuildLayouts(ElWinTheme theme)
    {
        var layouts = new List<ItemLayout>();
        var titleFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Bold, DpiScale);
        var smallFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        var itemPadX = ScaleF(ItemPaddingXDip);
        var itemPadY = ScaleF(ItemPaddingYDip);
        var badgeSize = ScaleF(BadgeSizeDip);
        var badgeGap = ScaleF(BadgeGapDip);
        var domainGap = ScaleF(DomainGapDip);
        var snippetGap = ScaleF(SnippetGapDip);
        var arrowGap = ScaleF(ArrowGapDip);
        var itemWidth = Math.Max(1f, Width);
        var titleRowHeight = Math.Max(titleFont.Height, smallFont.Height);
        var y = 0f;

        for (var i = 0; i < _items.Count; i++)
        {
            var item = _items[i];
            var itemRect = new RectangleF(0f, y, itemWidth, 0f);
            var badgeRect = new RectangleF(itemPadX, y + itemPadY, badgeSize, badgeSize);
            var contentLeft = badgeRect.Right + badgeGap;
            var arrowWidth = Math.Max(1f, TextRenderer.MeasureText("↗", smallFont).Width);
            var arrowRect = new RectangleF(itemWidth - itemPadX - arrowWidth, y + itemPadY, arrowWidth, titleRowHeight);
            var contentWidth = Math.Max(0f, arrowRect.X - arrowGap - contentLeft);
            var titleRect = new RectangleF(contentLeft, y + itemPadY, contentWidth, titleRowHeight);
            var domainRect = RectangleF.Empty;
            if (!string.IsNullOrEmpty(item.Domain))
            {
                var domainWidth = Math.Min(
                    contentWidth,
                    Math.Max(1f, TextRenderer.MeasureText(item.Domain, smallFont).Width));
                domainRect = new RectangleF(contentLeft + contentWidth - domainWidth, y + itemPadY, domainWidth, titleRowHeight);
                titleRect.Width = Math.Max(0f, contentWidth - domainWidth - domainGap);
            }

            var contentHeight = (float)titleRowHeight;
            var snippetRect = RectangleF.Empty;
            if (!string.IsNullOrEmpty(item.Snippet))
            {
                var measured = TextRenderer.MeasureText(
                    item.Snippet,
                    smallFont,
                    new Size(Math.Max(1, (int)Math.Ceiling(contentWidth)), int.MaxValue),
                    TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                var snippetHeight = Math.Max(smallFont.Height, measured.Height);
                snippetRect = new RectangleF(contentLeft, y + itemPadY + titleRowHeight + snippetGap, contentWidth, snippetHeight);
                contentHeight = titleRowHeight + snippetGap + snippetHeight;
            }

            var itemHeight = Math.Max(Math.Max(badgeSize, contentHeight) + itemPadY * 2f, ScaleF(MinHeightDip));
            itemRect.Height = itemHeight;
            layouts.Add(new ItemLayout(i, item, itemRect, badgeRect, titleRect, domainRect, snippetRect, arrowRect));
            y += itemHeight + ScaleF(ItemGapDip);
        }

        return layouts;
    }

    private void UpdatePreferredHeight()
    {
        if (_updatingHeight || IsDisposed || Width <= 0)
        {
            return;
        }

        var height = ScaleF(MinHeightDip);
        if (_items.Count > 0)
        {
            var layouts = BuildLayouts(Theme);
            if (layouts.Count > 0)
            {
                var last = layouts[layouts.Count - 1].ItemRect;
                height = last.Bottom + ScaleF(ItemGapDip);
            }
        }

        var target = Math.Max(1, (int)Math.Round(height));
        if (Height == target)
        {
            return;
        }

        _updatingHeight = true;
        try
        {
            Height = target;
        }
        finally
        {
            _updatingHeight = false;
        }
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        _scrollOffset = Math.Max(0, Math.Min(_scrollOffset, MaxScrollOffset()));
        if (_selectedIndex >= _items.Count)
        {
            _selectedIndex = _items.Count - 1;
        }

        _hoverIndex = -1;
        _pressedIndex = -1;
        UpdatePreferredHeight();
        Invalidate();
    }

    private sealed class ItemLayout
    {
        public ItemLayout(
            int index,
            ElCitationItem item,
            RectangleF itemRect,
            RectangleF badgeRect,
            RectangleF titleRect,
            RectangleF domainRect,
            RectangleF snippetRect,
            RectangleF arrowRect)
        {
            Index = index;
            Item = item;
            ItemRect = itemRect;
            BadgeRect = badgeRect;
            TitleRect = titleRect;
            DomainRect = domainRect;
            SnippetRect = snippetRect;
            ArrowRect = arrowRect;
        }

        public int Index { get; }

        public ElCitationItem Item { get; }

        public RectangleF ItemRect { get; }

        public RectangleF BadgeRect { get; }

        public RectangleF TitleRect { get; }

        public RectangleF DomainRect { get; }

        public RectangleF SnippetRect { get; }

        public RectangleF ArrowRect { get; }
    }
}
