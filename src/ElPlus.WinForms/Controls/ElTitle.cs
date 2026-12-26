using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 原生自绘标题，对应 Element Plus 的 <c>el-title</c> / HTML 的 h1–h6。
/// 支持 1–6 级字号（映射到令牌字号阶梯）。
/// </summary>
public class ElTitle : ElControlBase
{
    private int _level = 1;

    /// <summary>初始化标题。</summary>
    public ElTitle()
    {
        TabStop = false;
        Size = new Size(200, 32);
        AccessibleRole = AccessibleRole.StaticText;
    }

    /// <summary>标题级别 1–6，默认 1；超出范围会被钳制。</summary>
    [DefaultValue(1)]
    public int Level
    {
        get => _level;
        set
        {
            _level = ElMath.Clamp(value, 1, 6);
            UpdatePreferredHeight();
            Invalidate();
        }
    }

    private bool _copyable;

    /// <summary>是否可点击复制标题文本（对应 Element Plus 的 <c>copyable</c>），默认 false。</summary>
    [DefaultValue(false)]
    public bool Copyable
    {
        get => _copyable;
        set
        {
            if (_copyable == value)
            {
                return;
            }

            _copyable = value;
            Cursor = value ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    /// <summary>复制标题后触发。</summary>
    public event EventHandler? Copied;

    /// <summary>
    /// 把当前标题文本复制到剪贴板；成功返回 true 并触发 <see cref="Copied"/>。
    /// 剪贴板被其它进程占用时返回 false（不抛出异常）。
    /// </summary>
    /// <returns>复制成功为 true。</returns>
    public bool Copy()
    {
        if (!ElWinCopyableText.TryCopy(Text))
        {
            return false;
        }

        Copied?.Invoke(this, EventArgs.Empty);
        return true;
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (Copyable && Enabled && e.Button == MouseButtons.Left)
        {
            Copy();
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        UpdatePreferredHeight();
    }

    protected override void OnThemeChanged()
    {
        UpdatePreferredHeight();
        base.OnThemeChanged();
    }

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        using var font = theme.CreateFont((float)ResolveFontSize(theme), FontStyle.Bold, DpiScale);
        ElPainter.DrawText(
            g,
            Text,
            Rectangle.Round(bounds),
            font,
            Enabled ? theme.Color("TextPrimary") : theme.Color("DisabledText"),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
    }

    private double ResolveFontSize(ElWinTheme theme) => Level switch
    {
        1 => theme.Scalar(ElTokenKeys.FontSizeExtraLarge),
        2 => theme.Scalar(ElTokenKeys.FontSizeLarge),
        3 => theme.Scalar(ElTokenKeys.FontSizeMedium),
        4 => theme.Scalar(ElTokenKeys.FontSizeBase),
        5 => theme.Scalar(ElTokenKeys.FontSizeSmall),
        _ => theme.Scalar(ElTokenKeys.FontSizeExtraSmall),
    };

    private void UpdatePreferredHeight()
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        var size = ResolveFontSize(Theme);
        var height = ScaleDip((float)Math.Ceiling(size * 1.8));
        if (Height != height)
        {
            Height = height;
        }
    }
}
