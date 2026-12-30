using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 版 AI 快捷建议指令：可选标题与自动换行排列的 chip 列表。
/// <para>
/// 鼠标点击 chip 或聚焦后按左右方向键选择、Enter / 空格激活时触发 <see cref="ItemClicked"/>；
/// 标题为空自动折叠；集合变化、宽度变化与主题切换自动重算高度与重绘。
/// </para>
/// </summary>
public class ElSuggestionChips : ElControlBase
{
    private const float HeaderGapDip = 8f;
    private const float ChipHeightDip = 28f;
    private const float ChipPaddingXDip = 12f;
    private const float ChipGapXDip = 6f;
    private const float ChipGapYDip = 6f;
    private const float BorderWidthDip = 1f;

    private readonly ObservableCollection<ElSuggestionItem> _items = new();
    private string _header = string.Empty;
    private bool _headerSet;
    private int _hoverIndex = -1;
    private int _pressedIndex = -1;
    private int _selectedIndex = -1;
    private bool _updatingHeight;

    /// <summary>初始化快捷建议指令控件。</summary>
    public ElSuggestionChips()
    {
        AccessibleRole = AccessibleRole.List;
        TabStop = true;
        Size = new Size(460, 60);
        _items.CollectionChanged += OnItemsChanged;
        UpdatePreferredHeight();
    }

    /// <summary>标题文案，默认取 <see cref="ElWinLocale"/> 文案（中文为“试试这样问”）；null 或空表示不展示标题。</summary>
    [DefaultValue("")]
    public string Header
    {
        get => _headerSet ? _header : ElWinLocale.Current.Get("el.ai.chips.header");
        set
        {
            var next = value ?? string.Empty;
            if (_headerSet && _header == next)
            {
                return;
            }

            _header = next;
            _headerSet = true;
            UpdatePreferredHeight();
            Invalidate();
        }
    }

    /// <summary>建议指令集合（按顺序展示，超出宽度自动换行）。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ObservableCollection<ElSuggestionItem> Items => _items;

    /// <summary>点击或键盘激活某条建议指令时触发；事件参数提供被点击的建议。</summary>
    public event EventHandler<ElSuggestionEventArgs>? ItemClicked;

    /// <summary>取指定索引 chip 的点击区域（控件坐标），用于测试与诊断；索引越界时返回空矩形。</summary>
    internal RectangleF GetChipBounds(int index)
    {
        if (index < 0 || index >= _items.Count)
        {
            return RectangleF.Empty;
        }

        var layouts = BuildLayouts(Theme);
        return index < layouts.Count ? layouts[index].ChipRect : RectangleF.Empty;
    }

    /// <inheritdoc />
    protected override bool IsInputKey(Keys keyData) => (keyData & Keys.KeyCode) switch
    {
        Keys.Left or Keys.Right or Keys.Enter or Keys.Space => true,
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
        var index = Enabled ? HitChip(e.Location) : -1;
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
        var index = HitChip(e.Location);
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

        var index = HitChip(e.Location);
        if (index == pressedIndex && index >= 0 && index < _items.Count)
        {
            RaiseItemClicked(_items[index]);
        }

        Invalidate();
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
            case Keys.Left:
                _selectedIndex = _selectedIndex <= 0 ? _items.Count - 1 : _selectedIndex - 1;
                Invalidate();
                e.Handled = true;
                e.SuppressKeyPress = true;
                break;
            case Keys.Right:
                _selectedIndex = _selectedIndex < 0 || _selectedIndex >= _items.Count - 1 ? 0 : _selectedIndex + 1;
                Invalidate();
                e.Handled = true;
                e.SuppressKeyPress = true;
                break;
            case Keys.Enter:
            case Keys.Space:
                if (_selectedIndex >= 0 && _selectedIndex < _items.Count)
                {
                    RaiseItemClicked(_items[_selectedIndex]);
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }

                break;
        }
    }

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var layouts = BuildLayouts(theme);
        var headerFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Bold, DpiScale);
        var chipFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        var y = bounds.Y;

        if (!string.IsNullOrEmpty(Header))
        {
            ElPainter.DrawText(
                g,
                Header,
                new Rectangle((int)Math.Round(bounds.X), (int)Math.Round(y), Math.Max(0, (int)Math.Floor(bounds.Width)), headerFont.Height),
                headerFont,
                Enabled ? theme.Color("TextSecondary") : theme.Color("DisabledText"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            y += headerFont.Height + ScaleF(HeaderGapDip);
        }

        var borderWidth = ScaleF(BorderWidthDip);
        var chipRadius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusRound));
        foreach (var chip in layouts)
        {
            var rect = new RectangleF(chip.ChipRect.X + bounds.X, chip.ChipRect.Y + bounds.Y, chip.ChipRect.Width, chip.ChipRect.Height);
            var hovered = Enabled && chip.Index == _hoverIndex;
            var pressed = Enabled && chip.Index == _pressedIndex;
            var focused = Focused && Enabled && chip.Index == _selectedIndex;
            Color fill;
            Color border;
            Color foreground;
            if (!Enabled)
            {
                fill = theme.Color("DisabledBg");
                border = theme.Color("DisabledBorder");
                foreground = theme.Color("DisabledText");
            }
            else if (pressed)
            {
                fill = theme.Color("PrimaryLight9");
                border = theme.Color("Primary");
                foreground = theme.Color("Primary");
            }
            else if (hovered)
            {
                fill = theme.Color("Fill");
                border = theme.Color("PrimaryLight7");
                foreground = theme.Color("Primary");
            }
            else
            {
                fill = theme.Color("FillLight");
                border = theme.Color("BorderLight");
                foreground = theme.Color("TextRegular");
            }

            ElPainter.FillRounded(g, rect, chipRadius, fill);
            ElPainter.DrawRounded(g, rect, chipRadius, border, borderWidth);
            if (focused)
            {
                ElPainter.DrawFocusRing(g, RectangleF.Inflate(rect, -1f, -1f), Math.Max(0f, chipRadius - 1f), theme.Color("Primary"), ScaleF(1.5f));
            }

            ElPainter.DrawText(
                g,
                chip.Item.Text,
                Rectangle.Round(rect),
                chipFont,
                foreground,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }
    }

    private int HitChip(Point location)
    {
        var layouts = BuildLayouts(Theme);
        for (var i = layouts.Count - 1; i >= 0; i--)
        {
            if (layouts[i].ChipRect.Contains(location))
            {
                return layouts[i].Index;
            }
        }

        return -1;
    }

    private void RaiseItemClicked(ElSuggestionItem item)
    {
        ItemClicked?.Invoke(this, new ElSuggestionEventArgs(item));
    }

    private List<ChipLayout> BuildLayouts(ElWinTheme theme)
    {
        var layouts = new List<ChipLayout>();
        var headerFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Bold, DpiScale);
        var chipFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        var width = Math.Max(1f, Width);
        var chipHeight = ScaleF(ChipHeightDip);
        var chipPadX = ScaleF(ChipPaddingXDip);
        var gapX = ScaleF(ChipGapXDip);
        var gapY = ScaleF(ChipGapYDip);
        var y = string.IsNullOrEmpty(Header) ? 0f : headerFont.Height + ScaleF(HeaderGapDip);
        var x = 0f;

        for (var i = 0; i < _items.Count; i++)
        {
            var item = _items[i];
            var textWidth = Math.Max(1f, TextRenderer.MeasureText(item.Text, chipFont).Width);
            var chipWidth = Math.Min(width, textWidth + chipPadX * 2f);
            if (x > 0f && x + chipWidth > width)
            {
                x = 0f;
                y += chipHeight + gapY;
            }

            var rect = new RectangleF(x, y, chipWidth, chipHeight);
            layouts.Add(new ChipLayout(i, item, rect));
            x += chipWidth + gapX;
        }

        return layouts;
    }

    private void UpdatePreferredHeight()
    {
        if (_updatingHeight || IsDisposed || Width <= 0)
        {
            return;
        }

        var theme = Theme;
        var headerFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Bold, DpiScale);
        var layouts = BuildLayouts(theme);
        float height;
        if (layouts.Count == 0)
        {
            height = string.IsNullOrEmpty(Header) ? 1f : headerFont.Height + ScaleF(HeaderGapDip);
        }
        else
        {
            var last = layouts[layouts.Count - 1].ChipRect;
            height = last.Bottom + ScaleF(ChipGapYDip);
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
        if (_selectedIndex >= _items.Count)
        {
            _selectedIndex = _items.Count - 1;
        }

        _hoverIndex = -1;
        _pressedIndex = -1;
        UpdatePreferredHeight();
        Invalidate();
    }

    private sealed class ChipLayout
    {
        public ChipLayout(int index, ElSuggestionItem item, RectangleF chipRect)
        {
            Index = index;
            Item = item;
            ChipRect = chipRect;
        }

        public int Index { get; }

        public ElSuggestionItem Item { get; }

        public RectangleF ChipRect { get; }
    }
}
