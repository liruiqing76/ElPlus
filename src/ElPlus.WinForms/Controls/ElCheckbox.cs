using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 原生自绘复选框，对应 Element Plus 的 <c>el-checkbox</c>。
/// 支持选中、半选、禁用与文字标签（使用 <see cref="Control.Text"/>）。
/// </summary>
public class ElCheckbox : ElControlBase, IElWinFormControl
{
    private bool _checked;
    private bool _indeterminate;
    private object? _value;
    private bool _invalid;
    private bool _initialCaptured;
    private bool _initialChecked;
    private RectangleF _boxRect;
    private bool _border;
    private object? _trueValue = true;
    private object? _falseValue = false;
    private object? _checkedValue = false;
    private bool _syncingValue;

    /// <summary>初始化复选框。</summary>
    public ElCheckbox()
    {
        Size = new Size(100, 24);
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
            if (value)
            {
                _indeterminate = false;
            }

            SyncCheckedValueFromState();
            Invalidate();
            CheckedChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>是否半选态，默认 false。</summary>
    [DefaultValue(false)]
    public bool Indeterminate
    {
        get => _indeterminate;
        set
        {
            if (_indeterminate == value)
            {
                return;
            }

            _indeterminate = value;
            Invalidate();
        }
    }

    /// <summary>是否显示半选态（横线图标），默认 false；<see cref="Indeterminate"/> 的 WPF 对齐别名。</summary>
    [DefaultValue(false)]
    public bool IsIndeterminate
    {
        get => Indeterminate;
        set => Indeterminate = value;
    }

    /// <summary>是否显示外层边框（边框样式复选框），默认 false；对齐 WPF ElCheckbox.Border。</summary>
    [DefaultValue(false)]
    public bool Border
    {
        get => _border;
        set
        {
            _border = value;
            Invalidate();
        }
    }

    /// <summary>选中时对应的值，默认 true；对齐 WPF ElCheckbox.TrueValue。</summary>
    [DefaultValue(true)]
    public object? TrueValue
    {
        get => _trueValue;
        set
        {
            _trueValue = value;
            SyncCheckedValueFromState();
        }
    }

    /// <summary>未选中时对应的值，默认 false；对齐 WPF ElCheckbox.FalseValue。</summary>
    [DefaultValue(false)]
    public object? FalseValue
    {
        get => _falseValue;
        set
        {
            _falseValue = value;
            SyncCheckedValueFromState();
        }
    }

    /// <summary>由 <see cref="TrueValue"/> / <see cref="FalseValue"/> 映射出的选中值，默认 false；对齐 WPF ElCheckbox.CheckedValue。</summary>
    [DefaultValue(false)]
    public object? CheckedValue
    {
        get => _checkedValue;
        set
        {
            _checkedValue = value;
            if (_syncingValue)
            {
                return;
            }

            _syncingValue = true;
            try
            {
                Checked = Equals(value, _trueValue);
            }
            finally
            {
                _syncingValue = false;
            }
        }
    }

    /// <summary>选项值（用于分组与表单校验），默认 null；为 null 时回退到 <see cref="Control.Text"/>。</summary>
    [DefaultValue(null)]
    public object? Value
    {
        get => _value;
        set => _value = value;
    }

    /// <summary>是否显示校验错误边框（由 <see cref="ElFormItem"/> 驱动），默认 false。</summary>
    [DefaultValue(false)]
    public bool IsInvalid
    {
        get => _invalid;
        set
        {
            _invalid = value;
            Invalidate();
        }
    }

    /// <summary>选中状态变化时触发。</summary>
    public event EventHandler? CheckedChanged;

    /// <summary>是否以按钮样式渲染（供 <see cref="ElCheckboxButton"/> 覆盖）。</summary>
    protected virtual bool ButtonStyle => false;

    /// <summary>程序化切换选中状态（等同点击）。</summary>
    public void Toggle()
    {
        if (Enabled)
        {
            Checked = !Checked;
        }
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
        Indeterminate = false;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        CaptureInitial();
        ApplyTokenHeight();
    }

    protected override void OnControlSizeChanged() => ApplyTokenHeight();

    protected override void OnThemeChanged()
    {
        ApplyTokenHeight();
        base.OnThemeChanged();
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
        if (ButtonStyle)
        {
            RenderButton(g, theme, bounds);
            return;
        }

        var active = Checked || Indeterminate;
        if (_border)
        {
            var outerRadius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
            var outerBg = !Enabled
                ? theme.Color("DisabledBg")
                : active ? theme.Color("PrimaryLight9") : theme.Color("BgBase");
            var outerBorder = !Enabled
                ? theme.Color("DisabledBorder")
                : IsInvalid ? theme.Color("Danger") : active ? theme.Color("Primary") : theme.Color("Border");
            ElPainter.FillRounded(g, bounds, outerRadius, outerBg);
            ElPainter.DrawRounded(g, bounds, outerRadius, outerBorder, 1f);
            var pad = ScaleF(8);
            bounds = new RectangleF(bounds.X + pad, bounds.Y, Math.Max(0, bounds.Width - pad * 2), bounds.Height);
        }

        var boxSize = Math.Min(ScaleF(16), bounds.Height);
        var box = new RectangleF(bounds.X, bounds.Y + (bounds.Height - boxSize) / 2f, boxSize, boxSize);
        _boxRect = box;
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusSmall));
        var background = !Enabled
            ? theme.Color("DisabledBg")
            : active ? theme.Color("Primary") : theme.Color("BgBase");
        var border = !Enabled
            ? theme.Color("DisabledBorder")
            : IsInvalid
                ? theme.Color("Danger")
                : active ? theme.Color("Primary") : theme.Color("Border");

        ElPainter.FillRounded(g, box, radius, background);
        ElPainter.DrawRounded(g, box, radius, border, 1f);

        if (Checked || Indeterminate)
        {
            using var pen = new Pen(theme.Color("White"), ScaleF(1.8f)) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round };
            if (Indeterminate)
            {
                var y = box.Y + box.Height / 2f;
                g.DrawLine(pen, box.X + box.Width * 0.25f, y, box.Right - box.Width * 0.25f, y);
            }
            else
            {
                var points = new[]
                {
                    new PointF(box.X + box.Width * 0.22f, box.Y + box.Height * 0.52f),
                    new PointF(box.X + box.Width * 0.42f, box.Y + box.Height * 0.72f),
                    new PointF(box.X + box.Width * 0.78f, box.Y + box.Height * 0.28f),
                };
                g.DrawLines(pen, points);
            }
        }

        if (!string.IsNullOrEmpty(Text))
        {
            using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
            var labelRect = new Rectangle(
                (int)(box.Right + ScaleF(8)),
                (int)bounds.Y,
                Math.Max(0, (int)(bounds.Right - box.Right - ScaleF(8))),
                (int)bounds.Height);
            ElPainter.DrawText(
                g,
                Text,
                labelRect,
                font,
                Enabled ? theme.Color("TextRegular") : theme.Color("DisabledText"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }

        if (Focused && ShowFocusCues && Enabled)
        {
            ElPainter.DrawFocusRing(g, RectangleF.Inflate(box, 2, 2), radius + 2, theme.Color("Primary"), ScaleF(1.5f));
        }
    }

    private void RenderButton(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
        var background = !Enabled
            ? theme.Color("DisabledBg")
            : Checked ? theme.Color("Primary") : theme.Color("BgBase");
        var border = !Enabled
            ? theme.Color("DisabledBorder")
            : IsInvalid
                ? theme.Color("Danger")
                : Checked ? theme.Color("Primary") : theme.Color("Border");
        ElPainter.FillRounded(g, bounds, radius, background);
        ElPainter.DrawRounded(g, bounds, radius, border, 1f);

        using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        var foreground = !Enabled
            ? theme.Color("DisabledText")
            : Checked ? theme.Color("White") : theme.Color("TextRegular");
        ElPainter.DrawText(
            g,
            Text,
            Rectangle.Round(bounds),
            font,
            foreground,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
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

    private void SyncCheckedValueFromState()
    {
        if (_syncingValue)
        {
            return;
        }

        var value = Checked ? _trueValue : _falseValue;
        if (!Equals(_checkedValue, value))
        {
            _checkedValue = value;
        }
    }

    private void ApplyTokenHeight()
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        Height = ScaleDip((float)Theme.ControlHeight(EffectiveSize));
    }
}

/// <summary>
/// 复选框按钮样式，对应 Element Plus 的 <c>el-checkbox-button</c>。
/// </summary>
public class ElCheckboxButton : ElCheckbox
{
    /// <summary>初始化复选框按钮，默认尺寸 88×32。</summary>
    public ElCheckboxButton()
    {
        Size = new Size(88, 32);
    }

    /// <inheritdoc />
    protected override bool ButtonStyle => true;
}
