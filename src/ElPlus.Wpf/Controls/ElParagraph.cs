using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ElPlus;

/// <summary>
/// Element Plus 风格段落。用法：<c>&lt;el:ElParagraph&gt;一段文字&lt;/el:ElParagraph&gt;</c>。
/// <para>
/// 继承自 <see cref="TextBlock"/>，默认自动换行；支持 <see cref="Size"/> 三档字号（13 / 14 / 18）
/// 与 <see cref="Truncated"/> 单行省略。文字色默认 <c>ElBrushTextRegular</c>，可用 <c>Foreground</c> 覆盖。
/// </para>
/// </summary>
public class ElParagraph : TextBlock
{
    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElParagraph));

    /// <summary>是否单行省略（超出宽度显示 … 且不换行），默认 false。</summary>
    public static readonly DependencyProperty TruncatedProperty = DependencyProperty.Register(
        nameof(Truncated),
        typeof(bool),
        typeof(ElParagraph),
        new FrameworkPropertyMetadata(false));

    /// <summary>是否可点击复制文本（对应 Element Plus <c>copyable</c>），默认 false。</summary>
    public static readonly DependencyProperty CopyableProperty = DependencyProperty.Register(
        nameof(Copyable),
        typeof(bool),
        typeof(ElParagraph),
        new FrameworkPropertyMetadata(false, OnCopyableChanged));

    /// <summary>初始化段落并挂载复制点击事件。</summary>
    public ElParagraph()
    {
        MouseLeftButtonUp += OnMouseLeftButtonUp;
    }

    /// <summary>复制文本后触发。</summary>
    public event EventHandler? Copied;

    /// <summary>是否可点击复制文本，默认 false。</summary>
    public bool Copyable
    {
        get => (bool)GetValue(CopyableProperty);
        set => SetValue(CopyableProperty, value);
    }

    /// <summary>把当前文本复制到剪贴板；成功返回 true 并触发 <see cref="Copied"/>。</summary>
    public bool Copy()
    {
        if (!ElCopyableText.TryCopy(ElCopyableText.ResolveText(this)))
        {
            return false;
        }

        Copied?.Invoke(this, EventArgs.Empty);
        return true;
    }

    private static void OnCopyableChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var paragraph = (ElParagraph)d;
        paragraph.Cursor = paragraph.Copyable ? Cursors.Hand : null;
    }

    private void OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!Copyable)
        {
            return;
        }

        if (Copy())
        {
            e.Handled = true;
        }
    }

    /// <summary>
    /// 控件尺寸，对应 Element Plus 的 size；未设置（null）时继承 <see cref="ElSizeScope"/> 作用域，
    /// 最终回退到 <see cref="ElSize.Default"/>。
    /// </summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <summary>是否单行省略，默认 false。</summary>
    public bool Truncated
    {
        get => (bool)GetValue(TruncatedProperty);
        set => SetValue(TruncatedProperty, value);
    }
}
