using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 回到顶部按钮，对应 Element Plus 的 <c>el-backtop</c>。
/// 自绘圆形悬浮按钮，点击时若 <see cref="Target"/> 为可滚动控件则滚动回顶部，并触发 <see cref="Control.Click"/>。
/// </summary>
public class ElBacktop : ElControlBase
{
    private Control? _target;
    private double _right = double.NaN;
    private double _bottom = double.NaN;
    private double _visibilityHeight = 200d;

    /// <summary>初始化回到顶部按钮。</summary>
    public ElBacktop()
    {
        Size = new Size(40, 40);
        AccessibleRole = AccessibleRole.PushButton;
        TabStop = true;
    }

    /// <summary>点击时要滚动回顶部的目标控件；为空时仅触发点击事件，默认 null。</summary>
    [DefaultValue(null)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Control? Target
    {
        get => _target;
        set => _target = value;
    }

    /// <summary>距宿主右边缘的距离（DIP）；NaN 表示使用默认 40 DIP，默认 NaN；对齐 WPF ElBacktop.Right。</summary>
    [DefaultValue(double.NaN)]
    public new double Right
    {
        get => _right;
        set
        {
            _right = value;
            ApplyPosition();
        }
    }

    /// <summary>距宿主下边缘的距离（DIP）；NaN 表示使用默认 40 DIP，默认 NaN；对齐 WPF ElBacktop.Bottom。</summary>
    [DefaultValue(double.NaN)]
    public new double Bottom
    {
        get => _bottom;
        set
        {
            _bottom = value;
            ApplyPosition();
        }
    }

    /// <summary>显示按钮所需的滚动距离阈值（DIP），默认 200；对齐 WPF ElBacktop.VisibilityHeight。</summary>
    [DefaultValue(200d)]
    public double VisibilityHeight
    {
        get => _visibilityHeight;
        set => _visibilityHeight = Math.Max(0d, value);
    }

    /// <summary>点击回到顶部按钮时触发；对齐 WPF ElBacktop.Click。</summary>
#pragma warning disable CS0108 // 有意隐藏 Control.Click：与内部 PerformClick 语义保持一致。
    public event EventHandler? Click;
#pragma warning restore CS0108

    /// <summary>滚动目标容器到顶部；对齐 WPF ElBacktop.ScrollToTop。</summary>
    public void ScrollToTop() => PerformClick();

    /// <summary>程序化触发一次点击（等同用户点击）。</summary>
    public void PerformClick()
    {
        if (Enabled)
        {
            OnClick(EventArgs.Empty);
        }
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        var inside = e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location);
        base.OnMouseUp(e);
        if (inside && Enabled)
        {
            PerformClick();
        }
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Space or Keys.Enter)
        {
            PerformClick();
            e.Handled = true;
        }
    }

    /// <inheritdoc />
    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Space or Keys.Enter || base.IsInputKey(keyData);

    /// <inheritdoc />
    protected override void OnClick(EventArgs e)
    {
        if (_target is ScrollableControl scrollable)
        {
            scrollable.AutoScrollPosition = Point.Empty;
        }
        else if (_target is Control control && control.Parent is ScrollableControl parentScroll)
        {
            parentScroll.AutoScrollPosition = new Point(-control.Left, -control.Top);
        }

        base.OnClick(e);
        Click?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    protected override void OnParentChanged(EventArgs e)
    {
        base.OnParentChanged(e);
        ApplyPosition();
    }

    private void ApplyPosition()
    {
        if (Parent is null || (double.IsNaN(_right) && double.IsNaN(_bottom)))
        {
            return;
        }

        var scale = DeviceDpi <= 0 ? 1f : DeviceDpi / 96f;
        var x = double.IsNaN(_right) ? Left : Parent.ClientSize.Width - Width - (int)Math.Round(_right * scale);
        var y = double.IsNaN(_bottom) ? Top : Parent.ClientSize.Height - Height - (int)Math.Round(_bottom * scale);
        Location = new Point(Math.Max(0, x), Math.Max(0, y));
    }

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var radius = Math.Min(bounds.Width, bounds.Height) / 2f;
        var background = !Enabled
            ? theme.Color("DisabledBg")
            : IsPressed ? theme.Color("PrimaryLight5") : IsHover ? theme.Color("PrimaryLight9") : theme.Color("BgBase");
        var border = !Enabled ? theme.Color("DisabledBorder") : theme.Color("Primary");
        var foreground = !Enabled ? theme.Color("DisabledText") : theme.Color("Primary");
        ElPainter.FillRounded(g, bounds, radius, background);
        ElPainter.DrawRounded(g, bounds, radius, border, 1f);

        using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeMedium), FontStyle.Bold, DpiScale);
        ElPainter.DrawText(
            g,
            "↑",
            Rectangle.Round(bounds),
            font,
            foreground,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

        if (Focused && ShowFocusCues && Enabled)
        {
            ElPainter.DrawFocusRing(g, bounds, radius, theme.Color("Primary"), ScaleF(1.5f));
        }
    }
}
