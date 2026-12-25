using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 原生自绘文本，对应 Element Plus 的 <c>el-text</c>。
/// 支持语义类型、三档字号（沿用 <see cref="ElControlBase.EffectiveSize"/>）与单行省略。
/// </summary>
public class ElText : ElControlBase
{
    private ElTextType _type = ElTextType.Default;
    private bool _truncated;
    private bool _bold;
    private bool _italic;
    private bool _underline;
    private bool _copyable;

    /// <summary>初始化文本控件。</summary>
    public ElText()
    {
        TabStop = false;
        Size = new Size(96, 22);
        AccessibleRole = AccessibleRole.StaticText;
    }

    /// <summary>文本类型，默认 <see cref="ElTextType.Default"/>。</summary>
    [DefaultValue(ElTextType.Default)]
    public ElTextType Type
    {
        get => _type;
        set
        {
            _type = value;
            Invalidate();
        }
    }

    /// <summary>是否单行省略（尾部显示省略号），默认 false。</summary>
    [DefaultValue(false)]
    public bool Truncated
    {
        get => _truncated;
        set
        {
            _truncated = value;
            Invalidate();
        }
    }

    /// <summary>是否加粗，默认 false。</summary>
    [DefaultValue(false)]
    public bool Bold
    {
        get => _bold;
        set
        {
            if (_bold == value)
            {
                return;
            }

            _bold = value;
            UpdatePreferredHeight();
            Invalidate();
        }
    }

    /// <summary>是否斜体，默认 false。</summary>
    [DefaultValue(false)]
    public bool Italic
    {
        get => _italic;
        set
        {
            if (_italic == value)
            {
                return;
            }

            _italic = value;
            Invalidate();
        }
    }

    /// <summary>是否加下划线，默认 false。</summary>
    [DefaultValue(false)]
    public bool Underline
    {
        get => _underline;
        set
        {
            if (_underline == value)
            {
                return;
            }

            _underline = value;
            Invalidate();
        }
    }

    /// <summary>是否可点击复制文本（对应 Element Plus 的 <c>copyable</c>），默认 false。</summary>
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

    /// <summary>复制文本后触发，参数为被复制的文本。</summary>
    public event EventHandler? Copied;

    /// <summary>
    /// 把当前文本复制到剪贴板；成功返回 true 并触发 <see cref="Copied"/>。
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

    protected override void OnControlSizeChanged() => UpdatePreferredHeight();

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
        var color = !Enabled
            ? theme.Color("DisabledText")
            : Type == ElTextType.Default
                ? theme.Color("TextRegular")
                : theme.Color(Type.ToString());
        var fontSize = EffectiveSize switch
        {
            ElSize.Small => theme.Scalar(ElTokenKeys.FontSizeExtraSmall),
            ElSize.Large => theme.Scalar(ElTokenKeys.FontSizeBase),
            _ => theme.Scalar(ElTokenKeys.FontSizeSmall),
        };
        var style = FontStyle.Regular;
        if (Bold)
        {
            style |= FontStyle.Bold;
        }

        if (Italic)
        {
            style |= FontStyle.Italic;
        }

        if (Underline)
        {
            style |= FontStyle.Underline;
        }

        using var font = theme.CreateFont((float)fontSize, style, DpiScale);
        ElPainter.DrawText(
            g,
            Text,
            Rectangle.Round(bounds),
            font,
            color,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
            (Truncated ? TextFormatFlags.EndEllipsis : TextFormatFlags.NoPrefix));
    }

    private void UpdatePreferredHeight()
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        var theme = Theme;
        var fontSize = EffectiveSize switch
        {
            ElSize.Small => theme.Scalar(ElTokenKeys.FontSizeExtraSmall),
            ElSize.Large => theme.Scalar(ElTokenKeys.FontSizeBase),
            _ => theme.Scalar(ElTokenKeys.FontSizeSmall),
        };
        var height = ScaleDip((float)Math.Ceiling(fontSize * 1.6));
        if (Height != height)
        {
            Height = height;
        }
    }
}
