using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>
/// 滚动条容器，对应 Element Plus 的 <c>el-scrollbar</c>。
/// 用法：<c>&lt;el:ElScrollbar Height="200"&gt;长内容&lt;/el:ElScrollbar&gt;</c>。
/// <para>
/// 基于 WPF 原生 <see cref="ScrollViewer"/> 封装（保留原生滚轮、触控板、键盘与滚动条语义），
/// 提供统一的 <c>Content</c> 承载、滚动条显隐策略、滚动偏移只读属性与程序化滚动方法；
/// 容器与滚动条外观走主题令牌，随主题切换实时刷新。
/// </para>
/// </summary>
[TemplatePart(Name = PartScrollViewer, Type = typeof(ScrollViewer))]
public class ElScrollbar : ContentControl
{
    /// <summary>内部滚动容器部件名。</summary>
    public const string PartScrollViewer = "PART_ScrollViewer";

    /// <summary>水平滚动条显隐策略，默认 <see cref="ScrollBarVisibility.Disabled"/>。</summary>
    public static readonly DependencyProperty HorizontalScrollBarVisibilityProperty = DependencyProperty.Register(
        nameof(HorizontalScrollBarVisibility),
        typeof(ScrollBarVisibility),
        typeof(ElScrollbar),
        new FrameworkPropertyMetadata(ScrollBarVisibility.Disabled));

    /// <summary>垂直滚动条显隐策略，默认 <see cref="ScrollBarVisibility.Auto"/>。</summary>
    public static readonly DependencyProperty VerticalScrollBarVisibilityProperty = DependencyProperty.Register(
        nameof(VerticalScrollBarVisibility),
        typeof(ScrollBarVisibility),
        typeof(ElScrollbar),
        new FrameworkPropertyMetadata(ScrollBarVisibility.Auto));

    /// <summary>是否按逻辑项滚动（开启虚拟化面板时为 true），默认 false。</summary>
    public static readonly DependencyProperty CanContentScrollProperty = DependencyProperty.Register(
        nameof(CanContentScroll),
        typeof(bool),
        typeof(ElScrollbar),
        new FrameworkPropertyMetadata(false));

    private static readonly DependencyPropertyKey HorizontalOffsetPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HorizontalOffset),
        typeof(double),
        typeof(ElScrollbar),
        new FrameworkPropertyMetadata(0d));

    private static readonly DependencyPropertyKey VerticalOffsetPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(VerticalOffset),
        typeof(double),
        typeof(ElScrollbar),
        new FrameworkPropertyMetadata(0d));

    private static readonly DependencyPropertyKey ScrollableWidthPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ScrollableWidth),
        typeof(double),
        typeof(ElScrollbar),
        new FrameworkPropertyMetadata(0d));

    private static readonly DependencyPropertyKey ScrollableHeightPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ScrollableHeight),
        typeof(double),
        typeof(ElScrollbar),
        new FrameworkPropertyMetadata(0d));

    /// <summary>水平滚动偏移（只读），默认 0。</summary>
    public static readonly DependencyProperty HorizontalOffsetProperty = HorizontalOffsetPropertyKey.DependencyProperty;

    /// <summary>垂直滚动偏移（只读），默认 0。</summary>
    public static readonly DependencyProperty VerticalOffsetProperty = VerticalOffsetPropertyKey.DependencyProperty;

    /// <summary>可滚动水平范围（只读），默认 0。</summary>
    public static readonly DependencyProperty ScrollableWidthProperty = ScrollableWidthPropertyKey.DependencyProperty;

    /// <summary>可滚动垂直范围（只读），默认 0。</summary>
    public static readonly DependencyProperty ScrollableHeightProperty = ScrollableHeightPropertyKey.DependencyProperty;

    private ScrollViewer? _viewer;

    static ElScrollbar()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElScrollbar), new FrameworkPropertyMetadata(typeof(ElScrollbar)));
    }

    /// <summary>水平滚动条显隐策略，默认 <see cref="ScrollBarVisibility.Disabled"/>。</summary>
    public ScrollBarVisibility HorizontalScrollBarVisibility
    {
        get => (ScrollBarVisibility)GetValue(HorizontalScrollBarVisibilityProperty);
        set => SetValue(HorizontalScrollBarVisibilityProperty, value);
    }

    /// <summary>垂直滚动条显隐策略，默认 <see cref="ScrollBarVisibility.Auto"/>。</summary>
    public ScrollBarVisibility VerticalScrollBarVisibility
    {
        get => (ScrollBarVisibility)GetValue(VerticalScrollBarVisibilityProperty);
        set => SetValue(VerticalScrollBarVisibilityProperty, value);
    }

    /// <summary>是否按逻辑项滚动，默认 false。</summary>
    public bool CanContentScroll
    {
        get => (bool)GetValue(CanContentScrollProperty);
        set => SetValue(CanContentScrollProperty, value);
    }

    /// <summary>水平滚动偏移（只读），默认 0。</summary>
    public double HorizontalOffset => (double)GetValue(HorizontalOffsetProperty);

    /// <summary>垂直滚动偏移（只读），默认 0。</summary>
    public double VerticalOffset => (double)GetValue(VerticalOffsetProperty);

    /// <summary>可滚动水平范围（只读），默认 0。</summary>
    public double ScrollableWidth => (double)GetValue(ScrollableWidthProperty);

    /// <summary>可滚动垂直范围（只读），默认 0。</summary>
    public double ScrollableHeight => (double)GetValue(ScrollableHeightProperty);

    /// <summary>滚动位置或可滚动范围变化时触发。</summary>
    public event EventHandler? ScrollChanged;

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_viewer is not null)
        {
            _viewer.ScrollChanged -= OnViewerScrollChanged;
        }

        base.OnApplyTemplate();
        _viewer = GetTemplateChild(PartScrollViewer) as ScrollViewer;
        if (_viewer is not null)
        {
            _viewer.ScrollChanged += OnViewerScrollChanged;
            SyncMetrics();
        }
    }

    /// <summary>滚动到指定垂直偏移。</summary>
    /// <param name="offset">目标垂直偏移（DIP），会被夹取到有效范围。</param>
    public void ScrollToVerticalOffset(double offset) => _viewer?.ScrollToVerticalOffset(offset);

    /// <summary>滚动到指定水平偏移。</summary>
    /// <param name="offset">目标水平偏移（DIP），会被夹取到有效范围。</param>
    public void ScrollToHorizontalOffset(double offset) => _viewer?.ScrollToHorizontalOffset(offset);

    /// <summary>滚动到顶部。</summary>
    public void ScrollToTop() => ScrollToVerticalOffset(0d);

    /// <summary>滚动到底部。</summary>
    public void ScrollToBottom()
    {
        if (_viewer is not null)
        {
            _viewer.ScrollToVerticalOffset(_viewer.ScrollableHeight);
        }
    }

    /// <summary>滚动到最左侧。</summary>
    public void ScrollToLeft() => ScrollToHorizontalOffset(0d);

    /// <summary>滚动到最右侧。</summary>
    public void ScrollToRight()
    {
        if (_viewer is not null)
        {
            _viewer.ScrollToHorizontalOffset(_viewer.ScrollableWidth);
        }
    }

    /// <summary>按行向上滚动。</summary>
    public void LineUp() => _viewer?.LineUp();

    /// <summary>按行向下滚动。</summary>
    public void LineDown() => _viewer?.LineDown();

    /// <summary>按页向上滚动。</summary>
    public void PageUp() => _viewer?.PageUp();

    /// <summary>按页向下滚动。</summary>
    public void PageDown() => _viewer?.PageDown();

    private void OnViewerScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        SyncMetrics();
        ScrollChanged?.Invoke(this, EventArgs.Empty);
    }

    private void SyncMetrics()
    {
        if (_viewer is null)
        {
            return;
        }

        SetValue(HorizontalOffsetPropertyKey, _viewer.HorizontalOffset);
        SetValue(VerticalOffsetPropertyKey, _viewer.VerticalOffset);
        SetValue(ScrollableWidthPropertyKey, _viewer.ScrollableWidth);
        SetValue(ScrollableHeightPropertyKey, _viewer.ScrollableHeight);
    }
}
