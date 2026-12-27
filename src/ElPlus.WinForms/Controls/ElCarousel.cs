using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 轮播图，对应 Element Plus 的 <c>el-carousel</c>。
/// 自绘当前条目卡片、底部指示器与左右切换按钮，支持自动播放、循环、卡片模式、悬停暂停与键盘左右键。
/// </summary>
public class ElCarousel : ElControlBase
{
    private readonly List<string> _items = new();
    private readonly List<RectangleF> _indicatorRects = new();
    private int _selectedIndex;
    private int _initialIndex;
    private bool _autoPlay;
    private int _interval = 3000;
    private bool _loop = true;
    private bool _pauseOnHover = true;
    private double _cardScale = 0.83d;
    private ElCarouselIndicatorPosition _indicatorPosition = ElCarouselIndicatorPosition.Inside;
    private ElCarouselArrow _arrow = ElCarouselArrow.Always;
    private ElCarouselTrigger _trigger = ElCarouselTrigger.Hover;
    private ElCarouselType _type = ElCarouselType.Default;
    private bool _initialApplied;
    private System.Windows.Forms.Timer? _timer;
    private RectangleF _prevRect;
    private RectangleF _nextRect;

    /// <summary>初始化轮播图。</summary>
    public ElCarousel()
    {
        Size = new Size(480, 180);
        AccessibleRole = AccessibleRole.Pane;
    }

    /// <summary>轮播条目文本列表。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IList<string> Items => _items;

    /// <summary>当前条目索引，默认 0；越界时按 0 处理，变化时触发 <see cref="IndexChanged"/>。</summary>
    [DefaultValue(0)]
    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            var normalized = value >= 0 && value < _items.Count ? value : 0;
            if (_selectedIndex == normalized)
            {
                return;
            }

            _selectedIndex = normalized;
            Invalidate();
            IndexChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>当前激活项索引，与 <see cref="SelectedIndex"/> 同步，默认 0。</summary>
    [DefaultValue(0)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int ActiveIndex
    {
        get => SelectedIndex;
        set => SelectedIndex = value;
    }

    /// <summary>初始激活项索引（首次创建句柄时生效），默认 0；仅当当前索引为 0 时应用。</summary>
    [DefaultValue(0)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int InitialIndex
    {
        get => _initialIndex;
        set
        {
            _initialIndex = Math.Max(0, value);
            if (_initialApplied && _initialIndex > 0 && _selectedIndex == 0 && _items.Count > 0)
            {
                GoTo(_initialIndex);
            }
        }
    }

    /// <summary>是否循环切换，默认 true；为 false 时 <see cref="Next"/> 与 <see cref="Previous"/> 在首尾停住。</summary>
    [DefaultValue(true)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Loop
    {
        get => _loop;
        set
        {
            _loop = value;
            Invalidate();
        }
    }

    /// <summary>鼠标悬停时是否暂停自动播放，默认 true。</summary>
    [DefaultValue(true)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool PauseOnHover
    {
        get => _pauseOnHover;
        set
        {
            _pauseOnHover = value;
            SyncTimer();
        }
    }

    /// <summary>指示器位置，默认 <see cref="ElCarouselIndicatorPosition.Inside"/>。</summary>
    [DefaultValue(ElCarouselIndicatorPosition.Inside)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ElCarouselIndicatorPosition IndicatorPosition
    {
        get => _indicatorPosition;
        set
        {
            _indicatorPosition = value;
            _indicatorRects.Clear();
            Invalidate();
        }
    }

    /// <summary>左右切换箭头显示策略，默认 <see cref="ElCarouselArrow.Always"/>。</summary>
    [DefaultValue(ElCarouselArrow.Always)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ElCarouselArrow Arrow
    {
        get => _arrow;
        set
        {
            _arrow = value;
            Invalidate();
        }
    }

    /// <summary>指示器切换触发方式，默认 <see cref="ElCarouselTrigger.Hover"/>。</summary>
    [DefaultValue(ElCarouselTrigger.Hover)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ElCarouselTrigger Trigger
    {
        get => _trigger;
        set => _trigger = value;
    }

    /// <summary>轮播类型，默认 <see cref="ElCarouselType.Default"/>；卡片模式下按 <see cref="CardScale"/> 缩放相邻卡片。</summary>
    [DefaultValue(ElCarouselType.Default)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ElCarouselType Type
    {
        get => _type;
        set
        {
            _type = value;
            Invalidate();
        }
    }

    /// <summary>卡片模式下非激活项的缩放比例，默认 0.83；非正数或 NaN 按 0.83 处理。</summary>
    [DefaultValue(0.83d)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double CardScale
    {
        get => _cardScale;
        set
        {
            _cardScale = double.IsNaN(value) || double.IsInfinity(value) || value <= 0d ? 0.83d : value;
            Invalidate();
        }
    }

    /// <summary>是否自动轮播，默认 false。</summary>
    [DefaultValue(false)]
    public bool AutoPlay
    {
        get => _autoPlay;
        set
        {
            _autoPlay = value;
            SyncTimer();
        }
    }

    /// <summary>自动轮播间隔（毫秒），默认 3000；最小 200。</summary>
    [DefaultValue(3000)]
    public int Interval
    {
        get => _interval;
        set
        {
            _interval = Math.Max(200, value);
            if (_timer is not null)
            {
                _timer.Interval = _interval;
            }
        }
    }

    /// <summary>当前条目索引变化时触发。</summary>
    public event EventHandler? IndexChanged;

    /// <summary>切换到下一条；<see cref="Loop"/> 为 true 时循环回到首条，否则停在末条。</summary>
    public void Next()
    {
        if (_items.Count == 0)
        {
            return;
        }

        SelectedIndex = _loop ? (_selectedIndex + 1) % _items.Count : Math.Min(_selectedIndex + 1, _items.Count - 1);
    }

    /// <summary>切换到上一条，语义与 <see cref="Previous"/> 相同。</summary>
    public void Prev() => Previous();

    /// <summary>切换到上一条；<see cref="Loop"/> 为 true 时循环回到末条，否则停在首条。</summary>
    public void Previous()
    {
        if (_items.Count == 0)
        {
            return;
        }

        SelectedIndex = _loop ? (_selectedIndex - 1 + _items.Count) % _items.Count : Math.Max(0, _selectedIndex - 1);
    }

    /// <summary>切换到指定条目索引（自动钳制到有效范围）。</summary>
    /// <param name="index">目标索引。</param>
    public void GoTo(int index)
    {
        if (_items.Count > 0)
        {
            SelectedIndex = ElMath.Clamp(index, 0, _items.Count - 1);
        }
    }

    /// <summary>按索引激活指定条目，等价于 <see cref="GoTo"/>。</summary>
    /// <param name="index">目标索引。</param>
    public void SetActiveItem(int index) => GoTo(index);

    /// <summary>按条目文本激活指定条目；未找到时不做任何变更。</summary>
    /// <param name="name">条目文本，需与 <see cref="Items"/> 中的项完全一致。</param>
    public void SetActiveItem(string? name)
    {
        if (name is null)
        {
            return;
        }

        for (var i = 0; i < _items.Count; i++)
        {
            if (string.Equals(_items[i], name, StringComparison.Ordinal))
            {
                GoTo(i);
                return;
            }
        }
    }

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (!_initialApplied)
        {
            _initialApplied = true;
            if (_initialIndex > 0 && _selectedIndex == 0 && _items.Count > 0)
            {
                GoTo(_initialIndex);
            }
        }

        SyncTimer();
    }

    /// <inheritdoc />
    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        SyncTimer();
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        SyncTimer();
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!Enabled || _trigger != ElCarouselTrigger.Hover || _indicatorPosition == ElCarouselIndicatorPosition.None)
        {
            return;
        }

        for (var i = 0; i < _indicatorRects.Count; i++)
        {
            if (_indicatorRects[i].Contains(e.Location))
            {
                GoTo(i);
                return;
            }
        }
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
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!Enabled || e.Button != MouseButtons.Left)
        {
            return;
        }

        if (_trigger == ElCarouselTrigger.Click)
        {
            for (var i = 0; i < _indicatorRects.Count; i++)
            {
                if (_indicatorRects[i].Contains(e.Location))
                {
                    GoTo(i);
                    return;
                }
            }
        }

        if (_prevRect.Contains(e.Location))
        {
            Previous();
        }
        else if (_nextRect.Contains(e.Location))
        {
            Next();
        }
    }

    /// <inheritdoc />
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
    }

    /// <inheritdoc />
    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Left or Keys.Right || base.IsInputKey(keyData);

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
        ElPainter.FillRounded(g, bounds, radius, theme.Color("FillLight"));
        ElPainter.DrawRounded(g, bounds, radius, theme.Color("Border"), 1f);
        _indicatorRects.Clear();
        _prevRect = RectangleF.Empty;
        _nextRect = RectangleF.Empty;

        var outside = _indicatorPosition == ElCarouselIndicatorPosition.Outside;
        var dotSize = ScaleDip(8);
        var dotGap = ScaleDip(6);
        var indicatorBand = outside && _indicatorPosition != ElCarouselIndicatorPosition.None ? dotSize + ScaleDip(14) : 0f;
        var contentBounds = new RectangleF(bounds.X, bounds.Y, bounds.Width, Math.Max(1f, bounds.Height - indicatorBand));

        if (_items.Count == 0)
        {
            using var emptyFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
            ElPainter.DrawText(g, ElWinLocale.Current.NoContentText, Rectangle.Round(contentBounds), emptyFont, theme.Color("TextPlaceholder"), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            return;
        }

        if (_selectedIndex >= _items.Count)
        {
            _selectedIndex = 0;
        }

        if (_type == ElCarouselType.Card)
        {
            RenderCards(g, theme, contentBounds, radius);
        }
        else
        {
            using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeLarge), FontStyle.Bold, DpiScale);
            ElPainter.DrawText(
                g,
                _items[_selectedIndex],
                Rectangle.Round(contentBounds),
                font,
                theme.Color("TextPrimary"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }

        var showArrows = _arrow != ElCarouselArrow.Never && _items.Count > 1 && (_arrow == ElCarouselArrow.Always || IsHover);
        if (showArrows)
        {
            var buttonSize = ScaleDip(28);
            var margin = ScaleDip(8);
            var arrowY = contentBounds.Top + (contentBounds.Height - buttonSize) / 2f;
            _prevRect = new RectangleF(contentBounds.Left + margin, arrowY, buttonSize, buttonSize);
            _nextRect = new RectangleF(contentBounds.Right - margin - buttonSize, arrowY, buttonSize, buttonSize);
            using var arrowFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Bold, DpiScale);
            ElPainter.FillRounded(g, _prevRect, buttonSize / 2f, theme.Color("BgBase"));
            ElPainter.FillRounded(g, _nextRect, buttonSize / 2f, theme.Color("BgBase"));
            ElPainter.DrawText(g, "‹", Rectangle.Round(_prevRect), arrowFont, theme.Color("TextRegular"), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            ElPainter.DrawText(g, "›", Rectangle.Round(_nextRect), arrowFont, theme.Color("TextRegular"), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }

        if (_indicatorPosition == ElCarouselIndicatorPosition.None)
        {
            return;
        }

        var total = _items.Count * dotSize + Math.Max(0, _items.Count - 1) * dotGap;
        var startX = bounds.Width > total ? (bounds.Width - total) / 2f : 0f;
        var y = outside ? contentBounds.Bottom + ScaleDip(5) : bounds.Height - dotSize - ScaleDip(10);
        for (var i = 0; i < _items.Count; i++)
        {
            var rect = new RectangleF(startX + i * (dotSize + dotGap), y, dotSize, dotSize);
            _indicatorRects.Add(rect);
            ElPainter.FillRounded(g, rect, dotSize / 2f, i == _selectedIndex ? theme.Color("Primary") : theme.Color("BorderLight"));
        }
    }

    private void RenderCards(Graphics g, ElWinTheme theme, RectangleF contentBounds, float radius)
    {
        var scale = double.IsNaN(_cardScale) || double.IsInfinity(_cardScale) || _cardScale <= 0d ? 0.83d : _cardScale;
        var padding = ScaleDip(12);
        var cardWidth = Math.Max(1f, contentBounds.Width * 0.68f);
        var cardHeight = Math.Max(1f, contentBounds.Height - padding * 2f);

        var prev = _selectedIndex - 1;
        if (prev < 0)
        {
            prev = _loop ? _items.Count - 1 : -1;
        }

        var next = _selectedIndex + 1;
        if (next >= _items.Count)
        {
            next = _loop ? 0 : -1;
        }

        if (prev >= 0 && prev != _selectedIndex)
        {
            RenderCard(g, theme, contentBounds, cardWidth, cardHeight, radius, prev, -1, scale, false);
        }

        if (next >= 0 && next != _selectedIndex && next != prev)
        {
            RenderCard(g, theme, contentBounds, cardWidth, cardHeight, radius, next, 1, scale, false);
        }

        RenderCard(g, theme, contentBounds, cardWidth, cardHeight, radius, _selectedIndex, 0, 1d, true);
    }

    private void RenderCard(
        Graphics g,
        ElWinTheme theme,
        RectangleF contentBounds,
        float baseWidth,
        float baseHeight,
        float radius,
        int index,
        int direction,
        double scale,
        bool active)
    {
        var w = baseWidth * (float)scale;
        var h = baseHeight * (float)scale;
        var x = contentBounds.Left + (contentBounds.Width - w) / 2f + direction * contentBounds.Width * 0.42f;
        var y = contentBounds.Top + (contentBounds.Height - h) / 2f;
        var rect = new RectangleF(x, y, w, h);
        var fill = active ? theme.Color("BgBase") : ElPainter.WithAlpha(theme.Color("FillLight"), 200);
        ElPainter.FillRounded(g, rect, radius * (float)scale, fill);
        ElPainter.DrawRounded(
            g,
            rect,
            radius * (float)scale,
            active ? theme.Color("Primary") : theme.Color("BorderLight"),
            1f);
        using var font = theme.CreateFont(
            (float)theme.Scalar(active ? ElTokenKeys.FontSizeLarge : ElTokenKeys.FontSizeBase),
            active ? FontStyle.Bold : FontStyle.Regular,
            DpiScale);
        ElPainter.DrawText(
            g,
            _items[index],
            Rectangle.Round(rect),
            font,
            active ? theme.Color("TextPrimary") : theme.Color("TextRegular"),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
    }

    private void SyncTimer()
    {
        if (_autoPlay && IsHandleCreated && !IsDisposed && _items.Count > 1 && (!_pauseOnHover || !IsHover))
        {
            if (_timer is null)
            {
                _timer = new System.Windows.Forms.Timer { Interval = _interval };
                _timer.Tick += (_, _) => Next();
            }

            _timer.Start();
        }
        else
        {
            _timer?.Stop();
        }
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer?.Stop();
            _timer?.Dispose();
            _timer = null;
        }

        base.Dispose(disposing);
    }
}
