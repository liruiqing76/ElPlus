using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 原生自绘段落文本，对应 Element Plus 的 <c>el-paragraph</c>（HTML p）。
/// 支持自动换行与按宽度自适应高度。
/// </summary>
public class ElParagraph : ElControlBase
{
    /// <summary>初始化段落。</summary>
    public ElParagraph()
    {
        TabStop = false;
        Size = new Size(320, 48);
        AccessibleRole = AccessibleRole.StaticText;
    }

    /// <summary>是否加粗，默认 false。</summary>
    [DefaultValue(false)]
    public bool Bold { get; set; }

    /// <summary>行高倍数，默认 1.6。</summary>
    [DefaultValue(1.6f)]
    public float LineHeight { get; set; } = 1.6f;

    private bool _truncated;
    private bool _copyable;

    /// <summary>是否单行省略（超出宽度显示 … 且不换行），默认 false；为 true 时不再自动增高。</summary>
    [DefaultValue(false)]
    public bool Truncated
    {
        get => _truncated;
        set
        {
            if (_truncated == value)
            {
                return;
            }

            _truncated = value;
            UpdatePreferredHeight();
            Invalidate();
        }
    }

    /// <summary>是否可点击复制段落文本（对应 Element Plus 的 <c>copyable</c>），默认 false。</summary>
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

    /// <summary>复制段落文本后触发。</summary>
    public event EventHandler? Copied;

    /// <summary>
    /// 把当前段落文本复制到剪贴板；成功返回 true 并触发 <see cref="Copied"/>。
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

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        UpdatePreferredHeight();
        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (IsHandleCreated)
        {
            UpdatePreferredHeight();
        }
    }

    protected override void OnThemeChanged()
    {
        UpdatePreferredHeight();
        base.OnThemeChanged();
    }

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        using var font = theme.CreateFont(
            (float)theme.Scalar(ElTokenKeys.FontSizeBase),
            Bold ? FontStyle.Bold : FontStyle.Regular,
            DpiScale);
        var flags = Truncated
            ? TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.Left | TextFormatFlags.VerticalCenter
            : TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.Left | TextFormatFlags.Top;
        ElPainter.DrawText(
            g,
            Text,
            Rectangle.Round(bounds),
            font,
            Enabled ? theme.Color("TextRegular") : theme.Color("DisabledText"),
            flags);
    }

    private int MeasureHeight(ElWinTheme theme)
    {
        var fontDip = theme.Scalar(ElTokenKeys.FontSizeBase);
        using var font = theme.CreateFont((float)fontDip, Bold ? FontStyle.Bold : FontStyle.Regular, DpiScale);
        var width = Math.Max(1, Width - Padding.Horizontal);
        if (Truncated)
        {
            return (int)Math.Ceiling(fontDip * DpiScale * Math.Max(1f, LineHeight)) + Padding.Vertical;
        }

        var measured = string.IsNullOrEmpty(Text)
            ? new Size(0, (int)Math.Ceiling(fontDip * DpiScale))
            : TextRenderer.MeasureText(Text, font, new Size(width, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
        var lineFactor = Math.Max(1f, LineHeight);
        return (int)Math.Ceiling(measured.Height * lineFactor) + Padding.Vertical;
    }

    private void UpdatePreferredHeight()
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        var height = MeasureHeight(Theme);
        if (Height != height)
        {
            Height = height;
        }
    }
}
