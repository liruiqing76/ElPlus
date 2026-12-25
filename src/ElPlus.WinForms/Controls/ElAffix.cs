using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>固钉方位，对应 Element Plus 的 <c>el-affix</c> 顶部 / 底部固钉。</summary>
public enum ElAffixPlacement
{
    /// <summary>固定在滚动容器顶部（默认）。</summary>
    Top,

    /// <summary>固定在滚动容器底部。</summary>
    Bottom,
}

/// <summary>
/// WinForms 固钉容器，对应 Element Plus 的 <c>el-affix</c>。
/// 监听滚动容器滚动事件，当控件滚出视口时固定在顶部或底部，支持偏移与固定状态通知。
/// </summary>
public class ElAffix : ElControlBase
{
    private ScrollableControl? _target;
    private int _offset;
    private ElAffixPlacement _placement = ElAffixPlacement.Top;
    private int _baseTop;
    private bool _pinned;
    private bool _hasBaseTop;
    private bool _updating;
    private int _zIndex = 10;

    /// <summary>初始化固钉容器。</summary>
    public ElAffix()
    {
        Size = new Size(160, 32);
        AccessibleRole = AccessibleRole.Grouping;
    }

    /// <summary>滚动容器；为空时自动使用父级 <see cref="ScrollableControl"/>，默认 null。</summary>
    [DefaultValue(null)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ScrollableControl? Target
    {
        get => _target;
        set
        {
            if (ReferenceEquals(_target, value))
            {
                return;
            }

            Detach();
            _target = value;
            Attach();
        }
    }

    /// <summary>固钉距视口边缘的偏移（像素），默认 0。</summary>
    [DefaultValue(0)]
    public int Offset
    {
        get => _offset;
        set
        {
            _offset = Math.Max(0, value);
            UpdatePosition();
        }
    }

    /// <summary>固钉方位，默认 <see cref="ElAffixPlacement.Top"/>。</summary>
    [DefaultValue(ElAffixPlacement.Top)]
    public ElAffixPlacement Placement
    {
        get => _placement;
        set
        {
            if (_placement == value)
            {
                return;
            }

            _placement = value;
            UpdatePosition();
        }
    }

    /// <summary>当前是否处于固定状态。</summary>
    [Browsable(false)]
    public bool IsPinned => _pinned;

    /// <summary>
    /// 固定时的层级，默认 10；未固定时为 0。
    /// WinForms 没有 ZIndex，固定时用 <see cref="Control.BringToFront"/> 把控件提到同级最前，
    /// 取消固定时按原层级恢复。
    /// </summary>
    [DefaultValue(10)]
    public int ZIndex
    {
        get => _zIndex;
        set
        {
            var normalized = Math.Max(0, value);
            if (_zIndex == normalized)
            {
                return;
            }

            _zIndex = normalized;
            ApplyZIndex(_pinned);
        }
    }

    /// <summary>固定状态变化时触发。</summary>
    public event EventHandler? PinnedChanged;

    /// <summary>立即根据滚动容器当前位置刷新固钉状态与坐标。</summary>
    public void UpdatePosition()
    {
        var scrollable = ResolveScrollable();
        if (scrollable is null || !scrollable.IsHandleCreated || IsDisposed)
        {
            return;
        }

        if (!_hasBaseTop)
        {
            _baseTop = Top;
            _hasBaseTop = true;
        }

        var scrollOffset = -scrollable.AutoScrollPosition.Y;
        var viewportHeight = scrollable.ClientSize.Height;
        var unpinnedTop = _baseTop - scrollOffset;
        var pinned = false;
        var nextTop = unpinnedTop;
        if (_placement == ElAffixPlacement.Top)
        {
            if (unpinnedTop < _offset)
            {
                pinned = true;
                nextTop = _offset;
            }
        }
        else
        {
            var maxTop = viewportHeight - Height - _offset;
            if (unpinnedTop > maxTop)
            {
                pinned = true;
                nextTop = maxTop;
            }
        }

        _updating = true;
        try
        {
            if (Top != nextTop)
            {
                Top = nextTop;
            }

            if (_pinned != pinned)
            {
                _pinned = pinned;
                ApplyZIndex(pinned);
                PinnedChanged?.Invoke(this, EventArgs.Empty);
            }
        }
        finally
        {
            _updating = false;
        }
    }

    private void ApplyZIndex(bool pinned)
    {
        if (!IsHandleCreated)
        {
            return;
        }

        if (pinned)
        {
            if (_zIndex > 0)
            {
                BringToFront();
            }
        }
        else if (_hasBaseTop)
        {
            SendToBack();
        }
    }

    /// <inheritdoc />
    protected override void OnParentChanged(EventArgs e)
    {
        base.OnParentChanged(e);
        if (_target is null)
        {
            Detach();
            _hasBaseTop = false;
            Attach();
        }
    }

    /// <inheritdoc />
    protected override void OnLocationChanged(EventArgs e)
    {
        base.OnLocationChanged(e);
        var scrollable = ResolveScrollable();
        var atOrigin = scrollable is null || scrollable.AutoScrollPosition.Y == 0;
        if (!_pinned && !_updating && atOrigin)
        {
            _baseTop = Top;
            _hasBaseTop = true;
        }
    }

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
    }

    private ScrollableControl? ResolveScrollable() => _target ?? Parent as ScrollableControl;

    private void Attach()
    {
        var scrollable = ResolveScrollable();
        if (scrollable is null)
        {
            return;
        }

        scrollable.Scroll += OnTargetScroll;
        scrollable.Resize += OnTargetScroll;
        _baseTop = Top;
        _hasBaseTop = true;
        UpdatePosition();
    }

    private void Detach()
    {
        var scrollable = _target ?? Parent as ScrollableControl;
        if (scrollable is not null)
        {
            scrollable.Scroll -= OnTargetScroll;
            scrollable.Resize -= OnTargetScroll;
        }

        if (_pinned)
        {
            _pinned = false;
            PinnedChanged?.Invoke(this, EventArgs.Empty);
        }

        if (_hasBaseTop)
        {
            Top = _baseTop;
        }
    }

    private void OnTargetScroll(object? sender, EventArgs e) => UpdatePosition();

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Detach();
        }

        base.Dispose(disposing);
    }
}
