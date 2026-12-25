using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 原生自绘单选框，对应 Element Plus 的 <c>el-radio</c>。
/// 通常放入 <see cref="ElRadioGroup"/> 实现互斥选择。
/// </summary>
public class ElRadio : ElControlBase, IElWinFormControl
{
    private bool _checked;
    private bool _border;
    private object? _value;
    private bool _invalid;
    private bool _initialCaptured;
    private bool _initialChecked;
    private RectangleF _circleRect;

    /// <summary>初始化单选框。</summary>
    public ElRadio()
    {
        Size = new Size(100, 24);
        AccessibleRole = AccessibleRole.RadioButton;
    }

    /// <summary>是否选中，默认 false；同一 <see cref="ElRadioGroup"/> 内会自动互斥。</summary>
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
            Invalidate();
            CheckedChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>选项值，默认 null；为 null 时回退到 <see cref="Control.Text"/>。</summary>
    [DefaultValue(null)]
    public object? Value
    {
        get => _value;
        set => _value = value;
    }

    /// <summary>是否显示校验错误态，默认 false。</summary>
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

    /// <summary>是否以按钮样式渲染（供 <see cref="ElRadioButton"/> 覆盖）。</summary>
    protected virtual bool ButtonStyle => false;

    /// <summary>
    /// 是否显示外层边框，默认 false（对应 Element Plus 的 <c>border</c>）；
    /// 开启后控件外围绘制一圈圆角边框，选中时边框与文字取主色。
    /// </summary>
    [DefaultValue(false)]
    public bool Border
    {
        get => _border;
        set
        {
            if (_border == value)
            {
                return;
            }

            _border = value;
            Invalidate();
        }
    }

    /// <summary>模拟点击选中当前项。</summary>
    public void PerformClick()
    {
        if (Enabled)
        {
            Checked = true;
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
            PerformClick();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Space or Keys.Enter)
        {
            PerformClick();
            e.Handled = true;
        }
    }

    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Space or Keys.Enter || base.IsInputKey(keyData);

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        if (ButtonStyle)
        {
            RenderButton(g, theme, bounds);
            return;
        }

        var size = Math.Min(ScaleF(16), bounds.Height);

        // Border 模式：外围先画圆角边框，内容整体内缩，避免圆与边框相切。
        var padding = _border ? ScaleF(8f) : 0f;
        if (_border)
        {
            var outerRadius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
            var outerBorder = !Enabled
                ? theme.Color("DisabledBorder")
                : _checked ? theme.Color("Primary") : IsInvalid ? theme.Color("Danger") : theme.Color("Border");
            ElPainter.FillRounded(g, bounds, outerRadius, theme.Color("BgBase"));
            ElPainter.DrawRounded(g, bounds, outerRadius, outerBorder, 1f);
        }

        var contentBounds = RectangleF.Inflate(bounds, -padding, -ScaleF(2f));
        var circle = new RectangleF(contentBounds.X, contentBounds.Y + (contentBounds.Height - size) / 2f, size, size);
        _circleRect = circle;
        var border = !Enabled
            ? theme.Color("DisabledBorder")
            : _checked
                ? theme.Color("Primary")
                : IsInvalid ? theme.Color("Danger") : theme.Color("Border");
        var fill = !Enabled ? theme.Color("DisabledBg") : theme.Color("BgBase");
        using (var brush = new SolidBrush(fill))
        {
            g.FillEllipse(brush, circle);
        }

        using (var pen = new Pen(border, ScaleF(_checked ? 2f : 1f)))
        {
            g.DrawEllipse(pen, circle);
        }

        if (_checked)
        {
            var dot = RectangleF.Inflate(circle, -circle.Width * 0.3f, -circle.Height * 0.3f);
            using var dotBrush = new SolidBrush(!Enabled ? theme.Color("DisabledText") : theme.Color("Primary"));
            g.FillEllipse(dotBrush, dot);
        }

        if (!string.IsNullOrEmpty(Text))
        {
            using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
            var labelRect = new Rectangle(
                (int)(circle.Right + ScaleF(8)),
                (int)contentBounds.Y,
                Math.Max(0, (int)(contentBounds.Right - circle.Right - ScaleF(8))),
                (int)contentBounds.Height);
            ElPainter.DrawText(
                g,
                Text,
                labelRect,
                font,
                !Enabled
                    ? theme.Color("DisabledText")
                    : _border && _checked ? theme.Color("Primary") : theme.Color("TextRegular"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }

        if (Focused && ShowFocusCues && Enabled)
        {
            ElPainter.DrawFocusRing(g, RectangleF.Inflate(circle, 2, 2), circle.Width / 2f + 2, theme.Color("Primary"), ScaleF(1.5f));
        }
    }

    private void RenderButton(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
        var background = !Enabled
            ? theme.Color("DisabledBg")
            : _checked ? theme.Color("Primary") : theme.Color("BgBase");
        var border = !Enabled
            ? theme.Color("DisabledBorder")
            : IsInvalid
                ? theme.Color("Danger")
                : _checked ? theme.Color("Primary") : theme.Color("Border");
        ElPainter.FillRounded(g, bounds, radius, background);
        ElPainter.DrawRounded(g, bounds, radius, border, 1f);

        using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        var foreground = !Enabled
            ? theme.Color("DisabledText")
            : _checked ? theme.Color("White") : theme.Color("TextRegular");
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
/// 单选框按钮样式，对应 Element Plus 的 <c>el-radio-button</c>。
/// </summary>
public class ElRadioButton : ElRadio
{
    /// <summary>初始化单选框按钮，默认尺寸 88×32。</summary>
    public ElRadioButton()
    {
        Size = new Size(88, 32);
    }

    /// <inheritdoc />
    protected override bool ButtonStyle => true;
}
