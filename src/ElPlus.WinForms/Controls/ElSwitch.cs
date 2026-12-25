using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 原生自绘开关，对应 Element Plus 的 <c>el-switch</c>。
/// 支持选中态、左右文字、禁用态与键盘 Space 切换。
/// </summary>
public class ElSwitch : ElControlBase, IElWinFormControl
{
    private bool _checked;
    private string _activeText = string.Empty;
    private string _inactiveText = string.Empty;
    private object? _activeValue = true;
    private object? _inactiveValue = false;
    private object? _value = false;
    private bool _inlinePrompt;
    private bool _loading;
    private string _activeIcon = string.Empty;
    private string _inactiveIcon = string.Empty;
    private Func<bool, Task<bool>>? _beforeChange;
    private bool _initialCaptured;
    private bool _initialChecked;

    /// <summary>初始化开关。</summary>
    public ElSwitch()
    {
        Size = new Size(40, 20);
        AccessibleRole = AccessibleRole.CheckButton;
    }

    /// <summary>是否选中，默认 false。</summary>
    [DefaultValue(false)]
    public bool Checked
    {
        get => _checked;
        set
        {
            if (_checked == value)
            {
                return;
            }

            _checked = value;
            _value = value ? _activeValue : _inactiveValue;
            Invalidate();
            CheckedChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>选中时开关内的文字，默认空字符串。</summary>
    [DefaultValue("")]
    public string ActiveText
    {
        get => _activeText;
        set
        {
            _activeText = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>未选中时开关内的文字，默认空字符串。</summary>
    [DefaultValue("")]
    public string InactiveText
    {
        get => _inactiveText;
        set
        {
            _inactiveText = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>选中状态变化时触发。</summary>
    public event EventHandler? CheckedChanged;

    /// <summary>切换选中状态。</summary>
    public void Toggle()
    {
        if (Enabled && !_loading)
        {
            var target = !Checked;
            if (_beforeChange is null)
            {
                Checked = target;
                return;
            }

            // 先等回调结论再落地状态，避免界面先跳变后被回滚。
            _ = ConfirmAndApplyAsync(target);
        }
    }

    private async Task ConfirmAndApplyAsync(bool target)
    {
        try
        {
            var allowed = _beforeChange is not null && await _beforeChange(target).ConfigureAwait(true);
            if (allowed && !IsDisposed && !Disposing)
            {
                Checked = target;
            }
        }
        catch (Exception)
        {
            // 回调失败视为拒绝切换，保持原状态。
        }
    }

    /// <summary>打开状态对应的值，默认 <c>true</c>。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? ActiveValue
    {
        get => _activeValue;
        set
        {
            _activeValue = value;
            _value = _checked ? value : _inactiveValue;
            Invalidate();
        }
    }

    /// <summary>关闭状态对应的值，默认 <c>false</c>。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? InactiveValue
    {
        get => _inactiveValue;
        set
        {
            _inactiveValue = value;
            _value = _checked ? _activeValue : value;
            Invalidate();
        }
    }

    /// <summary>开关当前值，随 <see cref="ActiveValue"/> / <see cref="InactiveValue"/> 映射，默认 <c>false</c>。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? Value
    {
        get => _value;
        set
        {
            _value = value;
            // 按映射表反查开关状态：命中 ActiveValue 即视为打开。
            var next = Equals(value, _activeValue);
            if (next != _checked)
            {
                _checked = next;
                Invalidate();
                CheckedChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    /// <summary>是否把打开 / 关闭文字显示在轨道内部，默认 false。</summary>
    [DefaultValue(false)]
    public bool InlinePrompt
    {
        get => _inlinePrompt;
        set
        {
            _inlinePrompt = value;
            Invalidate();
        }
    }

    /// <summary>是否处于加载态（显示转圈并禁止切换），默认 false。</summary>
    [DefaultValue(false)]
    public bool Loading
    {
        get => _loading;
        set
        {
            _loading = value;
            Invalidate();
        }
    }

    /// <summary>打开状态的图标字形（WinForms 无几何图标，使用 Unicode 字形），默认空字符串。</summary>
    [DefaultValue("")]
    public string ActiveIcon
    {
        get => _activeIcon;
        set
        {
            _activeIcon = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>关闭状态的图标字形，默认空字符串。</summary>
    [DefaultValue("")]
    public string InactiveIcon
    {
        get => _inactiveIcon;
        set
        {
            _inactiveIcon = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>切换前回调：返回 false 则阻止本次切换（对应 Element Plus <c>before-change</c>），默认 null。</summary>
    [Browsable(false)]
    [DefaultValue(null)]
    public Func<bool, Task<bool>>? BeforeChange
    {
        get => _beforeChange;
        set => _beforeChange = value;
    }

    object? IElWinFormControl.GetFormValue()
    {
        CaptureInitial();
        return Checked;
    }

    void IElWinFormControl.ResetFormValue()
    {
        CaptureInitial();
        Checked = _initialChecked;
    }

    bool IElWinFormControl.IsInvalid
    {
        get => false;
        set { }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        CaptureInitial();
        ApplyTokenSize();
    }

    protected override void OnThemeChanged()
    {
        ApplyTokenSize();
        base.OnThemeChanged();
    }

    protected override void OnControlSizeChanged()
    {
        base.OnControlSizeChanged();
        ApplyTokenSize();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Left)
        {
            Toggle();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Space)
        {
            Toggle();
            e.Handled = true;
        }
    }

    protected override bool IsInputKey(Keys keyData) => keyData == Keys.Space || base.IsInputKey(keyData);

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var trackColor = !Enabled
            ? theme.Color("DisabledBorder")
            : Checked ? theme.Color("Primary") : theme.Color("Border");
        var radius = bounds.Height / 2f;
        ElPainter.FillRounded(g, bounds, radius, trackColor);

        var text = Checked ? ActiveText : InactiveText;
        var icon = Checked ? _activeIcon : _inactiveIcon;
        var knob = bounds.Height - ScaleF(4);
        var knobX = Checked ? bounds.Right - knob - ScaleF(2) : bounds.X + ScaleF(2);
        var knobRect = new RectangleF(knobX, bounds.Y + ScaleF(2), knob, knob);

        if (_loading)
        {
            // 加载态：在旋钮位置画一个"⋯"占位，语义上与转圈一致且无需计时器。
            using var loadingFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
            ElPainter.DrawText(
                g,
                "⋯",
                Rectangle.Round(knobRect),
                loadingFont,
                theme.Color("TextSecondary"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
        else if (!string.IsNullOrEmpty(icon))
        {
            using var iconFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
            ElPainter.DrawText(
                g,
                icon,
                Rectangle.Round(knobRect),
                iconFont,
                theme.Color("TextPrimary"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }

        if (!string.IsNullOrEmpty(text) && _inlinePrompt)
        {
            using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
            var area = new RectangleF(bounds.X + ScaleF(8), bounds.Y, Math.Max(0, bounds.Width - ScaleF(16)), bounds.Height);
            ElPainter.DrawText(
                g,
                text,
                Rectangle.Round(area),
                font,
                theme.Color("White"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }

        if (!_loading)
        {
            using var knobBrush = new SolidBrush(theme.Color("White"));
            g.FillEllipse(knobBrush, knobRect);
        }

        if (Focused && ShowFocusCues && Enabled)
        {
            ElPainter.DrawFocusRing(g, RectangleF.Inflate(bounds, 2, 2), radius + 2, theme.Color("Primary"), ScaleF(1.5f));
        }
    }

    private void CaptureInitial()
    {
        if (_initialCaptured)
        {
            return;
        }

        _initialCaptured = true;
        _initialChecked = _checked;
    }

    private void ApplyTokenSize()
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        var height = EffectiveSize switch
        {
            ElSize.Small => 16,
            ElSize.Large => 24,
            _ => 20,
        };
        var width = height * 2;
        if (!string.IsNullOrEmpty(ActiveText) || !string.IsNullOrEmpty(InactiveText))
        {
            width += Math.Max(8, ActiveText.Length) * height / 4;
        }

        Size = new Size(ScaleDip(width), ScaleDip(height));
    }
}
