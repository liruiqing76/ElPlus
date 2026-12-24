using System.Windows;
using System.Windows.Markup;

namespace ElPlus;

/// <summary>展开图标位置，对应 Element Plus <c>el-collapse</c> 的 <c>expand-icon-position</c>。</summary>
public enum ElCollapseIconPosition
{
    /// <summary>左侧（默认）。</summary>
    Left,

    /// <summary>右侧。</summary>
    Right,
}

/// <summary>折叠面板条目模型，对应 Element Plus <c>el-collapse-item</c>。</summary>
[ContentProperty(nameof(Content))]
public class ElCollapseItem : DependencyObject
{
    /// <summary>面板标题，默认 null。</summary>
    public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(
        nameof(Header), typeof(object), typeof(ElCollapseItem), new FrameworkPropertyMetadata(null));

    /// <summary>面板内容，默认 null。</summary>
    public static readonly DependencyProperty ContentProperty = DependencyProperty.Register(
        nameof(Content), typeof(object), typeof(ElCollapseItem), new FrameworkPropertyMetadata(null));

    /// <summary>面板名称（用于手风琴与展开集合），默认 null。</summary>
    public static readonly DependencyProperty NameProperty = DependencyProperty.Register(
        nameof(Name), typeof(string), typeof(ElCollapseItem), new FrameworkPropertyMetadata(null));

    /// <summary>是否展开，默认 false。</summary>
    public static readonly DependencyProperty IsExpandedProperty = DependencyProperty.Register(
        nameof(IsExpanded), typeof(bool), typeof(ElCollapseItem), new FrameworkPropertyMetadata(false, OnIsExpandedChanged));

    /// <summary>条目展开状态变化时触发。</summary>
    public event EventHandler? IsExpandedChanged;

    private static void OnIsExpandedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElCollapseItem)d).IsExpandedChanged?.Invoke(d, EventArgs.Empty);

    /// <summary>是否禁用，默认 false。</summary>
    public static readonly DependencyProperty IsDisabledProperty = DependencyProperty.Register(
        nameof(IsDisabled), typeof(bool), typeof(ElCollapseItem), new FrameworkPropertyMetadata(false));

    /// <summary>面板标题，默认 null。</summary>
    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    /// <summary>面板内容，默认 null。</summary>
    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    /// <summary>面板名称，默认 null。</summary>
    public string? Name
    {
        get => (string?)GetValue(NameProperty);
        set => SetValue(NameProperty, value);
    }

    /// <summary>是否展开，默认 false。</summary>
    public bool IsExpanded
    {
        get => (bool)GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
    }

    /// <summary>是否禁用，默认 false。</summary>
    public bool IsDisabled
    {
        get => (bool)GetValue(IsDisabledProperty);
        set => SetValue(IsDisabledProperty, value);
    }
}

/// <summary>折叠面板展开状态变化事件参数。</summary>
public sealed class ElCollapseExpandedEventArgs : EventArgs
{
    /// <summary>初始化事件参数。</summary>
    /// <param name="item">发生变化的条目。</param>
    /// <param name="isExpanded">变化后的展开状态。</param>
    public ElCollapseExpandedEventArgs(ElCollapseItem item, bool isExpanded)
    {
        Item = item;
        IsExpanded = isExpanded;
    }

    /// <summary>发生变化的条目。</summary>
    public ElCollapseItem Item { get; }

    /// <summary>条目名称。</summary>
    public string? Name => Item.Name;

    /// <summary>变化后的展开状态。</summary>
    public bool IsExpanded { get; }
}
