using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// 气泡确认框组件，对应 Element Plus 的 <c>el-popconfirm</c>。
/// 点击目标控件弹出确认气泡，确认 / 取消后关闭并触发对应事件。
/// </summary>
public class ElPopconfirm : Component
{
    private Control? _target;
    private string _title = string.Empty;
    private string _confirmText = string.Empty;
    private string _cancelText = string.Empty;
    private OverlayPlacement _placement = OverlayPlacement.Bottom;
    private bool _disabled;
    private bool _visible;
    private Control? _content;
    private ElButtonType _confirmButtonType = ElButtonType.Primary;
    private ElButtonType _cancelButtonType = ElButtonType.Default;

    /// <summary>初始化气泡确认框组件。</summary>
    public ElPopconfirm()
    {
    }

    /// <summary>初始化气泡确认框组件并绑定目标控件。</summary>
    /// <param name="target">触发目标控件。</param>
    public ElPopconfirm(Control target)
    {
        Target = target;
    }

    /// <summary>确认文案，默认取 <see cref="ElWinLocale"/> 对应文案（中文为“确定”）。</summary>
    [DefaultValue("")]
    public string ConfirmText
    {
        get => _confirmText.Length > 0 ? _confirmText : ElWinLocale.Current.ConfirmText;
        set => _confirmText = value ?? string.Empty;
    }

    /// <summary>取消文案，默认取 <see cref="ElWinLocale"/> 对应文案（中文为“取消”）。</summary>
    [DefaultValue("")]
    public string CancelText
    {
        get => _cancelText.Length > 0 ? _cancelText : ElWinLocale.Current.CancelText;
        set => _cancelText = value ?? string.Empty;
    }

    /// <summary>确认按钮类型，默认 <see cref="ElButtonType.Primary"/>；对齐 WPF ElPopconfirm.ConfirmButtonType。</summary>
    [DefaultValue(ElButtonType.Primary)]
    public ElButtonType ConfirmButtonType
    {
        get => _confirmButtonType;
        set => _confirmButtonType = value;
    }

    /// <summary>取消按钮类型，默认 <see cref="ElButtonType.Default"/>；对齐 WPF ElPopconfirm.CancelButtonType。</summary>
    [DefaultValue(ElButtonType.Default)]
    public ElButtonType CancelButtonType
    {
        get => _cancelButtonType;
        set => _cancelButtonType = value;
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

            if (_target is not null)
            {
                _target.MouseUp -= OnTargetMouseUp;
            }

            if (_visible)
            {
                Hide();
            }

            _target = value;
            if (_target is not null)
            {
                _target.MouseUp += OnTargetMouseUp;
            }
        }
    }

    /// <summary>确认标题，默认取 <see cref="ElWinLocale"/> 对应文案（中文为“确定执行此操作吗？”）。</summary>
    [DefaultValue("")]
    public string Title
    {
        get => _title.Length > 0 ? _title : ElWinLocale.Current.PopconfirmText;
        set => _title = value ?? string.Empty;
    }

    /// <summary>首选方位，默认 <see cref="OverlayPlacement.Bottom"/>；空间不足时自动翻转。</summary>
    [DefaultValue(OverlayPlacement.Bottom)]
    public OverlayPlacement Placement
    {
        get => _placement;
        set => _placement = value;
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

    /// <summary>当前是否显示确认气泡。</summary>
    [Browsable(false)]
    public bool Visible => _visible;

    /// <summary>点击“确定”后触发。</summary>
    public event EventHandler? Confirm;

    /// <summary>点击“取消”后触发。</summary>
    public event EventHandler? Cancel;

    /// <summary>打开确认气泡。</summary>
    public void Show()
    {
        if (_disabled || _visible || _target is null || !_target.IsHandleCreated || _target.FindForm() is null)
        {
            return;
        }

        _visible = true;
        // 上一次气泡可能因目标窗体提前关闭而未走到关闭回调，这里先回收残留内容。
        DisposeContent();
        var content = BuildContent();
        _content = content;
        ElWinOverlayManager.ShowPopover(_target, content, null, _placement, HandleHostClosed);
    }

    /// <summary>关闭确认气泡。</summary>
    public void Hide()
    {
        if (!_visible)
        {
            return;
        }

        ElWinOverlayManager.HidePopover();
    }

    /// <summary>释放组件并解除目标事件订阅。</summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing && _target is not null)
        {
            _target.MouseUp -= OnTargetMouseUp;
        }

        if (disposing)
        {
            DisposeContent();
        }

        base.Dispose(disposing);
    }

    private void OnTargetMouseUp(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || _disabled)
        {
            return;
        }

        if (_visible)
        {
            Hide();
        }
        else
        {
            Show();
        }
    }

    private void HandleHostClosed()
    {
        _visible = false;
        // 浮层关闭时 PopoverForm 只把内容控件从宿主移除，不负责释放；这里由创建方回收，避免每次弹出都泄漏面板与字体。
        // 关闭回调可能就在确认 / 取消按钮的 Click 事件里触发，此时直接释放会连同仍在执行事件的面板一起销毁，
        // 因此推迟到消息循环下一轮再回收。
        var target = _target;
        if (target is not null && target.IsHandleCreated && !target.IsDisposed)
        {
            target.BeginInvoke(new Action(DisposeContent));
        }
        else
        {
            DisposeContent();
        }
    }

    private void DisposeContent()
    {
        var content = _content;
        _content = null;
        if (content is null || content.IsDisposed)
        {
            return;
        }

        content.Dispose();
    }

    private Control BuildContent()
    {
        var target = _target!;
        var theme = ElWinThemeManager.ResolveFor(target);
        var scale = target.DeviceDpi <= 0 ? 1f : target.DeviceDpi / 96f;
        var width = (int)Math.Round(220 * scale);
        var height = (int)Math.Round(72 * scale);
        var panel = new Panel
        {
            Size = new Size(width, height),
            BackColor = theme.Color("BgOverlay"),
            Margin = Padding.Empty,
        };

        var titleFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, scale);
        var titleLabel = new Label
        {
            Text = Title,
            AutoSize = false,
            Location = new Point(0, 0),
            Size = new Size(width, (int)Math.Round(26 * scale)),
            ForeColor = theme.Color("TextPrimary"),
            BackColor = Color.Transparent,
            Font = titleFont,
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false,
        };
        panel.Controls.Add(titleLabel);

        var buttonWidth = (int)Math.Round(60 * scale);
        var buttonHeight = (int)Math.Round(28 * scale);
        var gap = (int)Math.Round(8 * scale);
        var confirm = new ElButton
        {
            Text = ConfirmText,
            Type = _confirmButtonType,
            ControlSize = ElSize.Small,
            Location = new Point(width - buttonWidth, height - buttonHeight),
            Size = new Size(buttonWidth, buttonHeight),
        };
        var cancel = new ElButton
        {
            Text = CancelText,
            Type = _cancelButtonType,
            ControlSize = ElSize.Small,
            Location = new Point(width - buttonWidth * 2 - gap, height - buttonHeight),
            Size = new Size(buttonWidth, buttonHeight),
        };
        confirm.Click += (_, _) =>
        {
            Hide();
            Confirm?.Invoke(this, EventArgs.Empty);
        };
        cancel.Click += (_, _) =>
        {
            Hide();
            Cancel?.Invoke(this, EventArgs.Empty);
        };
        panel.Controls.Add(confirm);
        panel.Controls.Add(cancel);
        return panel;
    }
}
