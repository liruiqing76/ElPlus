using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// 折叠面板容器，对应 Element Plus 的 <c>el-collapse</c>。
/// 子项为 <see cref="ElCollapseItem"/>，支持经典多开与手风琴模式（<see cref="Accordion"/>）。
/// </summary>
public class ElCollapse : Panel
{
    private bool _accordion;
    private bool _layingOut;
    private bool _syncing;
    private ElCollapseIconPosition _expandIconPosition = ElCollapseIconPosition.Right;

    /// <summary>初始化折叠面板容器。</summary>
    public ElCollapse()
    {
        DoubleBuffered = true;
        BackColor = ElWinThemeManager.Current.Color("BgBase");
        ElWinThemeManager.ThemeChanged += OnGlobalThemeChanged;
    }

    /// <summary>是否手风琴模式（同时只展开一项），默认 false。</summary>
    [DefaultValue(false)]
    public bool Accordion
    {
        get => _accordion;
        set
        {
            _accordion = value;
            if (value)
            {
                var expanded = GetItems().Where(i => i.IsExpanded).ToList();
                for (var i = 0; i < expanded.Count - 1; i++)
                {
                    expanded[i].SetExpandedSilently(false);
                }
            }

            PerformLayout();
        }
    }

    /// <summary>展开项变化时触发。</summary>
    public event EventHandler<ElCollapseExpandedEventArgs>? ExpandedChanged;

    /// <summary>
    /// 展开图标的位置，默认 <see cref="ElCollapseIconPosition.Right"/>。
    /// 对应 Element Plus 的 <c>expand-icon-position</c>。
    /// </summary>
    [DefaultValue(ElCollapseIconPosition.Right)]
    public ElCollapseIconPosition ExpandIconPosition
    {
        get => _expandIconPosition;
        set
        {
            if (_expandIconPosition == value)
            {
                return;
            }

            _expandIconPosition = value;
            foreach (var item in GetItems())
            {
                item.Invalidate();
            }

            Invalidate(true);
        }
    }

    /// <summary>
    /// 折叠 / 展开前的拦截委托，返回 false 取消本次切换；默认 null（不拦截）。
    /// 对应 Element Plus 的 <c>before-collapse</c>，语义与 WPF <c>ElCollapse.BeforeCollapse</c> 一致。
    /// </summary>
    [DefaultValue(null)]
    [Browsable(false)]
    public Func<ElCollapseItem, bool>? BeforeCollapse { get; set; }

    /// <summary>当前已展开项的 <see cref="ElCollapseItem.ItemName"/> 列表。</summary>
    [Browsable(false)]
    public IReadOnlyList<string> ExpandedNames =>
        GetItems().Where(i => i.IsExpanded).Select(i => i.ItemName).ToList();

    /// <summary>当前折叠项列表（按控件顺序）。</summary>
    [Browsable(false)]
    public IReadOnlyList<ElCollapseItem> Items => Controls.OfType<ElCollapseItem>().ToList();

    /// <summary>展开指定名称的面板。</summary>
    /// <param name="name">折叠项的 <see cref="ElCollapseItem.ItemName"/>。</param>
    public void Expand(string name) => SetExpanded(name, true);

    /// <summary>收起指定名称的面板。</summary>
    /// <param name="name">折叠项的 <see cref="ElCollapseItem.ItemName"/>。</param>
    public void Collapse(string name) => SetExpanded(name, false);

    /// <summary>切换指定名称面板的展开状态。</summary>
    /// <param name="name">折叠项的 <see cref="ElCollapseItem.ItemName"/>。</param>
    public void Toggle(string name)
    {
        var item = GetItems().FirstOrDefault(i => string.Equals(i.ItemName, name, StringComparison.Ordinal));
        if (item is not null && !item.Disabled)
        {
            item.Toggle();
        }
    }

    /// <summary>切换指定折叠项的展开状态，对齐 WPF ElCollapse.ToggleItem：禁用项忽略。</summary>
    /// <param name="item">目标折叠项。</param>
    /// <exception cref="ArgumentNullException">item 为 null。</exception>
    public void ToggleItem(ElCollapseItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.Disabled)
        {
            return;
        }

        item.Toggle();
    }

    /// <summary>收起全部面板。</summary>
    public void CollapseAll()
    {
        _syncing = true;
        try
        {
            foreach (var item in GetItems().Where(i => i.IsExpanded).ToList())
            {
                item.SetExpandedSilently(false);
            }
        }
        finally
        {
            _syncing = false;
        }

        PerformLayout();
        Invalidate(true);
    }

    internal void NotifyItemExpanded(ElCollapseItem item)
    {
        if (_syncing)
        {
            return;
        }

        if (Accordion && item.IsExpanded)
        {
            _syncing = true;
            try
            {
                foreach (var other in GetItems())
                {
                    if (!ReferenceEquals(other, item) && other.IsExpanded)
                    {
                        other.SetExpandedSilently(false);
                    }
                }
            }
            finally
            {
                _syncing = false;
            }

            PerformLayout();
            Invalidate(true);
        }

        ExpandedChanged?.Invoke(this, new ElCollapseExpandedEventArgs(item));
    }

    /// <inheritdoc />
    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        PerformLayout();
    }

    /// <inheritdoc />
    protected override void OnControlRemoved(ControlEventArgs e)
    {
        base.OnControlRemoved(e);
        PerformLayout();
    }

    /// <inheritdoc />
    protected override void OnLayout(LayoutEventArgs levent)
    {
        if (_layingOut)
        {
            return;
        }

        base.OnLayout(levent);
        _layingOut = true;
        try
        {
            var y = Padding.Top;
            var width = Math.Max(0, ClientSize.Width - Padding.Horizontal);
            foreach (var item in GetItems())
            {
                item.SetBounds(Padding.Left, y, width, item.DesiredHeight);
                y += item.Height;
            }
        }
        finally
        {
            _layingOut = false;
        }
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ElWinThemeManager.ThemeChanged -= OnGlobalThemeChanged;
        }

        base.Dispose(disposing);
    }

    private List<ElCollapseItem> GetItems() => Controls.OfType<ElCollapseItem>().ToList();

    private void SetExpanded(string name, bool expanded)
    {
        var item = GetItems().FirstOrDefault(i => string.Equals(i.ItemName, name, StringComparison.Ordinal));
        if (item is null)
        {
            return;
        }

        // before-collapse 拦截：返回 false 时本次切换不生效。
        if (item.IsExpanded != expanded && BeforeCollapse is { } before && !before(item))
        {
            return;
        }

        if (expanded)
        {
            item.SetExpanded(true);
        }
        else
        {
            item.SetExpanded(false);
        }
    }

    private void OnGlobalThemeChanged(object? sender, EventArgs e)
    {
        BackColor = ElWinManagerThemeColor(this);
        Invalidate(true);
    }

    private static Color ElWinManagerThemeColor(Control control) =>
        ElWinThemeManager.ResolveFor(control).Color("BgBase");
}

/// <summary>
/// 折叠面板单项，对应 Element Plus 的 <c>el-collapse-item</c>。
/// 标题栏点击展开 / 收起，内容控件添加到 <see cref="Content"/> 面板。
/// </summary>
public class ElCollapseItem : Panel
{
    private readonly Panel _contentPanel;
    private string _itemName = string.Empty;
    private string _header = string.Empty;
    private bool _expanded;
    private bool _disabled;
    private bool _notifying;

    /// <summary>初始化折叠项。</summary>
    public ElCollapseItem()
    {
        DoubleBuffered = true;
        BackColor = Color.Transparent;
        TabStop = false;
        _contentPanel = new Panel
        {
            BackColor = Color.Transparent,
            Visible = false,
        };
        _contentPanel.ControlAdded += (_, _) => HandleContentChanged();
        _contentPanel.ControlRemoved += (_, _) => HandleContentChanged();
        Controls.Add(_contentPanel);
    }

    /// <summary>折叠项名称（用于 <see cref="ElCollapse.Expand"/> 等按名称定位），默认空字符串。</summary>
    [DefaultValue("")]
    public string ItemName
    {
        get => _itemName;
        set
        {
            _itemName = value ?? string.Empty;
        }
    }

    /// <summary>标题栏文本，默认空字符串。</summary>
    [DefaultValue("")]
    public string Header
    {
        get => _header;
        set
        {
            _header = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>是否展开，默认 false。</summary>
    [DefaultValue(false)]
    public bool IsExpanded
    {
        get => _expanded;
        set
        {
            if (_expanded == value)
            {
                return;
            }

            _expanded = value;
            _contentPanel.Visible = value;
            ApplyHeight();
            Invalidate();
            NotifyParent();
            if (!_notifying)
            {
                _notifying = true;
                try
                {
                    ExpandedChanged?.Invoke(this, EventArgs.Empty);
                }
                finally
                {
                    _notifying = false;
                }
            }
        }
    }

    /// <summary>是否禁用点击切换，默认 false。</summary>
    [DefaultValue(false)]
    public bool Disabled
    {
        get => _disabled;
        set
        {
            _disabled = value;
            Invalidate();
        }
    }

    /// <summary>展开后内容区高度（DIP）；小于等于 0 时按内容子控件自动测量，默认 0。</summary>
    [DefaultValue(0)]
    public int ContentHeight
    {
        get => _contentHeight;
        set
        {
            _contentHeight = Math.Max(0, value);
            ApplyHeight();
            Invalidate();
        }
    }

    private int _contentHeight;

    /// <summary>内容区面板；业务控件添加到 <c>item.Content.Controls</c>。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Panel Content => _contentPanel;

    /// <summary>展开状态变化时触发。</summary>
    public event EventHandler? ExpandedChanged;

    /// <summary>当前期望高度（像素）：收起为标题高度，展开为标题高度 + 内容高度。</summary>
    [Browsable(false)]
    public int DesiredHeight
    {
        get
        {
            var headerHeight = HeaderHeight;
            if (!_expanded)
            {
                return headerHeight;
            }

            return headerHeight + ComputeContentHeight();
        }
    }

    /// <summary>切换展开 / 收起状态。</summary>
    public void Toggle()
    {
        if (!Disabled)
        {
            // 套用父容器的 before-collapse 拦截：返回 false 时本次切换不生效。
            if (FindOwner() is { BeforeCollapse: { } before } && !before(this))
            {
                return;
            }

            IsExpanded = !IsExpanded;
        }
    }

    /// <summary>向上查找所属的 <see cref="ElCollapse"/> 容器。</summary>
    private ElCollapse? FindOwner()
    {
        for (var current = Parent; current is not null; current = current.Parent)
        {
            if (current is ElCollapse collapse)
            {
                return collapse;
            }
        }

        return null;
    }

    /// <summary>不触发事件的设置展开状态（供父容器手风琴模式使用）。</summary>
    internal void SetExpandedSilently(bool expanded)
    {
        if (_expanded == expanded)
        {
            return;
        }

        _expanded = expanded;
        _contentPanel.Visible = expanded;
        ApplyHeight();
        Invalidate();
    }

    /// <summary>设置展开状态并通知父容器。</summary>
    internal void SetExpanded(bool expanded)
    {
        if (_expanded == expanded)
        {
            return;
        }

        IsExpanded = expanded;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyHeight();
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        var headerHeight = HeaderHeight;
        if (_contentPanel.Visible)
        {
            var padX = ScaleDip(12);
            var padBottom = ScaleDip(12);
            _contentPanel.SetBounds(padX, headerHeight, Math.Max(0, ClientSize.Width - padX * 2), Math.Max(0, ClientSize.Height - headerHeight - padBottom));
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Cursor = !Disabled && e.Y < HeaderHeight ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Left && e.Y < HeaderHeight)
        {
            Toggle();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var theme = ElWinThemeManager.ResolveFor(this);
        var scale = DeviceDpi <= 0 ? 1f : DeviceDpi / 96f;
        using (var background = new SolidBrush(theme.Color("BgBase")))
        {
            g.FillRectangle(background, ClientRectangle);
        }

        var headerHeight = HeaderHeight;
        var padX = ScaleDip(12);
        var arrowSize = (int)Math.Round(12 * scale);

        // ExpandIconPosition = Left 时箭头在左、标题紧随其后；Right（默认）时箭头在右。
        var iconOnLeft = FindOwner()?.ExpandIconPosition == ElCollapseIconPosition.Left;
        var arrowRect = iconOnLeft
            ? new Rectangle(padX, (headerHeight - arrowSize) / 2, arrowSize, arrowSize)
            : new Rectangle(Width - padX - arrowSize, (headerHeight - arrowSize) / 2, arrowSize, arrowSize);
        var textLeft = iconOnLeft ? arrowRect.Right + ScaleDip(8) : padX;
        var textRight = iconOnLeft ? Width - padX : arrowRect.X - ScaleDip(8);
        using (var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Bold, scale))
        {
            ElPainter.DrawText(
                g,
                Header,
                new Rectangle(textLeft, 0, Math.Max(0, textRight - textLeft), headerHeight),
                font,
                Disabled ? theme.Color("DisabledText") : theme.Color("TextPrimary"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }

        var arrowColor = Disabled ? theme.Color("DisabledText") : theme.Color("TextSecondary");
        using (var arrowPen = new Pen(arrowColor, Math.Max(1.5f, 1.6f * scale))
        {
            StartCap = System.Drawing.Drawing2D.LineCap.Round,
            EndCap = System.Drawing.Drawing2D.LineCap.Round,
            LineJoin = System.Drawing.Drawing2D.LineJoin.Round,
        })
        {
            var cx = arrowRect.X + arrowRect.Width / 2f;
            var cy = arrowRect.Y + arrowRect.Height / 2f;
            var hw = arrowRect.Width * 0.32f;
            var hh = arrowRect.Height * 0.32f;
            PointF[] points = _expanded
                ? new[] { new PointF(cx - hw, cy - hh * 0.5f), new PointF(cx, cy + hh * 0.6f), new PointF(cx + hw, cy - hh * 0.5f) }
                : new[] { new PointF(cx - hw * 0.5f, cy - hh), new PointF(cx + hw * 0.6f, cy), new PointF(cx - hw * 0.5f, cy + hh) };
            g.DrawLines(arrowPen, points);
        }

        using var pen = new Pen(theme.Color("BorderLight"), 1f);
        g.DrawLine(pen, 0, headerHeight - 1, Width, headerHeight - 1);
        g.DrawLine(pen, 0, Height - 1, Width, Height - 1);
    }

    private int HeaderHeight => ScaleDip(44);

    private int ComputeContentHeight()
    {
        if (_contentHeight > 0)
        {
            return ScaleDip(_contentHeight);
        }

        var bottom = 0;
        foreach (Control child in _contentPanel.Controls)
        {
            if (child.Visible)
            {
                bottom = Math.Max(bottom, child.Bottom);
            }
        }

        return bottom + ScaleDip(12);
    }

    private void ApplyHeight()
    {
        var desired = DesiredHeight;
        if (Parent is ElCollapse collapse)
        {
            collapse.PerformLayout();
            collapse.Invalidate(true);
        }
        else if (Height != desired)
        {
            Height = desired;
        }

        PerformLayout();
    }

    private void HandleContentChanged()
    {
        if (!_expanded)
        {
            return;
        }

        var desired = DesiredHeight;
        if (Parent is ElCollapse collapse)
        {
            collapse.PerformLayout();
        }
        else if (Height != desired)
        {
            Height = desired;
        }
    }

    private void NotifyParent()
    {
        for (var current = Parent; current is not null; current = current.Parent)
        {
            if (current is ElCollapse collapse)
            {
                collapse.NotifyItemExpanded(this);
                return;
            }
        }
    }

    private int ScaleDip(float dip) => Math.Max(1, (int)Math.Round(dip * (DeviceDpi <= 0 ? 1f : DeviceDpi / 96f)));
}
