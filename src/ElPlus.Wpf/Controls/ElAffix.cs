using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ElPlus;

/// <summary>固钉方位，扩展 Element Plus <c>el-affix</c> 的顶部固钉以支持底部固钉。</summary>
public enum ElAffixPlacement
{
    /// <summary>固定在滚动容器顶部（默认）。</summary>
    Top,

    /// <summary>固定在滚动容器底部。</summary>
    Bottom,
}

/// <summary>
/// Element Plus 风格固钉。用法：
/// <c>&lt;el:ElAffix Offset="16"&gt;&lt;el:ElButton Content="固定操作栏" /&gt;&lt;/el:ElAffix&gt;</c>。
/// <para>
/// 对应 Element Plus <c>el-affix</c>：当内容随滚动容器（<see cref="Target"/>，未设置时自动查找最近的
/// <see cref="ScrollViewer"/>）滚动时，<see cref="Placement"/> 为 <see cref="ElAffixPlacement.Top"/> 时固定在距容器顶部
/// <see cref="Offset"/> 的位置；为 <see cref="ElAffixPlacement.Bottom"/> 时固定在距容器底部 <see cref="Offset"/> 的位置。
/// 原位置保留占位；内容通过视觉平移实现固定，不改变布局。
/// </para>
/// </summary>
[TemplatePart(Name = PartContent, Type = typeof(ContentPresenter))]
public class ElAffix : ContentControl
{
    /// <summary>内容展示部件名。</summary>
    public const string PartContent = "PART_Content";

    private ContentPresenter? _content;
    private TranslateTransform? _translate;
    private ScrollViewer? _attachedTarget;

    static ElAffix()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElAffix), new FrameworkPropertyMetadata(typeof(ElAffix)));
    }

    /// <summary>初始化固钉并监听加载 / 卸载事件。</summary>
    public ElAffix()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>固定时距容器顶部或底部的距离（DIP），默认 0。</summary>
    public static readonly DependencyProperty OffsetProperty = DependencyProperty.Register(
        nameof(Offset), typeof(double), typeof(ElAffix),
        new FrameworkPropertyMetadata(0d, OnOffsetChanged));

    /// <summary>固钉方位，默认 <see cref="ElAffixPlacement.Top"/>。</summary>
    public static readonly DependencyProperty PlacementProperty = DependencyProperty.Register(
        nameof(Placement), typeof(ElAffixPlacement), typeof(ElAffix),
        new FrameworkPropertyMetadata(ElAffixPlacement.Top, OnOffsetChanged));

    /// <summary>滚动容器；null 表示自动查找最近的 <see cref="ScrollViewer"/>，默认 null。</summary>
    public static readonly DependencyProperty TargetProperty = DependencyProperty.Register(
        nameof(Target), typeof(ScrollViewer), typeof(ElAffix),
        new FrameworkPropertyMetadata(null, OnTargetChanged));

    /// <summary>固定时的层级（ZIndex），默认 10；未固定时为 0。</summary>
    public static readonly DependencyProperty ZIndexProperty = DependencyProperty.Register(
        nameof(ZIndex), typeof(int), typeof(ElAffix),
        new FrameworkPropertyMetadata(10, OnZIndexChanged));

    /// <summary>固定时距容器顶部或底部的距离（DIP），默认 0。</summary>
    public double Offset
    {
        get => (double)GetValue(OffsetProperty);
        set => SetValue(OffsetProperty, value);
    }

    /// <summary>固钉方位，默认 <see cref="ElAffixPlacement.Top"/>。</summary>
    public ElAffixPlacement Placement
    {
        get => (ElAffixPlacement)GetValue(PlacementProperty);
        set => SetValue(PlacementProperty, value);
    }

    /// <summary>滚动容器，默认 null。</summary>
    public ScrollViewer? Target
    {
        get => (ScrollViewer?)GetValue(TargetProperty);
        set => SetValue(TargetProperty, value);
    }

    /// <summary>固定时的层级（ZIndex），默认 10。</summary>
    public int ZIndex
    {
        get => (int)GetValue(ZIndexProperty);
        set => SetValue(ZIndexProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _content = GetTemplateChild(PartContent) as ContentPresenter;
        if (_content is not null)
        {
            _translate = new TranslateTransform();
            _content.RenderTransform = _translate;
        }

        // 模板换载时会再次进入这里，先退订旧订阅，避免同一处理器被重复挂载导致 UpdatePosition 多次执行。
        SizeChanged -= OnLayoutUpdated;
        SizeChanged += OnLayoutUpdated;
        LayoutUpdated -= OnLayoutUpdated;
        LayoutUpdated += OnLayoutUpdated;
        AttachTarget();
        UpdatePosition();
    }

    private void OnLayoutUpdated(object? sender, EventArgs e) => UpdatePosition();

    /// <inheritdoc />
    protected override void OnVisualParentChanged(DependencyObject oldParent)
    {
        base.OnVisualParentChanged(oldParent);
        if (IsLoaded)
        {
            AttachTarget();
        }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        SizeChanged -= OnLayoutUpdated;
        SizeChanged += OnLayoutUpdated;
        LayoutUpdated -= OnLayoutUpdated;
        LayoutUpdated += OnLayoutUpdated;
        AttachTarget();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        SizeChanged -= OnLayoutUpdated;
        LayoutUpdated -= OnLayoutUpdated;
        DetachTarget();
    }

    private void AttachTarget()
    {
        var target = Target ?? FindAncestorScrollViewer();
        if (ReferenceEquals(target, _attachedTarget))
        {
            UpdatePosition();
            return;
        }

        DetachTarget();
        _attachedTarget = target;
        if (_attachedTarget is not null)
        {
            _attachedTarget.ScrollChanged += OnScrollChanged;
            _attachedTarget.SizeChanged += OnScrollChanged;
        }

        UpdatePosition();
    }

    private void DetachTarget()
    {
        if (_attachedTarget is not null)
        {
            _attachedTarget.ScrollChanged -= OnScrollChanged;
            _attachedTarget.SizeChanged -= OnScrollChanged;
            _attachedTarget = null;
        }
    }

    private ScrollViewer? FindAncestorScrollViewer()
    {
        var node = VisualTreeHelper.GetParent(this);
        while (node is not null)
        {
            if (node is ScrollViewer viewer)
            {
                return viewer;
            }

            node = VisualTreeHelper.GetParent(node);
        }

        return null;
    }

    private void OnScrollChanged(object sender, RoutedEventArgs e) => UpdatePosition();

    private void UpdatePosition()
    {
        if (_translate is null)
        {
            return;
        }

        if (_attachedTarget is null || !_attachedTarget.IsAncestorOf(this))
        {
            _translate.Y = 0d;
            Panel.SetZIndex(this, 0);
            return;
        }

        try
        {
            var point = TransformToAncestor(_attachedTarget).Transform(new Point(0, 0));
            if (Placement == ElAffixPlacement.Bottom)
            {
                var viewportBottom = _attachedTarget.ViewportHeight - Offset;
                var itemBottom = point.Y + ActualHeight;
                var delta = viewportBottom - itemBottom;
                if (delta < 0d)
                {
                    _translate.Y = delta;
                    Panel.SetZIndex(this, ZIndex);
                }
                else
                {
                    _translate.Y = 0d;
                    Panel.SetZIndex(this, 0);
                }

                return;
            }

            var topDelta = Offset - point.Y;
            if (topDelta > 0d)
            {
                _translate.Y = topDelta;
                Panel.SetZIndex(this, ZIndex);
            }
            else
            {
                _translate.Y = 0d;
                Panel.SetZIndex(this, 0);
            }
        }
        catch (InvalidOperationException)
        {
            _translate.Y = 0d;
        }
    }

    private static void OnOffsetChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElAffix)d).UpdatePosition();

    private static void OnTargetChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElAffix)d).AttachTarget();

    private static void OnZIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElAffix)d).UpdatePosition();
}
