using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ElPlus;

/// <summary>文字语义类型，对应 Element Plus <c>el-text</c> 的 <c>type</c>。</summary>
public enum ElTextType
{
    /// <summary>默认文字色（常规文字）。</summary>
    Default,

    /// <summary>主色文字。</summary>
    Primary,

    /// <summary>成功色文字。</summary>
    Success,

    /// <summary>信息色文字。</summary>
    Info,

    /// <summary>警告色文字。</summary>
    Warning,

    /// <summary>危险色文字。</summary>
    Danger,
}

/// <summary>
/// Element Plus 风格文字。用法：<c>&lt;el:ElText Type="Primary" Bold="True"&gt;文字&lt;/el:ElText&gt;</c>。
/// <para>
/// 继承自 <see cref="TextBlock"/>，天然获得 <c>Text</c> / <c>Inlines</c> / <c>TextWrapping</c> 等能力；
/// 对应 Element Plus 的 <c>type</c> / <c>size</c> / <c>bold</c> / <c>italic</c> / <c>underline</c> / <c>truncated</c>。
/// 默认样式为隐式样式（<c>Themes/Controls/ElText.xaml</c>），三档字号 13 / 14 / 18，颜色全部取语义令牌。
/// <c>line-clamp</c> 多行截断 WPF 无原生等价实现，本控件只提供单行省略（<see cref="Truncated"/>）。
/// </para>
/// </summary>
public class ElText : TextBlock
{
    /// <summary>文字语义类型，默认 <see cref="ElTextType.Default"/>。</summary>
    public static readonly DependencyProperty TypeProperty = DependencyProperty.Register(
        nameof(Type),
        typeof(ElTextType),
        typeof(ElText),
        new FrameworkPropertyMetadata(ElTextType.Default));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElText));

    /// <summary>是否加粗，默认 false。</summary>
    public static readonly DependencyProperty BoldProperty = DependencyProperty.Register(
        nameof(Bold),
        typeof(bool),
        typeof(ElText),
        new FrameworkPropertyMetadata(false));

    /// <summary>是否斜体，默认 false。</summary>
    public static readonly DependencyProperty ItalicProperty = DependencyProperty.Register(
        nameof(Italic),
        typeof(bool),
        typeof(ElText),
        new FrameworkPropertyMetadata(false));

    /// <summary>是否加下划线，默认 false。</summary>
    public static readonly DependencyProperty UnderlineProperty = DependencyProperty.Register(
        nameof(Underline),
        typeof(bool),
        typeof(ElText),
        new FrameworkPropertyMetadata(false));

    /// <summary>是否单行省略（超出宽度显示 … 且不换行），默认 false。</summary>
    public static readonly DependencyProperty TruncatedProperty = DependencyProperty.Register(
        nameof(Truncated),
        typeof(bool),
        typeof(ElText),
        new FrameworkPropertyMetadata(false));

    /// <summary>是否可点击复制文本（对应 Element Plus <c>copyable</c>），默认 false。</summary>
    public static readonly DependencyProperty CopyableProperty = DependencyProperty.Register(
        nameof(Copyable),
        typeof(bool),
        typeof(ElText),
        new FrameworkPropertyMetadata(false, OnCopyableChanged));

    /// <summary>初始化文字并挂载复制点击事件。</summary>
    public ElText()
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
        var text = (ElText)d;
        text.Cursor = text.Copyable ? Cursors.Hand : null;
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

    /// <summary>文字语义类型，默认 <see cref="ElTextType.Default"/>。</summary>
    public ElTextType Type
    {
        get => (ElTextType)GetValue(TypeProperty);
        set => SetValue(TypeProperty, value);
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

    /// <summary>是否加粗，默认 false。</summary>
    public bool Bold
    {
        get => (bool)GetValue(BoldProperty);
        set => SetValue(BoldProperty, value);
    }

    /// <summary>是否斜体，默认 false。</summary>
    public bool Italic
    {
        get => (bool)GetValue(ItalicProperty);
        set => SetValue(ItalicProperty, value);
    }

    /// <summary>是否加下划线，默认 false。</summary>
    public bool Underline
    {
        get => (bool)GetValue(UnderlineProperty);
        set => SetValue(UnderlineProperty, value);
    }

    /// <summary>是否单行省略，默认 false。</summary>
    public bool Truncated
    {
        get => (bool)GetValue(TruncatedProperty);
        set => SetValue(TruncatedProperty, value);
    }
}
