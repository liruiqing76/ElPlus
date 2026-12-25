using System.ComponentModel;
using System.Windows.Forms;

namespace ElPlus.WinForms;

/// <summary>
/// Tooltip 组件：挂到目标控件上，在鼠标悬停达到 <see cref="ShowAfter"/> 后通过
/// <see cref="ElWinOverlayManager"/> 显示提示层。对应 Element Plus 的 <c>el-tooltip</c> 基础行为。
/// </summary>
public sealed class ElTooltip : Component
{
    private Control? _target;
    private string _text = string.Empty;
    private OverlayPlacement _placement = OverlayPlacement.Top;
    private int _showAfter;
    private int _hideAfter = 100;
    private bool _enabled = true;
    private bool _open;
    private ElOverlayTrigger _trigger = ElOverlayTrigger.Hover;
    private bool _showArrow = true;
    private int _offset = 10;
    private bool _enterable = true;
    private bool _persistent = true;
    private bool _rawContent;
    private ElPopupEffect _effect = ElPopupEffect.Dark;
    private IList<Keys>? _triggerKeys;
    private System.Windows.Forms.Timer? _showTimer;
    private System.Windows.Forms.Timer? _hideTimer;

    /// <summary>提示文本。</summary>
    [DefaultValue("")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Text
    {
        get => _text;
        set => _text = value ?? string.Empty;
    }

    /// <summary>首选方位，默认 <see cref="OverlayPlacement.Top"/>。</summary>
    [DefaultValue(OverlayPlacement.Top)]
    public OverlayPlacement Placement
    {
        get => _placement;
        set => _placement = value;
    }

    /// <summary>提示内容别名，对齐 WPF ElTooltip.Tip（与 <see cref="Text"/> 等价）。</summary>
    [DefaultValue("")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Tip
    {
        get => _text;
        set => _text = value ?? string.Empty;
    }

    /// <summary>触发方式，默认 <see cref="ElOverlayTrigger.Hover"/>；对齐 WPF ElTooltip.Trigger。</summary>
    [DefaultValue(ElOverlayTrigger.Hover)]
    public ElOverlayTrigger Trigger
    {
        get => _trigger;
        set
        {
            if (_trigger == value)
            {
                return;
            }

            Detach();
            _trigger = value;
            Attach();
        }
    }

    /// <summary>是否显示箭头，默认 true；对齐 WPF ElTooltip.ShowArrow。</summary>
    [DefaultValue(true)]
    public bool ShowArrow
    {
        get => _showArrow;
        set => _showArrow = value;
    }

    /// <summary>提示气泡与目标元素之间的间距（DIP），默认 10；对齐 WPF ElTooltip.Offset。</summary>
    [DefaultValue(10)]
    public int Offset
    {
        get => _offset;
        set => _offset = Math.Max(0, value);
    }

    /// <summary>鼠标是否可以移入提示气泡并保持显示，默认 true；对齐 WPF ElTooltip.Enterable。</summary>
    [DefaultValue(true)]
    public bool Enterable
    {
        get => _enterable;
        set => _enterable = value;
    }

    /// <summary>保留 Element Plus <c>persistent</c> API，默认 true；对齐 WPF ElTooltip.Persistent。</summary>
    [DefaultValue(true)]
    public bool Persistent
    {
        get => _persistent;
        set => _persistent = value;
    }

    /// <summary>是否按原始内容呈现（不套用气泡的小字号与深色前景），默认 false；对齐 WPF ElTooltip.RawContent。</summary>
    [DefaultValue(false)]
    public bool RawContent
    {
        get => _rawContent;
        set => _rawContent = value;
    }

    /// <summary>浮层外观主题，默认 <see cref="ElPopupEffect.Dark"/>；对齐 WPF ElTooltip.Effect。</summary>
    [DefaultValue(ElPopupEffect.Dark)]
    public ElPopupEffect Effect
    {
        get => _effect;
        set => _effect = value;
    }

    /// <summary>点击触发方式下可用于切换显示的按键集合；null 等价于 Enter 与 Space；对齐 WPF ElTooltip.TriggerKeys。</summary>
    [DefaultValue(null)]
    public IList<Keys>? TriggerKeys
    {
        get => _triggerKeys;
        set => _triggerKeys = value;
    }

    /// <summary>悬停多久后显示（毫秒），默认 0 立即显示。</summary>
    [DefaultValue(0)]
    public int ShowAfter
    {
        get => _showAfter;
        set => _showAfter = Math.Max(0, value);
    }

    /// <summary>离开后多久隐藏（毫秒），默认 100。</summary>
    [DefaultValue(100)]
    public int HideAfter
    {
        get => _hideAfter;
        set => _hideAfter = Math.Max(0, value);
    }

    /// <summary>是否启用，默认 true。</summary>
    [DefaultValue(true)]
    public bool Enabled
    {
        get => _enabled;
        set
        {
            _enabled = value;
            if (!value)
            {
                Hide();
            }
        }
    }

    /// <summary>目标控件；设置后会接管其 MouseEnter / MouseLeave 事件。</summary>
    [DefaultValue(null)]
    public Control? Target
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

    /// <summary>提示层展开后触发，对齐 WPF ElTooltip.Opened。</summary>
    public event EventHandler? Opened;

    /// <summary>提示层关闭后触发，对齐 WPF ElTooltip.Closed。</summary>
    public event EventHandler? Closed;

    /// <summary>提示层当前是否展开（对齐 WPF ElTooltip.IsOpen 的只读语义）。</summary>
    [Browsable(false)]
    public bool IsOpen => _open;

    /// <summary>立即显示提示。</summary>
    public void Show()
    {
        if (!Enabled || Target is null || string.IsNullOrWhiteSpace(Text))
        {
            return;
        }

        CancelHide();
        ElWinOverlayManager.ShowTooltip(Target, Text, Placement, Effect);
        if (!_open)
        {
            _open = true;
            Opened?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>立即隐藏提示。</summary>
    public void Hide()
    {
        CancelShow();
        ElWinOverlayManager.HideTooltip();
        if (_open)
        {
            _open = false;
            Closed?.Invoke(this, EventArgs.Empty);
        }
    }

    private void Attach()
    {
        if (_target is null)
        {
            return;
        }

        if (UsesHover)
        {
            _target.MouseEnter += OnTargetMouseEnter;
            _target.MouseLeave += OnTargetMouseLeave;
        }

        if (UsesClick)
        {
            _target.MouseClick += OnTargetMouseClick;
            _target.KeyDown += OnTargetKeyDown;
        }

        if (UsesFocus)
        {
            _target.Enter += OnTargetEnter;
            _target.Leave += OnTargetLeave;
        }
    }

    private void Detach()
    {
        if (_target is null)
        {
            return;
        }

        _target.MouseEnter -= OnTargetMouseEnter;
        _target.MouseLeave -= OnTargetMouseLeave;
        _target.MouseClick -= OnTargetMouseClick;
        _target.KeyDown -= OnTargetKeyDown;
        _target.Enter -= OnTargetEnter;
        _target.Leave -= OnTargetLeave;
    }

    private bool UsesHover => _trigger is ElOverlayTrigger.Hover;

    private bool UsesClick => _trigger is ElOverlayTrigger.Click or ElOverlayTrigger.ContextMenu;

    private bool UsesFocus => _trigger is ElOverlayTrigger.Focus;

    private void OnTargetMouseClick(object? sender, MouseEventArgs e)
    {
        if (!Enabled || e.Button != MouseButtons.Left)
        {
            return;
        }

        Toggle();
    }

    private void OnTargetKeyDown(object? sender, KeyEventArgs e)
    {
        if (!Enabled)
        {
            return;
        }

        var keys = TriggerKeys ?? DefaultTriggerKeys;
        if (!keys.Contains(e.KeyCode))
        {
            return;
        }

        e.Handled = true;
        Toggle();
    }

    private static readonly Keys[] DefaultTriggerKeys = { Keys.Enter, Keys.Space };

    private void Toggle()
    {
        if (_open)
        {
            Hide();
        }
        else
        {
            Show();
        }
    }

    private void OnTargetEnter(object? sender, EventArgs e)
    {
        if (!Enabled)
        {
            return;
        }

        CancelHide();
        Show();
    }

    private void OnTargetLeave(object? sender, EventArgs e)
    {
        CancelShow();
        Hide();
    }

    private void OnTargetMouseEnter(object? sender, EventArgs e)
    {
        if (!Enabled)
        {
            return;
        }

        CancelHide();
        CancelShow();
        if (ShowAfter <= 0)
        {
            Show();
            return;
        }

        _showTimer = new System.Windows.Forms.Timer { Interval = ShowAfter };
        _showTimer.Tick += (_, _) =>
        {
            CancelShow();
            Show();
        };
        _showTimer.Start();
    }

    private void OnTargetMouseLeave(object? sender, EventArgs e)
    {
        CancelShow();
        CancelHide();
        if (HideAfter <= 0)
        {
            Hide();
            return;
        }

        _hideTimer = new System.Windows.Forms.Timer { Interval = HideAfter };
        _hideTimer.Tick += (_, _) =>
        {
            CancelHide();
            Hide();
        };
        _hideTimer.Start();
    }

    private void CancelShow()
    {
        if (_showTimer is not null)
        {
            _showTimer.Stop();
            _showTimer.Dispose();
            _showTimer = null;
        }
    }

    private void CancelHide()
    {
        if (_hideTimer is not null)
        {
            _hideTimer.Stop();
            _hideTimer.Dispose();
            _hideTimer = null;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            CancelShow();
            CancelHide();
            Detach();
            if (Target is not null)
            {
                ElWinOverlayManager.HideTooltip();
            }
        }

        base.Dispose(disposing);
    }
}
