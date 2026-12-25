using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ElPlus;

/// <summary>标题级别，对应 Element Plus <c>el-title</c> 的 <c>level</c>（h1 ~ h6）。</summary>
public enum ElTitleLevel
{
    /// <summary>一级标题，20px。</summary>
    H1,

    /// <summary>二级标题，18px。</summary>
    H2,

    /// <summary>三级标题，16px。</summary>
    H3,

    /// <summary>四级标题，14px。</summary>
    H4,

    /// <summary>五级标题，13px。</summary>
    H5,

    /// <summary>六级标题，12px。</summary>
    H6,
}

/// <summary>
/// Element Plus 风格标题。用法：<c>&lt;el:ElTitle Level="H2"&gt;标题&lt;/el:ElTitle&gt;</c>。
/// <para>
/// 继承自 <see cref="TextBlock"/>；六档级别由隐式样式触发器映射到 <c>ElTitleFontSize1..6</c> 令牌
/// （20 / 18 / 16 / 14 / 13 / 12），字重与文字色取 <c>ElTitleFontWeight</c> 与 <c>ElBrushTextPrimary</c>。
/// </para>
/// </summary>
public class ElTitle : TextBlock
{
    /// <summary>标题级别，默认 <see cref="ElTitleLevel.H1"/>。</summary>
    public static readonly DependencyProperty LevelProperty = DependencyProperty.Register(
        nameof(Level),
        typeof(ElTitleLevel),
        typeof(ElTitle),
        new FrameworkPropertyMetadata(ElTitleLevel.H1));

    /// <summary>是否可点击复制文本（对应 Element Plus <c>copyable</c>），默认 false。</summary>
    public static readonly DependencyProperty CopyableProperty = DependencyProperty.Register(
        nameof(Copyable),
        typeof(bool),
        typeof(ElTitle),
        new FrameworkPropertyMetadata(false, OnCopyableChanged));

    /// <summary>初始化标题并挂载复制点击事件。</summary>
    public ElTitle()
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
        var title = (ElTitle)d;
        title.Cursor = title.Copyable ? Cursors.Hand : null;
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

    /// <summary>标题级别，默认 <see cref="ElTitleLevel.H1"/>。</summary>
    public ElTitleLevel Level
    {
        get => (ElTitleLevel)GetValue(LevelProperty);
        set => SetValue(LevelProperty, value);
    }
}
