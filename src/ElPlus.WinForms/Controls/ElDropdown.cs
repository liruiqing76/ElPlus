using System.Collections;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace ElPlus.WinForms;

/// <summary>
/// 下拉菜单组件，对应 Element Plus 的 <c>el-dropdown</c>。
/// 点击目标控件打开菜单浮层（经 <see cref="ElWinOverlayManager"/> 管理），
/// 支持禁用项、分割线、点击外部 / Esc 关闭与键盘上下确认。
/// </summary>
public class ElDropdown : Component
{
    private Control? _target;
    private ElOverlayTrigger _trigger = ElOverlayTrigger.Click;
    private OverlayPlacement _placement = OverlayPlacement.BottomStart;
    private bool _disabled;
    private bool _visible;
    private bool _splitButton;
    private bool _hideOnClick = true;
    private double _maxHeight = double.NaN;
    private double _popperOffset = double.NaN;
    private double _showTimeout = 150;
    private double _hideTimeout = 150;
    private ElButtonType _type = ElButtonType.Default;
    private System.Windows.Forms.Timer? _showTimer;
    private System.Windows.Forms.Timer? _hideTimer;
    private DropdownMenuControl? _activeMenu;

    /// <summary>初始化下拉菜单组件。</summary>
    public ElDropdown()
    {
    }

    /// <summary>初始化下拉菜单组件并绑定目标控件。</summary>
    /// <param name="target">触发目标控件。</param>
    public ElDropdown(Control target)
    {
        Target = target;
    }

    /// <summary>菜单项集合。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public List<ElDropdownItem> Items { get; } = new();

    /// <summary>
    /// 菜单项数据源（<see cref="IEnumerable"/>），默认 null。
    /// 赋值时按顺序把可转换为 <see cref="ElDropdownItem"/> 的元素同步进 <see cref="Items"/>，
    /// 无法转换的元素被忽略；赋 null 表示不改变现有 <see cref="Items"/>。
    /// 对齐 Element Plus <c>el-dropdown</c> 的数据驱动用法。
    /// </summary>
    [DefaultValue(null)]
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IEnumerable? ItemsSource
    {
        get => _itemsSource;
        set
        {
            if (ReferenceEquals(_itemsSource, value))
            {
                return;
            }

            _itemsSource = value;
            SyncItemsFromSource();
        }
    }

    private IEnumerable? _itemsSource;

    /// <summary>触发目标控件；传 null 解除绑定。</summary>
    [DefaultValue(null)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Control? Target
    {
        get => _target;
        set
        {
            if (ReferenceEquals(_target, value))
            {
                return;
            }

            UnwireTarget();
            if (_visible)
            {
                Hide();
            }

            _target = value;
            WireTarget();
        }
    }

    /// <summary>触发方式，默认 <see cref="ElOverlayTrigger.Click"/>。</summary>
    [DefaultValue(ElOverlayTrigger.Click)]
    public ElOverlayTrigger Trigger
    {
        get => _trigger;
        set
        {
            _trigger = value;
            if (_target is not null)
            {
                UnwireTarget();
                WireTarget();
            }
        }
    }

    /// <summary>首选方位，默认 <see cref="OverlayPlacement.BottomStart"/>。</summary>
    [DefaultValue(OverlayPlacement.BottomStart)]
    public OverlayPlacement Placement
    {
        get => _placement;
        set => _placement = value;
    }

    /// <summary>
    /// 浮层与目标控件的间距（DIP），默认 <see cref="double.NaN"/>（回落到 6）。
    /// 对齐 Element Plus <c>popper-offset</c>；负值同样回落到 6。
    /// </summary>
    [DefaultValue(double.NaN)]
    public double PopperOffset
    {
        get => _popperOffset;
        set => _popperOffset = value;
    }

    /// <summary>
    /// 菜单浮层最大高度（DIP），默认 <see cref="double.NaN"/>（回落到 280）；
    /// 超出时菜单内部垂直滚动。对齐 Element Plus <c>max-height</c>。
    /// </summary>
    [DefaultValue(double.NaN)]
    public double MaxHeight
    {
        get => _maxHeight;
        set
        {
            _maxHeight = value;
            if (_activeMenu is not null)
            {
                _activeMenu.MaxHeight = ResolveMaxHeight();
            }
        }
    }

    /// <summary>悬停展开延迟（毫秒），默认 150。仅 <see cref="ElOverlayTrigger.Hover"/> 生效。</summary>
    [DefaultValue(150d)]
    public double ShowTimeout
    {
        get => _showTimeout;
        set => _showTimeout = value < 0 ? 0 : value;
    }

    /// <summary>悬停收起延迟（毫秒），默认 150。仅 <see cref="ElOverlayTrigger.Hover"/> 生效。</summary>
    [DefaultValue(150d)]
    public double HideTimeout
    {
        get => _hideTimeout;
        set => _hideTimeout = value < 0 ? 0 : value;
    }

    /// <summary>
    /// 点击菜单项后是否自动收起，默认 true。为 false 时菜单保持展开，直到再次点击目标或按 Esc。
    /// 对齐 Element Plus <c>hide-on-click</c>。
    /// </summary>
    [DefaultValue(true)]
    public bool HideOnClick
    {
        get => _hideOnClick;
        set => _hideOnClick = value;
    }

    /// <summary>
    /// 拆分按钮的按钮类型，默认 <see cref="ElButtonType.Default"/>。对齐 Element Plus <c>type</c>；
    /// 当 <see cref="Target"/> 为 <see cref="ElButton"/> 时同步其 <see cref="ElButton.Type"/>，
    /// 其余控件仅保存该语义（由宿主自绘）。
    /// </summary>
    [DefaultValue(ElButtonType.Default)]
    public ElButtonType Type
    {
        get => _type;
        set
        {
            if (_type == value)
            {
                return;
            }

            _type = value;
            if (_target is ElButton button)
            {
                button.Type = value;
            }
        }
    }

    /// <summary>是否禁用，默认 false。</summary>
    [DefaultValue(false)]
    public bool Disabled
    {
        get => _disabled;
        set
        {
            _disabled = value;
            if (value && _visible)
            {
                Hide();
            }
        }
    }

    /// <summary>当前菜单是否处于展开状态。</summary>
    [Browsable(false)]
    public bool Visible => _visible;

    /// <summary>
    /// 菜单是否展开，默认 false。语义与 <see cref="Visible"/> 相同，对齐 Element Plus / WPF 的 <c>IsOpen</c>；
    /// 读取等价于 <see cref="Visible"/>，写入等价于调用 <see cref="Show"/> / <see cref="Hide"/>。
    /// </summary>
    [DefaultValue(false)]
    [Browsable(false)]
    public bool IsOpen
    {
        get => _visible;
        set
        {
            if (value)
            {
                Show();
            }
            else
            {
                Hide();
            }
        }
    }

    /// <summary>菜单项被点击（或键盘确认）时触发。</summary>
    public event EventHandler<ElDropdownCommandEventArgs>? Command;

    /// <summary>是否把触发区拆成「主按钮 + 展开按钮」，默认 false（对齐 WPF ElDropdown.SplitButton）。</summary>
    [DefaultValue(false)]
    public bool SplitButton
    {
        get => _splitButton;
        set
        {
            _splitButton = value;
            if (value && _visible)
            {
                Hide();
            }
        }
    }

    /// <summary>
    /// <see cref="SplitButton"/> 模式下点击主按钮区域时触发（同时收起菜单），
    /// 对齐 WPF ElDropdown.MainButtonClick；非拆分模式下左键点击仍走 <see cref="Toggle"/>。
    /// </summary>
    public event EventHandler? MainButtonClick;

    /// <summary>菜单展开时触发。</summary>
    public event EventHandler? Opened;

    /// <summary>菜单关闭时触发。</summary>
    public event EventHandler? Closed;

    /// <summary>展开菜单。</summary>
    public void Show()
    {
        CancelTimers();
        if (_disabled || _visible || _target is null)
        {
            return;
        }

        SyncItemsFromSource();
        if (Items.Count == 0)
        {
            return;
        }

        if (!_target.IsHandleCreated || _target.FindForm() is null)
        {
            return;
        }

        var theme = ElWinThemeManager.ResolveFor(_target);
        var menu = new DropdownMenuControl(Items, theme, _target.DeviceDpi <= 0 ? 1f : _target.DeviceDpi / 96f)
        {
            MaxHeight = ResolveMaxHeight(),
        };
        menu.ItemCommitted += OnMenuItemCommitted;
        _activeMenu = menu;
        _visible = true;
        var preferred = menu.PreferredSize;
        ElWinOverlayManager.ShowDropdown(_target, menu, preferred.Width, HandleHostClosed);
        RepositionHost(menu);
        Opened?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>关闭菜单。</summary>
    public void Hide()
    {
        CancelTimers();
        if (!_visible)
        {
            return;
        }

        ElWinOverlayManager.HideDropdown();
    }

    /// <summary>切换菜单展开状态。</summary>
    public void Toggle()
    {
        if (_visible)
        {
            Hide();
        }
        else
        {
            Show();
        }
    }

    /// <summary>释放组件并解除目标事件订阅。</summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            UnwireTarget();
            CancelTimers();
            _showTimer?.Dispose();
            _showTimer = null;
            _hideTimer?.Dispose();
            _hideTimer = null;
            if (_visible)
            {
                Hide();
            }
        }

        base.Dispose(disposing);
    }

    private double ResolveMaxHeight()
    {
        var value = _maxHeight;
        return double.IsNaN(value) || value <= 0 ? 280 : value;
    }

    private double ResolveOffset()
    {
        var value = _popperOffset;
        return double.IsNaN(value) || value < 0 ? 6 : value;
    }

    private void RepositionHost(DropdownMenuControl menu)
    {
        // ElWinOverlayManager.ShowDropdown 固定按 BottomStart + 8px 间距定位，
        // 这里按本组件的 Placement / PopperOffset 重算位置（含屏幕边缘翻转），不改共享浮层管理器。
        var form = ElWinOverlayManager.ActiveDropdown;
        if (form is null || _target is null || form.IsDisposed)
        {
            return;
        }

        var basePoint = ElWinOverlayManager.ComputePosition(_target, form.Size, _placement);
        var scale = _target.DeviceDpi <= 0 ? 1f : _target.DeviceDpi / 96f;
        var delta = (int)Math.Round((ResolveOffset() - 8) * scale);
        var x = basePoint.X;
        var y = basePoint.Y;
        if (delta != 0)
        {
            if (_placement is OverlayPlacement.Top or OverlayPlacement.TopStart or OverlayPlacement.TopEnd)
            {
                y -= delta;
            }
            else if (_placement is OverlayPlacement.Bottom or OverlayPlacement.BottomStart or OverlayPlacement.BottomEnd)
            {
                y += delta;
            }
            else if (_placement is OverlayPlacement.Left or OverlayPlacement.LeftStart or OverlayPlacement.LeftEnd)
            {
                x -= delta;
            }
            else
            {
                x += delta;
            }
        }

        var screen = Screen.FromControl(_target).WorkingArea;
        x = ElMath.Clamp(x, screen.Left, Math.Max(screen.Left, screen.Right - form.Width));
        y = ElMath.Clamp(y, screen.Top, Math.Max(screen.Top, screen.Bottom - form.Height));
        form.Location = new Point(x, y);
        menu.Invalidate();
    }

    private void HandleHostClosed()
    {
        if (_activeMenu is not null)
        {
            _activeMenu.ItemCommitted -= OnMenuItemCommitted;
            _activeMenu = null;
        }

        if (!_visible)
        {
            return;
        }

        _visible = false;
        Closed?.Invoke(this, EventArgs.Empty);
    }

    private void OnMenuItemCommitted(ElDropdownItem item)
    {
        Command?.Invoke(this, new ElDropdownCommandEventArgs(item));
        if (_hideOnClick)
        {
            ElWinOverlayManager.HideDropdown();
        }

        if (_target is not null && !_target.IsDisposed)
        {
            _target.Focus();
        }
    }

    private void SyncItemsFromSource()
    {
        if (_itemsSource is null)
        {
            return;
        }

        Items.Clear();
        foreach (var entry in _itemsSource)
        {
            if (entry is ElDropdownItem item)
            {
                Items.Add(item);
            }
        }
    }

    private void CancelTimers()
    {
        _showTimer?.Stop();
        _hideTimer?.Stop();
    }

    private void WireTarget()
    {
        if (_target is null)
        {
            return;
        }

        _target.MouseUp += OnTargetMouseUp;
        _target.MouseUp += OnTargetContextMouseUp;
        _target.MouseEnter += OnTargetMouseEnter;
        _target.MouseLeave += OnTargetMouseLeave;
        _target.KeyDown += OnTargetKeyDown;
    }

    private void UnwireTarget()
    {
        if (_target is null)
        {
            return;
        }

        _target.MouseUp -= OnTargetMouseUp;
        _target.MouseUp -= OnTargetContextMouseUp;
        _target.MouseEnter -= OnTargetMouseEnter;
        _target.MouseLeave -= OnTargetMouseLeave;
        _target.KeyDown -= OnTargetKeyDown;
    }

    private void OnTargetMouseUp(object? sender, MouseEventArgs e)
    {
        if (_trigger != ElOverlayTrigger.Click || e.Button != MouseButtons.Left || _disabled)
        {
            return;
        }

        if (_splitButton && _target is not null)
        {
            // 拆分模式：左半为「主按钮」，右半为展开按钮，对应 Element Plus 的 split-button。
            var mainWidth = _target.ClientSize.Width / 2;
            if (e.X <= mainWidth)
            {
                if (_visible)
                {
                    Hide();
                }

                MainButtonClick?.Invoke(this, EventArgs.Empty);
                return;
            }
        }

        Toggle();
    }

    private void OnTargetContextMouseUp(object? sender, MouseEventArgs e)
    {
        if (_trigger == ElOverlayTrigger.ContextMenu && e.Button == MouseButtons.Right && !_disabled)
        {
            Toggle();
        }
    }

    private void OnTargetMouseEnter(object? sender, EventArgs e)
    {
        if (_trigger != ElOverlayTrigger.Hover || _disabled)
        {
            return;
        }

        CancelTimers();
        var delay = (int)Math.Round(_showTimeout);
        if (delay <= 0)
        {
            Show();
            return;
        }

        _showTimer ??= new System.Windows.Forms.Timer();
        _showTimer.Interval = delay;
        _showTimer.Tick -= OnShowTimerTick;
        _showTimer.Tick += OnShowTimerTick;
        _showTimer.Start();
    }

    private void OnShowTimerTick(object? sender, EventArgs e)
    {
        CancelTimers();
        Show();
    }

    private void OnTargetMouseLeave(object? sender, EventArgs e)
    {
        if (_trigger != ElOverlayTrigger.Hover)
        {
            return;
        }

        CancelTimers();
        if (!_visible)
        {
            return;
        }

        var delay = (int)Math.Round(_hideTimeout);
        if (delay <= 0)
        {
            Hide();
            return;
        }

        _hideTimer ??= new System.Windows.Forms.Timer();
        _hideTimer.Interval = delay;
        _hideTimer.Tick -= OnHideTimerTick;
        _hideTimer.Tick += OnHideTimerTick;
        _hideTimer.Start();
    }

    private void OnHideTimerTick(object? sender, EventArgs e)
    {
        CancelTimers();
        Hide();
    }

    private void OnTargetKeyDown(object? sender, KeyEventArgs e)
    {
        if (!_visible || _activeMenu is null)
        {
            return;
        }

        switch (e.KeyCode)
        {
            case Keys.Escape:
                Hide();
                e.Handled = true;
                break;
            case Keys.Down:
                _activeMenu.MoveHover(1);
                e.Handled = true;
                break;
            case Keys.Up:
                _activeMenu.MoveHover(-1);
                e.Handled = true;
                break;
            case Keys.Enter:
                _activeMenu.CommitHovered();
                e.Handled = true;
                break;
        }
    }
}

/// <summary>下拉菜单浮层内容控件。</summary>
internal sealed class DropdownMenuControl : Control
{
    private readonly IReadOnlyList<ElDropdownItem> _items;
    private readonly ElWinTheme _theme;
    private readonly float _scale;
    private readonly int _rowHeight;
    private readonly int _pad;
    private readonly int _padX;
    private readonly int _divider;
    private int _hoverIndex = -1;
    private int _scrollY;
    private double _maxHeight = double.NaN;

    public DropdownMenuControl(IReadOnlyList<ElDropdownItem> items, ElWinTheme theme, float scale)
    {
        _items = items;
        _theme = theme;
        _scale = scale;
        _rowHeight = Math.Max(1, (int)Math.Round(32 * scale));
        _pad = Math.Max(1, (int)Math.Round(5 * scale));
        _padX = Math.Max(1, (int)Math.Round(12 * scale));
        _divider = Math.Max(1, (int)Math.Round(9 * scale));
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw,
            true);
        BackColor = theme.Color("BgOverlay");
    }

    /// <summary>菜单项被确认时触发。</summary>
    public event Action<ElDropdownItem>? ItemCommitted;

    /// <summary>浮层最大高度（像素）；<see cref="double.NaN"/> 表示不限制。</summary>
    [DefaultValue(double.NaN)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double MaxHeight
    {
        get => _maxHeight;
        set
        {
            _maxHeight = value;
            ClampScroll();
            Invalidate();
        }
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        var width = (int)Math.Round(120 * _scale);
        using var font = _theme.CreateFont((float)_theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, _scale);
        foreach (var item in _items)
        {
            var textWidth = TextRenderer.MeasureText(item.Label, font).Width;
            width = Math.Max(width, textWidth + _padX * 2 + (int)Math.Round(8 * _scale));
        }

        var height = ContentHeight;
        if (!double.IsNaN(_maxHeight) && _maxHeight > 0)
        {
            height = Math.Min(height, Math.Max(_rowHeight, (int)Math.Round(_maxHeight * _scale)));
        }

        return new Size(width, height);
    }

    public void MoveHover(int delta)
    {
        if (_items.Count == 0)
        {
            return;
        }

        var index = _hoverIndex;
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
                EnsureVisible(index);
                Invalidate();
                return;
            }
        }
    }

    public void CommitHovered()
    {
        if (_hoverIndex >= 0 && _hoverIndex < _items.Count && !_items[_hoverIndex].Disabled)
        {
            ItemCommitted?.Invoke(_items[_hoverIndex]);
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

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoverIndex = -1;
        Invalidate();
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
            ItemCommitted?.Invoke(_items[index]);
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (MaxScroll <= 0 || e.Delta == 0)
        {
            return;
        }

        var step = _rowHeight;
        var next = _scrollY - Math.Sign(e.Delta) * step;
        var clamped = ElMath.Clamp(next, 0, MaxScroll);
        if (clamped != _scrollY)
        {
            _scrollY = clamped;
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.Clear(_theme.Color("BgOverlay"));
        using var font = _theme.CreateFont((float)_theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, _scale);
        var y = _pad - _scrollY;
        for (var i = 0; i < _items.Count; i++)
        {
            var item = _items[i];
            if (i > 0 && item.Divided)
            {
                var dividerY = y + (int)Math.Round(4 * _scale);
                if (dividerY > 0 && dividerY < Height)
                {
                    using var pen = new Pen(_theme.Color("BorderLight"), 1f);
                    g.DrawLine(pen, _padX, dividerY, Width - _padX, dividerY);
                }

                y += _divider;
            }

            var row = new Rectangle(1, y, Math.Max(0, Width - 2), _rowHeight);
            if (row.Bottom > 0 && row.Top < Height)
            {
                if (i == _hoverIndex && !item.Disabled)
                {
                    ElPainter.FillRounded(g, new RectangleF(row.X, row.Y + 1, row.Width, row.Height - 2), 3f * _scale, _theme.Color("FillLight"));
                }

                ElPainter.DrawText(
                    g,
                    item.Label,
                    new Rectangle(row.X + _padX, row.Y, Math.Max(0, row.Width - _padX * 2), row.Height),
                    font,
                    item.Disabled ? _theme.Color("DisabledText") : _theme.Color("TextRegular"),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }

            y += _rowHeight;
        }

        if (MaxScroll > 0)
        {
            // 内容超高时在右侧绘制滚动条滑块（只引用语义令牌）。
            var trackHeight = Math.Max(0, Height - 2);
            var thumbHeight = Math.Max(ScaleThumb(), (int)Math.Round(trackHeight * (double)Height / ContentHeight));
            var maxScroll = MaxScroll;
            var top = maxScroll <= 0 ? 1 : 1 + (int)Math.Round((trackHeight - thumbHeight) * (double)_scrollY / maxScroll);
            var track = new RectangleF(Width - Math.Max(3, (int)Math.Round(6 * _scale)), top, Math.Max(2, (int)Math.Round(4 * _scale)), thumbHeight);
            ElPainter.FillRounded(g, track, track.Width / 2f, _theme.Color("BorderLight"));
        }
    }

    private int ScaleThumb() => Math.Max(1, (int)Math.Round(24 * _scale));

    private int ContentHeight
    {
        get
        {
            var height = _pad * 2;
            for (var i = 0; i < _items.Count; i++)
            {
                if (i > 0 && _items[i].Divided)
                {
                    height += _divider;
                }

                height += _rowHeight;
            }

            return height;
        }
    }

    private int MaxScroll => Math.Max(0, ContentHeight - Height);

    private void ClampScroll()
    {
        var clamped = ElMath.Clamp(_scrollY, 0, MaxScroll);
        if (clamped != _scrollY)
        {
            _scrollY = clamped;
        }
    }

    private void EnsureVisible(int index)
    {
        if (index < 0 || index >= _items.Count)
        {
            return;
        }

        var top = _pad;
        for (var i = 0; i < index; i++)
        {
            if (i + 1 < _items.Count && _items[i + 1].Divided)
            {
                top += _divider;
            }

            top += _rowHeight;
        }

        var bottom = top + _rowHeight;
        var next = _scrollY;
        if (top - _scrollY < 0)
        {
            next = top;
        }
        else if (bottom - _scrollY > Height)
        {
            next = bottom - Height;
        }

        _scrollY = ElMath.Clamp(next, 0, MaxScroll);
    }

    private int HitTest(int y)
    {
        var cursor = _pad - _scrollY;
        for (var i = 0; i < _items.Count; i++)
        {
            if (i > 0 && _items[i].Divided)
            {
                cursor += _divider;
            }

            if (y >= cursor && y < cursor + _rowHeight)
            {
                return i;
            }

            cursor += _rowHeight;
        }

        return -1;
    }
}
