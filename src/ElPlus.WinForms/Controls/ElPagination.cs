using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 原生自绘分页器，对应 Element Plus 的 <c>el-pagination</c>。
/// 支持上一页 / 下一页、页码与省略号、上一页禁用与总数文本，以及键盘左右切换。
/// </summary>
public class ElPagination : ElControlBase
{
    private int _total;
    private int _pageSize = 10;
    private int _currentPage = 1;
    private bool _showTotal = true;
    private int _pagerCount = 7;
    private string? _prevText;
    private string? _nextText;
    private int _hoverIndex = -1;
    private readonly List<(RectangleF Rect, int Page)> _buttons = new();
    private bool _background;
    private bool _hideOnSinglePage;
    private string _layout = "prev, pager, next";
    private IEnumerable<int>? _pageSizes;
    private TextBox? _jumperBox;

    /// <summary>初始化分页器。</summary>
    public ElPagination()
    {
        Size = new Size(520, 32);
        AccessibleRole = AccessibleRole.PageTabList;
    }

    /// <summary>数据总条数，默认 0。</summary>
    [DefaultValue(0)]
    public int Total
    {
        get => _total;
        set
        {
            _total = Math.Max(0, value);
            ClampCurrentPage();
            Invalidate();
        }
    }

    /// <summary>每页条数，默认 10；必须大于 0。</summary>
    [DefaultValue(10)]
    public int PageSize
    {
        get => _pageSize;
        set
        {
            var normalized = Math.Max(1, value);
            if (_pageSize == normalized)
            {
                return;
            }

            _pageSize = normalized;
            ClampCurrentPage();
            Invalidate();
            PageSizeChanged?.Invoke(this, new ElPaginationSizeEventArgs(_pageSize, _currentPage));
        }
    }

    /// <summary>当前页码（从 1 开始），默认 1；赋值会被钳制到 [1, PageCount]。</summary>
    [DefaultValue(1)]
    public int CurrentPage
    {
        get => _currentPage;
        set => GoTo(value);
    }

    /// <summary>是否显示总条数文本，默认 true。</summary>
    [DefaultValue(true)]
    public bool ShowTotal
    {
        get => _showTotal;
        set
        {
            _showTotal = value;
            Invalidate();
        }
    }

    /// <summary>页码按钮最大数量（含首尾与省略号），默认 7；最小 5。</summary>
    [DefaultValue(7)]
    public int PagerCount
    {
        get => _pagerCount;
        set
        {
            _pagerCount = Math.Max(5, value | 1);
            Invalidate();
        }
    }

    /// <summary>总页数（至少为 1）。</summary>
    [Browsable(false)]
    public int PageCount => Math.Max(1, (int)Math.Ceiling(_total / (double)_pageSize));

    /// <summary>是否为页码按钮显示背景色，默认 false；对齐 WPF ElPagination.Background。</summary>
    [DefaultValue(false)]
    public bool Background
    {
        get => _background;
        set
        {
            _background = value;
            Invalidate();
        }
    }

    /// <summary>只有一页时是否隐藏整个分页器，默认 false；对齐 WPF ElPagination.HideOnSinglePage。</summary>
    [DefaultValue(false)]
    public bool HideOnSinglePage
    {
        get => _hideOnSinglePage;
        set
        {
            _hideOnSinglePage = value;
            UpdateVisibility();
        }
    }

    /// <summary>显示布局，逗号分隔（total / sizes / prev / pager / next / jumper），默认 “prev, pager, next”；有意隐藏基类 <see cref="Control.Layout"/>，对齐 WPF ElPagination.Layout。</summary>
#pragma warning disable CS0108
    [DefaultValue("prev, pager, next")]
    public new string Layout
    {
        get => _layout;
        set
        {
            _layout = value ?? string.Empty;
            Invalidate();
        }
    }
#pragma warning restore CS0108

    /// <summary>每页条数选项，默认 null（使用 10 / 20 / 50 / 100）；对齐 WPF ElPagination.PageSizes。</summary>
    [DefaultValue(null)]
    public IEnumerable<int>? PageSizes
    {
        get => _pageSizes;
        set
        {
            _pageSizes = value?.Where(x => x > 0).Distinct().OrderBy(x => x).ToArray();
            Invalidate();
        }
    }

    /// <summary>页码项集合（只读），对齐 WPF ElPagination.PagerItems。</summary>
    [Browsable(false)]
    public IReadOnlyList<ElPagerItem> PagerItems =>
        BuildPagerItems(PageCount, _currentPage, _pagerCount);

    /// <summary>按给定总页数、当前页与页码槽位数生成页码项（槽位规范为 5–21 的奇数）；对齐 WPF ElPagination.BuildPagerItems。</summary>
    /// <param name="pageCount">总页数。</param>
    /// <param name="currentPage">当前页码。</param>
    /// <param name="pagerCount">页码槽位数量。</param>
    /// <returns>页码项列表，省略号项的 <see cref="ElPagerItem.IsMore"/> 为 true。</returns>
    public static IReadOnlyList<ElPagerItem> BuildPagerItems(int pageCount, int currentPage, int pagerCount)
    {
        var count = Math.Max(1, pageCount);
        var current = ElMath.Clamp(currentPage, 1, count);
        var slots = NormalizePagerCount(pagerCount);
        var items = new List<ElPagerItem>();
        if (count <= slots)
        {
            for (var i = 1; i <= count; i++)
            {
                items.Add(CreatePageItem(i, current));
            }

            return items;
        }

        var innerCount = slots - 4;
        var halfInner = innerCount / 2;
        var nearStart = current <= (slots - 2) - halfInner;
        var nearEnd = current >= count - (slots - 3) + halfInner;

        if (nearStart)
        {
            for (var i = 1; i <= slots - 2; i++)
            {
                items.Add(CreatePageItem(i, current));
            }

            items.Add(CreateMoreItem());
            items.Add(CreatePageItem(count, current));
        }
        else if (nearEnd)
        {
            items.Add(CreatePageItem(1, current));
            items.Add(CreateMoreItem());
            for (var i = count - (slots - 2) + 1; i <= count; i++)
            {
                items.Add(CreatePageItem(i, current));
            }
        }
        else
        {
            items.Add(CreatePageItem(1, current));
            items.Add(CreateMoreItem());
            var start = current - halfInner;
            for (var i = start; i < start + innerCount; i++)
            {
                items.Add(CreatePageItem(i, current));
            }

            items.Add(CreateMoreItem());
            items.Add(CreatePageItem(count, current));
        }

        return items;
    }

    private static int NormalizePagerCount(int pagerCount)
    {
        var value = ElMath.Clamp(pagerCount, 5, 21);
        return value % 2 == 0 ? Math.Min(21, value + 1) : value;
    }

    private static ElPagerItem CreatePageItem(int page, int current) => new()
    {
        PageNumber = page,
        Text = page.ToString(System.Globalization.CultureInfo.InvariantCulture),
        IsCurrent = page == current,
    };

    private static ElPagerItem CreateMoreItem() => new()
    {
        PageNumber = 0,
        Text = "…",
        IsMore = true,
    };

    /// <summary>当前页码变化时触发。</summary>
    public event EventHandler? CurrentChanged;

    /// <summary>每页条数变化时触发。</summary>
    public event EventHandler<ElPaginationSizeEventArgs>? PageSizeChanged;

    /// <summary>跳转到指定页（自动钳制），页码变化时触发 <see cref="CurrentChanged"/>。</summary>
    /// <param name="page">目标页码。</param>
    public void GoTo(int page)
    {
        var normalized = ElMath.Clamp(page, 1, PageCount);
        if (_currentPage == normalized)
        {
            return;
        }

        _currentPage = normalized;
        Invalidate();
        CurrentChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>跳转到下一页。</summary>
    public void Next() => GoTo(_currentPage + 1);

    /// <summary>跳转到上一页。</summary>
    public void Previous() => GoTo(_currentPage - 1);

    /// <summary>跳转到上一页，对齐 WPF ElPagination.Prev（与 <see cref="Previous"/> 等价）。</summary>
    public void Prev() => GoTo(_currentPage - 1);

    /// <summary>上一页按钮文案；null 表示显示箭头图标，默认 null。</summary>
    [DefaultValue(null)]
    public string? PrevText
    {
        get => _prevText;
        set
        {
            if (string.Equals(_prevText, value, StringComparison.Ordinal))
            {
                return;
            }

            _prevText = value;
            Invalidate();
        }
    }

    /// <summary>下一页按钮文案；null 表示显示箭头图标，默认 null。</summary>
    [DefaultValue(null)]
    public string? NextText
    {
        get => _nextText;
        set
        {
            if (string.Equals(_nextText, value, StringComparison.Ordinal))
            {
                return;
            }

            _nextText = value;
            Invalidate();
        }
    }

    /// <summary>是否配置了上一页文案（对齐 WPF ElPagination.HasPrevText）。</summary>
    [Browsable(false)]
    public bool HasPrevText => !string.IsNullOrEmpty(_prevText);

    /// <summary>是否配置了下一页文案（对齐 WPF ElPagination.HasNextText）。</summary>
    [Browsable(false)]
    public bool HasNextText => !string.IsNullOrEmpty(_nextText);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyTokenHeight();
        UpdateVisibility();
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

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!Enabled || e.Button != MouseButtons.Left)
        {
            return;
        }

        var index = HitTest(e.Location);
        if (index >= 0 && index < _buttons.Count)
        {
            var page = _buttons[index].Page;
            if (page == 0)
            {
                Previous();
            }
            else if (page == -1)
            {
                Next();
            }
            else if (page > 0)
            {
                GoTo(page);
            }
            else if (page == -3)
            {
                var options = EffectivePageSizes;
                var next = options.FirstOrDefault(x => x > _pageSize);
                if (next == 0)
                {
                    next = options[0];
                }

                PageSize = next;
            }
            else if (page == -4)
            {
                OpenJumper(_buttons[index].Rect);
            }
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!Enabled)
        {
            return;
        }

        if (e.KeyCode == Keys.Left)
        {
            Previous();
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Right)
        {
            Next();
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Home)
        {
            GoTo(1);
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.End)
        {
            GoTo(PageCount);
            e.Handled = true;
        }
    }

    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Left or Keys.Right or Keys.Home or Keys.End || base.IsInputKey(keyData);

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        _buttons.Clear();
        var scale = DpiScale;
        var size = ScaleF(28f);
        var gap = ScaleF(4f);
        var x = bounds.X;
        var y = bounds.Y + (bounds.Height - size) / 2f;
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
        using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, scale);

        foreach (var token in LayoutTokens)
        {
            switch (token)
            {
                case "total":
                    if (ShowTotal)
                    {
                        var totalText = ElWinLocale.Current.PaginationTotal(Total);
                        var totalWidth = TextRenderer.MeasureText(totalText, font).Width + ScaleF(6f);
                        ElPainter.DrawText(
                            g,
                            totalText,
                            new Rectangle((int)x, (int)bounds.Y, (int)Math.Max(0, totalWidth), (int)bounds.Height),
                            font,
                            theme.Color("TextRegular"),
                            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
                        x += totalWidth;
                    }

                    break;
                case "sizes":
                    var sizesRect = new RectangleF(x, y, ScaleF(84f), size);
                    var sizesIndex = _buttons.Count;
                    _buttons.Add((sizesRect, -3));
                    ElPainter.FillRounded(g, sizesRect, radius, theme.Color("BgBase"));
                    ElPainter.DrawRounded(g, sizesRect, radius, theme.Color("Border"), 1f);
                    ElPainter.DrawText(
                        g,
                        ElWinLocale.Current.PaginationPageSize(_pageSize),
                        Rectangle.Round(sizesRect),
                        font,
                        _hoverIndex == sizesIndex ? theme.Color("Primary") : theme.Color("TextRegular"),
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
                    x += sizesRect.Width + gap;
                    break;
                case "prev":
                    var prevRect = new RectangleF(x, y, size, size);
                    _buttons.Add((prevRect, 0));
                    DrawNavButton(g, theme, prevRect, radius, _prevText ?? "‹", _currentPage > 1, _hoverIndex == 0);
                    x += size + gap;
                    break;
                case "pager":
                    var pages = PagerItems;
                    for (var i = 0; i < pages.Count; i++)
                    {
                        var item = pages[i];
                        var rect = new RectangleF(x, y, size, size);
                        var buttonIndex = _buttons.Count;
                        _buttons.Add((rect, item.IsMore ? -2 : item.PageNumber));
                        if (item.IsMore)
                        {
                            ElPainter.DrawText(
                                g,
                                "···",
                                Rectangle.Round(rect),
                                font,
                                theme.Color("TextPlaceholder"),
                                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
                        }
                        else
                        {
                            if (_background || item.IsCurrent)
                            {
                                ElPainter.FillRounded(
                                    g,
                                    rect,
                                    radius,
                                    item.IsCurrent
                                        ? theme.Color("Primary")
                                        : buttonIndex == _hoverIndex ? theme.Color("PrimaryLight9") : theme.Color("FillLight"));
                            }
                            else if (buttonIndex == _hoverIndex)
                            {
                                ElPainter.FillRounded(g, rect, radius, theme.Color("FillLight"));
                            }

                            ElPainter.DrawText(
                                g,
                                item.Text,
                                Rectangle.Round(rect),
                                font,
                                item.IsCurrent ? theme.Color("White") : theme.Color("TextRegular"),
                                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
                        }

                        x += size + gap;
                    }

                    break;
                case "next":
                    var nextRect = new RectangleF(x, y, size, size);
                    _buttons.Add((nextRect, -1));
                    DrawNavButton(g, theme, nextRect, radius, _nextText ?? "›", _currentPage < PageCount, _hoverIndex == _buttons.Count - 1);
                    x += size + gap;
                    break;
                case "jumper":
                    var label = ElWinLocale.Current.PaginationGotoText;
                    var labelWidth = TextRenderer.MeasureText(label, font).Width;
                    ElPainter.DrawText(
                        g,
                        label,
                        new Rectangle((int)x, (int)bounds.Y, labelWidth, (int)bounds.Height),
                        font,
                        theme.Color("TextRegular"),
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
                    x += labelWidth + gap;
                    var jumpRect = new RectangleF(x, y, ScaleF(44f), size);
                    _buttons.Add((jumpRect, -4));
                    ElPainter.FillRounded(g, jumpRect, radius, theme.Color("BgBase"));
                    ElPainter.DrawRounded(g, jumpRect, radius, theme.Color("Border"), 1f);
                    ElPainter.DrawText(
                        g,
                        _jumperBox is null ? _currentPage.ToString() : string.Empty,
                        Rectangle.Round(jumpRect),
                        font,
                        theme.Color("TextRegular"),
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
                    x += jumpRect.Width + gap;
                    break;
            }
        }

        if (Focused && ShowFocusCues && Enabled)
        {
            ElPainter.DrawFocusRing(g, RectangleF.Inflate(bounds, -1, -1), ScaleF(2f), theme.Color("Primary"), ScaleF(1.5f));
        }
    }

    private string[] LayoutTokens => ElSplit.SplitTrim(_layout, new[] { ',' })
        .Select(token => token.ToLowerInvariant())
        .Where(token => token is "total" or "sizes" or "prev" or "pager" or "next" or "jumper")
        .ToArray();

    private IReadOnlyList<int> EffectivePageSizes =>
        _pageSizes is not null && _pageSizes.Any() ? _pageSizes.ToArray() : new[] { 10, 20, 50, 100 };

    private void OpenJumper(RectangleF rect)
    {
        CloseJumper();
        var box = new TextBox
        {
            Text = string.Empty,
            Bounds = Rectangle.Round(rect),
            MaxLength = 6,
            BorderStyle = BorderStyle.None,
            Font = Font,
            TextAlign = HorizontalAlignment.Center,
        };
        box.KeyDown += OnJumperKeyDown;
        box.Leave += OnJumperLeave;
        _jumperBox = box;
        Controls.Add(box);
        box.Focus();
        Invalidate();
    }

    private void OnJumperKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter && _jumperBox is not null && int.TryParse(_jumperBox.Text, out var page))
        {
            GoTo(page);
            CloseJumper();
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Escape)
        {
            CloseJumper();
            e.Handled = true;
        }
    }

    private void OnJumperLeave(object? sender, EventArgs e) => CloseJumper();

    private void CloseJumper()
    {
        if (_jumperBox is not null)
        {
            _jumperBox.KeyDown -= OnJumperKeyDown;
            _jumperBox.Leave -= OnJumperLeave;
            _jumperBox.Dispose();
            _jumperBox = null;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            CloseJumper();
        }

        base.Dispose(disposing);
    }

    private void UpdateVisibility()
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        var shouldShow = !_hideOnSinglePage || PageCount > 1;
        if (Visible != shouldShow)
        {
            Visible = shouldShow;
        }
    }

    private void ClampCurrentPage()
    {
        _currentPage = ElMath.Clamp(_currentPage, 1, PageCount);
        UpdateVisibility();
    }

    private void DrawNavButton(Graphics g, ElWinTheme theme, RectangleF rect, float radius, string symbol, bool enabled, bool hover)
    {
        if (hover && enabled)
        {
            ElPainter.FillRounded(g, rect, radius, theme.Color("FillLight"));
        }
        else
        {
            ElPainter.FillRounded(g, rect, radius, theme.Color("BgBase"));
        }

        using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeLarge), FontStyle.Regular, DpiScale);
        ElPainter.DrawText(
            g,
            symbol,
            Rectangle.Round(rect),
            font,
            enabled ? theme.Color("TextRegular") : theme.Color("TextDisabled"),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }

    private int HitTest(Point location)
    {
        for (var i = 0; i < _buttons.Count; i++)
        {
            if (_buttons[i].Rect.Contains(location))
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

        var height = ScaleDip((float)Theme.ControlHeight(EffectiveSize));
        if (Height != height)
        {
            Height = height;
        }
    }
}
