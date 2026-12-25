using System.ComponentModel;

namespace ElPlus.WinForms;

/// <summary>
/// 弹出框组件，对应 Element Plus 的 <c>el-popover</c>。
/// 通过附加到 <see cref="Target"/> 的触发器打开浮层，浮层经 <see cref="ElWinOverlayManager"/> 统一创建，
/// 支持点击外部 / Esc 关闭、方位自动翻转与内容控件复用。
/// </summary>
public class ElPopover : Component
{
    private Control? _target;
    private string? _title;
    private Control? _content;
    private object? _body;
    private ElPopupEffect _effect = ElPopupEffect.Light;
    private ElOverlayTrigger _trigger = ElOverlayTrigger.Click;
    private OverlayPlacement _placement = OverlayPlacement.Bottom;
    private bool _disabled;
    private bool _visible;
    private bool _wired;
    private bool _showArrow = true;
    private int _offset = 10;
    private bool _enterable = true;
    private bool _persistent = true;
    private int _showAfter;
    private int _hideAfter;
    private ElOverlayTrigger _wiredTrigger;
    private System.Windows.Forms.Timer? _hoverTimer;

    /// <summary>初始化弹出框组件。</summary>
    public ElPopover()
    {
    }

    /// <summary>初始化弹出框组件并绑定目标控件。</summary>
    /// <param name="target">触发目标控件。</param>
    public ElPopover(Control target)
    {
        Target = target;
    }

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

    /// <summary>浮层标题；为空时不显示标题区，默认 null。</summary>
    [DefaultValue(null)]
    public string? Title
    {
        get => _title;
        set => _title = value;
    }

    /// <summary>浮层内容控件；显示时会被移入浮层宿主，关闭后归还，默认 null。</summary>
    [DefaultValue(null)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Control? Content
    {
        get => _content;
        set => _content = value;
    }

    /// <summary>弹出框正文（字符串或控件），默认 null；对齐 WPF ElPopover.Body。</summary>
    [DefaultValue(null)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? Body
    {
        get => _body;
        set
        {
            _body = value;
            if (value is Control control)
            {
                _content = control;
            }
        }
    }

    /// <summary>浮层外观主题，默认 <see cref="ElPopupEffect.Light"/>；对齐 WPF ElPopover.Effect。</summary>
    [DefaultValue(ElPopupEffect.Light)]
    public ElPopupEffect Effect
    {
        get => _effect;
        set => _effect = value;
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

    /// <summary>首选方位，默认 <see cref="OverlayPlacement.Bottom"/>；空间不足时自动翻转。</summary>
    [DefaultValue(OverlayPlacement.Bottom)]
    public OverlayPlacement Placement
    {
        get => _placement;
        set => _placement = value;
    }

    /// <summary>是否禁用（禁用后不响应触发），默认 false。</summary>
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

    /// <summary>浮层是否处于显示状态。</summary>
    [Browsable(false)]
    public bool Visible => _visible;

    /// <summary>浮层是否处于显示状态，对齐 WPF ElPopover.IsOpen（与 <see cref="Visible"/> 等价）。</summary>
    [Browsable(false)]
    public bool IsOpen => _visible;

    /// <summary>是否显示箭头，默认 true；对齐 WPF ElPopover.ShowArrow。</summary>
    [DefaultValue(true)]
    public bool ShowArrow
    {
        get => _showArrow;
        set
        {
            if (_showArrow == value)
            {
                return;
            }

            _showArrow = value;
        }
    }

    /// <summary>浮层与触发元素之间的间距（DIP），默认 10；对齐 WPF ElPopover.Offset。</summary>
    [DefaultValue(10)]
    public int Offset
    {
        get => _offset;
        set
        {
            if (_offset == value)
            {
                return;
            }

            _offset = Math.Max(0, value);
        }
    }

    /// <summary>鼠标是否可以移入气泡并保持显示，默认 true；对齐 WPF ElPopover.Enterable。</summary>
    [DefaultValue(true)]
    public bool Enterable
    {
        get => _enterable;
        set => _enterable = value;
    }

    /// <summary>保留 Element Plus <c>persistent</c> API，默认 true；对齐 WPF ElPopover.Persistent。</summary>
    [DefaultValue(true)]
    public bool Persistent
    {
        get => _persistent;
        set => _persistent = value;
    }

    /// <summary>鼠标悬停多少毫秒后显示，默认 0；对齐 WPF ElPopover.ShowAfter。</summary>
    [DefaultValue(0)]
    public int ShowAfter
    {
        get => _showAfter;
        set => _showAfter = Math.Max(0, value);
    }

    /// <summary>鼠标离开多少毫秒后隐藏，默认 0；对齐 WPF ElPopover.HideAfter。</summary>
    [DefaultValue(0)]
    public int HideAfter
    {
        get => _hideAfter;
        set => _hideAfter = Math.Max(0, value);
    }

    /// <summary>浮层打开后触发。</summary>
    public event EventHandler? Opened;

    /// <summary>浮层关闭后触发（含点击外部 / Esc / 程序关闭）。</summary>
    public event EventHandler? Closed;

    /// <summary>打开浮层。</summary>
    public void Show()
    {
        if (_body is string bodyText && _content is null)
        {
            var theme = _target is not null ? ElWinThemeManager.ResolveFor(_target) : ElWinThemeManager.Current;
            _content = new Label
            {
                Text = bodyText,
                AutoSize = true,
                ForeColor = theme.Color("TextPrimary"),
                Font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), System.Drawing.FontStyle.Regular, 1f),
            };
        }

        if (_disabled || _visible || _target is null || _content is null)
        {
            return;
        }

        if (!_target.IsHandleCreated || _target.FindForm() is null)
        {
            return;
        }

        if (_content.Parent is not null)
        {
            _content.Parent.Controls.Remove(_content);
        }

        _visible = true;
        ElWinOverlayManager.ShowPopover(_target, _content, _title, _placement, HandleHostClosed, effect: _effect);
        Opened?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>关闭浮层。</summary>
    public void Hide()
    {
        if (!_visible)
        {
            return;
        }

        ElWinOverlayManager.HidePopover();
    }

    /// <summary>切换浮层显示状态。</summary>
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
            _hoverTimer?.Dispose();
            _hoverTimer = null;
            if (_visible)
            {
                Hide();
            }
        }

        base.Dispose(disposing);
    }

    private void HandleHostClosed()
    {
        if (!_visible)
        {
            return;
        }

        _visible = false;
        Closed?.Invoke(this, EventArgs.Empty);
    }

    private void WireTarget()
    {
        if (_target is null)
        {
            return;
        }

        _wiredTrigger = _trigger;
        switch (_trigger)
        {
            case ElOverlayTrigger.Click:
                _target.MouseUp += OnTargetMouseUp;
                break;
            case ElOverlayTrigger.ContextMenu:
                _target.MouseUp += OnTargetContextMouseUp;
                break;
            case ElOverlayTrigger.Hover:
                _target.MouseEnter += OnTargetMouseEnter;
                _target.MouseLeave += OnTargetMouseLeave;
                break;
            case ElOverlayTrigger.Focus:
                _target.Enter += OnTargetEnter;
                _target.Leave += OnTargetLeave;
                break;
        }

        _wired = true;
    }

    private void UnwireTarget()
    {
        if (!_wired || _target is null)
        {
            _wired = false;
            return;
        }

        switch (_wiredTrigger)
        {
            case ElOverlayTrigger.Click:
                _target.MouseUp -= OnTargetMouseUp;
                break;
            case ElOverlayTrigger.ContextMenu:
                _target.MouseUp -= OnTargetContextMouseUp;
                break;
            case ElOverlayTrigger.Hover:
                _target.MouseEnter -= OnTargetMouseEnter;
                _target.MouseLeave -= OnTargetMouseLeave;
                break;
            case ElOverlayTrigger.Focus:
                _target.Enter -= OnTargetEnter;
                _target.Leave -= OnTargetLeave;
                break;
        }

        _wired = false;
    }

    private void OnTargetMouseUp(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && !_disabled)
        {
            Toggle();
        }
    }

    private void OnTargetContextMouseUp(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right && !_disabled)
        {
            Toggle();
        }
    }

    private void OnTargetMouseEnter(object? sender, EventArgs e)
    {
        _hoverTimer?.Stop();
        if (!_disabled)
        {
            Show();
        }
    }

    private void OnTargetMouseLeave(object? sender, EventArgs e)
    {
        if (!_visible)
        {
            return;
        }

        _hoverTimer ??= new System.Windows.Forms.Timer { Interval = 150 };
        _hoverTimer.Stop();
        _hoverTimer.Tick -= OnHoverTimerTick;
        _hoverTimer.Tick += OnHoverTimerTick;
        _hoverTimer.Start();
    }

    private void OnHoverTimerTick(object? sender, EventArgs e)
    {
        _hoverTimer?.Stop();
        if (!_visible)
        {
            return;
        }

        var cursor = Control.MousePosition;
        var onTarget = _target is not null && !_target.IsDisposed &&
                       _target.RectangleToScreen(_target.ClientRectangle).Contains(cursor);
        var onPopover = ElWinOverlayManager.IsPointerInsidePopover(cursor);
        if (!onTarget && !onPopover)
        {
            Hide();
        }
    }

    private void OnTargetEnter(object? sender, EventArgs e)
    {
        if (!_disabled)
        {
            Show();
        }
    }

    private void OnTargetLeave(object? sender, EventArgs e)
    {
        if (!_disabled)
        {
            Hide();
        }
    }
}
